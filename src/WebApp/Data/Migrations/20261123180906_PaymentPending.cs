using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eShop.WebApp.Data.Migrations;

/// <inheritdoc />
public partial class _20261123180906_PaymentPending : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "PaymentStartedAt",
            schema: "ordering",
            table: "orders",
            type: "timestamp with time zone",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "PaymentStartedAt",
            schema: "ordering",
            table: "orders");
    }
}
