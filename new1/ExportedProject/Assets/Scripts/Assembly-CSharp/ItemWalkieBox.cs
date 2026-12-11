using Photon.Pun;
using UnityEngine;

public class ItemWalkieBox : MonoBehaviour
{
	public Transform walkie1SpawnPoint;

	public Transform walkie2SpawnPoint;

	public Item walkieTalkieItem;

	public Item walkieBoxItem;

	public Material[] walkieMaterials;

	public MeshRenderer[] walkieMeshRenderers;

	public GameObject enable;

	private int materialIndex;

	private PhotonView photonView;

	private ItemAttributes itemAttributes;

	private bool walkiesSpawned;

	private void Start()
	{
		photonView = GetComponent<PhotonView>();
		itemAttributes = GetComponent<ItemAttributes>();
		if (SemiFunc.RunIsShop())
		{
			SemiLogger.LogMonika("Hi I am in RunIsShop");
			foreach (Item purchasedItem in ItemManager.instance.purchasedItems)
			{
				string itemName = purchasedItem.itemName;
				SemiLogger.LogMonika(itemName);
				if (itemName == walkieBoxItem.itemName)
				{
					SemiLogger.LogMonika("match");
					materialIndex++;
				}
			}
			foreach (ItemAttributes spawnedItem in ItemManager.instance.spawnedItems)
			{
				if (!(spawnedItem == null))
				{
					string itemName2 = spawnedItem.itemName;
					SemiLogger.LogMonika("spawned item: " + itemName2);
					if (itemName2 == walkieBoxItem.itemName)
					{
						SemiLogger.LogMonika("match spawned");
						materialIndex++;
					}
				}
			}
		}
		else
		{
			materialIndex = GetWalkieBoxIndex();
		}
		materialIndex = Mathf.Clamp(materialIndex, 0, walkieMaterials.Length - 1);
		MeshRenderer[] array = walkieMeshRenderers;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].material = walkieMaterials[materialIndex];
		}
	}

	private int GetWalkieBoxIndex()
	{
		int num = 0;
		foreach (ItemAttributes spawnedItem in ItemManager.instance.spawnedItems)
		{
			if (!(spawnedItem == null))
			{
				SemiLogger.LogMonika("item " + spawnedItem.itemName);
				if (spawnedItem == itemAttributes)
				{
					return num;
				}
				if (spawnedItem.item == walkieBoxItem)
				{
					num++;
				}
			}
		}
		return num;
	}

	private void Update()
	{
		if (!SemiFunc.RunIsShop() && !walkiesSpawned && SemiFunc.IsMasterClientOrSingleplayer())
		{
			OutOfStore();
		}
	}

	private void OutOfStore()
	{
		enable.SetActive(value: false);
		if (SemiFunc.IsMultiplayer())
		{
			GameObject gameObject = PhotonNetwork.InstantiateRoomObject(walkieTalkieItem.prefab.ResourcePath, walkie1SpawnPoint.position, walkie1SpawnPoint.rotation, 0);
			GameObject gameObject2 = PhotonNetwork.InstantiateRoomObject(walkieTalkieItem.prefab.ResourcePath, walkie2SpawnPoint.position, walkie2SpawnPoint.rotation, 0);
			if (!gameObject || !gameObject2)
			{
				return;
			}
			int viewID = gameObject.GetComponent<PhotonView>().ViewID;
			int viewID2 = gameObject2.GetComponent<PhotonView>().ViewID;
			photonView.RPC("LinkWalkiesRPC", RpcTarget.All, viewID, viewID2, materialIndex);
		}
		else
		{
			GameObject gameObject = Object.Instantiate(walkieTalkieItem.prefab.Prefab, walkie1SpawnPoint.position, walkie1SpawnPoint.rotation);
			GameObject gameObject2 = Object.Instantiate(walkieTalkieItem.prefab.Prefab, walkie2SpawnPoint.position, walkie2SpawnPoint.rotation);
			ItemWalkieTalkie component = gameObject.GetComponent<ItemWalkieTalkie>();
			ItemWalkieTalkie itemWalkieTalkie = (component.otherWalkie = gameObject2.GetComponent<ItemWalkieTalkie>());
			itemWalkieTalkie.otherWalkie = component;
			if (walkieMaterials != null && walkieMaterials.Length != 0)
			{
				component.SetMaterial(walkieMaterials[materialIndex]);
				itemWalkieTalkie.SetMaterial(walkieMaterials[materialIndex]);
			}
		}
		walkiesSpawned = true;
	}

	[PunRPC]
	private void LinkWalkiesRPC(int walkie1ViewID, int walkie2ViewID, int matIndex, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		PhotonView photonView = PhotonView.Find(walkie1ViewID);
		PhotonView photonView2 = PhotonView.Find(walkie2ViewID);
		if (photonView == null || photonView2 == null)
		{
			return;
		}
		ItemWalkieTalkie component = photonView.GetComponent<ItemWalkieTalkie>();
		ItemWalkieTalkie component2 = photonView2.GetComponent<ItemWalkieTalkie>();
		if (!(component == null) && !(component2 == null))
		{
			component.otherWalkie = component2;
			component2.otherWalkie = component;
			if (walkieMaterials != null && walkieMaterials.Length != 0 && matIndex < walkieMaterials.Length)
			{
				component.SetMaterial(walkieMaterials[matIndex]);
				component2.SetMaterial(walkieMaterials[matIndex]);
			}
		}
	}
}
