using dot_battle_signal_bus.scripts;
using dot_battle_signal_bus.scripts.Inventory;
using Godot;
using System.Text;

public partial class UnitInfo : PanelContainer
{
    private MarginContainer _UnitView;
    private VBoxContainer _groupView;
    private GridContainer _groupInfoGrid => _groupView.GetNode<GridContainer>("MarginContainer/ScrollContainer/GridContainer");

    private BaseUnit _selectedUnit;
    private HeroInventory _inventory;
    private VBoxContainer _carriedItems;
    private HBoxContainer _icons;

    public override void _Ready()
    {
        _UnitView = GetNode<MarginContainer>("SingleUnitContainer");
        _groupView = GetNode<VBoxContainer>("GroupContainer");
        var columns = new HBoxContainer();
        AddChild(columns);
        _groupView.Reparent(columns, false);
        _UnitView.Reparent(columns, false);
        _groupView.CustomMinimumSize = new Vector2(136, 180);
        _UnitView.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _carriedItems = _UnitView.GetNode<VBoxContainer>("VBoxContainer/CarriedItems");
        _icons = _carriedItems.GetNode<HBoxContainer>("Scroll/Icons");
        this.Visible = false;
        _groupView.Visible = false;

        // Typed event subscriptions — compiler-checked signatures.
        SignalBus.Instance.UnitSelected += OnUnitSelected;
        SignalBus.Instance.UnitDeselected += OnUnitDeselected;
        SignalBus.Instance.UnitDied += OnUnitDied;          // correct BaseUnit-typed handler
        SignalBus.Instance.UnitHealthChanged += UpdateAllInfo;       // now matches 1-arg delegate
        SignalBus.Instance.UnitMoved += OnMoved;
        SignalBus.Instance.UnitsGrouped += OnGrouped;
    }

    public override void _ExitTree()
    {
        UnbindInventory();
        _selectedUnit = null;
        // Mirror cleanup so a freed panel can't be invoked.
        SignalBus.Instance.UnitSelected -= OnUnitSelected;
        SignalBus.Instance.UnitDeselected -= OnUnitDeselected;
        SignalBus.Instance.UnitDied -= OnUnitDied;
        SignalBus.Instance.UnitHealthChanged -= UpdateAllInfo;
        SignalBus.Instance.UnitMoved -= OnMoved;
        SignalBus.Instance.UnitsGrouped -= OnGrouped;
    }

    /// <summary>UnitDied carries the dead unit; hide the panel if it was shown.</summary>
    private void OnUnitDied(BaseUnit unit)
    {
        if (unit == _selectedUnit)
            OnUnitDeselected();
    }

    private void OnMoved(BaseUnit unit, int movement)
    {
        UpdateAllInfo(unit);
    }

    private void OnGrouped(ArmyStack group)
    {
        if (group != _selectedUnit) return;
        ClearGroupInfo();
        

        GD.Print($"UNITINFO - Updating group info for: {group.UnitName} with a unit count of: {group.Units.Count}");
        foreach (var unit in group.Units)
        {
            var textureRect = new TextureRect { Texture = unit.Portrait.Texture };

            textureRect.MouseFilter = MouseFilterEnum.Stop;
            textureRect.TooltipText = unit.UnitName;
            textureRect.GuiInput += input =>
            {
                if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
                    InspectMember(group, unit);
            };


            textureRect.CustomMinimumSize = new Vector2(32, 32);
            textureRect.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
            textureRect.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
            _groupInfoGrid.AddChild(textureRect);
        }
        InspectMember(group, group.SelectedUnit ?? group.LeadUnit);
    }

    private void InspectMember(ArmyStack group, BaseUnit member)
    {
        if (group != _selectedUnit || member == null || !group.Units.Contains(member)) return;
        group.SelectUnit(member);
        BindInventory(member.Inventory);
        int index = group.Units.IndexOf(member);
        for (int i = 0; i < _groupInfoGrid.GetChildCount(); i++)
            _groupInfoGrid.GetChild<TextureRect>(i).Modulate = i == index ? Colors.White : new Color(0.65f, 0.65f, 0.65f);
        _groupView.GetNode<Label>("GridContainer/GroupLabel").Text = $"Unit {index + 1}/{group.Units.Count}";
        UpdateAllInfo(group);
    }

    private void ClearGroupInfo()
    {
        GD.Print($"clearing groupinfo, current count: {_groupInfoGrid.GetChildCount()}");
        var group = _groupInfoGrid.GetChildren();
        foreach (var node in group)
        {
            _groupInfoGrid.RemoveChild(node);
            node.QueueFree();
        }
    }

