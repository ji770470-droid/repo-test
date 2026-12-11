using System.Collections.Generic;
using UnityEngine;

public class SoftCollider : MonoBehaviour
{
	private List<Rigidbody> rigidbodies = new List<Rigidbody>();

	private Collider softCollider;

	private void Awake()
	{
		softCollider = GetComponent<Collider>();
		softCollider.isTrigger = true;
		base.gameObject.layer = LayerMask.NameToLayer("Triggers");
	}

	private void FixedUpdate()
	{
		if (rigidbodies.Count <= 0)
		{
			return;
		}
		List<Rigidbody> list = new List<Rigidbody>();
		foreach (Rigidbody rigidbody in rigidbodies)
		{
			if (!rigidbody || rigidbody.isKinematic || !rigidbody.gameObject.activeInHierarchy)
			{
				list.Add(rigidbody);
				continue;
			}
			Vector3 vector = rigidbody.position - softCollider.bounds.center;
			vector.y = 0f;
			rigidbody.AddForce(rigidbody.mass * vector.normalized * 20f, ForceMode.Acceleration);
		}
		foreach (Rigidbody item in list)
		{
			rigidbodies.Remove(item);
		}
	}

	private void OnTriggerEnter(Collider _other)
	{
		Rigidbody rigidbody = GetRigidbody(_other);
		if (!(rigidbody == null) && !rigidbodies.Contains(rigidbody))
		{
			rigidbodies.Add(rigidbody);
		}
	}

	private void OnTriggerExit(Collider _other)
	{
		Rigidbody rigidbody = GetRigidbody(_other);
		if (!(rigidbody == null) && rigidbodies.Contains(rigidbody))
		{
			rigidbodies.Remove(rigidbody);
		}
	}

	private Rigidbody GetRigidbody(Collider _collider)
	{
		if (_collider.gameObject.layer == LayerMask.NameToLayer("CollisionCheck") || _collider.isTrigger)
		{
			return null;
		}
		PlayerController componentInParent = _collider.GetComponentInParent<PlayerController>();
		if ((bool)componentInParent)
		{
			return componentInParent.rb;
		}
		PhysGrabObject componentInParent2 = _collider.GetComponentInParent<PhysGrabObject>();
		if ((bool)componentInParent2)
		{
			return componentInParent2.rb;
		}
		return null;
	}
}
