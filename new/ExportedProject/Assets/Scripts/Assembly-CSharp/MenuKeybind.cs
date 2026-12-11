using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public class MenuKeybind : MonoBehaviour
{
	public KeyType keyType;

	public InputKey inputKey;

	public MovementDirection movementDirection;

	public int bindingOccurrence;

	[Tooltip("Pressing Delete while rebinding clears this binding. When off, Delete can be bound like any other key.")]
	public bool canBeUnbinded;

	private MenuBigButton menuBigButton;

	private MenuPage parentPage;

	private MenuSettingElement settingElement;

	private InputAction action;

	private int rebindingBindingIndex = -1;

	private bool actionWasEnabled;

	private InputAction[] uiActions;

	private Coroutine unmaskUICoroutine;

	private string TargetScheme
	{
		get
		{
			if (!(parentPage != null) || parentPage.menuPageIndex != MenuPageIndex.SettingsGamepad)
			{
				return "Keyboard&Mouse";
			}
			return "Gamepad";
		}
	}

	private string OtherScheme
	{
		get
		{
			if (!(TargetScheme == "Gamepad"))
			{
				return "Gamepad";
			}
			return "Keyboard&Mouse";
		}
	}

	private void Start()
	{
		menuBigButton = GetComponent<MenuBigButton>();
		parentPage = GetComponentInParent<MenuPage>();
		settingElement = GetComponent<MenuSettingElement>();
	}

	private void OnEnable()
	{
		InputManager.instance.keyboardLayoutChangedEvents.AddListener(InputLayoutChanged);
		StartCoroutine(LateStart());
	}

	private void OnDisable()
	{
		InputManager.instance.keyboardLayoutChangedEvents.RemoveListener(InputLayoutChanged);
		UnmaskUI();
	}

	private void InputLayoutChanged(string _keyboardLayout)
	{
		UpdateBindingDisplay();
	}

	private IEnumerator LateStart()
	{
		yield return null;
		UpdateBindingDisplay();
	}

	private void LateUpdate()
	{
		if (!(menuBigButton == null) && menuBigButton.state == MenuBigButton.State.Edit && InputManager.instance.rebindingOperation != null)
		{
			string currentMenuID = MenuManager.instance.currentMenuID;
			if ((TargetScheme == "Gamepad" || SemiFunc.InputMode() == InputModes.Gamepad) && !string.IsNullOrEmpty(currentMenuID) && currentMenuID != menuBigButton.menuButton.MenuID)
			{
				StopRebinding(null, isDestroy: false, playConfirm: false);
			}
			else if (canBeUnbinded && Keyboard.current != null && Keyboard.current.deleteKey.wasPressedThisFrame)
			{
				ClearBinding();
			}
			else if (!(SemiFunc.InputUINavigate() != Vector2.zero) && ((TargetScheme == "Gamepad") ? AnyKeyboardOrMouseButtonPressedThisFrame() : AnyGamepadButtonPressedThisFrame()))
			{
				MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Deny, parentPage);
			}
		}
	}

	private static bool AnyGamepadButtonPressedThisFrame()
	{
		Gamepad current = Gamepad.current;
		if (current == null)
		{
			return false;
		}
		foreach (InputControl allControl in current.allControls)
		{
			if (allControl is ButtonControl { wasPressedThisFrame: not false })
			{
				return true;
			}
		}
		return false;
	}

	private static bool AnyKeyboardOrMouseButtonPressedThisFrame()
	{
		if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
		{
			return true;
		}
		Mouse current = Mouse.current;
		if (current != null && (current.leftButton.wasPressedThisFrame || current.rightButton.wasPressedThisFrame || current.middleButton.wasPressedThisFrame))
		{
			return true;
		}
		return false;
	}

	private void UpdateBindingDisplay()
	{
		string text = InputManager.instance.InputDisplayGet(inputKey, keyType, movementDirection, TargetScheme, bindingOccurrence);
		menuBigButton.buttonName = text;
		menuBigButton.menuButton.buttonText.text = text;
		if (inputKey == InputKey.Chat && (bool)MenuPageLobby.instance)
		{
			MenuPageLobby.instance.UpdateChatPrompt();
		}
	}

	public void OnClick()
	{
		if (InputManager.instance.rebindingOperation == null && parentPage.SettingElementActiveCheckFree(settingElement.settingElementID))
		{
			menuBigButton.state = MenuBigButton.State.Edit;
			parentPage.SettingElementActiveSet(settingElement.settingElementID);
			StartRebinding();
		}
	}

	private void StartRebinding()
	{
		if (keyType == KeyType.InputKey)
		{
			action = InputManager.instance.GetAction(inputKey);
			if (action == null)
			{
				return;
			}
			int activeBindingIndexForScheme = InputManager.instance.GetActiveBindingIndexForScheme(action, TargetScheme, bindingOccurrence);
			if (activeBindingIndexForScheme < 0)
			{
				return;
			}
			rebindingBindingIndex = activeBindingIndexForScheme;
			MaskUIToOtherDevice();
			actionWasEnabled = action.enabled;
			action.Disable();
			InputManager.instance.rebindingOperation = action.PerformInteractiveRebinding(activeBindingIndexForScheme);
			InputManager.ExcludedControlEntry excludedControlEntry = InputManager.instance.excludedControls.Find((InputManager.ExcludedControlEntry x) => x.inputKey == inputKey);
			if (excludedControlEntry != null)
			{
				foreach (string excludedPath in excludedControlEntry.excludedPaths)
				{
					InputManager.instance.rebindingOperation = InputManager.instance.rebindingOperation.WithControlsExcluding(excludedPath);
				}
			}
			string layoutName = (string.IsNullOrEmpty(action.expectedControlType) ? "Axis" : action.expectedControlType);
			InputManager.instance.rebindingOperation = ApplyDeviceRestriction(InputManager.instance.rebindingOperation.WithExpectedControlType(layoutName)).WithCancelingThrough("").OnComplete((InputActionRebindingExtensions.RebindingOperation op) =>
			{
				StopRebinding(op.selectedControl);
			}).Start();
		}
		else
		{
			if (keyType != KeyType.MovementKey)
			{
				return;
			}
			MaskUIToOtherDevice();
			action = InputManager.instance.GetMovementAction();
			int movementBindingIndex = InputManager.instance.GetMovementBindingIndex(movementDirection);
			if (action != null && movementBindingIndex >= 0)
			{
				rebindingBindingIndex = movementBindingIndex;
				actionWasEnabled = action.enabled;
				action.Disable();
				InputManager.instance.rebindingOperation = ApplyDeviceRestriction(action.PerformInteractiveRebinding(movementBindingIndex)).WithCancelingThrough("").OnComplete((InputActionRebindingExtensions.RebindingOperation op) =>
				{
					StopRebinding(op.selectedControl);
				}).Start();
			}
		}
	}

	private void MaskUIToOtherDevice()
	{
		if (unmaskUICoroutine != null)
		{
			StopCoroutine(unmaskUICoroutine);
			unmaskUICoroutine = null;
		}
		uiActions = new InputAction[4]
		{
			InputManager.instance.GetAction(InputKey.UIClick),
			InputManager.instance.GetAction(InputKey.UINavigate),
			InputManager.instance.GetAction(InputKey.Back),
			InputManager.instance.GetAction(InputKey.Menu)
		};
		InputBinding value = InputBinding.MaskByGroup(OtherScheme);
		InputAction[] array = uiActions;
		foreach (InputAction inputAction in array)
		{
			if (inputAction != null)
			{
				inputAction.bindingMask = value;
			}
		}
	}

	private void UnmaskUI()
	{
		if (uiActions == null)
		{
			return;
		}
		InputAction[] array = uiActions;
		foreach (InputAction inputAction in array)
		{
			if (inputAction != null)
			{
				inputAction.bindingMask = null;
			}
		}
		uiActions = null;
		unmaskUICoroutine = null;
		if (base.isActiveAndEnabled)
		{
			UpdateBindingDisplay();
		}
	}

	private IEnumerator UnmaskUIAfterRelease(InputControl control)
	{
		while (control.device.added && control.IsActuated(0.2f))
		{
			yield return null;
		}
		UnmaskUI();
	}

	private InputActionRebindingExtensions.RebindingOperation ApplyDeviceRestriction(InputActionRebindingExtensions.RebindingOperation operation)
	{
		operation = operation.WithActionEventNotificationsBeingSuppressed();
		if (TargetScheme == "Gamepad")
		{
			return operation.WithControlsHavingToMatchPath("<Gamepad>").WithControlsExcluding("<Gamepad>/leftTriggerButton").WithControlsExcluding("<Gamepad>/rightTriggerButton");
		}
		operation = operation.WithControlsHavingToMatchPath("<Keyboard>").WithControlsHavingToMatchPath("<Mouse>");
		if (!canBeUnbinded)
		{
			return operation;
		}
		return operation.WithControlsExcluding("<Keyboard>/delete");
	}

	private void ClearBinding()
	{
		if (action != null && rebindingBindingIndex >= 0)
		{
			action.ApplyBindingOverride(rebindingBindingIndex, "");
			StopRebinding(Keyboard.current.deleteKey);
		}
	}

	private void StopRebinding(InputControl heldControl = null, bool isDestroy = false, bool playConfirm = true)
	{
		if (actionWasEnabled)
		{
			action?.Enable();
		}
		if (heldControl != null && !isDestroy && base.isActiveAndEnabled)
		{
			unmaskUICoroutine = StartCoroutine(UnmaskUIAfterRelease(heldControl));
		}
		else
		{
			UnmaskUI();
		}
		if (inputKey == InputKey.Movement)
		{
			InputManager.instance.SyncUINavigateWithMovement();
		}
		if (!isDestroy)
		{
			menuBigButton.state = MenuBigButton.State.Main;
			UpdateBindingDisplay();
			if (playConfirm)
			{
				MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Confirm, parentPage, 0.2f);
			}
		}
		InputManager.instance.rebindingOperation?.Dispose();
		InputManager.instance.rebindingOperation = null;
	}

	private void OnDestroy()
	{
		if ((bool)menuBigButton && menuBigButton.state == MenuBigButton.State.Edit)
		{
			StopRebinding(null, isDestroy: true);
		}
	}
}
