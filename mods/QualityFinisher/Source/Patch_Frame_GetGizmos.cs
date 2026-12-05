using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace QualityFinisher
{
    /// <summary>
    /// ③ 有品质建筑上的「收尾者」按钮。
    ///
    /// 两个入口：
    ///   · <see cref="Patch_Frame_GetGizmos"/> —— 半成品（Frame），建造进行中；
    ///   · <see cref="Patch_BlueprintBuild_GetGizmos"/> —— 刚画下的蓝图。
    ///
    /// 为什么要两个：`Frame` 和 `Blueprint_Build` 各自 override 了 `GetGizmos`，
    /// 是两条独立的调用链，patch 一个不会覆盖另一个。只打 Frame 的话，
    /// 玩家必须等到材料搬齐、蓝图变成半成品才能点 —— 画完蓝图时反而找不到入口。
    ///
    /// 选人放在这里而不是模组设置里，是因为模组设置窗口没有现成的 Pawn 选择控件。
    /// 设置的是全局值，按钮文案里会体现。
    /// </summary>
    [HarmonyPatch(typeof(Frame), nameof(Frame.GetGizmos))]
    internal static class Patch_Frame_GetGizmos
    {
        private static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Frame __instance)
        {
            foreach (Gizmo gizmo in __result)
            {
                yield return gizmo;
            }

            if (__instance.Faction != Faction.OfPlayer) yield break;
            if (!FinisherLogic.HasQuality(__instance)) yield break;

            yield return FinisherGizmo.Make(__instance.Map);
        }
    }

    [HarmonyPatch(typeof(Blueprint_Build), nameof(Blueprint_Build.GetGizmos))]
    internal static class Patch_BlueprintBuild_GetGizmos
    {
        private static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Blueprint_Build __instance)
        {
            foreach (Gizmo gizmo in __result)
            {
                yield return gizmo;
            }

            if (__instance.Faction != Faction.OfPlayer) yield break;
            if (!FinisherLogic.HasQuality(__instance)) yield break;

            yield return FinisherGizmo.Make(__instance.Map);
        }
    }

    /// <summary>两个入口共用的按钮与选人菜单。</summary>
    internal static class FinisherGizmo
    {
        public static Gizmo Make(Map map)
        {
            Command_Action command = new Command_Action
            {
                icon = TexButton.Rename,
                defaultLabel = CurrentLabel(map),
                defaultDesc = "QualityFinisher.Gizmo.Desc".Translate(FinisherLogic.Threshold.ToString("P0")),
                action = () => OpenMenu(map)
            };
            return command;
        }

        private static string CurrentLabel(Map map)
        {
            if (!FinisherLogic.Enabled)
            {
                return "QualityFinisher.Gizmo.Disabled".Translate();
            }

            FinisherGameComponent comp = FinisherGameComponent.Get();
            if (comp == null)
            {
                return "QualityFinisher.Gizmo.None".Translate();
            }

            Pawn designated = comp.Designated;
            if (designated != null)
            {
                return "QualityFinisher.Gizmo.Label".Translate(designated.LabelShortCap);
            }

            Pawn auto = comp.ResolveFor(map);
            if (auto != null)
            {
                return "QualityFinisher.Gizmo.Auto".Translate(auto.LabelShortCap);
            }

            return "QualityFinisher.Gizmo.None".Translate();
        }

        private static void OpenMenu(Map map)
        {
            FinisherGameComponent comp = FinisherGameComponent.Get();
            if (comp == null) return;

            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption("QualityFinisher.Menu.Auto".Translate(), () => comp.Designated = null)
            };

            List<Pawn> candidates = FinisherGameComponent.Candidates(map);
            Pawn current = comp.Designated;

            for (int i = 0; i < candidates.Count; i++)
            {
                Pawn pawn = candidates[i];
                string label = pawn.LabelShortCap + "  (" + "QualityFinisher.Menu.Skill".Translate() +
                               " " + FinisherGameComponent.ConstructionLevel(pawn) + ")";
                if (pawn == current)
                {
                    label = "✔ " + label;
                }
                Pawn chosen = pawn;
                options.Add(new FloatMenuOption(label, () => comp.Designated = chosen));
            }

            if (candidates.Count == 0)
            {
                options.Add(new FloatMenuOption("QualityFinisher.Menu.NoCandidates".Translate(), null));
            }

            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
