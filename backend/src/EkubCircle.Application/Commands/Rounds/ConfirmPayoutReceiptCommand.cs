using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Domain.Entities;
using EkubCircle.Domain.Enums;

namespace EkubCircle.Application.Commands.Rounds;

public record ConfirmPayoutReceiptCommand(int RoundId, int RequesterUserId) : IRequest<DateTime>;

public class ConfirmPayoutReceiptCommandHandler : IRequestHandler<ConfirmPayoutReceiptCommand, DateTime>
{
    private readonly IEkubDbContext _context;

    public ConfirmPayoutReceiptCommandHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<DateTime> Handle(ConfirmPayoutReceiptCommand request, CancellationToken cancellationToken)
    {
        var round = await _context.Rounds
            .Include(r => r.Circle)
            .Include(r => r.WinnerMember).ThenInclude(w => w!.User)
            .FirstOrDefaultAsync(r => r.Id == request.RoundId, cancellationToken)
            ?? throw new KeyNotFoundException($"Round with ID {request.RoundId} was not found.");

        if (round.Status != RoundStatus.PaidOut)
            throw new InvalidOperationException("Only paid-out rounds can be acknowledged by the winner.");

        if (round.WinnerMember == null || round.WinnerMember.UserId != request.RequesterUserId)
            throw new UnauthorizedAccessException("Only the round's payout winner can confirm receipt.");

        if (round.WinnerConfirmedAt.HasValue)
            return round.WinnerConfirmedAt.Value;

        var now = DateTime.UtcNow;
        round.WinnerConfirmedAt = now;

        _context.AuditLogs.Add(new AuditLog
        {
            CircleId = round.CircleId,
            ActorUserId = request.RequesterUserId,
            ActorName = round.WinnerMember.User?.FullName ?? "Winner",
            Action = "PAYOUT_ACKNOWLEDGED",
            EntityType = "Round",
            EntityId = round.Id,
            Summary = $"{round.WinnerMember.User?.FullName ?? "Winner"} confirmed receipt of Round #{round.RoundNumber} payout.",
            Severity = AuditSeverity.Success,
            CreatedAt = now
        });

        await _context.SaveChangesAsync(cancellationToken);
        return now;
    }
}
