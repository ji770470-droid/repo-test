using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Pun.UtilityScripts;
using UnityEngine;

public class PunManager : MonoBehaviour
{
	private class SemiAffectExplodingRecord
	{
		public int targetViewID;

		public float affectTime;

		public double endTime;

		public string resourcePath;
	}

	internal struct ItemSpawn
	{
		internal PrefabRef prefab;

		internal Vector3 position;

		internal Quaternion rotation;
	}

	internal PhotonView photonView;

	internal StatsManager statsManager;

	private ShopManager shopManager;

	private ItemManager itemManager;

	public static PunManager instance;

	public PhotonLagSimulationGui lagSimulationGui;

	private int totalHaul;

	public bool syncStripPlayers = true;

	private readonly Dictionary<int, SemiAffectExplodingRecord> semiAffectExplodingRecords = new Dictionary<int, SemiAffectExplodingRecord>();

	private int semiAffectNetworkID;

	private int[] semiAffectExplodingSnapshotIDs;

	private int[] semiAffectExplodingSnapshotTargetViewIDs;

	private float[] semiAffectExplodingSnapshotTimes;

	private double[] semiAffectExplodingSnapshotEndTimes;

	private string[] semiAffectExplodingSnapshotResourcePaths;

	private float semiAffectExplodingSnapshotRetryTimer;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
	}

	private void Start()
	{
		statsManager = StatsManager.instance;
		shopManager = ShopManager.instance;
		itemManager = ItemManager.instance;
		photonView = GetComponent<PhotonView>();
	}

	public int SemiAffectNetworkIDGet()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return 0;
		}
		do
		{
			semiAffectNetworkID++;
			if (semiAffectNetworkID <= 0)
			{
				semiAffectNetworkID = 1;
			}
		}
		while (semiAffectExplodingRecords.ContainsKey(semiAffectNetworkID));
		return semiAffectNetworkID;
	}

	public void SemiAffectExplodingRegister(int _affectID, int _targetViewID, float _affectTime, double _endTime, string _resourcePath)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && SemiFunc.IsMultiplayer() && _affectID > 0 && _targetViewID > 0)
		{
			semiAffectExplodingRecords[_affectID] = new SemiAffectExplodingRecord
			{
				targetViewID = _targetViewID,
				affectTime = _affectTime,
				endTime = _endTime,
				resourcePath = _resourcePath
			};
			SemiAffectExplodingSnapshotSend();
		}
	}

	public void SemiAffectExplodingUnregister(int _affectID)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && SemiFunc.IsMultiplayer() && semiAffectExplodingRecords.Remove(_affectID))
		{
			SemiAffectExplodingSnapshotSend();
		}
	}

	public void SemiAffectExplodingTrigger(int _affectID, Vector3 _position)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			string text = (semiAffectExplodingRecords.TryGetValue(_affectID, out var value) ? (value.resourcePath ?? string.Empty) : string.Empty);
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SemiAffectExplodingTriggerRPC", RpcTarget.All, _affectID, _position, text);
				semiAffectExplodingRecords.Remove(_affectID);
				SemiAffectExplodingSnapshotSend();
			}
			else
			{
				SemiAffectExploding.NetworkTrigger(_affectID, _position, text);
			}
		}
	}

	[PunRPC]
	private void SemiAffectExplodingTriggerRPC(int _affectID, Vector3 _position, string _resourcePath, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			SemiAffectExploding.NetworkTrigger(_affectID, _position, _resourcePath);
		}
	}

	private void SemiAffectExplodingSnapshotSend()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && SemiFunc.IsMultiplayer() && PhotonNetwork.InRoom && (bool)photonView)
		{
			KeyValuePair<int, SemiAffectExplodingRecord>[] array = semiAffectExplodingRecords.OrderBy((KeyValuePair<int, SemiAffectExplodingRecord> _record) => _record.Key).ToArray();
			int[] array2 = new int[array.Length];
			int[] array3 = new int[array.Length];
			float[] array4 = new float[array.Length];
			double[] array5 = new double[array.Length];
			string[] array6 = new string[array.Length];
			for (int num = 0; num < array.Length; num++)
			{
				array2[num] = array[num].Key;
				array3[num] = array[num].Value.targetViewID;
				array4[num] = array[num].Value.affectTime;
				array5[num] = array[num].Value.endTime;
				array6[num] = array[num].Value.resourcePath ?? string.Empty;
			}
			PhotonNetwork.RemoveBufferedRPCs(photonView.ViewID, "SemiAffectExplodingSnapshotRPC");
			photonView.RPC("SemiAffectExplodingSnapshotRPC", RpcTarget.AllBuffered, array2, array3, array4, array5, array6);
		}
	}

	[PunRPC]
	private void SemiAffectExplodingSnapshotRPC(int[] _ids, int[] _targetViewIDs, float[] _times, double[] _endTimes, string[] _resourcePaths, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			semiAffectExplodingSnapshotIDs = _ids;
			semiAffectExplodingSnapshotTargetViewIDs = _targetViewIDs;
			semiAffectExplodingSnapshotTimes = _times;
			semiAffectExplodingSnapshotEndTimes = _endTimes;
			semiAffectExplodingSnapshotResourcePaths = _resourcePaths;
			semiAffectExplodingSnapshotRetryTimer = 0f;
			SemiAffectExplodingSnapshotApply();
		}
	}

	private void SemiAffectExplodingSnapshotApply()
	{
		if (semiAffectExplodingSnapshotIDs != null)
		{
			SemiAffectExploding.NetworkSnapshotApply(semiAffectExplodingSnapshotIDs, semiAffectExplodingSnapshotTargetViewIDs, semiAffectExplodingSnapshotTimes, semiAffectExplodingSnapshotEndTimes, semiAffectExplodingSnapshotResourcePaths);
		}
	}

	private void SemiAffectExplodingSnapshotTick()
	{
		if (semiAffectExplodingSnapshotIDs != null)
		{
			semiAffectExplodingSnapshotRetryTimer -= Time.deltaTime;
			if (!(semiAffectExplodingSnapshotRetryTimer > 0f))
			{
				semiAffectExplodingSnapshotRetryTimer = 0.5f;
				SemiAffectExplodingSnapshotApply();
			}
		}
	}

	public void SetItemName(string _name, ItemAttributes itemAttributes, int photonViewID)
	{
		if (photonViewID != -1 && SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SetItemNameRPC", RpcTarget.All, _name, photonViewID);
			}
			else
			{
				SetItemNameLOGIC(_name, photonViewID, itemAttributes);
			}
		}
	}

	private void SetItemNameLOGIC(string _name, int photonViewID, ItemAttributes _itemAttributes = null)
	{
		if (photonViewID == -1 && SemiFunc.IsMultiplayer())
		{
			return;
		}
		ItemAttributes itemAttributes = _itemAttributes;
		if (SemiFunc.IsMultiplayer())
		{
			PhotonView photonView = PhotonView.Find(photonViewID);
			if (!photonView)
			{
				return;
			}
			itemAttributes = photonView.GetComponent<ItemAttributes>();
		}
		if (!_itemAttributes && !SemiFunc.IsMultiplayer())
		{
			return;
		}
		ItemBattery itemBattery = null;
		ItemEquippable itemEquippable = null;
		if ((bool)itemAttributes)
		{
			itemAttributes.instanceName = _name;
			itemBattery = itemAttributes.GetComponent<ItemBattery>();
			itemEquippable = itemAttributes.GetComponent<ItemEquippable>();
		}
		if ((bool)itemBattery)
		{
			itemBattery.SetBatteryLife(statsManager.GetBatteryLevel(_name));
		}
		if (!itemEquippable)
		{
			return;
		}
		int spot = 0;
		List<PlayerAvatar> list = SemiFunc.PlayerGetList();
		int hashCode = _name.GetHashCode();
		bool flag = false;
		PlayerAvatar playerAvatar = null;
		foreach (PlayerAvatar item in list)
		{
			string steamID = item.steamID;
			if (!string.IsNullOrEmpty(steamID))
			{
				if (StatsManager.instance.playerInventorySpot1.GetValueOrDefault(steamID, -1) == hashCode && !StatsManager.instance.playerInventorySpot1Taken.ContainsKey(steamID))
				{
					spot = 0;
					flag = true;
					playerAvatar = item;
					StatsManager.instance.playerInventorySpot1Taken[steamID] = 1;
					break;
				}
				if (StatsManager.instance.playerInventorySpot2.GetValueOrDefault(steamID, -1) == hashCode && !StatsManager.instance.playerInventorySpot2Taken.ContainsKey(steamID))
				{
					spot = 1;
					flag = true;
					playerAvatar = item;
					StatsManager.instance.playerInventorySpot2Taken[steamID] = 1;
					break;
				}
				if (StatsManager.instance.playerInventorySpot3.GetValueOrDefault(steamID, -1) == hashCode && !StatsManager.instance.playerInventorySpot3Taken.ContainsKey(steamID))
				{
					spot = 2;
					flag = true;
					playerAvatar = item;
					StatsManager.instance.playerInventorySpot3Taken[steamID] = 1;
					break;
				}
			}
		}
		if (flag)
		{
			int requestingPlayerId = -1;
			if (SemiFunc.IsMultiplayer())
			{
				requestingPlayerId = playerAvatar.photonView.ViewID;
			}
			itemEquippable.RequestEquip(spot, requestingPlayerId);
		}
	}

	public void CrownPlayerSync(string _steamID)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("CrownPlayerRPC", RpcTarget.AllBuffered, _steamID);
			}
			else
			{
				CrownPlayerRPC(_steamID);
			}
		}
	}

	[PunRPC]
	public void CrownPlayerRPC(string _steamID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			SessionManager.instance.crownedPlayerSteamID = _steamID;
		}
	}

	[PunRPC]
	public void SetItemNameRPC(string _name, int photonViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			SetItemNameLOGIC(_name, photonViewID);
		}
	}

	public void ShopUpdateCost()
	{
		int num = 0;
		List<ItemAttributes> list = new List<ItemAttributes>();
		foreach (ItemAttributes shopping in ShopManager.instance.shoppingList)
		{
			if ((bool)shopping)
			{
				shopping.roomVolumeCheck.CheckSet();
				if (!shopping.roomVolumeCheck.inExtractionPoint)
				{
					list.Add(shopping);
				}
				else
				{
					num += shopping.value;
				}
			}
			else
			{
				list.Add(shopping);
			}
		}
		foreach (ItemAttributes item in list)
		{
			ShopManager.instance.shoppingList.Remove(item);
		}
		List<string> list2 = new List<string>();
		List<int> list3 = new List<int>();
		foreach (ItemAttributes shopping2 in ShopManager.instance.shoppingList)
		{
			if ((bool)shopping2 && (bool)shopping2.item)
			{
				list2.Add(shopping2.item.name);
				list3.Add(shopping2.value);
			}
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("UpdateShoppingListRPC", RpcTarget.All, num, list2.ToArray(), list3.ToArray());
			}
			else
			{
				UpdateShoppingListRPC(num, list2.ToArray(), list3.ToArray());
			}
		}
	}

	private void Update()
	{
		SemiAffectExplodingSnapshotTick();
		if (SemiFunc.PerSecond(5f, this) && SemiFunc.IsMultiplayer() && SemiFunc.IsMasterClient() && totalHaul != RoundDirector.instance.totalHaul)
		{
			totalHaul = RoundDirector.instance.totalHaul;
			photonView.RPC("SyncHaul", RpcTarget.Others, totalHaul);
		}
	}

	[PunRPC]
	public void SyncHaul(int value, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			RoundDirector.instance.totalHaul = value;
		}
	}

	[PunRPC]
	public void UpdateShoppingCostRPC(int value, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			ShopManager.instance.totalCost = value;
		}
	}

	[PunRPC]
	public void UpdateShoppingListRPC(int _value, string[] _itemNames, int[] _itemValues, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			ShopManager.instance.totalCost = _value;
			ShopManager.instance.ShoppingListSet(_itemNames, _itemValues);
		}
	}

	public void ShopPopulateItemVolumes()
	{
		ShopPopulateItemVolumes(null);
	}

	internal void ShopPopulateItemVolumes(List<ItemSpawn> _spawns)
	{
		if (SemiFunc.IsNotMasterClient())
		{
			return;
		}
		int spawnCount = 0;
		int spawnCount2 = 0;
		int spawnCount3 = 0;
		int spawnCount4 = 0;
		Dictionary<SemiFunc.itemSecretShopType, List<ItemVolume>> secretItemVolumes = ShopManager.instance.secretItemVolumes;
		int num = 0;
		foreach (KeyValuePair<SemiFunc.itemSecretShopType, List<ItemVolume>> item in secretItemVolumes)
		{
			List<ItemVolume> value = item.Value;
			foreach (ItemVolume item2 in value)
			{
				if (ShopManager.instance.potentialSecretItems.ContainsKey(item.Key) && UnityEngine.Random.Range(0, 3) == 0 && (bool)item2)
				{
					num++;
					SpawnShopItem(item2, ShopManager.instance.potentialSecretItems[item.Key], ref spawnCount, isSecret: true, _spawns);
				}
			}
			foreach (ItemVolume item3 in value)
			{
				if ((bool)item3)
				{
					UnityEngine.Object.Destroy(item3.gameObject);
				}
			}
			value.Clear();
		}
		foreach (ItemVolume itemVolume in shopManager.itemVolumes)
		{
			if (shopManager.potentialItems.Count == 0 && shopManager.potentialItemConsumables.Count == 0 && shopManager.potentialItemUpgrades.Count == 0 && shopManager.potentialItemHealthPacks.Count == 0)
			{
				break;
			}
			if ((spawnCount >= shopManager.itemSpawnTargetAmount || !SpawnShopItem(itemVolume, shopManager.potentialItems, ref spawnCount, isSecret: false, _spawns)) && (spawnCount2 >= shopManager.itemConsumablesAmount || !SpawnShopItem(itemVolume, shopManager.potentialItemConsumables, ref spawnCount2, isSecret: false, _spawns)) && (spawnCount3 >= shopManager.itemUpgradesAmount || !SpawnShopItem(itemVolume, shopManager.potentialItemUpgrades, ref spawnCount3, isSecret: false, _spawns)) && spawnCount4 < shopManager.itemHealthPacksAmount)
			{
				SpawnShopItem(itemVolume, shopManager.potentialItemHealthPacks, ref spawnCount4, isSecret: false, _spawns);
			}
		}
		foreach (ItemVolume itemVolume2 in shopManager.itemVolumes)
		{
			if ((bool)itemVolume2)
			{
				UnityEngine.Object.Destroy(itemVolume2.gameObject);
			}
		}
		shopManager.itemVolumes.Clear();
	}

	private bool SpawnShopItem(ItemVolume itemVolume, List<Item> itemList, ref int spawnCount, bool isSecret, List<ItemSpawn> _spawns)
	{
		for (int num = itemList.Count - 1; num >= 0; num--)
		{
			Item item = itemList[num];
			if (item.itemVolume == itemVolume.itemVolume)
			{
				ShopManager.instance.itemRotateHelper.transform.parent = itemVolume.transform;
				ShopManager.instance.itemRotateHelper.transform.localRotation = item.spawnRotationOffset;
				Quaternion rotation = ShopManager.instance.itemRotateHelper.transform.rotation;
				ShopManager.instance.itemRotateHelper.transform.parent = ShopManager.instance.transform;
				ItemSpawn itemSpawn = new ItemSpawn
				{
					prefab = item.prefab,
					position = itemVolume.transform.position,
					rotation = rotation
				};
				if (_spawns != null)
				{
					_spawns.Add(itemSpawn);
				}
				else
				{
					ItemSpawnApply(itemSpawn);
				}
				itemList.RemoveAt(num);
				if (!isSecret)
				{
					spawnCount++;
				}
				return true;
			}
		}
		return false;
	}

	public void TruckPopulateItemVolumes()
	{
		TruckPopulateItemVolumes(null);
	}

	internal void TruckPopulateItemVolumes(List<ItemSpawn> _spawns)
	{
		ItemManager.instance.spawnedItems.Clear();
		if (SemiFunc.IsNotMasterClient())
		{
			return;
		}
		StatsManager.instance.playerInventorySpot1Taken.Clear();
		StatsManager.instance.playerInventorySpot2Taken.Clear();
		StatsManager.instance.playerInventorySpot3Taken.Clear();
		List<ItemVolume> list = new List<ItemVolume>(itemManager.itemVolumes);
		List<Item> list2 = new List<Item>(itemManager.purchasedItems);
		while (list.Count > 0 && list2.Count > 0)
		{
			bool flag = false;
			for (int i = 0; i < list2.Count; i++)
			{
				Item item = list2[i];
				ItemVolume itemVolume = list.Find((ItemVolume v) => v.itemVolume == item.itemVolume);
				if ((bool)itemVolume)
				{
					SpawnItem(item, itemVolume, _spawns);
					list.Remove(itemVolume);
					list2.RemoveAt(i);
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				break;
			}
		}
		foreach (ItemVolume itemVolume2 in itemManager.itemVolumes)
		{
			if ((bool)itemVolume2)
			{
				UnityEngine.Object.Destroy(itemVolume2.gameObject);
			}
		}
		itemManager.itemVolumes.Clear();
	}

	private void SpawnItem(Item item, ItemVolume volume, List<ItemSpawn> _spawns)
	{
		ShopManager.instance.itemRotateHelper.transform.parent = volume.transform;
		ShopManager.instance.itemRotateHelper.transform.localRotation = item.spawnRotationOffset;
		Quaternion rotation = ShopManager.instance.itemRotateHelper.transform.rotation;
		ShopManager.instance.itemRotateHelper.transform.parent = ShopManager.instance.transform;
		ItemSpawn itemSpawn = new ItemSpawn
		{
			prefab = item.prefab,
			position = volume.transform.position,
			rotation = rotation
		};
		if (_spawns != null)
		{
			_spawns.Add(itemSpawn);
		}
		else
		{
			ItemSpawnApply(itemSpawn);
		}
	}

	internal void ItemSpawnApply(ItemSpawn _spawn)
	{
		GameObject gameObject = null;
		if (SemiFunc.IsMasterClient())
		{
			gameObject = PhotonNetwork.InstantiateRoomObject(_spawn.prefab.ResourcePath, _spawn.position, _spawn.rotation, 0);
		}
		else
		{
			if (SemiFunc.IsMultiplayer())
			{
				return;
			}
			gameObject = UnityEngine.Object.Instantiate(_spawn.prefab.Prefab, _spawn.position, _spawn.rotation);
		}
		if (!gameObject)
		{
			Debug.LogError("couldn't spawn item " + _spawn.prefab.ResourcePath + " in module " + SemiFunc.ModuleNameGet(_spawn.position) + "... check its prefab ref in the item asset... it needs a prefab inside a Resources folder or a loaded asset bundle... skipping it so the level can finish loading", this);
		}
	}

	public void AddingItem(string itemName, int index, int photonViewID, ItemAttributes itemAttributes)
	{
		if (!SemiFunc.IsMultiplayer() || photonViewID != -1 || (!SemiFunc.RunIsShop() && !SemiFunc.RunIsArena()))
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("AddingItemRPC", RpcTarget.All, itemName, index, photonViewID);
			}
			else
			{
				AddingItemLOGIC(itemName, index, photonViewID, itemAttributes);
			}
		}
	}

	private void AddingItemLOGIC(string itemName, int index, int photonViewID, ItemAttributes itemAttributes = null)
	{
		if (!SemiFunc.RunIsShop() && !SemiFunc.RunIsArena())
		{
			if (StatsManager.instance.item.TryAdd(itemName, index))
			{
				StatsManager.instance.DictionaryUpdateValue("itemStatBattery", itemName, 100);
			}
			if (!StatsManager.instance.takenItemNames.Contains(itemName))
			{
				StatsManager.instance.takenItemNames.Add(itemName);
			}
			else
			{
				Debug.LogWarning("Item " + itemName + " already exists in the dictionary");
			}
		}
		SetItemNameLOGIC(itemName, photonViewID, itemAttributes);
	}

	[PunRPC]
	public void AddingItemRPC(string itemName, int index, int photonViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			AddingItemLOGIC(itemName, index, photonViewID);
		}
	}

	public void UpdateStat(string dictionaryName, string key, int value)
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("UpdateStatRPC", RpcTarget.All, dictionaryName, key, value);
		}
		else
		{
			UpdateStatRPC(dictionaryName, key, value);
		}
	}

	[PunRPC]
	public void UpdateStatRPC(string dictionaryName, string key, int value, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			StatsManager.instance.DictionaryUpdateValue(dictionaryName, key, value);
		}
	}

	public int SetRunStatSet(string statName, int value)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				statsManager.runStats[statName] = value;
				photonView.RPC("SetRunStatRPC", RpcTarget.Others, statName, value);
			}
			else
			{
				statsManager.runStats[statName] = value;
			}
		}
		return statsManager.runStats.GetValueOrDefault(statName, 0);
	}

	[PunRPC]
	public void SetRunStatRPC(string statName, int value, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			statsManager.runStats[statName] = value;
		}
	}

	public int UpgradeItemBattery(string itemName)
	{
		statsManager.itemBatteryUpgrades[itemName]++;
		if (SemiFunc.IsMasterClient())
		{
			photonView.RPC("UpgradeItemBatteryRPC", RpcTarget.Others, itemName, statsManager.itemBatteryUpgrades[itemName]);
		}
		return statsManager.itemBatteryUpgrades[itemName];
	}

	[PunRPC]
	public void UpgradeItemBatteryRPC(string itemName, int value, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			statsManager.itemBatteryUpgrades[itemName] = value;
		}
	}

	public int UpgradePlayerHealth(string _steamID, int value = 1)
	{
		int valueOrDefault = statsManager.playerUpgradeHealth.GetValueOrDefault(_steamID, 0);
		int num = Math.Max(0, valueOrDefault + value) - valueOrDefault;
		if (num == 0)
		{
			return valueOrDefault;
		}
		statsManager.playerUpgradeHealth[_steamID] = valueOrDefault + num;
		UpdateHealthRightAway(_steamID, num);
		return statsManager.playerUpgradeHealth[_steamID];
	}

	private void UpdateHealthRightAway(string _steamID, int value)
	{
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromSteamID(_steamID);
		if (!playerAvatar)
		{
			return;
		}
		playerAvatar.playerHealth.maxHealth += 20 * value;
		if (playerAvatar == SemiFunc.PlayerAvatarLocal())
		{
			if (value >= 0)
			{
				playerAvatar.playerHealth.Heal(20 * value, effect: false);
			}
			else
			{
				playerAvatar.playerHealth.Hurt(20 * -value, savingGrace: false);
			}
		}
	}

	public int UpgradePlayerEnergy(string _steamID, int value = 1)
	{
		int valueOrDefault = statsManager.playerUpgradeStamina.GetValueOrDefault(_steamID, 0);
		int num = Math.Max(0, valueOrDefault + value) - valueOrDefault;
		if (num == 0)
		{
			return valueOrDefault;
		}
		statsManager.playerUpgradeStamina[_steamID] = valueOrDefault + num;
		UpdateEnergyRightAway(_steamID, num);
		return statsManager.playerUpgradeStamina[_steamID];
	}

	private void UpdateEnergyRightAway(string _steamID, int value)
	{
		if (SemiFunc.PlayerAvatarGetFromSteamID(_steamID) == SemiFunc.PlayerAvatarLocal())
		{
			PlayerController.instance.EnergyStart += 10 * value;
			PlayerController.instance.EnergyCurrent = PlayerController.instance.EnergyStart;
		}
	}

	public int UpgradePlayerExtraJump(string _steamID, int value = 1)
	{
		int valueOrDefault = statsManager.playerUpgradeExtraJump.GetValueOrDefault(_steamID, 0);
		int num = Math.Max(0, valueOrDefault + value) - valueOrDefault;
		if (num == 0)
		{
			return valueOrDefault;
		}
		statsManager.playerUpgradeExtraJump[_steamID] = valueOrDefault + num;
		UpdateExtraJumpRightAway(_steamID, num);
		return statsManager.playerUpgradeExtraJump[_steamID];
	}

	private void UpdateExtraJumpRightAway(string _steamID, int value)
	{
		if (SemiFunc.PlayerAvatarGetFromSteamID(_steamID) == SemiFunc.PlayerAvatarLocal())
		{
			PlayerController.instance.JumpExtra += value;
		}
	}

	public int UpgradeMapPlayerCount(string _steamID, int value = 1)
	{
		int valueOrDefault = statsManager.playerUpgradeMapPlayerCount.GetValueOrDefault(_steamID, 0);
		int num = Math.Max(0, valueOrDefault + value) - valueOrDefault;
		if (num == 0)
		{
			return valueOrDefault;
		}
		statsManager.playerUpgradeMapPlayerCount[_steamID] = valueOrDefault + num;
		UpdateMapPlayerCountRightAway(_steamID, num);
		return statsManager.playerUpgradeMapPlayerCount[_steamID];
	}

	private void UpdateMapPlayerCountRightAway(string _steamID, int value)
	{
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromSteamID(_steamID);
		if ((bool)playerAvatar)
		{
			playerAvatar.upgradeMapPlayerCount += value;
		}
	}

	public int UpgradePlayerTumbleLaunch(string _steamID, int value = 1)
	{
		int valueOrDefault = statsManager.playerUpgradeLaunch.GetValueOrDefault(_steamID, 0);
		int num = Math.Max(0, valueOrDefault + value) - valueOrDefault;
		if (num == 0)
		{
			return valueOrDefault;
		}
		statsManager.playerUpgradeLaunch[_steamID] = valueOrDefault + num;
		UpdateTumbleLaunchRightAway(_steamID, num);
		return statsManager.playerUpgradeLaunch[_steamID];
	}

	private void UpdateTumbleLaunchRightAway(string _steamID, int value)
	{
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromSteamID(_steamID);
		if ((bool)playerAvatar && (bool)playerAvatar.tumble)
		{
			playerAvatar.tumble.tumbleLaunch += value;
		}
	}

	public int UpgradePlayerTumbleClimb(string _steamID, int value = 1)
	{
		int valueOrDefault = statsManager.playerUpgradeTumbleClimb.GetValueOrDefault(_steamID, 0);
		int num = Math.Max(0, valueOrDefault + value) - valueOrDefault;
		if (num == 0)
		{
			return valueOrDefault;
		}
		statsManager.playerUpgradeTumbleClimb[_steamID] = valueOrDefault + num;
		UpdateTumbleClimbRightAway(_steamID, num);
		return statsManager.playerUpgradeTumbleClimb[_steamID];
	}

	private void UpdateTumbleClimbRightAway(string _steamID, int value)
	{
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromSteamID(_steamID);
		if ((bool)playerAvatar)
		{
			playerAvatar.upgradeTumbleClimb += value;
		}
	}

	public int UpgradeDeathHeadBattery(string _steamID, int value = 1)
	{
		int valueOrDefault = statsManager.playerUpgradeDeathHeadBattery.GetValueOrDefault(_steamID, 0);
		int num = Math.Max(0, valueOrDefault + value) - valueOrDefault;
		if (num == 0)
		{
			return valueOrDefault;
		}
		statsManager.playerUpgradeDeathHeadBattery[_steamID] = valueOrDefault + num;
		UpdateDeathHeadBatteryRightAway(_steamID, num);
		return statsManager.playerUpgradeDeathHeadBattery[_steamID];
	}

	private void UpdateDeathHeadBatteryRightAway(string _steamID, int value)
	{
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromSteamID(_steamID);
		if ((bool)playerAvatar)
		{
			playerAvatar.upgradeDeathHeadBattery += value;
		}
	}

	public int UpgradePlayerTumbleWings(string _steamID, int value = 1)
	{
		int valueOrDefault = statsManager.playerUpgradeTumbleWings.GetValueOrDefault(_steamID, 0);
		int num = Math.Max(0, valueOrDefault + value) - valueOrDefault;
		if (num == 0)
		{
			return valueOrDefault;
		}
		statsManager.playerUpgradeTumbleWings[_steamID] = valueOrDefault + num;
		UpdateTumbleWingsRightAway(_steamID, num);
		return statsManager.playerUpgradeTumbleWings[_steamID];
	}

	private void UpdateTumbleWingsRightAway(string _steamID, int value)
	{
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromSteamID(_steamID);
		if ((bool)playerAvatar)
		{
			playerAvatar.upgradeTumbleWings += value;
		}
	}

	public int UpgradePlayerSprintSpeed(string _steamID, int value = 1)
	{
		int valueOrDefault = statsManager.playerUpgradeSpeed.GetValueOrDefault(_steamID, 0);
		int num = Math.Max(0, valueOrDefault + value) - valueOrDefault;
		if (num == 0)
		{
			return valueOrDefault;
		}
		statsManager.playerUpgradeSpeed[_steamID] = valueOrDefault + num;
		UpdateSprintSpeedRightAway(_steamID, num);
		return statsManager.playerUpgradeSpeed[_steamID];
	}

	private void UpdateSprintSpeedRightAway(string _steamID, int value)
	{
		if (SemiFunc.PlayerAvatarGetFromSteamID(_steamID) == SemiFunc.PlayerAvatarLocal())
		{
			PlayerController.instance.SprintSpeed += value;
			PlayerController.instance.SprintSpeedUpgrades += value;
			PlayerController.instance.playerOriginalSprintSpeed += value;
		}
	}

	public int UpgradePlayerCrouchRest(string _steamID, int value = 1)
	{
		int valueOrDefault = statsManager.playerUpgradeCrouchRest.GetValueOrDefault(_steamID, 0);
		int num = Math.Max(0, valueOrDefault + value) - valueOrDefault;
		if (num == 0)
		{
			return valueOrDefault;
		}
		statsManager.playerUpgradeCrouchRest[_steamID] = valueOrDefault + num;
		UpdateCrouchRestRightAway(_steamID, num);
		return statsManager.playerUpgradeCrouchRest[_steamID];
	}

	private void UpdateCrouchRestRightAway(string _steamID, int value)
	{
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromSteamID(_steamID);
		if ((bool)playerAvatar)
		{
			playerAvatar.upgradeCrouchRest += value;
		}
	}

	public int UpgradePlayerGrabStrength(string _steamID, int value = 1)
	{
		int valueOrDefault = statsManager.playerUpgradeStrength.GetValueOrDefault(_steamID, 0);
		int num = Math.Max(0, valueOrDefault + value) - valueOrDefault;
		if (num == 0)
		{
			return valueOrDefault;
		}
		statsManager.playerUpgradeStrength[_steamID] = valueOrDefault + num;
		UpdateGrabStrengthRightAway(_steamID, num);
		return statsManager.playerUpgradeStrength[_steamID];
	}

	private void UpdateGrabStrengthRightAway(string _steamID, int value)
	{
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromSteamID(_steamID);
		if ((bool)playerAvatar)
		{
			playerAvatar.physGrabber.grabStrength += 0.2f * (float)value;
		}
	}

	public int UpgradePlayerThrowStrength(string _steamID, int value = 1)
	{
		int valueOrDefault = statsManager.playerUpgradeThrow.GetValueOrDefault(_steamID, 0);
		int num = Math.Max(0, valueOrDefault + value) - valueOrDefault;
		if (num == 0)
		{
			return valueOrDefault;
		}
		statsManager.playerUpgradeThrow[_steamID] = valueOrDefault + num;
		UpdateThrowStrengthRightAway(_steamID, num);
		return statsManager.playerUpgradeThrow[_steamID];
	}

	private void UpdateThrowStrengthRightAway(string _steamID, int value)
	{
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromSteamID(_steamID);
		if ((bool)playerAvatar)
		{
			playerAvatar.physGrabber.throwStrength += 0.3f * (float)value;
		}
	}

	public int UpgradePlayerGrabRange(string _steamID, int value = 1)
	{
		int valueOrDefault = statsManager.playerUpgradeRange.GetValueOrDefault(_steamID, 0);
		int num = Math.Max(0, valueOrDefault + value) - valueOrDefault;
		if (num == 0)
		{
			return valueOrDefault;
		}
		statsManager.playerUpgradeRange[_steamID] = valueOrDefault + num;
		UpdateGrabRangeRightAway(_steamID, num);
		return statsManager.playerUpgradeRange[_steamID];
	}

	private void UpdateGrabRangeRightAway(string _steamID, int value)
	{
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromSteamID(_steamID);
		if ((bool)playerAvatar)
		{
			playerAvatar.physGrabber.grabRange += value;
		}
	}

	public void SyncAllDictionaries()
	{
		SyncAllDictionaries(_forceFull: true);
	}

	public void SyncAllDictionariesDelta()
	{
		SyncAllDictionaries(_forceFull: false);
	}

	private void SyncAllDictionaries(bool _forceFull)
	{
		if (!SemiFunc.IsMultiplayer())
		{
			StatsManager.instance.statsSynced = true;
		}
		else if (PhotonNetwork.IsMasterClient)
		{
			StatsManager.instance.statsSynced = true;
			statsManager.NetworkSyncSessionEnsure(PhotonNetwork.CurrentRoom);
			List<ExitGames.Client.Photon.Hashtable> list = new List<ExitGames.Client.Photon.Hashtable>();
			string[] _steamIDs = (from _player in SemiFunc.PlayerGetList()
				select _player.steamID).OrderBy((string _steamID) => _steamID, StringComparer.Ordinal).ToArray();
			if (!statsManager.networkSyncPlayerSteamIDs.SequenceEqual(_steamIDs) || statsManager.networkSyncShadow.Count == 0)
			{
				_forceFull = true;
			}
			ExitGames.Client.Photon.Hashtable hashtable = new ExitGames.Client.Photon.Hashtable();
			int num = 0;
			foreach (KeyValuePair<string, Dictionary<string, int>> dictionaryOfDictionary in statsManager.dictionaryOfDictionaries)
			{
				string key = dictionaryOfDictionary.Key;
				Dictionary<string, int> value = dictionaryOfDictionary.Value;
				bool _shouldStripValues = StatsManager.instance.stripTheseDictionaries.TryGetValue(key, out var _defaultValue);
				bool _shouldStripPlayers = syncStripPlayers && key.StartsWith("player");
				Dictionary<string, int> dictionary = value.Where((KeyValuePair<string, int> _entry) => (!_shouldStripValues || _entry.Value != _defaultValue) && (!_shouldStripPlayers || _steamIDs.Contains(_entry.Key))).ToDictionary((KeyValuePair<string, int> _entry) => _entry.Key, (KeyValuePair<string, int> _entry) => _entry.Value);
				if (_forceFull || !statsManager.networkSyncShadow.TryGetValue(key, out var value2) || !DictionaryContentsMatch(dictionary, value2))
				{
					hashtable.Add(key, ConvertToHashtable(dictionary));
					statsManager.networkSyncShadow[key] = new Dictionary<string, int>(dictionary);
					num++;
					if (num > 3)
					{
						list.Add(hashtable);
						hashtable = new ExitGames.Client.Photon.Hashtable();
						num = 0;
					}
				}
			}
			if (hashtable.Count > 0)
			{
				list.Add(hashtable);
			}
			if (list.Count == 0)
			{
				list.Add(new ExitGames.Client.Photon.Hashtable());
			}
			statsManager.networkSyncPlayerSteamIDs = _steamIDs;
			for (int num2 = 0; num2 < list.Count; num2++)
			{
				bool flag = num2 == list.Count - 1;
				ExitGames.Client.Photon.Hashtable hashtable2 = list[num2];
				photonView.RPC("ReceiveSyncData", RpcTarget.Others, hashtable2, flag);
			}
		}
		else
		{
			StatsManager.instance.statsSynced = false;
		}
	}

	private bool DictionaryContentsMatch(Dictionary<string, int> _dictionary, Dictionary<string, int> _shadow)
	{
		if (_dictionary.Count != _shadow.Count)
		{
			return false;
		}
		foreach (KeyValuePair<string, int> item in _dictionary)
		{
			if (!_shadow.TryGetValue(item.Key, out var value) || value != item.Value)
			{
				return false;
			}
		}
		return true;
	}

	private ExitGames.Client.Photon.Hashtable ConvertToHashtable(Dictionary<string, int> dictionary)
	{
		ExitGames.Client.Photon.Hashtable hashtable = new ExitGames.Client.Photon.Hashtable();
		foreach (KeyValuePair<string, int> item in dictionary)
		{
			hashtable.Add(item.Key, item.Value);
		}
		return hashtable;
	}

	private Dictionary<K, V> ConvertToDictionary<K, V>(ExitGames.Client.Photon.Hashtable hashtable)
	{
		Dictionary<K, V> dictionary = new Dictionary<K, V>();
		foreach (DictionaryEntry item in hashtable)
		{
			dictionary.Add((K)item.Key, (V)item.Value);
		}
		return dictionary;
	}

	[PunRPC]
	public void ReceiveSyncData(ExitGames.Client.Photon.Hashtable data, bool finalChunk, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		foreach (DictionaryEntry datum in data)
		{
			if (!(datum.Key is string key) || !statsManager.dictionaryOfDictionaries.TryGetValue(key, out var value) || !(datum.Value is ExitGames.Client.Photon.Hashtable hashtable))
			{
				continue;
			}
			value.Clear();
			foreach (DictionaryEntry item in hashtable)
			{
				string key2 = (string)item.Key;
				int value2 = (int)item.Value;
				value[key2] = value2;
			}
		}
		if (finalChunk)
		{
			StatsManager.instance.statsSynced = true;
		}
	}

	[PunRPC]
	public void PlayerCausingRuckusRPC(int playerPhotonViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonID(playerPhotonViewID);
			if ((bool)playerAvatar && SemiFunc.MasterAndOwnerOnlyRPC(_info, playerAvatar.photonView))
			{
				SemiFunc.PlayerCausingRuckusHost(playerAvatar);
			}
		}
	}

	[PunRPC]
	public void PlayerDamagingPlayerRPC(int _attackerViewID, int _victimViewID, int _damage, bool _tumbled, bool _killed, bool _forceRuckus, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonID(_attackerViewID);
			PlayerAvatar playerAvatar2 = SemiFunc.PlayerAvatarGetFromPhotonID(_victimViewID);
			if ((bool)playerAvatar && (bool)playerAvatar2 && SemiFunc.MasterAndOwnerOnlyRPC(_info, playerAvatar2.photonView))
			{
				SemiFunc.PlayerDamagingPlayerHost(playerAvatar, playerAvatar2, _damage, _tumbled, _killed, _forceRuckus);
			}
		}
	}

	[PunRPC]
	public void PlayerCarryThrustRPC(int _carrierViewID, int _victimViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonID(_carrierViewID);
			PlayerAvatar playerAvatar2 = SemiFunc.PlayerAvatarGetFromPhotonID(_victimViewID);
			if ((bool)playerAvatar && (bool)playerAvatar2 && SemiFunc.MasterAndOwnerOnlyRPC(_info, playerAvatar2.photonView))
			{
				SemiFunc.PlayerCarryThrustHost(playerAvatar, playerAvatar2);
			}
		}
	}

	[PunRPC]
	public void TesterUpgradeCommandRPC(string _steamID, string upgradeName, int upgradeNum, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromSteamID(_steamID);
		if (!playerAvatar || (SemiFunc.IsMultiplayer() && (Debug.isDebugBuild ? (!SemiFunc.MasterAndOwnerOnlyRPC(_info, playerAvatar.photonView)) : (!SemiFunc.MasterOnlyRPC(_info)))))
		{
			return;
		}
		switch (upgradeName)
		{
		case "CrouchRest":
			UpgradePlayerCrouchRest(_steamID, upgradeNum);
			return;
		case "ExtraJump":
			UpgradePlayerExtraJump(_steamID, upgradeNum);
			return;
		case "Health":
			UpgradePlayerHealth(_steamID, upgradeNum);
			return;
		case "Launch":
			UpgradePlayerTumbleLaunch(_steamID, upgradeNum);
			return;
		case "MapPlayerCount":
			UpgradeMapPlayerCount(_steamID, upgradeNum);
			return;
		case "Range":
			UpgradePlayerGrabRange(_steamID, upgradeNum);
			return;
		case "Speed":
			UpgradePlayerSprintSpeed(_steamID, upgradeNum);
			return;
		case "Stamina":
			UpgradePlayerEnergy(_steamID, upgradeNum);
			return;
		case "Strength":
			UpgradePlayerGrabStrength(_steamID, upgradeNum);
			return;
		case "Throw":
			UpgradePlayerThrowStrength(_steamID, upgradeNum);
			return;
		case "TumbleWings":
			UpgradePlayerTumbleWings(_steamID, upgradeNum);
			return;
		case "TumbleClimb":
			UpgradePlayerTumbleClimb(_steamID, upgradeNum);
			return;
		case "DeathHeadBattery":
			UpgradeDeathHeadBattery(_steamID, upgradeNum);
			return;
		}
		if (StatsManager.instance.dictionaryOfDictionaries.ContainsKey("playerUpgrade" + upgradeName))
		{
			int valueOrDefault = StatsManager.instance.dictionaryOfDictionaries["playerUpgrade" + upgradeName].GetValueOrDefault(_steamID, 0);
			int num = Math.Max(0, valueOrDefault + upgradeNum) - valueOrDefault;
			if (num != 0)
			{
				StatsManager.instance.dictionaryOfDictionaries["playerUpgrade" + upgradeName][_steamID] = valueOrDefault + num;
			}
		}
	}

	[PunRPC]
	public void TesterNoAggroCommandRPC(string _steamID, bool _state, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromSteamID(_steamID);
		if (!playerAvatar || (SemiFunc.IsMultiplayer() && (Debug.isDebugBuild ? (!SemiFunc.MasterAndOwnerOnlyRPC(_info, playerAvatar.photonView)) : (!SemiFunc.MasterOnlyRPC(_info)))))
		{
			return;
		}
		if (_state)
		{
			if ((bool)DebugCommandHandler.instance && !DebugCommandHandler.instance.enemyNoVision.Contains(_steamID))
			{
				DebugCommandHandler.instance.enemyNoVision.Add(_steamID);
			}
			if ((bool)EnemyDirector.instance && !EnemyDirector.instance.debugNoVision.Contains(_steamID))
			{
				EnemyDirector.instance.debugNoVision.Add(_steamID);
			}
		}
		else
		{
			if ((bool)DebugCommandHandler.instance)
			{
				DebugCommandHandler.instance.enemyNoVision.Remove(_steamID);
			}
			if ((bool)EnemyDirector.instance)
			{
				EnemyDirector.instance.debugNoVision.Remove(_steamID);
			}
		}
	}

	[PunRPC]
	public void TesterItemFloorCommandRPC(string _steamID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromSteamID(_steamID);
			if ((bool)playerAvatar && (!SemiFunc.IsMultiplayer() || !(Debug.isDebugBuild ? (!SemiFunc.MasterAndOwnerOnlyRPC(_info, playerAvatar.photonView)) : (!SemiFunc.MasterOnlyRPC(_info)))) && (bool)DebugCommandHandler.instance)
			{
				DebugCommandHandler.instance.ItemFloorSpawn(playerAvatar);
			}
		}
	}
}
