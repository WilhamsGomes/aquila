using Aquila.Domain.Entities;
using Aquila.Domain.Enums;
using Aquila.Domain.Exceptions;
using static Aquila.UnitTests.Values;

namespace Aquila.UnitTests.Domain;

public class OrderTests
{
    private static Customer ActiveCustomer() => new("Cliente Teste", "12345678901", null, null);

    private static Product NewProduct(decimal price = 100m, int stock = 10) =>
        new(1, "tst-001", "Produto Teste", price, stock, 2);

    [Fact]
    public void Novo_pedido_nasce_pendente_e_sem_itens()
    {
        var order = new Order(ActiveCustomer(), userId: 1);

        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Empty(order.Items);
        Assert.Equal(0m, order.Total);
    }

    [Theory]
    [InlineData(4, "400.00", "0.00", "400.00")]
    [InlineData(5, "500.00", "25.00", "475.00")]
    [InlineData(10, "1000.00", "100.00", "900.00")]
    public void Totais_aplicam_a_faixa_de_desconto(int quantity, string subtotal, string discount, string total)
    {
        var order = new Order(ActiveCustomer(), 1);

        order.AddItem(NewProduct(), quantity);

        Assert.Equal(D(subtotal), order.Subtotal);
        Assert.Equal(D(discount), order.Discount);
        Assert.Equal(D(total), order.Total);
    }

    [Fact]
    public void Total_da_linha_e_arredondado_em_centavos()
    {
        var order = new Order(ActiveCustomer(), 1);

        order.AddItem(NewProduct(price: 33.33m), 3);

        Assert.Equal(99.99m, order.Items.Single().LineTotal);
    }

    [Fact]
    public void Mesmo_produto_adicionado_duas_vezes_vira_um_item()
    {
        var order = new Order(ActiveCustomer(), 1);
        var product = NewProduct();

        order.AddItem(product, 3);
        order.AddItem(product, 2);

        var item = Assert.Single(order.Items);
        Assert.Equal(5, item.Quantity);
        Assert.Equal(25m, order.Discount);
    }

    [Fact]
    public void Alterar_quantidade_recalcula_o_desconto()
    {
        var order = new Order(ActiveCustomer(), 1);
        var product = NewProduct();
        order.AddItem(product, 10);

        order.ChangeItemQuantity(product.Id, 4);

        Assert.Equal(400m, order.Subtotal);
        Assert.Equal(0m, order.Discount);
    }

    [Fact]
    public void Item_guarda_o_preco_do_momento_da_venda()
    {
        var order = new Order(ActiveCustomer(), 1);
        var product = NewProduct(price: 100m);
        order.AddItem(product, 1);

        product.Update(1, "TST-001", "Produto Teste", 150m, 2);

        Assert.Equal(100m, order.Items.Single().UnitPrice);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Quantidade_deve_ser_positiva(int quantity)
    {
        var order = new Order(ActiveCustomer(), 1);

        Assert.Throws<DomainException>(() => order.AddItem(NewProduct(), quantity));
    }

    [Fact]
    public void Nao_aceita_produto_inativo()
    {
        var order = new Order(ActiveCustomer(), 1);
        var product = NewProduct();
        product.Deactivate();

        Assert.Throws<DomainException>(() => order.AddItem(product, 1));
    }

    [Fact]
    public void Nao_aceita_cliente_inativo()
    {
        var customer = ActiveCustomer();
        customer.Deactivate();

        Assert.Throws<DomainException>(() => new Order(customer, 1));
    }

    [Fact]
    public void Pedido_sem_itens_nao_pode_ser_confirmado()
    {
        var order = new Order(ActiveCustomer(), 1);
        var product = NewProduct();
        order.AddItem(product, 1);
        order.RemoveItem(product.Id);

        Assert.Throws<DomainException>(order.EnsureCanConfirm);
    }
}
