// CLANKER GENERATED. POTENTIALLY SLOPPY CODE.
// Generated: 202612232012
// Agent/model: Claude Opus 5.6
#if TOOLS
using Godot;
using Godot.Collections;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace NullGarel.Sandboxnator.EditorTools;

/// <summary>
/// Writes the assets of a placeable item and adds it to the game content database:
/// Items/X/X.tres, Items/X/ItemX.tscn and Buildings/X/PlacedX.tscn.
/// <para>
/// Game scripts are not [Tool] scripts, so inside the editor their instances are placeholders that can't be cast
/// to their C# types. That's why their properties are accessed by name here.
/// </para>
/// </summary>
public static class PlaceableGenerator
{
    private const string ItemsFolder = "res://GameContent/Items";
    private const string BuildingsFolder = "res://GameContent/Buildings";
    private const string DatabasePath = "res://GameContent/GameContentDatabase.tres";
    private const string TemplatePath = "res://addons/PlaceableCreator/PlaceableTemplate.tres";
    private const string BasePlacedPath = "res://GameContent/Buildings/_BasePlaced.tscn";
    private const string BaseItemPath = "res://Source/Items/BasePlaceableItem.tscn";
    private const string PaintablePath = "res://Source/Entities/Components/Paintable.tscn";
    private const string PreviewMaterialPath = "res://Assets/Materials/Preview.tres";

    // Property names of the game scripts
    private const string Items = "Items";
    private const string ItemId = "ItemId";
    private const string ItemName = "ItemName";
    private const string ItemIcon = "ItemIcon";
    private const string ItemScene = "ItemScene";
    private const string BuildingScene = "BuildingScene";
    private const string PlacementSound = "PlacementSound";
    private const string MaterialOverride = "MaterialOverride";
    private const string MaterialOverrideMeshes = "_materialOverrideMeshes";
    private const string TargetMeshes = "_targetMeshes";

    /// <summary>Half of a grid cell, the origin of a placed block is the center of its cell.</summary>
    private const float HalfCell = 0.5f;
    private const float HandModelSize = 0.3f;
    private const float HandModelHeight = 0.25f;
    /// <summary>Slightly smaller than the model, so touching a neighbour doesn't count as overlapping it.</summary>
    private const float PreviewColliderScale = 0.95f;
    /// <summary>Keeps flat models, such as planes, from getting shapes without volume.</summary>
    private const float MinShapeSize = 0.02f;

    /// <summary>A mesh of a model, with its transform relative to the parent of the model.</summary>
    private readonly record struct ModelMesh(MeshInstance3D Node, Transform3D Transform);

    /// <returns>Every item of the database that is a PlaceableItemData.</returns>
    public static List<Resource> GetExistingPlaceables()
    {
        List<Resource> placeables = [];
        foreach (Resource item in GetDatabaseItems())
        {
            if (item != null && item.Get(BuildingScene).AsGodotObject() is PackedScene)
                placeables.Add(item);
        }
        return placeables;
    }

    /// <returns>What prevents the item from being created, or null when it is good to go.</returns>
    public static string Validate(PlaceableDefinition definition)
    {
        if (!Regex.IsMatch(definition.ItemId, "^[A-Z][A-Za-z0-9]*$"))
            return "The ID has to be in PascalCase, e.g. \"SmoothCube\".";

        if (string.IsNullOrWhiteSpace(definition.ItemName))
            return "The item needs a name.";

        foreach (Resource item in GetDatabaseItems())
        {
            if (item != null && item.Get(ItemId).AsString() == definition.ItemId)
                return $"The ID \"{definition.ItemId}\" is already taken.";
        }

        if (definition.VariantOf == null)
        {
            if (definition.Model == null)
                return "Pick a model.";
            if (GetModelBounds(definition.Model) == null)
                return "The model has to be a Mesh or a 3D scene that contains at least one.";
            if (string.IsNullOrEmpty(definition.Model.ResourcePath))
                return "The model has to be saved as a file first.";
        }

        foreach (string path in GetOutputPaths(definition))
        {
            if (FileAccess.FileExists(path))
                return $"{path} already exists.";
        }
        return null;
    }

