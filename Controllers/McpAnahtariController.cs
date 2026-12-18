using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Controllers;
// Kullanıcının yapay zekâ asistanına vereceği MCP anahtarını yönetir
// MCP araçları evcil hayvan sahibine yönelik olduğu için sayfa sadece Uye rolüne açık
[Authorize(Roles = "Uye")]
public class McpAnahtariController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;

    public McpAnahtariController(UserManager<IdentityUser> userManager)
    {
        _userManager = userManager;
    }

    // GET: McpAnahtari
    public async Task<IActionResult> Index()
    {
        var kullanici = await _userManager.GetUserAsync(User);
        if (kullanici == null) return Challenge();

        ViewData["Anahtar"] = await _userManager.GetAuthenticationTokenAsync(
            kullanici, McpAnahtarDogrulayici.SaglayiciAdi, McpAnahtarDogrulayici.TokenAdi);
        ViewData["McpAdresi"] = $"{Request.Scheme}://{Request.Host}/mcp";
        return View();
    }

    // POST: McpAnahtari/Olustur  (yeni anahtar üretir, eskisi geçersiz olur)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur()
    {
        var kullanici = await _userManager.GetUserAsync(User);
        if (kullanici == null) return Challenge();

        // Tahmin edilemez, 64 karakterlik rastgele anahtar
        var anahtar = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

        await _userManager.SetAuthenticationTokenAsync(
            kullanici, McpAnahtarDogrulayici.SaglayiciAdi, McpAnahtarDogrulayici.TokenAdi, anahtar);

        TempData["Basari"] = "Yeni MCP anahtarı oluşturuldu. Eski anahtar artık geçersiz.";
        return RedirectToAction(nameof(Index));
    }
}