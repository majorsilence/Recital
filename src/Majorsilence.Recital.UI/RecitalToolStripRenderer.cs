using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.Forms.Drawing;

namespace Majorsilence.Recital.UI
{
    /// <summary>
    /// Draws the toolbars flat, with a hairline against the content, and each hovered, checked or open
    /// item as a rounded pill. An item named <see cref="Primary"/> is a filled accent button.
    /// <see cref="ThemePainter"/> assigns one instance, in the current <see cref="Palette"/>.
    /// </summary>
    internal sealed class RecitalToolStripRenderer (Palette palette) : ToolStripProfessionalRenderer
    {
        /// <summary>The <see cref="ToolStripItem.Name"/> of a strip's one filled button.</summary>
        public const string Primary = "primary";

        protected override void OnRenderToolStripBackground (ToolStripRenderEventArgs e)
        {
            // Menus keep the framework's background, which follows Theme.
            if (e.ToolStrip is ToolStripDropDown)
                return;
            using var brush = new SolidBrush (palette.Chrome);
            e.Graphics.FillRectangle (brush, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder (ToolStripRenderEventArgs e)
        {
            if (e.ToolStrip is ToolStripDropDown)
                return;
            var bounds = e.AffectedBounds;
            var thickness = Math.Max (1, e.ToolStrip.LogicalToDeviceUnits (1));
            // A bar docked or placed at the bottom is ruled along its top edge.
            var below = e.ToolStrip is StatusStrip or TtsBar;
            using var brush = new SolidBrush (palette.Border);
            if (e.ToolStrip is HighlightBar) {
                using var pen = new Pen (palette.Border, thickness);
                e.Graphics.DrawRectangle (pen, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
                return;
            }
            e.Graphics.FillRectangle (brush, bounds.X, below ? bounds.Y : bounds.Bottom - thickness, bounds.Width, thickness);
        }

        protected override void OnRenderButtonBackground (ToolStripItemRenderEventArgs e) => FillPill (e, 2);
        protected override void OnRenderDropDownButtonBackground (ToolStripItemRenderEventArgs e) => FillPill (e, 2);
        protected override void OnRenderMenuItemBackground (ToolStripItemRenderEventArgs e) => FillPill (e, 1);

        private void FillPill (ToolStripItemRenderEventArgs e, int inset)
        {
            e.Handled = true;

            var item = e.Item;
            var active = item.Checked || item.IsDropDownOpened;
            var color = item.Name == Primary
                ? item.Hovered ? Colors.Mix (palette.Accent, palette.Text, 0.18f) : palette.Accent
                : active ? palette.AccentSoft : item.Hovered ? palette.Hover : Color.Empty;
            if (color.IsEmpty)
                return;

            var bounds = item.Bounds;
            bounds.Inflate (-inset, -inset);
            if (e.ToolStrip is { } strip)
                bounds = new Rectangle (strip.LogicalToDeviceUnits (bounds.X), strip.LogicalToDeviceUnits (bounds.Y),
                    strip.LogicalToDeviceUnits (bounds.Width), strip.LogicalToDeviceUnits (bounds.Height));
            if (bounds.Width <= 0 || bounds.Height <= 0)
                return;

            UI.Draw.FillRounded (e.Graphics, color, bounds, e.ToolStrip?.LogicalToDeviceUnits (8) ?? 8);
        }
    }
}
