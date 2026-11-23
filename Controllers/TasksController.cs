using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyFocus.Data;
using MyFocus.Models;
using MyFocus.Services;
using MyFocus.ViewModels;

namespace MyFocus.Controllers;

public class TasksController(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : Controller
{
    private string UserId => userManager.GetUserId(User)!;

    /// <summary>Her sorgu SADECE giriş yapan kullanıcının görevlerini getirir.</summary>
    private IQueryable<TodoTask> MyTasks => db.Tasks.Where(t => t.UserId == UserId);

    // ---------- Liste ----------
    public async Task<IActionResult> Index([FromQuery] TaskFilter filter)
    {
        var today = Clock.Today;
        var query = MyTasks;

        query = filter.View switch
        {
            TaskView.Bugun => query.Where(t => t.DueDate == today && t.Status != TodoStatus.Tamamlandi),
            TaskView.Gecikenler => query.Where(t => t.DueDate < today && t.Status != TodoStatus.Tamamlandi),
            TaskView.Yaklasanlar => query.Where(t => t.DueDate > today && t.Status != TodoStatus.Tamamlandi),
            TaskView.Tamamlananlar => query.Where(t => t.Status == TodoStatus.Tamamlandi),
            _ => query
        };

        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var q = filter.Q.Trim();
            query = query.Where(t => t.Title.Contains(q) || (t.Description != null && t.Description.Contains(q)));
        }
        if (filter.Category is { } c) query = query.Where(t => t.Category == c);
        if (filter.Priority is { } p) query = query.Where(t => t.Priority == p);
        if (filter.Status is { } s) query = query.Where(t => t.Status == s);

        query = filter.Sort switch
        {
            "priority" => query.OrderBy(t => t.Priority).ThenBy(t => t.DueDate).ThenBy(t => t.DueTime),
            "created" => query.OrderByDescending(t => t.CreatedAt),
            "title" => query.OrderBy(t => t.Title),
            // Varsayılan: tamamlanmamışlar önce, sonra tarihe ve önceliğe göre
            _ => query.OrderBy(t => t.Status == TodoStatus.Tamamlandi).ThenBy(t => t.DueDate).ThenBy(t => t.DueTime).ThenBy(t => t.Priority)
        };

        var counts = await MyTasks
            .GroupBy(_ => 1)
            .Select(g => new
            {
                All = g.Count(),
                Today = g.Count(t => t.DueDate == today && t.Status != TodoStatus.Tamamlandi),
                Overdue = g.Count(t => t.DueDate < today && t.Status != TodoStatus.Tamamlandi),
                Upcoming = g.Count(t => t.DueDate > today && t.Status != TodoStatus.Tamamlandi),
                Done = g.Count(t => t.Status == TodoStatus.Tamamlandi)
            })
            .FirstOrDefaultAsync();

        return View(new TaskListViewModel
        {
            Filter = filter,
            Today = today,
            Tasks = await query.AsNoTracking().ToListAsync(),
            Counts = new()
            {
                [TaskView.Tumu] = counts?.All ?? 0,
                [TaskView.Bugun] = counts?.Today ?? 0,
                [TaskView.Gecikenler] = counts?.Overdue ?? 0,
                [TaskView.Yaklasanlar] = counts?.Upcoming ?? 0,
                [TaskView.Tamamlananlar] = counts?.Done ?? 0
            }
        });
    }

    // ---------- Ekle ----------
    [HttpGet]
    public IActionResult Create(TaskCategory? category = null) =>
        View(new TaskFormViewModel { DueDate = Clock.Today, Category = category ?? TaskCategory.Gundelik });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TaskFormViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var task = new TodoTask { UserId = UserId };
        Apply(model, task);
        db.Tasks.Add(task);
        await db.SaveChangesAsync();

        TempData["Success"] = $"\"{task.Title}\" görevi eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Düzenle ----------
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var t = await MyTasks.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (t == null) return NotFound();

        return View(new TaskFormViewModel
        {
            Id = t.Id, Title = t.Title, Description = t.Description, Category = t.Category,
            Priority = t.Priority, Status = t.Status, DueDate = t.DueDate, DueTime = t.DueTime
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TaskFormViewModel model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid) return View(model);

        var task = await MyTasks.FirstOrDefaultAsync(x => x.Id == id);
        if (task == null) return NotFound();

        Apply(model, task);
        await db.SaveChangesAsync();

        TempData["Success"] = "Görev güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Sil ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, string? returnUrl)
    {
        var task = await MyTasks.FirstOrDefaultAsync(x => x.Id == id);
        if (task == null) return NotFound();

        db.Tasks.Remove(task);
        await db.SaveChangesAsync();

        TempData["Success"] = $"\"{task.Title}\" görevi silindi.";
        return BackTo(returnUrl);
    }

    // ---------- Tamamla / Geri al ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id, string? returnUrl)
    {
        var task = await MyTasks.FirstOrDefaultAsync(x => x.Id == id);
        if (task == null) return NotFound();

        SetStatus(task, task.IsCompleted ? TodoStatus.Yapilacak : TodoStatus.Tamamlandi);
        await db.SaveChangesAsync();
        return BackTo(returnUrl);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, TodoStatus status, string? returnUrl)
    {
        var task = await MyTasks.FirstOrDefaultAsync(x => x.Id == id);
        if (task == null) return NotFound();

        SetStatus(task, status);
        await db.SaveChangesAsync();
        return BackTo(returnUrl);
    }

    // ---------- Yardımcılar ----------
    private static void Apply(TaskFormViewModel m, TodoTask t)
    {
        t.Title = m.Title.Trim();
        t.Description = string.IsNullOrWhiteSpace(m.Description) ? null : m.Description.Trim();
        t.Category = m.Category;
        t.Priority = m.Priority;
        t.DueDate = m.DueDate;
        t.DueTime = m.DueTime;
        SetStatus(t, m.Status);
    }

    private static void SetStatus(TodoTask t, TodoStatus status)
    {
        if (status == TodoStatus.Tamamlandi && t.Status != TodoStatus.Tamamlandi) t.CompletedAt = DateTime.UtcNow;
        if (status != TodoStatus.Tamamlandi) t.CompletedAt = null;
        t.Status = status;
    }

    private IActionResult BackTo(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
}
