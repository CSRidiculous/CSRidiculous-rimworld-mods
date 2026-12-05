using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace QualityFinisher
{
    /// <summary>
    /// ④ 品质不达标 → 自动拆除重建，直到达标或用尽重试次数。
    ///
    /// 实现方式与 QualityBuilder 一致，而且这一点值得说明：**不自己 Destroy + 重放蓝图**，
    /// 而是往建筑上挂一个原版的「拆除」标记，让小人正常去拆。
    /// 好处是复用原版的工作量、材料返还、拆除动画与音效 —— 玩家看到的是「东西被拆了」，
    /// 而不是「凭空消失又冒出来」。拆完之后在 FinishedRemoving 的后置里补回蓝图，
    /// 循环自然继续，新蓝图还会再次走 99% 收尾者那套流程。
    /// </summary>
    [HarmonyPatch(typeof(Frame), nameof(Frame.CompleteConstruction))]
    internal static class Patch_Frame_CompleteConstruction
    {
        private sealed class Ctx
        {
            public Map map;
            public IntVec3 pos;
        }

        private static void Prefix(Frame __instance, out Ctx __state)
        {
            // CompleteConstruction 内部会先 Destroy 掉 frame 再 Spawn 新建筑，
            // 到 Postfix 时 __instance 已经脱离地图，Position 不可靠。前缀先记下来。
            __state = new Ctx { map = __instance.Map, pos = __instance.Position };
        }

        private static void Postfix(Ctx __state)
        {
            if (__state?.map == null) return;
            try
            {
                RebuildLogic.OnConstructionComplete(__state.map, __state.pos);
            }
            catch (Exception e)
            {
                Log.ErrorOnce("[QualityFinisher] rebuild check error: " + e, 740312);
            }
        }
    }

    [HarmonyPatch(typeof(JobDriver_Deconstruct), "FinishedRemoving")]
    internal static class Patch_JobDriver_Deconstruct_FinishedRemoving
    {
        private static void Postfix(JobDriver_Deconstruct __instance)
        {
            try
            {
                RebuildLogic.OnDeconstructFinished(__instance);
            }
            catch (Exception e)
            {
                Log.ErrorOnce("[QualityFinisher] blueprint restore error: " + e, 740313);
            }
        }
    }

    public static class RebuildLogic
    {
        /// <summary>一次建筑完工之后：品质是否达标？不达标就挂拆除标记。</summary>
        public static void OnConstructionComplete(Map map, IntVec3 pos)
        {
            QualityFinisherModSettings settings = QualityFinisherMod.Settings;
            if (settings == null || !settings.autoRebuild) return;

            RebuildMemory memory = RebuildMemory.Get(map);
            if (memory == null) return;

            Building built = FindQualityBuilding(map, pos);
            if (built == null) return;

            CompQuality quality = built.TryGetComp<CompQuality>();
            if (quality == null) return;

            if (quality.Quality >= settings.minQuality)
            {
                memory.ResetAttempts(pos);
                return;
            }

            // 不可拆除的建筑（部分 mod 加的）走不了「拆了重来」这条路，直接放行。
            if (built.def.building == null || !built.def.building.IsDeconstructible)
            {
                memory.ResetAttempts(pos);
                return;
            }

            int attempts = memory.IncrementAttempts(pos);
            if (attempts > settings.maxRebuildAttempts)
            {
                memory.ResetAttempts(pos);
                Messages.Message(
                    "QualityFinisher.RebuildGaveUp".Translate(
                        built.LabelShort, quality.Quality.GetLabel(), settings.maxRebuildAttempts),
                    built, MessageTypeDefOf.NegativeEvent);
                return;
            }

            memory.MarkPending(pos, built.thingIDNumber);
            map.designationManager.AddDesignation(new Designation(built, DesignationDefOf.Deconstruct));
        }

        /// <summary>一次拆除结束之后：如果这次拆除是我们挂的，就在原位补回蓝图。</summary>
        public static void OnDeconstructFinished(JobDriver_Deconstruct driver)
        {
            Job job = driver?.job;
            Thing target = job?.targetA.Thing;
            if (target == null) return;

            // 已销毁的 thing 上 Map 可能已经清空，退回拆除者的地图。
            Map map = target.Map ?? driver.pawn?.Map;
            if (map == null) return;

            RebuildMemory memory = RebuildMemory.Get(map);
            if (memory == null) return;

            IntVec3 cell = job.targetA.Cell;

            // thingID 对不上就不是我们挂的拆除，原样退出 ——
            // 否则玩家手动拆掉的东西会被强行重建，变成删不掉的建筑。
            if (!memory.TryConsumePending(cell, target.thingIDNumber)) return;

            // 二次确认品质：玩家可能在这期间改了阈值或关掉了自动重建。
            QualityFinisherModSettings settings = QualityFinisherMod.Settings;
            if (settings == null || !settings.autoRebuild) return;

            CompQuality quality = target.TryGetComp<CompQuality>();
            if (quality != null && quality.Quality >= settings.minQuality) return;

            Rot4 rotation = target.Rotation;
            ThingDef stuff = target.Stuff;
            ThingDef def = target.def;
            Precept_ThingStyle styleSource = target.StyleSourcePrecept;
            ThingStyleDef styleDef = target.StyleDef;

            map.reservationManager.ReleaseAllForTarget(target);

            GenConstruct.PlaceBlueprintForBuild(
                def, cell, map, rotation, Faction.OfPlayer, stuff, styleSource, styleDef);
        }

        private static Building FindQualityBuilding(Map map, IntVec3 pos)
        {
            if (!pos.InBounds(map)) return null;

            List<Thing> things = map.thingGrid.ThingsListAt(pos);
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i] is Building building && building.TryGetComp<CompQuality>() != null)
                {
                    return building;
                }
            }
            return null;
        }
    }
}
