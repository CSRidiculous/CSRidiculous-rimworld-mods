# VOE Power Grid - Capacity Fix

- **packageId**：`CSR.VOEPowerGridCapacityFix`
- **作者**：CSR
- **游戏版本**：1.7

## 说明

修正 Vanilla Outposts Expanded: Power Grid（发电据点）的建筑容量判定：读档不再误判超载，且不再自动关停发电建筑。

【原版问题一：读档瞬间按 1.0 倍容量判超载】
据点容量公式是
  已用 = 各建筑台数 × ConstructionSkillsPerOne 之和
  上限 = 基础容量 + 总建造技能 × 每技能容量 × 地形系数
地形系数由地块算出来：山地地热据点 HillinessCapacity = 1.5（平地 0.75、小丘 1、大丘 1.25），
水车还叠河流系数、潮汐叠海岸系数。

但这个地形系数不写进存档。Outpost_PowerGrid.SpawnSetup() 的执行顺序是：
  base.SpawnSetup()        → 内部虚调用 RecachePawnTraits() → 里面直接 CheckStructureAmount()
  CalculateTerrainMultiplier()   ← 地形系数到这里才算出来
所以读档瞬间的判定用的是字段初值 1.0：山地据点按 1.0 倍容量比对，超出 1.0 倍的那部分
（也就是本该由 1.5 倍补正容纳的建筑）全部判为超载，建筑被逐台停机，
并弹出「Overload of … Power Grid」信件。这个停机是写回存档的永久修改，每次读档再削一遍。

【原版问题二：地形乘数只放大技能项】
上限 = 基础容量 + 技能项 × 地形，设置里的「基础建筑容量」不参与乘算。

【原版问题三：超容即自动停机】
判定超载后没有任何提示余地，直接停机；停机后唯一的恢复途径是再花材料造一台，
没有「重新启动」按钮。

【本模组做法】
1. 在 SpawnSetup 最前面先把地形系数算准，让判定用到当期真实容量 → 读档不再误判。
2. 上限改为 (基础容量 + 技能项) × 地形系数，基础容量同样吃地形补正。
3. 取消自动停机：超容不再关停建筑、不再弹超载信。是否停由玩家决定 ——
   Power Grid 页签每行都有 - / + 按钮，+ 仍受修正后的容量上限约束。

【兼容与存档】
- 不改 defName / thingClass / Scribe 键，纯运行时补丁，老存档放开即生效，可随时移除。
- 已被旧判定停机的建筑不会自动回来：在 Power Grid 页签里按 + 手动启动即可
  （上限是修正后的容量，山地据点通常还能多开几台）。
- 需要 Vanilla Outposts Expanded: Power Grid；该模组只标到 1.6，
  1.7 下游戏会回退加载它的 1.6 程序集，本补丁同样指向那份程序集。
- 若上游日后自行修复了这几点，本补丁会与之叠加：地形系数重算是幂等的，
  但第 2、3 条会持续生效（想回到原版行为，禁用本模组即可）。

## 依赖

- Harmony (brrainz.harmony)
- Vanilla Expanded Framework (OskarPotocki.VanillaFactionsExpanded.Core)
- Vanilla Outposts Expanded (vanillaexpanded.outposts)
- Vanilla Outposts Expanded: Power Grid (MrHydralisk.VOEPowerGrid)

## 安装

把本文件夹整个复制到 `RimWorld\Mods\`，启动游戏后在模组列表勾选。


## 更新记录

见 [CHANGELOG.md](CHANGELOG.md)。
