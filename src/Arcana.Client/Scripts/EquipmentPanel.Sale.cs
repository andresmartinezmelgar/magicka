using Arcana.Core;
using Godot;

namespace Arcana.Client;

public partial class EquipmentPanel
{
    private string _saleOwner = "";
    private ElementTextLabel _saleHeading = null!, _saleItem = null!, _saleState = null!, _saleGold = null!, _saleWarning = null!;
    private GridContainer _saleStats = null!;
    private PanelContainer _saleCard = null!;
    private TextureRect _saleIcon = null!;
    private ColorRect _saleDimmer = null!;

    private void BuildSaleModal()
    {
        _saleDimmer = new ColorRect { Name = "SaleBackdrop", Color = Ui.ModalDim, Visible = false };
        AddChild(_saleDimmer); Ui.Full(_saleDimmer);
        _confirm = new ConfirmationDialog { Name = "SaleConfirmation", Title = "Vender objeto",
            Borderless = true, Unresizable = true, Exclusive = true, Transient = true, CancelButtonText = "Conservar objeto" };
        AddChild(_confirm); _confirm.GetLabel().Hide();
        _confirm.Confirmed += () => _ = Sell();
        _confirm.Canceled += CancelSale;
        _confirm.VisibilityChanged += () => _saleDimmer.Visible = _confirm.Visible;

        var scroll = new ContentScrollContainer { Name = "SaleContentScroll", HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _confirm.AddChild(scroll); Ui.VisibleVerticalScroll(scroll);
        var body = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", 6); scroll.AddChild(body);
        _saleHeading = Ui.Label("VENDER OBJETO", 19, Ui.Gold); body.AddChild(_saleHeading);
        _saleCard = new PanelContainer(); body.AddChild(_saleCard);
        var itemBox = new VBoxContainer(); itemBox.AddThemeConstantOverride("separation", 3); _saleCard.AddChild(itemBox);
        var title = new HBoxContainer(); itemBox.AddChild(title);
        _saleIcon = EquipmentIcons.Plate(); _saleIcon.CustomMinimumSize = new(25, 25); title.AddChild(_saleIcon);
        _saleItem = Ui.Label("", 20); _saleItem.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _saleItem.SizeFlagsHorizontal = SizeFlags.ExpandFill; title.AddChild(_saleItem);
        _saleState = Ui.Label("", 16, Ui.Muted); itemBox.AddChild(_saleState);
        _saleStats = Ui.Table(2, "SaleStats"); body.AddChild(_saleStats);

        var reward = new PanelContainer();
        var rewardStyle = Ui.Panel(new Color("28291e"), 7, new Color("75633d"));
        rewardStyle.ContentMarginTop = rewardStyle.ContentMarginBottom = 4;
        rewardStyle.ContentMarginLeft = rewardStyle.ContentMarginRight = 12;
        reward.AddThemeStyleboxOverride("panel", rewardStyle); body.AddChild(reward);
        var goldRow = new HBoxContainer(); reward.AddChild(goldRow);
        var caption = Ui.Label(BotInventory ? "RECIBE EL BOT · ORO DE PARTIDA" :
            TemporaryInventory ? "RECIBES · ORO DE PARTIDA" : "RECIBES · ORO DE CUENTA", 14, Ui.Muted);
        caption.SizeFlagsHorizontal = SizeFlags.ExpandFill; caption.VerticalAlignment = VerticalAlignment.Center; goldRow.AddChild(caption);
        _saleGold = Ui.Label("", 20, Ui.Gold); _saleGold.Name = "SaleGold"; goldRow.AddChild(_saleGold);
        _saleWarning = Ui.Label("", 15, Ui.Muted); _saleWarning.Name = "SaleWarning";
        _saleWarning.AutowrapMode = TextServer.AutowrapMode.WordSmart; body.AddChild(_saleWarning);

        Ui.ConfigureDialog(_confirm, backdrop: false);
    }

    // Vender confirma primero el cambio necesario para liberar la pieza anterior.
    // Si no se confirma la equipación, no se envía la venta. El servidor vuelve a
    // comprobar el equipo actual antes de pagar o eliminar cualquier objeto.
    private async Task PreparePermanentSale(string id)
    {
        var item = _draft?.Items.SingleOrDefault(i => i.Id == id);
        if (item == null || SaleProtected(id)) throw new InvalidOperationException("La pieza está equipada, es favorita o ya no está disponible.");
        if (_main.Accounts.Profile?.Loadout.Get(item.Slot) != id) return;
        await _main.Accounts.SaveLoadout(_draft!.Loadout, _lifetime.Token);
    }

    private void SellDefenseId(string id, Action? after = null, string message = "Venta confirmada.")
    {
        if (!CanSellInventory || SaleProtected(id) || _draft == null) return;
        var item = _draft.Items.SingleOrDefault(i => i.Id == id);
        if (item == null) return;
        if (!BotInventory && _savedLoadout.Get(item.Slot) == id)
        {
            var desired = _draft.Loadout;
            DefenseOperation(new() { Type = "defense_loadout", Loadout = desired },
                p => DefenseProfile(p).Loadout == desired, () => SellDefenseId(id, after, message),
                "Cambio de equipo confirmado. Vendiendo la pieza anterior…");
            return;
        }
        DefenseOperation(new() { Type = "defense_sell", ItemId = id }, p => p.Items.All(i => i.Item.Id != id), after, message);
    }

    private EquipmentItem? SelectSaleItem(string id)
    {
        var item = _draft?.Items.FirstOrDefault(i => i.Id == id && i.Slot == _selectedSlot);
        if (InventoryLocked || item == null || !CanSellInventory || SaleProtected(id)) return null;
        _confirmingBatch = false;
        _selling = item.Id; _saleOwner = _draft!.Uid;
        return item;
    }
    private void ConfirmSale(string id)
    {
        var item = SelectSaleItem(id);
        if (item == null) return;
        Color rarity = TierColor(item.Tier);
        var card = Ui.Panel(ArcanaMenuChrome.SurfaceRaised, 8, rarity);
        card.BorderWidthLeft = 4; card.ContentMarginLeft = card.ContentMarginRight = 12;
        card.ContentMarginTop = card.ContentMarginBottom = 5; _saleCard.AddThemeStyleboxOverride("panel", card);
        _saleIcon.Visible = true;
        EquipmentIcons.UpdatePlate(_saleIcon, item.Slot, item, ItemLevel(item), hud: true);
        _saleItem.Text = EquipmentCatalogue.ItemName(item) + $" +{ItemLevel(item)}";
        _saleItem.AddThemeColorOverride("font_color", rarity);
        _saleState.Text = "SIN EQUIPAR";
        _saleState.AddThemeColorOverride("font_color", Ui.Muted);
        Clear(_saleStats);
        void StatCell(string text, bool number, Color? color = null, bool header = false)
        {
            var label = Ui.TableCell(_saleStats, text, number, color, header);
            var style = (StyleBoxFlat)label.GetThemeStylebox("normal").Duplicate();
            style.ContentMarginTop = style.ContentMarginBottom = 0; style.BorderColor = new Color("304761");
            label.AddThemeStyleboxOverride("normal", style);
            if (number) { label.SizeFlagsHorizontal = SizeFlags.Fill; label.CustomMinimumSize = new(108, 0); }
        }
        StatCell("Valor", true, header: true); StatCell("Atributo", false, header: true);
        foreach (var bonus in item.Bonuses)
        {
            StatCell(EquipmentCatalogue.Percent(bonus.Current), true, bonus.Current < 0 ? Ui.Red : Ui.Blue);
            StatCell(StatName(bonus.Stat), false);
        }
        _saleGold.Text = $"+{item.SaleGold} oro";
        _saleWarning.Text = "Venta definitiva. Se eliminará esta pieza sin equipar.";
        _confirm.OkButtonText = $"Vender · +{item.SaleGold} oro";
        MoveChild(_saleDimmer, GetChildCount() - 1);
        UpdateSaleDensity(); _confirm.PopupCentered(SaleModalSize());
        _confirm.GetCancelButton().GrabFocus();
    }

    private Vector2I SaleModalSize()
    {
        var viewport = GetViewport().GetVisibleRect().Size;
        int rows = Math.Max(0, _saleStats.GetChildCount() / 2 - 1);
        int height = (viewport.Y < 500 ? 330 : 390) - Math.Max(0, 4 - rows) * 23;
        return new((int)Math.Min(620, viewport.X - 32), (int)Math.Min(height, viewport.Y - 32));
    }
    private void ResizeSaleModal()
    {
        UpdateSaleDensity(); _confirm.Size = SaleModalSize(); _confirm.MoveToCenter();
    }
    private void UpdateSaleDensity()
    {
        bool compact = GetViewport().GetVisibleRect().Size.Y < 500;
        _saleHeading.Visible = _saleState.Visible = !compact;
    }
    private void CancelSale()
    {
        ResetQuickActions();
        _confirm.Hide(); _selling = ""; _saleOwner = ""; _confirmingBatch = false;
    }
}
