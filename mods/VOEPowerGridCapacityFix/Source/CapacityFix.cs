using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using VOEPowerGrid;

namespace VOEPowerGridCapacityFix
{
    /// <summary>
    /// 发电据点「建筑容量」判定的修正补丁。
    ///
    /// 上游（VOE: Power Grid）有三处问题，全部绕在同一个量上：
    ///   maxStructureAmount = BaseBuildingCapacity + 总建造技能 × BuildingCapacityPerSkill × terrainCapacityMultiplier
    ///
    /// ① 判定时机错位：SpawnSetup 里 base.SpawnSetup() 会虚调用到子类的 RecachePawnTraits，
    ///    后者内部直接 CheckStructureAmount()；此刻 CalculateTerrainMultiplier() 还没执行，
    ///    terrainCapacityMultiplier 仍是字段初值 1f（它不写进存档）。于是读档瞬间用 1.0 倍容量
    ///    去比对，山地 1.5 倍补正的那部分全部被判超载，建筑被逐台停机并弹 Overload 信，
    ///    而且这个停机是写回存档的永久修改。
    /// ② 运算优先级：地形乘数只乘技能项，不乘设置里的基础容量。
    /// ③ 超容即自动停机：玩家没有决定权，且停机后除了再花材料造一台之外无法重启。
    ///
    /// 本补丁分别对应：
    ///   ① SpawnSetup 前缀 —— 先把地形系数算准，再让上游那套流程跑；
    ///   ② maxStructureAmount 取值后置 —— 改成 (基础 + 技能项) × 地形；
    ///   ③ CheckStructureAmount 前缀返回 false —— 不再自动停机、不再弹超载信，
    ///      超容与否交由 Power Grid 页签的 +/- 按钮手动控制（+ 仍受修正后的容量上限约束）。
    ///
    /// 不写任何 Scribe 键、不改 defName / thingClass，无存档契约风险。
    /// </summary>
    [StaticConstructorOnStartup]
    public static class Bootstrap
    {
        static Bootstrap()
        {
            Harmony harmony = new Harmony("rimworld.csr.voepowergridcapacityfix");
            try
            {
                harmony.PatchAll();
                Log.Message("[VOEPowerGridCapacityFix] applied: terrain-first capacity, base capacity under terrain multiplier, no auto-shutdown");
            }
            catch (Exception e)
            {
                Log.Error("[VOEPowerGridCapacityFix] patching failed: " + e);
            }
        }
    }

    /// <summary>
    /// ① 让地形系数在任何容量判定之前就绪。
    ///
    /// SpawnSetup 内的执行顺序是：base.SpawnSetup()（→ RecachePawnTraits → CheckStructureAmount）
    /// 之后才 CalculateTerrainMultiplier()。前缀插在最前面，把顺序掰正。
    /// 方法幂等，重复调用只是重算一遍字典查表。
    /// </summary>
    [HarmonyPatch(typeof(Outpost_PowerGrid), nameof(Outpost_PowerGrid.SpawnSetup))]
    internal static class Patch_SpawnSetup
    {
        private static void Prefix(Outpost_PowerGrid __instance)
        {
            TerrainMultiplier.Refresh(__instance);
        }
    }

    /// <summary>
    /// ③ 取消「超容自动停机」。
    ///
    /// 原实现：currentStructureAmount > maxStructureAmount 时循环 ActiveBuildingsCounter.count--，
    /// 循环完还发一封 Overload 信。前缀返回 false 即整段跳过：
    /// 建筑保持运行，页签里显示 已用/上限，玩家自己按 -/+ 调整。
    /// </summary>
    [HarmonyPatch(typeof(Outpost_PowerGrid), nameof(Outpost_PowerGrid.CheckStructureAmount))]
    internal static class Patch_CheckStructureAmount
    {
        private static bool Prefix()
        {
            return false;
        }
    }

    /// <summary>
    /// ② 修正 maxStructureAmount 的运算优先级。
    ///
    /// 上游：Base + 技能 × 系数 × 地形（地形只放大技能项）
    /// 本补丁：(Base + 技能 × 系数) × 地形
    /// 属性只有 getter，直接重算 __result，避免整套逻辑复制粘贴带来的漂移。
    /// </summary>
    [HarmonyPatch]
    internal static class Patch_MaxStructureAmount
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.PropertyGetter(typeof(Outpost_PowerGrid), "maxStructureAmount");
        }

        private static void Postfix(Outpost_PowerGrid __instance, ref float __result)
        {
            VOEPowerGrid_Settings settings = VOEPowerGrid_Mod.Settings;
            if (settings == null)
            {
                return;
            }

            float skillPart = __instance.TotalSkill(SkillDefOf.Construction) * settings.BuildingCapacityPerSkill;
            __result = ((float)settings.BaseBuildingCapacity + skillPart) * __instance.terrainCapacityMultiplier;
        }
    }

    internal static class TerrainMultiplier
    {
        /// <summary>
        /// 安全地重算地形系数：物件还没落到地块上（读档早期、Tile 无效）时直接放弃，
        /// 由后续的 SpawnSetup 再算一次；任何异常只记一次日志，绝不打断上游流程。
        /// </summary>
        public static void Refresh(Outpost_PowerGrid outpost)
        {
            try
            {
                if (!outpost.Tile.Valid)
                {
                    return;
                }

                outpost.CalculateTerrainMultiplier();
            }
            catch (Exception e)
            {
                Log.ErrorOnce("[VOEPowerGridCapacityFix] terrain multiplier refresh failed: " + e, 0x5A17E001);
            }
        }
    }
}
