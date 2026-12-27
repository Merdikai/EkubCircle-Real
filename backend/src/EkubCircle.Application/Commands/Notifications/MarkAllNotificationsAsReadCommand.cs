using MediatR;

namespace EkubCircle.Application.Commands.Notifications;

public record MarkAllNotificationsAsReadCommand(int UserId) : IRequest<int>;
