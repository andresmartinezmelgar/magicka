using Arcana.Core;
using Godot;

namespace Arcana.Client;

public partial class RoomLobby
{
    public void SetBusy(bool busy)
    {
        _busy = busy; foreach (var b in _buttons) b.Disabled = busy;
        _list.Disabled = busy;
        _roomName.Editable = _roomPassword.Editable = _joinPassword.Editable =
            _serverPasswordEntry.Editable = !busy;
        _mode.Disabled = _map.Disabled = _friendly.Disabled = _teamChoice.Disabled = busy;
        _bestOf.Disabled = busy || (GameMode)_mode.GetSelectedId() == GameMode.Arena;
        _score.Editable = _tickets.Editable = !busy;
        _bots.Disabled = busy || _capacity.GetSelectedId() == 1;
        _capacity.Disabled = busy || (GameMode)_mode.GetSelectedId() == GameMode.Duel;
        ShowCreationObjective();
        UpdateActionStates();
    }

    public void ShowError(string error)
    {
        error = PvpServer.DisplayText(error);
        SetBusy(false);
        _status.Text = error;
        _status.AddThemeColorOverride("font_color", Ui.Red);
        // El error de conexión se muestra AQUÍ, no en el launcher oculto detrás.
        if (error.Contains("Contraseña de la sala", StringComparison.OrdinalIgnoreCase))
        {
            _roomKey.Show();
            if (!Ui.IsMobile) _joinPassword.GrabFocus();
        }
        else if (error.Contains("Contraseña del servidor", StringComparison.OrdinalIgnoreCase))
        {
            _serverPasswordRequired = true;
            _serverKey.Show();
            if (!Ui.IsMobile) _serverPasswordEntry.GrabFocus();
        }
    }

    private void Loading(string text) { SetBusy(true); _status.Text = text; _status.AddThemeColorOverride("font_color", Ui.Muted); }

    private async void Refresh()
    {
        if (_busy) return;
        Loading("Consultando salas…");
        try
        {
            string target = UsesPvpDirectory ? await PublicAccountServer.Resolve(PublicAccountServer.Project, _lifetime.Token) : _address;
            RoomDirectory directory = await RoomBrowser.ListAsync(target, _lifetime.Token);
            // Al descubrir por LAN un servidor que requiere Firebase, sustituir
            // automáticamente su ws:// por la WSS publicada. Así tanto Entrar
            // como Crear sala usan HTTPS y no transmiten claves por LAN.
            var endpoint = ArenaConnection.Address(target);
            if (directory.Server.RewardsAvailable && endpoint.Scheme == "ws" && !endpoint.IsLoopback &&
                _main.Accounts.IsDirectFirebaseSession)
            {
                (target, directory) = await PublicAccountServer.ForInstance(directory.Server, _lifetime.Token);
            }
            string secureTarget = target;
            RoomDirectory result = directory;
            _main.Post(() =>
            {
                if (!Active) return;
                _serverStarting = false;
                _address = secureTarget;
                _directoryHeading = "SALAS  /  " + PvpServer.DisplayText(result.Server.Name);
                if (!_createPane.Visible) _heading.Text = _directoryHeading;
                _roomAvailability = result.Availability;
                if (UsesPvpDirectory) _main.ApplyGameAvailability(result.Availability);
                string? previous = Selected()?.Id; _rooms = result.Rooms.Where(r => RoomAvailability.OnlineEnabled && RoomAvailability.Allows(r.Mode, r.Map)).ToArray();
                _serverPasswordRequired = result.Server.PasswordRequired;
                _rewardsConfigured = result.Server.RewardsAvailable;
                UpdateRewardsHint();
                int at = Array.FindIndex(_rooms, r => r.Id == previous);
                if (at >= 0) _roomPageStart = at / VisibleRoomsPerPage * VisibleRoomsPerPage;
                else _roomPageStart = 0;
                ShowRoomPage(_roomPageStart);
                if (at >= 0)
                {
                    _list.Select(at - _roomPageStart);
                    Callable.From(_list.RevealSelection).CallDeferred();
                }
                ShowObjective();
                SetBusy(false);
                _status.Text = _rewardsConfigured && !_main.Accounts.IsDirectFirebaseSession
                    ? "Inicia sesión con Google en Mi perfil para entrar en este servidor con recompensas."
                    : secureTarget.StartsWith("wss://", StringComparison.OrdinalIgnoreCase) ? "Conexión segura" : "";
            });
        }
        catch (Exception e) { Failure(e); }
    }

