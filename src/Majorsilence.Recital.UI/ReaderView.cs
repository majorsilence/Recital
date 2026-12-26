using System.Drawing;
using System.Globalization;
using Majorsilence.Forms;
using Majorsilence.Recital.Core.Annotations;
using Majorsilence.Recital.Core.Library;
using Majorsilence.Recital.Core.Reading;
using Majorsilence.Recital.Epub;
using Majorsilence.Recital.Tts;
using Majorsilence.Recital.UI.Localization;
using SkiaSharp;

namespace Majorsilence.Recital.UI
{
    /// <summary>
    /// The reading screen: a toolbar, the page, a status bar, and a side panel for the contents, the
    /// highlights and notes, or the typography settings. Selecting text shows a <see cref="HighlightBar"/>. Wide windows show the side panel in a <see cref="SplitContainer"/> beside the
    /// page; narrow ones (phones) overlay it, and hide the toolbar and status bar until the middle of the
    /// page is tapped. The bars then cover the page rather than shrink it, so showing them never
    /// re-paginates.
    /// </summary>
    public class ReaderView : UserControl
    {
        /// <summary>Below this width (logical px) the narrow, phone layout is used.</summary>
        public const int NarrowWidth = 640;

        private static readonly TimeSpan SaveDelay = TimeSpan.FromSeconds (1.5);

        private readonly LibraryService library;
        private readonly LibraryBook book;
        private readonly UiOperations operations;
        private const int BarHeight = 48;
        private const int FooterHeight = 30;

