using System.Net;
using System.Net.Http.Json;
using Aquila.IntegrationTests.Infrastructure;

namespace Aquila.IntegrationTests.Scenarios;

[Collection(ApiCollection.Name)]
public class OrderConfirmationTests(ApiFactory factory)
{
    private readonly ApiClient _api = new(factory);

    [Fact]
    public async Task Confirmar_pedido_baixa_estoque_aplica_desconto_e_rateia_por_item()
    {
        var customer = await _api.CreateCustomerAsync();
        var notebook = await _api.CreateProductAsync(price: 600m, stock: 10);
        var mouse = await _api.CreateProductAsync(price: 250m, stock: 5);
        var order = await _api.CreateOrderAsync(customer.Id, (notebook.Id, 1), (mouse.Id, 2));
        var operatorClient = await _api.As(TestUser.Operator);

        var response = await operatorClient.PostAsync($"/api/orders/{order.Id}/confirm", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var confirmed = await response.Content.ReadFromJsonAsync<OrderResponse>(ApiClient.Json);
        Assert.Equal("Confirmed", confirmed!.Status);
        Assert.Equal(1100.00m, confirmed.Subtotal);
        Assert.Equal(110.00m, confirmed.Discount);
        Assert.Equal(990.00m, confirmed.Total);

        Assert.Equal(9, (await _api.GetProductAsync(notebook.Id)).StockQuantity);
        Assert.Equal(3, (await _api.GetProductAsync(mouse.Id)).StockQuantity);

        Assert.Equal(2, await _api.ScalarAsync<int>(
            "SELECT count(*) FROM stock_movements WHERE order_id = $1 AND type = 'SALE_OUT'", order.Id));
        Assert.Equal(110.00m, await _api.ScalarAsync<decimal>(
            "SELECT sum(discount_amount) FROM order_items WHERE order_id = $1", order.Id));
    }

    [Fact]
    public async Task Confirmacao_registra_o_preco_vigente_no_momento()
    {
        var customer = await _api.CreateCustomerAsync();
        var product = await _api.CreateProductAsync(price: 100m, stock: 5);
        var order = await _api.CreateOrderAsync(customer.Id, (product.Id, 2));
        var admin = await _api.As(TestUser.Admin);
        var update = await admin.PutAsJsonAsync($"/api/products/{product.Id}", new
        {
            categoryId = 1,
            sku = product.Sku,
            name = "Produto com preço reajustado",
            price = 300m,
            minStock = 0
        });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var operatorClient = await _api.As(TestUser.Operator);

        var response = await operatorClient.PostAsync($"/api/orders/{order.Id}/confirm", null);

        var confirmed = await response.Content.ReadFromJsonAsync<OrderResponse>(ApiClient.Json);
        Assert.Equal(300m, confirmed!.Items.Single().UnitPrice);
        Assert.Equal(600m, confirmed.Subtotal);
        Assert.Equal(30m, confirmed.Discount);
    }

    [Fact]
    public async Task Estoque_insuficiente_retorna_409_e_nao_altera_nada()
    {
        var customer = await _api.CreateCustomerAsync();
        var withStock = await _api.CreateProductAsync(price: 100m, stock: 10);
        var scarce = await _api.CreateProductAsync(price: 100m, stock: 1);
        var order = await _api.CreateOrderAsync(customer.Id, (withStock.Id, 2), (scarce.Id, 2));
        var operatorClient = await _api.As(TestUser.Operator);

        var response = await operatorClient.PostAsync($"/api/orders/{order.Id}/confirm", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await ApiClient.ReadProblemAsync(response);
        Assert.Equal("AQ006", problem.Code);

        Assert.Equal("Pending", (await _api.GetOrderAsync(order.Id)).Status);
        Assert.Equal(10, (await _api.GetProductAsync(withStock.Id)).StockQuantity);
        Assert.Equal(1, (await _api.GetProductAsync(scarce.Id)).StockQuantity);
        Assert.Equal(0, await _api.ScalarAsync<int>(
            "SELECT count(*) FROM stock_movements WHERE order_id = $1", order.Id));
    }

    [Fact]
    public async Task Confirmar_duas_vezes_retorna_409_AQ002()
    {
        var customer = await _api.CreateCustomerAsync();
        var product = await _api.CreateProductAsync(price: 50m, stock: 5);
        var order = await _api.CreateOrderAsync(customer.Id, (product.Id, 1));
        var operatorClient = await _api.As(TestUser.Operator);
        await operatorClient.PostAsync($"/api/orders/{order.Id}/confirm", null);

        var response = await operatorClient.PostAsync($"/api/orders/{order.Id}/confirm", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("AQ002", (await ApiClient.ReadProblemAsync(response)).Code);
        Assert.Equal(4, (await _api.GetProductAsync(product.Id)).StockQuantity);
    }

    [Fact]
    public async Task Produto_inativado_depois_do_pedido_impede_a_confirmacao()
    {
        var customer = await _api.CreateCustomerAsync();
        var product = await _api.CreateProductAsync(price: 50m, stock: 5);
        var order = await _api.CreateOrderAsync(customer.Id, (product.Id, 1));
        var admin = await _api.As(TestUser.Admin);
        await admin.PostAsync($"/api/products/{product.Id}/deactivate", null);
        var operatorClient = await _api.As(TestUser.Operator);

        var response = await operatorClient.PostAsync($"/api/orders/{order.Id}/confirm", null);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("AQ005", (await ApiClient.ReadProblemAsync(response)).Code);
    }

    [Fact]
    public async Task Pedido_inexistente_retorna_404_AQ001()
    {
        var operatorClient = await _api.As(TestUser.Operator);

        var response = await operatorClient.PostAsync("/api/orders/999999999/confirm", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("AQ001", (await ApiClient.ReadProblemAsync(response)).Code);
    }
}
