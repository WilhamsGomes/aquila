using System.Globalization;
using Aquila.Domain.Services;
using Aquila.IntegrationTests.Infrastructure;

namespace Aquila.IntegrationTests.Scenarios;

[Collection(ApiCollection.Name)]
public class DatabaseRulesTests(ApiFactory factory)
{
    private readonly ApiClient _api = new(factory);

    [Theory]
    [InlineData("499.99")]
    [InlineData("500.00")]
    [InlineData("500.01")]
    [InlineData("500.10")]
    [InlineData("999.99")]
    [InlineData("1000.00")]
    [InlineData("1000.05")]
    [InlineData("1234.55")]
    public async Task Funcoes_sql_de_desconto_e_total_batem_com_o_dominio(string subtotal)
    {
        var value = decimal.Parse(subtotal, CultureInfo.InvariantCulture);

        Assert.Equal(DiscountPolicy.CalculateDiscount(value),
            await _api.ScalarAsync<decimal>("SELECT fn_calculate_discount($1)", value));
        Assert.Equal(DiscountPolicy.CalculateTotal(value),
            await _api.ScalarAsync<decimal>("SELECT fn_calculate_total($1)", value));
    }

    [Fact]
    public async Task Rateio_do_desconto_fecha_com_o_desconto_de_cada_pedido()
    {
        Assert.Equal(0, await _api.ScalarAsync<int>("""
            SELECT count(*)
            FROM orders o
            JOIN (SELECT order_id, sum(discount_amount) AS allocated FROM order_items GROUP BY order_id) i
              ON i.order_id = o.id
            WHERE o.status <> 'PENDING' AND i.allocated <> o.discount
            """));
    }

    [Theory]
    [InlineData("vw_sales_items")]
    [InlineData("vw_sales_by_period")]
    [InlineData("vw_sales_by_product")]
    [InlineData("vw_sales_by_customer")]
    public async Task Views_somam_o_mesmo_que_os_pedidos_confirmados(string view)
    {
        var expectedNet = await _api.ScalarAsync<decimal>("SELECT coalesce(sum(total), 0) FROM orders WHERE status = 'CONFIRMED'");
        var expectedUnits = await _api.ScalarAsync<long>("""
            SELECT coalesce(sum(oi.quantity), 0)
            FROM order_items oi JOIN orders o ON o.id = oi.order_id
            WHERE o.status = 'CONFIRMED'
            """);

        Assert.Equal(expectedNet, await _api.ScalarAsync<decimal>($"SELECT coalesce(sum(net_amount), 0) FROM {view}"));
        Assert.Equal(expectedUnits, await _api.ScalarAsync<long>($"SELECT coalesce(sum(units), 0) FROM {view}"));
    }
}
