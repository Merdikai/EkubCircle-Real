using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Commands.Payments;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Application.DTOs.Payments;
using EkubCircle.Domain.Entities;
using EkubCircle.Domain.Enums;

namespace EkubCircle.Application.Handlers.Payments;

public class VerifyPaymentCommandHandler : IRequestHandler<VerifyPaymentCommand, PaymentDto>
{
    private readonly IEkubDbContext _context;

    public VerifyPaymentCommandHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<PaymentDto> Handle(VerifyPaymentCommand request, CancellationToken cancellationToken)
    {
        var payment = await _context.Payments
            .Include(p => p.Round)
                .ThenInclude(r => r!.Circle)
                    .ThenInclude(c => c!.Members)
            .Include(p => p.Round)
                .ThenInclude(r => r!.Payments)
            .Include(p => p.Member)
                .ThenInclude(m => m!.User)
            .FirstOrDefaultAsync(p => p.Id == request.PaymentId, cancellationToken)
            ?? throw new KeyNotFoundException($"Payment with ID {request.PaymentId} was not found.");

        var round = payment.Round ?? throw new InvalidOperationException("Payment is not linked to a round.");
        var circle = round.Circle ?? throw new InvalidOperationException("Round is not linked to a circle.");

        var isOrganizer = circle.CreatedByUserId == request.RequesterUserId ||
                          circle.Members.Any(m => m.UserId == request.RequesterUserId && m.RoleInCircle == CircleRole.Organizer);
        if (!isOrganizer)
        {
            throw new UnauthorizedAccessException("Only the circle organizer can verify pending payments.");
        }

        if (payment.Status != PaymentStatus.Pending)
        {
            throw new InvalidOperationException($"Only pending payments can be verified (current status: {payment.Status}).");
        }

        if (circle.Status == CircleStatus.Paused || circle.Status == CircleStatus.Cancelled)
        {
            throw new InvalidOperationException($"Cannot verify payments while circle is '{circle.Status}'.");
        }

        if (round.Status != RoundStatus.Open)
        {
            throw new InvalidOperationException($"Cannot verify payments for round with status '{round.Status}'. Only open rounds accept verifications.");
        }

        var now = DateTime.UtcNow;
        payment.Status = PaymentStatus.Paid;
        payment.VerifiedByUserId = request.RequesterUserId;
        payment.VerifiedAt = now;
        payment.RejectionReason = null;

        if (payment.IsLate && payment.Member?.User != null)
        {
            payment.Member.User.LatePaymentCount++;
        }

        round.PotAmount = round.Payments
            .Where(p => p.PaymentType == PaymentType.Contribution && p.Status == PaymentStatus.Paid)
            .Sum(p => p.Amount);
        round.ConcurrencyVersion++;

        var actor = await _context.Users.FindAsync(new object[] { request.RequesterUserId }, cancellationToken);

        _context.Notifications.Add(new Notification
        {
            UserId = payment.Member!.UserId,
            Type = "PaymentVerified",
            Title = "Payment Verified",
            Message = $"Your contribution of {payment.Amount:N2} ETB for Round #{round.RoundNumber} of '{circle.Name}' has been verified by {actor?.FullName ?? "the organizer"}.",
            RelatedEntityId = circle.Id,
            CreatedAt = now
        });

        _context.AuditLogs.Add(new AuditLog
        {
            CircleId = circle.Id,
            ActorUserId = request.RequesterUserId,
            ActorName = actor?.FullName ?? "Organizer",
            Action = "PAYMENT_VERIFIED",
            EntityType = "Payment",
            EntityId = payment.Id,
            Summary = $"Verified {payment.Amount:N2} ETB from {payment.Member.User?.FullName ?? "member"} for Round #{round.RoundNumber} (Ref: {payment.TransactionReference}).",
            Severity = AuditSeverity.Success,
            CreatedAt = now
        });

        await _context.SaveChangesAsync(cancellationToken);

        return new PaymentDto
        {
            Id = payment.Id,
            RoundId = payment.RoundId,
            RoundNumber = round.RoundNumber,
            MemberId = payment.MemberId,
            MemberName = payment.Member.User?.FullName ?? string.Empty,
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

public class RejectPaymentCommandHandler : IRequestHandler<RejectPaymentCommand, PaymentDto>
{
    private readonly IEkubDbContext _context;

    public RejectPaymentCommandHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<PaymentDto> Handle(RejectPaymentCommand request, CancellationToken cancellationToken)
    {
        var payment = await _context.Payments
            .Include(p => p.Round)
                .ThenInclude(r => r!.Circle)
                    .ThenInclude(c => c!.Members)
            .Include(p => p.Member)
                .ThenInclude(m => m!.User)
            .FirstOrDefaultAsync(p => p.Id == request.PaymentId, cancellationToken)
            ?? throw new KeyNotFoundException($"Payment with ID {request.PaymentId} was not found.");

        var round = payment.Round ?? throw new InvalidOperationException("Payment is not linked to a round.");
        var circle = round.Circle ?? throw new InvalidOperationException("Round is not linked to a circle.");

        var isOrganizer = circle.CreatedByUserId == request.RequesterUserId ||
                          circle.Members.Any(m => m.UserId == request.RequesterUserId && m.RoleInCircle == CircleRole.Organizer);
        if (!isOrganizer)
        {
            throw new UnauthorizedAccessException("Only the circle organizer can reject pending payments.");
        }

        if (payment.Status != PaymentStatus.Pending)
        {
            throw new InvalidOperationException($"Only pending payments can be rejected (current status: {payment.Status}).");
        }

        var now = DateTime.UtcNow;
        var reason = string.IsNullOrWhiteSpace(request.Reason) ? "Payment proof could not be verified." : request.Reason.Trim();
        payment.Status = PaymentStatus.Rejected;
        payment.RejectionReason = reason;
        payment.VerifiedByUserId = request.RequesterUserId;
        payment.VerifiedAt = now;

        var actor = await _context.Users.FindAsync(new object[] { request.RequesterUserId }, cancellationToken);

        _context.Notifications.Add(new Notification
        {
            UserId = payment.Member!.UserId,
            Type = "PaymentRejected",
            Title = "Payment Rejected",
            Message = $"Your payment for Round #{round.RoundNumber} of '{circle.Name}' was rejected: {reason} Please resubmit with valid reference.",
            RelatedEntityId = circle.Id,
            CreatedAt = now
        });

        _context.AuditLogs.Add(new AuditLog
        {
            CircleId = circle.Id,
            ActorUserId = request.RequesterUserId,
            ActorName = actor?.FullName ?? "Organizer",
            Action = "PAYMENT_REJECTED",
            EntityType = "Payment",
            EntityId = payment.Id,
            Summary = $"Rejected pending payment from {payment.Member.User?.FullName ?? "member"} for Round #{round.RoundNumber}: {reason}",
            Severity = AuditSeverity.Warning,
            CreatedAt = now
        });

        await _context.SaveChangesAsync(cancellationToken);

        return new PaymentDto
        {
            Id = payment.Id,
            RoundId = payment.RoundId,
            RoundNumber = round.RoundNumber,
            MemberId = payment.MemberId,
            MemberName = payment.Member.User?.FullName ?? string.Empty,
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
