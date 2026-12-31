using Godot;

namespace dot_battle_signal_bus.scripts.Homm
{
    public partial class SiteInterior : CanvasLayer
    {
        private const int Width = 9, Height = 6, Tile = 64;
        private static readonly Vector2I Door = new(4, 5), Chest = new(2, 1), Book = new(6, 2);
        private Vector2I _cell = new(4, 4);
        private TextureRect _pawn;
        private bool _pausedOutside;
        private Label _hint;

        public void Open(AdventureSites sites, AdventureSite site, BaseUnit visitor)
        {
            Layer = 60;
            ProcessMode = ProcessModeEnum.Always;
            var backdrop = new ColorRect { Color = new Color("17151b") };
            AddChild(backdrop);
            backdrop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            var center = new CenterContainer();
            backdrop.AddChild(center);
            center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            var layout = new VBoxContainer();
            center.AddChild(layout);
            layout.AddThemeConstantOverride("separation", 10);
            var title = new Label { Text = site.Title, HorizontalAlignment = HorizontalAlignment.Center, Modulate = Colors.Wheat };
            title.AddThemeFontSizeOverride("font_size", 28);
            layout.AddChild(title);
            if (site.Kind == SiteKind.Town) BuildTown(layout, sites, site);
            else BuildHouse(layout, site, visitor);
            var leave = new Button { Text = "Return to map  ·  Esc" };
            leave.Pressed += Leave;
            layout.AddChild(leave);
            _pausedOutside = true;
            GetTree().Paused = true;
        }

        private static void BuildTown(VBoxContainer layout, AdventureSites sites, AdventureSite town)
        {
            layout.AddChild(new TextureRect
            {
                Texture = town.InteriorArt, CustomMinimumSize = new Vector2(560, 235),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered
            });
            var stock = new Label { HorizontalAlignment = HorizontalAlignment.Center };
            var hire = new Button { Text = $"Recruit warrior  ·  {town.Price} gold" };
            var status = new Label { HorizontalAlignment = HorizontalAlignment.Center, Modulate = Colors.Wheat };
            layout.AddChild(stock);
            layout.AddChild(hire);
            layout.AddChild(status);
            void Refresh(string message)
            {
                stock.Text = $"Gold: {sites.Gold} (+{sites.Income}/turn)     Warriors: {town.Stock}/5 (+1/turn)";
                hire.Disabled = town.Stock == 0 || sites.Gold < town.Price;
                status.Text = town.Stock == 0 ? "The next warrior will be ready next turn." :
                    sites.Gold < town.Price ? "Capture the mine for more gold." : message;
            }
            hire.Pressed += () => Refresh(sites.Recruit(town));
            Refresh("Town secured. Recruits deploy beside the gates.");
        }

        private void BuildHouse(VBoxContainer layout, AdventureSite site, BaseUnit visitor)
        {
            var room = new Control { CustomMinimumSize = new Vector2(Width * Tile, Height * Tile) };
            layout.AddChild(room);
            _hint = new Label { HorizontalAlignment = HorizontalAlignment.Center };
            layout.AddChild(_hint);
            const string help = "Arrows / WASD or click an adjacent tile. Hover over the objects.";
            _hint.Text = help;
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                var cell = new Vector2I(x, y);
                var tile = new ColorRect
                {
                    Position = cell * Tile, Size = Vector2.One * (Tile - 2),
                    Color = new Color((x + y) % 2 == 0 ? "865538" : "74482f")
                };
                room.AddChild(tile);
                if (cell == Door)
                {
                    tile.Color = new Color("376250");
                    tile.AddChild(new Label { Text = "EXIT", Position = new Vector2(12, 18), MouseFilter = Control.MouseFilterEnum.Ignore });
                    tile.TooltipText = "Walk here to return outside.";
                }
                if (cell == Chest || cell == Book)
                {
                    tile.TooltipText = cell == Chest ? "Ironbound chest — locked. A worn crest marks the lid."
                        : "Travel journal — the last page sketches a road to the gold mine.";
                    tile.AddChild(new TextureRect
                    {
                        Texture = cell == Chest ? site.ChestIcon : site.BookIcon, Position = new Vector2(5, 5),
                        Size = new Vector2(52, 52), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = Control.MouseFilterEnum.Ignore
                    });
                    tile.MouseEntered += () => _hint.Text = tile.TooltipText;
                    tile.MouseExited += () => _hint.Text = help;
                }
                tile.GuiInput += input =>
                {
                    if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) MoveTo(cell);
                };
            }
            _pawn = new TextureRect
            {
                Texture = visitor.Portrait.Texture, Position = _cell * Tile, Size = Vector2.One * (Tile - 2),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            room.AddChild(_pawn);
        }

        private void MoveTo(Vector2I next)
        {
            var delta = next - _cell;
            if (Mathf.Abs(delta.X) + Mathf.Abs(delta.Y) != 1 || next.X < 0 || next.Y < 0 ||
                next.X >= Width || next.Y >= Height || next == Chest || next == Book) return;
            if (next == Door) { Leave(); return; }
            _cell = next;
            _pawn.Position = next * Tile;
        }

        public override void _Input(InputEvent input)
        {
            if (input is not InputEventKey { Pressed: true } key) return;
            if (key.Keycode == Key.Escape) { Leave(); return; }
            if (_pawn == null) return;
            var direction = key.Keycode switch
            {
                Key.W or Key.Up => Vector2I.Up, Key.S or Key.Down => Vector2I.Down,
                Key.A or Key.Left => Vector2I.Left, Key.D or Key.Right => Vector2I.Right,
                _ => Vector2I.Zero
            };
            if (direction == Vector2I.Zero) return;
            GetViewport().SetInputAsHandled();
            MoveTo(_cell + direction);
        }

        private void Leave()
        {
            GetViewport().SetInputAsHandled();
            QueueFree();
        }

        public override void _ExitTree()
        {
            if (_pausedOutside) GetTree().Paused = false;
        }
    }
}
