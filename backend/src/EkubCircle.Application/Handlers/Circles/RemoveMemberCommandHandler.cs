using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Commands.Circles;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Domain.Entities;
using EkubCircle.Domain.Enums;

namespace EkubCircle.Application.Handlers.Circles;

public class RemoveMemberCommandHandler : IRequestHandler<RemoveMemberCommand, Unit>
{
    private readonly IEkubDbContext _context;

    public RemoveMemberCommandHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(RemoveMemberCommand request, CancellationToken cancellationToken)
    {
        var circle = await _context.Circles
            .Include(c => c.Members)
                .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(c => c.Id == request.CircleId, cancellationToken);

        if (circle == null)
        {
            throw new KeyNotFoundException($"Circle with ID {request.CircleId} was not found.");
        }

        var isOrganizer = circle.CreatedByUserId == request.RequesterUserId ||
                          circle.Members.Any(m => m.UserId == request.RequesterUserId && m.RoleInCircle == CircleRole.Organizer);
        if (!isOrganizer)
        {
            throw new UnauthorizedAccessException("Only the circle organizer can remove members.");
        }

        if (circle.Status != CircleStatus.Forming)
        {
            throw new InvalidOperationException($"Cannot remove members from circle with status '{circle.Status}'.");
        }

        var member = circle.Members.FirstOrDefault(m => m.Id == request.MemberId);
        if (member == null)
        {
            throw new KeyNotFoundException($"Member with ID {request.MemberId} was not found in this circle.");
        }

        if (member.UserId == circle.CreatedByUserId)
        {
            throw new InvalidOperationException("The circle organizer cannot be removed from the circle.");
        }

        var removedName = member.User?.FullName ?? $"Member #{member.MemberOrder}";
        _context.CircleMembers.Remove(member);

        // Re-order remaining members sequentially 1..N
        var remainingMembers = circle.Members
            .Where(m => m.Id != member.Id)
            .OrderBy(m => m.MemberOrder <= 0 ? int.MaxValue : m.MemberOrder)
            .ThenBy(m => m.JoinedAt)
            .ToList();

        for (int i = 0; i < remainingMembers.Count; i++)
        {
            remainingMembers[i].MemberOrder = i + 1;
        }

        var actor = circle.Members.FirstOrDefault(m => m.UserId == request.RequesterUserId)?.User;
        _context.AuditLogs.Add(new AuditLog
        {
            CircleId = circle.Id,
            ActorUserId = request.RequesterUserId,
            ActorName = actor?.FullName ?? "Organizer",
            Action = "MEMBER_REMOVED",
            EntityType = "CircleMember",
            EntityId = circle.Id,
            Summary = $"Removed {removedName} from forming circle and re-indexed remaining {remainingMembers.Count} members.",
            Severity = AuditSeverity.Warning,
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
