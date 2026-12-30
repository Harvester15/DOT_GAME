using dot_battle_signal_bus.scripts.Investigation;
using dot_battle_signal_bus.scripts.Systems;
using Godot;

namespace dot_battle_signal_bus.scripts.UI.story;
public partial class LocationHost : Control
{
    [Export]
    public PackedScene LocationScene { get; set; }

    private Control _currentView;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Hide();
    }

    public void ShowLocation(LocationData location)
    {
        if (location == null || LocationScene == null)
        {
            GD.PushError(
                "LocationHost: a location and LocationScene are required.");
            return;
        }

        // Instantiate first so an invalid scene does not remove the old view.
        var nextView = LocationScene.Instantiate<Control>();

        if (GodotObject.IsInstanceValid(_currentView))
        {
            RemoveChild(_currentView);
            _currentView.QueueFree();
        }

        // Locations._Ready() currently reads this value.
        // Set it before AddChild(), which triggers _Ready().
        LocationManager.CurrentLocation = location;

        _currentView = nextView;
        AddChild(_currentView);
        _currentView.SetAnchorsAndOffsetsPreset(
            Control.LayoutPreset.FullRect);

        Show();
    }
}