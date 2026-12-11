using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class MenuButtonColor : MonoBehaviour
{
	internal int colorID;

	internal SemiColor color;

	private MenuButton menuButton;

	private MenuPageColor menuPageColor;

	private MenuPage parentPage;

	private bool buttonClicked;

	private bool buttonHovered;

	private void Awake()
	{
		parentPage = GetComponentInParent<MenuPage>();
		menuButton = GetComponent<MenuButton>();
		menuPageColor = GetComponentInParent<MenuPageColor>();
	}

	private void Start()
	{
		color = MetaManager.instance.colors[colorID];
		StartCoroutine(LateStart());
	}

	private IEnumerator LateStart()
	{
		yield return new WaitForSeconds(0.1f);
		while (parentPage.currentPageState != MenuPage.PageState.Active)
		{
			yield return new WaitForSeconds(0.1f);
		}
		if (colorID == menuPageColor.SelectedColorIDGet())
		{
			menuPageColor.SetColor(colorID, GetComponent<RectTransform>());
		}
	}

	private void Update()
	{
		if (buttonHovered != menuButton.hovering && !menuButton.disabled && menuPageColor.colorHoverCooldown <= 0f)
		{
			buttonHovered = menuButton.hovering;
			if (buttonHovered)
			{
				menuPageColor.hoveredColorButton = this;
				menuPageColor.colorHoverCooldown = 0.2f;
			}
			else if (menuPageColor.hoveredColorButton == this)
			{
				menuPageColor.hoveredColorButton = null;
			}
		}
		if (menuButton.clicked)
		{
			if (buttonClicked)
			{
				return;
			}
			buttonClicked = true;
			menuPageColor.SetColor(colorID, GetComponent<RectTransform>());
			bool flag = false;
			if (menuPageColor.colorKey != -1)
			{
				MetaManager.instance.CosmeticColorSet(menuPageColor.colorKey, colorID);
				flag = true;
			}
			else
			{
				List<SemiFunc.CosmeticType> list = new List<SemiFunc.CosmeticType>();
				if (menuPageColor.pageMode == MenuPageColor.ColorPageType.Cosmetics)
				{
					list = (from x in MetaManager.instance.cosmeticTypeAssets
						where x.meshSwitch
						select x.type).ToList();
				}
				else if (menuPageColor.pageMode == MenuPageColor.ColorPageType.Body)
				{
					list = (from x in MetaManager.instance.cosmeticTypeAssets
						where !x.meshSwitch
						select x.type).ToList();
				}
				for (int num = 0; num < MetaManager.instance.colorsEquipped.Length; num++)
				{
					if (!list.Contains((SemiFunc.CosmeticType)num))
					{
						MetaManager.instance.CosmeticColorSet(num, colorID);
						flag = true;
					}
				}
			}
			if (flag)
			{
				MenuPageCosmetics component = menuPageColor.menuPage.pageUnderThisPage.GetComponent<MenuPageCosmetics>();
				if ((bool)component)
				{
					component.shouldSave = true;
				}
			}
			MetaManager.instance.colorsPreviewEnabled = false;
			MetaManager.instance.CosmeticPlayerUpdateLocal(_synced: false);
		}
		else if (buttonClicked)
		{
			buttonClicked = false;
		}
	}

	private void OnDestroy()
	{
		if (menuPageColor.hoveredColorButton == this)
		{
			menuPageColor.hoveredColorButton = null;
		}
	}

	private void OnGUI()
	{
		if (Application.isEditor && buttonHovered && Input.GetKey(KeyCode.LeftControl))
		{
			Vector2 vector = Input.mousePosition;
			vector.y = (float)Screen.height - vector.y;
			if ((bool)color)
			{
				Vector2 vector2 = GUI.skin.label.CalcSize(new GUIContent(color.name));
				Rect position = new Rect(vector.x + 10f, vector.y + 10f, vector2.x + 6f, vector2.y + 6f);
				GUIStyle gUIStyle = new GUIStyle();
				gUIStyle.normal.background = Texture2D.whiteTexture;
				Color obj = GUI.color;
				GUI.color = new Color(0f, 0f, 0f, 0.8f);
				GUI.Box(position, GUIContent.none, gUIStyle);
				GUI.color = obj;
				GUI.Label(new Rect(position.x + 3f, position.y + 3f, vector2.x, vector2.y), color.name);
			}
		}
	}
}
