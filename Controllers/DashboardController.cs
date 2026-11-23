using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyFocus.Data;
using MyFocus.Models;
using MyFocus.Services;
using MyFocus.ViewModels;

namespace MyFocus.Controllers;

public class DashboardController(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        var user = await userManager.GetUserAsync(User);
        if (user == null) return RedirectToAction("Login", "Account");

        var userId = user.Id;
        var today = Clock.Today;

        // Kullanıcının görev sayısı makul olduğu için tek sorguda çekip bellekte hesaplıyoruz.
        var tasks = await db.Tasks.AsNoTracking().Where(t => t.UserId == userId).ToListAsync();

        var open = tasks.Where(t => !t.IsCompleted).ToList();

        // Son 7 gün: tamamlanan ve eklenen görevler (Türkiye saatine göre)
        var last7 = Enumerable.Range(0, 7).Select(i => today.AddDays(i - 6)).ToList();
        var completedByDay = tasks.Where(t => t.CompletedAt != null)
            .GroupBy(t => DateOnly.FromDateTime(Clock.ToLocal(t.CompletedAt!.Value)))
            .ToDictionary(g => g.Key, g => g.Count());
        var createdByDay = tasks
            .GroupBy(t => DateOnly.FromDateTime(Clock.ToLocal(t.CreatedAt)))
            .ToDictionary(g => g.Key, g => g.Count());

        var vm = new DashboardViewModel
        {
            FullName = user.FullName,
            Today = today,
            TotalCount = tasks.Count,
            CompletedCount = tasks.Count(t => t.IsCompleted),
            InProgressCount = tasks.Count(t => t.Status == TodoStatus.DevamEdiyor),
            TodayOpenCount = open.Count(t => t.DueDate == today),
            TodayDoneCount = tasks.Count(t => t.IsCompleted && t.DueDate == today),
            OverdueCount = open.Count(t => t.DueDate < today),

            Categories = Enum.GetValues<TaskCategory>()
                .Select(c => new CategoryStat(c, tasks.Count(t => t.Category == c), tasks.Count(t => t.Category == c && t.IsCompleted)))
                .ToList(),
            OpenByPriority = Enum.GetValues<TaskPriority>()
                .Select(p => new PriorityStat(p, open.Count(t => t.Priority == p)))
                .ToList(),
            Last7Days = last7
                .Select(d => new DayStat(d, completedByDay.GetValueOrDefault(d), createdByDay.GetValueOrDefault(d)))
                .ToList(),

            TodayTasks = tasks.Where(t => t.DueDate == today)
                .OrderBy(t => t.IsCompleted).ThenBy(t => t.Priority).ThenBy(t => t.DueTime).ToList(),
            OverdueTasks = open.Where(t => t.DueDate < today)
                .OrderBy(t => t.DueDate).ThenBy(t => t.Priority).Take(5).ToList(),
            UpcomingTasks = open.Where(t => t.DueDate > today && t.DueDate <= today.AddDays(7))
                .OrderBy(t => t.DueDate).ThenBy(t => t.Priority).Take(5).ToList(),

            NotificationsEnabled = user.EmailNotificationsEnabled,
            ReminderTime = user.ReminderTime
        };

        return View(vm);
    }
}
