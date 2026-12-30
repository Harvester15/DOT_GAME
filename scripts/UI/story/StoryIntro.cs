using dot_battle_signal_bus.scripts;
using dot_battle_signal_bus.scripts.Investigation;
using dot_battle_signal_bus.scripts.Systems;
using dot_battle_signal_bus.scripts.UI.story;
using Godot;
using System;

public partial class StoryIntro : Control
{

    [Export]
    public Godot.Collections.Array<StoryPageData> Pages
    { get; set; } = new();

    
    private int _pageIndex;

    private void ShowPage(int index)
    {
        if (Pages == null ||
            index < 0 ||
            index >= Pages.Count)
            return;

        _pageIndex = index;

        var page = Pages[index];

        GetNode<TextureRect>("BackGround").Texture =
            page.Background;

        GetNode<TextureRect>("Portrait").Texture =
            page.Portrait;

        GetNode<RichTextLabel>(
            "StoryPanel/RichTextLabel").Text =
            page.Text;

        if (page.DisplayAlert)
        {
            GetNode<Label>("NotificationLabel").Text =
                page.AlertText;
            GetNode<Label>("NotificationLabel").Visible = true;
        }
        else
        {
            GetNode<Label>("NotificationLabel").Visible = false;
        }
    }

    private void OnNextPressed()
    {
        if (_pageIndex + 1 < Pages.Count)
        {
            ShowPage(_pageIndex + 1);
        }
        else
        {
            FinishIntroduction();
        }
    }

    private void OnBackPressed()
    {
        if (_pageIndex - 1 >= 0)
        {
            ShowPage(_pageIndex - 1);
        }
       
    }

    private void FinishIntroduction()
    {
        var parser = StoryManager.Instance.Parser;


        AddClueToNotebook("taieem");
        AddClueToNotebook("coqauvin");
        AddClueToNotebook("maitheen");
        AddClueToNotebook("@kitchen", ClueKind.Coord);
        //parser.Learn("taieem");
        //parser.Learn("coqauvin");
        //parser.Learn("maitheen");
        //parser.Learn("@kitchen");

        //GetTree().ChangeSceneToFile("res://scenes/ArchiveOfEchoes.tscn");
    }

    private void AddClueToNotebook(string clue, ClueKind kind = ClueKind.Statement)
    {
        ClueEntry clueToSave = new ClueEntry() {
            ClueId = clue,
            DisplayText = clue,
            Kind = kind,
            Topics = new string[] { clue }
        };
        StoryManager.Instance.RegisterClue(clueToSave);
    }

    // Called when the node enters the scene tree for the first time.
    public override void _Ready()
	{
        SignalBus.Instance.ShowIntro += OnShowIntro;
        ShowPage(0);
    }

    private void OnShowIntro()
    {
        this.Visible = !this.Visible;
    }

    // Called every frame. 'delta' is the elapsed time since the previous frame.
    public override void _Process(double delta)
	{
	}
}
