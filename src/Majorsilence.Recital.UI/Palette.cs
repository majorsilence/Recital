using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.Recital.Core.Reading;

namespace Majorsilence.Recital.UI
{
    /// <summary>
    /// The colours the chrome is drawn in, derived from a <see cref="ReaderTheme"/>'s five, so a new
    /// theme gets borders, hover tints and secondary text without listing them.
    /// </summary>
    internal sealed record Palette (Color Chrome, Color Surface, Color Card, Color Text, Color Muted, Color Border, Color Hover, Color Accent, Color AccentSoft, Color OnAccent)
    {
        /// <summary>The palette of the theme last applied; what owner-drawn controls paint with.</summary>
        public static Palette Current { get; private set; } = From (ReaderTheme.Light);

        public static Palette From (ReaderTheme theme)
        {
            var chrome = Colors.FromArgb (theme.ChromeBackground);
            var surface = Colors.FromArgb (theme.PageBackground);
            var text = Colors.FromArgb (theme.ChromeText);
            var accent = Colors.FromArgb (theme.Accent);
            var dark = theme.Kind is ThemeKind.Dark or ThemeKind.Black;
            return new Palette (
                chrome, surface,
                // Raised surfaces are lighter than what they sit on, in dark themes too.
                dark ? Colors.Mix (surface, text, 0.07f) : surface,
                text,
                Colors.Mix (text, surface, 0.38f),
                Colors.Mix (chrome, text, 0.11f),
                Colors.Mix (chrome, text, 0.07f),
                accent,
                Colors.Mix (chrome, accent, dark ? 0.26f : 0.16f),
                dark ? Colors.FromArgb (0xFF14151A) : Color.White);
        }

        public static SkiaSharp.SKColor Sk (Color c) => new (c.R, c.G, c.B, c.A);

        /// <summary>
        /// Makes <paramref name="theme"/> the framework's theme too, so menus, inputs, buttons and the
        /// window's caption glyphs follow it instead of the framework's light blue one.
        /// </summary>
        public static Palette Use (ReaderTheme theme)
        {
            var p = Current = From (theme);
            Theme.BeginUpdate ();
            try {
                Theme.BackgroundColor = Sk (p.Chrome);
                Theme.ForegroundColor = Sk (p.Text);
                // The caption buttons' glyphs and a hovered button's text are both drawn in this, over
                // the chrome and over AccentColor: so AccentColor is the soft tint, not the accent.
                Theme.ForegroundColorOnAccent = Sk (p.Text);
                Theme.ForegroundDisabledColor = Sk (Colors.Mix (p.Text, p.Chrome, 0.55f));
                Theme.AccentColor = Sk (p.AccentSoft);
                Theme.AccentColor2 = Sk (p.Accent);
                Theme.BorderLowColor = Theme.BorderMidColor = Theme.BorderHighColor = Sk (p.Border);
                Theme.ControlLowColor = Sk (p.Card);
                Theme.ControlMidColor = Sk (p.Hover);
                Theme.ControlMidHighColor = Sk (p.Border);
                Theme.ControlHighColor = Sk (p.Card);
                Theme.ControlVeryHighColor = Sk (p.Card);
                Theme.ControlHighlightLowColor = Theme.ControlHighlightMidColor = Theme.ControlHighlightHighColor = Sk (p.AccentSoft);
                Theme.TextSelectionBackgroundColor = Sk (p.AccentSoft);
            } finally {
                Theme.EndUpdate ();
            }
            // FRAMEWORK-GAP: GAP-019: this does not reach a scroll bar painted with the upstream look.
            ScrollBar.DefaultStyle.BackgroundColor = Sk (p.Chrome);
            return p;
        }
    }
}