    /// <returns>The files that <see cref="Create"/> writes, the item data is always the first one.</returns>
    public static List<string> GetOutputPaths(PlaceableDefinition definition)
    {
        string id = definition.ItemId;
        if (definition.VariantOf != null)
            return [$"{definition.VariantOf.ResourcePath.GetBaseDir()}/{id}/{id}.tres"];

        return
        [
            $"{ItemsFolder}/{id}/{id}.tres",
            $"{ItemsFolder}/{id}/Item{id}.tscn",
            $"{BuildingsFolder}/{id}/Placed{id}.tscn"
        ];
    }

    /// <returns>The offset that makes a model stand on the floor of its grid cell.</returns>
    public static Vector3 GetRestingOffset(Resource model)
    {
        Aabb? bounds = GetModelBounds(model);
        return bounds == null ? Vector3.Zero : new Vector3(0, -HalfCell - bounds.Value.Position.Y, 0);
    }

    /// <summary>
    /// Creates the assets and registers the item. The created files are deleted again if it fails halfway.
    /// </summary>
    /// <returns>The paths of the created files.</returns>
    public static List<string> Create(PlaceableDefinition definition)
    {
        string error = Validate(definition);
        if (error != null)
            throw new InvalidOperationException(error);

        List<string> paths = GetOutputPaths(definition);
        try
        {
            Resource itemData;
            if (definition.VariantOf != null)
            {
                itemData = definition.VariantOf.Duplicate();
            }
            else
            {
                itemData = Load<Resource>(TemplatePath).Duplicate();
                itemData.Set(ItemScene, SaveScene(BuildItemScene(definition), paths[1]));
                itemData.Set(BuildingScene, SaveScene(BuildPlacedScene(definition), paths[2]));
            }

            itemData.Set(ItemId, definition.ItemId);
            itemData.Set(ItemName, definition.ItemName);
            // Never inherited from a variant's base, two items with the same icon can't be told apart.
            itemData.Set(ItemIcon, definition.Icon);
            if (definition.PlacementSound != null)
                itemData.Set(PlacementSound, definition.PlacementSound);
            if (definition.MaterialOverride != null)
                itemData.Set(MaterialOverride, definition.MaterialOverride);

            Save(itemData, paths[0]);
            AddToDatabase(itemData);
        }
        catch
        {
            foreach (string path in paths)
            {
                if (FileAccess.FileExists(path))
                    DirAccess.RemoveAbsolute(path);
            }
            throw;
        }
        return paths;
    }

    #region Scenes

    /// <summary>The scene that is held in the player's hand, including the placement preview.</summary>
    private static Node BuildItemScene(PlaceableDefinition definition)
    {
        Node root = InstantiateInherited(BaseItemPath, $"Item{definition.ItemId}");
        Aabb bounds = GetModelBounds(definition.Model).Value;

        MeshInstance3D handItem = root.GetNode<MeshInstance3D>("HandItem");
        float scale = HandModelSize / Mathf.Max(bounds.GetLongestAxisSize(), MinShapeSize);
        handItem.Transform = new Transform3D(
            Basis.FromScale(Vector3.One * scale),
            Vector3.Up * HandModelHeight - bounds.GetCenter() * scale
        );
        if (definition.Model is Mesh mesh)
        {
            handItem.Mesh = mesh;
            root.Set(MaterialOverrideMeshes, new Array<MeshInstance3D> { handItem });
        }
        else
        {
            Node3D model = InstantiateModel(definition.Model);
            AddOwned(handItem, model, root);
            root.Set(MaterialOverrideMeshes, GetMeshNodes(model));
        }

        // The preview follows the origin of the block, a child is needed to offset it in a way that respects rotation.
        Vector3 center = bounds.GetCenter() + definition.ModelOffset;
        MeshInstance3D preview = root.GetNode<MeshInstance3D>("PreviewMesh");
        preview.Mesh = null;
        AddOwned(preview, new MeshInstance3D
        {
            Name = "Ghost",
            Position = center,
            Mesh = new BoxMesh { Size = bounds.Size, Material = Load<Material>(PreviewMaterialPath) }
        }, root);

        CollisionShape3D previewShape = root.GetNode<CollisionShape3D>("PreviewCollider/CollisionShape3D");
        previewShape.Position = center;
        previewShape.Shape = new BoxShape3D { Size = GetShapeSize(bounds) * PreviewColliderScale };
        return root;
    }

