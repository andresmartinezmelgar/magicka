using System.Net.Http.Json;
using System.Text;

namespace Arcana.Core;

public sealed record RoomInfo(string Id, string Name, GameMode Mode, int Players, int MaxPlayers,
    int Bots, bool FriendlyFire, int ScoreLimit, int Tickets, bool PasswordRequired, ArenaMapId Map = ArenaMapId.Classic,
    int BestOf = 1, bool InProgress = false, DefenseFlow DefenseFlow = DefenseFlow.Continuous,
    SurvivalDifficulty SurvivalDifficulty = SurvivalDifficulty.Normal, BotDifficulty BotDifficulty = BotDifficulty.Normal);
public sealed record RoomDirectory(ServerInfo Server, RoomInfo[] Rooms)
{ public GameAvailability Availability { get; init; } = new(); }
public sealed record ApiError(string Error, string Code = "");
public sealed class ServerStartingException(string message) : InvalidOperationException(message);
public sealed class CreateRoomRequest
{
    public string Name { get; set; } = "Nueva sala";
    public DefenseFlow DefenseFlow { get; set; } = DefenseFlow.Continuous;
    public SurvivalDifficulty SurvivalDifficulty { get; set; } = SurvivalDifficulty.Normal;
    public string ServerPassword { get; set; } = "";
    public string Password { get; set; } = "";
    public GameMode Mode { get; set; } = GameMode.Warfare;
    public ArenaMapId Map { get; set; } = ArenaMapId.Classic;
    public int MaxPlayers { get; set; } = 8;
    public int Bots { get; set; }
    public BotDifficulty BotDifficulty { get; set; } = BotDifficulty.Normal;
    public bool FriendlyFire { get; set; } = true;
    public int ScoreLimit { get; set; } = 15;
    public int Tickets { get; set; } = 75;
    public int BestOf { get; set; } = 1;
}

public static class RoomBrowser
{
    private static readonly HttpClient Http = new() { Timeout = Timeout.InfiniteTimeSpan };
    public static Uri Endpoint(string address, string operation)
    {
        var ws = ArenaConnection.Address(address);
        string prefix = ws.AbsolutePath[..(ws.AbsolutePath.LastIndexOf('/') + 1)];
        return new UriBuilder(ws) { Scheme = ws.Scheme == "wss" ? "https" : "http",
            Port = ws.Port, Path = prefix + operation, Query = "", Fragment = "" }.Uri;
    }
    public static async Task<RoomDirectory> ListAsync(string address, CancellationToken token = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, Endpoint(address, "rooms"));
        var directory = await Request<RoomDirectory>(request, token).ConfigureAwait(false);
        LobbyValidation.Check(directory);
        return directory;
    }
    public static async Task<RoomInfo> CreateAsync(string address, CreateRoomRequest room, CancellationToken token = default, string accountToken = "")
    {
        Diagnostics.Log.ProtectSecret(room.Password); Diagnostics.Log.ProtectSecret(room.ServerPassword);
        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint(address, "rooms"))
        { Content = JsonContent.Create(room, options: Protocol.Json) };
        if (accountToken.Length > 0)
        {
            if (request.RequestUri!.Scheme != "https" && !request.RequestUri.IsLoopback)
                throw new InvalidOperationException("No se puede enviar la sesión sin HTTPS.");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accountToken);
        }
        var result = await Request<RoomInfo>(request, token).ConfigureAwait(false);
        LobbyValidation.Check(result);
        Diagnostics.Info("room.created", "Sala creada desde el cliente.", new Dictionary<string, object?> { ["roomId"] = result.Id, ["mode"] = result.Mode });
        return result;
    }
    private static async Task<T> Request<T>(HttpRequestMessage request, CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token); timeout.CancelAfter(TimeSpan.FromSeconds(7));
        try
        {
            using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token).ConfigureAwait(false);
            string json = await ReadBoundedAsync(response.Content, 64 * 1024, timeout.Token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                var error = Protocol.Deserialize<ApiError>(json);
                if (error?.Code == "server_starting") throw new ServerStartingException(error.Error);
                throw new InvalidOperationException(error?.Error ?? "El servidor rechazó la solicitud.");
            }
            return Protocol.Deserialize<T>(json) ?? throw new InvalidDataException("El servidor devolvió una respuesta inválida.");
        }
        catch (Exception e)
        {
            if (!token.IsCancellationRequested && e is not ServerStartingException) Diagnostics.Warn("http.request_failed", "Fallo al consultar el servidor.", e,
                new Dictionary<string, object?> { ["endpoint"] = request.RequestUri, ["operation"] = request.Method.Method });
            throw;
        }
    }
    public static async Task<string> ReadBoundedAsync(HttpContent content, int maximumBytes, CancellationToken token = default)
    {
        if (maximumBytes is < 1 or > 4 * 1024 * 1024) throw new ArgumentOutOfRangeException(nameof(maximumBytes));
        if (content.Headers.ContentLength > maximumBytes) throw new InvalidDataException("Respuesta del servidor demasiado grande.");
        await using var input = await content.ReadAsStreamAsync(token).ConfigureAwait(false);
        using var output = new MemoryStream(); byte[] buffer = new byte[Math.Min(maximumBytes + 1, 8192)];
        while (true)
        {
            int read = await input.ReadAsync(buffer.AsMemory(0, (int)Math.Min(buffer.Length, maximumBytes + 1 - output.Length)), token).ConfigureAwait(false);
            if (read == 0) return Encoding.UTF8.GetString(output.ToArray());
            if (output.Length + read > maximumBytes) throw new InvalidDataException("Respuesta del servidor demasiado grande.");
            output.Write(buffer, 0, read);
        }
    }
}
