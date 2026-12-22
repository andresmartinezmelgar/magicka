using Arcana.Core;
using Godot;

namespace Arcana.Client;

public sealed class SurvivalOverviewPreferences
{
    public int CompletedRevision { get; set; }
    public int DismissedRevision { get; set; }
    public bool RepeatBeforeMatch { get; set; }
}

public partial class Main
{
    private const int SurvivalOverviewRevision = 3;
    private const string SurvivalOverviewFile = "survival-overview";
    private SurvivalOverviewPreferences? _overviewPreferences;
    private SurvivalOverviewPanel? _overview;
    private CanvasLayer? _overviewLayer;
    private SurvivalOverviewPreview? _overviewPreview;
    private bool _overviewUiVisible, _overviewAudio;
    private Control? _overviewPreviousFocus;
    private event Action? OverviewPreferencesChanged;
    private bool OverviewVerification => OS.GetCmdlineUserArgs().Contains("--survival-overview-smoke");
    internal bool SurvivalOverviewOpen => GodotObject.IsInstanceValid(_overview);
    private SurvivalOverviewPreferences OverviewPreferences => _overviewPreferences ??=
        (AvailabilityVerification ? new() : DevicePreferences.Read<SurvivalOverviewPreferences>(SurvivalOverviewFile) ?? new());

    // Se llama ANTES de iniciar una simulación, restaurar un guardado o contactar con una sala.
    // Salir omite la visita, pero no cancela la partida seleccionada.
    internal bool RequireSurvivalOverview(GameMode mode, Action start)
    {
        if (mode != GameMode.Defense || (AvailabilityVerification && !OverviewVerification)) return false;
        if (SurvivalOverviewOpen) return true;
        var preferences = OverviewPreferences;
        if (Math.Max(preferences.CompletedRevision, preferences.DismissedRevision) >= SurvivalOverviewRevision && !preferences.RepeatBeforeMatch) return false;
        ShowSurvivalOverview(start);
        return true;
    }

    internal void OpenSurvivalOverview()
    {
        if (_playing || Loading || _reconnecting || TutorialActive || SurvivalOverviewOpen) return;
        ShowSurvivalOverview(null);
    }

    private bool SaveOverviewPreferences(int completion, bool repeat, int? dismissed = null)
    {
        var next = new SurvivalOverviewPreferences { CompletedRevision = completion, RepeatBeforeMatch = repeat,
            DismissedRevision = dismissed ?? OverviewPreferences.DismissedRevision };
        if (!AvailabilityVerification && !DevicePreferences.Write(SurvivalOverviewFile, next)) return false;
        _overviewPreferences = next;
        OverviewPreferencesChanged?.Invoke();
        return true;
    }

    private void ShowSurvivalOverview(Action? start)
    {
        if (SurvivalOverviewOpen) return;
        // ZIndex cambia el dibujo, no la prioridad del input GUI. Una capa real
        // mantiene el modal por encima de los menús, tanto al dibujar como al pulsar.
        _overviewPreviousFocus = GetViewport().GuiGetFocusOwner();
        _overviewLayer = new CanvasLayer { Name = "SurvivalOverviewLayer", Layer = 2 };
        AddChild(_overviewLayer);
        _overviewUiVisible = _ui.Visible; _ui.Hide();
        _overviewAudio = _renderer.AudioEnabled; _renderer.AudioEnabled = false;
        try
        {
            _renderer.Clear();
            var preview = new SurvivalOverviewPreview(); _overviewPreview = preview; _overviewLayer.AddChild(preview);
            preview.Build(this, LocalTouchSettings, CurrentSpellShortcuts);
            var panel = new SurvivalOverviewPanel { ZIndex = 100 }; _overview = panel; _overviewLayer.AddChild(panel);
            panel.Build(preview, OverviewPreferences.RepeatBeforeMatch, start != null, () =>
            {
                if (_overview != panel) return;
                if (start != null) SaveOverviewPreferences(OverviewPreferences.CompletedRevision,
                    OverviewPreferences.RepeatBeforeMatch, SurvivalOverviewRevision);
                CloseSurvivalOverview(); start?.Invoke();
            }, repeat =>
            {
                if (_overview != panel) return false;
                if (!SaveOverviewPreferences(SurvivalOverviewRevision, repeat)) return false;
                CloseSurvivalOverview();
                start?.Invoke();
                return true;
            });
        }
        catch (Exception error)
        {
            Diagnostics.Error("survival.overview_failed", "Fallo al preparar la vista guiada.", error, Context());
            CloseSurvivalOverview();
            _launcher.ShowError("No se pudo preparar la guía de Supervivencia.");
        }
    }

