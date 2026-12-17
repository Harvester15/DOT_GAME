using Godot;

namespace dot_battle_signal_bus.scripts.Combat.AI
{
    public enum BehaviorType
    {
        Aggressive,
        Escort,
        MoveToObjective
    }

    [GlobalClass]
    public partial class AiProfile : Resource
    {
        [Export] public BehaviorType BehaviorType = BehaviorType.Aggressive;
        [Export] public string ObjectiveId = "";
        [Export] public string ProtectedUnitId = "";
    }
}