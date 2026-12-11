using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using Platforms;
using UnityEngine;
using UnityEngine.AI;

public class PlayerAvatar : MonoBehaviour, IPunObservable
{
	public PhotonView photonView;

	public Transform playerTransform;

	public Transform lowPassRaycastPoint;

	public GameObject spectateCamera;

	public Transform spectatePoint;

	public PhysGrabber physGrabber;

	public PlayerPhysPusher playerPhysPusher;

	public PlayerAvatarVisuals playerAvatarVisuals;

	public PlayerExpression playerExpression;

	public PlayerHealth playerHealth;

	public FlashlightController flashlightController;

	public FlashlightLightAim flashlightLightAim;

	public MapToolController mapToolController;

	public PlayerDeathEffects playerDeathEffects;

	public PlayerReviveEffects playerReviveEffects;

	internal PlayerDeathHead playerDeathHead;

	public PlayerHealthGrab healthGrab;

	internal PlayerTumble tumble;

	public PlayerPhysObjectStander physObjectStander;

	public PlayerPhysObjectFinder physObjectFinder;

	public GameObject deathSpot;

	public PlayerCosmetics playerCosmetics;

	private Collider playerCollider;

	internal string playerName;

	internal string steamID;

	[Space]
	public PlayerLocalCamera localCamera;

	[Space]
	public PlayerVisionTarget PlayerVisionTarget;

	public RoomVolumeCheck RoomVolumeCheck;

	public Materials.MaterialTrigger MaterialTrigger;

	[Space]
	internal bool isLocal;

	internal bool isDisabled;

	internal bool outroDone;

	internal bool spawned;

	private bool spawnImpulse = true;

	private int spawnFrames = 3;

	private bool spawnDoneImpulse = true;

	private Vector3 spawnPosition;

	internal Quaternion spawnRotation;

	private bool spawnDebug;

	internal bool finalHeal;

	internal bool isCrouching;

	internal bool isSprinting;

	internal bool isCrawling;

	internal bool isSliding;

	internal bool isMoving;

	internal bool isGrounded;

	internal bool isTumbling;

	internal Vector3 InputDirectionRaw;

	internal float InputAnalogAmount = 1f;

	internal Vector3 LastNavmeshPosition;

	internal float LastNavMeshPositionTimer;

	internal PlayerVoiceChat voiceChat;

	internal bool voiceChatFetched;

	private int voiceChatPhotonViewID = -1;

	private int voiceChatOwnerActorNumber = -1;

	private bool voiceChatLinkRPCSent;

	private Rigidbody rb;

	internal Vector3 rbVelocity;

	internal Vector3 rbVelocityRaw;

	private float rbDiscreteTimer;

	internal Vector3 clientPosition = Vector3.zero;

	internal Vector3 clientPositionCurrent = Vector3.zero;

	internal Quaternion clientRotation = Quaternion.identity;

	internal Quaternion clientRotationCurrent = Quaternion.identity;

	internal Vector3 clientCameraPosition;

	internal Quaternion clientCameraRotation = Quaternion.identity;

	internal Vector3 clientCameraViewPosition;

	internal float clientCameraVisibilityDistance;

	internal float clientCameraStateReceiveTime;

	internal float clientCameraStatePacketAge = float.PositiveInfinity;

	internal float clientCameraStateSpeed = 40f;

	internal ushort clientVoicePing;

	internal bool clientCameraStateValid;

	internal bool rotationDisabled;

	internal bool rotationOverrideActive;

	private readonly SemiNetPackedStream networkPackedStream = new SemiNetPackedStream(80);

	private Vector3 networkFlashlightAimPosition;

	private bool networkFlashlightAimInitialized;

	private int cameraCullingTransitionRevision;

	public Sound jumpSound;

	public Sound extraJumpSound;

	public Sound landSound;

	public Sound slideSound;

	[Space]
	public Sound standToCrouchSound;

	public Sound crouchToStandSound;

	[Space]
	public Sound crouchToCrawlSound;

	public Sound crawlToCrouchSound;

	[Space]
	public Sound deathBuildupSound;

	public Sound deathSound;

	[Space]
	public Sound tumbleStartSound;

	public Sound tumbleStopSound;

	public Sound tumbleBreakFreeSound;

	[Space]
	public Sound truckReturn;

	public Sound truckReturnGlobal;

	internal bool clientPhysRiding;

	internal int clientPhysRidingID;

	internal Vector3 clientPhysRidingPosition;

	internal Transform clientPhysRidingTransform;

	internal PhysGrabObject clientPhysRidingObject;

	public static PlayerAvatar instance;

	internal bool spectating;

	internal bool deadSet;

	private float deadTime = 0.5f;

	private float deadTimer;

	internal float enemyVisionFreezeTimer;

	private Transform deadEnemyLookAtTransform;

	internal int steamIDshort;

	internal PlayerAvatarCollision playerAvatarCollision;

	internal bool fallDamageResetState;

	private bool fallDamageResetStatePrevious;

	private float fallDamageResetTimer;

	private bool falling;

	internal int playerPing;

	private float playerPingTimer;

	internal bool quitApplication;

	private float overrrideAnimationSpeedTimer;

	private float overrrideAnimationSpeedTarget;

	private float overrrideAnimationSpeedIn;

	private float overrrideAnimationSpeedOut;

	private float overrideAnimationSpeedLerp;

	private bool overrideAnimationSpeedActive;

	private float overrideAnimationSpeedTime;

	private SpringFloat overridePupilSizeSpring = new SpringFloat();

	private bool overridePupilSizeActive;

	private float overridePupilSizeTimer;

	private float overridePupilSizeTime;

	private float overridePupilSizeMultiplier = 1f;

	private float overridePupilSizeMultiplierTarget = 1f;

	private float overridePupilSpringSpeedIn = 15f;

	private float overridePupilSpringDampIn = 0.3f;

	private float overridePupilSpringSpeedOut = 15f;

	private float overridePupilSpringDampOut = 0.3f;

	private int overridePupilSizePrio;

	private float overridePupilNetworkMultiplier;

	private int overridePupilNetworkPriority;

	private Vector4 overridePupilNetworkSprings;

	private float overridePupilNetworkTime;

	internal float overrideTTSPositionTimer;

	internal int upgradeMapPlayerCount;

	internal bool levelAnimationCompleted;

	internal float upgradeTumbleClimb;

	internal float upgradeDeathHeadBattery;

	internal float upgradeCrouchRest;

	internal bool upgradeCrouchRestActive;

	internal float upgradeTumbleWings;

	private float upgradeTumbleWingsVisualsTimer;

	private float upgradeTumbleWingsPinkTimer;

	internal WorldSpaceUIPlayerName worldSpaceUIPlayerName;

	internal Dictionary<int, float> playerExpressions = new Dictionary<int, float>();

	public ItemUpgradePlayerTumbleWingsLogic upgradeTumbleWingsLogic;

	[HideInInspector]
	public SemiAffectZeroGravity activeZeroGravityAffect;

	[HideInInspector]
	public SemiAffectTorque activeRollAffect;

	internal bool selfDestructPrevented;

	internal float investigateTimer;

	internal byte CameraCullingTeleportSequence
	{
		get
		{
			if (!localCamera)
			{
				return 0;
			}
			return localCamera.CameraCullingTeleportSequence;
		}
	}

	internal bool upgradeTumbleWingsVisualsActive { get; private set; }

	internal bool upgradeTumbleWingsVisualsPink { get; private set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		rb = GetComponent<Rigidbody>();
		photonView = GetComponent<PhotonView>();
		playerCollider = GetComponentInChildren<Collider>();
		isDisabled = false;
		base.transform.position = Vector3.zero + Vector3.forward * 2f;
		playerAvatarCollision = GetComponent<PlayerAvatarCollision>();
		foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
		{
			PhotonView component = player.GetComponent<PhotonView>();
			if (photonView.Owner == component.Owner)
			{
				Object.Destroy(base.gameObject);
				return;
			}
		}
		GameDirector.instance.PlayerList.Add(this);
		if ((bool)EnemyDirector.instance)
		{
			foreach (EnemyParent item in EnemyDirector.instance.enemiesSpawned)
			{
				if ((bool)item && (bool)item.Enemy)
				{
					item.Enemy.PlayerAdded(photonView.ViewID);
				}
			}
		}
		if (!SemiFunc.IsMultiplayer() || photonView.IsMine)
		{
			isLocal = true;
		}
	}

	private void OnDisable()
	{
		upgradeTumbleWingsVisualsTimer = 0f;
		upgradeTumbleWingsPinkTimer = 0f;
		if ((bool)photonView && SemiFunc.IsMasterClientOrSingleplayer() && (!SemiFunc.IsMultiplayer() || PhotonNetwork.InRoom))
		{
			UpgradeTumbleWingsVisualsUpdate();
		}
		upgradeTumbleWingsVisualsActive = false;
		upgradeTumbleWingsVisualsPink = false;
	}

