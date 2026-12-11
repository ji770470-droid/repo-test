using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class MenuPageColor : MonoBehaviour
{
	public enum ColorPageType
	{
		All = 0,
		Cosmetics = 1,
		Body = 2
	}

	public GameObject colorButtonPrefab;

	public RectTransform colorButtonHolder;

	public MenuColorSelected menuColorSelected;

	public MenuButtonColor hoveredColorButton;

	internal MenuPage menuPage;

	public ColorPageType pageMode;

	public int colorKey = -1;

	private PlayerExpression playerExpression;

	internal float colorHoverCooldown;

	private void Start()
	{
		menuPage = GetComponent<MenuPage>();
		List<SemiColor> list = MetaManager.instance.colors.OrderBy((SemiColor x) => MetaManager.instance.colorsUIOrder.IndexOf(x)).ToList();
		int num = 0;
		int num2 = 0;
		List<MenuSelectableElement> list2 = new List<MenuSelectableElement>();
		List<Vector2Int> list3 = new List<Vector2Int>();
		int num3 = SelectedColorIDGet();
		MenuSelectableElement menuSelectableElement = null;
		int num4 = 0;
		int num5 = 0;
		for (int num6 = 0; num6 < list.Count; num6++)
		{
			GameObject obj = Object.Instantiate(colorButtonPrefab, colorButtonHolder);
			MenuButtonColor component = obj.GetComponent<MenuButtonColor>();
			component.colorID = MetaManager.instance.colors.IndexOf(list[num6]);
			component.color = list[num6];
			MenuButton component2 = obj.GetComponent<MenuButton>();
			component2.colorNormal = list[num6].color + Color.black * 0.5f;
			component2.colorHover = list[num6].color;
			component2.colorClick = list[num6].color + Color.white * 0.95f;
			RectTransform component3 = obj.GetComponent<RectTransform>();
			component3.SetSiblingIndex(0);
			component3.anchoredPosition = new Vector2(num, 224 + num2);
			list2.Add(component2.menuSelectableElement);
			list3.Add(new Vector2Int(num4, num5));
			if (component.colorID == num3)
			{
				menuSelectableElement = component2.menuSelectableElement;
			}
			num += 38;
			num4++;
			if ((float)num > colorButtonHolder.rect.width)
			{
				num = 0;
				num2 -= 30;
				num4 = 0;
				num5++;
			}
		}
		Object.Destroy(colorButtonPrefab);
		SetupGridNavigation(list2, list3);
		if (!menuSelectableElement)
		{
			menuSelectableElement = list2.FirstOrDefault((MenuSelectableElement x) => x);
		}
		if ((bool)menuSelectableElement)
		{
			MenuManager.instance.lastHoverMenuID = menuSelectableElement.menuID;
		}
		MenuPageCosmetics component4 = menuPage.pageUnderThisPage.GetComponent<MenuPageCosmetics>();
		if ((bool)component4 && (bool)component4.menuPage && (bool)component4.menuPage.playerAvatarMenu && (bool)component4.menuPage.playerAvatarMenu.playerVisuals)
		{
			playerExpression = component4.menuPage.playerAvatarMenu.playerExpression;
			if (colorKey == 13)
			{
				component4.SetGrabberActive(_state: true);
			}
		}
		if ((bool)component4 && (bool)component4.menuScrollBox)
		{
			component4.menuScrollBox.scrollKeybindsDisabled = true;
		}
	}

	public int SelectedColorIDGet()
	{
		if (colorKey != -1)
		{
			return MetaManager.instance.colorsEquipped[colorKey];
		}
		List<SemiFunc.CosmeticType> list = new List<SemiFunc.CosmeticType>();
		if (pageMode == ColorPageType.Cosmetics)
		{
			list = (from x in MetaManager.instance.cosmeticTypeAssets
				where x.meshSwitch
				select x.type).ToList();
		}
		else if (pageMode == ColorPageType.Body)
		{
			list = (from x in MetaManager.instance.cosmeticTypeAssets
				where !x.meshSwitch
				select x.type).ToList();
		}
		int num = -1;
		for (int num2 = 0; num2 < MetaManager.instance.colorsEquipped.Length; num2++)
		{
			if (!list.Contains((SemiFunc.CosmeticType)num2))
			{
				int num3 = MetaManager.instance.colorsEquipped[num2];
				if (num == -1)
				{
					num = num3;
				}
				else if (num != num3)
				{
					return -1;
				}
			}
		}
		return num;
	}

	private void SetupGridNavigation(List<MenuSelectableElement> elements, List<Vector2Int> positions)
	{
		Dictionary<Vector2Int, MenuSelectableElement> grid = new Dictionary<Vector2Int, MenuSelectableElement>();
		for (int i = 0; i < elements.Count; i++)
		{
			if (elements[i] != null)
			{
				grid[positions[i]] = elements[i];
			}
		}
		MenuButton menuButton = null;
		for (int j = 0; j < base.transform.childCount; j++)
		{
			Transform child = base.transform.GetChild(j);
			if (!(child == colorButtonHolder.transform) && !(child.gameObject == colorButtonPrefab))
			{
				menuButton = child.GetComponent<MenuButton>();
				if (menuButton != null)
				{
					break;
				}
			}
		}
		MenuSelectableElement menuSelectableElement = ((menuButton != null) ? menuButton.menuSelectableElement : null);
		for (int k = 0; k < elements.Count; k++)
		{
			MenuSelectableElement menuSelectableElement2 = elements[k];
			if (!(menuSelectableElement2 == null))
			{
				Vector2Int vector2Int = positions[k];
				menuSelectableElement2.navigation = new Navigation
				{
					mode = Navigation.Mode.Explicit,
					selectOnUp = Lookup(vector2Int.x, vector2Int.y - 1),
					selectOnDown = (Lookup(vector2Int.x, vector2Int.y + 1) ?? menuSelectableElement),
					selectOnLeft = Lookup(vector2Int.x - 1, vector2Int.y),
					selectOnRight = Lookup(vector2Int.x + 1, vector2Int.y)
				};
			}
		}
		if (menuSelectableElement != null && positions.Count > 0)
		{
			int r = positions.Max((Vector2Int p) => p.y);
			MenuSelectableElement selectOnUp = Lookup(0, r) ?? elements.LastOrDefault((MenuSelectableElement menuSelectableElement3) => menuSelectableElement3 != null);
			menuSelectableElement.navigation = new Navigation
			{
				mode = Navigation.Mode.Explicit,
				selectOnUp = selectOnUp,
				selectOnDown = null,
				selectOnLeft = null,
				selectOnRight = null
			};
		}
		MenuSelectableElement Lookup(int x, int y)
		{
			if (!grid.TryGetValue(new Vector2Int(x, y), out var value))
			{
				return null;
			}
			return value;
		}
	}

	private void Update()
	{
		if (colorHoverCooldown > 0f)
		{
			colorHoverCooldown -= Time.deltaTime;
		}
		if ((bool)playerExpression && (colorKey == 15 || colorKey == 14))
		{
			playerExpression.OverrideExpressionSet(3, 100f);
		}
		if (SemiFunc.InputDown(InputKey.Back) && MenuManager.instance.currentMenuPageIndex == MenuPageIndex.Color)
		{
			ConfirmButton();
		}
	}

	private void OnDestroy()
	{
		if (!menuPage.pageUnderThisPage || menuPage.pageUnderThisPage.menuPageIndex != MenuPageIndex.Cosmetics)
		{
			return;
		}
		MetaManager.instance.colorsPreviewEnabled = false;
		MenuPageCosmetics component = menuPage.pageUnderThisPage.GetComponent<MenuPageCosmetics>();
		if (!component)
		{
			return;
		}
		component.HideAvatarControls(_state: false);
		if ((bool)component.menuPage && (bool)component.menuPage.playerAvatarMenu && (bool)component.menuPage.playerAvatarMenu.playerVisuals)
		{
			component.menuPage.playerAvatarMenu.playerCosmetics.SetupColors(_synced: false);
			if (colorKey == 13)
			{
				component.SetGrabberActive(component.selectedSubCategory == SemiFunc.CosmeticType.GrabberMesh);
			}
		}
		if ((bool)component.menuScrollBox)
		{
			component.menuScrollBox.scrollKeybindsDisabled = false;
		}
	}

	public void SetColor(int colorID, RectTransform buttonTransform)
	{
		MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Confirm);
		menuColorSelected.gameObject.SetActive(value: true);
		Vector3 position = buttonTransform.position + new Vector3(buttonTransform.rect.width / 2f, buttonTransform.rect.height / 2f, 0f);
		menuColorSelected.SetColor(MetaManager.instance.colors[colorID].color, position);
	}

	public void ConfirmButton()
	{
		MenuManager.instance.PageReactivatePageUnderThisPage(menuPage);
		MenuManager.instance.MenuEffectPopUpClose();
		menuPage.PageStateSet(MenuPage.PageState.Closing);
	}
}