    private void ProcessSurvivalOverview(double delta)
    {
        if (_overviewPreview == null || _overview == null) return;
        // Renderizar la instantánea, no avanzar GameWorld. No usar _snapshot,
        // _practice, _connection, ActivateGame ni los servicios de partida.
        try
        {
            _renderer.Render(_overviewPreview.Snapshot, _overviewPreview.PlayerId, delta, true);
            _overviewPreview.LayoutHud();
            _overview.RefreshHighlight();
        }
        catch (Exception error) when (!OverviewVerification)
        {
            Diagnostics.Error("survival.overview_frame_failed", "Fallo en la vista guiada.", error, Context());
            CloseSurvivalOverview();
            _launcher.ShowError("No se pudo mostrar la guía de Supervivencia.");
        }
    }

    private void CloseSurvivalOverview()
    {
        var panel = _overview;
        var layer = _overviewLayer;
        var previousFocus = _overviewPreviousFocus;
        var preview = _overviewPreview;
        _overview = null; _overviewLayer = null; _overviewPreviousFocus = null; _overviewPreview = null;
        if (GodotObject.IsInstanceValid(preview)) preview!.Hide();
        if (GodotObject.IsInstanceValid(panel)) panel!.Hide();
        if (layer != null)
        {
            _renderer.Clear(); _renderer.AudioEnabled = _overviewAudio;
            _ui.Visible = _overviewUiVisible;
        }
        if (GodotObject.IsInstanceValid(layer)) layer!.QueueFree();
        else if (GodotObject.IsInstanceValid(panel)) panel!.QueueFree();
        // Al cancelar o terminar desde Ayuda/Ajustes se conserva la pantalla de origen.
        if (GodotObject.IsInstanceValid(previousFocus) && previousFocus!.IsVisibleInTree() &&
            !previousFocus.IsQueuedForDeletion() && previousFocus.FocusMode != Control.FocusModeEnum.None)
            previousFocus.GrabFocus();
    }

