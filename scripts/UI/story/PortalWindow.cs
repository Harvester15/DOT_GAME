using dot_battle_signal_bus.scripts;
using dot_battle_signal_bus.scripts.Investigation;
using dot_battle_signal_bus.scripts.Systems;
using dot_battle_signal_bus.scripts.UI.story;
using Godot;
using System;
using System.Linq;
using System.Text.RegularExpressions;

public partial class PortalWindow : Control
{

    private InvestigationParser _parser => StoryManager.Instance.Parser;
    
    private RichTextLabel _knownLocations => GetNode<RichTextLabel>("Panel/KnownLocations");
    private RichTextLabel _description => GetNode<RichTextLabel>("Panel/Description");
    private Label _locationName => GetNode<Label>("Panel/LocationName");
    private TextureRect _locationIcon => GetNode<TextureRect>("Panel/LocationIcon");
    private LocationData _selectedLocation;

    private LineEdit _coordinates => GetNode<LineEdit>("Panel/Coordinates");
    private LineEdit _region => GetNode<LineEdit>("Panel/Region");

    private void OnTravelPressed()
    {
        if (_selectedLocation == null)
        {
            return;
        }
        GetNode<LocationHost>("../LocationHost").ShowLocation(_selectedLocation);
        Hide();
    }

    // Called when the node enters the scene tree for the first time.
    public override void _Ready()
	{
        _knownLocations.MetaClicked += OnLocationSelected;
        _coordinates.TextChanged += OnCoordinatesTextChanged;
        _region.TextChanged += OnRegionTextChanged;
        SignalBus.Instance.PortalToggled += Toggle;

        ShowLocations();
    }

    public override void _ExitTree()
    {
        SignalBus.Instance.PortalToggled -= Toggle;
    }

    // Called every frame. 'delta' is the elapsed time since the previous frame.
    public override void _Process(double delta)
    {
    }

    private void OnLocationSelected(
    Variant meta)
    {
        string id = meta.AsString();

        if (!StoryManager.Instance
            .Locations.TryGetValue(id,
                out var locationId))
        {
            return;
        }

        var location = ResourceLoader.Load<LocationData>(
    $"res://resources/Story/MVP/locations/{locationId.Name}.tres");

        GD.Print($"Selected location: {location.Name}");
        _selectedLocation = location;
        _locationName.Text = location.Name;
        _description.Text = location.MiniDescription;
        _locationIcon.Texture = location.Background;
        _coordinates.Text = location.Coordinates.ToString();
        _region.Text = location.Region;

    }

    private void Toggle()
    {
        this.Visible = !this.Visible;
        ShowLocations();
    }


    private void ShowLocations()
    {
        _knownLocations.Clear();

        foreach (var locationToken in _parser.Locations)
        {
            string id = locationToken.TrimStart('@');

            AppendEntry(id);
        }
    }

    private void ShowDetails()
    {
        _description.Clear();

        string key;
        foreach (var description in _parser.Locations)
        {
            key = CleanStringFromTags(description);
            AppendEntry("@" + key);
        }
    }

    private void AppendEntry(string id)
    {
        if (!StoryManager.Instance
            .Locations.TryGetValue(id,
            out var location))
        {
            return;
        }

        _knownLocations.AppendText(
            $"[url={id}]"
          + $"{location.Name}"
          + "[/url]\n");
    }

    private string CleanStringFromTags(string input)
    {
        return Regex.Replace(input, "[#@!]", "");
    }

    private void OnRegionTextChanged(string text)
    {
        text = text.ToUpper();

        // keep letters only
        text = new string(text.Where(char.IsLetter).ToArray());

        _region.Text = text;

        if (text.Length > 0)
        {
            _coordinates.GrabFocus();
            _coordinates.CaretColumn =
                _coordinates.Text.Length;
        }
    }

    private void OnCoordinatesTextChanged(string text)
    {
        text = new string(text.Where(char.IsDigit).ToArray());

        _coordinates.Text = text;
    }
}
