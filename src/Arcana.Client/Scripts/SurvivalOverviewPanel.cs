using Arcana.Core;
using Godot;

namespace Arcana.Client;

/// <summary>Recorrido sobre controles reales. El rectángulo se mide después de
/// aplicar el layout de juego, también cuando el viewport cambia de tamaño.</summary>
public partial class SurvivalOverviewPanel : Control
{
    private sealed record GuideStep(OverviewScene Scene, string Target, string Title, string Text, bool Optional = false);
    private readonly List<GuideStep> _steps = [];
    private SurvivalOverviewPreview _preview = null!;
    private Action? _cancel;
    private Func<bool, bool>? _finish;
    private Panel _card = null!;
    private ScrollContainer _scroll = null!;
    private VBoxContainer _footer = null!;
    private Label _counter = null!, _title = null!, _description = null!, _error = null!;
    private Button _next = null!;
    private CheckButton _repeatCheck = null!;
    private Rect2? _highlight, _pointerBounds;
    private Vector2? _pointerTip;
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
    internal string TargetName => _steps[_step].Target;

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
        _footer = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        _footer.AddThemeConstantOverride("separation", 4); _card.AddChild(_footer);
        _repeatCheck = new CheckButton { Text = "Repetir antes de jugar", Name = "OverviewRepeat", ButtonPressed = repeat,
            CustomMinimumSize = new(0, NavHeight), SizeFlagsHorizontal = SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _repeatCheck.AddThemeFontSizeOverride("font_size", 17); _footer.AddChild(_repeatCheck);
        var navigation = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        navigation.AddThemeConstantOverride("separation", 4); _footer.AddChild(navigation);
        Button Nav(string text, string name, Action action, bool primary = false)
        {
            var button = Ui.Button(text, action, primary); button.Name = name;
            button.CustomMinimumSize = new(44, NavHeight); button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            button.ClipText = false; button.AddThemeFontSizeOverride("font_size", 16);
            foreach (var state in new[] { "normal", "hover", "pressed", "disabled" })
                if (button.GetThemeStylebox(state) is StyleBoxFlat old)
                {
                    var style = (StyleBoxFlat)old.Duplicate();
                    style.ContentMarginLeft = style.ContentMarginRight = 5;
                    style.ContentMarginTop = style.ContentMarginBottom = 3;
                    button.AddThemeStyleboxOverride(state, style);
                }
            navigation.AddChild(button); return button;
        }
        Nav("Salir", "OverviewCancel", Cancel); Nav("Atrás", "OverviewBack", Previous);
        _next = Nav("Siguiente", "OverviewNext", Next, true);
        Resized += () => _dirty = true;
        RenderStep();
    }

