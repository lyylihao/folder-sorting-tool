namespace FolderSorting;

internal static class Program
{
    public static int Main(string[] args)
    {
        try
        {
            var commandLine = CommandLine.Parse(args);
            return commandLine.Command.ToLowerInvariant() switch
            {
                "install" => Install(),
                "uninstall" => Uninstall(),
                "apply" => Apply(commandLine),
                "remove" => Remove(commandLine),
                "config" => ShowConfig(),
                "help" or "-h" or "--help" => ShowHelp(),
                _ => Unknown(commandLine.Command)
            };
        }
        catch (Exception ex)
        {
            Logger.Error("Command failed.", ex);
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }

    private static int Install()
    {
        RegistryInstaller.Install();
        Console.WriteLine("文件排序标记右键菜单已安装。");
        Console.WriteLine($"安装目录：{AppPaths.InstallDirectory}");
        Console.WriteLine($"配置文件：{AppPaths.ConfigFile}");
        Console.WriteLine("修改配置后再次运行 install 可刷新子菜单。");
        return 0;
    }

    private static int Uninstall()
    {
        RegistryInstaller.Uninstall();
        Console.WriteLine("文件排序标记右键菜单已卸载。");
        Console.WriteLine($"安装目录文件保留在：{AppPaths.InstallDirectory}");
        return 0;
    }

    private static int Apply(CommandLine commandLine)
    {
        var target = commandLine.Get("target");
        var prefix = commandLine.Get("prefix");
        var name = commandLine.Get("name");
        IEnumerable<string> customPrefixes;

        if (string.IsNullOrEmpty(prefix))
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new InvalidOperationException("apply 需要 --name 或 --prefix 参数。");
            }

            var config = ConfigManager.LoadOrCreate();
            var category = config.Categories.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase))
                           ?? throw new InvalidOperationException($"未找到分类配置：{name}");
            prefix = category.Prefix;
            customPrefixes = config.Categories.Select(x => x.Prefix);
        }
        else
        {
            customPrefixes = [prefix];
        }

        var result = FolderPrefixer.Apply(target ?? string.Empty, prefix, customPrefixes);
        return WritePrefixResult(result);
    }

    private static int Remove(CommandLine commandLine)
    {
        var target = commandLine.Get("target");
        var config = ConfigManager.LoadOrCreate();
        var result = FolderPrefixer.Remove(target ?? string.Empty, config.Categories.Select(x => x.Prefix));
        return WritePrefixResult(result);
    }

    private static int WritePrefixResult(PrefixResult result)
    {
        if (!result.IsSuccess)
        {
            Logger.Error(result.Error ?? "Unknown prefix error.");
            Console.Error.WriteLine(result.Error);
            return 1;
        }

        var message = result.Action switch
        {
            PrefixAction.Added => $"已增加前缀：{result.OldPath} -> {result.NewPath}",
            PrefixAction.Replaced => $"已替换前缀：{result.OldPath} -> {result.NewPath}",
            PrefixAction.Removed => $"已删除前缀：{result.OldPath} -> {result.NewPath}",
            PrefixAction.AlreadyApplied => $"已跳过，文件夹已包含目标前缀：{result.OldPath}",
            PrefixAction.NoPrefixFound => $"已跳过，文件夹未包含自定义前缀：{result.OldPath}",
            _ => $"已处理：{result.OldPath}"
        };
        Logger.Info(message);
        Console.WriteLine(message);
        return 0;
    }

    private static int ShowConfig()
    {
        ConfigManager.LoadOrCreate();
        Console.WriteLine(AppPaths.ConfigFile);
        return 0;
    }

    private static int ShowHelp()
    {
        Console.WriteLine("""
        FolderSorting - Windows 文件夹右键排序标记工具

        用法：
          FolderSorting.exe install
          FolderSorting.exe uninstall
          FolderSorting.exe config
          FolderSorting.exe apply --name "资料" --target "C:\path\folder"
          FolderSorting.exe apply --prefix "[资料] " --target "C:\path\folder"
          FolderSorting.exe remove --target "C:\path\folder"

        配置文件：
          安装目录\config.json
        """);
        return 0;
    }

    private static int Unknown(string command)
    {
        Console.Error.WriteLine($"未知命令：{command}");
        ShowHelp();
        return 1;
    }
}
