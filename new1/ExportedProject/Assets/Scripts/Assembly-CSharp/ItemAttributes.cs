using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Photon.Pun;
using UnityEngine;

public class ItemAttributes : MonoBehaviour
{
	private enum IconState
	{
		Unstarted = 0,
		Waiting = 1,
		Complete = 2
	}

	private static readonly HashSet<ItemAttributes> pendingIcons = new HashSet<ItemAttributes>();

	private static int iconWorkFrame = -1;

	private static double iconWorkTime;

	private IconState iconState;

	private Coroutine iconCoroutine;

	private Task bakedIconLoad;

	private Sprite generatedIcon;

	private bool iconShared;

	private static readonly Dictionary<string, Sprite> iconCache = new Dictionary<string, Sprite>();

	private Texture2D generatedIconTexture;

	private PhotonView photonView;

	public Item item;

	public Vector3 costOffset;

	internal SemiFunc.emojiIcon emojiIcon;

	internal ColorPresets colorPreset;

	internal int value;

	internal RoomVolumeCheck roomVolumeCheck;

	private float inStartRoomCheckTimer;

	internal bool blockExtraction;

	private ItemEquippable itemEquippable;

	private Transform itemVolume;

	internal bool shopItem;

	private PhysGrabObject physGrabObject;

	internal bool disableUI;

	internal string itemName;

	internal string instanceName;

	internal float showInfoTimer;

	internal bool hasIcon;

	public Sprite icon;

	private SemiFunc.itemType itemType;

	private ItemToggle itemToggle;

	private float isHeldTimer;

	private string itemTag = "";

	private string promptName = "";

	private string itemAssetName = "";

	private float itemValueMin;

	private float itemValueMax;

