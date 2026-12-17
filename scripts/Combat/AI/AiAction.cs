using Godot;
using System;

namespace dot_battle_signal_bus.scripts.Combat.AI
{
    public interface IAiAction
    {
    }

    public sealed class MoveAction : IAiAction
    {
        public Vector2I Destination { get; }

        public MoveAction(Vector2I destination)
        {
            Destination = destination;
        }
    }

    public sealed class AttackAction : IAiAction
    {
        public BaseUnit Target { get; }

        public AttackAction(BaseUnit target)
        {
            Target = target;
        }
    }

    public sealed class WaitAction : IAiAction
    {
        public static WaitAction Instance { get; } = new();

        private WaitAction()
        {
        }
    }

    public interface IAiStrategy
    {
        IAiAction Decide(AiContext context, AiProfile profile);
    }
}