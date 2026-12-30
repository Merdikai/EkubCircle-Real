using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Commands.Circles;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Application.DTOs.Circles;
using EkubCircle.Domain.Entities;
using EkubCircle.Domain.Enums;

namespace EkubCircle.Application.Handlers.Circles;

public class StartCircleCommandHandler : IRequestHandler<StartCircleCommand, CircleDetailDto>
{
    private readonly IEkubDbContext _context;

    public StartCircleCommandHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<CircleDetailDto> Handle(StartCircleCommand request, CancellationToken cancellationToken)
    {
        var circle = await _context.Circles
            .Include(c => c.CreatedByUser)
            .Include(c => c.Members)
                .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(c => c.Id == request.CircleId, cancellationToken);

        if (circle == null)
        {
            throw new KeyNotFoundException($"Circle with ID {request.CircleId} was not found.");
        }

        if (circle.CreatedByUserId != request.RequesterUserId)
        {
            var isOrganizer = circle.Members.Any(m => m.UserId == request.RequesterUserId && m.RoleInCircle == CircleRole.Organizer);
            if (!isOrganizer)
            {
                throw new UnauthorizedAccessException("Only the circle organizer can start the circle.");
            }
        }

        if (circle.Status != CircleStatus.Forming)
        {
            throw new InvalidOperationException($"Cannot start circle. Current status is '{circle.Status}'.");
        }

        var minRequired = Math.Max(2, circle.MinMembers);
        if (circle.Members.Count < minRequired)
        {
            throw new InvalidOperationException($"A circle must have at least {minRequired} members before it can be started.");
        }

        circle.Status = CircleStatus.Active;
        circle.StartedAt = DateTime.UtcNow;

        // Real-world Ekub integrity: assign deterministic sequential payout turns 1..N
        var orderedMembers = circle.Members
            .OrderBy(m => m.MemberOrder <= 0 ? int.MaxValue : m.MemberOrder)
            .ThenBy(m => m.JoinedAt)
            .ThenBy(m => m.Id)
            .ToList();

        for (int i = 0; i < orderedMembers.Count; i++)
        {
            orderedMembers[i].MemberOrder = i + 1;
        }

        // Compute realistic round due dates from circle frequency label
        var freq = (circle.Frequency ?? "Weekly").Trim().ToLowerInvariant();
        static DateTime ComputeDueDate(DateTime startUtc, int roundNumber, string freqLower)
        {
            if (freqLower.Contains("month")) return startUtc.AddMonths(roundNumber);
            if (freqLower.Contains("bi") || freqLower.Contains("two week") || freqLower.Contains("fortnight"))
                return startUtc.AddDays(14 * roundNumber);
            if (freqLower.Contains("day") || freqLower.Contains("daily"))
                return startUtc.AddDays(roundNumber);
            return startUtc.AddDays(7 * roundNumber); // default Weekly
        }

        var startTime = circle.StartedAt.Value;
        for (int i = 0; i < orderedMembers.Count; i++)
        {
            var roundNumber = i + 1;
            var receiverMember = orderedMembers[i];

            var round = new Round
            {
                CircleId = circle.Id,
                RoundNumber = roundNumber,
                WinnerMemberId = receiverMember.Id,
                DueDate = ComputeDueDate(startTime, roundNumber, freq),
                Status = roundNumber == 1 ? RoundStatus.Open : RoundStatus.Pending,
                PotAmount = 0m
            };

            _context.Rounds.Add(round);
        }

        foreach (var m in orderedMembers)
        {
            _context.Notifications.Add(new Notification
            {
                UserId = m.UserId,
                Type = "CircleStarted",
                Title = "Ekub Circle Started",
                Message = $"'{circle.Name}' has officially started! Your assigned payout turn is #{m.MemberOrder}.",
                RelatedEntityId = circle.Id,
                CreatedAt = DateTime.UtcNow
            });
        }

        var actor = orderedMembers.FirstOrDefault(m => m.UserId == request.RequesterUserId)?.User ?? circle.CreatedByUser;
        _context.AuditLogs.Add(new AuditLog
        {
            CircleId = circle.Id,
            ActorUserId = request.RequesterUserId,
            ActorName = actor?.FullName ?? "Organizer",
            Action = "CIRCLE_STARTED",
            EntityType = "Circle",
            EntityId = circle.Id,
            Summary = $"Roster locked with {orderedMembers.Count} members and {orderedMembers.Count} scheduled rounds generated ({circle.Frequency}).",
            Severity = AuditSeverity.Success,
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync(cancellationToken);

        var firstDueDate = ComputeDueDate(startTime, 1, freq);
        return new CircleDetailDto
        {
            Id = circle.Id,
            Name = circle.Name,
            Description = circle.Description,
            Category = circle.Category,
            IsPublic = circle.IsPublic,
            InviteCode = circle.InviteCode,
            MaxMembers = circle.MaxMembers,
            ContributionAmount = circle.ContributionAmount,
            GracePeriodHours = circle.GracePeriodHours,
            LateFeePercent = circle.LateFeePercent,
            OrganizerFeePercent = circle.OrganizerFeePercent,
            MeetingLocation = circle.MeetingLocation,
            Rules = circle.Rules,
            MeetingLabel = circle.MeetingLabel,
            Status = circle.Status,
            CreatedByUserId = circle.CreatedByUserId,
            CreatedByUserName = circle.CreatedByUser?.FullName ?? string.Empty,
            CreatedAt = circle.CreatedAt,
            StartedAt = circle.StartedAt,
            PausedAt = circle.PausedAt,
            CancelledAt = circle.CancelledAt,
            CompletedAt = circle.CompletedAt,
            MemberCount = circle.Members.Count,
            TotalRounds = orderedMembers.Count,
            CurrentRoundNumber = 1,
            TotalSaved = 0m,
            NextDueDate = firstDueDate,
            NextContributionDays = Math.Max(0, (int)Math.Ceiling((firstDueDate - DateTime.UtcNow).TotalDays)),
            IsCurrentUserMember = orderedMembers.Any(m => m.UserId == request.RequesterUserId),
            Members = orderedMembers.Select(m => new CircleMemberDto
            {
                Id = m.Id,
                UserId = m.UserId,
                FullName = m.User?.FullName ?? string.Empty,
                Email = m.User?.Email ?? string.Empty,
                MemberOrder = m.MemberOrder,
                RoleInCircle = m.RoleInCircle,
                HasReceived = m.HasReceived,
                JoinedAt = m.JoinedAt
            }).ToList()
        };
    }
}
