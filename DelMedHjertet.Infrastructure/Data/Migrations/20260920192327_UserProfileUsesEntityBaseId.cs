using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DelMedHjertet.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class UserProfileUsesEntityBaseId : Migration
    {
        // SQL Server cannot alter a string key into an identity int, so the table is rebuilt
        // and existing profiles are copied over (old Id becomes IdentityUserId).
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(name: "UserProfiles", newName: "UserProfiles_Old");
            migrationBuilder.DropForeignKey(name: "FK_UserProfiles_AspNetUsers_Id", table: "UserProfiles_Old");
            migrationBuilder.DropPrimaryKey(name: "PK_UserProfiles", table: "UserProfiles_Old");

            migrationBuilder.CreateTable(
                name: "UserProfiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdentityUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserProfiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserProfiles_AspNetUsers_IdentityUserId",
                        column: x => x.IdentityUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql(
                "INSERT INTO UserProfiles (IdentityUserId, Name) SELECT Id, Name FROM UserProfiles_Old");
            migrationBuilder.DropTable(name: "UserProfiles_Old");

            migrationBuilder.CreateIndex(
                name: "IX_UserProfiles_IdentityUserId",
                table: "UserProfiles",
                column: "IdentityUserId",
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(name: "UserProfiles", newName: "UserProfiles_New");
            migrationBuilder.DropForeignKey(name: "FK_UserProfiles_AspNetUsers_IdentityUserId", table: "UserProfiles_New");
            migrationBuilder.DropPrimaryKey(name: "PK_UserProfiles", table: "UserProfiles_New");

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
                    table.ForeignKey(
                        name: "FK_UserProfiles_AspNetUsers_Id",
                        column: x => x.Id,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql(
                "INSERT INTO UserProfiles (Id, Name) SELECT IdentityUserId, Name FROM UserProfiles_New");
            migrationBuilder.DropTable(name: "UserProfiles_New");
        }
    }
}
