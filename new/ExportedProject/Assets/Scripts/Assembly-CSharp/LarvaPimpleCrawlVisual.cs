using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-1000)]
public class LarvaPimpleCrawlVisual : MonoBehaviour
{
	[Header("References")]
	public Transform visualRoot;

	public Transform buttTransform;

	public Transform headTransform;

	public Transform tailTransform;

	public Transform headTipTransform;

	public BotSystemSpringPoseAnimator botLimb;

	public BotSystemSpringPoseAnimatorPose idlePose;

	public BotSystemSpringPoseAnimatorPose crawlPose;

	private Vector3 buttLocalPosition;

	private Vector3 forwardLocalDirection = Vector3.forward;

	private float poseBlendTimer;

	private float crawlPhase;

	private float bodyMinFromButt;

	private float bodyMaxFromButt;

	private bool bodyBoundsCached;

	private readonly List<float> crawlPoseAmounts = new List<float>();

	private readonly List<Quaternion> crawlPoseIdleRotations = new List<Quaternion>();

	private void Awake()
	{
		if (!visualRoot)
		{
			visualRoot = base.transform;
		}
		if (!botLimb)
		{
			botLimb = GetComponentInChildren<BotSystemSpringPoseAnimator>(includeInactive: true);
		}
		if (!buttTransform)
		{
			buttTransform = RigTransformFind("Larva Middle Back Main");
		}
		if (!headTransform)
		{
			headTransform = RigTransformFind("Larva Middle Front Main");
		}
		if (!tailTransform)
		{
			tailTransform = RigTransformFind("Larva Tail Main");
		}
		if (!headTipTransform)
		{
			headTipTransform = RigTransformFind("Larva Head Main");
		}
		if ((bool)botLimb && !idlePose)
		{
			idlePose = botLimb.mainPose;
		}
		if ((bool)botLimb && !crawlPose)
		{
			crawlPose = botLimb.GetPoseByName("Jump");
		}
		VisualOnlyApply();
		AnchorCache();
		CrawlPoseCache();
	}

	private void OnEnable()
	{
		VisualOnlyApply();
		AnchorCache();
	}

	private void Update()
	{
		if (!(poseBlendTimer <= 0f))
		{
			poseBlendTimer = Mathf.Max(0f, poseBlendTimer - Time.deltaTime);
			if (!(poseBlendTimer > 0f) && (bool)botLimb && (bool)crawlPose)
			{
				botLimb.BlendToPose(crawlPose, 0.12f);
			}
		}
	}

	public void Prepare(Transform _birthOrigin, float _visibleFraction, float _openingInset)
	{
		if ((bool)_birthOrigin)
		{
			base.gameObject.SetActive(value: true);
			VisualOnlyApply();
			AnchorCache();
			CrawlPoseCache();
			crawlPhase = 0f;
			if ((bool)botLimb)
			{
				botLimb.CullingVisualOverride(0.5f);
				poseBlendTimer = 0.01f;
			}
			Tick(_birthOrigin, _visibleFraction, _openingInset, 0f, 0f, 0f, 1f, 0.35f);
		}
	}

	public void Tick(Transform _birthOrigin, float _visibleFraction, float _openingInset, float _rootWiggleAngle, float _boneWiggleAngle, float _wiggleSpeed, float _poseSpeed, float _poseAmount)
	{
		if (base.gameObject.activeInHierarchy && (bool)_birthOrigin && (bool)visualRoot)
		{
			if ((bool)botLimb)
			{
				botLimb.CullingVisualOverride(0.2f);
				botLimb.OverridePoseMotionSpeed(_poseSpeed, 0.12f);
			}
			crawlPhase += Time.deltaTime * Mathf.Max(0f, _wiggleSpeed);
			float num = Mathf.Sin(crawlPhase);
			float num2 = Mathf.Sin(crawlPhase * 1.73f + 1.1f);
			float num3 = Mathf.Cos(crawlPhase * 2.17f + 0.4f);
			Quaternion rotation = _birthOrigin.rotation * Quaternion.FromToRotation(forwardLocalDirection, Vector3.forward);
			rotation *= Quaternion.Euler((num * 0.38f + num2 * 0.16f) * _rootWiggleAngle, (num2 * 0.52f + num3 * 0.18f) * _rootWiggleAngle, (num3 * 0.42f + num * 0.14f) * _rootWiggleAngle);
			visualRoot.rotation = rotation;
			Vector3 vector = visualRoot.TransformVector(buttLocalPosition);
			float num4 = DistanceForVisibleFraction(_visibleFraction, _openingInset);
			visualRoot.position = _birthOrigin.position - vector + _birthOrigin.forward * num4;
			CrawlPoseApply(_boneWiggleAngle, _poseAmount);
		}
	}

