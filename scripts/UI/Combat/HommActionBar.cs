using dot_battle_signal_bus.scripts.Combat;
using dot_battle_signal_bus.scripts.Combat.Systems;
using dot_battle_signal_bus.scripts.Combat.Logic;
using Godot;
using System.Linq;

namespace dot_battle_signal_bus.scripts.UI
{


    /// <summary>
    /// Button bar for HOMM combat. Add as "HommActionBar" (Control) under the Homm node,
    /// with four TextureButton/Button children named below.
    /// Enabled only during the active player unit's turn.
    /// </summary>
    public partial class HommActionBar : Control
    {

        private HommCombatSystem _system;
        private OptionButton _spells;
        private Label _summary;

        // Assign these in the editor (Button or TextureButton both work).
        private BaseButton _defendBtn => GetNode<BaseButton>("HBoxContainer/DefendBtn");
        private BaseButton _waitBtn => GetNode<BaseButton>("HBoxContainer/WaitBtn");
        private Button _castBtn => GetNode<Button>("HBoxContainer/CastBtn");

        public override void _Ready()
        {

            _spells = new OptionButton();
            var row = GetNode<HBoxContainer>("HBoxContainer");
            _summary = new Label
            {
                CustomMinimumSize = new Vector2(320, 0), ClipText = true,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = MouseFilterEnum.Stop,
                TooltipText = "Damage is shown before defense. Right-click any unit for details."
            };
            _summary.AddThemeFontSizeOverride("font_size", 14);
            _summary.AddThemeColorOverride("font_color", new Color("ffe4a6"));
            row.AddChild(_summary);
            row.MoveChild(_summary, 0);
            row.AddChild(_spells);
            row.MoveChild(_spells, _castBtn.GetIndex());
            _defendBtn.Pressed += () => _system?.SubmitPlayerAction(HommAction.Defend());
            _waitBtn.Pressed += () => _system?.SubmitPlayerAction(HommAction.Wait());
            _castBtn.Pressed += OnCast;
            Refresh();
        }

        public override void _ExitTree()
        {
            if (_system != null) _system.InputChanged -= Refresh;
        }

        public void Bind(HommCombatSystem system)
        {
            if (_system != null) _system.InputChanged -= Refresh;
            _system = system;
            if (_system != null) _system.InputChanged += Refresh;
            Refresh();
        }

        private void Refresh()
        {
            var unit = _system?.ActivePlayerUnit;
            bool active = unit != null;
            _summary.Text = active
                ? $"{HommField.DisplayName(unit)}   ·   HP {unit.CurrentHealth}/{unit.MaxHealth}\n" +
                  $"DMG {HommField.DamageRange(unit)}   ·   Move {unit.MovementRange}   ·   Initiative {unit.Initiative}"
                : "";
            bool targeting = _system?.Targeting != null;
            _defendBtn.Disabled = _waitBtn.Disabled = !active || targeting;
            if (!targeting)
            {
                _spells.Clear();
                if (active)
                    foreach (var spell in HommSpell.All.Where(_system.Knows))
                        _spells.AddItem(spell.Name, (int)spell.Id);
            }
            _spells.Visible = _spells.ItemCount > 0;
            _spells.Disabled = targeting;
            _castBtn.Disabled = !active || !_spells.Visible;
            _castBtn.Text = targeting ? "Cancel (Esc)" : "Cast";
        }

        private void OnCast()
        {
            if (_system?.Targeting != null)
                _system.CancelTargeting();
            else if (_spells.Selected >= 0)
                _system?.BeginCastTargeting(HommSpell.All.First(s => (int)s.Id == _spells.GetSelectedId()));
        }
    }
}
