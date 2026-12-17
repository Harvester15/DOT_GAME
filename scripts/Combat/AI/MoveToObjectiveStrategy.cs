namespace dot_battle_signal_bus.scripts.Combat.AI
{
    public sealed class MoveToObjectiveStrategy : IAiStrategy
    {
        public IAiAction Decide(AiContext context, AiProfile profile)
        {
            if (!context.TryGetObjective(profile.ObjectiveId, out var objective))
                return WaitAction.Instance;

            if (context.ActorCell == objective)
                return WaitAction.Instance;

            var clearPath = context.FindPath(cell => cell == objective);
            if (clearPath != null)
                return context.FollowPath(clearPath);

            var blockedPath = context.FindPath(
                cell => cell == objective,
                ignoreUnits: true);

            if (blockedPath == null)
                return WaitAction.Instance;

            foreach (var cell in blockedPath)
            {
                var blocker = context.UnitAt(cell);
                if (blocker == null)
                    continue;

                if (!context.IsHostile(blocker))
                    return context.FollowPath(blockedPath);

                if (context.CanAttack(blocker))
                    return new AttackAction(blocker);

                return context.FollowPath(blockedPath);
            }

            return WaitAction.Instance;
        }
    }
}