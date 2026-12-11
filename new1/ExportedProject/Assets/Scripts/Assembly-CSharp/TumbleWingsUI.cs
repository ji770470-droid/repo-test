using UnityEngine;
using UnityEngine.UI;

public class TumbleWingsUI : SemiUI
{
	public RawImage imageBar;

	public RectTransform rectTransformLeftWing;

	public RectTransform rectTransformRightWing;

	public static TumbleWingsUI instance;

	internal ItemUpgradePlayerTumbleWingsLogic itemUpgradePlayerTumbleWingsLogic;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	protected override void Start()
	{
		base.Start();
		instance = this;
	}

	protected override void Update()
	{
		base.Update();
		if (!PlayerAvatar.instance)
		{
			return;
		}
		if (!PlayerAvatar.instance.isTumbling || PlayerAvatar.instance.isDisabled)
		{
			Hide();
			return;
		}
		SemiAffectZeroGravity activeZeroGravityAffect = PlayerAvatar.instance.activeZeroGravityAffect;
		if ((bool)activeZeroGravityAffect && activeZeroGravityAffect.TimerNormalized() > 0f)
		{
			Show();
			imageBar.rectTransform.localScale = new Vector3(activeZeroGravityAffect.TimerNormalized(), 1f, 1f);
		}
		else if (!PlayerAvatar.instance.upgradeTumbleWingsVisualsActive || ((bool)itemUpgradePlayerTumbleWingsLogic && itemUpgradePlayerTumbleWingsLogic.tumbleWingTimer <= 0f))
		{
			Hide();
		}
		else if ((bool)itemUpgradePlayerTumbleWingsLogic)
		{
			imageBar.rectTransform.localScale = new Vector3(itemUpgradePlayerTumbleWingsLogic.tumbleWingTimer / 1f, 1f, 1f);
		}
		float num = -54f;
		float num2 = 50f;
		float num3 = Mathf.Sin(Time.time * num2) * num;
		rectTransformLeftWing.localRotation = Quaternion.Euler(0f, 0f, -24f - num3);
		rectTransformRightWing.localRotation = Quaternion.Euler(0f, 0f, 24f + num3);
	}

	public bool IsShowing()
	{
		if (!PlayerAvatar.instance)
		{
			return false;
		}
		if (!PlayerAvatar.instance.isTumbling || PlayerAvatar.instance.isDisabled)
		{
			return false;
		}
		if ((bool)PlayerAvatar.instance.activeZeroGravityAffect && PlayerAvatar.instance.activeZeroGravityAffect.TimerNormalized() > 0f)
		{
			return true;
		}
		if (!PlayerAvatar.instance.upgradeTumbleWingsVisualsActive)
		{
			return false;
		}
		if ((bool)itemUpgradePlayerTumbleWingsLogic && itemUpgradePlayerTumbleWingsLogic.tumbleWingTimer <= 0f)
		{
			return false;
		}
		return true;
	}
}
