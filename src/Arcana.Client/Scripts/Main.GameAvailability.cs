using Arcana.Core;
using Godot;

namespace Arcana.Client;

public partial class Main
{
    internal GameAvailability GameAvailability { get; private set; } = new();
    private bool AvailabilityVerification => _verification != null || OS.GetCmdlineUserArgs().Any(a => a.Contains("-smoke") || a.StartsWith("--preview") || a.StartsWith("--profile"));
    private readonly SemaphoreSlim _availabilityRequest = new(1, 1);
    private string AvailabilityCache => ProjectSettings.GlobalizePath("user://game-availability.json");
    private void InitializeAvailability()
    {
        try
        {
            if (System.IO.File.Exists(AvailabilityCache) && new System.IO.FileInfo(AvailabilityCache).Length < 16384 &&
                Protocol.Deserialize<GameAvailability>(System.IO.File.ReadAllText(AvailabilityCache)) is { Valid: true } cached)
                GameAvailability = cached;
        }
        catch (Exception error) { Diagnostics.Warn("game.config_cache", "No se pudo leer la configuración guardada.", error); }
        _launcher.ApplyAvailability();
        var timer = new Godot.Timer { WaitTime = 30, Autostart = true }; AddChild(timer);
        timer.Timeout += () => { if (!_playing && !AvailabilityVerification) _ = RefreshGameAvailability(); };
        if (!AvailabilityVerification) _ = RefreshGameAvailability();
    }
    internal void ApplyGameAvailability(GameAvailability settings)
    {
        if (!settings.Valid || settings.Revision < GameAvailability.Revision) return;
        GameAvailability = settings;
        try
        {
            System.IO.File.WriteAllText(AvailabilityCache + ".tmp", Protocol.Serialize(settings));
            System.IO.File.Move(AvailabilityCache + ".tmp", AvailabilityCache, true);
        }
        catch (Exception error) { Diagnostics.Warn("game.config_save", "No se pudo guardar la configuración para el modo local.", error); }
        _launcher.ApplyAvailability();
    }
    internal async Task<GameAvailability> RefreshGameAvailability()
    {
        await _availabilityRequest.WaitAsync(_lifetime.Token).ConfigureAwait(false);
        try
        {
            var address = await PublicAccountServer.Resolve(PublicAccountServer.Project, _lifetime.Token).ConfigureAwait(false);
            var policy = await GameAvailabilityClient.Read(address, _lifetime.Token).ConfigureAwait(false);
            Post(() => ApplyGameAvailability(policy)); return policy;
        }
        catch (Exception error) when (!_lifetime.IsCancellationRequested)
        {
            Diagnostics.Warn("game.config_refresh", "Sin conexión a la configuración; se conserva la última para las partidas locales.", error);
            return GameAvailability;
        }
        finally { _availabilityRequest.Release(); }
    }
    private bool _startingLocalGame;
    private async Task StartAvailablePractice(string name, int team, GameMode mode, int bots, WizardType wizardType,
        ArenaMapId map, DefenseFlow flow, SurvivalDifficulty difficulty)
    {
        if (_startingLocalGame) return;
        _startingLocalGame = true; _launcher.SetBusy(true, "Comprobando opciones de partida…");
        try
        {
            var policy = await RefreshGameAvailability().ConfigureAwait(false);
            Post(() =>
            {
                _startingLocalGame = false; _launcher.SetBusy(false);
                if (!policy.LocalEnabled || !policy.Allows(mode, map))
                { _launcher.ShowError("Esta opción ya no está disponible para nuevas partidas."); return; }
                StartPracticeCore(name, team, mode, bots, wizardType, map, flow, difficulty);
            });
        }
        catch (OperationCanceledException) { _startingLocalGame = false; }
    }
}
