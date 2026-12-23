// CLANKER MODIFIED. POTENTIALLY SLOPPY CODE.
// Modified: 202612231508
// Agent/model: Claude Opus 5.6
using System;
using Godot;
using Godot.Collections;
using NullGarel.Sandboxnator.Registry;
using NullGarel.Sandboxnator.Settings;
using NullGarel.Util.GodotHelpers;
using NullGarel.Util.Log;
namespace NullGarel.Sandboxnator.Audio;

public partial class WorldAudioManager : Singleton<WorldAudioManager>
{
	public override void _Ready()
	{
		// this component should be authority of the server.
		SetMultiplayerAuthority(1);
	}

	/// <summary>
	/// SERVER SIDE: play a registered sound at a specific global position for every peer, server included.
	/// </summary>
	/// <param name="soundId">ID of the sound in <see cref="GameRegistries.SoundRegistry"/>.</param>
	public void BroadcastSoundAt(string soundId, Vector3 globalPosition, float pitchScale = 1.0f)
	{
		if (!Multiplayer.IsServer())
			throw new InvalidOperationException("This operation can only be called on the server.");

		var soundData = new SoundPlayData
		{
			SoundId = soundId,
			Position = globalPosition,
			PitchScale = pitchScale
		};

		Rpc(nameof(ClientBoundPlaySound), DictPack.Pack(soundData));
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void ClientBoundPlaySound(Dictionary soundDict)
	{
		SoundPlayData soundData = DictPack.Unpack<SoundPlayData>(soundDict);

		if (string.IsNullOrEmpty(soundData.SoundId) || !GameRegistries.Instance.SoundRegistry.Contains(soundData.SoundId))
		{
			NcLogger.Log($"Tried to play unknown sound '{soundData.SoundId}'", NcLogger.LogType.Error);
			return;
		}

		AudioStream stream = GameRegistries.Instance.SoundRegistry.Get(soundData.SoundId);
		PlaySoundAt(stream, soundData.Position, soundData.PitchScale);
	}

	/// <summary>
	/// Play 3D audio clip at a specific global position, only on this peer.
	/// To play it for everyone, use <see cref="BroadcastSoundAt"/>.
	/// </summary>
	public void PlaySoundAt(AudioStream stream, Vector3 globalPosition, float pitchScale = 1.0f)
	{
		if (stream == null) return;

		AudioStreamPlayer3D streamPlayer = new();
		SandboxnatorMain.World.AddChild(streamPlayer);
		streamPlayer.Stop();
		streamPlayer.GlobalPosition = globalPosition;
		streamPlayer.Stream = stream;
		streamPlayer.Bus = AudioBuses.World;
		streamPlayer.PitchScale = pitchScale;
		streamPlayer.Play();
		streamPlayer.Finished += streamPlayer.QueueFree;
	}
}
