using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CRM.infrastructure.Migrations.TenantCrmDb
{
    /// <inheritdoc />
    public partial class AddBranchOriginColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BranchId",
                table: "RetentionOutreaches",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BranchId",
                table: "Refunds",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BranchId",
                table: "PromotionRedemptions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BranchId",
                table: "PromotionCampaigns",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BranchId",
                table: "LoyaltyTransactions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BranchId",
                table: "JobCancellationRequests",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BranchId",
                table: "InsuranceClaims",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BranchId",
                table: "Inquiries",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BranchId",
                table: "Feedbacks",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BranchId",
                table: "Estimates",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BranchId",
                table: "Customers",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BranchId",
                table: "Complaints",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BranchId",
                table: "AuditEntries",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BranchId",
                table: "Appointments",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_RetentionOutreaches_BranchId",
                table: "RetentionOutreaches",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_Refunds_BranchId",
                table: "Refunds",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_PromotionRedemptions_BranchId",
                table: "PromotionRedemptions",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_PromotionCampaigns_BranchId",
                table: "PromotionCampaigns",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyTransactions_BranchId",
                table: "LoyaltyTransactions",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_JobCancellationRequests_BranchId",
                table: "JobCancellationRequests",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_InsuranceClaims_BranchId",
                table: "InsuranceClaims",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_Inquiries_BranchId",
                table: "Inquiries",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_Feedbacks_BranchId",
                table: "Feedbacks",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_Estimates_BranchId",
                table: "Estimates",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_BranchId",
                table: "Customers",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_Complaints_BranchId",
                table: "Complaints",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditEntries_BranchId",
                table: "AuditEntries",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_BranchId",
                table: "Appointments",
                column: "BranchId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RetentionOutreaches_BranchId",
                table: "RetentionOutreaches");

            migrationBuilder.DropIndex(
                name: "IX_Refunds_BranchId",
                table: "Refunds");

            migrationBuilder.DropIndex(
                name: "IX_PromotionRedemptions_BranchId",
                table: "PromotionRedemptions");

            migrationBuilder.DropIndex(
                name: "IX_PromotionCampaigns_BranchId",
                table: "PromotionCampaigns");

            migrationBuilder.DropIndex(
                name: "IX_LoyaltyTransactions_BranchId",
                table: "LoyaltyTransactions");

            migrationBuilder.DropIndex(
                name: "IX_JobCancellationRequests_BranchId",
                table: "JobCancellationRequests");

            migrationBuilder.DropIndex(
                name: "IX_InsuranceClaims_BranchId",
                table: "InsuranceClaims");

            migrationBuilder.DropIndex(
                name: "IX_Inquiries_BranchId",
                table: "Inquiries");

            migrationBuilder.DropIndex(
                name: "IX_Feedbacks_BranchId",
                table: "Feedbacks");

            migrationBuilder.DropIndex(
                name: "IX_Estimates_BranchId",
                table: "Estimates");

            migrationBuilder.DropIndex(
                name: "IX_Customers_BranchId",
                table: "Customers");

            migrationBuilder.DropIndex(
                name: "IX_Complaints_BranchId",
                table: "Complaints");

            migrationBuilder.DropIndex(
                name: "IX_AuditEntries_BranchId",
                table: "AuditEntries");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_BranchId",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "RetentionOutreaches");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "Refunds");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "PromotionRedemptions");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "PromotionCampaigns");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "LoyaltyTransactions");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "JobCancellationRequests");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "InsuranceClaims");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "Inquiries");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "Feedbacks");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "Estimates");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "Complaints");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AuditEntries");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "Appointments");
        }
    }
}
