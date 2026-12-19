using Godot;

namespace Arcana.Client;

public partial class Hud
{
    private Rect2 _touchMapHome;
    internal Rect2? PreferredTouchMap => _mapPanel.Visible ? _touchMapHome : null;
    internal Rect2 TouchPlayerRectangle => _playerPanel.GetGlobalRect();
    internal Rect2? CurrentMapRectangle => _mapPanel.IsVisibleInTree() ? _mapPanel.GetGlobalRect() : null;

    // La caja de cabecera es una región acotada del viewport. No se debe
    // conservar el ancho transitorio de los anclajes TopWide ni permitir que
    // una palabra larga convierta dos líneas en una columna a pantalla completa.
    private void SetCompactHeader(Rect2 bounds, float s, bool survival)
    {
        var row = (HBoxContainer)_topScore.GetParent();
        row.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        row.Position = bounds.Position / GameplayScale;
        row.Scale = Vector2.One;
        row.ClipContents = true;
        row.AddThemeConstantOverride("separation", 0);
        foreach (int i in new[] { 0, 2 })
        {
            var spacer = row.GetChild<Control>(i);
            spacer.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; spacer.CustomMinimumSize = Vector2.Zero;
        }
        _topScore.CustomMinimumSize = Vector2.Zero;
        _topScore.SizeFlagsHorizontal = SizeFlags.ExpandFill;

        // El límite de líneas evita mínimos verticales dependientes de un ancho
        // anterior. Supervivencia ya suministra saltos de línea explícitos.
        _match.AutowrapMode = TextServer.AutowrapMode.Off;
        _match.ClipText = true;
        _match.ClipContents = true;
        _match.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _match.MaxLinesVisible = 2;
        _match.AddThemeFontSizeOverride("font_size", Math.Max(12, (int)((survival ? 20 : 24) * s)));
        _match.CustomMinimumSize = new(0, 42 * s / GameplayScale);
        _objective.AutowrapMode = survival ? TextServer.AutowrapMode.Off : TextServer.AutowrapMode.WordSmart;
        _objective.ClipText = true;
        _objective.ClipContents = true;
        _objective.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _objective.MaxLinesVisible = 2;
        _objective.AddThemeFontSizeOverride("font_size", Math.Max(10, (int)(16 * s)));
        _objective.CustomMinimumSize = new(0, 42 * s / GameplayScale);
        _teams.AddThemeConstantOverride("separation", Math.Max(4, (int)(10 * s)));
        foreach (var label in _teams.GetChildren().OfType<ElementTextLabel>())
        {
            label.AddThemeFontSizeOverride("font_size", Math.Max(12, (int)(24 * s)));
            label.ClipText = true;
            label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            if (label == _blueScore || label == _redScore) label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        }
        _teams.CustomMinimumSize = new(0, 42 * s / GameplayScale);
        // No medir simultáneamente los puntos de equipo y el título de arena.
        _match.Visible = survival || _lastSnapshot?.Mode == Arcana.Core.GameMode.Arena;
        _teams.Visible = !survival && _lastSnapshot != null && _lastSnapshot.Mode != Arcana.Core.GameMode.Arena &&
            _lastSnapshot.Map != Arcana.Core.ArenaMapId.Practice;
        // Los Container de Godot redondean los mínimos de sus hijos al píxel.
        // Reservar cuatro unidades de margen evita que el último hijo sobresalga.
        row.Size = new(bounds.Size.X / GameplayScale, MathF.Ceiling(bounds.Size.Y / GameplayScale) + 4);
    }

    private void LayoutSurvivalHeader(Vector2 screen)
    {
        var timer = SurvivalEquipmentHud.TimerRectangle(screen);
        SetCompactHeader(timer, Math.Min(1, screen.Y / 720f), true);
    }

