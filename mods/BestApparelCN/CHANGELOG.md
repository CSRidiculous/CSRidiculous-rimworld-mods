# Changelog — BestApparel CN

上游：BestApparel（Johnson1893 / Relvl，Steam id 2946961833）。
本仓库版本是**本地分叉**，不复用上游 packageId，两者不能同时启用。

---

## v1.0.1 — 1.7.4982 rev1280（本地发布）

### 修复：冲突判定必须按「这个殖民者的身体」算，不能按人类

**现象**：沃芬族可以同时穿「矩阵耳机 + 原型机械信号激励器」，
人类能穿矩阵耳机但穿不上激励器；旧版（含 v1.0.0）按人类体型一刀切，两边都算错。

**根因**（数据层，不是代码层）：

| 部位 | Human 体型的组 | Wolfein 体型的组 |
|---|---|---|
| Skull | `UpperHead, Eyes, FullHead` | `UpperHead, FullHead` |
| Brain | `UpperHead, Eyes, FullHead` | `UpperHead, FullHead` |
| Eye | `FullHead, Eyes` | `FullHead, Eyes` |

- 人类：`Eyes` 的干扰组展开后含 `UpperHead` → 与矩阵耳机(`UpperHead`)冲突。
- 沃芬：`Eyes` 只由眼球贡献，干扰组 = `{FullHead, Eyes}` → 与 `UpperHead` 不相交 → 可共存。

**改动**：
- 冲突判定回到原版 `ApparelUtility.CanWearTogether`，但第三个参数用
  `pawn.RaceProps.body`，不再写死 `BodyDefOf.Human`。
- 候选过滤改用 `HasPartsToWear` + `ApparelProperties.PawnCanWear`，
  性别、发育阶段、部位缺失等原版条件一并生效。
- 标题栏显示当前判定对象；未载入殖民者时标黄提示「按人类判定」。
- v1.0.0 引入的「槽位模型」降级为**纯展示**用途（左侧网格定位），不再参与冲突判定。

### 新增：种族切换（主窗口 + 试衣间）
- 主窗口右上角新增「种族：XXX」按钮，试衣间底部同样有一个。
  选项 = 人类 + 所有 `intelligence = Humanlike` 的种族（沃芬、黑科机械体等），按体型去重。
- 选择结果写入配置（`RaceBody`），随存档保存。
- 排序、筛选、可穿判定全部以该种族的 `BodyDef` 为准；
  试衣间载入殖民者后以该殖民者为准，未载入时用这里选的种族。
- 切种族后自动 `Prune` 掉已不存在的部位组筛选（否则表格会莫名变空）。

### 修复：筛选的部位组列表
- 原来按「全部 def 声明的并集」收集，会混入当前体型根本没有部位的组
  （例如 `HeadAttackTool`、异族私有组）。
- 现在改为：**当前体型真实存在的组 ∧ 至少一件装备声明过**。
- 服装层同样收窄到「在该体型上穿得上的装备」用到的层。
- 顺带澄清：列表里的「额部」是 `UpperHead` 的官方译名（上半头：头/颅骨/脑/双耳），
  不是笔误，也不是新造的部位。

### 排除「实际不穿装备」的特殊单位（黑科 · 枭 / BSA_D）
- 枭是 `ToolUser`、也有 `Body_BSA_A`，原版照样给她建 `Pawn_ApparelTracker`，
  所以只看「有没有服装栏」是筛不掉她的。
- 但她的渲染树 `PawnRenderTreeDef_BSA_D` 里没有 `ApparelBody` / `ApparelHead` 节点
  （`DefaultApparel` 只是她自带外观的贴图路径），穿了也不会显示；且不在任何服装白名单里。
- 种族列表因此增加一道判断：非类人种族的渲染树里必须存在服装节点，否则不列出。

### 修复：种族下拉里混进尸体与重复项
**现象**：列表里出现「人类尸体」「异常沃芬尸体」，同一个人形种族最多占 3 行；另外还有两行完全一样的「人类」。

**根因**：
```csharp
// RimWorld/ThingDefGenerator_Corpses.cs:203
thingDef.race = pawnDef.race;   // 尸体 def 直接复用本体那一份 RaceProperties
```
尸体 ThingDef 的 `race` 与本体是**同一个对象**，`body` / `ToolUser` / `renderTree` 全相同，
此前所有「这具身体能不能穿衣服」的检查对尸体一律通过。Anomaly 还会给每个种族再生成一份
`UnnaturalCorpse`（异常尸体），于是最多 3 行。

**改动**：
- `Build()` 最前面按 `def.category != ThingCategory.Pawn || def.IsCorpse` 剔除尸体
  （`IsCorpse` 已覆盖 `UnnaturalCorpse`）。
- 同一 (label, BodyDef) 只保留一条，去掉重复的「人类」。
- 两处下拉写配置改用 `Race.defName`（此前仍写 `Body.defName`，共用体型的变体选完会回落）。

