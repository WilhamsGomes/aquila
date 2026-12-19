using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aquila.Infrastructure.Persistence.Migrations
{
    public partial class AddSalesAnalytics : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "discount_amount",
                table: "order_items",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddCheckConstraint(
                name: "ck_order_items_discount_amount_range",
                table: "order_items",
                sql: "discount_amount >= 0 AND discount_amount <= line_total");

            migrationBuilder.Sql(SqlScript.Read("004_sales_analytics.sql"));
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP VIEW IF EXISTS vw_sales_by_customer;
                DROP VIEW IF EXISTS vw_sales_by_product;
                DROP VIEW IF EXISTS vw_sales_by_period;
                DROP VIEW IF EXISTS vw_sales_items;
                """);

            migrationBuilder.Sql(SqlScript.Read("003_order_procedures.sql"));

            migrationBuilder.Sql("""
                DROP FUNCTION IF EXISTS fn_allocate_order_discount(bigint);
                DROP FUNCTION IF EXISTS fn_business_date(timestamptz);
                """);

            migrationBuilder.DropCheckConstraint(
                name: "ck_order_items_discount_amount_range",
                table: "order_items");

            migrationBuilder.DropColumn(
                name: "discount_amount",
                table: "order_items");
        }
    }
}
