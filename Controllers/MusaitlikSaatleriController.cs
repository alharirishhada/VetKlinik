using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using Microsoft.AspNetCore.Authorization;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Admin")]
public class MusaitlikSaatleriController : Controller
{
    private readonly ApplicationDbContext _context;

    public MusaitlikSaatleriController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Pazartesi'den başlayan hafta sırası
    private static readonly DayOfWeek[] HaftaGunleri =
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    };

    private async Task FormListeleriniDoldur(MusaitlikSaati? model = null)
    {
        ViewData["VeterinerId"] = new SelectList(
            await _context.Veterinerler.OrderBy(v => v.AdSoyad).ToListAsync(),
            "Id", "AdSoyad", model?.VeterinerId);

        ViewData["Gun"] = new SelectList(
            HaftaGunleri.Select(g => new { Deger = g, Ad = MusaitlikSaati.GunAdi(g) }),
            "Deger", "Ad", model?.Gun);
    }

    // İş kuralları: klinik saatleri içinde mi? Aynı gün başka aralıkla çakışıyor mu?
    private async Task KurallariKontrolEt(MusaitlikSaati m)
    {
        var veteriner = await _context.Veterinerler
            .Include(v => v.Klinik)
            .FirstOrDefaultAsync(v => v.Id == m.VeterinerId);

        if (veteriner?.Klinik != null &&
            (m.BaslangicSaati < veteriner.Klinik.AcilisSaati || m.BitisSaati > veteriner.Klinik.KapanisSaati))
        {
            ModelState.AddModelError("",
                $"Saatler klinik çalışma saatleri içinde olmalıdır " +
                $"({veteriner.Klinik.AcilisSaati:HH:mm} - {veteriner.Klinik.KapanisSaati:HH:mm}).");
        }

        var ayniGundekiler = await _context.MusaitlikSaatleri
            .Where(x => x.VeterinerId == m.VeterinerId && x.Gun == m.Gun && x.Id != m.Id)
            .ToListAsync();

        // İki aralık çakışır: A.başlangıç < B.bitiş VE B.başlangıç < A.bitiş
        if (ayniGundekiler.Any(x => m.BaslangicSaati < x.BitisSaati && x.BaslangicSaati < m.BitisSaati))
        {
            ModelState.AddModelError("", "Bu veterinerin aynı gün için çakışan bir müsaitlik aralığı zaten var.");
        }
    }

    // GET: MusaitlikSaatleri
    public async Task<IActionResult> Index()
    {
        var liste = await _context.MusaitlikSaatleri
            .Include(m => m.Veteriner)
            .ToListAsync();

        var sirali = liste
            .OrderBy(m => m.Veteriner!.AdSoyad)
            .ThenBy(m => ((int)m.Gun + 6) % 7)   // Pazartesi ilk sırada
            .ThenBy(m => m.BaslangicSaati)
            .ToList();

        return View(sirali);
    }

    // GET: MusaitlikSaatleri/Create
    public async Task<IActionResult> Create()
    {
        await FormListeleriniDoldur();
        return View(new MusaitlikSaati());
    }

    // POST: MusaitlikSaatleri/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("VeterinerId,Gun,BaslangicSaati,BitisSaati")] MusaitlikSaati musaitlik)
    {
        if (ModelState.IsValid)
        {
            await KurallariKontrolEt(musaitlik);
        }
        if (ModelState.IsValid)
        {
            _context.Add(musaitlik);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        await FormListeleriniDoldur(musaitlik);
        return View(musaitlik);
    }

    // GET: MusaitlikSaatleri/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var musaitlik = await _context.MusaitlikSaatleri.FindAsync(id);
        if (musaitlik == null) return NotFound();

        await FormListeleriniDoldur(musaitlik);
        return View(musaitlik);
    }

    // POST: MusaitlikSaatleri/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,VeterinerId,Gun,BaslangicSaati,BitisSaati")] MusaitlikSaati musaitlik)
    {
        if (id != musaitlik.Id) return NotFound();

        if (ModelState.IsValid)
        {
            await KurallariKontrolEt(musaitlik);
        }
        if (ModelState.IsValid)
        {
            _context.Update(musaitlik);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        await FormListeleriniDoldur(musaitlik);
        return View(musaitlik);
    }

    // GET: MusaitlikSaatleri/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var musaitlik = await _context.MusaitlikSaatleri
            .Include(m => m.Veteriner)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (musaitlik == null) return NotFound();

        return View(musaitlik);
    }

    // POST: MusaitlikSaatleri/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var musaitlik = await _context.MusaitlikSaatleri.FindAsync(id);
        if (musaitlik != null)
        {
            _context.MusaitlikSaatleri.Remove(musaitlik);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}