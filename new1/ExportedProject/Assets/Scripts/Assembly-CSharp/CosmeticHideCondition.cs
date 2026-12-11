using System.Collections.Generic;
using UnityEngine;

public class CosmeticHideCondition : MonoBehaviour
{
	private bool hidden;

	private bool hiddenPrevious;

	private bool initialized;

	private float hiddenLerp;

	public List<SemiFunc.CosmeticType> cosmeticTypeList;

	public List<CosmeticCustomCondition.Type> customList;

	public List<PlayerAvatarVisuals.Pose> playerPosesList;

	public List<CosmeticAsset> cosmeticList;

	private void Awake()
	{
		if (Debug.isDebugBuild && GetComponents<CosmeticHideCondition>().Length > 1)
		{
			Cosmetic componentInParent = GetComponentInParent<Cosmetic>();
			Debug.LogError("<b><color=yellow>" + componentInParent.name.Replace("(Clone)", "") + "</color></b> has multiple <b>Hide Conditions</b> on the same game object!", base.gameObject);
		}
	}

	private void Update()
	{
		Animate();
	}

	public void Setup(bool _hidden)
	{
		hidden = _hidden;
		if (!initialized)
		{
			if (hidden)
			{
				hiddenLerp = 0f;
				base.transform.localScale = Vector3.zero;
			}
			else
			{
				hiddenLerp = 1f;
				base.transform.localScale = Vector3.one;
			}
			initialized = true;
		}
	}

	internal void AnimateInstant()
	{
		if (!hidden)
		{
			hiddenLerp = 1f;
			base.transform.localScale = Vector3.one;
		}
		else
		{
			hiddenLerp = 0f;
			base.transform.localScale = Vector3.zero;
		}
	}

	private void Animate()
	{
		if (!hidden && hiddenLerp < 1f)
		{
			hiddenLerp += 3f * Time.deltaTime;
			hiddenLerp = Mathf.Clamp01(hiddenLerp);
			base.transform.localScale = Vector3.one * AssetManager.instance.animationCurvePopOut.Evaluate(hiddenLerp);
		}
		else if (hidden && hiddenLerp > 0f)
		{
			hiddenLerp -= 5f * Time.deltaTime;
			hiddenLerp = Mathf.Clamp01(hiddenLerp);
			base.transform.localScale = Vector3.one * AssetManager.instance.animationCurveEaseInOut.Evaluate(hiddenLerp);
		}
	}

	private IEnumerable<CosmeticCustomCondition.Type> GetCosmeticCustomConditionTypes()
	{
		return CosmeticCustomCondition.GetTypes();
	}

	private IEnumerable<SemiFunc.CosmeticType> GetCosmeticTypes()
	{
		return SemiFunc.CosmeticGetTypes();
	}
}
