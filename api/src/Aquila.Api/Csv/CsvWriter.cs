using System.Globalization;
using System.Text;

namespace Aquila.Api.Csv;

public record CsvColumn<T>(string Header, Func<T, string> Value);

public static class CsvWriter
{
    private const char Separator = ';';
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly char[] FormulaPrefixes = ['=', '+', '-', '@', '\t', '\r'];

    public static byte[] Write<T>(IEnumerable<T> rows, IReadOnlyList<CsvColumn<T>> columns)
    {
        var builder = new StringBuilder();
        AppendLine(builder, columns.Select(c => c.Header));

        foreach (var row in rows)
            AppendLine(builder, columns.Select(c => c.Value(row)));

        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray();
    }

    public static string Text(string? value) =>
        string.IsNullOrEmpty(value) || !FormulaPrefixes.Contains(value[0]) ? value ?? "" : "'" + value;

    public static string Number(decimal value) => value.ToString("0.00", PtBr);

    public static string Integer(long value) => value.ToString(CultureInfo.InvariantCulture);

    public static string DateTime(DateTime value) => value.ToString("dd/MM/yyyy HH:mm", PtBr);

    private static void AppendLine(StringBuilder builder, IEnumerable<string> cells)
    {
        builder.AppendJoin(Separator, cells.Select(Escape));
        builder.Append("\r\n");
    }

    private static string Escape(string value) =>
        value.IndexOfAny([Separator, '"', '\n', '\r']) >= 0
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;
}
