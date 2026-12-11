using System;
using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.AI;

public class EnemySnatcher : MonoBehaviourPunCallbacks
{
	private enum TongueTargetType
	{
		None = 0,
		Player = 1,
		PhysObject = 2,
		Point = 3
	}

	private enum TongueHitType
	{
		None = 0,
		Default = 1,
		Player = 2,
		PhysObject = 3
	}

	private enum TongueCommandState
	{
		Released = 0,
		Shoot = 1,
		Attached = 2,
		Releasing = 3,
		Retracting = 4
	}

	private enum PlayerReleaseState
	{
		Windup = 0,
		BeginRelease = 1,
		Release = 2,
		Prepare = 3,
		Swing = 4
	}

	private enum PhysObjectThrowState
	{
		Windup = 0,
		Swing = 1,
		Release = 2,
		Prepare = 3
	}

	private enum RearingState
	{
		None = 0,
		Anticipate = 1,
		Rise = 2,
		Hold = 3,
		Settle = 4,
		Recover = 5
	}

	private enum CeilingState
	{
		Ground = 0,
		Charge = 1,
		Rise = 2,
		Attached = 3,
		Fall = 4
	}

	private enum VoiceLoopState
	{
		None = 0,
		Breathing = 1,
		Roam = 2,
		Chase = 3,
		Snatch = 4,
		DefensiveShake = 5,
		Stun = 6
	}

	internal enum PresentationTier
	{
		Full = 0,
		Reduced = 1,
		Off = 2
	}

	public enum State
	{
		Spawn = 0,
		Idle = 1,
		IdleBreaker = 2,
		Roam = 3,
		DiscoverPlayer = 4,
		Notice = 5,
		Chase = 6,
		Grab = 7,
		FindNearbyValuable = 8,
		SnatchPlayerToPoint = 9,
		SnatchFinish = 10,
		Disappointed = 11,
		Leave = 12,
		Stun = 13,
		StunEnd = 14,
		Death = 15,
		Despawn = 16,
		LookUnder = 17,
		DefensiveGrabShake = 18,
		GrabPhysObject = 19,
		ThrowPhysObject = 20,
		DisarmPlayerItem = 21,
		GrabPhysObjectHold = 22,
		DisarmPlayerItemHold = 23,
		GrabPhysObjectRelease = 24,
		DisarmPlayerItemRelease = 25,
		TongueRelease = 26,
		Search = 27,
		TongueAttackTell = 28,
		TongueDud = 29,
		JumpCharge = 30,
		Jump = 31,
		JumpLand = 32,
		BackToNavmesh = 33,
		Retarget = 34,
		RiderPanic = 35,
		Investigate = 36,
		Frustrated = 37,
		TongueReposition = 38,
		BackKickCharge = 39,
		BackKick = 40,
		BackKickRecover = 41,
		BackKickApproach = 42,
		BackKickTurn = 43,
		FrontPunchTell = 44,
		FrontPunch = 45,
		FrontPunchRecover = 46,
		TonguePullOut = 47
	}

	private enum LookUnderState
	{
		Follow = 0,
		Return = 1
	}

	private class TongueRetry
	{
		public int attemptCount;

		public State nextState = State.Idle;

		public Vector3 firstOffset;

		public Vector3 lastOffset;
	}

	[Serializable]
	public class MouthTongueProfile
	{
		public string mouthPoseName;

		public Vector3 localPosition;

		public Vector3 localEulerAngles;

		public Vector3 localScale = Vector3.one;

		public float tension = 0.5f;

		public float length = 1.15f;

		public float radius = 0.045f;

		public Vector3 initialLocalDirection = Vector3.forward;

		public float rootDirectionStiffness = 0.28f;

		public int rootTransitionBones = 3;

		public float rootTransitionBoneScale = 0.35f;

		public void Capture(SemiTentacle _tongue)
		{
			Transform transform = _tongue.transform;
			localPosition = transform.localPosition;
			localEulerAngles = transform.localEulerAngles;
			localScale = transform.localScale;
			tension = _tongue.tension;
			length = _tongue.length;
			radius = _tongue.radius;
			initialLocalDirection = _tongue.initialLocalDirection;
			rootDirectionStiffness = _tongue.rootDirectionStiffness;
			rootTransitionBones = _tongue.rootTransitionBones;
			rootTransitionBoneScale = _tongue.rootTransitionBoneScale;
		}

		public void Apply(SemiTentacle _tongue)
		{
			float num = Mathf.Max(0.05f, length);
			float num2 = Mathf.Max(0.002f, radius);
			int num3 = Mathf.Clamp(rootTransitionBones, 0, 6);
			float num4 = Mathf.Clamp(rootTransitionBoneScale, 0.15f, 1f);
			bool num5 = !Mathf.Approximately(_tongue.length, num) || !Mathf.Approximately(_tongue.radius, num2) || _tongue.initialLocalDirection != initialLocalDirection || _tongue.rootTransitionBones != num3 || !Mathf.Approximately(_tongue.rootTransitionBoneScale, num4);
			Transform transform = _tongue.transform;
			transform.localPosition = localPosition;
			transform.localRotation = Quaternion.Euler(localEulerAngles);
			transform.localScale = localScale;
			_tongue.tension = Mathf.Clamp01(tension);
			_tongue.length = num;
			_tongue.radius = num2;
			_tongue.initialLocalDirection = initialLocalDirection;
			_tongue.rootDirectionStiffness = Mathf.Clamp01(rootDirectionStiffness);
			_tongue.rootTransitionBones = num3;
			_tongue.rootTransitionBoneScale = num4;
			if (num5)
			{
				_tongue.RebuildTentacle();
			}
		}
	}

	[Serializable]
	public class EyesPupilLimiterProfile
	{
		public string eyesPoseName;

		public List<SemiEyes.PupilLimiterSettings> limiters = new List<SemiEyes.PupilLimiterSettings>();

		public void Capture(SemiEyes _semiEyes)
		{
			if (limiters == null)
			{
				limiters = new List<SemiEyes.PupilLimiterSettings>();
			}
			limiters.Clear();
			for (int i = 0; i < _semiEyes.PupilLimiterCountGet(); i++)
			{
				SemiEyes.PupilLimiterSettings pupilLimiterSettings = new SemiEyes.PupilLimiterSettings();
				pupilLimiterSettings.CopyFrom(_semiEyes.PupilLimiterGet(i));
				limiters.Add(pupilLimiterSettings);
			}
		}

		public void Apply(SemiEyes _semiEyes)
		{
			_semiEyes.PupilLimiterDefaultsSet();
			if (limiters != null)
			{
				for (int i = 0; i < limiters.Count && i < _semiEyes.PupilLimiterCountGet(); i++)
				{
					_semiEyes.PupilLimiterSet(i, limiters[i]);
				}
			}
		}
	}

	private enum RiderEjectState
	{
		None = 0,
		Windup = 1,
		Flight = 2,
		Contact = 3
	}

	[Space]
	public State currentState;

	private bool stateImpulse;

	private float stateTimer;

	private float stateTimerMax;

	[Space]
	public Enemy enemy;

	public Transform mouthTransform;

	public SemiMounting mounting;

	private EnemySnatcherSuspension suspension;

	private EnemyPitCheck enemyPitCheck;

	internal EnemySnatcherVisuals snatcherVisuals;

	private readonly Dictionary<int, double> groundingPoseSyncRequestTimes = new Dictionary<int, double>();

	private EnemySnatcherEyes snatcherEyes;

	private float referencesFindTimer;

	internal PresentationTier presentationTier;

	private float presentationFullTimer;

	private int faceEyesPose = -1;

	private int faceMouthPose = -1;

	private MouthTongueProfile activeMouthTongueProfile;

	private SemiTentacle activeMouthTongue;

	private SnatcherFacePoseSwitcher activeMouthTongueSwitcher;

	private int activeMouthTonguePose = -1;

	private Transform mouthTongueFollowTransform;

	private Vector3 mouthTongueFollowLocalPosition;

	private Quaternion mouthTongueFollowLocalRotation = Quaternion.identity;

	[HideInInspector]
	public bool eyesPupilLimiterMirror;

	[HideInInspector]
	public int eyesPupilLimiterMirrorSourceEye;

	[HideInInspector]
	public List<EyesPupilLimiterProfile> eyesPupilLimiterProfiles = new List<EyesPupilLimiterProfile>();

	[HideInInspector]
	public List<MouthTongueProfile> mouthTongueProfiles = new List<MouthTongueProfile>();

	[Space]
	public SpringQuaternion rotationSpring;

	private Quaternion rotationTarget;

	[Tooltip("heading error where the horse holds and pivots in place before setting off")]
	public float turnHoldAngle = 70f;

	[Tooltip("heading error where walking is back at full speed. between hold and free the walk eases in as the body comes around")]
	public float turnFreeAngle = 25f;

	[Tooltip("slowest the agent gets while waiting out a big turn. a tiny creep keeps pathing alive without reading as walking")]
	[Range(0f, 1f)]
	public float turnHoldSpeedScale = 0.04f;

	[Tooltip("chance a fresh big turn relaxes the body turn rate, so some turns sweep a wider arc like a horse carrying its momentum")]
	[Range(0f, 1f)]
	public float wideTurnChance = 0.35f;

	[Tooltip("slowest the body turn rate gets on a wide turn")]
	[Range(0.3f, 1f)]
	public float wideTurnRotationScale = 0.55f;

	[Tooltip("heading error a fresh turn needs before it can roll as a wide one")]
	public float wideTurnMinAngle = 45f;

	[Tooltip("movement speed multiplier reached once the full gallop spline owns the gait")]
	public float gallopMovementSpeedMultiplier = 2f;

	[Tooltip("seconds the movement speed takes to blend into and out of the gallop multiplier")]
	public float gallopMovementSpeedSmoothTime = 0.18f;

	[Space]
	public float teleportSpawnTime = 1.45f;

	public float teleportOutTime = 1.35f;

	internal const float TeleportAnimationSpeed = 1.5f;

	public float teleportLinearDamping = 12f;

	public float teleportAngularDamping = 10f;

	public float teleportMaxDampingAcceleration = 50f;

	[Space]
	public Vector3 riderSeatVisualLocalOffset = new Vector3(0f, -0.45f, 0f);

	public Vector3 riderSeatVisualLocalEuler;

	public float fleeSpeed = 20f;

	public float fleeAcceleration = 48f;

	public float gallopRigidbodySpeed = 40f;

	[Range(0.3f, 1f)]
	public float gallopPace = 0.7f;

	public float gallopHurtMinSpeed = 3f;

	public float gallopHurtForceMultiplier = 1.15f;

	[Range(0f, 1f)]
	public float gallopHurtLift = 0.15f;

	public Vector3 gallopHurtCenter = new Vector3(0f, 1.05f, 1.05f);

	public Vector3 gallopHurtSize = new Vector3(1.15f, 1.9f, 0.95f);

	private HurtCollider gallopHurtCollider;

	private BoxCollider gallopHurtBox;

	private bool gallopHurtActive;

	public float riderPanicMountTime = 3f;

	public float riderPanicTimeMin = 6f;

	public float riderPanicTimeMax = 10f;

	public float riderPanicSpeed = 20f;

	public float riderPanicAcceleration = 48f;

	public float riderPanicDestinationDistanceMin = 4f;

	public float riderPanicDestinationDistanceMax = 10f;

	public float riderPanicDestinationTimeMin = 0.2f;

	public float riderPanicDestinationTimeMax = 0.45f;

	public float riderPanicDestinationReachDistance = 1.25f;

	public float riderPanicTurnMultiplier = 3f;

	[Range(0f, 1f)]
	public float riderPanicAlignmentFloor = 0.85f;

	public float riderPanicEjectOutwardForce = 4f;

	public float riderPanicEjectUpForce = 3f;

	public float riderPanicEjectTorque = 3f;

	public float riderPanicEjectBodyUpSpeed = 3f;

	[Range(0f, 45f)]
	public float riderPanicEjectSpreadAngle = 12f;

	public float riderPanicEjectImpactHurtTime = 3f;

	public int riderPanicEjectImpactDamage = 55;

	public float riderRemountPunishTime = 6f;

	public float riderMinimumGrabTime = 4f;

	public float riderCameraAimStrength = 0.5f;

	public float riderCameraAimStrengthNoInput = 2f;

	private float rotationSpringSpeedBase;

	private float turnAlignmentScale = 1f;

	private float turnAlignmentVelocity;

	private float wideTurnScale = 1f;

	private float wideTurnRollWindowTimer;

	private float horseAgentSpeedRaw;

	private float horseScaledAgentSpeed = -1f;

	private float horseGallopSpeedScale = 1f;

	private float horseGallopSpeedScaleVelocity;

	private float riderPanicMountTimer;

	private float riderPanicTimer = -1f;

	private float riderPanicDestinationTimer;

	private float riderPanicEjectBodyImpulse;

	private float riderPanicEjectKickTimer;

	[Range(0f, 0.5f)]
	public float riderEjectChargeRelease = 0.2f;

	[Range(0.3f, 0.8f)]
	public float riderEjectKickContact = 0.5f;

	private RiderEjectState riderEjectState;

	private PlayerAvatar riderEjectPlayer;

	private Transform riderEjectHoof;

	private Collider riderEjectCollider;

	private float riderEjectTimer;

	private float riderEjectContactTime;

	[Space]
	[Space]
	public float backKickSenseDistance = 2.2f;

	[Range(5f, 80f)]
	public float backKickSenseAngle = 45f;

	public float backKickApproachDistance = 1.6f;

	public float backKickApproachTime = 4f;

	public float backKickTurnTime = 1.5f;

	public float backKickTurnMultiplier = 6f;

	public float backKickTurnSpeed = 540f;

	public float backKickChargeTime = 0.65f;

	public float backKickTime = 0.3f;

	public float backKickRecoverTime = 0.6f;

	[Range(0f, 60f)]
	public float backKickChargeBodyAngle = 10f;

	[Range(0f, 30f)]
	public float backKickBodyAngle = 20f;

	[Range(0f, 0.4f)]
	public float backKickChargeBodyDrop = 0.15f;

	public float backKickRotationStrength = 1.5f;

	public float backKickRotationResetSpeed = 3f;

	public float backKickCooldown = 4f;

	public float backKickHoofRadius = 0.18f;

	public int backKickDamage = 30;

	public float backKickLaunchForce = 65f;

	public float backKickLaunchUpForce = 22f;

	public float backKickLaunchTorque = 18f;

	[Range(0.05f, 1f)]
	public float backKickImpactStrength = 0.45f;

	public Sound soundBackKickCharge = new Sound
	{
		Sounds = Array.Empty<AudioClip>()
	};

	public Sound soundBackKick = new Sound
	{
		Sounds = Array.Empty<AudioClip>()
	};

	public Sound soundBackKickHit = new Sound
	{
		Sounds = Array.Empty<AudioClip>()
	};

	private float backKickCooldownTimer;

	private float backKickSenseTimer;

	private float backKickBodyPitch;

	private float backKickBodyHeight;

	private float backKickBodyStartPitch;

	private float backKickBodyStartHeight;

	private int backKickStrikeSamples;

	private readonly HashSet<PlayerAvatar> backKickHitPlayers = new HashSet<PlayerAvatar>();

	private readonly HashSet<PhysGrabObject> backKickHitObjects = new HashSet<PhysGrabObject>();

	private readonly Collider[] backKickOverlapBuffer = new Collider[64];

	private readonly List<SphereCollider> backKickHurtColliders = new List<SphereCollider>();

	private readonly List<Vector3> backKickPreviousHoofPositions = new List<Vector3>();

	[Space]
	public float frontPunchRange = 5f;

	public float frontPunchTellTime = 0.3f;

	public float frontPunchTime = 0.8f;

	public float frontPunchRecoverTime = 0.4f;

	public float frontPunchCooldown = 3f;

	public float frontPunchSpeed = 7f;

	[Range(0f, 35f)]
	public float frontPunchBodyAngle = 22f;

	public float frontPunchRotationStrength = 1.5f;

	public float frontPunchHoofRadius = 0.18f;

	public int frontPunchDamage = 15;

	public float frontPunchForce = 12f;

	public float frontPunchUpForce = 3f;

	public float frontPunchTumbleTime = 1f;

	public Sound soundFrontPunch = new Sound
	{
		Sounds = Array.Empty<AudioClip>(),
		Volume = 0.9f,
		PitchRandom = 0.04f,
		Doppler = 0f
	};

	private float frontPunchCooldownTimer;

	private float frontPunchSenseTimer;

	private float frontPunchBodyPitch;

	private Vector3 frontPunchDirection;

	private Vector3 frontPunchPreviousCenter;

	private readonly HashSet<PlayerAvatar> frontPunchHitPlayers = new HashSet<PlayerAvatar>();

	private readonly HashSet<PhysGrabObject> frontPunchHitObjects = new HashSet<PhysGrabObject>();

	private readonly Collider[] frontPunchOverlapBuffer = new Collider[64];

	private readonly List<SphereCollider> frontPunchHurtColliders = new List<SphereCollider>();

	private readonly List<Vector3> frontPunchPreviousHoofPositions = new List<Vector3>();

	public float idleBreakerCooldownMin = 60f;

	public float idleBreakerCooldownMax = 300f;

	[Space]
	[Tooltip("degrees the physical body pitches back while the spring pose folds the front legs")]
	[Range(0f, 75f)]
	public float rearingAngle = 48f;

	[Tooltip("playback speed for the complete rearing movement")]
	public float rearingAnimationSpeed = 1.6f;

	[Tooltip("seconds the horse stays grounded while shifting its weight onto the hind legs")]
	public float rearingAnticipationTime = 0.18f;

	[Tooltip("small nose-down weight shift before the hind legs drive the body upward")]
	[Range(0f, 15f)]
	public float rearingAnticipationAngle = 3.5f;

	[Tooltip("seconds the body takes to rise into the rear")]
	public float rearingRiseTime = 0.65f;

	[Tooltip("seconds the horse balances at the top")]
	public float rearingHoldTime = 0.8f;

	[Tooltip("seconds the body and front legs take to settle back down")]
	public float rearingSettleTime = 0.85f;

	[Tooltip("maximum extra seconds the front legs wait for the physical body to finish landing")]
	public float rearingLandingConfirmTime = 0.35f;

	[Tooltip("degrees from the grounded body pitch before the front legs can ground again")]
	[Range(0.1f, 15f)]
	public float rearingLandingPitchTolerance = 4f;

	[Tooltip("maximum pitch speed in degrees per second before the front legs can ground again")]
	public float rearingLandingAngularSpeed = 25f;

	[Tooltip("seconds the body takes to absorb the landing after the front feet return")]
	public float rearingRecoverTime = 0.28f;

	[Tooltip("small nose-down follow-through at the end of the descent")]
	[Range(0f, 12f)]
	public float rearingLandingAngle = 2.5f;

	[Tooltip("subtle degrees of living balance motion while the horse is upright")]
	[Range(0f, 8f)]
	public float rearingBalanceMotion = 1.25f;

	[Tooltip("cycles per second of the balancing correction at the top")]
	public float rearingBalanceSpeed = 0.8f;

	[Tooltip("physical rotation strength used by the suspension while rearing")]
	public float rearingRotationStrength = 1.1f;

	[Tooltip("how quickly the normal rigidbody rotation controller returns after the rear")]
	public float rearingRotationResetSpeed = 3f;

	[Tooltip("backward walk cycles per second when the hind legs scramble for balance")]
	public float rearingHindFastCadence = 2.4f;

	[Tooltip("small balancing cadence as the horse becomes steady")]
	public float rearingHindSteadyCadence = 0.4f;

	[Tooltip("hind-leg spline size during the quick backward steps")]
	[Range(0.01f, 1f)]
	public float rearingHindFastStride = 0.42f;

	[Tooltip("hind-leg spline size while becoming steady")]
	[Range(0.01f, 1f)]
	public float rearingHindSteadyStride = 0.12f;

	[Tooltip("seconds the walk shape takes to blend into the rearing hind steps")]
	public float rearingHindMotionBlendTime = 0.08f;

	[Space]
	[Range(0.1f, 0.95f)]
	public float jumpChargeDownPortion = 0.35f;

	public float jumpChargeDownHeight = -0.6f;

	public float jumpChargeUpHeight;

	[Range(0.15f, 0.98f)]
	public float jumpChargeRiseStartPortion = 0.92f;

	public float jumpChargeLaunchHeight = 0.08f;

	public float jumpChargeRiseForceMultiplier = 1.8f;

	[Range(0.1f, 1f)]
	public float jumpChargeRiseDampingMultiplier = 0.65f;

	public float jumpBodyHeightForce = 200f;

	public float jumpBodyHeightDamping = 28f;

	public float jumpBodyHeightMaxAcceleration = 120f;

	public float jumpBodyHeightTargetSmoothTime = 0.025f;

	public float jumpBodyHeightTargetMaxSpeed = 12f;

	public float jumpTurnMultiplier = 2f;

	public float jumpRigidbodyTurnSpeed = 20f;

	public float jumpAirTimeout = 4f;

	[Space]
	[Range(0f, 1f)]
	public float ceilingJumpChance = 0.3f;

	public float ceilingJumpCooldown = 12f;

	public float ceilingCheckInterval = 12f;

	[Range(1f, 60f)]
	public float ceilingStayTime = 18f;

	[Range(0.1f, 5f)]
	public float ceilingNavigationTimeout = 2f;

	[Range(2f, 12f)]
	public float ceilingRecoveryTime = 6f;

	public float ceilingMaximumHeight = 13f;

	public float ceilingCrouchHeight = 0.6f;

	public float ceilingCrouchTime = 0.3f;

	public float ceilingFlipSpeed = 720f;

	public float ceilingMoveSpeed = 7f;

	public float ceilingMoveAcceleration = 35f;

	public float ceilingBlockedTime = 0.6f;

	public float ceilingContactTolerance = 0.12f;

	public float ceilingSurfaceTolerance = 0.2f;

	public float ceilingScareMinimumDistance = 1.75f;

	public float ceilingScareMaximumDistance = 4f;

	public float ceilingScareSideDistance = 0.8f;

	[Range(0f, 5f)]
	public float ceilingWiggleAngle = 3f;

	[Range(1f, 8f)]
	public float ceilingWiggleFrequency = 4f;

	private float ceilingWigglePhase;

	private float ceilingWiggleBlend;

	private Sound ceilingMoveSound;

	private AudioSource ceilingMoveSource;

	private Rigidbody ceilingMoveAudioBody;

	private Vector3 ceilingMoveAudioPreviousPosition;

	private float ceilingMoveSoundTimer;

	private float ceilingMoveSoundNoiseSeed;

	private float ceilingScareCheckTimer;

	private float ceilingAggroCheckTimer;

	private CeilingState ceilingState;

	private float ceilingStateTimer;

	private float ceilingMinimumStayTime;

	private float ceilingWanderTimer;

	private float ceilingWanderRetryTimer;

	private float ceilingScareNoAggroTimer;

	private float ceilingScareOpportunityTimer;

	private PlayerAvatar ceilingScarePlayer;

	private float ceilingLaunchTimer;

	private float ceilingVisionTimer;

	private float ceilingVisionDistanceOriginal = -1f;

	private EnemyVision ceilingVision;

	private float ceilingCheckTimer;

	private float ceilingCooldownTimer;

	private float ceilingBlockedTimer;

	private float ceilingNavigationTimer;

	private float ceilingRoll;

	private float ceilingRotationOverrideTimer;

	private float ceilingMaxAngularVelocityOriginal = -1f;

	private Rigidbody ceilingRotationRigidbody;

	private Vector3 ceilingPoint;

	private Vector3 ceilingProgressPosition;

	private Vector3 ceilingSafePosition;

	private readonly Collider[] ceilingOverlapHits = new Collider[64];

	private readonly RaycastHit[] ceilingCastHits = new RaycastHit[64];

	private readonly List<CapsuleCollider> ceilingBodyColliders = new List<CapsuleCollider>();

	public float jumpLandTime = 0.8f;

	public float jumpLandCrouchHoldTime = 0.85f;

	public float jumpLandRecoverTime = 1.4f;

	public GameObject jumpLandSmokePrefab;

	public float jumpLandHurtRadius = 3f;

	public int jumpLandDamage = 20;

	public int jumpLandImpactDamage = 40;

	private float jumpLandHurtCooldownTimer;

	private GameObject jumpLandHurtObject;

	public GameObject jumpTakeoffParticlesPrefab;

	[Range(0.1f, 0.9f)]
	public float jumpLandDownPortion = 0.15f;

	[Range(0.2f, 1f)]
	public float jumpLandUpEndPortion = 0.75f;

	public float jumpLandCompression = -0.65f;

	public float jumpLandReboundHeight = 0.1f;

	public float jumpLandHorizontalDamping = 12f;

	public float jumpLandVerticalDamping = 16f;

	public float jumpLandAngularDamping = 10f;

	public float jumpLandMaxDampingAcceleration = 50f;

	public float jumpLandMaxDampingTorque = 50f;

	public float jumpLandSettleHoldTime = 0.1f;

	public float jumpLandSettleTimeout = 0.45f;

	public float jumpLandSettleHeightTolerance = 0.035f;

	public float jumpLandSettleVelocityTolerance = 0.35f;

	public float jumpLandSupportLossTime = 0.12f;

	[Space]
	public Sound soundBreathingLoop;

	public Sound soundRoamSingLoop;

	public Sound soundChaseLoop;

	public float runLoopFadeInSpeed = 2f;

	public float runLoopFadeOutSpeed = 3f;

	public Sound soundSnatchLoop;

	public Sound soundDefensiveShakeLoop;

	public Sound soundStunLoop;

	public float voiceLoopFadeOutSpeedMinimum = 3f;

	[Space(8f)]
	public Sound soundSpawn;

	public Sound soundDespawn;

	public Sound soundStunIntro;

	public Sound soundStunOutro;

	public Sound soundStunIntroSfx = new Sound
	{
		Sounds = Array.Empty<AudioClip>(),
		Volume = 0.5f,
		VolumeRandom = 0.05f,
		PitchRandom = 0.05f,
		Doppler = 0f
	};

	public Sound soundStunOutroSfx = new Sound
	{
		Sounds = Array.Empty<AudioClip>(),
		Volume = 0.5f,
		VolumeRandom = 0.05f,
		PitchRandom = 0.05f,
		Doppler = 0f
	};

	[Space(8f)]
	public Sound soundLookUnder = new Sound
	{
		Sounds = Array.Empty<AudioClip>(),
		Volume = 0.5f,
		VolumeRandom = 0f,
		PitchRandom = 0f,
		Doppler = 0f
	};

	public Sound soundLookUnderOutro = new Sound
	{
		Sounds = Array.Empty<AudioClip>(),
		Volume = 0.5f,
		VolumeRandom = 0f,
		PitchRandom = 0f,
		Doppler = 0f
	};

	public Sound soundTongueTell;

	public Sound soundTongueShoot;

	public Sound soundTongueAttach;

	public Sound soundTongueRelease;

	public Sound soundTongueFlingBuildUp = new Sound
	{
		Sounds = Array.Empty<AudioClip>(),
		Volume = 0.5f,
		VolumeRandom = 0f,
		PitchRandom = 0f,
		Doppler = 0f
	};

	public Sound soundTongueFling = new Sound
	{
		Sounds = Array.Empty<AudioClip>(),
		Volume = 0.5f,
		VolumeRandom = 0f,
		PitchRandom = 0f,
		Doppler = 0f
	};

	[Space(8f)]
	public Sound soundIdleBreaker01;

	public Sound soundIdleBreaker02;

	public Sound soundIdleBreaker03;

	public Sound soundRearingStart;

	public Sound soundRearingStop;

	[Space(8f)]
	public Sound soundNotice01;

	public Sound soundNotice02;

	public Sound soundNotice03;

	[Space(8f)]
	public Sound soundGrab01;

	public Sound soundGrab02;

	public Sound soundGrab03;

	[Space(8f)]
	public Sound soundDisappointed01;

	public Sound soundDisappointed02;

	public Sound soundDisappointed03;

	[Space(8f)]
	public Sound soundJumpCharge;

	public Sound soundJump;

	public Sound soundJumpExplosion = new Sound
	{
		Sounds = Array.Empty<AudioClip>(),
		Volume = 0.6f,
		VolumeRandom = 0.05f,
		PitchRandom = 0.03f,
		Doppler = 0f
	};

	public Sound soundJumpLift = new Sound
	{
		Sounds = Array.Empty<AudioClip>(),
		Volume = 0.5f,
		VolumeRandom = 0f,
		PitchRandom = 0f,
		Doppler = 0f
	};

	public Sound soundJumpWhoosh = new Sound
	{
		Sounds = Array.Empty<AudioClip>(),
		Volume = 0.6f,
		VolumeRandom = 0f,
		PitchRandom = 0f,
		Doppler = 0f
	};

	public Sound soundLand;

	public Sound soundJumpVoice = new Sound
	{
		Sounds = Array.Empty<AudioClip>(),
		Volume = 0.5f,
		VolumeRandom = 0f,
		PitchRandom = 0f,
		Doppler = 0f
	};

	public Sound soundLandVoice = new Sound
	{
		Sounds = Array.Empty<AudioClip>(),
		Volume = 0.5f,
		VolumeRandom = 0f,
		PitchRandom = 0f,
		Doppler = 0f
	};

	public Sound[] soundCeilingScareDrop = new Sound[3]
	{
		new Sound
		{
			Sounds = Array.Empty<AudioClip>(),
			Volume = 0.5f,
			VolumeRandom = 0f,
			PitchRandom = 0f,
			Doppler = 0f
		},
		new Sound
		{
			Sounds = Array.Empty<AudioClip>(),
			Volume = 0.5f,
			VolumeRandom = 0f,
			PitchRandom = 0f,
			Doppler = 0f
		},
		new Sound
		{
			Sounds = Array.Empty<AudioClip>(),
			Volume = 0.5f,
			VolumeRandom = 0f,
			PitchRandom = 0f,
			Doppler = 0f
		}
	};

	[Space(8f)]
	public Sound soundHurt;

	public Sound soundDeath;

	[Space]
	public float playerHoldForce = 12f;

	public float playerReleaseFlingForce = 25f;

	public float playerReleaseWindupTime = 1f;

	public float playerReleaseWindupDistance = 3f;

	public float playerReleaseWindupForceMultiplier = 2.5f;

	public float playerReleaseWindupRotationSpeed = 270f;

	public float playerReleaseFlingTorque = 45f;

	public float playerReleaseFlingTorqueMax = 200f;

	public float playerReleaseImpactHurtTime = 3f;

	public int playerReleaseImpactDamage = 55;

	[Space]
	[Range(4f, 6f)]
	public float mainAttackTimeMin = 4f;

	[Range(4f, 6f)]
	public float mainAttackTimeMax = 6f;

	public float mainAttackTimeoutTossOutwardForce = 12f;

	public float mainAttackTimeoutTossUpForce = 10f;

	public float mainAttackMissCooldown = 3f;

	[Range(1f, 3f)]
	public int mainAttackMissesBeforeRetarget = 3;

	public float tongueRetargetCooldown = 12f;

	public float tongueRepositionTime = 3.5f;

	public float tongueRepositionMinimumDistance = 0.5f;

	public float tongueRepositionMaximumDistance = 1.25f;

	[Space]
	[Range(3f, 6f)]
	public float attackPauseTimeMin = 3f;

	[Range(3f, 6f)]
	public float attackPauseTimeMax = 6f;

	public float playerAttackCooldownMin = 2f;

	public float playerAttackCooldownMax = 3f;

	public float frustratedSpeed = 20f;

	public float frustratedAcceleration = 48f;

	public float frustratedDestinationDistanceMin = 3.5f;

	public float frustratedDestinationDistanceMax = 7f;

	public float frustratedDestinationTimeMin = 0.2f;

	public float frustratedDestinationTimeMax = 0.45f;

	public float frustratedDestinationReachDistance = 1.25f;

	public float frustratedTurnMultiplier = 3f;

	[Range(0f, 1f)]
	public float frustratedAlignmentFloor = 0.85f;

	public float frustratedVoiceTimeMin = 1.25f;

	public float frustratedVoiceTimeMax = 2.75f;

	[Space]
	public float tongueAttackRange = 5f;

	public float tongueAttackTellTime = 1f;

	public float tongueWhipTime = 0.5f;

	public float tongueWhipLength = 6f;

	public float tongueWhipPlayerOvershoot = 5f;

	public float tongueWhipRadius = 0.08f;

	public float tongueAttackRecoveryTime = 1.5f;

	public float tongueAttackTellBodyTurnMultiplier = 2.5f;

	public float tongueAttackTellHeadTurnMultiplier = 2.5f;

	public float chasePlayerDistance = 2f;

	public float chasePlayerDistanceBuffer = 0.2f;

	public float chaseIdleMoveTime = 1.5f;

	public float chaseSpeed = 15.6f;

	public float chaseAcceleration = 23.4f;

	public float chaseRigidbodySpeed = 10f;

	public float chaseDirectLeadDistance = 0.75f;

	public float chaseDirectStepHeight = 0.35f;

	public float chaseDirectGroundWidth = 0.4f;

	public float tongueDisarmHoldTime = 0.15f;

	public float tonguePhysObjectHoldTime = 0.75f;

	public float tonguePhysObjectWrapTimeout = 2.5f;

	public float tonguePhysObjectMaximumDistance = 20f;

	public float tonguePhysObjectLineOfSightLostTime = 2f;

	public float tonguePhysObjectHoldForce = 14f;

	public float tonguePhysObjectMoveTorque = 10f;

	public float tonguePhysObjectThrowForce = 20f;

	public float tonguePhysObjectThrowForceMax = 100f;

	public float tonguePhysObjectThrowTorque = 45f;

	public float tonguePhysObjectThrowTorqueMax = 200f;

	public float tonguePhysObjectThrowUp = 0.35f;

	[Range(0f, 89f)]
	public float tonguePhysObjectThrowConeAngle = 45f;

	public float tonguePhysObjectThrowWindupTime = 1f;

	public float tonguePhysObjectThrowWindupDistance = 3f;

	public float tonguePhysObjectThrowPullback = 2f;

	public float tonguePhysObjectThrowPrepareTime = 0.6f;

	public float tonguePhysObjectThrowWindupForceMultiplier = 2f;

	public float tonguePhysObjectThrowWindupRotationSpeed = 270f;

	public float tongueFlingStrength = 3f;

	public float tongueFlingWindupRevolutions = 2.5f;

	public float tongueFlingReleaseRotationSpeed = 1440f;

	public float tonguePhysObjectThrowSwingDistance = 0.6f;

	public float tonguePhysObjectThrowTime = 0.2f;

	public float tongueDudTimeout = 1f;

	public float tonguePlayerCaptureTimeout = 2.5f;

	public float tongueReleaseSyncTimeout = 2f;

	public float tongueRetractTimeout = 2f;

	[Space]
	public float stuckPhysObjectTime = 3f;

	public float stuckPhysObjectRange = 3f;

	public float stuckPhysObjectCheckInterval = 0.2f;

	[Space]
	public float lookUnderHeight = -0.75f;

	public float lookUnderTime = 5f;

	public float lookUnderSpeed = 1.5f;

	public float lookUnderStartRange = 3f;

	public float lookUnderLostSightTime = 3f;

	public float lookUnderReturnTime = 10f;

	public float lookUnderRetryTime = 2f;

	public float lookUnderAttackDelay = 0.75f;

	public float lookUnderCheckHeight = 1.25f;

	public float lookUnderTargetOffNavmeshTime = 0.25f;

	public float lookUnderConditionHoldTime = 0.35f;

	[Space]
	public float tonguePullOutTime = 6f;

	public float tonguePullOutSpeed = 1.25f;

	public float tonguePullOutDistance = 4f;

	public float tonguePullOutCloseDistance = 0.4f;

	[Space]
	public float chaseVisionMemoryTime = 1f;

	public float searchTime = 8f;

	public float searchSpeed = 6f;

	public float searchAcceleration = 10f;

	public float searchReachDistance = 1f;

	public float investigateTime = 5f;

	public float investigateReachDistance = 1f;

	[Space]
	public float backToNavmeshTime = 3f;

	public float backToNavmeshSpeed = 3f;

	public float navmeshRecoveryCheckInterval = 0.2f;

	public float navmeshRecoveryLostTime = 0.4f;

	public float stuckRecoveryTime = 4f;

	public float stuckJumpTime = 6.5f;

	public float stuckDespawnTime = 30f;

	public float stuckProgressDistance = 1.5f;

	public float recoveryJumpDistance = 3f;

	public float recoveryJumpClearance = 0.35f;

	[Space]
	public float mainAttackCooldown = 12f;

	public float defensiveAttackRange = 2.25f;

	public float defensiveAttackTime = 2.5f;

	public float defensiveAttackCooldownMin = 5f;

	public float defensiveAttackCooldownMax = 12f;

	public float defensiveShakeHeight = 0.8f;

	public float defensiveShakeSpeed = 18f;

	public float defensiveShakeHoldForce = 18f;

	[Space]
	public ParticleSystem particleImpact;

	public ParticleSystem particleBits;

	public ParticleSystem particleDirectionalBits;

	public int deathImpactAmount = 4;

	public int deathBitsAmount = 28;

	public int deathDirectionalBitsAmount = 20;

	public Vector2 deathImpactLifetime = new Vector2(0.22f, 0.38f);

	public Vector2 deathImpactSize = new Vector2(1.1f, 1.9f);

	public Vector2 deathBitsLifetime = new Vector2(0.9f, 1.55f);

	public Vector2 deathBitsSpeed = new Vector2(2.5f, 5.5f);

	public Vector2 deathBitsSize = new Vector2(0.06f, 0.16f);

	public Vector2 deathDirectionalBitsSpeed = new Vector2(4.5f, 8f);

	[Range(0f, 1f)]
	public float deathDirectionalBitsSpread = 0.4f;

	public float deathBitsGravity = 1.75f;

	public float deathBitsSpawnRadius = 0.25f;

	public float deathChargeTime = 0.28f;

	public Color deathEffectColor = new Color(1f, 0f, 0.65942335f);

	public Color deathBodyColor = new Color(0.28f, 0f, 0.18463854f);

	private EnemySnatcherDeathVisual deathVisual;

	[Space]
	public float deathTime = 3f;

	public Vector2 deathSpringForce = new Vector2(10f, 35f);

	public float deathLiftDistance = 1.5f;

	public float deathLiftMultiplier = 2f;

	public float deathZapRange = 5f;

	public Vector2 deathZapInterval = new Vector2(0.65f, 0.18f);

	public Vector2 deathZapChance = new Vector2(0.3f, 1f);

	public Vector2 deathZapSpeed = new Vector2(6f, 14f);

	private float deathZapTimer;

	private readonly Collider[] deathZapOverlaps = new Collider[128];

	private readonly RaycastHit[] deathZapHits = new RaycastHit[64];

	private readonly List<Component> deathZapTargets = new List<Component>();

	public float deathLiftStrength = 18f;

	public float deathLiftDamping = 7f;

	public float deathDrag = 8f;

	public float deathAngularDrag = 6f;

	public float deathSpinSpeed = 180f;

	public float deathSpinStrength = 14f;

	public Vector2 deathBuildUpPitch = new Vector2(0.7f, 2f);

	public Sound soundDeathBuildUpLoop = new Sound
	{
		Volume = 1f,
		VolumeRandom = 0f,
		PitchRandom = 0f,
		Doppler = 0f,
		FalloffMultiplier = 1f
	};

	private Vector3 deathFloatPosition;

	private float deathElapsed = -1f;

	private int idleBreakerIndex;

	private State idleBreakerReturnState = State.Idle;

	private RearingState rearingState;

	private float rearingStateTimer;

	private int noticeIndex;

	private int grabIndex;

	private int disappointedIndex;

	private State jumpReturnState = State.Idle;

	private Vector3 jumpTargetPosition;

	private float jumpLaunchUp;

	private float jumpLaunchSide;

	private float jumpChargeTime;

	private float jumpProbeTimer;

	private float jumpLandMotionTimer;

	private float jumpLandSettleTimer;

	private float jumpLandSupportLossTimer;

	private float jumpLandRearmTimer;

	private float loopBreathingOverrideTimer;

	private float loopRoamSingOverrideTimer;

	private float runLoopVolume;

	private float loopSnatchOverrideTimer;

	private float loopDefensiveShakeOverrideTimer;

	private float loopStunOverrideTimer;

	private VoiceLoopState voiceLoopState;

	private PlayerAvatar playerTarget;

	private PhysGrabObject tonguePhysObjectTarget;

	private State tongueAttackTellNextState = State.Idle;

	private TongueTargetType tongueAttackTellTargetType;

	private int tongueAttackTellTargetViewID;

	private int tongueAttackTellGrabIndex;

	private TongueTargetType tongueWhipTargetType;

	private State tongueWhipNextState = State.Idle;

	private PhysGrabObject tongueWhipPhysObjectTarget;

	private int tongueWhipGrabIndex;

	private Vector3 tongueWhipOrigin;

	private Vector3 tongueWhipDirection;

	private float tongueWhipDistance;

	private float tongueWhipPreviousDistance;

	private TongueTargetType tongueTargetType;

	private Transform tongueTargetTransform;

	private Transform tonguePlayerTargetTransform;

	private Transform tonguePointTargetTransform;

	private Vector3 tongueTargetPoint;

	private int tongueTargetViewID;

	private int tongueCommandSequence;

	private int tongueAppliedSequence = -1;

	private int tonguePhysObjectWrapReportSequence = -1;

	private int tonguePhysObjectWrapReadySequence = -1;

	private int tonguePhysObjectUnwrapReportSequence = -1;

	private int tonguePhysObjectUnwrapReadySequence = -1;

	private int tonguePhysObjectDisarmSequence = -1;

	private int tonguePlayerUnwrapReportSequence = -1;

	private int tonguePlayerUnwrapReadySequence = -1;

	private int tonguePlayerThrowSequence = -1;

	private int tonguePlayerAttachedSequence = -1;

	private int tonguePlayerReachedSequence = -1;

	private int tonguePlayerReachedReportSequence = -1;

	private float tonguePlayerReachedReportTimer;

	private float tonguePhysObjectWrapReportTimer;

	private float tonguePhysObjectUnwrapReportTimer;

	private float tonguePlayerUnwrapReportTimer;

	private TongueCommandState tongueCommandState;

	private PhysObjectThrowState physObjectThrowState;

	private Vector3 physObjectThrowDirection;

	private Vector3 physObjectThrowTorqueDirection;

	private Vector3 physObjectThrowWindupPosition;

	private Vector3 physObjectThrowPreparePosition;

	private Vector3 physObjectThrowPrepareVelocity;

	private Vector3 physObjectThrowPrepareAngularVelocity;

	private Vector3 physObjectThrowSwingAngularVelocity;

	private Rigidbody tongueHoldMotionRigidbody;

	private Vector3 tongueHoldPreviousTarget;

	private Vector3 tongueHoldTargetVelocity;

	private float tongueHoldMotionTimer;

	private Vector3 physObjectThrowWindupOffset;

	private Vector3 physObjectThrowStepPosition;

	private float physObjectThrowStepTimer;

	private readonly List<Collider> physObjectThrowColliders = new List<Collider>();

	private State tongueReleaseNextState = State.Idle;

	private State tonguePhysObjectReleaseNextState = State.ThrowPhysObject;

	private Vector3 agentDestination;

	private Vector3 chaseLastSeenPosition;

	private Vector3 searchDestination;

	private Vector3 discoverLookPosition;

	private Vector3 backToNavmeshPosition;

	private float backToNavmeshPositionTimer;

	private float navmeshRecoveryCheckTimer;

	private float navmeshRecoveryLostTimer;

	private float navmeshRecoveryRequestTimer;

	private float stuckTimer = -1f;

	private float stuckJumpTimer;

	private float stuckCheckTimer;

	private Vector3 jumpStartPosition;

	private float stuckProgressTimer;

	private Vector3 stuckPosition;

	private Vector3 recoveryJumpPosition;

	private float recoveryJumpTargetTimer;

	private int recoveryAttemptCount;

	private readonly Vector3[] recoveryAttemptPositions = new Vector3[8];

	private readonly RaycastHit[] recoveryJumpHits = new RaycastHit[32];

	private float idleBreakerCooldownTimer = -1f;

	private float grabAggroCooldownTimer;

	private float chaseVisionMemoryTimer;

	private bool ceilingTargetTracked;

	private float chaseIdleMoveTimer;

	private float chaseDirectMoveTimer = -1f;

	private float chaseDirectCheckTimer;

	private float chaseDirectPathTimer;

	private Vector3 chaseDirectDestination;

	private float searchGiveUpTimer;

	private float investigateGiveUpTimer;

	private int lookUnderCheckFrame = -1;

	private float lookUnderCheckFixedTime;

	private Vector3 lookUnderCheckPosition;

	private Vector3 lookUnderCheckTargetPosition;

	private float lookUnderCheckHeightCached;

	private int lookUnderCheckMask;

	private bool lookUnderCheckNavmesh;

	private bool lookUnderCheckResult;

	private float lookUnderConditionTimer;

	private float lookUnderLostSightTimer;

	private float lookUnderRetryTimer;

	private PlayerAvatar lookUnderAttackPlayer;

	private int lookUnderAttackAttempts;

	private State tonguePullOutNextState;

	private Vector3 tonguePullOutDirection;

	private Vector3 tonguePullOutStartPosition;

	private float tonguePullOutClearTimer;

	private Vector3 lookUnderProgressPosition;

	private Vector3 lookUnderReturnPosition;

	private LookUnderState lookUnderState;

	private Collider[] lookUnderColliders;

	private float playerHoldOverrideTimer;

	private float playerHoldOverrideHeight;

	private float playerHoldOverrideForce;

	private float playerTumbleRetryTimer;

	private float playerTumbleOverrideTimer;

	private float tonguePlayerCaptureTimer;

	private float physObjectHoldOverrideTimer;

	private float tonguePhysObjectLineOfSightLostTimer;

	private float tongueAttackRecoveryTimer;

	private float frustratedDestinationTimer;

	private float frustratedDestinationRetryTimer;

	private float riderPanicDestinationRetryTimer;

	private float frustratedVoiceTimer;

	private float mainAttackCooldownTimer;

	private float attackPauseTimer;

	private float attackAggroLostTimer;

	private float tongueAttackCooldownCeilingTime;

	private float mainAttackMissPendingTimer;

	private float mainAttackTimer;

	private float stuckPhysObjectCheckTimer;

	private int mainAttackSequence = -1;

	private float tongueAttackCrouchTimer;

	private float tongueRepositionRetryTimer;

	private float tongueRepositionDestinationTimer;

	private Vector3 tongueRepositionPlayerPosition;

	private Vector3 tongueRepositionStartPosition;

	private Vector3 playerReleaseImpulse;

	private Vector3 playerReleaseTorqueDirection;

	private Rigidbody tongueFlingRotationRigidbody;

	private float tongueFlingRotationLimitOriginal;

	private float tongueFlingRotationTimer;

	private Quaternion tongueFlingPreviousRotation;

	private float tongueFlingWindupAngle;

	private Vector3 tongueFlingWaveOffset;

	private float tongueFlingWaveDuration;

	private int tongueFlingWaveTimestamp;

	private PlayerReleaseState playerReleaseState;

	private Vector3 playerReleaseWindupPosition;

	private Vector3 playerReleasePreparePosition;

	private Vector3 playerReleasePrepareVelocity;

	private Vector3 playerReleasePrepareAngularVelocity;

	private Vector3 playerReleaseSwingAngularVelocity;

	private float playerReleaseWindupSafetyTimer;

	private readonly Dictionary<PlayerAvatar, TongueRetry> tongueRetries = new Dictionary<PlayerAvatar, TongueRetry>();

	private readonly Dictionary<PlayerAvatar, float> defensiveAttackPlayerCooldowns = new Dictionary<PlayerAvatar, float>();

	private readonly List<PlayerAvatar> defensiveAttackPlayerCooldownRemove = new List<PlayerAvatar>();

	private readonly Dictionary<PlayerAvatar, float> playerAttackCooldowns = new Dictionary<PlayerAvatar, float>();

	private readonly List<PlayerAvatar> playerAttackCooldownRemove = new List<PlayerAvatar>();

	private readonly Dictionary<PlayerAvatar, float> riderRemountPunishCooldowns = new Dictionary<PlayerAvatar, float>();

	private readonly List<PlayerAvatar> riderRemountPunishCooldownRemove = new List<PlayerAvatar>();

	private readonly List<AudioSource> runtimeLoopSources = new List<AudioSource>();

	private readonly HashSet<AudioSource> runtimeSoundSources = new HashSet<AudioSource>();

	private readonly List<PhysGrabber> physObjectGrabbers = new List<PhysGrabber>();

	private readonly RaycastHit[] tongueAttackHits = new RaycastHit[32];

	private readonly RaycastHit[] lookUnderHits = new RaycastHit[8];

	private readonly Collider[] lookUnderStandOverlaps = new Collider[16];

	private readonly Collider[] stuckPhysObjectOverlaps = new Collider[32];

	private int groundMask;

	private int triggersMask;

	private Transform rigidbodyFollowTarget;

	private Vector3 rigidbodyFollowTargetLocalPosition;

	private Quaternion rigidbodyFollowTargetLocalRotation;

	private bool mountingVisualAnchorReady;

	private PlayerTumble riderCollisionTumble;

	private readonly List<(Collider host, Collider rider)> riderCollisionPairs = new List<(Collider, Collider)>();

	private readonly Vector3[] navMeshPathCorners = new Vector3[64];

	private const float RescueDistance = 2f;

	private const float TongueGrabDistance = 1f;

	private const float JumpLandingMaximumTime = 2f;

	internal static readonly AnimationCurve JumpLandingRecoveryCurve = new AnimationCurve(new Keyframe(0f, 0f, 0f, 0f), new Keyframe(0.15f, 0.035f, 0.65f, 0.65f), new Keyframe(0.4f, 0.7f, 1.8f, 1.8f), new Keyframe(0.7f, 0.96f, 0.3f, 0.3f), new Keyframe(1f, 1f, 0f, 0f));

	private const int RearingIdleBreakerIndex = 3;

	private float TeleportSpawnDuration => Mathf.Max(0.1f, teleportSpawnTime) / 1.5f;

	internal float TeleportOutDuration => Mathf.Max(0.1f, teleportOutTime) / 1.5f;

	internal float GallopPace => Mathf.Clamp(gallopPace, 0.3f, 1f);

	internal bool BackKickActive
	{
		get
		{
			if (currentState != State.BackKickTurn && currentState != State.BackKickCharge && currentState != State.BackKick)
			{
				return currentState == State.BackKickRecover;
			}
			return true;
		}
	}

	internal bool FrontPunchActive
	{
		get
		{
			if (currentState != State.FrontPunchTell && currentState != State.FrontPunch)
			{
				return currentState == State.FrontPunchRecover;
			}
			return true;
		}
	}

	internal float FrontPunchPoseWeight
	{
		get
		{
			if (currentState != State.FrontPunchTell)
			{
				if (currentState != State.FrontPunch)
				{
					if (currentState != State.FrontPunchRecover)
					{
						return 0f;
					}
					return 1f - Mathf.SmoothStep(0f, 1f, stateTimer / Mathf.Max(0.1f, frontPunchRecoverTime));
				}
				return 1f;
			}
			return Mathf.SmoothStep(0f, 1f, stateTimer / Mathf.Max(0.1f, frontPunchTellTime));
		}
	}

	internal float FrontPunchElapsed
	{
		get
		{
			if (currentState != State.FrontPunchTell)
			{
				return frontPunchTellTime + ((currentState == State.FrontPunchRecover) ? frontPunchTime : 0f) + stateTimer;
			}
			return stateTimer;
		}
	}

	internal bool CeilingAttached => ceilingState == CeilingState.Attached;

	internal bool CeilingAirborne
	{
		get
		{
			if (ceilingState != CeilingState.Rise)
			{
				return ceilingState == CeilingState.Fall;
			}
			return true;
		}
	}

	internal bool CeilingActive => ceilingState != CeilingState.Ground;

	internal bool CeilingPhysicsActive
	{
		get
		{
			if (!CeilingAttached)
			{
				if (CeilingAirborne)
				{
					return currentState != State.JumpLand;
				}
				return false;
			}
			return true;
		}
	}

	internal bool CeilingLandingAllowed
	{
		get
		{
			if (ceilingState != CeilingState.Rise && !CeilingAttached)
			{
				if (CeilingAirborne)
				{
					if ((bool)enemy && enemy.HasRigidbody)
					{
						return Vector3.Dot(enemy.Rigidbody.transform.up, Vector3.up) > 0.85f;
					}
					return false;
				}
				return true;
			}
			return false;
		}
	}

	internal float DeathDuration => Mathf.Clamp(deathTime, 0.2f, 3f);

	private float DeathChargeDuration => Mathf.Max(0.1f, DeathDuration - Mathf.Min(TeleportOutDuration, DeathDuration - 0.1f));

	internal bool DeathActive => deathElapsed >= 0f;

	internal float DeathProgress => Mathf.Clamp01(Mathf.Max(0f, deathElapsed) / DeathDuration);

	internal float DeathChargeProgress => Mathf.Clamp01(Mathf.Max(0f, deathElapsed) / DeathChargeDuration);

	internal float DeathBuildUpWeight
	{
		get
		{
			if (!DeathActive)
			{
				return 0f;
			}
			if (!snatcherVisuals)
			{
				return 1f;
			}
			return snatcherVisuals.TeleportOutVisibility;
		}
	}

	internal bool LookUnderActive
	{
		get
		{
			if (currentState != State.LookUnder)
			{
				return tongueAttackCrouchTimer > 0f;
			}
			return true;
		}
	}

	internal float VisualTurnHeadingYaw => rotationTarget.eulerAngles.y;

	internal float JumpLandingMaximumDuration => Mathf.Max(2f, JumpLandDuration() + Mathf.Max(0.1f, jumpLandSettleTimeout) + 1f);

	internal float JumpLandingRecoveryDuration => Mathf.Max(0.1f, jumpLandRecoverTime);

	internal bool TongueAttackTellActive => currentState == State.TongueAttackTell;

	internal float TongueAttackTellElapsed
	{
		get
		{
			if (!TongueAttackTellActive)
			{
				return 0f;
			}
			return stateTimer;
		}
	}

	internal float TongueAttackTellProgress
	{
		get
		{
			if (!TongueAttackTellActive)
			{
				return 0f;
			}
			return Mathf.Clamp01(stateTimer / Mathf.Max(0.1f, (stateTimerMax > 0f) ? stateTimerMax : tongueAttackTellTime));
		}
	}

	internal float TongueWhipDuration => Mathf.Max(0.1f, tongueWhipTime);

	internal bool FrustratedActive => currentState == State.Frustrated;

	internal bool RearingGaitActive
	{
		get
		{
			if (!FrontPunchActive)
			{
				if (IdleBreakerIsRearing())
				{
					if (rearingState != RearingState.Anticipate && rearingState != RearingState.Rise && rearingState != RearingState.Hold && rearingState != RearingState.Settle)
					{
						return rearingState == RearingState.Recover;
					}
					return true;
				}
				return false;
			}
			return true;
		}
	}

	internal bool RearingRecoverActive
	{
		get
		{
			if (currentState != State.FrontPunchRecover)
			{
				if (IdleBreakerIsRearing())
				{
					return rearingState == RearingState.Recover;
				}
				return false;
			}
			return true;
		}
	}

	internal bool RearingPoseActive
	{
		get
		{
			if (currentState != State.FrontPunchTell && currentState != State.FrontPunch)
			{
				if (IdleBreakerIsRearing())
				{
					if (rearingState != RearingState.Rise && rearingState != RearingState.Hold)
					{
						return rearingState == RearingState.Settle;
					}
					return true;
				}
				return false;
			}
			return true;
		}
	}

	private float RearingAnimationSpeedGet()
	{
		return Mathf.Max(0.1f, rearingAnimationSpeed);
	}

	internal Vector2 RearingHindStepMotion()
	{
		if (!IdleBreakerIsRearing())
		{
			return Vector2.zero;
		}
		float num = RearingAnimationSpeedGet();
		switch (rearingState)
		{
		case RearingState.Rise:
		{
			float num3 = Mathf.Clamp01(rearingStateTimer / Mathf.Max(0.1f, rearingRiseTime));
			float t2 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(num3 / 0.7f));
			return new Vector2(Mathf.Lerp(rearingHindFastCadence, rearingHindSteadyCadence, t2) * num, Mathf.Lerp(rearingHindFastStride, rearingHindSteadyStride, t2));
		}
		case RearingState.Settle:
		{
			float num2 = Mathf.Clamp01(rearingStateTimer / Mathf.Max(0.1f, rearingSettleTime));
			float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(num2 / 0.18f));
			return new Vector2(Mathf.Lerp(rearingHindSteadyCadence, rearingHindFastCadence, t) * num, Mathf.Lerp(rearingHindSteadyStride, rearingHindFastStride, t));
		}
		default:
			return Vector2.zero;
		}
	}

	private void Awake()
	{
		SnatcherReferencesFind(_force: true);
		RigidbodyFollowTargetCapture();
		groundMask = LayerMask.GetMask("Default");
		triggersMask = LayerMask.GetMask("Triggers");
		rotationTarget = base.transform.rotation;
		rotationSpringSpeedBase = rotationSpring.speed;
	}

	private void Start()
	{
		if (!GetComponent<EnemySnatcherBackKickHurt>())
		{
			base.gameObject.AddComponent<EnemySnatcherBackKickHurt>().snatcher = this;
		}
		if (enemy.HasJump)
		{
			enemy.Jump.SnatcherRuntimeReset();
		}
		JumpAutomaticDisable();
	}

	private void Update()
	{
		SnatcherReferencesFindTick();
		CeilingRotationOverrideTick();
		CeilingVisionTick();
		CeilingMoveAudioTick();
		jumpLandHurtCooldownTimer = Mathf.Max(0f, jumpLandHurtCooldownTimer - Time.deltaTime);
		JumpAutomaticDisable();
		if (TerminalStateTick() || !LevelGenerator.Instance.Generated)
		{
			return;
		}
		PresentationTierTick();
		PlayerEyesLogic();
		MountingLogic();
		OverrideTimerTick();
		CeilingStateTick();
		if (tonguePlayerReachedReportTimer > 0f)
		{
			tonguePlayerReachedReportTimer -= Time.deltaTime;
		}
		if (tonguePhysObjectWrapReportTimer > 0f)
		{
			tonguePhysObjectWrapReportTimer -= Time.deltaTime;
		}
		if (tonguePhysObjectUnwrapReportTimer > 0f)
		{
			tonguePhysObjectUnwrapReportTimer -= Time.deltaTime;
		}
		if (tonguePlayerUnwrapReportTimer > 0f)
		{
			tonguePlayerUnwrapReportTimer -= Time.deltaTime;
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			ChaseVisionTick();
			chaseIdleMoveTimer = Mathf.Max(0f, chaseIdleMoveTimer - Time.deltaTime);
			AttackAggroTick();
			attackPauseTimer = Mathf.Max(0f, attackPauseTimer - Time.deltaTime);
			frontPunchCooldownTimer = Mathf.Max(0f, frontPunchCooldownTimer - Time.deltaTime);
			frontPunchSenseTimer = Mathf.Max(0f, frontPunchSenseTimer - Time.deltaTime);
			if (idleBreakerCooldownTimer < 0f)
			{
				IdleBreakerCooldownSet();
			}
			if (idleBreakerCooldownTimer > 0f)
			{
				idleBreakerCooldownTimer -= Time.deltaTime;
			}
			if (grabAggroCooldownTimer > 0f)
			{
				grabAggroCooldownTimer -= Time.deltaTime;
			}
			TongueAttackCooldownTick();
			if (mainAttackMissPendingTimer > 0f)
			{
				mainAttackMissPendingTimer -= Time.deltaTime;
			}
			if (playerTumbleRetryTimer > 0f)
			{
				playerTumbleRetryTimer -= Time.deltaTime;
			}
			if (playerTumbleOverrideTimer > 0f)
			{
				playerTumbleOverrideTimer -= Time.deltaTime;
			}
			if (stuckPhysObjectCheckTimer > 0f)
			{
				stuckPhysObjectCheckTimer -= Time.deltaTime;
			}
			if (lookUnderRetryTimer > 0f)
			{
				lookUnderRetryTimer = Mathf.Max(0f, lookUnderRetryTimer - Time.deltaTime);
			}
			if (frustratedDestinationRetryTimer > 0f)
			{
				frustratedDestinationRetryTimer -= Time.deltaTime;
			}
			if (riderPanicDestinationRetryTimer > 0f)
			{
				riderPanicDestinationRetryTimer -= Time.deltaTime;
			}
			if (SemiFunc.PerSecond(2f, this))
			{
				DefensiveAttackPlayerCooldownTick();
				PlayerAttackCooldownTick();
				RiderRemountPunishTick();
			}
		}
		if (stateTimer < stateTimerMax)
		{
			stateTimer += Time.deltaTime;
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			TonguePlayerGripSafetyTick();
			TonguePlayerCaptureLogic();
			StuckRecoveryTick();
			EnemySystemStateTriggers();
			JumpStateLogic();
			NavmeshRecoveryLogic();
			GapJumpTick();
			MainAttackTimeoutTick();
			BackKickSenseTick();
			DefensiveAttackLogic();
			IdleBreakerLogic();
			HorseMovementTick();
			TonguePhysObjectGripSafetyTick();
		}
		StateMachine();
		LookUnderAttackTick();
		TongueAttackCrouchTick();
		PlayLoopSoundLogic();
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			HorseAgentSpeedApply();
			TongueAttachConfirmLogic();
		}
		RotationSpringApply();
		CeilingMovementOverride();
	}

	private void PresentationTierTick()
	{
		Camera camera = (((bool)GameDirector.instance && (bool)GameDirector.instance.MainCamera) ? GameDirector.instance.MainCamera : Camera.main);
		if (!enemy || !camera)
		{
			presentationTier = PresentationTier.Full;
			return;
		}
		float num = Vector3.Distance(camera.transform.position, base.transform.position);
		float num2 = ((RenderSettings.fogEndDistance > 0f) ? (RenderSettings.fogEndDistance + 5f) : (camera.farClipPlane + 5f));
		if (num >= num2)
		{
			presentationFullTimer = 0f;
			presentationTier = PresentationTier.Off;
			return;
		}
		if ((enemy.HasOnScreen && enemy.OnScreen.OnScreenLocal) || num < 8f)
		{
			presentationFullTimer = 0.3f;
		}
		bool num3 = presentationFullTimer > 0f;
		if (presentationFullTimer > 0f)
		{
			presentationFullTimer = Mathf.Max(0f, presentationFullTimer - Time.deltaTime);
		}
		if (num3)
		{
			presentationTier = PresentationTier.Full;
		}
		else
		{
			presentationTier = PresentationTier.Reduced;
		}
	}

	private void FixedUpdate()
	{
		MountingRiderCollisionTick();
		if (DeathActive)
		{
			DeathPhysicsTick();
			DeathZapTick();
			return;
		}
		JumpAutomaticDisable();
		JumpLaunchPhysicsTick();
		TeleportPhysicsTick();
		RiderEjectPhysicsTick();
		BackKickPhysicsTick();
		FrontPunchPhysicsTick();
		RiderEjectTrajectoryPhysicsTick();
		RearingPhysicsTick();
		JumpPhysicsTick();
		CeilingPhysicsTick();
		PlayerHoldLogic();
		PhysObjectHoldLogic();
	}

	public override void OnDisable()
	{
		FullReset();
		base.OnDisable();
	}

	public override void OnPlayerEnteredRoom(Player _newPlayer)
	{
		if (!PhotonNetwork.IsMasterClient)
		{
			return;
		}
		if (gallopHurtActive)
		{
			base.photonView.RPC("GallopHurtRPC", _newPlayer, true);
		}
		TongueCommandSnapshot(_newPlayer);
		TongueAttackTellSnapshot(_newPlayer);
		if (currentState == State.TonguePullOut)
		{
			base.photonView.RPC("SetStateTonguePullOutRPC", _newPlayer, (int)tonguePullOutNextState, grabIndex, LookUnderAttackActive(playerTarget) ? lookUnderAttackAttempts : (-1));
		}
		JumpStateSnapshot(_newPlayer);
		FaceExpressionSnapshot(_newPlayer);
		base.photonView.RPC("CeilingStateRPC", _newPlayer, (int)ceilingState, (int)jumpReturnState, ceilingPoint, ceilingStateTimer, ceilingMinimumStayTime);
		GroundingPoseSyncSnapshot(_newPlayer);
		if (CeilingActive && (bool)playerTarget && (bool)playerTarget.photonView)
		{
			base.photonView.RPC("SetPlayerTargetRPC", _newPlayer, playerTarget.photonView.ViewID);
		}
		if (CeilingAttached)
		{
			base.photonView.RPC("UpdateStateRPC", _newPlayer, (int)currentState);
		}
		if (BackKickActive || FrontPunchActive || currentState == State.BackKickApproach)
		{
			if ((bool)playerTarget && (bool)playerTarget.photonView)
			{
				base.photonView.RPC("SetPlayerTargetRPC", _newPlayer, playerTarget.photonView.ViewID);
			}
			base.photonView.RPC("UpdateStateRPC", _newPlayer, (int)currentState);
		}
	}

	public override void OnMasterClientSwitched(Player _newMasterClient)
	{
		if (_newMasterClient.IsLocal && FrontPunchActive)
		{
			UpdateState(State.FrontPunchRecover);
		}
		if (!_newMasterClient.IsLocal || !CeilingActive || !enemy || !enemy.HasRigidbody)
		{
			return;
		}
		ceilingSafePosition = enemy.Rigidbody.rb.position;
		if (CeilingAttached)
		{
			if (!CeilingSupport(enemy.Rigidbody.rb.position, out var _point))
			{
				CeilingDrop();
				return;
			}
			ceilingPoint = _point;
		}
		ceilingRoll = Vector3.Angle(Vector3.up, enemy.Rigidbody.transform.up);
		ceilingProgressPosition = enemy.Rigidbody.rb.position;
		ceilingBlockedTimer = 0f;
		CeilingMovementOverride();
	}

	public void FaceExpressionSet(int _eyesPose, int _mouthPose)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (faceEyesPose != _eyesPose || faceMouthPose != _mouthPose) && FaceExpressionApply(_eyesPose, _mouthPose) && SemiFunc.IsMultiplayer())
		{
			base.photonView.RPC("FaceExpressionRPC", RpcTarget.Others, (byte)_eyesPose, (byte)_mouthPose);
		}
	}

	private bool FaceExpressionApply(int _eyesPose, int _mouthPose)
	{
		FaceExpressionReceiverFind();
		if (!snatcherEyes || !snatcherEyes.facePoseSwitcher)
		{
			return false;
		}
		SnatcherFacePoseSwitcher facePoseSwitcher = snatcherEyes.facePoseSwitcher;
		if (_eyesPose < 0 || _eyesPose >= facePoseSwitcher.eyesPoseNames.Length)
		{
			return false;
		}
		if (_mouthPose < 0 || _mouthPose >= facePoseSwitcher.mouthPoseNames.Length)
		{
			return false;
		}
		bool num = faceEyesPose != _eyesPose;
		bool flag = faceMouthPose != _mouthPose;
		faceEyesPose = _eyesPose;
		faceMouthPose = _mouthPose;
		snatcherEyes.FaceExpressionApply(_eyesPose, _mouthPose);
		if (num)
		{
			EyesPupilLimiterProfileApply(facePoseSwitcher.eyesPoseNames[_eyesPose]);
		}
		if (flag)
		{
			MouthTongueProfileApply(facePoseSwitcher.mouthPoseNames[_mouthPose]);
		}
		return true;
	}

	private void FaceExpressionReceiverFind()
	{
		if (!snatcherEyes)
		{
			SnatcherReferencesFind();
		}
	}

	private void SnatcherReferencesFindTick()
	{
		if (!SnatcherReferencesReady())
		{
			if (referencesFindTimer <= 0f)
			{
				SnatcherReferencesFind();
			}
			if (referencesFindTimer > 0f)
			{
				referencesFindTimer -= Time.deltaTime;
			}
		}
	}

	private bool SnatcherReferencesReady()
	{
		if ((bool)enemyPitCheck && (bool)snatcherVisuals && (bool)snatcherEyes && (bool)suspension)
		{
			return mounting;
		}
		return false;
	}

	private Transform SnatcherRoot()
	{
		EnemyParent enemyParent = (((bool)enemy && (bool)enemy.EnemyParent) ? enemy.EnemyParent : GetComponentInParent<EnemyParent>(includeInactive: true));
		if (!enemyParent)
		{
			return base.transform;
		}
		return enemyParent.transform;
	}

	private void SnatcherReferencesFind(bool _force = false)
	{
		if (SnatcherReferencesReady() || (!_force && referencesFindTimer > 0f))
		{
			return;
		}
		referencesFindTimer = 1f;
		Transform transform = SnatcherRoot();
		if (!enemyPitCheck)
		{
			enemyPitCheck = GetComponent<EnemyPitCheck>();
		}
		if (!snatcherVisuals)
		{
			snatcherVisuals = transform.GetComponentInChildren<EnemySnatcherVisuals>(includeInactive: true);
		}
		if (!snatcherVisuals && (bool)enemy)
		{
			EnemySnatcherVisuals[] array = UnityEngine.Object.FindObjectsByType<EnemySnatcherVisuals>(FindObjectsInactive.Include, FindObjectsSortMode.None);
			foreach (EnemySnatcherVisuals enemySnatcherVisuals in array)
			{
				if (!(enemySnatcherVisuals.enemy != enemy))
				{
					snatcherVisuals = enemySnatcherVisuals;
					break;
				}
			}
		}
		if (!snatcherEyes && (bool)snatcherVisuals)
		{
			snatcherEyes = snatcherVisuals.GetComponentInChildren<EnemySnatcherEyes>(includeInactive: true);
		}
		if (!snatcherEyes)
		{
			snatcherEyes = transform.GetComponentInChildren<EnemySnatcherEyes>(includeInactive: true);
		}
		if (!suspension && (bool)enemy && enemy.HasRigidbody && (bool)enemy.Rigidbody)
		{
			suspension = enemy.Rigidbody.GetComponent<EnemySnatcherSuspension>();
		}
		if (!suspension)
		{
			suspension = transform.GetComponentInChildren<EnemySnatcherSuspension>(includeInactive: true);
		}
		if (!mounting && (bool)enemy && enemy.HasRigidbody && (bool)enemy.Rigidbody)
		{
			mounting = enemy.Rigidbody.GetComponent<SemiMounting>();
		}
		if (!mounting)
		{
			mounting = transform.GetComponentInChildren<SemiMounting>(includeInactive: true);
		}
		if ((bool)mounting)
		{
			mounting.MinimumGrabTimeSet(Mathf.Max(4f, riderMinimumGrabTime));
		}
	}

	public bool EyesPupilLimiterSetupReferences(out SnatcherFacePoseSwitcher _switcher, out SemiEyes _semiEyes)
	{
		FaceExpressionReceiverFind();
		_switcher = (snatcherEyes ? snatcherEyes.facePoseSwitcher : null);
		_semiEyes = (snatcherEyes ? snatcherEyes.semiEyes : null);
		if ((bool)_switcher)
		{
			return _semiEyes;
		}
		return false;
	}

	public bool EyesPupilLimiterProfileHas(string _eyesPoseName)
	{
		return EyesPupilLimiterProfileFind(_eyesPoseName) != null;
	}

	public bool EyesPupilLimiterProfileCapture()
	{
		if (!EyesPupilLimiterSetupReferences(out var _switcher, out var _semiEyes))
		{
			return false;
		}
		string text = _switcher.EyesPoseName();
		if (string.IsNullOrEmpty(text))
		{
			return false;
		}
		EyesPupilLimiterProfile eyesPupilLimiterProfile = EyesPupilLimiterProfileFind(text);
		if (eyesPupilLimiterProfile == null)
		{
			if (eyesPupilLimiterProfiles == null)
			{
				eyesPupilLimiterProfiles = new List<EyesPupilLimiterProfile>();
			}
			eyesPupilLimiterProfile = new EyesPupilLimiterProfile
			{
				eyesPoseName = text
			};
			eyesPupilLimiterProfiles.Add(eyesPupilLimiterProfile);
		}
		eyesPupilLimiterProfile.Capture(_semiEyes);
		return true;
	}

	public bool EyesPupilLimiterProfileApply(string _eyesPoseName)
	{
		if (!EyesPupilLimiterSetupReferences(out var _, out var _semiEyes))
		{
			return false;
		}
		EyesPupilLimiterProfile eyesPupilLimiterProfile = EyesPupilLimiterProfileFind(_eyesPoseName);
		if (eyesPupilLimiterProfile == null)
		{
			_semiEyes.PupilLimiterDefaultsSet();
			return false;
		}
		eyesPupilLimiterProfile.Apply(_semiEyes);
		return true;
	}

	private EyesPupilLimiterProfile EyesPupilLimiterProfileFind(string _eyesPoseName)
	{
		if (eyesPupilLimiterProfiles == null || string.IsNullOrEmpty(_eyesPoseName))
		{
			return null;
		}
		foreach (EyesPupilLimiterProfile eyesPupilLimiterProfile in eyesPupilLimiterProfiles)
		{
			if (eyesPupilLimiterProfile != null && string.Equals(eyesPupilLimiterProfile.eyesPoseName, _eyesPoseName, StringComparison.OrdinalIgnoreCase))
			{
				return eyesPupilLimiterProfile;
			}
		}
		return null;
	}

	public bool MouthTongueSetupReferences(out SnatcherFacePoseSwitcher _switcher, out SemiTentacle _tongue)
	{
		FaceExpressionReceiverFind();
		_tongue = (snatcherVisuals ? snatcherVisuals.tongue : null);
		_switcher = (snatcherEyes ? snatcherEyes.facePoseSwitcher : null);
		if ((bool)_switcher)
		{
			return _tongue;
		}
		return false;
	}

	public bool MouthTongueProfileHas(string _mouthPoseName)
	{
		return MouthTongueProfileFind(_mouthPoseName) != null;
	}

	public bool MouthTongueProfileCapture()
	{
		if (!MouthTongueSetupReferences(out var _switcher, out var _tongue))
		{
			return false;
		}
		string text = _switcher.MouthPoseName();
		if (string.IsNullOrEmpty(text))
		{
			return false;
		}
		MouthTongueProfile mouthTongueProfile = MouthTongueProfileFind(text);
		if (mouthTongueProfile == null)
		{
			if (mouthTongueProfiles == null)
			{
				mouthTongueProfiles = new List<MouthTongueProfile>();
			}
			mouthTongueProfile = new MouthTongueProfile
			{
				mouthPoseName = text
			};
			mouthTongueProfiles.Add(mouthTongueProfile);
		}
		mouthTongueProfile.Capture(_tongue);
		return true;
	}

	public bool MouthTongueProfileApply(string _mouthPoseName)
	{
		MouthTongueProfile mouthTongueProfile = MouthTongueProfileFind(_mouthPoseName);
		if (mouthTongueProfile == null)
		{
			MouthTongueProfileFollowReset();
			return false;
		}
		if (!MouthTongueSetupReferences(out var _switcher, out var _tongue))
		{
			MouthTongueProfileFollowReset();
			return false;
		}
		mouthTongueProfile.Apply(_tongue);
		MouthTongueProfileFollowSetup(mouthTongueProfile, _switcher, _tongue);
		MouthTongueProfileFollowApply();
		return true;
	}

	internal void MouthTongueProfileTick()
	{
		if (!MouthTongueSetupReferences(out var _switcher, out var _tongue))
		{
			MouthTongueProfileFollowReset();
			return;
		}
		if (activeMouthTongueProfile != null && activeMouthTongue == _tongue && activeMouthTongueSwitcher == _switcher && activeMouthTonguePose == _switcher.mouthPose && mouthTongueFollowTransform == _switcher.faceBounceTransform)
		{
			MouthTongueProfileFollowApply();
			return;
		}
		MouthTongueProfile mouthTongueProfile = MouthTongueProfileFind(_switcher.MouthPoseName());
		if (mouthTongueProfile == null)
		{
			MouthTongueProfileFollowReset();
			return;
		}
		if (activeMouthTongueProfile != mouthTongueProfile || activeMouthTongue != _tongue || activeMouthTongueSwitcher != _switcher || mouthTongueFollowTransform != _switcher.faceBounceTransform)
		{
			mouthTongueProfile.Apply(_tongue);
			MouthTongueProfileFollowSetup(mouthTongueProfile, _switcher, _tongue);
		}
		MouthTongueProfileFollowApply();
	}

	private void MouthTongueProfileFollowSetup(MouthTongueProfile _profile, SnatcherFacePoseSwitcher _switcher, SemiTentacle _tongue)
	{
		activeMouthTongueProfile = _profile;
		activeMouthTongue = _tongue;
		activeMouthTongueSwitcher = _switcher;
		activeMouthTonguePose = (_switcher ? _switcher.mouthPose : (-1));
		mouthTongueFollowTransform = (_switcher ? _switcher.faceBounceTransform : null);
		mouthTongueFollowLocalPosition = Vector3.zero;
		mouthTongueFollowLocalRotation = Quaternion.identity;
		Transform transform = (_tongue ? _tongue.transform : null);
		Transform transform2 = (transform ? transform.parent : null);
		Transform transform3 = (mouthTongueFollowTransform ? mouthTongueFollowTransform.parent : null);
		if ((bool)transform2 && (bool)transform3)
		{
			Vector3 position = transform2.TransformPoint(_profile.localPosition);
			Vector3 point = transform3.InverseTransformPoint(position);
			mouthTongueFollowLocalPosition = Matrix4x4.TRS(mouthTongueFollowTransform.localPosition, mouthTongueFollowTransform.localRotation, Vector3.one).inverse.MultiplyPoint3x4(point);
			Quaternion quaternion = transform2.rotation * Quaternion.Euler(_profile.localEulerAngles);
			Quaternion rotation = transform3.rotation * mouthTongueFollowTransform.localRotation;
			mouthTongueFollowLocalRotation = Quaternion.Inverse(rotation) * quaternion;
		}
	}

	private void MouthTongueProfileFollowApply()
	{
		if (activeMouthTongueProfile != null && (bool)activeMouthTongue)
		{
			Transform transform = activeMouthTongue.transform;
			if ((bool)mouthTongueFollowTransform && (bool)transform.parent && mouthTongueFollowTransform.IsChildOf(transform.parent))
			{
				transform.SetPositionAndRotation(mouthTongueFollowTransform.TransformPoint(mouthTongueFollowLocalPosition), mouthTongueFollowTransform.rotation * mouthTongueFollowLocalRotation);
			}
			else
			{
				transform.localPosition = activeMouthTongueProfile.localPosition;
				transform.localRotation = Quaternion.Euler(activeMouthTongueProfile.localEulerAngles);
			}
			transform.localScale = activeMouthTongueProfile.localScale;
		}
	}

	private void MouthTongueProfileFollowReset()
	{
		activeMouthTongueProfile = null;
		activeMouthTongue = null;
		activeMouthTongueSwitcher = null;
		activeMouthTonguePose = -1;
		mouthTongueFollowTransform = null;
		mouthTongueFollowLocalPosition = Vector3.zero;
		mouthTongueFollowLocalRotation = Quaternion.identity;
	}

	private MouthTongueProfile MouthTongueProfileFind(string _mouthPoseName)
	{
		if (mouthTongueProfiles == null || string.IsNullOrEmpty(_mouthPoseName))
		{
			return null;
		}
		foreach (MouthTongueProfile mouthTongueProfile in mouthTongueProfiles)
		{
			if (mouthTongueProfile != null && string.Equals(mouthTongueProfile.mouthPoseName, _mouthPoseName, StringComparison.OrdinalIgnoreCase))
			{
				return mouthTongueProfile;
			}
		}
		return null;
	}

	private void FaceExpressionSnapshot(Player _player)
	{
		if (faceEyesPose >= 0 && faceMouthPose >= 0)
		{
			base.photonView.RPC("FaceExpressionRPC", _player, (byte)faceEyesPose, (byte)faceMouthPose);
		}
	}

	private void TongueAttackTellSnapshot(Player _player)
	{
		if (currentState == State.TongueAttackTell && !TongueAttackTellTargetLost())
		{
			base.photonView.RPC("SetStateTongueAttackTellRPC", _player, (int)tongueAttackTellTargetType, tongueAttackTellTargetViewID, (int)tongueAttackTellNextState, tongueAttackTellGrabIndex, tongueAttackCrouchTimer > 0f, LookUnderAttackActive(playerTarget) ? lookUnderAttackAttempts : (-1));
		}
	}

	private void JumpStateSnapshot(Player _player)
	{
		if (_player != null && SemiFunc.IsMultiplayer() && JumpStateActive())
		{
			base.photonView.RPC("JumpStateSnapshotRPC", _player, (int)currentState, jumpTargetPosition, stateTimer, stateTimerMax);
		}
	}

	[PunRPC]
	private void FaceExpressionRPC(byte _eyesPose, byte _mouthPose, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && (faceEyesPose != _eyesPose || faceMouthPose != _mouthPose))
		{
			FaceExpressionApply(_eyesPose, _mouthPose);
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
		case State.IdleBreaker:
			StateIdleBreaker();
			break;
		case State.Roam:
			StateRoam();
			break;
		case State.Investigate:
			StateInvestigate();
			break;
		case State.DiscoverPlayer:
			StateDiscoverPlayer();
			break;
		case State.Notice:
			StateNotice();
			break;
		case State.Chase:
			StateChase();
			break;
		case State.LookUnder:
			StateLookUnder();
			break;
		case State.Search:
			StateSearch();
			break;
		case State.TongueAttackTell:
			StateTongueAttackTell();
			break;
		case State.TongueDud:
			StateTongueDud();
			break;
		case State.Grab:
			StateGrab();
			break;
		case State.TonguePullOut:
			StateTonguePullOut();
			break;
		case State.FindNearbyValuable:
		case State.SnatchPlayerToPoint:
		case State.SnatchFinish:
			StateGrabFling();
			break;
		case State.DefensiveGrabShake:
			StateDefensiveGrabShake();
			break;
		case State.TongueRelease:
			StateTongueRelease();
			break;
		case State.DisarmPlayerItem:
			StateDisarmPlayerItem();
			break;
		case State.GrabPhysObject:
			StateGrabPhysObject();
			break;
		case State.DisarmPlayerItemHold:
			StateDisarmPlayerItemHold();
			break;
		case State.GrabPhysObjectHold:
			StateGrabPhysObjectHold();
			break;
		case State.DisarmPlayerItemRelease:
			StateDisarmPlayerItemRelease();
			break;
		case State.GrabPhysObjectRelease:
			StateGrabPhysObjectRelease();
			break;
		case State.ThrowPhysObject:
			StateThrowPhysObject();
			break;
		case State.Disappointed:
			StateDisappointed();
			break;
		case State.Leave:
			StateLeave();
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
		case State.BackToNavmesh:
			StateBackToNavmesh();
			break;
		case State.Retarget:
			StateRetarget();
			break;
		case State.Frustrated:
			StateFrustrated();
			break;
		case State.TongueReposition:
			StateTongueReposition();
			break;
		case State.RiderPanic:
			StateRiderPanic();
			break;
		case State.BackKickCharge:
			StateBackKickCharge();
			break;
		case State.BackKick:
			StateBackKick();
			break;
		case State.BackKickRecover:
			StateBackKickRecover();
			break;
		case State.BackKickApproach:
			StateBackKickApproach();
			break;
		case State.BackKickTurn:
			StateBackKickTurn();
			break;
		case State.FrontPunchTell:
			StateFrontPunchTell();
			break;
		case State.FrontPunch:
			StateFrontPunch();
			break;
		case State.FrontPunchRecover:
			StateFrontPunchRecover();
			break;
		case State.Stun:
			StateStun();
			break;
		case State.StunEnd:
			StateStunEnd();
			break;
		case State.Death:
			StateDeath();
			break;
		case State.Despawn:
			StateDespawn();
			break;
		}
	}

	private void StateSpawn()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = TeleportSpawnDuration;
			jumpReturnState = State.Spawn;
			jumpStartPosition = (enemy.HasRigidbody ? enemy.Rigidbody.transform.position : base.transform.position);
			jumpTargetPosition = jumpStartPosition + base.transform.forward;
			VoiceSoundPlay(soundSpawn);
			AgentReset();
			RigidbodyReset();
			TeleportSpawnIn();
		}
		TeleportMovementOverride();
		if (enemy.HasStateStunned)
		{
			enemy.StateStunned.OverrideDisable(0.5f);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && !(stateTimer < stateTimerMax) && (!snatcherVisuals || !snatcherVisuals.TeleportVisualActive()))
		{
			if (enemy.HasJump && enemy.HasRigidbody)
			{
				JumpLandingBegin();
			}
			else
			{
				UpdateState(State.Idle);
			}
		}
	}

	private void StateIdle()
	{
		loopBreathingOverrideTimer = 0.1f;
		RotationTrackVelocity();
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = UnityEngine.Random.Range(10f, 45f);
			if (!CeilingActive)
			{
				PlayerTargetAssign(null);
			}
			AgentReset();
			RigidbodyReset();
		}
		if (!SemiFunc.EnemySpawnIdlePause() && SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (CeilingAttached || stateTimer >= stateTimerMax)
			{
				UpdateState(State.Roam);
			}
			if (SemiFunc.EnemyForceLeave(enemy))
			{
				UpdateState(State.Leave);
			}
		}
	}

	private void StateIdleBreaker()
	{
		loopBreathingOverrideTimer = 0.1f;
		RotationTrackVelocity();
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			AgentReset();
			RigidbodyReset();
			AudioSource audioSource = PlayIdleBreaker(idleBreakerIndex);
			if (IdleBreakerIsRearing())
			{
				float num = rearingAnticipationTime + rearingRiseTime + rearingHoldTime + rearingSettleTime + rearingRecoverTime;
				stateTimerMax = num / RearingAnimationSpeedGet() + Mathf.Max(0f, rearingLandingConfirmTime);
				RearingStateSet(RearingState.Anticipate);
			}
			else
			{
				stateTimerMax = (audioSource ? audioSource.clip.length : 1f);
				RearingStateSet(RearingState.None);
			}
		}
		if (IdleBreakerIsRearing())
		{
			RearingStateMachine();
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				if (rearingState == RearingState.None)
				{
					UpdateState(IdleBreakerNextState());
				}
				if (SemiFunc.EnemyForceLeave(enemy))
				{
					UpdateState(State.Leave);
				}
			}
		}
		else if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (stateTimer >= stateTimerMax)
			{
				UpdateState(IdleBreakerNextState());
			}
			if (SemiFunc.EnemyForceLeave(enemy))
			{
				UpdateState(State.Leave);
			}
		}
	}

	private void IdleBreakerLogic()
	{
		if (!MountingRiderClaimed() && !(idleBreakerCooldownTimer > 0f) && IdleBreakerStateAllowed(currentState))
		{
			idleBreakerReturnState = currentState;
			IdleBreakerCooldownSet();
			int maxExclusive = ((!CeilingAttached && (bool)snatcherVisuals && snatcherVisuals.RearingPoseReady()) ? 4 : 3);
			SetStateIdleBreaker(UnityEngine.Random.Range(0, maxExclusive), idleBreakerReturnState);
		}
	}

	private bool IdleBreakerStateAllowed(State _state)
	{
		if (CeilingActive && !CeilingAttached)
		{
			return false;
		}
		if (_state != State.Idle && _state != State.Roam && _state != State.Investigate && _state != State.Chase)
		{
			return _state == State.Search;
		}
		return true;
	}

	private State IdleBreakerNextState()
	{
		if (idleBreakerReturnState == State.Roam)
		{
			return State.Roam;
		}
		if (idleBreakerReturnState == State.Investigate)
		{
			return State.Investigate;
		}
		if (idleBreakerReturnState == State.Search)
		{
			if (!PlayerTargetLost())
			{
				return State.Search;
			}
			return State.Roam;
		}
		if (idleBreakerReturnState == State.Chase)
		{
			if (!PlayerTargetLost())
			{
				return State.Chase;
			}
			return State.Roam;
		}
		return State.Idle;
	}

	private void IdleBreakerCooldownSet()
	{
		float minInclusive = Mathf.Max(1f, Mathf.Min(idleBreakerCooldownMin, idleBreakerCooldownMax));
		float maxInclusive = Mathf.Max(minInclusive, Mathf.Max(idleBreakerCooldownMin, idleBreakerCooldownMax));
		idleBreakerCooldownTimer = UnityEngine.Random.Range(minInclusive, maxInclusive);
	}

	private bool IdleBreakerIsRearing()
	{
		if (currentState == State.IdleBreaker)
		{
			return idleBreakerIndex == 3;
		}
		return false;
	}

	private void RearingStateMachine()
	{
		rearingStateTimer += Time.deltaTime * RearingAnimationSpeedGet();
		for (int i = 0; i < 5; i++)
		{
			RearingState rearingState = this.rearingState;
			switch (this.rearingState)
			{
			case RearingState.Anticipate:
				RearingStateAnticipate();
				break;
			case RearingState.Rise:
				RearingStateRise();
				break;
			case RearingState.Hold:
				RearingStateHold();
				break;
			case RearingState.Settle:
				RearingStateSettle();
				break;
			case RearingState.Recover:
				RearingStateRecover();
				break;
			}
			if (this.rearingState == rearingState)
			{
				break;
			}
		}
	}

	private void RearingStateAnticipate()
	{
		float num = Mathf.Max(0.05f, rearingAnticipationTime);
		if (rearingStateTimer >= num)
		{
			RearingStateSet(RearingState.Rise, rearingStateTimer - num);
		}
	}

	private void RearingStateRise()
	{
		float num = Mathf.Max(0.1f, rearingRiseTime);
		if (rearingStateTimer >= num)
		{
			RearingStateSet(RearingState.Hold, rearingStateTimer - num);
		}
	}

	private void RearingStateHold()
	{
		float num = Mathf.Max(0f, rearingHoldTime);
		if (rearingStateTimer >= num)
		{
			RearingStateSet(RearingState.Settle, rearingStateTimer - num);
		}
	}

	private void RearingStateSettle()
	{
		float num = Mathf.Max(0.1f, rearingSettleTime);
		if (rearingStateTimer >= num && SemiFunc.IsMasterClientOrSingleplayer())
		{
			float num2 = num + Mathf.Max(0f, rearingLandingConfirmTime) * RearingAnimationSpeedGet();
			if (RearingLandingReady() || rearingStateTimer >= num2)
			{
				RearingRecoverSet();
			}
		}
	}

	private void RearingStateRecover()
	{
		float num = Mathf.Max(0.05f, rearingRecoverTime);
		if (rearingStateTimer >= num && SemiFunc.IsMasterClientOrSingleplayer())
		{
			bool num2 = !snatcherVisuals || snatcherVisuals.RearingRecoveryComplete();
			float num3 = (snatcherVisuals ? snatcherVisuals.RearingRecoveryTimeout() : 0.5f);
			if (num2 || rearingStateTimer >= num + Mathf.Max(0.1f, num3) * RearingAnimationSpeedGet())
			{
				RearingStateSet(RearingState.None);
			}
		}
	}

	private bool RearingLandingReady()
	{
		if (!enemy || !enemy.HasRigidbody || !enemy.Rigidbody)
		{
			return true;
		}
		if (!suspension)
		{
			suspension = enemy.Rigidbody.GetComponent<EnemySnatcherSuspension>();
		}
		if ((bool)suspension)
		{
			return suspension.RearingLandingReady(rearingLandingAngle, rearingLandingPitchTolerance, rearingLandingAngularSpeed);
		}
		return true;
	}

	private void RearingRecoverSet()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			RearingStateSet(RearingState.Recover);
			if (SemiFunc.IsMultiplayer())
			{
				base.photonView.RPC("RearingRecoverRPC", RpcTarget.Others);
			}
		}
	}

	private void RearingStateSet(RearingState _state, float _elapsed = 0f)
	{
		if (rearingState != _state)
		{
			rearingState = _state;
			rearingStateTimer = Mathf.Max(0f, _elapsed);
			PlayRearing(_state);
		}
	}

	private float RearingPitch()
	{
		switch (rearingState)
		{
		case RearingState.Anticipate:
			return Mathf.Lerp(0f, rearingAnticipationAngle, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(rearingStateTimer / Mathf.Max(0.05f, rearingAnticipationTime))));
		case RearingState.Rise:
			return Mathf.Lerp(rearingAnticipationAngle, 0f - rearingAngle, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(rearingStateTimer / Mathf.Max(0.1f, rearingRiseTime))));
		case RearingState.Hold:
		{
			float num = Mathf.Sin(Mathf.Clamp01(rearingStateTimer / Mathf.Max(0.01f, rearingHoldTime)) * MathF.PI);
			return 0f - rearingAngle + Mathf.Sin(rearingStateTimer * MathF.PI * 2f * rearingBalanceSpeed) * rearingBalanceMotion * num;
		}
		case RearingState.Settle:
			return Mathf.Lerp(0f - rearingAngle, rearingLandingAngle, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(rearingStateTimer / Mathf.Max(0.1f, rearingSettleTime))));
		case RearingState.Recover:
			return Mathf.Lerp(rearingLandingAngle, 0f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(rearingStateTimer / Mathf.Max(0.05f, rearingRecoverTime))));
		default:
			return 0f;
		}
	}

	private float RearingTorqueStrength()
	{
		return rearingState switch
		{
			RearingState.Anticipate => rearingRotationStrength * 0.5f, 
			RearingState.Rise => rearingRotationStrength * Mathf.Lerp(1.4f, 0.85f, Mathf.Clamp01(rearingStateTimer / Mathf.Max(0.1f, rearingRiseTime))), 
			RearingState.Hold => rearingRotationStrength * 0.65f, 
			RearingState.Settle => rearingRotationStrength * 0.85f, 
			RearingState.Recover => rearingRotationStrength * 0.6f, 
			_ => rearingRotationStrength, 
		};
	}

	private void RearingPhysicsTick()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && IdleBreakerIsRearing() && (bool)enemy && enemy.HasRigidbody && (bool)enemy.Rigidbody)
		{
			if (!suspension)
			{
				suspension = enemy.Rigidbody.GetComponent<EnemySnatcherSuspension>();
			}
			enemy.Rigidbody.DisableFollowRotation(0.1f, rearingRotationResetSpeed);
			if ((bool)suspension)
			{
				suspension.OverrideRearingPitch(RearingPitch(), RearingTorqueStrength());
			}
		}
	}

	private void StateRoam()
	{
		loopRoamSingOverrideTimer = 0.1f;
		RotationTrackVelocity();
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = 8f;
			if (!CeilingActive)
			{
				PlayerTargetAssign(null);
			}
			AgentReset();
			RigidbodyReset();
			if (SemiFunc.IsMasterClientOrSingleplayer() && !CeilingAttached && !SemiFunc.EnemyRoamPoint(enemy, out agentDestination))
			{
				UpdateState(State.Idle);
				return;
			}
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (CeilingAttached)
		{
			if (!CeilingWanderTry() && enemy.HasNavMeshAgent && (bool)enemy.NavMeshAgent.Agent)
			{
				enemy.NavMeshAgent.Stop(0.2f);
			}
			if (SemiFunc.EnemyForceLeave(enemy))
			{
				UpdateState(State.Leave);
			}
			return;
		}
		enemy.NavMeshAgent.SetDestination(agentDestination);
		float num = NavigationDistance(enemy.NavMeshAgent.GetPoint());
		if (!StuckPhysObjectAttackCheck(num >= 1f))
		{
			if (enemy.Rigidbody.notMovingTimer > 2f)
			{
				stateTimer += Time.deltaTime;
			}
			if (stateTimer >= stateTimerMax || num < 1f)
			{
				SemiFunc.EnemyCartJumpReset(enemy);
				UpdateState(State.Idle);
			}
			if (SemiFunc.EnemyForceLeave(enemy))
			{
				UpdateState(State.Leave);
			}
		}
	}

	private void StateInvestigate()
	{
		loopRoamSingOverrideTimer = 0.1f;
		RotationTrackVelocity();
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = 0f;
			investigateGiveUpTimer = 0f;
			AgentReset();
			RigidbodyReset();
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		enemy.NavMeshAgent.SetDestination(agentDestination);
		enemy.NavMeshAgent.OverrideAgent(searchSpeed, searchAcceleration, 0.25f);
		float num = NavigationDistance(enemy.NavMeshAgent.GetPoint());
		if (!StuckPhysObjectAttackCheck(num >= investigateReachDistance))
		{
			if (enemy.Rigidbody.notMovingTimer > 2f)
			{
				investigateGiveUpTimer += Time.deltaTime;
			}
			if (investigateGiveUpTimer >= Mathf.Max(0.1f, investigateTime) || num < Mathf.Max(0.1f, investigateReachDistance))
			{
				SemiFunc.EnemyCartJumpReset(enemy);
				UpdateState(State.Idle);
			}
			else if (SemiFunc.EnemyForceLeave(enemy))
			{
				UpdateState(State.Leave);
			}
		}
	}

	private void StateDiscoverPlayer()
	{
		loopBreathingOverrideTimer = 0.1f;
		RotationTrackDiscoverPosition();
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = 4f;
			AgentReset();
			RigidbodyReset();
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (stateTimer >= stateTimerMax)
			{
				UpdateState(State.Idle);
			}
			if (SemiFunc.EnemyForceLeave(enemy))
			{
				UpdateState(State.Leave);
			}
		}
	}

	private void StateNotice()
	{
		RotationTrackPlayer();
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = 1f;
			PlayNotice(noticeIndex);
			if (SemiFunc.IsMasterClientOrSingleplayer() && enemy.HasNavMeshAgent)
			{
				enemy.NavMeshAgent.ResetPath();
				enemy.NavMeshAgent.Stop(0.2f);
			}
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (!PlayerTargetLost() && !PlayerTargetUnderSomething() && PlayerAttackCooldownActive(playerTarget))
		{
			if (FindClosestVisiblePlayerTarget(playerTarget))
			{
				ChaseVisionRefresh();
			}
			else
			{
				UpdateState(State.Frustrated);
			}
		}
		else if (PlayerTargetLost())
		{
			UpdateState(PursuitState());
		}
		else if (stateTimer >= stateTimerMax)
		{
			UpdateState(State.Chase);
		}
	}

	private void StateChase()
	{
		RotationTrackPlayer();
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = 10f;
			chaseIdleMoveTimer = 0f;
			frustratedDestinationRetryTimer = 0f;
			AgentReset();
			RigidbodyReset();
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (PlayerTargetLost())
		{
			UpdateState(PursuitState());
			return;
		}
		if (attackPauseTimer > 0f)
		{
			if (!ChaseIdleMovementTry(_holdingPosition: true))
			{
				ChasePlayerDistanceLogic(AttackTargetDistance(PlayerTargetPosition()));
			}
			return;
		}
		bool flag = PlayerTargetUnderSomething();
		if (flag)
		{
			Vector3 vector = playerTarget.transform.position - enemy.Rigidbody.transform.position;
			vector.y = 0f;
			if (vector.magnitude <= Mathf.Max(0.5f, lookUnderStartRange) || Vector3.Distance(enemy.Rigidbody.transform.position, playerTarget.LastNavmeshPosition) <= 1f)
			{
				if (lookUnderRetryTimer <= 0f)
				{
					UpdateState(State.LookUnder);
				}
				else if (!ChaseIdleMovementTry(_holdingPosition: true))
				{
					enemy.NavMeshAgent.Stop(0.2f);
				}
				return;
			}
		}
		if (chaseVisionMemoryTimer <= 0f)
		{
			UpdateState(State.Search);
		}
		else
		{
			if (FrontPunchTry())
			{
				return;
			}
			if (!flag && TongueRetryState(playerTarget) != State.Idle)
			{
				UpdateState(TongueRetryState(playerTarget));
				return;
			}
			if (flag)
			{
				enemy.NavMeshAgent.SetDestination(playerTarget.LastNavmeshPosition);
				enemy.NavMeshAgent.OverrideAgent(chaseSpeed, chaseAcceleration, 0.25f);
				StuckPhysObjectAttackCheck(_movementRequested: true);
				return;
			}
			float num = AttackTargetDistance(PlayerTargetPosition());
			if (!TongueAttackWithinRange(PlayerTargetPosition(), tongueAttackRange) || !TongueAttackCheck())
			{
				bool flag2 = Mathf.Abs(num - chasePlayerDistance) > chasePlayerDistanceBuffer;
				if (ChaseIdleMovementTry(!flag2))
				{
					flag2 = true;
				}
				else
				{
					ChasePlayerDistanceLogic(num);
				}
				if (!StuckPhysObjectAttackCheck(flag2) && stateTimer >= stateTimerMax)
				{
					stateTimer = 0f;
				}
			}
		}
	}

	private void StateSearch()
	{
		RotationTrackVelocity();
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = 0f;
			searchDestination = chaseLastSeenPosition;
			AgentReset();
			RigidbodyReset();
			if (SemiFunc.IsMasterClientOrSingleplayer() && NavMesh.SamplePosition(searchDestination, out var hit, 2f, -1))
			{
				searchDestination = hit.position;
			}
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (PlayerTargetLost() || searchGiveUpTimer >= Mathf.Max(0.1f, searchTime))
		{
			UpdateState(State.Roam);
			return;
		}
		enemy.NavMeshAgent.SetDestination(searchDestination);
		enemy.NavMeshAgent.OverrideAgent(searchSpeed, searchAcceleration, 0.25f);
		float num = NavigationDistance(searchDestination);
		if (!StuckPhysObjectAttackCheck(num > searchReachDistance))
		{
			if (num <= searchReachDistance && !SearchAhead())
			{
				UpdateState(State.Roam);
			}
			else if (SemiFunc.EnemyForceLeave(enemy))
			{
				UpdateState(State.Leave);
			}
		}
	}

	private void StateLookUnder()
	{
		RotationTrackPlayer();
		LookUnderRigidbodyOverride();
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = Mathf.Max(lookUnderAttackDelay + 0.1f, lookUnderTime);
			if (lookUnderAttackPlayer != playerTarget)
			{
				lookUnderAttackPlayer = playerTarget;
				lookUnderAttackAttempts = 3;
			}
			lookUnderState = LookUnderState.Follow;
			lookUnderConditionTimer = Mathf.Max(lookUnderAttackDelay + 0.2f, lookUnderConditionHoldTime);
			lookUnderLostSightTimer = 0f;
			lookUnderProgressPosition = enemy.Rigidbody.transform.position;
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				lookUnderReturnPosition = base.transform.position;
				if (NavmeshRecoveryPoint(base.transform.position, 1f, out var _point))
				{
					lookUnderReturnPosition = _point;
				}
				enemy.NavMeshAgent.ResetPath();
				enemy.NavMeshAgent.Disable(0.2f);
			}
			RigidbodyReset();
		}
		if (enemy.HasVision)
		{
			enemy.Vision.StandOverride(0.25f);
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !enemy.HasRigidbody || !enemy.HasNavMeshAgent)
		{
			return;
		}
		if (enemy.Rigidbody.grabbed || enemy.TeleportedTimer > 0f)
		{
			UpdateState(PursuitState());
			return;
		}
		enemy.NavMeshAgent.Disable(0.2f);
		switch (lookUnderState)
		{
		case LookUnderState.Follow:
			LookUnderFollow();
			break;
		case LookUnderState.Return:
			LookUnderReturn();
			break;
		}
	}

	private void LookUnderFollow()
	{
		if (PlayerTargetLost() || lookUnderAttackAttempts <= 0)
		{
			LookUnderReturnBegin();
			return;
		}
		LookUnderConditionTick();
		Vector3 target = PlayerTargetPosition();
		bool flag = Vector3.Distance(enemy.Rigidbody.transform.position, target) <= tongueAttackRange && LookUnderTongueClear(target);
		Vector3 vector = enemy.Rigidbody.transform.position - lookUnderProgressPosition;
		vector.y = 0f;
		if (vector.sqrMagnitude >= 0.01f)
		{
			lookUnderProgressPosition = enemy.Rigidbody.transform.position;
			stateTimerMax = stateTimer + Mathf.Max(0.1f, lookUnderTime);
		}
		bool flag2 = PlayerTargetVisible() | flag;
		if (flag2)
		{
			lookUnderLostSightTimer = 0f;
			ChaseVisionRefresh();
		}
		else
		{
			lookUnderLostSightTimer += Time.deltaTime;
		}
		if ((lookUnderConditionTimer <= 0f && (flag2 || lookUnderLostSightTimer >= Mathf.Max(0.1f, lookUnderLostSightTime))) || stateTimer >= stateTimerMax)
		{
			LookUnderReturnBegin();
		}
		else if (!(stateTimer < Mathf.Max(0.1f, lookUnderAttackDelay)) && (!flag || !LookUnderAttackTry()))
		{
			LookUnderMovement(playerTarget.transform.position, Mathf.Max(0.1f, lookUnderSpeed));
		}
	}

	private void LookUnderAttackTick()
	{
		if (!LookUnderAttackActive(playerTarget))
		{
			LookUnderAttackReset();
		}
	}

	private void LookUnderAttackReset()
	{
		lookUnderAttackPlayer = null;
		lookUnderAttackAttempts = 0;
	}

	private bool LookUnderAttackActive(PlayerAvatar _player)
	{
		if (!_player || _player != lookUnderAttackPlayer)
		{
			return false;
		}
		if (currentState != State.LookUnder && currentState != State.TongueAttackTell && currentState != State.TongueDud && currentState != State.TonguePullOut)
		{
			return currentState == State.TongueRelease;
		}
		return true;
	}

	private bool LookUnderAttackTry()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !SemiFunc.PerSecond(8f, this))
		{
			return false;
		}
		if (!LookUnderAttackActive(playerTarget) || lookUnderAttackAttempts <= 0)
		{
			return false;
		}
		return SetStateTongueAttackTellPlayer(playerTarget, State.Grab, UnityEngine.Random.Range(0, 3));
	}

	private bool LookUnderTongueClear(Vector3 _target)
	{
		Transform transform = TongueOriginTransform();
		if (!transform)
		{
			return false;
		}
		if (TongueAttackHit(transform.position, _target, out var _hitType, out var _, out var _, out var _, Mathf.Max(0f, tongueWhipRadius)))
		{
			return _hitType != TongueHitType.Default;
		}
		return true;
	}

	private void LookUnderReturnBegin()
	{
		if (lookUnderState != LookUnderState.Return)
		{
			lookUnderState = LookUnderState.Return;
			stateTimer = 0f;
			stateTimerMax = Mathf.Max(0.1f, lookUnderReturnTime);
		}
	}

	private void LookUnderReturn()
	{
		Vector3 position = enemy.Rigidbody.transform.position;
		if (NavmeshRecoveryPoint(position, Mathf.Abs(lookUnderHeight) + 0.5f, out var _point))
		{
			Vector3 vector = _point - position;
			vector.y = 0f;
			if (vector.sqrMagnitude <= 0.25f && LookUnderStandClear())
			{
				enemy.NavMeshAgent.Enable();
				enemy.NavMeshAgent.Warp(_point, _force: true);
				if (enemy.NavMeshAgent.Agent.enabled && enemy.NavMeshAgent.Agent.isOnNavMesh)
				{
					tongueAttackCrouchTimer = 0f;
					lookUnderRetryTimer = Mathf.Max(0.1f, lookUnderRetryTime);
					StuckRecoveryReset();
					UpdateState(PursuitState());
					return;
				}
				enemy.NavMeshAgent.Disable(0.2f);
			}
		}
		LookUnderMovement(lookUnderReturnPosition, Mathf.Max(0.1f, lookUnderSpeed));
		if (!(stateTimer < stateTimerMax))
		{
			lookUnderRetryTimer = Mathf.Max(0.1f, lookUnderRetryTime);
			UpdateState(State.BackToNavmesh);
		}
	}

	private void LookUnderMovement(Vector3 _target, float _speed)
	{
		Vector3 position = base.transform.position;
		Vector3 position2 = enemy.Rigidbody.transform.position;
		position2.y = position.y;
		position = position2 + Vector3.ClampMagnitude(position - position2, 0.5f);
		_target.y = position.y;
		Vector3 vector = Vector3.MoveTowards(position, _target, _speed * Time.deltaTime);
		vector = position2 + Vector3.ClampMagnitude(vector - position2, 0.5f);
		if (Physics.Raycast(vector + Vector3.up * 0.5f, Vector3.down, out var hitInfo, 1f, groundMask, QueryTriggerInteraction.Ignore) && !(Mathf.Abs(hitInfo.point.y - position.y) > 0.5f))
		{
			vector.y = hitInfo.point.y;
			base.transform.position = vector;
		}
	}

	private bool LookUnderStandClear()
	{
		if (lookUnderColliders == null)
		{
			lookUnderColliders = enemy.Rigidbody.GetComponentsInChildren<Collider>(includeInactive: true);
		}
		Collider[] array = lookUnderColliders;
		foreach (Collider collider in array)
		{
			if (!collider || !collider.enabled || collider.isTrigger || !collider.gameObject.activeInHierarchy)
			{
				continue;
			}
			Bounds bounds = collider.bounds;
			float num = Mathf.Max(0f, 0f - lookUnderHeight) + 0.1f;
			int num2 = Physics.OverlapBoxNonAlloc(bounds.center + Vector3.up * num, bounds.extents * 0.95f, lookUnderStandOverlaps, Quaternion.identity, SemiFunc.LayerMaskGetVisionObstruct(), QueryTriggerInteraction.Ignore);
			if (num2 >= lookUnderStandOverlaps.Length)
			{
				return false;
			}
			for (int j = 0; j < num2; j++)
			{
				Collider collider2 = lookUnderStandOverlaps[j];
				if ((bool)collider2 && !collider2.transform.IsChildOf(enemy.EnemyParent.transform))
				{
					return false;
				}
			}
			int num3 = Physics.BoxCastNonAlloc(bounds.center, bounds.extents * 0.95f, Vector3.up, lookUnderHits, Quaternion.identity, num, SemiFunc.LayerMaskGetVisionObstruct(), QueryTriggerInteraction.Ignore);
			if (num3 >= lookUnderHits.Length)
			{
				return false;
			}
			for (int k = 0; k < num3; k++)
			{
				Collider collider3 = lookUnderHits[k].collider;
				if ((bool)collider3 && !collider3.transform.IsChildOf(enemy.EnemyParent.transform))
				{
					return false;
				}
			}
		}
		return true;
	}

	private bool LookUnderNavigationActive()
	{
		if (currentState == State.LookUnder || currentState == State.TonguePullOut)
		{
			return true;
		}
		if (tongueAttackCrouchTimer <= 0f)
		{
			return false;
		}
		if (currentState != State.TongueReposition && currentState != State.TongueAttackTell && currentState != State.TongueDud && currentState != State.Grab && currentState != State.DefensiveGrabShake && currentState != State.TongueRelease && currentState != State.DisarmPlayerItem && currentState != State.DisarmPlayerItemHold && currentState != State.DisarmPlayerItemRelease && currentState != State.GrabPhysObject && currentState != State.GrabPhysObjectHold && currentState != State.GrabPhysObjectRelease)
		{
			return currentState == State.ThrowPhysObject;
		}
		return true;
	}

	private void StateTongueAttackTell()
	{
		if (tongueAttackTellTargetType == TongueTargetType.Player)
		{
			RotationTrackPlayer();
		}
		else if (tongueAttackTellTargetType == TongueTargetType.PhysObject)
		{
			RotationTrackPhysObject();
		}
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = Mathf.Max(0.1f, tongueAttackTellTime);
			SoundPlay(soundTongueTell);
			if (!snatcherVisuals && (bool)enemy && (bool)enemy.EnemyParent)
			{
				snatcherVisuals = enemy.EnemyParent.GetComponentInChildren<EnemySnatcherVisuals>(includeInactive: true);
			}
			if ((bool)snatcherVisuals)
			{
				snatcherVisuals.TongueTell();
			}
			AgentReset();
			RigidbodyReset();
			if (SemiFunc.IsMasterClientOrSingleplayer() && enemy.HasNavMeshAgent)
			{
				enemy.NavMeshAgent.ResetPath();
				enemy.NavMeshAgent.Stop(0.2f);
			}
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (TongueAttackTellTargetLost())
			{
				TongueAttackTellReset();
				UpdateState(PursuitState());
			}
			else if (!(stateTimer < stateTimerMax))
			{
				TongueAttackTellLaunch();
			}
		}
	}

	private void StateTongueDud()
	{
		RotationTrackPoint(tongueTargetPoint);
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = Mathf.Max(TongueWhipDuration + 0.25f, tongueDudTimeout);
			AgentReset();
			RigidbodyReset();
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && !TongueWhipHitTick() && (!(stateTimer < TongueWhipDuration) || !(stateTimer < stateTimerMax)))
		{
			if (mainAttackMissPendingTimer > 0f)
			{
				tongueReleaseNextState = MainAttackCompleteState();
				UpdateState(State.TongueRelease);
			}
			else
			{
				tongueReleaseNextState = PursuitState();
				UpdateState(State.TongueRelease);
			}
		}
	}

	private void StateTonguePullOut()
	{
		RotationTrackPlayer();
		LookUnderRigidbodyOverride();
		if (TonguePlayerReached())
		{
			PlayerTumbleForce();
		}
		bool flag = TonguePlayerAttached() && PlayerTumbleReady();
		if (flag)
		{
			PlayerHoldOverride(playerHoldForce);
		}
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = Mathf.Max(0.1f, tonguePullOutTime);
			tonguePlayerCaptureTimer = Mathf.Max(0.1f, tonguePlayerCaptureTimeout);
			tonguePullOutClearTimer = 0f;
			tonguePullOutStartPosition = enemy.Rigidbody.transform.position;
			tonguePullOutDirection = Vector3.ProjectOnPlane(tonguePullOutStartPosition - PlayerTargetPosition(), Vector3.up);
			if (tonguePullOutDirection.sqrMagnitude <= 0.0001f)
			{
				tonguePullOutDirection = -base.transform.forward;
			}
			tonguePullOutDirection.Normalize();
			AgentReset();
			RigidbodyReset();
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (PlayerTargetLost() || !enemy.HasRigidbody || !enemy.HasNavMeshAgent || enemy.Rigidbody.grabbed || stateTimer >= stateTimerMax)
		{
			TonguePullOutFail();
			return;
		}
		enemy.NavMeshAgent.Disable(0.2f);
		if (!flag)
		{
			tonguePlayerCaptureTimer = Mathf.Max(0f, tonguePlayerCaptureTimer - Time.deltaTime);
			if (tonguePlayerCaptureTimer <= 0f)
			{
				TonguePullOutFail();
			}
			return;
		}
		tonguePlayerCaptureTimer = Mathf.Max(0.1f, tonguePlayerCaptureTimeout);
		if (Vector3.Distance(PlayerTargetPosition(), TongueGrabPosition()) <= Mathf.Max(0.05f, tonguePullOutCloseDistance) && !TonguePlayerUnderCover(playerTarget) && LookUnderStandClear())
		{
			tonguePullOutClearTimer += Time.deltaTime;
		}
		else
		{
			tonguePullOutClearTimer = 0f;
		}
		if (tonguePullOutClearTimer >= 0.2f)
		{
			UpdateState(tonguePullOutNextState);
		}
		else if (!(tonguePullOutClearTimer > 0f))
		{
			Vector3 target = tonguePullOutStartPosition + tonguePullOutDirection * Mathf.Max(0.1f, tonguePullOutDistance);
			LookUnderMovement(target, Mathf.Max(0.1f, tonguePullOutSpeed));
		}
	}

	private void TonguePullOutFail()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			playerReleaseImpulse = Vector3.zero;
			tongueReleaseNextState = MainAttackCompleteState();
			UpdateState(State.TongueRelease);
		}
	}

	private bool TonguePlayerUnderCover(PlayerAvatar _player)
	{
		if (!_player)
		{
			return false;
		}
		Vector3 vector = PlayerPosition(_player);
		int num = Physics.OverlapCapsuleNonAlloc(vector, vector + Vector3.up * Mathf.Max(0.1f, lookUnderCheckHeight), 0.2f, lookUnderStandOverlaps, SemiFunc.LayerMaskGetVisionObstruct(), QueryTriggerInteraction.Ignore);
		if (num >= lookUnderStandOverlaps.Length)
		{
			return true;
		}
		for (int i = 0; i < num; i++)
		{
			Collider collider = lookUnderStandOverlaps[i];
			if ((bool)collider && !(collider.bounds.max.y <= vector.y) && !collider.GetComponentInParent<PlayerAvatar>() && !collider.GetComponentInParent<PlayerTumble>() && (!enemy.EnemyParent || !collider.transform.IsChildOf(enemy.EnemyParent.transform)))
			{
				return true;
			}
		}
		return false;
	}

	private void StateGrab()
	{
		RotationTrackPlayer();
		if (TonguePlayerReached())
		{
			PlayerTumbleForce();
		}
		bool flag = TonguePlayerAttached();
		if (flag && PlayerTumbleReady())
		{
			PlayerHoldOverride(playerHoldForce);
		}
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			tonguePlayerCaptureTimer = Mathf.Max(0.1f, tonguePlayerCaptureTimeout);
			AudioSource audioSource = PlayGrab(grabIndex);
			stateTimerMax = (audioSource ? audioSource.clip.length : 1f);
			if (SemiFunc.IsMasterClientOrSingleplayer() && enemy.HasNavMeshAgent)
			{
				enemy.NavMeshAgent.ResetPath();
				enemy.NavMeshAgent.Stop(0.2f);
			}
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (PlayerTargetLost())
		{
			SetStateDisappointed(UnityEngine.Random.Range(0, 3));
		}
		else if (!flag || !PlayerTumbleReady())
		{
			if (tonguePlayerCaptureTimer > 0f)
			{
				tonguePlayerCaptureTimer -= Time.deltaTime;
			}
			if (tonguePlayerCaptureTimer <= 0f)
			{
				MainAttackResultTransition();
			}
		}
		else
		{
			MainAttackStart();
			if (!(stateTimer < stateTimerMax))
			{
				PlayerReleaseImpulsePrepare();
				UpdateState(PursuitState());
			}
		}
	}

	private void StateGrabFling()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			PlayerReleaseImpulsePrepare();
			UpdateState(PursuitState());
		}
	}

	private void StateDefensiveGrabShake()
	{
		loopDefensiveShakeOverrideTimer = 0.1f;
		RotationTrackPlayer();
		if (TonguePlayerReached())
		{
			PlayerTumbleForce();
		}
		bool flag = TonguePlayerAttached();
		if (flag && PlayerTumbleReady())
		{
			float height = Mathf.Sin(stateTimer * defensiveShakeSpeed) * defensiveShakeHeight;
			PlayerHoldOverride(defensiveShakeHoldForce, height);
		}
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = defensiveAttackTime;
			tonguePlayerCaptureTimer = Mathf.Max(0.1f, tonguePlayerCaptureTimeout);
			AgentReset();
			RigidbodyReset();
			if (SemiFunc.IsMasterClientOrSingleplayer() && enemy.HasNavMeshAgent)
			{
				enemy.NavMeshAgent.ResetPath();
				enemy.NavMeshAgent.Stop(0.2f);
			}
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (PlayerTargetLost())
		{
			UpdateState(PursuitState());
		}
		else if (!flag || !PlayerTumbleReady())
		{
			stateTimer = 0f;
			if (tonguePlayerCaptureTimer > 0f)
			{
				tonguePlayerCaptureTimer -= Time.deltaTime;
			}
			if (tonguePlayerCaptureTimer <= 0f)
			{
				MainAttackResultTransition();
			}
		}
		else if (!(stateTimer < stateTimerMax))
		{
			tongueRetries.Remove(playerTarget);
			PlayerReleaseImpulsePrepare();
			UpdateState(PursuitState());
		}
	}

	private void StateTongueRelease()
	{
		TongueFlingWaveTick();
		if (tongueTargetType == TongueTargetType.Player)
		{
			RotationTrackPlayer();
			if (tongueCommandState != TongueCommandState.Retracting && tonguePlayerThrowSequence != tongueAppliedSequence)
			{
				PlayerHoldReleaseOverride();
			}
			TonguePlayerUnwrapReadyLogic();
		}
		else if (tongueTargetType == TongueTargetType.PhysObject)
		{
			RotationTrackPhysObject();
			if (tongueCommandState != TongueCommandState.Retracting)
			{
				PhysObjectHoldOverride();
			}
			TonguePhysObjectUnwrapReadyLogic();
		}
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			playerReleaseState = PlayerReleaseState.BeginRelease;
			playerReleaseWindupSafetyTimer = 0f;
			PlayerReleaseImpulsePrepare();
			stateTimerMax = Mathf.Max(0.01f, playerReleaseWindupTime);
			if (SemiFunc.IsMasterClientOrSingleplayer() && tongueTargetType == TongueTargetType.Player && playerReleaseImpulse.sqrMagnitude > 0.0001f && TonguePlayerFlingReady() && tongueCommandState == TongueCommandState.Attached)
			{
				playerReleaseState = PlayerReleaseState.Prepare;
				Rigidbody rb = playerTarget.tumble.rb;
				playerReleasePreparePosition = rb.position;
				playerReleasePrepareVelocity = rb.linearVelocity;
				playerReleasePrepareAngularVelocity = rb.angularVelocity;
				playerReleaseWindupPosition = TongueGrabPosition() + rb.position - PlayerPosition(playerTarget);
				stateTimerMax = Mathf.Clamp(Vector3.Distance(playerReleasePreparePosition, playerReleaseWindupPosition) / 8f, 0.12f, Mathf.Max(0.12f, tonguePhysObjectThrowPrepareTime));
				playerReleaseWindupSafetyTimer = stateTimerMax + Mathf.Max(0.01f, playerReleaseWindupTime) + Mathf.Max(0.01f, tonguePhysObjectThrowTime) + Mathf.Max(0.1f, tongueReleaseSyncTimeout) + 1f;
				playerTarget.tumble.physGrabObject.GetComponentsInChildren(includeInactive: false, physObjectThrowColliders);
				TongueFlingStepPrepare(rb, playerReleaseWindupPosition, playerReleaseImpulse.normalized, -playerReleaseImpulse.normalized * Mathf.Max(0f, tonguePhysObjectThrowPullback), playerReleaseWindupSafetyTimer);
			}
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		PhysObjectThrowStepTick();
		if (PlayerReleaseMotionActive())
		{
			if (!TonguePlayerFlingReady())
			{
				playerReleaseImpulse = Vector3.zero;
				playerReleaseState = PlayerReleaseState.BeginRelease;
			}
			else
			{
				if (stateTimer < stateTimerMax)
				{
					return;
				}
				if (playerReleaseState == PlayerReleaseState.Prepare)
				{
					playerReleaseState = PlayerReleaseState.Windup;
					stateTimer = 0f;
					stateTimerMax = Mathf.Max(0.01f, playerReleaseWindupTime);
					TongueFlingWindupRotationBegin(playerTarget.tumble.rb);
					TongueFlingBuildUpSound();
					return;
				}
				if (playerReleaseState == PlayerReleaseState.Windup)
				{
					playerReleaseState = PlayerReleaseState.Swing;
					playerReleaseSwingAngularVelocity = playerTarget.tumble.rb.angularVelocity;
					stateTimer = 0f;
					TongueFlingWaveStart(PlayerPosition(playerTarget), playerReleaseImpulse.normalized, playerReleaseTorqueDirection);
					return;
				}
				playerReleaseState = PlayerReleaseState.BeginRelease;
			}
		}
		if (playerReleaseState == PlayerReleaseState.BeginRelease)
		{
			playerReleaseState = PlayerReleaseState.Release;
			PhysObjectThrowStepReset();
			stateTimer = 0f;
			stateTimerMax = ((tongueCommandState == TongueCommandState.Retracting) ? Mathf.Max(0.1f, tongueRetractTimeout) : Mathf.Max(0.1f, tongueReleaseSyncTimeout));
			TongueCommandBeginRelease();
			if (tongueTargetType == TongueTargetType.Player && playerReleaseImpulse.sqrMagnitude > 0.0001f)
			{
				ReleaseGrabbedPlayer();
				PlayerReleaseImpulseApply();
			}
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (tongueCommandState == TongueCommandState.Releasing)
		{
			if (TongueUnwrapReady())
			{
				ReleaseGrabbedPlayer();
				PlayerReleaseImpulseApply();
				physObjectHoldOverrideTimer = 0f;
				stateTimer = 0f;
				stateTimerMax = Mathf.Max(0.1f, tongueRetractTimeout);
				TongueCommandStateSend(TongueCommandState.Retracting);
			}
		}
		else if (tongueCommandState == TongueCommandState.Retracting && (TongueReleaseRetracted() || !(stateTimer < stateTimerMax)))
		{
			PlayerAvatar playerAvatar = ((tongueTargetType == TongueTargetType.Player) ? playerTarget : null);
			State state = tongueReleaseNextState;
			tongueAttackRecoveryTimer = Mathf.Max(tongueAttackRecoveryTimer, tongueAttackRecoveryTime);
			if ((bool)playerAvatar && state != State.TongueReposition && state != State.Retarget && (state != State.LookUnder || !LookUnderAttackActive(playerAvatar)))
			{
				state = PlayerAttackCompleteState(playerAvatar);
			}
			tongueReleaseNextState = State.Idle;
			UpdateState(state);
		}
	}

	private void StateGrabPhysObject()
	{
		StatePhysObjectWrap(State.GrabPhysObjectHold);
	}

	private void StateDisarmPlayerItem()
	{
		StatePhysObjectWrap(State.DisarmPlayerItemHold);
	}

	private void StateGrabPhysObjectHold()
	{
		StatePhysObjectGrab(tonguePhysObjectHoldTime, State.GrabPhysObjectRelease);
	}

	private void StateDisarmPlayerItemHold()
	{
		StatePhysObjectGrab(tongueDisarmHoldTime, State.DisarmPlayerItemRelease);
	}

	private void StatePhysObjectWrap(State _holdState)
	{
		RotationTrackPhysObject();
		TonguePhysObjectWrapReadyLogic();
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = Mathf.Max(0.1f, tonguePhysObjectWrapTimeout);
			AgentReset();
			RigidbodyReset();
			if (SemiFunc.IsMasterClientOrSingleplayer() && enemy.HasNavMeshAgent)
			{
				enemy.NavMeshAgent.ResetPath();
				enemy.NavMeshAgent.Stop(0.2f);
			}
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (TonguePhysObjectTargetLost())
		{
			State state = (TongueTerminalState(tonguePhysObjectReleaseNextState) ? tonguePhysObjectReleaseNextState : PursuitState());
			UpdateState(state);
			return;
		}
		if (TonguePhysObjectWrapped())
		{
			TongueEnemyStunOverride();
		}
		if (TonguePhysObjectGrabReady())
		{
			UpdateState(_holdState);
		}
		else if (stateTimer >= stateTimerMax)
		{
			UpdateState(PursuitState());
		}
	}

	private void StatePhysObjectGrab(float _holdTime, State _releaseState)
	{
		RotationTrackPhysObject();
		bool flag = TonguePhysObjectGrabReady();
		if (flag)
		{
			PhysObjectHoldOverride();
		}
		else
		{
			stateTimer = 0f;
		}
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = Mathf.Max(0.01f, _holdTime);
			ReleasePhysObjectPlayerGrabs();
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (TonguePhysObjectTargetLost())
		{
			State state = (TongueTerminalState(tonguePhysObjectReleaseNextState) ? tonguePhysObjectReleaseNextState : PursuitState());
			UpdateState(state);
			return;
		}
		bool flag2 = stateTimer >= Mathf.Min(0.12f, stateTimerMax) && Vector3.Distance(tonguePhysObjectTarget.centerPoint, TongueGrabPosition()) <= 0.75f;
		if (flag && ((stateTimer >= stateTimerMax) | flag2))
		{
			tonguePhysObjectReleaseNextState = State.ThrowPhysObject;
			UpdateState(_releaseState);
		}
	}

	private void StateGrabPhysObjectRelease()
	{
		StatePhysObjectRelease();
	}

	private void StateDisarmPlayerItemRelease()
	{
		StatePhysObjectRelease();
	}

	private void StatePhysObjectRelease()
	{
		RotationTrackPhysObject();
		bool flag = tonguePhysObjectReleaseNextState == State.ThrowPhysObject;
		if (tongueCommandState != TongueCommandState.Retracting)
		{
			PhysObjectHoldOverride();
		}
		TonguePhysObjectUnwrapReadyLogic();
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = Mathf.Max(0.1f, tongueReleaseSyncTimeout);
			if (SemiFunc.IsMasterClientOrSingleplayer() & flag)
			{
				tonguePhysObjectReleaseNextState = State.ThrowPhysObject;
				tongueReleaseNextState = PursuitState();
				PhysObjectHoldOverride();
				UpdateState(State.ThrowPhysObject);
				return;
			}
			TongueCommandBeginRelease();
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (TonguePhysObjectTargetLost())
		{
			State state = (TongueTerminalState(tonguePhysObjectReleaseNextState) ? tonguePhysObjectReleaseNextState : PursuitState());
			UpdateState(state);
			return;
		}
		if (tongueCommandState == TongueCommandState.Releasing)
		{
			if (flag)
			{
				tonguePhysObjectReleaseNextState = State.ThrowPhysObject;
				tongueReleaseNextState = PursuitState();
				PhysObjectHoldOverride();
				UpdateState(State.ThrowPhysObject);
				return;
			}
			if (!TonguePhysObjectReleaseReady())
			{
				return;
			}
			physObjectHoldOverrideTimer = 0f;
			TongueCommandStateSend(TongueCommandState.Retracting);
		}
		if (tongueCommandState == TongueCommandState.Retracting)
		{
			State state2 = tonguePhysObjectReleaseNextState;
			tonguePhysObjectReleaseNextState = State.ThrowPhysObject;
			physObjectHoldOverrideTimer = 0f;
			if (state2 == State.ThrowPhysObject)
			{
				tongueReleaseNextState = PursuitState();
				UpdateState(state2);
			}
			else
			{
				tongueReleaseNextState = state2;
				UpdateState(State.TongueRelease);
			}
		}
	}

	private void StateThrowPhysObject()
	{
		TongueFlingWaveTick();
		RotationTrackPhysObject();
		if (tongueCommandState == TongueCommandState.Releasing || tongueCommandState == TongueCommandState.Retracting)
		{
			TonguePhysObjectUnwrapReadyLogic();
		}
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			physObjectThrowState = PhysObjectThrowState.Prepare;
			physObjectThrowStepTimer = 0f;
			physObjectThrowDirection = Vector3.zero;
			physObjectThrowTorqueDirection = Vector3.zero;
			physObjectThrowWindupPosition = Vector3.zero;
			stateTimerMax = Mathf.Max(0.1f, tonguePhysObjectThrowPrepareTime);
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				physObjectThrowDirection = PhysObjectThrowDirection();
				physObjectThrowTorqueDirection = PhysObjectMoveTorqueDirection(physObjectThrowDirection);
				if (tongueCommandState != TongueCommandState.Attached)
				{
					PhysObjectThrowReleaseBegin(_throw: true);
				}
				else if (TonguePhysObjectHoldActive())
				{
					physObjectThrowPreparePosition = tonguePhysObjectTarget.rb.position;
					physObjectThrowPrepareVelocity = tonguePhysObjectTarget.rb.linearVelocity;
					physObjectThrowPrepareAngularVelocity = tonguePhysObjectTarget.rb.angularVelocity;
					physObjectThrowWindupPosition = TongueGrabPosition() + tonguePhysObjectTarget.rb.position - tonguePhysObjectTarget.centerPoint;
					stateTimerMax = Mathf.Clamp(Vector3.Distance(physObjectThrowPreparePosition, physObjectThrowWindupPosition) / 8f, 0.12f, Mathf.Max(0.12f, tonguePhysObjectThrowPrepareTime));
					tonguePhysObjectTarget.GetComponentsInChildren(includeInactive: false, physObjectThrowColliders);
					physObjectThrowWindupOffset = -physObjectThrowDirection * Mathf.Max(0f, tonguePhysObjectThrowPullback);
					TongueFlingStepPrepare(tonguePhysObjectTarget.rb, physObjectThrowWindupPosition, physObjectThrowDirection, physObjectThrowWindupOffset, stateTimerMax + Mathf.Max(0.01f, tonguePhysObjectThrowWindupTime) + Mathf.Max(0.01f, tonguePhysObjectThrowTime));
				}
			}
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		PhysObjectThrowStepTick();
		if (physObjectThrowState == PhysObjectThrowState.Prepare)
		{
			if (!TonguePhysObjectHoldActive())
			{
				PhysObjectThrowReleaseBegin(_throw: true);
				return;
			}
			PhysObjectHoldOverride();
			if (!(stateTimer < stateTimerMax))
			{
				physObjectThrowState = PhysObjectThrowState.Windup;
				stateTimer = 0f;
				stateTimerMax = Mathf.Max(0.01f, tonguePhysObjectThrowWindupTime);
				TongueFlingWindupRotationBegin(tonguePhysObjectTarget.rb);
				TongueFlingBuildUpSound();
			}
		}
		else if (physObjectThrowState == PhysObjectThrowState.Windup)
		{
			if (!TonguePhysObjectHoldActive())
			{
				PhysObjectThrowReleaseBegin(_throw: true);
				return;
			}
			PhysObjectHoldOverride();
			if (!(stateTimer < stateTimerMax))
			{
				physObjectThrowState = PhysObjectThrowState.Swing;
				physObjectThrowSwingAngularVelocity = tonguePhysObjectTarget.rb.angularVelocity;
				stateTimer = 0f;
				TongueFlingWaveStart(tonguePhysObjectTarget.centerPoint, physObjectThrowDirection, physObjectThrowTorqueDirection);
			}
		}
		else if (physObjectThrowState == PhysObjectThrowState.Swing)
		{
			if (!TonguePhysObjectHoldActive())
			{
				PhysObjectThrowReleaseBegin(_throw: true);
				return;
			}
			PhysObjectHoldOverride();
			if (!(stateTimer < stateTimerMax))
			{
				PhysObjectThrowReleaseBegin(_throw: true);
			}
		}
		else if (tongueCommandState == TongueCommandState.Releasing)
		{
			if (TonguePhysObjectReleaseReady())
			{
				stateTimer = 0f;
				stateTimerMax = Mathf.Max(0.1f, tongueRetractTimeout);
				TongueCommandStateSend(TongueCommandState.Retracting);
			}
		}
		else if (tongueCommandState == TongueCommandState.Retracting && (TonguePhysObjectRetracted() || !(stateTimer < stateTimerMax)))
		{
			State state = tongueReleaseNextState;
			tongueReleaseNextState = State.Idle;
			UpdateState(state);
		}
	}

	private void PhysObjectThrowReleaseBegin(bool _throw)
	{
		physObjectThrowState = PhysObjectThrowState.Release;
		physObjectHoldOverrideTimer = 0f;
		PhysObjectThrowStepReset();
		if (_throw)
		{
			ThrowTonguePhysObject();
		}
		stateTimer = 0f;
		stateTimerMax = Mathf.Max(0.1f, tongueReleaseSyncTimeout);
		TongueCommandBeginRelease();
	}

	private void StatePursuit()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			UpdateState(PursuitState());
		}
	}

	private void StateTongueReposition()
	{
		RotationTrackPlayer();
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = Mathf.Max(0.1f, tongueRepositionTime);
			tongueRepositionRetryTimer = 0f;
			tongueRepositionDestinationTimer = 0f;
			tongueRepositionStartPosition = NavigationPosition();
			AgentReset();
			RigidbodyReset();
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		TongueRetry value;
		if (PlayerTargetLost())
		{
			UpdateState(PursuitState());
		}
		else if (chaseVisionMemoryTimer <= 0f)
		{
			UpdateState(State.Search);
		}
		else if (!tongueRetries.TryGetValue(playerTarget, out value))
		{
			UpdateState(PursuitState());
		}
		else if (stateTimer >= stateTimerMax || !enemy.HasNavMeshAgent || !enemy.HasRigidbody)
		{
			value.nextState = State.Idle;
			UpdateState(State.Chase);
		}
		else
		{
			if (FrontPunchTry())
			{
				return;
			}
			if (tongueRepositionDestinationTimer > 0f)
			{
				tongueRepositionDestinationTimer -= Time.deltaTime;
			}
			if (tongueRepositionRetryTimer > 0f)
			{
				tongueRepositionRetryTimer -= Time.deltaTime;
			}
			if (tongueRepositionRetryTimer <= 0f)
			{
				tongueRepositionRetryTimer = 0.35f;
				if (!TongueRepositionDestinationPick(value))
				{
					tongueRepositionDestinationTimer = 0f;
					enemy.NavMeshAgent.ResetPath();
					enemy.NavMeshAgent.Stop(0.4f);
					return;
				}
				tongueRepositionDestinationTimer = 0.5f;
			}
			if (!(tongueRepositionDestinationTimer <= 0f))
			{
				bool num = LookUnderNavigationActive();
				if (num)
				{
					LookUnderMovement(agentDestination, Mathf.Max(0.1f, lookUnderSpeed));
				}
				else
				{
					enemy.NavMeshAgent.SetDestination(agentDestination);
					enemy.NavMeshAgent.OverrideAgent(Mathf.Min(chaseSpeed, 2f), chaseAcceleration, 0.25f);
					enemy.Rigidbody.OverrideFollowPosition(0.1f, Mathf.Max(0.1f, chaseRigidbodySpeed));
				}
				Vector3 offset = enemy.Rigidbody.transform.position - playerTarget.LastNavmeshPosition;
				offset.y = 0f;
				Vector3 vector = agentDestination - NavigationPosition();
				if (num)
				{
					vector.y = 0f;
				}
				if (!(vector.magnitude > 0.2f) && TongueRepositionOffsetReady(offset, value) && !(mainAttackCooldownTimer > 0f) && !(tongueAttackRecoveryTimer > 0f))
				{
					enemy.NavMeshAgent.ResetPath();
					enemy.NavMeshAgent.Stop(0.2f);
					value.nextState = State.Idle;
					UpdateState(State.Chase);
				}
			}
		}
	}

	private void StateRetarget()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			PlayerAvatar playerAvatar = playerTarget;
			if ((bool)playerAvatar)
			{
				PlayerAttackCooldownSet(playerAvatar, Mathf.Max(mainAttackCooldown, tongueRetargetCooldown));
				tongueRetries.Remove(playerAvatar);
			}
			mainAttackCooldownTimer = 0f;
			if (FindClosestVisiblePlayerTarget(playerAvatar))
			{
				ChaseVisionRefresh();
				UpdateState(State.Chase);
			}
			else if (!FrustratedPhysObjectAttackTry())
			{
				UpdateState(PlayerAttackCooldownAnyActive() ? State.Frustrated : State.Roam);
			}
		}
	}

	private void StateFrustrated()
	{
		if (PlayerTargetLost() || chaseVisionMemoryTimer <= 0f)
		{
			RotationTrackVelocity();
		}
		else
		{
			RotationTrackPlayer();
		}
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = 0f;
			frustratedDestinationTimer = 0f;
			frustratedDestinationRetryTimer = 0f;
			FrustratedVoiceTimerSet(_entry: true);
			AgentReset();
			RigidbodyReset();
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				FrustratedDestinationPick();
			}
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer() || FrontPunchTry())
		{
			return;
		}
		if (FindClosestVisiblePlayerTarget())
		{
			ChaseVisionRefresh();
			UpdateState(State.Chase);
			return;
		}
		if (!PlayerTargetVisible() && searchGiveUpTimer >= Mathf.Max(0.1f, searchTime))
		{
			UpdateState(State.Roam);
			return;
		}
		if (!PlayerAttackCooldownAnyActive())
		{
			UpdateState(PursuitState());
			return;
		}
		if (SemiFunc.EnemyForceLeave(enemy))
		{
			UpdateState(State.Leave);
			return;
		}
		frustratedVoiceTimer -= Time.deltaTime;
		if (frustratedVoiceTimer <= 0f)
		{
			FrustratedVoicePlay(UnityEngine.Random.Range(0, 3));
			FrustratedVoiceTimerSet(_entry: false);
		}
		frustratedDestinationTimer -= Time.deltaTime;
		float num = NavigationDistance(agentDestination);
		if (frustratedDestinationRetryTimer <= 0f && (frustratedDestinationTimer <= 0f || num <= Mathf.Max(0.1f, frustratedDestinationReachDistance) || !enemy.NavMeshAgent.HasPath() || enemy.Rigidbody.notMovingTimer > 0.75f))
		{
			FrustratedDestinationPick();
		}
		enemy.NavMeshAgent.SetDestination(agentDestination);
		enemy.NavMeshAgent.OverrideAgent(Mathf.Max(0.1f, frustratedSpeed), Mathf.Max(0.1f, frustratedAcceleration), 0.25f);
	}

	private void StateRiderPanic()
	{
		loopStunOverrideTimer = 0.1f;
		RotationTrackVelocity();
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = 0f;
			riderPanicMountTimer = Mathf.Max(Mathf.Max(4f, riderMinimumGrabTime), riderPanicMountTime);
			riderPanicTimer = -1f;
			riderPanicDestinationTimer = 0f;
			AgentReset();
			RigidbodyReset();
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				RiderPanicDestinationPick();
			}
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		PlayerAvatar playerAvatar = (mounting ? mounting.Driver() : null);
		if (RiderInvalid(playerAvatar))
		{
			RiderDismount(_eject: false);
			UpdateState(PursuitState());
			return;
		}
		RiderRemountPunishSet(playerAvatar);
		if (SemiFunc.EnemyForceLeave(enemy))
		{
			RiderEjectKick();
			return;
		}
		if (riderPanicTimer >= 0f)
		{
			riderPanicTimer -= Time.deltaTime;
			if (riderPanicTimer <= 0f)
			{
				RiderEjectKick();
				return;
			}
		}
		if (!mounting.SeatFullyMounted(0))
		{
			if (enemy.HasNavMeshAgent)
			{
				enemy.NavMeshAgent.ResetPath();
				enemy.NavMeshAgent.Stop(0.1f);
			}
			if (riderPanicTimer < 0f)
			{
				riderPanicMountTimer -= Time.deltaTime;
				if (riderPanicMountTimer <= 0f)
				{
					RiderEjectKick();
				}
			}
			return;
		}
		if (riderPanicTimer < 0f)
		{
			float minInclusive = Mathf.Max(Mathf.Max(4f, riderMinimumGrabTime), Mathf.Min(riderPanicTimeMin, riderPanicTimeMax));
			float maxInclusive = Mathf.Max(minInclusive, Mathf.Max(riderPanicTimeMin, riderPanicTimeMax));
			riderPanicTimer = UnityEngine.Random.Range(minInclusive, maxInclusive);
		}
		riderPanicDestinationTimer -= Time.deltaTime;
		float num = NavigationDistance(agentDestination);
		if (riderPanicDestinationRetryTimer <= 0f && (riderPanicDestinationTimer <= 0f || num <= Mathf.Max(0.1f, riderPanicDestinationReachDistance) || !enemy.NavMeshAgent.HasPath() || enemy.Rigidbody.notMovingTimer > 0.75f))
		{
			RiderPanicDestinationPick();
		}
		enemy.NavMeshAgent.SetDestination(agentDestination);
		enemy.NavMeshAgent.OverrideAgent(Mathf.Max(0.1f, riderPanicSpeed) * GallopPace, Mathf.Max(0.1f, riderPanicAcceleration) * GallopPace * GallopPace, 0.25f);
		if (enemy.HasRigidbody)
		{
			enemy.Rigidbody.OverrideFollowPosition(0.1f, Mathf.Max(0.1f, gallopRigidbodySpeed) * GallopPace);
		}
	}

	private void StateDisappointed()
	{
		RotationTrackVelocity();
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			ReleaseGrabbedPlayer();
			AudioSource audioSource = PlayDisappointed(disappointedIndex);
			stateTimerMax = (audioSource ? audioSource.clip.length : 1f);
			if (SemiFunc.IsMasterClientOrSingleplayer() && enemy.HasNavMeshAgent)
			{
				enemy.NavMeshAgent.ResetPath();
				enemy.NavMeshAgent.Stop(0.2f);
			}
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && stateTimer >= stateTimerMax)
		{
			UpdateState(PursuitState());
		}
	}

	private void StateLeave()
	{
		RotationTrackVelocity();
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = 5f;
			ReleaseGrabbedPlayer();
			AgentReset();
			RigidbodyReset();
			SemiFunc.EnemyLeaveStart(enemy);
			if (SemiFunc.IsMasterClientOrSingleplayer() && !SemiFunc.EnemyLeavePoint(enemy, out agentDestination))
			{
				enemy.EnemyParent.SpawnedTimerSet(0f);
				return;
			}
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			enemy.NavMeshAgent.SetDestination(agentDestination);
			enemy.NavMeshAgent.OverrideAgent(Mathf.Max(0.1f, fleeSpeed) * GallopPace, Mathf.Max(0.1f, fleeAcceleration) * GallopPace * GallopPace, 0.25f);
			if (enemy.HasRigidbody)
			{
				enemy.Rigidbody.OverrideFollowPosition(0.1f, Mathf.Max(0.1f, gallopRigidbodySpeed) * GallopPace);
			}
			if (enemy.Rigidbody.notMovingTimer > 2f)
			{
				stateTimer += Time.deltaTime;
			}
			if (stateTimer >= stateTimerMax || NavigationDistance(enemy.NavMeshAgent.GetPoint()) < 1f)
			{
				SemiFunc.EnemyCartJumpReset(enemy);
				UpdateState(State.Idle);
			}
		}
	}

	private bool BackKickApproachTry()
	{
		if (attackPauseTimer > 0f)
		{
			return false;
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return false;
		}
		if (currentState == State.LookUnder || PlayerTargetUnderSomething())
		{
			return false;
		}
		if (backKickCooldownTimer > 0f || !enemy.HasNavMeshAgent || !enemy.HasRigidbody)
		{
			return false;
		}
		if (enemy.Rigidbody.grabbed || enemy.IsStunned() || enemy.TeleportedTimer > 0f || MountingRiderClaimed())
		{
			return false;
		}
		if (!BackKickGrounded() || !snatcherVisuals || !snatcherVisuals.BackKickPoseReady())
		{
			return false;
		}
		if (CeilingActive)
		{
			return false;
		}
		if (UnityEngine.Random.Range(0, 3) != 0)
		{
			return false;
		}
		backKickCooldownTimer = Mathf.Max(0.5f, backKickCooldown);
		UpdateState(State.BackKickApproach);
		return true;
	}

	private void StateBackKickApproach()
	{
		RotationTrackPlayer();
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = Mathf.Max(0.1f, backKickApproachTime);
			AgentReset();
			RigidbodyReset();
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (PlayerTargetLost() || stateTimer >= stateTimerMax || enemy.Rigidbody.grabbed || MountingRiderClaimed())
		{
			UpdateState(PursuitState());
			return;
		}
		if (PlayerTargetUnderSomething() || chaseVisionMemoryTimer <= 0f)
		{
			UpdateState((chaseVisionMemoryTimer > 0f) ? State.LookUnder : State.Search);
			return;
		}
		Vector3 position = enemy.Rigidbody.transform.position;
		Vector3 vector = PlayerTargetPosition();
		Vector3 vector2 = position - vector;
		vector2.y = 0f;
		float num = Mathf.Max(0.1f, backKickApproachDistance);
		float num2 = num + Mathf.Max(0.1f, chasePlayerDistanceBuffer);
		if (vector2.sqrMagnitude <= num2 * num2 && Mathf.Abs(position.y - playerTarget.transform.position.y) <= 1.25f && BackKickGrounded() && BackKickPathClear(enemy.CenterTransform.position, vector))
		{
			UpdateState(State.BackKickTurn);
			return;
		}
		if (!NavMesh.SamplePosition(vector + vector2.normalized * num, out var hit, 1.5f, -1))
		{
			UpdateState(PursuitState());
			return;
		}
		enemy.NavMeshAgent.SetDestination(hit.position);
		enemy.NavMeshAgent.OverrideAgent(chaseSpeed, chaseAcceleration, 0.25f);
		enemy.Rigidbody.OverrideFollowPosition(0.1f, Mathf.Max(0.1f, chaseRigidbodySpeed));
		StuckPhysObjectAttackCheck(_movementRequested: true);
	}

	private void StateBackKickTurn()
	{
		if (stateImpulse)
		{
			BackKickChargeBegin();
			stateTimerMax = Mathf.Max(backKickTurnTime, Mathf.Max(0.05f, backKickChargeTime) + 0.75f);
		}
		if ((bool)playerTarget)
		{
			Vector3 forward = enemy.Rigidbody.transform.position - PlayerTargetPosition();
			forward.y = 0f;
			if (forward.sqrMagnitude > 0.01f)
			{
				Quaternion to = Quaternion.LookRotation(forward);
				rotationTarget = Quaternion.RotateTowards(rotationTarget, to, Mathf.Max(30f, backKickTurnSpeed) * 2f * Time.deltaTime);
			}
		}
		BackKickMovementOverride();
		if (SemiFunc.IsMasterClientOrSingleplayer() && currentState == State.BackKickTurn && !(stateTimer < Mathf.Max(0.05f, backKickChargeTime)) && (!(Mathf.Abs(Mathf.DeltaAngle(enemy.Rigidbody.transform.eulerAngles.y, rotationTarget.eulerAngles.y)) > 30f) || !(stateTimer < stateTimerMax)))
		{
			MainAttackCooldownSet(mainAttackCooldown);
			UpdateState(State.BackKick);
		}
	}

	private void BackKickSenseTick()
	{
		riderPanicEjectKickTimer = Mathf.Max(0f, riderPanicEjectKickTimer - Time.deltaTime);
		backKickCooldownTimer = Mathf.Max(0f, backKickCooldownTimer - Time.deltaTime);
		backKickSenseTimer = Mathf.Max(0f, backKickSenseTimer - Time.deltaTime);
		if (attackPauseTimer > 0f || backKickSenseTimer > 0f || backKickCooldownTimer > 0f)
		{
			return;
		}
		backKickSenseTimer = 0.1f;
		if ((currentState != State.Idle && currentState != State.Roam && currentState != State.Chase && currentState != State.Search && currentState != State.Investigate) || !enemy.HasGrounded || !enemy.Grounded.grounded || enemy.IsStunned() || enemy.TeleportedTimer > 0f || !enemy.HasRigidbody || enemy.Rigidbody.grabbed || MountingRiderClaimed() || tongueTargetType != TongueTargetType.None || tongueCommandState != TongueCommandState.Released || !snatcherVisuals || !snatcherVisuals.BackKickPoseReady())
		{
			return;
		}
		Vector3 vector = BackKickOrigin();
		Vector3 rhs = -enemy.Rigidbody.transform.forward;
		rhs.y = 0f;
		rhs.Normalize();
		foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
		{
			if (!player || player.isDisabled || player.deadSet || !player.tumble || EnemyDirector.instance.debugNoVision.Contains(player.steamID))
			{
				continue;
			}
			Vector3 vector2 = PlayerPosition(player);
			Vector3 vector3 = vector2 - vector;
			if (!(Mathf.Abs(vector3.y) > 1.25f))
			{
				vector3.y = 0f;
				if (!(vector3.sqrMagnitude < 0.01f) && !(vector3.sqrMagnitude > backKickSenseDistance * backKickSenseDistance) && !(Vector3.Dot(vector3.normalized, rhs) < Mathf.Cos(backKickSenseAngle * (MathF.PI / 180f))) && BackKickPathClear(vector, vector2))
				{
					SetPlayerTarget(player);
					backKickCooldownTimer = Mathf.Max(0.5f, backKickCooldown);
					UpdateState(State.BackKickCharge);
					break;
				}
			}
		}
	}

	internal Vector3 BackKickOrigin()
	{
		if ((bool)snatcherVisuals)
		{
			Vector3 zero = Vector3.zero;
			int num = 0;
			foreach (EnemySnatcherVisuals.GaitLeg gaitLeg in snatcherVisuals.gaitLegs)
			{
				if (gaitLeg != null && !gaitLeg.frontLeg && gaitLeg.chain != null && gaitLeg.chain.bones.Count != 0 && (bool)gaitLeg.chain.bones[0])
				{
					zero += gaitLeg.chain.bones[0].position;
					num++;
				}
			}
			if (num > 0)
			{
				return zero / num;
			}
		}
		return enemy.CenterTransform.position - enemy.Rigidbody.transform.forward * 0.65f;
	}

	private bool BackKickPathClear(Vector3 _from, Vector3 _to)
	{
		return !Physics.Linecast(_from, _to, LayerMask.GetMask("Default", "PhysGrabObjectHinge"), QueryTriggerInteraction.Ignore);
	}

	private bool BackKickGrounded()
	{
		if (enemy.HasGrounded && enemy.Grounded.grounded)
		{
			return true;
		}
		if (!suspension && enemy.HasRigidbody)
		{
			suspension = enemy.Rigidbody.GetComponent<EnemySnatcherSuspension>();
		}
		if ((bool)suspension)
		{
			return suspension.FrontSupportActive;
		}
		return false;
	}

	private void BackKickMovementOverride()
	{
		if ((bool)snatcherVisuals && (bool)snatcherVisuals.poseAnimator)
		{
			snatcherVisuals.poseAnimator.CullingVisualOverride(0.2f);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (enemy.HasNavMeshAgent)
			{
				enemy.NavMeshAgent.Stop(0.2f);
			}
			if (enemy.HasRigidbody)
			{
				enemy.Rigidbody.OverrideFollowPosition(0.2f, 0f);
			}
			if (currentState != State.BackKickRecover && riderPanicEjectKickTimer <= 0f && enemy.HasRigidbody && (enemy.Rigidbody.grabbed || !BackKickGrounded()))
			{
				UpdateState(State.BackKickRecover);
			}
		}
	}

	private void BackKickPhysicsTick()
	{
		if (!BackKickActive || !SemiFunc.IsMasterClientOrSingleplayer() || !enemy.HasRigidbody || !enemy.Rigidbody.rb || (riderPanicEjectKickTimer <= 0f && (enemy.Rigidbody.grabbed || !BackKickGrounded())))
		{
			return;
		}
		Rigidbody rb = enemy.Rigidbody.rb;
		if (!rb.isKinematic)
		{
			Vector3 vector = Vector3.ProjectOnPlane(rb.linearVelocity, Vector3.up);
			rb.AddForce(Vector3.ClampMagnitude(-vector * 12f, 40f), ForceMode.Acceleration);
			if (currentState == State.BackKickTurn)
			{
				float num = Mathf.DeltaAngle(rb.rotation.eulerAngles.y, rotationTarget.eulerAngles.y);
				float num2 = Mathf.Max(30f, backKickTurnSpeed) * 2f;
				float num3 = Mathf.Clamp((Mathf.Clamp(num * 24f, 0f - num2, num2) * (MathF.PI / 180f) - rb.angularVelocity.y) * 40f, -320f, 320f);
				rb.AddTorque(Vector3.up * num3, ForceMode.Acceleration);
			}
			else
			{
				rb.AddTorque(Vector3.up * Mathf.Clamp((0f - rb.angularVelocity.y) * 20f, -40f, 40f), ForceMode.Acceleration);
			}
			BackKickBodyPhysicsTick();
		}
	}

	private void BackKickBodyBegin()
	{
		backKickBodyStartPitch = backKickBodyPitch;
		backKickBodyStartHeight = backKickBodyHeight;
	}

	private void BackKickBodyPhysicsTick()
	{
		if (CeilingPhysicsActive || stateImpulse)
		{
			return;
		}
		if (!suspension)
		{
			suspension = enemy.Rigidbody.GetComponent<EnemySnatcherSuspension>();
		}
		if ((bool)suspension && suspension.isActiveAndEnabled)
		{
			float num = 0f;
			float num2 = 0f;
			float num3 = backKickRotationStrength;
			float num4 = Mathf.Max(0.02f, backKickRecoverTime * 0.85f);
			switch (currentState)
			{
			case State.BackKickCharge:
			case State.BackKickTurn:
				num = 0f - Mathf.Clamp(backKickChargeBodyAngle, 0f, 60f);
				num2 = 0f - Mathf.Clamp(backKickChargeBodyDrop, 0f, 0.4f);
				num4 = Mathf.Max(0.02f, backKickChargeTime * 0.8f);
				break;
			case State.BackKick:
				num = Mathf.Clamp(backKickBodyAngle, 0f, 30f);
				num4 = Mathf.Max(0.02f, backKickTime * 0.4f) / 12f;
				num3 *= 12f;
				break;
			}
			float t = Mathf.SmoothStep(0f, 1f, stateTimer / num4);
			backKickBodyPitch = Mathf.Lerp(backKickBodyStartPitch, num, t);
			backKickBodyHeight = Mathf.Lerp(backKickBodyStartHeight, num2, t);
			enemy.Rigidbody.DisableFollowRotation(0.1f, backKickRotationResetSpeed);
			suspension.OverrideBackKickPitch(backKickBodyPitch, num3);
			suspension.OverrideBodyHeight(backKickBodyHeight);
		}
	}

	private void BackKickChargeBegin()
	{
		stateImpulse = false;
		stateTimer = 0f;
		stateTimerMax = Mathf.Max(0.05f, backKickChargeTime);
		backKickBodyPitch = 0f;
		backKickBodyHeight = 0f;
		BackKickBodyBegin();
		backKickCooldownTimer = Mathf.Max(0.5f, backKickCooldown);
		backKickHitPlayers.Clear();
		backKickHitObjects.Clear();
		backKickStrikeSamples = 0;
		rotationTarget = Quaternion.Euler(0f, enemy.Rigidbody.transform.eulerAngles.y, 0f);
		AgentReset();
		RigidbodyReset();
		SoundPlay(soundBackKickCharge);
	}

	private void StateBackKickCharge()
	{
		if (stateImpulse)
		{
			BackKickChargeBegin();
		}
		BackKickMovementOverride();
		if (SemiFunc.IsMasterClientOrSingleplayer() && currentState == State.BackKickCharge && riderEjectState == RiderEjectState.None && stateTimer >= stateTimerMax)
		{
			UpdateState(State.BackKick);
		}
	}

	private void StateBackKick()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = Mathf.Max(0.1f, backKickTime);
			BackKickBodyBegin();
			SoundPlay(soundBackKick);
		}
		BackKickMovementOverride();
		if (SemiFunc.IsMasterClientOrSingleplayer() && currentState == State.BackKick && stateTimer >= stateTimerMax && backKickStrikeSamples > 0 && riderEjectState == RiderEjectState.None)
		{
			UpdateState(State.BackKickRecover);
		}
	}

	private void StateBackKickRecover()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = Mathf.Max(0.1f, backKickRecoverTime);
			riderPanicEjectKickTimer = 0f;
			BackKickBodyBegin();
		}
		BackKickMovementOverride();
		if (SemiFunc.IsMasterClientOrSingleplayer() && stateTimer >= stateTimerMax)
		{
			UpdateState(PursuitState());
		}
	}

	internal void BackKickHurtTick()
	{
		if (!base.isActiveAndEnabled || !enemy || !snatcherVisuals)
		{
			return;
		}
		bool flag = BackKickActive && !DeathActive && (riderPanicEjectKickTimer > 0f || !enemy.IsStunned()) && SemiFunc.IsMasterClientOrSingleplayer();
		if (flag && backKickHurtColliders.Count == 0)
		{
			foreach (EnemySnatcherVisuals.GaitLeg gaitLeg in snatcherVisuals.gaitLegs)
			{
				if (gaitLeg != null && !gaitLeg.frontLeg && (bool)gaitLeg.hoofTransform)
				{
					GameObject obj = new GameObject("Back Kick Hurt Collider");
					obj.layer = LayerMask.NameToLayer("Ignore Raycast");
					obj.transform.SetParent(gaitLeg.hoofTransform, worldPositionStays: false);
					SphereCollider sphereCollider = obj.AddComponent<SphereCollider>();
					sphereCollider.isTrigger = true;
					sphereCollider.enabled = false;
					sphereCollider.center = new Vector3(0f, -0.03f, 0.07f);
					backKickHurtColliders.Add(sphereCollider);
					backKickPreviousHoofPositions.Add(sphereCollider.transform.TransformPoint(sphereCollider.center));
				}
			}
		}
		bool flag2 = flag && currentState == State.BackKick && (riderPanicEjectKickTimer > 0f || (BackKickGrounded() && !enemy.Rigidbody.grabbed && enemy.TeleportedTimer <= 0f));
		for (int i = 0; i < backKickHurtColliders.Count; i++)
		{
			SphereCollider sphereCollider2 = backKickHurtColliders[i];
			if (!sphereCollider2)
			{
				continue;
			}
			sphereCollider2.radius = Mathf.Max(0.02f, backKickHoofRadius);
			sphereCollider2.enabled = flag2;
			Vector3 vector = sphereCollider2.transform.TransformPoint(sphereCollider2.center);
			Vector3 vector2 = backKickPreviousHoofPositions[i];
			backKickPreviousHoofPositions[i] = vector;
			if (!flag2)
			{
				continue;
			}
			if (Vector3.Distance(vector2, vector) > 2.5f)
			{
				vector2 = vector;
			}
			Vector3 lossyScale = sphereCollider2.transform.lossyScale;
			float radius = sphereCollider2.radius * Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z));
			int layerMask = (int)SemiFunc.LayerMaskGetPhysGrabObject() | LayerMask.GetMask("Player");
			int num = Physics.OverlapCapsuleNonAlloc(vector2, vector, radius, backKickOverlapBuffer, layerMask, QueryTriggerInteraction.Collide);
			Collider[] array = backKickOverlapBuffer;
			if (num == backKickOverlapBuffer.Length)
			{
				array = Physics.OverlapCapsule(vector2, vector, radius, layerMask, QueryTriggerInteraction.Collide);
				num = array.Length;
			}
			for (int j = 0; j < num; j++)
			{
				Collider collider = array[j];
				if (!collider)
				{
					continue;
				}
				PlayerAvatar playerAvatar = collider.GetComponentInParent<PlayerAvatar>();
				if (!playerAvatar)
				{
					PlayerController componentInParent = collider.GetComponentInParent<PlayerController>();
					if ((bool)componentInParent)
					{
						playerAvatar = componentInParent.playerAvatarScript;
					}
				}
				if (!playerAvatar)
				{
					PlayerTumble componentInParent2 = collider.GetComponentInParent<PlayerTumble>();
					if ((bool)componentInParent2)
					{
						playerAvatar = componentInParent2.playerAvatar;
					}
				}
				if ((bool)playerAvatar && (playerAvatar.isDisabled || playerAvatar.deadSet || backKickHitPlayers.Contains(playerAvatar)))
				{
					continue;
				}
				Vector3 rhs = vector - vector2;
				float t = ((rhs.sqrMagnitude > 1E-06f) ? Mathf.Clamp01(Vector3.Dot(collider.bounds.center - vector2, rhs) / rhs.sqrMagnitude) : 1f);
				Vector3 vector3 = collider.ClosestPoint(Vector3.Lerp(vector2, vector, t));
				Vector3 rhs2 = -enemy.Rigidbody.transform.forward;
				rhs2.y = 0f;
				if ((!playerAvatar || playerAvatar != riderEjectPlayer) && (Vector3.Dot(vector3 - BackKickOrigin(), rhs2) < 0.15f || !BackKickPathClear(BackKickOrigin(), vector3)))
				{
					continue;
				}
				if (!playerAvatar)
				{
					KickObjectHitSound(collider, vector3, backKickHitObjects);
					continue;
				}
				backKickHitPlayers.Add(playerAvatar);
				if (playerAvatar == riderEjectPlayer)
				{
					RiderEjectReset();
				}
				Vector3 vector4 = rhs2.normalized * backKickLaunchForce + Vector3.up * backKickLaunchUpForce;
				if (SemiFunc.IsMultiplayer())
				{
					base.photonView.RPC("BackKickHitRPC", RpcTarget.All, playerAvatar.photonView.ViewID, vector3, vector4);
				}
				else
				{
					BackKickHitApply(playerAvatar, vector3, vector4);
				}
			}
		}
		if (flag && currentState == State.BackKick)
		{
			backKickStrikeSamples++;
		}
	}

	private void KickObjectHitSound(Collider _hit, Vector3 _point, HashSet<PhysGrabObject> _hitObjects, bool _frontPunch = false)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !_hit || _hit.isTrigger)
		{
			return;
		}
		PhysGrabObject componentInParent = _hit.GetComponentInParent<PhysGrabObject>();
		if ((bool)componentInParent && componentInParent.isActiveAndEnabled && !componentInParent.isPlayer && (!enemy.HasRigidbody || !(componentInParent == enemy.Rigidbody.physGrabObject)) && !componentInParent.transform.IsChildOf(enemy.transform) && _hitObjects.Add(componentInParent))
		{
			if (SemiFunc.IsMultiplayer())
			{
				base.photonView.RPC("KickHitSoundRPC", RpcTarget.All, _point, _frontPunch);
			}
			else
			{
				KickHitSoundPlay(_point, _frontPunch);
			}
		}
	}

	private void KickHitSoundPlay(Vector3 _point, bool _frontPunch = false, bool _playerHit = false)
	{
		float strength = 2f;
		float strength2 = 4f;
		if (_playerHit)
		{
			strength = (_frontPunch ? 3f : 7f);
			strength2 = (_frontPunch ? 5f : 12f);
		}
		GameDirector.instance.CameraShake.ShakeDistance(strength, 3f, 10f, _point, 0.2f);
		GameDirector.instance.CameraImpact.ShakeDistance(strength2, 3f, 10f, _point, 0.1f);
		if (soundBackKickHit != null && soundBackKickHit.Sounds != null)
		{
			AudioSource audioSource = SoundPlay(soundBackKickHit, _point, _frontPunch ? 0.6f : 1f);
			if ((bool)audioSource && _frontPunch)
			{
				audioSource.pitch = 1.5f;
			}
		}
	}

	[PunRPC]
	private void KickHitSoundRPC(Vector3 _point, bool _frontPunch, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			KickHitSoundPlay(_point, _frontPunch);
		}
	}

	private void BackKickHitApply(PlayerAvatar _player, Vector3 _point, Vector3 _force)
	{
		if (!_player || _player.deadSet || _player.isDisabled || PlayerCocoonHeld(_player))
		{
			return;
		}
		KickHitSoundPlay(_point, _frontPunch: false, _playerHit: true);
		GameObject obj = new GameObject("Snatcher Kick Impact");
		obj.transform.position = _point;
		obj.AddComponent<EnemySnatcherDeathVisual>().SetupImpact(this, _force.normalized, backKickImpactStrength);
		if ((!SemiFunc.IsMultiplayer() || _player.photonView.IsMine) && (bool)_player.tumble && (bool)_player.playerHealth)
		{
			_player.playerHealth.Hurt(backKickDamage, savingGrace: true, SemiFunc.EnemyGetIndex(enemy));
			if (!_player.deadSet)
			{
				_player.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
				_player.tumble.TumbleOverrideTime(2f);
				_player.tumble.ImpactHurtSet(2.5f, 40);
				_player.tumble.TumbleForce(_force);
				_player.tumble.TumbleTorque(Vector3.Cross(Vector3.up, _force.normalized) * backKickLaunchTorque);
			}
		}
	}

	[PunRPC]
	private void BackKickHitRPC(int _viewID, Vector3 _point, Vector3 _force, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			PhotonView photonView = PhotonView.Find(_viewID);
			if ((bool)photonView)
			{
				BackKickHitApply(photonView.GetComponent<PlayerAvatar>(), _point, _force);
			}
		}
	}

	private void BackKickReset()
	{
		RiderEjectReset();
		foreach (SphereCollider backKickHurtCollider in backKickHurtColliders)
		{
			if ((bool)backKickHurtCollider)
			{
				backKickHurtCollider.enabled = false;
			}
		}
		backKickHitPlayers.Clear();
		backKickHitObjects.Clear();
		backKickCooldownTimer = 0f;
		backKickSenseTimer = 0f;
		backKickBodyPitch = 0f;
		backKickBodyHeight = 0f;
		backKickBodyStartPitch = 0f;
		backKickBodyStartHeight = 0f;
		backKickStrikeSamples = 0;
		riderPanicEjectBodyImpulse = 0f;
		riderPanicEjectKickTimer = 0f;
	}

	private bool FrontPunchTry()
	{
		if (attackPauseTimer > 0f)
		{
			return false;
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer() || frontPunchCooldownTimer > 0f || frontPunchSenseTimer > 0f)
		{
			return false;
		}
		frontPunchSenseTimer = 0.15f;
		if (PlayerTargetLost() || !PlayerVisible(playerTarget) || PlayerTargetUnderSomething())
		{
			return false;
		}
		if (!enemy.HasNavMeshAgent || !enemy.HasRigidbody || !FrontPunchGrounded())
		{
			return false;
		}
		if (enemy.IsStunned() || enemy.FreezeTimer > 0f || enemy.Rigidbody.frozen || enemy.Rigidbody.grabbed || enemy.TeleportedTimer > 0f || CeilingActive || MountingRiderClaimed())
		{
			return false;
		}
		if (tongueTargetType != TongueTargetType.None || tongueCommandState != TongueCommandState.Released)
		{
			return false;
		}
		if (!PlayerAttackCooldownActive(playerTarget) && tongueAttackRecoveryTimer <= 0f)
		{
			if (mainAttackCooldownTimer <= 0f)
			{
				return false;
			}
			if (TryGetTargetedPlayerHeldItem(out var _))
			{
				return false;
			}
		}
		if (!snatcherVisuals || !snatcherVisuals.FrontPunchPoseReady())
		{
			return false;
		}
		Vector3 position = enemy.Rigidbody.transform.position;
		Vector3 to = PlayerTargetPosition();
		if (Vector3.Distance(position, to) > Mathf.Max(0.1f, frontPunchRange))
		{
			return false;
		}
		if (Mathf.Abs(position.y - playerTarget.transform.position.y) > 1f)
		{
			return false;
		}
		if (!BackKickPathClear(enemy.CenterTransform.position, to))
		{
			return false;
		}
		if (!NavMesh.SamplePosition(position, out var hit, 1f, -1) || !NavMesh.SamplePosition(playerTarget.LastNavmeshPosition, out var hit2, 1f, -1) || NavMesh.Raycast(hit.position, hit2.position, out var _, -1))
		{
			return false;
		}
		if (FindClosestVisiblePlayerTarget(playerTarget))
		{
			ChaseVisionRefresh();
			UpdateState(State.Chase);
			return true;
		}
		frontPunchCooldownTimer = Mathf.Max(0.5f, frontPunchCooldown);
		UpdateState(State.FrontPunchTell);
		return true;
	}

	private void StateFrontPunchTell()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = Mathf.Max(0.1f, frontPunchTellTime);
			frontPunchHitPlayers.Clear();
			frontPunchHitObjects.Clear();
			frontPunchBodyPitch = 0f;
			frontPunchCooldownTimer = Mathf.Max(0.5f, frontPunchCooldown);
			AgentReset();
			RigidbodyReset();
			VoiceSoundPlay(soundFrontPunch);
			SoundPlay(soundBackKickCharge);
		}
		RotationTrackPlayer();
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			enemy.NavMeshAgent.Stop(0.1f);
			enemy.Rigidbody.OverrideFollowPosition(0.1f, 0f);
			if (FrontPunchInterrupted())
			{
				UpdateState(State.FrontPunchRecover);
			}
			else if (!(stateTimer < stateTimerMax))
			{
				float num = Mathf.Abs(Mathf.DeltaAngle(enemy.Rigidbody.transform.eulerAngles.y, rotationTarget.eulerAngles.y));
				UpdateState((num <= 35f) ? State.FrontPunch : State.FrontPunchRecover);
			}
		}
	}

	private void StateFrontPunch()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = Mathf.Max(0.1f, frontPunchTime);
			Vector3 vector = (PlayerTargetLost() ? enemy.Rigidbody.transform.forward : (PlayerTargetPosition() - enemy.Rigidbody.transform.position));
			vector = Vector3.ProjectOnPlane(vector, Vector3.up);
			frontPunchDirection = ((vector.sqrMagnitude > 0.01f) ? vector.normalized : Vector3.ProjectOnPlane(enemy.Rigidbody.transform.forward, Vector3.up).normalized);
			rotationTarget = Quaternion.LookRotation(frontPunchDirection);
			AgentReset();
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (FrontPunchInterrupted() || stateTimer >= stateTimerMax)
		{
			UpdateState(State.FrontPunchRecover);
			return;
		}
		Vector3 position = enemy.Rigidbody.transform.position;
		Vector3 rhs = Vector3.ProjectOnPlane(PlayerTargetPosition() - position, Vector3.up);
		if (rhs.sqrMagnitude > 1f && Vector3.Dot(frontPunchDirection, rhs) > 0f)
		{
			frontPunchDirection = Vector3.RotateTowards(frontPunchDirection, rhs.normalized, MathF.PI / 2f * Time.deltaTime, 0f).normalized;
			rotationTarget = Quaternion.LookRotation(frontPunchDirection);
		}
		Vector3 sourcePosition = position + frontPunchDirection * 1.5f;
		if (!NavMesh.SamplePosition(position, out var hit, 0.75f, -1) || !NavMesh.SamplePosition(sourcePosition, out var hit2, 0.5f, -1) || NavMesh.Raycast(hit.position, hit2.position, out var _, -1) || !BackKickPathClear(enemy.CenterTransform.position, enemy.CenterTransform.position + frontPunchDirection))
		{
			UpdateState(State.FrontPunchRecover);
			return;
		}
		enemy.NavMeshAgent.SetDestination(hit2.position);
		enemy.NavMeshAgent.OverrideAgent(Mathf.Max(0.1f, frontPunchSpeed), Mathf.Max(chaseAcceleration, frontPunchSpeed * 5f), 0.1f);
		enemy.Rigidbody.OverrideFollowPosition(0.1f, Mathf.Max(0.1f, frontPunchSpeed));
	}

	private void StateFrontPunchRecover()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = Mathf.Max(0.1f, frontPunchRecoverTime);
			SoundPlay(soundBackKick);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			enemy.NavMeshAgent.Stop(0.1f);
			enemy.Rigidbody.OverrideFollowPosition(0.1f, 0f);
			if (stateTimer >= stateTimerMax)
			{
				UpdateState(PursuitState());
			}
		}
	}

	private bool FrontPunchInterrupted()
	{
		if (!PlayerTargetLost() && enemy.HasRigidbody && !enemy.Rigidbody.grabbed && !enemy.IsStunned() && !(enemy.TeleportedTimer > 0f) && !CeilingActive && !MountingRiderClaimed() && !(enemy.FreezeTimer > 0f) && !enemy.Rigidbody.frozen)
		{
			return !FrontPunchGrounded();
		}
		return true;
	}

	private bool FrontPunchGrounded()
	{
		if (!suspension && enemy.HasRigidbody)
		{
			suspension = enemy.Rigidbody.GetComponent<EnemySnatcherSuspension>();
		}
		if ((bool)suspension)
		{
			return suspension.HindSupportActive;
		}
		return false;
	}

	private void FrontPunchPhysicsTick()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !FrontPunchActive || stateImpulse || !enemy.HasRigidbody || enemy.Rigidbody.grabbed || enemy.Rigidbody.frozen || enemy.FreezeTimer > 0f || enemy.TeleportedTimer > 0f || CeilingPhysicsActive || !FrontPunchGrounded())
		{
			return;
		}
		if (!suspension)
		{
			suspension = enemy.Rigidbody.GetComponent<EnemySnatcherSuspension>();
		}
		if ((bool)suspension && suspension.isActiveAndEnabled)
		{
			float target = (0f - Mathf.Clamp(frontPunchBodyAngle, 0f, 35f)) * FrontPunchPoseWeight;
			frontPunchBodyPitch = Mathf.MoveTowards(frontPunchBodyPitch, target, 100f * Time.fixedDeltaTime);
			enemy.Rigidbody.DisableFollowRotation(0.1f, rearingRotationResetSpeed);
			suspension.OverrideRearingPitch(frontPunchBodyPitch, frontPunchRotationStrength);
			Rigidbody rb = enemy.Rigidbody.rb;
			if ((bool)rb && !rb.isKinematic)
			{
				FrontPunchLungePhysicsTick(rb);
				float num = Mathf.Clamp((Mathf.Clamp(Mathf.DeltaAngle(rb.rotation.eulerAngles.y, rotationTarget.eulerAngles.y) * 12f, -240f, 240f) * (MathF.PI / 180f) - rb.angularVelocity.y) * 24f, -100f, 100f);
				rb.AddTorque(Vector3.up * num, ForceMode.Acceleration);
			}
		}
	}

	private void FrontPunchLungePhysicsTick(Rigidbody _rigidbody)
	{
		if (currentState == State.FrontPunch && !(stateTimer >= Mathf.Min(0.25f, stateTimerMax)) && !PlayerTargetLost() && !enemy.IsStunned())
		{
			float num = Vector3.Dot(_rigidbody.linearVelocity, frontPunchDirection);
			float num2 = Mathf.Max(1f, num * 0.15f);
			if (BackKickPathClear(enemy.CenterTransform.position, enemy.CenterTransform.position + frontPunchDirection * num2))
			{
				float num3 = Mathf.Max(0.1f, frontPunchSpeed) * 1.5f;
				float num4 = Mathf.Clamp((num3 - num) / Time.fixedDeltaTime, 0f, Mathf.Max(60f, num3 / 0.15f));
				enemy.Rigidbody.DisableFollowPosition(0.05f, 10f);
				_rigidbody.AddForce(frontPunchDirection * num4, ForceMode.Acceleration);
			}
		}
	}

	private void FrontPunchHitApply(PlayerAvatar _player, Vector3 _point, Vector3 _force)
	{
		if (!_player || _player.deadSet || _player.isDisabled || PlayerCocoonHeld(_player))
		{
			return;
		}
		KickHitSoundPlay(_point, _frontPunch: true, _playerHit: true);
		if ((!SemiFunc.IsMultiplayer() || _player.photonView.IsMine) && (bool)_player.tumble && (bool)_player.playerHealth)
		{
			_player.playerHealth.Hurt(Mathf.Max(0, frontPunchDamage), savingGrace: true, SemiFunc.EnemyGetIndex(enemy));
			if (!_player.deadSet)
			{
				_player.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
				_player.tumble.TumbleOverrideTime(Mathf.Max(0.1f, frontPunchTumbleTime));
				_player.tumble.TumbleForce(_force);
			}
		}
	}

	[PunRPC]
	private void FrontPunchHitRPC(int _viewID, Vector3 _point, Vector3 _force, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			PhotonView photonView = PhotonView.Find(_viewID);
			if ((bool)photonView)
			{
				FrontPunchHitApply(photonView.GetComponent<PlayerAvatar>(), _point, _force);
			}
		}
	}

	private void FrontPunchReset()
	{
		foreach (SphereCollider frontPunchHurtCollider in frontPunchHurtColliders)
		{
			if ((bool)frontPunchHurtCollider)
			{
				frontPunchHurtCollider.enabled = false;
			}
		}
		frontPunchHitPlayers.Clear();
		frontPunchHitObjects.Clear();
		frontPunchCooldownTimer = 0f;
		frontPunchSenseTimer = 0f;
		frontPunchBodyPitch = 0f;
		frontPunchDirection = Vector3.zero;
		frontPunchPreviousCenter = Vector3.zero;
	}

	internal void FrontPunchHurtTick()
	{
		if (!base.isActiveAndEnabled || !enemy || !snatcherVisuals)
		{
			return;
		}
		bool flag = FrontPunchActive && !DeathActive && !enemy.IsStunned() && SemiFunc.IsMasterClientOrSingleplayer();
		if (flag && frontPunchHurtColliders.Count == 0)
		{
			foreach (EnemySnatcherVisuals.GaitLeg gaitLeg in snatcherVisuals.gaitLegs)
			{
				if (gaitLeg != null && gaitLeg.frontLeg && (bool)gaitLeg.hoofTransform)
				{
					GameObject obj = new GameObject("Front Punch Hurt Collider");
					obj.layer = LayerMask.NameToLayer("Ignore Raycast");
					obj.transform.SetParent(gaitLeg.hoofTransform, worldPositionStays: false);
					SphereCollider sphereCollider = obj.AddComponent<SphereCollider>();
					sphereCollider.isTrigger = true;
					sphereCollider.enabled = false;
					Transform transform = gaitLeg.hoofTransform.Find("Foot Toe");
					Transform transform2 = gaitLeg.hoofTransform.Find("Foot Heel");
					sphereCollider.center = (((bool)transform && (bool)transform2) ? ((transform.localPosition + transform2.localPosition) * 0.5f) : Vector3.zero);
					frontPunchHurtColliders.Add(sphereCollider);
					frontPunchPreviousHoofPositions.Add(sphereCollider.transform.TransformPoint(sphereCollider.center));
				}
			}
		}
		bool flag2 = flag && !stateImpulse && currentState == State.FrontPunch && FrontPunchGrounded() && enemy.FreezeTimer <= 0f && !enemy.Rigidbody.frozen && !enemy.Rigidbody.grabbed && enemy.TeleportedTimer <= 0f;
		Vector3 position = enemy.CenterTransform.position;
		Vector3 vector = frontPunchPreviousCenter;
		frontPunchPreviousCenter = position;
		for (int i = 0; i < frontPunchHurtColliders.Count; i++)
		{
			SphereCollider sphereCollider2 = frontPunchHurtColliders[i];
			if (!sphereCollider2)
			{
				continue;
			}
			sphereCollider2.radius = Mathf.Max(0.02f, frontPunchHoofRadius);
			sphereCollider2.enabled = flag2;
			Vector3 vector2 = sphereCollider2.transform.TransformPoint(sphereCollider2.center);
			Vector3 vector3 = frontPunchPreviousHoofPositions[i];
			frontPunchPreviousHoofPositions[i] = vector2;
			if (!flag2)
			{
				continue;
			}
			float num = Mathf.Max(2.5f, enemy.Rigidbody.rb.linearVelocity.magnitude * Time.deltaTime + 2.5f);
			if (Vector3.Distance(vector3, vector2) > num)
			{
				vector3 = vector2;
			}
			Vector3 lossyScale = sphereCollider2.transform.lossyScale;
			float radius = sphereCollider2.radius * Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z));
			int layerMask = (int)SemiFunc.LayerMaskGetPhysGrabObject() | LayerMask.GetMask("Player");
			int num2 = Physics.OverlapCapsuleNonAlloc(vector3, vector2, radius, frontPunchOverlapBuffer, layerMask, QueryTriggerInteraction.Collide);
			Collider[] array = frontPunchOverlapBuffer;
			if (num2 == frontPunchOverlapBuffer.Length)
			{
				array = Physics.OverlapCapsule(vector3, vector2, radius, layerMask, QueryTriggerInteraction.Collide);
				num2 = array.Length;
			}
			for (int j = 0; j < num2; j++)
			{
				Collider collider = array[j];
				if (!collider)
				{
					continue;
				}
				PlayerAvatar playerAvatar = collider.GetComponentInParent<PlayerAvatar>();
				if (!playerAvatar)
				{
					PlayerController componentInParent = collider.GetComponentInParent<PlayerController>();
					if ((bool)componentInParent)
					{
						playerAvatar = componentInParent.playerAvatarScript;
					}
				}
				if (!playerAvatar)
				{
					PlayerTumble componentInParent2 = collider.GetComponentInParent<PlayerTumble>();
					if ((bool)componentInParent2)
					{
						playerAvatar = componentInParent2.playerAvatar;
					}
				}
				if ((bool)playerAvatar && (playerAvatar.isDisabled || playerAvatar.deadSet || frontPunchHitPlayers.Contains(playerAvatar)))
				{
					continue;
				}
				Vector3 rhs = vector2 - vector3;
				float t = ((rhs.sqrMagnitude > 1E-06f) ? Mathf.Clamp01(Vector3.Dot(collider.bounds.center - vector3, rhs) / rhs.sqrMagnitude) : 1f);
				Vector3 vector4 = collider.ClosestPoint(Vector3.Lerp(vector3, vector2, t));
				Vector3 forward = enemy.Rigidbody.transform.forward;
				forward.y = 0f;
				Vector3 vector5 = Vector3.Lerp(vector, position, t);
				if (Vector3.Dot(vector4 - vector5, forward) < 0.15f || !BackKickPathClear(vector5, vector4))
				{
					continue;
				}
				if (!playerAvatar)
				{
					KickObjectHitSound(collider, vector4, frontPunchHitObjects, _frontPunch: true);
					continue;
				}
				frontPunchHitPlayers.Add(playerAvatar);
				Vector3 vector6 = ((frontPunchDirection.sqrMagnitude > 0.01f) ? frontPunchDirection.normalized : forward.normalized) * Mathf.Max(0f, frontPunchForce) + Vector3.up * Mathf.Max(0f, frontPunchUpForce);
				if (SemiFunc.IsMultiplayer())
				{
					base.photonView.RPC("FrontPunchHitRPC", RpcTarget.All, playerAvatar.photonView.ViewID, vector4, vector6);
				}
				else
				{
					FrontPunchHitApply(playerAvatar, vector4, vector6);
				}
			}
		}
	}

	private void StateJumpCharge()
	{
		RotationTrackPoint(jumpTargetPosition);
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = Mathf.Max(0.1f, jumpChargeTime);
			if (!suspension && enemy.HasRigidbody)
			{
				suspension = enemy.Rigidbody.GetComponent<EnemySnatcherSuspension>();
			}
			if ((bool)suspension)
			{
				suspension.JumpBodyHeightBegin();
			}
			SoundPlay(soundJumpCharge);
		}
		JumpMovementOverride();
	}

	private void StateJump()
	{
		if (ceilingState == CeilingState.Fall && !PlayerTargetLost())
		{
			RotationTrackPlayer();
		}
		else
		{
			RotationTrackPoint(jumpTargetPosition);
		}
		if (stateImpulse)
		{
			stateImpulse = false;
			bool num = jumpLandRearmTimer > 0f;
			jumpLandRearmTimer = 0f;
			if (!suspension && enemy.HasRigidbody)
			{
				suspension = enemy.Rigidbody.GetComponent<EnemySnatcherSuspension>();
			}
			if ((bool)suspension)
			{
				suspension.JumpBodyHeightReset();
			}
			stateTimer = 0f;
			stateTimerMax = Mathf.Max(0.1f, jumpAirTimeout);
			if (!num && ceilingState != CeilingState.Fall)
			{
				SoundPlay(soundJump);
				SoundPlay(soundJumpExplosion);
				SoundPlay(soundJumpLift);
				SoundPlay(soundJumpWhoosh);
				JumpParticlesPlay(jumpTakeoffParticlesPrefab);
				GameDirector.instance.CameraShake.ShakeDistance(8.4f, 5f, 20f, enemy.CenterTransform.position, 0.3f);
				GameDirector.instance.CameraImpact.ShakeDistance(11.2f, 5f, 20f, enemy.CenterTransform.position, 0.15f);
			}
		}
		JumpAirMovementOverride();
	}

	private void StateJumpLand()
	{
		if (ceilingState == CeilingState.Fall && !PlayerTargetLost())
		{
			RotationTrackPlayer();
		}
		else
		{
			RotationTrackPoint(jumpTargetPosition);
		}
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = JumpLandingMaximumDuration;
			if (ceilingState == CeilingState.Fall && SemiFunc.IsMasterClientOrSingleplayer())
			{
				if (enemy.HasJump)
				{
					enemy.Jump.SnatcherLandingConsume();
				}
				JumpVoicePlay(_landing: true);
			}
			if ((bool)snatcherVisuals)
			{
				snatcherVisuals.JumpLandingMaximumReset();
			}
			jumpLandMotionTimer = 0f;
			jumpLandSettleTimer = 0f;
			jumpLandSupportLossTimer = 0f;
			if (!suspension && enemy.HasRigidbody)
			{
				suspension = enemy.Rigidbody.GetComponent<EnemySnatcherSuspension>();
			}
			if ((bool)suspension)
			{
				suspension.JumpBodyHeightBegin();
				suspension.OverrideJumpBodyHeight(0f, jumpBodyHeightForce, jumpLandVerticalDamping, jumpBodyHeightMaxAcceleration, 0f, jumpBodyHeightTargetSmoothTime, jumpBodyHeightTargetMaxSpeed);
			}
			SoundPlay(soundLand);
			JumpParticlesPlay(jumpLandSmokePrefab);
			if (jumpReturnState != State.Spawn)
			{
				JumpLandingHurt();
			}
			GameDirector.instance.CameraShake.ShakeDistance(12f, 5f, 20f, enemy.CenterTransform.position, 0.3f);
			GameDirector.instance.CameraImpact.ShakeDistance(16f, 5f, 20f, enemy.CenterTransform.position, 0.15f);
		}
		JumpLandingMovementOverride();
	}

	private void StateStun()
	{
		loopStunOverrideTimer = 0.1f;
		if (stateImpulse)
		{
			stateImpulse = false;
			VoiceSoundPlay(soundStunIntro);
			SoundPlay(soundStunIntroSfx);
			ReleaseGrabbedPlayer();
			AgentReset();
			RigidbodyReset();
			if (SemiFunc.IsMasterClientOrSingleplayer() && enemy.HasRigidbody)
			{
				enemy.Rigidbody.rb.AddTorque(-enemy.Rigidbody.transform.right * 20f, ForceMode.Impulse);
			}
		}
		if (enemy.HasVision)
		{
			enemy.Vision.DisableVision(1f);
		}
		if (!enemy.IsStunned())
		{
			UpdateState(State.StunEnd);
		}
	}

	private void StateStunEnd()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = (snatcherVisuals ? snatcherVisuals.StunFootingRecoveryTimeout() : 1f);
			loopStunOverrideTimer = 0f;
			VoiceSoundPlay(soundStunOutro);
			SoundPlay(soundStunOutroSfx);
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if ((bool)snatcherVisuals)
		{
			if (snatcherVisuals.StunFootingRecoveryComplete() || stateTimer >= stateTimerMax)
			{
				UpdateState(PursuitState());
			}
		}
		else if (stateTimer >= stateTimerMax)
		{
			UpdateState(PursuitState());
		}
	}

	private void StateDeath()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			if (!DeathActive)
			{
				deathElapsed = 0f;
				deathZapTimer = 0.35f;
				deathFloatPosition = ((enemy.HasRigidbody && (bool)enemy.Rigidbody.rb) ? enemy.Rigidbody.rb.position : base.transform.position);
			}
			VoiceSoundPlay(soundDeath);
			stateTimerMax = DeathChargeDuration;
			RiderDismount(_eject: false);
			ReleaseGrabbedPlayer();
			physObjectHoldOverrideTimer = 0f;
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				TongueCommandRelease();
			}
			AgentReset();
			RigidbodyReset();
			DeathParticles();
			DeathBuildUpSoundSetup();
		}
		DeathMovementOverride();
		if (SemiFunc.IsMasterClientOrSingleplayer() && (stateTimer >= stateTimerMax || deathElapsed >= DeathChargeDuration))
		{
			UpdateState(State.Despawn);
		}
	}

	private void StateDespawn()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = (DeathActive ? Mathf.Min(TeleportOutDuration, DeathDuration - DeathChargeDuration) : TeleportOutDuration);
			VoiceSoundPlay(soundDespawn);
			ReleaseGrabbedPlayer();
			AgentReset();
			RigidbodyReset();
			TeleportOut();
		}
		TeleportMovementOverride();
		if (DeathActive)
		{
			DeathMovementOverride();
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && (stateTimer >= stateTimerMax || (DeathActive && deathElapsed >= DeathDuration)))
		{
			enemy.EnemyParent.Despawn();
		}
	}

	private bool TerminalStateTick()
	{
		if (!enemy)
		{
			return false;
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && currentState != State.Death && currentState != State.Despawn && (DeathActive || (enemy.HasHealth && enemy.Health.dead)))
		{
			UpdateState(State.Death);
		}
		if (currentState != State.Death && currentState != State.Despawn)
		{
			return false;
		}
		if (DeathActive)
		{
			deathElapsed += Time.deltaTime;
		}
		if (stateTimer < stateTimerMax)
		{
			stateTimer += Time.deltaTime;
		}
		OverrideTimerTick();
		StateMachine();
		if (!base.isActiveAndEnabled)
		{
			return true;
		}
		PlayLoopSoundLogic();
		DeathBuildUpSoundTick();
		return true;
	}

	private void DeathMovementOverride()
	{
		if (enemy.HasVision)
		{
			enemy.Vision.DisableVision(0.2f);
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (enemy.HasNavMeshAgent)
		{
			enemy.NavMeshAgent.ResetPath();
			enemy.NavMeshAgent.Stop(0.2f);
		}
		if (enemy.HasRigidbody)
		{
			enemy.Rigidbody.DeactivateFollowTargetPhysics(0.2f);
			enemy.Rigidbody.DeactivateCustomGravity(0.2f);
			PhysGrabObject physGrabObject = enemy.Rigidbody.physGrabObject;
			if ((bool)physGrabObject)
			{
				physGrabObject.OverrideZeroGravity(0.2f);
				physGrabObject.OverrideDrag(Mathf.Max(0f, deathDrag), 0.2f);
				physGrabObject.OverrideAngularDrag(Mathf.Max(0f, deathAngularDrag), 0.2f);
			}
		}
	}

	private void RigidbodyFollowTargetCapture()
	{
		if (!rigidbodyFollowTarget)
		{
			EnemyRigidbody enemyRigidbody = (enemy ? enemy.Rigidbody : null);
			if (!enemyRigidbody)
			{
				enemyRigidbody = SnatcherRoot().GetComponentInChildren<EnemyRigidbody>(includeInactive: true);
			}
			if ((bool)enemyRigidbody && (bool)enemyRigidbody.followTarget && !(enemyRigidbody.followTarget == base.transform) && enemyRigidbody.followTarget.IsChildOf(base.transform))
			{
				rigidbodyFollowTarget = enemyRigidbody.followTarget;
				rigidbodyFollowTargetLocalPosition = rigidbodyFollowTarget.localPosition;
				rigidbodyFollowTargetLocalRotation = rigidbodyFollowTarget.localRotation;
			}
		}
	}

	private void RigidbodyFollowTargetReset()
	{
		if ((bool)rigidbodyFollowTarget)
		{
			rigidbodyFollowTarget.localPosition = rigidbodyFollowTargetLocalPosition;
			rigidbodyFollowTarget.localRotation = rigidbodyFollowTargetLocalRotation;
		}
	}

	private void FullPhysicsReset()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)enemy && enemy.HasRigidbody && (bool)enemy.Rigidbody)
		{
			enemy.Rigidbody.DeactivateFollowTargetPhysics(0f);
			enemy.Rigidbody.DeactivateCustomGravity(0f);
			PhysGrabObject physGrabObject = enemy.Rigidbody.physGrabObject;
			if ((bool)physGrabObject && (bool)physGrabObject.rb)
			{
				physGrabObject.OverrideZeroGravity(0f);
				physGrabObject.OverrideDrag(0f, 0f);
				physGrabObject.OverrideAngularDrag(0f, 0f);
				physGrabObject.rb.useGravity = true;
				physGrabObject.rb.linearDamping = physGrabObject.dragOriginal;
				physGrabObject.rb.angularDamping = physGrabObject.angularDragOriginal;
			}
		}
	}

	private void DeathPhysicsTick()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)enemy && enemy.HasRigidbody && (bool)enemy.Rigidbody.rb)
		{
			Rigidbody rb = enemy.Rigidbody.rb;
			if (!rb.isKinematic)
			{
				DeathMovementOverride();
				float deathProgress = DeathProgress;
				Vector3 vector = (deathFloatPosition + Vector3.up * (Mathf.Max(0f, deathLiftDistance) * Mathf.Max(0f, deathLiftMultiplier) * Mathf.SmoothStep(0f, 1f, DeathChargeProgress)) - rb.position) * Mathf.Max(0f, deathLiftStrength) - rb.linearVelocity * Mathf.Max(0f, deathLiftDamping);
				rb.AddForce(Vector3.ClampMagnitude(vector, 80f), ForceMode.Acceleration);
				Vector3 vector2 = (Vector3.up * (Mathf.Max(0f, deathSpinSpeed) * (MathF.PI / 180f) * deathProgress * deathProgress) - rb.angularVelocity) * Mathf.Max(0f, deathSpinStrength);
				rb.AddTorque(Vector3.ClampMagnitude(vector2, 60f), ForceMode.Acceleration);
			}
		}
	}

	private void DeathZapTick()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !DeathActive || !enemy || !enemy.CenterTransform)
		{
			return;
		}
		deathZapTimer = Mathf.Max(0f, deathZapTimer - Time.fixedDeltaTime);
		if (deathZapTimer > 0f || DeathBuildUpWeight <= 0.05f)
		{
			return;
		}
		float deathChargeProgress = DeathChargeProgress;
		float t = deathChargeProgress * deathChargeProgress;
		deathZapTimer = Mathf.Max(0.1f, Mathf.Lerp(deathZapInterval.x, deathZapInterval.y, t));
		if (UnityEngine.Random.value >= Mathf.Clamp01(Mathf.Lerp(deathZapChance.x, deathZapChance.y, t)))
		{
			return;
		}
		Vector3 position = enemy.CenterTransform.position;
		float num = Mathf.Clamp(deathZapRange, 0f, 5f);
		if (num <= 0f)
		{
			return;
		}
		DeathZapTargetsFind(position, num);
		for (int num2 = deathZapTargets.Count - 1; num2 >= 0; num2--)
		{
			int index = UnityEngine.Random.Range(0, num2 + 1);
			Component component = deathZapTargets[index];
			deathZapTargets[index] = deathZapTargets[num2];
			PlayerAvatar playerAvatar = component as PlayerAvatar;
			PhysGrabObject physGrabObject = component as PhysGrabObject;
			Vector3 position2 = (playerAvatar ? PlayerPosition(playerAvatar) : physGrabObject.centerPoint);
			if (DeathZapHit(position, position2, num, out var _hit) && !(playerAvatar ? (TongueHitPlayer(_hit.collider) != playerAvatar) : (_hit.collider.GetComponentInParent<PhysGrabObject>() != physGrabObject)))
			{
				Vector3 normalized = (_hit.point - position).normalized;
				float num3 = Mathf.Clamp(Mathf.Lerp(deathZapSpeed.x, deathZapSpeed.y, deathChargeProgress), 0f, 20f) * DeathBuildUpWeight;
				if ((bool)physGrabObject)
				{
					physGrabObject.rb.AddForceAtPosition(normalized * num3, _hit.point, ForceMode.VelocityChange);
				}
				float num4 = Mathf.Lerp(0.5f, 1f, deathChargeProgress) * DeathBuildUpWeight;
				if ((bool)playerAvatar)
				{
					if (SemiFunc.IsMultiplayer())
					{
						base.photonView.RPC("DeathZapPlayerRPC", RpcTarget.All, playerAvatar.photonView.ViewID, position, _hit.point, num3, num4);
					}
					else
					{
						DeathZapPlayerApply(playerAvatar, position, _hit.point, num3, num4);
					}
				}
				else if (SemiFunc.IsMultiplayer())
				{
					base.photonView.RPC("DeathZapRPC", RpcTarget.All, position, _hit.point, num4);
				}
				else
				{
					DeathZapVisual(position, _hit.point, num4);
				}
				break;
			}
		}
	}

	private void DeathZapTargetsFind(Vector3 _origin, float _range)
	{
		deathZapTargets.Clear();
		int num = Physics.OverlapSphereNonAlloc(_origin, _range, deathZapOverlaps, SemiFunc.LayerMaskGetPhysGrabObject(), QueryTriggerInteraction.Ignore);
		for (int i = 0; i < num; i++)
		{
			Collider collider = deathZapOverlaps[i];
			if ((bool)collider)
			{
				PhysGrabObject componentInParent = collider.GetComponentInParent<PhysGrabObject>();
				if (DeathZapTargetValid(componentInParent) && !deathZapTargets.Contains(componentInParent) && !((componentInParent.centerPoint - _origin).sqrMagnitude > _range * _range))
				{
					deathZapTargets.Add(componentInParent);
				}
			}
		}
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if ((bool)item && !item.isDisabled && !item.deadSet && item.isActiveAndEnabled && (bool)item.tumble && (bool)item.tumble.rb && (!SemiFunc.IsMultiplayer() || (bool)item.photonView) && !((PlayerPosition(item) - _origin).sqrMagnitude > _range * _range))
			{
				deathZapTargets.Add(item);
			}
		}
	}

	private bool DeathZapTargetValid(PhysGrabObject _target)
	{
		if (!_target || _target.dead || !_target.isActiveAndEnabled || !_target.gameObject.activeInHierarchy || !_target.rb || _target.rb.isKinematic)
		{
			return false;
		}
		if (_target.isPlayer || _target.isEnemy || TonguePhysObjectEquipped(_target))
		{
			return false;
		}
		if (enemy.HasRigidbody && _target == enemy.Rigidbody.physGrabObject)
		{
			return false;
		}
		return true;
	}

	private bool DeathZapHit(Vector3 _origin, Vector3 _position, float _range, out RaycastHit _hit)
	{
		_hit = default;
		Vector3 vector = _position - _origin;
		if (vector.sqrMagnitude <= 0.0001f || vector.sqrMagnitude > _range * _range)
		{
			return false;
		}
		int num = Physics.RaycastNonAlloc(_origin, vector.normalized, deathZapHits, Mathf.Min(_range, vector.magnitude + 0.05f), SemiFunc.LayerMaskGetShouldHits(), QueryTriggerInteraction.Ignore);
		if (num >= deathZapHits.Length)
		{
			return false;
		}
		float num2 = float.MaxValue;
		for (int i = 0; i < num; i++)
		{
			RaycastHit raycastHit = deathZapHits[i];
			if (!(raycastHit.distance >= num2) && TongueAttackColliderValid(raycastHit.collider))
			{
				_hit = raycastHit;
				num2 = raycastHit.distance;
			}
		}
		return _hit.collider;
	}

	private void DeathZapPlayerApply(PlayerAvatar _player, Vector3 _origin, Vector3 _point, float _speed, float _strength)
	{
		DeathZapVisual(_origin, _point, _strength);
		if ((bool)_player && !_player.isDisabled && !_player.deadSet && (bool)_player.tumble && (bool)_player.tumble.rb && (!SemiFunc.IsMultiplayer() || ((bool)_player.photonView && _player.photonView.IsMine)))
		{
			Vector3 normalized = (_point - _origin).normalized;
			_player.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
			_player.tumble.TumbleOverrideTime(2f);
			_player.tumble.TumbleForce(normalized * (_speed * _player.tumble.rb.mass));
		}
	}

	private void DeathZapVisual(Vector3 _origin, Vector3 _point, float _strength)
	{
		if (DeathActive)
		{
			if (!deathVisual)
			{
				DeathParticles();
			}
			if ((bool)deathVisual)
			{
				deathVisual.ObjectZap(_origin, _point, _strength);
			}
			GameDirector.instance.CameraShake.ShakeDistance(1.5f * _strength, 1f, 5f, _point, 0.08f);
			GameDirector.instance.CameraImpact.ShakeDistance(3f * _strength, 1f, 5f, _point, 0.05f);
		}
	}

	[PunRPC]
	private void DeathZapRPC(Vector3 _origin, Vector3 _point, float _strength, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			DeathZapVisual(_origin, _point, _strength);
		}
	}

	[PunRPC]
	private void DeathZapPlayerRPC(int _playerViewID, Vector3 _origin, Vector3 _point, float _speed, float _strength, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			PhotonView photonView = PhotonView.Find(_playerViewID);
			DeathZapPlayerApply(photonView ? photonView.GetComponent<PlayerAvatar>() : null, _origin, _point, _speed, _strength);
		}
	}

	private void TeleportSpawnIn()
	{
		if ((bool)snatcherVisuals)
		{
			snatcherVisuals.TeleportSpawnIn(TeleportSpawnDuration);
		}
	}

	private void TeleportOut()
	{
		if ((bool)snatcherVisuals)
		{
			snatcherVisuals.TeleportOut(DeathActive ? Mathf.Min(TeleportOutDuration, DeathDuration - DeathChargeDuration) : TeleportOutDuration);
		}
	}

	private void TeleportMovementOverride()
	{
		if (enemy.HasStateStunned)
		{
			enemy.StateStunned.OverrideDisable(0.2f);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (enemy.HasNavMeshAgent)
			{
				enemy.NavMeshAgent.ResetPath();
				enemy.NavMeshAgent.Stop(0.2f);
			}
			if (enemy.HasRigidbody)
			{
				enemy.Rigidbody.OverrideFollowPosition(0.2f, 0f);
				enemy.Rigidbody.DisableFollowRotation(0.2f, 5f);
			}
		}
	}

	private void TeleportPhysicsTick()
	{
		if ((currentState == State.Spawn || currentState == State.Despawn) && SemiFunc.IsMasterClientOrSingleplayer() && enemy.HasRigidbody && (bool)enemy.Rigidbody.rb)
		{
			Rigidbody rb = enemy.Rigidbody.rb;
			Vector3 force = Vector3.ClampMagnitude(-rb.linearVelocity * Mathf.Max(0f, teleportLinearDamping), Mathf.Max(0f, teleportMaxDampingAcceleration));
			Vector3 torque = Vector3.ClampMagnitude(-rb.angularVelocity * Mathf.Max(0f, teleportAngularDamping), Mathf.Max(0f, teleportMaxDampingAcceleration));
			rb.AddForce(force, ForceMode.Acceleration);
			rb.AddTorque(torque, ForceMode.Acceleration);
		}
	}

	private void StateBackToNavmesh()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0f;
			stateTimerMax = Mathf.Max(0.1f, backToNavmeshTime);
			recoveryJumpTargetTimer = 0f;
			ReleaseGrabbedPlayer();
			AgentReset();
			RigidbodyReset();
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (!enemy.HasNavMeshAgent || !enemy.HasRigidbody)
		{
			StuckDespawn();
			return;
		}
		if (enemy.HasVision)
		{
			enemy.Vision.DisableVision(0.2f);
		}
		if (enemy.HasJump)
		{
			enemy.Jump.SnatcherGapDisable(0.2f);
		}
		Vector3 position = enemy.Rigidbody.transform.position;
		Vector3 vector = position - stuckPosition;
		vector.y = 0f;
		if (vector.magnitude >= Mathf.Max(0.5f, stuckProgressDistance) && enemy.HasGrounded && enemy.Grounded.grounded && NavmeshRecoveryPoint(position, 0.5f, out var _point))
		{
			enemy.NavMeshAgent.Enable();
			enemy.NavMeshAgent.Warp(_point, _force: true);
			NavMeshAgent agent = enemy.NavMeshAgent.Agent;
			if ((bool)agent && agent.enabled && agent.isOnNavMesh)
			{
				StuckRecoveryReset();
				UpdateState(PursuitState());
				return;
			}
		}
		if (stateTimer >= stateTimerMax || navmeshRecoveryRequestTimer > 0f)
		{
			navmeshRecoveryRequestTimer = 0f;
			recoveryJumpTargetTimer = 0f;
			stateTimer = 0f;
		}
		if (recoveryJumpTargetTimer <= 0f)
		{
			if (!NavmeshRecoveryDestinationPick())
			{
				enemy.NavMeshAgent.Stop(0.2f);
				return;
			}
			recoveryJumpTargetTimer = Mathf.Max(0.1f, backToNavmeshTime) + Mathf.Max(0.1f, jumpAirTimeout) + JumpLandingMaximumDuration + 1f;
		}
		RotationTrackPoint(recoveryJumpPosition);
		NavMeshAgent agent2 = enemy.NavMeshAgent.Agent;
		if (stateTimer < stateTimerMax * 0.5f && NavmeshRecoveryPoint(position, 0.5f, out var _) && (bool)agent2 && agent2.enabled && agent2.isOnNavMesh && !agent2.Raycast(recoveryJumpPosition, out var _))
		{
			enemy.NavMeshAgent.SetDestination(recoveryJumpPosition);
			enemy.NavMeshAgent.OverrideAgent(Mathf.Max(0.1f, backToNavmeshSpeed), 10f, 0.2f);
			return;
		}
		enemy.NavMeshAgent.Stop(0.2f);
		if (enemy.HasJump && enemy.Jump.stuckJump && !(stuckJumpTimer < Mathf.Max(5f, stuckJumpTime)) && enemy.HasGrounded && enemy.Grounded.grounded && !(enemy.Jump.jumpCooldown > 0f))
		{
			JumpStart(recoveryJumpPosition, enemy.Jump.stuckJumpForceUp, enemy.Jump.stuckJumpForceSide, enemy.Jump.stuckJumpDelay);
		}
	}

	private void MountingLogic()
	{
		MountingFind();
		MountingVisualAnchorSetup();
		MountingTumbleDamageOverride();
		if (!mounting)
		{
			return;
		}
		bool flag = CeilingActive || (BackKickActive && (currentState != State.BackKickCharge || !mounting.Driver())) || currentState == State.BackKickApproach || RiderDismountState() || ((bool)enemy && (enemy.IsStunned() || enemy.CurrentState == EnemyState.Despawn));
		if (flag)
		{
			mounting.OverrideDisableMounting(0.2f);
		}
		mounting.MinimumGrabTimeSet(Mathf.Max(4f, riderMinimumGrabTime));
		PlayerAvatar playerAvatar = mounting.Driver();
		if ((bool)playerAvatar && !flag && (bool)enemy && enemy.HasRigidbody)
		{
			enemy.Rigidbody.OverrideMountedGrab();
		}
		if (!flag)
		{
			RiderCameraAimTick(playerAvatar);
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (!playerAvatar)
		{
			if (currentState == State.RiderPanic)
			{
				UpdateState(PursuitState());
			}
		}
		else if (CeilingActive || RiderInvalid(playerAvatar) || RiderDismountState() || enemy.IsStunned() || enemy.CurrentState == EnemyState.Despawn)
		{
			RiderDismount(_eject: false);
			if (currentState == State.RiderPanic)
			{
				UpdateState(PursuitState());
			}
		}
		else
		{
			if (riderEjectState != RiderEjectState.None)
			{
				return;
			}
			if (currentState != State.RiderPanic && RiderRemountPunishActive(playerAvatar))
			{
				RiderRemountPunishGrab(playerAvatar);
			}
			else if (RiderDistanceEjection(playerAvatar))
			{
				RiderEjectKick();
			}
			else if (currentState != State.RiderPanic && !RiderPanicWaitState())
			{
				if (SemiFunc.EnemyForceLeave(enemy))
				{
					RiderEjectKick();
				}
				else
				{
					UpdateState(State.RiderPanic);
				}
			}
		}
	}

	private void RiderCameraAimTick(PlayerAvatar rider)
	{
		if ((bool)rider && rider.isLocal && !RiderInvalid(rider) && (bool)enemy && enemy.HasRigidbody && (bool)enemy.Rigidbody && (bool)CameraAim.Instance)
		{
			Vector3 vector = Vector3.ProjectOnPlane(enemy.Rigidbody.transform.forward, Vector3.up);
			if (!(vector.sqrMagnitude < 0.001f))
			{
				CameraAim instance = CameraAim.Instance;
				Vector3 position = instance.transform.position + vector.normalized * 20f;
				instance.AimTargetSoftSet(position, 0.1f, Mathf.Max(0f, riderCameraAimStrength), Mathf.Max(0f, riderCameraAimStrengthNoInput), base.gameObject, 200);
			}
		}
	}

	private void MountingFind()
	{
		if (!mounting && (bool)enemy && enemy.HasRigidbody && (bool)enemy.Rigidbody)
		{
			mounting = enemy.Rigidbody.GetComponent<SemiMounting>();
		}
	}

	private void MountingVisualAnchorSetup()
	{
		if (!mountingVisualAnchorReady && (bool)mounting && mounting.seats != null && mounting.seats.Length != 0)
		{
			SemiMounting.MountSeat mountSeat = mounting.seats[0];
			if ((bool)mountSeat.seatTransform)
			{
				mountSeat.visualAnchor = mountSeat.seatTransform;
				mountSeat.visualLocalOffset = riderSeatVisualLocalOffset;
				mountSeat.visualLocalEuler = riderSeatVisualLocalEuler;
				mountingVisualAnchorReady = true;
			}
		}
	}

	private void MountingTumbleDamageOverride()
	{
		if (!mounting)
		{
			return;
		}
		PlayerAvatar playerAvatar = mounting.Driver();
		if ((bool)playerAvatar && (bool)playerAvatar.tumble)
		{
			playerAvatar.tumble.OverrideEnemyHurt(0.1f);
		}
		if (!mounting.grabArea || mounting.grabArea.grabAreas == null)
		{
			return;
		}
		foreach (PhysGrabObjectGrabArea.GrabArea grabArea in mounting.grabArea.grabAreas)
		{
			if (grabArea == null)
			{
				continue;
			}
			foreach (PhysGrabber listOfGrabber in grabArea.listOfGrabbers)
			{
				if ((bool)listOfGrabber && (bool)listOfGrabber.playerAvatar && (bool)listOfGrabber.playerAvatar.tumble)
				{
					listOfGrabber.playerAvatar.tumble.OverrideEnemyHurt(0.1f);
				}
			}
		}
	}

	private void MountingRiderCollisionTick()
	{
		PlayerAvatar playerAvatar = (((bool)mounting && mounting.isActiveAndEnabled && !DeathActive && !RiderDismountState()) ? mounting.Driver() : null);
		PlayerTumble playerTumble = (((bool)playerAvatar && !playerAvatar.isDisabled && !playerAvatar.deadSet) ? playerAvatar.tumble : null);
		if (!enemy || !enemy.HasRigidbody)
		{
			playerTumble = null;
		}
		if (!playerTumble)
		{
			MountingRiderCollisionRestore();
			return;
		}
		if (playerTumble != riderCollisionTumble)
		{
			MountingRiderCollisionRestore();
		}
		if (!riderCollisionTumble)
		{
			MountingRiderCollisionPairsCache(playerTumble);
		}
		foreach (var riderCollisionPair in riderCollisionPairs)
		{
			if ((bool)riderCollisionPair.host && (bool)riderCollisionPair.rider && riderCollisionPair.host.enabled && riderCollisionPair.rider.enabled && riderCollisionPair.host.gameObject.activeInHierarchy && riderCollisionPair.rider.gameObject.activeInHierarchy && !Physics.GetIgnoreCollision(riderCollisionPair.host, riderCollisionPair.rider))
			{
				Physics.IgnoreCollision(riderCollisionPair.host, riderCollisionPair.rider, ignore: true);
			}
		}
	}

	private void MountingRiderCollisionPairsCache(PlayerTumble _tumble)
	{
		riderCollisionTumble = _tumble;
		if (lookUnderColliders == null)
		{
			lookUnderColliders = enemy.Rigidbody.GetComponentsInChildren<Collider>(includeInactive: true);
		}
		Collider[] array = lookUnderColliders;
		foreach (Collider collider in array)
		{
			if (!collider || collider.isTrigger || collider.attachedRigidbody != enemy.Rigidbody.rb)
			{
				continue;
			}
			Collider[] colliders = _tumble.colliders;
			foreach (Collider collider2 in colliders)
			{
				if ((bool)collider2 && !collider2.isTrigger && !(collider2.attachedRigidbody != _tumble.rb) && !Physics.GetIgnoreCollision(collider, collider2))
				{
					riderCollisionPairs.Add((collider, collider2));
				}
			}
		}
	}

	private void MountingRiderCollisionRestore()
	{
		foreach (var riderCollisionPair in riderCollisionPairs)
		{
			if ((bool)riderCollisionPair.host && (bool)riderCollisionPair.rider)
			{
				Physics.IgnoreCollision(riderCollisionPair.host, riderCollisionPair.rider, ignore: false);
			}
		}
		riderCollisionPairs.Clear();
		riderCollisionTumble = null;
	}

	private bool MountingRiderClaimed()
	{
		MountingFind();
		if ((bool)mounting)
		{
			return mounting.Driver();
		}
		return false;
	}

	private bool RiderPanicWaitState()
	{
		if (currentState != State.Spawn && !JumpStateActive())
		{
			return IdleBreakerIsRearing();
		}
		return true;
	}

	private bool RiderDismountState()
	{
		if (currentState != State.Stun && currentState != State.StunEnd && currentState != State.Death && currentState != State.Despawn)
		{
			return currentState == State.BackToNavmesh;
		}
		return true;
	}

	private bool RiderInvalid(PlayerAvatar _rider)
	{
		if ((bool)_rider && !_rider.isDisabled && !_rider.deadSet && (bool)_rider.physGrabber && (bool)_rider.tumble && (bool)_rider.tumble.rb)
		{
			return EnemyDirector.instance.debugNoVision.Contains(_rider.steamID);
		}
		return true;
	}

	private bool RiderDistanceEjection(PlayerAvatar _rider)
	{
		if (RiderInvalid(_rider))
		{
			return false;
		}
		if (mounting.seats == null || mounting.seats.Length == 0)
		{
			return false;
		}
		SemiMounting.MountSeat mountSeat = mounting.seats[0];
		if (!mountSeat.seatTransform || mountSeat.takeASeatTimer > 0f)
		{
			return false;
		}
		return Vector3.Distance(_rider.tumble.rb.position, mountSeat.seatTransform.position) > Mathf.Max(0.1f, mounting.ejectionDistance);
	}

	private bool RiderMountGripActive(PlayerAvatar _player)
	{
		MountingFind();
		if (!mounting || !mounting.MountingAllowed() || !mounting.grabArea || mounting.grabArea.grabAreas.Count == 0)
		{
			return false;
		}
		if (mounting.Driver() == _player)
		{
			return true;
		}
		PhysGrabObjectGrabArea.GrabArea grabArea = mounting.grabArea.grabAreas[0];
		foreach (PhysGrabber listOfGrabber in grabArea.listOfGrabbers)
		{
			if ((bool)listOfGrabber && listOfGrabber.playerAvatar == _player)
			{
				return true;
			}
		}
		Vector3 onGrabbedPosition = enemy.Rigidbody.onGrabbedPosition;
		foreach (Collider grabAreaCollider in grabArea.grabAreaColliders)
		{
			if ((bool)grabAreaCollider && grabAreaCollider.ClosestPoint(onGrabbedPosition) == onGrabbedPosition)
			{
				return true;
			}
		}
		return false;
	}

	private void RiderEjectKick()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || attackPauseTimer > 0f || riderEjectState != RiderEjectState.None)
		{
			return;
		}
		PlayerAvatar playerAvatar = (mounting ? mounting.Driver() : null);
		if (RiderInvalid(playerAvatar) || !enemy.HasRigidbody || !enemy.Rigidbody.rb)
		{
			RiderDismount(_eject: false);
			UpdateState(PursuitState());
			return;
		}
		if ((bool)snatcherVisuals)
		{
			snatcherVisuals.BackKickPoseReady();
		}
		riderEjectPlayer = playerAvatar;
		riderEjectState = RiderEjectState.Windup;
		riderEjectTimer = Mathf.Max(0.05f, backKickChargeTime) * Mathf.Clamp(riderEjectChargeRelease, 0f, 0.5f);
		riderEjectContactTime = Mathf.Max(Time.fixedDeltaTime * 2f, Mathf.Max(0.1f, backKickTime) * Mathf.Clamp(riderEjectKickContact, 0.3f, 0.8f));
		riderPanicEjectKickTimer = Mathf.Max(0.05f, backKickChargeTime) + Mathf.Max(0.1f, backKickTime) + 1f;
		playerAvatar.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
		playerAvatar.tumble.TumbleOverrideTime(riderPanicEjectKickTimer);
		SetPlayerTarget(playerAvatar);
		UpdateState(State.BackKickCharge);
	}

	private void RiderEjectTrajectoryPhysicsTick()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || riderEjectState == RiderEjectState.None)
		{
			return;
		}
		if (RiderInvalid(riderEjectPlayer) || !enemy.HasRigidbody || riderPanicEjectKickTimer <= 0f || (currentState != State.BackKickCharge && currentState != State.BackKick))
		{
			RiderEjectReset();
		}
		else
		{
			if (stateImpulse && riderEjectState == RiderEjectState.Windup)
			{
				return;
			}
			if (riderEjectState == RiderEjectState.Windup)
			{
				riderEjectTimer = Mathf.Max(0f, riderEjectTimer - Time.fixedDeltaTime);
				if (riderEjectTimer <= 0f && riderEjectPlayer.tumble.isTumbling && !riderEjectPlayer.tumble.rb.isKinematic)
				{
					RiderEjectLaunch();
				}
				return;
			}
			PlayerTumble tumble = riderEjectPlayer.tumble;
			Rigidbody rb = tumble.rb;
			if (!tumble.isTumbling || rb.isKinematic || !tumble.physGrabObject || !riderEjectCollider || !riderEjectCollider.enabled || !riderEjectHoof)
			{
				RiderEjectReset();
				return;
			}
			if (riderEjectState == RiderEjectState.Flight)
			{
				if (currentState == State.BackKickCharge && riderEjectTimer <= riderEjectContactTime)
				{
					UpdateState(State.BackKick);
				}
				if (riderEjectTimer <= 0f)
				{
					riderEjectState = RiderEjectState.Contact;
					riderEjectTimer = 0.15f;
				}
			}
			else if (riderEjectTimer <= 0f)
			{
				RiderEjectReset();
				return;
			}
			tumble.DisableCustomGravity(0.1f);
			tumble.OverrideDisableLookAtCamera(0.1f);
			tumble.physGrabObject.OverrideZeroGravity(0f);
			rb.useGravity = true;
			float time = ((riderEjectState == RiderEjectState.Contact) ? Time.fixedDeltaTime : riderEjectTimer);
			Vector3 velocity = RiderEjectVelocity(RiderEjectContactPosition() - rb.worldCenterOfMass, time, rb.linearDamping, Physics.gravity);
			RiderEjectVelocityApply(rb, velocity);
			riderEjectTimer = Mathf.Max(0f, riderEjectTimer - Time.fixedDeltaTime);
		}
	}

	private void RiderEjectLaunch()
	{
		PlayerTumble tumble = riderEjectPlayer.tumble;
		if (!snatcherVisuals || !tumble.physGrabObject)
		{
			RiderDismount(_eject: true);
			RiderEjectReset();
			return;
		}
		float num = float.PositiveInfinity;
		foreach (EnemySnatcherVisuals.GaitLeg gaitLeg in snatcherVisuals.gaitLegs)
		{
			if (gaitLeg != null && !gaitLeg.frontLeg && (bool)gaitLeg.hoofTransform)
			{
				float sqrMagnitude = (snatcherVisuals.BackKickHoofTarget(gaitLeg.hoofTransform) - tumble.rb.worldCenterOfMass).sqrMagnitude;
				if (!(sqrMagnitude >= num))
				{
					riderEjectHoof = gaitLeg.hoofTransform;
					num = sqrMagnitude;
				}
			}
		}
		Collider[] colliders = tumble.colliders;
		foreach (Collider collider in colliders)
		{
			if ((bool)collider && collider.enabled && !collider.isTrigger && !(collider.attachedRigidbody != tumble.rb) && (!riderEjectCollider || collider.bounds.size.sqrMagnitude > riderEjectCollider.bounds.size.sqrMagnitude))
			{
				riderEjectCollider = collider;
			}
		}
		if (!riderEjectHoof || !riderEjectCollider)
		{
			RiderDismount(_eject: true);
			RiderEjectReset();
			return;
		}
		riderEjectTimer = Mathf.Max(Time.fixedDeltaTime * 2f, Mathf.Max(0.05f, backKickChargeTime) * (1f - Mathf.Clamp(riderEjectChargeRelease, 0f, 0.5f)) + riderEjectContactTime);
		riderEjectTimer = Mathf.Ceil(riderEjectTimer / Time.fixedDeltaTime) * Time.fixedDeltaTime;
		RiderDismount(_eject: false);
		RiderRemountPunishSet(riderEjectPlayer);
		tumble.TumbleOverrideTime(riderEjectTimer + 0.5f);
		tumble.OverrideDisableLookAtCamera(riderEjectTimer + 0.2f);
		tumble.DisableCustomGravity(0.1f);
		tumble.physGrabObject.ResetMass();
		tumble.physGrabObject.OverrideZeroGravity(0f);
		tumble.rb.useGravity = true;
		tumble.rb.angularVelocity = Vector3.zero;
		riderEjectState = RiderEjectState.Flight;
		Vector3 velocity = RiderEjectVelocity(RiderEjectContactPosition() - tumble.rb.worldCenterOfMass, riderEjectTimer, tumble.rb.linearDamping, Physics.gravity);
		RiderEjectVelocityApply(tumble.rb, velocity);
		riderEjectTimer = Mathf.Max(0f, riderEjectTimer - Time.fixedDeltaTime);
	}

	private void RiderEjectVelocityApply(Rigidbody _rigidbody, Vector3 _velocity)
	{
		Vector3 vector = _rigidbody.GetAccumulatedForce(Time.fixedDeltaTime) * (Time.fixedDeltaTime / _rigidbody.mass);
		_rigidbody.AddForce(_velocity - _rigidbody.linearVelocity - vector, ForceMode.VelocityChange);
	}

	private Vector3 RiderEjectContactPosition()
	{
		Vector3 vector = snatcherVisuals.BackKickHoofTarget(riderEjectHoof);
		Rigidbody rb = enemy.Rigidbody.rb;
		Quaternion quaternion = Quaternion.Euler(Mathf.Clamp(backKickBodyAngle, 0f, 30f), rb.rotation.eulerAngles.y, 0f);
		vector = rb.position + quaternion * Quaternion.Inverse(rb.rotation) * (vector - rb.position);
		vector -= Vector3.up * backKickBodyHeight;
		if (riderEjectState == RiderEjectState.Contact)
		{
			vector = riderEjectHoof.TransformPoint(new Vector3(0f, -0.03f, 0.07f));
		}
		else if (currentState == State.BackKick)
		{
			float t = Mathf.Clamp01((riderEjectContactTime - riderEjectTimer) / Mathf.Max(Time.fixedDeltaTime, riderEjectContactTime * 0.5f));
			vector = Vector3.Lerp(vector, riderEjectHoof.TransformPoint(new Vector3(0f, -0.03f, 0.07f)), t);
		}
		return vector - (riderEjectCollider.bounds.center - riderEjectPlayer.tumble.rb.worldCenterOfMass);
	}

	private static Vector3 RiderEjectVelocity(Vector3 _offset, float _time, float _damping, Vector3 _gravity)
	{
		float fixedDeltaTime = Time.fixedDeltaTime;
		int num = Mathf.Max(1, Mathf.RoundToInt(_time / fixedDeltaTime));
		float num2 = Mathf.Clamp01(1f - Mathf.Max(0f, _damping) * fixedDeltaTime);
		float num3 = 1f;
		float num4 = 0f;
		Vector3 vector = Vector3.zero;
		Vector3 zero = Vector3.zero;
		for (int i = 0; i < num; i++)
		{
			num3 *= num2;
			num4 += num3 * fixedDeltaTime;
			vector = (vector + _gravity * fixedDeltaTime) * num2;
			zero += vector * fixedDeltaTime;
		}
		return (_offset - zero) / Mathf.Max(0.0001f, num4);
	}

	private void RiderEjectReset()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (riderEjectState == RiderEjectState.Windup)
			{
				RiderDismount(_eject: false);
			}
			if ((bool)riderEjectPlayer && (bool)riderEjectPlayer.tumble)
			{
				riderEjectPlayer.tumble.DisableCustomGravity(0f);
			}
		}
		riderEjectState = RiderEjectState.None;
		riderEjectPlayer = null;
		riderEjectHoof = null;
		riderEjectCollider = null;
		riderEjectTimer = 0f;
		riderEjectContactTime = 0f;
	}

	private void RiderEjectPhysicsTick()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && !(riderPanicEjectBodyImpulse <= 0f))
		{
			float num = riderPanicEjectBodyImpulse;
			riderPanicEjectBodyImpulse = 0f;
			if (enemy.HasRigidbody && (bool)enemy.Rigidbody.rb && !enemy.Rigidbody.rb.isKinematic && !enemy.IsStunned() && !(enemy.TeleportedTimer > 0f) && !RiderDismountState())
			{
				enemy.Rigidbody.DisableFollowPosition(0.2f, 10f);
				Vector3 vector = Vector3.ProjectOnPlane(enemy.Rigidbody.rb.linearVelocity, Vector3.up);
				enemy.Rigidbody.rb.AddForce(Vector3.up * num - vector, ForceMode.VelocityChange);
			}
		}
	}

	private void RiderDismount(bool _eject)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		MountingFind();
		if (!mounting)
		{
			return;
		}
		PlayerAvatar playerAvatar = mounting.Driver();
		if (!playerAvatar)
		{
			return;
		}
		if ((bool)playerAvatar.physGrabber && (bool)mounting.physGrabObject && (bool)mounting.physGrabObject.photonView)
		{
			playerAvatar.physGrabber.OverrideGrabRelease(mounting.physGrabObject.photonView.ViewID);
		}
		mounting.DismountSeat(0);
		MountingRiderCollisionRestore();
		if (!_eject)
		{
			return;
		}
		RiderRemountPunishSet(playerAvatar);
		if ((bool)playerAvatar.tumble && (bool)playerAvatar.tumble.rb)
		{
			playerAvatar.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
			playerAvatar.tumble.TumbleOverrideTime(0.75f);
			Vector3 vector = Vector3.ProjectOnPlane(-enemy.Rigidbody.transform.forward, Vector3.up).normalized;
			if (vector.sqrMagnitude < 0.01f)
			{
				vector = -base.transform.forward;
			}
			float num = Mathf.Clamp(riderPanicEjectSpreadAngle, 0f, 45f);
			Vector3 vector2 = Quaternion.AngleAxis(UnityEngine.Random.Range(0f - num, num), Vector3.up) * vector * Mathf.Max(0f, riderPanicEjectOutwardForce) + Vector3.up * Mathf.Max(0f, riderPanicEjectUpForce);
			if (riderPanicEjectImpactHurtTime > 0f && riderPanicEjectImpactDamage > 0)
			{
				playerAvatar.tumble.ImpactHurtSet(riderPanicEjectImpactHurtTime, riderPanicEjectImpactDamage);
			}
			if ((bool)playerAvatar.tumble.physGrabObject)
			{
				playerAvatar.tumble.physGrabObject.ResetMass();
			}
			playerAvatar.tumble.TumbleForce(vector2 - playerAvatar.tumble.rb.linearVelocity * playerAvatar.tumble.rb.mass);
			playerAvatar.tumble.TumbleTorque(UnityEngine.Random.onUnitSphere * Mathf.Max(0f, riderPanicEjectTorque));
			riderPanicEjectBodyImpulse = Mathf.Max(0f, riderPanicEjectBodyUpSpeed);
		}
	}

	private void RiderRemountPunishSet(PlayerAvatar _player)
	{
		if ((bool)_player)
		{
			riderRemountPunishCooldowns[_player] = Time.time + Mathf.Max(0.1f, riderRemountPunishTime);
		}
	}

	private bool RiderRemountPunishActive(PlayerAvatar _player)
	{
		if (!_player)
		{
			return false;
		}
		if (!riderRemountPunishCooldowns.TryGetValue(_player, out var value))
		{
			return false;
		}
		if (value > Time.time)
		{
			return true;
		}
		riderRemountPunishCooldowns.Remove(_player);
		return false;
	}

	private void RiderRemountPunishTick()
	{
		if (riderRemountPunishCooldowns.Count == 0)
		{
			return;
		}
		riderRemountPunishCooldownRemove.Clear();
		foreach (KeyValuePair<PlayerAvatar, float> riderRemountPunishCooldown in riderRemountPunishCooldowns)
		{
			if (!riderRemountPunishCooldown.Key || riderRemountPunishCooldown.Value <= Time.time)
			{
				riderRemountPunishCooldownRemove.Add(riderRemountPunishCooldown.Key);
			}
		}
		foreach (PlayerAvatar item in riderRemountPunishCooldownRemove)
		{
			riderRemountPunishCooldowns.Remove(item);
		}
	}

	private void RiderRemountPunishGrab(PlayerAvatar _rider)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && !RiderInvalid(_rider))
		{
			RiderDismount(_eject: false);
			playerAttackCooldowns.Remove(_rider);
			if (!SetStateTongueAttackTellPlayer(_rider, State.Grab, UnityEngine.Random.Range(0, 3)))
			{
				SetPlayerTarget(_rider);
				UpdateState(PursuitState());
			}
		}
	}

	private void RiderPanicDestinationPick()
	{
		riderPanicDestinationRetryTimer = 0.1f;
		if (!enemy.HasNavMeshAgent || !enemy.HasRigidbody)
		{
			return;
		}
		NavMeshAgent agent = enemy.NavMeshAgent.Agent;
		float minInclusive = Mathf.Max(0.1f, Mathf.Min(riderPanicDestinationDistanceMin, riderPanicDestinationDistanceMax));
		float maxInclusive = Mathf.Max(minInclusive, Mathf.Max(riderPanicDestinationDistanceMin, riderPanicDestinationDistanceMax));
		float minInclusive2 = Mathf.Max(0.05f, Mathf.Min(riderPanicDestinationTimeMin, riderPanicDestinationTimeMax));
		float maxInclusive2 = Mathf.Max(minInclusive2, Mathf.Max(riderPanicDestinationTimeMin, riderPanicDestinationTimeMax));
		riderPanicDestinationTimer = UnityEngine.Random.Range(minInclusive2, maxInclusive2);
		agentDestination = enemy.Rigidbody.transform.position;
		if (!agent || !agent.enabled || !agent.isOnNavMesh)
		{
			return;
		}
		for (int i = 0; i < 12; i++)
		{
			Vector2 vector = UnityEngine.Random.insideUnitCircle;
			if (vector.sqrMagnitude < 0.01f)
			{
				vector = Vector2.up;
			}
			vector.Normalize();
			float num = UnityEngine.Random.Range(minInclusive, maxInclusive);
			if (NavMesh.SamplePosition(enemy.Rigidbody.transform.position + new Vector3(vector.x, 0f, vector.y) * num, out var hit, 3f, -1) && enemy.NavMeshAgent.CalculatePath(hit.position).status == NavMeshPathStatus.PathComplete)
			{
				agentDestination = hit.position;
				enemy.Rigidbody.StuckReset();
				return;
			}
		}
		riderPanicDestinationTimer = 0.1f;
	}

	private void FrustratedDestinationPick()
	{
		frustratedDestinationRetryTimer = 0.1f;
		if (!enemy.HasNavMeshAgent || !enemy.HasRigidbody)
		{
			return;
		}
		NavMeshAgent agent = enemy.NavMeshAgent.Agent;
		float minInclusive = Mathf.Max(0.1f, Mathf.Min(frustratedDestinationDistanceMin, frustratedDestinationDistanceMax));
		float maxInclusive = Mathf.Max(minInclusive, Mathf.Max(frustratedDestinationDistanceMin, frustratedDestinationDistanceMax));
		float minInclusive2 = Mathf.Max(0.05f, Mathf.Min(frustratedDestinationTimeMin, frustratedDestinationTimeMax));
		float maxInclusive2 = Mathf.Max(minInclusive2, Mathf.Max(frustratedDestinationTimeMin, frustratedDestinationTimeMax));
		Vector3 vector = (PlayerTargetLost() ? NavigationPosition() : ((!(chaseVisionMemoryTimer > 0f)) ? chaseLastSeenPosition : PlayerPosition(playerTarget)));
		frustratedDestinationTimer = UnityEngine.Random.Range(minInclusive2, maxInclusive2);
		agentDestination = enemy.Rigidbody.transform.position;
		if (!agent || !agent.enabled || !agent.isOnNavMesh)
		{
			return;
		}
		for (int i = 0; i < 12; i++)
		{
			Vector2 vector2 = UnityEngine.Random.insideUnitCircle;
			if (vector2.sqrMagnitude < 0.01f)
			{
				vector2 = Vector2.up;
			}
			vector2.Normalize();
			float num = UnityEngine.Random.Range(minInclusive, maxInclusive);
			if (NavMesh.SamplePosition(vector + new Vector3(vector2.x, 0f, vector2.y) * num, out var hit, 3f, -1) && enemy.NavMeshAgent.CalculatePath(hit.position).status == NavMeshPathStatus.PathComplete)
			{
				agentDestination = hit.position;
				enemy.Rigidbody.StuckReset();
				return;
			}
		}
		frustratedDestinationTimer = 0.1f;
	}

	private void EnemySystemStateTriggers()
	{
		if (enemy.IsStunned() && currentState != State.Stun && currentState != State.Death && currentState != State.Despawn)
		{
			UpdateState(State.Stun);
		}
		if (enemy.CurrentState == EnemyState.Despawn && currentState != State.Despawn && currentState != State.Stun && currentState != State.Death)
		{
			UpdateState(State.Despawn);
		}
	}

	private void StuckRecoveryTick()
	{
		if (CeilingActive)
		{
			StuckRecoveryReset();
		}
		else if (BackKickActive || FrontPunchActive)
		{
			StuckRecoveryReset();
		}
		else
		{
			if (!SemiFunc.IsMasterClientOrSingleplayer() || !enemy.HasRigidbody)
			{
				return;
			}
			if (navmeshRecoveryRequestTimer > 0f)
			{
				navmeshRecoveryRequestTimer -= Time.deltaTime;
			}
			if (recoveryJumpTargetTimer > 0f)
			{
				recoveryJumpTargetTimer -= Time.deltaTime;
			}
			stuckCheckTimer += Time.deltaTime;
			if (stuckCheckTimer < 0.2f)
			{
				return;
			}
			float num = stuckCheckTimer;
			stuckCheckTimer = 0f;
			if (currentState == State.Spawn || currentState == State.Death || currentState == State.Despawn)
			{
				stuckJumpTimer = 0f;
				return;
			}
			if (LookUnderNavigationActive())
			{
				StuckRecoveryReset();
				return;
			}
			if (stuckTimer < 0f)
			{
				StuckRecoveryReset();
			}
			if (enemy.IsStunned() || enemy.Rigidbody.grabbed || enemy.TeleportedTimer > 0f)
			{
				stuckJumpTimer = 0f;
				return;
			}
			Vector3 position = enemy.Rigidbody.transform.position;
			Vector3 vector = position - stuckPosition;
			vector.y = 0f;
			if (!JumpStateActive() && vector.magnitude >= Mathf.Max(0.5f, stuckProgressDistance) && enemy.HasGrounded && enemy.Grounded.grounded && (chaseDirectMoveTimer > 0f || NavmeshRecoveryPoint(position, 0.5f, out var _)))
			{
				stuckProgressTimer += num;
				stuckJumpTimer = 0f;
				if (stuckProgressTimer >= 0.5f)
				{
					StuckRecoveryReset();
				}
				return;
			}
			stuckProgressTimer = 0f;
			bool flag = chaseDirectMoveTimer > 0f || (enemy.HasNavMeshAgent && enemy.NavMeshAgent.HasPath() && Vector3.Distance(position, enemy.NavMeshAgent.GetDestination()) > 0.75f);
			if (!JumpStartStateAllowed() || (!flag && currentState != State.BackToNavmesh))
			{
				stuckJumpTimer = 0f;
			}
			else
			{
				stuckJumpTimer += num;
			}
			if (!JumpStateActive() && currentState != State.BackToNavmesh && !flag)
			{
				if (stuckTimer < Mathf.Max(0.5f, stuckRecoveryTime))
				{
					StuckRecoveryReset();
				}
				if (currentState != State.Idle || stuckTimer <= 0f)
				{
					return;
				}
			}
			stuckTimer += num;
			if (stuckTimer >= Mathf.Max(stuckRecoveryTime + 1f, stuckDespawnTime))
			{
				StuckDespawn();
			}
			else if (!(stuckTimer < Mathf.Max(0.5f, stuckRecoveryTime)) && !JumpStateActive() && currentState != State.BackToNavmesh)
			{
				OverrideNavmeshRecovery();
			}
		}
	}

	private void StuckRecoveryReset()
	{
		stuckTimer = 0f;
		stuckJumpTimer = 0f;
		stuckProgressTimer = 0f;
		stuckPosition = (enemy.HasRigidbody ? enemy.Rigidbody.transform.position : base.transform.position);
		recoveryAttemptCount = 0;
		navmeshRecoveryRequestTimer = 0f;
		navmeshRecoveryLostTimer = 0f;
	}

	private void StuckDespawn()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (enemy.HasVision)
			{
				enemy.Vision.DisableVision(0.25f);
			}
			enemy.CurrentState = EnemyState.Despawn;
			UpdateState(State.Despawn);
		}
	}

	private void OverrideNavmeshRecovery()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			navmeshRecoveryRequestTimer = 0.5f;
		}
	}

	private bool NavmeshRecoveryDestinationPick()
	{
		if (navmeshRecoveryCheckTimer > 0f)
		{
			navmeshRecoveryCheckTimer -= Time.deltaTime;
			return false;
		}
		navmeshRecoveryCheckTimer = Mathf.Max(0.1f, navmeshRecoveryCheckInterval);
		Vector3 position = enemy.Rigidbody.transform.position;
		Vector3 vector = ((backToNavmeshPositionTimer > 0f) ? (backToNavmeshPosition - position) : (-base.transform.forward));
		vector.y = 0f;
		if (vector.sqrMagnitude < 0.01f)
		{
			vector = -base.transform.forward;
		}
		vector.Normalize();
		float num = Mathf.Max(1f, recoveryJumpDistance);
		for (int i = 0; i < 16; i++)
		{
			float y = (float)(i % 8 + recoveryAttemptCount * 3) * 45f;
			float num2 = num * ((i < 8) ? 0.6f : 1f);
			Vector3 vector2 = position + Quaternion.Euler(0f, y, 0f) * vector * num2;
			if (i == 0 && recoveryAttemptCount == 0 && backToNavmeshPositionTimer > 0f)
			{
				vector2 = backToNavmeshPosition;
			}
			if (!Physics.Raycast(vector2 + Vector3.up * 0.5f, Vector3.down, out var hitInfo, 5f, groundMask, QueryTriggerInteraction.Ignore) || !NavmeshRecoveryPoint(hitInfo.point, 0.5f, out var _point))
			{
				continue;
			}
			Vector3 vector3 = _point - position;
			vector3.y = 0f;
			if (!(vector3.magnitude < Mathf.Max(0.5f, stuckProgressDistance)) && !(vector3.magnitude > num + 0.5f) && NavmeshRecoveryPointNew(_point, position))
			{
				NavMeshAgent agent = enemy.NavMeshAgent.Agent;
				if ((NavmeshRecoveryPoint(position, 0.5f, out var _) && (bool)agent && agent.enabled && agent.isOnNavMesh && !agent.Raycast(_point, out var _)) || RecoveryJumpPathClear(_point))
				{
					recoveryJumpPosition = _point;
					recoveryAttemptPositions[recoveryAttemptCount % recoveryAttemptPositions.Length] = _point;
					recoveryAttemptCount++;
					return true;
				}
			}
		}
		return false;
	}

	private bool NavmeshRecoveryPointNew(Vector3 _point, Vector3 _position)
	{
		for (int i = 0; i < Mathf.Min(recoveryAttemptCount, recoveryAttemptPositions.Length); i++)
		{
			Vector3 vector = _point - recoveryAttemptPositions[i];
			vector.y = 0f;
			if (vector.sqrMagnitude < 1f)
			{
				return false;
			}
		}
		if (recoveryAttemptCount <= 0)
		{
			return true;
		}
		Vector3 vector2 = recoveryAttemptPositions[(recoveryAttemptCount - 1) % recoveryAttemptPositions.Length] - _position;
		Vector3 to = _point - _position;
		vector2.y = 0f;
		to.y = 0f;
		return Vector3.Angle(vector2, to) >= 45f;
	}

	private bool RecoveryJumpPathClear(Vector3 _point)
	{
		if (!enemy.HasJump)
		{
			return false;
		}
		Vector3 _force;
		return RecoveryJumpPathClear(_point, enemy.Jump.stuckJumpForceUp, enemy.Jump.stuckJumpForceSide, out _force);
	}

	private bool RecoveryJumpPathClear(Vector3 _point, float _up, float _side, out Vector3 _force)
	{
		_force = Vector3.zero;
		if (!enemy.HasRigidbody || !enemy.Rigidbody.physGrabObject || !enemy.HasNavMeshAgent)
		{
			return false;
		}
		if (!NavmeshRecoveryPoint(_point, 0.5f, out var _point2))
		{
			return false;
		}
		Rigidbody rb = enemy.Rigidbody.rb;
		Vector3 position = rb.position;
		float num = (rb.useGravity ? (0f - Physics.gravity.y) : 0f);
		if (rb.useGravity && enemy.Rigidbody.gravity && enemy.Rigidbody.disableNoGravityTimer <= 0f && enemy.Rigidbody.deactivateCustomGravityTimer <= 0f)
		{
			num += Mathf.Max(0f, enemy.Rigidbody.customGravity) / rb.mass;
		}
		if (!RecoveryJumpForce(_point2 - position, rb.linearVelocity, rb.mass, num, _up, _side, out _force, out var _flightTime))
		{
			return false;
		}
		if (_flightTime > Mathf.Max(0.1f, jumpAirTimeout))
		{
			return false;
		}
		Vector3 centerPoint = enemy.Rigidbody.physGrabObject.centerPoint;
		Vector3 vector = rb.linearVelocity + _force / rb.mass;
		Vector3 start = centerPoint;
		for (int i = 1; i <= 8; i++)
		{
			float num2 = _flightTime * (float)i / 8f;
			Vector3 vector2 = centerPoint + vector * num2 - Vector3.up * (num * num2 * num2 * 0.5f);
			if (!RecoveryJumpSegmentClear(start, vector2))
			{
				return false;
			}
			start = vector2;
		}
		return true;
	}

	private static bool RecoveryJumpForce(Vector3 _offset, Vector3 _velocity, float _mass, float _gravity, float _up, float _side, out Vector3 _force, out float _flightTime)
	{
		_force = Vector3.zero;
		_flightTime = 0f;
		if (_mass <= 0f || _gravity <= 0f || _up <= 0f || _side <= 0f)
		{
			return false;
		}
		float y = _offset.y;
		_offset.y = 0f;
		if (_offset.sqrMagnitude < 0.25f || y > 0.75f || y < -4f)
		{
			return false;
		}
		float num = _velocity.y + _up / _mass;
		float num2 = num * num - 2f * _gravity * y;
		if (num2 < 0f)
		{
			return false;
		}
		_flightTime = (num + Mathf.Sqrt(num2)) / _gravity;
		if (_flightTime <= 0.1f)
		{
			return false;
		}
		_velocity.y = 0f;
		_force = (_offset / _flightTime - _velocity) * _mass;
		if (_force.magnitude > _side)
		{
			return false;
		}
		_force.y = _up;
		return true;
	}

	private bool RecoveryJumpSegmentClear(Vector3 _start, Vector3 _end)
	{
		Vector3 vector = _end - _start;
		int num = Physics.SphereCastNonAlloc(_start, Mathf.Max(0.1f, recoveryJumpClearance), vector.normalized, recoveryJumpHits, vector.magnitude, SemiFunc.LayerMaskGetVisionObstruct(), QueryTriggerInteraction.Ignore);
		if (num >= recoveryJumpHits.Length)
		{
			return false;
		}
		for (int i = 0; i < num; i++)
		{
			Collider collider = recoveryJumpHits[i].collider;
			if ((bool)collider && !collider.transform.IsChildOf(enemy.EnemyParent.transform))
			{
				return false;
			}
		}
		return true;
	}

	private void JumpLandingFinish()
	{
		if (ceilingState == CeilingState.Fall)
		{
			CeilingStateSet(CeilingState.Ground);
			StuckRecoveryReset();
			UpdateState(PlayerTargetLost() ? JumpReturnStateGet() : PursuitState());
			return;
		}
		Vector3 vector = enemy.Rigidbody.transform.position - jumpStartPosition;
		vector.y = 0f;
		if (jumpReturnState == State.BackToNavmesh || (jumpReturnState != State.Spawn && vector.magnitude < Mathf.Max(0.5f, stuckProgressDistance)) || !NavmeshRecoveryPoint(enemy.Rigidbody.transform.position, 0.5f, out var _))
		{
			stuckTimer = Mathf.Max(stuckTimer, Mathf.Max(0.5f, stuckRecoveryTime));
			UpdateState(State.BackToNavmesh);
		}
		else
		{
			StuckRecoveryReset();
			UpdateState(State.Idle);
		}
	}

	private void NavmeshRecoveryLogic()
	{
		if (CeilingActive)
		{
			return;
		}
		if (BackKickActive || FrontPunchActive)
		{
			navmeshRecoveryLostTimer = 0f;
			return;
		}
		if (backToNavmeshPositionTimer > 0f)
		{
			backToNavmeshPositionTimer -= Time.deltaTime;
		}
		if (LookUnderNavigationActive())
		{
			navmeshRecoveryLostTimer = 0f;
		}
		else
		{
			if (currentState == State.BackToNavmesh || !enemy.HasNavMeshAgent || !enemy.HasRigidbody)
			{
				return;
			}
			if (currentState == State.Spawn || currentState == State.Stun || currentState == State.StunEnd || currentState == State.Death || currentState == State.Despawn || currentState == State.TongueRelease || currentState == State.DisarmPlayerItemRelease || currentState == State.GrabPhysObjectRelease || currentState == State.ThrowPhysObject || JumpStateActive() || IdleBreakerIsRearing() || enemy.Rigidbody.grabbed || enemy.TeleportedTimer > 0f)
			{
				navmeshRecoveryLostTimer = 0f;
				return;
			}
			if (navmeshRecoveryRequestTimer > 0f)
			{
				navmeshRecoveryRequestTimer = 0f;
				stuckTimer = Mathf.Max(stuckTimer, Mathf.Max(0.5f, stuckRecoveryTime));
				UpdateState(State.BackToNavmesh);
				return;
			}
			if (chaseDirectMoveTimer > 0f)
			{
				navmeshRecoveryLostTimer = 0f;
				return;
			}
			if (navmeshRecoveryCheckTimer > 0f)
			{
				navmeshRecoveryCheckTimer -= Time.deltaTime;
				return;
			}
			float num = (navmeshRecoveryCheckTimer = Mathf.Max(0.05f, navmeshRecoveryCheckInterval));
			if ((bool)enemyPitCheck)
			{
				enemyPitCheck.CheckPit();
			}
			Vector3 position = enemy.Rigidbody.transform.position;
			bool num2 = NavmeshRecoveryPoint(position, 0.75f, out var _point);
			bool flag = (bool)enemyPitCheck && enemyPitCheck.isOverPit;
			NavMeshAgent agent = enemy.NavMeshAgent.Agent;
			bool flag2 = (bool)agent && agent.enabled && agent.isOnNavMesh;
			if (num2 && !flag)
			{
				backToNavmeshPosition = _point;
				backToNavmeshPositionTimer = Mathf.Max(4f, backToNavmeshTime + 1f);
				if (flag2)
				{
					navmeshRecoveryLostTimer = 0f;
					return;
				}
			}
			navmeshRecoveryLostTimer += num;
			if (!(navmeshRecoveryLostTimer < Mathf.Max(0.05f, navmeshRecoveryLostTime)))
			{
				if (backToNavmeshPositionTimer <= 0f && NavmeshRecoveryPoint(position, 8f, out _point))
				{
					backToNavmeshPosition = _point;
					backToNavmeshPositionTimer = Mathf.Max(4f, backToNavmeshTime + 1f);
				}
				stuckTimer = Mathf.Max(stuckTimer, Mathf.Max(0.5f, stuckRecoveryTime));
				UpdateState(State.BackToNavmesh);
			}
		}
	}

	private bool NavmeshRecoveryPoint(Vector3 _position, float _range, out Vector3 _point)
	{
		_point = Vector3.zero;
		int areaMask = ((enemy.HasNavMeshAgent && (bool)enemy.NavMeshAgent.Agent) ? enemy.NavMeshAgent.Agent.areaMask : (-1));
		if (!NavMesh.SamplePosition(_position, out var hit, _range, areaMask))
		{
			return false;
		}
		Vector3 origin = hit.position + Vector3.up * 0.25f;
		if (!Physics.Raycast(origin, Vector3.down, out var _, 5.25f, groundMask, QueryTriggerInteraction.Ignore))
		{
			return false;
		}
		if (Physics.Raycast(origin, Vector3.down, out var hitInfo2, 5.25f, triggersMask, QueryTriggerInteraction.Collide))
		{
			HurtCollider componentInParent = hitInfo2.collider.GetComponentInParent<HurtCollider>();
			if ((bool)componentInParent && componentInParent.deathPit)
			{
				return false;
			}
		}
		_point = hit.position;
		return true;
	}

	private void JumpAutomaticDisable()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)enemy && enemy.HasJump)
		{
			enemy.Jump.StuckDisable(0.2f);
			enemy.Jump.SnatcherGapDisable(0.2f);
			enemy.Jump.SurfaceJumpDisable(0.2f);
		}
	}

	private void GapJumpTick()
	{
		if (jumpProbeTimer > 0f)
		{
			jumpProbeTimer -= Time.deltaTime;
			return;
		}
		jumpProbeTimer = 0.2f;
		if (!enemy.HasJump || !enemy.Jump.gapJump || !JumpStartStateAllowed() || currentState == State.BackToNavmesh || JumpStateActive() || !enemy.HasGrounded || !enemy.Grounded.grounded || !enemy.HasRigidbody || !enemy.HasNavMeshAgent || enemy.Rigidbody.touchingCartTimer > 0f || !enemy.NavMeshAgent.HasPath() || enemy.NavMeshAgent.IsStopped() || enemy.Jump.jumpCooldown > 0f || enemy.Rigidbody.grabbed || enemy.IsStunned() || enemy.TeleportedTimer > 0f)
		{
			return;
		}
		Vector3 velocity = enemy.Rigidbody.velocity;
		velocity.y = 0f;
		if (velocity.sqrMagnitude < 0.0025f)
		{
			return;
		}
		velocity.Normalize();
		Vector3 origin = enemy.Rigidbody.physGrabObject.centerPoint + velocity * 0.5f;
		bool flag = false;
		for (int i = 0; i < 8; i++)
		{
			if (Physics.Raycast(origin, Vector3.down, out var hitInfo, 2f, groundMask, QueryTriggerInteraction.Ignore))
			{
				if ((bool)hitInfo.collider.GetComponentInParent<PhysGrabCart>())
				{
					break;
				}
				if (flag)
				{
					Vector3 point = hitInfo.point + velocity * 0.25f;
					JumpStart(point, enemy.Jump.gapJumpForceUp, enemy.Jump.gapJumpForceForward, enemy.Jump.gapJumpDelay);
					break;
				}
			}
			else if (i < 2)
			{
				flag = true;
			}
			origin += velocity * 0.5f;
		}
	}

	private void JumpStart(Vector3 _point, float _up, float _side, float _chargeTime)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && enemy.HasJump && enemy.HasRigidbody && JumpStartStateAllowed() && !JumpStateActive() && enemy.HasGrounded && enemy.Grounded.grounded && !(enemy.Jump.jumpCooldown > 0f) && !enemy.Rigidbody.grabbed && !enemy.IsStunned() && !(enemy.TeleportedTimer > 0f))
		{
			if (!RecoveryJumpPathClear(_point, _up, _side, out var _))
			{
				OverrideNavmeshRecovery();
				return;
			}
			jumpReturnState = currentState;
			stuckJumpTimer = 0f;
			jumpStartPosition = enemy.Rigidbody.transform.position;
			jumpLaunchUp = _up;
			jumpLaunchSide = _side;
			JumpAutomaticDisable();
			enemy.Jump.SnatcherPendingJumpReset();
			enemy.Jump.JumpingDelaySet(_jumpingDelay: true, EnemyJump.Type.Stuck);
			SetStateJumpCharge(_point, Mathf.Max(0.1f, _chargeTime));
		}
	}

	private void JumpLaunchPhysicsTick()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && enemy.HasJump && enemy.HasRigidbody && currentState == State.JumpCharge && !stateImpulse && !(stateTimer < stateTimerMax) && !enemy.Rigidbody.grabbed && !enemy.IsStunned() && !(enemy.TeleportedTimer > 0f))
		{
			if (ceilingState == CeilingState.Charge)
			{
				CeilingJumpLaunch();
				return;
			}
			if (!RecoveryJumpPathClear(jumpTargetPosition, jumpLaunchUp, jumpLaunchSide, out var _force))
			{
				enemy.Jump.SnatcherLandingComplete();
				stuckTimer = Mathf.Max(stuckTimer, Mathf.Max(0.5f, stuckRecoveryTime));
				UpdateState(State.BackToNavmesh);
				return;
			}
			enemy.Jump.SnatcherPendingJumpReset();
			enemy.Jump.LandDelaySet(_landDelay: false);
			enemy.Rigidbody.JumpImpulse();
			enemy.Rigidbody.rb.AddForce(_force, ForceMode.Impulse);
			JumpVoicePlay(_landing: false);
			enemy.Rigidbody.DisableFollowPosition(0.2f, 10f);
			enemy.Jump.JumpingSet(_jumping: true, EnemyJump.Type.Stuck);
			enemy.Grounded.GroundedDisable(0.1f);
			UpdateState(State.Jump);
		}
	}

	private void JumpStateLogic()
	{
		if (!enemy.HasJump || ceilingState == CeilingState.Rise)
		{
			return;
		}
		if (JumpStateActive() && enemy.HasRigidbody && (enemy.Rigidbody.grabbed || enemy.TeleportedTimer > 0f))
		{
			UpdateState(State.Idle);
			return;
		}
		if (!JumpStateActive() || stateImpulse)
		{
			return;
		}
		if (currentState == State.JumpCharge)
		{
			if (enemy.Jump.jumping)
			{
				UpdateState(State.Jump);
			}
			else if (!enemy.Jump.jumpingDelay)
			{
				UpdateState(JumpReturnStateGet());
			}
			return;
		}
		if (currentState == State.Jump)
		{
			bool flag = enemy.HasGrounded && (bool)enemy.Grounded && enemy.Grounded.grounded;
			if (enemy.Jump.landDelay || (!enemy.Jump.jumping & flag))
			{
				JumpLandingBegin();
			}
			else if (stateTimer >= stateTimerMax)
			{
				stuckTimer = Mathf.Max(stuckTimer, Mathf.Max(0.5f, stuckRecoveryTime));
				UpdateState(State.BackToNavmesh);
			}
			return;
		}
		if (currentState != State.JumpLand)
		{
			return;
		}
		if (jumpLandSupportLossTimer >= Mathf.Max(0.04f, jumpLandSupportLossTime))
		{
			JumpLandingRearm();
			return;
		}
		if (stateTimer >= stateTimerMax)
		{
			bool num;
			if (!suspension)
			{
				if (!enemy.HasGrounded || !enemy.Grounded)
				{
					goto IL_01de;
				}
				num = enemy.Grounded.grounded;
			}
			else
			{
				num = suspension.JumpLandingSupport();
			}
			if (num)
			{
				if ((bool)snatcherVisuals)
				{
					snatcherVisuals.JumpLandingMaximumRelease();
				}
				enemy.Jump.SnatcherLandingComplete();
				JumpLandingFinish();
				return;
			}
			goto IL_01de;
		}
		if (JumpLandingMotionComplete())
		{
			enemy.Jump.SnatcherLandingComplete();
			JumpLandingFinish();
		}
		return;
		IL_01de:
		JumpLandingRearm();
	}

	private bool JumpStateActive()
	{
		if (currentState != State.JumpCharge && currentState != State.Jump)
		{
			return currentState == State.JumpLand;
		}
		return true;
	}

	private bool JumpStartStateAllowed()
	{
		if (CeilingActive)
		{
			return false;
		}
		if (currentState != State.Idle && currentState != State.Roam && currentState != State.Investigate && currentState != State.Chase && currentState != State.Search && currentState != State.Leave)
		{
			return currentState == State.BackToNavmesh;
		}
		return true;
	}

	private State JumpReturnStateGet()
	{
		if (jumpReturnState == State.BackToNavmesh)
		{
			return State.BackToNavmesh;
		}
		if (jumpReturnState == State.Idle || jumpReturnState == State.Roam || jumpReturnState == State.Investigate || jumpReturnState == State.Chase || jumpReturnState == State.Search || jumpReturnState == State.Leave)
		{
			return jumpReturnState;
		}
		return PursuitState();
	}

	private void JumpLandingBegin()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || currentState == State.JumpLand || (CeilingAirborne && (!CeilingLandingAllowed || !suspension || !suspension.JumpLandingSupport())))
		{
			return;
		}
		if (ceilingState == CeilingState.Fall)
		{
			if (!enemy.IsStunned() && !enemy.Rigidbody.grabbed && !(enemy.TeleportedTimer > 0f) && !(enemy.FreezeTimer > 0f) && !enemy.Rigidbody.frozen && !enemy.Rigidbody.rb.isKinematic)
			{
				if (TongueStateActive(currentState))
				{
					UpdateState(State.Jump);
				}
				else
				{
					UpdateState(State.JumpLand);
				}
			}
			return;
		}
		if (enemy.HasJump)
		{
			enemy.Jump.SnatcherLandingConsume();
		}
		if (currentState == State.Jump)
		{
			JumpVoicePlay(_landing: true);
		}
		UpdateState(State.JumpLand);
	}

	private void JumpLandingRearm()
	{
		jumpLandSupportLossTimer = 0f;
		jumpLandRearmTimer = 0.1f;
		if (enemy.HasJump)
		{
			enemy.Jump.SnatcherLandingRearm();
		}
		if (!suspension && enemy.HasRigidbody)
		{
			suspension = enemy.Rigidbody.GetComponent<EnemySnatcherSuspension>();
		}
		if ((bool)suspension)
		{
			suspension.JumpBodyHeightReset();
		}
		UpdateState(State.Jump);
	}

	private void JumpMovementOverride()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (enemy.HasNavMeshAgent)
			{
				enemy.NavMeshAgent.Stop(0.1f);
			}
			if (enemy.HasRigidbody)
			{
				enemy.Rigidbody.OverrideFollowPosition(0.1f, 0f);
				enemy.Rigidbody.OverrideFollowRotation(0.1f, Mathf.Max(0.1f, jumpRigidbodyTurnSpeed));
			}
		}
	}

	private void JumpLandingHurt()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || attackPauseTimer > 0f || jumpLandHurtCooldownTimer > 0f || !enemy || !enemy.CenterTransform || !CeilingLandingAllowed)
		{
			return;
		}
		Vector3 origin = enemy.CenterTransform.position + Vector3.up * 0.5f;
		Transform parent = SnatcherRoot();
		float num = float.PositiveInfinity;
		RaycastHit raycastHit = default;
		RaycastHit[] array = Physics.RaycastAll(origin, Vector3.down, 5f, groundMask, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < array.Length; i++)
		{
			RaycastHit raycastHit2 = array[i];
			if ((bool)raycastHit2.collider && !raycastHit2.collider.transform.IsChildOf(parent) && !(raycastHit2.normal.y < 0.35f) && !(raycastHit2.distance >= num))
			{
				num = raycastHit2.distance;
				raycastHit = raycastHit2;
			}
		}
		if ((bool)raycastHit.collider)
		{
			jumpLandHurtCooldownTimer = 0.5f;
			Vector3 forward = Vector3.ProjectOnPlane(enemy.HasRigidbody ? enemy.Rigidbody.transform.forward : base.transform.forward, raycastHit.normal);
			if (forward.sqrMagnitude < 0.0001f)
			{
				forward = Vector3.ProjectOnPlane(Vector3.forward, raycastHit.normal);
			}
			Quaternion quaternion = Quaternion.LookRotation(forward, raycastHit.normal);
			if (SemiFunc.IsMultiplayer())
			{
				base.photonView.RPC("JumpLandingHurtRPC", RpcTarget.All, raycastHit.point, quaternion);
			}
			else
			{
				JumpLandingHurtRPC(raycastHit.point, quaternion);
			}
		}
	}

	[PunRPC]
	private void JumpLandingHurtRPC(Vector3 _position, Quaternion _rotation, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && base.isActiveAndEnabled && (bool)enemy && !DeathActive)
		{
			if ((bool)jumpLandHurtObject)
			{
				UnityEngine.Object.Destroy(jumpLandHurtObject);
			}
			jumpLandHurtObject = new GameObject("Snatcher Landing Hurt Collider");
			jumpLandHurtObject.layer = LayerMask.NameToLayer("Ignore Raycast");
			jumpLandHurtObject.transform.SetPositionAndRotation(_position + _rotation * Vector3.up * 0.1f, _rotation);
			jumpLandHurtObject.AddComponent<SphereCollider>().radius = Mathf.Max(0.1f, jumpLandHurtRadius);
			HurtCollider hurtCollider = jumpLandHurtObject.AddComponent<HurtCollider>();
			Vector2 vector = (hurtCollider.horizontalVerticalHitForce = new Vector2(Mathf.Max(0f, backKickLaunchForce), Mathf.Max(0f, backKickLaunchUpForce)));
			hurtCollider.playerLogic = true;
			hurtCollider.playerKill = false;
			hurtCollider.playerDamage = Mathf.Max(0, jumpLandDamage);
			hurtCollider.playerDamageCooldown = 1f;
			hurtCollider.playerRayCast = true;
			hurtCollider.playerTumbleTime = 2f;
			hurtCollider.playerTumbleForce = vector.magnitude;
			hurtCollider.playerTumbleTorque = backKickLaunchTorque;
			hurtCollider.playerTumbleTorqueAxis = HurtCollider.TorqueAxis.up;
			hurtCollider.playerTumbleImpactHurtTime = 2.5f;
			hurtCollider.playerTumbleImpactHurtDamage = Mathf.Max(0, jumpLandImpactDamage);
			hurtCollider.physLogic = true;
			hurtCollider.physDestroy = false;
			hurtCollider.physHingeDestroy = false;
			hurtCollider.physHingeBreak = false;
			hurtCollider.physReleaseGrab = true;
			hurtCollider.physImpact = HurtCollider.BreakImpact.Heavy;
			hurtCollider.physDamageCooldown = 1f;
			hurtCollider.physRayCast = true;
			hurtCollider.physHitForce = vector.magnitude;
			hurtCollider.physHitTorque = backKickLaunchTorque;
			hurtCollider.enemyLogic = true;
			hurtCollider.enemyHost = enemy;
			hurtCollider.enemyKill = false;
			hurtCollider.enemyStun = true;
			hurtCollider.enemyStunTime = 1f;
			hurtCollider.enemyFreezeTime = 0.05f;
			hurtCollider.enemyImpact = HurtCollider.BreakImpact.Heavy;
			hurtCollider.enemyDamage = Mathf.Max(0, jumpLandDamage);
			hurtCollider.enemyDamageCooldown = 1f;
			hurtCollider.enemyRayCast = true;
			hurtCollider.enemyHitForce = vector.magnitude;
			hurtCollider.enemyHitTorque = backKickLaunchTorque;
			hurtCollider.hitSpread = 180f;
			hurtCollider.hasTimer = true;
			hurtCollider.timer = 0.2f;
			hurtCollider.destroyOnTimerEnd = true;
			if (enemy.HasRigidbody && (bool)enemy.Rigidbody.physGrabObject)
			{
				hurtCollider.ignoreObjects.Add(enemy.Rigidbody.physGrabObject);
			}
		}
	}

	private void JumpParticlesPlay(GameObject _prefab)
	{
		if ((bool)_prefab && (bool)enemy && (bool)enemy.CenterTransform && Physics.Raycast(enemy.CenterTransform.position, Vector3.down, out var hitInfo, 5f, groundMask, QueryTriggerInteraction.Ignore))
		{
			Quaternion rotation = Quaternion.FromToRotation(Vector3.up, hitInfo.normal);
			Vector3 forward = Vector3.ProjectOnPlane(enemy.HasRigidbody ? enemy.Rigidbody.transform.forward : base.transform.forward, hitInfo.normal);
			if (forward.sqrMagnitude > 0.001f)
			{
				rotation = Quaternion.LookRotation(forward, hitInfo.normal);
			}
			GameObject gameObject = UnityEngine.Object.Instantiate(_prefab, hitInfo.point + hitInfo.normal * 0.03f, rotation);
			float num = 0f;
			ParticleSystem[] componentsInChildren = gameObject.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
			foreach (ParticleSystem obj in componentsInChildren)
			{
				ParticleSystem.MainModule main = obj.main;
				main.loop = false;
				obj.Play(withChildren: false);
				num = Mathf.Max(num, main.startDelay.constantMax + main.duration + main.startLifetime.constantMax);
			}
			UnityEngine.Object.Destroy(gameObject, Mathf.Max(1f, num + 0.5f));
		}
	}

	private void JumpLandingMovementOverride()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (enemy.HasNavMeshAgent)
			{
				enemy.NavMeshAgent.Stop(0.1f);
			}
			if (enemy.HasRigidbody)
			{
				enemy.Rigidbody.OverrideFollowPosition(0.1f, 0f);
				enemy.Rigidbody.DisableFollowRotation(0.1f, Mathf.Max(1f, jumpRigidbodyTurnSpeed));
			}
		}
	}

	private void JumpAirMovementOverride()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (enemy.HasNavMeshAgent)
			{
				enemy.NavMeshAgent.Stop(0.1f);
			}
			if (enemy.HasRigidbody)
			{
				enemy.Rigidbody.DisableFollowPosition(0.1f, 10f);
				enemy.Rigidbody.OverrideFollowRotation(0.1f, Mathf.Max(0.1f, jumpRigidbodyTurnSpeed));
			}
		}
	}

	private void JumpPhysicsTick()
	{
		if ((CeilingPhysicsActive && currentState != State.JumpLand) || !SemiFunc.IsMasterClientOrSingleplayer() || !enemy.HasRigidbody)
		{
			return;
		}
		if (!suspension)
		{
			suspension = enemy.Rigidbody.GetComponent<EnemySnatcherSuspension>();
		}
		if (currentState == State.JumpCharge && enemy.HasJump && enemy.Jump.jumpingDelay && !enemy.Jump.jumping)
		{
			float num = JumpChargeProgress();
			float height = JumpChargeHeight(num);
			float num2 = JumpChargeRiseStart();
			float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(num2, 1f, num));
			float num3 = Mathf.Lerp(1f, Mathf.Max(0.1f, jumpChargeRiseForceMultiplier), t);
			float dampingMultiplier = Mathf.Lerp(1f, Mathf.Clamp(jumpChargeRiseDampingMultiplier, 0.1f, 1f), t);
			if ((bool)suspension)
			{
				suspension.OverrideJumpBodyHeight(height, jumpBodyHeightForce * num3, jumpBodyHeightDamping, jumpBodyHeightMaxAcceleration * num3, dampingMultiplier, jumpBodyHeightTargetSmoothTime, jumpBodyHeightTargetMaxSpeed);
			}
			return;
		}
		if (currentState != State.JumpLand)
		{
			return;
		}
		bool num4;
		if (!suspension)
		{
			if (!enemy.HasGrounded || !enemy.Grounded)
			{
				goto IL_01ba;
			}
			num4 = enemy.Grounded.grounded;
		}
		else
		{
			num4 = suspension.JumpLandingGroundPresent();
		}
		if (num4)
		{
			jumpLandSupportLossTimer = 0f;
			jumpLandMotionTimer += Time.fixedDeltaTime;
			JumpLandingBodyHeightOverride();
			if (enemy.HasJump)
			{
				enemy.Jump.SnatcherLandingAcknowledge();
			}
			Vector3 linearVelocity = enemy.Rigidbody.rb.linearVelocity;
			Vector3 vector = new Vector3((0f - linearVelocity.x) * jumpLandHorizontalDamping, 0f, (0f - linearVelocity.z) * jumpLandHorizontalDamping);
			vector = Vector3.ClampMagnitude(vector, Mathf.Max(0f, jumpLandMaxDampingAcceleration));
			enemy.Rigidbody.rb.AddForce(vector, ForceMode.Acceleration);
			Vector3 vector2 = -enemy.Rigidbody.rb.angularVelocity * jumpLandAngularDamping;
			vector2 = Vector3.ClampMagnitude(vector2, Mathf.Max(0f, jumpLandMaxDampingTorque));
			enemy.Rigidbody.rb.AddTorque(vector2, ForceMode.Acceleration);
			if (jumpLandMotionTimer < JumpLandDuration() || !suspension || !suspension.JumpBodyHeightSettled(jumpLandSettleHeightTolerance, jumpLandSettleVelocityTolerance))
			{
				jumpLandSettleTimer = 0f;
			}
			else
			{
				jumpLandSettleTimer += Time.fixedDeltaTime;
			}
			return;
		}
		goto IL_01ba;
		IL_01ba:
		jumpLandSupportLossTimer += Time.fixedDeltaTime;
		jumpLandSettleTimer = 0f;
		JumpLandingBodyHeightOverride();
	}

	private void JumpLandingBodyHeightOverride()
	{
		if ((bool)suspension)
		{
			float num = Mathf.Max(0.1f, JumpLandingMaximumDuration - Mathf.Max(0.1f, jumpLandSettleHoldTime));
			float num2 = JumpLandProgress(stateTimer * JumpLandDuration() / num);
			float num3 = Mathf.Max(JumpLandProgress(jumpLandMotionTimer), num2);
			float height = JumpLandHeight(num3);
			float num4 = Mathf.Clamp(jumpLandDownPortion, 0.1f, 0.9f);
			float num5 = Mathf.Clamp(jumpLandUpEndPortion, num4 + 0.05f, 0.95f);
			float dampingMultiplier = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, num4, num3));
			float normalSuspensionWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(num5, 1f, num3));
			suspension.OverrideJumpBodyHeight(height, jumpBodyHeightForce, jumpLandVerticalDamping, jumpBodyHeightMaxAcceleration, dampingMultiplier, jumpBodyHeightTargetSmoothTime, jumpBodyHeightTargetMaxSpeed, 0.1f, normalSuspensionWeight);
		}
	}

	private float JumpChargeProgress()
	{
		return Mathf.Clamp01(stateTimer / Mathf.Max(0.1f, stateTimerMax));
	}

	private float JumpChargeRiseStart()
	{
		float num = Mathf.Clamp(jumpChargeDownPortion, 0.1f, 0.9f);
		return Mathf.Clamp(jumpChargeRiseStartPortion, num + 0.02f, 0.98f);
	}

	private float JumpChargeHeight(float _progress)
	{
		float num = Mathf.Clamp(jumpChargeDownPortion, 0.1f, 0.9f);
		if (_progress <= num)
		{
			float t = Mathf.SmoothStep(0f, 1f, _progress / num);
			return Mathf.Lerp(0f, jumpChargeDownHeight, t);
		}
		float num2 = JumpChargeRiseStart();
		if (_progress < num2)
		{
			return jumpChargeDownHeight;
		}
		float t2 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(num2, 1f, _progress));
		return Mathf.Lerp(jumpChargeDownHeight, jumpChargeUpHeight + Mathf.Max(0f, jumpChargeLaunchHeight), t2);
	}

	private float JumpLandHeight(float _progress)
	{
		_progress = Mathf.Clamp01(_progress);
		float num = Mathf.Clamp(jumpLandDownPortion, 0.1f, 0.9f);
		float num2 = Mathf.Clamp(jumpLandUpEndPortion, num + 0.05f, 0.95f);
		if (_progress <= num)
		{
			float t = Mathf.SmoothStep(0f, 1f, _progress / num);
			return Mathf.Lerp(0f, jumpLandCompression, t);
		}
		if (_progress <= num2)
		{
			float t2 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(num, num2, _progress));
			return Mathf.Lerp(jumpLandCompression, Mathf.Max(0f, jumpLandReboundHeight), t2);
		}
		float t3 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(num2, 1f, _progress));
		return Mathf.Lerp(Mathf.Max(0f, jumpLandReboundHeight), 0f, t3);
	}

	private float JumpLandCrouchHoldDuration()
	{
		return Mathf.Max(0f, jumpLandCrouchHoldTime);
	}

	private float JumpLandDuration()
	{
		return Mathf.Max(0.1f, jumpLandTime) * Mathf.Clamp(jumpLandDownPortion, 0.1f, 0.9f) + JumpLandCrouchHoldDuration() + JumpLandingRecoveryDuration;
	}

	private float JumpLandProgress(float _time)
	{
		float num = Mathf.Max(0.1f, jumpLandTime);
		float num2 = Mathf.Clamp(jumpLandDownPortion, 0.1f, 0.9f);
		float num3 = num * num2;
		if (_time <= num3)
		{
			return Mathf.Clamp01(_time / num);
		}
		float num4 = _time - num3 - JumpLandCrouchHoldDuration();
		float t = JumpLandingRecoveryCurve.Evaluate(Mathf.Clamp01(num4 / JumpLandingRecoveryDuration));
		return Mathf.Lerp(num2, 1f, t);
	}

	internal float JumpLandingPoseWeight()
	{
		if (currentState != State.JumpLand)
		{
			return 0f;
		}
		float time = (SemiFunc.IsMasterClientOrSingleplayer() ? jumpLandMotionTimer : stateTimer);
		float num = Mathf.Clamp(jumpLandDownPortion, 0.1f, 0.9f);
		return 1f - Mathf.InverseLerp(num, 1f, JumpLandProgress(time));
	}

	internal bool JumpLandingCompressionPoseActive()
	{
		if (currentState != State.JumpLand)
		{
			return false;
		}
		float num = (SemiFunc.IsMasterClientOrSingleplayer() ? jumpLandMotionTimer : stateTimer);
		float num2 = Mathf.Max(0.1f, jumpLandTime) * Mathf.Clamp(jumpLandDownPortion, 0.1f, 0.9f);
		return num < num2 + JumpLandCrouchHoldDuration();
	}

	private bool JumpLandingMotionComplete()
	{
		if (jumpLandSupportLossTimer > 0f)
		{
			return false;
		}
		if (jumpLandSettleTimer < Mathf.Max(0.01f, jumpLandSettleHoldTime) && jumpLandMotionTimer < JumpLandDuration() + Mathf.Max(0f, jumpLandSettleTimeout))
		{
			return false;
		}
		if ((bool)snatcherVisuals)
		{
			return snatcherVisuals.JumpLandingGroundingComplete();
		}
		return true;
	}

	private void DefensiveAttackLogic()
	{
		if ((!CeilingAttached && enemy.HasPlayerDistance && enemy.PlayerDistance.PlayerDistanceClosest > defensiveAttackRange) || MountingRiderClaimed() || mainAttackCooldownTimer <= 0f || !DefensiveAttackStateAllowed())
		{
			return;
		}
		PlayerAvatar playerAvatar = null;
		float num = defensiveAttackRange;
		foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
		{
			if ((bool)player && !player.isDisabled && !player.deadSet && !EnemyDirector.instance.debugNoVision.Contains(player.steamID) && !PlayerAttackCooldownActive(player) && !DefensiveAttackPlayerCooldownActive(player) && TongueAttackWithinRange(PlayerPosition(player), defensiveAttackRange))
			{
				float num2 = AttackTargetDistance(PlayerPosition(player));
				if (!(num2 >= num))
				{
					playerAvatar = player;
					num = num2;
				}
			}
		}
		if ((bool)playerAvatar)
		{
			TryStartDefensiveAttack(playerAvatar);
		}
	}

	private void MainAttackStart()
	{
		if (mainAttackSequence != tongueAppliedSequence)
		{
			mainAttackSequence = tongueAppliedSequence;
			mainAttackMissPendingTimer = 0f;
			float num = Mathf.Clamp(Mathf.Min(mainAttackTimeMin, mainAttackTimeMax), 4f, 6f);
			float maxInclusive = Mathf.Clamp(Mathf.Max(mainAttackTimeMin, mainAttackTimeMax), num, 6f);
			mainAttackTimer = UnityEngine.Random.Range(num, maxInclusive);
			playerReleaseImpulse = Vector3.zero;
		}
	}

	private void MainAttackTimeoutTick()
	{
		if (MainAttackState(currentState) && mainAttackSequence == tongueAppliedSequence)
		{
			if (mainAttackTimer > 0f)
			{
				mainAttackTimer -= Time.deltaTime;
			}
			if (!(mainAttackTimer > 0f))
			{
				mainAttackTimer = 0f;
				MainAttackTimeoutToss();
				MainAttackResultTransition();
			}
		}
	}

	private bool MainAttackState(State _state)
	{
		if (_state != State.Grab && _state != State.FindNearbyValuable && _state != State.SnatchPlayerToPoint)
		{
			return _state == State.SnatchFinish;
		}
		return true;
	}

	private void MainAttackResultTransition()
	{
		State state = MainAttackCompleteState();
		if (state == State.Disappointed)
		{
			SetStateDisappointed(disappointedIndex);
		}
		else
		{
			UpdateState(state);
		}
	}

	private State MainAttackCompleteState()
	{
		mainAttackMissPendingTimer = 0f;
		if (!PlayerTargetLost() && LookUnderAttackActive(playerTarget))
		{
			return State.LookUnder;
		}
		MainAttackCooldownSet(mainAttackMissCooldown);
		if (PlayerTargetLost())
		{
			return PursuitState();
		}
		if (!tongueRetries.TryGetValue(playerTarget, out var value))
		{
			value = new TongueRetry();
			tongueRetries.Add(playerTarget, value);
		}
		value.attemptCount++;
		value.lastOffset = enemy.Rigidbody.transform.position - playerTarget.LastNavmeshPosition;
		value.lastOffset.y = 0f;
		if (value.attemptCount == 1)
		{
			value.firstOffset = value.lastOffset;
		}
		int num = (CeilingAttached ? 6 : Mathf.Clamp(mainAttackMissesBeforeRetarget, 1, 3));
		value.nextState = ((value.attemptCount >= num) ? State.Retarget : State.TongueReposition);
		return value.nextState;
	}

	private State TongueRetryState(PlayerAvatar _player)
	{
		if (!_player || !tongueRetries.TryGetValue(_player, out var value))
		{
			return State.Idle;
		}
		return value.nextState;
	}

	private bool TongueRepositionDestinationPick(TongueRetry _retry)
	{
		NavMeshAgent agent = enemy.NavMeshAgent.Agent;
		bool flag = LookUnderNavigationActive();
		if (!flag && (!agent || !agent.enabled || !agent.isOnNavMesh))
		{
			return false;
		}
		Vector3 lastNavmeshPosition = playerTarget.LastNavmeshPosition;
		float num = Mathf.Max(0.1f, tongueRepositionMaximumDistance);
		if (tongueRepositionDestinationTimer > 0f && (tongueRepositionPlayerPosition - lastNavmeshPosition).sqrMagnitude < 0.25f && TongueRepositionOffsetReady(agentDestination - lastNavmeshPosition, _retry) && (flag || (Vector3.Distance(tongueRepositionStartPosition, agentDestination) <= num && !agent.Raycast(agentDestination, out var hit))))
		{
			return true;
		}
		Vector3 vector = enemy.Rigidbody.transform.position - lastNavmeshPosition;
		vector.y = 0f;
		if (vector.sqrMagnitude < 0.01f)
		{
			return false;
		}
		Vector3 normalized = vector.normalized;
		float magnitude = vector.magnitude;
		float num2 = Mathf.Clamp(num * 0.7f / magnitude * 57.29578f, 10f, 30f);
		float num3 = ((_retry.attemptCount % 2 == 1) ? 1f : (-1f));
		for (int i = 0; i < 4; i++)
		{
			float y = Mathf.Min(35f, num2 + (float)(i / 2) * 10f) * ((i % 2 == 0) ? num3 : (0f - num3));
			Vector3 vector2 = lastNavmeshPosition + Quaternion.Euler(0f, y, 0f) * normalized * magnitude;
			if (flag)
			{
				vector2.y = base.transform.position.y;
				if (!Physics.Raycast(vector2 + Vector3.up * 0.5f, Vector3.down, out var hitInfo, 1f, groundMask, QueryTriggerInteraction.Ignore) || Mathf.Abs(hitInfo.point.y - vector2.y) > 0.5f)
				{
					continue;
				}
				vector2.y = hitInfo.point.y;
			}
			else
			{
				if (!NavMesh.SamplePosition(vector2, out var hit2, 0.35f, agent.areaMask))
				{
					continue;
				}
				vector2 = hit2.position;
			}
			Vector3 vector3 = vector2 - tongueRepositionStartPosition;
			if (flag)
			{
				vector3.y = 0f;
			}
			if (!(vector3.magnitude > num))
			{
				Vector3 offset = vector2 - lastNavmeshPosition;
				offset.y = 0f;
				if (TongueRepositionOffsetReady(offset, _retry) && !(offset.magnitude > tongueAttackRange) && !(Mathf.Abs(offset.magnitude - magnitude) > 0.35f) && (flag || !agent.Raycast(vector2, out hit)))
				{
					agentDestination = vector2;
					tongueRepositionPlayerPosition = lastNavmeshPosition;
					return true;
				}
			}
		}
		return false;
	}

	private bool TongueRepositionOffsetReady(Vector3 _offset, TongueRetry _retry)
	{
		_offset.y = 0f;
		float num = Mathf.Max(0.1f, tongueRepositionMinimumDistance);
		if (Vector3.Distance(_offset, _retry.lastOffset) >= num && Vector3.Distance(_offset, _retry.firstOffset) >= num && Vector3.Angle(_offset, _retry.lastOffset) >= 10f)
		{
			return Vector3.Angle(_offset, _retry.firstOffset) >= 10f;
		}
		return false;
	}

	private void TongueAttackCrouchTick()
	{
		if (CeilingActive)
		{
			tongueAttackCrouchTimer = 0f;
			return;
		}
		if (!LookUnderNavigationActive() && currentState != State.Chase && currentState != State.TongueReposition && currentState != State.TongueAttackTell && currentState != State.TongueDud && currentState != State.Grab && currentState != State.DefensiveGrabShake && currentState != State.TongueRelease)
		{
			tongueAttackCrouchTimer = 0f;
			return;
		}
		bool flag = currentState != State.Chase || (lookUnderRetryTimer <= 0f && !PlayerTargetLost() && Vector3.Distance(enemy.Rigidbody.transform.position, playerTarget.transform.position) <= Mathf.Max(0.5f, lookUnderStartRange));
		if (currentState == State.LookUnder || currentState == State.TonguePullOut || (flag && PlayerTargetUnderSomething()))
		{
			tongueAttackCrouchTimer = Mathf.Max(tongueAttackCrouchTimer, Mathf.Max(0.1f, lookUnderConditionHoldTime));
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && LookUnderNavigationActive())
		{
			enemy.NavMeshAgent.Disable(0.2f);
		}
		if (!(tongueAttackCrouchTimer <= 0f))
		{
			tongueAttackCrouchTimer = Mathf.Max(0f, tongueAttackCrouchTimer - Time.deltaTime);
			LookUnderRigidbodyOverride();
		}
	}

	private bool AttackStateActive(State _state)
	{
		if (TongueStateActive(_state))
		{
			return true;
		}
		switch (_state)
		{
		case State.TongueAttackTell:
		case State.BackKickCharge:
		case State.BackKick:
		case State.BackKickRecover:
		case State.BackKickApproach:
		case State.BackKickTurn:
		case State.FrontPunchTell:
		case State.FrontPunch:
		case State.FrontPunchRecover:
			return true;
		case State.JumpCharge:
		case State.Jump:
		case State.JumpLand:
			return jumpReturnState != State.Spawn;
		default:
			return false;
		}
	}

	private State AttackPauseTransition(State _state)
	{
		if (AttackStateActive(currentState) && !AttackStateActive(_state))
		{
			float num = Mathf.Clamp(Mathf.Min(attackPauseTimeMin, attackPauseTimeMax), 3f, 6f);
			float maxInclusive = Mathf.Clamp(Mathf.Max(attackPauseTimeMin, attackPauseTimeMax), num, 6f);
			attackPauseTimer = UnityEngine.Random.Range(num, maxInclusive);
		}
		if (attackPauseTimer <= 0f || PlayerTargetLost())
		{
			return _state;
		}
		switch (_state)
		{
		case State.Chase:
		case State.Disappointed:
		case State.LookUnder:
		case State.Retarget:
		case State.Frustrated:
		case State.TongueReposition:
			return State.Chase;
		default:
			return _state;
		}
	}

	private void AttackAggroTick()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		bool flag = AttackAggroActive();
		CeilingScareAggroTick(flag || !PlayerTargetLost());
		if (flag)
		{
			attackAggroLostTimer = 5f;
		}
		else if (!(attackAggroLostTimer <= 0f))
		{
			attackAggroLostTimer = Mathf.Max(0f, attackAggroLostTimer - Time.deltaTime);
			if (attackAggroLostTimer <= 0f)
			{
				AttackCooldownsReset();
			}
		}
	}

	private bool AttackAggroActive()
	{
		if (TongueStateActive(currentState) || currentState == State.TongueAttackTell || currentState == State.LookUnder || BackKickActive || FrontPunchActive || MountingRiderClaimed())
		{
			return true;
		}
		foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
		{
			if (PlayerVisible(player))
			{
				return true;
			}
		}
		return false;
	}

	private void AttackCooldownsReset()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			TongueAttackCooldownsReset();
			frontPunchCooldownTimer = 0f;
			frontPunchSenseTimer = 0f;
			backKickCooldownTimer = 0f;
			backKickSenseTimer = 0f;
			lookUnderRetryTimer = 0f;
			tongueRepositionRetryTimer = 0f;
			stuckPhysObjectCheckTimer = 0f;
			grabAggroCooldownTimer = 0f;
			ceilingCooldownTimer = 0f;
			if (enemy.HasJump)
			{
				enemy.Jump.jumpCooldown = 0f;
			}
		}
	}

	private void TongueAttackCooldownTick()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			float num = Time.deltaTime;
			if (CeilingAttached)
			{
				tongueAttackCooldownCeilingTime += num;
				num *= 2f;
			}
			mainAttackCooldownTimer = Mathf.Max(0f, mainAttackCooldownTimer - num);
			tongueAttackRecoveryTimer = Mathf.Max(0f, tongueAttackRecoveryTimer - num);
		}
	}

	private float TongueAttackCooldownTime()
	{
		return Time.time + tongueAttackCooldownCeilingTime;
	}

	private void TongueAttackCooldownsReset()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			mainAttackCooldownTimer = 0f;
			tongueAttackRecoveryTimer = 0f;
			tongueAttackCooldownCeilingTime = 0f;
			defensiveAttackPlayerCooldowns.Clear();
			defensiveAttackPlayerCooldownRemove.Clear();
			playerAttackCooldowns.Clear();
			playerAttackCooldownRemove.Clear();
			tongueRetries.Clear();
		}
	}

	private void MainAttackCooldownSet(float _time)
	{
		mainAttackCooldownTimer = Mathf.Max(0.1f, _time);
		mainAttackTimer = 0f;
		mainAttackSequence = -1;
	}

	private bool DefensiveAttackStateAllowed()
	{
		if (currentState != State.Idle && currentState != State.IdleBreaker && currentState != State.Roam && currentState != State.Investigate && currentState != State.DiscoverPlayer && currentState != State.Notice && currentState != State.Chase && currentState != State.Disappointed)
		{
			return currentState == State.Search;
		}
		return true;
	}

	private bool TryStartDefensiveAttack(PlayerAvatar _player)
	{
		if (attackPauseTimer > 0f)
		{
			return false;
		}
		if (CeilingTargetRetained() && _player != playerTarget)
		{
			return false;
		}
		if (!_player || _player.isDisabled || _player.deadSet || EnemyDirector.instance.debugNoVision.Contains(_player.steamID))
		{
			return false;
		}
		if (PlayerAttackCooldownActive(_player))
		{
			return false;
		}
		if (tongueAttackRecoveryTimer > 0f)
		{
			return false;
		}
		if (mainAttackCooldownTimer <= 0f)
		{
			return false;
		}
		if (DefensiveAttackPlayerCooldownActive(_player))
		{
			return false;
		}
		if (TongueRetryState(_player) != State.Idle)
		{
			return false;
		}
		if (!DefensiveAttackStateAllowed())
		{
			return false;
		}
		if (currentState == State.LookUnder && (lookUnderState == LookUnderState.Return || stateTimer < Mathf.Max(0.1f, lookUnderAttackDelay) || !LookUnderTongueClear(PlayerPosition(_player))))
		{
			return false;
		}
		if (!TongueAttackWithinRange(PlayerPosition(_player), defensiveAttackRange))
		{
			return false;
		}
		SetPlayerTarget(_player);
		if (TryGetTargetedPlayerHeldItem(out var _heldItem) && SetStateGrabPhysObject(_heldItem, State.DisarmPlayerItem))
		{
			return true;
		}
		return SetStateTongueAttackTellPlayer(_player, State.DefensiveGrabShake);
	}

	private void DefensiveAttackPlayerCooldownSet(PlayerAvatar _player)
	{
		if ((bool)_player)
		{
			float minInclusive = Mathf.Max(0.1f, Mathf.Min(defensiveAttackCooldownMin, defensiveAttackCooldownMax));
			float maxInclusive = Mathf.Max(minInclusive, Mathf.Max(defensiveAttackCooldownMin, defensiveAttackCooldownMax));
			float value = TongueAttackCooldownTime() + UnityEngine.Random.Range(minInclusive, maxInclusive);
			if (defensiveAttackPlayerCooldowns.TryGetValue(_player, out var value2))
			{
				defensiveAttackPlayerCooldowns[_player] = Mathf.Max(value2, value);
			}
			else
			{
				defensiveAttackPlayerCooldowns.Add(_player, value);
			}
		}
	}

	private bool DefensiveAttackPlayerCooldownActive(PlayerAvatar _player)
	{
		if (!_player)
		{
			return false;
		}
		if (!defensiveAttackPlayerCooldowns.TryGetValue(_player, out var value))
		{
			return false;
		}
		if (value > TongueAttackCooldownTime())
		{
			return true;
		}
		defensiveAttackPlayerCooldowns.Remove(_player);
		return false;
	}

	private void DefensiveAttackPlayerCooldownTick()
	{
		if (defensiveAttackPlayerCooldowns.Count == 0)
		{
			return;
		}
		defensiveAttackPlayerCooldownRemove.Clear();
		foreach (KeyValuePair<PlayerAvatar, float> defensiveAttackPlayerCooldown in defensiveAttackPlayerCooldowns)
		{
			if (!defensiveAttackPlayerCooldown.Key || defensiveAttackPlayerCooldown.Value <= TongueAttackCooldownTime())
			{
				defensiveAttackPlayerCooldownRemove.Add(defensiveAttackPlayerCooldown.Key);
			}
		}
		foreach (PlayerAvatar item in defensiveAttackPlayerCooldownRemove)
		{
			defensiveAttackPlayerCooldowns.Remove(item);
		}
	}

	private State PlayerAttackCompleteState(PlayerAvatar _player)
	{
		PlayerAttackCooldownSet(_player);
		if (FindClosestVisiblePlayerTarget(_player))
		{
			return State.Chase;
		}
		return State.Frustrated;
	}

	private void PlayerAttackCooldownSet(PlayerAvatar _player, float _minimumTime = 0f)
	{
		if ((bool)_player)
		{
			float minInclusive = Mathf.Max(0.1f, Mathf.Min(playerAttackCooldownMin, playerAttackCooldownMax));
			float maxInclusive = Mathf.Max(minInclusive, Mathf.Max(playerAttackCooldownMin, playerAttackCooldownMax));
			float value = TongueAttackCooldownTime() + Mathf.Max(_minimumTime, UnityEngine.Random.Range(minInclusive, maxInclusive));
			if (playerAttackCooldowns.TryGetValue(_player, out var value2))
			{
				playerAttackCooldowns[_player] = Mathf.Max(value2, value);
			}
			else
			{
				playerAttackCooldowns.Add(_player, value);
			}
		}
	}

	private bool PlayerAttackCooldownActive(PlayerAvatar _player)
	{
		if (!_player)
		{
			return false;
		}
		if (!playerAttackCooldowns.TryGetValue(_player, out var value))
		{
			return false;
		}
		if (value > TongueAttackCooldownTime())
		{
			return true;
		}
		playerAttackCooldowns.Remove(_player);
		return false;
	}

	private bool PlayerAttackCooldownAnyActive()
	{
		PlayerAttackCooldownTick();
		return playerAttackCooldowns.Count > 0;
	}

	private void PlayerAttackCooldownTick()
	{
		if (playerAttackCooldowns.Count == 0)
		{
			return;
		}
		playerAttackCooldownRemove.Clear();
		foreach (KeyValuePair<PlayerAvatar, float> playerAttackCooldown in playerAttackCooldowns)
		{
			if (!playerAttackCooldown.Key || playerAttackCooldown.Value <= TongueAttackCooldownTime())
			{
				playerAttackCooldownRemove.Add(playerAttackCooldown.Key);
			}
		}
		foreach (PlayerAvatar item in playerAttackCooldownRemove)
		{
			playerAttackCooldowns.Remove(item);
		}
	}

	private bool FrustratedPhysObjectAttackTry()
	{
		if (attackPauseTimer > 0f)
		{
			return false;
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return false;
		}
		if (!enemy || !enemy.CenterTransform)
		{
			return false;
		}
		if (tongueTargetType != TongueTargetType.None || tongueCommandState != TongueCommandState.Released)
		{
			return false;
		}
		Transform transform = TongueOriginTransform();
		Vector3 vector = (transform ? transform.position : enemy.CenterTransform.position);
		float num = Mathf.Min(stuckPhysObjectRange, Mathf.Min(tongueWhipLength, tonguePhysObjectMaximumDistance));
		float num2 = (CeilingAttached ? tonguePhysObjectMaximumDistance : num);
		int num3 = Physics.OverlapSphereNonAlloc(vector, Mathf.Max(0.1f, num2), stuckPhysObjectOverlaps, SemiFunc.LayerMaskGetPhysGrabObject(), QueryTriggerInteraction.Ignore);
		PhysGrabObject physGrabObject = null;
		float num4 = float.MaxValue;
		for (int i = 0; i < num3; i++)
		{
			Collider collider = stuckPhysObjectOverlaps[i];
			if (!collider || !collider.enabled)
			{
				continue;
			}
			PhysGrabObject componentInParent = collider.GetComponentInParent<PhysGrabObject>();
			if (!componentInParent || !componentInParent.gameObject.activeInHierarchy || !componentInParent.rb || componentInParent.rb.isKinematic || componentInParent.isPlayer || componentInParent.isEnemy || TonguePhysObjectEquipped(componentInParent) || (enemy.HasRigidbody && componentInParent == enemy.Rigidbody.physGrabObject) || (SemiFunc.IsMultiplayer() && (!componentInParent.photonView || componentInParent.photonView.ViewID == 0)))
			{
				continue;
			}
			float sqrMagnitude = (componentInParent.centerPoint - vector).sqrMagnitude;
			if (sqrMagnitude >= num4)
			{
				continue;
			}
			if (CeilingAttached)
			{
				if (!CeilingAttackInRange(enemy.Rigidbody.transform.position, vector, componentInParent.centerPoint, num, tonguePhysObjectMaximumDistance))
				{
					continue;
				}
			}
			else if (sqrMagnitude > num * num)
			{
				continue;
			}
			if (TryGetTongueBlockingPhysObject(vector, componentInParent.centerPoint, out var _physGrabObject) && !(_physGrabObject != componentInParent))
			{
				num4 = sqrMagnitude;
				physGrabObject = componentInParent;
			}
		}
		if ((bool)physGrabObject)
		{
			return SetStateGrabPhysObject(physGrabObject);
		}
		return false;
	}

	private void FrustratedVoiceTimerSet(bool _entry)
	{
		float minInclusive = Mathf.Max(0.1f, Mathf.Min(frustratedVoiceTimeMin, frustratedVoiceTimeMax));
		float maxInclusive = Mathf.Max(minInclusive, Mathf.Max(frustratedVoiceTimeMin, frustratedVoiceTimeMax));
		frustratedVoiceTimer = UnityEngine.Random.Range(minInclusive, maxInclusive);
		if (_entry)
		{
			frustratedVoiceTimer *= 0.5f;
		}
	}

	private void FullReset()
	{
		GallopHurtReset();
		if ((bool)jumpLandHurtObject)
		{
			UnityEngine.Object.Destroy(jumpLandHurtObject);
		}
		jumpLandHurtObject = null;
		jumpLandHurtCooldownTimer = 0f;
		PlayerReleaseFinalFling();
		attackAggroLostTimer = 0f;
		ChaseDirectMovementReset();
		chaseDirectCheckTimer = 0f;
		chaseDirectPathTimer = 0f;
		chaseDirectDestination = Vector3.zero;
		TongueFlingRotationReset();
		TongueFlingWaveReset();
		playerReleaseTorqueDirection = Vector3.zero;
		CeilingRotationReset();
		CeilingVisionReset();
		ceilingLaunchTimer = 0f;
		CeilingMoveAudioReset();
		ceilingWigglePhase = 0f;
		ceilingWiggleBlend = 0f;
		ceilingState = CeilingState.Ground;
		ceilingStateTimer = 0f;
		ceilingMinimumStayTime = 0f;
		ceilingWanderTimer = 0f;
		ceilingWanderRetryTimer = 0f;
		ceilingScareNoAggroTimer = 0f;
		ceilingScareOpportunityTimer = 0f;
		ceilingScarePlayer = null;
		ceilingCheckTimer = 0f;
		ceilingScareCheckTimer = 0f;
		ceilingAggroCheckTimer = 0f;
		ceilingCooldownTimer = Mathf.Max(1f, ceilingJumpCooldown);
		ceilingBlockedTimer = 0f;
		ceilingNavigationTimer = 0f;
		ceilingRoll = 0f;
		ceilingPoint = Vector3.zero;
		ceilingProgressPosition = Vector3.zero;
		ceilingSafePosition = Vector3.zero;
		ceilingBodyColliders.Clear();
		BackKickReset();
		FrontPunchReset();
		DeathVisualReset();
		RiderDismount(_eject: false);
		ReleaseGrabbedPlayer();
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)tonguePhysObjectTarget)
		{
			tonguePhysObjectTarget.ResetMass();
			tonguePhysObjectTarget.ResetIndestructible();
		}
		TongueTargetHide(tonguePlayerTargetTransform);
		TongueTargetHide(tonguePointTargetTransform);
		LoopSoundSourcesDestroy();
		FullPhysicsReset();
		deathElapsed = -1f;
		deathZapTimer = 0f;
		deathZapTargets.Clear();
		deathFloatPosition = Vector3.zero;
		currentState = State.Spawn;
		stateImpulse = true;
		stateTimer = 0f;
		stateTimerMax = 0f;
		idleBreakerIndex = 0;
		idleBreakerReturnState = State.Idle;
		rearingState = RearingState.None;
		rearingStateTimer = 0f;
		noticeIndex = 0;
		grabIndex = 0;
		disappointedIndex = 0;
		jumpReturnState = State.Idle;
		jumpTargetPosition = Vector3.zero;
		jumpLaunchUp = 0f;
		jumpLaunchSide = 0f;
		jumpChargeTime = 0f;
		jumpProbeTimer = 0f;
		jumpLandMotionTimer = 0f;
		jumpLandSettleTimer = 0f;
		jumpLandSupportLossTimer = 0f;
		jumpLandRearmTimer = 0f;
		if ((bool)enemy && enemy.HasJump && (bool)enemy.Jump)
		{
			enemy.Jump.SnatcherRuntimeReset();
		}
		JumpAutomaticDisable();
		loopBreathingOverrideTimer = 0f;
		loopRoamSingOverrideTimer = 0f;
		loopSnatchOverrideTimer = 0f;
		loopDefensiveShakeOverrideTimer = 0f;
		loopStunOverrideTimer = 0f;
		voiceLoopState = VoiceLoopState.None;
		runLoopVolume = 0f;
		playerTarget = null;
		ceilingTargetTracked = false;
		lookUnderCheckFrame = -1;
		tonguePhysObjectTarget = null;
		TongueAttackTellReset();
		tongueWhipTargetType = TongueTargetType.None;
		tongueWhipNextState = State.Idle;
		tongueWhipPhysObjectTarget = null;
		tongueWhipGrabIndex = 0;
		tongueWhipOrigin = Vector3.zero;
		tongueWhipDirection = Vector3.zero;
		tongueWhipDistance = 0f;
		tongueWhipPreviousDistance = 0f;
		tongueTargetType = TongueTargetType.None;
		referencesFindTimer = 0f;
		presentationTier = PresentationTier.Full;
		presentationFullTimer = 0f;
		mountingVisualAnchorReady = false;
		MountingRiderCollisionRestore();
		tongueTargetTransform = null;
		tongueTargetPoint = Vector3.zero;
		tongueTargetViewID = 0;
		tongueCommandState = TongueCommandState.Released;
		physObjectThrowState = PhysObjectThrowState.Windup;
		physObjectThrowDirection = Vector3.zero;
		physObjectThrowTorqueDirection = Vector3.zero;
		physObjectThrowWindupPosition = Vector3.zero;
		physObjectThrowWindupOffset = Vector3.zero;
		physObjectThrowStepPosition = Vector3.zero;
		physObjectThrowStepTimer = 0f;
		physObjectThrowPreparePosition = Vector3.zero;
		physObjectThrowPrepareVelocity = Vector3.zero;
		physObjectThrowPrepareAngularVelocity = Vector3.zero;
		physObjectThrowSwingAngularVelocity = Vector3.zero;
		tongueHoldMotionRigidbody = null;
		tongueHoldPreviousTarget = Vector3.zero;
		tongueHoldTargetVelocity = Vector3.zero;
		tongueHoldMotionTimer = 0f;
		physObjectThrowColliders.Clear();
		tongueReleaseNextState = State.Idle;
		tonguePhysObjectReleaseNextState = State.ThrowPhysObject;
		tonguePhysObjectWrapReportSequence = -1;
		tonguePhysObjectWrapReadySequence = -1;
		tonguePhysObjectUnwrapReportSequence = -1;
		tonguePhysObjectUnwrapReadySequence = -1;
		tonguePhysObjectDisarmSequence = -1;
		tonguePlayerUnwrapReportSequence = -1;
		tonguePlayerUnwrapReadySequence = -1;
		tonguePlayerThrowSequence = -1;
		tonguePlayerAttachedSequence = -1;
		tonguePlayerReachedSequence = -1;
		tonguePlayerReachedReportSequence = -1;
		tonguePlayerReachedReportTimer = 0f;
		tonguePhysObjectWrapReportTimer = 0f;
		tonguePhysObjectUnwrapReportTimer = 0f;
		tonguePlayerUnwrapReportTimer = 0f;
		agentDestination = Vector3.zero;
		chaseLastSeenPosition = Vector3.zero;
		searchDestination = Vector3.zero;
		discoverLookPosition = Vector3.zero;
		backToNavmeshPosition = Vector3.zero;
		backToNavmeshPositionTimer = 0f;
		navmeshRecoveryCheckTimer = 0f;
		navmeshRecoveryLostTimer = 0f;
		navmeshRecoveryRequestTimer = 0f;
		stuckTimer = -1f;
		stuckJumpTimer = 0f;
		stuckCheckTimer = 0f;
		stuckProgressTimer = 0f;
		stuckPosition = Vector3.zero;
		jumpStartPosition = Vector3.zero;
		recoveryJumpPosition = Vector3.zero;
		recoveryJumpTargetTimer = 0f;
		recoveryAttemptCount = 0;
		idleBreakerCooldownTimer = -1f;
		grabAggroCooldownTimer = 0f;
		chaseVisionMemoryTimer = 0f;
		chaseIdleMoveTimer = 0f;
		searchGiveUpTimer = 0f;
		investigateGiveUpTimer = 0f;
		lookUnderConditionTimer = 0f;
		lookUnderLostSightTimer = 0f;
		lookUnderRetryTimer = 0f;
		LookUnderAttackReset();
		tonguePullOutNextState = State.Idle;
		tonguePullOutDirection = Vector3.zero;
		tonguePullOutStartPosition = Vector3.zero;
		tonguePullOutClearTimer = 0f;
		lookUnderProgressPosition = Vector3.zero;
		lookUnderReturnPosition = Vector3.zero;
		lookUnderState = LookUnderState.Follow;
		playerHoldOverrideTimer = 0f;
		playerHoldOverrideHeight = 0f;
		playerHoldOverrideForce = 0f;
		playerTumbleRetryTimer = 0f;
		playerTumbleOverrideTimer = 0f;
		tonguePlayerCaptureTimer = 0f;
		physObjectHoldOverrideTimer = 0f;
		tonguePhysObjectLineOfSightLostTimer = 0f;
		tongueAttackRecoveryTimer = 0f;
		frustratedDestinationTimer = 0f;
		frustratedDestinationRetryTimer = 0f;
		frustratedVoiceTimer = 0f;
		mainAttackCooldownTimer = 0f;
		attackPauseTimer = 0f;
		tongueAttackCooldownCeilingTime = 0f;
		mainAttackMissPendingTimer = 0f;
		mainAttackTimer = 0f;
		stuckPhysObjectCheckTimer = 0f;
		mainAttackSequence = -1;
		tongueRetries.Clear();
		tongueAttackCrouchTimer = 0f;
		tongueRepositionRetryTimer = 0f;
		tongueRepositionDestinationTimer = 0f;
		tongueRepositionPlayerPosition = Vector3.zero;
		tongueRepositionStartPosition = Vector3.zero;
		playerReleaseImpulse = Vector3.zero;
		playerReleaseState = PlayerReleaseState.Release;
		playerReleaseWindupPosition = Vector3.zero;
		playerReleasePreparePosition = Vector3.zero;
		playerReleasePrepareVelocity = Vector3.zero;
		playerReleasePrepareAngularVelocity = Vector3.zero;
		playerReleaseSwingAngularVelocity = Vector3.zero;
		playerReleaseWindupSafetyTimer = 0f;
		turnAlignmentScale = 1f;
		turnAlignmentVelocity = 0f;
		wideTurnScale = 1f;
		wideTurnRollWindowTimer = 0f;
		horseAgentSpeedRaw = 0f;
		horseScaledAgentSpeed = -1f;
		horseGallopSpeedScale = 1f;
		horseGallopSpeedScaleVelocity = 0f;
		riderPanicMountTimer = 0f;
		riderPanicTimer = -1f;
		riderPanicDestinationTimer = 0f;
		riderPanicDestinationRetryTimer = 0f;
		rotationTarget = Quaternion.Euler(0f, base.transform.eulerAngles.y, 0f);
		base.transform.rotation = rotationTarget;
		rotationSpring.lastRotation = rotationTarget;
		rotationSpring.springVelocity = Vector3.zero;
		rotationSpring.speed = rotationSpringSpeedBase;
		rotationSpring.setup = true;
		RigidbodyFollowTargetReset();
		faceEyesPose = -1;
		faceMouthPose = -1;
		MouthTongueProfileFollowReset();
		defensiveAttackPlayerCooldowns.Clear();
		defensiveAttackPlayerCooldownRemove.Clear();
		playerAttackCooldowns.Clear();
		playerAttackCooldownRemove.Clear();
		riderRemountPunishCooldowns.Clear();
		riderRemountPunishCooldownRemove.Clear();
		groundingPoseSyncRequestTimes.Clear();
		physObjectGrabbers.Clear();
		if ((bool)suspension)
		{
			suspension.FullReset();
		}
		if ((bool)snatcherVisuals)
		{
			snatcherVisuals.FullReset();
		}
		if ((bool)snatcherEyes)
		{
			snatcherEyes.FullReset();
		}
		if ((bool)particleImpact)
		{
			particleImpact.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		}
		if ((bool)particleBits)
		{
			particleBits.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		}
		if ((bool)particleDirectionalBits)
		{
			particleDirectionalBits.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		}
	}

	public void OnSpawn()
	{
		FullReset();
		TongueTargetStore(tonguePlayerTargetTransform);
		TongueTargetStore(tonguePointTargetTransform);
		if (SemiFunc.IsMasterClientOrSingleplayer() && SemiFunc.EnemySpawn(enemy) && (bool)snatcherVisuals)
		{
			snatcherVisuals.FullReset();
		}
	}

	public void OnHurt()
	{
		VoiceSoundPlay(soundHurt);
		if (SemiFunc.IsMasterClientOrSingleplayer() && (currentState == State.Idle || currentState == State.IdleBreaker || currentState == State.Roam || currentState == State.Investigate || currentState == State.Leave || currentState == State.DiscoverPlayer))
		{
			SetStateDiscoverPlayer(GetDiscoverLookFromHurtDirection());
		}
	}

	private Vector3 GetDiscoverLookFromHurtDirection()
	{
		Vector3 vector = (enemy.HasHealth ? enemy.Health.hurtDirection : Vector3.zero);
		if (vector.sqrMagnitude < 0.0001f)
		{
			vector = -base.transform.forward;
		}
		Vector3 vector2 = -vector.normalized;
		vector2.y = 0f;
		if (vector2.sqrMagnitude < 0.0001f)
		{
			vector2 = -base.transform.forward;
		}
		return base.transform.position + vector2.normalized * 5f;
	}

	public void OnDeath()
	{
		if (!DeathActive && currentState != State.Death && currentState != State.Despawn)
		{
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				RiderDismount(_eject: false);
				ReleaseGrabbedPlayer();
				physObjectHoldOverrideTimer = 0f;
				TongueCommandRelease();
				UpdateState(State.Death);
			}
			GameDirector.instance.CameraShake.ShakeDistance(5f, 5f, 15f, base.transform.position, 0.3f);
			GameDirector.instance.CameraImpact.ShakeDistance(6f, 5f, 15f, base.transform.position, 0.1f);
		}
	}

	private void DeathParticles()
	{
		if (!deathVisual)
		{
			Transform transform = (((bool)snatcherVisuals && (bool)snatcherVisuals.poseAnimator) ? snatcherVisuals.poseAnimator.modelRoot : null);
			if ((bool)transform)
			{
				GameObject gameObject = new GameObject("Snatcher Death");
				gameObject.transform.position = (enemy.CenterTransform ? enemy.CenterTransform.position : base.transform.position);
				deathVisual = gameObject.AddComponent<EnemySnatcherDeathVisual>();
				deathVisual.Setup(this, transform, enemy.HasHealth ? enemy.Health.hurtDirection : (-base.transform.forward));
			}
		}
	}

	private void DeathVisualReset()
	{
		if ((bool)deathVisual)
		{
			deathVisual.ReleaseSource();
		}
		deathVisual = null;
	}

	public void OnVision()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || MountingRiderClaimed())
		{
			return;
		}
		PlayerAvatar onVisionTriggeredPlayer = enemy.Vision.onVisionTriggeredPlayer;
		if (!onVisionTriggeredPlayer || onVisionTriggeredPlayer.isDisabled || onVisionTriggeredPlayer.deadSet || (CeilingTargetRetained() && onVisionTriggeredPlayer != playerTarget) || (CeilingActive && (PlayerPosition(onVisionTriggeredPlayer) - enemy.Rigidbody.rb.position).sqrMagnitude > 625f) || PlayerAttackCooldownActive(onVisionTriggeredPlayer) || (mainAttackCooldownTimer > 0f && TryStartDefensiveAttack(onVisionTriggeredPlayer)))
		{
			return;
		}
		if (currentState == State.Frustrated)
		{
			SetPlayerTarget(onVisionTriggeredPlayer);
			ChaseVisionRefresh();
			UpdateState(State.Chase);
		}
		else if (currentState == State.Search)
		{
			SetPlayerTarget(onVisionTriggeredPlayer);
			ChaseVisionRefresh();
			UpdateState(State.Chase);
		}
		else if (currentState == State.Chase)
		{
			if (playerTarget == onVisionTriggeredPlayer)
			{
				ChaseVisionRefresh();
				stateTimer = Mathf.Min(stateTimer, stateTimerMax - 5f);
			}
		}
		else if (currentState == State.Idle || currentState == State.IdleBreaker || currentState == State.Roam || currentState == State.Investigate || currentState == State.Leave || currentState == State.DiscoverPlayer)
		{
			SetPlayerTarget(onVisionTriggeredPlayer);
			SetStateNotice(UnityEngine.Random.Range(0, 3));
		}
	}

	public void OnGrabbed()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || grabAggroCooldownTimer > 0f || (currentState != State.Idle && currentState != State.IdleBreaker && currentState != State.Roam && currentState != State.Investigate && currentState != State.Leave && currentState != State.DiscoverPlayer && currentState != State.Search))
		{
			return;
		}
		PlayerAvatar onGrabbedPlayerAvatar = enemy.Rigidbody.onGrabbedPlayerAvatar;
		if ((bool)onGrabbedPlayerAvatar && !onGrabbedPlayerAvatar.isDisabled && !onGrabbedPlayerAvatar.deadSet && !EnemyDirector.instance.debugNoVision.Contains(onGrabbedPlayerAvatar.steamID) && !PlayerAttackCooldownActive(onGrabbedPlayerAvatar) && !RiderMountGripActive(onGrabbedPlayerAvatar))
		{
			if (mainAttackCooldownTimer > 0f)
			{
				TryStartDefensiveAttack(onGrabbedPlayerAvatar);
				return;
			}
			grabAggroCooldownTimer = 30f;
			SetPlayerTarget(onGrabbedPlayerAvatar);
			SetStateNotice(UnityEngine.Random.Range(0, 3));
		}
	}

	public void OnTouchPlayer()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || MountingRiderClaimed() || (currentState != State.Idle && currentState != State.IdleBreaker && currentState != State.Roam && currentState != State.Investigate && currentState != State.Leave && currentState != State.DiscoverPlayer && currentState != State.Search))
		{
			return;
		}
		PlayerAvatar onTouchPlayerAvatar = enemy.Rigidbody.onTouchPlayerAvatar;
		if ((bool)onTouchPlayerAvatar && !onTouchPlayerAvatar.isDisabled && !onTouchPlayerAvatar.deadSet && !EnemyDirector.instance.debugNoVision.Contains(onTouchPlayerAvatar.steamID) && !PlayerAttackCooldownActive(onTouchPlayerAvatar))
		{
			if (mainAttackCooldownTimer > 0f)
			{
				TryStartDefensiveAttack(onTouchPlayerAvatar);
				return;
			}
			SetPlayerTarget(onTouchPlayerAvatar);
			SetStateNotice(UnityEngine.Random.Range(0, 3));
		}
	}

	public void OnInvestigate()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (currentState == State.Idle || currentState == State.IdleBreaker || currentState == State.Roam || currentState == State.Investigate))
		{
			agentDestination = enemy.StateInvestigate.onInvestigateTriggeredPosition;
			investigateGiveUpTimer = 0f;
			UpdateState(State.Investigate);
		}
	}

	private void AgentReset()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && enemy.HasNavMeshAgent)
		{
			if (LookUnderNavigationActive())
			{
				enemy.NavMeshAgent.ResetPath();
				enemy.NavMeshAgent.Disable(0.2f);
				Vector3 position = enemy.Rigidbody.transform.position;
				position.y = base.transform.position.y;
				base.transform.position = position;
			}
			else
			{
				enemy.NavMeshAgent.Warp(NavigationPosition(), _force: true);
				enemy.NavMeshAgent.ResetPath();
				ceilingWanderTimer = 0f;
			}
		}
	}

	private void RigidbodyReset()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (enemy.HasRigidbody)
			{
				enemy.Rigidbody.StuckReset();
			}
			if (enemy.HasJump)
			{
				enemy.Jump.StuckReset();
			}
			SemiFunc.EnemyCartJumpReset(enemy);
		}
	}

	private bool StuckPhysObjectAttackCheck(bool _movementRequested)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return false;
		}
		if (!_movementRequested)
		{
			return false;
		}
		if (!enemy || !enemy.HasRigidbody || !enemy.Rigidbody)
		{
			return false;
		}
		if (enemy.Rigidbody.notMovingTimer < Mathf.Max(0.1f, stuckPhysObjectTime))
		{
			return false;
		}
		if (stuckPhysObjectCheckTimer > 0f)
		{
			return false;
		}
		if (tongueTargetType != TongueTargetType.None || tongueCommandState != TongueCommandState.Released)
		{
			return false;
		}
		stuckPhysObjectCheckTimer = Mathf.Max(0.05f, stuckPhysObjectCheckInterval);
		if (!TryGetNearestStuckPhysObject(out var _physGrabObject))
		{
			return false;
		}
		return SetStateGrabPhysObject(_physGrabObject);
	}

	private bool TryGetNearestStuckPhysObject(out PhysGrabObject _physGrabObject)
	{
		_physGrabObject = null;
		if (!enemy || !enemy.CenterTransform)
		{
			return false;
		}
		Vector3 position = enemy.CenterTransform.position;
		int num = Physics.OverlapSphereNonAlloc(position, Mathf.Max(0.1f, stuckPhysObjectRange), stuckPhysObjectOverlaps, SemiFunc.LayerMaskGetPhysGrabObject(), QueryTriggerInteraction.Ignore);
		float num2 = float.MaxValue;
		for (int i = 0; i < num; i++)
		{
			Collider collider = stuckPhysObjectOverlaps[i];
			if (!collider || !collider.enabled)
			{
				continue;
			}
			PhysGrabObject componentInParent = collider.GetComponentInParent<PhysGrabObject>();
			if ((bool)componentInParent && componentInParent.gameObject.activeInHierarchy && (bool)componentInParent.rb && !componentInParent.rb.isKinematic && !componentInParent.isPlayer && !componentInParent.isEnemy && (!enemy.HasRigidbody || !(componentInParent == enemy.Rigidbody.physGrabObject)))
			{
				float sqrMagnitude = (componentInParent.centerPoint - position).sqrMagnitude;
				if (!(sqrMagnitude >= num2))
				{
					num2 = sqrMagnitude;
					_physGrabObject = componentInParent;
				}
			}
		}
		return _physGrabObject;
	}

	private bool ChaseIdleMovementTry(bool _holdingPosition)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !enemy.HasNavMeshAgent || !enemy.HasRigidbody)
		{
			return false;
		}
		if (!_holdingPosition && chaseIdleMoveTimer <= 0f && (!CeilingAttached || ceilingWanderTimer <= 0f))
		{
			return false;
		}
		if (CeilingAttached)
		{
			if (_holdingPosition && attackPauseTimer <= 0f)
			{
				mainAttackCooldownTimer = 0f;
			}
			if (!CeilingWanderTry())
			{
				return false;
			}
			enemy.NavMeshAgent.OverrideAgent(chaseSpeed, chaseAcceleration, 0.25f);
			return true;
		}
		if (CeilingActive)
		{
			return false;
		}
		ChaseDirectMovementReset();
		float num = Mathf.Max(0.1f, frustratedDestinationReachDistance);
		if (chaseIdleMoveTimer <= 0f || NavigationDistance(agentDestination) <= num)
		{
			if (frustratedDestinationRetryTimer > 0f)
			{
				return false;
			}
			FrustratedDestinationPick();
			if (NavigationDistance(agentDestination) <= num)
			{
				chaseIdleMoveTimer = 0f;
				if (attackPauseTimer <= 0f)
				{
					mainAttackCooldownTimer = 0f;
				}
				return false;
			}
			chaseIdleMoveTimer = Mathf.Max(0.1f, chaseIdleMoveTime);
		}
		enemy.NavMeshAgent.SetDestination(agentDestination);
		enemy.NavMeshAgent.OverrideAgent(chaseSpeed, chaseAcceleration, 0.25f);
		return true;
	}

	private void ChasePlayerDistanceLogic(float _distance)
	{
		if (CeilingAttached)
		{
			_distance = Vector3.ProjectOnPlane(enemy.Rigidbody.rb.position - PlayerTargetPosition(), Vector3.up).magnitude;
		}
		if (enemy.HasRigidbody)
		{
			enemy.Rigidbody.OverrideFollowPosition(0.1f, Mathf.Max(0.1f, chaseRigidbodySpeed));
		}
		Vector3 vector = PlayerTargetPosition();
		Vector3 vector2 = enemy.Rigidbody.transform.position - vector;
		vector2.y = 0f;
		if (vector2.sqrMagnitude < 0.0001f)
		{
			vector2 = -base.transform.forward;
		}
		vector2.Normalize();
		if (Mathf.Abs(_distance - chasePlayerDistance) <= chasePlayerDistanceBuffer)
		{
			ChaseDirectMovementReset();
			enemy.NavMeshAgent.ResetPath();
			enemy.NavMeshAgent.Stop(0.2f);
			SemiFunc.EnemyCartJumpReset(enemy);
			return;
		}
		Vector3 vector3 = vector + vector2 * chasePlayerDistance;
		if (!ChaseDirectMovementTry(vector3))
		{
			ChaseDirectMovementReset();
			vector3 = ((!NavMesh.SamplePosition(vector3, out var hit, 1.5f, -1)) ? playerTarget.LastNavmeshPosition : hit.position);
			if (CeilingAttached)
			{
				CeilingDestinationSet(vector3);
			}
			else
			{
				enemy.NavMeshAgent.SetDestination(vector3);
			}
			enemy.NavMeshAgent.OverrideAgent(chaseSpeed, chaseAcceleration, 0.25f);
		}
	}

	private bool ChaseDirectMovementTry(Vector3 _destination)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || CeilingActive || !PlayerTargetVisible() || !enemy.HasNavMeshAgent || !enemy.HasRigidbody || !BackKickGrounded() || enemy.Rigidbody.grabbed || enemy.Rigidbody.frozen || enemy.Rigidbody.rb.isKinematic || enemy.FreezeTimer > 0f || enemy.TeleportedTimer > 0f)
		{
			return false;
		}
		if (chaseDirectCheckTimer <= 0f)
		{
			chaseDirectCheckTimer = 0.2f;
			chaseDirectPathTimer = (ChaseDirectPathClear(_destination) ? 0.3f : 0f);
		}
		if (chaseDirectPathTimer <= 0f)
		{
			return false;
		}
		Vector3 position = enemy.Rigidbody.transform.position;
		position.y = base.transform.position.y;
		float maxLength = Mathf.Max(0.1f, chaseDirectLeadDistance);
		Vector3 current = position + Vector3.ClampMagnitude(base.transform.position - position, maxLength);
		_destination.y = current.y;
		float num = Mathf.Max(0f, chaseSpeed) * Mathf.Clamp01(turnAlignmentScale) * horseGallopSpeedScale;
		Vector3 vector = Vector3.MoveTowards(current, _destination, num * Time.deltaTime);
		vector = position + Vector3.ClampMagnitude(vector - position, maxLength);
		if (!ChaseDirectGroundPoint(vector, out var _ground))
		{
			chaseDirectPathTimer = 0f;
			return false;
		}
		enemy.NavMeshAgent.ResetPath();
		enemy.NavMeshAgent.Disable(0.2f);
		enemy.NavMeshAgent.OverrideAgent(chaseSpeed, chaseAcceleration, 0.25f);
		vector.y = _ground.y;
		base.transform.position = vector;
		chaseDirectDestination = _destination;
		chaseDirectMoveTimer = 0.2f;
		return true;
	}

	private bool ChaseDirectPathClear(Vector3 _destination)
	{
		Rigidbody rb = enemy.Rigidbody.rb;
		Vector3 vector = rb.position;
		vector.y = base.transform.position.y;
		Vector3 vector2 = _destination - vector;
		vector2.y = 0f;
		float magnitude = vector2.magnitude;
		if (magnitude <= 0.01f)
		{
			return false;
		}
		Vector3 vector3 = vector2 / magnitude;
		if (lookUnderColliders == null)
		{
			lookUnderColliders = enemy.Rigidbody.GetComponentsInChildren<Collider>(includeInactive: true);
		}
		int num = 0;
		Collider[] array = lookUnderColliders;
		foreach (Collider collider in array)
		{
			if (!collider || !collider.enabled || collider.isTrigger || !collider.gameObject.activeInHierarchy || collider.attachedRigidbody != rb || collider.gameObject.layer != rb.gameObject.layer)
			{
				continue;
			}
			num++;
			Bounds bounds = collider.bounds;
			int num2 = Physics.BoxCastNonAlloc(bounds.center, bounds.extents * 0.95f, vector3, lookUnderHits, Quaternion.identity, magnitude, SemiFunc.LayerMaskGetVisionObstruct(), QueryTriggerInteraction.Ignore);
			if (num2 >= lookUnderHits.Length)
			{
				return false;
			}
			for (int j = 0; j < num2; j++)
			{
				Collider collider2 = lookUnderHits[j].collider;
				if ((bool)collider2 && !collider2.transform.IsChildOf(enemy.EnemyParent.transform) && !(collider2.GetComponentInParent<PlayerAvatar>() == playerTarget))
				{
					PlayerTumble componentInParent = collider2.GetComponentInParent<PlayerTumble>();
					if (!componentInParent || !(componentInParent.playerAvatar == playerTarget))
					{
						return false;
					}
				}
			}
		}
		if (num == 0)
		{
			return false;
		}
		int num3 = Mathf.Max(1, Mathf.CeilToInt(magnitude / 0.5f));
		Vector3 vector4 = Vector3.Cross(Vector3.up, vector3) * Mathf.Max(0.1f, chaseDirectGroundWidth);
		for (int k = 1; k <= num3; k++)
		{
			Vector3 vector5 = vector + vector3 * (magnitude / (float)num3);
			if (!ChaseDirectGroundPoint(vector5, out var _ground) || !ChaseDirectGroundPoint(vector5 + vector4, out var _ground2) || !ChaseDirectGroundPoint(vector5 - vector4, out _ground2))
			{
				return false;
			}
			vector = _ground;
		}
		return true;
	}

	private bool ChaseDirectGroundPoint(Vector3 _point, out Vector3 _ground)
	{
		_ground = _point;
		float num = Mathf.Max(0.05f, chaseDirectStepHeight);
		if (!Physics.Raycast(_point + Vector3.up * num, Vector3.down, out var hitInfo, num * 2f, groundMask, QueryTriggerInteraction.Ignore))
		{
			return false;
		}
		if ((bool)hitInfo.rigidbody || hitInfo.normal.y < 0.7f || Mathf.Abs(hitInfo.point.y - _point.y) > num)
		{
			return false;
		}
		_ground = hitInfo.point;
		return true;
	}

	private void ChaseDirectMovementTick()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		chaseDirectCheckTimer = Mathf.Max(0f, chaseDirectCheckTimer - Time.deltaTime);
		chaseDirectPathTimer = Mathf.Max(0f, chaseDirectPathTimer - Time.deltaTime);
		if (!(chaseDirectMoveTimer < 0f))
		{
			chaseDirectMoveTimer = Mathf.Max(0f, chaseDirectMoveTimer - Time.deltaTime);
			if (chaseDirectMoveTimer <= 0f || currentState != State.Chase || CeilingActive)
			{
				ChaseDirectMovementReset();
			}
		}
	}

	private void ChaseDirectMovementReset()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && !(chaseDirectMoveTimer < 0f))
		{
			chaseDirectMoveTimer = -1f;
			if ((bool)enemy && enemy.HasNavMeshAgent && enemy.NavMeshAgent.gameObject.activeInHierarchy)
			{
				enemy.NavMeshAgent.Enable();
				AgentReset();
			}
		}
	}

	private float AttackTargetDistance(Vector3 _target)
	{
		Vector3 vector = _target - enemy.Rigidbody.transform.position;
		if (CeilingAttached)
		{
			vector.y = 0f;
		}
		return vector.magnitude;
	}

	private bool TongueAttackWithinRange(Vector3 _target, float _range)
	{
		if (!CeilingAttached)
		{
			return AttackTargetDistance(_target) <= _range;
		}
		Transform transform = TongueOriginTransform();
		if ((bool)transform)
		{
			return CeilingAttackInRange(enemy.Rigidbody.transform.position, transform.position, _target, _range, tonguePhysObjectMaximumDistance);
		}
		return false;
	}

	private static bool CeilingAttackInRange(Vector3 _body, Vector3 _mouth, Vector3 _target, float _range, float _reach)
	{
		if (_range <= 0f || _reach <= 0f)
		{
			return false;
		}
		if (Vector3.ProjectOnPlane(_target - _body, Vector3.up).sqrMagnitude <= _range * _range)
		{
			return (_target - _mouth).sqrMagnitude <= _reach * _reach;
		}
		return false;
	}

	private bool TongueAttackCheck()
	{
		if (PlayerTargetLost())
		{
			return false;
		}
		if (PlayerAttackCooldownActive(playerTarget))
		{
			return false;
		}
		if (tongueAttackRecoveryTimer > 0f)
		{
			return false;
		}
		if (TryGetTargetedPlayerHeldItem(out var _heldItem))
		{
			return SetStateGrabPhysObject(_heldItem, State.DisarmPlayerItem);
		}
		if (mainAttackCooldownTimer <= 0f)
		{
			return SetStateGrab(UnityEngine.Random.Range(0, 3));
		}
		Transform transform = TongueOriginTransform();
		Vector3 origin = (transform ? transform.position : enemy.CenterTransform.position);
		if (TryGetTongueBlockingPhysObject(origin, TongueVisionTargetPosition(), out var _physGrabObject))
		{
			return SetStateGrabPhysObject(_physGrabObject);
		}
		return false;
	}

	private bool TryGetTargetedPlayerHeldItem(out PhysGrabObject _heldItem)
	{
		_heldItem = null;
		if (!playerTarget || !playerTarget.physGrabber || !playerTarget.physGrabber.grabbed)
		{
			return false;
		}
		_heldItem = playerTarget.physGrabber.grabbedPhysGrabObject;
		if (!_heldItem || !_heldItem.gameObject.activeInHierarchy || !_heldItem.rb || _heldItem.isPlayer || _heldItem.isEnemy)
		{
			return false;
		}
		return true;
	}

	private Transform TongueOriginTransform()
	{
		if ((bool)snatcherVisuals && (bool)snatcherVisuals.tongue)
		{
			return snatcherVisuals.tongue.transform;
		}
		if ((bool)mouthTransform)
		{
			return mouthTransform;
		}
		return enemy.CenterTransform;
	}

	private Vector3 TongueGrabPosition()
	{
		Transform transform = TongueOriginTransform();
		if (!transform)
		{
			return base.transform.position + base.transform.forward * 1f;
		}
		return transform.position + transform.forward * 1f;
	}

	private Quaternion TongueGrabRotation()
	{
		Transform transform = TongueOriginTransform();
		if (!transform)
		{
			return base.transform.rotation;
		}
		return transform.rotation;
	}

	private Vector3 TongueVisionTargetPosition()
	{
		return PlayerTargetPosition();
	}

	private bool TryGetTongueBlockingPhysObject(Vector3 _origin, Vector3 _target, out PhysGrabObject _physGrabObject)
	{
		_physGrabObject = null;
		if (!TongueAttackHit(_origin, _target, out var _hitType, out var _, out var _, out var _hitPhysGrabObject))
		{
			return false;
		}
		if (_hitType != TongueHitType.PhysObject)
		{
			return false;
		}
		_physGrabObject = _hitPhysGrabObject;
		return _physGrabObject;
	}

	private bool TongueAttackHit(Vector3 _origin, Vector3 _target, out TongueHitType _hitType, out Vector3 _hitPoint, out PlayerAvatar _hitPlayer, out PhysGrabObject _hitPhysGrabObject, float _radius = 0f)
	{
		_hitType = TongueHitType.None;
		_hitPoint = _target;
		_hitPlayer = null;
		_hitPhysGrabObject = null;
		Vector3 vector = _target - _origin;
		float magnitude = vector.magnitude;
		if (magnitude <= 0.01f)
		{
			return false;
		}
		int num = 0;
		num = ((!(_radius > 0f)) ? Physics.RaycastNonAlloc(_origin, vector / magnitude, tongueAttackHits, magnitude, SemiFunc.LayerMaskGetShouldHits(), QueryTriggerInteraction.Ignore) : Physics.SphereCastNonAlloc(_origin, _radius, vector / magnitude, tongueAttackHits, magnitude, SemiFunc.LayerMaskGetShouldHits(), QueryTriggerInteraction.Ignore));
		RaycastHit raycastHit = default;
		float num2 = float.MaxValue;
		for (int i = 0; i < num; i++)
		{
			RaycastHit raycastHit2 = tongueAttackHits[i];
			if (!(raycastHit2.distance >= num2) && TongueAttackColliderValid(raycastHit2.collider))
			{
				raycastHit = raycastHit2;
				num2 = raycastHit2.distance;
			}
		}
		if (num2 == float.MaxValue || !raycastHit.collider)
		{
			return false;
		}
		_hitPoint = ((raycastHit.distance <= 0f) ? _origin : raycastHit.point);
		_hitPlayer = TongueHitPlayer(raycastHit.collider);
		if ((bool)_hitPlayer)
		{
			_hitType = TongueHitType.Player;
			return true;
		}
		_hitPhysGrabObject = TongueHitPhysGrabObject(raycastHit.collider);
		if ((bool)_hitPhysGrabObject)
		{
			_hitType = TongueHitType.PhysObject;
			return true;
		}
		_hitType = TongueHitType.Default;
		return true;
	}

	private bool TongueWhipHitTick()
	{
		if (tongueWhipTargetType == TongueTargetType.None)
		{
			return false;
		}
		if (tongueWhipDirection.sqrMagnitude <= 0.0001f || tongueWhipDistance <= 0.01f)
		{
			return false;
		}
		float num = Mathf.Clamp01(stateTimer / TongueWhipDuration);
		float num2 = tongueWhipDistance * num;
		if (num2 <= tongueWhipPreviousDistance + 0.0001f)
		{
			return false;
		}
		Vector3 origin = tongueWhipOrigin + tongueWhipDirection * tongueWhipPreviousDistance;
		Vector3 target = tongueWhipOrigin + tongueWhipDirection * num2;
		tongueWhipPreviousDistance = num2;
		if (!TongueAttackHit(origin, target, out var _hitType, out var _hitPoint, out var _hitPlayer, out var _hitPhysGrabObject, Mathf.Max(0f, tongueWhipRadius)))
		{
			return false;
		}
		switch (_hitType)
		{
		case TongueHitType.Player:
		{
			State state2 = ((tongueWhipNextState == State.Grab) ? State.Grab : State.DefensiveGrabShake);
			if (!SetStateTonguePlayerNow(_hitPlayer, state2, tongueWhipGrabIndex))
			{
				TongueWhipBlock(_hitPoint);
				return true;
			}
			mainAttackMissPendingTimer = 0f;
			return true;
		}
		case TongueHitType.PhysObject:
		{
			State state = ((tongueWhipTargetType == TongueTargetType.PhysObject && _hitPhysGrabObject == tongueWhipPhysObjectTarget) ? tongueWhipNextState : State.GrabPhysObject);
			if (!SetStateGrabPhysObjectNow(_hitPhysGrabObject, state))
			{
				TongueWhipBlock(_hitPoint);
				return true;
			}
			if (mainAttackMissPendingTimer > 0f)
			{
				MainAttackCompleteState();
			}
			return true;
		}
		case TongueHitType.Default:
			TongueWhipBlock(_hitPoint);
			return true;
		default:
			return false;
		}
	}

	private void TongueWhipBlock(Vector3 _point)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (!TonguePointValid(_point))
		{
			tongueReleaseNextState = PursuitState();
			UpdateState(State.TongueRelease);
			return;
		}
		tongueWhipTargetType = TongueTargetType.None;
		tongueWhipDistance = Vector3.Distance(tongueWhipOrigin, _point);
		tongueWhipPreviousDistance = tongueWhipDistance;
		if (SemiFunc.IsMultiplayer())
		{
			base.photonView.RPC("TongueWhipBlockRPC", RpcTarget.All, _point);
		}
		else
		{
			TongueWhipBlockRPC(_point);
		}
	}

	private bool TongueAttackColliderValid(Collider _collider)
	{
		if (!_collider || !_collider.enabled || _collider.isTrigger)
		{
			return false;
		}
		if ((bool)enemy && (bool)enemy.EnemyParent && _collider.transform.IsChildOf(enemy.EnemyParent.transform))
		{
			return false;
		}
		if (_collider.transform.IsChildOf(base.transform))
		{
			return false;
		}
		if (_collider.GetComponentInParent<Enemy>() == enemy)
		{
			return false;
		}
		return true;
	}

	private PlayerAvatar TongueHitPlayer(Collider _collider)
	{
		PhysGrabObject componentInParent = _collider.GetComponentInParent<PhysGrabObject>();
		if ((bool)componentInParent && !componentInParent.isPlayer)
		{
			return null;
		}
		PlayerController componentInParent2 = _collider.GetComponentInParent<PlayerController>();
		if ((bool)componentInParent2 && (bool)componentInParent2.playerAvatarScript)
		{
			return componentInParent2.playerAvatarScript;
		}
		PlayerTumble componentInParent3 = _collider.GetComponentInParent<PlayerTumble>();
		if ((bool)componentInParent3 && (bool)componentInParent3.playerAvatar)
		{
			return componentInParent3.playerAvatar;
		}
		PlayerAvatar componentInParent4 = _collider.GetComponentInParent<PlayerAvatar>();
		if ((bool)componentInParent4)
		{
			return componentInParent4;
		}
		PlayerAvatarCollision componentInParent5 = _collider.GetComponentInParent<PlayerAvatarCollision>();
		if ((bool)componentInParent5 && (bool)componentInParent5.PlayerAvatar)
		{
			return componentInParent5.PlayerAvatar;
		}
		PlayerTrigger componentInParent6 = _collider.GetComponentInParent<PlayerTrigger>();
		if (!componentInParent6)
		{
			return null;
		}
		return componentInParent6.PlayerAvatar;
	}

	private PhysGrabObject TongueHitPhysGrabObject(Collider _collider)
	{
		Enemy componentInParent = _collider.GetComponentInParent<Enemy>();
		if ((bool)componentInParent && componentInParent != enemy && componentInParent.HasRigidbody && (bool)componentInParent.Rigidbody.physGrabObject && (bool)componentInParent.Rigidbody.physGrabObject.rb && !componentInParent.Rigidbody.physGrabObject.rb.isKinematic)
		{
			return componentInParent.Rigidbody.physGrabObject;
		}
		EnemyRigidbody componentInParent2 = _collider.GetComponentInParent<EnemyRigidbody>();
		if ((bool)componentInParent2 && (bool)componentInParent2.enemy && componentInParent2.enemy != enemy && (bool)componentInParent2.physGrabObject && (bool)componentInParent2.physGrabObject.rb && !componentInParent2.physGrabObject.rb.isKinematic)
		{
			return componentInParent2.physGrabObject;
		}
		PhysGrabObject componentInParent3 = _collider.GetComponentInParent<PhysGrabObject>();
		if (!componentInParent3 || !componentInParent3.rb || componentInParent3.rb.isKinematic || componentInParent3.isPlayer || (enemy.HasRigidbody && componentInParent3 == enemy.Rigidbody.physGrabObject))
		{
			return null;
		}
		return componentInParent3;
	}

	private bool PlayerTargetLost()
	{
		if (!playerTarget)
		{
			return true;
		}
		if (playerTarget.isDisabled)
		{
			return true;
		}
		if (playerTarget.deadSet)
		{
			return true;
		}
		if (EnemyDirector.instance.debugNoVision.Contains(playerTarget.steamID))
		{
			return true;
		}
		if (CeilingActive && (PlayerPosition(playerTarget) - enemy.Rigidbody.rb.position).sqrMagnitude > 625f)
		{
			return true;
		}
		return false;
	}

	private bool PlayerTargetUnderSomething()
	{
		if (CeilingActive || PlayerTargetLost() || !playerTarget.isCrawling || playerTarget.isTumbling || Mathf.Abs(playerTarget.transform.position.y - enemy.transform.position.y) > 1f)
		{
			return false;
		}
		Vector3 vector = PlayerPosition(playerTarget);
		Vector3 position = playerTarget.transform.position;
		float num = Mathf.Max(0.1f, lookUnderCheckHeight);
		LayerMask layerMask = SemiFunc.LayerMaskGetVisionObstruct();
		bool flag = playerTarget.LastNavMeshPositionTimer >= Mathf.Max(0f, lookUnderTargetOffNavmeshTime);
		if (lookUnderCheckFrame == Time.frameCount && lookUnderCheckFixedTime == Time.fixedTime && lookUnderCheckPosition.Equals(vector) && lookUnderCheckTargetPosition.Equals(position) && lookUnderCheckHeightCached == num && lookUnderCheckMask == (int)layerMask && lookUnderCheckNavmesh == flag)
		{
			return lookUnderCheckResult;
		}
		lookUnderCheckFrame = Time.frameCount;
		lookUnderCheckFixedTime = Time.fixedTime;
		lookUnderCheckPosition = vector;
		lookUnderCheckTargetPosition = position;
		lookUnderCheckHeightCached = num;
		lookUnderCheckMask = layerMask;
		lookUnderCheckNavmesh = flag;
		lookUnderCheckResult = PlayerTargetUnderSomethingGet(vector, position, num, layerMask, flag);
		return lookUnderCheckResult;
	}

	private bool PlayerTargetUnderSomethingGet(Vector3 _position, Vector3 _targetPosition, float _height, int _mask, bool _checkNavmesh)
	{
		int num = Physics.RaycastNonAlloc(_position, Vector3.up, lookUnderHits, _height, _mask, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < num; i++)
		{
			Collider collider = lookUnderHits[i].collider;
			if ((bool)collider && !collider.GetComponentInParent<PlayerAvatar>() && !collider.GetComponentInParent<PlayerTumble>() && !collider.transform.IsChildOf(enemy.EnemyParent.transform))
			{
				return true;
			}
		}
		NavMeshHit hit;
		if (_checkNavmesh)
		{
			return !NavMesh.SamplePosition(_targetPosition, out hit, 0.5f, -1);
		}
		return false;
	}

	private void LookUnderConditionTick()
	{
		if (PlayerTargetUnderSomething())
		{
			lookUnderConditionTimer = Mathf.Max(lookUnderConditionTimer, Mathf.Max(0.05f, lookUnderConditionHoldTime));
		}
		else if (lookUnderConditionTimer > 0f)
		{
			lookUnderConditionTimer = Mathf.Max(0f, lookUnderConditionTimer - Time.deltaTime);
		}
	}

	private bool CeilingTargetRetained()
	{
		if (CeilingActive)
		{
			return !PlayerTargetLost();
		}
		return false;
	}

	private bool CeilingTargetTick()
	{
		if (CeilingActive && (bool)playerTarget && PlayerTargetLost())
		{
			SetPlayerTarget(null);
		}
		if (CeilingTargetRetained())
		{
			ceilingTargetTracked = true;
			ChaseVisionRefresh();
			if (currentState == State.Idle || currentState == State.Roam || currentState == State.Search)
			{
				UpdateState(PursuitState());
			}
			return true;
		}
		if (ceilingTargetTracked)
		{
			ceilingTargetTracked = false;
			if ((bool)playerTarget && (PlayerTargetLost() || !PlayerTargetVisible()))
			{
				SetPlayerTarget(null);
			}
		}
		return false;
	}

	private void ChaseVisionTick()
	{
		if (!CeilingTargetTick())
		{
			if ((BackKickActive && !PlayerTargetLost()) || PlayerTargetVisible())
			{
				ChaseVisionRefresh();
			}
			else if (chaseVisionMemoryTimer > 0f)
			{
				chaseVisionMemoryTimer = Mathf.Max(0f, chaseVisionMemoryTimer - Time.deltaTime);
			}
			else
			{
				searchGiveUpTimer = Mathf.Min(Mathf.Max(0.1f, searchTime), searchGiveUpTimer + Time.deltaTime);
			}
		}
	}

	private void ChaseVisionRefresh()
	{
		if (!PlayerTargetLost())
		{
			chaseVisionMemoryTimer = Mathf.Max(0.1f, chaseVisionMemoryTime);
			chaseLastSeenPosition = playerTarget.LastNavmeshPosition;
			searchGiveUpTimer = 0f;
		}
	}

	private bool PlayerTargetVisible()
	{
		if (!PlayerTargetLost())
		{
			return PlayerVisible(playerTarget);
		}
		return false;
	}

	private bool SearchAhead()
	{
		LevelPoint levelPointAhead = enemy.GetLevelPointAhead(searchDestination);
		if (!levelPointAhead)
		{
			return false;
		}
		searchDestination = levelPointAhead.transform.position;
		return true;
	}

	private State PursuitState()
	{
		if (!PlayerTargetLost() && (PlayerTargetVisible() || chaseVisionMemoryTimer > 0f))
		{
			State state = TongueRetryState(playerTarget);
			if (state != State.Idle)
			{
				return state;
			}
			if (!PlayerAttackCooldownActive(playerTarget))
			{
				return State.Chase;
			}
		}
		if (FindClosestVisiblePlayerTarget())
		{
			return State.Chase;
		}
		if (searchGiveUpTimer >= Mathf.Max(0.1f, searchTime))
		{
			return State.Roam;
		}
		if (PlayerAttackCooldownAnyActive())
		{
			return State.Frustrated;
		}
		if (!PlayerTargetLost())
		{
			return State.Search;
		}
		return State.Roam;
	}

	private bool PlayerVisible(PlayerAvatar _player)
	{
		if (!_player || _player.isDisabled || _player.deadSet || EnemyDirector.instance.debugNoVision.Contains(_player.steamID) || !enemy.HasVision || !enemy.Vision || !_player.photonView)
		{
			return false;
		}
		bool value;
		return enemy.Vision.VisionTriggered.TryGetValue(_player.photonView.ViewID, out value) & value;
	}

	private bool FindClosestVisiblePlayerTarget(PlayerAvatar _ignoredPlayer = null)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return false;
		}
		if (!enemy.HasRigidbody || !enemy.Rigidbody)
		{
			return false;
		}
		if (CeilingTargetRetained())
		{
			if (playerTarget != _ignoredPlayer)
			{
				return !PlayerAttackCooldownActive(playerTarget);
			}
			return false;
		}
		PlayerAvatar playerAvatar = null;
		float num = float.MaxValue;
		foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
		{
			if ((bool)player && !(player == _ignoredPlayer) && (!CeilingActive || !((PlayerPosition(player) - enemy.Rigidbody.rb.position).sqrMagnitude > 625f)) && !PlayerAttackCooldownActive(player) && PlayerVisible(player))
			{
				float num2 = Vector3.Distance(enemy.Rigidbody.transform.position, PlayerPosition(player));
				if (!(num2 >= num))
				{
					playerAvatar = player;
					num = num2;
				}
			}
		}
		if (!playerAvatar)
		{
			return false;
		}
		SetPlayerTarget(playerAvatar);
		return true;
	}

	private bool CheckRescued()
	{
		if (!playerTarget)
		{
			return true;
		}
		Vector3 vector = TongueGrabPosition();
		Vector3 vector2 = PlayerTargetPosition();
		if (currentState == State.TongueRelease && playerReleaseWindupSafetyTimer > 0f && playerReleaseImpulse.sqrMagnitude > 0.0001f)
		{
			Vector3 vector3 = -playerReleaseImpulse.normalized * Mathf.Max(0f, tonguePhysObjectThrowPullback);
			float num = ((vector3.sqrMagnitude > 0.0001f) ? Mathf.Clamp01(Vector3.Dot(vector2 - playerReleaseWindupPosition, vector3) / vector3.sqrMagnitude) : 0f);
			vector = playerReleaseWindupPosition + vector3 * num;
		}
		return Vector3.Distance(vector2, vector) > 2f;
	}

	private Vector3 PlayerTargetPosition()
	{
		return PlayerPosition(playerTarget);
	}

	private void PlayerTumbleForce()
	{
		if (PlayerTargetLost() || !playerTarget.tumble || !TonguePlayerReached())
		{
			return;
		}
		if (playerTarget.isLocal && (bool)playerTarget.physGrabber)
		{
			playerTarget.physGrabber.OverrideDisableSpecialGrabPowers();
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (playerTumbleOverrideTimer <= 0f)
			{
				playerTumbleOverrideTimer = 0.25f;
				playerTarget.tumble.TumbleOverrideTime(1f);
			}
			if (PlayerTumbleReady())
			{
				playerTumbleRetryTimer = 0f;
			}
			else if (!(playerTumbleRetryTimer > 0f))
			{
				playerTumbleRetryTimer = 0.1f;
				playerTarget.tumble.TumbleSet(_isTumbling: true, _playerInput: false);
			}
		}
	}

	private bool PlayerTumbleReady()
	{
		if ((bool)playerTarget && !playerTarget.isDisabled && !playerTarget.deadSet && (bool)playerTarget.tumble && playerTarget.tumble.isTumbling && playerTarget.isTumbling)
		{
			return !EnemyDirector.instance.debugNoVision.Contains(playerTarget.steamID);
		}
		return false;
	}

	private Vector3 PlayerPosition(PlayerAvatar _player)
	{
		if (!_player)
		{
			return base.transform.position;
		}
		if ((bool)_player.tumble && _player.tumble.isTumbling && (bool)_player.tumble.physGrabObject)
		{
			return _player.tumble.physGrabObject.centerPoint;
		}
		CapsuleCollider capsuleCollider = (_player.playerAvatarCollision ? _player.playerAvatarCollision.Collider : null);
		if ((bool)capsuleCollider)
		{
			return capsuleCollider.transform.TransformPoint(capsuleCollider.center);
		}
		Vector3 position = _player.transform.position;
		if (!_player.PlayerVisionTarget || !_player.PlayerVisionTarget.VisionTransform)
		{
			return position;
		}
		return (position + _player.PlayerVisionTarget.VisionTransform.position) * 0.5f;
	}

	private void PlayerHoldOverride(float _force, float _height = 0f)
	{
		if (TonguePlayerAttached())
		{
			playerHoldOverrideTimer = 0.1f;
			playerHoldOverrideHeight = _height;
			playerHoldOverrideForce = _force;
		}
	}

	private void PlayerHoldReleaseOverride()
	{
		if (!PlayerTargetLost() && (bool)playerTarget.tumble && tongueTargetType == TongueTargetType.Player && tonguePlayerAttachedSequence == tongueAppliedSequence && (tongueCommandState == TongueCommandState.Attached || tongueCommandState == TongueCommandState.Releasing))
		{
			playerHoldOverrideTimer = 0.1f;
			playerHoldOverrideHeight = 0f;
			playerHoldOverrideForce = playerHoldForce;
		}
	}

	private void PlayerHoldLogic()
	{
		if (playerHoldOverrideTimer <= 0f || PlayerTargetLost() || TongueTargetOutOfReach(PlayerPosition(playerTarget)))
		{
			return;
		}
		if (!TonguePlayerHoldActive())
		{
			ReleaseGrabbedPlayer();
			return;
		}
		playerTarget.tumble.cocoonOwner = this;
		if (playerTarget.isLocal)
		{
			playerTarget.physGrabber.OverrideDisableSpecialGrabPowers();
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (!PlayerTumbleReady())
		{
			if (TonguePlayerReached())
			{
				PlayerTumbleForce();
			}
			return;
		}
		playerTarget.tumble.TumbleOverrideTime(1f);
		playerTarget.FallDamageResetSet(0.1f);
		playerTarget.tumble.physGrabObject.OverrideMass(1f);
		playerTarget.tumble.physGrabObject.OverrideAngularDrag(2f);
		playerTarget.tumble.physGrabObject.OverrideDrag(1f);
		playerTarget.tumble.physGrabObject.OverrideZeroGravity();
		playerTarget.tumble.OverrideEnemyHurt(0.1f);
		float num = 1f;
		if (playerTarget.tumble.physGrabObject.playerGrabbing.Count > 0)
		{
			num = 0.5f;
		}
		float num2 = Mathf.Max(1f, playerHoldOverrideForce);
		Vector3 target = PlayerHoldTarget();
		float forceMultiplier = (PlayerReleaseMotionActive() ? playerReleaseWindupForceMultiplier : 1f);
		TongueHoldMotionPhysics(playerTarget.tumble.rb, target, num2 * num, forceMultiplier);
		if (PlayerReleaseMotionActive())
		{
			playerTarget.tumble.OverrideDisableLookAtCamera(0.1f);
			PlayerReleaseRotationPhysics();
		}
		else
		{
			Vector3 vector = SemiFunc.PhysFollowRotation(playerTarget.tumble.transform, TongueGrabRotation(), playerTarget.tumble.rb, 0.2f * num);
			playerTarget.tumble.rb.AddTorque(vector * (1f * Time.fixedDeltaTime * num), ForceMode.Impulse);
		}
	}

	private bool PlayerReleaseMotionActive()
	{
		if (currentState == State.TongueRelease)
		{
			if (playerReleaseState != PlayerReleaseState.Prepare && playerReleaseState != PlayerReleaseState.Windup)
			{
				return playerReleaseState == PlayerReleaseState.Swing;
			}
			return true;
		}
		return false;
	}

	private Vector3 PlayerHoldTarget()
	{
		if (!PlayerReleaseMotionActive() || playerReleaseImpulse.sqrMagnitude <= 0.0001f)
		{
			Vector3 vector = (CeilingAttached ? enemy.Rigidbody.transform.up : Vector3.up);
			return TongueGrabPosition() + vector * playerHoldOverrideHeight + playerTarget.tumble.rb.position - PlayerPosition(playerTarget);
		}
		Vector3 vector2 = -playerReleaseImpulse.normalized * Mathf.Max(0f, tonguePhysObjectThrowPullback);
		if (playerReleaseState == PlayerReleaseState.Prepare)
		{
			float num = Mathf.Max(0.01f, stateTimerMax);
			Vector3 endVelocity = vector2 / (0.9f * Mathf.Max(0.01f, playerReleaseWindupTime));
			return PhysObjectThrowPrepareCurve(playerReleasePreparePosition, playerReleaseWindupPosition, playerReleasePrepareVelocity, endVelocity, num, stateTimer / num);
		}
		if (playerReleaseState == PlayerReleaseState.Windup)
		{
			return playerReleaseWindupPosition + vector2 * TongueFlingWindupProgress();
		}
		float num2 = Mathf.Clamp01(stateTimer / Mathf.Max(0.01f, stateTimerMax));
		return playerReleaseWindupPosition + Vector3.Lerp(vector2, playerReleaseImpulse.normalized * Mathf.Max(0f, tonguePhysObjectThrowSwingDistance), num2 * num2);
	}

	private void PlayerReleaseRotationPhysics()
	{
		Rigidbody rb = playerTarget.tumble.rb;
		if (playerReleaseState == PlayerReleaseState.Windup)
		{
			TongueFlingWindupRotation(rb, -playerReleaseTorqueDirection, playerReleaseWindupRotationSpeed);
			return;
		}
		float t = Mathf.SmoothStep(0f, 1f, stateTimer / Mathf.Max(0.01f, stateTimerMax));
		if (playerReleaseState == PlayerReleaseState.Prepare)
		{
			float num = Mathf.Max(0.01f, playerReleaseWindupTime);
			float num2 = Mathf.Max(Mathf.Max(2f, tongueFlingWindupRevolutions) * 360f, Mathf.Max(0f, playerReleaseWindupRotationSpeed) * Mathf.Max(0f, tongueFlingStrength) * num) * (MathF.PI / 180f);
			TongueFlingRotationPhysics(rb, Vector3.Lerp(playerReleasePrepareAngularVelocity, -playerReleaseTorqueDirection * (2f * num2 / num), t));
		}
		else
		{
			Vector3 vector = playerReleaseTorqueDirection * (Mathf.Max(0f, tongueFlingReleaseRotationSpeed) * (MathF.PI / 180f));
			TongueFlingRotationPhysics(rb, Vector3.Lerp(playerReleaseSwingAngularVelocity, vector, t));
		}
	}

	private void PhysObjectHoldOverride()
	{
		physObjectHoldOverrideTimer = 0.1f;
	}

	private bool TongueTargetOutOfReach(Vector3 _target)
	{
		Transform transform = TongueOriginTransform();
		float num = Mathf.Max(0.1f, tonguePhysObjectMaximumDistance);
		if ((bool)transform)
		{
			return (_target - transform.position).sqrMagnitude > num * num;
		}
		return false;
	}

	private void TonguePlayerGripSafetyTick()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && tongueTargetType == TongueTargetType.Player && tongueCommandState != TongueCommandState.Released && tongueCommandState != TongueCommandState.Retracting && (TonguePlayerState(currentState) || currentState == State.TongueRelease) && !PlayerTargetLost() && TongueTargetOutOfReach(PlayerPosition(playerTarget)))
		{
			State state = ((currentState == State.TongueRelease) ? tongueReleaseNextState : PursuitState());
			ReleaseGrabbedPlayer();
			playerReleaseImpulse = Vector3.zero;
			tongueAttackRecoveryTimer = Mathf.Max(tongueAttackRecoveryTimer, tongueAttackRecoveryTime);
			TongueCommandRelease();
			UpdateState(state);
		}
	}

	private void TonguePhysObjectGripSafetyTick()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (!TonguePhysObjectGripSafetyActive())
		{
			tonguePhysObjectLineOfSightLostTimer = 0f;
			return;
		}
		if (TonguePhysObjectEquipped(tonguePhysObjectTarget))
		{
			TonguePhysObjectGripBreak();
			return;
		}
		if (TonguePhysObjectTargetLost())
		{
			tonguePhysObjectLineOfSightLostTimer = 0f;
			return;
		}
		Transform transform = TongueOriginTransform();
		Vector3 origin = (transform ? transform.position : enemy.CenterTransform.position);
		Vector3 centerPoint = tonguePhysObjectTarget.centerPoint;
		if (TongueTargetOutOfReach(centerPoint))
		{
			TonguePhysObjectGripBreak();
			return;
		}
		if (!TonguePhysObjectLineOfSightBlocked(origin, centerPoint))
		{
			tonguePhysObjectLineOfSightLostTimer = 0f;
			return;
		}
		tonguePhysObjectLineOfSightLostTimer += Time.deltaTime;
		if (tonguePhysObjectLineOfSightLostTimer >= Mathf.Max(0.1f, tonguePhysObjectLineOfSightLostTime))
		{
			TonguePhysObjectGripBreak();
		}
	}

	private bool TonguePhysObjectGripSafetyActive()
	{
		if (tongueTargetType != TongueTargetType.PhysObject)
		{
			return false;
		}
		if (tongueCommandState == TongueCommandState.Released || tongueCommandState == TongueCommandState.Retracting)
		{
			return false;
		}
		if (currentState != State.ThrowPhysObject && currentState != State.TongueRelease)
		{
			return TonguePhysObjectState(currentState);
		}
		return true;
	}

	private bool TonguePhysObjectEquipped(PhysGrabObject _physGrabObject)
	{
		if (!_physGrabObject)
		{
			return false;
		}
		if (!_physGrabObject.TryGetComponent<ItemEquippable>(out var component))
		{
			return false;
		}
		return component.IsEquipped();
	}

	private bool TonguePhysObjectLineOfSightBlocked(Vector3 _origin, Vector3 _target)
	{
		Vector3 vector = _target - _origin;
		float magnitude = vector.magnitude;
		if (magnitude <= 0.01f)
		{
			return false;
		}
		int num = Physics.RaycastNonAlloc(_origin, vector / magnitude, tongueAttackHits, magnitude, groundMask, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < num; i++)
		{
			Collider collider = tongueAttackHits[i].collider;
			if (TongueAttackColliderValid(collider) && !collider.transform.IsChildOf(tonguePhysObjectTarget.transform) && !(collider.GetComponentInParent<PhysGrabObject>() == tonguePhysObjectTarget))
			{
				return true;
			}
		}
		return false;
	}

	private void TonguePhysObjectGripBreak()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && tongueTargetType == TongueTargetType.PhysObject)
		{
			State state = PursuitState();
			if (currentState == State.TongueRelease || currentState == State.ThrowPhysObject)
			{
				state = tongueReleaseNextState;
			}
			else if (currentState == State.GrabPhysObjectRelease || currentState == State.DisarmPlayerItemRelease)
			{
				state = tonguePhysObjectReleaseNextState;
			}
			if (state == State.ThrowPhysObject || state == State.TongueRelease || TonguePhysObjectState(state))
			{
				state = PursuitState();
			}
			if ((bool)tonguePhysObjectTarget)
			{
				tonguePhysObjectTarget.ResetMass();
				tonguePhysObjectTarget.ResetIndestructible();
			}
			physObjectHoldOverrideTimer = 0f;
			tonguePhysObjectLineOfSightLostTimer = 0f;
			TongueCommandRelease();
			UpdateState(state);
		}
	}

	private void PhysObjectHoldLogic()
	{
		tongueHoldMotionTimer = Mathf.Max(0f, tongueHoldMotionTimer - Time.fixedDeltaTime);
		if (physObjectHoldOverrideTimer <= 0f || TonguePhysObjectTargetLost() || !TonguePhysObjectHoldActive() || !SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		TongueEnemyStunOverride();
		Vector3 vector = PhysObjectHoldTarget();
		tonguePhysObjectTarget.OverrideZeroGravity();
		tonguePhysObjectTarget.OverrideMass(1f);
		tonguePhysObjectTarget.OverrideDrag(2f);
		tonguePhysObjectTarget.OverrideAngularDrag(2f);
		tonguePhysObjectTarget.OverrideIndestructible();
		tonguePhysObjectTarget.OverrideGrabForceZero();
		Vector3 movement = vector - tonguePhysObjectTarget.rb.position;
		if (currentState == State.ThrowPhysObject && !stateImpulse && physObjectThrowState != PhysObjectThrowState.Release)
		{
			float forceMultiplier = ((physObjectThrowState == PhysObjectThrowState.Windup) ? tonguePhysObjectThrowWindupForceMultiplier : 1f);
			TongueHoldMotionPhysics(tonguePhysObjectTarget.rb, vector, tonguePhysObjectHoldForce, forceMultiplier);
			PhysObjectWindupRotationPhysics();
			return;
		}
		TongueHoldMotionPhysics(tonguePhysObjectTarget.rb, vector, tonguePhysObjectHoldForce, 1f);
		Vector3 vector2 = PhysObjectMoveTorqueDirection(movement);
		if (vector2.sqrMagnitude > 0.0001f)
		{
			float num = Mathf.Clamp01(movement.magnitude / Mathf.Max(1f, tonguePhysObjectHoldForce));
			tonguePhysObjectTarget.rb.AddTorque(vector2 * (tonguePhysObjectMoveTorque * num * Time.fixedDeltaTime), ForceMode.Impulse);
		}
		tonguePhysObjectTarget.rb.AddTorque(-tonguePhysObjectTarget.rb.angularVelocity * Time.fixedDeltaTime, ForceMode.Impulse);
	}

	private void TongueEnemyStunOverride()
	{
		if (TonguePhysObjectTargetLost() || !tonguePhysObjectTarget.isEnemy)
		{
			return;
		}
		Enemy componentInParent = tonguePhysObjectTarget.GetComponentInParent<Enemy>();
		if (!componentInParent)
		{
			EnemyRigidbody componentInParent2 = tonguePhysObjectTarget.GetComponentInParent<EnemyRigidbody>();
			if ((bool)componentInParent2)
			{
				componentInParent = componentInParent2.enemy;
			}
		}
		if ((bool)componentInParent && !(componentInParent == enemy) && componentInParent.HasStateStunned)
		{
			componentInParent.StateStunned.Set(0.2f);
		}
	}

	private void TongueHoldMotionPhysics(Rigidbody _rigidbody, Vector3 _target, float _holdForce, float _forceMultiplier)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && !_rigidbody.isKinematic)
		{
			float num = Mathf.Max(0.001f, Time.fixedDeltaTime);
			if (tongueHoldMotionRigidbody != _rigidbody || tongueHoldMotionTimer <= 0f)
			{
				tongueHoldMotionRigidbody = _rigidbody;
				tongueHoldPreviousTarget = _target;
				tongueHoldTargetVelocity = _rigidbody.linearVelocity;
			}
			tongueHoldMotionTimer = 0.1f;
			float maxLength = Mathf.Max(1f, _holdForce) * Mathf.Max(1f, tongueFlingStrength);
			Vector3 vector = Vector3.ClampMagnitude((_target - tongueHoldPreviousTarget) / num, maxLength);
			tongueHoldPreviousTarget = _target;
			tongueHoldTargetVelocity = Vector3.Lerp(tongueHoldTargetVelocity, vector, 1f - Mathf.Exp(-16f * num));
			Vector3 vector2 = Vector3.ClampMagnitude(tongueHoldTargetVelocity + (_target - _rigidbody.position) * 12f, maxLength);
			float num2 = 1f - Mathf.Exp((0f - Mathf.Lerp(12f, 20f, Mathf.Clamp01(_forceMultiplier - 1f))) * num);
			Vector3 force = Vector3.ClampMagnitude((vector2 - _rigidbody.linearVelocity) * num2, 100f * num);
			_rigidbody.AddForce(force, ForceMode.VelocityChange);
		}
	}

	private static Vector3 PhysObjectThrowPrepareCurve(Vector3 _start, Vector3 _end, Vector3 _startVelocity, Vector3 _endVelocity, float _duration, float _progress)
	{
		float num = Mathf.Clamp01(_progress);
		float num2 = num * num;
		float num3 = num2 * num;
		return _start * (2f * num3 - 3f * num2 + 1f) + _startVelocity * (_duration * (num3 - 2f * num2 + num)) + _end * (-2f * num3 + 3f * num2) + _endVelocity * (_duration * (num3 - num2));
	}

	private Vector3 PhysObjectHoldTarget()
	{
		Vector3 result = TongueGrabPosition() + tonguePhysObjectTarget.rb.position - tonguePhysObjectTarget.centerPoint;
		if (currentState != State.ThrowPhysObject || stateImpulse || physObjectThrowState == PhysObjectThrowState.Release || physObjectThrowDirection.sqrMagnitude < 0.0001f)
		{
			return result;
		}
		result = physObjectThrowWindupPosition;
		if (physObjectThrowState == PhysObjectThrowState.Prepare)
		{
			float num = Mathf.Max(0.01f, stateTimerMax);
			Vector3 endVelocity = physObjectThrowWindupOffset / (0.9f * Mathf.Max(0.01f, tonguePhysObjectThrowWindupTime));
			return PhysObjectThrowPrepareCurve(physObjectThrowPreparePosition, result, physObjectThrowPrepareVelocity, endVelocity, num, stateTimer / num);
		}
		if (physObjectThrowState == PhysObjectThrowState.Windup)
		{
			return result + physObjectThrowWindupOffset * TongueFlingWindupProgress();
		}
		float num2 = Mathf.Clamp01(stateTimer / Mathf.Max(0.01f, stateTimerMax));
		num2 *= num2;
		return result + Vector3.Lerp(physObjectThrowWindupOffset, physObjectThrowDirection * Mathf.Max(0f, tonguePhysObjectThrowSwingDistance), num2);
	}

	private void TongueFlingWindupPhysics(Rigidbody _rigidbody, Vector3 _target, float _speed, float _forceMultiplier)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)_rigidbody && !_rigidbody.isKinematic)
		{
			float num = Mathf.Max(0.001f, Time.fixedDeltaTime);
			float num2 = Mathf.Max(0f, tongueFlingStrength);
			_speed = Mathf.Max(0f, _speed) * num2;
			Vector3 vector = Vector3.ClampMagnitude((_target - _rigidbody.position) / num, _speed);
			float num3 = 1f - Mathf.Exp((0f - _speed) * Mathf.Max(0f, _forceMultiplier) * num);
			Vector3 force = Vector3.ClampMagnitude((vector - _rigidbody.linearVelocity) * num3, 80f * num2 * num);
			_rigidbody.AddForce(force, ForceMode.VelocityChange);
		}
	}

	private void PhysObjectWindupRotationPhysics()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || TonguePhysObjectTargetLost() || currentState != State.ThrowPhysObject || stateImpulse || physObjectThrowState == PhysObjectThrowState.Release)
		{
			return;
		}
		Rigidbody rb = tonguePhysObjectTarget.rb;
		if (rb.isKinematic)
		{
			return;
		}
		if (physObjectThrowState == PhysObjectThrowState.Windup)
		{
			TongueFlingWindupRotation(rb, -physObjectThrowTorqueDirection, tonguePhysObjectThrowWindupRotationSpeed);
			return;
		}
		float t = Mathf.SmoothStep(0f, 1f, stateTimer / Mathf.Max(0.01f, stateTimerMax));
		if (physObjectThrowState == PhysObjectThrowState.Prepare)
		{
			float num = Mathf.Max(0.01f, tonguePhysObjectThrowWindupTime);
			float num2 = Mathf.Max(Mathf.Max(2f, tongueFlingWindupRevolutions) * 360f, Mathf.Max(0f, tonguePhysObjectThrowWindupRotationSpeed) * Mathf.Max(0f, tongueFlingStrength) * num) * (MathF.PI / 180f);
			Vector3 vector = -physObjectThrowTorqueDirection * (2f * num2 / num);
			TongueFlingRotationPhysics(rb, Vector3.Lerp(physObjectThrowPrepareAngularVelocity, vector, t));
		}
		else
		{
			Vector3 vector2 = physObjectThrowTorqueDirection * (Mathf.Max(0f, tongueFlingReleaseRotationSpeed) * (MathF.PI / 180f));
			TongueFlingRotationPhysics(rb, Vector3.Lerp(physObjectThrowSwingAngularVelocity, vector2, t));
		}
	}

	private void TongueFlingWaveStart(Vector3 _targetPosition, Vector3 _direction, Vector3 _torqueDirection)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			float num = Vector3.Distance(TongueOriginTransform().position, _targetPosition);
			stateTimerMax = Mathf.Max(Mathf.Max(0.01f, tonguePhysObjectThrowTime), Mathf.Clamp(num / 24f, 0.12f, 0.5f));
			Vector3 vector = Vector3.Cross(_direction, _torqueDirection).normalized * Mathf.Min(0.9f, num * 0.25f);
			int serverTimestamp = PhotonNetwork.ServerTimestamp;
			if (SemiFunc.IsMultiplayer())
			{
				base.photonView.RPC("TongueFlingWaveRPC", RpcTarget.All, tongueAppliedSequence, vector, stateTimerMax, serverTimestamp);
			}
			else
			{
				TongueFlingWaveRPC(tongueAppliedSequence, vector, stateTimerMax, serverTimestamp);
			}
		}
	}

	private void TongueFlingWaveTick()
	{
		if (!(tongueFlingWaveDuration <= 0f))
		{
			if (tongueCommandState != TongueCommandState.Attached || !TongueGrabPoint())
			{
				TongueFlingWaveReset();
			}
			else if ((bool)snatcherVisuals && (bool)snatcherVisuals.tongue)
			{
				float num = (SemiFunc.IsMasterClientOrSingleplayer() ? stateTimer : Mathf.Max(0f, (float)(PhotonNetwork.ServerTimestamp - tongueFlingWaveTimestamp) * 0.001f));
				snatcherVisuals.tongue.OverrideAttachedWave(tongueFlingWaveOffset, Mathf.Clamp01(num / tongueFlingWaveDuration));
			}
		}
	}

	private void TongueFlingWaveReset()
	{
		tongueFlingWaveDuration = 0f;
		tongueFlingWaveOffset = Vector3.zero;
		tongueFlingWaveTimestamp = 0;
		if ((bool)snatcherVisuals && (bool)snatcherVisuals.tongue)
		{
			snatcherVisuals.tongue.OverrideAttachedWaveReset();
		}
	}

	private void TongueFlingWindupRotationBegin(Rigidbody _rigidbody)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)_rigidbody)
		{
			tongueFlingPreviousRotation = _rigidbody.rotation;
			tongueFlingWindupAngle = 0f;
		}
	}

	private void TongueFlingWindupRotation(Rigidbody _rigidbody, Vector3 _axis, float _speed)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)_rigidbody && !_rigidbody.isKinematic)
		{
			(_rigidbody.rotation * Quaternion.Inverse(tongueFlingPreviousRotation)).ToAngleAxis(out var angle, out var axis);
			if (angle > 180f)
			{
				angle -= 360f;
			}
			if (Mathf.Abs(angle) > 0.001f)
			{
				tongueFlingWindupAngle += angle * (MathF.PI / 180f) * Vector3.Dot(axis, _axis);
			}
			tongueFlingPreviousRotation = _rigidbody.rotation;
			float num = Mathf.Max(0.01f, stateTimerMax);
			float num2 = Mathf.Max(Mathf.Max(2f, tongueFlingWindupRevolutions) * 360f, Mathf.Max(0f, _speed) * Mathf.Max(0f, tongueFlingStrength) * num) * (MathF.PI / 180f);
			float num3 = Mathf.Clamp01(stateTimer / num);
			float num4 = num2 * (num3 * (2f - num3));
			float num5 = Mathf.Max(0.001f, Time.fixedDeltaTime);
			float num6 = Mathf.Clamp((num4 - tongueFlingWindupAngle) / num5, 0f, Mathf.Min(num2 * 2f / num, MathF.PI * 2f / 3f / num5));
			TongueFlingRotationPhysics(_rigidbody, _axis * num6);
		}
	}

	private void TongueFlingRotationPhysics(Rigidbody _rigidbody, Vector3 _angularVelocity)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)_rigidbody && !_rigidbody.isKinematic)
		{
			float num = Mathf.Max(0.001f, Time.fixedDeltaTime);
			_angularVelocity *= 1f + Mathf.Max(0f, _rigidbody.angularDamping) * num;
			TongueFlingRotationOverride(_rigidbody, _angularVelocity.magnitude, 0.1f);
			_rigidbody.angularVelocity = _angularVelocity;
		}
	}

	private void TongueFlingRotationOverride(Rigidbody _rigidbody, float _speed, float _time)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)_rigidbody && !_rigidbody.isKinematic)
		{
			if (tongueFlingRotationRigidbody != _rigidbody)
			{
				TongueFlingRotationReset();
				tongueFlingRotationRigidbody = _rigidbody;
				tongueFlingRotationLimitOriginal = _rigidbody.maxAngularVelocity;
			}
			_rigidbody.maxAngularVelocity = Mathf.Max(tongueFlingRotationLimitOriginal, _speed);
			tongueFlingRotationTimer = Mathf.Max(tongueFlingRotationTimer, _time);
		}
	}

	private void TongueFlingReleaseRotation(Rigidbody _rigidbody, Vector3 _axis)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)_rigidbody && !_rigidbody.isKinematic)
		{
			float num = Mathf.Max(0f, tongueFlingReleaseRotationSpeed) * (MathF.PI / 180f);
			TongueFlingRotationOverride(_rigidbody, num, 0.5f);
			_rigidbody.angularVelocity = _axis.normalized * num;
		}
	}

	private void TongueFlingRotationTick()
	{
		if (!(tongueFlingRotationTimer <= 0f))
		{
			tongueFlingRotationTimer = Mathf.Max(0f, tongueFlingRotationTimer - Time.deltaTime);
			if (tongueFlingRotationTimer <= 0f || !SemiFunc.IsMasterClientOrSingleplayer())
			{
				TongueFlingRotationReset();
			}
		}
	}

	private void TongueFlingRotationReset()
	{
		if ((bool)tongueFlingRotationRigidbody)
		{
			tongueFlingRotationRigidbody.maxAngularVelocity = tongueFlingRotationLimitOriginal;
		}
		tongueFlingRotationRigidbody = null;
		tongueFlingRotationLimitOriginal = 0f;
		tongueFlingRotationTimer = 0f;
	}

	private float TongueFlingWindupProgress()
	{
		float num = Mathf.Clamp01(stateTimer / Mathf.Max(0.01f, stateTimerMax));
		if (num <= 0.8f)
		{
			return num / 0.9f;
		}
		float num2 = (num - 0.8f) / 0.2f;
		return (0.8f + 0.2f * (num2 - 0.5f * num2 * num2)) / 0.9f;
	}

	private Vector3 PhysObjectMoveTorqueDirection(Vector3 _movement)
	{
		if (_movement.sqrMagnitude < 0.0001f)
		{
			return Vector3.zero;
		}
		Vector3 normalized = _movement.normalized;
		Vector3 vector = Vector3.Cross(Vector3.up, normalized);
		if (vector.sqrMagnitude < 0.0001f)
		{
			vector = Vector3.Cross(base.transform.right, normalized);
		}
		if (vector.sqrMagnitude < 0.0001f)
		{
			vector = base.transform.forward;
		}
		return (vector.normalized + normalized * 0.35f).normalized;
	}

	private bool TonguePhysObjectTargetLost()
	{
		if ((bool)tonguePhysObjectTarget && tonguePhysObjectTarget.gameObject.activeInHierarchy)
		{
			return !tonguePhysObjectTarget.rb;
		}
		return true;
	}

	private void ReleasePhysObjectPlayerGrabs()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || TonguePhysObjectTargetLost())
		{
			return;
		}
		physObjectGrabbers.Clear();
		physObjectGrabbers.AddRange(tonguePhysObjectTarget.playerGrabbing);
		List<PhysGrabber> list = physObjectGrabbers;
		if ((bool)playerTarget && (bool)playerTarget.physGrabber && playerTarget.physGrabber.grabbedPhysGrabObject == tonguePhysObjectTarget && !list.Contains(playerTarget.physGrabber))
		{
			list.Add(playerTarget.physGrabber);
		}
		foreach (PhysGrabber item in list)
		{
			if ((bool)item)
			{
				if (SemiFunc.IsMultiplayer())
				{
					item.OverrideGrabRelease(tonguePhysObjectTarget.photonView.ViewID);
				}
				else
				{
					item.ReleaseObject(tonguePhysObjectTarget.photonView.ViewID, 0.5f);
				}
			}
		}
	}

	private float TongueFlingRadius(Rigidbody _target)
	{
		float num = 0.1f;
		Vector3 worldCenterOfMass = _target.worldCenterOfMass;
		foreach (Collider physObjectThrowCollider in physObjectThrowColliders)
		{
			if ((bool)physObjectThrowCollider && physObjectThrowCollider.enabled && physObjectThrowCollider.gameObject.activeInHierarchy && !physObjectThrowCollider.isTrigger && !(physObjectThrowCollider.attachedRigidbody != _target))
			{
				num = Mathf.Max(num, (physObjectThrowCollider.bounds.center - worldCenterOfMass).magnitude + physObjectThrowCollider.bounds.extents.magnitude);
			}
		}
		return num + 0.2f;
	}

	private Bounds PhysObjectThrowPonyBounds(float _radius)
	{
		Bounds result = new Bounds(enemy.Rigidbody.rb.worldCenterOfMass, Vector3.one * 0.5f);
		if (lookUnderColliders == null)
		{
			lookUnderColliders = enemy.Rigidbody.GetComponentsInChildren<Collider>(includeInactive: true);
		}
		Collider[] array = lookUnderColliders;
		foreach (Collider collider in array)
		{
			if ((bool)collider && collider.enabled && collider.gameObject.activeInHierarchy && !collider.isTrigger)
			{
				result.Encapsulate(collider.bounds);
			}
		}
		result.Expand(_radius * 2f);
		return result;
	}

	private static bool PhysObjectThrowSegmentClear(Bounds _bounds, Vector3 _start, Vector3 _end)
	{
		if (_bounds.Contains(_start) || _bounds.Contains(_end))
		{
			return false;
		}
		Vector3 vector = _end - _start;
		if (!(vector.sqrMagnitude < 0.0001f) && _bounds.IntersectRay(new Ray(_start, vector.normalized), out var distance))
		{
			return distance > vector.magnitude;
		}
		return true;
	}

	private void TongueFlingStepPrepare(Rigidbody _target, Vector3 _anchor, Vector3 _direction, Vector3 _pullback, float _duration)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !enemy.HasNavMeshAgent || !enemy.HasRigidbody)
		{
			return;
		}
		NavMeshAgent agent = enemy.NavMeshAgent.Agent;
		if (!agent || !agent.enabled || !agent.isOnNavMesh || agent.isOnOffMeshLink)
		{
			return;
		}
		enemy.NavMeshAgent.ResetPath();
		enemy.NavMeshAgent.Stop(0.1f);
		Bounds bounds = PhysObjectThrowPonyBounds(TongueFlingRadius(_target));
		Vector3 vector = _target.worldCenterOfMass - _target.position;
		Vector3 vector2 = _anchor + vector + _pullback;
		Vector3 end = _anchor + vector + _direction * 3f;
		if (PhysObjectThrowSegmentClear(bounds, vector2, end))
		{
			return;
		}
		Vector3 vector3 = Vector3.Cross(Vector3.up, _direction).normalized;
		if (vector3.sqrMagnitude < 0.001f)
		{
			vector3 = base.transform.right;
		}
		if (Vector3.Dot(bounds.center - vector2, vector3) < 0f)
		{
			vector3 = -vector3;
		}
		float num = Mathf.Clamp(Mathf.Abs(vector3.x) * bounds.extents.x + Mathf.Abs(vector3.z) * bounds.extents.z + 0.3f - Mathf.Abs(Vector3.Dot(bounds.center - vector2, vector3)), 0.5f, 3f);
		for (int i = 0; i < 2; i++)
		{
			Vector3 vector4 = vector3 * ((i == 0) ? num : (0f - num));
			if (NavMesh.SamplePosition(agent.transform.position + vector4, out var hit, 0.4f, agent.areaMask) && !(Mathf.Abs(hit.position.y - agent.transform.position.y) > 0.4f) && !NavMesh.Raycast(agent.transform.position, hit.position, out var _, agent.areaMask) && BackKickPathClear(enemy.CenterTransform.position, enemy.CenterTransform.position + vector4))
			{
				physObjectThrowStepPosition = hit.position;
				physObjectThrowStepTimer = _duration;
				break;
			}
		}
	}

	private void PhysObjectThrowStepTick()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || physObjectThrowStepTimer <= 0f)
		{
			return;
		}
		physObjectThrowStepTimer = Mathf.Max(0f, physObjectThrowStepTimer - Time.deltaTime);
		if (!enemy.HasNavMeshAgent || !enemy.HasRigidbody || enemy.Rigidbody.grabbed || enemy.IsStunned() || (currentState != State.ThrowPhysObject && currentState != State.TongueRelease) || (currentState == State.ThrowPhysObject && physObjectThrowState == PhysObjectThrowState.Release) || (currentState == State.TongueRelease && (playerReleaseState == PlayerReleaseState.BeginRelease || playerReleaseState == PlayerReleaseState.Release)) || physObjectThrowStepTimer <= 0f)
		{
			PhysObjectThrowStepReset();
			return;
		}
		NavMeshAgent agent = enemy.NavMeshAgent.Agent;
		Vector3 vector = Vector3.ProjectOnPlane(physObjectThrowStepPosition - enemy.Rigidbody.rb.position, Vector3.up);
		if (!agent || !agent.enabled || !agent.isOnNavMesh || agent.isOnOffMeshLink || vector.magnitude < 0.15f || NavMesh.Raycast(agent.transform.position, physObjectThrowStepPosition, out var _, agent.areaMask) || !BackKickPathClear(enemy.CenterTransform.position, enemy.CenterTransform.position + vector))
		{
			PhysObjectThrowStepReset();
			return;
		}
		enemy.NavMeshAgent.SetDestination(physObjectThrowStepPosition);
		enemy.NavMeshAgent.OverrideAgent(3f, 15f, 0.1f);
		if (!CeilingActive)
		{
			enemy.Rigidbody.OverrideFollowPosition(0.1f, 3f);
		}
	}

	private void PhysObjectThrowStepReset()
	{
		physObjectThrowStepTimer = 0f;
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)enemy && enemy.HasNavMeshAgent)
		{
			enemy.NavMeshAgent.ResetPath();
			enemy.NavMeshAgent.Stop(0.1f);
		}
	}

	private Vector3 PhysObjectThrowDirection()
	{
		if (TonguePhysObjectTargetLost())
		{
			return base.transform.forward;
		}
		return TongueFlingDirection(tonguePhysObjectTarget.centerPoint);
	}

	private Vector3 TongueFlingDirection(Vector3 _position)
	{
		Vector3 vector = (((bool)enemy && enemy.HasRigidbody && (bool)enemy.Rigidbody) ? enemy.Rigidbody.transform.position : base.transform.position);
		Vector3 vector2 = _position - vector;
		vector2.y = 0f;
		if (vector2.sqrMagnitude < 0.0001f)
		{
			vector2 = base.transform.forward;
		}
		vector2.Normalize();
		float num = Mathf.Clamp(tonguePhysObjectThrowConeAngle, 0f, 89f);
		return (Quaternion.AngleAxis(UnityEngine.Random.Range(0f - num, num), Vector3.up) * vector2 + Vector3.up * Mathf.Max(0f, tonguePhysObjectThrowUp)).normalized;
	}

	private void ThrowTonguePhysObject()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && !TonguePhysObjectTargetLost())
		{
			tonguePhysObjectTarget.ResetMass();
			tonguePhysObjectTarget.ResetIndestructible();
			float num = Mathf.Min(tonguePhysObjectThrowForce * Mathf.Max(0.25f, tonguePhysObjectTarget.rb.mass), tonguePhysObjectThrowForceMax);
			Rigidbody rb = tonguePhysObjectTarget.rb;
			Vector3 vector = (physObjectThrowDirection = ((physObjectThrowDirection.sqrMagnitude > 0.001f) ? physObjectThrowDirection.normalized : PhysObjectThrowDirection()));
			Vector3 axis = PhysObjectMoveTorqueDirection(vector);
			rb.linearVelocity -= vector * Mathf.Min(0f, Vector3.Dot(rb.linearVelocity, vector));
			tonguePhysObjectTarget.rb.AddForce(physObjectThrowDirection * num, ForceMode.Impulse);
			TongueFlingReleaseRotation(tonguePhysObjectTarget.rb, axis);
			TongueFlingSound();
		}
	}

	private void ReleaseGrabbedPlayer()
	{
		playerHoldOverrideTimer = 0f;
		playerHoldOverrideHeight = 0f;
	}

	private void LookUnderRigidbodyOverride()
	{
		if (!CeilingPhysicsActive && SemiFunc.IsMasterClientOrSingleplayer() && (bool)enemy && enemy.HasRigidbody && (bool)enemy.Rigidbody)
		{
			if (!suspension)
			{
				suspension = enemy.Rigidbody.GetComponent<EnemySnatcherSuspension>();
			}
			if ((bool)suspension)
			{
				suspension.OverrideBodyHeight(lookUnderHeight);
			}
			enemy.Rigidbody.OverrideFollowPosition(0.1f, 8f);
		}
	}

	private void MainAttackTimeoutToss()
	{
		if ((bool)playerTarget && !playerTarget.isDisabled && (bool)playerTarget.tumble && (bool)playerTarget.tumble.rb && TonguePlayerFlingReady())
		{
			PlayerReleaseImpulsePrepare();
		}
	}

	private void PlayerReleaseFinalFling()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && TonguePlayerFlingReady() && tonguePlayerThrowSequence != tongueAppliedSequence)
		{
			PlayerReleaseImpulsePrepare();
			PlayerReleaseImpulseApply();
			ReleaseGrabbedPlayer();
		}
	}

	private void PlayerReleaseImpulsePrepare()
	{
		if (!(playerReleaseImpulse.sqrMagnitude > 0.0001f) && (bool)playerTarget && !playerTarget.isDisabled && (bool)playerTarget.tumble && (bool)playerTarget.tumble.rb && SemiFunc.IsMasterClientOrSingleplayer() && TonguePlayerFlingReady() && tonguePlayerThrowSequence != tongueAppliedSequence)
		{
			Vector3 movement = TongueFlingDirection(PlayerPosition(playerTarget));
			playerReleaseImpulse = movement.normalized * Mathf.Max(0f, playerReleaseFlingForce);
			playerReleaseTorqueDirection = PhysObjectMoveTorqueDirection(movement);
		}
	}

	private void PlayerReleaseImpulseApply()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			playerReleaseImpulse = Vector3.zero;
		}
		else
		{
			if (playerReleaseImpulse.sqrMagnitude <= 0.0001f || tonguePlayerThrowSequence == tongueAppliedSequence)
			{
				return;
			}
			if ((bool)playerTarget && !playerTarget.isDisabled && (bool)playerTarget.tumble && (bool)playerTarget.tumble.rb && TonguePlayerFlingReady())
			{
				tonguePlayerThrowSequence = tongueAppliedSequence;
				Rigidbody rb = playerTarget.tumble.rb;
				Vector3 normalized = playerReleaseImpulse.normalized;
				if (!rb.isKinematic)
				{
					rb.linearVelocity -= normalized * Mathf.Min(0f, Vector3.Dot(rb.linearVelocity, normalized));
				}
				if (playerReleaseImpactHurtTime > 0f && playerReleaseImpactDamage > 0)
				{
					playerTarget.tumble.ImpactHurtSet(playerReleaseImpactHurtTime, playerReleaseImpactDamage);
				}
				playerTarget.tumble.OverrideDisableLookAtCamera(0.5f);
				playerTarget.tumble.TumbleForce(playerReleaseImpulse);
				TongueFlingReleaseRotation(rb, playerReleaseTorqueDirection);
				TongueFlingSound();
			}
			playerReleaseImpulse = Vector3.zero;
		}
	}

	private void PlayerEyesLogic()
	{
		if (currentState != State.Notice && currentState != State.Chase && currentState != State.LookUnder && currentState != State.TonguePullOut && currentState != State.TongueAttackTell && currentState != State.DefensiveGrabShake && currentState != State.Grab)
		{
			return;
		}
		foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
		{
			if ((base.transform.position - player.transform.position).sqrMagnitude < 64f)
			{
				SemiFunc.PlayerEyesOverride(player, enemy.Vision.VisionTransform.position, 0.1f, base.gameObject);
			}
		}
	}

	internal void GallopHurtTick()
	{
		if (!base.isActiveAndEnabled)
		{
			return;
		}
		float num = GallopHurtSpeed();
		bool flag = num >= Mathf.Max(0.1f, gallopHurtMinSpeed);
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			bool flag2 = flag;
			if (flag2 != gallopHurtActive)
			{
				if (SemiFunc.IsMultiplayer())
				{
					base.photonView.RPC("GallopHurtRPC", RpcTarget.All, flag2);
				}
				else
				{
					GallopHurtRPC(flag2);
				}
			}
		}
		if (!gallopHurtActive || !flag)
		{
			if ((bool)gallopHurtCollider && gallopHurtCollider.gameObject.activeSelf)
			{
				gallopHurtCollider.gameObject.SetActive(value: false);
			}
			return;
		}
		GallopHurtSetup();
		Transform transform = enemy.Rigidbody.transform;
		Vector3 normalized = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
		gallopHurtCollider.transform.SetPositionAndRotation(transform.TransformPoint(gallopHurtCenter), Quaternion.LookRotation(normalized, Vector3.up));
		gallopHurtBox.size = new Vector3(Mathf.Max(0.1f, gallopHurtSize.x), Mathf.Max(0.1f, gallopHurtSize.y), Mathf.Max(0.1f, gallopHurtSize.z));
		float num2 = num * Mathf.Max(1f, gallopHurtForceMultiplier);
		gallopHurtCollider.horizontalVerticalHitForce = new Vector2(1f, Mathf.Clamp01(gallopHurtLift)).normalized * num2;
		gallopHurtCollider.playerTumbleForce = num2;
		gallopHurtCollider.physHitForce = num2;
		gallopHurtCollider.enemyHitForce = num2;
		gallopHurtCollider.timer = 0.1f;
		if (!gallopHurtCollider.gameObject.activeSelf)
		{
			gallopHurtCollider.gameObject.SetActive(value: true);
		}
	}

	private float GallopHurtSpeed()
	{
		if (!LevelGenerator.Instance || !LevelGenerator.Instance.Generated || !enemy || !enemy.HasRigidbody || !snatcherVisuals)
		{
			return 0f;
		}
		if (DeathActive || currentState == State.Spawn || currentState == State.Death || currentState == State.Despawn || currentState == State.Stun || currentState == State.StunEnd || JumpStateActive() || CeilingPhysicsActive || RearingGaitActive || BackKickActive || FrontPunchActive || enemy.IsStunned() || enemy.FreezeTimer > 0f || enemy.Rigidbody.frozen || enemy.Rigidbody.grabbed || enemy.TeleportedTimer > 0f || snatcherVisuals.TeleportVisualActive() || snatcherVisuals.RunLoopMovementWeight() < 0.5f)
		{
			return 0f;
		}
		FakeVelocities fakeVelocitiesFront = snatcherVisuals.fakeVelocitiesFront;
		FakeVelocities fakeVelocitiesBack = snatcherVisuals.fakeVelocitiesBack;
		if (!fakeVelocitiesFront || !fakeVelocitiesBack || !fakeVelocitiesFront.isActiveAndEnabled || !fakeVelocitiesBack.isActiveAndEnabled)
		{
			return 0f;
		}
		Vector3 lhs = Vector3.ProjectOnPlane((fakeVelocitiesFront.velocity + fakeVelocitiesBack.velocity) * 0.5f, Vector3.up);
		Vector3 vector = Vector3.ProjectOnPlane(enemy.Rigidbody.transform.forward, Vector3.up);
		if (vector.sqrMagnitude < 0.0001f)
		{
			return 0f;
		}
		float f = Vector3.Dot(lhs, vector.normalized);
		if (float.IsNaN(f) || float.IsInfinity(f))
		{
			return 0f;
		}
		return Mathf.Max(0f, f);
	}

	[PunRPC]
	private void GallopHurtRPC(bool _active, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && base.isActiveAndEnabled && gallopHurtActive != _active)
		{
			gallopHurtActive = _active;
			if (!_active && (bool)gallopHurtCollider)
			{
				gallopHurtCollider.gameObject.SetActive(value: false);
			}
		}
	}

	private void GallopHurtSetup()
	{
		if (!gallopHurtCollider)
		{
			GameObject gameObject = new GameObject("Snatcher Gallop Hurt Collider");
			gameObject.SetActive(value: false);
			gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
			gameObject.transform.SetParent(base.transform, worldPositionStays: false);
			gallopHurtBox = gameObject.AddComponent<BoxCollider>();
			gallopHurtBox.isTrigger = true;
			gallopHurtCollider = gameObject.AddComponent<HurtCollider>();
			gallopHurtCollider.keepHitCooldownsOnDisable = true;
			gallopHurtCollider.playerLogic = true;
			gallopHurtCollider.playerKill = false;
			gallopHurtCollider.playerDamage = 5;
			gallopHurtCollider.playerDamageCooldown = 1f;
			gallopHurtCollider.playerRayCast = true;
			gallopHurtCollider.playerTumbleTime = 1f;
			gallopHurtCollider.playerTumbleTorque = 1f;
			gallopHurtCollider.playerTumbleTorqueAxis = HurtCollider.TorqueAxis.right;
			gallopHurtCollider.physLogic = true;
			gallopHurtCollider.physDestroy = false;
			gallopHurtCollider.physHingeDestroy = false;
			gallopHurtCollider.physHingeBreak = false;
			gallopHurtCollider.physReleaseGrab = true;
			gallopHurtCollider.physImpact = HurtCollider.BreakImpact.Light;
			gallopHurtCollider.physDamageCooldown = 1f;
			gallopHurtCollider.physRayCast = true;
			gallopHurtCollider.physHitTorque = 1f;
			gallopHurtCollider.enemyLogic = true;
			gallopHurtCollider.enemyHost = enemy;
			gallopHurtCollider.enemyKill = false;
			gallopHurtCollider.enemyStun = true;
			gallopHurtCollider.enemyStunType = EnemyType.Medium;
			gallopHurtCollider.enemyStunTime = 1f;
			gallopHurtCollider.enemyFreezeTime = 0f;
			gallopHurtCollider.enemyImpact = HurtCollider.BreakImpact.None;
			gallopHurtCollider.enemyDamage = 5;
			gallopHurtCollider.enemyDamageCooldown = 1f;
			gallopHurtCollider.enemyRayCast = true;
			gallopHurtCollider.enemyHitTorque = 1f;
			gallopHurtCollider.hitSpread = 45f;
			gallopHurtCollider.hasTimer = true;
			gallopHurtCollider.timer = 0.1f;
			gallopHurtCollider.destroyOnTimerEnd = false;
			if ((bool)enemy.Rigidbody.physGrabObject)
			{
				gallopHurtCollider.ignoreObjects.Add(enemy.Rigidbody.physGrabObject);
			}
		}
	}

	private void GallopHurtReset()
	{
		gallopHurtActive = false;
		if ((bool)gallopHurtCollider)
		{
			gallopHurtCollider.gameObject.SetActive(value: false);
			UnityEngine.Object.Destroy(gallopHurtCollider.gameObject);
		}
		gallopHurtCollider = null;
		gallopHurtBox = null;
	}

	private void RotationSpringApply()
	{
		float num = (TongueAttackTellActive ? Mathf.Max(1f, tongueAttackTellBodyTurnMultiplier) : (JumpStateActive() ? Mathf.Max(1f, jumpTurnMultiplier) : ((currentState == State.RiderPanic) ? Mathf.Max(1f, riderPanicTurnMultiplier) : ((currentState == State.Frustrated) ? Mathf.Max(1f, frustratedTurnMultiplier) : ((currentState == State.BackKickTurn) ? Mathf.Max(1f, backKickTurnMultiplier) : wideTurnScale)))));
		rotationSpring.speed = rotationSpringSpeedBase * num;
		base.transform.rotation = SemiFunc.SpringQuaternionGet(rotationSpring, rotationTarget);
	}

	private void HorseMovementTick()
	{
		float num = MovementAlignmentAngle();
		WideTurnLogic(num);
		float target = Mathf.Lerp(Mathf.Clamp01((currentState == State.RiderPanic) ? riderPanicAlignmentFloor : ((currentState == State.Frustrated) ? frustratedAlignmentFloor : turnHoldSpeedScale)), 1f, Mathf.InverseLerp(Mathf.Max(turnHoldAngle, turnFreeAngle + 1f), turnFreeAngle, num));
		float smoothTime = ((currentState == State.RiderPanic || currentState == State.Frustrated) ? 0.06f : 0.15f);
		turnAlignmentScale = Mathf.SmoothDamp(turnAlignmentScale, target, ref turnAlignmentVelocity, smoothTime, float.PositiveInfinity, Time.deltaTime);
	}

	private float MovementAlignmentAngle()
	{
		Vector3 vector = ((chaseDirectMoveTimer > 0f) ? (chaseDirectDestination - enemy.Rigidbody.transform.position) : (enemy.HasNavMeshAgent ? enemy.NavMeshAgent.AgentVelocity : Vector3.zero));
		vector.y = 0f;
		if (vector.sqrMagnitude > 0.0025f)
		{
			return Mathf.Abs(Mathf.DeltaAngle(base.transform.eulerAngles.y, Mathf.Atan2(vector.x, vector.z) * 57.29578f));
		}
		return Mathf.Abs(Mathf.DeltaAngle(base.transform.eulerAngles.y, rotationTarget.eulerAngles.y));
	}

	private void WideTurnLogic(float _headingError)
	{
		if (_headingError <= Mathf.Max(5f, turnFreeAngle))
		{
			wideTurnRollWindowTimer = 0.25f;
			wideTurnScale = Mathf.MoveTowards(wideTurnScale, 1f, Time.deltaTime * 1.5f);
		}
		else if (!(wideTurnRollWindowTimer <= 0f))
		{
			wideTurnRollWindowTimer = 0f;
			if (!(_headingError < Mathf.Max(wideTurnMinAngle, turnFreeAngle + 5f)) && !(UnityEngine.Random.value >= wideTurnChance))
			{
				wideTurnScale = Mathf.Lerp(wideTurnRotationScale, 1f, UnityEngine.Random.value * 0.5f);
			}
		}
	}

	private void HorseAgentSpeedApply()
	{
		if (enemy.HasNavMeshAgent && !(enemy.NavMeshAgent.Agent == null))
		{
			NavMeshAgent agent = enemy.NavMeshAgent.Agent;
			if (!Mathf.Approximately(agent.speed, horseScaledAgentSpeed))
			{
				horseAgentSpeedRaw = agent.speed;
			}
			float t = (snatcherVisuals ? snatcherVisuals.GallopMovementWeight() : 0f);
			float target = Mathf.Lerp(1f, Mathf.Max(1f, gallopMovementSpeedMultiplier) * 0.8f, t);
			horseGallopSpeedScale = Mathf.SmoothDamp(horseGallopSpeedScale, target, ref horseGallopSpeedScaleVelocity, Mathf.Max(0.01f, gallopMovementSpeedSmoothTime));
			horseScaledAgentSpeed = horseAgentSpeedRaw * Mathf.Clamp01(turnAlignmentScale) * horseGallopSpeedScale;
			agent.speed = horseScaledAgentSpeed;
		}
	}

	private void RotationTrackPlayer()
	{
		if ((bool)playerTarget && !(Vector3.Distance(playerTarget.transform.position, base.transform.position) <= 0.1f))
		{
			rotationTarget = Quaternion.LookRotation(playerTarget.transform.position - base.transform.position);
			rotationTarget = Quaternion.Euler(0f, rotationTarget.eulerAngles.y, 0f);
		}
	}

	private void RotationTrackDiscoverPosition()
	{
		Vector3 forward = discoverLookPosition - base.transform.position;
		if (!(forward.magnitude <= 0.1f))
		{
			rotationTarget = Quaternion.LookRotation(forward);
			rotationTarget = Quaternion.Euler(0f, rotationTarget.eulerAngles.y, 0f);
		}
	}

	private void RotationTrackVelocity()
	{
		if (enemy.HasNavMeshAgent && !(enemy.NavMeshAgent.AgentVelocity.magnitude <= 0.1f))
		{
			rotationTarget = Quaternion.LookRotation(enemy.NavMeshAgent.AgentVelocity.normalized);
			rotationTarget = Quaternion.Euler(0f, rotationTarget.eulerAngles.y, 0f);
		}
	}

	private void RotationTrackPhysObject()
	{
		if (!TonguePhysObjectTargetLost())
		{
			Vector3 forward = tonguePhysObjectTarget.centerPoint - base.transform.position;
			if (!(forward.magnitude <= 0.1f))
			{
				rotationTarget = Quaternion.LookRotation(forward);
				rotationTarget = Quaternion.Euler(0f, rotationTarget.eulerAngles.y, 0f);
			}
		}
	}

	private void RotationTrackPoint(Vector3 _point)
	{
		Vector3 forward = _point - base.transform.position;
		if (!(forward.magnitude <= 0.1f))
		{
			rotationTarget = Quaternion.LookRotation(forward);
			rotationTarget = Quaternion.Euler(0f, rotationTarget.eulerAngles.y, 0f);
		}
	}

	internal Transform TongueGrabPoint()
	{
		TongueTargetResolve();
		if (tongueCommandState == TongueCommandState.Released)
		{
			return null;
		}
		if (!tongueTargetTransform || !TonguePointValid(tongueTargetTransform.position))
		{
			return null;
		}
		if (tongueTargetType == TongueTargetType.Player)
		{
			if (PlayerTargetLost() || !playerTarget.tumble)
			{
				return null;
			}
			return tongueTargetTransform;
		}
		if (tongueTargetType == TongueTargetType.PhysObject)
		{
			if (!tonguePhysObjectTarget || !tonguePhysObjectTarget.gameObject.activeInHierarchy)
			{
				return null;
			}
			if (!TonguePointValid(tonguePhysObjectTarget.centerPoint))
			{
				return null;
			}
			return tongueTargetTransform;
		}
		if (tongueTargetType == TongueTargetType.Point)
		{
			return TonguePointTarget();
		}
		return null;
	}

	internal PlayerAvatar TongueGrabPlayer()
	{
		TongueTargetResolve();
		if (tongueTargetType != TongueTargetType.Player || tongueCommandState == TongueCommandState.Released || PlayerTargetLost())
		{
			return null;
		}
		return playerTarget;
	}

	internal PhysGrabObject TongueGrabPhysObject()
	{
		TongueTargetResolve();
		if (tongueCommandState == TongueCommandState.Released || tongueTargetType != TongueTargetType.PhysObject || TonguePhysObjectTargetLost())
		{
			return null;
		}
		if (!TonguePointValid(tonguePhysObjectTarget.centerPoint) || !TonguePointValid(tonguePhysObjectTarget.transform.position))
		{
			return null;
		}
		return tonguePhysObjectTarget;
	}

	internal PhysGrabObject TongueCocoonPrewarmTarget()
	{
		if ((bool)tonguePhysObjectTarget)
		{
			return tonguePhysObjectTarget;
		}
		return null;
	}

	internal bool TongueAttachConfirmed()
	{
		if (tongueTargetType != TongueTargetType.None)
		{
			return tongueCommandState == TongueCommandState.Attached;
		}
		return false;
	}

	internal bool TonguePlayerCocoonReady()
	{
		TongueTargetResolve();
		if (tongueTargetType == TongueTargetType.Player && tongueCommandState == TongueCommandState.Attached && PlayerTumbleReady())
		{
			return playerTarget.tumble.tumbleSetTimer <= 0f;
		}
		return false;
	}

	internal bool TongueReleaseRequested()
	{
		if (tongueTargetType != TongueTargetType.None)
		{
			if (tongueCommandState != TongueCommandState.Releasing)
			{
				return tongueCommandState == TongueCommandState.Retracting;
			}
			return true;
		}
		return false;
	}

	private void TongueAttachConfirmLogic()
	{
		if (tongueCommandState != TongueCommandState.Shoot)
		{
			return;
		}
		if (tongueTargetType == TongueTargetType.Player)
		{
			if (PlayerTargetLost() || !TonguePlayerReached())
			{
				return;
			}
			PlayerTumbleForce();
			if (!PlayerTumbleReady() || !TonguePlayerAttached())
			{
				return;
			}
		}
		else if (tongueTargetType != TongueTargetType.PhysObject || !TonguePhysObjectGrabReady())
		{
			return;
		}
		TongueCommandConfirm();
		if (currentState == State.Grab)
		{
			MainAttackStart();
		}
	}

	private void TonguePlayerCaptureLogic()
	{
		if (tongueTargetType == TongueTargetType.Player && (tongueCommandState == TongueCommandState.Shoot || tongueCommandState == TongueCommandState.Attached) && !PlayerTargetLost() && TonguePlayerReached())
		{
			PlayerTumbleForce();
		}
	}

	internal void TonguePlayerContact(PlayerAvatar _player)
	{
		TongueTargetResolve();
		if (!_player || _player != playerTarget || !_player.tumble || tongueTargetType != TongueTargetType.Player || tongueAppliedSequence < 0 || (tongueCommandState != TongueCommandState.Shoot && tongueCommandState != TongueCommandState.Attached))
		{
			return;
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			tonguePlayerReachedSequence = tongueAppliedSequence;
			PlayerTumbleForce();
		}
		if (!_player.isLocal)
		{
			return;
		}
		if ((bool)_player.physGrabber)
		{
			_player.physGrabber.OverrideDisableSpecialGrabPowers();
		}
		if (tonguePlayerReachedReportSequence != tongueAppliedSequence)
		{
			tonguePlayerReachedReportSequence = tongueAppliedSequence;
			tonguePlayerReachedReportTimer = 0f;
		}
		if (!(tonguePlayerReachedReportTimer > 0f))
		{
			tonguePlayerReachedReportTimer = 0.25f;
			if (!_player.tumble.isTumbling)
			{
				_player.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
			}
			if (SemiFunc.IsMultiplayer() && !SemiFunc.IsMasterClient())
			{
				base.photonView.RPC("TonguePlayerReachedRPC", RpcTarget.MasterClient, tongueAppliedSequence, tongueTargetViewID);
			}
		}
	}

	private bool TongueWhipRetargetReady()
	{
		if (currentState == State.TongueDud && tongueTargetType == TongueTargetType.Point)
		{
			return tongueCommandState == TongueCommandState.Shoot;
		}
		return false;
	}

	private bool TongueCommandPlayer(PlayerAvatar _player)
	{
		if (CeilingTargetRetained() && _player != playerTarget)
		{
			return false;
		}
		if (!_player || _player.isDisabled || _player.deadSet || !_player.tumble || EnemyDirector.instance.debugNoVision.Contains(_player.steamID))
		{
			return false;
		}
		if (!TonguePointValid(PlayerPosition(_player)))
		{
			return false;
		}
		if ((tongueTargetType != TongueTargetType.None || tongueCommandState != TongueCommandState.Released) && !TongueWhipRetargetReady())
		{
			return false;
		}
		int viewID = 0;
		if (SemiFunc.IsMultiplayer())
		{
			if (!_player.photonView || _player.photonView.ViewID == 0)
			{
				return false;
			}
			viewID = _player.photonView.ViewID;
		}
		PlayerTargetAssign(_player);
		TongueCommandSend(TongueTargetType.Player, viewID, Vector3.zero);
		return true;
	}

	private bool TongueCommandPhysObject(PhysGrabObject _physGrabObject)
	{
		if (!_physGrabObject)
		{
			return false;
		}
		if (!TonguePointValid(_physGrabObject.centerPoint) || !TonguePointValid(_physGrabObject.transform.position))
		{
			return false;
		}
		if ((tongueTargetType != TongueTargetType.None || tongueCommandState != TongueCommandState.Released) && !TongueWhipRetargetReady())
		{
			return false;
		}
		int viewID = 0;
		if (SemiFunc.IsMultiplayer())
		{
			if (!_physGrabObject.photonView || _physGrabObject.photonView.ViewID == 0)
			{
				return false;
			}
			viewID = _physGrabObject.photonView.ViewID;
		}
		tonguePhysObjectTarget = _physGrabObject;
		TongueCommandSend(TongueTargetType.PhysObject, viewID, Vector3.zero);
		return true;
	}

	private static bool TonguePointValid(Vector3 _point)
	{
		float sqrMagnitude = _point.sqrMagnitude;
		if (sqrMagnitude > 0f)
		{
			return !float.IsInfinity(sqrMagnitude);
		}
		return false;
	}

	private bool TongueCommandPoint(Vector3 _point)
	{
		if (!TonguePointValid(_point))
		{
			return false;
		}
		if (tongueTargetType != TongueTargetType.None || tongueCommandState != TongueCommandState.Released)
		{
			return false;
		}
		tongueTargetPoint = _point;
		TongueCommandSend(TongueTargetType.Point, 0, _point);
		return true;
	}

	private void TongueCommandRelease()
	{
		if (tongueTargetType != TongueTargetType.None || tongueCommandState != TongueCommandState.Released)
		{
			PlayerReleaseFinalFling();
			TongueCommandSend(TongueTargetType.None, 0, Vector3.zero);
		}
	}

	private void TongueCommandSend(TongueTargetType _targetType, int _viewID, Vector3 _targetPoint)
	{
		tongueCommandSequence = Mathf.Max(tongueCommandSequence, tongueAppliedSequence) + 1;
		TongueCommandState tongueCommandState = ((_targetType != TongueTargetType.None) ? TongueCommandState.Shoot : TongueCommandState.Released);
		if (SemiFunc.IsMultiplayer())
		{
			base.photonView.RPC("TongueCommandRPC", RpcTarget.All, tongueCommandSequence, (int)_targetType, (int)tongueCommandState, _viewID, _targetPoint, true);
		}
		else
		{
			TongueCommandApply(tongueCommandSequence, _targetType, tongueCommandState, _viewID, _targetPoint, _playSound: true);
		}
	}

	private void TongueCommandConfirm()
	{
		if (tongueCommandState == TongueCommandState.Shoot)
		{
			if (tongueTargetType == TongueTargetType.Player)
			{
				tonguePlayerAttachedSequence = tongueAppliedSequence;
			}
			TongueCommandStateSend(TongueCommandState.Attached);
		}
	}

	private void TongueCommandBeginRelease()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && tongueTargetType != TongueTargetType.None && tongueCommandState != TongueCommandState.Released && tongueCommandState != TongueCommandState.Releasing && tongueCommandState != TongueCommandState.Retracting)
		{
			PlayerReleaseFinalFling();
			TongueCommandStateSend(TongueCommandState.Releasing);
		}
	}

	private void TongueCommandStateSend(TongueCommandState _commandState)
	{
		if (SemiFunc.IsMultiplayer())
		{
			base.photonView.RPC("TongueCommandRPC", RpcTarget.All, tongueAppliedSequence, (int)tongueTargetType, (int)_commandState, tongueTargetViewID, tongueTargetPoint, true);
		}
		else
		{
			TongueCommandApply(tongueAppliedSequence, tongueTargetType, _commandState, tongueTargetViewID, tongueTargetPoint, _playSound: true);
		}
	}

	private void TongueCommandSnapshot(Player _player)
	{
		if (_player != null && SemiFunc.IsMultiplayer())
		{
			base.photonView.RPC("TongueCommandRPC", _player, tongueAppliedSequence, (int)tongueTargetType, (int)tongueCommandState, tongueTargetViewID, tongueTargetPoint, false);
		}
	}

	private void TongueCommandApply(int _sequence, TongueTargetType _targetType, TongueCommandState _commandState, int _viewID, Vector3 _targetPoint, bool _playSound)
	{
		if ((_targetType == TongueTargetType.Point && !TonguePointValid(_targetPoint)) || _sequence < tongueAppliedSequence)
		{
			return;
		}
		if (_sequence == tongueAppliedSequence)
		{
			if (tongueTargetType == _targetType && tongueTargetViewID == _viewID && (_targetType != TongueTargetType.Point || !(tongueTargetPoint != _targetPoint)) && _commandState > tongueCommandState)
			{
				tongueCommandState = _commandState;
				if (_commandState != TongueCommandState.Attached)
				{
					TongueFlingWaveReset();
				}
				if (_playSound)
				{
					TongueCommandSound(_commandState, _viewID);
				}
				if (tongueTargetType == TongueTargetType.Player && tongueCommandState == TongueCommandState.Attached)
				{
					tonguePlayerAttachedSequence = _sequence;
				}
			}
			return;
		}
		TongueFlingWaveReset();
		tongueAppliedSequence = _sequence;
		tongueCommandSequence = Mathf.Max(tongueCommandSequence, _sequence);
		tongueTargetType = _targetType;
		tongueCommandState = _commandState;
		if (tongueTargetType == TongueTargetType.Player && tongueCommandState == TongueCommandState.Shoot)
		{
			playerReleaseImpulse = Vector3.zero;
		}
		if (_playSound)
		{
			TongueCommandSound(_commandState, _viewID);
		}
		tongueTargetViewID = _viewID;
		tongueTargetPoint = _targetPoint;
		tongueTargetTransform = null;
		playerTumbleRetryTimer = 0f;
		playerTumbleOverrideTimer = 0f;
		tonguePlayerReachedSequence = -1;
		tonguePlayerReachedReportSequence = -1;
		tonguePlayerReachedReportTimer = 0f;
		if (tongueTargetType == TongueTargetType.Player && tongueCommandState == TongueCommandState.Attached)
		{
			tonguePlayerAttachedSequence = _sequence;
		}
		if (tongueTargetType == TongueTargetType.Player)
		{
			tonguePhysObjectTarget = null;
		}
		if (tongueTargetType == TongueTargetType.None)
		{
			TongueCommandResetTarget();
		}
		else
		{
			TongueTargetResolve();
		}
	}

	private void TongueCommandResetTarget()
	{
		tongueTargetViewID = 0;
		tongueTargetPoint = Vector3.zero;
		tongueTargetTransform = null;
		tonguePhysObjectTarget = null;
	}

	private void TongueTargetResolve()
	{
		if (tongueTargetType == TongueTargetType.None)
		{
			tongueTargetTransform = null;
		}
		else if (tongueTargetType == TongueTargetType.Player)
		{
			if (!TonguePlayerMatchesView(playerTarget))
			{
				PlayerTargetAssign(TonguePlayerFromViewID(tongueTargetViewID));
			}
			tongueTargetTransform = TonguePlayerTarget();
		}
		else if (tongueTargetType == TongueTargetType.Point)
		{
			tongueTargetTransform = TonguePointTarget();
		}
		else
		{
			if (!TonguePhysObjectMatchesView(tonguePhysObjectTarget))
			{
				tonguePhysObjectTarget = TonguePhysObjectFromViewID(tongueTargetViewID);
			}
			tongueTargetTransform = (tonguePhysObjectTarget ? tonguePhysObjectTarget.transform : null);
		}
	}

	private Transform TonguePlayerTarget()
	{
		if (!playerTarget || !playerTarget.tumble)
		{
			return null;
		}
		if (!tonguePlayerTargetTransform)
		{
			GameObject gameObject = new GameObject("Snatcher Tongue Player Target");
			tonguePlayerTargetTransform = gameObject.transform;
		}
		if (!tonguePlayerTargetTransform.gameObject.activeSelf)
		{
			tonguePlayerTargetTransform.gameObject.SetActive(value: true);
		}
		if (tonguePlayerTargetTransform.parent != playerTarget.transform)
		{
			tonguePlayerTargetTransform.SetParent(playerTarget.transform, worldPositionStays: true);
		}
		tonguePlayerTargetTransform.position = PlayerPosition(playerTarget);
		tonguePlayerTargetTransform.rotation = (playerTarget.tumble.isTumbling ? playerTarget.tumble.transform.rotation : playerTarget.transform.rotation);
		return tonguePlayerTargetTransform;
	}

	private bool TonguePlayerMatchesView(PlayerAvatar _player)
	{
		if (!_player)
		{
			return false;
		}
		if (tongueTargetViewID == 0)
		{
			return true;
		}
		if ((bool)_player.photonView)
		{
			return _player.photonView.ViewID == tongueTargetViewID;
		}
		return false;
	}

	private PlayerAvatar TonguePlayerFromViewID(int _viewID)
	{
		if (_viewID == 0)
		{
			return playerTarget;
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

	private bool TonguePhysObjectMatchesView(PhysGrabObject _physGrabObject)
	{
		if (!_physGrabObject)
		{
			return false;
		}
		if (tongueTargetViewID == 0)
		{
			return true;
		}
		if ((bool)_physGrabObject.photonView)
		{
			return _physGrabObject.photonView.ViewID == tongueTargetViewID;
		}
		return false;
	}

	private PhysGrabObject TonguePhysObjectFromViewID(int _viewID)
	{
		if (_viewID == 0)
		{
			return tonguePhysObjectTarget;
		}
		PhotonView photonView = PhotonView.Find(_viewID);
		if (!photonView)
		{
			return null;
		}
		PhysGrabObject physGrabObject = photonView.GetComponent<PhysGrabObject>();
		if (!physGrabObject)
		{
			physGrabObject = photonView.GetComponentInParent<PhysGrabObject>();
		}
		if (!physGrabObject)
		{
			physGrabObject = photonView.GetComponentInChildren<PhysGrabObject>();
		}
		return physGrabObject;
	}

	private Transform TonguePointTarget()
	{
		if (!TonguePointValid(tongueTargetPoint))
		{
			return null;
		}
		if (!tonguePointTargetTransform)
		{
			GameObject gameObject = new GameObject("Tongue Dud Target");
			tonguePointTargetTransform = gameObject.transform;
		}
		if (!tonguePointTargetTransform.gameObject.activeSelf)
		{
			tonguePointTargetTransform.gameObject.SetActive(value: true);
		}
		tonguePointTargetTransform.position = tongueTargetPoint;
		return tonguePointTargetTransform;
	}

	private void TongueTargetStore(Transform _target)
	{
		if ((bool)_target)
		{
			_target.SetParent(base.transform, worldPositionStays: false);
			_target.gameObject.SetActive(value: false);
		}
	}

	private void TongueTargetHide(Transform _target)
	{
		if ((bool)_target)
		{
			_target.gameObject.SetActive(value: false);
		}
	}

	private bool TongueStateActive(State _state)
	{
		if (_state != State.TonguePullOut && _state != State.Grab && _state != State.FindNearbyValuable && _state != State.SnatchPlayerToPoint && _state != State.SnatchFinish && _state != State.DefensiveGrabShake && _state != State.TongueRelease && _state != State.DisarmPlayerItem && _state != State.DisarmPlayerItemHold && _state != State.DisarmPlayerItemRelease && _state != State.GrabPhysObject && _state != State.GrabPhysObjectHold && _state != State.GrabPhysObjectRelease && _state != State.ThrowPhysObject)
		{
			return _state == State.TongueDud;
		}
		return true;
	}

	private bool TongueTerminalReleaseBlocks(State _state)
	{
		if (!TongueStateActive(currentState))
		{
			return false;
		}
		if (_state == State.TongueRelease)
		{
			return false;
		}
		if (tongueReleaseNextState == State.Despawn || tonguePhysObjectReleaseNextState == State.Despawn)
		{
			return _state != State.Despawn;
		}
		if ((tongueReleaseNextState == State.Death || tonguePhysObjectReleaseNextState == State.Death) && _state != State.Death)
		{
			return _state != State.Despawn;
		}
		return false;
	}

	private bool TongueTerminalState(State _state)
	{
		if (_state != State.Death)
		{
			return _state == State.Despawn;
		}
		return true;
	}

	private bool TonguePlayerState(State _state)
	{
		if (_state != State.TonguePullOut && _state != State.Grab && _state != State.FindNearbyValuable && _state != State.SnatchPlayerToPoint && _state != State.SnatchFinish)
		{
			return _state == State.DefensiveGrabShake;
		}
		return true;
	}

	private bool TonguePlayerReleaseRedirect(State _nextState)
	{
		if (!TonguePlayerState(currentState))
		{
			return false;
		}
		if (TonguePlayerState(_nextState) || _nextState == State.TongueRelease)
		{
			return false;
		}
		if (tongueTargetType != TongueTargetType.Player)
		{
			return false;
		}
		if (tongueCommandState == TongueCommandState.Released)
		{
			return false;
		}
		return true;
	}

	private bool TonguePhysObjectState(State _state)
	{
		if (_state != State.DisarmPlayerItem && _state != State.DisarmPlayerItemHold && _state != State.DisarmPlayerItemRelease && _state != State.GrabPhysObject && _state != State.GrabPhysObjectHold)
		{
			return _state == State.GrabPhysObjectRelease;
		}
		return true;
	}

	private bool TonguePhysObjectDisarmState(State _state)
	{
		if (_state != State.DisarmPlayerItem && _state != State.DisarmPlayerItemHold)
		{
			return _state == State.DisarmPlayerItemRelease;
		}
		return true;
	}

	private bool TonguePhysObjectReleaseRedirect(State _nextState, out State _releaseState)
	{
		_releaseState = currentState;
		if (!TonguePhysObjectState(currentState))
		{
			return false;
		}
		if (TonguePhysObjectState(_nextState) || _nextState == State.ThrowPhysObject)
		{
			return false;
		}
		if (_nextState == State.TongueRelease && tongueCommandState == TongueCommandState.Retracting)
		{
			return false;
		}
		if (TonguePhysObjectTargetLost())
		{
			if (tongueTargetType != TongueTargetType.PhysObject || tongueCommandState == TongueCommandState.Released)
			{
				return false;
			}
			_releaseState = State.TongueRelease;
			return true;
		}
		_releaseState = (TonguePhysObjectDisarmState(currentState) ? State.DisarmPlayerItemRelease : State.GrabPhysObjectRelease);
		return true;
	}

	private bool TonguePlayerAttached()
	{
		if (!PlayerTumbleReady())
		{
			return false;
		}
		TongueTargetResolve();
		if ((bool)tongueTargetTransform && (bool)snatcherVisuals)
		{
			return snatcherVisuals.TongueAttachedTo(tongueTargetTransform);
		}
		return false;
	}

	private bool TonguePlayerReached()
	{
		if (!playerTarget || !playerTarget.tumble)
		{
			return false;
		}
		if (tongueTargetType == TongueTargetType.Player && tonguePlayerReachedSequence == tongueAppliedSequence)
		{
			return true;
		}
		TongueTargetResolve();
		if ((bool)tongueTargetTransform && (bool)snatcherVisuals)
		{
			return snatcherVisuals.TongueReached(tongueTargetTransform);
		}
		return false;
	}

	private bool TonguePointReached()
	{
		if (tongueTargetType != TongueTargetType.Point)
		{
			return false;
		}
		Transform target = TonguePointTarget();
		if ((bool)snatcherVisuals)
		{
			return snatcherVisuals.TongueReached(target);
		}
		return false;
	}

	private bool TonguePlayerFlingReady()
	{
		if (PlayerTumbleReady() && (bool)playerTarget.tumble.rb && tongueTargetType == TongueTargetType.Player && tongueAppliedSequence >= 0 && tonguePlayerAttachedSequence == tongueAppliedSequence)
		{
			if (tongueCommandState != TongueCommandState.Attached)
			{
				return tongueCommandState == TongueCommandState.Releasing;
			}
			return true;
		}
		return false;
	}

	internal bool PlayerCocoonHeld(PlayerAvatar _player)
	{
		if (base.isActiveAndEnabled && !DeathActive && _player == playerTarget && tongueTargetType == TongueTargetType.Player && tongueCommandState != TongueCommandState.Released)
		{
			return TonguePlayerHoldActive();
		}
		return false;
	}

	private bool TonguePlayerHoldActive()
	{
		if (tonguePlayerThrowSequence == tongueAppliedSequence)
		{
			return false;
		}
		if (PlayerReleaseMotionActive())
		{
			return TonguePlayerFlingReady();
		}
		if (TonguePlayerAttached())
		{
			return true;
		}
		if (currentState != State.TongueRelease)
		{
			return false;
		}
		if (tongueTargetType != TongueTargetType.Player)
		{
			return false;
		}
		if (tonguePlayerAttachedSequence != tongueAppliedSequence)
		{
			return false;
		}
		if (tongueCommandState != TongueCommandState.Attached && tongueCommandState != TongueCommandState.Releasing)
		{
			return false;
		}
		return !TonguePlayerReleaseReady();
	}

	private bool TonguePhysObjectHoldActive()
	{
		if (currentState == State.ThrowPhysObject)
		{
			if (physObjectThrowState == PhysObjectThrowState.Release || tongueTargetType != TongueTargetType.PhysObject || tongueCommandState != TongueCommandState.Attached || tongueAppliedSequence < 0 || TonguePhysObjectTargetLost())
			{
				return false;
			}
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				return tonguePhysObjectWrapReadySequence == tongueAppliedSequence;
			}
			return true;
		}
		if (currentState == State.GrabPhysObjectRelease || currentState == State.DisarmPlayerItemRelease || currentState == State.TongueRelease)
		{
			if (tongueTargetType == TongueTargetType.PhysObject && tongueCommandState != TongueCommandState.Released && tongueCommandState != TongueCommandState.Retracting && tonguePhysObjectWrapReadySequence == tongueAppliedSequence)
			{
				return !TonguePhysObjectReleaseReady();
			}
			return false;
		}
		return TonguePhysObjectGrabReady();
	}

	private bool TonguePhysObjectWrapped()
	{
		if (TonguePhysObjectTargetLost())
		{
			return false;
		}
		if ((bool)snatcherVisuals)
		{
			return snatcherVisuals.TongueWrappedAround(tonguePhysObjectTarget);
		}
		return false;
	}

	private bool TonguePhysObjectRetracted()
	{
		if (!snatcherVisuals)
		{
			return true;
		}
		if (TonguePhysObjectTargetLost())
		{
			return snatcherVisuals.TongueFullyRetracted();
		}
		if ((bool)snatcherVisuals)
		{
			return snatcherVisuals.TongueFullyRetractedFrom(tonguePhysObjectTarget);
		}
		return false;
	}

	private bool TonguePhysObjectUnwrapped()
	{
		if (!snatcherVisuals)
		{
			return true;
		}
		if (TonguePhysObjectTargetLost())
		{
			return snatcherVisuals.TongueUnwrapped();
		}
		return snatcherVisuals.TongueUnwrappedFrom(tonguePhysObjectTarget);
	}

	private void TonguePhysObjectWrapReadyLogic()
	{
		if (!TonguePhysObjectWrapped())
		{
			return;
		}
		if (!SemiFunc.IsMultiplayer())
		{
			tonguePhysObjectWrapReadySequence = tongueAppliedSequence;
		}
		else if (currentState != State.DisarmPlayerItem)
		{
			if (SemiFunc.IsMasterClient())
			{
				tonguePhysObjectWrapReadySequence = tongueAppliedSequence;
			}
		}
		else
		{
			if (!playerTarget || !playerTarget.isLocal)
			{
				return;
			}
			if (SemiFunc.IsMasterClient())
			{
				tonguePhysObjectWrapReadySequence = tongueAppliedSequence;
				return;
			}
			if (tonguePhysObjectWrapReportSequence != tongueAppliedSequence)
			{
				tonguePhysObjectWrapReportSequence = tongueAppliedSequence;
				tonguePhysObjectWrapReportTimer = 0f;
			}
			if (!(tonguePhysObjectWrapReportTimer > 0f))
			{
				tonguePhysObjectWrapReportTimer = 0.25f;
				base.photonView.RPC("TonguePhysObjectWrapReadyRPC", RpcTarget.MasterClient, tongueAppliedSequence, tongueTargetViewID);
			}
		}
	}

	private bool TonguePhysObjectGrabReady()
	{
		if (!TonguePhysObjectWrapped())
		{
			return false;
		}
		if (!SemiFunc.IsMultiplayer() || !SemiFunc.IsMasterClient())
		{
			return true;
		}
		if (tongueAppliedSequence >= 0)
		{
			return tonguePhysObjectWrapReadySequence == tongueAppliedSequence;
		}
		return false;
	}

	private void TonguePhysObjectUnwrapReadyLogic()
	{
		if (!TonguePhysObjectUnwrapped())
		{
			return;
		}
		if (!SemiFunc.IsMultiplayer())
		{
			tonguePhysObjectUnwrapReadySequence = tongueAppliedSequence;
		}
		else if (tonguePhysObjectDisarmSequence != tongueAppliedSequence)
		{
			if (SemiFunc.IsMasterClient())
			{
				tonguePhysObjectUnwrapReadySequence = tongueAppliedSequence;
			}
		}
		else if (!playerTarget || playerTarget.isDisabled)
		{
			if (SemiFunc.IsMasterClient())
			{
				tonguePhysObjectUnwrapReadySequence = tongueAppliedSequence;
			}
		}
		else
		{
			if (!playerTarget.isLocal)
			{
				return;
			}
			if (SemiFunc.IsMasterClient())
			{
				tonguePhysObjectUnwrapReadySequence = tongueAppliedSequence;
				return;
			}
			if (tonguePhysObjectUnwrapReportSequence != tongueAppliedSequence)
			{
				tonguePhysObjectUnwrapReportSequence = tongueAppliedSequence;
				tonguePhysObjectUnwrapReportTimer = 0f;
			}
			if (!(tonguePhysObjectUnwrapReportTimer > 0f))
			{
				tonguePhysObjectUnwrapReportTimer = 0.25f;
				base.photonView.RPC("TonguePhysObjectUnwrapReadyRPC", RpcTarget.MasterClient, tongueAppliedSequence, tongueTargetViewID);
			}
		}
	}

	private bool TonguePhysObjectReleaseReady()
	{
		if (stateTimerMax > 0f && stateTimer >= stateTimerMax)
		{
			return true;
		}
		if (!TonguePhysObjectUnwrapped())
		{
			return false;
		}
		if (!SemiFunc.IsMultiplayer() || !SemiFunc.IsMasterClient())
		{
			return true;
		}
		if (tongueAppliedSequence >= 0)
		{
			return tonguePhysObjectUnwrapReadySequence == tongueAppliedSequence;
		}
		return false;
	}

	private bool TonguePlayerRetracted()
	{
		if (!snatcherVisuals)
		{
			return true;
		}
		if (!playerTarget || !playerTarget.tumble)
		{
			return snatcherVisuals.TongueFullyRetracted();
		}
		return snatcherVisuals.TongueFullyRetractedFrom(playerTarget);
	}

	private bool TonguePlayerUnwrapped()
	{
		if (!snatcherVisuals)
		{
			return true;
		}
		if (!playerTarget || !playerTarget.tumble)
		{
			return snatcherVisuals.TongueUnwrapped();
		}
		return snatcherVisuals.TongueUnwrappedFrom(playerTarget);
	}

	private void TonguePlayerUnwrapReadyLogic()
	{
		if (!TonguePlayerUnwrapped())
		{
			return;
		}
		if (!SemiFunc.IsMultiplayer())
		{
			tonguePlayerUnwrapReadySequence = tongueAppliedSequence;
		}
		else if (!playerTarget || playerTarget.isDisabled)
		{
			if (SemiFunc.IsMasterClient())
			{
				tonguePlayerUnwrapReadySequence = tongueAppliedSequence;
			}
		}
		else
		{
			if (!playerTarget.isLocal)
			{
				return;
			}
			if (SemiFunc.IsMasterClient())
			{
				tonguePlayerUnwrapReadySequence = tongueAppliedSequence;
				return;
			}
			if (tonguePlayerUnwrapReportSequence != tongueAppliedSequence)
			{
				tonguePlayerUnwrapReportSequence = tongueAppliedSequence;
				tonguePlayerUnwrapReportTimer = 0f;
			}
			if (!(tonguePlayerUnwrapReportTimer > 0f))
			{
				tonguePlayerUnwrapReportTimer = 0.25f;
				base.photonView.RPC("TonguePlayerUnwrapReadyRPC", RpcTarget.MasterClient, tongueAppliedSequence, tongueTargetViewID);
			}
		}
	}

	private bool TonguePlayerReleaseReady()
	{
		if (stateTimerMax > 0f && stateTimer >= stateTimerMax)
		{
			return true;
		}
		if (!TonguePlayerUnwrapped())
		{
			return false;
		}
		if (!SemiFunc.IsMultiplayer() || !SemiFunc.IsMasterClient())
		{
			return true;
		}
		if (!playerTarget || playerTarget.isDisabled)
		{
			return true;
		}
		if (tongueAppliedSequence >= 0)
		{
			return tonguePlayerUnwrapReadySequence == tongueAppliedSequence;
		}
		return false;
	}

	private bool TongueUnwrapReady()
	{
		if (stateTimerMax > 0f && stateTimer >= stateTimerMax)
		{
			return true;
		}
		if (tongueCommandState == TongueCommandState.Released || tongueCommandState == TongueCommandState.Retracting)
		{
			return true;
		}
		if (tongueTargetType == TongueTargetType.Player)
		{
			return TonguePlayerReleaseReady();
		}
		if (tongueTargetType == TongueTargetType.PhysObject)
		{
			return TonguePhysObjectReleaseReady();
		}
		return TongueUnwrapped();
	}

	private bool TongueReleaseRetracted()
	{
		if (tongueCommandState == TongueCommandState.Released)
		{
			return true;
		}
		if (tongueTargetType == TongueTargetType.Player)
		{
			return TonguePlayerRetracted();
		}
		if (tongueTargetType == TongueTargetType.PhysObject)
		{
			return TonguePhysObjectRetracted();
		}
		if ((bool)snatcherVisuals)
		{
			return snatcherVisuals.TongueFullyRetracted();
		}
		return true;
	}

	private bool TongueUnwrapped()
	{
		if ((bool)snatcherVisuals)
		{
			return snatcherVisuals.TongueUnwrapped();
		}
		return true;
	}

	private bool TongueAttackTellTargetLost()
	{
		if (tongueAttackTellTargetType == TongueTargetType.Player)
		{
			if (!playerTarget || playerTarget.isDisabled || playerTarget.deadSet || !playerTarget.tumble || EnemyDirector.instance.debugNoVision.Contains(playerTarget.steamID))
			{
				return true;
			}
			if (tongueAttackTellTargetViewID == 0)
			{
				return false;
			}
			if ((bool)playerTarget.photonView)
			{
				return playerTarget.photonView.ViewID != tongueAttackTellTargetViewID;
			}
			return true;
		}
		if (tongueAttackTellTargetType == TongueTargetType.PhysObject)
		{
			if (!tonguePhysObjectTarget || !tonguePhysObjectTarget.rb || tonguePhysObjectTarget.rb.isKinematic)
			{
				return true;
			}
			if (TonguePhysObjectEquipped(tonguePhysObjectTarget))
			{
				return true;
			}
			if (tongueAttackTellTargetViewID == 0)
			{
				return false;
			}
			if ((bool)tonguePhysObjectTarget.photonView)
			{
				return tonguePhysObjectTarget.photonView.ViewID != tongueAttackTellTargetViewID;
			}
			return true;
		}
		return true;
	}

	private void TongueAttackTellLaunch()
	{
		State state = tongueAttackTellNextState;
		TongueTargetType tongueTargetType = tongueAttackTellTargetType;
		PlayerAvatar player = playerTarget;
		PhysGrabObject physGrabObject = tonguePhysObjectTarget;
		int num = tongueAttackTellGrabIndex;
		TongueAttackTellReset();
		Transform transform = TongueOriginTransform();
		Vector3 vector = (transform ? transform.position : enemy.CenterTransform.position);
		Vector3 vector2 = ((tongueTargetType == TongueTargetType.Player) ? PlayerPosition(player) : (physGrabObject ? physGrabObject.centerPoint : (vector + base.transform.forward)));
		if (!TonguePointValid(vector2))
		{
			UpdateState(PursuitState());
			return;
		}
		Vector3 vector3 = vector2 - vector;
		float magnitude = vector3.magnitude;
		if (vector3.sqrMagnitude <= 0.0001f)
		{
			vector3 = (transform ? transform.forward : base.transform.forward);
		}
		vector3.Normalize();
		float num2 = ((tongueTargetType == TongueTargetType.Player || CeilingAttached) ? (magnitude + Mathf.Max(0f, tongueWhipPlayerOvershoot)) : Mathf.Max(0.1f, tongueWhipLength));
		num2 = Mathf.Min(num2, Mathf.Max(0.1f, tonguePhysObjectMaximumDistance));
		Vector3 vector4 = vector + vector3 * Mathf.Max(0.1f, num2);
		if (TongueAttackHit(vector, vector4, out var _hitType, out var _hitPoint, out var _, out var _hitPhysGrabObject, Mathf.Max(0f, tongueWhipRadius)) && (tongueTargetType != TongueTargetType.Player || _hitType == TongueHitType.Default))
		{
			vector4 = _hitPoint;
		}
		if (tongueTargetType == TongueTargetType.PhysObject && state == State.DisarmPlayerItem && magnitude <= num2 && (_hitType == TongueHitType.None || (_hitType == TongueHitType.PhysObject && _hitPhysGrabObject == physGrabObject)))
		{
			if (!SetStateGrabPhysObjectNow(physGrabObject, state))
			{
				UpdateState(PursuitState());
			}
			return;
		}
		if (!SetStateTongueDudNow(vector4))
		{
			UpdateState(PursuitState());
			return;
		}
		tongueWhipTargetType = tongueTargetType;
		tongueWhipNextState = state;
		tongueWhipPhysObjectTarget = physGrabObject;
		tongueWhipGrabIndex = num;
		tongueWhipOrigin = vector;
		tongueWhipDirection = vector3;
		tongueWhipDistance = Vector3.Distance(vector, vector4);
		tongueWhipPreviousDistance = 0f;
		if (tongueTargetType == TongueTargetType.Player)
		{
			mainAttackMissPendingTimer = TongueWhipDuration + Mathf.Max(0.1f, tongueDudTimeout) + 1f;
		}
	}

	private bool SetStateTonguePlayerNow(PlayerAvatar _player, State _state, int _grabIndex)
	{
		if (!LookUnderAttackActive(_player) && PlayerAttackCooldownActive(_player))
		{
			return false;
		}
		if (!CeilingActive && (LookUnderAttackActive(_player) || TonguePlayerUnderCover(_player)))
		{
			return SetStateTonguePullOut(_player, _state, _grabIndex);
		}
		switch (_state)
		{
		case State.Grab:
			return SetStateGrabNow(_grabIndex, _player);
		case State.DefensiveGrabShake:
			if (TongueCommandPlayer(_player))
			{
				UpdateState(State.DefensiveGrabShake);
				return true;
			}
			goto default;
		default:
			return false;
		}
	}

	private bool SetStateTonguePullOut(PlayerAvatar _player, State _nextState, int _grabIndex)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return false;
		}
		if (_nextState != State.Grab && _nextState != State.DefensiveGrabShake)
		{
			return false;
		}
		if (!TongueCommandPlayer(_player))
		{
			return false;
		}
		int num = (LookUnderAttackActive(_player) ? lookUnderAttackAttempts : (-1));
		if (SemiFunc.IsMultiplayer())
		{
			base.photonView.RPC("SetStateTonguePullOutRPC", RpcTarget.All, (int)_nextState, _grabIndex, num);
		}
		else
		{
			SetStateTonguePullOutRPC((int)_nextState, _grabIndex, num);
		}
		return true;
	}

	private bool SetStateTongueDudNow(Vector3 _point)
	{
		if (!TongueCommandPoint(_point))
		{
			return false;
		}
		UpdateState(State.TongueDud);
		return true;
	}

	private void TongueAttackTellReset()
	{
		tongueAttackTellNextState = State.Idle;
		tongueAttackTellTargetType = TongueTargetType.None;
		tongueAttackTellTargetViewID = 0;
		tongueAttackTellGrabIndex = 0;
	}

	private bool TryGetHeldVisualLookPoint(out Vector3 _point)
	{
		_point = default;
		TongueTargetResolve();
		if (tongueTargetType == TongueTargetType.Player && (bool)playerTarget && !playerTarget.isDisabled && TonguePlayerHoldActive())
		{
			_point = PlayerPosition(playerTarget);
			return true;
		}
		if (tongueTargetType == TongueTargetType.PhysObject && !TonguePhysObjectTargetLost() && TonguePhysObjectHoldActive())
		{
			_point = tonguePhysObjectTarget.centerPoint;
			return true;
		}
		return false;
	}

	private bool TryGetNavigationLookPoint(out Vector3 _point)
	{
		_point = default;
		if (!enemy || !enemy.HasNavMeshAgent)
		{
			return false;
		}
		NavMeshAgent agent = enemy.NavMeshAgent.Agent;
		if (!agent || !agent.enabled || !agent.isOnNavMesh || !agent.hasPath || agent.pathPending)
		{
			return false;
		}
		Vector3 vector = ((CeilingPhysicsActive && enemy.HasRigidbody) ? enemy.Rigidbody.transform.up : Vector3.up);
		Vector3 vector2 = Vector3.ProjectOnPlane(agent.destination - base.transform.position, vector);
		if (vector2.sqrMagnitude <= 0.01f)
		{
			return false;
		}
		Vector3 vector3 = base.transform.position + vector;
		if ((bool)snatcherVisuals)
		{
			if ((bool)snatcherVisuals.faceBone)
			{
				vector3 = snatcherVisuals.faceBone.position;
			}
			else if ((bool)snatcherVisuals.headBone)
			{
				vector3 = snatcherVisuals.headBone.position;
			}
		}
		_point = vector3 + vector2.normalized * 5f;
		return true;
	}

	internal bool TryGetVisualLookPoint(out Vector3 _point)
	{
		_point = default;
		if (TryGetHeldVisualLookPoint(out _point))
		{
			return true;
		}
		if (currentState == State.TongueAttackTell)
		{
			if (tongueAttackTellTargetType == TongueTargetType.PhysObject && (bool)tonguePhysObjectTarget)
			{
				_point = tonguePhysObjectTarget.centerPoint;
				return true;
			}
			if (tongueAttackTellTargetType == TongueTargetType.Player && (bool)playerTarget && !playerTarget.isDisabled)
			{
				_point = playerTarget.PlayerVisionTarget.VisionTransform.position;
				return true;
			}
		}
		if (currentState == State.TongueRelease)
		{
			if (tongueTargetType == TongueTargetType.PhysObject && !TonguePhysObjectTargetLost())
			{
				_point = tonguePhysObjectTarget.centerPoint;
				return true;
			}
			if (tongueTargetType == TongueTargetType.Player && (bool)playerTarget && !playerTarget.isDisabled)
			{
				_point = playerTarget.PlayerVisionTarget.VisionTransform.position;
				return true;
			}
			if (tongueTargetType == TongueTargetType.Point)
			{
				_point = tongueTargetPoint;
				return true;
			}
		}
		switch (currentState)
		{
		case State.DiscoverPlayer:
			_point = discoverLookPosition;
			return (_point - base.transform.position).sqrMagnitude > 0.01f;
		case State.Notice:
		case State.Chase:
		case State.Grab:
		case State.LookUnder:
		case State.DefensiveGrabShake:
		case State.TongueReposition:
		case State.BackKickApproach:
		case State.FrontPunchTell:
		case State.FrontPunch:
		case State.FrontPunchRecover:
		case State.TonguePullOut:
			if ((bool)playerTarget && !playerTarget.isDisabled)
			{
				_point = playerTarget.PlayerVisionTarget.VisionTransform.position;
				return true;
			}
			break;
		case State.GrabPhysObject:
		case State.ThrowPhysObject:
		case State.DisarmPlayerItem:
		case State.GrabPhysObjectHold:
		case State.DisarmPlayerItemHold:
		case State.GrabPhysObjectRelease:
		case State.DisarmPlayerItemRelease:
			if (!TonguePhysObjectTargetLost())
			{
				_point = tonguePhysObjectTarget.centerPoint;
				return true;
			}
			break;
		case State.TongueDud:
			_point = tongueTargetPoint;
			return true;
		case State.JumpCharge:
		case State.Jump:
		case State.JumpLand:
			_point = jumpTargetPosition;
			return (_point - base.transform.position).sqrMagnitude > 0.01f;
		case State.RiderPanic:
		case State.Frustrated:
			if (currentState == State.Frustrated && (bool)playerTarget && !playerTarget.isDisabled)
			{
				_point = playerTarget.PlayerVisionTarget.VisionTransform.position;
				return true;
			}
			if (TryGetNavigationLookPoint(out _point))
			{
				return true;
			}
			_point = base.transform.position + base.transform.forward * 5f + Vector3.up;
			return true;
		case State.Roam:
		case State.Leave:
		case State.Search:
		case State.Investigate:
			if (CeilingAttached)
			{
				PlayerAvatar playerAvatar = null;
				if (!PlayerTargetLost())
				{
					playerAvatar = playerTarget;
				}
				else if (enemy.HasVision)
				{
					playerAvatar = enemy.Vision.onVisionTriggeredPlayer;
				}
				if ((bool)playerAvatar && !playerAvatar.isDisabled && !playerAvatar.deadSet && (playerAvatar == playerTarget || PlayerVisible(playerAvatar)) && (bool)playerAvatar.PlayerVisionTarget)
				{
					_point = playerAvatar.PlayerVisionTarget.VisionTransform.position;
					return true;
				}
			}
			if (TryGetNavigationLookPoint(out _point))
			{
				return true;
			}
			break;
		}
		return false;
	}

	private void DeathBuildUpSoundSetup()
	{
		if (soundDeathBuildUpLoop != null && (soundDeathBuildUpLoop.Sounds == null || soundDeathBuildUpLoop.Sounds.Length == 0))
		{
			GameObject gameObject = Resources.Load<GameObject>("Valuables/04 Big/Valuable Wizard Cube of Knowledge");
			if ((bool)gameObject && gameObject.TryGetComponent<ValuableCubeOfKnowledge>(out var component) && component.finalBuildUpLoop != null)
			{
				soundDeathBuildUpLoop.Sounds = component.finalBuildUpLoop.Sounds;
			}
		}
	}

	private void DeathBuildUpSoundTick()
	{
		if (DeathActive && LoopSoundSourceReady(soundDeathBuildUpLoop))
		{
			float deathChargeProgress = DeathChargeProgress;
			float deathBuildUpWeight = DeathBuildUpWeight;
			soundDeathBuildUpLoop.StartTimeOverride = 0f;
			soundDeathBuildUpLoop.PlayLoop(deathBuildUpWeight > 0f, 100f, 8f, Mathf.Lerp(deathBuildUpPitch.x, deathBuildUpPitch.y, deathChargeProgress), deathChargeProgress * 0.6f * deathBuildUpWeight);
		}
	}

	private void PlayLoopSoundLogic()
	{
		float num = 0f;
		if ((bool)snatcherVisuals)
		{
			num = snatcherVisuals.GallopLoopWeight();
		}
		float num2 = ((num > runLoopVolume) ? runLoopFadeInSpeed : runLoopFadeOutSpeed);
		runLoopVolume = Mathf.MoveTowards(runLoopVolume, num, Mathf.Max(0.01f, num2) * Time.deltaTime);
		VoiceLoopStateSet(VoiceLoopStateGet());
		PlayVoiceLoopSound(soundBreathingLoop, voiceLoopState == VoiceLoopState.Breathing, 1f, 3f);
		PlayVoiceLoopSound(soundRoamSingLoop, voiceLoopState == VoiceLoopState.Roam, 1f, 3f);
		PlayVoiceLoopSound(soundChaseLoop, voiceLoopState == VoiceLoopState.Chase && runLoopVolume > 0.001f, runLoopFadeInSpeed, runLoopFadeOutSpeed, runLoopVolume);
		PlayVoiceLoopSound(soundSnatchLoop, voiceLoopState == VoiceLoopState.Snatch, 1f, 3f);
		PlayVoiceLoopSound(soundDefensiveShakeLoop, voiceLoopState == VoiceLoopState.DefensiveShake, 5f, 5f);
		PlayVoiceLoopSound(soundStunLoop, voiceLoopState == VoiceLoopState.Stun, 1f, 3f);
	}

	private VoiceLoopState VoiceLoopStateGet()
	{
		if (DeathActive)
		{
			return VoiceLoopState.None;
		}
		if (loopStunOverrideTimer > 0f)
		{
			return VoiceLoopState.Stun;
		}
		if (runLoopVolume > 0.001f)
		{
			return VoiceLoopState.Chase;
		}
		if (loopDefensiveShakeOverrideTimer > 0f)
		{
			return VoiceLoopState.DefensiveShake;
		}
		if (loopSnatchOverrideTimer > 0f)
		{
			return VoiceLoopState.Snatch;
		}
		if (loopRoamSingOverrideTimer > 0f)
		{
			return VoiceLoopState.Roam;
		}
		if (loopBreathingOverrideTimer > 0f)
		{
			return VoiceLoopState.Breathing;
		}
		return VoiceLoopState.None;
	}

	private void VoiceLoopStateSet(VoiceLoopState _state)
	{
		if (voiceLoopState != _state)
		{
			VoiceLoopState previousState = voiceLoopState;
			voiceLoopState = _state;
			VoiceLoopExtraStop(soundBreathingLoop, VoiceLoopState.Breathing, previousState);
			VoiceLoopExtraStop(soundRoamSingLoop, VoiceLoopState.Roam, previousState);
			VoiceLoopExtraStop(soundChaseLoop, VoiceLoopState.Chase, previousState);
			VoiceLoopExtraStop(soundSnatchLoop, VoiceLoopState.Snatch, previousState);
			VoiceLoopExtraStop(soundDefensiveShakeLoop, VoiceLoopState.DefensiveShake, previousState);
			VoiceLoopExtraStop(soundStunLoop, VoiceLoopState.Stun, previousState);
		}
	}

	private void VoiceLoopExtraStop(Sound _sound, VoiceLoopState _state, VoiceLoopState _previousState)
	{
		if (_state != voiceLoopState && _state != _previousState && _sound != null && (bool)_sound.Source)
		{
			_sound.Source.Stop();
		}
	}

	private void PlayVoiceLoopSound(Sound _sound, bool _playing, float _fadeInSpeed, float _fadeOutSpeed, float _volumeMultiplier = 1f)
	{
		if ((_playing || (_sound != null && (bool)_sound.Source)) && LoopSoundSourceReady(_sound, VoiceAudioSourceTransform()))
		{
			float fadeOutSpeed = Mathf.Max(3f, Mathf.Max(voiceLoopFadeOutSpeedMinimum, _fadeOutSpeed));
			_sound.PlayLoop(_playing, _fadeInSpeed, fadeOutSpeed, 1f, _volumeMultiplier);
		}
	}

	internal Transform AudioSourceTransform()
	{
		if ((bool)enemy && (bool)enemy.CenterTransform)
		{
			return enemy.CenterTransform;
		}
		if ((bool)enemy && enemy.HasRigidbody && (bool)enemy.Rigidbody)
		{
			return enemy.Rigidbody.transform;
		}
		return base.transform;
	}

	private Transform VoiceAudioSourceTransform()
	{
		if ((bool)mouthTransform)
		{
			return mouthTransform;
		}
		if ((bool)snatcherVisuals && (bool)snatcherVisuals.tongue)
		{
			return snatcherVisuals.tongue.transform;
		}
		if ((bool)snatcherVisuals && (bool)snatcherVisuals.headBone)
		{
			return snatcherVisuals.headBone;
		}
		return AudioSourceTransform();
	}

	private void JumpVoicePlay(bool _landing)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				base.photonView.RPC("JumpVoiceRPC", RpcTarget.All, _landing);
			}
			else
			{
				JumpVoiceRPC(_landing);
			}
		}
	}

	[PunRPC]
	private void JumpVoiceRPC(bool _landing, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			VoiceSoundPlay(_landing ? soundLandVoice : soundJumpVoice);
		}
	}

	private void CeilingScareVoicePlay()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && soundCeilingScareDrop != null && soundCeilingScareDrop.Length != 0)
		{
			int num = UnityEngine.Random.Range(0, soundCeilingScareDrop.Length);
			if (SemiFunc.IsMultiplayer())
			{
				base.photonView.RPC("CeilingScareVoiceRPC", RpcTarget.All, num);
			}
			else
			{
				CeilingScareVoiceRPC(num);
			}
		}
	}

	[PunRPC]
	private void CeilingScareVoiceRPC(int _index, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && base.isActiveAndEnabled && !TongueTerminalState(currentState) && soundCeilingScareDrop != null && _index >= 0 && _index < soundCeilingScareDrop.Length)
		{
			Sound sound = soundCeilingScareDrop[_index];
			if (sound != null && sound.Sounds != null && sound.Sounds.Length != 0)
			{
				VoiceSoundPlay(sound);
			}
		}
	}

	private void TongueFlingBuildUpSound()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && soundTongueFlingBuildUp != null && soundTongueFlingBuildUp.Sounds != null && soundTongueFlingBuildUp.Sounds.Length != 0)
		{
			if (SemiFunc.IsMultiplayer())
			{
				base.photonView.RPC("TongueFlingBuildUpSoundRPC", RpcTarget.All, (int)tongueTargetType, tongueTargetViewID);
			}
			else
			{
				TongueFlingBuildUpSoundRPC((int)tongueTargetType, tongueTargetViewID);
			}
		}
	}

	[PunRPC]
	private void TongueFlingBuildUpSoundRPC(int _targetType, int _viewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && base.isActiveAndEnabled && !TongueTerminalState(currentState))
		{
			TongueFlingTargetSoundPlay(soundTongueFlingBuildUp, _targetType, _viewID);
		}
	}

	private void TongueFlingSound()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				base.photonView.RPC("TongueFlingSoundRPC", RpcTarget.All, (int)tongueTargetType, tongueTargetViewID);
			}
			else
			{
				TongueFlingSoundRPC((int)tongueTargetType, tongueTargetViewID);
			}
		}
	}

	[PunRPC]
	private void TongueFlingSoundRPC(int _targetType, int _viewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && base.isActiveAndEnabled)
		{
			if (soundTongueFling != null && soundTongueFling.Sounds != null && soundTongueFling.Sounds.Length != 0)
			{
				TongueFlingTargetSoundPlay(soundTongueFling, _targetType, _viewID);
			}
			Vector3 position = TongueOriginTransform().position;
			GameDirector.instance.CameraShake.ShakeDistance(1f, 2f, 6f, position, 0.1f);
			GameDirector.instance.CameraImpact.ShakeDistance(2.5f, 2f, 6f, position, 0.05f);
		}
	}

	private void TongueFlingTargetSoundPlay(Sound _sound, int _targetType, int _viewID)
	{
		if (SemiFunc.IsMultiplayer() && _viewID <= 0)
		{
			return;
		}
		Transform transform = null;
		switch (_targetType)
		{
		case 1:
		{
			PlayerAvatar playerAvatar = TonguePlayerFromViewID(_viewID);
			if ((bool)playerAvatar && (bool)playerAvatar.tumble && (bool)playerAvatar.tumble.rb)
			{
				transform = playerAvatar.tumble.rb.transform;
			}
			break;
		}
		case 2:
		{
			PhysGrabObject physGrabObject = TonguePhysObjectFromViewID(_viewID);
			if ((bool)physGrabObject && (bool)physGrabObject.rb)
			{
				transform = physGrabObject.rb.transform;
			}
			break;
		}
		}
		if ((bool)transform && transform.gameObject.activeInHierarchy)
		{
			SoundPlay(_sound, transform);
		}
	}

	internal AudioSource SoundPlay(Sound _sound)
	{
		return SoundPlay(_sound, AudioSourceTransform());
	}

	private AudioSource VoiceSoundPlay(Sound _sound)
	{
		return SoundPlay(_sound, VoiceAudioSourceTransform());
	}

	private AudioSource SoundPlay(Sound _sound, Transform _target)
	{
		if (_sound == null || !_target)
		{
			return null;
		}
		if ((bool)_sound.Source)
		{
			AudioSourceFollow(_sound.Source, _target);
		}
		AudioSource audioSource = _sound.Play(_target);
		if ((bool)audioSource)
		{
			AudioSourceFollow(audioSource, _target);
			runtimeSoundSources.Add(audioSource);
		}
		return audioSource;
	}

	internal AudioSource SoundPlay(Sound _sound, Vector3 _position, float _volumeMultiplier = 1f)
	{
		if (_sound == null)
		{
			return null;
		}
		AudioSourcePosition(_sound.Source, _position);
		AudioSource audioSource = _sound.Play(_position, _volumeMultiplier);
		if ((bool)audioSource)
		{
			AudioSourcePosition(audioSource, _position);
			runtimeSoundSources.Add(audioSource);
		}
		return audioSource;
	}

	internal static void AudioSourcePosition(AudioSource _source, Vector3 _position)
	{
		if ((bool)_source)
		{
			SoundFollowTransform component = _source.GetComponent<SoundFollowTransform>();
			if ((bool)component)
			{
				component.Target = null;
			}
			_source.transform.position = _position;
		}
	}

	internal static void AudioSourceFollow(AudioSource _source, Transform _target)
	{
		if ((bool)_source && (bool)_target)
		{
			_source.transform.position = _target.position;
			SoundFollowTransform soundFollowTransform = _source.GetComponent<SoundFollowTransform>();
			if (!soundFollowTransform)
			{
				soundFollowTransform = _source.gameObject.AddComponent<SoundFollowTransform>();
			}
			soundFollowTransform.Target = _target;
			soundFollowTransform.Offset = Vector3.zero;
		}
	}

	private bool LoopSoundSourceReady(Sound _sound, Transform _followTarget = null)
	{
		if (_sound == null || _sound.Sounds == null || _sound.Sounds.Length == 0)
		{
			return false;
		}
		if (!_followTarget)
		{
			_followTarget = AudioSourceTransform();
		}
		if (!_followTarget)
		{
			return false;
		}
		if ((bool)_sound.Source)
		{
			AudioSourceFollow(_sound.Source, _followTarget);
			return true;
		}
		if (!AudioManager.instance)
		{
			return false;
		}
		Vector3 position = (_followTarget ? _followTarget.position : base.transform.position);
		AudioSource audioSource = _sound.LoopSourceCreate(position);
		if (!audioSource)
		{
			return false;
		}
		AudioSourceFollow(audioSource, _followTarget);
		runtimeLoopSources.Add(audioSource);
		return true;
	}

	private void LoopSoundSourcesDestroy()
	{
		foreach (AudioSource runtimeSoundSource in runtimeSoundSources)
		{
			if ((bool)runtimeSoundSource)
			{
				runtimeSoundSource.Stop();
			}
		}
		runtimeSoundSources.Clear();
		foreach (AudioSource runtimeLoopSource in runtimeLoopSources)
		{
			if ((bool)runtimeLoopSource)
			{
				runtimeLoopSource.Stop();
				UnityEngine.Object.Destroy(runtimeLoopSource.gameObject);
			}
		}
		runtimeLoopSources.Clear();
		LoopSoundSourceReset(soundBreathingLoop);
		LoopSoundSourceReset(soundRoamSingLoop);
		LoopSoundSourceReset(soundChaseLoop);
		LoopSoundSourceReset(soundSnatchLoop);
		LoopSoundSourceReset(soundDefensiveShakeLoop);
		LoopSoundSourceReset(soundStunLoop);
		LoopSoundSourceReset(soundDeathBuildUpLoop);
	}

	private void LoopSoundSourceReset(Sound _sound)
	{
		_sound?.LoopSourceSet(null);
	}

	private void OverrideTimerTick()
	{
		TongueFlingRotationTick();
		ChaseDirectMovementTick();
		if (loopBreathingOverrideTimer > 0f)
		{
			loopBreathingOverrideTimer -= Time.deltaTime;
		}
		if (loopRoamSingOverrideTimer > 0f)
		{
			loopRoamSingOverrideTimer -= Time.deltaTime;
		}
		if (loopSnatchOverrideTimer > 0f)
		{
			loopSnatchOverrideTimer -= Time.deltaTime;
		}
		if (loopDefensiveShakeOverrideTimer > 0f)
		{
			loopDefensiveShakeOverrideTimer -= Time.deltaTime;
		}
		if (loopStunOverrideTimer > 0f)
		{
			loopStunOverrideTimer -= Time.deltaTime;
		}
		if (playerHoldOverrideTimer > 0f)
		{
			playerHoldOverrideTimer -= Time.deltaTime;
		}
		if (playerReleaseWindupSafetyTimer > 0f)
		{
			playerReleaseWindupSafetyTimer = Mathf.Max(0f, playerReleaseWindupSafetyTimer - Time.deltaTime);
		}
		if (physObjectHoldOverrideTimer > 0f)
		{
			physObjectHoldOverrideTimer -= Time.deltaTime;
		}
	}

	private AudioSource PlayIdleBreaker(int _index)
	{
		return _index switch
		{
			0 => VoiceSoundPlay(soundIdleBreaker01), 
			1 => VoiceSoundPlay(soundIdleBreaker02), 
			2 => VoiceSoundPlay(soundIdleBreaker03), 
			_ => null, 
		};
	}

	private void PlayRearing(RearingState _state)
	{
		switch (_state)
		{
		case RearingState.Anticipate:
			VoiceSoundPlay(soundRearingStart);
			break;
		case RearingState.Recover:
			VoiceSoundPlay(soundRearingStop);
			break;
		}
	}

	private AudioSource PlayNotice(int _index)
	{
		return _index switch
		{
			0 => VoiceSoundPlay(soundNotice01), 
			1 => VoiceSoundPlay(soundNotice02), 
			2 => VoiceSoundPlay(soundNotice03), 
			_ => null, 
		};
	}

	private void CeilingMoveAudioTick()
	{
		ceilingMoveSoundTimer = Mathf.Max(0f, ceilingMoveSoundTimer - Time.deltaTime);
		Rigidbody rigidbody = (((bool)enemy && enemy.HasRigidbody) ? enemy.Rigidbody.rb : null);
		bool flag = CeilingAttached && (bool)rigidbody && currentState != State.Death && currentState != State.Despawn && !enemy.IsStunned() && !enemy.Rigidbody.grabbed && !enemy.Rigidbody.frozen && enemy.FreezeTimer <= 0f && enemy.TeleportedTimer <= 0f;
		if (ceilingMoveAudioBody != rigidbody)
		{
			CeilingMoveAudioReset();
			ceilingMoveAudioBody = rigidbody;
			if ((bool)rigidbody)
			{
				ceilingMoveAudioPreviousPosition = rigidbody.transform.position;
			}
		}
		if ((bool)rigidbody)
		{
			Vector3 position = rigidbody.transform.position;
			float magnitude = Vector3.ProjectOnPlane(position - ceilingMoveAudioPreviousPosition, Vector3.up).magnitude;
			ceilingMoveAudioPreviousPosition = position;
			if (flag && CeilingMoveAudioMotion(magnitude, Time.deltaTime))
			{
				ceilingMoveSoundTimer = 0.12f;
			}
		}
		if (!flag)
		{
			ceilingMoveSoundTimer = 0f;
		}
		if (flag && ceilingMoveSoundTimer > 0f && !ceilingMoveSource)
		{
			CeilingMoveAudioReady(rigidbody);
		}
		if ((bool)ceilingMoveSource && ceilingMoveSound != null)
		{
			if ((bool)rigidbody)
			{
				ceilingMoveSource.transform.localPosition = rigidbody.centerOfMass;
			}
			float t = Mathf.PerlinNoise(Time.time * 0.8f, ceilingMoveSoundNoiseSeed);
			float volumeMultiplier = Mathf.Lerp(0.8f, 1.2f, t);
			ceilingMoveSound.PlayLoop(flag && ceilingMoveSoundTimer > 0f, 4f, 6f, 1f, volumeMultiplier);
		}
	}

	private bool CeilingMoveAudioMotion(float _distance, float _deltaTime)
	{
		if (_deltaTime > 0f && _distance > _deltaTime * 0.15f)
		{
			return _distance < Mathf.Max(0.5f, Mathf.Max(0.1f, ceilingMoveSpeed) * _deltaTime * 3f);
		}
		return false;
	}

	private void CeilingMoveAudioReady(Rigidbody _body)
	{
		Transform transform = _body.transform.Find("Ceiling Movement Loop");
		if (!transform || !transform.TryGetComponent<AudioSource>(out var component) || !component.clip || !transform.TryGetComponent<AudioLowPassLogic>(out var component2) || !transform.GetComponent<AudioLowPassFilter>())
		{
			return;
		}
		Collider[] componentsInChildren = _body.GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider item in componentsInChildren)
		{
			if (!component2.LowPassIgnoreColliders.Contains(item))
			{
				component2.LowPassIgnoreColliders.Add(item);
			}
		}
		ceilingMoveSource = component;
		ceilingMoveSource.transform.localPosition = _body.centerOfMass;
		ceilingMoveSoundNoiseSeed = UnityEngine.Random.Range(0f, 1000f);
		ceilingMoveSound = new Sound
		{
			Sounds = new AudioClip[1] { component.clip },
			Volume = 0.32f,
			VolumeRandom = 0f,
			Pitch = 1.5f,
			PitchRandom = 0f,
			SpatialBlend = 1f,
			Doppler = 0f,
			ReverbMix = 1f,
			FalloffMultiplier = 1f
		};
		ceilingMoveSound.LoopSourceSet(component);
	}

	private void CeilingMoveAudioReset()
	{
		if ((bool)ceilingMoveSource)
		{
			ceilingMoveSource.Stop();
		}
		ceilingMoveSound?.LoopSourceSet(null);
		ceilingMoveSound = null;
		ceilingMoveSource = null;
		ceilingMoveAudioBody = null;
		ceilingMoveAudioPreviousPosition = Vector3.zero;
		ceilingMoveSoundTimer = 0f;
		ceilingMoveSoundNoiseSeed = 0f;
	}

	private AudioSource PlayGrab(int _index)
	{
		return _index switch
		{
			0 => VoiceSoundPlay(soundGrab01), 
			1 => VoiceSoundPlay(soundGrab02), 
			2 => VoiceSoundPlay(soundGrab03), 
			_ => null, 
		};
	}

	private AudioSource PlayDisappointed(int _index)
	{
		return _index switch
		{
			0 => VoiceSoundPlay(soundDisappointed01), 
			1 => VoiceSoundPlay(soundDisappointed02), 
			2 => VoiceSoundPlay(soundDisappointed03), 
			_ => null, 
		};
	}

	private void TongueCommandSound(TongueCommandState _commandState, int _viewID)
	{
		switch (_commandState)
		{
		case TongueCommandState.Shoot:
			SoundPlay(soundTongueShoot);
			break;
		case TongueCommandState.Attached:
		{
			SoundPlay(soundTongueAttach);
			PlayerAvatar playerAvatar = ((tongueTargetType == TongueTargetType.Player) ? TonguePlayerFromViewID(_viewID) : null);
			if ((bool)playerAvatar && playerAvatar.isLocal)
			{
				GameDirector.instance.CameraShake.Shake(2f, 0.2f);
				GameDirector.instance.CameraImpact.Shake(4f, 0.1f);
			}
			break;
		}
		case TongueCommandState.Releasing:
			SoundPlay(soundTongueRelease);
			break;
		}
	}

	private Vector3 NavigationPosition()
	{
		Vector3 position = enemy.Rigidbody.transform.position;
		if (CeilingActive && enemy.HasNavMeshAgent)
		{
			position.y = enemy.NavMeshAgent.transform.position.y;
		}
		return position;
	}

	private float NavigationDistance(Vector3 _target)
	{
		return Vector3.Distance(NavigationPosition(), _target);
	}

	private void CeilingStateTick()
	{
		if (!enemy || !enemy.HasRigidbody)
		{
			if (CeilingActive && SemiFunc.IsMasterClientOrSingleplayer())
			{
				CeilingStateSet(CeilingState.Ground);
			}
			return;
		}
		ceilingStateTimer += Time.deltaTime;
		ceilingWanderTimer = Mathf.Max(0f, ceilingWanderTimer - Time.deltaTime);
		ceilingWanderRetryTimer = Mathf.Max(0f, ceilingWanderRetryTimer - Time.deltaTime);
		ceilingCooldownTimer = Mathf.Max(0f, ceilingCooldownTimer - Time.deltaTime);
		ceilingCheckTimer = Mathf.Max(0f, ceilingCheckTimer - Time.deltaTime);
		ceilingScareCheckTimer = Mathf.Max(0f, ceilingScareCheckTimer - Time.deltaTime);
		ceilingAggroCheckTimer = Mathf.Max(0f, ceilingAggroCheckTimer - Time.deltaTime);
		if (!SemiFunc.IsMasterClientOrSingleplayer() || CeilingStateWatchdog())
		{
			return;
		}
		if (CeilingActive && (enemy.IsStunned() || enemy.Rigidbody.grabbed || enemy.TeleportedTimer > 0f))
		{
			if (ceilingState == CeilingState.Charge)
			{
				CeilingRecoveryFinish();
			}
			else if (ceilingState != CeilingState.Fall)
			{
				CeilingDrop();
			}
			return;
		}
		switch (ceilingState)
		{
		case CeilingState.Ground:
			CeilingStateGround();
			break;
		case CeilingState.Charge:
			if (currentState != State.JumpCharge && currentState != State.Jump)
			{
				CeilingRecoveryFinish();
			}
			break;
		case CeilingState.Rise:
			if (currentState != State.Jump)
			{
				CeilingDrop();
			}
			break;
		case CeilingState.Attached:
			CeilingNavigationTick();
			break;
		case CeilingState.Fall:
			CeilingStateFall();
			break;
		}
	}

	private void CeilingStateGround()
	{
		if (!CeilingAggroJumpTry() && !(ceilingCheckTimer > 0f) && !(ceilingCooldownTimer > 0f) && (currentState == State.Roam || currentState == State.Chase || currentState == State.Search) && !(attackPauseTimer > 0f) && CeilingJumpReady())
		{
			ceilingCheckTimer = 1f;
			CeilingJumpTry(_checkChance: true);
		}
	}

	private bool CeilingAggroJumpState()
	{
		if (currentState != State.Chase && currentState != State.Notice && currentState != State.Frustrated && currentState != State.TongueReposition)
		{
			return currentState == State.Retarget;
		}
		return true;
	}

	private bool CeilingAggroJumpTry()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !CeilingAggroJumpState() || ceilingAggroCheckTimer > 0f || ceilingCooldownTimer > 0f || !CeilingJumpReady())
		{
			return false;
		}
		ceilingAggroCheckTimer = 1f;
		if (tongueTargetType != TongueTargetType.None || tongueCommandState != TongueCommandState.Released)
		{
			return false;
		}
		if (!PlayerTargetVisible())
		{
			return false;
		}
		CeilingJumpTry();
		return ceilingState == CeilingState.Charge;
	}

	private bool CeilingStateWatchdog()
	{
		switch (ceilingState)
		{
		case CeilingState.Charge:
			if (ceilingStateTimer < Mathf.Clamp(jumpChargeTime, 0.1f, 5f) + 2f)
			{
				return false;
			}
			CeilingRecoveryFinish();
			return true;
		case CeilingState.Rise:
			if (ceilingStateTimer < Mathf.Clamp(jumpAirTimeout, 0.1f, 8f))
			{
				return false;
			}
			CeilingDrop();
			return true;
		case CeilingState.Attached:
			if (CeilingStayRequired() || ceilingStateTimer < Mathf.Clamp(ceilingStayTime, 1f, 60f))
			{
				return false;
			}
			CeilingDrop();
			return true;
		case CeilingState.Fall:
			if (ceilingStateTimer < Mathf.Clamp(ceilingRecoveryTime, 2f, 12f))
			{
				return false;
			}
			CeilingRecoveryFinish();
			return true;
		default:
			return false;
		}
	}

	private bool CeilingChaseHoldingPosition()
	{
		if (!PlayerTargetLost())
		{
			return Mathf.Abs(AttackTargetDistance(PlayerTargetPosition()) - chasePlayerDistance) <= chasePlayerDistanceBuffer;
		}
		return false;
	}

	private void CeilingNavigationTick()
	{
		NavMeshAgent navMeshAgent = (enemy.HasNavMeshAgent ? enemy.NavMeshAgent.Agent : null);
		if (!navMeshAgent || !navMeshAgent.enabled || !navMeshAgent.isOnNavMesh || navMeshAgent.isOnOffMeshLink)
		{
			CeilingNavigationFailed();
			return;
		}
		if (navMeshAgent.hasPath && !navMeshAgent.pathPending && navMeshAgent.pathStatus != NavMeshPathStatus.PathComplete)
		{
			CeilingNavigationFailed();
			return;
		}
		if (((bool)snatcherVisuals && !snatcherVisuals.CeilingLandingReady()) || enemy.NavMeshAgent.IsStopped() || navMeshAgent.speed <= 0.01f)
		{
			ceilingNavigationTimer = 0f;
			return;
		}
		bool flag = currentState == State.Roam || currentState == State.Search || (currentState == State.Chase && !CeilingChaseHoldingPosition()) || currentState == State.TongueReposition || currentState == State.SnatchPlayerToPoint || currentState == State.Investigate || currentState == State.Leave;
		if (navMeshAgent.pathPending || navMeshAgent.isPathStale || (flag && !navMeshAgent.hasPath))
		{
			ceilingNavigationTimer += Time.deltaTime;
		}
		else
		{
			ceilingNavigationTimer = 0f;
		}
		if (ceilingNavigationTimer >= Mathf.Clamp(ceilingNavigationTimeout, 0.1f, 5f))
		{
			CeilingNavigationFailed();
		}
	}

	private bool CeilingWanderTry()
	{
		if (!snatcherVisuals || !snatcherVisuals.CeilingLandingReady() || !enemy.HasNavMeshAgent)
		{
			return false;
		}
		NavMeshAgent agent = enemy.NavMeshAgent.Agent;
		if (!agent || !agent.enabled || !agent.isOnNavMesh || agent.isOnOffMeshLink)
		{
			return false;
		}
		if (ceilingWanderTimer <= 0f || NavigationDistance(agentDestination) < 0.75f)
		{
			ceilingWanderTimer = 0f;
			if (ceilingWanderRetryTimer > 0f)
			{
				return false;
			}
			ceilingWanderRetryTimer = 0.5f;
			if (!CeilingWanderDestinationPick())
			{
				return false;
			}
			ceilingWanderTimer = UnityEngine.Random.Range(1.5f, 3f);
		}
		CeilingDestinationSet(agentDestination);
		return true;
	}

	private void CeilingDestinationSet(Vector3 _destination)
	{
		NavMeshAgent agent = enemy.NavMeshAgent.Agent;
		if (!agent.pathPending && (!agent.hasPath || agent.isPathStale || !((agent.destination - _destination).sqrMagnitude <= 0.01f)))
		{
			enemy.NavMeshAgent.SetDestination(_destination);
		}
	}

	private bool CeilingWanderDestinationPick()
	{
		NavMeshAgent agent = enemy.NavMeshAgent.Agent;
		Vector3 vector = NavigationPosition();
		NavMeshQueryFilter filter = new NavMeshQueryFilter
		{
			agentTypeID = agent.agentTypeID,
			areaMask = agent.areaMask
		};
		for (int i = 0; i < 4; i++)
		{
			Vector2 insideUnitCircle = UnityEngine.Random.insideUnitCircle;
			if (!(insideUnitCircle.sqrMagnitude < 0.01f))
			{
				Vector3 normalized = new Vector3(insideUnitCircle.x, 0f, insideUnitCircle.y).normalized;
				if (NavMesh.SamplePosition(vector + normalized * UnityEngine.Random.Range(1.5f, 4f), out var hit, 1f, filter) && !(Vector3.ProjectOnPlane(hit.position - vector, Vector3.up).sqrMagnitude < 1f) && !NavMesh.Raycast(agent.nextPosition, hit.position, out var _, filter) && CeilingWanderPathClear(hit.position))
				{
					agentDestination = hit.position;
					return true;
				}
			}
		}
		return false;
	}

	private bool CeilingWanderPathClear(Vector3 _destination)
	{
		Rigidbody rb = enemy.Rigidbody.rb;
		Vector3 position = rb.position;
		_destination.y = position.y;
		int num = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(position, _destination) / 0.5f));
		for (int i = 1; i <= num; i++)
		{
			Vector3 position2 = Vector3.Lerp(position, _destination, (float)i / (float)num);
			if (!CeilingSupport(position2, out var _point) || Mathf.Abs(_point.y - ceilingPoint.y) > Mathf.Max(0.01f, ceilingSurfaceTolerance) || !CeilingBodyClear(position2, rb.rotation, _sweep: true))
			{
				return false;
			}
		}
		return true;
	}

	private bool CeilingStayRequired()
	{
		if (CeilingAttached)
		{
			return ceilingStateTimer < ceilingMinimumStayTime;
		}
		return false;
	}

	private void CeilingNavigationFailed()
	{
		ceilingWanderTimer = 0f;
		if (!CeilingStayRequired())
		{
			CeilingDrop();
			return;
		}
		if (currentState == State.Chase)
		{
			chaseIdleMoveTimer = Mathf.Max(chaseIdleMoveTimer, 0.5f);
		}
		if (enemy.HasNavMeshAgent)
		{
			NavMeshAgent agent = enemy.NavMeshAgent.Agent;
			if ((bool)agent && agent.enabled && agent.isOnNavMesh && !agent.isOnOffMeshLink)
			{
				enemy.NavMeshAgent.ResetPath();
				enemy.NavMeshAgent.Stop(0.2f);
			}
		}
		ceilingNavigationTimer = 0f;
		ceilingBlockedTimer = 0f;
	}

	private void CeilingMovementStop()
	{
		Rigidbody rb = enemy.Rigidbody.rb;
		Vector3 vector = Vector3.ProjectOnPlane(rb.linearVelocity, Vector3.up);
		rb.AddForce(Vector3.ClampMagnitude(-vector * 10f, Mathf.Max(0.1f, ceilingMoveAcceleration)), ForceMode.Acceleration);
		ceilingProgressPosition = rb.position;
	}

	private void CeilingRecoveryFinish()
	{
		bool flag = ceilingState == CeilingState.Charge;
		CeilingStateSet(CeilingState.Ground);
		if (enemy.HasJump)
		{
			enemy.Jump.SnatcherLandingComplete();
		}
		if ((bool)suspension)
		{
			suspension.JumpBodyHeightReset();
		}
		StuckRecoveryReset();
		if (JumpStateActive())
		{
			UpdateState(flag ? JumpReturnStateGet() : State.BackToNavmesh);
		}
	}

	private bool CeilingJumpReady()
	{
		if (!CeilingActive && (bool)enemy && enemy.HasJump && enemy.HasRigidbody && enemy.HasGrounded && enemy.HasNavMeshAgent && enemy.Grounded.grounded && !enemy.IsStunned() && enemy.FreezeTimer <= 0f && !enemy.Rigidbody.frozen && !enemy.Rigidbody.rb.isKinematic && !enemy.Rigidbody.grabbed && enemy.TeleportedTimer <= 0f && enemy.Jump.jumpCooldown <= 0f && enemy.Rigidbody.touchingCartTimer <= 0f && (!mounting || !mounting.Driver()) && (JumpStartStateAllowed() || CeilingAggroJumpState()) && (bool)suspension && suspension.suspensionPoints.Count == 4 && (bool)snatcherVisuals)
		{
			return snatcherVisuals.CeilingPoseReady();
		}
		return false;
	}

	private void CeilingJumpTry(bool _checkChance = false)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !CeilingJumpReady() || !CeilingJumpPath(out ceilingPoint, out var _))
		{
			return;
		}
		if (_checkChance)
		{
			ceilingCheckTimer = Mathf.Max(1f, ceilingCheckInterval) * UnityEngine.Random.Range(0.75f, 1.25f);
			if (UnityEngine.Random.value >= Mathf.Clamp01(ceilingJumpChance))
			{
				return;
			}
		}
		jumpReturnState = (CeilingAggroJumpState() ? State.Chase : currentState);
		jumpStartPosition = enemy.Rigidbody.rb.position;
		ceilingCooldownTimer = Mathf.Max(1f, ceilingJumpCooldown);
		CeilingStateSet(CeilingState.Charge);
		enemy.Jump.SnatcherPendingJumpReset();
		enemy.Jump.JumpingDelaySet(_jumpingDelay: true, EnemyJump.Type.Stuck);
		SetStateJumpCharge(base.transform.position + base.transform.forward, Mathf.Max(0.1f, enemy.Jump.stuckJumpDelay));
	}

	private void CeilingJumpLaunch()
	{
		if (!(enemy.FreezeTimer > 0f) && !enemy.Rigidbody.frozen && !enemy.Rigidbody.rb.isKinematic)
		{
			if (!CeilingJumpPath(out ceilingPoint, out var _upImpulse))
			{
				CeilingStateSet(CeilingState.Ground);
				enemy.Jump.SnatcherLandingComplete();
				UpdateState(JumpReturnStateGet());
				return;
			}
			Rigidbody rb = enemy.Rigidbody.rb;
			Vector3 force = -Vector3.ProjectOnPlane(rb.linearVelocity, Vector3.up) * rb.mass;
			force.y = _upImpulse;
			enemy.Jump.SnatcherPendingJumpReset();
			enemy.Jump.LandDelaySet(_landDelay: false);
			enemy.Rigidbody.JumpImpulse();
			rb.AddForce(force, ForceMode.Impulse);
			JumpVoicePlay(_landing: false);
			enemy.Jump.JumpingSet(_jumping: true, EnemyJump.Type.Stuck);
			enemy.Grounded.GroundedDisable(0.2f);
			CeilingStateSet(CeilingState.Rise);
			ceilingLaunchTimer = Time.fixedDeltaTime;
			UpdateState(State.Jump);
			CeilingMovementOverride();
		}
	}

	private bool CeilingJumpPath(out Vector3 _point, out float _upImpulse)
	{
		_point = Vector3.zero;
		_upImpulse = 0f;
		if (!CeilingSupport(enemy.Rigidbody.rb.position, out _point))
		{
			return false;
		}
		Rigidbody rb = enemy.Rigidbody.rb;
		float gravity = CeilingGravity();
		float regularSpeed = rb.linearVelocity.y + enemy.Jump.stuckJumpForceUp / rb.mass;
		Quaternion quaternion = Quaternion.LookRotation(base.transform.forward, Vector3.up) * Quaternion.Euler(0f, 0f, 180f);
		Vector3 vector = Quaternion.Inverse(rb.rotation) * (rb.worldCenterOfMass - rb.position);
		Vector3 vector2 = new Vector3(rb.position.x, _point.y, rb.position.z);
		float height = (vector2 + quaternion * vector).y - rb.worldCenterOfMass.y;
		float minimumTime = 180f / Mathf.Max(90f, ceilingFlipSpeed) + 0.12f;
		regularSpeed = CeilingJumpSpeed(height, gravity, regularSpeed);
		if (!CeilingLaunchSpeed(height, regularSpeed, gravity, minimumTime, out regularSpeed))
		{
			return false;
		}
		if (!CeilingFlightTime(height, regularSpeed, gravity, out var _time))
		{
			return false;
		}
		if (!CeilingDampedLaunch(height, gravity, rb.linearDamping, minimumTime, ref _time, out regularSpeed) || _time > Mathf.Clamp(jumpAirTimeout, 0.1f, 8f) || regularSpeed > rb.maxLinearVelocity)
		{
			return false;
		}
		_upImpulse = (regularSpeed - rb.linearVelocity.y) * rb.mass;
		if (_upImpulse <= 0f)
		{
			return false;
		}
		if (!CeilingBodyClear(vector2 + Vector3.up * Mathf.Max(0f, ceilingCrouchHeight), quaternion))
		{
			return false;
		}
		int num = Mathf.Clamp(Mathf.CeilToInt(_time * Mathf.Max(regularSpeed / 0.08f, ceilingFlipSpeed / 6f)), 16, 128);
		for (int i = 0; i <= num; i++)
		{
			float num2 = _time * (float)i / (float)num;
			Quaternion quaternion2 = Quaternion.LookRotation(base.transform.forward, Vector3.up) * Quaternion.Euler(0f, 0f, Mathf.Min(180f, num2 * Mathf.Max(90f, ceilingFlipSpeed)));
			CeilingJumpMotion(num2, regularSpeed, gravity, rb.linearDamping, out var _height, out var _);
			Vector3 vector3 = rb.worldCenterOfMass + Vector3.up * _height;
			if (!CeilingBodyClear(vector3 - quaternion2 * vector, quaternion2))
			{
				return false;
			}
		}
		return true;
	}

	private static float CeilingJumpSpeed(float _height, float _gravity, float _regularSpeed)
	{
		if (_height <= 0f || _gravity <= 0f)
		{
			return 0f;
		}
		return Mathf.Max(_regularSpeed, Mathf.Sqrt(2f * _gravity * (_height + 0.5f)));
	}

	private static bool CeilingLaunchSpeed(float _height, float _maximumSpeed, float _gravity, float _minimumTime, out float _speed)
	{
		_speed = _maximumSpeed;
		if (!CeilingFlightTime(_height, _speed, _gravity, out var _time))
		{
			return false;
		}
		if (_time >= _minimumTime)
		{
			return true;
		}
		if (_minimumTime <= 0f || _height <= _gravity * _minimumTime * _minimumTime * 0.5f + 0.1f)
		{
			return false;
		}
		_speed = (_height + _gravity * _minimumTime * _minimumTime * 0.5f) / _minimumTime;
		float _time2;
		if (_speed <= _maximumSpeed)
		{
			return CeilingFlightTime(_height, _speed, _gravity, out _time2);
		}
		return false;
	}

	private static bool CeilingFlightTime(float _height, float _speed, float _gravity, out float _time)
	{
		_time = 0f;
		if (_height <= 0f || _speed <= 0f || _gravity <= 0f)
		{
			return false;
		}
		if (_speed * _speed - 2f * _gravity * (_height + 0.1f) <= 0f)
		{
			return false;
		}
		_time = (_speed - Mathf.Sqrt(_speed * _speed - 2f * _gravity * _height)) / _gravity;
		return _time > 0f;
	}

	private static bool CeilingDampedLaunch(float _height, float _gravity, float _damping, float _minimumTime, ref float _flightTime, out float _speed)
	{
		_speed = 0f;
		float fixedDeltaTime = Time.fixedDeltaTime;
		float num = Mathf.Clamp01(1f - Mathf.Max(0f, _damping) * fixedDeltaTime);
		if (num <= 0f)
		{
			return false;
		}
		int num2 = Mathf.CeilToInt(_flightTime / fixedDeltaTime);
		int num3 = Mathf.Max(1, Mathf.CeilToInt(_minimumTime / fixedDeltaTime));
		float num4 = 1f;
		float num5 = 0f;
		float num6 = 0f;
		float num7 = 0f;
		for (int i = 1; i <= num2; i++)
		{
			num4 *= num;
			num5 += num4 * fixedDeltaTime;
			num6 = (num6 - _gravity * fixedDeltaTime) * num;
			num7 += num6 * fixedDeltaTime;
			if (i >= num3 && !(num5 <= 0f))
			{
				float num8 = (_height - num7) / num5;
				if (!(num8 * num4 + num6 < Mathf.Sqrt(2f * _gravity * 0.1f)))
				{
					_speed = num8;
					_flightTime = (float)i * fixedDeltaTime;
				}
			}
		}
		return _speed > 0f;
	}

	private static void CeilingJumpMotion(float _time, float _speed, float _gravity, float _damping, out float _height, out float _velocity)
	{
		float fixedDeltaTime = Time.fixedDeltaTime;
		float num = Mathf.Clamp01(1f - Mathf.Max(0f, _damping) * fixedDeltaTime);
		_height = 0f;
		_velocity = _speed;
		while (_time > 0f)
		{
			_velocity = (_velocity - _gravity * fixedDeltaTime) * num;
			_height += _velocity * Mathf.Min(fixedDeltaTime, _time);
			_time -= fixedDeltaTime;
		}
	}

	private float CeilingGravity()
	{
		Rigidbody rb = enemy.Rigidbody.rb;
		if (!rb.useGravity)
		{
			return 0f;
		}
		float num = 0f - Physics.gravity.y;
		if (enemy.Rigidbody.gravity && enemy.Rigidbody.disableNoGravityTimer <= 0f && enemy.Rigidbody.deactivateCustomGravityTimer <= 0f)
		{
			num += Mathf.Max(0f, enemy.Rigidbody.customGravity) / rb.mass;
		}
		return num;
	}

	private bool CeilingSupport(Vector3 _position, out Vector3 _point)
	{
		_point = Vector3.zero;
		if (!suspension || suspension.suspensionPoints.Count != 4)
		{
			return false;
		}
		Rigidbody rb = enemy.Rigidbody.rb;
		Quaternion quaternion = Quaternion.LookRotation(base.transform.forward, Vector3.up) * Quaternion.Euler(0f, 0f, 180f);
		float num = float.MaxValue;
		float num2 = float.MinValue;
		foreach (Transform suspensionPoint in suspension.suspensionPoints)
		{
			if (!suspensionPoint)
			{
				return false;
			}
			Vector3 vector = Quaternion.Inverse(rb.rotation) * (suspensionPoint.position - rb.position);
			Vector3 origin = _position + quaternion * vector;
			origin.y = rb.worldCenterOfMass.y;
			if (!CeilingHit(origin, Vector3.up, Mathf.Max(0.1f, ceilingMaximumHeight), out var _hit))
			{
				return false;
			}
			if (Vector3.Dot(_hit.normal, Vector3.down) < 0.98f || (bool)_hit.rigidbody)
			{
				return false;
			}
			num = Mathf.Min(num, _hit.point.y);
			num2 = Mathf.Max(num2, _hit.point.y);
			_point += _hit.point * 0.25f;
		}
		return num2 - num <= Mathf.Max(0.01f, ceilingSurfaceTolerance);
	}

	private bool CeilingHit(Vector3 _origin, Vector3 _direction, float _distance, out RaycastHit _hit)
	{
		_hit = default;
		int num = Physics.RaycastNonAlloc(_origin, _direction, ceilingCastHits, _distance, groundMask, QueryTriggerInteraction.Ignore);
		if (num >= ceilingCastHits.Length)
		{
			return false;
		}
		float num2 = float.MaxValue;
		for (int i = 0; i < num; i++)
		{
			RaycastHit raycastHit = ceilingCastHits[i];
			if (!(raycastHit.rigidbody == enemy.Rigidbody.rb) && !(raycastHit.distance >= num2))
			{
				_hit = raycastHit;
				num2 = raycastHit.distance;
			}
		}
		return num2 < float.MaxValue;
	}

	private bool CeilingBodyClear(Vector3 _position, Quaternion _rotation, bool _sweep = false)
	{
		Rigidbody rb = enemy.Rigidbody.rb;
		if (ceilingBodyColliders.Count == 0)
		{
			CapsuleCollider[] componentsInChildren = rb.GetComponentsInChildren<CapsuleCollider>();
			foreach (CapsuleCollider capsuleCollider in componentsInChildren)
			{
				if (capsuleCollider.attachedRigidbody == rb && !capsuleCollider.isTrigger && capsuleCollider.gameObject.layer == rb.gameObject.layer)
				{
					ceilingBodyColliders.Add(capsuleCollider);
				}
			}
		}
		if (ceilingBodyColliders.Count == 0)
		{
			return false;
		}
		Quaternion quaternion = _rotation * Quaternion.Inverse(rb.rotation);
		int num = 0;
		foreach (CapsuleCollider ceilingBodyCollider in ceilingBodyColliders)
		{
			if (!ceilingBodyCollider || !ceilingBodyCollider.enabled || !ceilingBodyCollider.gameObject.activeInHierarchy || ceilingBodyCollider.attachedRigidbody != rb)
			{
				continue;
			}
			num++;
			Vector3 lossyScale = ceilingBodyCollider.transform.lossyScale;
			lossyScale = new Vector3(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z));
			Vector3 direction;
			float num2;
			float num3;
			if (ceilingBodyCollider.direction == 0)
			{
				direction = Vector3.right;
				num2 = lossyScale.x;
				num3 = Mathf.Max(lossyScale.y, lossyScale.z);
			}
			else if (ceilingBodyCollider.direction == 1)
			{
				direction = Vector3.up;
				num2 = lossyScale.y;
				num3 = Mathf.Max(lossyScale.x, lossyScale.z);
			}
			else
			{
				direction = Vector3.forward;
				num2 = lossyScale.z;
				num3 = Mathf.Max(lossyScale.x, lossyScale.y);
			}
			float num4 = ceilingBodyCollider.radius * num3;
			float num5 = Mathf.Max(0f, ceilingBodyCollider.height * num2 * 0.5f - num4);
			Vector3 vector = _position + quaternion * (ceilingBodyCollider.transform.TransformPoint(ceilingBodyCollider.center) - rb.position);
			Vector3 vector2 = quaternion * ceilingBodyCollider.transform.TransformDirection(direction) * num5;
			if (_sweep)
			{
				Vector3 vector3 = _position - rb.position;
				float magnitude = vector3.magnitude;
				if (magnitude > 0.001f)
				{
					int num6 = Physics.CapsuleCastNonAlloc(vector - vector2 - vector3, vector + vector2 - vector3, num4 + 0.02f, vector3 / magnitude, ceilingCastHits, magnitude, groundMask, QueryTriggerInteraction.Ignore);
					if (num6 >= ceilingCastHits.Length)
					{
						return false;
					}
					for (int j = 0; j < num6; j++)
					{
						if (ceilingCastHits[j].rigidbody != rb)
						{
							return false;
						}
					}
				}
			}
			int num7 = Physics.OverlapCapsuleNonAlloc(vector - vector2, vector + vector2, num4 + 0.02f, ceilingOverlapHits, groundMask, QueryTriggerInteraction.Ignore);
			if (num7 >= ceilingOverlapHits.Length)
			{
				return false;
			}
			for (int k = 0; k < num7; k++)
			{
				if (ceilingOverlapHits[k].attachedRigidbody != rb)
				{
					return false;
				}
			}
		}
		return num > 0;
	}

	private void CeilingMovementOverride()
	{
		if (!CeilingActive)
		{
			return;
		}
		if ((bool)mounting)
		{
			mounting.OverrideDisableMounting(0.2f);
		}
		if (!CeilingPhysicsActive || !SemiFunc.IsMasterClientOrSingleplayer() || !enemy.HasRigidbody)
		{
			return;
		}
		enemy.Rigidbody.WarpDisable(0.2f);
		if (currentState != State.JumpLand)
		{
			enemy.Rigidbody.DisableFollowPosition(0.2f, 10f);
			enemy.Rigidbody.DisableFollowRotation(0.2f, 10f);
		}
		if (CeilingAttached)
		{
			CeilingVisionOverride();
			if (enemy.HasJump)
			{
				enemy.Jump.StuckDisable(0.2f);
			}
			enemy.Rigidbody.DeactivateCustomGravity(0.2f);
			if (enemy.HasGrounded)
			{
				enemy.Grounded.GroundedDisable(0.2f);
			}
		}
	}

	private void CeilingVisionOverride(float _time = 0.2f)
	{
		if (enemy.HasVision)
		{
			if (ceilingVision != enemy.Vision)
			{
				CeilingVisionReset();
			}
			ceilingVision = enemy.Vision;
			if (ceilingVisionDistanceOriginal < 0f)
			{
				ceilingVisionDistanceOriginal = ceilingVision.VisionDistance;
			}
			ceilingVision.VisionDistance = 17f;
			ceilingVision.OverridePlanarVision(base.transform.forward, _time);
			ceilingVisionTimer = _time;
		}
	}

	private void CeilingVisionTick()
	{
		ceilingVisionTimer = Mathf.Max(0f, ceilingVisionTimer - Time.deltaTime);
		if (ceilingVisionTimer <= 0f || !CeilingAttached)
		{
			CeilingVisionReset();
		}
	}

	private void CeilingVisionReset()
	{
		if ((bool)ceilingVision)
		{
			if (ceilingVisionDistanceOriginal >= 0f)
			{
				ceilingVision.VisionDistance = ceilingVisionDistanceOriginal;
			}
			ceilingVision.OverridePlanarVision(Vector3.zero, 0f);
		}
		ceilingVision = null;
		ceilingVisionDistanceOriginal = -1f;
		ceilingVisionTimer = 0f;
	}

	private void CeilingRotationOverride(float _time = 0.1f)
	{
		Rigidbody rb = enemy.Rigidbody.rb;
		if (ceilingRotationRigidbody != rb)
		{
			CeilingRotationReset();
		}
		ceilingRotationRigidbody = rb;
		if (ceilingMaxAngularVelocityOriginal < 0f)
		{
			ceilingMaxAngularVelocityOriginal = rb.maxAngularVelocity;
		}
		ceilingRotationOverrideTimer = Mathf.Max(ceilingRotationOverrideTimer, _time);
		rb.maxAngularVelocity = Mathf.Max(ceilingMaxAngularVelocityOriginal, Mathf.Max(90f, ceilingFlipSpeed) * (MathF.PI / 180f));
	}

	private void CeilingRotationOverrideTick()
	{
		ceilingRotationOverrideTimer = Mathf.Max(0f, ceilingRotationOverrideTimer - Time.deltaTime);
		if (ceilingRotationOverrideTimer <= 0f || !CeilingPhysicsActive)
		{
			CeilingRotationReset();
		}
	}

	private void CeilingRotationReset()
	{
		if ((bool)ceilingRotationRigidbody && ceilingMaxAngularVelocityOriginal >= 0f)
		{
			ceilingRotationRigidbody.maxAngularVelocity = ceilingMaxAngularVelocityOriginal;
		}
		ceilingRotationRigidbody = null;
		ceilingMaxAngularVelocityOriginal = -1f;
		ceilingRotationOverrideTimer = 0f;
	}

	private float CeilingTravelSpeed(float _groundSpeed)
	{
		return Mathf.Min(Mathf.Max(0.1f, ceilingMoveSpeed), Mathf.Max(0f, _groundSpeed) * 2f);
	}

	private float CeilingWiggleTick(bool _moving)
	{
		ceilingWiggleBlend = Mathf.MoveTowards(ceilingWiggleBlend, _moving ? 1f : 0f, Time.fixedDeltaTime * 8f);
		if (ceilingWiggleBlend <= 0f)
		{
			ceilingWigglePhase = 0f;
			return 0f;
		}
		ceilingWigglePhase = Mathf.Repeat(ceilingWigglePhase + Time.fixedDeltaTime * Mathf.Clamp(ceilingWiggleFrequency, 1f, 8f) * MathF.PI * 2f, MathF.PI * 2f);
		return Mathf.Sin(ceilingWigglePhase) * Mathf.Clamp(ceilingWiggleAngle, 0f, 5f) * ceilingWiggleBlend;
	}

	private void CeilingPhysicsTick()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !CeilingPhysicsActive || !enemy.HasRigidbody || enemy.IsStunned() || enemy.Rigidbody.grabbed || enemy.TeleportedTimer > 0f)
		{
			return;
		}
		Rigidbody rb = enemy.Rigidbody.rb;
		if (rb.isKinematic || enemy.Rigidbody.frozen || enemy.FreezeTimer > 0f || currentState == State.JumpLand)
		{
			return;
		}
		CeilingRotationOverride(Mathf.Max(0.2f, Time.fixedDeltaTime * 2f));
		CeilingMovementOverride();
		float target = ((ceilingState == CeilingState.Fall) ? 0f : 180f);
		ceilingRoll = Mathf.MoveTowards(ceilingRoll, target, Mathf.Max(90f, ceilingFlipSpeed) * Time.fixedDeltaTime);
		Quaternion quaternion = Quaternion.LookRotation(base.transform.forward, Vector3.up) * Quaternion.Euler(0f, 0f, ceilingRoll);
		NavMeshAgent navMeshAgent = (enemy.HasNavMeshAgent ? enemy.NavMeshAgent.Agent : null);
		bool moving = CeilingAttached && (bool)navMeshAgent && navMeshAgent.enabled && navMeshAgent.isOnNavMesh && navMeshAgent.hasPath && !enemy.NavMeshAgent.IsStopped() && Vector3.ProjectOnPlane(rb.linearVelocity, Vector3.up).sqrMagnitude > 0.0225f;
		float num = CeilingWiggleTick(moving);
		if (CeilingAttached && Mathf.Abs(num) > 0.001f)
		{
			Quaternion quaternion2 = Quaternion.AngleAxis(num, Vector3.up) * quaternion;
			if (CeilingBodyClear(rb.position, quaternion2, _sweep: true))
			{
				quaternion = quaternion2;
			}
		}
		(quaternion * Quaternion.Inverse(rb.rotation)).ToAngleAxis(out var angle, out var axis);
		if (angle > 180f)
		{
			angle -= 360f;
		}
		Vector3 vector = Vector3.ClampMagnitude(axis * (angle * (MathF.PI / 180f) * 18f), Mathf.Max(90f, ceilingFlipSpeed) * (MathF.PI / 180f));
		if (angle < 0.001f && angle > -0.001f)
		{
			vector = Vector3.zero;
		}
		rb.AddTorque(Vector3.ClampMagnitude((vector - rb.angularVelocity) * 24f, 160f), ForceMode.Acceleration);
		if (ceilingState == CeilingState.Rise)
		{
			if (Vector3.Dot(rb.transform.up, Vector3.down) > 0.94f && CeilingSupport(rb.position, out var _point) && Mathf.Abs(_point.y - rb.position.y) <= Mathf.Max(0.01f, ceilingContactTolerance) + Mathf.Max(0f, rb.linearVelocity.y) * Time.fixedDeltaTime)
			{
				ceilingPoint = _point;
				JumpVoicePlay(_landing: true);
				CeilingStateSet(CeilingState.Attached);
				enemy.Jump.SnatcherLandingComplete();
				UpdateState(JumpReturnStateGet());
				StuckRecoveryReset();
			}
			else
			{
				if (ceilingLaunchTimer <= 0f && rb.linearVelocity.y <= 0f)
				{
					CeilingDrop();
				}
				ceilingLaunchTimer = Mathf.Max(0f, ceilingLaunchTimer - Time.fixedDeltaTime);
			}
		}
		else if (CeilingAttached)
		{
			CeilingAttachedPhysicsTick();
		}
	}

	private bool CeilingFrontHoovesSupported()
	{
		if (!snatcherVisuals)
		{
			return false;
		}
		int num = 0;
		float num2 = Mathf.Max(0.01f, ceilingSurfaceTolerance);
		foreach (EnemySnatcherVisuals.GaitLeg gaitLeg in snatcherVisuals.gaitLegs)
		{
			if (gaitLeg != null && gaitLeg.frontLeg)
			{
				if (!gaitLeg.hoofTransform || gaitLeg.chain == null || gaitLeg.chain.bones == null || gaitLeg.chain.bones.Count == 0 || !gaitLeg.chain.bones[0])
				{
					return false;
				}
				Vector3 position = gaitLeg.hoofTransform.position;
				position.y = Mathf.Min(gaitLeg.chain.bones[0].position.y, position.y - 0.05f);
				float num3 = ceilingPoint.y + num2 - position.y;
				if (num3 <= 0f || !CeilingHit(position, Vector3.up, num3, out var _hit) || (bool)_hit.rigidbody || Vector3.Dot(_hit.normal, Vector3.down) < 0.98f || Mathf.Abs(_hit.point.y - ceilingPoint.y) > num2)
				{
					return false;
				}
				num++;
			}
		}
		return num == 2;
	}

	private void CeilingAttachedPhysicsTick()
	{
		Rigidbody rb = enemy.Rigidbody.rb;
		NavMeshAgent navMeshAgent = (enemy.HasNavMeshAgent ? enemy.NavMeshAgent.Agent : null);
		bool flag = CeilingSupport(rb.position, out var _point) && Mathf.Abs(_point.y - ceilingPoint.y) <= Mathf.Max(0.01f, ceilingSurfaceTolerance);
		float num = Mathf.SmoothStep(0f, 1f, ceilingStateTimer / Mathf.Max(0.1f, ceilingCrouchTime));
		float num2 = ceilingPoint.y + Mathf.Max(0f, ceilingCrouchHeight) * num;
		Vector3 vector = new Vector3(rb.position.x, num2, rb.position.z);
		bool flag2 = Mathf.Abs(num2 - rb.position.y) <= 1f && CeilingBodyClear(vector, rb.rotation, _sweep: true);
		if (!flag || !flag2)
		{
			CeilingDrop();
			if (!CeilingAttached)
			{
				return;
			}
			vector = ceilingSafePosition;
			if (!CeilingBodyClear(vector, rb.rotation, _sweep: true))
			{
				vector = rb.position;
			}
		}
		else
		{
			ceilingPoint = _point;
			ceilingSafePosition = rb.position;
		}
		if (CeilingScareDropTry())
		{
			return;
		}
		float num3 = vector.y - rb.position.y;
		if (rb.useGravity)
		{
			rb.AddForce(-Physics.gravity, ForceMode.Acceleration);
		}
		rb.AddForce(Vector3.up * Mathf.Clamp(num3 * 100f - rb.linearVelocity.y * 20f, -80f, 80f), ForceMode.Acceleration);
		if (!flag || !flag2)
		{
			CeilingNavigationFailed();
			CeilingMovementStop();
			Vector3 vector2 = Vector3.ProjectOnPlane(vector - rb.position, Vector3.up);
			rb.AddForce(Vector3.ClampMagnitude(vector2 * 20f, Mathf.Max(0.1f, ceilingMoveAcceleration)), ForceMode.Acceleration);
			return;
		}
		if (!snatcherVisuals || !snatcherVisuals.CeilingLandingReady())
		{
			if (!snatcherVisuals || snatcherVisuals.CeilingLandingFailed())
			{
				CeilingDrop();
				if (!CeilingAttached)
				{
					return;
				}
				if ((bool)snatcherVisuals)
				{
					snatcherVisuals.CeilingLandingRetry();
				}
			}
			if ((bool)navMeshAgent)
			{
				enemy.NavMeshAgent.Stop(0.1f);
			}
			CeilingMovementStop();
			ceilingBlockedTimer = 0f;
			return;
		}
		if (!navMeshAgent || !navMeshAgent.enabled || !navMeshAgent.isOnNavMesh || navMeshAgent.isOnOffMeshLink || (navMeshAgent.hasPath && !navMeshAgent.pathPending && navMeshAgent.pathStatus != NavMeshPathStatus.PathComplete))
		{
			CeilingNavigationFailed();
			if (CeilingAttached)
			{
				CeilingMovementStop();
			}
			return;
		}
		Vector3 vector3 = Vector3.ProjectOnPlane(navMeshAgent.steeringTarget - rb.position, Vector3.up);
		bool flag3 = navMeshAgent.hasPath && !navMeshAgent.pathPending && !enemy.NavMeshAgent.IsStopped();
		if ((flag3 || Vector3.ProjectOnPlane(rb.linearVelocity, Vector3.up).sqrMagnitude > 0.04f) && !CeilingFrontHoovesSupported())
		{
			CeilingNavigationFailed();
			if (CeilingAttached)
			{
				CeilingMovementStop();
				snatcherVisuals.CeilingLandingRetry();
			}
			return;
		}
		float num4 = CeilingTravelSpeed(navMeshAgent.speed);
		Vector3 vector4 = (flag3 ? Vector3.ClampMagnitude(vector3 * 4f, num4) : Vector3.zero);
		if (flag3 && vector3.sqrMagnitude > 0.01f)
		{
			Vector3 vector5 = vector3.normalized * Mathf.Max(0.25f, num4 * 0.2f);
			Vector3 position = rb.position + vector5;
			position.y = num2;
			if (!CeilingSupport(position, out var _point2) || Mathf.Abs(_point2.y - ceilingPoint.y) > Mathf.Max(0.01f, ceilingSurfaceTolerance) || !CeilingBodyClear(position, rb.rotation, _sweep: true))
			{
				CeilingNavigationFailed();
				if (CeilingAttached)
				{
					CeilingMovementStop();
				}
				return;
			}
			if (Vector3.ProjectOnPlane(rb.position - ceilingProgressPosition, Vector3.up).sqrMagnitude >= 0.01f)
			{
				ceilingProgressPosition = rb.position;
				ceilingBlockedTimer = 0f;
			}
			else if (vector3.magnitude > 0.25f)
			{
				ceilingBlockedTimer += Time.fixedDeltaTime;
			}
			if (ceilingBlockedTimer >= Mathf.Max(0.1f, ceilingBlockedTime))
			{
				CeilingNavigationFailed();
				if (CeilingAttached)
				{
					CeilingMovementStop();
				}
				return;
			}
		}
		else
		{
			ceilingBlockedTimer = 0f;
			ceilingProgressPosition = rb.position;
		}
		Vector3 vector6 = Vector3.ProjectOnPlane(rb.linearVelocity, Vector3.up);
		rb.AddForce(Vector3.ClampMagnitude((vector4 - vector6) * 10f, Mathf.Max(0.1f, ceilingMoveAcceleration)), ForceMode.Acceleration);
		Vector3 offset = Vector3.ProjectOnPlane(rb.position - navMeshAgent.transform.position, Vector3.up);
		if (offset.sqrMagnitude > 0.04f)
		{
			navMeshAgent.Move(offset);
		}
	}

	private void CeilingScareAggroTick(bool _aggro)
	{
		if (ceilingScareOpportunityTimer > 0f)
		{
			ceilingScareOpportunityTimer = Mathf.Max(0f, ceilingScareOpportunityTimer - Time.deltaTime);
			if (ceilingScareOpportunityTimer <= 0f)
			{
				ceilingScarePlayer = null;
			}
		}
		if (!_aggro)
		{
			ceilingScareNoAggroTimer = Mathf.Min(61f, ceilingScareNoAggroTimer + Time.deltaTime);
			return;
		}
		if (ceilingScareNoAggroTimer > 60f)
		{
			CeilingScareOpportunityTry();
		}
		ceilingScareNoAggroTimer = 0f;
	}

	private void CeilingScareOpportunityTry()
	{
		if (CeilingAttached && !CeilingStayRequired())
		{
			PlayerAvatar onVisionTriggeredPlayer = playerTarget;
			if (!PlayerTargetVisible() && enemy.HasVision)
			{
				onVisionTriggeredPlayer = enemy.Vision.onVisionTriggeredPlayer;
			}
			if (PlayerVisible(onVisionTriggeredPlayer) && onVisionTriggeredPlayer.isGrounded && CeilingScareLanding(onVisionTriggeredPlayer, out var _))
			{
				ceilingScarePlayer = onVisionTriggeredPlayer;
				ceilingScareOpportunityTimer = 0.5f;
				ceilingScareCheckTimer = 0f;
			}
		}
	}

	private bool CeilingScareDropTry()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !CeilingAttached || CeilingStayRequired() || ceilingScareOpportunityTimer <= 0f || ceilingScareCheckTimer > 0f)
		{
			return false;
		}
		ceilingScareCheckTimer = 0.2f;
		if (ceilingStateTimer < Mathf.Max(0.1f, ceilingCrouchTime) + 0.1f)
		{
			return false;
		}
		if (currentState != State.Idle && currentState != State.Roam && currentState != State.Investigate && currentState != State.DiscoverPlayer && currentState != State.Notice && currentState != State.Search && currentState != State.Chase)
		{
			return false;
		}
		if (tongueTargetType != TongueTargetType.None || tongueCommandState != TongueCommandState.Released)
		{
			return false;
		}
		PlayerAvatar playerAvatar = ceilingScarePlayer;
		if (!PlayerTargetLost() && playerTarget != playerAvatar)
		{
			return false;
		}
		if (!PlayerVisible(playerAvatar) || PlayerAttackCooldownActive(playerAvatar) || !playerAvatar.isGrounded || ((bool)playerAvatar.tumble && playerAvatar.tumble.isTumbling))
		{
			return false;
		}
		if (mainAttackCooldownTimer <= 0f && tongueAttackRecoveryTimer <= 0f && TongueAttackWithinRange(PlayerPosition(playerAvatar), tongueAttackRange))
		{
			return false;
		}
		if (!CeilingScareLanding(playerAvatar, out var _))
		{
			return false;
		}
		ceilingScareOpportunityTimer = 0f;
		ceilingScarePlayer = null;
		SetPlayerTarget(playerAvatar);
		ChaseVisionRefresh();
		Rigidbody rb = enemy.Rigidbody.rb;
		rb.AddForce(-Vector3.ProjectOnPlane(rb.linearVelocity, Vector3.up), ForceMode.VelocityChange);
		CeilingDrop();
		if (ceilingState == CeilingState.Fall)
		{
			CeilingScareVoicePlay();
		}
		return true;
	}

	private bool CeilingScareLanding(PlayerAvatar _player, out Vector3 _landing)
	{
		_landing = Vector3.zero;
		Rigidbody rb = enemy.Rigidbody.rb;
		if (!rb.useGravity || Mathf.Abs(rb.linearVelocity.y) > 0.5f)
		{
			return false;
		}
		Vector3 forward = Vector3.ProjectOnPlane((_player.localCamera ? _player.localCamera.GetOverrideTransform() : _player.transform).forward, Vector3.up);
		if (forward.sqrMagnitude < 0.01f)
		{
			return false;
		}
		Vector3 vector = Vector3.ProjectOnPlane(_player.transform.position - rb.worldCenterOfMass, Vector3.up);
		if (vector.sqrMagnitude < 0.01f)
		{
			return false;
		}
		Quaternion quaternion = Quaternion.LookRotation(vector.normalized, Vector3.up);
		Vector3 vector2 = Quaternion.Inverse(rb.rotation) * (rb.worldCenterOfMass - rb.position);
		Vector3 origin = rb.worldCenterOfMass - quaternion * vector2;
		origin.y = _player.transform.position.y + 1.5f;
		if (!CeilingHit(origin, Vector3.down, 3f, out var _hit) || (bool)_hit.rigidbody || Vector3.Dot(_hit.normal, Vector3.up) < 0.85f || Mathf.Abs(_hit.point.y - _player.LastNavmeshPosition.y) > 0.5f)
		{
			return false;
		}
		NavMeshAgent agent = enemy.NavMeshAgent.Agent;
		if (!NavMesh.SamplePosition(_hit.point, out var hit, 0.3f, agent.areaMask) || (hit.position - _hit.point).sqrMagnitude > 0.04f || NavMesh.Raycast(_player.LastNavmeshPosition, hit.position, out var _, agent.areaMask))
		{
			return false;
		}
		_landing = _hit.point + Vector3.up * 0.05f;
		Vector3 vector3 = _landing + quaternion * vector2;
		float height = rb.worldCenterOfMass.y - vector3.y;
		float num = 0f - Physics.gravity.y;
		if (!CeilingDropFlightTime(height, rb.linearVelocity.y, num, out var _time))
		{
			return false;
		}
		float gravity = num + (enemy.Rigidbody.gravity ? (Mathf.Max(0f, enemy.Rigidbody.customGravity) / rb.mass) : 0f);
		if (!CeilingDropFlightTime(height, rb.linearVelocity.y, gravity, out var _time2) || _time2 < 180f / Mathf.Max(90f, ceilingFlipSpeed) + 0.12f)
		{
			return false;
		}
		Vector3 player = _player.transform.position + Vector3.ProjectOnPlane(_player.rbVelocityRaw, Vector3.up) * _time;
		if (!CeilingScarePositionAllowed(_landing, _player.transform.position, forward, ceilingScareMinimumDistance, ceilingScareMaximumDistance, ceilingScareSideDistance) || !CeilingScarePositionAllowed(_landing, player, forward, ceilingScareMinimumDistance, ceilingScareMaximumDistance, ceilingScareSideDistance))
		{
			return false;
		}
		if (!CeilingScareFloorSupported(_landing, quaternion))
		{
			return false;
		}
		int num2 = Mathf.Clamp(Mathf.CeilToInt((rb.worldCenterOfMass - vector3).magnitude / 0.08f), 16, 128);
		for (int i = 0; i <= num2; i++)
		{
			float num3 = (float)i / (float)num2;
			Quaternion quaternion2 = Quaternion.Slerp(rb.rotation, quaternion, Mathf.Clamp01(num3 * _time2 * Mathf.Max(90f, ceilingFlipSpeed) / 180f));
			Vector3 vector4 = Vector3.Lerp(rb.worldCenterOfMass, vector3, num3);
			if (!CeilingBodyClear(vector4 - quaternion2 * vector2, quaternion2))
			{
				return false;
			}
		}
		return true;
	}

	private bool CeilingScareFloorSupported(Vector3 _position, Quaternion _rotation)
	{
		if (!suspension || suspension.suspensionPoints.Count != 4)
		{
			return false;
		}
		Rigidbody rb = enemy.Rigidbody.rb;
		foreach (Transform suspensionPoint in suspension.suspensionPoints)
		{
			if (!suspensionPoint)
			{
				return false;
			}
			Vector3 vector = Quaternion.Inverse(rb.rotation) * (suspensionPoint.position - rb.position);
			Vector3 origin = _position + _rotation * vector;
			if (!CeilingHit(origin, Vector3.down, Mathf.Max(0.1f, origin.y - _position.y + 0.25f), out var _hit) || (bool)_hit.rigidbody || Vector3.Dot(_hit.normal, Vector3.up) < 0.85f || Mathf.Abs(_hit.point.y - _position.y) > 0.25f)
			{
				return false;
			}
		}
		return true;
	}

	private static bool CeilingScarePositionAllowed(Vector3 _landing, Vector3 _player, Vector3 _forward, float _minimumDistance, float _maximumDistance, float _sideDistance)
	{
		_forward = Vector3.ProjectOnPlane(_forward, Vector3.up);
		if (_forward.sqrMagnitude < 0.01f)
		{
			return false;
		}
		_forward.Normalize();
		Vector3 vector = Vector3.ProjectOnPlane(_landing - _player, Vector3.up);
		float num = Vector3.Dot(vector, _forward);
		float num2 = Mathf.Max(1.5f, _minimumDistance);
		float num3 = Mathf.Max(num2, _maximumDistance);
		if (num >= num2 && num <= num3)
		{
			return (vector - _forward * num).sqrMagnitude <= Mathf.Pow(Mathf.Max(0.1f, _sideDistance), 2f);
		}
		return false;
	}

	private static bool CeilingDropFlightTime(float _height, float _speed, float _gravity, out float _time)
	{
		_time = 0f;
		if (_height <= 0f || _gravity <= 0f)
		{
			return false;
		}
		_time = (_speed + Mathf.Sqrt(_speed * _speed + 2f * _gravity * _height)) / _gravity;
		return _time > 0f;
	}

	private void CeilingDrop()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !CeilingActive || ceilingState == CeilingState.Fall || (CeilingStayRequired() && !enemy.IsStunned() && !enemy.Rigidbody.grabbed && enemy.TeleportedTimer <= 0f))
		{
			return;
		}
		if (ceilingState == CeilingState.Charge)
		{
			CeilingRecoveryFinish();
			return;
		}
		if (CeilingAttached)
		{
			jumpReturnState = currentState;
			jumpStartPosition = enemy.Rigidbody.rb.position;
			jumpTargetPosition = base.transform.position + base.transform.forward;
		}
		CeilingStateSet(CeilingState.Fall);
		if (enemy.HasJump)
		{
			enemy.Jump.SnatcherLandingRearm();
		}
		if (!enemy.IsStunned() && !BackKickActive)
		{
			UpdateState(State.Jump);
		}
	}

	private void CeilingStateFall()
	{
		JumpLandingBegin();
	}

	private void CeilingStateSet(CeilingState _state)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && ceilingState != _state)
		{
			if (_state == CeilingState.Charge)
			{
				TongueAttackCooldownsReset();
			}
			float num = ((_state == CeilingState.Attached) ? UnityEngine.Random.Range(8f, 15f) : 0f);
			if (SemiFunc.IsMultiplayer())
			{
				base.photonView.RPC("CeilingStateRPC", RpcTarget.All, (int)_state, (int)jumpReturnState, ceilingPoint, 0f, num);
			}
			else
			{
				CeilingStateRPC((int)_state, (int)jumpReturnState, ceilingPoint, 0f, num);
			}
		}
	}

	[PunRPC]
	private void CeilingStateRPC(int _state, int _returnState, Vector3 _point, float _elapsed, float _minimumStayTime, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info) || _state < 0 || _state > 4)
		{
			return;
		}
		if (Enum.IsDefined(typeof(State), _returnState))
		{
			jumpReturnState = (State)_returnState;
		}
		ceilingPoint = _point;
		if (this.ceilingState != (CeilingState)_state && (!TongueTerminalState(currentState) || _state == 0))
		{
			CeilingState ceilingState = this.ceilingState;
			this.ceilingState = (CeilingState)_state;
			if (!CeilingAttached)
			{
				CeilingVisionReset();
				ceilingScareOpportunityTimer = 0f;
				ceilingScarePlayer = null;
			}
			ceilingStateTimer = Mathf.Max(0f, _elapsed);
			ceilingMinimumStayTime = (CeilingAttached ? Mathf.Clamp(_minimumStayTime, 8f, 15f) : 0f);
			ceilingWanderTimer = 0f;
			ceilingWanderRetryTimer = 0f;
			ceilingBlockedTimer = 0f;
			ceilingNavigationTimer = 0f;
			if ((bool)enemy && enemy.HasRigidbody)
			{
				ceilingProgressPosition = enemy.Rigidbody.rb.position;
				ceilingSafePosition = ceilingProgressPosition;
				ceilingRoll = Vector3.Angle(Vector3.up, enemy.Rigidbody.transform.up);
			}
			if (this.ceilingState == CeilingState.Ground)
			{
				ceilingCooldownTimer = Mathf.Max(1f, ceilingJumpCooldown);
			}
			if ((bool)snatcherVisuals && (ceilingState == CeilingState.Attached || CeilingAttached))
			{
				snatcherVisuals.CeilingGroundingReset();
			}
			if ((ceilingState == CeilingState.Rise && CeilingAttached) || (ceilingState == CeilingState.Attached && this.ceilingState == CeilingState.Fall))
			{
				SoundPlay(soundLookUnder);
			}
			CeilingMovementOverride();
		}
	}

	private void FrustratedVoicePlay(int _index)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				base.photonView.RPC("FrustratedVoiceRPC", RpcTarget.All, _index);
			}
			else
			{
				FrustratedVoiceRPC(_index);
			}
		}
	}

	private void UpdateState(State _state)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || currentState == State.Despawn || (currentState == State.Death && _state != State.Despawn) || (riderPanicEjectKickTimer > 0f && !TongueTerminalState(_state) && _state != State.BackKickCharge && _state != State.BackKick && _state != State.BackKickRecover))
		{
			return;
		}
		if (CeilingActive && TongueTerminalState(_state))
		{
			CeilingStateSet(CeilingState.Ground);
		}
		bool flag = TongueTerminalState(_state);
		if (!flag && TongueTerminalReleaseBlocks(_state))
		{
			return;
		}
		if (JumpStateActive() && _state != State.JumpCharge && _state != State.Jump && _state != State.JumpLand && enemy.HasJump)
		{
			enemy.Jump.SnatcherLandingComplete();
			if (!suspension && enemy.HasRigidbody)
			{
				suspension = enemy.Rigidbody.GetComponent<EnemySnatcherSuspension>();
			}
			if ((bool)suspension)
			{
				suspension.JumpBodyHeightReset();
			}
		}
		if (currentState == State.TongueAttackTell && _state != State.TongueAttackTell)
		{
			TongueAttackTellReset();
		}
		if (currentState == State.DefensiveGrabShake && _state != State.DefensiveGrabShake)
		{
			DefensiveAttackPlayerCooldownSet(playerTarget);
		}
		if (!flag && currentState == State.TongueRelease && _state != State.TongueRelease && !TongueReleaseRetracted() && (stateTimerMax <= 0f || stateTimer < stateTimerMax))
		{
			tongueReleaseNextState = _state;
			return;
		}
		if (!flag && currentState == State.ThrowPhysObject && _state != State.ThrowPhysObject && tongueCommandState != TongueCommandState.Released && !TonguePhysObjectRetracted() && (stateTimerMax <= 0f || stateTimer < stateTimerMax))
		{
			tongueReleaseNextState = _state;
			return;
		}
		if (!flag && TonguePlayerReleaseRedirect(_state))
		{
			tongueReleaseNextState = _state;
			_state = State.TongueRelease;
		}
		if (!flag && TonguePhysObjectReleaseRedirect(_state, out var _releaseState))
		{
			if (_releaseState == State.TongueRelease)
			{
				tongueReleaseNextState = _state;
			}
			else
			{
				tonguePhysObjectReleaseNextState = _state;
			}
			_state = _releaseState;
		}
		if (currentState == State.RiderPanic && _state != State.RiderPanic && (_state != State.BackKickCharge || riderEjectState != RiderEjectState.Windup))
		{
			RiderDismount(_eject: false);
		}
		if (_state == currentState)
		{
			return;
		}
		_state = AttackPauseTransition(_state);
		if (_state == currentState)
		{
			return;
		}
		if (currentState == State.ThrowPhysObject || currentState == State.TongueRelease)
		{
			PhysObjectThrowStepReset();
		}
		TongueFlingWaveReset();
		if (_state != State.BackKickCharge && _state != State.BackKick)
		{
			RiderEjectReset();
		}
		if (_state != State.BackKickCharge && _state != State.BackKick && _state != State.BackKickRecover)
		{
			riderPanicEjectKickTimer = 0f;
		}
		if (TongueStateActive(currentState) && !TongueStateActive(_state))
		{
			TongueCommandRelease();
			tongueReleaseNextState = State.Idle;
			tonguePhysObjectReleaseNextState = State.ThrowPhysObject;
		}
		if (_state != State.TongueRelease && _state != State.DisarmPlayerItem && _state != State.DisarmPlayerItemHold && _state != State.DisarmPlayerItemRelease && _state != State.GrabPhysObject && _state != State.GrabPhysObjectHold && _state != State.GrabPhysObjectRelease && _state != State.ThrowPhysObject)
		{
			tonguePhysObjectTarget = null;
		}
		if (currentState == State.TonguePullOut && (_state == State.Grab || _state == State.DefensiveGrabShake))
		{
			tongueAttackCrouchTimer = 0f;
		}
		if (currentState == State.JumpLand && _state == State.Jump)
		{
			jumpLandRearmTimer = 0.1f;
		}
		currentState = _state;
		stateImpulse = true;
		stateTimer = 0f;
		stateTimerMax = 0f;
		if (currentState == State.Leave)
		{
			SemiFunc.EnemyLeaveStart(enemy);
		}
		if (SemiFunc.IsMultiplayer())
		{
			if (_state == State.Disappointed)
			{
				base.photonView.RPC("SetStateDisappointedRPC", RpcTarget.All, disappointedIndex);
			}
			else
			{
				base.photonView.RPC("UpdateStateRPC", RpcTarget.All, (int)_state);
			}
		}
	}

	private void SetStateJumpCharge(Vector3 _targetPosition, float _chargeTime)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				base.photonView.RPC("SetStateJumpChargeRPC", RpcTarget.All, _targetPosition, _chargeTime);
			}
			else
			{
				SetStateJumpChargeRPC(_targetPosition, _chargeTime);
			}
		}
	}

	private void SetPlayerTarget(PlayerAvatar _player)
	{
		if ((_player != playerTarget && CeilingTargetRetained()) || ((bool)_player && CeilingActive && (PlayerPosition(_player) - enemy.Rigidbody.rb.position).sqrMagnitude > 625f))
		{
			return;
		}
		PlayerTargetAssign(_player);
		ChaseVisionRefresh();
		if (SemiFunc.IsMultiplayer())
		{
			if (!_player)
			{
				base.photonView.RPC("SetPlayerTargetRPC", RpcTarget.Others, 0);
			}
			else if ((bool)_player.photonView)
			{
				base.photonView.RPC("SetPlayerTargetRPC", RpcTarget.Others, _player.photonView.ViewID);
			}
		}
	}

	private void PlayerTargetAssign(PlayerAvatar _player)
	{
		if (!(playerTarget == _player))
		{
			playerTarget = _player;
			lookUnderCheckFrame = -1;
			chaseDirectCheckTimer = 0f;
			chaseDirectPathTimer = 0f;
			chaseVisionMemoryTimer = 0f;
			chaseLastSeenPosition = Vector3.zero;
			searchGiveUpTimer = 0f;
		}
	}

	private void SetStateDiscoverPlayer(Vector3 _lookPosition)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				base.photonView.RPC("SetStateDiscoverPlayerRPC", RpcTarget.All, _lookPosition);
			}
			else
			{
				SetStateDiscoverPlayerRPC(_lookPosition);
			}
		}
	}

	private void SetStateNotice(int _index)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				base.photonView.RPC("SetStateNoticeRPC", RpcTarget.All, _index);
			}
			else
			{
				SetStateNoticeRPC(_index);
			}
		}
	}

	private void SetStateIdleBreaker(int _index, State _returnState)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				base.photonView.RPC("SetStateIdleBreakerRPC", RpcTarget.All, _index, (int)_returnState);
			}
			else
			{
				SetStateIdleBreakerRPC(_index, (int)_returnState);
			}
		}
	}

	private bool SetStateGrab(int _index)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return false;
		}
		if (TryGetTargetedPlayerHeldItem(out var _heldItem))
		{
			return SetStateGrabPhysObject(_heldItem, State.DisarmPlayerItem);
		}
		return SetStateTongueAttackTellPlayer(playerTarget, State.Grab, _index);
	}

	private bool SetStateGrabNow(int _index, PlayerAvatar _player)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return false;
		}
		if (!TongueCommandPlayer(_player))
		{
			return false;
		}
		if (SemiFunc.IsMultiplayer())
		{
			base.photonView.RPC("SetStateGrabRPC", RpcTarget.All, _index);
		}
		else
		{
			SetStateGrabRPC(_index);
		}
		return true;
	}

	private bool SetStateGrabPhysObject(PhysGrabObject _physGrabObject, State _state = State.GrabPhysObject)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return false;
		}
		if (_state != State.GrabPhysObject && _state != State.DisarmPlayerItem)
		{
			return false;
		}
		if (!_physGrabObject || !_physGrabObject.rb || _physGrabObject.rb.isKinematic)
		{
			return false;
		}
		if (TonguePhysObjectEquipped(_physGrabObject))
		{
			return false;
		}
		return SetStateTongueAttackTellPhysObject(_physGrabObject, _state);
	}

	private bool SetStateGrabPhysObjectNow(PhysGrabObject _physGrabObject, State _state)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return false;
		}
		if (_state != State.GrabPhysObject && _state != State.DisarmPlayerItem)
		{
			return false;
		}
		if (!_physGrabObject || !_physGrabObject.rb || _physGrabObject.rb.isKinematic)
		{
			return false;
		}
		if (TonguePhysObjectEquipped(_physGrabObject))
		{
			return false;
		}
		if (!TongueCommandPhysObject(_physGrabObject))
		{
			return false;
		}
		if (SemiFunc.IsMultiplayer())
		{
			base.photonView.RPC("SetStateGrabPhysObjectRPC", RpcTarget.All, _physGrabObject.photonView.ViewID, (int)_state);
		}
		else
		{
			SetStateGrabPhysObjectLocal(_physGrabObject, _state);
		}
		return true;
	}

	private bool SetStateTongueAttackTellPlayer(PlayerAvatar _player, State _nextState, int _grabIndex = 0)
	{
		if (CeilingTargetRetained() && _player != playerTarget)
		{
			return false;
		}
		if (attackPauseTimer > 0f)
		{
			return false;
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return false;
		}
		if (!_player || _player.isDisabled || _player.deadSet || !_player.tumble || EnemyDirector.instance.debugNoVision.Contains(_player.steamID))
		{
			return false;
		}
		bool flag = currentState == State.LookUnder && LookUnderAttackActive(_player) && lookUnderState == LookUnderState.Follow && lookUnderAttackAttempts > 0;
		if (!flag && PlayerAttackCooldownActive(_player))
		{
			return false;
		}
		if (!flag && TongueRetryState(_player) != State.Idle)
		{
			return false;
		}
		if (_nextState != State.Grab && _nextState != State.DefensiveGrabShake)
		{
			return false;
		}
		if (tongueTargetType != TongueTargetType.None || tongueCommandState != TongueCommandState.Released)
		{
			return false;
		}
		int viewID = 0;
		if (SemiFunc.IsMultiplayer())
		{
			if (!_player.photonView || _player.photonView.ViewID == 0)
			{
				return false;
			}
			viewID = _player.photonView.ViewID;
		}
		PlayerTargetAssign(_player);
		if (!flag && _nextState == State.Grab && BackKickApproachTry())
		{
			return true;
		}
		if (flag)
		{
			lookUnderAttackAttempts--;
		}
		SetStateTongueAttackTellSend(TongueTargetType.Player, viewID, _nextState, _grabIndex);
		return true;
	}

	private bool SetStateTongueAttackTellPhysObject(PhysGrabObject _physGrabObject, State _nextState)
	{
		if (attackPauseTimer > 0f)
		{
			return false;
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return false;
		}
		if (!_physGrabObject || !_physGrabObject.rb || _physGrabObject.rb.isKinematic)
		{
			return false;
		}
		if (_nextState != State.GrabPhysObject && _nextState != State.DisarmPlayerItem)
		{
			return false;
		}
		if (tongueTargetType != TongueTargetType.None || tongueCommandState != TongueCommandState.Released)
		{
			return false;
		}
		int viewID = 0;
		if (SemiFunc.IsMultiplayer())
		{
			if (!_physGrabObject.photonView || _physGrabObject.photonView.ViewID == 0)
			{
				return false;
			}
			viewID = _physGrabObject.photonView.ViewID;
		}
		tonguePhysObjectTarget = _physGrabObject;
		SetStateTongueAttackTellSend(TongueTargetType.PhysObject, viewID, _nextState, 0);
		return true;
	}

	private void SetStateTongueAttackTellSend(TongueTargetType _targetType, int _viewID, State _nextState, int _grabIndex)
	{
		bool flag = !CeilingActive && (currentState == State.LookUnder || (_targetType == TongueTargetType.Player && (PlayerTargetUnderSomething() || (tongueRetries.TryGetValue(playerTarget, out var value) && value.attemptCount % 2 == 1))));
		if (SemiFunc.IsMultiplayer())
		{
			base.photonView.RPC("SetStateTongueAttackTellRPC", RpcTarget.All, (int)_targetType, _viewID, (int)_nextState, _grabIndex, flag, LookUnderAttackActive(playerTarget) ? lookUnderAttackAttempts : (-1));
		}
		else
		{
			SetStateTongueAttackTellLocal(_targetType, _viewID, _nextState, _grabIndex, flag, LookUnderAttackActive(playerTarget) ? lookUnderAttackAttempts : (-1));
		}
	}

	private void SetStateTongueAttackTellLocal(TongueTargetType _targetType, int _viewID, State _nextState, int _grabIndex, bool _crouch, int _lookUnderAttempts)
	{
		if (TongueTerminalState(currentState) || DeathActive || tongueTargetType != TongueTargetType.None || tongueCommandState != TongueCommandState.Released)
		{
			return;
		}
		switch (_targetType)
		{
		case TongueTargetType.Player:
		{
			if (_nextState != State.Grab && _nextState != State.DefensiveGrabShake)
			{
				return;
			}
			PlayerAvatar playerAvatar = TonguePlayerFromViewID(_viewID);
			if (!playerAvatar || playerAvatar.isDisabled || playerAvatar.deadSet || !playerAvatar.tumble || EnemyDirector.instance.debugNoVision.Contains(playerAvatar.steamID))
			{
				return;
			}
			PlayerTargetAssign(playerAvatar);
			break;
		}
		case TongueTargetType.PhysObject:
		{
			if (_nextState != State.GrabPhysObject && _nextState != State.DisarmPlayerItem)
			{
				return;
			}
			PhysGrabObject physGrabObject = TonguePhysObjectFromViewID(_viewID);
			if (!physGrabObject || !physGrabObject.rb || physGrabObject.rb.isKinematic)
			{
				return;
			}
			tonguePhysObjectTarget = physGrabObject;
			break;
		}
		default:
			return;
		}
		if (_lookUnderAttempts >= 0)
		{
			lookUnderAttackPlayer = playerTarget;
			lookUnderAttackAttempts = Mathf.Clamp(_lookUnderAttempts, 0, 3);
		}
		tongueAttackTellTargetType = _targetType;
		tongueAttackTellTargetViewID = _viewID;
		tongueAttackTellNextState = _nextState;
		tongueAttackTellGrabIndex = _grabIndex;
		tongueAttackCrouchTimer = (_crouch ? (Mathf.Max(0.1f, tongueAttackTellTime) + TongueWhipDuration + Mathf.Max(0.1f, tonguePlayerCaptureTimeout) + 1f) : 0f);
		currentState = State.TongueAttackTell;
		stateImpulse = true;
		stateTimer = 0f;
		stateTimerMax = 0f;
	}

	private void SetStateGrabPhysObjectLocal(PhysGrabObject _physGrabObject, State _state)
	{
		if (!TongueTerminalState(currentState) && !DeathActive && (bool)_physGrabObject && (_state == State.GrabPhysObject || _state == State.DisarmPlayerItem) && tongueTargetType == TongueTargetType.PhysObject && tongueCommandState != TongueCommandState.Released && TonguePhysObjectMatchesView(_physGrabObject))
		{
			if (currentState == State.TongueAttackTell)
			{
				TongueAttackTellReset();
			}
			tonguePhysObjectTarget = _physGrabObject;
			if (_state == State.DisarmPlayerItem)
			{
				tonguePhysObjectDisarmSequence = tongueAppliedSequence;
			}
			tonguePhysObjectReleaseNextState = State.ThrowPhysObject;
			currentState = _state;
			stateImpulse = true;
			stateTimer = 0f;
			stateTimerMax = 0f;
		}
	}

	private void SetStateDisappointed(int _index)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			disappointedIndex = Mathf.Clamp(_index, 0, 2);
			UpdateState(State.Disappointed);
		}
	}

	internal void GroundingPoseSyncRequest()
	{
		if (SemiFunc.IsMultiplayer() && !SemiFunc.IsMasterClient())
		{
			base.photonView.RPC("GroundingPoseSyncRequestRPC", RpcTarget.MasterClient);
		}
	}

	internal void GroundingPoseSyncSend(byte[] _data)
	{
		if (SemiFunc.IsMultiplayer() && SemiFunc.IsMasterClient() && _data != null && _data.Length != 0)
		{
			base.photonView.RPC("GroundingPoseSyncRPC", RpcTarget.Others, _data);
		}
	}

	private bool GroundingPoseSyncSnapshot(Player _player)
	{
		if (!SemiFunc.IsMultiplayer() || !SemiFunc.IsMasterClient() || _player == null)
		{
			return false;
		}
		if (!snatcherVisuals)
		{
			return false;
		}
		byte[] array = snatcherVisuals.GroundingPoseSyncSnapshot();
		if (array == null || array.Length == 0)
		{
			return false;
		}
		base.photonView.RPC("GroundingPoseSyncRPC", _player, array);
		return true;
	}

	private IEnumerator GroundingPoseSyncRequestSend(Player _player)
	{
		WaitForEndOfFrame _wait = new WaitForEndOfFrame();
		for (int _attempt = 0; _attempt < 6; _attempt++)
		{
			if (!SemiFunc.IsMasterClient())
			{
				break;
			}
			if (_player == null)
			{
				break;
			}
			if (!snatcherVisuals && (bool)enemy && (bool)enemy.EnemyParent)
			{
				snatcherVisuals = enemy.EnemyParent.GetComponentInChildren<EnemySnatcherVisuals>(includeInactive: true);
			}
			if ((bool)snatcherVisuals)
			{
				snatcherVisuals.GroundingPoseSyncWake();
			}
			yield return _wait;
			if (GroundingPoseSyncSnapshot(_player))
			{
				break;
			}
		}
	}

	[PunRPC]
	private void GroundingPoseSyncRequestRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.IsMasterClient() && _info.Sender != null)
		{
			int actorNumber = _info.Sender.ActorNumber;
			double time = PhotonNetwork.Time;
			if (!groundingPoseSyncRequestTimes.TryGetValue(actorNumber, out var value) || !(time - value < 0.25))
			{
				groundingPoseSyncRequestTimes[actorNumber] = time;
				StartCoroutine(GroundingPoseSyncRequestSend(_info.Sender));
			}
		}
	}

	[PunRPC]
	private void GroundingPoseSyncRPC(byte[] _data, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && (bool)snatcherVisuals)
		{
			float age = Mathf.Max(0f, (float)(PhotonNetwork.Time - _info.SentServerTime));
			int senderActor = ((_info.Sender != null) ? _info.Sender.ActorNumber : (-1));
			snatcherVisuals.ApplyGroundingPoseSync(_data, age, senderActor);
		}
	}

	[PunRPC]
	private void TongueCommandRPC(int _sequence, int _targetType, int _commandState, int _viewID, Vector3 _targetPoint, bool _playSound, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && _targetType >= 0 && _targetType <= 3 && _commandState >= 0 && _commandState <= 4 && (_targetType != 0 || _commandState == 0) && (_targetType == 0 || _commandState != 0))
		{
			TongueCommandApply(_sequence, (TongueTargetType)_targetType, (TongueCommandState)_commandState, _viewID, _targetPoint, _playSound);
		}
	}

	[PunRPC]
	private void TongueWhipBlockRPC(Vector3 _point, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && TonguePointValid(_point) && currentState == State.TongueDud && tongueTargetType == TongueTargetType.Point)
		{
			tongueTargetPoint = _point;
			if ((bool)tonguePointTargetTransform)
			{
				tonguePointTargetTransform.position = _point;
			}
		}
	}

	[PunRPC]
	private void SetStateJumpChargeRPC(Vector3 _targetPosition, float _chargeTime, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && !TongueTerminalState(currentState) && !DeathActive)
		{
			jumpTargetPosition = _targetPosition;
			jumpChargeTime = Mathf.Max(0.1f, _chargeTime);
			if (currentState != State.JumpCharge)
			{
				currentState = State.JumpCharge;
				stateImpulse = true;
				stateTimer = 0f;
				stateTimerMax = 0f;
			}
		}
	}

	[PunRPC]
	private void JumpStateSnapshotRPC(int _state, Vector3 _targetPosition, float _stateTimer, float _stateTimerMax, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && !TongueTerminalState(currentState) && !DeathActive && _state >= 30 && _state <= 32)
		{
			jumpTargetPosition = _targetPosition;
			currentState = (State)_state;
			stateImpulse = false;
			stateTimerMax = Mathf.Max(0f, _stateTimerMax);
			stateTimer = Mathf.Clamp(_stateTimer, 0f, stateTimerMax);
		}
	}

	[PunRPC]
	private void UpdateStateRPC(int _state, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info) || _state < 0 || _state > 47)
		{
			return;
		}
		if (currentState != State.Despawn && (currentState != State.Death || _state == 16) && (!DeathActive || TongueTerminalState((State)_state)) && currentState != (State)_state)
		{
			TongueFlingWaveReset();
			if (currentState == State.TongueAttackTell && _state != 28)
			{
				TongueAttackTellReset();
			}
			if (_state != 26 && _state != 21 && _state != 23 && _state != 25 && _state != 19 && _state != 22 && _state != 24 && _state != 20)
			{
				tonguePhysObjectTarget = null;
			}
			if (currentState == State.TonguePullOut && (_state == 7 || _state == 18))
			{
				tongueAttackCrouchTimer = 0f;
			}
			if (currentState == State.JumpLand && _state == 31)
			{
				jumpLandRearmTimer = 0.1f;
			}
			currentState = (State)_state;
			stateImpulse = true;
			stateTimer = 0f;
			stateTimerMax = 0f;
		}
	}

	[PunRPC]
	private void TongueFlingWaveRPC(int _sequence, Vector3 _offset, float _duration, int _timestamp, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && base.isActiveAndEnabled && _sequence == tongueAppliedSequence && tongueCommandState == TongueCommandState.Attached && (currentState == State.ThrowPhysObject || currentState == State.TongueRelease) && float.IsFinite(_duration) && !(_duration <= 0f) && float.IsFinite(_offset.x) && float.IsFinite(_offset.y) && float.IsFinite(_offset.z))
		{
			tongueFlingWaveOffset = Vector3.ClampMagnitude(_offset, 0.9f);
			tongueFlingWaveDuration = _duration;
			tongueFlingWaveTimestamp = _timestamp;
		}
	}

	[PunRPC]
	private void TonguePlayerReachedRPC(int _sequence, int _viewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.IsMasterClient() && tongueTargetType == TongueTargetType.Player && (tongueCommandState == TongueCommandState.Shoot || tongueCommandState == TongueCommandState.Attached) && _sequence == tongueAppliedSequence && _viewID == tongueTargetViewID)
		{
			TongueTargetResolve();
			if ((bool)playerTarget && SemiFunc.OwnerOnlyRPC(_info, playerTarget.photonView))
			{
				tonguePlayerReachedSequence = _sequence;
				PlayerTumbleForce();
			}
		}
	}

	[PunRPC]
	private void TonguePhysObjectWrapReadyRPC(int _sequence, int _viewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.IsMasterClient() && currentState == State.DisarmPlayerItem && _sequence == tongueAppliedSequence && _viewID == tongueTargetViewID && (bool)playerTarget && SemiFunc.OwnerOnlyRPC(_info, playerTarget.photonView))
		{
			tonguePhysObjectWrapReadySequence = _sequence;
		}
	}

	[PunRPC]
	private void TonguePhysObjectUnwrapReadyRPC(int _sequence, int _viewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.IsMasterClient() && (currentState == State.DisarmPlayerItemRelease || currentState == State.ThrowPhysObject || currentState == State.TongueRelease) && tongueTargetType == TongueTargetType.PhysObject && tonguePhysObjectDisarmSequence == _sequence && _sequence == tongueAppliedSequence && _viewID == tongueTargetViewID && (bool)playerTarget && SemiFunc.OwnerOnlyRPC(_info, playerTarget.photonView))
		{
			tonguePhysObjectUnwrapReadySequence = _sequence;
		}
	}

	[PunRPC]
	private void TonguePlayerUnwrapReadyRPC(int _sequence, int _viewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.IsMasterClient() && currentState == State.TongueRelease && tongueTargetType == TongueTargetType.Player && _sequence == tongueAppliedSequence && _viewID == tongueTargetViewID && (bool)playerTarget && SemiFunc.OwnerOnlyRPC(_info, playerTarget.photonView))
		{
			tonguePlayerUnwrapReadySequence = _sequence;
		}
	}

	[PunRPC]
	private void FrustratedVoiceRPC(int _index, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			PlayDisappointed(Mathf.Clamp(_index, 0, 2));
		}
	}

	[PunRPC]
	private void SetPlayerTargetRPC(int _photonViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		if (_photonViewID == 0)
		{
			PlayerTargetAssign(null);
			return;
		}
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if (item.photonView.ViewID == _photonViewID)
			{
				PlayerTargetAssign(item);
				break;
			}
		}
	}

	[PunRPC]
	private void SetStateDiscoverPlayerRPC(Vector3 _lookPosition, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && !TongueTerminalState(currentState) && !DeathActive)
		{
			discoverLookPosition = _lookPosition;
			if (currentState == State.DiscoverPlayer)
			{
				stateTimer = 0f;
				return;
			}
			currentState = State.DiscoverPlayer;
			stateImpulse = true;
			stateTimer = 0f;
			stateTimerMax = 0f;
		}
	}

	[PunRPC]
	private void SetStateNoticeRPC(int _index, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && !TongueTerminalState(currentState) && !DeathActive)
		{
			noticeIndex = _index;
			if (currentState != State.Notice)
			{
				currentState = State.Notice;
				stateImpulse = true;
				stateTimer = 0f;
				stateTimerMax = 0f;
			}
		}
	}

	[PunRPC]
	private void RearingRecoverRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && IdleBreakerIsRearing())
		{
			RearingStateSet(RearingState.Recover);
		}
	}

	[PunRPC]
	private void SetStateIdleBreakerRPC(int _index, int _returnState, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && !TongueTerminalState(currentState) && !DeathActive)
		{
			idleBreakerIndex = _index;
			idleBreakerReturnState = ((!IdleBreakerStateAllowed((State)_returnState)) ? State.Idle : ((State)_returnState));
			if (currentState != State.IdleBreaker)
			{
				currentState = State.IdleBreaker;
				stateImpulse = true;
				stateTimer = 0f;
				stateTimerMax = 0f;
			}
		}
	}

	[PunRPC]
	private void SetStateTonguePullOutRPC(int _nextState, int _grabIndex, int _lookUnderAttempts, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && !TongueTerminalState(currentState) && !DeathActive && (_nextState == 7 || _nextState == 18) && tongueTargetType == TongueTargetType.Player && tongueCommandState != TongueCommandState.Released && currentState != State.TonguePullOut)
		{
			if (_lookUnderAttempts >= 0)
			{
				lookUnderAttackPlayer = playerTarget;
				lookUnderAttackAttempts = Mathf.Clamp(_lookUnderAttempts, 0, 3);
			}
			tonguePullOutNextState = (State)_nextState;
			grabIndex = _grabIndex;
			tongueAttackCrouchTimer = Mathf.Max(0.1f, tonguePullOutTime) + 0.5f;
			currentState = State.TonguePullOut;
			stateImpulse = true;
			stateTimer = 0f;
			stateTimerMax = 0f;
		}
	}

	[PunRPC]
	private void SetStateGrabRPC(int _index, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && !TongueTerminalState(currentState) && !DeathActive)
		{
			if (currentState == State.TongueAttackTell)
			{
				TongueAttackTellReset();
			}
			grabIndex = _index;
			tonguePhysObjectTarget = null;
			if (tongueTargetType == TongueTargetType.Player && tongueCommandState != TongueCommandState.Released && currentState != State.Grab)
			{
				currentState = State.Grab;
				stateImpulse = true;
				stateTimer = 0f;
				stateTimerMax = 0f;
			}
		}
	}

	[PunRPC]
	private void SetStateGrabPhysObjectRPC(int _photonViewID, int _state, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info) || TongueTerminalState(currentState) || DeathActive)
		{
			return;
		}
		if ((_state != 19 && _state != 21) || tongueTargetType != TongueTargetType.PhysObject || tongueCommandState == TongueCommandState.Released || tongueTargetViewID != _photonViewID)
		{
			return;
		}
		PhotonView photonView = PhotonView.Find(_photonViewID);
		if ((bool)photonView)
		{
			PhysGrabObject physGrabObject = photonView.GetComponent<PhysGrabObject>();
			if (!physGrabObject)
			{
				physGrabObject = photonView.GetComponentInParent<PhysGrabObject>();
			}
			if (!physGrabObject)
			{
				physGrabObject = photonView.GetComponentInChildren<PhysGrabObject>();
			}
			if ((bool)physGrabObject)
			{
				SetStateGrabPhysObjectLocal(physGrabObject, (State)_state);
			}
		}
	}

	[PunRPC]
	private void SetStateTongueAttackTellRPC(int _targetType, int _viewID, int _nextState, int _grabIndex, bool _crouch, int _lookUnderAttempts, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && !TongueTerminalState(currentState) && !DeathActive && _targetType >= 1 && _targetType <= 2 && _nextState >= 0 && _nextState <= 28)
		{
			SetStateTongueAttackTellLocal((TongueTargetType)_targetType, _viewID, (State)_nextState, _grabIndex, _crouch, _lookUnderAttempts);
		}
	}

	[PunRPC]
	private void SetStateDisappointedRPC(int _index, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info) || TongueTerminalState(currentState) || DeathActive)
		{
			return;
		}
		disappointedIndex = Mathf.Clamp(_index, 0, 2);
		if (currentState != State.Disappointed)
		{
			if (currentState == State.TongueAttackTell)
			{
				TongueAttackTellReset();
			}
			tonguePhysObjectTarget = null;
			currentState = State.Disappointed;
			stateImpulse = true;
			stateTimer = 0f;
			stateTimerMax = 0f;
		}
	}
}
