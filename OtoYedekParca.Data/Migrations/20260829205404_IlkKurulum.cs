using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace OtoYedekParca.Data.Migrations
{
    /// <inheritdoc />
    public partial class IlkKurulum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Kategoriler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Ad = table.Column<string>(type: "text", nullable: false),
                    UstKategoriId = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kategoriler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Kategoriler_Kategoriler_UstKategoriId",
                        column: x => x.UstKategoriId,
                        principalTable: "Kategoriler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Markalar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Ad = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    LogoYolu = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Markalar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Urunler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ParcaAdi = table.Column<string>(type: "text", nullable: false),
                    UreticiFirma = table.Column<string>(type: "text", nullable: false),
                    RafKodu = table.Column<string>(type: "text", nullable: true),
                    Barkod = table.Column<string>(type: "text", nullable: true),
                    StokMiktari = table.Column<int>(type: "integer", nullable: false),
                    AlisFiyati = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    SatisFiyati = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    KritikStok = table.Column<int>(type: "integer", nullable: false),
                    GuncellenmeTarihi = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    KategoriId = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Urunler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Urunler_Kategoriler_KategoriId",
                        column: x => x.KategoriId,
                        principalTable: "Kategoriler",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ParcaBarkodKodlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UrunId = table.Column<int>(type: "integer", nullable: false),
                    Kod = table.Column<string>(type: "text", nullable: false),
                    KodTipi = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParcaBarkodKodlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ParcaBarkodKodlari_Urunler_UrunId",
                        column: x => x.UrunId,
                        principalTable: "Urunler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UrunMarkalar",
                columns: table => new
                {
                    UrunlerId = table.Column<int>(type: "integer", nullable: false),
                    UyumluMarkalarId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UrunMarkalar", x => new { x.UrunlerId, x.UyumluMarkalarId });
                    table.ForeignKey(
                        name: "FK_UrunMarkalar_Markalar_UyumluMarkalarId",
                        column: x => x.UyumluMarkalarId,
                        principalTable: "Markalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UrunMarkalar_Urunler_UrunlerId",
                        column: x => x.UrunlerId,
                        principalTable: "Urunler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Kategoriler",
                columns: new[] { "Id", "Ad", "UstKategoriId" },
                values: new object[,]
                {
                    { 1, "Periyodik Bakım & Filtre", null },
                    { 2, "Fren Sistemi", null },
                    { 3, "Motor & Mekanik", null },
                    { 4, "Ön Takım & Süspansiyon", null },
                    { 5, "Debriyaj & Şanzıman", null },
                    { 6, "Soğutma & Klima", null },
                    { 7, "Elektrik & Aydınlatma", null },
                    { 8, "Egzoz & Emisyon", null },
                    { 9, "Kaporta & Karoser", null },
                    { 10, "Sarf Malzeme & Kimyasal", null }
                });

            migrationBuilder.InsertData(
                table: "Markalar",
                columns: new[] { "Id", "Ad", "LogoYolu" },
                values: new object[,]
                {
                    { 1, "Fiat", "Assets/Logos/fiat.png" },
                    { 2, "Renault", "Assets/Logos/renault.png" },
                    { 3, "Volkswagen", "Assets/Logos/volkswagen.png" },
                    { 4, "Ford", "Assets/Logos/ford.png" },
                    { 5, "Opel", "Assets/Logos/opel.png" },
                    { 6, "Peugeot", "Assets/Logos/peugeot.png" },
                    { 7, "Citroën", "Assets/Logos/citroen.png" },
                    { 8, "Toyota", "Assets/Logos/toyota.png" },
                    { 9, "Hyundai", "Assets/Logos/hyundai.png" },
                    { 10, "Honda", "Assets/Logos/honda.png" },
                    { 11, "Dacia", "Assets/Logos/dacia.png" },
                    { 12, "Kia", "Assets/Logos/kia.png" },
                    { 13, "Skoda", "Assets/Logos/skoda.png" },
                    { 14, "Seat", "Assets/Logos/seat.png" },
                    { 15, "Audi", "Assets/Logos/audi.png" },
                    { 16, "BMW", "Assets/Logos/bmw.png" },
                    { 17, "Mercedes-Benz", "Assets/Logos/mercedes-benz.png" },
                    { 18, "Nissan", "Assets/Logos/nissan.png" },
                    { 19, "Mazda", "Assets/Logos/mazda.png" },
                    { 20, "Suzuki", "Assets/Logos/suzuki.png" },
                    { 21, "Mitsubishi", "Assets/Logos/mitsubishi.png" },
                    { 22, "Subaru", "Assets/Logos/subaru.png" },
                    { 23, "Daihatsu", "Assets/Logos/daihatsu.png" },
                    { 24, "Isuzu", "Assets/Logos/isuzu.png" },
                    { 25, "Volvo", "Assets/Logos/volvo.png" },
                    { 26, "Land Rover", "Assets/Logos/land-rover.png" },
                    { 27, "Jeep", "Assets/Logos/jeep.png" },
                    { 28, "Cupra", "Assets/Logos/cupra.png" },
                    { 29, "Mini", "Assets/Logos/mini.png" },
                    { 30, "Alfa Romeo", "Assets/Logos/alfa-romeo.png" },
                    { 31, "Porsche", "Assets/Logos/porsche.png" },
                    { 32, "DS Automobiles", "Assets/Logos/ds.png" },
                    { 33, "Jaguar", "Assets/Logos/jaguar.png" },
                    { 34, "Chery", "Assets/Logos/chery.png" },
                    { 35, "MG", "Assets/Logos/mg.png" },
                    { 36, "BYD", "Assets/Logos/byd.png" },
                    { 37, "Jaecoo", "Assets/Logos/jaecoo.png" },
                    { 38, "Geely", "Assets/Logos/geely.png" },
                    { 39, "Togg", "Assets/Logos/togg.png" },
                    { 40, "SsangYong", "Assets/Logos/ssangyong.png" },
                    { 41, "Chevrolet", "Assets/Logos/chevrolet.png" },
                    { 42, "Tofaş", "Assets/Logos/tofas.png" },
                    { 43, "Lada", "Assets/Logos/lada.png" },
                    { 44, "Iveco", "Assets/Logos/iveco.png" },
                    { 45, "MAN", "Assets/Logos/man.png" },
                    { 46, "Scania", "Assets/Logos/scania.png" },
                    { 47, "DAF", "Assets/Logos/daf.png" },
                    { 48, "BMC", "Assets/Logos/bmc.png" },
                    { 49, "Otokar", "Assets/Logos/otokar.png" },
                    { 50, "Karsan", "Assets/Logos/karsan.png" },
                    { 999, "Diğer", "Assets/Logos/default.png" }
                });

            migrationBuilder.InsertData(
                table: "Kategoriler",
                columns: new[] { "Id", "Ad", "UstKategoriId" },
                values: new object[,]
                {
                    { 101, "Motor Yağı & Katkılar", 1 },
                    { 102, "Yağ Filtresi", 1 },
                    { 103, "Hava Filtresi", 1 },
                    { 104, "Polen (Kabin) Filtresi", 1 },
                    { 105, "Mazot / Yakıt Filtresi", 1 },
                    { 106, "Buji & Kızdırma Bujisi", 1 },
                    { 107, "Silecek Takımları", 1 },
                    { 201, "Ön Fren Balatası", 2 },
                    { 202, "Arka Fren Balatası", 2 },
                    { 203, "Fren Diski (Ön/Arka)", 2 },
                    { 204, "Fren Kampanası & Pabucu", 2 },
                    { 205, "Fren Kaliperi & Tamir Takımı", 2 },
                    { 206, "Fren Ana Merkezi & Hortumlar", 2 },
                    { 207, "El Fren Teli & Mekanizması", 2 },
                    { 301, "Triger Seti & Gergiler", 3 },
                    { 302, "V Kayışı & Rulmanlar", 3 },
                    { 303, "Devirdaim (Su Pompası)", 3 },
                    { 304, "Termostat & Yuvası", 3 },
                    { 305, "Silindir Kapak Contası", 3 },
                    { 306, "Subap, Gayd & İticiler", 3 },
                    { 307, "Piston, Segman & Gömlek", 3 },
                    { 308, "Ana & Kol Yatak Takımı", 3 },
                    { 309, "Enjektör & Yakıt Pompası", 3 },
                    { 310, "Turboşarj & Parçaları", 3 },
                    { 311, "Karter & Yağ Pompası", 3 },
                    { 312, "Motor & Şanzıman Kulakları", 3 },
                    { 401, "Ön / Arka Amortisör", 4 },
                    { 402, "Helezon Yayları", 4 },
                    { 403, "Salıncak & Burçlar", 4 },
                    { 404, "Rotil", 4 },
                    { 405, "Rot Başı & Rot Mili", 4 },
                    { 406, "Z-Rot (Askı Rotu)", 4 },
                    { 407, "Porya & Tekerlek Bilyası", 4 },
                    { 408, "Aks Komple / Aks Kafası", 4 },
                    { 409, "Direksiyon Kutusu & Pompası", 4 },
                    { 410, "Aks ve Direksiyon Körükleri", 4 },
                    { 501, "Baskı Balata Debriyaj Seti", 5 },
                    { 502, "Oynar / Sabit Volant", 5 },
                    { 503, "Debriyaj Bilyası (Rulmanı)", 5 },
                    { 504, "Debriyaj Üst & Alt Merkezi", 5 },
                    { 505, "Debriyaj Çatalı & Teli", 5 },
                    { 506, "Şaft Askısı & İstavroz", 5 },
                    { 601, "Su Radyatörü", 6 },
                    { 602, "Kalorifer Radyatörü (Petek)", 6 },
                    { 603, "Intercooler", 6 },
                    { 604, "Klima Kompresörü", 6 },
                    { 605, "Klima Radyatörü (Kondenser)", 6 },
                    { 606, "Genleşme (Yedek Su) Kabı", 6 },
                    { 607, "Radyatör & Kalorifer Hortumları", 6 },
                    { 608, "Fan Motoru & Davlumbazı", 6 },
                    { 701, "Far & Stop Lambaları", 7 },
                    { 702, "Sinyal & Sis Farı", 7 },
                    { 703, "Marş Dinamosu & Parçaları", 7 },
                    { 704, "Şarj Dinamosu (Alternatör)", 7 },
                    { 705, "Ateşleme Bobini", 7 },
                    { 706, "Krank & Eksantrik Sensörleri", 7 },
                    { 707, "Oksijen (Lambda) Sensörü", 7 },
                    { 708, "Hava Akışmetresi (MAF/MAP)", 7 },
                    { 709, "Cam Krikosu & Motoru", 7 },
                    { 710, "Sinyal/Silecek Kolu & Düğmeler", 7 },
                    { 801, "EGR Valfi & Soğutucusu", 8 },
                    { 802, "Dizel Partikül Filtresi (DPF)", 8 },
                    { 803, "Katalitik Konvertör", 8 },
                    { 804, "Egzoz Manifoldu & Boğaz Spirali", 8 },
                    { 805, "Orta & Son Susturucu", 8 },
                    { 806, "Egzoz Askı Lastikleri & Kelepçeler", 8 },
                    { 901, "Ön / Arka Tampon", 9 },
                    { 902, "Çamurluk & Davlumbaz", 9 },
                    { 903, "Kaput & Bagaj Kapağı", 9 },
                    { 904, "Ön Panjur & Izgaralar", 9 },
                    { 905, "Dış Dikiz Aynası & Camı", 9 },
                    { 906, "Kapı Kolu & Dış Açma Kolları", 9 },
                    { 907, "Kapı & Bagaj Kilitleri", 9 },
                    { 908, "Kaput & Bagaj Amortisörleri", 9 },
                    { 1001, "Balata Spreyi & Temizleyiciler", 10 },
                    { 1002, "Sıvı Conta & Yapıştırıcılar", 10 },
                    { 1003, "Pas Sökücü & Yağlayıcılar", 10 },
                    { 1004, "Antifriz & Cam Suları", 10 },
                    { 1005, "Kelepçe, Segman & Civata Setleri", 10 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Kategoriler_UstKategoriId",
                table: "Kategoriler",
                column: "UstKategoriId");

            migrationBuilder.CreateIndex(
                name: "IX_ParcaBarkodKodlari_Kod",
                table: "ParcaBarkodKodlari",
                column: "Kod");

            migrationBuilder.CreateIndex(
                name: "IX_ParcaBarkodKodlari_UrunId",
                table: "ParcaBarkodKodlari",
                column: "UrunId");

            migrationBuilder.CreateIndex(
                name: "IX_Urunler_Barkod",
                table: "Urunler",
                column: "Barkod");

            migrationBuilder.CreateIndex(
                name: "IX_Urunler_GuncellenmeTarihi",
                table: "Urunler",
                column: "GuncellenmeTarihi");

            migrationBuilder.CreateIndex(
                name: "IX_Urunler_KategoriId",
                table: "Urunler",
                column: "KategoriId");

            migrationBuilder.CreateIndex(
                name: "IX_Urunler_ParcaAdi",
                table: "Urunler",
                column: "ParcaAdi");

            migrationBuilder.CreateIndex(
                name: "IX_Urunler_RafKodu",
                table: "Urunler",
                column: "RafKodu");

            migrationBuilder.CreateIndex(
                name: "IX_UrunMarkalar_UyumluMarkalarId",
                table: "UrunMarkalar",
                column: "UyumluMarkalarId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ParcaBarkodKodlari");

            migrationBuilder.DropTable(
                name: "UrunMarkalar");

            migrationBuilder.DropTable(
                name: "Markalar");

            migrationBuilder.DropTable(
                name: "Urunler");

            migrationBuilder.DropTable(
                name: "Kategoriler");
        }
    }
}
