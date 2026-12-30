using System.Security.Cryptography;
using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Commands.Rounds;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Application.DTOs.Rounds;
using EkubCircle.Domain.Entities;
using EkubCircle.Domain.Enums;

namespace EkubCircle.Application.Handlers.Rounds;

public class DrawRoundWinnerCommandHandler : IRequestHandler<DrawRoundWinnerCommand, DrawWinnerDto>
{
    private readonly IEkubDbContext _context;

    public DrawRoundWinnerCommandHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<DrawWinnerDto> Handle(DrawRoundWinnerCommand request, CancellationToken cancellationToken)
    {
        var round = await _context.Rounds
            .Include(r => r.Circle)
                .ThenInclude(c => c!.Members)
                    .ThenInclude(m => m.User)
            .Include(r => r.Circle)
                .ThenInclude(c => c!.Rounds)
            .Include(r => r.Payments)
            .FirstOrDefaultAsync(r => r.Id == request.RoundId, cancellationToken);

        if (round == null)
        {
            throw new KeyNotFoundException($"Round with ID {request.RoundId} was not found.");
        }

        var circle = round.Circle!;

        if (circle.CreatedByUserId != request.RequesterUserId)
        {
            var isOrganizer = circle.Members.Any(m => m.UserId == request.RequesterUserId && m.RoleInCircle == CircleRole.Organizer);
            if (!isOrganizer)
            {
                throw new UnauthorizedAccessException("Only the circle organizer can conduct the winner draw.");
            }
        }

        if (round.Status != RoundStatus.Open)
        {
            throw new InvalidOperationException($"Cannot draw winner for round with status '{round.Status}'. Only open rounds can draw a winner.");
        }

        if (circle.Status == CircleStatus.Paused || circle.Status == CircleStatus.Cancelled)
        {
            throw new InvalidOperationException($"Cannot draw winner while circle is '{circle.Status}'.");
        }

        // Prevent rigged re-draws once a fair draw has already been executed for this round
        if (round.DrawnAt.HasValue)
        {
            throw new InvalidOperationException($"Fair draw has already been completed for Round #{round.RoundNumber} on {round.DrawnAt.Value:u}. Re-draws are disabled to guarantee fairness.");
        }

        // Candidates: members who have NOT received pot AND who have CONFIRMED (Paid) contributions for this round
        var paidMemberIds = round.Payments
            .Where(p => p.PaymentType == PaymentType.Contribution && p.Status == PaymentStatus.Paid)
            .Select(p => p.MemberId)
            .ToHashSet();

        var eligibleMembers = circle.Members
            .Where(m => !m.HasReceived && paidMemberIds.Contains(m.Id))
            .ToList();

        if (eligibleMembers.Count == 0)
        {
            throw new InvalidOperationException("No eligible candidates found for draw. Members must have paid their contribution and not yet received a pot.");
        }

        // Cryptographically secure random selection
        var winnerIndex = RandomNumberGenerator.GetInt32(eligibleMembers.Count);
        var winner = eligibleMembers[winnerIndex];
        var previousReceiverId = round.WinnerMemberId;

        var drawnTimestamp = DateTime.UtcNow;

        // Real-world Ekub rotation integrity: if the drawn winner was scheduled for a future pending round,
        // swap that future round to the displaced member inside a transaction so the filtered unique index
        // IX_Rounds_CircleId_WinnerMemberId is never violated mid-update on SQLite or PostgreSQL.
        CircleMember? displacedMember = null;
        Round? displacedFutureRound = null;
        if (previousReceiverId.HasValue && previousReceiverId.Value != winner.Id)
        {
            displacedFutureRound = circle.Rounds
                .FirstOrDefault(r => r.Id != round.Id && r.Status == RoundStatus.Pending && r.WinnerMemberId == winner.Id);
            if (displacedFutureRound != null)
            {
                displacedMember = circle.Members.FirstOrDefault(m => m.Id == previousReceiverId.Value);
                if (displacedMember != null)
                {
                    _context.Notifications.Add(new Notification
                    {
                        UserId = displacedMember.UserId,
                        Type = "TurnSwapped",
                        Title = "Payout Turn Updated",
                        Message = $"Following the Round #{round.RoundNumber} fair draw in '{circle.Name}', your payout turn has been moved to Round #{displacedFutureRound.RoundNumber}.",
                        RelatedEntityId = circle.Id,
                        CreatedAt = drawnTimestamp
                    });
                }
            }
        }

        _context.Notifications.Add(new Notification
        {
            UserId = winner.UserId,
            Type = "FairDrawWon",
            Title = "Fair Draw Winner!",
            Message = $"Congratulations! You have been selected as the fair draw winner for Round #{round.RoundNumber} of '{circle.Name}'!",
            RelatedEntityId = circle.Id,
            CreatedAt = drawnTimestamp
        });

        foreach (var member in circle.Members.Where(m => m.UserId != winner.UserId && m.UserId != displacedMember?.UserId))
        {
            _context.Notifications.Add(new Notification
            {
                UserId = member.UserId,
                Type = "FairDrawCompleted",
                Title = "Round Draw Completed",
                Message = $"Fair draw for Round #{round.RoundNumber} of '{circle.Name}' selected {winner.User?.FullName ?? $"Member #{winner.MemberOrder}"}.",
                RelatedEntityId = circle.Id,
                CreatedAt = drawnTimestamp
            });
        }

        _context.AuditLogs.Add(new AuditLog
        {
            CircleId = circle.Id,
            ActorUserId = request.RequesterUserId,
            ActorName = circle.Members.FirstOrDefault(m => m.UserId == request.RequesterUserId)?.User?.FullName ?? "Organizer",
            Action = "FAIR_DRAW_EXECUTED",
            EntityType = "Round",
            EntityId = round.Id,
            Summary = $"Cryptographic fair draw selected {winner.User?.FullName ?? $"Member #{winner.MemberOrder}"} from {eligibleMembers.Count} eligible paid candidates.",
            Severity = AuditSeverity.Success,
            CreatedAt = drawnTimestamp
        });

        if (displacedFutureRound != null && previousReceiverId.HasValue)
        {
            Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
            if (_context is DbContext dbCtx &&
                !string.Equals(dbCtx.Database.ProviderName, "Microsoft.EntityFrameworkCore.InMemory", StringComparison.OrdinalIgnoreCase))
            {
                tx = await dbCtx.Database.BeginTransactionAsync(cancellationToken);
            }

            try
            {
                displacedFutureRound.WinnerMemberId = null;
                round.WinnerMemberId = null;
                await _context.SaveChangesAsync(cancellationToken);

                round.WinnerMemberId = winner.Id;
                round.DrawnAt = drawnTimestamp;
                round.ConcurrencyVersion++;
                displacedFutureRound.WinnerMemberId = previousReceiverId.Value;
                displacedFutureRound.ConcurrencyVersion++;
                await _context.SaveChangesAsync(cancellationToken);

                if (tx != null)
                {
                    await tx.CommitAsync(cancellationToken);
                }
            }
            finally
            {
                if (tx != null)
                {
                    await tx.DisposeAsync();
                }
            }
        }
        else
        {
            round.WinnerMemberId = winner.Id;
            round.DrawnAt = drawnTimestamp;
            round.ConcurrencyVersion++;
            await _context.SaveChangesAsync(cancellationToken);
        }

        return new DrawWinnerDto
        {
            RoundId = round.Id,
            RoundNumber = round.RoundNumber,
            WinnerMemberId = winner.Id,
            WinnerName = winner.User?.FullName ?? string.Empty,
            WinnerEmail = winner.User?.Email ?? string.Empty,
            EligibleCandidatesCount = eligibleMembers.Count,
            DrawnAt = drawnTimestamp,
            Message = $"Fair lottery draw completed. Winner selected: {winner.User?.FullName} out of {eligibleMembers.Count} eligible candidates."
        };
    }
}
