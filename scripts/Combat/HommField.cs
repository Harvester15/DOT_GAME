using dot_battle_signal_bus.scripts.Combat.Logic;
using dot_battle_signal_bus.scripts.Combat.Systems;
using Godot;
using System.Collections.Generic;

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
        private readonly Dictionary<BaseUnit, int> _health = new();
        private readonly List<Label> _numbers = new();
        private PanelContainer _details;
        private Label _detailsText;
        private BaseUnit _inspected;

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
            _details = new PanelContainer { Visible = false, MouseFilter = MouseFilterEnum.Stop, ZIndex = 2 };
            _details.AddThemeStyleboxOverride("panel", new StyleBoxFlat
            {
                BgColor = new Color("17202bf5"), BorderColor = new Color("dbb875"),
                BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2, BorderWidthBottom = 2,
                ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 10, ContentMarginBottom = 10,
                CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6, CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6
            });
            _detailsText = new Label { MouseFilter = MouseFilterEnum.Ignore };
            _details.AddChild(_detailsText);
            _details.GuiInput += input =>
            {
                if (input is InputEventMouseButton { Pressed: true })
                {
                    _details.AcceptEvent();
                    CloseDetails();
                }
            };
            AddChild(_details);
            Resized += FitGrid;
            MouseExited += () => SetCursor(null);
        }

        internal static string DisplayName(BaseUnit unit)
        {
            if (!string.IsNullOrWhiteSpace(unit.UnitName) && unit.UnitName != "Unit") return unit.UnitName;
            if (!string.IsNullOrWhiteSpace(unit.Data?.UnitName)) return unit.Data.UnitName;
            var path = unit.Data?.ResourcePath;
            if (!string.IsNullOrEmpty(path) && !path.Contains("::"))
                return System.IO.Path.GetFileNameWithoutExtension(path).Capitalize();
            return unit.Name.ToString();
        }

        internal static string DamageRange(BaseUnit unit)
        {
            var dice = unit.Data?.Dmg ?? unit.Dmg;
            if (dice == null) return unit.Attack.ToString();
            int bonus = unit.Attack + dice.DamageModifier;
            return $"{bonus + dice.DamageCount}–{bonus + dice.DamageCount * dice.DamageSides}";
        }

        private void CloseDetails()
        {
            _inspected = null;
            _details.Hide();
        }

        private void Inspect(BaseUnit unit, Vector2 point)
        {
            if (unit == null || unit == _inspected)
            {
                CloseDetails();
                return;
            }
            _inspected = unit;
            var side = _system.IsPlayerSide(unit) ? "Ally" : "Enemy";
            var range = Mathf.Clamp(unit.Data?.HommAttackRange ?? 1, 1, 4);
            _detailsText.Text = $"{DisplayName(unit)}  ·  {side}\n" +
                $"HP  {unit.CurrentHealth}/{unit.MaxHealth}\n" +
                $"Damage  {DamageRange(unit)} before defense\n" +
                $"Attack  {unit.Attack}     Defense  {unit.Defense}\n" +
                $"Move  {unit.MovementRange}     Range  {range}     Initiative  {unit.Initiative}";
            foreach (var spell in HommSpell.All)
                if (unit.Data?.KnownSpells.HasFlag(spell.Id) == true)
                    _detailsText.Text += $"\n{spell.Name}  ·  {spell.Power} {(spell.IsHeal ? "healing" : "damage")}  ·  range {spell.Range}";
            _details.Show();
            _details.ResetSize();
            var position = point + new Vector2(16, 12);
            if (position.X + _details.Size.X > Size.X) position.X = point.X - _details.Size.X - 16;
            _details.Position = position.Clamp(Vector2.Zero, (Size - _details.Size).Max(Vector2.Zero));
        }

        private void FitGrid()
        {
            CloseDetails();
            if (_grid == null || Size.X <= 8 || Size.Y <= 8) return;
            var inset = new Vector2(4, 4);
            _grid.FitToArea(Size - 2 * inset, inset);
            QueueRedraw();
        }

        public void Initialize(HommCombatSystem system)
        {
            if (_system != null)
            {
                _system.InputChanged -= Refresh;
                SignalBus.Instance.UnitHealthChanged -= OnHealthChanged;
            }
            _health.Clear();
            foreach (var number in _numbers) number.QueueFree();
            _numbers.Clear();
            _system = system;
            if (_system != null)
            {
                foreach (var unit in system.Positions.Keys) _health[unit] = unit.CurrentHealth;
                SignalBus.Instance.UnitHealthChanged += OnHealthChanged;
                _system.InputChanged += Refresh;
            }
            FitGrid();
            Refresh();
        }

        public override void _ExitTree() => Initialize(null);

        public void Refresh()
        {
            CloseDetails();
            SetCursor(null);
            QueueRedraw();
        }

        private void OnHealthChanged(BaseUnit unit)
        {
            if (!_health.TryGetValue(unit, out int previous) || !_system.Positions.TryGetValue(unit, out var cell)) return;
            int change = unit.CurrentHealth - previous;
            if (change == 0) return;
            _health[unit] = unit.CurrentHealth;
            if (_inspected == unit) CloseDetails();
            QueueRedraw();

            var number = new Label
            {
                Text = $"{change:+0;-0}", MouseFilter = MouseFilterEnum.Ignore, ZIndex = 1,
                Modulate = change > 0 ? new Color("78ffad") : new Color("ff7970")
            };
            number.AddThemeFontSizeOverride("font_size", 23);
            number.AddThemeColorOverride("font_outline_color", Colors.Black);
            number.AddThemeConstantOverride("outline_size", 6);
            AddChild(number);
            _numbers.Add(number);
            var center = _grid.CellToWorld(cell);
            number.Position = (center - number.GetMinimumSize() / 2).Clamp(Vector2.Zero, (Size - number.GetMinimumSize()).Max(Vector2.Zero));
            var tween = number.CreateTween();
            tween.TweenProperty(number, "position:y", Mathf.Max(0, number.Position.Y - 46), 0.85).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            tween.Parallel().TweenProperty(number, "modulate:a", 0f, 0.35).SetDelay(0.5);
            tween.Finished += () =>
            {
                _numbers.Remove(number);
                number.QueueFree();
            };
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
                float width = _grid.HexWidth * 0.48f;
                var bar = pos + new Vector2(-width / 2, _grid.HexHeight * 0.32f);
                float fraction = Mathf.Clamp((float)unit.CurrentHealth / Mathf.Max(1, unit.MaxHealth), 0f, 1f);
                DrawRect(new Rect2(bar - Vector2.One, new Vector2(width + 2, 6)), new Color("121720"));
                DrawRect(new Rect2(bar, new Vector2(width * fraction, 4)),
                    _system.IsPlayerSide(unit) ? new Color("62dcad") : new Color("ff796b"));
            }
        }

        public override void _Input(InputEvent @event)
        {
            if (_system == null || !IsVisibleInTree()) return;
            if (_inspected != null && @event is InputEventKey { Pressed: true, Keycode: Key.Escape })
            {
                CloseDetails();
                GetViewport().SetInputAsHandled();
                return;
            }
            if (_system.Targeting == null) return;
            if (@event is InputEventKey { Pressed: true, Keycode: Key.Escape } or
                InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right })
            {
                GetViewport().SetInputAsHandled();
                _system.CancelTargeting();
            }
        }

        public override void _GuiInput(InputEvent @event)
        {
            if (_system == null || @event is not InputEventMouse mouse) return;
            var cell = _grid.WorldToCell(mouse.Position);
            if (mouse is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right })
            {
                AcceptEvent();
                Inspect(cell.HasValue ? _system.UnitAt(cell.Value) : null, mouse.Position);
                return;
            }
            if (_system.ActivePlayerUnit == null) return;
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
