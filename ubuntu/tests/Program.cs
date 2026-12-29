using ChatAI;
using NhacNho;
using System.Net;
using System.Text;
using System.Text.Json;

void Check(bool ok, string what) { if (!ok) throw new Exception("FAILED: " + what); Console.WriteLine("ok  " + what); }
async Task<string> Fails(Func<Task> run) { try { await run(); } catch (ChatException e) { return e.Message; } throw new Exception("FAILED: no error raised"); }

// ---- reminders ----
var now = new DateTime(2026, 12, 29, 10, 0, 0);
Check(Reminders.ParseAlarm("10:30 Họp nhóm", now) == new Alarm(now.AddMinutes(30), "Họp nhóm"), "alarm later today");
Check(Reminders.ParseAlarm("9:05", now) == new Alarm(new DateTime(2026, 12, 30, 9, 5, 0), "Đến giờ rồi!"), "past time rings tomorrow");
Check(Reminders.ParseAlarm("25:00 x", now) == null && Reminders.ParseAlarm("abc", now) == null && Reminders.ParseAlarm(" ", now) == null, "bad alarms refused");
Check(Reminders.ParseMinutes("45") == 45 && Reminders.ParseMinutes("0") == 0 && Reminders.ParseMinutes("-1") == null && Reminders.ParseMinutes("99999") == null, "minutes range");

var r = new Reminders { WaterMinutes = 60, EyeMinutes = 20, Alarms = [new(now.AddMinutes(1), "a"), new(now.AddMinutes(90), "b")] };
r.Restart(now);
Check(r.Tick(now.AddMinutes(19)).Count == 0 && r.Tick(now.AddMinutes(20)).Count == 1, "eye reminder at 20 minutes");
Check(r.Tick(now.AddHours(8)).Count == 2 && r.Tick(now.AddHours(8).AddSeconds(1)).Count == 0, "one reminder each after sleep");
Check(r.TakeAlarms(now.AddMinutes(2)).Single().Text == "a" && r.Alarms.Single().Text == "b", "alarm rings once");
r = new Reminders();
r.TogglePomodoro(now);
Check(r.Tick(now.AddMinutes(24)).Count == 0 && r.Tick(now.AddMinutes(25))[0].Contains("Nghỉ 5") && r.Tick(now.AddMinutes(30))[0].Contains("Tập trung"), "pomodoro phases");
r.TogglePomodoro(now);
Check(r.Tick(now.AddHours(9)).Count == 0, "pomodoro off");

var dir = Directory.CreateTempSubdirectory("vpet-test").FullName;
var file = Path.Combine(dir, "r.json");
r.Alarms.Add(new(now, "lưu")); r.WaterMinutes = 7; r.Save(file);
Check(Reminders.Load(file) is { WaterMinutes: 7 } l && l.Alarms.Single() == new Alarm(now, "lưu"), "reminders survive a restart");
File.WriteAllText(file, "{broken");
Check(Reminders.Load(file).Alarms.Count == 0 && File.Exists(file + ".bad"), "broken file kept as .bad");

// ---- music commands ----
void Music(string text, string? expected)
{
    var c = MusicCommand.Parse(text);
    var got = c == null ? null : c.Action + (c.Song != "" ? ":" + c.Song : "") + (c.Action == MusicAction.Volume ? ":" + c.Volume : "");
    Check(got == expected, $"\"{text}\" -> {expected ?? "chat"}" + (got == expected ? "" : $", got {got ?? "chat"}"));
}
Music("Bật nhạc Sơn Tùng đi em!", "Play:nhạc sơn tùng");
Music("MỞ BÀI LẠC TRÔI", "Play:lạc trôi");
Music("cho anh nghe bài Nơi này có anh nhé", "Play:nơi này có anh");
Music("mở cho anh bài hát tên là Diễm Xưa", "Play:diễm xưa");
Music("bật nhạc", "Play");
Music("bật nhạc lên đi", "Play");
Music("thêm bài Hạ Trắng", "Add:hạ trắng");
Music("tắt nhạc đi", "Stop"); Music("Dừng nhạc.", "Stop"); Music("tạm dừng nhạc", "Pause"); Music("tiếp tục nhé", "Resume");
Music("chuyển bài khác đi", "Next"); Music("bài tiếp theo", "Next");
Music("nhỏ lại một chút", "Quieter"); Music("nhỏ đi", "Quieter"); Music("cho nhạc to lên đi em", "Louder"); Music("tăng âm lượng lên", "Louder");
Music("âm lượng năm mươi", "Volume:50"); Music("chỉnh âm lượng xuống 30%", "Volume:30"); Music("để âm lượng hai mươi lăm phần trăm", "Volume:25");
Music("đang phát bài gì vậy em", "What"); Music("bài này là bài gì thế", "What");
Music("hôm nay thời tiết thế nào", null); Music("em thích nghe nhạc không", null); Music("dừng lại đi", null); Music("giảm cân thế nào", null); Music("", null);

