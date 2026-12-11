using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

public class MapShopScreen : MonoBehaviour
{
	public enum State
	{
		Offline = 0,
		ShoppingList = 1
	}

	private struct ReceiptRow
	{
		public string label;

		public string value;

		public bool centered;
	}

	private struct GhostRow
	{
		public ReceiptRow row;

		public float timer;
	}

	internal State currentState;

	private bool stateStart = true;

	public TextMeshPro text;

	public Transform background;

	public float backgroundScaleXMax = 0.4f;

	public float backgroundScaleZMax = 0.2f;

	public float backgroundTextWidthMax = 18f;

	[Space]
	public LocalizedAsset localizedOffline;

	public LocalizedAsset localizedTitle;

	public LocalizedAsset localizedEmpty;

	[Space]
	public float refreshTime = 0.1f;

	public float scrollRepeatDelay = 0.35f;

	public float scrollRepeatTime = 0.12f;

	public int visibleItemCount = 9;

	public int lineCharacterCount = 20;

	public SpringFloat scrollSpring = new SpringFloat
	{
		speed = 14f,
		damping = 1f
	};

	[Space]
	public Sound soundScroll = new Sound();

	public Sound soundGlitch = new Sound();

	public float scrollPitchStep = 0.03f;

	public int scrollPitchStepMax = 12;

	[Space]
	public Vector2 receiptSize = new Vector2(18f, 18f);

	public float receiptFontSize = 16f;

	public Color receiptColor = new Color(0.27f, 1f, 0.31f, 1f);

	public Color receiptValueColor = new Color(0.72f, 1f, 0.72f, 1f);

	public Color receiptDimColor = new Color(0.1f, 0.4f, 0.12f, 1f);

	public float receiptGlitchTime = 0.7f;

	public float receiptGlitchScrambleTime = 0.2f;

	private Transform receiptRoot;

	private TextMeshPro receiptText;

	private TextMeshPro titleText;

	private Transform titleBackground;

	private Transform scrollbarTrack;

	private Transform scrollbarThumb;

	private int hiddenRowCount;

	private float refreshTimer;

	private float scrollRepeatTimer;

	private float previousScrollDirection;

	private int firstVisibleItem;

	private float glitchFrameTimer;

	private float scrollPitchResetTimer;

	private int scrollPitchLevel;

	private string alignmentRowTag = "<align=left>";

	private string valuePositionTag = "<pos=65%>";

	private string valueColorTag = "<color=#B8FFB8>";

	private string dimColorTag = "<color=#1A661F>";

	private readonly List<ReceiptRow> receiptRows = new List<ReceiptRow>();

	private readonly List<ReceiptRow> buildRows = new List<ReceiptRow>();

	private readonly List<GhostRow> ghostRows = new List<GhostRow>();

	private readonly List<float> rowGlitchTimers = new List<float>();

	private readonly StringBuilder textBuilder = new StringBuilder();

	private readonly StringBuilder rowBuilder = new StringBuilder();

	private const string glitchCharacters = "!@#$%&*?=~";

	private const float screenBottomZ = -2f;

	private const float scrollbarX = 2.05f;

	public Material materialShoppingList;

	private void Start()
	{
		if (SemiFunc.RunIsShop())
		{
			text.fontSharedMaterial = materialShoppingList;
		}
		ReceiptBuild();
		if ((bool)LocalizationManager.instance)
		{
			LocalizationManager.instance.AddLocalizationChangedCallback(LocalizationRefresh);
		}
		stateStart = true;
	}

	private void OnEnable()
	{
		stateStart = true;
	}

	private void OnDestroy()
	{
		if ((bool)LocalizationManager.instance)
		{
			LocalizationManager.instance.RemoveLocalizationChangedCallback(LocalizationRefresh);
		}
	}

	private void Update()
	{
		StateUpdate();
		StateMachine();
	}

