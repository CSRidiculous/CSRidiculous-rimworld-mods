using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace QualityFinisher
{
    /// <summary>
    /// 模组设置（存于 ModSettings 文件，跨存档）。只放「玩家的偏好」，
    /// 不放任何指向存档对象的引用 —— 收尾者是存档内对象，归 <see cref="FinisherGameComponent"/> 管。
    /// </summary>
    public class QualityFinisherModSettings : ModSettings
    {
        /// <summary>总开关。</summary>
        public bool enabled = true;

        /// <summary>未指定收尾者时，自动取建造技能最高的殖民者。</summary>
        public bool autoPickBest = true;

        /// <summary>交棒阈值：建造进度达到该比例后，非收尾者停手。范围 0.90~0.99。</summary>
        public float threshold = 0.99f;

        /// <summary>
        /// 品质不达标自动拆除重建。默认关 —— 这不是免费的：
        /// 每次重建都要重新搬材料、重新施工，拆除只返还一部分材料。
        /// </summary>
        public bool autoRebuild = false;

        /// <summary>重建目标品质。低于它才拆。</summary>
        public QualityCategory minQuality = QualityCategory.Good;

        /// <summary>同一格最多重建几次；超过就保留现状，不再烧材料。</summary>
        public int maxRebuildAttempts = 3;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref enabled, "enabled", true);
            Scribe_Values.Look(ref autoPickBest, "autoPickBest", true);
            Scribe_Values.Look(ref threshold, "threshold", 0.99f);
            Scribe_Values.Look(ref autoRebuild, "autoRebuild", false);
            Scribe_Values.Look(ref minQuality, "minQuality", QualityCategory.Good);
            Scribe_Values.Look(ref maxRebuildAttempts, "maxRebuildAttempts", 3);
            base.ExposeData();
        }
    }

    public class QualityFinisherMod : Mod
    {
        public static QualityFinisherModSettings Settings;

        public QualityFinisherMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<QualityFinisherModSettings>();
        }

        public override string SettingsCategory()
        {
            return "QualityFinisher.SettingsCategory".Translate();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(inRect);

            // ---------- 收尾者 ----------
            listing.CheckboxLabeled(
                "QualityFinisher.Setting.Enabled".Translate(),
                ref Settings.enabled,
                "QualityFinisher.Setting.Enabled.Desc".Translate());

            listing.Gap(6f);

            listing.CheckboxLabeled(
                "QualityFinisher.Setting.AutoPick".Translate(),
                ref Settings.autoPickBest,
                "QualityFinisher.Setting.AutoPick.Desc".Translate());

            listing.Gap(10f);

            // 0.99 是默认值。允许调到 0.90，是因为有些玩家长工程宁可早点交棒，
            // 也不想让师傅干等；上限锁死 0.99 —— 1.00 会让建筑永远完不成。
            listing.Label("QualityFinisher.Setting.Threshold".Translate(Settings.threshold.ToString("P0")));
            Rect sliderRect = listing.GetRect(24f);
            float rawThreshold = Settings.threshold;
            float adjustedThreshold = Widgets.HorizontalSlider(
                sliderRect, rawThreshold, 0.90f, 0.99f, true,
                null, "90%", "99%", 0.01f);
            if (!Mathf.Approximately(rawThreshold, adjustedThreshold))
            {
                Settings.threshold = adjustedThreshold;
            }

            listing.Gap(6f);
            listing.Label("QualityFinisher.Setting.Hint".Translate(), -1f, "QualityFinisher.Setting.Hint.Desc".Translate());

            listing.Gap(10f);
            listing.GapLine();

            // ---------- 自动重建 ----------
            listing.CheckboxLabeled(
                "QualityFinisher.Setting.AutoRebuild".Translate(),
                ref Settings.autoRebuild,
                "QualityFinisher.Setting.AutoRebuild.Desc".Translate());

            if (Settings.autoRebuild)
            {
                listing.Gap(6f);

                Rect qualityRect = listing.GetRect(30f);
                if (Widgets.ButtonText(
                        qualityRect,
                        "QualityFinisher.Setting.MinQuality".Translate(Settings.minQuality.GetLabel())))
                {
                    OpenQualityMenu();
                }

                listing.Gap(6f);

                listing.Label("QualityFinisher.Setting.MaxAttempts".Translate(Settings.maxRebuildAttempts));
                Rect attemptsRect = listing.GetRect(22f);
                int rawAttempts = Settings.maxRebuildAttempts;
                float adjustedAttempts = Widgets.HorizontalSlider(
                    attemptsRect, rawAttempts, 1f, 10f, true, null, "1", "10", 1f);
                int roundedAttempts = Mathf.RoundToInt(adjustedAttempts);
                if (roundedAttempts != rawAttempts)
                {
                    Settings.maxRebuildAttempts = roundedAttempts;
                }

                listing.Gap(4f);
                listing.Label("QualityFinisher.Setting.RebuildCost".Translate(), -1f, "QualityFinisher.Setting.RebuildCost.Desc".Translate());
            }

            listing.End();
            base.DoSettingsWindowContents(inRect);
        }

        private static void OpenQualityMenu()
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            foreach (object value in Enum.GetValues(typeof(QualityCategory)))
            {
                QualityCategory category = (QualityCategory)value;
                QualityCategory chosen = category;
                string label = category.GetLabel();
                if (category == Settings.minQuality)
                {
                    label = "✔ " + label;
                }
                options.Add(new FloatMenuOption(label, () => Settings.minQuality = chosen));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
