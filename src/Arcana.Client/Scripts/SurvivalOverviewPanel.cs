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
    private Rect2? _highlight;
    private bool _startMatch, _dirty = true;
    private int _step;
    internal int Step => _step;
    internal int StepCount => _steps.Count;
    internal Rect2? Highlight => _highlight;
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
        _counter.AddThemeFontSizeOverride("font_size", 13); _counter.AddThemeColorOverride("font_color", Ui.Muted); _card.AddChild(_counter);
        _scroll = new ContentScrollContainer { Name = "OverviewScroll", ClipContents = true,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        Ui.VisibleVerticalScroll(_scroll); _card.AddChild(_scroll);
        var body = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", 3); _scroll.AddChild(body);
        _title = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _title.AddThemeFontSizeOverride("font_size", 20); _title.AddThemeColorOverride("font_color", Ui.Gold); body.AddChild(_title);
        _description = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _description.AddThemeFontSizeOverride("font_size", 16); _description.AddThemeColorOverride("font_color", Ui.Text); body.AddChild(_description);
        _error = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, Visible = false };
        _error.AddThemeFontSizeOverride("font_size", 15); _error.AddThemeColorOverride("font_color", Ui.Red); body.AddChild(_error);
        _footer = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        _footer.AddThemeConstantOverride("separation", 4); _card.AddChild(_footer);
        _repeatCheck = new CheckButton { Text = "Repetir antes de jugar", Name = "OverviewRepeat", ButtonPressed = repeat,
            CustomMinimumSize = new(0, 44), SizeFlagsHorizontal = SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _repeatCheck.AddThemeFontSizeOverride("font_size", 15); _footer.AddChild(_repeatCheck);
        var navigation = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        navigation.AddThemeConstantOverride("separation", 4); _footer.AddChild(navigation);
        Button Nav(string text, string name, Action action, bool primary = false)
        {
            var button = Ui.Button(text, action, primary); button.Name = name;
            button.CustomMinimumSize = new(44, 44); button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            button.ClipText = true; button.AddThemeFontSizeOverride("font_size", 15);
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
        _scroll.ScrollVertical = 0; _dirty = true;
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
        QueueRedraw();
    }

    private void PlaceCallout(Rect2 screen, Rect2? target)
    {
        // Buscar espacio arriba, debajo o a los lados del control, con margen.
        // Si un control ocupa casi toda la pantalla, se reduce primero la tarjeta.
        const float gap = 9, minimumWidth = 250, minimumHeight = 142;
        var inner = screen.Grow(-gap);
        float idealHeight = _repeatCheck.Visible ? 234 : 184;
        float requiredHeight = minimumHeight + (_repeatCheck.Visible ? 48 : 0);
        var spaces = new List<Rect2>();
        if (target is { } t)
        {
            spaces.Add(new(inner.Position, new(inner.Size.X, t.Position.Y - gap - inner.Position.Y)));
            spaces.Add(new(new(inner.Position.X, t.End.Y + gap), new(inner.Size.X, inner.End.Y - t.End.Y - gap)));
            spaces.Add(new(inner.Position, new(t.Position.X - gap - inner.Position.X, inner.Size.Y)));
            spaces.Add(new(new(t.End.X + gap, inner.Position.Y), new(inner.End.X - t.End.X - gap, inner.Size.Y)));
        }
        else spaces.Add(inner);
        var free = spaces.Where(r => r.Size.X >= minimumWidth && r.Size.Y >= requiredHeight)
            .Select(r => (Area: r, Fit: new Vector2(Math.Min(420, r.Size.X), Math.Min(idealHeight, r.Size.Y))))
            .OrderByDescending(r => r.Fit.X * r.Fit.Y).FirstOrDefault();
        Vector2 size, pos;
        if (free.Fit.X > 0)
        {
            size = free.Fit;
            var center = target?.GetCenter() ?? inner.GetCenter();
            pos = new(Math.Clamp(center.X - size.X / 2, free.Area.Position.X, Math.Max(free.Area.Position.X, free.Area.End.X - size.X)),
                Math.Clamp(center.Y - size.Y / 2, free.Area.Position.Y, Math.Max(free.Area.Position.Y, free.Area.End.Y - size.Y)));
        }
        else
        {
            // Pantalla excepcionalmente estrecha o un objetivo grande: mantener
            // la navegación visible y minimizar el área cubierta del control.
            size = new(Math.Min(350, inner.Size.X), Math.Min(idealHeight, inner.Size.Y));
            var candidates = new[] { inner.Position, new Vector2(inner.End.X - size.X, inner.Position.Y),
                new Vector2(inner.Position.X, inner.End.Y - size.Y), inner.End - size };
            float Covered(Vector2 p)
            {
                if (target == null) return 0;
                var intersection = new Rect2(p, size).Intersection(target.Value);
                return intersection.Size.X * intersection.Size.Y;
            }
            pos = candidates.OrderBy(Covered).First();
        }
        _card.Position = pos; _card.Size = size;
        const float pad = 10;
        float width = Math.Max(0, size.X - 2 * pad);
        _counter.Position = new(pad, 6); _counter.Size = new(width, 20);
        _footer.Size = new(width, _repeatCheck.Visible ? 92 : 44);
        _footer.Position = new(pad, size.Y - pad - _footer.Size.Y);
        _scroll.Position = new(pad, 29);
        _scroll.Size = new(width, Math.Max(1, _footer.Position.Y - _scroll.Position.Y - 4));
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
        _step--; RenderStep();
    }

    private void Next()
    {
        if (_step < StepCount - 1) { _step++; RenderStep(); return; }
        if (_finish?.Invoke(_repeatCheck.ButtonPressed) != true)
        { _error.Text = "No se pudo guardar. Reintenta o sal de la guía."; _error.Show(); }
    }

    internal void Cancel() => _cancel?.Invoke();
}
