namespace FolderSorting;

internal static class AppPaths
{
    public static string InstallDirectory
    {
        get
        {
            var executable = CurrentExecutable;
            if (!string.IsNullOrWhiteSpace(executable))
            {
                return Path.GetDirectoryName(Path.GetFullPath(executable)) ?? AppContext.BaseDirectory;
            }

            return AppContext.BaseDirectory;
        }
    }

    public static string ConfigFile => Path.Combine(InstallDirectory, "config.json");

    public static string LogDirectory => Path.Combine(InstallDirectory, "logs");

    public static string LogFile => Path.Combine(LogDirectory, "FolderSorting.log");

    public static string? CurrentExecutable
    {
        get
        {
            var processPath = Environment.ProcessPath;
            if (!string.IsNullOrWhiteSpace(processPath) &&
                string.Equals(Path.GetExtension(processPath), ".exe", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(Path.GetFileName(processPath), "dotnet.exe", StringComparison.OrdinalIgnoreCase))
            {
                return processPath;
            }
            return null;
        }
    }
}
