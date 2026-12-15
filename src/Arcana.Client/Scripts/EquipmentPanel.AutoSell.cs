using Arcana.Core;
using Godot;

namespace Arcana.Client;

public partial class EquipmentPanel
{
    private AcceptDialog? _autoSellDialog;
    private VBoxContainer? _autoSellList;
    private bool InventoryLocked => _busy || !TemporaryInventory && _main.InventoryAutoSelling;

    private void SetAutoSell(EquipmentStyle style, bool enabled, string itemId = "")
    {
        if (InventoryLocked || AutomaticSurvivalEquipment || _draft == null || enabled && style.Tier == ItemTier.Silver) return;
        ResetQuickActions();
        string message = enabled ? "Venta automática · " + style.DescribeAutoSell() + ". Solo botín nuevo; conserva los objetos actuales."
            : "Venta automática desactivada para " + EquipmentCatalogue.SlotName(style.Slot) +
                (TemporaryInventory ? ". Las piezas nuevas se conservarán mientras haya espacio." : ". Se conservará el botín nuevo.");
        if (TemporaryInventory)
        {
            message += " " + DefenseRules.InventoryFullNotice;
            DefenseOperation(new() { Type = "defense_auto_sell", AutoSellStyle = style, ItemId = itemId, Slot = enabled ? 1 : 0 },
                p => enabled ? p.AutoSellStyles.Contains(style) : !p.AutoSellStyles.Any(s => s.SameSlot(style)),
                () => { RefreshPickerItems(); RenderAutoSellRules(); }, message);
            return;
        }
        Preferences.SetAutoSell(style, enabled, _draft);
        bool saved = DevicePreferences.SaveInventory();
        RefreshPickerItems(); RenderAutoSellRules();
        SetPickerMessage(saved ? message : "No se pudo guardar el ajuste en el dispositivo.", bringIntoView: !saved);
    }

    private void OpenAutoSellRules()
    {
        if (_autoSellDialog == null)
        {
            _autoSellDialog = new AcceptDialog { Name = "EquipmentAutoSellDialog", Title = "Venta automática", OkButtonText = "Cerrar" };
            AddChild(_autoSellDialog); Ui.ConfigureDialog(_autoSellDialog);
            var scroll = new ContentScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            _autoSellDialog.AddChild(scroll); Ui.VisibleVerticalScroll(scroll);
            _autoSellList = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            _autoSellList.AddThemeConstantOverride("separation", 10); scroll.AddChild(_autoSellList);
        }
        RenderAutoSellRules();
        var size = GetViewport().GetVisibleRect().Size;
        _autoSellDialog.PopupCentered(new((int)Math.Min(600, size.X - 32), (int)Math.Min(340, size.Y - 48)));
    }

    private void RenderAutoSellRules()
    {
        if (_autoSellList == null) return;
        Clear(_autoSellList);
        if (_draft == null) return;
        var help = Ui.Label(AutomaticSurvivalEquipment
            ? "La configuración automática gestiona los descartes. Desactívala en Equipo para elegir límites."
            : "Elige la calidad mínima que quieres conservar en cada ranura. Solo se vende botín nuevo de calidad inferior, de cualquier elemento. Los Míticos, favoritos, equipados y objetos actuales se conservan. Puedes elegir las calidades que tienes." +
                (TemporaryInventory ? "\nSolo para esta partida. " + DefenseRules.InventoryFullNotice
                    : "\nSe guarda para tu cuenta en este dispositivo."), 15, Ui.Muted);
        help.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _autoSellList.AddChild(help);
        var limits = EquipmentStyle.SlotLimits(TemporaryInventory ? _defensePlayer!.AutoSellStyles :
            Preferences.AutoSellRules.Select(r => r.Style)).ToDictionary(s => s.Slot);
        foreach (var slot in Enum.GetValues<EquipmentSlot>())
        {
            var row = new HBoxContainer(); _autoSellList.AddChild(row);
            string title = EquipmentCatalogue.SlotName(slot);
            bool active = limits.TryGetValue(slot, out var limit);
            var label = Ui.TextBlock(title, 15, active ? TierColor(limit.Tier) : Ui.Muted);
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill; row.AddChild(label);
            var choice = new ScrollOptionButton { Name = "EquipmentAutoSellLimit_" + slot, AccessibilityName = title,
                CustomMinimumSize = new(0, 48), SizeFlagsHorizontal = SizeFlags.ExpandFill, FitToLongestItem = false };
            row.AddChild(choice);
            choice.AddItem("Conservar todo", (int)ItemTier.Silver);
            // En partida, el servidor valida la pieza de referencia y su estilo completo.
            var items = Choices(slot).Where(i => i.Tier > ItemTier.Silver)
                .DistinctBy(i => i.Tier).ToDictionary(i => i.Tier);
            foreach (var tier in Enum.GetValues<ItemTier>().Where(t => t > ItemTier.Silver))
            {
                if (!items.ContainsKey(tier) && !(active && limit.Tier == tier)) continue;
                choice.AddItem(EquipmentCatalogue.TierName(tier), (int)tier);
            }
            int current = choice.GetItemIndex((int)(active ? limit.Tier : ItemTier.Silver));
            choice.Select(current);
            choice.Disabled = InventoryLocked || AutomaticSurvivalEquipment || choice.ItemCount == 1;
            choice.ItemSelected += index =>
            {
                if (index == current) return;
                var tier = (ItemTier)choice.GetItemId((int)index);
                choice.Select(current);
                if (tier == ItemTier.Silver && active) SetAutoSell(limit, false);
                else if (items.TryGetValue(tier, out var item)) SetAutoSell(EquipmentStyle.Of(item), true, item.Id);
            };
        }
    }

    internal void AutomaticSalesFinished()
    {
        if (_lifetime.IsCancellationRequested || TemporaryInventory) return;
        RebaseDraft(); Render(); Busy(false); RefreshPickerItems();
        if (_main.Accounts.InventoryNeedsRefresh)
            SetPickerMessage("Venta automática sin confirmar. Actualiza el inventario antes de volver a vender.");
        else if (_main.Accounts.SignedIn) _ = Refresh();
    }
}
