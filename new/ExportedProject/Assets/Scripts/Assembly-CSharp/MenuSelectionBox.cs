using UnityEngine;
using UnityEngine.UI;

public class MenuSelectionBox : MonoBehaviour
{
	public static MenuSelectionBox instance;

	internal Vector3 targetPosition;

	internal Vector3 targetScale;

	private Vector3 currentScale;

	internal RawImage rawImage;

	internal RectTransform rectTransform;

	internal Vector3 originalPos;

	internal Vector3 originalScale;

	private float activeTargetTimer;

	private float prevPosTimer;

	private Vector3 prevPos;

	private Vector3 currentPos;

	private float clickTimer;

	private Color flashColor;

	internal MenuPage menuPage;

	internal bool firstSelection = true;

	internal bool isInScrollBox;

	internal MenuScrollBox menuScrollBox;

	internal MenuElementCosmeticCategoryScroll categoryScroll;

	private static readonly Color colorIdleDefault = new Color(0.08f, 0.2f, 0.4f, 0.75f);

	private static readonly Color colorMovingDefault = new Color(0.2f, 0.5f, 1f, 1f);

	private MenuSelectionBoxColor colorOverride;

	public AnimationCurve pulsateInCurve;

	public AnimationCurve pulsateOutCurve;

	private float pulsateLerp;

