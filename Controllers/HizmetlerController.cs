using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using Microsoft.AspNetCore.Authorization;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Admin")]
public class HizmetlerController : Controller
{
    private readonly ApplicationDbContext _context;

    public HizmetlerController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Create ve Edit sayfalarındaki klinik açılır listesini doldurur
    private void KlinikListesiniDoldur(int? seciliKlinikId = null)
    {
        ViewData["KlinikId"] = new SelectList(
            _context.Klinikler.OrderBy(k => k.Ad), "Id", "Ad", seciliKlinikId);
    }

    // GET: Hizmetler
    public async Task<IActionResult> Index()
    {
        var hizmetler = await _context.Hizmetler
            .Include(h => h.Klinik)      // klinik adını da getir (JOIN)
            .OrderBy(h => h.Ad)
            .ToListAsync();
        return View(hizmetler);
    }

    // GET: Hizmetler/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var hizmet = await _context.Hizmetler
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet == null) return NotFound();

        return View(hizmet);
    }

    // GET: Hizmetler/Create
    public IActionResult Create()
    {
        KlinikListesiniDoldur();
        return View();
    }

    // POST: Hizmetler/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,Aciklama,SureDakika,Ucret,KlinikId")] Hizmet hizmet)
    {
        if (ModelState.IsValid)
        {
            _context.Add(hizmet);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        KlinikListesiniDoldur(hizmet.KlinikId);
        return View(hizmet);
    }

    // GET: Hizmetler/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();

        KlinikListesiniDoldur(hizmet.KlinikId);
        return View(hizmet);
    }

    // POST: Hizmetler/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Aciklama,SureDakika,Ucret,KlinikId")] Hizmet hizmet)
    {
        if (id != hizmet.Id) return NotFound();

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(hizmet);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.Hizmetler.Any(h => h.Id == hizmet.Id)) return NotFound();
                throw;
            }
            return RedirectToAction(nameof(Index));
        }
        KlinikListesiniDoldur(hizmet.KlinikId);
        return View(hizmet);
    }

    // GET: Hizmetler/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var hizmet = await _context.Hizmetler
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet == null) return NotFound();

        return View(hizmet);
    }

    // POST: Hizmetler/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet != null)
        {
            _context.Hizmetler.Remove(hizmet);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}