# Recital

A cross-platform EPUB reader built on [Majorsilence.Forms](https://forms.majorsilence.com). Your library
and reading position sync through your own cloud storage (Google Drive, Dropbox, OneDrive, WebDAV,
iCloud Drive or any synced folder), with no server and no accounts. Text-to-speech aims to sound like a
person reading.

Recital is also a deliberate workout for Majorsilence.Forms: every framework rough edge it hits is
logged in [docs/FRAMEWORK_GAPS.md](docs/FRAMEWORK_GAPS.md).

<p>
  <img src="docs/screenshots/library.png" alt="The library: a Continue reading card above four book covers" width="49%">
  <img src="docs/screenshots/library-dark.png" alt="The same library in the dark theme" width="49%">
</p>
<p>
  <img src="docs/screenshots/reader-sepia.png" alt="Moby-Dick open at chapter 1 in the sepia theme, with the contents beside it" width="66%">
  <img src="docs/screenshots/reader-dark-phone.png" alt="The Adventures of Sherlock Holmes in the dark theme at phone size" width="24%">
</p>
<p>
  <img src="docs/screenshots/reader-typography.png" alt="The reader with the text settings panel open" width="66%">
</p>

Screenshots are Headless renders of Project Gutenberg books from the test corpus;
`RECITAL_SCREENSHOTS=1 dotnet test tests/Majorsilence.Recital.UI.Tests --filter ScreenshotTests` redraws them.

Status: Phases 8 and 9 done for the desktop. The reader reads aloud, highlighting the sentence and word
and turning pages, with the OS voices (speech-dispatcher on Linux, SAPI on Windows, `say` on macOS),
Piper if installed, or ElevenLabs, OpenAI, Azure or Google voices with your own key. The
library, reading positions, highlights, notes and bookmarks sync through a local folder, WebDAV, Google
Drive, Dropbox or OneDrive (Library > Sync). Google Drive, Dropbox and OneDrive need app registrations
built in ([docs/CLOUD_SETUP.md](docs/CLOUD_SETUP.md)). Still to do by hand: the desktop check on
Windows, macOS and Linux. Mobile playback (background audio, lock screen) waits for Phase 10. See [docs/PLAN.md](docs/PLAN.md) and [CHANGELOG.md](CHANGELOG.md).

## Build

```bash
dotnet build Majorsilence.Recital.slnx -c Release
dotnet test Majorsilence.Recital.slnx -c Release
dotnet run --project hosts/Majorsilence.Recital.Desktop
```

- **Android:** with the `android` workload installed the head builds automatically; force it with
  `-p:EnableAndroidHead=true`. Without the workload it builds as an empty stub. The build also needs
  the Android SDK and a JDK. If you have neither, this installs both into your home directory
  (it accepts the Android SDK licenses); then set `ANDROID_HOME` and `JAVA_HOME` to the same paths:
  ```bash
  dotnet build hosts/Majorsilence.Recital.Android -t:InstallAndroidDependencies -f net10.0-android \
    -p:EnableAndroidHead=true -p:AndroidSdkDirectory=$HOME/Android/Sdk \
    -p:JavaSdkDirectory=$HOME/.jdk/microsoft-17 -p:AcceptAndroidSDKLicenses=True
  ```
- **iOS:** macOS only. `dotnet build hosts/Majorsilence.Recital.iOS -p:EnableIOSHead=true`.
- **Browser:** builds with no workload. Running it needs native Skia linked into the WASM bundle,
  which needs the `wasm-tools` workload: `dotnet publish hosts/Majorsilence.Recital.Browser -c Release`.
- **UI baselines:** one PNG per OS. `RECITAL_UPDATE_BASELINES=1 dotnet test tests/Majorsilence.Recital.UI.Tests`
  rewrites this OS's baselines. For the other OSes, CI uploads mismatched renders as artifacts.
  Review a PNG before committing it. See `docs/DECISIONS.md` D-006.

## License

MIT. Third-party licenses are in [THIRD_PARTY.md](THIRD_PARTY.md).
