using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WellPerks.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddChallengeTargets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TargetAmount",
                table: "Challenges",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Unit",
                table: "Challenges",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TargetAmount",
                table: "Challenges");

            migrationBuilder.DropColumn(
                name: "Unit",
                table: "Challenges");
        }
    }
}
