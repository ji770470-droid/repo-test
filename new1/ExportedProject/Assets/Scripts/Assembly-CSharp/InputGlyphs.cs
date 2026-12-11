using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

public static class InputGlyphs
{
	private static readonly Dictionary<string, InputKey[]> tagDictionary = new Dictionary<string, InputKey[]>
	{
		{
			"[move]",
			new InputKey[1]
		},
		{
			"[jump]",
			new InputKey[1] { InputKey.Jump }
		},
		{
			"[grab]",
			new InputKey[1] { InputKey.Grab }
		},
		{
			"[grab2]",
			new InputKey[1] { InputKey.Rotate }
		},
		{
			"[sprint]",
			new InputKey[1] { InputKey.Sprint }
		},
		{
			"[crouch]",
			new InputKey[1] { InputKey.Crouch }
		},
		{
			"[map]",
			new InputKey[1] { InputKey.Map }
		},
		{
			"[inventory1]",
			new InputKey[1] { InputKey.Inventory1 }
		},
		{
			"[inventory2]",
			new InputKey[1] { InputKey.Inventory2 }
		},
		{
			"[inventory3]",
			new InputKey[1] { InputKey.Inventory3 }
		},
		{
			"[tumble]",
			new InputKey[1] { InputKey.Tumble }
		},
		{
			"[interact]",
			new InputKey[1] { InputKey.Interact }
		},
		{
			"[push]",
			new InputKey[1] { InputKey.Push }
		},
		{
			"[pull]",
			new InputKey[1] { InputKey.Pull }
		},
		{
			"[chat]",
			new InputKey[1] { InputKey.Chat }
		},
		{
			"[expression1]",
			new InputKey[1] { InputKey.Expression1 }
		},
		{
			"[expression2]",
			new InputKey[1] { InputKey.Expression2 }
		},
		{
			"[expression3]",
			new InputKey[1] { InputKey.Expression3 }
		},
		{
			"[expression4]",
			new InputKey[1] { InputKey.Expression4 }
		},
		{
			"[expression5]",
			new InputKey[1] { InputKey.Expression5 }
		},
		{
			"[expression6]",
			new InputKey[1] { InputKey.Expression6 }
		},
		{
			"[back]",
			new InputKey[1] { InputKey.Back }
		},
		{
			"[aim]",
			new InputKey[1] { InputKey.MouseDelta }
		},
		{
			"[pushPull]",
			new InputKey[1] { InputKey.PushPull }
		},
		{
			"[pushAndPull]",
			new InputKey[2]
			{
				InputKey.Push,
				InputKey.Pull
			}
		}
	};

	private static readonly Dictionary<string, string> GenericMap = new Dictionary<string, string>
	{
		{ "buttonSouth", "generic_button_trigger_a" },
		{ "buttonEast", "generic_button_trigger_b" },
		{ "buttonWest", "generic_button_trigger_c" },
		{ "leftStick", "generic_stick_left" },
		{ "rightStick", "generic_stick_right" }
	};

	private static readonly Dictionary<string, string> XboxMap = new Dictionary<string, string>
	{
		{ "buttonSouth", "xbox_button_a" },
		{ "buttonEast", "xbox_button_b" },
		{ "buttonWest", "xbox_button_x" },
		{ "buttonNorth", "xbox_button_y" },
		{ "leftTrigger", "xbox_lt" },
		{ "rightTrigger", "xbox_rt" },
		{ "leftShoulder", "xbox_lb" },
		{ "rightShoulder", "xbox_rb" },
		{ "leftStick", "xbox_stick_l" },
		{ "rightStick", "xbox_stick_r" },
		{ "leftStickPress", "xbox_stick_l_press" },
		{ "rightStickPress", "xbox_stick_r_press" },
		{ "dpad", "xbox_dpad" },
		{ "start", "xbox_button_start" },
		{ "select", "xbox_button_view" }
	};

	private static readonly Dictionary<string, string> PlayStationMap = new Dictionary<string, string>
	{
		{ "buttonSouth", "playstation_button_cross" },
		{ "buttonEast", "playstation_button_circle" },
		{ "buttonWest", "playstation_button_square" },
		{ "buttonNorth", "playstation_button_triangle" },
		{ "leftTrigger", "playstation_trigger_l2" },
		{ "rightTrigger", "playstation_trigger_r2" },
		{ "leftShoulder", "playstation_trigger_l1" },
		{ "rightShoulder", "playstation_trigger_r1" },
		{ "leftStick", "playstation_stick_l" },
		{ "rightStick", "playstation_stick_r" },
		{ "leftStickPress", "playstation_button_l3" },
		{ "rightStickPress", "playstation_button_r3" },
		{ "dpad", "playstation_dpad" },
		{ "start", "playstation5_button_options" },
		{ "select", "playstation5_button_create" },
		{ "touchpadButton", "playstation5_touchpad" }
	};

