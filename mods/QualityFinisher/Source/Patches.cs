using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace QualityFinisher
{
    [StaticConstructorOnStartup]
    public static class Bootstrap
    {
        /// <summary>
        /// QualityBuilder 的 packageId。原版（工坊 754637870）与 Unofficial 1.6
        /// （3512466087）**共用同一个** packageId，所以这一条能覆盖两者。
        /// </summary>
        private const string QualityBuilderPackageId = "hatti.qualitybuilder";

        static Bootstrap()
        {
            Harmony harmony = new Harmony("rimworld.csr.qualityfinisher");
            try
            {
                harmony.PatchAll();
                Log.Message("[QualityFinisher] applied: quality buildings hand over at " +
                            FinisherLogic.Threshold.ToString("P0") + " to the designated finisher.");
                WarnOnConflictingMods();
            }
            catch (Exception e)
            {
                Log.Error("[QualityFinisher] patching failed: " + e);
            }
        }

        /// <summary>
        /// About.xml 里的 incompatibleWith 在 RimWorld 里只是模组列表上的红色警告，
        /// **不会真的阻止启用**。玩家完全可能无视它强行两个一起开，
        /// 而那会导致本模组静默失效（不报错、不弹窗，就是什么都不做）。
        /// 所以日志里再写一遍，至少出问题时能在 Player.log 里查到原因。
        /// </summary>
        private static void WarnOnConflictingMods()
        {
            if (ModLister.GetActiveModWithIdentifier(QualityBuilderPackageId) == null) return;

            Log.Warning("[QualityFinisher] QualityBuilder (hatti.qualitybuilder) is also active. " +
                        "Both mods patch WorkGiver_ConstructFinishFrames.JobOnThing with opposite intent: " +
                        "QualityBuilder blocks every builder but the best one, so frames never reach the " +
                        "hand-over threshold and QualityFinisher will silently do nothing. Enable only one.");
        }
    }

    /// <summary>
    /// ① 派活时拒绝：进度已到交棒线、且来人不是收尾者 —— 不给这个 frame 派活。
    ///
    /// 这是「停下来之后不会再被捡起来」的保证。没有它，被中断的人下一 tick
    /// 又会从 JobGiver 那里领回同一个活。
    /// </summary>
    [HarmonyPatch(typeof(WorkGiver_ConstructFinishFrames), nameof(WorkGiver_ConstructFinishFrames.JobOnThing))]
    internal static class Patch_WorkGiver_ConstructFinishFrames
    {
        private static void Postfix(ref Job __result, Pawn pawn, Thing t, bool forced)
        {
            // 玩家手动右键强制的活一律放行 —— 玩家比模组说了算。
            if (__result == null || forced) return;
            if (__result.def != JobDefOf.FinishFrame) return;
            if (!(t is Frame frame)) return;

            if (!FinisherLogic.ShouldHandOver(frame, out Pawn finisher)) return;
            if (pawn == finisher) return;

            __result = null;
        }
    }

    /// <summary>
    /// ② 建造途中拦截：本 tick 的工作量会把进度推过交棒线时，先把 workDone 精确补到
    ///   封顶值，再结束当前工作。
    ///
    /// 为什么不能只靠 ①：原版一旦开工，tickIntervalAction 会一直把 workDone 推到
    /// WorkToBuild 才停，中途没有检查点。所以必须在「这一 tick 就要越过线」的瞬间截住。
    ///
    /// 安全性：DriverTickInterval 调完 tickIntervalAction 后不再访问 CurToil，
    /// 在这里结束 job 不会造成空引用（原版自己也是在这个回调里调 ReadyForNextToil 的）。
    /// </summary>
    [HarmonyPatch(typeof(JobDriver_ConstructFinishFrame), "MakeNewToils")]
    internal static class Patch_JobDriver_ConstructFinishFrame
    {
        private static IEnumerable<Toil> Postfix(IEnumerable<Toil> __result, JobDriver_ConstructFinishFrame __instance)
        {
            List<Toil> toils = new List<Toil>(__result);
            if (toils.Count == 0) return toils;

            // 不是有品质的建筑，连包装都不做。墙、地板、电线、无品质家具占建造总量的
            // 绝大多数，让这些的 tick 路径保持原版原样 —— 零额外开销。
            // 有品质的建筑才继续往下走。
            if (!(__instance.job?.targetA.Thing is Frame frame) || !FinisherLogic.HasQuality(frame))
            {
                return toils;
            }

            // 最后一个才是真正的建造 toil（前面是 Goto）。
            Toil build = toils[toils.Count - 1];
            Action<int> original = build.tickIntervalAction;

            // 封顶值只算这一次：同一个 frame 的 Stuff 和 WorkToBuild 在建造期间不会变，
            // 没必要每 tick 重新走一遍 stat 查找。改阈值只影响之后新建的 job，可接受。
            float cap = FinisherLogic.CapWork(frame);
            build.tickIntervalAction = delta => GuardTick(build, original, delta, cap);
            return toils;
        }

        private static void GuardTick(Toil build, Action<int> original, int delta, float cap)
        {
            try
            {
                Pawn actor = build.actor;
                Job job = actor?.jobs?.curJob;

                if (job == null || !(job.targetA.Thing is Frame frame))
                {
                    original?.Invoke(delta);
                    return;
                }

                // 玩家右键强制的活一律放行 —— 和 ① 里的 forced 判断保持一致。
                // 少了这一句，会出现「强制了却被模组中断」的矛盾行为。
                if (job.playerForced)
                {
                    original?.Invoke(delta);
                    return;
                }

                // 不受保护（无品质 / 全局关闭 / 收尾者不可用）→ 原样放行。
                if (!FinisherLogic.IsProtected(frame, out Pawn finisher))
                {
                    original?.Invoke(delta);
                    return;
                }

                // 自己就是收尾者 → 让他正常敲完。
                if (actor == finisher)
                {
                    original?.Invoke(delta);
                    return;
                }

                // 已经在线上了（比如读档回来），直接停手。
                if (frame.workDone >= cap)
                {
                    actor.jobs.EndCurrentJob(JobCondition.InterruptForced, false, true);
                    return;
                }

                float amount = FinisherLogic.WorkPerTick(frame, actor, delta);
                if (frame.workDone + amount < cap)
                {
                    original?.Invoke(delta);
                    return;
                }

                // 这一 tick 会越过线：把进度精确补到 99%（不浪费这点工作量），然后让位。
                frame.workDone = cap;
                actor.jobs.EndCurrentJob(JobCondition.InterruptForced, false, true);
            }
            catch (Exception e)
            {
                // 兜底：补丁出错不能让小人卡在这个 job 里。
                Log.ErrorOnce("[QualityFinisher] GuardTick error: " + e, 740311);
                original?.Invoke(delta);
            }
        }
    }
}
