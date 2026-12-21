using Arcana.Core;
using Godot;

namespace Arcana.Client;

/// <summary>Visita previa independiente de la simulación y de los datos de la partida.</summary>
public partial class SurvivalOverviewPanel : Control
{
    internal const int StepCount = 6;
    private static readonly string[] Titles = ["Tu pantalla de juego", "Los ocho elementos", "Combina y lanza",
        "El menú de Supervivencia", "Equipo e inventario", "Antes de entrar"];
    private Action? _cancel;
    private Func<bool, bool>? _finish;
    private Panel _panel = null!;
    private VBoxContainer _header = null!, _footer = null!;
    private ContentScrollContainer _scroll = null!;
    private VBoxContainer _body = null!;
    private Label _counter = null!;
    private Label _error = null!;
    private ProgressBar _progress = null!;
    private Button _next = null!;
    private CheckButton _repeatCheck = null!;
    private readonly List<(GridContainer Grid, int MaxColumns, float MinimumWidth)> _grids = [];
    private bool _resizePending;
    private bool _repeat, _startMatch;
    private int _step;
    internal int Step => _step;

    internal void Build(bool repeat, bool startMatch, Action cancel, Func<bool, bool> finish)
    {
        _repeat = repeat; _startMatch = startMatch; _cancel = cancel; _finish = finish;
        Name = "SurvivalOverview"; Theme = Ui.Theme(); MouseFilter = MouseFilterEnum.Stop;
        Ui.Full(this);
        var shade = new ColorRect { Color = Ui.ModalDim, MouseFilter = MouseFilterEnum.Stop };
        AddChild(shade); Ui.Full(shade);
        // El marco no debe heredar la altura mínima del contenido desplazable.
        // Cabecera y navegación son hermanos del scroll y se sitúan en el viewport.
        _panel = new Panel { Name = "OverviewFrame", MouseFilter = MouseFilterEnum.Stop, ClipContents = true };
        var frame = Ui.ModalPanel(); frame.BorderColor = Ui.Gold;
        _panel.AddThemeStyleboxOverride("panel", frame); AddChild(_panel);
        _header = new VBoxContainer { Name = "OverviewHeader", MouseFilter = MouseFilterEnum.Ignore };
        _header.AddThemeConstantOverride("separation", 6); _panel.AddChild(_header);
        var header = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        header.AddThemeConstantOverride("separation", 8); _header.AddChild(header);
        var title = new Label { Text = "GUÍA RÁPIDA · SUPERVIVENCIA", SizeFlagsHorizontal = SizeFlags.ExpandFill,
            ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, MouseFilter = MouseFilterEnum.Ignore };
        title.AddThemeFontSizeOverride("font_size", 19); title.AddThemeColorOverride("font_color", Ui.Gold); header.AddChild(title);
        _counter = new Label { MouseFilter = MouseFilterEnum.Ignore };
        _counter.AddThemeFontSizeOverride("font_size", 15); _counter.AddThemeColorOverride("font_color", Ui.Muted); header.AddChild(_counter);
        _progress = new ProgressBar { MinValue = 0, MaxValue = StepCount, ShowPercentage = false, CustomMinimumSize = new(0, 6),
            MouseFilter = MouseFilterEnum.Ignore };
        _progress.AddThemeStyleboxOverride("background", CompactStyle(new("263249"), 0));
        _progress.AddThemeStyleboxOverride("fill", CompactStyle(Ui.Gold, 0));
        _header.AddChild(_progress);
        _scroll = new ContentScrollContainer { Name = "OverviewScroll", ClipContents = true };
        Ui.VisibleVerticalScroll(_scroll); _panel.AddChild(_scroll);
        _body = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _body.AddThemeConstantOverride("separation", 8); _scroll.AddChild(_body);
        _footer = new VBoxContainer { Name = "OverviewFooter", MouseFilter = MouseFilterEnum.Ignore };
        _footer.AddThemeConstantOverride("separation", 6); _panel.AddChild(_footer);
        _error = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = MouseFilterEnum.Ignore };
        _error.AddThemeFontSizeOverride("font_size", 14); _error.AddThemeColorOverride("font_color", Ui.Red);
        _error.Hide(); _footer.AddChild(_error);
        _repeatCheck = new CheckButton { Text = "Mostrar antes de jugar Supervivencia", Name = "OverviewRepeat",
            ButtonPressed = _repeat, CustomMinimumSize = new(0, 44), SizeFlagsHorizontal = SizeFlags.ExpandFill,
            AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _repeatCheck.AddThemeFontSizeOverride("font_size", 16);
        _repeatCheck.Toggled += value => _repeat = value;
        _footer.AddChild(_repeatCheck);
        var footer = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        footer.AddThemeConstantOverride("separation", 8); _footer.AddChild(footer);
        Button NavigationButton(string text, Action action, bool primary, string name)
        {
            var button = ButtonFor(text, action, primary, name);
            button.AutowrapMode = TextServer.AutowrapMode.Off;
            button.ClipText = true;
            button.CustomMinimumSize = new(44, Ui.IsMobile ? 56 : 48);
            return button;
        }
        footer.AddChild(NavigationButton("Cerrar", Cancel, false, "OverviewCancel"));
        footer.AddChild(NavigationButton("Atrás", Previous, false, "OverviewBack"));
        footer.AddChild(_next = NavigationButton("Siguiente", Next, true, "OverviewNext"));
        _header.MinimumSizeChanged += QueueResizeGuide;
        _footer.MinimumSizeChanged += QueueResizeGuide;
        Resized += ResizeGuide; Render();
    }