    private void ResizeTouchHud()
    {
        Vector2 screen = GetViewportRect().Size;
        float s = Math.Min(1, screen.Y / 720f);
        bool defense = _lastSnapshot?.Defense != null;
        _playerPanel.Scale = Vector2.One * s / GameplayScale;
        _playerPanel.Position = new Vector2(22 * s, 18 * s) / GameplayScale;
        _playerPanel.CustomMinimumSize = _playerPanel.Size = new(310, 176);
        // Acotar el bloque evita que su selección y zona reservada tapen toda la
        // cabecera en pantallas anchas. El objetivo se ajusta dentro de este ancho.
        float gap = Arcana.Core.ScreenPlacement.MinimumGap;
        float headerLeft = 332 * s + gap;
        float headerRight = screen.X - 382 * s - gap;
        float headerWidth = Math.Min(380 * s, Math.Max(100, headerRight - headerLeft));
        float headerCenter = Math.Clamp((headerLeft + headerRight) / 2, headerWidth / 2 + gap, Math.Max(headerWidth / 2 + gap, screen.X - headerWidth / 2 - gap));
        if (defense) LayoutSurvivalHeader(screen);
        else SetCompactHeader(new Rect2(headerCenter - headerWidth / 2, Math.Max(8, 12 * s), headerWidth, 84 * s), s, false);
        _mapPanel.Visible = !defense;
        _mapPanel.Scale = Vector2.One * s;
        _mapPanel.Size = _mapPanel.CustomMinimumSize = new(205, 151);
        _touchMapHome = new(new Vector2(screen.X - 235 * GameplayScale * s, 102 * s), new Vector2(205, 151) * GameplayScale * s);
        _spellsPanel.Scale = Vector2.One * s;
        _spellsPanel.CustomMinimumSize = new(320, 0);
        float spellsHeight = _spellsPanel.GetCombinedMinimumSize().Y;
        _spellsPanel.Size = new(320, spellsHeight);
        var spellsSize = _spellsPanel.Size * GameplayScale * s;
        var spellsPosition = new Vector2((screen.X - spellsSize.X) / 2, screen.Y - 100 * s - spellsSize.Y);
        _spellsPanel.Position = spellsPosition / GameplayScale;
        float width = 320 * s;
        _buffs.Size = new(width, 44 * s);
        float rowHeight = 44 * s + Arcana.Core.ScreenPlacement.MinimumGap / GameplayScale;
        _buffs.Position = new((screen.X / GameplayScale - width) / 2, spellsPosition.Y / GameplayScale - rowHeight);
        _buffs.AddThemeFontSizeOverride("font_size", Math.Max(10, (int)(16 * s)));
        _buffs.MaxLinesVisible = 2; _buffs.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _actionNotice.Size = new(width, 60 * s);
        _actionNotice.Position = new(_buffs.Position.X, _buffs.Position.Y - 60 * s - Arcana.Core.ScreenPlacement.MinimumGap / GameplayScale);
        _actionNotice.AddThemeFontSizeOverride("font_size", Math.Max(11, (int)(18 * s)));
        _actionNotice.MaxLinesVisible = 2; _actionNotice.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
    }

    internal void AppendTouchAreas(List<TouchHudArea> areas)
    {
        // Se reserva la altura de avisos y bonos aunque estén vacíos para evitar saltos durante el combate.
        foreach (Control control in new Control[] { _playerPanel, _topScore, _spellsPanel, _actionNotice, _buffs })
        {
            if (MobileLayout && control == _buffs && !control.Visible) continue;
            var widget = control == _topScore ? (Control)_topScore.GetParent() : control;
            areas.Add(new(control.Name, widget.GetGlobalRect(), widget));
        }
        areas.Add(new("HudLootNotice", _rewardBackdrop.GetGlobalRect(), _rewardBackdrop, Floating: !RewardNoticePending));
        // El HUD táctil nunca presenta los rótulos exclusivos de escritorio.
        if (MobileLayout) return;
        areas.Add(new("HudEventFeed", _feed.GetGlobalRect(), _feed, Floating: true));
        areas.Add(new("HudServerInfo", _server.GetGlobalRect(), _server, Floating: true));
        areas.Add(new("HudControlHints", _controls.GetGlobalRect(), _controls, Floating: true));
    }

    internal void PlaceTouchMap(Rect2 rect)
    {
        _mapPanel.Scale = rect.Size / (_mapPanel.Size * GameplayScale);
        _mapPanel.Position = (rect.Position - GlobalPosition) / GameplayScale;
    }
    internal void HideEditorPlayer() => _playerPanel.Hide();
    internal void SetTouchMapHidden(bool hidden) => _mapPanel.Visible = _lastSnapshot?.Defense == null && !hidden;
}
