using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Common.Interfaces;

namespace EkubCircle.Application.Commands.Notifications;

public record DeleteNotificationCommand(int NotificationId, int UserId) : IRequest<bool>;

public class DeleteNotificationCommandHandler : IRequestHandler<DeleteNotificationCommand, bool>
{
    private readonly IEkubDbContext _context;

    public DeleteNotificationCommandHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(DeleteNotificationCommand request, CancellationToken cancellationToken)
    {
        var notif = await _context.Notifications
            .FirstOrDefaultAsync(n => n.Id == request.NotificationId && n.UserId == request.UserId, cancellationToken)
            ?? throw new KeyNotFoundException("Notification not found.");

        _context.Notifications.Remove(notif);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
