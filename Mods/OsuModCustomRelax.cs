// Based on osu!lazer's OsuModRelax (MIT licence, ppy Pty Ltd), including the "Perfect timing" setting
// from https://github.com/ppy/osu/pull/34350.
//
// The differences: a Timing dropdown replaces the "Perfect timing" checkbox, and an "Earliest tap" setting replaces
// the fixed 12 ms lead-in (RELAX_LENIENCY) in every mode.
// - Perfect: hits land exactly "Earliest tap" ms before each object's start time (0 = exactly on time).
// - Random: each circle is tapped at a random offset from a normal distribution, kept inside its 300 window.
// - 300 window only: like Normal, but never taps outside the 300 window.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using osu.Framework.Bindables;
using osu.Framework.Localisation;
using osu.Framework.Utils;
using osu.Game.Configuration;
using osu.Game.Overlays.Settings;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Objects;
using osu.Game.Rulesets.Objects.Types;
using osu.Game.Rulesets.Osu;
using osu.Game.Rulesets.Osu.Mods;
using osu.Game.Rulesets.Osu.Objects;
using osu.Game.Rulesets.Osu.Objects.Drawables;
using osu.Game.Rulesets.Osu.UI;
using osu.Game.Rulesets.Replays;
using osu.Game.Rulesets.Scoring;
using osu.Game.Rulesets.UI;
using osu.Game.Screens.Play;
using static osu.Game.Input.Handlers.ReplayInputHandler;

namespace osu.Game.Rulesets.CustomRelax.Mods
{
    public class OsuModCustomRelax : ModRelax, IUpdatableByPlayfield, IApplicableToDrawableRuleset<OsuHitObject>, IApplicableToPlayer, IHasNoTimedInputs
    {
        [SettingSource("Timing", "Normal: taps when hovering, like Relax. Perfect: taps every circle at the Earliest tap time. Random: taps at a random time inside the 300 window. 300 window only: like Normal, but never taps outside the 300 window.")]
        public Bindable<RelaxTiming> Timing { get; } = new Bindable<RelaxTiming>();

        [SettingSource("Earliest tap", "How many ms early to tap (12 is lazer's default, 0 is exactly on time). Normal, 300 window only: the earliest a circle under the cursor is tapped. Perfect: when every circle is tapped. Random: the centre of the distribution; taps are still kept inside the 300 window, which pulls a wide spread back toward 0.")]
        public BindableFloat EarliestTap { get; } = new BindableFloat(RELAX_LENIENCY)
        {
            MinValue = 0,
            MaxValue = RELAX_LENIENCY,
            Precision = 1,
        };

        [SettingSource("Random spread", "Random timing only: standard deviation of the tap offset, as a fraction of the 300 hit window.")]
        public BindableDouble Spread { get; } = new BindableDouble(0.4)
        {
            MinValue = 0.1,
            MaxValue = 1,
            Precision = 0.05,
        };

        [SettingSource("Seed", "Random timing only: use a custom seed instead of a random one.", SettingControlType = typeof(SettingsNumberBox))]
        public Bindable<int?> Seed { get; } = new Bindable<int?>();

        private bool randomTiming => Timing.Value == RelaxTiming.Random;

        /// <summary>
        /// Wherever the cursor is, taps are placed by time (Perfect, Random) and sliders are held for their whole length.
        /// </summary>
        private bool timed => Timing.Value is RelaxTiming.Perfect or RelaxTiming.Random;

        public override LocalisableString Description => @"You don't need to click. Give your clicking/tapping fingers a break from the heat of things.";

        public override Type[] IncompatibleMods => base.IncompatibleMods.Concat(incompatibleMods).ToArray();

        // Looked up by name: Magnetised was internal in older lazer versions, so referencing it directly would stop
        // the ruleset building (and loading) for them.
        private static readonly Type[] incompatibleMods = new[]
        {
            typeof(OsuModAutopilot),
            typeof(OsuRuleset).Assembly.GetType("osu.Game.Rulesets.Osu.Mods.OsuModMagnetised"),
            typeof(OsuModAlternate),
            typeof(OsuModSingleTap),
        }.OfType<Type>().ToArray();

        /// <summary>
        /// lazer's Relax lead-in: how early before a hitobject's start time to start considering it.
        /// Here it is the default and the maximum of <see cref="EarliestTap"/>.
        /// </summary>
        public const float RELAX_LENIENCY = 12;

        /// <summary>
        /// How early before a hitobject's start time to start considering it with Random timing.
        /// At least as wide as any 300 window (80 ms at OD 0), since taps can be that early.
        /// </summary>
        public const float RANDOM_LOOKAHEAD = 100;

