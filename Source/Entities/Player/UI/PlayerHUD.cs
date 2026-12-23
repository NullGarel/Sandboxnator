using Godot;
using NullGarel.Sandboxnator.Network;
using NullGarel.Sandboxnator.Registry;
using NullGarel.Sandboxnator.Settings;
using NullGarel.Sandboxnator.UI;
using NullGarel.Util.ComponentSystem;
namespace NullGarel.Sandboxnator.Entity;

/// <summary>
/// Centralized component of Graphical User Interface to a player
/// </summary>
[GodotClassName(nameof(PlayerHUD))]
public partial class PlayerHUD : AbstractComponent<Player>, IUiSignalLoader, ISettingsLoader
{
    [ExportCategory("Main Controls")]
    [Export] public Control chatRoot;
    [Export] private PlayerHotBar _hotBar;
    [Export] private PlayerInventoryMenu _inventoryMenu;
    [ExportCategory("CrossHair")]
    [Export] private TextureRect _crossHair;
    [Export] private Texture2D _defaultCrosshair;
    [Export] private Texture2D _interactionCrosshair;
    [ExportCategory("ESC Menu")]
    [Export] private Control _escMenu;
    [Export] private Button _leaveGameBtn;
    [Export] private Button _settingsBtn;

    [ExportCategory("Grid vs snapper information")]
    [Export] private TextureRect _alignmentInformationIcon;
    [Export] private Texture2D _gridIcon;
    [Export] private Texture2D _snapperIcon;

    public bool IsChatOpen { get; set; }
    public bool IsHudBeingUsed { get; private set; }
    public bool IsInventoryOpen => _inventoryMenu.Visible;

    private bool _wasMouseCapturedBeforeInventory;

    private PlayerInput _playerInput;
    private PlayerInteract _playerInteract;

    public override void _Ready()
    {
        _playerInput = GetComponent<PlayerInput>();
        _playerInteract = GetComponent<PlayerInteract>();

        if (!IsMultiplayerAuthority())
            return;

        ConnectUISignals();
        GameRegistries.Instance.OnSettingsChanged += UpdateSettingsData;
        UpdateSettingsData();

        _playerInput.OnUiEscape += () =>
        {
            // the settings menu is drawn over the ESC menu, closing it from behind would resume the game.
            if (IsChatOpen || SandboxnatorMain.Instance.IsSettingsOpen) return;
            if (IsInventoryOpen)
            {
                CloseInventory();
                return;
            }
            //force mouse cursor to show up if it's not there
            if (Input.MouseMode == Input.MouseModeEnum.Captured)
                Input.MouseMode = Input.MouseModeEnum.Visible;

            _escMenu.Visible = !_escMenu.Visible;
        };

        _playerInput.OnToggleInventory += ToggleInventory;
        _hotBar.OnInventoryButtonPressed += ToggleInventory;
        _inventoryMenu.OnCloseRequested += CloseInventory;

        _playerInput.OnChangeSnapMode += isGrid =>
        {
            _alignmentInformationIcon.Texture = isGrid ? _gridIcon : _snapperIcon;
        };
    }

    public override void _Process(double delta)
    {
        if (!IsMultiplayerAuthority()) return;

        IsHudBeingUsed = IsChatOpen || _escMenu.Visible || IsInventoryOpen;
        _crossHair.Texture = _playerInteract.IsFacingInteractable ? _interactionCrosshair : _defaultCrosshair;
    }

    // the interaction crosshair shows the key bound to interact.
    public void UpdateSettingsData()
    {
        InputEvent[] bindings = KeyBindings.GetBindings(GameRegistries.Instance.SettingsData, "interact");
        _interactionCrosshair = KeyBindings.GetPromptIcon(bindings[0]);
    }

    public override void _ExitTree()
    {
        if (GameRegistries.Instance != null)
            GameRegistries.Instance.OnSettingsChanged -= UpdateSettingsData;

        if(!NetworkManager.Instance.HasMultiplayerPeer()) return;
        if (!IsInstanceValid(this)) return;
        if (!IsMultiplayerAuthority()) return;
        DisconnectUISignals();
    }

    public void ToggleInventory()
    {
        if (IsInventoryOpen)
            CloseInventory();
        else
            OpenInventory();
    }

    private void OpenInventory()
    {
        if (IsChatOpen || _escMenu.Visible) return;

        _wasMouseCapturedBeforeInventory = Input.MouseMode == Input.MouseModeEnum.Captured;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        _inventoryMenu.Open();
    }

    private void CloseInventory()
    {
        if (!IsInventoryOpen) return;

        _inventoryMenu.Close();
        if (_wasMouseCapturedBeforeInventory)
            Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    public void ConnectUISignals()
    {
        _settingsBtn.Pressed += SandboxnatorMain.Instance.ToggleSettingsMenu;
        _leaveGameBtn.Pressed += SandboxnatorMain.Instance.LeaveWorld;
    }

    public void DisconnectUISignals()
    {
        _settingsBtn.Pressed -= SandboxnatorMain.Instance.ToggleSettingsMenu;
        _leaveGameBtn.Pressed -= SandboxnatorMain.Instance.LeaveWorld;
    }
}
