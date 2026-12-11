using TMPro;
using UnityEngine;

public class ShopCostUI : SemiUI
{
	public static ShopCostUI instance;

	private TextMeshProUGUI Text;

	public int animatedValue;

	private Color originalColor;

	private int currentValue;

	private int prevValue;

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
		originalColor = Text.color;
	}

	protected override void Update()
	{
		base.Update();
		if (SemiFunc.RunIsShop())
		{
			int num = SemiFunc.ShopGetTotalCost();
			string text = SemiFunc.DollarGetString(num);
			if (num > 0)
			{
				string text2 = "-$" + text + "K";
				if (Text.text != text2)
				{
					Text.text = text2;
				}
				if (Text.color != originalColor)
				{
					Text.color = originalColor;
				}
			}
			else
			{
				Hide();
			}
			currentValue = num;
			if (currentValue != prevValue)
			{
				Color color = Color.white;
				if (currentValue > prevValue)
				{
					color = Color.red;
				}
				SemiUISpringShakeY(20f, 10f, 0.3f);
				SemiUITextFlashColor(color, 0.2f);
				SemiUISpringScale(0.4f, 5f, 0.2f);
				prevValue = currentValue;
			}
		}
		if (!SemiFunc.RunIsShop())
		{
			Hide();
		}
		if (CurrencyUI.instance.showTimer > 0f && ((CosmeticWorldObjectUI.instance.showTimer > 0f && CosmeticWorldObjectUI.instance.elements.Count > 0) || ShopIncreaseUI.instance.showTimer > 0f))
		{
			SemiUIScoot(new Vector2(0f, -30f));
		}
		if (showTimer > 0f && SemiFunc.RunIsLevel())
		{
			string text3 = $"+${animatedValue}K";
			if (Text.text != text3)
			{
				Text.text = text3;
			}
			if (Text.color != Color.green)
			{
				Text.color = Color.green;
			}
		}
	}
}
