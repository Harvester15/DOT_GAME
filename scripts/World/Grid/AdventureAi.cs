using dot_battle_signal_bus.scripts.Combat.AI;
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace dot_battle_signal_bus.scripts.Utils
{
    internal sealed class AdventureAi : IAiGrid
    {
        private readonly GridManager _map;
        private readonly AiResolver _resolver = new();
        private readonly FactionRelations _relations = new();

        public AdventureAi(GridManager map) => _map = map;

        public bool InBounds(Vector2I cell) => Utils.IsValidGridPosition(cell, _map.GridWidth, _map.GridHeight);
        public int Distance(Vector2I from, Vector2I to) => Math.Max(Math.Abs(from.X - to.X), Math.Abs(from.Y - to.Y));

        public IEnumerable<Vector2I> Neighbors(Vector2I cell)
        {
            for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                {
                    var next = cell + new Vector2I(x, y);
                    if (next != cell && InBounds(next)) yield return next;
                }
        }

        private static AiAgent Agent(BaseUnit unit) => AiAgent.Find(unit) ??
            (unit is ArmyStack stack && GodotObject.IsInstanceValid(stack.LeadUnit) ? AiAgent.Find(stack.LeadUnit) : null);

        public void RunTurn()
        {
            var positions = _map.OccupiedCells.Keys.OfType<BaseUnit>()
                .Where(u => GodotObject.IsInstanceValid(u) && !u.IsGrouped && (u is ArmyStack || u.CurrentHealth > 0))
                .ToDictionary(u => u, u => _map.OccupiedCells[u]);
            var ids = new Dictionary<string, BaseUnit>();
            foreach (var unit in positions.Keys)
            {
                var id = Agent(unit)?.UnitId;
                if (!string.IsNullOrWhiteSpace(id)) ids.TryAdd(id, unit);
            }
            foreach (var unit in positions.Keys.ToArray())
            {
                if (unit.UnitTeam != BaseGameObject.Team.Enemy) continue;
                var agent = Agent(unit);
                if (agent?.AiControlled != true || agent.AdventureProfile == null) continue;
                var profile = agent.AdventureProfile;
                var context = new AiContext(unit, this, positions, ids, positionsById(), _relations,
                    cell => !_map.GetWalkableGrid()[cell.X, cell.Y] || _map.GetGrid().IsPointSolid(cell) ||
                        (_map.OccupiedCells.ContainsValue(cell) && !positions.ContainsValue(cell)))
                {
                    Steps = Math.Min(unit.MovementsLeft, profile.StepsPerTurn),
                    Waypoint = agent.AdventureWaypoint,
                    Reach = _ => 1
                };
                var decision = _resolver.Resolve(profile.BehaviorType).Decide(context, profile);
                agent.AdventureWaypoint = context.Waypoint;
                if (decision is not MoveAction move || !context.IsWalkable(move.Destination) ||
                    _map.OccupiedCells.ContainsValue(move.Destination)) continue;
                var path = context.FindPath(cell => cell == move.Destination);
                if (path == null || path.Count == 0 || path.Count > context.Steps) continue;
                positions[unit] = move.Destination;
                _map.OccupiedCells[unit] = move.Destination;
                unit.GridPosition = move.Destination;
                unit.GlobalPosition = Utils.GridToWorld(move.Destination, _map.CellSize);
                unit.MovementsLeft -= path.Count;
                if (unit is ArmyStack army)
                    foreach (var member in army.Units)
                        member.MovementsLeft = Math.Max(0, member.MovementsLeft - path.Count);
                SignalBus.Instance.EmitSignal(SignalBus.SignalName.UnitMoved, unit, unit.MovementsLeft);
                _map.GetNodeOrNull<Homm.AdventureSites>("../Objects")?.Visit(unit, false);
            }

            Dictionary<string, Vector2I> positionsById() => ids.ToDictionary(pair => pair.Key, pair => positions[pair.Value]);
        }
    }
}
