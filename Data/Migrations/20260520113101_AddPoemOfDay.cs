using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RekhtaBalochi.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPoemOfDay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PoemsOfDay",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ContentId = table.Column<int>(type: "int", nullable: false),
                    AdminNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SetByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PoemsOfDay", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PoemsOfDay_Contents_ContentId",
                        column: x => x.ContentId,
                        principalTable: "Contents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PoemsOfDay_Users_SetByUserId",
                        column: x => x.SetByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PoemsOfDay_ContentId",
                table: "PoemsOfDay",
                column: "ContentId");

            migrationBuilder.CreateIndex(
                name: "IX_PoemsOfDay_Date",
                table: "PoemsOfDay",
                column: "Date",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PoemsOfDay_SetByUserId",
                table: "PoemsOfDay",
                column: "SetByUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PoemsOfDay");
        }
    }
}
