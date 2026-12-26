using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Commands.Messages;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Application.DTOs.Messages;
using EkubCircle.Application.Queries.Messages;
using EkubCircle.Domain.Entities;
using EkubCircle.Domain.Enums;

namespace EkubCircle.Application.Handlers.Messages;

public class GetCircleMessagesQueryHandler : IRequestHandler<GetCircleMessagesQuery, List<CircleMessageDto>>
{
    private readonly IEkubDbContext _context;

    public GetCircleMessagesQueryHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<List<CircleMessageDto>> Handle(GetCircleMessagesQuery request, CancellationToken cancellationToken)
    {
        var circle = await _context.Circles
            .Include(c => c.Members)
            .FirstOrDefaultAsync(c => c.Id == request.CircleId, cancellationToken)
            ?? throw new KeyNotFoundException($"Circle with ID {request.CircleId} was not found.");

        var isAllowed = circle.CreatedByUserId == request.UserId || circle.Members.Any(m => m.UserId == request.UserId);
        if (!isAllowed)
        {
            throw new UnauthorizedAccessException("Only circle members can view circle messages.");
        }

        return await _context.CircleMessages
            .Include(m => m.AuthorUser)
            .Where(m => m.CircleId == request.CircleId)
            .OrderByDescending(m => m.IsPinned)
            .ThenByDescending(m => m.CreatedAt)
            .Select(m => new CircleMessageDto
            {
                Id = m.Id,
                CircleId = m.CircleId,
                AuthorUserId = m.AuthorUserId,
                AuthorName = m.AuthorUser != null ? m.AuthorUser.FullName : "Member",
                AuthorRole = m.AuthorUser != null ? m.AuthorUser.Role : "Member",
                AuthorAvatarUrl = m.AuthorUser != null ? m.AuthorUser.AvatarUrl : null,
                Content = m.Content,
                IsAnnouncement = m.IsAnnouncement,
                IsPinned = m.IsPinned,
                CreatedAt = m.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }
}

public class PostCircleMessageCommandHandler : IRequestHandler<PostCircleMessageCommand, CircleMessageDto>
{
    private readonly IEkubDbContext _context;

    public PostCircleMessageCommandHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<CircleMessageDto> Handle(PostCircleMessageCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Content))
            throw new ArgumentException("Message content cannot be empty.");

        if (request.Content.Length > 1000)
            throw new ArgumentException("Message cannot exceed 1000 characters.");

        var circle = await _context.Circles
            .Include(c => c.Members)
            .FirstOrDefaultAsync(c => c.Id == request.CircleId, cancellationToken)
            ?? throw new KeyNotFoundException($"Circle with ID {request.CircleId} was not found.");

        var isMember = circle.CreatedByUserId == request.AuthorUserId || circle.Members.Any(m => m.UserId == request.AuthorUserId);
        if (!isMember)
            throw new UnauthorizedAccessException("Only circle members can post messages.");

        var isOrganizer = circle.CreatedByUserId == request.AuthorUserId ||
                          circle.Members.Any(m => m.UserId == request.AuthorUserId && m.RoleInCircle == CircleRole.Organizer);

        var author = await _context.Users.FindAsync(new object[] { request.AuthorUserId }, cancellationToken);

        var msg = new CircleMessage
        {
            CircleId = request.CircleId,
            AuthorUserId = request.AuthorUserId,
            Content = request.Content.Trim(),
            IsAnnouncement = isOrganizer && request.IsAnnouncement,
            IsPinned = isOrganizer && request.IsPinned,
            CreatedAt = DateTime.UtcNow
        };

        _context.CircleMessages.Add(msg);

        if (msg.IsAnnouncement)
        {
            foreach (var member in circle.Members.Where(m => m.UserId != request.AuthorUserId))
            {
                _context.Notifications.Add(new Notification
                {
                    UserId = member.UserId,
                    Type = "Announcement",
                    Title = $"Announcement in {circle.Name}",
                    Message = msg.Content.Length > 120 ? msg.Content[..120] + "..." : msg.Content,
                    RelatedEntityId = circle.Id,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        return new CircleMessageDto
        {
            Id = msg.Id,
            CircleId = msg.CircleId,
            AuthorUserId = msg.AuthorUserId,
            AuthorName = author?.FullName ?? "Member",
            AuthorRole = author?.Role ?? "Member",
            AuthorAvatarUrl = author?.AvatarUrl,
            Content = msg.Content,
            IsAnnouncement = msg.IsAnnouncement,
            IsPinned = msg.IsPinned,
            CreatedAt = msg.CreatedAt
        };
    }
}

public class DeleteCircleMessageCommandHandler : IRequestHandler<DeleteCircleMessageCommand, bool>
{
    private readonly IEkubDbContext _context;

    public DeleteCircleMessageCommandHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(DeleteCircleMessageCommand request, CancellationToken cancellationToken)
    {
        var msg = await _context.CircleMessages
            .Include(m => m.Circle)
                .ThenInclude(c => c!.Members)
            .FirstOrDefaultAsync(m => m.Id == request.MessageId && m.CircleId == request.CircleId, cancellationToken)
            ?? throw new KeyNotFoundException("Message not found.");

        var isOrganizer = msg.Circle != null && (msg.Circle.CreatedByUserId == request.RequesterUserId ||
                          msg.Circle.Members.Any(cm => cm.UserId == request.RequesterUserId && cm.RoleInCircle == CircleRole.Organizer));

        if (msg.AuthorUserId != request.RequesterUserId && !isOrganizer)
        {
            throw new UnauthorizedAccessException("You can only delete your own messages unless you are the organizer.");
        }

        _context.CircleMessages.Remove(msg);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
