using dot_battle_signal_bus.scripts.Actors.Units;
using dot_battle_signal_bus.scripts.Utils;
using Godot;

namespace dot_battle_signal_bus.scripts.Homm
{
    public enum SiteKind { Mine, Town, House }

    public partial class AdventureSite : MapObject
    {
        [Export] public SiteKind Kind;
        [Export] public Vector2I Cell;
        [Export] public string Title = "";
        [Export(PropertyHint.Range, "1,1000,1")] public int Yield = 50;
        [Export(PropertyHint.Range, "0,1000,1")] public int Price = 50;
        [Export] public PackedScene RecruitScene;
        [Export] public UnitData RecruitData;
        [Export] public Texture2D InteriorArt;
        [Export] public Texture2D ChestIcon;
        [Export] public Texture2D BookIcon;
        public int Stock { get; private set; } = 1;
        private BaseGameObject.Team _owner;
        public bool PlayerOwned => _owner == BaseGameObject.Team.Player;
        private Label _nameplate;

        public override void _Ready()
        {
            var map = GetNode<GridManager>("../../Map");
            Position = Utils.Utils.GridToWorld(Cell, map.CellSize);
            _nameplate = new Label { MouseFilter = Control.MouseFilterEnum.Pass, HorizontalAlignment = HorizontalAlignment.Center };
            _nameplate.AddThemeFontSizeOverride("font_size", 12);
            _nameplate.AddThemeConstantOverride("outline_size", 5);
            _nameplate.AddThemeColorOverride("font_outline_color", Colors.Black);
            _nameplate.ZIndex = 3;
            AddChild(_nameplate);
            UpdateMarker();
        }

        public override void OnVisited(ArmyStack visitor) => GetParent<AdventureSites>().Visit(visitor, true);

        public void Claim(BaseGameObject.Team team)
        {
            if (Kind == SiteKind.House || team == _owner) return;
            _owner = team;
            UpdateMarker();
        }

        public void Produce()
        {
            if (Kind != SiteKind.Town || !PlayerOwned) return;
            Stock = Mathf.Min(5, Stock + 1);
            UpdateMarker();
        }

        public void TakeRecruit()
        {
            Stock--;
            UpdateMarker();
        }

        private void UpdateMarker()
        {
            _nameplate.Text = Title;
            _nameplate.ResetSize();
            _nameplate.Position = new Vector2(-_nameplate.Size.X / 2, -40);
            _nameplate.Modulate = PlayerOwned ? new Color("85ffcc") : _owner == BaseGameObject.Team.Enemy ? new Color("ff8e81") : Colors.Wheat;
            _nameplate.TooltipText = Kind switch
            {
                SiteKind.Mine => $"{_owner} mine · +{Yield} gold per turn. Move onto the mine to claim it.",
                SiteKind.Town => $"{_owner} town · {Stock} warriors available. Move here to capture and enter.",
                _ => "Move here to explore the cottage."
            };
            QueueRedraw();
        }

        public override void _Draw()
        {
            var ink = new Color("291f20");
            var wall = new Color("efca8a");
            DrawCircle(Vector2.Zero, 16, ink);
            DrawCircle(Vector2.Zero, 15, new Color("514344"));
            if (Kind == SiteKind.Mine)
            {
                DrawCircle(Vector2.Zero, 10, ink);
                DrawLine(new Vector2(-9, 8), new Vector2(-9, -7), wall, 3);
                DrawLine(new Vector2(9, 8), new Vector2(9, -7), wall, 3);
                DrawLine(new Vector2(-12, -7), new Vector2(12, -7), wall, 4);
                for (int i = -1; i <= 1; i++) DrawCircle(new Vector2(i * 5, i == 0 ? 2 : 6), 3, Colors.Gold);
            }
            else
            {
                DrawRect(new Rect2(-10, -4, 20, 14), wall);
                if (Kind == SiteKind.Town)
                {
                    for (int i = -1; i <= 1; i++) DrawRect(new Rect2(i * 8 - 3, -10, 6, 9), wall);
                }
                else DrawColoredPolygon(new[] { new Vector2(-13, -2), new Vector2(0, -13), new Vector2(13, -2) }, new Color("df6640"));
                DrawRect(new Rect2(-3, 1, 6, 9), ink);
            }
            if (Kind == SiteKind.House) return;
            DrawLine(new Vector2(10, -6), new Vector2(10, -22), ink, 2);
            DrawRect(new Rect2(10, -22, 11, 7), _nameplate.Modulate);
        }
    }
}
