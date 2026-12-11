using System;
using System.Collections.Generic;
using UnityEngine;

public class HorseLegSystem : MonoBehaviour
{
	[Serializable]
	public class HorseLeg
	{
		public Transform upperLeg;

		public Transform upperLegLookAt;

		public Transform lowerLeg;

		public Transform lowerLegLookAt;

		public Transform foot;

		internal Vector3 upperLegAimAxis;

		internal Vector3 lowerLegAimAxis;

		internal Vector3 lowerLegRestScale;

		internal float lowerLegBendSign;

		internal float restDistance;
	}

	public List<HorseLeg> legs = new List<HorseLeg>();

	public float scaleMin = 0.5f;

	public float scaleMax = 2f;

	[Tooltip("lowest the lower leg may swing from its rest pose, in degrees. raise toward 0 to stop it straightening/breaking.")]
	public float lowerLegBendMin = -170f;

	[Tooltip("furthest the lower leg may swing from its rest pose, in degrees.")]
	public float lowerLegBendMax = 170f;

	private void Start()
	{
		foreach (HorseLeg leg in legs)
		{
			LegInit(leg);
		}
		foreach (HorseLeg leg2 in legs)
		{
			LegTick(leg2);
		}
	}

	private void LateUpdate()
	{
		foreach (HorseLeg leg in legs)
		{
			LegTick(leg);
		}
	}

	private void LegInit(HorseLeg _leg)
	{
		_leg.upperLegAimAxis = _leg.upperLeg.InverseTransformDirection(_leg.upperLegLookAt.position - _leg.upperLeg.position).normalized;
		_leg.lowerLegAimAxis = _leg.lowerLeg.InverseTransformDirection(_leg.lowerLegLookAt.position - _leg.lowerLeg.position).normalized;
		Vector3 vector = SegmentFlatGet(_leg.upperLeg, _leg.upperLegAimAxis);
		Vector3 to = SegmentFlatGet(_leg.lowerLeg, _leg.lowerLegAimAxis);
		_leg.lowerLegBendSign = Mathf.Sign(Vector3.SignedAngle(vector, to, Vector3.right));
		_leg.lowerLegRestScale = _leg.lowerLeg.localScale;
		_leg.restDistance = Vector3.Distance(_leg.lowerLeg.position, _leg.upperLegLookAt.position);
	}

	private void LegTick(HorseLeg _leg)
	{
		FootFollow(_leg);
		UpperLegLook(_leg);
		LowerLegLook(_leg);
		LowerLegScale(_leg);
	}

	private void FootFollow(HorseLeg _leg)
	{
		Vector3 vector = _leg.lowerLeg.parent.InverseTransformPoint(_leg.foot.position);
		Vector3 localPosition = _leg.lowerLeg.localPosition;
		localPosition.y = vector.y;
		localPosition.z = vector.z;
		_leg.lowerLeg.localPosition = localPosition;
	}

	private void UpperLegLook(HorseLeg _leg)
	{
		float angle = HingeAngleGet(_leg.upperLeg, _leg.upperLegAimAxis, _leg.lowerLegLookAt.position);
		HingeApply(_leg.upperLeg, angle);
	}

	private void LowerLegLook(HorseLeg _leg)
	{
		Vector3 vector = SegmentFlatGet(_leg.upperLeg, _leg.upperLegAimAxis);
		Vector3 to = Vector3.ProjectOnPlane(_leg.lowerLeg.parent.InverseTransformPoint(_leg.upperLegLookAt.position) - _leg.lowerLeg.localPosition, Vector3.right);
		Vector3 targetDirection = Quaternion.AngleAxis(Mathf.Clamp(Vector3.SignedAngle(vector, to, Vector3.right) * _leg.lowerLegBendSign, lowerLegBendMin, lowerLegBendMax) * _leg.lowerLegBendSign, Vector3.right) * vector;
		float angle = HingeAngleFromDirection(_leg.lowerLegAimAxis, targetDirection);
		HingeApply(_leg.lowerLeg, angle);
	}

	private Vector3 SegmentFlatGet(Transform _bone, Vector3 _aimAxisLocal)
	{
		return Vector3.ProjectOnPlane(_bone.parent.InverseTransformDirection(_bone.TransformDirection(_aimAxisLocal)), Vector3.right);
	}

	private void LowerLegScale(HorseLeg _leg)
	{
		if (!(_leg.restDistance <= 0f))
		{
			float num = Mathf.Clamp(Vector3.Distance(_leg.lowerLeg.position, _leg.upperLegLookAt.position) / _leg.restDistance, scaleMin, scaleMax);
			Vector3 lowerLegRestScale = _leg.lowerLegRestScale;
			lowerLegRestScale.z *= num;
			_leg.lowerLeg.localScale = lowerLegRestScale;
		}
	}

	private float HingeAngleGet(Transform _bone, Vector3 _aimAxisLocal, Vector3 _targetPosition)
	{
		Vector3 targetDirection = _bone.parent.InverseTransformPoint(_targetPosition) - _bone.localPosition;
		return HingeAngleFromDirection(_aimAxisLocal, targetDirection);
	}

	private float HingeAngleFromDirection(Vector3 _aimAxisLocal, Vector3 _targetDirection)
	{
		Vector3 vector = Vector3.ProjectOnPlane(_aimAxisLocal, Vector3.right);
		Vector3 to = Vector3.ProjectOnPlane(_targetDirection, Vector3.right);
		return Vector3.SignedAngle(vector, to, Vector3.right);
	}

	private void HingeApply(Transform _bone, float _angle)
	{
		_bone.localRotation = Quaternion.AngleAxis(_angle, Vector3.right);
	}
}
