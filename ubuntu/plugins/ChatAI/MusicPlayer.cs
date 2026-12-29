using System.Diagnostics;
using System.Text;
using System.Runtime.InteropServices;

namespace ChatAI;

public record Song(string Title, string Url);

/// <summary>Finds songs with yt-dlp and plays them through ffmpeg and aplay, like a Discord music bot.</summary>
public sealed class MusicPlayer(string ytDlp, Action<string> report) : IDisposable
{
    private static readonly string[] Options = ["--no-config", "--no-warnings", "--no-playlist", "--js-runtimes", "node"];
    private readonly object gate = new();
    private readonly Queue<Song> queue = new();
    private CancellationTokenSource? playing;
    private Process? notice;
    private volatile bool paused, ducked;

    /// <summary>0 to 100.</summary>
    public int Volume { get; set; } = 60;
    public Song? Current { get; private set; }
    public bool Paused { get => paused; set => paused = value; }
    /// <summary>Turns the music down while the pet listens or speaks.</summary>
    public bool Ducked { set => ducked = value; }

    public async Task<Song> FindAsync(string query)
    {
        var (ok, output, error) = await RunAsync(ytDlp, [.. Options, "--flat-playlist", "--print", "title", "--print", "url", "--playlist-items", "1", "--", SearchUrl(query)], 60).ConfigureAwait(false);
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (lines.Length >= 2 && lines[1].StartsWith("https://", StringComparison.Ordinal))
            return new Song(lines[0], lines[1]);
        throw new ChatException(ok ? "Em không tìm thấy bài này." : "Em không tìm được nhạc: " + LastLine(error));
    }

    /// <summary>Only the songs of YouTube Music. A search over all videos can answer a misheard name with anything.</summary>
    public static string SearchUrl(string query)
        => "https://music.youtube.com/search?q=" + Uri.EscapeDataString(query) + "#songs";

    private static string LastLine(string text)
        => text.Trim().Split('\n')[^1] is var line && line.Length > 200 ? line[..200] : line;

    /// <summary>Plays the song now, or after the current ones.</summary>
    public void Play(Song song, bool enqueue)
    {
        lock (gate)
        {
            if (enqueue && Current != null)
            {
                queue.Enqueue(song);
                return;
            }
            Start(song);
        }
    }

    /// <summary>Returns the next song, or null when the queue is empty and the music stops.</summary>
    public Song? Next()
    {
        lock (gate)
        {
            if (queue.TryDequeue(out var song))
                Start(song);
            else
                StopCurrent();
            return song;
        }
    }

    public void Stop()
    {
        lock (gate)
        {
            queue.Clear();
            StopCurrent();
        }
    }

    public void Dispose() => Stop();

    private void StopCurrent()
    {
        playing?.Cancel();
        playing = null;
        Current = null;
        paused = false;
        if (notice != null)
            Signal(notice, 2);
        notice = null;
    }

    /// <summary>The music has no window, so a notification shows what is playing and offers to stop it.</summary>
    private void ShowNotice(Song song)
    {
        try
        {
            var shown = notice = Launch("notify-send", ["--app-name=VPet", "--icon=audio-x-generic", "--action=stop=Tắt nhạc", "--", "Đang phát: " + song.Title, "Nhạc phát từ VPet, không có cửa sổ riêng."]);
            _ = shown.StandardOutput.ReadToEndAsync().ContinueWith(answer =>
            {
                lock (gate)
                    if (notice == shown && answer.Result.Trim() == "stop")
                        Stop();
            }, TaskContinuationOptions.OnlyOnRanToCompletion);
        }
        catch (ChatException)
        {
            // Music without a notification is better than no music.
        }
    }

    private void Start(Song song)
    {
        StopCurrent();
        Current = song;
        ShowNotice(song);
        var cancel = playing = new CancellationTokenSource();
        new Thread(() =>
        {
            string? problem = null;
            try
            {
                problem = Pump(song.Url, cancel.Token);
                if (problem != null)
                {
                    // YouTube changes often, the usual cure is a newer yt-dlp.
                    RunAsync(ytDlp, ["--no-config", "-U"], 90).Wait(cancel.Token);
                    problem = Pump(song.Url, cancel.Token);
                }
            }
            catch (Exception e)
            {
                problem = e.Message;
            }
            lock (gate)
            {
                if (playing != cancel)
                    return;
                Next();
            }
            if (problem != null)
                report("Bài hát bị ngắt: " + problem);
        })
        { IsBackground = true, Name = "music" }.Start();
    }

