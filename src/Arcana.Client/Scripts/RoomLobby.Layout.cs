using Arcana.Core;
using Godot;

namespace Arcana.Client;

public partial class RoomLobby
{
    private void UpdateRoomResponsive()
    {
        if (_roomFormGrid == null) return;
        float width = GetViewport().GetVisibleRect().Size.X - (Ui.IsMobile ? 65 : 115);
        _roomFormGrid.Columns = ResponsiveLayout.Columns(_roomFormGrid.Size.X > 0 ? _roomFormGrid.Size.X : width, 260, 3, 18);
        bool compact = GetViewport().GetVisibleRect().Size.Y <= 600 || width < 720;
        if (_mobileListActions != null)
            _mobileListActions.Columns = ResponsiveLayout.Columns(width, compact ? 110 : 175, 4, 12);
        if (_mobileCreateActions != null)
            _mobileCreateActions.Columns = ResponsiveLayout.Columns(width, compact ? 160 : Ui.IsMobile ? 195 : 230, 2, 12);
        foreach (var group in new[] { _mobileListActions, _mobileCreateActions })
            if (group != null)
                foreach (var button in group.GetChildren().OfType<Button>())
                {
                    button.CustomMinimumSize = new(0, compact ? Ui.IsMobile ? 60 : 48 : Ui.IsMobile ? 66 : 48);
                    button.AddThemeFontSizeOverride("font_size", compact ? 16 : 20);
                    button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                }
        if (_status != null)
        {
            _status.CustomMinimumSize = new(0, compact ? 0 : 36);
            _status.AddThemeFontSizeOverride("font_size", compact ? 14 : 15);
        }
    }

    private static SpinBox Number(int min, int max, int value) => new() { MinValue = min, MaxValue = max,
        Value = value, Step = 1, CustomMinimumSize = new(0, 40), SizeFlagsHorizontal = SizeFlags.ExpandFill };

    private static OptionButton NumberChoice(string name, int min, int max, int selected)
    {
        var choice = new ScrollOptionButton { Name = name, CustomMinimumSize = new(0, 42),
            SizeFlagsHorizontal = SizeFlags.ExpandFill };
        SetNumberChoices(choice, min, max, selected);
        return choice;
    }

    private static void SetNumberChoices(OptionButton choice, int min, int max, int selected)
    {
        selected = Math.Clamp(selected, min, max);
        if (choice.ItemCount != max - min + 1 || choice.GetItemId(0) != min)
        {
            choice.Clear();
            for (int value = min; value <= max; value++) choice.AddItem(value.ToString(), value);
        }
        choice.Select(choice.GetItemIndex(selected));
    }

    private void SyncBotChoices()
    {
        int maximumBots = Math.Max(0, _capacity.GetSelectedId() - 1);
        SetNumberChoices(_bots, 0, maximumBots, _bots.GetSelectedId());
        // La capacidad cambia también directamente desde el desplegable, sin
        // pasar por ShowCreationObjective. Mantener opciones y disponibilidad juntas.
        _bots.Disabled = _busy || maximumBots == 0;
        UpdateBotDifficulty();
    }

