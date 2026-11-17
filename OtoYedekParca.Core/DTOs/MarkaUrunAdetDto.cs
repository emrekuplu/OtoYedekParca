namespace OtoYedekParca.Core.DTOs;

public class MarkaUrunAdetDto
{
    public int MarkaId { get; set; }
    public required string MarkaAdi { get; set; }
    public string? LogoPath { get; set; }
    public int UrunAdedi { get; set; }
}