    private void BuildSurvivalOverviewSettings(VBoxContainer parent, string name)
    {
        var group = new VBoxContainer { Name = name + "SurvivalOverview", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        group.AddThemeConstantOverride("separation", 5); parent.AddChild(group);
        group.AddChild(Ui.Label("GUÍA DE SUPERVIVENCIA", 18, Ui.Gold));
        var toggle = new CheckButton { Text = "Mostrar antes de jugar Supervivencia", Name = "RepeatSurvivalOverview",
            AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new(0, 48) };
        group.AddChild(toggle);
        var status = Ui.Label("", 15, Ui.Muted); status.AutowrapMode = TextServer.AutowrapMode.WordSmart; group.AddChild(status);
        void Refresh()
        {
            toggle.SetPressedNoSignal(OverviewPreferences.RepeatBeforeMatch);
            status.Text = OverviewPreferences.CompletedRevision >= SurvivalOverviewRevision
                ? "Guía completada." : OverviewPreferences.DismissedRevision >= SurvivalOverviewRevision
                    ? "Guía omitida. Puedes abrirla desde Ayuda."
                    : "La primera visita se muestra automáticamente. Puedes salir y continuar jugando.";
        }
        toggle.Toggled += repeat =>
        {
            if (!SaveOverviewPreferences(OverviewPreferences.CompletedRevision, repeat))
            { Refresh(); status.Text = "No se pudo guardar la preferencia."; }
        };
        if (name == "ProfileSettings")
            group.AddChild(Ui.Button("Abrir guía rápida de Supervivencia", OpenSurvivalOverview));
        OverviewPreferencesChanged += Refresh;
        group.TreeExiting += () => OverviewPreferencesChanged -= Refresh;
        Refresh();
    }

    private async Task RunSurvivalOverviewSmoke()
    {
        bool emulateMouse = Input.EmulateMouseFromTouch, emulateTouch = Input.EmulateTouchFromMouse;
        try
        {
            async Task Frames(int count = 4)
            {
                for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            await Frames();
            // Se usan coordenadas reales del viewport; emitir Pressed directamente
            // no detecta un botón que está recortado, tapado o no recibe el toque.
            Input.EmulateMouseFromTouch = true;
            Input.EmulateTouchFromMouse = false;
            int launches = 0;
            void Assert(bool condition, string detail) { if (!condition) throw new InvalidOperationException(detail); }
            Button ControlFor(string name)
            {
                var button = _overview!.FindChild(name, true, false) as Button
                    ?? throw new InvalidOperationException("Falta el control " + name);
                Assert(button.IsVisibleInTree() && !button.Disabled && button.Size.X >= 44 && button.Size.Y >= 44 &&
                    GetViewport().GetVisibleRect().Grow(1).Encloses(button.GetGlobalRect()) &&
                    _overview!.CalloutRect.Grow(1).Encloses(button.GetGlobalRect()),
                    "Control inaccesible: " + name + " " + button.GetGlobalRect());
                return button;
            }
            ScrollContainer Scroll() => (ScrollContainer)_overview!.FindChild("OverviewScroll", true, false)!;
            Rect2? fixedNav = null, fixedCard = null;
            void AssertNavigation()
            {
                var scroll = Scroll().GetGlobalRect();
                var buttons = new[] { ControlFor("OverviewCancel"), ControlFor("OverviewBack"), ControlFor("OverviewNext") };
                if (fixedNav is { } nav)
                    Assert(nav == buttons[2].GetGlobalRect() && fixedCard == _overview!.CalloutRect,
                        $"La posición de la navegación cambia entre pasos: {_overview!.Step}, antes={nav}, ahora={buttons[2].GetGlobalRect()}, tarjeta={fixedCard}/{_overview.CalloutRect}");
                fixedNav = buttons[2].GetGlobalRect(); fixedCard = _overview!.CalloutRect;
                Assert(scroll.Size.Y > 0, "Área de lectura sin espacio");
                var title = (Label)_overview!.FindChild("OverviewTitle", true, false)!;
                var description = (Label)_overview!.FindChild("OverviewDescription", true, false)!;
                var bar = Scroll().GetVScrollBar();
                Assert(bar.MaxValue - bar.Page <= 2 && scroll.Grow(2).Encloses(title.GetGlobalRect()) &&
                    scroll.Grow(2).Encloses(description.GetGlobalRect()),
                    $"Texto no visible completamente: {_overview.TargetName}, {scroll}, título={title.GetGlobalRect()}, descripción={description.GetGlobalRect()}, scroll={bar.MaxValue - bar.Page}");
                Assert(title.GetThemeFontSize("font_size") >= 23 && description.GetThemeFontSize("font_size") >= 19,
                    "Redujo la fuente para hacer encajar el texto");
                Assert(_overviewPreview != null && !_playing && !Loading && _practice == null && _connection == null,
                    "La vista guiada no debe crear una sesión de juego");
                Assert(!_ui.Visible && _overviewPreview!.Snapshot.Defense != null, "No se mostró el HUD real de Supervivencia");
                var guide = _overview!;
                var rect = _overviewPreview.Target(guide.TargetName);
                if (!guide.OptionalTarget)
                    Assert(guide.Highlight is { } area && area.HasArea() && rect is { } live && area.Intersects(live),
                        "Falta el resaltado del control real: " + guide.TargetName);
                if (guide.Highlight is { } marked)
                {
                    Assert(GetViewport().GetVisibleRect().Grow(1).Encloses(marked), "Resaltado fuera de pantalla: " + guide.TargetName);
                    Assert(guide.PointerTip is { } tip && marked.Grow(2).HasPoint(tip),
                        "El dedo no señala un punto visible del control: " + guide.TargetName);
                    Assert(guide.PointerBounds is { } hand && hand.HasArea() && hand.Intersects(marked) &&
                        hand.Intersects(GetViewport().GetVisibleRect()), "Indicador de toque fuera de la pantalla: " + guide.TargetName);
                }
                else Assert(guide.PointerTip == null, "Mostró un dedo para un control ausente");
                foreach (var button in buttons)
                {
                    Assert(!scroll.Intersects(button.GetGlobalRect()), "El scroll tapa " + button.Name);
                    for (Node? node = button.GetParent(); node != _overview && node != null; node = node.GetParent())
                        Assert(node is not ScrollContainer, "La navegación depende del scroll");
                }
                Assert(!buttons[0].GetGlobalRect().Intersects(buttons[1].GetGlobalRect()) &&
                    !buttons[1].GetGlobalRect().Intersects(buttons[2].GetGlobalRect()), "Controles solapados");
            }
            async Task Settle(string? captures = null)
            {
                // Impulsar el mismo reloj de animación que _Process y dejar
                // frames reales para el scroll/layout y las señales de los menús.
                var guide = _overview!;
                await Frames(8);
                for (int i = 0; i < 4 && !guide.GestureComplete; i++)
                {
                    guide.AdvanceGesture(.4f); await Frames(2);
                    guide.AdvanceGesture(1.0f); await Frames(8);
                    if (captures != null && guide.ShowingChoices)
                    {
                        using var image = GetViewport().GetTexture().GetImage();
                        Assert(image.SavePng(System.IO.Path.Combine(captures, $"{guide.Step:D2}-selector.png")) == Error.Ok,
                            "No se pudo capturar el selector");
                    }
                }
                Assert(guide.GestureComplete, "La mano no terminó su recorrido: " + guide.StepTarget);
                if (guide.DemonstratesAction)
                    Assert((guide.DemoSucceeded || guide.OptionalTarget) && _overviewPreview!.CurrentScene == guide.ExpectedScene,
                        "La mano no abrió el control real: " + guide.StepTarget);
                await Frames(4);
                AssertNavigation();
            }
            void AssertExample()
            {
                var preview = _overviewPreview!;
                var p = preview.Snapshot.Defense!.Defenders.First(d => d.PlayerId == preview.PlayerId);
                Assert(p.EquipmentSetup.Enabled && p.EquipmentSetup.Element == Element.Arcane &&
                    p.EquipmentSetup.Priorities.SequenceEqual(new[] { ItemAffixKind.ArcaneMark, ItemAffixKind.ArcaneEcho }),
                    "No se activó la configuración de equipo de ejemplo");
                Assert(p.Passives[0] > 0 && p.Auras[0] > 0, "Las compras de ejemplo no actualizaron el mundo");
            }
            async Task TapButton(Button button)
            {
                await Frames(2);
                Assert(button.IsVisibleInTree() && !button.Disabled && GetViewport().GetVisibleRect().Grow(1).Encloses(button.GetGlobalRect()),
                    "No se puede pulsar " + button.Name);
                var point = button.GetGlobalRect().GetCenter();
                if (Ui.IsMobile) DragTouch(point, Vector2.Zero);
                else
                {
                    var viewport = GetViewport();
                    viewport.PushInput(new InputEventMouseMotion { Position = point, GlobalPosition = point }, true);
                    viewport.PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, ButtonMask = MouseButtonMask.Left,
                        Position = point, GlobalPosition = point, Pressed = true }, true);
                    viewport.PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left,
                        Position = point, GlobalPosition = point, Pressed = false }, true);
                }
                await Frames();
            }
            Task Tap(string name) => TapButton(ControlFor(name));
            async Task Advance(int step)
            {
                Assert(_overview?.Step == step, "Paso incorrecto antes de avanzar");
                await Settle();
                Assert(ControlFor("OverviewNext").Text == "Siguiente", "El avance depende de leer hasta abajo");
                await Tap("OverviewNext");
                Assert(_overview?.Step == step + 1, "Siguiente no avanzó exactamente un paso");
                Assert(Scroll().ScrollVertical == 0, "La página no empieza arriba");
            }
            Assert(!RequireSurvivalOverview(GameMode.Duel, () => launches++), "Bloqueó otro modo");
            const string capturesArg = "--survival-overview-captures=";
            var captures = OS.GetCmdlineUserArgs().FirstOrDefault(arg => arg.StartsWith(capturesArg, StringComparison.Ordinal));
            if (captures != null)
            {
                string directory = captures[capturesArg.Length..];
                System.IO.Directory.CreateDirectory(directory);
                var size = Ui.IsMobile ? new Vector2I(640, 450) : new Vector2I(1440, 900);
                GetWindow().ContentScaleSize = size; GetWindow().Size = size; await Frames();
                Assert(RequireSurvivalOverview(GameMode.Defense, () => launches++), "Faltó visita para capturas");
                var names = new HashSet<string> { "MatchObjective", "OverviewElements", "OverviewEquipment", "DefenseShopButton",
                    "EquipmentActions", "SurvivalSetupApply", "DefensePowersPassiveTab", "DefenseAura0" };
                for (int step = 0; step < _overview!.StepCount; step++)
                {
                    await Settle(directory);
                    if (names.Remove(_overview.StepTarget) || step == _overview.StepCount - 1)
                    {
                        using var image = GetViewport().GetTexture().GetImage();
                        var filename = System.IO.Path.Combine(directory, $"{step:D2}-{_overview.StepTarget}.png");
                        Assert(!image.IsEmpty() && image.SavePng(filename) == Error.Ok, "No se pudo capturar " + filename);
                    }
                    if (step < _overview.StepCount - 1) await Advance(step);
                }
                Assert(names.Count == 0, "Faltan capturas de objetivos: " + string.Join(", ", names));
                AssertExample(); await Tap("OverviewCancel");
                Assert(!SurvivalOverviewOpen && launches == 1, "Salir no continuó la partida seleccionada");
                GD.Print("SURVIVAL_OVERVIEW_CAPTURES_OK"); GetTree().Quit();
                return;
            }

