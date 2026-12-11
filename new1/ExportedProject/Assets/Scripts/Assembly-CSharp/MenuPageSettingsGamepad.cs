using System.Collections;
using Platforms;
using UnityEngine;

public class MenuPageSettingsGamepad : MonoBehaviour
{
	private MenuPage menuPage;

	public GameObject debugKeybindsObj;

	private void Awake()
	{
		if (!SemiFunc.DebugTester() && (!PlatformManager.instance || !PlatformManager.instance.developerFlags.debug_console))
		{
			debugKeybindsObj.SetActive(value: false);
		}
	}

	private void Start()
	{
		menuPage = GetComponent<MenuPage>();
		StartCoroutine(WireNavigationWhenSettled());
	}

	private IEnumerator WireNavigationWhenSettled()
	{
		yield return new WaitUntil(() => menuPage.currentPageState == MenuPage.PageState.Active);
		if (!debugKeybindsObj.activeSelf)
		{
			MenuScrollBox componentInChildren = GetComponentInChildren<MenuScrollBox>();
			if ((bool)componentInChildren)
			{
				componentInChildren.RecalculateScrollHeight(includeInactive: false);
			}
		}
		menuPage.WireVerticalNavigation();
		MenuPage.WireColumnCrossNavigation(MenuPageSettings.instance ? MenuPageSettings.instance.menuPage : null, menuPage, MenuPageSettings.instance ? MenuPageSettings.instance.selectedTab : null);
		menuPage.FocusFirstSelectableForGamepad();
	}

	public void ResetControls()
	{
		InputManager.instance.ResetGamepadToDefault();
		MenuManager.instance.PageCloseAllAddedOnTop();
		MenuManager.instance.PageAddOnTop(MenuPageIndex.SettingsGamepad);
	}

	public void SaveControls()
	{
		InputManager.instance.SaveCurrentKeyBindings("CurrentKeyBindings.es3");
	}

	public void OnPageEnd()
	{
		SaveControls();
		InputGlyphs.NotifyGlyphsChanged();
	}
}
