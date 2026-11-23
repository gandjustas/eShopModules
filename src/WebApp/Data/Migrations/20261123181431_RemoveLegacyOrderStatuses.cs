using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eShop.WebApp.Data.Migrations;

/// <inheritdoc />
public partial class _20261123181431_RemoveLegacyOrderStatuses : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // The orders that waited for the stock were paid first and had their stock taken then. A submitted order has its stock
        // taken already, so what these orders hold is taken now (not below zero), and then they are submitted
        migrationBuilder.Sql("""
            UPDATE catalog."Catalog" AS c
            SET "AvailableStock" = GREATEST(c."AvailableStock" - t.units, 0)
            FROM (
                SELECT i."ProductId" AS product, SUM(i."Units") AS units
                FROM ordering."orderItems" AS i
                JOIN ordering.orders AS o ON o."Id" = i."OrderId"
                WHERE o."OrderStatus" IN ('AwaitingValidation', 'StockConfirmed')
                GROUP BY i."ProductId"
            ) AS t
            WHERE c."Id" = t.product;
            """);

        migrationBuilder.Sql("""
            UPDATE ordering.orders
            SET "OrderStatus" = 'Submitted'
            WHERE "OrderStatus" IN ('AwaitingValidation', 'StockConfirmed');
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {

    }
}
