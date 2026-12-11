using TMPro;
using UnityEngine;

public class SpectateNameUI : SemiUI
{
	internal TextMeshProUGUI Text;

	public static SpectateNameUI instance;

	private string spectateName;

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
		Hide();
	}

	public void SetName(string name)
	{
		spectateName = name;
		Text.text = spectateName;
	}
}
