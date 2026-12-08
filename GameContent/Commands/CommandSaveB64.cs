// VIBE CODED DSICLAIMER - CLAUDE *assisted AS OF 26-12-08 @ 19:11 UTC
using System;
using System.Text;
using Godot;
using Godot.Collections;
using NullGarel.Util.IO;

namespace NullGarel.Sandboxnator.Commands;

/// <summary>
/// Serializes every placeable in the world into a compressed base64 string.
/// The output can be fed back into <see cref="CommandLoadB64"/>.
/// </summary>
public class CommandSaveB64 : ChatCommand, IChatCommand
{
    public CommandSaveB64()
    {
        Name = "saveb64";
        Description = "Serializes every placeable in the world into a compressed base64 string.";
        Handler = Handle;
    }

    public void Handle(CommandContext ctx)
    {
        Array<Dictionary> placeables = [];
        foreach (var item in SandboxnatorMain.World.GetPlaceables())
        {
            var serialized = item.Serialized();
            placeables.Add(serialized);
            GD.Print(Json.Stringify(serialized));
        }

        Dictionary saveDict = new() { ["Placeables"] = placeables };

        byte[] buf = GD.VarToBytes(saveDict);
        byte[] zlibbedBuf = ZlibPack.Pack(buf);

        StringBuilder sb = new();
        sb.AppendLine("Done serializing!");
        sb.AppendLine($"Uncompressed: {buf.Length}");
        sb.AppendLine($"Compressed  : {zlibbedBuf.Length}");
        sb.AppendLine($"Delta       : {buf.Length - zlibbedBuf.Length}");
        //sb.AppendLine($"JSON        : {Json.Stringify(saveDict)}");
        sb.AppendLine($"Base64      : {Convert.ToBase64String(zlibbedBuf)}");
        ctx.Reply(sb.ToString());
    }
}