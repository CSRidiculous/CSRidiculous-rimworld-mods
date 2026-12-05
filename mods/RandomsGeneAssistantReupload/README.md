# Random's Gene Assistant Reupload — 基因助手（1.7 重编译 / 汉化）

- **packageId**：`CSR.RandomsGeneAssistantReupload`
- **作者**：RandomCoughdrop (原作者) / CSR (1.7 移植与汉化)
- **游戏版本**：1.7
- **原页面**：https://steamcommunity.com/sharedfiles/filedetails/?id=2882497271

## 说明

给基因列表和基因包商人加上颜色标记，一眼看出哪些基因已经提取过；再给基因装配机补上「弹出基因包」和「基因库」两个按钮。

红：还没提取。黄：提取过，但和别的基因挤在同一个基因包里。绿：已经有独立基因包。灰：已忽略。

本版基于 Random's Gene Assistant（RandomCoughdrop，创意工坊 2882497271）源码，做了两件事：

【1】1.7 原生重编译
    上游最后一个版本编译于 1.6（net472，引用 Unity 的 DLL）。1.7 换了 Waylith 引擎与 .NET 10，
    原版程序集虽然还能被垫片加载，但补丁已经对不上新版方法签名：
      · GeneUIUtility.DrawGeneBasics 的首参由 Verse.Gene 改成 Verse.GeneDef
        —— 签名不匹配会抛 ArgumentException，整个 HarmonyPatcher 静态构造函数中断，
           后面三个兼容补丁（Trade UI / Gene Ripper / Character Editor）一起失效。
      · .NET 10 已有 Enumerable.MinBy，Verse 的 MinBy 不再是扩展方法，调用点全部改写。
      · UnityEngine 的多套 DLL 在 1.7 已不存在，改用游戏自带的 UnityStubs 垫片。
    重编译后声明支持的版本为 1.7，不再出现「可能不受支持」的黄色警告。

【2】完整汉化
    全部界面文案抽成 Keyed 词条（38 条），提供简体中文与英文两套：
    两个 Gizmo、基因库窗口的标题与五个按钮、忽略/允许/显示过滤的全部菜单项、
    弹出结果提示、建筑信息栏的槽位占用、以及模组设置的每一项与说明。
    术语对齐原版：Genepack 基因包、Genebank 基因库、Xenogerm 异种胚芽、Archite 超凡基因。

⚠ 建议在模组列表里停用创意工坊原版，两者会给同一批界面打补丁、共用同名设置页，同时启用没有意义。

## 依赖

- Biotech (Ludeon.RimWorld.Biotech)
- Harmony (brrainz.harmony)

## 安装

把本文件夹整个复制到 `RimWorld\Mods\`，启动游戏后在模组列表勾选。

> 上游原版请先停用：两者 def 或补丁目标相同，同时启用会冲突。本仓库只提供编译后的程序集，不附源码：本模组基于上游代码改写，而上游未声明再分发许可，故源码不随本仓库发布。

## 更新记录

见 [CHANGELOG.md](CHANGELOG.md)。
