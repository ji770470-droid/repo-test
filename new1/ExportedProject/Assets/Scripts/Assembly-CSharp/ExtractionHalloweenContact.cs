using System.Collections.Generic;
using UnityEngine;

public class ExtractionHalloweenContact : MonoBehaviour
{
	internal struct Support
	{
		internal Collider collider;

		internal Collider ownCollider;

		internal Vector3 point;

		internal Vector3 localPoint;

		internal Vector3 ownLocalPoint;

		internal bool player;
	}

	internal uint interactionVersion;

	private float lastInteractionTime = float.NegativeInfinity;

	private const float contactGraceTime = 0.2f;

	private readonly Dictionary<(Collider own, Collider other), float> contactExitTimes = new Dictionary<(Collider, Collider), float>();

	private readonly List<(Collider own, Collider other)> expiredContacts = new List<(Collider, Collider)>();

	internal readonly Dictionary<(Collider own, Collider other), Support> contacts = new Dictionary<(Collider, Collider), Support>();

	internal readonly Dictionary<(Collider own, Collider other), Support> supports = new Dictionary<(Collider, Collider), Support>();

	internal readonly Dictionary<(Collider own, Collider other), Support> blockedAbove = new Dictionary<(Collider, Collider), Support>();

	internal ValuableObject valuable;

	internal PhysGrabObject physGrabObject;

	internal Collider[] colliders;

	private void Awake()
	{
		valuable = GetComponent<ValuableObject>();
		physGrabObject = GetComponent<PhysGrabObject>();
		colliders = GetComponentsInChildren<Collider>();
	}

	private void OnCollisionEnter(Collision _collision)
	{
		SupportUpdate(_collision);
	}

	private void OnCollisionStay(Collision _collision)
	{
		SupportUpdate(_collision);
	}

	private void OnCollisionExit(Collision _collision)
	{
		ContactEnd((own: _collision.thisCollider, other: _collision.collider));
	}

	private void ContactEnd((Collider own, Collider other) _pair)
	{
		if (contacts.ContainsKey(_pair) && !contactExitTimes.ContainsKey(_pair))
		{
			contactExitTimes[_pair] = Time.time;
		}
		blockedAbove.Remove(_pair);
	}

	private void Update()
	{
		ExpiredContactsClear();
	}

	private void ExpiredContactsClear()
	{
		if (contactExitTimes.Count == 0)
		{
			return;
		}
		expiredContacts.Clear();
		foreach (KeyValuePair<(Collider, Collider), float> contactExitTime in contactExitTimes)
		{
			if (Time.time - contactExitTime.Value >= 0.2f)
			{
				expiredContacts.Add(contactExitTime.Key);
			}
		}
		foreach (var expiredContact in expiredContacts)
		{
			contacts.Remove(expiredContact);
			supports.Remove(expiredContact);
			contactExitTimes.Remove(expiredContact);
		}
	}

	private void OnDisable()
	{
		interactionVersion++;
		contacts.Clear();
		supports.Clear();
		blockedAbove.Clear();
		contactExitTimes.Clear();
		expiredContacts.Clear();
	}

	internal void InteractionRegister()
	{
		if (SemiFunc.GameEventIsHalloween() && SemiFunc.RunIsLevel())
		{
			interactionVersion++;
			lastInteractionTime = Time.time;
		}
	}

	private void SupportUpdate(Collision _collision)
	{
		if (!SemiFunc.GameEventIsHalloween() || !SemiFunc.RunIsLevel())
		{
			return;
		}
		(Collider, Collider) tuple = (_collision.thisCollider, _collision.collider);
		if (_collision.contactCount == 0)
		{
			ContactEnd(tuple);
			return;
		}
		contactExitTimes.Remove(tuple);
		supports.Remove(tuple);
		blockedAbove.Remove(tuple);
		if (!contacts.TryGetValue(tuple, out var value))
		{
			value.player = (bool)_collision.collider.GetComponentInParent<PlayerController>() || (bool)_collision.collider.GetComponentInParent<PlayerAvatar>() || (bool)_collision.collider.GetComponentInParent<PlayerTumble>() || (bool)_collision.collider.GetComponentInParent<PlayerPhysPusher>();
		}
		if (value.player)
		{
			InteractionRegister();
		}
		for (int i = 0; i < _collision.contactCount; i++)
		{
			ContactPoint contact = _collision.GetContact(i);
			Support value2 = new Support
			{
				collider = _collision.collider,
				ownCollider = _collision.thisCollider,
				point = contact.point,
				localPoint = _collision.collider.transform.InverseTransformPoint(contact.point),
				ownLocalPoint = _collision.thisCollider.transform.InverseTransformPoint(contact.point),
				player = value.player
			};
			if (i == 0)
			{
				contacts[tuple] = value2;
			}
			float num = Vector3.Dot(contact.normal, Vector3.up);
			if (num >= 0.45f)
			{
				supports[tuple] = value2;
			}
			else if (num <= -0.45f && (bool)_collision.collider.GetComponentInParent<PhysGrabObject>() && !_collision.collider.GetComponentInParent<ValuableObject>())
			{
				blockedAbove[tuple] = value2;
			}
		}
	}

	internal bool SupportIsCurrent(Support _support)
	{
		if (!_support.collider || !_support.collider.enabled || !_support.collider.gameObject.activeInHierarchy)
		{
			return false;
		}
		if (!_support.ownCollider || !_support.ownCollider.enabled || !_support.ownCollider.gameObject.activeInHierarchy)
		{
			return false;
		}
		Vector3 vector = _support.collider.transform.TransformPoint(_support.localPoint);
		Vector3 vector2 = _support.ownCollider.transform.TransformPoint(_support.ownLocalPoint);
		if (contactExitTimes.TryGetValue((_support.ownCollider, _support.collider), out var value))
		{
			if (Time.time - value < 0.2f)
			{
				return (vector - vector2).sqrMagnitude < 0.0144f;
			}
			return false;
		}
		return (vector - vector2).sqrMagnitude < 0.0016f;
	}

	internal bool IsSettled()
	{
		if ((bool)physGrabObject.rb && Time.time - lastInteractionTime >= 0.25f && !physGrabObject.grabbed)
		{
			return physGrabObject.playerGrabbing.Count == 0;
		}
		return false;
	}
}
