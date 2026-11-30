using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Dtos;

public class RandevuDto
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public string EvcilHayvanAdi { get; set; } = "";
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = "";
    public int VeterinerId { get; set; }
    public string VeterinerAdi { get; set; } = "";
    public DateTime Baslangic { get; set; }
    public DateTime Bitis { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public string Durum { get; set; } = "";
}

public class RandevuOlusturIstekDto
{
    [Required]
    public int EvcilHayvanId { get; set; }

    [Required]
    public int HizmetId { get; set; }

    [Required]
    public int VeterinerId { get; set; }

    [Required]
    public DateTime Baslangic { get; set; }
}