// ---- chat ----
Check(ChatClient.Endpoint("https://a.b/v1/", "k").ToString() == "https://a.b/v1/chat/completions", "endpoint added");
Check(ChatClient.Endpoint("https://a.b/v1/chat/completions", "k").ToString() == "https://a.b/v1/chat/completions", "endpoint kept");
Check(ChatClient.Endpoint("http://192.168.1.5:11434/v1", "").Host == "192.168.1.5", "LAN without key allowed");
await Fails(() => { ChatClient.Endpoint("http://a.b/v1", "k"); return Task.CompletedTask; });
await Fails(() => { ChatClient.Endpoint("file:///etc/passwd", ""); return Task.CompletedTask; });
Check(true, "key over http and other schemes refused");

const string Prefix = "http://localhost:18931/v1/";
var requests = new List<(string? Auth, JsonElement Body)>();
var next = (Status: 200, Body: "");
using var server = new HttpListener();
server.Prefixes.Add(Prefix);
server.Start();
_ = Task.Run(async () =>
{
    while (server.IsListening)
    {
        var c = await server.GetContextAsync();
        requests.Add((c.Request.Headers["Authorization"], JsonDocument.Parse(new StreamReader(c.Request.InputStream, Encoding.UTF8).ReadToEnd()).RootElement));
        c.Response.StatusCode = next.Status;
        c.Response.OutputStream.Write(Encoding.UTF8.GetBytes(next.Body));
        c.Response.Close();
    }
});
string Ok(string text) => JsonSerializer.Serialize(new { choices = new[] { new { message = new { content = text } } } });

Check(MusicCommand.InReply("Dạ để em chỉnh nha.\n\nLỆNH: âm lượng 30\nXong!") == new MusicCommand(MusicAction.Volume, Volume: 30)
    && MusicCommand.InReply("LỆNH: bật bài Mỹ Tâm") == new MusicCommand(MusicAction.Play, "mỹ tâm")
    && MusicCommand.InReply("bật nhạc đi") == null && MusicCommand.InReply("LỆNH: xóa file") == null, "commands in AI answers");
Check(MusicPlayer.SearchUrl("Đen & Vâu #1") == "https://music.youtube.com/search?q=%C4%90en%20%26%20V%C3%A2u%20%231#songs", "song search address");
string Node(string kind, string state) => "{\"id\":1,\"info\":{\"state\":\"" + state + "\",\"props\":{\"media.class\":\"" + kind + "\"}}}";
Check(VPet_Simulator.MutiPlatform.LinuxAudio.HasPlayingStream($"[{{\"id\":0}},{{\"info\":null}},{Node("Stream/Output/Audio", "running")}]")
    && !VPet_Simulator.MutiPlatform.LinuxAudio.HasPlayingStream($"[{Node("Stream/Output/Audio", "idle")},{Node("Audio/Sink", "running")},{Node("Stream/Input/Audio", "running")}]"), "playing streams found");
foreach (var (said, request) in new[] { ("em ơi tắt nhạc", "tắt nhạc"), ("nghe ời tắt nhạc", "tắt nhạc"), ("ơi tắt nhạc", "tắt nhạc"), ("trợ lý tắt nhạc", "tắt nhạc"), ("em ơi", ""),
    ("mẹ ơi con về rồi", null), ("trời ơi nóng quá", null), ("em ơiii", null), ("hôm nay em ơi", null) })
    Check(MusicCommand.AfterWakeWord(said) == request, "wake word: " + said);

