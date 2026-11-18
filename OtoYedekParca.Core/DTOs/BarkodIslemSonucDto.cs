namespace OtoYedekParca.Core.DTOs;

public class BarkodIslemSonucDto
{
    public bool TekilUrunSatildi { get; set; }
    public bool CokluEslesme { get; set; }
    public UrunKartDto? IslemGorenUrun { get; set; }
    public List<UrunKartDto> EslesenUrunler { get; set; } = new();
}