	private string cachedItemName;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		pendingIcons.Clear();
		iconWorkFrame = -1;
		iconWorkTime = 0.0;
	}

	internal static bool IconsReady(int _sceneHandle)
	{
		foreach (ItemAttributes pendingIcon in pendingIcons)
		{
			if ((bool)pendingIcon && pendingIcon.gameObject.activeInHierarchy && pendingIcon.gameObject.scene.handle == _sceneHandle)
			{
				return false;
			}
		}
		return true;
	}

	private static bool IconWorkReady()
	{
		if (iconWorkFrame != Time.frameCount)
		{
			iconWorkFrame = Time.frameCount;
			iconWorkTime = 0.0;
		}
		return iconWorkTime < 0.002;
	}

	private void OnEnable()
	{
		if (iconState != IconState.Complete)
		{
			hasIcon = false;
			pendingIcons.Add(this);
			if (iconState == IconState.Waiting && iconCoroutine == null)
			{
				iconCoroutine = StartCoroutine(GenerateIcon());
			}
		}
	}

	private void OnDisable()
	{
		if (!base.gameObject.activeInHierarchy || iconState == IconState.Unstarted)
		{
			if (iconCoroutine != null)
			{
				StopCoroutine(iconCoroutine);
			}
			iconCoroutine = null;
			pendingIcons.Remove(this);
			hasIcon = true;
		}
	}

	private void OnValidate()
	{
		if (!SemiFunc.OnValidateCheck())
		{
			_ = base.enabled;
		}
	}

	private void Awake()
	{
		photonView = GetComponent<PhotonView>();
		physGrabObject = GetComponent<PhysGrabObject>();
		if ((bool)item)
		{
			colorPreset = item.colorPreset;
		}
		else
		{
			colorPreset = null;
		}
		if ((bool)item)
		{
			emojiIcon = item.emojiIcon;
		}
		else
		{
			emojiIcon = SemiFunc.emojiIcon.drone_heal;
		}
		LocalizationManager.instance.AddLocalizationChangedCallback(RefreshLocalizations);
		RefreshLocalizations();
	}

	private void RefreshLocalizations()
	{
		if ((bool)item)
		{
			cachedItemName = item.itemNameLocalized?.GetLocalizedString() ?? item.itemName;
		}
	}

	private void Start()
	{
		try
		{
			StartSetup();
		}
		catch
		{
			if (iconCoroutine != null)
			{
				StopCoroutine(iconCoroutine);
			}
			IconComplete();
			throw;
		}
	}

	private void StartSetup()
	{
		itemName = item.itemName;
		instanceName = null;
		itemToggle = GetComponent<ItemToggle>();
		itemType = item.itemType;
		itemAssetName = item.name;
		itemValueMin = item.value.valueMin;
		itemValueMax = item.value.valueMax;
		if (SemiFunc.RunIsShop())
		{
			shopItem = true;
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			ItemVolume componentInChildren = GetComponentInChildren<ItemVolume>();
			if ((bool)componentInChildren)
			{
				itemVolume = componentInChildren.transform;
			}
			if ((bool)itemVolume)
			{
				Vector3 vector = itemVolume.position - base.transform.position;
				base.transform.position -= vector;
				Rigidbody component = GetComponent<Rigidbody>();
				component.position -= vector;
				if (SemiFunc.IsMultiplayer())
				{
					GetComponent<PhotonTransformView>().Teleport(component.position, base.transform.rotation);
				}
				UnityEngine.Object.Destroy(itemVolume.gameObject);
			}
		}
		if (!shopItem)
		{
			ItemManager.instance.AddSpawnedItem(this);
		}
		base.transform.parent = LevelGenerator.Instance.ItemParent.transform;
		GetValue();
		roomVolumeCheck = GetComponent<RoomVolumeCheck>();
		itemEquippable = GetComponent<ItemEquippable>();
		if ((bool)itemEquippable)
		{
			itemEquippable.itemEmojiIcon = emojiIcon;
			itemEquippable.itemEmoji = emojiIcon.ToString();
		}
		iconState = IconState.Waiting;
		iconCoroutine = StartCoroutine(GenerateIcon());
		StartCoroutine(LateStart());
	}

	private IEnumerator GenerateIcon()
	{
		yield return null;
		IEnumerator _generation = GenerateIconNow();
		try
		{
			while (true)
			{
				if (!IconWorkReady())
				{
					yield return null;
					continue;
				}
				double realtimeSinceStartupAsDouble = Time.realtimeSinceStartupAsDouble;
				bool flag;
				try
				{
					flag = _generation.MoveNext();
				}
				finally
				{
					iconWorkTime += Time.realtimeSinceStartupAsDouble - realtimeSinceStartupAsDouble;
				}
				if (flag)
				{
					yield return _generation.Current;
					continue;
				}
				break;
			}
		}
		finally
		{
			ItemAttributes itemAttributes = this;
			(_generation as IDisposable)?.Dispose();
			itemAttributes.IconComplete();
		}
	}

	private void IconComplete()
	{
		hasIcon = true;
		iconState = IconState.Complete;
		iconCoroutine = null;
		pendingIcons.Remove(this);
	}

	private IEnumerator GenerateIconNow()
	{
		SemiIconMaker _iconMaker = GetComponentInChildren<SemiIconMaker>(includeInactive: true);
		try
		{
			if (!itemEquippable || (bool)icon)
			{
				yield break;
			}
			string text = (Application.isEditor ? Path.Combine("Cache", "Editor") : "Cache");
			string _iconName = base.gameObject.name.Replace("(Clone)", "");
			string _filePath = Path.Combine(Application.persistentDataPath, text, "Icons", "Items", _iconName.ToLowerInvariant() + ".png");
			if ((bool)DebugComputerCheck.instance && !DebugComputerCheck.instance.DebugDisable && DebugComputerCheck.instance.ItemDebug && DebugComputerCheck.instance.DisableItemIconCache)
			{
				_filePath = null;
			}
			if (_filePath != null && iconCache.TryGetValue(_iconName, out var sprite) && (bool)sprite)
			{
				icon = sprite;
				iconShared = true;
			}
			if (_filePath != null && !icon)
			{
				if (bakedIconLoad == null)
				{
					bakedIconLoad = SemiIconMaker.LoadBakedIcon("Items", item.name + "|" + _iconName, this, (Sprite _sprite) =>
					{
						icon = _sprite;
						generatedIcon = _sprite;
						generatedIconTexture = _sprite.texture;
					});
				}
				while (!bakedIconLoad.IsCompleted)
				{
					yield return null;
				}
			}
			if (!icon)
			{
				icon = SemiFunc.LoadSpriteFromFile(_filePath);
			}
			if (!icon && (bool)_iconMaker)
			{
				SemiIconMaker.IconReadback _readback = IconCapture(_iconMaker, _filePath, _async: true);
				if (_readback != null)
				{
					double _deadline = Time.realtimeSinceStartupAsDouble + 5.0;
					while (!_readback.done && Time.realtimeSinceStartupAsDouble < _deadline)
					{
						yield return null;
					}
					if (_readback.done && !_readback.failed)
					{
						icon = _readback.CreateSprite(_filePath);
					}
					if (!icon)
					{
						IconCapture(_iconMaker, _filePath, _async: false);
					}
				}
			}
			else if (!icon)
			{
				Debug.LogWarning("no IconMaker found in " + _iconName + "... add the SemiIconMaker prefab and line up its camera for a proper icon.. or make a custom icon and put it in the Item Attributes");
			}
			generatedIcon = icon;
			if ((bool)generatedIcon)
			{
				generatedIconTexture = generatedIcon.texture;
			}
			if ((bool)icon && !iconShared && _filePath != null)
			{
				iconCache[_iconName] = icon;
				iconShared = true;
			}
		}
		finally
		{
			if ((bool)_iconMaker)
			{
				_iconMaker.gameObject.SetActive(value: false);
			}
		}
	}

	private SemiIconMaker.IconReadback IconCapture(SemiIconMaker _iconMaker, string _filePath, bool _async)
	{
		BatteryVisualLogic componentInChildren = GetComponentInChildren<BatteryVisualLogic>(includeInactive: true);
		bool active = (bool)componentInChildren && componentInChildren.gameObject.activeSelf;
		GameObject itemIconLights = ItemManager.instance.itemIconLights;
		bool activeSelf = itemIconLights.activeSelf;
		try
		{
			if ((bool)componentInChildren)
			{
				componentInChildren.gameObject.SetActive(value: false);
			}
			if (!activeSelf)
			{
				itemIconLights.SetActive(value: true);
			}
			if (_async)
			{
				SemiIconMaker.IconReadback iconReadback = _iconMaker.CreateIconReadback();
				if (iconReadback != null)
				{
					return iconReadback;
				}
			}
			icon = _iconMaker.CreateIconFromRenderTexture(_filePath);
			return null;
		}
		finally
		{
			if ((bool)componentInChildren)
			{
				componentInChildren.gameObject.SetActive(active);
			}
			if ((bool)itemIconLights && !activeSelf)
			{
				itemIconLights.SetActive(value: false);
			}
		}
	}

	private IEnumerator LateStart()
	{
		while (!LevelGenerator.Instance.Generated)
		{
			yield return new WaitForSeconds(0.1f);
		}
		photonView = GetComponent<PhotonView>();
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			StatsManager.instance.ItemFetchName(itemAssetName, this, photonView.ViewID);
		}
	}

	public void GetValue()
	{
		if (!GameManager.Multiplayer() || PhotonNetwork.IsMasterClient)
		{
			float num = UnityEngine.Random.Range(itemValueMin, itemValueMax) * ShopManager.instance.itemValueMultiplier;
			if (num < 1000f)
			{
				num = 1000f;
			}
			num = Mathf.Ceil(num / 1000f);
			if (itemType == SemiFunc.itemType.item_upgrade)
			{
				num = ShopManager.instance.UpgradeValueGet(num, item);
			}
			else if (itemType == SemiFunc.itemType.healthPack)
			{
				num = ShopManager.instance.HealthPackValueGet(num);
			}
			else if (itemType == SemiFunc.itemType.power_crystal)
			{
				num = ShopManager.instance.CrystalValueGet(num);
			}
			value = (int)num;
			if (GameManager.Multiplayer() && photonView.ViewID != 0)
			{
				photonView.RPC("GetValueRPC", RpcTarget.Others, value);
			}
		}
	}

	[PunRPC]
	public void GetValueRPC(int _value, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			value = _value;
		}
	}

	public int ValueDiscount(float _discount, int _minimumValue = 0)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return 0;
		}
		int num = value;
		int num2 = Mathf.Max(Mathf.CeilToInt((float)value * Mathf.Clamp01(_discount)), Mathf.Max(0, _minimumValue));
		if (num2 <= 0)
		{
			return 0;
		}
		value = Mathf.Max(0, value - num2);
		if (SemiFunc.IsMultiplayer() && (bool)photonView && photonView.ViewID != 0)
		{
			photonView.RPC("GetValueRPC", RpcTarget.Others, value);
		}
		if (shopItem)
		{
			SemiFunc.ShopUpdateCost();
		}
		return num - value;
	}

	public void DisableUI(bool _disable)
	{
		disableUI = _disable;
	}

	private void ShopInTruckLogic()
	{
		if ((!SemiFunc.RunIsShop() && !RunManager.instance.levelIsShop) || !SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (inStartRoomCheckTimer > 0f)
		{
			inStartRoomCheckTimer -= Time.deltaTime;
			return;
		}
		bool flag = false;
		if (!blockExtraction)
		{
			foreach (RoomVolume currentRoom in roomVolumeCheck.CurrentRooms)
			{
				if (currentRoom.Extraction)
				{
					flag = true;
					break;
				}
			}
		}
		bool flag2 = ShopManager.instance.shoppingList.Contains(this);
		if (!flag & flag2)
		{
			ShopManager.instance.ShoppingListItemRemove(this);
		}
		inStartRoomCheckTimer = 0.5f;
		if (flag && !flag2)
		{
			ShopManager.instance.ShoppingListItemAdd(this);
		}
	}

	private void Update()
	{
		if (showInfoTimer > 0f && physGrabObject.grabbedLocal)
		{
			itemTag = "";
			promptName = "";
			showInfoTimer = 0f;
		}
		if (showInfoTimer > 0f)
		{
			if (!PhysGrabber.instance.grabbed)
			{
				ShowingInfo();
				showInfoTimer -= Time.fixedDeltaTime;
			}
			else
			{
				showInfoTimer = 0f;
			}
		}
		ShopInTruckLogic();
		if (physGrabObject.playerGrabbing.Count > 0 && !disableUI && PhysGrabber.instance.grabbedPhysGrabObject == physGrabObject && PhysGrabber.instance.grabbed)
		{
			ShowingInfo();
		}
		if (isHeldTimer > 0f)
		{
			isHeldTimer -= Time.deltaTime;
		}
		if (isHeldTimer <= 0f && physGrabObject.grabbedLocal)
		{
			isHeldTimer = 0.2f;
		}
		if (isHeldTimer > 0f)
		{
			if (SemiFunc.RunIsShop() && !PhysGrabber.instance.grabbed && PhysGrabber.instance.currentlyLookingAtItemAttributes == this)
			{
				WorldSpaceUIValue.instance.Show(physGrabObject, value, _cost: true, costOffset);
			}
			SemiFunc.UIItemInfoText(this, promptName);
		}
		else if (itemTag != "")
		{
			itemTag = "";
			promptName = "";
		}
	}

	public void ShowingInfo()
	{
		if (isHeldTimer < 0f)
		{
			return;
		}
		bool grabbedLocal = physGrabObject.grabbedLocal;
		if ((!grabbedLocal && !SemiFunc.RunIsShop()) || DebugCommandHandler.instance.hideItemLabels)
		{
			return;
		}
		isHeldTimer = 0.2f;
		bool flag = SemiFunc.RunIsShop() && (itemType == SemiFunc.itemType.item_upgrade || itemType == SemiFunc.itemType.healthPack);
		ItemToggle itemToggle = this.itemToggle;
		if ((bool)itemToggle && !itemToggle.disabled && !flag && itemTag == "")
		{
			itemTag = SemiFunc.InputDisplayReplaceTags("[interact]");
			if (grabbedLocal)
			{
				promptName = cachedItemName + " <color=#FFFFFF>[" + itemTag + "]</color>";
			}
			else
			{
				promptName = cachedItemName;
			}
		}
		else if (!flag && showInfoTimer <= 0f && (bool)itemToggle && !itemToggle.disabled && itemTag != "")
		{
			promptName = cachedItemName + " <color=#FFFFFF>[" + itemTag + "]</color>";
		}
		else
		{
			promptName = cachedItemName;
		}
	}

	public void ShowInfo()
	{
		if (SemiFunc.RunIsShop() && !physGrabObject.grabbedLocal)
		{
			isHeldTimer = 0.1f;
			showInfoTimer = 0.1f;
		}
	}

	private void OnDestroy()
	{
		pendingIcons.Remove(this);
		if (!iconShared)
		{
			if ((bool)generatedIcon)
			{
				UnityEngine.Object.Destroy(generatedIcon);
			}
			if ((bool)generatedIconTexture)
			{
				UnityEngine.Object.Destroy(generatedIconTexture);
			}
		}
		LocalizationManager.instance.RemoveLocalizationChangedCallback(RefreshLocalizations);
	}
}
