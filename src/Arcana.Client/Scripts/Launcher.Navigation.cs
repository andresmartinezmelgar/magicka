using Godot;
using Arcana.Core;

namespace Arcana.Client;

public partial class Launcher
{
    private void OpenLocal(bool survival)
    {
        if (_busy || !_localChoicesAvailable || !_main.GameAvailability.LocalEnabled) return;
        int choice = _practiceMode.Selected;
        if (survival)
            choice = _practiceMode.GetItemIndex((int)GameMode.Defense);
        else if (choice < 0 || _practiceMode.GetSelectedId() == (int)GameMode.Defense)
            choice = Enumerable.Range(0, _practiceMode.ItemCount)
                .FirstOrDefault(i => _practiceMode.GetItemId(i) != (int)GameMode.Defense, -1);
        if (choice < 0) return;
        _practiceMode.Select(choice);
        OpenPage(2);
    }

    private void UpdateHostPassword()
    {
        _password.Visible = _page == 1 && _tabs.CurrentTab == 3;
        if (_optionAPasswordLabel != null) _optionAPasswordLabel.Visible = _password.Visible;
    }

    private void UpdateOptionAPage(int page)
    {
        if (_optionAHeading != null) _optionAHeading.Text = page switch
        {
            1 => "PARTIDAS MULTIJUGADOR",
            2 => "ENTRENAMIENTO CONTRA IA",
            _ => "ELIGE TU AVENTURA"
        };
        UpdateTutorialLink();
        if (_connectionSettings != null) _connectionSettings.Visible = page == 1;
        _tabs.TabsVisible = page == 1;
        UpdateHostPassword();
        UpdateResponsiveMenu();
        _optionAChrome?.Select(page switch { 1 => 1, 2 => 2, _ => 0 });
    }

    internal void UpdateTutorialLink()
    {
        if (_homeMenu != null)
            _homeMenu.GetNode<Button>("%TutorialMode").Visible = _page == 0 && !_main.TutorialCompleted;
    }

    public void NavigateOptionA(int target)
    {
        if (_main == null) return;
        switch (target)
        {
            case 0: CloseRooms(); OpenPage(0); break;
            case 1: OpenPvp(); break;
            case 2: CloseRooms(); OpenPage(2); break;
            case 3: _main.OpenAccountProfile(); break;
            case 4: _main.OpenEquipment("automatic"); break;
            case 5: _main.ToggleHelp(); break;
            case 6: GetTree().Quit(); break;
            case 7: _main.OpenItemShop(); break;
        }
    }
}
