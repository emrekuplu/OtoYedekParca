using OtoYedekParca.Core.Enums;

namespace OtoYedekParca.Core.DTOs;

public class ParcaBarkodKodDto
{
    public required string Kod { get; set; }
    public KodTipi KodTipi { get; set; }
}
