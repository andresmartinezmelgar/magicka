using Arcana.Core;
using Godot;

namespace Arcana.Client;

public partial class EquipmentPanel
{
    private Control _itemPicker = null!;
    private ElementTextLabel _pickerHelp = null!, _pickerEmpty = null!, _pickerStatus = null!;
    private ContentScrollContainer _pickerScroll = null!;
    private GridContainer _pickerGrid = null!;
    private readonly Dictionary<string, Button> _itemButtons = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Button> _trashButtons = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Button> _upgradeButtons = new(StringComparer.Ordinal);
    private static Texture2D? _trashIcon, _equipIcon, _upgradeIcon;
    [System.Diagnostics.CodeAnalysis.MemberNotNull(nameof(_trashIcon), nameof(_equipIcon), nameof(_upgradeIcon))]
    internal static void PrepareIcons()
    {
        _trashIcon ??= GD.Load<Texture2D>("res://Assets/Inventory/trash.svg") ?? throw new InvalidDataException("No se pudo cargar el icono de venta.");
        _equipIcon ??= GD.Load<Texture2D>("res://Assets/Inventory/equip.svg") ?? throw new InvalidDataException("No se pudo cargar el icono de equipar.");
        _upgradeIcon ??= GD.Load<Texture2D>("res://Assets/Inventory/upgrade.svg") ?? throw new InvalidDataException("No se pudo cargar el icono de mejora.");
    }
    internal bool PickerVisible => _itemPicker.Visible;
    internal int PickerColumns => _pickerGrid.Columns;
    internal string[] PickerItems => _itemButtons.Keys.ToArray();

