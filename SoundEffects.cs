using System;
using System.IO;
using System.Media;
using System.Threading;
using System.Threading.Tasks;

namespace CleanYourTVDesktop
{
    public static class SoundEffects
    {
        public static bool Enabled = true;

        private static byte[] _moveWav;
        private static byte[] _selectWav;
        private static byte[] _backWav;
        private static byte[] _bumpWav;
        private static bool _initialized = false;
        private static readonly object _initLock = new object();

        // Keep dedicated players? No — SoundPlayer on MemoryStream can play async cleanly;
        // use a tiny lock so rapid D-pad presses replace smoothly without crashing.
        private static SoundPlayer _activePlayer;
        private static readonly object _playLock = new object();

        private static void EnsureInit()
        {
            if (_initialized) return;
            lock (_initLock)
            {
                if (_initialized) return;
                // Crisp, subtle Apple TV / PS5 style synthesized UI tones (44.1 kHz, 16-bit mono PCM)
                _moveWav = GenerateSweepWav(560, 780, 38, 0.14);
                _selectWav = GenerateChimeWav(523.25, 783.99, 130, 0.17);
                _backWav = GenerateSweepWav(480, 290, 68, 0.13);
                _bumpWav = GenerateSweepWav(190, 115, 48, 0.16);
                _initialized = true;
            }
        }

        public static void PlayMove()
        {
            PlayWav(_moveWav);
        }

        public static void PlaySelect()
        {
            PlayWav(_selectWav);
        }

        public static void PlayBack()
        {
            PlayWav(_backWav);
        }

        public static void PlayBump()
        {
            PlayWav(_bumpWav);
        }

        private static void PlayWav(byte[] wav)
        {
            if (!Enabled) return;
            EnsureInit();
            if (wav == null) return;

            Task.Run(() =>
            {
                try
                {
                    lock (_playLock)
                    {
                        if (_activePlayer != null)
                        {
                            try { _activePlayer.Stop(); _activePlayer.Dispose(); } catch { }
                            _activePlayer = null;
                        }
                        var ms = new MemoryStream(wav, false);
                        _activePlayer = new SoundPlayer(ms);
                        _activePlayer.Play();
                    }
                }
                catch { }
            });
        }

        private static byte[] GenerateSweepWav(double startHz, double endHz, int durationMs, double volume)
        {
            int sampleRate = 44100;
            int samples = Math.Max(1, sampleRate * durationMs / 1000);
            short[] pcm = new short[samples];
            double phase = 0;

            for (int i = 0; i < samples; i++)
            {
                double t = i / (double)(samples - 1);
                double freq = startHz + (endHz - startHz) * t;
                phase += (2.0 * Math.PI * freq) / sampleRate;

                // Smooth attack (first 12%) and exponential-like decay
                double env = (t < 0.12) ? (t / 0.12) : Math.Pow(1.0 - ((t - 0.12) / 0.88), 2.1);
                double sig = Math.Sin(phase) * 0.82 + Math.Sin(phase * 2.0) * 0.18;
                double val = sig * env * volume;
                pcm[i] = (short)Math.Max(short.MinValue, Math.Min(short.MaxValue, val * 32767.0));
            }
            return EncodeWav(pcm, sampleRate);
        }

        private static byte[] GenerateChimeWav(double freq1, double freq2, int durationMs, double volume)
        {
            int sampleRate = 44100;
            int samples = Math.Max(1, sampleRate * durationMs / 1000);
            short[] pcm = new short[samples];
            double p1 = 0, p2 = 0;

            for (int i = 0; i < samples; i++)
            {
                double t = i / (double)(samples - 1);
                p1 += (2.0 * Math.PI * freq1) / sampleRate;
                p2 += (2.0 * Math.PI * freq2) / sampleRate;

                double env1 = (t < 0.06) ? (t / 0.06) : Math.Pow(1.0 - t, 2.0);
                double env2 = (t < 0.18) ? 0 : ((t < 0.25) ? ((t - 0.18) / 0.07) : Math.Pow(1.0 - ((t - 0.25) / 0.75), 1.8));
                double sig = Math.Sin(p1) * env1 * 0.55 + Math.Sin(p2) * env2 * 0.65;
                double val = sig * volume;
                pcm[i] = (short)Math.Max(short.MinValue, Math.Min(short.MaxValue, val * 32767.0));
            }
            return EncodeWav(pcm, sampleRate);
        }

        private static byte[] EncodeWav(short[] pcm, int sampleRate)
        {
            int dataBytes = pcm.Length * 2;
            using (var ms = new MemoryStream(44 + dataBytes))
            using (var bw = new BinaryWriter(ms))
            {
                bw.Write(new[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + dataBytes);
                bw.Write(new[] { 'W', 'A', 'V', 'E' });
                bw.Write(new[] { 'f', 'm', 't', ' ' });
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // Mono
                bw.Write(sampleRate);
                bw.Write(sampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(new[] { 'd', 'a', 't', 'a' });
                bw.Write(dataBytes);
                for (int i = 0; i < pcm.Length; i++) bw.Write(pcm[i]);
                return ms.ToArray();
            }
        }
    }
}
