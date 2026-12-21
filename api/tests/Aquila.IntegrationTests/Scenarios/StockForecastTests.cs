using System.Net;
using System.Net.Http.Json;
using Aquila.IntegrationTests.Infrastructure;

namespace Aquila.IntegrationTests.Scenarios;

public record StockForecastItemResponse(long ProductId, int StockQuantity, long UnitsSold, decimal DailyDemand, decimal CoverageDays, DateOnly StockoutDate);

public record StockForecastResponse(DateOnly ReferenceDate, int WindowDays, int HorizonDays, IReadOnlyList<StockForecastItemResponse> Items);

[Collection(ApiCollection.Name)]
public class StockForecastTests(ApiFactory factory)
{
    private readonly ApiClient _api = new(factory);

    [Fact]
    public async Task Produto_vendido_na_janela_aparece_com_cobertura_e_data_de_ruptura()
    {
        var customer = await _api.CreateCustomerAsync();
        var product = await _api.CreateProductAsync(price: 50m, stock: 7);
        var order = await _api.CreateOrderAsync(customer.Id, (product.Id, 6));
        var operatorClient = await _api.As(TestUser.Operator);
        var confirm = await operatorClient.PostAsync($"/api/orders/{order.Id}/confirm", null);
        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);
        var manager = await _api.As(TestUser.Manager);

        var forecast = await manager.GetFromJsonAsync<StockForecastResponse>("/api/dashboard/stock-forecast?categoryId=1", ApiClient.Json);

        var item = Assert.Single(forecast!.Items, i => i.ProductId == product.Id);
        Assert.Equal(30, forecast.WindowDays);
        Assert.Equal(1, item.StockQuantity);
        Assert.Equal(6, item.UnitsSold);
        Assert.Equal(0.20m, item.DailyDemand);
        Assert.Equal(5.0m, item.CoverageDays);
        Assert.Equal(forecast.ReferenceDate.AddDays(5), item.StockoutDate);
    }

    [Fact]
    public async Task Produto_sem_venda_nao_entra_na_previsao()
    {
        var product = await _api.CreateProductAsync(price: 50m, stock: 0);
        var manager = await _api.As(TestUser.Manager);

        var forecast = await manager.GetFromJsonAsync<StockForecastResponse>("/api/dashboard/stock-forecast", ApiClient.Json);

        Assert.DoesNotContain(forecast!.Items, i => i.ProductId == product.Id);
    }

    [Fact]
    public async Task Horizonte_fora_do_limite_retorna_400()
    {
        var manager = await _api.As(TestUser.Manager);

        var response = await manager.GetAsync("/api/dashboard/stock-forecast?horizonDays=91");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Operador_nao_acessa_a_previsao()
    {
        var operatorClient = await _api.As(TestUser.Operator);

        var response = await operatorClient.GetAsync("/api/dashboard/stock-forecast");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