    /// <summary>The scene that is spawned in the world.</summary>
    private static Node BuildPlacedScene(PlaceableDefinition definition)
    {
        Node root = InstantiateInherited(BasePlacedPath, $"Placed{definition.ItemId}");

        Node3D model = InstantiateModel(definition.Model);
        model.Position += definition.ModelOffset;
        AddOwned(root, model, root);
        root.Set(MaterialOverrideMeshes, GetMeshNodes(model));

        foreach (CollisionShape3D shape in BuildCollision(definition, model))
            AddOwned(root, shape, root);

        if (definition.IsPaintable)
        {
            Node paintable = Load<PackedScene>(PaintablePath).Instantiate(PackedScene.GenEditState.Instance);
            AddOwned(root.GetNode("ComponentHolder"), paintable, root);
            paintable.Set(TargetMeshes, GetMeshNodes(model));
        }
        return root;
    }

    private static List<CollisionShape3D> BuildCollision(PlaceableDefinition definition, Node3D model)
    {
        List<ModelMesh> meshes = GetMeshes(model);
        if (definition.Collision == PlaceableCollision.Box)
        {
            Aabb bounds = GetBounds(meshes);
            return
            [
                new CollisionShape3D
                {
                    Name = nameof(CollisionShape3D),
                    Position = bounds.GetCenter(),
                    Shape = new BoxShape3D { Size = GetShapeSize(bounds) }
                }
            ];
        }

        List<CollisionShape3D> shapes = [];
        foreach (ModelMesh mesh in meshes)
        {
            // The transform is baked into the points because physics shapes don't support being scaled.
            Vector3[] points = mesh.Node.Mesh.CreateConvexShape().Points;
            for (int i = 0; i < points.Length; i++)
                points[i] = mesh.Transform * points[i];

            shapes.Add(new CollisionShape3D
            {
                Name = nameof(CollisionShape3D),
                Shape = new ConvexPolygonShape3D { Points = points }
            });
        }
        return shapes;
    }

    /// <summary>
    /// Same as "New Inherited Scene" in the editor. There is no API for it, so a scene that contains nothing
    /// but the reference to its base is assembled by hand.
    /// </summary>
    private static Node InstantiateInherited(string basePath, string rootName)
    {
        const int noParent = -1, noOwner = -1, noInstance = -1, typeInstantiated = 0x7FFFFFFF;
        PackedScene inherited = new();
        inherited.Set("_bundled", new Dictionary
        {
            ["names"] = new string[] { rootName },
            ["variants"] = new Godot.Collections.Array { Load<PackedScene>(basePath) },
            ["node_count"] = 1,
            // parent, owner, type, name index, instance, property count, group count
            ["nodes"] = new int[] { noParent, noOwner, typeInstantiated, 0, noInstance, 0, 0 },
            ["conn_count"] = 0,
            ["conns"] = System.Array.Empty<int>(),
            ["node_paths"] = new Godot.Collections.Array(),
            ["editable_instances"] = new Godot.Collections.Array(),
            ["base_scene"] = 0,
            ["version"] = 3
        });
        return inherited.Instantiate(PackedScene.GenEditState.Main);
    }

    private static void AddOwned(Node parent, Node child, Node owner)
    {
        parent.AddChild(child, true);
        child.Owner = owner;
    }

    #endregion

    #region Models

