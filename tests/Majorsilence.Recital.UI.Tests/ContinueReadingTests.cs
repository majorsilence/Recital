using Majorsilence.Forms;
using Xunit;

namespace Majorsilence.Recital.UI.Tests
{
    /// <summary>The library's "Continue reading" card.</summary>
    public class ContinueReadingTests
    {
        [Fact]
        public async Task OffersTheBookInProgressAndOpensIt ()
        {
            var (storage, device) = await UiTest.LibraryWithAsync (UiTest.Alice, UiTest.Frankenstein);
            using var ui = new UiTest ();
            var form = ui.OpenMainForm (storage, device);
            var card = form.Library!.ContinueReading;
            Assert.False (card.Visible);

            var book = form.Library.Books.First (b => b.Title.StartsWith ("Alice", StringComparison.Ordinal));
            form.Operations.Run (() => form.OpenBookAsync (book));
            UiTest.WaitIdle (form);
            for (var i = 0; i < 3; i++) {
                UiTest.Key (form, Keys.Right);
                UiTest.WaitIdle (form);
            }
            form.Operations.Run (form.CloseBookAsync);
            UiTest.WaitIdle (form);

            Assert.True (card.Visible);
            Assert.Equal (book.Id, card.Book?.Id);

            // A search is looking for something else.
            form.Library.SearchText = "frankenstein";
            Assert.False (card.Visible);
            form.Library.SearchText = "";
            Assert.True (card.Visible);

            UiTest.Click (form, card, 60, card.Height / 2);
            UiTest.WaitIdle (form);
            Assert.Equal (book.Id, form.Reader?.Book.Id);
        }
    }
}
