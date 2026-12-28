namespace EkubCircle.Application.DTOs.Payments;

public class RecordPaymentRequestDto
{
    public int RoundId { get; set; }
    public int MemberId { get; set; }
    public int? CircleMemberId { get; set; }
    public int EffectiveMemberId => MemberId > 0 ? MemberId : (CircleMemberId ?? 0);
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = "Cash";
    public string? Notes { get; set; }
    public bool IsLate { get; set; } = false;
    public int ChanceCount { get; set; } = 1;
    public string Status { get; set; } = "Paid";
    public string? ReceiptUrl { get; set; }
}

public class RejectPaymentRequestDto
{
    public string? Reason { get; set; }
}

public class PaymentDto
{
    public int Id { get; set; }
    public int RoundId { get; set; }
    public int RoundNumber { get; set; }
    public int MemberId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal PenaltyAmount { get; set; }
    public string PaymentType { get; set; } = string.Empty;
    public int ChanceCount { get; set; } = 1;
    public string Status { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = string.Empty;
    public string? TransactionReference { get; set; }
    public string? ReceiptUrl { get; set; }
    public string? Notes { get; set; }
    public string? RejectionReason { get; set; }
    public bool IsLate { get; set; }
    public DateTime? PaidAt { get; set; }
    public int? VerifiedByUserId { get; set; }
    public DateTime? VerifiedAt { get; set; }
}
