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

        if (request.Amount != circle.ContributionAmount)
        {
            throw new ArgumentException($"Payment amount ({request.Amount:N2}) must equal the fixed contribution amount ({circle.ContributionAmount:N2}).");
        }

        var alreadyPaid = round.Payments.Any(p => p.MemberId == request.MemberId && p.PaymentType == PaymentType.Contribution);
        if (alreadyPaid)
        {
            throw new InvalidOperationException("Member has already made a contribution for this round.");
        }

        var method = string.IsNullOrWhiteSpace(request.PaymentMethod) ? "Cash" : request.PaymentMethod.Trim();
        var txRef = $"{(method.Length >= 3 ? method[..3].ToUpper() : "PAY")}-R{round.RoundNumber}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";
        var memberUser = await _context.Users.FindAsync(new object[] { member.UserId }, cancellationToken);
        var actorUser = await _context.Users.FindAsync(new object[] { request.RecordedByUserId }, cancellationToken);

        // If paying from internal Ekub Wallet, verify funds and atomically debit + record transaction
        if (method.Equals("Wallet", StringComparison.OrdinalIgnoreCase))
        {
            if (memberUser == null)
                throw new KeyNotFoundException("Member user account not found.");
            if (memberUser.WalletBalance < request.Amount)
                throw new InvalidOperationException($"Insufficient wallet balance ({memberUser.WalletBalance:N2} ETB available; {request.Amount:N2} ETB required). Top up your wallet or pick Telebirr/Chapa.");

            memberUser.WalletBalance -= request.Amount;
            _context.WalletTransactions.Add(new WalletTransaction
            {
                UserId = memberUser.Id,
                TransactionType = WalletTransactionType.Contribution,
                Amount = -request.Amount,
                BalanceAfter = memberUser.WalletBalance,
                Channel = "Wallet",
                Category = circle.Name,
                Title = $"Round #{round.RoundNumber} Contribution ({circle.Name})",
                ReferenceCode = $"WLT-{txRef}",
                Notes = request.Notes?.Trim(),
                RelatedCircleId = circle.Id,
                CreatedAt = DateTime.UtcNow
            });
        }

        // Auto-detect late payment if past the round due date
        var isLate = request.IsLate || (round.DueDate.HasValue && DateTime.UtcNow > round.DueDate.Value);

        var payment = new Payment
        {
            RoundId = request.RoundId,
            MemberId = request.MemberId,
            Amount = request.Amount,
            PaymentType = PaymentType.Contribution,
            PaymentMethod = method,
            TransactionReference = txRef,
            Notes = request.Notes?.Trim(),
            IsLate = isLate,
            PaidAt = DateTime.UtcNow,
            RecordedByUserId = request.RecordedByUserId
        };

        _context.Payments.Add(payment);

        // Keep round pot total accurately synchronized in DB
        round.PotAmount = round.Payments.Where(p => p.PaymentType == PaymentType.Contribution).Sum(p => p.Amount) + payment.Amount;

        _context.Notifications.Add(new Notification
        {
            UserId = member.UserId,
            Type = "PaymentReceived",
            Title = "Contribution Confirmed",
            Message = $"Your contribution of {payment.Amount:N2} ETB for Round #{round.RoundNumber} of '{circle.Name}' has been recorded via {method} (Ref: {txRef}).",
            RelatedEntityId = circle.Id,
            CreatedAt = DateTime.UtcNow
        });

        _context.AuditLogs.Add(new AuditLog
        {
            CircleId = circle.Id,
            ActorUserId = request.RecordedByUserId,
            ActorName = actorUser?.FullName ?? "Organizer",
            Action = "PAYMENT_RECORDED",
            EntityType = "Payment",
            EntityId = round.Id,
            Summary = $"Recorded {payment.Amount:N2} ETB from {memberUser?.FullName ?? $"Member #{member.MemberOrder}"} for Round #{round.RoundNumber} via {method} (Ref: {txRef}){(payment.IsLate ? " [Late]" : "")}.",
            Severity = payment.IsLate ? AuditSeverity.Warning : AuditSeverity.Info,
            CreatedAt = DateTime.UtcNow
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
            PaymentType = payment.PaymentType,
            PaymentMethod = payment.PaymentMethod,
            TransactionReference = payment.TransactionReference,
            Notes = payment.Notes,
            IsLate = payment.IsLate,
            PaidAt = payment.PaidAt
        };
    }
}
