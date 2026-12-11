using System;
using System.Collections.Generic;
using UnityEngine;

public class SemiRaycast : MonoBehaviour
{
	[Header("Setup")]
	[SerializeField]
	private Transform raycastToTransform;

	[SerializeField]
	private LayerMask layerMask = -1;

	[SerializeField]
	private QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Ignore;

	[Header("Ignore")]
	[SerializeField]
	private List<PhysGrabObject> ignoredPhysGrabObjects = new List<PhysGrabObject>();

	private RaycastHit[] resultBuffer = new RaycastHit[64];

	private RaycastHit[] allHits = new RaycastHit[0];

	private int hitCount;

	private readonly List<Collider> ignoredColliders = new List<Collider>();

	private readonly HashSet<Collider> ignoredCollidersSet = new HashSet<Collider>();

	private bool ignoredCollidersDirty = true;

	public void SetLayerMask(LayerMask _mask)
	{
		layerMask = _mask;
	}

	public void SetTriggerInteraction(QueryTriggerInteraction _interaction)
	{
		triggerInteraction = _interaction;
	}

	public void SetIgnoredPhysGrabObjects(List<PhysGrabObject> _list)
	{
		ignoredPhysGrabObjects = new List<PhysGrabObject>(_list);
		ignoredCollidersDirty = true;
	}

	public void SetIgnoredColliders(List<Collider> _list)
	{
		ignoredColliders.Clear();
		ignoredColliders.AddRange(_list);
		ignoredCollidersDirty = true;
	}

	private void RebuildIgnoredCollidersSet()
	{
		ignoredCollidersSet.Clear();
		foreach (Collider ignoredCollider in ignoredColliders)
		{
			ignoredCollidersSet.Add(ignoredCollider);
		}
		foreach (PhysGrabObject ignoredPhysGrabObject in ignoredPhysGrabObjects)
		{
			if ((bool)ignoredPhysGrabObject)
			{
				Collider[] componentsInChildren = ignoredPhysGrabObject.GetComponentsInChildren<Collider>();
				foreach (Collider item in componentsInChildren)
				{
					ignoredCollidersSet.Add(item);
				}
			}
		}
		ignoredCollidersDirty = false;
	}

	public void IgnoreCollider(Collider _collider)
	{
		if (!ignoredColliders.Contains(_collider))
		{
			ignoredColliders.Add(_collider);
		}
		ignoredCollidersDirty = true;
	}

	public void RemoveIgnoredCollider(Collider _collider)
	{
		ignoredColliders.Remove(_collider);
		ignoredCollidersDirty = true;
	}

	public void ClearIgnoredColliders()
	{
		ignoredColliders.Clear();
		ignoredCollidersDirty = true;
	}

	public void IgnoreObject(GameObject _object)
	{
		Collider[] componentsInChildren = _object.GetComponentsInChildren<Collider>();
		foreach (Collider collider in componentsInChildren)
		{
			IgnoreCollider(collider);
		}
	}

	public void RemoveIgnoredObject(GameObject _object)
	{
		Collider[] componentsInChildren = _object.GetComponentsInChildren<Collider>();
		foreach (Collider collider in componentsInChildren)
		{
			RemoveIgnoredCollider(collider);
		}
	}

	public void IgnorePhysGrabObject(PhysGrabObject _physGrabObject)
	{
		if (!ignoredPhysGrabObjects.Contains(_physGrabObject))
		{
			ignoredPhysGrabObjects.Add(_physGrabObject);
		}
		ignoredCollidersDirty = true;
	}

	public void RemoveIgnoredPhysGrabObject(PhysGrabObject _physGrabObject)
	{
		ignoredPhysGrabObjects.Remove(_physGrabObject);
		ignoredCollidersDirty = true;
	}

	public void ClearIgnoredPhysGrabObjects()
	{
		ignoredPhysGrabObjects.Clear();
		ignoredCollidersDirty = true;
	}

	public void Cast()
	{
		Vector3 position = base.transform.position;
		Vector3 vector = raycastToTransform.position - position;
		float magnitude = vector.magnitude;
		PerformCast(position, vector.normalized, magnitude);
	}

	public void Cast(Vector3 _direction, float _distance)
	{
		PerformCast(base.transform.position, _direction.normalized, _distance);
	}

