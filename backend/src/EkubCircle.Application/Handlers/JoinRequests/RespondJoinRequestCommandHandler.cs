using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Commands.JoinRequests;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Application.DTOs.JoinRequests;
using EkubCircle.Application.Exceptions;
using EkubCircle.Domain.Entities;
using EkubCircle.Domain.Enums;
using EkubCircle.Domain.Exceptions;

namespace EkubCircle.Application.Handlers.JoinRequests;

public class RespondJoinRequestCommandHandler : IRequestHandler<RespondJoinRequestCommand, JoinRequestDto>
{
    private readonly IEkubDbContext _context;

    public RespondJoinRequestCommandHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<JoinRequestDto> Handle(RespondJoinRequestCommand request, CancellationToken cancellationToken)
    {
        var joinRequest = await _context.JoinRequests
            .Include(jr => jr.Circle)
                .ThenInclude(c => c!.Members)
            .Include(jr => jr.RequestedUser)
            .Include(jr => jr.RequestedByUser)
            .FirstOrDefaultAsync(jr => jr.Id == request.RequestId, cancellationToken);

        if (joinRequest == null)
        {
            throw new NotFoundException($"Join request with ID {request.RequestId} not found.");
        }

        if (joinRequest.Status != JoinRequestStatus.Pending)
        {
            throw new EkubRuleViolationException($"Join request is already {joinRequest.Status}.");
        }

        var circle = joinRequest.Circle;
        if (circle == null)
        {
            throw new NotFoundException("Circle not found.");
        }

        // Authorization: organizer/creator approves self-requests; invitee responds ONLY to organizer-created invitations
        var isOrganizer = circle.CreatedByUserId == request.CurrentUserId ||
                          circle.Members.Any(m => m.UserId == request.CurrentUserId && m.RoleInCircle == CircleRole.Organizer);
        var createdByOrganizer = joinRequest.RequestedByUserId == circle.CreatedByUserId ||
                                 circle.Members.Any(m => m.UserId == joinRequest.RequestedByUserId && m.RoleInCircle == CircleRole.Organizer);
        var isInvitation = joinRequest.RequestedByUserId != joinRequest.RequestedUserId && createdByOrganizer;
        var isInvitee = joinRequest.RequestedUserId == request.CurrentUserId;

        if (!(isOrganizer || (isInvitation && isInvitee)))
        {
            throw new UnauthorizedAccessException("You are not authorized to respond to this join request.");
        }

        if (circle.Status != CircleStatus.Forming && circle.Status != CircleStatus.Draft)
        {
            throw new EkubRuleViolationException("Cannot respond to join request for a circle that is already Active or Completed.");
        }

        var normalizedStatus = (request.Status ?? string.Empty).Trim();
        bool isAccepted = normalizedStatus.Equals("Accepted", StringComparison.OrdinalIgnoreCase);
        bool isRejected = normalizedStatus.Equals("Rejected", StringComparison.OrdinalIgnoreCase);
        if (!isAccepted && !isRejected)
        {
            throw new ArgumentException("Status must be either 'Accepted' or 'Rejected'.");
        }

        var actor = await _context.Users.FindAsync(new object[] { request.CurrentUserId }, cancellationToken);
        var actorName = actor?.FullName ?? (isOrganizer ? "Organizer" : "Member");

        if (isAccepted)
        {
            if (circle.Members.Count >= circle.MaxMembers)
            {
                throw new EkubRuleViolationException($"Circle has already reached its maximum capacity of {circle.MaxMembers} members.");
            }

            // Check if already in circle
            if (!circle.Members.Any(m => m.UserId == joinRequest.RequestedUserId))
            {
                var nextOrder = circle.Members.Any() ? circle.Members.Max(m => m.MemberOrder) + 1 : 1;
                var newMember = new CircleMember
                {
                    CircleId = circle.Id,
                    UserId = joinRequest.RequestedUserId,
                    RoleInCircle = CircleRole.Member,
                    MemberOrder = nextOrder,
                    HasReceived = false,
                    JoinedAt = DateTime.UtcNow
                };

                _context.CircleMembers.Add(newMember);
            }

            joinRequest.Status = JoinRequestStatus.Accepted;

            // Notify the right party: requester for self-request, or inviter for invitation
            var acceptNotifyUserId = isInvitation ? joinRequest.RequestedByUserId : joinRequest.RequestedUserId;
            _context.Notifications.Add(new Notification
            {
                UserId = acceptNotifyUserId,
                Type = "JoinRequestAccepted",
                Title = isInvitation ? "Invitation Accepted" : "Join Request Accepted",
                Message = isInvitation
                    ? $"{joinRequest.RequestedUser?.FullName ?? "The invited user"} accepted your invitation to join '{circle.Name}'."
                    : $"Your request to join '{circle.Name}' has been accepted!",
                RelatedEntityId = circle.Id,
                CreatedAt = DateTime.UtcNow
            });

            _context.AuditLogs.Add(new AuditLog
            {
                CircleId = circle.Id,
                ActorUserId = request.CurrentUserId,
                ActorName = actorName,
                Action = "JOIN_REQUEST_ACCEPTED",
                EntityType = "JoinRequest",
                EntityId = joinRequest.Id,
                Summary = $"{joinRequest.RequestedUser?.FullName ?? "User"} joined '{circle.Name}'.",
                Severity = AuditSeverity.Success,
                CreatedAt = DateTime.UtcNow
            });
        }
        else
        {
            joinRequest.Status = JoinRequestStatus.Rejected;

            var rejectNotifyUserId = isInvitation ? joinRequest.RequestedByUserId : joinRequest.RequestedUserId;
            _context.Notifications.Add(new Notification
            {
                UserId = rejectNotifyUserId,
                Type = "JoinRequestRejected",
                Title = isInvitation ? "Invitation Declined" : "Join Request Declined",
                Message = isInvitation
                    ? $"{joinRequest.RequestedUser?.FullName ?? "The invited user"} declined your invitation to join '{circle.Name}'."
                    : $"Your request to join '{circle.Name}' was not accepted.",
                RelatedEntityId = circle.Id,
                CreatedAt = DateTime.UtcNow
            });

            _context.AuditLogs.Add(new AuditLog
            {
                CircleId = circle.Id,
                ActorUserId = request.CurrentUserId,
                ActorName = actorName,
                Action = "JOIN_REQUEST_REJECTED",
                EntityType = "JoinRequest",
                EntityId = joinRequest.Id,
                Summary = $"Declined join request for {joinRequest.RequestedUser?.FullName ?? "user"}.",
                Severity = AuditSeverity.Info,
                CreatedAt = DateTime.UtcNow
            });
        }

        joinRequest.RespondedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        return new JoinRequestDto
        {
            Id = joinRequest.Id,
            CircleId = circle.Id,
            CircleName = circle.Name,
            RequestedUserId = joinRequest.RequestedUserId,
            RequestedUserName = joinRequest.RequestedUser?.FullName ?? string.Empty,
            RequestedUserEmail = joinRequest.RequestedUser?.Email ?? string.Empty,
            RequestedByUserId = joinRequest.RequestedByUserId,
            RequestedByUserName = joinRequest.RequestedByUser?.FullName ?? string.Empty,
            Status = joinRequest.Status,
            Message = joinRequest.Message,
            CreatedAt = joinRequest.CreatedAt,
            RespondedAt = joinRequest.RespondedAt
        };
    }
}
