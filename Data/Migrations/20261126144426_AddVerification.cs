using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WellPerks.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddVerification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AdminComment",
                table: "ActivityLogs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "ActivityLogs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReviewedDate",
                table: "ActivityLogs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "ActivityLogs",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AdminComment",
                table: "ActivityLogs");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "ActivityLogs");

            migrationBuilder.DropColumn(
                name: "ReviewedDate",
                table: "ActivityLogs");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "ActivityLogs");
        }
    }
}
