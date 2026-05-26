using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace FolderSorting;

internal static class RegistryInstaller
{
    private const string MenuKey = @"Software\Classes\Directory\shell\FolderSorting";

    public static void Install()
    {
        var executablePath = GetExecutablePathForRegistry();
        var config = ConfigManager.LoadOrCreate();

        Registry.CurrentUser.DeleteSubKeyTree(MenuKey, throwOnMissingSubKey: false);

        using var menuKey = Registry.CurrentUser.CreateSubKey(MenuKey)
                            ?? throw new InvalidOperationException("无法创建右键菜单注册表项。");
        menuKey.SetValue("MUIVerb", config.MenuTitle);
        menuKey.SetValue("Icon", executablePath);
        menuKey.SetValue("SubCommands", string.Empty);
        menuKey.SetValue("Position", "Top");

        using var shellKey = menuKey.CreateSubKey("shell")
                             ?? throw new InvalidOperationException("无法创建右键子菜单注册表项。");

        for (var i = 0; i < config.Categories.Count; i++)
        {
            var category = config.Categories[i];
            using var categoryKey = shellKey.CreateSubKey(CreateRegistryItemKey(category.Name, i))
                                    ?? throw new InvalidOperationException($"无法创建分类菜单项：{category.Name}");
            categoryKey.SetValue("MUIVerb", category.Name);
            categoryKey.SetValue("Icon", executablePath);

            using var commandKey = categoryKey.CreateSubKey("command")
                                  ?? throw new InvalidOperationException($"无法创建分类命令：{category.Name}");

            var command = $"{QuoteArgument(executablePath)} apply --name {QuoteArgument(category.Name)} --target \"%1\"";
            commandKey.SetValue(string.Empty, command);
        }

        ShellNotifier.NotifyAssociationChanged();
        Logger.Info($"Installed context menu from {AppPaths.InstallDirectory} with {config.Categories.Count} categories.");
    }

    public static void Uninstall()
    {
        Registry.CurrentUser.DeleteSubKeyTree(MenuKey, throwOnMissingSubKey: false);
        ShellNotifier.NotifyAssociationChanged();
        Logger.Info("Uninstalled context menu.");
    }

    private static string GetExecutablePathForRegistry()
    {
        var executable = AppPaths.CurrentExecutable;
        if (string.IsNullOrWhiteSpace(executable) || !File.Exists(executable))
        {
            throw new InvalidOperationException("无法定位当前程序文件。");
        }

        if (!string.Equals(Path.GetExtension(executable), ".exe", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("请先生成 exe，再使用 FolderSorting.exe install 安装右键菜单。");
        }

        return Path.GetFullPath(executable);
    }

    private static string CreateRegistryItemKey(string name, int index)
    {
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(name)))[..8].ToLowerInvariant();
        return $"item{index + 1:00}_{hash}";
    }

    private static string QuoteArgument(string value)
    {
        if (value.Length == 0)
        {
            return "\"\"";
        }

        var builder = new StringBuilder();
        builder.Append('"');

        var backslashes = 0;
        foreach (var c in value)
        {
            if (c == '\\')
            {
                backslashes++;
                continue;
            }

            if (c == '"')
            {
                builder.Append('\\', backslashes * 2 + 1);
                builder.Append(c);
                backslashes = 0;
                continue;
            }

            builder.Append('\\', backslashes);
            backslashes = 0;
            builder.Append(c);
        }

        builder.Append('\\', backslashes * 2);
        builder.Append('"');
        return builder.ToString();
    }
}
