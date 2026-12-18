using System.Reflection;

namespace Aquila.Infrastructure.Persistence;

public static class SqlScript
{
    public static string Read(string fileName)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = assembly.GetManifestResourceNames()
            .SingleOrDefault(n => n.EndsWith($".Persistence.Sql.{fileName}", StringComparison.Ordinal))
            ?? throw new InvalidOperationException($"Script SQL '{fileName}' não encontrado.");

        using var stream = assembly.GetManifestResourceStream(resourceName)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
