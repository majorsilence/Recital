using System.Drawing;
using System.Globalization;
using Majorsilence.Forms;
using Majorsilence.Forms.Backends;
using Majorsilence.Forms.Drawing;
using Majorsilence.Recital.Core.Library;
using Majorsilence.Recital.Core.Sync;
using Majorsilence.Recital.Storage;
using Majorsilence.Recital.UI.Localization;

using Font = Majorsilence.Forms.Drawing.Font;

namespace Majorsilence.Recital.UI
{
    /// <summary>
    /// The library screen: a grid of covers (owner-drawn <see cref="ListView"/> tiles) or a details list,
    /// with search, sort, and import from the OS file picker or by dropping files on it.
    /// </summary>
    public class LibraryView : UserControl
    {
        private static readonly Size CoverSize = new (140, 210);
        private const int BarHeight = 60;

        private readonly LibraryService library;
        private readonly UiOperations operations;
        private readonly ListView list = new () {
            Dock = DockStyle.Fill,
            View = View.LargeIcon,
            MultiSelect = false,
            OwnerDraw = true,
            FullRowSelect = true,
            TileSize = new Size (CoverSize.Width + 28, CoverSize.Height + 108),
            BorderStyle = BorderStyle.None,
        };
        private readonly ToolStrip tool_strip = new () {
            Dock = DockStyle.Top,
            AutoSize = false,
            Height = BarHeight,
            GripStyle = ToolStripGripStyle.Hidden,
            Padding = new Padding (12, 11, 12, 11),
            ImageScalingSize = new Size (18, 18),
        };
        private readonly ContinueCard continue_card = new () { Dock = DockStyle.Top, Visible = false };
        private readonly ToolStripTextBox search = new ();
        private readonly ToolStripLabel heading = new ();
        private readonly ToolStripButton import = new () { Tag = ToolbarIcons.Kind.Import, Name = RecitalToolStripRenderer.Primary };
        private readonly ToolStripDropDownButton sort_button = new () { Tag = ToolbarIcons.Kind.Sort };
        private readonly ToolStripButton view_button = new ();
        private readonly StatusStrip status_strip = new () { Dock = DockStyle.Bottom, SizingGrip = false };
        private readonly ToolStripStatusLabel status = new () { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
        private readonly ToolStripStatusLabel sync_status = new () { TextAlign = ContentAlignment.MiddleRight };
        private readonly ToolStripDropDownButton sync_button = new () { Visible = false, Alignment = ToolStripItemAlignment.Right, Tag = ToolbarIcons.Kind.Sync };
        private readonly ToolStripMenuItem sync_now = new ();
        private readonly ToolStripMenuItem stop_syncing = new ();
        private readonly Dictionary<SyncHomeKind, ToolStripMenuItem> home_items = [];
        private readonly ToolStripButton import_remote = new () { Visible = false };
        private readonly WebDavPanel webdav = new ();
        private readonly RemoteBrowserPanel browser = new ();
        private IStorageProvider? remote;
        private string remote_name = "";
        private SyncMenu last_sync_menu = SyncMenu.Hidden;
        private readonly Label empty = new () {
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Fill,
            Visible = false,
        };
        private readonly Dictionary<string, Bitmap?> covers = new (StringComparer.Ordinal);
        private IReadOnlyList<LibraryBook> books = [];
        private LibrarySort sort = LibrarySort.Recent;
        private readonly ToolStripMenuItem open_item = new ();
        private ColumnHeader title_column = null!;
        private ColumnHeader author_column = null!;
        private ColumnHeader progress_column = null!;
        private ColumnHeader added_column = null!;

        public LibraryView (LibraryService library, UiOperations operations)
        {
            this.library = library;
            this.operations = operations;

            import.Click += (_, _) => operations.Run (ImportFromPickerAsync);
            search.TextChanged += (_, _) => ShowBooks ();
            foreach (var option in Enum.GetValues<LibrarySort> ()) {
                var item = new ToolStripMenuItem { Tag = option };
                item.Click += (_, _) => {
                    sort = option;
                    ShowBooks ();
                };
                sort_button.DropDownItems.Add (item);
            }
            view_button.Click += (_, _) => ToggleView ();

            foreach (var kind in new[] { SyncHomeKind.LocalFolder, SyncHomeKind.WebDav, SyncHomeKind.GoogleDrive, SyncHomeKind.Dropbox, SyncHomeKind.OneDrive }) {
                var item = new ToolStripMenuItem { Tag = kind };
                item.Click += (_, _) => ChooseHome (kind);
                home_items[kind] = item;
                sync_button.DropDownItems.Add (item);
            }
            sync_now.Click += (_, _) => SyncNowRequested?.Invoke (this, EventArgs.Empty);
            stop_syncing.Click += (_, _) => SyncFolderChosen?.Invoke (this, null);
            sync_button.DropDownItems.AddRange ([new ToolStripSeparator (), sync_now, stop_syncing]);
            import_remote.Click += (_, _) => operations.Run (OpenRemoteBrowserAsync);

            webdav.ConnectRequested += (_, credentials) => WebDavRequested?.Invoke (this, credentials);
            webdav.Cancelled += (_, _) => webdav.Visible = false;
            browser.NavigateRequested += (_, path) => operations.Run (() => browser.ShowFolderAsync (path));
            browser.ImportRequested += (_, _) => operations.Run (() => ImportFilesAsync (browser.PickedBooks ()));

            heading.Font = new Font (Font.FontFamily, 18, FontStyle.Bold);
            heading.Padding = new Padding (6, 0, 18, 0);
            search.AutoSize = false;
            search.Size = new Size (240, 34);
            import.Margin = new Padding (6, 0, 0, 0);
            if (search.TextBox is { } input) {
                input.Style.Border.Radius = 8;
            }
            foreach (var item in new ToolStripItem[] { import, import_remote, sort_button, view_button, sync_button })
                item.Padding = new Padding (12, 6, 12, 6);
            view_button.DisplayStyle = sync_button.DisplayStyle = ToolStripItemDisplayStyle.Image;
            sort_button.Alignment = view_button.Alignment = import.Alignment = import_remote.Alignment = ToolStripItemAlignment.Right;
            search.Margin = new Padding (6, 0, 0, 0);
            // Right-aligned items ignore their right margin, so a blank label keeps them off the edge.
            var edge = new ToolStripLabel { Alignment = ToolStripItemAlignment.Right, AutoSize = false, Width = 8 };
            tool_strip.Items.AddRange ([heading, search, import_remote, sort_button, view_button, sync_button, import, edge]);
            continue_card.Click += (_, _) => {
                if (continue_card.Book is { } book)
                    OpenRequested?.Invoke (this, book);
            };
            status_strip.Items.Add (status);
            status_strip.Items.Add (sync_status);

            title_column = list.Columns.Add ("", 320);
            author_column = list.Columns.Add ("", 200);
            progress_column = list.Columns.Add ("", 90, HorizontalAlignment.Right);
            added_column = list.Columns.Add ("", 120);
            list.DrawItem += DrawTile;
            // On a touch screen a tap opens the book; a desktop keeps double-click (a click selects).
            if (OperatingSystem.IsAndroid () || OperatingSystem.IsIOS ())
                list.Activation = ItemActivation.OneClick;
            list.ItemActivate += (_, _) => {
                if (list.SelectedItems.Count == 1 && list.SelectedItems[0].Tag is LibraryBook book)
                    OpenRequested?.Invoke (this, book);
            };

            var menu = new ContextMenuStrip ();
            open_item.Click += (_, _) => {
                if (list.SelectedItems.Count == 1 && list.SelectedItems[0].Tag is LibraryBook book)
                    OpenRequested?.Invoke (this, book);
            };
            menu.Items.Add (open_item);
            list.ContextMenuStrip = menu;

            AllowDrop = true;
            DragEnter += (_, e) => {
                if (e.Data?.GetDataPresent (DataFormats.FileDrop) == true)
                    e.Effect = DragDropEffects.Copy;
            };
            DragDrop += (_, e) => {
                if (e.Data?.GetData (DataFormats.FileDrop) is string[] paths)
                    operations.Run (() => ImportFilesAsync (paths));
            };

            Controls.Add (webdav);
            Controls.Add (browser);
            Controls.Add (list);
            Controls.Add (empty);
            Controls.Add (continue_card);
            Controls.Add (tool_strip);
            Controls.Add (status_strip);
            ApplyLanguage ();
        }

        /// <summary>Re-reads every piece of chrome text from <see cref="Strings"/>, including its own
        /// panels (<see cref="WebDavPanel"/>, <see cref="RemoteBrowserPanel"/>). Called once at
        /// construction and again, for the same keys, whenever <c>ReaderPreferences.Language</c> changes
        /// (via <see cref="MainForm"/>, the only place a book is not open to run
        /// <see cref="ReaderView.ApplyLanguage"/> from).</summary>
        public void ApplyLanguage ()
        {
            import.Text = Strings.Get ("Import");
            heading.Text = Strings.Get ("Library");
            if (search.TextBox is { } box)
                box.PlaceholderText = Strings.Get ("Search");
            continue_card.Invalidate ();
            search.ToolTipText = Strings.Get ("SearchTooltip");
            open_item.Text = Strings.Get ("Open");
            empty.Text = Strings.Get ("LibraryEmpty");
            title_column.Text = Strings.Get ("ColumnTitle");
            author_column.Text = Strings.Get ("ColumnAuthor");
            progress_column.Text = Strings.Get ("ColumnProgress");
            added_column.Text = Strings.Get ("ColumnAdded");

            SetViewButton ();
            UpdateSortLabel ();
            foreach (ToolStripMenuItem item in sort_button.DropDownItems)
                item.Text = SortName ((LibrarySort)item.Tag!);

            sync_button.Text = Strings.Get ("Sync");
            sync_now.Text = Strings.Get ("SyncNow");
            stop_syncing.Text = Strings.Get ("StopSyncing");
            foreach (var (kind, key) in new[] {
                (SyncHomeKind.LocalFolder, "SyncHomeLocalFolder"), (SyncHomeKind.WebDav, "SyncHomeWebDav"),
                (SyncHomeKind.GoogleDrive, "SyncHomeGoogleDrive"), (SyncHomeKind.Dropbox, "SyncHomeDropbox"), (SyncHomeKind.OneDrive, "SyncHomeOneDrive") })
                home_items[kind].Text = Strings.Get (key);
            ShowSync (last_sync_menu);

            webdav.ApplyLanguage ();
            browser.ApplyLanguage ();
        }

        public ListView List => list;
        public ContinueCard ContinueReading => continue_card;
        public IReadOnlyList<LibraryBook> Books => books;
        public string StatusText => status.Text ?? string.Empty;
        public string SyncStatusText => sync_status.Text ?? string.Empty;

        /// <summary>The books shown, in display order, after search and sort.</summary>
        public IReadOnlyList<LibraryBook> Shown => list.Items.Cast<ListViewItem> ().Select (i => (LibraryBook)i.Tag!).ToList ();

        public string SearchText {
            get => search.Text ?? string.Empty;
            set => search.Text = value;
        }

        public LibrarySort Sort {
            get => sort;
            set {
                sort = value;
                ShowBooks ();
            }
        }

        /// <summary>The theme's accent: selection and progress bars.</summary>
        public Color Accent {
            get;
            set {
                field = value;
                list.Invalidate ();
            }
        } = Colors.FromArgb (Core.Reading.ReaderTheme.Light.Accent);

        public event EventHandler<LibraryBook>? OpenRequested;

        /// <summary>The user picked a folder to sync with (null: stop syncing).</summary>
        public event EventHandler<string?>? SyncFolderChosen;

        /// <summary>The user chose Google Drive, Dropbox or OneDrive: sign in.</summary>
        public event EventHandler<SyncHomeKind>? CloudRequested;

        /// <summary>The user filled in the WebDAV form.</summary>
        public event EventHandler<WebDavCredentials>? WebDavRequested;

        public event EventHandler? SyncNowRequested;

        public WebDavPanel WebDav => webdav;
        public RemoteBrowserPanel RemoteBrowser => browser;

        /// <summary>
        /// Shows the sync menu (with the sync homes this build and device can use), the sync state in the status
        /// bar, and "Import from …" when the sync home can be browsed.
        /// </summary>
        public void ShowSync (SyncMenu menu)
        {
            last_sync_menu = menu;
            sync_button.Visible = menu.Available;
            foreach (var (kind, item) in home_items) {
                var possible = menu.CanConnect (kind);
                item.Visible = kind != SyncHomeKind.LocalFolder || possible;
                item.Enabled = possible;
                item.ToolTipText = possible ? "" : Strings.Get ("NotSetUpInThisBuild");
                item.Checked = menu.Home?.EffectiveKind == kind;
            }
            var syncing = menu.Home is not null;
            sync_now.Enabled = stop_syncing.Enabled = syncing;
            sync_button.ToolTipText = syncing
                ? string.Format (CultureInfo.CurrentCulture, Strings.Get ("SyncingWith"), menu.Home!.DisplayName)
                : Strings.Get ("SyncTooltip");
            sync_status.Text = SyncText (menu.Home?.DisplayName, menu.Status);
            ShowFooter ();

            remote = menu.Remote is { } r && r.Capabilities.HasFlag (StorageCapabilities.Browse) && menu.Home?.EffectiveKind != SyncHomeKind.LocalFolder ? r : null;
            remote_name = menu.Home is { } home ? SyncHome.Label (home.EffectiveKind) : "";
            import_remote.Visible = remote is not null;
            import_remote.Text = string.Format (CultureInfo.CurrentCulture, Strings.Get ("ImportFrom"), remote_name);
        }

        /// <summary>Opens the WebDAV form over the library (Sync > WebDAV…).</summary>
        public void ShowWebDavForm ()
        {
            webdav.SetBounds (Math.Max (0, (Width - 420) / 2), 40, Math.Min (Width, 420), Math.Max (200, Math.Min (Height - 50, 440)));
            webdav.Open ();
        }

        /// <summary>The WebDAV form, after a failed attempt: says why (keeping what was typed).</summary>
        public void ShowWebDavError (string message)
        {
            webdav.Visible = true;
            webdav.BringToFront ();
            webdav.ShowMessage (message);
        }

        /// <summary>A few words on the sync state, for the status bar.</summary>
        public static string SyncText (string? home, SyncStatus? sync)
        {
            if (home is null || sync is null)
                return string.Empty;
            var waiting = sync.Pending > 0 ? string.Format (CultureInfo.CurrentCulture, Strings.Get ("SyncWaiting"), sync.Pending) : "";
            return sync.State switch {
                SyncState.Syncing => Strings.Get ("Syncing"),
                SyncState.Offline => string.Format (CultureInfo.CurrentCulture, Strings.Get ("SyncCantReach"), home) + waiting,
                SyncState.SignInNeeded => Strings.Get ("SyncSignInAgain") + waiting,
                SyncState.NewerFormat => Strings.Get ("SyncNeedsNewerRecital"),
                _ when sync.LastSuccess is { } last => string.Format (CultureInfo.CurrentCulture, Strings.Get ("SyncedAt"), last.ToLocalTime ().ToString ("t", CultureInfo.CurrentCulture)) + waiting,
                _ => Strings.Get ("SyncNotYet") + waiting,
            };
        }

        private void ChooseHome (SyncHomeKind kind)
        {
            switch (kind) {
            case SyncHomeKind.LocalFolder:
                operations.Run (ChooseSyncFolderAsync);
                break;
            case SyncHomeKind.WebDav:
                ShowWebDavForm ();
                break;
            default:
                CloudRequested?.Invoke (this, kind);
                break;
            }
        }

        /// <summary>Opens the browser on the sync home's storage, at its root.</summary>
        public async Task OpenRemoteBrowserAsync ()
        {
            if (remote is null)
                return;
            browser.SetBounds (Math.Max (0, (Width - 560) / 2), 30, Math.Min (Width, 560), Math.Max (200, Height - 60));
            browser.Open (remote, remote_name);
            await browser.ShowFolderAsync ("");
        }

        /// <summary>Re-reads the library from the sync home.</summary>
        public async Task RefreshAsync (CancellationToken ct = default)
        {
            books = await library.ListAsync (ct);
            foreach (var book in books)
                if (!covers.ContainsKey (book.Id))
                    covers[book.Id] = book.Meta.HasCover ? await LoadCoverAsync (book.Id, ct) : null;
            ShowBooks ();
        }

        /// <summary>Imports files by path, reporting each outcome in the status bar.</summary>
        public Task ImportFilesAsync (IEnumerable<string> paths, CancellationToken ct = default)
            => ImportFilesAsync (paths.Select (PickedFile.FromPath), ct);

        /// <summary>
        /// Imports picked files, reporting each outcome in the status bar. They are read as streams, so files
        /// the platform gives no path (Android content URIs, iOS and browser handles) import too.
        /// </summary>
        public async Task ImportFilesAsync (IEnumerable<PickedFile> files, CancellationToken ct = default)
        {
            var added = 0;
            var messages = new List<string> ();
            foreach (var file in files) {
                try {
                    await using var stream = await file.OpenReadAsync (ct);
                    var result = await library.ImportAsync (stream, file.Name, ct);
                    if (result.AlreadyInLibrary)
                        messages.Add (string.Format (CultureInfo.CurrentCulture, Strings.Get ("AlreadyInLibrary"), result.Book.Title));
                    else
                        added++;
                } catch (Exception ex) when (ex is BookImportException or IOException or UnauthorizedAccessException) {
                    messages.Add (ex is BookImportException ? ex.Message : string.Format (CultureInfo.CurrentCulture, Strings.Get ("CouldNotRead"), file.Name, ex.Message));
                }
            }

            if (added > 0)
                messages.Insert (0, added == 1 ? Strings.Get ("Added1Book") : string.Format (CultureInfo.CurrentCulture, Strings.Get ("AddedNBooks"), added));
            status.Text = string.Join (" ", messages);
            await RefreshAsync (ct);
            ShowFooter ();
        }

        private async Task ImportFromPickerAsync ()
        {
            using var dialog = new OpenFileDialog {
                Title = Strings.Get ("ImportBooks"),
                Filter = $"{Strings.Get ("FilterEpubBooks")} (*.epub)|*.epub",
                Multiselect = true,
            };
            if (await dialog.ShowDialogAsync () != DialogResult.OK)
                return;
            await ImportFilesAsync (dialog.SelectedFiles);
        }

        /// <summary>Asks for a folder to sync with (the OS folder picker), then raises <see cref="SyncFolderChosen"/>.</summary>
        public async Task ChooseSyncFolderAsync ()
        {
            using var dialog = new FolderBrowserDialog {
                Description = Strings.Get ("ChooseSyncFolderDescription"),
                UseDescriptionForTitle = false,
                ShowNewFolderButton = true,
            };
            if (await dialog.ShowDialogAsync () != DialogResult.OK || string.IsNullOrEmpty (dialog.SelectedPath))
                return;
            SyncFolderChosen?.Invoke (this, dialog.SelectedPath);
        }

        private async Task<Bitmap?> LoadCoverAsync (string id, CancellationToken ct)
        {
            var bytes = await library.ReadCoverAsync (id, ct);
            if (bytes is null)
                return null;
            try {
                return new Bitmap (new MemoryStream (bytes));
            } catch (ArgumentException) {
                return null;
            }
        }

        private void ShowBooks ()
        {
            var shown = LibraryQuery.Apply (books, SearchText, sort);
            var selected = list.SelectedItems.Count == 1 ? (list.SelectedItems[0].Tag as LibraryBook)?.Id : null;

            list.BeginUpdate ();
            list.Items.Clear ();
            foreach (var book in shown) {
                var item = new ListViewItem (book.Title) { Tag = book, ForeColor = list.ForeColor };
                item.SubItems.Add (book.Authors);
                item.SubItems.Add (book.Progress is null ? "" : book.Percent.ToString ("P0", CultureInfo.CurrentCulture));
                item.SubItems.Add (book.Meta.AddedAt.ToLocalTime ().ToString ("d", CultureInfo.CurrentCulture));
                foreach (ListViewItem.ListViewSubItem sub in item.SubItems)
                    sub.ForeColor = list.ForeColor;
                list.Items.Add (item);
                if (book.Id == selected)
                    item.Selected = true;
            }
            list.EndUpdate ();

            empty.Visible = books.Count == 0;
            list.Visible = books.Count > 0;
            ShowContinue ();
            if (books.Count > 0 && shown.Count == 0)
                status.Text = string.Format (CultureInfo.CurrentCulture, Strings.Get ("NoBooksMatch"), SearchText);
            UpdateSortLabel ();
            ShowFooter ();
        }

        // The status bar is there when it has something to say.
        private void ShowFooter ()
            => status_strip.Visible = !string.IsNullOrEmpty (status.Text) || !string.IsNullOrEmpty (sync_status.Text);

        /// <summary>The book being read, offered above the covers (not while searching or in the list).</summary>
        private void ShowContinue ()
        {
            var book = SearchText.Length > 0 || list.View != View.LargeIcon
                ? null
                : LibraryQuery.Apply (books, "", LibrarySort.Recent).FirstOrDefault (b => b.Progress is not null && b.Percent < 0.995);
            continue_card.Show (book, book is null ? null : covers.GetValueOrDefault (book.Id));
            // Short windows (a phone on its side) keep their height for the covers.
            continue_card.Visible = book is not null && Height >= 480;
        }

        protected override void OnSizeChanged (EventArgs e)
        {
            base.OnSizeChanged (e);
            // A phone has no room for the heading, a wide search box and a labelled sort.
            var narrow = Width < ReaderView.NarrowWidth;
            heading.Visible = !narrow;
            search.Width = narrow ? 110 : 240;
            import.DisplayStyle = sort_button.DisplayStyle = narrow ? ToolStripItemDisplayStyle.Image : ToolStripItemDisplayStyle.ImageAndText;
            ShowContinue ();
        }

        private void ToggleView ()
        {
            list.View = list.View == View.LargeIcon ? View.Details : View.LargeIcon;
            SetViewButton ();
            ShowContinue ();
        }

        /// <summary>Labels and icons <see cref="view_button"/> with the view a click switches TO.</summary>
        private void SetViewButton ()
        {
            var toList = list.View == View.LargeIcon;
            view_button.Text = view_button.ToolTipText = Strings.Get (toList ? "List" : "Covers");
            var kind = toList ? ToolbarIcons.Kind.List : ToolbarIcons.Kind.Grid;
            view_button.Tag = kind;
            view_button.Image = ToolbarIcons.Draw (kind, view_button.ForeColor.IsEmpty ? Color.Black : view_button.ForeColor);
        }

        private void UpdateSortLabel ()
        {
            sort_button.Text = string.Format (CultureInfo.CurrentCulture, Strings.Get ("SortColon"), SortName (sort));
            foreach (ToolStripMenuItem item in sort_button.DropDownItems)
                item.Checked = (LibrarySort)item.Tag! == sort;
        }

        private static string SortName (LibrarySort sort) => sort switch {
            LibrarySort.Recent => Strings.Get ("SortRecent"),
            LibrarySort.Title => Strings.Get ("ColumnTitle"),
            LibrarySort.Author => Strings.Get ("ColumnAuthor"),
            _ => Strings.Get ("ColumnProgress"),
        };

        /// <summary>
        /// A cover tile: the cover on a soft shadow (or a lettered placeholder), the title, the author and
        /// a progress bar. Owner draw works in device pixels (plan 0.2), so every length is scaled.
        /// </summary>
        private void DrawTile (object? sender, DrawListViewItemEventArgs e)
        {
            if (list.View != View.LargeIcon || e.Item.Tag is not LibraryBook book) {
                e.DrawDefault = true;
                return;
            }

            var g = e.Graphics;
            var scale = LogicalToDeviceUnits (1000) / 1000f;
            int S (int logical) => (int)Math.Round (logical * scale);

            var palette = Palette.Current;
            var bounds = e.Bounds;

            if (e.Item.Selected)
                Draw.FillRounded (g, Colors.Mix (list.BackColor, Accent, 0.14f), Rectangle.Inflate (bounds, -S (2), -S (2)), S (12));

            var box = new Rectangle (bounds.X + (bounds.Width - S (CoverSize.Width)) / 2, bounds.Y + S (10), S (CoverSize.Width), S (CoverSize.Height));
            if (covers.GetValueOrDefault (book.Id) is { } image) {
                // Fit inside the cover box, keeping the aspect ratio, bottom-aligned like books on a shelf.
                var ratio = Math.Min (box.Width / (float)image.Width, box.Height / (float)image.Height);
                var size = new Size ((int)(image.Width * ratio), (int)(image.Height * ratio));
                var cover = new Rectangle (box.X + (box.Width - size.Width) / 2, box.Bottom - size.Height, size.Width, size.Height);
                Draw.Shadow (g, cover, S (4), scale);
                g.DrawImage (image, cover);
                Draw.StrokeRounded (g, Color.FromArgb (30, 0, 0, 0), cover, 1, scale);
            } else {
                Draw.Shadow (g, box, S (6), scale);
                Draw.FillRounded (g, palette.AccentSoft, box, S (6));
                using var ink = new SolidBrush (palette.Text);
                using var font = new Font (Font.FontFamily, Font.Size * 1.15f * scale, FontStyle.Bold);
                using var centred = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString (book.Title, font, ink, RectangleF.Inflate (box, -S (12), -S (12)), centred);
            }

            using var format = new StringFormat { Trimming = StringTrimming.EllipsisCharacter };
            var y = box.Bottom + S (10);
            using (var ink = new SolidBrush (palette.Text))
            using (var font = new Font (Font.FontFamily, Font.Size * scale, FontStyle.Bold))
                g.DrawString (book.Title, font, ink, new RectangleF (box.X, y, box.Width, S (40)), format);

            y += S (40);
            using (var ink = new SolidBrush (palette.Muted))
            using (var font = new Font (Font.FontFamily, Font.Size * 0.88f * scale))
                g.DrawString (book.Authors, font, ink, new RectangleF (box.X, y, box.Width, S (18)), format);

            if (book.Progress is not null) {
                var bar = new Rectangle (box.X, y + S (24), box.Width, Math.Max (2, S (4)));
                Draw.FillRounded (g, palette.Border, bar, bar.Height / 2f);
                var done = bar.Width * (float)Math.Clamp (book.Percent, 0, 1);
                if (done > 0)
                    Draw.FillRounded (g, Accent, new RectangleF (bar.X, bar.Y, Math.Max (bar.Height, done), bar.Height), bar.Height / 2f);
            }
        }

        protected override void Dispose (bool disposing)
        {
            if (disposing) {
                foreach (var cover in covers.Values)
                    cover?.Dispose ();
                covers.Clear ();
            }
            base.Dispose (disposing);
        }
    }

    /// <summary>What the library's Sync menu shows.</summary>
    /// <param name="Available">The menu shows at all (there is local app data to keep the choice in).</param>
    /// <param name="Home">The current sync home, or null.</param>
    /// <param name="Status">The engine's latest status, or null.</param>
    /// <param name="CanConnect">Whether each kind of sync home can be chosen here.</param>
    /// <param name="Remote">The sync home's storage, offered for importing when it can be browsed.</param>
    public sealed record SyncMenu (bool Available, SyncHomeSettings? Home, SyncStatus? Status, Func<SyncHomeKind, bool> CanConnect, IStorageProvider? Remote)
    {
        public static SyncMenu Hidden { get; } = new (false, null, null, _ => false, null);
    }
}
