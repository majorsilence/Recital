using System.Drawing;
using Majorsilence.Forms;
using Majorsilence.Recital.Core.Reading;

namespace Majorsilence.Recital.UI
{
    /// <summary>
    /// Applies a reader theme to a tree of controls. Containers and labels take the theme ambiently from
    /// the form's BackColor/ForeColor (plan 4); the controls below do not, as in WinForms, where a toolbar
    /// paints its own colours and an input's background defaults to the window colour rather than its
    /// parent's. Those get theirs set here.
    /// </summary>
    internal static class ThemePainter
    {
        /// <summary>Gives a strip the chrome's text size: without a font of its own, its items draw in the
        /// system menu font, which is too small here.</summary>
        public static void UseStripFont (ToolStrip strip)
        {
            const float size = 10.5f;
            if (strip.Font.SizeInPoints != size)
                strip.Font = new Majorsilence.Forms.Drawing.Font (strip.Font.FontFamily, size);
        }

        public static void Apply (Control root, ReaderTheme theme)
        {
            var palette = Palette.From (theme);
            var chromeBack = palette.Chrome;
            var chromeText = palette.Text;
            // Inputs and lists sit on the page colour, which reads as "content" against the chrome.
            var inputBack = palette.Surface;
            var inputText = Colors.FromArgb (theme.PageText);

            // A hovered, open or checked toolbar item is drawn in this shared style, light grey by
            // default: unreadable under light text on a dark strip. The app shows one theme at a time.
            var hover = palette.Hover;
            ToolBar.DefaultItemHoverStyle.BackgroundColor = hover;

            // Set on ToolStripManager (process-wide, like the rest of Majorsilence.Forms' ToolStrip state —
            // see the UI test assembly's DisableTestParallelization) so every strip, including the pop-up
            // menus a ToolStripDropDownButton opens, picks it up without being wired one by one.
            ToolStripManager.Renderer = new RecitalToolStripRenderer (palette);

            Walk (root);

            void Walk (Control control)
            {
                switch (control) {
                    case ToolStrip strip:
                        strip.BackColor = chromeBack;
                        strip.ForeColor = chromeText;
                        UseStripFont (strip);
                        foreach (var item in strip.Items.OfType<ToolStripItem> ()) {
                            // The highlight bar's colour swatches keep their own colour.
                            var ink = item.Name == RecitalToolStripRenderer.Primary ? palette.OnAccent : chromeText;
                            if (item.Name?.StartsWith ("color-", StringComparison.Ordinal) != true)
                                item.ForeColor = ink;
                            if (item is ToolStripControlHost { Control: { } hosted }) {
                                hosted.BackColor = inputBack;
                                hosted.ForeColor = inputText;
                            }
                            // Toolbar buttons tagged with an icon (set once, at construction, except the
                            // reading-aloud bar's Play/Pause button, which retags itself as it toggles)
                            // get it redrawn in the chrome's own text colour.
                            if (item.Tag is ToolbarIcons.Kind icon)
                                item.Image = ToolbarIcons.Draw (icon, ink);
                        }
                        break;
                    case ProgressLine line:
                        line.BackColor = chromeBack;
                        break;
                    case SplitContainer split:
                        split.SplitterColor = palette.Border;
                        break;
                    case TextBoxBase or ComboBox or NumericUpDown or ListView or TreeView or ListBox:
                        control.BackColor = inputBack;
                        control.ForeColor = inputText;
                        // The framework's own selection grey is unreadable under a dark theme's text.
                        if (control is TreeView { Style: TreeView.TreeViewControlStyle style })
                            style.SelectedItemBackgroundColor = palette.AccentSoft;
                        break;
                }

                foreach (Control child in control.Controls)
                    Walk (child);
            }
        }
    }
}
