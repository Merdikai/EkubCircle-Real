using MediatR;
using EkubCircle.Application.DTOs.Wallet;

namespace EkubCircle.Application.Commands.Wallet;

public record DepositWalletCommand(int UserId, decimal Amount, string Channel, string? Notes) : IRequest<WalletTransactionDto>;
public record WithdrawWalletCommand(int UserId, decimal Amount, string Channel, string? Notes) : IRequest<WalletTransactionDto>;
