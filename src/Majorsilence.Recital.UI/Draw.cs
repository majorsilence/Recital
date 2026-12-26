using System.Drawing;
using Majorsilence.Forms.Drawing;
using Majorsilence.Forms.Drawing.Drawing2D;

namespace Majorsilence.Recital.UI
{
    /// <summary>The shapes the chrome is built from.</summary>
    internal static class Draw
    {
        public static GraphicsPath RoundedRect (RectangleF r, float radius)
        {
            var d = Math.Max (1, Math.Min (radius * 2, Math.Min (r.Width, r.Height)));
            var path = new GraphicsPath ();
            path.AddArc (r.Left, r.Top, d, d, 180, 90);
            path.AddArc (r.Right - d, r.Top, d, d, 270, 90);
            path.AddArc (r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc (r.Left, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure ();
            return path;
        }

        public static void FillRounded (Graphics g, Color color, RectangleF r, float radius)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var path = RoundedRect (r, radius);
            using var brush = new SolidBrush (color);
            g.FillPath (brush, path);
        }

        public static void StrokeRounded (Graphics g, Color color, RectangleF r, float radius, float width = 1)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var path = RoundedRect (r, radius);
            using var pen = new Pen (color, width);
            g.DrawPath (pen, path);
        }

        /// <summary>A soft drop shadow under a rounded box: a few faint, growing copies of it.</summary>
        public static void Shadow (Graphics g, RectangleF r, float radius, float scale)
        {
            for (var i = 4; i >= 1; i--) {
                var spread = RectangleF.Inflate (r, i * scale, i * scale);
                spread.Offset (0, 2 * scale);
                FillRounded (g, Color.FromArgb (11, 0, 0, 0), spread, radius + i * scale);
            }
        }
    }
}
