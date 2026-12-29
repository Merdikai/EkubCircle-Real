using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Application.DTOs.Circles;
using EkubCircle.Application.Queries.Circles;

namespace EkubCircle.Application.Handlers.Circles;

public class GetUserCirclesQueryHandler : IRequestHandler<GetUserCirclesQuery, List<CircleDto>>
{
    private readonly IEkubDbContext _context;

    public GetUserCirclesQueryHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<List<CircleDto>> Handle(GetUserCirclesQuery request, CancellationToken cancellationToken)
    {
        var query = _context.Circles
            .AsNoTracking()
            .Include(c => c.CreatedByUser)
            .Include(c => c.Members)
            .Include(c => c.Rounds)
                .ThenInclude(r => r.Payments)
            .Where(c => c.CreatedByUserId == request.UserId || c.Members.Any(m => m.UserId == request.UserId))
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            query = query.Where(c => c.Status.ToLower() == request.Status.Trim().ToLower());
        }

        var circles = await query
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(cancellationToken);

        return circles.Select(c =>
        {
            var openRound = c.Rounds.FirstOrDefault(r => r.Status == EkubCircle.Domain.Enums.RoundStatus.Open);
            var totalSaved = c.Rounds.SelectMany(r => r.Payments)
                .Where(p => p.PaymentType == EkubCircle.Domain.Enums.PaymentType.Contribution && p.Status == EkubCircle.Domain.Enums.PaymentStatus.Paid)
                .Sum(p => p.Amount);
            return new CircleDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                Category = c.Category,
                IsPublic = c.IsPublic,
                InviteCode = c.InviteCode,
                MaxMembers = c.MaxMembers,
                ContributionAmount = c.ContributionAmount,
                GracePeriodHours = c.GracePeriodHours,
                LateFeePercent = c.LateFeePercent,
                OrganizerFeePercent = c.OrganizerFeePercent,
                MeetingLocation = c.MeetingLocation,
                Rules = c.Rules,
                MeetingLabel = c.MeetingLabel,
                Status = c.Status,
                CreatedByUserId = c.CreatedByUserId,
                CreatedByUserName = c.CreatedByUser?.FullName ?? string.Empty,
                CreatedAt = c.CreatedAt,
                StartedAt = c.StartedAt,
                PausedAt = c.PausedAt,
                CancelledAt = c.CancelledAt,
                CompletedAt = c.CompletedAt,
                MemberCount = c.Members.Count,
                TotalRounds = c.Rounds.Count,
                CurrentRoundNumber = openRound?.RoundNumber ?? 0,
                TotalSaved = totalSaved,
                NextDueDate = openRound?.DueDate,
                NextContributionDays = openRound?.DueDate.HasValue == true
                    ? Math.Max(0, (int)Math.Ceiling((openRound.DueDate.Value - DateTime.UtcNow).TotalDays))
                    : null,
                IsCurrentUserMember = true
            };
        }).ToList();
    }
}
