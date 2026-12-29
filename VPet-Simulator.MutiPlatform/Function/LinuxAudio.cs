using System;
using System.Diagnostics;
using System.Text.Json;

namespace VPet_Simulator.MutiPlatform;

/// <summary>Tells whether any program is playing sound, so that the pet can dance to it.</summary>
public static class LinuxAudio
{
    private static readonly object gate = new();
    private static long checkedAt = long.MinValue / 2;
    private static bool playing;

    /// <summary>The answer is kept for 2 seconds because the music timer asks 5 times a second.</summary>
    public static bool IsPlaying()
    {
        lock (gate)
        {
            if (Environment.TickCount64 - checkedAt < 2000)
                return playing;
            try
            {
                using var dump = Process.Start(new ProcessStartInfo("pw-dump") { RedirectStandardOutput = true, RedirectStandardError = true })!;
                _ = dump.StandardError.ReadToEndAsync();
                var output = dump.StandardOutput.ReadToEndAsync();
                if (output.Wait(1000))
                    playing = HasPlayingStream(output.Result);
                else
                {
                    dump.Kill();
                    playing = false;
                }
            }
            catch (Exception)
            {
                // No PipeWire: the pet does not dance, nothing else changes.
                playing = false;
            }
            checkedAt = Environment.TickCount64;
            return playing;
        }
    }

    public static bool HasPlayingStream(string pwDump)
    {
        using var doc = JsonDocument.Parse(pwDump);
        foreach (var node in doc.RootElement.EnumerateArray())
            if (node.TryGetProperty("info", out var info) && info.ValueKind == JsonValueKind.Object
                && info.TryGetProperty("state", out var state) && state.ValueEquals("running")
                && info.TryGetProperty("props", out var props) && props.ValueKind == JsonValueKind.Object
                && props.TryGetProperty("media.class", out var kind) && kind.ValueEquals("Stream/Output/Audio"))
                return true;
        return false;
    }
}
