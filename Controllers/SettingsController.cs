using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyFocus.Data;
using MyFocus.Models;
using MyFocus.Services;
using MyFocus.ViewModels;

namespace MyFocus.Controllers;

public class SettingsController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ApplicationDbContext db,
    IAppEmailSender emailSender,
    ILogger<SettingsController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await userManager.GetUserAsync(User);
        if (user == null) return RedirectToAction("Login", "Account");

        ViewBag.ChangePassword = new ChangePasswordViewModel();
        return View(ToVm(user));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(SettingsViewModel model)
    {
        var user = await userManager.GetUserAsync(User);
        if (user == null) return RedirectToAction("Login", "Account");

        if (!ModelState.IsValid)
        {
            model.Email = user.Email;
            ViewBag.ChangePassword = new ChangePasswordViewModel();
            return View(model);
        }

        var timeChanged = user.ReminderTime != model.ReminderTime;
        user.FullName = model.FullName.Trim();
        user.EmailNotificationsEnabled = model.EmailNotificationsEnabled;
        user.ReminderTime = model.ReminderTime;
        // Saat bugün için daha ileri bir saate alındıysa bugünün hatırlatması tekrar gidebilsin
        if (timeChanged && model.ReminderTime > Clock.TimeNow) user.LastReminderSentOn = null;

        await userManager.UpdateAsync(user);
        TempData["Success"] = "Ayarlarınız kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword([Bind(Prefix = "ChangePassword")] ChangePasswordViewModel model)
    {
        var user = await userManager.GetUserAsync(User);
        if (user == null) return RedirectToAction("Login", "Account");

        if (ModelState.IsValid)
        {
            var result = await userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (result.Succeeded)
            {
                await signInManager.RefreshSignInAsync(user);
                TempData["Success"] = "Şifreniz değiştirildi.";
                return RedirectToAction(nameof(Index));
            }
            foreach (var e in result.Errors) ModelState.AddModelError("ChangePassword", e.Description);
        }

        ViewBag.ChangePassword = model;
        ViewBag.OpenPasswordTab = true;
        return View(nameof(Index), ToVm(user));
    }

    /// <summary>Gmail ayarlarını denemek için bugünkü özet maili hemen gönderir.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SendTestReminder()
    {
        var user = await userManager.GetUserAsync(User);
        if (user == null) return RedirectToAction("Login", "Account");

        var today = Clock.Today;
        var open = await db.Tasks.AsNoTracking()
            .Where(t => t.UserId == user.Id && t.Status != TodoStatus.Tamamlandi && t.DueDate <= today)
            .OrderBy(t => t.Priority).ThenBy(t => t.DueDate)
            .ToListAsync();

        try
        {
            var url = Url.Action("Index", "Tasks", null, Request.Scheme)!;
            await emailSender.SendAsync(user.Email!, "MyFocus · Test hatırlatma maili",
                EmailTemplates.DailyReminder(user.FullName, open.Where(t => t.DueDate == today).ToList(), open.Where(t => t.DueDate < today).ToList(), url));
            TempData["Success"] = $"Test maili {user.Email} adresine gönderildi.";
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Test maili gönderilemedi");
            TempData["Error"] = "Mail gönderilemedi. Gmail ayarlarınızı (uygulama şifresi) kontrol edin.";
        }
        return RedirectToAction(nameof(Index));
    }

    private static SettingsViewModel ToVm(ApplicationUser u) => new()
    {
        FullName = u.FullName,
        Email = u.Email,
        EmailNotificationsEnabled = u.EmailNotificationsEnabled,
        ReminderTime = u.ReminderTime
    };
}
