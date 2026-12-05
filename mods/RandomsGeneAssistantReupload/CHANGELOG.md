# CHANGELOG

格式遵循语义化版本：MAJOR 破存档契约 ｜ MINOR 新功能 ｜ PATCH 修 bug / 适配新游戏 rev。

## v1.0.2 — 1.7.4982 rev1280

### 修复：贸易界面里基因包那一行没有颜色标注

- **没有基因库时不再「什么都不画」**
  上游遇到 `GenepackHolder` 类建筑数量为 0 就直接 return，交易界面等于完全不染色。
  现在按「全部未收集」着色（红），和实际信息一致。
- **Trade UI Revised 的目标解析加了两级回退**
  先按类型名找 `MyDrawTradableRow`，找不到再按「方法名 + (Rect, Tradeable, int, bool) 参数签名」
  扫全部类型。解析失败只记 Warning 并跳过，不再把异常抛回 `HarmonyPatcher` 的静态构造函数。
- **状态判定归一化**
  新增 `GeneCollectionStatus`：基因列表背景、原版交易行、Trade UI Revised 交易行三个绘制点
  共用同一份判定与配色，不再各写一遍（上游三处是复制粘贴，逻辑已经有细微出入）。
- **加缓存**：每个绘制帧最多重建一次「基因 → 状态」字典。
  原来交易列表每行每帧都要遍历全部基因库建筑。
- **可选补丁全部隔离**：Trade UI / Gene Ripper / Character Editor 三个 `HandlePatch`
  改为返回是否生效、内部判空、外层 try/catch，启动时打一条汇总日志。
  任何一个失效都不会再拖垮整组补丁（v1.0.0 修的就是这类连带失效）。

### 备注

- 「已收集」的判定仍是「基因库里存在只含该基因的基因包」，与上游口径一致；
  殖民地上没有基因库时全部显示红色是正常的。

## v1.0.1 — 1.7.4982 rev1280

### 变更

- 译名调整：分类词「源质」→「**超凡基因**」，仅中文词条，英文仍为 Archite。
  依据是原版 Biotech 的中文体系：`GeneCategoryDef Archite` = 超凡、
  `ArchiteCapsule` = 超凡胶囊、`ArchiteMetabolism` = 超凡代谢、研究项目 = 超凡遗传学。
  旧译「源质」是自造词，会和基因界面里原版 tooltip 对不上。

## v1.0.0 — 1.7.4982 rev1280

首个版本。基于上游 Random's Gene Assistant（RandomCoughdrop，创意工坊 2882497271）1.6 源码移植。

### 修复

- **1.7 补丁绑定失败**（主要功能全灭的根因）
  `GeneUIUtility.DrawGeneBasics` 首参由 `Verse.Gene` 改为 `Verse.GeneDef`。
  签名不匹配使 Harmony 抛 `ArgumentException`，`HarmonyPatcher` 静态构造函数中断，
  不仅基因背景染色失效，`PatchTradeUIRevisited` / `PatchGeneripperUI` /
  `PatchCharacterEditor` 三个 `HandlePatch` 也完全没执行。
- **Verse 的 `MinBy` 不再是扩展方法**
  .NET 10 的 `Enumerable.MinBy` 已存在，Ludeon 去掉了 Verse 版本的 `this`，
  上游 `dict.MinBy(kvp => kvp.Value)` 无法编译，改为 `System.Linq.Enumerable.Min(dict.Values)`。
  注意不能直接写 `.Min()`：`using UnityEngine;` 会让 `ColorExtension.Min(Color, Color)`
  抢占扩展方法解析。
- **`MethodInvoker` 名称歧义**
  .NET 10 新增 `System.Reflection.MethodInvoker`，与 `HarmonyLib.MethodInvoker` 撞名，显式限定。
- **编译目标迁移**
  `net472` → `net10.0`；移除 UnityEngine.* 与外部 `TradeUI.dll` 引用
  （`RimWorld.TradeUI` 本来就在 `Assembly-CSharp` 里）；Harmony 改引用创意工坊 1.7 的 `0Harmony.dll`。

### 新增

- **完整汉化**：38 条 Keyed 词条，简体中文 + 英文两套。
  覆盖两个 Gizmo、基因库窗口（标题 + 5 个按钮 + 全部菜单项）、弹出结果提示、
  建筑信息栏槽位占用、模组设置的全部选项与说明。
  术语对齐原版：Genepack 基因包 / Genebank 基因库 / Xenogerm 异种胚芽 / Archite 超凡基因。
- 独立 packageId `CSR.RandomsGeneAssistantReupload`，可与创意工坊原版共存于列表中（但建议停用原版）。

### 已知限制

- 可选兼容补丁仍按上游逻辑写：`hobtook.tradeui`、`danielwedemeyer.generipper`、
  `void.charactereditor` 三者未安装时对应 `HandlePatch` 自动跳过。
- 仅声明支持 1.7；未做 1.6 回退。
