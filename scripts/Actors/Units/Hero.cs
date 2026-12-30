using Godot;

namespace dot_battle_signal_bus.scripts.Actors.Units
{
    public partial class Hero : BaseUnit
    {
        [Export] public int Morale = 0;
        [Export] public int Luck = 0;
        [Export] public int CommandRange = 6;

        // Legacy identifiers retained for existing content.
        // They are not automatically converted into inventory items.
        [Export] public Godot.Collections.Array<string> ArtifactIds = new();

        public override bool CanCarryItems => true;

        // These do not modify BaseUnit's base stats.
        public int EquippedAttack => Attack + Inventory.AttackBonus;
        public int EquippedDefense => Defense + Inventory.DefenseBonus;
        public int EquippedMorale => Morale + Inventory.MoraleBonus;
        public int EquippedLuck => Luck + Inventory.LuckBonus;

        public override void _Ready()
        {
            base._Ready();

            // Ensure starting inventory is initialized.
            _ = Inventory;
        }
    }
}