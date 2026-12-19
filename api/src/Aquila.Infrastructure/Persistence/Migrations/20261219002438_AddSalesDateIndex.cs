using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aquila.Infrastructure.Persistence.Migrations
{
    public partial class AddSalesDateIndex : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE INDEX ix_orders_confirmed_sale_date
                    ON orders (fn_business_date(order_date))
                    WHERE status = 'CONFIRMED';
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS ix_orders_confirmed_sale_date;");
        }
    }
}
