using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DelMedHjertet.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddListingListIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Listings_Status_CreatedAtUtc",
                table: "Listings",
                columns: new[] { "Status", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Listings_Status_CreatedAtUtc",
                table: "Listings");
        }
    }
}
