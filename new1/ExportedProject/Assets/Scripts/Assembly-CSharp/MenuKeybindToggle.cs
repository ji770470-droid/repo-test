using UnityEngine;
using UnityEngine.UI;

public class MenuKeybindToggle : MonoBehaviour
{
	public InputKey inputKey;

	private MenuTwoOptions menuTwoOptions;

	private MenuPage parentPage;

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

	private void Awake()
	{
		menuTwoOptions = GetComponent<MenuTwoOptions>();
		parentPage = GetComponentInParent<MenuPage>();
	}

	private void Start()
	{
		SetupEntryNavigation();
	}

	public void ToggleRebind1()
	{
		InputManager.instance.InputToggleRebind(inputKey, toggle: true, TargetScheme);
	}

	public void ToggleRebind2()
	{
		InputManager.instance.InputToggleRebind(inputKey, toggle: false, TargetScheme);
	}

	public void FetchSetting()
	{
		menuTwoOptions = GetComponent<MenuTwoOptions>();
		menuTwoOptions.startSettingFetch = InputManager.instance.InputToggleGet(inputKey, TargetScheme);
	}

	private void SetupEntryNavigation()
	{
		if (!parentPage)
		{
			return;
		}
		MenuKeybind menuKeybind = null;
		MenuKeybind[] componentsInChildren = parentPage.GetComponentsInChildren<MenuKeybind>(includeInactive: true);
		foreach (MenuKeybind menuKeybind2 in componentsInChildren)
		{
			if (menuKeybind2.inputKey == inputKey)
			{
				menuKeybind = menuKeybind2;
				break;
			}
		}
		if (!menuKeybind)
		{
			return;
		}
		MenuSelectableElement menuSelectableElement = menuKeybind.GetComponent<MenuBigButton>()?.menuButton?.menuSelectableElement;
		if ((bool)menuSelectableElement)
		{
			MenuSelectableElement menuSelectableElement2 = menuTwoOptions.NearestOptionTo(menuSelectableElement.rectTransform.position);
			if ((bool)menuSelectableElement2)
			{
				LinkByPosition(menuSelectableElement, menuSelectableElement2);
			}
		}
	}

	private static void LinkByPosition(MenuSelectableElement from, MenuSelectableElement to)
	{
		Vector3 vector = to.rectTransform.position - from.rectTransform.position;
		bool num = Mathf.Abs(vector.x) >= Mathf.Abs(vector.y);
		Navigation navigation = from.navigation;
		Navigation navigation2 = to.navigation;
		if (num)
		{
			if (vector.x >= 0f)
			{
				navigation.selectOnRight = to;
				navigation2.selectOnLeft = from;
			}
			else
			{
				navigation.selectOnLeft = to;
				navigation2.selectOnRight = from;
			}
		}
		else if (vector.y >= 0f)
		{
			navigation.selectOnUp = to;
			navigation2.selectOnDown = from;
		}
		else
		{
			navigation.selectOnDown = to;
			navigation2.selectOnUp = from;
		}
		from.navigation = navigation;
		to.navigation = navigation2;
	}
}
