using Arcana.Core;
using Godot;

namespace Arcana.Client;

public partial class EquipmentPanel
{
    private InventoryPreferences Preferences => _overviewPreview ? _overviewInventoryPreferences : DevicePreferences.Inventory(_draft?.Uid ?? "", TemporaryInventory,
        TemporaryInventory || _main.Accounts.SignedIn && !_main.Accounts.InventoryNeedsRefresh &&
            _main.Accounts.Profile?.Uid == _draft?.Uid ? _draft : null);
    private readonly HashSet<string> _saleSelection = new(StringComparer.Ordinal);
    private readonly List<Button> _preferenceActions = [];
    private bool _bulkMode, _confirmingBatch;
    private Button? _bulkAll, _bulkSell;
    private HBoxContainer? _bulkRow;
    private OptionButton? _savedTeams;
    private LineEdit? _teamName;
    private Button? _applyTeam;
    private ElementTextLabel? _teamStatus;
    private readonly Queue<string> _defenseBatch = new();
    private int _batchSold, _batchCount;
    private long _batchGold;

    private void BuildBulkActions(VBoxContainer box)
    {
        var row = new HBoxContainer { Name = "EquipmentBulkActions", Visible = false }; _bulkRow = row; box.AddChild(row);
        Button Add(string text, Action action)
        {
            var button = Ui.Button(text, action); button.CustomMinimumSize = new(0, 44);
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill; button.AddThemeFontSizeOverride("font_size", 16);
            foreach (string state in new[] { "normal", "hover", "pressed", "disabled" })
            {
                var style = (StyleBoxFlat)button.GetThemeStylebox(state).Duplicate();
                style.ContentMarginLeft = style.ContentMarginRight = 8;
                style.ContentMarginTop = style.ContentMarginBottom = 6;
                button.AddThemeStyleboxOverride(state, style);
            }
            row.AddChild(button); return button;
        }
        _bulkAll = Add("Marcar visibles", () =>
        {
            if (InventoryLocked || _draft == null) return;
            foreach (var id in PickerItems.Where(id => !SaleProtected(id))) _saleSelection.Add(id);
            RefreshPickerItems();
        });
        _bulkAll.Name = "EquipmentBulkAll";
        _bulkSell = Add("Vender selección", ConfirmBatchSale); _bulkSell.Name = "EquipmentBulkSell";
    }
    private void ToggleBulkMode()
    {
        if (InventoryLocked) return;
        _bulkMode = !_bulkMode; _saleSelection.Clear(); ResetQuickActions(); OpenItemPicker(_selectedSlot);
    }
    private bool SaleEquipped(string id) => Equipped(id);
    private bool SaleProtected(string id) => SaleEquipped(id) || Preferences.Protected(id);
    private bool Equipped(string id) => _draft != null && Enum.GetValues<EquipmentSlot>().Any(s => _draft.Loadout.Get(s) == id);
    private void BuildItemPreferences(Container box, EquipmentItem item)
    {
        bool marked = Preferences.Protected(item.Id);
        var favorite = Ui.Button("", () =>
        {
            if (InventoryLocked) return;
            ResetQuickActions();
            if (!Preferences.Favorites.Remove(item.Id)) Preferences.Favorites.Add(item.Id);
            _saleSelection.Remove(item.Id);
            if (TemporaryInventory)
            {
                bool enabled = Preferences.Protected(item.Id);
                DefenseOperation(new() { Type = "defense_favorite", ItemId = item.Id, Slot = enabled ? 1 : 0 },
                    p => p.Favorites.Contains(item.Id) == enabled);
            }
            if (!TemporaryInventory && !DevicePreferences.SaveInventory())
                SetPickerMessage("No se pudo guardar el favorito en este dispositivo. Se mantiene durante esta sesión.");
            RefreshPickerItems();
        });
        favorite.Name = "EquipmentFavorite_" + item.Id; favorite.CustomMinimumSize = new(48, 48);
        favorite.AccessibilityName = favorite.TooltipText = marked ? "Quitar de favoritos" : "Añadir a favoritos";
        favorite.Draw += () =>
        {
            var points = Enumerable.Range(0, 11).Select(i => favorite.Size / 2 +
                Vector2.Up.Rotated(Mathf.Pi * i / 5) * (i % 2 == 0 ? 14 : 6.5f)).ToArray();
            if (marked) favorite.DrawColoredPolygon(points[..10], Ui.Gold);
            favorite.DrawPolyline(points, marked ? Ui.Gold : Ui.Muted, 2, true);
        };
        favorite.MouseFilter = MouseFilterEnum.Pass;
        box.AddChild(favorite); _preferenceActions.Add(favorite);
    }