    private void BuildSteps()
    {
        void Add(string target, string title, string description, OverviewScene scene = OverviewScene.Manual, bool optional = false)
            => _steps.Add(new(scene, target, title, description, optional));
        bool mobile = Ui.IsMobile;
        Add("HudSurvivalLives", "Tus vidas", "Dispones de dos vidas. Si agotas ambas, dejas de combatir. Esta escena está detenida; aún no has entrado en una partida.");
        Add("MatchObjective", "Tiempo y amenaza", "Tiempo transcurrido, dificultad y enemigos. Vigila también la aparición del siguiente coloso.");
        Add("HealthBar", "Vida", "Si se vacía, pierdes una vida. Usa Vida para curarte y evita quedarte rodeado.");
        Add("ShieldBar", "Escudo", "Absorbe daño mientras está activo. Puedes renovarlo con tus hechizos de protección.");
        Add("EnergyBar", "Energía", "Las magias especiales consumen energía. Revisa el coste y espera a recuperarla.");
        Add("DefenseProgress", "Progreso de Supervivencia", "Nivel, experiencia, oro, bajas y vidas. Consigue oro para mejorar poderes y equipo.");
        Add("DefenseMetrics", "Rendimiento y conexión", "Aquí aparecen los FPS y los datos de red durante una partida online.");
        if (!mobile) Add("MiniMapPanel", "Minimapa", "En las pantallas donde está visible, orienta tu desplazamiento y localiza objetivos.", optional: true);
        if (mobile)
        {
            Add("Move", "Movimiento", "Mueve el joystick para escapar de grupos y buscar botín.");
            Add("Aim", "Dirección del hechizo", "Apunta con este joystick para lanzar hacia los enemigos; las rocas se pueden cargar.");
        }
        string[] elements = ["Moja al enemigo y prepara la congelación.", "Cura a tu mago o a un aliado.",
            "Crea protección personal o barreras, según la mezcla.", "Enfría y congela objetivos mojados.",
            "Descargas eléctricas; evita lanzarlo mientras estés mojado.", "Haz de energía recto; atraviesa aliados en Supervivencia.",
            "Lanza rocas. Mantén para cargar y suelta para disparar.", "Quema a los enemigos; sobre ti, sirve para secarte."];
        foreach (var element in Enum.GetValues<Element>())
            Add((mobile ? "TouchElement" : "HudElement") + element,
                Ui.ElementName(element) + (mobile ? "" : " · " + Ui.ElementKey(element)), elements[(int)element]);
        Add("HudSpellQueue", "Mezcla de elementos", "Puedes seleccionar hasta tres cargas, incluso repetidas. Aquí ves la combinación que vas a lanzar.");
        if (mobile)
        {
            Add("TouchSelf", "Sobre mí", "Aplica la mezcla a tu propio mago: cura, protección o eliminación de estados.");
            Add("TouchNova", "En área", "Lanza la mezcla alrededor de tu mago; útil cuando los enemigos te rodean.");
            Add("TouchSpellDefense", "Defensa automática", "Si activas Hechizos automáticos, prepara una combinación defensiva según la situación.", OverviewScene.Automatic);
            Add("TouchSpellAttack", "Ataque automático", "Prepara una combinación de daño según el enemigo. Puedes regresar a la selección manual desde Menú.", OverviewScene.Automatic);
        }
        else Add("HudCastControls", "Cómo lanzar", "Clic derecho: frontal. Botón central: sobre ti. Mayús + derecho: en área. Retroceso borra la combinación.");
        string[] magicks = ["Aumenta temporalmente la velocidad para escapar o recolocarte.", "Desplázate rápidamente a otro punto.",
            "Inflige daño en una zona. Puedes dirigirlo al grupo más numeroso.", "Recupera a un aliado cuando hay un objetivo válido y energía suficiente."];
        for (int i = 0; i < SpellBalance.Magicks.Count(); i++)
            Add(mobile ? "TouchMagick" + i : i == 2 ? "DesktopMeteorAction" : "HudMagick" + i,
                SpellBalance.Magicks[i].Name, magicks[i], mobile ? OverviewScene.Automatic : OverviewScene.Manual);
        var slots = new[] {
            (EquipmentSlot.Hat, "Gorro"), (EquipmentSlot.Chest, "Pechera"), (EquipmentSlot.Weapon, "Arma"),
            (EquipmentSlot.GoldRing, "Anillo de oro"), (EquipmentSlot.Boots, "Botas"), (EquipmentSlot.MagicRing, "Anillo mágico") };
        string[] pieces = ["Consulta los atributos del gorro y sus mejoras.", "Revisa las bonificaciones y protección que aporta la pechera.",
            "El arma aporta atributos y efectos. Compara los que benefician tus hechizos.", "Consulta los efectos de oro y las mejoras de este anillo.",
            "Consulta los atributos de las botas; compara las que favorecen tu movilidad.", "Revisa los efectos de esta ranura de apoyo, escudo o magia."];
        for (int i = 0; i < slots.Length; i++)
            Add(SurvivalEquipmentHud.Key(slots[i].Item1), slots[i].Item2,
                pieces[i] + " Pulsa la pieza en una partida para ver sus detalles. El equipo mostrado aquí es de ejemplo.");
        if (mobile)
        {
            Add("TouchUtility0", "Ayuda", "Consulta los controles y hechizos durante la partida.");
            Add("TouchUtility1", "Clasificación", "Consulta las estadísticas de los participantes.");
            Add("TouchUtility2", "Menú general", "Abre las opciones y controles generales del juego.");
        }
        Add("DefenseShopButton", "Menú de Supervivencia", "Desde aquí compras mejoras y consultas tu progreso. Con un solo humano, el menú pausa la partida.");
        Add("DefenseTab0", "Partida", "Consulta vidas, tiempo, dificultad y acceso a la guía de botín y enemigos.", OverviewScene.Menu);
        Add("DefenseTab1", "Equipo", "Abre el inventario temporal de esta partida. Aquí no se modifica tu inventario de cuenta.", OverviewScene.Menu);
        Add("DefenseTab2", "Poderes", "Compra habilidades automáticas y auras con el oro de la partida.", OverviewScene.Menu);
        Add("DefenseTab3", "Estadísticas", "Consulta bonificaciones del equipo, mejoras de partida y daño personal.", OverviewScene.Menu);
        Add("DefenseTab5", "Reliquias", "Consulta las mejoras recogidas y los efectos acumulados durante esta partida.", OverviewScene.Menu);
        Add("DefenseTab7", "Bots aliados", "Si juegas con bots aliados, puedes consultar su inventario y gestionar sus poderes.", OverviewScene.Menu, optional: true);
        Add("DefenseMatchResult", "Estado de la partida", "El resumen indica vidas, duración, amenaza y situación de los colosos.", OverviewScene.Match);
        Add("DefenseGuide", "Guía de botín y enemigos", "Consulta las reglas y los enemigos especiales de Supervivencia desde Partida.", OverviewScene.Match);
        Add("EquipmentActions", "Opciones de inventario", "Desde Opciones puedes comprar equipo de partida y acceder a la configuración automática.", OverviewScene.Inventory);
        Add("EquipmentSlotHat", "Equipar y comparar", "Selecciona la ranura del personaje para comparar piezas, equipar o mejorar. La estrella protege los favoritos.", OverviewScene.Inventory);
        Add("EquipmentItemsTab", "Objetos", "Abre las alternativas de la ranura seleccionada. No se modifica ningún objeto durante esta visita.", OverviewScene.Inventory);
        Add("EquipmentTotalsTab", "Atributos", "Consulta las bonificaciones totales del equipo y de la partida.", OverviewScene.Inventory);
        Add("SurvivalSetupElement", "Equipo automático", "Elige el elemento a potenciar: el sistema compara todas las ranuras y las bonificaciones del conjunto.", OverviewScene.Setup);
        Add("SurvivalSetupPriority0", "Prioridades Míticas", "Ordena los afijos por importancia. Los efectos diferentes no se cuentan dos veces.", OverviewScene.Setup);
        Add("SurvivalSetupApply", "Aplicar y activar", "Equipa la mejor combinación y vende los descartes no protegidos según las reglas. Las piezas Míticas, favoritas y protegidas se conservan.", OverviewScene.Setup);
        Add("DefensePowersPassiveTab", "Habilidades automáticas", "Se activan conforme a su efecto y recarga. Puedes invertir oro para subir sus niveles.", OverviewScene.Passive);
        Add("DefensePassive0", "Comprar o mejorar", "Cada habilidad muestra su nivel, efecto y coste. Las compras solo se realizan durante una partida real.", OverviewScene.Passive);
        Add("DefensePowersAuraTab", "Auras", "Sus efectos alcanzan una zona alrededor del mago. Consulta el radio y qué aporta cada nivel.", OverviewScene.Aura);
        Add("DefenseAura0", "Mejorar un aura", "Gasta oro para aumentar el nivel y los efectos del aura elegida.", OverviewScene.Aura);
        Add("DefenseCollectedRelics", "Reliquias recogidas", "Estas mejoras se conservan durante la partida, también al morir.", OverviewScene.Relics);
        Add("DefensePersonalDamage", "Mi daño", "Abre el resumen de daño personal para comprobar qué elementos y poderes están funcionando.", OverviewScene.Statistics);
        Add("DefenseShopButton", "Listo para Supervivencia",
            _startMatch ? "Pulsa Jugar para comenzar la partida que has elegido. Puedes repetir esta visita cuando quieras."
                : "Pulsa Terminar para volver a la pantalla de origen. Puedes volver a consultar la visita desde Ayuda o Ajustes.");
    }

