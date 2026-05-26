using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace FolderSorting;

internal static class RegistryInstaller
{
    private const string MenuKey = @"Software\Classes\Directory\shell\FolderSorting";
    private const string HiddenLauncherFileName = "FolderSortingHidden.vbs";
    private const string HiddenLauncherScript = """
        If WScript.Arguments.Count = 0 Then
            WScript.Quit 1
        End If

        Dim command
        command = Quote(WScript.Arguments(0))

        Dim i
        For i = 1 To WScript.Arguments.Count - 1
            command = command & " " & Quote(WScript.Arguments(i))
        Next

        Dim shell
        Set shell = CreateObject("WScript.Shell")
        WScript.Quit shell.Run(command, 0, True)

        Function Quote(ByVal value)
            Dim result, i, c, backslashes
            result = Chr(34)
            backslashes = 0

            For i = 1 To Len(value)
                c = Mid(value, i, 1)
                If c = "\" Then
                    backslashes = backslashes + 1
                ElseIf c = Chr(34) Then
                    result = result & String(backslashes * 2 + 1, "\") & c
                    backslashes = 0
                Else
                    result = result & String(backslashes, "\") & c
                    backslashes = 0
                End If
            Next

            result = result & String(backslashes * 2, "\") & Chr(34)
            Quote = result
        End Function
        """;

    public static void Install()
    {
        var executablePath = GetExecutablePathForRegistry();
        var hiddenLauncherPath = EnsureHiddenLauncher();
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
            var command = BuildHiddenCommand(hiddenLauncherPath, executablePath, "apply", "--name", category.Name, "--target", "%1");
            CreateMenuItem(shellKey, executablePath, category.Name, i, command);
        }

        if (config.RemovePrefix.Enabled)
        {
            var command = BuildHiddenCommand(hiddenLauncherPath, executablePath, "remove", "--target", "%1");
            CreateMenuItem(shellKey, executablePath, config.RemovePrefix.Name, config.Categories.Count, command);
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

    private static string EnsureHiddenLauncher()
    {
        var hiddenLauncherPath = Path.Combine(AppPaths.InstallDirectory, HiddenLauncherFileName);
        File.WriteAllText(hiddenLauncherPath, HiddenLauncherScript, Encoding.ASCII);
        return hiddenLauncherPath;
    }

    private static string BuildHiddenCommand(string hiddenLauncherPath, string executablePath, params string[] arguments)
    {
        var builder = new StringBuilder("wscript.exe //B //Nologo ");
        builder.Append(QuoteArgument(hiddenLauncherPath));
        builder.Append(' ');
        builder.Append(QuoteArgument(executablePath));

        foreach (var argument in arguments)
        {
            builder.Append(' ');
            builder.Append(QuoteArgument(argument));
        }

        return builder.ToString();
    }

    private static string CreateRegistryItemKey(string name, int index)
    {
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(name)))[..8].ToLowerInvariant();
        return $"item{index + 1:00}_{hash}";
    }

    private static void CreateMenuItem(RegistryKey shellKey, string executablePath, string menuName, int index, string command)
    {
        using var itemKey = shellKey.CreateSubKey(CreateRegistryItemKey(menuName, index))
                            ?? throw new InvalidOperationException($"无法创建菜单项：{menuName}");
        itemKey.SetValue("MUIVerb", menuName);
        itemKey.SetValue("Icon", executablePath);

        using var commandKey = itemKey.CreateSubKey("command")
                              ?? throw new InvalidOperationException($"无法创建菜单命令：{menuName}");
        commandKey.SetValue(string.Empty, command);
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
