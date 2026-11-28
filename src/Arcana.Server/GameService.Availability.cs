using Arcana.Core;

namespace Arcana.Server;

public sealed partial class GameService
{
    private GameAvailability _availability = new();
    private bool _availabilityLoaded = !accounts.GameEnabled;
    internal GameAvailability Availability => Volatile.Read(ref _availability);
    public void ApplyAvailability(GameAvailability value)
    {
        if (!value.Valid) throw new InvalidDataException("Configuración de juego inválida.");
        lock (_gate)
        {
            if (value.Revision >= _availability.Revision && value.Advertising.Revision >= _availability.Advertising.Revision)
                Volatile.Write(ref _availability, value);
            Volatile.Write(ref _availabilityLoaded, true);
        }
    }
    public async Task RefreshAvailability(CancellationToken token = default)
    {
        if (accounts.Repository != null) ApplyAvailability(await accounts.Repository.Availability(token));
        else if (accounts.GameEnabled && Environment.GetEnvironmentVariable("ARCANA_ACCOUNT_SERVICE_URL") is { Length: > 0 } address)
            ApplyAvailability(await GameAvailabilityClient.Read(address, token));
    }
    private bool NewGameAllowed(GameMode mode, ArenaMapId map) => Volatile.Read(ref _availabilityLoaded) &&
        Availability.OnlineEnabled && Availability.Allows(mode, map);

    private async Task PollAvailability(CancellationToken token)
    {
        if (!accounts.GameEnabled) return;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        try
        {
            do
            {
                try { await RefreshAvailability(token); }
                catch (Exception error) when (!token.IsCancellationRequested)
                { logger.LogWarning(error, "No se pudo renovar la disponibilidad del juego; se conserva la última configuración."); }
            } while (await timer.WaitForNextTickAsync(token));
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }
}
