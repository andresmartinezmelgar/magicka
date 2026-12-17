using Arcana.Core;
using Godot;

namespace Arcana.Client;

/// <summary>El contenido se desplaza entre la cabecera y las acciones, incluso en apaisado.</summary>
public partial class MatchLootPanel : Control
{
    private VBoxContainer _items = null!;
    private ElementTextLabel _status = null!;
    private Button _retry = null!;

    internal void Build(Action close, Action leave, Action retry, bool quitting)
    {
        Name = "MatchLootPanel"; Theme = Ui.Theme(); Ui.Full(this); MouseFilter = MouseFilterEnum.Stop;
        var shade = new ColorRect { Color = new("080819f5"), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(shade); Ui.Full(shade);
        var margin = new MarginContainer(); AddChild(margin); Ui.Full(margin);
        void Fit()
        {
            int side = Math.Max(12, (int)((Size.X - 980) / 2));
            margin.AddThemeConstantOverride("margin_left", side);
            margin.AddThemeConstantOverride("margin_right", side);
            margin.AddThemeConstantOverride("margin_top", 12);
            margin.AddThemeConstantOverride("margin_bottom", 12);
        }
        Resized += Fit; Fit();
        var panel = new PanelContainer(); margin.AddChild(panel);
        var stack = new VBoxContainer(); stack.AddThemeConstantOverride("separation", 10); panel.AddChild(stack);
        stack.AddChild(Ui.TextBlock("BOTÍN DE LA PARTIDA", 24, Ui.Gold));
        _status = Ui.TextBlock("", 16, Ui.Muted); _status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        stack.AddChild(_status);
        var scroll = new ContentScrollContainer { Name = "MatchLootScroll", SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        Ui.VisibleVerticalScroll(scroll); stack.AddChild(scroll);
        _items = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _items.AddThemeConstantOverride("separation", 10); scroll.AddChild(_items);
        var actions = new HBoxContainer(); actions.AddThemeConstantOverride("separation", 8); stack.AddChild(actions);
        _retry = Ui.Button("Actualizar", retry);
        foreach (var button in new[] { _retry, Ui.Button(quitting ? "Salir del juego" : "Menú principal", leave),
            Ui.Button("Continuar", close, true) })
        {
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill; button.CustomMinimumSize = new(0, 48);
            button.AutowrapMode = TextServer.AutowrapMode.WordSmart; actions.AddChild(button);
        }
    }

    internal void Present(EquipmentItem[] permanent, DefenseItemSnapshot[] temporary)
    {
        foreach (var node in _items.GetChildren()) { _items.RemoveChild(node); node.QueueFree(); }
        if (permanent.Length > 0)
        {
            _items.AddChild(Ui.TextBlock($"En tu inventario · {permanent.Length}", 20, Ui.Gold));
            foreach (var item in permanent) AddItem(item, item.UpgradeLevel);
        }
        if (temporary.Length == 0) return;
        _items.AddChild(Ui.TextBlock($"Temporales de Supervivencia · {temporary.Length}", 20, Ui.Gold));
        var note = Ui.TextBlock("Estas piezas solo se usan durante la partida y no pasan a tu cuenta.", 16, Ui.Muted);
        note.AutowrapMode = TextServer.AutowrapMode.WordSmart; _items.AddChild(note);
        foreach (var piece in temporary.OrderByDescending(x => x.Equipped)) AddItem(piece.Item, piece.Upgrades);
    }

    internal void SetStatus(string text, bool retry)
    {
        _status.Text = text; _status.Visible = text.Length > 0; _retry.Visible = retry;
    }

    private void AddItem(EquipmentItem item, int level)
    {
        var card = new PanelContainer(); card.AddThemeStyleboxOverride("panel", Ui.Panel(new("151931"), 9));
        _items.AddChild(card);
        var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 14); card.AddChild(row);
        var plate = EquipmentIcons.Heading(item, level);
        plate.CustomMinimumSize = new(210, 84); plate.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        plate.SizeFlagsVertical = SizeFlags.ShrinkCenter; row.AddChild(plate);
        var stats = item.Bonuses.Where(b => EquipmentCatalogue.BonusActive(item.Slot, b.Stat))
            .Select(b => EquipmentCatalogue.BonusDescription(item.Slot, b));
        var lines = stats.Prepend(EquipmentPanel.ItemEffects(item, level)).Where(line => line.Length > 0);
        var description = Ui.TextBlock(string.Join('\n', lines), 16, Ui.Text);
        description.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        description.SizeFlagsHorizontal = SizeFlags.ExpandFill; row.AddChild(description);
    }
}
