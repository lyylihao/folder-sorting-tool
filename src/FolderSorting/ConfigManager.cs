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

        var changed = MigrateLegacyDefaults(config);
        changed = EnsureRemovePrefixConfig(config, json) || changed;
        if (changed)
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
        RemovePrefix = new RemovePrefixConfig
        {
            Enabled = true,
            Name = "删除前缀"
        },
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

    private static bool EnsureRemovePrefixConfig(FolderSortingConfig config, string json)
    {
        var changed = false;

        if (config.RemovePrefix is null)
        {
            config.RemovePrefix = new RemovePrefixConfig();
            changed = true;
        }

        return changed || !HasTopLevelProperty(json, "removePrefix");
    }

    private static bool HasTopLevelProperty(string json, string propertyName)
    {
        using var document = JsonDocument.Parse(json, new JsonDocumentOptions
        {
            AllowTrailingCommas = true,
            CommentHandling = JsonCommentHandling.Skip
        });

        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        return document.RootElement.EnumerateObject()
            .Any(property => string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase));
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

        if (config.RemovePrefix is null)
        {
            throw new InvalidOperationException("removePrefix 配置不能为空。");
        }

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

        if (config.RemovePrefix.Enabled)
        {
            if (string.IsNullOrWhiteSpace(config.RemovePrefix.Name))
            {
                throw new InvalidOperationException("removePrefix.name 不能为空。");
            }

            if (!names.Add(config.RemovePrefix.Name.Trim()))
            {
                throw new InvalidOperationException($"删除前缀菜单名称与分类名称重复：{config.RemovePrefix.Name}");
            }
        }
    }

    private static void EnsureInstallDirectory() => Directory.CreateDirectory(AppPaths.InstallDirectory);
}
