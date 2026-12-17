using dot_battle_signal_bus.scripts.Inventory;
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

        [ExportGroup("Inventory")]
        [Export(PropertyHint.Range, "1,100,1")]
        public int InventoryCapacity = 16;

        [Export]
        public Godot.Collections.Array<ItemDefinition> StartingItems = new();

        private HeroInventory _inventory;

        public HeroInventory Inventory
        {
            get
            {
                if (_inventory == null)
                {
                    _inventory = new HeroInventory(InventoryCapacity);

                    foreach (var item in StartingItems)
                    {
                        if (!_inventory.TryAdd(item))
                            GD.PushWarning($"Hero '{Name}': could not add a starting item.");
                    }
                }

                return _inventory;
            }
        }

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