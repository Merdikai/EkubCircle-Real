using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Commands.Wallet;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Application.DTOs.Wallet;
using EkubCircle.Application.Queries.Wallet;
using EkubCircle.Domain.Entities;
using EkubCircle.Domain.Enums;

namespace EkubCircle.Application.Handlers.Wallet;

public class GetWalletSummaryQueryHandler : IRequestHandler<GetWalletSummaryQuery, WalletSummaryDto>
{
    private readonly IEkubDbContext _context;

    public GetWalletSummaryQueryHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<WalletSummaryDto> Handle(GetWalletSummaryQuery request, CancellationToken cancellationToken)
    {
        var user = await _context.Users.FindAsync(new object[] { request.UserId }, cancellationToken)
            ?? throw new KeyNotFoundException("User not found.");

        var allTx = await _context.WalletTransactions
            .AsNoTracking()
            .Where(t => t.UserId == request.UserId)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);

        var filtered = string.IsNullOrWhiteSpace(request.TypeFilter) || request.TypeFilter.Equals("All", StringComparison.OrdinalIgnoreCase)
            ? allTx
            : allTx.Where(t => t.TransactionType.Equals(request.TypeFilter.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

        return new WalletSummaryDto
        {
            Balance = user.WalletBalance,
            TotalDeposited = allTx.Where(t => t.TransactionType == WalletTransactionType.Deposit).Sum(t => t.Amount),
            TotalWithdrawn = Math.Abs(allTx.Where(t => t.TransactionType == WalletTransactionType.Withdrawal).Sum(t => t.Amount)),
            TotalContributed = Math.Abs(allTx.Where(t => t.TransactionType == WalletTransactionType.Contribution).Sum(t => t.Amount)),
            TotalPayoutsReceived = allTx.Where(t => t.TransactionType == WalletTransactionType.Payout).Sum(t => t.Amount),
            TotalRefunded = allTx.Where(t => t.TransactionType == WalletTransactionType.Refund).Sum(t => t.Amount),
            TotalFeesPaidOrEarned = allTx.Where(t => t.TransactionType == WalletTransactionType.Fee).Sum(t => t.Amount),
            Transactions = filtered.Select(t => new WalletTransactionDto
            {
                Id = t.Id,
                TransactionType = t.TransactionType,
                Amount = t.Amount,
                BalanceAfter = t.BalanceAfter,
                Channel = t.Channel,
                Category = t.Category,
                Title = t.Title,
                ReferenceCode = t.ReferenceCode,
                DestinationAccount = t.DestinationAccount,
                Notes = t.Notes,
                RelatedCircleId = t.RelatedCircleId,
                CreatedAt = t.CreatedAt
            }).ToList()
        };
    }
}

public class DepositWalletCommandHandler : IRequestHandler<DepositWalletCommand, WalletTransactionDto>
{
    private readonly IEkubDbContext _context;

