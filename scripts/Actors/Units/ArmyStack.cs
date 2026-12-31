using dot_battle_signal_bus.scripts;
using dot_battle_signal_bus.scripts.Actors.Units;
using dot_battle_signal_bus.scripts.Utils;
using Godot;
using System.Collections.Generic;
using System.Linq;


[GlobalClass]
public partial class ArmyStack : BaseUnit
{
    [Export] public Godot.Collections.Array<PackedScene> StartingUnits;

    public List<BaseUnit> Units = new List<BaseUnit>();
    public int MovementPoints;

    //TODO add Heroes at some point
    public Hero hero;

    public override void _Ready()
    {
        // If we placed this in the editor and gave it starting units...
        if (StartingUnits != null && StartingUnits.Count > 0)
        {
            foreach (var unitScene in StartingUnits)
            {
                var unitInstance = unitScene.Instantiate<BaseUnit>();
                // We add them as children and register them
                AddUnit(unitInstance);
            }
            InputPickable = true;
        }

        // Ensure base logic runs if not already handled
        base._Ready();
    }

    // --- HOMM groundwork: more than just units ---------------------------------

    /// <summary>Resources carried by this stack (gold, ore, etc.). Picked up on the map.</summary>
    [Export] public Godot.Collections.Dictionary<string, int> CarriedResources = new();

    /// <summary>The unit the player has selected WITHIN the stack (for info/reordering).</summary>
    public BaseUnit SelectedUnit { get; private set; }

    /// <summary>
    /// The unit shown "on top" of the stack: the hero if present, else the first unit.
    /// Single source of truth so visuals/selection never disagree.
    /// </summary>
    public BaseUnit LeadUnit => (BaseUnit)hero ?? (Units.Count > 0 ? Units[0] : null);

    /// <summary>Select a unit inside the stack (e.g., clicking its portrait in the roster UI).</summary>
    public void SelectUnit(BaseUnit unit)
    {
        if (!Units.Contains(unit)) return;
        SelectedUnit = unit;
    }

    public void DeselectUnit()
    {
        SelectedUnit = null;
    }

    /// <summary>Make a unit the leader (reorders so it displays on top). No-op for the hero.</summary>
    public void PromoteToLead(BaseUnit unit)
    {
        if (hero != null) return;            // hero always leads when present
        if (!Units.Contains(unit)) return;

        Units.Remove(unit);
        Units.Insert(0, unit);
        InitializeVisuals();                 // refresh the stack icon to the new leader
    }

    public void AddResource(string resourceId, int amount)
    {
        CarriedResources.TryGetValue(resourceId, out var current);
        CarriedResources[resourceId] = current + amount;
    }

    protected override void InitializeCore()
    {
        Name = "ArmyStack";
        return;
    }

    protected override void InitializePlacement()
    {
        GD.Print($"initial placing for {this}");
        _hasBeenPlaced = true;
    }

    protected override void InitializeVisuals()
    {
        var lead = LeadUnit;
        if (lead == null) return;
        if (Portrait != null)
        {
            RemoveChild(Portrait);
            Portrait.QueueFree();
            RemoveChild(CollisionShape);
            CollisionShape.QueueFree();
        }
        Portrait = (TextureRect)lead.GetNode<TextureRect>("TextureRect").Duplicate();
        Portrait.Visible = true;
        AddChild(Portrait);
        CollisionShape = (CollisionShape2D)lead.GetNode<CollisionShape2D>("CollisionShape2D").Duplicate();
        AddChild(CollisionShape);
    }



    public ArmyStack CreateUnit(BaseUnit unit1, BaseUnit unit2)
    {
        Position = unit1.Position;
        UnitTeam = unit1.UnitTeam;
        Units.Add(unit1);
        Units.Add(unit2);

        GD.Print($"Creating ArmyStack with units: {unit1.Name} and {unit2.Name}");
        SwallowUnit(unit1);
        SwallowUnit(unit2);
        GD.Print($"Armystack has a position: {Position} and a global position: {GlobalPosition}");
        Name = $"ArmyStack_{unit1.Name}_{unit2.Name}";
        UpdateStats();
        InputPickable = true;

        GD.Print($"ArmyStack created with name {this.Name} and movement points {this.MovementPoints}");
        return this;
    }

    //display each unit in the stack with a different hp and movement points,
    //but use the lowest movement points for the whole stack

