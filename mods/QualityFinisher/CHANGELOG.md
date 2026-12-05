# CHANGELOG · QualityFinisher

版本号遵循 `docs/05-git与版本管理.md`：
**MAJOR** 破存档契约 ｜ **MINOR** 新增功能 ｜ **PATCH** 修 bug / 适配新游戏 rev。

---

## v1.1.1 — 2026-10-24 · 游戏 rw1.7.4982r1280

补上蓝图阶段的收尾者入口，并修正一个部署疏漏。

- **蓝图阶段也能指定收尾者**：新增 `Blueprint_Build.GetGizmos` 后置补丁。
  `Frame` 与 `Blueprint_Build` **各自 override 了 `GetGizmos`，是两条独立的调用链**，
  patch 一个不会覆盖另一个 —— 所以之前必须等材料搬齐、蓝图变成半成品才有按钮。
- `FinisherLogic.HasQuality` 的参数从 `Frame` 放宽到 `Thing`，
  两种状态（蓝图 / 半成品）共用同一套判定。
- 按钮与选人菜单提取为 `FinisherGizmo`，两个入口共用，避免两份逻辑漂移。

### 部署疏漏说明

v1.1.0 编译时 RimWorld 正在运行，锁住了 `Assemblies/QualityFinisher.dll`，
`obj/Release` 里的新 dll 没能复制过去 —— **所以 v1.1.0 的功能实际上没有进游戏**。
本次编译在游戏关闭后进行，才真正把「自动拆除重建」与「蓝图入口」一起落地。

---

## v1.1.0 — 2026-10-24 · 游戏 rw1.7.4982r1280

新增「品质不达标自动拆除重建」，补上 QualityBuilder 被声明互斥后失去的那块功能。

### 功能

- 模组设置新增三项：开关、目标品质（Awful~Legendary，默认 Good）、
  同一格最大重建次数（1~10，默认 3）。
- 完工时品质低于目标 → 给建筑挂原版拆除标记 → 小人正常去拆 →
  拆完在原位补回蓝图（保留材料、朝向、风格）→ 重新建造 → 再判定，
  循环直到达标或用尽次数。
- 次数用尽：保留当前建筑并弹一条提示，不再烧资源。
- 重建后的蓝图会再次走 99% 收尾者流程，两个功能天然衔接。

### 实现要点

- **不自己 `Destroy` + 重放蓝图**，而是复用原版的拆除作业：
  `DesignationDefOf.Deconstruct` 加标记，`JobDriver_Deconstruct.FinishedRemoving`
  后置里补蓝图。好处是有正常的工作量、材料返还、拆除动画与音效，
  玩家看到的是「东西被拆了」而不是「凭空消失又冒出来」。
- `def.building.IsDeconstructible` 为 false 的建筑（部分 mod 加的）直接放弃重建。
- `RebuildMemory`（MapComponent）按**格子**记录待重建的 thingID 与重试次数 ——
  不能按 Thing 存，因为拆除后原建筑销毁、补回的蓝图是全新 thing，thingID 会变。
- **刻意不写 Scribe**：读写档清零的代价只是「最多多重试几轮」，不会损坏存档。
- `TryConsumePending` 要求 thingID 对得上才认，否则玩家手动拆掉的同格建筑
  会被误判成「品质不达标」而自动重建，那会变成删不掉的东西。
- 拆除完成后再确认一次品质与开关，防止玩家中途改设置。

### 注意

这个功能有真实成本：每次重建都要重新搬材料、重新施工，拆除只返还一部分材料。
**默认关闭**，需要手动在模组设置里打开。

---

## v1.0.3 — 2026-10-23 · 游戏 rw1.7.4982r1280

补上与原模组的冲突声明。

- `About.xml` 增加 `<incompatibleWith>hatti.qualitybuilder</incompatibleWith>`。
  原版 QualityBuilder（工坊 `754637870`）与 Unofficial 1.6（`3512466087`）**共用同一个
  packageId**，所以一条声明覆盖两者。
