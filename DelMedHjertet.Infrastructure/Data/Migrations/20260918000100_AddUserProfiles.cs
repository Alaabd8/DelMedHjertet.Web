using Microsoft.EntityFrameworkCore.Migrations;

namespace DelMedHjertet.Infrastructure.Migrations;

public partial class AddUserProfiles : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "EmailIndex", table: "AspNetUsers");
        migrationBuilder.CreateIndex(name: "EmailIndex", table: "AspNetUsers",
            column: "NormalizedEmail", unique: true, filter: "[NormalizedEmail] IS NOT NULL");
        migrationBuilder.CreateTable(
            name: "UserProfiles",
            columns: table => new
            {
                Id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserProfiles", x => x.Id);
                table.ForeignKey("FK_UserProfiles_AspNetUsers_Id", x => x.Id,
                    "AspNetUsers", "Id", onDelete: ReferentialAction.Cascade);
            });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "UserProfiles");
        migrationBuilder.DropIndex(name: "EmailIndex", table: "AspNetUsers");
        migrationBuilder.CreateIndex(name: "EmailIndex", table: "AspNetUsers", column: "NormalizedEmail");
    }
}
