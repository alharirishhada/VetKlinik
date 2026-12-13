using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Admin,Uye")]
public class AsiKayitlariController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public AsiKayitlariController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GÜVENLİK: Kullanıcı bu hayvana erişebilir mi? (Admin hepsine, üye sadece kendi hayvanına)
    private async Task<EvcilHayvan?> ErisilebilenHayvanGetir(int hayvanId)
    {
        var kullaniciId = _userManager.GetUserId(User);
        var adminMi = User.IsInRole("Admin");

        return await _context.EvcilHayvanlar
            .FirstOrDefaultAsync(e => e.Id == hayvanId && (adminMi || e.SahipId == kullaniciId));
    }

    // GÜVENLİK: Kullanıcı bu aşı kaydına erişebilir mi? (aşının ait olduğu hayvan üzerinden kontrol)
    private async Task<AsiKaydi?> ErisilebilenAsiGetir(int id)
    {
        var kullaniciId = _userManager.GetUserId(User);
        var adminMi = User.IsInRole("Admin");

        return await _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id && (adminMi || a.EvcilHayvan!.SahipId == kullaniciId));
    }

    // İş kuralları: aşı tarihi gelecekte olamaz, sonraki doz aşı tarihinden sonra olmalı
    private void TarihKurallariniKontrolEt(AsiKaydi asi)
    {
        if (asi.YapildigiTarih > DateOnly.FromDateTime(DateTime.Today))
        {
            ModelState.AddModelError(nameof(asi.YapildigiTarih), "Aşı tarihi gelecekte olamaz.");
        }
        if (asi.SonrakiDozTarihi.HasValue && asi.SonrakiDozTarihi <= asi.YapildigiTarih)
        {
            ModelState.AddModelError(nameof(asi.SonrakiDozTarihi), "Sonraki doz tarihi, aşı tarihinden sonra olmalıdır.");
        }
    }

    // GET: AsiKayitlari/Create?evcilHayvanId=5
    public async Task<IActionResult> Create(int evcilHayvanId)
    {
        var hayvan = await ErisilebilenHayvanGetir(evcilHayvanId);
        if (hayvan == null) return NotFound();

        ViewData["HayvanAdi"] = hayvan.Ad;
        return View(new AsiKaydi { EvcilHayvanId = evcilHayvanId });
    }

    // POST: AsiKayitlari/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("EvcilHayvanId,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi asi)
    {
        // Gizli alandaki hayvan id'si değiştirilmiş olabilir; tekrar kontrol edilir
        var hayvan = await ErisilebilenHayvanGetir(asi.EvcilHayvanId);
        if (hayvan == null) return NotFound();

        TarihKurallariniKontrolEt(asi);

        if (ModelState.IsValid)
        {
            _context.Add(asi);
            await _context.SaveChangesAsync();
            return RedirectToAction("Details", "EvcilHayvanlar", new { id = asi.EvcilHayvanId });
        }
        ViewData["HayvanAdi"] = hayvan.Ad;
        return View(asi);
    }

    // GET: AsiKayitlari/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var asi = await ErisilebilenAsiGetir(id);
        if (asi == null) return NotFound();

        ViewData["HayvanAdi"] = asi.EvcilHayvan!.Ad;
        return View(asi);
    }

    // POST: AsiKayitlari/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi form)
    {
        if (id != form.Id) return NotFound();

        var asi = await ErisilebilenAsiGetir(id);
        if (asi == null) return NotFound();

        TarihKurallariniKontrolEt(form);

        if (ModelState.IsValid)
        {
            asi.AsiAdi = form.AsiAdi;
            asi.YapildigiTarih = form.YapildigiTarih;
            asi.SonrakiDozTarihi = form.SonrakiDozTarihi;
            await _context.SaveChangesAsync();
            return RedirectToAction("Details", "EvcilHayvanlar", new { id = asi.EvcilHayvanId });
        }
        form.EvcilHayvanId = asi.EvcilHayvanId;
        ViewData["HayvanAdi"] = asi.EvcilHayvan!.Ad;
        return View(form);
    }

    // GET: AsiKayitlari/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        var asi = await ErisilebilenAsiGetir(id);
        if (asi == null) return NotFound();

        return View(asi);
    }

    // POST: AsiKayitlari/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var asi = await ErisilebilenAsiGetir(id);
        if (asi == null) return NotFound();

        var hayvanId = asi.EvcilHayvanId;
        _context.AsiKayitlari.Remove(asi);
        await _context.SaveChangesAsync();
        return RedirectToAction("Details", "EvcilHayvanlar", new { id = hayvanId });
    }
}