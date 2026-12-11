using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MenuElementCosmeticSection : MonoBehaviour
{
	internal MenuPageCosmetics menuPageCosmetics;

	public TextMeshProUGUI headerText;

	internal CanvasGroup headerCanvasGroup;

	private SemiUI headerSemiUI;

	public Transform cosmeticListTransform;

	internal SemiFunc.CosmeticType subCategory;

	public MenuButton colorButton;

	public Image colorButtonIcon;

	private SemiUI colorButtonSemiUI;

	private bool colorButtonHovered;

	public MenuElementCosmeticButton unequipButton;

	internal List<int> cosmeticIndexes = new List<int>();

	internal MenuElementCosmeticHighlight highlightObj;

	private float nextShakeAllowedTime;

	private const float stickyShakeCooldown = 0.25f;

	public bool isStickyHeader;

	public RectTransform viewport;

	public RectTransform stickyRoot;

	internal int stickyCurrentIndex = -1;

	private RectMask2D viewPortRectMask;

	private string cachedHeaderText;

	private void Awake()
	{
		menuPageCosmetics = GetComponentInParent<MenuPageCosmetics>();
		highlightObj = GetComponentInChildren<MenuElementCosmeticHighlight>();
		headerCanvasGroup = headerText.transform.parent.GetComponent<CanvasGroup>();
		headerSemiUI = headerText.transform.parent.parent.GetComponent<SemiUI>();
		colorButtonSemiUI = colorButton.GetComponentInChildren<SemiUI>();
		if ((bool)viewport)
		{
			viewPortRectMask = viewport.GetComponent<RectMask2D>();
		}
		if (menuPageCosmetics.selectedTab != MenuPageCosmetics.CosmeticPageTab.Cosmetics)
		{
			unequipButton.gameObject.SetActive(value: false);
		}
	}

	private void Start()
	{
		UpdateColorButton(null, _initial: true);
		for (int i = 0; i < MetaManager.instance.cosmeticAssets.Count; i++)
		{
			CosmeticAsset cosmeticAsset = MetaManager.instance.cosmeticAssets[i];
			if ((bool)cosmeticAsset && cosmeticAsset.type == subCategory && cosmeticAsset.prefab.IsValid())
			{
				cosmeticIndexes.Add(i);
			}
		}
		UpdateHighlight();
	}

	private void Update()
	{
		if (colorButtonHovered != colorButton.hovering)
		{
			colorButtonHovered = colorButton.hovering;
			if (colorButtonHovered)
			{
				colorButtonSemiUI.SemiUISpringShakeY(5f, 2f, 0.25f);
			}
		}
	}

	private void LateUpdate()
	{
		if (isStickyHeader && menuPageCosmetics.subCategoriesReady)
		{
			RefreshImmediate();
		}
	}

	public void UpdateColorButton(CosmeticAsset _cosmeticAsset, bool _initial = false)
	{
		if (menuPageCosmetics.selectedTab != MenuPageCosmetics.CosmeticPageTab.Cosmetics)
		{
			colorButton.gameObject.SetActive(value: false);
			return;
		}
		if (!colorButton.gameObject.activeSelf)
		{
			colorButton.gameObject.SetActive(value: true);
		}
		bool flag = false;
		if ((bool)_cosmeticAsset)
		{
			flag = _cosmeticAsset.tintable;
		}
		else if ((bool)menuPageCosmetics.menuPage && (bool)menuPageCosmetics.menuPage.playerAvatarMenu)
		{
			foreach (PlayerMaterial playerMaterial in menuPageCosmetics.menuPage.playerAvatarMenu.playerCosmetics.playerMaterials)
			{
				if ((bool)playerMaterial && playerMaterial.cosmeticType == subCategory && (playerMaterial.tintable || ((bool)playerMaterial.cosmetic && (bool)playerMaterial.cosmetic.cosmeticAsset && playerMaterial.cosmetic.cosmeticAsset.tintable)))
				{
					flag = true;
					break;
				}
			}
		}
		Color color = (flag ? Color.white : new Color(0.2f, 0.2f, 0.2f, 1f));
		colorButtonIcon.color = color;
		if (colorButton.disabled != !flag && !_initial)
		{
			if (flag)
			{
				colorButtonSemiUI.SemiUISpringScale(0.3f, 1f, 0.25f);
			}
			else
			{
				colorButtonSemiUI.SemiUISpringScale(-0.3f, 1f, 0.25f);
			}
		}
		ColorButtonStateSet(colorButton, flag);
		if (menuPageCosmetics.selectedSubCategory == subCategory)
		{
			menuPageCosmetics.stickyHeader.colorButtonIcon.color = color;
			ColorButtonStateSet(menuPageCosmetics.stickyHeader.colorButton, flag);
		}
	}

	private static void ColorButtonStateSet(MenuButton _button, bool _state)
	{
		_button.disabled = !_state;
		if ((bool)_button.menuSelectableElement)
		{
			_button.menuSelectableElement.interactable = _state;
		}
	}

	public void ChangeColorButton()
	{
		colorButtonSemiUI.SemiUISpringScale(-0.3f, 1f, 0.25f);
		MenuManager.instance.PageOpenOnTop(MenuPageIndex.Color).GetComponent<MenuPageColor>().colorKey = (int)subCategory;
		menuPageCosmetics.HideAvatarControls(_state: true);
	}

	internal void UpdateHighlight()
	{
		if (!highlightObj)
		{
			return;
		}
		int num = 0;
		for (int i = 0; i < MetaManager.instance.cosmeticAssets.Count; i++)
		{
			if (!MetaManager.instance.cosmeticHistory.Contains(i) && MetaManager.instance.cosmeticUnlocks.Contains(i))
			{
				CosmeticAsset cosmeticAsset = MetaManager.instance.cosmeticAssets[i];
				if ((bool)cosmeticAsset && cosmeticAsset.type == subCategory && cosmeticAsset.prefab.IsValid())
				{
					num++;
				}
			}
		}
		highlightObj.text.text = num.ToString();
		if (menuPageCosmetics.selectedSubCategory == subCategory)
		{
			menuPageCosmetics.stickyHeader.highlightObj.text.text = highlightObj.text.text;
		}
	}

	public void SetSections()
	{
		stickyCurrentIndex = -1;
		RefreshImmediate();
	}

	private void RefreshImmediate()
	{
		if (!viewPortRectMask || !stickyRoot || !headerText || menuPageCosmetics.sections.Count == 0)
		{
			if ((bool)viewPortRectMask && viewPortRectMask.padding.w != 0f)
			{
				viewPortRectMask.padding = new Vector4(0f, 0f, 0f, 0f);
			}
			if ((bool)stickyRoot && stickyRoot.gameObject.activeSelf)
			{
				stickyRoot.gameObject.SetActive(value: false);
			}
			stickyCurrentIndex = -1;
			menuPageCosmetics.scrollGradientTopHidden = true;
			return;
		}
		int num = FindCurrentSectionIndex();
		if (num < 0)
		{
			if (viewPortRectMask.padding.w != 0f)
			{
				viewPortRectMask.padding = new Vector4(0f, 0f, 0f, 0f);
			}
			if (stickyRoot.gameObject.activeSelf)
			{
				stickyRoot.gameObject.SetActive(value: false);
			}
			stickyCurrentIndex = -1;
			menuPageCosmetics.scrollGradientTopHidden = true;
			return;
		}
		MenuElementCosmeticSection menuElementCosmeticSection = menuPageCosmetics.sections[num];
		if (!menuElementCosmeticSection || !menuElementCosmeticSection.headerText)
		{
			if (viewPortRectMask.padding.w != 0f)
			{
				viewPortRectMask.padding = new Vector4(0f, 0f, 0f, 0f);
			}
			if (stickyRoot.gameObject.activeSelf)
			{
				stickyRoot.gameObject.SetActive(value: false);
			}
			if (menuPageCosmetics.selectedTab == MenuPageCosmetics.CosmeticPageTab.Presets)
			{
				menuPageCosmetics.scrollGradientTopHidden = menuPageCosmetics.menuScrollBox.scrollAmount >= 0.999f;
			}
			else
			{
				menuPageCosmetics.scrollGradientTopHidden = true;
			}
			return;
		}
		int num2 = stickyCurrentIndex;
		if (num != stickyCurrentIndex)
		{
			menuPageCosmetics.SetCurrentSubCategory(menuPageCosmetics.sections[num].subCategory, _scrollPage: false, num2 == -1, num2 != -1);
		}
		else
		{
			menuPageCosmetics.TryShowCurrentSubCategoryButton();
		}
		Rect rect = viewport.rect;
		Vector3[] array = new Vector3[4];
		menuElementCosmeticSection.headerText.rectTransform.GetWorldCorners(array);
		if (viewport.InverseTransformPoint(array[1]).y <= rect.yMax)
		{
			if (stickyRoot.gameObject.activeSelf)
			{
				stickyRoot.gameObject.SetActive(value: false);
			}
		}
		else if (!stickyRoot.gameObject.activeSelf)
		{
			stickyRoot.gameObject.SetActive(value: true);
		}
		menuPageCosmetics.scrollGradientTopHidden = !stickyRoot.gameObject.activeSelf;
		foreach (MenuElementCosmeticSection section in menuPageCosmetics.sections)
		{
			if ((bool)section && (bool)section.headerText)
			{
				section.headerCanvasGroup.alpha = 1f;
			}
		}
		menuElementCosmeticSection.headerCanvasGroup.alpha = (stickyRoot.gameObject.activeSelf ? 0f : 1f);
		float num3 = (stickyRoot.gameObject.activeSelf ? stickyRoot.rect.height : 0f);
		if (viewPortRectMask.padding.w != num3)
		{
			viewPortRectMask.padding = new Vector4(0f, 0f, 0f, num3);
		}
		if ((bool)menuPageCosmetics.menuScrollBox)
		{
			menuPageCosmetics.menuScrollBox.topInset = num3;
		}
		if ((bool)highlightObj)
		{
			if (headerText.text != cachedHeaderText)
			{
				cachedHeaderText = headerText.text;
				headerText.ForceMeshUpdate();
			}
			highlightObj.rectTransform.anchoredPosition = new Vector2(headerText.rectTransform.anchoredPosition.x + headerText.textBounds.max.x + 15f, highlightObj.rectTransform.anchoredPosition.y);
		}
		if (num2 != stickyCurrentIndex && (num2 != -1 || stickyCurrentIndex != 0) && Time.unscaledTime >= nextShakeAllowedTime)
		{
			nextShakeAllowedTime = Time.unscaledTime + 0.25f;
			headerSemiUI.SemiUISpringShakeY(5f, 2f, 0.25f);
			menuElementCosmeticSection.headerSemiUI.SemiUISpringShakeY(5f, 2f, 0.25f);
		}
	}

	private int FindCurrentSectionIndex()
	{
		Rect rect = viewport.rect;
		int num = -1;
		float num2 = float.NegativeInfinity;
		for (int i = 0; i < menuPageCosmetics.sections.Count; i++)
		{
			MenuElementCosmeticSection menuElementCosmeticSection = menuPageCosmetics.sections[i];
			if (!menuElementCosmeticSection)
			{
				continue;
			}
			RectTransform rectTransform = menuElementCosmeticSection.transform as RectTransform;
			if ((bool)rectTransform)
			{
				Vector3[] array = new Vector3[4];
				rectTransform.GetWorldCorners(array);
				for (int j = 0; j < 4; j++)
				{
					array[j] = viewport.InverseTransformPoint(array[j]);
				}
				float y = array[0].y;
				float y2 = array[1].y;
				if (y2 >= rect.yMin && y <= rect.yMax && y2 > num2)
				{
					num2 = y2;
					num = i;
				}
			}
		}
		if (num == -1)
		{
			num = 0;
		}
		return num;
	}
}