	private static readonly Dictionary<string, string> SwitchMap = new Dictionary<string, string>
	{
		{ "buttonSouth", "switch_button_b" },
		{ "buttonEast", "switch_button_a" },
		{ "buttonWest", "switch_button_y" },
		{ "buttonNorth", "switch_button_x" },
		{ "leftTrigger", "switch_button_zl" },
		{ "rightTrigger", "switch_button_zr" },
		{ "leftShoulder", "switch_button_l" },
		{ "rightShoulder", "switch_button_r" },
		{ "leftStick", "switch_stick_l" },
		{ "rightStick", "switch_stick_r" },
		{ "leftStickPress", "switch_stick_l_press" },
		{ "rightStickPress", "switch_stick_r_press" },
		{ "dpad", "switch_dpad" },
		{ "start", "switch_button_plus" },
		{ "select", "switch_button_minus" }
	};

	private static readonly Dictionary<string, string> SteamControllerMap = new Dictionary<string, string>
	{
		{ "buttonSouth", "steam_button_a" },
		{ "buttonEast", "steam_button_b" },
		{ "buttonWest", "steam_button_x" },
		{ "buttonNorth", "steam_button_y" },
		{ "leftTrigger", "steam_lt" },
		{ "rightTrigger", "steam_rt" },
		{ "leftShoulder", "steam_lb" },
		{ "rightShoulder", "steam_rb" },
		{ "leftStick", "steam_stick_left" },
		{ "rightStick", "steam_pad" },
		{ "leftStickPress", "steam_stick_l_press" },
		{ "rightStickPress", "steam_button_rp" },
		{ "dpad", "steam_dpad" },
		{ "start", "steam_button_start_icon" },
		{ "select", "steam_button_back_icon" }
	};

	private static readonly Dictionary<string, string> SteamDeckMap = new Dictionary<string, string>
	{
		{ "buttonSouth", "steamdeck_button_a" },
		{ "buttonEast", "steamdeck_button_b" },
		{ "buttonWest", "steamdeck_button_x" },
		{ "buttonNorth", "steamdeck_button_y" },
		{ "leftTrigger", "steamdeck_button_l2" },
		{ "rightTrigger", "steamdeck_button_r2" },
		{ "leftShoulder", "steamdeck_button_l1" },
		{ "rightShoulder", "steamdeck_button_r1" },
		{ "leftStick", "steamdeck_stick_l" },
		{ "rightStick", "steamdeck_stick_r" },
		{ "leftStickPress", "steamdeck_stick_l_press" },
		{ "rightStickPress", "steamdeck_stick_r_press" },
		{ "dpad", "steamdeck_dpad" },
		{ "start", "steamdeck_button_options" },
		{ "select", "steamdeck_button_view" }
	};

	private static Dictionary<InputDeviceType, InputGlyphSet> _sets;

	private static readonly Dictionary<string, string> CompactKeyNames = new Dictionary<string, string>
	{
		{ "LEFT SHIFT", "LSHIFT" },
		{ "RIGHT SHIFT", "RSHIFT" },
		{ "LEFT CONTROL", "LCTRL" },
		{ "RIGHT CONTROL", "RCTRL" },
		{ "LEFT CTRL", "LCTRL" },
		{ "RIGHT CTRL", "RCTRL" },
		{ "LEFT ALT", "LALT" },
		{ "RIGHT ALT", "RALT" },
		{ "LEFT SYSTEM", "LWIN" },
		{ "RIGHT SYSTEM", "RWIN" },
		{ "LEFT WINDOWS", "LWIN" },
		{ "RIGHT WINDOWS", "RWIN" },
		{ "LEFT COMMAND", "LCMD" },
		{ "RIGHT COMMAND", "RCMD" },
		{ "LEFT META", "LMETA" },
		{ "RIGHT META", "RMETA" },
		{ "PAGE UP", "PGUP" },
		{ "PAGE DOWN", "PGDN" },
		{ "CAPS LOCK", "CAPS" },
		{ "NUM LOCK", "NUMLK" },
		{ "SCROLL LOCK", "SCRLK" },
		{ "PRINT SCREEN", "PRTSC" },
		{ "BACKSPACE", "BKSP" },
		{ "INSERT", "INS" },
		{ "DELETE", "DEL" },
		{ "ESCAPE", "ESC" },
		{ "CONTEXT MENU", "MENU" },
		{ "UP ARROW", "UP" },
		{ "DOWN ARROW", "DOWN" },
		{ "LEFT ARROW", "LEFT" },
		{ "RIGHT ARROW", "RIGHT" }
	};

