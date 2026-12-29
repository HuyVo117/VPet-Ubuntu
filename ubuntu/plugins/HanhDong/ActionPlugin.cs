using VPet_Simulator.Core;
using VPet_Simulator.Core.MutiPlatform;
using VPet_Simulator.Core.MutiPlatform.Display;
using VPet_Simulator.Unified.Interface;
using static VPet_Simulator.Core.GraphInfo;

namespace HanhDong;

/// <summary>Lets the pet use all its animations. They are only shown: no money, experience or level changes.</summary>
public class ActionPlugin(IPetHost host) : UnifiedPlugin(host)
{
    private const string Title = "Hành động", PoseTitle = "Biểu cảm, tư thế", WorkTitle = "Chơi, học, làm";
    // The game keeps both under one animation name, so they are played by its own functions.
    private const string Sit = "stateone", Lie = "statetwo";
    private static readonly TimeSpan LoopTime = TimeSpan.FromSeconds(12);

    /// <summary>Own is false for actions that the pet must not do by itself because they would mislead the player.</summary>
    private static readonly (string Graph, string Label, bool Own)[] Acts =
    [
        ("like520", "Thả tim", true),
        ("bubbles", "Thổi bong bóng", true),
        ("tennis", "Đánh cầu bằng chảo", true),
        ("meow", "Kêu meo meo", true),
        ("music", "Nhảy múa", true),
        ("levelup", "Ăn mừng", true),
        ("bday", "Hát mừng sinh nhật", true),
        ("wanttravel", "Ngắm biển", true),
        ("travelsay", "Mơ đi du lịch", true),
        ("pinch", "Bị véo má", false),
        ("switch_hunger", "Đói bụng", false),
        ("switch_thirsty", "Khát nước", false),
        ("shutdown", "Tạm biệt", false),
    ];

    private static readonly (string Graph, string Label, bool Own)[] Poses =
    [
        ("amusement", "Đung đưa", true),
        ("aside", "Vẫy gọi", true),
        ("meowlook", "Ngó nghiêng", true),
        ("shining", "Tự tin", true),
        ("shy", "Ngại ngùng", true),
        ("self", "Chống cằm", true),
        ("serious", "Khoanh tay", true),
        ("think", "Suy nghĩ", true),
        (Sit, "Ngồi nghỉ", true),
        (Lie, "Nằm nghỉ", true),
        ("squat", "Ngồi xổm", true),
        ("boring", "Buồn chán", true),
        ("yawning", "Ngáp", true),
    ];

    private Main? pet;
    private string offPath = "";
    private bool free;
    private string last = "";

    public override string PluginName => "HanhDong";

    public override void LoadPlugin()
    {
        pet = Host.GetService<Main>();
        offPath = Path.Combine(Host.GetModStorage(PluginName), "off");
        free = !File.Exists(offPath);
        Host.Pet.Tick += () => Host.RunOnUI(ActFreely);
    }

    public override void LoadDIY()
    {
        Host.AddMenuButton(PetMenuType.DIY, Title, "Bật / tắt tự do", ToggleFree);
        foreach (var (title, actions) in new[] { (Title, Acts), (PoseTitle, Poses) })
            foreach (var (graph, label, _) in actions.Where(a => Exists(a.Graph)))
                Host.AddMenuButton(PetMenuType.DIY, title, label, () => Play(graph));
        foreach (var work in Works())
            Host.AddMenuButton(PetMenuType.DIY, WorkTitle, work.NameTrans, () => Play(work.Graph));
    }

    private IEnumerable<GraphHelper.Work> Works()
        => pet?.Core.Graph?.GraphConfig?.Works.Where(w => Exists(w.Graph)).DistinctBy(w => w.Graph) ?? [];

    private bool Exists(string graph) => graph is Sit or Lie || pet?.Core.Graph?.GraphsList.ContainsKey(graph) == true;

    private bool Has(string graph, AnimatType part) => pet!.Core.Graph!.FindGraph(graph, part, pet.Core.Save!.Mode) != null;

    /// <summary>A sick pet has very few animations.</summary>
    private bool CanPlay(string graph)
        => graph is Sit or Lie ? pet!.Core.Save!.Mode != IGameSave.ModeType.Ill : Enum.GetValues<AnimatType>().Any(part => Has(graph, part));

    private void ToggleFree()
    {
        free = !free;
        if (free)
            File.Delete(offPath);
        else
            File.WriteAllText(offPath, "");
        Host.Pet.SayRnd(free ? "Em được tự do rồi, em sẽ làm nhiều trò hơn!" : "Dạ, em sẽ ngoan ngoãn đứng yên hơn.", true);
    }

    /// <summary>Runs every 15 seconds, so the pet does something about every 45 seconds while it stands idle.</summary>
    private void ActFreely()
    {
        if (!free || pet is not { IsIdel: true, DisplayType.Type: GraphType.Default } || Random.Shared.Next(3) != 0)
            return;
        var choices = Acts.Concat(Poses).Where(a => a.Own).Select(a => a.Graph).Concat(Works().Select(w => w.Graph))
            .Where(g => g != last && CanPlay(g)).ToArray();
        if (choices.Length > 0)
            Play(last = choices[Random.Shared.Next(choices.Length)]);
    }

    /// <summary>Start, loop for a while, end. Animations without these parts have a single one.</summary>
    private void Play(string graph)
    {
        if (pet == null)
            return;
        if (!CanPlay(graph))
        {
            Host.Pet.SayRnd("Em đang mệt, chưa diễn được trò này.", true);
            return;
        }
        var until = DateTime.Now + LoopTime;
        pet.CleanState();
        pet.CountNomal = 0;
        if (graph == Sit)
            pet.DisplayToIdel_StateONE();
        else if (graph == Lie)
            pet.DisplayIdel_StateTWO(pet.Core.Graph!.FindName(GraphType.StateTWO)!);
        else if (Has(graph, AnimatType.A_Start))
            pet.Display(graph, AnimatType.A_Start, Loop);
        else if (!Has(graph, AnimatType.B_Loop))
            pet.Display(graph, AnimatType.Single, pet.DisplayToNomal);
        else
            Loop();

        void Loop()
        {
            if (DateTime.Now < until && Has(graph, AnimatType.B_Loop))
                pet.Display(graph, AnimatType.B_Loop, Loop);
            else if (Has(graph, AnimatType.C_End))
                pet.Display(graph, AnimatType.C_End, pet.DisplayToNomal);
            else
                pet.DisplayToNomal();
        }
    }
}
