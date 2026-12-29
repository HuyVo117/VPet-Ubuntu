using VPet_Simulator.Unified.Interface;

namespace NhacNho;

public class ReminderPlugin(IPetHost host) : UnifiedPlugin(host)
{
    private const string Title = "Nhắc nhở";
    private Reminders reminders = new();
    private string path = "";

    public override string PluginName => "NhacNho";

    public override void LoadPlugin()
    {
        path = Path.Combine(Host.GetModStorage(PluginName), "reminders.json");
        reminders = Reminders.Load(path);
        reminders.Restart(DateTime.Now);
    }

    // Started only now because the pet cannot speak before its animations are ready.
    public override void GameLoaded()
        => Host.RegisterClosable(new Timer(_ => Host.RunOnUI(Tick), null, 1000, 1000));

    public override void LoadDIY()
    {
        Host.AddMenuButton(PetMenuType.DIY, Title, "Đặt báo thức", AddAlarm);
        Host.AddMenuButton(PetMenuType.DIY, Title, "Xem / xóa báo thức", ListAlarms);
        Host.AddMenuButton(PetMenuType.DIY, Title, "Nhắc uống nước", () =>
            AskMinutes("Nhắc uống nước", reminders.WaterMinutes, m => reminders.WaterMinutes = m));
        Host.AddMenuButton(PetMenuType.DIY, Title, "Nhắc nghỉ mắt", () =>
            AskMinutes("Nhắc nghỉ mắt", reminders.EyeMinutes, m => reminders.EyeMinutes = m));
        Host.AddMenuButton(PetMenuType.DIY, Title, "Bật / tắt Pomodoro", () =>
        {
            reminders.TogglePomodoro(DateTime.Now);
            Host.Pet.SayRnd(reminders.PomodoroOn
                ? $"Bắt đầu Pomodoro! Tập trung {Reminders.WorkMinutes} phút nào chủ nhân!"
                : "Em tắt Pomodoro rồi nhé.", true);
        });
    }

    private void Tick()
    {
        try
        {
            var now = DateTime.Now;
            var alarms = reminders.TakeAlarms(now);
            if (alarms.Count > 0)
                Store();
            foreach (var alarm in alarms)
            {
                // The bubble and notices disappear by themselves, the input box stays until it is closed.
                Host.Pet.SayRnd(alarm.Text, true);
                Host.ShowInputBox("Báo thức", $"{alarm.Time:HH:mm} {alarm.Text}\n\nNhập số phút để nhắc lại, để trống để tắt.", "", input =>
                {
                    if (Reminders.ParseMinutes(input) is not (> 0 and var minutes))
                        return;
                    reminders.Alarms.Add(alarm with { Time = DateTime.Now.AddMinutes(minutes) });
                    Store();
                });
            }
            foreach (var text in reminders.Tick(now))
                Host.Pet.SayRnd(text, true);
        }
        catch (Exception e)
        {
            // An exception on a timer thread would close the game.
            Host.Log(e.ToString());
        }
    }

    private void AddAlarm()
        => Host.ShowInputBox("Đặt báo thức", "Nhập giờ và nội dung, ví dụ: 07:30 Dậy đi học", "", input =>
        {
            if (input.Trim() == "")
                return;
            if (Reminders.ParseAlarm(input, DateTime.Now) is not { } alarm)
            {
                Host.ShowMessage("Giờ không hợp lệ. Ví dụ đúng: 07:30 Dậy đi học", Title);
                return;
            }
            reminders.Alarms.Add(alarm);
            Store();
            Host.Pet.SayRnd($"Em sẽ nhắc chủ nhân lúc {alarm.Time:HH:mm dd/MM}: {alarm.Text}", true);
        });

    private void ListAlarms()
    {
        if (reminders.Alarms.Count == 0)
        {
            Host.ShowMessage("Chưa có báo thức nào.", Title);
            return;
        }
        var shown = reminders.Alarms.OrderBy(a => a.Time).ToList();
        var lines = shown.Select((a, i) => $"{i + 1}. {a.Time:HH:mm dd/MM} {a.Text}");
        Host.ShowInputBox("Báo thức", string.Join("\n", lines) + "\n\nNhập số thứ tự để xóa, để trống để đóng.", "", input =>
        {
            if (!int.TryParse(input.Trim(), out var n) || n < 1 || n > shown.Count)
                return;
            reminders.Alarms.Remove(shown[n - 1]);
            Store();
            Host.ShowMessage($"Đã xóa: {shown[n - 1].Text}", Title);
        });
    }

    private void AskMinutes(string title, int current, Action<int> set)
        => Host.ShowInputBox(title, "Nhắc lại sau mỗi bao nhiêu phút? Nhập 0 để tắt.", current.ToString(), input =>
        {
            if (input.Trim() == "")
                return;
            if (Reminders.ParseMinutes(input) is not { } minutes)
            {
                Host.ShowMessage($"Hãy nhập số phút từ 0 đến {Reminders.MaxMinutes}.", Title);
                return;
            }
            set(minutes);
            reminders.Restart(DateTime.Now);
            Store();
            Host.Pet.SayRnd(minutes == 0 ? "Em tắt lời nhắc này rồi nhé." : $"Cứ {minutes} phút em sẽ nhắc chủ nhân một lần!", true);
        });

    private void Store()
    {
        try
        {
            reminders.Save(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Host.ShowMessage($"Không lưu được lời nhắc: {e.Message}", Title);
        }
    }
}
