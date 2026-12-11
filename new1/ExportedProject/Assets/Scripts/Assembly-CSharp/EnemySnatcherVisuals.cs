using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

[DefaultExecutionOrder(20)]
public class EnemySnatcherVisuals : MonoBehaviour
{
	private enum MotionGaitKind
	{
		Walk = 0,
		Trot = 1,
		Canter = 2,
		Gallop = 3,
		Side = 4
	}

	private enum StopState
	{
		None = 0,
		Footing = 1,
		Collapse = 2,
		Settle = 3,
		Idle = 4
	}

	private enum FootingStepFinishState
	{
		None = 0,
		Step = 1,
		Release = 2
	}

	private enum SpecialPoseState
	{
		Main = 0,
		Rearing = 1,
		RearingSettle = 2,
		JumpCharge = 3,
		Jump = 4,
		JumpLand = 5,
		Stun = 6,
		StunRecover = 7,
		BackKickCharge = 8,
		BackKick = 9,
		BackKickRecover = 10
	}

	private enum StunRecoveryState
	{
		None = 0,
		Pose = 1,
		Walk = 2,
		Settle = 3,
		Fallback = 4,
		Grounded = 5,
		Released = 6
	}

	private enum RearingRecoveryState
	{
		None = 0,
		Pose = 1,
		Grounding = 2,
		Complete = 3,
		Released = 4
	}

	private enum CeilingLandingLegState
	{
		None = 0,
		Pose = 1,
		Grounding = 2,
		Settled = 3,
		Failed = 4
	}

	private enum JumpLandingLegState
	{
		None = 0,
		Pose = 1,
		Walk = 2,
		Grounding = 3,
		Settled = 4,
		Released = 5
	}

	[Serializable]
	public class GaitLeg
	{
		public string chainName;

		[Tooltip("on = steps steer by the front velocity tracker, off = by the back one")]
		public bool frontLeg;

		[Range(0f, 1f)]
		public float walkPhaseOffset;

		[Range(0f, 1f)]
		public float trotPhaseOffset;

		[Range(0f, 1f)]
		public float runPhaseOffset;

		internal BotSystemSpringPoseAnimatorWalk.WalkChain chain;

		internal Transform hoofTransform;

		internal ParticleSystem hoofSwingParticles;

		internal float hoofSwingTimer;

		internal int previousFlailCycle = -1;

		internal bool previousPlantActive;

		internal bool previousEndpointGrounded;

		internal bool previousGroundContact;

		internal bool stunRecoveryLifted;

		internal bool stunRecoveryGrounded;

		internal float landingImpulseTimer;

		internal float hoofstepCooldownTimer;

		internal float phaseOffsetVelocity;

		internal float stopPhaseStart;

		internal float stopSteerYaw;

		internal float stopSteerLead;

		internal float stopPeakDistance;

		internal float stopDelay;

		internal bool stopStepStarted;

		internal float stopStepStartTime;

		internal float stopSplineCollapseStartTime = -1f;

		internal float stopSplineHorizontalStart;

		internal float stopVerticalApplied;

		internal float stopForceTimer;

		internal bool stopFootingLatched;

		internal bool stopRelatchBlocked;

		internal int stopRelatchCount;

		internal Vector3 locomotionAnchorLocal;

		internal Vector3 locomotionVelocity;

		internal Vector3 directionSmoothed;

		internal float speed;
	}

	private enum GaitTravelDirection
	{
		Forward = 0,
		Backward = 1
	}

	public Enemy enemy;

	public EnemySnatcher enemySnatcher;

	public BotSystemSpringPoseAnimator poseAnimator;

	public BotSystemSpringPoseAnimatorPose stunPose;

	public BotSystemSpringPoseAnimatorPose rearingPose;

	public string rearingPoseName = "rearing";

	public ParticleSystem hoofSwingParticleSource;

	public Vector3 hoofSwingOffset = new Vector3(0f, -0.03f, 0.07f);

	public Vector3 hoofSwingSize = new Vector3(0.18f, 0.16f, 0.22f);

	public Sound soundFrontPunchFlail = new Sound
	{
		Sounds = Array.Empty<AudioClip>(),
		Volume = 0.24f,
		Pitch = 1.5f,
		PitchRandom = 0.3f,
		Doppler = 0f
	};

	public float frontPunchFlailSpeed = 4.25f;

	[Range(0f, 60f)]
	public float frontPunchLegSwing = 55f;

	[Range(0f, 30f)]
	public float frontPunchHeadNod = 14f;

	public BotSystemSpringPoseAnimatorPose jumpChargePose;

	public string jumpChargePoseName = "jump charge";

	public BotSystemSpringPoseAnimatorPose jumpPose;

	public string jumpPoseName = "jump";

	public BotSystemSpringPoseAnimatorWalk walkSystem;

	private EnemySnatcherTeleportVisual teleportVisual;

	public float rearingPoseBlendTime = 0.14f;

	[Tooltip("speeds up both the spring response and idle curves while the rearing legs are pose driven")]
	public float rearingPoseMotionSpeed = 1.8f;

	public float rearingGroundingStableTime = 0.08f;

	[Tooltip("maximum time the front legs get to settle after the rearing pose releases")]
	public float rearingGroundingTimeout = 0.6f;

	public float ceilingGroundingTimeout = 1.5f;

	public float ceilingGroundingStableTime = 0.08f;

	public float ceilingFootApproachSpeed = 3f;

	public float jumpLandingPoseBlendTime = 0.06f;

	[Range(0f, 45f)]
	public float jumpLandingBodyPitch = 14f;

	[Range(0f, 70f)]
	public float jumpLandingHeadPitch = 55f;

	public float jumpLandingHeadClearance = 0.08f;

	[Range(0f, 60f)]
	public float jumpLandingNeckMaxPitch = 45f;

	[Range(0f, 1f)]
	public float jumpLandingFrontLegUnfold = 0.65f;

	public float jumpLandingFrontReach = 0.5f;

	public float jumpLandingWalkCadence = 0.65f;

	public float jumpLandingGroundingStableTime = 0.08f;

	public float jumpLandingGroundingTimeout = 0.65f;

	public float jumpLandingNearbyFootingRadius = 0.35f;

	public float jumpLandingFootApproachSpeed = 3f;

	public float jumpLandingLocomotionHoldTime = 0.04f;

	public float stunGroundingReleaseTime = 0.25f;

	[Range(0.1f, 1f)]
	public float stunFootingRecoveryTime = 1f;

	public float stunFootingRecoveryCadence = 2f;

	public float stunFootingSettleTime = 0.15f;

	public float stunFootingRetryTime = 1.5f;

	public int stunFootingRetryCount = 2;

	public float stunFootingSafeReleaseTime = 1f;

	[Tooltip("front reference marker.. its bind offset from the locomotion root gives a steady front-end velocity while turning")]
	public FakeVelocities fakeVelocitiesFront;

	[Tooltip("back reference marker... its bind offset from the locomotion root gives the hind-end velocity for pivot strides without suspension wobble")]
	public FakeVelocities fakeVelocitiesBack;

	[Tooltip("the SemiTentacle in the muzzle.. TongueFlick, TongueCurl, TongueWave and TongueMotion just pass through to it so animation events can call them")]
	public SemiTentacle tongue;

	[Tooltip("meters the body travels per complete hoof cycle. this includes the swing part, so it's longer than the hoof's ground stroke")]
	public float strideLength = 1.9f;

	public float sideStepStrideLength = 0.6f;

	[Range(90f, 135f)]
	public float sideStepSteerAngle = 110f;

	public float sideStepLateralReach = 0.45f;

	public float sideStepLeadPerSpeed = 0.14f;

	public float sideStepLeadMax = 0.18f;

	[Tooltip("end speeds below this count as standing completely still, so physics jitter never twitches the legs. also where an active gait stops.")]
	public float moveSpeedThreshold = 0.1f;

	[Tooltip("end speed needed to START the gait. keep this above the settle wobble so stopping never restarts the legs.")]
	public float moveSpeedEnter = 0.25f;

	[Tooltip("seconds the speed must stay above the start threshold before the gait kicks in. single physics spikes can never restart the legs.")]
	public float moveStartTime = 0.12f;

	[Tooltip("slowest cadence the legs are allowed to cycle at")]
	public float cadenceMin = 0.25f;

	[Tooltip("fastest cadence the legs are allowed to cycle at")]
	public float cadenceMax = 3.9f;

	[Tooltip("compact placement cadence used while starting, slowing and turning in place")]
	public float compactStepCadence = 0.85f;

	[Tooltip("body speed where walk timing starts changing into a diagonal trot")]
	public float trotBlendStart = 1.25f;

	[Tooltip("body speed where the horse is fully trotting")]
	public float trotBlendEnd = 2.2f;

	[Tooltip("fake velocity speed where canter starts changing into the full gallop loop")]
	public float runBlendStart = 13.26f;

	[Tooltip("fake velocity speed where the horse is fully galloping")]
	public float runBlendEnd = 15.6f;

	[Tooltip("how fast the leg timing slides between each gait")]
	public float gaitBlendSpeed = 1.5f;

	[Tooltip("response time for walk, trot and gallop timing to ease into each other")]
	public float gaitBlendSmoothTime = 0.18f;

	[Tooltip("stride length multiplier at a full trot")]
	public float trotStrideScale = 1.35f;

	[Tooltip("stride length multiplier at a full gallop, so the legs reach instead of churning")]
	public float runStrideScale = 2f;

	[Tooltip("maximum horizontal spline scale at a full gallop")]
	public float gallopSplineStrideScale = 1f;

	[Tooltip("cycles per second the gait can gain each second")]
	public float cadenceAcceleration = 7f;

	[Tooltip("cycles per second the gait can lose each second")]
	public float cadenceDeceleration = 9f;

	[Tooltip("response time for cadence when accelerating")]
	public float cadenceAccelerationSmoothTime = 0.12f;

	[Range(0f, 0.2f)]
	public float cadencePredictionTime = 0.1f;

	[Tooltip("response time for cadence when slowing into a stand")]
	public float cadenceDecelerationSmoothTime = 0.2f;

	[Tooltip("meters the steps lead ahead of the body per meter per second of speed, so the feet land where it is headed")]
	public float stepLeadPerSpeed = 0.05f;

	public float stepLeadMax = 0.35f;

	[Range(0f, 1f)]
	public float gallopStepLeadScale = 0.35f;

	public float footingMinimumRadius = 0.18f;

	public float footingMaximumInset = 1.25f;

	public float footingInsetStepTime = 0.22f;

	public float footingSearchInterval = 0.05f;

	[Tooltip("how fast the step direction follows the actual movement direction")]
	public float directionBlendSpeed = 6f;

	[Tooltip("response time for individual leg timing when gait offsets change")]
	public float phaseOffsetSmoothTime = 0.16f;

	[Tooltip("maximum degrees per second an individual leg timing offset can move")]
	public float phaseOffsetMaxSpeed = 240f;

	[Range(0.05f, 0.75f)]
	[Tooltip("maximum fraction of normal spline speed used to retime a leg. below 1 keeps the leg always moving forward through the whole spline instead of skipping or reversing its lift arc")]
	public float phaseSpeedWarp = 0.35f;

	[Range(0f, 1f)]
	[Tooltip("local sideways travel ratio where the Sideways motion clips begin blending in")]
	public float sideStepBlendStart = 0.2f;

	[Range(0f, 1f)]
	[Tooltip("local sideways travel ratio where the Sideways motion clips fully replace the forward clips")]
	public float sideStepBlendEnd = 0.75f;

	[Tooltip("response time for forward and sideways spline shapes to lerp into each other")]
	public float sideStepBlendSmoothTime = 0.12f;

	[Tooltip("final smoothing applied by the spline library while blending both motion shape and clip playback speed")]
	public float motionShapeBlendTime = 0.14f;

	[Tooltip("seconds between the start of each leg's final spline collapse")]
	public float stopStepStagger = 0.07f;

	[Tooltip("fastest the standing alignment can collapse horizontally. the spline length follows speed and can take longer")]
	public float stopSplineHorizontalCollapseTime = 0.14f;

	[Tooltip("seconds the remaining vertical lift takes to settle into the grounded standing point after horizontal travel is gone")]
	public float stopSplineVerticalCollapseTime = 0.13f;

	[HideInInspector]
	[Tooltip("seconds each hoof takes to rise through the lift half of its recovery arc")]
	public float stopStepLiftTime = 0.1f;

	[HideInInspector]
	[Tooltip("seconds each lifted hoof takes to plant into its standing pose")]
	public float stopStepPlantTime = 0.11f;

	[Tooltip("seconds a partially planted recovery leg takes to regain full gait influence if movement restarts")]
	public float stopRestartBlendTime = 0.1f;

	[Tooltip("leg speed that breaks out of an in-progress stop. sits well above the stop threshold so speed noise during a slowdown can never cancel and reset the settling legs")]
	public float stopRestartSpeed = 0.5f;

	[Tooltip("seconds the restart speed must hold before the stop cancels, so a single noisy frame never yanks a settling leg back into gait")]
	public float stopRestartTime = 0.06f;

	[Tooltip("seconds the leg speed must stay under the stop threshold before the settle begins. long enough to swallow one noisy velocity frame, short enough that the collapse still rides the real slowdown")]
	public float stopRequestTime = 0.05f;

	[Tooltip("smoothed speed under which an active braking run already begins the stop collapse, so the squash and the quick settle steps play WHILE the horse slows instead of after it has halted. an aborted brake cancels through the normal restart path")]
	public float stopBeginSpeed = 1.2f;

	[Tooltip("how much quicker than the compact cadence the legs cycle as the stop settles. the squashing strides plus this speed-up read as rapid tiny steps dying out into the stand")]
	public float stopSettleCadenceScale = 2.25f;

	[Tooltip("distance a hoof may sit from its grounded standing point and still count as down. each leg keeps its full lift until its own hoof lands home, then that leg settles")]
	public float stopSettleFootTolerance = 0.05f;

	[Tooltip("seconds after a leg's horizontal squash finishes before its vertical settle proceeds anyway, so one blocked hoof can never hold its leg open forever. the standing watchdogs re-foot it afterwards")]
	public float stopSettleForceTime = 0.5f;

	[Tooltip("horizontal physical body speed below which landed stop hooves stay settled instead of starting another correction step")]
	public float stopSettleMotionSpeed = 0.15f;

	[Tooltip("speed below which braking raises the step rate toward the settle cadence. slowing down = quicker, smaller steps, the way a horse trots itself down into a stop")]
	public float stopCadenceRampSpeed = 2.5f;

	[Tooltip("deceleration of the smoothed gait speed that counts as braking. the quick-step ramp engages only while genuinely slowing and releases on its own right after")]
	public float brakingDeceleration = 1.5f;

	[Tooltip("response time for the smoothed gait speed while accelerating")]
	public float speedRiseSmoothTime = 0.12f;

	[Tooltip("response time for the smoothed gait speed while slowing. snappier than the rise so the shrinking strides track a real slowdown instead of lagging behind it with oversized steps")]
	public float speedFallSmoothTime = 0.05f;

	[Tooltip("per-leg step direction freedom while backing up, so the walk shape steps rearward instead of moonwalking. forward travel and faster gaits tighten back to the walk system's normal steer clamp")]
	public float maneuverSteerAngle = 170f;

	[Tooltip("response time for blending between free backing steering and clamped travel steering")]
	public float maneuverBlendTime = 0.15f;

	[Tooltip("seconds one corrective footing step takes: the hoof lifts from wherever it is and arcs onto its grounded stance point. legs step one at a time like a horse repositioning")]
	public float footingStepTime = 0.32f;

	public List<GaitLeg> gaitLegs = new List<GaitLeg>();

	[Tooltip("spring kick on the whole rig every hoof strike while running")]
	public float runHoofbeatForceMin = 2.5f;

	public float runHoofbeatForceMax = 5f;

	[Tooltip("small downward body velocity added at a leg attachment when its hoof lands")]
	public float hoofLandingBodyNudgeMin = 0.025f;

	[Tooltip("downward body velocity added at a full gallop hoof landing")]
	public float hoofLandingBodyNudgeMax = 0.07f;

	[Tooltip("prevents a noisy grounding transition from nudging the same hoof repeatedly")]
	public float hoofLandingBodyNudgeCooldown = 0.06f;

	public float hoofstepSurfaceClearance = 0.2f;

	public Sound soundHoofstep;

	public Sound soundHoofstepRun;

	public Sound soundMove;

	public Sound soundMoveLong;

	public float movementSoundSampleTime = 0.1f;

	public float movementSoundThreshold = 2.5f;

	public float movementSoundLongThreshold = 6.5f;

	public float movementSoundAngularWeight = 2.2f;

	[Range(1f, 180f)]
	public float movementSoundTurnAngle = 75f;

	public float movementSoundTurnResetTime = 0.25f;

	public float movementSoundCooldown = 0.65f;

	public float movementSoundLongCooldown = 1.3f;

	[Tooltip("sends one compact limb correction when a hoof lands so every client shares the same planted point and leg shape")]
	public bool syncGroundedLimbPose = true;

	public float groundingSyncCoalesceTime = 0.02f;

	public float groundingSyncMinimumInterval = 0.035f;

	public float groundingSyncCullingKeepAliveTime = 0.6f;

	public float groundingSyncWakeRequestCooldown = 0.5f;

	public Transform hipBone;

	public Transform chestBone;

	public Transform neckBone;

	public Transform headBone;

	[Tooltip("horror face pivot on the muzzle... follows the head and does the last, quickest bit of the gaze")]
	public Transform faceBone;

	[Tooltip("global multiplier for the physical suspension bob produced by every gait")]
	public float bodyBobMultiplier = 1.5f;

	[Tooltip("meters the suspension's physical ride-height target bobs at walk, two gentle bobs per cycle")]
	public float walkBobAmount = 0.07f;

	[Tooltip("degrees the hips roll side to side at walk")]
	public float walkRollAmount = 0.7f;

	[Tooltip("degrees the neck nods with each walk stride")]
	public float walkNeckNodAmount = 3f;

	[Tooltip("meters the suspension's physical ride-height target bounces during the two-beat trot")]
	public float trotBobAmount = 0.095f;

	[Tooltip("degrees the body rocks during a trot")]
	public float trotPitchAmount = 1.25f;

	[Tooltip("degrees the neck nods during a trot")]
	public float trotNeckNodAmount = 4f;

	[Tooltip("meters the suspension's physical ride-height target bounces through a canter stride")]
	public float runBobAmount = 0.14f;

	[Tooltip("meters the suspension's physical ride-height target bounces through the stronger compression and flight of a full gallop")]
	public float gallopBobAmount = 0.34f;

	[Tooltip("meters of planted-leg stretch kept in reserve before the upward gallop bob gets cut down.. squashing down is never limited")]
	public float gallopBobReachReserve = 0.045f;

	[Tooltip("meters the suspension's physical ride-height target bobs while side stepping... kept small so the body doesn't hop sideways")]
	public float sideStepBobAmount = 0.05f;

	[Range(0f, 1f)]
	[Tooltip("how much of the side step body bounce stays in this quieter walking style")]
	public float sideStepBobScale = 0.45f;

	[Tooltip("degrees the hips shift from side to side while the chest stays steadier")]
	public float sideStepRollAmount = 1.1f;

	[Tooltip("small neck nod for side stepping.. separate from the forward walk and run")]
	public float sideStepNeckNodAmount = 0.6f;

	[Range(0f, 1f)]
	[Tooltip("how much the head counters the side step neck nod. 1 keeps the gaze level")]
	public float sideStepHeadStabilizeAmount = 0.85f;

	[Tooltip("degrees the body rocks forward and back at a run")]
	public float runPitchAmount = 3f;

	[Tooltip("degrees of physical nose-down suspension pitch rocking twice per trot cycle, once per diagonal pair")]
	public float trotSuspensionPitch = 0.75f;

	[Range(0f, 1f)]
	[Tooltip("cycle fraction the trot pitch wave is shifted by against the leg timing")]
	public float trotSuspensionPitchPhase;

	[Tooltip("degrees of physical suspension pitch through a canter stride")]
	public float canterSuspensionPitch = 1.5f;

	[Tooltip("degrees of physical suspension pitch through a gallop stride. the shoulders dip as the front legs catch the flight and the hips sink while the hinds push")]
	public float gallopSuspensionPitch = 3f;

	[Range(0f, 1f)]
	[Tooltip("cycle fraction the canter and gallop pitch wave is shifted by, so the nose-down peak lands exactly on the front-leg catch")]
	public float gallopSuspensionPitchPhase = 0.72f;

	[Tooltip("degrees the neck pumps with each gallop stride")]
	public float runNeckNodAmount = 6f;

	[Tooltip("how much the head counters the neck motion to keep the gaze steady. 1 = fully stabilized")]
	public float headStabilizeAmount = 0.5f;

	[Range(0f, 1f)]
	public float gallopStyleBlend = 1f;

	[Min(1f)]
	public float gallopSwingLiftScale = 1.65f;

	[Min(0f)]
	public float gallopBodyPitchAmount = 6f;

	[Min(0f)]
	public float gallopNeckPoseScale = 1.5f;

	[Min(0f)]
	public float gallopBodyBobScale = 0.4f;

	[Min(0f)]
	public float gallopBodyLowering = 0.2f;

	[Range(0f, 1f)]
	public float gallopBodyBobPhase = 0.12f;

	[Min(0f)]
	public float gallopNeckNodAmount = 9f;

	[Min(0f)]
	public float gallopTailWind = 5f;

	[Min(0f)]
	public float gallopTailTurbulence = 20f;

	[Tooltip("fraction of the remaining gaze angle carried by the neck")]
	public float turnNeckLead = 0.4f;

	[Tooltip("fraction of the gaze left after the neck and face shares that the head completes")]
	public float turnHeadLead = 1f;

	[Tooltip("maximum yaw bend applied to the neck")]
	public float turnNeckMaxAngle = 28f;

	[Tooltip("maximum additional yaw bend applied to the head")]
	public float turnHeadMaxAngle = 42f;

	[Tooltip("maximum up/down bend contributed by the neck")]
	public float turnNeckMaxPitch = 18f;

	[Tooltip("maximum up/down bend contributed by the head")]
	public float turnHeadMaxPitch = 22f;

	[Tooltip("maximum independent sideways bend of the muzzle face")]
	public float turnFaceMaxAngle = 16f;

	[Tooltip("maximum independent up/down bend of the muzzle face")]
	public float turnFaceMaxPitch = 10f;

	[Range(0f, 0.5f)]
	[Tooltip("fraction of the total gaze reserved for the muzzle face before the neck and head divide the remainder")]
	public float turnFaceShare = 0.2f;

	[Tooltip("maximum sideways gaze of the complete neck/head/face chain")]
	public float lookConeYaw = 75f;

	[Tooltip("maximum upward gaze of the complete chain")]
	public float lookConeUp = 28f;

	[Tooltip("maximum downward gaze of the complete chain")]
	public float lookConeDown = 38f;

	[Range(1f, 1.75f)]
	public float ceilingLookDownMultiplier = 1.5f;

	[Tooltip("seconds of current body yaw velocity added to the pending turn so the gaze keeps leading through a continuous curve")]
	public float turnLookAheadTime = 0.12f;

	[Tooltip("neck response time when bending into or returning from a turn")]
	public float turnNeckSmoothTime = 0.1f;

	[Tooltip("head response time.. lower than the neck makes the head start the turn first")]
	public float turnHeadSmoothTime = 0.06f;

	[Tooltip("muzzle face response time... fastest part of the gaze chain")]
	public float turnFaceSmoothTime = 0.04f;

	[Tooltip("maximum degrees per second for the turn anticipation bones")]
	public float turnLeadMaxSpeed = 240f;

	public float frustratedHeadBobSpeed = 2.8f;

	public float frustratedNeckBobAmount = 7f;

	public float frustratedHeadBobAmount = 13f;

	public float frustratedHeadSwayAmount = 5f;

	public BotSystemSpringPoseAnimatorPose lookUnderPose;

	public float lookUnderPoseBlendTime = 0.24f;

	[Range(0f, 60f)]
	public float lookUnderNeckDown = 30f;

	public float lookUnderMouthHeight = 0.44f;

	public float tongueTellNeckLift = 25f;

	public float tongueTellHeadLift = 18f;

	public float tongueTellNeckSwing = 20f;

	public float tongueTellHeadSwing = 44f;

	public float tongueTellVerticalSwing = 16f;

	public float tongueTellSwingCycles = 4f;

	[Range(0.01f, 0.5f)]
	public float tongueTellRaiseTime = 0.18f;

	public Transform tailBaseBone;

	[Range(0f, 1f)]
	public float tailParentInfluence = 1f;

	[Min(0f)]
	public float tailGravity = 1f;

	[Range(0.1f, 4f)]
	public float ceilingTailSpringSpeed = 1.5f;

	private float ceilingTailTimer;

	private float ceilingTailBlend;

	private BotSystemSpringPoseAnimator.Limb ceilingTailLimb;

	private float ceilingTailOriginalSpeed;

	private float ceilingTailOriginalAngle;

	private float ceilingTailOriginalRootInfluence;

	[Range(0f, 24f)]
	public float tailKickUpVelocity = 16f;

	[Range(0f, 24f)]
	public float tailKickOutVelocity = 12f;

	[Range(0f, 3f)]
	public float tailHoofDownVelocity = 0.75f;

	[Tooltip("the dangly part of the tail, base first. these get the velocity lean and flutter on top of their springs.")]
	public List<Transform> tailHairBones = new List<Transform>();

	[Tooltip("degrees the tail base sways side to side at walk")]
	public float walkTailSwayAmount = 10f;

	[Tooltip("degrees the tail base lifts while running")]
	public float runTailLiftAmount = 20f;

	[Tooltip("degrees of backward lean per meter per second of body speed")]
	public float tailHairLeanAmount = 6f;

	public float tailHairLeanMax = 35f;

	[Tooltip("random flutter range added to the lean while moving, like the enemy head hair")]
	public float tailHairFlutterMin = -8f;

	public float tailHairFlutterMax = 8f;

	public float tailHairFlutterTimeMin = 0.25f;

	public float tailHairFlutterTimeMax = 0.7f;

	private GaitTravelDirection gaitTravelDirection;

	private GaitTravelDirection stopTravelDirection;

	private float currentSpeed;

	private float frontSpeed;

	private float backSpeed;

	private bool isMoving;

	private float moveStartTimer;

	private float gaitBlend;

	private float currentCadence;

	private float gaitBlendVelocity;

	private float sideStepBlend;

	private float sideStepBlendVelocity;

	private float cadenceVelocity;

	private float locomotionRawSpeed;

	private float gaitRunMotionReferenceSpeed = 3f;

	private float gaitGallopMotionReferenceSpeed = 4.2f;

	private Vector3 locomotionVelocity;

	private Vector3 locomotionFrontAnchorLocal;

	private Vector3 locomotionBackAnchorLocal;

	private Vector3 locomotionPreviousPosition;

	private Quaternion locomotionPreviousRotation;

	private float locomotionYawRate;

	private bool locomotionPositionReady;

	private BotSystemSpringPoseAnimatorPose backKickChargePose;

	private BotSystemSpringPoseAnimatorPose backKickPose;

	private BotSystemSpringPoseAnimatorPose jumpLandingPose;

	private MeshRenderer[] jumpLandingHeadRenderers;

	private readonly RaycastHit[] jumpLandingHeadFloorHits = new RaycastHit[32];

	private float jumpLandingNeckPitch;

	private float jumpLandingNeckPitchApplied;

	private Quaternion jumpLandingNeckRotation;

	private Quaternion jumpLandingNeckRotationApplied;

	private Quaternion jumpLandingHeadRotation;

	private Quaternion jumpLandingHeadRotationApplied;

	private SpecialPoseState specialPoseState;

	private RearingRecoveryState rearingRecoveryState;

	private JumpLandingLegState jumpLandingLegState;

	private CeilingLandingLegState ceilingLandingLegState;

	private float ceilingLandingLegTimer;

	private float ceilingGroundingStableTimer;

	private StunRecoveryState stunRecoveryState;

	private float specialPoseGroundingReleaseTimer;

	private float lookUnderPoseTimer;

	private float lookUnderSoundTimer;

	private readonly RaycastHit[] lookUnderFloorHits = new RaycastHit[8];

	private float rearingRecoveryTimer;

	private float rearingGroundingStableTimer;

	private GaitLeg jumpLandingStepLeg;

	private float jumpLandingStepTimer;

	private float jumpLandingStepGapTimer;

	private float jumpLandingLegTimer;

	private float jumpLandingGroundingStableTimer;

	private float jumpLandingMaximumTimer;

	private float jumpLandingLocomotionHoldTimer;

	private float stunFootingRecoveryTimer;

	private float stunFootingStableTimer;

	private float stunFootingRetryTimer;

	private float stunFootingCullingTimer;

	private int stunFootingRecoveryAttempts;

	private StopState stopState;

	private float stopTransitionTimer;

	private float stopRestartTimer;

	private float stopSpeedLowTimer;

	private float brakingTimer;

	private float maneuverForwardness = 1f;

	private float maneuverForwardnessVelocity;

	private GaitLeg footingStepLeg;

	private float footingStepTimer;

	private float footingStepGapTimer;

	private int footingStepCount;

	private GaitLeg footingStepFinishLeg;

	private float footingStepFinishTimer;

	private FootingStepFinishState footingStepFinishState;

	private float stopSplineCollapseCadence;

	private float stopSplineCollapseStartScale;

	private float stopSplineCollapseScale;

	private readonly List<GaitLeg> stopOrderedLegs = new List<GaitLeg>();

	private static readonly Comparison<GaitLeg> stopLegOrderComparer = StopLegOrderCompare;

	private EnemySnatcherSuspension snatcherSuspension;

	private readonly Dictionary<BotSystemSpringPoseAnimatorWalk.WalkMotion, MotionGaitKind> motionGaitKinds = new Dictionary<BotSystemSpringPoseAnimatorWalk.WalkMotion, MotionGaitKind>();

	private float currentSpeedVelocity;

	private Vector3 movementSoundPreviousForward;

	private float movementSoundTurnAmount;

	private float movementSoundTurnTimer;

	private float movementSoundSampleTimer;

	private float movementSoundCooldownTimer;

	private float movementSoundLongCooldownTimer;

	private SpringFloat tailHairLeanSpring = new SpringFloat
	{
		speed = 15f,
		damping = 0.5f
	};

	private float tailHairFlutterCurrent;

	private float tailHairFlutterTimer;

	private float turnNeckYaw;

	private float turnHeadYaw;

	private float turnFaceYaw;

	private float turnNeckPitch;

	private float turnHeadPitch;

	private float turnFacePitch;

	private float turnNeckYawVelocity;

	private float turnHeadYawVelocity;

	private float turnFaceYawVelocity;

	private float turnNeckPitchVelocity;

	private float turnHeadPitchVelocity;

	private float turnFacePitchVelocity;

	private bool presentationCullingActivePrevious = true;

	private float turnLeadRequest;

	private float turnHeadWorldYaw;

	private float turnHeadingWorldYaw;

	private Quaternion faceBindLocalRotation = Quaternion.identity;

	private int groundingSyncPendingMask;

	private float groundingSyncCoalesceTimer;

	private float groundingSyncCooldownTimer;

	private float groundingSyncWakeRequestTimer;

	private bool poseCullingActivePrevious = true;

	private int groundingCameraRevision = -1;

	private ushort groundingSyncSequence;

	private int groundingSyncReceivedSequence = -1;

	private int groundingSyncSenderActor = -1;

	private byte[] groundingSyncDeferredData;

	private float groundingSyncDeferredAge;

	private float groundingSyncDeferredTimer;

	private int groundingSyncDeferredSenderActor = -1;

	private Quaternion[] groundingSyncRotationBuffer = new Quaternion[8];

	private const byte GroundingSyncVersion = 3;

	internal float TeleportOutVisibility
	{
		get
		{
			if (!teleportVisual)
			{
				return 1f;
			}
			return teleportVisual.OutVisibility;
		}
	}

