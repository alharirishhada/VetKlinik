using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Services;

namespace VetKlinik.Models
{
    // "Randevu Al" sayfasının verileri
    public class RandevuAlViewModel
    {
        public int? EvcilHayvanId { get; set; }
        public int? HizmetId { get; set; }
        public DateOnly? Tarih { get; set; }

        public SelectList? Hayvanlar { get; set; }
        public SelectList? Hizmetler { get; set; }
        public SelectList? Veterinerler { get; set; }

        public bool AramaYapildi { get; set; }
        public List<UygunSaat> UygunSaatler { get; set; } = new();
    }
}