using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    // =====================================================================
    // DTO (Data Transfer Object): API'nin döndürdüğü sade veri nesneleri.
    // Entity yerine DTO döndürülür; böylece sadece gerekli alanlar paylaşılır,
    // döngüsel ilişkiler (ör. Veteriner → Hizmet → Veteriner) JSON'u bozmaz.
    // =====================================================================

    public record VeterinerDto(int Id, string AdSoyad, string Uzmanlik, string? Klinik, List<string> Hizmetler);

    public record HizmetDto(int Id, string Ad, int SureDakika, decimal Ucret);

    public record UygunHekimDto(int VeterinerId, string VeterinerAdi, List<string> UygunSaatler);

    public record AsiDto(int Id, string AsiAdi, DateOnly YapildigiTarih, DateOnly? SonrakiDozTarihi);

    public record AsiTakvimiDto(int HayvanId, string HayvanAdi, List<AsiDto> GecmisAsilar, List<AsiDto> YaklasanAsilar);

    public record HizmetRaporDto(string Hizmet, int RandevuSayisi, int TamamlananSayisi, decimal Ciro);

    public record RandevuDto(int Id, string Hayvan, string Hizmet, string Veteriner,
                             DateTime Baslangic, DateTime Bitis, int SureDakika, decimal Ucret, string Durum);

    // POST api/randevular isteğinin gövdesi
    public class RandevuOlusturDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçilmelidir.")]
        public int EvcilHayvanId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçilmelidir.")]
        public int HizmetId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Veteriner seçilmelidir.")]
        public int VeterinerId { get; set; }

        [Required(ErrorMessage = "Başlangıç zamanı zorunludur.")]
        public DateTime Baslangic { get; set; }
    }
}