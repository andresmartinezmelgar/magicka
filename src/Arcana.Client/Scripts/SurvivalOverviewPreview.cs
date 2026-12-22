using Arcana.Core;
using Godot;

namespace Arcana.Client;

internal enum OverviewScene { Manual, Automatic, Menu, Match, Inventory, Powers, Passive, Aura, Relics, Setup, Statistics }

/// <summary>HUD y menús de producción con una mundo aislado de ejemplo.
/// Nunca registra una partida, transmite comandos ni escribe preferencias de equipo.</summary>
public partial class SurvivalOverviewPreview : Control
{
    private Hud _hud = null!;
    private DefensePanel _defense = null!;
    private MobileControls? _touch;
    private TouchSettings _settings = null!;
    private OverviewScene? _scene;
    private GameWorld.TutorialScenario _example = null!;
    private SpellShortcutSettings _spellSettings = null!;
    private long _sequence;
    private readonly HashSet<string> _demonstratedPurchases = [];
    private Vector2 _layoutSize;
    private int _layoutFrames;
    private Control? _choices;
    internal bool AutomaticSpells => _spellSettings.Enabled;
    internal OverviewScene CurrentScene => _scene ?? OverviewScene.Manual;
    internal Rect2 SummaryBounds => _defense.SummaryRectForVerification;
    private readonly List<TouchHudArea> _areas = [];
    internal WorldSnapshot Snapshot { get; private set; } = null!;
    internal int PlayerId { get; private set; }

    internal void Build(Main owner, TouchSettings layout, SpellShortcutSettings spells)
    {
        Name = "SurvivalOverviewPreview"; Ui.Full(this); MouseFilter = MouseFilterEnum.Ignore;
        // Mantener los tamaños, posiciones, controles ocultos y hechizos del dispositivo.
        _settings = layout; _spellSettings = spells;
        _example = GameWorld.TutorialScenario.CreateSurvivalOverview();
        Snapshot = _example.World.Snapshot(); PlayerId = _example.Player.Id;
        _hud = new Hud { OverviewPreview = true }; AddChild(_hud); _hud.Build();
        _hud.Update(Snapshot, PlayerId, "Vista guiada", 0);
        if (Ui.IsMobile)
        {
            _touch = new MobileControls(); AddChild(_touch);
            _touch.Configure(_settings);
            // MobileControls procesa ScreenTouch en _Input antes de la GUI.
            // Desactivarlo es imprescindible para que no consuma los toques de la guía.
            _touch.SetProcessInput(false);
            _touch.MagickAvailable = _ => false;
        }
        _defense = new DefensePanel(); AddChild(_defense);
        _defense.Build(owner, SubmitExample, overviewPreview: true);
        _defense.SetNetworkStats("Vista de ejemplo · sin conexión");
        _defense.Update(Snapshot, PlayerId, false, false);
        ShowScene(OverviewScene.Manual);
    }

    internal void ShowScene(OverviewScene scene)
    {
        CloseChoices();
        if (_scene == scene) return;
        _scene = scene;
        // Cierre exclusivamente visual: no hay borrador modificado ni operación que confirmar.
        if (_defense.EquipmentInventory is { } inventory)
        { inventory.Hide(); inventory.FinishDefenseClose(); }
        _defense.CloseShop();
        bool playHud = scene is OverviewScene.Manual or OverviewScene.Automatic;
        if (_touch != null)
        {
            _touch.Visible = playHud;
            _touch.ConfigureSpellShortcuts(_spellSettings);
            _touch.SetProcessInput(false);
        }
        _defense.EquippedHud.Visible = playHud;
        if (!playHud)
        {
            _defense.OpenShop();
            _defense.Update(Snapshot, PlayerId, false, false);
            switch (scene)
            {
                case OverviewScene.Match: _defense.ShowSection(0); break;
                case OverviewScene.Inventory: _defense.ShowSection(1); break;
                case OverviewScene.Powers: _defense.ShowSection(2); break;
                case OverviewScene.Passive: _defense.ShowSection(2); _defense.ShowPowers(true); break;
                case OverviewScene.Aura: _defense.ShowSection(2); _defense.ShowPowers(false); break;
                case OverviewScene.Statistics: _defense.ShowSection(3); break;
                case OverviewScene.Relics: _defense.ShowSection(5); break;
                case OverviewScene.Setup: _defense.ShowSection(6); break;
            }
        }
        DisablePreviewInput(this);
        _layoutFrames = 8; LayoutHud();
    }

