using Godot;

namespace dot_battle_signal_bus.scripts.Combat.AI
{
    [GlobalClass]
    public partial class AiAgent : Node
    {
        [Export] public string UnitId = "";
        [Export] public AiProfile Profile;
        [Export] public AiProfile AdventureProfile;
        public int AdventureWaypoint { get; set; }

        // Allows an individual Player-team unit to be automated.
        [Export] public bool AiControlled = true;

        public static AiAgent Find(BaseUnit unit)
        {
            foreach (var child in unit.GetChildren())
            {
                if (child is AiAgent agent)
                    return agent;
            }

            return null;
        }
    }
}