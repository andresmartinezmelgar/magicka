using Arcana.Core;
using Godot;

namespace Arcana.Client;

public partial class Launcher : Control
{
    private Main _main = null!;
    private OptionButton _team = null!;
    internal string PlayerName { get; private set; } = "Mago";
    private ElementTextLabel _status = null!;
    private Button _connect = null!, _officialOnline = null!;
    private RoomLobby? _lobby;
    private readonly LocalServerHost _host = new();
    internal WizardType SelectedWizardType { get; private set; }
    internal bool Hosting => _host.Running || _busy;
    private TabContainer _tabs = null!;
    private CancellationTokenSource? _onlineSearch;
    private const string FirebaseProjectId = "arcana-arena-f2997";
    private readonly ConfigFile _config = new();
    private bool _busy;
    private Control _homeMenu = null!;
    private MarginContainer _playSettings = null!;
    private VBoxContainer _playBody = null!;
    private Button _menuBack = null!;
    private int _page;
    private ScrollContainer? _mobileScroll;
    internal bool RefreshRoomsOnBuild { private get; set; } = true;
    internal RoomLobby? RoomsForVerification => GodotObject.IsInstanceValid(_lobby) ? _lobby : null;

    public void Build(Main main)
    {
        _main = main; Theme = Ui.Theme(); Ui.Full(this);
        _config.Load("user://launcher.cfg");
        PlayerName = _config.GetValue("player", "name", "Mago").AsString();
        int savedType = _config.GetValue("player", "wizard_type", 0).AsInt32();
        SelectedWizardType = Enum.IsDefined((WizardType)savedType) ? (WizardType)savedType : default;
        var shade = new ColorRect { Color = new Color(0.025f, 0.045f, 0.075f, 0.64f), MouseFilter = MouseFilterEnum.Ignore }; AddChild(shade); Ui.Full(shade);
        var margin = new MarginContainer(); AddChild(margin); Ui.Full(margin);
        foreach (string side in new[] { "left", "right", "top", "bottom" }) margin.AddThemeConstantOverride("margin_" + side, Ui.IsMobile ? 8 : 32);
        var columns = new HBoxContainer(); columns.AddThemeConstantOverride("separation", 52); margin.AddChild(columns);
        // La columna decorativa del diseño antiguo permanecía siempre oculta.
        // Se elimina su construcción para no cargar nodos, etiquetas y ocho iconos innecesarios.
        // En móvil, el formulario se desplaza, pero sus acciones quedan siempre al alcance del pulgar.
        var rightColumn = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        columns.AddChild(rightColumn);
        var rightScroll = new ContentScrollContainer { CustomMinimumSize = new(Ui.IsMobile ? 0 : 570, 0),
            SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto };
        rightColumn.AddChild(rightScroll);
        _mobileScroll = rightScroll;
        var panel = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; rightScroll.AddChild(panel);
        var formStyle = Ui.Panel(new Color(0.035f, 0.057f, 0.093f, 0.97f), 16);
        formStyle.ContentMarginTop = formStyle.ContentMarginBottom = Ui.IsMobile ? 5 : 12;
        if (Ui.IsMobile) formStyle.ContentMarginLeft = formStyle.ContentMarginRight = 7; panel.AddThemeStyleboxOverride("panel", formStyle);
        var form = new VBoxContainer(); form.AddThemeConstantOverride("separation", Ui.IsMobile ? 3 : 6); panel.AddChild(form);
        _playSettings = margin;
        _playBody = new VBoxContainer(); _playBody.AddThemeConstantOverride("separation", 6); form.AddChild(_playBody);
        _menuBack = Ui.Button("Volver", () => OpenPage(0)); form.AddChild(_menuBack);
        var identity = new HBoxContainer(); identity.AddThemeConstantOverride("separation", 12); _playBody.AddChild(identity);
        var teamColumn = new VBoxContainer { CustomMinimumSize = new(172, 0) }; identity.AddChild(teamColumn);
        teamColumn.AddChild(Ui.Label("Equipo", 14, Ui.Muted));
        _team = Ui.TeamChoice(_config.GetValue("player", "team", -1).AsInt32());
        _team.Name = "LauncherTeamChoice";
        teamColumn.AddChild(_team);
        _tabs = new TabContainer(); _playBody.AddChild(_tabs);
        var online = TabBox("Online");
        online.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        online.AddChild(Ui.Label(PvpServer.Name, 20, Ui.Gold));
        var onlineHelp = Ui.Label("Consulta las salas disponibles para entrar o crear una partida.", 15, Ui.Muted);
        onlineHelp.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        online.AddChild(onlineHelp);
        // El servidor Windows publica la URL WSS efímera en Firestore. El móvil
        // la descubre en cada pulsación: nunca hay que copiar la URL de Cloudflare.
        _officialOnline = Ui.Button("Servidor online con Google · conexión automática", ConnectOfficialOnline, true);
        _officialOnline.Name = "OnlineFirebaseButton";
        _officialOnline.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _officialOnline.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _officialOnline.CustomMinimumSize = new(0, Ui.IsMobile ? 60 : 46);
        online.AddChild(_officialOnline);
        BuildLocalSettings(TabBox("Local"));
        _connect = Ui.Button("Ver salas", () => { if (_page == 2) StartLocalMatch(); else Connect(); }, true);
        _playBody.AddChild(_connect);
        _status = Ui.Label("El servidor de PvP se selecciona automáticamente.", 14, Ui.Muted);
        _status.AutowrapMode = TextServer.AutowrapMode.WordSmart; _status.CustomMinimumSize = new(0, 45); _playBody.AddChild(_status);
        _tabs.TabsVisible = false;
        if (Ui.IsMobile) Ui.TouchTarget(_team);
        ApplyOptionALayout(margin, columns, rightColumn, rightScroll, panel, form,
            identity);
        OpenPage(0);
    }

