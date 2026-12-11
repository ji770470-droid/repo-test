using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MenuPageCosmetics : MonoBehaviour
{
	public enum CosmeticPageTab
	{
		Cosmetics = 0,
		Presets = 1
	}

	public CosmeticPageTab selectedTab;

	public MenuScrollBox menuScrollBox;

	internal bool scrollGradientTopHidden;

	public CanvasGroup scrollGradientTopCanvasGroup;

	public GameObject scrollGradientBottom;

	internal MenuPage menuPage;

	internal CosmeticCategoryAsset selectedCategory;

	internal SemiFunc.CosmeticType selectedSubCategory;

	public Transform categoriesTransform;

	public MenuElementCosmeticCategoryScroll categoriesHolder;

	public GameObject categoryButtonPrefab;

	public Transform sectionRootTransform;

	public GameObject sectionPrefab;

	internal List<MenuElementCosmeticSection> sections = new List<MenuElementCosmeticSection>();

	private bool avatarControlsHidden;

	public CanvasGroup topButtonsCanvasGroup;

	public MenuElementCosmeticButtonPopup colorPopup;

	public MenuElementCosmeticButtonPopup randomizePopup;

	public MenuElementCosmeticButtonPopup resetPopup;

	public CanvasGroup confirmButtonCanvasGroup;

	private MenuSelectableElement resetButtonSelectable;

	private MenuSelectableElement confirmButtonSelectable;

	internal float cosmeticHoverCooldown;

	internal bool subCategoriesReady;

	internal bool subCategoriesScrolling;

	private bool subCategoryScrollPending;

	internal MenuElementCosmeticButton hoveredCosmeticButton;

	internal MenuElementCosmeticButton pendingHoveredCosmeticButton;

	public GameObject sectionButtonPrefab;

	public MenuElementCosmeticSection stickyHeader;

	public Transform subCategoriesTransform;

	public MenuElementCosmeticCategoryScroll subCategoriesHolder;

	internal MenuElementCosmeticPreset hoveredPresetButton;

	internal MenuElementCosmeticPreset pendingHoveredPresetButton;

	public GameObject presetButtonPrefab;

	private Vector2 scrollerRestingPosition;

	private float scrollerLerp = 1f;

	public AnimationCurve scrollerAnimationCurve;

	public RectTransform topDivider;

	private float topDividerLerp = 1f;

	private Vector2 topDividerRestingPositionCurrent;

	private Vector2 topDividerRestingPositionEndNew;

	private Vector2 topDividerRestingPositionStart;

	private Vector2 topDividerRestingPositionEnd;

	public AnimationCurve topDividerAnimationCurve;

	internal bool shouldSave;

	private Coroutine animateSubCategoriesCoroutine;

	private Coroutine recalculateScrollHeightAfterFrameCoroutine;

	private Coroutine selectSectionEntryCoroutine;

	private void Awake()
	{
		menuPage = GetComponent<MenuPage>();
	}

	private void Start()
	{
		menuScrollBox.restoreSelectionOnEnter = true;
		scrollerRestingPosition = menuScrollBox.scroller.anchoredPosition;
		topDividerRestingPositionEnd = topDivider.anchoredPosition;
		topDividerRestingPositionEndNew = topDivider.anchoredPosition;
		topDividerRestingPositionStart = topDivider.anchoredPosition;
		topDividerRestingPositionCurrent = topDivider.anchoredPosition;
		if (DataDirector.instance.SettingValueFetch(DataDirector.Setting.PopupCosmeticsColorAll) > 0)
		{
			colorPopup.dropdownButtons[0].menuButtonPopUp.disabled = true;
		}
		if (DataDirector.instance.SettingValueFetch(DataDirector.Setting.PopupCosmeticsColorBody) > 0)
		{
			colorPopup.dropdownButtons[1].menuButtonPopUp.disabled = true;
		}
		if (DataDirector.instance.SettingValueFetch(DataDirector.Setting.PopupCosmeticsColorCosmetics) > 0)
		{
			colorPopup.dropdownButtons[2].menuButtonPopUp.disabled = true;
		}
		if (DataDirector.instance.SettingValueFetch(DataDirector.Setting.PopupCosmeticsRandomizeAll) > 0)
		{
			randomizePopup.dropdownButtons[0].menuButtonPopUp.disabled = true;
		}
		if (DataDirector.instance.SettingValueFetch(DataDirector.Setting.PopupCosmeticsRandomizeBody) > 0)
		{
			randomizePopup.dropdownButtons[1].menuButtonPopUp.disabled = true;
		}
		if (DataDirector.instance.SettingValueFetch(DataDirector.Setting.PopupCosmeticsRandomizeCosmetics) > 0)
		{
			randomizePopup.dropdownButtons[2].menuButtonPopUp.disabled = true;
		}
		if (DataDirector.instance.SettingValueFetch(DataDirector.Setting.PopupCosmeticsResetAll) > 0)
		{
			resetPopup.dropdownButtons[0].menuButtonPopUp.disabled = true;
		}
		if (DataDirector.instance.SettingValueFetch(DataDirector.Setting.PopupCosmeticsResetBody) > 0)
		{
			resetPopup.dropdownButtons[1].menuButtonPopUp.disabled = true;
		}
		if (DataDirector.instance.SettingValueFetch(DataDirector.Setting.PopupCosmeticsResetCosmetics) > 0)
		{
			resetPopup.dropdownButtons[2].menuButtonPopUp.disabled = true;
		}
		colorPopup.SetState(_state: false, _skipAnim: true);
		randomizePopup.SetState(_state: false, _skipAnim: true);
		resetPopup.SetState(_state: false, _skipAnim: true);
		List<SemiFunc.CosmeticType> _unlockedTypes = (from cosmeticAsset in MetaManager.instance.cosmeticAssets
			where cosmeticAsset
			select cosmeticAsset.type).Distinct().ToList();
		if ((bool)menuPage && (bool)menuPage.playerAvatarMenu)
		{
			foreach (PlayerMaterial playerMaterial in menuPage.playerAvatarMenu.playerCosmetics.playerMaterials)
			{
				if ((bool)playerMaterial && playerMaterial.tintable && !_unlockedTypes.Contains(playerMaterial.cosmeticType))
				{
					_unlockedTypes.Add(playerMaterial.cosmeticType);
					break;
				}
			}
		}
		foreach (CosmeticCategoryAsset cosmeticCategoryAsset in MetaManager.instance.CosmeticCategoryAssets)
		{
			if (cosmeticCategoryAsset.typeList.Any((SemiFunc.CosmeticType t) => _unlockedTypes.Contains(t)))
			{
				if (!selectedCategory)
				{
					selectedCategory = cosmeticCategoryAsset;
				}
				GameObject obj = Object.Instantiate(categoryButtonPrefab, categoriesTransform);
				obj.GetComponent<MenuElementButtonCosmeticCategory>().category = cosmeticCategoryAsset;
				TextMeshProUGUI componentInChildren = obj.GetComponentInChildren<TextMeshProUGUI>();
				componentInChildren.fontSize = 20f;
				componentInChildren.text = cosmeticCategoryAsset.localizedName?.GetLocalizedString() ?? cosmeticCategoryAsset.categoryName;
				if (!cosmeticCategoryAsset.localizedName)
				{
					Debug.LogError("Cosmetic category localized name not found for: " + cosmeticCategoryAsset.name);
				}
			}
		}
		categoriesHolder.UpdateButtons();
		resetButtonSelectable = (((bool)resetPopup && (bool)resetPopup.toggleButton) ? resetPopup.toggleButton.menuSelectableElement : null);
		confirmButtonSelectable = FindConfirmButtonSelectable();
		if ((bool)confirmButtonSelectable)
		{
			confirmButtonSelectable.skipRegionSelectionRestore = true;
		}
		MenuElementButtonCosmeticCategory menuElementButtonCosmeticCategory = categoriesTransform.GetComponentsInChildren<MenuElementButtonCosmeticCategory>(includeInactive: true).FirstOrDefault((MenuElementButtonCosmeticCategory menuElementButtonCosmeticCategory2) => menuElementButtonCosmeticCategory2.buttonType == MenuElementButtonCosmeticCategory.ButtonType.Presets);
		if ((bool)menuElementButtonCosmeticCategory && (bool)resetButtonSelectable)
		{
			MenuSelectableElement menuSelectableElement = menuElementButtonCosmeticCategory.GetComponent<MenuButton>().menuSelectableElement;
			if ((bool)menuSelectableElement)
			{
				Navigation navigation = resetButtonSelectable.navigation;
				navigation.selectOnRight = menuSelectableElement;
				resetButtonSelectable.navigation = navigation;
			}
		}
		RowNavigationLink((from menuElementButtonCosmeticCategory2 in categoriesTransform.GetComponentsInChildren<MenuElementButtonCosmeticCategory>(includeInactive: true)
			select menuElementButtonCosmeticCategory2.GetComponent<MenuButton>() into menuButton
			where (bool)menuButton && (bool)menuButton.menuSelectableElement
			select menuButton.menuSelectableElement).ToList(), resetButtonSelectable);
		List<MenuSelectableElement> list = (from p in new MenuElementCosmeticButtonPopup[3] { colorPopup, randomizePopup, resetPopup }
			where (bool)p && (bool)p.toggleButton && (bool)p.toggleButton.menuSelectableElement
			select p.toggleButton.menuSelectableElement into s
			orderby s.rectTransform.position.x
			select s).ToList();
		for (int num = 0; num < list.Count; num++)
		{
			Navigation navigation2 = list[num].navigation;
			if (num > 0)
			{
				navigation2.selectOnLeft = list[num - 1];
			}
			if (num < list.Count - 1)
			{
				navigation2.selectOnRight = list[num + 1];
			}
			list[num].navigation = navigation2;
		}
		if ((bool)confirmButtonSelectable)
		{
			MenuElementCosmeticButtonPopup[] array = new MenuElementCosmeticButtonPopup[3] { colorPopup, randomizePopup, resetPopup };
			foreach (MenuElementCosmeticButtonPopup menuElementCosmeticButtonPopup in array)
			{
				if ((bool)menuElementCosmeticButtonPopup && (bool)menuElementCosmeticButtonPopup.toggleButton)
				{
					menuElementCosmeticButtonPopup.selectOnDownWhenClosed = confirmButtonSelectable;
					MenuSelectableElement menuSelectableElement2 = menuElementCosmeticButtonPopup.toggleButton.menuSelectableElement;
					if ((bool)menuSelectableElement2)
					{
						Navigation navigation3 = menuSelectableElement2.navigation;
						navigation3.selectOnDown = confirmButtonSelectable;
						menuSelectableElement2.navigation = navigation3;
					}
				}
			}
			if ((bool)randomizePopup && (bool)randomizePopup.toggleButton && (bool)randomizePopup.toggleButton.menuSelectableElement)
			{
				Navigation navigation4 = confirmButtonSelectable.navigation;
				navigation4.selectOnUp = randomizePopup.toggleButton.menuSelectableElement;
				confirmButtonSelectable.navigation = navigation4;
			}
		}
		RefreshScrollContent();
	}

	private void Update()
	{
		if (cosmeticHoverCooldown > 0f)
		{
			cosmeticHoverCooldown -= Time.deltaTime;
		}
		if ((bool)menuPage && (bool)menuPage.playerAvatarMenu)
		{
			if ((bool)menuPage.playerAvatarMenu.playerExpression && (selectedSubCategory == SemiFunc.CosmeticType.EyeLidLeftMesh || selectedSubCategory == SemiFunc.CosmeticType.EyeLidRightMesh || ((bool)hoveredCosmeticButton && (hoveredCosmeticButton.cosmeticSection.subCategory == SemiFunc.CosmeticType.EyeLidLeftMesh || hoveredCosmeticButton.cosmeticSection.subCategory == SemiFunc.CosmeticType.EyeLidRightMesh))))
			{
				menuPage.playerAvatarMenu.playerExpression.OverrideExpressionSet(3, 100f);
			}
			if ((bool)menuPage.playerAvatarMenu.playerVisuals && randomizePopup.dropdownActive)
			{
				menuPage.playerAvatarMenu.playerVisuals.playerEyes.OverrideDisableMenuLookAt();
			}
		}
		topButtonsCanvasGroup.alpha = Mathf.Lerp(topButtonsCanvasGroup.alpha, avatarControlsHidden ? 0f : 1f, Time.deltaTime * 15f);
		confirmButtonCanvasGroup.alpha = Mathf.Lerp(confirmButtonCanvasGroup.alpha, avatarControlsHidden ? 0f : 1f, Time.deltaTime * 15f);
		scrollGradientTopCanvasGroup.alpha = Mathf.Lerp(scrollGradientTopCanvasGroup.alpha, scrollGradientTopHidden ? 0f : 1f, Time.deltaTime * 8f);
		if (MenuManager.instance.currentMenuPageIndex == MenuPageIndex.Cosmetics)
		{
			if (!colorPopup.toggleButton.hovering && !randomizePopup.toggleButton.hovering && !resetPopup.toggleButton.hovering && !colorPopup.dropdownButtons.Any((MenuButton x) => x.hovering) && !randomizePopup.dropdownButtons.Any((MenuButton x) => x.hovering) && !resetPopup.dropdownButtons.Any((MenuButton x) => x.hovering) && SemiFunc.InputUIClick())
			{
				colorPopup.SetState(_state: false);
				randomizePopup.SetState(_state: false);
				resetPopup.SetState(_state: false);
			}
			if (SemiFunc.InputDown(InputKey.Back))
			{
				ConfirmButton();
			}
			if (SemiFunc.InputDown(InputKey.UITabLeft))
			{
				CycleTab(-1);
			}
			if (SemiFunc.InputDown(InputKey.UITabRight))
			{
				CycleTab(1);
			}
		}
	}

	private void LateUpdate()
	{
		MenuElementCosmeticButton menuElementCosmeticButton = hoveredCosmeticButton;
		hoveredCosmeticButton = pendingHoveredCosmeticButton;
		pendingHoveredCosmeticButton = null;
		MenuElementCosmeticPreset menuElementCosmeticPreset = hoveredPresetButton;
		hoveredPresetButton = pendingHoveredPresetButton;
		pendingHoveredPresetButton = null;
		if (((bool)menuElementCosmeticButton && !hoveredCosmeticButton) || ((bool)menuElementCosmeticPreset && !hoveredPresetButton))
		{
			MetaManager.instance.CosmeticPreviewSet(_state: false);
			MetaManager.instance.CosmeticPlayerUpdateLocal(_synced: false);
			if (MenuManager.instance.currentMenuPageIndex == MenuPageIndex.Cosmetics)
			{
				SetGrabberActive(selectedTab == CosmeticPageTab.Cosmetics && selectedSubCategory == SemiFunc.CosmeticType.GrabberMesh);
			}
		}
		if (scrollerLerp < 1f)
		{
			scrollerLerp += 2f * Time.deltaTime;
			scrollerLerp = Mathf.Clamp01(scrollerLerp);
			menuScrollBox.scroller.anchoredPosition = Vector2.LerpUnclamped(new Vector2(scrollerRestingPosition.x, scrollerRestingPosition.y - 320f), scrollerRestingPosition, scrollerAnimationCurve.Evaluate(scrollerLerp));
		}
		if (topDividerRestingPositionEnd != topDividerRestingPositionEndNew)
		{
			topDividerRestingPositionStart = topDividerRestingPositionCurrent;
			topDividerRestingPositionEnd = topDividerRestingPositionEndNew;
			topDividerLerp = 0f;
		}
		if (topDividerLerp < 1f)
		{
			topDividerLerp += 2f * Time.deltaTime;
			topDividerLerp = Mathf.Clamp01(topDividerLerp);
			topDividerRestingPositionCurrent = Vector2.LerpUnclamped(topDividerRestingPositionStart, topDividerRestingPositionEnd, topDividerAnimationCurve.Evaluate(topDividerLerp));
			topDivider.anchoredPosition = topDividerRestingPositionCurrent;
		}
	}

	private void OnDestroy()
	{
		if ((bool)MetaManager.instance)
		{
			MetaManager.instance.CosmeticPreviewSet(_state: false);
			if (shouldSave)
			{
				MetaManager.instance.Save();
				shouldSave = false;
			}
		}
	}

	private void OnApplicationQuit()
	{
		if ((bool)MetaManager.instance && shouldSave)
		{
			MetaManager.instance.Save();
			shouldSave = false;
		}
	}

	internal void RefreshScrollContent()
	{
		subCategoriesReady = false;
		menuScrollBox.scroller.GetComponent<CanvasGroup>().alpha = 0f;
		if (animateSubCategoriesCoroutine != null)
		{
			StopCoroutine(animateSubCategoriesCoroutine);
			animateSubCategoriesCoroutine = null;
		}
		if (recalculateScrollHeightAfterFrameCoroutine != null)
		{
			StopCoroutine(recalculateScrollHeightAfterFrameCoroutine);
			recalculateScrollHeightAfterFrameCoroutine = null;
		}
		MenuElementButtonCosmeticCategory[] componentsInChildren = subCategoriesTransform.GetComponentsInChildren<MenuElementButtonCosmeticCategory>();
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Object.Destroy(componentsInChildren[i].gameObject);
		}
		foreach (MenuElementCosmeticSection item in sections.ToList())
		{
			int index = sections.IndexOf(item);
			Object.Destroy(item.gameObject);
			sections.RemoveAt(index);
		}
		menuScrollBox.disableHiddenChildren = true;
		float num = 10f;
		float num2 = 40f;
		if (selectedTab == CosmeticPageTab.Cosmetics)
		{
			scrollGradientTopHidden = true;
			topDividerRestingPositionEndNew = new Vector2(topDividerRestingPositionEnd.x, 311f);
			RectTransform component = scrollGradientTopCanvasGroup.GetComponent<RectTransform>();
			component.anchoredPosition = new Vector2(component.anchoredPosition.x, -133f);
			bool flag = (bool)DebugComputerCheck.instance && !DebugComputerCheck.instance.DebugDisable && DebugComputerCheck.instance.ItemDebug && DebugComputerCheck.instance.DisableItemIconCache;
			float num3 = 0f;
			MenuSelectableElement[] array = null;
			MenuSelectableElement menuSelectableElement = null;
			MenuSelectableElement menuSelectableElement2 = null;
			List<MenuSelectableElement> list = new List<MenuSelectableElement>();
			for (int j = 0; j < selectedCategory.typeList.Count; j++)
			{
				SemiFunc.CosmeticType subCategory = selectedCategory.typeList[j];
				List<CosmeticAsset> list2 = (from x in MetaManager.instance.cosmeticAssets
					where (bool)x && x.type == subCategory && x.prefab.IsValid()
					orderby !MetaManager.instance.cosmeticUnlocks.Contains(MetaManager.instance.cosmeticAssets.IndexOf(x)), x.rarity descending, x.assetName
					select x).ToList();
				bool flag2 = false;
				if ((bool)menuPage && (bool)menuPage.playerAvatarMenu)
				{
					foreach (PlayerMaterial playerMaterial in menuPage.playerAvatarMenu.playerCosmetics.playerMaterials)
					{
						if ((bool)playerMaterial && playerMaterial.cosmeticType == subCategory && playerMaterial.tintable)
						{
							flag2 = true;
							break;
						}
					}
				}
				if (list2.Count == 0 && !flag2)
				{
					continue;
				}
				GameObject gameObject = Object.Instantiate(categoryButtonPrefab, subCategoriesTransform);
				MenuElementButtonCosmeticCategory component2 = gameObject.GetComponent<MenuElementButtonCosmeticCategory>();
				component2.subCategory = subCategory;
				component2.buttonType = MenuElementButtonCosmeticCategory.ButtonType.SubCategory;
				MenuButton component3 = gameObject.GetComponent<MenuButton>();
				if ((bool)component3 && (bool)component3.menuSelectableElement)
				{
					list.Add(component3.menuSelectableElement);
				}
				if ((bool)component2.canvasGroup)
				{
					component2.canvasGroup.alpha = 0f;
				}
				TextMeshProUGUI componentInChildren = gameObject.GetComponentInChildren<TextMeshProUGUI>();
				componentInChildren.fontSize = 16f;
				CosmeticTypeAsset cosmeticTypeAsset = MetaManager.instance.cosmeticTypeAssets.FirstOrDefault((CosmeticTypeAsset x) => x.type == subCategory);
				if ((bool)cosmeticTypeAsset)
				{
					componentInChildren.text = cosmeticTypeAsset.localizedName?.GetLocalizedString() ?? cosmeticTypeAsset.typeName;
					if (!cosmeticTypeAsset.localizedName)
					{
						Debug.LogError("Cosmetic type localized name not found for: " + cosmeticTypeAsset.name);
					}
				}
				else
				{
					componentInChildren.text = subCategory.ToString();
				}
				GameObject gameObject2 = Object.Instantiate(sectionPrefab, sectionRootTransform);
				gameObject2.transform.localPosition = new Vector3(gameObject2.transform.localPosition.x, num3, gameObject2.transform.localPosition.z);
				MenuElementCosmeticSection component4 = gameObject2.GetComponent<MenuElementCosmeticSection>();
				component4.subCategory = subCategory;
				component4.headerText.text = componentInChildren.text;
				component4.headerText.ForceMeshUpdate();
				RectTransform component5 = component4.highlightObj.GetComponent<RectTransform>();
				component5.anchoredPosition = new Vector2(component4.headerText.rectTransform.anchoredPosition.x + component4.headerText.textBounds.max.x + 15f, component5.anchoredPosition.y);
				GridLayoutGroup component6 = component4.cosmeticListTransform.GetComponent<GridLayoutGroup>();
				MenuElementCosmeticButton[] menuButtons = new MenuElementCosmeticButton[list2.Count + 1];
				menuButtons[0] = component4.unequipButton;
				int num4 = 1;
				foreach (CosmeticAsset item2 in list2)
				{
					if (flag)
					{
						item2.icon = item2.GenerateIcon();
					}
					MenuElementCosmeticButton component7 = Object.Instantiate(sectionButtonPrefab, component4.cosmeticListTransform).GetComponent<MenuElementCosmeticButton>();
					component7.cosmeticAsset = item2;
					menuButtons[num4] = component7;
					num4++;
				}
				int columnCount = component6.constraintCount;
				int rowCount = Mathf.Max(1, Mathf.CeilToInt((float)menuButtons.Length / (float)columnCount));
				MenuSelectableElement menuSelectableElement3 = component4.colorButton.menuSelectableElement;
				if (!menuSelectableElement)
				{
					menuSelectableElement = LookupItemSelectable(0, 0);
				}
				for (int num5 = 0; num5 < menuButtons.Length; num5++)
				{
					int num6 = num5 % columnCount;
					int num7 = num5 / columnCount;
					MenuElementCosmeticButton obj = menuButtons[num5];
					MenuSelectableElement menuSelectableElement4 = obj.menuButton.menuSelectableElement;
					MenuSelectableElement menuSelectableElement5 = obj.tintableButton.menuSelectableElement;
					menuSelectableElement4.navigation = new Navigation
					{
						mode = Navigation.Mode.Explicit,
						selectOnUp = menuSelectableElement5,
						selectOnDown = LookupItemSelectableDown(num6, num7),
						selectOnLeft = LookupItemSelectable(num6 - 1, num7),
						selectOnRight = LookupItemSelectable(num6 + 1, num7)
					};
					menuSelectableElement5.navigation = new Navigation
					{
						mode = Navigation.Mode.Explicit,
						selectOnUp = ((num7 == 0) ? menuSelectableElement3 : LookupItemSelectable(num6, num7 - 1)),
						selectOnDown = menuSelectableElement4,
						selectOnLeft = menuSelectableElement4,
						selectOnRight = LookupItemSelectable(num6 + 1, num7)
					};
				}
				if (menuSelectableElement3 != null)
				{
					MenuSelectableElement menuSelectableElement6 = ((array == null) ? gameObject.GetComponent<MenuButton>().menuSelectableElement : null);
					if (!menuSelectableElement2)
					{
						menuSelectableElement2 = menuSelectableElement6;
					}
					Navigation navigation = menuSelectableElement3.navigation;
					navigation.mode = Navigation.Mode.Explicit;
					navigation.selectOnDown = LookupItemSelectable(0, 0);
					navigation.selectOnUp = ((array != null && array.Length > 0) ? array[0] : menuSelectableElement6);
					menuSelectableElement3.navigation = navigation;
					if (array != null)
					{
						MenuSelectableElement[] array2 = array;
						foreach (MenuSelectableElement menuSelectableElement7 in array2)
						{
							if (!(menuSelectableElement7 == null))
							{
								Navigation navigation2 = menuSelectableElement7.navigation;
								navigation2.selectOnDown = menuSelectableElement3;
								menuSelectableElement7.navigation = navigation2;
							}
						}
					}
					if (menuSelectableElement6 != null)
					{
						Navigation navigation3 = menuSelectableElement6.navigation;
						navigation3.selectOnDown = menuSelectableElement3;
						menuSelectableElement6.navigation = navigation3;
					}
				}
				Selectable selectable = (confirmButtonSelectable ? confirmButtonSelectable : resetButtonSelectable);
				if ((bool)selectable)
				{
					if (menuSelectableElement3 != null)
					{
						Navigation navigation4 = menuSelectableElement3.navigation;
						navigation4.selectOnLeft = selectable;
						menuSelectableElement3.navigation = navigation4;
					}
					for (int num8 = 0; num8 < rowCount; num8++)
					{
						MenuSelectableElement menuSelectableElement8 = LookupItemSelectable(0, num8);
						if (!(menuSelectableElement8 == null))
						{
							Navigation navigation5 = menuSelectableElement8.navigation;
							navigation5.selectOnLeft = selectable;
							menuSelectableElement8.navigation = navigation5;
						}
					}
				}
				if (menuButtons.Length != 0)
				{
					MenuSelectableElement[] array3 = new MenuSelectableElement[columnCount];
					for (int num9 = 0; num9 < columnCount; num9++)
					{
						array3[num9] = LookupItemSelectable(num9, rowCount - 1);
					}
					array = array3;
				}
				float y = component6.cellSize.y;
				float y2 = component6.spacing.y;
				float num10 = component6.padding.top + component6.padding.bottom;
				float num11 = y * (float)rowCount + y2 * (float)(rowCount - 1) + num10;
				float num12 = num2 + num11;
				num3 -= num12 + num;
				RectTransform component8 = gameObject2.GetComponent<RectTransform>();
				component8.sizeDelta = new Vector2(component8.sizeDelta.x, num12);
				if ((bool)component4.cosmeticListTransform)
				{
					RectTransform component9 = component4.cosmeticListTransform.GetComponent<RectTransform>();
					if ((bool)component9)
					{
						component9.sizeDelta = new Vector2(component9.sizeDelta.x, num11);
						LayoutRebuilder.ForceRebuildLayoutImmediate(component9);
					}
				}
				LayoutRebuilder.ForceRebuildLayoutImmediate(component8);
				sections.Add(component4);
				MenuElementCosmeticButton LookupCosmeticButton(int x, int num19)
				{
					if (x < 0 || x >= columnCount)
					{
						return null;
					}
					int num18 = x + num19 * columnCount;
					if (num18 < 0 || num18 >= menuButtons.Length)
					{
						return null;
					}
					return menuButtons[num18];
				}
				MenuSelectableElement LookupItemSelectable(int x, int y6)
				{
					return LookupCosmeticButton(x, y6)?.menuButton.menuSelectableElement;
				}
				MenuSelectableElement LookupItemSelectableDown(int x, int num18)
				{
					MenuSelectableElement menuSelectableElement11 = LookupItemSelectable(x, num18 + 1);
					if (menuSelectableElement11 != null || num18 + 1 >= rowCount)
					{
						return menuSelectableElement11;
					}
					return menuButtons[menuButtons.Length - 1].menuButton.menuSelectableElement;
				}
			}
			if (array != null)
			{
				MenuSelectableElement[] array2 = array;
				foreach (MenuSelectableElement menuSelectableElement9 in array2)
				{
					if (!(menuSelectableElement9 == null))
					{
						Navigation navigation6 = menuSelectableElement9.navigation;
						navigation6.selectOnDown = menuSelectableElement9;
						menuSelectableElement9.navigation = navigation6;
					}
				}
			}
			ToolbarRightTargetSet(menuSelectableElement);
			CategoryTabsDownTargetSet(menuSelectableElement2);
			RowNavigationLink(list, null);
			RowUpTargetSet(list, SelectedCategoryTabSelectableGet());
			if (sections.Count > 0 && (bool)stickyHeader && (bool)stickyHeader.viewport)
			{
				MenuElementCosmeticSection menuElementCosmeticSection = sections[sections.Count - 1];
				RectTransform component10 = menuElementCosmeticSection.GetComponent<RectTransform>();
				RectTransform rectTransform = menuElementCosmeticSection.cosmeticListTransform?.GetComponent<RectTransform>();
				GridLayoutGroup gridLayoutGroup = menuElementCosmeticSection.cosmeticListTransform?.GetComponent<GridLayoutGroup>();
				if ((bool)component10 && (bool)rectTransform && (bool)gridLayoutGroup)
				{
					float num13 = Mathf.Max(0f, stickyHeader.viewport.rect.height - component10.sizeDelta.y - 10f);
					gridLayoutGroup.padding.bottom += (int)num13;
					rectTransform.sizeDelta = new Vector2(rectTransform.sizeDelta.x, rectTransform.sizeDelta.y + num13);
					component10.sizeDelta = new Vector2(component10.sizeDelta.x, component10.sizeDelta.y + num13);
				}
			}
		}
		else if (selectedTab == CosmeticPageTab.Presets)
		{
			scrollGradientTopHidden = true;
			topDividerRestingPositionEndNew = new Vector2(topDividerRestingPositionEnd.x, 330f);
			SetGrabberActive(_state: false);
			RectTransform component11 = scrollGradientTopCanvasGroup.GetComponent<RectTransform>();
			component11.anchoredPosition = new Vector2(component11.anchoredPosition.x, -103f);
			GameObject gameObject3 = Object.Instantiate(sectionPrefab, sectionRootTransform);
			gameObject3.transform.localPosition = new Vector3(gameObject3.transform.localPosition.x, 0f, gameObject3.transform.localPosition.z);
			MenuElementCosmeticSection component12 = gameObject3.GetComponent<MenuElementCosmeticSection>();
			Object.Destroy(component12.headerCanvasGroup.gameObject);
			for (int num14 = 0; num14 < MetaManager.instance.cosmeticPresets.Count; num14++)
			{
				Object.Instantiate(presetButtonPrefab, component12.cosmeticListTransform).GetComponent<MenuElementCosmeticPreset>().presetIndex = num14;
			}
			GridLayoutGroup component13 = component12.cosmeticListTransform.GetComponent<GridLayoutGroup>();
			component13.constraintCount = 7;
			component13.cellSize = new Vector2(60f, 140f);
			int num15 = Mathf.Max(1, Mathf.CeilToInt((float)MetaManager.instance.cosmeticPresets.Count / (float)component13.constraintCount));
			int num16 = (num15 - 1) * component13.constraintCount;
			MenuElementCosmeticPreset[] componentsInChildren2 = component12.cosmeticListTransform.GetComponentsInChildren<MenuElementCosmeticPreset>(includeInactive: true);
			foreach (MenuElementCosmeticPreset menuElementCosmeticPreset in componentsInChildren2)
			{
				if (menuElementCosmeticPreset.presetIndex >= num16)
				{
					MenuSelectableElement menuSelectableElement10 = menuElementCosmeticPreset.menuButton.menuSelectableElement;
					MenuSelectableElement component14 = (menuElementCosmeticPreset.deleteButton.rectTransformSelection ? menuElementCosmeticPreset.deleteButton.rectTransformSelection : menuElementCosmeticPreset.deleteButton.transform).GetComponent<MenuSelectableElement>();
					if ((bool)menuSelectableElement10 && (bool)component14)
					{
						Navigation navigation7 = menuSelectableElement10.navigation;
						navigation7.selectOnDown = component14;
						menuSelectableElement10.navigation = navigation7;
						Navigation navigation8 = component14.navigation;
						navigation8.selectOnDown = component14;
						component14.navigation = navigation8;
					}
				}
			}
			float y3 = component13.cellSize.y;
			float y4 = component13.spacing.y;
			float num17 = component13.padding.top + component13.padding.bottom;
			float y5 = y3 * (float)num15 + y4 * (float)(num15 - 1) + num17;
			RectTransform component15 = gameObject3.GetComponent<RectTransform>();
			component15.sizeDelta = new Vector2(component15.sizeDelta.x, y5);
			if ((bool)component12.cosmeticListTransform)
			{
				RectTransform component16 = component12.cosmeticListTransform.GetComponent<RectTransform>();
				if ((bool)component16)
				{
					component16.sizeDelta = new Vector2(component16.sizeDelta.x, y5);
					LayoutRebuilder.ForceRebuildLayoutImmediate(component16);
				}
			}
			LayoutRebuilder.ForceRebuildLayoutImmediate(component15);
			sections.Add(component12);
			MenuElementCosmeticPreset componentInChildren2 = component12.cosmeticListTransform.GetComponentInChildren<MenuElementCosmeticPreset>();
			MenuSelectableElement target = (componentInChildren2 ? componentInChildren2.GetComponentInChildren<MenuSelectableElement>() : null);
			ToolbarRightTargetSet(target);
			CategoryTabsDownTargetSet(target);
		}
		recalculateScrollHeightAfterFrameCoroutine = StartCoroutine(RecalculateScrollHeightAfterFrame());
	}

	private IEnumerator RecalculateScrollHeightAfterFrame()
	{
		yield return null;
		subCategoriesHolder.UpdateButtons();
		menuScrollBox.RecalculateScrollHeight();
		stickyHeader.SetSections();
		animateSubCategoriesCoroutine = StartCoroutine(AnimateSubCategories());
		menuScrollBox.scroller.anchoredPosition = new Vector2(scrollerRestingPosition.x, scrollerRestingPosition.y - 320f);
		yield return new WaitForFixedUpdate();
		yield return new WaitForEndOfFrame();
		float _timeout = Time.unscaledTime + 2f;
		yield return new WaitUntil(() =>
		{
			if (Time.unscaledTime >= _timeout)
			{
				return true;
			}
			List<MenuElementCosmeticButton> list = sectionRootTransform.GetComponentsInChildren<MenuElementCosmeticButton>().ToList();
			return list.Count == 0 || list.All((MenuElementCosmeticButton menuElementCosmeticButton) => !menuElementCosmeticButton || !menuElementCosmeticButton.cosmeticAsset || (bool)menuElementCosmeticButton.cosmeticAsset.icon || menuElementCosmeticButton.cosmeticAsset.iconRef == null || !menuElementCosmeticButton.cosmeticAsset.iconRef.RuntimeKeyIsValid());
		});
		scrollerLerp = 0f;
		menuScrollBox.disableHiddenChildren = true;
		menuScrollBox.scroller.GetComponent<CanvasGroup>().alpha = 1f;
		subCategoriesReady = true;
	}

	private IEnumerator SelectSectionEntry(MenuSelectableElement _target)
	{
		string _menuIDAtStart = MenuManager.instance.lastHoverMenuID;
		float _timeout = Time.unscaledTime + 2f;
		while ((bool)_target && !_target.gameObject.activeInHierarchy)
		{
			if (MenuManager.instance.lastHoverMenuID != _menuIDAtStart || (SemiFunc.InputMode() != InputModes.Gamepad && !MenuManager.instance.isKeyboardNavigating) || Time.unscaledTime >= _timeout)
			{
				yield break;
			}
			yield return null;
		}
		if ((bool)_target)
		{
			MenuManager.instance.lastHoverMenuID = _target.menuID;
		}
		selectSectionEntryCoroutine = null;
	}

	private IEnumerator AnimateSubCategories()
	{
		foreach (Transform item in subCategoriesTransform)
		{
			if (!item)
			{
				continue;
			}
			MenuElementButtonCosmeticCategory btn = item.GetComponent<MenuElementButtonCosmeticCategory>();
			if ((bool)btn && btn.buttonType == MenuElementButtonCosmeticCategory.ButtonType.SubCategory)
			{
				yield return new WaitForSeconds(0.05f);
				if ((bool)btn.canvasGroup)
				{
					btn.canvasGroup.alpha = 1f;
					btn.semiUI.SemiUISpringShakeY(5f, 2f, 0.25f);
				}
			}
		}
	}

	public void CycleTab(int direction)
	{
		List<MenuElementButtonCosmeticCategory> list = (from menuElementButtonCosmeticCategory in categoriesTransform.GetComponentsInChildren<MenuElementButtonCosmeticCategory>(includeInactive: true)
			where menuElementButtonCosmeticCategory.buttonType == MenuElementButtonCosmeticCategory.ButtonType.Category || menuElementButtonCosmeticCategory.buttonType == MenuElementButtonCosmeticCategory.ButtonType.Presets
			select menuElementButtonCosmeticCategory).ToList();
		if (list.Count == 0)
		{
			return;
		}
		int num = list.FindIndex((MenuElementButtonCosmeticCategory menuElementButtonCosmeticCategory) => (selectedTab != CosmeticPageTab.Presets) ? (menuElementButtonCosmeticCategory.buttonType == MenuElementButtonCosmeticCategory.ButtonType.Category && menuElementButtonCosmeticCategory.category == selectedCategory) : (menuElementButtonCosmeticCategory.buttonType == MenuElementButtonCosmeticCategory.ButtonType.Presets));
		if (num >= 0 && subCategoriesReady)
		{
			categoriesHolder.ArrowBounce(direction);
			int index = (num + direction + list.Count) % list.Count;
			SemiFunc.GamepadRumbleThockBigButton();
			list[index].ClickCategory();
			MenuButton component = list[index].GetComponent<MenuButton>();
			if (!component || component.doButtonEffect)
			{
				MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Action, menuPage, -1f, -1f, soundOnly: true);
			}
			MenuSelectableElement menuSelectableElement = (component ? component.menuSelectableElement : null);
			if ((bool)menuSelectableElement && (SemiFunc.InputMode() == InputModes.Gamepad || MenuManager.instance.isKeyboardNavigating))
			{
				MenuManager.instance.lastHoverMenuID = menuSelectableElement.menuID;
			}
		}
	}

	public void SetCurrentCategory(CosmeticCategoryAsset _selectedCategory)
	{
		selectedCategory = _selectedCategory;
		RefreshScrollContent();
		foreach (Transform item in categoriesTransform)
		{
			MenuElementButtonCosmeticCategory component = item.GetComponent<MenuElementButtonCosmeticCategory>();
			if ((bool)component && component.buttonType == MenuElementButtonCosmeticCategory.ButtonType.Category && component.category == selectedCategory)
			{
				categoriesHolder.ScrollToShow(item.GetComponent<RectTransform>());
				break;
			}
		}
	}

	public void SetCurrentSubCategory(SemiFunc.CosmeticType _selectedSubCategory, bool _scrollPage = true, bool _scrollButtons = true, bool _shouldAnimate = false)
	{
		selectedSubCategory = _selectedSubCategory;
		MenuElementCosmeticSection menuElementCosmeticSection = sections.FirstOrDefault((MenuElementCosmeticSection x) => x.subCategory == selectedSubCategory);
		if ((bool)menuElementCosmeticSection)
		{
			stickyHeader.subCategory = menuElementCosmeticSection.subCategory;
			stickyHeader.headerText.text = menuElementCosmeticSection.headerText.text;
			if (stickyHeader.stickyCurrentIndex >= 0 && stickyHeader.stickyCurrentIndex < sections.Count)
			{
				MenuElementCosmeticSection menuElementCosmeticSection2 = sections[stickyHeader.stickyCurrentIndex];
				if ((bool)menuElementCosmeticSection2 && (bool)menuElementCosmeticSection2.headerCanvasGroup)
				{
					menuElementCosmeticSection2.headerCanvasGroup.alpha = 1f;
				}
			}
			stickyHeader.stickyCurrentIndex = sections.IndexOf(menuElementCosmeticSection);
			menuElementCosmeticSection.UpdateColorButton(null);
			if (selectedSubCategory == menuElementCosmeticSection.subCategory)
			{
				stickyHeader.highlightObj.oldText = "";
			}
			menuElementCosmeticSection.UpdateHighlight();
			if (_scrollPage)
			{
				RectTransform rectTransform = menuElementCosmeticSection.transform.Find("Header")?.GetComponent<RectTransform>();
				menuScrollBox?.ScrollToChild(rectTransform ? rectTransform : menuElementCosmeticSection.GetComponent<RectTransform>(), 0f, alignTop: true);
				MenuSelectableElement menuSelectableElement = SectionEntrySelectableGet(menuElementCosmeticSection);
				if ((bool)menuSelectableElement && (SemiFunc.InputMode() == InputModes.Gamepad || MenuManager.instance.isKeyboardNavigating))
				{
					if (selectSectionEntryCoroutine != null)
					{
						StopCoroutine(selectSectionEntryCoroutine);
					}
					selectSectionEntryCoroutine = StartCoroutine(SelectSectionEntry(menuSelectableElement));
				}
			}
			foreach (Transform item in subCategoriesTransform)
			{
				MenuElementButtonCosmeticCategory component = item.GetComponent<MenuElementButtonCosmeticCategory>();
				if (!component || component.buttonType != MenuElementButtonCosmeticCategory.ButtonType.SubCategory || component.subCategory != selectedSubCategory)
				{
					continue;
				}
				CategoryTabsDownTargetSet(component.GetComponent<MenuButton>().menuSelectableElement);
				if (_shouldAnimate)
				{
					component.semiUI.SemiUISpringShakeY(5f, 2f, 0.25f);
				}
				if (_scrollButtons || (!subCategoriesScrolling && (!menuScrollBox || !menuScrollBox.isAnimating)))
				{
					subCategoryScrollPending = false;
					if (subCategoriesHolder.ScrollToShow(component.GetComponent<RectTransform>()) && _scrollPage)
					{
						subCategoriesScrolling = true;
					}
				}
				else if (!subCategoriesScrolling && (bool)menuScrollBox && menuScrollBox.isAnimating)
				{
					subCategoryScrollPending = true;
				}
				break;
			}
		}
		SetGrabberActive(selectedSubCategory == SemiFunc.CosmeticType.GrabberMesh || ((bool)hoveredCosmeticButton && hoveredCosmeticButton.cosmeticSection.subCategory == SemiFunc.CosmeticType.GrabberMesh));
	}

	public void TryShowCurrentSubCategoryButton()
	{
		if (!subCategoryScrollPending || subCategoriesScrolling || ((bool)menuScrollBox && menuScrollBox.isAnimating))
		{
			return;
		}
		subCategoryScrollPending = false;
		foreach (Transform item in subCategoriesTransform)
		{
			MenuElementButtonCosmeticCategory component = item.GetComponent<MenuElementButtonCosmeticCategory>();
			if ((bool)component && component.buttonType == MenuElementButtonCosmeticCategory.ButtonType.SubCategory && component.subCategory == selectedSubCategory)
			{
				subCategoriesHolder.ScrollToShow(component.GetComponent<RectTransform>());
				break;
			}
		}
	}

	public void SetGrabberActive(bool _state)
	{
		if ((bool)menuPage && (bool)menuPage.playerAvatarMenu && (bool)menuPage.playerAvatarMenu.playerVisuals)
		{
			menuPage.playerAvatarMenu.physGrabBeamActive = _state;
			PlayerAvatarRightArm playerAvatarRightArm = menuPage.playerAvatarMenu.playerVisuals.playerAvatarRightArm;
			if ((bool)playerAvatarRightArm && playerAvatarRightArm.grabberTransform.gameObject.activeSelf != menuPage.playerAvatarMenu.physGrabBeamActive)
			{
				playerAvatarRightArm.grabberTransform.gameObject.SetActive(menuPage.playerAvatarMenu.playerVisuals.playerAvatarMenu.physGrabBeamActive);
				playerAvatarRightArm.grabberOrb.gameObject.SetActive(value: false);
			}
		}
	}

	private void ToolbarRightTargetSet(MenuSelectableElement target)
	{
		if ((bool)target && (bool)confirmButtonSelectable)
		{
			Navigation navigation = confirmButtonSelectable.navigation;
			navigation.selectOnRight = target;
			confirmButtonSelectable.navigation = navigation;
		}
	}

	private static void RowNavigationLink(List<MenuSelectableElement> row, MenuSelectableElement leftEdge)
	{
		for (int i = 0; i < row.Count; i++)
		{
			Navigation navigation = row[i].navigation;
			navigation.selectOnLeft = ((i > 0) ? row[i - 1] : (leftEdge ? leftEdge : row[i]));
			navigation.selectOnRight = ((i < row.Count - 1) ? row[i + 1] : row[i]);
			row[i].navigation = navigation;
		}
	}

	private static void RowUpTargetSet(List<MenuSelectableElement> row, MenuSelectableElement target)
	{
		if (!target)
		{
			return;
		}
		foreach (MenuSelectableElement item in row)
		{
			Navigation navigation = item.navigation;
			navigation.selectOnUp = target;
			item.navigation = navigation;
		}
	}

	private MenuSelectableElement SelectedCategoryTabSelectableGet()
	{
		MenuElementButtonCosmeticCategory[] componentsInChildren = categoriesTransform.GetComponentsInChildren<MenuElementButtonCosmeticCategory>(includeInactive: true);
		foreach (MenuElementButtonCosmeticCategory menuElementButtonCosmeticCategory in componentsInChildren)
		{
			if (menuElementButtonCosmeticCategory.buttonType == MenuElementButtonCosmeticCategory.ButtonType.Category && !(menuElementButtonCosmeticCategory.category != selectedCategory))
			{
				MenuButton component = menuElementButtonCosmeticCategory.GetComponent<MenuButton>();
				if (!component)
				{
					return null;
				}
				return component.menuSelectableElement;
			}
		}
		return null;
	}

	private void CategoryTabsDownTargetSet(MenuSelectableElement target)
	{
		if (!target)
		{
			return;
		}
		MenuElementButtonCosmeticCategory[] componentsInChildren = categoriesTransform.GetComponentsInChildren<MenuElementButtonCosmeticCategory>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			MenuButton component = componentsInChildren[i].GetComponent<MenuButton>();
			MenuSelectableElement menuSelectableElement = (component ? component.menuSelectableElement : null);
			if ((bool)menuSelectableElement)
			{
				Navigation navigation = menuSelectableElement.navigation;
				navigation.selectOnDown = target;
				menuSelectableElement.navigation = navigation;
			}
		}
	}

	private static MenuSelectableElement SectionEntrySelectableGet(MenuElementCosmeticSection _section)
	{
		if ((bool)_section.colorButton && _section.colorButton.gameObject.activeSelf && !_section.colorButton.disabled)
		{
			return _section.colorButton.menuSelectableElement;
		}
		if (!_section.cosmeticListTransform)
		{
			return null;
		}
		MenuElementCosmeticButton[] componentsInChildren = _section.cosmeticListTransform.GetComponentsInChildren<MenuElementCosmeticButton>(includeInactive: true);
		foreach (MenuElementCosmeticButton menuElementCosmeticButton in componentsInChildren)
		{
			if (menuElementCosmeticButton.gameObject.activeSelf && (bool)menuElementCosmeticButton.menuButton && (bool)menuElementCosmeticButton.menuButton.menuSelectableElement)
			{
				return menuElementCosmeticButton.menuButton.menuSelectableElement;
			}
		}
		return null;
	}

	private MenuSelectableElement FindConfirmButtonSelectable()
	{
		MenuButton[] componentsInChildren = GetComponentsInChildren<MenuButton>(includeInactive: true);
		foreach (MenuButton menuButton in componentsInChildren)
		{
			if (menuButton.gameObject.name == "Menu Button - Confirm")
			{
				return menuButton.menuSelectableElement;
			}
		}
		return null;
	}

	public void ConfirmButton()
	{
		MetaManager.instance.CosmeticPreviewSet(_state: false);
		MetaManager.instance.CosmeticPlayerUpdateLocal(_synced: true);
		if (SemiFunc.IsMainMenu())
		{
			MenuManager.instance.PageCloseAllExcept(MenuPageIndex.Main);
			MenuManager.instance.PageSetCurrent(MenuPageIndex.Main, MenuPageMain.instance.menuPage);
			MenuManager.instance.PageSelectButtonByEvent(MenuPageMain.instance.menuPage, "ButtonEventChangeColor");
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
			MenuManager.instance.PageSelectButtonByEvent(menuPage, "ButtonEventChangeColor");
		}
	}

	public void HideAvatarControls(bool _state)
	{
		avatarControlsHidden = _state;
	}

	public void TogglePopupColor()
	{
		TriggerClickAnimationsPopup(colorPopup.toggleSemiUI, isToggle: true);
		randomizePopup.SetState(_state: false);
		resetPopup.SetState(_state: false);
		int siblingIndex = Mathf.Max(colorPopup.dropdownObj.transform.GetSiblingIndex(), randomizePopup.dropdownObj.transform.GetSiblingIndex(), resetPopup.dropdownObj.transform.GetSiblingIndex());
		colorPopup.dropdownObj.transform.SetSiblingIndex(siblingIndex);
		colorPopup.SetState(!colorPopup.dropdownActive);
	}

	public void ChangeAllColorButton()
	{
		if (MenuManager.instance.currentMenuPageIndex == MenuPageIndex.Cosmetics)
		{
			TriggerClickAnimationsPopup(colorPopup.dropdownButtons[0].GetComponentInChildren<SemiUI>(), isToggle: false);
			MenuManager.instance.PageOpenOnTop(MenuPageIndex.Color);
			HideAvatarControls(_state: true);
			if (!colorPopup.dropdownButtons[0].menuButtonPopUp.disabled)
			{
				colorPopup.dropdownButtons[0].menuButtonPopUp.disabled = true;
				DataDirector.instance.SettingValueSet(DataDirector.Setting.PopupCosmeticsColorAll, 1);
				DataDirector.instance.SaveSettings();
			}
		}
	}

	public void ChangeBodyColorButton()
	{
		if (MenuManager.instance.currentMenuPageIndex == MenuPageIndex.Cosmetics)
		{
			TriggerClickAnimationsPopup(colorPopup.dropdownButtons[1].GetComponentInChildren<SemiUI>(), isToggle: false);
			MenuManager.instance.PageOpenOnTop(MenuPageIndex.Color).GetComponent<MenuPageColor>().pageMode = MenuPageColor.ColorPageType.Body;
			HideAvatarControls(_state: true);
			if (!colorPopup.dropdownButtons[1].menuButtonPopUp.disabled)
			{
				colorPopup.dropdownButtons[1].menuButtonPopUp.disabled = true;
				DataDirector.instance.SettingValueSet(DataDirector.Setting.PopupCosmeticsColorBody, 1);
				DataDirector.instance.SaveSettings();
			}
		}
	}

	public void ChangeCosmeticsColorButton()
	{
		if (MenuManager.instance.currentMenuPageIndex == MenuPageIndex.Cosmetics)
		{
			TriggerClickAnimationsPopup(colorPopup.dropdownButtons[2].GetComponentInChildren<SemiUI>(), isToggle: false);
			MenuManager.instance.PageOpenOnTop(MenuPageIndex.Color).GetComponent<MenuPageColor>().pageMode = MenuPageColor.ColorPageType.Cosmetics;
			HideAvatarControls(_state: true);
			if (!colorPopup.dropdownButtons[2].menuButtonPopUp.disabled)
			{
				colorPopup.dropdownButtons[2].menuButtonPopUp.disabled = true;
				DataDirector.instance.SettingValueSet(DataDirector.Setting.PopupCosmeticsColorCosmetics, 1);
				DataDirector.instance.SaveSettings();
			}
		}
	}

	public void TogglePopupRandomize()
	{
		TriggerClickAnimationsPopup(randomizePopup.toggleSemiUI, isToggle: true);
		colorPopup.SetState(_state: false);
		resetPopup.SetState(_state: false);
		int siblingIndex = Mathf.Max(colorPopup.dropdownObj.transform.GetSiblingIndex(), randomizePopup.dropdownObj.transform.GetSiblingIndex(), resetPopup.dropdownObj.transform.GetSiblingIndex());
		randomizePopup.dropdownObj.transform.SetSiblingIndex(siblingIndex);
		randomizePopup.SetState(!randomizePopup.dropdownActive);
	}

	public void RandomizeAllButton()
	{
		if (MenuManager.instance.currentMenuPageIndex != MenuPageIndex.Cosmetics)
		{
			return;
		}
		TriggerClickAnimationsPopup(randomizePopup.dropdownButtons[0].GetComponentInChildren<SemiUI>(), isToggle: false);
		foreach (int item in MetaManager.instance.cosmeticEquipped.ToList())
		{
			if (item >= 0 && item < MetaManager.instance.cosmeticAssets.Count)
			{
				CosmeticAsset cosmeticAsset = MetaManager.instance.cosmeticAssets[item];
				MetaManager.instance.CosmeticUnequip(cosmeticAsset, _isPreview: false);
				shouldSave = true;
			}
		}
		List<CosmeticAsset> list = new List<CosmeticAsset>();
		for (int i = 0; i < MetaManager.instance.cosmeticAssets.Count; i++)
		{
			if (MetaManager.instance.cosmeticUnlocks.Contains(i))
			{
				CosmeticAsset cosmeticAsset2 = MetaManager.instance.cosmeticAssets[i];
				if ((bool)cosmeticAsset2)
				{
					list.Add(cosmeticAsset2);
				}
			}
		}
		foreach (IGrouping<SemiFunc.CosmeticType, CosmeticAsset> item2 in from cosmeticAsset3 in list
			group cosmeticAsset3 by cosmeticAsset3.type)
		{
			if (!(Random.value < 0.25f))
			{
				CosmeticAsset cosmeticAssetNew = item2.ElementAt(Random.Range(0, item2.Count()));
				MetaManager.instance.CosmeticEquip(cosmeticAssetNew, _isPreview: false);
				shouldSave = true;
			}
		}
		for (int num = 0; num < MetaManager.instance.colorsEquipped.Length; num++)
		{
			if (!(Random.value < 0.25f))
			{
				int colorID = Random.Range(0, MetaManager.instance.colors.Count);
				MetaManager.instance.CosmeticColorSet(num, colorID);
				shouldSave = true;
			}
		}
		MetaManager.instance.CosmeticPreviewSet(_state: false);
		MetaManager.instance.CosmeticPlayerUpdateLocal(_synced: false);
		if (!randomizePopup.dropdownButtons[0].menuButtonPopUp.disabled)
		{
			randomizePopup.dropdownButtons[0].menuButtonPopUp.disabled = true;
			DataDirector.instance.SettingValueSet(DataDirector.Setting.PopupCosmeticsRandomizeAll, 1);
			DataDirector.instance.SaveSettings();
		}
	}

	public void RandomizeBodyButton()
	{
		if (MenuManager.instance.currentMenuPageIndex != MenuPageIndex.Cosmetics)
		{
			return;
		}
		TriggerClickAnimationsPopup(randomizePopup.dropdownButtons[1].GetComponentInChildren<SemiUI>(), isToggle: false);
		List<SemiFunc.CosmeticType> deniedTypes = (from x in MetaManager.instance.cosmeticTypeAssets
			where !x.meshSwitch
			select x.type).ToList();
		foreach (int item in MetaManager.instance.cosmeticEquipped.ToList())
		{
			if (item >= 0 && item < MetaManager.instance.cosmeticAssets.Count)
			{
				CosmeticAsset cosmeticAsset = MetaManager.instance.cosmeticAssets[item];
				if ((bool)cosmeticAsset && !deniedTypes.Contains(cosmeticAsset.type))
				{
					MetaManager.instance.CosmeticUnequip(cosmeticAsset, _isPreview: false);
					shouldSave = true;
				}
			}
		}
		List<CosmeticAsset> list = new List<CosmeticAsset>();
		for (int num = 0; num < MetaManager.instance.cosmeticAssets.Count; num++)
		{
			if (MetaManager.instance.cosmeticUnlocks.Contains(num))
			{
				CosmeticAsset cosmeticAsset2 = MetaManager.instance.cosmeticAssets[num];
				if ((bool)cosmeticAsset2 && !deniedTypes.Contains(cosmeticAsset2.type) && !MetaManager.instance.cosmeticTypeAssets[(int)cosmeticAsset2.type].disabledTypeList.Any((SemiFunc.CosmeticType x) => !deniedTypes.Contains(x)) && MetaManager.instance.GetCosmeticsToUnequip(MetaManager.instance.cosmeticEquipped, cosmeticAsset2).Count <= 0)
				{
					list.Add(cosmeticAsset2);
				}
			}
		}
		foreach (IGrouping<SemiFunc.CosmeticType, CosmeticAsset> item2 in from cosmeticAsset3 in list
			group cosmeticAsset3 by cosmeticAsset3.type)
		{
			if (!(Random.value < 0.25f))
			{
				CosmeticAsset cosmeticAssetNew = item2.ElementAt(Random.Range(0, item2.Count()));
				MetaManager.instance.CosmeticEquip(cosmeticAssetNew, _isPreview: false);
				shouldSave = true;
			}
		}
		for (int num2 = 0; num2 < MetaManager.instance.colorsEquipped.Length; num2++)
		{
			if (!(Random.value < 0.25f) && !deniedTypes.Contains((SemiFunc.CosmeticType)num2))
			{
				int colorID = Random.Range(0, MetaManager.instance.colors.Count);
				MetaManager.instance.CosmeticColorSet(num2, colorID);
				shouldSave = true;
			}
		}
		MetaManager.instance.CosmeticPreviewSet(_state: false);
		MetaManager.instance.CosmeticPlayerUpdateLocal(_synced: false);
		if (!randomizePopup.dropdownButtons[1].menuButtonPopUp.disabled)
		{
			randomizePopup.dropdownButtons[1].menuButtonPopUp.disabled = true;
			DataDirector.instance.SettingValueSet(DataDirector.Setting.PopupCosmeticsRandomizeBody, 1);
			DataDirector.instance.SaveSettings();
		}
	}

	public void RandomizeCosmeticsButton()
	{
		if (MenuManager.instance.currentMenuPageIndex != MenuPageIndex.Cosmetics)
		{
			return;
		}
		TriggerClickAnimationsPopup(randomizePopup.dropdownButtons[2].GetComponentInChildren<SemiUI>(), isToggle: false);
		List<SemiFunc.CosmeticType> deniedTypes = (from x in MetaManager.instance.cosmeticTypeAssets
			where x.meshSwitch
			select x.type).ToList();
		foreach (int item in MetaManager.instance.cosmeticEquipped.ToList())
		{
			if (item >= 0 && item < MetaManager.instance.cosmeticAssets.Count)
			{
				CosmeticAsset cosmeticAsset = MetaManager.instance.cosmeticAssets[item];
				if ((bool)cosmeticAsset && !deniedTypes.Contains(cosmeticAsset.type))
				{
					MetaManager.instance.CosmeticUnequip(cosmeticAsset, _isPreview: false);
					shouldSave = true;
				}
			}
		}
		List<CosmeticAsset> list = new List<CosmeticAsset>();
		for (int num = 0; num < MetaManager.instance.cosmeticAssets.Count; num++)
		{
			if (MetaManager.instance.cosmeticUnlocks.Contains(num))
			{
				CosmeticAsset cosmeticAsset2 = MetaManager.instance.cosmeticAssets[num];
				if ((bool)cosmeticAsset2 && !deniedTypes.Contains(cosmeticAsset2.type) && !MetaManager.instance.cosmeticTypeAssets[(int)cosmeticAsset2.type].disabledTypeList.Any((SemiFunc.CosmeticType x) => !deniedTypes.Contains(x)) && MetaManager.instance.GetCosmeticsToUnequip(MetaManager.instance.cosmeticEquipped, cosmeticAsset2).Count <= 0)
				{
					list.Add(cosmeticAsset2);
				}
			}
		}
		foreach (IGrouping<SemiFunc.CosmeticType, CosmeticAsset> item2 in from cosmeticAsset3 in list
			group cosmeticAsset3 by cosmeticAsset3.type)
		{
			if (!(Random.value < 0.25f))
			{
				CosmeticAsset cosmeticAssetNew = item2.ElementAt(Random.Range(0, item2.Count()));
				MetaManager.instance.CosmeticEquip(cosmeticAssetNew, _isPreview: false);
				shouldSave = true;
			}
		}
		for (int num2 = 0; num2 < MetaManager.instance.colorsEquipped.Length; num2++)
		{
			if (!(Random.value < 0.25f) && !deniedTypes.Contains((SemiFunc.CosmeticType)num2))
			{
				int colorID = Random.Range(0, MetaManager.instance.colors.Count);
				MetaManager.instance.CosmeticColorSet(num2, colorID);
				shouldSave = true;
			}
		}
		MetaManager.instance.CosmeticPreviewSet(_state: false);
		MetaManager.instance.CosmeticPlayerUpdateLocal(_synced: false);
		if (!randomizePopup.dropdownButtons[2].menuButtonPopUp.disabled)
		{
			randomizePopup.dropdownButtons[2].menuButtonPopUp.disabled = true;
			DataDirector.instance.SettingValueSet(DataDirector.Setting.PopupCosmeticsRandomizeCosmetics, 1);
			DataDirector.instance.SaveSettings();
		}
	}

	public void TogglePopupReset()
	{
		TriggerClickAnimationsPopup(resetPopup.toggleSemiUI, isToggle: true);
		colorPopup.SetState(_state: false);
		randomizePopup.SetState(_state: false);
		int siblingIndex = Mathf.Max(colorPopup.dropdownObj.transform.GetSiblingIndex(), randomizePopup.dropdownObj.transform.GetSiblingIndex(), resetPopup.dropdownObj.transform.GetSiblingIndex());
		resetPopup.dropdownObj.transform.SetSiblingIndex(siblingIndex);
		resetPopup.SetState(!resetPopup.dropdownActive);
	}

	public void ResetAllButton()
	{
		if (MenuManager.instance.currentMenuPageIndex != MenuPageIndex.Cosmetics)
		{
			return;
		}
		TriggerClickAnimationsPopup(resetPopup.dropdownButtons[0].GetComponentInChildren<SemiUI>(), isToggle: false);
		foreach (int item in MetaManager.instance.cosmeticEquipped.ToList())
		{
			if (item >= 0 && item < MetaManager.instance.cosmeticAssets.Count)
			{
				CosmeticAsset cosmeticAsset = MetaManager.instance.cosmeticAssets[item];
				MetaManager.instance.CosmeticUnequip(cosmeticAsset, _isPreview: false);
			}
		}
		for (int i = 0; i < MetaManager.instance.colorsEquipped.Length; i++)
		{
			MetaManager.instance.CosmeticColorSet(i, 0);
		}
		shouldSave = true;
		MetaManager.instance.CosmeticPreviewSet(_state: false);
		MetaManager.instance.CosmeticPlayerUpdateLocal(_synced: false);
		if (!resetPopup.dropdownButtons[0].menuButtonPopUp.disabled)
		{
			resetPopup.dropdownButtons[0].menuButtonPopUp.disabled = true;
			DataDirector.instance.SettingValueSet(DataDirector.Setting.PopupCosmeticsResetAll, 1);
			DataDirector.instance.SaveSettings();
		}
	}

	public void ResetBodyButton()
	{
		if (MenuManager.instance.currentMenuPageIndex != MenuPageIndex.Cosmetics)
		{
			return;
		}
		TriggerClickAnimationsPopup(resetPopup.dropdownButtons[1].GetComponentInChildren<SemiUI>(), isToggle: false);
		List<SemiFunc.CosmeticType> list = (from x in MetaManager.instance.cosmeticTypeAssets
			where !x.meshSwitch
			select x.type).ToList();
		foreach (int item in MetaManager.instance.cosmeticEquipped.ToList())
		{
			if (item >= 0 && item < MetaManager.instance.cosmeticAssets.Count)
			{
				CosmeticAsset cosmeticAsset = MetaManager.instance.cosmeticAssets[item];
				if ((bool)cosmeticAsset && !list.Contains(cosmeticAsset.type))
				{
					MetaManager.instance.CosmeticUnequip(cosmeticAsset, _isPreview: false);
					shouldSave = true;
				}
			}
		}
		for (int num = 0; num < MetaManager.instance.colorsEquipped.Length; num++)
		{
			if (!list.Contains((SemiFunc.CosmeticType)num))
			{
				MetaManager.instance.CosmeticColorSet(num, 0);
				shouldSave = true;
			}
		}
		MetaManager.instance.CosmeticPreviewSet(_state: false);
		MetaManager.instance.CosmeticPlayerUpdateLocal(_synced: false);
		if (!resetPopup.dropdownButtons[1].menuButtonPopUp.disabled)
		{
			resetPopup.dropdownButtons[1].menuButtonPopUp.disabled = true;
			DataDirector.instance.SettingValueSet(DataDirector.Setting.PopupCosmeticsResetBody, 1);
			DataDirector.instance.SaveSettings();
		}
	}

	public void ResetCosmeticsButton()
	{
		if (MenuManager.instance.currentMenuPageIndex != MenuPageIndex.Cosmetics)
		{
			return;
		}
		TriggerClickAnimationsPopup(resetPopup.dropdownButtons[2].GetComponentInChildren<SemiUI>(), isToggle: false);
		List<SemiFunc.CosmeticType> list = (from x in MetaManager.instance.cosmeticTypeAssets
			where x.meshSwitch
			select x.type).ToList();
		foreach (int item in MetaManager.instance.cosmeticEquipped.ToList())
		{
			if (item >= 0 && item < MetaManager.instance.cosmeticAssets.Count)
			{
				CosmeticAsset cosmeticAsset = MetaManager.instance.cosmeticAssets[item];
				if ((bool)cosmeticAsset && !list.Contains(cosmeticAsset.type))
				{
					MetaManager.instance.CosmeticUnequip(cosmeticAsset, _isPreview: false);
					shouldSave = true;
				}
			}
		}
		for (int num = 0; num < MetaManager.instance.colorsEquipped.Length; num++)
		{
			if (!list.Contains((SemiFunc.CosmeticType)num))
			{
				MetaManager.instance.CosmeticColorSet(num, 0);
				shouldSave = true;
			}
		}
		MetaManager.instance.CosmeticPreviewSet(_state: false);
		MetaManager.instance.CosmeticPlayerUpdateLocal(_synced: false);
		if (!resetPopup.dropdownButtons[2].menuButtonPopUp.disabled)
		{
			resetPopup.dropdownButtons[2].menuButtonPopUp.disabled = true;
			DataDirector.instance.SettingValueSet(DataDirector.Setting.PopupCosmeticsResetCosmetics, 1);
			DataDirector.instance.SaveSettings();
		}
	}

	private void TriggerClickAnimationsPopup(SemiUI _semiUI, bool isToggle)
	{
		if (isToggle)
		{
			_semiUI.SemiUISpringScale(-0.3f, 2f, 0.25f);
		}
		else
		{
			_semiUI.SemiUISpringScale(-0.3f, 2f, 0.25f);
		}
	}
}
