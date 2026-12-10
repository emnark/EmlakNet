using EmlakNet.Web.Models;
using EmlakNet.Web.Services;
using EmlakNet.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace EmlakNet.Web.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IEmailService _emailService;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IEmailService emailService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _emailService = emailService;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null) =>
        View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user != null && !await _userManager.IsEmailConfirmedAsync(user))
        {
            ModelState.AddModelError(string.Empty, "Giriş yapabilmek için önce e-posta adresinizi doğrulamalısınız.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            model.Email, model.Password, model.RememberMe, lockoutOnFailure: false);

        if (result.Succeeded)
            return !string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl)
                ? Redirect(model.ReturnUrl)
                : RedirectToAction("Index", "Home");

        ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
        return View(model);
    }

    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (result.Succeeded)
        {
            await _userManager.AddToRoleAsync(user, "Uye");

            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var confirmLink = Url.Action(
                nameof(ConfirmEmail),
                "Account",
                new { userId = user.Id, token },
                protocol: Request.Scheme);

            ViewBag.Email = user.Email;

            if (_emailService.IsConfigured)
            {
                var htmlBody = $@"
                    <div style='font-family:Segoe UI,Arial,sans-serif;max-width:520px;margin:auto;padding:24px;border:1px solid #e2e8f0;border-radius:10px;'>
                        <h2 style='color:#0f2942;margin-top:0;'>EmlakNet Hesap Doğrulama</h2>
                        <p>Merhaba <strong>{user.FullName}</strong>,</p>
                        <p>EmlakNet hesabınızı aktifleştirmek için aşağıdaki butona tıklayın:</p>
                        <p style='text-align:center;margin:24px 0;'>
                            <a href='{confirmLink}' style='background:#10b981;color:#fff;padding:12px 24px;text-decoration:none;border-radius:6px;font-weight:bold;'>
                                E-postamı Doğrula
                            </a>
                        </p>
                    </div>";

                await _emailService.SendEmailAsync(user.Email!, "EmlakNet - E-posta Doğrulama", htmlBody);
                ViewBag.MailSent = true;
            }
            else
            {
                // SMTP ayarlı değilse yerel geliştirme modunda linki ekranda göster
                ViewBag.MailSent = false;
                ViewBag.ConfirmLink = confirmLink;
            }

            return View("ConfirmEmailInfo");
        }

        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error.Description);

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> ConfirmEmail(string userId, string token)
    {
        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token))
            return RedirectToAction("Index", "Home");

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            ViewBag.Success = false;
            ViewBag.Message = "Kullanıcı bulunamadı.";
            return View("ConfirmEmailResult");
        }

        var result = await _userManager.ConfirmEmailAsync(user, token);
        ViewBag.Success = result.Succeeded;
        ViewBag.Message = result.Succeeded
            ? "E-posta adresiniz başarıyla doğrulandı! Artık giriş yapabilirsiniz."
            : "Doğrulama bağlantısı geçersiz veya süresi dolmuş.";

        return View("ConfirmEmailResult");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied() => View();
}
