// CLANKER GENERATED. POTENTIALLY SLOPPY CODE.
// Generated: 202612231830
// Agent/model: Claude Opus 5.6
using System.Collections.Generic;
using Godot;
using NullGarel.Sandboxnator.Settings;

namespace NullGarel.UI;

/// <summary>
/// List of rebindable actions. Click a binding, then press the new key or mouse button (ESC cancels).
/// Changes stay pending here until the settings menu saves them.
/// </summary>
public partial class KeybindsEditor : VBoxContainer
{
	private const string WaitingForInputText = "Press a key...";

	private readonly Dictionary<string, InputEvent[]> _bindings = [];
	private readonly Dictionary<string, Button[]> _buttons = [];

	private (string Action, int Slot)? _rebinding;

	public override void _Ready()
	{
		SetProcessInput(false);
	}

	/// <summary>
	/// Creates the rows. Should be called once, before loading any settings.
	/// </summary>
	public void Generate()
	{
		AddChild(new HSeparator());
		AddChild(new Label
		{
			Text = "Keybinds",
			HorizontalAlignment = HorizontalAlignment.Center
		});

		GameSettingsData defaults = new();
		foreach (var (action, displayName) in KeyBindings.RebindableActions)
		{
			_bindings[action] = KeyBindings.GetBindings(defaults, action);
			_buttons[action] = new Button[_bindings[action].Length];

			HBoxContainer row = new();
			row.AddChild(new Label
			{
				Text = displayName,
				SizeFlagsHorizontal = SizeFlags.ExpandFill,
				HorizontalAlignment = HorizontalAlignment.Center
			});

			HBoxContainer slots = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
			for (int i = 0; i < _buttons[action].Length; i++)
			{
				int slot = i;
				Button button = new()
				{
					SizeFlagsHorizontal = SizeFlags.ExpandFill,
					ClipText = true
				};
				button.Pressed += () => StartRebinding(action, slot);
				slots.AddChild(button);
				_buttons[action][slot] = button;
			}

			row.AddChild(slots);
			AddChild(row);
		}
		RefreshButtons();
	}

	public void LoadFrom(GameSettingsData settings)
	{
		StopRebinding();
		foreach (var (action, _) in KeyBindings.RebindableActions)
			_bindings[action] = KeyBindings.GetBindings(settings, action);
		RefreshButtons();
	}

	public void SaveTo(GameSettingsData settings)
	{
		settings.KeyBindingOverrides = KeyBindings.CreateOverrides(_bindings);
	}

	public override void _Input(InputEvent inputEvent)
	{
		if (_rebinding is not var (action, slot)) return;
		if (inputEvent is not (InputEventKey or InputEventMouseButton)) return;

		// nothing else should react to the input while waiting for the new binding.
		GetViewport().SetInputAsHandled();

		InputEvent binding = KeyBindings.CreateBinding(inputEvent);
		if (binding == null) return;

		if (inputEvent is InputEventKey key)
		{
			// the chat always listens to enter.
			if (key.Keycode == Key.Enter) return;
			if (key.Keycode == Key.Escape)
			{
				StopRebinding();
				return;
			}
		}

		Rebind(action, slot, binding);
		StopRebinding();
	}

	private void StartRebinding(string action, int slot)
	{
		_rebinding = (action, slot);
		_buttons[action][slot].Text = WaitingForInputText;
		SetProcessInput(true);
	}

	private void StopRebinding()
	{
		_rebinding = null;
		SetProcessInput(false);
		RefreshButtons();
	}

	/// <summary>
	/// If the input is already taken, both bindings are swapped so that no action is left unbound.
	/// </summary>
	private void Rebind(string action, int slot, InputEvent binding)
	{
		InputEvent previous = _bindings[action][slot];
		foreach (InputEvent[] events in _bindings.Values)
		{
			for (int i = 0; i < events.Length; i++)
			{
				if (KeyBindings.IsSameInput(events[i], binding))
					events[i] = previous;
			}
		}
		_bindings[action][slot] = binding;
	}

	private void RefreshButtons()
	{
		foreach (var (action, buttons) in _buttons)
		{
			for (int i = 0; i < buttons.Length; i++)
				buttons[i].Text = KeyBindings.GetDisplayName(_bindings[action][i]);
		}
	}
}
