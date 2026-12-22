using Arcana.Core;
using Godot;

namespace Arcana.Client;

/// <summary>Recorrido sobre controles reales. El rectángulo se mide después de
/// aplicar el layout de juego, también cuando el viewport cambia de tamaño.</summary>
public partial class SurvivalOverviewPanel : Control
{
    private sealed record GuideStep(OverviewScene Scene, string Target, string Title, string Text,
        bool Optional = false, OverviewScene? After = null, string? Result = null, int? Choice = null);
    private readonly List<GuideStep> _steps = [];
    private SurvivalOverviewPreview _preview = null!;
    private Action? _cancel;
    private Func<bool, bool>? _finish;
    private Panel _card = null!;
    private ScrollContainer _scroll = null!;
    private Control _footer = null!;
    private readonly List<Button> _navButtons = [];
    private Label _counter = null!, _title = null!, _description = null!, _error = null!;
    private Button _next = null!;
    private CheckButton _repeatCheck = null!;
    private Rect2? _highlight, _pointerBounds;
    private Vector2? _pointerTip, _renderTip;
    private Vector2 _motionStart;
    private Control _handLayer = null!;
    private string _targetName = "";
    private int _stage;
    private bool _demoSucceeded;
    internal bool DemoSucceeded => _demoSucceeded;
    internal Vector2? RenderedPointer => _renderTip;
    private Vector2 _pointerDirection = Vector2.One;
    private float _pointerScale = 1, _tapTime;
    private const float CardPadding = 12, BodyTop = 34, FooterGap = 8, NavHeight = 48;
    private const int BodySpacing = 6;
    private static readonly Vector2[] HandOutline =
    [
        new(-5, 15), new(-5, 5), new(-4, 2), new(-2, 0), new(1, 0),
        new(4, 2), new(5, 5), new(5, 23), new(7, 19), new(11, 18),
        new(15, 20), new(16, 23), new(19, 21), new(23, 21), new(26, 24),
        new(27, 27), new(30, 25), new(33, 26), new(35, 29), new(35, 39),
        new(33, 46), new(28, 53), new(11, 53), new(7, 46), new(0, 38),
        new(-8, 31), new(-10, 27), new(-9, 24), new(-6, 22), new(-3, 23),
        new(2, 28), new(-5, 19)
    ];
    private bool _startMatch, _dirty = true;
    private int _step;
    internal int Step => _step;
    internal int StepCount => _steps.Count;
    internal Rect2? Highlight => _highlight;
    internal Vector2? PointerTip => _pointerTip;
    internal Rect2? PointerBounds => _pointerBounds;
    internal float TapTime => _tapTime;
    internal Rect2 CalloutRect => _card.GetGlobalRect();
    internal bool OptionalTarget => _steps[_step].Optional;
    internal string TargetName => _targetName;
    internal string StepTarget => _steps[_step].Target;
    internal bool GestureComplete => _stage == 2 && _tapTime >= 1.3f;
    internal bool ShowingChoices => _stage == 1;
    internal bool DemonstratesAction => _steps[_step].After != null;
    internal OverviewScene? ExpectedScene => _steps[_step].After;