    // Únicamente las compras y configuración del mundo privado de demostración.
    private void SubmitExample(ClientMessage command)
    {
        if (command.Type is not ("defense_equipment_setup" or "defense_passive" or "defense_aura")) return;
        command.Sequence = ++_sequence;
        if (!_example.World.ApplyMessage(PlayerId, command)) return;
        Snapshot = _example.World.Snapshot();
        _defense.Update(Snapshot, PlayerId, false, false);
        _layoutFrames = 8;
    }

    private Control? FindTarget(string name) =>
        FindChildren(name, "", true, false).OfType<Control>()
            .FirstOrDefault(c => c.IsVisibleInTree() && !c.IsQueuedForDeletion());

    // El popup nativo interceptaría la navegación de la guía. Se muestran
    // sus opciones reales dentro de la capa de ejemplo y se emite su señal.
    internal bool OpenChoices(string name, int id)
    {
        CloseChoices();
        if (FindTarget(name) is not BaseButton control) return false;
        PopupMenu? popup = control switch { MenuButton menu => menu.GetPopup(),
            OptionButton option => option.GetPopup(), _ => null };
        if (popup == null) return false;
        int selected = popup.GetItemIndex(id);
        if (selected < 0 || popup.IsItemDisabled(selected)) return false;
        var panel = new PanelContainer { Name = "OverviewChoices", MouseFilter = MouseFilterEnum.Ignore, ZIndex = 50 };
        panel.AddThemeStyleboxOverride("panel", Ui.ModalPanel()); AddChild(panel); _choices = panel;
        var list = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; list.AddThemeConstantOverride("separation", 3);
        panel.AddChild(list);
        var indices = Enumerable.Range(0, popup.ItemCount).Where(i => !popup.IsItemSeparator(i)).ToArray();
        int at = Array.IndexOf(indices, selected);
        foreach (int i in indices.Skip(Math.Max(0, Math.Min(at - 2, indices.Length - 5))).Take(5))
        {
            var row = Ui.Button(popup.GetItemText(i), () => { }, i == selected);
            row.Name = i == selected ? "OverviewChoice" : "OverviewChoiceOther" + i;
            row.CustomMinimumSize = new(0, 40); row.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            row.Disabled = popup.IsItemDisabled(i);
            list.AddChild(row);
        }
        DisablePreviewInput(panel);
        var screen = GetViewportRect().Size;
        float width = Math.Min(380, screen.X - 20);
        panel.Size = new(width, 0);
        var bounds = control.GetGlobalRect();
        float height = Math.Max(240, panel.GetCombinedMinimumSize().Y);
        panel.Position = new(Math.Clamp(bounds.Position.X, 10, Math.Max(10, screen.X - width - 10)),
            Math.Clamp(bounds.End.Y + 4, 10, Math.Max(10, screen.Y - height - 10)));
        return true;
    }

    internal bool Choose(string name, int id, OverviewScene after)
    {
        var control = FindTarget(name);
        CloseChoices();
        if (control is MenuButton menu)
        {
            int index = menu.GetPopup().GetItemIndex(id);
            if (index < 0 || menu.GetPopup().IsItemDisabled(index)) return false;
            menu.GetPopup().EmitSignal(PopupMenu.SignalName.IdPressed, (long)id);
        }
        else if (control is OptionButton option)
        {
            int index = option.GetItemIndex(id);
            if (index < 0 || option.IsItemDisabled(index)) return false;
            option.Select(index); option.EmitSignal(OptionButton.SignalName.ItemSelected, (long)index);
        }
        else return false;
        AfterAction(after); return true;
    }

    internal bool Click(string name, OverviewScene after)
    {
        if (FindTarget(name) is not Button button) return false;
        // Retroceder reproduce la explicación, sin volver a gastar oro.
        bool purchase = name is "DefensePassive0" or "DefenseAura0";
        if (!purchase || !_demonstratedPurchases.Contains(name))
        {
            if (button.Disabled) return false;
            button.EmitSignal(BaseButton.SignalName.Pressed);
            if (purchase) _demonstratedPurchases.Add(name);
        }
        AfterAction(after); return true;
    }

    private void AfterAction(OverviewScene scene)
    {
        _scene = scene;
        bool playHud = scene is OverviewScene.Manual or OverviewScene.Automatic;
        if (_touch != null) _touch.Visible = playHud;
        _defense.EquippedHud.Visible = playHud;
        _defense.Update(Snapshot, PlayerId, false, false);
        DisablePreviewInput(this);
        _layoutFrames = 8;
    }

