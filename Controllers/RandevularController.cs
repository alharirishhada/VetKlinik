using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Admin,Uye,Veteriner")]
public class RandevularController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly RandevuServisi _randevuServisi;

    public RandevularController(ApplicationDbContext context,
                                UserManager<IdentityUser> userManager,
                                RandevuServisi randevuServisi)
    {
        _context = context;
        _userManager = userManager;
        _randevuServisi = randevuServisi;
    }

    private string KullaniciId => _userManager.GetUserId(User)!;
    private bool AdminMi => User.IsInRole("Admin");
    private bool VeterinerMi => User.IsInRole("Veteriner");

    // GÜVENLİK:
    // Admin → tüm randevular
    // Veteriner → sadece kendisine ait randevular
    // Üye → sadece kendi hayvanlarının randevuları
    private IQueryable<Randevu> ErisilebilenRandevular()
    {
        var kullaniciId = KullaniciId;

        var sorgu = _context.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .AsQueryable();

        if (AdminMi) return sorgu;
        if (VeterinerMi) return sorgu.Where(r => r.Veteriner!.KullaniciId == kullaniciId);
        return sorgu.Where(r => r.EvcilHayvan!.SahipId == kullaniciId);
    }

    // GET: Randevular
    public async Task<IActionResult> Index()
    {
        var randevular = await ErisilebilenRandevular()
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();
        return View(randevular);
    }

    // GET: Randevular/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var randevu = await ErisilebilenRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return NotFound();
        return View(randevu);
    }

    // GET: Randevular/Create
    [Authorize(Roles = "Admin,Uye")]
    public async Task<IActionResult> Create(int? evcilHayvanId, int? hizmetId, DateOnly? tarih)
    {
        var kullaniciId = KullaniciId;
        var adminMi = AdminMi;

        var hayvanlar = await _context.EvcilHayvanlar
            .Where(e => adminMi || e.SahipId == kullaniciId)
            .OrderBy(e => e.Ad)
            .ToListAsync();

        var hizmetler = (await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync())
            .Select(h => new { h.Id, Metin = $"{h.Ad} ({h.SureDakika} dk – {h.Ucret:N0} ₺)" });

        var model = new RandevuAlViewModel
        {
            EvcilHayvanId = evcilHayvanId,
            HizmetId = hizmetId,
            Tarih = tarih ?? DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
            Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", evcilHayvanId),
            Hizmetler = new SelectList(hizmetler, "Id", "Metin", hizmetId)
        };

        if (evcilHayvanId.HasValue && hizmetId.HasValue && tarih.HasValue)
        {
            model.AramaYapildi = true;
            model.UygunSaatler = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId.Value, tarih.Value);

            var veterinerler = await _context.Veterinerler
                .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();
            model.Veterinerler = new SelectList(veterinerler, "Id", "AdSoyad");
        }

        return View(model);
    }

    // POST: Randevular/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Uye")]
    public async Task<IActionResult> Create(int evcilHayvanId, int hizmetId, int veterinerId, DateOnly tarih, TimeOnly saat)
    {
        var baslangic = tarih.ToDateTime(saat);

        var sonuc = await _randevuServisi.RandevuOlusturAsync(
            evcilHayvanId, hizmetId, veterinerId, baslangic, KullaniciId, AdminMi);

        if (sonuc.Basarili)
        {
            TempData["Basari"] = "Randevunuz oluşturuldu. Onay bekleniyor.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Create), new { evcilHayvanId, hizmetId, tarih = tarih.ToString("yyyy-MM-dd") });
    }

    // POST: Randevular/Iptal/5  (üye kendi randevusunu iptal eder)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Uye")]
    public async Task<IActionResult> Iptal(int id)
    {
        var randevu = await ErisilebilenRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return NotFound();

        bool iptalEdilebilir =
            (randevu.Durum == RandevuDurumu.Bekliyor || randevu.Durum == RandevuDurumu.Onaylandi)
            && randevu.BaslangicZamani > DateTime.Now;

        if (iptalEdilebilir)
        {
            randevu.Durum = RandevuDurumu.IptalEdildi;
            await _context.SaveChangesAsync();
            TempData["Basari"] = "Randevu iptal edildi.";
        }
        else
        {
            TempData["Hata"] = "Bu randevu iptal edilemez.";
        }
        return RedirectToAction(nameof(Index));
    }

    // POST: Randevular/Onayla/5  (Admin veya ilgili veteriner)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Onayla(int id)
    {
        return await DurumDegistir(id, RandevuDurumu.Onaylandi, "Randevu onaylandı.");
    }

    // POST: Randevular/Reddet/5  (Admin veya ilgili veteriner)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Reddet(int id)
    {
        return await DurumDegistir(id, RandevuDurumu.Reddedildi, "Randevu reddedildi.");
    }

    // Sadece "Bekliyor" durumundaki randevu onaylanabilir/reddedilebilir
    private async Task<IActionResult> DurumDegistir(int id, RandevuDurumu yeniDurum, string mesaj)
    {
        var randevu = await ErisilebilenRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return NotFound();

        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Sadece 'Bekliyor' durumundaki randevular onaylanabilir veya reddedilebilir.";
        }
        else
        {
            randevu.Durum = yeniDurum;
            await _context.SaveChangesAsync();
            TempData["Basari"] = mesaj;
        }
        return RedirectToAction(nameof(Index));
    }

    // GET: Randevular/Tamamla/5  (muayene notu formu)
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Tamamla(int id)
    {
        var randevu = await ErisilebilenRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return NotFound();

        if (randevu.Durum != RandevuDurumu.Onaylandi)
        {
            TempData["Hata"] = "Sadece onaylanmış randevular tamamlanabilir.";
            return RedirectToAction(nameof(Index));
        }
        return View(randevu);
    }

    // POST: Randevular/Tamamla/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Tamamla(int id, string? muayeneNotu)
    {
        var randevu = await ErisilebilenRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return NotFound();

        if (randevu.Durum != RandevuDurumu.Onaylandi)
        {
            TempData["Hata"] = "Sadece onaylanmış randevular tamamlanabilir.";
            return RedirectToAction(nameof(Index));
        }

        if (string.IsNullOrWhiteSpace(muayeneNotu))
        {
            ModelState.AddModelError("MuayeneNotu", "Muayene notu zorunludur.");
            return View(randevu);
        }

        randevu.MuayeneNotu = muayeneNotu.Trim();
        randevu.Durum = RandevuDurumu.Tamamlandi;
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Randevu tamamlandı, muayene notu kaydedildi.";
        return RedirectToAction(nameof(Index));
    }
    // GET: Randevular/Edit/5  (sadece Admin)
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var randevu = await ErisilebilenRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return NotFound();

        // Tamamlanan, reddedilen veya iptal edilen randevu düzenlenemez
        if (randevu.Durum != RandevuDurumu.Bekliyor && randevu.Durum != RandevuDurumu.Onaylandi)
        {
            TempData["Hata"] = "Sadece bekleyen veya onaylanmış randevular düzenlenebilir.";
            return RedirectToAction(nameof(Index));
        }

        var model = new RandevuDuzenleViewModel
        {
            Id = randevu.Id,
            HayvanAdi = randevu.EvcilHayvan?.Ad,
            SahipEmail = randevu.EvcilHayvan?.Sahip?.Email,
            HizmetId = randevu.HizmetId,
            VeterinerId = randevu.VeterinerId,
            Tarih = DateOnly.FromDateTime(randevu.BaslangicZamani),
            Saat = TimeOnly.FromDateTime(randevu.BaslangicZamani)
        };

        await DuzenleListeleriniDoldurAsync(model);
        return View(model);
    }

    // POST: Randevular/Edit/5  (sadece Admin)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id, RandevuDuzenleViewModel model)
    {
        if (id != model.Id) return NotFound();

        // Sunucu tarafı doğrulama
        if (!ModelState.IsValid)
        {
            await DuzenleListeleriniDoldurAsync(model);
            return View(model);
        }

        // İş kuralları servis katmanında (oluşturma ile aynı kurallar)
        var sonuc = await _randevuServisi.RandevuGuncelleAsync(
            model.Id, model.HizmetId, model.VeterinerId, model.Tarih.ToDateTime(model.Saat));

        if (sonuc.Basarili)
        {
            TempData["Basari"] = "Randevu güncellendi ve yeniden onay için 'Bekliyor' durumuna alındı.";
            return RedirectToAction(nameof(Index));
        }

        // Kural ihlali: nedenini formda göster
        ModelState.AddModelError(string.Empty, sonuc.Hata!);
        await DuzenleListeleriniDoldurAsync(model);
        return View(model);
    }

    // Düzenleme formundaki hizmet ve veteriner listelerini doldurur
    private async Task DuzenleListeleriniDoldurAsync(RandevuDuzenleViewModel model)
    {
        var hizmetler = (await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync())
            .Select(h => new { h.Id, Metin = $"{h.Ad} ({h.SureDakika} dk – {h.Ucret:N0} ₺)" });
        model.Hizmetler = new SelectList(hizmetler, "Id", "Metin", model.HizmetId);

        var veterinerler = await _context.Veterinerler.OrderBy(v => v.AdSoyad).ToListAsync();
        model.Veterinerler = new SelectList(veterinerler, "Id", "AdSoyad", model.VeterinerId);
    }
    // GET: Randevular/Delete/5  (sadece Admin)
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var randevu = await ErisilebilenRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return NotFound();
        return View(randevu);
    }

    // POST: Randevular/Delete/5  (sadece Admin)
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var randevu = await _context.Randevular.FindAsync(id);
        if (randevu != null)
        {
            _context.Randevular.Remove(randevu);
            await _context.SaveChangesAsync();
            TempData["Basari"] = "Randevu silindi.";
        }
        return RedirectToAction(nameof(Index));
    }
}