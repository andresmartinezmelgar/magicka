using Arcana.Core;
using Godot;

namespace Arcana.Client;

internal enum OverviewScene { Manual, Automatic, Menu, Match, Inventory, Passive, Aura, Relics, Setup, Statistics }

/// <summary>HUD y menús de producción con una instantánea inmutable de ejemplo.
/// Nunca registra una partida, transmite comandos ni escribe preferencias de equipo.</summary>
public partial class SurvivalOverviewPreview : Control
{
    private Hud _hud = null!;
    private DefensePanel _defense = null!;
    private MobileControls? _touch;
    private TouchSettings _settings = null!;
    private OverviewScene? _scene;
    private readonly List<TouchHudArea> _areas = [];
    internal WorldSnapshot Snapshot { get; private set; } = null!;
    internal int PlayerId { get; private set; }

    internal void Build(Main owner, TouchSettings layout)
    {
        Name = "SurvivalOverviewPreview"; Ui.Full(this); MouseFilter = MouseFilterEnum.Ignore;
        // Respetar posiciones, tamaños y mano dominante. Los controles ocultos
        // se muestran solo en la visita para poder explicar también esas opciones.
        _settings = layout with { HiddenControls = new(StringComparer.Ordinal) };
        var example = GameWorld.TutorialScenario.CreateSurvivalOverview();
        Snapshot = example.World.Snapshot(); PlayerId = example.Player.Id;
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
        _defense.Build(owner, _ => { }, overviewPreview: true);
        _defense.SetNetworkStats("Vista de ejemplo · sin conexión");
        _defense.Update(Snapshot, PlayerId, false, false);
        ShowScene(OverviewScene.Manual);
    }

    internal void ShowScene(OverviewScene scene)
    {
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
            _touch.ConfigureSpellShortcuts(new() { Enabled = scene == OverviewScene.Automatic });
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
                case OverviewScene.Passive: _defense.ShowSection(2); _defense.ShowPowers(true); break;
                case OverviewScene.Aura: _defense.ShowSection(2); _defense.ShowPowers(false); break;
                case OverviewScene.Statistics: _defense.ShowSection(3); break;
                case OverviewScene.Relics: _defense.ShowSection(5); break;
                case OverviewScene.Setup: _defense.ShowSection(6); break;
            }
        }
        DisablePreviewInput(this);
        LayoutHud();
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
        _hud.Update(Snapshot, PlayerId, "Vista guiada", 0);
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

    internal Rect2? Target(string name)
    {
        if (_touch is { Visible: true } && (name is "Move" or "Aim") &&
            _touch.LayoutRectangles.TryGetValue(name, out var stick))
            return new Rect2(stick.Position + _touch.GlobalPosition, stick.Size);
        if (FindChild(name, true, false) is not Control control || !control.IsVisibleInTree()) return null;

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
