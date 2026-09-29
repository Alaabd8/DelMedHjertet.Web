using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DelMedHjertet.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddListingType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Listings_Status_CreatedAtUtc",
                table: "Listings");

            // F4: EF foreslog defaultValue 0, som ikke er en gyldig ListingType. Alle eksisterende opslag er annoncer,
            // så de skal have 1 (Offer). Ellers ville de forsvinde fra "Gives væk".
            migrationBuilder.AddColumn<int>(
                name: "Type",
                table: "Listings",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateIndex(
                name: "IX_Listings_Type_Status_CreatedAtUtc",
                table: "Listings",
                columns: new[] { "Type", "Status", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Listings_Type_Status_CreatedAtUtc",
                table: "Listings");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "Listings");

            migrationBuilder.CreateIndex(
                name: "IX_Listings_Status_CreatedAtUtc",
                table: "Listings",
                columns: new[] { "Status", "CreatedAtUtc" });
        }
    }
}