    /// <returns>The model as a node called "Model", or null when the resource isn't a 3D model.</returns>
    private static Node3D InstantiateModel(Resource model)
    {
        if (model is Mesh mesh)
            return new MeshInstance3D { Name = "Model", Mesh = mesh };
        if (model is not PackedScene scene)
            return null;

        Node instance = scene.Instantiate(PackedScene.GenEditState.Instance);
        if (instance is Node3D model3D)
        {
            model3D.Name = "Model";
            return model3D;
        }
        instance?.Free();
        return null;
    }

    private static Aabb? GetModelBounds(Resource model)
    {
        Node3D instance = InstantiateModel(model);
        if (instance == null)
            return null;

        List<ModelMesh> meshes = GetMeshes(instance);
        Aabb? bounds = meshes.Count == 0 ? null : GetBounds(meshes);
        instance.Free();
        return bounds;
    }

    private static Aabb GetBounds(List<ModelMesh> meshes)
    {
        Aabb bounds = meshes[0].Transform * meshes[0].Node.Mesh.GetAabb();
        foreach (ModelMesh mesh in meshes)
            bounds = bounds.Merge(mesh.Transform * mesh.Node.Mesh.GetAabb());
        return bounds;
    }

    private static Vector3 GetShapeSize(Aabb bounds) => bounds.Size.Max(Vector3.One * MinShapeSize);

    private static List<ModelMesh> GetMeshes(Node3D model)
    {
        List<ModelMesh> meshes = [];
        CollectMeshes(model, Transform3D.Identity, meshes);
        return meshes;
    }

    private static void CollectMeshes(Node node, Transform3D parentTransform, List<ModelMesh> meshes)
    {
        Transform3D transform = node is Node3D node3D ? parentTransform * node3D.Transform : parentTransform;
        if (node is MeshInstance3D { Mesh: not null } meshInstance)
            meshes.Add(new ModelMesh(meshInstance, transform));
        foreach (Node child in node.GetChildren())
            CollectMeshes(child, transform, meshes);
    }

    private static Array<MeshInstance3D> GetMeshNodes(Node3D model)
    {
        Array<MeshInstance3D> nodes = [];
        foreach (ModelMesh mesh in GetMeshes(model))
            nodes.Add(mesh.Node);
        return nodes;
    }

    #endregion

    #region Files

    private static Array<Resource> GetDatabaseItems()
        => Load<Resource>(DatabasePath).Get(Items).AsGodotArray<Resource>();

    private static void AddToDatabase(Resource itemData)
    {
        Resource database = Load<Resource>(DatabasePath);
        Godot.Collections.Array previousItems = database.Get(Items).AsGodotArray();
        Godot.Collections.Array items = previousItems.Duplicate();
        items.Add(itemData);
        database.Set(Items, items);
        try
        {
            Save(database, DatabasePath);
        }
        catch
        {
            // The editor keeps the database in memory, don't leave a broken item in there.
            database.Set(Items, previousItems);
            throw;
        }
    }

    private static PackedScene SaveScene(Node root, string path)
    {
        PackedScene scene = new();
        Error error = scene.Pack(root);
        root.Free();
        if (error != Error.Ok)
            throw new InvalidOperationException($"Could not pack {path}: {error}");

        Save(scene, path);
        return scene;
    }

    private static void Save(Resource resource, string path)
    {
        DirAccess.MakeDirRecursiveAbsolute(path.GetBaseDir());
        Error error = ResourceSaver.Save(resource, path);
        if (error != Error.Ok)
            throw new InvalidOperationException($"Could not save {path}: {error}");

        // Without its own path, the resource would be embedded into whatever references it.
        resource.TakeOverPath(path);
        // Makes the editor aware of the UID of the file, so references to it are saved with one.
        EditorInterface.Singleton.GetResourceFilesystem().UpdateFile(path);
    }

    private static T Load<T>(string path) where T : Resource
        => ResourceLoader.Load<T>(path) ?? throw new InvalidOperationException($"Could not load {path}");

    #endregion
}
#endif
