using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetKlinik.Models
{
    public class Randevu
    {
        public int Id { get; set; }

        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        [Display(Name = "Veteriner")]
        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        [Display(Name = "Hizmet")]
        public int HizmetId { get; set; }
        public Hizmet? Hizmet { get; set; }

        [Display(Name = "Tarih / Saat")]
        public DateTime BaslangicZamani { get; set; }

        // Randevu anındaki süre ve ücret saklanır
        // (hizmetin ücreti sonradan değişse bile randevunun bilgisi korunur)
        [Display(Name = "Süre (dk)")]
        public int SureDakika { get; set; }

        [Display(Name = "Ücret (₺)")]
        public decimal Ucret { get; set; }

        [Display(Name = "Durum")]
        public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

        [StringLength(2000)]
        [Display(Name = "Muayene Notu")]
        public string? MuayeneNotu { get; set; }

        [Display(Name = "Oluşturulma Tarihi")]
        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        // Veritabanında tutulmaz; çakışma kontrolünde kullanılır
        [NotMapped]
        public DateTime BitisZamani => BaslangicZamani.AddMinutes(SureDakika);
    }
}