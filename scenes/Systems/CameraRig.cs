using Godot;
using System;
using dot_battle_signal_bus.scripts.Systems;

public partial class CameraRig : Node2D
{
    private Camera2D _camera;

    public override void _Ready()
    {
        _camera = GetNode<Camera2D>("Camera2D");
        GetNode<CameraManager>("/root/CameraManager").BindCamera(_camera);
    }

    public override void _ExitTree()
    {
        GetNodeOrNull<CameraManager>("/root/CameraManager")?.UnbindCamera(_camera);
    }
}
