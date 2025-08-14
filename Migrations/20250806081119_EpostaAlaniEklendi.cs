using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChatBotProject.Migrations
{
    
    public partial class EpostaAlaniEklendi : Migration
    {
        
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Eposta",
                table: "Rezervasyonlar",
                type: "longtext",
                nullable: false)
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Eposta",
                table: "Rezervasyonlar");
        }
    }
}
