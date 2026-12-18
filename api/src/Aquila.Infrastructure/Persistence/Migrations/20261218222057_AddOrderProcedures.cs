using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aquila.Infrastructure.Persistence.Migrations
{
    public partial class AddOrderProcedures : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(SqlScript.Read("003_order_procedures.sql"));
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP PROCEDURE IF EXISTS sp_cancel_order(bigint);
                DROP PROCEDURE IF EXISTS sp_confirm_order(bigint);
                """);
        }
    }
}