    private void RenderStep()
    {
        var step = _steps[_step];
        _preview.ShowScene(step.Scene);
        _counter.Text = $"VISTA GUIADA · {_step + 1}/{StepCount}";
        _title.Text = step.Title; _description.Text = step.Text;
        _error.Hide(); _repeatCheck.Visible = _step == StepCount - 1;
        _next.Text = _step < StepCount - 1 ? "Siguiente" : _startMatch ? "Jugar" : "Terminar";
        _scroll.ScrollVertical = 0; _tapTime = 0; _dirty = true;
        RefreshHighlight(); _next.GrabFocus();
    }

    internal void RefreshHighlight()
    {
        if (_card == null || !IsVisibleInTree() || Size.X < 80 || Size.Y < 100) return;
        var viewport = new Rect2(Vector2.Zero, Size);
        var rect = _preview.Target(_steps[_step].Target)?.Intersection(viewport);
        if (rect is { } target && !target.HasArea()) rect = null;
        var highlight = rect?.Grow(4).Intersection(viewport);
        if (!_dirty && _highlight == highlight) return;
        _dirty = false; _highlight = highlight;
        var step = _steps[_step];
        _description.Text = step.Text + (highlight == null ? "\nControl no visible con esta distribución." : "");
        PlaceCallout(viewport, highlight);
        PlacePointer(viewport, highlight);
        QueueRedraw();
    }

