namespace FolderSorting;

internal static class FolderPrefixer
{
    public static PrefixResult Apply(string targetFolder, string prefix)
    {
        if (string.IsNullOrWhiteSpace(targetFolder))
        {
            return PrefixResult.Fail("未收到目标文件夹路径。");
        }

        var fullPath = Path.GetFullPath(targetFolder.Trim('"'));
        if (!Directory.Exists(fullPath))
        {
            return PrefixResult.Fail($"目标文件夹不存在：{fullPath}");
        }

        var directory = new DirectoryInfo(fullPath);
        var parent = directory.Parent;
        if (parent is null)
        {
            return PrefixResult.Fail("不能重命名磁盘根目录。");
        }

        if (directory.Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return PrefixResult.Success(fullPath, fullPath, skipped: true);
        }

        var newPath = Path.Combine(parent.FullName, prefix + directory.Name);
        if (Directory.Exists(newPath) || File.Exists(newPath))
        {
            return PrefixResult.Fail($"目标名称已存在：{newPath}");
        }

        Directory.Move(fullPath, newPath);
        return PrefixResult.Success(fullPath, newPath, skipped: false);
    }
}

internal sealed record PrefixResult(bool IsSuccess, bool Skipped, string? OldPath, string? NewPath, string? Error)
{
    public static PrefixResult Success(string oldPath, string newPath, bool skipped) =>
        new(true, skipped, oldPath, newPath, null);

    public static PrefixResult Fail(string error) =>
        new(false, false, null, null, error);
}
