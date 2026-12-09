using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    // Veterinerin haftalık çalışma (müsaitlik) saatleri
    public class MusaitlikSaati : IValidatableObject
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Lütfen bir veteriner seçiniz.")]
        [Display(Name = "Veteriner")]
        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        [Display(Name = "Gün")]
        public DayOfWeek Gun { get; set; } = DayOfWeek.Monday;

        [DataType(DataType.Time)]
        [Display(Name = "Başlangıç Saati")]
        public TimeOnly BaslangicSaati { get; set; } = new TimeOnly(9, 0);

        [DataType(DataType.Time)]
        [Display(Name = "Bitiş Saati")]
        public TimeOnly BitisSaati { get; set; } = new TimeOnly(17, 0);

        // Gün adını Türkçe döndürür
        public static string GunAdi(DayOfWeek gun) => gun switch
        {
            DayOfWeek.Monday => "Pazartesi",
            DayOfWeek.Tuesday => "Salı",
            DayOfWeek.Wednesday => "Çarşamba",
            DayOfWeek.Thursday => "Perşembe",
            DayOfWeek.Friday => "Cuma",
            DayOfWeek.Saturday => "Cumartesi",
            _ => "Pazar"
        };

        // Sunucu tarafı özel doğrulama: bitiş saati başlangıçtan sonra olmalı
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (BitisSaati <= BaslangicSaati)
            {
                yield return new ValidationResult(
                    "Bitiş saati başlangıç saatinden sonra olmalıdır.",
                    new[] { nameof(BitisSaati) });
            }
        }
    }
}