using System;
using System.Linq;

namespace dot_battle_signal_bus.scripts.Combat.AI
{
    public sealed class AggressiveStrategy : IAiStrategy
    {
        public IAiAction Decide(AiContext context, AiProfile profile)
        {
            var enemies = context.Enemies.ToList();

            var attackable = enemies.FirstOrDefault(context.CanAttack);
            if (attackable != null)
                return new AttackAction(attackable);

            var nearest = enemies.FirstOrDefault();
            if (nearest == null)
                return WaitAction.Instance;

            return context.Approach(
                nearest,
                Math.Max(1, context.Actor.AttackRange));
        }
    }
}