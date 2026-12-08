using System.Collections.Generic;
using System.Linq;
using osu.Framework.Graphics;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Osu;
using osu.Game.Rulesets.Osu.Mods;
using osu.Game.Rulesets.CustomRelax.Mods;

namespace osu.Game.Rulesets.CustomRelax
{
    /// <summary>
    /// osu! standard, with the Relax mod replaced by <see cref="OsuModCustomRelax"/>.
    /// </summary>
    public class CustomRelaxRuleset : OsuRuleset
    {
        public CustomRelaxRuleset()
        {
            // OsuRuleset is a legacy ruleset with online ID 0. Clear it, so lazer registers this as its own
            // custom ruleset instead of a duplicate of osu!.
            RulesetInfo.OnlineID = -1;
        }

        public override string Description => "osu! (Custom Relax)";

        // lazer identifies the ruleset by this. It was "osu-perfect-relax"; changing it makes lazer see a new ruleset,
        // so scores and settings saved under the old name have to be moved over in lazer's database.
        public override string ShortName => "osu-custom-relax";

        // The Relax mod's hand, enlarged, with "RX" under it.
        public override Drawable CreateIcon() => new RelaxRulesetIcon();

        public override IEnumerable<Mod> GetModsFor(ModType type) => base.GetModsFor(type).Select(swapRelax);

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
    }
}