	private void StateOffline()
	{
		if (stateStart)
		{
			background.gameObject.SetActive(value: true);
			text.gameObject.SetActive(value: true);
			receiptRoot.gameObject.SetActive(value: false);
			text.text = LocalizedGet(localizedOffline, "SIGNAL OFFLINE");
			Vector2 preferredValues = text.GetPreferredValues(text.text, backgroundTextWidthMax, float.PositiveInfinity);
			float x = preferredValues.x;
			float y = preferredValues.y;
			_ = backgroundTextWidthMax;
			float x2 = 1f / backgroundTextWidthMax * x * backgroundScaleXMax;
			float z = 20f / 57f * y * 0.05f;
			Vector3 localScale = background.localScale;
			background.localScale = new Vector3(x2, localScale.y, z);
			text.isRightToLeftText = RightToLeftGet(localizedOffline);
			stateStart = false;
		}
	}

	private void StateShoppingList()
	{
		if (stateStart)
		{
			background.gameObject.SetActive(value: false);
			text.gameObject.SetActive(value: false);
			receiptRoot.gameObject.SetActive(value: true);
			ReceiptAlignmentSet();
			titleText.text = LocalizedGet(localizedTitle, "SHOPPING LIST");
			titleText.isRightToLeftText = RightToLeftGet(localizedTitle);
			firstVisibleItem = 0;
			scrollSpring.lastPosition = 0f;
			scrollSpring.springVelocity = 0f;
			previousScrollDirection = 0f;
			scrollRepeatTimer = 0f;
			refreshTimer = 0f;
			glitchFrameTimer = 0f;
			receiptRows.Clear();
			ghostRows.Clear();
			rowGlitchTimers.Clear();
			receiptText.text = "";
			stateStart = false;
		}
		ScrollLogic();
		ScrollMoveTick();
		ScrollPitchResetTick();
		if (refreshTimer <= 0f)
		{
			ReceiptRowsBuild();
			refreshTimer = refreshTime;
		}
		else
		{
			refreshTimer -= Time.deltaTime;
		}
		ReceiptComposeLogic();
	}

	private void StateUpdate()
	{
		if (SemiFunc.RunIsShop())
		{
			StateSet(State.ShoppingList);
		}
		else
		{
			StateSet(State.Offline);
		}
	}

	private void StateMachine()
	{
		switch (currentState)
		{
		case State.Offline:
			StateOffline();
			break;
		case State.ShoppingList:
			StateShoppingList();
			break;
		}
	}

	private void StateSet(State _state)
	{
		if (currentState != _state)
		{
			currentState = _state;
			stateStart = true;
		}
	}

	private void ReceiptBuild()
	{
		receiptRoot = new GameObject("Shop Receipt").transform;
		receiptRoot.SetParent(background.parent, worldPositionStays: false);
		receiptRoot.gameObject.layer = text.gameObject.layer;
		receiptRoot.localPosition = Vector3.zero;
		receiptRoot.localRotation = Quaternion.identity;
		receiptRoot.localScale = Vector3.one;
		receiptText = TextBuild("Shop Receipt Items", 0f);
		TitleBuild();
		ScrollbarBuild();
		valueColorTag = "<color=#" + ColorUtility.ToHtmlStringRGB(receiptValueColor) + ">";
		dimColorTag = "<color=#" + ColorUtility.ToHtmlStringRGB(receiptDimColor) + ">";
		receiptRoot.gameObject.SetActive(value: false);
	}

	private TextMeshPro TextBuild(string _name, float _height)
	{
		TextMeshPro textMeshPro = Object.Instantiate(text, receiptRoot);
		textMeshPro.name = _name;
		textMeshPro.rectTransform.localPosition = new Vector3(0f, _height, 0.25f);
		textMeshPro.rectTransform.sizeDelta = receiptSize;
		textMeshPro.fontSize = receiptFontSize;
		textMeshPro.fontStyle = FontStyles.UpperCase;
		textMeshPro.color = receiptColor;
		textMeshPro.characterSpacing = 0f;
		textMeshPro.lineSpacing = -30f;
		textMeshPro.textWrappingMode = TextWrappingModes.NoWrap;
		textMeshPro.overflowMode = TextOverflowModes.Overflow;
		textMeshPro.text = "";
		return textMeshPro;
	}

