namespace OtoYedekParca.Core.Entities;

public class Marka
{
    public int Id { get; set; }
    public required string Ad { get; set; }
    public required string LogoYolu { get; set; }
    
    public ICollection<Urun> Urunler { get; set; } = new List<Urun>();
}