    /// <summary>
    /// Copies the sound from yt-dlp through ffmpeg to aplay. Doing it here gives pause and volume without a player to control.
    /// yt-dlp does the download because YouTube refuses ffmpeg.
    /// </summary>
    private string? Pump(string url, CancellationToken cancel)
    {
        using var download = Launch(ytDlp, [.. Options, "-q", "-f", "bestaudio/best", "-o", "-", "--", url]);
        using var decoder = Launch("ffmpeg", ["-loglevel", "error", "-i", "-", "-vn", "-f", "s16le", "-ar", "48000", "-ac", "2", "-"], input: true);
        using var speaker = Launch("aplay", ["-q", "-t", "raw", "-f", "S16_LE", "-r", "48000", "-c", "2", "--buffer-time=200000", "-"], input: true);
        void KillAll()
        {
            // yt-dlp unpacks 85 MB into /tmp and removes it only when it may end by itself.
            Signal(download, 15);
            Kill(decoder);
            Kill(speaker);
        }
        using var stop = cancel.Register(KillAll);
        var error = download.StandardError.ReadToEndAsync(CancellationToken.None);
        _ = decoder.StandardError.ReadToEndAsync(CancellationToken.None);
        _ = speaker.StandardError.ReadToEndAsync(CancellationToken.None);
        _ = Task.Run(async () =>
        {
            try
            {
                await download.StandardOutput.BaseStream.CopyToAsync(decoder.StandardInput.BaseStream).ConfigureAwait(false);
                decoder.StandardInput.Close();
            }
            catch (Exception e) when (e is IOException or ObjectDisposedException or InvalidOperationException)
            {
                // The song was stopped.
            }
        }, CancellationToken.None);
        try
        {
            var buffer = new byte[4 * 960];
            var from = decoder.StandardOutput.BaseStream;
            var to = speaker.StandardInput.BaseStream;
            double gain = 0;
            bool any = false;
            int read;
            while ((read = from.ReadAtLeast(buffer, buffer.Length, false)) > 0)
            {
                any = true;
                while (paused && !cancel.IsCancellationRequested)
                    Thread.Sleep(50);
                // Square law: loudness follows the number more evenly. The gain moves slowly to avoid clicks.
                gain += (Math.Pow(Volume / 100.0, 2) * (ducked ? 0.1 : 1) - gain) * 0.2;
                foreach (ref var sample in MemoryMarshal.Cast<byte, short>(buffer.AsSpan(0, read & ~1)))
                    sample = (short)(sample * gain);
                to.Write(buffer, 0, read);
                to.Flush();
            }
            speaker.StandardInput.Close();
            speaker.WaitForExit(2000);
            return any || cancel.IsCancellationRequested ? null : LastLine(error.Result);
        }
        catch (IOException) when (cancel.IsCancellationRequested)
        {
            return null;
        }
        finally
        {
            KillAll();
        }
    }

    internal static Process Launch(string program, string[] arguments, bool input = false, string? directory = null)
    {
        var info = new ProcessStartInfo(program) { RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = input, WorkingDirectory = directory ?? "" };
        foreach (var a in arguments)
            info.ArgumentList.Add(a);
        try
        {
            return Process.Start(info)!;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            throw new ChatException(Path.GetFileName(program) == "claude"
                ? "Không tìm thấy Claude Code trên máy. Cài Claude Code, hoặc vào Cài đặt để nhập địa chỉ API khác."
                : $"Thiếu chương trình {Path.GetFileName(program)}. Hãy chạy: sudo apt install ffmpeg alsa-utils pipewire-bin");
        }
    }

    [DllImport("libc", EntryPoint = "kill")]
    private static extern int SendSignal(int pid, int signal);

    private static void Signal(Process process, int signal)
    {
        if (!process.HasExited)
            SendSignal(process.Id, signal);
    }

    internal static void Kill(Process process)
    {
        try
        {
            process.Kill(true);
        }
        catch (InvalidOperationException)
        {
        }
    }

    /// <summary>Runs a program to its end. The text goes to its standard input.</summary>
    internal static async Task<(bool Ok, string Output, string Error)> RunAsync(string program, string[] arguments, int seconds, string? text = null, string? directory = null)
    {
        using var process = Launch(program, arguments, text != null, directory);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
        var output = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
        var error = process.StandardError.ReadToEndAsync(CancellationToken.None);
        try
        {
            if (text != null)
            {
                await process.StandardInput.BaseStream.WriteAsync(Encoding.UTF8.GetBytes(text), timeout.Token).ConfigureAwait(false);
                process.StandardInput.Close();
            }
            await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            Kill(process);
            return (false, "", "quá thời gian chờ");
        }
        return (process.ExitCode == 0, await output.ConfigureAwait(false), await error.ConfigureAwait(false));
    }
}
