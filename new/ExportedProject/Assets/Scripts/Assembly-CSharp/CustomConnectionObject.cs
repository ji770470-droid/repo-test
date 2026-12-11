using Photon.Pun;
using UnityEngine;

public class CustomConnectionObject : MonoBehaviour
{
	internal bool spawned;

	public PrefabRef spawnObject;

	[Space]
	public ModulePropSwitch.Connection connectionTeleporter;

	public void Setup()
	{
		Collider[] array = Physics.OverlapSphere(base.transform.position, 0.5f, LayerMask.GetMask("Triggers"), QueryTriggerInteraction.Collide);
		foreach (Collider collider in array)
		{
			CustomConnectionObject component = collider.GetComponent<CustomConnectionObject>();
			if ((bool)component && component != this)
			{
				if (component.spawned)
				{
					Object.Destroy(base.gameObject);
					return;
				}
				Object.Destroy(collider.gameObject);
			}
		}
		GameObject gameObject = ((GameManager.instance.gameMode != 0) ? PhotonNetwork.InstantiateRoomObject(spawnObject.ResourcePath, base.transform.position, base.transform.rotation, 0) : Object.Instantiate(spawnObject.Prefab, base.transform.position, base.transform.rotation));
		gameObject.transform.parent = base.transform;
		spawned = true;
	}
}
