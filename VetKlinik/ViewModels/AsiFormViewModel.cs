using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels;

public class AsiFormViewModel
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(80, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Aşı adı")]
    public string AsiAdi { get; set; } = "";

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı tarih")]
    public DateTime YapildigiTarih { get; set; } = DateTime.Today;

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki doz tarihi")]
    public DateTime? SonrakiDozTarihi { get; set; }
}
