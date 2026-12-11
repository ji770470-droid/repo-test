using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class MenuPage : MonoBehaviour
{
	public enum PageState
	{
		Opening = 0,
		Active = 1,
		Closing = 2,
		Inactive = 3,
		Activating = 4,
		Closed = 5
	}

	public string menuHeaderName;

	public MenuPageIndex menuPageIndex;

	private Vector2 originalPosition;

	internal RectTransform rectTransform;

	private Vector2 animateAwayPosition = new Vector2(0f, 0f);

	private Vector2 targetPosition;

	internal float bottomElementYPos;

	internal List<MenuSelectableElement> selectableElements = new List<MenuSelectableElement>();

	public TextMeshProUGUI menuHeader;

	internal bool pageIsOnTopOfOtherPage;

	internal MenuPage pageUnderThisPage;

	internal string menuIDBeforeInactive;

	internal bool pageActive;

	private float pageActiveTimer;

	internal bool popUpAnimation;

	internal MenuSelectionBox selectionBox;

	private float stateTimer;

	internal bool addedPageOnTop;

	internal MenuPage parentPage;

	public bool disableIntroAnimation;

	public bool disableOutroAnimation;

	public bool disableIntroEffect;

	public bool disableOutroEffect;

	internal List<MenuSettingElement> settingElements = new List<MenuSettingElement>();

	internal int currentActiveSettingElement = -1;

	private float activeSettingElementTimer;

	public UnityEvent onPageEnd;

	internal int scrollBoxes;

	internal PlayerAvatarMenu playerAvatarMenu;

	internal int interactionPriority;

	private CanvasGroup interactionGroup;

	internal bool interactionBlocked;

	private bool stateStart = true;

	internal PageState currentPageState;

	internal bool isInteractable { get; private set; } = true;

	internal void SetInteractable(bool _interactable)
	{
		isInteractable = _interactable;
		if ((bool)interactionGroup)
		{
			interactionGroup.blocksRaycasts = _interactable;
			interactionGroup.interactable = _interactable;
		}
	}

	private void Awake()
	{
		selectionBox = GetComponentInChildren<MenuSelectionBox>();
		rectTransform = GetComponent<RectTransform>();
		interactionGroup = GetComponent<CanvasGroup>();
		if (!interactionGroup)
		{
			interactionGroup = base.gameObject.AddComponent<CanvasGroup>();
		}
	}

	private void Start()
	{
		originalPosition = rectTransform.localPosition;
		animateAwayPosition = new Vector2(originalPosition.x, originalPosition.y - rectTransform.rect.height);
		rectTransform.localPosition = new Vector2(originalPosition.x, originalPosition.y + rectTransform.rect.height);
		MenuManager.instance.PageAdd(this);
		StartCoroutine(LateStart());
	}

	private IEnumerator LateStart()
	{
		yield return null;
		if (!parentPage)
		{
			parentPage = this;
		}
	}

	private void Update()
	{
		if (pageActiveTimer <= 0f)
		{
			pageActive = false;
		}
		if (pageActiveTimer > 0f)
		{
			pageActive = true;
			pageActiveTimer -= Time.deltaTime;
		}
		switch (currentPageState)
		{
		case PageState.Opening:
			StateOpening();
			stateStart = false;
			break;
		case PageState.Active:
			StateActive();
			stateStart = false;
			break;
		case PageState.Closing:
			StateClosing();
			stateStart = false;
			break;
		case PageState.Inactive:
			StateInactive();
			stateStart = false;
			break;
		case PageState.Activating:
			StateActivating();
			stateStart = false;
			break;
		}
		if (activeSettingElementTimer > 0f)
		{
			activeSettingElementTimer -= Time.deltaTime;
			if (activeSettingElementTimer <= 0f)
			{
				currentActiveSettingElement = -1;
			}
		}
	}

	private void OnEnable()
	{
		ResetPage();
	}

	public void ResetPage()
	{
		if ((bool)rectTransform)
		{
			rectTransform.localPosition = new Vector2(originalPosition.x, originalPosition.y + rectTransform.rect.height);
		}
	}

	public void PageStateSet(PageState pageState)
	{
		if (pageState == PageState.Inactive && currentPageState != PageState.Inactive && (bool)MenuManager.instance)
		{
			menuIDBeforeInactive = MenuManager.instance.lastHoverMenuID;
		}
		stateTimer = 0f;
		currentPageState = pageState;
		stateStart = true;
	}

	private void StateOpening()
	{
		if (stateStart)
		{
			if (!disableIntroEffect)
			{
				if (!popUpAnimation)
				{
					MenuManager.instance.MenuEffectPageIntro();
				}
				else
				{
					MenuManager.instance.MenuEffectPopUpOpen();
				}
			}
			LockAndHide();
		}
		if (!addedPageOnTop)
		{
			MenuSelectionBox.instance.firstSelection = true;
		}
		if (Vector2.Distance(rectTransform.localPosition, originalPosition) < 0.8f)
		{
			PageStateSet(PageState.Active);
		}
		if (!disableIntroAnimation)
		{
			float deltaTime = Time.deltaTime;
			rectTransform.localPosition = Vector2.Lerp(rectTransform.localPosition, originalPosition, 40f * deltaTime);
		}
		LockAndHide();
	}

	private void StateActive()
	{
		if (stateStart && !disableIntroAnimation)
		{
			rectTransform.localPosition = originalPosition;
		}
		if (!disableIntroAnimation)
		{
			rectTransform.localPosition = originalPosition;
		}
		PageAddedOnTopLogic();
		MenuSelectionBox instance = MenuSelectionBox.instance;
		if (!instance || instance != selectionBox)
		{
			selectionBox.Reinstate();
		}
		LockAndHide();
		if (MenuManager.instance.currentMenuPageIndex != menuPageIndex)
		{
			PageStateSet(PageState.Inactive);
		}
		pageActive = true;
		pageActiveTimer = 0.1f;
	}

	public bool SettingElementActiveCheckFree(int index)
	{
		if (currentActiveSettingElement != -1)
		{
			return currentActiveSettingElement == index;
		}
		return true;
	}

	private void StateClosing()
	{
		LockAndHide();
		if (stateStart)
		{
			if (!disableOutroEffect)
			{
				if (!popUpAnimation)
				{
					MenuManager.instance.MenuEffectPageOutro();
				}
				else
				{
					MenuManager.instance.MenuEffectPopUpClose();
				}
			}
			if (MenuManager.instance.currentMenuPage == this)
			{
				MenuManager.instance.currentMenuPage = null;
				MenuManager.instance.PageRemove(this);
			}
		}
		if (Vector2.Distance(rectTransform.localPosition, animateAwayPosition) < 0.8f)
		{
			onPageEnd.Invoke();
			MenuManager.instance.PageRemove(this);
			Object.Destroy(base.gameObject);
		}
		float deltaTime = Time.deltaTime;
		rectTransform.localPosition = Vector2.Lerp(rectTransform.localPosition, animateAwayPosition, 40f * deltaTime);
	}

	private void StateInactive()
	{
		_ = stateStart;
		if (MenuManager.instance.currentMenuPageIndex == menuPageIndex)
		{
			PageStateSet(PageState.Active);
		}
	}

	private void PageAddedOnTopLogic()
	{
		if (currentPageState == PageState.Opening || currentPageState == PageState.Closing || !addedPageOnTop)
		{
			return;
		}
		if ((bool)parentPage)
		{
			if (currentPageState != parentPage.currentPageState)
			{
				PageStateSet(parentPage.currentPageState);
			}
		}
		else if (currentPageState != PageState.Closing)
		{
			PageStateSet(PageState.Closing);
		}
	}

	private void StateActivating()
	{
		_ = stateStart;
		if (stateTimer > 0.1f)
		{
			PageStateSet(PageState.Active);
		}
		stateTimer += Time.deltaTime;
	}

	public void SettingElementActiveSet(int index)
	{
		if (currentActiveSettingElement == -1)
		{
			currentActiveSettingElement = index;
		}
		activeSettingElementTimer = 0.1f;
	}

	public void FocusFirstSelectableForGamepad()
	{
		if (!MenuManager.instance || (SemiFunc.InputMode() != InputModes.Gamepad && !MenuManager.instance.isKeyboardNavigating))
		{
			return;
		}
		MenuScrollBox componentInChildren = GetComponentInChildren<MenuScrollBox>();
		MenuSelectableElement menuSelectableElement = (componentInChildren ? componentInChildren.GetTopmostVisibleSelectable() : null);
		if (menuSelectableElement == null)
		{
			foreach (MenuSelectableElement selectableElement in selectableElements)
			{
				if ((bool)selectableElement && selectableElement.IsInteractable() && (menuSelectableElement == null || selectableElement.rectTransform.position.y > menuSelectableElement.rectTransform.position.y))
				{
					menuSelectableElement = selectableElement;
				}
			}
		}
		if (menuSelectableElement != null)
		{
			MenuManager.instance.lastHoverMenuID = menuSelectableElement.menuID;
		}
	}

	public void WireVerticalNavigation(float rowEpsilon = 2f)
	{
		List<List<MenuSelectableElement>> list = new List<List<MenuSelectableElement>>();
		foreach (MenuSelectableElement selectableElement in selectableElements)
		{
			if ((bool)selectableElement && selectableElement.IsInteractable())
			{
				float y = selectableElement.rectTransform.position.y;
				List<MenuSelectableElement> list2 = list.Find((List<MenuSelectableElement> r) => Mathf.Abs(r[0].rectTransform.position.y - y) <= rowEpsilon);
				if (list2 == null)
				{
					list2 = new List<MenuSelectableElement>();
					list.Add(list2);
				}
				list2.Add(selectableElement);
			}
		}
		if (list.Count < 1)
		{
			return;
		}
		list.Sort((List<MenuSelectableElement> list7, List<MenuSelectableElement> list6) => list6[0].rectTransform.position.y.CompareTo(list7[0].rectTransform.position.y));
		for (int num = 0; num < list.Count; num++)
		{
			List<MenuSelectableElement> list3 = list[num];
			List<MenuSelectableElement> list4 = ((num > 0) ? list[num - 1] : null);
			List<MenuSelectableElement> list5 = ((num < list.Count - 1) ? list[num + 1] : null);
			foreach (MenuSelectableElement item in list3)
			{
				Navigation navigation = item.navigation;
				if (list4 != null)
				{
					navigation.selectOnUp = ClosestByX(list4, item);
				}
				navigation.selectOnDown = ((list5 != null) ? ClosestByX(list5, item) : item);
				item.navigation = navigation;
			}
		}
	}

	public static void WireColumnCrossNavigation(MenuPage leftPage, MenuPage rightPage, MenuSelectableElement rightToLeftTarget = null)
	{
		if (!leftPage || !rightPage || leftPage.selectableElements.Count == 0 || rightPage.selectableElements.Count == 0)
		{
			return;
		}
		foreach (MenuSelectableElement selectableElement in leftPage.selectableElements)
		{
			if ((bool)selectableElement && selectableElement.IsInteractable())
			{
				MenuSelectableElement menuSelectableElement = ClosestByY(rightPage.selectableElements, selectableElement);
				if ((bool)menuSelectableElement)
				{
					Navigation navigation = selectableElement.navigation;
					navigation.selectOnRight = menuSelectableElement;
					selectableElement.navigation = navigation;
				}
			}
		}
		foreach (MenuSelectableElement selectableElement2 in rightPage.selectableElements)
		{
			if ((bool)selectableElement2 && selectableElement2.IsInteractable() && (!(selectableElement2.navigation.selectOnLeft is MenuSelectableElement item) || !rightPage.selectableElements.Contains(item)))
			{
				MenuSelectableElement menuSelectableElement2 = (((bool)rightToLeftTarget && rightToLeftTarget.IsInteractable()) ? rightToLeftTarget : ClosestByY(leftPage.selectableElements, selectableElement2));
				if ((bool)menuSelectableElement2)
				{
					Navigation navigation2 = selectableElement2.navigation;
					navigation2.selectOnLeft = menuSelectableElement2;
					selectableElement2.navigation = navigation2;
				}
			}
		}
	}

	private static MenuSelectableElement ClosestByX(List<MenuSelectableElement> row, MenuSelectableElement reference)
	{
		MenuSelectableElement result = null;
		float num = float.MaxValue;
		foreach (MenuSelectableElement item in row)
		{
			if ((bool)item && item.IsInteractable())
			{
				float num2 = Mathf.Abs(item.rectTransform.position.x - reference.rectTransform.position.x);
				if (num2 < num)
				{
					num = num2;
					result = item;
				}
			}
		}
		return result;
	}

	private static MenuSelectableElement ClosestByY(List<MenuSelectableElement> candidates, MenuSelectableElement reference)
	{
		MenuSelectableElement result = null;
		float num = float.MaxValue;
		foreach (MenuSelectableElement candidate in candidates)
		{
			if ((bool)candidate && candidate.IsInteractable())
			{
				float num2 = Mathf.Abs(candidate.rectTransform.position.y - reference.rectTransform.position.y);
				if (num2 < num)
				{
					num = num2;
					result = candidate;
				}
			}
		}
		return result;
	}

	private void LockAndHide()
	{
		SemiFunc.UIHideAim();
		SemiFunc.UIHideEnergy();
		SemiFunc.UIHideGoal();
		SemiFunc.UIHideHealth();
		SemiFunc.UIHideOvercharge();
		SemiFunc.UIHideInventory();
		SemiFunc.UIHideHaul();
		SemiFunc.UIHideCurrency();
		SemiFunc.UIHideShopCost();
		SemiFunc.UIHideTumble();
		SemiFunc.UIHideWorldSpace();
		SemiFunc.UIHideValuableDiscover();
		SemiFunc.CameraOverrideStopAim();
	}
}
