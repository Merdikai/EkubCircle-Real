using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Commands.Payments;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Application.DTOs.Payments;
using EkubCircle.Domain.Entities;
using EkubCircle.Domain.Enums;

namespace EkubCircle.Application.Handlers.Payments;

public class RecordPaymentCommandHandler : IRequestHandler<RecordPaymentCommand, PaymentDto>
{
    private readonly IEkubDbContext _context;

    public RecordPaymentCommandHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<PaymentDto> Handle(RecordPaymentCommand request, CancellationToken cancellationToken)
    {
        var round = await _context.Rounds
            .Include(r => r.Circle)
                .ThenInclude(c => c!.Members)
            .Include(r => r.Payments)
            .FirstOrDefaultAsync(r => r.Id == request.RoundId, cancellationToken);

        if (round == null)
        {
            throw new KeyNotFoundException($"Round with ID {request.RoundId} was not found.");
        }

        if (round.Circle == null)
        {
            throw new InvalidOperationException("Round does not have an associated circle.");
        }

        var circle = round.Circle;
        var member = circle.Members.FirstOrDefault(m => m.Id == request.MemberId);
        if (member == null)
        {
            throw new KeyNotFoundException($"Member with ID {request.MemberId} is not a member of circle '{circle.Name}'.");
        }

        // Real-world Ekub rule: Organizer/Creator can record any member's payment,
        // AND a member can pay their own contribution directly!
        var isOrganizer = circle.CreatedByUserId == request.RecordedByUserId ||
                          circle.Members.Any(m => m.UserId == request.RecordedByUserId && m.RoleInCircle == CircleRole.Organizer);
        var isSelfPayment = member.UserId == request.RecordedByUserId;

        if (!isOrganizer && !isSelfPayment)
        {
            throw new UnauthorizedAccessException("Only the circle organizer or the member paying their own contribution can record this payment.");
        }

        if (round.Status != RoundStatus.Open)
        {
            throw new InvalidOperationException($"Cannot record payments for round with status '{round.Status}'. Only open rounds accept payments.");
        }

        if (circle.Status == CircleStatus.Paused || circle.Status == CircleStatus.Cancelled)
        {
            throw new InvalidOperationException($"Cannot record payments while circle is '{circle.Status}'.");
        }

        if (request.Amount != circle.ContributionAmount)
        {
            throw new ArgumentException($"Payment amount ({request.Amount:N2}) must equal the fixed contribution amount ({circle.ContributionAmount:N2}).");
        }

        var existingContribution = round.Payments
            .Where(p => p.MemberId == request.MemberId && p.PaymentType == PaymentType.Contribution)
            .OrderByDescending(p => p.PaidAt)
            .FirstOrDefault();
        if (existingContribution != null && existingContribution.Status != PaymentStatus.Rejected && existingContribution.Status != PaymentStatus.Failed)
        {
            throw new InvalidOperationException("Member has already submitted or paid a contribution for this round.");
        }
        // Preserve rejected/failed rows for immutable audit trail (filtered unique index allows resubmission)

        var allowedMethods = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Cash", "Wallet", "Telebirr", "Chapa", "CBEBirr", "BankTransfer"
        };
        var method = string.IsNullOrWhiteSpace(request.PaymentMethod) ? "Cash" : request.PaymentMethod.Trim();
        if (!allowedMethods.Contains(method))
        {
            throw new ArgumentException($"Unsupported payment method '{method}'. Allowed values: Cash, Wallet, Telebirr, Chapa, CBEBirr, BankTransfer.");
        }
        var isWallet = method.Equals("Wallet", StringComparison.OrdinalIgnoreCase);

        if (request.Notes?.Length > 500)
        {
            throw new ArgumentException("Payment notes cannot exceed 500 characters.");
        }

        // Security rule: organizers cannot debit another member's wallet without consent.
        if (isWallet && !isSelfPayment)
        {
            throw new UnauthorizedAccessException("Organizers cannot debit another member's wallet. The member must self-pay from their wallet.");
        }