            foreach (var size in new[] { new Vector2I(640, 450), new(720, 540), new(1440, 900) })
            {
                _overviewPreferences = new(); fixedNav = fixedCard = null;
                GetWindow().ContentScaleSize = size; GetWindow().Size = size; await Frames();
                int before = launches;
                Assert(RequireSurvivalOverview(GameMode.Defense, () => launches++), "Faltó primera visita");
                await Frames(8);
                Assert(!CanStartRegularMatch() && launches == before, "Inició sin revisar");
                var guide = _overview!;
                guide.AdvanceGesture(.20f); var first = guide.RenderedPointer;
                guide.AdvanceGesture(.30f);
                Assert(first.HasValue && guide.RenderedPointer.HasValue &&
                    first.Value.DistanceTo(guide.RenderedPointer.Value) > 1, "La mano no se desplaza entre posiciones");
                await Settle();
                Assert(_overviewPreview!.SummaryBounds.Size.Y < GetViewport().GetVisibleRect().Size.Y * .40f,
                    "Deformación vertical del resumen de Supervivencia");
                if (size.X == 640)
                {
                    GetWindow().ContentScaleSize = new(720, 540); GetWindow().Size = new(720, 540); await Frames(8);
                    Assert(_overview?.Step == 0, "Cambiar la resolución reinició el recorrido");
                    fixedNav = fixedCard = null; await Settle();
                    GetWindow().ContentScaleSize = size; GetWindow().Size = size; await Frames(8);
                    fixedNav = fixedCard = null; await Settle();
                }
                for (int step = 0; step < _overview!.StepCount - 1; step++)
                {
                    await Advance(step);
                    if (size.X == 640 && step < 8 || step % 7 == 0)
                    {
                        await Tap("OverviewBack");
                        Assert(_overview?.Step == step, "Atrás no retrocedió exactamente un paso");
                        await Advance(step);
                    }
                }
                await Settle(); AssertExample(); ControlFor("OverviewRepeat");
                await Tap("OverviewCancel");
                Assert(!SurvivalOverviewOpen && launches == before + 1 && OverviewPreferences.CompletedRevision == 0 &&
                    OverviewPreferences.DismissedRevision == SurvivalOverviewRevision,
                    "Salir canceló la partida o marcó la guía como completada");
                Assert(!RequireSurvivalOverview(GameMode.Defense, () => launches++), "Volvió a exigir una visita omitida");

                _overviewPreferences = new(); fixedNav = fixedCard = null;
                Assert(RequireSurvivalOverview(GameMode.Defense, () => launches++), "Faltó visita");
                await Frames();
                if (Ui.IsMobile) _Notification((int)NotificationWMGoBackRequest);
                else GetViewport().PushInput(new InputEventKey { Pressed = true, PhysicalKeycode = Key.Escape }, true);
                await Frames();
                Assert(!SurvivalOverviewOpen && launches == before + 2, "Escape/Atrás no continuó hacia la partida");
                GD.Print($"SURVIVAL_OVERVIEW_NAVIGATION_OK:{size.X}x{size.Y}:{(Ui.IsMobile ? "touch" : "mouse")}");
            }

