using Aquila.Domain.Services;
using static Aquila.UnitTests.Values;

namespace Aquila.UnitTests.Domain;

public class MoneyTests
{
    [Theory]
    [InlineData("2.344", "2.34")]
    [InlineData("2.345", "2.35")]
    [InlineData("2.355", "2.36")]
    [InlineData("10.005", "10.01")]
    [InlineData("-2.345", "-2.35")]
    [InlineData("7.1", "7.10")]
    public void Arredonda_em_duas_casas_com_meio_para_longe_do_zero(string value, string expected)
    {
        Assert.Equal(D(expected), Money.Round(D(value)));
    }
}
