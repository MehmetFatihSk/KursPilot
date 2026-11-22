using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SurucuKursu.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class IlkOlusturma : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Egitmenler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    IseBaslamaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false),
                    TcNo = table.Column<string>(type: "TEXT", maxLength: 11, nullable: false),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Soyad = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Telefon = table.Column<string>(type: "TEXT", maxLength: 11, nullable: false),
                    Email = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Egitmenler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EhliyetSiniflari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Kod = table.Column<string>(type: "TEXT", maxLength: 5, nullable: false),
                    Aciklama = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    GerekliDireksiyonSaati = table.Column<int>(type: "INTEGER", nullable: false),
                    Ucret = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EhliyetSiniflari", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Araclar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Plaka = table.Column<string>(type: "TEXT", maxLength: 15, nullable: false),
                    Marka = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    Model = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    Yil = table.Column<int>(type: "INTEGER", nullable: false),
                    VitesTipi = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    SonBakimTarihi = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false),
                    EhliyetSinifiId = table.Column<int>(type: "INTEGER", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Araclar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Araclar_EhliyetSiniflari_EhliyetSinifiId",
                        column: x => x.EhliyetSinifiId,
                        principalTable: "EhliyetSiniflari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Kursiyerler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    DogumTarihi = table.Column<DateTime>(type: "TEXT", nullable: false),
                    KayitTarihi = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Durum = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    EhliyetSinifiId = table.Column<int>(type: "INTEGER", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false),
                    TcNo = table.Column<string>(type: "TEXT", maxLength: 11, nullable: false),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Soyad = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Telefon = table.Column<string>(type: "TEXT", maxLength: 11, nullable: false),
                    Email = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kursiyerler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Kursiyerler_EhliyetSiniflari_EhliyetSinifiId",
                        column: x => x.EhliyetSinifiId,
                        principalTable: "EhliyetSiniflari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DireksiyonDersleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KursiyerId = table.Column<int>(type: "INTEGER", nullable: false),
                    EgitmenId = table.Column<int>(type: "INTEGER", nullable: false),
                    AracId = table.Column<int>(type: "INTEGER", nullable: false),
                    BaslangicZamani = table.Column<DateTime>(type: "TEXT", nullable: false),
                    SureDakika = table.Column<int>(type: "INTEGER", nullable: false),
                    Durum = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Performans = table.Column<int>(type: "INTEGER", nullable: true),
                    EgitmenNotu = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DireksiyonDersleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DireksiyonDersleri_Araclar_AracId",
                        column: x => x.AracId,
                        principalTable: "Araclar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DireksiyonDersleri_Egitmenler_EgitmenId",
                        column: x => x.EgitmenId,
                        principalTable: "Egitmenler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DireksiyonDersleri_Kursiyerler_KursiyerId",
                        column: x => x.KursiyerId,
                        principalTable: "Kursiyerler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Kullanicilar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KullaniciAdi = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    SifreHash = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Rol = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false),
                    EgitmenId = table.Column<int>(type: "INTEGER", nullable: true),
                    KursiyerId = table.Column<int>(type: "INTEGER", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kullanicilar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Kullanicilar_Egitmenler_EgitmenId",
                        column: x => x.EgitmenId,
                        principalTable: "Egitmenler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Kullanicilar_Kursiyerler_KursiyerId",
                        column: x => x.KursiyerId,
                        principalTable: "Kursiyerler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Odemeler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KursiyerId = table.Column<int>(type: "INTEGER", nullable: false),
                    Tutar = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    Tarih = table.Column<DateTime>(type: "TEXT", nullable: false),
                    OdemeTipi = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Aciklama = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Odemeler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Odemeler_Kursiyerler_KursiyerId",
                        column: x => x.KursiyerId,
                        principalTable: "Kursiyerler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Sinavlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KursiyerId = table.Column<int>(type: "INTEGER", nullable: false),
                    Tarih = table.Column<DateTime>(type: "TEXT", nullable: false),
                    DenemeNo = table.Column<int>(type: "INTEGER", nullable: false),
                    Tur = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    AracId = table.Column<int>(type: "INTEGER", nullable: true),
                    Puan = table.Column<int>(type: "INTEGER", nullable: true),
                    KritikHataVar = table.Column<bool>(type: "INTEGER", nullable: true),
                    HataNotlari = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    DogruSayisi = table.Column<int>(type: "INTEGER", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sinavlar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Sinavlar_Araclar_AracId",
                        column: x => x.AracId,
                        principalTable: "Araclar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Sinavlar_Kursiyerler_KursiyerId",
                        column: x => x.KursiyerId,
                        principalTable: "Kursiyerler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Araclar_EhliyetSinifiId",
                table: "Araclar",
                column: "EhliyetSinifiId");

            migrationBuilder.CreateIndex(
                name: "IX_Araclar_Plaka",
                table: "Araclar",
                column: "Plaka",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DireksiyonDersleri_AracId_BaslangicZamani",
                table: "DireksiyonDersleri",
                columns: new[] { "AracId", "BaslangicZamani" });

            migrationBuilder.CreateIndex(
                name: "IX_DireksiyonDersleri_EgitmenId_BaslangicZamani",
                table: "DireksiyonDersleri",
                columns: new[] { "EgitmenId", "BaslangicZamani" });

            migrationBuilder.CreateIndex(
                name: "IX_DireksiyonDersleri_KursiyerId",
                table: "DireksiyonDersleri",
                column: "KursiyerId");

            migrationBuilder.CreateIndex(
                name: "IX_Egitmenler_TcNo",
                table: "Egitmenler",
                column: "TcNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EhliyetSiniflari_Kod",
                table: "EhliyetSiniflari",
                column: "Kod",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Kullanicilar_EgitmenId",
                table: "Kullanicilar",
                column: "EgitmenId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Kullanicilar_KullaniciAdi",
                table: "Kullanicilar",
                column: "KullaniciAdi",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Kullanicilar_KursiyerId",
                table: "Kullanicilar",
                column: "KursiyerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Kursiyerler_EhliyetSinifiId",
                table: "Kursiyerler",
                column: "EhliyetSinifiId");

            migrationBuilder.CreateIndex(
                name: "IX_Kursiyerler_TcNo",
                table: "Kursiyerler",
                column: "TcNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Odemeler_KursiyerId",
                table: "Odemeler",
                column: "KursiyerId");

            migrationBuilder.CreateIndex(
                name: "IX_Sinavlar_AracId",
                table: "Sinavlar",
                column: "AracId");

            migrationBuilder.CreateIndex(
                name: "IX_Sinavlar_KursiyerId",
                table: "Sinavlar",
                column: "KursiyerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DireksiyonDersleri");

            migrationBuilder.DropTable(
                name: "Kullanicilar");

            migrationBuilder.DropTable(
                name: "Odemeler");

            migrationBuilder.DropTable(
                name: "Sinavlar");

            migrationBuilder.DropTable(
                name: "Egitmenler");

            migrationBuilder.DropTable(
                name: "Araclar");

            migrationBuilder.DropTable(
                name: "Kursiyerler");

            migrationBuilder.DropTable(
                name: "EhliyetSiniflari");
        }
    }
}
