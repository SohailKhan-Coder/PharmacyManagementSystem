using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyManagementSystem.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddReturnReasonAndRefundPayment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "RefundPaymentId",
                table: "SalesReturns",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RestoredToSellableStock",
                table: "SalesReturnItems",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ReturnReason",
                table: "SalesReturnItems",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ReturnReason",
                table: "PurchaseReturnItems",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_SalesReturns_RefundPaymentId",
                table: "SalesReturns",
                column: "RefundPaymentId");

            migrationBuilder.AddForeignKey(
                name: "FK_SalesReturns_Payments_RefundPaymentId",
                table: "SalesReturns",
                column: "RefundPaymentId",
                principalTable: "Payments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SalesReturns_Payments_RefundPaymentId",
                table: "SalesReturns");

            migrationBuilder.DropIndex(
                name: "IX_SalesReturns_RefundPaymentId",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "RefundPaymentId",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "RestoredToSellableStock",
                table: "SalesReturnItems");

            migrationBuilder.DropColumn(
                name: "ReturnReason",
                table: "SalesReturnItems");

            migrationBuilder.DropColumn(
                name: "ReturnReason",
                table: "PurchaseReturnItems");
        }
    }
}
