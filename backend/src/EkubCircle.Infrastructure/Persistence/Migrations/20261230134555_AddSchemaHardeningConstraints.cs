using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EkubCircle.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSchemaHardeningConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Rounds_CircleId_WinnerMemberId",
                table: "Rounds",
                columns: new[] { "CircleId", "WinnerMemberId" },
                unique: true,
                filter: "\"WinnerMemberId\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Circles_MinMembers_LTE_MaxMembers",
                table: "Circles",
                sql: "\"MinMembers\" <= \"MaxMembers\"");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Rounds_CircleId_WinnerMemberId",
                table: "Rounds");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Circles_MinMembers_LTE_MaxMembers",
                table: "Circles");
        }
    }
}
