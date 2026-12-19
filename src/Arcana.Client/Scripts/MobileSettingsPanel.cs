using Arcana.Core;
using Godot;

namespace Arcana.Client;

/// <summary>Ajustes locales con edición directa del HUD, sin enviar entradas al juego.</summary>
public partial class MobileSettingsPanel : Control
{
    private TouchSettings _settings = new();
    private TouchSettings _beforeEdit = new();
    private Control _form = null!, _editorBar = null!;
    private VBoxContainer _sliders = null!;
    private ElementTextLabel _status = null!;
    private MobileControls _preview = null!;
    private Hud _editorHud = null!;
    private SurvivalEquipmentHud _editorEquipment = null!;
    private ElementTextLabel _selectionName = null!;
    private HSlider _selectionSize = null!;
    private OptionButton _elementPicker = null!;
    private CheckBox _hideElement = null!;
    private Button _toggleTools = null!;
    private bool _toolsRequested, _toolsOnly;
    private Control? _lastTools;
    private ScreenRect[] _lastObstacles = [];
    private Vector2 _toolsScreen, _toolsSize;
    private string[] _pickerKeys = [];
    private Action<List<TouchHudArea>>? _modeAreas;
    private readonly List<TouchHudArea> _areas = [];
    private readonly List<Control> _modePreviews = [];
    public event Action<TouchSettings>? Saved;
    public event Action? Canceled;
    internal TouchSettings Configuration => _preview.Visible ? _preview.Settings : _settings;

