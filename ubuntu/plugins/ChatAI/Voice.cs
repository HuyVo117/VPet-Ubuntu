using SherpaOnnx;
using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using VPet_Simulator.Unified.Interface;

namespace ChatAI;

/// <summary>Speech recognition and speech synthesis in Vietnamese. Both run on this computer, no sound is sent anywhere.</summary>
internal sealed class Voice(string models, string wavPath) : IDisposable
{
    private const int Rate = 16000, Window = 512;

    private readonly Lazy<OfflineRecognizer> recognizer = new(() => LoadRecognizer(models));
    private readonly Lazy<OfflineTts> speaker = new(() => LoadSpeaker(models));
    private readonly object gate = new();
    private Process? recorder;
    private bool disposed;
    private DateTime openUntil;

    /// <summary>What the player said, without the wake word. "" when only the wake word was said.</summary>
    public Action<string>? Heard;
    public Action<string>? Failed;
    /// <summary>The microphone is ignored while this is true, otherwise the pet would answer itself.</summary>
    public Func<bool> Muted = () => false;
    /// <summary>Fires with true when the next sentence is taken as a request, and with false when that ends.</summary>
    public Action<bool>? Attention;

    /// <summary>Keeps the microphone open and waits for the wake word.</summary>
    public bool Always { get; set; }

    /// <summary>Takes the next sentence as a request, without the wake word.</summary>
    public void Listen(int seconds = 8)
    {
        openUntil = DateTime.Now.AddSeconds(seconds);
        Attention?.Invoke(true);
        Start();
    }

    public void Start()
    {
        lock (gate)
        {
            if (recorder != null || disposed)
                return;
            recorder = MusicPlayer.Launch("arecord", ["-q", "-t", "raw", "-f", "S16_LE", "-r", Rate.ToString(), "-c", "1", "-"]);
            var process = recorder;
            new Thread(() => Loop(process)) { IsBackground = true, Name = "microphone" }.Start();
        }
    }

    private void Loop(Process process)
    {
        bool failed = false;
        try
        {
            _ = process.StandardError.ReadToEndAsync();
            using var vad = new VoiceActivityDetector(VadConfig(models), 30);
            var bytes = new byte[Window * 2];
            var samples = new float[Window];
            var stream = process.StandardOutput.BaseStream;
            while (!disposed && (Always || DateTime.Now < openUntil || vad.IsSpeechDetected()))
            {
                if (stream.ReadAtLeast(bytes, bytes.Length, false) < bytes.Length)
                {
                    if (!disposed)
                        Failed?.Invoke("Em không nghe được mic. Kiểm tra lại mic trong cài đặt âm thanh nhé.");
                    failed = true;
                    break;
                }
                if (Muted())
                {
                    vad.Reset();
                    // The time to answer starts when the pet has finished speaking.
                    if (openUntil > DateTime.Now)
                        openUntil = DateTime.Now.AddSeconds(8);
                    continue;
                }
                var pcm = MemoryMarshal.Cast<byte, short>(bytes);
                for (int i = 0; i < Window; i++)
                    samples[i] = pcm[i] / 32768f;
                vad.AcceptWaveform(samples);
                for (; !vad.IsEmpty(); vad.Pop())
                    Handle(Recognize(vad.Front().Samples));
                if (openUntil != default && DateTime.Now >= openUntil && !vad.IsSpeechDetected())
                    Close();
            }
        }
        catch (Exception e)
        {
            failed = true;
            Failed?.Invoke(e.Message);
        }
        finally
        {
            MusicPlayer.Kill(process);
            lock (gate)
                recorder = null;
            // The player may have asked to be heard while this thread was ending.
            if (!failed && DateTime.Now < openUntil)
                Start();
            else if (openUntil != default)
                Close();
        }
    }

    private void Close()
    {
        openUntil = default;
        Attention?.Invoke(false);
    }

    private void Handle(string text)
    {
        if (text == "")
            return;
        var request = MusicCommand.AfterWakeWord(text);
        if (request == null && openUntil == default)
            return;
        Close();
        Heard?.Invoke(request ?? text);
    }