    private void ShowRoomPage(int requestedStart)
    {
        _roomPageStart = Math.Clamp(requestedStart, 0,
            Math.Max(0, (_rooms.Length - 1) / VisibleRoomsPerPage * VisibleRoomsPerPage));
        _list.Clear();
        _emptyRooms.Visible = _rooms.Length == 0;
        foreach (var room in _rooms.Skip(_roomPageStart).Take(VisibleRoomsPerPage))
            _list.AddItem($"{room.Name}{(room.PasswordRequired ? " · CON CLAVE" : "")}  ·  {Ui.ModeName(room.Mode)}  ·  {ArenaMap.Get(room.Map).Name}  ·  {room.Players}/{room.MaxPlayers} plazas" +
                (room.Mode == GameMode.Defense ? " · " + SurvivalDifficulties.Name(room.SurvivalDifficulty) : "") +
                " · " + RoomState(room));
        if (_list.ItemCount > 0) _list.Select(0);
        if (_roomPageLabel != null) ((Control)_roomPageLabel.GetParent()).Visible = _rooms.Length > VisibleRoomsPerPage;
        if (_roomPageLabel != null) _roomPageLabel.Text = _rooms.Length == 0
            ? "0 salas"
            : $"{_roomPageStart + 1}–{Math.Min(_rooms.Length, _roomPageStart + VisibleRoomsPerPage)} / {_rooms.Length}";
        ShowObjective();
    }

    private RoomInfo? Selected()
    {
        int index = _list.SelectedIndex >= 0 ? _roomPageStart + _list.SelectedIndex : -1;
        return index >= 0 && index < _rooms.Length ? _rooms[index] : null;
    }

    public void OpenCreation() => SwitchPane(true);

    private void Join()
    {
        if (_serverStarting) { ShowStartup(); return; }
        if (_busy) return;
        var room = Selected(); if (room == null) { ShowError("Selecciona una sala."); return; }
        if (room.InProgress && room.BestOf > 1) { ShowError("Esta serie está en curso. Actualiza las salas para entrar en la siguiente."); return; }
        if (room.Players >= room.MaxPlayers) { ShowError("La sala está llena. Crea otra o actualiza la lista."); return; }
        if (_serverPasswordRequired && _serverPassword.Length == 0)
        {
            ShowError("Falta la contraseña del servidor. Es distinta de la de la sala.");
            return;
        }
        string roomPassword = _joinPassword.Text;
        if (room.PasswordRequired && roomPassword.Length == 0)
        {
            ShowError("Falta la contraseña de la sala. Usa la clave con la que se creó.");
            return;
        }
        string serverPassword = _serverPasswordEntry.Text;
        int team = Ui.SelectedTeam(_teamChoice);
        void EnterRoom()
        {
            if (!Active || _busy || !_main.CanStartRegularMatch()) return;
            Loading("Entrando en " + room.Name + "…");
            _ = _main.ConnectOnline(_address, _playerName, team,
                serverPassword, room.Id, roomPassword, _wizardType, error => { if (Active) ShowError(error); });
        }
        if (!_main.RequireSurvivalOverview(room.Mode, EnterRoom)) EnterRoom();
    }

    private void Create()
    {
        if (_serverStarting) { ShowStartup(); return; }
        if (_busy || !_creationAvailable || !RoomAvailability.OnlineEnabled) return;
        if (string.IsNullOrWhiteSpace(_roomName.Text))
        { ShowError("Introduce un nombre para la sala."); return; }
        if (_serverPasswordRequired && _serverPasswordEntry.Text.Length == 0)
        { ShowError("Falta la contraseña del servidor. Es distinta de la de la sala."); return; }
        int team = Ui.SelectedTeam(_teamChoice);
        var request = new CreateRoomRequest { Name = _roomName.Text, Mode = (GameMode)_mode.GetSelectedId(), Map = (ArenaMapId)_map.GetSelectedId(),
            MaxPlayers = _capacity.GetSelectedId(), Bots = _bots.GetSelectedId(), FriendlyFire = _friendly.ButtonPressed,
            BotDifficulty = (BotDifficulty)_botDifficulty.GetSelectedId(),
            ScoreLimit = (int)_score.Value, Tickets = (int)_tickets.Value,
            BestOf = (GameMode)_mode.GetSelectedId() is GameMode.Arena or GameMode.Defense ? 1 : _bestOf.GetSelectedId(),
            DefenseFlow = DefenseFlow.Continuous, SurvivalDifficulty = (SurvivalDifficulty)_survivalDifficulty.GetSelectedId(),
            Password = _roomPassword.Text, ServerPassword = _serverPasswordEntry.Text };
        if (!_main.RequireSurvivalOverview(request.Mode, () => CreateRoom(request, team))) CreateRoom(request, team);
    }

