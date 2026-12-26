using MediatR;
using EkubCircle.Application.DTOs.Wallet;

namespace EkubCircle.Application.Queries.Wallet;

public record GetWalletSummaryQuery(int UserId, string? TypeFilter = null) : IRequest<WalletSummaryDto>;
