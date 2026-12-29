using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EkubCircle.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEkubRulesGuarantorsAndPolish : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Payments_RoundId_CircleMemberId_PaymentType",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_CreatedAt",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_UserId_IsRead",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_CircleMessages_CircleId_CreatedAt",
                table: "CircleMessages");

            migrationBuilder.AddColumn<string>(
                name: "DestinationAccount",
                table: "WalletTransactions",
                type: "TEXT",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DisbursementReference",
                table: "Rounds",
                type: "TEXT",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "WinnerConfirmedAt",
                table: "Rounds",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GuarantorName",
                table: "JoinRequests",
                type: "TEXT",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GuarantorPhone",
                table: "JoinRequests",
                type: "TEXT",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MeetingLocation",
                table: "Circles",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinMembers",
                table: "Circles",
                type: "INTEGER",
                nullable: false,
                defaultValue: 2);

            migrationBuilder.AddColumn<string>(
                name: "Rules",
                table: "Circles",
                type: "TEXT",
                maxLength: 1500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PinnedAt",
                table: "CircleMessages",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "CircleMessages",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GuarantorName",
                table: "CircleMembers",
                type: "TEXT",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GuarantorPhone",
                table: "CircleMembers",
                type: "TEXT",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_WalletTransactions_BalanceAfter_NonNegative",
                table: "WalletTransactions",
                sql: "\"BalanceAfter\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Users_CompletedCirclesCount_NonNegative",
                table: "Users",
                sql: "\"CompletedCirclesCount\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Users_LatePaymentCount_NonNegative",
                table: "Users",
                sql: "\"LatePaymentCount\" >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_Rounds_Status_DueDate",
                table: "Rounds",
                columns: new[] { "Status", "DueDate" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Rounds_FeeAmount_NonNegative",
                table: "Rounds",
                sql: "\"FeeAmount\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Rounds_NetPayoutAmount_NonNegative",
                table: "Rounds",
                sql: "\"NetPayoutAmount\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Rounds_RoundNumber_Min1",
                table: "Rounds",
                sql: "\"RoundNumber\" >= 1");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_RoundId_CircleMemberId_PaymentType",
                table: "Payments",
                columns: new[] { "RoundId", "CircleMemberId", "PaymentType" },
                unique: true,
                filter: "\"Status\" NOT IN ('Rejected', 'Failed')");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_RoundId_Status",
                table: "Payments",
                columns: new[] { "RoundId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Payments_VerifiedByUserId",
                table: "Payments",
                column: "VerifiedByUserId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Payments_ChanceCount_Min1",
                table: "Payments",
                sql: "\"ChanceCount\" >= 1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Payments_PenaltyAmount_NonNegative",
                table: "Payments",
                sql: "\"PenaltyAmount\" >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_IsRead_CreatedAt",
                table: "Notifications",
                columns: new[] { "UserId", "IsRead", "CreatedAt" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Circles_GracePeriodHours_NonNegative",
                table: "Circles",
                sql: "\"GracePeriodHours\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Circles_LateFeePercent_Range",
                table: "Circles",
                sql: "\"LateFeePercent\" >= 0 AND \"LateFeePercent\" <= 100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Circles_MinMembers_Min2",
                table: "Circles",
                sql: "\"MinMembers\" >= 2");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Circles_OrganizerFeePercent_Range",
                table: "Circles",
                sql: "\"OrganizerFeePercent\" >= 0 AND \"OrganizerFeePercent\" <= 100");

            migrationBuilder.CreateIndex(
                name: "IX_CircleMessages_CircleId_IsPinned_CreatedAt",
                table: "CircleMessages",
                columns: new[] { "CircleId", "IsPinned", "CreatedAt" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_CircleMembers_MemberOrder_Min1",
                table: "CircleMembers",
                sql: "\"MemberOrder\" >= 1");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_Action_CreatedAt",
                table: "AuditLogs",
                columns: new[] { "Action", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_Severity_CreatedAt",
                table: "AuditLogs",
                columns: new[] { "Severity", "CreatedAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_Payments_Users_VerifiedByUserId",
                table: "Payments",
                column: "VerifiedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_WalletTransactions_Circles_RelatedCircleId",
                table: "WalletTransactions",
                column: "RelatedCircleId",
                principalTable: "Circles",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Payments_Users_VerifiedByUserId",
                table: "Payments");

            migrationBuilder.DropForeignKey(
                name: "FK_WalletTransactions_Circles_RelatedCircleId",
                table: "WalletTransactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_WalletTransactions_BalanceAfter_NonNegative",
                table: "WalletTransactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Users_CompletedCirclesCount_NonNegative",
                table: "Users");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Users_LatePaymentCount_NonNegative",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Rounds_Status_DueDate",
                table: "Rounds");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Rounds_FeeAmount_NonNegative",
                table: "Rounds");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Rounds_NetPayoutAmount_NonNegative",
                table: "Rounds");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Rounds_RoundNumber_Min1",
                table: "Rounds");

            migrationBuilder.DropIndex(
                name: "IX_Payments_RoundId_CircleMemberId_PaymentType",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_Payments_RoundId_Status",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_Payments_VerifiedByUserId",
                table: "Payments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Payments_ChanceCount_Min1",
                table: "Payments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Payments_PenaltyAmount_NonNegative",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_UserId_IsRead_CreatedAt",
                table: "Notifications");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Circles_GracePeriodHours_NonNegative",
                table: "Circles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Circles_LateFeePercent_Range",
                table: "Circles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Circles_MinMembers_Min2",
                table: "Circles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Circles_OrganizerFeePercent_Range",
                table: "Circles");

            migrationBuilder.DropIndex(
                name: "IX_CircleMessages_CircleId_IsPinned_CreatedAt",
                table: "CircleMessages");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CircleMembers_MemberOrder_Min1",
                table: "CircleMembers");

            migrationBuilder.DropIndex(
                name: "IX_AuditLogs_Action_CreatedAt",
                table: "AuditLogs");

            migrationBuilder.DropIndex(
                name: "IX_AuditLogs_Severity_CreatedAt",
                table: "AuditLogs");

            migrationBuilder.DropColumn(
                name: "DestinationAccount",
                table: "WalletTransactions");

            migrationBuilder.DropColumn(
                name: "DisbursementReference",
                table: "Rounds");

            migrationBuilder.DropColumn(
                name: "WinnerConfirmedAt",
                table: "Rounds");

            migrationBuilder.DropColumn(
                name: "GuarantorName",
                table: "JoinRequests");

            migrationBuilder.DropColumn(
                name: "GuarantorPhone",
                table: "JoinRequests");

            migrationBuilder.DropColumn(
                name: "MeetingLocation",
                table: "Circles");

            migrationBuilder.DropColumn(
                name: "MinMembers",
                table: "Circles");

            migrationBuilder.DropColumn(
                name: "Rules",
                table: "Circles");

            migrationBuilder.DropColumn(
                name: "PinnedAt",
                table: "CircleMessages");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "CircleMessages");

            migrationBuilder.DropColumn(
                name: "GuarantorName",
                table: "CircleMembers");

            migrationBuilder.DropColumn(
                name: "GuarantorPhone",
                table: "CircleMembers");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_RoundId_CircleMemberId_PaymentType",
                table: "Payments",
                columns: new[] { "RoundId", "CircleMemberId", "PaymentType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_CreatedAt",
                table: "Notifications",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_IsRead",
                table: "Notifications",
                columns: new[] { "UserId", "IsRead" });

            migrationBuilder.CreateIndex(
                name: "IX_CircleMessages_CircleId_CreatedAt",
                table: "CircleMessages",
                columns: new[] { "CircleId", "CreatedAt" });
        }
    }
}
