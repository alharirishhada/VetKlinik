using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Admin,Uye")]
public class EvcilHayvanlarController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public EvcilHayvanlarController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    private string KullaniciId => _userManager.GetUserId(User)!;
    private bool AdminMi => User.IsInRole("Admin");

    // GÜVENLİK: Kullanıcının erişebileceği hayvanlar.
    // Admin hepsini görür, üye sadece kendi hayvanlarını görür.
    // Tüm işlemler (Details, Edit, Delete) bu sorgu üzerinden yapılır;
    // böylece adres çubuğunda id değiştirilse bile başkasının hayvanı bulunamaz (404).
    private IQueryable<EvcilHayvan> ErisilebilenHayvanlar()
    {
        var sorgu = _context.EvcilHayvanlar.Include(e => e.Sahip).AsQueryable();
        return AdminMi ? sorgu : sorgu.Where(e => e.SahipId == KullaniciId);
    }

    // GET: EvcilHayvanlar
    public async Task<IActionResult> Index()
    {
        var hayvanlar = await ErisilebilenHayvanlar()
            .OrderBy(e => e.Ad)
            .ToListAsync();
        return View(hayvanlar);
    }

    // GET: EvcilHayvanlar/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var hayvan = await ErisilebilenHayvanlar()
            .Include(e => e.AsiKayitlari)   // aşı kayıtlarını da getir
            .FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan == null) return NotFound();

        return View(hayvan);
    }

    // GET: EvcilHayvanlar/Create
    public IActionResult Create()
    {
        return View(new EvcilHayvan());
    }

    // POST: EvcilHayvanlar/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan hayvan)
    {
        if (hayvan.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
        {
            ModelState.AddModelError(nameof(hayvan.DogumTarihi), "Doğum tarihi gelecekte olamaz.");
        }

        if (ModelState.IsValid)
        {
            hayvan.SahipId = KullaniciId;   // sahibi = giriş yapan kullanıcı
            _context.Add(hayvan);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(hayvan);
    }

    // GET: EvcilHayvanlar/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var hayvan = await ErisilebilenHayvanlar().FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan == null) return NotFound();

        return View(hayvan);
    }

    // POST: EvcilHayvanlar/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan form)
    {
        if (id != form.Id) return NotFound();

        // Önce kullanıcının bu hayvana erişimi var mı kontrol edilir
        var hayvan = await ErisilebilenHayvanlar().FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan == null) return NotFound();

        if (form.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
        {
            ModelState.AddModelError(nameof(form.DogumTarihi), "Doğum tarihi gelecekte olamaz.");
        }

        if (ModelState.IsValid)
        {
            hayvan.Ad = form.Ad;
            hayvan.Tur = form.Tur;
            hayvan.Irk = form.Irk;
            hayvan.DogumTarihi = form.DogumTarihi;
            hayvan.Kilo = form.Kilo;
            // SahipId değiştirilmez

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(form);
    }

    // GET: EvcilHayvanlar/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var hayvan = await ErisilebilenHayvanlar().FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan == null) return NotFound();

        return View(hayvan);
    }

    // POST: EvcilHayvanlar/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hayvan = await ErisilebilenHayvanlar().FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan == null) return NotFound();

        _context.EvcilHayvanlar.Remove(hayvan);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}