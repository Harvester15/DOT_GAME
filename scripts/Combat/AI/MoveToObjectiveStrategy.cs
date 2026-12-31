namespace dot_battle_signal_bus.scripts.Combat.AI
{
    public sealed class MoveToObjectiveStrategy : IAiStrategy
    {
        public IAiAction Decide(AiContext context, AiProfile profile)
        {
            foreach (var enemy in context.Enemies)
                if (context.CanAttack(enemy)) return new AttackAction(enemy);

            if (profile.BehaviorType == BehaviorType.Guard) return WaitAction.Instance;
            var objective = profile.Destination;
            if (profile.BehaviorType == BehaviorType.Patrol)
            {
                var route = profile.PatrolCells;
                if (route == null || route.Count == 0) return WaitAction.Instance;
                context.Waypoint %= route.Count;
                for (int i = 0; i < route.Count && route[context.Waypoint] == context.ActorCell; i++)
                    context.Waypoint = (context.Waypoint + 1) % route.Count;
                objective = route[context.Waypoint];
            }
            else if (!string.IsNullOrWhiteSpace(profile.ObjectiveId) &&
                     !context.TryGetObjective(profile.ObjectiveId, out objective)) return WaitAction.Instance;

            if (!context.Grid.InBounds(objective)) return WaitAction.Instance;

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