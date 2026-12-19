using System.Net;
using Aquila.IntegrationTests.Infrastructure;

namespace Aquila.IntegrationTests.Scenarios;

[Collection(ApiCollection.Name)]
public class OrderCancellationTests(ApiFactory factory)
{
    private readonly ApiClient _api = new(factory);

    [Fact]
    public async Task Cancelar_pedido_confirmado_devolve_o_estoque_uma_unica_vez()
    {
        var customer = await _api.CreateCustomerAsync();
        var first = await _api.CreateProductAsync(price: 100m, stock: 10);
        var second = await _api.CreateProductAsync(price: 40m, stock: 4);
        var order = await _api.CreateOrderAsync(customer.Id, (first.Id, 3), (second.Id, 4));
        var operatorClient = await _api.As(TestUser.Operator);
        await operatorClient.PostAsync($"/api/orders/{order.Id}/confirm", null);
        Assert.Equal(0, (await _api.GetProductAsync(second.Id)).StockQuantity);

        var cancel = await operatorClient.PostAsync($"/api/orders/{order.Id}/cancel", null);
        var cancelAgain = await operatorClient.PostAsync($"/api/orders/{order.Id}/cancel", null);

        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, cancelAgain.StatusCode);
        Assert.Equal("AQ002", (await ApiClient.ReadProblemAsync(cancelAgain)).Code);

        Assert.Equal("Cancelled", (await _api.GetOrderAsync(order.Id)).Status);
        Assert.Equal(10, (await _api.GetProductAsync(first.Id)).StockQuantity);
        Assert.Equal(4, (await _api.GetProductAsync(second.Id)).StockQuantity);
        Assert.Equal(2, await _api.ScalarAsync<int>(
            "SELECT count(*) FROM stock_movements WHERE order_id = $1 AND type = 'CANCEL_IN'", order.Id));
    }

    [Fact]
    public async Task Cancelar_pedido_pendente_nao_movimenta_estoque()
    {
        var customer = await _api.CreateCustomerAsync();
        var product = await _api.CreateProductAsync(price: 100m, stock: 3);
        var order = await _api.CreateOrderAsync(customer.Id, (product.Id, 2));
        var operatorClient = await _api.As(TestUser.Operator);

        var response = await operatorClient.PostAsync($"/api/orders/{order.Id}/cancel", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Cancelled", (await _api.GetOrderAsync(order.Id)).Status);
        Assert.Equal(3, (await _api.GetProductAsync(product.Id)).StockQuantity);
        Assert.Equal(0, await _api.ScalarAsync<int>(
            "SELECT count(*) FROM stock_movements WHERE order_id = $1", order.Id));
    }

    [Fact]
    public async Task Pedido_cancelado_nao_pode_ser_confirmado()
    {
        var customer = await _api.CreateCustomerAsync();
        var product = await _api.CreateProductAsync(price: 100m, stock: 3);
        var order = await _api.CreateOrderAsync(customer.Id, (product.Id, 1));
        var operatorClient = await _api.As(TestUser.Operator);
        await operatorClient.PostAsync($"/api/orders/{order.Id}/cancel", null);

        var response = await operatorClient.PostAsync($"/api/orders/{order.Id}/confirm", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("AQ002", (await ApiClient.ReadProblemAsync(response)).Code);
        Assert.Equal(3, (await _api.GetProductAsync(product.Id)).StockQuantity);
    }
}
