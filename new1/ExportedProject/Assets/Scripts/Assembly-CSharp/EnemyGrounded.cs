using System;
using System.Collections;
using UnityEngine;

public class EnemyGrounded : MonoBehaviour
{
	public Enemy enemy;

	internal bool grounded;

	public BoxCollider boxCollider;

	private bool logicActive;

	private float groundedDisableTimer;

	private int groundLayers;

	private readonly RaycastHit[] groundSweepHits = new RaycastHit[16];

	private Collider[] groundOverlapHits = new Collider[16];

	internal Vector3 colliderSizeOriginal;

	private float colliderIncreaseAmount = 1f;

	private float colliderIncreaseTimer;

	private void Awake()
	{
		enemy.Grounded = this;
		enemy.HasGrounded = true;
		if (!boxCollider.isTrigger)
		{
			Debug.LogError("EnemyGrounded: Collider is not a trigger on " + enemy.EnemyParent.name);
		}
		if (boxCollider.transform.localScale != Vector3.one)
		{
			Debug.LogError("EnemyGrounded: Scale is not 1 on " + enemy.EnemyParent.name);
		}
		if (boxCollider.transform.localPosition != Vector3.zero)
		{
			Debug.LogError("EnemyGrounded: Position is not 0 on " + enemy.EnemyParent.name);
		}
		colliderSizeOriginal = boxCollider.size;
		groundLayers = LayerMask.GetMask("Default", "PhysGrabObject", "PhysGrabObjectHinge", "PhysGrabObjectCart");
		StartCoroutine(ColliderCheck());
	}

	private void Update()
	{
		if (!grounded)
		{
			if (enemy.Rigidbody.velocity.magnitude < 0.1f)
			{
				colliderIncreaseTimer += Time.deltaTime;
			}
			else
			{
				colliderIncreaseTimer = 0f;
			}
			if (colliderIncreaseTimer >= 0.5f)
			{
				colliderIncreaseAmount += 0.5f * Time.deltaTime;
			}
		}
		if (enemy.Rigidbody.rb.linearVelocity.magnitude > 0.1f)
		{
			colliderIncreaseAmount = 1f;
		}
		boxCollider.size = colliderSizeOriginal * colliderIncreaseAmount;
	}

	private void OnDisable()
	{
		StopAllCoroutines();
		logicActive = false;
	}

	private void OnEnable()
	{
		if (!logicActive)
		{
			StartCoroutine(ColliderCheck());
		}
	}

	private IEnumerator ColliderCheck()
	{
		logicActive = true;
		yield return new WaitForSeconds(0.1f);
		while (true)
		{
			grounded = false;
			Vector3 vector = GroundHalfExtents();
			if (enemy.HasJump && enemy.Jump.surfaceJump)
			{
				Collider[] array = Physics.OverlapBox(boxCollider.transform.TransformPoint(boxCollider.center), vector, boxCollider.transform.rotation, groundLayers, QueryTriggerInteraction.Ignore);
				foreach (Collider collider in array)
				{
					GroundColliderTick(collider);
				}
			}
			else
			{
				int num = GroundOverlapHitsGet(vector);
				for (int j = 0; j < num; j++)
				{
					GroundColliderTick(groundOverlapHits[j]);
				}
			}
			if (enemy.HasJump && (bool)enemy.Jump)
			{
				groundedDisableTimer -= 0.05f;
				yield return new WaitForSeconds(0.05f);
			}
			else
			{
				groundedDisableTimer -= 0.25f;
				yield return new WaitForSeconds(0.25f);
			}
		}
	}

	internal bool GroundedSweep(float _distance)
	{
		if (groundedDisableTimer > 0f || !boxCollider || _distance <= 0f)
		{
			return false;
		}
		Vector3 halfExtents = GroundHalfExtents();
		int num = Physics.BoxCastNonAlloc(boxCollider.transform.TransformPoint(boxCollider.center), halfExtents, Vector3.down, groundSweepHits, boxCollider.transform.rotation, _distance, groundLayers, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < num; i++)
		{
			RaycastHit raycastHit = groundSweepHits[i];
			Collider collider = raycastHit.collider;
			if (GroundColliderValid(collider) && !(Vector3.Dot(raycastHit.normal, Vector3.up) < 0.35f))
			{
				return true;
			}
		}
		return false;
	}

	private Vector3 GroundHalfExtents()
	{
		Vector3 lossyScale = boxCollider.transform.lossyScale;
		lossyScale.x = Mathf.Abs(lossyScale.x);
		lossyScale.y = Mathf.Abs(lossyScale.y);
		lossyScale.z = Mathf.Abs(lossyScale.z);
		return Vector3.Scale(boxCollider.size * 0.5f, lossyScale);
	}

	private bool GroundColliderValid(Collider _collider)
	{
		if (!_collider)
		{
			return false;
		}
		return !_collider.GetComponentInParent<EnemyRigidbody>();
	}

	private void GroundColliderTick(Collider _collider)
	{
		if (!GroundColliderValid(_collider))
		{
			return;
		}
		if (enemy.HasJump && enemy.Jump.surfaceJump)
		{
			EnemyJumpSurface componentInParent = _collider.GetComponentInParent<EnemyJumpSurface>();
			if ((bool)componentInParent)
			{
				Vector3 rhs = enemy.transform.forward;
				if (enemy.HasRigidbody)
				{
					rhs = enemy.transform.position - enemy.Rigidbody.transform.position;
				}
				if (Vector3.Dot(componentInParent.transform.TransformDirection(componentInParent.jumpDirection), rhs) > 0.5f)
				{
					enemy.Jump.SurfaceJumpTrigger(componentInParent.transform.TransformDirection(componentInParent.jumpDirection));
				}
			}
		}
		if (groundedDisableTimer <= 0f)
		{
			grounded = true;
		}
	}

	private int GroundOverlapHitsGet(Vector3 _scale)
	{
		int num;
		for (num = Physics.OverlapBoxNonAlloc(boxCollider.transform.TransformPoint(boxCollider.center), _scale, groundOverlapHits, boxCollider.transform.rotation, groundLayers, QueryTriggerInteraction.Ignore); num >= groundOverlapHits.Length; num = Physics.OverlapBoxNonAlloc(boxCollider.transform.TransformPoint(boxCollider.center), _scale, groundOverlapHits, boxCollider.transform.rotation, groundLayers, QueryTriggerInteraction.Ignore))
		{
			Array.Resize(ref groundOverlapHits, groundOverlapHits.Length * 2);
		}
		return num;
	}

	public void GroundedDisable(float _time)
	{
		groundedDisableTimer = _time;
	}
}