    private static ElementTextLabel Text(string text, int size = 16, Color? color = null)
    {
        var label = Ui.Label(text, size, color); label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill; return label;
    }

    private static StyleBoxFlat CompactStyle(Color color, int margin, Color? border = null)
    {
        var style = Ui.Panel(color, 6, border);
        style.ContentMarginLeft = style.ContentMarginRight = margin;
        style.ContentMarginTop = style.ContentMarginBottom = margin;
        return style;
    }

    private static Button ButtonFor(string title, Action action, bool primary = false, string name = "")
    {
        var button = Ui.Button(title, action, primary);
        if (name.Length > 0) button.Name = name;
        button.CustomMinimumSize = new(0, 44); button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        button.AutowrapMode = TextServer.AutowrapMode.WordSmart; button.AddThemeFontSizeOverride("font_size", 16);
        foreach (var state in new[] { "normal", "hover", "pressed", "disabled" })
            if (button.GetThemeStylebox(state) is StyleBoxFlat old)
            {
                var style = (StyleBoxFlat)old.Duplicate(); style.ContentMarginLeft = style.ContentMarginRight = 8;
                style.ContentMarginTop = style.ContentMarginBottom = 5; button.AddThemeStyleboxOverride(state, style);
            }
        return button;
    }

    private void QueueResizeGuide()
    {
        if (_resizePending) return;
        _resizePending = true;
        Callable.From(() =>
        {
            _resizePending = false;
            if (IsVisibleInTree() && !IsQueuedForDeletion()) ResizeGuide();
        }).CallDeferred();
    }

    private void ResizeGuide()
    {
        if (_footer == null) return;
        float width = Math.Max(0, Math.Min(1080, Size.X - 20));
        float height = Math.Max(0, Size.Y - 16);
        _panel.Position = new((Size.X - width) / 2, 8);
        _panel.Size = new(width, height);

        const float side = 12, margin = 10, gap = 6;
        float innerWidth = Math.Max(0, width - side * 2);
        // Primero se fija el ancho; si un texto cambia de altura, MinimumSizeChanged
        // solicita otra pasada. Nunca se calcula el pie a partir del mínimo del cuerpo.
        _header.Position = new(side, margin);
        _header.Size = new(innerWidth, _header.GetCombinedMinimumSize().Y);
        _footer.Size = new(innerWidth, _footer.GetCombinedMinimumSize().Y);
        _footer.Position = new(side, Math.Max(margin, height - margin - _footer.Size.Y));
        float top = _header.Position.Y + _header.Size.Y + gap;
        _scroll.Position = new(side, top);
        _scroll.Size = new(innerWidth, Math.Max(0, _footer.Position.Y - gap - top));

        float contentWidth = Math.Max(0, innerWidth - Ui.ScrollBarThickness);
        foreach (var (grid, maxColumns, minimumWidth) in _grids)
            grid.Columns = ResponsiveLayout.Columns(contentWidth, minimumWidth, maxColumns, 8);
    }

