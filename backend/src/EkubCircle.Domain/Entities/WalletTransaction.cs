using System.Text.Json.Serialization;

namespace EkubCircle.Domain.Entities;

public class WalletTransaction
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string TransactionType { get; set; } = "Deposit"; // Deposit, Withdrawal, Contribution, Payout
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public string Channel { get; set; } = "Cash"; // Cash, Telebirr, Chapa, CBEBirr, BankTransfer
    public string Category { get; set; } = "Wallet";
    public string Title { get; set; } = string.Empty;
    public string ReferenceCode { get; set; } = string.Empty;
    public string? DestinationAccount { get; set; }
    public string? Notes { get; set; }
    public int? RelatedCircleId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [JsonIgnore]
    public User? User { get; set; }
}
