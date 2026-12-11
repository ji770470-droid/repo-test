using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MenuElementButtonCosmeticCategory : MonoBehaviour
{
	public enum ButtonType
	{
		Category = 0,
		SubCategory = 1,
		Presets = 2
	}

	internal CosmeticCategoryAsset category;

	internal SemiFunc.CosmeticType subCategory;

	public ButtonType buttonType;

	private MenuPageCosmetics menuPageCosmetics;

	private MenuButton menuButton;

	public Image bgMain;

	private MenuElementCosmeticHighlight highlightObj;

	private TextMeshProUGUI text;

	internal CanvasGroup canvasGroup;

	internal SemiUI semiUI;

	private bool wasHovering;

	private Color32 bgColorMain = new Color32(4, 73, 190, byte.MaxValue);

	private Color32 bgColorHover = Color.white;

	private Color32 bgColorSelected = Color.white;

	private Color32 textColorMain = Color.white;

	private Color32 textColorSelected = Color.black;

	private void Awake()
	{
		menuButton = GetComponent<MenuButton>();
		menuPageCosmetics = GetComponentInParent<MenuPageCosmetics>();
		text = GetComponentInChildren<TextMeshProUGUI>();
		highlightObj = GetComponentInChildren<MenuElementCosmeticHighlight>();
		canvasGroup = GetComponent<CanvasGroup>();
		semiUI = GetComponentInChildren<SemiUI>();
	}

	private void Start()
	{
		menuButton.ResizeToText();
		menuButton.customColors = true;
		if (buttonType == ButtonType.SubCategory)
		{
			textColorMain = Color.black;
			bgColorMain = new Color32(byte.MaxValue, 115, 0, byte.MaxValue);
		}
		menuButton.colorClick = AssetManager.instance.colorYellow;
		UpdateHighlight();
	}

	private void Update()
	{
		if (wasHovering != menuButton.hovering)
		{
			wasHovering = menuButton.hovering;
			if (wasHovering)
			{
				semiUI.SemiUISpringShakeY(5f, 2f, 0.25f);
			}
		}
		if (menuButton.hovering)
		{
			if (bgMain.color != bgColorHover)
			{
				bgMain.color = bgColorHover;
				menuButton.colorNormal = textColorSelected;
			}
			return;
		}
		Color color = bgColorMain;
		Color colorNormal = textColorMain;
		if (menuPageCosmetics.selectedTab == MenuPageCosmetics.CosmeticPageTab.Presets && buttonType == ButtonType.Presets)
		{
			color = bgColorSelected;
			colorNormal = textColorSelected;
		}
		else if (menuPageCosmetics.selectedTab == MenuPageCosmetics.CosmeticPageTab.Cosmetics)
		{
			if (buttonType == ButtonType.Category && menuPageCosmetics.selectedCategory == category)
			{
				color = bgColorSelected;
				colorNormal = textColorSelected;
			}
			else if (buttonType == ButtonType.SubCategory && menuPageCosmetics.stickyHeader.subCategory == subCategory)
			{
				color = bgColorSelected;
			}
		}
		if (bgMain.color != color)
		{
			bgMain.color = color;
		}
		menuButton.colorNormal = colorNormal;
	}

	public void ClickCategory()
	{
		if (!menuPageCosmetics || !menuPageCosmetics.subCategoriesReady)
		{
			return;
		}
		semiUI.SemiUISpringScale(0.1f, 2f, 0.2f);
		if (buttonType == ButtonType.Category)
		{
			if (menuPageCosmetics.selectedCategory != category || menuPageCosmetics.selectedTab != MenuPageCosmetics.CosmeticPageTab.Cosmetics)
			{
				menuPageCosmetics.selectedTab = MenuPageCosmetics.CosmeticPageTab.Cosmetics;
				menuPageCosmetics.SetCurrentCategory(category);
			}
		}
		else if (buttonType == ButtonType.SubCategory)
		{
			if (menuPageCosmetics.selectedTab == MenuPageCosmetics.CosmeticPageTab.Cosmetics)
			{
				menuPageCosmetics.SetCurrentSubCategory(subCategory);
			}
		}
		else
		{
			if (buttonType != ButtonType.Presets || menuPageCosmetics.selectedTab == MenuPageCosmetics.CosmeticPageTab.Presets)
			{
				return;
			}
			menuPageCosmetics.selectedTab = MenuPageCosmetics.CosmeticPageTab.Presets;
			menuPageCosmetics.RefreshScrollContent();
			foreach (Transform item in menuPageCosmetics.categoriesTransform)
			{
				MenuElementButtonCosmeticCategory component = item.GetComponent<MenuElementButtonCosmeticCategory>();
				if ((bool)component && component.buttonType == ButtonType.Presets)
				{
					menuPageCosmetics.categoriesHolder.ScrollToShow(item.GetComponent<RectTransform>());
					break;
				}
			}
		}
	}

	internal void UpdateHighlight()
	{
		if (!highlightObj)
		{
			return;
		}
		int num = 0;
		if (menuPageCosmetics.selectedTab == MenuPageCosmetics.CosmeticPageTab.Cosmetics && (buttonType == ButtonType.Category || buttonType == ButtonType.SubCategory))
		{
			for (int i = 0; i < MetaManager.instance.cosmeticAssets.Count; i++)
			{
				if (!MetaManager.instance.cosmeticHistory.Contains(i) && MetaManager.instance.cosmeticUnlocks.Contains(i))
				{
					CosmeticAsset cosmeticAsset = MetaManager.instance.cosmeticAssets[i];
					if ((bool)cosmeticAsset && cosmeticAsset.prefab.IsValid() && (buttonType != ButtonType.Category || category.typeList.Contains(cosmeticAsset.type)) && (buttonType != ButtonType.SubCategory || cosmeticAsset.type == subCategory))
					{
						num++;
					}
				}
			}
		}
		highlightObj.text.text = num.ToString();
	}
}