    public string Recognize(float[] samples)
    {
        // Quiet microphones are common on laptops.
        var peak = samples.Max(Math.Abs);
        if (peak > 0)
            for (int i = 0; i < samples.Length; i++)
                samples[i] *= Math.Min(0.6f / peak, 20);
        using var stream = recognizer.Value.CreateStream();
        // Without silence around it, short sentences lose their first and last sounds. Measured: 0.3 s finds the wake word more often than 0.5 s.
        var silence = new float[Rate * 3 / 10];
        stream.AcceptWaveform(Rate, [.. silence, .. samples, .. silence]);
        recognizer.Value.Decode(stream);
        return MusicCommand.Normalize(stream.Result.Text);
    }

    /// <summary>Writes the spoken text to a WAV file. Returns null when there is nothing to pronounce.</summary>
    public string? Synthesize(string text)
    {
        text = Regex.Replace(text, @"[\p{So}\p{Cs}\p{Sk}*_#`~]+", " ").Trim();
        if (!text.Any(char.IsLetterOrDigit))
            return null;
        lock (speaker)
        {
            var audio = speaker.Value.Generate(text, 1f, 0);
            return audio.SaveToWaveFile(wavPath) ? wavPath : null;
        }
    }

    public void Dispose()
    {
        disposed = true;
        lock (gate)
            if (recorder != null)
                MusicPlayer.Kill(recorder);
        File.Delete(wavPath);
    }

    private static VadModelConfig VadConfig(string models)
    {
        var c = new VadModelConfig { SampleRate = Rate, NumThreads = 1 };
        c.SileroVad.Model = Path.Combine(models, "vad.onnx");
        c.SileroVad.Threshold = 0.4f;
        c.SileroVad.MinSilenceDuration = 0.7f;
        c.SileroVad.MinSpeechDuration = 0.25f;
        c.SileroVad.MaxSpeechDuration = 15;
        c.SileroVad.WindowSize = Window;
        return c;
    }

    private static OfflineRecognizer LoadRecognizer(string models)
    {
        var c = new OfflineRecognizerConfig();
        c.ModelConfig.Transducer.Encoder = Path.Combine(models, "asr/encoder-epoch-12-avg-8.int8.onnx");
        c.ModelConfig.Transducer.Decoder = Path.Combine(models, "asr/decoder-epoch-12-avg-8.onnx");
        c.ModelConfig.Transducer.Joiner = Path.Combine(models, "asr/joiner-epoch-12-avg-8.int8.onnx");
        c.ModelConfig.Tokens = Path.Combine(models, "asr/tokens.txt");
        c.ModelConfig.NumThreads = 4;
        c.ModelConfig.ModelingUnit = "bpe";
        c.ModelConfig.BpeVocab = Path.Combine(models, "asr/bpe.vocab");
        c.DecodingMethod = "modified_beam_search";
        c.HotwordsFile = Path.Combine(models, "asr/hotwords.txt");
        c.HotwordsScore = 2;
        return new OfflineRecognizer(c);
    }

    private static OfflineTts LoadSpeaker(string models)
    {
        var c = new OfflineTtsConfig();
        c.Model.Vits.Model = Path.Combine(models, "tts/vi_VN-vais1000-medium.onnx");
        c.Model.Vits.Tokens = Path.Combine(models, "tts/tokens.txt");
        c.Model.Vits.DataDir = Path.Combine(models, "tts/espeak-ng-data");
        c.Model.NumThreads = 4;
        return new OfflineTts(c);
    }
}

/// <summary>Lets the game play voice files on Linux. The game uses it to keep the bubble open while the pet speaks.</summary>
internal sealed class WavPlayer : IVoicePlayer
{
    private Process? process;
    private DateTime end;

    public bool IsPlaying => process is { HasExited: false };
    public TimeSpan Remaining => IsPlaying && end > DateTime.Now ? end - DateTime.Now : TimeSpan.Zero;
    public double Volume { get; set; } = 1;
    public event Action? Completed;

    public void Play(string path)
    {
        Stop();
        var header = new byte[44];
        using (var file = File.OpenRead(path))
        {
            file.ReadAtLeast(header, header.Length, false);
            var bytesPerSecond = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(28));
            end = DateTime.Now.AddSeconds(bytesPerSecond > 0 ? (double)file.Length / bytesPerSecond : 0);
        }
        var p = MusicPlayer.Launch("pw-play", ["--volume", Math.Clamp(Volume, 0, 1).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), path]);
        process = p;
        p.EnableRaisingEvents = true;
        p.Exited += (_, _) => Completed?.Invoke();
    }

    public void Stop()
    {
        if (process != null)
            MusicPlayer.Kill(process);
        process = null;
    }

    public void Dispose() => Stop();
}
