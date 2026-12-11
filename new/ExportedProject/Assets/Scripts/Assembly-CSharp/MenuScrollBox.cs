using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MenuScrollBox : MonoBehaviour
{
	private enum ScrollEdge
	{
		None = 0,
		Top = 1,
		Bottom = 2
	}

	private const float VISIBILITY_BUFFER = 25f;

	public RectTransform scrollSize;

	public RectTransform scroller;

	public RectTransform scrollHandle;

	public RectTransform scrollBarBackground;

	public GameObject scrollBar;

	internal float scrollAmount;

	private float scrollAmountTarget;

	private float scrollHeight;

	internal MenuPage parentPage;

	private MenuSelectableElement menuSelectableElement;

	public MenuSelectionBox menuSelectionBox;

	internal float scrollerStartPosition;

	internal float scrollerEndPosition;

	private float scrollerTopPosition;

	private float scrollHandleTargetPosition;

	public MenuElementHover menuElementHover;

	internal bool scrollBoxActive = true;

	public float heightPadding;

	private RectMask2D rectMask2D;

	internal bool scrollKeybindsDisabled;

	public bool fullPageScroll = true;

	public bool disableHiddenChildren;

	internal bool restoreSelectionOnEnter;

	internal float topInset;

	public float scrollWheelStep = 120f;

	internal bool rightStickScroll;

	private bool parentIncludesScrollBox;

	public AnimationCurve scrollAnimationCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	private float scrollAnimTime;

	private float scrollAnimDuration = 0.4f;

	private const float SCROLL_ANIM_MIN_DURATION = 0.08f;

	private const float RIGHT_STICK_SCROLL_DEADZONE = 0.15f;

	private const float STICK_SCROLL_NUDGE_SPEED = 0.25f;

	private float currentScrollAnimDuration = 0.4f;

	private float scrollHandleStartPosition;

	internal bool isAnimating;

	private MenuScrollBox menuScrollBox;

	private ScrollRect scrollRect;

	private float lastScrollerY = float.MinValue;

	private float minChildPos = float.MaxValue;

	private float maxChildPos = float.MinValue;

	private float minSelectablePos = float.MaxValue;

	private float maxSelectablePos = float.MinValue;

	private bool hasSelectableContent;

	private void Awake()
	{
		parentPage = GetComponentInParent<MenuPage>();
		menuSelectableElement = scrollBarBackground.GetComponent<MenuSelectableElement>();
		rectMask2D = GetComponentInChildren<RectMask2D>();
		menuScrollBox = GetComponentInParent<MenuScrollBox>();
		scrollRect = GetComponentInParent<ScrollRect>();
	}

	private void Start()
	{
		scrollHandleTargetPosition = scrollHandle.localPosition.y;
		scrollerTopPosition = scroller.localPosition.y;
		RecalculateScrollHeight();
	}

	internal bool RecalculateScrollHeight(bool includeInactive = true)
	{
		if (parentIncludesScrollBox)
		{
			parentPage.scrollBoxes--;
			parentIncludesScrollBox = false;
		}
		minChildPos = float.MaxValue;
		maxChildPos = float.MinValue;
		minSelectablePos = float.MaxValue;
		maxSelectablePos = float.MinValue;
		float originalHeight = 0f;
		int childIterated = 0;
		foreach (RectTransform item in scroller)
		{
			if (!(item.name == "[ALWAYS TOP CHILD]") && !(item.name == "[ALWAYS SECOND CHILD]"))
			{
				Walk(item, Vector3.zero);
			}
		}
		hasSelectableContent = scroller.GetComponentsInChildren<MenuSelectableElement>(includeInactive: true).Length != 0;
		scrollHeight = Mathf.Abs(originalHeight) + heightPadding;
		scrollerStartPosition = scrollHeight + 10f;
		scrollerEndPosition = scrollerTopPosition;
		if (scrollHeight < scrollBarBackground.rect.height)
		{
			ResetScrollToTop();
			scrollBar.SetActive(value: false);
			return false;
		}
		if ((bool)parentPage)
		{
			parentPage.scrollBoxes++;
			parentIncludesScrollBox = true;
		}
		scrollBar.SetActive(value: true);
		ResetScrollToTop();
		return true;
		void Walk(RectTransform element, Vector3 rootRelativeOffset)
		{
			if (!includeInactive && !element.gameObject.activeSelf)
			{
				return;
			}
			childIterated++;
			if (!element.name.EndsWith("[SCROLL SKIP SELF]"))
			{
				float num = element.rect.height * element.pivot.y;
				float num2 = element.localPosition.y - num + rootRelativeOffset.y;
				originalHeight = Mathf.Min(num2, originalHeight);
				minChildPos = Mathf.Min(num2, minChildPos);
				maxChildPos = Mathf.Max(num2, maxChildPos);
				MenuSelectableElement component = element.GetComponent<MenuSelectableElement>();
				if ((bool)component && component.IsInteractable())
				{
					minSelectablePos = Mathf.Min(num2, minSelectablePos);
					maxSelectablePos = Mathf.Max(num2, maxSelectablePos);
				}
			}
			foreach (Transform item2 in element)
			{
				if (item2 is RectTransform element2)
				{
					Walk(element2, rootRelativeOffset + element.localPosition);
				}
			}
		}
	}

	private void ResetScrollToTop()
	{
		scrollAmount = 0f;
		scrollHandleTargetPosition = scrollBarBackground.rect.height - scrollHandle.sizeDelta.y / 2f;
		scrollHandle.localPosition = new Vector3(scrollHandle.localPosition.x, scrollHandleTargetPosition, scrollHandle.localPosition.z);
	}

	internal bool IsChildFullyVisible(RectTransform child)
	{
		if (child == null)
		{
			return false;
		}
		if (!rectMask2D)
		{
			return true;
		}
		RectTransform rectTransform = rectMask2D.rectTransform;
		Rect rect = rectTransform.rect;
		Vector3[] array = new Vector3[4];
		child.GetWorldCorners(array);
		if (rectTransform.InverseTransformPoint(array[0]).y >= rect.yMin)
		{
			return !ChildTopHiddenByInset(child);
		}
		return false;
	}

	private bool ChildTopHiddenByInset(RectTransform child)
	{
		RectTransform rectTransform = rectMask2D.rectTransform;
		Vector3[] array = new Vector3[4];
		child.GetWorldCorners(array);
		return rectTransform.InverseTransformPoint(array[1]).y > rectTransform.rect.yMax - topInset;
	}

	private float GetChildScrollerPos(RectTransform child, float topPadding)
	{
		float num = child.rect.height * child.pivot.y;
		return scroller.InverseTransformPoint(child.position).y - num + topPadding;
	}

	private ScrollEdge GetScrollEdge(RectTransform child, float topPadding)
	{
		float childScrollerPos = GetChildScrollerPos(child, topPadding);
		float num = child.rect.height * 0.5f + 2f;
		bool num2 = minSelectablePos <= maxSelectablePos;
		float num3 = (num2 ? minSelectablePos : minChildPos);
		float num4 = (num2 ? maxSelectablePos : maxChildPos);
		if (childScrollerPos >= num4 - num)
		{
			return ScrollEdge.Top;
		}
		if (childScrollerPos <= num3 + num)
		{
			return ScrollEdge.Bottom;
		}
		return ScrollEdge.None;
	}

	internal bool ShouldScrollToChild(RectTransform child, float topPadding = 0f)
	{
		if (child == null)
		{
			return false;
		}
		if (!scrollBar.activeSelf)
		{
			return false;
		}
		if (!IsChildFullyVisible(child))
		{
			return true;
		}
		return GetScrollEdge(child, topPadding) switch
		{
			ScrollEdge.Top => scrollAmount < 0.999f, 
			ScrollEdge.Bottom => scrollAmount > 0.001f, 
			_ => false, 
		};
	}

	public void ScrollToChild(RectTransform child, float topPadding = 0f, bool alignTop = false)
	{
		if (child == null || !scrollBar.activeSelf)
		{
			return;
		}
		if (!alignTop && (bool)rectMask2D && topInset > 0f && ChildTopHiddenByInset(child))
		{
			alignTop = true;
			topPadding += topInset;
		}
		float num;
		switch (GetScrollEdge(child, topPadding))
		{
		case ScrollEdge.Top:
			num = 1f;
			break;
		case ScrollEdge.Bottom:
			num = 0f;
			break;
		default:
			if (alignTop && (bool)rectMask2D)
			{
				Vector3[] array = new Vector3[4];
				rectMask2D.rectTransform.GetWorldCorners(array);
				float y = scroller.parent.InverseTransformPoint(array[1]).y;
				child.GetWorldCorners(array);
				float y2 = scroller.parent.InverseTransformPoint(array[1]).y;
				float value = scroller.localPosition.y + (y - topPadding - y2);
				num = Mathf.Clamp01(Mathf.InverseLerp(scrollerStartPosition, scrollerEndPosition, value));
				float num2 = 10f / Mathf.Max(Mathf.Abs(scrollerStartPosition - scrollerEndPosition), 1f);
				if (num > 1f - num2)
				{
					num = 1f;
				}
				else if (num < num2)
				{
					num = 0f;
				}
			}
			else
			{
				float childScrollerPos = GetChildScrollerPos(child, topPadding);
				num = Mathf.Clamp01(Mathf.InverseLerp(minChildPos, maxChildPos, childScrollerPos));
			}
			break;
		}
		float num3 = scrollHandle.sizeDelta.y / 2f;
		float num4 = scrollBarBackground.rect.height - scrollHandle.sizeDelta.y / 2f;
		scrollHandleStartPosition = scrollHandle.localPosition.y;
		scrollHandleTargetPosition = Mathf.Lerp(num3, num4, num);
		float num5 = num4 - num3;
		float t = ((num5 > 0f) ? Mathf.Clamp01(Mathf.Abs(scrollHandleTargetPosition - scrollHandleStartPosition) / num5) : 0f);
		currentScrollAnimDuration = Mathf.Lerp(0.08f, scrollAnimDuration, t);
		scrollAnimTime = 0f;
		isAnimating = true;
	}

	public MenuSelectableElement GetTopmostVisibleSelectable()
	{
		MenuSelectableElement menuSelectableElement = null;
		MenuSelectableElement[] componentsInChildren = scroller.GetComponentsInChildren<MenuSelectableElement>();
		foreach (MenuSelectableElement menuSelectableElement2 in componentsInChildren)
		{
			if (menuSelectableElement2.IsInteractable())
			{
				if (menuSelectableElement == null)
				{
					menuSelectableElement = menuSelectableElement2;
				}
				if (IsChildPartiallyVisible(menuSelectableElement2.rectTransform))
				{
					return menuSelectableElement2;
				}
			}
		}
		return menuSelectableElement;
	}

	private bool IsChildPartiallyVisible(RectTransform child)
	{
		if (child == null)
		{
			return false;
		}
		if (!rectMask2D)
		{
			return true;
		}
		Vector3[] array = new Vector3[4];
		rectMask2D.rectTransform.GetWorldCorners(array);
		Vector3[] array2 = new Vector3[4];
		child.GetWorldCorners(array2);
		if (array2[1].y > array[0].y)
		{
			return array2[0].y < array[1].y;
		}
		return false;
	}

	private bool IsGamepadSelectionInside()
	{
		RectTransform currentMenuIDTransform = MenuManager.instance.currentMenuIDTransform;
		if ((bool)currentMenuIDTransform)
		{
			return currentMenuIDTransform.IsChildOf(scroller);
		}
		return false;
	}

	private void Update()
	{
		if (!parentPage || parentPage.scrollBoxes > 1)
		{
			scrollBoxActive = ((SemiFunc.InputMode() == InputModes.MouseAndKeyboard && !MenuManager.instance.isKeyboardNavigating) ? menuElementHover.isHovering : (!hasSelectableContent || IsGamepadSelectionInside()));
		}
		if (!scrollBar.activeSelf || !scrollBoxActive || ((bool)parentPage && !parentPage.isInteractable))
		{
			return;
		}
		if (!scrollKeybindsDisabled)
		{
			if (Input.GetMouseButton(0) && SemiFunc.InputMode() == InputModes.MouseAndKeyboard && SemiFunc.UIMouseHover(parentPage, scrollBarBackground, menuSelectableElement.menuID, 0f, 0f, menuScrollBox, scrollRect))
			{
				float num = SemiFunc.UIMouseGetLocalPositionWithinRectTransform(scrollBarBackground).y;
				if (num < scrollHandle.sizeDelta.y / 2f)
				{
					num = scrollHandle.sizeDelta.y / 2f;
				}
				if (num > scrollBarBackground.rect.height - scrollHandle.sizeDelta.y / 2f)
				{
					num = scrollBarBackground.rect.height - scrollHandle.sizeDelta.y / 2f;
				}
				scrollHandleTargetPosition = num;
			}
			if ((SemiFunc.InputMode() == InputModes.MouseAndKeyboard && !MenuManager.instance.isKeyboardNavigating) || !hasSelectableContent)
			{
				float num2 = SemiFunc.InputMovementY();
				if (num2 == 0f && !hasSelectableContent)
				{
					num2 = SemiFunc.InputUINavigate().y;
					if (SemiFunc.InputMode() == InputModes.Gamepad)
					{
						num2 = StickScrollSpeedGet(num2);
					}
				}
				if (num2 == 0f && rightStickScroll && SemiFunc.InputMode() == InputModes.Gamepad && Gamepad.current != null)
				{
					float f = Gamepad.current.rightStick.y.ReadValue();
					float num3 = Mathf.InverseLerp(0.15f, 1f, Mathf.Abs(f));
					num2 = StickScrollSpeedGet(Mathf.Sign(f) * num3);
				}
				float num4 = SemiFunc.InputScrollY();
				if (((num2 != 0f && SemiFunc.NoTextInputsActive()) || num4 != 0f) && (SemiFunc.InputMode() != InputModes.MouseAndKeyboard || MenuManager.instance.isKeyboardNavigating || fullPageScroll || SemiFunc.UIMouseHover(parentPage, scrollBarBackground, menuSelectableElement.menuID, 0f, 0f, menuScrollBox, scrollRect) || SemiFunc.UIMouseHover(parentPage, rectMask2D.rectTransform, menuSelectableElement.menuID, 0f, 0f, menuScrollBox, scrollRect)))
				{
					if (SemiFunc.NoTextInputsActive())
					{
						scrollHandleTargetPosition += num2 * 20f / (scrollHeight * 0.01f);
					}
					if (num4 != 0f)
					{
						scrollHandleTargetPosition += Mathf.Sign(num4) * scrollWheelStep / (scrollHeight * 0.01f);
					}
					if (scrollHandleTargetPosition < scrollHandle.sizeDelta.y / 2f)
					{
						scrollHandleTargetPosition = scrollHandle.sizeDelta.y / 2f;
					}
					if (scrollHandleTargetPosition > scrollBarBackground.rect.height - scrollHandle.sizeDelta.y / 2f)
					{
						scrollHandleTargetPosition = scrollBarBackground.rect.height - scrollHandle.sizeDelta.y / 2f;
					}
				}
			}
		}
		if (isAnimating)
		{
			scrollAnimTime += Time.deltaTime;
			float num5 = Mathf.Clamp01(scrollAnimTime / currentScrollAnimDuration);
			scrollHandle.localPosition = new Vector3(scrollHandle.localPosition.x, Mathf.LerpUnclamped(scrollHandleStartPosition, scrollHandleTargetPosition, scrollAnimationCurve.Evaluate(num5)), scrollHandle.localPosition.z);
			if (num5 >= 1f)
			{
				isAnimating = false;
			}
		}
		else
		{
			scrollHandle.localPosition = new Vector3(scrollHandle.localPosition.x, Mathf.Lerp(scrollHandle.localPosition.y, scrollHandleTargetPosition, Time.deltaTime * 20f), scrollHandle.localPosition.z);
		}
		float num6 = scrollHandle.sizeDelta.y / 2f;
		float num7 = scrollBarBackground.rect.height - scrollHandle.sizeDelta.y / 2f;
		scrollAmount = Mathf.InverseLerp(num6, num7, scrollHandle.localPosition.y);
		if (scrollAmount < 0f)
		{
			scrollAmount = 0f;
		}
		if (scrollAmount > 1f)
		{
			scrollAmount = 1f;
		}
		scroller.localPosition = new Vector3(scroller.localPosition.x, Mathf.Lerp(scrollerStartPosition, scrollerEndPosition, scrollAmount), scroller.localPosition.z);
	}

	private float StickScrollSpeedGet(float stickInput)
	{
		return stickInput * Mathf.Lerp(0.25f, 1f, Mathf.Abs(stickInput));
	}

	private void LateUpdate()
	{
		if (!disableHiddenChildren || !rectMask2D || Mathf.Approximately(scroller.localPosition.y, lastScrollerY))
		{
			return;
		}
		lastScrollerY = scroller.localPosition.y;
		Vector3[] array = new Vector3[4];
		rectMask2D.rectTransform.GetWorldCorners(array);
		float y = array[0].y;
		float y2 = array[1].y;
		Vector3[] array2 = new Vector3[4];
		foreach (RectTransform item in scroller)
		{
			if (!(item.name == "[ALWAYS TOP CHILD]") && !(item.name == "[ALWAYS SECOND CHILD]"))
			{
				item.GetWorldCorners(array2);
				bool flag = array2[1].y > y - 25f && array2[0].y < y2 + 25f;
				if (item.gameObject.activeSelf != flag)
				{
					item.gameObject.SetActive(flag);
				}
			}
		}
	}
}
