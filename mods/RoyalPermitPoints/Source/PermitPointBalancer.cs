using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RoyalPermitPoints
{
    /// <summary>
    /// 重算「每个头衔授予多少许可点数」。
    ///
    /// 原版规则：皇家头衔的 permitPointsAwarded 是写死在 Def 里的固定值，
    /// 帝国五级头衔各 1 点，合计 5 点；而帝国可购买的许可有 12 个，买不全。
    ///
    /// 本模组不改许可本身（价格、解锁条件都不动），只在全部 Def 载入完成后，
    /// 把每个头衔的授予点数改成「该头衔新解锁的许可总价」：
    /// 于是升到某级时拿到的点数恰好能买下这一级新开的许可，满级时总数覆盖全部许可。
    ///
    /// 因为按 Def 实时计算，模组派系（沃芬 / Wolfein Allegiance 等）的独立头衔体系
    /// 与许可树同样会被覆盖。
    /// </summary>
    [StaticConstructorOnStartup]
    public static class PermitPointBalancer
    {
        static PermitPointBalancer()
        {
            // StaticConstructorOnStartup 在所有 Def（含其他模组的 Def 与 XML Patch）
            // 全部载入并解析完毕之后才执行，因此这里拿到的数据是最终态。
            try
            {
                RebalanceAll();
            }
            catch (Exception e)
            {
                Log.Error("[RoyalPermitPoints] Rebalance failed: " + e);
            }
        }

        private static void RebalanceAll()
        {
            List<FactionDef> factionDefs = DefDatabase<FactionDef>.AllDefsListForReading;
            for (int i = 0; i < factionDefs.Count; i++)
            {
                FactionDef factionDef = factionDefs[i];
                if (factionDef == null || !factionDef.HasRoyalTitles)
                {
                    continue;
                }
                RebalanceFaction(factionDef);
            }
        }

        private static void RebalanceFaction(FactionDef factionDef)
        {
            // 玩家可获得的头衔（Awardable，按 seniority 升序），点数只发在这些头衔上。
            List<RoyalTitleDef> titles = factionDef.RoyalTitlesAwardableInSeniorityOrderForReading;
            if (titles.NullOrEmpty())
            {
                return;
            }
            List<RoyalTitleDef> allTitles = factionDef.RoyalTitlesAllInSeniorityOrderForReading;

            // demand[title] = 该头衔新解锁的许可总价
            Dictionary<RoyalTitleDef, int> demand = new Dictionary<RoyalTitleDef, int>();
            int orphanCost = 0;
            int permitCount = 0;

            List<RoyalTitlePermitDef> permits = DefDatabase<RoyalTitlePermitDef>.AllDefsListForReading;
            for (int i = 0; i < permits.Count; i++)
            {
                RoyalTitlePermitDef permit = permits[i];
                if (permit == null || permit.permitPointCost <= 0)
                {
                    // 价格为 0 的许可（如三项贸易许可）不占用点数，也不出现在许可面板里
                    continue;
                }
                if (!InFaction(permit, factionDef, allTitles))
                {
                    continue;
                }
                permitCount++;

                RoyalTitleDef unlockAt = UnlockTitle(titles, permit.minTitle);
                if (unlockAt == null)
                {
                    // 解锁门槛高于本派系最高可获头衔：这部分点数无处可发，
                    // 计入最高头衔，保证满级时总量仍然足够。
                    orphanCost += permit.permitPointCost;
                    continue;
                }

                int sum;
                demand.TryGetValue(unlockAt, out sum);
                demand[unlockAt] = sum + permit.permitPointCost;
            }

            // 逐级推进，维持不变式：累计授予 ≥ 累计所需。
            // 某一级只需要补「累计所需 − 累计已授予」的缺口；
            // 该级原版点数若本来就多于缺口，则保留原值（多出来的点数会冲抵后面几级的需求）。
            int granted = 0;
            int cumulativeDemand = 0;
            bool changed = false;
            for (int i = 0; i < titles.Count; i++)
            {
                RoyalTitleDef title = titles[i];

                int required;
                demand.TryGetValue(title, out required);
                if (i == titles.Count - 1)
                {
                    required += orphanCost;
                }
                cumulativeDemand += required;

                int shortfall = cumulativeDemand - granted;
                if (shortfall > title.permitPointsAwarded)
                {
                    title.permitPointsAwarded = shortfall;
                    changed = true;
                }
                granted += title.permitPointsAwarded;
            }

            if (changed)
            {
                Log.Message("[RoyalPermitPoints] " + factionDef.defName + ": " + permitCount
                    + " permits, " + granted + " permit points across " + titles.Count + " titles.");
            }
        }

        /// <summary>该许可是否属于此派系。</summary>
        private static bool InFaction(RoyalTitlePermitDef permit, FactionDef factionDef, List<RoyalTitleDef> allTitles)
        {
            if (permit.faction != null)
            {
                return permit.faction == factionDef;
            }
            // 未声明 faction 的许可对所有派系可见，按 minTitle 归入所属头衔体系。
            return permit.minTitle != null && allTitles != null && allTitles.Contains(permit.minTitle);
        }

        /// <summary>该许可最早在哪个「可获头衔」上解锁（按 seniority 比较，与原版判定一致）。</summary>
        private static RoyalTitleDef UnlockTitle(List<RoyalTitleDef> titles, RoyalTitleDef minTitle)
        {
            if (minTitle == null)
            {
                // 未设门槛：从头衔体系的第一级起可买
                return titles[0];
            }
            for (int i = 0; i < titles.Count; i++)
            {
                if (titles[i].seniority >= minTitle.seniority)
                {
                    return titles[i];
                }
            }
            return null;
        }
    }
}
