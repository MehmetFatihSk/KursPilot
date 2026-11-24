using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SurucuKursu.DataAccess.Migrations
{
    /// <summary>
    /// Direksiyon sınavında puan ve kritik hata yerine sınav görevlisinin kararı (Gecti) tutulur.
    /// Mevcut kayıtlar eski kurala göre dönüştürülür: kritik hata yoksa ve puan ≥ 70 ise geçti.
    /// (EF bunu "Puan → Gecti yeniden adlandırma" sanmıştı; bu, kalan sınavları geçti gösterirdi.)
    /// </summary>
    public partial class DireksiyonSonucu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Gecti",
                table: "Sinavlar",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE Sinavlar SET Gecti = CASE WHEN IFNULL(KritikHataVar, 0) = 0 AND IFNULL(Puan, 0) >= 70 THEN 1 ELSE 0 END " +
                "WHERE Tur = 'Direksiyon';");

            migrationBuilder.DropColumn(
                name: "KritikHataVar",
                table: "Sinavlar");

            migrationBuilder.DropColumn(
                name: "Puan",
                table: "Sinavlar");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Puan",
                table: "Sinavlar",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "KritikHataVar",
                table: "Sinavlar",
                type: "INTEGER",
                nullable: true);

            // Geri dönüşte puan bilinmez: geçenlere 70, kalanlara 0 yazılır
            migrationBuilder.Sql(
                "UPDATE Sinavlar SET Puan = CASE WHEN Gecti = 1 THEN 70 ELSE 0 END, KritikHataVar = 0 WHERE Tur = 'Direksiyon';");

            migrationBuilder.DropColumn(
                name: "Gecti",
                table: "Sinavlar");
        }
    }
}
