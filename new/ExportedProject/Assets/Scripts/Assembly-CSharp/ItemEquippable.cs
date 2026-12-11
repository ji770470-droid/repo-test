using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using UnityEngine;
using UnityEngine.Serialization;

public class ItemEquippable : MonoBehaviourPunCallbacks
{
	public enum ItemState
	{
		Idle = 0,
		Equipping = 1,
		Equipped = 2,
		Unequipping = 3
	}

	[FormerlySerializedAs("_currentState")]
	[SerializeField]
	private ItemState currentState;

	public Sprite ItemIcon;

	private InventorySpot equippedSpot;

	private int ownerPlayerId = -1;

	internal bool isEquipped;

	internal bool isEquippedPrev;

	internal float wasEquippedTimer;

	internal bool isUnequipping;

	private bool isForceUnequipping;

	internal bool isEquipping;

	private float isUnequippingTimer;

	private float isEquippingTimer;

	public LayerMask ObstructionLayers;

	public SemiFunc.emojiIcon itemEmojiIcon;

	internal string itemEmoji;

	public bool hasInventoryPing;

	public Sound pingSound;

	public bool playPingForAllPlayers = true;

	internal int inventorySpotIndex;

	internal float unequipTimer;

	internal float equipTimer;

	private float pingActiveTimer;

	private const float animationDuration = 0.4f;

	private PhysGrabObject physGrabObject;

	private bool stateStart = true;

	private float itemEquipCubeShowTimer;

	private Vector3 teleportPosition;

	private float teleportPositionForcedTimer;

	private float teleportOffset;

	private float forceGrabTimer;

	private bool wasForceGrabbed;

	private readonly List<PhysGrabber> releaseGrabbersRequested = new List<PhysGrabber>();

	internal PhysGrabber latestOwner;

	private Coroutine animateCoroutine;

	private Rigidbody rb => GetComponent<Rigidbody>();

	private void Start()
	{
		physGrabObject = GetComponent<PhysGrabObject>();
		List<Collider> list = new List<Collider>(GetComponentsInChildren<Collider>());
		if (list.Count <= 0)
		{
			return;
		}
		Bounds bounds = new Bounds(list[0].bounds.center, Vector3.zero);
		foreach (Collider item in list)
		{
			bounds.Encapsulate(item.bounds);
		}
		teleportOffset = bounds.extents.magnitude;
	}

	public bool IsEquipped()
	{
		return currentState == ItemState.Equipped;
	}

	public PlayerAvatar GetOwnerPlayerAvatar()
	{
		if (!SemiFunc.IsMultiplayer())
		{
			return PlayerAvatar.instance;
		}
		if (ownerPlayerId == -1)
		{
			return null;
		}
		PhotonView photonView = PhotonView.Find(ownerPlayerId);
		if (photonView == null)
		{
			return null;
		}
		return photonView.GetComponent<PlayerAvatar>();
	}

	public void SendPing(float amount, float frequency, float time)
	{
		if (IsEquipped() && !(pingActiveTimer > 0f))
		{
			pingActiveTimer = time;
			if (SemiFunc.IsMultiplayer())
			{
				base.photonView.RPC("RPC_SendPing", RpcTarget.All, amount, frequency, time);
			}
			else
			{
				RPC_SendPing(amount, frequency, time);
			}
		}
	}

	[PunRPC]
	private void RPC_SendPing(float amount, float frequency, float time, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		bool flag = !SemiFunc.IsMultiplayer() || PhysGrabber.instance.photonView.ViewID == ownerPlayerId;
		if (flag && inventorySpotIndex != -1)
		{
			InventorySpot spotByIndex = Inventory.instance.GetSpotByIndex(inventorySpotIndex);
			if (spotByIndex != null)
			{
				spotByIndex.Ping(amount, frequency, time);
			}
		}
		if (!hasInventoryPing || pingSound == null || pingSound.Sounds == null || pingSound.Sounds.Length == 0)
		{
			return;
		}
		PlayerAvatar ownerPlayerAvatar = GetOwnerPlayerAvatar();
		if (!(ownerPlayerAvatar == null))
		{
			if (playPingForAllPlayers)
			{
				pingSound.Play(ownerPlayerAvatar.playerAvatarVisuals.headLookAtTransform.position);
			}
			else if (flag)
			{
				pingSound.Play(ownerPlayerAvatar.playerAvatarVisuals.headLookAtTransform.position);
			}
		}
	}

	private bool CollisionCheck()
	{
		return false;
	}

