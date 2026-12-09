using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WellPerks.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProofFile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ProofFileName",
                table: "ActivityLogs",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ProofFileName",
                table: "ActivityLogs");
        }
    }
}
