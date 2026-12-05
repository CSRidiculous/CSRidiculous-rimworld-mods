# Spray Transfer for Wolfein Race

- **packageId**：`CSR.SprayTransferForWolfeinRace`
- **作者**：CSR
- **游戏版本**：1.7

## 说明

让 Wolfein Race 的超重型多足火力平台（以及所有挂 AncotLibrary.CompTurretGun_Custom 的玩家机械体）在连发过程中目标死亡时，把剩余子弹转向新目标。

【要解决的问题】
超重型火力平台的左右两挺「火力平台机枪」是 24 连发、间隔 6 刻的弹链武器。
原版逻辑下，第一发打死目标后，剩余的二十多发仍然全部倾泻在尸体位置上，
再等 8.5 秒冷却结束才重新索敌。10 点带宽的单位在这里浪费得非常明显。

【为什么现成的 Spray Transfer 治不了它】
Spray Transfer 在 Verse.Verb.TryCastNextBurstShot 上插了一手，但它有三处对不上：
1. 它用 verb.caster（也就是这具机械体）当索敌器。机械体没装备远程武器，
   Pawn.CurrentEffectiveVerb 会落到近战 verb 上，射程只有 1.5 格，自然搜不到下一个目标。
2. Ancot 的 CompTurretGun_Custom 有一份自己的 currentTarget，
   而 Spray Transfer 只改 verb 里的那一份，结果是子弹拐弯、瞄准线和炮塔朝向还留在尸体上。
3. 更根本的是 CompTick 在 AttackVerb.state == Bursting 时直接 return，
   炮塔在连发期间压根不重新索敌；而尸体依然 Spawned == true，
   连「强制目标已失效」这条兜底判定也不会触发。

【本模组的做法】
在 AncotLibrary.CompTurretGun_Custom.CompTick 前面挂一个 Prefix：
· 只在连发进行中（VerbState.Bursting）且当前目标已经死亡时接管；
· 用 comp 自己当索敌器（它的 CurrentEffectiveVerb 就是那门炮，射程判断天然正确），
  扫到的目标还要过一遍 CanHitTargetFrom，打不到就不换；
· 一次性同步 comp.currentTarget、comp.forcedTarget、Verb.currentTarget 三处，
  弹药、瞄准线、炮塔朝向保持一致；
· 搜不到新目标时有 15 刻节流，不会每个 tick 全图扫描。

【边界与兼容】
· 只对玩家阵营（Faction.OfPlayer）生效，不会顺手加强来袭的敌方机械体。
· 只处理「目标当场死亡」，不改玩家主动切换目标的逻辑；单发的主炮不受影响。
· 与 Spray Transfer 共存无冲突：它只在目标存活时直接 return，此时目标已经被换成活人。
· 纯运行时补丁，不改任何 Def、不改 thingClass、不写存档，随时可以添加或移除。
· 若 Ancot Library 日后改了 CompTick 或 Verb.currentTarget，本模组会在 Player.log 里
  留一条 [SprayTransferForWolfeinRace] 开头的中文错误日志并自动停用，不会半残运行。

【依赖】
Harmony、Ancot Library、Wolfein Race。Ancot Library 与 Wolfein Race 都只标到 1.6，
1.7 下由游戏回退加载它们的 1.6 内容，本模组同样按 1.6 的程序集编译。

## 依赖

- Harmony (brrainz.harmony)
- Ancot Library (Ancot.AncotLibrary)
- Wolfein Race (MelonDove.WolfeinRace)

## 安装

把本文件夹整个复制到 `RimWorld\Mods\`，启动游戏后在模组列表勾选。

> 上游原版请先停用：两者 def 或补丁目标相同，同时启用会冲突。

## 更新记录

见 [CHANGELOG.md](CHANGELOG.md)。
