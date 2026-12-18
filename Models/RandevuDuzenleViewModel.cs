using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetKlinik.Models
{
    // Admin'in randevuyu düzenlediği formun modeli
    public class RandevuDuzenleViewModel
    {
        public int Id { get; set; }

        // Sadece bilgi amaçlı gösterilir (değiştirilemez)
        public string? HayvanAdi { get; set; }
        public string? SahipEmail { get; set; }

        [Display(Name = "Hizmet")]
        [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir hizmet seçiniz.")]
        public int HizmetId { get; set; }

        [Display(Name = "Veteriner")]
        [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir veteriner seçiniz.")]
        public int VeterinerId { get; set; }

        [Display(Name = "Tarih")]
        [Required(ErrorMessage = "Tarih zorunludur.")]
        public DateOnly Tarih { get; set; }

        [Display(Name = "Saat")]
        [Required(ErrorMessage = "Saat zorunludur.")]
        public TimeOnly Saat { get; set; }

        // Açılır listeler
        public SelectList? Hizmetler { get; set; }
        public SelectList? Veterinerler { get; set; }
    }
}