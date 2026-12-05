# CSR 的 RimWorld 模组

RimWorld **1.7**（Waylith 引擎 / .NET 10）用的模组合集。作者：CSR。

**每个 `mods/<模组名>/` 都是一个完整可用的模组** —— 整个文件夹拷进 `RimWorld\Mods\` 就能在游戏里勾选。

共 8 个模组：

| 模组 | packageId | 依赖 | 一句话 |
|---|---|---|---|
| [Quality Finisher](mods/QualityFinisher) | CSR.QualityFinisher | Harmony (brrainz.harmony) | 让有品质的建筑由你指定的那个小人完成最后一锤，并可拒绝不合格的成品。 |
| [Royal Permit Points](mods/RoyalPermitPoints) | CSR.RoyalPermitPoints | Royalty (Ludeon.RimWorld.Royalty) | 让皇家头衔授予的「许可点数」与该头衔实际解锁的许可数量对齐。 |
| [Facility Range 16](mods/FacilityRange16) | CSR.FacilityRange16 |  | 把所有「设施连接（facility linking）」的距离统一改成 16 格。 |
| [VOE Power Grid - Capacity Fix](mods/VOEPowerGridCapacityFix) | CSR.VOEPowerGridCapacityFix | Harmony (brrainz.harmony), Vanilla Expanded Framework (OskarPotocki.VanillaFactionsExpanded.Core), Vanilla Outposts Expanded (vanillaexpanded.outposts), Vanilla Outposts Expanded: Power Grid (MrHydralisk.VOEPowerGrid) | 修正 Vanilla Outposts Expanded: Power Grid（发电据点）的建筑容量判定：读档不再误判超载，且不再自动关停... |
| [Spray Transfer for Wolfein Race](mods/SprayTransferForWolfeinRace) | CSR.SprayTransferForWolfeinRace | Harmony (brrainz.harmony), Ancot Library (Ancot.AncotLibrary), Wolfein Race (MelonDove.WolfeinRace) | 让 Wolfein Race 的超重型多足火力平台（以及所有挂 AncotLibrary.CompTurretGun_Custom 的玩家机... |
| [Hello RimWorld](mods/HelloRimWorld) | CSR.HelloRimWorld |  | RimWorld 1.7 开发环境验证用模组。 |
| [BestApparel CN — 最佳装备（1.7 重编译 / 全汉化 / 冲突判定修复）](mods/BestApparelCN) | CSR.BestApparelCN |  | 按服装层、身体部位和任意属性对比全游戏（含所有模组）的装备，找出每个槽位里真正最好的那一件。 |
| [Random's Gene Assistant Reupload — 基因助手（1.7 重编译 / 汉化）](mods/RandomsGeneAssistantReupload) | CSR.RandomsGeneAssistantReupload | Biotech (Ludeon.RimWorld.Biotech), Harmony (brrainz.harmony) | 给基因列表和基因包商人加上颜色标记，一眼看出哪些基因已经提取过；再给基因装配机补上「弹出基因包」和「基因库」两个按钮。 |

## 安装

1. 关闭游戏。
2. 下载本仓库（`Code → Download ZIP`，或 `git clone`）。
3. 把 `mods/` 下需要的每个文件夹**整个**复制到 `RimWorld\Mods\`。
4. 启动游戏，在「模组」列表中勾选并应用。
5. 重启游戏。

只复制单个 `.dll` 或某个子目录是不行的 —— `About/About.xml` 是游戏识别模组的唯一凭据，
缺了它游戏不会认为这里有个模组。

## 兼容性

- 目标版本 `1.7`，`supportedVersions` 已声明，不出现「可能不受支持」的黄字。
- 依赖写在各模组的 `About.xml`（`modDependencies`）。缺依赖时游戏只会报「程序集加载失败」，
  不会告诉你是缺哪个 —— 装之前对一下上表的「依赖」列。
- 移植 / 汉化类模组请先停用创意工坊原版：两者 def 名或补丁目标相同，同时启用会冲突。

## 许可

- CSR 编写的代码与补丁：**MIT**，见 [LICENSE](LICENSE)。
- 移植 / 汉化作品：上游作者保留其权利，署名与来源见 [THIRD-PARTY.md](THIRD-PARTY.md)。
  这两个模组出于同样理由**不随仓库提供源码**，只发编译后的程序集。

## 自己编译

见 [BUILDING.md](BUILDING.md)。
