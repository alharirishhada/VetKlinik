using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services
{
    // AŞI TAKVİMİ İŞ KURALLARI — TEK YERDE (API ve MCP ortak kullanır)
    public class AsiServisi
    {
        private readonly ApplicationDbContext _context;

        public AsiServisi(ApplicationDbContext context)
        {
            _context = context;
        }

        // Kullanıcının erişebildiği hayvanların aşı geçmişi ve yaklaşan aşıları.
        // hayvanId veya hayvanAdi ile filtrelenebilir.
        public async Task<List<AsiTakvimiDto>> AsiTakvimiGetirAsync(
            string kullaniciId, bool adminMi, int? hayvanId = null, string? hayvanAdi = null)
        {
            // GÜVENLİK: üye sadece kendi hayvanlarını görür
            var sorgu = _context.EvcilHayvanlar
                .Include(e => e.AsiKayitlari)
                .Where(e => adminMi || e.SahipId == kullaniciId);

            if (hayvanId.HasValue)
                sorgu = sorgu.Where(e => e.Id == hayvanId.Value);

            if (!string.IsNullOrWhiteSpace(hayvanAdi))
            {
                var ad = hayvanAdi.Trim().ToLower();
                sorgu = sorgu.Where(e => e.Ad.ToLower() == ad);
            }

            var hayvanlar = await sorgu.OrderBy(e => e.Ad).ToListAsync();
            var bugun = DateOnly.FromDateTime(DateTime.Today);

            return hayvanlar.Select(h => new AsiTakvimiDto(
                h.Id,
                h.Ad,
                // Aşı geçmişi: yapılmış tüm aşılar (yeniden eskiye)
                h.AsiKayitlari
                    .OrderByDescending(a => a.YapildigiTarih)
                    .Select(a => new AsiDto(a.Id, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi))
                    .ToList(),
                // Yaklaşan aşılar: sonraki doz tarihi bugün veya sonrası olanlar
                h.AsiKayitlari
                    .Where(a => a.SonrakiDozTarihi >= bugun)
                    .OrderBy(a => a.SonrakiDozTarihi)
                    .Select(a => new AsiDto(a.Id, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi))
                    .ToList()
            )).ToList();
        }
    }
}