using System.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public HomeController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Ana sayfa: üyeye en yakın randevusunu, diğerlerine klinik bilgisini gösterir
        public async Task<IActionResult> Index()
        {
            // Üye ise: kendi hayvanlarının ileri tarihli, bekleyen/onaylı en yakın randevusu (LINQ)
            if (User.IsInRole(RolVeAdminOlusturucu.Uye))
            {
                var kullaniciId = _userManager.GetUserId(User);
                var simdi = DateTime.Now;

                ViewBag.YaklasanRandevu = await _context.Randevular
                    .Include(r => r.EvcilHayvan)
                    .Include(r => r.Hizmet)
                    .Include(r => r.Veteriner)
                    .Where(r => r.EvcilHayvan!.SahipId == kullaniciId
                             && r.BaslangicZamani > simdi
                             && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
                    .OrderBy(r => r.BaslangicZamani)
                    .FirstOrDefaultAsync();
            }

            // Klinik bilgisi (çalışma saatleri)
            ViewBag.Klinik = await _context.Klinikler.FirstOrDefaultAsync();

            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}