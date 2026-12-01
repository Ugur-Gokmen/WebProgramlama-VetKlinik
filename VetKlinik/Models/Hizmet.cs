using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VetKlinik.Models;

public class Hizmet
{
    public int Id { get; set; }

    public int KlinikId { get; set; }
    [ValidateNever]
    public Klinik Klinik { get; set; } = null!;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(80, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Hizmet adı")]
    public string Ad { get; set; } = "";

    [Range(15, 240, ErrorMessage = "{0} değeri {1} ile {2} arasında olmalıdır.")]
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [Range(0, 100000, ErrorMessage = "{0} değeri {1} ile {2} arasında olmalıdır.")]
    [Column(TypeName = "decimal(10,2)")]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    public ICollection<VeterinerHizmet> VeterinerHizmetleri { get; set; } = new List<VeterinerHizmet>();
}
