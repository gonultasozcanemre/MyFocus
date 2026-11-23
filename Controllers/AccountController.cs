using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using MyFocus.Models;
using MyFocus.Services;
using MyFocus.ViewModels;

namespace MyFocus.Controllers;

[AllowAnonymous]
public class AccountController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IAppEmailSender emailSender,
    ILogger<AccountController> logger) : Controller
{
    // ---------- Kayıt ----------
    [HttpGet]
    public IActionResult Register() => User.Identity?.IsAuthenticated == true ? RedirectToDashboard() : View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            FullName = model.FullName.Trim()
        };

        var result = await userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) ModelState.AddModelError(string.Empty, e.Description);
            return View(model);
        }

        logger.LogInformation("Yeni kullanıcı kaydoldu: {Email}", user.Email);
        await SendConfirmationEmailAsync(user);
        return RedirectToAction(nameof(RegisterConfirmation), new { email = user.Email });
    }

    [HttpGet]
    public IActionResult RegisterConfirmation(string email)
    {
        ViewBag.Email = email;
        return View();
    }

    // ---------- E-posta doğrulama ----------
    [HttpGet]
    public async Task<IActionResult> ConfirmEmail(string userId, string token)
    {
        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token)) return RedirectToAction(nameof(Login));

        var user = await userManager.FindByIdAsync(userId);
        var ok = false;
        if (user != null)
        {
            var decoded = DecodeToken(token);
            ok = decoded != null && (await userManager.ConfirmEmailAsync(user, decoded)).Succeeded;
        }

        ViewBag.Success = ok;
        return View();
    }

    [HttpGet]
    public IActionResult ResendConfirmation() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendConfirmation(ResendConfirmationViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await userManager.FindByEmailAsync(model.Email);
        if (user is { EmailConfirmed: false }) await SendConfirmationEmailAsync(user);

        // Hangi e-postanın kayıtlı olduğu belli olmasın diye her durumda aynı mesaj
        TempData["Info"] = "Bu e-posta kayıtlıysa ve henüz doğrulanmadıysa yeni doğrulama linki gönderildi.";
        return RedirectToAction(nameof(Login));
    }

    // ---------- Giriş / Çıkış ----------
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToDashboard();
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await signInManager.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl)) return LocalRedirect(model.ReturnUrl);
            return RedirectToDashboard();
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Çok fazla hatalı deneme yaptınız. Hesabınız 15 dakika kilitlendi.");
        }
        else if (result.IsNotAllowed)
        {
            ModelState.AddModelError(string.Empty, "Giriş yapmadan önce e-posta adresinizi doğrulamalısınız.");
            ViewBag.ShowResend = true;
        }
        else
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
        }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // ---------- Şifremi unuttum ----------
    [HttpGet]
    public IActionResult ForgotPassword() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await userManager.FindByEmailAsync(model.Email);
        if (user != null && await userManager.IsEmailConfirmedAsync(user))
        {
            var token = EncodeToken(await userManager.GeneratePasswordResetTokenAsync(user));
            var url = Url.Action(nameof(ResetPassword), "Account", new { userId = user.Id, token }, Request.Scheme)!;
            await emailSender.SendAsync(user.Email!, "MyFocus · Şifre sıfırlama", EmailTemplates.ResetPassword(user.FullName, url));
        }

        // Kullanıcı yoksa bile aynı ekran: hangi e-postaların kayıtlı olduğu öğrenilemez
        return RedirectToAction(nameof(ForgotPasswordConfirmation));
    }

    [HttpGet]
    public IActionResult ForgotPasswordConfirmation() => View();

    [HttpGet]
    public IActionResult ResetPassword(string userId, string token)
    {
        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token)) return RedirectToAction(nameof(Login));
        return View(new ResetPasswordViewModel { UserId = userId, Token = token });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await userManager.FindByIdAsync(model.UserId);
        var decoded = DecodeToken(model.Token);
        if (user == null || decoded == null)
        {
            ModelState.AddModelError(string.Empty, "Link geçersiz veya süresi dolmuş.");
            return View(model);
        }

        var result = await userManager.ResetPasswordAsync(user, decoded, model.Password);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) ModelState.AddModelError(string.Empty, e.Description);
            return View(model);
        }

        // Kilitliyse açalım
        await userManager.SetLockoutEndDateAsync(user, null);
        await userManager.ResetAccessFailedCountAsync(user);

        TempData["Success"] = "Şifreniz güncellendi. Yeni şifrenizle giriş yapabilirsiniz.";
        return RedirectToAction(nameof(Login));
    }

    // ---------- Yardımcılar ----------
    private async Task SendConfirmationEmailAsync(ApplicationUser user)
    {
        var token = EncodeToken(await userManager.GenerateEmailConfirmationTokenAsync(user));
        var url = Url.Action(nameof(ConfirmEmail), "Account", new { userId = user.Id, token }, Request.Scheme)!;
        await emailSender.SendAsync(user.Email!, "MyFocus · E-posta doğrulama", EmailTemplates.ConfirmEmail(user.FullName, url));
    }

    private static string EncodeToken(string token) => WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

    private static string? DecodeToken(string token)
    {
        try { return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token)); }
        catch (FormatException) { return null; }
    }

    private IActionResult RedirectToDashboard() => RedirectToAction("Index", "Dashboard");
}
