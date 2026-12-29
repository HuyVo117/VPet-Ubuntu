using System.Globalization;
using System.Text.Json;

namespace NhacNho;

public record Alarm(DateTime Time, string Text);

/// <summary>Reminder rules without any user interface. The caller passes the current time.</summary>
public class Reminders
{
    public const int WorkMinutes = 25, BreakMinutes = 5, MaxMinutes = 24 * 60;

    public List<Alarm> Alarms { get; set; } = [];
    /// <summary>0 means off.</summary>
    public int WaterMinutes { get; set; }
    /// <summary>0 means off.</summary>
    public int EyeMinutes { get; set; }

    private DateTime nextWater, nextEye, phaseEnd;
    private bool working;

    public bool PomodoroOn { get; private set; }

    /// <summary>Starts counting again, at startup or after a change of the intervals.</summary>
    public void Restart(DateTime now)
    {
        nextWater = now.AddMinutes(WaterMinutes);
        nextEye = now.AddMinutes(EyeMinutes);
    }

    public void TogglePomodoro(DateTime now)
    {
        PomodoroOn = !PomodoroOn;
        working = true;
        phaseEnd = now.AddMinutes(WorkMinutes);
    }

    /// <summary>Reads "HH:mm text". The alarm rings at the next occurrence of that time.</summary>
    public static Alarm? ParseAlarm(string input, DateTime now)
    {
        var parts = input.Trim().Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0 || !TimeOnly.TryParseExact(parts[0], ["H:mm", "HH:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            return null;
        var at = now.Date + time.ToTimeSpan();
        return new Alarm(at > now ? at : at.AddDays(1), parts.Length > 1 ? parts[1].Trim() : "Đến giờ rồi!");
    }

    /// <summary>Reads a number of minutes, 0 to turn off.</summary>
    public static int? ParseMinutes(string input)
        => int.TryParse(input.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var m) && m <= MaxMinutes ? m : null;

    /// <summary>Alarms that ring now. They are removed from the list.</summary>
    public List<Alarm> TakeAlarms(DateTime now)
    {
        var due = Alarms.Where(a => a.Time <= now).ToList();
        Alarms.RemoveAll(due.Contains);
        return due;
    }

    /// <summary>What the pet should say now. After sleep each reminder is said once, not once for every missed interval.</summary>
    public List<string> Tick(DateTime now)
    {
        var say = new List<string>();
        if (WaterMinutes > 0 && now >= nextWater)
        {
            nextWater = now.AddMinutes(WaterMinutes);
            say.Add("Chủ nhân ơi, uống nước đi nào!");
        }
        if (EyeMinutes > 0 && now >= nextEye)
        {
            nextEye = now.AddMinutes(EyeMinutes);
            say.Add("Nghỉ mắt chút nhé chủ nhân, nhìn ra xa 20 giây nào!");
        }
        if (PomodoroOn && now >= phaseEnd)
        {
            working = !working;
            phaseEnd = now.AddMinutes(working ? WorkMinutes : BreakMinutes);
            say.Add(working ? $"Hết giờ nghỉ! Tập trung {WorkMinutes} phút nào chủ nhân!" : $"Xong một hiệp Pomodoro! Nghỉ {BreakMinutes} phút nhé chủ nhân.");
        }
        return say;
    }

    public static Reminders Load(string path)
    {
        try
        {
            return File.Exists(path) ? JsonSerializer.Deserialize<Reminders>(File.ReadAllText(path)) ?? new() : new();
        }
        catch (JsonException)
        {
            File.Move(path, path + ".bad", true);
            return new();
        }
    }

    public void Save(string path)
    {
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(this));
        File.Move(path + ".tmp", path, true);
    }
}
