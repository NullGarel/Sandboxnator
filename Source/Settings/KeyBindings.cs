// CLANKER GENERATED. POTENTIALLY SLOPPY CODE.
// Generated: 202612231830
// Agent/model: Claude Opus 5.6
using System.Collections.Generic;
using System.Linq;
using Godot;
using GodotArray = Godot.Collections.Array<Godot.InputEvent>;
using BindingOverrides = Godot.Collections.Dictionary<string, Godot.Collections.Array<Godot.InputEvent>>;
namespace NullGarel.Sandboxnator.Settings;

/// <summary>
/// Reads and applies the player's custom keyboard/mouse bindings on top of the project's input map.
/// Every keyboard/mouse event an action has in the project settings is a "slot" that can be rebound.
/// Gamepad events are left as they are.
/// </summary>
public static class KeyBindings
{
    /// <summary>
    /// The actions shown in the settings menu, in display order.
    /// sb_ui_escape is deliberately left out so the player can always reach the menu.
    /// </summary>
    public static readonly (string Action, string DisplayName)[] RebindableActions =
    [
        ("mv_forward", "Move forward"),
        ("mv_backward", "Move backward"),
        ("mv_left", "Move left"),
        ("mv_right", "Move right"),
        ("mv_jump", "Jump"),
        ("mv_sprint", "Sprint"),
        ("fly", "Toggle fly"),
        ("look_up", "Look up"),
        ("look_down", "Look down"),
        ("look_left", "Look left"),
        ("look_right", "Look right"),
        ("use_primary", "Use item (primary)"),
        ("use_secondary", "Use item (secondary)"),
        ("interact", "Interact"),
        ("build_rotate_cw", "Rotate clockwise"),
        ("build_rotate_ccw", "Rotate counter-clockwise"),
        ("build_change_snap", "Change snap mode"),
        ("use_increment", "Next item"),
        ("use_decrement", "Previous item"),
        ("hotbar_1", "Hotbar slot 1"),
        ("hotbar_2", "Hotbar slot 2"),
        ("hotbar_3", "Hotbar slot 3"),
        ("hotbar_4", "Hotbar slot 4"),
        ("hotbar_5", "Hotbar slot 5"),
        ("hotbar_6", "Hotbar slot 6"),
        ("hotbar_7", "Hotbar slot 7"),
        ("hotbar_8", "Hotbar slot 8"),
        ("hotbar_9", "Hotbar slot 9"),
        ("sb_ui_inventory", "Inventory"),
        ("sb_ui_show_chat", "Chat"),
        ("toggle_capture", "Toggle mouse cursor"),
    ];

    /// <summary>
    /// The bindings an action has with the given settings, one per slot.
    /// </summary>
    public static InputEvent[] GetBindings(GameSettingsData settings, string action)
    {
        InputEvent[] bindings = GetDefaultBindings(action);
        if (settings.KeyBindingOverrides.TryGetValue(action, out GodotArray overrides))
        {
            for (int i = 0; i < bindings.Length && i < overrides.Count; i++)
                bindings[i] = overrides[i] ?? bindings[i];
        }
        return bindings;
    }

    /// <summary>
    /// Keeps only the actions that differ from the defaults, so untouched ones follow future default changes.
    /// </summary>
    public static BindingOverrides CreateOverrides(IReadOnlyDictionary<string, InputEvent[]> bindings)
    {
        BindingOverrides overrides = [];
        foreach (var (action, events) in bindings)
        {
            if (!events.SequenceEqual(GetDefaultBindings(action), InputComparer))
                overrides[action] = [.. events];
        }
        return overrides;
    }

    public static void Apply(GameSettingsData settings)
    {
        foreach (var (action, _) in RebindableActions)
        {
            InputMap.ActionEraseEvents(action);

            foreach (InputEvent inputEvent in GetDefaultEvents(action).Where(e => !IsKeyboardOrMouse(e)))
                InputMap.ActionAddEvent(action, inputEvent);

            foreach (InputEvent inputEvent in GetBindings(settings, action))
                InputMap.ActionAddEvent(action, inputEvent);
        }
    }

