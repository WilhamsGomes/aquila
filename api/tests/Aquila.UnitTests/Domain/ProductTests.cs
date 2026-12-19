using Aquila.Domain.Entities;
using Aquila.Domain.Exceptions;

namespace Aquila.UnitTests.Domain;

public class ProductTests
{
    [Theory]
    [InlineData(1, 2, true)]
    [InlineData(2, 2, true)]
    [InlineData(3, 2, false)]
    public void Estoque_critico_quando_saldo_menor_ou_igual_ao_minimo(int stock, int minStock, bool expected)
    {
        var product = new Product(1, "SKU-1", "Produto", 10m, stock, minStock);

        Assert.Equal(expected, product.IsStockCritical);
    }

    [Fact]
    public void Normaliza_sku_nome_e_preco()
    {
        var product = new Product(1, "  inf-001 ", "  Notebook ", 10.005m, 1, 0);

        Assert.Equal("INF-001", product.Sku);
        Assert.Equal("Notebook", product.Name);
        Assert.Equal(10.01m, product.Price);
    }

    [Theory]
    [InlineData(0, 1, 0)]
    [InlineData(-1, 1, 0)]
    [InlineData(10, -1, 0)]
    [InlineData(10, 1, -1)]
    public void Rejeita_preco_estoque_ou_minimo_invalidos(decimal price, int stock, int minStock)
    {
        Assert.Throws<DomainException>(() => new Product(1, "SKU-1", "Produto", price, stock, minStock));
    }
}