    private GridContainer Grid(int maxColumns = 2, float minimumWidth = 250)
    {
        var grid = new GridContainer { Columns = 1, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 8); grid.AddThemeConstantOverride("v_separation", 7);
        _body.AddChild(grid); _grids.Add((grid, maxColumns, minimumWidth)); return grid;
    }

    private static VBoxContainer Card(Container parent, string title, string description, Color? color = null, Control? icon = null)
    {
        var card = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        card.AddThemeStyleboxOverride("panel", CompactStyle(new("142238"), 8, color ?? new Color("405372")));
        parent.AddChild(card);
        var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 9); card.AddChild(row);
        if (icon != null) row.AddChild(icon);
        var box = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        box.AddThemeConstantOverride("separation", 3); row.AddChild(box);
        box.AddChild(Text(title, 17, color ?? Ui.Gold));
        if (description.Length > 0) box.AddChild(Text(description, 15, Ui.Text));
        return box;
    }

    private void Render()
    {
        foreach (Node child in _body.GetChildren()) { _body.RemoveChild(child); child.QueueFree(); }
        _grids.Clear(); _error.Hide();
        _counter.Text = $"{_step + 1} / {StepCount}";
        _progress.Value = _step + 1;
        _body.AddChild(Text(Titles[_step], 23, Ui.Gold));
        _next.Text = NextTitle();
        _repeatCheck.Visible = _step == StepCount - 1;
        switch (_step)
        {
            case 0: Screen(); break;
            case 1: Elements(); break;
            case 2: Spells(); break;
            case 3: Menu(); break;
            case 4: Equipment(); break;
            case 5: ReadyToPlay(); break;
        }
        _scroll.ScrollVertical = 0;
        ResizeGuide();
        QueueResizeGuide();
        _next.GrabFocus();
    }

    private string NextTitle() => _step == StepCount - 1 ? (_startMatch ? "Jugar" : "Terminar") : "Siguiente";
    // Los controles reproducen el orden general del HUD, no una captura fija:
    // al tocar un punto se explica su función sin lanzar una partida.
    private void ScreenMap()
    {
        var map = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        map.AddThemeStyleboxOverride("panel", CompactStyle(new("0b1628"), 7, Ui.Blue));
        _body.AddChild(map);
        var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", 5); map.AddChild(col);
        var hint = Text("Toca una zona del esquema para identificarla.", 15, Ui.Blue);
        var upper = new HBoxContainer(); upper.AddThemeConstantOverride("separation", 5); col.AddChild(upper);
        void Point(HBoxContainer row, string label, string description, Color color)
        {
            var button = ButtonFor(label, () => { hint.Text = description; });
            button.AddThemeColorOverride("font_color", color); row.AddChild(button);
        }
        Point(upper, "Vida / escudo", "Barras de vida y escudo: revisa tu protección antes de atacar.", Ui.Health);
        Point(upper, "Dificultad", "El nivel de dificultad y los avisos indican el avance de las oleadas.", Ui.Gold);
        Point(upper, "Mapa", "El minimapa te ayuda a localizar tu posición y el entorno.", Ui.Blue);
        var middle = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; col.AddChild(middle);
        foreach (var e in Enum.GetValues<Element>())
            middle.AddChild(new ElementIcon { Value = e, CustomMinimumSize = new(25, 25) });
        var lower = new HBoxContainer(); lower.AddThemeConstantOverride("separation", 5); col.AddChild(lower);
        Point(lower, Ui.IsMobile ? "Mover" : "Clic izq.", "Desplázate y recoge el botín que encuentres.", Ui.Blue);
        Point(lower, "Menú", "Consulta las compras, el equipo, poderes y estadísticas.", Ui.Gold);
        Point(lower, Ui.IsMobile ? "Apuntar" : "Clic der.", "Apunta y lanza la mezcla que hayas preparado.", Ui.Blue);
        col.AddChild(hint);
    }

    private void Screen()
    {
        _body.AddChild(Text("Identifica los controles antes de combatir. Su posición se puede personalizar en el móvil.", 16, Ui.Muted));
        ScreenMap();
        var grid = Grid();
        Card(grid, "Vida · Escudo · Energía", "Vigila las barras. Vida indica cuánto puedes resistir; el escudo absorbe daño y la energía alimenta tus magias especiales.", Ui.Health);
        Card(grid, "Mapa y dificultad", "El minimapa muestra tu posición y alrededores. Vigila el nivel de dificultad y los avisos de enemigos especiales.", Ui.Blue);
        Card(grid, Ui.IsMobile ? "Joystick izquierdo" : "Movimiento · clic izquierdo", Ui.IsMobile ? "Arrástralo para moverte. Recoge oro, objetos y reliquias al pasar por ellos." : "Indica adónde moverte. Recoge oro, objetos y reliquias al pasar por ellos.");
        Card(grid, Ui.IsMobile ? "Joystick derecho" : "Lanzar · clic derecho", Ui.IsMobile ? "Apunta y mantén para lanzar. Suelta para detener el canal o disparar una roca cargada." : "Mantén para lanzar o cargar una roca. Suelta para detener el canal o disparar.");
        Card(grid, "Elementos · carga del hechizo", "Prepara hasta tres elementos; los iconos elegidos indican la mezcla que vas a lanzar.");
        Card(grid, "Menú · Tabla · Ayuda", "Abre las compras y el equipo, consulta la clasificación o vuelve a consultar los controles.");
    }

    private void Elements()
    {
        _body.AddChild(Text("Los colores y símbolos son los mismos que verás en combate. Puedes repetir elementos hasta tener tres cargas.", 16, Ui.Muted));
        string[] roles = ["Moja al enemigo y prepara la congelación.", "Cura a tu mago o a un aliado.", "Protección personal y barreras; depende de la mezcla.",
            "Enfría y congela objetivos mojados.", "Descargas eléctricas; evita lanzarlo si estás mojado.", "Haz de energía recto; atraviesa aliados en Supervivencia.",
            "Rocas: mantén para cargar y suelta para disparar.", "Quema a enemigos; sobre ti, sirve para secarte."];
        var grid = Grid();
        foreach (var e in Enum.GetValues<Element>())
        {
            var icon = new ElementIcon { Value = e, CustomMinimumSize = new(38, 38), SizeFlagsVertical = SizeFlags.ShrinkCenter };
            Card(grid, Ui.ElementName(e) + (Ui.IsMobile ? "" : " · " + Ui.ElementKey(e)), roles[(int)e], Ui.ElementColor(e), icon);
        }
    }

    private void Spells()
    {
        var grid = Grid();
        Card(grid, "Frontal", Ui.IsMobile ? "Apunta con el joystick derecho." : "Apunta y mantén clic derecho.");
        Card(grid, "Sobre mí", Ui.IsMobile ? "Toca Sobre mí para curarte, protegerte o secarte." : "Botón central para aplicarte la mezcla.");
        Card(grid, "En área", Ui.IsMobile ? "Toca En área: el pulso ocurre alrededor de ti." : "Mayús + clic derecho: pulso alrededor de ti.");
        Card(grid, "Hechizos automáticos", Ui.IsMobile ? "Menú → Hechizos automáticos: Defensa prepara protección o cura; Ataque prepara daño. También puedes combinar a mano." : "Selecciona QWER / ASDF; Retroceso limpia la mezcla.");
        _body.AddChild(Text("Prueba una mezcla sin gastar nada", 18, Ui.Gold));
        var book = new SpellBook { Name = "OverviewSpellBook", ShowPreview = true };
        _body.AddChild(book); book.SelectCombination("WW", CastMode.Self);
    }

    private void Menu()
    {
        _body.AddChild(Text("Compra y consulta mejoras con el oro de esta partida. En solitario, los menús de Supervivencia pausan la simulación; con otros humanos, la partida continúa.", 16, Ui.Muted));
        var grid = Grid();
        Card(grid, "Partida", "Consulta el botín y los enemigos descubiertos. Tienes dos vidas.");
        Card(grid, "Equipo", "Compra piezas, abre Inventario y compara los atributos de lo que llevas.");
        Card(grid, "Poderes", "Compra auras y habilidades pasivas; se activan según su efecto. Las auras afectan a la zona que te rodea.", Ui.Blue);
        Card(grid, "Cuatro magias especiales", "Celeridad: velocidad. Traslación: desplazamiento. Meteoro: daño. Reanimación: recupera a un aliado cuando es posible.");
        Card(grid, "Reliquias · Guía", "Recoge reliquias y consulta sus efectos. La guía recuerda reglas y objetivos.");
        Card(grid, "Estadísticas · Bots aliados", "Consulta tu daño y premios; revisa las opciones de tus aliados controlados por IA.");
    }

    private void Equipment()
    {
        _body.AddChild(Text("Menú → Equipo → Inventario. Toca una ranura para comparar piezas, equipar o mejorar. La estrella protege los favoritos.", 16, Ui.Muted));
        var slots = Grid(3, 145);
        foreach (var (slot, title) in new[] { (EquipmentSlot.Hat, "Gorro"), (EquipmentSlot.Chest, "Pecho"), (EquipmentSlot.Weapon, "Arma"),
            (EquipmentSlot.GoldRing, "Anillo de oro"), (EquipmentSlot.Boots, "Botas"), (EquipmentSlot.MagicRing, "Anillo mágico") })
            Card(slots, title, "", Ui.Gold, EquipmentIcons.View(EquipmentIcons.Slot(slot), 30));
        _body.AddChild(Text("Equipo automático · ejemplo", 18, Ui.Gold));
        var example = Grid();
        var selector = Card(example, "Elemento principal", "Selecciona qué quieres potenciar. Este ejemplo no cambia tu equipo.");
        var choices = new HBoxContainer(); choices.AddThemeConstantOverride("separation", 4); selector.AddChild(choices);
        var chosen = Text("Fuego · daño elemental", 15, Ui.ElementColor(Element.Fire));
        foreach (var e in new[] { Element.Fire, Element.Life, Element.Shield })
        {
            var item = e;
            var button = ButtonFor(Ui.ElementName(e), () =>
            {
                chosen.Text = Ui.ElementName(item) + (item == Element.Life ? " · curación" : item == Element.Shield ? " · absorción" : " · daño elemental");
                chosen.AddThemeColorOverride("font_color", Ui.ElementColor(item));
            });
            choices.AddChild(button);
        }
        selector.AddChild(chosen);
        Card(example, "Prioridades Míticas", "En Equipo automático elige afijos distintos, del más importante al menos importante. Aplicar y activar compara todas las ranuras.");
        _body.AddChild(Text("Las piezas equipadas manualmente se respetan. Los Míticos, favoritos y piezas protegidas no se venden automáticamente.", 15, Ui.Gold));
    }

    private void ReadyToPlay()
    {
        var grid = Grid();
        Card(grid, "Mantente en movimiento", "Tienes dos vidas. Los portales del mismo color están conectados; vigila las oleadas y los colosos.");
        Card(grid, "Adapta tu magia", "Usa Vida y Escudo para resistir, mezcla elementos y compra habilidades con el oro de partida.");
        Card(grid, "Ajustes", Ui.IsMobile ? "En Ajustes puedes configurar los controles táctiles; en Menú activa o desactiva Hechizos automáticos." : "En Ajustes puedes configurar tus preferencias; consulta Ayuda para recordar las teclas.");
        Card(grid, "Repasar cuando quieras", "Abre Ayuda o Ajustes para volver a la guía. Si marcas la casilla de abajo, se abrirá antes de cada nueva entrada a Supervivencia.");
        _body.AddChild(Text(_startMatch ? "Al pulsar Jugar se iniciará la partida que has seleccionado. Hasta ese momento no se modifica ninguna partida." : "Al pulsar Terminar volverás a la pantalla anterior.", 15, Ui.Gold));
    }

    private void Previous()
    {
        if (_step == 0) { Cancel(); return; }
        _step--; Render();
    }

    private void Next()
    {
        // El scroll es opcional: avanzar nunca depende de haber llegado al final.
        if (_step < StepCount - 1) { _step++; Render(); return; }
        if (_finish?.Invoke(_repeat) != true)
        {
            _error.Text = "No se pudo guardar. Reintenta o cierra la guía.";
            _error.Show(); QueueResizeGuide();
        }
    }

    internal void Cancel() => _cancel?.Invoke();
}
