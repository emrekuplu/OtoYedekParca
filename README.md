<div align="center">

# 🚗 OtoYedekParca
### Ticari Oto Yedek Parça Stok, Barkod ve Satış Yönetim Sistemi

![Status](https://img.shields.io/badge/Durum-Canlı_Ortamda_Aktif_(Production)-16a34a?style=for-the-badge)
![Deployment](https://img.shields.io/badge/Dağıtım-3_PC_LAN_Senkronizasyonu-2563eb?style=for-the-badge)
![.NET](https://img.shields.io/badge/.NET-9.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![WPF](https://img.shields.io/badge/UI-WPF_%2F_MVVM-0078D7?style=for-the-badge&logo=windows&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-EF_Core_9-316192?style=for-the-badge&logo=postgresql&logoColor=white)

> **🏭 Gerçek Saha Kullanımı:** Bu yazılım ticari bir işletme için özel olarak geliştirilmiş olup, aktif bir oto yedek parça mağazasında **3 bilgisayarlı yerel ağ (LAN) altyapısı üzerinde eşzamanlı olarak canlı ortamda** kullanılmaktadır.

</div>

---

## 🎯 Proje Hakkında

**OtoYedekParca**, yüksek işlem hacmine sahip oto yedek parça ve servis işletmelerinin stok, çoklu barkod, anlık stok hareketleri ve tarih aralıklı satış raporlama süreçlerini kesintisiz yönetmek amacıyla **.NET 9** ve **WPF** ile geliştirilmiş ticari masaüstü otomasyon sistemidir.

---

## ⚡ Öne Çıkan Özellikler ve Mühendislik Çözümleri

- 🔄 **Gerçek Zamanlı Çoklu PC Senkronizasyonu (3-PC LAN):**
  PostgreSQL `LISTEN/NOTIFY` ve veritabanı tetikleyicileri (`DatabaseNotificationService`) sayesinde bir kasada yapılan satış, ürün ekleme veya stok güncellemesi yerel ağdaki diğer bilgisayarların ekranlarına anlık olarak yansır.
- 🔒 **Eşzamanlılık (Concurrency) ve Veri Bütünlüğü Koruması:**
  - **Startup Kilidi:** Çoklu istemcinin aynı anda başlatılması durumunda şema/migration çakışmalarını önlemek için PostgreSQL `pg_advisory_lock` mekanizması uygulanmıştır.
  - **Lost Update Koruması:** Eşzamanlı ürün düzenlemelerinde stok miktarlarının birbirini ezmesini önleyen salt okunur stok alanı ve satır bazlı stok hareketi geri alma (`-1` / çift tıklama korumalı iptal) yapısı bulunur.
- 🔍 **Yüksek Hızlı Asenkron Barkod Kuyruğu & Çoklu Barkod:**
  Her ürün için birden fazla OEM ve alternatif barkod (`ParcaBarkodKod`) tanımlanabilir. Seri barkod okutmalarda arayüzü kilitlemeyen asenkron işlem kuyruğu ve Türkçe karakter/aksan toleranslı çok kelimeli anlık arama (`SearchHelper`) sunar.
- 📊 **Satış Raporlama ve Doğrudan Düzenleme:**
  Tüm stok giriş/çıkış hareketleri (`StokHareketi`) kayıt altına alınır; tarih aralıklı satış raporları üzerinden doğrudan ürün kartlarına erişim ve hızlı düzenleme yapılabilir.
- 🛡️ **Kesintisiz Uzun Süreli Çalışma (Stability & Memory Management):**
  6–12 aylık kesintisiz işletme kullanımına uygun olarak transient ViewModel'ler için `INavigationCleanup` yaşam döngüsü yönetimi, disk tabanlı logo önbellekleme ve `CancellationTokenSource` bellek temizliği uygulanmıştır.
- 💾 **JSON Tabanlı Tam Yedekleme (`BackupService`):**
  Markalar, ürünler, uyumlu araçlar, alternatif barkodlar ve tüm stok hareketleri tek dosya halinde yedeklenip geri yüklenebilir.

---

## 🛠️ Teknoloji Yığını

| Katman | Teknoloji / Kütüphane | Açıklama |
| :--- | :--- | :--- |
| **Platform & Dil** | `C#` / `.NET 9` | `net9.0` ve `net9.0-windows` hedef altyapısı |
| **Kullanıcı Arayüzü** | `WPF` + `CommunityToolkit.Mvvm` | Modern MVVM deseni ve responsive masaüstü ekranları |
| **Veritabanı & ORM** | `PostgreSQL` + `EF Core 9` | `Npgsql` sağlayıcısı, Migration yönetimi ve `LISTEN/NOTIFY` |
| **Mimari & DI** | `Microsoft.Extensions.DependencyInjection` | Repository & Unit of Work desenleri |

---

## 🏗️ Katmanlı Mimari Yapısı

Uygulama, sorumlulukların ayrılması (Separation of Concerns) prensibine göre **4 katmanlı** olarak tasarlanmıştır:

```text
OtoYedekParca.sln
├── 📦 OtoYedekParca.Core      # Entity'ler, DTO'lar, Enum'lar, Repository arayüzleri ve sonuç modelleri
├── 🗄️ OtoYedekParca.Data      # AppDbContext, EF Core konfigürasyonları, Migration'lar ve Repository'ler
├── ⚙️ OtoYedekParca.Service   # İş kuralları, LAN bildirim servisi (LISTEN/NOTIFY) ve JSON yedekleme servisi
└── 🖥️ OtoYedekParca.UI        # WPF arayüzü, View/ViewModel'ler, Navigation ve yaşam döngüsü yönetimi