	public void ResetVisual()
	{
		CrawlPoseReset();
		IdlePoseApply();
		poseBlendTimer = 0f;
		crawlPhase = 0f;
		if (base.gameObject.activeSelf)
		{
			base.gameObject.SetActive(value: false);
		}
	}

	public float DistanceForVisibleFraction(float _visibleFraction, float _openingInset)
	{
		if (!bodyBoundsCached)
		{
			BodyBoundsCache();
		}
		float t = Mathf.Clamp01(_visibleFraction);
		if (!bodyBoundsCached)
		{
			return Mathf.Lerp(-0.35f, -0.07f, t) - Mathf.Max(0f, _openingInset);
		}
		return Mathf.Lerp(0f - bodyMaxFromButt, 0f - bodyMinFromButt, t) - Mathf.Max(0f, _openingInset);
	}

	private void IdlePoseApply()
	{
		if (!botLimb || !idlePose)
		{
			return;
		}
		botLimb.currentPoseIdleTime = 0f;
		botLimb.ImpulseSetPose(idlePose, 0f);
		botLimb.SetTargetsFromPose(idlePose, _includeIdle: true, 0f);
		foreach (BotSystemSpringPoseAnimator.BoneSpring bone in botLimb.bones)
		{
			if (!(bone?.transform == null))
			{
				bone.transform.localRotation = bone.targetLocal;
				bone.rotationTargetTimer = 0f;
				bone.rotationTargetInstant = false;
			}
		}
		foreach (BotSystemSpringPoseAnimator.BoneSpring bone2 in botLimb.bones)
		{
			if (!(bone2?.transform == null) && bone2.spring != null)
			{
				bone2.spring.lastRotation = bone2.transform.rotation;
				bone2.spring.springVelocity = Vector3.zero;
				bone2.spring.setup = true;
			}
		}
	}

