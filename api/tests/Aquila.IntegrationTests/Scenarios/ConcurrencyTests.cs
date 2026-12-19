using System.Net;
using Aquila.IntegrationTests.Infrastructure;

namespace Aquila.IntegrationTests.Scenarios;

[Collection(ApiCollection.Name)]
public class ConcurrencyTests(ApiFactory factory)
{
    private readonly ApiClient _api = new(factory);

    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    public async Task Disputa_pela_ultima_unidade_confirma_apenas_um_pedido(int competitors)
    {
        var customer = await _api.CreateCustomerAsync();
        var product = await _api.CreateProductAsync(price: 999.99m, stock: 1);
        var orders = new List<OrderResponse>();
        for (var i = 0; i < competitors; i++)
            orders.Add(await _api.CreateOrderAsync(customer.Id, (product.Id, 1)));
        var clients = new List<HttpClient>();
        for (var i = 0; i < competitors; i++)
            clients.Add(await _api.As(TestUser.Operator));

        var responses = await Task.WhenAll(orders.Select((order, i) =>
            clients[i].PostAsync($"/api/orders/{order.Id}/confirm", null)));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.OK));
        var losers = responses.Where(r => r.StatusCode != HttpStatusCode.OK).ToList();
        Assert.Equal(competitors - 1, losers.Count);
        foreach (var loser in losers)
        {
            Assert.Equal(HttpStatusCode.Conflict, loser.StatusCode);
            Assert.Equal("AQ006", (await ApiClient.ReadProblemAsync(loser)).Code);
        }

        Assert.Equal(0, (await _api.GetProductAsync(product.Id)).StockQuantity);
        Assert.Equal(1, await _api.ScalarAsync<int>(
            "SELECT count(*) FROM stock_movements WHERE product_id = $1 AND type = 'SALE_OUT'", product.Id));
        Assert.Equal(competitors - 1, await _api.ScalarAsync<int>(
            "SELECT count(*) FROM orders WHERE id = ANY($1) AND status = 'PENDING'", orders.Select(o => o.Id).ToArray()));
    }

    [Fact]
    public async Task Pedidos_1006_e_1007_da_carga_disputam_o_ultimo_monitor()
    {
        var monitorId = await _api.ScalarAsync<long>("SELECT id FROM products WHERE sku = 'INF-002'");
        Assert.Equal(1, (await _api.GetProductAsync(monitorId)).StockQuantity);
        var first = await _api.As(TestUser.Operator);
        var second = await _api.As(TestUser.Operator);

        var responses = await Task.WhenAll(
            first.PostAsync("/api/orders/1006/confirm", null),
            second.PostAsync("/api/orders/1007/confirm", null));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        var loser = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal("AQ006", (await ApiClient.ReadProblemAsync(loser)).Code);
        Assert.Equal(0, (await _api.GetProductAsync(monitorId)).StockQuantity);
    }
}
