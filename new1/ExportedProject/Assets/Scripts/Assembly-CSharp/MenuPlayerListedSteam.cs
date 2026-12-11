using Platforms;
using UnityEngine;
using UnityEngine.UI;

public class MenuPlayerListedSteam : MonoBehaviour
{
	private MenuElementHover menuElementHover;

	private MenuPlayerListed menuPlayerListed;

	public RectTransform iconTransform;

	public RawImage icon;

	public AnimationCurve showCurve;

	public AnimationCurve hideCurve;

	private float showLerp = 0.1f;

	private void Awake()
	{
		menuElementHover = GetComponent<MenuElementHover>();
		menuPlayerListed = GetComponentInParent<MenuPlayerListed>();
	}

	private void Update()
	{
		int num = (menuPlayerListed.playerAvatar ? menuPlayerListed.playerAvatar.playerCosmetics.colorsEquipped[5] : 0);
		if (num < 0 || num >= MetaManager.instance.colors.Count)
		{
			num = 0;
		}
		Color color = MetaManager.instance.colors[num].color;
		color = Color.Lerp(color, Color.white, 0.7f);
		Color color2 = new Color(color.r, color.g, color.b, 0f);
		if (menuElementHover.isHovering)
		{
			if (!menuElementHover.JustBecameCurrentTarget && SemiFunc.InputUIClick())
			{
				MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Confirm);
				if ((bool)menuPlayerListed.playerAvatar)
				{
					PlatformManager.instance.OpenPlayerProfile(menuPlayerListed.playerAvatar);
				}
				else if (menuPlayerListed.playerPhoton != null)
				{
					PlatformManager.instance.OpenPlayerProfile(menuPlayerListed.playerPhoton.UserId);
				}
				showLerp = 0.2f;
			}
			if (showLerp < 1f)
			{
				showLerp = Mathf.Clamp01(showLerp + 3f * Time.deltaTime);
				icon.color = Color.Lerp(color2, color, showCurve.Evaluate(showLerp));
				iconTransform.localScale = Vector3.LerpUnclamped(Vector3.zero, Vector3.one, showCurve.Evaluate(showLerp));
			}
		}
		else if (showLerp > 0f)
		{
			showLerp = Mathf.Clamp01(showLerp - 5f * Time.deltaTime);
			icon.color = Color.Lerp(color2, color, hideCurve.Evaluate(showLerp));
			iconTransform.localScale = Vector3.LerpUnclamped(Vector3.zero, Vector3.one, hideCurve.Evaluate(showLerp));
		}
	}
}
