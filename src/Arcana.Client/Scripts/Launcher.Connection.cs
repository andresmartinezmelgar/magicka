using Arcana.Core;
using Godot;

namespace Arcana.Client;

public partial class Launcher
{
    private void Remember()
    {
        _config.SetValue("player", "name", PlayerName);
        _config.SetValue("player", "wizard_type", (int)SelectedWizardType);
        _config.SetValue("player", "team", Ui.SelectedTeam(_team));
        var saved = _config.Save("user://launcher.cfg");
        if (saved != Error.Ok) Diagnostics.Warn("launcher.config_failed", "No se pudo guardar la configuración.", context:
            new Dictionary<string, object?> { ["error"] = saved });
    }

    private void Connect()
    {
        if (_busy || !_main.CanStartRegularMatch()) return;
        Remember();
        OpenRooms(PvpServer.Automatic, "");
    }

    /// <summary>
    /// La dirección pública se obtiene del directorio de Firestore.
    /// Se valida el anuncio y se comprueba que el
    /// servidor real responde antes de abrir las salas. No se guardan tokens
    /// Google ni se entregan credenciales a direcciones no verificadas.
    /// </summary>
    private async void ConnectOfficialOnline()
    {
        if (_busy || _page != 1 || !_main.CanStartRegularMatch()) return;
        if (!_main.Accounts.IsDirectFirebaseSession)
        {
            ShowError("Inicia sesión con Google en Inicio → Mi perfil antes de entrar al servidor online con recompensas.");
            return;
        }
        CancelOnlineSearch();
        var pending = new CancellationTokenSource();
        _onlineSearch = pending;
        SetBusy(true, "Buscando el servidor seguro anunciado en Firebase…");
        try
        {
            string address = await PublicAccountServer.Resolve(FirebaseProjectId, pending.Token);
            RoomDirectory rooms = await RoomBrowser.ListAsync(address, pending.Token);
            if (!rooms.Server.RewardsAvailable)
                throw new InvalidOperationException("El servidor online no tiene las recompensas activadas.");
            _main.Post(() =>
            {
                if (_onlineSearch != pending || pending.IsCancellationRequested || _page != 1) return;
                _onlineSearch = null;
                SetBusy(false);
                Remember();
                OpenRooms(address, "");
            });
        }
        catch (OperationCanceledException) when (pending.IsCancellationRequested) { }
        catch (Exception error)
        {
            Diagnostics.Warn("launcher.online_discovery_failed", "No se pudo encontrar el servidor online.", error);
            _main.Post(() =>
            {
                if (_onlineSearch != pending || pending.IsCancellationRequested || _page != 1) return;
                _onlineSearch = null;
                ShowError(error is InvalidOperationException or IOException or InvalidDataException
                    ? error.Message
                    : "No se pudo abrir el servidor online. Comprueba Internet y que el servidor tenga HTTPS y Firebase activos.");
            });
        }
        finally { pending.Dispose(); }
    }

    private void CancelOnlineSearch()
    {
        var pending = _onlineSearch;
        _onlineSearch = null;
        if (pending == null) return;
        // La tarea de búsqueda puede haber terminado y dispuesto su CTS
        // mientras el resultado espera a ser procesado en el hilo de Godot.
        try { pending.Cancel(); }
        catch (ObjectDisposedException) { }
    }

    private void OpenRooms(string address, string password)
    {
        CancelOnlineSearch(); _main.CancelPendingConnection(); CloseRooms();
        _lobby = new RoomLobby(); AddChild(_lobby);
        _lobby.Build(_main, address, password, PlayerName, Ui.SelectedTeam(_team), SelectedWizardType,
            refreshRooms: RefreshRoomsOnBuild);
    }

    public void CloseRooms()
    { if (GodotObject.IsInstanceValid(_lobby)) _lobby!.QueueFree(); _lobby = null; }

    public bool HandleBack()
    {
        if (!GodotObject.IsInstanceValid(_lobby)) { if (_page == 0) return false; OpenPage(0); return true; }
        CancelOnlineSearch(); _main.CancelPendingConnection(); CloseRooms(); SetBusy(false); return true;
    }
}