	private void OnDestroy()
	{
		GameDirector.instance.PlayerList.Remove(this);
		foreach (EnemyParent item in EnemyDirector.instance.enemiesSpawned)
		{
			item?.Enemy.PlayerRemoved(photonView.ViewID);
		}
		if ((bool)MenuPageEsc.instance && photonView.Owner != null && MenuPageEsc.instance.playerMicGainSliders.TryGetValue(photonView.Owner, out var value))
		{
			Object.Destroy(value.gameObject);
			MenuPageEsc.instance.playerMicGainSliders.Remove(photonView.Owner);
		}
		Object.Destroy(base.transform.parent.gameObject);
	}

	private void Start()
	{
		overridePupilSizeSpring.speed = 15f;
		overridePupilSizeSpring.damping = 0.3f;
		deadTimer = deadTime;
		if (!SemiFunc.IsMultiplayer() || photonView.IsMine)
		{
			playerTransform = PlayerController.instance.transform;
			playerTransform.position = base.transform.position;
			PlayerController.instance.playerAvatar = base.gameObject;
			PlayerController.instance.playerAvatarScript = base.gameObject.GetComponent<PlayerAvatar>();
			if ((bool)instance)
			{
				Object.Destroy(base.gameObject);
				return;
			}
			instance = this;
		}
		SoundsSetup();
		AddToStatsManager();
		if (SemiFunc.IsMasterClient() && LevelGenerator.Instance.Generated)
		{
			LevelGenerator.Instance.PlayerSpawn();
		}
		StartCoroutine(LateStart());
	}

	private IEnumerator LateStart()
	{
		while (!LevelGenerator.Instance.Generated)
		{
			yield return null;
		}
		yield return new WaitForSeconds(0.2f);
		WorldSpaceUIParent.instance.PlayerName(this);
		while (string.IsNullOrEmpty(steamID))
		{
			yield return null;
		}
		if (StatsManager.instance.playerUpgradeMapPlayerCount.TryGetValue(steamID, out var value))
		{
			upgradeMapPlayerCount = value;
		}
		if (StatsManager.instance.playerUpgradeTumbleWings.TryGetValue(steamID, out var value2))
		{
			upgradeTumbleWings = value2;
		}
		if (StatsManager.instance.playerUpgradeCrouchRest.TryGetValue(steamID, out var value3))
		{
			upgradeCrouchRest = value3;
		}
		if (StatsManager.instance.playerUpgradeTumbleClimb.TryGetValue(steamID, out var value4))
		{
			upgradeTumbleClimb = value4;
		}
		if (StatsManager.instance.playerUpgradeDeathHeadBattery.TryGetValue(steamID, out var value5))
		{
			upgradeDeathHeadBattery = value5;
		}
	}

	private void CrouchRestUpgrade()
	{
		upgradeCrouchRestActive = false;
		if ((!isCrouching && !isCrawling) || isSliding)
		{
			return;
		}
		float num = upgradeCrouchRest;
		if (!isLocal)
		{
			return;
		}
		bool flag = true;
		if (isTumbling && (tumble.notMovingTimer < 1f || physGrabber.grabState == PhysGrabber.GrabState.Climb))
		{
			flag = false;
		}
		if (flag)
		{
			float energyStart = PlayerController.instance.EnergyStart;
			num++;
			float num2 = 1f;
			if (isMoving)
			{
				num2 = 0.5f;
			}
			PlayerController.instance.EnergyCurrent = Mathf.Min(PlayerController.instance.EnergyCurrent + num * Time.deltaTime * num2, energyStart);
			upgradeCrouchRestActive = true;
		}
	}

	private void AddToStatsManager()
	{
		string text = SemiFunc.PlayerGetName(this);
		string text2 = (PlatformManager.instance.IsInitialised() ? PlatformManager.instance.GetPlatformUserId() : "0");
		if (GameManager.Multiplayer() && GameManager.instance.localTest)
		{
			int num = 0;
			Player[] playerList = PhotonNetwork.PlayerList;
			for (int i = 0; i < playerList.Length; i++)
			{
				if (playerList[i].IsLocal)
				{
					text = text + " " + num;
					text2 += num;
					break;
				}
				num++;
			}
		}
		if (GameManager.Multiplayer())
		{
			if (photonView.IsMine)
			{
				photonView.RPC("AddToStatsManagerRPC", RpcTarget.AllBuffered, text, text2);
			}
		}
		else
		{
			AddToStatsManagerRPC(text, text2);
		}
	}

	private void FinalHealCheck()
	{
		if (isLocal && (SemiFunc.RunIsLevel() || SemiFunc.RunIsTutorial()) && SemiFunc.PerSecond(5f, this) && RoundDirector.instance.allExtractionPointsCompleted && RoomVolumeCheck.inTruck && !finalHeal && (bool)TruckHealer.instance && TruckHealer.instance.currentState == TruckHealer.State.Open)
		{
			FinalHeal();
		}
	}