        // Validate optional receipt URL scheme
        string? safeReceiptUrl = null;
        if (!string.IsNullOrWhiteSpace(request.ReceiptUrl))
        {
            var trimmedUrl = request.ReceiptUrl.Trim();
            if (!Uri.TryCreate(trimmedUrl, UriKind.Absolute, out var uri) || (uri.Scheme != "https" && uri.Scheme != "http"))
            {
                throw new ArgumentException("Receipt URL must be a valid http or https link.");
            }
            safeReceiptUrl = trimmedUrl;
        }

        if (request.ReceiptUrl?.Trim().Length > 500)
        {
            throw new ArgumentException("Receipt URL cannot exceed 500 characters.");
        }

        var prefix = method.Length >= 3 ? method[..3].ToUpperInvariant() : "PAY";
        var txRef = $"{prefix}-R{round.RoundNumber}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var memberUser = await _context.Users.FindAsync(new object[] { member.UserId }, cancellationToken);
        var actorUser = await _context.Users.FindAsync(new object[] { request.RecordedByUserId }, cancellationToken);

        // Auto-detect late payment respecting circle grace period and calculate late fee penalty
        var now = DateTime.UtcNow;
        var graceCutoff = round.DueDate?.AddHours(Math.Max(0, circle.GracePeriodHours));
        var isLate = request.IsLate || (graceCutoff.HasValue && now > graceCutoff.Value);
        var penaltyAmount = (isLate && circle.LateFeePercent > 0m)
            ? Math.Round(request.Amount * circle.LateFeePercent / 100m, 2)
            : 0m;

        // Instant settlement for organizer-recorded payments or self-pay Wallet debits.
        // External self-payments stay Pending until the organizer verifies proof/receipt.
        var initialStatus = (isOrganizer || isWallet) ? PaymentStatus.Paid : PaymentStatus.Pending;

        // If paying from internal Ekub Wallet, verify funds and atomically debit + record transaction
        if (isWallet)
        {
            if (memberUser == null)
                throw new KeyNotFoundException("Member user account not found.");
            var totalWalletDebit = request.Amount + penaltyAmount;
            if (memberUser.WalletBalance < totalWalletDebit)
                throw new InvalidOperationException($"Insufficient wallet balance ({memberUser.WalletBalance:N2} ETB available; {totalWalletDebit:N2} ETB required). Top up your wallet or pick Telebirr/Chapa.");

            memberUser.WalletBalance -= totalWalletDebit;
            memberUser.ConcurrencyVersion++;
            _context.WalletTransactions.Add(new WalletTransaction
            {
                UserId = memberUser.Id,
                TransactionType = WalletTransactionType.Contribution,
                Amount = -totalWalletDebit,
                BalanceAfter = memberUser.WalletBalance,
                Channel = "Wallet",
                Category = circle.Name,
                Title = penaltyAmount > 0
                    ? $"Round #{round.RoundNumber} Contribution + Late Fee ({circle.Name})"
                    : $"Round #{round.RoundNumber} Contribution ({circle.Name})",
                ReferenceCode = $"WLT-{txRef}",
                Notes = request.Notes?.Trim(),
                RelatedCircleId = circle.Id,
                CreatedAt = now
            });
        }

        var payment = new Payment
        {
            RoundId = request.RoundId,
            MemberId = request.MemberId,
            Amount = request.Amount,
            PenaltyAmount = penaltyAmount,
            PaymentType = PaymentType.Contribution,
            PaymentMethod = method,
            TransactionReference = txRef,
            ReceiptUrl = safeReceiptUrl,
            Status = initialStatus,
            Notes = request.Notes?.Trim(),
            IsLate = isLate,
            PaidAt = now,
            RecordedByUserId = request.RecordedByUserId,
            VerifiedByUserId = initialStatus == PaymentStatus.Paid ? request.RecordedByUserId : null,
            VerifiedAt = initialStatus == PaymentStatus.Paid ? now : null
        };

