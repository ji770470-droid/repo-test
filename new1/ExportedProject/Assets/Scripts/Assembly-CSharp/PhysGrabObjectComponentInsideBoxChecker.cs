using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class PhysGrabObjectComponentInsideBoxChecker : MonoBehaviour
{
	[Serializable]
	public class LayerMasks
	{
		public LayerMask[] layerMask;

		public float checkInterval;

		[HideInInspector]
		public float timer;
	}

	[Serializable]
	public class LookForValuableTypes
	{
		public ValuableVolume.Type volumeType;

		public bool includeBigger;

		public bool includeSmaller;
	}

	public List<LayerMasks> layerMasksToCheck;

	public List<MonoBehaviour> componentTypesToFind = new List<MonoBehaviour>();

	public UnityEvent<List<PhysGrabObject>> onObjectsFound;

	public UnityEvent onNoObjectsFound;

	public bool checkForValuableTypes;

	public List<LookForValuableTypes> lookForValuableTypes = new List<LookForValuableTypes>();

	private List<Type> cachedTypes = new List<Type>();

	internal List<PhysGrabObject> foundObjects = new List<PhysGrabObject>();

	private void Start()
	{
		foreach (MonoBehaviour item in componentTypesToFind)
		{
			if ((bool)item)
			{
				cachedTypes.Add(item.GetType());
			}
		}
	}

	private void Update()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		foreach (LayerMasks item in layerMasksToCheck)
		{
			if (item.timer >= item.checkInterval)
			{
				item.timer = 0f;
				foundObjects.Clear();
				Collider[] array = Physics.OverlapBox(base.transform.position, base.transform.lossyScale / 2f, base.transform.rotation, item.layerMask[0]);
				for (int i = 0; i < array.Length; i++)
				{
					PhysGrabObject componentInParent = array[i].GetComponentInParent<PhysGrabObject>();
					if ((bool)componentInParent && !foundObjects.Contains(componentInParent))
					{
						bool num = cachedTypes.Count <= 0 || HasAnyComponentType(componentInParent.gameObject);
						bool flag = !checkForValuableTypes || MatchesValuableTypeFilter(componentInParent);
						if (num & flag)
						{
							foundObjects.Add(componentInParent);
						}
					}
				}
				if (foundObjects.Count > 0)
				{
					onObjectsFound.Invoke(foundObjects);
				}
				else
				{
					onNoObjectsFound.Invoke();
				}
			}
			item.timer += Time.deltaTime;
		}
	}

	private bool HasAnyComponentType(GameObject _gameObject)
	{
		foreach (Type cachedType in cachedTypes)
		{
			if ((bool)_gameObject.GetComponentInParent(cachedType))
			{
				return true;
			}
		}
		return false;
	}

	private bool MatchesValuableTypeFilter(PhysGrabObject _physGrabObject)
	{
		ValuableObject component = _physGrabObject.GetComponent<ValuableObject>();
		if (!component)
		{
			return false;
		}
		int volumeType = (int)component.volumeType;
		foreach (LookForValuableTypes lookForValuableType in lookForValuableTypes)
		{
			int volumeType2 = (int)lookForValuableType.volumeType;
			if (volumeType == volumeType2)
			{
				return true;
			}
			if (lookForValuableType.includeBigger && volumeType > volumeType2)
			{
				return true;
			}
			if (lookForValuableType.includeSmaller && volumeType < volumeType2)
			{
				return true;
			}
		}
		return false;
	}

	private void OnDrawGizmos()
	{
		Gizmos.color = new Color(0f, 0.5f, 1f, 0.3f);
		Gizmos.matrix = base.transform.localToWorldMatrix;
		Gizmos.DrawCube(Vector3.zero, Vector3.one);
		Gizmos.color = new Color(0f, 0f, 1f, 0.6f);
		Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
	}
}
