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
        _connect.Disabled = _officialOnline.Disabled = _busy || !policy.OnlineEnabled;
    }
}
