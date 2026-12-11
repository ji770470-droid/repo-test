using System;
using System.Collections.Generic;
using UnityEngine;

public class CosmeticOffsetCondition : MonoBehaviour
{
	[Serializable]
	public class Offset
	{
		public string setupName;

		internal Transform mainTransform;

		[Space]
		public List<SemiFunc.CosmeticType> cosmeticTypes;

		[Space]
		public List<CosmeticCustomCondition.Type> customTypes;

		[Space]
		public List<PlayerAvatarVisuals.Pose> playerPoses;

		[Space]
		public List<CosmeticAsset> cosmetics;

		[Space]
		public Vector3 position;

		public Vector3 rotation;

		public Vector3 scale = Vector3.one;

		[Space]
		public float lerpSpeed = 3f;

		public GameObject debugObject;

		private IEnumerable<CosmeticCustomCondition.Type> GetCosmeticCustomConditionTypes()
		{
			return CosmeticCustomCondition.GetTypes();
		}

		private IEnumerable<SemiFunc.CosmeticType> GetCosmeticTypes()
		{
			return SemiFunc.CosmeticGetTypes();
		}
	}

	internal PlayerCosmetics playerCosmetics;

	private bool initialized;

	public List<Offset> offsets;

	internal Offset offsetCurrent;

	private Offset offsetPrevious;

	private Vector3 positionDefault;

	private Vector3 rotationDefault;

	private Vector3 scaleDefault;

	private Vector3 positionPrevious;

	private Vector3 rotationPrevious;

	private Vector3 scalePrevious;

	private Vector3 positionNew;

	private Vector3 rotationNew;

	private Vector3 scaleNew;

	private float lerp;

	private float lerpSpeed = 3f;

	[Tooltip("Optional. Drag the sibling cosmetic's root prefab here to override the auto-detected sibling for the buttons below.")]
	public Cosmetic siblingCosmeticOverride;

	private void Awake()
	{
		positionDefault = base.transform.localPosition;
		rotationDefault = base.transform.localEulerAngles;
		scaleDefault = base.transform.localScale;
		if (Debug.isDebugBuild && GetComponents<CosmeticOffsetCondition>().Length > 1)
		{
			Cosmetic componentInParent = GetComponentInParent<Cosmetic>();
			Debug.LogError("<b><color=yellow>" + componentInParent.name.Replace("(Clone)", "") + "</color></b> has multiple <b>Offset Conditions</b> on the same game object!", base.gameObject);
		}
	}

	private void Update()
	{
		NewOffset();
		Animate();
	}

	internal void NewOffset()
	{
		if (offsetCurrent != offsetPrevious || !initialized)
		{
			initialized = true;
			lerp = 0f;
			positionPrevious = base.transform.localPosition;
			rotationPrevious = base.transform.localEulerAngles;
			scalePrevious = base.transform.localScale;
			if (offsetCurrent != null)
			{
				positionNew = offsetCurrent.position;
				rotationNew = offsetCurrent.rotation;
				scaleNew = offsetCurrent.scale;
				lerpSpeed = offsetCurrent.lerpSpeed;
			}
			else
			{
				positionNew = positionDefault;
				rotationNew = rotationDefault;
				scaleNew = scaleDefault;
			}
			offsetPrevious = offsetCurrent;
		}
	}

	internal void AnimateInstant()
	{
		lerp = 1f;
		base.transform.localPosition = positionNew;
		base.transform.localRotation = Quaternion.Euler(rotationNew);
		base.transform.localScale = scaleNew;
	}

	private void Animate()
	{
		if (lerp < 1f)
		{
			lerp += lerpSpeed * Time.deltaTime;
			float t = AssetManager.instance.animationCurvePopOut.Evaluate(lerp);
			base.transform.localPosition = Vector3.LerpUnclamped(positionPrevious, positionNew, t);
			base.transform.localRotation = Quaternion.LerpUnclamped(Quaternion.Euler(rotationPrevious), Quaternion.Euler(rotationNew), t);
			base.transform.localScale = Vector3.LerpUnclamped(scalePrevious, scaleNew, t);
		}
	}
}
