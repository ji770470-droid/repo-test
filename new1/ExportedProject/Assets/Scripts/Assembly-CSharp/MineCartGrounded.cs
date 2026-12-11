using UnityEngine;

public class MineCartGrounded : MonoBehaviour
{
	[Tooltip("layers that count as ground under the wheels.")]
	public LayerMask groundMask = -1;

	[Tooltip("how long a touch keeps the wheels 'grounded' after the last overlap. stops it flickering between physics ticks.")]
	public float groundedRenewTime = 0.1f;

	private Rigidbody ownRigidbody;

	private float groundedTimer;

	public bool Grounded => groundedTimer > 0f;

	private void Awake()
	{
		ownRigidbody = GetComponentInParent<Rigidbody>();
	}

	private void Update()
	{
		GroundedTick();
	}

	private void OnTriggerStay(Collider _other)
	{
		OverrideGrounded(_other);
	}

	private void OverrideGrounded(Collider _other)
	{
		if (!_other.isTrigger && (groundMask.value & (1 << _other.gameObject.layer)) != 0 && (!ownRigidbody || !(_other.attachedRigidbody == ownRigidbody)))
		{
			groundedTimer = groundedRenewTime;
		}
	}

	private void GroundedTick()
	{
		if (groundedTimer > 0f)
		{
			groundedTimer -= Time.deltaTime;
		}
	}
}
