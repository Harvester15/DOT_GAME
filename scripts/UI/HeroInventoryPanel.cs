using dot_battle_signal_bus.scripts.Actors.Units;
using dot_battle_signal_bus.scripts.Inventory;
using Godot;

namespace dot_battle_signal_bus.scripts.UI
{
    public partial class HeroInventoryPanel : PanelContainer
    {
        private HeroInventory _inventory;
        private Label _title;
        private ItemList _items;
        private RichTextLabel _description;
        private Button _equipButton;
        private int _selectedIndex = -1;

        public override void _Ready()
        {
            CustomMinimumSize = new Vector2(420, 400);

            var layout = new VBoxContainer();
            AddChild(layout);

            _title = new Label { Text = "Inventory" };
            layout.AddChild(_title);

            _items = new ItemList
            {
                CustomMinimumSize = new Vector2(380, 200),
                SizeFlagsVertical = SizeFlags.ExpandFill
            };
            layout.AddChild(_items);

            _description = new RichTextLabel
            {
                CustomMinimumSize = new Vector2(380, 100),
                BbcodeEnabled = false
            };
            layout.AddChild(_description);

            _equipButton = new Button
            {
                Text = "Equip",
                Disabled = true
            };
            layout.AddChild(_equipButton);

            _items.ItemSelected += OnItemSelected;
            _equipButton.Pressed += OnEquipPressed;

            Refresh();
        }

        public void Bind(Hero hero)
        {
            if (_inventory != null)
                _inventory.Changed -= Refresh;

            _inventory = GodotObject.IsInstanceValid(hero)
                ? hero.Inventory
                : null;

            if (_inventory != null)
                _inventory.Changed += Refresh;

            _selectedIndex = -1;
            Refresh();
        }

        public override void _ExitTree()
        {
            if (_inventory != null)
                _inventory.Changed -= Refresh;
        }

        private void Refresh()
        {
            if (_items == null)
                return;

            _items.Clear();

            if (_inventory == null)
            {
                _title.Text = "No hero selected";
                ShowSelection();
                return;
            }

            _title.Text = $"Inventory ({_inventory.Items.Count}/{_inventory.Capacity})";

            foreach (var item in _inventory.Items)
            {
                string suffix = _inventory.IsEquipped(item) ? " [equipped]" : "";
                _items.AddItem(item.DisplayName + suffix, item.Icon);
            }

            if (_selectedIndex >= _inventory.Items.Count)
                _selectedIndex = -1;

            if (_selectedIndex >= 0)
                _items.Select(_selectedIndex);

            ShowSelection();
        }

        private void OnItemSelected(long index)
        {
            _selectedIndex = (int)index;
            ShowSelection();
        }

        private ItemDefinition SelectedItem()
        {
            if (_inventory == null ||
                _selectedIndex < 0 ||
                _selectedIndex >= _inventory.Items.Count)
            {
                return null;
            }

            return _inventory.Items[_selectedIndex];
        }

        private void ShowSelection()
        {
            var item = SelectedItem();

            if (item == null)
            {
                _description.Text = "";
                _equipButton.Disabled = true;
                return;
            }

            _description.Text =
                $"{item.DisplayName}\n\n{item.Description}\n\n" +
                $"Slot: {item.Slot}\n" +
                $"Attack: {item.AttackBonus:+0;-0;0}  " +
                $"Defense: {item.DefenseBonus:+0;-0;0}\n" +
                $"Morale: {item.MoraleBonus:+0;-0;0}  " +
                $"Luck: {item.LuckBonus:+0;-0;0}";

            _equipButton.Disabled = item.Slot == EquipmentSlot.None;
            _equipButton.Text = _inventory.IsEquipped(item) ? "Unequip" : "Equip";
        }

        private void OnEquipPressed()
        {
            var item = SelectedItem();
            if (item == null)
                return;

            if (_inventory.IsEquipped(item))
                _inventory.Unequip(item.Slot);
            else
                _inventory.TryEquip(item);
        }
    }
}