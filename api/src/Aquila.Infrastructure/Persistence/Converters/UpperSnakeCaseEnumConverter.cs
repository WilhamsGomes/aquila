using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Aquila.Infrastructure.Persistence.Converters;

public partial class UpperSnakeCaseEnumConverter<TEnum>()
    : ValueConverter<TEnum, string>(v => ToDatabase(v), v => FromDatabase(v))
    where TEnum : struct, Enum
{
    public static string ToDatabase(TEnum value) =>
        PascalCaseBoundary().Replace(value.ToString(), "_$1").ToUpperInvariant();

    public static TEnum FromDatabase(string value) =>
        Enum.Parse<TEnum>(value.Replace("_", string.Empty), ignoreCase: true);

    public static string AllowedValuesSql() =>
        string.Join(", ", Enum.GetValues<TEnum>().Select(v => $"'{ToDatabase(v)}'"));

    [GeneratedRegex("(?<!^)([A-Z])")]
    private static partial Regex PascalCaseBoundary();
}
