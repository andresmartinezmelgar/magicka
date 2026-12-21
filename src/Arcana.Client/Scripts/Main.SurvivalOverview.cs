using Arcana.Core;
using Godot;

namespace Arcana.Client;

public sealed class SurvivalOverviewPreferences
{
    public int CompletedRevision { get; set; }
    public bool RepeatBeforeMatch { get; set; }
}

public partial class Main
{
    private const int SurvivalOverviewRevision = 1;
    private const string SurvivalOverviewFile = "survival-overview";
    private SurvivalOverviewPreferences? _overviewPreferences;
    private SurvivalOverviewPanel? _overview;
    private event Action? OverviewPreferencesChanged;
    private bool OverviewVerification => OS.GetCmdlineUserArgs().Contains("--survival-overview-smoke");
    internal bool SurvivalOverviewOpen => GodotObject.IsInstanceValid(_overview);
    private SurvivalOverviewPreferences OverviewPreferences => _overviewPreferences ??=
        (AvailabilityVerification ? new() : DevicePreferences.Read<SurvivalOverviewPreferences>(SurvivalOverviewFile) ?? new());

    // Se llama ANTES de iniciar una simulación, restaurar un guardado o contactar con una sala.
    // Una visita cancelada nunca desbloquea la partida ni altera sus datos.
    internal bool RequireSurvivalOverview(GameMode mode, Action start)
    {
        if (mode != GameMode.Defense || (AvailabilityVerification && !OverviewVerification)) return false;
        if (SurvivalOverviewOpen) return true;
        var preferences = OverviewPreferences;
        if (preferences.CompletedRevision >= SurvivalOverviewRevision && !preferences.RepeatBeforeMatch) return false;
        ShowSurvivalOverview(start);
        return true;
    }

    internal void OpenSurvivalOverview()
    {
        if (_playing || Loading || _reconnecting || TutorialActive || SurvivalOverviewOpen) return;
        ShowSurvivalOverview(null);
    }

    private bool SaveOverviewPreferences(int completion, bool repeat)
    {
        var next = new SurvivalOverviewPreferences { CompletedRevision = completion, RepeatBeforeMatch = repeat };
        if (!AvailabilityVerification && !DevicePreferences.Write(SurvivalOverviewFile, next)) return false;
        _overviewPreferences = next;
        OverviewPreferencesChanged?.Invoke();
        return true;
    }

    private void ShowSurvivalOverview(Action? start)
    {
        if (SurvivalOverviewOpen) return;
        var panel = new SurvivalOverviewPanel(); _overview = panel; _ui.AddChild(panel);
        panel.Build(OverviewPreferences.RepeatBeforeMatch, start != null, CloseSurvivalOverview, repeat =>
        {
            if (_overview != panel) return false;
            if (!SaveOverviewPreferences(SurvivalOverviewRevision, repeat)) return false;
            CloseSurvivalOverview();
            start?.Invoke();
            return true;
        });
    }

    private void CloseSurvivalOverview()
    {
        var panel = _overview;
        _overview = null;
        if (!GodotObject.IsInstanceValid(panel)) return;
        panel!.Hide(); panel.QueueFree();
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
                ? "Guía completada." : "La primera visita es obligatoria aunque esta opción esté desactivada.";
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
        try
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            int launches = 0;
            void Assert(bool condition, string detail) { if (!condition) throw new InvalidOperationException(detail); }
            void Press(string name)
            {
                var button = (Button)_overview!.FindChild(name, true, false)!;
                Assert(button != null && !button.Disabled, "Control no disponible: " + name);
                button.EmitSignal(Button.SignalName.Pressed);
            }
            async Task ReadPage()
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                var scroll = _overview!.FindChildren("*", "ScrollContainer", true, false).OfType<ContentScrollContainer>().First();
                // Llegar al final de la página, igual que al pulsar Ver más repetidamente.
                scroll.ScrollVertical = (int)scroll.GetVScrollBar().MaxValue;
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            Assert(!RequireSurvivalOverview(GameMode.Duel, () => launches++), "Bloqueó otro modo");
            Assert(RequireSurvivalOverview(GameMode.Defense, () => launches++), "Faltó primera visita");
            Assert(!CanStartRegularMatch() && launches == 0, "Inició sin revisar");
            await ReadPage(); Press("OverviewNext"); Press("OverviewCancel");
            Assert(!SurvivalOverviewOpen && launches == 0 && OverviewPreferences.CompletedRevision == 0, "Cancelar desbloqueó la partida");
            Assert(RequireSurvivalOverview(GameMode.Defense, () => launches++), "No repitió visita cancelada");
            for (int step = 0; step < SurvivalOverviewPanel.StepCount; step++)
            {
                Assert(_overview?.Step == step && launches == 0, "Salto de paso");
                await ReadPage();
                if (step == SurvivalOverviewPanel.StepCount - 1)
                {
                    var toggle = _overview!.FindChildren("*", "CheckButton", true, false).OfType<CheckButton>().Single();
                    toggle.ButtonPressed = true;
                }
                Press("OverviewNext");
            }
            Assert(!SurvivalOverviewOpen && launches == 1 && OverviewPreferences.RepeatBeforeMatch, "Fin o repetición incorrectos");
            Assert(RequireSurvivalOverview(GameMode.Defense, () => launches++), "No respetó repetir");
            for (int step = 0; step < SurvivalOverviewPanel.StepCount; step++)
            {
                await ReadPage();
                if (step == SurvivalOverviewPanel.StepCount - 1)
                {
                    var toggle = _overview!.FindChildren("*", "CheckButton", true, false).OfType<CheckButton>().Single();
                    toggle.ButtonPressed = false;
                }
                Press("OverviewNext");
            }
            Assert(launches == 2 && !RequireSurvivalOverview(GameMode.Defense, () => launches++), "No respetó desactivar repetición");
            OpenSurvivalOverview(); Assert(SurvivalOverviewOpen, "No se puede consultar desde Ayuda"); CloseSurvivalOverview();
            GD.Print("SURVIVAL_OVERVIEW_SMOKE_OK"); GetTree().Quit();
        }
        catch (Exception error) { GD.PushError("SURVIVAL_OVERVIEW_SMOKE_FAILED: " + error); GetTree().Quit(1); }
    }
}