    private static void Row(GridContainer grid, string title, Control control)
    {
        var field = new VBoxContainer { Name = "RoomField" + control.GetClass(), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        field.AddThemeConstantOverride("separation", 4);
        grid.AddChild(field);
        var label = Ui.Label(title, 15, Ui.Muted);
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        field.AddChild(label);
        control.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (control is OptionButton choice)
        {
            choice.FitToLongestItem = false;
            choice.ClipText = true;
            choice.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        }
        if (control is CheckBox check) check.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        field.AddChild(control);
    }

    private Button ActionButton(Node parent, string text, Action action, bool primary = false)
    {
        var button = Ui.Button(text, action, primary); button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        parent.AddChild(button); _buttons.Add(button);
        return button;
    }

    internal static bool CanEnter(RoomInfo? room) => room != null &&
        room.Players < room.MaxPlayers && !(room.InProgress && room.BestOf > 1);

    private static string RoomState(RoomInfo room) =>
        room.Players >= room.MaxPlayers ? "LLENA" :
        room.InProgress && room.BestOf > 1 ? "SERIE EN CURSO" : "DISPONIBLE";

    private void UpdateActionStates()
    {
        bool online = RoomAvailability.OnlineEnabled;
        _list.Visible = _rooms.Length != 0;
        _emptyRooms.Visible = !_busy && _rooms.Length == 0;
        _emptyRooms.Text = online && _creationAvailable && !_serverStarting
            ? "No hay salas disponibles. Pulsa «Crear sala» para abrir una partida."
            : "No hay salas disponibles en este momento.";
        if (_enterButton != null)
            _enterButton.Disabled = _busy || _serverStarting || !online || !CanEnter(Selected());
        if (_createButton != null)
            _createButton.Disabled = _busy || _serverStarting || !online || !_creationAvailable;
        if (_confirmCreateButton != null)
            _confirmCreateButton.Disabled = _busy || _serverStarting || !online || !_creationAvailable;
        if (_roomPagePrevious != null) _roomPagePrevious.Disabled = _busy || _roomPageStart == 0;
        if (_roomPageNext != null) _roomPageNext.Disabled = _busy || _roomPageStart + VisibleRoomsPerPage >= _rooms.Length;
    }

    private void SwitchPane(bool create)
    {
        if (create && _serverStarting) { ShowStartup(); return; }
        _heading.Text = create ? "CREAR SALA" : _directoryHeading;
        _listPane.Visible = !create;
        _createPane.Visible = create;
        UpdateTeamChoice();
        if (_mobileListActions != null) _mobileListActions.Visible = !create;
        if (_mobileCreateActions != null) _mobileCreateActions.Visible = create;
        if (_mobileScroll != null) _mobileScroll.ScrollVertical = 0;
        if (!_busy && !_serverStarting) _status.Text = "";
        UpdateActionStates();
    }

    private void ShowObjective()
    {
        var room = Selected();
        // Evita reutilizar sin querer la clave de otra sala tras cambiar de selección.
        if ((room?.Id ?? "") != _selectedRoomId)
        {
            _selectedRoomId = room?.Id ?? "";
            if (_joinPassword != null) _joinPassword.Text = "";
        }
        _roomKey.Visible = room?.PasswordRequired == true;
        _serverKey.Visible = _serverPasswordRequired;
        UpdateTeamChoice();
        _objective.Visible = room != null;
        _objective.Text = room == null ? "" : MatchRules.Objective(room.Mode, room.ScoreLimit, room.Tickets, room.Map) +
            (room.Mode == GameMode.Defense ? "\n" + SurvivalDifficulties.Description(room.SurvivalDifficulty) : "") +
            (room.Bots > 0 ? $"\nDificultad de los bots: {BotDifficulties.Name(room.BotDifficulty)}" : "") +
            (!CanEnter(room) ? "\n" + (room.Players >= room.MaxPlayers ? "Sala llena." : "Serie en curso; espera a que termine.") : "");
        UpdateActionStates();
    }

    private void UpdateBotDifficulty()
    {
        ((Control)_botDifficulty.GetParent()).Visible = _bots.GetSelectedId() > 0;
        _botDifficulty.Disabled = _busy;
    }

    private void UpdateTeamChoice()
    {
        GameMode? mode = _createPane.Visible ? (GameMode)_mode.GetSelectedId() : Selected()?.Mode;
        ((Control)_teamChoice.GetParent()).Visible = mode is GameMode.Warfare or GameMode.Duel;
        _teamChoice.Disabled = _busy || mode == GameMode.Defense;
    }

    private void UpdateRewardsHint()
    {
        if (_rewardHint == null) return;
        _rewardHint.Text = !_rewardsConfigured
            ? "Este servidor no concede recompensas."
            : (GameMode)_mode.GetSelectedId() == GameMode.Defense
                ? "Defensa: un objeto cada cinco minutos activos por humano con Google, hasta cuatro. Los bots aliados están permitidos."
                : _bots.GetSelectedId() > 0
                ? "SIN RECOMPENSAS: las partidas con IA no conceden premios."
                : (GameMode)_mode.GetSelectedId() == GameMode.Arena
                    ? "Sin premios por equipos: selecciona Guerra o Duelo para recompensas PvP."
                    : "Al finalizar la serie: 50 oro por victoria, 25 por derrota y bonos equipados. Botín para el ganador. Google, equipos humanos equilibrados (1v1–4v4) y 15 s activos.";
    }

    private void ShowCreationObjective(bool favorMap = false)
    {
        _creationAvailable = GameChoiceLists.Apply(_mode, _map, RoomAvailability, favorMap);
        UpdateActionStates();
        if (!_creationAvailable)
        {
            _creationObjective.Text = "No hay nuevas partidas disponibles.";
            ((Control)_survivalDifficulty.GetParent()).Hide();
            ((Control)_botDifficulty.GetParent()).Hide();
            return;
        }
        var mode = (GameMode)_mode.GetSelectedId(); var map = (ArenaMapId)_map.GetSelectedId();
        var definition = ArenaMap.Get(map);
        ((Control)_survivalDifficulty.GetParent()).Visible = mode == GameMode.Defense;
        _survivalDifficulty.Disabled = _busy;
        SetNumberChoices(_capacity, mode == GameMode.Defense ? 1 : 2,
            mode == GameMode.Duel ? 2 : mode == GameMode.Defense ? 4 : 16, _capacity.GetSelectedId());
        SyncBotChoices();
        _bestOf.Disabled = _busy || mode is GameMode.Defense or GameMode.Arena;
        UpdateTeamChoice();
        ((Control)_capacity.GetParent()).Visible = mode != GameMode.Duel;
        ((Control)_bestOf.GetParent()).Visible = mode is GameMode.Duel or GameMode.Warfare;
        ((Control)_friendly.GetParent()).Visible = mode is GameMode.Duel or GameMode.Warfare;
        ((Control)_tickets.GetParent()).Visible = mode == GameMode.Warfare &&
            definition.HoldSeconds == 0 && !definition.SequentialCapture;
        ((Control)_score.GetParent()).Visible = mode is GameMode.Duel or GameMode.Arena;
        _friendly.Disabled = _busy || mode == GameMode.Defense;
        if (mode == GameMode.Defense) _friendly.ButtonPressed = false;
        if (mode == GameMode.Defense) _bestOf.Select(0);
        _capacity.Disabled = _busy || mode == GameMode.Duel;
        _tickets.Editable = !_busy && mode == GameMode.Warfare && definition.HoldSeconds == 0 && !definition.SequentialCapture;
        _score.Editable = !_busy && mode is GameMode.Duel or GameMode.Arena;
        _creationObjective.Text = MatchRules.Objective(mode, (int)_score.Value, (int)_tickets.Value, map);
        UpdateRewardsHint();
    }
}
