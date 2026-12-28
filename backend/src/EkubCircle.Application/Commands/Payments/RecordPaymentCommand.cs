using MediatR;
using EkubCircle.Application.DTOs.Payments;

namespace EkubCircle.Application.Commands.Payments;

public record RecordPaymentCommand(
    int RecordedByUserId,
    int RoundId,
    int MemberId,
    decimal Amount,
    string PaymentMethod = "Cash",
    string? Notes = null,
    bool IsLate = false,
    string? ReceiptUrl = null
) : IRequest<PaymentDto>;

public record VerifyPaymentCommand(int PaymentId, int RequesterUserId) : IRequest<PaymentDto>;

public record RejectPaymentCommand(int PaymentId, int RequesterUserId, string? Reason = null) : IRequest<PaymentDto>;