	private void TitleBuild()
	{
		titleBackground = Object.Instantiate(background, receiptRoot);
		titleBackground.name = "Shop Receipt Title Background";
		titleBackground.localRotation = Quaternion.identity;
		titleBackground.localScale = new Vector3(0.47f, 0.1f, 0.05f);
		titleText = Object.Instantiate(text, receiptRoot);
		titleText.name = "Shop Receipt Title Text";
		titleText.text = "";
		titleText.characterSpacing = 5f;
	}

	private float RowHeightGet()
	{
		if (receiptText.textInfo != null && receiptText.textInfo.lineCount >= 2)
		{
			float num = receiptText.textInfo.lineInfo[0].baseline - receiptText.textInfo.lineInfo[1].baseline;
			if (num > 0.01f)
			{
				return num * receiptText.rectTransform.localScale.y;
			}
		}
		return receiptFontSize * 0.11f * receiptText.rectTransform.localScale.y;
	}

	private void ReceiptAlignmentSet()
	{
		receiptText.alignment = TextAlignmentOptions.TopLeft;
		alignmentRowTag = "<align=left>";
		valuePositionTag = "<pos=" + Mathf.RoundToInt(((float)lineCharacterCount - 7f) / (float)lineCharacterCount * 100f) + "%>";
	}

	private void ReceiptRowsBuild()
	{
		int num = ItemCountGet();
		firstVisibleItem = Mathf.Clamp(firstVisibleItem, 0, Mathf.Max(0, num - visibleItemCount));
		buildRows.Clear();
		if (num == 0)
		{
			CenterRowAdd(LocalizedGet(localizedEmpty, "EMPTY"));
		}
		else
		{
			for (int i = 0; i < num; i++)
			{
				RowAdd(ItemNameGet(ShopManager.instance.shoppingListItemNames[i]), PriceGet(ShopManager.instance.shoppingListItemValues[i]));
			}
		}
		for (int j = buildRows.Count; j < receiptRows.Count; j++)
		{
			ghostRows.Add(new GhostRow
			{
				row = receiptRows[j],
				timer = receiptGlitchTime
			});
		}
		bool flag = receiptRows.Count > buildRows.Count;
		if ((RowGlitchTriggers() | flag) && Map.Instance.Active)
		{
			soundGlitch.Play(base.transform.position);
			LedFlicker(Color.white, receiptGlitchTime);
		}
		receiptRows.Clear();
		receiptRows.AddRange(buildRows);
	}

	private bool RowGlitchTriggers()
	{
		bool result = false;
		for (int i = 0; i < buildRows.Count; i++)
		{
			bool flag = i >= receiptRows.Count || RowChanged(receiptRows[i], buildRows[i]);
			if (flag)
			{
				result = true;
			}
			if (i < rowGlitchTimers.Count)
			{
				if (flag)
				{
					rowGlitchTimers[i] = receiptGlitchTime;
				}
			}
			else
			{
				rowGlitchTimers.Add(flag ? receiptGlitchTime : 0f);
			}
		}
		while (rowGlitchTimers.Count > buildRows.Count)
		{
			rowGlitchTimers.RemoveAt(rowGlitchTimers.Count - 1);
		}
		return result;
	}

	private void LedFlicker(Color _color, float _time)
	{
		if ((bool)MapToolController.instance)
		{
			MapToolController.instance.LedFlicker(_color, _time);
		}
	}

	private bool RowChanged(ReceiptRow _previous, ReceiptRow _next)
	{
		if (!(_previous.label != _next.label))
		{
			return _previous.value != _next.value;
		}
		return true;
	}

	private void ReceiptComposeLogic()
	{
		if (glitchFrameTimer <= 0f)
		{
			glitchFrameTimer = 1f / 15f;
			ReceiptTextSet();
		}
		else
		{
			glitchFrameTimer -= Time.deltaTime;
		}
		for (int i = 0; i < rowGlitchTimers.Count; i++)
		{
			if (rowGlitchTimers[i] > 0f)
			{
				rowGlitchTimers[i] -= Time.deltaTime;
			}
		}
		for (int num = ghostRows.Count - 1; num >= 0; num--)
		{
			GhostRow value = ghostRows[num];
			value.timer -= Time.deltaTime;
			if (value.timer <= 0f)
			{
				ghostRows.RemoveAt(num);
			}
			else
			{
				ghostRows[num] = value;
			}
		}
	}

