using Majorsilence.Forms.Media;

namespace Majorsilence.Recital.Tts.Platform
{
    /// <summary>
    /// Desktop audio through <see cref="AudioStream"/>: waveOut on Windows, a pipe to PipeWire, PulseAudio or
    /// ALSA on Linux, afplay on macOS. Phones and tablets bring their own output (D-033).
    /// </summary>
    public sealed class AudioStreamOutput : IAudioOutput
    {
        private AudioStream? stream;

        /// <summary>Whether <see cref="AudioStream"/> can play here; it cannot on a phone or in a browser.</summary>
        public static bool IsAvailable ()
            => !OperatingSystem.IsAndroid () && !OperatingSystem.IsIOS () && !OperatingSystem.IsBrowser () && AudioStream.IsSupported;

        public Task StartAsync (PcmFormat format, CancellationToken ct = default)
        {
            if (format.BitsPerSample != 16)
                throw new NotSupportedException ($"Only 16-bit audio can be played, not {format.BitsPerSample}-bit.");
            stream?.Dispose ();
            stream = new AudioStream (format.SampleRate, format.Channels);
            return Task.CompletedTask;
        }

        public async ValueTask WriteAsync (ReadOnlyMemory<byte> pcm, CancellationToken ct = default)
        {
            var target = stream ?? throw new InvalidOperationException ("StartAsync first.");
            var writing = target.WriteAsync (pcm, ct);
            // A device that would not open drops the audio without a word, and reading aloud would wait forever
            // for a position that never moves.
            if (pcm.Length > 0 && target.Written == TimeSpan.Zero)
                throw new IOException ("No audio output could be opened.");
            await writing.ConfigureAwait (false);
        }

        public TimeSpan Played => stream?.Position ?? TimeSpan.Zero;

        public void Pause () => stream?.Pause ();

        public void Unpause () => stream?.Resume ();

        public Task StopAsync ()
        {
            stream?.Dispose ();
            stream = null;
            return Task.CompletedTask;
        }

        public ValueTask DisposeAsync ()
        {
            stream?.Dispose ();
            stream = null;
            return ValueTask.CompletedTask;
        }
    }
}
