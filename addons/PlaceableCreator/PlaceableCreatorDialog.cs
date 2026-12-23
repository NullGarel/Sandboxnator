// CLANKER GENERATED. POTENTIALLY SLOPPY CODE.
// Generated: 202612232012
// Agent/model: Claude Opus 5.6
#if TOOLS
using Godot;
using System;
using System.Collections.Generic;

namespace NullGarel.Sandboxnator.EditorTools;

/// <summary>
/// The form that fills a <see cref="PlaceableDefinition"/>.
/// </summary>
[Tool]
public partial class PlaceableCreatorDialog : ConfirmationDialog
{
    private const int NewModelIndex = 0;

    private List<Resource> _existingPlaceables = [];

    private GridContainer _form;
    private LineEdit _itemId;
    private LineEdit _itemName;
    private OptionButton _source;
    private EditorResourcePicker _model;
    private readonly SpinBox[] _offset = new SpinBox[3];
    private OptionButton _collision;
    private CheckBox _paintable;
    private EditorResourcePicker _icon;
    private EditorResourcePicker _sound;
    private EditorResourcePicker _material;
    private Label _status;

    /// <summary>The rows that only make sense when creating new scenes.</summary>
    private readonly List<Control> _newModelControls = [];

    public override void _Ready()
    {
        Title = "New Placeable Item";
        OkButtonText = "Create";
        // Closed by hand, so the form isn't lost when something goes wrong.
        DialogHideOnOk = false;
        _existingPlaceables = PlaceableGenerator.GetExistingPlaceables();

        BuildForm();
        Confirmed += OnConfirmed;
        VisibilityChanged += OnVisibilityChanged;
        Refresh();
    }

    private void BuildForm()
    {
        VBoxContainer layout = new();
        AddChild(layout);
        _form = new GridContainer { Columns = 2 };
        layout.AddChild(_form);

        _itemId = new LineEdit { PlaceholderText = "SmoothCube" };
        _itemId.TextChanged += _ => Refresh();
        AddRow("ID", _itemId);

        _itemName = new LineEdit();
        _itemName.TextChanged += _ => Refresh();
        AddRow("Name", _itemName, "Taken from the ID when left empty.");

        _source = new OptionButton();
        _source.AddItem("New model");
        foreach (Resource placeable in _existingPlaceables)
            _source.AddItem($"Variant of {placeable.Get("ItemId").AsString()}");
        _source.ItemSelected += _ => Refresh();
        AddRow("Based on", _source, "A variant reuses the scenes of another item, usually with a different material.");

        _model = AddPicker("Model", "Mesh,PackedScene", "A mesh or an imported 3D scene (.gltf, .glb, .blend...).");
        _model.ResourceChanged += OnModelChanged;
        _newModelControls.Add(_model);

        HBoxContainer offsetRow = new();
        for (int i = 0; i < _offset.Length; i++)
        {
            _offset[i] = new SpinBox
            {
                MinValue = -10,
                MaxValue = 10,
                Step = 0.001,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
            };
            offsetRow.AddChild(new Label { Text = "XYZ"[i].ToString() });
            offsetRow.AddChild(_offset[i]);
        }
        AddRow("Model offset", offsetRow,
            "Relative to the center of the grid cell. Picking a model sets it so the model stands on the cell's floor.");
        _newModelControls.Add(offsetRow);

        _collision = new OptionButton();
        _collision.AddItem("Box around the model", (int)PlaceableCollision.Box);
        _collision.AddItem("Convex hull per mesh", (int)PlaceableCollision.ConvexPerMesh);
        AddRow("Collision", _collision);
        _newModelControls.Add(_collision);

        _paintable = new CheckBox { Text = "Can be painted", ButtonPressed = true };
        AddRow("Paintable", _paintable, "Only affects surfaces that use a StandardMaterial3D.");
        _newModelControls.Add(_paintable);

        _material = AddPicker("Material override", nameof(StandardMaterial3D), "Optional.");
        _icon = AddPicker("Icon", nameof(Texture2D), "Shown in the inventory and hotbar.");
        _sound = AddPicker("Placement sound", nameof(AudioStream),
            "When empty, a variant keeps the sound of its base and new models use the one from PlaceableTemplate.tres.");

        _status = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(480, 0)
        };
        layout.AddChild(_status);
    }

    private void AddRow(string label, Control control, string tooltip = "")
    {
        _form.AddChild(new Label
        {
            Text = label,
            TooltipText = tooltip,
            MouseFilter = Control.MouseFilterEnum.Stop
        });
        control.TooltipText = tooltip;
        control.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _form.AddChild(control);
    }

    private EditorResourcePicker AddPicker(string label, string baseType, string tooltip)
    {
        EditorResourcePicker picker = new() { BaseType = baseType };
        picker.ResourceChanged += _ => Refresh();
        AddRow(label, picker, tooltip);
        return picker;
    }

    private void OnModelChanged(Resource model)
    {
        Vector3 offset = model == null ? Vector3.Zero : PlaceableGenerator.GetRestingOffset(model);
        for (int i = 0; i < _offset.Length; i++)
            _offset[i].Value = offset[i];
    }

    private PlaceableDefinition ReadForm()
    {
        string itemId = _itemId.Text.Trim();
        string itemName = _itemName.Text.Trim();
        int source = _source.Selected;
        return new PlaceableDefinition
        {
            ItemId = itemId,
            ItemName = itemName.Length > 0 ? itemName : itemId.Capitalize(),
            VariantOf = source == NewModelIndex ? null : _existingPlaceables[source - 1],
            Model = _model.EditedResource,
            ModelOffset = new Vector3((float)_offset[0].Value, (float)_offset[1].Value, (float)_offset[2].Value),
            Collision = (PlaceableCollision)_collision.GetSelectedId(),
            IsPaintable = _paintable.ButtonPressed,
            MaterialOverride = _material.EditedResource as StandardMaterial3D,
            Icon = _icon.EditedResource as Texture2D,
            PlacementSound = _sound.EditedResource as AudioStream
        };
    }

    private void Refresh()
    {
        PlaceableDefinition definition = ReadForm();
        _itemName.PlaceholderText = definition.ItemId.Capitalize();

        foreach (Control control in _newModelControls)
        {
            control.Visible = definition.VariantOf == null;
            // The label is always right before its control.
            _form.GetChild<Control>(control.GetIndex() - 1).Visible = control.Visible;
        }

        string error = PlaceableGenerator.Validate(definition);
        GetOkButton().Disabled = error != null;
        if (error != null)
        {
            _status.Text = error;
            return;
        }

        _status.Text = "Will create:\n" + string.Join("\n", PlaceableGenerator.GetOutputPaths(definition));
        if (definition.Icon == null)
            _status.Text += "\n\nThere is no icon, the item will look empty in the inventory.";
    }

    private void OnConfirmed()
    {
        List<string> paths;
        try
        {
            paths = PlaceableGenerator.Create(ReadForm());
        }
        catch (Exception exception)
        {
            GD.PushError($"Could not create the placeable item. {exception}");
            _status.Text = exception.Message;
            return;
        }

        GD.Print($"Created placeable item:\n{string.Join("\n", paths)}");
        EditorInterface editor = EditorInterface.Singleton;
        editor.GetResourceFilesystem().Scan();
        // Opened so the result can be checked and tweaked right away.
        for (int i = 1; i < paths.Count; i++)
            editor.OpenSceneFromPath(paths[i]);
        editor.EditResource(ResourceLoader.Load(paths[0]));
        Hide();
    }

    private void OnVisibilityChanged()
    {
        if (!Visible)
            QueueFree();
    }
}
#endif
