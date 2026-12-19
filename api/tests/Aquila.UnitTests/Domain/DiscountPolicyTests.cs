using Aquila.Domain.Services;
using static Aquila.UnitTests.Values;

namespace Aquila.UnitTests.Domain;

public class DiscountPolicyTests
{
    [Theory]
    [InlineData("0.00", "0")]
    [InlineData("499.99", "0")]
    [InlineData("500.00", "0.05")]
    [InlineData("500.01", "0.05")]
    [InlineData("999.99", "0.05")]
    [InlineData("1000.00", "0.10")]
    [InlineData("1000.01", "0.10")]
    public void GetRate_aplica_a_faixa_pelo_subtotal(string subtotal, string expectedRate)
    {
        Assert.Equal(D(expectedRate), DiscountPolicy.GetRate(D(subtotal)));
    }

    [Theory]
    [InlineData("0.00", "0.00", "0.00")]
    [InlineData("499.99", "0.00", "499.99")]
    [InlineData("500.00", "25.00", "475.00")]
    [InlineData("500.01", "25.00", "475.01")]
    [InlineData("999.99", "50.00", "949.99")]
    [InlineData("1000.00", "100.00", "900.00")]
    [InlineData("1000.01", "100.00", "900.01")]
    public void Limites_de_500_e_1000(string subtotal, string expectedDiscount, string expectedTotal)
    {
        var value = D(subtotal);

        Assert.Equal(D(expectedDiscount), DiscountPolicy.CalculateDiscount(value));
        Assert.Equal(D(expectedTotal), DiscountPolicy.CalculateTotal(value));
    }

    [Theory]
    [InlineData("500.10", "25.01", "475.09")]
    [InlineData("500.30", "25.02", "475.28")]
    [InlineData("1234.55", "123.46", "1111.09")]
    [InlineData("1000.05", "100.01", "900.04")]
    public void Arredonda_o_desconto_meio_centavo_para_cima(string subtotal, string expectedDiscount, string expectedTotal)
    {
        var value = D(subtotal);

        Assert.Equal(D(expectedDiscount), DiscountPolicy.CalculateDiscount(value));
        Assert.Equal(D(expectedTotal), DiscountPolicy.CalculateTotal(value));
    }

    [Theory]
    [InlineData("499.99")]
    [InlineData("500.10")]
    [InlineData("1234.55")]
    public void Desconto_mais_total_fecha_com_o_subtotal(string subtotal)
    {
        var value = D(subtotal);

        Assert.Equal(value, DiscountPolicy.CalculateDiscount(value) + DiscountPolicy.CalculateTotal(value));
    }
}
