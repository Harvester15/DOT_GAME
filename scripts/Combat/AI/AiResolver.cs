using System;
using System.Collections.Generic;

namespace dot_battle_signal_bus.scripts.Combat.AI
{
    public sealed class AiResolver
    {
        private readonly Dictionary<BehaviorType, IAiStrategy> _strategies = new()
        {
            [BehaviorType.Aggressive] = new AggressiveStrategy(),
            [BehaviorType.Escort] = new EscortStrategy(),
            [BehaviorType.MoveToObjective] = new MoveToObjectiveStrategy(),
            [BehaviorType.Guard] = new MoveToObjectiveStrategy(),
            [BehaviorType.Patrol] = new MoveToObjectiveStrategy()
        };

        public IAiStrategy Resolve(BehaviorType behavior)
        {
            if (!_strategies.TryGetValue(behavior, out var strategy))
                throw new ArgumentOutOfRangeException(nameof(behavior), behavior, null);

            return strategy;
        }

        public void Register(BehaviorType behavior, IAiStrategy strategy)
        {
            ArgumentNullException.ThrowIfNull(strategy);
            _strategies[behavior] = strategy;
        }
    }
}