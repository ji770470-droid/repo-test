using TMPro;
using UnityEngine;

public class CurrencyUI : SemiUI
{
	public static CurrencyUI instance;

	private TextMeshProUGUI Text;

	private int prevHaulValue;

	private int currentHaulValue;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	protected override void Start()
	{
		base.Start();
		Text = GetComponent<TextMeshProUGUI>();
		instance = this;
	}

	protected override void Update()
	{
		base.Update();
		if (SemiFunc.RunIsLevel() || SemiFunc.RunIsTutorial() || SemiFunc.RunIsArena())
		{
			Hide();
		}
		if (!(showTimer > 0f))
		{
			return;
		}
		int value = (currentHaulValue = SemiFunc.StatGetRunCurrency());
		if (currentHaulValue != prevHaulValue)
		{
			Color color = Color.green;
			if (currentHaulValue < prevHaulValue)
			{
				color = Color.red;
			}
			SemiUISpringShakeY(20f, 10f, 0.3f);
			SemiUITextFlashColor(color, 0.2f);
			SemiUISpringScale(0.4f, 5f, 0.2f);
			prevHaulValue = currentHaulValue;
		}
		string text = SemiFunc.DollarGetString(value);
		Text.text = "$" + text + "K";
	}

	public void FetchCurrency()
	{
		string text = SemiFunc.DollarGetString(SemiFunc.StatGetRunCurrency());
		Text.text = "$" + text + "K";
	}
}
