using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CBS.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CoreWorkflowExtensions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ReversalOfTransactionId",
                table: "transactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReversedByTransactionId",
                table: "transactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ClosedAt",
                table: "accounts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "customer_kyc_documents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentType = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ReferenceCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    IssuedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    ExpiresOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ReviewedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReviewedBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_kyc_documents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_customer_kyc_documents_customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_transactions_ReversalOfTransactionId",
                table: "transactions",
                column: "ReversalOfTransactionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_transactions_ReversedByTransactionId",
                table: "transactions",
                column: "ReversedByTransactionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_kyc_documents_CustomerId",
                table: "customer_kyc_documents",
                column: "CustomerId");

            migrationBuilder.AddForeignKey(
                name: "FK_transactions_transactions_ReversalOfTransactionId",
                table: "transactions",
                column: "ReversalOfTransactionId",
                principalTable: "transactions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_transactions_transactions_ReversedByTransactionId",
                table: "transactions",
                column: "ReversedByTransactionId",
                principalTable: "transactions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_transactions_transactions_ReversalOfTransactionId",
                table: "transactions");

            migrationBuilder.DropForeignKey(
                name: "FK_transactions_transactions_ReversedByTransactionId",
                table: "transactions");

            migrationBuilder.DropTable(
                name: "customer_kyc_documents");

            migrationBuilder.DropIndex(
                name: "IX_transactions_ReversalOfTransactionId",
                table: "transactions");

            migrationBuilder.DropIndex(
                name: "IX_transactions_ReversedByTransactionId",
                table: "transactions");

            migrationBuilder.DropColumn(
                name: "ReversalOfTransactionId",
                table: "transactions");

            migrationBuilder.DropColumn(
                name: "ReversedByTransactionId",
                table: "transactions");

            migrationBuilder.DropColumn(
                name: "ClosedAt",
                table: "accounts");
        }
    }
}