    public void AddUnit(BaseUnit unit)
    {
        if (unit is ArmyStack other)
        {
            if (other == this) return;
            var previousLead = LeadUnit;
            foreach (var member in other.Units.ToArray())
            {
                Units.Add(member);
                SwallowUnit(member);
            }
            foreach (var pair in other.CarriedResources) AddResource(pair.Key, pair.Value);
            other.Units.Clear();
            other.DeselectUnit();
            other.QueueFree();
            UpdateStats();
            if (LeadUnit != previousLead) InitializeVisuals();
            return;
        }
        if (Units.Contains(unit)) return;
        Units.Add(unit);
        SwallowUnit(unit);
        UpdateStats();
        if (Portrait != null && LeadUnit == unit) InitializeVisuals();
    }

    private void UpdateStats()
    {
        if (Units.Count == 0) return;
        // Lowest movement range of the whole group
        MovementsLeft = Units.Min(u => u.MovementsLeft);
        MovementRange = Units.Min(u => u.MovementRange);
        MovementPoints = MovementRange;
    }


    private void SwallowUnit(BaseUnit unit)
    {
        if (unit is Hero leader && hero == null) hero = leader;
        unit._isSelected = false;
        unit.IsGrouped = true;
        unit.Visible = false;
        unit.ProcessMode = ProcessModeEnum.Disabled;
        var parent = unit.GetParent();
        if (parent != null)
        {
            parent.RemoveChild(unit);
            if (GetParent() == null)
                parent.AddChild(this);
        }
        AddChild(unit);
        unit.Position = Vector2.Zero;
        unit.GridPosition = GridPosition;
        GD.Print($"Added unit as child of ArmyStack. Current children count: {Units.Count}");
    }

    public bool CanDepartTo(GridManager map, Vector2I destination)
    {
        if (!map.OccupiedCells.TryGetValue(this, out var origin)) return false;
        var delta = destination - origin;
        return Mathf.Max(Mathf.Abs(delta.X), Mathf.Abs(delta.Y)) == 1 &&
            Utils.IsValidGridPosition(destination, map.GridWidth, map.GridHeight) &&
            map.GetWalkableGrid()[destination.X, destination.Y] && !map.OccupiedCells.ContainsValue(destination);
    }

    public BaseUnit Split(GridManager map, IReadOnlyCollection<BaseUnit> picked, Vector2I destination)
    {
        if (UnitTeam != Team.Player || picked == null || picked.Count == 0 || picked.Count >= Units.Count ||
            !CanDepartTo(map, destination) || Units.Any(u => !IsInstanceValid(u) || u.GetParent() != this ||
                u.CurrentHealth <= 0 || map.OccupiedCells.ContainsKey(u))) return null;

        var leaving = Units.Where(u => picked.Contains(u)).ToList();
        if (leaving.Count != picked.Count || leaving.Any(u => u.MovementsLeft <= 0)) return null;

        var parent = GetParent();
        var origin = map.OccupiedCells[this];
        SelectedUnit = null;
        foreach (var member in leaving)
        {
            Units.Remove(member);
            member.MovementsLeft--;
            member.GridPosition = destination;
        }
        hero = Units.OfType<Hero>().FirstOrDefault();
        BaseUnit departing;
        if (leaving.Count == 1)
            departing = Release(leaving[0], parent);
        else
        {
            var stack = new ArmyStack { UnitTeam = UnitTeam, InputPickable = true };
            stack.Units.AddRange(leaving);
            stack.hero = leaving.OfType<Hero>().FirstOrDefault();
            stack.UpdateStats();
            parent.AddChild(stack);
            foreach (var member in leaving)
            {
                member.Reparent(stack, false);
                member.Position = Vector2.Zero;
            }
            departing = stack;
        }
        departing.GridPosition = destination;
        departing.GlobalPosition = Utils.GridToWorld(destination, map.CellSize);
        map.RegisterUnitOnCell(destination, departing);

        if (Units.Count == 1 && CarriedResources.Count == 0)
        {
            var remaining = Release(Units[0], parent);
            Units.Clear();
            remaining.GlobalPosition = GlobalPosition;
            remaining.GridPosition = origin;
            map.UnregisterUnitFromCell(this);
            map.RegisterUnitOnCell(origin, remaining);
            QueueFree();
        }
        else
        {
            GridPosition = origin;
            UpdateStats();
            InitializeVisuals();
        }
        return departing;
    }

    private static BaseUnit Release(BaseUnit member, Node parent)
    {
        member.Reparent(parent, false);
        member.IsGrouped = false;
        member._isSelected = false;
        member.ProcessMode = ProcessModeEnum.Inherit;
        member.Visible = true;
        return member;
    }

    public void RemoveUnit(BaseUnit unit)
    {
        Units.Remove(unit);
    }
    public new TextureRect GetSprite()
    {
        var sp = base.GetSprite();
        var sprite = Portrait;
        return sprite;
    }


    public override void _InputEvent(Viewport viewport, InputEvent @event, int shapeIdx)
    {
        base._InputEvent(viewport, @event, shapeIdx);
    }
}
