using MediatR;
using EkubCircle.Application.DTOs.Circles;

namespace EkubCircle.Application.Commands.Circles;

public record UpdateCircleCommand(
    int CircleId,
    int RequesterUserId,
    string Name,
    string? Description,
    string Category,
    bool IsPublic,
    decimal ContributionAmount,
    string MeetingLabel,
    int MaxMembers,
    int GracePeriodHours = 24,
    decimal LateFeePercent = 0m,
    decimal OrganizerFeePercent = 0m,
    string? MeetingLocation = null,
    string? Rules = null
) : IRequest<CircleDetailDto>;

public record DeleteCircleCommand(int CircleId, int RequesterUserId) : IRequest<bool>;

public record JoinCircleByInviteCodeCommand(int UserId, string InviteCode) : IRequest<CircleDetailDto>;

public record PauseCircleCommand(int CircleId, int RequesterUserId) : IRequest<CircleDetailDto>;

public record ResumeCircleCommand(int CircleId, int RequesterUserId) : IRequest<CircleDetailDto>;

public record CancelCircleCommand(int CircleId, int RequesterUserId) : IRequest<CircleDetailDto>;

public record RegenerateInviteCodeCommand(int CircleId, int RequesterUserId) : IRequest<string>;

public record LeaveCircleCommand(int CircleId, int UserId) : IRequest<bool>;
