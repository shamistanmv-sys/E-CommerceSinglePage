using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ECommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddQueryIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_products_category_id",
                table: "products");

            migrationBuilder.DropIndex(
                name: "ix_products_created_at",
                table: "products");

            migrationBuilder.DropIndex(
                name: "ix_products_is_active_is_featured",
                table: "products");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,");

            migrationBuilder.AddColumn<decimal>(
                name: "effective_price",
                table: "products",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            // Backfill existing rows before the check constraint below is added.
            migrationBuilder.Sql("UPDATE products SET effective_price = COALESCE(discount_price, price);");

            // Substring search on names (lower(name) LIKE '%...%'): trigram GIN indexes on the expression
            // the queries use. EF cannot model expression indexes, so they live only in this migration.
            migrationBuilder.Sql("CREATE INDEX ix_products_name_trgm ON products USING gin (lower(name) gin_trgm_ops);");
            migrationBuilder.Sql("CREATE INDEX ix_product_translations_name_trgm ON product_translations USING gin (lower(name) gin_trgm_ops);");

            migrationBuilder.CreateIndex(
                name: "ix_products_category_id_created_at",
                table: "products",
                columns: new[] { "category_id", "created_at", "id" },
                descending: new[] { false, true, true });

            migrationBuilder.CreateIndex(
                name: "ix_products_created_at",
                table: "products",
                columns: new[] { "created_at", "id" },
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "ix_products_effective_price",
                table: "products",
                columns: new[] { "effective_price", "id" });

            migrationBuilder.CreateIndex(
                name: "ix_products_featured",
                table: "products",
                column: "created_at",
                descending: new bool[0],
                filter: "is_active AND is_featured");

            migrationBuilder.CreateIndex(
                name: "ix_products_sku_trgm",
                table: "products",
                column: "sku")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_products_effective_price",
                table: "products",
                sql: "effective_price = COALESCE(discount_price, price)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS ix_product_translations_name_trgm;");
            migrationBuilder.Sql("DROP INDEX IF EXISTS ix_products_name_trgm;");

            migrationBuilder.DropIndex(
                name: "ix_products_category_id_created_at",
                table: "products");

            migrationBuilder.DropIndex(
                name: "ix_products_created_at",
                table: "products");

            migrationBuilder.DropIndex(
                name: "ix_products_effective_price",
                table: "products");

            migrationBuilder.DropIndex(
                name: "ix_products_featured",
                table: "products");

            migrationBuilder.DropIndex(
                name: "ix_products_sku_trgm",
                table: "products");

            migrationBuilder.DropCheckConstraint(
                name: "ck_products_effective_price",
                table: "products");

            migrationBuilder.DropColumn(
                name: "effective_price",
                table: "products");

            migrationBuilder.AlterDatabase()
                .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,");

            migrationBuilder.CreateIndex(
                name: "ix_products_category_id",
                table: "products",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "ix_products_created_at",
                table: "products",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_products_is_active_is_featured",
                table: "products",
                columns: new[] { "is_active", "is_featured" });
        }
    }
}