    public DepositWalletCommandHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<WalletTransactionDto> Handle(DepositWalletCommand request, CancellationToken cancellationToken)
    {
        if (request.Amount <= 0 || request.Amount > 1_000_000m)
            throw new ArgumentException("Deposit amount must be between 1 and 1,000,000 ETB.");

        var user = await _context.Users.FindAsync(new object[] { request.UserId }, cancellationToken)
            ?? throw new KeyNotFoundException("User not found.");

        user.WalletBalance += request.Amount;
        user.ConcurrencyVersion++;
        var channel = string.IsNullOrWhiteSpace(request.Channel) ? "Telebirr" : request.Channel.Trim();
        if (channel.Length > 40) throw new ArgumentException("Channel name cannot exceed 40 characters.");
        if (request.Notes?.Length > 500) throw new ArgumentException("Notes cannot exceed 500 characters.");
        var dest = string.IsNullOrWhiteSpace(request.DestinationAccount) ? null : request.DestinationAccount.Trim();
        if (dest?.Length > 120) throw new ArgumentException("Destination account cannot exceed 120 characters.");
        var refCode = $"WLT-DEP-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        var tx = new WalletTransaction
        {
            UserId = user.Id,
            TransactionType = WalletTransactionType.Deposit,
            Amount = request.Amount,
            BalanceAfter = user.WalletBalance,
            Channel = channel,
            Category = "Top-Up",
            Title = $"Deposit via {channel}",
            ReferenceCode = refCode,
            DestinationAccount = dest,
            Notes = request.Notes?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _context.WalletTransactions.Add(tx);
        _context.AuditLogs.Add(new AuditLog
        {
            ActorUserId = user.Id,
            ActorName = user.FullName,
            Action = "WALLET_DEPOSIT",
            EntityType = "WalletTransaction",
            Summary = $"Deposited {request.Amount:N2} ETB via {channel} (Ref: {refCode}).",
            Severity = AuditSeverity.Info,
            CreatedAt = DateTime.UtcNow
        });
        _context.Notifications.Add(new Notification
        {
            UserId = user.Id,
            Type = "WalletDeposit",
            Title = "Wallet Top-Up Confirmed",
            Message = $"ETB {request.Amount:N2} deposited via {channel} (Ref: {refCode}).",
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync(cancellationToken);

        return new WalletTransactionDto
        {
            Id = tx.Id,
            TransactionType = tx.TransactionType,
            Amount = tx.Amount,
            BalanceAfter = tx.BalanceAfter,
            Channel = tx.Channel,
            Category = tx.Category,
            Title = tx.Title,
            ReferenceCode = tx.ReferenceCode,
            DestinationAccount = tx.DestinationAccount,
            Notes = tx.Notes,
            RelatedCircleId = tx.RelatedCircleId,
            CreatedAt = tx.CreatedAt
        };
    }
}

public class WithdrawWalletCommandHandler : IRequestHandler<WithdrawWalletCommand, WalletTransactionDto>
{
    private readonly IEkubDbContext _context;

    public WithdrawWalletCommandHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<WalletTransactionDto> Handle(WithdrawWalletCommand request, CancellationToken cancellationToken)
    {
        if (request.Amount <= 0)
            throw new ArgumentException("Withdrawal amount must be greater than zero.");

        var user = await _context.Users.FindAsync(new object[] { request.UserId }, cancellationToken)
            ?? throw new KeyNotFoundException("User not found.");

        if (request.Amount > user.WalletBalance)
            throw new InvalidOperationException($"Insufficient wallet balance ({user.WalletBalance:N2} ETB available).");

        user.WalletBalance -= request.Amount;
        user.ConcurrencyVersion++;
        var channel = string.IsNullOrWhiteSpace(request.Channel) ? "BankTransfer" : request.Channel.Trim();
        if (channel.Length > 40) throw new ArgumentException("Channel name cannot exceed 40 characters.");
        if (request.Notes?.Length > 500) throw new ArgumentException("Notes cannot exceed 500 characters.");
        var dest = string.IsNullOrWhiteSpace(request.DestinationAccount) ? null : request.DestinationAccount.Trim();
        if (dest?.Length > 120) throw new ArgumentException("Destination account cannot exceed 120 characters.");
        var refCode = $"WLT-WDR-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        var tx = new WalletTransaction
        {
            UserId = user.Id,
            TransactionType = WalletTransactionType.Withdrawal,
            Amount = -request.Amount,
            BalanceAfter = user.WalletBalance,
            Channel = channel,
            Category = "Cashout",
            Title = $"Withdrawal to {channel}",
            ReferenceCode = refCode,
            DestinationAccount = dest,
            Notes = request.Notes?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _context.WalletTransactions.Add(tx);
        _context.AuditLogs.Add(new AuditLog
        {
            ActorUserId = user.Id,
            ActorName = user.FullName,
            Action = "WALLET_WITHDRAWAL",
            EntityType = "WalletTransaction",
            Summary = $"Withdrew {request.Amount:N2} ETB to {channel} (Ref: {refCode}).",
            Severity = AuditSeverity.Info,
            CreatedAt = DateTime.UtcNow
        });
        _context.Notifications.Add(new Notification
        {
            UserId = user.Id,
            Type = "WalletWithdrawal",
            Title = "Withdrawal Processed",
            Message = $"ETB {request.Amount:N2} withdrawn to {channel} (Ref: {refCode}).",
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync(cancellationToken);

        return new WalletTransactionDto
        {
            Id = tx.Id,
            TransactionType = tx.TransactionType,
            Amount = tx.Amount,
            BalanceAfter = tx.BalanceAfter,
            Channel = tx.Channel,
            Category = tx.Category,
            Title = tx.Title,
            ReferenceCode = tx.ReferenceCode,
            DestinationAccount = tx.DestinationAccount,
            Notes = tx.Notes,
            RelatedCircleId = tx.RelatedCircleId,
            CreatedAt = tx.CreatedAt
        };
    }
}