	private void FinalHeal()
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("FinalHealRPC", RpcTarget.All);
		}
		else
		{
			FinalHealRPC();
		}
	}

	[PunRPC]
	public void FinalHealRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.OwnerOnlyRPC(_info, photonView) && !finalHeal)
		{
			int healAmount = 50;
			if (SemiFunc.MoonLevel() == 1)
			{
				healAmount = 35;
			}
			else if (SemiFunc.MoonLevel() >= 2)
			{
				healAmount = 25;
			}
			if (isLocal)
			{
				playerHealth.EyeMaterialOverride(PlayerHealth.EyeOverrideState.Green, 2f, 1);
				playerHealth.Heal(healAmount);
			}
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				TruckScreenText.instance.MessageSendCustom("", playerName + " {arrowright}{truck}{check}\n {point}{shades}{pointright}<b><color=#00FF00>+" + healAmount + "</color></b>{heart}", 0);
			}
			if ((bool)TruckHealer.instance)
			{
				TruckHealer.instance.Heal(this);
			}
			truckReturn.Play(PlayerVisionTarget.VisionTransform.position);
			truckReturnGlobal.Play(PlayerVisionTarget.VisionTransform.position);
			playerAvatarVisuals.effectGetIntoTruck.gameObject.SetActive(value: true);
			finalHeal = true;
		}
	}

	[PunRPC]
	public void AddToStatsManagerRPC(string _playerName, string _steamID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.OwnerOnlyRPC(_info, photonView) || !string.IsNullOrEmpty(steamID))
		{
			return;
		}
		if (photonView.Owner != null && !GameManager.instance.localTest)
		{
			if (!string.IsNullOrEmpty(photonView.Owner.NickName))
			{
				_playerName = photonView.Owner.NickName;
			}
			if (!string.IsNullOrEmpty(photonView.Owner.UserId))
			{
				_steamID = photonView.Owner.UserId;
			}
		}
		AddToStatsManagerForced(_playerName, _steamID);
	}

	public void AddToStatsManagerForced(string _playerName, string _steamID)
	{
		playerName = _playerName;
		steamID = _steamID;
		if ((bool)worldSpaceUIPlayerName)
		{
			worldSpaceUIPlayerName.text.text = playerName;
		}
		if (!SemiFunc.IsMultiplayer() || photonView.IsMine)
		{
			PlayerController.instance.PlayerSetName(playerName, steamID);
		}
		if ((bool)StatsManager.instance)
		{
			StatsManager.instance.PlayerAdd(steamID, playerName);
		}
	}

	[PunRPC]
	public void UpdateMyPlayerVoiceChat(int photonViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		photonView = GetComponent<PhotonView>();
		if (!SemiFunc.OwnerOnlyRPC(_info, photonView) || photonViewID <= 0)
		{
			return;
		}
		if (SemiFunc.IsMultiplayer())
		{
			if (_info.Sender == null || _info.Sender.ActorNumber <= 0)
			{
				return;
			}
			voiceChatOwnerActorNumber = _info.Sender.ActorNumber;
		}
		voiceChatPhotonViewID = photonViewID;
		VoiceChatFetch();
	}

	private void VoiceChatFetch()
	{
		if (voiceChatFetched || voiceChatPhotonViewID <= 0)
		{
			return;
		}
		if (SemiFunc.IsMultiplayer() && (voiceChatOwnerActorNumber <= 0 || !this.photonView || this.photonView.Owner == null || this.photonView.OwnerActorNr != voiceChatOwnerActorNumber))
		{
			voiceChatPhotonViewID = -1;
			voiceChatOwnerActorNumber = -1;
			return;
		}
		PhotonView photonView = PhotonView.Find(voiceChatPhotonViewID);
		if (!photonView)
		{
			return;
		}
		if (SemiFunc.IsMultiplayer() && (photonView.Owner == null || photonView.OwnerActorNr != voiceChatOwnerActorNumber))
		{
			voiceChatPhotonViewID = -1;
			voiceChatOwnerActorNumber = -1;
			return;
		}
		PlayerVoiceChat component = photonView.GetComponent<PlayerVoiceChat>();
		if ((bool)component)
		{
			voiceChat = component;
			voiceChat.playerAvatar = this;
			if (voiceChat.TTSinstantiated)
			{
				voiceChat.ttsVoice.PlayerAvatarBind(this);
			}
			if (!SemiFunc.MenuLevel())
			{
				voiceChat.ToggleMixer(_lobby: false);
			}
			voiceChatFetched = true;
		}
	}

	[PunRPC]
	public void ResetPhysPusher(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && SemiFunc.OwnerOnlyRPC(_info, photonView) && (bool)playerPhysPusher)
		{
			playerPhysPusher.Reset = true;
		}
	}

	public void SetDisabled()
	{
		if (GameManager.Multiplayer())
		{
			if (photonView.IsMine)
			{
				photonView.RPC("SetDisabledRPC", RpcTarget.All);
				PlayerVoiceChat.instance.OverridePitchCancel();
			}
		}
		else
		{
			SetDisabledRPC();
		}
	}

	[PunRPC]
	public void SetDisabledRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.OwnerOnlyRPC(_info, photonView))
		{
			isDisabled = true;
		}
	}

	public void UpdateState(bool isCrouching, bool isSprinting, bool isCrawling, bool isSliding, bool isMoving)
	{
		SetState(isCrouching, isSprinting, isCrawling, isSliding, isMoving);
	}

	private void FixedUpdate()
	{
		OverridePupilSizeTick();
		OverrideTTSPositionTick();
		OverrideAnimationSpeedTick();
		if (SemiFunc.IsMultiplayer() && isLocal)
		{
			playerPingTimer -= Time.deltaTime;
			if (playerPingTimer <= 0f)
			{
				playerPing = PhotonNetwork.GetPing();
				playerPingTimer = 6f;
			}
		}
		if (!LevelGenerator.Instance.Generated)
		{
			if (!spawned)
			{
				return;
			}
			clientPosition = spawnPosition;
			clientPositionCurrent = spawnPosition;
			clientRotation = spawnRotation;
			clientRotationCurrent = spawnRotation;
			base.transform.position = spawnPosition;
			base.transform.rotation = spawnRotation;
			rb.MovePosition(base.transform.position);
			rb.MoveRotation(base.transform.rotation);
			if (PlayerController.instance.playerAvatarScript == this)
			{
				PlayerController.instance.transform.position = spawnPosition;
				PlayerController.instance.transform.rotation = spawnRotation;
			}
			if (!spawnImpulse)
			{
				return;
			}
			if (spawnFrames <= 0)
			{
				if (!LevelGenerator.Instance.LocalSetupReady)
				{
					return;
				}
				if (GameManager.Multiplayer())
				{
					if (photonView.IsMine)
					{
						LevelGenerator.Instance.PhotonView.RPC("PlayerSpawnedRPC", RpcTarget.MasterClient);
					}
				}
				else
				{
					LevelGenerator.Instance.playerSpawned++;
				}
				spawnImpulse = false;
			}
			else
			{
				spawnFrames--;
			}
			return;
		}
		if (spawnDoneImpulse)
		{
			if (PlayerController.instance.playerAvatarScript == this)
			{
				if (!spawnDebug && (bool)TruckScreenText.instance && !SemiFunc.MenuLevel())
				{
					Vector3 position = TruckScreenText.instance.transform.position;
					Quaternion rotation = Quaternion.LookRotation(position - base.transform.position);
					CameraAim.Instance.SetPlayerAim(rotation, _setRotation: true);
					CameraAim.Instance.AimTargetSet(position, 0.3f, 4f, base.gameObject, 0);
				}
				else
				{
					CameraAim.Instance.SetPlayerAim(spawnRotation, _setRotation: true);
				}
				if (SemiFunc.MenuLevel())
				{
					PlayerController.instance.rb.isKinematic = false;
				}
			}
			rb.isKinematic = false;
			spawnDoneImpulse = false;
		}
		if (photonView.IsMine || !SemiFunc.IsMultiplayer())
		{
			rbVelocity = PlayerController.instance.VelocityRelative;
			rbVelocityRaw = PlayerController.instance.rb.linearVelocity;
			rb.MovePosition(base.transform.position);
			rb.MoveRotation(base.transform.rotation);
		}
		else
		{
			rb.MovePosition(clientPositionCurrent);
			rb.MoveRotation(clientRotationCurrent);
		}
	}

	private void LateUpdate()
	{
		OverrideTumbleWingsTick();
		OverridePupilSizeNetworkSync();
	}

	private void Update()
	{
		if (!LevelGenerator.Instance.Generated)
		{
			return;
		}
		CrouchRestUpgrade();
		FinalHealCheck();
		OverrideAnimationSpeedLogic();
		OverridePupilSizeLogic();
		if (GameManager.Multiplayer())
		{
			VoiceChatFetch();
			if (GameDirector.instance.currentState >= GameDirector.gameState.Main)
			{
				if (voiceChatFetched)
				{
					if (!isDisabled)
					{
						Vector3 vector = PlayerVisionTarget.VisionTransform.transform.position;
						if (voiceChat.overridePositionTimer > 0f)
						{
							vector = voiceChat.overridePosition;
						}
						voiceChat.transform.position = Vector3.Lerp(voiceChat.transform.position, vector, 30f * Time.deltaTime);
					}
				}
				else if (this.photonView.IsMine && (bool)PlayerVoiceChat.instance && !voiceChatLinkRPCSent)
				{
					PhotonView photonView = PlayerVoiceChat.instance.photonView;
					if ((bool)photonView && photonView.ViewID != 0)
					{
						this.photonView.RPC("UpdateMyPlayerVoiceChat", RpcTarget.AllBuffered, photonView.ViewID);
						voiceChatLinkRPCSent = true;
					}
				}
			}
		}
		if (this.photonView.IsMine || GameManager.instance.gameMode == 0)
		{
			if ((bool)playerTransform)
			{
				base.transform.position = playerTransform.position;
				base.transform.rotation = playerTransform.rotation;
			}
			InputDirectionRaw = PlayerController.instance.InputDirectionRaw;
			InputAnalogAmount = PlayerController.instance.InputAnalogAmount;
			ItemVehicle vehicleForPlayer = ItemVehicle.GetVehicleForPlayer(this);
			if ((bool)vehicleForPlayer)
			{
				InputDirectionRaw = vehicleForPlayer.GamepadInputDirectionGet(this, InputDirectionRaw);
			}
		}
		else
		{
			clientPositionCurrent = clientPosition;
			clientRotationCurrent = clientRotation;
		}
		if (deadSet)
		{
			if (isLocal && (bool)deadEnemyLookAtTransform)
			{
				CameraAim.Instance.AimTargetSet(deadEnemyLookAtTransform.position, 1f, 80f, deadEnemyLookAtTransform.gameObject, 0);
			}
			deadTimer -= Time.deltaTime;
			if (deadTimer <= 0f)
			{
				PlayerDeathDone();
			}
		}
		if ((bool)tumble)
		{
			isTumbling = tumble.isTumbling;
		}
		if (isTumbling)
		{
			playerCollider.enabled = false;
		}
		else
		{
			playerCollider.enabled = true;
		}
		LastNavMeshPositionTimer += Time.deltaTime;
		if (Physics.Raycast(base.transform.position + Vector3.up * 0.1f, Vector3.down, out var hitInfo, 2f, LayerMask.GetMask("Default", "NavmeshOnly", "PlayerOnlyCollision")) && NavMesh.SamplePosition(hitInfo.point, out var hit, 0.5f, -1))
		{
			LastNavmeshPosition = hit.position;
			LastNavMeshPositionTimer = 0f;
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && !SemiFunc.RunIsArena() && GameDirector.instance.currentState == GameDirector.gameState.Main)
		{
			if (base.transform.position.y < -100f && (bool)TruckSafetySpawnPoint.instance)
			{
				if (!tumble.isTumbling || tumble.physGrabObject.transform.position.y < -100f)
				{
					Vector3 position = TruckSafetySpawnPoint.instance.transform.position;
					if ((tumble.physGrabObject.transform.position - position).sqrMagnitude > 25f)
					{
						OutOfBoundsCameraTransition(position);
					}
					tumble.TumbleSet(_isTumbling: true, _playerInput: false, _reset: true);
					tumble.physGrabObject.Teleport(position, TruckSafetySpawnPoint.instance.transform.rotation);
					tumble.physGrabObject.rb.linearVelocity = Vector3.zero;
					tumble.physGrabObject.rb.angularVelocity = Vector3.zero;
				}
				FallDamageResetSet(2f);
			}
			FallDamageResetLogic();
		}
		if (enemyVisionFreezeTimer > 0f)
		{
			enemyVisionFreezeTimer -= Time.deltaTime;
		}
		if (investigateTimer > 0f)
		{
			investigateTimer -= Time.deltaTime;
		}
		if (isLocal)
		{
			bool flag = false;
			if (PlayerController.instance.CollisionController.fallDistance >= 8f)
			{
				float fallDistance = PlayerController.instance.CollisionController.fallDistance;
				float num = 5f;
				float num2 = 4f;
				if (fallDistance > num)
				{
					int damage = 5;
					if (fallDistance > num + num2 * 4f)
					{
						damage = 100;
					}
					else if (fallDistance > num + num2 * 3f)
					{
						damage = 50;
					}
					else if (fallDistance > num + num2 * 2f)
					{
						damage = 25;
					}
					else if (fallDistance > num + num2)
					{
						damage = 15;
					}
					tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
					if (SemiFunc.PerSecond(15f, this))
					{
						tumble.ImpactHurtSet(0.5f, damage);
					}
					flag = true;
				}
			}
			FallingSet(flag);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && falling)
		{
			tumble.TumbleOverrideTime(2f);
		}
	}

	private void OutOfBoundsCameraTransition(Vector3 _position)
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("OutOfBoundsCameraTransitionRPC", RpcTarget.All, _position);
		}
		else
		{
			OutOfBoundsCameraTransitionRPC(_position);
		}
	}

	[PunRPC]
	private void OutOfBoundsCameraTransitionRPC(Vector3 _position, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			SemiFunc.PlayerCameraAnyTransitionStart(this, base.gameObject, _position, 1f);
		}
	}

	public void SetState(bool crouching, bool sprinting, bool crawling, bool sliding, bool moving)
	{
		isCrouching = crouching;
		isSprinting = sprinting;
		isCrawling = crawling;
		isSliding = sliding;
		isMoving = moving;
	}

	private void OverrideAnimationSpeedActivate(bool active, float _speedMulti, float _in, float _out, float _time = 0.1f)
	{
		if (isLocal)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("OverrideAnimationSpeedActivateRPC", RpcTarget.All, active, _speedMulti, _in, _out, _time);
			}
			else
			{
				OverrideAnimationSpeedActivateRPC(active, _speedMulti, _in, _out, _time);
			}
		}
	}

	[PunRPC]
	public void OverrideAnimationSpeedActivateRPC(bool active, float _speedMulti, float _in, float _out, float _time = 0.1f, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.OwnerOnlyRPC(_info, photonView))
		{
			overrideAnimationSpeedActive = active;
			overrrideAnimationSpeedTimer = _time;
			overrrideAnimationSpeedTarget = _speedMulti;
			overrrideAnimationSpeedIn = _in;
			overrrideAnimationSpeedOut = _out;
			overrideAnimationSpeedTime = _time;
		}
	}

	public void OverrideAnimationSpeed(float _speedMulti, float _in, float _out, float _time = 0.1f)
	{
		float num = overrrideAnimationSpeedTarget;
		overrrideAnimationSpeedTimer = _time;
		overrrideAnimationSpeedTarget = _speedMulti;
		overrrideAnimationSpeedIn = _in;
		overrrideAnimationSpeedOut = _out;
		overrideAnimationSpeedTime = _time;
		if (SemiFunc.IsMultiplayer() && (!overrideAnimationSpeedActive || num != _speedMulti))
		{
			OverrideAnimationSpeedActivate(active: true, _speedMulti, _in, _out, _time);
		}
	}

	private void OverrideAnimationSpeedTick()
	{
		if (overrrideAnimationSpeedTimer > 0f)
		{
			overrrideAnimationSpeedTimer -= Time.fixedDeltaTime;
			if (overrrideAnimationSpeedTimer <= 0f && SemiFunc.IsMultiplayer() && overrideAnimationSpeedActive)
			{
				OverrideAnimationSpeedActivate(active: false, overrrideAnimationSpeedTarget, overrrideAnimationSpeedIn, overrrideAnimationSpeedOut, overrideAnimationSpeedTime);
			}
		}
	}

	private void OverrideAnimationSpeedLogic()
	{
		if ((bool)playerAvatarVisuals && (!(overrrideAnimationSpeedTimer <= 0f) || playerAvatarVisuals.animationSpeedMultiplier != 1f))
		{
			if (!isLocal && overrideAnimationSpeedActive)
			{
				OverrideAnimationSpeed(overrrideAnimationSpeedTarget, overrrideAnimationSpeedIn, overrrideAnimationSpeedOut, overrideAnimationSpeedTime);
			}
			if (overrrideAnimationSpeedTimer > 0f)
			{
				overrideAnimationSpeedLerp = Mathf.Lerp(overrideAnimationSpeedLerp, 1f, Time.deltaTime * overrrideAnimationSpeedIn);
			}
			else
			{
				overrideAnimationSpeedLerp = Mathf.Lerp(overrideAnimationSpeedLerp, 0f, Time.deltaTime * overrrideAnimationSpeedOut);
			}
			playerAvatarVisuals.animationSpeedMultiplier = Mathf.Lerp(1f, overrrideAnimationSpeedTarget, overrideAnimationSpeedLerp);
			if (Mathf.Abs(playerAvatarVisuals.animationSpeedMultiplier - 1f) < 0.02f)
			{
				playerAvatarVisuals.animationSpeedMultiplier = 1f;
			}
		}
	}

	private void OverridePupilSizeActivate(bool active, float _multiplier, int _prio, float springSpeedIn, float dampIn, float springSpeedOut, float dampOut, float _time = 0.1f)
	{
		if (isLocal)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("OverridePupilSizeActivateRPC", RpcTarget.All, active, _multiplier, _prio, springSpeedIn, dampIn, springSpeedOut, dampOut, _time);
			}
			else
			{
				OverridePupilSizeActivateRPC(active, _multiplier, _prio, springSpeedIn, dampIn, springSpeedOut, dampOut, _time);
			}
		}
	}

	[PunRPC]
	public void OverridePupilSizeActivateRPC(bool active, float _multiplier, int _prio, float springSpeedIn, float dampIn, float springSpeedOut, float dampOut, float _time = 0.1f, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterAndOwnerOnlyRPC(_info, photonView))
		{
			overridePupilSizeActive = active;
			overridePupilSizeMultiplier = _multiplier;
			overridePupilSizeMultiplierTarget = _multiplier;
			overridePupilSizePrio = _prio;
			overridePupilSpringSpeedIn = springSpeedIn;
			overridePupilSpringDampIn = dampIn;
			overridePupilSpringSpeedOut = springSpeedOut;
			overridePupilSpringDampOut = dampOut;
			overridePupilSizeTime = _time;
		}
	}

	public void OverridePupilSize(float _multiplier, int _prio, float springSpeedIn, float springDampIn, float springSpeedOut, float springDampOut, float _time = 0.1f)
	{
		if (!(overridePupilSizeTimer > 0f) || _prio >= overridePupilSizePrio)
		{
			overridePupilSizeMultiplier = _multiplier;
			overridePupilSizeMultiplierTarget = _multiplier;
			overridePupilSizePrio = _prio;
			overridePupilSpringSpeedIn = springSpeedIn;
			overridePupilSpringDampIn = springDampIn;
			overridePupilSpringSpeedOut = springSpeedOut;
			overridePupilSpringDampOut = springDampOut;
			overridePupilSizeTime = _time;
			overridePupilSizeTimer = _time;
		}
	}

	public void OverrideTTSPosition(float _time = 0.1f)
	{
		overrideTTSPositionTimer = _time;
	}

	private void OverrideTTSPositionTick()
	{
		if (overrideTTSPositionTimer > 0f)
		{
			overrideTTSPositionTimer -= Time.fixedDeltaTime;
		}
	}

	private void OverridePupilSizeTick()
	{
		if (overridePupilSizeTimer > 0f)
		{
			overridePupilSizeTimer -= Time.fixedDeltaTime;
		}
	}

	private void OverridePupilSizeNetworkSync()
	{
		if (isLocal && SemiFunc.IsMultiplayer())
		{
			bool flag = overridePupilSizeTimer > 0f;
			Vector4 other = new Vector4(overridePupilSpringSpeedIn, overridePupilSpringDampIn, overridePupilSpringSpeedOut, overridePupilSpringDampOut);
			if (flag != overridePupilSizeActive || (flag && (overridePupilNetworkMultiplier != overridePupilSizeMultiplierTarget || overridePupilNetworkPriority != overridePupilSizePrio || !overridePupilNetworkSprings.Equals(other) || overridePupilNetworkTime != overridePupilSizeTime)))
			{
				overridePupilNetworkMultiplier = overridePupilSizeMultiplierTarget;
				overridePupilNetworkPriority = overridePupilSizePrio;
				overridePupilNetworkSprings = other;
				overridePupilNetworkTime = overridePupilSizeTime;
				OverridePupilSizeActivate(flag, overridePupilSizeMultiplierTarget, overridePupilSizePrio, overridePupilSpringSpeedIn, overridePupilSpringDampIn, overridePupilSpringSpeedOut, overridePupilSpringDampOut, overridePupilSizeTime);
			}
		}
	}

	private void OverridePupilSizeLogic()
	{
		if ((bool)playerAvatarVisuals)
		{
			if (!isLocal && overridePupilSizeActive)
			{
				OverridePupilSize(overridePupilSizeMultiplierTarget, overridePupilSizePrio, overridePupilSpringSpeedIn, overridePupilSpringDampIn, overridePupilSpringSpeedOut, overridePupilSpringDampOut, overridePupilSizeTime);
			}
			if (overridePupilSizeTimer > 0f)
			{
				overridePupilSizeSpring.speed = overridePupilSpringSpeedIn;
				overridePupilSizeSpring.damping = overridePupilSpringDampIn;
				playerAvatarVisuals.playerEyes.pupilSizeMultiplier = SemiFunc.SpringFloatGet(overridePupilSizeSpring, overridePupilSizeMultiplierTarget);
			}
			else
			{
				overridePupilSizeSpring.speed = overridePupilSpringSpeedOut;
				overridePupilSizeSpring.damping = overridePupilSpringDampOut;
				playerAvatarVisuals.playerEyes.pupilSizeMultiplier = SemiFunc.SpringFloatGet(overridePupilSizeSpring, 1f);
			}
		}
	}

	public void OverrideDisableEnemyInvestigate(float _time = 1f)
	{
		investigateTimer = _time;
	}

	public void SetSpectate()
	{
		Object.Instantiate(spectateCamera).GetComponent<SpectateCamera>().SetDeath(spectatePoint);
		spectating = true;
	}

	public void SoundsSetup()
	{
		SoundSetup(jumpSound);
		SoundSetup(extraJumpSound);
		SoundSetup(landSound);
		SoundSetup(slideSound);
		SoundSetup(standToCrouchSound);
		SoundSetup(crouchToStandSound);
		SoundSetup(crouchToCrawlSound);
		SoundSetup(crawlToCrouchSound);
		SoundSetup(tumbleStartSound);
		SoundSetup(tumbleStopSound);
		SoundSetup(tumbleBreakFreeSound);
	}

	public void SoundSetup(Sound _sound)
	{
		_sound.StoreDefault();
		if ((!SemiFunc.IsMultiplayer() || photonView.IsMine) && playerAvatarVisuals.showSelfOverrideTimer <= 0f)
		{
			_sound.Volume = _sound.VolumeDefault;
			_sound.VolumeRandom = _sound.VolumeRandomDefault;
			_sound.SpatialBlend = 0f;
		}
		else
		{
			_sound.Volume = _sound.VolumeDefault * 0.5f;
			_sound.VolumeRandom = _sound.VolumeRandomDefault * 0.5f;
			_sound.SpatialBlend = 1f;
		}
	}

	public void EnemyVisionFreezeTimerSet(float _time)
	{
		enemyVisionFreezeTimer = _time;
	}

	private void FallingSet(bool _falling)
	{
		if (falling != _falling)
		{
			falling = _falling;
			if (!GameManager.Multiplayer())
			{
				FallingSetRPC(falling);
				return;
			}
			photonView.RPC("FallingSetRPC", RpcTarget.MasterClient, falling);
		}
	}

	[PunRPC]
	private void FallingSetRPC(bool _falling, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.OwnerOnlyRPC(_info, photonView))
		{
			falling = _falling;
		}
	}

	public void FlashlightFlicker(float _multiplier)
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("FlashlightFlickerRPC", RpcTarget.All, _multiplier);
		}
		else
		{
			FlashlightFlickerRPC(_multiplier);
		}
	}

	[PunRPC]
	public void FlashlightFlickerRPC(float _multiplier, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			flashlightController.FlickerSet(_multiplier);
		}
	}

	public void Slide()
	{
		slideSound.Play(base.transform.position);
		if (!GameManager.Multiplayer())
		{
			Materials.Instance.Slide(base.transform.position, MaterialTrigger, 0f, isPlayer: true);
			return;
		}
		Materials.Instance.Slide(base.transform.position, MaterialTrigger, 0f, isPlayer: true);
		photonView.RPC("SlideRPC", RpcTarget.Others);
	}

	[PunRPC]
	private void SlideRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.OwnerOnlyRPC(_info, photonView))
		{
			slideSound.Play(base.transform.position);
			Materials.Instance.Slide(base.transform.position, MaterialTrigger, 1f, isPlayer: false);
		}
	}

	public void Jump(bool _powerupEffect)
	{
		if (GameManager.instance.gameMode == 0)
		{
			JumpRPC(_powerupEffect);
			return;
		}
		photonView.RPC("JumpRPC", RpcTarget.All, _powerupEffect);
	}

	[PunRPC]
	private void JumpRPC(bool _powerupEffect, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.OwnerOnlyRPC(_info, photonView))
		{
			playerAvatarVisuals.JumpImpulse();
			jumpSound.Play(base.transform.position);
			Materials.HostType hostType = Materials.HostType.LocalPlayer;
			if (!isLocal || playerAvatarVisuals.showSelfOverrideTimer > 0f)
			{
				hostType = Materials.HostType.OtherPlayer;
			}
			Materials.Instance.Impulse(base.transform.position, Vector3.down, Materials.SoundType.Light, footstep: true, footstepParticles: false, MaterialTrigger, hostType);
			if (_powerupEffect)
			{
				extraJumpSound.Play(base.transform.position);
				playerAvatarVisuals.PowerupJumpEffect();
			}
			playerCosmetics.CosmeticSpringJump();
		}
	}

	public void Land()
	{
		if (GameManager.instance.gameMode == 0)
		{
			LandRPC();
		}
		else
		{
			photonView.RPC("LandRPC", RpcTarget.All);
		}
	}

	[PunRPC]
	private void LandRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.OwnerOnlyRPC(_info, photonView))
		{
			return;
		}
		if (Physics.Raycast(base.transform.position + Vector3.up * 0.1f, Vector3.down, out var hitInfo, 0.25f, SemiFunc.LayerMaskGetPhysGrabObject()))
		{
			PhysGrabObject component = hitInfo.transform.GetComponent<PhysGrabObject>();
			if ((bool)component)
			{
				component.mediumBreakImpulse = true;
				return;
			}
		}
		if (investigateTimer <= 0f)
		{
			EnemyDirector.instance.SetInvestigate(base.transform.position + Vector3.up * 0.2f, 10f);
		}
		Materials.HostType hostType = Materials.HostType.LocalPlayer;
		if (!isLocal || playerAvatarVisuals.showSelfOverrideTimer > 0f)
		{
			hostType = Materials.HostType.OtherPlayer;
		}
		landSound.Play(base.transform.position);
		Materials.Instance.Impulse(base.transform.position, Vector3.down, Materials.SoundType.Heavy, footstep: true, footstepParticles: false, MaterialTrigger, hostType);
		Vector3 position = PlayerVisionTarget.VisionTransform.position;
		if (isLocal)
		{
			position = localCamera.GetOverrideTransform().position;
		}
		SemiFunc.PlayerEyesOverrideSoft(position, 2f, base.gameObject, 5f);
		playerCosmetics.CosmeticSpringLand();
	}

	private float GetPitchMulti()
	{
		return Mathf.Clamp(playerAvatarVisuals.animationSpeedMultiplier, 0.5f, 1.5f);
	}

	public void Footstep(Materials.SoundType soundType, Vector3 _position = default(Vector3))
	{
		if ((bool)RecordingDirector.instance)
		{
			return;
		}
		if (_position == default(Vector3))
		{
			_position = base.transform.position;
		}
		Materials.HostType hostType = Materials.HostType.LocalPlayer;
		if (!isLocal || playerAvatarVisuals.showSelfOverrideTimer > 0f)
		{
			hostType = Materials.HostType.OtherPlayer;
		}
		Materials.Instance.Impulse(_position, Vector3.down, soundType, footstep: true, footstepParticles: true, MaterialTrigger, hostType);
		if (SemiFunc.IsMasterClientOrSingleplayer() && investigateTimer <= 0f)
		{
			switch (soundType)
			{
			case Materials.SoundType.Heavy:
				EnemyDirector.instance.SetInvestigate(_position + Vector3.up * 0.2f, 5f);
				break;
			case Materials.SoundType.Medium:
				EnemyDirector.instance.SetInvestigate(_position + Vector3.up * 0.2f, 1f);
				break;
			}
		}
	}

	public void StandToCrouch()
	{
		if (!isSprinting)
		{
			standToCrouchSound.Play(base.transform.position).pitch *= playerAvatarVisuals.animationSpeedMultiplier;
			playerCosmetics.CosmeticSpringStandToCrouch();
		}
	}

	public void CrouchToStand()
	{
		AudioSource audioSource = crouchToStandSound.Play(base.transform.position);
		float pitchMulti = GetPitchMulti();
		audioSource.pitch *= pitchMulti;
		playerCosmetics.CosmeticSpringCrouchToStand();
	}

	public void CrouchToCrawl()
	{
		if (!isSliding && !isSprinting)
		{
			AudioSource audioSource = crouchToCrawlSound.Play(base.transform.position);
			float pitchMulti = GetPitchMulti();
			audioSource.pitch *= pitchMulti;
			playerCosmetics.CosmeticSpringCrouchToCrawl();
		}
	}

	public void CrawlToCrouch()
	{
		if (!isSliding && !isSprinting)
		{
			AudioSource audioSource = crawlToCrouchSound.Play(base.transform.position);
			float pitchMulti = GetPitchMulti();
			audioSource.pitch *= pitchMulti;
			playerCosmetics.CosmeticSpringCrawlToCrouch();
		}
	}

	public void TumbleStart()
	{
		AudioSource audioSource = tumbleStartSound.Play(base.transform.position);
		float pitchMulti = GetPitchMulti();
		audioSource.pitch *= pitchMulti;
		playerCosmetics.TumbleStart();
	}

	public void TumbleStop()
	{
		AudioSource audioSource = tumbleStopSound.Play(base.transform.position);
		float pitchMulti = GetPitchMulti();
		audioSource.pitch *= pitchMulti;
		playerCosmetics.TumbleStop();
	}

	public void TumbleBreakFree()
	{
		tumbleBreakFreeSound.Play(base.transform.position).pitch *= GetPitchMulti();
		playerAvatarVisuals.TumbleBreakFreeEffect();
	}

	public void PlayerGlitchShort()
	{
		if (GameManager.instance.gameMode == 0)
		{
			CameraGlitch.Instance.PlayShort();
		}
		else
		{
			photonView.RPC("PlayerGlitchShortRPC", RpcTarget.All);
		}
	}

	[PunRPC]
	private void PlayerGlitchShortRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.OwnerOnlyRPC(_info, photonView) && photonView.IsMine)
		{
			CameraGlitch.Instance.PlayShort();
		}
	}

	public void Spawn(Vector3 position, Quaternion rotation, bool _debug = false)
	{
		if (GameManager.instance.gameMode == 0)
		{
			SpawnRPC(position, rotation, _debug);
			return;
		}
		photonView.RPC("SpawnRPC", RpcTarget.All, position, rotation, _debug);
	}

	[PunRPC]
	private void SpawnRPC(Vector3 position, Quaternion rotation, bool _debug, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			if (!photonView)
			{
				photonView = GetComponent<PhotonView>();
			}
			if (!rb)
			{
				rb = GetComponent<Rigidbody>();
			}
			if (!GameManager.Multiplayer() || photonView.IsMine)
			{
				PlayerController.instance.transform.position = position;
				PlayerController.instance.transform.rotation = rotation;
			}
			rb.position = position;
			rb.rotation = rotation;
			base.transform.position = position;
			base.transform.rotation = rotation;
			clientPosition = position;
			clientPositionCurrent = position;
			clientRotation = rotation;
			clientRotationCurrent = rotation;
			spawnPosition = position;
			spawnRotation = rotation;
			spawnDebug = _debug;
			playerAvatarVisuals.visualPosition = position;
			spawned = true;
		}
	}

	public void PlayerDeath(int enemyIndex)
	{
		if (!deadSet)
		{
			if (GameManager.instance.gameMode == 0)
			{
				PlayerDeathRPC(enemyIndex);
				return;
			}
			photonView.RPC("PlayerDeathRPC", RpcTarget.All, enemyIndex);
		}
	}

	[PunRPC]
	public void PlayerDeathRPC(int enemyIndex, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterAndOwnerOnlyRPC(_info, photonView))
		{
			return;
		}
		ProgressionManager.instance.BonusNoDeathsFailed();
		if (isLocal)
		{
			ProgressionManager.instance.penaltyDeath += 0.05f;
			ProgressionManager.instance.penaltyDeath = Mathf.Clamp(ProgressionManager.instance.penaltyDeath, 0f, 0.5f);
		}
		playerHealth.Death();
		deadSet = true;
		PlayerVoiceChat.VoiceTargetPlayersInvalidate();
		if (!isLocal)
		{
			deathBuildupSound.Play(base.transform.position);
		}
		if (!isLocal)
		{
			return;
		}
		deadEnemyLookAtTransform = null;
		Enemy enemy = SemiFunc.EnemyGetFromIndex(enemyIndex);
		if ((bool)enemy)
		{
			if ((bool)enemy.KillLookAtTransform)
			{
				deadEnemyLookAtTransform = enemy.KillLookAtTransform;
			}
			else
			{
				Debug.LogError("Enemy has no kill look at transform..." + enemy.name);
			}
		}
		physGrabber.ReleaseObject(-1);
		if ((bool)playerTransform)
		{
			playerTransform.parent.gameObject.SetActive(value: false);
		}
		CameraGlitch.Instance.PlayLongHurt(hurtByHeal: false);
		GameDirector.instance.DeathStart();
	}

	private void PlayerDeathDone()
	{
		if (voiceChatFetched)
		{
			voiceChat.OverrideMute(1f);
			voiceChat.ToggleMixer(_lobby: true);
		}
		if (SemiFunc.RunIsTutorial())
		{
			TutorialDirector.instance.deadPlayer = true;
		}
		if (isDisabled)
		{
			return;
		}
		isDisabled = true;
		Object.Instantiate(deathSpot, base.transform.position, Quaternion.identity);
		if (GameManager.Multiplayer())
		{
			if (!isLocal)
			{
				if ((bool)SpectateCamera.instance)
				{
					SpectateCamera.instance.UpdatePlayer(this);
				}
			}
			else
			{
				physGrabber.ReleaseObject(-1);
				if (Inventory.instance?.physGrabber?.photonView.ViewID == physGrabber.photonView.ViewID)
				{
					Inventory.instance.ForceUnequip();
				}
			}
		}
		else
		{
			physGrabber.ReleaseObject(-1);
			Inventory.instance.ForceUnequip();
		}
		deathSound.Play(base.transform.position);
		if ((bool)playerDeathHead)
		{
			playerDeathHead.Trigger();
		}
		playerDeathEffects.Trigger();
		base.gameObject.SetActive(value: false);
	}

	public void OutroStart()
	{
		if (GameManager.instance.gameMode == 0)
		{
			OutroStartRPC();
		}
		else
		{
			photonView.RPC("OutroStartRPC", RpcTarget.All);
		}
	}

	[PunRPC]
	public void OutroStartRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && isLocal)
		{
			GameDirector.instance.OutroStart();
		}
	}

	public void OutroDone()
	{
		if (quitApplication)
		{
			Application.Quit();
		}
		else if (NetworkManager.instance.leavePhotonRoom)
		{
			NetworkManager.instance.LeavePhotonRoom();
		}
		else if (GameManager.instance.gameMode == 0)
		{
			OutroDoneRPC();
		}
		else
		{
			photonView.RPC("OutroDoneRPC", RpcTarget.All);
		}
	}

	[PunRPC]
	public void OutroDoneRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.OwnerOnlyRPC(_info, photonView))
		{
			outroDone = true;
		}
	}

	public void ForceImpulse(Vector3 _force)
	{
		if (!GameManager.Multiplayer())
		{
			ForceImpulseRPC(_force);
			return;
		}
		photonView.RPC("ForceImpulseRPC", RpcTarget.All, _force);
	}

	[PunRPC]
	private void ForceImpulseRPC(Vector3 _force, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterAndOwnerOnlyRPC(_info, photonView) && (!GameManager.Multiplayer() || photonView.IsMine))
		{
			PlayerController.instance.ForceImpulse(_force);
		}
	}

	private void CameraCullingTransitionRevisionAdvance()
	{
		cameraCullingTransitionRevision++;
		if (cameraCullingTransitionRevision == 0)
		{
			cameraCullingTransitionRevision = 1;
		}
	}

	public void Revive(bool _revivedByTruck = false)
	{
		if (GameManager.instance.gameMode == 0)
		{
			ReviveRPC(_revivedByTruck);
			return;
		}
		photonView.RPC("ReviveRPC", RpcTarget.All, _revivedByTruck);
	}

	[PunRPC]
	public void ReviveRPC(bool _revivedByTruck, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		CameraCullingTransitionRevisionAdvance();
		if (!playerDeathHead)
		{
			Debug.LogError("Tried to revive without death head...");
			return;
		}
		playerHealth.InvincibleSet(1f);
		OverrideDisableEnemyInvestigate();
		if ((bool)voiceChat)
		{
			voiceChat.OverrideDisableEnemyInvestigate();
		}
		TutorialDirector.instance.playerRevived = true;
		if (_revivedByTruck && (bool)TruckHealer.instance)
		{
			TruckHealer.instance.Heal(this);
		}
		Vector3 position = playerDeathHead.physGrabObject.centerPoint - Vector3.up * 0.25f;
		Vector3 eulerAngles = playerDeathHead.physGrabObject.transform.eulerAngles;
		if (SemiFunc.RunIsTutorial())
		{
			position = Vector3.zero + Vector3.up * 2f - Vector3.right * 5f;
			playerDeathHead.transform.position = position;
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			tumble.physGrabObject.Teleport(position, base.transform.rotation);
		}
		base.transform.position = position;
		clientPositionCurrent = base.transform.position;
		clientPosition = base.transform.position;
		SemiFunc.PlayerCameraAnyTransitionStart(this, base.gameObject, position, 3f, photonView ? photonView.ViewID : 0, cameraCullingTransitionRevision);
		clientPhysRiding = false;
		base.gameObject.SetActive(value: true);
		playerAvatarVisuals.gameObject.SetActive(value: true);
		playerAvatarVisuals.transform.position = base.transform.position;
		playerAvatarVisuals.visualPosition = base.transform.position;
		playerAvatarVisuals.Revive();
		isDisabled = false;
		playerDeathHead.Reset();
		playerDeathEffects.Reset();
		playerReviveEffects.Trigger();
		deadSet = false;
		deadTimer = deadTime;
		if ((bool)voiceChat)
		{
			voiceChat.ToggleMixer(_lobby: false);
		}
		else if (isLocal && (bool)AudioManager.instance)
		{
			AudioManager.instance.SetSoundSnapshot(AudioManager.SoundSnapshot.On, 0.5f);
		}
		playerAvatarCollision.SetCrouch();
		playerHealth.SetMaterialGreen();
		if (isLocal)
		{
			playerHealth.HealOther(1, effect: true);
			playerTransform.position = base.transform.position;
			playerTransform.parent.gameObject.SetActive(value: true);
			if (!SpectateCamera.instance || !SpectateCamera.instance.CheckState(SpectateCamera.State.Head))
			{
				CameraAim.Instance.SetPlayerAim(Quaternion.Euler(0f, eulerAngles.y, 0f), _setRotation: true);
			}
			CameraPosition.instance.transform.position = position;
			CameraAim.Instance.OverrideNoSmooth(0.25f);
			GameDirector.instance.Revive();
			if ((bool)SpectateCamera.instance)
			{
				SpectateCamera.instance.StopSpectate();
			}
			PlayerController.instance.Revive(eulerAngles);
			if ((bool)localCamera)
			{
				localCamera.CameraCullingTransitionReady(photonView ? photonView.ViewID : 0, cameraCullingTransitionRevision);
			}
			CameraGlitch.Instance.PlayLongHeal();
		}
		else if (!_revivedByTruck && SemiFunc.RunIsLevel())
		{
			PlayerAvatar playerAvatarScript = PlayerController.instance.playerAvatarScript;
			if (!playerAvatarScript.isDisabled && Vector3.Distance(playerAvatarScript.transform.position, base.transform.position) < 10f && playerAvatarScript.playerHealth.health >= 50 && !TutorialDirector.instance.playerHealed && TutorialDirector.instance.TutorialSettingCheck(DataDirector.Setting.TutorialHealing, 1))
			{
				TutorialDirector.instance.ActivateTip("Healing", 0.5f, _interrupt: false);
			}
		}
		RoomVolumeCheck.CheckSet();
	}

	private void FallDamageResetLogic()
	{
		if (fallDamageResetTimer > 0f)
		{
			fallDamageResetTimer -= Time.deltaTime;
			fallDamageResetState = true;
		}
		else
		{
			fallDamageResetState = false;
		}
		if (fallDamageResetState != fallDamageResetStatePrevious)
		{
			fallDamageResetStatePrevious = fallDamageResetState;
			if (!GameManager.Multiplayer())
			{
				FallDamageResetUpdateRPC(fallDamageResetState);
				return;
			}
			photonView.RPC("FallDamageResetUpdateRPC", RpcTarget.All, fallDamageResetState);
		}
	}

	public void FallDamageResetSet(float _time)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			fallDamageResetTimer = _time;
		}
	}

	[PunRPC]
	private void FallDamageResetUpdateRPC(bool _state, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			fallDamageResetState = _state;
			if (isLocal && fallDamageResetState && (bool)tumble)
			{
				tumble.impactHurtTimer = 0f;
				tumble.impactHurtDamage = 0;
			}
		}
	}

	private void ChatMessageSpeak(string _message, bool crouching, string _localeCode)
	{
		if ((bool)voiceChat && (bool)voiceChat.ttsVoice)
		{
			voiceChat.ttsVoice.TTSSpeakNow(_message, crouching, _localeCode);
		}
	}

	public void ChatMessageSend(string _message, string localeCode = null)
	{
		if (string.IsNullOrEmpty(localeCode) && _message.StartsWith('/') && (bool)DebugCommandHandler.instance && DebugCommandHandler.instance.Execute(_message.TrimStart('/')))
		{
			return;
		}
		bool flag = isCrouching;
		string text = localeCode;
		if (string.IsNullOrEmpty(localeCode))
		{
			string localeCode2 = "en-US";
			if ((bool)LocalizationManager.instance)
			{
				localeCode2 = LocalizationManager.instance.TTSLocaleGetCode();
			}
			text = TTSPronunciation.ResolveLocale(ref _message, localeCode2);
		}
		if (string.IsNullOrWhiteSpace(_message))
		{
			return;
		}
		if (!SemiFunc.IsMultiplayer())
		{
			ChatMessageSpeak(_message, flag, text);
			return;
		}
		if (isDisabled)
		{
			flag = true;
		}
		photonView.RPC("ChatMessageSendRPC", RpcTarget.All, _message, flag, text);
	}

	[PunRPC]
	public void ChatMessageSendRPC(string _message, bool crouching, string _localeCode, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterAndOwnerOnlyRPC(_info, photonView) && GameDirector.instance.currentState == GameDirector.gameState.Main)
		{
			ChatMessageSpeak(_message, crouching, _localeCode);
		}
	}

	public void LoadingLevelAnimationCompleted()
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("LoadingLevelAnimationCompletedRPC", RpcTarget.All);
		}
		else
		{
			LoadingLevelAnimationCompletedRPC();
		}
	}

	[PunRPC]
	public void LoadingLevelAnimationCompletedRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.OwnerOnlyRPC(_info, photonView))
		{
			levelAnimationCompleted = true;
		}
	}

	public void HealedOther()
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("HealedOtherRPC", RpcTarget.All);
		}
	}

	[PunRPC]
	public void HealedOtherRPC()
	{
		if (isLocal)
		{
			TutorialDirector.instance.playerHealed = true;
		}
	}

	public void PlayerExpressionSet(int _expressionIndex, float _percent)
	{
		if (!SemiFunc.IsMultiplayer())
		{
			PlayerExpressionSetRPC(_expressionIndex, _percent);
			return;
		}
		photonView.RPC("PlayerExpressionSetRPC", RpcTarget.All, _expressionIndex, _percent);
	}

	public void PlayerExpressionReset()
	{
		if (!SemiFunc.IsMultiplayer())
		{
			PlayerExpressionResetRPC();
		}
		else
		{
			photonView.RPC("PlayerExpressionResetRPC", RpcTarget.All);
		}
	}

	[PunRPC]
	public void PlayerExpressionSetRPC(int _expressionIndex, float _percent, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.OwnerOnlyRPC(_info, photonView))
		{
			playerExpression.expressions[_expressionIndex].stopExpressing = false;
			playerExpressions[_expressionIndex] = _percent;
		}
	}

	[PunRPC]
	public void PlayerExpressionStopRPC(int _expressionIndex, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.OwnerOnlyRPC(_info, photonView))
		{
			playerExpressions[_expressionIndex] = 0f;
			playerExpression.expressions[_expressionIndex].stopExpressing = true;
		}
	}

	public void PlayerExpressionStop(int _expressionIndex)
	{
		if (!SemiFunc.IsMultiplayer())
		{
			PlayerExpressionStopRPC(_expressionIndex);
			return;
		}
		photonView.RPC("PlayerExpressionStopRPC", RpcTarget.All, _expressionIndex);
	}

	public void OverrideTumbleWings(bool pink = false, float time = 0.1f)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && base.isActiveAndEnabled && !isDisabled && !deadSet && (!upgradeTumbleWingsLogic || upgradeTumbleWingsLogic.isActiveAndEnabled))
		{
			if (pink)
			{
				upgradeTumbleWingsPinkTimer = Mathf.Max(upgradeTumbleWingsPinkTimer, time);
			}
			else
			{
				upgradeTumbleWingsVisualsTimer = Mathf.Max(upgradeTumbleWingsVisualsTimer, time);
			}
		}
	}

	private void OverrideTumbleWingsTick()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (isDisabled || deadSet || ((bool)upgradeTumbleWingsLogic && !upgradeTumbleWingsLogic.isActiveAndEnabled))
			{
				upgradeTumbleWingsVisualsTimer = 0f;
				upgradeTumbleWingsPinkTimer = 0f;
			}
			UpgradeTumbleWingsVisualsUpdate();
			upgradeTumbleWingsVisualsTimer = Mathf.Max(0f, upgradeTumbleWingsVisualsTimer - Time.deltaTime);
			upgradeTumbleWingsPinkTimer = Mathf.Max(0f, upgradeTumbleWingsPinkTimer - Time.deltaTime);
		}
	}

	private void UpgradeTumbleWingsVisualsUpdate()
	{
		bool flag = upgradeTumbleWingsPinkTimer > 0f;
		bool flag2 = flag || upgradeTumbleWingsVisualsTimer > 0f;
		if (upgradeTumbleWingsVisualsActive != flag2 || upgradeTumbleWingsVisualsPink != flag)
		{
			if (!SemiFunc.IsMultiplayer())
			{
				UpgradeTumbleWingsVisualsActiveRPC(flag2, flag);
				return;
			}
			photonView.RPC("UpgradeTumbleWingsVisualsActiveRPC", RpcTarget.All, flag2, flag);
		}
	}

	[PunRPC]
	private void UpgradeTumbleWingsVisualsActiveRPC(bool _visualsActive = true, bool _pink = false, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		bool flag = upgradeTumbleWingsVisualsActive;
		upgradeTumbleWingsVisualsActive = _visualsActive;
		upgradeTumbleWingsVisualsPink = _visualsActive & _pink;
		if (!upgradeTumbleWingsLogic)
		{
			return;
		}
		if (!_pink)
		{
			if (_visualsActive && !flag && !SemiFunc.IsMasterClientOrSingleplayer())
			{
				upgradeTumbleWingsLogic.tumbleWingTimer = 1f;
			}
			upgradeTumbleWingsLogic.WingsSetOriginalColors();
		}
		else if (_visualsActive)
		{
			upgradeTumbleWingsLogic.WingsSetPinkColors();
		}
	}

	[PunRPC]
	public void PlayerExpressionResetRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterAndOwnerOnlyRPC(_info, photonView))
		{
			playerExpressions.Clear();
		}
	}

	public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
	{
		if (stream.IsWriting)
		{
			if (!SemiFunc.MasterAndOwnerOnlyRPC(info, this.photonView))
			{
				return;
			}
			Vector3 position = PlayerController.instance.transform.position;
			bool physRiding = PlayerController.instance.CollisionGrounded.physRiding;
			float num = Vector3.Distance(flashlightLightAim.clientAimPointPrevious, flashlightLightAim.clientAimPoint);
			if (!networkFlashlightAimInitialized || num > 0.2f)
			{
				networkFlashlightAimPosition = flashlightLightAim.clientAimPoint;
				networkFlashlightAimInitialized = true;
				flashlightLightAim.clientAimPointPrevious = flashlightLightAim.clientAimPoint;
			}
			byte b2 = 0;
			if (isCrouching)
			{
				b2 |= 1;
			}
			if (isSprinting)
			{
				b2 |= 2;
			}
			if (isCrawling)
			{
				b2 |= 4;
			}
			if (isSliding)
			{
				b2 |= 8;
			}
			if (isMoving)
			{
				b2 |= 0x10;
			}
			if (isGrounded)
			{
				b2 |= 0x20;
			}
			if (rotationDisabled)
			{
				b2 |= 0x40;
			}
			if (rotationOverrideActive)
			{
				b2 |= 0x80;
			}
			bool flag = SemiNetPackedStream.PositionFullPrecisionRequired(position);
			bool flag2 = SemiNetPackedStream.VelocityFullPrecisionRequired(rbVelocity) || SemiNetPackedStream.VelocityFullPrecisionRequired(rbVelocityRaw);
			bool flag3 = SemiNetPackedStream.PositionFullPrecisionRequired(networkFlashlightAimPosition);
			byte b3 = 0;
			if (physRiding)
			{
				b3 |= 1;
			}
			if (flag)
			{
				b3 |= 2;
			}
			if (flag2)
			{
				b3 |= 4;
			}
			if (flag3)
			{
				b3 |= 8;
			}
			Vector3 value = Vector3.zero;
			if (physRiding)
			{
				value = PlayerController.instance.CollisionGrounded.physRidingPosition;
				if (SemiNetPackedStream.PositionFullPrecisionRequired(value))
				{
					b3 |= 0x10;
				}
			}
			networkPackedStream.Begin();
			networkPackedStream.WriteByte(b2);
			networkPackedStream.WriteByte(b3);
			networkPackedStream.WriteInputDirection(InputDirectionRaw);
			networkPackedStream.WriteByte((byte)Mathf.RoundToInt(Mathf.Clamp01(InputAnalogAmount) * 255f));
			networkPackedStream.WriteVelocity(rbVelocity, flag2);
			networkPackedStream.WriteVelocity(rbVelocityRaw, flag2);
			networkPackedStream.WritePosition(position, flag);
			networkPackedStream.WriteRotation(PlayerController.instance.transform.rotation);
			if (physRiding)
			{
				networkPackedStream.WriteInt32(PlayerController.instance.CollisionGrounded.physRidingID);
				networkPackedStream.WritePosition(value, (b3 & 0x10) != 0);
			}
			networkPackedStream.WritePosition(networkFlashlightAimPosition, flag3);
			networkPackedStream.WriteUInt16((ushort)Mathf.Clamp(playerPing, 0, 65535));
			networkPackedStream.Send(stream);
			return;
		}
		byte[] buffer = stream.ReceiveNext() as byte[];
		if (!SemiFunc.MasterAndOwnerOnlyRPC(info, this.photonView))
		{
			return;
		}
		SemiNetPackedReader semiNetPackedReader = new SemiNetPackedReader(buffer);
		byte b4 = semiNetPackedReader.ReadByte();
		byte b5 = semiNetPackedReader.ReadByte();
		if ((b5 & -32) != 0 || (b5 & 0x11) == 16)
		{
			return;
		}
		bool flag4 = (b5 & 1) != 0;
		int num2 = 35;
		if ((b5 & 2) != 0)
		{
			num2 += 6;
		}
		if ((b5 & 4) != 0)
		{
			num2 += 12;
		}
		if ((b5 & 8) != 0)
		{
			num2 += 6;
		}
		if (flag4)
		{
			num2 += (((b5 & 0x10) != 0) ? 16 : 10);
		}
		if (!semiNetPackedReader.LengthMatches(num2))
		{
			return;
		}
		Vector3 vector = semiNetPackedReader.ReadInputDirection();
		float inputAnalogAmount = (float)(int)semiNetPackedReader.ReadByte() / 255f;
		Vector3 vector2 = semiNetPackedReader.ReadVelocity((b5 & 4) != 0);
		Vector3 vector3 = semiNetPackedReader.ReadVelocity((b5 & 4) != 0);
		Vector3 vector4 = semiNetPackedReader.ReadPosition((b5 & 2) != 0);
		Quaternion quaternion = semiNetPackedReader.ReadRotation();
		int num3 = (flag4 ? semiNetPackedReader.ReadInt32() : 0);
		Vector3 vector5 = (flag4 ? semiNetPackedReader.ReadPosition((b5 & 0x10) != 0) : Vector3.zero);
		Vector3 vector6 = semiNetPackedReader.ReadPosition((b5 & 8) != 0);
		ushort num4 = semiNetPackedReader.ReadUInt16();
		if (!semiNetPackedReader.CompleteGet())
		{
			return;
		}
		isCrouching = (b4 & 1) != 0;
		isSprinting = (b4 & 2) != 0;
		isCrawling = (b4 & 4) != 0;
		isSliding = (b4 & 8) != 0;
		isMoving = (b4 & 0x10) != 0;
		isGrounded = (b4 & 0x20) != 0;
		rotationDisabled = (b4 & 0x40) != 0;
		rotationOverrideActive = (b4 & 0x80) != 0;
		InputDirectionRaw = Vector3.ClampMagnitude(vector, 100f);
		InputAnalogAmount = inputAnalogAmount;
		rbVelocity = Vector3.ClampMagnitude(vector2, 100f);
		rbVelocityRaw = Vector3.ClampMagnitude(vector3, 100f);
		clientPosition = Vector3.ClampMagnitude(vector4, 1000f);
		clientRotation = quaternion;
		clientPhysRiding = flag4;
		clientPhysRidingID = num3;
		clientPhysRidingPosition = Vector3.ClampMagnitude(vector5, 1000f);
		if (clientPhysRiding)
		{
			PhotonView photonView = PhotonView.Find(clientPhysRidingID);
			if ((bool)photonView)
			{
				clientPhysRidingTransform = photonView.transform;
				clientPhysRidingObject = photonView.GetComponent<PhysGrabObject>();
			}
			else
			{
				clientPhysRiding = false;
			}
		}
		playerAvatarVisuals.PhysRidingCheck();
		flashlightLightAim.clientAimPoint = Vector3.ClampMagnitude(vector6, 1000f);
		playerPing = num4;
	}
}