### 修复：黑科机械体只能穿挂 `MechEquipmentExtension` 的装备
**现象**：黑科机械体（BSA_A/B/C）实际只穿得上黑科那套服装，普通衣物穿不上。

**根因**：它们不走原版右键穿戴，而是 `CompMechEquipper` 组件提供的「穿戴装备」指令：
```csharp
// BlackScience.CompMechEquipper
static bool IsAllowedByExtension(ThingDef mechDef, ThingDef equipmentDef)
    => equipmentDef.GetModExtension<MechEquipmentExtension>()?.Allows(mechDef) ?? false;
```
没有该扩展的装备一律 false；扩展里的 `allowAllMechs` / `allowedMechs` 决定那些「例外」。
原版 `Wear()` 只挡 `ModExtension_ApparelRaceRestriction`，所以只查白名单会漏掉这一层。

**改动**：`RaceRestriction` 增加反向规则 —— 种族身上带 `*MechEquipper` 组件时，
装备必须挂 `MechEquipment` 扩展，且 `Allows(该种族)` 为真，否则判为穿不上。

### 排除「装备不在服装系统里」的种族（沃芙尔原型机 / GFI 扩展）
**现象**：下拉里有「沃芙尔原型机」（`Wolfein_Mechanoid_A`），点开却是一整套原版服装，
这个族根本不该有服装可比。

**原因**：它的装备走 `CompProperties_LoadOutSlots` / `ChipSlots` / `WeaponSwappable`
这组自定义槽位，配件与芯片实际是 hediff，压根不进 `apparel` 表；
整族没有一件服装是为它设计的。但它的 `Pawn_ApparelTracker` 仍然存在
（`ToolUser` 就有），渲染树里也有 `ApparelBody` / `ApparelHead` 节点，
所以此前那几道「能不能穿 / 画不画得出来」的检查全部通过。

**改动**：两条判据同时成立才排除 ——
- **A. 自带装备槽**：非类人种族的 `comps` 里出现
  `*LoadOut*` / `*WeaponSwappable*` / `*ChipSlot*` 组件。
- **B. 没有任何装备点名过它**：扫描所有装备 def 的 ModExtension 里
  每个 `IEnumerable<ThingDef>` 字段，元素是种族 def 即算「点名」；
  名字带 `black` 的黑名单不计。没有点名 = 没有一件服装是为它做的。
- A ∧ B 才排除。只要它有专属服装（黑科的 `whitelist` / `allowedMechs` 就是），
  哪怕同时带配件槽也照常保留 —— 这是防止误伤的关键。
- 兜底：`ForceInclude` / `ForceExclude` 两张 defName 表（默认空），
  自动规则判断不了时点名覆盖，不用改代码逻辑。
- 启动时打一行日志列出被排除的种族，方便核对规则命中情况。

### 兼容非 HAR 的「种族专属装备」（Black Science 黑科机械体）
**现象**：种族下拉里根本没有黑科机械体，它的装备也无法按种族筛选。

**原因有两层**：
1. 纳入条件写的是 `Humanlike`，而黑科是 `intelligence = ToolUser`。
   但原版 `PawnComponentsUtility` 是按 `ToolUser` 创建 `Pawn_ApparelTracker` 的 ——
   能穿衣服的门槛本来就是 ToolUser，不是 Humanlike。
2. 黑科的穿戴限制既不是原版也不是 HAR，而是装备 def 上的
   `BlackScience.ModExtension_ApparelRaceRestriction { whitelist, blacklist }`。

**改动**：
- 种族列表条件改为 `ToolUser`；非类人种族再加一条「身体上真的存在装备盖得到的部位组」，
  这样原版镰刀机兵/蜈蚣这类没有对应部位组的机械族不会涌进下拉。
- 种族限制判定增加 ModExtension 分支：识别类型名同时含 `Apparel` 与 `Restriction` 的扩展，
  按 `blacklist` 命中即否 / `whitelist` 非空则必须在其中 / 否则放行的规则判断。
- 试衣间的殖民者列表过滤掉 `apparel == null` 的单位。

### 修复：种族选择器按种族而不是按体型去重
- 两个种族共用同一个 `BodyDef` 时，旧实现只保留先遍历到的那个，
  而它们的 HAR 穿戴白名单是各自独立的 → 第二个族永远选不到、专属件也筛不对。
- 现在以种族 `ThingDef` 为键，配置存种族 defName；旧配置里存的体型名仍兼容。

### 修复：种族专属装备没被筛掉
**现象**：选「人类」时，表格里仍列出「沃芬族原型机械信号激励器」，但人类在游戏里根本穿不上。

**根因**（HAR 的实现，反编译 `AlienRace.dll` 确认）：

```csharp
// AlienRace.RaceRestrictionSettings.CanWear(apparel, race)
if (apparelRestricted.Contains(apparel) || race.onlyUseRaceRestrictedApparel)
    flag = race.whiteApparelList.Contains(apparel);
```

`apparelRestricted` 由各种族的 `raceRestriction.apparelList` 汇总而来。
装备一旦进了这个集合，就**只有白名单里的种族**能穿；
原版人类不是 `ThingDef_AlienRace`，解析出的限制为 null，直接判 false。
所以这不是部位问题，也不是层问题，是 HAR 的种族白名单问题。

