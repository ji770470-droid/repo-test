using System.Collections;
using Platforms;
using UnityEngine;

public class MenuPageSettingsControls : MonoBehaviour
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
		InputManager.instance.ResetKeyboardMouseToDefault();
		MenuManager.instance.PageCloseAllAddedOnTop();
		MenuManager.instance.PageAddOnTop(MenuPageIndex.SettingsControls);
	}

	public void SaveControls()
	{
		InputManager.instance.SaveCurrentKeyBindings("CurrentKeyBindings.es3");
		DataDirector.instance.SaveSettings();
	}

	public void OnPageEnd()
	{
		SaveControls();
		InputGlyphs.NotifyGlyphsChanged();
	}
}
