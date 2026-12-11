using UnityEngine;

public class MenuPageSettings : MonoBehaviour
{
	public static MenuPageSettings instance;

	internal MenuPage menuPage;

	internal MenuSelectableElement selectedTab;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Start()
	{
		instance = this;
		menuPage = GetComponent<MenuPage>();
	}

	private void Update()
	{
		if (SemiFunc.InputDown(InputKey.Back) && this.menuPage.isInteractable && InputManager.instance.rebindingOperation == null)
		{
			MenuPage menuPage = SubPageGet();
			if ((bool)menuPage && ((SemiFunc.InputMode() == InputModes.MouseAndKeyboard && !MenuManager.instance.isKeyboardNavigating) || SubPageHasSelection(menuPage)))
			{
				SubPageClose();
			}
			else
			{
				ButtonEventBack();
			}
		}
	}

	private MenuPage SubPageGet()
	{
		foreach (MenuPage item in MenuManager.instance.addedPagesOnTop)
		{
			if ((bool)item && !(item.parentPage != menuPage) && item.currentPageState != MenuPage.PageState.Closing)
			{
				return item;
			}
		}
		return null;
	}

	private bool SubPageHasSelection(MenuPage _subPage)
	{
		foreach (MenuSelectableElement selectableElement in _subPage.selectableElements)
		{
			if ((bool)selectableElement && selectableElement.menuID == MenuManager.instance.lastHoverMenuID)
			{
				return true;
			}
		}
		return false;
	}

	private void SubPageClose()
	{
		MenuManager.instance.PageCloseAllAddedOnTop();
		if ((bool)selectedTab)
		{
			MenuManager.instance.lastHoverMenuID = selectedTab.menuID;
		}
	}

	private void SelectedTabSet()
	{
		selectedTab = null;
		if (!menuPage)
		{
			return;
		}
		MenuButton[] componentsInChildren = menuPage.GetComponentsInChildren<MenuButton>();
		foreach (MenuButton menuButton in componentsInChildren)
		{
			if (!(menuButton.MenuID != MenuManager.instance.currentMenuID) && (bool)menuButton.menuSelectableElement)
			{
				selectedTab = menuButton.menuSelectableElement;
				break;
			}
		}
	}

	public void ButtonEventGameplay()
	{
		SelectedTabSet();
		MenuManager.instance.PageCloseAllAddedOnTop();
		MenuManager.instance.PageAddOnTop(MenuPageIndex.SettingsGameplay);
	}

	public void ButtonEventGraphics()
	{
		SelectedTabSet();
		MenuManager.instance.PageCloseAllAddedOnTop();
		MenuManager.instance.PageAddOnTop(MenuPageIndex.SettingsGraphics);
	}

	public void ButtonEventAudio()
	{
		SelectedTabSet();
		MenuManager.instance.PageCloseAllAddedOnTop();
		MenuManager.instance.PageAddOnTop(MenuPageIndex.SettingsAudio);
	}

	public void ButtonEventControls()
	{
		SelectedTabSet();
		MenuManager.instance.PageCloseAllAddedOnTop();
		MenuManager.instance.PageAddOnTop(MenuPageIndex.SettingsControls);
	}

	public void ButtonEventGamepad()
	{
		SelectedTabSet();
		MenuManager.instance.PageCloseAllAddedOnTop();
		MenuManager.instance.PageAddOnTop(MenuPageIndex.SettingsGamepad);
	}

	public void ButtonEventLanguage()
	{
		SelectedTabSet();
		MenuManager.instance.PageCloseAllAddedOnTop();
		MenuManager.instance.PageAddOnTop(MenuPageIndex.SettingsLanguage);
	}

	public void ButtonEventBack()
	{
		if (SemiFunc.IsMainMenu())
		{
			MenuManager.instance.PageCloseAllExcept(MenuPageIndex.Main);
			MenuManager.instance.PageSetCurrent(MenuPageIndex.Main, MenuPageMain.instance.menuPage);
			MenuManager.instance.PageSelectButtonByEvent(MenuPageMain.instance.menuPage, "ButtonEventSettings");
		}
		else if (SemiFunc.RunIsLobbyMenu())
		{
			MenuManager.instance.PageCloseAllExcept(MenuPageIndex.Lobby);
			MenuManager.instance.PageSetCurrent(MenuPageIndex.Lobby, MenuPageLobby.instance.menuPage);
		}
		else
		{
			MenuManager.instance.PageCloseAll();
			MenuPage menuPage = MenuManager.instance.PageOpen(MenuPageIndex.Escape);
			MenuManager.instance.PageSelectButtonByEvent(menuPage, "ButtonEventSettings");
		}
	}
}
