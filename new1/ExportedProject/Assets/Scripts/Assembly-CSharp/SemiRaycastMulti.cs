using System.Collections.Generic;
using UnityEngine;

public class SemiRaycastMulti : MonoBehaviour
{
	[Header("Settings")]
	[SerializeField]
	private LayerMask layerMask = -1;

	[SerializeField]
	private QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Ignore;

	[Header("Ignore")]
	[SerializeField]
	private List<PhysGrabObject> ignoredPhysGrabObjects = new List<PhysGrabObject>();

	private SemiRaycast[] children;

	private readonly List<Collider> ignoredColliders = new List<Collider>();

	private List<RaycastHit> combinedHits = new List<RaycastHit>();

	private int combinedHitCount;

	private bool settingsDirty = true;

	private void Awake()
	{
		FetchChildren();
	}

	public void FetchChildren()
	{
		children = GetComponentsInChildren<SemiRaycast>();
		settingsDirty = true;
	}

	private void PushSettings()
	{
		for (int i = 0; i < children.Length; i++)
		{
			children[i].SetLayerMask(layerMask);
			children[i].SetTriggerInteraction(triggerInteraction);
			children[i].SetIgnoredPhysGrabObjects(ignoredPhysGrabObjects);
			if (ignoredColliders.Count > 0)
			{
				children[i].SetIgnoredColliders(ignoredColliders);
			}
		}
		settingsDirty = false;
	}

	public void IgnorePhysGrabObject(PhysGrabObject _physGrabObject)
	{
		if (!ignoredPhysGrabObjects.Contains(_physGrabObject))
		{
			ignoredPhysGrabObjects.Add(_physGrabObject);
		}
		settingsDirty = true;
	}

	public void RemoveIgnoredPhysGrabObject(PhysGrabObject _physGrabObject)
	{
		ignoredPhysGrabObjects.Remove(_physGrabObject);
		settingsDirty = true;
	}

	public void ClearIgnoredPhysGrabObjects()
	{
		ignoredPhysGrabObjects.Clear();
		settingsDirty = true;
	}

	public void IgnoreCollider(Collider _collider)
	{
		if (!ignoredColliders.Contains(_collider))
		{
			ignoredColliders.Add(_collider);
		}
		settingsDirty = true;
	}

	public void RemoveIgnoredCollider(Collider _collider)
	{
		ignoredColliders.Remove(_collider);
		settingsDirty = true;
	}

	public void ClearIgnoredColliders()
	{
		ignoredColliders.Clear();
		settingsDirty = true;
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

	public void CastAll()
	{
		if (settingsDirty)
		{
			PushSettings();
		}
		combinedHits.Clear();
		for (int i = 0; i < children.Length; i++)
		{
			children[i].Cast();
			if (children[i].HitSomething())
			{
				RaycastHit[] allHits = children[i].GetAllHits();
				for (int j = 0; j < allHits.Length; j++)
				{
					combinedHits.Add(allHits[j]);
				}
			}
		}
		combinedHits.Sort((RaycastHit raycastHit, RaycastHit raycastHit2) => raycastHit.distance.CompareTo(raycastHit2.distance));
		combinedHitCount = combinedHits.Count;
	}

	public bool AnyHitSomething()
	{
		return combinedHitCount > 0;
	}

	public int TotalHitCount()
	{
		return combinedHitCount;
	}

	public RaycastHit GetClosestHit()
	{
		return combinedHits[0];
	}

	public Vector3 GetClosestHitPosition()
	{
		return combinedHits[0].point;
	}

	public Vector3 GetClosestHitNormal()
	{
		return combinedHits[0].normal;
	}

	public GameObject GetClosestHitObject()
	{
		return combinedHits[0].collider.gameObject;
	}

	public float GetClosestHitDistance()
	{
		return combinedHits[0].distance;
	}

	public List<RaycastHit> GetAllCombinedHits()
	{
		return combinedHits;
	}

	public bool AnyHitObjectWithTag(string _tag)
	{
		for (int i = 0; i < combinedHitCount; i++)
		{
			if (combinedHits[i].collider.CompareTag(_tag))
			{
				return true;
			}
		}
		return false;
	}

	public bool AnyHitObjectWithLayer(int _layer)
	{
		for (int i = 0; i < combinedHitCount; i++)
		{
			if (combinedHits[i].collider.gameObject.layer == _layer)
			{
				return true;
			}
		}
		return false;
	}

	public bool AnyHitSpecificObject(GameObject _object)
	{
		for (int i = 0; i < combinedHitCount; i++)
		{
			if (combinedHits[i].collider.gameObject == _object)
			{
				return true;
			}
		}
		return false;
	}

	public SemiRaycast[] GetChildren()
	{
		return children;
	}

	public SemiRaycast GetChild(int _index)
	{
		return children[_index];
	}

	public int ChildCount()
	{
		return children.Length;
	}

	public bool ChildHitSomething(int _index)
	{
		return children[_index].HitSomething();
	}
}
