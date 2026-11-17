using OtoYedekParca.Core.Enums;

namespace OtoYedekParca.Core.Entities;

public class ParcaBarkodKod
{
    public int Id { get; set; }
    
    public int UrunId { get; set; }
    public Urun? Urun { get; set; }
    
    public required string Kod { get; set; }
    public KodTipi KodTipi { get; set; }
}
