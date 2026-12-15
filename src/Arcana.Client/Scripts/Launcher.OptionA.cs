using Godot;
using Arcana.Core;

namespace Arcana.Client;

/// <summary>
/// Opción A: composición panorámica del launcher sobre sus controles originales.
/// Navegación común, acceso directo a PvP y selección de modos locales.
/// </summary>
public partial class Launcher
{
    private ArcanaMenuChrome? _optionAChrome;
    private Container? _optionAPrimaryActions;
    private PanelContainer? _connectionSettings;
    private ElementTextLabel? _optionAHeading;
    private ElementTextLabel? _optionAPasswordLabel;
    private GridContainer? _optionASettingsGrid, _optionAPracticeGrid;

    private void ApplyOptionALayout(MarginContainer margin, HBoxContainer columns,
        VBoxContainer rightColumn, ScrollContainer scroll,
        PanelContainer panel, VBoxContainer form, HBoxContainer identity)
    {
        columns.AddThemeConstantOverride("separation", 0);
        columns.SizeFlagsVertical = SizeFlags.ExpandFill;
        columns.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        rightColumn.SizeFlagsVertical = SizeFlags.ExpandFill;
        rightColumn.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.Name = "LauncherSettingsScroll";
        scroll.CustomMinimumSize = Vector2.Zero;
        scroll.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        scroll.VerticalScrollMode = ScrollContainer.ScrollMode.Auto;
        Ui.VisibleVerticalScroll(scroll);
        scroll.HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled;
        panel.Name = "OptionAFullWidthPanel";
        panel.CustomMinimumSize = Vector2.Zero;
        panel.SizeFlagsVertical = SizeFlags.ExpandFill;
        panel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        panel.AddThemeStyleboxOverride("panel", WidePanel());
        form.SizeFlagsVertical = SizeFlags.ExpandFill;
        form.AddThemeConstantOverride("separation", Ui.IsMobile ? 6 : 10);

        _optionAHeading = Ui.TextBlock("", Ui.IsMobile ? 21 : 26, Ui.Gold);
        form.AddChild(_optionAHeading);
        form.MoveChild(_optionAHeading, 0);

        // Los paneles se apilan cuando no cabe una segunda columna legible.
        _playBody.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _playBody.SizeFlagsVertical = SizeFlags.ExpandFill;
        _playBody.AddThemeConstantOverride("separation", 7);
        var controls = new GridContainer { Name = "OptionASettingsColumns", Columns = 2,
            SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        _optionASettingsGrid = controls;
        controls.AddThemeConstantOverride("separation", Ui.IsMobile ? 10 : 18);
        _playBody.AddChild(controls);
        _playBody.MoveChild(controls, 0);
        var settingsCard = new PanelContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsStretchRatio = 0.79f,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        settingsCard.AddThemeStyleboxOverride("panel", CompactCard());
        controls.AddChild(settingsCard);
        _connectionSettings = settingsCard;
        var settings = new VBoxContainer();
        settings.AddThemeConstantOverride("separation", Ui.IsMobile ? 7 : 9);
        settingsCard.AddChild(settings);
        identity.Reparent(settings);
        _optionAPasswordLabel = form.GetChildren().OfType<ElementTextLabel>()
            .FirstOrDefault(label => label.Text == "Contraseña del servidor (si tiene)");
        _optionAPasswordLabel?.Reparent(settings);
        _password.Reparent(settings);
        _status.Reparent(settings);
        _status.CustomMinimumSize = Vector2.Zero;
        var tabCard = new PanelContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsStretchRatio = 1.65f,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        tabCard.AddThemeStyleboxOverride("panel", CompactCard());
        controls.AddChild(tabCard);
        var tabBody = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        tabBody.AddThemeConstantOverride("separation", 6);
        tabCard.AddChild(tabBody);
        _tabs.Reparent(tabBody);
        _tabs.SizeFlagsVertical = SizeFlags.ExpandFill;
        _tabs.AddThemeStyleboxOverride("panel", Ui.Panel(new Color("0b1e34"), 7, new Color("2a5676")));
        _tabs.AddThemeStyleboxOverride("tab_selected", Ui.Panel(new Color("144c7c"), 7, Ui.Blue));
        _tabs.AddThemeStyleboxOverride("tab_unselected", Ui.Panel(new Color("122943"), 7, new Color("244968")));
        CompactPracticeTab();


        // Acción primaria y Volver juntos, anclados al mismo lugar en PvP y contra IA.
        var actions = new GridContainer
        {
            Name = "OptionAPrimaryActions",
            Columns = 2,
            SizeFlagsHorizontal = SizeFlags.ExpandFill
        };
        actions.AddThemeConstantOverride("h_separation", 12);
        actions.AddThemeConstantOverride("v_separation", 8);
        // Fuera de la zona desplazable: Volver y Jugar no quedan tapados por el
        // pie de navegación a 720p ni en pantallas panorámicas más pequeñas.
        rightColumn.AddChild(actions);
        _optionAPrimaryActions = actions;
        _menuBack.Reparent(actions);
        _connect.Reparent(actions);
        _menuBack.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _connect.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _connect.CustomMinimumSize = new(0, Ui.IsMobile ? 64 : 54);
        _menuBack.CustomMinimumSize = new(0, Ui.IsMobile ? 64 : 54);

        _optionAChrome = ArcanaMenuChrome.Attach(this, margin, _main,
            "Inicio", 0, NavigateOptionA);
        _homeMenu = GD.Load<PackedScene>("res://Menus/Home.tscn").Instantiate<Control>();
        _optionAChrome.ContentHost.AddChild(_homeMenu);
        _homeMenu.GetNode<Button>("%HomePvp").Pressed += OpenPvp;
        _homeMenu.GetNode<Button>("%HomeAi").Pressed += () => OpenLocal(false);
        var profile = _homeMenu.GetNode<Button>("%HomeProfile");
        profile.Pressed += _main.OpenAccountProfile;
        profile.Call("set_wizard", (int)SelectedWizardType);
        _homeMenu.GetNode<Button>("%HomeSurvival").Pressed += () => OpenLocal(true);
        _homeMenu.GetNode<Button>("%TutorialMode").Pressed += _main.OpenTutorial;
        GetViewport().SizeChanged += UpdateResponsiveMenu;
        UpdateResponsiveMenu();
    }

}
