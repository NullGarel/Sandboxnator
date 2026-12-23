// CLANKER GENERATED. POTENTIALLY SLOPPY CODE.
// Generated: 202612231508
// Agent/model: Claude Opus 5.6
using Godot;

namespace NullGarel.Sandboxnator.Audio;

/// <summary>
/// A Data Transfer Object (DTO) describing a one-shot sound played somewhere in the world.
/// </summary>
public class SoundPlayData
{
    /// <summary>
    /// ID of the sound in <see cref="Registry.GameRegistries.SoundRegistry"/>.
    /// </summary>
    public string SoundId { get; set; }
    public Vector3 Position { get; set; }
    public float PitchScale { get; set; } = 1.0f;
}
