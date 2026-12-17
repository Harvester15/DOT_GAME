using System.Collections.Generic;

namespace dot_battle_signal_bus.scripts.Combat.AI
{
    public sealed class FactionRelations
    {
        private readonly HashSet<(BaseGameObject.Team, BaseGameObject.Team)>
            _hostilities = new();

        public FactionRelations()
        {
            SetHostile(
                BaseGameObject.Team.Player,
                BaseGameObject.Team.Enemy,
                true);

            SetHostile(
                BaseGameObject.Team.Ally,
                BaseGameObject.Team.Enemy,
                true);
        }

        public bool AreHostile(
            BaseGameObject.Team first,
            BaseGameObject.Team second)
        {
            return first != second && _hostilities.Contains((first, second));
        }

        public bool AreFriendly(
            BaseGameObject.Team first,
            BaseGameObject.Team second)
        {
            if (first == second)
                return true;

            return
                (first == BaseGameObject.Team.Player &&
                 second == BaseGameObject.Team.Ally) ||
                (first == BaseGameObject.Team.Ally &&
                 second == BaseGameObject.Team.Player);
        }

        public void SetHostile(
            BaseGameObject.Team first,
            BaseGameObject.Team second,
            bool hostile)
        {
            if (first == second)
                return;

            if (hostile)
            {
                _hostilities.Add((first, second));
                _hostilities.Add((second, first));
            }
            else
            {
                _hostilities.Remove((first, second));
                _hostilities.Remove((second, first));
            }
        }
    }
}