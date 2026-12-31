using dot_battle_signal_bus.scripts;
using dot_battle_signal_bus.scripts.Combat;
using dot_battle_signal_bus.scripts.Combat.Systems;
using dot_battle_signal_bus.scripts.Systems;
using dot_battle_signal_bus.scripts.UI;
using Godot;
using Godot.Collections;
using System;
using System.Collections.Generic;

public partial class CombatPanel : Panel
{
    private CombatManager _combatManager => GetNode<CombatManager>("/root/Main/GameWorld/Managers/CombatManager");
    private RichTextLabel _combatLabel => GetNode<RichTextLabel>("Homam/CombatLabel");
    private Label _critHitLabel => GetNode<Label>("Homam/CritialHitRect");
    private GridContainer _attackerGrid => GetNode<GridContainer>("Homam/AttackGridContainer");
    private GridContainer _defenderGrid => GetNode<GridContainer>("Homam/DefendGridContainer");
    private TextureRect _critHitRect => GetNode<TextureRect>("Homam/CritialHitRect");

    private Node2D _homam => GetNode<Node2D>("Homam");
    private Node2D _darkest => GetNode<Node2D>("Darkest");

    private OptionButton _combatModeSelector => GetNode<OptionButton>("CombatModeSelector");

    private System.Collections.Generic.Dictionary<string, Texture2D> _iconKeys = new System.Collections.Generic.Dictionary<string, Texture2D>();
    private BaseUnit _attacker;
    private BaseUnit _defender;
    private readonly System.Collections.Generic.Dictionary<CanvasItem, bool> _mapVisibility = new();
    private SelectionManager _selection;
    private UnitMovement _movement;
    private Node _mapCamera;
    private bool _selectionEnabled, _selectionInput, _cameraInput, _movementBlocked;
    private Rect2 _mapPanelRect;
    private MouseFilterEnum _mapMouseFilter;

    private void OpenHomm()
    {
        _mapPanelRect = GetRect();
        _mapMouseFilter = MouseFilter;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        foreach (var name in new[] { "MiniMapPanel", "TopBar", "TurnPanel", "UnitControlPanel", "UnitInfo", "MovementRangeVisualizer" })
        {
            var item = GetNode<CanvasItem>("../" + name);
            _mapVisibility[item] = item.Visible;
            item.Hide();
        }

        _selection = GameManager.Instance.Selection;
        _selectionEnabled = _selection.IsEnabled;
        _selectionInput = _selection.IsProcessingUnhandledInput();
        _selection.SetProcessUnhandledInput(false);
        _movement = GetNode<UnitMovement>("/root/UnitMovement");
        _movementBlocked = _movement.BattleInputBlocked;
        _movement.BattleInputBlocked = true;
        _mapCamera = GetNode("/root/CameraManager");
        _cameraInput = _mapCamera.IsProcessingInput();
        _mapCamera.SetProcessInput(false);
    }

    private void CloseHomm()
    {
        if (_mapVisibility.Count == 0) return;
        foreach (var (item, visible) in _mapVisibility)
            if (IsInstanceValid(item)) item.Visible = visible;
        _mapVisibility.Clear();
        if (IsInstanceValid(_selection))
        {
            _selection.SetEnabled(_selectionEnabled);
            _selection.SetProcessUnhandledInput(_selectionInput);
        }
        if (IsInstanceValid(_movement)) _movement.BattleInputBlocked = _movementBlocked;
        if (IsInstanceValid(_mapCamera)) _mapCamera.SetProcessInput(_cameraInput);
        SetAnchorsPreset(LayoutPreset.TopLeft);
        Position = _mapPanelRect.Position;
        Size = _mapPanelRect.Size;
        MouseFilter = _mapMouseFilter;
    }

    public override void _ExitTree() => CloseHomm();

    public override void _Ready()
    {
        Visible = false; // Hide the combat panel by default
        // Connect to global signals
        SignalBus.Instance.UnitAttacked += OnUnitAttacked;
        //SignalBus.Instance.CombatModeSelected += OnCombatMode;
        //SignalBus.Instance.CombatModeSelected += OnCombatStarted;
        SignalBus.Instance.CombatEnded += OnCombatEnded;
        SignalBus.Instance.CriticalHit += OnCriticalHit;
        SignalBus.Instance.CombatLog += OnCombatLog;
        SignalBus.Instance.UnitDied += OnUnitDied;
        SignalBus.Instance.BattleReportClosed += OnBattleReportClosed;
        _combatLabel.BbcodeEnabled = true;
        _combatLabel.Text = "Starting combat";
    }

    private void OnUnitDied(BaseUnit unit)
    {
        GD.Print($"CombatPanel received UnitDied signal: {unit.Name}");
        foreach (CombatSlot slot in _attackerGrid.GetChildren())
        {
            if (slot.Name == unit.Name)
            {
                slot.Portrait.Visible = false;
                _attackerGrid.RemoveChild(slot);
                return;
            }
        }
        foreach (CombatSlot slot in _defenderGrid.GetChildren())
        {
            if (slot.Name == unit.Name)
            {
                slot.Portrait.Visible = false;
                _defenderGrid.RemoveChild(slot);
                return;
            }
        }
    }

    private void OnCombatLog(string combatReport, CombatSlot attacker, CombatSlot defender)
    {
        // UpdateIconKeys(attacker);
        // UpdateIconKeys(defender);

        GD.Print($"CombatPanel received CombatLog signal: {combatReport}");
        _combatLabel.AppendText(combatReport);
        _combatLabel.ScrollToLine(_combatLabel.GetLineCount());

    }

