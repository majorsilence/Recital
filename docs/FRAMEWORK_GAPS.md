# Majorsilence.Forms gaps

Every place Recital hit a missing, stubbed or WinForms-divergent Majorsilence.Forms behaviour, per plan
section 0.2. Local workarounds are marked `// FRAMEWORK-GAP: <id>` (or the XML-comment equivalent) in
code, so `git grep FRAMEWORK-GAP` finds each one.

Severity: **blocker** (cannot ship the feature), **major** (workaround costs real effort or
fidelity), **minor** (cosmetic or cheap to work around), **scope** (a question of what the framework
should cover, not a bug).

Phase 5 (sync engine, sync folder menu, folder picker) found no new gaps. Phase 6 found GAP-012. Phase 7 (cloud sync UI) found none. Phase 8 found GAP-013. Starting Phase 10 found GAP-014.

| ID | Area | Backends | Severity | Status |
|---|---|---|---|---|
| GAP-001 | Packaging: no `net10.0-ios` asset in `Majorsilence.Forms.Avalonia` | Avalonia iOS | blocker (iOS) | Fixed in 26.11.5 by [Forms PR #478](https://github.com/majorsilence/Majorsilence.Forms/pull/478); Recital pins 26.11.6 |
| GAP-002 | No pixel-diff/baseline helper for Headless renders | Headless | scope | Fixed in 26.11.6 by [Forms PR #489](https://github.com/majorsilence/Majorsilence.Forms/pull/489); Recital's workaround removed |
| GAP-003 | Headless renders depend on the host OS (chrome policy, system fonts) | Headless | major (for UI tests) | Fixed in 26.11.6 by [Forms PR #488](https://github.com/majorsilence/Majorsilence.Forms/pull/488); Recital's workaround removed |
| GAP-004 | `Theme.UIFont` honours only the typeface's family name, not the typeface | all | major | Fixed in 26.11.6 by [Forms PR #487](https://github.com/majorsilence/Majorsilence.Forms/pull/487); Recital's workaround removed |
| GAP-005 | File dialogs return paths only; mobile and browser pickers give nothing openable | Avalonia Android, iOS, Browser | blocker (mobile/browser import) | Fixed in 26.11.6 by [Forms PR #484](https://github.com/majorsilence/Majorsilence.Forms/pull/484); library import reads picked files as streams |
| GAP-006 | Headless cannot inject touch gestures (swipe, pinch, long press) | Headless | minor | Fixed in 26.11.6 by [Forms PR #485](https://github.com/majorsilence/Majorsilence.Forms/pull/485); `BookPageView` swipe test added |
| GAP-007 | No UI `SynchronizationContext` on the Headless backend | Headless | minor | Fixed in 26.11.6 by [Forms PR #486](https://github.com/majorsilence/Majorsilence.Forms/pull/486); Recital's workaround removed |
| GAP-008 | `ToolStripDropDownButton` text wraps: measured with 6px less arrow room than drawn | all | minor | Fixed in 26.11.6 by [Forms PR #480](https://github.com/majorsilence/Majorsilence.Forms/pull/480); Recital's workaround removed |
| GAP-009 | Toolbar item text ignores `ToolStripItem.ForeColor` and `ToolStrip.ForeColor` | all | major (dark themes) | Fixed in 26.11.6 by [Forms PR #481](https://github.com/majorsilence/Majorsilence.Forms/pull/481); Recital's workaround removed |
| GAP-010 | `SplitContainer.Panel1Collapsed` leaves the splitter bar showing | all | minor | Fixed in 26.11.6 by [Forms PR #482](https://github.com/majorsilence/Majorsilence.Forms/pull/482); Recital's workaround removed |
| GAP-011 | `Application.SetDefaultFont` does not change the typeface controls draw with | all | minor | Fixed in 26.11.6 by [Forms PR #483](https://github.com/majorsilence/Majorsilence.Forms/pull/483); Recital's workaround removed |
| GAP-012 | `SaveFileDialog` returns a path only; mobile and browser save pickers give nothing writable | Avalonia Android, iOS, Browser | major (export on mobile/browser) | Fixed in 26.11.14 by [Forms PR #512](https://github.com/majorsilence/Majorsilence.Forms/pull/512) (`SaveFileDialog.OpenFileAsync`); Recital pins 26.11.14 and exports to file everywhere |
| GAP-013 | No streaming audio output on the desktop backends (gapless PCM with a play position) | Avalonia desktop | scope (major for reading aloud) | Fixed on the desktop in 26.13.0 by [Forms PR #877](https://github.com/majorsilence/Majorsilence.Forms/pull/877) (`Media.AudioStream`); Recital's desktop outputs removed. Android and iOS keep their own |
| GAP-014 | The browser head starts but draws nothing in headless Firefox; a start-up call blocks the main thread over 10 s | Avalonia Browser | Low: headless Firefox only | Resolved: it draws in Brave (checked by hand 2026-10-18), and headless Brave starts it in about 1.3 s (2026-10-20); the 10 s call was headless Firefox's |
| GAP-015 | Tool strip drop-down menus never appear on Android (single-view host) | Avalonia single-view (Android, iOS; browsers above a pixel ratio of 1) | major (Theme, Engine, Voice and speed menus on phones) | Fixed in 26.11.14 by [Forms PR #509](https://github.com/majorsilence/Majorsilence.Forms/pull/509); Recital pins 26.11.14 |
| GAP-016 | Tool strip captions wrap their last letter at fractional scales ("Bookmar" over "k") | All Avalonia heads at a fractional scale (phones at 2.625) | minor (looks broken on phones) | Fixed in 26.11.14 by [Forms PR #510](https://github.com/majorsilence/Majorsilence.Forms/pull/510); Recital pins 26.11.14 |
| GAP-017 | A tool strip drop-down reopened on Android can come out only as wide as its button, cutting its items off | Avalonia Android (single view) | minor (labels cut, items still work) | Fixed in 26.11.14 by [Forms PR #511](https://github.com/majorsilence/Majorsilence.Forms/pull/511); Recital pins 26.11.14 |
| GAP-018 | An unselected `TreeView` node or `ListView` item/sub-item with no colour of its own draws in a fixed framework default, not the control's own `ForeColor` | all | major (Black theme: Contents, Notes and the library's Details view go unreadable) | Fixed in 26.13.0 by [Forms PR #877](https://github.com/majorsilence/Majorsilence.Forms/pull/877); Recital's workaround removed |
| GAP-019 | A scroll bar with the upstream look ignores the theme | all | cosmetic | Fixed in 26.13.0 by [Forms PR #877](https://github.com/majorsilence/Majorsilence.Forms/pull/877) |
| GAP-020 | A `StatusStrip` label that is not `Spring` takes a fixed 120px, squeezing the `Spring` one | all | minor | Fixed in 26.13.0 by [Forms PR #877](https://github.com/majorsilence/Majorsilence.Forms/pull/877); Recital's workaround removed |
| GAP-021 | A drop-down button reserves arrow space when `ShowDropDownArrow` is false | all | minor | Fixed in 26.13.0 by [Forms PR #877](https://github.com/majorsilence/Majorsilence.Forms/pull/877); Recital's workaround removed |
| GAP-022 | Caption buttons keep their old colours after a theme change | all | minor | Fixed in 26.13.0 by [Forms PR #855](https://github.com/majorsilence/Majorsilence.Forms/pull/855); Recital's workaround removed |
| GAP-023 | `AudioStream` cannot name its stream or give it a media role | Linux desktop | minor | Open; accepted |

---

## GAP-001: `Majorsilence.Forms.Avalonia` on nuget.org has no `net10.0-ios` asset

- **Found:** Phase 1, setting up `hosts/Majorsilence.Recital.iOS`, framework 26.11.4.
- **Expected:** The package ships the same `net10.0-ios` row the source project builds with
  `EnableIOSHead`, as it does for `net10.0-android` and `net10.0-browser`. `Application.RunIOS` and
  `IosAudioBackend` are documented and used by `samples/Gallery.iOS`.
- **Actual:** The 26.11.4 nuspec lists `net8.0`, `net10.0`, `net10.0-android36.0` and
  `net10.0-browser1.0` only. `publish-nuget.yml` and `release.yml` pack `Majorsilence.Forms.Avalonia` on
  Linux in the `PACKABLE_PROJECTS` loop with `-p:EnableAndroidTarget=true`, and the iOS row can only build on
  macOS. On `net10.0-ios`, NuGet falls back to the plain `net10.0` desktop asset (and its
  `Avalonia.Desktop` dependency), so none of the iOS-specific backend code is present.
- **Repro:**
  `curl -s https://api.nuget.org/v3-flatcontainer/majorsilence.forms.avalonia/26.11.4/majorsilence.forms.avalonia.nuspec | grep targetFramework`
- **Severity:** blocker for the iOS head (plan phases 4, 8 and 10). Phase 1 only needs it to build.
- **Workaround:** none was possible. The iOS head built against the fallback asset until Recital moved to 26.11.5.
- **Fix:** [Majorsilence.Forms PR #478](https://github.com/majorsilence/Majorsilence.Forms/pull/478) (branch `fix/avalonia-ios-package`). It packs `Majorsilence.Forms.Avalonia` in the
  macOS job with both mobile workloads, the way `Majorsilence.Forms.Essentials` already is.

## GAP-002: No pixel-diff/baseline helper for Headless renders

- **Found:** Phase 1, `Majorsilence.Recital.UI.Tests`.
- **Expected:** Plan 0.3 calls the Headless backend "pixel-diff capable". `HeadlessRenderer.CapturePng`
  provides the render, but comparing it against a committed baseline, with a tolerance for cross-OS
  anti-aliasing, is left to each app.
- **Actual:** Majorsilence.Forms' own tests assert on pixels ad hoc. There is no shared helper.
- **Severity:** scope. Should every consumer write its own, or should `Majorsilence.Forms.Headless`
  offer `AssertMatchesBaseline`?
- **Workaround:** `tests/Majorsilence.Recital.UI.Tests/PixelBaseline.cs` (about 70 lines, SkiaSharp).
- **Fix:** [Forms PR #489](https://github.com/majorsilence/Majorsilence.Forms/pull/489) adds `Majorsilence.Forms.Headless.PixelComparison` (tolerant compare, diff image).
- **Resolved:** Recital pins 26.11.6; `PixelBaseline` compares with `PixelComparison` and writes its diff image.

## GAP-003: Headless renders depend on the host OS

- **Found:** Phase 1, the first CI run of `Majorsilence.Recital.UI.Tests`, on framework 26.11.4.
- **Expected:** An offscreen test backend whose output depends only on the code under test, so one
  machine can produce a baseline that another machine reproduces.
- **Actual:** Two kinds of host dependence:
  1. *Chrome.* `Form`'s constructor sets `UseSystemDecorations = true` on macOS, so a Headless render
     there has no title bar while Windows and Linux draw the custom one. The CI macOS render of an
     empty `MainForm` is a blank grey rectangle.
  2. *Fonts.* `Theme`'s default UI font is `"Segoe UI Emoji"` on Windows and `"sans-serif"` elsewhere, resolved
     through the machine's font manager. `FontSubstitution.ResolveWhereNoSystemFonts` only uses the embedded
     Noto/Liberation faces when the platform has *no* fonts. The CI Ubuntu 24.04 image and a local
     Ubuntu 26.04 machine rendered the same title 319 pixels apart.
- **Repro:** `HeadlessRenderer.Use (); HeadlessRenderer.CapturePng (new Form { Text = "Recital" }, 1000, 700);`
  on macOS vs Linux, or on two Linux machines with different fonts installed.
- **Severity:** major for pixel tests. Without a workaround, every baseline is tied to one machine image.
- **Workaround:** `tests/Majorsilence.Recital.UI.Tests/HeadlessTestEnvironment.cs` sets
  `MF_FORCE_CUSTOM_CHROME=1`, the switch Majorsilence.Forms' own CI uses. It also registers the Noto Sans faces
  that `Majorsilence.Forms.Drawing.Common` embeds as the UI font (see GAP-004), finding them by manifest
  resource name, which is not a public contract. With both in place, a local Ubuntu 26.04 render matches
  the CI Ubuntu 24.04 baseline. Baselines are still per OS, because each OS's Skia anti-aliases the same
  font differently (about 200 pixels on the title); that is expected, not a gap.
- **Fix:** [Forms PR #488](https://github.com/majorsilence/Majorsilence.Forms/pull/488) adds `HeadlessRenderer.UseDeterministic ()`: custom chrome everywhere and
  the bundled Noto Sans as UI, bold and default font, restored on dispose. It builds on #483 (GAP-011).

- **Phase 4 addition:** controls that draw with `Control.Font` (the tree view, owner-drawn list tiles)
  use `SystemFonts.DefaultFont`, which also resolves to the machine's own sans-serif; `HeadlessTestEnvironment`
  pins it to the embedded Noto Sans with `Application.SetDefaultFont`, and pins the culture to en-US.
- **Resolved:** Recital pins 26.11.6; `HeadlessTestEnvironment` calls `HeadlessRenderer.UseDeterministic ()`.

## GAP-004: `Theme.UIFont` honours only the typeface's family name

- **Found:** Phase 1, reviewing CI renders after the GAP-003 workaround.
- **Expected:** `Theme.UIFont = someTypeface` makes controls draw with that typeface, as the property's
  type (`SKTypeface`) suggests.
- **Actual:** Text layout goes through `CachingFontMapper`, which resolves a face from the style's
  family *name*: first `PrivateFontRegistry`, then the platform font manager. A typeface created with
  `SKTypeface.FromData`/`FromStream` is never used directly. Where its family is not installed, text
  silently renders in the system UI font: Helvetica on the macOS runner, Segoe UI on Windows.
- **Repro:** On Windows or macOS without Noto Sans installed,
  `Theme.UIFont = SKTypeface.FromStream (notoSansStream);` then render a `Form` with a title. The
  title is not Noto Sans.
- **Severity:** major. An app bundling its own UI font (Recital will, for consistent typography across
  devices) has to know to go through `PrivateFontCollection` as well.
- **Workaround:** register the same font bytes with `PrivateFontCollection.AddMemoryFont` before
  assigning `Theme.UIFont`, which is what WinForms code that bundles a font does anyway.
- **Fix:** [Forms PR #487](https://github.com/majorsilence/Majorsilence.Forms/pull/487): the `UIFont`/`UIFontBold` setters register a typeface the font manager
  cannot find by name with `PrivateFontRegistry`, and unregister it when replaced.
- **Resolved:** Recital pins 26.11.6; the `PrivateFontCollection` registration went with GAP-003's workaround.

## GAP-005: File dialogs return paths only

- **Found:** Phase 4, library import, framework 26.11.4.
- **Expected:** a way to read the file the user picked on every backend. WinForms is path-based, but
  `OpenFileDialog.OpenFile ()` exists to hand back a stream, and on Android (content URIs), iOS
  (security-scoped URLs) and the browser (no file system) a stream is the only thing that works.
- **Actual:** `IWindowBackend.ShowOpenFileDialog` returns `string[]`. The Avalonia backend maps each
  `IStorageFile` with `GetFullPath ()`, which is `file.Path.LocalPath`: for a `content://` URI that is
  a path nothing can open, and in the browser there is none. `OpenFileDialog.OpenFile ()` is
  `File.OpenRead (FileName)`.
- **Repro:** on Android, `new OpenFileDialog ().ShowDialogAsync ()`, pick a file from Downloads, then
  `File.OpenRead (dialog.FileName)` throws.
- **Severity:** blocker for importing on Android, iOS and the browser (Phase 10 needs it); none on desktop.
- **Workaround:** none yet; `LibraryView.ImportFilesAsync` is marked. Desktop import works.
- **Fix:** [Forms PR #484](https://github.com/majorsilence/Majorsilence.Forms/pull/484): an optional `IPickedFileBackend` returns `PickedFile`s (name, path when
  there is one, `OpenReadAsync`); the Avalonia hosts and Headless implement it, and `OpenFileDialog` gains
  `SelectedFiles` and `OpenFileAsync`. Once released, `LibraryView.ImportFilesAsync` reads through them.
- **Resolved:** Recital pins 26.11.6; `LibraryView.ImportFilesAsync` takes `PickedFile`s and the picker passes `OpenFileDialog.SelectedFiles`; `ImportsAFileThePickerGivesNoPath` covers a pick with no path.

## GAP-006: Headless cannot inject touch gestures

- **Found:** Phase 4, `BookPageView` swipe handling.
- **Expected:** `HeadlessRenderer` can raise every input the neutral pipeline has, so a control's
  gesture handling can be tested.
- **Actual:** `WindowBase.HandleSwipe`, `HandlePinch`, `HandleLongPress` and `HandleScrollGesture` are
  internal, and `HeadlessRenderer` has mouse, wheel, key and text injection only.
- **Severity:** minor. `BookPageView.OnSwipe` is untested; the mouse-drag path, which is also what a
  touch drag arrives as, is tested.
- **Fix:** [Forms PR #485](https://github.com/majorsilence/Majorsilence.Forms/pull/485) adds `HeadlessRenderer.Swipe/Pinch/LongPress/ScrollGesture`.
- **Resolved:** Recital pins 26.11.6; `ReaderTests.SwipingTurnsPagesOnAPhone`.

## GAP-007: No UI `SynchronizationContext` on the Headless backend

- **Found:** Phase 4, UI tests.
- **Expected:** as on Avalonia (and in WinForms), an `await` in an event handler resumes on the UI thread.
- **Actual:** nothing installs `WindowsFormsSynchronizationContext` on Headless (its `AutoInstall` is
  stored and read by nothing), so continuations ran on the thread pool and touched controls there.
- **Severity:** minor (tests only).
- **Workaround:** `UiTest` installs the framework's own `WindowsFormsSynchronizationContext` and pumps
  `Application.DoEvents`.
- **Fix:** [Forms PR #486](https://github.com/majorsilence/Majorsilence.Forms/pull/486): the headless main loop installs the context (honouring `AutoInstall`),
  and `HeadlessRenderer.UseSynchronizationContext ()` / `PumpUntil` replace this workaround in tests.
- **Resolved:** Recital pins 26.11.6; `UiTest` uses `HeadlessRenderer.UseSynchronizationContext ()`.

## GAP-008: `ToolStripDropDownButton` text wraps onto two lines

- **Found:** Phase 4, the library's "Sort: Recent" and the reader's "Theme" buttons.
- **Actual:** `ToolBarRenderer.GetPreferredItemSize` added 14px for a drop-down item's arrow, but
  `RenderItem` takes 16 + 4 = 20px out of the content box for it, so the text got 6px less than it was
  measured at and wrapped. `ToolStripItem.AutoSize` is stored-only, so an explicit width is not a way out.
- **Workaround:** Recital's toolbar renderer (`ThemePainter`) widens the text rectangle of drop-down items by 6px.
- **Fix:** [Forms PR #480](https://github.com/majorsilence/Majorsilence.Forms/pull/480): both sides use one
  `DropDownArrowGutter`, with a regression test.
- **Resolved:** Recital pins 26.11.6; `ThemePainter`'s toolbar renderer is gone (with GAP-009).

## GAP-009: Toolbar item text ignores `ForeColor`

- **Found:** Phase 4, dark reading themes.
- **Actual:** `ToolStripItem.ForeColor` and `ToolStrip.ForeColor` are documented as "read by the strip
  renderers", but `ToolBarRenderer.RenderItem` takes the text colour from the built-in item style unless
  a `ToolStripRenderer` is installed, so a dark strip drew near-black text.
- **Workaround:** `ThemePainter` installs a `ToolStripProfessionalRenderer` subclass whose
  `OnRenderItemText` passes the item's `ForeColor` through.
- **Fix:** [Forms PR #481](https://github.com/majorsilence/Majorsilence.Forms/pull/481), with tests.
- **Resolved:** Recital pins 26.11.6; `ThemePainter` no longer installs a renderer; item `ForeColor` is enough.

## GAP-010: `SplitContainer.Panel1Collapsed` leaves the splitter showing

- **Found:** Phase 4, the reader with its side panel closed.
- **Actual:** collapsing a panel set only `Panel.Visible`; the 5px `Splitter` stayed docked at the edge,
  so the other panel never got the whole container. WinForms hides the splitter too.
- **Workaround:** `ReaderView` moves the page out of the split and hides the split when no side panel is open.
- **Fix:** [Forms PR #482](https://github.com/majorsilence/Majorsilence.Forms/pull/482), with a test.
- **Resolved:** Recital pins 26.11.6; `ReaderView` keeps the page in the split and collapses `Panel1`.

## GAP-011: `Application.SetDefaultFont` does not reach drawing

- **Found:** Phase 4, CI's Linux render of the contents tree differed from a local one.
- **Actual:** `SetDefaultFont` changes what `Control.Font` reports, but `Control.GetEffectiveFont` — the
  typeface `TreeView`, `ListView` and most renderers draw with — falls back to `SystemFonts.DefaultTypeface`,
  a fixed lookup of the system face that ignores the override.
- **Severity:** minor for Recital (tests only); an app-wide font is not honoured in a real app either.
- **Workaround:** `HeadlessTestEnvironment.PinFont` sets the window style's typeface.
- **Fix:** [Forms PR #483](https://github.com/majorsilence/Majorsilence.Forms/pull/483): `DefaultTypeface`
  returns the override's face when there is one, with a test.
- **Resolved:** Recital pins 26.11.6; `PinFont` is gone; `UseDeterministic` sets the default font.

## GAP-012: `SaveFileDialog` returns a path only

- **Found:** Phase 6, exporting highlights and notes to Markdown, framework 26.11.6.
- **Expected:** a way to write the file the user chose on every backend, as GAP-005's `PickedFile` now
  gives for opening. On Android (content URIs), iOS (security-scoped URLs) and the browser (a download
  or a File System Access handle) a writable stream from the picker is the only thing that works.
- **Actual:** `IWindowBackend.ShowSaveFileDialog` returns `string?`; `SaveFileDialog.OpenFile ()` is
  `File.Create (FileName)`. Avalonia's save picker returns an `IStorageFile` with `OpenWriteAsync`, which
  the backend reduces to a local path.
- **Severity:** major for exporting on phones and in the browser; none on desktop.
- **Workaround (removed):** the Notes panel showed Export… (save as a file) only on the desktop, and
  Copy all (Markdown to the clipboard) everywhere. Was marked `FRAMEWORK-GAP: GAP-012` in `ReaderView`.
- **Fix:** [Forms PR #512](https://github.com/majorsilence/Majorsilence.Forms/pull/512) adds `SavedFile`
  and `ISavedFileBackend.ShowSaveFilePicker`, mirroring GAP-005's open side; `SaveFileDialog` gets
  `OpenFileAsync`, writing through the platform when it gives no path.
- **Resolved:** Recital pins 26.11.14; `ExportToFileAsync` writes through `SaveFileDialog.OpenFileAsync`,
  and `AnnotationsPanel.CanExportToFile` (and the OS check gating it) are gone — Export… shows everywhere.

## GAP-013: No streaming audio output on the desktop backends

- **Found:** Phase 8, reading aloud.
- **Expected:** a way to play a stream of PCM buffers back to back, with a play position and pause, on
  every backend. Reading aloud queues chunk after chunk, must not leave gaps between them (plan: under
  300 ms), and highlights the word being heard from the position.
- **Actual:** `AudioPlayer` (volume, usage, a completion event) is real only on Android and iOS
  (`IsSupported` is false on the desktop). `SoundPlayer` on the desktop starts the OS's playback utility
  for each sound (`NativeAudio`: afplay, paplay/aplay, PowerShell), which costs 50–200 ms of start-up per
  play, gives no position, and does not stream.
- **Severity:** scope. It is a question of whether the framework should own media streaming. It is
  major for Recital: reading aloud needs it on every platform.
- **Workaround:** Recital's `Majorsilence.Recital.Tts.Platform` has an `IAudioOutput` per OS: PCM piped
  into one long-running `pw-cat`/`pacat`/`aplay` on Linux (pause by SIGSTOP), winmm `waveOut` on
  Windows (exact device position), and `afplay` per segment on macOS (a segment is at least a chunk, so
  its start-up stays well under the 300 ms allowed between chunks). Android, iOS and the browser have none yet
  (Phase 10). The OS speech services that speak by themselves (speech-dispatcher, and later Web Speech
  and the mobile engines) do not need one.
- **Proposed fix:** a `Majorsilence.Forms.Media.AudioStream` (format, `Write`, `Position`, `Pause`,
  `Stop`, an underrun event) implemented per backend: Android `AudioTrack`, iOS `AVAudioEngine`, the
  browser's Web Audio, and on the desktop either the OS APIs above or an opt-in native dependency. Plus
  a Headless fake that advances with a test clock.

## GAP-014: The browser head draws nothing in headless Firefox, and blocks the main thread at start-up

- **Found:** starting Phase 10, the first time the browser head ran. Until then it had only been built
  and published.
- **What was seen** (`tools/browser-smoke/run.sh`, Firefox headless on Linux):
  - The runtime starts and Avalonia creates its 1000x700 canvas about 0.6 s after the page loads.
    WebGL2 is available.
  - With Firefox's default 10 s script limit, a single call from `avalonia.js`'s `initGlobalDomEvents`
    into the WebAssembly runs long enough that Firefox stops it ("Script terminated by timeout").
  - With the limit off there are no errors, but the canvas is still blank after 30 s.
- **Not known yet:** whether this is headless Firefox (it may not capture a WebGL canvas), or a real
  problem that a desktop browser shows too. If it is real, the next question is whether the block is in
  Recital's start-up, in the Majorsilence.Forms browser row, or in Avalonia.Browser.
- **Severity:** unknown until someone opens the published build in a normal browser.
- **Measured:** the bundle is 38.3 MB, 11.5 MB with brotli. The largest parts are
  `Majorsilence.Forms.Drawing.Common.wasm` and `dotnet.native.wasm`.

## GAP-015: Tool strip drop-down menus never appear on Android

- **Found:** 2026-10-19, running the Android head on an Android 16 emulator (Pixel 7 image).
- **Expected:** tapping a `ToolStripDropDownButton` (the reader's Theme, or the reading-aloud bar's Engine,
  Voice and speed buttons) opens its menu, as on the desktop.
- **Actual:** the button shows as pressed and no menu is drawn, whether it opens downwards (Theme, in the
  top bar) or upwards (the reading-aloud bar, which now sets `DefaultDropDownDirection = AboveRight`). A
  comment in `AvaloniaPlatformBackend` already says the single-view host "never showed" the small combo
  box drop-down (#438), which was worked around with a native picker for `ComboBox` only.
- **Cause (confirmed):** a popup's `Location` is a screen point in device pixels (what `PointToScreen`
  returns), but the single-view host set it as `Canvas.Left/Top`, which take device-independent units. Each
  popup landed at `RenderScaling` times its place. On the Pixel 7 emulator (2.625) the Gallery's File
  menu opened at x = 659 on a screen 411 units wide. The same happens in Majorsilence.Forms' own
  `samples/Gallery.Android`.
- **Fix:** [Forms PR #509](https://github.com/majorsilence/Majorsilence.Forms/pull/509) converts the
  point through the root's TopLevel. Checked on the emulator: the File menu opens under its button, and
  File > Save registers. Recital cannot work around it (the placement is inside the framework). It takes
  the fix by moving its Forms pin to the next release.
- **Repro:** Recital's Android head, open a book, tap the centre to show the bars, tap Theme.
- **Severity:** major on phones: voice, engine, speed and theme cannot be changed there, including the
  Voice settings item that offers the download of Recital's voices (D-033).
- **Code:** none (no workaround was possible; the placement was inside the framework).
- **Resolved:** Recital pins 26.11.14.

## GAP-016: Tool strip captions wrap their last letter at fractional scales

- **Found:** 2026-10-19, Android emulator (scale 2.625). The reader's "Bookmark" and "Listen" and the
  library's "Search" and "Import…" break onto two lines. Drop-down buttons, which have room for an arrow,
  do not.
- **Cause:** `MenuItem.GetPreferredSize` measures text in device pixels and converts to logical units
  rounding to the nearest unit. That loses up to half a unit (1.3 device pixels at 2.625), so the
  laid-out box is narrower than its text, and `DrawText` wraps.
- **Fix:** [Forms PR #510](https://github.com/majorsilence/Majorsilence.Forms/pull/510) rounds measured
  sizes up, with a test at 2.625, 1.75 and 1.25.
- **Resolved:** Recital pins 26.11.14.

## GAP-017: A reopened drop-down on Android can be only as wide as its button

- **Found:** 2026-10-19, Recital on the Android 16 emulator with a local build of Forms carrying PRs #509
  and #510.
- **Expected:** the reading-aloud bar's Engine menu is as wide as its widest item every time it opens.
- **Actual:** the first time it opens it is wide enough. Opened again, after an item was chosen or its items
  were refilled, it can be exactly as wide as the Engine button, and labels are cut ("Recital voices (offl",
  "Voice settin"). Items still work.
- **Not reproduced:** the Gallery's MenuStrip on the same emulator, reopened after choosing an item or
  tapping outside; or headless, refilling a closed drop-down at scales 1 and 2.625, opening down or up.
- **Cause (confirmed):** `MenuDropDown` sets each item's `ParentControl` only in its constructor, and the
  drop-down is kept once made. Items added later have none, so they are measured as items of the strip
  (logged on the device: widths [90, 143, 8, 103] in place of [184, 237, 236, 197]; the 8 is a toolbar
  separator). Recital rebuilds the Engine menu when an engine is chosen, from that item's Click.
- **Fix:** [Forms PR #511](https://github.com/majorsilence/Majorsilence.Forms/pull/511) adopts the items
  in `LayoutItems`. `DropDownRefillTests` reproduces the bug headless: 240 wide, then 146 without the fix.
- **Resolved:** Recital pins 26.11.14.

## GAP-018: `TreeView`/`ListView` item text ignores the control's own `ForeColor`

- **Found:** 2026-11-07, running the Linux desktop head by hand after the toolbar icon pass: Contents
  showed only its selected row; every other chapter was blank.
- **Expected:** a node's or item's label, when it has no colour of its own, draws in the `TreeView`'s or
  `ListView`'s own `ForeColor` — the ambient colour `ThemePainter` sets per `ReaderTheme`, the same way
  a `TextBox` or `ComboBox` already does.
- **Actual:** `TreeViewRenderer.RenderItem`'s `foreground_color` and `ListViewRenderer`'s equivalent
  both check the node's/item's own `ForeColor`, several selection- and hot-tracking-specific colours,
  and `NodeLayout`'s colour (null for a plain tree) — and only then fall back to the single process-wide
  `Majorsilence.Forms.Theme.ForegroundColor`, never to `control.ForeColor`. That default is a dark
  colour meant for a light background: against `ReaderTheme.Dark`'s page colour (`#202124`) the
  contrast is low but just legible; against `ReaderTheme.Black`'s true black (`#000000`) it is zero.
- **Severity:** major for Black theme: the reader's Contents and Notes panels, and the library's Details
  (list) view, all go unreadable outside the one selected row.
- **Workaround:** `ThemePainter` sets every existing node's (recursively) and every item's and
  sub-item's `ForeColor` explicitly whenever the theme changes, and `ReaderView.FillContents`,
  `AnnotationsPanel.Show` and `LibraryView.ShowBooks` set it on each node/item they create, from the
  owning control's own `ForeColor` — so newly added content is correct before the next theme change
  revisits it. Marked `FRAMEWORK-GAP: GAP-018` in `ThemePainter`.
- **Proposed fix:** `TreeViewRenderer`/`ListViewRenderer`'s foreground fallback should read
  `control.ForeColor` (when not empty) before `Theme.ForegroundColor`, as the equivalent `BackColor`
  logic already does for the control's own background fill.

## GAP-019: A scroll bar with the upstream look ignores the theme

- **Found:** 2026-12-25, the UI redesign, Headless renders of the Dark theme.
- **Actual:** `ScrollBarRenderer.RenderUpstream` paints fixed colours (`ScrollBar.UpstreamTrack`,
  `0xF0F0F0`, and a white edge), so the Contents tree has a near-white scroll bar on a dark panel. The
  fields are internal, and `ScrollBar.DefaultStyle` is not read on that path.
- **Severity:** cosmetic.
- **Workaround:** none.
- **Proposed fix:** take the track, edge and thumb from the style or `Theme` when an application has set them.

## GAP-020: A `StatusStrip` label that is not `Spring` takes a fixed 120px

- **Found:** the redesign; also visible in earlier screenshots as a truncated chapter title.
- **Actual:** the `Spring` chapter title was cut short. First logged as `Spring` not stretching, which was
  wrong: it did stretch, into what was left after the page and percent labels had each taken a fixed 120px.
- **Workaround:** none that worked. `ReaderView.ArrangeChildren` set the chapter label's width, which a
  `Spring` label ignores.

## GAP-021: A drop-down button reserves arrow space when `ShowDropDownArrow` is false

- **Found:** the redesign's icon-only drop-downs.
- **Actual:** `ToolBarRenderer` draws no arrow, but still adds and subtracts the arrow gutter because
  `item.HasItems`, so the icon sits off centre in a wide button.
- **Workaround:** a negative right `Padding` on those items.
- **Proposed fix:** apply `ShowsDropDownArrow` to the gutter too.

## GAP-022: Caption buttons keep their old colours after a theme change

- **Found:** the redesign: after switching to Dark, the minimise, maximise and close glyphs stayed dark.
- **Actual:** the buttons are not repainted when `Theme.ForegroundColorOnAccent` changes, and
  invalidating the title bar does not reach them.
- **Workaround:** `MainForm.ApplyTheme` hides and shows them.

### GAP-014 follow-up (2026-10-20)

Headless Brave (Chromium) runs the browser head and logs its console (`--headless=new --enable-logging=stderr`).
Three cold visits to a local server, each with an empty profile:
- .NET's `Main` began after 533 to 669 ms;
- `runMain` returned, with the app started, after 1203 to 1397 ms.

The slow start-up call seen in headless Firefox does not happen there.

Bundle: 38.1 MB uncompressed, 11.6 MB as served with Brotli. Kokoro is left out of the browser head, which
saves about 9 MB.

## GAP-023: `AudioStream` cannot name its stream or give it a media role

- **Found:** moving read-aloud to `AudioStream`.
- **Actual:** the framework starts `pw-cat`/`pacat` with no name or role, so a volume mixer shows the player's
  own name. Recital's own output had called the stream "Recital" / "Reading aloud" (`pacat`) and marked it
  `--media-role Accessibility` (`pw-cat`).
- **Workaround:** none.
- **Proposed fix:** optional application name and role on `AudioStream`.
