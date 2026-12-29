using VPet_Simulator.Unified.Interface;

namespace ChatAI;

public class ChatPlugin(IPetHost host) : UnifiedPlugin(host)
{
    private const string Title = "Chat AI";
    private const string MusicRules = $"""

        Em điều khiển được trình phát nhạc. Câu của chủ nhân có thể đến từ nhận dạng giọng nói nên có từ bị nghe nhầm, hãy đoán ý.
        Chỉ khi chủ nhân muốn điều khiển nhạc, trả lời đúng một dòng "{MusicCommand.Mark}" rồi một trong các lệnh sau, không thêm gì khác:
        bật bài <tên bài hoặc ca sĩ> | thêm bài <tên bài> | tắt nhạc | tạm dừng nhạc | tiếp tục nhạc | bài tiếp theo | âm lượng <0-100>
        """;
    private ChatClient? client;
    private MusicPlayer? music;
    private Voice? voice;
    private int busy;

    public override string PluginName => "ChatAI";

    public override void LoadPlugin()
    {
        // The storage folder is private to this MOD. Host.Setting is not used because the game uploads it with error reports.
        client = new ChatClient(Host.GetModStorage(PluginName));
        Host.RegisterClosable(client);
        LoadVoice();
    }

    public override void GameLoaded()
    {
        if (voice?.Always == true)
            Run(voice.Start);
    }

    /// <summary>Shows a problem such as a missing program instead of letting it close the game.</summary>
    private void Run(Action action)
    {
        try
        {
            action();
        }
        catch (ChatException e)
        {
            Host.ShowMessage(e.Message, Title);
        }
    }

    public override void LoadDIY()
    {
        if (voice != null)
            Host.AddMenuButton(PetMenuType.DIY, Title, "Nói qua mic", () => Run(() => voice.Listen()));
        Host.AddMenuButton(PetMenuType.DIY, Title, "Gõ chữ", Ask);
        if (music != null)
        {
            Host.AddMenuButton(PetMenuType.DIY, Title, "Bật nhạc", AskMusic);
            Host.AddMenuButton(PetMenuType.DIY, Title, "Dừng nhạc", () => music.Stop());
            Host.AddMenuButton(PetMenuType.DIY, Title, "Bật / tắt luôn nghe", () => Run(ToggleAlways));
        }
        Host.AddMenuButton(PetMenuType.DIY, Title, "Quên hội thoại", () =>
        {
            client!.Forget();
            Host.Pet.SayRnd("Em quên hết chuyện cũ rồi, mình nói chuyện mới nhé!", true);
        });
        Host.AddMenuButton(PetMenuType.DIY, Title, "Cài đặt", Setting);
    }

    // The input box returns "" both when it is closed and when it is left empty, so "" always means "keep".
    public override void Setting()
    {
        var c = client!.Config;
        Host.ShowInputBox(Title, "AI trả lời chủ nhân. Nhập một trong hai:\n- claude: dùng Claude Code đã đăng nhập trên máy này\n- Địa chỉ API kiểu OpenAI, ví dụ http://localhost:11434/v1", c.Url, url =>
        {
            url = url.Trim();
            if (url.Equals(ChatConfig.Claude, StringComparison.OrdinalIgnoreCase))
                url = ChatConfig.Claude;
            if (url != "" && url != c.Url)
                (c.Url, c.Model) = (url, url == ChatConfig.Claude ? "haiku" : "");
            bool claude = c.Url == ChatConfig.Claude;
            Host.ShowInputBox(Title, claude ? "Model Claude: haiku (nhanh nhất), sonnet hoặc opus" : "Tên model, ví dụ: llama3.2", c.Model, model =>
            {
                if (model.Trim() != "") c.Model = model.Trim();
                if (claude)
                    AskPersona();
                else
                    AskKey();
            });
        });

        void AskKey()
        {
            var state = c.Key == "" ? "Chưa có key. Ollama không cần key, để trống là được." : "Đã có key. Để trống để giữ nguyên, nhập - để xóa.";
            Host.ShowInputBox(Title, "API key\n" + state, "", key =>
            {
                if (key.Trim() != "") c.Key = key.Trim() == "-" ? "" : key.Trim();
                AskPersona();
            });
        }

        void AskPersona() => Host.ShowInputBox(Title, "Tính cách của pet", c.Persona, persona =>
        {
            if (persona.Trim() != "") c.Persona = persona.Trim();
            Finish();
        }, true);

        void Finish()
        {
            try
            {
                client.SaveConfig();
                if (c.Url != ChatConfig.Claude)
                    ChatClient.Endpoint(c.Url, c.Key);
                Host.ShowMessage("Đã lưu cài đặt.", Title);
            }
            catch (Exception e) when (e is ChatException or IOException or UnauthorizedAccessException)
            {
                Host.ShowMessage(e.Message, Title);
            }
        }
    }

    private void Ask()
        => Host.ShowInputBox(Title, "Chủ nhân muốn nói gì với em?\nCó thể nhờ mở nhạc, ví dụ: bật nhạc Sơn Tùng", "", text => _ = AnswerAsync(text));

    private void AskMusic()
        => Host.ShowInputBox(Title, "Chủ nhân muốn nghe bài gì?", "", song =>
        {
            if (song.Trim() != "")
                _ = AnswerAsync("bật bài " + song);
        });

