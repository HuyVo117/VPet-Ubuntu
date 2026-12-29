using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ChatAI;

public record ChatConfig
{
    public string Url { get; set; } = "http://localhost:11434/v1";
    public string Model { get; set; } = "";
    public string Key { get; set; } = "";
    public string Persona { get; set; } = "Em là một cô bé mèo dễ thương sống trên màn hình máy tính,\ngọi người dùng là \"chủ nhân\" và xưng \"em\".\nTrả lời bằng tiếng Việt, ngắn gọn 1-3 câu, không dùng markdown.";
}

public record ChatMessage(string Role, string Content);

/// <summary>Problem to show to the player as is.</summary>
public class ChatException(string message) : Exception(message);

/// <summary>Talks to any OpenAI compatible chat endpoint and remembers the conversation.</summary>
public sealed class ChatClient : IDisposable
{
    private const int MaxHistory = 20;
    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private readonly HttpClient http = new() { Timeout = TimeSpan.FromMinutes(2), MaxResponseContentBufferSize = 4 << 20 };
    private readonly string configPath, historyPath;
    private readonly List<ChatMessage> history;

    public ChatConfig Config { get; }

    public ChatClient(string directory)
    {
        configPath = Path.Combine(directory, "config.json");
        historyPath = Path.Combine(directory, "history.json");
        Config = Load<ChatConfig>(configPath);
        history = Load<List<ChatMessage>>(historyPath);
    }

    /// <summary>Full endpoint address. The key is refused over plain HTTP unless the server is this computer.</summary>
    public static Uri Endpoint(string url, string key)
    {
        url = url.Trim().TrimEnd('/');
        if (!url.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase))
            url += "/chat/completions";
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
            throw new ChatException("Địa chỉ API không hợp lệ, phải bắt đầu bằng http:// hoặc https://");
        if (key != "" && uri.Scheme == "http" && !uri.IsLoopback)
            throw new ChatException("Không gửi API key qua http:// vì người khác có thể đọc trộm. Hãy dùng https:// hoặc xóa key.");
        return uri;
    }

    public async Task<string> SendAsync(string text, string petName)
    {
        var messages = new List<ChatMessage> { new("system", $"{Config.Persona}\nTên của em là {petName}.") };
        messages.AddRange(history);
        messages.Add(new("user", text));

        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint(Config.Url, Config.Key));
        if (Config.Key != "")
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Config.Key);
        request.Content = new StringContent(JsonSerializer.Serialize(new { model = Config.Model, messages, stream = false }, Json), Encoding.UTF8, "application/json");

        string reply;
        try
        {
            using var response = await http.SendAsync(request).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                throw new ChatException($"Máy chủ AI báo lỗi {(int)response.StatusCode}: {ErrorText(body)}");
            reply = ReplyText(body);
        }
        catch (HttpRequestException e)
        {
            throw new ChatException($"Không kết nối được tới máy chủ AI: {e.Message}");
        }
        catch (TaskCanceledException)
        {
            throw new ChatException("Máy chủ AI không trả lời kịp trong 2 phút.");
        }

        history.Add(new("user", text));
        history.Add(new("assistant", reply));
        if (history.Count > MaxHistory)
            history.RemoveRange(0, history.Count - MaxHistory);
        Write(historyPath, history);
        return reply;
    }

    public void Forget()
    {
        history.Clear();
        Write(historyPath, history);
    }

    public void SaveConfig() => Write(configPath, Config);

    public void Dispose() => http.Dispose();

    private static string ReplyText(string body)
    {
        string? text = null;
        try
        {
            using var doc = JsonDocument.Parse(body);
            text = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
        {
        }
        // Local reasoning models put their thoughts in the reply.
        text = Regex.Replace(text ?? "", "<think>.*?</think>", "", RegexOptions.Singleline).Trim();
        return text != "" ? text : throw new ChatException("Máy chủ AI trả về nội dung không đọc được. Kiểm tra lại URL và tên model.");
    }

    private static string ErrorText(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            body = doc.RootElement.GetProperty("error").GetProperty("message").GetString() ?? body;
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        {
        }
        return body.Length > 200 ? body[..200] + "…" : body;
    }

    private static T Load<T>(string path) where T : new()
    {
        try
        {
            return File.Exists(path) ? JsonSerializer.Deserialize<T>(File.ReadAllText(path)) ?? new T() : new T();
        }
        catch (JsonException)
        {
            File.Move(path, path + ".bad", true);
            return new T();
        }
    }

    /// <summary>Only the current user may read these files: they hold the API key and private conversations.</summary>
    private static void Write<T>(string path, T value)
    {
        var options = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows())
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        var temp = path + ".tmp";
        File.Delete(temp);
        using (var stream = new FileStream(temp, options))
            JsonSerializer.Serialize(stream, value);
        File.Move(temp, path, true);
    }
}
