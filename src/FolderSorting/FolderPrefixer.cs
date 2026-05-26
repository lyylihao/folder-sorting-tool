namespace FolderSorting;

internal static class FolderPrefixer
{
    public static PrefixResult Apply(string targetFolder, string prefix, IEnumerable<string> customPrefixes)
    {
        var prepareResult = PrepareTarget(targetFolder);
        if (!prepareResult.IsSuccess)
        {
            return prepareResult;
        }

        if (string.IsNullOrEmpty(prefix))
        {
            return PrefixResult.Fail("prefix 不能为空。");
        }

        var directory = new DirectoryInfo(prepareResult.OldPath!);
        var matchedPrefix = FindLeadingPrefix(directory.Name, customPrefixes.Append(prefix));
        if (string.Equals(matchedPrefix, prefix, StringComparison.OrdinalIgnoreCase))
        {
            return PrefixResult.Success(directory.FullName, directory.FullName, PrefixAction.AlreadyApplied);
        }

        var nameWithoutPrefix = matchedPrefix is null ? directory.Name : directory.Name[matchedPrefix.Length..];
        var action = matchedPrefix is null ? PrefixAction.Added : PrefixAction.Replaced;
        return Move(directory, prefix + nameWithoutPrefix, action);
    }

    public static PrefixResult Remove(string targetFolder, IEnumerable<string> customPrefixes)
    {
        var prepareResult = PrepareTarget(targetFolder);
        if (!prepareResult.IsSuccess)
        {
            return prepareResult;
        }

        var directory = new DirectoryInfo(prepareResult.OldPath!);
        var matchedPrefix = FindLeadingPrefix(directory.Name, customPrefixes);
        if (matchedPrefix is null)
        {
            return PrefixResult.Success(directory.FullName, directory.FullName, PrefixAction.NoPrefixFound);
        }

        var newName = directory.Name[matchedPrefix.Length..];
        if (string.IsNullOrWhiteSpace(newName))
        {
            return PrefixResult.Fail("删除前缀后文件夹名为空，已取消重命名。");
        }

        return Move(directory, newName, PrefixAction.Removed);
    }

    private static PrefixResult PrepareTarget(string targetFolder)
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
        if (directory.Parent is null)
        {
            return PrefixResult.Fail("不能重命名磁盘根目录。");
        }

        return PrefixResult.Success(fullPath, fullPath, PrefixAction.Prepared);
    }

    private static PrefixResult Move(DirectoryInfo directory, string newName, PrefixAction action)
    {
        var parent = directory.Parent;
        if (parent is null)
        {
            return PrefixResult.Fail("不能重命名磁盘根目录。");
        }

        var newPath = Path.Combine(parent.FullName, newName);
        if (Directory.Exists(newPath) || File.Exists(newPath))
        {
            return PrefixResult.Fail($"目标名称已存在：{newPath}");
        }

        Directory.Move(directory.FullName, newPath);
        return PrefixResult.Success(directory.FullName, newPath, action);
    }

    private static string? FindLeadingPrefix(string folderName, IEnumerable<string> customPrefixes)
    {
        return customPrefixes
            .Where(prefix => !string.IsNullOrEmpty(prefix))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(prefix => prefix.Length)
            .FirstOrDefault(prefix => folderName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }
}

internal enum PrefixAction
{
    Prepared,
    Added,
    Replaced,
    Removed,
    AlreadyApplied,
    NoPrefixFound
}

internal sealed record PrefixResult(bool IsSuccess, PrefixAction Action, string? OldPath, string? NewPath, string? Error)
{
    public bool Skipped => Action is PrefixAction.AlreadyApplied or PrefixAction.NoPrefixFound;

    public static PrefixResult Success(string oldPath, string newPath, PrefixAction action) =>
        new(true, action, oldPath, newPath, null);

    public static PrefixResult Fail(string error) =>
        new(false, PrefixAction.NoPrefixFound, null, null, error);
}
