using Microsoft.EntityFrameworkCore;
using MyFocus.Data;
using MyFocus.Models;

namespace MyFocus.Services;

/// <summary>
/// Her dakika çalışır. Hatırlatma saati gelen kullanıcılara, o gün tamamlanmamış
/// ve geciken görevlerinin özetini TEK bir mail olarak gönderir (günde en fazla bir kez).
/// </summary>
public class DailyReminderService(IServiceScopeFactory scopeFactory, IConfiguration config, ILogger<DailyReminderService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            try
            {
                await RunOnceAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Hatırlatma servisi çalışırken hata oluştu.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RunOnceAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var mail = scope.ServiceProvider.GetRequiredService<IAppEmailSender>();

        var today = Clock.Today;
        var now = Clock.TimeNow;
        var baseUrl = (config["App:BaseUrl"] ?? "https://localhost:7090").TrimEnd('/');

        var users = await db.Users
            .Where(u => u.EmailConfirmed
                        && u.EmailNotificationsEnabled
                        && u.ReminderTime <= now
                        && (u.LastReminderSentOn == null || u.LastReminderSentOn < today))
            .ToListAsync(ct);

        foreach (var user in users)
        {
            var open = await db.Tasks
                .Where(t => t.UserId == user.Id && t.Status != TodoStatus.Tamamlandi && t.DueDate <= today)
                .OrderBy(t => t.Priority).ThenBy(t => t.DueDate).ThenBy(t => t.DueTime)
                .ToListAsync(ct);

            var todays = open.Where(t => t.DueDate == today).ToList();
            var overdue = open.Where(t => t.DueDate < today).ToList();

            if (open.Count > 0 && !string.IsNullOrEmpty(user.Email))
            {
                try
                {
                    await mail.SendAsync(user.Email,
                        $"MyFocus · {open.Count} tamamlanmamış göreviniz var",
                        EmailTemplates.DailyReminder(user.FullName, todays, overdue, $"{baseUrl}/Tasks"), ct);
                }
                catch (Exception ex)
                {
                    // Gönderilemezse işaretlemiyoruz, bir sonraki dakika tekrar denenir.
                    logger.LogError(ex, "Hatırlatma maili gönderilemedi: {Email}", user.Email);
                    continue;
                }
            }

            user.LastReminderSentOn = today;
        }

        if (users.Count > 0) await db.SaveChangesAsync(ct);
    }
}
