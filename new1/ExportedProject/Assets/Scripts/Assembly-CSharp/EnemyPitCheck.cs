using System.Collections.Generic;
using UnityEngine;

public class EnemyPitCheck : MonoBehaviour
{
	private class PitCheckResult
	{
		public Transform transform;

		public bool hasGround;

		public bool pitByTrigger;

		public Vector3 groundHitPoint;

		public Vector3 triggerHitPoint;

		public bool groundHit;

		public bool triggerHit;
	}

	public List<Transform> pitCheckTransforms;

	public float pitCheckDistance = 2f;

	public bool debugGizmos;

	public bool isOverPit;

	public bool transformDirection = true;

	private float checkTimer;

	private List<PitCheckResult> debugResults = new List<PitCheckResult>();

	private int groundMask;

	private int triggersMask;

	private void Awake()
	{
		groundMask = LayerMask.GetMask("Default");
		triggersMask = LayerMask.GetMask("Triggers");
		if (!Application.isEditor)
		{
			debugGizmos = false;
		}
	}

	private void Update()
	{
		if (checkTimer <= 0f)
		{
			isOverPit = false;
		}
		if (checkTimer > 0f)
		{
			checkTimer -= Time.deltaTime;
			if (SemiFunc.PerSecond(5f, this))
			{
				PerformPitCheck();
			}
		}
	}

	public void CheckPit()
	{
		if (checkTimer <= 0f)
		{
			checkTimer = 0.2f;
			PerformPitCheck();
		}
	}

	private void PerformPitCheck()
	{
		if (pitCheckTransforms == null || pitCheckTransforms.Count == 0)
		{
			isOverPit = false;
			debugResults.Clear();
			return;
		}
		debugResults.Clear();
		bool flag = false;
		foreach (Transform pitCheckTransform in pitCheckTransforms)
		{
			if (!pitCheckTransform)
			{
				continue;
			}
			Vector3 position = pitCheckTransform.position;
			Vector3 vector = Vector3.down;
			if (transformDirection)
			{
				vector = -pitCheckTransform.up;
			}
			bool flag2 = Physics.Raycast(position, vector, out var hitInfo, pitCheckDistance, groundMask, QueryTriggerInteraction.Ignore);
			bool flag3 = Physics.Raycast(position, vector, out var hitInfo2, pitCheckDistance, triggersMask, QueryTriggerInteraction.Collide);
			bool flag4 = false;
			if (flag3)
			{
				HurtCollider componentInParent = hitInfo2.collider.GetComponentInParent<HurtCollider>();
				if ((bool)componentInParent && componentInParent.deathPit)
				{
					flag4 = true;
				}
			}
			if (flag4 || !flag2)
			{
				flag = true;
			}
			if (!debugGizmos)
			{
				continue;
			}
			PitCheckResult pitCheckResult = new PitCheckResult
			{
				transform = pitCheckTransform,
				hasGround = flag2,
				pitByTrigger = flag4,
				groundHit = flag2,
				triggerHit = flag3
			};
			if (flag2)
			{
				pitCheckResult.groundHitPoint = hitInfo.point;
			}
			if (flag3)
			{
				pitCheckResult.triggerHitPoint = hitInfo2.point;
			}
			debugResults.Add(pitCheckResult);
			if (!debugGizmos)
			{
				continue;
			}
			if (flag2)
			{
				Debug.Log($"[{pitCheckTransform.name}] Ground Hit: {hitInfo.collider.name} on layer {LayerMask.LayerToName(hitInfo.collider.gameObject.layer)} at distance {hitInfo.distance}");
				continue;
			}
			bool num = Physics.Raycast(position, vector, out var hitInfo3, pitCheckDistance, -1, QueryTriggerInteraction.Ignore);
			bool flag5 = Physics.Raycast(position, vector, out var hitInfo4, pitCheckDistance, -1, QueryTriggerInteraction.Collide);
			if (num)
			{
				Debug.Log($"[{pitCheckTransform.name}] NO Default ground found. But hit SOLID: {hitInfo3.collider.name} on layer {LayerMask.LayerToName(hitInfo3.collider.gameObject.layer)} at distance {hitInfo3.distance}");
			}
			else if (flag5)
			{
				Debug.Log($"[{pitCheckTransform.name}] NO Default ground found. But hit TRIGGER: {hitInfo4.collider.name} (isTrigger={hitInfo4.collider.isTrigger}) on layer {LayerMask.LayerToName(hitInfo4.collider.gameObject.layer)} at distance {hitInfo4.distance}");
			}
			else
			{
				Debug.Log($"[{pitCheckTransform.name}] NO ground found at all (solid or trigger). Nothing within {pitCheckDistance} units. Origin: {position}, Dir: {vector}. Ground Y position might be below {position.y - pitCheckDistance}");
			}
		}
		isOverPit = flag;
	}

	private void OnDrawGizmosSelected()
	{
		if (pitCheckTransforms == null || pitCheckTransforms.Count == 0 || debugGizmos)
		{
			return;
		}
		foreach (Transform pitCheckTransform in pitCheckTransforms)
		{
			if ((bool)pitCheckTransform)
			{
				Vector3 position = pitCheckTransform.position;
				Vector3 vector = Vector3.down;
				if (transformDirection)
				{
					vector = -pitCheckTransform.up;
				}
				Vector3 to = position + vector * pitCheckDistance;
				Gizmos.color = Color.yellow;
				Gizmos.DrawLine(position, to);
			}
		}
	}

	private void OnDrawGizmos()
	{
		if (pitCheckTransforms == null || pitCheckTransforms.Count == 0 || !debugGizmos)
		{
			return;
		}
		int num = 0;
		int num2 = 0;
		foreach (PitCheckResult debugResult in debugResults)
		{
			if (!debugResult.transform)
			{
				continue;
			}
			Vector3 position = debugResult.transform.position;
			Vector3 vector = Vector3.down;
			if (transformDirection)
			{
				vector = -debugResult.transform.up;
			}
			Vector3 to = position + vector * pitCheckDistance;
			int num3;
			if (!debugResult.pitByTrigger)
			{
				num3 = ((!debugResult.hasGround) ? 1 : 0);
				if (num3 == 0)
				{
					goto IL_00ab;
				}
			}
			else
			{
				num3 = 1;
			}
			num++;
			goto IL_00ab;
			IL_00ab:
			if (debugResult.hasGround)
			{
				num2++;
			}
			Gizmos.color = ((num3 != 0) ? Color.red : Color.green);
			Gizmos.DrawLine(position, to);
			if (debugResult.groundHit)
			{
				Gizmos.color = Color.cyan;
				Gizmos.DrawSphere(debugResult.groundHitPoint, 0.1f);
				Gizmos.DrawLine(position, debugResult.groundHitPoint);
			}
			if (debugResult.triggerHit)
			{
				Gizmos.color = (debugResult.pitByTrigger ? Color.red : Color.yellow);
				Gizmos.DrawSphere(debugResult.triggerHitPoint, 0.08f);
			}
		}
	}
}
