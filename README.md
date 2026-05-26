# FolderSorting

Windows 文件夹右键分类工具。安装后，在文件夹右键菜单中显示“文件排序标记”，子菜单来自配置文件，点击子菜单会给选中的文件夹名称添加对应前缀。

## 一键安装和卸载

双击项目根目录的 `install.cmd`：

- 自动发布 `dist\FolderSorting.exe`
- 在安装目录 `dist` 下创建 `config.json`
- 写入当前用户注册表右键菜单

双击 `uninstall.cmd` 可移除右键菜单功能。安装目录中的程序、配置和日志文件会保留，便于后续调整配置后再次安装。

## 配置文件

配置文件放在安装目录：

```text
dist\config.json
```

如果手动移动 `FolderSorting.exe` 到其他目录并执行 `FolderSorting.exe install`，配置文件会放在该 exe 所在目录的 `config.json`。

默认配置：

```json
{
  "menuTitle": "文件排序标记",
  "categories": [
    {
      "name": "资料",
      "prefix": "[资料] "
    },
    {
      "name": "工作",
      "prefix": "[工作] "
    },
    {
      "name": "归档",
      "prefix": "[归档] "
    }
  ]
}
```

字段说明：

- `menuTitle`：右键一级菜单标题。
- `categories[].name`：子菜单名称。
- `categories[].prefix`：点击该子菜单时添加到文件夹名称前面的前缀。

修改配置后，再次运行 `install.cmd` 或 `dist\FolderSorting.exe install` 即可刷新右键子菜单。

## 命令行

```text
FolderSorting.exe install
FolderSorting.exe uninstall
FolderSorting.exe config
FolderSorting.exe apply --name "资料" --target "C:\path\folder"
FolderSorting.exe apply --prefix "[资料] " --target "C:\path\folder"
```

日志文件保存在安装目录：

```text
logs\FolderSorting.log
```
