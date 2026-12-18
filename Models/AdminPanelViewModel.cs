namespace VetKlinik.Models
{
    // Admin panelinde gösterilen özet bilgiler
    public class AdminPanelViewModel
    {
        // Özet sayılar
        public int KlinikSayisi { get; set; }
        public int HizmetSayisi { get; set; }
        public int VeterinerSayisi { get; set; }
        public int UyeSayisi { get; set; }
        public int HayvanSayisi { get; set; }
        public int RandevuSayisi { get; set; }
        public int BekleyenRandevuSayisi { get; set; }

        // Onay bekleyen en yakın randevular
        public List<Randevu> BekleyenRandevular { get; set; } = new();

        // Hizmet türüne göre randevu sayısı ve ciro raporu
        public List<HizmetRaporSatiri> HizmetRaporu { get; set; } = new();
    }

    // Raporun bir satırı: hizmet adı, randevu sayısı, ciro
    public record HizmetRaporSatiri(string HizmetAdi, int RandevuSayisi, decimal Ciro);
}