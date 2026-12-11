using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class ItemDrone : MonoBehaviour
{
	public enum State
	{
		Off = 0,
		Searching = 1,
		BeamDeployed = 2,
		Attached = 3,
		NoBattery = 4
	}

	public static List<ItemDrone> activeDrones = new List<ItemDrone>();

	public State currentState;

	private bool stateStart;

	private float stateTimer;

	private float stateTimerMax;

	public GameObject teleportParticles;

	private ItemAttributes itemAttributes;

	internal SemiFunc.emojiIcon emojiIcon;

	public Texture droneIcon;

	internal ColorPresets colorPreset;

	public BatteryDrainPresets batteryDrainPreset;

	internal float batteryDrainRate = 0.1f;

	internal Color droneColor;

	internal Color batteryColor;

	internal Color beamColor;

	private Transform magnetTarget;

	internal PhysGrabObject magnetTargetPhysGrabObject;

	internal Rigidbody magnetTargetRigidbody;

	internal bool magnetActive;

	public PlayerTumble playerTumbleTarget;

	private Rigidbody rb;

	private bool attachPointFound;

	private Vector3 attachPoint;

	private float springConstant = 50f;

	private float dampingCoefficient = 5f;

	private float newAttachPointTimer;

	internal bool itemActivated;

	private PhotonView photonView;

	private Vector3 rayHitPosition;

	private Vector3 animatedRayHitPosition;

	public LineBetweenTwoPoints lineBetweenTwoPoints;

	public Transform lineStartPoint;

	private float rayTimer;

	private Transform droneTransform;

	private List<Transform> dronePyramidTransforms = new List<Transform>();

	private List<Transform> droneTriangleTransforms = new List<Transform>();

	private float lerpAnimationProgress;

	private bool hasBattery = true;

	private ItemBattery itemBattery;

	private bool animationOpen;

	private Transform onSwitchTransform;

	public ItemDroneSounds itemDroneSounds;

	internal Sound soundDroneLoop = new Sound();

	internal Sound soundDroneBeamLoop = new Sound();

	public PhysicsMaterial physicMaterialSlippery;

	public bool targetValuables;

	public bool targetPlayers;

	public bool targetEnemies;

	public bool targetNonValuables;

	internal Vector3 connectionPoint;

	internal Transform lastPlayerToTouch;

	private PhysGrabObject physGrabObject;

	private float randomNudgeTimer;

	private Collider droneCollider;

	private PhysicsMaterial physicMaterialOriginal;

	private ItemToggle itemToggle;

	internal PlayerAvatar playerAvatarTarget;

	private bool targetIsPlayer;

	internal bool targetIsLocalPlayer;

	private ItemEquippable itemEquippable;

	private Camera cameraMain;

	internal PlayerAvatar droneOwner;

	private float teleportSpotTimer;

	private bool hadTarget;

	private bool targetIsEnemy;

	private EnemyParent enemyTarget;

	private ITargetingCondition customTargetingCondition;

	private bool speedingUp;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		activeDrones = new List<ItemDrone>();
	}

	private void OnEnable()
	{
		if (!activeDrones.Contains(this))
		{
			activeDrones.Add(this);
		}
	}

	private void OnDisable()
	{
		activeDrones.Remove(this);
	}

	public void StateSet(State newState)
	{
		if (currentState != newState && SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("StateSetRPC", RpcTarget.All, (int)newState);
			}
			else
			{
				StateSetRPC((int)newState);
			}
		}
	}

	[PunRPC]
	private void StateSetRPC(int _newState, PhotonMessageInfo info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(info))
		{
			if (currentState != (State)_newState)
			{
				stateStart = true;
				currentState = (State)_newState;
			}
		}
	}

	private void StateMachine()
	{
		switch (currentState)
		{
		case State.Off:
			StateOff();
			break;
		case State.Searching:
			StateSearching();
			break;
		case State.BeamDeployed:
			StateBeamDeployed();
			break;
		case State.Attached:
			StateAttached();
			break;
		case State.NoBattery:
			StateNoBattery();
			break;
		}
	}

	private void StateStartResets()
	{
		magnetTarget = null;
		magnetTargetPhysGrabObject = null;
		magnetTargetRigidbody = null;
		playerTumbleTarget = null;
		playerAvatarTarget = null;
		enemyTarget = null;
		targetIsPlayer = false;
		targetIsLocalPlayer = false;
		targetIsEnemy = false;
		attachPointFound = false;
		attachPoint = Vector3.zero;
		rayHitPosition = Vector3.zero;
		animatedRayHitPosition = Vector3.zero;
		rayTimer = 0f;
		teleportSpotTimer = 0f;
		randomNudgeTimer = 0f;
		newAttachPointTimer = 0f;
	}

	private void StateOff()
	{
		if (stateStart)
		{
			stateTimerMax = 0f;
			stateTimer = 0f;
			StateStartResets();
			hadTarget = false;
			lerpAnimationProgress = 0f;
			itemActivated = false;
			BatteryToggle(activated: false);
			if (magnetActive)
			{
				MagnetActiveToggle(toggleBool: false);
			}
			physGrabObject.impactDetector.canHurtLogic = true;
			if ((bool)rb && SemiFunc.IsMasterClientOrSingleplayer() && !rb.isKinematic)
			{
				rb.linearVelocity = Vector3.zero;
				rb.angularVelocity = Vector3.zero;
			}
			itemDroneSounds.DroneEnd.Play(base.transform.position);
			stateStart = false;
		}
		soundDroneLoop.PlayLoop(playing: false, 2f, 2f);
		AnimateCloseDrone();
		if (SemiFunc.IsMasterClientOrSingleplayer() && itemToggle.toggleState && (!hasBattery || itemBattery.batteryLife > 0f))
		{
			StateSet(State.Searching);
		}
	}

	private void StateSearching()
	{
		if (stateStart)
		{
			stateTimerMax = 0.5f;
			stateTimer = 0f;
			BatteryToggle(activated: false);
			lerpAnimationProgress = 0f;
			itemActivated = true;
			physGrabObject.impactDetector.canHurtLogic = false;
			onSwitchTransform.GetComponent<Renderer>().material.SetColor("_EmissionColor", droneColor);
			itemDroneSounds.DroneStart.Play(base.transform.position);
			droneOwner = SemiFunc.PlayerAvatarGetFromPhotonID(itemToggle.playerTogglePhotonID);
			stateStart = false;
		}
		soundDroneLoop.PlayLoop(playing: true, 2f, 2f);
		AnimateDrone();
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (!itemToggle.toggleState)
		{
			StateSet(State.Off);
			return;
		}
		if (hasBattery && itemBattery.batteryLife <= 0f)
		{
			StateSet(State.NoBattery);
			return;
		}
		stateTimer += Time.deltaTime;
		if (!(stateTimer >= stateTimerMax))
		{
			return;
		}
		stateTimer = 0f;
		playerTumbleTarget = null;
		playerAvatarTarget = null;
		targetIsPlayer = false;
		targetIsEnemy = false;
		targetIsLocalPlayer = false;
		bool flag = false;
		if (targetPlayers)
		{
			flag = TargetFindPlayer();
		}
		if (targetValuables || targetNonValuables || targetEnemies)
		{
			if (flag)
			{
				SphereCheck(0.5f);
			}
			else
			{
				flag = SphereCheck(1f);
			}
		}
		if (flag)
		{
			hadTarget = true;
			ActivateMagnet();
			StateSet(State.BeamDeployed);
			CubeRejectCheck();
		}
	}

	private void StateBeamDeployed()
	{
		if (stateStart)
		{
			stateTimerMax = 0.5f;
			stateTimer = 0f;
			BatteryToggle(activated: true);
			lerpAnimationProgress = 0f;
			rayTimer = 0f;
			stateStart = false;
		}
		soundDroneLoop.PlayLoop(playing: true, 2f, 2f);
		AnimateDrone();
		DrawBeamLine();
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		GetPlayerTumbleTarget();
		CheckTargetDeath();
		if (!itemToggle.toggleState)
		{
			DeactivateMagnet();
			StateSet(State.Off);
		}
		else if (!magnetTarget || !magnetTarget.gameObject.activeSelf)
		{
			DeactivateMagnet();
			StateSet(State.Searching);
		}
		else if (hasBattery && itemBattery.batteryLife <= 0f)
		{
			StateSet(State.NoBattery);
		}
		else
		{
			if (targetIsPlayer)
			{
				return;
			}
			rayTimer -= Time.deltaTime;
			if (rayTimer <= 0f)
			{
				FindBeamAttachPosition();
				rayTimer = 0.5f;
				if (attachPointFound)
				{
					StateSet(State.Attached);
				}
			}
		}
	}

	private void StateAttached()
	{
		if (stateStart)
		{
			stateTimerMax = 0f;
			stateTimer = 0f;
			springConstant = 40f;
			dampingCoefficient = 10f;
			newAttachPointTimer = 0f;
			randomNudgeTimer = 0f;
			teleportSpotTimer = 0f;
			stateStart = false;
		}
		soundDroneLoop.PlayLoop(playing: true, 2f, 2f);
		AnimateDrone();
		DrawBeamLine();
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		GetPlayerTumbleTarget();
		CheckTargetDeath();
		if (!itemToggle.toggleState)
		{
			DeactivateMagnet();
			StateSet(State.Off);
		}
		else if (!magnetTarget || !magnetTarget.gameObject.activeSelf)
		{
			DeactivateMagnet();
			StateSet(State.Searching);
		}
		else if (hasBattery && itemBattery.batteryLife <= 0f)
		{
			StateSet(State.NoBattery);
		}
		else if (rb.linearVelocity.magnitude > 0.2f)
		{
			newAttachPointTimer += Time.deltaTime;
			if (newAttachPointTimer > 0.5f)
			{
				attachPointFound = false;
				newAttachPointTimer = 0f;
				StateSet(State.BeamDeployed);
			}
		}
		else
		{
			newAttachPointTimer = 0f;
		}
	}

	private void StateNoBattery()
	{
		if (stateStart)
		{
			stateTimerMax = 1.5f;
			stateTimer = 0f;
			if (hasBattery && !itemBattery.batteryActive)
			{
				itemBattery.BatteryToggle(toggle: true);
			}
			stateStart = false;
		}
		soundDroneLoop.PlayLoop(playing: false, 2f, 2f);
		AnimateDrone();
		DrawBeamLine();
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			stateTimer += Time.deltaTime;
			if (stateTimer >= stateTimerMax)
			{
				ForceTurnOff();
				StateSet(State.Off);
			}
		}
	}

	private void AnimateCloseDrone()
	{
		if (!animationOpen)
		{
			return;
		}
		lerpAnimationProgress += Time.deltaTime * 10f;
		if (lerpAnimationProgress > 1f)
		{
			lerpAnimationProgress = 1f;
			animationOpen = false;
		}
		foreach (Transform dronePyramidTransform in dronePyramidTransforms)
		{
			dronePyramidTransform.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-33f, 0f, lerpAnimationProgress), 0f);
		}
		foreach (Transform droneTriangleTransform in droneTriangleTransforms)
		{
			droneTriangleTransform.localRotation = Quaternion.Euler(Mathf.Lerp(45f, 0f, lerpAnimationProgress), 0f, 0f);
		}
	}

	private void DrawBeamLine()
	{
		if (currentState == State.Off || !magnetActive || !magnetTarget || itemEquippable.isEquipped)
		{
			return;
		}
		if (rayHitPosition != Vector3.zero && !targetIsPlayer)
		{
			if (!playerTumbleTarget || !playerTumbleTarget.playerAvatar.isLocal)
			{
				animatedRayHitPosition = Vector3.Lerp(animatedRayHitPosition, rayHitPosition, Time.deltaTime * 10f);
				connectionPoint = magnetTarget.TransformPoint(animatedRayHitPosition);
				lineBetweenTwoPoints.DrawLineAnimated(lineStartPoint.position, connectionPoint);
			}
			else
			{
				Vector3 vector = new Vector3(0f, -0.5f, 0f);
				Vector3 vector2 = cameraMain.transform.position + vector;
				connectionPoint = vector2;
				lineBetweenTwoPoints.DrawLineAnimated(lineStartPoint.position, connectionPoint);
			}
			return;
		}
		animatedRayHitPosition = Vector3.Lerp(animatedRayHitPosition, rayHitPosition, Time.deltaTime * 10f);
		if (!targetIsPlayer)
		{
			connectionPoint = magnetTargetPhysGrabObject.midPoint;
			lineBetweenTwoPoints.DrawLineAnimated(lineStartPoint.position, connectionPoint);
		}
		if (targetIsPlayer)
		{
			Vector3 vector3 = new Vector3(0f, -0.5f, 0f);
			if ((bool)playerAvatarTarget && playerAvatarTarget.isTumbling)
			{
				vector3 = Vector3.zero;
			}
			if (!targetIsLocalPlayer)
			{
				connectionPoint = magnetTarget.position + vector3;
				lineBetweenTwoPoints.DrawLineAnimated(lineStartPoint.position, connectionPoint);
			}
			else
			{
				Vector3 vector4 = cameraMain.transform.position + vector3;
				connectionPoint = vector4;
				lineBetweenTwoPoints.DrawLineAnimated(lineStartPoint.position, connectionPoint);
			}
		}
	}

	private void CheckTargetDeath()
	{
		if (!SemiFunc.PerSecond(5f, this))
		{
			return;
		}
		if (targetIsPlayer)
		{
			if ((bool)playerAvatarTarget && playerAvatarTarget.isDisabled && itemToggle.toggleState)
			{
				ButtonToggleSet(toggle: false);
				playerAvatarTarget = null;
			}
			if ((bool)playerTumbleTarget && playerTumbleTarget.playerAvatar.isDisabled && itemToggle.toggleState)
			{
				ButtonToggleSet(toggle: false);
				playerTumbleTarget = null;
			}
		}
		if (!targetIsEnemy || !magnetTarget)
		{
			return;
		}
		if ((bool)enemyTarget)
		{
			if (!enemyTarget.Spawned && itemToggle.toggleState)
			{
				ForceTurnOff();
				enemyTarget = null;
			}
		}
		else if (itemToggle.toggleState)
		{
			ForceTurnOff();
			enemyTarget = null;
		}
	}

	private void Awake()
	{
		itemAttributes = GetComponent<ItemAttributes>();
		colorPreset = itemAttributes.colorPreset;
		droneColor = colorPreset.GetColorMain();
		batteryColor = colorPreset.GetColorLight();
		beamColor = colorPreset.GetColorDark();
	}

	private void Start()
	{
		foreach (Transform item in base.transform)
		{
			if (item.name == "Particles")
			{
				teleportParticles = item.gameObject;
				break;
			}
		}
		customTargetingCondition = GetComponent<ITargetingCondition>();
		droneCollider = GetComponentInChildren<Collider>();
		cameraMain = Camera.main;
		itemEquippable = GetComponent<ItemEquippable>();
		itemEquippable.itemEmoji = emojiIcon.ToString();
		itemToggle = GetComponent<ItemToggle>();
		rb = GetComponent<Rigidbody>();
		photonView = GetComponent<PhotonView>();
		lineBetweenTwoPoints.SetColor(beamColor);
		itemBattery = GetComponent<ItemBattery>();
		if (!itemBattery)
		{
			hasBattery = false;
		}
		physGrabObject = GetComponent<PhysGrabObject>();
		emojiIcon = itemAttributes.emojiIcon;
		batteryDrainRate = batteryDrainPreset.GetBatteryDrainRate();
		itemBattery.batteryDrainRate = batteryDrainRate;
		itemBattery.batteryColor = batteryColor;
		Collider[] componentsInChildren = GetComponentsInChildren<Collider>();
		int num = 0;
		if (num < componentsInChildren.Length)
		{
			Collider collider = componentsInChildren[num];
			physicMaterialOriginal = collider.material;
		}
		Sound.CopySound(itemDroneSounds.DroneLoop, soundDroneLoop);
		Sound.CopySound(itemDroneSounds.DroneBeamLoop, soundDroneBeamLoop);
		AudioSource component = GetComponent<AudioSource>();
		soundDroneLoop.Source = component;
		soundDroneBeamLoop.Source = component;
		SetupVisuals(colorPreset);
		physGrabObject.clientNonKinematic = true;
	}

	public void SetupVisuals(ColorPresets _colors, Func<Renderer, Material> _materialGet = null)
	{
		if (_materialGet == null)
		{
			_materialGet = (Renderer _renderer) => _renderer.material;
		}
		droneColor = _colors.GetColorMain();
		dronePyramidTransforms.Clear();
		droneTriangleTransforms.Clear();
		ItemLight componentInChildren = GetComponentInChildren<ItemLight>();
		if ((bool)componentInChildren)
		{
			componentInChildren.itemLight.color = droneColor;
		}
		foreach (Transform item2 in base.transform)
		{
			if (item2.name == "Drone Icon")
			{
				onSwitchTransform = item2;
				_materialGet(onSwitchTransform.GetComponent<Renderer>()).SetTexture("_EmissionMap", droneIcon);
				_materialGet(onSwitchTransform.GetComponent<Renderer>()).SetColor("_EmissionColor", droneColor);
			}
			if (!(item2.name == "Drone"))
			{
				continue;
			}
			droneTransform = item2;
			foreach (Transform item3 in item2)
			{
				if (item3.name.Contains("Drone Triangle"))
				{
					foreach (Transform item4 in item3)
					{
						droneTriangleTransforms.Add(item4);
					}
				}
				if (!item3.name.Contains("Drone Pyramid"))
				{
					continue;
				}
				foreach (Transform item5 in item3)
				{
					dronePyramidTransforms.Add(item5);
					_materialGet(item5.GetComponent<Renderer>()).SetColor("_EmissionColor", droneColor);
				}
			}
		}
		_materialGet(droneTransform.GetComponent<Renderer>()).SetColor("_EmissionColor", droneColor);
	}

	private void AnimateDrone()
	{
		if (currentState == State.Off)
		{
			return;
		}
		lerpAnimationProgress += Time.deltaTime * 10f;
		if (lerpAnimationProgress > 1f)
		{
			lerpAnimationProgress = 1f;
			animationOpen = true;
		}
		float num = 15f;
		if (magnetActive)
		{
			num = 60f;
		}
		foreach (Transform dronePyramidTransform in dronePyramidTransforms)
		{
			float num2 = -33f;
			if (lerpAnimationProgress != 1f)
			{
				dronePyramidTransform.localRotation = Quaternion.Euler(0f, Mathf.Lerp(0f, num2, lerpAnimationProgress), 0f);
				continue;
			}
			float num3 = Mathf.Sin(Time.time * num) * 5f;
			dronePyramidTransform.localRotation = Quaternion.Euler(0f, num2 + num3, 0f);
		}
		foreach (Transform droneTriangleTransform in droneTriangleTransforms)
		{
			float num4 = 45f;
			if (lerpAnimationProgress != 1f)
			{
				droneTriangleTransform.localRotation = Quaternion.Euler(Mathf.Lerp(0f, num4, lerpAnimationProgress), 0f, 0f);
				continue;
			}
			float num5 = Mathf.Sin(Time.time * num / 3f) * 10f;
			droneTriangleTransform.localRotation = Quaternion.Euler(num4 + num5, 0f, 0f);
		}
	}

	private bool TargetFindPlayer()
	{
		if (itemBattery.batteryLife <= 0f)
		{
			return false;
		}
		float num = 10000f;
		Collider[] array = Physics.OverlapSphere(base.transform.position, 1f, LayerMask.GetMask("Player"));
		foreach (Collider collider in array)
		{
			PlayerAvatar playerAvatar = collider.GetComponentInParent<PlayerAvatar>();
			if (!playerAvatar)
			{
				PlayerController componentInParent = collider.GetComponentInParent<PlayerController>();
				if ((bool)componentInParent)
				{
					playerAvatar = componentInParent.playerAvatarScript;
				}
			}
			if (!playerAvatar || (customTargetingCondition != null && !customTargetingCondition.CustomTargetingCondition(playerAvatar.gameObject)))
			{
				continue;
			}
			float num2 = Vector3.Distance(base.transform.position, playerAvatar.PlayerVisionTarget.VisionTransform.position);
			if (num2 < num)
			{
				num = num2;
				playerAvatarTarget = playerAvatar;
				targetIsPlayer = true;
				if (playerAvatarTarget.isLocal)
				{
					targetIsLocalPlayer = true;
				}
			}
		}
		if ((bool)playerAvatarTarget)
		{
			Transform visionTransform = playerAvatarTarget.PlayerVisionTarget.VisionTransform;
			Vector3 newAttachPoint = visionTransform.position;
			if (playerAvatarTarget.isTumbling && (bool)playerAvatarTarget.transform)
			{
				playerTumbleTarget = playerAvatarTarget.tumble;
				visionTransform = playerTumbleTarget.transform;
				newAttachPoint = playerTumbleTarget.physGrabObject.centerPoint;
			}
			targetIsLocalPlayer = playerAvatarTarget.isLocal;
			targetIsPlayer = true;
			NewRayHitPoint(newAttachPoint, playerAvatarTarget.GetComponent<PhotonView>().ViewID, -1, visionTransform);
			attachPoint = rayHitPosition;
			ActivateMagnet();
			return true;
		}
		return false;
	}

	private void GetPlayerTumbleTarget()
	{
		if ((bool)magnetTarget)
		{
			if ((bool)playerTumbleTarget && (bool)playerTumbleTarget.playerAvatar && !playerTumbleTarget.playerAvatar.isTumbling)
			{
				playerAvatarTarget = playerTumbleTarget.playerAvatar;
				targetIsLocalPlayer = playerAvatarTarget.isLocal;
				targetIsPlayer = true;
				ActivateMagnet();
				playerTumbleTarget = null;
				Transform visionTransform = playerAvatarTarget.PlayerVisionTarget.VisionTransform;
				Vector3 position = visionTransform.position;
				NewRayHitPoint(position, playerAvatarTarget.GetComponent<PhotonView>().ViewID, -1, visionTransform);
			}
			if ((bool)playerAvatarTarget && playerAvatarTarget.isTumbling)
			{
				playerTumbleTarget = playerAvatarTarget.tumble;
				targetIsLocalPlayer = false;
				targetIsPlayer = false;
				magnetTarget = playerTumbleTarget.transform;
				magnetTargetPhysGrabObject = playerTumbleTarget.physGrabObject;
				playerAvatarTarget = null;
				attachPoint = rayHitPosition;
				ActivateMagnet();
			}
		}
	}

	private void ForceTurnOff()
	{
		itemBattery.BatteryToggle(toggle: false);
		ButtonToggleSet(toggle: false);
		itemToggle.ToggleItem(toggle: false);
		hadTarget = false;
		itemActivated = false;
	}

	public bool IsConnectedToPlayer(PlayerAvatar _player)
	{
		if (!_player)
		{
			return false;
		}
		if (droneOwner == _player)
		{
			return true;
		}
		if (playerAvatarTarget == _player)
		{
			return true;
		}
		if ((bool)playerTumbleTarget && playerTumbleTarget.playerAvatar == _player)
		{
			return true;
		}
		return false;
	}

	public void DeactivateDrone()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && currentState != State.Off)
		{
			ForceTurnOff();
			StateSet(State.Off);
		}
	}

	public void RejectFromCube()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			DeactivateMagnet();
			ForceTurnOff();
			StateSet(State.Off);
			StateOff();
		}
	}

	private bool CubeRejectCheck()
	{
		if (!itemToggle.toggleState || !magnetActive)
		{
			return false;
		}
		if ((bool)magnetTargetPhysGrabObject && magnetTargetPhysGrabObject.TryGetComponent<ValuableCubeOfKnowledge>(out var component) && component.ItemReject(physGrabObject))
		{
			return true;
		}
		return false;
	}

	private void Update()
	{
		if (itemEquippable.isEquipped || CubeRejectCheck())
		{
			return;
		}
		if (hadTarget && !magnetActive)
		{
			ForceTurnOff();
		}
		else if (SemiFunc.RunIsLevel() || SemiFunc.RunIsLobby() || SemiFunc.RunIsShop() || SemiFunc.RunIsArena() || SemiFunc.RunIsTutorial())
		{
			if (physGrabObject.playerGrabbing.Count == 1)
			{
				lastPlayerToTouch = physGrabObject.playerGrabbing[0].transform;
			}
			StateMachine();
		}
	}

	public void ButtonToggleSet(bool toggle)
	{
		if (!SemiFunc.IsMultiplayer())
		{
			ButtonToggleRPC(toggle);
		}
		else if (SemiFunc.IsMasterClient())
		{
			photonView.RPC("ButtonToggleRPC", RpcTarget.All, toggle);
		}
	}

	private void FixedUpdate()
	{
		if (currentState == State.Off)
		{
			return;
		}
		if ((bool)magnetTarget)
		{
			ItemEquippable componentInParent = magnetTarget.GetComponentInParent<ItemEquippable>();
			if ((bool)componentInParent && componentInParent.isEquipped && magnetActive)
			{
				ForceTurnOff();
				DeactivateMagnet();
				StateSet(State.Off);
			}
		}
		if (itemEquippable.isEquipped)
		{
			if (magnetActive)
			{
				ForceTurnOff();
				DeactivateMagnet();
				StateSet(State.Off);
			}
		}
		else
		{
			if ((!SemiFunc.RunIsLevel() && !SemiFunc.RunIsLobby() && !SemiFunc.RunIsShop() && !SemiFunc.RunIsArena() && !SemiFunc.RunIsTutorial()) || !SemiFunc.IsMasterClientOrSingleplayer() || (currentState != State.BeamDeployed && currentState != State.Attached))
			{
				return;
			}
			if (!magnetTarget)
			{
				DeactivateMagnet();
				StateSet(State.Searching);
				return;
			}
			float num = Vector3.Distance(base.transform.position, magnetTarget.position);
			if (num > 4f)
			{
				if (num > 18f)
				{
					FindTeleportSpot();
					speedingUp = false;
				}
				else
				{
					Vector3 normalized = (magnetTarget.position - base.transform.position).normalized;
					if (Physics.SphereCast(base.transform.position, 0.2f, normalized, out var hitInfo, num, SemiFunc.LayerMaskGetVisionObstruct()))
					{
						if (hitInfo.transform.GetComponentInParent<Rigidbody>() != magnetTargetRigidbody && hitInfo.transform != base.transform)
						{
							FindTeleportSpot();
							speedingUp = false;
						}
						else
						{
							speedingUp = true;
						}
					}
					else
					{
						speedingUp = true;
					}
				}
			}
			else
			{
				speedingUp = false;
			}
			Collider component = magnetTarget.GetComponent<Collider>();
			if (!playerTumbleTarget && (!magnetTarget.gameObject.activeSelf || !magnetTarget.gameObject.activeInHierarchy || ((bool)component && !component.enabled)))
			{
				DeactivateMagnet();
				StateSet(State.Searching);
				return;
			}
			physGrabObject.OverrideMaterial(physicMaterialSlippery);
			if (randomNudgeTimer <= 0f)
			{
				if (Vector3.Distance(base.transform.position, magnetTarget.transform.position) > 1.5f)
				{
					Vector3 lhs = base.transform.position - magnetTarget.transform.position;
					Vector3[] array = new Vector3[4]
					{
						Vector3.up,
						Vector3.down,
						Vector3.left,
						Vector3.right
					};
					Vector3 rhs = array[UnityEngine.Random.Range(0, array.Length)];
					Vector3 normalized2 = Vector3.Cross(lhs, rhs).normalized;
					if (normalized2 != Vector3.zero)
					{
						rb.AddForce(normalized2 * 1f, ForceMode.Impulse);
						rb.AddTorque(normalized2 * 10f, ForceMode.Impulse);
					}
				}
				randomNudgeTimer = 0.5f;
			}
			else
			{
				randomNudgeTimer -= Time.fixedDeltaTime;
			}
			if (currentState == State.Attached)
			{
				Vector3 vector = magnetTarget.TransformPoint(attachPoint) - base.transform.position;
				Vector3 vector2 = springConstant * vector;
				Vector3 vector3 = (0f - dampingCoefficient) * rb.linearVelocity;
				Vector3 force = Vector3.ClampMagnitude(vector2 + vector3, 20f);
				rb.AddForce(force);
				if (!magnetTarget.gameObject.activeSelf)
				{
					DeactivateMagnet();
					StateSet(State.Searching);
				}
				SemiFunc.PhysLookAtPositionWithForce(rb, base.transform, magnetTarget.TransformPoint(rayHitPosition), 1f);
				return;
			}
			Vector3 vector4 = magnetTarget.position - base.transform.position;
			float magnitude = vector4.magnitude;
			if (magnitude > 0.8f)
			{
				float num2 = 3f;
				if (speedingUp)
				{
					float num3 = Mathf.Clamp(Mathf.Lerp(1f, 3f, (magnitude - 4f) / 14f), 1f, 3f);
					rb.AddForce(vector4.normalized * num2 * num3);
				}
				else
				{
					rb.AddForce(vector4.normalized * num2);
				}
			}
			else
			{
				rb.AddForce(-rb.linearVelocity * 0.9f);
			}
			if (!magnetTarget.gameObject.activeSelf)
			{
				DeactivateMagnet();
				StateSet(State.Searching);
			}
			SemiFunc.PhysLookAtPositionWithForce(rb, base.transform, magnetTarget.position, 1f);
		}
	}

	[PunRPC]
	public void TeleportEffectRPC(Vector3 startPosition, Vector3 endPosition, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			itemDroneSounds.DroneRetract.Pitch = 3f;
			itemDroneSounds.DroneRetract.Play(startPosition);
			itemDroneSounds.DroneRetract.Pitch = 4f;
			itemDroneSounds.DroneRetract.Play(endPosition);
			UnityEngine.Object.Instantiate(teleportParticles, startPosition, Quaternion.identity);
			UnityEngine.Object.Instantiate(teleportParticles, endPosition, Quaternion.identity);
		}
	}

	private void TeleportEffect(Vector3 startPosition, Vector3 endPosition)
	{
		if (SemiFunc.IsMultiplayer())
		{
			if (SemiFunc.IsMasterClient())
			{
				photonView.RPC("TeleportEffectRPC", RpcTarget.All, startPosition, endPosition);
			}
		}
		else
		{
			TeleportEffectRPC(startPosition, endPosition);
		}
	}

	private void FindTeleportSpot()
	{
		if (!magnetActive || !magnetTarget)
		{
			return;
		}
		if (teleportSpotTimer <= 0f)
		{
			ItemEquippable componentInParent = magnetTarget.GetComponentInParent<ItemEquippable>();
			if ((bool)componentInParent && componentInParent.isEquipped)
			{
				return;
			}
			Vector3 vector = magnetTarget.position + new Vector3(UnityEngine.Random.Range(-1f, 1f), 0f, UnityEngine.Random.Range(-1f, 1f));
			for (int i = 0; i < 10; i++)
			{
				vector = magnetTarget.position + new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f));
				float num = Vector3.Distance(vector, magnetTarget.position);
				float maxDistance = Mathf.Max(0f, num - 0.2f);
				RaycastHit[] array = Physics.RaycastAll(vector, magnetTarget.position - vector, maxDistance, SemiFunc.LayerMaskGetVisionObstruct());
				bool flag = false;
				RaycastHit[] array2 = array;
				for (int j = 0; j < array2.Length; j++)
				{
					RaycastHit raycastHit = array2[j];
					if (raycastHit.transform.GetComponentInParent<Rigidbody>() != magnetTarget.GetComponentInParent<Rigidbody>() && raycastHit.transform != base.transform)
					{
						flag = true;
						break;
					}
				}
				if (!flag && Physics.OverlapBox(vector, new Vector3(0.2f, 0.2f, 0.2f), base.transform.rotation, SemiFunc.LayerMaskGetVisionObstruct()).Length == 0)
				{
					TeleportEffect(base.transform.position, vector);
					if (SemiFunc.IsMultiplayer())
					{
						physGrabObject.photonTransformView.Teleport(vector, base.transform.rotation);
					}
					else
					{
						base.transform.position = vector;
					}
					break;
				}
			}
			teleportSpotTimer = 0.2f;
		}
		else
		{
			teleportSpotTimer -= Time.deltaTime;
		}
	}

	private void DeactivateMagnet()
	{
		if (magnetActive)
		{
			attachPointFound = false;
			playerAvatarTarget = null;
			targetIsPlayer = false;
			targetIsLocalPlayer = false;
			targetIsEnemy = false;
			playerTumbleTarget = null;
			magnetTargetPhysGrabObject = null;
			magnetTargetRigidbody = null;
			MagnetActiveToggle(toggleBool: false);
		}
	}

	private void ActivateMagnet()
	{
		if (!magnetActive)
		{
			MagnetActiveToggle(toggleBool: true);
		}
	}

	private void BatteryToggle(bool activated)
	{
		if (hasBattery)
		{
			itemBattery.batteryActive = activated;
		}
	}

	private void ButtonToggleLogic(bool activated)
	{
		if (activated)
		{
			if (currentState == State.Off)
			{
				stateStart = true;
				currentState = State.Searching;
			}
		}
		else if (currentState != State.Off)
		{
			stateStart = true;
			currentState = State.Off;
		}
	}

	public void ButtonToggle()
	{
		bool flag = !itemActivated;
		if (GameManager.instance.gameMode == 0)
		{
			ButtonToggleLogic(flag);
		}
		else if (PhotonNetwork.IsMasterClient)
		{
			photonView.RPC("ButtonToggleRPC", RpcTarget.All, flag);
		}
	}

	[PunRPC]
	private void ButtonToggleRPC(bool activated, PhotonMessageInfo info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(info))
		{
			ButtonToggleLogic(activated);
		}
	}

	private Transform GetHighestParentWithRigidbody(Transform _child)
	{
		if (GetComponent<Rigidbody>() != null && _child.GetComponent<PhotonView>() != null)
		{
			return _child;
		}
		Transform transform = _child;
		while (transform.parent != null)
		{
			if (transform.parent.GetComponent<Rigidbody>() != null && transform.parent.GetComponent<PhotonView>() != null)
			{
				return transform.parent;
			}
			transform = transform.parent;
		}
		return null;
	}

	private void MagnetActiveToggleLogic(bool activated)
	{
		magnetActive = activated;
		lerpAnimationProgress = 0f;
		if (!activated)
		{
			itemDroneSounds.DroneRetract.Play(base.transform.position);
			rayHitPosition = Vector3.zero;
		}
		else
		{
			itemDroneSounds.DroneDeploy.Play(base.transform.position);
		}
	}

	public void MagnetActiveToggle(bool toggleBool)
	{
		if (GameManager.instance.gameMode == 0)
		{
			MagnetActiveToggleLogic(toggleBool);
		}
		else if (PhotonNetwork.IsMasterClient)
		{
			photonView.RPC("MagnetActiveToggleRPC", RpcTarget.All, toggleBool);
		}
	}

	[PunRPC]
	private void MagnetActiveToggleRPC(bool activated, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			MagnetActiveToggleLogic(activated);
		}
	}

	private void NewRayHitPointLogic(Vector3 newRayHitPosition, int photonViewId, int colliderID, Transform newMagnetTarget)
	{
		if (magnetActive)
		{
			lineBetweenTwoPoints.TriggerPointSwitch();
		}
		if ((bool)newMagnetTarget)
		{
			magnetTargetPhysGrabObject = newMagnetTarget.GetComponent<PhysGrabObject>();
			if (colliderID != -1)
			{
				magnetTarget = newMagnetTarget.GetComponent<PhysGrabObject>().FindColliderFromID(colliderID);
				targetIsPlayer = false;
				targetIsLocalPlayer = false;
			}
			else
			{
				magnetTarget = newMagnetTarget;
			}
			animatedRayHitPosition = rayHitPosition;
			rayHitPosition = magnetTarget.InverseTransformPoint(newRayHitPosition);
			magnetTargetRigidbody = GetHighestParentWithRigidbody(magnetTarget).GetComponent<Rigidbody>();
			PlayerTumble component = magnetTargetRigidbody.GetComponent<PlayerTumble>();
			if ((bool)component)
			{
				if (component.isTumbling)
				{
					playerTumbleTarget = component;
				}
				else
				{
					DeactivateMagnet();
				}
			}
			return;
		}
		PhotonView photonView = PhotonView.Find(photonViewId);
		if ((bool)photonView)
		{
			magnetTargetPhysGrabObject = photonView.gameObject.GetComponent<PhysGrabObject>();
			if (colliderID != -1)
			{
				magnetTarget = photonView.gameObject.GetComponent<PhysGrabObject>().FindColliderFromID(colliderID);
				targetIsPlayer = false;
				targetIsLocalPlayer = false;
			}
			else
			{
				targetIsPlayer = true;
				PlayerAvatar component2 = photonView.GetComponent<PlayerAvatar>();
				playerAvatarTarget = component2;
				magnetTarget = playerAvatarTarget.PlayerVisionTarget.VisionTransform;
				targetIsLocalPlayer = playerAvatarTarget.isLocal;
			}
			animatedRayHitPosition = rayHitPosition;
			rayHitPosition = magnetTarget.InverseTransformPoint(newRayHitPosition);
			magnetTargetRigidbody = GetHighestParentWithRigidbody(magnetTarget).GetComponent<Rigidbody>();
		}
	}

	private void NewRayHitPoint(Vector3 newAttachPoint, int photonViewId, int colliderID, Transform newMagnetTarget)
	{
		if (!GameManager.Multiplayer())
		{
			NewRayHitPointLogic(newAttachPoint, photonViewId, colliderID, newMagnetTarget);
		}
		else if (PhotonNetwork.IsMasterClient)
		{
			photonView.RPC("NewRayHitPointRPC", RpcTarget.All, newAttachPoint, photonViewId, colliderID);
		}
	}

	[PunRPC]
	private void NewRayHitPointRPC(Vector3 newAttachPoint, int photonViewId, int colliderID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			NewRayHitPointLogic(newAttachPoint, photonViewId, colliderID, null);
		}
	}

	private bool SphereCheck(float _radius)
	{
		bool flag = false;
		if (itemBattery.batteryLife <= 0f)
		{
			return false;
		}
		Collider[] array = Physics.OverlapSphere(base.transform.position, _radius);
		Transform transform = null;
		PhysGrabObject physGrabObject = null;
		Rigidbody rigidbody = null;
		Transform transform2 = null;
		int colliderID = -1;
		bool flag2 = false;
		EnemyParent enemyParent = null;
		PlayerTumble playerTumble = null;
		float num = 10000f;
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			Transform highestParentWithRigidbody = GetHighestParentWithRigidbody(collider.transform);
			PhysGrabObjectCollider component = collider.GetComponent<PhysGrabObjectCollider>();
			PhysGrabObject physGrabObject2 = null;
			bool flag3 = false;
			bool flag4 = false;
			EnemyParent enemyParent2 = null;
			PlayerTumble playerTumble2 = null;
			playerTumble2 = collider.GetComponentInParent<PlayerTumble>();
			if ((bool)highestParentWithRigidbody)
			{
				PhysGrabObjectImpactDetector component2 = highestParentWithRigidbody.GetComponent<PhysGrabObjectImpactDetector>();
				physGrabObject2 = highestParentWithRigidbody.GetComponent<PhysGrabObject>();
				if ((bool)component2)
				{
					if (component2.isValuable)
					{
						flag4 = true;
					}
					if (component2.isEnemy)
					{
						flag3 = true;
						enemyParent2 = component2.GetComponentInParent<EnemyParent>();
					}
				}
			}
			bool flag5 = true;
			if (customTargetingCondition != null && (bool)highestParentWithRigidbody)
			{
				flag5 = customTargetingCondition.CustomTargetingCondition(highestParentWithRigidbody.gameObject);
			}
			bool flag6 = targetValuables & flag4;
			if (!flag6)
			{
				flag6 = (bool)physGrabObject2 && physGrabObject2.isNonValuable && physGrabObject2.notValuableObject.hasHealth;
			}
			if (!flag6)
			{
				flag6 = targetEnemies & flag3;
			}
			if (!flag6)
			{
				flag6 = targetNonValuables && !flag4;
			}
			if ((bool)physGrabObject2 && physGrabObject2.droneTargetDisableTimer > 0f)
			{
				flag6 = false;
			}
			if (!(((bool)component && highestParentWithRigidbody != base.transform && (bool)highestParentWithRigidbody) & flag6 & flag5) || !highestParentWithRigidbody.gameObject.activeSelf)
			{
				continue;
			}
			float num2 = Vector3.Distance(base.transform.position, physGrabObject2.centerPoint);
			if (num2 < num)
			{
				bool flag7 = false;
				if (Physics.Raycast(base.transform.position, physGrabObject2.centerPoint - base.transform.position, out var hitInfo, (physGrabObject2.centerPoint - base.transform.position).magnitude, LayerMask.GetMask("Default")) && hitInfo.collider.transform != collider.transform && hitInfo.collider.transform != base.transform)
				{
					flag7 = true;
				}
				if (!flag7)
				{
					num = num2;
					transform = collider.transform;
					physGrabObject = physGrabObject2;
					rigidbody = highestParentWithRigidbody.GetComponent<Rigidbody>();
					transform2 = highestParentWithRigidbody;
					colliderID = component.colliderID;
					flag2 = flag3;
					enemyParent = enemyParent2;
					playerTumble = playerTumble2;
					flag = true;
				}
			}
		}
		if (flag)
		{
			playerTumbleTarget = playerTumble;
			playerAvatarTarget = null;
			targetIsPlayer = false;
			targetIsEnemy = false;
			targetIsLocalPlayer = false;
			magnetTarget = transform;
			magnetTargetPhysGrabObject = physGrabObject;
			magnetTargetRigidbody = rigidbody;
			NewRayHitPoint(transform.position, transform2.GetComponent<PhotonView>().ViewID, colliderID, transform2);
			attachPoint = rayHitPosition;
			targetIsEnemy = flag2;
			enemyTarget = enemyParent;
		}
		return flag;
	}

	private void FindBeamAttachPosition()
	{
		if (!magnetTarget)
		{
			return;
		}
		for (int i = 0; i < 6; i++)
		{
			float num = 0.5f;
			Vector3 vector = new Vector3(UnityEngine.Random.Range(0f - num, num), UnityEngine.Random.Range(0f - num, num), UnityEngine.Random.Range(0f - num, num));
			if (Physics.Raycast(base.transform.position, magnetTarget.position - base.transform.position + vector, out var hitInfo, 1f, SemiFunc.LayerMaskGetPhysGrabObject()))
			{
				Transform highestParentWithRigidbody = GetHighestParentWithRigidbody(hitInfo.collider.transform);
				PhysGrabObjectCollider component = hitInfo.collider.transform.GetComponent<PhysGrabObjectCollider>();
				if ((bool)component && highestParentWithRigidbody == magnetTargetPhysGrabObject.transform)
				{
					Vector3 normalized = (base.transform.position - hitInfo.point).normalized;
					NewRayHitPoint(hitInfo.point, highestParentWithRigidbody.GetComponent<PhotonView>().ViewID, component.colliderID, highestParentWithRigidbody);
					Vector3 position = hitInfo.point + normalized * 0.5f;
					attachPoint = magnetTarget.InverseTransformPoint(position);
					attachPointFound = true;
				}
			}
		}
	}

	public void SetTumbleTarget(PlayerTumble _tumble)
	{
		if (!SemiFunc.IsMultiplayer())
		{
			SetTumbleTargetRPC(_tumble.photonView.ViewID);
		}
		else if (SemiFunc.IsMasterClient())
		{
			photonView.RPC("SetTumbleTargetRPC", RpcTarget.All, _tumble.photonView.ViewID);
		}
	}

	[PunRPC]
	public void SetTumbleTargetRPC(int _photonViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		PhotonView photonView = PhotonView.Find(_photonViewID);
		if ((bool)photonView)
		{
			PlayerTumble component = photonView.GetComponent<PlayerTumble>();
			if ((bool)component)
			{
				playerTumbleTarget = component;
			}
		}
	}
}