	public static InputDeviceType CurrentDevice
	{
		get
		{
			if (!(InputManager.instance != null))
			{
				return InputDeviceType.KeyboardMouse;
			}
			return InputManager.instance.CurrentDeviceType;
		}
	}

	public static event Action OnGlyphsChanged;

	public static void NotifyGlyphsChanged()
	{
		OnGlyphsChanged?.Invoke();
	}

	private static Dictionary<string, string> GamepadMap(InputDeviceType device)
	{
		return device switch
		{
			InputDeviceType.Xbox => XboxMap, 
			InputDeviceType.PlayStation => PlayStationMap, 
			InputDeviceType.Switch => SwitchMap, 
			InputDeviceType.SteamController => SteamControllerMap, 
			InputDeviceType.SteamDeck => SteamDeckMap, 
			InputDeviceType.GenericGamepad => GenericMap, 
			_ => null, 
		};
	}

	private static void EnsureSetsLoaded()
	{
		if (_sets != null)
		{
			return;
		}
		_sets = new Dictionary<InputDeviceType, InputGlyphSet>();
		InputGlyphSet[] array = Resources.LoadAll<InputGlyphSet>("Input Glyphs");
		foreach (InputGlyphSet inputGlyphSet in array)
		{
			if (!(inputGlyphSet == null))
			{
				inputGlyphSet.BuildLookup();
				_sets[inputGlyphSet.deviceType] = inputGlyphSet;
			}
		}
	}

	public static void ReloadSets()
	{
		_sets = null;
	}

	private static InputGlyphSet GetSet(InputDeviceType device)
	{
		EnsureSetsLoaded();
		if (!_sets.TryGetValue(device, out var value))
		{
			return null;
		}
		return value;
	}

	public static string GetGlyphName(InputKey key)
	{
		return GetGlyphName(key, CurrentDevice);
	}

	public static string GetGlyphName(InputKey key, InputDeviceType device)
	{
		if (InputManager.instance == null)
		{
			return null;
		}
		return GlyphNameForPath(InputManager.instance.GetActiveControlPath(key, device), device);
	}

	public static Sprite GetSprite(InputKey key)
	{
		return GetSprite(key, CurrentDevice);
	}

	public static Sprite GetSprite(InputKey key, InputDeviceType device)
	{
		if (InputManager.instance == null)
		{
			return null;
		}
		string glyphName = GlyphNameForPath(InputManager.instance.GetActiveControlPath(key, device), device, out var glyphDevice);
		InputGlyphSet set = GetSet(glyphDevice);
		if (set == null)
		{
			return null;
		}
		return set.GetSprite(glyphName);
	}

	public static string GetSpriteTag(InputKey key)
	{
		return GetSpriteTag(key, CurrentDevice);
	}

	public static string GetSpriteTag(InputKey key, InputDeviceType device)
	{
		if (key == InputKey.Movement)
		{
			return GetMovementTag(device);
		}
		return TagForPath((InputManager.instance != null) ? InputManager.instance.GetActiveControlPath(key, device) : null, device, key);
	}

	public static string GetSpriteTags(InputKey[] keys, InputDeviceType device, bool compact = false)
	{
		HashSet<string> hashSet = new HashSet<string>();
		foreach (InputKey inputKey in keys)
		{
			if (inputKey == InputKey.Movement)
			{
				hashSet.Add(GetMovementTag(device));
				continue;
			}
			string path = ((InputManager.instance != null) ? InputManager.instance.GetActiveControlPath(inputKey, device) : null);
			hashSet.Add(TagForPath(path, device, inputKey, compact));
		}
		return string.Join("/", hashSet);
	}

	public static string ReplaceTags(string text, string textPrefix = "", string textSuffix = "", bool compact = false)
	{
		if (string.IsNullOrEmpty(text))
		{
			return text;
		}
		InputDeviceType currentDevice = CurrentDevice;
		foreach (KeyValuePair<string, InputKey[]> item in tagDictionary)
		{
			if (text.Contains(item.Key))
			{
				string spriteTags = GetSpriteTags(item.Value, currentDevice, compact);
				bool flag = spriteTags.Contains("<sprite");
				text = text.Replace(item.Key, flag ? spriteTags : (textPrefix + spriteTags + textSuffix));
			}
		}
		return text;
	}

	private static string GetMovementTag(InputDeviceType device)
	{
		InputManager instance = InputManager.instance;
		if (instance == null)
		{
			return string.Empty;
		}
		if (device != InputDeviceType.KeyboardMouse)
		{
			return TagForPath(instance.GetActiveControlPath(InputKey.Movement, device), device, InputKey.Movement);
		}
		StringBuilder stringBuilder = new StringBuilder();
		MovementDirection[] array = new MovementDirection[4]
		{
			MovementDirection.Up,
			MovementDirection.Left,
			MovementDirection.Down,
			MovementDirection.Right
		};
		foreach (MovementDirection direction in array)
		{
			string movementKeyString = instance.GetMovementKeyString(direction);
			stringBuilder.Append(TagForPath(movementKeyString, device, InputKey.Movement));
		}
		return stringBuilder.ToString();
	}

