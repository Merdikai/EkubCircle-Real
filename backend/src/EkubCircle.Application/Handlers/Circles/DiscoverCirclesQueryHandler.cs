using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Application.DTOs.Circles;
using EkubCircle.Application.Queries.Circles;
using EkubCircle.Domain.Enums;

namespace EkubCircle.Application.Handlers.Circles;

public class DiscoverCirclesQueryHandler : IRequestHandler<DiscoverCirclesQuery, List<CircleDto>>
{
    private readonly IEkubDbContext _context;

    public DiscoverCirclesQueryHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<List<CircleDto>> Handle(DiscoverCirclesQuery request, CancellationToken cancellationToken)
    {
        var query = _context.Circles
            .Include(c => c.CreatedByUser)
            .Include(c => c.Members)
            .Include(c => c.JoinRequests)
            .Where(c => c.IsPublic && c.Status == CircleStatus.Forming && c.Members.Count < c.MaxMembers)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.Category) && !request.Category.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            var cat = request.Category.Trim().ToLower();
            query = query.Where(c => c.Category.ToLower() == cat);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var s = request.Search.Trim().ToLower();
            query = query.Where(c => c.Name.ToLower().Contains(s) || (c.Description != null && c.Description.ToLower().Contains(s)));
        }

        var circles = await query
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(cancellationToken);

        return circles.Select(c => new CircleDto
        {
            Id = c.Id,
            Name = c.Name,
            Description = c.Description,
            Category = c.Category,
            IsPublic = c.IsPublic,
            MaxMembers = c.MaxMembers,
            ContributionAmount = c.ContributionAmount,
            MeetingLocation = c.MeetingLocation,
            Rules = c.Rules,
            MeetingLabel = c.MeetingLabel,
            Status = c.Status,
            CreatedByUserId = c.CreatedByUserId,
            CreatedByUserName = c.CreatedByUser?.FullName ?? string.Empty,
            CreatedAt = c.CreatedAt,
            StartedAt = c.StartedAt,
            CompletedAt = c.CompletedAt,
            MemberCount = c.Members.Count,
            IsCurrentUserMember = c.Members.Any(m => m.UserId == request.UserId),
            HasPendingJoinRequest = c.JoinRequests.Any(jr => jr.RequestedUserId == request.UserId && jr.Status == JoinRequestStatus.Pending)
        }).ToList();
    }
}
