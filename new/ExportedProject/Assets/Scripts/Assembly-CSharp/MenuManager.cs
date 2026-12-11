using System;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class MenuManager : MonoBehaviour
{
	[Serializable]
	public class MenuPages
	{
		public MenuPageIndex menuPageIndex;

		public GameObject menuPage;
	}

	public enum MenuState
	{
		Open = 0,
		Closed = 1
	}

	public enum MenuClickEffectType
	{
		Action = 0,
		Confirm = 1,
		Deny = 2,
		Dud = 3,
		Tick = 4
	}

	public static MenuManager instance;

	internal MenuSelectionBox selectionBox;

	internal MenuSelectionBox activeSelectionBox;

	internal List<MenuPlayerHead> playerHeads = new List<MenuPlayerHead>();

	private List<MenuSelectionBox> selectionBoxes = new List<MenuSelectionBox>();

	internal bool textInputActive;

	private float textInputActiveTimer;

	internal string currentMenuID = "";

	internal string lastHoverMenuID = string.Empty;

	private string lastHoverSkippedMenuID = string.Empty;

	internal RectTransform currentMenuIDTransform;

	private readonly Dictionary<UnityEngine.Object, MenuSelectableElement> lastSelectedPerRegion = new Dictionary<UnityEngine.Object, MenuSelectableElement>();

	internal bool currentTargetChangedThisFrame;

	private string previousMenuID = string.Empty;

	private const float NAVIGATION_REPEAT_DELAY = 0.3f;

	private const float NAVIGATION_FAST_REPEAT_DELAY = 0.1f;

	private const int NAVIGATION_FAST_REPEAT_THRESHOLD = 3;

	private const float NAVIGATION_DIRECTION_DEADZONE = 0.5f;

	private const float KEYBOARD_NAV_MOUSE_MOVE_THRESHOLD = 0.01f;

	internal bool isKeyboardNavigating;

	private Vector2 navigationHeldDirection;

	private float navigationRepeatTimer;

	private int navigationRepeatCount;

	public List<MenuPages> menuPages;

	internal MenuPageIndex currentMenuPageIndex;

	internal MenuPage currentMenuPage;

	internal int currentMenuState;

	private bool stateStart;

	internal MenuButton currentButton;

	internal int fetchSetting;

	internal Vector3 soundPosition;

	private float menuHover;

	[Space]
	public AudioManager.AudioType defaultSoundType;

	public AudioManager.AudioType cutsceneSoundType;

	private bool cutsceneSoundOverride;

	private float cutsceneSoundOverrideTimer;

	[Space]
	public Sound soundAction;

	public Sound soundConfirm;

	public Sound soundDeny;

	public Sound soundDud;

	public Sound soundTick;

	public Sound soundHover;

	public Sound soundPageIntro;

	public Sound soundPageOutro;

	public Sound soundWindowPopUp;

	public Sound soundWindowPopUpClose;

	public Sound soundMove;

	private int soundPageOutroFrame = -1;

	internal Vector2 mouseHoldPosition;

	internal int screenUIWidth = 720;

	internal int screenUIHeight = 405;

	internal List<MenuPage> allPages = new List<MenuPage>();

	internal List<MenuPage> inactivePages = new List<MenuPage>();

	internal List<MenuPage> addedPagesOnTop = new List<MenuPage>();

	internal bool pagePopUpScheduled;

	private string pagePopUpScheduledHeaderText;

	private Color pagePopUpScheduledHeaderColor;

	private string pagePopUpScheduledBodyText;

	private string pagePopUpScheduledButtonText;

	private bool pagePopUpScheduledRichText;

	private List<MenuButton> allMenuButtons = new List<MenuButton>();

	private List<MenuElementHover> allMenuHovers = new List<MenuElementHover>();

	private List<MenuSelectableElement> allSelectableElements = new List<MenuSelectableElement>();

	private bool marketingMessageLoading;

	public MarketingMessage marketingMessage;

	private static readonly Vector3[] navigationCorners = new Vector3[4];

	private Selectable[] navigationSelectablesBuffer = new Selectable[64];

	public void RegisterButton(MenuButton button)
	{
		allMenuButtons.Add(button);
	}

	public void UnregisterButton(MenuButton button)
	{
		allMenuButtons.Remove(button);
	}

	public void RegisterHoverElement(MenuElementHover hover)
	{
		allMenuHovers.Add(hover);
	}

	public void UnregisterHoverElement(MenuElementHover hover)
	{
		allMenuHovers.Remove(hover);
	}

	public void RegisterSelectableElement(MenuSelectableElement selectable)
	{
		allSelectableElements.Add(selectable);
	}

	public void UnregisterSelectableElement(MenuSelectableElement selectable)
	{
		allSelectableElements.Remove(selectable);
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		if (!instance)
		{
			instance = this;
			UnityEngine.Object.DontDestroyOnLoad(base.gameObject);
			soundAction.StoreDefault();
			soundConfirm.StoreDefault();
			soundDeny.StoreDefault();
			soundDud.StoreDefault();
			soundTick.StoreDefault();
		}
		else
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}

	private void Start()
	{
		StateSet(MenuState.Closed);
	}

	private void Update()
	{
		previousMenuID = currentMenuID;
		currentMenuID = "";
		currentMenuIDTransform = null;
		RefreshPageInteractivity();
		List<MenuButton> list = allMenuButtons.ToList();
		foreach (MenuButton item in list)
		{
			if (item.hovering || !item.parentPage || item.parentPage.addedPageOnTop || (item.parentPage.currentPageState != MenuPage.PageState.Inactive && item.parentPage.currentPageState != MenuPage.PageState.Closing))
			{
				item.RegisterHover();
			}
		}
		if ((bool)PlayerController.instance)
		{
			soundPosition = PlayerController.instance.transform.position;
		}
		else
		{
			soundPosition = base.transform.position;
		}
		int num = currentMenuState;
		switch (currentMenuState)
		{
		case 0:
			StateOpen();
			break;
		case 1:
			StateClosed();
			break;
		}
		currentTargetChangedThisFrame = !string.IsNullOrEmpty(previousMenuID) && !string.IsNullOrEmpty(currentMenuID) && currentMenuID != previousMenuID;
		foreach (MenuButton item2 in list)
		{
			if (item2.hovering || !item2.parentPage || item2.parentPage.addedPageOnTop || (item2.parentPage.currentPageState != MenuPage.PageState.Inactive && item2.parentPage.currentPageState != MenuPage.PageState.Closing))
			{
				item2.ProcessHover();
			}
		}
		stateStart = num != currentMenuState;
		if (Input.GetMouseButton(0))
		{
			if (mouseHoldPosition == Vector2.zero)
			{
				mouseHoldPosition = SemiFunc.UIMousePosToUIPos();
			}
		}
		else
		{
			mouseHoldPosition = Vector2.zero;
		}
		if (textInputActive)
		{
			if (textInputActiveTimer <= 0f)
			{
				textInputActive = false;
			}
			textInputActiveTimer -= Time.deltaTime;
		}
		if (cutsceneSoundOverride)
		{
			if (cutsceneSoundOverrideTimer <= 0f)
			{
				cutsceneSoundOverride = false;
				soundAction.Type = defaultSoundType;
				soundConfirm.Type = defaultSoundType;
				soundDeny.Type = defaultSoundType;
				soundDud.Type = defaultSoundType;
				soundTick.Type = defaultSoundType;
				soundHover.Type = defaultSoundType;
				soundPageIntro.Type = defaultSoundType;
				soundPageOutro.Type = defaultSoundType;
				soundWindowPopUp.Type = defaultSoundType;
				soundWindowPopUpClose.Type = defaultSoundType;
				soundMove.Type = defaultSoundType;
			}
			cutsceneSoundOverrideTimer -= Time.deltaTime;
		}
	}

	private void LateUpdate()
	{
		if (SemiFunc.InputMode() == InputModes.MouseAndKeyboard && !isKeyboardNavigating && !string.IsNullOrEmpty(currentMenuID) && currentMenuID != lastHoverMenuID)
		{
			if (currentMenuID != lastHoverSkippedMenuID)
			{
				lastHoverSkippedMenuID = (MenuIDNavigable(currentMenuID) ? string.Empty : currentMenuID);
			}
			if (currentMenuID != lastHoverSkippedMenuID)
			{
				lastHoverMenuID = currentMenuID;
			}
		}
	}

	private bool MenuIDNavigable(string menuID)
	{
		foreach (MenuButton allMenuButton in allMenuButtons)
		{
			if ((bool)allMenuButton && allMenuButton.MenuID == menuID && (bool)allMenuButton.menuSelectableElement)
			{
				return allMenuButton.menuSelectableElement.IsNavigable();
			}
		}
		foreach (MenuElementHover allMenuHover in allMenuHovers)
		{
			if ((bool)allMenuHover && allMenuHover.menuID == menuID && (bool)allMenuHover.menuSelectableElement)
			{
				return allMenuHover.menuSelectableElement.IsNavigable();
			}
		}
		foreach (MenuSelectableElement allSelectableElement in allSelectableElements)
		{
			if ((bool)allSelectableElement && allSelectableElement.menuID == menuID)
			{
				return allSelectableElement.IsNavigable();
			}
		}
		return true;
	}

	public void MenuEffectHover(float pitch = -1f, float volume = -1f)
	{
		soundHover.Pitch = ((pitch != -1f) ? pitch : soundHover.PitchDefault);
		soundHover.Volume = ((volume != -1f) ? volume : soundHover.VolumeDefault);
		soundHover.Play(soundPosition);
	}

	public void MenuEffectClick(MenuClickEffectType effectType, MenuPage parentPage = null, float pitch = -1f, float volume = -1f, bool soundOnly = false, bool rumble = true)
	{
		switch (effectType)
		{
		case MenuClickEffectType.Action:
			if (rumble)
			{
				SemiFunc.GamepadRumbleThockBigButton();
			}
			if (!soundOnly && (bool)activeSelectionBox)
			{
				activeSelectionBox.SetClick(AssetManager.instance.colorYellow);
			}
			soundAction.Pitch = ((pitch != -1f) ? pitch : soundAction.PitchDefault);
			soundAction.Volume = ((volume != -1f) ? volume : soundAction.VolumeDefault);
			soundAction.Play(soundPosition);
			break;
		case MenuClickEffectType.Confirm:
			if (rumble)
			{
				SemiFunc.GamepadRumbleThockConfirmTap();
			}
			if (!soundOnly && (bool)activeSelectionBox)
			{
				activeSelectionBox.SetClick(Color.green);
			}
			soundConfirm.Pitch = ((pitch != -1f) ? pitch : soundConfirm.PitchDefault);
			soundConfirm.Volume = ((volume != -1f) ? volume : soundConfirm.VolumeDefault);
			soundConfirm.Play(soundPosition);
			break;
		case MenuClickEffectType.Deny:
			if (rumble)
			{
				SemiFunc.GamepadRumbleThockDeny();
			}
			if (!soundOnly && (bool)activeSelectionBox)
			{
				activeSelectionBox.SetClick(Color.red);
			}
			soundDeny.Pitch = ((pitch != -1f) ? pitch : soundDeny.PitchDefault);
			soundDeny.Volume = ((volume != -1f) ? volume : soundDeny.VolumeDefault);
			soundDeny.Play(soundPosition);
			break;
		case MenuClickEffectType.Dud:
			if (rumble)
			{
				SemiFunc.GamepadRumbleThockLetterTap();
			}
			if (!soundOnly)
			{
				activeSelectionBox.SetClick(Color.gray);
			}
			soundDud.Pitch = ((pitch != -1f) ? pitch : soundDud.PitchDefault);
			soundDud.Volume = ((volume != -1f) ? volume : soundDud.VolumeDefault);
			soundDud.Play(soundPosition);
			break;
		case MenuClickEffectType.Tick:
			if (rumble)
			{
				SemiFunc.GamepadRumbleThockLetterTap();
			}
			if (!soundOnly)
			{
				Color click = new Color(0f, 0.5f, 1f, 1f);
				if (!parentPage)
				{
					if ((bool)MenuSelectionBox.instance)
					{
						MenuSelectionBox.instance.SetClick(click);
					}
				}
				else if ((bool)parentPage.selectionBox)
				{
					parentPage.selectionBox.SetClick(click);
				}
			}
			soundTick.Pitch = ((pitch != -1f) ? pitch : soundTick.PitchDefault);
			soundTick.Volume = ((volume != -1f) ? volume : soundTick.VolumeDefault);
			soundTick.Play(soundPosition);
			break;
		}
	}

	public void MenuEffectPopUpOpen()
	{
		SemiFunc.GamepadRumbleThockMenuUp();
		soundWindowPopUp.Play(soundPosition);
	}

	public void MenuEffectPopUpClose()
	{
		SemiFunc.GamepadRumbleThockMenuDown();
		soundWindowPopUpClose.Play(soundPosition);
	}

	public void MenuEffectPageIntro()
	{
		SemiFunc.GamepadRumbleThockMenuUp();
		soundPageIntro.Play(soundPosition);
	}

	public void MenuEffectPageOutro()
	{
		if (soundPageOutroFrame != Time.frameCount)
		{
			soundPageOutroFrame = Time.frameCount;
			SemiFunc.GamepadRumbleThockMenuDown();
			soundPageOutro.Play(soundPosition);
		}
	}

	public void MenuEffectMove()
	{
		SemiFunc.GamepadRumbleThockLetterTap();
		soundMove.Play(soundPosition);
	}

	public void MenuEffectMove(float pitch)
	{
		MenuEffectMove(pitch, 1f);
	}

	public void MenuEffectMove(float pitch, float volumeMultiplier)
	{
		SemiFunc.GamepadRumbleThockLetterTap();
		float pitch2 = soundMove.Pitch;
		float pitchRandom = soundMove.PitchRandom;
		try
		{
			soundMove.Pitch = pitch;
			soundMove.PitchRandom = 0f;
			soundMove.Play(soundPosition, volumeMultiplier);
		}
		finally
		{
			soundMove.Pitch = pitch2;
			soundMove.PitchRandom = pitchRandom;
		}
	}

	private bool IsBackgroundPage(MenuPage page)
	{
		if (!page)
		{
			return false;
		}
		if (page.currentPageState == MenuPage.PageState.Closing)
		{
			return true;
		}
		if (!page.addedPageOnTop)
		{
			if (page.currentPageState != MenuPage.PageState.Inactive)
			{
				return !page.isInteractable;
			}
			return true;
		}
		return false;
	}

	private Selectable ResolveNeighbour(Selectable from, Vector2 navigateDir, out bool isManual)
	{
		Navigation navigation = from.navigation;
		float x = navigateDir.x;
		Selectable selectable = ((x > 0f) ? navigation.selectOnRight : ((!(x < 0f)) ? ((navigateDir.y > 0f) ? navigation.selectOnUp : navigation.selectOnDown) : navigation.selectOnLeft));
		Selectable selectable2 = selectable;
		isManual = selectable2;
		if ((bool)selectable2)
		{
			return selectable2;
		}
		if (navigation.mode == Navigation.Mode.Explicit)
		{
			return null;
		}
		return FindSelectableByEdges(from, navigateDir);
	}

	private static (Vector2 min, Vector2 max) NavigationRect(Selectable selectable, bool horizontal)
	{
		Vector2 vector = selectable.transform.position;
		Vector2 item = vector;
		if (selectable.transform is RectTransform rectTransform)
		{
			rectTransform.GetWorldCorners(navigationCorners);
			vector = navigationCorners[0];
			item = navigationCorners[2];
		}
		if (!horizontal)
		{
			return (min: vector, max: item);
		}
		return (min: new Vector2(vector.y, vector.x), max: new Vector2(item.y, item.x));
	}

	private Selectable FindSelectableByEdges(Selectable from, Vector2 navigateDir)
	{
		bool flag = navigateDir.x != 0f;
		float num = Mathf.Sign(flag ? navigateDir.x : navigateDir.y);
		(Vector2 min, Vector2 max) tuple = NavigationRect(from, flag);
		Vector2 item = tuple.min;
		Vector2 item2 = tuple.max;
		float num2 = ((num > 0f) ? item2.y : item.y);
		float num3 = (item.x + item2.x) * 0.5f;
		if (navigationSelectablesBuffer.Length < Selectable.allSelectableCount)
		{
			navigationSelectablesBuffer = new Selectable[Mathf.NextPowerOfTwo(Selectable.allSelectableCount)];
		}
		int num4 = Selectable.AllSelectablesNoAlloc(navigationSelectablesBuffer);
		Selectable result = null;
		float num5 = float.PositiveInfinity;
		for (int i = 0; i < num4; i++)
		{
			Selectable selectable = navigationSelectablesBuffer[i];
			if (selectable == from || !selectable || !selectable.IsInteractable() || selectable.navigation.mode == Navigation.Mode.None)
			{
				continue;
			}
			(Vector2 min, Vector2 max) tuple2 = NavigationRect(selectable, flag);
			Vector2 item3 = tuple2.min;
			Vector2 item4 = tuple2.max;
			float num6 = ((item3.y + item4.y) * 0.5f - num2) * num;
			if (!(num6 <= 0f))
			{
				float num7 = Mathf.Max(0f, item3.x - item2.x, item.x - item4.x);
				float num8 = num6 + num7 * 2f + Mathf.Abs((item3.x + item4.x) * 0.5f - num3) * 0.1f;
				if (num8 < num5)
				{
					num5 = num8;
					result = selectable;
				}
			}
		}
		return result;
	}

	private void StateOpen()
	{
		if (stateStart)
		{
			InputManager.instance.SwitchToUIInputs();
		}
		SemiFunc.CursorUnlock(0.1f);
		PlayerController.instance.InputDisableTimer = 0.1f;
		if (!currentMenuPage)
		{
			StateSet(MenuState.Closed);
			return;
		}
		if (SemiFunc.InputMode() == InputModes.MouseAndKeyboard)
		{
			if (!isKeyboardNavigating && SemiFunc.NoTextInputsActive() && (SemiFunc.InputUINavigate() != Vector2.zero || InputManager.instance.IsUIClickFromKeyboardThisFrame()))
			{
				isKeyboardNavigating = true;
			}
			else if (isKeyboardNavigating && (!SemiFunc.NoTextInputsActive() || (SemiFunc.InputDown(InputKey.UIClick) && !InputManager.instance.IsUIClickFromKeyboardThisFrame()) || InputManager.instance.GetMenuMouseDelta().sqrMagnitude > 0.0001f))
			{
				isKeyboardNavigating = false;
			}
		}
		if ((SemiFunc.InputMode() != InputModes.Gamepad && !isKeyboardNavigating) || InputManager.instance.IsUIClickFromMouseThisFrame() || !SemiFunc.NoExternalTextInputActive() || !TryDetermineCurrentSelectedElement(out var currentSelectedElement))
		{
			return;
		}
		lastHoverMenuID = currentSelectedElement.menuID;
		MenuSelectableElement menuSelectableElement = null;
		Vector2 repeatedNavigationDirection = GetRepeatedNavigationDirection();
		if (!repeatedNavigationDirection.AlmostEquals(Vector2.zero, float.Epsilon))
		{
			Selectable selectable = null;
			Selectable selectable2 = currentSelectedElement;
			bool isManual = false;
			for (int i = 0; i < 16; i++)
			{
				Selectable selectable3 = ResolveNeighbour(selectable2, repeatedNavigationDirection, out isManual);
				if (selectable3 == null)
				{
					break;
				}
				if ((selectable3.gameObject.activeInHierarchy || HiddenByScrollBox(selectable3)) && selectable3.IsInteractable())
				{
					MenuSelectableElement menuSelectableElement2 = null;
					MenuButton menuButton = selectable3.GetComponent<MenuButton>() ?? selectable3.GetComponentInParent<MenuButton>();
					if (!menuButton)
					{
						MenuBigButton menuBigButton = selectable3.GetComponent<MenuBigButton>() ?? selectable3.GetComponentInParent<MenuBigButton>();
						if ((bool)menuBigButton)
						{
							menuButton = menuBigButton.menuButton;
						}
						MenuTwoOptions menuTwoOptions = selectable3.GetComponent<MenuTwoOptions>() ?? selectable3.GetComponentInParent<MenuTwoOptions>();
						if ((bool)menuTwoOptions)
						{
							menuButton = menuTwoOptions.currentButton;
						}
					}
					if ((bool)menuButton && (bool)menuButton.menuSelectableElement)
					{
						menuSelectableElement2 = menuButton.menuSelectableElement;
					}
					MenuElementHover menuElementHover = selectable3.GetComponent<MenuElementHover>() ?? selectable3.GetComponentInParent<MenuElementHover>();
					bool flag = (bool)menuElementHover && (bool)menuElementHover.menuSelectableElement;
					if (flag)
					{
						menuSelectableElement2 = menuElementHover.menuSelectableElement;
					}
					if (!menuSelectableElement2)
					{
						menuSelectableElement2 = selectable3.GetComponent<MenuSelectableElement>();
					}
					if (!menuSelectableElement2 || menuSelectableElement2.IsInteractable())
					{
						selectable = selectable3;
						menuSelectableElement = menuSelectableElement2;
						if (flag)
						{
							menuElementHover.OnHoverStart();
						}
						break;
					}
				}
				selectable2 = selectable3;
			}
			if (selectable != null && menuSelectableElement == null)
			{
				Debug.LogWarning($"MenuManager, attempted to select next element but no valid candidates, {selectable}", selectable);
			}
			bool flag2 = Mathf.Abs(repeatedNavigationDirection.x) > Mathf.Abs(repeatedNavigationDirection.y);
			bool flag3 = menuSelectableElement != null && (bool)menuSelectableElement.menuScrollBox && menuSelectableElement.menuScrollBox.restoreSelectionOnEnter;
			if (menuSelectableElement != null && !menuSelectableElement.skipRegionSelectionRestore && (flag2 | flag3))
			{
				UnityEngine.Object obj = NavigationRegionGet(menuSelectableElement);
				if ((bool)obj && obj != NavigationRegionGet(currentSelectedElement))
				{
					if (lastSelectedPerRegion.TryGetValue(obj, out var value) && RememberedSelectionValid(value))
					{
						menuSelectableElement = value;
					}
					else if (flag2 && !isManual && menuSelectableElement.menuScrollBox != null)
					{
						MenuSelectableElement topmostVisibleSelectable = menuSelectableElement.menuScrollBox.GetTopmostVisibleSelectable();
						if (topmostVisibleSelectable != null)
						{
							menuSelectableElement = topmostVisibleSelectable;
						}
					}
				}
			}
		}
		if (menuSelectableElement == null)
		{
			menuSelectableElement = currentSelectedElement;
		}
		if (!(menuSelectableElement != null))
		{
			return;
		}
		bool flag4 = currentSelectedElement != menuSelectableElement;
		if (flag4 && menuSelectableElement.menuScrollBox != null && !menuSelectableElement.gameObject.activeInHierarchy)
		{
			RectTransform scroller = menuSelectableElement.menuScrollBox.scroller;
			Transform parent = menuSelectableElement.transform;
			while ((bool)parent && parent.parent != scroller)
			{
				parent = parent.parent;
			}
			if ((bool)parent && !parent.gameObject.activeSelf)
			{
				parent.gameObject.SetActive(value: true);
			}
		}
		RememberSelection(menuSelectableElement);
		lastHoverMenuID = menuSelectableElement.menuID;
		currentMenuID = menuSelectableElement.menuID;
		currentMenuIDTransform = menuSelectableElement.rectTransform;
		if (flag4)
		{
			if (repeatedNavigationDirection.y > 0f)
			{
				SemiFunc.GamepadRumbleThockMenuUp();
			}
			else if (repeatedNavigationDirection.y < 0f)
			{
				SemiFunc.GamepadRumbleThockMenuDown();
			}
			else
			{
				SemiFunc.GamepadRumbleThockLetterTap();
			}
			MenuElementCosmeticCategoryScroll componentInParent = currentMenuIDTransform.GetComponentInParent<MenuElementCosmeticCategoryScroll>();
			if ((bool)componentInParent)
			{
				componentInParent.ScrollToShow(currentMenuIDTransform);
			}
			MenuScrollBox componentInParent2 = currentMenuIDTransform.GetComponentInParent<MenuScrollBox>();
			if (componentInParent2 != null && componentInParent2.ShouldScrollToChild(currentMenuIDTransform))
			{
				componentInParent2.ScrollToChild(currentMenuIDTransform);
			}
		}
	}

	private static bool HiddenByScrollBox(Selectable candidate)
	{
		if (!(candidate is MenuSelectableElement menuSelectableElement) || !menuSelectableElement.menuScrollBox || !menuSelectableElement.menuScrollBox.isActiveAndEnabled)
		{
			return false;
		}
		RectTransform scroller = menuSelectableElement.menuScrollBox.scroller;
		Transform parent = menuSelectableElement.transform;
		while ((bool)parent && parent.parent != scroller)
		{
			if (!parent.gameObject.activeSelf)
			{
				return false;
			}
			parent = parent.parent;
		}
		if ((bool)parent && !parent.gameObject.activeSelf)
		{
			return scroller.gameObject.activeInHierarchy;
		}
		return false;
	}

	private static UnityEngine.Object NavigationRegionGet(MenuSelectableElement element)
	{
		if (!element)
		{
			return null;
		}
		if (!element.menuScrollBox)
		{
			return element.parentPage;
		}
		return element.menuScrollBox;
	}

	private void RememberSelection(MenuSelectableElement element)
	{
		UnityEngine.Object obj = NavigationRegionGet(element);
		if (!obj)
		{
			return;
		}
		if (lastSelectedPerRegion.Count > 32)
		{
			foreach (UnityEngine.Object item in lastSelectedPerRegion.Keys.Where((UnityEngine.Object k) => !k).ToList())
			{
				lastSelectedPerRegion.Remove(item);
			}
		}
		lastSelectedPerRegion[obj] = element;
	}

	private static bool RememberedSelectionValid(MenuSelectableElement element)
	{
		if (!element || !element.IsInteractable())
		{
			return false;
		}
		if (!element.gameObject.activeInHierarchy)
		{
			return element.menuScrollBox != null;
		}
		return true;
	}

	private Vector2 GetRepeatedNavigationDirection()
	{
		Vector2 vector = SemiFunc.InputUINavigate();
		Vector2 vector2 = Vector2.zero;
		if (vector.sqrMagnitude >= 0.25f)
		{
			vector2 = ((Mathf.Abs(vector.x) > Mathf.Abs(vector.y)) ? new Vector2(Mathf.Sign(vector.x), 0f) : new Vector2(0f, Mathf.Sign(vector.y)));
		}
		if (vector2 == Vector2.zero)
		{
			navigationHeldDirection = Vector2.zero;
			navigationRepeatTimer = 0f;
			navigationRepeatCount = 0;
			return Vector2.zero;
		}
		if (vector2 != navigationHeldDirection)
		{
			navigationHeldDirection = vector2;
			navigationRepeatTimer = 0.3f;
			navigationRepeatCount = 0;
			return vector2;
		}
		navigationRepeatTimer -= Time.deltaTime;
		if (navigationRepeatTimer > 0f)
		{
			return Vector2.zero;
		}
		navigationRepeatCount++;
		navigationRepeatTimer = ((navigationRepeatCount >= 3) ? 0.1f : 0.3f);
		return vector2;
	}

	private bool TryDetermineCurrentSelectedElement(out MenuSelectableElement currentSelectedElement)
	{
		foreach (MenuButton allMenuButton in allMenuButtons)
		{
			if (!IsBackgroundPage(allMenuButton.parentPage) && allMenuButton.MenuID == lastHoverMenuID && allMenuButton.menuSelectableElement != null && allMenuButton.menuSelectableElement.IsInteractable())
			{
				currentSelectedElement = allMenuButton.menuSelectableElement;
				return true;
			}
		}
		foreach (MenuElementHover allMenuHover in allMenuHovers)
		{
			if (!IsBackgroundPage(allMenuHover.parentPage) && allMenuHover.menuID == lastHoverMenuID && allMenuHover.menuSelectableElement != null && allMenuHover.menuSelectableElement.IsInteractable())
			{
				currentSelectedElement = allMenuHover.menuSelectableElement;
				return true;
			}
		}
		foreach (MenuSelectableElement allSelectableElement in allSelectableElements)
		{
			if (!IsBackgroundPage(allSelectableElement.parentPage) && allSelectableElement.menuID == lastHoverMenuID && allSelectableElement.IsInteractable())
			{
				currentSelectedElement = allSelectableElement;
				return true;
			}
		}
		foreach (MenuButton allMenuButton2 in allMenuButtons)
		{
			if (!IsBackgroundPage(allMenuButton2.parentPage) && allMenuButton2.hovering && allMenuButton2.menuSelectableElement != null && allMenuButton2.menuSelectableElement.IsNavigable())
			{
				currentSelectedElement = allMenuButton2.menuSelectableElement;
				return true;
			}
		}
		foreach (MenuElementHover allMenuHover2 in allMenuHovers)
		{
			if (!IsBackgroundPage(allMenuHover2.parentPage) && allMenuHover2.isHovering && allMenuHover2.menuSelectableElement != null && allMenuHover2.menuSelectableElement.IsNavigable())
			{
				currentSelectedElement = allMenuHover2.menuSelectableElement;
				return true;
			}
		}
		foreach (MenuButton allMenuButton3 in allMenuButtons)
		{
			if (!IsBackgroundPage(allMenuButton3.parentPage) && !(allMenuButton3.menuSelectableElement == null) && allMenuButton3.menuSelectableElement.IsInteractable())
			{
				allMenuButton3.ProcessHover();
				currentSelectedElement = allMenuButton3.menuSelectableElement;
				return true;
			}
		}
		foreach (MenuElementHover allMenuHover3 in allMenuHovers)
		{
			if (!IsBackgroundPage(allMenuHover3.parentPage) && !(allMenuHover3.menuSelectableElement == null) && allMenuHover3.menuSelectableElement.IsInteractable())
			{
				allMenuHover3.OnHoverStart();
				currentSelectedElement = allMenuHover3.menuSelectableElement;
				return true;
			}
		}
		currentSelectedElement = null;
		return false;
	}

	private void StateClosed()
	{
		if (stateStart)
		{
			InputManager.instance.SwitchToPlayerInputs();
			isKeyboardNavigating = false;
		}
		if ((bool)currentMenuPage)
		{
			StateSet(MenuState.Open);
		}
	}

	public void PageAdd(MenuPage menuPage)
	{
		if (!allPages.Contains(menuPage))
		{
			allPages.Add(menuPage);
		}
	}

	public void PageRemove(MenuPage menuPage)
	{
		allPages.Remove(menuPage);
		addedPagesOnTop.Remove(menuPage);
	}

	internal int HighestOpenPriority()
	{
		int num = 0;
		foreach (MenuPage allPage in allPages)
		{
			if ((bool)allPage && allPage.currentPageState != MenuPage.PageState.Closing && allPage.currentPageState != MenuPage.PageState.Closed && allPage.interactionPriority > num)
			{
				num = allPage.interactionPriority;
			}
		}
		return num;
	}

	internal void RefreshPageInteractivity()
	{
		int num = HighestOpenPriority();
		foreach (MenuPage allPage in allPages)
		{
			if ((bool)allPage)
			{
				bool flag = allPage.currentPageState == MenuPage.PageState.Closing || allPage.currentPageState == MenuPage.PageState.Closed;
				allPage.SetInteractable(!flag && !allPage.interactionBlocked && allPage.interactionPriority >= num);
			}
		}
	}

	public bool PageIsOnTop(MenuPageIndex _menuPageIndex)
	{
		foreach (MenuPage item in addedPagesOnTop)
		{
			if (item.menuPageIndex == _menuPageIndex)
			{
				return true;
			}
		}
		return false;
	}

	public MenuPage PageOpen(MenuPageIndex menuPageIndex, bool addedPageOnTop = false)
	{
		MenuPages menuPages = this.menuPages.Find((MenuPages x) => x.menuPageIndex == menuPageIndex);
		if (menuPages == null)
		{
			Debug.LogError("Page not found");
			return null;
		}
		PlayerExpressionsUI playerExpressionsUI = PlayerExpressionsUI.instance;
		if ((bool)playerExpressionsUI && (bool)playerExpressionsUI.wheel)
		{
			playerExpressionsUI.wheel.CloseForMenu();
		}
		GameObject obj = UnityEngine.Object.Instantiate(menuPages.menuPage, MenuHolder.instance.transform, worldPositionStays: true);
		obj.GetComponent<RectTransform>().localPosition = new Vector2(0f, 0f);
		obj.GetComponent<RectTransform>().localScale = new Vector3(1f, 1f, 1f);
		MenuPage component = obj.GetComponent<MenuPage>();
		component.addedPageOnTop = addedPageOnTop;
		if (!addedPageOnTop)
		{
			PageSetCurrent(menuPageIndex, component);
		}
		else
		{
			component.parentPage = currentMenuPage;
		}
		return component;
	}

	public void PageClose(MenuPageIndex menuPageIndex)
	{
		if (menuPages.Find((MenuPages x) => x.menuPageIndex == menuPageIndex) != null)
		{
			MenuPage menuPage = allPages.Find((MenuPage x) => x.menuPageIndex == menuPageIndex);
			if (!(menuPage == null))
			{
				menuPage.PageStateSet(MenuPage.PageState.Closing);
				allPages.Remove(menuPage);
			}
		}
	}

	public bool PageCheck(MenuPageIndex menuPageIndex)
	{
		return allPages.Find((MenuPage x) => x.menuPageIndex == menuPageIndex) != null;
	}

	public void PageSwap(MenuPageIndex menuPageIndex)
	{
		if ((bool)currentMenuPage && currentMenuPage.menuPageIndex != menuPageIndex && currentMenuPage.currentPageState == MenuPage.PageState.Active)
		{
			currentMenuPage.PageStateSet(MenuPage.PageState.Closing);
			PageOpen(menuPageIndex);
		}
	}

	public MenuPage PageOpenOnTop(MenuPageIndex menuPageIndex)
	{
		MenuPage menuPage = currentMenuPage;
		PageInactiveAdd(menuPage);
		currentMenuPage.PageStateSet(MenuPage.PageState.Inactive);
		MenuPage menuPage2 = PageOpen(menuPageIndex);
		menuPage2.pageIsOnTopOfOtherPage = true;
		menuPage2.pageUnderThisPage = menuPage;
		menuPage2.interactionPriority = HighestOpenPriority() + 1;
		return menuPage2;
	}

	public MenuPage PageAddOnTop(MenuPageIndex menuPageIndex)
	{
		if (addedPagesOnTop.Contains(currentMenuPage))
		{
			return null;
		}
		MenuPage menuPage = PageOpen(menuPageIndex, addedPageOnTop: true);
		if (!addedPagesOnTop.Contains(menuPage))
		{
			addedPagesOnTop.Add(menuPage);
		}
		menuPage.interactionPriority = HighestOpenPriority();
		return menuPage;
	}

	public void PagePopUpTwoOptions(MenuButtonPopUp menuButtonPopUp, string popUpHeader, LocalizedAsset localizedHeader, Color popUpHeaderColor, string popUpText, LocalizedAsset localizedBody, string option1Text, LocalizedAsset localizedOption1, string option2Text, LocalizedAsset localizedOption2, bool richText)
	{
		if ((bool)currentMenuPage)
		{
			MenuPageIndex menuPageIndex = MenuPageIndex.PopUpTwoOptions;
			MenuPage pageUnderThisPage = currentMenuPage;
			currentMenuPage.PageStateSet(MenuPage.PageState.Inactive);
			MenuPage menuPage = PageOpen(menuPageIndex, addedPageOnTop: true);
			menuPage.pageIsOnTopOfOtherPage = true;
			menuPage.pageUnderThisPage = pageUnderThisPage;
			menuPage.interactionPriority = HighestOpenPriority() + 1;
			MenuPageTwoOptions component = menuPage.GetComponent<MenuPageTwoOptions>();
			menuPage.menuHeader.text = localizedHeader?.GetLocalizedString() ?? popUpHeader;
			menuPage.menuHeader.isRightToLeftText = (bool)localizedHeader && localizedHeader.IsRightToLeft();
			menuPage.menuHeaderName = popUpHeader;
			menuPage.menuHeader.color = popUpHeaderColor;
			component.option1Event = menuButtonPopUp.option1Event;
			component.option2Event = menuButtonPopUp.option2Event;
			component.bodyTextMesh.text = localizedBody?.GetLocalizedString() ?? popUpText;
			component.bodyTextMesh.isRightToLeftText = (bool)localizedBody && localizedBody.IsRightToLeft();
			component.option1Button.buttonTextString = localizedOption1?.GetLocalizedString() ?? option1Text;
			component.option1Button.buttonText.isRightToLeftText = (bool)localizedOption1 && localizedOption1.IsRightToLeft();
			component.option2Button.buttonTextString = localizedOption2?.GetLocalizedString() ?? option2Text;
			component.option2Button.buttonText.isRightToLeftText = (bool)localizedOption2 && localizedOption2.IsRightToLeft();
			component.richText = richText;
		}
	}

	public void PagePopUpTextInput(string popUpHeader, LocalizedAsset localizedHeader, Color popUpHeaderColor, string popUpText, LocalizedAsset localizedBody, string defaultText, string confirmText, LocalizedAsset localizedConfirm, bool upperOnly, int maxLength, bool allowEmpty, UnityAction<string> confirmEvent, UnityAction cancelEvent)
	{
		if ((bool)currentMenuPage)
		{
			MenuPageIndex menuPageIndex = MenuPageIndex.PopUpTextInput;
			MenuPage pageUnderThisPage = currentMenuPage;
			currentMenuPage.PageStateSet(MenuPage.PageState.Inactive);
			MenuPage menuPage = PageOpen(menuPageIndex, addedPageOnTop: true);
			menuPage.pageIsOnTopOfOtherPage = true;
			menuPage.pageUnderThisPage = pageUnderThisPage;
			menuPage.interactionPriority = HighestOpenPriority() + 1;
			MenuPagePopUpTextInput component = menuPage.GetComponent<MenuPagePopUpTextInput>();
			menuPage.menuHeader.text = localizedHeader?.GetLocalizedString() ?? popUpHeader;
			menuPage.menuHeader.isRightToLeftText = (bool)localizedHeader && localizedHeader.IsRightToLeft();
			menuPage.menuHeaderName = popUpHeader;
			menuPage.menuHeader.color = popUpHeaderColor;
			component.bodyTextMesh.text = localizedBody?.GetLocalizedString() ?? popUpText;
			component.bodyTextMesh.isRightToLeftText = (bool)localizedBody && localizedBody.IsRightToLeft();
			component.confirmButton.buttonTextString = localizedConfirm?.GetLocalizedString() ?? confirmText;
			component.menuTextInput.upperOnly = upperOnly;
			component.menuTextInput.maxLength = maxLength;
			component.menuTextInput.textCurrent = defaultText ?? "";
			component.allowEmpty = allowEmpty;
			component.confirmEvent = new UnityEvent<string>();
			if (confirmEvent != null)
			{
				component.confirmEvent.AddListener(confirmEvent);
			}
			component.cancelEvent = new UnityEvent();
			if (cancelEvent != null)
			{
				component.cancelEvent.AddListener(cancelEvent);
			}
		}
	}

	public void PageSelectButtonByEvent(MenuPage _menuPage, string _methodName)
	{
		if (!_menuPage)
		{
			return;
		}
		MenuButton[] componentsInChildren = _menuPage.GetComponentsInChildren<MenuButton>(includeInactive: true);
		foreach (MenuButton menuButton in componentsInChildren)
		{
			if (!string.IsNullOrEmpty(menuButton.MenuID))
			{
				Button component = menuButton.GetComponent<Button>();
				MenuButtonPopUp component2 = menuButton.GetComponent<MenuButtonPopUp>();
				if (((bool)component && EventCallsMethod(component.onClick, _methodName)) || ((bool)component2 && (EventCallsMethod(component2.option1Event, _methodName) || EventCallsMethod(component2.option2Event, _methodName))))
				{
					lastHoverMenuID = menuButton.MenuID;
					break;
				}
			}
		}
	}

	private static bool EventCallsMethod(UnityEventBase _event, string _methodName)
	{
		if (_event == null)
		{
			return false;
		}
		for (int i = 0; i < _event.GetPersistentEventCount(); i++)
		{
			if (_event.GetPersistentMethodName(i) == _methodName)
			{
				return true;
			}
		}
		return false;
	}

	public void PageSetCurrent(MenuPageIndex menuPageIndex, MenuPage menuPage)
	{
		if ((bool)currentMenuPage && currentMenuPage != menuPage && (currentMenuPage.currentPageState == MenuPage.PageState.Opening || currentMenuPage.currentPageState == MenuPage.PageState.Active))
		{
			currentMenuPage.PageStateSet(MenuPage.PageState.Closing);
		}
		if ((bool)menuPage && menuPage != currentMenuPage && menuPage.currentPageState == MenuPage.PageState.Inactive && !string.IsNullOrEmpty(menuPage.menuIDBeforeInactive))
		{
			lastHoverMenuID = menuPage.menuIDBeforeInactive;
		}
		currentMenuPageIndex = menuPageIndex;
		currentMenuPage = menuPage;
	}

	public void StateSet(MenuState state)
	{
		currentMenuState = (int)state;
	}

	private void PageInactiveAdd(MenuPage menuPage)
	{
		if (!inactivePages.Contains(menuPage))
		{
			inactivePages.Add(menuPage);
		}
	}

	private void PageInactiveRemove(MenuPage menuPage)
	{
		if (inactivePages.Contains(menuPage))
		{
			inactivePages.Remove(menuPage);
		}
	}

	public void PageReactivatePageUnderThisPage(MenuPage _menuPage)
	{
		if (!_menuPage)
		{
			return;
		}
		MenuPage pageUnderThisPage = _menuPage.pageUnderThisPage;
		if ((!(currentMenuPage != _menuPage) || ((bool)pageUnderThisPage && !(currentMenuPage != pageUnderThisPage))) && (bool)pageUnderThisPage)
		{
			if (pageUnderThisPage.currentPageState == MenuPage.PageState.Inactive)
			{
				pageUnderThisPage.PageStateSet(MenuPage.PageState.Activating);
			}
			if (!string.IsNullOrEmpty(pageUnderThisPage.menuIDBeforeInactive))
			{
				lastHoverMenuID = pageUnderThisPage.menuIDBeforeInactive;
			}
			PageSetCurrent(pageUnderThisPage.menuPageIndex, pageUnderThisPage);
		}
	}

	public void PageCloseAllExcept(MenuPageIndex menuPageIndex)
	{
		foreach (MenuPage allPage in allPages)
		{
			if (allPage.menuPageIndex != menuPageIndex)
			{
				allPage.PageStateSet(MenuPage.PageState.Closing);
			}
		}
	}

	public void PageCloseAll()
	{
		foreach (MenuPage allPage in allPages)
		{
			allPage.PageStateSet(MenuPage.PageState.Closing);
		}
	}

	public void PageCloseAllAddedOnTop()
	{
		foreach (MenuPage item in addedPagesOnTop)
		{
			item.PageStateSet(MenuPage.PageState.Closing);
		}
	}

	public void PlayerHeadAdd(MenuPlayerHead head)
	{
		if (!playerHeads.Contains(head))
		{
			playerHeads.Add(head);
		}
		for (int i = 0; i < playerHeads.Count; i++)
		{
			if (playerHeads[i] == null)
			{
				playerHeads.RemoveAt(i);
			}
		}
	}

	public void SetActiveSelectionBox(MenuSelectionBox selectBox)
	{
		activeSelectionBox = selectBox;
	}

	public void PlayerHeadRemove(MenuPlayerHead head)
	{
		if (playerHeads.Contains(head))
		{
			playerHeads.Remove(head);
		}
		for (int i = 0; i < playerHeads.Count; i++)
		{
			if (playerHeads[i] == null)
			{
				playerHeads.RemoveAt(i);
			}
		}
	}

	public void PagePopUpScheduled(string headerText, Color headerColor, string bodyText, string buttonText, bool richText)
	{
		pagePopUpScheduled = true;
		pagePopUpScheduledHeaderText = headerText;
		pagePopUpScheduledHeaderColor = headerColor;
		pagePopUpScheduledBodyText = bodyText;
		pagePopUpScheduledButtonText = buttonText;
		pagePopUpScheduledRichText = richText;
	}

	public void PagePopUpScheduledShow()
	{
		if (pagePopUpScheduled)
		{
			PagePopUp(pagePopUpScheduledHeaderText, pagePopUpScheduledHeaderColor, pagePopUpScheduledBodyText, pagePopUpScheduledButtonText, pagePopUpScheduledRichText);
			PagePopUpScheduledReset();
		}
	}

	public void PagePopUpScheduledReset()
	{
		pagePopUpScheduled = false;
	}

	public void SelectionBoxAdd(MenuSelectionBox selectBox)
	{
		if (!selectionBoxes.Contains(selectBox))
		{
			selectionBoxes.Add(selectBox);
		}
		for (int i = 0; i < selectionBoxes.Count; i++)
		{
			if (selectionBoxes[i] == null)
			{
				selectionBoxes.RemoveAt(i);
			}
		}
	}

	public void SelectionBoxRemove(MenuSelectionBox selectBox)
	{
		if (selectionBoxes.Contains(selectBox))
		{
			selectionBoxes.Remove(selectBox);
		}
		for (int i = 0; i < selectionBoxes.Count; i++)
		{
			if (selectionBoxes[i] == null)
			{
				selectionBoxes.RemoveAt(i);
			}
		}
	}

	public MenuSelectionBox SelectionBoxGetCorrect(MenuPage parentPage, MenuScrollBox menuScrollBox, MenuElementCosmeticCategoryScroll categoryScroll)
	{
		return selectionBoxes.Find((MenuSelectionBox x) => x.menuPage == parentPage && x.menuScrollBox == menuScrollBox && x.categoryScroll == categoryScroll);
	}

	public void PagePopUp(string headerText, Color headerColor, string bodyText, string buttonText, bool richText)
	{
		MenuPageIndex menuPageIndex = MenuPageIndex.PopUp;
		MenuPage menuPage = currentMenuPage;
		if (currentMenuPage.menuPageIndex == MenuPageIndex.PopUpTwoOptions)
		{
			menuPage = (currentMenuPage = currentMenuPage.pageUnderThisPage);
		}
		menuPage.PageStateSet(MenuPage.PageState.Inactive);
		MenuPage menuPage2 = PageOpen(menuPageIndex, addedPageOnTop: true);
		menuPage2.pageIsOnTopOfOtherPage = true;
		menuPage2.pageUnderThisPage = menuPage;
		menuPage2.interactionPriority = HighestOpenPriority() + 1;
		MenuPagePopUp component = menuPage2.GetComponent<MenuPagePopUp>();
		menuPage2.menuHeaderName = headerText;
		menuPage2.menuHeader.text = headerText;
		menuPage2.menuHeader.color = headerColor;
		component.bodyTextMesh.text = bodyText;
		component.okButton.buttonTextString = buttonText;
		component.richText = richText;
		currentMenuPage = menuPage2;
		MenuEffectPopUpOpen();
	}

	public void TextInputActive()
	{
		textInputActive = true;
		textInputActiveTimer = 0.1f;
	}

	public void CutsceneSoundOverride()
	{
		if (!cutsceneSoundOverride)
		{
			soundAction.Type = cutsceneSoundType;
			soundConfirm.Type = cutsceneSoundType;
			soundDeny.Type = cutsceneSoundType;
			soundDud.Type = cutsceneSoundType;
			soundTick.Type = cutsceneSoundType;
			soundHover.Type = cutsceneSoundType;
			soundPageIntro.Type = cutsceneSoundType;
			soundPageOutro.Type = cutsceneSoundType;
			soundWindowPopUp.Type = cutsceneSoundType;
			soundWindowPopUpClose.Type = cutsceneSoundType;
			soundMove.Type = cutsceneSoundType;
			cutsceneSoundOverride = true;
		}
		cutsceneSoundOverrideTimer = 0.1f;
	}
}
