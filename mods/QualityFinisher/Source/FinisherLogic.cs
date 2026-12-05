using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace QualityFinisher
{
    /// <summary>
    /// 「要不要留最后一锤给指定的人」的全部判定逻辑。
    ///
    /// 原版品质机制：Frame.CompleteConstruction(worker) 里调
    /// QualityUtility.GenerateQualityCreatedByPawn(worker, SkillDefOf.Construction)，
    /// 只看 worker 的建造技能和灵感。所以只要让指定的人成为那个 worker，
    /// 品质就按他算 —— 之前谁砌的墙完全不影响。
    /// </summary>
    public static class FinisherLogic
    {
        /// <summary>1.00 会让建筑永远完不成，所以上限锁在 0.99。</summary>
        public const float MinThreshold = 0.90f;
        public const float MaxThreshold = 0.99f;

        public static float Threshold
        {
            get
            {
                float value = QualityFinisherMod.Settings?.threshold ?? MaxThreshold;
                return Mathf.Clamp(value, MinThreshold, MaxThreshold);
            }
        }

        public static bool Enabled => QualityFinisherMod.Settings == null || QualityFinisherMod.Settings.enabled;

        // 「这个 def 建出来的东西有没有品质」是纯静态属性，ThingDef 一旦加载就不会再变。
        // 而 HasComp<T> 内部是 IsAssignableFrom —— 反射调用，放在每 tick 的路径上不合适。
        // 缓存后稳态只是一次字典查找。
        private static readonly Dictionary<ThingDef, bool> qualityCache = new Dictionary<ThingDef, bool>();

        /// <summary>
        /// 这个待建/在建的东西建出来有没有品质。
        /// 参数是 Thing 而不是 Frame：Frame（半成品）和 Blueprint_Build（蓝图）
        /// 都有 def.entityDefToBuild，两者都要能判。
        /// 用 entityDefToBuild 而不是 thing.def —— thing.def 是 Frame/Blueprint 自己的通用 def，
        /// 真正的目标建筑在 entityDefToBuild 里。
        /// </summary>
        public static bool HasQuality(Thing thing)
        {
            if (thing?.def == null) return false;
            ThingDef buildDef = thing.def.entityDefToBuild as ThingDef;
            if (buildDef?.comps == null) return false;

            if (qualityCache.TryGetValue(buildDef, out bool cached)) return cached;

            // 用泛型版本而不是 HasComp(typeof(CompQuality))：后者是 compClass == compType
            // 的严格相等比较，会漏掉继承了 CompQuality 的扩展模组（CompQuality 在 1.7 里不是 sealed）。
            // 泛型版本走 IsAssignableFrom，两者都能命中。
            bool result = buildDef.HasComp<CompQuality>();
            qualityCache[buildDef] = result;
            return result;
        }

        /// <summary>
        /// 该框架是否受「收尾者」保护。受保护 = 有品质 + 全局启用 + 收尾者当前可用。
        /// 注意这与「是否已经到交棒线」是两件事：没到线时谁都可以建。
        /// </summary>
        public static bool IsProtected(Frame frame, out Pawn finisher)
        {
            finisher = null;
            if (!Enabled || frame == null || !HasQuality(frame)) return false;

            FinisherGameComponent comp = FinisherGameComponent.Get();
            if (comp == null) return false;

            Pawn resolved = comp.ResolveFor(frame.Map);
            if (resolved == null) return false;

            finisher = resolved;
            return true;
        }

        /// <summary>
        /// 是否已经到了「非收尾者必须停手」的进度线。
        /// </summary>
        public static bool ShouldHandOver(Frame frame, out Pawn finisher)
        {
            finisher = null;
            if (frame == null) return false;

            // 先做最便宜的一步：绝大多数框架都还没到线，一个浮点比较就能短路掉，
            // 后面「有没有品质 / 收尾者是谁」那一串根本不用跑。
            // 反过来写（先判 IsProtected）会让每次派活扫描都白跑一遍完整判定。
            if (frame.workDone < CapWork(frame)) return false;

            return IsProtected(frame, out finisher);
        }

        /// <summary>进度封顶值：达到这个 workDone 后非收尾者不得再推进。</summary>
        public static float CapWork(Frame frame)
        {
            return frame.WorkToBuild * Threshold;
        }

        /// <summary>
        /// 复刻原版 JobDriver_ConstructFinishFrame 里的单 tick 工作量，
        /// 用来在「这一 tick 会越过封顶线」之前拦住。
        /// 数值必须与 Assembly-CSharp 里的实现保持一致，否则会在 99% 附近抖动。
        /// </summary>
        public static float WorkPerTick(Frame frame, Pawn actor, int delta)
        {
            float amount = actor.GetStatValue(StatDefOf.ConstructionSpeed) * 1.7f * delta;
            if (frame.Stuff != null)
            {
                amount *= frame.Stuff.GetStatValueAbstract(StatDefOf.ConstructionSpeedFactor);
            }
            return amount;
        }
    }
}
