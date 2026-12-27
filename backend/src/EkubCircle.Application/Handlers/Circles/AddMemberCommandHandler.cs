using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Commands.Circles;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Application.DTOs.Circles;
using EkubCircle.Domain.Entities;
using EkubCircle.Domain.Enums;

namespace EkubCircle.Application.Handlers.Circles;

public class AddMemberCommandHandler : IRequestHandler<AddMemberCommand, CircleMemberDto>
{
    private readonly IEkubDbContext _context;

    public AddMemberCommandHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<CircleMemberDto> Handle(AddMemberCommand request, CancellationToken cancellationToken)
    {
        var circle = await _context.Circles
            .Include(c => c.Members)
            .FirstOrDefaultAsync(c => c.Id == request.CircleId, cancellationToken);

        if (circle == null)
        {
            throw new KeyNotFoundException($"Circle with ID {request.CircleId} was not found.");
        }

        if (circle.CreatedByUserId != request.RequesterUserId)
        {
            var isOrganizer = circle.Members.Any(m => m.UserId == request.RequesterUserId && m.RoleInCircle == CircleRole.Organizer);
            if (!isOrganizer)
            {
                throw new UnauthorizedAccessException("Only the circle organizer can add members.");
            }
        }

        if (circle.Status != CircleStatus.Forming)
        {
            throw new InvalidOperationException($"Cannot add members to circle with status '{circle.Status}'. Roster is locked once active.");
        }

        if (circle.Members.Count >= circle.MaxMembers)
        {
            throw new InvalidOperationException($"Circle has reached its maximum capacity of {circle.MaxMembers} members.");
        }

        var normalizedEmail = request.MemberEmail.Trim().ToLowerInvariant();
        var userToAdd = await _context.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail, cancellationToken);

        if (userToAdd == null)
        {
            throw new KeyNotFoundException($"User with email '{request.MemberEmail}' is not registered in the system.");
        }

        if (circle.Members.Any(m => m.UserId == userToAdd.Id))
        {
            throw new InvalidOperationException($"User '{request.MemberEmail}' is already a member of this circle.");
        }

        var nextOrder = circle.Members.Any() ? circle.Members.Max(m => m.MemberOrder) + 1 : 1;
        var member = new CircleMember
        {
            CircleId = circle.Id,
            UserId = userToAdd.Id,
            MemberOrder = nextOrder,
            RoleInCircle = CircleRole.Member,
            HasReceived = false,
            JoinedAt = DateTime.UtcNow
        };

        _context.CircleMembers.Add(member);

        _context.Notifications.Add(new Notification
        {
            UserId = userToAdd.Id,
            Type = "MemberAdded",
            Title = "Added to Ekub Circle",
            Message = $"You were added to '{circle.Name}' (Turn Order #{nextOrder}).",
            RelatedEntityId = circle.Id,
            CreatedAt = DateTime.UtcNow
        });

        var actor = await _context.Users.FindAsync(new object[] { request.RequesterUserId }, cancellationToken);
        _context.AuditLogs.Add(new AuditLog
        {
            CircleId = circle.Id,
            ActorUserId = request.RequesterUserId,
            ActorName = actor?.FullName ?? "Organizer",
            Action = "MEMBER_ADDED",
            EntityType = "CircleMember",
            EntityId = circle.Id,
            Summary = $"Added {userToAdd.FullName} ({userToAdd.Email}) as member #{nextOrder}.",
            Severity = AuditSeverity.Info,
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync(cancellationToken);

        return new CircleMemberDto
        {
            Id = member.Id,
            UserId = userToAdd.Id,
            FullName = userToAdd.FullName,
            Email = userToAdd.Email,
            MemberOrder = member.MemberOrder,
            RoleInCircle = member.RoleInCircle,
            HasReceived = member.HasReceived,
            JoinedAt = member.JoinedAt
        };
    }
}
