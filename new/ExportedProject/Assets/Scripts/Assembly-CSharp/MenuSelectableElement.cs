using UnityEngine;
using UnityEngine.UI;

public class MenuSelectableElement : Selectable
{
	internal RectTransform rectTransform;

	internal MenuPage parentPage;

	internal bool isInScrollBox;

	internal MenuScrollBox menuScrollBox;

	internal MenuElementCosmeticCategoryScroll categoryScroll;

	internal bool skipRegionSelectionRestore;

	internal string menuID { get; private set; }

	protected override void Awake()
	{
		base.Awake();
		menuID = SemiFunc.MenuGetSelectableID(base.gameObject);
		rectTransform = GetComponent<RectTransform>();
		parentPage = GetComponentInParent<MenuPage>();
		if ((bool)parentPage)
		{
			parentPage.selectableElements.Add(this);
			if (rectTransform.localPosition.y < parentPage.bottomElementYPos)
			{
				parentPage.bottomElementYPos = rectTransform.localPosition.y;
			}
		}
		isInScrollBox = false;
		MenuScrollBox componentInParent = GetComponentInParent<MenuScrollBox>();
		if ((bool)componentInParent)
		{
			isInScrollBox = true;
			menuScrollBox = componentInParent;
			return;
		}
		MenuElementCosmeticCategoryScroll componentInParent2 = GetComponentInParent<MenuElementCosmeticCategoryScroll>();
		if ((bool)componentInParent2)
		{
			isInScrollBox = true;
			categoryScroll = componentInParent2;
		}
	}

	internal bool IsNavigable()
	{
		if (IsInteractable())
		{
			return base.navigation.mode != Navigation.Mode.None;
		}
		return false;
	}

	protected override void OnEnable()
	{
		base.OnEnable();
		MenuManager.instance?.RegisterSelectableElement(this);
	}

	protected override void OnDisable()
	{
		base.OnDisable();
		MenuManager.instance?.UnregisterSelectableElement(this);
	}
}
