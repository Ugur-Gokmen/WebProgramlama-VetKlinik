using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels;

public class HayvanFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(60, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(40, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = "";

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(60, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Irk")]
    public string Irk { get; set; } = "";

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum tarihi")]
    public DateTime DogumTarihi { get; set; } = DateTime.Today.AddYears(-1);

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [Range(0.1, 200, ErrorMessage = "{0} değeri {1} ile {2} arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }

    [Display(Name = "Fotoğraf")]
    public IFormFile? Foto { get; set; }

    public string? MevcutFoto { get; set; }
}