    private void BuildSaleSelection(VBoxContainer box, EquipmentItem item)
    {
        if (!_bulkMode) return;
        var check = new CheckBox { Name = "EquipmentSelect_" + item.Id, Text = "Seleccionar venta",
            ButtonPressed = _saleSelection.Contains(item.Id), Disabled = InventoryLocked || SaleProtected(item.Id), CustomMinimumSize = new(0, 44) };
        check.AddThemeFontSizeOverride("font_size", 14); check.ClipText = true;
        check.TooltipText = SaleEquipped(item.Id) ? "Pieza equipada: venta bloqueada." : Preferences.Protected(item.Id) ? "Favorito: venta bloqueada." : "Seleccionar esta pieza para la venta múltiple.";
        check.Toggled += selected => { if (selected) _saleSelection.Add(item.Id); else _saleSelection.Remove(item.Id); UpdateBulkActions(); };
        box.AddChild(check); _preferenceActions.Add(check);
    }
    private void SetPickerMessage(string text, bool bringIntoView = true)
    {
        _pickerStatus.Text = text; _pickerStatus.Visible = true; RefreshStatusVisibility();
        if (!bringIntoView || !PickerVisible) return;
        // Los errores y resultados deben verse aunque haya muchas tarjetas.
        _pickerStatus.GetParent().MoveChild(_pickerStatus, 0);
        _pickerScroll.SetDeferred(ScrollContainer.PropertyName.ScrollVertical, 0);
    }
    private void UpdatePreferenceActions()
    {
        _preferenceActions.RemoveAll(b => !GodotObject.IsInstanceValid(b) || !b.IsInsideTree());
        foreach (var button in _preferenceActions)
            button.Disabled = InventoryLocked || button is CheckBox && SaleProtected(button.Name.ToString()["EquipmentSelect_".Length..]);
        UpdateBulkActions();
    }
    private void UpdateBulkActions()
    {
        if (_bulkAll == null) return;
        var menu = _inventoryMenu.GetPopup();
        int bulkIndex = menu.GetItemIndex(2);
        menu.SetItemDisabled(bulkIndex, InventoryLocked || BotInventory && !CanSellInventory);
        menu.SetItemText(bulkIndex, _bulkMode ? "Cancelar selección" : "Venta múltiple");
        _bulkAll!.Visible = _bulkSell!.Visible = _bulkMode;
        _bulkRow!.Visible = _bulkMode;
        var items = _draft == null ? [] : Preferences.Sellable(_draft, _saleSelection);
        _saleSelection.IntersectWith(items.Select(i => i.Id));
        _bulkAll.Disabled = InventoryLocked || !CanSellInventory;
        _bulkSell.Disabled = InventoryLocked || !CanSellInventory || items.Length == 0;
        _bulkSell.Text = $"Vender {items.Length} · +{items.Sum(i => (long)i.SaleGold)} oro";
        if (!CanSellInventory && _main.Accounts.InventoryNeedsRefresh) SetPickerMessage(SaleBlockedReason, bringIntoView: false);
        else if (!CanSellInventory) _pickerHelp.TooltipText = SaleBlockedReason;
    }
    private string UpgradeBlockedReason(string id)
    {
        var entry = _defensePlayer?.Items.FirstOrDefault(i => i.Item.Id == id);
        if (entry == null)
        {
            var ring = _draft?.Items.FirstOrDefault(i => i.Id == id);
            if (ring == null || !RingEffects.IsRing(ring.Slot)) return  "Mejoras: solo durante Defensa.";
            if (ring.UpgradeLevel >= 10) return  "Límite de mejora alcanzado.";
            if (!CanSellInventory) return  "Mejoras de anillos: inicia sesión y conecta el servicio de cuenta.";
            int price = DefenseRules.UpgradeCost(ring.Tier, ring.UpgradeLevel);
            return  (_draft!.Gold < price ? $"Para mejorar faltan {price - _draft.Gold} oro de cuenta." : "");
        }
        if (!CanChangeDefenseItems) return  "Mejoras bloqueadas: mago caído o partida terminada.";
        if (!ItemAffixes.CanUpgrade(entry.Item, entry.Upgrades)) return  "Límite de mejora alcanzado.";
        int cost = DefenseRules.SurvivalUpgradeCost(entry.Item.Tier, entry.Upgrades);
        return  (_defensePlayer!.Gold < cost ? $"Para mejorar faltan {cost - _defensePlayer.Gold} oro." : "");
    }

