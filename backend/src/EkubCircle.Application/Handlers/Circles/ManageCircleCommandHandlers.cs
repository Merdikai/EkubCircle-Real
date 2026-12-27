using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Commands.Circles;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Application.DTOs.Circles;
using EkubCircle.Domain.Entities;
using EkubCircle.Domain.Enums;

namespace EkubCircle.Application.Handlers.Circles;

public class UpdateCircleCommandHandler : IRequestHandler<UpdateCircleCommand, CircleDetailDto>
{
    private readonly IEkubDbContext _context;

    public UpdateCircleCommandHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<CircleDetailDto> Handle(UpdateCircleCommand request, CancellationToken cancellationToken)
    {
        var circle = await _context.Circles
            .Include(c => c.CreatedByUser)
            .Include(c => c.Members)
                .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(c => c.Id == request.CircleId, cancellationToken)
            ?? throw new KeyNotFoundException($"Circle with ID {request.CircleId} was not found.");

        var isOrganizer = circle.CreatedByUserId == request.RequesterUserId ||
                          circle.Members.Any(m => m.UserId == request.RequesterUserId && m.RoleInCircle == CircleRole.Organizer);
        if (!isOrganizer)
        {
            throw new UnauthorizedAccessException("Only the circle organizer can update circle settings.");
        }

        if (circle.Status != CircleStatus.Forming && circle.Status != CircleStatus.Draft)
        {
            throw new InvalidOperationException("Circle rules and contribution amounts are locked after the circle starts.");
        }

        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ArgumentException("Circle name is required.");

        if (request.ContributionAmount <= 0)
            throw new ArgumentException("Contribution amount must be positive.");

        circle.Name = request.Name.Trim();
        circle.Description = request.Description?.Trim();
        circle.Category = string.IsNullOrWhiteSpace(request.Category) ? CircleCategory.Community : request.Category.Trim();
        circle.IsPublic = request.IsPublic;
        circle.ContributionAmount = request.ContributionAmount;
        circle.MeetingLabel = string.IsNullOrWhiteSpace(request.MeetingLabel) ? circle.MeetingLabel : request.MeetingLabel.Trim();
        circle.MaxMembers = Math.Max(circle.Members.Count, Math.Max(2, request.MaxMembers));

        var actor = await _context.Users.FindAsync(new object[] { request.RequesterUserId }, cancellationToken);
        _context.AuditLogs.Add(new AuditLog
        {
            CircleId = circle.Id,
            ActorUserId = request.RequesterUserId,
            ActorName = actor?.FullName ?? "Organizer",
            Action = "CIRCLE_UPDATED",
            EntityType = "Circle",
            EntityId = circle.Id,
            Summary = $"Updated circle settings for '{circle.Name}' ({circle.ContributionAmount:N2} ETB, {circle.Category}).",
            Severity = AuditSeverity.Info,
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync(cancellationToken);

        return new CircleDetailDto
        {
            Id = circle.Id,
            Name = circle.Name,
            Description = circle.Description,
            Category = circle.Category,
            IsPublic = circle.IsPublic,
            MaxMembers = circle.MaxMembers,
            ContributionAmount = circle.ContributionAmount,
            MeetingLabel = circle.MeetingLabel,
            Status = circle.Status,
            CreatedByUserId = circle.CreatedByUserId,
            CreatedByUserName = circle.CreatedByUser?.FullName ?? string.Empty,
            CreatedAt = circle.CreatedAt,
            StartedAt = circle.StartedAt,
            CompletedAt = circle.CompletedAt,
            MemberCount = circle.Members.Count,
            IsCurrentUserMember = circle.Members.Any(m => m.UserId == request.RequesterUserId),
            Members = circle.Members.OrderBy(m => m.MemberOrder).Select(m => new CircleMemberDto
            {
                Id = m.Id,
                UserId = m.UserId,
                FullName = m.User?.FullName ?? string.Empty,
                Email = m.User?.Email ?? string.Empty,
                MemberOrder = m.MemberOrder,
                RoleInCircle = m.RoleInCircle,
                HasReceived = m.HasReceived,
                JoinedAt = m.JoinedAt
            }).ToList()
        };
    }
}

public class DeleteCircleCommandHandler : IRequestHandler<DeleteCircleCommand, bool>
{
    private readonly IEkubDbContext _context;

    public DeleteCircleCommandHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(DeleteCircleCommand request, CancellationToken cancellationToken)
    {
        var circle = await _context.Circles
            .Include(c => c.Members)
            .FirstOrDefaultAsync(c => c.Id == request.CircleId, cancellationToken)
            ?? throw new KeyNotFoundException($"Circle with ID {request.CircleId} was not found.");

        if (circle.CreatedByUserId != request.RequesterUserId)
        {
            throw new UnauthorizedAccessException("Only the circle creator can delete this circle.");
        }

        if (circle.Status != CircleStatus.Forming && circle.Status != CircleStatus.Draft)
        {
            throw new InvalidOperationException("Cannot delete an active or completed Ekub circle. Audit history is immutable.");
        }

        _context.Circles.Remove(circle);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