    internal void CloseChoices()
    {
        if (_choices == null) return;
        RemoveChild(_choices); _choices.QueueFree(); _choices = null;
    }

    private static void DisablePreviewInput(Node node)
    {
        node.SetProcessInput(false);
        node.SetProcessShortcutInput(false);
        node.SetProcessUnhandledInput(false);
        node.SetProcessUnhandledKeyInput(false);
        if (node is Control control)
        {
            control.FocusMode = FocusModeEnum.None;
            control.MouseFilter = MouseFilterEnum.Ignore;
        }
        foreach (var child in node.GetChildren()) DisablePreviewInput(child);
    }

    internal void LayoutHud()
    {
        var screen = GetViewportRect().Size;
        if (_layoutSize != screen) { _layoutSize = screen; _layoutFrames = 8; }
        if (_layoutFrames <= 0) return;
        _layoutFrames--;
        _hud.Update(Snapshot, PlayerId, "Vista guiada", 0);
        _defense.FitOverviewSummary();
        if (_scene is not (OverviewScene.Manual or OverviewScene.Automatic)) return;
        _hud.PrepareRewardNoticeLayout();
        _hud.SetRewardStatusBounds(_defense.SummaryRectForVerification);
        _areas.Clear();
        _areas.Add(new("Supervivencia", _defense.SummaryRectForVerification,
            _defense.FindChild("DefenseSummary", true, false) as Control));
        if (_touch != null)
        {
            _touch.SetEquipmentHud(_defense.EquippedHud);
            TouchHudLayout.Apply(_touch, _hud, _areas);
            _touch.Update(Snapshot.Players.FirstOrDefault(p => p.Id == PlayerId), Snapshot);
        }
        else
        {
            _hud.AppendTouchAreas(_areas);
            if (_hud.CurrentMapRectangle is { } map) _areas.Add(new("Mapa", map));
            _defense.EquippedHud.LayoutStandalone(_settings, GetViewportRect().Size,
                _areas.Select(area => TouchHudLayout.Rect(area.Bounds)).ToArray());
        }
    }

    internal IReadOnlyList<Rect2> Group(string name)
    {
        IEnumerable<string> names = name switch
        {
            "OverviewElements" => _touch != null && AutomaticSpells ? new[] { "TouchSpellDefense", "TouchSpellAttack" } :
                Enum.GetValues<Element>().Select(e => (_touch != null ? "TouchElement" : "HudElement") + e),
            "OverviewEquipment" => Enum.GetValues<EquipmentSlot>().Select(slot => SurvivalEquipmentHud.Key(slot)),
            "OverviewMagicks" => Enumerable.Range(0, 4).Select(i => _touch != null ? "TouchMagick" + i : i == 2 ? "DesktopMeteorAction" : "HudMagick" + i),
            "OverviewMeters" => new[] { "HealthBar", "ShieldBar", "EnergyBar" },
            _ => new[] { name }
        };
        return names.Select(Target).Where(r => r.HasValue).Select(r => r!.Value).ToArray();
    }

    internal Rect2? Target(string name)
    {
        if (name is "OverviewElements" or "OverviewEquipment" or "OverviewMagicks" or "OverviewMeters")
        {
            Rect2? group = null;
            foreach (var r in Group(name)) group = group is { } current ? current.Merge(r) : r;
            return group;
        }
        if (_touch is { Visible: true } && (name is "Move" or "Aim") && !_settings.Hidden(name) &&
            _touch.LayoutRectangles.TryGetValue(name, out var stick))
            return new Rect2(stick.Position + _touch.GlobalPosition, stick.Size);
        if (FindTarget(name) is not Control control) return null;

        var rect = control.GetGlobalRect();
        // Cuando se llega a una opción fuera del área de scroll del menú real,
        // desplazar ese menú antes de medir el resaltado. Nunca desplazar la guía.
        for (Node? node = control.GetParent(); node != null && node != this; node = node.GetParent())
        {
            if (node is ScrollContainer scroll && !scroll.GetGlobalRect().Encloses(rect))
            {
                if (!scroll.GetGlobalRect().Intersects(rect) || rect.Size.Y <= scroll.GetGlobalRect().Size.Y)
                    scroll.EnsureControlVisible(control);
            }
            if (node is Control parent && parent.ClipContents)
                rect = rect.Intersection(parent.GetGlobalRect());
        }
        return rect.HasArea() ? rect : null;
    }
}
