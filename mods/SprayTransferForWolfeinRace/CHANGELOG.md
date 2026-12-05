# CHANGELOG · SprayTransferForWolfeinRace

版本号遵循 `docs/05-git与版本管理.md`：
**MAJOR** 破存档契约 ｜ **MINOR** 新增功能 ｜ **PATCH** 修 bug / 适配新游戏 rev。

本模组是纯运行时补丁，不改任何 Def、thingClass 与 Scribe 键，不产生存档契约，
因此版本号只反映功能与适配状态。

---

## v1.0.0 — 2026-10-25 · 游戏 rw1.7.4985r1269

首版。为 Wolfein Race 的超重型多足火力平台（`Wolfein_Mechanoid_MilitaryGiant`）实现扫射转移。

### 做了什么

- 新增 Harmony Prefix：`AncotLibrary.CompTurretGun_Custom.CompTick`。
  当 `AttackVerb.state == VerbState.Bursting` 且 `currentTarget` 的 Pawn 已死亡时，
  以 comp 自身作为 `IAttackTargetSearcher` 重新索敌，并把新目标同时写入
  `comp.currentTarget`、`comp.forcedTarget`、`Verb.currentTarget` 三处。
- 新目标必须通过 `verb.CanHitTargetFrom` 校验，避免把剩余弹链打到射程外。
- 索敌有 15 刻节流，搜不到目标时不会每 tick 全图扫描。
- 仅对 `Faction.OfPlayer` 的机械体生效，不加强敌方机械体。
- 启动自检：`Verb.currentTarget` 字段或 `CompTurretGun_Custom.CompTick` 缺失时，
  在 `Player.log` 写中文错误并停用，不进入半残状态。

### 为什么不能直接用 Spray Transfer

- `Spray Transfer` 以 `verb.caster`（= PawnOwner 机械体）索敌，机械体未装备远程武器时
  `Pawn.CurrentEffectiveVerb` 落到近战 verb（射程约 1.5 格），搜不到远处目标。
- 它只改 `Verb.currentTarget`，与 Ancot comp 自己的 `currentTarget` 脱节，瞄准线留在尸体上。
- Ancot 的 `CompTick` 在连发期间直接 `return`，且尸体 `Spawned == true` 让
  “强制目标失效”的兜底判定也不触发，所以打完一个目标会持续压尸体。

### 已知边界

- 平台主炮 `Wolfein_GiantTurret` 是单发（未写 `burstShotCount`），不受影响；
  受益的是左右两挺 24 连发的 `Wolfein_GiantTurret_MechineGun`。
- Ancot Library 若重写 `CompTick` 结构，本补丁静默失效（有启动自检日志兜底）。
