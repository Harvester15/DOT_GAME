using System;
using System.Linq;

namespace dot_battle_signal_bus.scripts.Combat.AI
{
    public sealed class EscortStrategy : IAiStrategy
    {
        public IAiAction Decide(AiContext context, AiProfile profile)
        {
            var protectedUnit = context.FindUnit(profile.ProtectedUnitId);

            if (protectedUnit == null ||
                protectedUnit == context.Actor ||
                !context.IsFriendly(protectedUnit))
            {
                return WaitAction.Instance;
            }

            var threats = context.Enemies
                .Where(enemy => context.IsThreatening(enemy, protectedUnit))
                .OrderBy(enemy => context.Grid.Distance(
                    context.CellOf(enemy),
                    context.CellOf(protectedUnit)))
                .ThenBy(enemy => context.DistanceTo(enemy))
                .ToList();

            var attackable = threats.FirstOrDefault(context.CanAttack);
            if (attackable != null)
                return new AttackAction(attackable);

            if (threats.Count > 0)
            {
                var action = context.Approach(
                    threats[0],
                    Math.Max(1, context.Actor.AttackRange));

                if (action is not WaitAction)
                    return action;
            }

            return context.Approach(protectedUnit, 2);
        }
    }
}