    private async void CreateRoom(CreateRoomRequest request, int team)
    {
        if (!Active || _busy || !RoomAvailability.OnlineEnabled || !_main.CanStartRegularMatch()) return;
        var attempt = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
        _creationRequest = attempt;
        var token = attempt.Token;
        Loading("Creando sala…");
        try
        {
            string target = UsesPvpDirectory ? await PublicAccountServer.Resolve(PublicAccountServer.Project, token) : _address;
            string accountToken = await _main.AccountTokenForRoomServer(target, token);
            var room = await RoomBrowser.CreateAsync(target, request, token, accountToken);
            _main.Post(() =>
            {
                if (!Active || _creationRequest != attempt || token.IsCancellationRequested) return;
                _address = target;
                Loading("Entrando en " + room.Name + "…");
                _ = _main.ConnectOnline(_address, _playerName, team, request.ServerPassword,
                    room.Id, request.Password, _wizardType, error =>
                    {
                        if (!Active || _creationRequest != attempt || token.IsCancellationRequested) return;
                        FinishCreation();
                        // Ya existe: reintentar la entrada, no crear otra sala idéntica.
                        SwitchPane(false);
                        _rooms = _rooms.Where(existing => existing.Id != room.Id).Append(room).ToArray();
                        int at = _rooms.Length - 1;
                        ShowRoomPage(at / VisibleRoomsPerPage * VisibleRoomsPerPage);
                        _list.Select(at - _roomPageStart);
                        ShowObjective();
                        _joinPassword.Text = request.Password;
                        ShowError("Sala creada. No se pudo entrar: " + error);
                    }, recovery: token);
            });
        }
        catch (Exception e)
        {
            if (token.IsCancellationRequested) return;
            _main.Post(() =>
            {
                if (!Active || _creationRequest != attempt) return;
                FinishCreation();
                Failure(e);
            });
        }
    }

    private void Failure(Exception e)
    {
        if (_lifetime.IsCancellationRequested) return;
        if (e is ServerStartingException)
        {
            _main.Post(() =>
            {
                if (!Active) return;
                _serverStarting = true; _startupMessage = PvpServer.DisplayText(e.Message); ShowStartup();
                if (!_startupRetry) { _startupRetry = true; _ = RetryAfterStartup(); }
            });
            return;
        }
        Diagnostics.Warn("lobby.operation_failed", "Fallo en la gestión de salas.", e);
        string message = e is InvalidOperationException or ArgumentException ? e.Message
            : "No se pudo consultar el servidor. Comprueba la conexión a Internet y reintenta.";
        _main.Post(() => { if (Active) ShowError(message); });
    }

    private void ShowStartup()
    {
        SetBusy(false); _status.Text = _startupMessage; _status.AddThemeColorOverride("font_color", Ui.Gold);
    }

    private async Task RetryAfterStartup()
    {
        try
        {
            await Task.Delay(2000, _lifetime.Token);
            _main.Post(() => { _startupRetry = false; if (Active && _serverStarting && !_busy) Refresh(); });
        }
        catch (OperationCanceledException) { }
    }

    private void FinishCreation(bool cancel = false)
    {
        var attempt = _creationRequest;
        _creationRequest = null;
        if (attempt == null) return;
        if (cancel) attempt.Cancel();
        attempt.Dispose();
    }

    internal void Back()
    {
        if (!_createPane.Visible) { Close(); return; }
        // Un retroceso durante la creación invalida tanto la respuesta HTTP
        // como la conexión tardía. Nunca se entra en una partida desde la lista.
        bool cancelCreation = _creationRequest != null;
        if (cancelCreation)
        {
            FinishCreation(cancel: true);
            _main.CancelPendingConnection();
            SetBusy(false);
        }
        SwitchPane(false);
        if (cancelCreation) Refresh();
    }

    internal void Dismiss()
    {
        if (IsQueuedForDeletion()) return;
        _lifetime.Cancel();
        FinishCreation(cancel: true);
        _main.CancelPendingConnection();
        QueueFree();
    }

    private void Close()
    {
        Dismiss();
        _onClose?.Invoke();
    }

    public override void _ExitTree()
    {
        GetViewport().SizeChanged -= UpdateRoomResponsive;
        _lifetime.Cancel();
        FinishCreation(cancel: true);
        _lifetime.Dispose();
    }
}