    /// <summary>Does what the player typed or said, then says the answer.</summary>
    private async Task AnswerAsync(string text)
    {
        text = text.Trim();
        if (text == "")
            return;
        if (Interlocked.Exchange(ref busy, 1) == 1)
        {
            Host.Pet.LabelDisplayShow("Em đang bận, chờ em chút…");
            return;
        }
        try
        {
            string reply;
            if (music != null && MusicCommand.Parse(text) is { } command)
                reply = await RunMusicAsync(command);
            else
            {
                Host.Pet.LabelDisplayShow("Em đang nghĩ…");
                reply = await client!.SendAsync(text, Host.Save.Name, music == null ? "" : MusicRules);
                // The AI understands requests that the fixed patterns miss, such as misheard ones.
                if (music != null && MusicCommand.InReply(reply) is { } wanted)
                    reply = await RunMusicAsync(wanted);
            }
            await SayAsync(reply);
        }
        catch (Exception e)
        {
            // Nobody waits for this task, so the player must be told here.
            if (e is not ChatException)
                Host.Log(e.ToString());
            Host.ShowMessage(e.Message, Title);
        }
        finally
        {
            busy = 0;
        }
    }

    private async Task<string> RunMusicAsync(MusicCommand command)
    {
        switch (command.Action)
        {
            case MusicAction.Play or MusicAction.Add when command.Song == "" && music!.Paused:
            case MusicAction.Resume when music!.Current != null:
                music.Paused = false;
                return "Em phát tiếp nhé.";
            case MusicAction.Play or MusicAction.Add:
                Host.Pet.LabelDisplayShow("Em đang tìm nhạc…", 5000);
                var song = await music!.FindAsync(command.Song == "" ? "nhạc trẻ thư giãn" : command.Song);
                bool add = command.Action == MusicAction.Add && music.Current != null;
                music.Play(song, add);
                return (add ? "Em thêm vào hàng chờ: " : "Em mở bài ") + song.Title;
            case MusicAction.Louder or MusicAction.Quieter or MusicAction.Volume:
                var volume = command.Action switch { MusicAction.Louder => music!.Volume + 15, MusicAction.Quieter => music!.Volume - 15, _ => command.Volume };
                client!.Config.MusicVolume = music!.Volume = Math.Clamp(volume, 0, 100);
                client.SaveConfig();
                return $"Âm lượng nhạc {music.Volume} phần trăm.";
        }
        if (music!.Current == null)
            return "Em có đang mở nhạc đâu.";
        switch (command.Action)
        {
            case MusicAction.Pause:
                music.Paused = true;
                return "Em tạm dừng nhạc rồi.";
            case MusicAction.Next:
                return music.Next() is { } next ? "Bài tiếp theo: " + next.Title : "Hết bài trong hàng chờ rồi ạ.";
            case MusicAction.What:
                return "Đang phát bài " + music.Current.Title;
            default:
                music.Stop();
                return "Em tắt nhạc rồi.";
        }
    }

    private async Task SayAsync(string text)
    {
        // Titles can be very long, the bubble shows everything but the voice stops at a sensible length.
        var spoken = text.Length > 400 ? text[..400] : text;
        var file = voice == null ? null : await Task.Run(() => voice.Synthesize(spoken));
        if (file != null)
        {
            Duck(true);
            Host.Pet.PlayVoice(file);
        }
        Host.Pet.SayRnd(text, true);
    }

    private void Duck(bool on)
    {
        if (music != null)
            music.Ducked = on;
    }

    /// <summary>Voice needs Linux and the models that build.sh downloads. Without them the typed chat still works.</summary>
    private void LoadVoice()
    {
        var models = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(GetType().Assembly.Location)!, "../voice"));
        if (!OperatingSystem.IsLinux() || !Directory.Exists(models))
            return;
        var config = client!.Config;
        music = new MusicPlayer(Path.Combine(models, "yt-dlp"), text => Host.ShowMessage(text, Title)) { Volume = config.MusicVolume };
        Host.RegisterClosable(music);
        var player = new WavPlayer();
        player.Completed += () => Duck(false);
        Host.RegisterVoicePlayer(player);
        voice = new Voice(models, Path.Combine(Host.GetModStorage(PluginName), "voice.wav"))
        {
            Always = config.AlwaysListen,
            Muted = () => player.IsPlaying || busy == 1,
            Failed = text => Host.ShowMessage(text, Title),
            Attention = on =>
            {
                Duck(on);
                if (on)
                    Host.Pet.LabelDisplayShow("Em đang nghe…", 6000);
            },
            Heard = text =>
            {
                if (text == "")
                    voice!.Listen();
                else
                {
                    Host.Pet.LabelDisplayShow("“" + text + "”", 3000);
                    _ = AnswerAsync(text);
                }
            },
        };
        Host.RegisterClosable(voice);
    }

    private void ToggleAlways()
    {
        var on = client!.Config.AlwaysListen = voice!.Always = !voice.Always;
        client.SaveConfig();
        if (on)
            voice.Start();
        _ = SayAsync(on ? "Em bắt đầu lắng nghe. Chủ nhân gọi: em ơi, rồi nói nhé." : "Em tắt mic rồi.");
    }
}
