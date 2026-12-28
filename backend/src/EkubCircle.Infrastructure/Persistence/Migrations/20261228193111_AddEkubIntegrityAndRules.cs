using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EkubCircle.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEkubIntegrityAndRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AuditLogs_Circles_CircleId",
                table: "AuditLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_WalletTransactions_Users_UserId",
                table: "WalletTransactions");

            migrationBuilder.AddColumn<int>(
                name: "CompletedCirclesCount",
                table: "Users",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ConcurrencyVersion",
                table: "Users",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "LatePaymentCount",
                table: "Users",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ConcurrencyVersion",
                table: "Rounds",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "FeeAmount",
                table: "Rounds",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "NetPayoutAmount",
                table: "Rounds",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "PenaltyAmount",
                table: "Payments",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "ReceiptUrl",
                table: "Payments",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RejectionReason",
                table: "Payments",
                type: "TEXT",
                maxLength: 400,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "VerifiedAt",
                table: "Payments",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "VerifiedByUserId",
                table: "Payments",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CancelledAt",
                table: "Circles",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "GracePeriodHours",
                table: "Circles",
                type: "INTEGER",
                nullable: false,
                defaultValue: 24);

            migrationBuilder.AddColumn<string>(
                name: "InviteCode",
                table: "Circles",
                type: "TEXT",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "LateFeePercent",
                table: "Circles",
                type: "TEXT",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "OrganizerFeePercent",
                table: "Circles",
                type: "TEXT",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateTime>(
                name: "PausedAt",
                table: "Circles",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_WalletTransactions_RelatedCircleId",
                table: "WalletTransactions",
                column: "RelatedCircleId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Users_WalletBalance_NonNegative",
                table: "Users",
                sql: "\"WalletBalance\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Rounds_PotAmount_NonNegative",
                table: "Rounds",
                sql: "\"PotAmount\" >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_TransactionReference",
                table: "Payments",
                column: "TransactionReference",
                unique: true,
                filter: "\"TransactionReference\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Payments_Amount_Positive",
                table: "Payments",
                sql: "\"Amount\" > 0");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_CreatedAt",
                table: "Notifications",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_JoinRequests_CircleId_RequestedUserId_Status",
                table: "JoinRequests",
                columns: new[] { "CircleId", "RequestedUserId", "Status" },
                unique: true,
                filter: "\"Status\" = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "IX_Circles_InviteCode",
                table: "Circles",
                column: "InviteCode",
                unique: true,
                filter: "\"InviteCode\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Circles_Status_IsPublic_Category",
                table: "Circles",
                columns: new[] { "Status", "IsPublic", "Category" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Circles_ContributionAmount_Positive",
                table: "Circles",
                sql: "\"ContributionAmount\" > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Circles_MaxMembers_Min2",
                table: "Circles",
                sql: "\"MaxMembers\" >= 2");

            migrationBuilder.CreateIndex(
                name: "IX_CircleMembers_CircleId_MemberOrder",
                table: "CircleMembers",
                columns: new[] { "CircleId", "MemberOrder" });

            migrationBuilder.AddForeignKey(
                name: "FK_AuditLogs_Circles_CircleId",
                table: "AuditLogs",
                column: "CircleId",
                principalTable: "Circles",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_WalletTransactions_Users_UserId",
                table: "WalletTransactions",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AuditLogs_Circles_CircleId",
                table: "AuditLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_WalletTransactions_Users_UserId",
                table: "WalletTransactions");

            migrationBuilder.DropIndex(
                name: "IX_WalletTransactions_RelatedCircleId",
                table: "WalletTransactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Users_WalletBalance_NonNegative",
                table: "Users");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Rounds_PotAmount_NonNegative",
                table: "Rounds");

            migrationBuilder.DropIndex(
                name: "IX_Payments_TransactionReference",
                table: "Payments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Payments_Amount_Positive",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_CreatedAt",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_JoinRequests_CircleId_RequestedUserId_Status",
                table: "JoinRequests");

            migrationBuilder.DropIndex(
                name: "IX_Circles_InviteCode",
                table: "Circles");

            migrationBuilder.DropIndex(
                name: "IX_Circles_Status_IsPublic_Category",
                table: "Circles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Circles_ContributionAmount_Positive",
                table: "Circles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Circles_MaxMembers_Min2",
                table: "Circles");

            migrationBuilder.DropIndex(
                name: "IX_CircleMembers_CircleId_MemberOrder",
                table: "CircleMembers");

            migrationBuilder.DropColumn(
                name: "CompletedCirclesCount",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "ConcurrencyVersion",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "LatePaymentCount",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "ConcurrencyVersion",
                table: "Rounds");

            migrationBuilder.DropColumn(
                name: "FeeAmount",
                table: "Rounds");

            migrationBuilder.DropColumn(
                name: "NetPayoutAmount",
                table: "Rounds");

            migrationBuilder.DropColumn(
                name: "PenaltyAmount",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "ReceiptUrl",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "RejectionReason",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "VerifiedAt",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "VerifiedByUserId",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "CancelledAt",
                table: "Circles");

            migrationBuilder.DropColumn(
                name: "GracePeriodHours",
                table: "Circles");

            migrationBuilder.DropColumn(
                name: "InviteCode",
                table: "Circles");

            migrationBuilder.DropColumn(
                name: "LateFeePercent",
                table: "Circles");

            migrationBuilder.DropColumn(
                name: "OrganizerFeePercent",
                table: "Circles");

            migrationBuilder.DropColumn(
                name: "PausedAt",
                table: "Circles");

            migrationBuilder.AddForeignKey(
                name: "FK_AuditLogs_Circles_CircleId",
                table: "AuditLogs",
                column: "CircleId",
                principalTable: "Circles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_WalletTransactions_Users_UserId",
                table: "WalletTransactions",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
