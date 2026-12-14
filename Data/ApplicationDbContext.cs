using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Klinik> Klinikler => Set<Klinik>();
        public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
        public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
        public DbSet<MusaitlikSaati> MusaitlikSaatleri => Set<MusaitlikSaati>();
        public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
        public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
        public DbSet<Randevu> Randevular => Set<Randevu>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder); // Identity tabloları için gerekli

            // SQLite decimal ile toplama/sıralama yapamaz, double olarak saklıyoruz
            // (ciro raporunda Sum kullanabilmek için)
            builder.Entity<Hizmet>().Property(h => h.Ucret).HasConversion<double>();

            builder.Entity<Randevu>().Property(r => r.Ucret).HasConversion<double>();

            // Randevusu olan veteriner veya hizmet silinemez (geçmiş kayıtlar korunur)
            builder.Entity<Randevu>()
                .HasOne(r => r.Veteriner).WithMany(v => v.Randevular)
                .HasForeignKey(r => r.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Randevu>()
                .HasOne(r => r.Hizmet).WithMany()
                .HasForeignKey(r => r.HizmetId)
                .OnDelete(DeleteBehavior.Restrict);

            // Kullanıcı hesabı silinirse veteriner kaydı kalır, bağlantı boşalır
            builder.Entity<Veteriner>()
                .HasOne(v => v.Kullanici).WithMany()
                .HasForeignKey(v => v.KullaniciId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}