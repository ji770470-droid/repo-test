using System.Collections.Generic;
using UnityEngine;

public class CosmeticWorldObjectUI : SemiUI
{
	public static CosmeticWorldObjectUI instance;

	[Space(20f)]
	public GameObject elementPrefab;

	internal List<CosmeticWorldObjectUIElement> elements = new List<CosmeticWorldObjectUIElement>();

	public float elementSpacing;

	public Sound soundAdded;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	protected override void Start()
	{
		base.Start();
		instance = this;
	}

	protected override void Update()
	{
		base.Update();
		Hide();
		if (CurrencyUI.instance.showTimer > 0f)
		{
			SemiUIScoot(new Vector2(0f, -35f));
		}
	}

	public void Add(SemiFunc.Rarity _rarity)
	{
		CosmeticWorldObjectUIElement component = Object.Instantiate(elementPrefab, base.transform).GetComponent<CosmeticWorldObjectUIElement>();
		component.Setup(_rarity, elements.Count);
		elements.Add(component);
		soundAdded.Play(base.transform.position);
	}
}