    internal void Build(SurvivalOverviewPreview preview, bool repeat, bool startMatch, Action cancel, Func<bool, bool> finish)
    {
        _preview = preview; _startMatch = startMatch; _cancel = cancel; _finish = finish;
        BuildSteps();
        Name = "SurvivalOverview"; Theme = Ui.Theme(); MouseFilter = MouseFilterEnum.Stop; Ui.Full(this);
        _card = new Panel { Name = "OverviewFrame", MouseFilter = MouseFilterEnum.Stop, ClipContents = true };
        var frame = Ui.ModalPanel(); frame.BorderColor = Ui.Gold; _card.AddThemeStyleboxOverride("panel", frame); AddChild(_card);
        _counter = new Label { MouseFilter = MouseFilterEnum.Ignore };
        _counter.AddThemeFontSizeOverride("font_size", 14); _counter.AddThemeColorOverride("font_color", Ui.Muted); _card.AddChild(_counter);
        _scroll = new ContentScrollContainer { Name = "OverviewScroll", ClipContents = true,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        Ui.VisibleVerticalScroll(_scroll); _card.AddChild(_scroll);
        var body = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", BodySpacing); _scroll.AddChild(body);
        _title = new Label { Name = "OverviewTitle", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _title.AddThemeFontSizeOverride("font_size", 23); _title.AddThemeColorOverride("font_color", Ui.Gold); body.AddChild(_title);
        _description = new Label { Name = "OverviewDescription", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _description.AddThemeFontSizeOverride("font_size", 19); _description.AddThemeColorOverride("font_color", Ui.Text); body.AddChild(_description);
        _error = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, Visible = false };
        _error.AddThemeFontSizeOverride("font_size", 17); _error.AddThemeColorOverride("font_color", Ui.Red); body.AddChild(_error);
        _footer = new Control { MouseFilter = MouseFilterEnum.Ignore };
        _card.AddChild(_footer);
        _repeatCheck = new CheckButton { Text = "Repetir antes de jugar", Name = "OverviewRepeat", ButtonPressed = repeat,
            CustomMinimumSize = new(0, NavHeight), SizeFlagsHorizontal = SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _repeatCheck.AddThemeFontSizeOverride("font_size", 17); _footer.AddChild(_repeatCheck);
        Button Nav(string text, string name, Action action, bool primary = false)
        {
            var button = Ui.Button(text, action, primary); button.Name = name;
            button.CustomMinimumSize = new(44, NavHeight); button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            button.ClipText = true; button.AddThemeFontSizeOverride("font_size", 16);
            foreach (var state in new[] { "normal", "hover", "pressed", "disabled" })
                if (button.GetThemeStylebox(state) is StyleBoxFlat old)
                {
                    var style = (StyleBoxFlat)old.Duplicate();
                    style.ContentMarginLeft = style.ContentMarginRight = 5;
                    style.ContentMarginTop = style.ContentMarginBottom = 3;
                    button.AddThemeStyleboxOverride(state, style);
                }
            _footer.AddChild(button); _navButtons.Add(button); return button;
        }
        Nav("Salir", "OverviewCancel", Cancel); Nav("Atrás", "OverviewBack", Previous);
        _next = Nav("Siguiente", "OverviewNext", Next, true);
        _handLayer = new Control { MouseFilter = MouseFilterEnum.Ignore, ZIndex = 5 };
        AddChild(_handLayer); Ui.Full(_handLayer); _handLayer.Draw += DrawPointer;
        Resized += () => _dirty = true;
        RenderStep();
    }

    private void BuildSteps()
    {
        void Add(string target, string title, string description, OverviewScene scene = OverviewScene.Manual,
            bool optional = false, OverviewScene? after = null, string? result = null, int? choice = null)
            => _steps.Add(new(scene, target, title, description, optional, after, result, choice));
        bool mobile = Ui.IsMobile;
        Add("MatchObjective", "Supervivencia", "Vidas, duración, dificultad y enemigos. Vigila cuándo llega el siguiente coloso.", optional: true);
        Add("OverviewMeters", "Estado del mago", "Vida, escudo y energía. Cura al mago, renueva su protección y reserva energía para lanzar magias.", optional: true);
        Add("DefenseSummary", "Progreso", "Nivel, experiencia, oro, bajas y vidas. El oro permite mejorar equipo, habilidades y auras.", optional: true);
        if (mobile)
        {
            Add("Move", "Movimiento", "El joystick de movimiento desplaza al mago. Se respeta la posición que tengas configurada.", optional: true);
            Add("Aim", "Apuntar y lanzar", "El joystick de lanzamiento dirige los hechizos. Mantén y suelta para cargar una roca.", optional: true);
        }
        Add("OverviewElements", "Elementos y hechizos", mobile && _preview.AutomaticSpells
            ? "Tienes los atajos automáticos Defensa y Ataque. En Menú puedes recuperar los ocho elementos manuales."
            : "Combina hasta tres cargas: agua, vida, escudo, frío, rayo, arcano, tierra y fuego. Lanza hacia un enemigo, sobre ti o en área.", optional: true);
        Add("HudSpellQueue", "Combinación", "Aquí ves las cargas seleccionadas antes del lanzamiento.", optional: true);
        Add("OverviewMagicks", "Magias especiales", "Celeridad, Traslación, Meteoro y Reanimar: cada magia consume energía y tiene un efecto distinto.", optional: true);
        Add("OverviewEquipment", "Equipo equipado", "Las seis ranuras: gorro, pechera, arma, botas y dos anillos. En partida puedes consultar cada pieza.", optional: true);
        Add("DefenseShopButton", "Menú de Supervivencia", "Abro el menú de partida. Si eres el único humano, se pausa el combate mientras lo consultas.",
            optional: true, after: OverviewScene.Menu, result: "DefenseTab1");
        Add("DefenseTab1", "Inventario de partida", "Entro en Equipo. Aquí comparas piezas, las equipas o las proteges como favoritas; todo es temporal.",
            OverviewScene.Menu, after: OverviewScene.Inventory, result: "EquipmentActions");
        Add("EquipmentActions", "Equipo automático", "Pulso Opciones y elijo Equipo automático. El sistema puede escoger y vender piezas de forma automática.",
            OverviewScene.Inventory, after: OverviewScene.Setup, result: "SurvivalSetupElement", choice: 6);
        Add("SurvivalSetupElement", "1. Elemento preferido", "Abro el selector y elijo Arcano como ejemplo. El sistema busca equipo que potencie el elemento elegido.",
            OverviewScene.Setup, after: OverviewScene.Setup, choice: (int)Element.Arcane);
        Add("SurvivalSetupPriority0", "2. Primera prioridad", "Elijo Marca arcana como primer afijo Mítico. Tiene preferencia sobre las bonificaciones normales.",
            OverviewScene.Setup, after: OverviewScene.Setup, choice: (int)ItemAffixKind.ArcaneMark);
        Add("SurvivalSetupPriority1", "3. Segunda prioridad", "Elijo Eco arcano como segunda prioridad. Puedes añadir otros efectos, sin repetirlos.",
            OverviewScene.Setup, after: OverviewScene.Setup, choice: (int)ItemAffixKind.ArcaneEcho);
        Add("SurvivalSetupApply", "4. Aplicar y activar", "Activo el equipo automático de ejemplo. Vende descartes; conserva Míticos, favoritos y elecciones manuales.",
            OverviewScene.Setup, after: OverviewScene.Setup, result: "SurvivalSetupStatus");
        Add("DefenseShopBack", "Regresar al inventario", "Vuelvo al inventario. Puedes cambiar piezas manualmente o volver a configurar el equipo automático.",
            OverviewScene.Setup, after: OverviewScene.Inventory, result: "EquipmentBackToShop");
        Add("EquipmentBackToShop", "Regresar al menú", "Vuelvo al menú de Supervivencia para configurar las habilidades de la partida.",
            OverviewScene.Inventory, after: OverviewScene.Menu, result: "DefenseTab2");
        Add("DefenseTab2", "Poderes automáticos", "Abro Poderes. Aquí eliges qué habilidades y auras mejorar con el oro de tu partida.",
            OverviewScene.Menu, after: OverviewScene.Powers, result: "DefensePowersPassiveTab");
        Add("DefensePowersPassiveTab", "Habilidades automáticas", "Pulso Habilidades automáticas. Lee los efectos, condiciones y recargas antes de seleccionar una.",
            OverviewScene.Powers, after: OverviewScene.Passive, result: "DefensePassive0");
        Add("DefensePassive0", "Elegir una habilidad", "Compro una habilidad de ejemplo con oro temporal. Se activa según su efecto y recarga; puedes mejorarla por niveles.",
            OverviewScene.Passive, after: OverviewScene.Passive);
        Add("DefensePowersAuraTab", "Elegir auras", "Pulso Auras. Sus efectos se aplican alrededor del mago; compara el radio, efecto y coste.",
            OverviewScene.Passive, after: OverviewScene.Aura, result: "DefenseAura0");
        Add("DefenseAura0", "Mejorar un aura", "Compro un aura de ejemplo. Cada nivel aumenta su efecto; el oro de esta visita no pertenece a tu partida.",
            OverviewScene.Aura, after: OverviewScene.Aura);
        Add("DefenseShopBack", "Más opciones", "Regreso al menú: Partida, Estadísticas y Reliquias permiten consultar el progreso y las mejoras acumuladas.",
            OverviewScene.Aura, after: OverviewScene.Menu, result: "DefenseTab3");
        Add("DefenseShopClose", "Continuar", "Cierro el menú para volver al HUD de Supervivencia. Salir de la guía no cancela la partida seleccionada.",
            OverviewScene.Menu, after: OverviewScene.Manual, result: "MatchObjective");
        Add("MatchObjective", "Todo preparado", _startMatch
            ? "Pulsa Jugar o Salir para entrar en la partida seleccionada. Puedes repetir esta guía si lo necesitas."
            : "Pulsa Terminar o Salir para volver a la pantalla de origen.", optional: true);
    }

    private void RenderStep()
    {
        var step = _steps[_step];
        _preview.ShowScene(step.Scene);
        _counter.Text = $"VISTA GUIADA · {_step + 1}/{StepCount}";
        _title.Text = step.Title; _description.Text = step.Text;
        _error.Hide(); _repeatCheck.Visible = _step == StepCount - 1;
        _next.Text = _step < StepCount - 1 ? "Siguiente" : _startMatch ? "Jugar" : "Terminar";
        _scroll.ScrollVertical = 0;
        _stage = step.After == null ? 2 : 0; _demoSucceeded = step.After == null;
        BeginGesture(step.Target);
        _next.GrabFocus();
    }

    private void BeginGesture(string target)
    {
        _targetName = target;
        _motionStart = _renderTip ?? new Vector2(Size.X * .5f, Size.Y * .36f);
        _tapTime = 0; _dirty = true; RefreshHighlight();
    }

    internal void RefreshHighlight()
    {
        if (_card == null || !IsVisibleInTree() || Size.X < 80 || Size.Y < 100) return;
        var viewport = new Rect2(Vector2.Zero, Size);
        var rect = _preview.Target(_targetName)?.Intersection(viewport);
        if (rect is { } target && !target.HasArea()) rect = null;
        var highlight = rect?.Grow(4).Intersection(viewport);
        if (!_dirty && _highlight == highlight) return;
        _dirty = false; _highlight = highlight;
        PlaceCallout(viewport, highlight);
        PlacePointer(viewport, highlight);
        QueueRedraw(); _handLayer.QueueRedraw();
    }

    private const float FooterHeight = NavHeight * 2 + 4;

    private void PlaceCallout(Rect2 screen, Rect2? target)
    {
        // La tarjeta y los tres botones nunca cambian de posición entre pasos.
        float width = Math.Min(screen.Size.X - 20, Math.Clamp(screen.Size.X * .72f, 450, 680));
        float height = Math.Min(screen.Size.Y - 20, 278);
        _card.Position = new((screen.Size.X - width) / 2, screen.Size.Y - height - 10);
        _card.Size = new(width, height);
        float contentWidth = width - 2 * CardPadding;
        _counter.Position = new(CardPadding, 8); _counter.Size = new(contentWidth, 22);
        _footer.Size = new(contentWidth, FooterHeight);
        _footer.Position = new(CardPadding, height - CardPadding - FooterHeight);
        _repeatCheck.Position = Vector2.Zero; _repeatCheck.Size = new(contentWidth, NavHeight);
        // No usar la medida del texto para repartir el ancho de los botones:
        // "Jugar" y "Terminar" ocuparán exactamente la misma caja que "Siguiente".
        const float gap = 4;
        float buttonWidth = (contentWidth - gap * 2) / 3;
        for (int i = 0; i < _navButtons.Count; i++)
        {
            _navButtons[i].Position = new(i * (buttonWidth + gap), FooterHeight - NavHeight);
            _navButtons[i].Size = new(buttonWidth, NavHeight);
        }
        float readingEnd = _footer.Position.Y + (_repeatCheck.Visible ? 0 : FooterHeight - NavHeight);
        _scroll.Position = new(CardPadding, BodyTop);
        _scroll.Size = new(contentWidth, Math.Max(1, readingEnd - BodyTop - FooterGap));
    }

    // El dedo se dibuja en coordenadas del control, no del ratón ni de los
    // botones de navegación. Buscar una orientación que lo mantenga dentro
    // del viewport y lejos del panel de explicación, incluso en los bordes.
    private void PlacePointer(Rect2 screen, Rect2? highlight)
    {
        _pointerTip = null; _pointerBounds = null;
        if (highlight is not { } target) return;
        _pointerScale = Math.Clamp(Size.X / 640f, .85f, 1.15f);
        var card = new Rect2(_card.Position, _card.Size);
        float Area(Rect2 rect) => rect.HasArea() ? rect.Size.X * rect.Size.Y : 0;
        float best = float.PositiveInfinity;
        var actual = _preview.Group(_targetName).FirstOrDefault(r => r.HasArea());
        if (actual.HasArea()) target = actual.Intersection(screen).Grow(2).Intersection(screen);
        foreach (float fx in new[] { .5f })
        foreach (float fy in new[] { .5f })
        foreach (float dx in new[] { 1f, -1f })
        foreach (float dy in new[] { 1f, -1f })
        {
            var tip = target.Position + target.Size * new Vector2(fx, fy);
            var direction = new Vector2(dx, dy);
            var a = tip + new Vector2(-19, -19) * direction * _pointerScale;
            var b = tip + new Vector2(38, 63) * direction * _pointerScale;
            var bounds = new Rect2(new(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y)), new(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y)));
            float penalty = (Area(bounds) - Area(bounds.Intersection(screen))) * 3 +
                Area(bounds.Intersection(card)) * 6 + tip.DistanceTo(target.GetCenter());
            if (card.HasPoint(tip)) penalty += 100000;
            if (penalty >= best) continue;
            best = penalty;
            _pointerTip = tip; _pointerDirection = direction; _pointerBounds = bounds;
        }
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree()) return;
        AdvanceGesture((float)delta);
    }

