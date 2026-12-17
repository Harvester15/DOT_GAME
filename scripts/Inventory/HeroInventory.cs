using System;
using System.Collections.Generic;
using System.Linq;

namespace dot_battle_signal_bus.scripts.Inventory
{
    public sealed class HeroInventory
    {
        private readonly List<ItemDefinition> _items = new();
        private readonly Dictionary<EquipmentSlot, ItemDefinition> _equipment = new();

        public event Action Changed;

        public int Capacity { get; }

        public IReadOnlyList<ItemDefinition> Items => _items.AsReadOnly();

        public HeroInventory(int capacity)
        {
            if (capacity < 1)
                throw new ArgumentOutOfRangeException(nameof(capacity));

            Capacity = capacity;
        }

        public bool TryAdd(ItemDefinition item)
        {
            if (item == null ||
                string.IsNullOrWhiteSpace(item.ItemId) ||
                _items.Count >= Capacity)
            {
                return false;
            }

            // Copies of one definition are allowed; conflicting definitions are not.
            if (_items.Any(existing =>
                existing.ItemId == item.ItemId &&
                !ReferenceEquals(existing, item)))
            {
                return false;
            }

            _items.Add(item);
            Changed?.Invoke();
            return true;
        }

        public bool TryRemoveAt(int index)
        {
            if (index < 0 || index >= _items.Count)
                return false;

            var item = _items[index];
            _items.RemoveAt(index);

            if (!_items.Contains(item))
                _equipment.Remove(item.Slot);

            Changed?.Invoke();
            return true;
        }

        public bool TryEquip(ItemDefinition item)
        {
            if (item == null ||
                item.Slot == EquipmentSlot.None ||
                !_items.Contains(item))
            {
                return false;
            }

            // Replaces the previous item in that slot.
            _equipment[item.Slot] = item;
            Changed?.Invoke();
            return true;
        }

        public bool Unequip(EquipmentSlot slot)
        {
            if (!_equipment.Remove(slot))
                return false;

            Changed?.Invoke();
            return true;
        }

        public bool IsEquipped(ItemDefinition item)
        {
            return item != null &&
                   _equipment.TryGetValue(item.Slot, out var equipped) &&
                   ReferenceEquals(equipped, item);
        }

        public ItemDefinition GetEquipped(EquipmentSlot slot)
        {
            return _equipment.TryGetValue(slot, out var item) ? item : null;
        }

        public int AttackBonus => _equipment.Values.Sum(item => item.AttackBonus);
        public int DefenseBonus => _equipment.Values.Sum(item => item.DefenseBonus);
        public int MoraleBonus => _equipment.Values.Sum(item => item.MoraleBonus);
        public int LuckBonus => _equipment.Values.Sum(item => item.LuckBonus);
    }
}
