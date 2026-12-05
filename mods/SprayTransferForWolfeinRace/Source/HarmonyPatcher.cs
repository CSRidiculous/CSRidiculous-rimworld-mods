using System.Reflection;
using HarmonyLib;
using Verse;

namespace SprayTransferForWolfeinRace
{
    /// <summary>
    /// 启动时打补丁，并做一次前置自检。
    /// 自检的意义：Ancot Library 一旦改动 CompTick 或 Verb.currentTarget 的名字，
    /// 补丁会静默失效（游戏不报错、但功能没了）。这里显式把它变成一条红字。
    /// </summary>
    [StaticConstructorOnStartup]
    public static class HarmonyPatcher
    {
        internal const string LogTag = "[SprayTransferForWolfeinRace]";

        private const string HarmonyId = "CSR.SprayTransferForWolfeinRace";

        static HarmonyPatcher()
        {
            if (AccessTools.Field(typeof(Verb), "currentTarget") == null)
            {
                Log.Error($"{LogTag} 找不到 Verse.Verb.currentTarget 字段（游戏版本可能已变更），补丁未启用。");
                return;
            }

            if (AccessTools.Method(typeof(AncotLibrary.CompTurretGun_Custom),
                    nameof(AncotLibrary.CompTurretGun_Custom.CompTick)) == null)
            {
                Log.Error($"{LogTag} 找不到 AncotLibrary.CompTurretGun_Custom.CompTick（Ancot Library 可能已更新），补丁未启用。");
                return;
            }

            new Harmony(HarmonyId).PatchAll(Assembly.GetExecutingAssembly());
            Log.Message($"{LogTag} 已启用：Ancot 炮塔机械体在连发中目标死亡时自动转移火力。");
        }
    }
}
