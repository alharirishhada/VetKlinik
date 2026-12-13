using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VetKlinik.Models
{
    public class EvcilHayvan
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Adı")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Türü")]
        public string Tur { get; set; } = string.Empty;

        [StringLength(50)]
        [Display(Name = "Irkı")]
        public string? Irk { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Doğum Tarihi")]
        public DateOnly DogumTarihi { get; set; } = DateOnly.FromDateTime(DateTime.Today);

        [Range(0.01, 500, ErrorMessage = "Kilo 0.01 ile 500 kg arasında olmalıdır.")]
        [Display(Name = "Kilo (kg)")]
        public double Kilo { get; set; }

        // Sahibi formdan gelmez; giriş yapan kullanıcıdan atanır
        [ValidateNever]
        public string SahipId { get; set; } = string.Empty;

        [ValidateNever]
        [Display(Name = "Sahibi")]
        public IdentityUser? Sahip { get; set; }

        // İlişki: bir hayvanın birden fazla aşı kaydı olur
        public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    }
}