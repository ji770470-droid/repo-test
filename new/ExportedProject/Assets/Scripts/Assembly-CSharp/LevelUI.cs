using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LevelUI : SemiUI
{
	public static LevelUI instance;

	[Space]
	public RectTransform transformOffset;

	[Space]
	public TextMeshProUGUI textNumber;

	[Space]
	public GameObject objectMoon;

	public TextMeshProUGUI textMoon;

	public RawImage iconMoon;

	private int moonLevel;

	private bool fetch = true;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	protected override void Start()
	{
		base.Start();
		instance = this;
		if ((bool)LocalizationManager.instance)
		{
			LocalizationManager.instance.AddLocalizationChangedCallback(LocalizationRefresh);
		}
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		if ((bool)LocalizationManager.instance)
		{
			LocalizationManager.instance.RemoveLocalizationChangedCallback(LocalizationRefresh);
		}
	}

	protected override void Update()
	{
		base.Update();
		Hide();
		if (fetch && showTimer > 0f)
		{
			fetch = false;
			string text = ColorUtility.ToHtmlStringRGB(SemiFunc.ColorDifficultyGet(1f, 20f, (float)RunManager.instance.levelsCompleted + 1f));
			textNumber.text = "<color=#" + text + ">" + (RunManager.instance.levelsCompleted + 1) + "</color>";
			int value = RunManager.instance.CalculateMoonLevel(RunManager.instance.levelsCompleted);
			value = (moonLevel = Mathf.Clamp(value, 0, RunManager.instance.moons.Count));
			if (value > 0)
			{
				objectMoon.SetActive(value: true);
				textMoon.text = RunManager.instance.MoonGetName(value);
				iconMoon.texture = RunManager.instance.MoonGetIcon(value);
			}
			else
			{
				transformOffset.localPosition = new Vector3(0f, -50f, 0f);
				objectMoon.SetActive(value: false);
			}
		}
	}

	private void LocalizationRefresh()
	{
		textMoon.text = RunManager.instance.MoonGetName(moonLevel);
	}
}
