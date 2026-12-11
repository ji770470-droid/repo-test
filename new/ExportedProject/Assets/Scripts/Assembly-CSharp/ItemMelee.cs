using System;
using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

public class ItemMelee : MonoBehaviour
{
	public enum State
	{
		Spawn = 0,
		Idle = 1,
		Swinging = 2,
		Broken = 3,
		Unequipped = 4
	}

	[HideInInspector]
	public State currentState;

	private bool stateStart = true;

	private float stateTimer;

	private float stateTimerMax;

	private bool isFixedUpdate;

	[Tooltip("Enable this if the item uses swing logic but shouldn't deal damage (no hurt collider)")]
	public bool swingLogicOnly;

	public bool useMeleeGrabLead = true;

	[Tooltip("Enable if this weapon uses battery/durability logic")]
	public bool usesBatteryLogic = true;

	[Tooltip("Enable if this weapon has a broken mesh to swap to when durability runs out")]
	public bool hasBrokenMesh = true;

	public float durabilityDrainOnEnemiesAndPVP = 5f;

	public float hitFreeze = 0.2f;

	public float hitFreezeDelay;

	public float cameraImpactMultiplier = 1f;

	public float swingDetectSpeedMultiplier = 1f;

	[Tooltip("Force applied when using scroll wheel to swing")]
	[FormerlySerializedAs("scrollRotateTorque")]
	public float scrollSwingForce = 5f;

	[Tooltip("Forces the weapon to maintain a specific orientation while held")]
	public bool usesForceRotation = true;

	[Tooltip("Forward/backward tilt angle of the weapon when held")]
	public float forwardTilt = 45f;

	[Tooltip("Enable automatic weapon rotation based on swing direction")]
	public bool turnWeapon = true;

	public bool customTorqueStrength;

	public float torqueStrength = 0.4f;

	public bool symmetricalSides = true;

	[Tooltip("Y rotation angle where the hitting edge is facing forward")]
	public float hittingSideAngle;

	[Tooltip("How fast the weapon rotates to follow swing direction")]
	public float turnWeaponStrength = 5f;

	[Tooltip("Custom Y rotation when turnWeapon is disabled")]
	public Quaternion customRotation = Quaternion.identity;

	[Tooltip("Additional orientation offset (X, Y, Z) applied to the weapon")]
	public Vector3 orientationOffset = Vector3.zero;

	[Tooltip("Extra Y rotation degrees applied only to the hard-set resting pose on unequip")]
	public float unequipYRotationOffset;

	public Sound soundSwingLoop;

	public Sound soundSwing;

	public Sound soundHit;

	public Sound soundDink;

	public ParticleSystem particleSystemSwing;

	public ParticleSystem particleSystemDink;

	public UnityEvent onHit;

	private float durabilityDrain = 2.5f;

	private HurtCollider hurtCollider;

	private Transform hurtColliderTransform;

	private Transform hurtColliderRotation;

	private PhysGrabObjectImpactDetector physGrabObjectImpactDetector;

	private PhysGrabObject physGrabObject;

	private Rigidbody rb;

	private float hitBoxTimer = 0.1f;

	private Vector3 prevPosition;

	private float prevPosDistance;

	private float prevPosUpdateTimer;

	private Transform swingPoint;

	private Quaternion swingDirection;

	private PlayerAvatar playerAvatar;

	private float hitSoundDelayTimer;

	private ParticleSystem particleSystem;

	private ParticleSystem particleSystemGroundHit;

	private PhotonView photonView;

	private float swingPitch = 1f;

	private float swingPitchTarget;

	private Vector3 swingLoopPrevPos;

	private Quaternion swingLoopPrevRot;

	private float swingLoopSpeed;

	private float swingRotationSpeed;

	private float distanceCheckTimer;

	private ItemBattery itemBattery;

	private Vector3 swingStartDirection = Vector3.zero;

	private Transform forceGrabPoint;

	private float targetTurnAngle;

	private float currentTurnAngle;

	private Quaternion currentYRotation;

	private float durabilityLossCooldown;

	private Transform meshHealthy;

	private Transform meshBroken;

	private float newSwingCooldown;

	private float swingDisableTimer;

	private float forceSwingTimer;

	private bool newSwing;

	private float hitTimer;

	private ItemEquippable itemEquippable;

	private float hitCooldown;

	private float groundHitCooldown;

	private float groundHitSoundTimer;

	private float grabbedTimer;

	private float enemyOrPVPDurabilityLossCooldown;

	private float scrollRotateUpCooldown;

	private float scrollRotateDownCooldown;

	private float scrollSwingTimer;

	private int scrollSwingDirection;

	private Vector3 scrollSwingAxis = Vector3.zero;

	private bool scrollSwingPhaseTwo;

	private bool wasUnequipping;

	private PlayerAvatar playerAvatarUnequipped;

	private bool playerAvatarUnequippedGet;

	private float wasOwnerUnequipTimer;

	private bool wasGrabbed;

	private Vector3 grabberPrevPos;

	private Vector3 grabPointPrevPos;

	private float spinAccumulator;

	private Vector3 spinPrevUp;

	private Vector3 spinPrevPos;

	private Vector3 spinSwingDir;

	private float spinDirTimer;

	private float lastSwingSoundTime;

	private float swingFeedbackCooldownTimer;

	private float dinkCooldown;

	private PhysGrabObject dinkIgnoreTarget;

	private float dinkIgnoreTargetTimer;

	private Dictionary<PlayerAvatar, float> dinkIgnorePlayerTimers = new Dictionary<PlayerAvatar, float>();

	private List<PlayerAvatar> dinkIgnorePlayersBuffer = new List<PlayerAvatar>();

	private void Start()
	{
		rb = GetComponent<Rigidbody>();
		physGrabObjectImpactDetector = GetComponent<PhysGrabObjectImpactDetector>();
		swingPoint = base.transform.Find("Swing Point");
		swingLoopPrevPos = swingPoint.position;
		swingLoopPrevRot = swingPoint.rotation;
		spinPrevUp = swingPoint.up;
		spinPrevPos = swingPoint.position;
		physGrabObject = GetComponent<PhysGrabObject>();
		particleSystem = base.transform.Find("Particles").GetComponent<ParticleSystem>();
		photonView = GetComponent<PhotonView>();
		forceGrabPoint = base.transform.Find("Force Grab Point");
		itemEquippable = GetComponent<ItemEquippable>();
		if (usesBatteryLogic)
		{
			itemBattery = GetComponent<ItemBattery>();
		}
		if (!swingLogicOnly)
		{
			hurtColliderTransform = GetComponentInChildren<HurtCollider>().transform;
			hurtCollider = GetComponentInChildren<HurtCollider>();
			hurtCollider.addRuckusOnPhysHit = true;
			hurtColliderRotation = base.transform.Find("Hurt Collider Rotation");
			hurtColliderTransform.gameObject.SetActive(value: false);
			particleSystemGroundHit = base.transform.Find("Particles Ground Hit").GetComponent<ParticleSystem>();
			if (hasBrokenMesh)
			{
				meshHealthy = base.transform.Find("Mesh Healthy");
				meshBroken = base.transform.Find("Mesh Broken");
			}
			if (SemiFunc.RunIsArena() || SemiFunc.RunIsShop())
			{
				HurtCollider component = hurtColliderTransform.GetComponent<HurtCollider>();
				component.playerDamage = component.enemyDamage;
			}
		}
		rb.mass = 0.1f;
	}

