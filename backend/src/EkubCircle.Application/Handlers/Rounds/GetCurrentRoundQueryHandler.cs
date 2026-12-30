using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Application.DTOs.Rounds;
using EkubCircle.Application.Queries.Rounds;
using EkubCircle.Domain.Enums;

namespace EkubCircle.Application.Handlers.Rounds;

public class GetCurrentRoundQueryHandler : IRequestHandler<GetCurrentRoundQuery, CurrentRoundDto>
{
    private readonly IEkubDbContext _context;

    public GetCurrentRoundQueryHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<CurrentRoundDto> Handle(GetCurrentRoundQuery request, CancellationToken cancellationToken)
    {
        var circle = await _context.Circles
            .AsNoTracking()
            .Include(c => c.Members)
                .ThenInclude(m => m.User)
            .Include(c => c.Rounds)
                .ThenInclude(r => r.Payments)
            .Include(c => c.Rounds)
                .ThenInclude(r => r.WinnerMember)
                    .ThenInclude(rm => rm!.User)
            .FirstOrDefaultAsync(c => c.Id == request.CircleId, cancellationToken);

        if (circle == null)
        {
            throw new KeyNotFoundException($"Circle with ID {request.CircleId} was not found.");
        }

        var isMember = circle.Members.Any(m => m.UserId == request.UserId);
        if (!isMember && circle.CreatedByUserId != request.UserId)
        {
            throw new UnauthorizedAccessException("You are not authorized to view rounds for this circle.");
        }

        var activeRound = circle.Rounds.FirstOrDefault(r => r.Status == RoundStatus.Open);
        if (activeRound == null)
        {
            // If none open, check for the latest round
            activeRound = circle.Rounds.OrderByDescending(r => r.RoundNumber).FirstOrDefault();
        }

        if (activeRound == null)
        {
            throw new InvalidOperationException("No rounds exist for this circle. The circle has not been started.");
        }

        var normalPayments = activeRound.Payments
            .Where(p => p.PaymentType == PaymentType.Contribution)
            .ToList();
        var confirmedPayments = normalPayments
            .Where(p => p.Status == PaymentStatus.Paid)
            .ToList();
        var totalMembers = circle.Members.Count;
        var paidCount = confirmedPayments.Count;
        var isReady = paidCount >= totalMembers && totalMembers > 0 && activeRound.Status == RoundStatus.Open;
        var currentPot = confirmedPayments.Sum(p => p.Amount);
        var targetPot = totalMembers * circle.ContributionAmount;
        var feeAmount = activeRound.Status == RoundStatus.PaidOut
            ? activeRound.FeeAmount
            : Math.Round(targetPot * circle.OrganizerFeePercent / 100m, 2);
        var netPayoutAmount = activeRound.Status == RoundStatus.PaidOut
            ? activeRound.NetPayoutAmount
            : Math.Max(0m, targetPot - feeAmount);

        var receiver = activeRound.WinnerMember;

        var memberDtos = circle.Members
            .OrderBy(m => m.MemberOrder)
            .Select(m =>
            {
                var payment = normalPayments
                    .OrderByDescending(p => p.PaidAt)
                    .ThenByDescending(p => p.Id)
                    .FirstOrDefault(p => p.MemberId == m.Id);
                return new CurrentRoundMemberDto
                {
                    MemberId = m.Id,
                    UserId = m.UserId,
                    FullName = m.User?.FullName ?? string.Empty,
                    Email = m.User?.Email ?? string.Empty,
                    MemberOrder = m.MemberOrder,
                    HasReceived = m.HasReceived,
                    HasPaidThisRound = payment != null && payment.Status == PaymentStatus.Paid,
                    PaymentId = payment?.Id,
                    PaymentStatus = payment?.Status,
                    AmountPaid = payment?.Amount,
                    PenaltyAmount = payment?.PenaltyAmount,
                    PaidAt = payment?.PaidAt,
                    PaymentMethod = payment?.PaymentMethod,
                    TransactionReference = payment?.TransactionReference,
                    ReceiptUrl = payment?.ReceiptUrl,
                    Notes = payment?.Notes,
                    RejectionReason = payment?.RejectionReason,
                    IsLate = payment?.IsLate ?? false
                };
            }).ToList();

        return new CurrentRoundDto
        {
            RoundId = activeRound.Id,
            CircleId = circle.Id,
            CircleName = circle.Name,
            RoundNumber = activeRound.RoundNumber,
            TotalRounds = circle.Rounds.Count,
            Status = activeRound.Status,
            DueDate = activeRound.DueDate,
            DrawnAt = activeRound.DrawnAt,
            PaidOutAt = activeRound.PaidOutAt,
            WinnerConfirmedAt = activeRound.WinnerConfirmedAt,
            DisbursementReference = activeRound.DisbursementReference,
            ReceiverMemberId = receiver?.Id ?? 0,
            ReceiverFullName = receiver?.User?.FullName ?? string.Empty,
            ReceiverEmail = receiver?.User?.Email ?? string.Empty,
            ReceiverMemberOrder = receiver?.MemberOrder ?? 0,
            ContributionAmount = circle.ContributionAmount,
            TargetPotAmount = targetPot,
            CurrentPotAmount = currentPot,
            FeeAmount = feeAmount,
            NetPayoutAmount = netPayoutAmount,
            TotalMembers = totalMembers,
            PaidCount = paidCount,
            IsReadyForPayout = isReady,
            Members = memberDtos
        };
    }
}
