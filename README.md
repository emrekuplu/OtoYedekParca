# OtoYedekParca — Oto Yedek Parça Stok, Barkod ve Satış Yönetim Sistemi

**OtoYedekParca**, ticari bir oto yedek parça işletmesinde **aktif olarak kullanılan**, `.NET 9` ve `WPF` tabanlı masaüstü stok, barkod, stok hareketi ve satış raporlama uygulamasıdır.

Yerel ağ (LAN) üzerinden merkezi bir **PostgreSQL** veritabanına bağlanarak **aynı anda birden fazla bilgisayarda (aktif olarak 3 PC)** eşzamanlı çalışacak şekilde tasarlanmıştır.

---

## Öne Çıkan Özellikler

- **Çoklu PC & Gerçek Zamanlı LAN Senkronizasyonu:**
  PostgreSQL `LISTEN/NOTIFY` mekanizması (`DatabaseNotificationService`) sayesinde bir bilgisayarda yapılan ürün ekleme, stok güncelleme veya satış işlemi yerel ağdaki diğer bilgisayarların ekranlarına anlık olarak yansır.
- **Kapsamlı Parça ve Çoklu Barkod Yönetimi:**
  Her ürün için birden fazla OEM / alternatif barkod kodu (`ParcaBarkodKod`) tanımlanabilir; uyumlu araç markaları ve kategoriler üzerinden hızlı arama yapılabilir.
- **Stok Hareketleri ve Satış Takibi:**
  Tüm stok giriş/çıkışları (`StokHareketi`) kayıt altına alınır; barkod okutma ile hızlı işlem ve satış raporlama (`SatisRaporView`) sunulur.
- **Marka Bazlı Yönetim:**
  Araç markaları ve markalara bağlı ürün adetleri ayrı bir görünümde takip edilir.
- **JSON Tabanlı Yedekleme (`BackupService`):**
  Markalar, ürünler, uyumlu markalar, alternatif barkod kodları ve stok hareketleri tek dosyaya yedeklenebilir.

---

## Teknoloji Yığını ve Mimari

Uygulama, **Repository** ve **Unit of Work** desenlerini kullanan 4 katmanlı bir mimariye sahiptir:

- **Framework:** `.NET 9` (`net9.0` / `net9.0-windows`)
- **Arayüz:** `WPF` + `CommunityToolkit.Mvvm` (MVVM)
- **Veritabanı & ORM:** `PostgreSQL` + `Entity Framework Core 9` (`Npgsql.EntityFrameworkCore.PostgreSQL`)
- **Bağımlılık Yönetimi:** `Microsoft.Extensions.DependencyInjection`

```text
OtoYedekParca.sln
├── OtoYedekParca.Core      # Entity'ler, DTO'lar, Enum'lar, Repository arayüzleri ve sonuç modelleri
├── OtoYedekParca.Data      # AppDbContext, EF Core konfigürasyonları, Migration'lar ve Repository'ler
├── OtoYedekParca.Service   # İş kuralları, LAN bildirim servisi (LISTEN/NOTIFY) ve yedekleme servisi
└── OtoYedekParca.UI        # WPF arayüzü, View/ViewModel'ler ve Navigation altyapısı
```

---

## Kurulum ve Çalıştırma

1. **Gereksinimler:**
   - [.NET 9 SDK](https://dotnet.microsoft.com/download)
   - [PostgreSQL](https://www.postgresql.org/) (yerel veya LAN üzerindeki sunucu)

2. **Veritabanı Bağlantısı:**
   `OtoYedekParca.UI/appsettings.json` dosyasındaki `ConnectionStrings:DefaultConnection` alanını kendi PostgreSQL sunucunuza göre düzenleyin.

3. **Veritabanı Migration ve Çalıştırma:**
   ```bash
   dotnet ef database update --project OtoYedekParca.Data --startup-project OtoYedekParca.UI
   dotnet run --project OtoYedekParca.UI
   ```

---

## Lisans

Bu proje ticari bir işletme için geliştirilmiş olup portfolyo ve teknik inceleme amacıyla paylaşılmaktadır.