    /// <summary>
    /// Turns raw player input into a clean binding, without modifiers, position or a specific device.
    /// </summary>
    /// <returns>null if the event is not a key or mouse button press.</returns>
    public static InputEvent CreateBinding(InputEvent inputEvent)
    {
        const int allDevices = -1;
        return inputEvent switch
        {
            InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: not Key.None } key =>
                new InputEventKey { Device = allDevices, PhysicalKeycode = key.PhysicalKeycode },
            // some virtual keyboards don't report a physical key.
            InputEventKey { Pressed: true, Echo: false, Keycode: not Key.None } key =>
                new InputEventKey { Device = allDevices, Keycode = key.Keycode },
            InputEventMouseButton { Pressed: true } mouse =>
                new InputEventMouseButton { Device = allDevices, ButtonIndex = mouse.ButtonIndex },
            _ => null
        };
    }

    public static bool IsSameInput(InputEvent a, InputEvent b) => InputComparer.Equals(a, b);

    public static string GetDisplayName(InputEvent binding) => binding switch
    {
        InputEventKey key => OS.GetKeycodeString(GetKeyLabel(key)),
        InputEventMouseButton mouse => mouse.ButtonIndex switch
        {
            MouseButton.Left => "Left click",
            MouseButton.Right => "Right click",
            MouseButton.Middle => "Middle click",
            MouseButton.WheelUp => "Wheel up",
            MouseButton.WheelDown => "Wheel down",
            MouseButton.WheelLeft => "Wheel left",
            MouseButton.WheelRight => "Wheel right",
            _ => $"Mouse {(int)mouse.ButtonIndex}"
        },
        _ => "-"
    };

    /// <summary>
    /// Icon of the key/button from the input prompt pack, or a generic one if the pack doesn't have it.
    /// </summary>
    public static Texture2D GetPromptIcon(InputEvent binding)
    {
        const string iconFolder = "res://_ThirdParty/KenneyInputPrompts/Keyboard & Mouse/Vector";
        string iconName = binding switch
        {
            InputEventMouseButton { ButtonIndex: MouseButton.Left } => "mouse_left",
            InputEventMouseButton { ButtonIndex: MouseButton.Right } => "mouse_right",
            InputEventMouseButton { ButtonIndex: MouseButton.WheelUp } => "mouse_scroll_up",
            InputEventMouseButton { ButtonIndex: MouseButton.WheelDown } => "mouse_scroll_down",
            InputEventMouseButton => "mouse",
            _ => $"keyboard_{GetDisplayName(binding).ToLowerInvariant()}"
        };

        string path = $"{iconFolder}/{iconName}.svg";
        return GD.Load<Texture2D>(ResourceLoader.Exists(path) ? path : $"{iconFolder}/keyboard.svg");
    }

    /// <summary>
    /// The key as printed on the player's keyboard layout.
    /// </summary>
    private static Key GetKeyLabel(InputEventKey key)
    {
        if (key.PhysicalKeycode == Key.None)
            return key.Keycode;

        Key label = DisplayServer.KeyboardGetKeycodeFromPhysical(key.PhysicalKeycode);
        return label == Key.None ? key.PhysicalKeycode : label;
    }

    private static InputEvent[] GetDefaultBindings(string action) =>
        [.. GetDefaultEvents(action).Where(IsKeyboardOrMouse)];

    // InputMap holds the customized events, the defaults always come from the project settings.
    private static GodotArray GetDefaultEvents(string action) =>
        ProjectSettings.GetSetting($"input/{action}").AsGodotDictionary()["events"].AsGodotArray<InputEvent>();

    private static bool IsKeyboardOrMouse(InputEvent inputEvent) =>
        inputEvent is InputEventKey or InputEventMouseButton;

    private static readonly IEqualityComparer<InputEvent> InputComparer =
        EqualityComparer<InputEvent>.Create((a, b) => (a, b) switch
        {
            (InputEventKey x, InputEventKey y) =>
                x.PhysicalKeycode == y.PhysicalKeycode && x.Keycode == y.Keycode,
            (InputEventMouseButton x, InputEventMouseButton y) => x.ButtonIndex == y.ButtonIndex,
            _ => false
        });
}