	private void ReceiptTextSet()
	{
		textBuilder.Clear();
		textBuilder.Append("<mspace=0.55em>");
		for (int i = 0; i < receiptRows.Count; i++)
		{
			if (i < hiddenRowCount)
			{
				textBuilder.Append('\n');
				continue;
			}
			ReceiptRow receiptRow = receiptRows[i];
			textBuilder.Append(receiptRow.centered ? "<align=center>" : alignmentRowTag);
			float num = ((i < rowGlitchTimers.Count) ? rowGlitchTimers[i] : 0f);
			if (num > receiptGlitchTime - receiptGlitchScrambleTime)
			{
				textBuilder.Append("<color=#FFFFFF>");
				ScrambledAdd(receiptRow.label, 1f);
				if (receiptRow.value != "")
				{
					textBuilder.Append(valuePositionTag);
				}
				ScrambledAdd(receiptRow.value, 1f);
				textBuilder.Append("</color>");
			}
			else if (num > 0f)
			{
				ScrambledAdd(receiptRow.label, 0.4f);
				if (receiptRow.value != "")
				{
					textBuilder.Append(valuePositionTag);
					textBuilder.Append(valueColorTag);
					ScrambledAdd(receiptRow.value, 0.4f);
					textBuilder.Append("</color>");
				}
			}
			else
			{
				LabelAdd(receiptRow.label);
				if (receiptRow.value != "")
				{
					textBuilder.Append(valuePositionTag);
					ValueAdd(receiptRow.value);
				}
			}
			textBuilder.Append('\n');
		}
		foreach (GhostRow ghostRow in ghostRows)
		{
			textBuilder.Append(ghostRow.row.centered ? "<align=center>" : alignmentRowTag);
			if (ghostRow.timer <= receiptGlitchScrambleTime)
			{
				textBuilder.Append("<color=#FFFFFF>");
				ScrambledAdd(ghostRow.row.label, 1f);
				if (ghostRow.row.value != "")
				{
					textBuilder.Append(valuePositionTag);
				}
				ScrambledAdd(ghostRow.row.value, 1f);
				textBuilder.Append("</color>");
			}
			else
			{
				ScrambledAdd(ghostRow.row.label, 0.4f);
				if (ghostRow.row.value != "")
				{
					textBuilder.Append(valuePositionTag);
					textBuilder.Append(valueColorTag);
					ScrambledAdd(ghostRow.row.value, 0.4f);
					textBuilder.Append("</color>");
				}
			}
			textBuilder.Append('\n');
		}
		string text = textBuilder.ToString();
		if (receiptText.text != text)
		{
			receiptText.text = text;
		}
	}

	private void ScrollbarBuild()
	{
		Color color = receiptColor * 0.3f;
		color.a = 1f;
		scrollbarTrack = BarBuild("Shop Receipt Scrollbar Track", color, 0.02f, 0.005f);
		scrollbarThumb = BarBuild("Shop Receipt Scrollbar Thumb", receiptColor, 0.03f, 0.007f);
	}

	private Transform BarBuild(string _name, Color _color, float _height, float _width)
	{
		Transform obj = Object.Instantiate(background, receiptRoot);
		obj.name = _name;
		obj.localRotation = Quaternion.identity;
		obj.localPosition = new Vector3(2.05f, _height, 0f);
		obj.localScale = new Vector3(_width, 0.01f, 0.1f);
		obj.GetComponent<Renderer>().material.color = _color;
		return obj;
	}

