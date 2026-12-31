using Godot;

namespace dot_battle_signal_bus.scripts.Combat.Logic
{
    public enum SpellEffect { Damage, Heal, Buff, Curse }
    public enum SpellStat { Attack, Defense }

    [GlobalClass]
    public partial class HommSpell : Resource
    {
        [Export] public string DisplayName = "Spell";
        [Export] public SpellEffect Effect;
        [Export(PropertyHint.Range, "1,100,1")] public int ManaCost = 2;
        [Export(PropertyHint.Range, "1,100,1")] public int Power = 5;
        [Export(PropertyHint.Range, "0,30,1")] public int Range = 3;
        [Export(PropertyHint.Range, "0,10,1")] public int Radius;
        [ExportGroup("Buff or curse")]
        [Export] public SpellStat Stat;
        [Export(PropertyHint.Range, "1,20,1")] public int Duration = 2;

        public bool IsHeal => Effect == SpellEffect.Heal;
        public bool Friendly => IsHeal || Effect == SpellEffect.Buff;
        public bool Affects(bool ally, int hp, int maxHp) => hp > 0 && ally == Friendly && (!IsHeal || hp < maxHp);
        public string Description => $"{DisplayName} · {ManaCost} MP · range {Range}" +
            (Radius > 0 ? $" · radius {Radius}" : "") + " · " + (Effect switch
            {
                SpellEffect.Damage => $"{Power} damage",
                SpellEffect.Heal => $"restore {Power} HP",
                _ => $"{(Friendly ? "+" : "-")}{Power} {Stat} for {Duration} turns"
            });
    }
}
