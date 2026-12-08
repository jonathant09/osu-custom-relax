using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.Textures;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osuTK;

namespace osu.Game.Rulesets.CustomRelax
{
    /// <summary>
    /// The ruleset icon: the Relax mod's hand with "RX" under it, in a square the size of the built-in ruleset icons.
    /// </summary>
    /// <remarks>
    /// lazer's Relax icon texture is 120x84 with the hand taking only 47x62 of it, so used as-is it looks about half the
    /// size of the other ruleset icons. Here the texture is scaled and placed so the hand itself fills the top of the
    /// square. Everything is white, so the toolbar's own tint (selected, hovered) still applies.
    /// </remarks>
    public partial class RelaxRulesetIcon : CompositeDrawable
    {
        // The built-in ruleset icons are drawn in a square; everything below is in units of that square.
        private const float size = 90;

        // Where the hand sits inside lazer's mod-relax texture (measured from the texture).
        private const float texture_width = 120, texture_height = 84;
        private const float hand_top = 8, hand_height = 62, hand_centre_x = 63;

        // How tall the hand is drawn, and the "RX" text under it.
        private const float hand_drawn_height = 64;
        private const float text_size = 26;
        private const float text_top = 64;

        public RelaxRulesetIcon()
        {
            Size = new Vector2(size);
        }

        [BackgroundDependencyLoader]
        private void load(TextureStore textures)
        {
            float scale = hand_drawn_height / hand_height;

            Drawable hand = textures.Get(@"Icons/Mods/mod-relax") is Texture texture
                ? new Sprite
                {
                    Texture = texture,
                    Size = new Vector2(texture_width, texture_height) * scale,
                    // Line the hand's own centre up with the square's centre, and its top with the square's top.
                    Position = new Vector2(size / 2 - hand_centre_x * scale, -hand_top * scale),
                }
                : new SpriteIcon // Fallback if a lazer update moves the texture.
                {
                    Icon = OsuIcon.ModRelax,
                    Anchor = Anchor.TopCentre,
                    Origin = Anchor.TopCentre,
                    Size = new Vector2(hand_drawn_height),
                };

            InternalChildren = new[]
            {
                hand,
                new OsuSpriteText
                {
                    Text = @"RX",
                    Font = OsuFont.Torus.With(size: text_size, weight: FontWeight.Bold),
                    Anchor = Anchor.TopCentre,
                    Origin = Anchor.TopCentre,
                    Y = text_top,
                },
            };
        }
    }
}