	private void PerformCast(Vector3 _origin, Vector3 _direction, float _distance)
	{
		if (ignoredCollidersDirty)
		{
			RebuildIgnoredCollidersSet();
		}
		int num = Physics.RaycastNonAlloc(_origin, _direction, resultBuffer, _distance, layerMask, triggerInteraction);
		if (num >= resultBuffer.Length)
		{
			resultBuffer = new RaycastHit[num * 2];
			num = Physics.RaycastNonAlloc(_origin, _direction, resultBuffer, _distance, layerMask, triggerInteraction);
		}
		if (ignoredCollidersSet.Count > 0)
		{
			hitCount = 0;
			for (int i = 0; i < num; i++)
			{
				if (!ignoredCollidersSet.Contains(resultBuffer[i].collider))
				{
					resultBuffer[hitCount] = resultBuffer[i];
					hitCount++;
				}
			}
		}
		else
		{
			hitCount = num;
		}
		allHits = new RaycastHit[hitCount];
		Array.Copy(resultBuffer, allHits, hitCount);
		Array.Sort(allHits, (RaycastHit raycastHit, RaycastHit raycastHit2) => raycastHit.distance.CompareTo(raycastHit2.distance));
	}

	public bool HitSomething()
	{
		return hitCount > 0;
	}

	public int HitCount()
	{
		return hitCount;
	}

	public RaycastHit GetFirstHit()
	{
		return allHits[0];
	}

	public Vector3 GetFirstHitPosition()
	{
		return allHits[0].point;
	}

	public Vector3 GetFirstHitNormal()
	{
		return allHits[0].normal;
	}

	public GameObject GetFirstHitObject()
	{
		return allHits[0].collider.gameObject;
	}

	public float GetFirstHitDistance()
	{
		return allHits[0].distance;
	}

	public RaycastHit[] GetAllHits()
	{
		return allHits;
	}

	public RaycastHit GetHitAtIndex(int _index)
	{
		return allHits[_index];
	}

	public bool HitObjectWithTag(string _tag)
	{
		for (int i = 0; i < hitCount; i++)
		{
			if (allHits[i].collider.CompareTag(_tag))
			{
				return true;
			}
		}
		return false;
	}

	public bool HitObjectWithLayer(int _layer)
	{
		for (int i = 0; i < hitCount; i++)
		{
			if (allHits[i].collider.gameObject.layer == _layer)
			{
				return true;
			}
		}
		return false;
	}

	public bool HitSpecificObject(GameObject _object)
	{
		for (int i = 0; i < hitCount; i++)
		{
			if (allHits[i].collider.gameObject == _object)
			{
				return true;
			}
		}
		return false;
	}

	private void OnDrawGizmos()
	{
		if ((bool)raycastToTransform)
		{
			Vector3 position = base.transform.position;
			Vector3 position2 = raycastToTransform.position;
			Vector3 normalized = (position2 - position).normalized;
			float num = Vector3.Distance(position, position2);
			Gizmos.color = Color.yellow;
			Gizmos.DrawLine(position, position2);
			float num2 = 0.3f;
			Vector3 vector = position2 - normalized * num2;
			Vector3 normalized2 = Vector3.Cross(normalized, Vector3.up).normalized;
			Vector3 normalized3 = Vector3.Cross(normalized2, normalized).normalized;
			Gizmos.DrawLine(position2, vector + normalized2 * num2 * 0.5f);
			Gizmos.DrawLine(position2, vector - normalized2 * num2 * 0.5f);
			Gizmos.DrawLine(position2, vector + normalized3 * num2 * 0.5f);
			Gizmos.DrawLine(position2, vector - normalized3 * num2 * 0.5f);
			Gizmos.color = new Color(1f, 0.5f, 0f);
			float num3 = 0.15f;
			float num4 = 0.25f;
			int num5 = Mathf.FloorToInt(num / num4);
			for (int i = 1; i <= num5; i++)
			{
				Vector3 vector2 = position + normalized * (num4 * (float)i);
				Vector3 vector3 = vector2 - normalized * num3;
				Gizmos.DrawLine(vector2, vector3 + normalized2 * num3 * 0.5f);
				Gizmos.DrawLine(vector2, vector3 - normalized2 * num3 * 0.5f);
				Gizmos.DrawLine(vector2, vector3 + normalized3 * num3 * 0.5f);
				Gizmos.DrawLine(vector2, vector3 - normalized3 * num3 * 0.5f);
			}
		}
	}
}
