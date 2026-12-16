using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExpenseWallet.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ConfigureWalletTransactionUsers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WalletTransactions_SenderUserId_CreatedAtUtc",
                table: "WalletTransactions");

            migrationBuilder.CreateTable(
                name: "ExpenseClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeUserId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ReviewedByUserId = table.Column<int>(type: "int", nullable: true),
                    RejectionReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReviewedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpenseClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExpenseClaims_Users_EmployeeUserId",
                        column: x => x.EmployeeUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExpenseClaims_Users_ReviewedByUserId",
                        column: x => x.ReviewedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WalletTransactions_ReceiverUserId",
                table: "WalletTransactions",
                column: "ReceiverUserId");

            migrationBuilder.CreateIndex(
                name: "IX_WalletTransactions_SenderUserId",
                table: "WalletTransactions",
                column: "SenderUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseClaims_EmployeeUserId",
                table: "ExpenseClaims",
                column: "EmployeeUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseClaims_ReviewedByUserId",
                table: "ExpenseClaims",
                column: "ReviewedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_WalletTransactions_Users_ReceiverUserId",
                table: "WalletTransactions",
                column: "ReceiverUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_WalletTransactions_Users_SenderUserId",
                table: "WalletTransactions",
                column: "SenderUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_WalletTransactions_Users_ReceiverUserId",
                table: "WalletTransactions");

            migrationBuilder.DropForeignKey(
                name: "FK_WalletTransactions_Users_SenderUserId",
                table: "WalletTransactions");

            migrationBuilder.DropTable(
                name: "ExpenseClaims");

            migrationBuilder.DropIndex(
                name: "IX_WalletTransactions_ReceiverUserId",
                table: "WalletTransactions");

            migrationBuilder.DropIndex(
                name: "IX_WalletTransactions_SenderUserId",
                table: "WalletTransactions");

            migrationBuilder.CreateIndex(
                name: "IX_WalletTransactions_SenderUserId_CreatedAtUtc",
                table: "WalletTransactions",
                columns: new[] { "SenderUserId", "CreatedAtUtc" });
        }
    }
}
