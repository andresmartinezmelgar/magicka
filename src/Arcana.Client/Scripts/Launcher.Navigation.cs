using Godot;
using Arcana.Core;

namespace Arcana.Client;

public partial class Launcher
{
    private void UpdateOptionAPage(int page)
    {
        if (_optionAHeading != null) _optionAHeading.Text = page switch { 1 => "PARTIDAS ONLINE", 2 => "PARTIDA LOCAL CONTRA LA IA", _ => "ELIGE TU AVENTURA" };
        if (_connectionSettings != null) _connectionSettings.Visible = page != 0;
        UpdateResponsiveMenu();
        _optionAChrome?.Select(page);
    }

    public void NavigateOptionA(int target)
    {
        if (_main == null) return;
        switch (target)
        {
            case 0: CloseRooms(); OpenPage(0); break;
            case 1: OpenOnline(); break;
            case 2: OpenOnline(survival: true); break;
            case 3: _main.OpenAccountProfile(); break;
            case 4: _main.OpenEquipment("automatic"); break;
            case 5: _main.ToggleHelp(); break;
            case 6: GetTree().Quit(); break;
            case 7: _main.OpenItemShop(); break;
        }
    }
}