    private float FooterHeight => _repeatCheck.Visible ? NavHeight * 2 + 4 : NavHeight;

    // Medir la fuente que realmente usa cada Label, al ancho con el que va a
    // componerse. La reserva de scroll y el interlineado impiden perder la última
    // línea por diferencias entre la medición tipográfica y el layout del Control.
    private float ReadingHeight(float cardWidth)
    {
        float textWidth = Math.Max(20, cardWidth - 2 * CardPadding - Ui.ScrollBarThickness - 4);
        float LabelHeight(Label label)
        {
            var font = label.GetThemeFont("font");
            int fontSize = label.GetThemeFontSize("font_size");
            float line = Math.Max(1, font.GetHeight(fontSize));
            var extent = font.GetMultilineStringSize(label.Text, HorizontalAlignment.Left, textWidth, fontSize);
            float lines = Math.Max(1, MathF.Ceiling(extent.Y / line));
            return MathF.Ceiling(Math.Max(extent.Y, line) + lines * Math.Max(0, label.GetThemeConstant("line_spacing")) + 4);
        }
        float reading = LabelHeight(_title) + BodySpacing + LabelHeight(_description);
        if (_error.Visible) reading += BodySpacing + LabelHeight(_error);
        return BodyTop + reading + FooterGap + FooterHeight + CardPadding + 20;
    }

    private void PlaceCallout(Rect2 screen, Rect2? target)
    {
        const float gap = 10, minimumWidth = 250;
        var inner = screen.Grow(-gap);
        float idealWidth = Math.Min(inner.Size.X, Math.Clamp(screen.Size.X * .80f, 460, 680));
        float maxWidth = Math.Min(inner.Size.X, 760);
        float idealHeight = _repeatCheck.Visible ? 296 : 244;
        var spaces = new List<Rect2>();
        if (target is { } t)
        {
            spaces.Add(new(inner.Position, new(inner.Size.X, t.Position.Y - gap - inner.Position.Y)));
            spaces.Add(new(new(inner.Position.X, t.End.Y + gap), new(inner.Size.X, inner.End.Y - t.End.Y - gap)));
            spaces.Add(new(inner.Position, new(t.Position.X - gap - inner.Position.X, inner.Size.Y)));
            spaces.Add(new(new(t.End.X + gap, inner.Position.Y), new(inner.End.X - t.End.X - gap, inner.Size.Y)));
        }
        else spaces.Add(inner);
        Vector2 center = target?.GetCenter() ?? inner.GetCenter();
        Vector2 ClampTo(Vector2 position, Vector2 size, Rect2 area) =>
            new(Math.Clamp(position.X, area.Position.X, Math.Max(area.Position.X, area.End.X - size.X)),
                Math.Clamp(position.Y, area.Position.Y, Math.Max(area.Position.Y, area.End.Y - size.Y)));
        float Area(Rect2 rect) => rect.HasArea() ? rect.Size.X * rect.Size.Y : 0;
        float Covered(Rect2 rect) => target is { } marked ? Area(rect.Intersection(marked)) / Math.Max(1, Area(marked)) : 0;
        float Score(Rect2 rect) => Math.Min(rect.Size.X, idealWidth) * 2 + Math.Min(rect.Size.Y, idealHeight)
            - Math.Max(0, rect.Size.X - idealWidth) * .5f - rect.GetCenter().DistanceTo(center) * .04f;
        var heights = new Dictionary<float, float>();
        float Need(float width)
        {
            if (!heights.TryGetValue(width, out float value)) heights[width] = value = ReadingHeight(width);
            return value;
        }
        var clear = new List<Rect2>();
        var compact = new List<Rect2>();
        foreach (var space in spaces.Where(r => r.Size.X >= minimumWidth && r.Size.Y >= BodyTop + FooterGap + FooterHeight + CardPadding + 24))
        {
            foreach (float width in new[] { Math.Min(idealWidth, space.Size.X), Math.Min(maxWidth, space.Size.X) }.Distinct())
            {
                float needed = Need(width);
                var size = new Vector2(width, Math.Min(space.Size.Y, Math.Max(idealHeight, needed)));
                var rect = new Rect2(ClampTo(center - size / 2, size, space), size);
                if (size.Y >= needed) clear.Add(rect);
                else compact.Add(rect);
            }
        }
        Rect2 selected;
        if (clear.Count > 0)
            selected = clear.OrderByDescending(Score).First();
        else
        {
            // Si no cabe una explicación completa junto al control, conservar el
            // texto y buscar la menor oclusión posible. Se prueba también un
            // ancho más estrecho, que puede descubrir un objetivo central.
            var options = new List<Rect2>();
            foreach (float width in new[] { idealWidth, maxWidth, 600, 510, 440, 380, 320, 280, minimumWidth }
                .Select(w => Math.Min(w, inner.Size.X)).Distinct())
            {
                float height = Math.Min(inner.Size.Y, Math.Max(idealHeight, Need(width)));
                var size = new Vector2(width, height);
                var xs = new[] { inner.Position.X, inner.End.X - width, center.X - width / 2,
                    (target?.Position.X ?? center.X) - gap - width, (target?.End.X ?? center.X) + gap };
                var ys = new[] { inner.Position.Y, inner.End.Y - height, center.Y - height / 2,
                    (target?.Position.Y ?? center.Y) - gap - height, (target?.End.Y ?? center.Y) + gap };
                foreach (float x in xs) foreach (float y in ys)
                    options.Add(new(ClampTo(new(x, y), size, inner), size));
            }
            // Nunca tapar por completo el elemento si existe una alternativa.
            // Solo en superficies excepcionalmente pequeñas se usa el scroll.
            var readable = options.Where(r => r.Size.Y >= Need(r.Size.X) && Covered(r) < .98f).ToArray();
            selected = readable.Length > 0
                ? readable.OrderBy(Covered).ThenByDescending(Score).First()
                : compact.Count > 0 ? compact.OrderByDescending(Score).First()
                : options.OrderBy(Covered).ThenByDescending(Score).First();
        }
        _card.Position = selected.Position; _card.Size = selected.Size;
        float contentWidth = Math.Max(0, selected.Size.X - 2 * CardPadding);
        _counter.Position = new(CardPadding, 8); _counter.Size = new(contentWidth, 22);
        _footer.Size = new(contentWidth, FooterHeight);
        _footer.Position = new(CardPadding, selected.Size.Y - CardPadding - FooterHeight);
        _scroll.Position = new(CardPadding, BodyTop);
        _scroll.Size = new(contentWidth, Math.Max(1, _footer.Position.Y - BodyTop - FooterGap));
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
        foreach (float fx in new[] { .5f, .2f, .8f, .04f, .96f })
        foreach (float fy in new[] { .5f, .2f, .8f, .04f, .96f })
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
        if (_pointerTip == null || !IsVisibleInTree()) return;
        _tapTime = (_tapTime + (float)delta) % 1.4f;
        QueueRedraw();
    }

