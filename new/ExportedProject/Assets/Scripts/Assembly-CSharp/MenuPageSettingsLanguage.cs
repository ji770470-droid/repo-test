using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using UnityEngine.Events;

public class MenuPageSettingsLanguage : MonoBehaviourPunCallbacks
{
	public MenuElementLanguage languagePrefab;

	public RectTransform languageListBox;

	public float languageListHeaderHeight = 31f;

	public float languageListPadding = 8f;

	public float languageListSpacing = 8f;

	public LocalizedAsset ttsSameAsLanguageLabel;

	private MenuPage menuPage;

	private MenuSlider ttsLanguageSlider;

	private readonly List<LocaleAsset> ttsLocales = new List<LocaleAsset>();

	private void Awake()
	{
		ttsLanguageSlider = GetComponentInChildren<MenuSlider>();
		if (!ttsLanguageSlider)
		{
			return;
		}
		LocaleAsset localeAsset = LocalizationManager.instance.TTSLocaleGet();
		int num = 0;
		ttsLanguageSlider.customOptions.Clear();
		ttsLocales.Add(null);
		ttsLanguageSlider.customOptions.Add(new MenuSlider.CustomOption
		{
			customOptionText = "Match language",
			maxTextLength = int.MaxValue,
			onOption = new UnityEvent()
		});
		foreach (var (_, localeAsset3) in LocalizationManager.instance.Locales)
		{
			if (localeAsset3.Enabled)
			{
				if (localeAsset3 == localeAsset)
				{
					num = ttsLocales.Count;
				}
				ttsLocales.Add(localeAsset3);
				ttsLanguageSlider.customOptions.Add(new MenuSlider.CustomOption
				{
					customOptionText = localeAsset3.NativeName,
					maxTextLength = int.MaxValue,
					rightToLeft = localeAsset3.RightToLeft,
					onOption = new UnityEvent()
				});
			}
		}
		ttsLanguageSlider.settingsValue = (float)num * 0.01f;
		ttsLanguageSlider.prevCurrentValue = num;
		ttsLanguageSlider.onChange.AddListener(TTSLanguageChanged);
		RefreshTTSLabels();
		LocalizationManager.instance.AddLocalizationChangedCallback(RefreshTTSLabels);
	}

	private void OnDestroy()
	{
		if ((bool)LocalizationManager.instance)
		{
			LocalizationManager.instance.RemoveLocalizationChangedCallback(RefreshTTSLabels);
		}
	}

	private void RefreshTTSLabels()
	{
		if ((bool)ttsLanguageSlider)
		{
			MenuSlider.CustomOption customOption = ttsLanguageSlider.customOptions[0];
			customOption.customOptionText = ttsSameAsLanguageLabel?.GetLocalizedString() ?? "Match Language";
			customOption.rightToLeft = (bool)ttsSameAsLanguageLabel && ttsSameAsLanguageLabel.IsRightToLeft();
			if (ttsLanguageSlider.currentValue == 0)
			{
				ttsLanguageSlider.segmentText.text = customOption.customOptionText;
				ttsLanguageSlider.segmentText.isRightToLeftText = customOption.rightToLeft;
			}
		}
	}

	private void TTSLanguageChanged()
	{
		int currentValue = ttsLanguageSlider.currentValue;
		if (currentValue >= 0 && currentValue < ttsLocales.Count)
		{
			LocalizationManager.instance.SwitchTTSLocale(ttsLocales[currentValue]);
		}
	}

	private void Start()
	{
		menuPage = GetComponent<MenuPage>();
		UpdateLanguageList();
		MenuScrollBox componentInChildren = GetComponentInChildren<MenuScrollBox>();
		if ((bool)componentInChildren)
		{
			componentInChildren.RecalculateScrollHeight();
		}
		StartCoroutine(WireNavigationWhenSettled());
	}

	private IEnumerator WireNavigationWhenSettled()
	{
		yield return new WaitUntil(() => menuPage.currentPageState == MenuPage.PageState.Active);
		menuPage.WireVerticalNavigation();
		MenuPage.WireColumnCrossNavigation(MenuPageSettings.instance ? MenuPageSettings.instance.menuPage : null, menuPage, MenuPageSettings.instance ? MenuPageSettings.instance.selectedTab : null);
		menuPage.FocusFirstSelectableForGamepad();
	}

	private void UpdateLanguageList()
	{
		float x = languageListBox.rect.width - languageListPadding * 2f;
		float num = 0f - languageListHeaderHeight;
		foreach (var (_, localeAsset2) in LocalizationManager.instance.Locales)
		{
			if (localeAsset2.Enabled)
			{
				MenuElementLanguage menuElementLanguage = Object.Instantiate(languagePrefab, languageListBox);
				RectTransform rectTransform = (RectTransform)menuElementLanguage.transform;
				Vector2 vector = (rectTransform.pivot = new Vector2(0f, 1f));
				Vector2 anchorMin = (rectTransform.anchorMax = vector);
				rectTransform.anchorMin = anchorMin;
				rectTransform.sizeDelta = new Vector2(x, rectTransform.sizeDelta.y);
				rectTransform.anchoredPosition = new Vector2(languageListPadding, num);
				num -= rectTransform.sizeDelta.y + languageListSpacing;
				menuElementLanguage.parentPage = this;
				menuElementLanguage.textName.text = localeAsset2.NativeName;
				menuElementLanguage.textName.isRightToLeftText = localeAsset2.RightToLeft;
				menuElementLanguage.localeAsset = localeAsset2;
			}
		}
		languageListBox.sizeDelta = new Vector2(languageListBox.sizeDelta.x, 0f - num - languageListSpacing + languageListPadding);
	}

	public static void PickLanguage(LocaleAsset _locale)
	{
		if (!(LocalizationManager.instance.ActiveLocale == _locale))
		{
			LocalizationManager.instance.SwitchLocale(_locale);
		}
	}
}
