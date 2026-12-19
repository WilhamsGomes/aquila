using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Aquila.IntegrationTests.Infrastructure;

namespace Aquila.IntegrationTests.Scenarios;

[Collection(ApiCollection.Name)]
public class AuthorizationTests(ApiFactory factory)
{
    private readonly ApiClient _api = new(factory);

    [Theory]
    [InlineData("/api/customers")]
    [InlineData("/api/orders")]
    [InlineData("/api/dashboard/summary")]
    public async Task Sem_token_retorna_401(string url)
    {
        var response = await _api.Anonymous().GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Health_check_e_publico_e_confere_o_banco()
    {
        var response = await _api.Anonymous().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Token_invalido_retorna_401()
    {
        var client = _api.Anonymous();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "token.invalido.assinatura");

        var response = await client.GetAsync("/api/customers");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("admin@aquila.local", "senha-errada")]
    [InlineData("inativo@aquila.local", "Inativo@123")]
    [InlineData("ninguem@aquila.local", "Qualquer@123")]
    public async Task Login_recusado_retorna_401(string email, string password)
    {
        var response = await _api.Anonymous().PostAsJsonAsync("/api/auth/login", new { email, password });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(TestUser.Operator, "POST", "/api/customers")]
    [InlineData(TestUser.Manager, "POST", "/api/customers")]
    [InlineData(TestUser.Operator, "POST", "/api/products")]
    [InlineData(TestUser.Manager, "PUT", "/api/products/1")]
    [InlineData(TestUser.Manager, "POST", "/api/products/1/deactivate")]
    [InlineData(TestUser.Manager, "POST", "/api/orders")]
    [InlineData(TestUser.Manager, "POST", "/api/orders/1005/confirm")]
    [InlineData(TestUser.Manager, "POST", "/api/orders/1005/cancel")]
    [InlineData(TestUser.Operator, "GET", "/api/dashboard/summary")]
    [InlineData(TestUser.Operator, "GET", "/api/dashboard/sales-by-order/export")]
    public async Task Perfil_sem_permissao_recebe_403(TestUser user, string method, string url)
    {
        var client = await _api.As(user);
        var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method != "GET")
            request.Content = JsonContent.Create(new { });

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData(TestUser.Admin, "/api/dashboard/summary")]
    [InlineData(TestUser.Manager, "/api/dashboard/summary")]
    [InlineData(TestUser.Operator, "/api/orders")]
    [InlineData(TestUser.Manager, "/api/orders")]
    [InlineData(TestUser.Manager, "/api/customers")]
    [InlineData(TestUser.Operator, "/api/products")]
    public async Task Perfil_com_permissao_recebe_200(TestUser user, string url)
    {
        var client = await _api.As(user);

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Pedido_negado_por_perfil_nao_altera_o_banco()
    {
        var manager = await _api.As(TestUser.Manager);
        var before = await _api.ScalarAsync<string>("SELECT status FROM orders WHERE id = 1005");

        await manager.PostAsync("/api/orders/1005/cancel", null);

        Assert.Equal(before, await _api.ScalarAsync<string>("SELECT status FROM orders WHERE id = 1005"));
    }
}
