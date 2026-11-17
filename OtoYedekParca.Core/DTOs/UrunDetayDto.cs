namespace OtoYedekParca.Core.DTOs;

public class UrunDetayDto
{
    public int Id { get; set; }
    public required string ParcaAdi { get; set; }
    public required string UreticiFirma { get; set; }
    public string? RafKodu { get; set; }
    public string? Barkod { get; set; }
    public int StokMiktari { get; set; }
    public decimal AlisFiyati { get; set; }
    public decimal SatisFiyati { get; set; }
    public int KritikStok { get; set; } = 2;
    public List<int> UyumluMarkaIdleri { get; set; } = new();
    public List<ParcaBarkodKodDto> AlternatifKodlar { get; set; } = new();
    public int? KategoriId { get; set; }
}
