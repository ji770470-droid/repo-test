using TMPro;
using UnityEngine;

public class TextScreen : MonoBehaviour
{
	public TextMeshPro displayText;

	public Sound soundUpdate;

	public Sound soundValueIncrease;

	public Sound soundValueDecrease;

	private string textCurrent = "";

	private Color colorText;

	private Color colorTransition;

	private Color originalColor;

	private int valueCurrent;

	private int valuePrevious;

	private bool valueDecreased;

	private bool showingValue;

	private float updateEffectTimer;

	private bool resetText;

	private bool thirtyFPSUpdate;

	private float thirtyFPSUpdateTimer;

	private void Start()
	{
		originalColor = displayText.color;
	}

	private void Update()
	{
		ThirtyFPS();
		DisplayLogic();
	}

	public void UpdateText(string newText, Color textColor, Color transitionColor)
	{
		string text = textCurrent;
		bool flag = showingValue;
		textCurrent = newText;
		colorText = textColor;
		colorTransition = transitionColor;
		showingValue = false;
		if ((text != textCurrent) | flag)
		{
			resetText = false;
			updateEffectTimer = 0.3f;
			if (soundUpdate != null)
			{
				soundUpdate.Play(displayText.transform.position);
			}
		}
	}

	public void SetValue(int newValue)
	{
		bool flag = !showingValue;
		valuePrevious = valueCurrent;
		valueCurrent = newValue;
		showingValue = true;
		resetText = false;
		updateEffectTimer = 0.3f;
		if (valuePrevious != valueCurrent)
		{
			if (valueCurrent > valuePrevious)
			{
				valueDecreased = false;
				if (soundValueIncrease != null)
				{
					soundValueIncrease.Play(displayText.transform.position);
				}
			}
			else
			{
				valueDecreased = true;
				if (soundValueDecrease != null)
				{
					soundValueDecrease.Play(displayText.transform.position);
				}
			}
		}
		else if (flag && soundUpdate != null)
		{
			soundUpdate.Play(displayText.transform.position);
		}
	}

	public void ShowValue()
	{
		showingValue = true;
		updateEffectTimer = 0.3f;
		resetText = false;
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
			if (showingValue)
			{
				displayText.color = (valueDecreased ? Color.red : Color.white);
			}
			else
			{
				displayText.color = colorTransition;
			}
			if (thirtyFPSUpdate)
			{
				displayText.text = GlitchyText();
			}
			resetText = false;
		}
		else if (!resetText)
		{
			if (showingValue)
			{
				displayText.color = originalColor;
				SetValueText();
			}
			else
			{
				displayText.color = colorText;
				SetText();
			}
			resetText = true;
		}
		thirtyFPSUpdate = false;
	}

	private void SetText()
	{
		displayText.text = textCurrent;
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
