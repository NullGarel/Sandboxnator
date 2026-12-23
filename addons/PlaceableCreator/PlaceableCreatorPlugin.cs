// CLANKER GENERATED. POTENTIALLY SLOPPY CODE.
// Generated: 202612232012
// Agent/model: Claude Opus 5.6
#if TOOLS
using Godot;

namespace NullGarel.Sandboxnator.EditorTools;

/// <summary>
/// Adds "New Placeable Item..." to the editor's Project > Tools menu.
/// </summary>
[Tool]
public partial class PlaceableCreatorPlugin : EditorPlugin
{
    private const string MenuItemName = "New Placeable Item...";

    public override void _EnterTree()
    {
        AddToolMenuItem(MenuItemName, new Callable(this, MethodName.OpenDialog));
    }

    public override void _ExitTree()
    {
        RemoveToolMenuItem(MenuItemName);
    }

    private void OpenDialog()
    {
        // Built from scratch every time, so it never shows an outdated list of items.
        PlaceableCreatorDialog dialog = new();
        EditorInterface.Singleton.PopupDialogCentered(dialog, new Vector2I(520, 0));
    }
}
#endif