	private void Update()
	{
		if (LevelGenerator.Instance.Generated)
		{
			if (swingFeedbackCooldownTimer > 0f)
			{
				swingFeedbackCooldownTimer = Mathf.Max(0f, swingFeedbackCooldownTimer - Time.deltaTime);
			}
			if (physGrabObject.grabbed && physGrabObject.playerGrabbing.Count > 0)
			{
				Vector3 position = physGrabObject.playerGrabbing[0].playerAvatar.PlayerVisionTarget.VisionTransform.position;
				Vector3 vector = swingPoint.position - position;
				Vector3 vector2 = swingLoopPrevPos - grabberPrevPos;
				swingLoopSpeed = Vector3.Distance(vector, vector2) / Mathf.Max(Time.deltaTime, 0.001f);
				grabberPrevPos = position;
			}
			else
			{
				swingLoopSpeed = Vector3.Distance(swingPoint.position, swingLoopPrevPos) / Mathf.Max(Time.deltaTime, 0.001f);
			}
			swingLoopPrevPos = swingPoint.position;
			swingRotationSpeed = Quaternion.Angle(swingLoopPrevRot, swingPoint.rotation) / Mathf.Max(Time.deltaTime, 0.001f);
			swingLoopPrevRot = swingPoint.rotation;
			if (!swingLogicOnly)
			{
				bool playing = hurtColliderTransform.gameObject.activeSelf && swingLoopSpeed > 3f;
				float volumeMultiplier = Mathf.Lerp(0f, 0.2f, Mathf.InverseLerp(3f, 20f, swingLoopSpeed));
				soundSwingLoop.PlayLoop(playing, 3f, 5f, swingPitch, volumeMultiplier);
				SpinSoundLogic();
				HitFreezeTick();
				HurtColliderIgnoreLocalPlayerLogic();
			}
			GrabbedTimerTick();
			EquipLogic();
			DinkIgnoreTick();
			StateMachine();
			if (stateTimer <= stateTimerMax)
			{
				stateTimer += Time.deltaTime;
			}
			if (newSwingCooldown > 0f)
			{
				newSwingCooldown -= Time.deltaTime;
			}
			if (swingDisableTimer > 0f)
			{
				swingDisableTimer -= Time.deltaTime;
			}
			if (forceSwingTimer > 0f)
			{
				forceSwingTimer -= Time.deltaTime;
			}
			if ((bool)physGrabObjectImpactDetector.currentCart && !physGrabObject.grabbed)
			{
				swingDisableTimer = 0.25f;
			}
		}
	}

