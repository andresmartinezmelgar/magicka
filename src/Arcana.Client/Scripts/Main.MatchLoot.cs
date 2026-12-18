using Arcana.Core;
using Godot;

namespace Arcana.Client;

public partial class Main
{
    private MatchLootPanel? _lootPanel;
    private bool ViewingLoot => GodotObject.IsInstanceValid(_lootPanel);
    private bool ViewingSummary => ViewingLoot || ViewingDamageSummary;
    private string? _lootRun;
    private int _lootSeen, _lootExpected, _lootAttempts;
    private AccountProfile? _lootProfile;
    private double _lootWait;
    private bool _readingLoot, _lootAcknowledgedPending;
    private DefenseItemSnapshot[] _temporaryLoot = [];
    private bool _survivalLoot;
    private string _lootOwner = "";

    private void CloseLoot()
    {
        if (!ViewingLoot) return;
        _lootAcknowledgedPending = _lootSeen < _lootExpected;
        if (_snapshot is { MatchEnded: false, Defense: not null } current &&
            current.Defense.Defenders.Any(d => d.PlayerId == _localId && d.LivesRemaining > 0))
            _lootRun = null;
        _lootPanel!.QueueFree(); _lootPanel = null; _temporaryLoot = [];
        _moveTo = false; _ignoreLeftUntilRelease = true; _touch?.Reset();
        SynchronizeDefenseInterface(); UpdateTouchVisibility();
    }

    private void LeaveMatch(bool quit = false)
    {
        if (_playing && _snapshot != null && !TutorialActive && !ViewingLoot &&
            ShowLoot(_snapshot, leaving: true, quitting: quit)) return;
        if (quit) GetTree().Quit();
        else ReturnToLauncher();
    }

    private void UpdateMatchLoot(WorldSnapshot state, double delta)
    {
        // El resumen de daño tiene prioridad; el botín se presenta después de cerrarlo.
        if (ViewingDamageSummary) return;
        if (ViewingLoot)
        {
            // Una revancha puede pasar por la sala de espera mientras se lee el resumen.
            if (!state.MatchEnded && !state.WaitingForPlayers && !state.AwaitingRematch &&
                (state.RewardRunId ?? state.StatisticsRunId) != _lootRun)
            { CloseLoot(); return; }
            if (_ui.GetChild(-1) != _lootPanel) _ui.MoveChild(_lootPanel!, -1);
            if (!ReferenceEquals(_lootProfile, Accounts.Profile)) RefreshLootRows();
            _lootWait -= delta;
            if (!_readingLoot && _lootSeen < _lootExpected && _lootWait <= 0 && _lootAttempts < 3)
                RequestLoot();
            return;
        }
        if (state.WaitingForPlayers || ControlsOpen || InspectingEquipment) return;
        bool eliminated = state.Defense != null && !state.MatchEnded && state.Players.Any(p =>
            p.Id == _localId && !p.Alive && p.Deaths >= DefenseRules.PlayerLives);
        if (!state.MatchEnded && !eliminated) return;
        if (_lootAcknowledgedPending && _lootRun != null && state.RewardRunId == _lootRun && Accounts.Profile is { } current &&
            current.Uid == _lootOwner && !ReferenceEquals(current, _lootProfile))
        {
            _lootProfile = current;
            if (RewardRules.MatchItems(current, _lootRun, _survivalLoot).Length > _lootSeen)
                _lootRun = null;
        }
        ShowLoot(state);
    }

    private bool ShowLoot(WorldSnapshot state, bool leaving = false, bool quitting = false)
    {
        string? run = state.RewardRunId ?? state.StatisticsRunId;
        if (run == null || _lootRun == run || state.WaitingForPlayers) return false;
        var defender = state.Defense?.Defenders.FirstOrDefault(d => d.PlayerId == _localId);
        bool finished = state.MatchEnded || defender?.LivesRemaining == 0;
        if (!finished && !leaving) return false;
        var profile = Accounts.Profile;
        bool account = state.RewardRunId != null && Accounts.SignedIn && profile != null;
        int expected = !account ? 0 : defender != null
            ? Math.Min(DefenseRules.RewardLimit, (int)((float)defender.ActiveSeconds / DefenseRules.RewardInterval))
            : RoundPresentation.IsWinner(state, _localId) ? 1 : 0;
        DefenseItemSnapshot[] temporary = finished && defender != null ? defender.Items : [];
        if (expected == 0 && temporary.Length == 0)
        {
            if (state.MatchEnded) _lootRun = run;
            return false;
        }
        _lootAcknowledgedPending = false;
        _lootRun = run; _temporaryLoot = temporary; _lootOwner = profile?.Uid ?? "";
        _survivalLoot = defender != null; _lootExpected = expected; _lootAttempts = 0;
        _readingLoot = false; _lootWait = .5;
        _lootPanel = new(); _ui.AddChild(_lootPanel);
        _lootPanel.Build(CloseLoot, () => LeaveMatch(quitting), () => { _lootAttempts = 0; RequestLoot(); }, quitting);
        RefreshLootRows(); StopInput(); SynchronizeDefenseInterface(); UpdateTouchVisibility();
        return true;
    }

    private void RefreshLootRows()
    {
        _lootProfile = Accounts.Profile;
        EquipmentItem[] items = _lootProfile?.Uid == _lootOwner && _lootRun != null && _lootExpected > 0
            ? RewardRules.MatchItems(_lootProfile, _lootRun, _survivalLoot) : [];
        _lootSeen = items.Length;
        _lootPanel!.Present(items, _temporaryLoot);
        UpdateLootStatus();
    }

    private void UpdateLootStatus()
    {
        bool missing = _lootSeen < _lootExpected;
        bool full = _lootProfile?.Items.Length >= EquipmentCatalogue.InventoryLimit;
        string status = !missing ? "" : full ? "Inventario lleno. Las piezas que no caben se convierten en oro."
            : _lootAttempts < 3 || _readingLoot ? "Comprobando la entrega de las recompensas…"
            : "Quedan recompensas sin confirmar. Puedes actualizar el inventario o continuar.";
        _lootPanel!.SetStatus(status, missing && !_readingLoot && _lootAttempts >= 3);
    }

    private void RequestLoot()
    {
        if (!ViewingLoot || _readingLoot || _lootSeen >= _lootExpected) return;
        var panel = _lootPanel!;
        _readingLoot = true; _lootAttempts++; UpdateLootStatus();
        _ = ReadLoot(panel);
    }

    private async Task ReadLoot(MatchLootPanel panel)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
        limit.CancelAfter(TimeSpan.FromSeconds(6));
        try
        {
            if (Accounts.SignedIn && Accounts.Profile?.Uid == _lootOwner)
                await Accounts.Refresh(limit.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) { }
        catch (Exception error) { Diagnostics.Warn("loot.refresh", "No se pudo consultar el botín.", error); }
        Post(() =>
        {
            if (!ReferenceEquals(panel, _lootPanel) || !ViewingLoot) return;
            _readingLoot = false; _lootWait = _lootAttempts * 1.5;
            if (!ReferenceEquals(_lootProfile, Accounts.Profile)) { SaveAccountCache(); RefreshLootRows(); }
            else UpdateLootStatus();
        });
    }
}
