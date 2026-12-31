using Arcana.Core;
using Godot;

namespace Arcana.Client;

public partial class Main
{
    private sealed record TutorialStep(string Title, string Text, Func<WorldSnapshot, bool>? Goal = null,
        Func<V2?>? Marker = null, Action? Prepare = null, Func<Wizard?>? SustainedTarget = null,
        Element[]? SustainedElements = null, float MarkerRadius = 1.15f);

    private const string TutorialProgressFile = "general-tutorial-v2";
    private Control? _tutorialMenu;
    private TutorialChapter _tutorialProgress;
    private GameWorld.TutorialScenario? _tutorial;
    private TutorialGuide? _tutorialGuide;
    private HBoxContainer? _tutorialGuideHost;
    private TutorialObjectiveMarker? _tutorialMarker;
    private PanelContainer? _tutorialControlHighlight;
    private EquipmentPanel? _tutorialInventory;
    private TutorialStep[] _tutorialSteps = [];
    private int _tutorialStepIndex;
    private bool _tutorialStepReady, _tutorialRetry, _tutorialSaveFailed;
    private bool _firstWaveTutorial;
    internal bool TutorialCompleted => _tutorialProgress == TutorialChapter.Completed;
    private bool TutorialActive => _tutorial != null;
    private bool TutorialHoldsCombat => TutorialActive &&
        (_tutorialStepReady || _tutorialRetry || _tutorial!.Chapter == TutorialChapter.Inventory);

    private void InitializeTutorial()
    {
        int stored = AvailabilityVerification ? 0 : DevicePreferences.Read<int>(TutorialProgressFile);
        _tutorialProgress = (TutorialChapter)stored is TutorialChapter.Basics or TutorialChapter.Duel or
            TutorialChapter.Arena or TutorialChapter.Warfare or TutorialChapter.Completed ? (TutorialChapter)stored : TutorialChapter.Basics;
    }

    internal bool CanStartRegularMatch() => !TutorialActive && !SurvivalOverviewOpen;

