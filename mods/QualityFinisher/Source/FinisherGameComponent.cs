using System.Collections.Generic;
using RimWorld;
using Verse;

namespace QualityFinisher
{
    /// <summary>
    /// 存档级的「谁负责收尾」。
    ///
    /// 收尾者必须存在这里而不是 ModSettings —— ModSettings 是跨存档的，
    /// 里面存 Pawn 引用会在换档后指向一个不存在的对象。GameComponent 跟着存档走，
    /// Scribe_References 会把引用正确重连。
    /// </summary>
    public class FinisherGameComponent : GameComponent
    {
        private Pawn designated;

        // 「自动选建造最高者」的缓存。每 300 tick 重算一次就够 ——
        // 技能变化、人员进出都不需要秒级响应，而 JobOnThing 的调用频率不低。
        private const int BestBuilderCacheTicks = 300;
        private int cachedBestTick = -100000;
        private Pawn cachedBest;

        // GameComponent 基类在 1.7 里没有构造函数（默认无参），但 Game.FillComponents
        // 用 Activator.CreateInstance(type, this) 反射实例化，所以这个 (Game) 形参必须保留 ——
        // 去掉它组件根本不会被创建，而且只会在 Player.log 里留一行 "Could not instantiate"。
        public FinisherGameComponent(Game game)
        {
        }

        /// <summary>显式指定的收尾者；null 表示交给「自动」。</summary>
        public Pawn Designated
        {
            get => designated;
            set
            {
                if (designated == value) return;
                designated = value;
                // 换了人，缓存立刻作废，避免界面上一瞬间显示旧人。
                cachedBestTick = -100000;
                cachedBest = null;
            }
        }

        public static FinisherGameComponent Get()
        {
            return Current.Game?.GetComponent<FinisherGameComponent>();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref designated, "designatedFinisher");
        }

        /// <summary>
        /// 解析出「当前这张地图上、此刻真正应该收尾的人」。
        /// 返回 null 表示不设限 —— 任何建造者都可以把建筑做完。
        /// </summary>
        public Pawn ResolveFor(Map map)
        {
            if (map == null) return null;

            // ① 显式指定优先。指定了但此人不可用（死了 / 倒地 / 去了别的图 /
            //    建造工作被关掉），直接返回 null 放开限制。
            //    这里刻意不 fallback 到「自动」—— 玩家既然点名了，就不该被偷偷换人。
            if (designated != null)
            {
                return IsUsable(designated, map) ? designated : null;
            }

            // ② 未指定：按设置决定要不要自动挑。
            if (QualityFinisherMod.Settings == null || !QualityFinisherMod.Settings.autoPickBest)
            {
                return null;
            }

            return BestBuilder(map);
        }

        private Pawn BestBuilder(Map map)
        {
            int now = Find.TickManager.TicksGame;
            if (cachedBest != null
                && now - cachedBestTick < BestBuilderCacheTicks
                && IsUsable(cachedBest, map))
            {
                return cachedBest;
            }

            Pawn best = null;
            int bestLevel = -1;
            List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;
            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn p = colonists[i];
                if (!IsUsable(p, map)) continue;

                int level = ConstructionLevel(p);
                // 同级时保持原有顺序（先遍历到的优先），避免每次重算人选中飘。
                if (level > bestLevel)
                {
                    bestLevel = level;
                    best = p;
                }
            }

            cachedBest = best;
            cachedBestTick = now;
            return best;
        }

        /// <summary>
        /// 「此刻能不能指望他收尾」。
        /// 注意这里刻意不判「忙碌 / 睡觉 / 正在吃饭」—— 那些是暂时的，
        /// 让建筑在 99% 等一会儿是预期行为，不是卡死。
        /// </summary>
        public static bool IsUsable(Pawn pawn, Map map)
        {
            if (pawn == null || pawn.Dead || pawn.Destroyed) return false;
            if (!pawn.Spawned || pawn.Map != map) return false;
            if (pawn.Downed) return false;
            if (!CanConstruct(pawn)) return false;
            return true;
        }

        public static bool CanConstruct(Pawn pawn)
        {
            if (pawn.RaceProps != null && !pawn.RaceProps.Humanlike && !pawn.RaceProps.IsMechanoid)
            {
                return false;
            }

            // 机械体走 Overseer 系统，没有 workSettings；是否可建造交给原版去判。
            if (pawn.workSettings == null) return true;

            return pawn.workSettings.WorkIsActive(WorkTypeDefOf.Construction);
        }

        public static int ConstructionLevel(Pawn pawn)
        {
            if (pawn.skills == null) return 0;
            SkillRecord record = pawn.skills.GetSkill(SkillDefOf.Construction);
            return record?.Level ?? 0;
        }

        /// <summary>手动选人时用的候选列表：本图所有能建造的自由殖民者，按建造技能降序。</summary>
        public static List<Pawn> Candidates(Map map)
        {
            List<Pawn> result = new List<Pawn>();
            if (map == null) return result;

            List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;
            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn p = colonists[i];
                if (!p.Dead && !p.Downed && p.Spawned) result.Add(p);
            }

            result.Sort((a, b) =>
            {
                int cmp = ConstructionLevel(b).CompareTo(ConstructionLevel(a));
                if (cmp != 0) return cmp;
                return string.CompareOrdinal(a.LabelShort, b.LabelShort);
            });
            return result;
        }
    }
}
