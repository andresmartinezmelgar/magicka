using Arcana.Core;
using Godot;

namespace Arcana.Client;

/// <summary>Crear salas y entrar en ellas no requiere consola, archivos de configuración ni herramientas externas.</summary>
public partial class RoomLobby : Control
{
    private Main _main = null!;
    private string _address = "", _serverPassword = "", _playerName = "";
    private bool _serverPasswordRequired;
    private string _directoryHeading = "SALAS";
    private VBoxContainer _serverKey = null!, _roomKey = null!;
    private string _selectedRoomId = "";
    private OptionButton _teamChoice = null!;
    private WizardType _wizardType;
    private ElementTextLabel _objective = null!, _creationObjective = null!;
    private RoomInfo[] _rooms = [];
    private int _roomPageStart;
    private const int VisibleRoomsPerPage = 3;
    private ElementTextLabel? _roomPageLabel;
    private Button? _roomPagePrevious, _roomPageNext;
    private ScrollChoiceList _list = null!;
    private ElementTextLabel _status = null!, _heading = null!, _emptyRooms = null!;
    private LineEdit _joinPassword = null!, _serverPasswordEntry = null!, _roomName = null!, _roomPassword = null!;
    private OptionButton _mode = null!, _map = null!, _bestOf = null!, _survivalDifficulty = null!;
    private OptionButton _botDifficulty = null!;
    private GameAvailability _roomAvailability = new();
    private GameAvailability RoomAvailability => _main.GameAvailability with
    { OnlineEnabled = _main.GameAvailability.OnlineEnabled && _roomAvailability.OnlineEnabled,
      DisabledModes = _main.GameAvailability.DisabledModes.Union(_roomAvailability.DisabledModes).ToArray(),
      DisabledMaps = _main.GameAvailability.DisabledMaps.Union(_roomAvailability.DisabledMaps).ToArray() };
    private ElementTextLabel _rewardHint = null!;
    private bool _rewardsConfigured;
    private OptionButton _capacity = null!, _bots = null!;
    private SpinBox _score = null!, _tickets = null!;
    private CheckBox _friendly = null!;
    private VBoxContainer _listPane = null!, _createPane = null!;
    private GridContainer? _mobileListActions, _mobileCreateActions;
    private ScrollContainer? _mobileScroll;
    private GridContainer? _roomFormGrid;
    private readonly List<Button> _buttons = [];
    private Button? _enterButton, _createButton, _confirmCreateButton;
    private bool _creationAvailable;
    private Action? _onClose;
    private CancellationTokenSource? _creationRequest;
    private bool _serverStarting, _startupRetry;
    private string _startupMessage = "";
    private bool _busy;
    private readonly CancellationTokenSource _lifetime = new();
    internal void OpenSurvival()
    {
        int index = _mode.GetItemIndex((int)GameMode.Defense);
        if (index < 0 || !RoomAvailability.Allows(GameMode.Defense, ArenaMapId.Bastion)) return;
        _mode.Select(index);
        ShowCreationObjective();
        SwitchPane(true);
    }

    internal bool CreationOpen => _createPane.Visible;
    internal bool SurvivalSelected => _createPane.Visible && _mode.GetSelectedId() == (int)GameMode.Defense;
    internal bool UsesPvpDirectory { get; private set; }

