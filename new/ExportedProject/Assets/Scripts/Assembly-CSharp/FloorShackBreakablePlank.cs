using System.Collections.Generic;
using UnityEngine;

public class FloorShackBreakablePlank : BreakableFloorCondition
{
	public List<BoxCollider> colliders;

	[Space]
	public AnimationCurve animCurve;

	private bool animating;

	[Space]
	public Transform animTransform01;

	private float lerp01;

	[Space]
	public Transform animTransform02;

	private float lerp02;

	private void Update()
	{
		if (animating)
		{
			Animate();
		}
	}

	private void Animate()
	{
		bool flag = false;
		if (lerp01 < 1f)
		{
			flag = true;
			lerp01 += 0.3f * Time.deltaTime;
			animTransform01.localEulerAngles = new Vector3((1f - animCurve.Evaluate(lerp01)) * -90f, 0f, 0f);
		}
		if (lerp02 < 1f)
		{
			flag = true;
			lerp02 += 0.5f * Time.deltaTime;
			animTransform02.localEulerAngles = new Vector3((1f - animCurve.Evaluate(lerp02)) * -90f, 0f, 0f);
		}
		animating = flag;
	}

	public override void BreakImpulse()
	{
		animating = true;
		Animate();
	}

	public override bool ConditionCheck()
	{
		foreach (BoxCollider collider in colliders)
		{
			if (Physics.OverlapBox(collider.transform.position, collider.transform.lossyScale / 2f, collider.transform.rotation, SemiFunc.LayerMaskGetPlayersAndPhysObjects()).Length != 0)
			{
				return false;
			}
		}
		return true;
	}
}
