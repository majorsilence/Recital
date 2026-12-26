using System.Drawing;
using System.Globalization;
using Majorsilence.Forms;
using Majorsilence.Forms.Drawing;
using Majorsilence.Recital.Core.Library;
using Majorsilence.Recital.UI.Localization;

using Font = Majorsilence.Forms.Drawing.Font;

namespace Majorsilence.Recital.UI
{
    /// <summary>"Continue reading": the book in progress, above the covers. A click anywhere on it opens it.</summary>
    public class ContinueCard : Control
    {
        private Bitmap? cover;

        public ContinueCard ()
        {
            Height = 168;
            Cursor = Cursors.Hand;
        }

        public LibraryBook? Book { get; private set; }

        /// <summary>The cover stays the library view's to dispose.</summary>
        public void Show (LibraryBook? book, Bitmap? image)
        {
            Book = book;
            cover = image;
            AccessibleName = book?.Title;
            Invalidate ();
        }

        protected override void OnPaint (PaintEventArgs e)
        {
            base.OnPaint (e);
            if (Book is not { } book)
                return;

            var g = e.Graphics;
            var scale = LogicalToDeviceUnits (1000) / 1000f;
            int S (int logical) => (int)Math.Round (logical * scale);
            var palette = Palette.Current;

            using (var page = new SolidBrush (palette.Surface))
                g.FillRectangle (page, 0, 0, S (Width), S (Height));

            var card = new Rectangle (S (20), S (16), Math.Min (S (Width - 40), S (620)), S (Height - 24));
            Draw.Shadow (g, card, S (14), scale);
            Draw.FillRounded (g, palette.Card, card, S (14));
            Draw.StrokeRounded (g, palette.Border, card, S (14), scale);

            var x = card.X + S (16);
            if (cover is not null) {
                var height = card.Height - S (28);
                var width = (int)(cover.Width * (height / (float)cover.Height));
                g.DrawImage (cover, new Rectangle (x, card.Y + S (14), width, height));
                x += width + S (20);
            }

            var room = card.Right - x - S (20);
            using var format = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
            void Line (string text, float size, FontStyle style, Color color, int top, int height)
            {
                using var ink = new SolidBrush (color);
                using var font = new Font (Font.FontFamily, Font.Size * size * scale, style);
                g.DrawString (text, font, ink, new RectangleF (x, card.Y + S (top), room, S (height)), format);
            }

            Line (Strings.Get ("ContinueReading"), 0.85f, FontStyle.Bold, palette.Accent, 18, 18);
            Line (book.Title, 1.35f, FontStyle.Bold, palette.Text, 42, 28);
            Line (book.Authors, 1f, FontStyle.Regular, palette.Muted, 72, 20);

            var percent = (float)Math.Clamp (book.Percent, 0, 1);
            var bar = new Rectangle (x, card.Bottom - S (30), Math.Min (room - S (56), S (280)), S (6));
            if (bar.Width <= 0)
                return;
            Draw.FillRounded (g, palette.Border, bar, bar.Height / 2f);
            Draw.FillRounded (g, palette.Accent, new RectangleF (bar.X, bar.Y, Math.Max (bar.Height, bar.Width * percent), bar.Height), bar.Height / 2f);
            using var muted = new SolidBrush (palette.Muted);
            using var small = new Font (Font.FontFamily, Font.Size * 0.9f * scale);
            g.DrawString (percent.ToString ("P0", CultureInfo.CurrentCulture), small, muted, new RectangleF (bar.Right + S (10), bar.Y - S (7), S (56), S (20)), format);
        }
    }
}
