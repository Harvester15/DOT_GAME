using Godot;

namespace dot_battle_signal_bus.scripts.Combat.AI
{
    public enum BehaviorType
    {
        Aggressive,
        Escort,
        MoveToObjective,
        Guard,
        Patrol
    }

    [GlobalClass]
    public partial class AiProfile : Resource
    {
        [Export] public BehaviorType BehaviorType = BehaviorType.Aggressive;
        [Export] public string ObjectiveId = "";
        [Export] public string ProtectedUnitId = "";
        [Export] public Vector2I Destination = new(-1, -1);
        [Export] public Godot.Collections.Array<Vector2I> PatrolCells = new();
        [Export(PropertyHint.Range, "1,30,1")] public int StepsPerTurn = 1;
    }
}