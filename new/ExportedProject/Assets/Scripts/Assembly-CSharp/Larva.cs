using System;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

[DefaultExecutionOrder(20)]
public class Larva : MonoBehaviourPunCallbacks
{
	public enum State
	{
		Spawn = 0,
		Idle = 1,
		Targeting = 2,
		JumpCharge = 3,
		Jump = 4,
		JumpLand = 5,
		LungeTell = 6,
		Lunge = 7,
		Puke = 8,
		Recover = 9,
		Held = 10,
		Hurt = 11,
		HeldPuke = 12,
		Dormant = 13
	}

	[Header("References")]
	public PhysGrabObject physGrabObject;

	public PhysGrabObjectImpactDetector impactDetector;

	public NotValuableObject health;

	public Rigidbody rb;

	public BotSystemSpringPoseAnimator botLimb;

	public BotSystemSpringPoseAnimatorPose idlePose;

	public BotSystemSpringPoseAnimatorPose jumpChargePose;

	public BotSystemSpringPoseAnimatorPose jumpPose;

	public SemiPuke semiPuke;

	public Transform mouthTransform;

	public Transform visionTransform;

	public Transform groundCheckTransform;

	public Transform headTransform;

	[Header("Sounds")]
	public Sound soundNotice;

	public Sound soundJump;

	public Sound soundLand;

	public Sound soundLungeTell;

	public Sound soundLunge;

	public Sound soundHurt;

	public Sound soundDestroy;

	public Sound soundDestroySplat;

	public Sound soundHeldPanicLoop;

	[Header("Gnome Sounds")]
	public Sound soundGnomeNotice;

	public Sound soundGnomeJump;

	public Sound soundGnomeLand;

	public Sound soundGnomeLungeTell;

	public Sound soundGnomeLunge;

	public Sound soundGnomeHurt;

	public Sound soundGnomeDestroy;

	public float soundGnomePitch = 3f;

	public float soundGnomePitchRandom = 0.5f;

	[Header("Sound Pitch")]
	public float soundPitch = 5f;

	public float soundPitchRandom = 3f;

	public float soundBakedPitch = 10f;

	public float soundLoopPitchNoiseSpeed = 3.5f;

	[Header("Particles")]
	public ParticleSystem movementSquirtParticles;

	public LarvaPukeDeathParticles deathPukeParticles;

	public int jumpSquirtParticleCount = 3;

	public int landSquirtParticleCount = 4;

	public float movementSquirtUpward = 0.3f;

	public float movementSquirtGroundOffset = 0.05f;

	[Header("Roam")]
	public float spawnRadius = 4f;

	public float idleHopDelayMin = 0.8f;

	public float idleHopDelayMax = 2.1f;

	public float jumpChargeTime = 1f;

	public float jumpChargeYawDamping = 8f;

	public float jumpHorizontalVelocity = 3.6f;

	public float jumpUpVelocity = 4.8f;

	public float jumpAngularVelocity = 1.3f;

	public float jumpMaximumTime = 1.5f;

	public float jumpLandTime = 0.2f;

	[Header("Dormancy")]
	public float dormantCheckTime = 5f;

	[Header("Player Lunge")]
	public float visionRange = 8f;

	public float visionCheckTime = 0.16f;

	public float attackCooldownOnSpawn = 1f;

	public float attackCooldownAfterAttack = 1f;

	public float targetAttackDelayTimeMin = 1f;

	public float targetAttackDelayTimeMax = 60f;

	public float targetLookTime = 1.2f;

	public float targetLookFacingAngle = 22f;

	public float lungeTellTime = 0.32f;

	public float lungeHorizontalVelocity = 8.5f;

	public float lungeUpVelocity = 2.4f;

	public float lungeAngularVelocity = 2f;

	public float lungePukeDelay = 0.22f;

	public float pukeTime = 1.15f;

	public float pukeRecoil = 300f;

	public float pukeRandomTorque = 65f;

	public float recoverTime = 0.45f;

	public float turnTorque = 7f;

	public float turnTorqueMaximum = 45f;

	[Header("Player Look")]
	public float playerLookYawMaximum = 60f;

	public float playerLookPitchUpMaximum = 30f;

	public float playerLookPitchDownMaximum = 20f;

	public float playerLookSmoothTime = 0.1f;

	public float playerLookMaximumSpeed = 420f;

	[Header("Attack Tell")]
	public float lungeTellSpringSpeed = 38f;

	public float lungeTellSpringDamping = 0.18f;

	public float lungeTellSlitherForce = 1.9f;

	public float lungeTellSlitherScale = 1.35f;

	public float lungeTellSlitherAxisUp = 0.28f;

	[Header("Jump Jelly")]
	public float jumpPoseExaggeration = 1.6f;

	public float jumpJellySpringSpeed = 24f;

	public float jumpJellySpringDamping = 0.4f;

	public float jumpJellyPulseTime = 0.16f;

	public float jumpJellyForceMin = 1.1f;

	public float jumpJellyForceMax = 2f;

	public float jumpJellyAxisUp = 0.38f;

	public float jumpJellyLandForceMin = 0.75f;

	public float jumpJellyLandForceMax = 1.4f;

	[Header("Ground")]
	public LayerMask groundMask;

	public float groundRadius = 0.31f;

	public float groundedContactNormalMinimum = 0.25f;

	public float groundedRefreshTime = 0.1f;

	public float groundedDisableAfterJump = 0.14f;

	[Header("Impact Damage")]
	public float impactDamageTime = 2f;

	[Header("Upright")]
	public float uprightTorque = 18f;

	public float uprightDamping = 4f;

	public float uprightTorqueMaximum = 24f;

	[Range(0f, 1f)]
	public float uprightAirMultiplier = 0.3f;

	[Header("Held Panic")]
	public float heldPanicChangeTimeMin = 0.11f;

	public float heldPanicChangeTimeMax = 0.18f;

	public float heldPanicTorqueMin = 45f;

	public float heldPanicTorqueMax = 80f;

	public float heldPanicForceMin = 2.5f;

	public float heldPanicForceMax = 5.5f;

	public float heldPanicAngularVelocityMaximum = 10f;

	public float heldPanicVisualChangeTimeMin = 0.22f;

	public float heldPanicVisualChangeTimeMax = 0.4f;

	public float heldPanicBoneForceMin = 18f;

	public float heldPanicBoneForceMax = 30f;

	public float heldPanicSpringSpeed = 8f;

	public float heldPanicSpringDamping = 0.32f;

	public float heldPanicPoseMotionSpeed = 1.35f;

	public float heldPanicSRootMultiplier = 0.55f;

	public float heldPanicSMiddleMultiplier = 1.9f;

	public float heldPanicSTipMultiplier = 2.8f;

	public float heldPanicSPlaneMix = 0.6f;

	public float heldPanicSoundFadeSpeed = 20f;

	public float heldPukeDelayMin = 0.35f;

	public float heldPukeDelayMax = 0.9f;

	public float heldPukeBurstTimeMin = 0.18f;

	public float heldPukeBurstTimeMax = 0.42f;

	[Header("BotLimb Poses")]
	public float idlePoseBlendTime = 0.3f;

	public float jumpPoseBlendTime = 0.16f;

	public float idlePoseMotionSpeed = 1f;

	public float targetLookPoseMotionSpeed = 0.55f;

	public float jumpChargeSquirmPoseMotionSpeed = 0.25f;

	public float lungeTellPoseMotionSpeed = 2.4f;

	public float jumpPoseMotionSpeed = 1.35f;

	public float hurtTime = 0.5f;

	public float hurtSpringForceMin = 0.8f;

	public float hurtSpringForceMax = 2.2f;

	public float hurtSpringSpeed = 32f;

	public float hurtSpringDamping = 0.45f;

	[HideInInspector]
	public State currentState;

	[HideInInspector]
	public Vector3 spawnPosition;

	private readonly Collider[] groundColliders = new Collider[16];

	private PlayerAvatar playerTarget;

	private int playerTargetViewID;

	private Vector3 hopTargetPosition;

	private Vector3 playerTargetPosition;

	private float stateTimer;

	private float stateTimerMax;

	private float stateGroundedTimer;

	private float attackCooldownTimer;

	private float visionCheckTimer;

	private float impactDamageTimer;

	private float groundedTimer;

	private float groundedDisableTimer;

	private float dormantCheckTimer;

	private float movementSquirtLandCooldownTimer;

	private float movementLandTimer;

	private float playerLookYaw;

