using dot_battle_signal_bus.scripts.Investigation;
using dot_battle_signal_bus.scripts.Investigation.Services;
using dot_battle_signal_bus.scripts.Systems;
using dot_battle_signal_bus.scripts.UI;
using Godot;
using System;

public partial class Locations : Control
{
    private Panel _journalPanel => GetNode<Panel>("JournalPanel");

    private Control _witnessHeader => GetNode<Control>("VBoxContainer/WitnessHeader");
    private TextureRect _background => GetNode<TextureRect>("VBoxContainer/WitnessHeader/Background");
    private TextureRect _witnessPortrait => GetNode<TextureRect>("VBoxContainer/WitnessHeader/CenterContainer/VBoxContainer/Witness");
    private Label _witnessName => GetNode<Label>("VBoxContainer/WitnessHeader/CenterContainer/VBoxContainer/WitnessName");

    private RichTextLabel _statementLabel => GetNode<RichTextLabel>("VBoxContainer/VBoxContainer/HBoxContainer/WitnessRichTextLabel");
    private LineEdit _responseLineEdit => GetNode<LineEdit>("VBoxContainer/VBoxContainer/ResponseLineEdit");

    private ConversationService _conversationService = new();

    //[Export]
    private NotebookWindow _notebookWindow => GetNode<NotebookWindow>("NotebookWindow");


    // Called when the node enters the scene tree for the first time.
    public override void _Ready()
    {
        if (_witnessName == null || _witnessPortrait == null)
        {
            GD.PushError("Locations: assign the witness name and portrait textures in the Inspector.");
            return;
        }

        var location = LocationManager.CurrentLocation;
        if (location == null)
        {
            GD.PushError("Locations: no CurrentLocation was supplied before opening this scene.");
            return;
        }

        LoadLocation(location);
    }

    // Called every frame. 'delta' is the elapsed time since the previous frame.
    public override void _Process(double delta)
	{
	}

    private void LoadLocation(
    LocationData location)
    {
        _witnessName.Text =
            location.Witness.DisplayName;

        _responseLineEdit.Text =
            location.Description;
        _background.Texture =
            location.Background;
        _witnessPortrait.Texture =
            location.Witness.Portrait;
    }
}