	private void FixedUpdate()
	{
		if (!swingLogicOnly)
		{
			DisableHurtBoxWhenEquipping();
		}
		ScrollRotateLogic();
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			LowMassAngularDampingLogic();
			ReleaseTorqueLogic();
			isFixedUpdate = true;
			StateMachine();
			isFixedUpdate = false;
		}
	}

	private void StateMachine()
	{
		switch (currentState)
		{
		case State.Spawn:
			StateSpawn();
			break;
		case State.Idle:
			StateIdle();
			break;
		case State.Swinging:
			StateSwinging();
			break;
		case State.Broken:
			StateBroken();
			break;
		case State.Unequipped:
			StateUnequipped();
			break;
		}
	}

	public void StateSet(State _newState)
	{
		if (currentState != _newState && SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("StateSetRPC", RpcTarget.All, (int)_newState);
			}
			else
			{
				StateSetRPC((int)_newState);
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
				currentState = (State)_newState;
				stateStart = true;
				stateTimer = 0f;
			}
		}
	}

	public bool IsSwinging()
	{
		return currentState == State.Swinging;
	}

	public bool ForceSwingCanUse()
	{
		if (!swingLogicOnly && currentState != State.Broken && (bool)forceGrabPoint && (bool)swingPoint)
		{
			return hurtCollider;
		}
		return false;
	}

	public Transform ForceGrabPointGet()
	{
		return forceGrabPoint;
	}

	public Transform SwingPointGet()
	{
		return swingPoint;
	}

	public Vector3 SwingDirectionGet()
	{
		return swingDirection * Vector3.forward;
	}

	public Collider HurtColliderGet()
	{
		if (!hurtCollider)
		{
			return null;
		}
		return hurtCollider.GetComponent<Collider>();
	}

	public void ForceSwing(float _time = 0.2f)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && ForceSwingCanUse())
		{
			forceSwingTimer = Mathf.Max(forceSwingTimer, _time);
			swingDisableTimer = 0f;
			hurtCollider.ignoreLocalPlayer = false;
			StateSet(State.Swinging);
		}
	}

	public void OverrideSwingDisable(float _time = 0.1f)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			swingDisableTimer = Mathf.Max(swingDisableTimer, _time);
			forceSwingTimer = 0f;
			if (currentState == State.Swinging)
			{
				StateSet(State.Idle);
			}
		}
	}

	private void StateSpawn()
	{
		if (stateStart && !isFixedUpdate)
		{
			stateStart = false;
			stateTimerMax = 3f;
		}
		bool isEquipping = itemEquippable.isEquipping;
		if (!isFixedUpdate)
		{
			prevPosition = swingPoint.position;
			if (stateTimer >= stateTimerMax)
			{
				StateSet(State.Idle);
			}
		}
		if (isFixedUpdate)
		{
			RotatingPlayerLogic();
			GrabVerticalPositionOverride();
			TurnXYZLogic();
			if (!isEquipping)
			{
				PrevPositionUpdateLogic();
				GrabOverridesLogic();
				DistanceCheckLogic();
				TurnWeapon();
			}
		}
	}

	private void StateIdle()
	{
		if (stateStart && !isFixedUpdate)
		{
			stateStart = false;
			stateTimerMax = 999f;
			if (!swingLogicOnly)
			{
				hurtColliderTransform.gameObject.SetActive(value: false);
			}
			if ((bool)particleSystemSwing)
			{
				particleSystemSwing.Stop();
			}
			prevPosition = swingPoint.position;
		}
		bool isEquipping = itemEquippable.isEquipping;
		if (!isFixedUpdate)
		{
			TimersTick();
			if (!swingLogicOnly)
			{
				DisableHurtBoxWhenEquipping();
			}
			if (!isEquipping && usesBatteryLogic)
			{
				BatteryCheckLogic();
			}
		}
		if (isFixedUpdate)
		{
			RotatingPlayerLogic();
			GrabVerticalPositionOverride();
			TurnXYZLogic();
			if (!isEquipping)
			{
				PrevPositionUpdateLogic();
				GrabOverridesLogic();
				DistanceCheckLogic();
				TurnWeapon();
				SwingDetectionLogic();
			}
		}
	}

	private void StateSwinging()
	{
		if (stateStart && !isFixedUpdate)
		{
			stateStart = false;
			stateTimerMax = 0.2f;
			newSwing = true;
			if (!swingLogicOnly)
			{
				if ((bool)hurtCollider)
				{
					if (SemiFunc.RunIsArena() || SemiFunc.RunIsShop())
					{
						hurtCollider.playerDamage = hurtCollider.enemyDamage;
					}
					else
					{
						hurtCollider.playerDamage = 0;
					}
				}
				ActivateHitbox();
			}
		}
		bool isEquipping = itemEquippable.isEquipping;
		if (!isFixedUpdate)
		{
			TimersTick();
			if (!swingLogicOnly)
			{
				DisableHurtBoxWhenEquipping();
			}
			if (!isEquipping)
			{
				if (SemiFunc.IsMultiplayer() && !SemiFunc.IsMasterClient())
				{
					stateTimer = 0f;
				}
				if (usesBatteryLogic)
				{
					BatteryCheckLogic();
				}
				if (!swingLogicOnly)
				{
					SwingPitchLogic();
					HurtColliderRotationLogic();
					ActivateHitbox();
					HitBoxTimerLogic();
					DinkCheckLogic();
				}
				SwingDirectionCheckLogic();
			}
		}
		if (!isFixedUpdate)
		{
			return;
		}
		RotatingPlayerLogic();
		GrabVerticalPositionOverride();
		TurnXYZLogic();
		if (isEquipping)
		{
			return;
		}
		PrevPositionUpdateLogic();
		GrabOverridesLogic();
		DistanceCheckLogic();
		TurnWeapon();
		SwingDetectionLogic();
		if (stateTimer >= stateTimerMax && forceSwingTimer <= 0f)
		{
			if (!swingLogicOnly && hitBoxTimer <= 0f)
			{
				hurtColliderTransform.gameObject.SetActive(value: false);
			}
			if ((bool)particleSystemSwing)
			{
				particleSystemSwing.Stop();
			}
			StateSet(State.Idle);
		}
	}

	private void StateBroken()
	{
		if (stateStart && !isFixedUpdate)
		{
			stateStart = false;
			stateTimerMax = 999f;
			if (!swingLogicOnly)
			{
				hurtColliderTransform.gameObject.SetActive(value: false);
			}
			if ((bool)particleSystemSwing)
			{
				particleSystemSwing.Stop();
			}
		}
		if (!isFixedUpdate && SemiFunc.IsMasterClientOrSingleplayer() && usesBatteryLogic && itemBattery.batteryLife > 0f)
		{
			MeleeFix();
		}
		if (isFixedUpdate)
		{
			physGrabObject.OverrideExtraGrabStrengthDisable();
			physGrabObject.OverrideExtraTorqueStrengthDisable();
			physGrabObject.OverrideTorqueStrength(0.001f);
		}
	}

	private void StateUnequipped()
	{
		if (stateStart && !isFixedUpdate)
		{
			stateStart = false;
			stateTimerMax = 0.025f;
			if (!swingLogicOnly)
			{
				hurtColliderTransform.gameObject.SetActive(value: false);
			}
			if ((bool)particleSystemSwing)
			{
				particleSystemSwing.Stop();
			}
		}
		if (!isFixedUpdate && physGrabObject.playerGrabbing.Count > 0)
		{
			PhysGrabber physGrabber = physGrabObject.playerGrabbing[0];
			if ((bool)physGrabber)
			{
				physGrabber.OverrideGrabDistance(1.2f);
			}
		}
		if (isFixedUpdate)
		{
			GrabOverridesLogic();
			if (stateTimer >= stateTimerMax)
			{
				StateSet(State.Idle);
			}
		}
	}

	private void TimersTick()
	{
		if (hitCooldown > 0f)
		{
			hitCooldown -= Time.deltaTime;
		}
		if (enemyOrPVPDurabilityLossCooldown > 0f)
		{
			enemyOrPVPDurabilityLossCooldown -= Time.deltaTime;
		}
		if (groundHitCooldown > 0f)
		{
			groundHitCooldown -= Time.deltaTime;
		}
		if (groundHitSoundTimer > 0f)
		{
			groundHitSoundTimer -= Time.deltaTime;
		}
		if (hitSoundDelayTimer > 0f)
		{
			hitSoundDelayTimer -= Time.deltaTime;
		}
		if (durabilityLossCooldown > 0f)
		{
			durabilityLossCooldown -= Time.deltaTime;
		}
		if (hitTimer > 0f)
		{
			hitTimer -= Time.deltaTime;
		}
	}

	private void HitFreezeTick()
	{
		if (hitFreezeDelay > 0f)
		{
			hitFreezeDelay -= Time.deltaTime;
			if (hitFreezeDelay <= 0f)
			{
				physGrabObject.FreezeForces(hitFreeze, Vector3.zero, Vector3.zero);
			}
		}
	}

	private void GrabbedTimerTick()
	{
		if (grabbedTimer > 0f)
		{
			grabbedTimer -= Time.deltaTime;
		}
		if (!physGrabObject.grabbed)
		{
			return;
		}
		grabbedTimer = 1f;
		foreach (PhysGrabber item in physGrabObject.playerGrabbing)
		{
			item.OverrideDisableGrabLookAt(0.2f);
		}
	}

	private void EquipLogic()
	{
		if (itemEquippable.isEquipping)
		{
			newSwingCooldown = 0.1f;
		}
		else if (itemEquippable.isEquipped)
		{
			if (playerAvatarUnequippedGet)
			{
				playerAvatarUnequipped = itemEquippable.GetOwnerPlayerAvatar();
				playerAvatarUnequippedGet = false;
			}
		}
		else
		{
			playerAvatarUnequippedGet = true;
		}
		if (itemEquippable.isUnequipping)
		{
			if (!wasUnequipping)
			{
				if (currentState != State.Broken)
				{
					StateSet(State.Unequipped);
				}
				ResetForFreshUnequip();
				ApplyRestingRotation();
			}
			wasUnequipping = true;
		}
		else
		{
			wasUnequipping = false;
		}
	}

	private void ResetForFreshUnequip()
	{
		if ((bool)rb && !rb.isKinematic)
		{
			rb.linearVelocity = Vector3.zero;
			rb.angularVelocity = Vector3.zero;
		}
		scrollSwingTimer = 0f;
		scrollSwingDirection = 0;
		scrollSwingPhaseTwo = false;
		scrollSwingAxis = Vector3.zero;
		scrollRotateUpCooldown = 0f;
		scrollRotateDownCooldown = 0f;
		spinAccumulator = 0f;
		spinDirTimer = 0f;
		spinSwingDir = Vector3.zero;
		spinPrevUp = swingPoint.up;
		spinPrevPos = swingPoint.position;
		hitTimer = 0f;
		hitCooldown = 0f;
		groundHitCooldown = 0f;
		hitSoundDelayTimer = 0f;
		groundHitSoundTimer = 0f;
		enemyOrPVPDurabilityLossCooldown = 0f;
		durabilityLossCooldown = 0f;
		hitBoxTimer = 0f;
		dinkCooldown = 0f;
		DinkIgnoreClear();
		newSwingCooldown = 0.1f;
		newSwing = false;
		swingStartDirection = Vector3.zero;
		swingPitch = 1f;
		swingPitchTarget = 1f;
		swingLoopSpeed = 0f;
		swingRotationSpeed = 0f;
		swingLoopPrevPos = swingPoint.position;
		swingLoopPrevRot = swingPoint.rotation;
		currentTurnAngle = 0f;
		targetTurnAngle = 0f;
		currentYRotation = Quaternion.identity;
		prevPosition = swingPoint.position;
		prevPosUpdateTimer = 0f;
		prevPosDistance = 0f;
		distanceCheckTimer = 0f;
	}

	private void ApplyRestingRotation()
	{
		if (!usesForceRotation)
		{
			return;
		}
		Transform transform = null;
		if ((bool)playerAvatarUnequipped && (bool)playerAvatarUnequipped.localCamera)
		{
			transform = playerAvatarUnequipped.localCamera.transform;
		}
		else if ((bool)Camera.main)
		{
			transform = Camera.main.transform;
		}
		if (!transform)
		{
			return;
		}
		Quaternion quaternion = currentYRotation;
		Quaternion quaternion2;
		if (turnWeapon)
		{
			quaternion2 = Quaternion.Euler(forwardTilt, 0f, 0f);
		}
		else
		{
			quaternion2 = Quaternion.Euler(forwardTilt + orientationOffset.x, orientationOffset.y, orientationOffset.z);
			if (customRotation != Quaternion.identity)
			{
				quaternion = customRotation;
			}
		}
		quaternion *= Quaternion.Euler(0f, unequipYRotationOffset, 0f);
		Vector3 vector = quaternion * Vector3.forward;
		Vector3 vector2 = quaternion * Vector3.up;
		Vector3 direction = quaternion2 * vector;
		Vector3 direction2 = quaternion2 * vector2;
		Vector3 forward = transform.TransformDirection(direction);
		Vector3 upwards = transform.TransformDirection(direction2);
		Quaternion rotation = Quaternion.LookRotation(forward, upwards);
		physGrabObject.transform.rotation = rotation;
		rb.rotation = rotation;
		if (SemiFunc.IsMultiplayer())
		{
			if (SemiFunc.IsMasterClient())
			{
				physGrabObject.Teleport(physGrabObject.transform.position, rotation);
			}
		}
		else
		{
			physGrabObject.Teleport(physGrabObject.transform.position, rotation);
		}
	}

	[PunRPC]
	private void ApplyRestingRotationRPC(Quaternion _rotation, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.IsMasterClient() && SemiFunc.MasterOnlyRPC(_info) && (bool)physGrabObject)
		{
			physGrabObject.Teleport(physGrabObject.transform.position, _rotation);
		}
	}

	private void HitBoxTimerLogic()
	{
		if (stateTimer >= stateTimerMax && hitBoxTimer > 0f)
		{
			hitBoxTimer -= Time.deltaTime;
		}
	}

	private void LowMassAngularDampingLogic()
	{
		if (physGrabObject.grabbed && !rb.isKinematic && !(physGrabObject.massOriginal <= 0.001f) && !(Mathf.Clamp01(rb.mass / physGrabObject.massOriginal) >= 1f))
		{
			physGrabObject.OverrideAngularDrag(20f);
		}
	}

	private void ReleaseTorqueLogic()
	{
		if (!rb.isKinematic)
		{
			if (wasGrabbed && !physGrabObject.grabbed && swingLoopSpeed > 1f)
			{
				rb.angularVelocity = Vector3.zero;
				Vector3 normalized = (swingPoint.position - forceGrabPoint.position).normalized;
				Vector3 normalized2 = (swingPoint.position - swingLoopPrevPos).normalized;
				Vector3 normalized3 = Vector3.Cross(normalized, normalized2).normalized;
				rb.AddTorque(normalized3 * swingLoopSpeed * swingLoopSpeed * 0.2f, ForceMode.VelocityChange);
			}
			wasGrabbed = physGrabObject.grabbed;
		}
	}

	private void HurtColliderIgnoreLocalPlayerLogic()
	{
		if (grabbedTimer > 0f && (bool)hurtCollider)
		{
			if (physGrabObject.playerGrabbing.Count == 1 && physGrabObject.playerGrabbing[0].isLocal)
			{
				hurtCollider.ignoreLocalPlayer = true;
			}
			else
			{
				hurtCollider.ignoreLocalPlayer = false;
			}
		}
	}

	private void DisableHurtBoxWhenEquipping()
	{
		if (itemEquippable.isEquipping)
		{
			hurtColliderTransform.gameObject.SetActive(value: false);
			stateTimer = stateTimerMax;
			if ((bool)particleSystemSwing)
			{
				particleSystemSwing.Stop();
			}
		}
	}

	private void RotatingPlayerLogic()
	{
		foreach (PhysGrabber item in physGrabObject.playerGrabbing)
		{
			if (item.isLocal && item.isRotating)
			{
				item.OverrideMinimumGrabDistance(1.2f);
			}
		}
	}

	private void GrabVerticalPositionOverride()
	{
		float pos = -0.2f;
		physGrabObject.OverrideGrabVerticalPosition(pos);
	}

	private void TurnXYZLogic()
	{
		if (!usesForceRotation)
		{
			return;
		}
		bool flag = false;
		foreach (PhysGrabber item in physGrabObject.playerGrabbing)
		{
			if (item.isRotating)
			{
				flag = true;
				break;
			}
		}
		if (!flag)
		{
			Quaternion turnY = currentYRotation;
			Quaternion turnX = ((!turnWeapon) ? Quaternion.Euler(forwardTilt + orientationOffset.x, orientationOffset.y, orientationOffset.z) : Quaternion.Euler(forwardTilt, 0f, 0f));
			physGrabObject.TurnXYZ(turnX, turnY, Quaternion.identity);
		}
	}

	private void PrevPositionUpdateLogic()
	{
		if (prevPosUpdateTimer > 0.1f)
		{
			prevPosition = swingPoint.position;
			prevPosUpdateTimer = 0f;
		}
		else
		{
			prevPosUpdateTimer += Time.fixedDeltaTime;
		}
	}

	private void GrabOverridesLogic()
	{
		bool flag = false;
		foreach (PhysGrabber item in physGrabObject.playerGrabbing)
		{
			if (item.isRotating)
			{
				flag = true;
				break;
			}
		}
		float num = ((physGrabObject.massOriginal > 0.001f) ? Mathf.Clamp01(rb.mass / physGrabObject.massOriginal) : 1f);
		float num2 = MeleeStrengthScale(1f);
		bool flag2 = currentState == State.Swinging;
		float num3 = (flag2 ? MeleeStrengthScale(0.5f) : 1f);
		if (!flag && physGrabObject.playerGrabbing.Count > 0)
		{
			physGrabObject.OverrideKnockOutOfGrabDisable();
			float value = (17f + 42f * MeleeStrengthBonus(90f)) * num;
			physGrabObject.OverrideMinGrabStrength(value);
			physGrabObject.OverrideExtraGrabStrengthDisable();
			physGrabObject.OverrideExtraTorqueStrengthDisable();
			float num4 = (customTorqueStrength ? torqueStrength : 0.4f);
			physGrabObject.OverrideTorqueStrength(num4 * num * num2 * num3);
			physGrabObject.OverrideMaterial(SemiFunc.PhysicMaterialSlippery());
			if (!flag2)
			{
				float num5 = (num2 - 1f) * 6f;
				if (num5 > 0f)
				{
					physGrabObject.OverrideAngularDrag(num5);
				}
			}
		}
		if (flag)
		{
			physGrabObject.OverrideMinTorqueStrength(4f * num * num2);
		}
	}

	private float MeleeStrengthScale(float _maxBonus)
	{
		return 1f + _maxBonus * MeleeStrengthBonus(5f);
	}

	private float MeleeStrengthBonus(float _halfPoint)
	{
		if (physGrabObject.playerGrabbing.Count <= 0)
		{
			return 0f;
		}
		float grabStrength = physGrabObject.playerGrabbing[0].grabStrength;
		float num = Mathf.Max(0f, (grabStrength - 1f) / 0.2f);
		return num / (num + _halfPoint);
	}

	private void DistanceCheckLogic()
	{
		if (distanceCheckTimer > 0.1f)
		{
			prevPosDistance = Vector3.Distance(prevPosition, swingPoint.position) * 10f * rb.mass;
			distanceCheckTimer = 0f;
		}
		distanceCheckTimer += Time.fixedDeltaTime;
	}

	private void SwingDetectionLogic()
	{
		if (newSwingCooldown > 0f)
		{
			if (!rb.isKinematic)
			{
				rb.linearVelocity = Vector3.zero;
				rb.angularVelocity = Vector3.zero;
			}
		}
		else
		{
			if (swingDisableTimer > 0f)
			{
				return;
			}
			Vector3 vector = prevPosition - swingPoint.position;
			float num = 0.8f;
			if (!physGrabObject.grabbed)
			{
				num = 0.4f;
			}
			if (vector.magnitude > num * swingDetectSpeedMultiplier && swingPoint.position - prevPosition != Vector3.zero)
			{
				if (currentState == State.Idle)
				{
					swingDirection = Quaternion.LookRotation(swingPoint.position - prevPosition);
					StateSet(State.Swinging);
				}
				else if (currentState == State.Swinging)
				{
					stateTimer = 0f;
					swingDirection = Quaternion.LookRotation(swingPoint.position - prevPosition);
				}
			}
		}
	}

	private void BatteryCheckLogic()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && itemBattery.batteryLife <= 0f)
		{
			MeleeBreak();
		}
	}

	private void SwingPitchLogic()
	{
		float num = Mathf.Lerp(1f, 10f, Mathf.InverseLerp(3f, 20f, swingLoopSpeed));
		float num2 = 0f;
		if (physGrabObject.grabbed && physGrabObject.playerGrabbing.Count > 0)
		{
			Transform visionTransform = physGrabObject.playerGrabbing[0].playerAvatar.PlayerVisionTarget.VisionTransform;
			float value = Vector3.Angle(to: (swingPoint.position - visionTransform.position).normalized, from: visionTransform.forward);
			num2 = Mathf.InverseLerp(30f, 120f, value) * 5f;
		}
		float num3 = swingRotationSpeed * 0.005f;
		float num4 = Mathf.Clamp(num + num2 + num3, 1f, 10f);
		swingPitchTarget = num4 / Mathf.Max(soundSwingLoop.Pitch, 0.01f);
		swingPitch = Mathf.Lerp(swingPitch, swingPitchTarget, 10f * Time.deltaTime);
	}

	internal void SwingFeedback()
	{
		if (!(swingFeedbackCooldownTimer > 0f) && (bool)physGrabObject && physGrabObject.grabbedLocal && !physGrabObject.dead && !itemEquippable.isEquipped && !itemEquippable.isEquipping && !itemEquippable.isUnequipping && currentState != State.Broken)
		{
			float num = Mathf.Max(0f, cameraImpactMultiplier);
			GameDirector.instance.CameraShake.Shake(0.5f * num, 0.05f);
			GameDirector.instance.CameraImpact.Shake(1.5f * num, 0.05f);
			swingFeedbackCooldownTimer = 0.2f;
		}
	}

	private void SpinSoundLogic()
	{
		if (currentState != State.Swinging)
		{
			spinAccumulator = 0f;
			spinPrevUp = swingPoint.up;
			spinPrevPos = swingPoint.position;
			spinSwingDir = Vector3.zero;
			return;
		}
		Vector3 up = swingPoint.up;
		spinAccumulator += Vector3.Angle(spinPrevUp, up) * (MathF.PI / 180f);
		spinPrevUp = up;
		spinDirTimer += Time.deltaTime;
		if (spinDirTimer >= 0.1f)
		{
			Vector3 vector = swingPoint.position - spinPrevPos;
			spinPrevPos = swingPoint.position;
			float num = vector.magnitude / spinDirTimer;
			spinDirTimer = 0f;
			if (num > 2f)
			{
				Vector3 normalized = vector.normalized;
				if (spinSwingDir != Vector3.zero && Vector3.Dot(spinSwingDir, normalized) <= -0.4f)
				{
					if (Time.time - lastSwingSoundTime <= 0.3f)
					{
						float pitch = soundSwing.Pitch;
						soundSwing.Pitch = pitch * 2f + UnityEngine.Random.Range(-0.15f, 0.15f);
						soundSwing.Play(swingPoint);
						soundSwing.Pitch = pitch;
					}
					else
					{
						soundSwing.Play(swingPoint);
					}
					SwingFeedback();
					lastSwingSoundTime = Time.time;
					spinAccumulator = 0f;
				}
				spinSwingDir = normalized;
			}
		}
		if (spinAccumulator >= MathF.PI)
		{
			spinAccumulator -= MathF.PI;
			if (Time.time - lastSwingSoundTime <= 0.3f)
			{
				float pitch2 = soundSwing.Pitch;
				soundSwing.Pitch = pitch2 * 2f + UnityEngine.Random.Range(-0.15f, 0.15f);
				soundSwing.Play(swingPoint);
				soundSwing.Pitch = pitch2;
			}
			SwingFeedback();
			lastSwingSoundTime = Time.time;
		}
	}

	private void HurtColliderRotationLogic()
	{
		Vector3 vector = prevPosition - swingPoint.position;
		if (vector.magnitude > 0.1f)
		{
			hurtColliderRotation.LookAt(hurtColliderRotation.position - vector, Vector3.up);
			hurtColliderRotation.localEulerAngles = new Vector3(0f, hurtColliderRotation.localEulerAngles.y, 0f);
			hurtColliderRotation.localEulerAngles = new Vector3(0f, Mathf.Round(hurtColliderRotation.localEulerAngles.y / 90f) * 90f, 0f);
		}
	}

	private void SwingDirectionCheckLogic()
	{
		Vector3 vector = prevPosition - swingPoint.position;
		Vector3 normalized = swingStartDirection.normalized;
		Vector3 normalized2 = vector.normalized;
		float num = Vector3.Dot(normalized, normalized2);
		float num2 = 0.85f;
		if (!physGrabObject.grabbed)
		{
			num2 = 0.1f;
		}
		if (num > num2)
		{
			stateTimer = stateTimerMax;
		}
	}

	private void ScrollRotateLogic()
	{
		if (scrollRotateUpCooldown > 0f)
		{
			scrollRotateUpCooldown -= Time.fixedDeltaTime;
		}
		if (scrollRotateDownCooldown > 0f)
		{
			scrollRotateDownCooldown -= Time.fixedDeltaTime;
		}
		ScrollSwingAnimationTick();
		if (currentState == State.Spawn || currentState == State.Broken || itemEquippable.isEquipping || !physGrabObject.grabbedLocal)
		{
			return;
		}
		PhysGrabber physGrabber = null;
		foreach (PhysGrabber item in physGrabObject.playerGrabbing)
		{
			if (item.isLocal)
			{
				physGrabber = item;
				break;
			}
		}
		if (physGrabber == null)
		{
			return;
		}
		bool isPushingAndChangedRange = physGrabber.isPushingAndChangedRange;
		bool isPullingAndChangedRange = physGrabber.isPullingAndChangedRange;
		if ((isPushingAndChangedRange || isPullingAndChangedRange) && (!isPushingAndChangedRange || !(scrollRotateUpCooldown > 0f)) && (!isPullingAndChangedRange || !(scrollRotateDownCooldown > 0f)))
		{
			float num = 0.2f / MeleeStrengthScale(0.5f);
			if (isPushingAndChangedRange)
			{
				scrollRotateUpCooldown = num;
			}
			if (isPullingAndChangedRange)
			{
				scrollRotateDownCooldown = num;
			}
			Vector3 right = physGrabber.playerAvatar.localCamera.transform.right;
			int num2 = (isPushingAndChangedRange ? 1 : (-1));
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ScrollSwingStartRPC", RpcTarget.MasterClient, right, num2);
			}
			else
			{
				ScrollSwingStartRPC(right, num2);
			}
		}
	}

	private void ScrollSwingAnimationTick()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && !(scrollSwingTimer <= 0f))
		{
			scrollSwingTimer -= Time.fixedDeltaTime;
			if (!scrollSwingPhaseTwo && scrollSwingTimer <= 0.15f)
			{
				scrollSwingPhaseTwo = true;
				Vector3 vector = Vector3.Cross(scrollSwingAxis, (swingPoint.position - forceGrabPoint.position).normalized) * scrollSwingForce * MeleeStrengthScale(0.3f) * scrollSwingDirection;
				rb.AddForceAtPosition(vector * rb.mass, swingPoint.position, ForceMode.Impulse);
			}
			if (scrollSwingTimer <= 0f)
			{
				scrollSwingTimer = 0f;
				scrollSwingDirection = 0;
				scrollSwingPhaseTwo = false;
			}
		}
	}

	[PunRPC]
	private void ScrollSwingStartRPC(Vector3 _torqueAxis, int _direction, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (SemiFunc.IsMultiplayer())
		{
			PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonPlayer(_info.Sender);
			if (!playerAvatar || !physGrabObject.playerGrabbing.Contains(playerAvatar.physGrabber) || !SemiFunc.OwnerOnlyRPC(_info, playerAvatar.photonView))
			{
				return;
			}
		}
		if ((_direction == -1 || _direction == 1) && !float.IsNaN(_torqueAxis.sqrMagnitude) && !float.IsInfinity(_torqueAxis.sqrMagnitude) && !(_torqueAxis.sqrMagnitude > 1.01f))
		{
			scrollSwingTimer = 0.2f;
			scrollSwingDirection = _direction;
			scrollSwingAxis = _torqueAxis;
			scrollSwingPhaseTwo = false;
			Vector3 vector = Vector3.Cross(_torqueAxis, (swingPoint.position - forceGrabPoint.position).normalized) * scrollSwingForce * MeleeStrengthScale(0.3f) * -_direction;
			rb.AddForceAtPosition(vector * rb.mass, swingPoint.position, ForceMode.Impulse);
		}
	}

	private void TurnWeapon()
	{
		if (!usesForceRotation || !SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (customRotation != Quaternion.identity && !turnWeapon)
		{
			Quaternion turnX = Quaternion.Euler(forwardTilt + orientationOffset.x, orientationOffset.y, orientationOffset.z);
			physGrabObject.TurnXYZ(turnX, customRotation, Quaternion.identity);
		}
		if (!turnWeapon)
		{
			return;
		}
		if (physGrabObject.grabbed && !playerAvatar)
		{
			playerAvatar = physGrabObject.playerGrabbing[0].GetComponent<PlayerAvatar>();
			grabPointPrevPos = physGrabObject.playerGrabbing[0].physGrabPoint.position;
		}
		if (!physGrabObject.grabbed && (bool)playerAvatar)
		{
			playerAvatar = null;
		}
		if (!physGrabObject.grabbed || physGrabObject.playerGrabbing.Count <= 0)
		{
			return;
		}
		Transform visionTransform = physGrabObject.playerGrabbing[0].playerAvatar.PlayerVisionTarget.VisionTransform;
		Vector3 position = physGrabObject.playerGrabbing[0].physGrabPoint.position;
		Vector3 direction = position - grabPointPrevPos;
		grabPointPrevPos = position;
		if (direction.magnitude > 0.001f)
		{
			Vector3 vector = visionTransform.InverseTransformDirection(direction);
			Vector2 vector2 = new Vector2(vector.x, vector.y);
			if (vector2.magnitude > 0.001f)
			{
				vector2.Normalize();
				if (symmetricalSides)
				{
					if (Vector2.Dot(new Vector2(Mathf.Cos(currentTurnAngle * (MathF.PI / 180f)), Mathf.Sin(currentTurnAngle * (MathF.PI / 180f))), vector2) < 0f)
					{
						vector2 = -vector2;
					}
				}
				else if (vector2.y > 0f && Mathf.Abs(vector2.y) > Mathf.Abs(vector2.x))
				{
					vector2 = -vector2;
				}
				targetTurnAngle = Mathf.Atan2(vector2.y, vector2.x) * 57.29578f;
				if (!symmetricalSides)
				{
					targetTurnAngle -= hittingSideAngle;
				}
			}
		}
		float num = Mathf.Clamp01(swingLoopSpeed * 0.05f) * turnWeaponStrength;
		currentTurnAngle = Mathf.LerpAngle(currentTurnAngle, targetTurnAngle, Time.deltaTime * num);
		currentYRotation = Quaternion.Euler(0f, currentTurnAngle, 0f);
	}

	public void SwingHit()
	{
		if (!swingLogicOnly)
		{
			if (!SemiFunc.IsMultiplayer())
			{
				SwingHitRPC(_durabilityLoss: true);
				return;
			}
			photonView.RPC("SwingHitRPC", RpcTarget.All, true);
		}
	}

	public void EnemySwingHit()
	{
		if (!swingLogicOnly && enemyOrPVPDurabilityLossCooldown <= 0f)
		{
			if (!SemiFunc.IsMultiplayer())
			{
				EnemyOrPVPSwingHitRPC(_playerHit: false);
				return;
			}
			photonView.RPC("EnemyOrPVPSwingHitRPC", RpcTarget.All, false);
		}
	}

	public void PlayerSwingHit()
	{
		if (swingLogicOnly)
		{
			return;
		}
		PlayerDisarmCheck();
		if (enemyOrPVPDurabilityLossCooldown <= 0f)
		{
			if (!SemiFunc.IsMultiplayer())
			{
				EnemyOrPVPSwingHitRPC(_playerHit: true);
				return;
			}
			photonView.RPC("EnemyOrPVPSwingHitRPC", RpcTarget.All, true);
		}
	}

	private void PlayerDisarmCheck()
	{
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarLocal();
		if ((bool)playerAvatar && (bool)playerAvatar.physGrabber && playerAvatar.physGrabber.grabbed)
		{
			PhysGrabObject grabbedPhysGrabObject = playerAvatar.physGrabber.grabbedPhysGrabObject;
			if ((bool)grabbedPhysGrabObject && grabbedPhysGrabObject.isMelee && !(grabbedPhysGrabObject == physGrabObject))
			{
				playerAvatar.physGrabber.OverrideGrabRelease(grabbedPhysGrabObject.photonView.ViewID, 0.2f);
				playerAvatar.physGrabber.OverrideGrabDisable(0.2f);
			}
		}
	}

	[PunRPC]
	public void EnemyOrPVPSwingHitRPC(bool _playerHit)
	{
		if (!usesBatteryLogic)
		{
			return;
		}
		if (_playerHit)
		{
			if (SemiFunc.RunIsArena() || SemiFunc.RunIsShop())
			{
				itemBattery.batteryLife -= durabilityDrainOnEnemiesAndPVP;
				itemBattery.TriggerSmallBatteryDeduction();
			}
		}
		else
		{
			itemBattery.batteryLife -= durabilityDrainOnEnemiesAndPVP;
			itemBattery.TriggerSmallBatteryDeduction();
		}
		enemyOrPVPDurabilityLossCooldown = 0.1f;
	}

	[PunRPC]
	public void SwingHitRPC(bool _durabilityLoss)
	{
		bool flag = false;
		if (_durabilityLoss)
		{
			if (hitCooldown > 0f || hitSoundDelayTimer > 0f)
			{
				return;
			}
			hitSoundDelayTimer = 0.1f;
			hitCooldown = 0.2f;
		}
		else
		{
			if (groundHitCooldown > 0f || groundHitSoundTimer > 0f)
			{
				return;
			}
			groundHitCooldown = 0.2f;
			groundHitSoundTimer = 0.1f;
			flag = true;
		}
		if (!flag)
		{
			soundHit.Pitch = 1f;
			soundHit.Play(swingPoint);
			particleSystem.Play();
		}
		else
		{
			soundHit.Pitch = 2f;
			soundHit.Play(swingPoint, 0.5f);
			particleSystemGroundHit.Play();
		}
		if (physGrabObject.grabbed && !rb.isKinematic)
		{
			rb.linearVelocity = Vector3.zero;
			rb.angularVelocity = Vector3.zero;
		}
		if (hitBoxTimer > 0.05f)
		{
			hitBoxTimer = 0.05f;
		}
		hitTimer = 0.2f;
		if ((SemiFunc.IsMasterClientOrSingleplayer() & _durabilityLoss) && usesBatteryLogic && durabilityLossCooldown <= 0f && SemiFunc.RunIsLevel())
		{
			itemBattery.batteryLife -= durabilityDrain;
			itemBattery.TriggerSmallBatteryDeduction();
			durabilityLossCooldown = 0.1f;
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && hitFreeze > 0f && !flag)
		{
			hitFreezeDelay = 0.06f;
		}
		if (onHit != null)
		{
			onHit.Invoke();
		}
		GameDirector.instance.CameraShake.ShakeDistance(flag ? 1f : 2f, 3f, 10f, swingPoint.position, 0.1f);
		GameDirector.instance.CameraImpact.ShakeDistance(5f * cameraImpactMultiplier, 3f, 10f, swingPoint.position, 0.1f);
	}

	public void GroundHit()
	{
		if (!swingLogicOnly && !(hitTimer > 0f) && !(hitBoxTimer <= 0f))
		{
			if (!SemiFunc.IsMultiplayer())
			{
				SwingHitRPC(_durabilityLoss: false);
				return;
			}
			photonView.RPC("SwingHitRPC", RpcTarget.All, false);
		}
	}

	private void DinkCheckLogic()
	{
		if (swingLogicOnly || currentState != State.Swinging || dinkCooldown > 0f || !hurtCollider || !hurtColliderTransform.gameObject.activeSelf || !physGrabObject.grabbedLocal)
		{
			return;
		}
		BoxCollider component = hurtCollider.GetComponent<BoxCollider>();
		SphereCollider sphereCollider = (component ? null : hurtCollider.GetComponent<SphereCollider>());
		Collider collider = component;
		if (!collider)
		{
			collider = sphereCollider;
		}
		if (!collider)
		{
			return;
		}
		Collider[] array;
		if ((bool)component)
		{
			Vector3 center = hurtCollider.transform.TransformPoint(component.center);
			Vector3 vector = Vector3.Scale(hurtCollider.transform.lossyScale, component.size);
			array = Physics.OverlapBox(center, vector * 0.5f, hurtCollider.transform.rotation, SemiFunc.LayerMaskGetPhysGrabObject(), QueryTriggerInteraction.Collide);
		}
		else
		{
			Vector3 center2 = sphereCollider.bounds.center;
			float radius = hurtCollider.transform.lossyScale.x * sphereCollider.radius;
			array = Physics.OverlapSphere(center2, radius, SemiFunc.LayerMaskGetPhysGrabObject(), QueryTriggerInteraction.Collide);
		}
		Collider[] array2 = array;
		foreach (Collider collider2 in array2)
		{
			if (!collider2.CompareTag("Phys Grab Object"))
			{
				continue;
			}
			PhysGrabObject componentInParent = collider2.GetComponentInParent<PhysGrabObject>();
			if ((bool)componentInParent && !(componentInParent == physGrabObject) && componentInParent.isMelee && componentInParent.playerGrabbing.Count > 0)
			{
				Vector3 vector2 = collider.ClosestPoint(collider2.bounds.center);
				Vector3 vector3 = collider2.ClosestPoint(collider.bounds.center);
				Vector3 vector4 = (vector2 + vector3) * 0.5f;
				if (SemiFunc.IsMultiplayer())
				{
					photonView.RPC("DinkRPC", RpcTarget.All, componentInParent.photonView.ViewID, vector4);
				}
				else
				{
					DinkRPC(componentInParent.photonView.ViewID, vector4);
				}
				dinkCooldown = 0.2f;
				break;
			}
		}
	}

	[PunRPC]
	private void DinkRPC(int _targetViewID, Vector3 _contactPoint)
	{
		PhotonView photonView = PhotonView.Find(_targetViewID);
		if (!photonView)
		{
			return;
		}
		PhysGrabObject component = photonView.GetComponent<PhysGrabObject>();
		if (!component)
		{
			return;
		}
		ItemMelee component2 = photonView.GetComponent<ItemMelee>();
		if (dinkCooldown <= 0f)
		{
			GameDirector.instance.CameraShake.ShakeDistance(1f, 1f, 5f, _contactPoint, 0.08f);
			GameDirector.instance.CameraImpact.ShakeDistance(3f, 1f, 5f, _contactPoint, 0.05f);
		}
		DinkIgnoreClear();
		if ((bool)hurtCollider && !hurtCollider.ignoreObjects.Contains(component))
		{
			hurtCollider.ignoreObjects.Add(component);
		}
		dinkIgnoreTarget = component;
		DinkIgnorePlayersAdd(component, hurtCollider);
		dinkIgnoreTargetTimer = 0.2f;
		if ((bool)component2)
		{
			component2.DinkReceive(physGrabObject, _contactPoint);
		}
		if (soundDink != null)
		{
			soundDink.Play(_contactPoint);
		}
		if ((bool)particleSystemDink)
		{
			particleSystemDink.transform.position = _contactPoint;
			particleSystemDink.Play();
		}
		dinkCooldown = 0.2f;
		if (hitFreeze > 0f)
		{
			Vector3 vector = component.rb.position - physGrabObject.rb.position;
			if (vector.sqrMagnitude < 0.0001f)
			{
				vector = swingPoint.position - forceGrabPoint.position;
			}
			vector = vector.normalized;
			float num = 0.2f;
			float num2 = 0.8f;
			physGrabObject.rb.linearVelocity = Vector3.zero;
			physGrabObject.rb.angularVelocity = Vector3.zero;
			physGrabObject.FreezeForces(hitFreeze, -vector * num2, Vector3.zero);
			component.FreezeForces(hitFreeze, vector * num, Vector3.zero);
		}
	}

	internal void DinkReceive(PhysGrabObject _attackerObj, Vector3 _contactPoint)
	{
		bool num = dinkCooldown > 0f;
		DinkIgnoreClear();
		if ((bool)hurtCollider && !hurtCollider.ignoreObjects.Contains(_attackerObj))
		{
			hurtCollider.ignoreObjects.Add(_attackerObj);
		}
		dinkIgnoreTarget = _attackerObj;
		DinkIgnorePlayersAdd(_attackerObj, hurtCollider);
		dinkIgnoreTargetTimer = 0.2f;
		if (!num)
		{
			dinkCooldown = 0.2f;
			StartCoroutine(DinkReceivePlayDelayed(_contactPoint));
		}
	}

	private IEnumerator DinkReceivePlayDelayed(Vector3 _contactPoint)
	{
		yield return new WaitForSeconds(0.2f);
		if (soundDink != null)
		{
			soundDink.Play(_contactPoint);
		}
		if ((bool)particleSystemDink)
		{
			particleSystemDink.transform.position = _contactPoint;
			particleSystemDink.Play();
		}
	}

	private void DinkIgnorePlayersAdd(PhysGrabObject _obj, HurtCollider _hurtCollider)
	{
		if (!_hurtCollider)
		{
			return;
		}
		foreach (PhysGrabber item in _obj.playerGrabbing)
		{
			PlayerAvatar playerAvatar = item.playerAvatar;
			if ((bool)playerAvatar)
			{
				if (!_hurtCollider.ignorePlayers.Contains(playerAvatar))
				{
					_hurtCollider.ignorePlayers.Add(playerAvatar);
				}
				dinkIgnorePlayerTimers[playerAvatar] = 0.2f;
			}
		}
	}

	private void DinkIgnoreTick()
	{
		if (dinkCooldown > 0f)
		{
			dinkCooldown -= Time.deltaTime;
		}
		if (dinkIgnoreTargetTimer > 0f)
		{
			dinkIgnoreTargetTimer -= Time.deltaTime;
			if (dinkIgnoreTargetTimer <= 0f)
			{
				if ((bool)dinkIgnoreTarget && (bool)hurtCollider)
				{
					hurtCollider.ignoreObjects.Remove(dinkIgnoreTarget);
				}
				dinkIgnoreTarget = null;
				dinkIgnoreTargetTimer = 0f;
			}
		}
		if (dinkIgnorePlayerTimers.Count <= 0)
		{
			return;
		}
		dinkIgnorePlayersBuffer.Clear();
		foreach (PlayerAvatar key in dinkIgnorePlayerTimers.Keys)
		{
			dinkIgnorePlayersBuffer.Add(key);
		}
		foreach (PlayerAvatar item in dinkIgnorePlayersBuffer)
		{
			dinkIgnorePlayerTimers[item] -= Time.deltaTime;
			if (dinkIgnorePlayerTimers[item] <= 0f)
			{
				dinkIgnorePlayerTimers.Remove(item);
				if ((bool)item && (bool)hurtCollider)
				{
					hurtCollider.ignorePlayers.Remove(item);
				}
			}
		}
	}

	private void DinkIgnoreClear()
	{
		if ((bool)dinkIgnoreTarget)
		{
			if ((bool)hurtCollider)
			{
				hurtCollider.ignoreObjects.Remove(dinkIgnoreTarget);
			}
			dinkIgnoreTarget = null;
		}
		if ((bool)hurtCollider)
		{
			foreach (PlayerAvatar key in dinkIgnorePlayerTimers.Keys)
			{
				if ((bool)key)
				{
					hurtCollider.ignorePlayers.Remove(key);
				}
			}
		}
		dinkIgnorePlayerTimers.Clear();
		dinkIgnoreTargetTimer = 0f;
	}

	private void MeleeBreak()
	{
		if (usesBatteryLogic && currentState != State.Broken)
		{
			if (!SemiFunc.IsMultiplayer())
			{
				MeleeBreakRPC();
			}
			else if (SemiFunc.IsMasterClient())
			{
				photonView.RPC("MeleeBreakRPC", RpcTarget.All);
			}
		}
	}

	[PunRPC]
	public void MeleeBreakRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && currentState != State.Broken)
		{
			particleSystem.Play();
			physGrabObject.isMelee = false;
			physGrabObject.forceGrabPoint = null;
			if ((bool)itemBattery)
			{
				itemBattery.BatteryToggle(toggle: false);
			}
			if (!swingLogicOnly)
			{
				hurtColliderTransform.gameObject.SetActive(value: false);
			}
			if ((bool)particleSystemSwing)
			{
				particleSystemSwing.transform.SetParent(null);
				ParticleSystem.MainModule main = particleSystemSwing.main;
				main.stopAction = ParticleSystemStopAction.Destroy;
				particleSystemSwing.Stop();
				particleSystemSwing = null;
			}
			if (hasBrokenMesh)
			{
				meshHealthy.gameObject.SetActive(value: false);
				meshBroken.gameObject.SetActive(value: true);
			}
			GameDirector.instance.CameraShake.ShakeDistance(1f, 1f, 5f, swingPoint.position, 0.1f);
			GameDirector.instance.CameraImpact.ShakeDistance(2f, 1f, 5f, swingPoint.position, 0.05f);
			currentState = State.Broken;
			stateStart = true;
			stateTimer = 0f;
		}
	}

	private void MeleeFix()
	{
		if (usesBatteryLogic && currentState == State.Broken)
		{
			if (!SemiFunc.IsMultiplayer())
			{
				MeleeFixRPC();
			}
			else if (SemiFunc.IsMasterClient())
			{
				photonView.RPC("MeleeFixRPC", RpcTarget.All);
			}
		}
	}

	[PunRPC]
	public void MeleeFixRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && currentState == State.Broken)
		{
			particleSystem.Play();
			physGrabObject.isMelee = true;
			physGrabObject.forceGrabPoint = forceGrabPoint;
			if ((bool)itemBattery)
			{
				itemBattery.BatteryToggle(toggle: true);
			}
			if (hasBrokenMesh)
			{
				meshHealthy.gameObject.SetActive(value: true);
				meshBroken.gameObject.SetActive(value: false);
			}
			currentState = State.Idle;
			stateStart = true;
			stateTimer = 0f;
		}
	}

	public void ActivateHitbox()
	{
		if (swingLogicOnly || hitTimer > 0f)
		{
			return;
		}
		if (newSwing)
		{
			soundSwing.Play(swingPoint);
			SwingFeedback();
			lastSwingSoundTime = Time.time;
			spinAccumulator = 0f;
			if ((bool)swingPoint)
			{
				swingStartDirection = swingPoint.position - prevPosition;
			}
			hitBoxTimer = 0.2f;
			newSwing = false;
		}
		if ((bool)hurtColliderTransform)
		{
			hurtColliderTransform.gameObject.SetActive(value: true);
		}
		if ((bool)particleSystemSwing)
		{
			particleSystemSwing.Play();
		}
	}
}
