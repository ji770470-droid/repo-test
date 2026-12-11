using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class MenuPagePopUpTextInput : MonoBehaviour
{
	public static MenuPagePopUpTextInput instance;

	internal MenuPage menuPage;

	internal UnityEvent<string> confirmEvent;

	internal UnityEvent cancelEvent;

	public TextMeshProUGUI bodyTextMesh;

	public MenuButton confirmButton;

	public MenuButton backButton;

	public MenuTextInput menuTextInput;

	internal bool richText = true;

	internal bool allowEmpty;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
		menuPage = GetComponent<MenuPage>();
	}

	private void Start()
	{
		bodyTextMesh.richText = richText;
		SetupButtonNavigation();
	}

	private void SetupButtonNavigation()
	{
		MenuSelectableElement menuSelectableElement = (menuTextInput ? menuTextInput.menuSelectableElement : null);
		MenuSelectableElement menuSelectableElement2 = (backButton ? backButton.menuSelectableElement : null);
		MenuSelectableElement menuSelectableElement3 = (confirmButton ? confirmButton.menuSelectableElement : null);
		if ((bool)menuSelectableElement && (bool)menuSelectableElement2 && (bool)menuSelectableElement3)
		{
			if (menuSelectableElement2.rectTransform.position.x > menuSelectableElement3.rectTransform.position.x)
			{
				MenuSelectableElement menuSelectableElement4 = menuSelectableElement3;
				MenuSelectableElement menuSelectableElement5 = menuSelectableElement2;
				menuSelectableElement2 = menuSelectableElement4;
				menuSelectableElement3 = menuSelectableElement5;
			}
			LinkExplicit(menuSelectableElement, null, menuSelectableElement3);
			LinkExplicit(menuSelectableElement2, menuSelectableElement, null, null, menuSelectableElement3);
			LinkExplicit(menuSelectableElement3, menuSelectableElement, null, menuSelectableElement2);
		}
	}

	private void LinkExplicit(Selectable selectable, Selectable up = null, Selectable down = null, Selectable left = null, Selectable right = null)
	{
		Navigation navigation = selectable.navigation;
		navigation.mode = Navigation.Mode.Explicit;
		if ((bool)up)
		{
			navigation.selectOnUp = up;
		}
		if ((bool)down)
		{
			navigation.selectOnDown = down;
		}
		if ((bool)left)
		{
			navigation.selectOnLeft = left;
		}
		if ((bool)right)
		{
			navigation.selectOnRight = right;
		}
		selectable.navigation = navigation;
	}

	private void Update()
	{
		if (SemiFunc.InputDown(InputKey.Back) && menuPage.isInteractable)
		{
			ButtonEventCancel();
		}
		if (menuPage.isInteractable && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) && (!MenuManager.instance.isKeyboardNavigating || MenuManager.instance.currentMenuID == menuTextInput.menuSelectableElement.menuID))
		{
			ButtonEventConfirm();
		}
		if (confirmButton.buttonText.text != confirmButton.buttonTextString)
		{
			confirmButton.buttonText.text = confirmButton.buttonTextString;
		}
	}

	private void OnDestroy()
	{
	}

	public void ButtonEventConfirm()
	{
		if (!allowEmpty && string.IsNullOrWhiteSpace(menuTextInput.textCurrent))
		{
			confirmButton.OnHovering();
			MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Deny, null, 1f, 1f);
			return;
		}
		string textCurrent = menuTextInput.textCurrent;
		MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Confirm, null, 1f, 1f);
		MenuManager.instance.PageReactivatePageUnderThisPage(menuPage);
		menuPage.PageStateSet(MenuPage.PageState.Closing);
		if (confirmEvent != null)
		{
			confirmEvent.Invoke(textCurrent);
		}
	}

	public void ButtonEventCancel()
	{
		MenuManager.instance.PageReactivatePageUnderThisPage(menuPage);
		menuPage.PageStateSet(MenuPage.PageState.Closing);
		if (cancelEvent != null)
		{
			cancelEvent.Invoke();
		}
	}
}
