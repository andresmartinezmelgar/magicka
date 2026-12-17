using Arcana.Core;
using Godot;

namespace Arcana.Client;

public partial class Launcher
{
    public static string PackageDirectory() => OS.HasFeature("editor") ? ProjectSettings.GlobalizePath("res://../../artifacts/windows")
        : System.IO.Path.GetDirectoryName(OS.GetExecutablePath())!;

    public void BrowseAddress(string address, bool create = false)
    { OpenRooms(address, ""); if (create) _lobby!.OpenCreation(); }

    internal async Task<RoomInfo> StartSmokeRoom()
    {
        await _host.StartAsync(PackageDirectory(), ProjectSettings.GlobalizePath("user://"), new("Prueba de launcher", 29025, 29026, ""));
        return await RoomBrowser.CreateAsync(_host.Address, new() { Name = "Sala del launcher", Bots = 1 });
    }

    public override void _ExitTree()
    {
        GetViewport().SizeChanged -= UpdateResponsiveMenu;
        CancelOnlineSearch(); _host.Dispose();
    }
}
