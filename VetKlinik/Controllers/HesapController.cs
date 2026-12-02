using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;   // [Authorize] için
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.ViewModels;
using VetKlinik.Services;                   // ITokenService için

namespace VetKlinik.Controllers;

public class HesapController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager) : Controller
{
    [HttpGet]
    public IActionResult Kayit() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        if (!ModelState.IsValid) return View(model); // sunucu taraflı doğrulama

        var kullanici = new ApplicationUser { UserName = model.Email, Email = model.Email, AdSoyad = model.AdSoyad };
        var sonuc = await userManager.CreateAsync(kullanici, model.Sifre); // şifre hash'lenerek saklanır
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);
            return View(model);
        }

        await userManager.AddToRoleAsync(kullanici, Roller.Uye); // kayıt olan herkes "Üye"
        await signInManager.SignInAsync(kullanici, isPersistent: false);
        TempData["Basari"] = "Hoş geldin! Şimdi evcil hayvanını ekleyebilirsin.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(model);

        var sonuc = await signInManager.PasswordSignInAsync(model.Email, model.Sifre, model.BeniHatirla, lockoutOnFailure: false);
        if (!sonuc.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        // Açık yönlendirme saldırısına karşı yalnızca site içi adreslere dön
        if (Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult ErisimEngellendi() => View();
        // MCP istemcisi (MCP Inspector, VS Code) için kişisel erişim token'ı
    [Authorize]
    [HttpGet]
    public IActionResult McpToken() => View();

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> McpToken([FromServices] ITokenService tokenService)
    {
        var kullanici = await userManager.GetUserAsync(User);
        if (kullanici is null) return Challenge();

        ViewBag.Token = await tokenService.TokenUretAsync(kullanici);
        return View();
    }
}