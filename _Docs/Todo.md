# Short-term TODO list

---

## Gameplay aspects

- [x] - **Fix entity placement sounds:** Decouple audio from block instantiation so joining players don't get their ears abused by all existing world blocks play placement sounds when loading.
  - [x] - Note: sound still need to be synced via network\*
  - [x] - **Split RGBall into individual dyes:** Replace the monolithic RGBall item with individual color items (e.g., "Red Paint Bucket", "Magenta Paint Bucket").
    - Note: The individual dyes should not be new scripts, they should be different item resources for each color sharing the same base.
  - [x] - **Helper for registering dyes:** It would also be nice to add a custom way to add dyes via `GameRegistries` so each dye would receive their respective items, procedurally generated textures and colors.

- [x] - **Implement inventory system:**
  - [x] - **Structure:** 32-slot list of item stacks (Data: `ItemID`, `Amount`). Max stack: 96 (stackable), 1 (non-stackable).
  - [x] - **Hotbar:** Acts as a "bookmarks" system referencing inventory slots rather than a fixed grid.
  - [x] - **UI/UX:** Grocery-list layout (1x32) or spreadsheet layout (4x8) with built-in sorting (Name, ID, Quantity). Mobile-friendly.
  - [x] - **Creative Mode:** Add a item picker menu to select any item from the registry and inject it into the inventory. Works similarly to that old minecraft too many items mod.
  - [x] - Make some stackable items consumable (like building blocks and paint bubbles)
  - [x] - Make the inventory UI look nicer and more user friendly, consistent with other in-game menus.

---

## Technical aspects

- [x] - Fix naming discrepancy of "Placing" and "Placeable", favouring the "Placeable".
- [x] - Fix player instance race condition on join XXXXXX \*seems to be fixed, needs further stress testing.
- [x] - Have an organized way to synchronize data via Godot's `MultiplayerSynchronizer`.
- [ongoing] - Implement full world state serialization (buildings, players, entities, items) to support saving and sharing world files.
- [x] - Implement the ability for items to store their own custom data that goes beyond just its ID.
- [x] - Build a data-driven system or an editor tool to allow for easier creation of PlaceableItems, currently, you need to define three different assets in order to add a single new building item to the game:
**currently, the basics are:**
  - `PlaceableItemData` : `ItemData` : `Resource` - the item that will be in the registry.
  - `PlaceableItem` : `BaseItem` - The model and item that will be held by the player's hand.
  - `_BasePlaced` : `PackedScene` - the actual in-world placed entity
**so just to add a cube, I had to do this**:
  - `Cube.tres` : `PlaceableItemData` - the data that inherits ItemData that inherits godot's resource.
  - `ItemCube.tscn` : `BasePlaceableItem` contains:
    - HandItem(MeshInstance3D) - the 3d model shown in the player's hands
    - PreviewMesh(MeshInstance3D) - the "ghost" that shows where the building will be placed
    - PreviewCollider(Area3D) `PreviewCollider.cs` - to check whether or not the building is overlapping and should or not be placed.
  - `PlacedCube.tscn` `_BasePlaced`
- [x] - Separate the utils from the project and make it into a reusable addon

---

## UI aspects

- [x] - Finish the settings menu.
  - [x] - Controls
    - [x] - Add a way to change keybinds in-game
  - [x] - Graphics
  - [x] - Audio settings

- [x] - Add a persistent "recent chat messages" overlay so opening the full chat isn't required to read messages.
  - [x] - Make the most recent message fade after some time in function of the length of the message