- `Bootstrap` 增加启动检测：`ModLister.GetActiveModWithIdentifier` 命中时往
  `Player.log` 写警告。原因是 RimWorld 的 `incompatibleWith` 只走
  `ModsConfig.GetModWarnings()` 生成一行提示文本，**不会真的阻止启用** ——
  玩家仍可强行两个一起开，那时本模组会静默失效，日志是最后一道线索。
- 描述里补上「为什么不能同时启用」的具体原因。

### 为什么这不是排序问题

`loadAfter` / `forceLoadAfter` 解决不了，因为两者是**语义互斥**而不是顺序依赖：

- QualityBuilder 的 Postfix 会把非入选者的 job 置 `null`，于是建筑永远到不了 99%，
  本模组的 `ShouldHandOver` 恒为 false。
- 若它先执行，本模组看到 `__result == null` 直接退出；
  若本模组先执行，则判不到阈值、不动手，随后由它置 `null`。

两种顺序下赢家都是 QualityBuilder。所以只能声明不兼容。

---

## v1.0.2 — 2026-10-23 · 游戏 rw1.7.4982r1280

性能优化，无行为改动。

- **非品质建筑不再包装 `tickIntervalAction`。** `MakeNewToils` 后置补丁先判
  `HasQuality`，墙 / 地板 / 电线 / 无品质家具的建造 tick 路径与原版完全一致，
  零额外开销。这是收益最大的一条 —— 这类建造占总量绝大多数。
- `HasQuality` 增加 `ThingDef → bool` 缓存。`HasComp<T>()` 内部是 `IsAssignableFrom`
  反射调用，原先在建造 tick 路径上每 tick 跑一次；ThingDef 的 comps 加载后不再变化，
  缓存永久有效。
- 封顶值 `WorkToBuild × 阈值` 改为 job 建立时算一次并捕获进闭包，
  不再每 tick 走 stat 查找。
- `ShouldHandOver` 判断顺序对调：先用 `workDone < cap` 的浮点比较短路，
  再判「有没有品质 / 收尾者是谁」。

---

## v1.0.1 — 2026-10-23 · 游戏 rw1.7.4982r1280

兼容性加固，无行为改动。

- `HasQuality` 改用 `ThingDef.HasComp<CompQuality>()`（`IsAssignableFrom`），
  替代原来的 `HasComp(typeof(CompQuality))`（`compClass == compType` 严格相等）。
  `CompQuality` 在 1.7 里不是 sealed，扩展模组若继承它，旧写法会漏判，
  导致那些建筑不参与收尾者逻辑。

---

## v1.0.0 — 2026-10-23 · 游戏 rw1.7.4982r1280

首个版本。

### 功能

- 有品质的建筑建到交棒阈值（默认 99%）时，非指定收尾者被中断，
  进度精确补到阈值后停手 —— 越过线的那部分工作量不会丢。
- 收尾者可在任意在建的有品质建筑上点「收尾者」按钮切换；
  也可以选「自动」，此时取本图建造技能最高的殖民者。
- 模组设置：总开关、未指定时是否自动选人、交棒阈值（90%~99%）。
- 收尾者死亡 / 倒地 / 离开地图 / 建造工作被禁用时自动放开限制，
  任何建造者都能完工，不会留下永远建不完的框架。

### 实现

- `WorkGiver_ConstructFinishFrames.JobOnThing` Postfix —— 到线后不给非收尾者派活。
- `JobDriver_ConstructFinishFrame.MakeNewToils` Postfix —— 包裹 build toil 的
  `tickIntervalAction`，在「本 tick 会越过阈值」时把 `workDone` 钳到阈值并结束 job。
- `Frame.GetGizmos` Postfix —— 在建的有品质建筑上挂收尾者按钮。
- 收尾者保存在 `FinisherGameComponent`（`Scribe_References`），阈值等偏好保存在
  `QualityFinisherModSettings`；不新增任何 Def，不写建筑上的自定义 Scribe 键。

### 已知限制

- 收尾者是全局单值，不支持给不同建筑指定不同的人。
- 不做「品质不达标自动拆了重建」—— 那是 QualityBuilder 的职责，两者可以并存，
  但注意 QualityBuilder 会让非入选者完全不参与建造，与本模组的「只锁最后 1%」思路相反，
  同时启用时建议只留一个。