	private void Awake()
	{
		if ((bool)enemySnatcher)
		{
			enemySnatcher.snatcherVisuals = this;
		}
		TeleportVisualResolve();
		TonguePlayerReachSubscribe();
		if ((bool)tongue)
		{
			tongue.DetachFromPoint();
		}
		RearingPoseResolve();
		JumpPoseResolve();
		if ((bool)faceBone)
		{
			faceBindLocalRotation = faceBone.localRotation;
		}
		if ((bool)headBone)
		{
			jumpLandingHeadRenderers = headBone.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
		}
		Transform transform = LocomotionTransform();
		locomotionPreviousPosition = transform.position;
		locomotionPreviousRotation = transform.rotation;
		locomotionFrontAnchorLocal = (fakeVelocitiesFront ? transform.InverseTransformPoint(fakeVelocitiesFront.transform.position) : (Vector3.forward * 0.5f));
		locomotionBackAnchorLocal = (fakeVelocitiesBack ? transform.InverseTransformPoint(fakeVelocitiesBack.transform.position) : (Vector3.back * 0.5f));
		locomotionFrontAnchorLocal.y = 0f;
		locomotionBackAnchorLocal.y = 0f;
		locomotionPositionReady = true;
		LinkGaitLegs();
		HoofSwingSetup();
		if (soundFrontPunchFlail.Sounds.Length == 0 && soundMove != null && soundMove.Sounds != null)
		{
			soundFrontPunchFlail.Sounds = soundMove.Sounds;
		}
		GaitMotionReferences();
		MotionGaitCacheBuild();
		InitializeGaitLegAnchors(transform);
		TailPhysicsSetup();
	}

	private void OnDestroy()
	{
		if ((bool)tongue)
		{
			tongue.PlayerReached -= TonguePlayerReached;
		}
		if ((bool)jumpLandingPose)
		{
			UnityEngine.Object.Destroy(jumpLandingPose.gameObject);
		}
		if ((bool)enemySnatcher && enemySnatcher.snatcherVisuals == this)
		{
			enemySnatcher.snatcherVisuals = null;
		}
	}

	private void OnEnable()
	{
		TonguePlayerReachSubscribe();
		MovementSoundReset();
	}

	private void OnDisable()
	{
		JumpLandingHeadClearanceReset();
		jumpLandingNeckPitch = 0f;
		HoofSwingReset();
		CeilingTailPhysicsReset();
		LookUnderPoseReset();
		FootingStepFinishReset();
		if ((bool)tongue)
		{
			tongue.PlayerReached -= TonguePlayerReached;
		}
		if ((bool)teleportVisual)
		{
			teleportVisual.ResetVisual();
		}
		RearingRecoveryStateSet(RearingRecoveryState.None);
		JumpLandingLegStateSet(JumpLandingLegState.None);
		jumpLandingMaximumTimer = 0f;
		jumpLandingLocomotionHoldTimer = 0f;
		GroundingSyncDeferredReset();
		CeilingLandingLegStateSet(CeilingLandingLegState.None);
	}

