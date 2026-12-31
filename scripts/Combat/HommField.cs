using dot_battle_signal_bus.scripts.Combat.Logic;
using dot_battle_signal_bus.scripts.Combat.Systems;
using Godot;

namespace dot_battle_signal_bus.scripts.Combat
{


    /// <summary>
    /// Visual + input layer for HOMM combat. Add as "HommField" under
    /// CombatPanel/Homm. Draws hexes/units and turns clicks into actions.
    /// </summary>
    public partial class HommField : Control
    {
        // Swappable art — assign in the editor.
        [Export] public Texture2D FieldBackground;
        [Export] public Texture2D HexTileTexture;
        [Export] public Color MoveTint = new Color(0.3f, 0.6f, 1f, 0.5f);
        [Export] public Color AttackTint = new Color(1f, 0.3f, 0.3f, 0.5f);
        [Export] public Color DefaultTint = new Color(1f, 1f, 1f, 0.15f);

        private HommCombatSystem _system;
        private HexGrid _grid => _system?.Grid;

        [ExportGroup("Cursors")]
        [Export] public Texture2D AttackCursor;   // res://resources/cursors/attack.png
        [Export] public Texture2D CastCursor;     // res://resources/cursors/cast.png
        [Export] public Texture2D MoveCursor;     // res://resources/cursors/move.png


        private Texture2D _cursor;

        private void SetCursor(Texture2D tex)
        {
            if (_cursor == tex) return;
            _cursor = tex;
            if (tex != null)
                Input.SetCustomMouseCursor(tex, Input.CursorShape.Arrow, tex.GetSize() / 2);
            else
                Input.SetCustomMouseCursor(null);   // restore default
        }

        public override void _Ready()
        {
            Resized += FitGrid;
            MouseExited += () => SetCursor(null);
        }

        private void FitGrid()
        {
            if (_grid == null || Size.X <= 8 || Size.Y <= 8) return;
            var inset = new Vector2(4, 4);
            _grid.FitToArea(Size - 2 * inset, inset);
            QueueRedraw();
        }

        public void Initialize(HommCombatSystem system)
        {
            if (_system != null) _system.InputChanged -= Refresh;
            _system = system;
            if (_system != null) _system.InputChanged += Refresh;
            FitGrid();
            Refresh();
        }

        public override void _ExitTree() => Initialize(null);

        public void Refresh()
        {
            SetCursor(null);
            QueueRedraw();
        }

        public override void _Draw()
        {
            if (_grid == null) return;

            if (FieldBackground != null)
                DrawTextureRect(FieldBackground, new Rect2(Vector2.Zero, Size), false);

            // Hexes — drawn as polygons via shared Utils helpers.
            for (int y = 0; y < _grid.Rows; y++)
                for (int x = 0; x < _grid.Columns; x++)
                {
                    var cell = new Vector2I(x, y);
                    var tint = _system.ActionAt(cell)?.Type switch
                    {
                        HommActionType.Move => MoveTint,
                        HommActionType.Attack => AttackTint,
                        HommActionType.Cast => _system.Targeting.IsHeal ? new Color(0.2f, 1f, 0.4f, 0.65f) : new Color(0.7f, 0.3f, 1f, 0.65f),
                        _ => DefaultTint
                    };

                    var verts = _grid.Corners(cell);
                    DrawColoredPolygon(verts, tint);
                    DrawPolyline(Utils.Utils.ClosePolygon(verts), new Color(1, 1, 1, 0.35f), 1.5f);
                }

            // Units — scaled to fit a cell (not native sprite size).
            foreach (var kv in _system.Positions)
            {
                var unit = kv.Key;
                var pos = _grid.CellToWorld(kv.Value);
                var sprite = unit.Data?.HommSprite ?? unit.GetActiveTexture() ?? unit.Portrait?.Texture;

                if (unit == _system.ActivePlayerUnit)
                    DrawPolyline(Utils.Utils.ClosePolygon(_grid.Corners(kv.Value)), Colors.Gold, 3);

                if (sprite != null)
                {
                    var texSize = sprite.GetSize();
                    float target = Mathf.Min(_grid.HexWidth, _grid.HexHeight) * 0.66f;
                    float scale = target / Mathf.Max(texSize.X, texSize.Y);
                    var drawn = texSize * scale;

                    DrawSetTransform(pos, 0, new Vector2(_system.IsPlayerSide(unit) ? 1 : -1, 1));
                    DrawTextureRect(sprite, new Rect2(-drawn / 2, drawn), false);
                    DrawSetTransform(Vector2.Zero);
                }
            }
        }

        public override void _Input(InputEvent @event)
        {
            if (_system?.Targeting == null || !IsVisibleInTree()) return;
            if (@event is InputEventKey { Pressed: true, Keycode: Key.Escape } or
                InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right })
            {
                GetViewport().SetInputAsHandled();
                _system.CancelTargeting();
            }
        }

        public override void _GuiInput(InputEvent @event)
        {
            if (_system?.ActivePlayerUnit == null || @event is not InputEventMouse mouse) return;
            var cell = _grid.WorldToCell(mouse.Position);
            var action = cell.HasValue ? _system.ActionAt(cell.Value) : null;
            if (mouse is InputEventMouseMotion)
            {
                SetCursor(action?.Type switch
                {
                    HommActionType.Attack => AttackCursor,
                    HommActionType.Cast => CastCursor,
                    HommActionType.Move => MoveCursor,
                    _ => null
                });
            }
            else if (mouse is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            {
                AcceptEvent();
                if (action.HasValue) _system.SubmitPlayerAction(action.Value);
            }
        }



    }
}
