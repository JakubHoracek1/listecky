using System.IO;

namespace Listecky.Services;

public static class AppPaths
{
    /// <summary>
    /// Složka s daty a logy. Výchozí je %APPDATA%\Listecky, proměnnou prostředí
    /// LISTECKY_DATA_DIR ji lze přesměrovat (např. pro čistou ukázku do videa).
    /// </summary>
    public static string DataDirectory { get; } =
        Environment.GetEnvironmentVariable("LISTECKY_DATA_DIR") is { Length: > 0 } custom
            ? custom
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Listecky");

    public static string Database => Path.Combine(DataDirectory, "listecky.db");

    public static string LogFile => Path.Combine(DataDirectory, "logs", "listecky-.log");
}
