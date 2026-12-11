using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MenuElementLanguage : MonoBehaviour
{
	private MenuElementHover menuElementHover;

	public TextMeshProUGUI textName;

	public RawImage border;

	public RawImage background;

	public MenuPageSettingsLanguage parentPage;

	public LocalizeChangedUI localizeChangedUI;

	private bool active;

	private bool hovering;

	private float clickTimer;

	private float clickCooldown;

	private Vector3 textOriginalPosition;

	private Color inactiveBorderColor;

	private static readonly Color activeBorderColor = new Color(1f, 141f / 255f, 0f);

	private static readonly Color sharedColor = new Color(1f / 51f, 56f / 255f, 123f / 255f);

	private static readonly Color inactiveBackgroundColor = Color.black;

	[Space]
	private float introLerp;

	internal LocaleAsset localeAsset;

	private void Start()
	{
		menuElementHover = GetComponent<MenuElementHover>();
		textOriginalPosition = textName.transform.localPosition;
	}

	private void Awake()
	{
		inactiveBorderColor = border.color;
		LocalizationManager.instance.AddLocalizationChangedCallback(LocalizationChanged);
	}

	private void OnDestroy()
	{
		if ((bool)LocalizationManager.instance)
		{
			LocalizationManager.instance.RemoveLocalizationChangedCallback(LocalizationChanged);
		}
	}

	private void LocalizationChanged()
	{
		if (localeAsset == LocalizationManager.instance.ActiveLocale)
		{
			localizeChangedUI.LocalizeChangedSpringShakeY();
		}
	}

	private void Update()
	{
		bool flag = localeAsset == LocalizationManager.instance.ActiveLocale;
		if (active != flag)
		{
			active = flag;
			if (active)
			{
				border.color = activeBorderColor;
				background.color = sharedColor;
			}
			else
			{
				border.color = inactiveBorderColor;
				background.color = inactiveBackgroundColor;
			}
		}
		if (menuElementHover.isHovering)
		{
			if (!hovering)
			{
				hovering = true;
				textName.transform.localPosition = textOriginalPosition + Vector3.up;
			}
			if (!menuElementHover.JustBecameCurrentTarget && clickCooldown <= 0f && SemiFunc.InputUIClick())
			{
				MenuPageSettingsLanguage.PickLanguage(localeAsset);
				MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Action, menuElementHover.parentPage);
				clickTimer = 0.2f;
				clickCooldown = 0.25f;
			}
		}
		else if (hovering)
		{
			hovering = false;
			textName.transform.localPosition = textOriginalPosition;
		}
		if (clickTimer > 0f)
		{
			clickTimer -= Time.deltaTime;
		}
		clickCooldown -= Time.deltaTime;
		textName.color = ((clickTimer > 0f) ? AssetManager.instance.colorYellow : (hovering ? Color.white : Color.gray));
	}
}
