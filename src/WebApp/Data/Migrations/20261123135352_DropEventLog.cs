using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eShop.WebApp.Data.Migrations;

/// <inheritdoc />
public partial class _20261123135352_DropEventLog : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "IntegrationEventLog",
            schema: "eventlog");

        migrationBuilder.DropSchema(
            name: "eventlog");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "eventlog");

        migrationBuilder.CreateTable(
            name: "IntegrationEventLog",
            schema: "eventlog",
            columns: table => new
            {
                EventId = table.Column<Guid>(type: "uuid", nullable: false),
                Content = table.Column<string>(type: "text", nullable: false),
                CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                EventTypeName = table.Column<string>(type: "text", nullable: false),
                State = table.Column<int>(type: "integer", nullable: false),
                TimesSent = table.Column<int>(type: "integer", nullable: false),
                TransactionId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_IntegrationEventLog", x => x.EventId);
            });
    }
}
