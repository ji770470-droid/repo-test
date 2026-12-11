using System.Collections;
using UnityEngine;

public class ShopKeycard : MonoBehaviour
{
	public static ShopKeycard instance;

	private PhysGrabObject physGrabObject;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Init()
	{
		instance = null;
	}

	private void Start()
	{
		if ((bool)instance)
		{
			Object.Destroy(base.gameObject);
			return;
		}
		instance = this;
		StartCoroutine(LateStart());
	}

	private IEnumerator LateStart()
	{
		while (!LevelGenerator.Instance.Generated)
		{
			yield return new WaitForSeconds(0.1f);
		}
		if (!ShopKeycardDoor.instance)
		{
			Object.Destroy(base.gameObject);
			yield break;
		}
		physGrabObject = GetComponent<PhysGrabObject>();
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			RelocateToRandomVolume();
		}
		DestroyAllVolumes();
	}

	private void RelocateToRandomVolume()
	{
		ShopKeycardVolume[] componentsInChildren = GetComponentsInChildren<ShopKeycardVolume>();
		if (componentsInChildren.Length != 0)
		{
			ShopKeycardVolume shopKeycardVolume = componentsInChildren[Random.Range(0, componentsInChildren.Length)];
			physGrabObject.Teleport(shopKeycardVolume.transform.position, shopKeycardVolume.transform.rotation);
		}
	}

	private void DestroyAllVolumes()
	{
		ShopKeycardVolume[] componentsInChildren = GetComponentsInChildren<ShopKeycardVolume>();
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Object.Destroy(componentsInChildren[i].gameObject);
		}
	}
}
