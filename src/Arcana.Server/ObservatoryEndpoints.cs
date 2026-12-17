using System.Diagnostics;
using System.Globalization;
using Arcana.Core;

namespace Arcana.Server;

public sealed partial class FirestoreAccountRepository
{
    internal async Task<bool> IsObservatoryAdmin(string uid, CancellationToken token)
    {
        var access = await AccountConfigurationDocument(uid).GetSnapshotAsync(token);
        return access.Exists && FirestoreData.Read<AccountAccess>(access).IsAdmin;
    }
}

public sealed partial class GameService
{
    // No publicar direcciones, tokens, contraseñas, UID ni el contenido de las mochilas.
    internal object ObservatoryStatus()
    {
        lock (_gate)
        {
            var rooms = _rooms.Values.Where(r => r.Sessions.Count > 0 && r.Started && !r.World.MatchEnded &&
                r.Password.Length == 0 && settings.Password.Length == 0).Select(r => new
            {
                runId = r.World.MatchStatisticsRunId, mode = r.Options.Mode, map = r.Options.Map,
                seconds = r.World.Time, scores = r.World.Scores.ToArray(), r.World.CurrentEnemies,
                r.World.CurrentBossKills, preset = r.Options.SurvivalDifficulty,
                players = r.World.Players.Values.Select(p => new
                {
                    p.Id, p.Team, p.Bot, p.Alive, lives = r.Options.Mode == GameMode.Defense ? Math.Max(0, DefenseRules.PlayerLives - p.Deaths) : (int?)null, p.Kills, p.Deaths, wizardType = (int)p.WizardType,
                    health = Math.Max(0, (int)Math.Ceiling(p.Health)), maxHealth = (int)Math.Ceiling(p.MaxHealth)
                }).ToArray()
            }).ToArray();
            return new
            {
                version = BuildInfo.Version, connected = _sessions.Count, accepting = AcceptingNewGames,
                openRooms = _rooms.Values.Count(r => r.Password.Length == 0 && settings.Password.Length == 0 &&
                    !r.Started && r.World.Players.Count < r.Options.MaxPlayers && NewGameAllowed(r.Options.Mode, r.Options.Map) && AcceptingNewGames),
                rooms
            };
        }
    }
}

internal static class ObservatoryEndpoints
{
    private static readonly object Gate = new();
    private static readonly Queue<object> Errors = new();
    private static readonly long Start = Stopwatch.GetTimestamp();
    private static long _previousTime = Start;
    private static double _previousCpu = ProcessCpu(), _cpuPercent;
    private static double ProcessCpu()
    {
        using var process = Process.GetCurrentProcess();
        return process.TotalProcessorTime.TotalSeconds;
    }

    // Los mensajes de excepción pueden contener datos del usuario. Solo se exponen códigos y tipos.
    internal static void RecordError(string category, int code, Exception? error)
    {
        lock (Gate)
        {
            if (Errors.Count >= 30) Errors.Dequeue();
            Errors.Enqueue(new { at = DateTimeOffset.UtcNow, category, code, kind = error?.GetType().Name });
        }
    }

    private static double? Temperature()
    {
        try
        {
            const string zone = "/sys/class/thermal/thermal_zone0/temp";
            return File.Exists(zone) && int.TryParse(File.ReadAllText(zone).Trim(), CultureInfo.InvariantCulture, out var raw)
                && raw is > 0 and < 150000 ? raw / 1000d : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    private static object Health(RewardService rewards)
    {
        var temp = Temperature();
        var pending = rewards.PendingRewards();
        lock (Gate)
        {
            long now = Stopwatch.GetTimestamp();
            double elapsed = Stopwatch.GetElapsedTime(_previousTime, now).TotalSeconds;
            if (elapsed >= 1)
            {
                double cpu = ProcessCpu();
                _cpuPercent = Math.Clamp(100 * (cpu - _previousCpu) / elapsed / Environment.ProcessorCount, 0, 100);
                _previousTime = now; _previousCpu = cpu;
            }
            return new { uptime = Stopwatch.GetElapsedTime(Start).TotalSeconds, cpu = _cpuPercent,
                memoryMiB = Environment.WorkingSet / 1048576d, temperature = temp,
                pending, errors = Errors.Reverse().ToArray() };
        }
    }

    internal static void MapObservatory(this WebApplication app)
    {
        _ = Start;
        app.MapGet("/api/dashboard/status", (HttpContext context, GameService game) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return Results.Json(game.ObservatoryStatus(), Protocol.Json);
        });
        app.MapGet("/api/dashboard/login-config", (HttpContext context, AccountService accounts) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            if (!accounts.Enabled) return Results.StatusCode(503);
            var options = accounts.Options;
            return Results.Json(new { options.ProjectId, options.AuthDomain, options.ApiKey }, Protocol.Json);
        });
        app.MapGet("/api/dashboard/admin", async (HttpContext context, AccountService accounts, RewardService rewards) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            if (accounts.Repository is not FirestoreAccountRepository repo) return Results.StatusCode(503);
            var identity = await accounts.AuthenticateHttp(context);
            if (identity == null) return Results.Unauthorized();
            if (!await repo.IsObservatoryAdmin(identity.Uid, context.RequestAborted)) return Results.StatusCode(403);
            var config = await repo.Availability(context.RequestAborted);
            return Results.Json(new { config, server = Health(rewards) }, Protocol.Json);
        });
    }
}
