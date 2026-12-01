using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetKlinik.ViewModels;

public class RandevuOlusturViewModel
{
    [Required(ErrorMessage = "{0} seçimi zorunludur.")]
    [Display(Name = "Evcil hayvan")]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "{0} seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "{0} seçimi zorunludur.")]
    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [Display(Name = "Tarih ve saat")]
    public DateTime Baslangic { get; set; } = new DateTime(
        DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, DateTime.Now.Hour, 0, 0).AddHours(1);

    public SelectList? Hayvanlar { get; set; }
    public SelectList? Hizmetler { get; set; }
    public SelectList? Veterinerler { get; set; }
}
