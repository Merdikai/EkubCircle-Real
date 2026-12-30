using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Commands.Rounds;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Application.DTOs.Rounds;
using EkubCircle.Domain.Entities;
using EkubCircle.Domain.Enums;

namespace EkubCircle.Application.Handlers.Rounds;

public class ExecutePayoutCommandHandler : IRequestHandler<ExecutePayoutCommand, PayoutResultDto>
{
    private readonly IEkubDbContext _context;

    public ExecutePayoutCommandHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<PayoutResultDto> Handle(ExecutePayoutCommand request, CancellationToken cancellationToken)
    {
        var round = await _context.Rounds
            .Include(r => r.Circle)
                .ThenInclude(c => c!.Members)
                    .ThenInclude(m => m.User)
            .Include(r => r.Circle)
                .ThenInclude(c => c!.Rounds)
            .Include(r => r.Payments)
            .Include(r => r.WinnerMember)
                .ThenInclude(rm => rm!.User)
            .FirstOrDefaultAsync(r => r.Id == request.RoundId, cancellationToken);

        if (round == null)
        {
            throw new KeyNotFoundException($"Round with ID {request.RoundId} was not found.");
        }

        var circle = round.Circle!;

        if (circle.CreatedByUserId != request.RequesterUserId)
        {
            var isOrganizer = circle.Members.Any(m => m.UserId == request.RequesterUserId && m.RoleInCircle == CircleRole.Organizer);
            if (!isOrganizer)
            {
                throw new UnauthorizedAccessException("Only the circle organizer can execute payouts.");
            }
        }

        if (round.Status != RoundStatus.Open && round.Status != RoundStatus.Drawn)
        {
            throw new InvalidOperationException($"Cannot execute payout for round with status '{round.Status}'. Only open or drawn rounds can be paid out.");
        }

        if (circle.Status == CircleStatus.Paused || circle.Status == CircleStatus.Cancelled)
        {
            throw new InvalidOperationException($"Cannot execute payout while circle is '{circle.Status}'.");
        }

        // Rule 1: 100% Verified Contribution Gate (every current member must have a Paid contribution)
        var confirmedContributions = round.Payments
            .Where(p => p.PaymentType == PaymentType.Contribution && p.Status == PaymentStatus.Paid)
            .ToList();
        var confirmedMemberIds = confirmedContributions.Select(p => p.MemberId).ToHashSet();
        var missingMembers = circle.Members.Where(m => !confirmedMemberIds.Contains(m.Id)).ToList();

        if (missingMembers.Count > 0)
        {
            throw new InvalidOperationException($"Cannot execute payout: Only {confirmedContributions.Count} of {circle.Members.Count} members have verified Paid contributions for Round {round.RoundNumber}.");
        }

        // Rule 2: Single Pot Receipt
        var receiver = round.WinnerMember;
        if (receiver == null)
        {
            throw new InvalidOperationException("No assigned recipient found for this round.");
        }

        if (receiver.HasReceived)
        {
            throw new InvalidOperationException($"Member '{receiver.User?.FullName}' has already received a pot payout in this circle.");
        }

        // Execute Payout with organizer service fee calculation (waive fee if organizer wins their own round)
        var now = DateTime.UtcNow;
        var totalPot = confirmedContributions.Sum(c => c.Amount);
        var receiverIsOrganizer = receiver.UserId == circle.CreatedByUserId;
        var feeAmount = (!receiverIsOrganizer && circle.OrganizerFeePercent > 0m)
            ? Math.Round(totalPot * circle.OrganizerFeePercent / 100m, 2)
            : 0m;
        var netPayout = Math.Max(0m, totalPot - feeAmount);
        var payoutRef = $"PAY-R{round.RoundNumber}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        round.PotAmount = totalPot;
        round.FeeAmount = feeAmount;
        round.NetPayoutAmount = netPayout;
        round.DisbursementReference = payoutRef;
        round.PaidOutAt = now;
        round.Status = RoundStatus.PaidOut;
        round.ConcurrencyVersion++;
        receiver.HasReceived = true;

        var payoutPayment = new Payment
        {
            RoundId = round.Id,
            MemberId = receiver.Id,
            Amount = netPayout,
            PaymentType = PaymentType.Payout,
            PaymentMethod = "Wallet",
            TransactionReference = payoutRef,
            Status = PaymentStatus.Paid,
            Notes = feeAmount > 0
                ? $"Pot payout for Round {round.RoundNumber} to {receiver.User?.FullName} (Gross: {totalPot:N2} ETB, Organizer Fee: {feeAmount:N2} ETB)"
                : $"Pot payout for Round {round.RoundNumber} to {receiver.User?.FullName}",
            PaidAt = now,
            RecordedByUserId = request.RequesterUserId,
            VerifiedByUserId = request.RequesterUserId,
            VerifiedAt = now
        };

        _context.Payments.Add(payoutPayment);

        // Advance to next round or complete circle
        var nextRound = circle.Rounds.FirstOrDefault(r => r.RoundNumber == round.RoundNumber + 1);
        if (nextRound != null)
        {
            nextRound.Status = RoundStatus.Open;
        }
        else
        {
            circle.Status = CircleStatus.Completed;
            circle.CompletedAt = now;
            foreach (var m in circle.Members.Where(m => m.User != null))
            {
                m.User!.CompletedCirclesCount++;
                m.User!.ConcurrencyVersion++;
            }
        }

        var receiverDisplayName = !string.IsNullOrWhiteSpace(receiver.User?.FullName)
            ? receiver.User.FullName
            : $"Member #{receiver.MemberOrder}";

        // Notify recipient with actual net payout received
        _context.Notifications.Add(new Notification
        {
            UserId = receiver.UserId,
            Type = "PayoutCompleted",
            Title = "Pot Disbursed To You!",
            Message = feeAmount > 0
                ? $"Congratulations! Your net payout of {netPayout:N2} ETB (gross {totalPot:N2} ETB minus {feeAmount:N2} ETB organizer fee) for Round #{round.RoundNumber} of '{circle.Name}' has been disbursed (Ref: {payoutRef})."
                : $"Congratulations! The pot of {netPayout:N2} ETB for Round #{round.RoundNumber} of '{circle.Name}' has been disbursed to you (Ref: {payoutRef}).",
            RelatedEntityId = circle.Id,
            CreatedAt = now
        });

        // Notify other circle members
        foreach (var m in circle.Members.Where(m => m.UserId != receiver.UserId))
        {
            _context.Notifications.Add(new Notification
            {
                UserId = m.UserId,
                Type = "PayoutCompleted",
                Title = "Round Completed",
                Message = $"Round #{round.RoundNumber} net payout of {netPayout:N2} ETB in '{circle.Name}' was successfully disbursed to {receiverDisplayName}.",
                RelatedEntityId = circle.Id,
                CreatedAt = now
            });
        }

        // Credit winner's wallet with net payout and record linked immutable transaction
        if (receiver.User != null)
        {
            receiver.User.WalletBalance += netPayout;
            receiver.User.ConcurrencyVersion++;
            _context.WalletTransactions.Add(new WalletTransaction
            {
                UserId = receiver.UserId,
                TransactionType = WalletTransactionType.Payout,
                Amount = netPayout,
                BalanceAfter = receiver.User.WalletBalance,
                Channel = "Wallet",
                Category = circle.Name,
                Title = $"Round #{round.RoundNumber} Pot Payout Received",
                ReferenceCode = $"WLT-{payoutRef}",
                Notes = feeAmount > 0 ? $"Gross {totalPot:N2} ETB minus {feeAmount:N2} ETB organizer fee" : null,
                RelatedCircleId = circle.Id,
                CreatedAt = now
            });
        }

        // Credit organizer commission fee if configured and organizer != receiver
        if (feeAmount > 0m)
        {
            var organizerUser = await _context.Users.FindAsync(new object[] { circle.CreatedByUserId }, cancellationToken);
            if (organizerUser != null)
            {
                organizerUser.WalletBalance += feeAmount;
                organizerUser.ConcurrencyVersion++;
                _context.WalletTransactions.Add(new WalletTransaction
                {
                    UserId = organizerUser.Id,
                    TransactionType = WalletTransactionType.Fee,
                    Amount = feeAmount,
                    BalanceAfter = organizerUser.WalletBalance,
                    Channel = "Wallet",
                    Category = circle.Name,
                    Title = $"Round #{round.RoundNumber} Organizer Fee ({circle.OrganizerFeePercent:0.##}%)",
                    ReferenceCode = $"FEE-{payoutRef}",
                    RelatedCircleId = circle.Id,
                    CreatedAt = now
                });
            }
        }

        _context.AuditLogs.Add(new AuditLog
        {
            CircleId = circle.Id,
            ActorUserId = request.RequesterUserId,
            ActorName = circle.Members.FirstOrDefault(m => m.UserId == request.RequesterUserId)?.User?.FullName ?? "Organizer",
            Action = "PAYOUT_EXECUTED",
            EntityType = "Round",
            EntityId = round.Id,
            Summary = $"Disbursed Round #{round.RoundNumber} net pot of {netPayout:N2} ETB (Gross: {totalPot:N2}, Fee: {feeAmount:N2}) to {receiverDisplayName} (Ref: {payoutRef}). Circle status: {circle.Status}.",
            Severity = AuditSeverity.Success,
            CreatedAt = now
        });

        await _context.SaveChangesAsync(cancellationToken);

        return new PayoutResultDto
        {
            RoundId = round.Id,
            RoundNumber = round.RoundNumber,
            PotAmount = totalPot,
            FeeAmount = feeAmount,
            NetPayoutAmount = netPayout,
            TransactionReference = payoutRef,
            ReceiverMemberId = receiver.Id,
            ReceiverName = receiver.User?.FullName ?? string.Empty,
            PaidOutAt = round.PaidOutAt.Value,
            RoundStatus = round.Status,
            CircleStatus = circle.Status,
            NextRoundNumber = nextRound?.RoundNumber,
            Message = feeAmount > 0
                ? $"Payout of {netPayout:N2} ETB disbursed to {receiver.User?.FullName} (after {feeAmount:N2} ETB organizer fee)."
                : $"Payout of {netPayout:N2} ETB successfully disbursed to {receiver.User?.FullName}."
        };
    }
}
