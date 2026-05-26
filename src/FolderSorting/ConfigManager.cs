using System.Text.Encodings.Web;
using System.Text.Json;

namespace FolderSorting;

internal static class ConfigManager
{
    private const string DefaultMenuTitle = "文件排序标记";
    private const string LegacyDefaultMenuTitle = "文件分类";

    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        AllowTrailingCommas = true,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip
    };

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true
    };

    public static FolderSortingConfig LoadOrCreate()
    {
        EnsureInstallDirectory();

        if (!File.Exists(AppPaths.ConfigFile))
        {
            var defaultConfig = CreateDefault();
            Save(defaultConfig);
            return defaultConfig;
        }

        var json = File.ReadAllText(AppPaths.ConfigFile);
        var config = JsonSerializer.Deserialize<FolderSortingConfig>(json, ReadOptions)
                     ?? throw new InvalidOperationException("配置文件为空或格式不正确。");

        if (MigrateLegacyDefaults(config))
        {
            Save(config);
        }

        Validate(config);
        return config;
    }

    public static void Save(FolderSortingConfig config)
    {
        EnsureInstallDirectory();
        Validate(config);
        var json = JsonSerializer.Serialize(config, WriteOptions);
        File.WriteAllText(AppPaths.ConfigFile, json);
    }

    public static FolderSortingConfig CreateDefault() => new()
    {
        MenuTitle = DefaultMenuTitle,
        Categories =
        [
            new CategoryConfig { Name = "资料", Prefix = "[资料] " },
            new CategoryConfig { Name = "工作", Prefix = "[工作] " },
            new CategoryConfig { Name = "归档", Prefix = "[归档] " }
        ]
    };

    private static bool MigrateLegacyDefaults(FolderSortingConfig config)
    {
        if (!string.Equals(config.MenuTitle?.Trim(), LegacyDefaultMenuTitle, StringComparison.Ordinal))
        {
            return false;
        }

        config.MenuTitle = DefaultMenuTitle;
        return true;
    }

    public static void Validate(FolderSortingConfig config)
    {
        if (string.IsNullOrWhiteSpace(config.MenuTitle))
        {
            throw new InvalidOperationException("menuTitle 不能为空。");
        }

        if (config.Categories.Count == 0)
        {
            throw new InvalidOperationException("categories 至少需要配置一项。");
        }

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var invalidChars = Path.GetInvalidFileNameChars();

        foreach (var category in config.Categories)
        {
            if (string.IsNullOrWhiteSpace(category.Name))
            {
                throw new InvalidOperationException("分类名称不能为空。");
            }

            if (!names.Add(category.Name.Trim()))
            {
                throw new InvalidOperationException($"分类名称重复：{category.Name}");
            }

            if (string.IsNullOrEmpty(category.Prefix))
            {
                throw new InvalidOperationException($"分类“{category.Name}”的 prefix 不能为空。");
            }

            if (category.Prefix.IndexOfAny(invalidChars) >= 0)
            {
                throw new InvalidOperationException($"分类“{category.Name}”的 prefix 包含 Windows 文件名非法字符。");
            }
        }
    }

    private static void EnsureInstallDirectory() => Directory.CreateDirectory(AppPaths.InstallDirectory);
}