    internal void AdvanceGesture(float delta)
    {
        _tapTime = Math.Min(1.4f, _tapTime + delta);
        if (_pointerTip is { } target)
        {
            float t = Math.Clamp(_tapTime / .68f, 0, 1);
            t = t * t * (3 - 2 * t);
            _renderTip = _motionStart.Lerp(target, t);
        }
        else _renderTip = null;

        // Al coincidir con la tarjeta fija, el texto se atenúa solo durante
        // la demostración. El pie permanece visible y operativo.
        bool overlap = _highlight is { } marked && _card.GetGlobalRect().Intersects(marked);
        bool reveal = overlap && (_stage < 2 || _tapTime < 1.15f);
        _card.SelfModulate = new(1, 1, 1, reveal ? .12f : 1);
        _counter.Modulate = _scroll.Modulate = new(1, 1, 1, reveal ? .10f : 1);
        _handLayer.QueueRedraw();
        if (_stage < 2 && _tapTime >= 1.05f) ExecuteAction();
    }

    private void ExecuteAction()
    {
        var step = _steps[_step];
        if (step.After is not { } after) { _stage = 2; return; }
        if (_stage == 0 && step.Choice is { } choice)
        {
            if (_preview.OpenChoices(step.Target, choice)) { _stage = 1; BeginGesture("OverviewChoice"); return; }
        }
        _demoSucceeded = step.Choice is { } id
            ? _preview.Choose(step.Target, id, after)
            : _preview.Click(step.Target, after);
        // El HUD personalizado puede ocultar Menú. La visita continúa sin
        // tocar esa configuración ni enviar comandos a una partida real.
        if (!_demoSucceeded && step.Optional) _preview.ShowScene(after);
        _stage = 2;
        BeginGesture(step.Result ?? step.Target);
    }