    private void BuildSavedEquipment(VBoxContainer box)
    {
        var panel = new VBoxContainer { Name = "EquipmentSavedTeams" }; panel.AddThemeConstantOverride("separation", 4); box.AddChild(panel);
        var label = Ui.TextBlock("EQUIPOS GUARDADOS · en este dispositivo", 15, Ui.Gold); panel.AddChild(label);
        var row = new HBoxContainer(); panel.AddChild(row);
        _savedTeams = new ScrollOptionButton { Name = "EquipmentSavedTeam", SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true, CustomMinimumSize = new(100, 44) };
        row.AddChild(_savedTeams); _savedTeams.ItemSelected += _ => RenderSavedEquipment();
        _applyTeam = Ui.Button("Aplicar", ApplySavedTeam); _applyTeam.Name = "EquipmentApplyTeam"; row.AddChild(_applyTeam); _actions.Add(_applyTeam);
        var remove = Ui.Button("Borrar equipo", () =>
        {
            if (InventoryLocked || _savedTeams.Selected < 0 || _savedTeams.Selected >= Preferences.Loadouts.Count) return;
            Preferences.Loadouts.RemoveAt(_savedTeams.Selected); DevicePreferences.SaveInventory(); _savedTeams.Clear(); RenderSavedEquipment();
        }); row.AddChild(remove); _actions.Add(remove);
        var saveRow = new HBoxContainer(); panel.AddChild(saveRow);
        _teamName = new LineEdit { Name = "EquipmentTeamName", PlaceholderText = "Nombre del equipo", MaxLength = 24,
            SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new(0, 44) }; saveRow.AddChild(_teamName);
        var save = Ui.Button("Guardar actual", SaveCurrentTeam); save.Name = "EquipmentSaveTeam"; saveRow.AddChild(save); _actions.Add(save);
        _teamStatus = Ui.TextBlock("", 14, Ui.Muted); _teamStatus.AutowrapMode = TextServer.AutowrapMode.WordSmart; panel.AddChild(_teamStatus);
    }
    private void RenderSavedEquipment()
    {
        if (_savedTeams == null || _draft == null) return;
        int index = Math.Clamp(_savedTeams.Selected, 0, Math.Max(0, Preferences.Loadouts.Count - 1));
        _savedTeams.Clear();
        foreach (var saved in Preferences.Loadouts) _savedTeams.AddItem(saved.Name);
        if (Preferences.Loadouts.Count == 0)
        { _savedTeams.AddItem("Sin equipos guardados"); _applyTeam!.Disabled = true; _teamStatus!.Text = "Escribe un nombre para guardar las seis posiciones actuales."; return; }
        _savedTeams.Select(index);
        int missing = InventoryPreferences.Missing(Preferences.Loadouts[index], _draft);
        _applyTeam!.Disabled = InventoryLocked || missing > 0;
        _teamStatus!.Text = missing > 0 ? $"Faltan {missing} piezas de este equipo. Puedes actualizarlo guardando de nuevo con el mismo nombre." :
            "Aplicar cambia las seis posiciones; se guardarán al salir. Guardar el mismo nombre actualiza ese equipo.";
    }
    private void SaveCurrentTeam()
    {
        if (InventoryLocked || _draft == null) return;
        try
        {
            Preferences.Save(_teamName!.Text, _draft.Loadout, _draft);
            RenderSavedEquipment();
            _savedTeams!.Select(Preferences.Loadouts.FindIndex(l => l.Name.Equals(_teamName.Text.Trim(), StringComparison.OrdinalIgnoreCase)));
            RenderSavedEquipment();
            _teamStatus!.Text = DevicePreferences.SaveInventory() ? "Equipo guardado en este dispositivo." : "No se pudo guardar el equipo en el dispositivo.";
        }
        catch (Exception error) { _teamStatus!.Text = error.Message; }
    }
    private void ApplySavedTeam()
    {
        if (InventoryLocked || _draft == null || _savedTeams!.Selected < 0 || _savedTeams.Selected >= Preferences.Loadouts.Count) return;
        try
        {
            _draft = AccountInventory.ApplyLoadout(_draft, Preferences.Loadouts[_savedTeams.Selected].Loadout);
            ResetQuickActions(); Render(); RefreshPickerItems(); SetStatus("Equipo aplicado. Se guardará al salir del inventario.");
        }
        catch (Exception error) { _teamStatus!.Text = "No se puede aplicar: " + error.Message; }
    }

