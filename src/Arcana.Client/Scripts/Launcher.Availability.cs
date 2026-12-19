using Arcana.Core;
using Godot;

namespace Arcana.Client;

public partial class Launcher
{
    internal void ApplyAvailability()
    {
        if (_connect == null) return;
        var policy = _main.GameAvailability;
        _homeMenu?.Call("set_modes", policy.OnlineEnabled,
            policy.OnlineEnabled && policy.Allows(GameMode.Defense, ArenaMapId.Bastion));
        _officialOnline.Disabled = _busy || !policy.OnlineEnabled;
        _connect.Disabled = _busy || (_page != 2 && !policy.OnlineEnabled);
        // Las opciones remotas gobiernan las salas públicas; una partida
        // simulada en el dispositivo no depende de la disponibilidad de Internet.
        if (_page == 2) RefreshLocalButtons();
        else _team.Disabled = _busy;
    }
}