	private void ScrollbarTick(float _rowHeight, float _listTopZ, float _scroll)
	{
		int num = ItemCountGet();
		int num2 = Mathf.Max(0, num - visibleItemCount);
		bool flag = num2 > 0;
		if (scrollbarTrack.gameObject.activeSelf != flag)
		{
			scrollbarTrack.gameObject.SetActive(flag);
			scrollbarThumb.gameObject.SetActive(flag);
		}
		if (flag)
		{
			float x = 2.05f;
			float num3 = (float)visibleItemCount * _rowHeight;
			scrollbarTrack.localPosition = new Vector3(x, 0.02f, _listTopZ - num3 * 0.5f);
			scrollbarTrack.localScale = new Vector3(0.005f, 0.01f, num3 * 0.1f);
			float num4 = Mathf.Max(num3 * (float)visibleItemCount / (float)num, 0.15f);
			float num5 = Mathf.Clamp01(_scroll / (float)num2);
			float num6 = _listTopZ - num5 * (num3 - num4);
			scrollbarThumb.localPosition = new Vector3(x, 0.03f, num6 - num4 * 0.5f);
			scrollbarThumb.localScale = new Vector3(0.007f, 0.01f, num4 * 0.1f);
		}
	}

	private void LabelAdd(string _label)
	{
		bool num = _label.EndsWith("...");
		if (num)
		{
			_label = _label.Substring(0, _label.Length - 3);
		}
		if (NarrowIs(_label))
		{
			textBuilder.Append(_label);
		}
		else
		{
			textBuilder.Append("</mspace>");
			textBuilder.Append(_label);
			textBuilder.Append("<mspace=0.55em>");
		}
		if (num)
		{
			textBuilder.Append(dimColorTag);
			textBuilder.Append("...");
			textBuilder.Append("</color>");
		}
	}

	private void ValueAdd(string _value)
	{
		bool flag = false;
		bool flag2 = false;
		foreach (char value in _value)
		{
			bool flag3 = char.IsDigit(value);
			if (!flag || flag3 != flag2)
			{
				if (flag)
				{
					textBuilder.Append("</color>");
				}
				textBuilder.Append(flag3 ? valueColorTag : dimColorTag);
				flag2 = flag3;
				flag = true;
			}
			textBuilder.Append(value);
		}
		if (flag)
		{
			textBuilder.Append("</color>");
		}
	}

	private void ScrambledAdd(string _segment, float _chance)
	{
		foreach (char value in _segment)
		{
			if (Random.value < _chance)
			{
				textBuilder.Append("!@#$%&*?=~"[Random.Range(0, "!@#$%&*?=~".Length)]);
			}
			else
			{
				textBuilder.Append(value);
			}
		}
	}

	private void RowAdd(string _label, string _value)
	{
		string value = TextFit(_value, 7);
		int num = lineCharacterCount - ColumnsGet(value) - 4;
		string label = _label;
		if (ColumnsGet(_label) > num)
		{
			label = TextCut(_label, num) + "...";
		}
		rowBuilder.Clear();
		rowBuilder.Append(' ', 7 - ColumnsGet(value));
		rowBuilder.Append(value);
		buildRows.Add(new ReceiptRow
		{
			label = label,
			value = rowBuilder.ToString()
		});
	}

	private void CenterRowAdd(string _value)
	{
		buildRows.Add(new ReceiptRow
		{
			label = TextFit(_value, lineCharacterCount),
			value = "",
			centered = true
		});
	}

	private void ScrollLogic()
	{
		if (!Map.Instance.Active)
		{
			return;
		}
		int num = Mathf.Max(0, ItemCountGet() - visibleItemCount);
		if (num <= 0)
		{
			firstVisibleItem = 0;
			previousScrollDirection = 0f;
			scrollRepeatTimer = 0f;
			return;
		}
		float num2 = InputManager.instance.KeyPullAndPush();
		float num3 = 0f;
		if (num2 > 0.1f)
		{
			num3 = -1f;
		}
		if (num2 < -0.1f)
		{
			num3 = 1f;
		}
		if (num3 == 0f)
		{
			previousScrollDirection = 0f;
			scrollRepeatTimer = 0f;
		}
		else if (previousScrollDirection != num3)
		{
			previousScrollDirection = num3;
			scrollRepeatTimer = scrollRepeatDelay;
			ScrollApply((int)num3, num);
		}
		else if (scrollRepeatTimer > 0f)
		{
			scrollRepeatTimer -= Time.deltaTime;
		}
		else
		{
			scrollRepeatTimer = scrollRepeatTime;
			ScrollApply((int)num3, num);
		}
	}

