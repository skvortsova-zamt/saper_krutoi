using System;
using System.IO;
using System.Media;

namespace pomogite
{
    /// <summary>
    /// Менеджер звуков: генерирует WAV программно и воспроизводит их.
    /// </summary>
    public class SoundManager : IDisposable
    {
        private readonly SoundPlayer _backgroundPlayer;
        private readonly MemoryStream _bgStream;
        private bool _bgLoop;

        /// <summary>Громкость 0..100.</summary>
        public int Volume { get; set; } = 50;

        public SoundManager()
        {
            _bgStream = new MemoryStream(GenerateMelody());
            _backgroundPlayer = new SoundPlayer(_bgStream);
            _backgroundPlayer.Load();
        }

        public void StartBackground()
        {
            if (_bgLoop) return;
            _bgLoop = true;
            try { _backgroundPlayer.PlayLooping(); } catch { }
        }

        public void StopBackground()
        {
            _bgLoop = false;
            try { _backgroundPlayer.Stop(); } catch { }
        }

        public void PlayClick() => Play(GenerateTone(440, 60, 0.3));
        public void PlayFlag() => Play(GenerateTone(880, 80, 0.35));
        public void PlayCascade() => Play(GenerateSweep(300, 900, 180, 0.25));
        public void PlayTick() => Play(GenerateTone(1200, 25, 0.15));
        public void PlayExplosion() => Play(GenerateExplosion());
        public void PlayWin() => Play(GenerateFanfare());

        private void Play(byte[] wavBytes)
        {
            try
            {
                var ms = new MemoryStream(wavBytes);
                var player = new SoundPlayer(ms);
                player.Load();
                player.Play();
            }
            catch { }
        }

        private byte[] GenerateTone(int freq, int durationMs, double amp)
        {
            int sampleRate = 22050;
            int samples = sampleRate * durationMs / 1000;
            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                WriteWavHeader(bw, samples);
                for (int i = 0; i < samples; i++)
                {
                    double t = (double)i / sampleRate;
                    double envelope = 1.0 - (double)i / samples;
                    short value = (short)(Math.Sin(2 * Math.PI * freq * t) * amp * envelope * 32767);
                    bw.Write(value);
                }
                return ms.ToArray();
            }
        }

        private byte[] GenerateSweep(int freqStart, int freqEnd, int durationMs, double amp)
        {
            int sampleRate = 22050;
            int samples = sampleRate * durationMs / 1000;
            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                WriteWavHeader(bw, samples);
                for (int i = 0; i < samples; i++)
                {
                    double t = (double)i / sampleRate;
                    double freq = freqStart + (freqEnd - freqStart) * i / samples;
                    double envelope = 1.0 - (double)i / samples;
                    short value = (short)(Math.Sin(2 * Math.PI * freq * t) * amp * envelope * 32767);
                    bw.Write(value);
                }
                return ms.ToArray();
            }
        }

        private byte[] GenerateExplosion()
        {
            int sampleRate = 22050;
            int durationMs = 500;
            int samples = sampleRate * durationMs / 1000;
            var rnd = new Random();
            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                WriteWavHeader(bw, samples);
                for (int i = 0; i < samples; i++)
                {
                    double envelope = 1.0 - (double)i / samples;
                    double noise = rnd.NextDouble() * 2 - 1;
                    double low = Math.Sin(2 * Math.PI * 80 * i / sampleRate);
                    short value = (short)((noise * 0.7 + low * 0.3) * envelope * 32767);
                    bw.Write(value);
                }
                return ms.ToArray();
            }
        }

        private byte[] GenerateFanfare()
        {
            int[] notes = { 523, 659, 784, 1047 };
            int sampleRate = 22050;
            int noteMs = 180;
            int samplesPerNote = sampleRate * noteMs / 1000;
            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                WriteWavHeader(bw, samplesPerNote * notes.Length);
                foreach (int freq in notes)
                {
                    for (int i = 0; i < samplesPerNote; i++)
                    {
                        double t = (double)i / sampleRate;
                        double envelope = 1.0 - (double)i / samplesPerNote;
                        short value = (short)(Math.Sin(2 * Math.PI * freq * t) * 0.4 * envelope * 32767);
                        bw.Write(value);
                    }
                }
                return ms.ToArray();
            }
        }

        private byte[] GenerateMelody()
        {
            int[] notes = { 262, 330, 392, 330 };
            int sampleRate = 22050;
            int noteMs = 500;
            int samplesPerNote = sampleRate * noteMs / 1000;
            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                WriteWavHeader(bw, samplesPerNote * notes.Length);
                foreach (int freq in notes)
                {
                    for (int i = 0; i < samplesPerNote; i++)
                    {
                        double t = (double)i / sampleRate;
                        double envelope = 1.0 - (double)i / samplesPerNote;
                        short value = (short)(Math.Sin(2 * Math.PI * freq * t) * 0.15 * envelope * 32767);
                        bw.Write(value);
                    }
                }
                return ms.ToArray();
            }
        }

        private void WriteWavHeader(BinaryWriter bw, int samples)
        {
            int sampleRate = 22050;
            int dataSize = samples * 2;
            bw.Write(new[] { 'R', 'I', 'F', 'F' });
            bw.Write(36 + dataSize);
            bw.Write(new[] { 'W', 'A', 'V', 'E' });
            bw.Write(new[] { 'f', 'm', 't', ' ' });
            bw.Write(16);
            bw.Write((short)1);
            bw.Write((short)1);
            bw.Write(sampleRate);
            bw.Write(sampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(new[] { 'd', 'a', 't', 'a' });
            bw.Write(dataSize);
        }

        public void Dispose()
        {
            StopBackground();
            _backgroundPlayer?.Dispose();
            _bgStream?.Dispose();
        }
    }
}