	private float playerLookYawVelocity;

	private float playerLookPitch;

	private float playerLookPitchVelocity;

	private float heldPanicVisualTimer;

	private float heldPanicPhysicsTimer;

	private float soundLoopPitchNoiseOffset;

	private Vector3 heldPanicTorqueDirection;

	private Vector3 heldPanicForceDirection;

	private float heldPanicTorqueStrength;

	private float heldPanicForceStrength;

	private float heldPanicSPhase = 1f;

	private float heldPanicAngularVelocityOriginal = -1f;

	private bool stateImpulse = true;

	private Quaternion[] jumpChargePoseOriginalBoneRotations;

	private Quaternion[] jumpChargePoseOriginalIdleRotations;

	private float[] jumpChargePoseOriginalCurveOffsets;

	private float jumpChargePoseOriginalSpringSpeed;

	private float jumpChargePoseOriginalSpringDamping;

	private float jumpChargePoseOriginalIdleSpeed;

	private bool jumpChargePoseOriginalLoop;

	private bool jumpChargePoseOverrideApplied;

	private void Awake()
	{
		if (!physGrabObject)
		{
			physGrabObject = GetComponent<PhysGrabObject>();
		}
		if (!impactDetector)
		{
			impactDetector = GetComponent<PhysGrabObjectImpactDetector>();
		}
		if (!health)
		{
			health = GetComponent<NotValuableObject>();
		}
		if (!rb)
		{
			rb = GetComponent<Rigidbody>();
		}
		if (!groundCheckTransform)
		{
			groundCheckTransform = base.transform;
		}
		if (!visionTransform)
		{
			visionTransform = base.transform;
		}
		if (!mouthTransform)
		{
			mouthTransform = base.transform;
		}
		if (!headTransform && (bool)visionTransform)
		{
			headTransform = visionTransform.parent;
		}
		if (groundMask.value == 0)
		{
			groundMask = GroundMaskDefaultGet();
		}
		LarvaPoseSetup();
		soundLoopPitchNoiseOffset = Mathf.Abs(GetInstanceID() % 997);
		SoundPitchApply();
		spawnPosition = (rb ? rb.position : base.transform.position);
		playerTargetPosition = spawnPosition;
		currentState = State.Spawn;
		stateImpulse = true;
		stateTimer = 0f;
		stateTimerMax = 0f;
		AttackDelaySet(attackCooldownOnSpawn);
		if ((bool)impactDetector)
		{
			impactDetector.onAllBreaks.AddListener(BreakImpact);
			impactDetector.onHurtColliderHit.AddListener(HurtColliderHit);
			impactDetector.onDestroy.AddListener(DestroyEffectsPlay);
		}
		if ((bool)physGrabObject)
		{
			physGrabObject.OverrideIndestructible();
		}
	}

	private void Start()
	{
		StatePresentationApply(currentState, 0f);
	}

	private void Update()
	{
		DormancyTick();
		StateInterruptionTick();
		if (currentState == State.Dormant)
		{
			StateDormant();
			return;
		}
		ImpactDamageTick();
		TimersTick();
		StateMachine();
		MovementLandTick();
		HeldPanicTick();
		SoundLoopPitchTick();
		PoseMotionTick();
	}

	private void LateUpdate()
	{
		if (currentState != State.Dormant)
		{
			PlayerLookTick();
		}
	}

