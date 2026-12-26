using MediatR;
using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Commands.Notifications;
using EkubCircle.Application.Common.Interfaces;

namespace EkubCircle.Application.Handlers.Notifications;

public class MarkAllNotificationsAsReadCommandHandler : IRequestHandler<MarkAllNotificationsAsReadCommand, int>
{
    private readonly IEkubDbContext _context;

    public MarkAllNotificationsAsReadCommandHandler(IEkubDbContext context)
    {
        _context = context;
    }

    public async Task<int> Handle(MarkAllNotificationsAsReadCommand request, CancellationToken cancellationToken)
    {
        var unread = await _context.Notifications
            .Where(n => n.UserId == request.UserId && !n.IsRead)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        foreach (var n in unread)
        {
            n.IsRead = true;
            n.ReadAt = now;
        }

        if (unread.Count > 0)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }

        return unread.Count;
    }
}