using (var chat = new ChatClient(dir))
{
    Check(chat.Config is { Url: "claude", Model: "haiku" }, "Claude Code is the default");
    chat.Config.Url = Prefix; chat.Config.Model = "m"; chat.Config.Key = "secret";
    chat.SaveConfig();
    if (!OperatingSystem.IsWindows())
        Check(File.GetUnixFileMode(Path.Combine(dir, "config.json")) == (UnixFileMode.UserRead | UnixFileMode.UserWrite), "config is 0600");
    next = (200, Ok("<think>hmm\n</think>\nChào chủ nhân!"));
    Check(await chat.SendAsync("xin chào", "Lolis") == "Chào chủ nhân!", "reply without thoughts");
    Check(requests[0].Auth == "Bearer secret" && requests[0].Body.GetProperty("model").GetString() == "m", "key and model sent");
    next = (401, """{"error":{"message":"bad key"}}""");
    Check((await Fails(() => chat.SendAsync("lỗi", "Lolis"))).Contains("401: bad key"), "server error shown");
    foreach (var bad in new[] { "<html>", "{}", """{"choices":[]}""", "[]" })
    {
        next = (200, bad);
        await Fails(() => chat.SendAsync("lỗi", "Lolis"));
    }
    Check(true, "unreadable replies reported");
}
using (var chat = new ChatClient(dir))
{
    Check(chat.Config.Key == "secret", "config survives a restart");
    next = (200, Ok("ok"));
    for (int i = 0; i < 12; i++) await chat.SendAsync("t" + i, "Lolis");
    var sent = requests[^1].Body.GetProperty("messages");
    Check(sent.GetArrayLength() == 22 && sent[0].GetProperty("role").GetString() == "system" && sent[1].GetProperty("role").GetString() == "user", "history limited to 20 and starts with the user");
    Check(!sent.ToString().Contains("lỗi"), "failed messages not remembered");
    chat.Forget();
    await chat.SendAsync("mới", "Lolis");
    Check(requests[^1].Body.GetProperty("messages").GetArrayLength() == 2, "forget clears history");
    server.Stop();
    Check((await Fails(() => chat.SendAsync("x", "Lolis"))).Contains("Không kết nối"), "connection error shown");
}
if (OperatingSystem.IsLinux())
{
    // A stand-in for Claude Code that keeps what it was given.
    var bin = Directory.CreateDirectory(Path.Combine(dir, ".local/bin")).FullName;
    void Claude(string output)
    {
        File.WriteAllText(Path.Combine(dir, "output"), output);
        File.WriteAllText(Path.Combine(bin, "claude"), $"#!/bin/sh\nprintf '%s\\n' \"$@\" > '{dir}/args'\ncat > '{dir}/stdin'\ncat '{dir}/output'\n");
        File.SetUnixFileMode(Path.Combine(bin, "claude"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }
    Environment.SetEnvironmentVariable("HOME", dir);
    using var chat = new ChatClient(dir);
    chat.Config.Url = ChatConfig.Claude; chat.Config.Model = "haiku";
    chat.Forget();
    Claude("""{"is_error":false,"result":" Chào! "}""");
    Check(await chat.SendAsync("$(touch x) 'một'", "Lolis") == "Chào!", "Claude Code answers");
    var given = File.ReadAllText(Path.Combine(dir, "args"));
    Check(given.Contains("--tools\n\n") && given.Contains("--safe-mode\n") && given.Contains("--model\nhaiku\n") && given.Contains("Lolis"), "Claude Code gets no tools");
    Check(File.ReadAllText(Path.Combine(dir, "stdin")) == "$(touch x) 'một'", "the question goes to stdin unchanged");
    await chat.SendAsync("hai", "Lolis");
    Check(File.ReadAllText(Path.Combine(dir, "stdin")) is var asked && asked.Contains("Em: Chào!") && asked.EndsWith("hai"), "Claude Code gets the earlier conversation");
    Claude("""{"is_error":true,"result":"limit reached"}""");
    Check((await Fails(() => chat.SendAsync("ba", "Lolis"))).Contains("limit reached"), "Claude Code error shown");
    Claude("not json");
    Check((await Fails(() => chat.SendAsync("ba", "Lolis"))).Contains("Claude Code báo lỗi"), "unreadable Claude Code answer reported");
}
Directory.Delete(dir, true);
Console.WriteLine("ALL OK");