    internal void OpenTutorialMenu()
    {
        if (_playing || Loading || _reconnecting || TutorialActive || SurvivalOverviewOpen || GodotObject.IsInstanceValid(_tutorialMenu)) return;
        var root = new Control { Name = "TutorialMenu", Theme = Ui.Theme(), MouseFilter = Control.MouseFilterEnum.Stop };
        _ui.AddChild(root); Ui.Full(root); _tutorialMenu = root;
        var shade = new ColorRect { Color = Ui.ModalDim, MouseFilter = Control.MouseFilterEnum.Stop };
        root.AddChild(shade); Ui.Full(shade);
        var margin = new MarginContainer();
        root.AddChild(margin); Ui.Full(margin);
        foreach (string side in new[] { "left", "right", "top", "bottom" })
            margin.AddThemeConstantOverride("margin_" + side, Ui.IsMobile ? 16 : 32);
        var outer = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        outer.AddThemeConstantOverride("separation", 6); margin.AddChild(outer);
        var scroll = new ContentScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, VerticalScrollMode = ScrollContainer.ScrollMode.Auto };
        outer.AddChild(scroll); Ui.VisibleVerticalScroll(scroll);
        var center = new CenterContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        scroll.AddChild(center);
        var card = new PanelContainer { CustomMinimumSize = new(Math.Min(580, Math.Max(200, GetViewport().GetVisibleRect().Size.X - 80)), 0) };
        center.AddChild(card); card.AddThemeStyleboxOverride("panel", Ui.ModalPanel());
        var box = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        box.AddThemeConstantOverride("separation", 8); card.AddChild(box);
        margin.Resized += () => card.CustomMinimumSize = new(Math.Min(580, Math.Max(160, margin.Size.X - 56)), 0);
        box.AddChild(Ui.TextBlock("Tutorial", 26, Ui.Gold));
        var general = Ui.Button(TutorialCompleted ? "Tutorial general · repetir" :
            _tutorialProgress == TutorialChapter.Basics ? "Tutorial general" : "Tutorial general · continuar", () => { CloseTutorialMenu(); OpenTutorial(); }, true);
        general.Name = "TutorialGeneral"; general.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        general.CustomMinimumSize = new(0, 60); box.AddChild(general);
        box.AddChild(Ui.TextBlock("Controles, elementos, combinaciones, apoyo, poderes, modos y equipo. Practica objetivos con los controles reales.", 15, Ui.Muted));
        if (_tutorialProgress is not (TutorialChapter.Basics or TutorialChapter.Completed))
            box.AddChild(Ui.Button("Repetir desde el principio", () => { CloseTutorialMenu(); OpenTutorialAt(TutorialChapter.Basics, false); }));
        var survival = Ui.Button("Tutorial de Supervivencia", () => { CloseTutorialMenu(); OpenSurvivalOverview(); });
        survival.Name = "TutorialSurvival"; survival.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        survival.CustomMinimumSize = new(0, 60); box.AddChild(survival);
        box.AddChild(Ui.TextBlock("La guía existente de oleadas, poderes y equipamiento de Supervivencia.", 15, Ui.Muted));
        var back = Ui.Button("Volver", CloseTutorialMenu);
        back.Name = "TutorialMenuBack"; back.CustomMinimumSize = new(0, 46); outer.AddChild(back);
    }

    private void CloseTutorialMenu()
    {
        if (GodotObject.IsInstanceValid(_tutorialMenu)) _tutorialMenu!.QueueFree();
        _tutorialMenu = null;
    }

    internal void OpenTutorial() => OpenTutorialAt(TutorialCompleted ? TutorialChapter.Basics : _tutorialProgress, firstWave: false);
    internal void OpenFirstWaveTutorial() => OpenTutorialAt(TutorialChapter.Survival, firstWave: true);

    private void OpenTutorialAt(TutorialChapter chapter, bool firstWave)
    {
        if (TutorialActive || SurvivalOverviewOpen || _playing || Loading || _reconnecting) return;
        if (GodotObject.IsInstanceValid(_equipmentPanel) && !_equipmentPanel!.IsQueuedForDeletion())
        { _equipmentPanel.Close(() => OpenTutorialAt(chapter, firstWave)); return; }
        CloseTutorialMenu();
        CloseAccountProfile();
        CloseMenuHelp();
        CloseBestiary();
        CloseMatchStatistics();
        CloseItemShop();
        CancelPendingConnection();
        _firstWaveTutorial = firstWave;
        StartTutorialChapter(chapter);
    }

    private void StartTutorialChapter(TutorialChapter chapter, int step = 0)
    {
        ClearTutorialControls();
        _defensePanel?.QueueFree(); _defensePanel = null;
        _practiceSession = null; _resumingSurvival = null;
        var scenario = new GameWorld.TutorialScenario(chapter, _launcher.PlayerName);
        _tutorial = scenario; _practice = scenario.World;
        _tutorialSpellShortcuts = new();
        _localId = scenario.Player.Id; _localSequence = 0; _serverName = "Tutorial";
        _tutorialSteps = BuildTutorialSteps(scenario);

        _tutorialGuideHost = new HBoxContainer { Name = "TutorialGuideHost", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        _ui.AddChild(_tutorialGuideHost);
        _tutorialGuideHost.AnchorLeft = _tutorialGuideHost.AnchorRight = 0.5f;
        _tutorialGuideHost.OffsetTop = Ui.IsMobile ? 6 : 12;
        _tutorialGuide = new TutorialGuide(); _tutorialGuideHost.AddChild(_tutorialGuide);
        _tutorialGuide.Build(AdvanceTutorial, RepeatTutorialChapter, () => ReturnToLauncher(), PreviousTutorialStep);
        if (_firstWaveTutorial)
            _tutorialGuide.BuildPracticeLinks(() => OpenTutorialResource(HelpTopic.Elements), () => OpenTutorialResource(HelpTopic.Spells));
        ResizeTutorialGuide();
        GetViewport().SizeChanged += ResizeTutorialGuide;

        _tutorialControlHighlight = new PanelContainer { Name = "TutorialControlHighlight", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false, ZIndex = 5 };
        var outline = Ui.Panel(Colors.Transparent, 12, Ui.Gold);
        outline.BorderWidthLeft = outline.BorderWidthRight = outline.BorderWidthTop = outline.BorderWidthBottom = 3;
        _tutorialControlHighlight.AddThemeStyleboxOverride("panel", outline);
        _ui.AddChild(_tutorialControlHighlight);

        _tutorialMarker = new TutorialObjectiveMarker();
        _ui.AddChild(_tutorialMarker);

        BeginTutorialStep(step < 0 ? _tutorialSteps.Length - 1 : step);
        _renderer.Clear();
        StartGame(_snapshot!);
    }

    private void ResizeTutorialGuide()
    {
        if (_tutorialGuideHost == null) return;
        float width = GetViewport().GetVisibleRect().Size.X;
        float panelWidth = Math.Min(Math.Max(0, width - 20), Math.Clamp(width * (Ui.IsMobile ? 0.66f : 0.48f), 340, 620));
        _tutorialGuideHost.OffsetLeft = -panelWidth / 2;
        _tutorialGuideHost.OffsetRight = panelWidth / 2;
    }

    private void ClearTutorialControls()
    {
        if (_tutorialGuideHost != null) GetViewport().SizeChanged -= ResizeTutorialGuide;
        _tutorialGuideHost?.QueueFree(); _tutorialGuideHost = null; _tutorialGuide = null;
        _tutorialMarker?.QueueFree(); _tutorialMarker = null;
        _tutorialControlHighlight?.QueueFree(); _tutorialControlHighlight = null;
        _tutorialInventory?.QueueFree(); _tutorialInventory = null;
    }

    private void EndTutorial()
    {
        ClearTutorialControls();
        _tutorial = null;
        _tutorialSteps = [];
        _tutorialSpellShortcuts = new();
        _firstWaveTutorial = false;
    }

    private void OpenTutorialResource(HelpTopic topic)
    {
        ReturnToLauncher();
        ToggleMenuHelp();
        _menuHelp?.OpenTopic(topic);
    }

    private void BeginTutorialStep(int index)
    {
        // Tras un objetivo logrado el input está congelado. Liberarlo antes de cancelar el lanzamiento.
        _tutorialStepReady = _tutorialRetry = false;
        StopInput();
        _ignoreLeftUntilRelease = true;
        _tutorialStepIndex = index;
        var step = _tutorialSteps[index];
        _tutorialStepReady = step.Goal == null;
        _tutorialRetry = _tutorialSaveFailed = false;
        _tutorial!.ConfigureSustainedContact(null);
        step.Prepare?.Invoke();
        ConfigureTutorialContact(step);
        _snapshot = _practice!.Snapshot();
        RefreshTutorialGuide();
    }

    private void ConfigureTutorialContact(TutorialStep step)
    {
        _tutorial!.ConfigureSustainedContact(step.SustainedTarget?.Invoke(), step.SustainedElements);
    }

    private bool TutorialChannelOnlyAttack => TutorialActive && !_tutorialStepReady && !_tutorialRetry &&
        _tutorialSteps[_tutorialStepIndex] is { SustainedTarget: not null, SustainedElements: null };

    private void RefreshTutorialGuide()
    {
        if (_tutorial == null || _tutorialGuide == null) return;
        var step = _tutorialSteps[_tutorialStepIndex];
        bool reopenInventory = _tutorial.Chapter == TutorialChapter.Inventory && _tutorialStepIndex > 0 && _tutorialInventory == null;
        bool lastStep = _tutorialStepIndex == _tutorialSteps.Length - 1;
        string next = _tutorialRetry ? "Reintentar" : reopenInventory ? "Abrir inventario" :
            _tutorialSaveFailed ? "Guardar de nuevo" :
            _tutorial.Chapter == TutorialChapter.Inventory && _tutorialStepIndex == 0 ? "Abrir inventario" :
            lastStep && _firstWaveTutorial ? "Terminar" :
            lastStep && (_tutorial.Chapter is TutorialChapter.Inventory or TutorialChapter.Warfare) ? "Terminar" : "Siguiente";
        string body = _tutorialRetry ? "Repite la práctica para completar el objetivo del capítulo." :
            _tutorialSaveFailed ? "No se pudo guardar el tutorial en este dispositivo. Vuelve a intentar el guardado." : step.Text;
        string chapter = _firstWaveTutorial ? "Primera oleada" : $"Capítulo {(int)_tutorial.Chapter + 1}/4";
        _tutorialGuide.ShowStep($"{step.Title}  ·  {chapter}  ·  Paso {_tutorialStepIndex + 1}/{_tutorialSteps.Length}",
            body + (_tutorialStepReady && step.Goal != null ? "\nTarea completada." :
                step.SustainedTarget != null && !_tutorialRetry ? "\nMantén el contacto durante 1,5 s: completa el círculo." : ""),
            next, _tutorialStepReady || _tutorialRetry || reopenInventory,
            retry: !_tutorialRetry && !_tutorialStepReady && _tutorialStepIndex > 0,
            showResources: _firstWaveTutorial && lastStep, canBack: _tutorialStepIndex > 0 || !_firstWaveTutorial && _tutorial.Chapter != TutorialChapter.Basics);
    }

    private void RepeatTutorialChapter()
    {
        if (_tutorial == null || !_playing || Loading) return;
        // Reiniciar únicamente el ejercicio, no obligar a repetir todo el capítulo.
        if (_tutorial.Chapter == TutorialChapter.Basics) BeginTutorialStep(_tutorialStepIndex);
        else StartTutorialChapter(_tutorial.Chapter, _tutorialStepIndex);
    }

    private void PreviousTutorialStep()
    {
        if (_tutorial == null || !_playing || Loading) return;
        if (_tutorialStepIndex > 0)
        {
            int previous = _tutorialStepIndex - 1;
            if (_tutorial.Chapter is TutorialChapter.Duel or TutorialChapter.Arena or TutorialChapter.Warfare)
                StartTutorialChapter(_tutorial.Chapter, previous);
            else BeginTutorialStep(previous);
            return;
        }
        if (!_firstWaveTutorial && _tutorial.Chapter is TutorialChapter.Duel or TutorialChapter.Arena or TutorialChapter.Warfare)
            StartTutorialChapter((TutorialChapter)((int)_tutorial.Chapter - 1), -1);
    }

    private void AdvanceTutorial()
    {
        if (_tutorial == null || !_playing || Loading) return;
        if (_tutorialRetry) { RepeatTutorialChapter(); return; }
        if (_tutorial.Chapter == TutorialChapter.Inventory && _tutorialStepIndex > 0 && _tutorialInventory == null)
        { OpenTutorialInventory(); return; }
        if (!_tutorialStepReady) return;
        if (_tutorialStepIndex + 1 < _tutorialSteps.Length)
        {
            BeginTutorialStep(_tutorialStepIndex + 1);
            if (_tutorial.Chapter == TutorialChapter.Inventory && _tutorialStepIndex == 1) OpenTutorialInventory();
            return;
        }
        if (_firstWaveTutorial) { ReturnToLauncher(); return; }
        var next = _tutorial.Chapter == TutorialChapter.Warfare ? TutorialChapter.Completed : (TutorialChapter)((int)_tutorial.Chapter + 1);
        if (!TutorialCompleted && (next == TutorialChapter.Completed || (int)next > (int)_tutorialProgress))
        {
            bool stored = AvailabilityVerification || DevicePreferences.Write(TutorialProgressFile, (int)next);
            if (!stored && next == TutorialChapter.Completed)
            { _tutorialSaveFailed = true; RefreshTutorialGuide(); return; }
            _tutorialProgress = next;
        }
        if (next == TutorialChapter.Completed)
        {
            ReturnToLauncher();
        }
        else StartTutorialChapter(next);
    }

    private void OpenTutorialInventory()
    {
        if (_tutorialInventory != null || _snapshot is not { Defense: { } defense } snapshot || _tutorialGuide == null) return;
        var player = defense.Defenders.Single(d => d.PlayerId == _localId);
        var wizard = snapshot.Players.Single(w => w.Id == _localId);
        var inventory = new EquipmentPanel();
        _ui.AddChild(inventory); _tutorialInventory = inventory;
        inventory.BuildDefense(this, player, wizard, false, Submit);
        inventory.MountTutorialGuide(_tutorialGuide);
        _tutorialGuideHost!.Hide();
        inventory.Closed += () =>
        {
            if (_tutorialInventory != inventory) return;
            _tutorialInventory = null;
            _tutorialGuide!.Reparent(_tutorialGuideHost!, false);
            RefreshTutorialGuide();
        };
        RefreshTutorialGuide();
    }

    private void UpdateTutorial(WorldSnapshot snapshot)
    {
        if (_tutorial == null || _tutorialGuide == null || _tutorialGuideHost == null || _tutorialMarker == null) return;
        bool visible = !_paused && !_help.Visible && !ControlsOpen && !InspectingEquipment &&
            !ViewingSummary && _defensePanel?.ShopOpen != true;
        _tutorialGuide.Visible = visible;
        _tutorialGuideHost.Visible = visible && _tutorialInventory == null;
        _tutorialMarker.Hide();
        _tutorialControlHighlight?.Hide();
        if (!visible) return;
        if (_tutorialGuideHost.Visible && _tutorialGuideHost.GetIndex() != _ui.GetChildCount() - 1)
            _ui.MoveChild(_tutorialGuideHost, -1);
        if (_tutorialInventory != null && snapshot.Defense is { } defense)
            _tutorialInventory.UpdateDefenseInventory(defense.Defenders.Single(d => d.PlayerId == _localId),
                snapshot.Players.Single(w => w.Id == _localId), snapshot.MatchEnded);

        var step = _tutorialSteps[_tutorialStepIndex];
        if (!_tutorialStepReady && !_tutorialRetry)
        {
            if (step.Goal?.Invoke(snapshot) == true &&
                (step.SustainedTarget == null || _tutorial.SustainedContactComplete))
            {
                StopInput();
                _tutorialStepReady = true;
                RefreshTutorialGuide();
            }
            else if (snapshot.MatchEnded || _tutorial.Chapter == TutorialChapter.Survival &&
                (!_tutorial.Player.Alive || _tutorial.Target?.Alive != true))
            {
                _tutorialRetry = true;
                RefreshTutorialGuide();
            }
            else if (_tutorial.Chapter == TutorialChapter.Basics && (!_tutorial.Player.Alive || _tutorial.Target?.Alive == false || (_tutorial.Ally?.Alive == false && step.Title != "Reanimar a un aliado")))
            {
                if (step.Prepare != null) step.Prepare();
                else _tutorial.ResetExercise();
                ConfigureTutorialContact(step);
                _snapshot = _practice!.Snapshot();
            }
        }
        if (_tutorialRetry) return;
        if (!_tutorialStepReady && _tutorialControlHighlight != null && _touch != null && Ui.IsMobile)
        {
            string key = step.Title switch
            {
                "Moverte" => "Move", "Apuntar" or "Lanzar un hechizo" => "Aim",
                "Seleccionar un elemento" => "TouchElementFire", "Curar a un aliado" => "Aim",
                "Protegerte" or "Curarte" or "Escudo y Vida" or "Escudo de Fuego" or "Protección de Agua" or "Armadura de Tierra" => "TouchSelf",
                "Descarga en área" or "Minas ofensivas" => "TouchNova",
                "Practica Acelerar" => "TouchMagick0", "Practica Teletransporte" => "TouchMagick1", "Practica Meteorito" => "TouchMagick2", "Reanimar a un aliado" => "TouchMagick3",
                _ => ""
            };
            if (_touch.LayoutRectangles.TryGetValue(key, out var control))
            {
                var rect = control.Grow(3);
                _tutorialControlHighlight.Position = rect.Position + _touch.GlobalPosition;
                _tutorialControlHighlight.Size = rect.Size;
                _tutorialControlHighlight.Show();
            }
        }
        if (step.Marker?.Invoke() is not { } at) return;
        _tutorialMarker.ShowTarget(_renderer.Camera, at, step.MarkerRadius,
            step.SustainedTarget != null ? _tutorial.SustainedContactProgress : null, _tutorialStepReady);
    }

    private bool TutorialBlocksPointer(Vector2 point) => _tutorialGuide?.Blocks(point) == true;
}
