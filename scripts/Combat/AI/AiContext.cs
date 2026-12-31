using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace dot_battle_signal_bus.scripts.Combat.AI
{
    public interface IAiGrid
    {
        bool InBounds(Vector2I cell);
        int Distance(Vector2I from, Vector2I to);
        IEnumerable<Vector2I> Neighbors(Vector2I cell);
    }

    public sealed class AiContext
    {
        private readonly IReadOnlyDictionary<BaseUnit, Vector2I> _positions;
        private readonly IReadOnlyDictionary<string, BaseUnit> _unitsById;
        private readonly IReadOnlyDictionary<string, Vector2I> _objectives;
        private readonly Func<Vector2I, bool> _isTerrainBlocked;

        public BaseUnit Actor { get; }
        public IAiGrid Grid { get; }
        public int Waypoint { get; set; }
        public int Steps { get; set; }
        public Func<BaseUnit, int> Reach { get; set; } = unit => Math.Max(1, unit.AttackRange);
        public Func<BaseUnit, bool> Opponent { get; set; }
        public FactionRelations Relations { get; }

        public Vector2I ActorCell => _positions[Actor];

        public AiContext(
            BaseUnit actor,
            IAiGrid grid,
            IReadOnlyDictionary<BaseUnit, Vector2I> positions,
            IReadOnlyDictionary<string, BaseUnit> unitsById,
            IReadOnlyDictionary<string, Vector2I> objectives,
            FactionRelations relations,
            Func<Vector2I, bool> isTerrainBlocked = null)
        {
            Actor = actor;
            Steps = actor.MovementRange;
            Grid = grid;
            _positions = positions;
            _unitsById = unitsById;
            _objectives = objectives;
            Relations = relations;
            _isTerrainBlocked = isTerrainBlocked ?? (_ => false);
        }

        public IEnumerable<BaseUnit> Enemies =>
            _positions.Keys
                .Where(unit => IsAlive(unit) && IsHostile(unit))
                .OrderBy(unit => DistanceTo(unit))
                .ThenBy(unit => unit.GetInstanceId());

        public bool IsAlive(BaseUnit unit)
        {
            return GodotObject.IsInstanceValid(unit) &&
                   (unit is ArmyStack stack ? stack.Units.Count > 0 : unit.CurrentHealth > 0) &&
                   _positions.ContainsKey(unit);
        }

        public bool IsHostile(BaseUnit unit)
        {
            return Opponent?.Invoke(unit) ?? Relations.AreHostile(Actor.UnitTeam, unit.UnitTeam);
        }

        public bool IsFriendly(BaseUnit unit)
        {
            return Relations.AreFriendly(Actor.UnitTeam, unit.UnitTeam);
        }

        public Vector2I CellOf(BaseUnit unit) => _positions[unit];

        public int DistanceTo(BaseUnit unit) =>
            Grid.Distance(ActorCell, CellOf(unit));

        public BaseUnit UnitAt(Vector2I cell)
        {
            foreach (var pair in _positions)
            {
                if (IsAlive(pair.Key) && pair.Value == cell)
                    return pair.Key;
            }

            return null;
        }

        public BaseUnit FindUnit(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return null;

            return _unitsById.TryGetValue(id, out var unit) && IsAlive(unit)
                ? unit
                : null;
        }

        public bool TryGetObjective(string id, out Vector2I cell)
        {
            cell = default;

            return !string.IsNullOrWhiteSpace(id) &&
                   _objectives.TryGetValue(id, out cell) &&
                   Grid.InBounds(cell);
        }

        public bool CanAttack(BaseUnit target)
        {
            return IsAlive(target) &&
                   IsHostile(target) &&
                   DistanceTo(target) <= Reach(Actor);
        }

        public bool IsThreatening(BaseUnit enemy, BaseUnit protectedUnit)
        {
            return Grid.Distance(CellOf(enemy), CellOf(protectedUnit)) <=
                   Reach(enemy) + 1;
        }

        public bool IsWalkable(Vector2I cell)
        {
            return Grid.InBounds(cell) &&
                   !_isTerrainBlocked(cell) &&
                   (cell == ActorCell || UnitAt(cell) == null);
        }

        // Returned path excludes the starting cell.
        public List<Vector2I> FindPath(
            Func<Vector2I, bool> isGoal,
            bool ignoreUnits = false)
        {
            var start = ActorCell;

            if (isGoal(start))
                return new List<Vector2I>();

            var frontier = new Queue<Vector2I>();
            var visited = new HashSet<Vector2I> { start };
            var previous = new Dictionary<Vector2I, Vector2I>();

            frontier.Enqueue(start);

            while (frontier.Count > 0)
            {
                var current = frontier.Dequeue();

                foreach (var next in Grid.Neighbors(current))
                {
                    if (_isTerrainBlocked(next) ||
                        (!ignoreUnits && !IsWalkable(next)) ||
                        !visited.Add(next))
                    {
                        continue;
                    }

                    previous[next] = current;

                    if (isGoal(next))
                        return Reconstruct(start, next, previous);

                    frontier.Enqueue(next);
                }
            }

            return null;
        }

        public IAiAction FollowPath(IReadOnlyList<Vector2I> path)
        {
            if (path == null || path.Count == 0 || Steps <= 0)
                return WaitAction.Instance;

            int steps = Math.Min(Steps, path.Count);

            for (int index = 0; index < steps; index++)
            {
                if (!IsWalkable(path[index]))
                {
                    return index == 0
                        ? WaitAction.Instance
                        : new MoveAction(path[index - 1]);
                }
            }

            return new MoveAction(path[steps - 1]);
        }

        public IAiAction Approach(BaseUnit target, int desiredDistance)
        {
            var targetCell = CellOf(target);
            int distance = Math.Max(0, desiredDistance);

            return FollowPath(FindPath(cell =>
                Grid.Distance(cell, targetCell) <= distance));
        }

        private static List<Vector2I> Reconstruct(
            Vector2I start,
            Vector2I end,
            Dictionary<Vector2I, Vector2I> previous)
        {
            var path = new List<Vector2I>();

            for (var current = end; current != start; current = previous[current])
                path.Add(current);

            path.Reverse();
            return path;
        }
    }
}