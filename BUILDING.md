# 自己编译

这些都是 SDK-style 的 `net10.0` 工程，用 .NET 10 SDK 直接 `dotnet build` 即可。

## 前置

1. **.NET 10 SDK**（`dotnet --version` 应显示 10.x）。
2. **RimWorld 1.7** 安装目录 —— 1.7 起参考程序集就在游戏根目录
   （`Assembly-CSharp.dll`、`UnityStubs.dll`、`Waylith.dll`），没有 `Managed` 文件夹了。
3. 需要打 Harmony 补丁的工程还要 **Harmony** 模组（创意工坊 2009463077）已订阅。

## 设置两个路径

本仓库的 `Directory.Build.props` 从环境变量读路径，没有写死任何人的机器：

```powershell
# RimWorld 安装目录（含 Assembly-CSharp.dll 的那一层）
$env:RIMWORLD_DIR = "<你的 RimWorld 安装目录>"

# 创意工坊 294100 的根目录（第三方程序集从这里的 <id>\<版本>\Assemblies 取）
$env:RIMWORLD_WORKSHOP_DIR = "<你的 steamapps\workshop\content\294100>"
```

## 编译

```powershell
# 单个模组
dotnet build mods/QualityFinisher/Source/QualityFinisher.csproj -c Release

# 全部（PowerShell 7）
Get-ChildItem mods/*/Source/*.csproj | ForEach-Object { dotnet build $_ -c Release }
```

产物直接落到该模组的 `Assemblies/`（`AppendTargetFrameworkToOutputPath=false`，
不会多套一层 `net10.0` 目录）。

## 哪些模组带源码

| 模组 | 源码 |
|---|---|
| Quality Finisher、Royal Permit Points、VOEPowerGridCapacityFix、SprayTransferForWolfeinRace、Hello RimWorld | 含 `Source/` |
| BestApparel CN、Random's Gene Assistant Reupload | **不含**，只提供编译好的程序集 |
| Facility Range 16 | 纯 XML 补丁，没有工程 |

后两个是移植 / 汉化作品，建立在原作者代码之上，而上游没有声明再分发许可，
所以源码不随本仓库发布。给这两个模组提修改建议时请附 patch 或说明，
不要期待仓库里有对应文件。Facility Range 16 直接改 `Patches/` 下的 XML 即可。

## 需要第三方程序集的模组

| 模组 | 额外需要 |
|---|---|
| SprayTransferForWolfeinRace | Ancot Library（2988801276）、Wolfein Race（3473140562） |
| VOEPowerGridCapacityFix | VEF Core（2023507013，提供 `Outposts.dll`）、VOE Power Grid（2915686437） |

这两个上游模组只标到 1.6，1.7 下游戏会回退加载它们的 1.6 程序集，工程里的 `HintPath`
因此指向 `1.6` 目录。装了才能编译，没装会报找不到类型。

## 不要引用任何 Unity 的 DLL

1.7 已经没有 Unity 的托管程序集了。`using UnityEngine;` 照写，但类型由 `UnityStubs.dll` 提供 ——
这是 Ludeon 给的垫片，不是真的 Unity。