	private void ScrollApply(int _direction, int _maxFirstVisibleItem)
	{
		int num = firstVisibleItem;
		firstVisibleItem = Mathf.Clamp(firstVisibleItem + _direction, 0, _maxFirstVisibleItem);
		if (firstVisibleItem != num)
		{
			ScrollSoundPlay();
			LedFlicker(new Color(0.2f, 1f, 0.1f), 0.15f);
		}
	}

	private void ScrollSoundPlay()
	{
		if (scrollPitchResetTimer <= 0f)
		{
			scrollPitchLevel = 0;
		}
		scrollPitchResetTimer = 0.4f;
		soundScroll.Pitch = 1f + (float)Mathf.Min(scrollPitchLevel, scrollPitchStepMax) * scrollPitchStep;
		soundScroll.Play(base.transform.position);
		scrollPitchLevel++;
	}

	private void ScrollPitchResetTick()
	{
		if (scrollPitchResetTimer > 0f)
		{
			scrollPitchResetTimer -= Time.deltaTime;
		}
	}

	private void ScrollMoveTick()
	{
		float num = RowHeightGet();
		float num2 = receiptSize.y * 0.5f * receiptText.rectTransform.localScale.y;
		float num3 = -2f + ((float)visibleItemCount + 0.5f) * num;
		float num4 = SemiFunc.SpringFloatGet(scrollSpring, firstVisibleItem);
		receiptText.rectTransform.localPosition = new Vector3(0f, 0f, num3 - num2 + num4 * num);
		hiddenRowCount = Mathf.Max(0, Mathf.FloorToInt(num4));
		titleBackground.localPosition = new Vector3(0f, 0.02f, num3 + 0.25f);
		titleText.rectTransform.localPosition = new Vector3(0f, 0.04f, num3 + 0.25f);
		ScrollbarTick(num, num3, num4);
	}

	private int ItemCountGet()
	{
		if (!ShopManager.instance)
		{
			return 0;
		}
		return Mathf.Min(ShopManager.instance.shoppingListItemNames.Count, ShopManager.instance.shoppingListItemValues.Count);
	}

	private string ItemNameGet(string _itemName)
	{
		if (StatsManager.instance.itemDictionary.TryGetValue(_itemName, out var value))
		{
			return value.itemNameLocalized?.GetLocalizedString() ?? value.itemName;
		}
		return _itemName;
	}

	private string PriceGet(int _value)
	{
		return "$" + SemiFunc.DollarGetString(_value) + "K";
	}

	private string LocalizedGet(LocalizedAsset _asset, string _fallback)
	{
		return (_asset?.GetLocalizedString() ?? _fallback).ToUpper();
	}

	private bool RightToLeftGet(LocalizedAsset _asset)
	{
		if ((bool)_asset)
		{
			return _asset.IsRightToLeft();
		}
		return false;
	}

	private string TextFit(string _value, int _columns)
	{
		if (string.IsNullOrEmpty(_value))
		{
			return "";
		}
		if (ColumnsGet(_value) <= _columns)
		{
			return _value;
		}
		if (_columns <= 3)
		{
			return _value.Substring(0, Mathf.Min(_value.Length, _columns));
		}
		return TextCut(_value, _columns - 3) + "...";
	}

	private string TextCut(string _value, int _columns)
	{
		int num = 0;
		int num2 = 0;
		foreach (char character in _value)
		{
			int num3 = CharColumnsGet(character);
			if (num + num3 > _columns)
			{
				break;
			}
			num += num3;
			num2++;
		}
		return _value.Substring(0, num2);
	}

	private int ColumnsGet(string _value)
	{
		int num = 0;
		foreach (char character in _value)
		{
			num += CharColumnsGet(character);
		}
		return num;
	}

	private int CharColumnsGet(char _character)
	{
		if (_character >= '⺀')
		{
			return 2;
		}
		return 1;
	}

	private bool NarrowIs(string _value)
	{
		for (int i = 0; i < _value.Length; i++)
		{
			if (_value[i] >= 'Ͱ')
			{
				return false;
			}
		}
		return true;
	}

	private void LocalizationRefresh()
	{
		stateStart = true;
		refreshTimer = 0f;
	}
}
