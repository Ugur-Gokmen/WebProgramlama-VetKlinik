using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels;

public class KayitViewModel
{
    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(80, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Ad soyad")]
    public string AdSoyad { get; set; } = "";

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta")]
    public string Eposta { get; set; } = "";

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [DataType(DataType.Password)]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "{0} en az {2}, en fazla {1} karakter olmalıdır.")]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = "";

    [DataType(DataType.Password)]
    [Compare(nameof(Sifre), ErrorMessage = "Şifreler eşleşmiyor.")]
    [Display(Name = "Şifre tekrar")]
    public string SifreTekrar { get; set; } = "";
}
