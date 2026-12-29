using MediatR;
using EkubCircle.Application.Commands.Circles;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Application.DTOs.Circles;
using EkubCircle.Domain.Entities;
using EkubCircle.Domain.Enums;

namespace EkubCircle.Application.Handlers.Circles;

public class CreateCircleCommandHandler : IRequestHandler<CreateCircleCommand, CircleDetailDto>
{
    private readonly IEkubDbContext _context;

    public CreateCircleCommandHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<CircleDetailDto> Handle(CreateCircleCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length < 2)
        {
            throw new ArgumentException("Circle name must be at least 2 characters.");
        }

        if (request.ContributionAmount <= 0 || request.ContributionAmount > 10_000_000m)
        {
            throw new ArgumentException("Contribution amount must be between 1 and 10,000,000 ETB.");
        }

        if (request.MaxMembers < 2 || request.MaxMembers > 200)
        {
            throw new ArgumentException("Max members must be between 2 and 200.");
        }

        if (request.GracePeriodHours < 0 || request.GracePeriodHours > 720)
        {
            throw new ArgumentException("Grace period must be between 0 and 720 hours.");
        }

        if (request.LateFeePercent < 0m || request.LateFeePercent > 25m)
        {
            throw new ArgumentException("Late fee percent must be between 0% and 25%.");
        }

        if (request.OrganizerFeePercent < 0m || request.OrganizerFeePercent > 15m)
        {
            throw new ArgumentException("Organizer fee percent must be between 0% and 15%.");
        }

        var user = await _context.Users.FindAsync(new object[] { request.UserId }, cancellationToken);

        var circle = new Circle
        {
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            Category = string.IsNullOrWhiteSpace(request.Category) ? CircleCategory.Community : request.Category.Trim(),
            IsPublic = request.IsPublic,
            InviteCode = Circle.GenerateInviteCode(),
            ContributionAmount = request.ContributionAmount,
            GracePeriodHours = request.GracePeriodHours,
            LateFeePercent = request.LateFeePercent,
            OrganizerFeePercent = request.OrganizerFeePercent,
            MeetingLocation = string.IsNullOrWhiteSpace(request.MeetingLocation) ? null : request.MeetingLocation.Trim(),
            Rules = string.IsNullOrWhiteSpace(request.Rules) ? null : request.Rules.Trim(),
            MeetingLabel = string.IsNullOrWhiteSpace(request.MeetingLabel) ? "Weekly" : request.MeetingLabel.Trim(),
            MaxMembers = request.MaxMembers,
            Status = CircleStatus.Forming,
            CreatedByUserId = request.UserId,
            CreatedAt = DateTime.UtcNow
        };

        var organizerMember = new CircleMember
        {
            Circle = circle,
            UserId = request.UserId,
            MemberOrder = 1,
            RoleInCircle = CircleRole.Organizer,
            HasReceived = false,
            JoinedAt = DateTime.UtcNow
        };

        circle.Members.Add(organizerMember);

        _context.Circles.Add(circle);
        _context.AuditLogs.Add(new AuditLog
        {
            Circle = circle,
            ActorUserId = request.UserId,
            ActorName = user?.FullName ?? "Organizer",
            Action = "CIRCLE_CREATED",
            EntityType = "Circle",
            Summary = $"Created Ekub circle '{circle.Name}' ({circle.ContributionAmount:N2} ETB, {circle.MeetingLabel}, Code: {circle.InviteCode}).",
            Severity = AuditSeverity.Success,
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync(cancellationToken);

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
            CreatedByUserName = user?.FullName ?? string.Empty,
            CreatedAt = circle.CreatedAt,
            StartedAt = circle.StartedAt,
            CompletedAt = circle.CompletedAt,
            MemberCount = circle.Members.Count,
            IsCurrentUserMember = true,
            TotalRounds = 0,
            CurrentRoundNumber = 0,
            Members = new List<CircleMemberDto>
            {
                new CircleMemberDto
                {
                    Id = organizerMember.Id,
                    UserId = organizerMember.UserId,
                    FullName = user?.FullName ?? string.Empty,
                    Email = user?.Email ?? string.Empty,
                    MemberOrder = organizerMember.MemberOrder,
                    RoleInCircle = organizerMember.RoleInCircle,
                    HasReceived = organizerMember.HasReceived,
                    JoinedAt = organizerMember.JoinedAt
                }
            }
        };
    }
}
