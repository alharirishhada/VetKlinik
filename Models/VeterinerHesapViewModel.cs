using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    // Admin'in bir veteriner için giriş hesabı oluşturduğu form
    public class VeterinerHesapViewModel
    {
        public int VeterinerId { get; set; }
        public string VeterinerAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre zorunludur.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string Sifre { get; set; } = string.Empty;
    }
}