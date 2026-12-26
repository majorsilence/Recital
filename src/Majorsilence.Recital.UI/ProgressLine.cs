using Majorsilence.Forms;
using Majorsilence.Forms.Drawing;

namespace Majorsilence.Recital.UI
{
    /// <summary>How far through the book the reader is, as a thin line above the status bar.</summary>
    public class ProgressLine : Control
    {
        /// <summary>0 to 1.</summary>
        public double Value {
            get;
            set {
                field = Math.Clamp (value, 0, 1);
                Invalidate ();
            }
        }

        protected override void OnPaint (PaintEventArgs e)
        {
            base.OnPaint (e);
            var palette = Palette.Current;
            var height = LogicalToDeviceUnits (Height);
            var width = LogicalToDeviceUnits (Width);
            using var track = new SolidBrush (palette.Border);
            using var done = new SolidBrush (palette.Accent);
            e.Graphics.FillRectangle (track, 0, 0, width, height);
            e.Graphics.FillRectangle (done, 0, 0, (int)Math.Round (width * Value), height);
        }
    }
}
