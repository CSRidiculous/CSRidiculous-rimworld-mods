# 第三方内容与署名

本仓库中的部分模组是**他人作品的 1.7 移植 / 汉化版本**。上游作品在创意工坊公开发布，
但在其 `About.xml` 中未声明 `license` 字段。这里的处理方式：

- 保留原作者署名，并在 `About.xml`、README 中链回原页面；
- 不主张对上游代码、素材的任何权利；本仓库对这部分内容不施加 MIT 许可；
- 上游代码的著作权归原作者，本仓库只提供为 1.7 所作的必要改动。

| 本仓库的模组 | 上游作品 | 原作者 | 原页面 |
|---|---|---|---|
| BestApparelCN | BestApparel | Johnson1893, Relvl | https://steamcommunity.com/sharedfiles/filedetails/?id=2946961833 |
| RandomsGeneAssistantReupload | Random's Gene Assistant | RandomCoughdrop | https://steamcommunity.com/sharedfiles/filedetails/?id=2882497271 |

## 我们做了什么

- 把上游源码迁移到 1.7（Waylith 引擎 / .NET 10）重新编译：替换 Unity 的 DLL 引用为
  游戏自带的 `UnityStubs` 垫片，适配 1.7 改动过的方法签名，处理 .NET 10 下的 API 冲突。
- 补全简体中文词条（Keyed 与 DefInjected），界面文案全部汉化。
- 修复上游遗留的判定问题与用户体验问题，具体改动写在各自的 `CHANGELOG.md` 与 README 里。

## 关于美术资源

本仓库不含上游的贴图集与音效，但为了模组在游戏里能正常显示，保留了**两张上游的界面素材**：

| 文件 | 用途 | 来源 |
|---|---|---|
| `BestApparelCN/Textures/UI/Buttons/MainButtons/IconBetterApparel.png`（及同名 `.dds` 转换版） | 顶栏按钮图标 | BestApparel 原版 |
| `BestApparelCN/About/Preview.png` | 模组列表预览图 | BestApparel 原版 |

它们与创意工坊原版逐字节相同（`.dds` 是同一张图转出的游戏内格式）。如原作者要求，
这两个文件会一并移除，改用重新绘制的图标。

## 我们没做什么

- 没有把上游的贴图集、音效、工程文件或反编译产物放进本仓库。
- 没有修改上游的 `packageId` 去冒充原作者发布。

## 如果原作者希望下架

请开一个 issue 说明是哪个模组，我们会在确认后立即从本仓库移除对应目录，不做辩解。
