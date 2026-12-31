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
        private MenuButton _healTargets;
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
            _healTargets = new MenuButton { Text = "Choose ally", Visible = false };
            row.AddChild(_healTargets);
            row.MoveChild(_healTargets, _castBtn.GetIndex());
            _healTargets.GetPopup().IdPressed += OnHealTarget;
            _spells.ItemSelected += _ => UpdateSummary(_system?.ActivePlayerUnit);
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

        private void UpdateSummary(BaseUnit unit)
        {
            _summary.Text = unit != null
                ? $"{HommField.DisplayName(unit)} · HP {unit.CurrentHealth}/{unit.MaxHealth}{HommField.Supplies(unit, _system)}\n" +
                  $"DMG {HommField.DamageRange(unit, _system)} · Move {unit.MovementRange} · Initiative {unit.Initiative}"
                : "";
        }

        private void Refresh()
        {
            var unit = _system?.ActivePlayerUnit;
            bool active = unit != null;
            UpdateSummary(unit);
            bool targeting = _system?.Targeting != null;
            _defendBtn.Disabled = _waitBtn.Disabled = !active || targeting;
            if (!targeting && !active) _spells.Clear();
            if (!targeting && active)
            {
                int previous = _spells.Selected >= 0 ? _spells.GetSelectedId() : -1;
                _spells.Clear();
                var book = unit.Data?.KnownSpells;
                for (int i = 0; i < (book?.Count ?? 0); i++)
                {
                    var spell = book[i];
                    if (spell == null) continue;
                    _spells.AddItem($"{spell.DisplayName} · {spell.ManaCost} MP", i);
                    _spells.SetItemTooltip(_spells.ItemCount - 1, spell.Description);
                    _spells.SetItemDisabled(_spells.ItemCount - 1, !_system.CanAfford(unit, spell));
                }
                int index = previous >= 0 ? _spells.GetItemIndex(previous) : -1;
                if (index < 0 || _spells.IsItemDisabled(index))
                    index = Enumerable.Range(0, _spells.ItemCount).FirstOrDefault(i => !_spells.IsItemDisabled(i), -1);
                _spells.Select(index);
            }
            bool healing = _system?.Targeting?.IsHeal == true;
            _spells.Visible = !healing && _spells.ItemCount > 0;
            _spells.Disabled = targeting;
            _castBtn.Disabled = !active || (!targeting && _spells.Selected < 0);
            _castBtn.Text = targeting ? "Cancel (Esc)" : "Cast";
            _healTargets.Visible = healing;
            var menu = _healTargets.GetPopup();
            menu.Hide();
            menu.Clear();
            if (!healing) return;

            foreach (var (ally, cell) in _system.Positions)
            {
                if (_system.ActionAt(cell)?.Spell != _system.Targeting) continue;
                var name = ally == unit ? "Self" : HommField.DisplayName(ally);
                menu.AddItem($"{name} · {ally.CurrentHealth}/{ally.MaxHealth} HP · {cell}", cell.Y * _system.Grid.Columns + cell.X);
            }
            _summary.Text = $"{_system.Targeting.DisplayName}{HommField.Supplies(unit, _system)}\nClick a green hex or choose an ally.";
        }

        private void OnHealTarget(long id)
        {
            if (_system?.Targeting?.IsHeal != true) return;
            int columns = _system.Grid.Columns;
            var action = _system.ActionAt(new Vector2I((int)id % columns, (int)id / columns));
            if (action?.Spell == _system.Targeting) _system.SubmitPlayerAction(action.Value);
        }

        private void OnCast()
        {
            if (_system?.Targeting != null)
                _system.CancelTargeting();
            else if (_system != null && _spells.Selected >= 0)
            {
                var spell = _system.ActivePlayerUnit.Data.KnownSpells[_spells.GetSelectedId()];
                _system.BeginCastTargeting(spell);
                if (_system.Targeting != null && !_system.Positions.Values.Any(cell => _system.ActionAt(cell)?.Spell == spell))
                {
                    _system.CancelTargeting();
                    _summary.Text = spell.IsHeal ? $"No injured ally within {spell.Range} hexes.\nChoose another action."
                        : $"No valid target within {spell.Range} hexes.\nChoose another action.";
                }
            }
        }
    }
}
