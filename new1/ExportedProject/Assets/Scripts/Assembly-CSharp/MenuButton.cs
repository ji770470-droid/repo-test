using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MenuButton : MonoBehaviour
{
	private enum ButtonState
	{
		Hover = 0,
		Clicked = 1,
		Normal = 2
	}

	public string buttonTextString = "BUTTON";

	internal TextMeshProUGUI buttonText;

	public bool customHoverArea;

	public bool doButtonEffect = true;

	public bool doHoverEffect = true;

	public bool holdLogic = true;

	public bool resizeButton = true;

	public bool autoRightToLeftAdjustment = true;

	public float maxWidth = float.PositiveInfinity;

	private Button button;

	internal bool hovering;

	private float hoverTimer;

	private float clickTimer;

	private float clickCooldown;

	internal bool clicked;

	private float buttonPitch = 1f;

	private string originalText;

	private TextAlignmentOptions originalTextAlignment;

	private Vector2 originalButtonSize;

	private Vector2 originalButtonPosition;

	private Vector4 originalTextMargin;

	private float originalFontSize;

	private bool originalAutoSizing;

	public RectTransform rectTransformSelection;

	public bool hasHold;

	private float holdTimer;

	private float clickFrequency = 0.2f;

	private float clickFrequencyTicker;

	internal MenuPage parentPage;

	internal MenuButtonPopUp menuButtonPopUp;

	public bool middleAlignFix;

	public bool middleAutoResize = true;

	public bool customColors;

	[Header("Custom Colors")]
	public Color colorNormal;

	public Color colorHover;

	public Color colorClick;

	private ButtonState buttonStatePrev = ButtonState.Normal;

	private ButtonState buttonState = ButtonState.Normal;

	private bool buttonStateStart;

	private const float buttonTextSelectedScootPos = 1f;

	private Vector3 buttonTextSelectedOriginalPos;

	private Vector3 buttonTextHoverPos;

	internal bool disabled;

	private MenuScrollBox menuScrollBox;

	private ScrollRect scrollRect;

	public RectTransform rectTransform { get; private set; }

	internal MenuSelectableElement menuSelectableElement { get; private set; }

	public string MenuID => menuSelectableElement?.menuID;

	private void Awake()
	{
		if (!customColors)
		{
			colorNormal = Color.gray;
			colorHover = Color.white;
			colorClick = AssetManager.instance.colorYellow;
		}
		menuButtonPopUp = GetComponent<MenuButtonPopUp>();
		parentPage = GetComponentInParent<MenuPage>();
		rectTransform = GetComponent<RectTransform>();
		if (!rectTransformSelection)
		{
			rectTransformSelection = rectTransform;
		}
		menuSelectableElement = rectTransformSelection.GetComponent<MenuSelectableElement>();
		if (!menuSelectableElement)
		{
			Debug.LogError("Missing menuSelectableElement for MenuButton: " + base.gameObject.name, base.gameObject);
		}
		button = GetComponent<Button>();
		buttonText = GetComponentInChildren<TextMeshProUGUI>();
		buttonTextSelectedOriginalPos = buttonText.transform.localPosition;
		if (buttonTextString != "BUTTON")
		{
			buttonText.text = buttonTextString;
		}
		originalFontSize = buttonText.fontSize;
		originalAutoSizing = buttonText.enableAutoSizing;
		originalTextAlignment = buttonText.alignment;
		originalButtonSize = rectTransform.sizeDelta;
		originalButtonPosition = rectTransform.localPosition;
		originalTextMargin = buttonText.margin;
		ResizeToText();
		button.image.color = Color.clear;
		buttonTextHoverPos = new Vector3(buttonTextSelectedOriginalPos.x, buttonTextSelectedOriginalPos.y + 1f, buttonTextSelectedOriginalPos.z);
		menuScrollBox = GetComponentInParent<MenuScrollBox>();
		scrollRect = GetComponentInParent<ScrollRect>();
	}

	private void OnEnable()
	{
		MenuManager.instance?.RegisterButton(this);
	}

	private void OnDisable()
	{
		MenuManager.instance?.UnregisterButton(this);
	}

	public void ResizeToText()
	{
		if (!resizeButton)
		{
			return;
		}
		originalText = buttonText.text;
		rectTransform.sizeDelta = originalButtonSize;
		rectTransform.localPosition = originalButtonPosition;
		buttonPitch = SemiFunc.MenuGetPitchFromYPos(rectTransform);
		buttonText.fontSize = originalFontSize;
		buttonText.margin = new Vector4(buttonText.margin.x, originalTextMargin.y, buttonText.margin.z, originalTextMargin.w);
		buttonText.enableAutoSizing = false;
		buttonText.alignment = TextAlignmentOptions.MidlineLeft;
		Vector2 sizeDelta = rectTransform.sizeDelta;
		bool flag = false;
		if (!float.IsPositiveInfinity(maxWidth) && buttonText.textWrappingMode != TextWrappingModes.NoWrap)
		{
			if (originalAutoSizing)
			{
				buttonText.fontSize = buttonText.fontSizeMin;
			}
			if (buttonText.GetPreferredValues(originalText).x > maxWidth)
			{
				Vector2 preferredValues = buttonText.GetPreferredValues(originalText, maxWidth, float.MaxValue);
				float num = buttonText.fontSize * 1.5f;
				buttonText.margin = new Vector4(buttonText.margin.x, originalTextMargin.y + num, buttonText.margin.z, originalTextMargin.w + num);
				preferredValues.y += num;
				preferredValues.x = maxWidth;
				rectTransform.sizeDelta = preferredValues;
				flag = true;
			}
			if (originalAutoSizing)
			{
				buttonText.fontSize = buttonText.fontSizeMax;
			}
		}
		if (!flag)
		{
			Vector2 preferredValues2 = buttonText.GetPreferredValues(originalText);
			preferredValues2.x = Mathf.Min(preferredValues2.x, maxWidth);
			rectTransform.sizeDelta = preferredValues2;
		}
		buttonText.alignment = originalTextAlignment;
		if (originalTextAlignment == TextAlignmentOptions.Midline && middleAutoResize)
		{
			buttonText.enableAutoSizing = true;
		}
		if (middleAlignFix)
		{
			rectTransform.position += new Vector3((sizeDelta.x - rectTransform.sizeDelta.x) / 2f, 0f, 0f);
			buttonText.enableAutoSizing = false;
		}
		if (originalAutoSizing)
		{
			buttonText.enableAutoSizing = true;
		}
		if (customHoverArea)
		{
			rectTransform.sizeDelta = originalButtonSize;
			rectTransform.localPosition = originalButtonPosition;
		}
		else if ((bool)LocalizationManager.instance.ActiveLocale && LocalizationManager.instance.ActiveLocale.RightToLeft && autoRightToLeftAdjustment)
		{
			float num2 = originalButtonSize.x - rectTransform.sizeDelta.x;
			rectTransform.localPosition = new Vector3(rectTransform.localPosition.x + num2, rectTransform.localPosition.y, rectTransform.localPosition.z);
		}
	}

	private void ButtonNormal()
	{
		_ = buttonStateStart;
		holdTimer = 0f;
		if (buttonText.transform.localPosition != buttonTextSelectedOriginalPos)
		{
			buttonText.transform.localPosition = buttonTextSelectedOriginalPos;
		}
		if (buttonText.color != colorNormal)
		{
			buttonText.color = colorNormal;
		}
	}

	private void ButtonHover()
	{
		if (buttonStateStart && doHoverEffect && buttonStatePrev != ButtonState.Clicked)
		{
			MenuManager.instance.MenuEffectHover(buttonPitch);
		}
		HoldTimer();
		if (buttonText.color != colorHover)
		{
			buttonText.color = colorHover;
		}
	}

	private void ButtonClicked()
	{
		_ = buttonStateStart;
		HoldTimer();
		if (buttonText.color != colorClick)
		{
			buttonText.color = colorClick;
		}
	}

	internal void RegisterHover()
	{
		if (SemiFunc.InputMode() == InputModes.MouseAndKeyboard && (!MenuManager.instance || !MenuManager.instance.isKeyboardNavigating) && (!menuSelectableElement || menuSelectableElement.IsInteractable()))
		{
			int num = 0;
			if (!customHoverArea)
			{
				num = 10;
			}
			SemiFunc.UIMouseHover(parentPage, rectTransform, MenuID, num, 0f, menuScrollBox, scrollRect);
		}
	}

	internal void ProcessHover()
	{
		HoverLogic();
		switch (buttonState)
		{
		case ButtonState.Normal:
			ButtonNormal();
			buttonStateStart = false;
			break;
		case ButtonState.Hover:
			ButtonHover();
			buttonStateStart = false;
			break;
		case ButtonState.Clicked:
			ButtonClicked();
			buttonStateStart = false;
			break;
		}
		if (hoverTimer > 0f)
		{
			hoverTimer -= Time.deltaTime;
		}
	}

	private void OnValidate()
	{
		if (!SemiFunc.OnValidateCheck() && buttonTextString != "BUTTON")
		{
			buttonText = GetComponentInChildren<TextMeshProUGUI>();
			if (buttonText.text != buttonTextString)
			{
				buttonText.text = buttonTextString;
			}
			if (base.gameObject.name != "Menu Button - " + buttonTextString)
			{
				base.gameObject.name = "Menu Button - " + buttonTextString;
			}
		}
	}

	private void HoverLogic()
	{
		int num;
		if ((bool)menuSelectableElement)
		{
			num = ((MenuID == MenuManager.instance.currentMenuID) ? 1 : 0);
			if (num != 0)
			{
				if (!hovering)
				{
					OnHoverStart();
					hovering = true;
				}
				hoverTimer = 0.01f;
			}
		}
		else
		{
			num = 0;
		}
		bool currentTargetChangedThisFrame = MenuManager.instance.currentTargetChangedThisFrame;
		if (num != 0 && !currentTargetChangedThisFrame && (hovering || (clicked && hovering)))
		{
			if (clickCooldown <= 0f && SemiFunc.InputUIClick())
			{
				OnSelect();
				holdTimer = 0f;
				clickTimer = 0.2f;
				if (!hasHold)
				{
					clickCooldown = 0.25f;
				}
			}
			if (hasHold)
			{
				if (SemiFunc.InputHold(InputKey.UIClick))
				{
					holdTimer += Time.deltaTime;
				}
				else
				{
					holdTimer = 0f;
					clickFrequencyTicker = 0f;
					clickFrequency = 0.2f;
				}
			}
		}
		clickCooldown -= Time.deltaTime;
		if (clickTimer > 0f)
		{
			clickTimer -= Time.deltaTime;
			clicked = true;
		}
		else
		{
			if (clicked)
			{
				OnSelectEnd();
			}
			clicked = false;
		}
		if (hoverTimer <= 0f)
		{
			if (hovering)
			{
				OnHoverEnd();
			}
			hovering = false;
		}
		if (hoverTimer > 0f)
		{
			OnHovering();
			hovering = true;
		}
	}

	private void ButtonStateSet(ButtonState state)
	{
		buttonStatePrev = buttonState;
		buttonState = state;
		buttonStateStart = true;
	}

	private void OnHoverStart()
	{
		ButtonStateSet(ButtonState.Hover);
		buttonStateStart = true;
	}

	public void OnHovering()
	{
		if (buttonText.transform.localPosition != buttonTextHoverPos)
		{
			buttonText.transform.localPosition = buttonTextHoverPos;
		}
		SemiFunc.MenuSelectionBoxTargetSet(parentPage, rectTransformSelection);
	}

	private void OnHoverEnd()
	{
		ButtonStateSet(ButtonState.Normal);
		buttonStateStart = true;
	}

	private void OnSelect()
	{
		if (disabled)
		{
			MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Deny);
			return;
		}
		if (doButtonEffect)
		{
			MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Action, parentPage);
		}
		else
		{
			SemiFunc.GamepadRumbleThockBigButton();
		}
		ButtonStateSet(ButtonState.Clicked);
		if (!menuButtonPopUp || menuButtonPopUp.disabled)
		{
			button.onClick.Invoke();
		}
		else
		{
			MenuManager.instance.PagePopUpTwoOptions(menuButtonPopUp, menuButtonPopUp.headerText, menuButtonPopUp.localizedHeader, menuButtonPopUp.headerColor, menuButtonPopUp.bodyText, menuButtonPopUp.localizedBody, menuButtonPopUp.option1Text, menuButtonPopUp.localizedOption1, menuButtonPopUp.option2Text, menuButtonPopUp.localizedOption2, menuButtonPopUp.richText);
		}
	}

	private void OnSelectEnd()
	{
		if (!hovering)
		{
			ButtonStateSet(ButtonState.Normal);
		}
		else
		{
			ButtonStateSet(ButtonState.Hover);
		}
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		OnHoverStart();
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		OnHoverEnd();
	}

	public void OnPointerClick(PointerEventData eventData)
	{
		OnSelect();
	}

	private void HoldTimer()
	{
		if (holdLogic && holdTimer > 0.5f)
		{
			if (clickFrequencyTicker <= 0f)
			{
				OnSelect();
				clickFrequencyTicker = clickFrequency;
				clickFrequency -= clickFrequency * 0.2f;
				clickFrequency = Mathf.Clamp(clickFrequency, 0.025f, 0.2f);
			}
			else
			{
				clickFrequencyTicker -= Time.deltaTime;
			}
		}
	}
}
