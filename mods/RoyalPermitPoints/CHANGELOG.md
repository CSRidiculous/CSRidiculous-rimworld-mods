# CHANGELOG · RoyalPermitPoints

版本号遵循 `docs/05-git与版本管理.md`：
**MAJOR** 破存档契约 ｜ **MINOR** 新增功能 ｜ **PATCH** 修 bug / 适配新游戏 rev。

---

## v1.0.0 — 2026-10-18 · 游戏 rw1.7.4981r136

首版。

### 功能

- 启动时（`[StaticConstructorOnStartup]`，所有 Def 与 XML Patch 解析完毕之后）
  按派系遍历皇家头衔，重写每个头衔的 `permitPointsAwarded`，
  使「升到某级拿到的点数」恰好等于「该级新解锁的许可总价」。
- 帝国（原版）：见习官 4 / 侍从 3 / 长官 2 / 男爵 1 / 伯爵 2 = **12 点**，
  刚好覆盖帝国全部 **12 个**可购买许可（原版五级各 1 点，共 5 点，买不全）。
- 通配实现：不写死任何 `defName`、不枚举头衔。凡带 `royalTitleTags` 的派系
  （沃芬 / Wolfein Allegiance 等自带头衔体系与许可树者）按同一规则重算，
  后装模组新增的许可会被自动计入。

### 实现要点

- 只改**授予点数**，不动许可本体：`permitPointCost`、`minTitle`、`prerequisite`、
  `royalAid` 一律原样，许可仍须对应头衔才能购买。
- 点数缺口按「累计所需 − 累计已授予」逐级补足；原版给得比所需多时保留原值，不削减。
- 价格为 0 的许可（三项贸易许可）不计入，它们本就不出现在许可面板（`CanDrawPermit` 要求 `permitPointCost > 0`）。
- 解锁门槛高于本派系最高可获头衔的许可，其点数统一补给最高头衔，保证满级总量足够。
- 不使用 Harmony：只改 Def 字段，不需要方法补丁。

### 存档契约

不新增 `defName`、不改 `thingClass`、不写 Scribe 键。点数在每次查询时由头衔 Def
现算（`Pawn_RoyaltyTracker.GetPermitPoints`），因此**老存档直接生效，无需重开档**。
**无存档契约风险**，可随时增删。

### 待验证

- 尚未进游戏确认：升级时「ChooseRoyalPermit」提示与许可面板上的可用点数是否如预期
  （需人工启动游戏，启用本模组后看 `Logs/Player.log` 里的
  `[RoyalPermitPoints] Empire: 12 permits, 12 permit points across 7 titles.`）。
