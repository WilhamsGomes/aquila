using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aquila.Infrastructure.Persistence.Migrations
{
    public partial class AddStockForecast : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(SqlScript.Read("005_stock_forecast.sql"));
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS fn_stock_forecast(date, integer);");
        }
    }
}
