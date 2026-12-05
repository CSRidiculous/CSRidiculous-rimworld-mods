# CHANGELOG · VOEPowerGridCapacityFix

版本号遵循 `docs/05-git与版本管理.md`：
**MAJOR** 破存档契约 ｜ **MINOR** 新增功能 ｜ **PATCH** 修 bug / 适配新游戏 rev。

本模组的版本号同时对应上游 `Vanilla Outposts Expanded: Power Grid`（工坊 `2915686437`）的适配状态。

---

## v1.0.1 — 2026-10-20 · 游戏 rw1.7.4982r1280

打包修正，无行为改动。

- `About.xml` 的 `modDependencies` 补齐：原先只写了 Harmony 与 `MrHydralisk.VOEPowerGrid`，
  漏掉 `OskarPotocki.VanillaFactionsExpanded.Core`（本模组程序集直接绑定它的 `Outposts.dll`，
  缺了会导致本模组 dll 整只加载失败，而不会给出可读提示）与 `vanillaexpanded.outposts`
  （发电据点的 Def 继承它的 `OutpostBase`）。
- `steamWorkshopUrl` 统一改成 `https://steamcommunity.com/sharedfiles/filedetails/?id=…` 形式。
- `loadAfter` 不变，仍排在 Harmony / VEF / VOE / VOE-PowerGrid 之后。

---

## v1.0.0 — 2026-10-20 · 游戏 rw1.7.4982r1280

首版。针对上游 `VOEPowerGrid` 建筑容量判定的三处问题。

### 问题与修法

| # | 上游问题 | 本模组做法 |
|---|---|---|
| 1 | `SpawnSetup()` 里 `base.SpawnSetup()` 会虚调用 `RecachePawnTraits()` → `CheckStructureAmount()`，而 `CalculateTerrainMultiplier()` 在其后；`terrainCapacityMultiplier` 不写存档、字段初值 `1f`，所以**读档瞬间按 1.0 倍容量判定**，山地 1.5 倍补正的那部分全被判超载 | `SpawnSetup` 前缀：先 `CalculateTerrainMultiplier()` 再放行 |
| 2 | `maxStructureAmount = Base + 技能 × 系数 × 地形`，地形乘数只放大技能项 | `maxStructureAmount` 取值后置：`(Base + 技能 × 系数) × 地形` |
| 3 | 超容即自动停机（`ActiveBuildingsCounter.count--`）并发「Overload」信，无手动决定权 | `CheckStructureAmount` 前缀返回 `false`：不再停机、不再发信 |

### 症状复现链路（代码级）

```
读档 → WorldObjectsHolder.ExposeData (PostLoadInit)
     → outpost.SpawnSetup()
        ① base.SpawnSetup()  → RecachePawnTraits()（虚调用到 Outpost_PowerGrid 覆写）
                             → CheckStructureAmount()   ← 此刻 terrainCapacityMultiplier == 1.0
        ② CalculateTerrainMultiplier()                  ← 山地 1.5 到这里才生效
        ③ CheckStructureAmount()
```

① 处把超出「技能 ×1.0」的建筑逐台 `count--`，且该修改随存档写回 —— 每次读档再削一遍。

### 实现要点

- 三处都用 Harmony 前缀/后置，不复制上游整段逻辑，避免上游更新后漂移。
- `TerrainMultiplier.Refresh()` 幂等，且先判 `PlanetTile.Valid`，读档早期地块无效时直接跳过，
  异常只 `Log.ErrorOnce` 一次，不打断上游流程。
- 页签（Power Grid）的 `+` 仍受修正后的容量上限约束（上游 `DoThingRow` 自带判断），
  所以「手动启动超容建筑」这条路保留且不会越界。

### 存档契约

不新增 `defName`、不改 `thingClass`、不写 Scribe 键。`terrainCapacityMultiplier` 依旧不持久化
（每次由地块重算），因此**无存档契约风险**，老存档放开即生效，可随时移除。

已被旧判定停机的建筑不会自动回来 —— 在 Power Grid 页签按 `+` 手动启动。

### 待验证（需人工启动游戏）

- 启用后 `Logs/Player.log` 应出现
  `[VOEPowerGridCapacityFix] applied: terrain-first capacity, base capacity under terrain multiplier, no auto-shutdown`。
- 载入山地地热据点存档：不应再出现「Overload of … Power Grid」信件，建筑台数不变；
  页签容量显示应为 `已用 / (总建造技能 × 1.0 + 基础) × 1.5` 之后的值。
- 页签 `+` 按钮在容量上限内可逐台启动，超出上限时按钮无效。
