using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class MenuElementCosmeticButtonPopup : MonoBehaviour
{
	public GameObject mainBgObj;

	public GameObject dropdownObj;

	public MenuButton toggleButton;

	private bool toggleButtonHovered;

	public SemiUI toggleSemiUI;

	internal List<MenuButton> dropdownButtons = new List<MenuButton>();

	private List<MenuButton> orderedDropdownButtons = new List<MenuButton>();

	private MenuButton hoveredDropdownButton;

	internal Selectable selectOnDownWhenClosed;

	private float toggleLerp = 1f;

	public AnimationCurve dropdownIntroCurve;

	public AnimationCurve dropdownOutroCurve;

	public AnimationCurve dropdownScaleIntroCurve;

	public AnimationCurve dropdownScaleOutroCurve;

	public AnimationCurve mainBgIntroCurve;

	public AnimationCurve mainBgOutroCurve;

	internal bool dropdownActive = true;

	private float dropdownPositionY;

	private float dropdownScaleY;

	[Space]
	public Sound soundIntro;

	public Sound soundOutro;

	private void Awake()
	{
		MenuButton[] componentsInChildren = dropdownObj.GetComponentsInChildren<MenuButton>(includeInactive: true);
		foreach (MenuButton item in componentsInChildren)
		{
			dropdownButtons.Add(item);
		}
	}

	private void Start()
	{
		SetupDropdownNavigation();
	}

	private void SetupDropdownNavigation()
	{
		orderedDropdownButtons = (from menuButton in dropdownButtons
			where (bool)menuButton && (bool)menuButton.menuSelectableElement
			orderby menuButton.menuSelectableElement.rectTransform.position.x
			select menuButton).ToList();
		for (int num = 0; num < orderedDropdownButtons.Count; num++)
		{
			MenuSelectableElement menuSelectableElement = orderedDropdownButtons[num].menuSelectableElement;
			Navigation navigation = menuSelectableElement.navigation;
			if (num > 0)
			{
				navigation.selectOnLeft = orderedDropdownButtons[num - 1].menuSelectableElement;
			}
			if (num < orderedDropdownButtons.Count - 1)
			{
				navigation.selectOnRight = orderedDropdownButtons[num + 1].menuSelectableElement;
			}
			menuSelectableElement.navigation = navigation;
		}
		MenuSelectableElement menuSelectableElement2 = (toggleButton ? toggleButton.menuSelectableElement : null);
		if (!menuSelectableElement2 || orderedDropdownButtons.Count == 0)
		{
			return;
		}
		foreach (MenuButton orderedDropdownButton in orderedDropdownButtons)
		{
			Navigation navigation2 = orderedDropdownButton.menuSelectableElement.navigation;
			navigation2.selectOnUp = menuSelectableElement2;
			orderedDropdownButton.menuSelectableElement.navigation = navigation2;
		}
		ToggleDownNavigationUpdate();
	}

	private void ToggleDownNavigationUpdate()
	{
		MenuSelectableElement menuSelectableElement = (toggleButton ? toggleButton.menuSelectableElement : null);
		if ((bool)menuSelectableElement)
		{
			Selectable selectable = ((dropdownActive && orderedDropdownButtons.Count > 0) ? orderedDropdownButtons[0].menuSelectableElement : selectOnDownWhenClosed);
			if ((bool)selectable)
			{
				Navigation navigation = menuSelectableElement.navigation;
				navigation.selectOnDown = selectable;
				menuSelectableElement.navigation = navigation;
			}
		}
	}

	private void Update()
	{
		if (toggleButton.hovering != toggleButtonHovered)
		{
			toggleButtonHovered = toggleButton.hovering;
			if (toggleButtonHovered)
			{
				toggleSemiUI.SemiUISpringShakeY(5f, 2f, 0.25f);
			}
		}
		if (dropdownActive && (SemiFunc.InputMode() == InputModes.Gamepad || MenuManager.instance.isKeyboardNavigating) && MenuManager.instance.currentMenuPageIndex == MenuPageIndex.Cosmetics)
		{
			string _selectedMenuID = MenuManager.instance.lastHoverMenuID;
			if (!string.IsNullOrEmpty(_selectedMenuID) && toggleButton.MenuID != _selectedMenuID && !dropdownButtons.Any((MenuButton x) => (bool)x && x.MenuID == _selectedMenuID))
			{
				SetState(_state: false);
			}
		}
		if (toggleLerp < 1f)
		{
			if (dropdownActive)
			{
				toggleLerp += 1.5f * Time.deltaTime;
				toggleLerp = Mathf.Clamp01(toggleLerp);
				mainBgObj.transform.localScale = Vector2.LerpUnclamped(new Vector2(0.7f, 0.7f), new Vector2(1f, 1f), mainBgIntroCurve.Evaluate(toggleLerp));
				dropdownObj.transform.localPosition = Vector2.LerpUnclamped(new Vector2(dropdownObj.transform.localPosition.x, 20f), new Vector2(dropdownObj.transform.localPosition.x, -20f), dropdownIntroCurve.Evaluate(toggleLerp));
				dropdownObj.transform.localScale = Vector2.LerpUnclamped(new Vector2(dropdownObj.transform.localScale.x, dropdownScaleY), new Vector2(dropdownObj.transform.localScale.x, 1f), dropdownScaleIntroCurve.Evaluate(toggleLerp));
			}
			else
			{
				toggleLerp += 10f * Time.deltaTime;
				toggleLerp = Mathf.Clamp01(toggleLerp);
				mainBgObj.transform.localScale = Vector2.LerpUnclamped(new Vector2(1f, 1f), new Vector2(0.7f, 0.7f), mainBgOutroCurve.Evaluate(toggleLerp));
				dropdownObj.transform.localPosition = Vector2.LerpUnclamped(new Vector2(dropdownObj.transform.localPosition.x, -20f), new Vector2(dropdownObj.transform.localPosition.x, -15f), dropdownOutroCurve.Evaluate(toggleLerp));
				dropdownObj.transform.localScale = Vector2.LerpUnclamped(new Vector2(dropdownObj.transform.localScale.x, dropdownScaleY), new Vector2(dropdownObj.transform.localScale.x, 0f), dropdownScaleOutroCurve.Evaluate(toggleLerp));
				if (toggleLerp >= 1f)
				{
					dropdownObj.SetActive(value: false);
				}
			}
		}
		foreach (MenuButton dropdownButton in dropdownButtons)
		{
			if ((bool)dropdownButton)
			{
				if (dropdownButton.hovering && dropdownButton != hoveredDropdownButton)
				{
					hoveredDropdownButton = dropdownButton;
					dropdownButton.GetComponentInChildren<SemiUI>().SemiUISpringShakeY(5f, 2f, 0.25f);
				}
				else if (!dropdownButton.hovering && dropdownButton == hoveredDropdownButton)
				{
					hoveredDropdownButton = null;
				}
			}
		}
	}

	public void SetState(bool _state, bool _skipAnim = false)
	{
		if (dropdownActive == _state)
		{
			return;
		}
		dropdownActive = _state;
		dropdownScaleY = dropdownObj.transform.localScale.y;
		ToggleDownNavigationUpdate();
		if (!_skipAnim)
		{
			toggleLerp = 0f;
			if (_state)
			{
				soundIntro.Play(MenuManager.instance.soundPosition);
			}
			else
			{
				soundOutro.Play(MenuManager.instance.soundPosition);
			}
		}
		else
		{
			toggleLerp = 0.95f;
		}
		if (_state | _skipAnim)
		{
			dropdownObj.SetActive(_state);
		}
		if (_state && !_skipAnim && (SemiFunc.InputMode() == InputModes.Gamepad || MenuManager.instance.isKeyboardNavigating) && orderedDropdownButtons.Count > 0)
		{
			MenuSelectableElement menuSelectableElement = orderedDropdownButtons[0].menuSelectableElement;
			if ((bool)menuSelectableElement)
			{
				MenuManager.instance.lastHoverMenuID = menuSelectableElement.menuID;
			}
		}
	}
}