    private void CompletePendingGesture()
    {
        // Siguiente es inmediato, también durante el desplazamiento del dedo.
        for (int i = 0; i < 2 && _stage < 2; i++) ExecuteAction();
    }

    private void DrawPointer()
    {
        if (_renderTip is not { } tip) return;
        if (_stage == 2 && _tapTime >= 1.15f && _card.GetGlobalRect().HasPoint(tip)) return;
        // Tocar, emitir una onda y levantar el dedo; nunca se sintetiza input.
        float phase = Math.Clamp((_tapTime - .68f) / .72f, 0, 1);
        float lift = phase < .3f ? 1 - phase / .3f : phase < .48f ? 0 : Math.Min(1, (phase - .48f) / .30f);
        if (phase >= .23f && phase < .65f)
        {
            float pulse = (phase - .23f) / .42f;
            _handLayer.DrawArc(tip, (5 + 13 * pulse) * _pointerScale, 0, MathF.PI * 2, 40,
                new Color(1f, .84f, .32f, 1 - pulse), 2.8f, true);
        }
        var anchor = tip + new Vector2(0, lift * 7 * _pointerDirection.Y * _pointerScale);
        var points = HandOutline.Select(p => anchor + p * _pointerDirection * _pointerScale).ToArray();
        _handLayer.DrawColoredPolygon(points.Select(p => p + new Vector2(2, 3)).ToArray(), new Color(0, 0, 0, .45f));
        _handLayer.DrawColoredPolygon(points, new Color(.99f, .96f, .87f));
        _handLayer.DrawPolyline(points.Append(points[0]).ToArray(), new Color(.15f, .12f, .09f), 2.2f, true);
    }

