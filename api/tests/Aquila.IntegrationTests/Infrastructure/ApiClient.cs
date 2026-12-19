using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Npgsql;

namespace Aquila.IntegrationTests.Infrastructure;

public record LoginResponse(string AccessToken);

public record ProductResponse(long Id, string Sku, decimal Price, int StockQuantity);

public record CustomerResponse(long Id);

public record OrderItemResponse(long ProductId, int Quantity, decimal UnitPrice, decimal LineTotal);

public record OrderResponse(
    long Id,
    string Status,
    decimal Subtotal,
    decimal Discount,
    decimal Total,
    IReadOnlyList<OrderItemResponse> Items);

public record ProblemResponse(int Status, string? Title, string? Detail, string? Code);

public class ApiClient(ApiFactory factory)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public NpgsqlDataSource Database => factory.Database;

    public HttpClient Anonymous() => factory.CreateClient();

    public async Task<HttpClient> As(TestUser user)
    {
        var client = factory.CreateClient();
        var (email, password) = TestUsers.Credentials(user);

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>(Json);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.AccessToken);
        return client;
    }

    public async Task<ProductResponse> CreateProductAsync(decimal price, int stock)
    {
        var admin = await As(TestUser.Admin);
        var sku = $"TST-{Guid.NewGuid():N}"[..20].ToUpperInvariant();

        var response = await admin.PostAsJsonAsync("/api/products", new
        {
            categoryId = 1,
            sku,
            name = $"Produto de teste {sku}",
            price,
            stockQuantity = stock,
            minStock = 0
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ProductResponse>(Json))!;
    }

    public async Task<CustomerResponse> CreateCustomerAsync()
    {
        var admin = await As(TestUser.Admin);
        var document = Random.Shared.NextInt64(10_000_000_000, 99_999_999_999).ToString();

        var response = await admin.PostAsJsonAsync("/api/customers", new
        {
            name = $"Cliente de teste {document}",
            document,
            email = (string?)null,
            phone = (string?)null
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CustomerResponse>(Json))!;
    }

    public async Task<OrderResponse> CreateOrderAsync(long customerId, params (long ProductId, int Quantity)[] items)
    {
        var operatorClient = await As(TestUser.Operator);

        var response = await operatorClient.PostAsJsonAsync("/api/orders", new
        {
            customerId,
            items = items.Select(i => new { productId = i.ProductId, quantity = i.Quantity })
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<OrderResponse>(Json))!;
    }

    public async Task<OrderResponse> GetOrderAsync(long id)
    {
        var client = await As(TestUser.Operator);
        return (await client.GetFromJsonAsync<OrderResponse>($"/api/orders/{id}", Json))!;
    }

    public async Task<ProductResponse> GetProductAsync(long id)
    {
        var client = await As(TestUser.Operator);
        return (await client.GetFromJsonAsync<ProductResponse>($"/api/products/{id}", Json))!;
    }

    public async Task<T> ScalarAsync<T>(string sql, params object[] parameters)
    {
        await using var command = Database.CreateCommand(sql);
        foreach (var parameter in parameters)
            command.Parameters.Add(new NpgsqlParameter { Value = parameter });

        var result = await command.ExecuteScalarAsync();
        return (T)Convert.ChangeType(result!, typeof(T));
    }

    public static async Task<ProblemResponse> ReadProblemAsync(HttpResponseMessage response)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        return (await response.Content.ReadFromJsonAsync<ProblemResponse>(Json))!;
    }
}
