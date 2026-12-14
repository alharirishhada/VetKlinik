using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

// REST API: JSON döndürür, entity yerine DTO kullanır.
[ApiController]
[Route("api")]
[Produces("application/json")]
public class VetKlinikApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly RandevuServisi _randevuServisi;
    private readonly AsiServisi _asiServisi;

    public VetKlinikApiController(ApplicationDbContext context,
                                  UserManager<IdentityUser> userManager,
                                  RandevuServisi randevuServisi,
                                  AsiServisi asiServisi)
    {
        _context = context;
        _userManager = userManager;
        _randevuServisi = randevuServisi;
        _asiServisi = asiServisi;
    }

    private string KullaniciId => _userManager.GetUserId(User)!;
    private bool AdminMi => User.IsInRole("Admin");
    private bool VeterinerMi => User.IsInRole("Veteriner");

    // ------------------------------------------------------------------
    // 1) Tüm veteriner hekimleri listeleme (isteğe bağlı uzmanlık filtresi)
    // GET api/veterinerler?uzmanlik=cerrahi
    // ------------------------------------------------------------------
    [HttpGet("veterinerler")]
    [AllowAnonymous]
    public async Task<ActionResult<List<VeterinerDto>>> VeterinerleriGetir([FromQuery] string? uzmanlik)
    {
        var sorgu = _context.Veterinerler.AsQueryable();

        if (!string.IsNullOrWhiteSpace(uzmanlik))
        {
            var aranan = uzmanlik.Trim().ToLower();
            sorgu = sorgu.Where(v => v.Uzmanlik.ToLower().Contains(aranan));
        }

        var liste = await sorgu
            .OrderBy(v => v.AdSoyad)
            .Select(v => new VeterinerDto(
                v.Id,
                v.AdSoyad,
                v.Uzmanlik,
                v.Klinik!.Ad,
                v.Hizmetler.Select(h => h.Ad).ToList()))
            .ToListAsync();

        return Ok(liste);   // 200
    }

    // ------------------------------------------------------------------
    // 2) Tek veteriner
    // GET api/veterinerler/5
    // ------------------------------------------------------------------
    [HttpGet("veterinerler/{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<VeterinerDto>> VeterinerGetir(int id)
    {
        var veteriner = await _context.Veterinerler
            .Where(v => v.Id == id)
            .Select(v => new VeterinerDto(
                v.Id, v.AdSoyad, v.Uzmanlik, v.Klinik!.Ad,
                v.Hizmetler.Select(h => h.Ad).ToList()))
            .FirstOrDefaultAsync();

        if (veteriner == null)
            return NotFound(new { mesaj = "Veteriner bulunamadı." });   // 404

        return Ok(veteriner);   // 200
    }


    // ------------------------------------------------------------------
    // Tüm hizmetler (süre ve ücret bilgisiyle)
    // GET api/hizmetler
    // ------------------------------------------------------------------
    [HttpGet("hizmetler")]
    [AllowAnonymous]
    public async Task<ActionResult<List<HizmetDto>>> HizmetleriGetir()
    {
        var liste = (await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync())
            .Select(h => new HizmetDto(h.Id, h.Ad, h.SureDakika, h.Ucret))
            .ToList();

        return Ok(liste);   // 200
    }
    // ------------------------------------------------------------------
    // 3) Belirli bir tarihte, seçilen hizmet için uygun hekimleri getirme
    // GET api/uygun-hekimler?hizmetId=1&tarih=2026-12-16
    // ------------------------------------------------------------------
    [HttpGet("uygun-hekimler")]
    [AllowAnonymous]
    public async Task<ActionResult<List<UygunHekimDto>>> UygunHekimleriGetir(
        [FromQuery] int hizmetId, [FromQuery] DateOnly tarih)
    {
        if (tarih < DateOnly.FromDateTime(DateTime.Today))
            return BadRequest(new { mesaj = "Geçmiş bir tarih için sorgu yapılamaz." });   // 400

        if (!await _context.Hizmetler.AnyAsync(h => h.Id == hizmetId))
            return NotFound(new { mesaj = "Hizmet bulunamadı." });   // 404

        // İş kuralları serviste (MVC ve MCP ile ortak)
        var saatler = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, tarih);

        var sonuc = saatler
            .GroupBy(s => new { s.VeterinerId, s.VeterinerAdi })
            .Select(g => new UygunHekimDto(
                g.Key.VeterinerId,
                g.Key.VeterinerAdi,
                g.Select(s => s.Baslangic.ToString("HH:mm")).ToList()))
            .ToList();

        return Ok(sonuc);   // 200
    }

    // ------------------------------------------------------------------
    // 4) Bir evcil hayvanın aşı geçmişi ve yaklaşan aşıları
    // GET api/hayvanlar/5/asilar
    // ------------------------------------------------------------------
    [HttpGet("hayvanlar/{id:int}/asilar")]
    [Authorize(Roles = "Admin,Uye")]
    public async Task<ActionResult<AsiTakvimiDto>> AsiTakvimiGetir(int id)
    {
        var sonuc = await _asiServisi.AsiTakvimiGetirAsync(KullaniciId, AdminMi, hayvanId: id);

        // Başkasının hayvanı veya olmayan hayvan → 404
        if (!sonuc.Any())
            return NotFound(new { mesaj = "Evcil hayvan bulunamadı." });   // 404

        return Ok(sonuc.First());   // 200
    }

    // ------------------------------------------------------------------
    // 5) Hizmet türüne göre randevu sayısı ve ciro raporu
    // GET api/raporlar/hizmetler
    // ------------------------------------------------------------------
    [HttpGet("raporlar/hizmetler")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<HizmetRaporDto>>> HizmetRaporu()
    {
        // Veritabanından gerekli alanlar çekilir (LINQ to Entities)
        var randevular = await _context.Randevular
            .Select(r => new { Hizmet = r.Hizmet!.Ad, r.Durum, r.Ucret })
            .ToListAsync();

        // Hizmete göre gruplanır (LINQ GroupBy)
        // Ciro = tamamlanan randevuların ücret toplamı
        var rapor = randevular
            .GroupBy(r => r.Hizmet)
            .Select(g => new HizmetRaporDto(
                g.Key,
                g.Count(),
                g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                g.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret)))
            .OrderByDescending(r => r.Ciro)
            .ThenByDescending(r => r.RandevuSayisi)
            .ToList();

        return Ok(rapor);   // 200
    }

    // GÜVENLİK: Admin hepsini, veteriner kendisininkini, üye kendi hayvanlarınınkini görür
    private IQueryable<Randevu> ErisilebilenRandevular()
    {
        var kullaniciId = KullaniciId;

        var sorgu = _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .AsQueryable();

        if (AdminMi) return sorgu;
        if (VeterinerMi) return sorgu.Where(r => r.Veteriner!.KullaniciId == kullaniciId);
        return sorgu.Where(r => r.EvcilHayvan!.SahipId == kullaniciId);
    }

    private static RandevuDto DtoyaCevir(Randevu r) => new(
        r.Id, r.EvcilHayvan!.Ad, r.Hizmet!.Ad, r.Veteriner!.AdSoyad,
        r.BaslangicZamani, r.BitisZamani, r.SureDakika, r.Ucret, r.Durum.Ad());

    // ------------------------------------------------------------------
    // 6) Tek randevu
    // GET api/randevular/5
    // ------------------------------------------------------------------
    [HttpGet("randevular/{id:int}", Name = "RandevuGetir")]
    [Authorize]
    public async Task<ActionResult<RandevuDto>> RandevuGetir(int id)
    {
        var randevu = await ErisilebilenRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
            return NotFound(new { mesaj = "Randevu bulunamadı." });   // 404

        return Ok(DtoyaCevir(randevu));   // 200
    }

    // ------------------------------------------------------------------
    // 7) Randevu oluşturma ("Bekliyor" durumunda)
    // POST api/randevular
    // ------------------------------------------------------------------
    [HttpPost("randevular")]
    [Authorize(Roles = "Admin,Uye")]
    public async Task<ActionResult<RandevuDto>> RandevuOlustur([FromBody] RandevuOlusturDto istek)
    {
        // [ApiController] geçersiz gövdeyi otomatik olarak 400 ile reddeder

        // Çakışma vb. tüm kurallar serviste (MVC ve MCP ile ortak)
        var sonuc = await _randevuServisi.RandevuOlusturAsync(
            istek.EvcilHayvanId, istek.HizmetId, istek.VeterinerId, istek.Baslangic,
            KullaniciId, AdminMi);

        if (!sonuc.Basarili)
            return BadRequest(new { mesaj = sonuc.Hata });   // 400 + neden

        var randevu = await ErisilebilenRandevular().FirstAsync(r => r.Id == sonuc.Randevu!.Id);
        var dto = DtoyaCevir(randevu);

        return CreatedAtRoute("RandevuGetir", new { id = dto.Id }, dto);   // 201
    }
}