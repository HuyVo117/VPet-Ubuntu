using System.Globalization;
using System.Text.RegularExpressions;

namespace ChatAI;

public enum MusicAction { Play, Add, Stop, Pause, Resume, Next, Louder, Quieter, Volume, What }

/// <summary>A music request found in what the player typed or said, for example "bật nhạc Sơn Tùng".</summary>
public record MusicCommand(MusicAction Action, string Song = "", int Volume = 0)
{
    public const string Mark = "LỆNH:";
    private const string Who = "(?:anh|chị|em|tôi|tớ|mình|tao|bạn|chủ nhân)";
    private const RegexOptions Options = RegexOptions.CultureInvariant;
    private static readonly string[] Digits = ["không", "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín"];

    private static readonly (Regex Pattern, MusicAction Action)[] Simple =
    [
        (new(@"^(tạm dừng|tạm ngưng|pause)( phát)?( nhạc| bài hát| bài này| bài)?$", Options), MusicAction.Pause),
        (new(@"^(tiếp tục|phát tiếp|hát tiếp|bật lại|mở lại)( phát| bật| mở)?( nhạc| bài hát| bài này| bài)?$", Options), MusicAction.Resume),
        (new(@"^(tắt|dừng|ngừng|ngưng|stop)( phát| hát| bật| mở)?( nhạc| bài hát| bài này| bài)$|^(ngừng|dừng) hát$|^stop$", Options), MusicAction.Stop),
        (new(@"^(bài (tiếp|tiếp theo|kế|kế tiếp|khác|sau)|(chuyển|qua|đổi|bỏ qua|sang)( nhạc| bài)( này| khác| tiếp| tiếp theo| kế tiếp)?|skip|next)$", Options), MusicAction.Next),
        (new(@"^((cho |bật |mở |vặn )?(nhạc |âm lượng |tiếng )?(to|lớn)( lên| hơn)+( nữa| chút| tí| một chút| một tí)*|(tăng|vặn to) (âm lượng|nhạc|tiếng))( lên)?$", Options), MusicAction.Louder),
        (new(@"^((cho |bật |mở |vặn )?(nhạc |âm lượng |tiếng )?(nhỏ|bé)( lại| xuống| đi| hơn)+( nữa| chút| tí| một chút| một tí)*|(giảm|vặn nhỏ) (âm lượng|nhạc|tiếng))( xuống| lại)?$", Options), MusicAction.Quieter),
        (new(@"^(đang )?(phát|bật|mở|hát|nghe) (bài|nhạc)( hát)? gì( vậy| thế| đấy| đó)?$|^(bài|nhạc)( này| đang phát)?( là)?( bài)? gì( vậy| thế| đấy| đó)?$", Options), MusicAction.What),
    ];

    private static readonly Regex VolumePattern = new(@"^(?:để |chỉnh |trình |chỉ |đặt |cho |tăng |giảm )*(?:âm lượng|volume)(?: nhạc)?(?: lên| xuống| về| còn| là| ở| mức)* (.+?)(?: phần trăm|%)?$", Options);
    private static readonly Regex PlayPattern = new($@"^(?:hãy |làm ơn |giúp {Who} |cho {Who} |{Who} muốn |muốn )*(bật|mở|phát|chơi|hát|nghe|thêm|play)(?: giúp| hộ| cho)?(?: {Who})?(?: nghe)?(?: một| vài| mấy)? ?(nhạc|bài hát|bài nhạc|bài|ca khúc)(?: tên là| tên| lên)?(?: (.+))?$", Options);
    private static readonly Regex Politeness = new($@" (?:đi|nhé|nha|nhá|nào|với|ạ|em|em ơi|cái|giúp {Who}|hộ {Who}|cho {Who}(?: nghe)?)$", Options);

    // The recognizer often mishears a short "em ơi", so its usual mistakes count too. "mẹ ơi" or "trời ơi" must not wake the pet.
    private static readonly Regex WakeWord = new("^(?:(?:(?:em|êm|kem|ken|nghe|bé|cưng) )?(?:ơi|ời)|trợ (?:lý|lí)(?: ơi)?)(?: |$)", Options);

    /// <summary>The request without the wake word, "" when only the wake word was said, null when it was not said.</summary>
    public static string? AfterWakeWord(string text)
        => WakeWord.Match(text) is { Success: true } wake ? text[wake.Length..].Trim() : null;

    /// <summary>Lower case, single spaces, no punctuation at the ends of words. Speech recognition gives neither.</summary>
    public static string Normalize(string text)
        => Regex.Replace(Regex.Replace(text.Normalize().ToLowerInvariant(), @"[,.!?;:""“”…]+(?=\s|$)|(?<=\s|^)[""“”]+", " "), @"\s+", " ").Trim();

    public static MusicCommand? Parse(string text)
    {
        text = Normalize(text);
        for (string before = ""; before != text;)
        {
            // The words may be part of the command ("nhỏ đi"), so the unshortened text is tried first.
            foreach (var (pattern, action) in Simple)
                if (pattern.IsMatch(text))
                    return new(action);
            before = text;
            text = Politeness.Replace(text, "");
        }
        if (VolumePattern.Match(text) is { Success: true } v && ParseNumber(v.Groups[1].Value) is { } percent)
            return new(MusicAction.Volume, Volume: percent);
        if (PlayPattern.Match(text) is not { Success: true } play)
            return null;
        var song = play.Groups[3].Value;
        if (play.Groups[2].Value == "nhạc" && song != "")
            song = "nhạc " + song;
        return new(play.Groups[1].Value == "thêm" ? MusicAction.Add : MusicAction.Play, song);
    }

    /// <summary>The command in an answer of the AI. It is asked for one line only, but sometimes adds words around it.</summary>
    public static MusicCommand? InReply(string reply)
        => reply.IndexOf(Mark, StringComparison.Ordinal) is >= 0 and var at ? Parse(reply[(at + Mark.Length)..].Trim().Split('\n')[0]) : null;

    /// <summary>0 to 100, written with digits or Vietnamese words.</summary>
    public static int? ParseNumber(string text)
    {
        if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var n))
            return n <= 100 ? n : null;
        if (text is "một trăm" or "tối đa" or "hết cỡ")
            return 100;
        var words = text.Replace("mười", "một mươi").Replace("lăm", "năm").Replace("mốt", "một").Replace("tư", "bốn").Split(' ');
        int Digit(string w) => Array.IndexOf(Digits, w);
        return words switch
        {
            [var u] when Digit(u) >= 0 => Digit(u),
            [var t, "mươi"] when Digit(t) > 0 => Digit(t) * 10,
            [var t, "mươi", var u] when Digit(t) > 0 && Digit(u) > 0 => Digit(t) * 10 + Digit(u),
            _ => null,
        };
    }
}
