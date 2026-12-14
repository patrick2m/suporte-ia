using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SuporteIa.Api.Migrations
{
    /// <inheritdoc />
    public partial class AdicionaSectionNosChunks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Section",
                table: "Chunks",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Section",
                table: "Chunks");
        }
    }
}
