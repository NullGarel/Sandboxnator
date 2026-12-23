// CLANKER GENERATED. POTENTIALLY SLOPPY CODE.
// Generated: 202612231830
// Agent/model: Claude Opus 5.6
using Godot;
namespace NullGarel.Sandboxnator.Settings;

/// <summary>
/// Names of the buses in default_bus_layout.tres
/// </summary>
public static class AudioBuses
{
    public const string Master = "Master";
    public const string World = "World";
    public const string Interface = "Interface";

    public static void Apply(GameSettingsData settings)
    {
        SetVolume(Master, settings.MasterVolume);
        SetVolume(World, settings.WorldVolume);
        SetVolume(Interface, settings.InterfaceVolume);
    }

    private static void SetVolume(string bus, float volume)
    {
        int index = AudioServer.GetBusIndex(bus);
        AudioServer.SetBusVolumeLinear(index, volume);
        AudioServer.SetBusMute(index, volume <= 0);
    }
}
