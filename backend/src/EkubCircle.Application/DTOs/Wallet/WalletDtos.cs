namespace EkubCircle.Application.DTOs.Wallet;

public class WalletSummaryDto
{
    public decimal Balance { get; set; }
    public decimal TotalDeposited { get; set; }
    public decimal TotalWithdrawn { get; set; }
    public decimal TotalContributed { get; set; }
    public decimal TotalPayoutsReceived { get; set; }
    public decimal TotalRefunded { get; set; }
    public decimal TotalFeesPaidOrEarned { get; set; }
    public List<WalletTransactionDto> Transactions { get; set; } = new();
}

public class WalletTransactionDto
{
    public int Id { get; set; }
    public string TransactionType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public string Channel { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string ReferenceCode { get; set; } = string.Empty;
    public string? DestinationAccount { get; set; }
    public string? Notes { get; set; }
    public int? RelatedCircleId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class WalletActionRequestDto
{
    public decimal Amount { get; set; }
    public string Channel { get; set; } = "Telebirr";
    public string? DestinationAccount { get; set; }
    public string? Notes { get; set; }
}
