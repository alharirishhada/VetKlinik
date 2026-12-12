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

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder); // Identity tabloları için gerekli

            // SQLite decimal ile toplama/sıralama yapamaz, double olarak saklıyoruz
            // (ciro raporunda Sum kullanabilmek için)
            builder.Entity<Hizmet>().Property(h => h.Ucret).HasConversion<double>();
        }
    }
}