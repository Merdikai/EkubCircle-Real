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
    int MaxMembers
) : IRequest<CircleDetailDto>;

public record DeleteCircleCommand(int CircleId, int RequesterUserId) : IRequest<bool>;
