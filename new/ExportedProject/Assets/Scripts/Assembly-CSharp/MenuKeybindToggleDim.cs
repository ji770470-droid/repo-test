using System.Collections.Generic;
using UnityEngine;

public class MenuKeybindToggleDim : MonoBehaviour
{
	[Tooltip("The input toggle setting this row depends on.")]
	public InputKey toggleKey;

	[Tooltip("Whether the row applies when the toggle is on (true) or off (false).")]
	public bool activeWhenOn = true;

	[Tooltip("How dark the row gets when it doesn't apply (0 = black, 1 = unchanged).")]
	[Range(0f, 1f)]
	public float dimmedBrightness = 0.2f;

	public float fadeSpeed = 6f;

	private MenuPage parentPage;

	private float brightness = 1f;

	private bool brightnessApplied;

	private readonly List<CanvasRenderer> canvasRenderers = new List<CanvasRenderer>();

	private string TargetScheme
	{
		get
		{
			if (!(parentPage != null) || parentPage.menuPageIndex != MenuPageIndex.SettingsGamepad)
			{
				return "Keyboard&Mouse";
			}
			return "Gamepad";
		}
	}

	private void Awake()
	{
		parentPage = GetComponentInParent<MenuPage>();
	}

	private void OnEnable()
	{
		brightness = TargetBrightnessGet();
		BrightnessApply();
	}

	private void OnDisable()
	{
		brightness = 1f;
		BrightnessApply();
	}

	private void LateUpdate()
	{
		brightness = Mathf.MoveTowards(brightness, TargetBrightnessGet(), fadeSpeed * Time.unscaledDeltaTime);
		BrightnessApply();
	}

	private float TargetBrightnessGet()
	{
		if (!InputManager.instance)
		{
			return 1f;
		}
		if (InputManager.instance.InputToggleGet(toggleKey, TargetScheme) != activeWhenOn)
		{
			return dimmedBrightness;
		}
		return 1f;
	}

	private void BrightnessApply()
	{
		if (brightness >= 1f && !brightnessApplied)
		{
			return;
		}
		brightnessApplied = brightness < 1f;
		GetComponentsInChildren(includeInactive: true, canvasRenderers);
		foreach (CanvasRenderer canvasRenderer in canvasRenderers)
		{
			canvasRenderer.SetColor(new Color(a: canvasRenderer.GetColor().a, r: brightness, g: brightness, b: brightness));
		}
	}
}
