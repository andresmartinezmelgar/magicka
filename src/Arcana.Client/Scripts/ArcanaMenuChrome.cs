using Godot;

namespace Arcana.Client;

/// <summary>Conecta la cabecera y la navegación de MenuFrame con la sesión del cliente.</summary>
public partial class ArcanaMenuChrome : Control
{
    private Main _main = null!;
    private Control _frame = null!;
    private Label _player = null!;
    private double _refreshTimer;
    private string _section = "";
    internal Control ContentHost { get; private set; } = null!;

    public static readonly Color Backdrop = new("050d1b");
    public static readonly Color Surface = new("0c1a2e");
    public static readonly Color SurfaceRaised = new("122743");
    public static readonly Color Border = new("2a709d");

    public static ArcanaMenuChrome Attach(Control root, MarginContainer content, Main main,
        string section, int selected, Action<int> navigate)
    {
        var chrome = new ArcanaMenuChrome
        {
            _main = main, _section = section, MouseFilter = MouseFilterEnum.Ignore,
            _frame = GD.Load<PackedScene>("res://Menus/MenuFrame.tscn").Instantiate<Control>()
        };
        root.AddChild(chrome);
        Ui.Full(chrome);
        chrome.AddChild(chrome._frame);
        chrome.ContentHost = chrome._frame.GetNode<Control>("%ResponsiveContentHost");
        chrome._player = chrome._frame.GetNode<Label>("%OptionAAccountSummary");

        // El host aísla los mínimos de los formularios respecto de las dos barras fijas.
        content.Reparent(chrome.ContentHost);
        Ui.Full(content);
        content.CustomMinimumSize = Vector2.Zero;
        foreach (int id in new[] { 0, 4, 7, 5, 6 })
            chrome._frame.GetNode<Button>("%OptionANav" + id).Pressed += () => navigate(id);
        chrome.Select(selected);
        chrome.RefreshAccount();
        return chrome;
    }

    public void Select(int page)
    {
        string title = _section == "Inicio"
            ? page switch { 1 => "PvP", 2 => "Contra la IA", _ => "Inicio" }
            : _section;
        _frame.Call("select_page", page, title, _section != "Mi perfil");
    }

    public void RefreshAccount()
    {
        var profile = _main.Accounts.Profile;
        bool synced = _main.Accounts.IsDirectFirebaseSession;
        bool google = _main.GoogleIdentityKnown || synced;
        bool compact = GetViewport().GetVisibleRect().Size.X < 720;
        string name = profile?.Name ?? (google ? _main.GoogleIdentityName : "Mago invitado");
        if (string.IsNullOrWhiteSpace(name)) name = "Mago";
        int maxLength = compact ? 13 : Ui.IsMobile ? 14 : 22;
        if (name.Length > maxLength) name = name[..(maxLength - 1)] + "…";
        string state = synced ? "Google ✓"
            : google ? (compact ? "Sin sincronizar" : Ui.IsMobile ? "Google sin perfil" : "Google · sin sincronizar")
            : "Sin Google";
        _frame.Call("set_account", google ? name + " · " + state : "Invitado");
        _player.TooltipText = google ? "Estado de la cuenta Google. Consulta los detalles en Inicio → Mi perfil." : "Sesión de invitado";
    }

    public override void _Process(double delta)
    {
        _refreshTimer += delta;
        if (_refreshTimer < 1.5) return;
        _refreshTimer = 0;
        RefreshAccount();
    }
}
