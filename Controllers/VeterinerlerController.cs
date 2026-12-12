using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using Microsoft.AspNetCore.Authorization;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Admin")]
public class VeterinerlerController : Controller
{
    private readonly ApplicationDbContext _context;

    public VeterinerlerController(ApplicationDbContext context)
    {
        _context = context;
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
            // İşaretlenen hizmetleri veterinere bağla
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

            // Hizmet listesini yeniden oluştur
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
            _context.Veterinerler.Remove(veteriner);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}