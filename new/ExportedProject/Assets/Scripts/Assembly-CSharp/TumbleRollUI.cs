using UnityEngine;
using UnityEngine.UI;

public class TumbleRollUI : SemiUI
{
	public RawImage imageBar;

	public RectTransform rectTransformLeftHead;

	public RectTransform rectTransformRightHead;

	public Color barColor = new Color(0.7f, 0.2f, 0.85f, 1f);

	public float headRotationSpeed = 900f;

	public Vector2 scootUpOffset = new Vector2(0f, 60f);

	public static TumbleRollUI instance;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	protected override void Start()
	{
		base.Start();
		instance = this;
		if ((bool)imageBar)
		{
			imageBar.color = barColor;
		}
	}

	protected override void Update()
	{
		base.Update();
		float num = headRotationSpeed * Time.deltaTime;
		if ((bool)rectTransformLeftHead)
		{
			rectTransformLeftHead.localRotation *= Quaternion.Euler(0f, 0f, 0f - num);
		}
		if ((bool)rectTransformRightHead)
		{
			rectTransformRightHead.localRotation *= Quaternion.Euler(0f, 0f, num);
		}
		if (!PlayerAvatar.instance)
		{
			return;
		}
		SemiAffectTorque activeRollAffect = PlayerAvatar.instance.activeRollAffect;
		if ((bool)activeRollAffect && PlayerAvatar.instance.isTumbling && !PlayerAvatar.instance.isDisabled)
		{
			Show();
			if ((bool)imageBar)
			{
				imageBar.rectTransform.localScale = new Vector3(activeRollAffect.TimerNormalized(), 1f, 1f);
			}
			if ((bool)TumbleWingsUI.instance && TumbleWingsUI.instance.IsShowing())
			{
				SemiUIScoot(scootUpOffset);
			}
		}
		else
		{
			Hide();
		}
	}
}
