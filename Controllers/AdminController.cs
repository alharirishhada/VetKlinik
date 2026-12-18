using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public AdminController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: /Admin
    public async Task<IActionResult> Index()
    {
        // 1) Özet sayılar
        var model = new AdminPanelViewModel
        {
            KlinikSayisi = await _context.Klinikler.CountAsync(),
            HizmetSayisi = await _context.Hizmetler.CountAsync(),
            VeterinerSayisi = await _context.Veterinerler.CountAsync(),
            UyeSayisi = (await _userManager.GetUsersInRoleAsync(RolVeAdminOlusturucu.Uye)).Count,
            HayvanSayisi = await _context.EvcilHayvanlar.CountAsync(),
            RandevuSayisi = await _context.Randevular.CountAsync(),
            BekleyenRandevuSayisi = await _context.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor)
        };

        // 2) Onay bekleyen en yakın 5 randevu (LINQ: Where + OrderBy + Take)
        model.BekleyenRandevular = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .Where(r => r.Durum == RandevuDurumu.Bekliyor)
            .OrderBy(r => r.BaslangicZamani)
            .Take(5)
            .ToListAsync();

        // 3) Hizmet türüne göre randevu sayısı ve ciro (LINQ: GroupBy + Count + Sum)
        //    İptal edilen ve reddedilen randevular hesaba katılmaz.
        //    SQLite decimal toplamayı desteklemediği için gruplama bellekte yapılır.
        var gecerliRandevular = await _context.Randevular
            .Include(r => r.Hizmet)
            .Where(r => r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi)
            .ToListAsync();

        model.HizmetRaporu = gecerliRandevular
            .GroupBy(r => r.Hizmet!.Ad)
            .Select(g => new HizmetRaporSatiri(g.Key, g.Count(), g.Sum(r => r.Ucret)))
            .OrderByDescending(s => s.RandevuSayisi)
            .ToList();

        return View(model);
    }
}