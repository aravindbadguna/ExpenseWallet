using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExpenseWallet.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddExpenseClaimReceiptMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReceiptContentType",
                table: "Expenses",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReceiptFileName",
                table: "Expenses",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReceiptStorageKey",
                table: "Expenses",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReceiptContentType",
                table: "ExpenseClaims",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReceiptFileName",
                table: "ExpenseClaims",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReceiptStorageKey",
                table: "ExpenseClaims",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReceiptContentType",
                table: "Expenses");

            migrationBuilder.DropColumn(
                name: "ReceiptFileName",
                table: "Expenses");

            migrationBuilder.DropColumn(
                name: "ReceiptStorageKey",
                table: "Expenses");

            migrationBuilder.DropColumn(
                name: "ReceiptContentType",
                table: "ExpenseClaims");

            migrationBuilder.DropColumn(
                name: "ReceiptFileName",
                table: "ExpenseClaims");

            migrationBuilder.DropColumn(
                name: "ReceiptStorageKey",
                table: "ExpenseClaims");
        }
    }
}
