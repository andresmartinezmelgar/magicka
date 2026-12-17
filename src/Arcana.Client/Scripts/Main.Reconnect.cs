using Arcana.Core;

namespace Arcana.Client;

public partial class Main
{
    private bool _reconnecting;
    private CancellationTokenSource? _reconnectLifetime;
    private LoadingScreen? _reconnectScreen;
    private const int ReconnectAttemptWindow = 40;
    private long _reconnectDeadline, _wakeProbeUntil;
    private WorldSnapshot? _wakeSnapshot;

    private void ProbeAfterWake()
    {
        if (_reconnecting)
        {
            // El tiempo con la aplicación suspendida no consume los intentos locales.
            _reconnectDeadline = System.Environment.TickCount64 + ReconnectAttemptWindow * 1000L;
            return;
        }
        if (_connection is not { Connected: true } current || (!_playing && !Loading)) return;
        _wakeSnapshot = current.Latest;
        _wakeProbeUntil = System.Environment.TickCount64 + 2000;
        current.RequestPing();
    }

    private void CheckConnectionHealth()
    {
        long now = System.Environment.TickCount64;
        if (_reconnecting)
        {
            if (now >= _reconnectDeadline) _reconnectLifetime?.Cancel();
            return;
        }
        if (_wakeSnapshot == null) return;
        if (_connection is not { Connected: true } current || !ReferenceEquals(current.Latest, _wakeSnapshot))
        { _wakeSnapshot = null; return; }
        if (now < _wakeProbeUntil) return;
        _wakeSnapshot = null;
        current.ReconnectAfterStall();
    }
    private void CancelReconnect()
    {
        _reconnectLifetime?.Cancel(); _reconnectLifetime = null;
        _reconnecting = false; _reconnectScreen?.QueueFree(); _reconnectScreen = null;
    }
    private async Task RecoverConnection(ArenaConnection lost, string address, string name, int team, string password,
        string roomId, string roomPassword, WizardType wizardType, string reason)
    {
        if (_connection != lost || _reconnecting) return;
        bool ongoingSeries = _snapshot is { BestOf: > 1, SeriesWins: { Length: 2 } } series &&
            series.SeriesWins.All(wins => wins < MatchSeries.WinsNeeded(series.BestOf));
        if (_snapshot?.MatchEnded == true && !ongoingSeries)
        {
            if (Loading) { ReturnToLauncher(reason); return; }
            _touch?.Reset();
            _hud?.ActionNotice("La partida ha terminado. Puedes consultar el resultado; vuelve al menú para empezar otra.");
            return;
        }
        if (lost.ResumeToken.Length == 0 || _snapshot == null) { ReturnToLauncher(reason); return; }
        if (_sampleRun != null && _sampleRun == _snapshot.StatisticsRunId)
        { _drops++; _lostAt = System.Environment.TickCount64; }
        roomId = lost.Room?.Id ?? roomId;
        var lifetime = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
        _reconnectDeadline = System.Environment.TickCount64 + ReconnectAttemptWindow * 1000L;
        _reconnectLifetime = lifetime; _wakeSnapshot = null;
        string failure = "No se pudo recuperar la partida dentro del plazo de reconexión.";
        CancelGameLoading();
        _reconnecting = true; _playing = false; _touch?.Reset();
        _aimMarker.Hide();
        ClosePlayerEquipment(); _defensePanel?.CloseShop();
        _pause.Hide(); _help.Hide(); _waitingPanel?.Hide(); _touch?.Hide();
        _lastDefenseInterface = null;
        _reconnectScreen = new LoadingScreen(); _ui.AddChild(_reconnectScreen);
        _reconnectScreen.Build("Restableciendo la conexión", () => ReturnToLauncher());
        _reconnectScreen.UpdateProgress(0, "Se conserva tu personaje. La partida continúa en el servidor.");
        try
        {
            int tries = 0;
            while (!lifetime.IsCancellationRequested)
            {
                if (_applicationSuspended) { await Task.Delay(250, lifetime.Token); continue; }
                _reconnectScreen?.UpdateProgress(0, $"Recuperando tu personaje · intento {++tries}");
                var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
                await ConnectOnline(address, name, team, password, roomId, roomPassword, wizardType,
                    message => completion.TrySetResult(message), lost.ResumeToken, () => completion.TrySetResult(""), lifetime.Token);
                string result = await completion.Task.WaitAsync(lifetime.Token);
                if (result.Length == 0) return;
                if (result == Protocol.ResumeExpired) { failure = result; break; }
                await Task.Delay(Math.Min(2000, tries * 400), lifetime.Token);
            }
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (ReferenceEquals(_reconnectLifetime, lifetime))
            {
                if (!Post(() => { if (ReferenceEquals(_reconnectLifetime, lifetime)) ReturnToLauncher(failure); lifetime.Dispose(); }))
                { _reconnectLifetime = null; lifetime.Dispose(); }
            }
            else lifetime.Dispose();
        }
    }
}
