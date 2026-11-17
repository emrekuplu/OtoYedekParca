namespace OtoYedekParca.Core.Entities;

public class Kategori
{
    public int Id { get; set; }
    public required string Ad { get; set; }

    public int? UstKategoriId { get; set; }
    public Kategori? UstKategori { get; set; }
    public ICollection<Kategori> AltKategoriler { get; set; } = new List<Kategori>();
}
