// CLANKER GENERATED. POTENTIALLY SLOPPY CODE.
// Generated: 202612232012
// Agent/model: Claude Opus 5.6
#if TOOLS
using Godot;

namespace NullGarel.Sandboxnator.EditorTools;

public enum PlaceableCollision
{
    /// <summary>A single box around the whole model.</summary>
    Box,
    /// <summary>One convex hull per mesh, so a frame made of several meshes keeps its hole.</summary>
    ConvexPerMesh
}

/// <summary>
/// Everything <see cref="PlaceableGenerator"/> needs to know to create a placeable item.
/// </summary>
public class PlaceableDefinition
{
    public string ItemId { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;

    /// <summary>
    /// An existing PlaceableItemData whose scenes are reused, like SmoothCube does with Cube.
    /// When null, new scenes are created from <see cref="Model"/>.
    /// </summary>
    public Resource VariantOf { get; set; }

    /// <summary>A Mesh, or a PackedScene such as an imported .gltf.</summary>
    public Resource Model { get; set; }
    public Vector3 ModelOffset { get; set; }
    public PlaceableCollision Collision { get; set; }
    public bool IsPaintable { get; set; } = true;

    // Optional, null keeps the value of the template (or of the item it is a variant of).
    public Texture2D Icon { get; set; }
    public AudioStream PlacementSound { get; set; }
    public StandardMaterial3D MaterialOverride { get; set; }
}
#endif
