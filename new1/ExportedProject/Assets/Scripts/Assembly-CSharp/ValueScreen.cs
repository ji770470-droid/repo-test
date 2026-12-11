using TMPro;
using UnityEngine;

public class ValueScreen : MonoBehaviour
{
	public TextMeshPro displayText;

	public Sound soundValueIncrease;

	public Sound soundValueDecrease;

	private Color originalColor;

	private int valuePrevious;

	private int valueCurrent;

	private float updateEffectTimer;

	private bool valueDecreased;

	private bool resetText;

	private bool thirtyFPSUpdate;

	private float thirtyFPSUpdateTimer;

	private void Start()
	{
		originalColor = displayText.color;
	}

	private void OnEnable()
	{
		LocalizationManager.instance.AddLocalizationChangedCallback(OnLocaleChanged);
	}

	private void OnDisable()
	{
		LocalizationManager.instance.RemoveLocalizationChangedCallback(OnLocaleChanged);
	}

	private void OnLocaleChanged()
	{
		updateEffectTimer = 0.3f;
	}

	private void Update()
	{
		ThirtyFPS();
		DisplayLogic();
	}

	public void UpdateValue(int newValue)
	{
		valuePrevious = valueCurrent;
		valueCurrent = newValue;
		if (valuePrevious != valueCurrent)
		{
			updateEffectTimer = 0.3f;
			if (valueCurrent > valuePrevious)
			{
				valueDecreased = false;
				soundValueIncrease.Play(displayText.transform.position);
			}
			else
			{
				valueDecreased = true;
				soundValueDecrease.Play(displayText.transform.position);
			}
		}
	}

	private void ThirtyFPS()
	{
		if (thirtyFPSUpdateTimer > 0f)
		{
			thirtyFPSUpdateTimer -= Time.deltaTime;
			thirtyFPSUpdateTimer = Mathf.Max(0f, thirtyFPSUpdateTimer);
		}
		else
		{
			thirtyFPSUpdate = true;
			thirtyFPSUpdateTimer = 1f / 30f;
		}
	}

	private void DisplayLogic()
	{
		if (updateEffectTimer > 0f)
		{
			updateEffectTimer -= Time.deltaTime;
			updateEffectTimer = Mathf.Max(0f, updateEffectTimer);
			Color color = Color.white;
			if (valueDecreased)
			{
				color = Color.red;
			}
			displayText.color = color;
			if (thirtyFPSUpdate)
			{
				displayText.text = GlitchyText();
			}
			resetText = false;
		}
		else if (!resetText)
		{
			displayText.color = originalColor;
			SetValueText();
			resetText = true;
		}
		thirtyFPSUpdate = false;
	}

	private void SetValueText()
	{
		string text = "<color=#bd4300>$</color>";
		displayText.text = text + SemiFunc.DollarGetString(Mathf.Max(0, valueCurrent));
	}

	private string GlitchyText()
	{
		string text = "";
		for (int i = 0; i < 9; i++)
		{
			bool flag = false;
			if (Random.Range(0, 4) == 0 && i <= 5)
			{
				text += "TAX";
				i += 2;
				flag = true;
			}
			if (Random.Range(0, 3) == 0 && !flag)
			{
				text += "$";
				flag = true;
			}
			if (!flag)
			{
				text += Random.Range(0, 10);
			}
		}
		return text;
	}
}