        /// <summary>
        /// Random timing: the smallest gap between two taps, so a tap never comes before the previous circle's.
        /// </summary>
        public const double MIN_TAP_GAP = 1;

        private readonly Dictionary<HitObject, double> randomTapTimes = new Dictionary<HitObject, double>();
        private double lastRandomTapTime = double.MinValue;
        private Random rng = null!;

        private bool isDownState;
        private bool wasLeft;
        private double previousTime;

        private OsuInputManager osuInputManager = null!;

        private ReplayState<OsuAction> state = null!;
        private double lastStateChangeTime;

        private DrawableOsuRuleset ruleset = null!;
        private IPressHandler pressHandler = null!;

        private bool hasReplay;
        private bool legacyReplay;

        public void ApplyToDrawableRuleset(DrawableRuleset<OsuHitObject> drawableRuleset)
        {
            ruleset = (DrawableOsuRuleset)drawableRuleset;

            // grab the input manager for future use.
            osuInputManager = ruleset.KeyBindingInputManager;

            if (randomTiming)
            {
                // Stored with the score's mod settings, so the same seed gives the same taps.
                Seed.Value ??= RNG.Next();
                rng = new Random(Seed.Value.Value);
            }
        }

        public void ApplyToPlayer(Player player)
        {
            if (osuInputManager.ReplayInputHandler != null)
            {
                hasReplay = true;

                Debug.Assert(ruleset.ReplayScore != null);
                legacyReplay = ruleset.ReplayScore.ScoreInfo.IsLegacyScore;

                pressHandler = legacyReplay ? new LegacyReplayPressHandler(this) : new PressHandler(this);

                return;
            }

            pressHandler = new PressHandler(this);
            osuInputManager.AllowGameplayInputs = false;
        }

        public void Update(Playfield playfield)
        {
            if (hasReplay && !legacyReplay)
                return;

            bool requiresHold = false;
            bool requiresHit = false;

            double time = playfield.Clock.CurrentTime;

            // Normal, 300 window only, Perfect: nothing is considered more than Earliest tap ms before its start time.
            // Random: a lead-in as wide as the 300 window, since taps can be that early.
            float leniency = randomTiming ? RANDOM_LOOKAHEAD : EarliestTap.Value;

            foreach (var h in playfield.HitObjectContainer.AliveObjects.OfType<DrawableOsuHitObject>())
            {
                // we are not yet close enough to the object.
                if (time < h.HitObject.StartTime - leniency)
                    break;

                // already hit or beyond the hittable end time.
                if (h.IsHit || (h.HitObject is IHasDuration hasEnd && time > hasEnd.EndTime))
                    continue;

                switch (h)
                {
                    case DrawableHitCircle circle:
                        handleHitCircle(circle);
                        break;

                    case DrawableSlider slider:
                        // Handles cases like "2B" beatmaps, where sliders may be overlapping and simply holding is not enough.
                        if (!slider.HeadCircle.IsHit)
                            handleHitCircle(slider.HeadCircle);

                        // Perfect and Random hold every slider for its whole length, wherever the cursor is.
                        // Random starts holding only once the head's tap time has come, since the lead-in
                        // starts looking at the slider early and an early hold would press too soon.
                        if (randomTiming)
                            requiresHold |= slider.HeadCircle.IsHit || time >= getRandomTapTime(slider.HeadCircle);
                        else
                            requiresHold |= timed || slider.SliderInputManager.IsMouseInFollowArea(slider.Tracking.Value);
                        break;

                    case DrawableSpinner spinner:
                        // Random: don't press before the spinner starts, as the lead-in looks at it early.
                        if (randomTiming && time < spinner.HitObject.StartTime)
                            break;

                        requiresHold |= spinner.HitObject.SpinsRequired > 0;
                        break;
                }
            }

            if (requiresHit)
            {
                changeState(false);
                changeState(true);
            }

            if (requiresHold)
                changeState(true);
            else if (isDownState && time - lastStateChangeTime > AutoGenerator.KEY_UP_DELAY)
                changeState(false);

            previousTime = time;

            void handleHitCircle(DrawableHitCircle circle)
            {
                if (timed)
                {
                    // Perfect: click on the frame that crosses Earliest tap ms before the object's start time, wherever the cursor is.
                    // Random: the same, but at the circle's random tap time.
                    double tapTime = randomTiming ? getRandomTapTime(circle) : circle.HitObject.StartTime - EarliestTap.Value;

                    if (previousTime < tapTime && time >= tapTime)
                        requiresHit = true;

                    return;
                }

                // Wait until the cursor is hovering over the circle before we click.
                if (!circle.HitArea.IsHovered)
                    return;

                Debug.Assert(circle.HitObject.HitWindows != null);
                double offset = time - circle.HitObject.StartTime;

                // 300 window only: tap only while a tap would be a 300. Arriving later than that means no tap (a miss),
                // where Normal would still tap for a 100 or 50.
                if (Timing.Value == RelaxTiming.GreatWindowOnly)
                    requiresHit |= circle.HitObject.HitWindows.ResultFor(offset) == HitResult.Great;
                else
                    requiresHit |= circle.HitObject.HitWindows.CanBeHit(offset);
            }

            void changeState(bool down)
            {
                if (isDownState == down)
                    return;

                isDownState = down;
                lastStateChangeTime = time;

                state = new ReplayState<OsuAction>
                {
                    PressedActions = new List<OsuAction>()
                };

                if (down)
                {
                    pressHandler.HandlePress(wasLeft);
                    wasLeft = !wasLeft;
                }
                else
                {
                    pressHandler.HandleRelease(wasLeft);
                }
            }
        }

