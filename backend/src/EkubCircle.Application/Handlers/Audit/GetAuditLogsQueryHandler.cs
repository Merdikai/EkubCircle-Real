using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Application.DTOs.Audit;
using EkubCircle.Application.Queries.Audit;

namespace EkubCircle.Application.Handlers.Audit;

public class GetAuditLogsQueryHandler : IRequestHandler<GetAuditLogsQuery, List<AuditLogDto>>
{
    private readonly IEkubDbContext _context;

    public GetAuditLogsQueryHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<List<AuditLogDto>> Handle(GetAuditLogsQuery request, CancellationToken cancellationToken)
    {
        var take = Math.Clamp(request.Limit, 1, 200);
        var query = _context.AuditLogs.AsNoTracking().AsQueryable();

        if (request.CircleId.HasValue && request.CircleId.Value > 0)
        {
            var isAllowed = await _context.Circles
                .AnyAsync(c => c.Id == request.CircleId.Value &&
                               (c.CreatedByUserId == request.UserId || c.Members.Any(m => m.UserId == request.UserId)),
                    cancellationToken);

            if (!isAllowed)
            {
                throw new UnauthorizedAccessException("You are not authorized to view audit logs for this circle.");
            }

            query = query.Where(a => a.CircleId == request.CircleId.Value);
        }
        else
        {
            var userCircleIds = await _context.Circles
                .Where(c => c.CreatedByUserId == request.UserId || c.Members.Any(m => m.UserId == request.UserId))
                .Select(c => c.Id)
                .ToListAsync(cancellationToken);

            query = query.Where(a => a.ActorUserId == request.UserId || (a.CircleId.HasValue && userCircleIds.Contains(a.CircleId.Value)));
        }

        if (!string.IsNullOrWhiteSpace(request.Severity))
        {
            var sev = request.Severity.Trim();
            query = query.Where(a => a.Severity == sev);
        }

        if (!string.IsNullOrWhiteSpace(request.Action))
        {
            var act = request.Action.Trim().ToUpperInvariant();
            query = query.Where(a => a.Action.Contains(act));
        }

        return await query
            .OrderByDescending(a => a.CreatedAt)
            .Take(take)
            .Select(a => new AuditLogDto
            {
                Id = a.Id,
                CircleId = a.CircleId,
                ActorUserId = a.ActorUserId,
                ActorName = a.ActorName,
                Action = a.Action,
                EntityType = a.EntityType,
                EntityId = a.EntityId,
                Summary = a.Summary,
                Severity = a.Severity,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }
}
