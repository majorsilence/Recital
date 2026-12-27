using Majorsilence.Forms.Headless;
using Majorsilence.Recital.Tts;
using Majorsilence.Recital.Tts.Platform;
using Xunit;

namespace Majorsilence.Recital.UI.Tests
{
    /// <summary>The desktop audio output, over the Headless backend's silent stream, which plays only when told.</summary>
    public class AudioStreamOutputTests
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Fact]
        public async Task PlaysWhatIsWrittenAndHoldsWhilePaused ()
        {
            using var ui = new UiTest ();
            await using var output = new AudioStreamOutput ();
            await output.StartAsync (PcmFormat.Speech, Ct);
            var second = new byte[PcmFormat.Speech.Bytes (TimeSpan.FromSeconds (1))];
            await output.WriteAsync (second, Ct);
            await output.WriteAsync (second, Ct);

            var device = HeadlessRenderer.LastAudioStream!;
            Assert.Equal (PcmFormat.Speech.SampleRate, device.SampleRate);
            Assert.Equal (second.Length * 2, device.Written.Length);
            device.Advance (TimeSpan.FromSeconds (0.5));
            Assert.Equal (TimeSpan.FromSeconds (0.5), output.Played);

            output.Pause ();
            device.Advance (TimeSpan.FromSeconds (1));
            Assert.Equal (TimeSpan.FromSeconds (0.5), output.Played);
            output.Unpause ();
            device.Advance (TimeSpan.FromSeconds (5));
            Assert.Equal (TimeSpan.FromSeconds (2), output.Played);

            await output.StopAsync ();
            Assert.True (device.IsStopped);
            Assert.Equal (TimeSpan.Zero, output.Played);
            await Assert.ThrowsAsync<InvalidOperationException> (async () => await output.WriteAsync (second, Ct));
        }

        [Fact]
        public async Task StartingAgainOpensANewStreamInTheNewFormat ()
        {
            using var ui = new UiTest ();
            await using var output = new AudioStreamOutput ();
            await output.StartAsync (PcmFormat.Speech, Ct);
            await output.WriteAsync (new byte[200], Ct);
            var first = HeadlessRenderer.LastAudioStream!;

            await output.StartAsync (new PcmFormat (24000, 1, 16), Ct);
            await output.WriteAsync (new byte[200], Ct);

            Assert.True (first.IsStopped);
            Assert.Equal (24000, HeadlessRenderer.LastAudioStream!.SampleRate);
        }
    }
}
