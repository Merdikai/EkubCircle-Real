using Microsoft.EntityFrameworkCore;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Domain.Entities;
using EkubCircle.Domain.Enums;

namespace EkubCircle.API.Services;

/// <summary>
/// Periodic background worker that sends deduplicated due-date reminders
/// for active Ekub rounds due within the next 24 hours.
/// </summary>
public class DueDateReminderHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DueDateReminderHostedService> _logger;
    private static readonly TimeSpan Interval = TimeSpan.FromHours(6);

    public DueDateReminderHostedService(IServiceScopeFactory scopeFactory, ILogger<DueDateReminderHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Delay slightly so startup migrations and seeding finish cleanly
        await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SendUpcomingRemindersAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while sending Ekub due-date reminders.");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }

    private async Task SendUpcomingRemindersAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IEkubDbContext>();

        var now = DateTime.UtcNow;
        var windowEnd = now.AddHours(24);
        var dedupCutoff = now.AddHours(-20);

        var openRounds = await db.Rounds
            .Include(r => r.Circle).ThenInclude(c => c!.Members)
            .Include(r => r.Payments)
            .Where(r => r.Status == RoundStatus.Open
                && r.DueDate.HasValue
                && r.DueDate.Value >= now
                && r.DueDate.Value <= windowEnd
                && r.Circle != null
                && r.Circle.Status == CircleStatus.Active)
            .ToListAsync(ct);

        if (openRounds.Count == 0) return;

        var circleIds = openRounds.Select(r => r.CircleId).Distinct().ToList();
        var recentReminders = await db.Notifications
            .AsNoTracking()
            .Where(n => n.Type == "DueDateReminder"
                && n.RelatedEntityId.HasValue
                && circleIds.Contains(n.RelatedEntityId.Value)
                && n.CreatedAt >= dedupCutoff)
            .Select(n => new { n.UserId, CircleId = n.RelatedEntityId!.Value, n.Message })
            .ToListAsync(ct);

        var created = 0;
        foreach (var round in openRounds)
        {
            var paidMemberIds = round.Payments
                .Where(p => p.PaymentType == PaymentType.Contribution && p.Status == PaymentStatus.Paid)
                .Select(p => p.MemberId)
                .ToHashSet();

            var roundMarker = $"Round #{round.RoundNumber} ";
            foreach (var member in round.Circle!.Members.Where(m => !paidMemberIds.Contains(m.Id)))
            {
                var alreadyReminded = recentReminders.Any(n =>
                    n.UserId == member.UserId
                    && n.CircleId == round.CircleId
                    && n.Message.Contains(roundMarker, StringComparison.Ordinal));

                if (!alreadyReminded)
                {
                    db.Notifications.Add(new Notification
                    {
                        UserId = member.UserId,
                        Type = "DueDateReminder",
                        Title = "Contribution Due Soon",
                        Message = $"Round #{round.RoundNumber} contribution of {round.Circle.ContributionAmount:N2} ETB for '{round.Circle.Name}' is due within 24 hours.",
                        RelatedEntityId = round.CircleId,
                        CreatedAt = now
                    });
                    created++;
                }
            }
        }

        if (created > 0)
        {
            await db.SaveChangesAsync(ct);
            _logger.LogInformation("Sent {Count} Ekub due-date reminder notifications.", created);
        }
    }
}
