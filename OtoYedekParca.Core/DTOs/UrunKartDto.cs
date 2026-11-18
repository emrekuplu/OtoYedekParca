using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace OtoYedekParca.Core.DTOs;

public class UrunKartDto : INotifyPropertyChanged
{
    private int _stokMiktari;
    private decimal _satisFiyati;

    public int Id { get; set; }
    public required string ParcaAdi { get; set; }
    public string Ad => ParcaAdi;
    public required string UreticiFirma { get; set; }
    public string? RafKodu { get; set; }
    public string? Barkod { get; set; }

    public int StokMiktari
    {
        get => _stokMiktari;
        set
        {
            if (_stokMiktari != value)
            {
                _stokMiktari = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsKritikStok));
            }
        }
    }

    public decimal SatisFiyati
    {
        get => _satisFiyati;
        set
        {
            if (_satisFiyati != value)
            {
                _satisFiyati = value;
                OnPropertyChanged();
            }
        }
    }

    public int KritikStok { get; set; } = 2;
    public bool IsKritikStok => StokMiktari <= KritikStok;
    public List<int> UyumluMarkaIdleri { get; set; } = new();
    public List<string> UyumluMarkaAdlari { get; set; } = new();
    public string UyumluMarkalarMetni => UyumluMarkaAdlari.Any() ? string.Join(", ", UyumluMarkaAdlari) : "Belirtilmemiş";
    
    public List<string> AlternatifKodListesi { get; set; } = new();
    public string AlternatifKodlarMetni => AlternatifKodListesi.Any() ? string.Join(", ", AlternatifKodListesi) : "Yok";
    
    public List<string> OEMKodlari { get; set; } = new();
    public string OEMKodlariMetni => OEMKodlari.Any() ? string.Join(", ", OEMKodlari) : string.Empty;
    public string? OemKodu => OEMKodlari.FirstOrDefault();
    public string? RafKonumu => RafKodu;

    public int? KategoriId { get; set; }
    public string? KategoriAd { get; set; }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