	private void FixedUpdate()
	{
		GroundedTick();
		ImpactDamageProtection();
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			HeldPanicPhysicsOverrideRestore();
		}
		else if (!rb || rb.isKinematic)
		{
			HeldPanicPhysicsOverrideRestore();
		}
		else if (currentState == State.Dormant)
		{
			HeldPanicPhysicsOverrideRestore();
		}
		else if (PhysGrabbed())
		{
			if (currentState == State.Held || currentState == State.HeldPuke)
			{
				HeldPanicPhysicsOverrideApply();
				StateHeldFixed();
			}
		}
		else
		{
			HeldPanicPhysicsOverrideRestore();
			UprightTorque();
			StateMachineFixed();
		}
	}

	public override void OnDisable()
	{
		base.OnDisable();
		HeldPanicAudioStop();
		if ((bool)semiPuke)
		{
			semiPuke.PukeStop();
		}
		HeldPanicPhysicsOverrideRestore();
		JumpChargePoseRestore();
	}

	private void OnDestroy()
	{
		HeldPanicAudioStop();
		if ((bool)semiPuke)
		{
			semiPuke.PukeStop();
		}
		HeldPanicPhysicsOverrideRestore();
		JumpChargePoseRestore();
		if ((bool)impactDetector)
		{
			impactDetector.onAllBreaks.RemoveListener(BreakImpact);
			impactDetector.onHurtColliderHit.RemoveListener(HurtColliderHit);
			impactDetector.onDestroy.RemoveListener(DestroyEffectsPlay);
		}
	}

	private void OnTriggerEnter(Collider _other)
	{
		HurtColliderTrigger(_other);
	}

	private void OnTriggerStay(Collider _other)
	{
		HurtColliderTrigger(_other);
	}

	private void OnCollisionEnter(Collision _collision)
	{
		GroundedCollisionRefresh(_collision);
	}

	private void OnCollisionStay(Collision _collision)
	{
		GroundedCollisionRefresh(_collision);
	}

	public override void OnPlayerEnteredRoom(Player _newPlayer)
	{
		if (PhotonNetwork.IsMasterClient && _newPlayer != null)
		{
			base.photonView.RPC("StateSnapshotRPC", _newPlayer, (int)currentState, stateTimer, stateTimerMax, spawnPosition, hopTargetPosition, playerTargetPosition, playerTargetViewID);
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
		case State.Targeting:
			StateTargeting();
			break;
		case State.JumpCharge:
			StateJumpCharge();
			break;
		case State.Jump:
			StateJump();
			break;
		case State.JumpLand:
			StateJumpLand();
			break;
		case State.LungeTell:
			StateLungeTell();
			break;
		case State.Lunge:
			StateLunge();
			break;
		case State.Puke:
			StatePuke();
			break;
		case State.Recover:
			StateRecover();
			break;
		case State.Held:
			StateHeld();
			break;
		case State.HeldPuke:
			StateHeldPuke();
			break;
		case State.Hurt:
			StateHurt();
			break;
		case State.Dormant:
			StateDormant();
			break;
		}
	}

	private void StateMachineFixed()
	{
		switch (currentState)
		{
		case State.JumpCharge:
			StateJumpChargeFixed();
			break;
		case State.Targeting:
			StateTargetingFixed();
			break;
		case State.LungeTell:
			StateLungeTellFixed();
			break;
		case State.Lunge:
			TargetFacingTorque(playerTargetPosition);
			break;
		case State.Puke:
			StatePukeFixed();
			break;
		case State.Jump:
		case State.JumpLand:
			break;
		}
	}

	private void StateSpawn()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			StatePresentationApply(currentState, 0f);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)rb && !rb.isKinematic && Grounded())
		{
			StateSet(State.Idle);
		}
	}

	private void StateDormant()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			StatePresentationApply(currentState, idlePoseBlendTime);
			HeldPanicAudioStop();
			if ((bool)semiPuke)
			{
				semiPuke.PukeStop();
			}
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				impactDamageTimer = 0f;
				ImpactDamageProtection();
			}
		}
	}

	private void StateIdle()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			StatePresentationApply(currentState, idlePoseBlendTime);
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !Grounded())
		{
			return;
		}
		if (attackCooldownTimer <= 0f && visionCheckTimer <= 0f)
		{
			if (PlayerTargetFind())
			{
				return;
			}
			AttackDelaySet();
		}
		if (!(stateTimer < stateTimerMax))
		{
			hopTargetPosition = HopTargetPositionGet();
			StateSet(State.JumpCharge);
		}
	}

	private void StateTargeting()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			StatePresentationApply(currentState, idlePoseBlendTime);
			SoundPlay(soundNotice);
			SoundGnomePlay(soundGnomeNotice);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			PlayerTargetPositionUpdate();
			if (!PlayerTargetValid())
			{
				TargetSet(null);
				StateSet(State.Recover);
			}
		}
	}

	private void StateJumpCharge()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			JumpChargePoseApply();
			StatePresentationApply(currentState, jumpPoseBlendTime);
			SoundPlay(soundLungeTell);
		}
	}

	private void StateJump()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			StatePresentationApply(currentState, jumpPoseBlendTime);
			SoundPlay(soundJump);
			SoundGnomePlay(soundGnomeJump);
			MovementSquirtJump();
			JumpJellyImpulse(jumpJellyForceMin, jumpJellyForceMax);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && ((Grounded() && stateTimer > groundedDisableAfterJump) || stateTimer >= stateTimerMax))
		{
			StateSet(State.JumpLand);
		}
	}

	private void StateJumpLand()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			StatePresentationApply(currentState, jumpPoseBlendTime);
			JumpJellyImpulse(jumpJellyLandForceMin, jumpJellyLandForceMax);
			movementSquirtLandCooldownTimer = 0f;
		}
		if (!Grounded())
		{
			stateGroundedTimer = 0f;
			return;
		}
		stateGroundedTimer += Time.deltaTime;
		if ((bool)botLimb && (bool)idlePose)
		{
			botLimb.BlendToPose(idlePose, jumpLandTime);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && !(stateGroundedTimer < jumpLandTime))
		{
			StateSet(State.Idle);
		}
	}

	private void StateLungeTell()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			StatePresentationApply(currentState, jumpPoseBlendTime);
			SoundPlay(soundLungeTell);
			SoundGnomePlay(soundGnomeLungeTell);
			AttackTellSlither();
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			PlayerTargetPositionUpdate();
			if (!PlayerTargetValid())
			{
				TargetSet(null);
				StateSet(State.Recover);
			}
		}
	}

	private void StateLunge()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			StatePresentationApply(currentState, jumpPoseBlendTime);
			SoundPlay(soundLunge);
			SoundGnomePlay(soundGnomeLunge);
			MovementSquirtJump();
			JumpJellyImpulse(jumpJellyForceMin, jumpJellyForceMax);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			PlayerTargetPositionUpdate();
			if (stateTimer >= stateTimerMax)
			{
				StateSet(State.Puke);
			}
		}
	}

	private void StatePuke()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			StatePresentationApply(currentState, jumpPoseBlendTime);
		}
		if ((bool)semiPuke && (bool)mouthTransform)
		{
			semiPuke.PukeActive(mouthTransform.position, mouthTransform.rotation);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			PlayerTargetPositionUpdate();
			if (stateTimer >= stateTimerMax)
			{
				StateSet(State.Recover);
			}
		}
	}

	private void StateRecover()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			StatePresentationApply(currentState, idlePoseBlendTime);
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				TargetSet(null);
				AttackDelaySet(attackCooldownAfterAttack);
			}
		}
		if (!Grounded())
		{
			stateGroundedTimer = 0f;
			return;
		}
		stateGroundedTimer += Time.deltaTime;
		if (SemiFunc.IsMasterClientOrSingleplayer() && !(stateGroundedTimer < stateTimerMax))
		{
			StateSet(State.Idle);
		}
	}

	private void StateHeld()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			StatePresentationApply(currentState, jumpPoseBlendTime);
			HeldPanicReset();
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (!PhysGrabbed())
			{
				StateSet(State.Recover);
			}
			else if (!(stateTimer < stateTimerMax))
			{
				StateSet(State.HeldPuke);
			}
		}
	}

	private void StateHeldPuke()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			StatePresentationApply(currentState, jumpPoseBlendTime);
		}
		if ((bool)semiPuke && (bool)mouthTransform)
		{
			semiPuke.PukeActive(mouthTransform.position, mouthTransform.rotation);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (!PhysGrabbed())
			{
				StateSet(State.Recover);
			}
			else if (!(stateTimer < stateTimerMax))
			{
				StateSet(State.Held);
			}
		}
	}

	private void StateHurt()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			StatePresentationApply(currentState, jumpPoseBlendTime);
			SoundPlay(soundHurt);
			SoundGnomePlay(soundGnomeHurt);
			if ((bool)botLimb)
			{
				botLimb.SetTempSpeedAndDampingOnAllBones(hurtSpringSpeed, hurtSpringDamping, hurtTime);
				botLimb.SetRandomForceOnAllBones(hurtSpringForceMin, hurtSpringForceMax);
			}
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && !(stateTimer < stateTimerMax))
		{
			StateSet(State.Recover);
		}
	}

	private void StateJumpChargeFixed()
	{
		if (!Grounded())
		{
			if (stateTimer > 0.08f)
			{
				StateSet(State.Jump);
			}
			return;
		}
		JumpChargeRotationDamping();
		if (!(stateTimer < stateTimerMax))
		{
			JumpImpulse(hopTargetPosition, jumpHorizontalVelocity, jumpUpVelocity, jumpAngularVelocity);
			StateSet(State.Jump);
		}
	}

	private void StateTargetingFixed()
	{
		if (!PlayerTargetValid())
		{
			TargetSet(null);
			StateSet(State.Recover);
			return;
		}
		PlayerTargetPositionUpdate();
		TargetFacingTorque(playerTargetPosition);
		if (!Grounded())
		{
			TargetSet(null);
			StateSet(State.Recover);
		}
		else if (!(stateTimer < stateTimerMax) && TargetFacingAngleGet(playerTargetPosition) <= targetLookFacingAngle)
		{
			StateSet(State.LungeTell);
		}
	}

	private void StateLungeTellFixed()
	{
		if (!PlayerTargetValid())
		{
			TargetSet(null);
			StateSet(State.Recover);
			return;
		}
		PlayerTargetPositionUpdate();
		TargetFacingTorque(playerTargetPosition);
		if (!Grounded())
		{
			StateSet(State.Recover);
		}
		else if (!(stateTimer < stateTimerMax))
		{
			JumpImpulse(playerTargetPosition, lungeHorizontalVelocity, lungeUpVelocity, lungeAngularVelocity);
			StateSet(State.Lunge);
		}
	}

	private void StatePukeFixed()
	{
		TargetFacingTorque(playerTargetPosition);
		if ((bool)mouthTransform)
		{
			Vector3 vector = UnityEngine.Random.insideUnitSphere * pukeRandomTorque;
			Vector3 vector2 = -mouthTransform.forward * pukeRecoil;
			rb.AddTorque(vector * Time.fixedDeltaTime, ForceMode.Force);
			rb.AddForce(vector2 * Time.fixedDeltaTime, ForceMode.Force);
		}
	}

	private void StateHeldFixed()
	{
		if (heldPanicPhysicsTimer > 0f)
		{
			heldPanicPhysicsTimer -= Time.fixedDeltaTime;
		}
		if (heldPanicPhysicsTimer <= 0f)
		{
			heldPanicPhysicsTimer = UnityEngine.Random.Range(heldPanicChangeTimeMin, heldPanicChangeTimeMax);
			heldPanicTorqueDirection = UnityEngine.Random.onUnitSphere;
			heldPanicForceDirection = UnityEngine.Random.onUnitSphere;
			heldPanicTorqueStrength = UnityEngine.Random.Range(heldPanicTorqueMin, heldPanicTorqueMax);
			heldPanicForceStrength = UnityEngine.Random.Range(heldPanicForceMin, heldPanicForceMax);
		}
		Vector3 normalized = heldPanicForceDirection;
		Vector3 vector = HeldPanicAwayDirectionGet();
		if (vector.sqrMagnitude > 0.001f)
		{
			normalized = (normalized * 0.65f + vector * 0.35f).normalized;
		}
		rb.angularVelocity = Vector3.ClampMagnitude(rb.angularVelocity, Mathf.Max(0f, heldPanicAngularVelocityMaximum));
		rb.AddTorque(heldPanicTorqueDirection * heldPanicTorqueStrength, ForceMode.Acceleration);
		rb.AddForce(normalized * heldPanicForceStrength, ForceMode.Acceleration);
	}

	private void StateSet(State _state)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && currentState != _state)
		{
			float num = StateDurationGet(_state);
			if (SemiFunc.IsMultiplayer())
			{
				base.photonView.RPC("StateSetRPC", RpcTarget.All, (int)_state, num);
			}
			else
			{
				StateSetRPC((int)_state, num);
			}
		}
	}

	private float StateDurationGet(State _state)
	{
		return _state switch
		{
			State.Idle => UnityEngine.Random.Range(idleHopDelayMin, idleHopDelayMax), 
			State.Targeting => targetLookTime, 
			State.JumpCharge => Mathf.Max(1f, jumpChargeTime), 
			State.Jump => jumpMaximumTime, 
			State.JumpLand => jumpLandTime, 
			State.LungeTell => lungeTellTime, 
			State.Lunge => lungePukeDelay, 
			State.Puke => pukeTime, 
			State.Recover => recoverTime, 
			State.Held => UnityEngine.Random.Range(heldPukeDelayMin, heldPukeDelayMax), 
			State.HeldPuke => UnityEngine.Random.Range(heldPukeBurstTimeMin, heldPukeBurstTimeMax), 
			State.Hurt => hurtTime, 
			_ => 0f, 
		};
	}

	[PunRPC]
	private void StateSetRPC(int _state, float _duration, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info) || _state < 0 || _state > 13)
		{
			return;
		}
		if (currentState != (State)_state)
		{
			if (currentState == State.JumpCharge)
			{
				JumpChargePoseRestore();
			}
			if ((currentState == State.Puke || currentState == State.HeldPuke) && (bool)semiPuke)
			{
				semiPuke.PukeStop();
			}
			currentState = (State)_state;
			stateTimer = 0f;
			stateTimerMax = Mathf.Max(0f, _duration);
			stateGroundedTimer = 0f;
			stateImpulse = true;
		}
	}

	[PunRPC]
	private void StateSnapshotRPC(int _state, float _stateTimer, float _stateTimerMax, Vector3 _spawnPosition, Vector3 _hopTargetPosition, Vector3 _playerTargetPosition, int _playerTargetViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info) || _state < 0 || _state > 13)
		{
			return;
		}
		if (currentState == State.JumpCharge && _state != 3)
		{
			JumpChargePoseRestore();
		}
		if ((currentState == State.Puke || currentState == State.HeldPuke) && (bool)semiPuke)
		{
			semiPuke.PukeStop();
		}
		currentState = (State)_state;
		stateTimerMax = Mathf.Max(0f, _stateTimerMax);
		stateTimer = Mathf.Clamp(_stateTimer, 0f, Mathf.Max(stateTimerMax, _stateTimer));
		spawnPosition = _spawnPosition;
		hopTargetPosition = _hopTargetPosition;
		playerTargetPosition = _playerTargetPosition;
		playerTargetViewID = _playerTargetViewID;
		playerTarget = PlayerTargetResolve(playerTargetViewID);
		stateGroundedTimer = 0f;
		stateImpulse = false;
		if (currentState == State.JumpCharge)
		{
			JumpChargePoseApply();
		}
		StatePresentationApply(currentState, 0.1f);
		if (currentState == State.Dormant)
		{
			HeldPanicAudioStop();
			if ((bool)semiPuke)
			{
				semiPuke.PukeStop();
			}
		}
	}

	private void TimersTick()
	{
		stateTimer += Time.deltaTime;
		if (attackCooldownTimer > 0f)
		{
			attackCooldownTimer -= Time.deltaTime;
		}
		if (visionCheckTimer > 0f)
		{
			visionCheckTimer -= Time.deltaTime;
		}
		if (movementSquirtLandCooldownTimer > 0f)
		{
			movementSquirtLandCooldownTimer -= Time.deltaTime;
		}
	}

	private void DormancyTick()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		dormantCheckTimer = Mathf.Max(0f, dormantCheckTimer - Time.deltaTime);
		if (dormantCheckTimer > 0f)
		{
			return;
		}
		dormantCheckTimer = Mathf.Max(0.1f, dormantCheckTime);
		if (!GameDirector.instance || GameDirector.instance.PlayerList == null || PhysGrabbed())
		{
			return;
		}
		float num = Mathf.Max(0f, RenderSettings.fogEndDistance);
		if (num > 0f && (bool)SemiFunc.PlayerGetNearestPlayerAvatarWithinRange(num, base.transform.position))
		{
			if (currentState == State.Dormant)
			{
				StateSet(Grounded() ? State.Idle : State.Recover);
			}
		}
		else if (currentState != State.Dormant)
		{
			TargetSet(null);
			StateSet(State.Dormant);
		}
	}

	private void ImpactDamageTick()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (PhysGrabbed())
			{
				ImpactDamageOverride();
			}
			if (impactDamageTimer > 0f)
			{
				impactDamageTimer = Mathf.Max(0f, impactDamageTimer - Time.deltaTime);
			}
			ImpactDamageProtection();
		}
	}

	private void ImpactDamageOverride(float _time = -1f)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (_time < 0f)
			{
				_time = impactDamageTime;
			}
			impactDamageTimer = Mathf.Max(impactDamageTimer, _time);
			ImpactDamageProtection();
		}
	}

	private void ImpactDamageProtection()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)physGrabObject && (bool)impactDetector)
		{
			if (impactDamageTimer > 0f)
			{
				impactDetector.indestructibleSpawnTimer = 0f;
				physGrabObject.ResetIndestructible();
			}
			else
			{
				physGrabObject.OverrideIndestructible();
			}
		}
	}

	private void HurtColliderHit()
	{
		ImpactDamageOverride();
	}

	private void HurtColliderTrigger(Collider _other)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)_other)
		{
			HurtCollider componentInParent = _other.GetComponentInParent<HurtCollider>();
			if ((bool)componentInParent && componentInParent.physLogic && !componentInParent.transform.IsChildOf(base.transform) && (!physGrabObject || !componentInParent.ignoreObjects.Contains(physGrabObject)))
			{
				ImpactDamageOverride();
			}
		}
	}

	private void StateInterruptionTick()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (PhysGrabbed())
		{
			if (currentState != State.Held && currentState != State.HeldPuke)
			{
				AttackDelaySet(attackCooldownAfterAttack);
				TargetSet(null);
				StateSet(State.Held);
			}
		}
		else if (currentState == State.Held || currentState == State.HeldPuke)
		{
			StateSet(State.Recover);
		}
	}

	private void AttackDelaySet(float _minimum = 0f)
	{
		float minInclusive = Mathf.Max(0f, targetAttackDelayTimeMin, _minimum);
		float maxInclusive = Mathf.Max(minInclusive, targetAttackDelayTimeMax);
		attackCooldownTimer = UnityEngine.Random.Range(minInclusive, maxInclusive);
	}

	private bool PlayerTargetFind()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return false;
		}
		visionCheckTimer = visionCheckTime;
		List<PlayerAvatar> list = SemiFunc.PlayerGetAllPlayerAvatarWithinRangeAndVision(visionRange, visionTransform.position, physGrabObject);
		float num = float.MaxValue;
		PlayerAvatar playerAvatar = null;
		foreach (PlayerAvatar item in list)
		{
			if ((bool)item && !item.isDisabled && !item.deadSet && (bool)item.PlayerVisionTarget && (bool)item.PlayerVisionTarget.VisionTransform)
			{
				float sqrMagnitude = Vector3.ProjectOnPlane(item.PlayerVisionTarget.VisionTransform.position - visionTransform.position, Vector3.up).sqrMagnitude;
				if (!(sqrMagnitude <= 0.001f) && !(sqrMagnitude >= num))
				{
					num = sqrMagnitude;
					playerAvatar = item;
				}
			}
		}
		if (!playerAvatar)
		{
			return false;
		}
		TargetSet(playerAvatar);
		PlayerTargetPositionUpdate();
		StateSet(State.Targeting);
		return true;
	}

	private void TargetSet(PlayerAvatar _player)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (!SemiFunc.IsMultiplayer())
		{
			if (!(playerTarget == _player) || playerTargetViewID != 0)
			{
				playerTarget = _player;
				playerTargetViewID = 0;
			}
			return;
		}
		int num = (((bool)_player && (bool)_player.photonView) ? _player.photonView.ViewID : 0);
		if (playerTargetViewID != num)
		{
			base.photonView.RPC("TargetSetRPC", RpcTarget.All, num);
		}
	}

	[PunRPC]
	private void TargetSetRPC(int _viewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			playerTargetViewID = Mathf.Max(0, _viewID);
			playerTarget = PlayerTargetResolve(playerTargetViewID);
		}
	}

	private PlayerAvatar PlayerTargetResolve(int _viewID)
	{
		if (_viewID <= 0)
		{
			return null;
		}
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if ((bool)item && (bool)item.photonView && item.photonView.ViewID == _viewID)
			{
				return item;
			}
		}
		return null;
	}

	private bool PlayerTargetValid()
	{
		if ((bool)playerTarget && !playerTarget.isDisabled && !playerTarget.deadSet && (bool)playerTarget.PlayerVisionTarget)
		{
			return playerTarget.PlayerVisionTarget.VisionTransform;
		}
		return false;
	}

	private void PlayerTargetPositionUpdate()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && PlayerTargetValid())
		{
			playerTargetPosition = playerTarget.PlayerVisionTarget.VisionTransform.position;
		}
	}

	private bool PlayerTargetVisualPositionGet(out Vector3 _position)
	{
		if (!playerTarget && playerTargetViewID > 0)
		{
			playerTarget = PlayerTargetResolve(playerTargetViewID);
		}
		if (!PlayerTargetValid())
		{
			_position = playerTargetPosition;
			return false;
		}
		_position = playerTarget.PlayerVisionTarget.VisionTransform.position;
		return true;
	}

	private Vector3 HopTargetPositionGet()
	{
		Vector2 vector = UnityEngine.Random.insideUnitCircle * spawnRadius;
		return spawnPosition + new Vector3(vector.x, 0f, vector.y);
	}

	private void JumpImpulse(Vector3 _targetPosition, float _horizontalVelocity, float _upVelocity, float _angularVelocity)
	{
		Vector3 vector = Vector3.ProjectOnPlane(_targetPosition - rb.position, Vector3.up).normalized;
		if (vector.sqrMagnitude < 0.001f)
		{
			vector = Vector3.ProjectOnPlane(base.transform.forward, Vector3.up).normalized;
		}
		if (vector.sqrMagnitude < 0.001f)
		{
			vector = Vector3.forward;
		}
		Vector3 linearVelocity = rb.linearVelocity;
		linearVelocity.x = 0f;
		linearVelocity.z = 0f;
		if (linearVelocity.y < 0f)
		{
			linearVelocity.y = 0f;
		}
		rb.linearVelocity = linearVelocity;
		rb.AddForce(vector * _horizontalVelocity + Vector3.up * _upVelocity, ForceMode.VelocityChange);
		Vector3 vector2 = Vector3.ProjectOnPlane(UnityEngine.Random.insideUnitSphere, Vector3.up);
		if (vector2.sqrMagnitude > 0.001f)
		{
			vector2.Normalize();
		}
		rb.AddTorque(vector2 * _angularVelocity, ForceMode.VelocityChange);
		groundedTimer = 0f;
		groundedDisableTimer = groundedDisableAfterJump;
	}

	private float TargetFacingAngleGet(Vector3 _targetPosition)
	{
		Vector3 normalized = Vector3.ProjectOnPlane(_targetPosition - rb.position, Vector3.up).normalized;
		Vector3 normalized2 = Vector3.ProjectOnPlane(base.transform.forward, Vector3.up).normalized;
		if (normalized.sqrMagnitude < 0.001f || normalized2.sqrMagnitude < 0.001f)
		{
			return 180f;
		}
		return Mathf.Abs(Vector3.SignedAngle(normalized2, normalized, Vector3.up));
	}

	private void TargetFacingTorque(Vector3 _targetPosition)
	{
		Vector3 normalized = Vector3.ProjectOnPlane(_targetPosition - rb.position, Vector3.up).normalized;
		Vector3 normalized2 = Vector3.ProjectOnPlane(base.transform.forward, Vector3.up).normalized;
		if (!(normalized.sqrMagnitude < 0.001f) && !(normalized2.sqrMagnitude < 0.001f))
		{
			float num = Mathf.Clamp(Vector3.SignedAngle(normalized2, normalized, Vector3.up) * turnTorque, 0f - turnTorqueMaximum, turnTorqueMaximum);
			rb.AddTorque(Vector3.up * num, ForceMode.Force);
		}
	}

	private void JumpChargeRotationDamping()
	{
		rb.AddTorque(-rb.angularVelocity * jumpChargeYawDamping, ForceMode.Acceleration);
	}

	private void UprightTorque()
	{
		Vector3 vector = rb.rotation * Vector3.up;
		float num = Vector3.Angle(vector, Vector3.up);
		Vector3 vector2 = Vector3.zero;
		if (num > 0.01f)
		{
			Vector3 vector3 = Vector3.Cross(vector, Vector3.up);
			if (vector3.sqrMagnitude <= 0.001f)
			{
				vector3 = Vector3.ProjectOnPlane(rb.rotation * Vector3.forward, Vector3.up);
				if (vector3.sqrMagnitude <= 0.001f)
				{
					vector3 = Vector3.right;
				}
			}
			vector3.Normalize();
			vector2 = vector3 * (num * (MathF.PI / 180f) * uprightTorque);
		}
		Vector3 vector4 = Vector3.ProjectOnPlane(rb.angularVelocity, Vector3.up);
		float num2 = (Grounded() ? 1f : Mathf.Max(0.65f, uprightAirMultiplier));
		Vector3 vector5 = vector2 - vector4 * uprightDamping;
		vector5 = Vector3.ClampMagnitude(vector5, uprightTorqueMaximum);
		rb.AddTorque(vector5 * num2, ForceMode.Acceleration);
	}

	private void GroundedTick()
	{
		if (groundedTimer > 0f)
		{
			groundedTimer -= Time.fixedDeltaTime;
		}
		if (groundedDisableTimer > 0f)
		{
			groundedDisableTimer -= Time.fixedDeltaTime;
			groundedTimer = 0f;
			return;
		}
		int num = Physics.OverlapSphereNonAlloc(groundCheckTransform ? groundCheckTransform.position : base.transform.position, groundRadius, groundColliders, groundMask, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < num; i++)
		{
			Collider collider = groundColliders[i];
			groundColliders[i] = null;
			if ((bool)collider && !(collider.attachedRigidbody == rb) && !(collider.transform == base.transform) && !collider.transform.IsChildOf(base.transform))
			{
				groundedTimer = groundedRefreshTime;
				break;
			}
		}
	}

	private void GroundedCollisionRefresh(Collision _collision)
	{
		if (groundedDisableTimer > 0f || _collision == null)
		{
			return;
		}
		for (int i = 0; i < _collision.contactCount; i++)
		{
			ContactPoint contact = _collision.GetContact(i);
			if (!(contact.normal.y < groundedContactNormalMinimum) && (!contact.otherCollider || !(contact.otherCollider.attachedRigidbody == rb)))
			{
				groundedTimer = groundedRefreshTime;
				break;
			}
		}
	}

	private LayerMask GroundMaskDefaultGet()
	{
		return LayerMask.GetMask("Default", "StaticGrabObject", "PhysGrabObject", "PhysGrabObjectCart", "PhysGrabObjectHinge");
	}

	private bool Grounded()
	{
		if (groundedDisableTimer <= 0f)
		{
			return groundedTimer > 0f;
		}
		return false;
	}

	private void HeldPanicReset()
	{
		heldPanicPhysicsTimer = 0f;
	}

	private void HeldPanicPhysicsOverrideApply()
	{
		if ((bool)rb)
		{
			if (heldPanicAngularVelocityOriginal < 0f)
			{
				heldPanicAngularVelocityOriginal = rb.maxAngularVelocity;
			}
			rb.maxAngularVelocity = Mathf.Max(0.01f, heldPanicAngularVelocityMaximum);
		}
	}

	private void HeldPanicPhysicsOverrideRestore()
	{
		if (!(heldPanicAngularVelocityOriginal < 0f))
		{
			if ((bool)rb)
			{
				rb.maxAngularVelocity = heldPanicAngularVelocityOriginal;
			}
			heldPanicAngularVelocityOriginal = -1f;
		}
	}

	private void HeldPanicTick()
	{
		if (currentState != State.Held && currentState != State.HeldPuke)
		{
			HeldPanicAudioTick(_active: false);
			heldPanicVisualTimer = 0f;
		}
		else
		{
			HeldPanicBotLimbTick();
			HeldPanicAudioTick(_active: true);
		}
	}

	private void HeldPanicBotLimbTick()
	{
		if ((bool)botLimb && botLimb.bones != null)
		{
			botLimb.CullingVisualOverride(0.1f);
			botLimb.SetTempSpeedAndDampingOnAllBones(heldPanicSpringSpeed, heldPanicSpringDamping);
			if (heldPanicVisualTimer > 0f)
			{
				heldPanicVisualTimer -= Time.deltaTime;
				return;
			}
			heldPanicVisualTimer = UnityEngine.Random.Range(heldPanicVisualChangeTimeMin, heldPanicVisualChangeTimeMax);
			HeldPanicSImpulse();
		}
	}

	private void HeldPanicSImpulse()
	{
		int count = botLimb.bones.Count;
		if (count <= 0)
		{
			return;
		}
		int num = (count - 1) / 2;
		float num2 = UnityEngine.Random.Range(heldPanicBoneForceMin, heldPanicBoneForceMax);
		float num3 = Mathf.Abs(heldPanicSPlaneMix);
		float num4 = UnityEngine.Random.Range(0f - num3, num3);
		Vector3 normalized = (base.transform.up + base.transform.right * num4).normalized;
		heldPanicSPhase *= -1f;
		for (int i = 0; i < count; i++)
		{
			BotSystemSpringPoseAnimator.BoneSpring boneSpring = botLimb.bones[i];
			if (boneSpring?.transform == null)
			{
				continue;
			}
			int num5 = Mathf.Abs(i - num);
			if (num5 == 0)
			{
				botLimb.SetForceOnBone(boneSpring.transform, Vector3.zero);
				continue;
			}
			float num6 = heldPanicSTipMultiplier;
			if (num5 == 1)
			{
				num6 = heldPanicSRootMultiplier;
			}
			if (num5 == 2)
			{
				num6 = heldPanicSMiddleMultiplier;
			}
			float num7 = ((num5 % 2 == 0) ? (-1f) : 1f);
			botLimb.SetForceOnBone(boneSpring.transform, normalized * (num2 * num6 * num7 * heldPanicSPhase));
		}
	}

	private Vector3 HeldPanicAwayDirectionGet()
	{
		if (!physGrabObject || physGrabObject.playerGrabbing == null || physGrabObject.playerGrabbing.Count == 0)
		{
			return Vector3.zero;
		}
		Vector3 zero = Vector3.zero;
		int num = 0;
		foreach (PhysGrabber item in physGrabObject.playerGrabbing)
		{
			if ((bool)item)
			{
				zero += item.physGrabPointPullerPosition;
				num++;
			}
		}
		if (num <= 0)
		{
			return Vector3.zero;
		}
		Vector3 vector = rb.worldCenterOfMass - zero / num;
		if (vector.sqrMagnitude <= 0.001f)
		{
			return Vector3.zero;
		}
		return vector.normalized;
	}

	private bool PhysGrabbed()
	{
		if (!physGrabObject)
		{
			return false;
		}
		if (!physGrabObject.grabbed)
		{
			return physGrabObject.playerGrabbing.Count > 0;
		}
		return true;
	}

	private void BreakImpact()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && !PhysGrabbed() && currentState != State.Dormant)
		{
			AttackDelaySet(attackCooldownAfterAttack);
			TargetSet(null);
			StateSet(State.Hurt);
		}
	}

	private void MovementLandTick()
	{
		switch (currentState)
		{
		default:
			movementLandTimer = 0f;
			break;
		case State.Jump:
		case State.JumpLand:
		case State.Lunge:
		case State.Puke:
		case State.Recover:
		case State.Hurt:
			if (!Grounded())
			{
				movementLandTimer = 0.25f;
			}
			else if (!(movementLandTimer <= 0f))
			{
				movementLandTimer = Mathf.Max(0f, movementLandTimer - Time.deltaTime);
				if (!(movementSquirtLandCooldownTimer > 0f))
				{
					movementLandTimer = 0f;
					movementSquirtLandCooldownTimer = 1f;
					SoundPlay(soundLand);
					SoundGnomePlay(soundGnomeLand);
					GameDirector.instance.CameraShake.ShakeDistance(0.3f, 1f, 3f, base.transform.position, 0.05f);
					GameDirector.instance.CameraImpact.ShakeDistance(0.6f, 1f, 3f, base.transform.position, 0.05f);
					MovementSquirtLand();
				}
			}
			break;
		}
	}

	private void MovementSquirtJump()
	{
		movementSquirtLandCooldownTimer = 0f;
		Vector3 vector = -Vector3.ProjectOnPlane(base.transform.forward, Vector3.up);
		if (vector.sqrMagnitude <= 0.001f)
		{
			vector = -Vector3.forward;
		}
		MovementSquirtEmit(vector.normalized + Vector3.up * movementSquirtUpward, jumpSquirtParticleCount);
	}

	private void MovementSquirtLand()
	{
		Vector3 vector = Vector3.ProjectOnPlane(base.transform.right, Vector3.up);
		if (vector.sqrMagnitude <= 0.001f)
		{
			vector = Vector3.right;
		}
		vector.Normalize();
		int num = Mathf.Max(1, landSquirtParticleCount / 2);
		int num2 = Mathf.Max(0, landSquirtParticleCount - num);
		Vector3 vector2 = Vector3.up * movementSquirtUpward;
		MovementSquirtEmit(vector + vector2, num);
		if (num2 > 0)
		{
			MovementSquirtEmit(-vector + vector2, num2);
		}
	}

	private void MovementSquirtEmit(Vector3 _direction, int _count)
	{
		if ((bool)movementSquirtParticles && _count > 0)
		{
			Vector3 position = (groundCheckTransform ? groundCheckTransform.position : base.transform.position) + Vector3.up * movementSquirtGroundOffset;
			Quaternion rotation = Quaternion.LookRotation(_direction.normalized, Vector3.up);
			movementSquirtParticles.transform.SetPositionAndRotation(position, rotation);
			if (!movementSquirtParticles.isPlaying)
			{
				movementSquirtParticles.Play(withChildren: true);
			}
			movementSquirtParticles.Emit(_count);
		}
	}

	private void SoundPitchApply()
	{
		SoundPitchApply(soundNotice, _randomPitch: true);
		SoundPitchApply(soundJump, _randomPitch: true);
		SoundPitchApply(soundLand, _randomPitch: true);
		SoundPitchApply(soundLungeTell, _randomPitch: true);
		SoundPitchApply(soundLunge, _randomPitch: true);
		SoundPitchApply(soundHurt, _randomPitch: true);
		SoundPitchApply(soundDestroy, _randomPitch: true);
		SoundPitchApply(soundDestroySplat, _randomPitch: true);
		SoundPitchApply(soundHeldPanicLoop, _randomPitch: false);
		if ((bool)semiPuke)
		{
			SoundPitchApply(semiPuke.soundPukeStart, _randomPitch: true);
			SoundPitchApply(semiPuke.soundPukeEnd, _randomPitch: true);
			SoundPitchApply(semiPuke.soundPukeLoop, _randomPitch: false);
		}
	}

	private void SoundPitchApply(Sound _sound, bool _randomPitch)
	{
		if (_sound != null)
		{
			float num = Mathf.Max(0.01f, soundBakedPitch);
			_sound.Pitch = Mathf.Max(0.01f, soundPitch / num);
			_sound.PitchRandom = (_randomPitch ? Mathf.Max(0f, soundPitchRandom / num) : 0f);
		}
	}

	private void SoundLoopPitchTick()
	{
		if ((bool)semiPuke)
		{
			semiPuke.OverrideSoundPitch(SoundLoopPitchGet(200f));
		}
	}

	private float SoundLoopPitchGet(float _offset)
	{
		float y = Time.time * Mathf.Max(0f, soundLoopPitchNoiseSpeed);
		float num = Mathf.PerlinNoise(soundLoopPitchNoiseOffset + _offset, y) * 2f - 1f;
		float num2 = soundPitch + num * soundPitchRandom;
		return Mathf.Max(0.01f, num2 / Mathf.Max(0.01f, soundBakedPitch));
	}

	private void HeldPanicAudioTick(bool _active)
	{
		HeldLoopSoundTick(soundHeldPanicLoop, _active, SoundLoopPitchGet(0f), heldPanicSoundFadeSpeed, heldPanicSoundFadeSpeed);
	}

	private void HeldPanicAudioStop()
	{
		SoundLoopStop(soundHeldPanicLoop);
		if ((bool)semiPuke)
		{
			SoundLoopStop(semiPuke.soundPukeLoop);
		}
	}

	private void SoundLoopStop(Sound _sound)
	{
		if (_sound != null && (bool)_sound.Source)
		{
			_sound.Source.Stop();
		}
	}

	private void HeldLoopSoundTick(Sound _sound, bool _active, float _pitch, float _fadeInSpeed, float _fadeOutSpeed)
	{
		if (_sound != null && (bool)_sound.Source && _sound.Sounds != null && _sound.Sounds.Length != 0)
		{
			_sound.PlayLoop(_active, _fadeInSpeed, _fadeOutSpeed, _pitch);
		}
	}

	private void SoundPlay(Sound _sound)
	{
		if (_sound != null && _sound.Sounds != null && _sound.Sounds.Length != 0)
		{
			Transform followTarget = (mouthTransform ? mouthTransform : base.transform);
			_sound.Play(followTarget);
		}
	}

	private void SoundGnomePlay(Sound _sound)
	{
		if (_sound != null && _sound.Sounds != null && _sound.Sounds.Length != 0)
		{
			_sound.Pitch = Mathf.Max(0.01f, soundGnomePitch - UnityEngine.Random.Range(0f, Mathf.Max(0f, soundGnomePitchRandom)));
			_sound.PitchRandom = 0f;
			Transform followTarget = (mouthTransform ? mouthTransform : base.transform);
			_sound.Play(followTarget);
		}
	}

	private void DestroyEffectsPlay()
	{
		Vector3 position = base.transform.TransformPoint(0f, 0.25f, 0f);
		if (soundDestroy != null && soundDestroy.Sounds != null && soundDestroy.Sounds.Length != 0)
		{
			soundDestroy.Play(position);
		}
		if (soundDestroySplat != null && soundDestroySplat.Sounds != null && soundDestroySplat.Sounds.Length != 0)
		{
			soundDestroySplat.Play(position);
		}
		if (soundGnomeDestroy != null && soundGnomeDestroy.Sounds != null && soundGnomeDestroy.Sounds.Length != 0)
		{
			soundGnomeDestroy.Pitch = Mathf.Max(0.01f, soundGnomePitch - UnityEngine.Random.Range(0f, Mathf.Max(0f, soundGnomePitchRandom)));
			soundGnomeDestroy.PitchRandom = 0f;
			soundGnomeDestroy.Play(position);
		}
		if (semiPuke != null && semiPuke.soundPukeEnd != null && semiPuke.soundPukeEnd.Sounds != null && semiPuke.soundPukeEnd.Sounds.Length != 0)
		{
			semiPuke.soundPukeEnd.Play(position);
		}
		if ((bool)deathPukeParticles)
		{
			deathPukeParticles.Burst(position, base.transform.forward);
		}
	}

	private void LarvaPoseSetup()
	{
		if ((bool)idlePose)
		{
			idlePose.springSpeedMultiplier = 1f;
			idlePose.springDampingMultiplier = 1f;
			idlePose.idleSpeed = 2f;
			idlePose.loop = true;
			PoseBoneSetup(idlePose, "Larva Tail Main", new Vector3(2.5f, 15f, 0f), new Vector3(-2.5f, -15f, 0f), 1f);
			PoseBoneSetup(idlePose, "Larva Back Main", new Vector3(-4f, -20f, 0f), new Vector3(3.75f, 20f, 0f), 2f / 3f);
			PoseBoneSetup(idlePose, "Larva Middle Back Main", new Vector3(6.25f, 25f, 0f), new Vector3(-5f, -25f, 0f), 0.3333333f);
			PoseBoneSetup(idlePose, "Larva Center Main", Vector3.zero, Vector3.zero, 0f);
			PoseBoneSetup(idlePose, "Larva Middle Front Main", new Vector3(6.25f, 25f, 0f), new Vector3(-5f, -25f, 0f), 0.3333333f);
			PoseBoneSetup(idlePose, "Larva Front Main", new Vector3(-4f, -20f, 0f), new Vector3(3.75f, 20f, 0f), 2f / 3f);
			PoseBoneSetup(idlePose, "Larva Head Main", new Vector3(2.5f, 15f, 0f), new Vector3(-2.5f, -15f, 0f), 1f);
		}
		if ((bool)jumpPose)
		{
			jumpPose.springSpeedMultiplier = 1.35f;
			jumpPose.springDampingMultiplier = 0.82f;
			jumpPose.idleSpeed = 0f;
			jumpPose.loop = false;
			PoseBoneSetup(jumpPose, "Larva Tail Main", new Vector3(26.4f, 8.4f, 0f), Vector3.zero, 1f);
			PoseBoneSetup(jumpPose, "Larva Back Main", new Vector3(-44.4f, -14.4f, 0f), Vector3.zero, 2f / 3f);
			PoseBoneSetup(jumpPose, "Larva Middle Back Main", new Vector3(56.4f, 16.8f, 0f), Vector3.zero, 0.3333333f);
			PoseBoneSetup(jumpPose, "Larva Center Main", Vector3.zero, Vector3.zero, 0f);
			PoseBoneSetup(jumpPose, "Larva Middle Front Main", new Vector3(56.4f, 16.8f, 0f), Vector3.zero, 0.3333333f);
			PoseBoneSetup(jumpPose, "Larva Front Main", new Vector3(-44.4f, -14.4f, 0f), Vector3.zero, 2f / 3f);
			PoseBoneSetup(jumpPose, "Larva Head Main", new Vector3(26.4f, 8.4f, 0f), Vector3.zero, 1f);
		}
	}

	private void JumpChargePoseApply()
	{
		if (!jumpChargePoseOverrideApplied && (bool)idlePose && (!jumpChargePose || !(jumpChargePose != jumpPose)))
		{
			int count = idlePose.boneOffsets.Count;
			jumpChargePoseOriginalBoneRotations = new Quaternion[count];
			jumpChargePoseOriginalIdleRotations = new Quaternion[count];
			jumpChargePoseOriginalCurveOffsets = new float[count];
			for (int i = 0; i < count; i++)
			{
				BotSystemSpringPoseAnimatorPose.BoneOffset boneOffset = idlePose.boneOffsets[i];
				jumpChargePoseOriginalBoneRotations[i] = (boneOffset.bone ? boneOffset.bone.localRotation : Quaternion.identity);
				jumpChargePoseOriginalIdleRotations[i] = (boneOffset.idleOffsetTransform ? boneOffset.idleOffsetTransform.localRotation : Quaternion.identity);
				jumpChargePoseOriginalCurveOffsets[i] = boneOffset.curveOffset;
			}
			jumpChargePoseOriginalSpringSpeed = idlePose.springSpeedMultiplier;
			jumpChargePoseOriginalSpringDamping = idlePose.springDampingMultiplier;
			jumpChargePoseOriginalIdleSpeed = idlePose.idleSpeed;
			jumpChargePoseOriginalLoop = idlePose.loop;
			jumpChargePoseOverrideApplied = true;
			idlePose.springSpeedMultiplier = 1.6f;
			idlePose.springDampingMultiplier = 1.05f;
			idlePose.idleSpeed = 2.4f;
			idlePose.loop = true;
			PoseBoneSetup(idlePose, "Larva Tail Main", new Vector3(-23f, -8f, 0f), new Vector3(6f, 16f, 0f), 5f / 6f);
			PoseBoneSetup(idlePose, "Larva Back Main", new Vector3(-40f, 12f, 0f), new Vector3(8f, -24f, 0f), 2f / 3f);
			PoseBoneSetup(idlePose, "Larva Middle Back Main", new Vector3(-58f, -9f, 0f), new Vector3(12f, 18f, 0f), 0.5f);
			PoseBoneSetup(idlePose, "Larva Center Main", Vector3.zero, Vector3.zero, 0f);
			PoseBoneSetup(idlePose, "Larva Middle Front Main", new Vector3(-58f, -9f, 0f), new Vector3(12f, 18f, 0f), 0f);
			PoseBoneSetup(idlePose, "Larva Front Main", new Vector3(-40f, 12f, 0f), new Vector3(8f, -24f, 0f), 0.1666667f);
			PoseBoneSetup(idlePose, "Larva Head Main", new Vector3(-23f, -8f, 0f), new Vector3(6f, 16f, 0f), 0.3333333f);
			if ((bool)botLimb)
			{
				botLimb.currentPoseIdleTime = 0f;
			}
		}
	}

	private void JumpChargePoseRestore()
	{
		if (!jumpChargePoseOverrideApplied || !idlePose)
		{
			return;
		}
		int num = Mathf.Min(idlePose.boneOffsets.Count, jumpChargePoseOriginalBoneRotations.Length);
		for (int i = 0; i < num; i++)
		{
			BotSystemSpringPoseAnimatorPose.BoneOffset boneOffset = idlePose.boneOffsets[i];
			if ((bool)boneOffset.bone)
			{
				boneOffset.bone.localRotation = jumpChargePoseOriginalBoneRotations[i];
				boneOffset.targetWorldRotation = boneOffset.bone.localRotation;
			}
			if ((bool)boneOffset.idleOffsetTransform)
			{
				boneOffset.idleOffsetTransform.localRotation = jumpChargePoseOriginalIdleRotations[i];
			}
			boneOffset.curveOffset = jumpChargePoseOriginalCurveOffsets[i];
		}
		idlePose.springSpeedMultiplier = jumpChargePoseOriginalSpringSpeed;
		idlePose.springDampingMultiplier = jumpChargePoseOriginalSpringDamping;
		idlePose.idleSpeed = jumpChargePoseOriginalIdleSpeed;
		idlePose.loop = jumpChargePoseOriginalLoop;
		jumpChargePoseOverrideApplied = false;
	}

	private void PoseBoneSetup(BotSystemSpringPoseAnimatorPose _pose, string _boneName, Vector3 _localEuler, Vector3 _idleEuler, float _curveOffset)
	{
		if (!_pose)
		{
			return;
		}
		foreach (BotSystemSpringPoseAnimatorPose.BoneOffset boneOffset in _pose.boneOffsets)
		{
			if (boneOffset != null && (bool)boneOffset.linkedMainRigBone && !(boneOffset.linkedMainRigBone.name != _boneName))
			{
				if ((bool)boneOffset.bone)
				{
					boneOffset.bone.localRotation = Quaternion.Euler(_localEuler);
					boneOffset.targetWorldRotation = boneOffset.bone.localRotation;
				}
				if ((bool)boneOffset.idleOffsetTransform)
				{
					boneOffset.idleOffsetTransform.localRotation = Quaternion.Euler(_idleEuler);
				}
				boneOffset.amount = 1f;
				boneOffset.additive = true;
				boneOffset.curveOffset = _curveOffset;
				break;
			}
		}
	}

	private bool PlayerLookState()
	{
		if (currentState != State.Targeting && currentState != State.LungeTell && currentState != State.Lunge)
		{
			return currentState == State.Puke;
		}
		return true;
	}

	private void PlayerLookTick()
	{
		if (!headTransform)
		{
			return;
		}
		float _yaw = 0f;
		float _pitch = 0f;
		if (PlayerLookState() && PlayerTargetVisualPositionGet(out var _position))
		{
			Vector3 vector = headTransform.InverseTransformDirection(_position - headTransform.position);
			if (vector.sqrMagnitude > 0.001f)
			{
				vector.Normalize();
				_yaw = Mathf.Atan2(vector.x, vector.z) * 57.29578f;
				_pitch = (0f - Mathf.Atan2(vector.y, new Vector2(vector.x, vector.z).magnitude)) * 57.29578f;
				PlayerLookClamp(ref _yaw, ref _pitch);
			}
		}
		float smoothTime = Mathf.Max(0.01f, playerLookSmoothTime);
		float maxSpeed = Mathf.Max(0f, playerLookMaximumSpeed);
		playerLookYaw = Mathf.SmoothDampAngle(playerLookYaw, _yaw, ref playerLookYawVelocity, smoothTime, maxSpeed, Time.deltaTime);
		playerLookPitch = Mathf.SmoothDampAngle(playerLookPitch, _pitch, ref playerLookPitchVelocity, smoothTime, maxSpeed, Time.deltaTime);
		headTransform.localRotation *= Quaternion.Euler(playerLookPitch, playerLookYaw, 0f);
	}

	private void PlayerLookClamp(ref float _yaw, ref float _pitch)
	{
		float num = Mathf.Max(0.01f, Mathf.Abs(playerLookYawMaximum));
		float num2 = ((_pitch < 0f) ? Mathf.Max(0.01f, Mathf.Abs(playerLookPitchUpMaximum)) : Mathf.Max(0.01f, Mathf.Abs(playerLookPitchDownMaximum)));
		float num3 = Mathf.Sqrt(Mathf.Pow(_yaw / num, 2f) + Mathf.Pow(_pitch / num2, 2f));
		if (!(num3 <= 1f))
		{
			_yaw /= num3;
			_pitch /= num3;
		}
	}

	private void AttackTellSlither()
	{
		if (!botLimb || botLimb.bones == null)
		{
			return;
		}
		botLimb.SetTempSpeedAndDampingOnAllBones(lungeTellSpringSpeed, lungeTellSpringDamping, lungeTellTime);
		Vector3 normalized = (base.transform.right + base.transform.up * lungeTellSlitherAxisUp).normalized;
		int count = botLimb.bones.Count;
		int num = Mathf.Max(1, count - 1);
		for (int i = 0; i < count; i++)
		{
			BotSystemSpringPoseAnimator.BoneSpring boneSpring = botLimb.bones[i];
			if (!(boneSpring?.transform == null))
			{
				float num2 = ((i % 2 == 0) ? 1f : (-1f));
				float num3 = Mathf.Lerp(0.75f, 1.4f, (float)i / (float)num) * lungeTellSlitherForce * lungeTellSlitherScale;
				botLimb.SetForceOnBone(boneSpring.transform, normalized * (num2 * num3));
			}
		}
	}

	private void JumpJellyImpulse(float _forceMin, float _forceMax)
	{
		if (!botLimb || botLimb.bones == null)
		{
			return;
		}
		botLimb.SetTempSpeedAndDampingOnAllBones(jumpJellySpringSpeed, jumpJellySpringDamping, jumpJellyPulseTime);
		int count = botLimb.bones.Count;
		if (count <= 0)
		{
			return;
		}
		int num = (count - 1) / 2;
		Vector3 normalized = (base.transform.up + base.transform.right * jumpJellyAxisUp).normalized;
		float num2 = UnityEngine.Random.Range(_forceMin, _forceMax);
		float num3 = ((UnityEngine.Random.value >= 0.5f) ? 1f : (-1f));
		int num4 = Mathf.Max(1, num);
		for (int i = 0; i < count; i++)
		{
			BotSystemSpringPoseAnimator.BoneSpring boneSpring = botLimb.bones[i];
			if (!(boneSpring?.transform == null))
			{
				int num5 = Mathf.Abs(i - num);
				float t = (float)num5 / (float)num4;
				float num6 = Mathf.Lerp(0.25f, 1.2f, t);
				if (num5 == 0)
				{
					botLimb.SetForceOnBone(boneSpring.transform, Vector3.zero);
					continue;
				}
				float num7 = ((num5 % 2 == 0) ? (-1f) : 1f);
				botLimb.SetForceOnBone(boneSpring.transform, normalized * (num2 * num6 * num7 * num3));
			}
		}
	}

	private void StatePresentationApply(State _state, float _blendTime)
	{
		if (!botLimb)
		{
			return;
		}
		switch (_state)
		{
		case State.Spawn:
		case State.Idle:
		case State.Targeting:
		case State.Recover:
		case State.Dormant:
			if ((bool)idlePose)
			{
				botLimb.BlendToPose(idlePose, _blendTime);
			}
			break;
		case State.JumpCharge:
			if ((bool)jumpChargePose && jumpChargePose != jumpPose)
			{
				botLimb.BlendToPose(jumpChargePose, _blendTime);
			}
			else if ((bool)idlePose)
			{
				botLimb.BlendToPose(idlePose, _blendTime);
			}
			break;
		case State.Jump:
		case State.JumpLand:
		case State.LungeTell:
		case State.Lunge:
		case State.Puke:
		case State.Held:
		case State.Hurt:
		case State.HeldPuke:
			if ((bool)jumpPose)
			{
				botLimb.BlendToPose(jumpPose, _blendTime);
			}
			break;
		}
	}

	private void PoseMotionTick()
	{
		if ((bool)botLimb)
		{
			if (PlayerLookState())
			{
				botLimb.CullingVisualOverride(0.1f);
			}
			switch (currentState)
			{
			case State.Targeting:
				botLimb.OverridePoseMotionSpeed(targetLookPoseMotionSpeed);
				break;
			case State.JumpCharge:
				botLimb.OverridePoseMotionSpeed(jumpChargeSquirmPoseMotionSpeed);
				break;
			case State.LungeTell:
				botLimb.OverridePoseMotionSpeed(lungeTellPoseMotionSpeed);
				break;
			case State.Held:
			case State.HeldPuke:
				botLimb.OverridePoseMotionSpeed(heldPanicPoseMotionSpeed);
				break;
			case State.Jump:
			case State.JumpLand:
			case State.Lunge:
			case State.Puke:
			case State.Hurt:
				botLimb.OverridePoseMotionSpeed(jumpPoseMotionSpeed * jumpPoseExaggeration);
				break;
			default:
				botLimb.OverridePoseMotionSpeed(idlePoseMotionSpeed);
				break;
			}
		}
	}
}
