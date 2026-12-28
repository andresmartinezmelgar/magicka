using Arcana.Core;
using Godot;

namespace Arcana.Client;

public partial class Launcher
{
    private OptionButton _localMode = null!, _localMap = null!, _localBots = null!, _localDifficulty = null!;
    private OptionButton _localBotDifficulty = null!;
    private ElementTextLabel _localBotsLabel = null!;
    private Control _localDifficultyField = null!;
    private Button _continueSurvival = null!;
    private ConfirmationDialog _replaceSurvival = null!;
    private GameMode LocalMode => (GameMode)_localMode.GetSelectedId();

    private void BuildLocalSettings(VBoxContainer local)
    {
        local.Name = "LocalMatchSettings";
        local.CustomMinimumSize = Vector2.Zero;
        var grid = new GridContainer { Name = "LocalMatchFields", Columns = 2,
            SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 8);
        local.AddChild(grid);
        local.Resized += () => grid.Columns = ResponsiveLayout.Columns(Math.Max(0, local.Size.X), 190, 2, 10);

        (VBoxContainer Field, ElementTextLabel Label) Field(string title)
        {
            var field = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            field.AddThemeConstantOverride("separation", 3);
            grid.AddChild(field);
            var label = Ui.Label(title, 14, Ui.Muted); field.AddChild(label);
            return (field, label);
        }
        OptionButton Choice(string name, string label)
        {
            var choice = new ScrollOptionButton { Name = name, SizeFlagsHorizontal = SizeFlags.ExpandFill,
                CustomMinimumSize = new(0, Ui.IsMobile ? 55 : 45), ClipText = true, FitToLongestItem = false };
            Field(label).Field.AddChild(choice);
            Ui.TouchTarget(choice);
            return choice;
        }

        _localMode = Choice("LocalModeChoice", "Modo");
        foreach (var mode in Enum.GetValues<GameMode>()) _localMode.AddItem(Ui.ModeName(mode), (int)mode);
        _localMode.Select(_localMode.GetItemIndex((int)GameMode.Duel));
        _localMap = Choice("LocalMapChoice", "Mapa");
        var botField = Field("Rivales IA");
        _localBotsLabel = botField.Label;
        _localBots = new ScrollOptionButton { Name = "LocalBotsChoice", SizeFlagsHorizontal = SizeFlags.ExpandFill,
            CustomMinimumSize = new(0, Ui.IsMobile ? 55 : 45), FitToLongestItem = false };
        botField.Field.AddChild(_localBots); Ui.TouchTarget(_localBots);
        _localBotDifficulty = GameChoiceLists.BotDifficultyChoice("LocalBotDifficulty");
        Field("Dificultad de los bots").Field.AddChild(_localBotDifficulty);
        _localBots.ItemSelected += _ => RefreshLocalButtons();
        _localDifficulty = GameChoiceLists.DifficultyChoice("LocalDifficultyChoice");
        var difficulty = Field("Dificultad de los enemigos");
        difficulty.Field.AddChild(_localDifficulty); _localDifficultyField = difficulty.Field;
        _localMode.ItemSelected += _ => RefreshLocalSettings();
        _continueSurvival = Ui.Button("Continuar supervivencia guardada", () =>
        {
            if (_busy || _page != 2 || _main.Loading) return;
            _main.ContinueSurvival();
        });
        _continueSurvival.Name = "ContinueSurvival";
        _continueSurvival.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        local.AddChild(_continueSurvival);
        _replaceSurvival = new ConfirmationDialog
        {
            Title = "Nueva supervivencia", DialogText = "Al empezar una nueva supervivencia se sustituirá el autoguardado anterior. Puedes continuar la partida guardada en su lugar.",
            OkButtonText = "Empezar nueva", CancelButtonText = "Cancelar"
        };
        AddChild(_replaceSurvival); Ui.ConfigureDialog(_replaceSurvival);
        _replaceSurvival.GetLabel().Show();
        _replaceSurvival.GetLabel().AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _replaceSurvival.Confirmed += BeginLocalMatch;
        RefreshLocalSettings();
    }

    private void OpenLocal()
    {
        if (_busy || !_main.CanStartRegularMatch() || _main.Loading) return;
        CancelOnlineSearch(); _main.CancelPendingConnection(); CloseRooms();
        OpenPage(2);
    }

    private void RefreshLocalSettings()
    {
        if (_localMode == null || _localMap == null) return;
        var mode = LocalMode;
        int previousMap = _localMap.Selected >= 0 ? _localMap.GetSelectedId() : (int)ArenaMapId.Classic;
        int previousBots = _localBots.Selected >= 0 ? _localBots.GetSelectedId() : 3;
        _localMap.Clear();
        foreach (var map in Enum.GetValues<ArenaMapId>().Where(m => m != ArenaMapId.Practice && ArenaMap.Get(m).SupportsMode(mode)))
            _localMap.AddItem(ArenaMap.Get(map).Name, (int)map);
        _localMap.Select(Math.Max(0, _localMap.GetItemIndex(previousMap)));
        _localBots.Clear();
        int minimum = mode == GameMode.Defense ? 0 : 1;
        int maximum = mode == GameMode.Defense ? 3 : mode == GameMode.Duel ? 1 : 7;
        for (int count = minimum; count <= maximum; count++) _localBots.AddItem(count.ToString(), count);
        _localBots.Select(_localBots.GetItemIndex(Math.Clamp(previousBots, minimum, maximum)));
        _localBotsLabel.Text = mode == GameMode.Defense ? "Aliados IA" : "Bots IA";
        _localDifficultyField.Visible = mode == GameMode.Defense;
        if (_page == 2) ((Control)_team.GetParent()).Visible = mode is GameMode.Duel or GameMode.Warfare;
        RefreshLocalButtons();
    }

    private void RefreshLocalButtons()
    {
        if (_localMode == null || _continueSurvival == null) return;
        _localMode.Disabled = _localMap.Disabled = _localDifficulty.Disabled = _localBotDifficulty.Disabled = _busy;
        ((Control)_localBotDifficulty.GetParent()).Visible = _localBots.GetSelectedId() > 0;
        _localBots.Disabled = _busy || _localBots.ItemCount <= 1;
        _continueSurvival.Visible = _main.HasSurvivalSave;
        _continueSurvival.Disabled = _busy;
        if (_page == 2) _team.Disabled = _busy || (LocalMode is GameMode.Arena or GameMode.Defense);
    }

    private void StartLocalMatch()
    {
        if (_busy || _page != 2 || _main.Loading || !_main.CanStartRegularMatch()) return;
        if (LocalMode == GameMode.Defense && _main.HasSurvivalSave)
        {
            var viewport = GetViewport().GetVisibleRect().Size;
            _replaceSurvival.PopupCentered(new((int)Math.Min(500, viewport.X - 32), 200));
            _replaceSurvival.GetCancelButton().GrabFocus();
            return;
        }
        BeginLocalMatch();
    }

    private void BeginLocalMatch()
    {
        if (_busy || _page != 2 || _main.Loading || !_main.CanStartRegularMatch()) return;
        if (_localMap.Selected < 0 || _localBots.Selected < 0) return;
        Remember();
        var mode = LocalMode;
        _main.StartPractice(PlayerName, mode == GameMode.Defense ? 0 : Ui.SelectedTeam(_team), mode,
            _localBots.GetSelectedId(), SelectedWizardType, (ArenaMapId)_localMap.GetSelectedId(),
            difficulty: (SurvivalDifficulty)_localDifficulty.GetSelectedId(),
            botDifficulty: (BotDifficulty)_localBotDifficulty.GetSelectedId());
    }
}