            _overviewPreferences = new();
            int finalBefore = launches;
            for (int visit = 0; visit < 2; visit++)
            {
                fixedNav = fixedCard = null;
                Assert(RequireSurvivalOverview(GameMode.Defense, () => launches++), "No respetó la primera visita o repetir");
                await Frames();
                for (int step = 0; step < _overview!.StepCount - 1; step++) await Advance(step);
                await Settle(); AssertExample();
                var repeat = (CheckButton)ControlFor("OverviewRepeat");
                if (repeat.ButtonPressed != (visit == 0)) await Tap("OverviewRepeat");
                Assert(repeat.ButtonPressed == (visit == 0), "No se pudo cambiar la preferencia");
                Assert(ControlFor("OverviewNext").Text == "Jugar", "Falta el botón final de entrada");
                await Tap("OverviewNext");
                Assert(!SurvivalOverviewOpen && launches == finalBefore + visit + 1 &&
                    OverviewPreferences.RepeatBeforeMatch == (visit == 0), "Fin o repetición incorrectos");
            }
            Assert(!RequireSurvivalOverview(GameMode.Defense, () => launches++), "No respetó desactivar repetición");
            ToggleMenuHelp(); await Frames();
            var origin = _menuHelp ?? throw new InvalidOperationException("No se abrió Ayuda");
            var guideCard = (Control)origin.FindChild("HelpSurvivalOverview", true, false)!;
            var helpScroll = (ScrollContainer)origin.FindChild("HelpContentScroll", true, false)!;
            helpScroll.EnsureControlVisible(guideCard); await Frames();
            var guideButton = (Button)guideCard.FindChild("HelpOpen", true, false)!;
            await TapButton(guideButton);
            Assert(SurvivalOverviewOpen, "No se puede consultar desde el botón de Ayuda");
            await Tap("OverviewCancel");
            Assert(!SurvivalOverviewOpen && launches == finalBefore + 2 && _menuHelp == origin && origin.IsVisibleInTree(),
                "Consultar la guía lanzó una partida o no regresó a Ayuda");
            CloseMenuHelp();
            GD.Print("SURVIVAL_OVERVIEW_SMOKE_OK"); GetTree().Quit();
        }
        catch (Exception error) { GD.PushError("SURVIVAL_OVERVIEW_SMOKE_FAILED: " + error); GetTree().Quit(1); }
        finally
        {
            Input.EmulateMouseFromTouch = emulateMouse; Input.EmulateTouchFromMouse = emulateTouch;
        }
    }
}
