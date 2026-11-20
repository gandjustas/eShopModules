using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using Pgvector;

#nullable disable

namespace eShop.WebApp.Data.Migrations;

/// <inheritdoc />
public partial class _20261120063442_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "identity");

        migrationBuilder.EnsureSchema(
            name: "ordering");

        migrationBuilder.EnsureSchema(
            name: "catalog");

        migrationBuilder.EnsureSchema(
            name: "eventlog");

        migrationBuilder.EnsureSchema(
            name: "webhooks");

        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:PostgresExtension:vector", ",,");

        migrationBuilder.CreateSequence(
            name: "buyerseq",
            schema: "ordering",
            incrementBy: 10);

        migrationBuilder.CreateSequence(
            name: "orderitemseq",
            schema: "ordering",
            incrementBy: 10);

        migrationBuilder.CreateSequence(
            name: "orderseq",
            schema: "ordering",
            incrementBy: 10);

        migrationBuilder.CreateSequence(
            name: "paymentseq",
            schema: "ordering",
            incrementBy: 10);

        migrationBuilder.CreateTable(
            name: "AspNetRoles",
            schema: "identity",
            columns: table => new
            {
                Id = table.Column<string>(type: "text", nullable: false),
                Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                NormalizedName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                ConcurrencyStamp = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetRoles", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUsers",
            schema: "identity",
            columns: table => new
            {
                Id = table.Column<string>(type: "text", nullable: false),
                CardNumber = table.Column<string>(type: "text", nullable: false),
                SecurityNumber = table.Column<string>(type: "text", nullable: false),
                Expiration = table.Column<string>(type: "text", nullable: false),
                CardHolderName = table.Column<string>(type: "text", nullable: false),
                CardType = table.Column<int>(type: "integer", nullable: false),
                Street = table.Column<string>(type: "text", nullable: false),
                City = table.Column<string>(type: "text", nullable: false),
                State = table.Column<string>(type: "text", nullable: false),
                Country = table.Column<string>(type: "text", nullable: false),
                ZipCode = table.Column<string>(type: "text", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                LastName = table.Column<string>(type: "text", nullable: false),
                UserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                NormalizedUserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                NormalizedEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                EmailConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                PasswordHash = table.Column<string>(type: "text", nullable: true),
                SecurityStamp = table.Column<string>(type: "text", nullable: true),
                ConcurrencyStamp = table.Column<string>(type: "text", nullable: true),
                PhoneNumber = table.Column<string>(type: "text", nullable: true),
                PhoneNumberConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                TwoFactorEnabled = table.Column<bool>(type: "boolean", nullable: false),
                LockoutEnd = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                LockoutEnabled = table.Column<bool>(type: "boolean", nullable: false),
                AccessFailedCount = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUsers", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "buyers",
            schema: "ordering",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false),
                IdentityGuid = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Name = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_buyers", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "cardtypes",
            schema: "ordering",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_cardtypes", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "CatalogBrand",
            schema: "catalog",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Brand = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CatalogBrand", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "CatalogType",
            schema: "catalog",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CatalogType", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "IntegrationEventLog",
            schema: "eventlog",
            columns: table => new
            {
                EventId = table.Column<Guid>(type: "uuid", nullable: false),
                EventTypeName = table.Column<string>(type: "text", nullable: false),
                State = table.Column<int>(type: "integer", nullable: false),
                TimesSent = table.Column<int>(type: "integer", nullable: false),
                CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Content = table.Column<string>(type: "text", nullable: false),
                TransactionId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_IntegrationEventLog", x => x.EventId);
            });

        migrationBuilder.CreateTable(
            name: "requests",
            schema: "ordering",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                Time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_requests", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Subscriptions",
            schema: "webhooks",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Type = table.Column<int>(type: "integer", nullable: false),
                Date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                DestUrl = table.Column<string>(type: "text", nullable: false),
                Token = table.Column<string>(type: "text", nullable: true),
                UserId = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Subscriptions", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AspNetRoleClaims",
            schema: "identity",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                RoleId = table.Column<string>(type: "text", nullable: false),
                ClaimType = table.Column<string>(type: "text", nullable: true),
                ClaimValue = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                table.ForeignKey(
                    name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                    column: x => x.RoleId,
                    principalSchema: "identity",
                    principalTable: "AspNetRoles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserClaims",
            schema: "identity",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UserId = table.Column<string>(type: "text", nullable: false),
                ClaimType = table.Column<string>(type: "text", nullable: true),
                ClaimValue = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                table.ForeignKey(
                    name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalSchema: "identity",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserLogins",
            schema: "identity",
            columns: table => new
            {
                LoginProvider = table.Column<string>(type: "text", nullable: false),
                ProviderKey = table.Column<string>(type: "text", nullable: false),
                ProviderDisplayName = table.Column<string>(type: "text", nullable: true),
                UserId = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                table.ForeignKey(
                    name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalSchema: "identity",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserRoles",
            schema: "identity",
            columns: table => new
            {
                UserId = table.Column<string>(type: "text", nullable: false),
                RoleId = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                table.ForeignKey(
                    name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                    column: x => x.RoleId,
                    principalSchema: "identity",
                    principalTable: "AspNetRoles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalSchema: "identity",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserTokens",
            schema: "identity",
            columns: table => new
            {
                UserId = table.Column<string>(type: "text", nullable: false),
                LoginProvider = table.Column<string>(type: "text", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                Value = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                table.ForeignKey(
                    name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalSchema: "identity",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "paymentmethods",
            schema: "ordering",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false),
                CardTypeId = table.Column<int>(type: "integer", nullable: false),
                BuyerId = table.Column<int>(type: "integer", nullable: false),
                Alias = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                CardHolderName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                CardNumber = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                Expiration = table.Column<DateTime>(type: "timestamp with time zone", maxLength: 25, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_paymentmethods", x => x.Id);
                table.ForeignKey(
                    name: "FK_paymentmethods_buyers_BuyerId",
                    column: x => x.BuyerId,
                    principalSchema: "ordering",
                    principalTable: "buyers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_paymentmethods_cardtypes_CardTypeId",
                    column: x => x.CardTypeId,
                    principalSchema: "ordering",
                    principalTable: "cardtypes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Catalog",
            schema: "catalog",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                Description = table.Column<string>(type: "text", nullable: true),
                Price = table.Column<decimal>(type: "numeric", nullable: false),
                PictureFileName = table.Column<string>(type: "text", nullable: true),
                CatalogTypeId = table.Column<int>(type: "integer", nullable: false),
                CatalogBrandId = table.Column<int>(type: "integer", nullable: false),
                AvailableStock = table.Column<int>(type: "integer", nullable: false),
                RestockThreshold = table.Column<int>(type: "integer", nullable: false),
                MaxStockThreshold = table.Column<int>(type: "integer", nullable: false),
                Embedding = table.Column<Vector>(type: "vector(384)", nullable: true),
                OnReorder = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Catalog", x => x.Id);
                table.ForeignKey(
                    name: "FK_Catalog_CatalogBrand_CatalogBrandId",
                    column: x => x.CatalogBrandId,
                    principalSchema: "catalog",
                    principalTable: "CatalogBrand",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Catalog_CatalogType_CatalogTypeId",
                    column: x => x.CatalogTypeId,
                    principalSchema: "catalog",
                    principalTable: "CatalogType",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "orders",
            schema: "ordering",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false),
                OrderDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Address_Street = table.Column<string>(type: "text", nullable: true),
                Address_City = table.Column<string>(type: "text", nullable: true),
                Address_State = table.Column<string>(type: "text", nullable: true),
                Address_Country = table.Column<string>(type: "text", nullable: true),
                Address_ZipCode = table.Column<string>(type: "text", nullable: true),
                BuyerId = table.Column<int>(type: "integer", nullable: true),
                OrderStatus = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                Description = table.Column<string>(type: "text", nullable: true),
                PaymentMethodId = table.Column<int>(type: "integer", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_orders", x => x.Id);
                table.ForeignKey(
                    name: "FK_orders_buyers_BuyerId",
                    column: x => x.BuyerId,
                    principalSchema: "ordering",
                    principalTable: "buyers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_orders_paymentmethods_PaymentMethodId",
                    column: x => x.PaymentMethodId,
                    principalSchema: "ordering",
                    principalTable: "paymentmethods",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "orderItems",
            schema: "ordering",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false),
                ProductName = table.Column<string>(type: "text", nullable: false),
                PictureUrl = table.Column<string>(type: "text", nullable: true),
                UnitPrice = table.Column<decimal>(type: "numeric", nullable: false),
                Discount = table.Column<decimal>(type: "numeric", nullable: false),
                Units = table.Column<int>(type: "integer", nullable: false),
                ProductId = table.Column<int>(type: "integer", nullable: false),
                OrderId = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_orderItems", x => x.Id);
                table.ForeignKey(
                    name: "FK_orderItems_orders_OrderId",
                    column: x => x.OrderId,
                    principalSchema: "ordering",
                    principalTable: "orders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AspNetRoleClaims_RoleId",
            schema: "identity",
            table: "AspNetRoleClaims",
            column: "RoleId");

        migrationBuilder.CreateIndex(
            name: "RoleNameIndex",
            schema: "identity",
            table: "AspNetRoles",
            column: "NormalizedName",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUserClaims_UserId",
            schema: "identity",
            table: "AspNetUserClaims",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUserLogins_UserId",
            schema: "identity",
            table: "AspNetUserLogins",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUserRoles_RoleId",
            schema: "identity",
            table: "AspNetUserRoles",
            column: "RoleId");

        migrationBuilder.CreateIndex(
            name: "EmailIndex",
            schema: "identity",
            table: "AspNetUsers",
            column: "NormalizedEmail");

        migrationBuilder.CreateIndex(
            name: "UserNameIndex",
            schema: "identity",
            table: "AspNetUsers",
            column: "NormalizedUserName",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_buyers_IdentityGuid",
            schema: "ordering",
            table: "buyers",
            column: "IdentityGuid",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Catalog_CatalogBrandId",
            schema: "catalog",
            table: "Catalog",
            column: "CatalogBrandId");

        migrationBuilder.CreateIndex(
            name: "IX_Catalog_CatalogTypeId",
            schema: "catalog",
            table: "Catalog",
            column: "CatalogTypeId");

        migrationBuilder.CreateIndex(
            name: "IX_Catalog_Name",
            schema: "catalog",
            table: "Catalog",
            column: "Name");

        migrationBuilder.CreateIndex(
            name: "IX_orderItems_OrderId",
            schema: "ordering",
            table: "orderItems",
            column: "OrderId");

        migrationBuilder.CreateIndex(
            name: "IX_orders_BuyerId",
            schema: "ordering",
            table: "orders",
            column: "BuyerId");

        migrationBuilder.CreateIndex(
            name: "IX_orders_PaymentMethodId",
            schema: "ordering",
            table: "orders",
            column: "PaymentMethodId");

        migrationBuilder.CreateIndex(
            name: "IX_paymentmethods_BuyerId",
            schema: "ordering",
            table: "paymentmethods",
            column: "BuyerId");

        migrationBuilder.CreateIndex(
            name: "IX_paymentmethods_CardTypeId",
            schema: "ordering",
            table: "paymentmethods",
            column: "CardTypeId");

        migrationBuilder.CreateIndex(
            name: "IX_Subscriptions_Type",
            schema: "webhooks",
            table: "Subscriptions",
            column: "Type");

        migrationBuilder.CreateIndex(
            name: "IX_Subscriptions_UserId",
            schema: "webhooks",
            table: "Subscriptions",
            column: "UserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AspNetRoleClaims",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "AspNetUserClaims",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "AspNetUserLogins",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "AspNetUserRoles",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "AspNetUserTokens",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "Catalog",
            schema: "catalog");

        migrationBuilder.DropTable(
            name: "IntegrationEventLog",
            schema: "eventlog");

        migrationBuilder.DropTable(
            name: "orderItems",
            schema: "ordering");

        migrationBuilder.DropTable(
            name: "requests",
            schema: "ordering");

        migrationBuilder.DropTable(
            name: "Subscriptions",
            schema: "webhooks");

        migrationBuilder.DropTable(
            name: "AspNetRoles",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "AspNetUsers",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "CatalogBrand",
            schema: "catalog");

        migrationBuilder.DropTable(
            name: "CatalogType",
            schema: "catalog");

        migrationBuilder.DropTable(
            name: "orders",
            schema: "ordering");

        migrationBuilder.DropTable(
            name: "paymentmethods",
            schema: "ordering");

        migrationBuilder.DropTable(
            name: "buyers",
            schema: "ordering");

        migrationBuilder.DropTable(
            name: "cardtypes",
            schema: "ordering");

        migrationBuilder.AlterDatabase()
            .OldAnnotation("Npgsql:PostgresExtension:vector", ",,");

        migrationBuilder.DropSequence(
            name: "buyerseq",
            schema: "ordering");

        migrationBuilder.DropSequence(
            name: "orderitemseq",
            schema: "ordering");

        migrationBuilder.DropSequence(
            name: "orderseq",
            schema: "ordering");

        migrationBuilder.DropSequence(
            name: "paymentseq",
            schema: "ordering");
    }
}
