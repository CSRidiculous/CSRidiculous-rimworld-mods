using System.Runtime.CompilerServices;
using AncotLibrary;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace SprayTransferForWolfeinRace
{
    /// <summary>
    /// 让 Ancot 炮塔机械体在「连发进行中、当前目标已死亡」时把剩余子弹转向新目标。
    ///
    /// 为什么打 CompTick 而不是 Verb.TryCastNextBurstShot（Spray Transfer 的做法）：
    ///   Ancot 的 CompTurretGun_Custom 自己维护一套状态机（currentTarget / 预热 / 冷却）：
    ///     · CompTick 在 AttackVerb.state == Bursting 时直接 return，连发期间 comp 根本不再索敌；
    ///     · 目标死亡后尸体 Spawned 仍为 true，所以「forcedTarget 失效」的判定也不会触发；
    ///     · verb.currentTarget 与 comp.currentTarget 是两份数据，只改前者会导致弹道拐弯、
    ///       瞄准线与炮塔朝向留在尸体上。
    ///   所以必须在这一层做，并且三处一起改。
    ///
    /// 为什么用 comp 自己当索敌器：
    ///   CompTurretGun_Custom 实现了 IAttackTargetSearcher，且
    ///   CurrentEffectiveVerb => AttackVerb（正确那门炮的 verb）。
    ///   若改用 verb.caster（PawnOwner 机械体），Pawn.CurrentEffectiveVerb 会因为机械体
    ///   没装备远程武器而落到近战 verb（射程约 1.5 格），搜索结果必然是 null。
    /// </summary>
    [HarmonyPatch(typeof(CompTurretGun_Custom), nameof(CompTurretGun_Custom.CompTick))]
    internal static class Patch_CompTick_Retarget
    {
        /// <summary>两次索敌之间的最小间隔。搜不到目标时避免每个 tick 都全图扫一遍。</summary>
        private const int SearchIntervalTicks = 15;

        /// <summary>与 Ancot 自身索敌用的标志一致（0x120）：只挑可自动索敌的威胁目标。</summary>
        private const TargetScanFlags ScanFlags =
            TargetScanFlags.NeedAutoTargetable | TargetScanFlags.NeedThreat;

        /// <summary>Verse.Verb.currentTarget 是 protected 字段，只能走反射引用。</summary>
        private static readonly AccessTools.FieldRef<Verb, LocalTargetInfo> VerbCurrentTarget =
            AccessTools.FieldRefAccess<Verb, LocalTargetInfo>("currentTarget");

        private static readonly ConditionalWeakTable<CompTurretGun_Custom, SearchStamp> SearchStamps = new();

        private sealed class SearchStamp
        {
            public int Tick = -9999;
        }

        [HarmonyPrefix]
        private static void Prefix(CompTurretGun_Custom __instance)
        {
            Pawn owner = __instance.PawnOwner;
            if (owner == null || !owner.Spawned)
            {
                return;
            }

            // 只服务玩家阵营，避免顺手把来袭的敌方机械体也加强了。
            if (owner.Faction != Faction.OfPlayer)
            {
                return;
            }

            if (__instance.gun == null)
            {
                return;
            }

            Verb verb = __instance.AttackVerb;
            if (verb == null || verb.state != VerbState.Bursting)
            {
                return;
            }

            // 只在「目标当场死亡」时接管。活着的目标、以及玩家主动换目标都不干预。
            LocalTargetInfo current = __instance.currentTarget;
            Pawn currentPawn = current.Pawn;
            if (currentPawn == null || !currentPawn.Dead)
            {
                return;
            }

            int now = Find.TickManager.TicksGame;
            SearchStamp stamp = SearchStamps.GetOrCreateValue(__instance);
            if (now - stamp.Tick < SearchIntervalTicks)
            {
                return;
            }

            stamp.Tick = now;

            Thing next = AttackTargetFinder
                .BestShootTargetFromCurrentPosition(__instance, ScanFlags, null, 0f, 9999f)
                ?.Thing;
            if (next == null)
            {
                return;
            }

            LocalTargetInfo target = new LocalTargetInfo(next);

            // 换来的目标必须真的打得到，否则宁可继续打尸体也不要把子弹礼花放到射程外。
            if (!verb.CanHitTargetFrom(owner.Position, target))
            {
                return;
            }

            __instance.currentTarget = target;   // 瞄准线、炮塔朝向在 CompTick 里按它计算
            __instance.forcedTarget = LocalTargetInfo.Invalid; // 解掉对尸体的强制锁定
            VerbCurrentTarget(verb) = target;   // 剩余连发换目标
        }
    }
}
