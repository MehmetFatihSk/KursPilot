using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SurucuKursu.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class DersHatirlatma : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "HatirlatilanZaman",
                table: "DireksiyonDersleri",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HatirlatilanZaman",
                table: "DireksiyonDersleri");
        }
    }
}
