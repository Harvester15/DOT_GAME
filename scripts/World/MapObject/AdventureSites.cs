using dot_battle_signal_bus.scripts.Utils;
using Godot;
using System.Linq;

namespace dot_battle_signal_bus.scripts.Homm
{
    public partial class AdventureSites : Node2D
    {
        [Export(PropertyHint.Range, "0,100000,1")] public int StartingGold = 100;
        public int Gold { get; private set; }
        public int Income => GetChildren().OfType<AdventureSite>().Where(s => s.PlayerOwned && s.Kind == SiteKind.Mine).Sum(s => s.Yield);
        private Label _balance;
        private GridManager _map;
        private SiteInterior _interior;

        public override void _Ready()
        {
            _map = GetNode<GridManager>("../Map");
            Gold = StartingGold;
            _balance = GetNode<Label>("../../UI/TurnPanel/Gold");
            TurnManager.Instance.TurnChanged += Produce;
            Refresh();
        }

        public override void _ExitTree() => TurnManager.Instance.TurnChanged -= Produce;

        private void Produce(int turn)
        {
            Gold += Income;
            foreach (var site in GetChildren().OfType<AdventureSite>()) site.Produce();
            Refresh();
        }

        public void Refresh()
        {
            _balance.Text = $"Gold: {Gold}  (+{Income})";
            _balance.TooltipText = "Gold in your treasury · income per turn from occupied mines";
        }

        public bool IsSite(Vector2I cell) => GetChildren().OfType<AdventureSite>().Any(s => s.Cell == cell);

        public void Visit(BaseUnit visitor, bool enter)
        {
            if (_interior != null || !_map.OccupiedCells.TryGetValue(visitor, out var cell) || visitor.IsGrouped) return;
            var site = GetChildren().OfType<AdventureSite>().FirstOrDefault(s => s.Cell == cell);
            if (site == null || visitor.UnitTeam is not (BaseGameObject.Team.Player or BaseGameObject.Team.Enemy)) return;
            site.Claim(visitor.UnitTeam);
            Refresh();
            if (!enter || visitor.UnitTeam != BaseGameObject.Team.Player || site.Kind == SiteKind.Mine ||
                TurnManager.Instance.CurrentState != TurnManager.GameState.PlayerTurn || GetTree().Paused ||
                GetNode<Control>("../../UI/CombatPanel").Visible) return;
            _interior = new SiteInterior();
            _interior.TreeExited += () => _interior = null;
            AddChild(_interior);
            _interior.Open(this, site, visitor);
        }

        public string Recruit(AdventureSite town)
        {
            if (town.Kind != SiteKind.Town || !town.PlayerOwned || town.Stock <= 0) return "No warriors available.";
            if (Gold < town.Price) return "Not enough gold.";
            var spawner = GetNode<SpawnManager>("../Managers/SpawnManager");
            if (!spawner.TryRecruit(town.Cell, town.RecruitScene, town.RecruitData)) return "No free tile beside town.";
            Gold -= town.Price;
            town.TakeRecruit();
            Refresh();
            return "Warrior deployed beside town.";
        }
    }
}
