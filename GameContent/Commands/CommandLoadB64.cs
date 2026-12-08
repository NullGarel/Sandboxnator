using System;
using Godot;
using Godot.Collections;
using NullGarel.Sandboxnator.Data;
using NullGarel.Sandboxnator.Placeables;
using NullGarel.Util.GodotHelpers;
using NullGarel.Util.IO;

namespace NullGarel.Sandboxnator.Commands;

/// <summary>
/// Deserializes a base64 string produced by <see cref="CommandSaveB64"/>,
/// spawning each placeable and "hydrating" its components.
/// </summary>
public class CommandLoadB64 : ChatCommand, IChatCommand
{
    public CommandLoadB64()
    {
        Name = "loadb64";
        Description = "Deserializes a base64 string produced by !saveb64; Usage: !loadb64 <base64>";
        Handler = Handle;
    }

    public void Handle(CommandContext ctx)
    {
        string b64buff = ctx.Args[0];
        byte[] zlibbedBuff = Convert.FromBase64String(b64buff);
        byte[] buf = ZlibPack.Unpack(zlibbedBuff);

        Dictionary saveDict = (Dictionary)GD.BytesToVar(buf);
        Array<Dictionary> placeables = (Array<Dictionary>)saveDict["Placeables"];

        int loaded = 0;
        foreach (var p in placeables)
        {
            if (SpawnAndHydrate(p))
                loaded++;
        }

        ctx.Reply($"Loaded {loaded}/{placeables.Count} placeable(s).");
    }

    private static bool SpawnAndHydrate(Dictionary data)
    {
        var spawnData = DictPack.Unpack<PlaceableSpawnData>(data);
        Placeable placeable = (Placeable)SandboxnatorMain.World.PlaceableSpawner.Spawn(data);
        if (placeable == null)
        {
            GD.PushWarning($"loadb64: failed to spawn placeable for ItemId '{spawnData.ItemId}', skipping.");
            return false;
        }

        if (!data.TryGetValue("ComponentHolder", out var holderVariant))
            return true;

        var holderDict = holderVariant.AsGodotDictionary();
        if (!holderDict.TryGetValue("Components", out var componentsVariant))
            return true;

        foreach (var entryVariant in componentsVariant.AsGodotArray())
        {
            DictPackExtensions.HydrateComponent(placeable.componentHolder, entryVariant.AsGodotDictionary());
        }

        return true;
    }
}