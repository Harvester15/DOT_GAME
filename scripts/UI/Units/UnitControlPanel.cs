using dot_battle_signal_bus.scripts;
using dot_battle_signal_bus.scripts.Combat;
using dot_battle_signal_bus.scripts.Systems;
using dot_battle_signal_bus.scripts.Utils;
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class UnitControlPanel : Panel
{
    private GridManager _gridManager => GetNode<GridManager>("/root/Main/GameWorld/Map");
    private List<BaseUnit> _playerUnits = new List<BaseUnit>();
    private int _currentUnitIndex = -1;
    private BaseUnit _selected;
    private readonly PopupMenu _mergeMenu = new();
    private readonly List<BaseUnit> _neighbors = new();
    private ArmyStack _selectedStack;
    private ConfirmationDialog _splitDialog;
    private bool? _visibleBeforeBattle;
    private UnitMovement Movement => GetNode<UnitMovement>("/root/UnitMovement");

    private TextureButton _groupUnitsBtn => GetNode<TextureButton>("HBoxContainer/GridContainer/GroupUnitsBtn");
    private TextureButton _ungroupUnitsBtn => GetNode<TextureButton>("HBoxContainer/GridContainer/UnGroupUnitsBtn");


    public override void _Ready()
    {
        GD.Print("getting player units for unit control panel");
        GetPlayerUnits();
        _ungroupUnitsBtn.Visible = false;
        _groupUnitsBtn.Hide();
        AddChild(_mergeMenu);
        _mergeMenu.IdPressed += id =>
        {
            if (id >= 0 && id < _neighbors.Count) Merge(_neighbors[(int)id]);
        };
        SignalBus.Instance.UnitSelected += OnSelected;
        SignalBus.Instance.UnitDeselected += OnDeselected;

        SignalBus.Instance.UnitAttacked += OnUnitAttacked;
        SignalBus.Instance.CombatEnded += OnCombatEnded;
        SignalBus.Instance.BattleReportClosed += RestoreControls;
        SignalBus.Instance.UnitDied += OnUnitDied;
        SignalBus.Instance.UnitMoved += OnMoved;
    }

    public override void _ExitTree()
    {
        SignalBus.Instance.UnitSelected -= OnSelected;
        SignalBus.Instance.UnitDeselected -= OnDeselected;
        SignalBus.Instance.UnitAttacked -= OnUnitAttacked;
        SignalBus.Instance.CombatEnded -= OnCombatEnded;
        SignalBus.Instance.BattleReportClosed -= RestoreControls;
        SignalBus.Instance.UnitDied -= OnUnitDied;
        SignalBus.Instance.UnitMoved -= OnMoved;
    }

    private void OnSelected(BaseUnit unit)
    {
        if (_selectedStack != unit) _splitDialog?.Hide();
        _selected = unit;
        _mergeMenu.Hide();
        RefreshMerge();
        _selectedStack = unit as ArmyStack;
        _ungroupUnitsBtn.Visible = _selectedStack is { UnitTeam: BaseUnit.Team.Player, Units.Count: > 1 };
    }

    private void OnDeselected() => OnSelected(null);

    private void OnCombatEnded(CombatResult combatResult)
    {
        if (!Movement.BattleInputBlocked) RestoreControls();
    }

    private void RestoreControls()
    {
        if (_visibleBeforeBattle is not bool visible) return;
        _visibleBeforeBattle = null;
        Visible = visible;
    }

    private void OnUnitAttacked(BaseUnit attacker, BaseUnit target)
    {
        _visibleBeforeBattle ??= Visible;
        _splitDialog?.Hide();
        Visible = false;
    }

    private void GetPlayerUnits()
    {
        _playerUnits.Clear();

        var occupied = _gridManager.GetOccupiedCells();
        _playerUnits.AddRange(occupied.Keys.OfType<BaseUnit>().Where(u => u.UnitTeam == BaseUnit.Team.Player));
        GD.Print($"Found {_playerUnits.Count} player unit(s) on the map.");
    }

    private void _on_next_unit_btn_pressed()
    {
        GetPlayerUnits();
        if (_playerUnits.Count < 0)
        {
            GD.Print("No current unit selected, cannot move to next unit.");
            return;
        }

        GD.Print("Next Unit button pressed");
        if (_playerUnits.Count > 0)
        {
            GD.Print($"Current unit index before increment: {_currentUnitIndex}");
            _currentUnitIndex = (_currentUnitIndex + 1) % _playerUnits.Count;
            CameraManager.Instance.FocusOnUnit(_playerUnits[_currentUnitIndex]);
            SignalBus.Instance.EmitSignal(nameof(SignalBus.UnitSelected), _playerUnits[_currentUnitIndex]);
            SignalBus.Instance.EmitSignal(nameof(SignalBus.NextUnitClicked), _playerUnits[_currentUnitIndex]);
        }

        // Emit a signal to move to the next unit in the turn order
        //SignalBus.Instance.EmitSignal(nameof(SignalBus.NextUnitInTurnOrder));
    }

    private void _on_group_units_btn_pressed()
    {
        if (Movement.IsMoving || Movement.BattleInputBlocked) return;
        _neighbors.Clear();
        _neighbors.AddRange(_gridManager.OccupiedCells.Keys.OfType<BaseUnit>().Where(CanMerge));
        if (_neighbors.Count == 0) { RefreshMerge(); return; }
        if (_neighbors.Count == 1) { Merge(_neighbors[0]); return; }
        _mergeMenu.Clear();
        for (int i = 0; i < _neighbors.Count; i++)
        {
            var neighbor = _neighbors[i];
            var label = neighbor is ArmyStack army ? $"Army ({army.Units.Count})" : neighbor.UnitName;
            _mergeMenu.AddItem($"Merge with {label} at {_gridManager.OccupiedCells[neighbor]}", i);
        }
        _mergeMenu.Position = (Vector2I)GetViewport().GetMousePosition();
        _mergeMenu.Popup();
    }

    private bool CanMerge(BaseUnit other)
    {
        var cells = _gridManager.OccupiedCells;
        if (!IsInstanceValid(_selected) || !IsInstanceValid(other) || _selected == other ||
            _selected.UnitTeam != BaseUnit.Team.Player || other.UnitTeam != _selected.UnitTeam ||
            _selected.IsGrouped || other.IsGrouped || !cells.TryGetValue(_selected, out var from) ||
            !cells.TryGetValue(other, out var to)) return false;
        var delta = (from - to).Abs();
        return Mathf.Max(delta.X, delta.Y) == 1;
    }

    private void Merge(BaseUnit other)
    {
        if (Movement.IsMoving || Movement.BattleInputBlocked || !CanMerge(other)) return;
        var selected = _selected;
        var stack = selected as ArmyStack ?? other as ArmyStack;
        if (stack != null)
        {
            var source = stack == selected ? other : selected;
            stack.GridPosition = _gridManager.OccupiedCells[stack];
            _gridManager.UnregisterUnitFromCell(source);
            stack.AddUnit(source);
        }
        else
        {
            var cell = _gridManager.OccupiedCells[selected];
            _gridManager.UnregisterUnitFromCell(selected);
            _gridManager.UnregisterUnitFromCell(other);
            stack = new ArmyStack { GridPosition = cell };
            stack.CreateUnit(selected, other);
            _gridManager.RegisterUnitOnCell(cell, stack);
        }
        SignalBus.Instance.EmitSignal(SignalBus.SignalName.UnitsGrouped, stack);
        SignalBus.Instance.EmitSignal(SignalBus.SignalName.UnitSelected, stack);
    }

    public void _on_ungroup_units_btn_pressed()
    {
        var stack = _selectedStack;
        if (_splitDialog != null || !IsInstanceValid(stack) || Movement.IsMoving || Movement.BattleInputBlocked ||
            !_gridManager.OccupiedCells.TryGetValue(stack, out var origin)) return;

        var dialog = new ConfirmationDialog { Title = "Split army", OkButtonText = "Move out", Exclusive = true };
        _splitDialog = dialog;
        AddChild(dialog);
        dialog.VisibilityChanged += () =>
        {
            if (dialog.Visible) return;
            _splitDialog = null;
            dialog.QueueFree();
        };

        var layout = new VBoxContainer { CustomMinimumSize = new Vector2(360, 0) };
        dialog.AddChild(layout);
        layout.AddChild(new Label { Text = "Check the units that will move away together." });
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(0, 200), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        layout.AddChild(scroll);
        var roster = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        scroll.AddChild(roster);
        var picked = new HashSet<BaseUnit>();
        var directions = new OptionButton();
        var destinations = new List<Vector2I>();
        foreach (var (name, offset) in new (string, Vector2I)[]
        {
            ("North", Vector2I.Up), ("North-east", new(1, -1)), ("East", Vector2I.Right), ("South-east", new(1, 1)),
            ("South", Vector2I.Down), ("South-west", new(-1, 1)), ("West", Vector2I.Left), ("North-west", new(-1, -1))
        })
        {
            var cell = origin + offset;
            if (!stack.CanDepartTo(_gridManager, cell)) continue;
            directions.AddItem($"{name}  {cell}");
            destinations.Add(cell);
        }
        layout.AddChild(new Label { Text = "Destination · 1 movement point per departing unit" });
        layout.AddChild(directions);
        var summary = new Label();
        layout.AddChild(summary);

        void Refresh()
        {
            int staying = stack.Units.Count - picked.Count;
            summary.Text = destinations.Count == 0 ? "No free neighboring tile."
                : $"Moving: {picked.Count}    Staying: {staying}    (leave at least one)";
            dialog.GetOkButton().Disabled = destinations.Count == 0 || picked.Count == 0 || staying < 1;
        }

        foreach (var member in stack.Units)
        {
            var row = new HBoxContainer();
            roster.AddChild(row);
            row.AddChild(new TextureRect
            {
                Texture = member.Portrait.Texture, CustomMinimumSize = new Vector2(32, 32),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
            });
            var choice = new CheckBox
            {
                Text = $"{member.UnitName} ({member.Name}) · {member.CurrentHealth} HP · {member.MovementsLeft} MP",
                Disabled = member.MovementsLeft <= 0,
                SizeFlagsHorizontal = SizeFlags.ExpandFill
            };
            choice.Toggled += chosen =>
            {
                if (chosen) picked.Add(member);
                else picked.Remove(member);
                Refresh();
            };
            row.AddChild(choice);
        }
        dialog.Confirmed += () =>
        {
            if (_selectedStack != stack || !IsInstanceValid(stack) || Movement.IsMoving || Movement.BattleInputBlocked ||
                directions.Selected < 0 || directions.Selected >= destinations.Count) return;
            var departing = stack.Split(_gridManager, picked, destinations[directions.Selected]);
            if (departing == null) return;
            _groupUnitsBtn.Hide();
            SignalBus.Instance.EmitSignal(SignalBus.SignalName.UnitDeselected);
            SignalBus.Instance.EmitSignal(SignalBus.SignalName.UnitSelected, departing);
        };
        Refresh();
        dialog.PopupCentered();

    }

    public void _on_end_turn_btn_pressed()
    {
        if (Movement.IsMoving || TurnManager.Instance.CurrentState != TurnManager.GameState.PlayerTurn) return;
        GD.Print("End Turn button pressed");
        // Emit a signal to end the player's turn
        SignalBus.Instance.EmitSignal("UnitDeselected");
        TurnManager.Instance.EndTurn();
    }

    private void RefreshMerge()
    {
        _groupUnitsBtn.Visible = _gridManager.OccupiedCells.Keys.OfType<BaseUnit>().Any(CanMerge);
    }

    private void OnMoved(BaseUnit unit, int movement)
    {
        // Map occupancy is committed after the final UnitMoved callback.
        Callable.From(RefreshMerge).CallDeferred();
    }

    public void OnUnitDied(BaseUnit baseUnit)
    {
        if (baseUnit == _selectedStack || _selectedStack?.Units.Contains(baseUnit) == true) _splitDialog?.Hide();
        GD.Print("in unitcontrolpanel - unit died");
        _playerUnits.Remove(baseUnit);
    }
}