	internal void FullReset()
	{
		JumpLandingHeadClearanceReset();
		jumpLandingNeckPitch = 0f;
		HoofSwingReset();
		CeilingTailPhysicsReset();
		LookUnderPoseReset();
		FootingStepFinishReset();
		if ((bool)teleportVisual)
		{
			teleportVisual.ResetVisual();
		}
		if ((bool)poseAnimator)
		{
			poseAnimator.FullReset();
		}
		if ((bool)walkSystem)
		{
			walkSystem.FullReset();
		}
		if ((bool)fakeVelocitiesFront)
		{
			fakeVelocitiesFront.ResetVelocity();
		}
		if ((bool)fakeVelocitiesBack)
		{
			fakeVelocitiesBack.ResetVelocity();
		}
		LocomotionMeasurementReset();
		MovementSoundReset();
		GroundingSyncReset();
		groundingSyncWakeRequestTimer = 0f;
		poseCullingActivePrevious = true;
		groundingCameraRevision = -1;
		presentationCullingActivePrevious = true;
		specialPoseState = SpecialPoseState.Main;
		rearingRecoveryState = RearingRecoveryState.None;
		jumpLandingLegState = JumpLandingLegState.None;
		CeilingLandingLegStateSet(CeilingLandingLegState.None);
		JumpLandingStepReset();
		stunRecoveryState = StunRecoveryState.None;
		specialPoseGroundingReleaseTimer = 0f;
		rearingRecoveryTimer = 0f;
		rearingGroundingStableTimer = 0f;
		jumpLandingLegTimer = 0f;
		jumpLandingGroundingStableTimer = 0f;
		jumpLandingMaximumTimer = 0f;
		jumpLandingLocomotionHoldTimer = 0f;
		stunFootingRecoveryTimer = 0f;
		stunFootingStableTimer = 0f;
		stunFootingRetryTimer = 0f;
		stunFootingCullingTimer = 0f;
		stunFootingRecoveryAttempts = 0;
		gaitBlend = 0f;
		gaitBlendVelocity = 0f;
		currentCadence = 0f;
		cadenceVelocity = 0f;
		sideStepBlend = 0f;
		sideStepBlendVelocity = 0f;
		maneuverForwardness = 1f;
		maneuverForwardnessVelocity = 0f;
		stopState = StopState.None;
		stopTransitionTimer = 0f;
		stopRestartTimer = 0f;
		stopSpeedLowTimer = 0f;
		footingStepLeg = null;
		footingStepTimer = 0f;
		footingStepGapTimer = 0f;
		footingStepCount = 0;
		stopSplineCollapseCadence = 0f;
		stopSplineCollapseStartScale = 0f;
		stopSplineCollapseScale = 0f;
		stopOrderedLegs.Clear();
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null)
			{
				gaitLeg.stunRecoveryLifted = false;
				gaitLeg.stunRecoveryGrounded = false;
				gaitLeg.phaseOffsetVelocity = 0f;
				gaitLeg.stopPhaseStart = 0f;
				gaitLeg.stopSteerYaw = 0f;
				gaitLeg.stopSteerLead = 0f;
				gaitLeg.stopPeakDistance = 0f;
				gaitLeg.stopDelay = 0f;
				gaitLeg.stopStepStarted = false;
				gaitLeg.stopStepStartTime = 0f;
				gaitLeg.stopSplineCollapseStartTime = -1f;
				gaitLeg.stopSplineHorizontalStart = 0f;
				gaitLeg.stopVerticalApplied = 0f;
				gaitLeg.stopForceTimer = 0f;
				gaitLeg.stopFootingLatched = false;
				gaitLeg.stopRelatchBlocked = false;
				gaitLeg.stopRelatchCount = 0;
				gaitLeg.directionSmoothed = Vector3.zero;
				if (gaitLeg.chain != null)
				{
					gaitLeg.chain.phaseOffset = gaitLeg.walkPhaseOffset;
				}
			}
		}
		TurnLeadReset();
	}

	private void TurnLeadReset()
	{
		turnNeckYaw = 0f;
		turnHeadYaw = 0f;
		turnFaceYaw = 0f;
		turnNeckPitch = 0f;
		turnHeadPitch = 0f;
		turnFacePitch = 0f;
		turnNeckYawVelocity = 0f;
		turnHeadYawVelocity = 0f;
		turnFaceYawVelocity = 0f;
		turnNeckPitchVelocity = 0f;
		turnHeadPitchVelocity = 0f;
		turnFacePitchVelocity = 0f;
		turnLeadRequest = 0f;
		turnHeadWorldYaw = LocomotionTransform().eulerAngles.y;
		turnHeadingWorldYaw = turnHeadWorldYaw;
		if ((bool)faceBone)
		{
			faceBone.localRotation = faceBindLocalRotation;
		}
		tailHairLeanSpring.lastPosition = 0f;
		tailHairLeanSpring.springVelocity = 0f;
		tailHairFlutterCurrent = 0f;
		tailHairFlutterTimer = 0f;
	}

	private void Update()
	{
		JumpLandingHeadClearanceReset();
		if ((bool)teleportVisual)
		{
			teleportVisual.RigReset();
		}
		CeilingGroundingTick();
		CeilingTailPhysicsTick();
		SpecialPoseLogic();
		HoofMotionTick();
		HoofSwingTick();
		LookUnderPoseTick();
		LookUnderSoundTick();
		JumpLandingMaximumTick();
		JumpLandingMainTick();
		MovementSoundTick();
		MeasureSpeedTick();
		ManeuverBlendTick();
		CompactFootingTick();
		if (groundingSyncWakeRequestTimer > 0f)
		{
			groundingSyncWakeRequestTimer = Mathf.Max(0f, groundingSyncWakeRequestTimer - Time.deltaTime);
		}
		GroundingCullingTick();
		GroundingSyncTick();
		FootingStepFinishTick();
		if (CeilingLandingLegTick())
		{
			HoofbeatLogic();
			return;
		}
		if (SpecialPoseGaitActive())
		{
			SpecialPoseGaitTick();
			HoofbeatLogic();
			return;
		}
		MovingGateTick();
		StopRequestTick();
		StopRestartTick();
		GaitBlendTick();
		SideStepBlendTick();
		GaitPhaseOffsetTick();
		GaitImpulseLogic();
		GaitContinuityTick();
		GallopPoseTick();
		HoofbeatLogic();
	}

	private void LateUpdate()
	{
		BackKickFrontPoseTick();
		FrontPunchLegPoseTick();
		bool flag = !poseAnimator || poseAnimator.CullingSimulationActive;
		if (flag && !presentationCullingActivePrevious)
		{
			PresentationCullingWake();
		}
		presentationCullingActivePrevious = flag;
		if (flag && !TeleportVisualActive())
		{
			BodyMotionTick();
			TurnLeadTick();
			FrustratedHeadBobTick();
			FrontPunchHeadNodTick();
			TailMotionTick();
		}
		if (flag && !TeleportVisualActive())
		{
			JumpLandingHeadClearanceTick();
		}
		if ((bool)enemySnatcher)
		{
			enemySnatcher.MouthTongueProfileTick();
		}
		TongueGrabTick();
		TongueCocoonPrewarmTick();
	}

	private void PresentationCullingWake()
	{
		turnNeckYawVelocity = 0f;
		turnHeadYawVelocity = 0f;
		turnFaceYawVelocity = 0f;
		turnNeckPitchVelocity = 0f;
		turnHeadPitchVelocity = 0f;
		turnFacePitchVelocity = 0f;
		tailHairLeanSpring.springVelocity = 0f;
	}

	internal bool CeilingPoseReady()
	{
		if (!poseAnimator || !walkSystem || gaitLegs == null)
		{
			return false;
		}
		JumpPoseResolve();
		if (!lookUnderPose)
		{
			lookUnderPose = poseAnimator.GetPoseByName("look under");
		}
		if (!lookUnderPose || !jumpChargePose || !jumpPose)
		{
			return false;
		}
		int num = 0;
		int num2 = 0;
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg == null || !gaitLeg.hoofTransform || gaitLeg.chain == null || gaitLeg.chain.bones == null || gaitLeg.chain.bones.Count < 2 || !gaitLeg.chain.bones[0])
			{
				return false;
			}
			if (gaitLeg.frontLeg)
			{
				num++;
			}
			else
			{
				num2++;
			}
		}
		if (num == 2)
		{
			return num2 == 2;
		}
		return false;
	}

	internal void CeilingGroundingReset()
	{
		GroundingSyncReset();
		CeilingLandingLegStateSet(((bool)enemySnatcher && enemySnatcher.CeilingAttached) ? CeilingLandingLegState.Pose : CeilingLandingLegState.None);
		if ((bool)walkSystem)
		{
			if ((bool)enemySnatcher && enemySnatcher.CeilingAttached)
			{
				walkSystem.OverrideCeilingGrounding(Mathf.Max(0.2f, Time.deltaTime * 2f));
			}
			else
			{
				walkSystem.CeilingGroundingReset();
			}
			JumpLandingLegStateSet(JumpLandingLegState.None);
			jumpLandingLocomotionHoldTimer = 0f;
			CancelStopTransition();
		}
	}

	internal bool CeilingLandingReady()
	{
		return ceilingLandingLegState == CeilingLandingLegState.Settled;
	}

	internal bool CeilingLandingFailed()
	{
		return ceilingLandingLegState == CeilingLandingLegState.Failed;
	}

	internal void CeilingLandingRetry()
	{
		if (!enemySnatcher || !enemySnatcher.CeilingAttached || (ceilingLandingLegState != CeilingLandingLegState.Failed && ceilingLandingLegState != CeilingLandingLegState.Settled))
		{
			return;
		}
		if ((bool)walkSystem)
		{
			foreach (GaitLeg gaitLeg in gaitLegs)
			{
				if (gaitLeg != null && gaitLeg.chain != null && !walkSystem.ChainGroundingSettled(gaitLeg.chain))
				{
					walkSystem.ReacquireChainGroundingOnSurface(gaitLeg.chain, Mathf.Max(0f, jumpLandingNearbyFootingRadius), ceilingFootApproachSpeed, ceilingGroundingTimeout);
				}
			}
		}
		CeilingLandingLegStateSet(CeilingLandingLegState.Grounding);
	}

	internal float CeilingLandingMaximumTime()
	{
		return Mathf.Max(0.1f, ceilingGroundingTimeout) + CeilingLandingPoseTime() + 0.5f;
	}

	private float CeilingLandingPoseTime()
	{
		return Mathf.Max(Mathf.Max(0.01f, lookUnderPoseBlendTime), enemySnatcher ? enemySnatcher.ceilingCrouchTime : 0.3f);
	}

	private bool CeilingLandingLegActive()
	{
		if ((bool)enemySnatcher && enemySnatcher.CeilingAttached)
		{
			return ceilingLandingLegState != CeilingLandingLegState.Settled;
		}
		return false;
	}

	private bool CeilingLandingLegTick()
	{
		if (!enemySnatcher || !enemySnatcher.CeilingAttached || StunPoseActive())
		{
			CeilingLandingLegStateSet(CeilingLandingLegState.None);
			return false;
		}
		if (!walkSystem || !poseAnimator || !lookUnderPose)
		{
			CeilingLandingLegStateSet(CeilingLandingLegState.Failed);
			return true;
		}
		if (ceilingLandingLegState == CeilingLandingLegState.Settled)
		{
			return false;
		}
		if (ceilingLandingLegState == CeilingLandingLegState.None)
		{
			CeilingLandingLegStateSet(CeilingLandingLegState.Pose);
		}
		walkSystem.GameplaySimulationOverride(0.2f);
		poseAnimator.CullingOverride(0.2f);
		walkSystem.StopWalk();
		walkSystem.OverridePoseLocomotion();
		isMoving = false;
		moveStartTimer = 0f;
		currentCadence = 0f;
		cadenceVelocity = 0f;
		ceilingLandingLegTimer += Time.deltaTime;
		switch (ceilingLandingLegState)
		{
		case CeilingLandingLegState.Pose:
			CeilingLandingLegPose();
			break;
		case CeilingLandingLegState.Grounding:
			CeilingLandingLegGrounding();
			break;
		case CeilingLandingLegState.Failed:
			CeilingLandingRetry();
			break;
		}
		return true;
	}

	private void CeilingLandingLegPose()
	{
		OverrideAllChainsForPose();
		if (ceilingLandingLegTimer >= CeilingLandingPoseTime() && poseAnimator.PoseBlendComplete(lookUnderPose))
		{
			CeilingLandingLegStateSet(CeilingLandingLegState.Grounding);
		}
		else if (ceilingLandingLegTimer >= CeilingLandingMaximumTime())
		{
			CeilingLandingLegStateSet(CeilingLandingLegState.Failed);
		}
	}

	private void CeilingLandingLegGrounding()
	{
		bool flag = true;
		int num = 0;
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null && gaitLeg.chain != null)
			{
				num++;
				if (!walkSystem.ChainGroundingTargetSupported(gaitLeg.chain) && !walkSystem.ReacquireChainGroundingOnSurface(gaitLeg.chain, Mathf.Max(0f, jumpLandingNearbyFootingRadius), ceilingFootApproachSpeed, ceilingGroundingTimeout))
				{
					flag = false;
				}
				else if (gaitLeg.chain.poseOverrideTimer > 0f || gaitLeg.chain.poseOverrideWeight > 0.0005f || !walkSystem.ChainGroundingSettled(gaitLeg.chain))
				{
					flag = false;
				}
			}
		}
		walkSystem.GroundIdle();
		if (flag && num == 4)
		{
			ceilingGroundingStableTimer += Time.deltaTime;
		}
		else
		{
			ceilingGroundingStableTimer = 0f;
		}
		if (ceilingGroundingStableTimer >= Mathf.Max(0.01f, ceilingGroundingStableTime))
		{
			CeilingLandingLegStateSet(CeilingLandingLegState.Settled);
			GroundingSyncQueueAll();
		}
		else if (ceilingLandingLegTimer >= Mathf.Max(0.1f, ceilingGroundingTimeout))
		{
			CeilingLandingLegStateSet(CeilingLandingLegState.Failed);
		}
	}

	private void CeilingLandingLegStateSet(CeilingLandingLegState _state)
	{
		if (ceilingLandingLegState != _state)
		{
			ceilingLandingLegState = _state;
			ceilingLandingLegTimer = 0f;
			ceilingGroundingStableTimer = 0f;
		}
	}

	private void CeilingGroundingTick()
	{
		if ((bool)enemySnatcher && (bool)walkSystem && enemySnatcher.CeilingAttached)
		{
			walkSystem.OverrideCeilingGrounding(Mathf.Max(0.2f, Time.deltaTime * 2f));
			walkSystem.GameplaySimulationOverride(Mathf.Max(0.2f, Time.deltaTime * 2f));
		}
	}

	private bool StunPoseActive()
	{
		if ((bool)enemySnatcher)
		{
			if (enemySnatcher.currentState != EnemySnatcher.State.Stun && enemySnatcher.currentState != EnemySnatcher.State.Death)
			{
				return enemySnatcher.DeathActive;
			}
			return true;
		}
		return false;
	}

	internal float StunFootingRecoveryTimeout()
	{
		return Mathf.Clamp(stunFootingRecoveryTime, 0.1f, 1f);
	}

	internal bool StunFootingRecoveryComplete()
	{
		if (!walkSystem)
		{
			return true;
		}
		if (specialPoseState == SpecialPoseState.StunRecover)
		{
			if (stunRecoveryState != StunRecoveryState.Grounded)
			{
				return stunRecoveryState == StunRecoveryState.Released;
			}
			return true;
		}
		return false;
	}

	internal float RearingRecoveryTimeout()
	{
		return Mathf.Max(0.01f, rearingPoseBlendTime) + Mathf.Max(0.1f, rearingGroundingTimeout) + 0.1f;
	}

	internal bool RearingRecoveryComplete()
	{
		if (!walkSystem)
		{
			return true;
		}
		if (rearingRecoveryState != RearingRecoveryState.Complete)
		{
			return rearingRecoveryState == RearingRecoveryState.Released;
		}
		return true;
	}

	internal bool JumpLandingGroundingComplete()
	{
		if (!walkSystem)
		{
			return true;
		}
		if (jumpLandingLegState != JumpLandingLegState.Settled)
		{
			return jumpLandingLegState == JumpLandingLegState.Released;
		}
		return true;
	}

	internal bool RearingPoseReady()
	{
		RearingPoseResolve();
		return rearingPose;
	}

	private void RearingPoseResolve()
	{
		rearingPoseName = "rearing";
		if ((bool)poseAnimator && (!rearingPose || !string.Equals(rearingPose.poseName, rearingPoseName, StringComparison.OrdinalIgnoreCase)))
		{
			rearingPose = poseAnimator.GetPoseByName(rearingPoseName);
		}
	}

	private void JumpPoseResolve()
	{
		jumpChargePoseName = "jump charge";
		jumpPoseName = "jump";
		if ((bool)poseAnimator)
		{
			if (!lookUnderPose)
			{
				lookUnderPose = poseAnimator.GetPoseByName("look under");
			}
			if (!jumpChargePose || !string.Equals(jumpChargePose.poseName, jumpChargePoseName, StringComparison.OrdinalIgnoreCase))
			{
				jumpChargePose = poseAnimator.GetPoseByName(jumpChargePoseName);
			}
			if (!jumpPose || !string.Equals(jumpPose.poseName, jumpPoseName, StringComparison.OrdinalIgnoreCase))
			{
				jumpPose = poseAnimator.GetPoseByName(jumpPoseName);
			}
		}
	}

	private BotSystemSpringPoseAnimatorPose JumpLandingPoseGet()
	{
		BotSystemSpringPoseAnimatorPose botSystemSpringPoseAnimatorPose = (lookUnderPose ? lookUnderPose : jumpChargePose);
		if (!botSystemSpringPoseAnimatorPose || !jumpPose || !headBone || !hipBone || !headBone.IsChildOf(hipBone))
		{
			return botSystemSpringPoseAnimatorPose;
		}
		if (!jumpLandingPose)
		{
			jumpLandingPose = UnityEngine.Object.Instantiate(botSystemSpringPoseAnimatorPose, botSystemSpringPoseAnimatorPose.transform.parent);
			jumpLandingPose.gameObject.SetActive(value: false);
			jumpLandingPose.poseName = "jump landing";
		}
		Transform parent = headBone;
		while ((bool)parent)
		{
			BotSystemSpringPoseAnimatorPose.BoneOffset boneDataForMain = jumpPose.GetBoneDataForMain(parent);
			BotSystemSpringPoseAnimatorPose.BoneOffset boneDataForMain2 = jumpLandingPose.GetBoneDataForMain(parent);
			if (boneDataForMain != null && (bool)boneDataForMain.bone && boneDataForMain2 != null && (bool)boneDataForMain2.bone)
			{
				boneDataForMain2.bone.localRotation = boneDataForMain.bone.localRotation;
				boneDataForMain2.targetWorldRotation = boneDataForMain.targetWorldRotation;
				boneDataForMain2.amount = 0f;
				boneDataForMain2.additive = true;
			}
			if (parent == hipBone)
			{
				break;
			}
			parent = parent.parent;
		}
		JumpLandingPosePitch(hipBone, Mathf.Clamp(jumpLandingBodyPitch, 0f, 45f) * 0.5f);
		if ((bool)chestBone && chestBone.parent != hipBone)
		{
			JumpLandingPosePitch(chestBone.parent, Mathf.Clamp(jumpLandingBodyPitch, 0f, 45f));
		}
		JumpLandingPosePitch(chestBone, Mathf.Clamp(jumpLandingBodyPitch, 0f, 45f));
		JumpLandingPosePitch(headBone, Mathf.Clamp(jumpLandingHeadPitch, 0f, 70f));
		JumpLandingFrontLegPose(botSystemSpringPoseAnimatorPose);
		return jumpLandingPose;
	}

	private void JumpLandingFrontLegPose(BotSystemSpringPoseAnimatorPose _crouchPose)
	{
		if (!poseAnimator || !poseAnimator.mainPose)
		{
			return;
		}
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg == null || !gaitLeg.frontLeg || gaitLeg.chain == null || gaitLeg.chain.bones == null || gaitLeg.chain.bones.Count < 2)
			{
				continue;
			}
			for (int i = 0; i < gaitLeg.chain.bones.Count; i++)
			{
				Transform mainBone = gaitLeg.chain.bones[i];
				BotSystemSpringPoseAnimatorPose.BoneOffset boneDataForMain = _crouchPose.GetBoneDataForMain(mainBone);
				BotSystemSpringPoseAnimatorPose.BoneOffset boneDataForMain2 = poseAnimator.mainPose.GetBoneDataForMain(mainBone);
				BotSystemSpringPoseAnimatorPose.BoneOffset boneDataForMain3 = jumpLandingPose.GetBoneDataForMain(mainBone);
				if (boneDataForMain != null && (bool)boneDataForMain.bone && boneDataForMain2 != null && (bool)boneDataForMain2.bone && boneDataForMain3 != null && (bool)boneDataForMain3.bone)
				{
					boneDataForMain3.bone.localRotation = Quaternion.Slerp(boneDataForMain.bone.localRotation, boneDataForMain2.bone.localRotation, (i == 0) ? 0f : Mathf.Clamp01(jumpLandingFrontLegUnfold));
					boneDataForMain3.targetWorldRotation = boneDataForMain3.bone.localRotation;
					boneDataForMain3.amount = 0f;
					boneDataForMain3.additive = true;
				}
			}
			BotSystemSpringPoseAnimatorPose.BoneOffset boneDataForMain4 = jumpLandingPose.GetBoneDataForMain(gaitLeg.chain.bones[0]);
			BotSystemSpringPoseAnimatorPose.BoneOffset boneDataForMain5 = jumpLandingPose.GetBoneDataForMain(gaitLeg.chain.bones[gaitLeg.chain.bones.Count - 1]);
			BotSystemSpringPoseAnimatorPose.BoneOffset boneDataForMain6 = poseAnimator.mainPose.GetBoneDataForMain(gaitLeg.chain.bones[gaitLeg.chain.bones.Count - 1]);
			if (boneDataForMain4 == null || !boneDataForMain4.bone || boneDataForMain5 == null || !boneDataForMain5.bone)
			{
				continue;
			}
			Vector3 direction = jumpLandingPose.transform.InverseTransformDirection(boneDataForMain5.bone.position - boneDataForMain4.bone.position);
			float num = Mathf.Sqrt(direction.y * direction.y + direction.z * direction.z);
			if (!(num <= 0.01f))
			{
				float num2 = Mathf.Clamp(Mathf.Max(direction.z, jumpLandingFrontReach), 0f, num * 0.8f);
				Vector3 direction2 = new Vector3(direction.x, 0f - Mathf.Sqrt(Mathf.Max(0f, num * num - num2 * num2)), num2);
				Quaternion quaternion = Quaternion.FromToRotation(jumpLandingPose.transform.TransformDirection(direction), jumpLandingPose.transform.TransformDirection(direction2));
				boneDataForMain4.bone.rotation = quaternion * boneDataForMain4.bone.rotation;
				boneDataForMain4.targetWorldRotation = boneDataForMain4.bone.localRotation;
				if (boneDataForMain6 != null && (bool)boneDataForMain6.bone)
				{
					boneDataForMain5.bone.rotation = jumpLandingPose.transform.rotation * Quaternion.Inverse(poseAnimator.mainPose.transform.rotation) * boneDataForMain6.bone.rotation;
					boneDataForMain5.targetWorldRotation = boneDataForMain5.bone.localRotation;
				}
			}
		}
	}

	private void JumpLandingPosePitch(Transform _bone, float _pitch)
	{
		BotSystemSpringPoseAnimatorPose.BoneOffset boneDataForMain = jumpLandingPose.GetBoneDataForMain(_bone);
		if (boneDataForMain != null && (bool)boneDataForMain.bone)
		{
			Vector3 up = jumpLandingPose.transform.up;
			Vector3 forward = boneDataForMain.bone.forward;
			Vector3 vector = Vector3.Cross(up, forward);
			if (vector.sqrMagnitude <= 0.0001f)
			{
				vector = jumpLandingPose.transform.right;
			}
			float num = Mathf.Asin(Mathf.Clamp(Vector3.Dot(forward, up), -1f, 1f)) * 57.29578f;
			boneDataForMain.bone.rotation = Quaternion.AngleAxis(num + _pitch, vector.normalized) * boneDataForMain.bone.rotation;
			boneDataForMain.targetWorldRotation = boneDataForMain.bone.localRotation;
			boneDataForMain.amount = 0f;
			boneDataForMain.additive = true;
		}
	}

	internal bool BackKickPoseReady()
	{
		if (!poseAnimator || !walkSystem)
		{
			return false;
		}
		if (!backKickChargePose)
		{
			backKickChargePose = poseAnimator.GetPoseByName("back kick charge");
		}
		if (!backKickPose)
		{
			backKickPose = poseAnimator.GetPoseByName("back kick");
		}
		int num = 0;
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null && !gaitLeg.frontLeg && gaitLeg.chain != null && (bool)gaitLeg.hoofTransform)
			{
				num++;
			}
		}
		if ((bool)backKickChargePose && (bool)backKickPose)
		{
			return num == 2;
		}
		return false;
	}

	internal Vector3 BackKickHoofTarget(Transform _hoof)
	{
		return BackKickPoseMatrix(_hoof).MultiplyPoint3x4(new Vector3(0f, -0.03f, 0.07f));
	}

	private Matrix4x4 BackKickPoseMatrix(Transform _bone)
	{
		if (!_bone)
		{
			return Matrix4x4.identity;
		}
		if (!poseAnimator || _bone == poseAnimator.modelRoot || !backKickPose)
		{
			return _bone.localToWorldMatrix;
		}
		Matrix4x4 matrix4x = BackKickPoseMatrix(_bone.parent);
		BotSystemSpringPoseAnimatorPose.BoneOffset boneDataForMain = backKickPose.GetBoneDataForMain(_bone);
		return matrix4x * Matrix4x4.TRS(q: (boneDataForMain != null && (bool)boneDataForMain.bone) ? boneDataForMain.bone.localRotation : _bone.localRotation, pos: _bone.localPosition, s: _bone.localScale);
	}

	private SpecialPoseState SpecialPoseTarget()
	{
		if ((bool)teleportVisual && teleportVisual.Active)
		{
			return SpecialPoseState.Jump;
		}
		if (StunPoseActive())
		{
			return SpecialPoseState.Stun;
		}
		if ((bool)enemySnatcher && enemySnatcher.CeilingAttached)
		{
			return SpecialPoseState.Main;
		}
		if ((bool)enemySnatcher && enemySnatcher.CeilingAirborne && enemySnatcher.currentState != EnemySnatcher.State.JumpLand)
		{
			return SpecialPoseState.Jump;
		}
		if ((bool)enemySnatcher)
		{
			if (enemySnatcher.currentState == EnemySnatcher.State.BackKickTurn || enemySnatcher.currentState == EnemySnatcher.State.BackKickCharge)
			{
				return SpecialPoseState.BackKickCharge;
			}
			if (enemySnatcher.currentState == EnemySnatcher.State.BackKick)
			{
				return SpecialPoseState.BackKick;
			}
			if (enemySnatcher.currentState == EnemySnatcher.State.BackKickRecover)
			{
				return SpecialPoseState.BackKickRecover;
			}
			if (enemySnatcher.currentState == EnemySnatcher.State.StunEnd)
			{
				return SpecialPoseState.StunRecover;
			}
			if (enemySnatcher.currentState == EnemySnatcher.State.JumpCharge)
			{
				return SpecialPoseState.JumpCharge;
			}
			if (enemySnatcher.currentState == EnemySnatcher.State.Jump)
			{
				return SpecialPoseState.Jump;
			}
			if (enemySnatcher.currentState == EnemySnatcher.State.JumpLand && jumpLandingMaximumTimer < enemySnatcher.JumpLandingMaximumDuration)
			{
				return SpecialPoseState.JumpLand;
			}
		}
		if ((bool)enemySnatcher && enemySnatcher.RearingGaitActive)
		{
			if (!enemySnatcher.RearingPoseActive)
			{
				return SpecialPoseState.RearingSettle;
			}
			return SpecialPoseState.Rearing;
		}
		return SpecialPoseState.Main;
	}

	private void SpecialPoseLogic()
	{
		RearingPoseResolve();
		if (!stunPose && (bool)poseAnimator)
		{
			stunPose = poseAnimator.GetPoseByName("stun tucked");
		}
		if ((bool)enemySnatcher && enemySnatcher.DeathActive && (bool)poseAnimator)
		{
			poseAnimator.CullingVisualOverride(0.2f);
		}
		SpecialPoseState specialPoseState = this.specialPoseState;
		this.specialPoseState = SpecialPoseTarget();
		if (this.specialPoseState == SpecialPoseState.RearingSettle && (bool)enemySnatcher && enemySnatcher.RearingRecoverActive && rearingRecoveryState == RearingRecoveryState.None)
		{
			RearingRecoveryStateSet(RearingRecoveryState.Pose);
		}
		if (specialPoseState != this.specialPoseState && (this.specialPoseState == SpecialPoseState.JumpCharge || this.specialPoseState == SpecialPoseState.Jump || this.specialPoseState == SpecialPoseState.JumpLand))
		{
			JumpPoseResolve();
		}
		if ((bool)poseAnimator)
		{
			if (this.specialPoseState == SpecialPoseState.BackKickCharge && BackKickPoseReady())
			{
				poseAnimator.BlendToPose(backKickChargePose, 0.24f);
			}
			else if (this.specialPoseState == SpecialPoseState.BackKick && BackKickPoseReady())
			{
				poseAnimator.BlendToPose(backKickPose, 0.085f);
				if (specialPoseState != this.specialPoseState)
				{
					TailKickImpulse();
				}
			}
			else if (this.specialPoseState == SpecialPoseState.BackKickRecover && (bool)poseAnimator.mainPose)
			{
				poseAnimator.BlendToPose(poseAnimator.mainPose, 0.28f);
			}
			else if (this.specialPoseState == SpecialPoseState.Stun && (bool)stunPose)
			{
				SpecialPoseSet(stunPose, 0.1f, specialPoseState);
			}
			else if (this.specialPoseState == SpecialPoseState.JumpCharge && (bool)jumpChargePose)
			{
				SpecialPoseSet(jumpChargePose, 0.08f, specialPoseState);
			}
			else if (this.specialPoseState == SpecialPoseState.Jump && (bool)jumpPose)
			{
				SpecialPoseSet(jumpPose, 0.08f, specialPoseState);
			}
			else if (this.specialPoseState == SpecialPoseState.JumpLand && (bool)enemySnatcher && enemySnatcher.JumpLandingCompressionPoseActive() && ((bool)lookUnderPose || (bool)jumpChargePose))
			{
				poseAnimator.OverridePoseMotionSpeed(2f);
				poseAnimator.BlendToPose(JumpLandingPoseGet(), jumpLandingPoseBlendTime);
			}
			else if (this.specialPoseState == SpecialPoseState.JumpLand && (bool)poseAnimator.mainPose)
			{
				poseAnimator.OverridePoseMotionSpeed(1f);
				float time = (enemySnatcher ? enemySnatcher.JumpLandingRecoveryDuration : 1.4f);
				poseAnimator.BlendToPose(poseAnimator.mainPose, time, EnemySnatcher.JumpLandingRecoveryCurve);
			}
			else if (this.specialPoseState == SpecialPoseState.StunRecover && (bool)poseAnimator.mainPose)
			{
				SpecialPoseSet(poseAnimator.mainPose, 0.1f, specialPoseState);
			}
			else if (this.specialPoseState == SpecialPoseState.Rearing && (bool)rearingPose)
			{
				poseAnimator.OverridePoseMotionSpeed(rearingPoseMotionSpeed);
				poseAnimator.BlendToPose(rearingPose, rearingPoseBlendTime);
			}
			else if (this.specialPoseState == SpecialPoseState.RearingSettle && (bool)poseAnimator.mainPose)
			{
				poseAnimator.OverridePoseMotionSpeed(rearingPoseMotionSpeed);
				poseAnimator.BlendToPose(poseAnimator.mainPose, rearingPoseBlendTime);
			}
			else if (this.specialPoseState == SpecialPoseState.Main && specialPoseState != SpecialPoseState.Main && (bool)poseAnimator.mainPose)
			{
				switch (specialPoseState)
				{
				case SpecialPoseState.Rearing:
				case SpecialPoseState.RearingSettle:
					poseAnimator.OverridePoseMotionSpeed(rearingPoseMotionSpeed, rearingPoseBlendTime);
					poseAnimator.BlendToPose(poseAnimator.mainPose, rearingPoseBlendTime);
					break;
				case SpecialPoseState.JumpLand:
					poseAnimator.BlendToPose(poseAnimator.mainPose, jumpLandingPoseBlendTime);
					break;
				default:
					if ((bool)enemySnatcher && enemySnatcher.CeilingAttached && (bool)lookUnderPose)
					{
						poseAnimator.BlendToPose(lookUnderPose, Mathf.Max(0.01f, lookUnderPoseBlendTime));
					}
					else
					{
						poseAnimator.ImpulseSetPose(poseAnimator.mainPose, 0.1f);
					}
					break;
				}
			}
		}
		if ((bool)walkSystem && this.specialPoseState == SpecialPoseState.JumpLand)
		{
			walkSystem.OverridePoseLocomotion();
		}
		if ((bool)walkSystem && this.specialPoseState == SpecialPoseState.JumpCharge)
		{
			foreach (GaitLeg gaitLeg in gaitLegs)
			{
				if (gaitLeg != null && gaitLeg.frontLeg)
				{
					walkSystem.OverrideChainLegSpringRange(gaitLeg.chain);
				}
			}
		}
		if (specialPoseState != this.specialPoseState)
		{
			SpecialPoseGroundingEnter(specialPoseState);
		}
	}

	private void LookUnderPoseReset()
	{
		if (lookUnderPoseTimer > 0f && (bool)poseAnimator && poseAnimator.currentPose == lookUnderPose && (bool)poseAnimator.mainPose)
		{
			float num = Mathf.Max(0.01f, lookUnderPoseBlendTime);
			poseAnimator.BlendToPose(poseAnimator.mainPose, num);
			if ((bool)walkSystem)
			{
				walkSystem.OverridePoseLocomotion(num + 0.1f);
			}
		}
		lookUnderPoseTimer = 0f;
		lookUnderSoundTimer = 0f;
	}

	private void LookUnderPoseTick()
	{
		if (!poseAnimator)
		{
			return;
		}
		if (specialPoseState != SpecialPoseState.Main)
		{
			lookUnderPoseTimer = 0f;
			return;
		}
		float num = Mathf.Max(0.01f, lookUnderPoseBlendTime);
		if ((bool)enemySnatcher && (enemySnatcher.LookUnderActive || enemySnatcher.CeilingAttached))
		{
			if (!lookUnderPose)
			{
				lookUnderPose = poseAnimator.GetPoseByName("look under");
			}
			if (!lookUnderPose)
			{
				return;
			}
			lookUnderPoseTimer = num + 0.1f;
			poseAnimator.BlendToPose(lookUnderPose, num);
		}
		else
		{
			if (lookUnderPoseTimer <= 0f)
			{
				return;
			}
			lookUnderPoseTimer = Mathf.Max(0f, lookUnderPoseTimer - Time.deltaTime);
			if ((bool)poseAnimator.mainPose)
			{
				poseAnimator.BlendToPose(poseAnimator.mainPose, num);
			}
		}
		if ((bool)walkSystem)
		{
			walkSystem.OverridePoseLocomotion();
		}
	}

	private void LookUnderSoundTick()
	{
		if (!enemySnatcher)
		{
			return;
		}
		if (enemySnatcher.LookUnderActive && !enemySnatcher.CeilingActive && specialPoseState == SpecialPoseState.Main)
		{
			if (lookUnderSoundTimer <= 0f)
			{
				enemySnatcher.SoundPlay(enemySnatcher.soundLookUnder);
			}
			lookUnderSoundTimer = 0.1f;
		}
		else if (!(lookUnderSoundTimer <= 0f))
		{
			lookUnderSoundTimer = Mathf.Max(0f, lookUnderSoundTimer - Time.deltaTime);
			if (lookUnderSoundTimer <= 0f)
			{
				enemySnatcher.SoundPlay(enemySnatcher.soundLookUnderOutro);
			}
		}
	}

	private void SpecialPoseSet(BotSystemSpringPoseAnimatorPose _pose, float _time, SpecialPoseState _previousState)
	{
		if ((bool)_pose)
		{
			if (_previousState == SpecialPoseState.Rearing || _previousState == SpecialPoseState.RearingSettle)
			{
				poseAnimator.OverridePoseMotionSpeed(rearingPoseMotionSpeed, rearingPoseBlendTime);
				poseAnimator.BlendToPose(_pose, rearingPoseBlendTime);
			}
			else
			{
				poseAnimator.ImpulseSetPose(_pose, _time);
			}
		}
	}

	private void SpecialPoseGroundingEnter(SpecialPoseState _previousState)
	{
		if (!walkSystem)
		{
			return;
		}
		if (specialPoseState != SpecialPoseState.Rearing && specialPoseState != SpecialPoseState.Main && specialPoseState != SpecialPoseState.RearingSettle && rearingRecoveryState != RearingRecoveryState.None)
		{
			RearingRecoveryStateSet(RearingRecoveryState.None);
		}
		if (specialPoseState != SpecialPoseState.JumpLand && specialPoseState != SpecialPoseState.Main && jumpLandingLegState != JumpLandingLegState.None)
		{
			JumpLandingLegStateSet(JumpLandingLegState.None);
		}
		if (specialPoseState == SpecialPoseState.JumpCharge)
		{
			jumpLandingLocomotionHoldTimer = 0f;
			specialPoseGroundingReleaseTimer = 0f;
			stunFootingRecoveryTimer = 0f;
			stunFootingStableTimer = 0f;
			stunFootingRetryTimer = 0f;
			stunFootingCullingTimer = 0f;
			stunFootingRecoveryAttempts = 0;
			StunRecoveryStateSet(StunRecoveryState.None);
			JumpLandingLegStateSet(JumpLandingLegState.None);
			GroundingSyncDeferredReset();
		}
		else if (specialPoseState == SpecialPoseState.Stun || specialPoseState == SpecialPoseState.Jump)
		{
			specialPoseGroundingReleaseTimer = 0f;
			stunFootingRecoveryTimer = 0f;
			stunFootingStableTimer = 0f;
			stunFootingRetryTimer = 0f;
			stunFootingCullingTimer = 0f;
			stunFootingRecoveryAttempts = 0;
			StunRecoveryStateSet(StunRecoveryState.None);
			JumpLandingLegStateSet(JumpLandingLegState.None);
			GroundingSyncReset();
			walkSystem.ResetAllGrounding();
		}
		else if (specialPoseState == SpecialPoseState.StunRecover)
		{
			float num = Mathf.Clamp(stunFootingRecoveryTime, 0.1f, 1f);
			specialPoseGroundingReleaseTimer = Mathf.Min(Mathf.Max(0f, stunGroundingReleaseTime), num);
			stunFootingRecoveryTimer = Mathf.Max(0f, num - specialPoseGroundingReleaseTimer);
			stunFootingStableTimer = 0f;
			stunFootingRetryTimer = Mathf.Max(0.1f, stunFootingRetryTime);
			stunFootingCullingTimer = 0f;
			stunFootingRecoveryAttempts = 0;
			StunRecoveryStateSet(StunRecoveryState.Pose);
			GroundingSyncReset();
			walkSystem.HoldWalkForRecovery(0f);
			walkSystem.ResetAllGrounding();
			walkSystem.ResetWalkPhase();
			walkSystem.SetLocomotionMotion(0f, 0f, motionShapeBlendTime);
			StunRecoveryLegsReset();
		}
		else if (specialPoseState == SpecialPoseState.JumpLand)
		{
			specialPoseGroundingReleaseTimer = 0f;
			stunFootingRecoveryTimer = 0f;
			stunFootingStableTimer = 0f;
			stunFootingRetryTimer = 0f;
			stunFootingCullingTimer = 0f;
			stunFootingRecoveryAttempts = 0;
			StunRecoveryStateSet(StunRecoveryState.None);
			GroundingSyncReset();
			JumpLandingLegStateSet(JumpLandingLegState.Pose);
		}
		else
		{
			if (specialPoseState != SpecialPoseState.Main || ((bool)enemySnatcher && enemySnatcher.CeilingAttached))
			{
				return;
			}
			switch (_previousState)
			{
			case SpecialPoseState.Rearing:
			case SpecialPoseState.RearingSettle:
				if (rearingRecoveryState == RearingRecoveryState.Complete)
				{
					walkSystem.GroundIdle();
				}
				else
				{
					ReacquireRearingFrontGrounding();
				}
				GroundingSyncQueueAll();
				RearingRecoveryStateSet(RearingRecoveryState.None);
				break;
			case SpecialPoseState.BackKickCharge:
			case SpecialPoseState.BackKick:
			case SpecialPoseState.BackKickRecover:
				CancelStopTransition();
				foreach (GaitLeg gaitLeg in gaitLegs)
				{
					if (gaitLeg != null && !gaitLeg.frontLeg && gaitLeg.chain != null)
					{
						walkSystem.ReacquireChainGrounding(gaitLeg.chain);
					}
				}
				GroundingSyncQueueAll();
				break;
			case SpecialPoseState.JumpLand:
				jumpLandingLocomotionHoldTimer = Mathf.Max(0.01f, jumpLandingLocomotionHoldTime);
				specialPoseGroundingReleaseTimer = 0f;
				if (jumpLandingLegState == JumpLandingLegState.Settled && JumpLandingGroundingValid())
				{
					walkSystem.GroundIdle();
					GroundingSyncQueueAll();
					break;
				}
				if (jumpLandingLegState != JumpLandingLegState.Released)
				{
					JumpLandingLegStateSet(JumpLandingLegState.Released);
				}
				ReacquireJumpLandingGrounding();
				break;
			case SpecialPoseState.StunRecover:
			{
				specialPoseGroundingReleaseTimer = 0f;
				bool num2 = stunRecoveryState == StunRecoveryState.Grounded;
				bool flag = stunRecoveryState == StunRecoveryState.Released;
				if (!num2 && !flag)
				{
					StunRecoveryGroundingReset();
				}
				StunRecoveryStateSet(StunRecoveryState.None);
				break;
			}
			default:
				specialPoseGroundingReleaseTimer = 0f;
				walkSystem.ReacquireGrounding();
				break;
			}
		}
	}

	private bool BackKickPoseActive()
	{
		if (specialPoseState != SpecialPoseState.BackKickCharge && specialPoseState != SpecialPoseState.BackKick)
		{
			return specialPoseState == SpecialPoseState.BackKickRecover;
		}
		return true;
	}

	internal bool FrontPunchPoseReady()
	{
		if (!poseAnimator || !walkSystem || !RearingPoseReady())
		{
			return false;
		}
		int num = 0;
		int num2 = 0;
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null && gaitLeg.chain != null && (bool)gaitLeg.hoofTransform)
			{
				if (gaitLeg.frontLeg)
				{
					num++;
				}
				else
				{
					num2++;
				}
			}
		}
		if (num == 2)
		{
			return num2 == 2;
		}
		return false;
	}

	private bool AttackLegPoseDriven(GaitLeg _leg)
	{
		if (!BackKickPoseActive() || _leg.frontLeg)
		{
			if ((bool)enemySnatcher && enemySnatcher.FrontPunchActive)
			{
				return _leg.frontLeg;
			}
			return false;
		}
		return true;
	}

	private void FrontPunchGaitTick()
	{
		poseAnimator.CullingVisualOverride(0.2f);
		walkSystem.GameplaySimulationOverride();
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null && gaitLeg.frontLeg && gaitLeg.chain != null)
			{
				walkSystem.BlendChainForPose(gaitLeg.chain);
			}
		}
		if (enemySnatcher.currentState == EnemySnatcher.State.FrontPunchTell)
		{
			walkSystem.StopWalk();
			walkSystem.GroundIdle();
			return;
		}
		CancelStopTransition();
		MovingGateTick();
		gaitBlend = 0f;
		gaitBlendVelocity = 0f;
		sideStepBlend = 0f;
		sideStepBlendVelocity = 0f;
		GaitPhaseOffsetTick();
		currentCadence = Mathf.MoveTowards(currentCadence, isMoving ? GaitCadence() : 0f, 12f * Time.deltaTime);
		cadenceVelocity = 0f;
		if (currentCadence <= 0.005f)
		{
			walkSystem.StopWalk();
			walkSystem.GroundIdle();
			return;
		}
		walkSystem.ReleaseIdleGrounding();
		walkSystem.SelectMotion("Walk", motionShapeBlendTime);
		walkSystem.WalkImpulse(currentCadence, GaitSplineScale());
		foreach (GaitLeg gaitLeg2 in gaitLegs)
		{
			if (gaitLeg2 != null && !gaitLeg2.frontLeg && gaitLeg2.chain != null)
			{
				walkSystem.SteerChain(gaitLeg2.chain, gaitLeg2.directionSmoothed, StepLead(gaitLeg2.speed), SteerYawAllowance(), StepLateralReach());
			}
		}
	}

	private float FrontPunchFlailPhase(int _frontIndex)
	{
		return enemySnatcher.FrontPunchElapsed * Mathf.Max(0.1f, frontPunchFlailSpeed) * MathF.PI * 2f + (float)_frontIndex * MathF.PI;
	}

	private void FrontPunchLegPoseTick()
	{
		if (!enemySnatcher || !enemySnatcher.FrontPunchActive || !poseAnimator || !poseAnimator.mainPose || !rearingPose)
		{
			return;
		}
		float frontPunchPoseWeight = enemySnatcher.FrontPunchPoseWeight;
		int num = 0;
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg == null || gaitLeg.chain == null || gaitLeg.chain.bones == null)
			{
				continue;
			}
			float num2 = FrontPunchFlailPhase(num);
			float num3 = Mathf.Clamp(frontPunchLegSwing, 0f, 60f);
			float num4 = Mathf.Sin(num2) * num3;
			float num5 = Mathf.Sin(num2 - 0.85f) * num3 * 0.7f;
			float num6 = Mathf.Sin(num2 - 1.5f) * num3 * 0.55f;
			if (gaitLeg.frontLeg)
			{
				num++;
			}
			for (int i = 0; i < gaitLeg.chain.bones.Count; i++)
			{
				Transform transform = gaitLeg.chain.bones[i];
				if (!transform || !poseAnimator.TryGetBoneSpring(transform, out var _result))
				{
					continue;
				}
				BotSystemSpringPoseAnimatorPose.BoneOffset boneDataForMain = (gaitLeg.frontLeg ? rearingPose : poseAnimator.mainPose).GetBoneDataForMain(transform);
				if (boneDataForMain != null && (bool)boneDataForMain.bone)
				{
					if (!gaitLeg.frontLeg)
					{
						_result.targetLocal = boneDataForMain.bone.localRotation;
					}
					else if (!(frontPunchPoseWeight <= 0f))
					{
						Quaternion quaternion = boneDataForMain.bone.localRotation * Quaternion.Euler(i switch
						{
							4 => num6 * 0.3f, 
							3 => -40f - num6, 
							2 => 30f - num5, 
							1 => -35f + num4, 
							0 => num4 * 0.12f, 
							_ => 0f, 
						}, 0f, 0f);
						transform.localRotation = Quaternion.Slerp(transform.localRotation, quaternion, frontPunchPoseWeight);
						_result.targetLocal = transform.localRotation;
					}
				}
			}
		}
	}

	private void FrontPunchHeadNodTick()
	{
		if ((bool)enemySnatcher && enemySnatcher.FrontPunchActive)
		{
			float num = Mathf.Sin(enemySnatcher.FrontPunchElapsed * Mathf.Max(0.1f, frontPunchFlailSpeed) * MathF.PI * 2f) * frontPunchHeadNod * enemySnatcher.FrontPunchPoseWeight;
			if ((bool)neckBone)
			{
				neckBone.localRotation *= Quaternion.Euler(num * 0.4f, 0f, 0f);
			}
			if ((bool)headBone)
			{
				headBone.localRotation *= Quaternion.Euler(num, 0f, 0f);
			}
		}
	}

	private void BackKickGaitTick()
	{
		walkSystem.GameplaySimulationOverride();
		BackKickLegPoseOverride();
		if ((bool)enemySnatcher && enemySnatcher.currentState == EnemySnatcher.State.BackKickTurn)
		{
			CancelStopTransition();
			isMoving = true;
			moveStartTimer = 0f;
			stopSpeedLowTimer = 0f;
			gaitBlend = 0f;
			gaitBlendVelocity = 0f;
			sideStepBlend = 1f;
			sideStepBlendVelocity = 0f;
			currentCadence = Mathf.Max(2.5f, GaitCadence());
			cadenceVelocity = 0f;
			GaitPhaseOffsetTick();
			walkSystem.ReleaseIdleGrounding();
			walkSystem.SetLocomotionMotion(0f, 1f, motionShapeBlendTime);
			walkSystem.WalkImpulse(currentCadence, GaitSplineScale());
			{
				foreach (GaitLeg gaitLeg in gaitLegs)
				{
					if (gaitLeg != null && gaitLeg.frontLeg && gaitLeg.chain != null)
					{
						walkSystem.SteerChain(gaitLeg.chain, gaitLeg.locomotionVelocity, StepLead(gaitLeg.speed), SteerYawAllowance(), StepLateralReach());
					}
				}
				return;
			}
		}
		MovingGateTick();
		StopRequestTick();
		StopRestartTick();
		GaitBlendTick();
		SideStepBlendTick();
		GaitPhaseOffsetTick();
		GaitImpulseLogic();
	}

	private void BackKickFrontPoseTick()
	{
		if (!BackKickPoseActive() || !poseAnimator || !poseAnimator.mainPose)
		{
			return;
		}
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg == null || !gaitLeg.frontLeg || gaitLeg.chain == null || gaitLeg.chain.bones == null)
			{
				continue;
			}
			foreach (Transform bone in gaitLeg.chain.bones)
			{
				if ((bool)bone && poseAnimator.TryGetBoneSpring(bone, out var _result))
				{
					BotSystemSpringPoseAnimatorPose.BoneOffset boneDataForMain = poseAnimator.mainPose.GetBoneDataForMain(bone);
					_result.targetLocal = ((boneDataForMain != null && (bool)boneDataForMain.bone) ? boneDataForMain.bone.localRotation : _result.originalLocal);
				}
			}
		}
	}

	private void BackKickLegPoseOverride()
	{
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg == null || gaitLeg.frontLeg || gaitLeg.chain == null)
			{
				continue;
			}
			BotSystemSpringPoseAnimatorWalk.WalkChain chain = gaitLeg.chain;
			walkSystem.OverrideChainForPose(chain, Mathf.Max(0.1f, Time.deltaTime * 2f));
			chain.poseOverrideWeight = 1f;
			chain.poseOverrideWeightVelocity = 0f;
			if (!poseAnimator || chain.bones == null)
			{
				continue;
			}
			foreach (Transform bone in chain.bones)
			{
				poseAnimator.ReleaseBoneWorldRotationTarget(bone);
			}
		}
	}

	private bool SpecialPoseGaitActive()
	{
		if (specialPoseState == SpecialPoseState.Main && jumpLandingLegState != JumpLandingLegState.Settled)
		{
			return jumpLandingLocomotionHoldTimer > 0f;
		}
		return true;
	}

	private void JumpChargeGaitTick()
	{
		walkSystem.StopWalk();
		walkSystem.GroundIdle();
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null && gaitLeg.chain != null && (!gaitLeg.chain.idleGroundSupportCollider || !walkSystem.ChainGroundingTargetSupported(gaitLeg.chain)))
			{
				walkSystem.BlendChainForPose(gaitLeg.chain);
			}
		}
	}

	private void SpecialPoseGaitTick()
	{
		if ((bool)enemySnatcher && enemySnatcher.FrontPunchActive && enemySnatcher.currentState != EnemySnatcher.State.FrontPunchRecover)
		{
			FrontPunchGaitTick();
			return;
		}
		if (BackKickPoseActive())
		{
			BackKickGaitTick();
			return;
		}
		isMoving = false;
		moveStartTimer = 0f;
		if (specialPoseState == SpecialPoseState.Main && (jumpLandingLegState == JumpLandingLegState.Settled || jumpLandingLocomotionHoldTimer > 0f))
		{
			walkSystem.StopWalk();
			walkSystem.GroundIdle();
			return;
		}
		if (specialPoseState == SpecialPoseState.StunRecover)
		{
			StunRecoveryStateMachine();
			return;
		}
		currentCadence = 0f;
		cadenceVelocity = 0f;
		if (stopState != StopState.None)
		{
			StopStateSet(StopState.None);
		}
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			gaitLeg.phaseOffsetVelocity = 0f;
		}
		if (specialPoseState == SpecialPoseState.Stun)
		{
			walkSystem.StopWalk();
			OverrideAllChainsForPose();
			return;
		}
		if (specialPoseState == SpecialPoseState.JumpCharge)
		{
			JumpChargeGaitTick();
			return;
		}
		if (specialPoseState == SpecialPoseState.Jump)
		{
			walkSystem.StopWalk();
			OverrideAllChainsForPose();
			return;
		}
		if (specialPoseState == SpecialPoseState.JumpLand)
		{
			if ((bool)poseAnimator)
			{
				poseAnimator.CullingVisualOverride(0.1f);
			}
			JumpLandingLegStateMachine();
			return;
		}
		if ((bool)enemySnatcher && enemySnatcher.RearingRecoverActive)
		{
			if (enemySnatcher.FrontPunchActive && enemySnatcher.FrontPunchPoseWeight > 0f)
			{
				foreach (GaitLeg gaitLeg2 in gaitLegs)
				{
					if (gaitLeg2 != null && gaitLeg2.frontLeg && gaitLeg2.chain != null)
					{
						walkSystem.BlendChainForPose(gaitLeg2.chain);
					}
				}
				walkSystem.StopWalk();
				walkSystem.GroundIdle();
			}
			else
			{
				RearingRecoveryStateMachine();
			}
			return;
		}
		foreach (GaitLeg gaitLeg3 in gaitLegs)
		{
			if (gaitLeg3 != null && gaitLeg3.frontLeg && gaitLeg3.chain != null)
			{
				walkSystem.BlendChainForPose(gaitLeg3.chain);
			}
		}
		Vector2 vector = (enemySnatcher ? enemySnatcher.RearingHindStepMotion() : Vector2.zero);
		if (vector.x > 0f)
		{
			walkSystem.ReleaseIdleGrounding();
			walkSystem.SelectMotion("Walk", enemySnatcher.rearingHindMotionBlendTime);
			walkSystem.WalkImpulseReverse(vector.x, vector.y);
		}
		else
		{
			walkSystem.StopWalk();
			walkSystem.GroundIdle();
		}
	}

	private void JumpLandingLegStateMachine()
	{
		switch (jumpLandingLegState)
		{
		case JumpLandingLegState.None:
			JumpLandingLegStateSet(JumpLandingLegState.Pose);
			break;
		case JumpLandingLegState.Pose:
			JumpLandingLegStatePose();
			break;
		case JumpLandingLegState.Walk:
			JumpLandingLegStateWalk();
			break;
		case JumpLandingLegState.Grounding:
			JumpLandingLegStateGrounding();
			break;
		case JumpLandingLegState.Settled:
			if (!JumpLandingGroundingValid())
			{
				JumpLandingLegStateSet(JumpLandingLegState.Grounding);
				break;
			}
			walkSystem.StopWalk();
			walkSystem.GroundIdle();
			break;
		case JumpLandingLegState.Released:
			walkSystem.StopWalk();
			JumpLandingReleasedTimerTick();
			ReacquireJumpLandingGrounding();
			break;
		}
	}

	private void JumpLandingLegStatePose()
	{
		walkSystem.StopWalk();
		OverrideAllChainsForPose();
		if (walkSystem.CullingSimulationActive)
		{
			if (jumpLandingLegTimer >= Mathf.Max(0.01f, jumpLandingPoseBlendTime))
			{
				JumpLandingLegStateSet(JumpLandingLegState.Grounding);
			}
			else
			{
				jumpLandingLegTimer += Time.deltaTime;
			}
		}
	}

	private void JumpLandingLegStateWalk()
	{
		currentCadence = 0f;
		cadenceVelocity = 0f;
		walkSystem.OverridePoseLocomotion();
		walkSystem.StopWalk();
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null && gaitLeg.chain != null)
			{
				walkSystem.ReleaseChainPoseOverride(gaitLeg.chain);
				walkSystem.HoldChainSteering(gaitLeg.chain, 0f, 0f, 1f);
			}
		}
		walkSystem.GroundIdle();
		if (walkSystem.CullingSimulationActive)
		{
			JumpLandingFootingTick();
			if (!JumpLandingPoseRecovering() && jumpLandingStepLeg == null)
			{
				JumpLandingLegStateSet(JumpLandingLegState.Grounding);
			}
		}
	}

	private void JumpLandingLegStateGrounding()
	{
		if ((bool)enemySnatcher && !enemySnatcher.JumpLandingCompressionPoseActive() && JumpLandingPoseRecovering())
		{
			JumpLandingLegStateSet(JumpLandingLegState.Walk);
			return;
		}
		walkSystem.StopWalk();
		if (walkSystem.CullingSimulationActive)
		{
			JumpLandingFootingTick();
		}
		bool flag = false;
		bool flag2 = true;
		float searchRadius = ((jumpLandingLegTimer >= Mathf.Max(0.05f, jumpLandingGroundingStableTime)) ? Mathf.Max(0f, jumpLandingNearbyFootingRadius) : 0f);
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg == null || gaitLeg.chain == null)
			{
				continue;
			}
			flag = true;
			if (gaitLeg == jumpLandingStepLeg || gaitLeg.chain.recoveryStepActive)
			{
				flag2 = false;
			}
			else if (!walkSystem.CullingSimulationActive)
			{
				if (!gaitLeg.chain.idleGroundCaptured)
				{
					walkSystem.OverrideChainForPose(gaitLeg.chain);
				}
				flag2 = false;
			}
			else if (!walkSystem.ChainGroundingTargetSupported(gaitLeg.chain) && !walkSystem.ReacquireChainGroundingOnSurface(gaitLeg.chain, searchRadius, jumpLandingFootApproachSpeed, JumpLandingApproachTime()))
			{
				flag2 = false;
			}
			else if (gaitLeg.chain.poseOverrideTimer > 0f || gaitLeg.chain.poseOverrideWeight > 0.0005f || !walkSystem.ChainGroundingSettled(gaitLeg.chain))
			{
				flag2 = false;
			}
		}
		walkSystem.GroundIdle();
		if (!walkSystem.CullingSimulationActive)
		{
			return;
		}
		if (!flag)
		{
			JumpLandingLegStateSet(JumpLandingLegState.Settled);
			return;
		}
		if (JumpLandingPoseRecovering() || jumpLandingStepLeg != null)
		{
			jumpLandingLegTimer = 0f;
			jumpLandingGroundingStableTimer = 0f;
			return;
		}
		if (flag2)
		{
			jumpLandingGroundingStableTimer += Time.deltaTime;
		}
		else
		{
			jumpLandingGroundingStableTimer = 0f;
		}
		if (jumpLandingGroundingStableTimer >= Mathf.Max(0.01f, jumpLandingGroundingStableTime))
		{
			JumpLandingLegStateSet(JumpLandingLegState.Settled);
		}
		else if (jumpLandingLegTimer >= Mathf.Max(0.1f, jumpLandingGroundingTimeout))
		{
			JumpLandingLegStateSet(JumpLandingLegState.Released);
		}
		else
		{
			jumpLandingLegTimer += Time.deltaTime;
		}
	}

	private bool JumpLandingPoseRecovering()
	{
		if (!enemySnatcher || !enemySnatcher.JumpLandingCompressionPoseActive())
		{
			if ((bool)poseAnimator && (bool)poseAnimator.mainPose)
			{
				return !poseAnimator.PoseBlendComplete(poseAnimator.mainPose);
			}
			return false;
		}
		return true;
	}

	private void JumpLandingFootingTick()
	{
		foreach (GaitLeg gaitLeg2 in gaitLegs)
		{
			if (gaitLeg2 != null && gaitLeg2.chain != null && gaitLeg2 != jumpLandingStepLeg && walkSystem.ChainGroundingTargetSupported(gaitLeg2.chain))
			{
				walkSystem.RefreshChainGroundingStance(gaitLeg2.chain);
			}
		}
		if (jumpLandingStepLeg != null)
		{
			BotSystemSpringPoseAnimatorWalk.WalkChain chain = jumpLandingStepLeg.chain;
			if (chain.recoveryStepActive && chain.recoveryStepProgress >= 1f)
			{
				walkSystem.CompleteChainFootingStep(chain);
				GroundingSyncQueue(jumpLandingStepLeg);
				jumpLandingStepLeg = null;
				jumpLandingStepTimer = 0f;
				jumpLandingStepGapTimer = ((jumpLandingLegState == JumpLandingLegState.Walk) ? 0f : Mathf.Max(0f, stopStepStagger));
				return;
			}
			jumpLandingStepTimer += Time.deltaTime;
			float num = Mathf.Max(0.05f, footingStepTime);
			if (jumpLandingLegState == JumpLandingLegState.Walk)
			{
				float num2 = (enemySnatcher ? enemySnatcher.JumpLandingRecoveryDuration : 1.4f);
				num = Mathf.Min(num / Mathf.Max(0.1f, jumpLandingWalkCadence), num2 / ((float)Mathf.Max(1, gaitLegs.Count) * 1.5f));
			}
			walkSystem.SetChainRecoveryStep(chain, Mathf.Clamp01(jumpLandingStepTimer / Mathf.Max(0.05f, num)));
		}
		else if (jumpLandingStepGapTimer > 0f)
		{
			jumpLandingStepGapTimer = Mathf.Max(0f, jumpLandingStepGapTimer - Time.deltaTime);
		}
		else
		{
			if (((bool)enemySnatcher && enemySnatcher.JumpLandingCompressionPoseActive()) || (jumpLandingLegState != JumpLandingLegState.Walk && !walkSystem.NeedsNewFooting()))
			{
				return;
			}
			GaitLeg gaitLeg = null;
			float num3 = 0f;
			foreach (GaitLeg gaitLeg3 in gaitLegs)
			{
				if (gaitLeg3 == null || gaitLeg3.chain == null || gaitLeg3.chain.recoveryStepActive || gaitLeg3.chain.poseOverrideTimer > 0f || gaitLeg3.chain.poseOverrideWeight > 0.0005f || !walkSystem.ChainGroundingSupported(gaitLeg3.chain))
				{
					continue;
				}
				float num4 = walkSystem.ChainFootingError(gaitLeg3.chain);
				if (jumpLandingLegState == JumpLandingLegState.Walk)
				{
					if (num4 <= Mathf.Max(0.025f, walkSystem.groundSnapIdlePoseTolerance * 0.25f))
					{
						continue;
					}
				}
				else if (!walkSystem.ChainNeedsFootingStep(gaitLeg3.chain))
				{
					continue;
				}
				if (gaitLeg == null || !(num4 <= num3))
				{
					gaitLeg = gaitLeg3;
					num3 = num4;
				}
			}
			if (gaitLeg != null)
			{
				walkSystem.BeginChainFootingStep(gaitLeg.chain);
				jumpLandingStepLeg = gaitLeg;
				jumpLandingStepTimer = 0f;
				walkSystem.SetChainRecoveryStep(gaitLeg.chain, 0f);
			}
		}
	}

	private void JumpLandingStepReset()
	{
		if ((bool)walkSystem && jumpLandingStepLeg != null)
		{
			walkSystem.ClearChainRecoveryStep(jumpLandingStepLeg.chain);
		}
		jumpLandingStepLeg = null;
		jumpLandingStepTimer = 0f;
		jumpLandingStepGapTimer = 0f;
	}

	private void ReacquireJumpLandingGrounding(bool _refreshStance = false)
	{
		float searchRadius = ((jumpLandingLegState == JumpLandingLegState.Released && jumpLandingLegTimer >= Mathf.Max(0.1f, jumpLandingGroundingStableTime)) ? Mathf.Max(0f, jumpLandingNearbyFootingRadius) : 0f);
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null && gaitLeg.chain != null && (_refreshStance || !walkSystem.ChainGroundingTargetSupported(gaitLeg.chain)))
			{
				walkSystem.ReacquireChainGroundingOnSurface(gaitLeg.chain, searchRadius, jumpLandingFootApproachSpeed, JumpLandingApproachTime());
			}
		}
		walkSystem.GroundIdle();
	}

	private bool JumpLandingPoseReleased()
	{
		bool result = false;
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null && gaitLeg.chain != null)
			{
				result = true;
				if (gaitLeg.chain.poseOverrideTimer > 0f || gaitLeg.chain.poseOverrideWeight > 0.0005f)
				{
					return false;
				}
			}
		}
		return result;
	}

	private bool JumpLandingGroundingValid()
	{
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null && gaitLeg.chain != null)
			{
				if (gaitLeg.chain.poseOverrideTimer > 0f || gaitLeg.chain.poseOverrideWeight > 0.0005f)
				{
					return false;
				}
				if (!walkSystem.ChainGroundingTargetSupported(gaitLeg.chain))
				{
					return false;
				}
				if (!walkSystem.ChainGroundingSettled(gaitLeg.chain))
				{
					return false;
				}
			}
		}
		return true;
	}

	private float JumpLandingApproachTime()
	{
		if (!enemySnatcher)
		{
			return 2f;
		}
		return enemySnatcher.JumpLandingMaximumDuration;
	}

	internal void JumpLandingMaximumRelease()
	{
		jumpLandingMaximumTimer = Mathf.Max(jumpLandingMaximumTimer, enemySnatcher ? enemySnatcher.JumpLandingMaximumDuration : 2f);
	}

	internal void JumpLandingMaximumReset()
	{
		jumpLandingMaximumTimer = 0f;
	}

	private void JumpLandingMaximumTick()
	{
		if (jumpLandingLegState == JumpLandingLegState.None)
		{
			return;
		}
		if (specialPoseState != SpecialPoseState.JumpLand && specialPoseState != SpecialPoseState.Main)
		{
			jumpLandingMaximumTimer = 0f;
			return;
		}
		jumpLandingMaximumTimer += Time.deltaTime;
		float num = (enemySnatcher ? enemySnatcher.JumpLandingMaximumDuration : 2f);
		if (jumpLandingMaximumTimer < num || specialPoseState != SpecialPoseState.Main || ((bool)poseAnimator && (bool)poseAnimator.mainPose && !poseAnimator.PoseBlendComplete(poseAnimator.mainPose)))
		{
			return;
		}
		jumpLandingLocomotionHoldTimer = Mathf.Max(0.01f, jumpLandingLocomotionHoldTime);
		bool flag = (bool)walkSystem && jumpLandingLegState == JumpLandingLegState.Settled && JumpLandingGroundingValid();
		if (flag)
		{
			foreach (GaitLeg gaitLeg in gaitLegs)
			{
				if (gaitLeg != null && gaitLeg.chain != null)
				{
					walkSystem.RefreshChainGroundingStance(gaitLeg.chain, _restorePoseRotation: true);
				}
			}
		}
		JumpLandingLegStateSet(JumpLandingLegState.None);
		GroundingSyncDeferredReset();
		if ((bool)walkSystem)
		{
			if (flag)
			{
				walkSystem.GroundIdle();
				GroundingSyncQueueAll();
			}
			else
			{
				ReacquireJumpLandingGrounding(_refreshStance: true);
				GroundingSyncQueueAll();
			}
		}
	}

	private void JumpLandingMainTick()
	{
		if (specialPoseState != SpecialPoseState.Main || (jumpLandingLegState != JumpLandingLegState.Settled && jumpLandingLegState != JumpLandingLegState.Released) || !walkSystem || !walkSystem.CullingSimulationActive || ((bool)poseAnimator && (bool)poseAnimator.mainPose && !poseAnimator.PoseBlendComplete(poseAnimator.mainPose)))
		{
			return;
		}
		if (jumpLandingLegState == JumpLandingLegState.Settled)
		{
			if (!JumpLandingGroundingValid())
			{
				JumpLandingLegStateSet(JumpLandingLegState.Released);
				return;
			}
			walkSystem.GroundIdle();
			jumpLandingLegTimer += Time.deltaTime;
			if (jumpLandingLegTimer < Mathf.Max(0.01f, jumpLandingPoseBlendTime))
			{
				return;
			}
			foreach (GaitLeg gaitLeg in gaitLegs)
			{
				if (gaitLeg != null && gaitLeg.chain != null)
				{
					walkSystem.RefreshChainGroundingStance(gaitLeg.chain, _restorePoseRotation: true);
				}
			}
			GroundingSyncQueueAll();
			JumpLandingLegStateSet(JumpLandingLegState.None);
			return;
		}
		if (isMoving)
		{
			bool flag = true;
			foreach (GaitLeg gaitLeg2 in gaitLegs)
			{
				if (gaitLeg2 != null && gaitLeg2.chain != null && !walkSystem.ReleaseChainPoseOverride(gaitLeg2.chain))
				{
					flag = false;
				}
			}
			if (flag)
			{
				GroundingSyncQueueAll();
				JumpLandingLegStateSet(JumpLandingLegState.None);
			}
			return;
		}
		float searchRadius = ((jumpLandingLegTimer >= Mathf.Max(0.1f, jumpLandingGroundingStableTime)) ? Mathf.Max(0f, jumpLandingNearbyFootingRadius) : 0f);
		JumpLandingReleasedTimerTick();
		bool flag2 = true;
		foreach (GaitLeg gaitLeg3 in gaitLegs)
		{
			if (gaitLeg3 != null && gaitLeg3.chain != null && !walkSystem.ChainGroundingTargetSupported(gaitLeg3.chain) && !walkSystem.ReacquireChainGroundingOnSurface(gaitLeg3.chain, searchRadius, jumpLandingFootApproachSpeed, JumpLandingApproachTime()))
			{
				flag2 = false;
			}
		}
		walkSystem.GroundIdle();
		if (!flag2 || !JumpLandingGroundingValid())
		{
			jumpLandingGroundingStableTimer = 0f;
			return;
		}
		jumpLandingGroundingStableTimer += Time.deltaTime;
		if (jumpLandingGroundingStableTimer < Mathf.Max(0.01f, jumpLandingGroundingStableTime))
		{
			return;
		}
		foreach (GaitLeg gaitLeg4 in gaitLegs)
		{
			if (gaitLeg4 != null && gaitLeg4.chain != null)
			{
				walkSystem.RefreshChainGroundingStance(gaitLeg4.chain, _restorePoseRotation: true);
			}
		}
		GroundingSyncQueueAll();
		JumpLandingLegStateSet(JumpLandingLegState.None);
	}

	private void JumpLandingReleasedTimerTick()
	{
		if ((bool)walkSystem && walkSystem.CullingSimulationActive)
		{
			jumpLandingLegTimer += Time.deltaTime;
		}
	}

	private void JumpLandingLegStateSet(JumpLandingLegState _state)
	{
		if (jumpLandingLegState == _state)
		{
			return;
		}
		if (jumpLandingLegState == JumpLandingLegState.Walk && (bool)walkSystem)
		{
			walkSystem.StopWalk();
		}
		JumpLandingStepReset();
		if (_state == JumpLandingLegState.Pose)
		{
			jumpLandingMaximumTimer = 0f;
		}
		jumpLandingLegState = _state;
		jumpLandingLegTimer = 0f;
		jumpLandingGroundingStableTimer = 0f;
		if (jumpLandingLegState == JumpLandingLegState.Walk && (bool)walkSystem)
		{
			foreach (GaitLeg gaitLeg in gaitLegs)
			{
				if (gaitLeg != null && gaitLeg.chain != null)
				{
					walkSystem.ClearChainRecoveryStep(gaitLeg.chain);
					walkSystem.ClearChainStopSplineCollapse(gaitLeg.chain);
					walkSystem.SetChainRecovery(gaitLeg.chain, 1f, _releaseFootPlant: false);
					if (gaitLeg.frontLeg)
					{
						walkSystem.OverrideChainLegSpringRange(gaitLeg.chain, jumpLandingPoseBlendTime);
					}
				}
			}
		}
		if (jumpLandingLegState == JumpLandingLegState.Released)
		{
			ReacquireJumpLandingGrounding();
		}
		if (jumpLandingLegState == JumpLandingLegState.Settled)
		{
			GroundingSyncQueueAll();
		}
	}

	private void RearingRecoveryStateMachine()
	{
		switch (rearingRecoveryState)
		{
		case RearingRecoveryState.None:
			RearingRecoveryStateSet(RearingRecoveryState.Pose);
			break;
		case RearingRecoveryState.Pose:
			RearingRecoveryStatePose();
			break;
		case RearingRecoveryState.Grounding:
			RearingRecoveryStateGrounding();
			break;
		case RearingRecoveryState.Complete:
		case RearingRecoveryState.Released:
			walkSystem.StopWalk();
			walkSystem.GroundIdle();
			break;
		}
	}

	private void RearingRecoveryStatePose()
	{
		walkSystem.StopWalk();
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null && gaitLeg.frontLeg && gaitLeg.chain != null)
			{
				walkSystem.BlendChainForPose(gaitLeg.chain);
			}
		}
		walkSystem.GroundIdle();
		if (walkSystem.CullingSimulationActive)
		{
			if (rearingRecoveryTimer >= Mathf.Max(0.01f, rearingPoseBlendTime))
			{
				RearingRecoveryStateSet(RearingRecoveryState.Grounding);
			}
			else
			{
				rearingRecoveryTimer += Time.deltaTime;
			}
		}
	}

	private void RearingRecoveryStateGrounding()
	{
		walkSystem.StopWalk();
		walkSystem.GroundIdle();
		if (!walkSystem.CullingSimulationActive)
		{
			return;
		}
		int num = 0;
		bool flag = true;
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null && gaitLeg.frontLeg && gaitLeg.chain != null)
			{
				num++;
				if (gaitLeg.chain.poseOverrideTimer > 0f || gaitLeg.chain.poseOverrideWeight > 0.0005f || !walkSystem.ChainGroundingSettled(gaitLeg.chain))
				{
					flag = false;
				}
			}
		}
		if (num == 0)
		{
			RearingRecoveryStateSet(RearingRecoveryState.Complete);
			return;
		}
		if (flag)
		{
			rearingGroundingStableTimer += Time.deltaTime;
		}
		else
		{
			rearingGroundingStableTimer = 0f;
		}
		if (rearingGroundingStableTimer >= Mathf.Max(0.01f, rearingGroundingStableTime))
		{
			RearingRecoveryStateSet(RearingRecoveryState.Complete);
		}
		else if (rearingRecoveryTimer >= Mathf.Max(0.1f, rearingGroundingTimeout))
		{
			RearingRecoveryStateSet(RearingRecoveryState.Released);
		}
		else
		{
			rearingRecoveryTimer += Time.deltaTime;
		}
	}

	private void ReacquireRearingFrontGrounding()
	{
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null && gaitLeg.frontLeg && gaitLeg.chain != null)
			{
				walkSystem.ReacquireChainGrounding(gaitLeg.chain);
			}
		}
		walkSystem.GroundIdle();
	}

	private void RearingRecoveryStateSet(RearingRecoveryState _state)
	{
		if (rearingRecoveryState != _state)
		{
			rearingRecoveryState = _state;
			rearingRecoveryTimer = 0f;
			rearingGroundingStableTimer = 0f;
			if (rearingRecoveryState == RearingRecoveryState.Grounding)
			{
				ReacquireRearingFrontGrounding();
			}
		}
	}

	private void StunRecoveryStateMachine()
	{
		switch (stunRecoveryState)
		{
		case StunRecoveryState.None:
			StunRecoveryStateSet(StunRecoveryState.Pose);
			break;
		case StunRecoveryState.Pose:
			StunRecoveryStatePose();
			break;
		case StunRecoveryState.Walk:
			StunRecoveryStateWalk();
			break;
		case StunRecoveryState.Settle:
			StunRecoveryStateSettle();
			break;
		case StunRecoveryState.Fallback:
			StunRecoveryStateFallback();
			break;
		case StunRecoveryState.Grounded:
			StunRecoveryStateGrounded();
			break;
		case StunRecoveryState.Released:
			StunRecoveryStateReleased();
			break;
		}
	}

	private void StunRecoveryStatePose()
	{
		currentCadence = 0f;
		cadenceVelocity = 0f;
		if (stopState != StopState.None)
		{
			StopStateSet(StopState.None);
		}
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			gaitLeg.phaseOffsetVelocity = 0f;
		}
		walkSystem.StopWalk();
		OverrideAllChainsForPose();
		if (specialPoseGroundingReleaseTimer > 0f)
		{
			specialPoseGroundingReleaseTimer = Mathf.Max(0f, specialPoseGroundingReleaseTimer - Time.deltaTime);
			if (specialPoseGroundingReleaseTimer > 0f)
			{
				return;
			}
		}
		walkSystem.ReacquireGrounding();
		StunRecoveryStateSet(StunRecoveryState.Walk);
	}

	private void StunRecoveryStateWalk()
	{
		if (stopState != StopState.None)
		{
			StopStateSet(StopState.None);
		}
		float speedMultiplier = (currentCadence = Mathf.Max(0.01f, stunFootingRecoveryCadence));
		cadenceVelocity = 0f;
		walkSystem.ReleaseIdleGrounding();
		walkSystem.SetLocomotionMotion(0f, 0f, motionShapeBlendTime);
		walkSystem.WalkImpulse(speedMultiplier, 0f);
		if (!StunRecoverySimulationReady())
		{
			return;
		}
		if (walkSystem.RecoveryPipelineAuthority() < 0.95f)
		{
			StunRecoveryRetryTick();
			return;
		}
		StunRecoveryTouchdownTick();
		if (stunFootingRecoveryTimer > 0f)
		{
			stunFootingRecoveryTimer = Mathf.Max(0f, stunFootingRecoveryTimer - Time.deltaTime);
		}
		else if (!StunRecoveryAllStepped())
		{
			StunRecoveryRetryTick();
		}
		else
		{
			StunRecoveryStateSet(StunRecoveryState.Settle);
		}
	}

	private void StunRecoveryStateSettle()
	{
		currentCadence = 0f;
		cadenceVelocity = 0f;
		if (!StunRecoverySimulationReady())
		{
			return;
		}
		if (stopState != StopState.None)
		{
			GaitPhaseOffsetTick();
			StopStateMachine();
			stunFootingStableTimer = 0f;
			if (stopState != StopState.None)
			{
				StunRecoveryRetryTick();
			}
			return;
		}
		walkSystem.StopWalk();
		walkSystem.GroundIdle();
		if (!StunRecoveryAllGrounded())
		{
			stunFootingStableTimer = 0f;
			StunRecoveryRetryTick();
		}
		else if (stunFootingStableTimer >= Mathf.Max(0.05f, stunFootingSettleTime))
		{
			StunRecoveryStateSet(StunRecoveryState.Grounded);
		}
		else
		{
			stunFootingStableTimer += Time.deltaTime;
		}
	}

	private void StunRecoveryStateFallback()
	{
		currentCadence = 0f;
		cadenceVelocity = 0f;
		walkSystem.StopWalk();
		walkSystem.GroundIdle();
		if (!StunRecoverySimulationReady())
		{
			return;
		}
		if (StunRecoveryAllGrounded())
		{
			stunFootingStableTimer += Time.deltaTime;
			if (stunFootingStableTimer >= Mathf.Max(0.05f, stunFootingSettleTime))
			{
				StunRecoveryStateSet(StunRecoveryState.Grounded);
			}
		}
		else
		{
			stunFootingStableTimer = 0f;
			if (stunFootingRetryTimer > 0f)
			{
				stunFootingRetryTimer = Mathf.Max(0f, stunFootingRetryTimer - Time.deltaTime);
			}
			else
			{
				StunRecoveryStateSet(StunRecoveryState.Released);
			}
		}
	}

	private void StunRecoveryStateGrounded()
	{
		currentCadence = 0f;
		cadenceVelocity = 0f;
		walkSystem.StopWalk();
		walkSystem.GroundIdle();
	}

	private void StunRecoveryStateReleased()
	{
		currentCadence = 0f;
		cadenceVelocity = 0f;
		walkSystem.StopWalk();
		walkSystem.GroundIdle();
	}

	private void StunRecoveryStateSet(StunRecoveryState _state)
	{
		if (stunRecoveryState != _state)
		{
			stunRecoveryState = _state;
			stunFootingStableTimer = 0f;
			if (stunRecoveryState == StunRecoveryState.Walk)
			{
				stunFootingRetryTimer = Mathf.Max(0.1f, stunFootingRetryTime);
			}
			else if (stunRecoveryState == StunRecoveryState.Settle)
			{
				stunFootingRetryTimer = Mathf.Max(Mathf.Max(0.1f, stunFootingRetryTime), StunRecoverySettleRetryTime());
				currentCadence = Mathf.Max(0.01f, stunFootingRecoveryCadence);
				cadenceVelocity = 0f;
				BeginStopTransition(1f);
			}
			else if (stunRecoveryState == StunRecoveryState.Fallback)
			{
				StunRecoveryGroundingReset();
				stunFootingRetryTimer = Mathf.Max(0.1f, stunFootingSafeReleaseTime);
			}
			else if (stunRecoveryState == StunRecoveryState.Grounded)
			{
				GroundingSyncQueueAll();
			}
		}
	}

	private void StunRecoveryGroundingReset()
	{
		currentCadence = 0f;
		cadenceVelocity = 0f;
		if (stopState != StopState.None)
		{
			StopStateSet(StopState.None);
		}
		FootingStepFinishReset();
		walkSystem.ResetAllGrounding();
		walkSystem.ReacquireGrounding();
	}

	private void StunRecoveryTouchdownTick()
	{
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null && gaitLeg.chain != null)
			{
				bool flag = gaitLeg.chain.footEndpointState == BotSystemSpringPoseAnimatorWalk.FootEndpointState.Grounded;
				if (!gaitLeg.stunRecoveryLifted && walkSystem.ChainFootLifted(gaitLeg.chain))
				{
					gaitLeg.stunRecoveryLifted = true;
				}
				else if (flag && gaitLeg.stunRecoveryLifted && walkSystem.ChainGroundingSupported(gaitLeg.chain))
				{
					gaitLeg.stunRecoveryGrounded = true;
				}
			}
		}
	}

	private bool StunRecoveryAllStepped()
	{
		bool result = false;
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null && gaitLeg.chain != null)
			{
				result = true;
				if (!gaitLeg.stunRecoveryGrounded)
				{
					return false;
				}
			}
		}
		return result;
	}

	private bool StunRecoveryAllGrounded()
	{
		bool result = false;
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null && gaitLeg.chain != null)
			{
				result = true;
				if (!walkSystem.ChainGroundingSettled(gaitLeg.chain))
				{
					return false;
				}
			}
		}
		return result;
	}

	private bool StunRecoverySimulationReady()
	{
		if (!walkSystem.CullingSimulationActive)
		{
			stunFootingCullingTimer = 0.1f;
			return false;
		}
		if (stunFootingCullingTimer <= 0f)
		{
			return true;
		}
		stunFootingCullingTimer = 0f;
		StunRecoveryWalkRestart(StunRecoveryCycleTime());
		return false;
	}

	private void StunRecoveryRetryTick()
	{
		if (stunFootingRetryTimer > 0f)
		{
			stunFootingRetryTimer = Mathf.Max(0f, stunFootingRetryTimer - Time.deltaTime);
		}
		else if (stunFootingRecoveryAttempts < Mathf.Max(0, stunFootingRetryCount))
		{
			stunFootingRecoveryAttempts++;
			StunRecoveryWalkRestart(StunRecoveryCycleTime());
		}
		else
		{
			StunRecoveryStateSet(StunRecoveryState.Fallback);
		}
	}

	private void StunRecoveryWalkRestart(float _minimumTime)
	{
		stunFootingRecoveryTimer = Mathf.Max(stunFootingRecoveryTimer, Mathf.Max(0.1f, _minimumTime));
		stunFootingRetryTimer = Mathf.Max(0.1f, stunFootingRetryTime);
		stunFootingStableTimer = 0f;
		if (stopState != StopState.None)
		{
			StopStateSet(StopState.None);
		}
		walkSystem.HoldWalkForRecovery(0f);
		walkSystem.ResetAllGrounding();
		walkSystem.ResetWalkPhase();
		walkSystem.SetLocomotionMotion(0f, 0f, motionShapeBlendTime);
		walkSystem.ReacquireGrounding();
		StunRecoveryLegsReset();
		StunRecoveryStateSet(StunRecoveryState.Walk);
	}

	private float StunRecoveryCycleTime()
	{
		return 1f / Mathf.Max(0.01f, stunFootingRecoveryCadence);
	}

	private float StunRecoverySettleRetryTime()
	{
		int num = Mathf.Max(4, gaitLegs.Count) * 2;
		float num2 = Mathf.Max(0.05f, footingStepTime) + Mathf.Max(0f, stopStepStagger);
		float num3 = (walkSystem ? Mathf.Max(0f, walkSystem.blendOutTime) : 0f);
		float num4 = (walkSystem ? Mathf.Max(0f, walkSystem.groundSnapIdleReplantTime) : 0f);
		return StopRecoveryDuration() + Mathf.Max(0.05f, stopSettleForceTime) + num3 + num4 + (float)num * num2 + 0.5f;
	}

	private void StunRecoveryLegsReset()
	{
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null && gaitLeg.chain != null)
			{
				gaitLeg.stunRecoveryLifted = false;
				gaitLeg.stunRecoveryGrounded = false;
				gaitLeg.chain.phaseOffset = gaitLeg.walkPhaseOffset;
				gaitLeg.phaseOffsetVelocity = 0f;
			}
		}
	}

	private void GroundingSyncQueueAll()
	{
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			GroundingSyncQueue(gaitLeg);
		}
		if (groundingSyncPendingMask != 0)
		{
			groundingSyncCooldownTimer = 0f;
		}
	}

	private void OverrideAllChainsForPose()
	{
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null && gaitLeg.chain != null)
			{
				walkSystem.OverrideChainForPose(gaitLeg.chain);
			}
		}
	}

	private void LinkGaitLegs()
	{
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			foreach (BotSystemSpringPoseAnimatorWalk.WalkChain chain in walkSystem.chains)
			{
				if (string.Equals(chain.name, gaitLeg.chainName, StringComparison.OrdinalIgnoreCase))
				{
					gaitLeg.chain = chain;
					if (chain.bones.Count > 0)
					{
						gaitLeg.hoofTransform = chain.bones[chain.bones.Count - 1];
					}
					break;
				}
			}
			if (gaitLeg.chain == null)
			{
				Debug.LogWarning("snatcher gait leg '" + gaitLeg.chainName + "' has no walk chain with that name on " + base.gameObject.name);
			}
		}
	}

	private void GaitMotionReferences()
	{
		if (!walkSystem || walkSystem.motions == null)
		{
			return;
		}
		float num = 0f;
		float num2 = 0f;
		foreach (BotSystemSpringPoseAnimatorWalk.WalkMotion motion in walkSystem.motions)
		{
			if (motion != null && motion.direction == BotSystemSpringPoseAnimatorWalk.WalkMotionDirection.Forward)
			{
				float num3 = Mathf.Max(0f, motion.referenceSpeed);
				if (num3 >= num2)
				{
					num = num2;
					num2 = num3;
				}
				else if (num3 > num)
				{
					num = num3;
				}
			}
		}
		if (num > 0f)
		{
			gaitRunMotionReferenceSpeed = num;
		}
		if (num2 > 0f)
		{
			gaitGallopMotionReferenceSpeed = num2;
		}
	}

	private void InitializeGaitLegAnchors(Transform _locomotionTransform)
	{
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			gaitLeg.directionSmoothed = _locomotionTransform.forward;
			Vector3 locomotionAnchorLocal = (gaitLeg.frontLeg ? locomotionFrontAnchorLocal : locomotionBackAnchorLocal);
			gaitLeg.locomotionAnchorLocal = locomotionAnchorLocal;
			if ((bool)gaitLeg.hoofTransform)
			{
				gaitLeg.locomotionAnchorLocal = _locomotionTransform.InverseTransformPoint(gaitLeg.hoofTransform.position);
				gaitLeg.locomotionAnchorLocal.y = 0f;
			}
		}
	}

	private void MeasureSpeedTick()
	{
		if (LocomotionMeasurementBlocked())
		{
			LocomotionMeasurementReset();
			if (jumpLandingLocomotionHoldTimer > 0f)
			{
				jumpLandingLocomotionHoldTimer = Mathf.Max(0f, jumpLandingLocomotionHoldTimer - Time.deltaTime);
			}
			return;
		}
		MeasureLocomotionVelocity();
		GaitTravelDirectionTick();
		float num = Mathf.Max(30f, Mathf.Max(runBlendEnd, enemySnatcher ? enemySnatcher.chaseSpeed : 0f) * 2f);
		if (locomotionRawSpeed > num)
		{
			currentSpeed = 0f;
			frontSpeed = 0f;
			backSpeed = 0f;
			locomotionRawSpeed = 0f;
			locomotionVelocity = Vector3.zero;
			locomotionYawRate = 0f;
			foreach (GaitLeg gaitLeg in gaitLegs)
			{
				gaitLeg.locomotionVelocity = Vector3.zero;
				gaitLeg.speed = 0f;
			}
			currentCadence = 0f;
			cadenceVelocity = 0f;
			gaitBlendVelocity = 0f;
			isMoving = false;
			moveStartTimer = 0f;
			currentSpeedVelocity = 0f;
			return;
		}
		frontSpeed = 0f;
		backSpeed = 0f;
		foreach (GaitLeg gaitLeg2 in gaitLegs)
		{
			gaitLeg2.speed = gaitLeg2.locomotionVelocity.magnitude;
			if (gaitLeg2.speed < moveSpeedThreshold)
			{
				gaitLeg2.speed = 0f;
			}
			if (gaitLeg2.frontLeg)
			{
				frontSpeed = Mathf.Max(frontSpeed, gaitLeg2.speed);
			}
			else
			{
				backSpeed = Mathf.Max(backSpeed, gaitLeg2.speed);
			}
			if (!(gaitLeg2.speed <= 0f) && !(gaitLeg2.locomotionVelocity.sqrMagnitude <= 0.0001f))
			{
				gaitLeg2.directionSmoothed = BlendGaitDirection(gaitLeg2.directionSmoothed, (gaitTravelDirection == GaitTravelDirection.Backward) ? (-gaitLeg2.locomotionVelocity) : gaitLeg2.locomotionVelocity);
			}
		}
		float num2 = Mathf.Max(frontSpeed, backSpeed);
		float num3 = ((num2 < currentSpeed) ? speedFallSmoothTime : speedRiseSmoothTime);
		currentSpeed = Mathf.Max(0f, Mathf.SmoothDamp(currentSpeed, num2, ref currentSpeedVelocity, Mathf.Max(0.01f, num3), float.PositiveInfinity, Time.deltaTime));
		BrakingTick();
	}

	private bool LocomotionMeasurementBlocked()
	{
		if (jumpLandingLocomotionHoldTimer > 0f)
		{
			return true;
		}
		if (!enemySnatcher)
		{
			return false;
		}
		if (jumpLandingLegState == JumpLandingLegState.Settled)
		{
			return true;
		}
		if (enemySnatcher.currentState != EnemySnatcher.State.JumpCharge && enemySnatcher.currentState != EnemySnatcher.State.Jump)
		{
			return enemySnatcher.currentState == EnemySnatcher.State.JumpLand;
		}
		return true;
	}

	private void LocomotionMeasurementReset()
	{
		gaitTravelDirection = GaitTravelDirection.Forward;
		locomotionPositionReady = false;
		locomotionVelocity = Vector3.zero;
		locomotionYawRate = 0f;
		locomotionRawSpeed = 0f;
		frontSpeed = 0f;
		backSpeed = 0f;
		currentSpeed = 0f;
		currentSpeedVelocity = 0f;
		isMoving = false;
		moveStartTimer = 0f;
		brakingTimer = 0f;
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null)
			{
				gaitLeg.locomotionVelocity = Vector3.zero;
				gaitLeg.speed = 0f;
			}
		}
	}

	private Vector3 FrontLocomotionVelocity()
	{
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null && gaitLeg.frontLeg)
			{
				return gaitLeg.locomotionVelocity;
			}
		}
		return Vector3.zero;
	}

	private Vector3 BackLocomotionVelocity()
	{
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null && !gaitLeg.frontLeg)
			{
				return gaitLeg.locomotionVelocity;
			}
		}
		return Vector3.zero;
	}

	private void MovementSoundTick()
	{
		if (((bool)enemy && enemy.IsStunned()) || !GaitIntentAllowed() || LocomotionMeasurementBlocked() || ((bool)teleportVisual && teleportVisual.Active))
		{
			MovementSoundReset();
			return;
		}
		movementSoundSampleTimer += Time.deltaTime;
		movementSoundTurnTimer = Mathf.Max(0f, movementSoundTurnTimer - Time.deltaTime);
		if (movementSoundCooldownTimer > 0f)
		{
			movementSoundCooldownTimer -= Time.deltaTime;
		}
		if (movementSoundLongCooldownTimer > 0f)
		{
			movementSoundLongCooldownTimer -= Time.deltaTime;
		}
		if (movementSoundSampleTimer < Mathf.Max(0.01f, movementSoundSampleTime))
		{
			return;
		}
		float num = movementSoundSampleTimer;
		movementSoundSampleTimer = 0f;
		Vector3 to = MovementSoundForward();
		float num2 = ((movementSoundPreviousForward.sqrMagnitude > 0.0001f && to.sqrMagnitude > 0.0001f) ? Vector3.SignedAngle(movementSoundPreviousForward, to, Vector3.up) : 0f);
		movementSoundPreviousForward = to;
		float num3 = Mathf.Abs(num2) * (MathF.PI / 180f) / num * Mathf.Max(0f, movementSoundAngularWeight);
		if (movementSoundTurnTimer <= 0f || num2 * movementSoundTurnAmount < 0f)
		{
			movementSoundTurnAmount = 0f;
		}
		if (num3 < Mathf.Max(0.01f, movementSoundThreshold))
		{
			return;
		}
		movementSoundTurnAmount += num2;
		movementSoundTurnTimer = Mathf.Max(Mathf.Max(0.01f, movementSoundTurnResetTime), num * 2f);
		if (!(Mathf.Abs(movementSoundTurnAmount) < Mathf.Clamp(movementSoundTurnAngle, 1f, 180f)))
		{
			if (num3 >= Mathf.Max(movementSoundThreshold, movementSoundLongThreshold) && movementSoundLongCooldownTimer <= 0f)
			{
				SoundPlay(soundMoveLong);
				movementSoundTurnAmount = 0f;
				movementSoundLongCooldownTimer = Mathf.Max(0.01f, movementSoundLongCooldown);
				movementSoundCooldownTimer = Mathf.Max(movementSoundCooldownTimer, movementSoundLongCooldownTimer);
			}
			else if (!(num3 < movementSoundThreshold) && !(movementSoundCooldownTimer > 0f))
			{
				SoundPlay(soundMove);
				movementSoundTurnAmount = 0f;
				movementSoundCooldownTimer = Mathf.Max(0.01f, movementSoundCooldown);
			}
		}
	}

	private void MovementSoundReset()
	{
		movementSoundPreviousForward = MovementSoundForward();
		movementSoundTurnAmount = 0f;
		movementSoundTurnTimer = 0f;
		movementSoundSampleTimer = 0f;
		movementSoundCooldownTimer = 0f;
		movementSoundLongCooldownTimer = 0f;
	}

	private Vector3 MovementSoundForward()
	{
		return Vector3.ProjectOnPlane((((bool)enemy && enemy.HasRigidbody && (bool)enemy.Rigidbody) ? enemy.Rigidbody.transform : LocomotionTransform()).forward, Vector3.up);
	}

	private AudioSource SoundPlay(Sound _sound)
	{
		if (_sound == null)
		{
			return null;
		}
		if ((bool)enemySnatcher)
		{
			return enemySnatcher.SoundPlay(_sound);
		}
		Transform transform = (((bool)enemy && (bool)enemy.CenterTransform) ? enemy.CenterTransform : null);
		if (!transform && (bool)enemy && enemy.HasRigidbody && (bool)enemy.Rigidbody)
		{
			transform = enemy.Rigidbody.transform;
		}
		if (!transform)
		{
			transform = base.transform;
		}
		if ((bool)_sound.Source)
		{
			EnemySnatcher.AudioSourceFollow(_sound.Source, transform);
		}
		AudioSource audioSource = _sound.Play(transform);
		if ((bool)audioSource)
		{
			EnemySnatcher.AudioSourceFollow(audioSource, transform);
		}
		return audioSource;
	}

	private void CompactFootingTick()
	{
		if ((bool)walkSystem && (bool)enemySnatcher && GaitIntentAllowed() && !GaitBlocked() && !SpecialPoseGaitActive() && !enemySnatcher.CeilingActive && !TeleportVisualActive() && !enemySnatcher.DeathActive && (!enemy || !enemy.HasRigidbody || !enemy.Rigidbody.grabbed))
		{
			walkSystem.OverrideCompactFooting(footingMinimumRadius, footingMaximumInset, footingInsetStepTime, footingSearchInterval);
		}
	}

	private void BrakingTick()
	{
		if (brakingTimer > 0f)
		{
			brakingTimer -= Time.deltaTime;
		}
		if (currentSpeedVelocity < 0f - Mathf.Max(0.1f, brakingDeceleration))
		{
			brakingTimer = 0.15f;
		}
	}

	private Vector3 BlendGaitDirection(Vector3 _current, Vector3 _target)
	{
		_current.y = 0f;
		_target.y = 0f;
		if (_target.sqrMagnitude <= 0.0001f)
		{
			return _current;
		}
		if (_current.sqrMagnitude <= 0.0001f)
		{
			return _target.normalized;
		}
		float num = Mathf.Atan2(_current.x, _current.z) * 57.29578f;
		float num2 = Mathf.Atan2(_target.x, _target.z) * 57.29578f;
		float t = 1f - Mathf.Exp((0f - directionBlendSpeed) * Time.deltaTime);
		float y = Mathf.LerpAngle(num, num2, t);
		return Quaternion.Euler(0f, y, 0f) * Vector3.forward;
	}

	private void MeasureLocomotionVelocity()
	{
		if (!fakeVelocitiesFront && !fakeVelocitiesBack)
		{
			MeasureLocomotionTransformVelocity();
			return;
		}
		locomotionPositionReady = false;
		Vector3 vector = (fakeVelocitiesFront ? fakeVelocitiesFront.velocity : fakeVelocitiesBack.velocity);
		Vector3 vector2 = (fakeVelocitiesBack ? fakeVelocitiesBack.velocity : vector);
		vector.y = 0f;
		vector2.y = 0f;
		locomotionVelocity = (vector + vector2) * 0.5f;
		Vector3 vector3 = (fakeVelocitiesFront ? fakeVelocitiesFront.angularVelocity : fakeVelocitiesBack.angularVelocity);
		Vector3 vector4 = (fakeVelocitiesBack ? fakeVelocitiesBack.angularVelocity : vector3);
		locomotionYawRate = (vector3.y + vector4.y) * 0.5f;
		locomotionRawSpeed = 0f;
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			gaitLeg.locomotionVelocity = (gaitLeg.frontLeg ? vector : vector2);
			locomotionRawSpeed = Mathf.Max(locomotionRawSpeed, gaitLeg.locomotionVelocity.magnitude);
		}
		if (GaitIntentAllowed())
		{
			return;
		}
		locomotionVelocity = Vector3.zero;
		locomotionYawRate = 0f;
		foreach (GaitLeg gaitLeg2 in gaitLegs)
		{
			gaitLeg2.locomotionVelocity = Vector3.zero;
		}
		locomotionRawSpeed = 0f;
	}

	private void MeasureLocomotionTransformVelocity()
	{
		Transform transform = LocomotionTransform();
		Vector3 position = transform.position;
		Quaternion rotation = transform.rotation;
		if (!locomotionPositionReady || Time.deltaTime <= 0f)
		{
			locomotionPreviousPosition = position;
			locomotionPreviousRotation = rotation;
			locomotionPositionReady = true;
			locomotionVelocity = Vector3.zero;
			locomotionYawRate = 0f;
			locomotionRawSpeed = 0f;
			{
				foreach (GaitLeg gaitLeg in gaitLegs)
				{
					gaitLeg.locomotionVelocity = Vector3.zero;
				}
				return;
			}
		}
		locomotionVelocity = (position - locomotionPreviousPosition) / Time.deltaTime;
		locomotionYawRate = Mathf.DeltaAngle(locomotionPreviousRotation.eulerAngles.y, rotation.eulerAngles.y) * (MathF.PI / 180f) / Time.deltaTime;
		locomotionPreviousPosition = position;
		locomotionPreviousRotation = rotation;
		locomotionVelocity.y = 0f;
		Vector3 lhs = Vector3.up * locomotionYawRate;
		locomotionRawSpeed = 0f;
		foreach (GaitLeg gaitLeg2 in gaitLegs)
		{
			Vector3 rhs = transform.TransformVector(gaitLeg2.locomotionAnchorLocal);
			rhs.y = 0f;
			gaitLeg2.locomotionVelocity = locomotionVelocity + Vector3.Cross(lhs, rhs);
			locomotionRawSpeed = Mathf.Max(locomotionRawSpeed, gaitLeg2.locomotionVelocity.magnitude);
		}
		if (GaitIntentAllowed())
		{
			return;
		}
		locomotionVelocity = Vector3.zero;
		locomotionYawRate = 0f;
		foreach (GaitLeg gaitLeg3 in gaitLegs)
		{
			gaitLeg3.locomotionVelocity = Vector3.zero;
		}
		locomotionRawSpeed = 0f;
	}

	private Transform LocomotionTransform()
	{
		if ((bool)enemy)
		{
			return enemy.transform;
		}
		return base.transform;
	}

	private bool GaitIntentAllowed()
	{
		if (!enemySnatcher)
		{
			return true;
		}
		if (enemySnatcher.currentState != EnemySnatcher.State.Spawn && enemySnatcher.currentState != EnemySnatcher.State.Stun && enemySnatcher.currentState != EnemySnatcher.State.StunEnd && enemySnatcher.currentState != EnemySnatcher.State.Death)
		{
			return enemySnatcher.currentState != EnemySnatcher.State.Despawn;
		}
		return false;
	}

	private void MovingGateTick()
	{
		if (isMoving)
		{
			if (Mathf.Max(frontSpeed, backSpeed) <= 0f)
			{
				isMoving = false;
				moveStartTimer = 0f;
			}
		}
		else if (Mathf.Max(frontSpeed, backSpeed) > moveSpeedEnter)
		{
			moveStartTimer += Time.deltaTime;
			if (moveStartTimer >= moveStartTime)
			{
				isMoving = true;
				moveStartTimer = 0f;
			}
		}
		else
		{
			moveStartTimer = 0f;
		}
	}

	private void GaitBlendTick()
	{
		if (isMoving && walkSystem.walkWeight <= 0f)
		{
			gaitBlend = GaitBlendTarget();
			gaitBlendVelocity = 0f;
		}
		else if (!isMoving && walkSystem.walkWeight <= 0f)
		{
			gaitBlend = 0f;
			gaitBlendVelocity = 0f;
		}
		else if (isMoving || !(currentCadence <= 0f))
		{
			float target = GaitBlendTarget();
			gaitBlend = Mathf.SmoothDamp(gaitBlend, target, ref gaitBlendVelocity, Mathf.Max(0.01f, gaitBlendSmoothTime), gaitBlendSpeed, Time.deltaTime);
		}
	}

	private float FakeVelocityTravelSpeed()
	{
		return Mathf.Min(currentSpeed, locomotionVelocity.magnitude);
	}

	private float GallopPace()
	{
		if (!enemySnatcher)
		{
			return 1f;
		}
		return enemySnatcher.GallopPace;
	}

	private float GallopStartSpeed()
	{
		return Mathf.Max(trotBlendEnd, runBlendStart * GallopPace());
	}

	private float GallopBlend(float _travelSpeed)
	{
		float num = GallopStartSpeed();
		float num2 = Mathf.Max(num + 0.01f, runBlendEnd * GallopPace());
		return Mathf.InverseLerp(num, num2, _travelSpeed);
	}

	private float GaitBlendTarget()
	{
		float num = FakeVelocityTravelSpeed();
		if (num <= trotBlendStart)
		{
			return 0f;
		}
		if (num < trotBlendEnd)
		{
			return Mathf.InverseLerp(trotBlendStart, trotBlendEnd, num);
		}
		if (num <= GallopStartSpeed())
		{
			return 1f;
		}
		return 1f + GallopBlend(num);
	}

	private float GaitMotionSpeed()
	{
		float num = FakeVelocityTravelSpeed();
		if (num <= GallopStartSpeed())
		{
			return Mathf.Min(num, gaitRunMotionReferenceSpeed);
		}
		return Mathf.Lerp(gaitRunMotionReferenceSpeed, gaitGallopMotionReferenceSpeed, GallopBlend(num));
	}

	private void SideStepBlendTick()
	{
		if (!isMoving)
		{
			return;
		}
		Transform transform = LocomotionTransform();
		float num = 0f;
		float num2 = 0f;
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (!(gaitLeg.speed <= 0f) && !(gaitLeg.locomotionVelocity.sqrMagnitude <= 0.0001f))
			{
				Vector3 vector = transform.InverseTransformDirection(gaitLeg.locomotionVelocity);
				vector.y = 0f;
				float num3 = Mathf.Abs(vector.x) + Mathf.Abs(vector.z);
				if (!(num3 <= 0.0001f))
				{
					num += Mathf.Abs(vector.x) / num3 * gaitLeg.speed;
					num2 += gaitLeg.speed;
				}
			}
		}
		float value = ((num2 > 0.0001f) ? (num / num2) : 0f);
		float num4 = Mathf.Min(sideStepBlendStart, sideStepBlendEnd);
		float num5 = Mathf.Max(num4 + 0.001f, sideStepBlendEnd);
		float target = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(num4, num5, value));
		sideStepBlend = Mathf.SmoothDamp(sideStepBlend, target, ref sideStepBlendVelocity, Mathf.Max(0.01f, sideStepBlendSmoothTime), float.PositiveInfinity, Time.deltaTime);
	}

	private void GaitPhaseOffsetTick()
	{
		if (stopState == StopState.Footing)
		{
			FootingPhaseOffsetTick();
			return;
		}
		if (stopState != StopState.None)
		{
			StopPhaseOffsetTick();
			return;
		}
		float num = SmoothedGaitBlend();
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg.chain == null || AttackLegPoseDriven(gaitLeg))
			{
				continue;
			}
			float motionWeight = Mathf.MoveTowards(gaitLeg.chain.motionWeight, 1f, Time.deltaTime / Mathf.Max(0.01f, stopRestartBlendTime));
			walkSystem.SetChainRecovery(gaitLeg.chain, motionWeight, _releaseFootPlant: false);
			if (gaitLeg != footingStepFinishLeg)
			{
				walkSystem.BlendOutChainRecoveryStep(gaitLeg.chain, Time.deltaTime / Mathf.Max(0.01f, stopRestartBlendTime));
			}
			walkSystem.BlendOutChainStopSplineCollapse(gaitLeg.chain, Time.deltaTime / Mathf.Max(0.01f, stopRestartBlendTime));
			float num2 = ((!(num <= 1f)) ? LerpPhase(gaitLeg.trotPhaseOffset, gaitLeg.runPhaseOffset, num - 1f) : LerpPhase(gaitLeg.walkPhaseOffset, gaitLeg.trotPhaseOffset, num));
			num2 = LerpPhase(num2, gaitLeg.walkPhaseOffset, sideStepBlend);
			if (walkSystem.walkWeight <= 0.01f)
			{
				gaitLeg.chain.phaseOffset = num2;
				gaitLeg.phaseOffsetVelocity = 0f;
				continue;
			}
			float phaseOffset = gaitLeg.chain.phaseOffset;
			float num3 = Mathf.DeltaAngle(gaitLeg.chain.phaseOffset * 360f, num2 * 360f);
			float num4 = Mathf.Min(b: Mathf.Abs(walkSystem.defaultCyclesPerSecond * currentCadence) * 360f * Mathf.Clamp(phaseSpeedWarp, 0.05f, 0.75f), a: Mathf.Max(0f, phaseOffsetMaxSpeed));
			float num5 = Mathf.Max(0.01f, phaseOffsetSmoothTime);
			gaitLeg.phaseOffsetVelocity = Mathf.MoveTowards(target: Mathf.Clamp(num3 / num5, 0f - num4, num4), maxDelta: num4 / num5 * Time.deltaTime, current: gaitLeg.phaseOffsetVelocity);
			gaitLeg.phaseOffsetVelocity = Mathf.Clamp(gaitLeg.phaseOffsetVelocity, 0f - num4, num4);
			float num6 = gaitLeg.phaseOffsetVelocity * Time.deltaTime;
			if (Mathf.Abs(num6) > Mathf.Abs(num3))
			{
				num6 = num3;
				gaitLeg.phaseOffsetVelocity = 0f;
			}
			gaitLeg.chain.phaseOffset = Mathf.Repeat(gaitLeg.chain.phaseOffset + num6 / 360f, 1f);
			Mathf.DeltaAngle(phaseOffset * 360f, gaitLeg.chain.phaseOffset * 360f);
		}
	}

	private void FootingPhaseOffsetTick()
	{
		float num = Mathf.Abs(walkSystem.defaultCyclesPerSecond * Mathf.Max(0.01f, compactStepCadence)) * 360f;
		float num2 = Mathf.Min(Mathf.Max(0f, phaseOffsetMaxSpeed), num * Mathf.Clamp(phaseSpeedWarp, 0.05f, 0.75f));
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg.chain != null && !AttackLegPoseDriven(gaitLeg))
			{
				gaitLeg.phaseOffsetVelocity = 0f;
				if (walkSystem.walkWeight <= 0.01f)
				{
					gaitLeg.chain.phaseOffset = gaitLeg.walkPhaseOffset;
				}
				else
				{
					gaitLeg.chain.phaseOffset = Mathf.Repeat(Mathf.MoveTowardsAngle(gaitLeg.chain.phaseOffset * 360f, gaitLeg.walkPhaseOffset * 360f, num2 * Time.deltaTime) / 360f, 1f);
				}
				if (gaitLeg != footingStepLeg && gaitLeg != footingStepFinishLeg)
				{
					walkSystem.BlendOutChainRecoveryStep(gaitLeg.chain, Time.deltaTime / Mathf.Max(0.01f, stopRestartBlendTime));
				}
				walkSystem.SetChainRecovery(gaitLeg.chain, 1f, _releaseFootPlant: false);
			}
		}
	}

	private void StopPhaseOffsetTick()
	{
		stopSplineCollapseScale = Mathf.Min(stopSplineCollapseScale, GaitStrideScale());
		float num = Mathf.Max(0.0001f, stopSplineCollapseStartScale);
		float num2 = 1f - Mathf.Clamp01(stopSplineCollapseScale / num);
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg.chain == null || AttackLegPoseDriven(gaitLeg))
			{
				continue;
			}
			gaitLeg.chain.phaseOffset = Mathf.Repeat(gaitLeg.stopPhaseStart, 1f);
			if (gaitLeg != footingStepFinishLeg)
			{
				walkSystem.BlendOutChainRecoveryStep(gaitLeg.chain, Time.deltaTime / Mathf.Max(0.01f, stopRestartBlendTime));
			}
			float num3 = stopTransitionTimer - gaitLeg.stopDelay;
			if (num3 < 0f)
			{
				gaitLeg.stopVerticalApplied = StopLegVerticalStep(gaitLeg.stopVerticalApplied, 0f);
				walkSystem.SetChainStopSplineCollapse(gaitLeg.chain, gaitLeg.stopSplineHorizontalStart, gaitLeg.stopVerticalApplied);
				walkSystem.SetChainRecovery(gaitLeg.chain, 1f, _releaseFootPlant: false);
				continue;
			}
			if (gaitLeg.stopSplineCollapseStartTime < 0f)
			{
				gaitLeg.stopSplineCollapseStartTime = stopTransitionTimer;
			}
			num3 = stopTransitionTimer - gaitLeg.stopSplineCollapseStartTime;
			float num4 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(num3 / Mathf.Max(0.01f, stopSplineHorizontalCollapseTime)));
			float horizontal = Mathf.Max(gaitLeg.stopSplineHorizontalStart, Mathf.Max(gaitLeg.chain.stopSplineHorizontalCollapse, Mathf.Min(num2, num4)));
			walkSystem.SetChainStopSplineCollapse(gaitLeg.chain, horizontal, StopLegVerticalCollapse(gaitLeg, horizontal));
			walkSystem.SetChainRecovery(gaitLeg.chain, 1f, _releaseFootPlant: true);
		}
	}

	private float StopLegVerticalCollapse(GaitLeg _leg, float _horizontal)
	{
		bool flag = StopPhysicalSpeed() > Mathf.Max(0.01f, stopSettleMotionSpeed);
		if ((_leg.stopFootingLatched & flag) && _leg.stopRelatchCount < 2 && walkSystem.ChainStopStandingDrift(_leg.chain) > Mathf.Max(0.01f, walkSystem.groundSnapIdlePoseTolerance))
		{
			_leg.stopFootingLatched = false;
			_leg.stopRelatchBlocked = true;
			_leg.stopForceTimer = 0f;
			_leg.stopRelatchCount++;
		}
		if (_leg.stopRelatchBlocked && walkSystem.ChainStopFootLifted(_leg.chain))
		{
			_leg.stopRelatchBlocked = false;
		}
		if (!_leg.stopFootingLatched && !_leg.stopRelatchBlocked && _horizontal >= 0.999f)
		{
			if (walkSystem.ChainStopFootingGrounded(_leg.chain, stopSettleFootTolerance))
			{
				_leg.stopFootingLatched = true;
				_leg.stopForceTimer = 0f;
			}
			else if (!flag)
			{
				if (_leg.stopForceTimer >= Mathf.Max(0.05f, stopSettleForceTime))
				{
					_leg.stopFootingLatched = true;
				}
				_leg.stopForceTimer += Time.deltaTime;
			}
			else
			{
				_leg.stopForceTimer = 0f;
			}
		}
		_leg.stopVerticalApplied = StopLegVerticalStep(_leg.stopVerticalApplied, _leg.stopFootingLatched ? 1f : 0f);
		return _leg.stopVerticalApplied;
	}

	private float StopLegVerticalStep(float _current, float _target)
	{
		return Mathf.MoveTowards(_current, _target, Time.deltaTime / Mathf.Max(0.01f, stopSplineVerticalCollapseTime));
	}

	private float StopPhysicalSpeed()
	{
		float result = currentSpeed;
		if ((bool)fakeVelocitiesFront)
		{
			Vector3 velocity = fakeVelocitiesFront.velocity;
			velocity.y = 0f;
			result = Mathf.Max(result, velocity.magnitude);
		}
		if ((bool)fakeVelocitiesBack)
		{
			Vector3 velocity2 = fakeVelocitiesBack.velocity;
			velocity2.y = 0f;
			result = Mathf.Max(result, velocity2.magnitude);
		}
		return result;
	}

	private void LegacyStopStepBackTick()
	{
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg.chain == null)
			{
				continue;
			}
			float num = stopTransitionTimer - gaitLeg.stopDelay;
			if (num < 0f)
			{
				gaitLeg.chain.phaseOffset = Mathf.Repeat(gaitLeg.stopPhaseStart, 1f);
				walkSystem.SetChainRecovery(gaitLeg.chain, 1f, _releaseFootPlant: false);
				continue;
			}
			if (!gaitLeg.stopStepStarted)
			{
				gaitLeg.stopStepStarted = true;
				gaitLeg.stopStepStartTime = stopTransitionTimer;
				Vector3 startWorld = (gaitLeg.hoofTransform ? gaitLeg.hoofTransform.position : Vector3.zero);
				walkSystem.PrepareChainRecoveryStep(gaitLeg.chain, startWorld, walkSystem.FootLiftHeight(gaitLeg.chain));
			}
			gaitLeg.chain.phaseOffset = Mathf.Repeat(gaitLeg.stopPhaseStart, 1f);
			num = stopTransitionTimer - gaitLeg.stopStepStartTime;
			float num2 = Mathf.Max(0.01f, stopStepLiftTime);
			float num3 = Mathf.Max(0.01f, stopStepPlantTime);
			float num4;
			if (num < num2)
			{
				num4 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(num / num2)) * 0.5f;
			}
			else
			{
				float num5 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((num - num2) / num3));
				num4 = 0.5f + num5 * 0.5f;
			}
			walkSystem.SetChainRecoveryStep(gaitLeg.chain, num4);
			walkSystem.SetChainRecovery(gaitLeg.chain, 1f - Mathf.SmoothStep(0f, 1f, num4), _releaseFootPlant: true);
		}
	}

	private float SmoothedGaitBlend()
	{
		if (gaitBlend <= 1f)
		{
			return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(gaitBlend));
		}
		return 1f + Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(gaitBlend - 1f));
	}

	private float LerpPhase(float _from, float _to, float _weight)
	{
		return Mathf.Repeat(Mathf.LerpAngle(_from * 360f, _to * 360f, _weight) / 360f, 1f);
	}

	private void GaitImpulseLogic()
	{
		if (jumpLandingLegState == JumpLandingLegState.Released)
		{
			walkSystem.StopWalk();
			if (isMoving)
			{
				walkSystem.ReleaseIdleGrounding();
			}
			else
			{
				walkSystem.GroundIdle();
			}
			return;
		}
		if (GaitBlocked() || !GaitIntentAllowed())
		{
			isMoving = false;
			moveStartTimer = 0f;
		}
		if (stopState != StopState.None)
		{
			StopStateMachine();
			return;
		}
		if (StopCollapseRequested() && (currentCadence > 0f || walkSystem.walkWeight > 0f))
		{
			BeginStopTransition();
			StopStateMachine();
			return;
		}
		if (!isMoving && footingStepFinishLeg == null && walkSystem.NeedsNewFooting())
		{
			BeginFootingRecovery();
			StopStateMachine();
			return;
		}
		float num = 0f;
		if (isMoving)
		{
			num = GaitCadence();
		}
		if (isMoving && currentCadence <= 0.005f && walkSystem.walkWeight <= 0.01f)
		{
			currentCadence = num;
			cadenceVelocity = 0f;
		}
		else
		{
			bool num2 = num > currentCadence;
			float maxSpeed = (num2 ? cadenceAcceleration : cadenceDeceleration);
			float num3 = (num2 ? cadenceAccelerationSmoothTime : cadenceDecelerationSmoothTime);
			currentCadence = Mathf.SmoothDamp(currentCadence, num, ref cadenceVelocity, Mathf.Max(0.01f, num3), maxSpeed, Time.deltaTime);
		}
		if (num <= 0f && currentCadence <= 0.005f && Mathf.Abs(cadenceVelocity) < 0.05f)
		{
			currentCadence = 0f;
			cadenceVelocity = 0f;
			walkSystem.GroundIdle();
			return;
		}
		walkSystem.ReleaseIdleGrounding();
		walkSystem.SetLocomotionMotion(GaitMotionSpeed(), sideStepBlend, motionShapeBlendTime);
		float num4 = ((gaitTravelDirection == GaitTravelDirection.Backward) ? (-1f) : 1f);
		if (num4 < 0f)
		{
			walkSystem.WalkImpulseReverse(currentCadence, GaitSplineScale());
		}
		else
		{
			walkSystem.WalkImpulse(currentCadence, GaitSplineScale());
		}
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			walkSystem.SteerChain(gaitLeg.chain, gaitLeg.directionSmoothed, StepLead(gaitLeg.speed) * num4, SteerYawAllowance(), StepLateralReach());
		}
	}

	private void BeginStopTransition(float _horizontalStart = 0f)
	{
		stopTravelDirection = ((walkSystem.walkSpeedMultiplier < 0f) ? GaitTravelDirection.Backward : GaitTravelDirection.Forward);
		StopStateSet(StopState.Collapse);
		stopTransitionTimer = 0f;
		stopRestartTimer = 0f;
		stopSplineCollapseCadence = Mathf.Max(Mathf.Max(0.01f, compactStepCadence), currentCadence);
		stopSplineCollapseStartScale = Mathf.Max(0.0001f, walkSystem.walkStrideScale);
		stopSplineCollapseScale = stopSplineCollapseStartScale;
		currentCadence = 0f;
		cadenceVelocity = 0f;
		walkSystem.ReleaseIdleGrounding();
		stopOrderedLegs.Clear();
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg.chain != null && !AttackLegPoseDriven(gaitLeg))
			{
				gaitLeg.phaseOffsetVelocity = 0f;
				gaitLeg.stopPhaseStart = gaitLeg.chain.phaseOffset;
				walkSystem.CaptureChainSteering(gaitLeg.chain, out gaitLeg.stopSteerYaw, out gaitLeg.stopSteerLead);
				gaitLeg.stopStepStarted = false;
				gaitLeg.stopStepStartTime = 0f;
				gaitLeg.stopSplineCollapseStartTime = -1f;
				gaitLeg.stopSplineHorizontalStart = Mathf.Clamp01(_horizontalStart);
				gaitLeg.stopVerticalApplied = gaitLeg.chain.stopSplineVerticalCollapse;
				gaitLeg.stopForceTimer = 0f;
				gaitLeg.stopFootingLatched = false;
				gaitLeg.stopRelatchBlocked = false;
				gaitLeg.stopRelatchCount = 0;
				walkSystem.PrepareChainStopSplineCollapse(gaitLeg.chain);
				walkSystem.SetChainStopSplineCollapse(gaitLeg.chain, gaitLeg.stopSplineHorizontalStart, gaitLeg.stopVerticalApplied);
				float num = walkSystem.FootLiftCycle(gaitLeg.chain);
				float num2 = Mathf.Repeat(walkSystem.walkPhase + gaitLeg.stopPhaseStart, 1f);
				float num3 = ((stopTravelDirection == GaitTravelDirection.Backward) ? (-1f) : 1f);
				gaitLeg.stopPeakDistance = Mathf.Repeat((num - num2) * num3, 1f);
				stopOrderedLegs.Add(gaitLeg);
			}
		}
		stopOrderedLegs.Sort(stopLegOrderComparer);
		for (int i = 0; i < stopOrderedLegs.Count; i++)
		{
			stopOrderedLegs[i].stopDelay = (float)i * Mathf.Max(0f, stopStepStagger);
		}
		StopPhaseOffsetTick();
	}

	private static int StopLegOrderCompare(GaitLeg _a, GaitLeg _b)
	{
		int num = _a.stopPeakDistance.CompareTo(_b.stopPeakDistance);
		if (num == 0)
		{
			return string.CompareOrdinal(_a.chainName, _b.chainName);
		}
		return num;
	}

	private void BeginFootingRecovery()
	{
		StopStateSet(StopState.Footing);
		currentCadence = 0f;
		cadenceVelocity = 0f;
		footingStepLeg = null;
		footingStepTimer = 0f;
		footingStepGapTimer = 0f;
		footingStepCount = 0;
		walkSystem.BeginFootingRecovery();
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg.chain != null && !AttackLegPoseDriven(gaitLeg))
			{
				gaitLeg.phaseOffsetVelocity = 0f;
				walkSystem.SetChainRecovery(gaitLeg.chain, 1f, _releaseFootPlant: false);
			}
		}
	}

	private void StopStateMachine()
	{
		switch (stopState)
		{
		case StopState.Footing:
			StopStateFooting();
			break;
		case StopState.Collapse:
			StopStateCollapse();
			break;
		case StopState.Settle:
			StopStateSettle();
			break;
		case StopState.Idle:
			StopStateIdle();
			break;
		}
	}

	private void StopStateFooting()
	{
		HoldStopSteering();
		walkSystem.GroundIdle();
		if (footingStepLeg != null)
		{
			FootingStepTick();
			return;
		}
		if (footingStepGapTimer > 0f)
		{
			footingStepGapTimer -= Time.deltaTime;
			return;
		}
		FootingStepNext();
		if (footingStepLeg == null)
		{
			walkSystem.EndFootingRecovery();
			StopStateSet(StopState.Idle);
		}
	}

	private void FootingStepTick()
	{
		if (footingStepLeg.chain.recoveryStepActive && footingStepLeg.chain.recoveryStepProgress >= 1f)
		{
			walkSystem.CompleteChainFootingStep(footingStepLeg.chain);
			footingStepLeg = null;
			footingStepGapTimer = Mathf.Max(0f, stopStepStagger);
		}
		else
		{
			footingStepTimer += Time.deltaTime;
			float progress = Mathf.Clamp01(footingStepTimer / Mathf.Max(0.05f, footingStepTime));
			walkSystem.SetChainRecoveryStep(footingStepLeg.chain, progress);
		}
	}

	private void FootingStepFinishTick()
	{
		if (footingStepFinishLeg == null)
		{
			return;
		}
		BotSystemSpringPoseAnimatorWalk.WalkChain chain = footingStepFinishLeg.chain;
		if (!walkSystem || chain == null || !chain.recoveryStepActive || (SpecialPoseGaitActive() && !BackKickPoseActive()) || !GaitIntentAllowed())
		{
			FootingStepFinishReset();
			return;
		}
		walkSystem.GameplaySimulationOverride();
		switch (footingStepFinishState)
		{
		case FootingStepFinishState.Step:
			if (chain.recoveryStepProgress >= 1f)
			{
				walkSystem.CompleteChainFootingStep(chain, _keepRecoveryStep: true);
				footingStepFinishState = FootingStepFinishState.Release;
			}
			else
			{
				footingStepFinishTimer += Time.deltaTime;
				walkSystem.SetChainRecoveryStep(chain, Mathf.Clamp01(footingStepFinishTimer / Mathf.Max(0.05f, footingStepTime)));
			}
			break;
		case FootingStepFinishState.Release:
			walkSystem.BlendOutChainRecoveryStep(chain, Time.deltaTime / Mathf.Max(0.01f, stopRestartBlendTime));
			if (!chain.recoveryStepActive)
			{
				FootingStepFinishReset();
			}
			break;
		default:
			FootingStepFinishReset();
			break;
		}
	}

	private void FootingStepFinishReset()
	{
		if ((bool)walkSystem && footingStepFinishLeg != null)
		{
			walkSystem.ClearChainRecoveryStep(footingStepFinishLeg.chain);
		}
		footingStepFinishLeg = null;
		footingStepFinishTimer = 0f;
		footingStepFinishState = FootingStepFinishState.None;
	}

	private void FootingStepNext()
	{
		if (footingStepFinishLeg != null || footingStepCount >= Mathf.Max(4, gaitLegs.Count) * 2)
		{
			return;
		}
		GaitLeg gaitLeg = null;
		float num = 0f;
		foreach (GaitLeg gaitLeg2 in gaitLegs)
		{
			if (gaitLeg2.chain != null && walkSystem.ChainNeedsFootingStep(gaitLeg2.chain))
			{
				float num2 = walkSystem.ChainFootingError(gaitLeg2.chain);
				if (gaitLeg == null || num2 > num)
				{
					gaitLeg = gaitLeg2;
					num = num2;
				}
			}
		}
		if (gaitLeg != null)
		{
			footingStepLeg = gaitLeg;
			footingStepTimer = 0f;
			footingStepCount++;
			walkSystem.BeginChainFootingStep(gaitLeg.chain);
			walkSystem.SetChainRecoveryStep(gaitLeg.chain, 0f);
		}
	}

	private void StopStateCollapse()
	{
		HoldStopSteering();
		walkSystem.ReleaseIdleGrounding();
		if (StopRecoveryComplete())
		{
			StopStateSet(StopState.Settle);
			return;
		}
		float t = Mathf.Clamp01(stopTransitionTimer / StopRecoveryDuration());
		float num = Mathf.Max(0.01f, compactStepCadence) * Mathf.Max(1f, stopSettleCadenceScale);
		float speedMultiplier = Mathf.Lerp(stopSplineCollapseCadence, num, Mathf.SmoothStep(0f, 1f, t));
		if (stopTravelDirection == GaitTravelDirection.Backward)
		{
			walkSystem.WalkImpulseReverse(speedMultiplier, stopSplineCollapseScale);
		}
		else
		{
			walkSystem.WalkImpulse(speedMultiplier, stopSplineCollapseScale);
		}
		stopTransitionTimer += Time.deltaTime;
	}

	private void StopStateSettle()
	{
		HoldStopSteering();
		walkSystem.GroundIdle();
		walkSystem.StopWalk();
		BeginFootingRecovery();
	}

	private void StopStateIdle()
	{
		HoldStopSteering();
		walkSystem.GroundIdle();
		walkSystem.StopWalk();
		if (footingStepFinishLeg == null && !(walkSystem.walkWeight > 0f))
		{
			if (walkSystem.NeedsNewFooting())
			{
				BeginFootingRecovery();
				return;
			}
			stopTransitionTimer = 0f;
			StopStateSet(StopState.None);
		}
	}

	private void StopStateSet(StopState _state)
	{
		if (stopState != _state)
		{
			if (stopState == StopState.Footing)
			{
				footingStepLeg = null;
				footingStepTimer = 0f;
				footingStepGapTimer = 0f;
			}
			stopState = _state;
		}
	}

	private bool StopRecoveryComplete()
	{
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg.chain != null && !AttackLegPoseDriven(gaitLeg) && (gaitLeg.stopSplineCollapseStartTime < 0f || !gaitLeg.chain.stopSplineCollapseActive || gaitLeg.chain.stopSplineHorizontalCollapse < 0.999f || gaitLeg.chain.stopSplineVerticalCollapse < 0.999f))
			{
				return false;
			}
		}
		return true;
	}

	private float StopRecoveryDuration()
	{
		return Mathf.Max(0.01f, Mathf.Max(0.01f, stopSplineHorizontalCollapseTime) + Mathf.Max(0.01f, stopSplineVerticalCollapseTime) + (float)Mathf.Max(0, gaitLegs.Count - 1) * Mathf.Max(0f, stopStepStagger));
	}

	private void HoldStopSteering()
	{
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg.chain != null && !AttackLegPoseDriven(gaitLeg))
			{
				float neutralWeight = (gaitLeg.chain.stopSplineCollapseActive ? Mathf.Clamp01(gaitLeg.chain.stopSplineVerticalCollapse) : 1f);
				walkSystem.HoldChainSteering(gaitLeg.chain, gaitLeg.stopSteerYaw, gaitLeg.stopSteerLead, neutralWeight);
			}
		}
	}

	private void CancelStopTransition()
	{
		if (stopState == StopState.None)
		{
			return;
		}
		if (stopState == StopState.Collapse)
		{
			float t = Mathf.Clamp01(stopTransitionTimer / StopRecoveryDuration());
			float num = Mathf.Max(0.01f, compactStepCadence) * Mathf.Max(1f, stopSettleCadenceScale);
			currentCadence = Mathf.Lerp(stopSplineCollapseCadence, num, Mathf.SmoothStep(0f, 1f, t));
			cadenceVelocity = 0f;
		}
		if (stopState == StopState.Footing && footingStepLeg != null && footingStepLeg.chain != null && footingStepLeg.chain.recoveryStepActive)
		{
			footingStepFinishLeg = footingStepLeg;
			footingStepFinishTimer = footingStepTimer;
			footingStepFinishState = FootingStepFinishState.Step;
		}
		StopStateSet(StopState.None);
		stopTransitionTimer = 0f;
		stopRestartTimer = 0f;
		walkSystem.EndFootingRecovery();
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			gaitLeg.phaseOffsetVelocity = 0f;
			if (gaitLeg.chain != null)
			{
				walkSystem.SetChainRecovery(gaitLeg.chain, gaitLeg.chain.motionWeight, _releaseFootPlant: false);
			}
		}
	}

	private float GaitStrideScale()
	{
		float num = SmoothedGaitBlend();
		float max = ((num <= 1f) ? Mathf.Lerp(1f, trotStrideScale, num) : Mathf.Lerp(trotStrideScale, runStrideScale, num - 1f));
		float num2 = currentSpeed / Mathf.Max(0.1f, GaitStrideLength() * GaitFloorCadence());
		if (!isMoving && num2 <= 0.002f)
		{
			num2 = 0f;
		}
		return Mathf.Clamp(num2, 0f, max);
	}

	private float GaitFloorCadence()
	{
		float num = Mathf.Max(0.01f, compactStepCadence);
		if (brakingTimer <= 0f)
		{
			return num;
		}
		return Mathf.Lerp(num * Mathf.Max(1f, stopSettleCadenceScale), num, Mathf.Clamp01(currentSpeed / Mathf.Max(0.1f, stopCadenceRampSpeed)));
	}

	private float GaitSplineScale()
	{
		float num = GaitStrideScale();
		return Mathf.Lerp(t: Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(SmoothedGaitBlend() - 1f)), a: num, b: Mathf.Min(num, Mathf.Max(0f, gallopSplineStrideScale)));
	}

	private float StepLead(float _speed)
	{
		float t = Mathf.Clamp01(SmoothedGaitBlend() - 1f);
		float num = Mathf.Min(_speed * stepLeadPerSpeed, stepLeadMax) * Mathf.Lerp(1f, Mathf.Clamp01(gallopStepLeadScale), t);
		float num2 = Mathf.Min(_speed * Mathf.Max(0f, sideStepLeadPerSpeed), Mathf.Max(0f, sideStepLeadMax));
		return Mathf.Lerp(num, num2, Mathf.SmoothStep(0f, 1f, sideStepBlend));
	}

	private float StepLateralReach()
	{
		return Mathf.Lerp(walkSystem.maxFootLateralOffset, Mathf.Max(walkSystem.maxFootLateralOffset, sideStepLateralReach), Mathf.SmoothStep(0f, 1f, sideStepBlend));
	}

	private void GaitTravelDirectionTick()
	{
		if (SpecialPoseGaitActive() || !GaitIntentAllowed())
		{
			gaitTravelDirection = GaitTravelDirection.Forward;
			return;
		}
		Vector3 vector = walkSystem.walkSpace.InverseTransformDirection(locomotionVelocity);
		if (vector.sqrMagnitude < moveSpeedThreshold * moveSpeedThreshold)
		{
			return;
		}
		switch (gaitTravelDirection)
		{
		case GaitTravelDirection.Forward:
			if (0f - vector.z > Mathf.Abs(vector.x) * 1.25f + moveSpeedThreshold)
			{
				gaitTravelDirection = GaitTravelDirection.Backward;
			}
			break;
		case GaitTravelDirection.Backward:
			if (vector.z > (0f - Mathf.Abs(vector.x)) * 0.75f)
			{
				gaitTravelDirection = GaitTravelDirection.Forward;
			}
			break;
		}
	}

	private void HoofMotionTick()
	{
		if (!walkSystem)
		{
			return;
		}
		bool flag = (isMoving || stopState != StopState.None) && specialPoseState == SpecialPoseState.Main && !SpecialPoseGaitActive() && !GaitBlocked() && GaitIntentAllowed();
		if (specialPoseState != SpecialPoseState.Main || SpecialPoseGaitActive() || GaitBlocked() || !GaitIntentAllowed())
		{
			walkSystem.OverrideLegContinuity(0f, 0f);
		}
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null && gaitLeg.chain != null)
			{
				walkSystem.OverrideFootCycleRotation(gaitLeg.chain, flag ? 0.1f : 0f);
			}
		}
	}

	private void ManeuverBlendTick()
	{
		Vector3 vector = LocomotionTransform().InverseTransformDirection(locomotionVelocity);
		vector.y = 0f;
		float magnitude = vector.magnitude;
		float target = ((magnitude > 0.05f) ? Mathf.Clamp01(vector.z / magnitude) : maneuverForwardness);
		maneuverForwardness = Mathf.SmoothDamp(maneuverForwardness, target, ref maneuverForwardnessVelocity, Mathf.Max(0.01f, maneuverBlendTime), float.PositiveInfinity, Time.deltaTime);
	}

	private float SteerYawAllowance()
	{
		if (gaitTravelDirection == GaitTravelDirection.Backward)
		{
			return walkSystem.maxStepSteerAngle;
		}
		float num = Mathf.SmoothStep(0f, 1f, maneuverForwardness);
		float t = Mathf.SmoothStep(0f, 1f, sideStepBlend);
		float num2 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(trotBlendStart, trotBlendEnd, currentSpeed));
		float t2 = Mathf.Max(num, Mathf.Max(t, num2));
		return Mathf.Lerp(Mathf.Lerp(Mathf.Max(walkSystem.maxStepSteerAngle, maneuverSteerAngle), walkSystem.maxStepSteerAngle, t2), Mathf.Max(walkSystem.maxStepSteerAngle, Mathf.Clamp(sideStepSteerAngle, 90f, 135f)), t);
	}

	private void StopRequestTick()
	{
		bool num = Mathf.Max(frontSpeed, backSpeed) <= Mathf.Max(moveSpeedThreshold, moveSpeedEnter);
		bool flag = brakingTimer > 0f && currentSpeed <= Mathf.Max(0.1f, stopBeginSpeed);
		if (!num && !flag)
		{
			stopSpeedLowTimer = 0f;
		}
		else
		{
			stopSpeedLowTimer += Time.deltaTime;
		}
	}

	private bool StopCollapseRequested()
	{
		return stopSpeedLowTimer >= Mathf.Max(0f, stopRequestTime);
	}

	private void StopRestartTick()
	{
		if (stopState == StopState.None || GaitBlocked() || !GaitIntentAllowed() || StopCollapseRequested() || Mathf.Max(frontSpeed, backSpeed) <= Mathf.Max(stopRestartSpeed, moveSpeedEnter))
		{
			stopRestartTimer = 0f;
			return;
		}
		stopRestartTimer += Time.deltaTime;
		if (!(stopRestartTimer < Mathf.Max(0f, stopRestartTime)))
		{
			CancelStopTransition();
		}
	}

	private bool GaitBlocked()
	{
		if (!enemy)
		{
			return false;
		}
		if (enemy.HasRigidbody && enemy.Rigidbody.frozen)
		{
			return true;
		}
		if (enemy.IsStunned())
		{
			return true;
		}
		return false;
	}

	private float GaitStrideLength()
	{
		return Mathf.Lerp(Mathf.Max(0.1f, strideLength), Mathf.Max(0.1f, sideStepStrideLength), Mathf.Clamp01(sideStepBlend));
	}

	private float GaitCadenceSpeed()
	{
		float num = Mathf.Max(0f, Mathf.Max(frontSpeed, backSpeed) - currentSpeed);
		float num2 = Mathf.Max(0f, currentSpeedVelocity) * Mathf.Clamp(cadencePredictionTime, 0f, 0.2f);
		return currentSpeed + Mathf.Min(num, num2);
	}

	private float GaitCadence()
	{
		float num = GaitCadenceSpeed() / Mathf.Max(0.1f, GaitStrideLength() * GaitStrideScale());
		float num2 = Mathf.Lerp(1f, GallopPace(), Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(SmoothedGaitBlend() - 1f)));
		return Mathf.Clamp(Mathf.Max(num, GaitFloorCadence()), cadenceMin, Mathf.Max(cadenceMin, cadenceMax * num2));
	}

	private void HoofSwingSetup()
	{
		ParticleSystem particleSystemSwing = hoofSwingParticleSource;
		if (!particleSystemSwing)
		{
			GameObject gameObject = Resources.Load<GameObject>("Items/Item Melee Baseball Bat");
			ItemMelee itemMelee = (gameObject ? gameObject.GetComponent<ItemMelee>() : null);
			if ((bool)itemMelee)
			{
				particleSystemSwing = itemMelee.particleSystemSwing;
			}
		}
		if (!particleSystemSwing)
		{
			return;
		}
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null && (bool)gaitLeg.hoofTransform && !gaitLeg.hoofSwingParticles)
			{
				ParticleSystem particleSystem = UnityEngine.Object.Instantiate(particleSystemSwing, gaitLeg.hoofTransform, worldPositionStays: false);
				particleSystem.name = "Hoof Swing Particles";
				particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
				particleSystem.transform.localPosition = hoofSwingOffset;
				particleSystem.transform.localRotation = Quaternion.identity;
				particleSystem.transform.localScale = Vector3.one;
				particleSystem.gameObject.layer = gaitLeg.hoofTransform.gameObject.layer;
				ParticleSystem.MainModule main = particleSystem.main;
				main.playOnAwake = false;
				main.stopAction = ParticleSystemStopAction.None;
				ParticleSystem.ShapeModule shape = particleSystem.shape;
				shape.scale = hoofSwingSize;
				gaitLeg.hoofSwingParticles = particleSystem;
			}
		}
	}

	private void HoofSwingTick()
	{
		if (!enemySnatcher || enemySnatcher.DeathActive || StunPoseActive() || TeleportVisualActive())
		{
			HoofSwingReset();
			return;
		}
		bool flag = enemySnatcher.currentState == EnemySnatcher.State.FrontPunch;
		bool flag2 = enemySnatcher.currentState == EnemySnatcher.State.BackKick;
		int num = 0;
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg == null)
			{
				continue;
			}
			if (gaitLeg.frontLeg ? flag : flag2)
			{
				gaitLeg.hoofSwingTimer = 0.1f;
			}
			else
			{
				gaitLeg.hoofSwingTimer = Mathf.Max(0f, gaitLeg.hoofSwingTimer - Time.deltaTime);
			}
			if ((bool)gaitLeg.hoofSwingParticles)
			{
				if (gaitLeg.hoofSwingTimer > 0f)
				{
					if (!gaitLeg.hoofSwingParticles.isPlaying)
					{
						gaitLeg.hoofSwingParticles.Play();
					}
				}
				else if (gaitLeg.hoofSwingParticles.isEmitting)
				{
					gaitLeg.hoofSwingParticles.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
				}
			}
			if (gaitLeg.frontLeg && gaitLeg.chain != null && gaitLeg.chain.bones != null)
			{
				FrontPunchFlailSoundTick(gaitLeg, num);
				num++;
			}
		}
	}

	private void FrontPunchFlailSoundTick(GaitLeg _leg, int _frontIndex)
	{
		if (enemySnatcher.currentState != EnemySnatcher.State.FrontPunch)
		{
			_leg.previousFlailCycle = -1;
			return;
		}
		int num = Mathf.FloorToInt((FrontPunchFlailPhase(_frontIndex) + MathF.PI / 2f) / (MathF.PI * 2f));
		int previousFlailCycle = _leg.previousFlailCycle;
		_leg.previousFlailCycle = num;
		if (previousFlailCycle >= 0 && num > previousFlailCycle && (bool)_leg.hoofTransform)
		{
			soundFrontPunchFlail.Play(_leg.hoofTransform, 1.25f);
		}
	}

	private void HoofSwingReset()
	{
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null)
			{
				gaitLeg.hoofSwingTimer = 0f;
				gaitLeg.previousFlailCycle = -1;
				if ((bool)gaitLeg.hoofSwingParticles)
				{
					gaitLeg.hoofSwingParticles.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
				}
			}
		}
	}

	private void HoofbeatLogic()
	{
		if (!walkSystem || !walkSystem.CullingSimulationActive)
		{
			return;
		}
		bool flag = specialPoseState == SpecialPoseState.StunRecover || specialPoseState == SpecialPoseState.JumpLand;
		bool flag2 = ((bool)enemy && enemy.IsStunned()) || (specialPoseState == SpecialPoseState.StunRecover && stunRecoveryState != StunRecoveryState.Walk && stunRecoveryState != StunRecoveryState.Settle);
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg.landingImpulseTimer > 0f)
			{
				gaitLeg.landingImpulseTimer = Mathf.Max(0f, gaitLeg.landingImpulseTimer - Time.deltaTime);
			}
			if (gaitLeg.hoofstepCooldownTimer > 0f)
			{
				gaitLeg.hoofstepCooldownTimer = Mathf.Max(0f, gaitLeg.hoofstepCooldownTimer - Time.deltaTime);
			}
			if (gaitLeg.chain != null)
			{
				bool flag3 = gaitLeg.chain.footEndpointState == BotSystemSpringPoseAnimatorWalk.FootEndpointState.Grounded;
				bool num = flag3 && !gaitLeg.previousEndpointGrounded;
				bool flag4 = HoofGroundContact(gaitLeg);
				bool flag5 = flag4 && !gaitLeg.previousGroundContact;
				gaitLeg.previousEndpointGrounded = flag3;
				gaitLeg.previousGroundContact = flag4;
				if (num)
				{
					GroundingSyncQueue(gaitLeg);
				}
				if (num && !flag)
				{
					HoofLandingBodyImpulse(gaitLeg);
				}
				if (flag5 && !flag2)
				{
					HoofbeatImpulse(gaitLeg);
				}
			}
		}
		if (walkSystem.walkWeight < 0.5f)
		{
			foreach (GaitLeg gaitLeg2 in gaitLegs)
			{
				gaitLeg2.previousPlantActive = gaitLeg2.chain != null && gaitLeg2.chain.footPlantActive;
			}
			return;
		}
		foreach (GaitLeg gaitLeg3 in gaitLegs)
		{
			if (gaitLeg3.chain == null)
			{
				continue;
			}
			bool num2 = gaitLeg3.chain.footPlantActive && !gaitLeg3.previousPlantActive;
			gaitLeg3.previousPlantActive = gaitLeg3.chain.footPlantActive;
			if (num2)
			{
				GroundingSyncQueue(gaitLeg3);
				if (!flag)
				{
					HoofLandingBodyImpulse(gaitLeg3);
				}
			}
		}
	}

	private bool HoofGroundContact(GaitLeg _leg)
	{
		if (!walkSystem || !walkSystem.CullingSimulationActive || _leg == null || _leg.chain == null)
		{
			return false;
		}
		BotSystemSpringPoseAnimatorWalk.WalkChain chain = _leg.chain;
		if ((chain.recoveryStepActive && chain.recoveryStepProgress < 1f) || chain.footPlantStepTimer > 0f)
		{
			return false;
		}
		if (walkSystem.ChainGroundingSupported(chain) || walkSystem.ChainFootContactSupported(chain, _leg.previousGroundContact))
		{
			return true;
		}
		float num = Mathf.Max(0.005f, walkSystem.footGroundLockDistance);
		if (chain.stopSplineCollapseActive && chain.groundSupportValid && walkSystem.ChainStopFootingGrounded(chain, num))
		{
			return true;
		}
		if (!chain.idleGroundCaptured || !walkSystem.ChainGroundingTargetSupported(chain))
		{
			return false;
		}
		Transform transform = _leg.hoofTransform;
		if (!transform && chain.bones != null && chain.bones.Count > 0)
		{
			transform = chain.bones[chain.bones.Count - 1];
		}
		if ((bool)transform)
		{
			return (transform.position - chain.idleGroundPosition).sqrMagnitude <= num * num;
		}
		return false;
	}

	private void HoofLandingBodyImpulse(GaitLeg _leg)
	{
		if (_leg.landingImpulseTimer > 0f || !SemiFunc.IsMasterClientOrSingleplayer() || !enemy || !enemy.HasRigidbody || !enemy.Rigidbody || !walkSystem || walkSystem.chains == null || _leg.chain == null)
		{
			return;
		}
		if (!snatcherSuspension)
		{
			snatcherSuspension = enemy.Rigidbody.GetComponent<EnemySnatcherSuspension>();
		}
		if ((bool)snatcherSuspension)
		{
			int num = walkSystem.chains.IndexOf(_leg.chain);
			if (num >= 0)
			{
				float t = Mathf.Clamp01(SmoothedGaitBlend() * 0.5f) * (1f - MotionGaitWeight(MotionGaitKind.Side));
				float velocity = Mathf.Lerp(hoofLandingBodyNudgeMin, hoofLandingBodyNudgeMax, t);
				snatcherSuspension.HoofLandingImpulse(num, velocity);
				_leg.landingImpulseTimer = Mathf.Max(0.01f, hoofLandingBodyNudgeCooldown);
			}
		}
	}

	private void HoofbeatImpulse(GaitLeg _leg)
	{
		if (_leg.hoofstepCooldownTimer > 0f)
		{
			return;
		}
		_leg.hoofstepCooldownTimer = 0.08f;
		TailHoofImpulse();
		Vector3 position = HoofstepSoundPosition(_leg);
		HoofstepSoundPlay(soundHoofstep, position);
		if (!SpecialPoseGaitActive() && SmoothedGaitBlend() > 1.5f)
		{
			HoofstepSoundPlay(soundHoofstepRun, position);
			float num = 1f - MotionGaitWeight(MotionGaitKind.Side);
			if (num > 0.0001f)
			{
				poseAnimator.SetRandomForceOnAllBones(runHoofbeatForceMin * num, runHoofbeatForceMax * num);
			}
		}
	}

	private Vector3 HoofstepSoundPosition(GaitLeg _leg)
	{
		Vector3 vector = (((bool)enemySnatcher && enemySnatcher.CeilingAttached) ? Vector3.down : Vector3.up);
		Vector3 vector2 = (_leg.hoofTransform ? _leg.hoofTransform.position : base.transform.position);
		BotSystemSpringPoseAnimatorWalk.WalkChain chain = _leg.chain;
		if (chain != null)
		{
			if (chain.footPlantActive)
			{
				vector2 = chain.footPlantPosition;
			}
			else if (chain.idleGroundCaptured)
			{
				vector2 = chain.idleGroundPosition;
			}
			if (chain.groundSupportValid && Vector3.Dot(chain.groundSupportWorldNormal, vector) > 0.5f)
			{
				vector2 = chain.groundSupportWorldPoint;
				vector = chain.groundSupportWorldNormal.normalized;
			}
			else if (Vector3.Dot(chain.groundNormalSmoothed, vector) > 0.5f)
			{
				vector = chain.groundNormalSmoothed.normalized;
			}
		}
		return vector2 + vector * Mathf.Max(0.15f, hoofstepSurfaceClearance);
	}

	private void HoofstepSoundPlay(Sound _sound, Vector3 _position)
	{
		if (_sound != null)
		{
			if ((bool)enemySnatcher)
			{
				enemySnatcher.SoundPlay(_sound, _position);
				return;
			}
			EnemySnatcher.AudioSourcePosition(_sound.Source, _position);
			EnemySnatcher.AudioSourcePosition(_sound.Play(_position), _position);
		}
	}

	private void GroundingSyncRequestFresh()
	{
		if (syncGroundedLimbPose && SemiFunc.IsMultiplayer() && !SemiFunc.IsMasterClient() && !(groundingSyncWakeRequestTimer > 0f) && (bool)enemySnatcher)
		{
			groundingSyncWakeRequestTimer = Mathf.Max(0.1f, groundingSyncWakeRequestCooldown);
			enemySnatcher.GroundingPoseSyncRequest();
		}
	}

	private void GroundingCullingTick()
	{
		if (!poseAnimator)
		{
			poseCullingActivePrevious = true;
			groundingCameraRevision = -1;
			return;
		}
		if (syncGroundedLimbPose && SemiFunc.IsMultiplayer() && SemiFunc.IsMasterClient() && (SemiFunc.PlayerCameraRevisionChanged(ref groundingCameraRevision) || SemiFunc.PerSecond(10f, this)) && SemiFunc.InPlayerCameraAny(base.transform.position))
		{
			poseAnimator.CullingOverride(Mathf.Max(0.1f, groundingSyncCullingKeepAliveTime));
		}
		bool cullingSimulationActive = poseAnimator.CullingSimulationActive;
		if (cullingSimulationActive && !poseCullingActivePrevious)
		{
			GroundingSyncRequestFresh();
		}
		poseCullingActivePrevious = cullingSimulationActive;
	}

	private float GroundingClosestPlayerDistance()
	{
		return SemiFunc.NetworkThrottleClosestDistance(base.transform.position);
	}

	internal byte[] GroundingPoseSyncSnapshot()
	{
		if (!syncGroundedLimbPose || !walkSystem || walkSystem.chains == null)
		{
			return null;
		}
		if (!walkSystem.CullingSimulationActive)
		{
			return null;
		}
		int num = 0;
		for (int i = 0; i < walkSystem.chains.Count && i < 31; i++)
		{
			BotSystemSpringPoseAnimatorWalk.WalkChain walkChain = walkSystem.chains[i];
			if (walkChain != null && walkChain.footEndpointState == BotSystemSpringPoseAnimatorWalk.FootEndpointState.Grounded)
			{
				num |= 1 << i;
			}
		}
		if (num == 0)
		{
			return null;
		}
		groundingSyncSequence++;
		return BuildGroundingSyncSnapshot(num, groundingSyncSequence);
	}

	internal void GroundingPoseSyncWake()
	{
		if ((bool)poseAnimator)
		{
			poseAnimator.CullingOverride(Mathf.Max(0.1f, groundingSyncCullingKeepAliveTime));
		}
	}

	private void GroundingSyncQueue(GaitLeg _leg)
	{
		if (!syncGroundedLimbPose || !SemiFunc.IsMultiplayer() || !SemiFunc.IsMasterClient() || !walkSystem || !enemySnatcher || _leg == null || _leg.chain == null || _leg.chain.footEndpointState != BotSystemSpringPoseAnimatorWalk.FootEndpointState.Grounded)
		{
			return;
		}
		int num = walkSystem.chains.IndexOf(_leg.chain);
		if (num >= 0 && num < 31)
		{
			if (groundingSyncPendingMask == 0)
			{
				groundingSyncCoalesceTimer = Mathf.Max(0f, groundingSyncCoalesceTime);
			}
			groundingSyncPendingMask |= 1 << num;
		}
	}

	private void GroundingSyncTick()
	{
		if (groundingSyncCooldownTimer > 0f)
		{
			groundingSyncCooldownTimer = Mathf.Max(0f, groundingSyncCooldownTimer - Time.deltaTime);
		}
		if (groundingSyncCoalesceTimer > 0f)
		{
			groundingSyncCoalesceTimer = Mathf.Max(0f, groundingSyncCoalesceTimer - Time.deltaTime);
		}
		GroundingSyncDeferredTick();
		if (SpecialPoseGroundingReleased())
		{
			groundingSyncPendingMask = 0;
			groundingSyncCoalesceTimer = 0f;
		}
		else if (!syncGroundedLimbPose)
		{
			groundingSyncPendingMask = 0;
		}
		else
		{
			if (groundingSyncPendingMask == 0 || groundingSyncCoalesceTimer > 0f || groundingSyncCooldownTimer > 0f)
			{
				return;
			}
			if (!SemiFunc.IsMultiplayer() || !SemiFunc.IsMasterClient() || !enemySnatcher)
			{
				groundingSyncPendingMask = 0;
			}
			else
			{
				if (PhotonNetwork.CurrentRoom == null || PhotonNetwork.CurrentRoom.PlayerCount <= 1)
				{
					return;
				}
				if (!walkSystem || walkSystem.chains == null)
				{
					groundingSyncPendingMask = 0;
				}
				else
				{
					if (GroundingSyncPoseHoldActive())
					{
						return;
					}
					int num = 0;
					for (int i = 0; i < walkSystem.chains.Count && i < 31; i++)
					{
						if ((groundingSyncPendingMask & (1 << i)) != 0)
						{
							BotSystemSpringPoseAnimatorWalk.WalkChain walkChain = walkSystem.chains[i];
							if (walkChain != null && !(walkChain.poseOverrideTimer > 0f) && !(walkChain.poseOverrideWeight > 0.0005f))
							{
								num |= 1 << i;
							}
						}
					}
					if (specialPoseState == SpecialPoseState.JumpLand && JumpLandingPoseReleased())
					{
						for (int j = 0; j < walkSystem.chains.Count && j < 31; j++)
						{
							BotSystemSpringPoseAnimatorWalk.WalkChain walkChain2 = walkSystem.chains[j];
							if (walkChain2 != null && walkChain2.footEndpointState == BotSystemSpringPoseAnimatorWalk.FootEndpointState.Grounded && !(walkChain2.poseOverrideTimer > 0f) && !(walkChain2.poseOverrideWeight > 0.0005f))
							{
								num |= 1 << j;
							}
						}
					}
					if (num == 0)
					{
						return;
					}
					groundingSyncSequence++;
					byte[] array = BuildGroundingSyncSnapshot(num, groundingSyncSequence);
					groundingSyncPendingMask &= ~num;
					if (array != null && array.Length != 0)
					{
						float num2 = groundingSyncMinimumInterval;
						if (SemiFunc.NetworkThrottleDivisor(base.transform.position) != 1)
						{
							num2 = Mathf.Max(num2, (GroundingClosestPlayerDistance() > 100f) ? 0.25f : 0.1f);
						}
						groundingSyncCooldownTimer = Mathf.Max(0.01f, num2);
						enemySnatcher.GroundingPoseSyncSend(array);
					}
				}
			}
		}
	}

	private byte[] BuildGroundingSyncSnapshot(int _chainMask, ushort _sequence)
	{
		if (!walkSystem || walkSystem.chains == null || walkSystem.walkSpace == null)
		{
			return null;
		}
		int num = 0;
		int num2 = 8;
		for (int i = 0; i < walkSystem.chains.Count && i < 31; i++)
		{
			if ((_chainMask & (1 << i)) != 0)
			{
				BotSystemSpringPoseAnimatorWalk.WalkChain walkChain = walkSystem.chains[i];
				if (walkChain != null && walkChain.bones != null && walkChain.bones.Count >= 2 && walkChain.footEndpointState == BotSystemSpringPoseAnimatorWalk.FootEndpointState.Grounded)
				{
					int num3 = Mathf.Min(255, walkChain.bones.Count);
					num2 += 25 + num3 * 6;
					num++;
				}
			}
		}
		if (num == 0)
		{
			return null;
		}
		byte[] array = new byte[num2];
		int _offset = 0;
		array[_offset++] = 3;
		GroundingSyncWriteUShort(array, ref _offset, _sequence);
		GroundingSyncWriteUShort(array, ref _offset, Mathf.RoundToInt(Mathf.Repeat(walkSystem.walkPhase, 1f) * 65535f));
		float num4 = walkSystem.walkPhaseDelta / Mathf.Max(0.0001f, Time.deltaTime);
		GroundingSyncWriteShort(array, ref _offset, Mathf.RoundToInt(Mathf.Clamp(num4 / 8f, -1f, 1f) * 32767f));
		array[_offset++] = (byte)num;
		for (int j = 0; j < walkSystem.chains.Count && j < 31; j++)
		{
			if ((_chainMask & (1 << j)) == 0)
			{
				continue;
			}
			BotSystemSpringPoseAnimatorWalk.WalkChain walkChain2 = walkSystem.chains[j];
			if (walkChain2 != null && walkChain2.bones != null && walkChain2.bones.Count >= 2 && walkChain2.footEndpointState == BotSystemSpringPoseAnimatorWalk.FootEndpointState.Grounded)
			{
				int num5 = Mathf.Min(255, walkChain2.bones.Count);
				array[_offset++] = (byte)j;
				array[_offset++] = (byte)num5;
				bool footPlantActive = walkChain2.footPlantActive;
				array[_offset++] = (byte)(footPlantActive ? 1u : 0u);
				Vector3 vector = (footPlantActive ? walkChain2.footPlantPosition : walkChain2.idleGroundPosition);
				Transform transform = (footPlantActive ? walkChain2.footPlantSupportTransform : walkChain2.idleGroundSupportTransform);
				PhotonView photonView = (transform ? transform.GetComponentInParent<PhotonView>() : null);
				int num6 = (((bool)photonView && photonView.ViewID > 0) ? photonView.ViewID : 0);
				Transform transform2 = ((num6 > 0) ? photonView.transform : null);
				Vector3 position = (transform2 ? transform2.InverseTransformPoint(vector) : vector);
				Vector3 vector2 = ((walkChain2.groundNormalSmoothed.sqrMagnitude > 0.5f) ? walkChain2.groundNormalSmoothed.normalized : Vector3.up);
				if ((bool)transform2)
				{
					vector2 = transform2.InverseTransformDirection(vector2).normalized;
				}
				GroundingSyncWriteInt(array, ref _offset, num6);
				GroundingSyncWritePosition(array, ref _offset, position);
				GroundingSyncWriteNormal(array, ref _offset, vector2);
				for (int k = 0; k < num5; k++)
				{
					Transform transform3 = walkChain2.bones[k];
					GroundingSyncWriteRotation(array, ref _offset, transform3 ? transform3.localRotation : Quaternion.identity);
				}
			}
		}
		return array;
	}

	private void GroundingSyncDeferredSet(byte[] _data, float _age, int _senderActor)
	{
		groundingSyncDeferredData = (byte[])_data.Clone();
		groundingSyncDeferredAge = Mathf.Max(0f, _age);
		groundingSyncDeferredTimer = 0f;
		groundingSyncDeferredSenderActor = _senderActor;
	}

	private void GroundingSyncDeferredTick()
	{
		if (groundingSyncDeferredData == null)
		{
			return;
		}
		groundingSyncDeferredTimer += Time.deltaTime;
		float num = groundingSyncDeferredAge + groundingSyncDeferredTimer;
		if (!GroundingSyncPoseHoldActive())
		{
			if (SpecialPoseGroundingReleased())
			{
				GroundingSyncDeferredReset();
			}
			else if (num >= Mathf.Max(0.01f, walkSystem.networkGroundingHoldTime))
			{
				GroundingSyncDeferredReset();
				GroundingSyncRequestFresh();
			}
			else if ((specialPoseState == SpecialPoseState.Main || specialPoseState == SpecialPoseState.JumpLand) && (!poseAnimator || poseAnimator.CullingSimulationActive))
			{
				byte[] data = groundingSyncDeferredData;
				int senderActor = groundingSyncDeferredSenderActor;
				GroundingSyncDeferredReset();
				ApplyGroundingPoseSync(data, num, senderActor, walkSystem.networkGroundingHoldTime);
			}
		}
	}

	private void GroundingSyncDeferredReset()
	{
		groundingSyncDeferredData = null;
		groundingSyncDeferredAge = 0f;
		groundingSyncDeferredTimer = 0f;
		groundingSyncDeferredSenderActor = -1;
	}

	private bool GroundingSyncPoseHoldActive()
	{
		if (CeilingLandingLegActive())
		{
			return true;
		}
		if ((bool)enemySnatcher && enemySnatcher.BackKickActive)
		{
			return true;
		}
		if (jumpLandingLegState == JumpLandingLegState.Released && jumpLandingLegTimer < Mathf.Max(0.25f, jumpLandingGroundingTimeout))
		{
			return true;
		}
		if (jumpLandingLegState == JumpLandingLegState.Settled)
		{
			return true;
		}
		if (((bool)enemySnatcher && enemySnatcher.RearingGaitActive) || specialPoseState == SpecialPoseState.Rearing || specialPoseState == SpecialPoseState.RearingSettle)
		{
			return true;
		}
		if (((bool)enemySnatcher && enemySnatcher.currentState == EnemySnatcher.State.Jump) || specialPoseState == SpecialPoseState.Jump)
		{
			return true;
		}
		if (specialPoseState == SpecialPoseState.JumpLand)
		{
			return !JumpLandingPoseReleased();
		}
		return false;
	}

	internal void ApplyGroundingPoseSync(byte[] _data, float _age, int _senderActor, float _groundingHoldOverride = -1f)
	{
		if (!syncGroundedLimbPose || !walkSystem || _data == null || _data.Length < 8)
		{
			return;
		}
		if (GroundingSyncPoseHoldActive())
		{
			GroundingSyncDeferredSet(_data, _age, _senderActor);
		}
		else
		{
			if (SpecialPoseGroundingReleased() || ((bool)poseAnimator && !poseAnimator.CullingSimulationActive))
			{
				return;
			}
			int _offset = 0;
			if (_data[_offset++] != 3)
			{
				return;
			}
			ushort num = GroundingSyncReadUShort(_data, ref _offset);
			if (groundingSyncSenderActor != _senderActor)
			{
				groundingSyncSenderActor = _senderActor;
				groundingSyncReceivedSequence = -1;
			}
			if (groundingSyncReceivedSequence >= 0)
			{
				ushort num2 = (ushort)(num - (ushort)groundingSyncReceivedSequence);
				if (num2 == 0 || num2 >= 32768)
				{
					return;
				}
			}
			groundingSyncReceivedSequence = num;
			if (_age > 0.6f)
			{
				return;
			}
			float phase = (float)(int)GroundingSyncReadUShort(_data, ref _offset) / 65535f;
			float phaseSpeed = (float)GroundingSyncReadShort(_data, ref _offset) / 32767f * 8f;
			byte b2 = _data[_offset++];
			walkSystem.ApplyNetworkPhaseSnapshot(phase, phaseSpeed, Mathf.Max(0f, _age));
			for (int i = 0; i < b2 && _offset + 25 <= _data.Length; i++)
			{
				byte chainIndex = _data[_offset++];
				byte b3 = _data[_offset++];
				bool plantGrounding = (_data[_offset++] & 1) != 0;
				int num3 = GroundingSyncReadInt(_data, ref _offset);
				Vector3 vector = GroundingSyncReadPosition(_data, ref _offset);
				Vector3 vector2 = GroundingSyncReadNormal(_data, ref _offset);
				if (_offset + b3 * 6 > _data.Length)
				{
					break;
				}
				if (groundingSyncRotationBuffer == null || groundingSyncRotationBuffer.Length < b3)
				{
					groundingSyncRotationBuffer = new Quaternion[Mathf.NextPowerOfTwo(Mathf.Max(1, b3))];
				}
				for (int j = 0; j < b3; j++)
				{
					groundingSyncRotationBuffer[j] = GroundingSyncReadRotation(_data, ref _offset);
				}
				Transform transform = null;
				if (num3 > 0)
				{
					PhotonView photonView = PhotonView.Find(num3);
					if (!photonView)
					{
						continue;
					}
					transform = photonView.transform;
				}
				Vector3 targetWorld = (transform ? transform.TransformPoint(vector) : vector);
				Vector3 normalWorld = (transform ? transform.TransformDirection(vector2).normalized : vector2);
				if (!enemySnatcher || !(enemySnatcher.CeilingAttached ? (normalWorld.y > -0.98f) : (normalWorld.y < -0.5f)))
				{
					walkSystem.ApplyNetworkGroundingSnapshot(chainIndex, targetWorld, normalWorld, transform, plantGrounding, groundingSyncRotationBuffer, b3, (_groundingHoldOverride >= 0f) ? Mathf.Max(0.01f, _groundingHoldOverride) : Mathf.Max(0f, walkSystem.networkGroundingHoldTime - _age));
				}
			}
		}
	}

	private bool SpecialPoseGroundingReleased()
	{
		if ((bool)enemySnatcher)
		{
			if (StunPoseActive() || enemySnatcher.currentState == EnemySnatcher.State.Jump)
			{
				return true;
			}
			if (enemySnatcher.currentState == EnemySnatcher.State.StunEnd && (specialPoseState != SpecialPoseState.StunRecover || specialPoseGroundingReleaseTimer > 0f))
			{
				return true;
			}
		}
		if (specialPoseState != SpecialPoseState.Stun && specialPoseState != SpecialPoseState.Jump)
		{
			if (specialPoseState == SpecialPoseState.StunRecover)
			{
				return specialPoseGroundingReleaseTimer > 0f;
			}
			return false;
		}
		return true;
	}

	private void GroundingSyncReset()
	{
		groundingSyncPendingMask = 0;
		GroundingSyncDeferredReset();
		groundingSyncCoalesceTimer = 0f;
		groundingSyncCooldownTimer = 0f;
		foreach (GaitLeg gaitLeg in gaitLegs)
		{
			if (gaitLeg != null)
			{
				gaitLeg.previousPlantActive = false;
				gaitLeg.previousEndpointGrounded = false;
				gaitLeg.previousGroundContact = false;
				gaitLeg.landingImpulseTimer = 0f;
				gaitLeg.hoofstepCooldownTimer = 0f;
			}
		}
	}

	private static void GroundingSyncWriteUShort(byte[] _data, ref int _offset, int _value)
	{
		ushort num = (ushort)Mathf.Clamp(_value, 0, 65535);
		_data[_offset++] = (byte)num;
		_data[_offset++] = (byte)(num >> 8);
	}

	private static ushort GroundingSyncReadUShort(byte[] _data, ref int _offset)
	{
		ushort result = (ushort)(_data[_offset] | (_data[_offset + 1] << 8));
		_offset += 2;
		return result;
	}

	private static void GroundingSyncWriteShort(byte[] _data, ref int _offset, int _value)
	{
		ushort num = (ushort)(short)Mathf.Clamp(_value, -32768, 32767);
		_data[_offset++] = (byte)num;
		_data[_offset++] = (byte)(num >> 8);
	}

	private static short GroundingSyncReadShort(byte[] _data, ref int _offset)
	{
		short result = (short)(_data[_offset] | (_data[_offset + 1] << 8));
		_offset += 2;
		return result;
	}

	private static void GroundingSyncWriteInt(byte[] _data, ref int _offset, int _value)
	{
		_data[_offset++] = (byte)_value;
		_data[_offset++] = (byte)(_value >> 8);
		_data[_offset++] = (byte)(_value >> 16);
		_data[_offset++] = (byte)(_value >> 24);
	}

	private static int GroundingSyncReadInt(byte[] _data, ref int _offset)
	{
		int result = _data[_offset] | (_data[_offset + 1] << 8) | (_data[_offset + 2] << 16) | (_data[_offset + 3] << 24);
		_offset += 4;
		return result;
	}

	private static void GroundingSyncWritePosition(byte[] _data, ref int _offset, Vector3 _position)
	{
		GroundingSyncWriteInt(_data, ref _offset, Mathf.RoundToInt(_position.x * 1000f));
		GroundingSyncWriteInt(_data, ref _offset, Mathf.RoundToInt(_position.y * 1000f));
		GroundingSyncWriteInt(_data, ref _offset, Mathf.RoundToInt(_position.z * 1000f));
	}

	private static Vector3 GroundingSyncReadPosition(byte[] _data, ref int _offset)
	{
		return new Vector3((float)GroundingSyncReadInt(_data, ref _offset) / 1000f, (float)GroundingSyncReadInt(_data, ref _offset) / 1000f, (float)GroundingSyncReadInt(_data, ref _offset) / 1000f);
	}

	private static void GroundingSyncWriteNormal(byte[] _data, ref int _offset, Vector3 _normal)
	{
		GroundingSyncWriteShort(_data, ref _offset, Mathf.RoundToInt(Mathf.Clamp(_normal.x, -1f, 1f) * 32767f));
		GroundingSyncWriteShort(_data, ref _offset, Mathf.RoundToInt(Mathf.Clamp(_normal.y, -1f, 1f) * 32767f));
		GroundingSyncWriteShort(_data, ref _offset, Mathf.RoundToInt(Mathf.Clamp(_normal.z, -1f, 1f) * 32767f));
	}

	private static Vector3 GroundingSyncReadNormal(byte[] _data, ref int _offset)
	{
		Vector3 vector = new Vector3((float)GroundingSyncReadShort(_data, ref _offset) / 32767f, (float)GroundingSyncReadShort(_data, ref _offset) / 32767f, (float)GroundingSyncReadShort(_data, ref _offset) / 32767f);
		if (!(vector.sqrMagnitude > 0.5f))
		{
			return Vector3.up;
		}
		return vector.normalized;
	}

	private static void GroundingSyncWriteRotation(byte[] _data, ref int _offset, Quaternion _rotation)
	{
		_rotation.Normalize();
		if (_rotation.w < 0f)
		{
			_rotation = new Quaternion(0f - _rotation.x, 0f - _rotation.y, 0f - _rotation.z, 0f - _rotation.w);
		}
		GroundingSyncWriteShort(_data, ref _offset, Mathf.RoundToInt(Mathf.Clamp(_rotation.x, -1f, 1f) * 32767f));
		GroundingSyncWriteShort(_data, ref _offset, Mathf.RoundToInt(Mathf.Clamp(_rotation.y, -1f, 1f) * 32767f));
		GroundingSyncWriteShort(_data, ref _offset, Mathf.RoundToInt(Mathf.Clamp(_rotation.z, -1f, 1f) * 32767f));
	}

	private static Quaternion GroundingSyncReadRotation(byte[] _data, ref int _offset)
	{
		float num = (float)GroundingSyncReadShort(_data, ref _offset) / 32767f;
		float num2 = (float)GroundingSyncReadShort(_data, ref _offset) / 32767f;
		float num3 = (float)GroundingSyncReadShort(_data, ref _offset) / 32767f;
		float w = Mathf.Sqrt(Mathf.Max(0f, 1f - num * num - num2 * num2 - num3 * num3));
		Quaternion result = new Quaternion(num, num2, num3, w);
		result.Normalize();
		return result;
	}

	private float GallopStyleAmount()
	{
		if (!enemySnatcher || enemySnatcher.CeilingPhysicsActive || SpecialPoseGaitActive() || GaitBlocked())
		{
			return 0f;
		}
		switch (enemySnatcher.currentState)
		{
		case EnemySnatcher.State.Roam:
		case EnemySnatcher.State.Chase:
		case EnemySnatcher.State.SnatchPlayerToPoint:
		case EnemySnatcher.State.Leave:
		case EnemySnatcher.State.Search:
		case EnemySnatcher.State.RiderPanic:
		case EnemySnatcher.State.Investigate:
		case EnemySnatcher.State.Frustrated:
			return Mathf.Clamp01(gallopStyleBlend) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(GaitBlendTarget() - 1f));
		default:
			return 0f;
		}
	}

	private void GaitContinuityTick()
	{
		if ((bool)walkSystem)
		{
			bool flag = (isMoving || stopState != StopState.None || walkSystem.LegContinuityActive) && specialPoseState == SpecialPoseState.Main && GaitIntentAllowed() && !SpecialPoseGaitActive() && !GaitBlocked();
			walkSystem.OverrideLegContinuity(flag ? 1f : 0f);
			if (GallopStyleAmount() * GallopMovementWeight() > 0.5f)
			{
				walkSystem.OverrideGaitGrounding();
			}
		}
	}

	private void GallopPoseTick()
	{
		if ((bool)walkSystem)
		{
			float t = GallopStyleAmount() * GallopMotionWeight() * GaitWaveformActivity();
			walkSystem.OverrideSwingLift(Mathf.Lerp(1f, Mathf.Max(1f, gallopSwingLiftScale), t));
		}
	}

	private float GaitWaveformActivity()
	{
		if (!walkSystem || walkSystem.walkWeight <= 0f || GaitBlocked() || !GaitIntentAllowed())
		{
			return 0f;
		}
		float result = (isMoving ? 1f : 0f);
		if (stopState != StopState.None)
		{
			float t = Mathf.Clamp01(stopTransitionTimer / StopRecoveryDuration());
			result = 1f - Mathf.SmoothStep(0f, 1f, t);
		}
		return result;
	}

	internal float RigidbodyGallopStyleWeight()
	{
		return GallopStyleAmount() * GallopMotionWeight() * Mathf.Clamp01(walkSystem.walkWeight) * GaitWaveformActivity();
	}

	internal float RigidbodyBobTarget()
	{
		float num = GaitWaveformActivity();
		if (num <= 0f)
		{
			return 0f;
		}
		float cycle = walkSystem.walkPhase * (MathF.PI * 2f);
		float num2 = 0f;
		float num3 = 0f;
		if (walkSystem.motions != null)
		{
			foreach (BotSystemSpringPoseAnimatorWalk.WalkMotion motion in walkSystem.motions)
			{
				if (motion != null && !(motion.currentWeight <= 0.0001f))
				{
					float num4 = Mathf.Max(0f, motion.currentWeight);
					num2 += MotionBodyBob(motion, cycle) * num4;
					num3 += num4;
				}
			}
		}
		if (num3 <= 0.0001f)
		{
			return 0f;
		}
		float num5 = num2 / num3 * Mathf.Max(0f, bodyBobMultiplier) * Mathf.Clamp01(walkSystem.walkWeight) * num;
		num5 -= Mathf.Max(0f, gallopBodyLowering) * RigidbodyGallopStyleWeight();
		float num6 = GallopMotionWeight();
		if (num5 > 0f && num6 > 0.0001f && walkSystem.TryGetPlantedLegBodyLiftHeadroom(out var _headroom))
		{
			float num7 = Mathf.Max(0f, RigidbodyHeightResponse());
			float num8 = Mathf.Max(0f, num7 + _headroom - Mathf.Max(0f, gallopBobReachReserve));
			num5 = Mathf.Lerp(num5, Mathf.Min(num5, num8), num6);
		}
		return num5;
	}

	internal float RigidbodyPitchTarget()
	{
		float num = GaitWaveformActivity();
		if (num <= 0f)
		{
			return 0f;
		}
		float num2 = 0f;
		float num3 = 0f;
		if (walkSystem.motions != null)
		{
			foreach (BotSystemSpringPoseAnimatorWalk.WalkMotion motion in walkSystem.motions)
			{
				if (motion != null && !(motion.currentWeight <= 0.0001f))
				{
					float num4 = Mathf.Max(0f, motion.currentWeight);
					num2 += MotionSuspensionPitch(motion) * num4;
					num3 += num4;
				}
			}
		}
		if (num3 <= 0.0001f)
		{
			return 0f;
		}
		return num2 / num3 * Mathf.Clamp01(walkSystem.walkWeight) * num;
	}

	private float MotionSuspensionPitch(BotSystemSpringPoseAnimatorWalk.WalkMotion _motion)
	{
		return MotionGaitKindGet(_motion) switch
		{
			MotionGaitKind.Side => 0f, 
			MotionGaitKind.Gallop => Mathf.Sin((walkSystem.walkPhase + gallopSuspensionPitchPhase) * MathF.PI * 2f) * gallopSuspensionPitch * Mathf.Lerp(1f, 2f, GallopStyleAmount()), 
			MotionGaitKind.Canter => Mathf.Sin((walkSystem.walkPhase + gallopSuspensionPitchPhase) * MathF.PI * 2f) * canterSuspensionPitch, 
			MotionGaitKind.Trot => Mathf.Sin((walkSystem.walkPhase * 2f + trotSuspensionPitchPhase) * MathF.PI * 2f) * trotSuspensionPitch, 
			_ => 0f, 
		};
	}

	private float GallopMotionWeight()
	{
		return MotionGaitWeight(MotionGaitKind.Gallop);
	}

	private float MotionGaitWeight(MotionGaitKind _kind)
	{
		if (!walkSystem || walkSystem.motions == null)
		{
			return 0f;
		}
		float num = 0f;
		float num2 = 0f;
		foreach (BotSystemSpringPoseAnimatorWalk.WalkMotion motion in walkSystem.motions)
		{
			if (motion != null && !(motion.currentWeight <= 0f))
			{
				float num3 = Mathf.Max(0f, motion.currentWeight);
				num += num3;
				if (MotionGaitKindGet(motion) == _kind)
				{
					num2 += num3;
				}
			}
		}
		if (!(num > 0.0001f))
		{
			return 0f;
		}
		return Mathf.Clamp01(num2 / num);
	}

	internal float GallopMovementWeight()
	{
		if (!walkSystem || !isMoving || stopState != StopState.None || GaitBlocked())
		{
			return 0f;
		}
		float num = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(GaitBlendTarget() - 1f));
		return Mathf.Min(GallopMotionWeight(), num) * Mathf.Clamp01(walkSystem.walkWeight);
	}

	internal float RunLoopMovementWeight()
	{
		if (!enemySnatcher || enemySnatcher.CeilingPhysicsActive || SpecialPoseGaitActive() || !GaitIntentAllowed())
		{
			return 0f;
		}
		return GallopMovementWeight();
	}

	internal float GallopLoopWeight()
	{
		if (!walkSystem || !enemySnatcher || enemySnatcher.DeathActive || enemySnatcher.CeilingPhysicsActive || SpecialPoseGaitActive() || !GaitIntentAllowed() || GaitBlocked() || TeleportVisualActive())
		{
			return 0f;
		}
		if (!fakeVelocitiesFront || !fakeVelocitiesBack || !fakeVelocitiesFront.isActiveAndEnabled || !fakeVelocitiesBack.isActiveAndEnabled)
		{
			return 0f;
		}
		Vector3 vector = (fakeVelocitiesFront.velocity + fakeVelocitiesBack.velocity) * 0.5f;
		vector.y = 0f;
		if (!(vector.sqrMagnitude > moveSpeedThreshold * moveSpeedThreshold))
		{
			return 0f;
		}
		return GallopMotionWeight() * Mathf.Clamp01(walkSystem.walkWeight);
	}

	private float MotionBodyBob(BotSystemSpringPoseAnimatorWalk.WalkMotion _motion, float _cycle)
	{
		switch (MotionGaitKindGet(_motion))
		{
		case MotionGaitKind.Side:
			return Mathf.Sin(_cycle * 2f) * sideStepBobAmount * Mathf.Clamp01(sideStepBobScale);
		case MotionGaitKind.Gallop:
		{
			float num = _cycle + gallopBodyBobPhase * MathF.PI * 2f;
			float num2 = (Mathf.Sin(num) - 0.22f * Mathf.Sin(num * 2f)) * gallopBobAmount * gallopBodyBobScale;
			return Mathf.Lerp(AsymmetricRunningBob(_cycle, 0.34f) * gallopBobAmount, num2, GallopStyleAmount());
		}
		case MotionGaitKind.Canter:
			return AsymmetricRunningBob(_cycle, 0.2f) * runBobAmount;
		case MotionGaitKind.Trot:
			return (0f - Mathf.Cos(_cycle * 2f)) * trotBobAmount;
		default:
			return Mathf.Sin(_cycle * 2f) * walkBobAmount;
		}
	}

	private void MotionGaitCacheBuild()
	{
		motionGaitKinds.Clear();
		if (!walkSystem || walkSystem.motions == null)
		{
			return;
		}
		foreach (BotSystemSpringPoseAnimatorWalk.WalkMotion motion in walkSystem.motions)
		{
			if (motion != null)
			{
				motionGaitKinds[motion] = MotionGaitKindResolve(motion);
			}
		}
	}

	private MotionGaitKind MotionGaitKindGet(BotSystemSpringPoseAnimatorWalk.WalkMotion _motion)
	{
		if (_motion == null)
		{
			return MotionGaitKind.Walk;
		}
		if (motionGaitKinds.TryGetValue(_motion, out var value))
		{
			return value;
		}
		value = MotionGaitKindResolve(_motion);
		motionGaitKinds[_motion] = value;
		return value;
	}

	private MotionGaitKind MotionGaitKindResolve(BotSystemSpringPoseAnimatorWalk.WalkMotion _motion)
	{
		string text = _motion.name ?? string.Empty;
		if (_motion.direction == BotSystemSpringPoseAnimatorWalk.WalkMotionDirection.Sideways || text.IndexOf("side", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return MotionGaitKind.Side;
		}
		if (text.IndexOf("gallop", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("stride", StringComparison.OrdinalIgnoreCase) >= 0 || _motion.referenceSpeed >= 3.6f)
		{
			return MotionGaitKind.Gallop;
		}
		if (text.IndexOf("canter", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("run", StringComparison.OrdinalIgnoreCase) >= 0 || _motion.referenceSpeed >= 2.6f)
		{
			return MotionGaitKind.Canter;
		}
		if (text.IndexOf("trot", StringComparison.OrdinalIgnoreCase) >= 0 || _motion.referenceSpeed >= 1.6f)
		{
			return MotionGaitKind.Trot;
		}
		return MotionGaitKind.Walk;
	}

	private float AsymmetricRunningBob(float _cycle, float _secondHarmonic)
	{
		float num = _cycle * 2f;
		return (Mathf.Sin(num) - Mathf.Sin(num * 2f) * _secondHarmonic) / (1f + Mathf.Abs(_secondHarmonic));
	}

	private float RigidbodyHeightResponse()
	{
		if (!enemy || !enemy.HasRigidbody || !enemy.Rigidbody || !enemy.Rigidbody.followTarget)
		{
			return 0f;
		}
		EnemyRigidbody rigidbody = enemy.Rigidbody;
		if (!snatcherSuspension)
		{
			snatcherSuspension = rigidbody.GetComponent<EnemySnatcherSuspension>();
		}
		if ((bool)snatcherSuspension)
		{
			return snatcherSuspension.bodyBobResponse;
		}
		return rigidbody.transform.position.y - rigidbody.followTarget.position.y - rigidbody.yOffset;
	}

	private void BodyMotionTick()
	{
		if (!enemySnatcher || !enemySnatcher.CeilingAttached)
		{
			float num = walkSystem.walkWeight;
			if ((bool)enemySnatcher)
			{
				num *= 1f - enemySnatcher.JumpLandingPoseWeight();
			}
			if (!(num <= 0f))
			{
				float num2 = walkSystem.walkPhase * (MathF.PI * 2f);
				float num3 = SmoothedGaitBlend();
				float num4 = MotionGaitWeight(MotionGaitKind.Side);
				float num5 = num * num4;
				float num6 = num * (1f - num4);
				float num7 = num6 * Mathf.Clamp01(1f - num3);
				float num8 = num6 * Mathf.Clamp01(1f - Mathf.Abs(num3 - 1f));
				float num9 = num6 * Mathf.Clamp01(num3 - 1f);
				float num10 = Mathf.Sin(num2) * (walkRollAmount * num7 + sideStepRollAmount * num5);
				float num11 = Mathf.Sin(num2 * 2f) * trotPitchAmount * num8 + Mathf.Sin(num2) * runPitchAmount * num9;
				float num12 = Mathf.Sin(num2) * walkNeckNodAmount * num7 + Mathf.Sin(num2 * 2f) * trotNeckNodAmount * num8 + Mathf.Cos(num2) * runNeckNodAmount * num9 + Mathf.Sin(num2) * sideStepNeckNodAmount * num5;
				float num13 = GallopStyleAmount() * GallopMotionWeight();
				num11 = Mathf.Lerp(num11, Mathf.Sin(num2) * gallopBodyPitchAmount * num, num13);
				num12 = Mathf.Lerp(num12, Mathf.Sin(num2 - 0.4f) * gallopNeckNodAmount * gallopNeckPoseScale * num, num13);
				float num14 = Mathf.Lerp(headStabilizeAmount, sideStepHeadStabilizeAmount, num4);
				num14 = Mathf.Lerp(num14, 0.35f, num13);
				hipBone.localRotation *= Quaternion.Euler(num11 * 0.6f, 0f, num10);
				chestBone.localRotation *= Quaternion.Euler(num11, 0f, (0f - num10) * 0.5f);
				neckBone.localRotation *= Quaternion.Euler(num12, 0f, 0f);
				float num15 = (((bool)enemy && enemy.HasRigidbody) ? Mathf.Clamp(enemy.Rigidbody.rb.linearVelocity.y * 0.8f, -2f, 2f) : 0f);
				headBone.localRotation *= Quaternion.Euler((0f - num12) * num14 + num15 * num13, 0f, 0f);
			}
		}
	}

	private void TurnLeadTick()
	{
		if ((bool)faceBone)
		{
			faceBone.localRotation = faceBindLocalRotation;
		}
		Transform transform = neckBone;
		if ((bool)faceBone)
		{
			transform = faceBone;
		}
		else if ((bool)headBone)
		{
			transform = headBone;
		}
		if (!transform)
		{
			return;
		}
		Vector3 vector2;
		Vector3 vector = (vector2 = transform.forward.normalized);
		if (GaitIntentAllowed())
		{
			if ((bool)enemySnatcher && enemySnatcher.TryGetVisualLookPoint(out var _point))
			{
				Vector3 vector3 = _point - transform.position;
				if (vector3.sqrMagnitude > 0.01f)
				{
					vector2 = vector3.normalized;
				}
			}
			else
			{
				float y = LocomotionTransform().eulerAngles.y;
				float y2 = (enemySnatcher ? enemySnatcher.VisualTurnHeadingYaw : (y + locomotionYawRate * 57.29578f * Mathf.Max(0f, turnLookAheadTime)));
				vector2 = Quaternion.Euler(0f, y2, 0f) * Vector3.forward;
			}
		}
		Vector3 vector4 = (((bool)enemySnatcher && enemySnatcher.CeilingPhysicsActive && (bool)enemy && enemy.HasRigidbody) ? enemy.Rigidbody.transform.up : Vector3.up);
		Vector3 vector5 = Vector3.ProjectOnPlane(vector, vector4);
		Vector3 to = Vector3.ProjectOnPlane(vector2, vector4);
		if (vector5.sqrMagnitude <= 0.0001f)
		{
			vector5 = Vector3.ProjectOnPlane(LocomotionTransform().forward, vector4);
		}
		if (vector5.sqrMagnitude <= 0.0001f)
		{
			vector5 = Vector3.Cross(transform.right, vector4);
		}
		if (vector5.sqrMagnitude <= 0.0001f)
		{
			vector5 = Vector3.ProjectOnPlane(Vector3.right, vector4);
		}
		if (to.sqrMagnitude <= 0.0001f)
		{
			to = vector5;
		}
		vector5.Normalize();
		to.Normalize();
		float _yaw = Vector3.SignedAngle(vector5, to, vector4);
		float num = Mathf.Asin(Mathf.Clamp(Vector3.Dot(vector, vector4), -1f, 1f)) * 57.29578f;
		float num2 = Mathf.Asin(Mathf.Clamp(Vector3.Dot(vector2, vector4), -1f, 1f)) * 57.29578f;
		float _pitch = num - num2;
		LimitLookCone(ref _yaw, ref _pitch);
		turnLeadRequest = _yaw;
		turnHeadingWorldYaw = Mathf.Repeat(Mathf.Atan2(to.x, to.z) * 57.29578f, 360f);
		float num3 = Mathf.Clamp(turnFaceShare, 0f, 0.5f);
		float _faceYaw = Mathf.Clamp(_yaw * num3, 0f - Mathf.Abs(turnFaceMaxAngle), Mathf.Abs(turnFaceMaxAngle));
		float num4 = _yaw - _faceYaw;
		float _neckYaw = Mathf.Clamp(num4 * Mathf.Clamp01(turnNeckLead), 0f - Mathf.Abs(turnNeckMaxAngle), Mathf.Abs(turnNeckMaxAngle));
		float _headYaw = Mathf.Clamp((num4 - _neckYaw) * Mathf.Max(0f, turnHeadLead), 0f - Mathf.Abs(turnHeadMaxAngle), Mathf.Abs(turnHeadMaxAngle));
		float num5 = CeilingLookPitchScale();
		float _facePitch = Mathf.Clamp(_pitch * num3, (0f - Mathf.Abs(turnFaceMaxPitch)) * num5, Mathf.Abs(turnFaceMaxPitch));
		float num6 = _pitch - _facePitch;
		float _neckPitch = Mathf.Clamp(num6 * Mathf.Clamp01(turnNeckLead), (0f - Mathf.Abs(turnNeckMaxPitch)) * num5, Mathf.Abs(turnNeckMaxPitch));
		float _headPitch = Mathf.Clamp((num6 - _neckPitch) * Mathf.Max(0f, turnHeadLead), (0f - Mathf.Abs(turnHeadMaxPitch)) * num5, Mathf.Abs(turnHeadMaxPitch));
		TongueTellLookTargets(ref _neckYaw, ref _headYaw, ref _faceYaw, ref _neckPitch, ref _headPitch, ref _facePitch);
		if ((bool)enemySnatcher && enemySnatcher.LookUnderActive && !enemySnatcher.CeilingPhysicsActive)
		{
			LookUnderHeadTargets(ref _neckPitch, ref _headPitch, ref _facePitch);
		}
		if ((bool)enemySnatcher && enemySnatcher.CeilingPhysicsActive)
		{
			CeilingLookTargetsLimit(ref _neckYaw, ref _headYaw, ref _faceYaw, ref _neckPitch, ref _headPitch, ref _facePitch);
		}
		float num7 = (enemySnatcher ? (1f - enemySnatcher.JumpLandingPoseWeight()) : 1f);
		_neckYaw *= num7;
		_headYaw *= num7;
		_faceYaw *= num7;
		_neckPitch *= num7;
		_headPitch *= num7;
		_facePitch *= num7;
		float num8 = (((bool)enemySnatcher && enemySnatcher.TongueAttackTellActive) ? Mathf.Max(1f, enemySnatcher.tongueAttackTellHeadTurnMultiplier) : 1f);
		float maxSpeed = Mathf.Max(1f, turnLeadMaxSpeed) * num8;
		turnNeckYaw = Mathf.SmoothDampAngle(turnNeckYaw, _neckYaw, ref turnNeckYawVelocity, Mathf.Max(0.01f, turnNeckSmoothTime / num8), maxSpeed, Time.deltaTime);
		turnHeadYaw = Mathf.SmoothDampAngle(turnHeadYaw, _headYaw, ref turnHeadYawVelocity, Mathf.Max(0.01f, turnHeadSmoothTime / num8), maxSpeed, Time.deltaTime);
		turnFaceYaw = Mathf.SmoothDampAngle(turnFaceYaw, _faceYaw, ref turnFaceYawVelocity, Mathf.Max(0.01f, turnFaceSmoothTime / num8), maxSpeed, Time.deltaTime);
		turnNeckPitch = Mathf.SmoothDampAngle(turnNeckPitch, _neckPitch, ref turnNeckPitchVelocity, Mathf.Max(0.01f, turnNeckSmoothTime / num8), maxSpeed, Time.deltaTime);
		turnHeadPitch = Mathf.SmoothDampAngle(turnHeadPitch, _headPitch, ref turnHeadPitchVelocity, Mathf.Max(0.01f, turnHeadSmoothTime / num8), maxSpeed, Time.deltaTime);
		turnFacePitch = Mathf.SmoothDampAngle(turnFacePitch, _facePitch, ref turnFacePitchVelocity, Mathf.Max(0.01f, turnFaceSmoothTime / num8), maxSpeed, Time.deltaTime);
		if ((bool)enemySnatcher && enemySnatcher.CeilingPhysicsActive)
		{
			CeilingLookTargetsLimit(ref turnNeckYaw, ref turnHeadYaw, ref turnFaceYaw, ref turnNeckPitch, ref turnHeadPitch, ref turnFacePitch);
		}
		ApplyLookRotation(neckBone, turnNeckYaw, turnNeckPitch);
		ApplyLookRotation(headBone, turnHeadYaw, turnHeadPitch);
		if ((bool)faceBone)
		{
			faceBone.localRotation = faceBindLocalRotation * Quaternion.Euler(turnFacePitch, turnFaceYaw, 0f);
		}
		Vector3 vector6 = (headBone ? headBone.forward : transform.forward);
		turnHeadWorldYaw = Mathf.Repeat(Mathf.Atan2(vector6.x, vector6.z) * 57.29578f, 360f);
	}

	private void FrustratedHeadBobTick()
	{
		if ((bool)enemySnatcher && enemySnatcher.FrustratedActive && !enemySnatcher.CeilingPhysicsActive)
		{
			float num = Time.time * Mathf.Max(0.1f, frustratedHeadBobSpeed) * MathF.PI * 2f;
			float num2 = (Mathf.Sin(num) + Mathf.Sin(num * 2.2f) * 0.25f) / 1.25f;
			float num3 = Mathf.Sin(num * 0.5f + 1.2f);
			if ((bool)neckBone)
			{
				neckBone.localRotation *= Quaternion.Euler(num2 * frustratedNeckBobAmount, num3 * frustratedHeadSwayAmount * 0.35f, 0f);
			}
			if ((bool)headBone)
			{
				headBone.localRotation *= Quaternion.Euler(num2 * frustratedHeadBobAmount, (0f - num3) * frustratedHeadSwayAmount, num3 * frustratedHeadSwayAmount * 0.2f);
			}
		}
	}

	private void JumpLandingHeadClearanceTick()
	{
		if (!neckBone || !headBone || !headBone.IsChildOf(neckBone) || jumpLandingHeadRenderers == null)
		{
			return;
		}
		bool flag = (bool)enemySnatcher && enemySnatcher.currentState == EnemySnatcher.State.JumpLand;
		if (!flag && jumpLandingNeckPitch <= 0f)
		{
			return;
		}
		Vector3 lhs = headBone.position - neckBone.position;
		float magnitude = lhs.magnitude;
		Vector3 vector = Vector3.Cross(lhs, Vector3.up);
		if (magnitude <= 0.0001f || vector.sqrMagnitude <= 1E-06f)
		{
			jumpLandingNeckPitch = 0f;
			return;
		}
		float num = 0f;
		if (flag)
		{
			Bounds bounds = new Bounds(headBone.position, Vector3.zero);
			MeshRenderer[] array = jumpLandingHeadRenderers;
			foreach (MeshRenderer meshRenderer in array)
			{
				if ((bool)meshRenderer && meshRenderer.enabled && meshRenderer.gameObject.activeInHierarchy)
				{
					bounds.Encapsulate(meshRenderer.bounds);
				}
			}
			Vector3 center = bounds.center;
			center.y = Mathf.Max(neckBone.position.y, bounds.max.y) + 0.5f;
			Vector3 halfExtents = new Vector3(Mathf.Max(0.01f, bounds.extents.x), 0.01f, Mathf.Max(0.01f, bounds.extents.z));
			float maxDistance = Mathf.Max(3f, center.y - bounds.min.y + 0.5f);
			int num2 = Physics.BoxCastNonAlloc(center, halfExtents, Vector3.down, jumpLandingHeadFloorHits, Quaternion.identity, maxDistance, SemiFunc.LayerMaskGetVisionObstruct(), QueryTriggerInteraction.Ignore);
			RaycastHit[] array2 = jumpLandingHeadFloorHits;
			if (num2 >= array2.Length)
			{
				array2 = Physics.BoxCastAll(center, halfExtents, Vector3.down, Quaternion.identity, maxDistance, SemiFunc.LayerMaskGetVisionObstruct(), QueryTriggerInteraction.Ignore);
				num2 = array2.Length;
			}
			for (int j = 0; j < num2; j++)
			{
				RaycastHit raycastHit = array2[j];
				if ((bool)raycastHit.collider && !(raycastHit.normal.y < 0.25f) && !raycastHit.collider.transform.IsChildOf(base.transform) && (!enemy || !enemy.EnemyParent || !raycastHit.collider.transform.IsChildOf(enemy.EnemyParent.transform)) && !raycastHit.collider.GetComponentInParent<PlayerAvatar>() && !raycastHit.collider.GetComponentInParent<PlayerTumble>())
				{
					float num3 = center.y - raycastHit.distance - halfExtents.y;
					num = Mathf.Max(num, num3 + Mathf.Max(0.01f, jumpLandingHeadClearance) - bounds.min.y);
				}
			}
		}
		float num4 = Mathf.Asin(Mathf.Clamp(lhs.y / magnitude, -1f, 1f)) * 57.29578f;
		float num5 = Mathf.Asin(Mathf.Clamp((lhs.y + num) / magnitude, -1f, 1f)) * 57.29578f;
		float max = Mathf.Max(0f, Mathf.Min(Mathf.Clamp(jumpLandingNeckMaxPitch, 0f, 60f), 85f - num4));
		float target = Mathf.Clamp(num5 - num4, 0f, max);
		jumpLandingNeckPitch = Mathf.Min(max, Mathf.MoveTowards(jumpLandingNeckPitch, target, Time.deltaTime * 180f));
		if (!(jumpLandingNeckPitch <= 0f))
		{
			jumpLandingNeckRotation = neckBone.localRotation;
			jumpLandingHeadRotation = headBone.localRotation;
			Quaternion rotation = headBone.rotation;
			neckBone.rotation = Quaternion.AngleAxis(jumpLandingNeckPitch, vector.normalized) * neckBone.rotation;
			headBone.rotation = rotation;
			jumpLandingNeckRotationApplied = neckBone.localRotation;
			jumpLandingHeadRotationApplied = headBone.localRotation;
			jumpLandingNeckPitchApplied = jumpLandingNeckPitch;
		}
	}

	private void JumpLandingHeadClearanceReset()
	{
		if (!(jumpLandingNeckPitchApplied <= 0f))
		{
			if ((bool)neckBone && Quaternion.Angle(neckBone.localRotation, jumpLandingNeckRotationApplied) < 0.01f)
			{
				neckBone.localRotation = jumpLandingNeckRotation;
			}
			if ((bool)headBone && Quaternion.Angle(headBone.localRotation, jumpLandingHeadRotationApplied) < 0.01f)
			{
				headBone.localRotation = jumpLandingHeadRotation;
			}
			jumpLandingNeckPitchApplied = 0f;
		}
	}

	private void LookUnderHeadTargets(ref float _neckPitch, ref float _headPitch, ref float _facePitch)
	{
		_neckPitch += lookUnderNeckDown;
		_headPitch -= lookUnderNeckDown;
		if (!neckBone || !headBone)
		{
			return;
		}
		int num = Physics.RaycastNonAlloc(neckBone.position, Vector3.down, lookUnderFloorHits, 3f, SemiFunc.LayerMaskGetVisionObstruct(), QueryTriggerInteraction.Ignore);
		if (num >= lookUnderFloorHits.Length)
		{
			return;
		}
		float num2 = float.PositiveInfinity;
		float num3 = 0f;
		for (int i = 0; i < num; i++)
		{
			RaycastHit raycastHit = lookUnderFloorHits[i];
			if ((bool)raycastHit.collider && !(raycastHit.normal.y < 0.5f) && !(raycastHit.distance >= num2) && (!enemy || !enemy.EnemyParent || !raycastHit.collider.transform.IsChildOf(enemy.EnemyParent.transform)) && !raycastHit.collider.GetComponentInParent<PlayerAvatar>() && !raycastHit.collider.GetComponentInParent<PlayerTumble>())
			{
				num2 = raycastHit.distance;
				num3 = raycastHit.point.y;
			}
		}
		if (float.IsPositiveInfinity(num2))
		{
			return;
		}
		Transform transform = headBone;
		if ((bool)tongue)
		{
			transform = tongue.transform;
		}
		else if ((bool)faceBone)
		{
			transform = faceBone;
		}
		Vector3 vector = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
		if (!(vector.sqrMagnitude <= 0.0001f))
		{
			Vector3 vector2 = Quaternion.FromToRotation(transform.forward, vector.normalized) * (transform.position - headBone.position);
			Vector3 vector3 = headBone.position - neckBone.position;
			float magnitude = vector3.magnitude;
			if (!(magnitude <= 0.0001f))
			{
				float num4 = num3 + Mathf.Max(0.05f, lookUnderMouthHeight) - vector2.y - neckBone.position.y;
				float num5 = Mathf.Asin(Mathf.Clamp(vector3.y / magnitude, -1f, 1f)) * 57.29578f;
				float num6 = Mathf.Asin(Mathf.Clamp(num4 / magnitude, -1f, 1f)) * 57.29578f;
				_neckPitch = Mathf.Clamp(num5 - num6, -120f, 120f);
				_headPitch = Mathf.Asin(Mathf.Clamp(transform.forward.y, -1f, 1f)) * 57.29578f - _neckPitch;
				_facePitch = 0f;
			}
		}
	}

	private void TongueTellLookTargets(ref float _neckYaw, ref float _headYaw, ref float _faceYaw, ref float _neckPitch, ref float _headPitch, ref float _facePitch)
	{
		if ((bool)enemySnatcher && enemySnatcher.TongueAttackTellActive)
		{
			float tongueAttackTellProgress = enemySnatcher.TongueAttackTellProgress;
			float num = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(enemySnatcher.TongueAttackTellElapsed / Mathf.Max(0.01f, tongueTellRaiseTime)));
			if (enemySnatcher.LookUnderActive && !enemySnatcher.CeilingPhysicsActive)
			{
				float num2 = Mathf.Sin(tongueAttackTellProgress * MathF.PI * 4f) * num;
				_neckYaw += num2 * tongueTellNeckSwing;
				_headYaw += num2 * tongueTellHeadSwing;
				_faceYaw += num2 * tongueTellHeadSwing * 0.2f;
				return;
			}
			float f = tongueAttackTellProgress * Mathf.Max(0.1f, tongueTellSwingCycles) * MathF.PI * 2f;
			float num3 = Mathf.Sin(f);
			float num4 = Mathf.Cos(f);
			_neckYaw += num3 * tongueTellNeckSwing * num;
			_headYaw += num3 * tongueTellHeadSwing * num;
			_faceYaw += num3 * tongueTellHeadSwing * 0.2f * num;
			_neckPitch -= (tongueTellNeckLift + num4 * tongueTellVerticalSwing * 0.35f) * num;
			_headPitch -= (tongueTellHeadLift + num4 * tongueTellVerticalSwing) * num;
			_facePitch -= num4 * tongueTellVerticalSwing * 0.25f * num;
		}
	}

	private void CeilingLookTargetsLimit(ref float _neckYaw, ref float _headYaw, ref float _faceYaw, ref float _neckPitch, ref float _headPitch, ref float _facePitch)
	{
		_neckYaw = Mathf.Clamp(_neckYaw, 0f - Mathf.Abs(turnNeckMaxAngle), Mathf.Abs(turnNeckMaxAngle));
		_headYaw = Mathf.Clamp(_headYaw, 0f - Mathf.Abs(turnHeadMaxAngle), Mathf.Abs(turnHeadMaxAngle));
		_faceYaw = Mathf.Clamp(_faceYaw, 0f - Mathf.Abs(turnFaceMaxAngle), Mathf.Abs(turnFaceMaxAngle));
		float num = CeilingLookPitchScale();
		_neckPitch = Mathf.Clamp(_neckPitch, (0f - Mathf.Abs(turnNeckMaxPitch)) * num, Mathf.Abs(turnNeckMaxPitch));
		_headPitch = Mathf.Clamp(_headPitch, (0f - Mathf.Abs(turnHeadMaxPitch)) * num, Mathf.Abs(turnHeadMaxPitch));
		_facePitch = Mathf.Clamp(_facePitch, (0f - Mathf.Abs(turnFaceMaxPitch)) * num, Mathf.Abs(turnFaceMaxPitch));
		float num2 = _neckYaw + _headYaw + _faceYaw;
		float num3 = _neckPitch + _headPitch + _facePitch;
		float _yaw = num2;
		float _pitch = num3;
		LimitLookCone(ref _yaw, ref _pitch);
		float num4 = ((Mathf.Abs(num2) > 0.0001f) ? Mathf.Clamp01(_yaw / num2) : 1f);
		float num5 = ((Mathf.Abs(num3) > 0.0001f) ? Mathf.Clamp01(_pitch / num3) : 1f);
		_neckYaw *= num4;
		_headYaw *= num4;
		_faceYaw *= num4;
		_neckPitch *= num5;
		_headPitch *= num5;
		_facePitch *= num5;
	}

	private float CeilingLookPitchScale()
	{
		if (!enemySnatcher || !enemySnatcher.CeilingPhysicsActive || !enemy || !enemy.HasRigidbody)
		{
			return 1f;
		}
		float t = Mathf.Clamp01(0f - Vector3.Dot(enemy.Rigidbody.transform.up, Vector3.up));
		return Mathf.Lerp(1f, Mathf.Clamp(ceilingLookDownMultiplier, 1f, 1.75f), t);
	}

	private void LimitLookCone(ref float _yaw, ref float _pitch)
	{
		float num = Mathf.Max(0.01f, Mathf.Abs(lookConeYaw));
		float num2 = (((bool)enemySnatcher && enemySnatcher.CeilingPhysicsActive) ? Mathf.Max(0.01f, Mathf.Min(85f, (Mathf.Abs(turnNeckMaxPitch) + Mathf.Abs(turnHeadMaxPitch) + Mathf.Abs(turnFaceMaxPitch)) * CeilingLookPitchScale())) : Mathf.Max(0.01f, Mathf.Abs(lookConeUp)));
		float num3 = Mathf.Max(0.01f, Mathf.Abs(lookConeDown));
		_yaw = Mathf.Clamp(_yaw, 0f - num, num);
		_pitch = Mathf.Clamp(_pitch, 0f - num2, num3);
		float num4 = ((_pitch < 0f) ? num2 : num3);
		float num5 = Mathf.Sqrt(_yaw * _yaw / (num * num) + _pitch * _pitch / (num4 * num4));
		if (!(num5 <= 1f))
		{
			_yaw /= num5;
			_pitch /= num5;
		}
	}

	private void ApplyLookRotation(Transform _bone, float _yaw, float _pitch)
	{
		if ((bool)_bone)
		{
			Vector3 axis = (((bool)enemySnatcher && enemySnatcher.CeilingPhysicsActive && (bool)enemy && enemy.HasRigidbody) ? enemy.Rigidbody.transform.up : Vector3.up);
			_bone.rotation = Quaternion.AngleAxis(_yaw, axis) * _bone.rotation;
			_bone.rotation = Quaternion.AngleAxis(_pitch, _bone.right) * _bone.rotation;
		}
	}

	private void TailHoofImpulse()
	{
		if ((bool)poseAnimator && (bool)tailBaseBone)
		{
			Vector3 worldVelocity = Vector3.down * (Mathf.Clamp(tailHoofDownVelocity, 0f, 3f) * 3f);
			poseAnimator.AddWorldVelocityToLimb(tailBaseBone, worldVelocity);
		}
	}

	private void TailKickImpulse()
	{
		if ((bool)poseAnimator && (bool)tailBaseBone)
		{
			Vector3 normalized = Vector3.ProjectOnPlane(-(((bool)enemy && enemy.HasRigidbody) ? enemy.Rigidbody.transform : base.transform).forward, Vector3.up).normalized;
			Vector3 worldVelocity = Vector3.up * Mathf.Clamp(tailKickUpVelocity, 0f, 24f) + normalized * Mathf.Clamp(tailKickOutVelocity, 0f, 24f);
			poseAnimator.AddWorldVelocityToLimb(tailBaseBone, worldVelocity);
		}
	}

	private void CeilingTailPhysicsTick()
	{
		ceilingTailTimer = Mathf.Max(0f, ceilingTailTimer - Time.deltaTime);
		if ((bool)enemySnatcher && enemySnatcher.CeilingPhysicsActive)
		{
			ceilingTailTimer = 0.2f;
		}
		float target = ((ceilingTailTimer > 0f && (bool)enemy && enemy.HasRigidbody) ? Mathf.Clamp01(0f - Vector3.Dot(enemy.Rigidbody.transform.up, Vector3.up)) : 0f);
		ceilingTailBlend = Mathf.MoveTowards(ceilingTailBlend, target, Time.deltaTime * 3f);
		if (ceilingTailBlend <= 0f || !poseAnimator || !tailBaseBone)
		{
			CeilingTailPhysicsReset();
			return;
		}
		BotSystemSpringPoseAnimator.Limb limbContainingBone = poseAnimator.GetLimbContainingBone(tailBaseBone);
		if (limbContainingBone == null || !limbContainingBone.UsesWorldPhysicsPositionMemory)
		{
			CeilingTailPhysicsReset();
			return;
		}
		if (ceilingTailLimb != limbContainingBone)
		{
			float num = ceilingTailBlend;
			CeilingTailPhysicsReset();
			ceilingTailBlend = num;
			ceilingTailLimb = limbContainingBone;
			ceilingTailOriginalSpeed = limbContainingBone.worldPhysicsSpringSpeed;
			ceilingTailOriginalAngle = limbContainingBone.worldPhysicsMaxAngle;
			ceilingTailOriginalRootInfluence = limbContainingBone.worldPhysicsRootInfluence;
		}
		limbContainingBone.worldPhysicsSpringSpeed = Mathf.Lerp(ceilingTailOriginalSpeed, Mathf.Min(ceilingTailOriginalSpeed, Mathf.Max(0.1f, ceilingTailSpringSpeed)), ceilingTailBlend);
		limbContainingBone.worldPhysicsMaxAngle = Mathf.Lerp(ceilingTailOriginalAngle, 180f, ceilingTailBlend);
		limbContainingBone.worldPhysicsRootInfluence = Mathf.Lerp(ceilingTailOriginalRootInfluence, 1f, ceilingTailBlend);
	}

	private void CeilingTailPhysicsReset()
	{
		if (ceilingTailLimb != null)
		{
			ceilingTailLimb.worldPhysicsSpringSpeed = ceilingTailOriginalSpeed;
			ceilingTailLimb.worldPhysicsMaxAngle = ceilingTailOriginalAngle;
			ceilingTailLimb.worldPhysicsRootInfluence = ceilingTailOriginalRootInfluence;
			ceilingTailLimb = null;
		}
		ceilingTailBlend = 0f;
		ceilingTailTimer = 0f;
	}

	private bool TailPhysicsSetup()
	{
		if (!poseAnimator)
		{
			return false;
		}
		BotSystemSpringPoseAnimator.Limb limbContainingBone = poseAnimator.GetLimbContainingBone(tailBaseBone);
		if (limbContainingBone == null)
		{
			return false;
		}
		limbContainingBone.worldPhysicsParentInfluence = Mathf.Clamp01(tailParentInfluence);
		limbContainingBone.worldPhysicsGravity = Mathf.Max(0f, tailGravity);
		return limbContainingBone.UsesWorldPhysics;
	}

	private void TailMotionTick()
	{
		if (TailPhysicsSetup())
		{
			GallopTailWindTick();
			return;
		}
		TailBaseMotion();
		TailHairFlutterTick();
		TailHairLean();
	}

	private void GallopTailWindTick()
	{
		float num = GallopStyleAmount() * GallopMovementWeight();
		if (num <= 0f || !poseAnimator || !tailBaseBone)
		{
			return;
		}
		BotSystemSpringPoseAnimator.Limb limbContainingBone = poseAnimator.GetLimbContainingBone(tailBaseBone);
		if (limbContainingBone == null)
		{
			return;
		}
		float num2 = Mathf.Clamp01(locomotionVelocity.magnitude / Mathf.Max(0.1f, runBlendEnd));
		Vector3 vector = -locomotionVelocity.normalized * (gallopTailWind * num2 * num);
		poseAnimator.AddWorldVelocityToLimb(tailBaseBone, vector * Time.deltaTime);
		for (int i = 0; i < limbContainingBone.bones.Count; i++)
		{
			Transform transform = limbContainingBone.bones[i].transform;
			if ((bool)transform)
			{
				float num3 = ((float)i + 1f) / (float)limbContainingBone.bones.Count;
				float num4 = Time.time * Mathf.Lerp(4f, 8f, num3) * GallopPace();
				float num5 = 13.7f + (float)i * 7.31f;
				Vector3 vector2 = new Vector3(Mathf.PerlinNoise(num4, num5), Mathf.PerlinNoise(num5 + 19f, num4 * 1.17f), Mathf.PerlinNoise(num4 * 0.83f, num5 + 41f)) * 2f - Vector3.one;
				poseAnimator.AddForceOnBone(transform, vector2 * (gallopTailTurbulence * num3 * num2 * num * Time.deltaTime * 60f));
			}
		}
	}

	private void TailBaseMotion()
	{
		float walkWeight = walkSystem.walkWeight;
		float f = walkSystem.walkPhase * (MathF.PI * 2f);
		float num = Mathf.Clamp01(SmoothedGaitBlend() - 1f);
		float y = Mathf.Sin(f) * walkTailSwayAmount * walkWeight * (1f - num * 0.6f);
		float num2 = runTailLiftAmount * num * walkWeight;
		tailBaseBone.localRotation *= Quaternion.Euler(0f - num2, y, 0f);
	}

	private void TailHairFlutterTick()
	{
		if (tailHairFlutterTimer <= 0f)
		{
			if (currentSpeed > moveSpeedThreshold)
			{
				tailHairFlutterTimer = UnityEngine.Random.Range(tailHairFlutterTimeMin, tailHairFlutterTimeMax);
				tailHairFlutterCurrent = UnityEngine.Random.Range(tailHairFlutterMin, tailHairFlutterMax);
			}
			else
			{
				tailHairFlutterCurrent = 0f;
			}
		}
		if (tailHairFlutterTimer > 0f)
		{
			tailHairFlutterTimer -= Time.deltaTime;
		}
	}

	private void TailHairLean()
	{
		float targetFloat = 0f;
		if (currentSpeed > moveSpeedThreshold)
		{
			targetFloat = Mathf.Clamp(currentSpeed * tailHairLeanAmount, 0f - tailHairLeanMax, tailHairLeanMax) + tailHairFlutterCurrent;
		}
		float num = SemiFunc.SpringFloatGet(tailHairLeanSpring, targetFloat);
		for (int i = 0; i < tailHairBones.Count; i++)
		{
			float num2 = ((float)i + 1f) / (float)tailHairBones.Count;
			tailHairBones[i].localRotation *= Quaternion.Euler((0f - num) * num2, 0f, 0f);
		}
	}

	private void TonguePlayerReachSubscribe()
	{
		if ((bool)tongue)
		{
			tongue.PlayerReached -= TonguePlayerReached;
			tongue.PlayerReached += TonguePlayerReached;
		}
	}

	private void TonguePlayerReached(PlayerAvatar _player)
	{
		if ((bool)enemySnatcher)
		{
			enemySnatcher.TonguePlayerContact(_player);
		}
	}

	private void TongueCocoonPrewarmTick()
	{
		if ((bool)tongue && (bool)enemySnatcher)
		{
			PhysGrabObject physGrabObject = enemySnatcher.TongueCocoonPrewarmTarget();
			if ((bool)physGrabObject)
			{
				tongue.CocoonPrewarm(physGrabObject);
			}
		}
	}

	private void TongueGrabTick()
	{
		if (!tongue)
		{
			return;
		}
		if ((bool)enemySnatcher && enemySnatcher.TongueReleaseRequested())
		{
			tongue.SpringIn();
			return;
		}
		PhysGrabObject physGrabObject = (enemySnatcher ? enemySnatcher.TongueGrabPhysObject() : null);
		if ((bool)physGrabObject)
		{
			if (enemySnatcher.TongueAttachConfirmed())
			{
				tongue.NetworkAttachToPhysObject(physGrabObject);
			}
			else
			{
				tongue.ShootToPhysObject(physGrabObject);
			}
			return;
		}
		Transform transform = (enemySnatcher ? enemySnatcher.TongueGrabPoint() : null);
		if ((bool)transform)
		{
			PlayerAvatar playerAvatar = enemySnatcher.TongueGrabPlayer();
			if (enemySnatcher.TongueAttachConfirmed())
			{
				tongue.NetworkAttachToPoint(transform, enemySnatcher.TonguePlayerCocoonReady());
			}
			else if ((bool)playerAvatar)
			{
				tongue.ShootToPoint(transform, _wrapAllowed: false);
			}
			else
			{
				tongue.WhipToPoint(transform, enemySnatcher.TongueWhipDuration);
			}
			if ((bool)playerAvatar && tongue.ReachedPoint(transform))
			{
				enemySnatcher.TonguePlayerContact(playerAvatar);
			}
		}
		else
		{
			tongue.SpringInDetached();
		}
	}

	internal bool TongueAttachedTo(PlayerAvatar _playerAvatar)
	{
		if ((bool)_playerAvatar && (bool)_playerAvatar.tumble)
		{
			return TongueAttachedTo(_playerAvatar.tumble.transform);
		}
		return false;
	}

	internal bool TongueReached(PlayerAvatar _playerAvatar)
	{
		if ((bool)_playerAvatar && (bool)_playerAvatar.tumble && (bool)tongue)
		{
			return tongue.ReachedPoint(_playerAvatar.tumble.transform);
		}
		return false;
	}

	internal bool TongueReached(Transform _target)
	{
		if ((bool)tongue && (bool)_target)
		{
			return tongue.ReachedPoint(_target);
		}
		return false;
	}

	internal bool TongueAttachedTo(Transform _target)
	{
		if ((bool)tongue && (bool)_target)
		{
			return tongue.AttachedToPoint(_target);
		}
		return false;
	}

	internal bool TongueWrappedAround(PhysGrabObject _physGrabObject)
	{
		if ((bool)tongue && (bool)_physGrabObject)
		{
			return tongue.WrappedAround(_physGrabObject);
		}
		return false;
	}

	internal bool TongueFullyRetractedFrom(PlayerAvatar _playerAvatar)
	{
		if (!tongue)
		{
			return true;
		}
		if (!_playerAvatar || !_playerAvatar.tumble || !tongue.FullyRetractedFrom(_playerAvatar.tumble.rb))
		{
			return tongue.FullyRetracted();
		}
		return true;
	}

	internal bool TongueUnwrappedFrom(PlayerAvatar _playerAvatar)
	{
		if (!tongue)
		{
			return true;
		}
		if (!_playerAvatar || !_playerAvatar.tumble || !tongue.UnwrappedFrom(_playerAvatar.tumble.rb))
		{
			return tongue.Unwrapped();
		}
		return true;
	}

	internal bool TongueFullyRetractedFrom(PhysGrabObject _physGrabObject)
	{
		if (!tongue)
		{
			return true;
		}
		if (!_physGrabObject || !_physGrabObject.rb || !tongue.FullyRetractedFrom(_physGrabObject.rb))
		{
			return tongue.FullyRetracted();
		}
		return true;
	}

	internal bool TongueUnwrappedFrom(PhysGrabObject _physGrabObject)
	{
		if (!tongue)
		{
			return true;
		}
		if (!_physGrabObject || !_physGrabObject.rb || !tongue.UnwrappedFrom(_physGrabObject.rb))
		{
			return tongue.Unwrapped();
		}
		return true;
	}

	internal bool TongueFullyRetracted()
	{
		if ((bool)tongue)
		{
			return tongue.FullyRetracted();
		}
		return true;
	}

	internal bool TongueUnwrapped()
	{
		if ((bool)tongue)
		{
			return tongue.Unwrapped();
		}
		return true;
	}

	public void TongueFlick()
	{
		if ((bool)tongue)
		{
			tongue.PlayFlick();
		}
	}

	public void TongueCurl()
	{
		if ((bool)tongue)
		{
			tongue.PlayCurl();
		}
	}

	internal void TongueTell()
	{
		if ((bool)tongue)
		{
			if ((bool)enemySnatcher && enemySnatcher.LookUnderActive && !enemySnatcher.CeilingPhysicsActive)
			{
				tongue.StopMotion("Wave");
				tongue.AddImpulse(Vector3.ProjectOnPlane(tongue.transform.right, Vector3.up).normalized * 2.2f);
			}
			else
			{
				TongueWave();
			}
		}
	}

	public void TongueWave()
	{
		if ((bool)tongue)
		{
			tongue.PlayWave();
		}
	}

	public void TongueMotion(string _motionName)
	{
		if ((bool)tongue)
		{
			tongue.PlayMotion(_motionName);
		}
	}

	public void TongueImpulse(Vector3 _localVelocity)
	{
		if ((bool)tongue)
		{
			tongue.AddLocalImpulse(_localVelocity);
		}
	}

	public void HurtImpulse()
	{
		poseAnimator.SetRandomForceOnAllBones(100f, 300f);
		poseAnimator.SetTempSpeedAndDampingOnAllBones(65f, 0.3f, 0.4f);
		poseAnimator.CullingVisualOverride(2f);
	}

	public void DeathImpulse()
	{
		poseAnimator.SetRandomForceOnAllBones(200f, 400f);
		poseAnimator.SetTempSpeedAndDampingOnAllBones(65f, 0.3f, 0.6f);
		poseAnimator.CullingVisualOverride(2f);
	}

	private void TeleportVisualResolve()
	{
		if (!teleportVisual)
		{
			teleportVisual = GetComponent<EnemySnatcherTeleportVisual>();
		}
		if (!teleportVisual)
		{
			teleportVisual = base.gameObject.AddComponent<EnemySnatcherTeleportVisual>();
		}
		teleportVisual.Setup(this, poseAnimator, walkSystem);
	}

	internal bool TeleportVisualActive()
	{
		if (!teleportVisual)
		{
			TeleportVisualResolve();
		}
		if ((bool)teleportVisual)
		{
			return teleportVisual.Active;
		}
		return false;
	}

	internal void TeleportSpawnIn(float _time)
	{
		TeleportVisualResolve();
		if ((bool)teleportVisual)
		{
			teleportVisual.SpawnIn(_time);
		}
	}

	internal void TeleportOut(float _time)
	{
		TeleportVisualResolve();
		if ((bool)teleportVisual)
		{
			teleportVisual.TeleportOut(_time);
		}
	}
}
