using UnityEngine;
using UnityEngine.UI;

public class MenuElementHover : MonoBehaviour
{
	private RectTransform rectTransform;

	private float buttonPitch;

	public bool hasHoverEffect = true;

	internal string menuID = "-1";

	private float disableTimer;

	private MenuScrollBox menuScrollBox;

	private ScrollRect scrollRect;

	internal bool isHovering { get; private set; }

	public MenuSelectableElement menuSelectableElement { get; private set; }

	public MenuPage parentPage { get; private set; }

	internal bool JustBecameCurrentTarget
	{
		get
		{
			if (MenuManager.instance != null)
			{
				return MenuManager.instance.currentTargetChangedThisFrame;
			}
			return false;
		}
	}

	private void Awake()
	{
		rectTransform = GetComponent<RectTransform>();
		menuSelectableElement = GetComponent<MenuSelectableElement>();
		parentPage = GetComponentInParent<MenuPage>();
		menuScrollBox = GetComponentInParent<MenuScrollBox>();
		scrollRect = GetComponentInParent<ScrollRect>();
	}

	private void Start()
	{
		buttonPitch = SemiFunc.MenuGetPitchFromYPos(rectTransform);
		if ((bool)menuSelectableElement)
		{
			menuID = menuSelectableElement.menuID;
		}
	}

	private void OnEnable()
	{
		MenuManager.instance?.RegisterHoverElement(this);
	}

	private void OnDisable()
	{
		MenuManager.instance?.UnregisterHoverElement(this);
	}

	private void Update()
	{
		if (disableTimer > 0f)
		{
			disableTimer -= Time.deltaTime;
			isHovering = false;
		}
		else if (SemiFunc.InputMode() == InputModes.MouseAndKeyboard && (bool)MenuManager.instance && !MenuManager.instance.isKeyboardNavigating && SemiFunc.UIMouseHover(parentPage, rectTransform, menuID, 0f, 0f, menuScrollBox, scrollRect))
		{
			OnHoverStart();
		}
		else if ((bool)menuSelectableElement && (bool)MenuManager.instance && (SemiFunc.InputMode() == InputModes.Gamepad || MenuManager.instance.isKeyboardNavigating) && menuID == MenuManager.instance.currentMenuID)
		{
			OnHoverStart();
		}
		else if (isHovering)
		{
			isHovering = false;
		}
		if (hasHoverEffect && isHovering)
		{
			SemiFunc.MenuSelectionBoxTargetSet(parentPage, rectTransform);
		}
	}

	public void OnHoverStart()
	{
		if (!isHovering && hasHoverEffect)
		{
			MenuManager.instance.MenuEffectHover(buttonPitch);
		}
		isHovering = true;
	}

	public void Disable()
	{
		disableTimer = 0.1f;
	}
}
