using TMPro;
using UnityEngine;

public class ShopIncreaseUI : SemiUI
{
	public static ShopIncreaseUI instance;

	private TextMeshProUGUI text;

	private int amount;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	protected override void Start()
	{
		base.Start();
		text = GetComponent<TextMeshProUGUI>();
		instance = this;
	}

	protected override void Update()
	{
		base.Update();
		Hide();
	}

	public void ShowIncrease(int _amount, float _time)
	{
		SemiUISpringShakeY(10f, 5f, 0.2f);
		SemiUITextFlashColor(Color.white, 0.2f);
		SemiUISpringScale(0.2f, 5f, 0.2f);
		if (showTimer > 0f)
		{
			amount += _amount;
		}
		else
		{
			amount = _amount;
		}
		text.text = "+$" + amount + "K";
		Show();
		showTimer = _time;
	}
}
