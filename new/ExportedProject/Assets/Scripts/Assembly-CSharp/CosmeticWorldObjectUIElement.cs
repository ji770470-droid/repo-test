using UnityEngine;
using UnityEngine.UI;

public class CosmeticWorldObjectUIElement : MonoBehaviour
{
	private RectTransform rectTransform;

	private RawImage rawImage;

	private int index;

	private SemiFunc.Rarity rarity;

	public Color colorCommon;

	public Color colorUncommon;

	public Color colorRare;

	public Color colorUltraRare;

	[Space]
	public SpringFloat springX;

	public SpringFloat springY;

	private bool initialized;

	private void Awake()
	{
		rectTransform = GetComponent<RectTransform>();
		rawImage = GetComponent<RawImage>();
		rawImage.enabled = false;
	}

	private void Update()
	{
		float elementSpacing = CosmeticWorldObjectUI.instance.elementSpacing;
		float num = (0f - (float)CosmeticWorldObjectUI.instance.elements.Count * elementSpacing) / 2f + elementSpacing / 2f + (float)index * elementSpacing;
		float targetFloat = 0f;
		if (!initialized)
		{
			springX.lastPosition = num;
			springY.lastPosition = 100f;
			rawImage.enabled = true;
			initialized = true;
		}
		float deltaTime = 2f * Time.deltaTime;
		rectTransform.anchoredPosition = new Vector3(SemiFunc.SpringFloatGet(springX, num, deltaTime), SemiFunc.SpringFloatGet(springY, targetFloat, deltaTime), 0f);
	}

	public void Setup(SemiFunc.Rarity _rarity, int _index)
	{
		index = _index;
		rarity = _rarity;
		switch (rarity)
		{
		case SemiFunc.Rarity.Common:
			rawImage.color = colorCommon;
			break;
		case SemiFunc.Rarity.Uncommon:
			rawImage.color = colorUncommon;
			break;
		case SemiFunc.Rarity.Rare:
			rawImage.color = colorRare;
			break;
		case SemiFunc.Rarity.UltraRare:
			rawImage.color = colorUltraRare;
			break;
		}
	}
}
