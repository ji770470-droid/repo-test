using System;
using TMPro;
using UnityEngine;

public class InventoryUI : SemiUI
{
	public static InventoryUI instance;

	[Space]
	public float minimumSlotSpacing = 40f;

	public float buttonPadding = 4f;

	public float maxBindingWidth = 36f;

	private InventorySpot[] inventorySpots;

	private TMP_Text[] bindingLabels;

	private float[] bindingFontSizes;

	private TMP_Text[] noItemLabels;

	private float[] noItemFontSizes;

	private string[] previousNoItems;

	private string[] previousBindings;

	private float[] slotPositionsX;

	private float slotCenterX;

	private float itemWidth;

	private InputDeviceType previousInputDevice;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
		LayoutSetup();
	}

	protected override void Start()
	{
		base.Start();
		uiText = null;
	}

	protected override void Update()
	{
		if (LevelGenerator.Instance.Generated)
		{
			base.Update();
			if (SemiFunc.RunIsShop())
			{
				Hide();
			}
		}
	}

	private void LateUpdate()
	{
		LayoutUpdate();
	}

	private void LayoutSetup()
	{
		inventorySpots = GetComponentsInChildren<InventorySpot>(includeInactive: true);
		Array.Sort(inventorySpots, (InventorySpot _a, InventorySpot _b) => _a.inventorySpotIndex.CompareTo(_b.inventorySpotIndex));
		bindingLabels = new TMP_Text[inventorySpots.Length];
		bindingFontSizes = new float[inventorySpots.Length];
		noItemLabels = new TMP_Text[inventorySpots.Length];
		noItemFontSizes = new float[inventorySpots.Length];
		previousNoItems = new string[inventorySpots.Length];
		previousBindings = new string[inventorySpots.Length];
		slotPositionsX = new float[inventorySpots.Length];
		for (int num = 0; num < inventorySpots.Length; num++)
		{
			InventorySpot inventorySpot = inventorySpots[num];
			slotPositionsX[num] = inventorySpot.transform.localPosition.x;
			slotCenterX += slotPositionsX[num];
			RectTransform rectTransform = (RectTransform)inventorySpot.transform;
			itemWidth = Mathf.Max(itemWidth, rectTransform.rect.width);
			InputGlyphText[] componentsInChildren = inventorySpot.GetComponentsInChildren<InputGlyphText>(includeInactive: true);
			foreach (InputGlyphText obj in componentsInChildren)
			{
				obj.compact = true;
				obj.Refresh();
				TMP_Text component = obj.GetComponent<TMP_Text>();
				if (component == inventorySpot.noItem)
				{
					noItemLabels[num] = component;
					noItemFontSizes[num] = component.fontSize;
					component.textWrappingMode = TextWrappingModes.NoWrap;
				}
				else if (!bindingLabels[num])
				{
					bindingLabels[num] = component;
					bindingFontSizes[num] = component.fontSize;
					component.textWrappingMode = TextWrappingModes.NoWrap;
				}
			}
		}
		if (inventorySpots.Length != 0)
		{
			slotCenterX /= inventorySpots.Length;
		}
	}

	private void LayoutUpdate()
	{
		if (inventorySpots == null || inventorySpots.Length == 0)
		{
			return;
		}
		bool flag = false;
		for (int i = 0; i < bindingLabels.Length; i++)
		{
			TMP_Text tMP_Text = bindingLabels[i];
			if (!tMP_Text || !tMP_Text.font)
			{
				return;
			}
			if (previousBindings[i] != tMP_Text.text)
			{
				flag = true;
			}
			TMP_Text tMP_Text2 = noItemLabels[i];
			if ((bool)tMP_Text2 && previousNoItems[i] != tMP_Text2.text)
			{
				LabelFit(tMP_Text2, noItemFontSizes[i], float.PositiveInfinity);
				previousNoItems[i] = tMP_Text2.text;
			}
		}
		if (!flag)
		{
			return;
		}
		InputDeviceType currentDevice = InputGlyphs.CurrentDevice;
		bool flag2 = previousBindings[0] != null && previousInputDevice == InputDeviceType.KeyboardMouse != (currentDevice == InputDeviceType.KeyboardMouse);
		float num = 0f;
		for (int j = 0; j < bindingLabels.Length; j++)
		{
			float num2 = LabelFit(bindingLabels[j], bindingFontSizes[j], maxBindingWidth);
			num = Mathf.Max(num, num2);
		}
		float num3 = Mathf.Max(minimumSlotSpacing, itemWidth + num + buttonPadding * 2f);
		for (int k = 0; k < inventorySpots.Length; k++)
		{
			InventorySpot inventorySpot = inventorySpots[k];
			TMP_Text tMP_Text3 = bindingLabels[k];
			RectTransform rectTransform = tMP_Text3.rectTransform;
			float num4 = slotCenterX + ((float)k - (float)(inventorySpots.Length - 1) * 0.5f) * num3;
			inventorySpot.LayoutOffsetSet(num4 - slotPositionsX[k]);
			tMP_Text3.horizontalAlignment = HorizontalAlignmentOptions.Center;
			rectTransform.pivot = new Vector2(0.5f, rectTransform.pivot.y);
			Vector3 localPosition = rectTransform.localPosition;
			localPosition.x = (0f - num3) * 0.5f;
			rectTransform.localPosition = localPosition;
			previousBindings[k] = tMP_Text3.text;
			if (flag2)
			{
				inventorySpot.Ping(5f, 5f, 0.3f);
			}
		}
		previousInputDevice = currentDevice;
	}

	private float LabelFit(TMP_Text _label, float _fontSize, float _maxWidth)
	{
		_label.fontSize = _fontSize;
		float num = Mathf.Abs(_label.rectTransform.localScale.x);
		float num2 = _label.GetPreferredValues(_label.text, float.PositiveInfinity, float.PositiveInfinity).x * num;
		_maxWidth = Mathf.Min(_maxWidth, _label.rectTransform.rect.width * num);
		if (num2 > _maxWidth)
		{
			_label.fontSize = _fontSize * _maxWidth / num2;
			num2 = _maxWidth;
		}
		return num2;
	}
}