    public override void _Draw()
    {
        var screen = new Rect2(Vector2.Zero, Size);
        var shade = new Color(0.025f, 0.045f, 0.075f, .76f);
        void Fill(Rect2 r) { if (r.HasArea()) DrawRect(r, shade); }
        if (_highlight is not { } target) { Fill(screen); return; }
        Fill(new(Vector2.Zero, new(Size.X, target.Position.Y)));
        Fill(new(new(0, target.End.Y), new(Size.X, Size.Y - target.End.Y)));
        Fill(new(new(0, target.Position.Y), new(target.Position.X, target.Size.Y)));
        Fill(new(new(target.End.X, target.Position.Y), new(Size.X - target.End.X, target.Size.Y)));
        DrawRect(target, Ui.Gold, false, 3);
    }

    private void Previous()
    {
        if (_step == 0) { Cancel(); return; }
        _preview.CloseChoices();
        _step--; RenderStep();
    }

    private void Next()
    {
        if (_step < StepCount - 1) { CompletePendingGesture(); _step++; RenderStep(); return; }
        if (_finish?.Invoke(_repeatCheck.ButtonPressed) != true)
        { _error.Text = "No se pudo guardar. Reintenta o sal de la guía."; _error.Show(); _dirty = true; }
    }

    internal void Cancel() => _cancel?.Invoke();
}
