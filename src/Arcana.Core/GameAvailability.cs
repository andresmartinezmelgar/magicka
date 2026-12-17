using System.Net.Http.Json;

namespace Arcana.Core;

/// <summary>Opciones públicas; los roles y las credenciales nunca forman parte de esta configuración.</summary>
public sealed record GameAvailability
{
    // Porcentajes sobre la curva de cada modo, congelados al crear la sala.
    public SurvivalTuning Survival { get; init; } = new();
    public long Revision { get; init; }
    public bool OnlineEnabled { get; init; } = true;
    // Campos heredados del documento de configuración de clientes anteriores.
    public bool LocalEnabled { get; init; }
    public bool PracticeEnabled { get; init; } = true;
    public GameMode[] DisabledModes { get; init; } = [];
    public ArenaMapId[] DisabledMaps { get; init; } = [];
    public AdvertisingSettings Advertising { get; init; } = new();
    public bool Allows(GameMode mode, ArenaMapId map) => Enum.IsDefined(mode) && Enum.IsDefined(map) &&
        !DisabledModes.Contains(mode) && !DisabledMaps.Contains(map) &&
        (map != ArenaMapId.Practice || PracticeEnabled) && ArenaMap.Get(map).SupportsMode(mode);
    [System.Text.Json.Serialization.JsonIgnore] public bool Valid => Survival?.Valid == true && Revision >= 0 && Revision < long.MaxValue && Advertising != null && Advertising.Revision >= 0 &&
        Advertising.Revision < long.MaxValue && DisabledModes != null && DisabledMaps != null &&
        DisabledModes.Length <= Enum.GetValues<GameMode>().Length && DisabledModes.All(Enum.IsDefined) &&
        DisabledModes.Distinct().Count() == DisabledModes.Length &&
        DisabledMaps.Length <= Enum.GetValues<ArenaMapId>().Length && DisabledMaps.All(Enum.IsDefined) &&
        DisabledMaps.Distinct().Count() == DisabledMaps.Length;
}

public static class GameAvailabilityClient
{
    private static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(8) };
    public static async Task<GameAvailability> Read(string address, CancellationToken token = default)
    {
        if (Uri.TryCreate(address, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https")
            address = new UriBuilder(uri) { Scheme = uri.Scheme == "https" ? "wss" : "ws", Port = uri.Port }.Uri.AbsoluteUri;
        var endpoint = RoomBrowser.Endpoint(address, "game/availability");
        using var response = await Http.GetAsync(endpoint, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var json = await RoomBrowser.ReadBoundedAsync(response.Content, 16384, token).ConfigureAwait(false);
        var result = Protocol.Deserialize<GameAvailability>(json);
        if (result?.Valid != true) throw new InvalidDataException("Configuración de juego inválida.");
        return result;
    }
}

public sealed record EnemyTuning(int Health = 100, int Damage = 100)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Valid => Health is >= 50 and <= 150 && Damage is >= 50 and <= 150;
}
public sealed record SurvivalTuning
{
    public EnemyTuning Easy { get; init; } = new();
    public EnemyTuning Normal { get; init; } = new();
    public EnemyTuning Hard { get; init; } = new();
    public EnemyTuning Infernal { get; init; } = new();
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Valid => Easy?.Valid == true && Normal?.Valid == true && Hard?.Valid == true && Infernal?.Valid == true;
    public EnemyTuning For(SurvivalDifficulty difficulty) => difficulty switch
    {
        SurvivalDifficulty.Easy => Easy, SurvivalDifficulty.Normal => Normal,
        SurvivalDifficulty.Hard => Hard, SurvivalDifficulty.Infernal => Infernal,
        _ => throw new ArgumentOutOfRangeException(nameof(difficulty))
    };
}
