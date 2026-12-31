using dot_battle_signal_bus.scripts.Combat;
using dot_battle_signal_bus.scripts.Combat.Logic;
using Godot;

namespace dot_battle_signal_bus.scripts.Actors.Units
{

    /// <summary>
    /// All the data that defines a unit, such as stats, name, portrait, etc. This is a Resource so it can be easily created and edited in the Godot editor, and then assigned to units in the game.
    /// </summary>


    [GlobalClass]
    public partial class UnitData : Resource
    {
        [Export] public string UnitName;
        [Export] public Texture2D Portrait;
        [Export] public Texture2D AttackIcon;
        // [Export] public Texture2D JrpgSprite;
        [Export] public NodePath ShieldIcon;

        [Export] public Damage Dmg;
        [Export] public UnitRace UnitRace;


        [ExportGroup("Base Sprites")]
        [Export] public Texture2D DefaultPortrait;
        [Export] public Texture2D JrpgSprite;
        [Export] public Texture2D HommSprite;   // side-view battle sprite for HOMM combat

        [ExportGroup("Faction Skin Overrides")]
        [Export] public Texture2D PlayerSkinOverride;
        [Export] public Texture2D EnemySkinOverride;
        [Export] public string UnitId;   // e.g. "goblin_grunt" — stable key for saves & factory lookup

        [ExportGroup("HoMM")]
        [Export(PropertyHint.Range, "1,4,1")] public int HommAttackRange = 1;
        [Export(PropertyHint.Range, "0,999,1")] public int MaxMana;
        [Export(PropertyHint.Range, "0,999,1")] public int MaxAmmo;
        [Export] public Godot.Collections.Array<HommSpell> KnownSpells = new();
    }

}
