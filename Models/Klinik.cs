using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class Klinik
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Klinik adı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Klinik Adı")]
        public string Ad { get; set; } = string.Empty;

        [StringLength(250)]
        [Display(Name = "Adres")]
        public string? Adres { get; set; }

        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [Display(Name = "Telefon")]
        public string? Telefon { get; set; }

        [DataType(DataType.Time)]
        [Display(Name = "Açılış Saati")]
        public TimeOnly AcilisSaati { get; set; } = new TimeOnly(9, 0);

        [DataType(DataType.Time)]
        [Display(Name = "Kapanış Saati")]
        public TimeOnly KapanisSaati { get; set; } = new TimeOnly(18, 0);

        // İlişki: bir klinikte birden fazla hizmet olur
        public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
        public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
    }
}