using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EkubCircle.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixDecimalCheckConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_WalletTransactions_BalanceAfter_NonNegative",
                table: "WalletTransactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Users_WalletBalance_NonNegative",
                table: "Users");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Rounds_FeeAmount_NonNegative",
                table: "Rounds");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Rounds_NetPayoutAmount_NonNegative",
                table: "Rounds");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Rounds_PotAmount_NonNegative",
                table: "Rounds");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Payments_Amount_Positive",
                table: "Payments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Payments_PenaltyAmount_NonNegative",
                table: "Payments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Circles_ContributionAmount_Positive",
                table: "Circles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Circles_LateFeePercent_Range",
                table: "Circles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Circles_OrganizerFeePercent_Range",
                table: "Circles");

            migrationBuilder.AddCheckConstraint(
                name: "CK_WalletTransactions_BalanceAfter_NonNegative",
                table: "WalletTransactions",
                sql: "CAST(\"BalanceAfter\" AS NUMERIC) >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Users_WalletBalance_NonNegative",
                table: "Users",
                sql: "CAST(\"WalletBalance\" AS NUMERIC) >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Rounds_FeeAmount_NonNegative",
                table: "Rounds",
                sql: "CAST(\"FeeAmount\" AS NUMERIC) >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Rounds_NetPayoutAmount_NonNegative",
                table: "Rounds",
                sql: "CAST(\"NetPayoutAmount\" AS NUMERIC) >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Rounds_PotAmount_NonNegative",
                table: "Rounds",
                sql: "CAST(\"PotAmount\" AS NUMERIC) >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Payments_Amount_Positive",
                table: "Payments",
                sql: "CAST(\"Amount\" AS NUMERIC) > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Payments_PenaltyAmount_NonNegative",
                table: "Payments",
                sql: "CAST(\"PenaltyAmount\" AS NUMERIC) >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Circles_ContributionAmount_Positive",
                table: "Circles",
                sql: "CAST(\"ContributionAmount\" AS NUMERIC) > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Circles_LateFeePercent_Range",
                table: "Circles",
                sql: "CAST(\"LateFeePercent\" AS NUMERIC) >= 0 AND CAST(\"LateFeePercent\" AS NUMERIC) <= 100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Circles_OrganizerFeePercent_Range",
                table: "Circles",
                sql: "CAST(\"OrganizerFeePercent\" AS NUMERIC) >= 0 AND CAST(\"OrganizerFeePercent\" AS NUMERIC) <= 100");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_WalletTransactions_BalanceAfter_NonNegative",
                table: "WalletTransactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Users_WalletBalance_NonNegative",
                table: "Users");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Rounds_FeeAmount_NonNegative",
                table: "Rounds");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Rounds_NetPayoutAmount_NonNegative",
                table: "Rounds");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Rounds_PotAmount_NonNegative",
                table: "Rounds");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Payments_Amount_Positive",
                table: "Payments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Payments_PenaltyAmount_NonNegative",
                table: "Payments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Circles_ContributionAmount_Positive",
                table: "Circles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Circles_LateFeePercent_Range",
                table: "Circles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Circles_OrganizerFeePercent_Range",
                table: "Circles");

            migrationBuilder.AddCheckConstraint(
                name: "CK_WalletTransactions_BalanceAfter_NonNegative",
                table: "WalletTransactions",
                sql: "\"BalanceAfter\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Users_WalletBalance_NonNegative",
                table: "Users",
                sql: "\"WalletBalance\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Rounds_FeeAmount_NonNegative",
                table: "Rounds",
                sql: "\"FeeAmount\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Rounds_NetPayoutAmount_NonNegative",
                table: "Rounds",
                sql: "\"NetPayoutAmount\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Rounds_PotAmount_NonNegative",
                table: "Rounds",
                sql: "\"PotAmount\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Payments_Amount_Positive",
                table: "Payments",
                sql: "\"Amount\" > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Payments_PenaltyAmount_NonNegative",
                table: "Payments",
                sql: "\"PenaltyAmount\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Circles_ContributionAmount_Positive",
                table: "Circles",
                sql: "\"ContributionAmount\" > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Circles_LateFeePercent_Range",
                table: "Circles",
                sql: "\"LateFeePercent\" >= 0 AND \"LateFeePercent\" <= 100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Circles_OrganizerFeePercent_Range",
                table: "Circles",
                sql: "\"OrganizerFeePercent\" >= 0 AND \"OrganizerFeePercent\" <= 100");
        }
    }
}