        private readonly ToolStrip tool_strip = new () {
            Dock = DockStyle.None,
            AutoSize = false,
            GripStyle = ToolStripGripStyle.Hidden,
            Padding = new Padding (8, 5, 8, 5),
            ImageScalingSize = new Size (20, 20),
        };
        private readonly ProgressLine progress_line = new () { Dock = DockStyle.None };
        private readonly StatusStrip status_strip = new () { Dock = DockStyle.None, SizingGrip = false, AutoSize = false };
        private readonly ToolStripStatusLabel chapter_label = new () { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
        private readonly ToolStripStatusLabel page_label = new ();
        private readonly ToolStripStatusLabel percent_label = new ();
        private readonly ToolStripButton contents_button = new () { CheckOnClick = false };
        private readonly ToolStripButton typography_button = new ("Aa") { Tag = ToolbarIcons.Kind.Typography };
        private readonly ToolStripButton notes_button = new ();
        private readonly ToolStripButton bookmark_button = new ();
        private readonly ToolStripButton listen_button = new ();
        private readonly ToolStripButton return_button = new () { Visible = false, Tag = ToolbarIcons.Kind.Back };
        private readonly ToolStripDropDownButton themes = new () { Tag = ToolbarIcons.Kind.Theme };
        private readonly ToolStripDropDownButton languages = new () { Tag = ToolbarIcons.Kind.Language };
        private readonly ToolStripButton back_to_library = new ();
        private readonly TtsBar tts_bar = new ();
        private ITtsEngine? tts_engine;
        private TtsPlayer? player;
        private int sleep_minutes;
        private readonly ToolStripLabel title_label = new ();
        private readonly Panel body = new () { Dock = DockStyle.None };
        private readonly SplitContainer split = new () {
            Dock = DockStyle.Fill,
            FixedPanel = FixedPanel.Panel1,
            Panel1Collapsed = true,
        };
        private readonly Panel overlay = new () { Dock = DockStyle.None, Visible = false };
        private readonly TreeView contents = new () { Dock = DockStyle.Fill, ShowLines = false, FullRowSelect = true, HideSelection = false, ItemHeight = 30, BorderStyle = BorderStyle.None };
        private readonly TypographyPanel typography = new () { Dock = DockStyle.Fill };
        private readonly AnnotationsPanel notes = new () { Dock = DockStyle.Fill };
        private readonly HighlightBar highlight_bar = new ();
        private readonly NoteEditor note_editor = new ();
        private IReadOnlyList<Annotation> annotations = [];
        private SelectedPassage? selection;
        // The highlight the note editor is writing for: an existing one, or a selection not saved yet.
        private Annotation? note_target;
        private SelectedPassage? note_selection;
        private readonly Dictionary<string, SKImage?> images = new (StringComparer.Ordinal);
        private readonly Majorsilence.Forms.Timer save_timer = new () { Interval = (int)SaveDelay.TotalMilliseconds };
        private ReadingSession? session;
        private ReaderPreferences preferences;
        private Control? side_content;
        private bool chrome_visible;
        private bool relayout_pending;
        private bool relayout_running;
        private bool save_pending;
        private bool closed;

        public ReaderView (LibraryService library, LibraryBook book, ReaderPreferences preferences, UiOperations operations)
        {
            this.library = library;
            this.book = book;
            this.preferences = preferences;
            this.operations = operations;

            PageView = new BookPageView { Dock = DockStyle.Fill };

            back_to_library.Click += (_, _) => CloseRequested?.Invoke (this, EventArgs.Empty);
            contents_button.Click += (_, _) => ToggleSide (contents);
            typography_button.Click += (_, _) => ToggleSide (typography);
            notes_button.Click += (_, _) => ToggleSide (notes);
            bookmark_button.Click += (_, _) => operations.Run (ToggleBookmarkAsync);
            listen_button.Click += (_, _) => operations.Run (ToggleListeningAsync);
            tts_bar.Command += (_, command) => operations.Run (() => TtsCommandAsync (command));
            tts_bar.SpeedChanged += (_, rate) => ChangePreferences (this.preferences with { TtsRate = (float)rate });
            tts_bar.VoiceChosen += (_, voice) => ChangePreferences (this.preferences with { TtsVoice = voice is null || tts_engine is null ? null : tts_engine.Id + ":" + voice });
            tts_bar.SleepChosen += (_, minutes) => SetSleep (minutes);
            tts_bar.EngineChosen += (_, id) => ChangePreferences (this.preferences with { TtsVoice = id + ":" });
            tts_bar.SettingsRequested += (_, _) => VoiceSettingsRequested?.Invoke (this, EventArgs.Empty);
            title_label.Text = book.Title;

            back_to_library.Tag = ToolbarIcons.Kind.NavBack;
            contents_button.Tag = ToolbarIcons.Kind.Contents;
            notes_button.Tag = ToolbarIcons.Kind.Notes;
            bookmark_button.Tag = ToolbarIcons.Kind.BookmarkOutline;
            listen_button.Tag = ToolbarIcons.Kind.Listen;

            foreach (var theme in ReaderTheme.All) {
                var item = new ToolStripMenuItem { Tag = theme.Kind };
                item.Click += (_, _) => ChangePreferences (this.preferences with { Theme = theme.Kind });
                themes.DropDownItems.Add (item);
            }
            foreach (var language in SupportedLanguages.All) {
                var item = new ToolStripMenuItem (language.NativeName) { Tag = language.Code };
                item.Click += (_, _) => ChangePreferences (this.preferences with { Language = language.Code });
                languages.DropDownItems.Add (item);
            }

            // Icons alone: each keeps its name as Text (accessibility, tests) and says it in a tooltip.
            foreach (var item in new ToolStripItem[] { back_to_library, return_button, contents_button, notes_button, typography_button, bookmark_button, listen_button, themes, languages }) {
                item.DisplayStyle = ToolStripItemDisplayStyle.Image;
                item.Padding = new Padding (9, 8, 9, 8);
            }
            themes.ShowDropDownArrow = languages.ShowDropDownArrow = false;
            // FRAMEWORK-GAP: GAP-021: a drop-down keeps room for its arrow even when it draws none; this takes it back.
            themes.Padding = languages.Padding = new Padding (9, 8, -11, 8);
            var tools = new ToolStripItem[] { typography_button, bookmark_button, listen_button, themes, languages };
            foreach (var item in tools)
                item.Alignment = ToolStripItemAlignment.Right;
            tool_strip.Items.AddRange ([back_to_library, contents_button, notes_button, return_button, title_label, .. tools]);
            status_strip.Items.AddRange ([chapter_label, page_label, percent_label]);

            split.Panel2.Controls.Add (PageView);
            body.Controls.Add (split);
            Controls.Add (body);
            Controls.Add (overlay);
            Controls.Add (highlight_bar);
            Controls.Add (note_editor);
            Controls.Add (tts_bar);
            Controls.Add (tool_strip);
            Controls.Add (status_strip);
            Controls.Add (progress_line);

            PageView.TurnRequested += (_, e) => operations.Run (() => TurnAsync (e.Turn));
            PageView.CenterTapped += (_, _) => ToggleChrome ();
            PageView.SizeChanged += (_, _) => RequestRelayout ();
            PageView.ImageSource = Image;
            PageView.SelectionMade += (_, e) => OnSelectionMade (e);
            PageView.SelectionCleared += (_, _) => {
                selection = null;
                if (highlight_bar.Target is null)
                    highlight_bar.HideBar ();
            };
            PageView.HighlightTapped += (_, e) => {
                if (e.Highlight.Tag is Annotation annotation) {
                    selection = null;
                    highlight_bar.ShowFor (annotation);
                    PlaceBar (e.Bounds);
                }
            };
            PageView.LinkTapped += (_, e) => operations.Run (() => FollowLinkAsync (e.Link));
            return_button.Click += (_, _) => operations.Run (ReturnFromLinkAsync);
            highlight_bar.ActionChosen += (_, e) => operations.Run (() => OnHighlightActionAsync (e));
            note_editor.Saved += (_, text) => operations.Run (() => SaveNoteAsync (text));
            note_editor.Cancelled += (_, _) => CloseNoteEditor ();

            notes.OpenRequested += (_, a) => operations.Run (() => GoToAsync (a));
            notes.EditNoteRequested += (_, a) => EditNote (a, null);
            notes.DeleteRequested += (_, a) => operations.Run (() => DeleteAnnotationAsync (a));
            notes.ExportRequested += (_, _) => operations.Run (ExportToFileAsync);
            notes.CopyRequested += (_, _) => operations.Run (() => Clipboard.SetTextAsync (ExportMarkdown ()));

            contents.NodeMouseClick += (_, e) => {
                if (e.Node?.Tag is TocEntry entry)
                    operations.Run (() => GoToAsync (entry));
            };
            contents.KeyDown += (_, e) => {
                if (e.KeyCode == Keys.Enter && contents.SelectedNode?.Tag is TocEntry entry) {
                    e.Handled = true;
                    operations.Run (() => GoToAsync (entry));
                }
            };

            typography.Preferences = preferences;
            typography.PreferencesChanged += (_, p) => ChangePreferences (p);

            save_timer.Tick += (_, _) => {
                save_timer.Stop ();
                operations.Run (() => SaveProgressAsync (CancellationToken.None));
            };

            ApplyTheme ();
            ApplyLanguage ();
        }

        public LibraryBook Book => book;
        public BookPageView PageView { get; }
        public TreeView Contents => contents;
        public TypographyPanel Typography => typography;
        public AnnotationsPanel Notes => notes;
        public HighlightBar HighlightBar => highlight_bar;
        public TtsBar TtsBar => tts_bar;
        public TtsPlayer? Player => player;

        /// <summary>Makes the reading-aloud engines on first use (the OS voices, unless a host or test says otherwise).</summary>
        public Func<IReadOnlyList<ITtsEngine>>? TtsEngines { get; set; }
        public NoteEditor NoteEditor => note_editor;

        /// <summary>The book's live highlights, notes and bookmarks, in reading order.</summary>
        public IReadOnlyList<Annotation> Annotations => annotations;

        /// <summary>The passage selected on the page, waiting for a colour or a note.</summary>
        public SelectedPassage? Selection => selection;
        public ReadingSession? Session => session;
        public ReaderPreferences Preferences => preferences;
        public bool IsNarrow => Width < NarrowWidth;

        /// <summary>Whether the toolbar and status bar show: always in the wide layout, and in the narrow one
        /// when toggled on or while the side panel is open (its buttons close it).</summary>
        public bool ChromeVisible => !IsNarrow || chrome_visible || side_content is not null;

        /// <summary>The panel beside (or over) the page: the contents, the typography panel, or null.</summary>
        public Control? SideContent => side_content;

        public string StatusText => $"{chapter_label.Text} | {page_label.Text} | {percent_label.Text}";

        public event EventHandler? CloseRequested;

        /// <summary>The user asked for voice settings (keys, Piper): the form shows them.</summary>
        public event EventHandler? VoiceSettingsRequested;

        /// <summary>A link to a web page (or mail address) was tapped: the host asks before opening it.</summary>
        public event EventHandler<Uri>? ExternalLinkRequested;
        public event EventHandler<ReaderPreferences>? PreferencesChanged;

        /// <summary>Reading aloud started (true, paused or not) or ended (false): a phone keeps it going in the background.</summary>
        public event EventHandler<bool>? ListeningChanged;

        private bool listening;

        // The bar's play state, and the listening state the host follows.
        private void ShowListening (bool playing, bool paused)
        {
            tts_bar.ShowState (playing, paused);
            if (playing == listening)
                return;
            listening = playing;
            ListeningChanged?.Invoke (this, playing);
        }

        /// <summary>Opens the book at the newest saved position from any device.</summary>
        public async Task OpenAsync (CancellationToken ct = default)
        {
            var epub = await library.OpenBookAsync (book.Id, ct);
            try {
                var progress = await library.GetProgressAsync (book.Id, ct);
                session = await ReadingSession.OpenAsync (epub, CurrentLayoutSettings () ?? preferences.ToLayoutSettings (600, 800), progress?.Locator, ct);
            } catch {
                await epub.DisposeAsync ();
                throw;
            }

            if (closed) {
                await session.DisposeAsync ();
                session = null;
                return;
            }

            FillContents ();
            annotations = await library.GetAnnotationsAsync (book.Id, ct);
            await FillNotesAsync ();
            ShowCurrent ();
            // The view may have been resized while the book opened.
            RequestRelayout ();
            PageView.Focus ();
            PrepareVoice ();
        }

        // Loads an on-device voice now, in the background, so Listen starts at once. A failure here is left for
        // Listen to report: it meets the same error.
        private void PrepareVoice ()
        {
            if (Engine () is IPreparable preparable)
                _ = preparable.PrepareAsync ().ContinueWith (t => _ = t.Exception, CancellationToken.None,
                    TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
        }

        /// <summary>Saves the position and releases the book.</summary>
        public async Task CloseAsync ()
        {
            if (closed)
                return;
            closed = true;
            save_timer.Stop ();
            if (player is not null) {
                await player.DisposeAsync ();
                player = null;
            }
            ShowListening (false, false);
            if (session is null)
                return;
            await SaveProgressAsync (CancellationToken.None);
            await session.DisposeAsync ();
            session = null;
            foreach (var image in images.Values)
                image?.Dispose ();
            images.Clear ();
        }

        public Task TurnAsync (PageTurn turn) => session is null || closed ? Task.CompletedTask : TurnCoreAsync (turn);

        private async Task TurnCoreAsync (PageTurn turn)
        {
            var moved = turn switch {
                PageTurn.Forward => await session!.NextPageAsync (),
                PageTurn.Back => await session!.PreviousPageAsync (),
                _ => await EdgeAsync (turn == PageTurn.ChapterEnd),
            };
            if (moved) {
                PositionChanged ();
                // Turning the page by hand while listening: read on from the new page.
                if (player?.IsPlaying == true)
                    await StartListeningAsync ();
            }
        }

        private async Task<bool> EdgeAsync (bool end)
        {
            await session!.ChapterEdgeAsync (end);
            return true;
        }

        public async Task GoToAsync (TocEntry entry)
        {
            if (session is null || closed || !await session.GoToAsync (entry))
                return;
            PositionChanged ();
            if (IsNarrow)
                ToggleSide (null);
            PageView.Focus ();
        }

        /// <summary>Follows a tapped link: within the book it goes there (and offers the way back); a web link goes to the host.</summary>
        public async Task FollowLinkAsync (Layout.PageLink link)
        {
            if (session is null || closed || session.Resolve (link) is not { } target)
                return;
            if (target.External is { } uri) {
                ExternalLinkRequested?.Invoke (this, uri);
                return;
            }
            if (!await session.FollowAsync (target))
                return;
            PositionChanged ();
            PageView.Focus ();
        }

        /// <summary>Goes back to where the reader was before the last followed link.</summary>
        public async Task ReturnFromLinkAsync ()
        {
            if (session is null || closed || !await session.ReturnAsync ())
                return;
            PositionChanged ();
            PageView.Focus ();
        }

        /// <summary>Applies new preferences: a theme change repaints, a typography change re-paginates.</summary>
        public void ChangePreferences (ReaderPreferences next)
        {
            if (next == preferences)
                return;
            var relayout = next.AffectsLayout (preferences);
            var ttsChanged = next.TtsRate != preferences.TtsRate || next.TtsVoice != preferences.TtsVoice;
            var languageChanged = next.Language != preferences.Language;
            preferences = next;
            if (ttsChanged) {
                tts_bar.Rate = next.TtsRate;
                if (tts_engine is not null && EngineIdOf (next) is { } wanted && wanted != tts_engine.Id)
                    operations.Run (SwitchEngineAsync);
                else if (player?.IsPlaying == true)
                    operations.Run (() => player.ChangeSettingsAsync (TtsSettingsFor (next)));
                operations.Run (ShowVoicesAsync);
            }
            if (typography.Preferences != next)
                typography.Preferences = next;
            ApplyTheme ();
            if (languageChanged)
                ApplyLanguage ();
            if (relayout)
                RequestRelayout ();
            PreferencesChanged?.Invoke (this, next);
        }

        public void ToggleChrome ()
        {
            chrome_visible = !chrome_visible;
            ArrangeChildren ();
        }

        /// <summary>Shows <paramref name="content"/> in the side panel, or hides the panel when it is already showing it (or null).</summary>
        public void ToggleSide (Control? content)
        {
            if (content is null || side_content == content) {
                side_content?.Parent?.Controls.Remove (side_content);
                side_content = null;
            } else {
                side_content?.Parent?.Controls.Remove (side_content);
                side_content = content;
            }
            contents_button.Checked = side_content == contents;
            typography_button.Checked = side_content == typography;
            notes_button.Checked = side_content == notes;
            ArrangeChildren ();
            if (side_content == contents)
                SelectCurrentContentsEntry ();
        }

        protected override void OnSizeChanged (EventArgs e)
        {
            base.OnSizeChanged (e);
            ArrangeChildren ();
        }

        /// <summary>Lays out the bars, the page and the side panel for the current width (see the class remarks).</summary>
        private void ArrangeChildren ()
        {
            var width = ClientSize.Width;
            var height = ClientSize.Height;
            var narrow = IsNarrow;
            var bars = ChromeVisible;
            var top = BarHeight;
            var bottom = FooterHeight;

            tool_strip.Visible = bars;
            status_strip.Visible = bars;
            tool_strip.SetBounds (0, 0, width, top);
            status_strip.SetBounds (0, height - bottom, width, bottom);
            progress_line.Visible = bars;
            progress_line.SetBounds (0, height - bottom - 2, width, 2);
            // A phone has no room for the title between the buttons.
            title_label.Visible = !narrow;
            // FRAMEWORK-GAP: GAP-020: the status strip does not stretch a Spring label here, so the chapter gets what is left.
            chapter_label.AutoSize = false;
            chapter_label.Width = Math.Max (60, width - 190);

            var bodyBounds = narrow ? new Rectangle (0, 0, width, height) : new Rectangle (0, top, width, Math.Max (0, height - top - bottom - 2));
            body.Bounds = bodyBounds;

            if (narrow) {
                split.Panel1Collapsed = true;
                if (side_content is not null) {
                    if (side_content.Parent != overlay)
                        overlay.Controls.Add (side_content);
                    // Under the toolbar, so the toolbar's buttons still close it.
                    var overlayTop = bars ? top : 0;
                    overlay.SetBounds (0, overlayTop, width, Math.Max (0, height - overlayTop - (bars ? bottom : 0)));
                    overlay.Visible = true;
                    overlay.BringToFront ();
                } else {
                    overlay.Visible = false;
                }
            } else {
                overlay.Visible = false;
                if (side_content is not null && side_content.Parent != split.Panel1)
                    split.Panel1.Controls.Add (side_content);
                split.Panel1Collapsed = side_content is null;
                if (side_content is not null)
                    split.SplitterDistance = Math.Min (300, Math.Max (180, width / 4));
            }

            tool_strip.BringToFront ();
            status_strip.BringToFront ();
            progress_line.BringToFront ();
            if (note_editor.Visible) {
                note_editor.PlaceIn (body.Bounds);
                note_editor.BringToFront ();
            }
            if (highlight_bar.Visible)
                highlight_bar.BringToFront ();
            if (tts_bar.Visible) {
                tts_bar.Compact = narrow;
                var size = new Size (width, tts_bar.Height);
                // Above the status bar; on a phone at the bottom even when the other bars are hidden.
                var y = height - (bars ? bottom : 0) - size.Height;
                tts_bar.SetBounds (0, Math.Max (0, y), width, size.Height);
                tts_bar.BringToFront ();
            }
        }

        private void ApplyTheme ()
        {
            var theme = ReaderTheme.For (preferences.Theme);
            PageView.BackColor = Colors.FromArgb (theme.PageBackground);
            PageView.ForeColor = Colors.FromArgb (theme.PageText);
            PageView.OverrideTextColor = theme.OverrideBookColors;
        }

        /// <summary>Re-reads every piece of chrome text from <see cref="Strings"/>, for the language
        /// <see cref="preferences"/> now names. Cascades to every child that has text of its own.</summary>
        private void ApplyLanguage ()
        {
            Strings.CurrentLanguage = preferences.Language;

            back_to_library.Text = back_to_library.ToolTipText = Strings.Get ("Library");
            return_button.Text = Strings.Get ("Back");
            return_button.ToolTipText = Strings.Get ("ReturnFromLinkTooltip");
            contents_button.Text = contents_button.ToolTipText = Strings.Get ("Contents");
            notes_button.Text = Strings.Get ("Notes");
            notes_button.ToolTipText = Strings.Get ("NotesTooltip");
            bookmark_button.Text = Strings.Get ("Bookmark");
            listen_button.Text = Strings.Get ("Listen");
            listen_button.ToolTipText = Strings.Get ("ListenTooltip");
            themes.Text = themes.ToolTipText = Strings.Get ("Theme");
            foreach (ToolStripMenuItem item in themes.DropDownItems)
                item.Text = Strings.ThemeName ((ThemeKind)item.Tag!);
            languages.Text = languages.ToolTipText = Strings.Get ("Language");

            notes.ApplyLanguage ();
            typography_button.ToolTipText = Strings.Get ("TextSize");
            typography.ApplyLanguage ();
            highlight_bar.ApplyLanguage ();
            note_editor.ApplyLanguage ();
            tts_bar.ApplyLanguage ();

            if (session is not null)
                ShowCurrent ();
            if (tts_bar.Visible)
                operations.Run (ShowVoicesAsync);
        }

        private LayoutSettings? CurrentLayoutSettings ()
        {
            var size = PageView.ClientSize;
            return size.Width < 100 || size.Height < 100 ? null : preferences.ToLayoutSettings (size.Width, size.Height);
        }

        /// <summary>Re-paginates for the current size and preferences, coalescing bursts (a window drag) into the latest.</summary>
        private void RequestRelayout ()
        {
            if (session is null || closed)
                return;
            relayout_pending = true;
            if (!relayout_running)
                operations.Run (RelayoutAsync);
        }

        private async Task RelayoutAsync ()
        {
            relayout_running = true;
            try {
                while (relayout_pending && session is not null && !closed) {
                    relayout_pending = false;
                    if (CurrentLayoutSettings () is not { } settings || settings == session.Settings)
                        continue;
                    await session.ChangeSettingsAsync (settings);
                    ShowCurrent ();
                }
            } finally {
                relayout_running = false;
            }
        }

        private void PositionChanged ()
        {
            ShowCurrent ();
            save_pending = true;
            save_timer.Stop ();
            save_timer.Start ();
        }

        private async Task SaveProgressAsync (CancellationToken ct)
        {
            if (!save_pending || session is null)
                return;
            save_pending = false;
            await library.SaveProgressAsync (book.Id, session.Locator, ct);
        }

        private void ShowCurrent ()
        {
            if (session is null)
                return;

            // Start decoding the page's images now rather than when it is first painted.
            foreach (var item in session.Page.Items.OfType<Layout.ImageItem> ())
                Image (item.Path);
            if (PageView.Page != session.Page)
                highlight_bar.HideBar ();
            PageView.ShowPage (session.Page, session.Settings);
            RefreshMarks ();
            chapter_label.Text = session.CurrentTocEntry ()?.Title ?? book.Title;
            page_label.Text = string.Format (CultureInfo.CurrentCulture, Strings.Get ("PageOfPages"), session.PageIndex + 1, session.Chapter.Pages.Count);
            percent_label.Text = session.Locator.Percent.ToString ("P0", CultureInfo.CurrentCulture);
            progress_line.Value = session.Locator.Percent;
            return_button.Visible = session.CanReturn;
            if (side_content == contents)
                SelectCurrentContentsEntry ();
        }

        // ── Reading aloud ────────────────────────────────────────────────────────

        /// <summary>Opens the reading-aloud bar and starts reading from this page, or stops and closes it.</summary>
        public async Task ToggleListeningAsync ()
        {
            if (tts_bar.Visible) {
                await StopListeningAsync ();
                tts_bar.Visible = false;
                listen_button.Checked = false;
                ArrangeChildren ();
                return;
            }
            if (Engine () is null) {
                tts_bar.Visible = true;
                tts_bar.StatusText = Strings.Get ("NoVoicesOnDevice");
                tts_bar.ShowEngines ([], null);
                listen_button.Checked = true;
                ArrangeChildren ();
                return;
            }
            tts_bar.Visible = true;
            tts_bar.Rate = preferences.TtsRate;
            listen_button.Checked = true;
            ArrangeChildren ();
            await ShowVoicesAsync ();
            await StartListeningAsync ();
        }

        /// <summary>Starts (or restarts) reading at the top of the page showing.</summary>
        public async Task StartListeningAsync ()
        {
            if (session is null || closed || Engine () is not { } engine)
                return;
            if (player is null) {
                var current = session;
                player = new TtsPlayer (engine, (spine, ct) => current.Engine.GetDocumentAsync (spine, ct), current.NextReadableChapter, current.Book.Metadata.Language);
                player.Speaking += (_, range) => BeginInvoke (() => operations.Run (() => OnSpokenAsync (range)));
                player.Stopped += (_, e) => BeginInvoke (() => OnTtsStopped (e));
                ApplySleep ();
            }
            var start = session.Page.StartPosition ?? session.Page.Items.Select (i => i.StartPosition).FirstOrDefault (p => p is not null);
            if (start is null)
                return;
            tts_bar.StatusText = "";
            await player.StartAsync (session.SpineIndex, start.Value, TtsSettingsFor (preferences));
            ShowListening (true, false);
        }

        public async Task StopListeningAsync ()
        {
            if (player is not null)
                await player.StopAsync ();
            PageView.Spoken = [];
            ShowListening (false, false);
        }

        private async Task TtsCommandAsync (TtsCommand command)
        {
            switch (command) {
            case TtsCommand.PlayPause when player?.IsPlaying == true:
                if (player.IsPaused)
                    player.Unpause ();
                else
                    player.Pause ();
                ShowListening (true, player.IsPaused);
                break;
            case TtsCommand.PlayPause:
                await StartListeningAsync ();
                break;
            case TtsCommand.Back when player is not null:
                await player.SkipAsync (-1);
                break;
            case TtsCommand.Forward when player is not null:
                await player.SkipAsync (1);
                break;
            case TtsCommand.Stop:
                await StopListeningAsync ();
                break;
            case TtsCommand.Close:
                await ToggleListeningAsync ();
                break;
            }
        }

        /// <summary>The engine in use: the one the preferences name if this device has it, else the first.</summary>
        private ITtsEngine? Engine ()
        {
            if (tts_engine is not null)
                return tts_engine;
            var engines = TtsEngines?.Invoke () ?? [];
            tts_engine = engines.FirstOrDefault (e => e.Id == EngineIdOf (preferences)) ?? engines.FirstOrDefault ();
            return tts_engine;
        }

        private static string? EngineIdOf (ReaderPreferences prefs)
            => prefs.TtsVoice is { } voice && voice.IndexOf (':') is > 0 and var colon ? voice[..colon] : null;

        /// <summary>Another engine (or the list changed): drop the player and carry on with the new one.</summary>
        public async Task SwitchEngineAsync ()
        {
            var wasPlaying = player?.IsPlaying == true;
            if (player is not null) {
                await player.DisposeAsync ();
                player = null;
            }
            tts_engine = null;
            PrepareVoice ();
            PageView.Spoken = [];
            await ShowVoicesAsync ();
            if (wasPlaying)
                await StartListeningAsync ();
            else
                ShowListening (false, false);
        }

        private TtsSettings TtsSettingsFor (ReaderPreferences prefs)
        {
            string? voice = null;
            if (prefs.TtsVoice is { } stored && tts_engine is not null && stored.StartsWith (tts_engine.Id + ":", StringComparison.Ordinal))
                voice = stored[(tts_engine.Id.Length + 1)..];
            return new TtsSettings (voice, null, prefs.TtsRate);
        }

        private async Task ShowVoicesAsync ()
        {
            tts_bar.ShowEngines (TtsEngines?.Invoke () ?? [], Engine ()?.Id);
            if (Engine () is not { } engine || !tts_bar.Visible)
                return;
            try {
                tts_bar.ShowVoices (await engine.GetVoicesAsync (), TtsSettingsFor (preferences).VoiceId);
            } catch (IOException ex) {
                tts_bar.StatusText = ex.Message;
            }
        }

        private void SetSleep (int minutes)
        {
            sleep_minutes = minutes;
            tts_bar.ShowSleep (minutes);
            ApplySleep ();
        }

        private void ApplySleep ()
        {
            if (player is null)
                return;
            player.SleepAtChapterEnd = sleep_minutes == -1;
            player.SleepAfter (sleep_minutes > 0 ? TimeSpan.FromMinutes (sleep_minutes) : null);
        }

        /// <summary>Follows the voice: turns to the page it is on, and highlights the sentence and the word.</summary>
        private async Task OnSpokenAsync (SpokenRange range)
        {
            if (session is null || closed || player?.IsPlaying != true)
                return;
            if (await session.ShowPositionAsync (range.SpineIndex, range.WordStart))
                ShowCurrent ();
            save_pending = true;
            save_timer.Stop ();
            save_timer.Start ();
            var accent = ReaderTheme.For (preferences.Theme).Accent;
            var marks = new List<Layout.PageMark> ();
            foreach (var rect in session.Page.TextRects (range.SentenceStart, range.SentenceEnd))
                marks.Add (new Layout.PageMark (rect, (accent & 0x00FFFFFF) | 0x28000000));
            foreach (var rect in session.Page.TextRects (range.WordStart, range.WordEnd))
                marks.Add (new Layout.PageMark (rect, (accent & 0x00FFFFFF) | 0x60000000));
            PageView.Spoken = marks;
        }

        private void OnTtsStopped (TtsStoppedEventArgs e)
        {
            PageView.Spoken = [];
            ShowListening (false, false);
            tts_bar.StatusText = e.Reason switch {
                TtsStopReason.EndOfBook => Strings.Get ("TheEnd"),
                TtsStopReason.SleepTimer => Strings.Get ("SleepTimerStopped"),
                TtsStopReason.Error => e.Message ?? Strings.Get ("ReadingAloudFailed"),
                _ => "",
            };
            if (e.Reason == TtsStopReason.SleepTimer) {
                sleep_minutes = 0;
                tts_bar.ShowSleep (0);
            }
        }

        // ── Highlights, notes and bookmarks ──────────────────────────────────────

        /// <summary>Highlights the selected passage in <paramref name="color"/>, optionally with a note.</summary>
        public async Task<Annotation?> HighlightSelectionAsync (string color = HighlightColors.Default, string? note = null)
        {
            if (selection is not { } current || session is null)
                return null;
            var saved = await library.SaveAnnotationAsync (book.Id, ReadingSession.NewHighlight (current, color, note));
            selection = null;
            PageView.ClearSelection ();
            highlight_bar.HideBar ();
            await ReloadAnnotationsAsync ();
            return saved;
        }

        /// <summary>Changes a highlight's colour and/or note (null leaves it as it is).</summary>
        public async Task ChangeAnnotationAsync (Annotation annotation, string? color = null, string? note = null)
        {
            var changed = annotation with { Color = color ?? annotation.Color, Note = note ?? annotation.Note };
            if (changed != annotation)
                await library.SaveAnnotationAsync (book.Id, changed);
            highlight_bar.HideBar ();
            await ReloadAnnotationsAsync ();
        }

        public async Task DeleteAnnotationAsync (Annotation annotation)
        {
            await library.DeleteAnnotationAsync (book.Id, annotation.Id);
            highlight_bar.HideBar ();
            await ReloadAnnotationsAsync ();
        }

        /// <summary>Bookmarks the page, or removes its bookmark.</summary>
        public async Task ToggleBookmarkAsync ()
        {
            if (session is null || closed)
                return;
            if (session.BookmarkOnPage (annotations) is { } existing)
                await library.DeleteAnnotationAsync (book.Id, existing.Id);
            else
                await library.SaveAnnotationAsync (book.Id, session.NewBookmark ());
            await ReloadAnnotationsAsync ();
        }

        public async Task GoToAsync (Annotation annotation)
        {
            if (session is null || closed || !await session.GoToAsync (annotation))
                return;
            PositionChanged ();
            if (IsNarrow)
                ToggleSide (null);
            PageView.Focus ();
        }

        /// <summary>Re-reads the annotations (after a change here, or another device's arriving by sync).</summary>
        public async Task ReloadAnnotationsAsync ()
        {
            if (closed)
                return;
            annotations = await library.GetAnnotationsAsync (book.Id);
            await FillNotesAsync ();
            RefreshMarks ();
        }

        /// <summary>Everything in the Notes panel as Markdown.</summary>
        public string ExportMarkdown ()
            => AnnotationExport.ToMarkdown (book.Title, book.Authors, annotations, a => chapter_titles.GetValueOrDefault (a.Id));

        private IReadOnlyDictionary<Guid, string?> chapter_titles = new Dictionary<Guid, string?> ();

        private async Task ExportToFileAsync ()
        {
            using var dialog = new SaveFileDialog {
                Title = Strings.Get ("ExportHighlightsAndNotes"),
                Filter = $"{Strings.Get ("FilterMarkdown")} (*.md)|*.md|{Strings.Get ("FilterAllFiles")} (*.*)|*.*",
                DefaultExt = "md",
                FileName = SafeFileName (book.Title) + Strings.Get ("NotesFileSuffix") + ".md",
            };
            if (await dialog.ShowDialogAsync () != DialogResult.OK || string.IsNullOrEmpty (dialog.FileName))
                return;
            using var stream = await dialog.OpenFileAsync ();
            using var writer = new StreamWriter (stream);
            await writer.WriteAsync (ExportMarkdown ());
        }

        private static string SafeFileName (string name)
        {
            var invalid = Path.GetInvalidFileNameChars ().Concat (['/', '\\', ':', '*', '?', '"', '<', '>', '|']).ToHashSet ();
            var safe = new string (name.Select (c => invalid.Contains (c) ? ' ' : c).ToArray ()).Trim ();
            return safe.Length == 0 ? Strings.Get ("UntitledBook") : safe.Length > 80 ? safe[..80].TrimEnd () : safe;
        }

        private async Task FillNotesAsync ()
        {
            if (session is null)
                return;
            chapter_titles = await session.ChapterTitlesAsync (annotations);
            notes.Show (annotations, a => chapter_titles.GetValueOrDefault (a.Id));
        }

        private void RefreshMarks ()
        {
            if (session is null)
                return;
            PageView.Highlights = session.HighlightsOnPage (annotations)
                .Select (h => new PageHighlight (h.Annotation, h.Rects, HighlightColors.ArgbOf (h.Annotation.Color), h.Annotation.HasNote))
                .ToList ();
            var bookmarked = session.BookmarkOnPage (annotations) is not null;
            PageView.Bookmarked = bookmarked;
            bookmark_button.Checked = bookmarked;
            var ribbon = bookmarked ? ToolbarIcons.Kind.Bookmark : ToolbarIcons.Kind.BookmarkOutline;
            bookmark_button.Tag = ribbon;
            bookmark_button.Image = ToolbarIcons.Draw (ribbon, Palette.Current.Text);
            bookmark_button.ToolTipText = Strings.Get (bookmarked ? "RemoveBookmark" : "BookmarkThisPage");
        }

        private void OnSelectionMade (PageSelectionEventArgs e)
        {
            selection = session?.Select (e.Start, e.End);
            if (selection is null) {
                PageView.ClearSelection ();
                return;
            }
            highlight_bar.ShowFor (null);
            PlaceBar (e.Bounds);
        }

        /// <summary>Puts the highlight bar just above the passage (in page view coordinates), or below it when there is no room.</summary>
        private void PlaceBar (Rectangle passage)
        {
            var size = highlight_bar.ContentSize;
            var origin = PointToClient (PageView.PointToScreen (Point.Empty));
            var x = Math.Clamp (origin.X + passage.X + passage.Width / 2 - size.Width / 2, 4, Math.Max (4, ClientSize.Width - size.Width - 4));
            var y = origin.Y + passage.Y - size.Height - 8;
            if (y < origin.Y + 4)
                y = origin.Y + passage.Bottom + 8;
            highlight_bar.SetBounds (x, Math.Min (y, Math.Max (0, ClientSize.Height - size.Height)), size.Width, size.Height);
            highlight_bar.BringToFront ();
        }

        private async Task OnHighlightActionAsync (HighlightActionEventArgs e)
        {
            var target = highlight_bar.Target;
            var text = target?.Text ?? selection?.Text;
            switch (e.Action) {
            case HighlightAction.Color when target is not null:
                await ChangeAnnotationAsync (target, color: e.Color);
                break;
            case HighlightAction.Color:
                await HighlightSelectionAsync (e.Color ?? HighlightColors.Default);
                break;
            case HighlightAction.Note:
                EditNote (target, target is null ? selection : null);
                break;
            case HighlightAction.Copy:
                if (text is not null)
                    await Clipboard.SetTextAsync (text);
                DismissSelection ();
                break;
            case HighlightAction.Delete when target is not null:
                await DeleteAnnotationAsync (target);
                break;
            default:
                DismissSelection ();
                break;
            }
        }

        private void DismissSelection ()
        {
            selection = null;
            highlight_bar.HideBar ();
            PageView.ClearSelection ();
        }

        /// <summary>Opens the note editor for an existing highlight, or for a selection (saved as a highlight with the note).</summary>
        public void EditNote (Annotation? target, SelectedPassage? pending)
        {
            if (target is null && pending is null)
                return;
            note_target = target;
            note_selection = pending;
            highlight_bar.HideBar ();
            note_editor.PlaceIn (body.Bounds);
            note_editor.Edit (target?.Text ?? pending!.Text, target?.Note);
        }

        private async Task SaveNoteAsync (string text)
        {
            var note = string.IsNullOrWhiteSpace (text) ? null : text.Trim ();
            var target = note_target;
            var pending = note_selection;
            CloseNoteEditor ();
            if (target is not null) {
                await library.SaveAnnotationAsync (book.Id, target with { Note = note });
                await ReloadAnnotationsAsync ();
            } else if (pending is not null) {
                selection = pending;
                await HighlightSelectionAsync (HighlightColors.Default, note);
            }
        }

        private void CloseNoteEditor ()
        {
            note_target = null;
            note_selection = null;
            note_editor.Visible = false;
            PageView.ClearSelection ();
            PageView.Focus ();
        }

        private void FillContents ()
        {
            contents.Nodes.Clear ();
            var entries = session!.Book.TableOfContents;
            if (entries.Count == 0) {
                // No table of contents: list the spine instead, so every chapter can still be reached.
                entries = session.Book.Spine.Where (s => s.Linear)
                    .Select (s => new TocEntry { Title = string.Format (CultureInfo.CurrentCulture, Strings.Get ("SectionN"), s.Index + 1), SpineIndex = s.Index, Path = s.Content.Path })
                    .ToList ();
            }
            foreach (var entry in entries)
                contents.Nodes.Add (Node (entry, contents.ForeColor));
            contents.ExpandAll ();

            static TreeNode Node (TocEntry entry, Color foreColor)
            {
                var node = new TreeNode (entry.Title) { Tag = entry, ForeColor = foreColor };
                foreach (var child in entry.Children)
                    node.Nodes.Add (Node (child, foreColor));
                return node;
            }
        }

        private void SelectCurrentContentsEntry ()
        {
            if (session?.CurrentTocEntry () is not { } current)
                return;
            foreach (var node in AllNodes (contents.Nodes)) {
                if (node.Tag == current) {
                    contents.SelectedNode = node;
                    node.EnsureVisible ();
                    return;
                }
            }

            static IEnumerable<TreeNode> AllNodes (IEnumerable<TreeNode> nodes)
            {
                foreach (var node in nodes) {
                    yield return node;
                    foreach (var child in AllNodes (node.Nodes))
                        yield return child;
                }
            }
        }

        /// <summary>Images for the page view, decoded on first use; null (a placeholder) until loaded.</summary>
        private SKImage? Image (string path)
        {
            if (images.TryGetValue (path, out var image))
                return image;
            images[path] = null;
            if (session is { } current)
                operations.Run (() => LoadImageAsync (current, path));
            return null;
        }

        private async Task LoadImageAsync (ReadingSession owner, string path)
        {
            byte[] bytes;
            try {
                bytes = await owner.Book.ReadResourceAsync (path);
            } catch (Exception ex) when (ex is FileNotFoundException or EpubException) {
                return;
            }
            var decoded = await Task.Run (() => SKImage.FromEncodedData (bytes));
            if (closed || owner != session) {
                decoded?.Dispose ();
                return;
            }
            images[path] = decoded;
            PageView.Invalidate ();
        }

        protected override void Dispose (bool disposing)
        {
            if (disposing) {
                save_timer.Dispose ();
                foreach (var image in images.Values)
                    image?.Dispose ();
                images.Clear ();
            }
            base.Dispose (disposing);
        }
    }
}
