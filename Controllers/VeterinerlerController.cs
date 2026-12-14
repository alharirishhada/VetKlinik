using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Admin")]
public class VeterinerlerController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public VeterinerlerController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Create ve Edit formlarındaki klinik listesi ve hizmet kutucuklarını doldurur
    private async Task FormListeleriniDoldur(int? seciliKlinikId = null, IEnumerable<int>? seciliHizmetIdler = null)
    {
        ViewData["KlinikId"] = new SelectList(
            await _context.Klinikler.OrderBy(k => k.Ad).ToListAsync(), "Id", "Ad", seciliKlinikId);
        ViewData["Hizmetler"] = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        ViewData["SeciliHizmetIdler"] = seciliHizmetIdler?.ToList() ?? new List<int>();
    }

    // GET: Veterinerler
    public async Task<IActionResult> Index()
    {
        var veterinerler = await _context.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Hizmetler)
            .Include(v => v.Kullanici)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
        return View(veterinerler);
    }

    // GET: Veterinerler/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var veteriner = await _context.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Hizmetler)
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        return View(veteriner);
    }

    // GET: Veterinerler/Create
    public async Task<IActionResult> Create()
    {
        await FormListeleriniDoldur();
        return View();
    }

    // POST: Veterinerler/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("AdSoyad,Uzmanlik,Telefon,KlinikId")] Veteriner veteriner,
        int[] seciliHizmetIdler)
    {
        if (ModelState.IsValid)
        {
            veteriner.Hizmetler = await _context.Hizmetler
                .Where(h => seciliHizmetIdler.Contains(h.Id))
                .ToListAsync();

            _context.Add(veteriner);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        await FormListeleriniDoldur(veteriner.KlinikId, seciliHizmetIdler);
        return View(veteriner);
    }

    // GET: Veterinerler/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        await FormListeleriniDoldur(veteriner.KlinikId, veteriner.Hizmetler.Select(h => h.Id));
        return View(veteriner);
    }

    // POST: Veterinerler/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,AdSoyad,Uzmanlik,Telefon,KlinikId")] Veteriner form,
        int[] seciliHizmetIdler)
    {
        if (id != form.Id) return NotFound();

        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        if (ModelState.IsValid)
        {
            veteriner.AdSoyad = form.AdSoyad;
            veteriner.Uzmanlik = form.Uzmanlik;
            veteriner.Telefon = form.Telefon;
            veteriner.KlinikId = form.KlinikId;

            veteriner.Hizmetler.Clear();
            var seciliHizmetler = await _context.Hizmetler
                .Where(h => seciliHizmetIdler.Contains(h.Id))
                .ToListAsync();
            foreach (var hizmet in seciliHizmetler)
            {
                veteriner.Hizmetler.Add(hizmet);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        await FormListeleriniDoldur(form.KlinikId, seciliHizmetIdler);
        return View(form);
    }

    // GET: Veterinerler/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var veteriner = await _context.Veterinerler
            .Include(v => v.Klinik)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        return View(veteriner);
    }

    // POST: Veterinerler/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var veteriner = await _context.Veterinerler.FindAsync(id);
        if (veteriner != null)
        {
            // Randevusu olan veteriner silinemez (geçmiş kayıtlar korunur)
            if (await _context.Randevular.AnyAsync(r => r.VeterinerId == id))
            {
                TempData["Hata"] = "Bu veterinerin randevuları olduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            _context.Veterinerler.Remove(veteriner);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    // GET: Veterinerler/HesapOlustur/5
    public async Task<IActionResult> HesapOlustur(int id)
    {
        var veteriner = await _context.Veterinerler.FindAsync(id);
        if (veteriner == null) return NotFound();

        if (veteriner.KullaniciId != null)
        {
            TempData["Hata"] = "Bu veterinerin zaten bir hesabı var.";
            return RedirectToAction(nameof(Index));
        }

        return View(new VeterinerHesapViewModel { VeterinerId = id, VeterinerAdi = veteriner.AdSoyad });
    }

    // POST: Veterinerler/HesapOlustur
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HesapOlustur(VeterinerHesapViewModel model)
    {
        var veteriner = await _context.Veterinerler.FindAsync(model.VeterinerId);
        if (veteriner == null) return NotFound();
        if (veteriner.KullaniciId != null) return RedirectToAction(nameof(Index));

        if (!ModelState.IsValid)
        {
            model.VeterinerAdi = veteriner.AdSoyad;
            return View(model);
        }

        var kullanici = new IdentityUser
        {
            UserName = model.Email,
            Email = model.Email,
            EmailConfirmed = true
        };

        var sonuc = await _userManager.CreateAsync(kullanici, model.Sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
            {
                ModelState.AddModelError("", hata.Description);
            }
            model.VeterinerAdi = veteriner.AdSoyad;
            return View(model);
        }

        // UyeUserManager yeni hesaba otomatik "Uye" rolü verir;
        // veteriner hesabı için bunu "Veteriner" rolüyle değiştiriyoruz
        await _userManager.RemoveFromRoleAsync(kullanici, RolVeAdminOlusturucu.Uye);
        await _userManager.AddToRoleAsync(kullanici, RolVeAdminOlusturucu.Veteriner);

        veteriner.KullaniciId = kullanici.Id;
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{veteriner.AdSoyad} için hesap oluşturuldu: {model.Email}";
        return RedirectToAction(nameof(Index));
    }
}