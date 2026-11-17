using OtoYedekParca.Core.Enums;

namespace OtoYedekParca.Core.Entities;

public class StokHareketi
{
    public int Id { get; set; }

    public int UrunId { get; set; }
    public Urun? Urun { get; set; }

    public HareketTipi HareketTipi { get; set; }
    public int Adet { get; set; }
    public decimal BirimSatisFiyati { get; set; }
    public DateTime IslemTarihi { get; set; } = DateTime.UtcNow;
}
