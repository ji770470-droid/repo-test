using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class ArenaRacePhysGrabObjectSpawner : MonoBehaviour
{
	public ValuableVolume.Type volumeType;

	[SerializeField]
	private DebugValuableMeshes debugValuableMeshes;

	private void Start()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || Random.value < 0.5f || ((volumeType == ValuableVolume.Type.Tiny || volumeType == ValuableVolume.Type.Small || volumeType == ValuableVolume.Type.Medium) && Random.value < 0.85f))
		{
			return;
		}
		List<PrefabRef> physGrabObjectsForVolume = ArenaRace.instance.GetPhysGrabObjectsForVolume(volumeType);
		if (physGrabObjectsForVolume != null && physGrabObjectsForVolume.Count != 0)
		{
			PrefabRef prefabRef = physGrabObjectsForVolume[Random.Range(0, physGrabObjectsForVolume.Count)];
			GameObject gameObject;
			if (SemiFunc.IsMultiplayer())
			{
				Vector3 localScale = base.transform.localScale;
				object[] data = new object[3] { localScale.x, localScale.y, localScale.z };
				gameObject = PhotonNetwork.InstantiateRoomObject(prefabRef.ResourcePath, base.transform.position, base.transform.rotation, 0, data);
			}
			else
			{
				gameObject = Object.Instantiate(prefabRef.Prefab, base.transform.position, base.transform.rotation);
			}
			if ((bool)gameObject)
			{
				gameObject.transform.localScale = base.transform.localScale;
			}
			ArenaRaceTrackPiece componentInParent = GetComponentInParent<ArenaRaceTrackPiece>();
			if ((bool)componentInParent && (bool)gameObject)
			{
				componentInParent.spawnedObjects.Add(gameObject);
			}
			if ((bool)gameObject)
			{
				StartCoroutine(ReduceDurability(gameObject));
			}
		}
	}

	private IEnumerator ReduceDurability(GameObject _obj)
	{
		yield return null;
		if ((bool)_obj)
		{
			PhysGrabObjectImpactDetector component = _obj.GetComponent<PhysGrabObjectImpactDetector>();
			if ((bool)component)
			{
				component.durability *= Random.Range(0.3f, 0.5f);
			}
		}
	}
}