	private void VisualOnlyApply()
	{
		MonoBehaviour[] componentsInChildren = GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
		foreach (MonoBehaviour monoBehaviour in componentsInChildren)
		{
			if ((bool)monoBehaviour && !(monoBehaviour == this) && !(monoBehaviour is BotSystemSpringPoseAnimator) && !(monoBehaviour is BotSystemSpringPoseAnimatorPose))
			{
				monoBehaviour.enabled = false;
			}
		}
		Collider[] componentsInChildren2 = GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider collider in componentsInChildren2)
		{
			if ((bool)collider)
			{
				collider.enabled = false;
			}
		}
		Rigidbody[] componentsInChildren3 = GetComponentsInChildren<Rigidbody>(includeInactive: true);
		foreach (Rigidbody rigidbody in componentsInChildren3)
		{
			if ((bool)rigidbody)
			{
				rigidbody.isKinematic = true;
				rigidbody.detectCollisions = false;
			}
		}
		ParticleSystem[] componentsInChildren4 = GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		foreach (ParticleSystem particleSystem in componentsInChildren4)
		{
			if ((bool)particleSystem)
			{
				particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			}
		}
	}

	private void AnchorCache()
	{
		if ((bool)visualRoot && (bool)buttTransform && (bool)headTransform && (bool)tailTransform && (bool)headTipTransform)
		{
			buttLocalPosition = visualRoot.InverseTransformPoint(buttTransform.position);
			forwardLocalDirection = visualRoot.InverseTransformDirection(headTransform.position - buttTransform.position);
			if (forwardLocalDirection.sqrMagnitude < 0.0001f)
			{
				forwardLocalDirection = Vector3.forward;
			}
			else
			{
				forwardLocalDirection.Normalize();
			}
			BodyBoundsCache();
		}
	}

	private void BodyBoundsCache()
	{
		bodyBoundsCached = false;
		if (!visualRoot || !botLimb || !botLimb.modelRoot || !buttTransform)
		{
			return;
		}
		float num = Vector3.Dot(visualRoot.InverseTransformPoint(buttTransform.position), forwardLocalDirection);
		float num2 = float.MaxValue;
		float num3 = float.MinValue;
		MeshFilter[] componentsInChildren = botLimb.modelRoot.GetComponentsInChildren<MeshFilter>(includeInactive: true);
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			if (!meshFilter || !meshFilter.sharedMesh)
			{
				continue;
			}
			Bounds bounds = meshFilter.sharedMesh.bounds;
			for (int j = -1; j <= 1; j += 2)
			{
				for (int k = -1; k <= 1; k += 2)
				{
					for (int l = -1; l <= 1; l += 2)
					{
						Vector3 position = bounds.center + Vector3.Scale(bounds.extents, new Vector3(j, k, l));
						float num4 = Vector3.Dot(visualRoot.InverseTransformPoint(meshFilter.transform.TransformPoint(position)), forwardLocalDirection) - num;
						num2 = Mathf.Min(num2, num4);
						num3 = Mathf.Max(num3, num4);
					}
				}
			}
		}
		if (num2 != float.MaxValue && num3 != float.MinValue && !(num3 - num2 <= 0.01f))
		{
			Vector3 normalized = visualRoot.TransformDirection(forwardLocalDirection).normalized;
			bodyMinFromButt = Vector3.Dot(visualRoot.TransformVector(forwardLocalDirection * num2), normalized);
			bodyMaxFromButt = Vector3.Dot(visualRoot.TransformVector(forwardLocalDirection * num3), normalized);
			bodyBoundsCached = bodyMaxFromButt - bodyMinFromButt > 0.01f;
		}
	}

	private void CrawlPoseCache()
	{
		if ((bool)crawlPose && crawlPose.boneOffsets != null && (crawlPoseAmounts.Count != crawlPose.boneOffsets.Count || crawlPoseIdleRotations.Count != crawlPose.boneOffsets.Count))
		{
			crawlPoseAmounts.Clear();
			crawlPoseIdleRotations.Clear();
			for (int i = 0; i < crawlPose.boneOffsets.Count; i++)
			{
				BotSystemSpringPoseAnimatorPose.BoneOffset boneOffset = crawlPose.boneOffsets[i];
				crawlPoseAmounts.Add(boneOffset?.amount ?? 1f);
				crawlPoseIdleRotations.Add(boneOffset?.idleOffsetTransform ? boneOffset.idleOffsetTransform.localRotation : Quaternion.identity);
			}
			crawlPose.loop = true;
		}
	}

	private void CrawlPoseApply(float _wiggleAngle, float _poseAmount)
	{
		if (!crawlPose || crawlPose.boneOffsets == null)
		{
			return;
		}
		CrawlPoseCache();
		int num = Mathf.Min(crawlPose.boneOffsets.Count, crawlPoseAmounts.Count);
		for (int i = 0; i < num; i++)
		{
			BotSystemSpringPoseAnimatorPose.BoneOffset boneOffset = crawlPose.boneOffsets[i];
			if (boneOffset != null)
			{
				float num2 = ((num <= 1) ? 0f : ((float)i / (float)(num - 1)));
				float num3 = crawlPhase * 1.16f - num2 * MathF.PI * 2.25f;
				float x = Mathf.Sin(num3) * _wiggleAngle;
				float y = Mathf.Sin(num3 * 1.37f + 0.7f) * _wiggleAngle * 0.38f;
				float z = Mathf.Cos(num3 * 0.83f + 1.2f) * _wiggleAngle * 0.24f;
				boneOffset.amount = crawlPoseAmounts[i] * Mathf.Max(0f, _poseAmount);
				boneOffset.curveOffset = Mathf.Lerp(0f, 0.72f, num2);
				if ((bool)boneOffset.idleOffsetTransform)
				{
					boneOffset.idleOffsetTransform.localRotation = crawlPoseIdleRotations[i] * Quaternion.Euler(x, y, z);
				}
			}
		}
	}

	private void CrawlPoseReset()
	{
		if (!crawlPose || crawlPose.boneOffsets == null)
		{
			return;
		}
		int num = Mathf.Min(crawlPose.boneOffsets.Count, crawlPoseAmounts.Count);
		for (int i = 0; i < num; i++)
		{
			BotSystemSpringPoseAnimatorPose.BoneOffset boneOffset = crawlPose.boneOffsets[i];
			if (boneOffset != null)
			{
				boneOffset.amount = crawlPoseAmounts[i];
				if ((bool)boneOffset.idleOffsetTransform)
				{
					boneOffset.idleOffsetTransform.localRotation = crawlPoseIdleRotations[i];
				}
			}
		}
	}

	private Transform RigTransformFind(string _name)
	{
		Transform transform = (((bool)botLimb && (bool)botLimb.modelRoot) ? botLimb.modelRoot : null);
		if (!transform)
		{
			return null;
		}
		Transform transform2 = null;
		Transform[] componentsInChildren = transform.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform3 in componentsInChildren)
		{
			if ((bool)transform3 && !(transform3.name != _name))
			{
				if ((bool)transform2)
				{
					return null;
				}
				transform2 = transform3;
			}
		}
		return transform2;
	}
}
