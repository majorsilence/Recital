using Majorsilence.Forms;
using Majorsilence.Recital.Core.Reading;
using Xunit;

namespace Majorsilence.Recital.UI.Tests
{
    /// <summary>
    /// Renders the README's screenshots into docs/screenshots, from Project Gutenberg books. Opt-in, since it
    /// writes to the source tree:
    /// <c>RECITAL_SCREENSHOTS=1 dotnet test tests/Majorsilence.Recital.UI.Tests --filter ScreenshotTests</c>.
    /// </summary>
    public class ScreenshotTests
    {
        [Fact (Timeout = 120_000)]
        public Task Library () => LibraryInAsync (ThemeKind.Light, "library.png");

        [Fact (Timeout = 120_000)]
        public Task DarkLibrary () => LibraryInAsync (ThemeKind.Dark, "library-dark.png");

        // A book partly read, so the "Continue reading" card shows.
        private static async Task LibraryInAsync (ThemeKind theme, string name)
        {
            var (storage, device) = await LibraryWithAsync (UiTest.Sherlock, UiTest.PgFrankenstein, UiTest.Alice, UiTest.MobyDick);
            byte[] png;
            using (var ui = new UiTest ()) {
                var form = ui.OpenMainForm (storage, device, 1100, 760);
                OpenAtChapter (form, "CHAPTER 36. The Quarter-Deck.", "Moby");
                form.Reader!.ChangePreferences (form.Preferences with { Theme = theme });
                UiTest.WaitIdle (form);
                form.Operations.Run (form.CloseBookAsync);
                png = UiTest.Capture (form);
            }
            await SaveAsync (name, png);
        }

        [Fact (Timeout = 120_000)]
        public async Task ReaderTypography ()
        {
            var (storage, device) = await LibraryWithAsync (UiTest.MobyDick);
            byte[] png;
            using (var ui = new UiTest ()) {
                var form = ui.OpenMainForm (storage, device, 1100, 760);
                OpenAtChapter (form, "CHAPTER 1. Loomings.");
                form.Reader!.ToggleSide (form.Reader.Typography);
                UiTest.WaitIdle (form);
                png = UiTest.Capture (form);
            }
            await SaveAsync ("reader-typography.png", png);
        }

        [Fact (Timeout = 120_000)]
        public async Task SepiaReaderWithContents ()
        {
            var (storage, device) = await LibraryWithAsync (UiTest.MobyDick);
            byte[] png;
            using (var ui = new UiTest ()) {
                var form = ui.OpenMainForm (storage, device, 1100, 760);
                OpenAtChapter (form, "CHAPTER 1. Loomings.");
                form.Reader!.ChangePreferences (form.Preferences with { Theme = ThemeKind.Sepia });
                UiTest.WaitIdle (form);
                form.Reader.ToggleSide (form.Reader.Contents);
                UiTest.WaitIdle (form);
                png = UiTest.Capture (form);
            }
            await SaveAsync ("reader-sepia.png", png);
        }

        [Fact (Timeout = 120_000)]
        public async Task DarkPhoneReader ()
        {
            var (storage, device) = await LibraryWithAsync (UiTest.Sherlock);
            byte[] png;
            using (var ui = new UiTest ()) {
                var form = ui.OpenMainForm (storage, device, 400, 760);
                OpenAtChapter (form, "I.");
                form.Reader!.ChangePreferences (form.Preferences with { Theme = ThemeKind.Dark });
                UiTest.WaitIdle (form);
                // A tap in the middle of the page brings up the bars.
                form.Reader.ToggleChrome ();
                png = UiTest.Capture (form);
            }
            await SaveAsync ("reader-dark-phone.png", png);
        }

        private static async Task<(Storage.InMemoryStorageProvider, Core.Library.DeviceIdentity)> LibraryWithAsync (params string[] books)
        {
            Assert.SkipUnless (Environment.GetEnvironmentVariable ("RECITAL_SCREENSHOTS") == "1", "Set RECITAL_SCREENSHOTS=1 to render the README screenshots.");
            return await UiTest.LibraryWithAsync (books);
        }

        private static void OpenAtChapter (MainForm form, string title, string book = "")
        {
            form.Operations.Run (() => form.OpenBookAsync (form.Library!.Books.First (b => b.Title.StartsWith (book, StringComparison.Ordinal))));
            UiTest.WaitIdle (form);
            var entry = ReadingSession.Flatten (form.Reader!.Session!.Book.TableOfContents).First (e => e.Title == title);
            form.Operations.Run (() => form.Reader.GoToAsync (entry));
            UiTest.WaitIdle (form);
        }

        // Called after the UiTest is disposed: its synchronization context is only pumped by WaitIdle, so a
        // continuation posted to it from this await never ran and the test hung.
        private static Task SaveAsync (string name, byte[] png)
        {
            var directory = Path.GetFullPath (Path.Combine (PixelBaseline.SourceDirectory (), "..", "..", "docs", "screenshots"));
            Directory.CreateDirectory (directory);
            return File.WriteAllBytesAsync (Path.Combine (directory, name), png, TestContext.Current.CancellationToken);
        }
    }
}
