using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Application.DTOs.Circles;
using EkubCircle.Domain.Entities;
using EkubCircle.Domain.Enums;

namespace EkubCircle.Application.Commands.Circles;

public record ReorderMembersRequestDto(List<int> OrderedMemberIds);

public record ReorderMembersCommand(int CircleId, int RequesterUserId, List<int> OrderedMemberIds) : IRequest<List<CircleMemberDto>>;

public class ReorderMembersCommandHandler : IRequestHandler<ReorderMembersCommand, List<CircleMemberDto>>
{
    private readonly IEkubDbContext _context;

    public ReorderMembersCommandHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<List<CircleMemberDto>> Handle(ReorderMembersCommand request, CancellationToken cancellationToken)
    {
        var circle = await _context.Circles
            .Include(c => c.Members).ThenInclude(m => m.User)
            .FirstOrDefaultAsync(c => c.Id == request.CircleId, cancellationToken)
            ?? throw new KeyNotFoundException($"Circle with ID {request.CircleId} was not found.");

        var isOrganizer = circle.CreatedByUserId == request.RequesterUserId ||
                          circle.Members.Any(m => m.UserId == request.RequesterUserId && m.RoleInCircle == CircleRole.Organizer);
        if (!isOrganizer)
            throw new UnauthorizedAccessException("Only the circle organizer can reorder members.");

        if (circle.Status != CircleStatus.Forming && circle.Status != CircleStatus.Draft)
            throw new InvalidOperationException("Payout order is locked once the circle starts.");

        var ids = request.OrderedMemberIds ?? new List<int>();
        if (ids.Count != circle.Members.Count || ids.Distinct().Count() != circle.Members.Count)
            throw new ArgumentException("OrderedMemberIds must contain every current circle member ID exactly once.");

        var memberMap = circle.Members.ToDictionary(m => m.Id);
        for (int i = 0; i < ids.Count; i++)
        {
            if (!memberMap.TryGetValue(ids[i], out var member))
                throw new ArgumentException($"Member ID {ids[i]} does not belong to this circle.");
            member.MemberOrder = i + 1;
        }

        var actor = await _context.Users.FindAsync(new object[] { request.RequesterUserId }, cancellationToken);
        _context.AuditLogs.Add(new AuditLog
        {
            CircleId = circle.Id,
            ActorUserId = request.RequesterUserId,
            ActorName = actor?.FullName ?? "Organizer",
            Action = "MEMBER_ORDER_UPDATED",
            EntityType = "Circle",
            EntityId = circle.Id,
            Summary = $"Reordered payout turn rotation for {circle.Members.Count} members in '{circle.Name}'.",
            Severity = AuditSeverity.Info,
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync(cancellationToken);

        return circle.Members.OrderBy(m => m.MemberOrder).Select(m => new CircleMemberDto
        {
            Id = m.Id,
            UserId = m.UserId,
            FullName = m.User?.FullName ?? string.Empty,
            Email = m.User?.Email ?? string.Empty,
            MemberOrder = m.MemberOrder,
            RoleInCircle = m.RoleInCircle,
            HasReceived = m.HasReceived,
            JoinedAt = m.JoinedAt
        }).ToList();
    }
}
