using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class Veteriner
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad soyad zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(200)]
        [Display(Name = "Uzmanlık Alanları")]
        public string Uzmanlik { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [Display(Name = "Telefon")]
        public string? Telefon { get; set; }

        // Veterinerin sisteme giriş yaptığı hesap ("Veteriner" rolü)
        [Display(Name = "Kullanıcı Hesabı")]
        public string? KullaniciId { get; set; }
        public Microsoft.AspNetCore.Identity.IdentityUser? Kullanici { get; set; }

        // İlişki: her veteriner bir klinikte çalışır
        [Required(ErrorMessage = "Lütfen bir klinik seçiniz.")]
        [Display(Name = "Klinik")]
        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }

        // Çoka-çok ilişki: veterinerin verebildiği hizmetler
        [Display(Name = "Verebildiği Hizmetler")]
        public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
        // Veterinerin haftalık müsaitlik saatleri
        public ICollection<MusaitlikSaati> MusaitlikSaatleri { get; set; } = new List<MusaitlikSaati>();

        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}