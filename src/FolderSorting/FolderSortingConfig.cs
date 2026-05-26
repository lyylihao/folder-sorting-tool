using System.Text.Json.Serialization;

namespace FolderSorting;

internal sealed class FolderSortingConfig
{
    [JsonPropertyName("menuTitle")]
    public string MenuTitle { get; set; } = "文件分类";

    [JsonPropertyName("categories")]
    public List<CategoryConfig> Categories { get; set; } = [];
}

internal sealed class CategoryConfig
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("prefix")]
    public string Prefix { get; set; } = string.Empty;
}
