using Arcana.Core;
using Godot;

namespace Arcana.Client;

public partial class Launcher
{
    private void Remember()
    {
        _config.SetValue("player", "name", PlayerName);
        _config.SetValue("player", "wizard_type", (int)SelectedWizardType);
        _config.SetValue("player", "team", Ui.SelectedTeam(_team));
        var saved = _config.Save("user://launcher.cfg");
        if (saved != Error.Ok) Diagnostics.Warn("launcher.config_failed", "No se pudo guardar la configuración.", context:
            new Dictionary<string, object?> { ["error"] = saved });
    }

    private void Connect()
    {
        if (_busy || !_main.CanStartRegularMatch()) return;
        Remember();
        OpenRooms(PvpServer.Automatic, "");
    }

    private void OpenRooms(string address, string password)
    {
        _main.CancelPendingConnection(); CloseRooms();
        var lobby = new RoomLobby(); _lobby = lobby; AddChild(lobby);
        // No mostrar otra pantalla de acciones detrás del directorio.
        _optionAChrome?.Hide();
        lobby.Build(_main, address, password, PlayerName, Ui.SelectedTeam(_team), SelectedWizardType,
            refreshRooms: RefreshRoomsOnBuild, onClose: () =>
            {
                if (_lobby != lobby) return;
                _lobby = null;
                _optionAChrome?.Show();
                OpenPage(0);
                SetBusy(false);
            });
    }

    public void CloseRooms()
    {
        if (GodotObject.IsInstanceValid(_lobby)) _lobby!.Dismiss();
        _lobby = null;
        _optionAChrome?.Show();
    }

    public bool HandleBack()
    {
        if (GodotObject.IsInstanceValid(_lobby) && !_lobby!.IsQueuedForDeletion())
        { _lobby.Back(); return true; }
        if (_page == 0) return false;
        OpenPage(0); return true;
    }
}