    private void OnUnitSelected(BaseUnit unit)
    {
        if (_selectedUnit is ArmyStack) ClearGroupInfo();
        _selectedUnit = unit;
        BindInventory(unit.Inventory);
        Visible = true;
        _UnitView.Visible = true;
        _groupView.Visible = unit is ArmyStack;
        if (unit is ArmyStack group)
            OnGrouped(group);
        else
            UpdateAllInfo(unit);
    }

    private void OnUnitDeselected()
    {
        if (_selectedUnit is ArmyStack) ClearGroupInfo();
        _selectedUnit = null;
        BindInventory(null);
        _UnitView.GetNode<Label>("VBoxContainer/GridContainer/UnitName").Text = "";
        _UnitView.GetNode<TextureRect>("VBoxContainer/Portrait").Texture = null;
        _UnitView.GetNode<Label>("VBoxContainer/GridContainer/HealthPoints").Text = "";
        _UnitView.GetNode<Label>("VBoxContainer/GridContainer/MovementPoints").Text = "";
        // ... etc
        this.Visible = false; // Hide the unit info panel
    }

    private void UnbindInventory()
    {
        if (_inventory != null)
            _inventory.Changed -= RefreshItems;
        _inventory = null;
    }

    private void BindInventory(HeroInventory inventory)
    {
        UnbindInventory();
        _inventory = inventory;
        if (_inventory != null)
            _inventory.Changed += RefreshItems;
        _carriedItems.GetNode<ScrollContainer>("Scroll").ScrollHorizontal = 0;
        RefreshItems();
    }

    private void RefreshItems()
    {
        foreach (var child in _icons.GetChildren())
        {
            _icons.RemoveChild(child);
            child.QueueFree();
        }

        _carriedItems.Visible = _inventory != null;
        if (_inventory == null) return;

        var items = _inventory.Items;
        if (items.Count == 0)
            _icons.AddChild(new Label { Text = "No items" });

        foreach (var item in items)
        {
            Control icon = item.Icon != null
                ? new TextureRect
                {
                    Texture = item.Icon,
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
                }
                : new Label { Text = "?", HorizontalAlignment = HorizontalAlignment.Center };
            icon.CustomMinimumSize = new Vector2(28, 28);
            icon.MouseFilter = MouseFilterEnum.Stop;
            icon.TooltipText = ItemTooltip(item);
            _icons.AddChild(icon);
        }
    }

    private static string ItemTooltip(ItemDefinition item)
    {
        var text = new StringBuilder(string.IsNullOrWhiteSpace(item.DisplayName) ? item.ItemId : item.DisplayName);
        if (!string.IsNullOrWhiteSpace(item.Description))
            text.Append('\n').Append(item.Description);

        void Bonus(string name, int value)
        {
            if (value != 0) text.Append($"\n{name}: {value:+0;-0}");
        }

        Bonus("Attack", item.AttackBonus);
        Bonus("Defense", item.DefenseBonus);
        Bonus("Morale", item.MoraleBonus);
        Bonus("Luck", item.LuckBonus);
        return text.ToString();
    }

    private void UpdateAllInfo(BaseUnit unit)
    {
        if (unit == null) return;
        if (_selectedUnit is ArmyStack stack)
        {
            if (unit != stack && unit != stack.SelectedUnit) return;
            _groupView.GetNode<Label>("GridContainer/MovementPoints").Text = stack.MovementsLeft.ToString();
            unit = stack.SelectedUnit;
            if (!IsInstanceValid(unit)) return;
        }
        else if (unit != _selectedUnit) return;
        var stats = _UnitView.GetNode<GridContainer>("VBoxContainer/GridContainer");
        stats.GetNode<Label>("UnitName").Text = unit.UnitName;
        _UnitView.GetNode<TextureRect>("VBoxContainer/Portrait").Texture = unit.Portrait.Texture;
        stats.GetNode<Label>("HealthPoints").Text = unit.CurrentHealth.ToString();
        stats.GetNode<Label>("MovementPoints").Text = unit.MovementsLeft.ToString();
        stats.GetNode<Label>("DefensePoints").Text = unit.Defense.ToString();
        stats.GetNode<TextureRect>("AttackTag").Texture = unit.Data?.AttackIcon;
        stats.GetNode<Label>("AttackPoints").Text = unit.Attack.ToString();
        // ... etc
    }

    public override Control _MakeCustomTooltip(string forText)
    {
        var tooltip = ResourceLoader.Load<PackedScene>("res://scenes/UI/UnitTooltipPopup.tscn").Instantiate();

        //tooltip.GetNode<Label>("Label").Text = forText;
        return (PanelContainer) tooltip;
    }
}