    private void UpdateIconKeys(CombatSlot unit)
    {
        var key = unit.UnitName + "_icon";
        var texture = unit.Portrait.Texture;
        GD.Print($"Updating icon keys for unit: {unit.UnitName}, key: {key}");
        if (!_iconKeys.ContainsKey(key))
        {
            _iconKeys.Add(key, texture);
            _combatLabel.AddImage(texture, 24, 24, new Color(1, 1, 1), InlineAlignment.Center, new Rect2(), key);
            _combatLabel.AppendText($"adding unit:  [img={key}]  after image");
        }

    }

    private void OnCriticalHit(BaseUnit attacker, BaseUnit target, int damage)
    {
        _critHitRect.Visible = true;
        Tween tween = GetTree().CreateTween();
        tween.TweenProperty(_critHitRect, "modulate:a", 1.0f, 1.0f).SetEase(Tween.EaseType.InOut);
        _critHitRect.Visible = false;
    }

    private void OnCombatEnded(CombatResult combatResult)
    {
        if (GetNodeOrNull<BattleReport>("/root/Main/BattleReport") == null)
        {
            GD.Print($"CombatPanel received CombatEnded signal: {combatResult}");
            var reportScene = GD.Load<PackedScene>("res://scenes/UI/battle_report.tscn");
            var reportInstance = reportScene.Instantiate<BattleReport>();
            reportInstance.Name = "BattleReport";            // so the guard can find it next time
            GetTree().CurrentScene.AddChild(reportInstance);
            reportInstance.Display(combatResult);
        }
    }

    public void OnBattleReportClosed()
    {
        CloseHomm();

        _combatLabel.Clear();
        ClearGrids();
        Visible = false;
    }
    private void ClearGrids()
    {
        GD.Print("clearing grids in COMBATPANEL");

        var children = _attackerGrid.GetChildren();

        foreach (var child in children)
        { _attackerGrid.RemoveChild(child); }

        children = _defenderGrid.GetChildren();
        foreach (var child in children)
        { _defenderGrid.RemoveChild(child); }


    }

    private void OnCombatStarted(Array<BaseUnit> player, Array<BaseUnit> enemy)
    {


        foreach (var unit in player)
        {
            CombatSlot combatSlot = new CombatSlot
            {
                Portrait = unit.Portrait.Duplicate() as TextureRect,
                UnitTeam = unit.UnitTeam,
                UnitName = unit.Name
            };

            combatSlot.Portrait.Visible = true;
            var bar = combatSlot.Portrait.GetChildren();
            GD.Print($"getting the potrait children {bar}, # {bar.Count}");
            combatSlot.Portrait.RemoveChild(bar[0]);
            _attackerGrid.AddChild(combatSlot);

            if (combatSlot.GetChildCount() == 0)
            {
                combatSlot.AddChild(combatSlot.Portrait);
            }
        }

        foreach (var unit in enemy)
        {
            CombatSlot combatSlot = new CombatSlot
            {
                Portrait = unit.Portrait.Duplicate() as TextureRect,
                UnitTeam = unit.UnitTeam,
                UnitName = unit.Name
            };
            combatSlot.Portrait.Visible = true;
            var bar = combatSlot.Portrait.GetChildren();
            GD.Print($"getting the potrait children {bar}, # {bar.Count}");
            combatSlot.Portrait.RemoveChild(bar[0]);
            _defenderGrid.AddChild(combatSlot);
        }
        _combatLabel.Text = $"Combat Started: {player.Count} player units vs {enemy.Count} enemy units";

    }

    public void _on_combat_mode_selected(int index)
    {
        var actionBar = GetNode<HommActionBar>("Homm/HommActionBar");

        // Detach the UI from the previously selected instance.
        actionBar.Bind(null);

        var previous = _combatManager.combatSystem as Node;
        previous?.QueueFree();
        //TODO implement combat mode selection (e.g. normal, aggressive, defensive, etc.)
        GD.Print($"Combat mode selected: {index}");
        switch (index)
        {
            case 0: _combatManager.SetCombatSystem(new WarlordsCombatSystem()); break;
            case 1: _combatManager.SetCombatSystem(new DarkestCombatSystem()); break;
            case 2: _combatManager.SetCombatSystem(new HommCombatSystem()); break;
        }
        AddChild(_combatManager.combatSystem as Node);

        if (_combatManager.combatSystem is HommCombatSystem homm)
            actionBar.Bind(homm);
    }

    public void _on_button_pressed()
    {
        if (_mapVisibility.Count != 0) return;
        if (_combatManager.combatSystem is HommCombatSystem) OpenHomm();
        GD.Print($"Combat button pressed, starting combat with selected combat system: {_combatManager.combatSystem.GetType().Name}");
        if (_combatManager.combatSystem is GodotObject godotSystem)
        {
            SignalBus.Instance.EmitSignal("CombatModeSelected", _attacker, _defender, godotSystem);
        }
        _combatModeSelector.Visible = false;
    }

    private void OnUnitAttacked(BaseUnit attacker, BaseUnit target)
    {
        if (_mapVisibility.Count != 0) return;
        GD.Print($"CombatPanel received CombatStarted signal: {attacker} player units vs {target} enemy units");
        Visible = true;

        _combatModeSelector.Visible = true;

        _attacker = attacker;
        _defender = target;

    }
}
