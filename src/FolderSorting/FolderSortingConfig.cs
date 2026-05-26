using System.Text.Json.Serialization;

namespace FolderSorting;

internal sealed class FolderSortingConfig
{
    [JsonPropertyName("menuTitle")]
    public string MenuTitle { get; set; } = "文件分类";

    [JsonPropertyName("categories")]
    public List<CategoryConfig> Categories { get; set; } = [];

    [JsonPropertyName("removePrefix")]
    public RemovePrefixConfig RemovePrefix { get; set; } = new();
}

internal sealed class CategoryConfig
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("prefix")]
    public string Prefix { get; set; } = string.Empty;
}

internal sealed class RemovePrefixConfig
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonPropertyName("name")]
    public string Name { get; set; } = "删除前缀";
}
