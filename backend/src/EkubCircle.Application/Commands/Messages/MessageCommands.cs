using MediatR;
using EkubCircle.Application.DTOs.Messages;

namespace EkubCircle.Application.Commands.Messages;

public record PostCircleMessageCommand(int CircleId, int AuthorUserId, string Content, bool IsAnnouncement = false, bool IsPinned = false) : IRequest<CircleMessageDto>;
public record DeleteCircleMessageCommand(int CircleId, int MessageId, int RequesterUserId) : IRequest<bool>;