    internal void Build(TouchSettings settings, WorldSnapshot? state = null, int playerId = 0, Action<List<TouchHudArea>>? modeAreas = null,
        Main? menuOwner = null, bool automaticSpells = false)
    {
        Name = "MobileSettings"; Theme = Ui.Theme(); Ui.Full(this); MouseFilter = MouseFilterEnum.Stop;
        _settings = settings.Normalize();
        var backdrop = new ColorRect { Color = new Color("081424") }; AddChild(backdrop); Ui.Full(backdrop);
        _modeAreas = modeAreas;
        _editorHud = new Hud { MobileLayout = true, Visible = false }; AddChild(_editorHud); _editorHud.Build();
        if (state == null)
        {
            var sample = new GameWorld(new WorldOptions { Mode = GameMode.Arena });
            playerId = sample.AddPlayer("Vista de controles", 0)!.Id; state = sample.Snapshot();
        }
        _editorHud.Update(state, playerId, "Vista de controles", 0);
        _editorHud.RewardNotice("Objeto conseguido");
        _preview = new MobileControls { EditorMode = true, Visible = false }; AddChild(_preview); _preview.Configure(_settings);
        _preview.ConfigureSpellShortcuts(new() { Enabled = automaticSpells });
        _editorEquipment = new SurvivalEquipmentHud { Visible = false }; AddChild(_editorEquipment);
        _editorEquipment.Build(); _editorEquipment.Update(state.Defense?.Defenders.FirstOrDefault(p => p.PlayerId == playerId));
        MoveChild(_editorEquipment, _preview.GetIndex()); _preview.SetEquipmentHud(_editorEquipment);
        _form = new Control(); AddChild(_form); Ui.Full(_form);
        var margin = new MarginContainer(); _form.AddChild(margin); Ui.Full(margin);
        foreach (string side in new[] { "left", "right", "top", "bottom" }) margin.AddThemeConstantOverride("margin_" + side, 16);
        var panel = new PanelContainer(); margin.AddChild(panel);
        var frame = new VBoxContainer(); panel.AddChild(frame);
        var header = new HBoxContainer(); frame.AddChild(header);
        var title = Ui.TextBlock("CONTROLES TÁCTILES", 22, Ui.Gold);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill; header.AddChild(title);
        header.AddChild(Ui.ExitButton("Cancelar", () => Canceled?.Invoke(), "TouchSettingsCancel"));
        var scroll = new ContentScrollContainer { Name = "TouchSettingsScroll", SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        frame.AddChild(scroll); Ui.VisibleVerticalScroll(scroll);
        var box = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        box.AddThemeConstantOverride("separation", 8); scroll.AddChild(box);
        var help = Ui.Label("Ajusta los controles y el HUD. Si no hay espacio para mover un botón, reduce su tamaño individual o el tamaño general. Recupera los elementos ocultos desde la lista.", 16, Ui.Muted);
        help.AutowrapMode = TextServer.AutowrapMode.WordSmart; box.AddChild(help);
        _sliders = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; _sliders.AddThemeConstantOverride("separation", 8); box.AddChild(_sliders);
        BuildFields();
        var edit = Ui.Button("Editar posición y tamaño", StartEditing); edit.Name = "TouchEditPositions"; box.AddChild(edit);
        _status = Ui.Label("", 15, Ui.Gold); _status.AutowrapMode = TextServer.AutowrapMode.WordSmart; box.AddChild(_status);
        var footer = new HBoxContainer(); box.AddChild(footer);
        foreach (var button in new[] { Ui.Button("Restablecer", () => { _settings = new(); BuildFields(); }),
            Ui.Button("Guardar", Save, true) })
        { button.SizeFlagsHorizontal = SizeFlags.ExpandFill; button.CustomMinimumSize = new(0, 48); footer.AddChild(button); }
        if (menuOwner != null) ArcanaMenuChrome.Attach(_form, margin, menuOwner, "Controles táctiles", 3,
            page => { Canceled?.Invoke(); menuOwner.NavigateOptionAMenu(page); });
        var bar = new PanelContainer { Name = "TouchEditorToolbar", Position = new(12, 12), Size = new(550, 100), Visible = false }; _editorBar = bar; AddChild(bar);
        bar.MinimumSizeChanged += () => Callable.From(FitEditorToolbar).CallDeferred();
        var tools = new VBoxContainer(); bar.AddChild(tools);
        _toggleTools = Ui.Button("Ajustes", () => { _toolsRequested = true; _editorBar.Show(); });
        _toggleTools.Name = "TouchEditorToggle"; _toggleTools.Position = new(8, 8); _toggleTools.Size = new(90, 44);
        _toggleTools.Visible = false; AddChild(_toggleTools);
        _elementPicker = new OptionButton { Name = "TouchElementPicker", FitToLongestItem = false,
            SizeFlagsHorizontal = SizeFlags.ExpandFill, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            CustomMinimumSize = new(0, 36) }; tools.AddChild(_elementPicker);
        _elementPicker.ItemSelected += index => { if (index >= 0 && index < _pickerKeys.Length) _preview.SelectEditorControl(_pickerKeys[index]); };
        _hideElement = new CheckBox { Name = "TouchHideSelected", Text = "Ocultar en partida", Disabled = true }; tools.AddChild(_hideElement);
        _hideElement.Toggled += hidden => _preview.SetSelectedHidden(hidden);
        var instruction = Ui.Label("Arrastra para alinear los centros. Cambia el tamaño con la esquina o la barra.", 14, Ui.Gold);
        instruction.AutowrapMode = TextServer.AutowrapMode.WordSmart; tools.AddChild(instruction);
        _selectionName = Ui.Label("Selecciona un elemento", 14, Ui.Muted);
        _selectionName.CustomMinimumSize = new(0, 36); _selectionName.ClipText = true;
        _selectionName.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; tools.AddChild(_selectionName);
        _selectionSize = new HSlider { Name = "TouchSelectedSize", MinValue = TouchSettings.MinimumControlScale,
            MaxValue = TouchSettings.MaximumControlScale, Step = .01, Value = 1, Editable = false, CustomMinimumSize = new(0, 32) };
        tools.AddChild(_selectionSize);
        _preview.EditorSelectionChanged += (name, scale) =>
        {
            _selectionName.Text = name.Length == 0 ? "Selecciona un elemento" : name + $" · {scale * 100:0} %";
            _selectionSize.Editable = name.Length > 0; _selectionSize.SetValueNoSignal(scale);
            _hideElement.Disabled = name.Length == 0; _hideElement.SetPressedNoSignal(_preview.Settings.Hidden(_preview.SelectedEditorControl));
            int selected = Array.IndexOf(_pickerKeys, _preview.SelectedEditorControl); if (selected >= 0) _elementPicker.Select(selected);
        };
        _selectionSize.ValueChanged += value =>
        {
            if (_preview.ResizeSelectedControl((float)value)) return;
            _selectionSize.SetValueNoSignal(_preview.SelectedEditorScale);
            _selectionName.Text = _preview.EditorControlName(_preview.SelectedEditorControl) + " · No cabe sin solapar otros controles";
        };
        var actions = new HBoxContainer(); tools.AddChild(actions);
        var done = Ui.Button("Listo", FinishEditing); done.Name = "TouchEditorDone"; actions.AddChild(done);
        actions.AddChild(Ui.Button("Deshacer cambios", () => { _settings = _beforeEdit; FinishEditing(false); }));
        var fold = Ui.Button("Plegar herramientas", () => { _toolsRequested = false; _editorBar.Hide(); }); fold.Name = "TouchEditorFold"; tools.AddChild(fold);
        foreach (var button in actions.GetChildren().OfType<Button>())
        {
            button.CustomMinimumSize = new(0, 44); button.AddThemeFontSizeOverride("font_size", 16);
            foreach (string stateName in new[] { "normal", "hover", "pressed" })
            {
                var style = Ui.Panel(new("19283d"), 8);
                style.ContentMarginLeft = style.ContentMarginRight = 8;
                style.ContentMarginTop = style.ContentMarginBottom = 8;
                button.AddThemeStyleboxOverride(stateName, style);
            }
        }
        _preview.PointerBlocked = point => _toolsOnly || _editorBar.Visible && _editorBar.GetGlobalRect().HasPoint(point) ||
            _toggleTools.Visible && _toggleTools.GetGlobalRect().HasPoint(point);
    }
    private void BuildFields()
    {
        foreach (var child in _sliders.GetChildren()) { _sliders.RemoveChild(child); child.QueueFree(); }
        void Slider(string name, string title, double min, double max, double value, Action<float> set)
        {
            var label = Ui.Label(title + $" · {value:0.00}", 17); _sliders.AddChild(label);
            var slider = new HSlider { Name = name, MinValue = min, MaxValue = max, Step = .01, Value = value, CustomMinimumSize = new(0, 40) };
            slider.ValueChanged += next => { label.Text = title + $" · {next:0.00}"; set((float)next); }; _sliders.AddChild(slider);
        }
        Slider("TouchSize", "Tamaño general", .75, 1.3, _settings.Size, v => _settings = _settings with { Size = v, LayoutScale = 1 });
        Slider("TouchSpacing", "Separación entre botones", .8, 1.25, _settings.Spacing, v => _settings = _settings with { Spacing = v, Positions = new(), LayoutScale = 1 });
        Slider("TouchDeadZone", "Zona muerta del joystick", .05, .35, _settings.DeadZone, v => _settings = _settings with { DeadZone = v });
        Slider("TouchSensitivity", "Sensibilidad del alcance de traslación y meteoro", .6, 1.8, _settings.Sensitivity, v => _settings = _settings with { Sensitivity = v });
        var handed = new CheckBox { Name = "TouchLeftHanded", Text = "Modo zurdo · movimiento a la derecha", ButtonPressed = _settings.LeftHanded, CustomMinimumSize = new(0, 46) };
        handed.Toggled += left => _settings = _settings with { LeftHanded = left, Positions = new(), LayoutScale = 1 }; _sliders.AddChild(handed);
        var note = Ui.Label("Cambiar separación o modo zurdo restablece las posiciones personalizadas. Agua, hielo y rocas mantienen su marcador a distancia fija.", 14, Ui.Muted);
        note.AutowrapMode = TextServer.AutowrapMode.WordSmart; _sliders.AddChild(note);
    }
    private void StartEditing()
    {
        _toolsRequested = _toolsOnly = false; _lastTools = null;
        _beforeEdit = _settings.Normalize(); _preview.Configure(_settings);
        float s = Math.Min(1, GetViewport().GetVisibleRect().Size.Y / 720f);
        _editorBar.Scale = Vector2.One * s; _editorBar.Size = new(310, 100);
        _editorBar.Position = new(22 * s, 18 * s);
        _form.Hide(); _editorHud.Show(); _editorEquipment.Show(); _preview.Show(); _editorBar.Show();
        _toggleTools.Hide(); _toggleTools.Scale = Vector2.One * s;
        UpdateEditorLayout();
    }
    private void FinishEditing() => FinishEditing(true);
    private void FitEditorToolbar()
    {
        if (!IsInsideTree() || !_editorBar.Visible) return;
        var minimum = _editorBar.GetCombinedMinimumSize();
        _editorBar.Size = new(310, minimum.Y);
        float s = Math.Min(1, Size.Y / 720f);
        _editorBar.Scale = Vector2.One * Math.Min(s, 310 * s / Math.Max(310, minimum.X));
    }
    private void FinishEditing(bool apply)
    {
        if (apply) _settings = _preview.Settings.Normalize();
        _preview.Hide(); _editorHud.Hide(); _editorEquipment.Hide(); _editorBar.Hide(); _form.Show();
        _toggleTools.Hide();
        foreach (var preview in _modePreviews) preview.Hide();
    }
    public override void _Process(double delta)
    {
        if (!_preview.Visible) return;
        UpdateEditorLayout();
        _editorBar.Modulate = _preview.Dragging ? Colors.Transparent : Colors.White;
        if (!_preview.Dragging)
        {
            bool fits = _editorBar.Visible && PlaceTools(_editorBar);
            if (!fits && !_toolsRequested) _editorBar.Hide();
            _toolsOnly = _editorBar.Visible && !fits;
            if (_toolsOnly) _editorBar.Position = (Size - _editorBar.Size * _editorBar.Scale) / 2;
            if (!_editorBar.Visible) PlaceTools(_toggleTools);
        }
        _toggleTools.Visible = !_editorBar.Visible && !_preview.Dragging;
        // En pantallas sin hueco para la barra, abrir Ajustes en su propia vista.
        var tint = _toolsOnly ? Colors.Transparent : Colors.White;
        _preview.Modulate = _editorHud.Modulate = _editorEquipment.Modulate = tint;
        foreach (var panel in _modePreviews)
            panel.Modulate = new Color(tint, _toolsOnly ? 0 : panel.Modulate.A);
    }

    private bool _toolsFit;
    private bool PlaceTools(Control tools)
    {
        var occupied = _preview.LayoutRectangles.Values.Select(TouchHudLayout.Rect).ToList();
        occupied.AddRange(_preview.HudAreas.Select(a => TouchHudLayout.Rect(a.Bounds)));
        if (_preview.MapRectangle is { } map) occupied.Add(TouchHudLayout.Rect(map));
        var size = tools.Size * tools.Scale;
        if (_lastTools == tools && _toolsScreen == Size && _toolsSize == size && occupied.SequenceEqual(_lastObstacles))
            return _toolsFit;
        _lastTools = tools; _toolsScreen = Size; _toolsSize = size; _lastObstacles = occupied.ToArray();
        var viewport = new ScreenRect(0, 0, Size.X, Size.Y);
        var wanted = TouchHudLayout.Rect(new Rect2(tools.Position, size));
        _toolsFit = ScreenPlacement.TryPlace(wanted, viewport, occupied, out var safe);
        if (_toolsFit) tools.Position = new(safe.X, safe.Y);
        return _toolsFit;
    }

    private void UpdateEditorLayout()
    {
        _areas.Clear(); _modeAreas?.Invoke(_areas);
        int index = 0;
        foreach (var area in _areas.ToArray())
        {
            if (index == _modePreviews.Count)
            {
                var panel = new Panel { MouseFilter = MouseFilterEnum.Ignore, ClipContents = true }; AddChild(panel); MoveChild(panel, _preview.GetIndex());
                panel.AddThemeStyleboxOverride("panel", Ui.Panel());
                var label = Ui.Label("", 13, Ui.Muted); label.HorizontalAlignment = HorizontalAlignment.Center;
                label.VerticalAlignment = VerticalAlignment.Center;
                label.AutowrapMode = TextServer.AutowrapMode.WordSmart; panel.AddChild(label); Ui.Full(label); _modePreviews.Add(panel);
            }
            var placeholder = _modePreviews[index++]; placeholder.Show(); placeholder.Scale = Vector2.One;
            placeholder.Position = area.Bounds.Position; placeholder.Size = area.Bounds.Size;
            _areas[index - 1] = area with { Widget = placeholder };
            var text = (ElementTextLabel)placeholder.GetChild(0);
            text.Text = area.Name;
            text.AddThemeFontSizeOverride("font_size", Math.Max(10, (int)(16 * Math.Min(1, Size.Y / 720f))));
        }
        TouchHudLayout.Apply(_preview, _editorHud, _areas);
        var keys = _preview.EditableKeys.ToArray();
        if (!_pickerKeys.SequenceEqual(keys))
        {
            _pickerKeys = keys; _elementPicker.Clear();
            foreach (var key in keys) _elementPicker.AddItem(_preview.EditorControlName(key));
        }
    }
    private void Save()
    {
        _settings = _settings.Normalize();
        if (!DevicePreferences.Write("touch-controls", _settings)) { _status.Text = "No se pudieron guardar los controles. Vuelve a intentarlo."; return; }
        Saved?.Invoke(_settings);
    }
    public void HandleBack() { if (_preview.Visible) FinishEditing(); else Canceled?.Invoke(); }
}
