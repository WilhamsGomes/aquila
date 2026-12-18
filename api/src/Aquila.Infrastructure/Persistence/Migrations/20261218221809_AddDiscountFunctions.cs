using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aquila.Infrastructure.Persistence.Migrations
{
    public partial class AddDiscountFunctions : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(SqlScript.Read("002_discount_functions.sql"));
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP FUNCTION IF EXISTS fn_order_totals(bigint);
                DROP FUNCTION IF EXISTS fn_calculate_total(numeric);
                DROP FUNCTION IF EXISTS fn_calculate_discount(numeric);
                """);
        }
    }
}
