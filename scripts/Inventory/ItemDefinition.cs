using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Godot;

namespace dot_battle_signal_bus.scripts.Inventory
    {
        public enum EquipmentSlot
        {
            None,
            Weapon,
            Armor,
            Accessory
        }

        [GlobalClass]
        public partial class ItemDefinition : Resource
        {
            [Export] public string ItemId = "";
            [Export] public string DisplayName = "";
            [Export] public Texture2D Icon;

            [Export(PropertyHint.MultilineText)]
            public string Description = "";

            [Export] public EquipmentSlot Slot = EquipmentSlot.None;

            [ExportGroup("Equipped Bonuses")]
            [Export] public int AttackBonus;
            [Export] public int DefenseBonus;
            [Export] public int MoraleBonus;
            [Export] public int LuckBonus;
        }
    }