    public void Build(Main main, string address, string password, string name, int team, WizardType wizardType,
        bool refreshRooms = true, Action? onClose = null)
    {
        _onClose = onClose;
        _main = main; UsesPvpDirectory = address == PvpServer.Automatic; _address = address; _serverPassword = password; _playerName = name; _wizardType = wizardType;
        Theme = Ui.Theme(); Ui.Full(this);
        var shade = new ColorRect { Color = Ui.ModalDim }; AddChild(shade); Ui.Full(shade);
        var safeMargin = new MarginContainer();
        AddChild(safeMargin); Ui.Full(safeMargin);
        foreach (string side in new[] { "left", "right", "top", "bottom" })
            safeMargin.AddThemeConstantOverride("margin_" + side, Ui.IsMobile ? 8 : 15);
        var panel = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill };
        var panelStyle = Ui.ModalPanel();
        panelStyle.ContentMarginTop = panelStyle.ContentMarginBottom = 8;
        panel.AddThemeStyleboxOverride("panel", panelStyle);
        safeMargin.AddChild(panel);
        var layout = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill };
        layout.AddThemeConstantOverride("separation", 5);
        panel.AddChild(layout);
        var scroll = new ContentScrollContainer { Name = "OptionALobbyContent",
            SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto };
        layout.AddChild(scroll);
        Ui.VisibleVerticalScroll(scroll);
        var fixedActions = new VBoxContainer { Name = "OptionALobbyActions" };
        fixedActions.AddThemeConstantOverride("separation", 6);
        layout.AddChild(fixedActions);
        _mobileScroll = scroll;
        var box = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; box.AddThemeConstantOverride("separation", Ui.IsMobile ? 6 : 9); scroll.AddChild(box);
        _heading = Ui.Label("SALAS", 28, Ui.Gold); _heading.AutowrapMode = TextServer.AutowrapMode.WordSmart; box.AddChild(_heading);
        // El inventario siempre queda disponible en la barra inferior fija de la opción A.
        var teamRow = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        teamRow.AddThemeConstantOverride("separation", 12); box.AddChild(teamRow);
        _heading.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        teamRow.AddChild(Ui.Label("Equipo inicial", 16, Ui.Muted));
        _teamChoice = Ui.TeamChoice(team); _teamChoice.Name = "RoomTeamChoice";
        _teamChoice.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        teamRow.AddChild(_teamChoice);
        _listPane = new VBoxContainer(); _listPane.AddThemeConstantOverride("separation", Ui.IsMobile ? 4 : 8); box.AddChild(_listPane);
        _list = new ScrollChoiceList { Name = "RoomListScroll", CustomMinimumSize = new(0, Ui.IsMobile ? 116 : 160) };
        _listPane.AddChild(_list); _list.ItemActivated += _ => Join();
        _emptyRooms = Ui.Label("No hay salas disponibles. Pulsa «Crear sala» para abrir una partida.", 15, Ui.Muted);
        _emptyRooms.HorizontalAlignment = HorizontalAlignment.Center;
        _emptyRooms.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _listPane.AddChild(_emptyRooms);
        var pages = new HBoxContainer { Visible = false };
        pages.AddThemeConstantOverride("separation", 10);
        _listPane.AddChild(pages);
        _roomPagePrevious = Ui.Button("◀  Anteriores", () => ShowRoomPage(_roomPageStart - VisibleRoomsPerPage));
        _roomPagePrevious.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _roomPagePrevious.CustomMinimumSize = new(0, Ui.IsMobile ? 48 : 44);
        pages.AddChild(_roomPagePrevious);
        _roomPageLabel = Ui.Label("", 15, Ui.Gold);
        _roomPageLabel.HorizontalAlignment = HorizontalAlignment.Center;
        _roomPageLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        pages.AddChild(_roomPageLabel);
        _roomPageNext = Ui.Button("Siguientes  ▶", () => ShowRoomPage(_roomPageStart + VisibleRoomsPerPage));
        _roomPageNext.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _roomPageNext.CustomMinimumSize = new(0, Ui.IsMobile ? 48 : 44);
        pages.AddChild(_roomPageNext);
        _objective = Ui.Label("", 15, Ui.Gold); _objective.AutowrapMode = TextServer.AutowrapMode.WordSmart; _listPane.AddChild(_objective);
        _list.ItemSelected += _ => ShowObjective();
        _serverKey = new VBoxContainer { Visible = false }; box.AddChild(_serverKey);
        _roomKey = new VBoxContainer { Visible = false }; _listPane.AddChild(_roomKey);
        var serverKeyLabel = Ui.Label("Contraseña del servidor", 14, Ui.Muted);
        serverKeyLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart; _serverKey.AddChild(serverKeyLabel);
        _serverPasswordEntry = new LineEdit
        {
            Name = "ServerPasswordInput",
            Secret = true, MaxLength = 128, Text = password,
            PlaceholderText = "Clave del anfitrión, distinta de la clave de la sala",
            CustomMinimumSize = new(0, 42)
        };
        _serverPasswordEntry.TextChanged += value => _serverPassword = value;
        _serverKey.AddChild(_serverPasswordEntry);
        var roomKeyLabel = Ui.Label("Contraseña de la sala", 14, Ui.Muted);
        roomKeyLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart; _roomKey.AddChild(roomKeyLabel);
        _joinPassword = new LineEdit { Name = "RoomPasswordInput", Secret = true, MaxLength = 128,
            PlaceholderText = "Clave utilizada al crear la sala",
            CustomMinimumSize = new(0, 42) };
        _roomKey.AddChild(_joinPassword);
        var actions = new GridContainer { Columns = 4 }; actions.AddThemeConstantOverride("h_separation", 12);
        actions.AddThemeConstantOverride("v_separation", 6); _listPane.AddChild(actions);
        _enterButton = ActionButton(actions, "Entrar en sala", Join, true);
        _createButton = ActionButton(actions, "Crear sala", () => SwitchPane(true));
        ActionButton(actions, "Actualizar salas", Refresh);
        _createPane = new VBoxContainer { Visible = false }; _createPane.AddThemeConstantOverride("separation", 12); box.AddChild(_createPane);
        var grid = new GridContainer { Name = "RoomCreationFields", Columns = 3, SizeFlagsHorizontal = SizeFlags.ExpandFill }; _roomFormGrid = grid;
        grid.Resized += UpdateRoomResponsive;
        grid.AddThemeConstantOverride("h_separation", 18);
        grid.AddThemeConstantOverride("v_separation", Ui.IsMobile ? 5 : 7); _createPane.AddChild(grid);
        _roomName = new LineEdit { Text = "Sala de " + (name.Length > 24 ? name[..24] : name), MaxLength = 32, CustomMinimumSize = new(0, 42) };
        Row(grid, "Nombre", _roomName);
        _mode = new ScrollOptionButton { CustomMinimumSize = new(0, 42) };
        _mode.AddItem("Guerra de puntos", (int)GameMode.Warfare); _mode.AddItem("Todos contra todos", (int)GameMode.Arena);
        _mode.AddItem("Duelo", (int)GameMode.Duel); _mode.AddItem("Supervivencia", (int)GameMode.Defense); Row(grid, "Modo", _mode);
        _map = new ScrollOptionButton { Name = "RoomMapChoice", CustomMinimumSize = new(0, 42) };
        foreach (var map in Enum.GetValues<ArenaMapId>().Where(m => !ArenaMap.Get(m).IsPractice)) _map.AddItem(ArenaMap.Get(map).Name + (map == ArenaMapId.Citadel ? " · 4×" : ""), (int)map);
        Row(grid, "Mapa", _map);
        _survivalDifficulty = GameChoiceLists.DifficultyChoice("RoomSurvivalDifficulty");
        Row(grid, "Dificultad de supervivencia", _survivalDifficulty);
        _capacity = NumberChoice("RoomCapacity", 2, 16, 8); Row(grid, "Plazas (incluidos los bots)", _capacity);
        _bots = NumberChoice("RoomBots", 0, 7, 0); Row(grid, "Bots (aliados en Supervivencia)", _bots);
        _botDifficulty = GameChoiceLists.BotDifficultyChoice("RoomBotDifficulty");
        Row(grid, "Dificultad de los bots", _botDifficulty);
        _bestOf = new ScrollOptionButton { CustomMinimumSize = new(0, 42), FitToLongestItem = false,
            ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
        _bestOf.AddItem("Partida única", 1);
        _bestOf.AddItem("Mejor de 5 · gana 3", 5);
        _bestOf.AddItem("Mejor de 7 · gana 4", 7);
        _bestOf.AddItem("Mejor de 9 · gana 5", 9);
        _bestOf.Select(1);
        Row(grid, "Formato de serie", _bestOf);
        _rewardHint = Ui.Label("", 14, Ui.Gold);
        _rewardHint.AutowrapMode = TextServer.AutowrapMode.WordSmart; _createPane.AddChild(_rewardHint);
        _bots.ItemSelected += _ => { UpdateBotDifficulty(); UpdateRewardsHint(); };
        _bestOf.ItemSelected += _ => UpdateRewardsHint();
        _friendly = new CheckBox { Text = "Permitir daño entre aliados", ButtonPressed = true }; Row(grid, "Fuego amigo", _friendly);
        _score = Number(1, 200, 15); Row(grid, "Puntos para ganar", _score);
        _tickets = Number(5, 1000, 75); Row(grid, "Tickets por equipo", _tickets);
        _roomPassword = new LineEdit { Secret = true, MaxLength = 128, PlaceholderText = "Dejar vacío para sala abierta", CustomMinimumSize = new(0, 42) };
        Row(grid, "Contraseña de la sala", _roomPassword);
        _creationObjective = Ui.Label("", 14, Ui.Gold); _creationObjective.AutowrapMode = TextServer.AutowrapMode.WordSmart; _createPane.AddChild(_creationObjective);
        _mode.ItemSelected += _ => ShowCreationObjective();
        _map.ItemSelected += _ => ShowCreationObjective(favorMap: true);
        _score.ValueChanged += _ => ShowCreationObjective(); _tickets.ValueChanged += _ => ShowCreationObjective();
        ShowCreationObjective();
        ShowObjective();
        UpdateRewardsHint();
        _capacity.ItemSelected += _ => { SyncBotChoices(); UpdateRewardsHint(); };
        var creation = new GridContainer { Columns = 2 }; creation.AddThemeConstantOverride("h_separation", 12);
        creation.AddThemeConstantOverride("v_separation", 6); _createPane.AddChild(creation);
        _confirmCreateButton = ActionButton(creation, "Crear y entrar", Create, true);
        var backCreate = Ui.Button("Volver a salas", Back); backCreate.Name = "RoomLobbyCreationBack";
        backCreate.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        creation.AddChild(backCreate);
        _heading.TooltipText = "Cada sala tiene su partida. Las salas vacías se retiran tras 2 minutos; si el servidor se llena, se sustituyen las salas abandonadas.";
        _status = Ui.Label(refreshRooms ? "Cargando salas…" : "", 15, Ui.Muted); _status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _status.CustomMinimumSize = new(0, 36); box.AddChild(_status);
        var back = Ui.Button("Volver a inicio", Back); back.Name = "RoomLobbyBack";
        back.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        box.AddChild(back);
        // Acciones en el mismo lugar en lista y creación; el botón de volver
        // está en la misma barra inferior de cada sección.
        _mobileListActions = actions;
        _mobileCreateActions = creation;
        _status.Reparent(fixedActions);
        back.Reparent(actions);
        actions.Reparent(fixedActions);
        creation.Reparent(fixedActions);
        _mobileCreateActions.Visible = false;
        UpdateActionStates();
        foreach (var control in new Control[] { _teamChoice, _serverPasswordEntry, _joinPassword, _roomName, _roomPassword,
            _mode, _map, _bestOf, _capacity, _bots, _score, _tickets, _friendly })
            Ui.TouchTarget(control, Ui.IsMobile ? 48 : 46);
        _list.CustomMinimumSize = new Vector2(0, Ui.IsMobile ? 116 : 160);
        ArcanaMenuChrome.Attach(this, safeMargin, _main, "Salas PvP", 1, _main.NavigateOptionAMenu);
        GetViewport().SizeChanged += UpdateRoomResponsive;
        UpdateRoomResponsive();
        if (refreshRooms) Refresh();
    }
    internal bool IsBusyForSmoke => _busy;
    internal string StatusForSmoke => _status.Text;
    internal Button[] MobileRoomButtons => (_createPane.Visible ? _mobileCreateActions : _mobileListActions)?
        .GetChildren().OfType<Button>().Where(button => button.Visible).ToArray() ?? [];
    internal Button? MobileBackButton => FindChildren("*", "Button", true, false)
        .OfType<Button>().FirstOrDefault(button => (button.Name == "RoomLobbyBack" || button.Name == "RoomLobbyCreationBack") && button.IsVisibleInTree());

    private bool Active => GodotObject.IsInstanceValid(this) && IsInsideTree() && !IsQueuedForDeletion();
}