**改动**：
- 新增 `RaceRestriction`：反射调用 HAR 的 `CanWear(ThingDef, ThingDef)`，
  没装 HAR 时自动跳过（不产生硬依赖），结果按 (装备, 种族) 缓存。
- `RaceBodies.Option` 现在同时携带 `BodyDef` 与种族 `ThingDef`。
- 主表筛选与试衣间候选都先过这一关；另加「该体型上没有任何对应部位」的兜底过滤。

### 修复：主按钮仍未汉化
- `DefInjected` 目录名写错：自定义类型才需要 `命名空间.类型名`，
  `MainButtonDef` 是原版类型，目录必须是 `MainButtonDef`。
  原来放在 `BestApparel.MainButtonDef/` 下，游戏直接忽略，所以按钮还显示
  「Best Apparel / Open things comparsion tools」。

---

## v1.0.0 — 2026-10-19

首个本地版本。目标 RimWorld **1.7.4981 rev136**（Waylith / .NET 10）。

### 移植
- 源码取自上游 `Relvl/Rimworld_BestApparel` master（1.6 分支状态），
  改为 SDK-style `net10.0` 工程，直接引用游戏根目录的
  `Assembly-CSharp.dll` / `UnityStubs.dll` / `Waylith.dll`。
- 程序集名 `BestApparelCN`，命名空间仍是 `BestApparel`（Defs 里按类型名反射引用）。
- 去掉 Combat Extended / SurvivalToolsLight 兼容层（需要对应 mod 的程序集，本版不编译）。
- `About.xml` 声明 1.7，不再出现「可能不受支持」的黄色警告。

### 新增：完全简体中文
- `Languages/ChineseSimplified/Keyed/LanguageData.xml`、`NonCached.xml`：全部界面词条。
- `DefInjected`：主按钮、页签（服装/远程武器/近战武器/材料）、工具栏按钮。
- 源码里原本硬编码的英文串改为翻译键：
  预设菜单「保存当前配置…」「覆盖/删除预设」确认框、mod 设置分类名。

### 修复：部位筛选漏判（用户报的第 1 个问题）
**现象**：勾选「头部」并禁用「眼部」时，防毒面具这类盖住眼睛的装备仍然显示。

**原因**：`ThingContainerApparel.CheckForFilters` 直接拿 `def.apparel.bodyPartGroups`
比对。原版的覆盖判定是按**部位**算的，一个部位可以同时属于多个组
（人类的眼睛同时属于 `FullHead` 与 `Eyes`）。只声明 `FullHead` 的全脸装备
实际盖住了双眼，但声明列表里没有 `Eyes`，于是筛不到。

**修复**：按「这件装备实际覆盖到的部位组」展开后再比对
（`ThingContainerApparel.GetCoveredGroups`，按 def 缓存）。
副作用是正向也修好了：勾选「眼部」时全脸装备会正确出现。

### 修复：同层不同部位的头部装备被误判冲突（用户报的第 2 个问题）
**现象**：遮住左右眼的眼罩与只盖口鼻的面罩，同属头部层，可以同时穿，
但「试衣间（配装）」判定为冲突。

**原因**：冲突判定交给 `ApparelUtility.CanWearTogether`，它把「部位组」展开成
「这些组内所有部位所属的全部组」。只要一件装备声明了 `FullHead`，
它的干扰组里就会出现 `Eyes` / `Mouth` / `Teeth`，
于是任何声明 `Eyes` 的头戴装备都与之冲突——与两者真正重叠的部位无关。

**修复**：冲突判定改为**槽位占用**模型：

- 槽位 = `(ApparelLayerDef, BodyPartGroupDef)`；
- 一件装备占用它 `<layers> × <bodyPartGroups>` 声明的每个格子；
- 只有**同一层**且**占用同一部位组**才冲突。

眼罩 `(Overhead, Eyes)` 与面罩 `(Overhead, Mouth)` 是不同格子 → 可共存；
两件都占 `(Overhead, FullHead)` 的才会互相顶掉。判定结果与界面上的格子一致。

### 修复：其他同源问题
- **写死人类体型**：所有冲突判定原为 `BodyDefOf.Human`，外星种族 / 自定义
  `BodyDef` 的判定会错。现在用当前载入的殖民者体型，「清空全部」时回到人类体型。
- **该体型上不存在的部位组不再产生槽位**，避免种族私有组凭空造出格子。
- **部位缺失**（`HasPartsToWear` 为假）的装备不再出现在候选里。
- **按部位清除**原本会把该部位所有层的装备一起删掉，现在按槽位归属判定，
  并且左侧面板按层分行、空格子标「空闲」，能看出哪一层还空着。
- 冲突项提示会列出**将被替换掉的具体装备名**，而不是只给一句「会替换别的」。
- 左侧部位行顺序按身体结构排（原先遍历 `HashSet`，顺序随机）。
