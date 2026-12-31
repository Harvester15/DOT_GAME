using dot_battle_signal_bus.scripts.Combat.Interface;
using dot_battle_signal_bus.scripts.Combat.AI;
using dot_battle_signal_bus.scripts.Combat.Logic;
using Godot;
using Godot.Collections;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace dot_battle_signal_bus.scripts.Combat.Systems
{
    /// <summary>
    /// HOMM-style battle on a hex field. Visuals live under CombatPanel/Homm,
    /// mirroring DarkestCombatSystem — no separate scene file needed.
    /// </summary>
    public partial class HommCombatSystem : BaseCombatSystem
    {
        [ExportGroup("Grid")]
        [Export] public int Columns = 11;
        [Export] public int Rows = 7;

        private Control _homm;
        private HommField _field;             // the hex renderer/input node
        private HexGrid _grid;
        private HommAiController _ai;
        private readonly System.Collections.Generic.Dictionary<BaseUnit, Vector2I> _positions = new();
        private List<BaseUnit> _turnOrder = new();
        private TaskCompletionSource<HommAction> _pendingAction;

        private readonly HashSet<BaseUnit> _defending = new();
        private sealed class Supplies
        {
            public int Mana, Ammo;
            public readonly System.Collections.Generic.Dictionary<HommSpell, int> Effects = new();
        }

        private readonly System.Collections.Generic.Dictionary<BaseUnit, Supplies> _supplies = new();
        public int Mana(BaseUnit unit) => _supplies[unit].Mana;
        public int Ammo(BaseUnit unit) => _supplies[unit].Ammo;
        public int Reach(BaseUnit unit) => Ammo(unit) > 0 ? Math.Max(1, unit.Data?.HommAttackRange ?? 1) : 1;
        public IReadOnlyDictionary<HommSpell, int> Effects(BaseUnit unit) => _supplies[unit].Effects;
        private int Modifier(BaseUnit unit, SpellStat stat) => Effects(unit).Keys
            .Where(s => s.Stat == stat).Sum(s => s.Friendly ? s.Power : -s.Power);
        public int AttackPower(BaseUnit unit) => unit.Attack + Modifier(unit, SpellStat.Attack);
        public int DefensePower(BaseUnit unit) => unit.Defense + Modifier(unit, SpellStat.Defense) + (_defending.Contains(unit) ? 5 : 0);
        private readonly HashSet<BaseUnit> _playerSide = new();
        public BaseUnit ActivePlayerUnit { get; private set; }
        public HommSpell Targeting { get; private set; }
        public event Action InputChanged;

        public override void _Ready()
        {
            _homm = GetNode<Control>("../Homm");
            _homm.Visible = false;
            _field = _homm.GetNode<HommField>("HommField");
            this.Name = "HommCombatSystem";
        }

        public override async Task<CombatResult> Execute(CombatContext context)
        {
            _combatResult = new CombatResult();
            _positions.Clear();
            _supplies.Clear();
            _defending.Clear();
            _playerSide.Clear();
            _playerSide.UnionWith(context._attacker);
            _grid = new HexGrid(Columns, Math.Max(Rows, Math.Max(context._attacker.Count, context._defender.Count)));

            DeployArmies(context._attacker, context._defender);
            foreach (var unit in _positions.Keys)
                _supplies[unit] = new Supplies { Mana = unit.Data?.MaxMana ?? 0, Ammo = unit.Data?.MaxAmmo ?? 0 };
            _ai = new HommAiController();
            _ai.RegisterAgents(_positions.Keys);
            RollInitiative();

            // Hand the field its data and show it.
            _homm.Visible = true;
            _field.Initialize(this);

            // Reuse the existing typed CombatStarted signal.
            SignalBus.Instance.EmitSignal(SignalBus.SignalName.CombatStarted,
                ToArray(context._attacker), ToArray(context._defender));

            try
            {
                await RunBattleLoop();
                PopulateResult(context);
                return _combatResult;
            }
            finally
            {
                ResetInput();
                _field.Initialize(null);
                _homm.Visible = false;
            }
        }

        private void DeployArmies(List<BaseUnit> player, List<BaseUnit> enemy)
        {
            for (int i = 0; i < player.Count; i++)
                Place(player[i], new Vector2I(0, i));
            for (int i = 0; i < enemy.Count; i++)
                Place(enemy[i], new Vector2I(Columns - 1, i));
        }

        private void Place(BaseUnit unit, Vector2I cell)
        {
            if (IsInstanceValid(unit) && unit.CurrentHealth > 0) _positions[unit] = cell;
        }

        private void RollInitiative()
        {
            _turnOrder = _positions.Keys
                .OrderByDescending(u => u.Initiative + Dice.RollD10()).ToList();
        }

        private async Task RunBattleLoop()
        {
            while (!IsBattleOver())
            {
                foreach (var unit in _turnOrder.ToList())
                {
                    if (unit.CurrentHealth <= 0 || IsBattleOver()) continue;
                    SignalBus.Instance.EmitSignal(SignalBus.SignalName.CombatTurnStarted, unit);
                    await TakeTurn(unit);
                    SignalBus.Instance.EmitSignal(SignalBus.SignalName.CombatTurnEnded, unit);
                }
            }
        }

        private async Task TakeTurn(BaseUnit unit)
        {
            _defending.Remove(unit);   // defense bonus lasts only until this unit acts again
            var effects = _supplies[unit].Effects;
            var activeEffects = effects.Keys.ToArray();

            HommAction action = IsPlayerSide(unit)
                ? await RequestPlayerAction(unit)
                : DecideEnemyAction(unit);

            switch (action.Type)
            {
                case HommActionType.Move: MoveUnit(unit, action.TargetCell); break;
                case HommActionType.Attack: if (action.TargetUnit != null) Attack(unit, action.TargetUnit); break;
                case HommActionType.Cast: ResolveCast(unit, action.TargetUnit, action.Spell); break;
                case HommActionType.Defend: _defending.Add(unit); break;   // grant the bonus
                case HommActionType.Wait:
                default: break;
            }
            foreach (var spell in activeEffects)
            {
                if (action.Spell == spell && action.TargetUnit == unit) continue;
                if (--effects[spell] <= 0) effects.Remove(spell);
            }
            _field.Refresh();
        }

        private void MoveUnit(BaseUnit unit, Vector2I target)
        {
            if (IsLegal(unit, HommAction.Move(target))) Place(unit, target);
        }

        // Apply the bonus in Attack():
        private void Attack(BaseUnit attacker, BaseUnit defender)
        {
            if (_grid.Distance(_positions[attacker], _positions[defender]) > 1) _supplies[attacker].Ammo--;
            int damage = Dice.RollDamage(attacker) + AttackPower(attacker);
            DealDamage(attacker, defender, Mathf.Max(1, damage - DefensePower(defender)));
        }

        private void DealDamage(BaseUnit attacker, BaseUnit defender, int mitigated)
        {
            defender.TakeDamage(mitigated);
            SignalBus.Instance.EmitSignal(SignalBus.SignalName.CombatDamage, attacker, defender, mitigated);

            if (defender.CurrentHealth <= 0)
            {
                UpdateBattleReport(attacker, defender);
                _combatResult.AddLoss(defender);
                _turnOrder.Remove(defender);
                _positions.Remove(defender);
            }
        }

        public IEnumerable<BaseUnit> AffectedUnits(BaseUnit caster, BaseUnit center, HommSpell spell)
        {
            var origin = _positions[center];
            return _positions.Where(pair => spell.Affects(IsPlayerSide(pair.Key) == IsPlayerSide(caster),
                    pair.Key.CurrentHealth, pair.Key.MaxHealth) && _grid.Distance(origin, pair.Value) <= spell.Radius)
                .Select(pair => pair.Key);
        }

        private void ResolveCast(BaseUnit caster, BaseUnit center, HommSpell spell)
        {
            _supplies[caster].Mana -= spell.ManaCost;
            foreach (var target in AffectedUnits(caster, center, spell).ToArray())
            {
                switch (spell.Effect)
                {
                    case SpellEffect.Heal:
                        target.CurrentHealth = Math.Min(target.MaxHealth, target.CurrentHealth + spell.Power);
                        var bar = target.Portrait?.GetNodeOrNull<ProgressBar>("HealthBar");
                        if (bar != null) bar.Value = target.CurrentHealth;
                        SignalBus.Instance.EmitSignal(SignalBus.SignalName.UnitHealthChanged, target);
                        break;
                    case SpellEffect.Damage:
                        DealDamage(caster, target, spell.Power);
                        break;
                    default:
                        _supplies[target].Effects[spell] = spell.Duration;
                        break;
                }
            }
        }

        private HommAction DecideEnemyAction(BaseUnit unit)
        {
            var action = _ai.Decide(unit, _grid, _positions, reach: Reach, opponent: IsPlayerSide);
            return IsLegal(unit, action) ? action : HommAction.Wait();
        }

        // --- UI handshake ---
        private Task<HommAction> RequestPlayerAction(BaseUnit unit)
        {
            _pendingAction = new TaskCompletionSource<HommAction>();
            var task = _pendingAction.Task;
            ActivePlayerUnit = unit;
            InputChanged?.Invoke();
            return task;
        }

        public bool CanAfford(BaseUnit unit, HommSpell spell) => spell != null && unit?.Data?.KnownSpells != null &&
            unit.Data.KnownSpells.Contains(spell) && spell.ManaCost > 0 && Mana(unit) >= spell.ManaCost;

        public void BeginCastTargeting(HommSpell spell)
        {
            if (!CanAfford(ActivePlayerUnit, spell)) return;
            Targeting = spell;
            InputChanged?.Invoke();
        }

        public void CancelTargeting()
        {
            if (Targeting == null) return;
            Targeting = null;
            InputChanged?.Invoke();
        }

        private void ResetInput()
        {
            _pendingAction = null;
            ActivePlayerUnit = null;
            Targeting = null;
            InputChanged?.Invoke();
        }

        private bool IsLegal(BaseUnit actor, HommAction action)
        {
            if (actor == null || !_positions.TryGetValue(actor, out var from) || actor.CurrentHealth <= 0) return false;
            if (action.Type is HommActionType.Defend or HommActionType.Wait) return true;
            if (action.Type == HommActionType.Move)
                return _grid.InBounds(action.TargetCell) && !IsOccupied(action.TargetCell) &&
                    _grid.Distance(from, action.TargetCell) <= actor.MovementRange;

            var target = action.TargetUnit;
            if (target == null || !_positions.TryGetValue(target, out var to) || target.CurrentHealth <= 0) return false;
            int distance = _grid.Distance(from, to);
            bool ally = IsPlayerSide(actor) == IsPlayerSide(target);
            return action.Type switch
            {
                HommActionType.Attack => !ally && distance <= Reach(actor),
                HommActionType.Cast => CanAfford(actor, action.Spell) && distance <= action.Spell.Range &&
                    action.Spell.Affects(ally, target.CurrentHealth, target.MaxHealth),
                _ => false
            };
        }

        private bool CanSubmit(HommAction action) => _pendingAction != null &&
            action.Spell == Targeting && IsLegal(ActivePlayerUnit, action);

        public HommAction? ActionAt(Vector2I cell)
        {
            var target = UnitAt(cell);
            var action = Targeting != null ? HommAction.Cast(target, Targeting)
                : target != null ? HommAction.Attack(target) : HommAction.Move(cell);
            return CanSubmit(action) ? action : null;
        }

        public void SubmitPlayerAction(HommAction action)
        {
            if (!CanSubmit(action)) return;
            var pending = _pendingAction;
            ResetInput();
            pending.TrySetResult(action);
        }

        // --- Helpers ---
        public HexGrid Grid => _grid;
        public IReadOnlyDictionary<BaseUnit, Vector2I> Positions => _positions;
        public bool IsPlayerSide(BaseUnit u) => _playerSide.Contains(u);
        public bool IsOccupied(Vector2I cell) => _positions.ContainsValue(cell);
        public BaseUnit UnitAt(Vector2I cell) =>
            _positions.FirstOrDefault(kv => kv.Value == cell).Key;

        private bool IsBattleOver()
        {
            bool p = _positions.Keys.Any(u => IsPlayerSide(u) && u.CurrentHealth > 0);
            bool e = _positions.Keys.Any(u => !IsPlayerSide(u) && u.CurrentHealth > 0);
            return !p || !e;
        }

        private void PopulateResult(CombatContext ctx)
        {
            bool playerWon = _positions.Keys.Any(u => IsPlayerSide(u) && u.CurrentHealth > 0);
            _combatResult.Winners = _positions.Keys.Where(u => IsPlayerSide(u) == playerWon).ToList();
        }

        private static Array<BaseUnit> ToArray(List<BaseUnit> units)
        {
            var arr = new Array<BaseUnit>();
            foreach (var u in units) arr.Add(u);
            return arr;
        }
    }
}
