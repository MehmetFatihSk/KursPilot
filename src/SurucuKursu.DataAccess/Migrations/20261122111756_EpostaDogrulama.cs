using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SurucuKursu.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class EpostaDogrulama : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "Kullanicilar",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EmailDogrulandi",
                table: "Kullanicilar",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "DogrulamaKodlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KullaniciId = table.Column<int>(type: "INTEGER", nullable: false),
                    Amac = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    KodHash = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    SonKullanmaZamani = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Kullanildi = table.Column<bool>(type: "INTEGER", nullable: false),
                    HataliDeneme = table.Column<int>(type: "INTEGER", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DogrulamaKodlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DogrulamaKodlari_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Kullanicilar_Email",
                table: "Kullanicilar",
                column: "Email");

            migrationBuilder.CreateIndex(
                name: "IX_DogrulamaKodlari_KullaniciId_Kullanildi",
                table: "DogrulamaKodlari",
                columns: new[] { "KullaniciId", "Kullanildi" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DogrulamaKodlari");

            migrationBuilder.DropIndex(
                name: "IX_Kullanicilar_Email",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "EmailDogrulandi",
                table: "Kullanicilar");
        }
    }
}