    private void BuildItemPicker()
    {
        var box = new VBoxContainer { Name = "EquipmentItemPicker" }; _itemPicker = box;
        box.AddThemeConstantOverride("separation", 4); _rightHost.AddChild(box); Ui.Full(box);
        BuildBulkActions(box);
        _pickerHelp = Ui.TextBlock("", 13, Ui.Muted); _pickerHelp.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _pickerStatus = Ui.TextBlock("", 14, Ui.Gold); _pickerStatus.Name = "EquipmentPickerStatus"; _pickerStatus.AutowrapMode = TextServer.AutowrapMode.WordSmart; _pickerStatus.Visible = false;
        _pickerScroll = new ContentScrollContainer { Name = "EquipmentPickerScroll", SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        box.AddChild(_pickerScroll); Ui.VisibleVerticalScroll(_pickerScroll);
        var body = new VBoxContainer { Name = "EquipmentPickerBody", SizeFlagsHorizontal = SizeFlags.ExpandFill }; _pickerScroll.AddChild(body);
        body.AddThemeConstantOverride("separation", 6); body.AddChild(_pickerStatus);
        _pickerGrid = new GridContainer { Name = "EquipmentPickerGrid", Columns = 2, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _pickerGrid.AddThemeConstantOverride("h_separation", 10); _pickerGrid.AddThemeConstantOverride("v_separation", 10); body.AddChild(_pickerGrid);
        _pickerEmpty = Ui.TextBlock("No tienes objetos para esta zona.", 17, Ui.Muted); _pickerEmpty.AutowrapMode = TextServer.AutowrapMode.WordSmart; body.AddChild(_pickerEmpty); body.AddChild(_pickerHelp);
        _pickerScroll.Resized += UpdatePickerColumns; BuildQuickActions();
    }

    private void OpenItemPicker(EquipmentSlot slot)
    {
        if (_busy) return;
        if (_selectedSlot != slot) ResetQuickActions();
        _selectedSlot = slot; Render();
        _itemButtons.Clear(); _trashButtons.Clear(); _upgradeButtons.Clear(); Clear(_pickerGrid);
        var allChoices = Choices(slot);
        string equipped = _draft?.Loadout.Get(slot) ?? "";
        var choices = EquipmentQuery.Sort(allChoices, equippedId: equipped);
        _optionAItemsTab!.Text = EquipmentCatalogue.SlotName(slot) + $" · {choices.Length}";
        _pickerHelp.Text = BotInventory ? "Equipa, vende o mejora piezas de este bot con su oro de partida." :
            "";
        if (AutomaticSurvivalEquipment)
            _pickerHelp.Text += _defensePlayer!.ManualEquipmentSlots.Contains(slot)
                ? " Esta ranura conserva tu elección manual. Aplicar la configuración predeterminada restablece la selección automática."
                : " Puedes equipar otra pieza: tu elección se mantendrá en esta ranura y las demás seguirán en automático.";
        if (TemporaryInventory && !BotInventory && _defensePlayer!.Items.Length >= DefenseRules.InventoryLimit)
            _pickerHelp.Text += " " + DefenseRules.InventoryFullNotice;
        if (_main.DefensiveAssistanceActive) _pickerHelp.Text += " Supervivencia máxima: tu mago mantiene el escudo y se aleja de los enemigos. Puede recibir daño.";
        _pickerHelp.Visible = !string.IsNullOrWhiteSpace(_pickerHelp.Text);
        PrepareIcons();
        foreach (var item in choices)
        {
            bool selected = item.Id == equipped;
            var card = new PanelContainer { Name = "EquipmentCard_" + item.Id, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            var style = Ui.Panel(new Color(selected ? "185184" : "122743"), 8, selected ? Ui.Gold : TierColor(item.Tier));
            style.ContentMarginLeft = style.ContentMarginRight = 8;
            style.ContentMarginTop = style.ContentMarginBottom = 6;
            card.AddThemeStyleboxOverride("panel", style); _pickerGrid.AddChild(card);
            var body = new VBoxContainer(); body.AddThemeConstantOverride("separation", 4); card.AddChild(body);
            var entry = _defensePlayer?.Items.FirstOrDefault(i => i.Item.Id == item.Id);
            int itemLevel = entry?.Upgrades ?? item.UpgradeLevel;
            var heading = new HBoxContainer(); body.AddChild(heading);
            var plate = EquipmentIcons.Heading(item, itemLevel);
            plate.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            heading.AddChild(plate);
            if (!BotInventory) BuildItemPreferences(heading, item);
            // Toda la anchura sirve para describir la pieza, sin una columna vacía de acciones.
            var description = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            description.AddThemeConstantOverride("separation", 3); body.AddChild(description);
            EquipmentIcons.AddBadges(description, item.Slot, item.Family, item.Affix, itemLevel);
            BuildSaleSelection(description, item);
            if (selected) description.AddChild(Ui.TextBlock("Equipada", 14, Ui.Gold));
            // Acciones en una sola fila, inmediatamente bajo los efectos. El coste
            // y la etiqueta permanecen visibles; las áreas táctiles no se reducen.
            var actions = new HBoxContainer { Name = "EquipmentCardActions", SizeFlagsHorizontal = SizeFlags.ExpandFill };
            actions.AddThemeConstantOverride("separation", 6); body.AddChild(actions);
            var ringPreview = item.Slot == EquipmentSlot.MagicRing && _draft != null
                ? EquipmentQuery.Preview(_draft, item, _itemLevels) : null;
            var stats = Ui.Table(2, "EquipmentItemStats_" + item.Id); body.AddChild(stats);
            RenderItemStats(stats, item);
            var extra = new VBoxContainer();
            AddItemEffects(extra, ItemEffects(item, itemLevel, ringPreview?.After.Modifiers), "EquipmentItemEffects_" + item.Id);
            AddComparison(extra, item, ringPreview);
            var moreRows = stats.GetChildren().OfType<Control>().Skip(6).ToArray();
            if (moreRows.Length > 0 || extra.GetChildCount() > 0)
            {
                foreach (var row in moreRows) row.Hide();
                var toggle = Ui.Disclosure(body, extra, selected ? "Detalles" : "Detalles y comparación",
                    "EquipmentDetails_" + item.Id, "Ocultar detalles");
                toggle.Toggled += open => { foreach (var row in moreRows) row.Visible = open; };
            }
            else extra.Free();
            if (entry != null) description.AddChild(Ui.TextBlock($"Mejoras: {entry.Upgrades} / 10", 15, Ui.Muted));
            string proceeds = BotInventory ? " para el bot." : TemporaryInventory ? " de esta partida." : ".";
            var trash = PickerAction(actions, "EquipmentTrash_", item.Id, _trashIcon, Ui.Red, $"Vender\n+{item.SaleGold} oro",
                $"Vender esta pieza por {item.SaleGold} oro" + proceeds +
                (!CanSellInventory ? " " + SaleBlockedReason : "") +
                (Ui.IsMobile ? " Doble toque para vender sin confirmar." : " Doble clic para vender sin confirmar."), () => ClickSell(item.Id));
            trash.SetMeta("sale_item_id", item.Id);
            _trashButtons.Add(item.Id, trash);
            if (SaleEquipped(item.Id)) trash.TooltipText = "Pieza equipada: venta bloqueada. Elige otra pieza para poder vender esta.";
            else if (Preferences.Protected(item.Id)) trash.TooltipText = BotInventory ? "Favorito del bot: venta bloqueada." :
                "Favorito: venta bloqueada. Desmarca el favorito para poder vender esta pieza.";
            var equip = PickerAction(actions, "EquipmentEquip_", item.Id, _equipIcon, Ui.Blue,
                selected ? "Desequipar" : "Equipar", selected ? "Quitar esta pieza equipada." :
                BotInventory ? "Equipar esta pieza en el bot." : "Equipar esta pieza. Se guardará al salir del inventario.",
                () => ChooseItem(selected ? "" : item.Id));
            _itemButtons.Add(item.Id, equip);
            bool supportsUpgrade = entry != null || RingEffects.IsRing(item.Slot);
            if (!supportsUpgrade) continue;
            bool maximum = !ItemAffixes.CanUpgrade(item, itemLevel);
            int cost = maximum ? 0 : entry != null ? DefenseRules.SurvivalUpgradeCost(item.Tier, itemLevel)
                : DefenseRules.UpgradeCost(item.Tier, itemLevel);
            string currency = BotInventory ? "del bot" : entry == null ? "de cuenta" : "de partida";
            long availableGold = _defensePlayer?.Gold ?? _draft?.Gold ?? 0;
            var upgrade = PickerAction(actions, "EquipmentUpgrade_", item.Id, _upgradeIcon, Ui.Health,
                maximum ? "Máximo" : $"Mejorar\n{cost} oro",
                maximum ? "Esta pieza ha alcanzado su límite de mejora." :
                $"Mejorar por {cost} oro {currency}. Mejora {itemLevel + 1} / 10." +
                (RingEffects.IsRing(item.Slot) ? " El efecto del anillo progresa con su nivel." : "") +
                (availableGold < cost ? $" Faltan {cost - availableGold} oro." : ""), () => ClickUpgrade(item.Id));
            _upgradeButtons.Add(item.Id, upgrade);
            string blocked = UpgradeBlockedReason(item.Id);
            if (blocked.Length > 0)
            {
                var reason = Ui.TextBlock(blocked, 14, Ui.Muted); reason.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                description.AddChild(reason);
            }
        }
        // GridContainer no reserva una columna sin hijos: la celda vacía
        // conserva la mitad derecha cuando hay uno o un número impar de objetos.
        if (choices.Length % 2 != 0)
            _pickerGrid.AddChild(new Control { Name = "EquipmentEmptyCell", SizeFlagsHorizontal = SizeFlags.ExpandFill,
                MouseFilter = MouseFilterEnum.Ignore, FocusMode = FocusModeEnum.None });
        _pickerEmpty.Text = BotInventory ? "Este bot no tiene objetos para esta zona." : "No tienes objetos para esta zona.";
        _pickerEmpty.Visible = choices.Length == 0;
        UpdatePickerActions();
        UpdateBulkActions();
        SwitchOptionAEquipment(false); _pickerScroll.ScrollVertical = 0; UpdatePickerColumns();
    }

    private static Button PickerAction(HBoxContainer actions, string prefix, string id, Texture2D icon, Color color,
        string caption, string tooltip, Action pressed)
    {
        var button = Ui.Button(caption, pressed);
        button.Name = prefix + id; button.SetMeta("item_id", id);
        button.Icon = icon; button.ExpandIcon = true;
        button.IconAlignment = HorizontalAlignment.Center;
        button.VerticalIconAlignment = VerticalAlignment.Top;
        button.Alignment = HorizontalAlignment.Center;
        button.AddThemeConstantOverride("icon_max_width", 25);
        foreach (string state in new[] { "normal", "hover", "pressed", "focus" })
        {
            button.AddThemeColorOverride("icon_" + state + "_color", color);
            button.AddThemeColorOverride("font_" + state + "_color", color);
        }
        foreach (string state in new[] { "normal", "hover", "pressed", "disabled" })
        {
            if (button.GetThemeStylebox(state) is not StyleBoxFlat original) continue;
            var style = (StyleBoxFlat)original.Duplicate();
            style.ContentMarginLeft = style.ContentMarginRight = 5;
            style.ContentMarginTop = style.ContentMarginBottom = 5;
            button.AddThemeStyleboxOverride(state, style);
        }
        button.AddThemeFontSizeOverride("font_size", Ui.IsMobile ? 13 : 14);
        button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        button.CustomMinimumSize = new(Ui.IsMobile ? 64 : 48, Ui.IsMobile ? 82 : 74);
        button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        button.MouseFilter = MouseFilterEnum.Pass; button.TooltipText = tooltip; button.AccessibilityName = tooltip;
        actions.AddChild(button);
        return button;
    }

    private void UpdatePickerActions()
    {
        foreach (var button in _itemButtons.Values)
        {
            button.Disabled = InventoryLocked || (_defensePlayer != null && !CanChangeDefenseItems);
            if (AutomaticSurvivalEquipment) button.TooltipText = "Confirma tu elección manual para esta ranura. La selección automática sigue activa en las demás. Aplicar la configuración predeterminada restablece todas las ranuras.";
        }
        foreach (var (id, button) in _trashButtons) button.Disabled = InventoryLocked || !CanSellInventory || SaleProtected(id);
        foreach (var (id, button) in _upgradeButtons) button.Disabled = !CanUpgradeItem(id);
        UpdatePreferenceActions();
    }

    private void RefreshPickerItems()
    {
        if (_itemPicker == null || !_itemPicker.Visible || InventoryLocked) return;
        int scroll = _pickerScroll.ScrollVertical;
        OpenItemPicker(_selectedSlot); _pickerScroll.ScrollVertical = scroll;
    }

    internal void PressTrash(string id) => _trashButtons[id].EmitSignal(Button.SignalName.Pressed);
    internal void PressUpgrade(string id) => _upgradeButtons[id].EmitSignal(Button.SignalName.Pressed);

    private void UpdatePickerColumns()
    {
        if (_pickerGrid == null) return;
        // Dos columnas estables en todos los tamaños y cantidades de inventario.
        _pickerGrid.Columns = 2;
    }

    private void CloseItemPicker()
    {
        ResetQuickActions();
        _itemPicker.Hide();
        RefreshStatusVisibility();
        if (!_overviewPreview) _slots[(int)_selectedSlot].GrabFocus();
    }

    public void HandleBack()
    {
        if (_confirm.Visible) { CancelSale(); return; }
        if (_setsInfo.Visible) { _setsInfo.Hide(); return; }
        if (_savedEquipmentDialog?.Visible == true) { _savedEquipmentDialog.Hide(); return; }
        if (_autoSellDialog?.Visible == true) { _autoSellDialog.Hide(); return; }
        if (_discardExit?.Visible == true) { _discardExit.Hide(); return; }
        if (_showingTotals) { OpenItemPicker(_selectedSlot); return; }
        if (_itemPicker.Visible) CloseItemPicker();
        else Close();
    }

    internal void PressChoice(string id)
    {
        string chosen = id.Length == 0 ? _draft?.Loadout.Get(_selectedSlot) ?? "" : id;
        if (chosen.Length > 0) _itemButtons[chosen].EmitSignal(Button.SignalName.Pressed);
    }
}