    private void ConfirmBatchSale()
    {
        if (InventoryLocked || _draft == null || !CanSellInventory) return;
        var items = Preferences.Sellable(_draft, _saleSelection);
        if (items.Length == 0) return;
        ResetQuickActions(); _confirmingBatch = true; _selling = items[0].Id; _saleOwner = _draft.Uid;
        _saleIcon.Visible = false;
        _saleItem.Text = $"{items.Length} OBJETOS SELECCIONADOS";
        _saleItem.AddThemeColorOverride("font_color", Ui.Gold);
        _saleState.Text = "Favoritos y piezas equipadas excluidos";
        Clear(_saleStats);
        foreach (var item in items)
        {
            Ui.TableCell(_saleStats, $"+{item.SaleGold}", true, Ui.Gold);
            Ui.TableCell(_saleStats, EquipmentCatalogue.ItemName(item));
        }
        long gold = items.Sum(i => (long)i.SaleGold);
        _saleGold.Text = $"+{gold} oro"; _confirm.OkButtonText = $"Vender {items.Length} · +{gold} oro";
        _saleWarning.Text = "Venta definitiva. Favoritos y piezas equipadas protegidos. Los objetos pendientes se conservan si se pierde la conexión.";
        MoveChild(_saleDimmer, GetChildCount() - 1); UpdateSaleDensity(); _confirm.PopupCentered(SaleModalSize());
        _confirm.GetCancelButton().GrabFocus();
    }
    private async Task SellBatch()
    {
        if (_draft == null || !CanSellInventory || _saleOwner != _draft.Uid ||
            !TemporaryInventory && _saleOwner != _main.Accounts.Profile?.Uid) { CancelSale(); return; }
        var items = Preferences.Sellable(_draft, _saleSelection);
        string owner = _saleOwner;
        _confirm.Hide(); _confirmingBatch = false; _selling = "";
        _batchSold = _batchCount = 0; _batchGold = 0;
        _batchCount = items.Length;
        if (TemporaryInventory)
        {
            foreach (var item in items) _defenseBatch.Enqueue(item.Id);
            SellNextDefenseBatch(); return;
        }
        Busy(true, $"Vendiendo 0/{items.Length} objetos…");
        string failure = "";
        foreach (var item in items)
        {
            if (_lifetime.IsCancellationRequested) return;
            if (_main.Accounts.Profile?.Uid != owner) { failure = "La cuenta ha cambiado."; break; }
            if (SaleProtected(item.Id)) continue;
            try
            {
                await PreparePermanentSale(item.Id);
                await _main.Accounts.Sell(item.Id, _lifetime.Token);
                _batchSold++; _batchGold += item.SaleGold;
                SaleProgress(owner, _batchSold, _batchCount, _batchGold);
            }
            catch (Exception error)
            {
                failure = error.Message;
                if (await RecoverSaleState(owner))
                {
                    var remaining = _main.Accounts.Profile!.Items.Select(i => i.Id).ToHashSet(StringComparer.Ordinal);
                    var sold = items.Where(i => !remaining.Contains(i.Id)).ToArray();
                    _batchSold = sold.Length; _batchGold = sold.Sum(i => (long)i.SaleGold);
                }
                break;
            }
        }
        _main.Post(() =>
        {
            if (_lifetime.IsCancellationRequested) return;
            _main.SaveAccountCache(); RebaseDraft(); Render();
            string result = $"Vendidos {_batchSold}/{_batchCount} objetos · +{_batchGold} oro confirmado." +
                (_main.Accounts.InventoryNeedsRefresh ? " Venta sin confirmar. Actualiza el inventario antes de volver a vender." :
                failure.Length > 0 && _batchSold < _batchCount ? " " + failure + " Los objetos restantes siguen en el inventario." : "");
            Busy(false, result); RefreshPickerItems(); SetPickerMessage(result); ContinueRequestedClose();
        });
    }
    private void SellNextDefenseBatch()
    {
        if (!CanSellInventory) _defenseBatch.Clear();
        while (_defenseBatch.Count > 0)
        {
            string id = _defenseBatch.Dequeue();
            var item = _draft?.Items.FirstOrDefault(i => i.Id == id);
            if (item == null || SaleProtected(id)) continue;
            SellDefenseId(id, () =>
            {
                _saleSelection.Remove(id); _batchSold++; _batchGold += item.SaleGold; SellNextDefenseBatch();
            }, $"Vendidos {_batchSold + 1}/{_batchCount} objetos.");
            return;
        }
        string result = $"Vendidos {_batchSold}/{_batchCount} objetos · +{_batchGold} oro.";
        Busy(false, result); RefreshPickerItems(); SetPickerMessage(result);
    }
}
