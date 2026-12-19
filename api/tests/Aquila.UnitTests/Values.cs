using System.Globalization;

namespace Aquila.UnitTests;

internal static class Values
{
    public static decimal D(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);
}
