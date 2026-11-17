using System.Reflection;
using Microsoft.EntityFrameworkCore;
using OtoYedekParca.Core.Entities;

namespace OtoYedekParca.Data.Context;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Urun> Urunler { get; set; } = null!;
    public DbSet<Marka> Markalar { get; set; } = null!;
    public DbSet<ParcaBarkodKod> ParcaBarkodKodlari { get; set; } = null!;
    public DbSet<Kategori> Kategoriler { get; set; } = null!;
    public DbSet<StokHareketi> StokHareketleri { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // Configurations klasöründeki konfigürasyonları uygular
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());



        modelBuilder.Entity<Kategori>()
            .HasOne(k => k.UstKategori)
            .WithMany(k => k.AltKategoriler)
            .HasForeignKey(k => k.UstKategoriId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Kategori>().HasData(
            // --- 1. PERİYODİK BAKIM & FİLTRE GRUBU (Id: 1) ---
            new Kategori { Id = 1, Ad = "Periyodik Bakım & Filtre", UstKategoriId = null },
            new Kategori { Id = 101, Ad = "Motor Yağı & Katkılar", UstKategoriId = 1 },
            new Kategori { Id = 102, Ad = "Yağ Filtresi", UstKategoriId = 1 },
            new Kategori { Id = 103, Ad = "Hava Filtresi", UstKategoriId = 1 },
            new Kategori { Id = 104, Ad = "Polen (Kabin) Filtresi", UstKategoriId = 1 },
            new Kategori { Id = 105, Ad = "Mazot / Yakıt Filtresi", UstKategoriId = 1 },
            new Kategori { Id = 106, Ad = "Buji & Kızdırma Bujisi", UstKategoriId = 1 },
            new Kategori { Id = 107, Ad = "Silecek Takımları", UstKategoriId = 1 },

            // --- 2. FREN SİSTEMİ (Id: 2) ---
            new Kategori { Id = 2, Ad = "Fren Sistemi", UstKategoriId = null },
            new Kategori { Id = 201, Ad = "Ön Fren Balatası", UstKategoriId = 2 },
            new Kategori { Id = 202, Ad = "Arka Fren Balatası", UstKategoriId = 2 },
            new Kategori { Id = 203, Ad = "Fren Diski (Ön/Arka)", UstKategoriId = 2 },
            new Kategori { Id = 204, Ad = "Fren Kampanası & Pabucu", UstKategoriId = 2 },
            new Kategori { Id = 205, Ad = "Fren Kaliperi & Tamir Takımı", UstKategoriId = 2 },
            new Kategori { Id = 206, Ad = "Fren Ana Merkezi & Hortumlar", UstKategoriId = 2 },
            new Kategori { Id = 207, Ad = "El Fren Teli & Mekanizması", UstKategoriId = 2 },

            // --- 3. MOTOR & MEKANİK (Id: 3) ---
            new Kategori { Id = 3, Ad = "Motor & Mekanik", UstKategoriId = null },
            new Kategori { Id = 301, Ad = "Triger Seti & Gergiler", UstKategoriId = 3 },
            new Kategori { Id = 302, Ad = "V Kayışı & Rulmanlar", UstKategoriId = 3 },
            new Kategori { Id = 303, Ad = "Devirdaim (Su Pompası)", UstKategoriId = 3 },
            new Kategori { Id = 304, Ad = "Termostat & Yuvası", UstKategoriId = 3 },
            new Kategori { Id = 305, Ad = "Silindir Kapak Contası", UstKategoriId = 3 },
            new Kategori { Id = 306, Ad = "Subap, Gayd & İticiler", UstKategoriId = 3 },
            new Kategori { Id = 307, Ad = "Piston, Segman & Gömlek", UstKategoriId = 3 },
            new Kategori { Id = 308, Ad = "Ana & Kol Yatak Takımı", UstKategoriId = 3 },
            new Kategori { Id = 309, Ad = "Enjektör & Yakıt Pompası", UstKategoriId = 3 },
            new Kategori { Id = 310, Ad = "Turboşarj & Parçaları", UstKategoriId = 3 },
            new Kategori { Id = 311, Ad = "Karter & Yağ Pompası", UstKategoriId = 3 },
            new Kategori { Id = 312, Ad = "Motor & Şanzıman Kulakları", UstKategoriId = 3 },

            // --- 4. ÖN TAKIM, SÜSPANSİYON & YÜRÜYEN (Id: 4) ---
            new Kategori { Id = 4, Ad = "Ön Takım & Süspansiyon", UstKategoriId = null },
            new Kategori { Id = 401, Ad = "Ön / Arka Amortisör", UstKategoriId = 4 },
            new Kategori { Id = 402, Ad = "Helezon Yayları", UstKategoriId = 4 },
            new Kategori { Id = 403, Ad = "Salıncak & Burçlar", UstKategoriId = 4 },
            new Kategori { Id = 404, Ad = "Rotil", UstKategoriId = 4 },
            new Kategori { Id = 405, Ad = "Rot Başı & Rot Mili", UstKategoriId = 4 },
            new Kategori { Id = 406, Ad = "Z-Rot (Askı Rotu)", UstKategoriId = 4 },
            new Kategori { Id = 407, Ad = "Porya & Tekerlek Bilyası", UstKategoriId = 4 },
            new Kategori { Id = 408, Ad = "Aks Komple / Aks Kafası", UstKategoriId = 4 },
            new Kategori { Id = 409, Ad = "Direksiyon Kutusu & Pompası", UstKategoriId = 4 },
            new Kategori { Id = 410, Ad = "Aks ve Direksiyon Körükleri", UstKategoriId = 4 },

            // --- 5. DEBRİYAJ, ŞANZIMAN & AKTARMA (Id: 5) ---
            new Kategori { Id = 5, Ad = "Debriyaj & Şanzıman", UstKategoriId = null },
            new Kategori { Id = 501, Ad = "Baskı Balata Debriyaj Seti", UstKategoriId = 5 },
            new Kategori { Id = 502, Ad = "Oynar / Sabit Volant", UstKategoriId = 5 },
            new Kategori { Id = 503, Ad = "Debriyaj Bilyası (Rulmanı)", UstKategoriId = 5 },
            new Kategori { Id = 504, Ad = "Debriyaj Üst & Alt Merkezi", UstKategoriId = 5 },
            new Kategori { Id = 505, Ad = "Debriyaj Çatalı & Teli", UstKategoriId = 5 },
            new Kategori { Id = 506, Ad = "Şaft Askısı & İstavroz", UstKategoriId = 5 },

            // --- 6. SOĞUTMA, ISITMA & KLİMA (Id: 6) ---
            new Kategori { Id = 6, Ad = "Soğutma & Klima", UstKategoriId = null },
            new Kategori { Id = 601, Ad = "Su Radyatörü", UstKategoriId = 6 },
            new Kategori { Id = 602, Ad = "Kalorifer Radyatörü (Petek)", UstKategoriId = 6 },
            new Kategori { Id = 603, Ad = "Intercooler", UstKategoriId = 6 },
            new Kategori { Id = 604, Ad = "Klima Kompresörü", UstKategoriId = 6 },
            new Kategori { Id = 605, Ad = "Klima Radyatörü (Kondenser)", UstKategoriId = 6 },
            new Kategori { Id = 606, Ad = "Genleşme (Yedek Su) Kabı", UstKategoriId = 6 },
            new Kategori { Id = 607, Ad = "Radyatör & Kalorifer Hortumları", UstKategoriId = 6 },
            new Kategori { Id = 608, Ad = "Fan Motoru & Davlumbazı", UstKategoriId = 6 },

            // --- 7. ELEKTRİK, ELEKTRONİK & AYDINLATMA (Id: 7) ---
            new Kategori { Id = 7, Ad = "Elektrik & Aydınlatma", UstKategoriId = null },
            new Kategori { Id = 701, Ad = "Far & Stop Lambaları", UstKategoriId = 7 },
            new Kategori { Id = 702, Ad = "Sinyal & Sis Farı", UstKategoriId = 7 },
            new Kategori { Id = 703, Ad = "Marş Dinamosu & Parçaları", UstKategoriId = 7 },
            new Kategori { Id = 704, Ad = "Şarj Dinamosu (Alternatör)", UstKategoriId = 7 },
            new Kategori { Id = 705, Ad = "Ateşleme Bobini", UstKategoriId = 7 },
            new Kategori { Id = 706, Ad = "Krank & Eksantrik Sensörleri", UstKategoriId = 7 },
            new Kategori { Id = 707, Ad = "Oksijen (Lambda) Sensörü", UstKategoriId = 7 },
            new Kategori { Id = 708, Ad = "Hava Akışmetresi (MAF/MAP)", UstKategoriId = 7 },
            new Kategori { Id = 709, Ad = "Cam Krikosu & Motoru", UstKategoriId = 7 },
            new Kategori { Id = 710, Ad = "Sinyal/Silecek Kolu & Düğmeler", UstKategoriId = 7 },

            // --- 8. EGZOZ & EMİSYON SİSTEMİ (Id: 8) ---
            new Kategori { Id = 8, Ad = "Egzoz & Emisyon", UstKategoriId = null },
            new Kategori { Id = 801, Ad = "EGR Valfi & Soğutucusu", UstKategoriId = 8 },
            new Kategori { Id = 802, Ad = "Dizel Partikül Filtresi (DPF)", UstKategoriId = 8 },
            new Kategori { Id = 803, Ad = "Katalitik Konvertör", UstKategoriId = 8 },
            new Kategori { Id = 804, Ad = "Egzoz Manifoldu & Boğaz Spirali", UstKategoriId = 8 },
            new Kategori { Id = 805, Ad = "Orta & Son Susturucu", UstKategoriId = 8 },
            new Kategori { Id = 806, Ad = "Egzoz Askı Lastikleri & Kelepçeler", UstKategoriId = 8 },

            // --- 9. KAPORTA, GÖVDE & KİLİT (Id: 9) ---
            new Kategori { Id = 9, Ad = "Kaporta & Karoser", UstKategoriId = null },
            new Kategori { Id = 901, Ad = "Ön / Arka Tampon", UstKategoriId = 9 },
            new Kategori { Id = 902, Ad = "Çamurluk & Davlumbaz", UstKategoriId = 9 },
            new Kategori { Id = 903, Ad = "Kaput & Bagaj Kapağı", UstKategoriId = 9 },
            new Kategori { Id = 904, Ad = "Ön Panjur & Izgaralar", UstKategoriId = 9 },
            new Kategori { Id = 905, Ad = "Dış Dikiz Aynası & Camı", UstKategoriId = 9 },
            new Kategori { Id = 906, Ad = "Kapı Kolu & Dış Açma Kolları", UstKategoriId = 9 },
            new Kategori { Id = 907, Ad = "Kapı & Bagaj Kilitleri", UstKategoriId = 9 },
            new Kategori { Id = 908, Ad = "Kaput & Bagaj Amortisörleri", UstKategoriId = 9 },

            // --- 10. SARF MALZEME, KİMYASAL & HIRDAVAT (Id: 10) ---
            new Kategori { Id = 10, Ad = "Sarf Malzeme & Kimyasal", UstKategoriId = null },
            new Kategori { Id = 1001, Ad = "Balata Spreyi & Temizleyiciler", UstKategoriId = 10 },
            new Kategori { Id = 1002, Ad = "Sıvı Conta & Yapıştırıcılar", UstKategoriId = 10 },
            new Kategori { Id = 1003, Ad = "Pas Sökücü & Yağlayıcılar", UstKategoriId = 10 },
            new Kategori { Id = 1004, Ad = "Antifriz & Cam Suları", UstKategoriId = 10 },
            new Kategori { Id = 1005, Ad = "Kelepçe, Segman & Civata Setleri", UstKategoriId = 10 }
        );
    }
}