    public void UpdateAccountStatus() => _optionAChrome?.RefreshAccount();

    internal void SetWizardProfile(string name, WizardType type)
    {
        PlayerName = name;
        SelectedWizardType = type;
        _homeMenu.GetNode<Button>("%HomeProfile").Call("set_wizard", (int)type);
        Remember();
    }

    private void OpenOnline(bool survival = false)
    {
        if (!_main.GameAvailability.OnlineEnabled) return;
        if (_busy || !_main.CanStartRegularMatch()) return;
        CloseRooms(); OpenPage(1); Remember();
        OpenRooms(PvpServer.Automatic, "");
        if (survival) _lobby!.OpenSurvival();
    }

    private void OpenPage(int page)
    {
        if (page is < 0 or > 2 || page == 1 && !_main.GameAvailability.OnlineEnabled) page = 0;
        _page = page;
        _playSettings.Visible = page != 0;
        _homeMenu.Visible = page == 0;
        if (page == 0) UpdateAccountStatus();
        _playBody.Visible = page != 0;
        ((Control)_team.GetParent().GetParent()).Visible = page != 0;
        ((Control)_team.GetParent()).Visible = page != 0;
        _status.Visible = page != 0;

        _menuBack.Visible = page != 0;
        _tabs.Visible = _connect.Visible = page != 0;
        if (page != 0) _tabs.CurrentTab = page == 2 ? 1 : 0;
        _connect.Text = page == 2 ? "Jugar en local" : "Ver salas";
        if (page != 1 && _onlineSearch != null)
        {
            CancelOnlineSearch();
            SetBusy(false);
        }
        if (page == 0) _menuBack.Visible = false;
        if (page == 2)
        {
            RefreshLocalSettings();
            ShowStatus("Partida local · sin Internet ni servidor. El oro y las recompensas online no se conceden en este modo.");
        }
        else if (page == 1) ShowStatus("El servidor de PvP se selecciona automáticamente.");
        if (_mobileScroll != null) _mobileScroll.ScrollVertical = 0;
        UpdateOptionAPage(page);
        ApplyAvailability();
    }

    internal int PageForVerification => _page;
    internal void OpenMobileSmokePage(int page) => OpenPage(page);
    internal Button[] MobilePrimaryButtons => _optionAPrimaryActions?
        .GetChildren().OfType<Button>().Where(button => button.Visible).ToArray() ?? [];

    private VBoxContainer TabBox(string name)
    {
        var box = new VBoxContainer { Name = name, CustomMinimumSize = new(0, 226), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        box.AddThemeConstantOverride("separation", 7); _tabs.AddChild(box); return box;
    }
    public void SetBusy(bool busy, string message = "")
    {
        _busy = busy; _connect.Disabled = busy; _officialOnline.Disabled = busy;
        _team.Disabled = busy;
        if (GodotObject.IsInstanceValid(_lobby)) _lobby!.SetBusy(busy);
        ApplyAvailability();
        if (message.Length > 0) { _status.Text = PvpServer.DisplayText(message); _status.AddThemeColorOverride("font_color", Ui.Muted); }
    }
    public void ShowError(string message)
    {
        message = PvpServer.DisplayText(message);
        SetBusy(false);
        if (GodotObject.IsInstanceValid(_lobby)) { _lobby!.ShowError(message); return; }
        _status.Text = message; _status.AddThemeColorOverride("font_color", Ui.Red);
    }
    public void ShowStatus(string message)
    { _status.Text = PvpServer.DisplayText(message); _status.AddThemeColorOverride("font_color", Ui.Gold); }
}