	public void RequestEquip(int spot, int requestingPlayerId = -1)
	{
		if (IsEquipped() || currentState == ItemState.Unequipping)
		{
			return;
		}
		if (SemiFunc.IsMultiplayer())
		{
			PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonID(requestingPlayerId);
			if ((bool)playerAvatar && (PhotonNetwork.IsMasterClient || playerAvatar.photonView.IsMine))
			{
				base.photonView.RPC("RPC_RequestEquip", RpcTarget.MasterClient, spot, requestingPlayerId);
			}
		}
		else
		{
			RPC_RequestEquip(spot, -1);
		}
	}

	[PunRPC]
	private void RPC_RequestEquip(int spotIndex, int physGrabberPhotonViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || spotIndex < 0 || spotIndex >= Inventory.instance.GetAllSpots().Count)
		{
			return;
		}
		bool flag = SemiFunc.IsMultiplayer();
		if (flag)
		{
			PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonID(physGrabberPhotonViewID);
			if (!playerAvatar || !SemiFunc.MasterAndOwnerOnlyRPC(_info, playerAvatar.photonView))
			{
				return;
			}
		}
		if (currentState == ItemState.Idle)
		{
			if (flag)
			{
				base.photonView.RPC("RPC_UpdateItemState", RpcTarget.All, 2, spotIndex, physGrabberPhotonViewID);
			}
			else
			{
				RPC_UpdateItemState(2, spotIndex, physGrabberPhotonViewID);
			}
		}
	}

	[PunRPC]
	private void RPC_UpdateItemState(int state, int spotIndex, int ownerId, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		bool flag = SemiFunc.IsMultiplayer();
		PlayerAvatar playerAvatar = PlayerAvatar.instance;
		if (flag)
		{
			playerAvatar = PhotonView.Find(ownerId)?.GetComponent<PlayerAvatar>();
		}
		if (!playerAvatar || !SemiFunc.MasterAndOwnerOnlyRPC(_info, playerAvatar.photonView))
		{
			return;
		}
		InventorySpot inventorySpot = null;
		if (flag)
		{
			if (PhysGrabber.instance.photonView.ViewID == ownerId && spotIndex != -1)
			{
				inventorySpot = Inventory.instance.GetSpotByIndex(spotIndex);
			}
		}
		else if (spotIndex != -1)
		{
			inventorySpot = Inventory.instance.GetSpotByIndex(spotIndex);
		}
		bool flag2 = false;
		if (inventorySpot == null)
		{
			flag2 = true;
		}
		if (inventorySpot != null && inventorySpot.IsOccupied())
		{
			flag2 = true;
		}
		if (Inventory.instance.IsItemEquipped(this))
		{
			flag2 = true;
		}
		if (state == 2)
		{
			string instanceName = GetComponent<ItemAttributes>().instanceName;
			StatsManager.instance.PlayerInventoryUpdate(playerAvatar.steamID, instanceName, spotIndex);
			currentState = ItemState.Equipped;
			if (!flag2)
			{
				equippedSpot = inventorySpot;
				equippedSpot?.EquipItem(this);
				if ((bool)playerAvatar && playerAvatar.physGrabber.overrideGrabTarget == physGrabObject)
				{
					playerAvatar.physGrabber.OverrideGrab(null, 0f);
				}
			}
			else
			{
				equippedSpot = null;
			}
		}
		else
		{
			equippedSpot?.UnequipItem();
			equippedSpot = null;
		}
		inventorySpotIndex = spotIndex;
		currentState = (ItemState)state;
		ownerPlayerId = ownerId;
		stateStart = true;
		UpdateVisuals();
	}

	private void IsEquippingAndUnequippingTimer()
	{
		if (isEquippingTimer > 0f)
		{
			if (isEquippingTimer <= 0f)
			{
				isEquipping = false;
			}
			isEquippingTimer -= Time.deltaTime;
		}
		if (isUnequippingTimer > 0f)
		{
			if (isUnequippingTimer <= 0f)
			{
				isUnequipping = false;
			}
			isUnequippingTimer -= Time.deltaTime;
		}
	}

	public void RequestUnequip()
	{
		if (IsEquipped())
		{
			currentState = ItemState.Unequipping;
			if (SemiFunc.IsMultiplayer())
			{
				base.photonView.RPC("RPC_StartUnequip", RpcTarget.All, ownerPlayerId);
			}
			else
			{
				RPC_StartUnequip(ownerPlayerId);
			}
		}
	}

	[PunRPC]
	private void RPC_StartUnequip(int requestingPlayerId)
	{
		if (ownerPlayerId == requestingPlayerId && (!SemiFunc.IsMultiplayer() || PhysGrabber.instance.photonView.ViewID == ownerPlayerId))
		{
			PerformUnequip(requestingPlayerId);
		}
	}

	private void PerformUnequip(int requestingPlayerId)
	{
		isForceUnequipping = false;
		unequipTimer = 0.4f;
		SetRotation();
		currentState = ItemState.Unequipping;
		physGrabObject.OverrideDeactivateReset();
		if ((bool)Camera.main)
		{
			RayHitTestNew(Camera.main.transform, 1f);
		}
		if ((bool)PhysGrabber.instance)
		{
			PhysGrabber.instance.pullerDistance = PhysGrabber.instance.minDistanceFromPlayer;
		}
		if (SemiFunc.IsMultiplayer())
		{
			base.photonView.RPC("RPC_CompleteUnequip", RpcTarget.MasterClient, requestingPlayerId, teleportPosition, false);
		}
		else
		{
			RPC_CompleteUnequip(requestingPlayerId, teleportPosition, isForceUnequip: false);
		}
	}

	private bool RayHitTestNew(Transform _transform, float distance)
	{
		if ((bool)_transform)
		{
			int layerMask = (int)SemiFunc.LayerMaskGetVisionObstruct() & ~LayerMask.GetMask("Ignore Raycast", "CollisionCheck");
			if (Physics.Raycast(_transform.position, _transform.forward, out var hitInfo, distance, layerMask))
			{
				teleportPosition = hitInfo.point + hitInfo.normal * teleportOffset;
			}
			else
			{
				teleportPosition = _transform.position + _transform.forward * distance;
			}
		}
		return CollisionCheck();
	}

	private bool RayHitTest(float distance)
	{
		int layerMask = (int)SemiFunc.LayerMaskGetVisionObstruct() & ~LayerMask.GetMask("Ignore Raycast", "CollisionCheck");
		if ((bool)Camera.main)
		{
			Physics.Raycast(Camera.main.transform.position, Camera.main.transform.forward, out var _, distance, layerMask);
		}
		return CollisionCheck();
	}

	private Vector3 GetUnequipPosition()
	{
		return base.transform.position;
	}

	[PunRPC]
	private void RPC_CompleteUnequip(int physGrabberPhotonViewID, Vector3 teleportPos, bool isForceUnequip, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		PhysGrabber physGrabber = ((!SemiFunc.IsMultiplayer()) ? PhysGrabber.instance : PhotonView.Find(physGrabberPhotonViewID)?.GetComponent<PhysGrabber>());
		if ((bool)physGrabber && SemiFunc.OwnerOnlyRPC(_info, physGrabber.photonView))
		{
			isForceUnequipping = isForceUnequip;
			StatsManager.instance.PlayerInventoryUpdate(physGrabber.playerAvatar.steamID, "", inventorySpotIndex);
			if (isForceUnequip)
			{
				physGrabObject.Teleport(teleportPos, Quaternion.identity);
			}
			else
			{
				Transform visionTransform = physGrabber.playerAvatar.PlayerVisionTarget.VisionTransform;
				physGrabObject.Teleport(teleportPos, Quaternion.LookRotation(visionTransform.transform.forward, Vector3.up));
			}
			rb.isKinematic = false;
			int num = ((equippedSpot != null) ? equippedSpot.inventorySpotIndex : (-1));
			equippedSpot?.UnequipItem();
			equippedSpot = null;
			ownerPlayerId = -1;
			if (SemiFunc.IsMultiplayer())
			{
				base.photonView.RPC("RPC_UpdateItemState", RpcTarget.All, 3, num, physGrabberPhotonViewID);
			}
			else
			{
				RPC_UpdateItemState(3, num, -1);
			}
			teleportPosition = teleportPos;
			teleportPositionForcedTimer = 0.1f;
		}
	}

	private void UpdateVisuals()
	{
		if (currentState == ItemState.Equipped)
		{
			SetItemActive(isActive: false);
			return;
		}
		if (currentState == ItemState.Idle)
		{
			SetItemActive(isActive: true);
			return;
		}
		_ = currentState;
		_ = 3;
	}

	private void SetItemActive(bool isActive)
	{
	}

	private IEnumerator AnimateUnequip()
	{
		float duration = 0.2f;
		float elapsed = 0f;
		Vector3 originalScale = base.transform.localScale;
		Vector3 targetScale = Vector3.one;
		List<Collider> colliders = new List<Collider>(GetComponentsInChildren<Collider>());
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			physGrabObject.OverrideMass(0.1f, 1f);
			physGrabObject.impactDetector.PlayerHitDisableSet();
		}
		isUnequipping = true;
		isUnequippingTimer = 0.2f;
		Collider _unequipCollider = null;
		bool _hasUnequipCollider = false;
		foreach (Collider item in colliders)
		{
			PhysGrabObjectBoxCollider component = item.GetComponent<PhysGrabObjectBoxCollider>();
			if ((bool)component && component.unEquipCollider)
			{
				item.enabled = true;
				_hasUnequipCollider = true;
				_unequipCollider = item;
				colliders.Remove(item);
				break;
			}
		}
		if (_hasUnequipCollider)
		{
			foreach (Collider item2 in colliders)
			{
				item2.enabled = false;
			}
		}
		else
		{
			foreach (Collider item3 in colliders)
			{
				item3.enabled = true;
			}
		}
		while (elapsed < duration)
		{
			float t = elapsed / duration;
			base.transform.localScale = Vector3.Lerp(originalScale, targetScale, t);
			elapsed += Time.deltaTime;
			yield return null;
		}
		if (_hasUnequipCollider)
		{
			_unequipCollider.enabled = false;
			foreach (Collider item4 in colliders)
			{
				item4.enabled = true;
			}
		}
		isUnequipping = false;
		isUnequippingTimer = 0f;
		base.transform.localScale = targetScale;
		wasForceGrabbed = false;
		if (!isForceUnequipping)
		{
			forceGrabTimer = 1.5f;
		}
		isForceUnequipping = false;
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			physGrabObject.OverrideMass(0.25f);
			while (physGrabObject.rb.mass < physGrabObject.massOriginal)
			{
				physGrabObject.OverrideMass(physGrabObject.rb.mass + 5f * Time.deltaTime);
				yield return null;
			}
		}
	}

	private void ForceGrab()
	{
		if (currentState != ItemState.Idle)
		{
			forceGrabTimer = 0f;
			return;
		}
		bool flag = PhysGrabber.instance.photonView.ViewID == ownerPlayerId;
		if (!(forceGrabTimer > 0f))
		{
			return;
		}
		if (!SemiFunc.IsMultiplayer() | flag)
		{
			PhysGrabber.instance.OverrideGrab(physGrabObject);
			if (SemiFunc.InputUp(InputKey.Grab))
			{
				forceGrabTimer = 0f;
			}
			else if (PhysGrabber.instance.grabbedPhysGrabObject == physGrabObject)
			{
				wasForceGrabbed = true;
			}
			else if (wasForceGrabbed)
			{
				forceGrabTimer = 0f;
			}
		}
		forceGrabTimer -= Time.deltaTime;
	}

	private IEnumerator AnimateEquip()
	{
		float duration = 0.1f;
		float elapsed = 0f;
		Vector3 originalScale = base.transform.localScale;
		Vector3 targetScale = originalScale * 0.01f;
		List<Collider> list = new List<Collider>(GetComponentsInChildren<Collider>());
		isEquipping = true;
		isEquippingTimer = 0.2f;
		Bounds bounds = new Bounds(base.transform.position, Vector3.zero);
		foreach (Collider item in list)
		{
			bounds.Encapsulate(item.bounds);
		}
		SemiFunc.AwakeRigidbodyBox(bounds.center, Quaternion.identity, bounds.size);
		foreach (Collider item2 in list)
		{
			item2.enabled = false;
		}
		while (elapsed < duration)
		{
			float t = elapsed / duration;
			base.transform.localScale = Vector3.Lerp(originalScale, targetScale, t);
			elapsed += Time.deltaTime;
			yield return null;
		}
		isEquipping = false;
		isEquippingTimer = 0f;
		base.transform.localScale = targetScale;
	}

	public void ForceUnequip(Vector3 dropPosition, int physGrabberPhotonViewID)
	{
		if (currentState != ItemState.Idle)
		{
			isForceUnequipping = true;
			unequipTimer = 0.4f;
			currentState = ItemState.Unequipping;
			physGrabObject.OverrideDeactivateReset();
			dropPosition += Random.insideUnitSphere * 0.2f;
			teleportPosition = dropPosition;
			if (SemiFunc.IsMultiplayer())
			{
				base.photonView.RPC("RPC_CompleteUnequip", RpcTarget.MasterClient, physGrabberPhotonViewID, teleportPosition, true);
			}
			else
			{
				RPC_CompleteUnequip(physGrabberPhotonViewID, teleportPosition, isForceUnequip: true);
			}
		}
	}

	private void WasEquippedTimer()
	{
		if (isEquippedPrev != isEquipped)
		{
			wasEquippedTimer = 0.5f;
			isEquippedPrev = isEquipped;
		}
		if (wasEquippedTimer > 0f)
		{
			wasEquippedTimer -= Time.deltaTime;
		}
	}

	private void Update()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && teleportPositionForcedTimer > 0f)
		{
			teleportPositionForcedTimer -= Time.deltaTime;
			if (!rb.isKinematic)
			{
				rb.linearVelocity = Vector3.zero;
				rb.angularVelocity = Vector3.zero;
			}
			physGrabObject.Teleport(teleportPosition, physGrabObject.transform.rotation);
		}
		if (SemiFunc.RunIsArena())
		{
			return;
		}
		if (pingActiveTimer > 0f)
		{
			pingActiveTimer -= Time.deltaTime;
		}
		ForceGrab();
		WasEquippedTimer();
		IsEquippingAndUnequippingTimer();
		switch (currentState)
		{
		case ItemState.Idle:
			StateIdle();
			break;
		case ItemState.Equipping:
			StateEquipping();
			break;
		case ItemState.Equipped:
			StateEquipped();
			break;
		case ItemState.Unequipping:
			StateUnequipping();
			break;
		}
		if (unequipTimer > 0f)
		{
			unequipTimer -= Time.deltaTime;
		}
		if (equipTimer > 0f)
		{
			equipTimer -= Time.deltaTime;
		}
		if (itemEquipCubeShowTimer > 0f)
		{
			itemEquipCubeShowTimer -= Time.deltaTime;
			if (itemEquipCubeShowTimer <= 0f)
			{
				Vector3 localScale = base.transform.localScale;
				base.transform.localScale = Vector3.one;
				base.transform.localScale = localScale;
			}
		}
	}

	private void StateIdleStart()
	{
		if (stateStart)
		{
			stateStart = false;
		}
	}

	private void StateIdle()
	{
		if (currentState == ItemState.Idle)
		{
			StateIdleStart();
			isEquipped = false;
		}
	}

	private void StateEquippingStart()
	{
		if (stateStart)
		{
			stateStart = false;
		}
	}

	private void StateEquipping()
	{
		if (currentState == ItemState.Equipping)
		{
			StateEquippingStart();
			currentState = ItemState.Equipped;
			isEquipped = true;
		}
	}

	private void StateEquippedStart()
	{
		if (stateStart)
		{
			stateStart = false;
			releaseGrabbersRequested.Clear();
			AssetManager.instance.soundEquip.Play(physGrabObject.midPoint);
			if (animateCoroutine != null)
			{
				StopCoroutine(animateCoroutine);
				isUnequipping = false;
				isUnequippingTimer = 0f;
			}
			animateCoroutine = StartCoroutine(AnimateEquip());
		}
	}

	private void StateEquipped()
	{
		if (currentState != ItemState.Equipped)
		{
			return;
		}
		StateEquippedStart();
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			List<PhysGrabber> playerGrabbing = physGrabObject.playerGrabbing;
			for (int num = releaseGrabbersRequested.Count - 1; num >= 0; num--)
			{
				if (!releaseGrabbersRequested[num] || !playerGrabbing.Contains(releaseGrabbersRequested[num]))
				{
					releaseGrabbersRequested.RemoveAt(num);
				}
			}
			foreach (PhysGrabber item in playerGrabbing.ToList())
			{
				if (!releaseGrabbersRequested.Contains(item))
				{
					releaseGrabbersRequested.Add(item);
					item.OverrideGrabRelease(base.photonView.ViewID);
				}
			}
		}
		if (!isEquipped)
		{
			equipTimer = 0.5f;
		}
		isEquipped = true;
		if (physGrabObject.transform.localScale.magnitude < 0.1f)
		{
			physGrabObject.OverrideDeactivate();
		}
	}

	private void StateUnequippingStart()
	{
		if (stateStart)
		{
			stateStart = false;
			AssetManager.instance.soundUnequip.Play(physGrabObject.midPoint);
			if (animateCoroutine != null)
			{
				StopCoroutine(animateCoroutine);
				isEquipping = false;
				isEquippingTimer = 0f;
			}
			animateCoroutine = StartCoroutine(AnimateUnequip());
		}
	}

	private void StateUnequipping()
	{
		if (currentState == ItemState.Unequipping)
		{
			StateUnequippingStart();
			currentState = ItemState.Idle;
			isEquipped = false;
		}
	}

	private void SetRotation()
	{
		if ((bool)Camera.main)
		{
			physGrabObject.transform.rotation = Quaternion.LookRotation(Camera.main.transform.forward, Vector3.up);
		}
		physGrabObject.rb.rotation = physGrabObject.transform.rotation;
	}

	private void OnDestroy()
	{
		if ((bool)equippedSpot)
		{
			equippedSpot.UnequipItem();
		}
	}
}