	private bool pulsateState;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		rawImage = GetComponentInChildren<RawImage>();
		menuPage = GetComponentInParent<MenuPage>();
		rectTransform = GetComponent<RectTransform>();
		menuScrollBox = GetComponentInParent<MenuScrollBox>();
		categoryScroll = GetComponentInParent<MenuElementCosmeticCategoryScroll>();
	}

	private void Start()
	{
		targetPosition = base.transform.localPosition;
		targetScale = base.transform.localScale * 100f;
		originalPos = base.transform.localPosition;
		originalScale = base.transform.localScale;
		menuPage.selectionBox = this;
		isInScrollBox = false;
		if ((bool)menuScrollBox || (bool)categoryScroll)
		{
			isInScrollBox = true;
		}
		else
		{
			instance = this;
		}
		MenuManager.instance.SelectionBoxAdd(this);
	}

	private void Update()
	{
		if (menuPage.currentPageState != MenuPage.PageState.Active && !menuPage.addedPageOnTop)
		{
			rawImage.color = new Color(0.4f, 0.08f, 0.015f, 0f);
			RectTransform component = menuPage.GetComponent<RectTransform>();
			base.transform.localPosition = new Vector3(component.rect.width / 2f, component.rect.height / 2f, base.transform.localPosition.z);
			currentScale = new Vector3(0f, 0f, 1f);
			targetScale = currentScale * 100f;
			targetPosition = rectTransform.localPosition;
			activeTargetTimer = 0f;
			firstSelection = true;
			clickTimer = 0f;
			return;
		}
		if (MenuManager.instance.activeSelectionBox != this)
		{
			activeTargetTimer = 0f;
			rawImage.color = new Color(0.4f, 0.08f, 0.015f, 0f);
		}
		if (activeTargetTimer <= 0f && clickTimer <= 0f && rawImage.color.a < 0.001f)
		{
			currentScale = Vector3.zero;
			if (base.transform.localScale != Vector3.zero)
			{
				base.transform.localScale = Vector3.zero;
			}
			rectTransform.localPosition = targetPosition;
			return;
		}
		if (prevPosTimer <= 0f)
		{
			prevPos = currentPos;
			currentPos = base.transform.localPosition;
			prevPosTimer = 1f / 120f;
		}
		else
		{
			prevPosTimer -= Time.deltaTime;
		}
		if (rawImage.color.a < 0.001f)
		{
			currentScale = Vector3.zero;
			rectTransform.localPosition = targetPosition;
		}
		else if (isInScrollBox)
		{
			rectTransform.localPosition = targetPosition;
		}
		else
		{
			rectTransform.localPosition = Vector3.Lerp(rectTransform.localPosition, targetPosition, 20f * Time.deltaTime);
		}
		currentScale = Vector3.Lerp(currentScale, targetScale / 100f, 20f * Time.deltaTime);
		pulsateLerp += 3f * Time.deltaTime;
		pulsateLerp = Mathf.Clamp01(pulsateLerp);
		Vector3 vector = ((!pulsateState) ? Vector3.LerpUnclamped(Vector3.one, -Vector3.one, pulsateOutCurve.Evaluate(pulsateLerp)) : Vector3.LerpUnclamped(-Vector3.one, Vector3.one, pulsateInCurve.Evaluate(pulsateLerp)));
		if (pulsateLerp >= 1f)
		{
			pulsateLerp = 0f;
			pulsateState = !pulsateState;
		}
		base.transform.localScale = currentScale + vector * 0.01f;
		if (activeTargetTimer > 0f)
		{
			activeTargetTimer -= Time.deltaTime;
			Color color = (colorOverride ? colorOverride.colorIdle : colorIdleDefault);
			Color color2 = (colorOverride ? colorOverride.colorMoving : colorMovingDefault);
			if (Vector3.Distance(base.transform.localPosition, targetPosition) <= 5f)
			{
				prevPos = currentPos;
			}
			rawImage.color = Color.Lerp(color, color2, Vector3.Distance(prevPos, currentPos) * 0.5f);
		}
		else
		{
			Color color3 = new Color(0.4f, 0.08f, 0.015f, 0f);
			rawImage.color = Color.Lerp(rawImage.color, color3, 10f * Time.deltaTime);
		}
		ClickColorAnimate();
	}

	public void MenuSelectionBoxSetTarget(Vector3 pos, Vector3 scale, MenuPage parentPage, bool _isInScrollBox, MenuScrollBox _menuScrollBox, MenuElementCosmeticCategoryScroll _categoryScroll, Vector2 customScale = default(Vector2), MenuSelectionBoxColor _colorOverride = null)
	{
		if (_isInScrollBox != isInScrollBox || (_isInScrollBox && (_menuScrollBox != menuScrollBox || _categoryScroll != categoryScroll)))
		{
			MenuSelectionBox menuSelectionBox = MenuManager.instance.SelectionBoxGetCorrect(parentPage, _menuScrollBox, _categoryScroll);
			if ((bool)menuSelectionBox)
			{
				MenuManager.instance.SetActiveSelectionBox(menuSelectionBox);
				parentPage.selectionBox = menuSelectionBox;
				menuSelectionBox.Reinstate();
				menuSelectionBox.MenuSelectionBoxSetTarget(pos, scale, parentPage, _isInScrollBox, _menuScrollBox, _categoryScroll, customScale, _colorOverride);
			}
			return;
		}
		MenuManager.instance.SetActiveSelectionBox(this);
		if (instance != this)
		{
			Reinstate();
		}
		colorOverride = _colorOverride;
		if (firstSelection)
		{
			firstSelection = false;
			base.transform.localPosition = pos;
			currentScale = Vector3.zero;
			base.transform.localScale = currentScale;
			targetPosition = pos;
			targetScale = scale;
		}
		else
		{
			pos = new Vector3(pos.x, pos.y, 0f);
			targetPosition = pos;
			targetScale = scale + new Vector3(customScale.x, customScale.y, 0f);
			float num = targetScale.y * 0.2f;
			targetScale += new Vector3(num, num, 0f);
			targetPosition += new Vector3(0f, 0f, 0f);
			activeTargetTimer = 0.2f;
		}
	}

	public void SetClick(Color color)
	{
		flashColor = color;
		clickTimer = 1f;
	}

	private void ClickColorAnimate()
	{
		if (!(clickTimer <= 0f))
		{
			Color color = flashColor;
			Color color2 = (colorOverride ? colorOverride.colorIdle : colorIdleDefault);
			rawImage.color = Color.Lerp(color, color2, 1f - clickTimer);
			clickTimer -= Time.deltaTime * 10f;
		}
	}

	private void OnEnable()
	{
		base.transform.localPosition = originalPos;
		currentScale = originalScale;
		base.transform.localScale = originalScale;
		targetScale = originalScale * 100f;
		targetPosition = originalPos;
	}

	private void OnDestroy()
	{
		MenuManager.instance.SelectionBoxRemove(this);
	}

	public void Reinstate()
	{
		instance = this;
	}
}
