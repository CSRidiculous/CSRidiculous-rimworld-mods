# CHANGELOG · FacilityRange16

版本号遵循 `docs/05-git与版本管理.md`：
**MAJOR** 破存档契约 ｜ **MINOR** 新增功能 ｜ **PATCH** 修 bug / 适配新游戏 rev。

---

## v1.0.0 — 2026-10-18 · 游戏 rw1.7.4981r136

首版。

### 功能

- 全局补丁：所有 `CompProperties_Facility` 的 `maxDistance` 统一改写为 **16 格**。
  - 已声明 `maxDistance` 的用 `PatchOperationReplace` 改写；
  - 未声明的用 `PatchOperationAdd` + 谓词 `[not(maxDistance)]` 补写，避免重复字段。
- 删除 `mustBePlacedAdjacent`。该字段为真时贴边判定优先于距离判定，不删则「16 格」对贴边型设施完全无效。
- 三个操作都带 `<success>Always</success>`，匹配 0 个节点时不再产生红字。

### 覆盖范围

- Even More Linkables 35 件设施（机加工 12 / 研究 12 / 电力 11）。
- 原版 5 件 facility（多元分析仪、工具柜、生命体征监测仪等）。
- 通配 xpath，不枚举 `defName`；后装模组只要标准声明 facility 即自动覆盖。

### 已知限制

- 设施连接不检查视线与房间，16 格意味着**可以隔墙连**。这是 `maxDistance` 的原始语义。
- 不改数量上限 `maxSimultaneous`（如多元分析仪仍是每台研究台 1 个）。
- 依赖加载顺序：本模组之后才定义设施的建筑，需要在 `About.xml` 的 `loadAfter` 里补该模组 id。

### 待验证

- 尚未进游戏确认连接线与实际可连距离（首次验证待补）。
- `CompProperties_Facility.maxDistance` 的引擎默认值未实证（推断 3 格）；
  本模组显式写入 16，不依赖该默认值。

### 存档契约

纯 patch 模组：不新增 `defName`、不改 `thingClass`、不写 Scribe 键。
**无存档契约风险**，可随时增删。
