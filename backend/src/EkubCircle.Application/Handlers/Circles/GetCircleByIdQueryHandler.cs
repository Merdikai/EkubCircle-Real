using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Application.DTOs.Circles;
using EkubCircle.Application.Queries.Circles;
using EkubCircle.Domain.Enums;

namespace EkubCircle.Application.Handlers.Circles;

public class GetCircleByIdQueryHandler : IRequestHandler<GetCircleByIdQuery, CircleDetailDto>
{
    private readonly IEkubDbContext _context;

    public GetCircleByIdQueryHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<CircleDetailDto> Handle(GetCircleByIdQuery request, CancellationToken cancellationToken)
    {
        var circle = await _context.Circles
            .AsNoTracking()
            .Include(c => c.CreatedByUser)
            .Include(c => c.Members)
                .ThenInclude(m => m.User)
            .Include(c => c.Rounds)
                .ThenInclude(r => r.Payments)
            .FirstOrDefaultAsync(c => c.Id == request.CircleId, cancellationToken);

        if (circle == null)
        {
            throw new KeyNotFoundException($"Circle with ID {request.CircleId} was not found.");
        }

        var isMember = circle.Members.Any(m => m.UserId == request.UserId);
        if (!isMember && circle.CreatedByUserId != request.UserId)
        {
            throw new UnauthorizedAccessException("You are not authorized to view this circle.");
        }

        var currentRound = circle.Rounds.FirstOrDefault(r => r.Status == RoundStatus.Open);
        var totalSaved = circle.Rounds
            .SelectMany(r => r.Payments)
            .Where(p => p.PaymentType == PaymentType.Contribution && p.Status == PaymentStatus.Paid)
            .Sum(p => p.Amount);
        var nextDue = currentRound?.DueDate;
        int? nextDays = nextDue.HasValue
            ? Math.Max(0, (int)Math.Ceiling((nextDue.Value - DateTime.UtcNow).TotalDays))
            : null;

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
            IsCurrentUserMember = isMember,
            TotalRounds = circle.Rounds.Count,
            CurrentRoundNumber = currentRound?.RoundNumber ?? 0,
            TotalSaved = totalSaved,
            NextDueDate = nextDue,
            NextContributionDays = nextDays,
            Members = circle.Members
                .OrderBy(m => m.MemberOrder)
                .Select(m => new CircleMemberDto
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
