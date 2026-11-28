using Arcana.Core;
using Godot;

namespace Arcana.Client;

public partial class Launcher
{
    private OptionButton _practiceDifficulty = null!;
    private Action? _refreshPracticeObjective;
    private bool _localChoicesAvailable = true;
    internal GameMode? PracticeModeForVerification => _practiceMode.ItemCount > 0 ? (GameMode)_practiceMode.GetSelectedId() : null;
    internal GameAvailability PolicyForVerification => _main.GameAvailability;
    internal void ApplyAvailability()
    {
        if (_practiceMap == null || _connect == null) return;
        UpdatePracticeChoices();
        var policy = _main.GameAvailability;
        var pvp = _homeMenu.GetNodeOrNull<Control>("HomePvp"); if (pvp != null) pvp.Visible = policy.OnlineEnabled;
        var local = _homeMenu.GetNodeOrNull<Control>("HomeLocal"); if (local != null) local.Visible = policy.LocalEnabled && _localChoicesAvailable;
        _tabs.SetTabHidden(0, _page != 1 || !policy.OnlineEnabled);
        _tabs.SetTabHidden(1, _page != 1 || !policy.OnlineEnabled);
        _tabs.SetTabHidden(2, _page != 2 || !policy.LocalEnabled);
        _tabs.SetTabHidden(3, Ui.IsMobile || _page != 1 || !policy.OnlineEnabled);
        _connect.Disabled = _busy || (_page == 2 ? !_localChoicesAvailable : !policy.OnlineEnabled);
        var benchmark = FindChild("SurvivalPerformanceButton", true, false) as Control;
        if (benchmark != null) benchmark.Visible = policy.LocalEnabled && policy.Allows(GameMode.Defense, ArenaMapId.Bastion);
        UpdateSurvivalSave();
    }
    private void UpdatePracticeChoices(bool favorMap = false)
    {
        _localChoicesAvailable = GameChoiceLists.Apply(_practiceMode, _practiceMap, _main.GameAvailability, false, favorMap);
        _refreshPracticeObjective?.Invoke();
        if (_connect != null && _page == 2) _connect.Disabled = _busy || !_localChoicesAvailable;
    }
}
