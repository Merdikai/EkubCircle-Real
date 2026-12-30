using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Commands.Circles;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Application.DTOs.Circles;
using EkubCircle.Domain.Entities;
using EkubCircle.Domain.Enums;

namespace EkubCircle.Application.Handlers.Circles;

internal static class CircleMapper
{
    public static CircleDetailDto ToDetailDto(Circle circle, int currentUserId)
    {
        var openRound = circle.Rounds.FirstOrDefault(r => r.Status == RoundStatus.Open);
        var totalSaved = circle.Rounds
            .SelectMany(r => r.Payments)
            .Where(p => p.PaymentType == PaymentType.Contribution && p.Status == PaymentStatus.Paid)
            .Sum(p => p.Amount);
        var nextDue = openRound?.DueDate;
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
            TotalRounds = circle.Rounds.Count,
            CurrentRoundNumber = openRound?.RoundNumber ?? 0,
            TotalSaved = totalSaved,
            NextDueDate = nextDue,
            NextContributionDays = nextDays,
            IsCurrentUserMember = circle.Members.Any(m => m.UserId == currentUserId),
            Members = circle.Members.OrderBy(m => m.MemberOrder).Select(m => new CircleMemberDto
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

    public static bool IsOrganizer(Circle circle, int userId)
    {
        return circle.CreatedByUserId == userId ||
               circle.Members.Any(m => m.UserId == userId && m.RoleInCircle == CircleRole.Organizer);
    }
}

public class UpdateCircleCommandHandler : IRequestHandler<UpdateCircleCommand, CircleDetailDto>
{
    private readonly IEkubDbContext _context;

    public UpdateCircleCommandHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<CircleDetailDto> Handle(UpdateCircleCommand request, CancellationToken cancellationToken)
    {
        var circle = await _context.Circles
            .Include(c => c.CreatedByUser)
            .Include(c => c.Members).ThenInclude(m => m.User)
            .Include(c => c.Rounds).ThenInclude(r => r.Payments)
            .FirstOrDefaultAsync(c => c.Id == request.CircleId, cancellationToken)
            ?? throw new KeyNotFoundException($"Circle with ID {request.CircleId} was not found.");

        if (!CircleMapper.IsOrganizer(circle, request.RequesterUserId))
            throw new UnauthorizedAccessException("Only the circle organizer can update circle settings.");

        if (circle.Status != CircleStatus.Forming && circle.Status != CircleStatus.Draft)
            throw new InvalidOperationException("Circle rules and contribution amounts are locked after the circle starts.");

        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length < 2)
            throw new ArgumentException("Circle name must be at least 2 characters.");
        if (request.ContributionAmount <= 0 || request.ContributionAmount > 10_000_000m)
            throw new ArgumentException("Contribution amount must be between 1 and 10,000,000 ETB.");
        if (request.MaxMembers < 2 || request.MaxMembers > 200)
            throw new ArgumentException("Max members must be between 2 and 200.");
        if (request.MaxMembers < circle.Members.Count)
            throw new ArgumentException($"Max members cannot be less than current member count ({circle.Members.Count}).");
        if (request.GracePeriodHours < 0 || request.GracePeriodHours > 720)
            throw new ArgumentException("Grace period must be between 0 and 720 hours.");
        if (request.LateFeePercent < 0m || request.LateFeePercent > 25m)
            throw new ArgumentException("Late fee percent must be between 0% and 25%.");
        if (request.OrganizerFeePercent < 0m || request.OrganizerFeePercent > 15m)
            throw new ArgumentException("Organizer fee percent must be between 0% and 15%.");

        circle.Name = request.Name.Trim();
        circle.Description = request.Description?.Trim();
        circle.Category = string.IsNullOrWhiteSpace(request.Category) ? CircleCategory.Community : request.Category.Trim();
        circle.IsPublic = request.IsPublic;
        circle.ContributionAmount = request.ContributionAmount;
        circle.MeetingLabel = string.IsNullOrWhiteSpace(request.MeetingLabel) ? circle.MeetingLabel : request.MeetingLabel.Trim();
        circle.MaxMembers = request.MaxMembers;
        circle.GracePeriodHours = request.GracePeriodHours;
        circle.LateFeePercent = request.LateFeePercent;
        circle.OrganizerFeePercent = request.OrganizerFeePercent;
        circle.MeetingLocation = string.IsNullOrWhiteSpace(request.MeetingLocation) ? null : request.MeetingLocation.Trim();
        circle.Rules = string.IsNullOrWhiteSpace(request.Rules) ? null : request.Rules.Trim();

        var actor = await _context.Users.FindAsync(new object[] { request.RequesterUserId }, cancellationToken);
        _context.AuditLogs.Add(new AuditLog
        {
            CircleId = circle.Id,
            ActorUserId = request.RequesterUserId,
            ActorName = actor?.FullName ?? "Organizer",
            Action = "CIRCLE_UPDATED",
            EntityType = "Circle",
            EntityId = circle.Id,
            Summary = $"Updated circle settings for '{circle.Name}' ({circle.ContributionAmount:N2} ETB, {circle.Category}, Late fee: {circle.LateFeePercent:0.##}%, Org fee: {circle.OrganizerFeePercent:0.##}%).",
            Severity = AuditSeverity.Info,
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync(cancellationToken);
        return CircleMapper.ToDetailDto(circle, request.RequesterUserId);
    }
}

public class DeleteCircleCommandHandler : IRequestHandler<DeleteCircleCommand, bool>
{
    private readonly IEkubDbContext _context;

    public DeleteCircleCommandHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(DeleteCircleCommand request, CancellationToken cancellationToken)
    {
        var circle = await _context.Circles
            .Include(c => c.Members)
            .FirstOrDefaultAsync(c => c.Id == request.CircleId, cancellationToken)
            ?? throw new KeyNotFoundException($"Circle with ID {request.CircleId} was not found.");

        if (circle.CreatedByUserId != request.RequesterUserId)
            throw new UnauthorizedAccessException("Only the circle creator can delete this circle.");

        if (circle.Status != CircleStatus.Forming && circle.Status != CircleStatus.Draft)
            throw new InvalidOperationException("Cannot delete an active or completed Ekub circle. Audit history is immutable.");

        var actor = await _context.Users.FindAsync(new object[] { request.RequesterUserId }, cancellationToken);
        _context.AuditLogs.Add(new AuditLog
        {
            CircleId = null,
            ActorUserId = request.RequesterUserId,
            ActorName = actor?.FullName ?? "Organizer",
            Action = "CIRCLE_DELETED",
            EntityType = "Circle",
            EntityId = circle.Id,
            Summary = $"Deleted forming circle '{circle.Name}'.",
            Severity = AuditSeverity.Warning,
            CreatedAt = DateTime.UtcNow
        });

        _context.Circles.Remove(circle);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}

public class JoinCircleByInviteCodeCommandHandler : IRequestHandler<JoinCircleByInviteCodeCommand, CircleDetailDto>
{
    private readonly IEkubDbContext _context;

    public JoinCircleByInviteCodeCommandHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<CircleDetailDto> Handle(JoinCircleByInviteCodeCommand request, CancellationToken cancellationToken)
    {
        var code = (request.InviteCode ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Invite code is required.");

        var circle = await _context.Circles
            .Include(c => c.CreatedByUser)
            .Include(c => c.Members).ThenInclude(m => m.User)
            .Include(c => c.Rounds)
            .FirstOrDefaultAsync(c => c.InviteCode == code, cancellationToken)
            ?? throw new KeyNotFoundException($"No Ekub circle found with invite code '{code}'.");

        if (circle.Status != CircleStatus.Forming && circle.Status != CircleStatus.Draft)
            throw new InvalidOperationException($"Circle '{circle.Name}' is no longer accepting new members (status: {circle.Status}).");

        if (circle.Members.Any(m => m.UserId == request.UserId))
            throw new InvalidOperationException("You are already a member of this circle.");

        if (circle.Members.Count >= circle.MaxMembers)
            throw new InvalidOperationException($"Circle '{circle.Name}' has already reached its maximum capacity of {circle.MaxMembers} members.");

        var user = await _context.Users.FindAsync(new object[] { request.UserId }, cancellationToken)
            ?? throw new KeyNotFoundException("User account not found.");

        var nextOrder = circle.Members.Any() ? circle.Members.Max(m => m.MemberOrder) + 1 : 1;
        var member = new CircleMember
        {
            CircleId = circle.Id,
            UserId = request.UserId,
            User = user,
            MemberOrder = nextOrder,
            RoleInCircle = CircleRole.Member,
            HasReceived = false,
            JoinedAt = DateTime.UtcNow
        };

        circle.Members.Add(member);
        _context.CircleMembers.Add(member);

        _context.Notifications.Add(new Notification
        {
            UserId = circle.CreatedByUserId,
            Type = "MemberJoined",
            Title = "New Member Joined via Invite Code",
            Message = $"{user.FullName} joined '{circle.Name}' using invite code {code}.",
            RelatedEntityId = circle.Id,
            CreatedAt = DateTime.UtcNow
        });

        _context.AuditLogs.Add(new AuditLog
        {
            CircleId = circle.Id,
            ActorUserId = request.UserId,
            ActorName = user.FullName,
            Action = "MEMBER_JOINED_BY_CODE",
            EntityType = "CircleMember",
            Summary = $"{user.FullName} joined '{circle.Name}' using invite code {code} (Order #{nextOrder}).",
            Severity = AuditSeverity.Success,
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync(cancellationToken);
        return CircleMapper.ToDetailDto(circle, request.UserId);
    }
}

public class PauseCircleCommandHandler : IRequestHandler<PauseCircleCommand, CircleDetailDto>
{
    private readonly IEkubDbContext _context;
    public PauseCircleCommandHandler(IEkubDbContext context) => _context = context;

    public async Task<CircleDetailDto> Handle(PauseCircleCommand request, CancellationToken cancellationToken)
    {
        var circle = await _context.Circles
            .Include(c => c.CreatedByUser)
            .Include(c => c.Members).ThenInclude(m => m.User)
            .Include(c => c.Rounds).ThenInclude(r => r.Payments)
            .FirstOrDefaultAsync(c => c.Id == request.CircleId, cancellationToken)
            ?? throw new KeyNotFoundException($"Circle with ID {request.CircleId} was not found.");

        if (!CircleMapper.IsOrganizer(circle, request.RequesterUserId))
            throw new UnauthorizedAccessException("Only the circle organizer can pause this circle.");
        if (circle.Status != CircleStatus.Active)
            throw new InvalidOperationException("Only active circles can be paused.");

        var now = DateTime.UtcNow;
        circle.Status = CircleStatus.Paused;
        circle.PausedAt = now;

        var actor = await _context.Users.FindAsync(new object[] { request.RequesterUserId }, cancellationToken);
        foreach (var m in circle.Members.Where(m => m.UserId != request.RequesterUserId))
        {
            _context.Notifications.Add(new Notification
            {
                UserId = m.UserId,
                Type = "CirclePaused",
                Title = "Circle Paused",
                Message = $"'{circle.Name}' has been temporarily paused by the organizer.",
                RelatedEntityId = circle.Id,
                CreatedAt = now
            });
        }

        _context.AuditLogs.Add(new AuditLog
        {
            CircleId = circle.Id,
            ActorUserId = request.RequesterUserId,
            ActorName = actor?.FullName ?? "Organizer",
            Action = "CIRCLE_PAUSED",
            EntityType = "Circle",
            EntityId = circle.Id,
            Summary = $"Paused active circle '{circle.Name}'. Contributions and payouts are temporarily suspended.",
            Severity = AuditSeverity.Warning,
            CreatedAt = now
        });

        await _context.SaveChangesAsync(cancellationToken);
        return CircleMapper.ToDetailDto(circle, request.RequesterUserId);
    }
}

public class ResumeCircleCommandHandler : IRequestHandler<ResumeCircleCommand, CircleDetailDto>
{
    private readonly IEkubDbContext _context;
    public ResumeCircleCommandHandler(IEkubDbContext context) => _context = context;

    public async Task<CircleDetailDto> Handle(ResumeCircleCommand request, CancellationToken cancellationToken)
    {
        var circle = await _context.Circles
            .Include(c => c.CreatedByUser)
            .Include(c => c.Members).ThenInclude(m => m.User)
            .Include(c => c.Rounds).ThenInclude(r => r.Payments)
            .FirstOrDefaultAsync(c => c.Id == request.CircleId, cancellationToken)
            ?? throw new KeyNotFoundException($"Circle with ID {request.CircleId} was not found.");

        if (!CircleMapper.IsOrganizer(circle, request.RequesterUserId))
            throw new UnauthorizedAccessException("Only the circle organizer can resume this circle.");
        if (circle.Status != CircleStatus.Paused)
            throw new InvalidOperationException("Only paused circles can be resumed.");

        var now = DateTime.UtcNow;
        circle.Status = CircleStatus.Active;
        circle.PausedAt = null;

        var actor = await _context.Users.FindAsync(new object[] { request.RequesterUserId }, cancellationToken);
        _context.AuditLogs.Add(new AuditLog
        {
            CircleId = circle.Id,
            ActorUserId = request.RequesterUserId,
            ActorName = actor?.FullName ?? "Organizer",
            Action = "CIRCLE_RESUMED",
            EntityType = "Circle",
            EntityId = circle.Id,
            Summary = $"Resumed circle '{circle.Name}'. Contributions and payouts are active again.",
            Severity = AuditSeverity.Success,
            CreatedAt = now
        });

        await _context.SaveChangesAsync(cancellationToken);
        return CircleMapper.ToDetailDto(circle, request.RequesterUserId);
    }
}

public class CancelCircleCommandHandler : IRequestHandler<CancelCircleCommand, CircleDetailDto>
{
    private readonly IEkubDbContext _context;
    public CancelCircleCommandHandler(IEkubDbContext context) => _context = context;

    public async Task<CircleDetailDto> Handle(CancelCircleCommand request, CancellationToken cancellationToken)
    {
        var circle = await _context.Circles
            .Include(c => c.CreatedByUser)
            .Include(c => c.Members).ThenInclude(m => m.User)
            .Include(c => c.Rounds).ThenInclude(r => r.Payments)
            .FirstOrDefaultAsync(c => c.Id == request.CircleId, cancellationToken)
            ?? throw new KeyNotFoundException($"Circle with ID {request.CircleId} was not found.");

        if (circle.CreatedByUserId != request.RequesterUserId)
            throw new UnauthorizedAccessException("Only the circle creator can cancel this circle.");
        if (circle.Status == CircleStatus.Completed || circle.Status == CircleStatus.Cancelled)
            throw new InvalidOperationException($"Circle is already '{circle.Status}'.");

        var now = DateTime.UtcNow;
        circle.Status = CircleStatus.Cancelled;
        circle.CancelledAt = now;

        // Refund only Wallet-paid contributions in unpaid Open/Drawn rounds to in-app wallets.
        // External channel payments (Cash/Telebirr/Chapa/CBEBirr) are logged for manual organizer settlement.
        var activeRounds = circle.Rounds.Where(r => r.Status == RoundStatus.Open || r.Status == RoundStatus.Drawn).ToList();
        var externalRefundCount = 0;
        foreach (var r in activeRounds)
        {
            r.Status = RoundStatus.Closed;
            foreach (var p in r.Payments.Where(p => p.PaymentType == PaymentType.Contribution && p.Status == PaymentStatus.Paid))
            {
                var memberUser = circle.Members.FirstOrDefault(m => m.Id == p.MemberId)?.User;
                if (memberUser == null) continue;

                var isWalletPayment = string.Equals(p.PaymentMethod, "Wallet", StringComparison.OrdinalIgnoreCase);
                var refundTotal = p.Amount + p.PenaltyAmount;

                if (isWalletPayment)
                {
                    memberUser.WalletBalance += refundTotal;
                    memberUser.ConcurrencyVersion++;
                    _context.WalletTransactions.Add(new WalletTransaction
                    {
                        UserId = memberUser.Id,
                        TransactionType = WalletTransactionType.Refund,
                        Amount = refundTotal,
                        BalanceAfter = memberUser.WalletBalance,
                        Channel = "Wallet",
                        Category = circle.Name,
                        Title = $"Refund: Circle Cancelled (Round #{r.RoundNumber})",
                        ReferenceCode = $"RFD-R{r.RoundNumber}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
                        RelatedCircleId = circle.Id,
                        CreatedAt = now
                    });
                }
                else
                {
                    externalRefundCount++;
                    _context.Notifications.Add(new Notification
                    {
                        UserId = memberUser.Id,
                        Type = "ExternalRefundRequired",
                        Title = "External Refund Required",
                        Message = $"'{circle.Name}' was cancelled. Your Round #{r.RoundNumber} contribution of {refundTotal:N2} ETB paid via {p.PaymentMethod} (Ref: {p.TransactionReference}) should be refunded directly by the organizer.",
                        RelatedEntityId = circle.Id,
                        CreatedAt = now
                    });
                }
            }
        }

        // Close any future pending rounds
        foreach (var pending in circle.Rounds.Where(r => r.Status == RoundStatus.Pending))
        {
            pending.Status = RoundStatus.Closed;
        }

        // Notify all members about cancellation
        foreach (var m in circle.Members.Where(m => m.UserId != request.RequesterUserId))
        {
            _context.Notifications.Add(new Notification
            {
                UserId = m.UserId,
                Type = "CircleCancelled",
                Title = "Circle Cancelled",
                Message = $"'{circle.Name}' has been cancelled by the organizer. Any confirmed contributions in open rounds have been refunded to your wallet.",
                RelatedEntityId = circle.Id,
                CreatedAt = now
            });
        }

        var actor = await _context.Users.FindAsync(new object[] { request.RequesterUserId }, cancellationToken);
        _context.AuditLogs.Add(new AuditLog
        {
            CircleId = circle.Id,
            ActorUserId = request.RequesterUserId,
            ActorName = actor?.FullName ?? "Organizer",
            Action = "CIRCLE_CANCELLED",
            EntityType = "Circle",
            EntityId = circle.Id,
            Summary = $"Cancelled circle '{circle.Name}'. Wallet-paid open-round contributions were refunded to member wallets.{(externalRefundCount > 0 ? $" {externalRefundCount} external-channel payment(s) flagged for manual organizer refund." : string.Empty)}",
            Severity = AuditSeverity.Warning,
            CreatedAt = now
        });

        await _context.SaveChangesAsync(cancellationToken);
        return CircleMapper.ToDetailDto(circle, request.RequesterUserId);
    }
}

public class RegenerateInviteCodeCommandHandler : IRequestHandler<RegenerateInviteCodeCommand, string>
{
    private readonly IEkubDbContext _context;
    public RegenerateInviteCodeCommandHandler(IEkubDbContext context) => _context = context;

    public async Task<string> Handle(RegenerateInviteCodeCommand request, CancellationToken cancellationToken)
    {
        var circle = await _context.Circles
            .Include(c => c.Members)
            .FirstOrDefaultAsync(c => c.Id == request.CircleId, cancellationToken)
            ?? throw new KeyNotFoundException($"Circle with ID {request.CircleId} was not found.");

        if (!CircleMapper.IsOrganizer(circle, request.RequesterUserId))
            throw new UnauthorizedAccessException("Only the circle organizer can regenerate the invite code.");

        if (circle.Status == CircleStatus.Completed || circle.Status == CircleStatus.Cancelled)
            throw new InvalidOperationException($"Cannot regenerate invite code for a '{circle.Status}' circle.");

        var actor = await _context.Users.FindAsync(new object[] { request.RequesterUserId }, cancellationToken);
        circle.InviteCode = Circle.GenerateInviteCode();
        _context.AuditLogs.Add(new AuditLog
        {
            CircleId = circle.Id,
            ActorUserId = request.RequesterUserId,
            ActorName = actor?.FullName ?? "Organizer",
            Action = "INVITE_CODE_REGENERATED",
            EntityType = "Circle",
            EntityId = circle.Id,
            Summary = $"Regenerated shareable invite code for '{circle.Name}'.",
            Severity = AuditSeverity.Security,
            CreatedAt = DateTime.UtcNow
        });
        await _context.SaveChangesAsync(cancellationToken);
        return circle.InviteCode;
    }
}

public class LeaveCircleCommandHandler : IRequestHandler<LeaveCircleCommand, bool>
{
    private readonly IEkubDbContext _context;
    public LeaveCircleCommandHandler(IEkubDbContext context) => _context = context;

    public async Task<bool> Handle(LeaveCircleCommand request, CancellationToken cancellationToken)
    {
        var circle = await _context.Circles
            .Include(c => c.Members).ThenInclude(m => m.User)
            .FirstOrDefaultAsync(c => c.Id == request.CircleId, cancellationToken)
            ?? throw new KeyNotFoundException($"Circle with ID {request.CircleId} was not found.");

        if (circle.Status != CircleStatus.Forming && circle.Status != CircleStatus.Draft)
            throw new InvalidOperationException("You cannot leave a circle after it has started.");

        if (circle.CreatedByUserId == request.UserId)
            throw new InvalidOperationException("The circle creator cannot leave. Delete the circle instead.");

        var member = circle.Members.FirstOrDefault(m => m.UserId == request.UserId)
            ?? throw new KeyNotFoundException("You are not a member of this circle.");

        var memberName = member.User?.FullName ?? "Member";
        _context.CircleMembers.Remove(member);
        circle.Members.Remove(member);

        var order = 1;
        foreach (var remaining in circle.Members.OrderBy(m => m.MemberOrder))
        {
            remaining.MemberOrder = order++;
        }

        _context.AuditLogs.Add(new AuditLog
        {
            CircleId = circle.Id,
            ActorUserId = request.UserId,
            ActorName = memberName,
            Action = "MEMBER_LEFT",
            EntityType = "CircleMember",
            Summary = $"{memberName} left forming circle '{circle.Name}'.",
            Severity = AuditSeverity.Info,
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
