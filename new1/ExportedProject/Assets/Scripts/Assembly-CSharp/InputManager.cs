using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.InputSystem.XInput;

public class InputManager : MonoBehaviour
{
	private struct UINavigateMirror
	{
		public int navigateIndex;

		public int movementIndex;

		public string suffix;
	}

	[Serializable]
	public class ControlLocalizationPair
	{
		public string controlPath;

		public LocalizedAsset LocalizedAsset;
	}

	public enum RumbleThockType
	{
		LetterTap = 0,
		ConfirmTap = 1,
		Deny = 2,
		BigButton = 3,
		MenuDown = 4,
		MenuUp = 5
	}

	[Serializable]
	public class ExcludedControlEntry
	{
		public InputKey inputKey;

		public List<string> excludedPaths = new List<string>();
	}

	private class GamepadRumbleAnimation
	{
		private CameraShake source;

		private float strength;

		private float strengthMax;

		private float strengthLoss;

		private float strengthLossTimer;

		internal void Add(CameraShake _source, float _strength, float _time)
		{
			if (source != _source)
			{
				Reset();
			}
			if (!(_source.StrengthMax <= 0f))
			{
				float value = Mathf.Clamp01(_strength / _source.StrengthMax);
				float num = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.25f, value));
				_strength *= num * num;
				if (!(_strength <= strength))
				{
					source = _source;
					strengthMax = _source.StrengthMax;
					strengthLoss = _source.StrengthLoss;
					strength = Mathf.Min(strength + _strength, strengthMax);
					strengthLossTimer = Mathf.Max(_time, strengthLossTimer);
				}
			}
		}

		internal float Tick(CameraShake _source)
		{
			if (!source || source != _source)
			{
				Reset();
				return 0f;
			}
			if (strength <= 0f)
			{
				return 0f;
			}
			float result = Mathf.Sqrt(Mathf.Clamp01(strength / strengthMax));
			if (strengthLossTimer > 0f)
			{
				strengthLossTimer = Mathf.Max(0f, strengthLossTimer - Time.deltaTime);
				return result;
			}
			strength = Mathf.Max(0f, strength - strengthLoss * Time.deltaTime);
			if (strength <= 0.1f)
			{
				strength = 0f;
			}
			return result;
		}

		internal void Reset()
		{
			source = null;
			strength = 0f;
			strengthMax = 0f;
			strengthLoss = 0f;
			strengthLossTimer = 0f;
		}
	}

	public static InputManager instance;

	[HideInInspector]
	public bool textInputsActivePrevFrame;

	[HideInInspector]
	public bool externalTextInputActivePrevFrame;

	private float gamepadTextInputBlockTimer;

	private bool gamepadTextInputBlockAllowKeyboard;

	private const int BINDINGS_VERSION = 2;

	internal const string SchemeKeyboardMouse = "Keyboard&Mouse";

	internal const string SchemeGamepad = "Gamepad";

	private const string LEGACY_DEFAULT_KEYBINDINGS_FILENAME = "DefaultKeyBindings.es3";

	internal const string CURRENT_KEYBINDINGS_FILENAME = "CurrentKeyBindings.es3";

	public List<ExcludedControlEntry> excludedControls = new List<ExcludedControlEntry>();

	private Dictionary<InputKey, InputAction> inputActions;

	private Dictionary<InputKey, bool> inputToggleKeyboardMouse;

	private Dictionary<InputKey, bool> inputToggleGamepad;

	internal Dictionary<InputPercentSetting, int> inputPercentSettings;

	private Dictionary<MovementDirection, int> movementBindingIndices;

	private List<UINavigateMirror> uiNavigateMirrors;

	private Dictionary<InputKey, List<string>> defaultBindingPaths;

	private Dictionary<InputKey, bool> defaultInputToggleStatesKeyboardMouse;

	private Dictionary<InputKey, bool> defaultInputToggleStatesGamepad;

	private Dictionary<InputPercentSetting, int> defaultInputPercentSettings;

	private readonly Dictionary<string, char> numpadKeyLookup = new Dictionary<string, char>
	{
		{ "/Keyboard/numpadDivide", '/' },
		{ "/Keyboard/numpadMultiply", '*' },
		{ "/Keyboard/numpadPlus", '+' },
		{ "/Keyboard/numpadMinus", '-' },
		{ "/Keyboard/numpadPeriod", '.' },
		{ "/Keyboard/numpadEquals", '=' },
		{ "/Keyboard/numpad1", '1' },
		{ "/Keyboard/numpad2", '2' },
		{ "/Keyboard/numpad3", '3' },
		{ "/Keyboard/numpad4", '4' },
		{ "/Keyboard/numpad5", '5' },
		{ "/Keyboard/numpad6", '6' },
		{ "/Keyboard/numpad7", '7' },
		{ "/Keyboard/numpad8", '8' },
		{ "/Keyboard/numpad9", '9' },
		{ "/Keyboard/numpad0", '0' }
	};

	public List<ControlLocalizationPair> localizedKeyboardActionsList = new List<ControlLocalizationPair>();

	public List<ControlLocalizationPair> localizedMouseActionsList = new List<ControlLocalizationPair>();

	private readonly Dictionary<string, LocalizedAsset> localizedKeyboardActions = new Dictionary<string, LocalizedAsset>();

	private readonly Dictionary<string, LocalizedAsset> localizedMouseActions = new Dictionary<string, LocalizedAsset>();

	public UnityEvent<string> keyboardLayoutChangedEvents = new UnityEvent<string>();

	internal float inputChangeDebounceTimer;

	private const float MouseDeviceSwitchDelta = 2f;

	private const float GamepadHeldStickAmount = 0.2f;

	private const float GamepadRecentInputTime = 2f;

	private float gamepadRecentInputTimer;

	private float vehicleGamepadOverrideTimer;

	private int vehicleGamepadOverrideFrame = -2;

	internal float disableMovementTimer;

	internal float disableAimingTimer;

	private List<InputKey> disableControlsExceptList;

	private float disableControlsExceptTimer;

	private List<InputKey> disableControlsIncludeList;

	private float disableControlsIncludeTimer;

	private string keyboardLayout;

	internal float mouseSensitivity = 0.1f;

	private const float ThockPower = 1f;

	private const float ThockClickTime = 0.01f;

	private const float ThockLetterTapPower = 0.28f;

	private const float ThockConfirmTapPower = 0.75f;

	private const float ThockDenyPower = 0.85f;

	private const float ThockBigButtonPower = 1f;

	private const float ThockMenuDownPower = 0.3f;

	private const float ThockMenuUpPower = 0.3f;

	private float rumbleThockTimer;

	private float rumbleThockStrength;

	private int rumbleThockPriority;

	private int rumbleThockFrame = -1;

	private readonly GamepadRumbleAnimation rumbleImpactAnimation = new GamepadRumbleAnimation();

	private readonly GamepadRumbleAnimation rumbleShakeAnimation = new GamepadRumbleAnimation();

	private Gamepad rumbleGamepad;

	private float rumbleImpactStrength;

	private float rumbleImpactTimer;

	private float rumbleShakeStrength;

	private float rumbleShakeTimer;

	private float rumbleShakeSmoothed;

	private float rumbleOverrideStrength;

	private float rumbleOverrideTimer;

	private Vector2 rumbleContinuousStrength;

	private float rumbleContinuousTimer;

	private float rumbleLowFrequency;

	private float rumbleHighFrequency;

	private int gamepadAimFrame = -1;

	private Vector2 gamepadAimDelta;

	private float gamepadAimAccelerationTime;

	private Vector2 gamepadAimAccelerationDirection;

	private Dictionary<string, InputKey> tagDictionary = new Dictionary<string, InputKey>();

	internal InputActionRebindingExtensions.RebindingOperation rebindingOperation;

	private InputSystem_Actions inputSystemActions;

	private readonly HashSet<InputAction> heldFromUIActions = new HashSet<InputAction>();

	public InputModes CurrentMode { get; private set; }

	public InputDeviceType CurrentDeviceType { get; private set; }

	public event Action<InputDeviceType> OnDeviceTypeChanged;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		if (instance == null)
		{
			instance = this;
			UnityEngine.Object.DontDestroyOnLoad(base.gameObject);
			InitializeInputs();
			StoreDefaultBindings();
			UpdateLocalizedActionDictionaries();
		}
		else
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}

	private void Start()
	{
		try
		{
			InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.ResetAndDisableAllDevices;
		}
		catch (Exception message)
		{
			Debug.LogError(message);
		}
		try
		{
			if (ES3.FileExists("DefaultKeyBindings.es3"))
			{
				ES3.DeleteFile("DefaultKeyBindings.es3");
				Debug.Log("Deleted leftover default keybinds file: DefaultKeyBindings.es3");
			}
		}
		catch
		{
		}
		if (!ES3.FileExists(new ES3Settings("CurrentKeyBindings.es3", ES3.Location.File)))
		{
			SaveCurrentKeyBindings("CurrentKeyBindings.es3");
		}
		LoadKeyBindings("CurrentKeyBindings.es3");
	}

	private void LateUpdate()
	{
		GamepadRumbleTick();
		if (inputChangeDebounceTimer > 0f)
		{
			inputChangeDebounceTimer = Mathf.Max(0f, inputChangeDebounceTimer - Time.unscaledDeltaTime);
		}
		if (gamepadRecentInputTimer > 0f)
		{
			gamepadRecentInputTimer = Mathf.Max(0f, gamepadRecentInputTimer - Time.unscaledDeltaTime);
		}
		textInputsActivePrevFrame = !SemiFunc.NoTextInputsActive();
		externalTextInputActivePrevFrame = !SemiFunc.NoExternalTextInputActive();
		if (gamepadTextInputBlockTimer > 0f)
		{
			gamepadTextInputBlockTimer -= Time.unscaledDeltaTime;
		}
		if (gamepadAimFrame != Time.frameCount)
		{
			gamepadAimAccelerationTime = 0f;
		}
		if (heldFromUIActions.Count > 0)
		{
			heldFromUIActions.RemoveWhere((InputAction action) => !ActionButtonHeld(action));
		}
	}

	private void FixedUpdate()
	{
		float num = Mathf.Min(Time.fixedDeltaTime, 0.05f);
		if (disableMovementTimer > 0f)
		{
			disableMovementTimer -= num;
		}
		if (disableAimingTimer > 0f)
		{
			disableAimingTimer -= num;
		}
		if (disableControlsExceptTimer > 0f)
		{
			disableControlsExceptTimer -= num;
		}
		if (disableControlsIncludeTimer > 0f)
		{
			disableControlsIncludeTimer -= num;
		}
		if ((object)keyboardLayout != Keyboard.current.keyboardLayout)
		{
			Debug.Log("[Input Manager] Input layout switched from [" + keyboardLayout + "] to [" + Keyboard.current.keyboardLayout + "].");
			keyboardLayout = Keyboard.current.keyboardLayout;
			keyboardLayoutChangedEvents.Invoke(keyboardLayout);
		}
	}

	public void OverrideVehicleGamepad(float time = 0.1f)
	{
		float num = Time.unscaledTime + time;
		vehicleGamepadOverrideTimer = Mathf.Max(vehicleGamepadOverrideTimer, num);
		vehicleGamepadOverrideFrame = Time.frameCount;
	}

	private bool VehicleGamepadOverrideActive()
	{
		if (CurrentMode != InputModes.Gamepad)
		{
			return false;
		}
		if (!(vehicleGamepadOverrideTimer > Time.unscaledTime))
		{
			return Time.frameCount <= vehicleGamepadOverrideFrame + 1;
		}
		return true;
	}

	public bool VehicleInputAllowed()
	{
		if (!Application.isFocused || !SemiFunc.NoTextInputsActive())
		{
			return false;
		}
		if (!inputSystemActions.Player.enabled || disableMovementTimer > 0f)
		{
			return false;
		}
		if ((bool)GameDirector.instance && GameDirector.instance.DisableInput)
		{
			return false;
		}
		if ((bool)PlayerController.instance && PlayerController.instance.InputDisableTimer > 0f)
		{
			return false;
		}
		if (disableControlsExceptTimer > 0f && (disableControlsExceptList == null || !disableControlsExceptList.Contains(InputKey.Movement)))
		{
			return false;
		}
		if (disableControlsIncludeTimer > 0f && disableControlsIncludeList != null && disableControlsIncludeList.Contains(InputKey.Movement))
		{
			return false;
		}
		return true;
	}

	public bool VehicleGamepadInputAllowed()
	{
		if (!VehicleInputAllowed() || CurrentMode != InputModes.Gamepad)
		{
			return false;
		}
		if (Gamepad.current != null)
		{
			return Gamepad.current.enabled;
		}
		return false;
	}

	private void VehicleGamepadBindingsSetup()
	{
		VehicleGamepadBindingAdd(InputKey.VehicleAccelerate, "<Gamepad>/leftStick/up", InputActionType.Value, "Axis");
		VehicleGamepadBindingAdd(InputKey.VehicleBrake, "<Gamepad>/leftStick/down", InputActionType.Value, "Axis");
		VehicleGamepadBindingAdd(InputKey.VehicleDriftLeft, "<Gamepad>/rightShoulder", InputActionType.Button, "Button");
		VehicleGamepadBindingAdd(InputKey.VehicleDriftRight, "<Gamepad>/leftShoulder", InputActionType.Button, "Button");
		inputActions[InputKey.VehicleAccelerate].AddBinding("<Keyboard>/w", null, null, "Keyboard&Mouse");
		inputActions[InputKey.VehicleBrake].AddBinding("<Keyboard>/s", null, null, "Keyboard&Mouse");
		inputActions[InputKey.VehicleDriftLeft].AddBinding("<Keyboard>/a", null, null, "Keyboard&Mouse");
		inputActions[InputKey.VehicleDriftRight].AddBinding("<Keyboard>/d", null, null, "Keyboard&Mouse");
		inputToggleKeyboardMouse.Add(InputKey.VehicleGrab, value: true);
		inputToggleGamepad.Add(InputKey.VehicleGrab, value: true);
	}

	private void VehicleGamepadBindingAdd(InputKey key, string path, InputActionType type, string controlType)
	{
		InputAction inputAction = inputSystemActions.Player.Get().AddAction(key.ToString(), type);
		inputAction.expectedControlType = controlType;
		InputActionSetupExtensions.BindingSyntax bindingSyntax = inputAction.AddBinding(path, null, null, "Gamepad");
		if (type == InputActionType.Value)
		{
			bindingSyntax.WithProcessor("axisDeadzone");
		}
		inputActions[key] = inputAction;
	}

	private void ExpressionWheelBindingSetup()
	{
		InputAction inputAction = inputSystemActions.Player.Get().AddAction("ExpressionWheel", InputActionType.Button);
		inputAction.expectedControlType = "Button";
		inputAction.AddBinding("<Gamepad>/buttonNorth", null, null, "Gamepad");
		inputAction.AddBinding("<Keyboard>/g", null, null, "Keyboard&Mouse");
		inputActions[InputKey.ExpressionWheel] = inputAction;
		inputToggleKeyboardMouse.Add(InputKey.ExpressionWheel, value: false);
		inputToggleGamepad.Add(InputKey.ExpressionWheel, value: false);
	}

	public bool ExpressionWheelInputAllowed()
	{
		if (!Application.isFocused || !inputSystemActions.Player.enabled || rebindingOperation != null)
		{
			return false;
		}
		if (!LevelGenerator.Instance || !LevelGenerator.Instance.Generated || !SemiFunc.NoTextInputsActive())
		{
			return false;
		}
		if ((bool)MenuManager.instance && (bool)MenuManager.instance.currentMenuPage)
		{
			return false;
		}
		if ((bool)GameDirector.instance && GameDirector.instance.DisableInput)
		{
			return false;
		}
		if ((bool)PlayerController.instance && PlayerController.instance.InputDisableTimer > 0f)
		{
			return false;
		}
		if (!PlayerAvatar.instance || PlayerAvatar.instance.isDisabled || PlayerAvatar.instance.deadSet)
		{
			return false;
		}
		if (disableMovementTimer > 0f || VehicleInputBlocked(InputKey.ExpressionWheel) || VehicleGamepadControlReserved(InputKey.ExpressionWheel))
		{
			return false;
		}
		if (CurrentMode == InputModes.Gamepad && (Gamepad.current == null || !Gamepad.current.enabled))
		{
			return false;
		}
		if ((bool)PlayerExpressionsUI.instance && (bool)PlayerExpressionsUI.instance.wheel && PlayerExpressionsUI.instance.wheel.isActiveAndEnabled)
		{
			return PlayerExpressionsUI.instance.wheel.Ready;
		}
		return false;
	}

	public bool ExpressionWheelActive()
	{
		if (!ExpressionWheelInputAllowed())
		{
			return false;
		}
		if (PlayerExpressionsUI.instance.wheel.InputActive)
		{
			return true;
		}
		return KeyDown(InputKey.ExpressionWheel);
	}

	private bool ExpressionWheelUsesLeftStick()
	{
		if (CurrentMode == InputModes.Gamepad)
		{
			return inputPercentSettings[InputPercentSetting.ExpressionWheelRightStickGamepad] == 0;
		}
		return false;
	}

	private bool ExpressionWheelLookReserved()
	{
		if (!ExpressionWheelUsesLeftStick())
		{
			return ExpressionWheelActive();
		}
		return false;
	}

	public Vector2 ExpressionWheelLookGet()
	{
		if (!ExpressionWheelActive())
		{
			return Vector2.zero;
		}
		InputKey key = ((!ExpressionWheelUsesLeftStick()) ? InputKey.MouseDelta : InputKey.Movement);
		if (VehicleInputBlocked(key))
		{
			return Vector2.zero;
		}
		if (CurrentMode == InputModes.Gamepad)
		{
			Gamepad current = Gamepad.current;
			if (current == null || !current.enabled)
			{
				return Vector2.zero;
			}
			return Vector2.ClampMagnitude((ExpressionWheelUsesLeftStick() ? current.leftStick : current.rightStick).ReadValue(), 1f);
		}
		if (!inputActions.TryGetValue(InputKey.MouseDelta, out var value) || !value.enabled || !(value.activeControl is Vector2Control vector2Control) || vector2Control.device != Mouse.current)
		{
			return Vector2.zero;
		}
		return vector2Control.ReadValue();
	}

	private bool ExpressionWheelControlReserved(InputKey key)
	{
		if (key == InputKey.ExpressionWheel || !ExpressionWheelActive())
		{
			return false;
		}
		if (key == InputKey.Movement && ExpressionWheelUsesLeftStick())
		{
			return true;
		}
		switch (key)
		{
		case InputKey.MouseDelta:
			return !ExpressionWheelUsesLeftStick();
		case InputKey.Rotate:
		case InputKey.PushPull:
			return true;
		default:
		{
			if (!inputActions.TryGetValue(key, out var value) || !inputActions.TryGetValue(InputKey.ExpressionWheel, out var value2))
			{
				return false;
			}
			InputControl activeControl = value2.activeControl;
			if (activeControl == null)
			{
				return false;
			}
			foreach (InputControl control in value.controls)
			{
				if (control == activeControl)
				{
					return true;
				}
			}
			return false;
		}
		}
	}

	private bool VehicleInputBlocked(InputKey key)
	{
		if (!(disableControlsExceptTimer > 0f) || (disableControlsExceptList != null && disableControlsExceptList.Contains(key)))
		{
			if (disableControlsIncludeTimer > 0f && disableControlsIncludeList != null)
			{
				return disableControlsIncludeList.Contains(key);
			}
			return false;
		}
		return true;
	}

	public bool VehicleGamepadLookAllowed()
	{
		if (ExpressionWheelLookReserved() || !VehicleGamepadInputAllowed() || disableAimingTimer > 0f || VehicleInputBlocked(InputKey.MouseDelta))
		{
			return false;
		}
		if ((bool)CameraAim.Instance)
		{
			if (!CameraAim.Instance.AimTargetActive)
			{
				return !CameraAim.Instance.overrideAimStop;
			}
			return false;
		}
		return true;
	}

	private Vector2 VehicleGamepadLookInputGet()
	{
		if (!VehicleGamepadLookAllowed())
		{
			return Vector2.zero;
		}
		if (!inputActions.TryGetValue(InputKey.MouseDelta, out var value) || !value.enabled || !(value.activeControl is Vector2Control vector2Control) || vector2Control.device != Gamepad.current)
		{
			return Vector2.zero;
		}
		return Vector2.ClampMagnitude(vector2Control.ReadValue(), 1f);
	}

	public float VehicleGamepadLookGet()
	{
		return VehicleGamepadLookInputGet().y;
	}

	private float VehicleGamepadActionValueGet(InputKey key)
	{
		if (VehicleInputBlocked(key))
		{
			return 0f;
		}
		if (!inputActions.TryGetValue(key, out var value) || !value.enabled || value.activeControl == null || value.activeControl.device != Gamepad.current)
		{
			return 0f;
		}
		return value.ReadValue<float>();
	}

	public void VehicleGamepadInputUpdate(ItemVehicle.VehicleGamepad gamepad, bool allowDrifting = true)
	{
		if (!VehicleGamepadInputAllowed())
		{
			gamepad.InputUpdate(Vector2.zero, 0f, 0f, leftShoulder: false, rightShoulder: false);
			return;
		}
		Vector2 stick = VehicleGamepadLookInputGet();
		float acceleration = VehicleGamepadActionValueGet(InputKey.VehicleAccelerate);
		float brake = VehicleGamepadActionValueGet(InputKey.VehicleBrake);
		bool leftShoulder = allowDrifting && VehicleGamepadActionValueGet(InputKey.VehicleDriftLeft) > 0f && KeyHold(InputKey.VehicleDriftLeft);
		bool rightShoulder = allowDrifting && VehicleGamepadActionValueGet(InputKey.VehicleDriftRight) > 0f && KeyHold(InputKey.VehicleDriftRight);
		gamepad.InputUpdate(stick, acceleration, brake, leftShoulder, rightShoulder);
	}

	public float VehicleThrottleGet()
	{
		if (!VehicleInputAllowed())
		{
			return 0f;
		}
		bool num = KeyHold(InputKey.VehicleAccelerate);
		bool flag = KeyHold(InputKey.VehicleBrake);
		return (num ? 1f : 0f) - (flag ? 1f : 0f);
	}

	public float VehicleSteeringGet()
	{
		if (!VehicleInputAllowed())
		{
			return 0f;
		}
		bool flag = KeyHold(InputKey.VehicleDriftLeft);
		return (KeyHold(InputKey.VehicleDriftRight) ? 1f : 0f) - (flag ? 1f : 0f);
	}

	private static bool VehicleControlsOverlap(InputControl control, InputControl vehicleControl)
	{
		InputControl inputControl = control;
		while (inputControl != null && !(inputControl is InputDevice))
		{
			if (inputControl == vehicleControl)
			{
				return true;
			}
			inputControl = inputControl.parent;
		}
		InputControl inputControl2 = vehicleControl;
		while (inputControl2 != null && !(inputControl2 is InputDevice))
		{
			if (inputControl2 == control)
			{
				return true;
			}
			inputControl2 = inputControl2.parent;
		}
		return false;
	}

	private bool VehicleGamepadControlReserved(InputKey key)
	{
		if (!VehicleGamepadOverrideActive())
		{
			return false;
		}
		switch (key)
		{
		case InputKey.Grab:
			return false;
		case InputKey.MouseDelta:
			return true;
		case InputKey.VehicleAccelerate:
		case InputKey.VehicleBrake:
		case InputKey.VehicleDriftLeft:
		case InputKey.VehicleDriftRight:
			return false;
		default:
		{
			if (!inputActions.TryGetValue(key, out var value))
			{
				return false;
			}
			if (value.actionMap != inputSystemActions.Player.Get() && key != InputKey.PushPull)
			{
				return false;
			}
			foreach (InputControl control in value.controls)
			{
				if (control.device != Gamepad.current)
				{
					continue;
				}
				for (InputKey inputKey = InputKey.VehicleAccelerate; inputKey <= InputKey.VehicleDriftRight; inputKey++)
				{
					foreach (InputControl control2 in inputActions[inputKey].controls)
					{
						if (VehicleControlsOverlap(control, control2))
						{
							return true;
						}
					}
				}
			}
			return false;
		}
		}
	}

	private void OnDestroy()
	{
		InputSystem.onActionChange -= OnAnyGameplayInput;
		InputSystem.onDeviceChange -= GamepadRumbleDeviceChanged;
		GamepadRumbleReset();
	}

	internal void GamepadRumbleShake(CameraShake _source, float _strength, float _time)
	{
		if (base.isActiveAndEnabled && GamepadRumbleAvailable() && inputSystemActions.Player.enabled && !(Time.timeScale <= 0f) && (bool)GameDirector.instance && GameDirector.instance.currentState == GameDirector.gameState.Main && inputPercentSettings[InputPercentSetting.RumbleGamepad] > 0 && (bool)_source && float.IsFinite(_strength) && float.IsFinite(_time))
		{
			if (_source == GameDirector.instance.CameraImpact)
			{
				rumbleImpactAnimation.Add(_source, _strength, _time);
			}
			else if (_source == GameDirector.instance.CameraShake)
			{
				rumbleShakeAnimation.Add(_source, _strength, _time);
			}
		}
	}

	private void GamepadRumbleAnimationTick()
	{
		float num = rumbleImpactAnimation.Tick(GameDirector.instance.CameraImpact);
		float num2 = rumbleShakeAnimation.Tick(GameDirector.instance.CameraShake);
		if (num > 0f)
		{
			OverrideGamepadRumble(num, _impact: true);
		}
		if (num2 > 0f)
		{
			OverrideGamepadRumble(num2, _impact: false);
		}
	}

	public void GamepadRumbleThock(RumbleThockType _type)
	{
		if (!base.isActiveAndEnabled || !GamepadRumbleAvailable())
		{
			return;
		}
		float value;
		int num;
		switch (_type)
		{
		default:
			return;
		case RumbleThockType.LetterTap:
			value = 0.28f;
			num = 0;
			break;
		case RumbleThockType.ConfirmTap:
			value = 0.75f;
			num = 3;
			break;
		case RumbleThockType.Deny:
			value = 0.85f;
			num = 4;
			break;
		case RumbleThockType.BigButton:
			value = 1f;
			num = 2;
			break;
		case RumbleThockType.MenuDown:
			value = 0.3f;
			num = 1;
			break;
		case RumbleThockType.MenuUp:
			value = 0.3f;
			num = 1;
			break;
		}
		float num2 = Mathf.Clamp01(value) * Mathf.Clamp01(1f);
		if (!(num2 <= 0f))
		{
			if (rumbleGamepad != null && rumbleGamepad != Gamepad.current)
			{
				GamepadRumbleReset();
			}
			if (!(rumbleThockTimer > 0f) || (num >= rumbleThockPriority && (num != rumbleThockPriority || rumbleThockFrame != Time.frameCount)))
			{
				rumbleThockStrength = num2;
				rumbleThockPriority = num;
				rumbleThockFrame = Time.frameCount;
				rumbleThockTimer = 0.01f;
			}
		}
	}

	private Vector2 GamepadRumbleThockTick()
	{
		if (rumbleThockTimer <= 0f)
		{
			return Vector2.zero;
		}
		Vector2 result = new Vector2(0f, rumbleThockStrength);
		rumbleThockTimer = Mathf.Max(0f, rumbleThockTimer - Time.unscaledDeltaTime);
		return result;
	}

	private bool GamepadRumbleAvailable()
	{
		Gamepad current = Gamepad.current;
		if (CurrentMode == InputModes.Gamepad && Application.isFocused && current != null && current.added && current.enabled && inputSystemActions != null)
		{
			if (!inputSystemActions.Player.enabled)
			{
				return inputSystemActions.UI.enabled;
			}
			return true;
		}
		return false;
	}

	private void GamepadRumbleGameplayReset()
	{
		rumbleImpactAnimation.Reset();
		rumbleShakeAnimation.Reset();
		rumbleImpactStrength = 0f;
		rumbleImpactTimer = 0f;
		rumbleShakeStrength = 0f;
		rumbleShakeTimer = 0f;
		rumbleShakeSmoothed = 0f;
		rumbleOverrideStrength = 0f;
		rumbleOverrideTimer = 0f;
		rumbleContinuousStrength = Vector2.zero;
		rumbleContinuousTimer = 0f;
	}

	public void GamepadRumbleOverride(float _strength, float _time)
	{
		if (base.isActiveAndEnabled && GamepadRumbleAvailable() && !(_time <= 0f) && !float.IsNaN(_strength) && !float.IsInfinity(_strength) && !float.IsNaN(_time) && !float.IsInfinity(_time))
		{
			if (rumbleGamepad != null && rumbleGamepad != Gamepad.current)
			{
				GamepadRumbleReset();
			}
			rumbleOverrideStrength = Mathf.Clamp01(_strength);
			rumbleOverrideTimer = _time;
		}
	}

	internal void GamepadRumbleContinuous(float _lowFrequency, float _highFrequency, float _time = 0.05f)
	{
		if (base.isActiveAndEnabled && GamepadRumbleAvailable() && inputSystemActions.Player.enabled && !(_time <= 0f) && float.IsFinite(_time) && float.IsFinite(_lowFrequency) && float.IsFinite(_highFrequency))
		{
			if (rumbleGamepad != null && rumbleGamepad != Gamepad.current)
			{
				GamepadRumbleReset();
			}
			rumbleContinuousStrength = new Vector2(Mathf.Clamp01(_lowFrequency), Mathf.Clamp01(_highFrequency));
			rumbleContinuousTimer = _time;
		}
	}

	public void OverrideGamepadRumble(float _strength, bool _impact, float _time = 0.1f)
	{
		if (base.isActiveAndEnabled)
		{
			if (_impact)
			{
				rumbleImpactStrength = Mathf.Clamp01(_strength);
				rumbleImpactTimer = Mathf.Max(rumbleImpactTimer, _time);
			}
			else
			{
				rumbleShakeStrength = Mathf.Clamp01(_strength);
				rumbleShakeTimer = Mathf.Max(rumbleShakeTimer, _time);
			}
		}
	}

	private void GamepadRumbleTick()
	{
		Gamepad current = Gamepad.current;
		if (!GamepadRumbleAvailable())
		{
			GamepadRumbleReset();
			return;
		}
		if (rumbleGamepad != null && rumbleGamepad != current)
		{
			GamepadRumbleReset();
			return;
		}
		float num = Mathf.Clamp01((float)inputPercentSettings[InputPercentSetting.RumbleGamepad] / 100f);
		if (num <= 0f)
		{
			GamepadRumbleReset();
			return;
		}
		rumbleGamepad = current;
		if (Time.timeScale <= 0f || !GameDirector.instance || (GameDirector.instance.currentState != GameDirector.gameState.Main && GameDirector.instance.currentState != GameDirector.gameState.Death) || !inputSystemActions.Player.enabled)
		{
			GamepadRumbleGameplayReset();
		}
		else
		{
			GamepadRumbleAnimationTick();
		}
		if (rumbleImpactTimer <= 0f)
		{
			rumbleImpactStrength = 0f;
		}
		if (rumbleShakeTimer <= 0f)
		{
			rumbleShakeStrength = 0f;
		}
		rumbleShakeSmoothed = Mathf.MoveTowards(rumbleShakeSmoothed, rumbleShakeStrength, 4f * Time.unscaledDeltaTime);
		Vector2 vector = GamepadRumbleThockTick();
		float num2 = Mathf.Max(rumbleImpactStrength, rumbleShakeSmoothed * 0.35f);
		float num3 = Mathf.Max(rumbleImpactStrength * 0.8f, rumbleShakeSmoothed * 0.15f);
		if (rumbleContinuousTimer > 0f)
		{
			num2 = Mathf.Max(num2, rumbleContinuousStrength.x);
			num3 = Mathf.Max(num3, rumbleContinuousStrength.y);
		}
		if (rumbleOverrideTimer > 0f)
		{
			num2 = rumbleOverrideStrength;
			num3 = rumbleOverrideStrength * 0.8f;
		}
		float lowFrequency = Mathf.Max(num2, vector.x) * num;
		float highFrequency = Mathf.Max(num3, vector.y) * num;
		GamepadRumbleSet(lowFrequency, highFrequency);
		if (rumbleContinuousTimer > 0f)
		{
			rumbleContinuousTimer = Mathf.Max(0f, rumbleContinuousTimer - Time.unscaledDeltaTime);
		}
		if (rumbleOverrideTimer > 0f)
		{
			rumbleOverrideTimer = Mathf.Max(0f, rumbleOverrideTimer - Time.unscaledDeltaTime);
		}
		if (rumbleImpactTimer > 0f)
		{
			rumbleImpactTimer = Mathf.Max(0f, rumbleImpactTimer - Time.unscaledDeltaTime);
		}
		if (rumbleShakeTimer > 0f)
		{
			rumbleShakeTimer = Mathf.Max(0f, rumbleShakeTimer - Time.unscaledDeltaTime);
		}
	}

	private void GamepadRumbleSet(float _lowFrequency, float _highFrequency)
	{
		if (!Mathf.Approximately(rumbleLowFrequency, _lowFrequency) || !Mathf.Approximately(rumbleHighFrequency, _highFrequency))
		{
			rumbleGamepad.SetMotorSpeeds(_lowFrequency, _highFrequency);
			rumbleLowFrequency = _lowFrequency;
			rumbleHighFrequency = _highFrequency;
		}
	}

	internal void GamepadRumbleReset()
	{
		if (rumbleGamepad != null && rumbleGamepad.added)
		{
			rumbleGamepad.ResetHaptics();
		}
		rumbleGamepad = null;
		GamepadRumbleGameplayReset();
		rumbleThockTimer = 0f;
		rumbleThockStrength = 0f;
		rumbleThockPriority = 0;
		rumbleThockFrame = -1;
		rumbleLowFrequency = 0f;
		rumbleHighFrequency = 0f;
	}

	private void OnEnable()
	{
		if (instance == this)
		{
			InputSystem.onDeviceChange += GamepadRumbleDeviceChanged;
		}
	}

	private void OnDisable()
	{
		InputSystem.onDeviceChange -= GamepadRumbleDeviceChanged;
		GamepadRumbleReset();
	}

	private void OnApplicationFocus(bool _focused)
	{
		if (!_focused)
		{
			GamepadRumbleReset();
		}
	}

	private void OnApplicationPause(bool _paused)
	{
		if (_paused)
		{
			GamepadRumbleReset();
		}
	}

	private void OnApplicationQuit()
	{
		GamepadRumbleReset();
	}

	private void GamepadRumbleDeviceChanged(InputDevice _device, InputDeviceChange _change)
	{
		if (_device == rumbleGamepad && (_change == InputDeviceChange.Disconnected || _change == InputDeviceChange.Removed || _change == InputDeviceChange.Disabled || _change == InputDeviceChange.SoftReset || _change == InputDeviceChange.HardReset))
		{
			GamepadRumbleReset();
		}
	}

	private void UpdateLocalizedActionDictionaries()
	{
		foreach (ControlLocalizationPair localizedKeyboardActions in localizedKeyboardActionsList)
		{
			this.localizedKeyboardActions.Add(localizedKeyboardActions.controlPath, localizedKeyboardActions.LocalizedAsset);
		}
		foreach (ControlLocalizationPair localizedMouseActions in localizedMouseActionsList)
		{
			this.localizedMouseActions.Add(localizedMouseActions.controlPath, localizedMouseActions.LocalizedAsset);
		}
	}

	internal void InitializeInputs()
	{
		inputSystemActions = new InputSystem_Actions();
		InputSystem.onActionChange += OnAnyGameplayInput;
		inputActions = new Dictionary<InputKey, InputAction>();
		movementBindingIndices = new Dictionary<MovementDirection, int>();
		inputToggleKeyboardMouse = new Dictionary<InputKey, bool>();
		inputToggleGamepad = new Dictionary<InputKey, bool>();
		InputAction movement = inputSystemActions.Player.Movement;
		inputActions[InputKey.Movement] = movement;
		inputActions[InputKey.UINavigate] = inputSystemActions.UI.Navigate;
		inputActions[InputKey.UIClick] = inputSystemActions.UI.Click;
		inputActions[InputKey.UITabLeft] = inputSystemActions.UI.TabLeft;
		inputActions[InputKey.UITabRight] = inputSystemActions.UI.TabRight;
		ReadOnlyArray<InputBinding> bindings = movement.bindings;
		for (int i = 0; i < bindings.Count; i++)
		{
			InputBinding inputBinding = bindings[i];
			if (inputBinding.isPartOfComposite)
			{
				switch (inputBinding.name.ToLower())
				{
				case "up":
					movementBindingIndices[MovementDirection.Up] = i;
					break;
				case "down":
					movementBindingIndices[MovementDirection.Down] = i;
					break;
				case "left":
					movementBindingIndices[MovementDirection.Left] = i;
					break;
				case "right":
					movementBindingIndices[MovementDirection.Right] = i;
					break;
				}
			}
		}
		InputAction inputAction = new InputAction("Scroll");
		inputAction.AddBinding("<Mouse>/scroll/y");
		inputActions[InputKey.Scroll] = inputAction;
		InputAction jump = inputSystemActions.Player.Jump;
		inputActions[InputKey.Jump] = jump;
		jump = inputSystemActions.Player.Use;
		inputActions[InputKey.Interact] = jump;
		jump = new InputAction("MouseInput", InputActionType.Value, "<Pointer>/position");
		inputActions[InputKey.MouseInput] = jump;
		InputAction push = inputSystemActions.Player.Push;
		inputActions[InputKey.Push] = push;
		InputAction pull = inputSystemActions.Player.Pull;
		inputActions[InputKey.Pull] = pull;
		InputAction pushPull = inputSystemActions.Player.PushPull;
		inputActions[InputKey.PushPull] = pushPull;
		inputToggleKeyboardMouse.Add(InputKey.PushPull, value: false);
		inputToggleGamepad.Add(InputKey.PushPull, value: false);
		jump = inputSystemActions.Application.Menu;
		inputActions[InputKey.Menu] = jump;
		jump = inputSystemActions.Application.Back;
		inputActions[InputKey.Back] = jump;
		jump = inputSystemActions.Application.BackEditor;
		inputActions[InputKey.BackEditor] = jump;
		jump = inputSystemActions.Application.DebugConsole;
		inputActions[InputKey.DebugConsole] = jump;
		jump = inputSystemActions.Application.Chat;
		inputActions[InputKey.Chat] = jump;
		jump = inputSystemActions.Player.Map;
		inputActions[InputKey.Map] = jump;
		inputToggleKeyboardMouse.Add(InputKey.Map, value: false);
		inputToggleGamepad.Add(InputKey.Map, value: false);
		jump = inputSystemActions.Application.ChatConfirm;
		inputActions[InputKey.ChatConfirm] = jump;
		jump = inputSystemActions.Player.Grab;
		inputActions[InputKey.Grab] = jump;
		inputToggleKeyboardMouse.Add(InputKey.Grab, value: false);
		inputToggleGamepad.Add(InputKey.Grab, value: false);
		jump = inputSystemActions.Player.Rotate;
		inputActions[InputKey.Rotate] = jump;
		jump = inputSystemActions.Player.Crouch;
		inputActions[InputKey.Crouch] = jump;
		inputToggleKeyboardMouse.Add(InputKey.Crouch, value: false);
		inputToggleGamepad.Add(InputKey.Crouch, value: true);
		jump = inputSystemActions.Application.ChatDelete;
		inputActions[InputKey.ChatDelete] = jump;
		jump = inputSystemActions.Player.Tumble;
		inputActions[InputKey.Tumble] = jump;
		jump = inputSystemActions.Player.Sprint;
		inputActions[InputKey.Sprint] = jump;
		inputToggleKeyboardMouse.Add(InputKey.Sprint, value: false);
		inputToggleGamepad.Add(InputKey.Sprint, value: true);
		jump = inputSystemActions.Player.MouseDelta;
		inputActions[InputKey.MouseDelta] = jump;
		inputActions[InputKey.Inventory1] = inputSystemActions.Player.Inventory1;
		inputActions[InputKey.Inventory2] = inputSystemActions.Player.Inventory2;
		inputActions[InputKey.Inventory3] = inputSystemActions.Player.Inventory3;
		inputActions[InputKey.SpectateNext] = inputSystemActions.Player.SpectateNext;
		inputActions[InputKey.SpectatePrevious] = inputSystemActions.Player.SpectatePrevious;
		jump = inputSystemActions.Application.PushToTalk;
		inputActions[InputKey.PushToTalk] = jump;
		jump = inputSystemActions.Application.ToggleMute;
		inputActions[InputKey.ToggleMute] = jump;
		inputPercentSettings = new Dictionary<InputPercentSetting, int>();
		inputPercentSettings[InputPercentSetting.MouseSensitivity] = 50;
		inputPercentSettings[InputPercentSetting.GrabCursorDriftMouseAndKeyboard] = 0;
		inputPercentSettings[InputPercentSetting.GrabCursorDriftGamepad] = 20;
		inputPercentSettings[InputPercentSetting.GrabCursorDriftSpeedMouseAndKeyboard] = 50;
		inputPercentSettings[InputPercentSetting.GrabCursorDriftSpeedGamepad] = 5;
		inputPercentSettings[InputPercentSetting.MeleeGrabCursorDriftMouseAndKeyboard] = 0;
		inputPercentSettings[InputPercentSetting.MeleeGrabCursorDriftGamepad] = 50;
		inputPercentSettings[InputPercentSetting.MeleeGrabCursorDriftSpeedMouseAndKeyboard] = 50;
		inputPercentSettings[InputPercentSetting.MeleeGrabCursorDriftSpeedGamepad] = 50;
		inputPercentSettings[InputPercentSetting.AimSensitivityGamepad] = 40;
		inputPercentSettings[InputPercentSetting.AimAccelerationGamepad] = 50;
		inputPercentSettings[InputPercentSetting.AimInvertVerticalGamepad] = 0;
		inputPercentSettings[InputPercentSetting.RumbleGamepad] = 100;
		inputPercentSettings[InputPercentSetting.ExpressionWheelRightStickGamepad] = 0;
		inputPercentSettings[InputPercentSetting.RotationSensitivityGamepad] = 50;
		jump = new InputAction("Expression1", InputActionType.Value, "<Keyboard>/5");
		inputActions[InputKey.Expression1] = jump;
		inputToggleKeyboardMouse.Add(InputKey.Expression1, value: true);
		inputToggleGamepad.Add(InputKey.Expression1, value: true);
		jump = new InputAction("Expression2", InputActionType.Value, "<Keyboard>/6");
		inputActions[InputKey.Expression2] = jump;
		jump = new InputAction("Expression3", InputActionType.Value, "<Keyboard>/7");
		inputActions[InputKey.Expression3] = jump;
		jump = new InputAction("Expression4", InputActionType.Value, "<Keyboard>/8");
		inputActions[InputKey.Expression4] = jump;
		jump = new InputAction("Expression5", InputActionType.Value, "<Keyboard>/9");
		inputActions[InputKey.Expression5] = jump;
		jump = new InputAction("Expression6", InputActionType.Value, "<Keyboard>/0");
		inputActions[InputKey.Expression6] = jump;
		VehicleGamepadBindingsSetup();
		ExpressionWheelBindingSetup();
		foreach (InputAction value in inputActions.Values)
		{
			value.Enable();
		}
		inputSystemActions.Application.Enable();
		CacheUINavigateMirrorBindings();
		SyncUINavigateWithMovement();
	}

	public void OnAnyGameplayInput(object obj, InputActionChange change)
	{
		if (change != InputActionChange.ActionPerformed)
		{
			return;
		}
		InputControl inputControl = (obj as InputAction)?.activeControl;
		if (inputControl != null && inputControl.IsActuated() && !(inputControl is ButtonControl { isPressed: false }))
		{
			if (inputControl.device is Gamepad)
			{
				gamepadRecentInputTimer = 2f;
			}
			if (!MouseDeltaTooSmallForDeviceSwitch(inputControl) && TryClassifyDevice(inputControl.device, out var deviceType))
			{
				bool bypassDebounce = inputControl is ButtonControl;
				SetDeviceType(deviceType, bypassDebounce);
			}
		}
	}

	private bool MouseDeltaTooSmallForDeviceSwitch(InputControl _control)
	{
		if (!(_control.device is Mouse mouse) || _control != mouse.delta)
		{
			return false;
		}
		return mouse.delta.ReadValue().sqrMagnitude < 4f;
	}

	private bool GamepadHeld()
	{
		foreach (Gamepad item in Gamepad.all)
		{
			if (!item.enabled)
			{
				continue;
			}
			if (item.leftStick.ReadValue().magnitude > 0.2f || item.rightStick.ReadValue().magnitude > 0.2f)
			{
				return true;
			}
			foreach (InputControl allControl in item.allControls)
			{
				if (allControl is ButtonControl { synthetic: false, isPressed: not false })
				{
					return true;
				}
			}
		}
		return false;
	}

	private bool TryClassifyDevice(InputDevice device, out InputDeviceType deviceType)
	{
		if (device is Keyboard || device is Mouse)
		{
			deviceType = InputDeviceType.KeyboardMouse;
			return true;
		}
		if (device is Gamepad gamepad)
		{
			deviceType = ClassifyGamepad(gamepad);
			return true;
		}
		deviceType = InputDeviceType.KeyboardMouse;
		return false;
	}

	private InputDeviceType ClassifyGamepad(Gamepad gamepad)
	{
		if (gamepad is XInputController)
		{
			return InputDeviceType.Xbox;
		}
		if (gamepad is DualShockGamepad)
		{
			return InputDeviceType.PlayStation;
		}
		string text = gamepad.layout ?? string.Empty;
		string text2 = gamepad.description.product ?? string.Empty;
		if (text.IndexOf("Switch", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("NPad", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return InputDeviceType.Switch;
		}
		if (text.IndexOf("Steam", StringComparison.OrdinalIgnoreCase) >= 0 || text2.IndexOf("Steam", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			if (text.IndexOf("Deck", StringComparison.OrdinalIgnoreCase) < 0 && text2.IndexOf("Deck", StringComparison.OrdinalIgnoreCase) < 0)
			{
				return InputDeviceType.SteamController;
			}
			return InputDeviceType.SteamDeck;
		}
		return InputDeviceType.GenericGamepad;
	}

	private void SetDeviceType(InputDeviceType deviceType, bool bypassDebounce = false)
	{
		if (CurrentDeviceType == deviceType)
		{
			inputChangeDebounceTimer = 0.5f;
		}
		else if ((!(inputChangeDebounceTimer > 0f) || bypassDebounce) && (deviceType != InputDeviceType.KeyboardMouse || !(gamepadRecentInputTimer > 0f) || !GamepadHeld()))
		{
			inputChangeDebounceTimer = 0.5f;
			InputModes mode = ((deviceType != InputDeviceType.KeyboardMouse) ? InputModes.Gamepad : InputModes.MouseAndKeyboard);
			SetMode(mode);
			CurrentDeviceType = deviceType;
			Debug.Log("[InputManager] Input device changed to: " + deviceType);
			OnDeviceTypeChanged?.Invoke(deviceType);
			InputGlyphs.NotifyGlyphsChanged();
		}
	}

	private void SetMode(InputModes mode)
	{
		if (CurrentMode != mode)
		{
			GamepadRumbleReset();
			CurrentMode = mode;
			Debug.Log("[InputManager] Input mode changed to: " + mode);
		}
	}

	public int GetActiveBindingIndex(InputAction action)
	{
		return GetActiveBindingIndex(action, CurrentDeviceType);
	}

	public int GetActiveBindingIndex(InputAction action, InputDeviceType deviceType)
	{
		string scheme = ((deviceType == InputDeviceType.KeyboardMouse) ? "Keyboard&Mouse" : "Gamepad");
		return GetActiveBindingIndexForScheme(action, scheme);
	}

	public int GetActiveBindingIndexForScheme(InputAction action, string scheme, int occurrence = 0)
	{
		if (action == null)
		{
			return -1;
		}
		ReadOnlyArray<InputBinding> bindings = action.bindings;
		int num = 0;
		for (int i = 0; i < bindings.Count; i++)
		{
			InputBinding binding = bindings[i];
			if (!binding.isComposite && BindingMatchesScheme(binding, scheme))
			{
				if (num == occurrence)
				{
					return i;
				}
				num++;
			}
		}
		if (occurrence > 0)
		{
			return -1;
		}
		for (int j = 0; j < bindings.Count; j++)
		{
			if (!bindings[j].isComposite)
			{
				return j;
			}
		}
		return 0;
	}

	private static bool BindingMatchesScheme(InputBinding binding, string scheme)
	{
		if (string.IsNullOrEmpty(binding.groups))
		{
			return scheme == "Keyboard&Mouse";
		}
		string[] array = binding.groups.Split(';');
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i].Trim().Equals(scheme, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	public string GetActiveControlPath(InputKey key)
	{
		return GetActiveControlPath(key, CurrentDeviceType);
	}

	public string GetActiveControlPath(InputKey key, InputDeviceType deviceType)
	{
		InputAction action = GetAction(key);
		if (action == null)
		{
			return null;
		}
		int activeBindingIndex = GetActiveBindingIndex(action, deviceType);
		if (activeBindingIndex < 0 || activeBindingIndex >= action.bindings.Count)
		{
			return null;
		}
		return action.bindings[activeBindingIndex].effectivePath;
	}

	public void SwitchToPlayerInputs()
	{
		Debug.Log("[InputManager] Switch to Player Inputs");
		inputSystemActions.Player.Enable();
		inputSystemActions.UI.Disable();
		heldFromUIActions.Clear();
		foreach (InputAction item in inputSystemActions.Player.Get())
		{
			if (ActionButtonHeld(item))
			{
				heldFromUIActions.Add(item);
			}
		}
	}

	private static bool ActionButtonHeld(InputAction action)
	{
		if (action.type != InputActionType.Button && !string.IsNullOrEmpty(action.expectedControlType) && !(action.expectedControlType == "Button"))
		{
			return false;
		}
		foreach (InputControl control in action.controls)
		{
			if (control is ButtonControl { isPressed: not false })
			{
				return true;
			}
		}
		return false;
	}

	private bool HeldFromUI(InputAction action)
	{
		if (heldFromUIActions.Count > 0)
		{
			return heldFromUIActions.Contains(action);
		}
		return false;
	}

	public void SwitchToUIInputs()
	{
		Debug.Log("[InputManager] Switch to UI Inputs");
		inputSystemActions.UI.Enable();
		inputSystemActions.Player.Disable();
		GamepadRumbleGameplayReset();
	}

	private static Dictionary<InputKey, List<string>> ExtractSchemeOverrides(Dictionary<InputKey, InputAction> actions, string scheme)
	{
		Dictionary<InputKey, List<string>> dictionary = new Dictionary<InputKey, List<string>>();
		foreach (KeyValuePair<InputKey, InputAction> action in actions)
		{
			InputAction value = action.Value;
			List<string> list = new List<string>();
			foreach (InputBinding binding in value.bindings)
			{
				if (BindingMatchesScheme(binding, scheme))
				{
					list.Add(binding.overridePath ?? binding.path);
				}
				else
				{
					list.Add(null);
				}
			}
			dictionary[action.Key] = list;
		}
		return dictionary;
	}

	private static Dictionary<InputKey, List<string>> ExtractLegacyOverrides(Dictionary<InputKey, InputAction> actions)
	{
		Dictionary<InputKey, List<string>> dictionary = new Dictionary<InputKey, List<string>>();
		foreach (KeyValuePair<InputKey, InputAction> action in actions)
		{
			List<string> list = new List<string>();
			foreach (InputBinding binding in action.Value.bindings)
			{
				list.Add(binding.overridePath ?? binding.path);
			}
			dictionary[action.Key] = list;
		}
		return dictionary;
	}

	private static Dictionary<InputKey, List<string>> FilterOverridesForScheme(Dictionary<InputKey, List<string>> positionalOverrides, Dictionary<InputKey, InputAction> actions, string scheme)
	{
		Dictionary<InputKey, List<string>> dictionary = new Dictionary<InputKey, List<string>>();
		if (positionalOverrides == null)
		{
			return dictionary;
		}
		foreach (KeyValuePair<InputKey, List<string>> positionalOverride in positionalOverrides)
		{
			if (!actions.TryGetValue(positionalOverride.Key, out var value))
			{
				continue;
			}
			List<string> value2 = positionalOverride.Value;
			if (value2 == null)
			{
				continue;
			}
			List<string> list = new List<string>();
			bool flag = value2.Count != value.bindings.Count;
			for (int i = 0; i < value.bindings.Count; i++)
			{
				if (i >= value2.Count || (flag && scheme != "Keyboard&Mouse"))
				{
					list.Add(null);
				}
				else
				{
					list.Add(BindingMatchesScheme(value.bindings[i], scheme) ? value2[i] : null);
				}
			}
			dictionary[positionalOverride.Key] = list;
		}
		return dictionary;
	}

	private static void ApplySchemeOverrides(Dictionary<InputKey, InputAction> actions, Dictionary<InputKey, List<string>> overrides, List<ExcludedControlEntry> exclusions)
	{
		if (overrides == null)
		{
			return;
		}
		foreach (InputKey key in overrides.Keys)
		{
			if (!actions.TryGetValue(key, out var value))
			{
				continue;
			}
			List<string> list = overrides[key];
			if (list.Count != value.bindings.Count)
			{
				continue;
			}
			ExcludedControlEntry excludedControlEntry = exclusions?.Find((ExcludedControlEntry x) => x.inputKey == key);
			bool flag = value.enabled;
			value.Disable();
			for (int num = 0; num < list.Count && num < value.bindings.Count; num++)
			{
				string text = list[num];
				if (text != null && !value.bindings[num].isComposite)
				{
					if (text.Length == 0)
					{
						value.ApplyBindingOverride(num, "");
					}
					else if (excludedControlEntry == null || !excludedControlEntry.excludedPaths.Contains(text))
					{
						value.ApplyBindingOverride(num, text);
					}
				}
			}
			if (flag)
			{
				value.Enable();
			}
		}
	}

	private void CacheUINavigateMirrorBindings()
	{
		uiNavigateMirrors = new List<UINavigateMirror>();
		if (!inputActions.TryGetValue(InputKey.Movement, out var value) || !inputActions.TryGetValue(InputKey.UINavigate, out var value2))
		{
			return;
		}
		ReadOnlyArray<InputBinding> bindings = value2.bindings;
		foreach (KeyValuePair<MovementDirection, int> movementBindingIndex in movementBindingIndices)
		{
			string path = value.bindings[movementBindingIndex.Value].path;
			if (string.IsNullOrEmpty(path))
			{
				continue;
			}
			for (int i = 0; i < bindings.Count; i++)
			{
				InputBinding binding = bindings[i];
				if (binding.isPartOfComposite && BindingMatchesScheme(binding, "Keyboard&Mouse") && string.Equals(binding.name, movementBindingIndex.Key.ToString(), StringComparison.OrdinalIgnoreCase) && !(binding.path != path))
				{
					uiNavigateMirrors.Add(new UINavigateMirror
					{
						navigateIndex = i,
						movementIndex = movementBindingIndex.Value,
						suffix = null
					});
					break;
				}
			}
		}
		int movementIndex = -1;
		string text = null;
		for (int j = 0; j < value.bindings.Count; j++)
		{
			InputBinding binding2 = value.bindings[j];
			if (!binding2.isComposite && !binding2.isPartOfComposite && BindingMatchesScheme(binding2, "Gamepad"))
			{
				movementIndex = j;
				text = binding2.path;
				break;
			}
		}
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		for (int k = 0; k < bindings.Count; k++)
		{
			InputBinding binding3 = bindings[k];
			if (binding3.isPartOfComposite && BindingMatchesScheme(binding3, "Gamepad") && binding3.path != null && binding3.path.StartsWith(text + "/", StringComparison.OrdinalIgnoreCase))
			{
				uiNavigateMirrors.Add(new UINavigateMirror
				{
					navigateIndex = k,
					movementIndex = movementIndex,
					suffix = binding3.path.Substring(text.Length)
				});
			}
		}
	}

	public void SyncUINavigateWithMovement()
	{
		if (uiNavigateMirrors == null || !inputActions.TryGetValue(InputKey.Movement, out var value) || !inputActions.TryGetValue(InputKey.UINavigate, out var value2))
		{
			return;
		}
		bool flag = value2.enabled;
		value2.Disable();
		foreach (UINavigateMirror uiNavigateMirror in uiNavigateMirrors)
		{
			string effectivePath = value.bindings[uiNavigateMirror.movementIndex].effectivePath;
			effectivePath = (string.IsNullOrEmpty(effectivePath) ? "" : (effectivePath + uiNavigateMirror.suffix));
			value2.ApplyBindingOverride(uiNavigateMirror.navigateIndex, effectivePath);
		}
		if (flag)
		{
			value2.Enable();
		}
	}

	private void StoreDefaultBindings()
	{
		defaultBindingPaths = new Dictionary<InputKey, List<string>>();
		defaultInputToggleStatesKeyboardMouse = new Dictionary<InputKey, bool>();
		defaultInputToggleStatesGamepad = new Dictionary<InputKey, bool>();
		defaultInputPercentSettings = new Dictionary<InputPercentSetting, int>();
		foreach (InputKey key in inputActions.Keys)
		{
			InputAction inputAction = inputActions[key];
			List<string> list = new List<string>();
			foreach (InputBinding binding in inputAction.bindings)
			{
				list.Add(binding.path);
			}
			defaultBindingPaths[key] = list;
		}
		foreach (KeyValuePair<InputKey, bool> item in inputToggleKeyboardMouse)
		{
			defaultInputToggleStatesKeyboardMouse[item.Key] = item.Value;
		}
		foreach (KeyValuePair<InputKey, bool> item2 in inputToggleGamepad)
		{
			defaultInputToggleStatesGamepad[item2.Key] = item2.Value;
		}
		foreach (KeyValuePair<InputPercentSetting, int> inputPercentSetting in inputPercentSettings)
		{
			defaultInputPercentSettings[inputPercentSetting.Key] = inputPercentSetting.Value;
		}
	}

	public void SaveCurrentKeyBindings(string filepath)
	{
		KeyBindingSaveData keyBindingSaveData = new KeyBindingSaveData();
		keyBindingSaveData.version = 2;
		keyBindingSaveData.vehicleBindingsVersion = 5;
		keyBindingSaveData.expressionWheelBindingsVersion = 1;
		keyBindingSaveData.pushPullBindingsVersion = 1;
		keyBindingSaveData.keyboardMouseOverrides = ExtractSchemeOverrides(inputActions, "Keyboard&Mouse");
		keyBindingSaveData.gamepadOverrides = ExtractSchemeOverrides(inputActions, "Gamepad");
		keyBindingSaveData.bindingOverrides = ExtractLegacyOverrides(inputActions);
		keyBindingSaveData.inputToggleStatesKeyboardMouse = new Dictionary<InputKey, bool>(inputToggleKeyboardMouse);
		keyBindingSaveData.inputToggleStatesGamepad = new Dictionary<InputKey, bool>(inputToggleGamepad);
		keyBindingSaveData.inputToggleStates = new Dictionary<InputKey, bool>(inputToggleKeyboardMouse);
		keyBindingSaveData.inputPercentSettings = new Dictionary<InputPercentSetting, int>(inputPercentSettings);
		ES3Settings eS3Settings = new ES3Settings(ES3.Location.Cache);
		eS3Settings.path = filepath;
		ES3.Save("KeyBindings", keyBindingSaveData, eS3Settings);
		try
		{
			ES3.StoreCachedFile(eS3Settings);
		}
		catch (Exception message)
		{
			Debug.LogError(message);
		}
	}

	private bool ExpressionWheelBindingMigrate(KeyBindingSaveData saveData)
	{
		if (saveData.expressionWheelBindingsVersion >= 1)
		{
			return false;
		}
		saveData.expressionWheelBindingsVersion = 1;
		Dictionary<InputKey, List<string>> gamepadOverrides = saveData.gamepadOverrides;
		if (gamepadOverrides == null || !gamepadOverrides.TryGetValue(InputKey.ExpressionWheel, out var value) || value == null)
		{
			return true;
		}
		for (int i = 0; i < value.Count; i++)
		{
			if (string.Equals(value[i], "<Gamepad>/rightShoulder", StringComparison.OrdinalIgnoreCase))
			{
				value[i] = "<Gamepad>/buttonNorth";
			}
		}
		return true;
	}

	private bool PushPullGamepadBindingsMigrate(KeyBindingSaveData saveData)
	{
		if (saveData.pushPullBindingsVersion >= 1)
		{
			return false;
		}
		saveData.pushPullBindingsVersion = 1;
		Dictionary<InputKey, List<string>>[] array = new Dictionary<InputKey, List<string>>[2] { saveData.keyboardMouseOverrides, saveData.gamepadOverrides };
		foreach (Dictionary<InputKey, List<string>> dictionary in array)
		{
			if (dictionary == null)
			{
				continue;
			}
			InputKey[] array2 = new InputKey[2]
			{
				InputKey.Push,
				InputKey.Pull
			};
			foreach (InputKey key in array2)
			{
				if (dictionary.TryGetValue(key, out var value) && value != null && value.Count == 1)
				{
					value.Add(null);
				}
			}
		}
		return true;
	}

	private bool VehicleGamepadBindingsMigrate(KeyBindingSaveData saveData)
	{
		if (saveData.vehicleBindingsVersion >= 5)
		{
			return false;
		}
		Dictionary<InputKey, List<string>> gamepadOverrides = saveData.gamepadOverrides;
		if (saveData.vehicleBindingsVersion < 2 && gamepadOverrides != null && gamepadOverrides.TryGetValue(InputKey.VehicleAccelerate, out var value) && gamepadOverrides.TryGetValue(InputKey.VehicleBrake, out var value2) && value != null && value2 != null && value.Count == 1 && value2.Count == 1 && ((value[0] == "<Gamepad>/rightStick/up" && value2[0] == "<Gamepad>/rightStick/down") || (saveData.vehicleBindingsVersion < 1 && value[0] == "<Gamepad>/rightTrigger" && value2[0] == "<Gamepad>/leftTrigger")))
		{
			value[0] = "<Gamepad>/leftStick/up";
			value2[0] = "<Gamepad>/leftStick/down";
		}
		if (saveData.vehicleBindingsVersion < 3 && gamepadOverrides != null && gamepadOverrides.TryGetValue(InputKey.VehicleDriftLeft, out var value3) && gamepadOverrides.TryGetValue(InputKey.VehicleDriftRight, out var value4) && value3 != null && value4 != null && value3.Count == 1 && value4.Count == 1 && value3[0] == "<Gamepad>/leftShoulder" && value4[0] == "<Gamepad>/rightShoulder")
		{
			value3[0] = "<Gamepad>/rightShoulder";
			value4[0] = "<Gamepad>/leftShoulder";
		}
		if (saveData.vehicleBindingsVersion < 4)
		{
			VehicleKeyboardBindingMigrate(saveData, InputKey.VehicleDriftLeft, MovementDirection.Left);
			VehicleKeyboardBindingMigrate(saveData, InputKey.VehicleDriftRight, MovementDirection.Right);
		}
		VehicleKeyboardBindingMigrate(saveData, InputKey.VehicleAccelerate, MovementDirection.Up);
		VehicleKeyboardBindingMigrate(saveData, InputKey.VehicleBrake, MovementDirection.Down);
		saveData.vehicleBindingsVersion = 5;
		return true;
	}

	private void VehicleKeyboardBindingMigrate(KeyBindingSaveData saveData, InputKey key, MovementDirection direction)
	{
		if (saveData.gamepadOverrides != null && saveData.gamepadOverrides.TryGetValue(key, out var value) && value != null && value.Count == 1)
		{
			value.Add(null);
		}
		if (saveData.keyboardMouseOverrides == null)
		{
			saveData.keyboardMouseOverrides = new Dictionary<InputKey, List<string>>();
		}
		if (!saveData.keyboardMouseOverrides.TryGetValue(key, out var value2) || value2 == null || value2.Count != 2)
		{
			string item = GetMovementKeyString(direction);
			int movementBindingIndex = GetMovementBindingIndex(direction);
			if (saveData.keyboardMouseOverrides.TryGetValue(InputKey.Movement, out var value3) && value3 != null && movementBindingIndex >= 0 && movementBindingIndex < value3.Count && !string.IsNullOrEmpty(value3[movementBindingIndex]))
			{
				item = value3[movementBindingIndex];
			}
			saveData.keyboardMouseOverrides[key] = new List<string> { null, item };
		}
	}

	public void LoadKeyBindings(string filename)
	{
		try
		{
			ES3Settings settings = new ES3Settings(filename, ES3.Location.File);
			if (ES3.FileExists(settings))
			{
				KeyBindingSaveData keyBindingSaveData = ES3.Load<KeyBindingSaveData>("KeyBindings", settings);
				bool flag = false;
				if (keyBindingSaveData.keyboardMouseOverrides == null && keyBindingSaveData.gamepadOverrides == null && keyBindingSaveData.bindingOverrides != null)
				{
					keyBindingSaveData.keyboardMouseOverrides = FilterOverridesForScheme(keyBindingSaveData.bindingOverrides, inputActions, "Keyboard&Mouse");
					keyBindingSaveData.gamepadOverrides = FilterOverridesForScheme(keyBindingSaveData.bindingOverrides, inputActions, "Gamepad");
					keyBindingSaveData.bindingOverrides = null;
					keyBindingSaveData.version = 2;
					flag = true;
				}
				flag |= VehicleGamepadBindingsMigrate(keyBindingSaveData);
				flag |= ExpressionWheelBindingMigrate(keyBindingSaveData);
				flag |= PushPullGamepadBindingsMigrate(keyBindingSaveData);
				ApplyLoadedKeyBindings(keyBindingSaveData);
				if (flag)
				{
					Debug.Log("[InputManager] updated the key bindings save (" + filename + ")");
					if (filename == "CurrentKeyBindings.es3")
					{
						SaveCurrentKeyBindings("CurrentKeyBindings.es3");
					}
				}
			}
			else
			{
				Debug.LogWarning("Keybindings file not found: " + filename);
			}
		}
		catch (Exception ex)
		{
			Debug.LogError("Failed to load keybindings: " + ex.Message);
		}
	}

	private void ApplyLoadedKeyBindings(KeyBindingSaveData saveData)
	{
		ApplySchemeOverrides(inputActions, saveData.keyboardMouseOverrides, excludedControls);
		ApplySchemeOverrides(inputActions, saveData.gamepadOverrides, excludedControls);
		if (saveData.inputToggleStatesKeyboardMouse != null)
		{
			foreach (KeyValuePair<InputKey, bool> item in saveData.inputToggleStatesKeyboardMouse)
			{
				inputToggleKeyboardMouse[item.Key] = item.Value;
			}
		}
		else if (saveData.inputToggleStates != null)
		{
			foreach (KeyValuePair<InputKey, bool> inputToggleState in saveData.inputToggleStates)
			{
				inputToggleKeyboardMouse[inputToggleState.Key] = inputToggleState.Value;
			}
		}
		if (saveData.inputToggleStatesGamepad != null)
		{
			foreach (KeyValuePair<InputKey, bool> item2 in saveData.inputToggleStatesGamepad)
			{
				inputToggleGamepad[item2.Key] = item2.Value;
			}
		}
		if (saveData.inputPercentSettings != null)
		{
			foreach (KeyValuePair<InputPercentSetting, int> inputPercentSetting in saveData.inputPercentSettings)
			{
				inputPercentSettings[inputPercentSetting.Key] = inputPercentSetting.Value;
			}
		}
		SyncUINavigateWithMovement();
	}

	public void ResetSchemeToDefault(string scheme)
	{
		Dictionary<InputKey, List<string>> overrides = FilterOverridesForScheme(defaultBindingPaths, inputActions, scheme);
		ApplySchemeOverrides(inputActions, overrides, excludedControls);
		Dictionary<InputKey, bool> dictionary = ((scheme == "Gamepad") ? defaultInputToggleStatesGamepad : defaultInputToggleStatesKeyboardMouse);
		Dictionary<InputKey, bool> dictionary2 = ((scheme == "Gamepad") ? inputToggleGamepad : inputToggleKeyboardMouse);
		if (dictionary != null)
		{
			foreach (KeyValuePair<InputKey, bool> item in dictionary)
			{
				dictionary2[item.Key] = item.Value;
			}
		}
		InputPercentSetting key = ((!(scheme == "Gamepad")) ? InputPercentSetting.GrabCursorDriftMouseAndKeyboard : InputPercentSetting.GrabCursorDriftGamepad);
		inputPercentSettings[key] = defaultInputPercentSettings[key];
		InputPercentSetting key2 = ((scheme == "Gamepad") ? InputPercentSetting.GrabCursorDriftSpeedGamepad : InputPercentSetting.GrabCursorDriftSpeedMouseAndKeyboard);
		inputPercentSettings[key2] = defaultInputPercentSettings[key2];
		InputPercentSetting key3 = ((scheme == "Gamepad") ? InputPercentSetting.MeleeGrabCursorDriftGamepad : InputPercentSetting.MeleeGrabCursorDriftMouseAndKeyboard);
		inputPercentSettings[key3] = defaultInputPercentSettings[key3];
		InputPercentSetting key4 = ((scheme == "Gamepad") ? InputPercentSetting.MeleeGrabCursorDriftSpeedGamepad : InputPercentSetting.MeleeGrabCursorDriftSpeedMouseAndKeyboard);
		inputPercentSettings[key4] = defaultInputPercentSettings[key4];
		if (scheme == "Gamepad")
		{
			inputPercentSettings[InputPercentSetting.AimSensitivityGamepad] = defaultInputPercentSettings[InputPercentSetting.AimSensitivityGamepad];
			inputPercentSettings[InputPercentSetting.AimAccelerationGamepad] = defaultInputPercentSettings[InputPercentSetting.AimAccelerationGamepad];
			inputPercentSettings[InputPercentSetting.AimInvertVerticalGamepad] = defaultInputPercentSettings[InputPercentSetting.AimInvertVerticalGamepad];
			inputPercentSettings[InputPercentSetting.RumbleGamepad] = defaultInputPercentSettings[InputPercentSetting.RumbleGamepad];
			inputPercentSettings[InputPercentSetting.ExpressionWheelRightStickGamepad] = defaultInputPercentSettings[InputPercentSetting.ExpressionWheelRightStickGamepad];
			inputPercentSettings[InputPercentSetting.RotationSensitivityGamepad] = defaultInputPercentSettings[InputPercentSetting.RotationSensitivityGamepad];
		}
		else
		{
			DataDirector.instance.ResetSettingToDefault(DataDirector.Setting.AimSensitivity);
			DataDirector.instance.ResetSettingToDefault(DataDirector.Setting.AimInvertVertical);
			if ((bool)GameplayManager.instance)
			{
				GameplayManager.instance.UpdateAimSensitivity();
				GameplayManager.instance.UpdateAimInvertVertical();
			}
		}
		SyncUINavigateWithMovement();
	}

	public void ResetKeyboardMouseToDefault()
	{
		ResetSchemeToDefault("Keyboard&Mouse");
	}

	public void ResetGamepadToDefault()
	{
		ResetSchemeToDefault("Gamepad");
	}

	public void ResetKeyToDefault(InputKey key)
	{
		if (inputActions.TryGetValue(key, out var value))
		{
			bool flag = value.enabled;
			value.Disable();
			List<string> list = defaultBindingPaths[key];
			for (int i = 0; i < list.Count; i++)
			{
				value.ApplyBindingOverride(i, list[i]);
			}
			if (flag)
			{
				value.Enable();
			}
			if (defaultInputToggleStatesKeyboardMouse.TryGetValue(key, out var value2))
			{
				inputToggleKeyboardMouse[key] = value2;
			}
			if (defaultInputToggleStatesGamepad.TryGetValue(key, out var value3))
			{
				inputToggleGamepad[key] = value3;
			}
			SyncUINavigateWithMovement();
		}
		else
		{
			Debug.LogWarning("InputKey not found: " + key);
		}
	}

	public void GamepadTextInputBlock(float _time = 0.2f, bool _allowKeyboard = false)
	{
		gamepadTextInputBlockTimer = _time;
		gamepadTextInputBlockAllowKeyboard = _allowKeyboard;
	}

	private bool GamepadTextInputBlocked(InputKey key)
	{
		if (gamepadTextInputBlockTimer <= 0f)
		{
			return false;
		}
		if (!gamepadTextInputBlockAllowKeyboard)
		{
			return true;
		}
		if (inputActions.TryGetValue(key, out var value))
		{
			return !(value.activeControl?.device is Keyboard);
		}
		return true;
	}

	public bool KeyDown(InputKey key, bool allowWhenDisabled = false)
	{
		if (GamepadTextInputBlocked(key))
		{
			return false;
		}
		if (ExpressionWheelControlReserved(key) || VehicleGamepadControlReserved(key))
		{
			return false;
		}
		if (key == InputKey.PushPull && GamepadSeparatePushPull())
		{
			return false;
		}
		if (!allowWhenDisabled)
		{
			if ((key == InputKey.Jump || key == InputKey.Crouch || key == InputKey.Tumble || key == InputKey.Inventory1 || key == InputKey.Inventory2 || key == InputKey.Inventory3 || key == InputKey.Interact || key == InputKey.ToggleMute || key == InputKey.Expression1 || key == InputKey.Expression2 || key == InputKey.Expression3 || key == InputKey.Expression4 || key == InputKey.Expression5 || key == InputKey.Expression6) && disableMovementTimer > 0f)
			{
				return false;
			}
			if ((disableControlsExceptTimer > 0f && !disableControlsExceptList.Contains(key)) || (disableControlsIncludeTimer > 0f && disableControlsIncludeList.Contains(key)))
			{
				return false;
			}
		}
		if (inputActions.TryGetValue(key, out var value))
		{
			if (HeldFromUI(value))
			{
				return false;
			}
			return key switch
			{
				InputKey.Push => PushPullActionValueGet(key) > 0f, 
				InputKey.Pull => PushPullActionValueGet(key) < 0f, 
				_ => value.WasPressedThisFrame(), 
			};
		}
		return false;
	}

	public bool KeyUp(InputKey key, bool allowWhenDisabled = false)
	{
		if (GamepadTextInputBlocked(key))
		{
			return false;
		}
		if (ExpressionWheelControlReserved(key) || VehicleGamepadControlReserved(key))
		{
			return false;
		}
		if (key == InputKey.PushPull && GamepadSeparatePushPull())
		{
			return false;
		}
		if (!allowWhenDisabled)
		{
			if ((key == InputKey.Jump || key == InputKey.Crouch || key == InputKey.Tumble) && disableMovementTimer > 0f)
			{
				return false;
			}
			if ((disableControlsExceptTimer > 0f && !disableControlsExceptList.Contains(key)) || (disableControlsIncludeTimer > 0f && disableControlsIncludeList.Contains(key)))
			{
				return false;
			}
		}
		if (inputActions.TryGetValue(key, out var value))
		{
			if (HeldFromUI(value))
			{
				return false;
			}
			if (key == InputKey.Push || key == InputKey.Pull)
			{
				return false;
			}
			return value.WasReleasedThisFrame();
		}
		return false;
	}

	public bool GamepadSeparatePushPull()
	{
		bool value = default;
		return (CurrentMode == InputModes.Gamepad && inputToggleGamepad.TryGetValue(InputKey.PushPull, out value)) & value;
	}

	private bool GamepadPushPullHeld()
	{
		if (SemiFunc.InputMode() == InputModes.Gamepad && (bool)PhysGrabber.instance && PhysGrabber.instance.grabbed && KeyHold(InputKey.PushPull, allowWhenDisabled: true))
		{
			return !KeyHold(InputKey.Rotate, allowWhenDisabled: true);
		}
		return false;
	}

	private float PushPullActionValueGet(InputKey key)
	{
		if (!inputActions.TryGetValue(key, out var value))
		{
			return 0f;
		}
		InputControl activeControl = value.activeControl;
		if (activeControl == null)
		{
			return 0f;
		}
		if (activeControl.device is Gamepad && !GamepadSeparatePushPull())
		{
			return 0f;
		}
		float num = ((key == InputKey.Push) ? 1f : (-1f));
		if (!(activeControl is ButtonControl))
		{
			if (activeControl is AxisControl || activeControl is Vector2Control)
			{
				float num2 = value.ReadValue<float>();
				if (!(num2 * num > 0f))
				{
					return 0f;
				}
				return num2;
			}
			return 0f;
		}
		if (!activeControl.IsPressed())
		{
			return 0f;
		}
		return num;
	}

	private float GamepadPushPullButtonsGet()
	{
		if (!GamepadSeparatePushPull() || ExpressionWheelActive() || !PhysGrabber.instance || !PhysGrabber.instance.grabbed)
		{
			return 0f;
		}
		float num = 0f;
		InputKey[] array = new InputKey[2]
		{
			InputKey.Push,
			InputKey.Pull
		};
		foreach (InputKey key in array)
		{
			if (!VehicleInputBlocked(key) && !VehicleGamepadControlReserved(key) && inputActions.TryGetValue(key, out var value) && value.activeControl?.device is Gamepad)
			{
				num += PushPullActionValueGet(key);
			}
		}
		return num;
	}

	public bool KeyPullAndPushAnalog(out float axis)
	{
		axis = 0f;
		if (GamepadSeparatePushPull())
		{
			axis = GamepadPushPullButtonsGet();
			return axis != 0f;
		}
		if (VehicleGamepadControlReserved(InputKey.PushPull) || !GamepadPushPullHeld())
		{
			return false;
		}
		if ((disableControlsExceptTimer > 0f && !disableControlsExceptList.Contains(InputKey.Push)) || (disableControlsIncludeTimer > 0f && disableControlsIncludeList.Contains(InputKey.Push)))
		{
			return false;
		}
		if (inputActions.TryGetValue(InputKey.MouseDelta, out var value) && value.activeControl is Vector2Control vector2Control)
		{
			axis = Mathf.Clamp(vector2Control.ReadValue().y, -1f, 1f);
		}
		return true;
	}

	public float KeyPullAndPush()
	{
		if (ExpressionWheelActive() || VehicleGamepadControlReserved(InputKey.PushPull))
		{
			return 0f;
		}
		float num = 0f;
		if (GamepadPushPullHeld())
		{
			if ((disableControlsExceptTimer > 0f && !disableControlsExceptList.Contains(InputKey.Push)) || (disableControlsIncludeTimer > 0f && disableControlsIncludeList.Contains(InputKey.Push)))
			{
				return 0f;
			}
			PhysGrabber.instance.physPushPullTimer = 0.25f;
			float result = 0f;
			if (inputActions.TryGetValue(InputKey.MouseDelta, out var value))
			{
				result = value.ReadValue<Vector2>().y;
			}
			DisableAiming();
			return result;
		}
		float num2 = GamepadPushPullButtonsGet();
		if (num2 != 0f)
		{
			PhysGrabber.instance.physPushPullTimer = 0.25f;
			return num2;
		}
		if (inputActions.ContainsKey(InputKey.Push))
		{
			if ((disableControlsExceptTimer > 0f && !disableControlsExceptList.Contains(InputKey.Push)) || (disableControlsIncludeTimer > 0f && disableControlsIncludeList.Contains(InputKey.Push)))
			{
				return 0f;
			}
			num += PushPullActionValueGet(InputKey.Push);
		}
		if (inputActions.ContainsKey(InputKey.Pull))
		{
			if ((disableControlsExceptTimer > 0f && !disableControlsExceptList.Contains(InputKey.Pull)) || (disableControlsIncludeTimer > 0f && disableControlsIncludeList.Contains(InputKey.Pull)))
			{
				return 0f;
			}
			num += PushPullActionValueGet(InputKey.Pull);
		}
		return num;
	}

	public bool IsUIClickFromMouseThisFrame()
	{
		if (inputActions.TryGetValue(InputKey.UIClick, out var value) && value.WasPressedThisFrame())
		{
			return value.activeControl?.device is Mouse;
		}
		return false;
	}

	public bool IsUIClickFromKeyboardThisFrame()
	{
		if (inputActions.TryGetValue(InputKey.UIClick, out var value) && value.WasPressedThisFrame())
		{
			return value.activeControl?.device is Keyboard;
		}
		return false;
	}

	public bool IsActionTriggeredByEscapeThisFrame(InputKey key)
	{
		if (inputActions.TryGetValue(key, out var value) && value.WasPressedThisFrame())
		{
			return value.activeControl == Keyboard.current?.escapeKey;
		}
		return false;
	}

	public InputAction GetAction(InputKey key)
	{
		if (inputActions.TryGetValue(key, out var value))
		{
			return value;
		}
		return null;
	}

	public InputAction GetMovementAction()
	{
		if (inputActions.TryGetValue(InputKey.Movement, out var value))
		{
			return value;
		}
		return null;
	}

	public int GetMovementBindingIndex(MovementDirection direction)
	{
		if (movementBindingIndices.TryGetValue(direction, out var value))
		{
			return value;
		}
		return -1;
	}

	public bool KeyHold(InputKey key, bool allowWhenDisabled = false)
	{
		if (GamepadTextInputBlocked(key))
		{
			return false;
		}
		if (ExpressionWheelControlReserved(key) || VehicleGamepadControlReserved(key))
		{
			return false;
		}
		if (key == InputKey.PushPull && GamepadSeparatePushPull())
		{
			return false;
		}
		if (!allowWhenDisabled)
		{
			if ((key == InputKey.Jump || key == InputKey.Crouch || key == InputKey.Tumble || key == InputKey.Expression1 || key == InputKey.Expression2 || key == InputKey.Expression3 || key == InputKey.Expression4 || key == InputKey.Expression5 || key == InputKey.Expression6) && disableMovementTimer > 0f)
			{
				return false;
			}
			if ((disableControlsExceptTimer > 0f && !disableControlsExceptList.Contains(key)) || (disableControlsIncludeTimer > 0f && disableControlsIncludeList.Contains(key)))
			{
				return false;
			}
		}
		if (inputActions.TryGetValue(key, out var value))
		{
			if (HeldFromUI(value))
			{
				return false;
			}
			return key switch
			{
				InputKey.Push => PushPullActionValueGet(key) > 0f, 
				InputKey.Pull => PushPullActionValueGet(key) < 0f, 
				_ => value.IsPressed(), 
			};
		}
		return false;
	}

	public float GetMovementX(bool allowWhenDisabled = false)
	{
		if (ExpressionWheelUsesLeftStick() && ExpressionWheelActive())
		{
			return 0f;
		}
		if (!allowWhenDisabled)
		{
			if (disableMovementTimer > 0f)
			{
				return 0f;
			}
			if ((disableControlsExceptTimer > 0f && !disableControlsExceptList.Contains(InputKey.Movement)) || (disableControlsIncludeTimer > 0f && disableControlsIncludeList.Contains(InputKey.Movement)))
			{
				return 0f;
			}
		}
		if (CurrentMode == InputModes.MouseAndKeyboard && (bool)ItemVehicle.GetVehicleForPlayer(PlayerAvatar.instance))
		{
			bool flag = KeyHold(InputKey.VehicleDriftLeft, allowWhenDisabled);
			return (KeyHold(InputKey.VehicleDriftRight, allowWhenDisabled) ? 1f : 0f) - (flag ? 1f : 0f);
		}
		if (inputActions.TryGetValue(InputKey.Movement, out var value))
		{
			return value.ReadValue<Vector2>().x;
		}
		return 0f;
	}

	public float GetScrollY(bool allowWhenDisabled = false)
	{
		if (!allowWhenDisabled && ((disableControlsExceptTimer > 0f && !disableControlsExceptList.Contains(InputKey.Scroll)) || (disableControlsIncludeTimer > 0f && disableControlsIncludeList.Contains(InputKey.Scroll))))
		{
			return 0f;
		}
		if (inputActions.TryGetValue(InputKey.Scroll, out var value))
		{
			return value.ReadValue<float>();
		}
		return 0f;
	}

	public float GetMovementY(bool allowWhenDisabled = false)
	{
		if (ExpressionWheelUsesLeftStick() && ExpressionWheelActive())
		{
			return 0f;
		}
		if (!allowWhenDisabled)
		{
			if (disableMovementTimer > 0f)
			{
				return 0f;
			}
			if ((disableControlsExceptTimer > 0f && !disableControlsExceptList.Contains(InputKey.Movement)) || (disableControlsIncludeTimer > 0f && disableControlsIncludeList.Contains(InputKey.Movement)))
			{
				return 0f;
			}
		}
		if (CurrentMode == InputModes.MouseAndKeyboard && (bool)ItemVehicle.GetVehicleForPlayer(PlayerAvatar.instance))
		{
			bool num = KeyHold(InputKey.VehicleAccelerate, allowWhenDisabled);
			bool flag = KeyHold(InputKey.VehicleBrake, allowWhenDisabled);
			return (num ? 1f : 0f) - (flag ? 1f : 0f);
		}
		if (inputActions.TryGetValue(InputKey.Movement, out var value))
		{
			return value.ReadValue<Vector2>().y;
		}
		return 0f;
	}

	public Vector2 GetMovement()
	{
		if (disableMovementTimer > 0f)
		{
			return Vector2.zero;
		}
		if (ExpressionWheelUsesLeftStick() && ExpressionWheelActive())
		{
			return Vector2.zero;
		}
		if ((disableControlsExceptTimer > 0f && !disableControlsExceptList.Contains(InputKey.Movement)) || (disableControlsIncludeTimer > 0f && disableControlsIncludeList.Contains(InputKey.Movement)))
		{
			return Vector2.zero;
		}
		if (inputActions.TryGetValue(InputKey.Movement, out var value))
		{
			return value.ReadValue<Vector2>();
		}
		return Vector2.zero;
	}

	public Vector2 GetUINavigate()
	{
		if (GamepadTextInputBlocked(InputKey.UINavigate))
		{
			return Vector2.zero;
		}
		if (inputActions.TryGetValue(InputKey.UINavigate, out var value))
		{
			if (CurrentMode == InputModes.MouseAndKeyboard && (bool)PlayerAvatarMenu.instance && PlayerAvatarMenu.instance.IsUIContextActive())
			{
				return GetUINavigateKeys(value, _movementMirrors: false);
			}
			return value.ReadValue<Vector2>();
		}
		return Vector2.zero;
	}

	public float GetUINavigateMovementX()
	{
		if (gamepadTextInputBlockTimer > 0f)
		{
			return 0f;
		}
		if (!inputActions.TryGetValue(InputKey.UINavigate, out var value))
		{
			return 0f;
		}
		return GetUINavigateKeys(value, _movementMirrors: true).x;
	}

	private Vector2 GetUINavigateKeys(InputAction _action, bool _movementMirrors)
	{
		Vector2 zero = Vector2.zero;
		foreach (InputControl control in _action.controls)
		{
			if (!(control is KeyControl { isPressed: not false }))
			{
				continue;
			}
			int _bindingIndex = _action.GetBindingIndexForControl(control);
			if (_bindingIndex >= 0 && (uiNavigateMirrors != null && uiNavigateMirrors.Exists((UINavigateMirror _mirror) => _mirror.navigateIndex == _bindingIndex)) == _movementMirrors)
			{
				switch (_action.bindings[_bindingIndex].name.ToLowerInvariant())
				{
				case "up":
					zero.y++;
					break;
				case "down":
					zero.y--;
					break;
				case "left":
					zero.x--;
					break;
				case "right":
					zero.x++;
					break;
				}
			}
		}
		return new Vector2(Mathf.Clamp(zero.x, -1f, 1f), Mathf.Clamp(zero.y, -1f, 1f));
	}

	public int GrabCursorDriftGet(bool melee = false)
	{
		bool flag = CurrentMode == InputModes.Gamepad;
		InputPercentSetting key = ((!flag) ? InputPercentSetting.GrabCursorDriftMouseAndKeyboard : InputPercentSetting.GrabCursorDriftGamepad);
		if (melee)
		{
			key = (flag ? InputPercentSetting.MeleeGrabCursorDriftGamepad : InputPercentSetting.MeleeGrabCursorDriftMouseAndKeyboard);
		}
		return Mathf.Clamp(inputPercentSettings[key], 0, 100);
	}

	public int GrabCursorDriftSpeedGet(bool melee = false)
	{
		bool flag = CurrentMode == InputModes.Gamepad;
		InputPercentSetting key = (flag ? InputPercentSetting.GrabCursorDriftSpeedGamepad : InputPercentSetting.GrabCursorDriftSpeedMouseAndKeyboard);
		if (melee)
		{
			key = (flag ? InputPercentSetting.MeleeGrabCursorDriftSpeedGamepad : InputPercentSetting.MeleeGrabCursorDriftSpeedMouseAndKeyboard);
		}
		return Mathf.Clamp(inputPercentSettings[key], 0, 100);
	}

	public Vector2 GrabCursorLookGet(bool clampInput = true)
	{
		if (!Application.isFocused || ExpressionWheelActive())
		{
			return Vector2.zero;
		}
		if (!inputSystemActions.Player.enabled || disableAimingTimer > 0f || VehicleGamepadOverrideActive())
		{
			return Vector2.zero;
		}
		if ((bool)GameDirector.instance && GameDirector.instance.DisableInput)
		{
			return Vector2.zero;
		}
		if ((bool)PlayerController.instance && PlayerController.instance.InputDisableTimer > 0f)
		{
			return Vector2.zero;
		}
		if ((bool)CameraAim.Instance && (CameraAim.Instance.AimTargetActive || CameraAim.Instance.overrideAimStop))
		{
			return Vector2.zero;
		}
		if ((disableControlsExceptTimer > 0f && !disableControlsExceptList.Contains(InputKey.MouseDelta)) || (disableControlsIncludeTimer > 0f && disableControlsIncludeList.Contains(InputKey.MouseDelta)))
		{
			return Vector2.zero;
		}
		if (KeyHold(InputKey.Rotate) || KeyHold(InputKey.PushPull))
		{
			return Vector2.zero;
		}
		if (!inputActions.TryGetValue(InputKey.MouseDelta, out var value) || !(value.activeControl is Vector2Control vector2Control))
		{
			return Vector2.zero;
		}
		Vector2 vector;
		if (CurrentMode == InputModes.Gamepad)
		{
			if (Gamepad.current == null || !Gamepad.current.enabled || vector2Control.device != Gamepad.current)
			{
				return Vector2.zero;
			}
			vector = Vector2.ClampMagnitude(vector2Control.ReadValue(), 1f);
		}
		else
		{
			if (Mouse.current == null || !Mouse.current.enabled || vector2Control.device != Mouse.current || Time.deltaTime <= 0f)
			{
				return Vector2.zero;
			}
			float num = (CameraAim.Instance ? CameraAim.Instance.AimSpeedMouse : 1f);
			Vector2 vector2 = vector2Control.ReadValue();
			float num2 = 180f * Time.deltaTime;
			float num3 = mouseSensitivity * num / num2;
			vector = vector2 * num3;
		}
		if (AimInvertVerticalGet())
		{
			vector.y = 0f - vector.y;
		}
		if (!clampInput)
		{
			return vector;
		}
		return Vector2.ClampMagnitude(vector, 1f);
	}

	public Vector2 GetMenuMouseDelta()
	{
		return Mouse.current?.delta.ReadValue() ?? Vector2.zero;
	}

	public Vector2 GetRawMouseDelta()
	{
		if (ExpressionWheelLookReserved() || VehicleGamepadControlReserved(InputKey.MouseDelta))
		{
			return Vector2.zero;
		}
		if (inputActions.TryGetValue(InputKey.MouseDelta, out var value))
		{
			return value.ReadValue<Vector2>();
		}
		return Vector2.zero;
	}

	internal Vector2 LookInputGet(out InputDevice _device, bool _useStickTravel = false)
	{
		_device = null;
		if (ExpressionWheelLookReserved() || VehicleGamepadControlReserved(InputKey.MouseDelta) || disableAimingTimer > 0f || (disableControlsExceptTimer > 0f && !disableControlsExceptList.Contains(InputKey.MouseDelta)) || (disableControlsIncludeTimer > 0f && disableControlsIncludeList.Contains(InputKey.MouseDelta)))
		{
			return Vector2.zero;
		}
		if (!inputActions.TryGetValue(InputKey.MouseDelta, out var value))
		{
			return Vector2.zero;
		}
		InputControl activeControl = value.activeControl;
		_device = activeControl?.device;
		if (_useStickTravel && _device is Gamepad && activeControl is Vector2Control vector2Control)
		{
			return Vector2.ClampMagnitude(vector2Control.ReadValue(), 1f);
		}
		return value.ReadValue<Vector2>() * mouseSensitivity;
	}

	public float GetMouseX()
	{
		InputDevice _device;
		return LookInputGet(out _device).x;
	}

	public float GetMouseY()
	{
		InputDevice _device;
		return LookInputGet(out _device).y;
	}

	public bool AimIsGamepad()
	{
		return GamepadAimStickGet() != null;
	}

	private Vector2Control GamepadAimStickGet()
	{
		if (!inputActions.TryGetValue(InputKey.MouseDelta, out var value) || !value.enabled)
		{
			return null;
		}
		Vector2Control result = null;
		float num = 0f;
		foreach (InputControl control in value.controls)
		{
			if (control is Vector2Control vector2Control && vector2Control.device is Gamepad && vector2Control.device.enabled)
			{
				float sqrMagnitude = vector2Control.ReadValue().sqrMagnitude;
				if (sqrMagnitude > num)
				{
					result = vector2Control;
					num = sqrMagnitude;
				}
			}
		}
		return result;
	}

	public bool AimInvertVerticalGet()
	{
		if (CurrentMode == InputModes.Gamepad)
		{
			return inputPercentSettings[InputPercentSetting.AimInvertVerticalGamepad] == 1;
		}
		if ((bool)GameplayManager.instance)
		{
			return GameplayManager.instance.aimInvertVertical;
		}
		return false;
	}

	public Vector2 GamepadAimDeltaGet()
	{
		if (gamepadAimFrame == Time.frameCount)
		{
			return gamepadAimDelta;
		}
		gamepadAimFrame = Time.frameCount;
		gamepadAimDelta = Vector2.zero;
		if (ExpressionWheelLookReserved() || VehicleGamepadControlReserved(InputKey.MouseDelta) || disableAimingTimer > 0f || (disableControlsExceptTimer > 0f && !disableControlsExceptList.Contains(InputKey.MouseDelta)) || (disableControlsIncludeTimer > 0f && disableControlsIncludeList.Contains(InputKey.MouseDelta)))
		{
			gamepadAimAccelerationTime = 0f;
			return gamepadAimDelta;
		}
		Vector2Control vector2Control = GamepadAimStickGet();
		if (vector2Control == null)
		{
			gamepadAimAccelerationTime = 0f;
			return gamepadAimDelta;
		}
		Vector2 vector = Vector2.ClampMagnitude(vector2Control.ReadValue(), 1f);
		float magnitude = vector.magnitude;
		if (magnitude < 0.5f)
		{
			gamepadAimAccelerationTime = 0f;
		}
		else
		{
			Vector2 vector2 = vector / magnitude;
			if (gamepadAimAccelerationTime > 0f && Vector2.Angle(vector2, gamepadAimAccelerationDirection) > 60f)
			{
				gamepadAimAccelerationTime = 0f;
			}
			gamepadAimAccelerationDirection = ((gamepadAimAccelerationTime > 0f) ? Vector2.Lerp(gamepadAimAccelerationDirection, vector2, 10f * Time.deltaTime).normalized : vector2);
			gamepadAimAccelerationTime += Time.deltaTime;
		}
		float num = (float)inputPercentSettings[InputPercentSetting.AimAccelerationGamepad] / 50f;
		float num2 = Mathf.Clamp01((gamepadAimAccelerationTime - 0.15f) / 0.6f);
		float num3 = 1f + num2 * num;
		float num4 = Mathf.LerpUnclamped(60f, 360f, (float)inputPercentSettings[InputPercentSetting.AimSensitivityGamepad] / 100f);
		gamepadAimDelta = vector * (num4 * num3 * Time.deltaTime);
		if (inputPercentSettings[InputPercentSetting.AimInvertVerticalGamepad] == 1)
		{
			gamepadAimDelta.y = 0f - gamepadAimDelta.y;
		}
		return gamepadAimDelta;
	}

	public Vector2 GetMousePosition()
	{
		if (disableAimingTimer > 0f)
		{
			return Vector2.zero;
		}
		if ((disableControlsExceptTimer > 0f && !disableControlsExceptList.Contains(InputKey.MouseInput)) || (disableControlsIncludeTimer > 0f && disableControlsIncludeList.Contains(InputKey.MouseInput)))
		{
			return Vector2.zero;
		}
		if (inputActions.TryGetValue(InputKey.MouseInput, out var value))
		{
			return value.ReadValue<Vector2>();
		}
		return Vector2.zero;
	}

	public void Rebind(InputKey key, string group, string newBinding)
	{
		if (inputActions.TryGetValue(key, out var value))
		{
			value.ApplyBindingOverride(newBinding, group);
			SyncUINavigateWithMovement();
		}
	}

	public void RebindMovementKey(MovementDirection direction, string newBinding)
	{
		if (inputActions.TryGetValue(InputKey.Movement, out var value))
		{
			if (movementBindingIndices.TryGetValue(direction, out var value2))
			{
				value.ApplyBindingOverride(value2, newBinding);
				SyncUINavigateWithMovement();
			}
			else
			{
				Debug.LogWarning($"Binding index for {direction} not found.");
			}
		}
	}

	public void DisableMovement(float _time = 0.1f)
	{
		disableMovementTimer = _time;
	}

	public void DisableAiming(float _time = 0.1f)
	{
		disableAimingTimer = _time;
	}

	public void DisableControlsExcept(float _time = 0.1f, List<InputKey> _keys = null)
	{
		disableControlsExceptList = _keys;
		disableControlsExceptTimer = _time;
	}

	public void DisableControlsSpecific(float _time = 0.1f, List<InputKey> _keys = null)
	{
		disableControlsIncludeList = _keys;
		disableControlsIncludeTimer = _time;
	}

	public List<InputKey> GetKeysSharingControls(InputKey key)
	{
		List<InputKey> list = new List<InputKey>();
		InputAction action = GetAction(key);
		if (action == null)
		{
			return list;
		}
		ReadOnlyArray<InputControl> controls = action.controls;
		if (controls.Count == 0)
		{
			return list;
		}
		foreach (KeyValuePair<InputKey, InputAction> inputAction in inputActions)
		{
			if (inputAction.Key == key || inputAction.Value == null || inputAction.Value == action)
			{
				continue;
			}
			bool flag = false;
			foreach (InputControl control in inputAction.Value.controls)
			{
				foreach (InputControl item in controls)
				{
					if (control == item)
					{
						flag = true;
						break;
					}
				}
				if (flag)
				{
					break;
				}
			}
			if (flag)
			{
				list.Add(inputAction.Key);
			}
		}
		return list;
	}

	public void InputToggleRebind(InputKey key, bool toggle)
	{
		((SemiFunc.InputMode() == InputModes.Gamepad) ? inputToggleGamepad : inputToggleKeyboardMouse)[key] = toggle;
	}

	public bool InputToggleGet(InputKey key)
	{
		return ((SemiFunc.InputMode() == InputModes.Gamepad) ? inputToggleGamepad : inputToggleKeyboardMouse)[key];
	}

	public void InputToggleRebind(InputKey key, bool toggle, string scheme)
	{
		((scheme == "Gamepad") ? inputToggleGamepad : inputToggleKeyboardMouse)[key] = toggle;
	}

	public bool InputToggleGet(InputKey key, string scheme)
	{
		return ((scheme == "Gamepad") ? inputToggleGamepad : inputToggleKeyboardMouse)[key];
	}

	public string GetKeyString(InputKey key)
	{
		return GetAction(key)?.bindings[0].effectivePath;
	}

	public string GetMovementKeyString(MovementDirection direction)
	{
		InputAction movementAction = GetMovementAction();
		int movementBindingIndex = GetMovementBindingIndex(direction);
		return movementAction?.bindings[movementBindingIndex].effectivePath;
	}

	public string InputDisplayGet(InputKey _inputKey, KeyType _keyType, MovementDirection _movementDirection, string _schemeOverride = null, int _occurrence = 0)
	{
		switch (_keyType)
		{
		case KeyType.InputKey:
		{
			InputAction action = GetAction(_inputKey);
			if (action != null)
			{
				int num = ((_schemeOverride != null) ? GetActiveBindingIndexForScheme(action, _schemeOverride, _occurrence) : GetActiveBindingIndex(action));
				if (num < 0)
				{
					return "Unassigned";
				}
				return InputDisplayGetString(action, num);
			}
			break;
		}
		case KeyType.MovementKey:
		{
			InputAction movementAction = GetMovementAction();
			int movementBindingIndex = GetMovementBindingIndex(_movementDirection);
			if (movementAction != null && movementBindingIndex >= 0)
			{
				return InputDisplayGetString(movementAction, movementBindingIndex);
			}
			break;
		}
		}
		return "Unassigned";
	}

	private static InputControl GetInputControl(InputAction _action, string _effectivePath)
	{
		if (string.IsNullOrEmpty(_effectivePath))
		{
			return null;
		}
		foreach (InputControl control in _action.controls)
		{
			if (InputControlPath.Matches(_effectivePath, control))
			{
				return control;
			}
		}
		return null;
	}

	public string InputDisplayGetString(InputAction _action, int _index)
	{
		string effectivePath = _action.bindings[_index].effectivePath;
		if (string.IsNullOrEmpty(effectivePath))
		{
			return "Unassigned";
		}
		InputControl inputControl = GetInputControl(_action, effectivePath);
		if (inputControl == null)
		{
			return InputControlPath.ToHumanReadableString(effectivePath, InputControlPath.HumanReadableStringOptions.OmitDevice).ToUpper();
		}
		LocalizedAsset value3;
		if (inputControl.device is Keyboard)
		{
			if (localizedKeyboardActions.TryGetValue(inputControl.path, out var value))
			{
				if (numpadKeyLookup.TryGetValue(inputControl.path, out var value2))
				{
					return value.GetLocalizedString(new object[1]
					{
						new
						{
							value = value2
						}
					}).ToUpper();
				}
				return value.GetLocalizedString().ToUpper();
			}
		}
		else if (inputControl.device is Mouse && localizedMouseActions.TryGetValue(inputControl.name, out value3))
		{
			LocalizedAsset localizedAsset = value3;
			object[] array = new object[1];
			string path = inputControl.path;
			array[0] = new
			{
				value = path[path.Length - 1]
			};
			return localizedAsset.GetLocalizedString(array).ToUpper();
		}
		return InputControlPath.ToHumanReadableString(effectivePath, InputControlPath.HumanReadableStringOptions.OmitDevice, inputControl).ToUpper();
	}

	public void ResetInput()
	{
		GamepadRumbleReset();
		InputSystem.ResetHaptics();
		if (Keyboard.current != null)
		{
			InputSystem.ResetDevice(Keyboard.current);
		}
		foreach (KeyValuePair<InputKey, InputAction> inputAction in inputActions)
		{
			inputAction.Value.Reset();
		}
	}

	[Obsolete("This will be removed in the next update. Use SemiFunc.InputDisplayReplaceTags instead.")]
	public void InputDisplayReplaceTags(string _text, string _prefix = "<u><b>", string _suffix = "</b></u>")
	{
		SemiFunc.InputDisplayReplaceTags(_text, _prefix, _suffix);
	}
}
