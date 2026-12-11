using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MenuPagePassword : MonoBehaviour
{
	public static MenuPagePassword instance;

	internal MenuPage menuPage;

	public MenuTextInput passwordInput;

	public SemiUI passwordSemiUI;

	public MenuButton confirmButton;

	public RectTransform confirmButtonAnimationTransform;

	public AnimationCurve confirmButtonAnimationCurve;

	private float confirmButtonAnimationLerp = 1f;

	private bool confirmButtonState;

	private bool showing;

	[Space]
	public Sprite showIconOn;

	public Sprite showIconOff;

	public RawImage showImage;

	[Space]
	public SemiUI showUI;

	public SemiUI copyUI;

	[Space]
	public LocalizedAsset localizedSkipText;

	public LocalizedAsset localizedConfirmText;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
	}

	private void Start()
	{
		menuPage = GetComponent<MenuPage>();
	}

	private void Update()
	{
		showUI.hideTimer = 0f;
		copyUI.hideTimer = 0f;
		string textCurrent = passwordInput.textCurrent;
		if (!confirmButtonState)
		{
			if (textCurrent.Length > 0)
			{
				confirmButton.buttonTextString = "Confirm";
				confirmButton.buttonText.text = localizedConfirmText?.GetLocalizedString() ?? "Confirm";
				confirmButtonAnimationLerp = 0f;
				confirmButtonState = true;
			}
		}
		else if (textCurrent.Length <= 0)
		{
			confirmButton.buttonTextString = "Skip";
			confirmButton.buttonText.text = localizedSkipText?.GetLocalizedString() ?? "Skip";
			confirmButtonAnimationLerp = 0f;
			confirmButtonState = false;
		}
		if (confirmButtonAnimationLerp < 1f)
		{
			confirmButtonAnimationLerp += Time.deltaTime * 5f;
			confirmButtonAnimationLerp = Mathf.Clamp01(confirmButtonAnimationLerp);
			confirmButtonAnimationTransform.anchoredPosition = new Vector3(0f, confirmButtonAnimationCurve.Evaluate(confirmButtonAnimationLerp) * 5f, 0f);
		}
		if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) && (!MenuManager.instance.isKeyboardNavigating || MenuManager.instance.currentMenuID == passwordInput.menuSelectableElement.menuID))
		{
			ConfirmButton();
		}
	}

	public void ToggleShowButton()
	{
		passwordSemiUI.SemiUITextFlashColor(Color.white, 0.1f);
		passwordSemiUI.SemiUISpringShakeY(2f, 5f, 0.2f);
		MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Confirm, null, 2f, 0.5f);
		showing = !showing;
		passwordInput.obscureText = !showing;
		if (showing)
		{
			passwordInput.textMain.alignment = TextAlignmentOptions.Left;
			showImage.texture = showIconOff.texture;
		}
		else
		{
			passwordInput.textMain.alignment = TextAlignmentOptions.MidlineLeft;
			showImage.texture = showIconOn.texture;
		}
		showUI.SemiUISpringShakeY(2f, 5f, 0.2f);
		passwordInput.InputTextSet();
	}

	public void CopyButton()
	{
		copyUI.SemiUISpringShakeY(2f, 5f, 0.2f);
		MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Confirm, null, 2f, 0.5f);
		GUIUtility.systemCopyBuffer = passwordInput.textCurrent;
	}

	public void ConfirmButton()
	{
		MenuManager.instance.PageReactivatePageUnderThisPage(menuPage);
		MenuManager.instance.MenuEffectPopUpClose();
		menuPage.PageStateSet(MenuPage.PageState.Closing);
		DataDirector.instance.networkPassword = passwordInput.textCurrent;
	}
}
