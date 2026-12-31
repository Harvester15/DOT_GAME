using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Godot;

namespace dot_battle_signal_bus.scripts.Combat.Logic
{
        public enum HommActionType { Move, Attack, Defend, Wait, Cast }

        [Flags]
        public enum HommSpells { None = 0, MagicArrow = 1, Heal = 2 }

        public sealed record HommSpell(HommSpells Id, string Name, int Range, int Power, bool IsHeal)
        {
            public static readonly HommSpell MagicArrow = new(HommSpells.MagicArrow, "Magic Arrow", 5, 8, false);
            public static readonly HommSpell Heal = new(HommSpells.Heal, "Heal", 3, 6, true);
            public static readonly IReadOnlyList<HommSpell> All = Array.AsReadOnly(new[] { MagicArrow, Heal });

            public bool CanTarget(bool ally, int distance, int hp, int maxHp) =>
                hp > 0 && distance <= Range && (IsHeal ? ally && hp < maxHp : !ally);
        }

        /// <summary>A single resolved decision for a unit's turn.</summary>
        public readonly struct HommAction
        {
            public HommActionType Type { get; }
            public Vector2I TargetCell { get; }
            public BaseUnit TargetUnit { get; }
            public HommSpell Spell { get; }

            private HommAction(HommActionType type, Vector2I cell, BaseUnit unit, HommSpell spell = null)
            {
                Type = type; TargetCell = cell; TargetUnit = unit; Spell = spell;
            }

            public static HommAction Move(Vector2I cell) => new(HommActionType.Move, cell, null);
            public static HommAction Attack(BaseUnit target) => new(HommActionType.Attack, Vector2I.Zero, target);
            public static HommAction Cast(BaseUnit target, HommSpell spell) => new(HommActionType.Cast, Vector2I.Zero, target, spell);
            public static HommAction Defend() => new(HommActionType.Defend, Vector2I.Zero, null);
            public static HommAction Wait() => new(HommActionType.Wait, Vector2I.Zero, null);
        }
}
