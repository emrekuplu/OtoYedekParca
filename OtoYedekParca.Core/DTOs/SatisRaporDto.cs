namespace OtoYedekParca.Core.DTOs;

public class SatisRaporDto
{
    public int UrunId { get; set; }
    public required string ParcaAdi { get; set; }
    public required string UreticiFirma { get; set; }
    public string? Barkod { get; set; }
    public int ToplamSatilanAdet { get; set; }
}
