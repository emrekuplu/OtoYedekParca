using System.ComponentModel.DataAnnotations;

namespace OtoYedekParca.Core.Entities;

public class Urun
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
    public DateTime GuncellenmeTarihi { get; set; }

    [Timestamp]
    public uint Xmin { get; set; }

    public ICollection<Marka> UyumluMarkalar { get; set; } = new List<Marka>();
    public ICollection<ParcaBarkodKod> AlternatifKodlar { get; set; } = new List<ParcaBarkodKod>();

    public int? KategoriId { get; set; }
    public Kategori? Kategori { get; set; }
}
