using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class MenuTwoOptions : MonoBehaviour
{
	public string option1Text = "ON";

	public string option2Text = "OFF";

	[SerializeField]
	private MenuButton option1Button;

	[SerializeField]
	private MenuButton option2Button;

	public LocalizedAsset localizedOption1Text;

	public LocalizedAsset localizedOption2Text;

	public RectTransform optionsBox;

	public RectTransform optionsBoxBehind;

	public Vector3 targetPosition;

	public Vector3 targetScale;

	public DataDirector.Setting setting;

	public bool customEvents = true;

	public bool settingSet;

	public bool customFetch = true;

	public UnityEvent onOption1;

	public UnityEvent onOption2;

	public UnityEvent fetchSetting;

	public TextMeshProUGUI option1TextMesh;

	public TextMeshProUGUI option2TextMesh;

	public bool startSettingFetch = true;

	private bool fetchComplete;

	private bool option1Selected;

	public string settingName;

	public MenuButton currentButton
	{
		get
		{
			if (!settingSet)
			{
				return option2Button;
			}
			return option1Button;
		}
	}

	private void Start()
	{
		RefreshOptionTexts();
		if ((bool)LocalizationManager.instance)
		{
			LocalizationManager.instance.AddLocalizationChangedCallback(RefreshOptionTexts);
		}
		StartFetch();
		SetupOptionNavigation();
	}

	private void OnDestroy()
	{
		if ((bool)LocalizationManager.instance)
		{
			LocalizationManager.instance.RemoveLocalizationChangedCallback(RefreshOptionTexts);
		}
	}

	private void RefreshOptionTexts()
	{
		if ((bool)option1TextMesh)
		{
			option1TextMesh.text = localizedOption1Text?.GetLocalizedString() ?? option1Text;
			option1TextMesh.isRightToLeftText = (bool)localizedOption1Text && localizedOption1Text.IsRightToLeft();
		}
		if ((bool)option2TextMesh)
		{
			option2TextMesh.text = localizedOption2Text?.GetLocalizedString() ?? option2Text;
			option2TextMesh.isRightToLeftText = (bool)localizedOption2Text && localizedOption2Text.IsRightToLeft();
		}
	}

	private void SetupOptionNavigation()
	{
		MenuSelectableElement menuSelectableElement = (option1Button ? option1Button.menuSelectableElement : null);
		MenuSelectableElement menuSelectableElement2 = (option2Button ? option2Button.menuSelectableElement : null);
		if ((bool)menuSelectableElement && (bool)menuSelectableElement2)
		{
			if (menuSelectableElement.rectTransform.position.x > menuSelectableElement2.rectTransform.position.x)
			{
				MenuSelectableElement menuSelectableElement3 = menuSelectableElement2;
				MenuSelectableElement menuSelectableElement4 = menuSelectableElement;
				menuSelectableElement = menuSelectableElement3;
				menuSelectableElement2 = menuSelectableElement4;
			}
			Navigation navigation = menuSelectableElement.navigation;
			navigation.selectOnRight = menuSelectableElement2;
			menuSelectableElement.navigation = navigation;
			Navigation navigation2 = menuSelectableElement2.navigation;
			navigation2.selectOnLeft = menuSelectableElement;
			menuSelectableElement2.navigation = navigation2;
		}
	}

	internal MenuSelectableElement NearestOptionTo(Vector3 worldPosition)
	{
		MenuSelectableElement menuSelectableElement = (option1Button ? option1Button.menuSelectableElement : null);
		MenuSelectableElement menuSelectableElement2 = (option2Button ? option2Button.menuSelectableElement : null);
		if (!menuSelectableElement)
		{
			return menuSelectableElement2;
		}
		if (!menuSelectableElement2)
		{
			return menuSelectableElement;
		}
		float sqrMagnitude = (menuSelectableElement.rectTransform.position - worldPosition).sqrMagnitude;
		float sqrMagnitude2 = (menuSelectableElement2.rectTransform.position - worldPosition).sqrMagnitude;
		if (!(sqrMagnitude <= sqrMagnitude2))
		{
			return menuSelectableElement2;
		}
		return menuSelectableElement;
	}

	private void StartFetch()
	{
		fetchComplete = false;
		if (customEvents && customFetch)
		{
			fetchSetting.Invoke();
		}
		else
		{
			bool flag = DataDirector.instance.SettingValueFetch(setting) == 1;
			startSettingFetch = flag;
		}
		if (startSettingFetch)
		{
			OnOption1();
		}
		else
		{
			OnOption2();
		}
		fetchComplete = true;
	}

	private void OnValidate()
	{
		if (!SemiFunc.OnValidateCheck())
		{
			if ((bool)option1TextMesh)
			{
				option1TextMesh.text = option1Text;
			}
			if ((bool)option2TextMesh)
			{
				option2TextMesh.text = option2Text;
			}
			TextMeshProUGUI componentInChildren = GetComponentInChildren<TextMeshProUGUI>();
			if ((bool)componentInChildren && componentInChildren != option1TextMesh && componentInChildren != option2TextMesh)
			{
				componentInChildren.text = settingName;
			}
			base.gameObject.name = "Bool Setting - " + settingName;
		}
	}

	private void OnEnable()
	{
		StartFetch();
	}

	private void Update()
	{
		if ((bool)optionsBox)
		{
			optionsBox.localPosition = Vector3.Lerp(optionsBox.localPosition, targetPosition, 20f * Time.deltaTime);
			optionsBox.localScale = Vector3.Lerp(optionsBox.localScale, targetScale / 10f, 20f * Time.deltaTime);
			OptionsBoxBehindUpdate();
		}
	}

	private void OptionsBoxBehindUpdate()
	{
		optionsBoxBehind.localPosition = optionsBox.localPosition;
		optionsBoxBehind.localScale = optionsBox.localScale + new Vector3(0.2f, 0.2f, 0f);
	}

	public void SetTarget(Vector3 pos, Vector3 scale)
	{
		targetPosition = pos;
		targetScale = scale;
	}

	private float OptionBoxX(bool _option1)
	{
		bool flag = (bool)option1Button && (bool)option2Button && option1Button.transform.position.x > option2Button.transform.position.x;
		if (_option1 == flag)
		{
			return 217.5f;
		}
		return 142.5f;
	}

	public void OnOption1()
	{
		if (fetchComplete && option1Selected)
		{
			return;
		}
		option1Selected = true;
		SetTarget(new Vector3(OptionBoxX(_option1: true), 11.5f, 0f), new Vector3(73f, 21f, 1f));
		if (!fetchComplete)
		{
			return;
		}
		if (customEvents)
		{
			if (settingSet)
			{
				DataDirector.instance.SettingValueSet(setting, 1);
			}
			onOption1.Invoke();
		}
		else
		{
			DataDirector.instance.SettingValueSet(setting, 1);
		}
	}

	public void OnOption2()
	{
		if (fetchComplete && !option1Selected)
		{
			return;
		}
		option1Selected = false;
		SetTarget(new Vector3(OptionBoxX(_option1: false), 11.5f, 0f), new Vector3(73f, 21f, 1f));
		if (!fetchComplete)
		{
			return;
		}
		if (customEvents)
		{
			if (settingSet)
			{
				DataDirector.instance.SettingValueSet(setting, 0);
			}
			onOption2.Invoke();
		}
		else
		{
			DataDirector.instance.SettingValueSet(setting, 0);
		}
	}
}
