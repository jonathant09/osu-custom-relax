using System.Collections.Generic;
using System.Linq;
using osu.Framework.Graphics;
using osu.Framework.Input.Bindings;
using osu.Framework.Localisation;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Legacy;
using osu.Game.Configuration;
using osu.Game.Overlays.Settings;
using osu.Game.Rulesets.Configuration;
using osu.Game.Rulesets.CustomRelax.Mods;
using osu.Game.Rulesets.Difficulty;
using osu.Game.Rulesets.Edit;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Osu;
using osu.Game.Rulesets.Osu.Beatmaps;
using osu.Game.Rulesets.Osu.Configuration;
using osu.Game.Rulesets.Osu.Difficulty;
using osu.Game.Rulesets.Osu.Edit;
using osu.Game.Rulesets.Osu.Mods;
using osu.Game.Rulesets.Osu.UI;
using osu.Game.Rulesets.Replays.Types;
using osu.Game.Rulesets.Scoring;
using osu.Game.Rulesets.UI;
using osu.Game.Scoring;
using osu.Game.Screens.Ranking.Statistics;
using osu.Game.Screens.RankingV2.Extended;
using osu.Game.Skinning;

namespace osu.Game.Rulesets.CustomRelax
{
    /// <summary>
    /// osu! standard, with the Relax mod replaced by <see cref="OsuModCustomRelax"/>.
    ///
    /// This is a separate ruleset that hands everything to a private osu! ruleset. It does not inherit
    /// <see cref="OsuRuleset"/>: that would make it a "legacy" ruleset to lazer, which registers those by online ID,
    /// and every custom ruleset has online ID -1. Then any other custom ruleset already in lazer's database (even one
    /// since uninstalled) stops this one from ever being added, without an error.
    /// </summary>
    public class CustomRelaxRuleset : Ruleset
    {
        private readonly OsuRuleset osu = new OsuRuleset();

        public override string Description => "osu! (Custom Relax)";

        // lazer identifies the ruleset by this. It was "osu-perfect-relax"; changing it makes lazer see a new ruleset,
        // so scores and settings saved under the old name have to be moved over in lazer's database.
        public override string ShortName => "osu-custom-relax";

        public override string PlayingVerb => osu.PlayingVerb;

        // Whatever the running lazer's osu! says. CURRENT_RULESET_API_VERSION would be fixed when this is compiled, and
        // lazer refuses a ruleset whose value isn't its own, so a lazer that bumps it would refuse this one even if
        // nothing it uses changed. Real incompatibilities still show up: lazer test-loads every ruleset at startup.
        public override string RulesetAPIVersionSupported => osu.RulesetAPIVersionSupported;

        // The Relax mod's hand, enlarged, with "RX" under it.
        public override Drawable CreateIcon() => new RelaxRulesetIcon();

        public override IEnumerable<Mod> GetModsFor(ModType type) => osu.GetModsFor(type).Select(swapRelax);
        public override IEnumerable<Mod> ConvertFromLegacyMods(LegacyMods mods) => osu.ConvertFromLegacyMods(mods).Select(swapRelax);
        public override LegacyMods ConvertToLegacyMods(Mod[] mods) => osu.ConvertToLegacyMods(mods);

        private static Mod swapRelax(Mod mod)
        {
            switch (mod)
            {
                case OsuModRelax:
                    return new OsuModCustomRelax();

                case MultiMod multi:
                    return new MultiMod(multi.Mods.Select(swapRelax).ToArray());

                default:
                    return mod;
            }
        }

        // Everything else is osu!'s. What gets this ruleset passed in is created here, so settings, key bindings and
        // scores are this ruleset's own; the rest is handed straight to osu!.
        public override DrawableRuleset CreateDrawableRulesetWith(IBeatmap beatmap, IReadOnlyList<Mod>? mods = null) => new DrawableOsuRuleset(this, beatmap, mods);
        public override IBeatmapConverter CreateBeatmapConverter(IBeatmap beatmap) => new OsuBeatmapConverter(beatmap, this);
        public override DifficultyCalculator CreateDifficultyCalculator(IWorkingBeatmap beatmap) => new OsuDifficultyCalculator(RulesetInfo, beatmap);
        public override IRulesetConfigManager CreateConfig(SettingsStore? settings) => new OsuRulesetConfigManager(settings, RulesetInfo);
        public override RulesetSettingsSubsection CreateSettings() => new OsuSettingsSubsection(this);
        public override HitObjectComposer CreateHitObjectComposer() => new OsuHitObjectComposer(this);

        public override IBeatmapProcessor CreateBeatmapProcessor(IBeatmap beatmap) => osu.CreateBeatmapProcessor(beatmap);
        public override ScoreProcessor CreateScoreProcessor() => osu.CreateScoreProcessor();
        public override HealthProcessor CreateHealthProcessor(double drainStartTime) => osu.CreateHealthProcessor(drainStartTime);
        public override ScoreMultiplierCalculator CreateScoreMultiplierCalculator(ScoreMultiplierContext context) => osu.CreateScoreMultiplierCalculator(context);
        public override PerformanceCalculator CreatePerformanceCalculator() => osu.CreatePerformanceCalculator();
        public override IBeatmapVerifier CreateBeatmapVerifier() => osu.CreateBeatmapVerifier();
        public override IConvertibleReplayFrame CreateConvertibleReplayFrame() => osu.CreateConvertibleReplayFrame();
        public override ISkin? CreateSkinTransformer(ISkin skin, IBeatmap beatmap) => osu.CreateSkinTransformer(skin, beatmap);
        public override IEnumerable<KeyBinding> GetDefaultKeyBindings(int variant = 0) => osu.GetDefaultKeyBindings(variant);

        public override IEnumerable<HitResult> GetValidHitResults() => osu.GetValidHitResults();
        public override LocalisableString GetDisplayNameForHitResult(HitResult result) => osu.GetDisplayNameForHitResult(result);
        public override StatisticItem[] CreateStatisticsForScore(ScoreInfo score, IBeatmap playableBeatmap) => osu.CreateStatisticsForScore(score, playableBeatmap);
        public override ExtendedRankingRulesetContent CreateStatisticsForResults(IScoreInfo score, IBeatmap playableBeatmap) => osu.CreateStatisticsForResults(score, playableBeatmap);

        public override BeatmapDifficulty GetAdjustedDisplayDifficulty(IBeatmapInfo beatmapInfo, IReadOnlyCollection<Mod> mods) => osu.GetAdjustedDisplayDifficulty(beatmapInfo, mods);
        public override IEnumerable<RulesetBeatmapAttribute> GetBeatmapAttributesForDisplay(IBeatmapInfo beatmapInfo, IReadOnlyCollection<Mod> mods) => osu.GetBeatmapAttributesForDisplay(beatmapInfo, mods);

        public override IEnumerable<Drawable> CreateEditorSetupSections() => osu.CreateEditorSetupSections();
        public override bool EditorShowScrollSpeed => osu.EditorShowScrollSpeed;
    }
}
