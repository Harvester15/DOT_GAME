using dot_battle_signal_bus.scripts.Combat.Logic;
using Godot;
using System;
using System.Collections.Generic;

namespace dot_battle_signal_bus.scripts.Combat.AI
{
    public sealed class HommAiController
    {
        private readonly AiResolver _resolver = new();
        private readonly Dictionary<BaseUnit, int> _waypoints = new();
        private readonly Dictionary<string, BaseUnit> _unitsById =
            new(StringComparer.Ordinal);

        private readonly Dictionary<string, Vector2I> _objectives =
            new(StringComparer.Ordinal);

        private readonly AiProfile _defaultProfile = new()
        {
            BehaviorType = BehaviorType.Aggressive
        };

        public FactionRelations Relations { get; } = new();

        public void RegisterUnit(string id, BaseUnit unit)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(id);

            if (!GodotObject.IsInstanceValid(unit))
                throw new ArgumentException("A valid unit is required.", nameof(unit));

            if (_unitsById.TryGetValue(id, out var existing) &&
                GodotObject.IsInstanceValid(existing) &&
                !ReferenceEquals(existing, unit))
            {
                throw new InvalidOperationException($"Duplicate scenario unit ID: '{id}'.");
            }

            _unitsById[id] = unit;
        }

        public void RegisterAgents(IEnumerable<BaseUnit> units)
        {
            foreach (var unit in units)
            {
                var agent = AiAgent.Find(unit);

                if (agent != null && !string.IsNullOrWhiteSpace(agent.UnitId))
                    RegisterUnit(agent.UnitId, unit);
            }
        }

        public void SetObjective(string id, Vector2I cell)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(id);
            _objectives[id] = cell;
        }

        public bool RemoveObjective(string id) => _objectives.Remove(id);

        public bool IsHumanControlled(BaseUnit unit)
        {
            var agent = AiAgent.Find(unit);

            return agent != null
                ? !agent.AiControlled
                : unit.UnitTeam == BaseGameObject.Team.Player;
        }

        public bool AreHostile(BaseUnit first, BaseUnit second)
        {
            return Relations.AreHostile(first.UnitTeam, second.UnitTeam);
        }

        public HommAction Decide(
            BaseUnit actor,
            HexGrid grid,
            IReadOnlyDictionary<BaseUnit, Vector2I> positions,
            Func<Vector2I, bool> isTerrainBlocked = null,
            Func<BaseUnit, int> reach = null,
            Func<BaseUnit, bool> opponent = null)
        {
            if (!GodotObject.IsInstanceValid(actor) ||
                actor.CurrentHealth <= 0 ||
                !positions.ContainsKey(actor))
            {
                return HommAction.Wait();
            }

            var agent = AiAgent.Find(actor);
            var profile = agent?.Profile ?? _defaultProfile;

            var context = new AiContext(
                actor,
                grid,
                positions,
                _unitsById,
                _objectives,
                Relations,
                isTerrainBlocked)
            {
                Steps = Math.Min(actor.MovementRange, profile.StepsPerTurn),
                Waypoint = _waypoints.GetValueOrDefault(actor),
                Opponent = opponent
            };
            if (reach != null) context.Reach = reach;

            var decision = _resolver
                .Resolve(profile.BehaviorType)
                .Decide(context, profile);
            _waypoints[actor] = context.Waypoint;

            return decision switch
            {
                MoveAction move => HommAction.Move(move.Destination),
                AttackAction attack => HommAction.Attack(attack.Target),
                _ => HommAction.Wait()
            };
        }
    }
}