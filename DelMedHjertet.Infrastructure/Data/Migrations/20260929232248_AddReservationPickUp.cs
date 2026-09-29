using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DelMedHjertet.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddReservationPickUp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Reservations_ListingId_Active",
                table: "Reservations");

            migrationBuilder.AddColumn<DateTime>(
                name: "PickedUpAtUtc",
                table: "Reservations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_ListingId_ActiveOrPickedUp",
                table: "Reservations",
                column: "ListingId",
                unique: true,
                filter: "[Status] IN (1, 3)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Reservations_ListingId_ActiveOrPickedUp",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "PickedUpAtUtc",
                table: "Reservations");

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_ListingId_Active",
                table: "Reservations",
                column: "ListingId",
                unique: true,
                filter: "[Status] = 1");
        }
    }
}
