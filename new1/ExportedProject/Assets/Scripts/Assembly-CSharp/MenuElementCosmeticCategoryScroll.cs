using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MenuElementCosmeticCategoryScroll : MonoBehaviour
{
	private class Arrow
	{
		public GameObject gameObject;

		public bool show;

		public bool initialized;

		public float animationLerp = 1f;

		public Vector3 scalePrevious;

		public Vector3 scale;

		public RectTransform rectTransform;

		public Vector2 positionOriginal;

		public float positionOffset;

		public bool positionSnap = true;

		public SpringFloat bounceSpring = new SpringFloat
		{
			damping = 0.35f,
			speed = 20f,
			lastPosition = 1f
		};
	}

	public enum ScrollAlignment
	{
		Left = 0,
		Center = 1,
		Right = 2
	}

	public ScrollRect scrollRect;

	public float scrollSpeed = 5f;

	public GameObject buttonLeft;

	public GameObject buttonRight;

	public GameObject gradientLeft;

	public GameObject gradientRight;

	public MenuSelectionBox menuSelectionBox;

	[Space]
	public AnimationCurve arrowIntroCurve;

	public AnimationCurve arrowOutroCurve;

	public float tabPromptsInset;

	public float arrowBounceStrength = 12f;

	public float tabPromptsGlyphPopStrength = 6f;

	private Arrow arrowLeft;

	private Arrow arrowRight;

	private bool canScrollLeft;

	private bool canScrollRight;

	private bool canScroll;

	private bool buttonsReady;

	private RectTransform rectTransform;

	private MenuPage parentPage;

	private float scrollWidth;

	private int currentLeftIndex;

	private Coroutine scrollRoutine;

	private Vector2 smoothScrollToTargetPos;

	private MenuPageCosmetics menuPageCosmetics;

	private MenuButton buttonLeftMenuButton;

	private MenuButton buttonRightMenuButton;

	private TextMeshProUGUI buttonLeftText;

	private TextMeshProUGUI buttonRightText;

	private string buttonLeftTextOriginal;

	private string buttonRightTextOriginal;

	private bool tabPromptsDirty = true;

	private bool tabPromptsShown;

	private bool tabPromptsGlyphsChanged;

	private void Awake()
	{
		rectTransform = GetComponent<RectTransform>();
		parentPage = GetComponentInParent<MenuPage>();
		menuPageCosmetics = parentPage.GetComponent<MenuPageCosmetics>();
		arrowLeft = ArrowCreate(buttonLeft);
		arrowRight = ArrowCreate(buttonRight);
		if ((bool)buttonLeft)
		{
			buttonLeft.SetActive(value: false);
		}
		if ((bool)buttonRight)
		{
			buttonRight.SetActive(value: false);
		}
		if ((bool)buttonLeft)
		{
			buttonLeftMenuButton = buttonLeft.GetComponentInChildren<MenuButton>(includeInactive: true);
			buttonLeftText = buttonLeft.GetComponentInChildren<TextMeshProUGUI>(includeInactive: true);
		}
		if ((bool)buttonRight)
		{
			buttonRightMenuButton = buttonRight.GetComponentInChildren<MenuButton>(includeInactive: true);
			buttonRightText = buttonRight.GetComponentInChildren<TextMeshProUGUI>(includeInactive: true);
		}
		if ((bool)buttonLeftText)
		{
			buttonLeftTextOriginal = buttonLeftText.text;
		}
		if ((bool)buttonRightText)
		{
			buttonRightTextOriginal = buttonRightText.text;
		}
	}

	private Arrow ArrowCreate(GameObject _button)
	{
		Arrow arrow = new Arrow
		{
			gameObject = _button
		};
		if ((bool)_button)
		{
			arrow.rectTransform = _button.GetComponent<RectTransform>();
			if ((bool)arrow.rectTransform)
			{
				arrow.positionOriginal = arrow.rectTransform.anchoredPosition;
			}
		}
		return arrow;
	}

	private void OnEnable()
	{
		InputGlyphs.OnGlyphsChanged += TabPromptsDirtySet;
		if ((bool)InputManager.instance)
		{
			InputManager.instance.OnDeviceTypeChanged += TabPromptsDirtySet;
		}
		tabPromptsDirty = true;
		tabPromptsGlyphsChanged = false;
	}

	private void OnDisable()
	{
		InputGlyphs.OnGlyphsChanged -= TabPromptsDirtySet;
		if ((bool)InputManager.instance)
		{
			InputManager.instance.OnDeviceTypeChanged -= TabPromptsDirtySet;
		}
	}

	private void OnDestroy()
	{
		InputGlyphs.OnGlyphsChanged -= TabPromptsDirtySet;
		if ((bool)InputManager.instance)
		{
			InputManager.instance.OnDeviceTypeChanged -= TabPromptsDirtySet;
		}
	}

	private void TabPromptsDirtySet()
	{
		tabPromptsDirty = true;
		tabPromptsGlyphsChanged = true;
	}

	private void TabPromptsDirtySet(InputDeviceType _deviceType)
	{
		TabPromptsDirtySet();
	}

	private void TabPromptsUpdate(bool isCategoryRow)
	{
		if (isCategoryRow != tabPromptsShown || tabPromptsDirty)
		{
			if (isCategoryRow && tabPromptsShown && tabPromptsGlyphsChanged)
			{
				arrowLeft.bounceSpring.springVelocity = tabPromptsGlyphPopStrength;
				arrowRight.bounceSpring.springVelocity = tabPromptsGlyphPopStrength;
			}
			tabPromptsShown = isCategoryRow;
			tabPromptsDirty = false;
			tabPromptsGlyphsChanged = false;
			ArrowTextSet(buttonLeftMenuButton, buttonLeftText, isCategoryRow ? InputGlyphs.GetSpriteTag(InputKey.UITabLeft) : buttonLeftTextOriginal);
			ArrowTextSet(buttonRightMenuButton, buttonRightText, isCategoryRow ? InputGlyphs.GetSpriteTag(InputKey.UITabRight) : buttonRightTextOriginal);
		}
	}

	private void ArrowTextSet(MenuButton menuButton, TextMeshProUGUI label, string text)
	{
		if ((bool)menuButton)
		{
			menuButton.buttonTextString = text;
		}
		if ((bool)label)
		{
			label.text = text;
		}
	}

	private void Start()
	{
		StartCoroutine(UpdateAfterLayout());
	}

	private void Update()
	{
		if (buttonsReady)
		{
			bool flag = (bool)menuPageCosmetics && menuPageCosmetics.categoriesHolder == this;
			TabPromptsUpdate(flag);
			bool show = flag || canScrollLeft;
			bool show2 = flag || canScrollRight;
			ArrowAnimate(arrowLeft, show);
			ArrowAnimate(arrowRight, show2);
			ArrowPositionUpdate(flag);
			ArrowInteractableSet(buttonLeftMenuButton, !flag || canScrollLeft);
			ArrowInteractableSet(buttonRightMenuButton, !flag || canScrollRight);
			if ((bool)gradientLeft && gradientLeft.activeSelf != canScrollLeft)
			{
				gradientLeft.SetActive(canScrollLeft);
			}
			if ((bool)gradientRight && gradientRight.activeSelf != canScrollRight)
			{
				gradientRight.SetActive(canScrollRight);
			}
		}
	}

	private void ArrowAnimate(Arrow arrow, bool show)
	{
		if (!arrow.gameObject)
		{
			return;
		}
		Transform transform = arrow.gameObject.transform;
		if (!arrow.initialized)
		{
			arrow.initialized = true;
			arrow.show = show;
			arrow.scale = (show ? Vector3.one : Vector3.zero);
			transform.localScale = arrow.scale;
			arrow.gameObject.SetActive(show);
			return;
		}
		if (arrow.show != show)
		{
			arrow.show = show;
			arrow.animationLerp = 0f;
			arrow.scalePrevious = (arrow.gameObject.activeSelf ? arrow.scale : Vector3.zero);
			if (show && !arrow.gameObject.activeSelf)
			{
				arrow.positionSnap = true;
			}
			if (show)
			{
				arrow.gameObject.SetActive(value: true);
			}
		}
		if (arrow.show)
		{
			if (arrow.animationLerp < 1f)
			{
				arrow.animationLerp += Time.deltaTime * 5f;
				arrow.scale = Vector3.LerpUnclamped(arrow.scalePrevious, Vector3.one, arrowIntroCurve.Evaluate(arrow.animationLerp));
			}
		}
		else if (arrow.animationLerp < 1f)
		{
			arrow.animationLerp += Time.deltaTime * 10f;
			arrow.scale = Vector3.LerpUnclamped(arrow.scalePrevious, Vector3.zero, arrowOutroCurve.Evaluate(arrow.animationLerp));
			if (arrow.animationLerp >= 1f)
			{
				arrow.gameObject.SetActive(value: false);
			}
		}
		transform.localScale = arrow.scale * SemiFunc.SpringFloatGet(arrow.bounceSpring, 1f);
	}

	private void ArrowInteractableSet(MenuButton menuButton, bool state)
	{
		if ((bool)menuButton)
		{
			menuButton.disabled = !state;
			if ((bool)menuButton.menuSelectableElement && menuButton.menuSelectableElement.interactable != state)
			{
				menuButton.menuSelectableElement.interactable = state;
			}
		}
	}

	private void ArrowPositionUpdate(bool isCategoryRow)
	{
		float targetOffset = 0f;
		float targetOffset2 = 0f;
		if (isCategoryRow && !canScroll && (bool)arrowLeft.rectTransform && (bool)arrowRight.rectTransform)
		{
			float x = arrowLeft.rectTransform.parent.lossyScale.x;
			float x2 = scrollRect.viewport.lossyScale.x;
			float num = (scrollRect.viewport.rect.width - scrollRect.content.rect.width) / 2f;
			if (x > 0f)
			{
				num *= x2 / x;
			}
			targetOffset = Mathf.Max(0f, num + tabPromptsInset);
			targetOffset2 = Mathf.Min(0f, 0f - num - tabPromptsInset);
		}
		ArrowPositionSet(arrowLeft, targetOffset);
		ArrowPositionSet(arrowRight, targetOffset2);
	}

	private void ArrowPositionSet(Arrow arrow, float targetOffset)
	{
		if ((bool)arrow.rectTransform && arrow.show)
		{
			if (arrow.positionSnap)
			{
				arrow.positionSnap = false;
				arrow.positionOffset = targetOffset;
			}
			arrow.positionOffset = Mathf.Lerp(arrow.positionOffset, targetOffset, Time.deltaTime * 15f);
			arrow.rectTransform.anchoredPosition = arrow.positionOriginal + new Vector2(arrow.positionOffset, 0f);
		}
	}

	public void ArrowBounce(int direction)
	{
		Arrow arrow = ((direction < 0) ? arrowLeft : arrowRight);
		if (arrow != null)
		{
			arrow.bounceSpring.springVelocity = arrowBounceStrength;
		}
	}

	private IEnumerator UpdateAfterLayout()
	{
		yield return null;
		UpdateButtons();
	}

	public void ScrollLeft()
	{
		ArrowBounce(-1);
		if (scrollRoutine != null)
		{
			StopCoroutine(scrollRoutine);
			FinishScroll();
		}
		UpdateCurrentLeftIndex();
		if (currentLeftIndex > 0)
		{
			currentLeftIndex--;
			List<RectTransform> children = GetChildren();
			ScrollToShow(children[currentLeftIndex], ScrollAlignment.Left);
		}
	}

	public void ScrollRight()
	{
		ArrowBounce(1);
		if (scrollRoutine != null)
		{
			StopCoroutine(scrollRoutine);
			FinishScroll();
		}
		List<RectTransform> children = GetChildren();
		RectTransform viewport = scrollRect.viewport;
		float xMax = viewport.rect.xMax;
		Vector3[] array = new Vector3[4];
		for (int i = 0; i < children.Count; i++)
		{
			children[i].GetWorldCorners(array);
			if (viewport.InverseTransformPoint(array[3]).x > xMax + 0.5f)
			{
				ScrollToShow(children[i], ScrollAlignment.Right);
				break;
			}
		}
	}

	public void UpdateButtons()
	{
		RectTransform content = scrollRect.content;
		RectTransform viewport = scrollRect.viewport;
		canScroll = content.rect.width > viewport.rect.width;
		float horizontalNormalizedPosition = scrollRect.horizontalNormalizedPosition;
		scrollRect.horizontal = canScroll;
		canScrollLeft = canScroll && horizontalNormalizedPosition > 0.001f;
		canScrollRight = canScroll && horizontalNormalizedPosition < 0.999f;
		buttonsReady = true;
		if (!canScroll)
		{
			float x = (viewport.rect.width - content.rect.width) / 2f;
			content.anchoredPosition = new Vector2(x, content.anchoredPosition.y);
		}
	}

	public bool ScrollToShow(RectTransform child, ScrollAlignment alignment = ScrollAlignment.Center)
	{
		if (scrollRoutine != null)
		{
			StopCoroutine(scrollRoutine);
			FinishScroll();
		}
		RectTransform content = scrollRect.content;
		RectTransform viewport = scrollRect.viewport;
		if (content.rect.width <= viewport.rect.width)
		{
			return false;
		}
		Vector3[] array = new Vector3[4];
		child.GetWorldCorners(array);
		float x = viewport.InverseTransformPoint(array[0]).x;
		float x2 = viewport.InverseTransformPoint(array[3]).x;
		float num;
		switch (alignment)
		{
		case ScrollAlignment.Center:
		{
			float num2 = (x + x2) / 2f;
			float num3 = (viewport.rect.xMin + viewport.rect.xMax) / 2f;
			num = num2 - num3;
			break;
		}
		case ScrollAlignment.Right:
		{
			float xMax = viewport.rect.xMax;
			num = x2 - xMax;
			break;
		}
		default:
		{
			float xMin = viewport.rect.xMin;
			num = x - xMin;
			break;
		}
		}
		if (Mathf.Approximately(num, 0f))
		{
			return false;
		}
		float value = content.anchoredPosition.x - num;
		float min = Mathf.Min(0f, 0f - (content.rect.width - viewport.rect.width));
		value = Mathf.Clamp(value, min, 0f);
		scrollRoutine = StartCoroutine(SmoothScrollTo(new Vector2(value, content.anchoredPosition.y)));
		return true;
	}

	private IEnumerator SmoothScrollTo(Vector2 targetPos)
	{
		smoothScrollToTargetPos = targetPos;
		RectTransform content = scrollRect.content;
		Vector2 startPos = content.anchoredPosition;
		float t = 0f;
		while (t < 1f)
		{
			t += Time.deltaTime * scrollSpeed;
			content.anchoredPosition = Vector2.Lerp(startPos, targetPos, t);
			UpdateButtons();
			yield return null;
		}
		FinishScroll();
	}

	private void FinishScroll()
	{
		scrollRect.content.anchoredPosition = smoothScrollToTargetPos;
		UpdateButtons();
		UpdateCurrentLeftIndex();
		menuPageCosmetics.subCategoriesScrolling = false;
	}

	private List<RectTransform> GetChildren()
	{
		List<RectTransform> list = new List<RectTransform>();
		foreach (RectTransform item in scrollRect.content)
		{
			LayoutElement component = item.GetComponent<LayoutElement>();
			if (!component || !component.ignoreLayout)
			{
				list.Add(item);
			}
		}
		return list;
	}

	private void UpdateCurrentLeftIndex()
	{
		List<RectTransform> children = GetChildren();
		RectTransform viewport = scrollRect.viewport;
		float xMin = viewport.rect.xMin;
		float xMax = viewport.rect.xMax;
		Vector3[] array = new Vector3[4];
		for (int i = 0; i < children.Count; i++)
		{
			children[i].GetWorldCorners(array);
			float x = viewport.InverseTransformPoint(array[0]).x;
			float x2 = viewport.InverseTransformPoint(array[3]).x;
			if (x >= xMin - 0.5f && x2 <= xMax + 0.5f)
			{
				currentLeftIndex = i;
				break;
			}
		}
	}
}
