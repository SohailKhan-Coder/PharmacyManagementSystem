using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyManagementSystem.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Sales_SaleDate_PaymentStatus",
                table: "Sales",
                columns: new[] { "SaleDate", "PaymentStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_Medicines_GenericName",
                table: "Medicines",
                column: "GenericName");

            migrationBuilder.CreateIndex(
                name: "IX_MedicineBatches_MedicineId_IsActive_ExpiryDate",
                table: "MedicineBatches",
                columns: new[] { "MedicineId", "IsActive", "ExpiryDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Sales_SaleDate_PaymentStatus",
                table: "Sales");

            migrationBuilder.DropIndex(
                name: "IX_Medicines_GenericName",
                table: "Medicines");

            migrationBuilder.DropIndex(
                name: "IX_MedicineBatches_MedicineId_IsActive_ExpiryDate",
                table: "MedicineBatches");
        }
    }
}