    private void DrawPointer()
    {
        if (_pointerTip is not { } tip) return;
        // Tocar, emitir una onda y levantar el dedo; nunca se sintetiza input.
        float phase = _tapTime / 1.4f;
        float lift = phase < .3f ? 1 - phase / .3f : phase < .48f ? 0 : Math.Min(1, (phase - .48f) / .30f);
        if (phase >= .23f && phase < .65f)
        {
            float pulse = (phase - .23f) / .42f;
            DrawArc(tip, (5 + 13 * pulse) * _pointerScale, 0, MathF.PI * 2, 40,
                new Color(1f, .84f, .32f, 1 - pulse), 2.8f, true);
        }
        var anchor = tip + new Vector2(0, lift * 7 * _pointerDirection.Y * _pointerScale);
        var points = HandOutline.Select(p => anchor + p * _pointerDirection * _pointerScale).ToArray();
        DrawColoredPolygon(points.Select(p => p + new Vector2(2, 3)).ToArray(), new Color(0, 0, 0, .45f));
        DrawColoredPolygon(points, new Color(.99f, .96f, .87f));
        DrawPolyline(points.Append(points[0]).ToArray(), new Color(.15f, .12f, .09f), 2.2f, true);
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
        DrawPointer();
    }

    private void Previous()
    {
        if (_step == 0) { Cancel(); return; }
        _step--; RenderStep();
    }

    private void Next()
    {
        if (_step < StepCount - 1) { _step++; RenderStep(); return; }
        if (_finish?.Invoke(_repeatCheck.ButtonPressed) != true)
        { _error.Text = "No se pudo guardar. Reintenta o sal de la guía."; _error.Show(); _dirty = true; }
    }

    internal void Cancel() => _cancel?.Invoke();
}
