using TMPro;
using UnityEngine;

public class MenuElementCosmeticHighlight : MonoBehaviour
{
	internal SemiUI semiUI;

	internal TextMeshProUGUI text;

	internal string oldText;

	private MenuButton menuButton;

	internal RectTransform rectTransform;

	private void Awake()
	{
		semiUI = GetComponent<SemiUI>();
		text = GetComponentInChildren<TextMeshProUGUI>();
		menuButton = GetComponentInParent<MenuButton>();
		rectTransform = GetComponent<RectTransform>();
		base.transform.localScale = Vector3.zero;
	}

	private void Update()
	{
		if (string.IsNullOrEmpty(oldText))
		{
			oldText = text.text;
			if (text.text == "0")
			{
				if ((bool)menuButton)
				{
					menuButton.buttonText.margin = new Vector4(10f, 0f, 10f, 0f);
					if (menuButton.buttonText.alignment != TextAlignmentOptions.Midline)
					{
						menuButton.ResizeToText();
					}
				}
				semiUI.originalScale = Vector3.zero;
				base.transform.localScale = semiUI.originalScale;
			}
			else
			{
				if (semiUI.shrinkAndHide)
				{
					semiUI.shrinkAndHide = false;
					semiUI.scaleDuration = 0f;
				}
				semiUI.originalScale = Vector3.one;
				base.transform.localScale = semiUI.originalScale;
			}
		}
		if (!(oldText != text.text))
		{
			return;
		}
		oldText = text.text;
		if (text.text == "0")
		{
			semiUI.SemiUISpringShrinkAndHide(0.2f);
			return;
		}
		if (semiUI.shrinkAndHide)
		{
			semiUI.shrinkAndHide = false;
			semiUI.scaleDuration = 0f;
		}
		semiUI.originalScale = Vector3.one;
		base.transform.localScale = semiUI.originalScale;
		semiUI.SemiUISpringScale(0.35f, 2f, Random.Range(0.3f, 0.4f));
		if ((bool)menuButton && menuButton.buttonText.alignment == TextAlignmentOptions.Midline)
		{
			menuButton.buttonText.margin = new Vector4(10f, 0f, 25f, 0f);
		}
	}

	public void OnCompleteShrink()
	{
		if ((bool)menuButton)
		{
			menuButton.buttonText.margin = new Vector4(10f, 0f, 10f, 0f);
			if (menuButton.buttonText.alignment == TextAlignmentOptions.Midline)
			{
				menuButton.GetComponentInChildren<SemiUI>()?.SemiUISpringShakeY(5f, 2f, 0.25f);
			}
			else
			{
				menuButton.ResizeToText();
			}
		}
	}
}
