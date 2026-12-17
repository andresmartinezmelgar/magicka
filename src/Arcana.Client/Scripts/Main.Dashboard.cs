using Arcana.Core;

namespace Arcana.Client;

public partial class Main
{
    private readonly Dictionary<string, DashboardRunReport> _dashboardPending = new(StringComparer.Ordinal);
    private string _dashboardUid = "", _dashboardRun = "";
    private bool _dashboardSending;
    private readonly Queue<DashboardSample> _samples = new();
    private double _sampleClock, _recoverySeconds;
    private int _drops, _resumes, _reductions;
    private bool _reduced;
    private string? _sampleRun;
    private long _lostAt;

    private void ObserveSession(double delta)
    {
        if (!_playing || _connection?.Latest is not { StatisticsRunId: { } run } state || state.WaitingForPlayers) return;
        if (_sampleRun != run)
        {
            _samples.Clear(); _sampleRun = run; _reduced = false;
            _sampleClock = 2; _drops = _resumes = _reductions = 0; _lostAt = 0; _recoverySeconds = 0;
            _connection.ResetDashboardPing();
        }
        if (state.MatchEnded) return;
        bool reduced = !SpellEffectQuality.Policy.Enhanced;
        if (reduced && !_reduced) _reductions++;
        _reduced = reduced;
        _sampleClock += delta;
        if (_sampleClock < 2) return;
        _sampleClock = 0;
        if (_samples.Count == 240) _samples.Dequeue();
        var ping = _connection.PingMilliseconds;
        _samples.Enqueue(new((int)state.Time, Math.Clamp((int)Godot.Engine.GetFramesPerSecond(), 0, 2000),
            ping is >= 0 and <= 60000 ? Math.Round(ping.Value, 1) : null, reduced));
    }
    private DashboardPerformance PerformanceSummary() => new(
        Godot.OS.HasFeature("android") ? "android" : Godot.OS.HasFeature("windows") ? "windows" : "other",
        _drops, _resumes, Math.Round(_recoverySeconds, 2), _reductions, _samples.ToArray());

    private double _dashboardClock = 15;

    private void TickDashboard(double delta)
    {
        string uid = Accounts.Profile?.Uid ?? "";
        if (_dashboardUid != uid)
        {
            _dashboardPending.Clear(); _dashboardUid = uid; _dashboardRun = "";
        }
        if (_statisticsOutbox == null || !CanViewMatchStatistics || !Accounts.IsDirectFirebaseSession || TutorialActive) return;
        ObserveSession(delta);
        _dashboardClock += delta;
        if (_dashboardClock < 15) return;
        _dashboardClock = 0;
        if (_playing)
        {
            var report = _practice?.MatchStatistics(_practice.MatchEnded ? MatchRecordStatus.Completed : MatchRecordStatus.Playing)
                ?? _connection?.LatestStatistics;
            if (report != null) CaptureDashboard(report);
        }
        TrySendDashboard();
    }

    private void CaptureDashboard(MatchStatisticsReport report)
    {
        if (_statisticsOutbox == null || !CanViewMatchStatistics || !Accounts.IsDirectFirebaseSession || TutorialActive || report.Revision < 1) return;
        var world = _connection?.Latest ?? _snapshot;
        if (world == null || world.WaitingForPlayers || world.Mode != report.Mode || world.Map != report.Map || world.StatisticsRunId != report.RunId) return;
        if (_dashboardRun != report.RunId)
        {
            _dashboardRun = report.RunId;

        }
        // Los snapshots del servidor y sus estadísticas deben corresponder a la misma ronda.
        // Al acabar se solicita el informe final existente, nunca se inventa una victoria.
        if (world.MatchEnded && report.Status == MatchRecordStatus.Playing) return;
        var telemetry = DashboardRunReport.Capture(report, world, _localId, _connection?.DashboardPing) with
        { Performance = report.RunId == _sampleRun ? PerformanceSummary() : null };
        if (_dashboardPending.TryGetValue(report.RunId, out var previous) &&
            (previous.Status == MatchRecordStatus.Completed && report.Status != MatchRecordStatus.Completed || previous.Revision > report.Revision)) return;
        if (_dashboardPending.Count >= 8 && !_dashboardPending.ContainsKey(report.RunId))
            _dashboardPending.Remove(_dashboardPending.Keys.First());
        _dashboardPending[report.RunId] = telemetry;
        if (report.Status != MatchRecordStatus.Playing) TrySendDashboard();
    }

    private void TrySendDashboard()
    {
        if (_dashboardSending || _dashboardPending.Count == 0 || !CanViewMatchStatistics || !Accounts.IsDirectFirebaseSession) return;
        var pending = _dashboardPending.First();
        string uid = Accounts.Profile?.Uid ?? "";
        _dashboardSending = true;
        _ = SendDashboard(pending.Key, pending.Value, uid);
    }

    private async Task SendDashboard(string id, DashboardRunReport report, string uid)
    {
        bool sent = false;
        try { await Accounts.UploadDashboardTelemetry(report, _lifetime.Token).ConfigureAwait(false); sent = true; }
        catch (Exception error) when (error is IOException or HttpRequestException or OperationCanceledException or InvalidOperationException or System.Text.Json.JsonException or UnauthorizedAccessException) { }
        finally
        {
            Post(() =>
            {
                _dashboardSending = false;
                if (sent && uid == _dashboardUid && _dashboardPending.TryGetValue(id, out var latest) && ReferenceEquals(latest, report))
                    _dashboardPending.Remove(id);
            });
        }
    }
}