        _context.Payments.Add(payment);

        if (initialStatus == PaymentStatus.Paid)
        {
            if (isLate && memberUser != null)
            {
                memberUser.LatePaymentCount++;
                memberUser.ConcurrencyVersion++;
            }

            // Keep round pot total synchronized without double-counting the newly tracked payment
            round.PotAmount = round.Payments
                .Where(p => p.PaymentType == PaymentType.Contribution && p.Status == PaymentStatus.Paid)
                .Sum(p => p.Amount);
            round.ConcurrencyVersion++;
        }

        if (initialStatus == PaymentStatus.Pending)
        {
            var organizerId = circle.Members.FirstOrDefault(m => m.RoleInCircle == CircleRole.Organizer)?.UserId ?? circle.CreatedByUserId;
            _context.Notifications.Add(new Notification
            {
                UserId = organizerId,
                Type = "PaymentPendingVerification",
                Title = "Payment Awaiting Verification",
                Message = $"{memberUser?.FullName ?? "A member"} submitted {payment.Amount:N2} ETB via {method} for Round #{round.RoundNumber} of '{circle.Name}' (Ref: {txRef}).",
                RelatedEntityId = circle.Id,
                CreatedAt = now
            });
        }
        else
        {
            _context.Notifications.Add(new Notification
            {
                UserId = member.UserId,
                Type = "PaymentReceived",
                Title = "Contribution Confirmed",
                Message = $"Your contribution of {payment.Amount:N2} ETB{(penaltyAmount > 0 ? $" (+ {penaltyAmount:N2} ETB late fee)" : "")} for Round #{round.RoundNumber} of '{circle.Name}' has been recorded via {method} (Ref: {txRef}).",
                RelatedEntityId = circle.Id,
                CreatedAt = now
            });
        }

        _context.AuditLogs.Add(new AuditLog
        {
            CircleId = circle.Id,
            ActorUserId = request.RecordedByUserId,
            ActorName = actorUser?.FullName ?? (isOrganizer ? "Organizer" : "Member"),
            Action = initialStatus == PaymentStatus.Pending ? "PAYMENT_SUBMITTED_PENDING" : "PAYMENT_RECORDED",
            EntityType = "Payment",
            EntityId = round.Id,
            Summary = $"{(initialStatus == PaymentStatus.Pending ? "Submitted pending" : "Recorded")} {payment.Amount:N2} ETB from {memberUser?.FullName ?? $"Member #{member.MemberOrder}"} for Round #{round.RoundNumber} via {method} (Ref: {txRef}){(payment.IsLate ? $" [Late, Fee: {penaltyAmount:N2}]" : "")}.",
            Severity = payment.IsLate ? AuditSeverity.Warning : AuditSeverity.Info,
            CreatedAt = now
        });

        await _context.SaveChangesAsync(cancellationToken);

        return new PaymentDto
        {
            Id = payment.Id,
            RoundId = payment.RoundId,
            RoundNumber = round.RoundNumber,
            MemberId = payment.MemberId,
            MemberName = memberUser?.FullName ?? string.Empty,
            Amount = payment.Amount,
            PenaltyAmount = payment.PenaltyAmount,
            PaymentType = payment.PaymentType,
            ChanceCount = payment.ChanceCount,
            Status = payment.Status,
            PaymentMethod = payment.PaymentMethod,
            TransactionReference = payment.TransactionReference,
            ReceiptUrl = payment.ReceiptUrl,
            Notes = payment.Notes,
            RejectionReason = payment.RejectionReason,
            IsLate = payment.IsLate,
            PaidAt = payment.PaidAt,
            VerifiedByUserId = payment.VerifiedByUserId,
            VerifiedAt = payment.VerifiedAt
        };
    }
}