        /// <summary>
        /// Random timing: when to tap this circle. Picked the first time the circle is looked at, which is in
        /// start-time order, and kept after that.
        /// </summary>
        private double getRandomTapTime(DrawableHitCircle circle)
        {
            if (randomTapTimes.TryGetValue(circle.HitObject, out double tapTime))
                return tapTime;

            Debug.Assert(circle.HitObject.HitWindows != null);
            double window = circle.HitObject.HitWindows.WindowFor(HitResult.Great);

            // Centred Earliest tap ms early, but always inside the 300 window (±window from the start time).
            tapTime = circle.HitObject.StartTime + nextTruncatedNormal(-EarliestTap.Value, Spread.Value * window, window);

            // Push-forward guard: never tap before the previous circle's tap, or that tap would hit (or notelock on)
            // the wrong circle. This can't cascade: lateness carried over shrinks by the circles' spacing each time,
            // so a tap never ends up later than its own 300 window.
            tapTime = Math.Max(tapTime, lastRandomTapTime + MIN_TAP_GAP);

            lastRandomTapTime = tapTime;
            randomTapTimes[circle.HitObject] = tapTime;
            return tapTime;
        }

        /// <summary>
        /// A normal sample with mean <paramref name="mean"/> and standard deviation <paramref name="sigma"/>, drawn again until it is within ±<paramref name="limit"/>.
        /// </summary>
        private double nextTruncatedNormal(double mean, double sigma, double limit)
        {
            if (limit <= 0)
                return 0;

            if (sigma <= 0)
                return Math.Clamp(mean, -limit, limit);

            while (true)
            {
                // Box-Muller.
                double u1 = 1 - rng.NextDouble();
                double u2 = rng.NextDouble();
                double sample = mean + sigma * Math.Sqrt(-2 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2);

                if (Math.Abs(sample) <= limit)
                    return sample;
            }
        }

        private interface IPressHandler
        {
            void HandlePress(bool wasLeft);
            void HandleRelease(bool wasLeft);
        }

        private class PressHandler : IPressHandler
        {
            private readonly OsuModCustomRelax mod;

            public PressHandler(OsuModCustomRelax mod)
            {
                this.mod = mod;
            }

            public void HandlePress(bool wasLeft)
            {
                mod.state.PressedActions.Add(wasLeft ? OsuAction.LeftButton : OsuAction.RightButton);
                mod.state.Apply(mod.osuInputManager.CurrentState, mod.osuInputManager);
            }

            public void HandleRelease(bool wasLeft)
            {
                mod.state.Apply(mod.osuInputManager.CurrentState, mod.osuInputManager);
            }
        }

        // legacy replays do not contain key-presses with Relax mod, so they need to be triggered by themselves.
        private class LegacyReplayPressHandler : IPressHandler
        {
            private readonly OsuModCustomRelax mod;

            public LegacyReplayPressHandler(OsuModCustomRelax mod)
            {
                this.mod = mod;
            }

            public void HandlePress(bool wasLeft)
            {
                mod.osuInputManager.KeyBindingContainer.TriggerPressed(wasLeft ? OsuAction.LeftButton : OsuAction.RightButton);
            }

            public void HandleRelease(bool wasLeft)
            {
                // this intentionally releases right when `wasLeft` is true because `wasLeft` is set at point of press and not at point of release
                mod.osuInputManager.KeyBindingContainer.TriggerReleased(wasLeft ? OsuAction.RightButton : OsuAction.LeftButton);
            }
        }
    }

    public enum RelaxTiming
    {
        [Description("Normal")]
        Normal,

        [Description("Perfect")]
        Perfect,

        [Description("Random (300 window)")]
        Random,

        // Added after the others so saved settings keep their meaning: the values may be stored as numbers.
        [Description("300 window only")]
        GreatWindowOnly,
    }
}