	private static string TagForPath(string path, InputDeviceType device, InputKey keyForFallback, bool compact = false)
	{
		string text = GlyphNameForPath(path, device, out var glyphDevice);
		InputGlyphSet set = GetSet(glyphDevice);
		if (set != null && !string.IsNullOrEmpty(text) && set.HasGlyph(text) && !string.IsNullOrEmpty(set.ResolvedSpriteAssetName))
		{
			return "<sprite=\"" + set.ResolvedSpriteAssetName + "\" name=\"" + text + "\">";
		}
		string text2 = FallbackText(path, keyForFallback);
		if (!compact)
		{
			return text2;
		}
		return CompactKeyName(text2);
	}

	private static string FallbackText(string path, InputKey keyForFallback)
	{
		if (!string.IsNullOrEmpty(path))
		{
			string text = InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
			if (!string.IsNullOrEmpty(text))
			{
				return text.ToUpper();
			}
		}
		if (InputManager.instance != null)
		{
			return InputManager.instance.InputDisplayGet(keyForFallback, KeyType.InputKey, MovementDirection.Up);
		}
		return string.Empty;
	}

	private static string CompactKeyName(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return name;
		}
		if (name.StartsWith("NUMPAD ", StringComparison.Ordinal))
		{
			string text = name.Substring(7);
			return "NUM" + ((text == "ENTER") ? "ENT" : text);
		}
		if (!CompactKeyNames.TryGetValue(name, out var value))
		{
			return name;
		}
		return value;
	}

	private static void ParsePath(string path, out string deviceToken, out string control, out string subControl)
	{
		deviceToken = null;
		control = null;
		subControl = null;
		if (!string.IsNullOrEmpty(path))
		{
			int num = path.IndexOf('<');
			int num2 = path.IndexOf('>');
			if (num >= 0 && num2 > num)
			{
				deviceToken = path.Substring(num + 1, num2 - num - 1);
			}
			string text = ((num2 >= 0) ? path.Substring(num2 + 1) : path);
			text = text.TrimStart('/');
			int num3 = text.IndexOf('/');
			if (num3 >= 0)
			{
				control = text.Substring(0, num3);
				subControl = text.Substring(num3 + 1).Trim('/');
			}
			else
			{
				control = text;
			}
		}
	}

	public static string GlyphNameForPath(string path, InputDeviceType device)
	{
		InputDeviceType glyphDevice;
		return GlyphNameForPath(path, device, out glyphDevice);
	}

	private static string GlyphNameForPath(string path, InputDeviceType device, out InputDeviceType glyphDevice)
	{
		glyphDevice = device;
		ParsePath(path, out var deviceToken, out var control, out var subControl);
		if (string.IsNullOrEmpty(control))
		{
			return null;
		}
		if (device == InputDeviceType.KeyboardMouse)
		{
			return KeyboardMouseGlyph(deviceToken, control);
		}
		if (control == "dpad")
		{
			switch (subControl)
			{
			case "left":
			case "up":
			case "right":
			case "down":
				if (device == InputDeviceType.Switch)
				{
					return "switch_" + subControl;
				}
				glyphDevice = ((device == InputDeviceType.GenericGamepad) ? InputDeviceType.Xbox : device);
				break;
			}
		}
		Dictionary<string, string> dictionary = GamepadMap(glyphDevice);
		if (dictionary != null && dictionary.TryGetValue(control, out var value))
		{
			if (control == "dpad" && !string.IsNullOrEmpty(subControl))
			{
				return value + "_" + subControl;
			}
			return value;
		}
		return null;
	}

	private static string KeyboardMouseGlyph(string deviceToken, string control)
	{
		if (deviceToken != null && (deviceToken.IndexOf("Mouse", StringComparison.OrdinalIgnoreCase) >= 0 || deviceToken.IndexOf("Pointer", StringComparison.OrdinalIgnoreCase) >= 0))
		{
			switch (control)
			{
			case "leftButton":
				return "mouse_left";
			case "rightButton":
				return "mouse_right";
			case "middleButton":
				return "mouse_scroll";
			case "backButton":
				return "mouse_side_back";
			case "forwardButton":
				return "mouse_side_forward";
			case "scroll":
				return "mouse_scroll_vertical";
			case "position":
			case "delta":
				return "mouse_move";
			default:
				return "mouse";
			}
		}
		return null;
	}
}
