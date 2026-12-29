using VPet_Simulator.Unified.Interface;

namespace ChatAI;

public class ChatPlugin(IPetHost host) : UnifiedPlugin(host)
{
    private const string Title = "Chat AI";
    private ChatClient? client;
    private bool busy;

    public override string PluginName => "ChatAI";

    public override void LoadPlugin()
    {
        // The storage folder is private to this MOD. Host.Setting is not used because the game uploads it with error reports.
        client = new ChatClient(Host.GetModStorage(PluginName));
        Host.RegisterClosable(client);
    }

    public override void LoadDIY()
    {
        Host.AddMenuButton(PetMenuType.DIY, Title, "Trò chuyện", Ask);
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
        Host.ShowInputBox(Title, "1/4. Địa chỉ API kiểu OpenAI.\nOllama: http://localhost:11434/v1\nOpenAI: https://api.openai.com/v1", c.Url, url =>
        {
            if (url.Trim() != "") c.Url = url.Trim();
            Host.ShowInputBox(Title, "2/4. Tên model (ví dụ: llama3.2)", c.Model, model =>
            {
                if (model.Trim() != "") c.Model = model.Trim();
                var state = c.Key == "" ? "Chưa có key. Ollama không cần key, để trống là được." : "Đã có key. Để trống để giữ nguyên, nhập - để xóa.";
                Host.ShowInputBox(Title, "3/4. API key\n" + state, "", key =>
                {
                    if (key.Trim() != "") c.Key = key.Trim() == "-" ? "" : key.Trim();
                    Host.ShowInputBox(Title, "4/4. Tính cách của pet", c.Persona, persona =>
                    {
                        if (persona.Trim() != "") c.Persona = persona.Trim();
                        Finish();
                    }, true);
                });
            });
        });

        void Finish()
        {
            try
            {
                client.SaveConfig();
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
    {
        if (client!.Config.Model == "")
        {
            Setting();
            return;
        }
        if (busy)
        {
            Host.Pet.LabelDisplayShow("Em đang nghĩ, chờ em chút…");
            return;
        }
        Host.ShowInputBox(Title, "Chủ nhân muốn nói gì với em?", "", async text =>
        {
            if (text.Trim() == "" || busy)
                return;
            busy = true;
            Host.Pet.LabelDisplayShow("Em đang nghĩ…");
            try
            {
                Host.Pet.SayRnd(await client.SendAsync(text.Trim(), Host.Save.Name), true);
            }
            catch (Exception e)
            {
                // async void: anything that escapes would close the game.
                if (e is not ChatException)
                    Host.Log(e.ToString());
                Host.ShowMessage(e.Message, Title);
            }
            finally
            {
                busy = false;
            }
        });
    }
}
