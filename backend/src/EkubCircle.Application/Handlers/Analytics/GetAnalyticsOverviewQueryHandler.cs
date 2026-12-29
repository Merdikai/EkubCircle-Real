using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Application.DTOs.Analytics;
using EkubCircle.Application.Queries.Analytics;
using EkubCircle.Domain.Enums;

namespace EkubCircle.Application.Handlers.Analytics;

public class GetAnalyticsOverviewQueryHandler : IRequestHandler<GetAnalyticsOverviewQuery, AnalyticsOverviewDto>
{
    private readonly IEkubDbContext _context;

    public GetAnalyticsOverviewQueryHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<AnalyticsOverviewDto> Handle(GetAnalyticsOverviewQuery request, CancellationToken cancellationToken)
    {
        var user = await _context.Users.FindAsync(new object[] { request.UserId }, cancellationToken)
            ?? throw new KeyNotFoundException("User not found.");

        var circles = await _context.Circles
            .AsNoTracking()
            .Include(c => c.Members)
            .Include(c => c.Rounds)
                .ThenInclude(r => r.Payments)
            .Where(c => c.CreatedByUserId == request.UserId || c.Members.Any(m => m.UserId == request.UserId))
            .ToListAsync(cancellationToken);

        var allPayments = circles
            .SelectMany(c => c.Rounds)
            .SelectMany(r => r.Payments)
            .Where(p => p.PaymentType == PaymentType.Normal && p.Status == PaymentStatus.Paid)
            .ToList();

        var totalPaymentsCount = allPayments.Count;
        var latePaymentsCount = allPayments.Count(p => p.IsLate);
        var onTimeRate = totalPaymentsCount > 0
            ? Math.Round(((totalPaymentsCount - latePaymentsCount) / (double)totalPaymentsCount) * 100.0, 1)
            : 100.0;

        var totalContributed = allPayments.Sum(p => p.Amount);
        var totalPayoutsDisbursed = circles
            .SelectMany(c => c.Rounds)
            .Where(r => r.Status == RoundStatus.PaidOut)
            .Sum(r => r.NetPayoutAmount > 0 ? r.NetPayoutAmount : r.PotAmount);

        var userMemberIds = circles
            .SelectMany(c => c.Members)
            .Where(m => m.UserId == request.UserId)
            .Select(m => m.Id)
            .ToHashSet();

        var totalReceivedByUser = circles
            .SelectMany(c => c.Rounds)
            .Where(r => r.Status == RoundStatus.PaidOut && r.WinnerMemberId.HasValue && userMemberIds.Contains(r.WinnerMemberId.Value))
            .Sum(r => r.NetPayoutAmount > 0 ? r.NetPayoutAmount : r.PotAmount);

        var methodGroups = allPayments
            .GroupBy(p => string.IsNullOrWhiteSpace(p.PaymentMethod) ? "Cash" : p.PaymentMethod)
            .Select(g => new PaymentMethodBreakdownDto
            {
                Method = g.Key,
                Count = g.Count(),
                TotalAmount = g.Sum(x => x.Amount),
                Percentage = totalContributed > 0 ? Math.Round((double)(g.Sum(x => x.Amount) / totalContributed * 100m), 1) : 0
            })
            .OrderByDescending(m => m.TotalAmount)
            .ToList();

        var circleProgress = circles
            .OrderByDescending(c => c.CreatedAt)
            .Select(c =>
            {
                var completed = c.Rounds.Count(r => r.Status == RoundStatus.PaidOut);
                var total = c.Rounds.Count;
                return new CircleProgressAnalyticsDto
                {
                    CircleId = c.Id,
                    Name = c.Name,
                    Category = c.Category,
                    Status = c.Status,
                    CompletedRounds = completed,
                    TotalRounds = total,
                    CompletionPercent = total > 0 ? Math.Round((completed / (double)total) * 100.0, 1) : 0,
                    TotalPotValue = c.ContributionAmount * Math.Max(1, c.Members.Count)
                };
            })
            .ToList();

        var now = DateTime.UtcNow;
        var monthlyVolume = new List<MonthlyVolumeDto>();
        for (int i = 3; i >= 0; i--)
        {
            var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-i);
            var monthEnd = monthStart.AddMonths(1);
            var contribs = allPayments.Where(p => p.PaidAt >= monthStart && p.PaidAt < monthEnd).Sum(p => p.Amount);
            var payouts = circles.SelectMany(c => c.Rounds)
                .Where(r => r.Status == RoundStatus.PaidOut && r.DrawnAt >= monthStart && r.DrawnAt < monthEnd)
                .Sum(r => r.NetPayoutAmount > 0 ? r.NetPayoutAmount : r.PotAmount);

            monthlyVolume.Add(new MonthlyVolumeDto
            {
                Label = monthStart.ToString("MMM yyyy"),
                Contributions = contribs,
                Payouts = payouts
            });
        }

        return new AnalyticsOverviewDto
        {
            TotalCircles = circles.Count,
            ActiveCircles = circles.Count(c => c.Status == CircleStatus.Active),
            FormingCircles = circles.Count(c => c.Status == CircleStatus.Forming),
            CompletedCircles = circles.Count(c => c.Status == CircleStatus.Completed),
            TotalContributed = totalContributed,
            TotalPayoutsDisbursed = totalPayoutsDisbursed,
            TotalReceivedByUser = totalReceivedByUser,
            OnTimePaymentRate = onTimeRate,
            TotalPaymentsRecorded = totalPaymentsCount,
            LatePaymentsCount = latePaymentsCount,
            WalletBalance = user.WalletBalance,
            PaymentMethods = methodGroups,
            CircleProgress = circleProgress,
            MonthlyVolume = monthlyVolume
        };
    }
}
