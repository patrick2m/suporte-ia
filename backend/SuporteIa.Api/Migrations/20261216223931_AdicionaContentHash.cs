using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SuporteIa.Api.Migrations
{
    /// <inheritdoc />
    public partial class AdicionaContentHash : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContentHash",
                table: "Chunks",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContentHash",
                table: "Chunks");
        }
    }
}
