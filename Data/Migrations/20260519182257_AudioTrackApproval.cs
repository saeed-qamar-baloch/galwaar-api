using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RekhtaBalochi.Data.Migrations
{
    /// <inheritdoc />
    public partial class AudioTrackApproval : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RecordedAt",
                table: "AudioTracks");

            migrationBuilder.RenameColumn(
                name: "RecitedBy",
                table: "AudioTracks",
                newName: "ContributorDisplayName");

            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAt",
                table: "AudioTracks",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContributorUserId",
                table: "AudioTracks",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsApproved",
                table: "AudioTracks",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "OriginalFileName",
                table: "AudioTracks",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RejectionReason",
                table: "AudioTracks",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AudioTracks_ContributorUserId",
                table: "AudioTracks",
                column: "ContributorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AudioTracks_IsApproved",
                table: "AudioTracks",
                column: "IsApproved");

            migrationBuilder.AddForeignKey(
                name: "FK_AudioTracks_Users_ContributorUserId",
                table: "AudioTracks",
                column: "ContributorUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AudioTracks_Users_ContributorUserId",
                table: "AudioTracks");

            migrationBuilder.DropIndex(
                name: "IX_AudioTracks_ContributorUserId",
                table: "AudioTracks");

            migrationBuilder.DropIndex(
                name: "IX_AudioTracks_IsApproved",
                table: "AudioTracks");

            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                table: "AudioTracks");

            migrationBuilder.DropColumn(
                name: "ContributorUserId",
                table: "AudioTracks");

            migrationBuilder.DropColumn(
                name: "IsApproved",
                table: "AudioTracks");

            migrationBuilder.DropColumn(
                name: "OriginalFileName",
                table: "AudioTracks");

            migrationBuilder.DropColumn(
                name: "RejectionReason",
                table: "AudioTracks");

            migrationBuilder.RenameColumn(
                name: "ContributorDisplayName",
                table: "AudioTracks",
                newName: "RecitedBy");

            migrationBuilder.AddColumn<string>(
                name: "RecordedAt",
                table: "AudioTracks",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);
        }
    }
}
