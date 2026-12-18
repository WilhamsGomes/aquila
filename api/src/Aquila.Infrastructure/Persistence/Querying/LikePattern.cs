namespace Aquila.Infrastructure.Persistence.Querying;

public static class LikePattern
{
    public static string Contains(string value) => $"%{Escape(value)}%";

    public static string StartsWith(string value) => $"{Escape(value)}%";

    private static string Escape(string value) => value
        .Replace(@"\", @"\\")
        .Replace("%", @"\%")
        .Replace("_", @"\_");
}
