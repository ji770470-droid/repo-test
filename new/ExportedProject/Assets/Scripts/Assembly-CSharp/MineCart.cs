using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class MineCart : MonoBehaviour
{
	public enum State
	{
		Idle = 0,
		Forward = 1,
		Backward = 2,
		Brake = 3
	}

	public enum DefaultDirection
	{
		Forward = 0,
		Backward = 1
	}

	private enum Squeak
	{
		None = 0,
		StartSlow = 1,
		StartQuick = 2,
		StopSlow = 3,
		StopQuick = 4
	}

	public enum PanelVisualState
	{
		Idle = 0,
		Go = 1,
		Stop = 2
	}

	public enum ImpactType
	{
		None = 0,
		Small = 1,
		Medium = 2,
		Big = 3
	}

	private enum LogicCullingState
	{
		Culled = 0,
		Active = 1
	}

	private enum DefaultDriveState
	{
		Waiting = 0,
		Active = 1,
		Cancelled = 2
	}

	[Serializable]
	public class ImpactSide
	{
		public List<HurtCollider> hurtCollidersSmall = new List<HurtCollider>();

		public List<HurtCollider> hurtCollidersMedium = new List<HurtCollider>();

		public List<HurtCollider> hurtCollidersBig = new List<HurtCollider>();

		public ParticleSystem impactParticlesSmall;

		public ParticleSystem impactParticlesMedium;

		public ParticleSystem impactParticlesBig;

		internal float hurtColliderSmallTimer;

		internal float hurtColliderMediumTimer;

		internal float hurtColliderBigTimer;
	}

	[Serializable]
	public class PanelVisual
	{
		public MeshRenderer buttonMesh;

		public Transform buttonTransform;

		public Light light;

		internal Material buttonMaterial;

		internal PanelVisualState currentVisual;

		internal Color colorFrom;

		internal Color colorTo;

		internal float brightnessFrom;

		internal float brightnessTo;

		internal AnimationCurve transitionCurve;

		internal float transitionTimer;

		internal Color appliedColor;

		internal float appliedBrightness;

		internal Vector3 buttonRestPosition;

		internal float pressTimer;
	}

	[Serializable]
	public class WheelSpark
	{
		public ParticleSystem sparkParticles;

		public Light sparkLight;

		internal float activeTimer;

		internal float envelope;

		internal float flickerSeed;

		internal bool emitting;
	}

	private static readonly int emissionColorID = Shader.PropertyToID("_EmissionColor");

	public State currentState;

	public float stateTimer;

	public float stateTimerMax;

	private bool stateStart;

	private LogicCullingState logicCullingState = LogicCullingState.Active;

	private float logicActiveTimer;

	private int logicCullingCameraRevision;

	private ParticleSystem[] logicCullingParticles;

	private const float logicCullingDistanceMargin = 5f;

	private const float logicCullingActiveHysteresis = 2f;

	private const float logicCullingCheckFrequency = 15f;

	private const float logicActiveRefreshTime = 0.2f;

	private DefaultDriveState defaultDriveState;

	private const float defaultDriveCheckFrequency = 5f;

	private PhotonView photonView;

	private Rigidbody rb;

	internal PhysGrabObject physGrabObject;

	internal FakeVelocities fakeVelocities;

	private SemiShipZone shipZone;

	public float driveAcceleration = 8f;

	public bool onByDefault;

	public float defaultDriveDistance = 10f;

	public DefaultDirection defaultDirection;

	public float driveMaxSpeed = 8f;

	public float driveUphillAssist = 1.5f;

	public float brakeDeceleration = 14f;

	public float brakeStopSpeed = 0.2f;

	[Tooltip("drive force multiplier when off the rails. low = wheels have no traction on the ground.")]
	public float offTrackDriveMultiplier = 0.08f;

	public PanelVisual forwardPanelVisual = new PanelVisual();

	public PanelVisual backwardPanelVisual = new PanelVisual();

	public float buttonEmissionBrightness = 1f;

	public float buttonPlopHeight = -0.01f;

	public float buttonPlopTime = 0.25f;

	public AnimationCurve buttonPlopCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

	public Color goColor = Color.green;

	public Color stopColor = Color.red;

	public float lightIntensityDefault = 1f;

	public float visualTransitionTime = 0.25f;

	public AnimationCurve curveRedToGreen = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	public AnimationCurve curveGreenToRed = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	public AnimationCurve curveToIdle = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	public WheelSpark forwardWheelSpark = new WheelSpark();

	public WheelSpark backwardWheelSpark = new WheelSpark();

	public WheelSpark leftWheelSpark = new WheelSpark();

	public WheelSpark rightWheelSpark = new WheelSpark();

	public float sparkAccelerationThreshold = 2f;

	[Tooltip("sideways acceleration from turning before the outer wheels spark. turn left = right wheels, turn right = left wheels.")]
	public float sparkTurnAccelerationThreshold = 6f;

	public float sparkLightIntensity = 3f;

	public float sparkFlickerAmount = 0.2f;

	public float sparkFlickerSpeed = 14f;

	public float sparkFadeInSpeed = 18f;

	public float sparkFadeOutSpeed = 10f;

	[Tooltip("hurt colliders and particles for one end of the cart. stays put on the cart... the side facing the travel direction fires in place.")]
	public ImpactSide impactSideFront = new ImpactSide();

	[Tooltip("same setup for the other end, since the cart drives both ways.")]
	public ImpactSide impactSideBack = new ImpactSide();

	[Tooltip("overlap box that catches enemies and players the cart plows into. local scale is the box size.")]
	public Transform enemyImpactBoxTransform;

	[Tooltip("visual mesh root that rattles on impact.")]
	public Transform impactShakeTransform;

	public float impactCooldown = 0.2f;

	public float impactTypeCooldown = 0.5f;

	[Tooltip("caps how fast the sampler believes the cart can go so physics glitches don't read as huge impacts.")]
	public float impactSpeedClamp = 25f;

	[Tooltip("skips impact detection while the cart points up or down a steep slope so downhill dips don't read as wall hits. this is the y of the forward vector.")]
	public float impactSlopeLimit = 0.15f;

	public float smallImpactThreshold = 3.5f;

	public float mediumImpactThreshold = 5.5f;

	public float bigImpactThreshold = 7.5f;

	public float smallImpactDistanceRequired = 1f;

	public float mediumImpactDistanceRequired = 2f;

	public float bigImpactDistanceRequired = 3f;

	[Tooltip("hits must be at least this far from the cart center along the velocity so cargo and riders in the basin don't count as things the cart plowed into.")]
	public float enemyImpactEdgeDistance = 0.8f;

	public float impactShakePositionStrength = 0.12f;

	public float impactShakeRotationStrength = 8f;

	[Tooltip("how long the mesh rattles after an impact. kept short on purpose.. a quick rattle, not the vehicle wobble.")]
	public float impactShakeTime = 0.2f;

	public float impactShakeSmallIntensity = 0.3f;

	public float impactShakeMediumIntensity = 0.6f;

	public float impactShakeBigIntensity = 1f;

	public float minecartHPMax = 100f;

	[Tooltip("hp left when the smoke kicks in.")]
	public float smokeHPThreshold = 30f;

	public float smallImpactHPLoss = 5f;

	public float mediumImpactHPLoss = 10f;

	public float bigImpactHPLoss = 20f;

	[Tooltip("how long the cart burns before it blows. rolled between these when hp hits 0.")]
	public float burnTimeMin = 3f;

	public float burnTimeMax = 6f;

	public ParticleSystem[] brokenSmokeParticles;

	public ParticleSystem[] brokenFireParticles;

	public Transform[] wheels;

	public Vector3 wheelSpinAxis = Vector3.right;

	public float wheelRadius = 0.3f;

	public float wheelRotationMultiplier = 5f;

	public float wheelSpeedSmoothSpeed = 8f;

	public float highSpeed = 8f;

	public float moveStartSpeed = 0.3f;

	public float moveStopSpeed = 0.15f;

	public float stopSqueakArmSpeed = 1.5f;

	public float quickStartAcceleration = 12f;

	public float quickStopDeceleration = 12f;

	public float accelerationSmoothSpeed = 10f;

	public bool alignToRail = true;

	[Tooltip("the track this cart follows. empty = use the nearest one.")]
	public MineCartRailTrack railTrack;

	public Transform railDetector;

	public LayerMask railMask = -1;

	public float railAlignSpring = 45f;

	public float railPitchFollowSpeed = 4f;

	public float railAlignDamping = 14f;

	public float railRedirectRate = 6f;

	public float railCenterSpring = 35f;

	public float railCenterDamping = 12f;

	public float railDownForce = 14f;

	public float railSpeedReference = 8f;

	public float railAlignSpeedMultiplier = 1.6f;

	public float railDownForceSpeedMultiplier = 2.5f;

	public float railDetectTime = 0.15f;

	public float railDetectIntervalSlow = 0.1f;

	public float railDetectIntervalFast;

	public float railGripMaxDistance = 1.5f;

	public float railGripFalloffStart = 0.4f;

	[Tooltip("height above/below the rail where grip starts tapering off. measured along the rail's up so slopes behave.")]
	public float railGripVerticalFalloffStart = 2f;

	[Tooltip("height where grip is fully gone. past this the cart ignores the track entirely.")]
	public float railGripVerticalMaxDistance = 6f;

	[Tooltip("off the rails, resist sideways sliding so the cart only rolls forward and back like the wheels are gripping.")]
	public bool wheelFriction = true;

	[Tooltip("trigger box at wheel level that reports when the wheels are on the ground. leave empty to fall back to a downward raycast.")]
	public MineCartGrounded groundedTrigger;

	public float wheelLateralGrip = 30f;

	public float wheelGroundCheckDistance = 0.6f;

	public float railControlRenewTime = 0.25f;

	public float railControlDecaySpeed = 8f;

	public float soundVolume = 1f;

	public float railClonkSoundCooldown = 0.2f;

	public float squeakSoundCooldown = 0.5f;

	public float buttonSoundCooldown = 0.2f;

	public float impactSoundCooldown = 0.2f;

	public Sound wheelLoop;

	public float wheelLoopMinPitch = 0.9f;

	public float wheelLoopMaxPitch = 1.4f;

	public float wheelLoopMinVolume = 0.1f;

	public float wheelLoopFadeInSpeed = 2f;

	public float wheelLoopFadeOutSpeed = 2f;

	public Sound wheelSqueakLoop;

	public float wheelSqueakLoopFadeInSpeed = 8f;

	public float wheelSqueakLoopFadeOutSpeed = 6f;

	public float wheelSqueakLoopHoldTime = 0.2f;

	[Tooltip("one-shot rail joint clonk while on the track. plays every railClonkDistance meters, so faster cart = faster clonks like an old train.")]
	public Sound railClonk;

	[Tooltip("meters of track between clonks. old rail joint spacing.")]
	public float railClonkDistance = 2f;

	[Tooltip("clonk volume at a crawl. scales up to full volume at highSpeed.")]
	public float railClonkMinVolume = 0.4f;

	public Sound startSqueakSlow;

	public Sound startSqueakQuick;

	public Sound stopSqueakSlow;

	public Sound stopSqueakQuick;

	public Sound buttonPress;

	public Sound impactSoundSmall;

	public Sound impactSoundMedium;

	public Sound impactSoundBig;

	public Sound entityHitSoundSmall;

	public Sound entityHitSoundMedium;

	public Sound entityHitSoundBig;

	public Sound entityHitSoundBigGlobal;

	public float entityHitSoundCooldown = 0.5f;

	public Sound fireLoopSound;

	private float wheelForwardSpeedSmoothed;

	private float sparkLastForwardSpeed;

	private float sparkForwardAcceleration;

	private Vector3 sparkLastForwardFlat;

	private float sparkTurnAcceleration;

	private float lastSpeedTracked;

	private float lastSpeedSampleTime;

	private float accelerationSampled;

	private float accelerationSmoothed;

	private bool stopSqueakArmed;

	private bool isRolling;

	private float railClonkDistanceAccumulated;

	private bool lastDriveForward;

	private float[] impactVelocityHistory;

	private Vector3[] impactVelocityDirectionHistory;

	private int impactHistoryIndex;

	private int impactHistorySampleCount;

	private ImpactType lastDetectedImpact;

	private Vector3 velocityBeforeImpact;

	private float impactStartupTimer;

	private float impactCooldownTimer;

	private float impactCooldownSmallTimer;

	private float impactCooldownMediumTimer;

	private float impactCooldownBigTimer;

	private float distanceTraveledAtSmallSpeed;

	private float distanceTraveledAtMediumSpeed;

	private float distanceTraveledAtBigSpeed;

	private Vector3 lastPositionForDistanceTracking;

	private float enemyImpactFreezeCooldown;

	private float wheelSqueakLoopTimer;

	private float railClonkSoundTimer;

	private float squeakSoundTimer;

	private float squeakSoundDispatchTimer;

	private float buttonSoundTimer;

	private float buttonSoundDispatchTimer;

	private float impactSoundTimer;

	private float entityHitSoundTimer;

	private float entityHitSoundDispatchTimer;

	internal float minecartHP;

	private bool smokeStarted;

	private bool burning;

	private bool exploded;

	private float burnTimer;

	private ParticleScriptExplosion particleScriptExplosion;

	private float impactShakeIntensity;

	private float impactShakeTimer;

	private Vector3 impactShakeRestPosition;

	private Quaternion impactShakeRestRotation;

	private int impactLayerMaskEnemyPlayer;

	private int impactLayerMaskPhysGrabObject;

	private Vector3 railTangent;

	private Vector3 railUp;

	private Vector3 railCenter;

	private float railPitch;

	private float railTimer;

	private float railDetectCooldown;

	private float railControlStrength;

	private float railControlTimer;

	private bool onTrackSynced;

	private bool onTrackLastSent;

	private void Awake()
	{
		photonView = GetComponent<PhotonView>();
		rb = GetComponent<Rigidbody>();
		physGrabObject = GetComponent<PhysGrabObject>();
		fakeVelocities = GetComponent<FakeVelocities>();
		shipZone = GetComponentInChildren<SemiShipZone>();
		particleScriptExplosion = GetComponent<ParticleScriptExplosion>();
		logicCullingParticles = GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		LoopSoundPrioritySet(wheelLoop);
		LoopSoundPrioritySet(wheelSqueakLoop);
		LoopSoundPrioritySet(fireLoopSound);
		if (!railTrack)
		{
			railTrack = GetComponentInParent<MineCartRailTrack>();
		}
	}

	private void Start()
	{
		if (onByDefault && !railTrack)
		{
			railTrack = FindNearestRailTrack();
		}
		SetState(State.Idle);
		PanelVisualInit(forwardPanelVisual);
		PanelVisualInit(backwardPanelVisual);
		SparkInit(forwardWheelSpark, 0f);
		SparkInit(backwardWheelSpark, 137.3f);
		SparkInit(leftWheelSpark, 271.9f);
		SparkInit(rightWheelSpark, 419.7f);
		ImpactInit();
		minecartHP = minecartHPMax;
		LogicCullingDistanceCheck();
		LogicCullingStateTick();
	}

	private void Update()
	{
		SoundCooldownsTick();
		LogicCullingTick();
		if (logicCullingState != LogicCullingState.Culled)
		{
			StateMachine();
			WheelRotationLogic();
			WheelLoopLogic();
			RailClonkLogic();
			MotionSqueakLogic();
			SparkLogic();
			SqueakLoopLogic();
			PanelVisualLogic();
			ImpactCooldownsTick();
			ImpactDetectLogic();
			ImpactDistanceTrackLogic();
			EnemyImpactBoxLogic();
			HurtColliderTick();
			ImpactShakeTick();
			BurnTick();
			FireLoopLogic();
		}
	}

	private void OnDisable()
	{
		LoopSoundsStop();
		logicActiveTimer = 0f;
		logicCullingCameraRevision = -1;
	}

	private void OnDestroy()
	{
		ParticleReleaseChildren(base.transform);
	}

	private void FixedUpdate()
	{
		if (logicCullingState != LogicCullingState.Culled)
		{
			DriveTick();
			RailDetectLogic();
			RailAlignTick();
			RailControlTick();
			OnTrackSyncLogic();
			WheelFrictionTick();
		}
	}

	private void OnCollisionEnter(Collision _collision)
	{
		if (logicCullingState != LogicCullingState.Culled && (bool)shipZone)
		{
			shipZone.ShipCollision(_collision);
		}
	}

	private void OnCollisionStay(Collision _collision)
	{
		if (logicCullingState != LogicCullingState.Culled && (bool)shipZone)
		{
			shipZone.ShipCollision(_collision);
		}
	}

	private void LogicCullingTick()
	{
		if (logicActiveTimer > 0f)
		{
			logicActiveTimer = Mathf.Max(0f, logicActiveTimer - Time.deltaTime);
		}
		if (SemiFunc.PlayerCameraRevisionChanged(ref logicCullingCameraRevision) || SemiFunc.PerSecond(15f, this))
		{
			LogicCullingDistanceCheck();
		}
		DefaultDriveTick();
		LogicCullingStateTick();
	}

	private void LogicCullingDistanceCheck()
	{
		float num = 5f;
		if (logicCullingState != LogicCullingState.Culled)
		{
			num += 2f;
		}
		if (SemiFunc.InPlayerCameraAny(base.transform.position, num))
		{
			LogicCullingOverride();
		}
		else
		{
			logicActiveTimer = 0f;
		}
	}

	private void LogicCullingOverride(float _time = 0.2f)
	{
		logicActiveTimer = Mathf.Max(logicActiveTimer, _time);
	}

	private void LogicCullingStateTick()
	{
		if (logicActiveTimer > 0f)
		{
			LogicCullingStateSet(LogicCullingState.Active);
		}
		else
		{
			LogicCullingStateSet(LogicCullingState.Culled);
		}
	}

	private void LogicCullingStateSet(LogicCullingState _newState)
	{
		if (_newState != logicCullingState)
		{
			logicCullingState = _newState;
			if (logicCullingState == LogicCullingState.Active)
			{
				LogicCullingWake();
			}
			else
			{
				LogicCullingSleep();
			}
		}
	}

	private void LogicCullingSleep()
	{
		LoopSoundsStop();
		SparkReset(forwardWheelSpark);
		SparkReset(backwardWheelSpark);
		SparkReset(leftWheelSpark);
		SparkReset(rightWheelSpark);
		HurtColliderReset(impactSideFront);
		HurtColliderReset(impactSideBack);
		ImpactParticleReset(impactSideFront);
		ImpactParticleReset(impactSideBack);
		impactShakeTimer = 0f;
		impactShakeIntensity = 0f;
		if ((bool)impactShakeTransform)
		{
			impactShakeTransform.localPosition = impactShakeRestPosition;
			impactShakeTransform.localRotation = impactShakeRestRotation;
		}
		ParticleStop(logicCullingParticles);
	}

	private void LogicCullingWake()
	{
		Vector3 lhs = (rb ? rb.linearVelocity : Vector3.zero);
		if ((bool)fakeVelocities)
		{
			lhs = fakeVelocities.velocity;
		}
		float magnitude = lhs.magnitude;
		sparkLastForwardSpeed = (wheelForwardSpeedSmoothed = Vector3.Dot(lhs, base.transform.forward));
		sparkLastForwardFlat = base.transform.forward;
		sparkLastForwardFlat.y = 0f;
		sparkForwardAcceleration = 0f;
		sparkTurnAcceleration = 0f;
		lastSpeedTracked = magnitude;
		lastSpeedSampleTime = Time.time;
		accelerationSampled = 0f;
		accelerationSmoothed = 0f;
		isRolling = magnitude >= moveStartSpeed;
		stopSqueakArmed = magnitude >= stopSqueakArmSpeed;
		railClonkDistanceAccumulated = 0f;
		lastPositionForDistanceTracking = base.transform.position;
		distanceTraveledAtSmallSpeed = 0f;
		distanceTraveledAtMediumSpeed = 0f;
		distanceTraveledAtBigSpeed = 0f;
		impactHistoryIndex = 0;
		impactHistorySampleCount = 0;
		lastDetectedImpact = ImpactType.None;
		velocityBeforeImpact = Vector3.zero;
		railTimer = 0f;
		railDetectCooldown = 0f;
		railControlStrength = 0f;
		railControlTimer = 0f;
		ParticleStop(logicCullingParticles);
		ParticleResume(brokenSmokeParticles, smokeStarted && !exploded);
		ParticleResume(brokenFireParticles, burning && !exploded);
	}

	private void ParticleStop(ParticleSystem[] _particles)
	{
		if (_particles == null)
		{
			return;
		}
		foreach (ParticleSystem particleSystem in _particles)
		{
			if ((bool)particleSystem)
			{
				particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			}
		}
	}

	private void ParticleResume(ParticleSystem[] _particles, bool _active)
	{
		if (!_active || _particles == null)
		{
			return;
		}
		foreach (ParticleSystem particleSystem in _particles)
		{
			if ((bool)particleSystem)
			{
				particleSystem.Play(withChildren: true);
			}
		}
	}

	private void StateIdle()
	{
		if (stateStart)
		{
			stateStart = false;
		}
	}

	private void StateForward()
	{
		if (stateStart)
		{
			stateStart = false;
		}
	}

	private void StateBackward()
	{
		if (stateStart)
		{
			stateStart = false;
		}
	}

	private void StateBrake()
	{
		if (stateStart)
		{
			stateStart = false;
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)fakeVelocities && fakeVelocities.velocity.magnitude <= brakeStopSpeed)
		{
			SetState(State.Idle);
		}
	}

	private void StateMachine()
	{
		switch (currentState)
		{
		case State.Idle:
			StateIdle();
			break;
		case State.Forward:
			StateForward();
			break;
		case State.Backward:
			StateBackward();
			break;
		case State.Brake:
			StateBrake();
			break;
		}
	}

	private void DefaultDriveTick()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && onByDefault && (bool)LevelGenerator.Instance && LevelGenerator.Instance.Generated)
		{
			DefaultDriveStateMachine();
		}
	}

	private void DefaultDriveStateMachine()
	{
		DefaultDriveState defaultDriveState = this.defaultDriveState;
		if (defaultDriveState != DefaultDriveState.Waiting)
		{
			_ = defaultDriveState - 1;
			_ = 1;
		}
		else
		{
			StateDefaultDriveWaiting();
		}
	}

	private void StateDefaultDriveWaiting()
	{
		if (SemiFunc.PerSecond(5f, this) && DefaultDrivePlayerNearby())
		{
			DefaultDriveStart();
		}
	}

	private bool DefaultDrivePlayerNearby()
	{
		float num = Mathf.Max(0f, defaultDriveDistance);
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if ((bool)item && !item.isDisabled && !item.deadSet && !item.spectating && (item.transform.position - base.transform.position).sqrMagnitude <= num * num)
			{
				return true;
			}
		}
		return false;
	}

	private void DefaultDriveStart()
	{
		if (onByDefault && defaultDriveState == DefaultDriveState.Waiting && SemiFunc.IsMasterClientOrSingleplayer() && (!SemiFunc.IsMultiplayer() || (bool)photonView))
		{
			State state = ((defaultDirection == DefaultDirection.Forward) ? State.Forward : State.Backward);
			DefaultDriveStateApply(DefaultDriveState.Active, state);
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("DefaultDriveStateRPC", RpcTarget.Others, 1, (int)state);
			}
		}
	}

	private void DefaultDriveStateApply(DefaultDriveState _defaultDriveState, State _state)
	{
		defaultDriveState = _defaultDriveState;
		stateStart = true;
		currentState = _state;
		if (defaultDriveState == DefaultDriveState.Active && (currentState == State.Forward || currentState == State.Backward))
		{
			LogicCullingOverride(0.5f);
			LogicCullingStateTick();
		}
	}

	private void DefaultDriveCancel()
	{
		if (defaultDriveState != DefaultDriveState.Cancelled)
		{
			defaultDriveState = DefaultDriveState.Cancelled;
		}
	}

	public void ForwardPanelGrabbed()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			LogicCullingOverride(0.5f);
			LogicCullingStateTick();
			ButtonPressDispatch(0);
			if (currentState == State.Forward)
			{
				SetState(State.Brake, _defaultDriveCancel: true);
			}
			else
			{
				SetState(State.Forward, _defaultDriveCancel: true);
			}
		}
	}

	public void BackwardPanelGrabbed()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			LogicCullingOverride(0.5f);
			LogicCullingStateTick();
			ButtonPressDispatch(1);
			if (currentState == State.Backward)
			{
				SetState(State.Brake, _defaultDriveCancel: true);
			}
			else
			{
				SetState(State.Backward, _defaultDriveCancel: true);
			}
		}
	}

	private void DriveTick()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		float num = Vector3.Dot(rb.linearVelocity, base.transform.forward);
		if (currentState == State.Forward && num < driveMaxSpeed)
		{
			ApplyDriveForce(base.transform.forward);
		}
		if (currentState == State.Backward && num > 0f - driveMaxSpeed)
		{
			ApplyDriveForce(-base.transform.forward);
		}
		if (currentState == State.Brake)
		{
			Vector3 vector = Vector3.Project(rb.linearVelocity, base.transform.forward);
			if (vector.magnitude > brakeStopSpeed)
			{
				rb.AddForce(-vector.normalized * brakeDeceleration, ForceMode.Acceleration);
			}
		}
	}

	private void ApplyDriveForce(Vector3 _driveDirection)
	{
		rb.AddForce(_driveDirection * ((driveAcceleration + UphillAssist(_driveDirection)) * DriveTractionScale()), ForceMode.Acceleration);
	}

	private float DriveTractionScale()
	{
		return Mathf.Lerp(offTrackDriveMultiplier, 1f, railControlStrength);
	}

	private float UphillAssist(Vector3 _driveDirection)
	{
		float num = Vector3.Dot(Physics.gravity, _driveDirection);
		if (num >= 0f)
		{
			return 0f;
		}
		return (0f - num) * driveUphillAssist;
	}

	private void SetState(State _newState, bool _defaultDriveCancel = false)
	{
		if ((_newState != currentState || _defaultDriveCancel) && SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (_defaultDriveCancel)
			{
				DefaultDriveCancel();
			}
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SetStateRPC", RpcTarget.All, (int)_newState, _defaultDriveCancel);
			}
			else
			{
				SetStateRPC((int)_newState, _defaultDriveCancel);
			}
		}
	}

	private void WheelRotationLogic()
	{
		if (!fakeVelocities || wheels == null || wheels.Length == 0)
		{
			return;
		}
		float num = MathF.PI * 2f * wheelRadius;
		if (!(num <= 0f))
		{
			float z = base.transform.InverseTransformDirection(fakeVelocities.velocity).z;
			float t = 1f - Mathf.Exp((0f - wheelSpeedSmoothSpeed) * Time.deltaTime);
			wheelForwardSpeedSmoothed = Mathf.Lerp(wheelForwardSpeedSmoothed, z, t);
			float num2 = wheelForwardSpeedSmoothed / num * 360f * wheelRotationMultiplier * Time.deltaTime;
			Transform[] array = wheels;
			foreach (Transform obj in array)
			{
				obj.Rotate(angle: num2 * Mathf.Sign(Vector3.Dot(obj.TransformDirection(wheelSpinAxis), base.transform.right)), axis: wheelSpinAxis, relativeTo: Space.Self);
			}
		}
	}

	private void WheelLoopLogic()
	{
		if ((bool)fakeVelocities)
		{
			float magnitude = fakeVelocities.velocity.magnitude;
			float t = Mathf.Clamp01(magnitude / highSpeed);
			float pitchMultiplier = Mathf.Lerp(wheelLoopMinPitch, wheelLoopMaxPitch, t);
			float volumeMultiplier = soundVolume * Mathf.Lerp(wheelLoopMinVolume, 1f, t);
			wheelLoop.PlayLoop(magnitude > moveStopSpeed, wheelLoopFadeInSpeed, wheelLoopFadeOutSpeed, pitchMultiplier, volumeMultiplier);
		}
	}

	private void RailClonkLogic()
	{
		if (!fakeVelocities || railClonkDistance <= 0f)
		{
			return;
		}
		if (!OnTrack())
		{
			railClonkDistanceAccumulated = 0f;
			return;
		}
		float magnitude = fakeVelocities.velocity.magnitude;
		if (!(magnitude <= moveStopSpeed))
		{
			railClonkDistanceAccumulated += magnitude * Time.deltaTime;
			if (!(railClonkDistanceAccumulated < railClonkDistance))
			{
				railClonkDistanceAccumulated %= railClonkDistance;
				RailClonkPlay(magnitude);
			}
		}
	}

	private void RailClonkPlay(float _speed)
	{
		if (!(railClonkSoundTimer > 0f))
		{
			railClonkSoundTimer = Mathf.Max(0.1f, railClonkSoundCooldown);
			float t = Mathf.Clamp01(_speed / highSpeed);
			float volumeMultiplier = soundVolume * Mathf.Lerp(railClonkMinVolume, 1f, t);
			railClonk.Play(base.transform, volumeMultiplier);
		}
	}

	private void MotionSqueakLogic()
	{
		if (!fakeVelocities || !SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		float magnitude = fakeVelocities.velocity.magnitude;
		SampleAcceleration(magnitude);
		if (magnitude >= stopSqueakArmSpeed)
		{
			stopSqueakArmed = true;
		}
		if (!isRolling && magnitude >= moveStartSpeed)
		{
			isRolling = true;
			Squeak squeak = Squeak.StartSlow;
			if (accelerationSmoothed >= quickStartAcceleration)
			{
				squeak = Squeak.StartQuick;
			}
			PlaySqueakDispatch(squeak);
		}
		if (!isRolling || !(magnitude <= moveStopSpeed))
		{
			return;
		}
		isRolling = false;
		if (stopSqueakArmed)
		{
			Squeak squeak2 = Squeak.StopSlow;
			if (0f - accelerationSmoothed >= quickStopDeceleration)
			{
				squeak2 = Squeak.StopQuick;
			}
			PlaySqueakDispatch(squeak2);
		}
		stopSqueakArmed = false;
	}

	private void SampleAcceleration(float _speed)
	{
		if (_speed != lastSpeedTracked)
		{
			float num = Time.time - lastSpeedSampleTime;
			if (num > 0.0001f)
			{
				accelerationSampled = (_speed - lastSpeedTracked) / num;
			}
			lastSpeedTracked = _speed;
			lastSpeedSampleTime = Time.time;
		}
		float t = 1f - Mathf.Exp((0f - accelerationSmoothSpeed) * Time.deltaTime);
		accelerationSmoothed = Mathf.Lerp(accelerationSmoothed, accelerationSampled, t);
	}

	private void RailDetectLogic()
	{
		if (!alignToRail || !SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (railDetectCooldown > 0f)
		{
			railDetectCooldown -= Time.fixedDeltaTime;
			return;
		}
		railDetectCooldown = Mathf.Lerp(railDetectIntervalSlow, railDetectIntervalFast, RailSpeedNormalized());
		if (!railTrack)
		{
			railTrack = FindNearestRailTrack();
		}
		if ((bool)railTrack && railTrack.GetNearestFrame(base.transform.position, out var _position, out var _tangent, out var _up))
		{
			if (Vector3.Dot(_tangent, base.transform.forward) < 0f)
			{
				_tangent = -_tangent;
			}
			railTangent = _tangent;
			railUp = _up;
			railCenter = _position;
			railPitch = Mathf.Asin(Mathf.Clamp(_tangent.y, -1f, 1f));
			railTimer = railDetectTime;
		}
	}

	private MineCartRailTrack FindNearestRailTrack()
	{
		MineCartRailTrack[] array = UnityEngine.Object.FindObjectsByType<MineCartRailTrack>(FindObjectsSortMode.None);
		if (array.Length == 0)
		{
			return null;
		}
		MineCartRailTrack result = null;
		float num = float.MaxValue;
		MineCartRailTrack[] array2 = array;
		foreach (MineCartRailTrack mineCartRailTrack in array2)
		{
			float sqrMagnitude = (mineCartRailTrack.transform.position - base.transform.position).sqrMagnitude;
			if (sqrMagnitude < num)
			{
				num = sqrMagnitude;
				result = mineCartRailTrack;
			}
		}
		return result;
	}

	private void RailAlignTick()
	{
		if (alignToRail && SemiFunc.IsMasterClientOrSingleplayer() && railTimer > 0f)
		{
			AlignToRail();
			railTimer -= Time.fixedDeltaTime;
			if ((bool)physGrabObject && (bool)physGrabObject.impactDetector)
			{
				physGrabObject.impactDetector.OverrideImpactAudioDisable(0.2f);
			}
		}
	}

	private void OverrideRailControl(float _strength)
	{
		railControlStrength = _strength;
		railControlTimer = railControlRenewTime;
	}

	private void RailControlTick()
	{
		if (railControlTimer <= 0f)
		{
			float t = 1f - Mathf.Exp((0f - railControlDecaySpeed) * Time.fixedDeltaTime);
			railControlStrength = Mathf.Lerp(railControlStrength, 0f, t);
		}
		if (railControlTimer > 0f)
		{
			railControlTimer -= Time.fixedDeltaTime;
		}
	}

	private void WheelFrictionTick()
	{
		if (wheelFriction && SemiFunc.IsMasterClientOrSingleplayer() && WheelsGrounded())
		{
			float num = 1f - railControlStrength;
			if (!(num <= 0.001f))
			{
				Vector3 right = base.transform.right;
				float num2 = Vector3.Dot(rb.linearVelocity, right);
				rb.AddForce(-right * (num2 * wheelLateralGrip * num), ForceMode.Acceleration);
			}
		}
	}

	private bool WheelsGrounded()
	{
		if ((bool)groundedTrigger)
		{
			return groundedTrigger.Grounded;
		}
		return SemiFunc.OnGroundCheck(base.transform.position, wheelGroundCheckDistance, physGrabObject);
	}

	private bool OnTrack()
	{
		return onTrackSynced;
	}

	private void OnTrackSyncLogic()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			bool flag = railControlStrength > 0.5f;
			if (flag != onTrackLastSent)
			{
				onTrackLastSent = flag;
				SetOnTrackDispatch(flag);
			}
		}
	}

	private void SetOnTrackDispatch(bool _onTrack)
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("SetOnTrackRPC", RpcTarget.All, _onTrack);
		}
		else
		{
			SetOnTrackRPC(_onTrack);
		}
	}

	private void AlignToRail()
	{
		Vector3 vector = railTangent;
		if (Vector3.Dot(vector, base.transform.forward) < 0f)
		{
			vector = -vector;
		}
		float num = RailLateralDistance(vector);
		if (num > railGripMaxDistance)
		{
			return;
		}
		float num2 = RailVerticalDistance();
		if (!(num2 > railGripVerticalMaxDistance))
		{
			float num3 = 1f;
			if (num > railGripFalloffStart)
			{
				num3 = 1f - Mathf.InverseLerp(railGripFalloffStart, railGripMaxDistance, num);
			}
			if (num2 > railGripVerticalFalloffStart)
			{
				num3 *= 1f - Mathf.InverseLerp(railGripVerticalFalloffStart, railGripVerticalMaxDistance, num2);
			}
			OverrideRailControl(num3);
			float num4 = RailAlignScale() * num3;
			Quaternion targetRotation = RailTargetRotation(vector);
			SemiFunc.PhysFollowRotationTorque(rb, targetRotation, railAlignSpring * num4, railAlignDamping);
			RedirectVelocityToRail(vector, num4);
			RailCenterPull(vector, num3);
			rb.AddForce(-railUp * railDownForce * RailDownForceScale() * num3, ForceMode.Acceleration);
		}
	}

	private float RailLateralDistance(Vector3 _tangent)
	{
		Vector3 rhs = Vector3.Cross(_tangent, Vector3.up);
		if (rhs.sqrMagnitude < 1E-06f)
		{
			return 0f;
		}
		rhs.Normalize();
		return Mathf.Abs(Vector3.Dot(base.transform.position - railCenter, rhs));
	}

	private float RailVerticalDistance()
	{
		Vector3 up = railUp;
		if (up.sqrMagnitude < 1E-06f)
		{
			up = Vector3.up;
		}
		return Mathf.Abs(Vector3.Dot(base.transform.position - railCenter, up));
	}

	private Quaternion RailTargetRotation(Vector3 _tangent)
	{
		Vector3 vector = new Vector3(_tangent.x, 0f, _tangent.z);
		if (vector.sqrMagnitude < 1E-06f)
		{
			return rb.rotation;
		}
		vector.Normalize();
		float f = Mathf.Lerp(Mathf.Asin(Mathf.Clamp(base.transform.forward.y, -1f, 1f)), t: 1f - Mathf.Exp((0f - railPitchFollowSpeed) * Time.fixedDeltaTime), b: railPitch);
		return Quaternion.LookRotation(vector * Mathf.Cos(f) + Vector3.up * Mathf.Sin(f), Vector3.up);
	}

	private void RailCenterPull(Vector3 _tangent, float _grip)
	{
		Vector3 vector = Vector3.Cross(_tangent, Vector3.up);
		if (!(vector.sqrMagnitude < 1E-06f))
		{
			vector.Normalize();
			float num = Vector3.Dot(base.transform.position - railCenter, vector);
			float num2 = Vector3.Dot(rb.linearVelocity, vector);
			float num3 = ((0f - num) * railCenterSpring - num2 * railCenterDamping) * _grip;
			rb.AddForce(vector * num3, ForceMode.Acceleration);
		}
	}

	private void RedirectVelocityToRail(Vector3 _tangent, float _alignScale)
	{
		Vector3 linearVelocity = rb.linearVelocity;
		float magnitude = linearVelocity.magnitude;
		if (!(magnitude < 0.01f))
		{
			float num = ((Vector3.Dot(linearVelocity, _tangent) < 0f) ? (-1f) : 1f);
			Vector3 target = _tangent * (magnitude * num);
			float maxRadiansDelta = railRedirectRate * _alignScale * Time.fixedDeltaTime;
			rb.linearVelocity = Vector3.RotateTowards(linearVelocity, target, maxRadiansDelta, 0f);
		}
	}

	private float RailAlignScale()
	{
		return Mathf.Lerp(1f, railAlignSpeedMultiplier, RailSpeedNormalized());
	}

	private float RailDownForceScale()
	{
		return Mathf.Lerp(1f, railDownForceSpeedMultiplier, RailSpeedNormalized());
	}

	private float RailSpeedNormalized()
	{
		if (railSpeedReference <= 0f)
		{
			return 0f;
		}
		return Mathf.Clamp01(rb.linearVelocity.magnitude / railSpeedReference);
	}

	private void PlaySqueakDispatch(Squeak _squeak)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && _squeak != Squeak.None && !(squeakSoundDispatchTimer > 0f))
		{
			squeakSoundDispatchTimer = Mathf.Max(0.1f, squeakSoundCooldown);
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("PlaySqueakRPC", RpcTarget.All, (int)_squeak);
			}
			else
			{
				PlaySqueakRPC((int)_squeak);
			}
		}
	}

	private void PlaySqueak(Squeak _squeak)
	{
		if (base.isActiveAndEnabled && logicCullingState != LogicCullingState.Culled && _squeak >= Squeak.StartSlow && _squeak <= Squeak.StopQuick && !(squeakSoundTimer > 0f))
		{
			squeakSoundTimer = Mathf.Max(0.1f, squeakSoundCooldown);
			switch (_squeak)
			{
			case Squeak.StartSlow:
				startSqueakSlow.Play(base.transform, soundVolume);
				break;
			case Squeak.StartQuick:
				startSqueakQuick.Play(base.transform, soundVolume);
				break;
			case Squeak.StopSlow:
				stopSqueakSlow.Play(base.transform, soundVolume);
				break;
			case Squeak.StopQuick:
				stopSqueakQuick.Play(base.transform, soundVolume);
				break;
			}
		}
	}

	private void LoopSoundPrioritySet(Sound _sound)
	{
		if (_sound != null && (bool)_sound.Source)
		{
			_sound.Source.priority = 256;
		}
	}

	private void LoopSoundsStop()
	{
		wheelSqueakLoopTimer = 0f;
		if (wheelLoop != null && (bool)wheelLoop.Source)
		{
			wheelLoop.Stop();
		}
		if (wheelSqueakLoop != null && (bool)wheelSqueakLoop.Source)
		{
			wheelSqueakLoop.Stop();
		}
		if (fireLoopSound != null && (bool)fireLoopSound.Source)
		{
			fireLoopSound.Stop();
		}
	}

	private void SoundCooldownsTick()
	{
		if (railClonkSoundTimer > 0f)
		{
			railClonkSoundTimer = Mathf.Max(0f, railClonkSoundTimer - Time.deltaTime);
		}
		if (squeakSoundTimer > 0f)
		{
			squeakSoundTimer = Mathf.Max(0f, squeakSoundTimer - Time.deltaTime);
		}
		if (squeakSoundDispatchTimer > 0f)
		{
			squeakSoundDispatchTimer = Mathf.Max(0f, squeakSoundDispatchTimer - Time.deltaTime);
		}
		if (buttonSoundTimer > 0f)
		{
			buttonSoundTimer = Mathf.Max(0f, buttonSoundTimer - Time.deltaTime);
		}
		if (buttonSoundDispatchTimer > 0f)
		{
			buttonSoundDispatchTimer = Mathf.Max(0f, buttonSoundDispatchTimer - Time.deltaTime);
		}
		if (impactSoundTimer > 0f)
		{
			impactSoundTimer = Mathf.Max(0f, impactSoundTimer - Time.deltaTime);
		}
		if (entityHitSoundTimer > 0f)
		{
			entityHitSoundTimer = Mathf.Max(0f, entityHitSoundTimer - Time.deltaTime);
		}
		if (entityHitSoundDispatchTimer > 0f)
		{
			entityHitSoundDispatchTimer = Mathf.Max(0f, entityHitSoundDispatchTimer - Time.deltaTime);
		}
	}

	private void ImpactSoundPlay(Sound _sound, Vector3 _position)
	{
		if (!(impactSoundTimer > 0f))
		{
			impactSoundTimer = Mathf.Max(0.1f, impactSoundCooldown);
			_sound.Play(_position, soundVolume);
		}
	}

	private void PanelVisualLogic()
	{
		if (currentState == State.Forward)
		{
			lastDriveForward = true;
		}
		if (currentState == State.Backward)
		{
			lastDriveForward = false;
		}
		PanelVisualState newVisual = PanelVisualState.Idle;
		PanelVisualState newVisual2 = PanelVisualState.Idle;
		if (currentState == State.Forward)
		{
			newVisual = PanelVisualState.Go;
		}
		if (currentState == State.Backward)
		{
			newVisual2 = PanelVisualState.Go;
		}
		if (currentState == State.Brake)
		{
			if (lastDriveForward)
			{
				newVisual = PanelVisualState.Stop;
			}
			else
			{
				newVisual2 = PanelVisualState.Stop;
			}
		}
		PanelVisualSet(forwardPanelVisual, newVisual);
		PanelVisualSet(backwardPanelVisual, newVisual2);
		PanelVisualTick(forwardPanelVisual);
		PanelVisualTick(backwardPanelVisual);
		PanelPlopTick(forwardPanelVisual);
		PanelPlopTick(backwardPanelVisual);
	}

	private void PanelVisualInit(PanelVisual _panel)
	{
		_panel.currentVisual = PanelVisualState.Idle;
		_panel.transitionTimer = visualTransitionTime;
		_panel.pressTimer = buttonPlopTime;
		_panel.colorFrom = stopColor;
		_panel.colorTo = stopColor;
		_panel.brightnessFrom = 0f;
		_panel.brightnessTo = 0f;
		_panel.transitionCurve = curveToIdle;
		if ((bool)_panel.buttonMesh)
		{
			_panel.buttonMaterial = _panel.buttonMesh.material;
		}
		if ((bool)_panel.buttonTransform)
		{
			_panel.buttonRestPosition = _panel.buttonTransform.localPosition;
		}
		ApplyPanelColor(_panel, stopColor, 0f);
	}

	private void PanelVisualSet(PanelVisual _panel, PanelVisualState _newVisual)
	{
		if (_newVisual != _panel.currentVisual)
		{
			PanelVisualState currentVisual = _panel.currentVisual;
			_panel.currentVisual = _newVisual;
			SetupPanelTransition(_panel, currentVisual, _newVisual);
		}
	}

	private void SetupPanelTransition(PanelVisual _panel, PanelVisualState _oldVisual, PanelVisualState _newVisual)
	{
		_panel.transitionTimer = 0f;
		_panel.colorFrom = _panel.appliedColor;
		_panel.brightnessFrom = _panel.appliedBrightness;
		Color color;
		switch (_newVisual)
		{
		case PanelVisualState.Idle:
			_panel.colorTo = _panel.appliedColor;
			_panel.brightnessTo = 0f;
			_panel.transitionCurve = curveToIdle;
			return;
		default:
			color = stopColor;
			break;
		case PanelVisualState.Go:
			color = goColor;
			break;
		}
		Color color2 = color;
		_panel.brightnessTo = 1f;
		if (_oldVisual == PanelVisualState.Idle)
		{
			_panel.colorFrom = color2;
			_panel.colorTo = color2;
			_panel.transitionCurve = curveToIdle;
		}
		else
		{
			_panel.colorTo = color2;
			_panel.transitionCurve = ((_newVisual == PanelVisualState.Go) ? curveRedToGreen : curveGreenToRed);
		}
	}

	private void PanelVisualTick(PanelVisual _panel)
	{
		if (_panel.transitionTimer < visualTransitionTime)
		{
			_panel.transitionTimer += Time.deltaTime;
		}
		float num = 1f;
		if (visualTransitionTime > 0f)
		{
			num = Mathf.Clamp01(_panel.transitionTimer / visualTransitionTime);
		}
		float t = num;
		if (_panel.transitionCurve != null)
		{
			t = _panel.transitionCurve.Evaluate(num);
		}
		Color color = Color.LerpUnclamped(_panel.colorFrom, _panel.colorTo, t);
		float brightness = Mathf.LerpUnclamped(_panel.brightnessFrom, _panel.brightnessTo, t);
		ApplyPanelColor(_panel, color, brightness);
	}

	private void ApplyPanelColor(PanelVisual _panel, Color _color, float _brightness)
	{
		_panel.appliedColor = _color;
		_panel.appliedBrightness = _brightness;
		if ((bool)_panel.light)
		{
			_panel.light.color = _color;
			_panel.light.intensity = _brightness * lightIntensityDefault;
		}
		if ((bool)_panel.buttonMaterial)
		{
			_panel.buttonMaterial.SetColor(emissionColorID, _color * (_brightness * buttonEmissionBrightness));
		}
	}

	private void PanelPlopTick(PanelVisual _panel)
	{
		if ((bool)_panel.buttonTransform)
		{
			if (_panel.pressTimer < buttonPlopTime)
			{
				_panel.pressTimer += Time.deltaTime;
			}
			float time = 1f;
			if (buttonPlopTime > 0f)
			{
				time = Mathf.Clamp01(_panel.pressTimer / buttonPlopTime);
			}
			float num = buttonPlopCurve.Evaluate(time) * buttonPlopHeight;
			_panel.buttonTransform.localPosition = _panel.buttonRestPosition + Vector3.up * num;
		}
	}

	private void ButtonPress(PanelVisual _panel)
	{
		_panel.pressTimer = 0f;
		if (base.isActiveAndEnabled && logicCullingState != LogicCullingState.Culled && !(buttonSoundTimer > 0f))
		{
			buttonSoundTimer = Mathf.Max(0.1f, buttonSoundCooldown);
			if ((bool)_panel.buttonTransform)
			{
				buttonPress.Play(_panel.buttonTransform, soundVolume);
			}
			else
			{
				buttonPress.Play(base.transform, soundVolume);
			}
		}
	}

	private void ButtonPressDispatch(int _panelIndex)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && !(buttonSoundDispatchTimer > 0f))
		{
			buttonSoundDispatchTimer = Mathf.Max(0.1f, buttonSoundCooldown);
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ButtonPressRPC", RpcTarget.All, _panelIndex);
			}
			else
			{
				ButtonPressRPC(_panelIndex);
			}
		}
	}

	private void SparkLogic()
	{
		if (!fakeVelocities)
		{
			return;
		}
		SparkAccelerationSample();
		SparkTurnSample();
		if (SparksAllowed())
		{
			if (sparkForwardAcceleration >= sparkAccelerationThreshold)
			{
				OverrideSpark(forwardWheelSpark);
			}
			if (sparkForwardAcceleration <= 0f - sparkAccelerationThreshold)
			{
				OverrideSpark(backwardWheelSpark);
			}
			if (sparkTurnAcceleration <= 0f - sparkTurnAccelerationThreshold)
			{
				OverrideSpark(rightWheelSpark);
			}
			if (sparkTurnAcceleration >= sparkTurnAccelerationThreshold)
			{
				OverrideSpark(leftWheelSpark);
			}
		}
		OverrideSparkTick(forwardWheelSpark);
		OverrideSparkTick(backwardWheelSpark);
		OverrideSparkTick(leftWheelSpark);
		OverrideSparkTick(rightWheelSpark);
	}

	private void SqueakLoopLogic()
	{
		wheelSqueakLoop.PlayLoop(wheelSqueakLoopTimer > 0f, wheelSqueakLoopFadeInSpeed, wheelSqueakLoopFadeOutSpeed, 1f, soundVolume);
		if (wheelSqueakLoopTimer > 0f)
		{
			wheelSqueakLoopTimer = Mathf.Max(0f, wheelSqueakLoopTimer - Time.deltaTime);
		}
	}

	private bool SparksAllowed()
	{
		if (!OnTrack())
		{
			return WheelsGrounded();
		}
		return true;
	}

	private void SparkAccelerationSample()
	{
		float num = Vector3.Dot(fakeVelocities.velocity, base.transform.forward);
		if (Time.deltaTime > 0.0001f)
		{
			float num2 = (num - sparkLastForwardSpeed) / Time.deltaTime;
			float t = 1f - Mathf.Exp((0f - accelerationSmoothSpeed) * Time.deltaTime);
			sparkForwardAcceleration = Mathf.Lerp(sparkForwardAcceleration, num2, t);
		}
		sparkLastForwardSpeed = num;
	}

	private void SparkTurnSample()
	{
		Vector3 forward = base.transform.forward;
		forward.y = 0f;
		if (Time.deltaTime > 0.0001f && forward.sqrMagnitude > 1E-06f && sparkLastForwardFlat.sqrMagnitude > 1E-06f)
		{
			float num = Vector3.SignedAngle(sparkLastForwardFlat, forward, Vector3.up) * (MathF.PI / 180f) / Time.deltaTime;
			float num2 = Vector3.Dot(fakeVelocities.velocity, base.transform.forward) * num;
			float t = 1f - Mathf.Exp((0f - accelerationSmoothSpeed) * Time.deltaTime);
			sparkTurnAcceleration = Mathf.Lerp(sparkTurnAcceleration, num2, t);
		}
		sparkLastForwardFlat = forward;
	}

	private void OverrideSpark(WheelSpark _spark)
	{
		_spark.activeTimer = 0.05f;
		wheelSqueakLoopTimer = Mathf.Max(0.05f, wheelSqueakLoopHoldTime);
	}

	private void OverrideSparkTick(WheelSpark _spark)
	{
		if (_spark.activeTimer <= 0f)
		{
			SparkVisualOff(_spark);
		}
		if (_spark.activeTimer > 0f)
		{
			SparkVisualOn(_spark);
			_spark.activeTimer -= Time.deltaTime;
		}
	}

	private void SparkVisualOn(WheelSpark _spark)
	{
		SparkEmissionSet(_spark, _emit: true);
		float t = 1f - Mathf.Exp((0f - sparkFadeInSpeed) * Time.deltaTime);
		_spark.envelope = Mathf.Lerp(_spark.envelope, 1f, t);
		SparkLightApply(_spark);
	}

	private void SparkVisualOff(WheelSpark _spark)
	{
		float t = 1f - Mathf.Exp((0f - sparkFadeOutSpeed) * Time.deltaTime);
		_spark.envelope = Mathf.Lerp(_spark.envelope, 0f, t);
		if (_spark.envelope < 0.01f)
		{
			_spark.envelope = 0f;
			SparkEmissionSet(_spark, _emit: false);
		}
		SparkLightApply(_spark);
	}

	private void SparkEmissionSet(WheelSpark _spark, bool _emit)
	{
		if (_spark.emitting == _emit)
		{
			return;
		}
		_spark.emitting = _emit;
		if ((bool)_spark.sparkParticles)
		{
			if (_emit)
			{
				_spark.sparkParticles.Play(withChildren: true);
			}
			else
			{
				_spark.sparkParticles.Stop(withChildren: true);
			}
		}
	}

	private void SparkLightApply(WheelSpark _spark)
	{
		if ((bool)_spark.sparkLight)
		{
			_spark.sparkLight.intensity = _spark.envelope * sparkLightIntensity * SparkFlickerGet(_spark);
		}
	}

	private float SparkFlickerGet(WheelSpark _spark)
	{
		float num = Time.time * sparkFlickerSpeed + _spark.flickerSeed;
		float num2 = (Mathf.PerlinNoise(num, 0f) * 0.6f + Mathf.PerlinNoise(num * 2.3f, 7.1f) * 0.3f + Mathf.PerlinNoise(num * 5.7f, 13.3f) * 0.1f - 0.5f) * 2f;
		return 1f + num2 * sparkFlickerAmount;
	}

	private void SparkInit(WheelSpark _spark, float _flickerSeed)
	{
		_spark.flickerSeed = _flickerSeed;
		_spark.envelope = 0f;
		_spark.emitting = false;
		if ((bool)_spark.sparkParticles)
		{
			_spark.sparkParticles.Stop(withChildren: true);
		}
		if ((bool)_spark.sparkLight)
		{
			_spark.sparkLight.intensity = 0f;
		}
	}

	private void SparkReset(WheelSpark _spark)
	{
		if (_spark != null)
		{
			_spark.activeTimer = 0f;
			_spark.envelope = 0f;
			_spark.emitting = false;
			if ((bool)_spark.sparkParticles)
			{
				_spark.sparkParticles.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			}
			if ((bool)_spark.sparkLight)
			{
				_spark.sparkLight.intensity = 0f;
			}
		}
	}

	private void ImpactParticleReset(ImpactSide _side)
	{
		if (_side != null)
		{
			if ((bool)_side.impactParticlesSmall)
			{
				_side.impactParticlesSmall.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			}
			if ((bool)_side.impactParticlesMedium)
			{
				_side.impactParticlesMedium.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			}
			if ((bool)_side.impactParticlesBig)
			{
				_side.impactParticlesBig.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			}
		}
	}

	private void ImpactInit()
	{
		impactLayerMaskEnemyPlayer = LayerMask.GetMask("Default", "Enemy", "Player");
		impactLayerMaskPhysGrabObject = LayerMask.GetMask("PhysGrabObject");
		int num = Mathf.CeilToInt(9f) + 1;
		impactVelocityHistory = new float[num];
		impactVelocityDirectionHistory = new Vector3[num];
		lastPositionForDistanceTracking = base.transform.position;
		if ((bool)impactShakeTransform)
		{
			impactShakeRestPosition = impactShakeTransform.localPosition;
			impactShakeRestRotation = impactShakeTransform.localRotation;
		}
	}

	private void ImpactCooldownsTick()
	{
		if (impactCooldownTimer > 0f)
		{
			impactCooldownTimer -= Time.deltaTime;
		}
		if (impactCooldownSmallTimer > 0f)
		{
			impactCooldownSmallTimer -= Time.deltaTime;
		}
		if (impactCooldownMediumTimer > 0f)
		{
			impactCooldownMediumTimer -= Time.deltaTime;
		}
		if (impactCooldownBigTimer > 0f)
		{
			impactCooldownBigTimer -= Time.deltaTime;
		}
		if (enemyImpactFreezeCooldown > 0f)
		{
			enemyImpactFreezeCooldown -= Time.deltaTime;
		}
	}

	private void ImpactDistanceTrackLogic()
	{
		if ((bool)fakeVelocities)
		{
			Vector3 velocity = fakeVelocities.velocity;
			velocity.y = 0f;
			float magnitude = velocity.magnitude;
			Vector3 position = base.transform.position;
			float num = Vector3.Distance(position, lastPositionForDistanceTracking);
			lastPositionForDistanceTracking = position;
			if (magnitude >= bigImpactThreshold)
			{
				distanceTraveledAtBigSpeed += num;
				distanceTraveledAtMediumSpeed += num;
				distanceTraveledAtSmallSpeed += num;
			}
			else if (magnitude >= mediumImpactThreshold)
			{
				distanceTraveledAtBigSpeed = 0f;
				distanceTraveledAtMediumSpeed += num;
				distanceTraveledAtSmallSpeed += num;
			}
			else if (magnitude >= smallImpactThreshold)
			{
				distanceTraveledAtBigSpeed = 0f;
				distanceTraveledAtMediumSpeed = 0f;
				distanceTraveledAtSmallSpeed += num;
			}
			else
			{
				distanceTraveledAtBigSpeed = 0f;
				distanceTraveledAtMediumSpeed = 0f;
				distanceTraveledAtSmallSpeed = 0f;
			}
		}
	}

	private ImpactType GetAllowedImpactType(float _speed)
	{
		if (_speed >= bigImpactThreshold && distanceTraveledAtBigSpeed >= bigImpactDistanceRequired)
		{
			return ImpactType.Big;
		}
		if (_speed >= mediumImpactThreshold && distanceTraveledAtMediumSpeed >= mediumImpactDistanceRequired)
		{
			return ImpactType.Medium;
		}
		if (_speed >= smallImpactThreshold && distanceTraveledAtSmallSpeed >= smallImpactDistanceRequired)
		{
			return ImpactType.Small;
		}
		return ImpactType.None;
	}

	private void ImpactDetectLogic()
	{
		if (!fakeVelocities || !SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		impactStartupTimer += Time.deltaTime;
		if (impactStartupTimer < 5f || fakeVelocities.velocity.magnitude < smallImpactThreshold || Mathf.Abs(base.transform.forward.y) > impactSlopeLimit || !SemiFunc.PerSecond(30f, this))
		{
			return;
		}
		Vector3 velocity = fakeVelocities.velocity;
		Vector3 vector = velocity;
		vector.y = 0f;
		float num = Mathf.Min(vector.magnitude, impactSpeedClamp);
		Vector3 normalized = velocity.normalized;
		int num2 = impactHistoryIndex;
		float num3 = impactVelocityHistory[num2];
		if (impactHistorySampleCount >= impactVelocityHistory.Length && num3 > num)
		{
			velocityBeforeImpact = impactVelocityDirectionHistory[num2] * num3;
		}
		impactVelocityHistory[impactHistoryIndex] = num;
		impactVelocityDirectionHistory[impactHistoryIndex] = normalized;
		impactHistoryIndex = (impactHistoryIndex + 1) % impactVelocityHistory.Length;
		if (impactHistorySampleCount < impactVelocityHistory.Length)
		{
			impactHistorySampleCount++;
		}
		else
		{
			if (Mathf.Abs(rb.angularVelocity.y) > 0.5f)
			{
				return;
			}
			float num4 = num3 - num;
			ImpactType allowedImpactType = GetAllowedImpactType(num3);
			if (allowedImpactType == ImpactType.None)
			{
				return;
			}
			lastDetectedImpact = ImpactType.None;
			if (allowedImpactType == ImpactType.Big && num4 >= bigImpactThreshold && impactCooldownBigTimer <= 0f)
			{
				lastDetectedImpact = ImpactType.Big;
				impactCooldownTimer = impactCooldown;
				impactCooldownBigTimer = impactTypeCooldown;
			}
			else if (allowedImpactType >= ImpactType.Medium && num4 >= mediumImpactThreshold && impactCooldownMediumTimer <= 0f && impactCooldownTimer <= 0f)
			{
				lastDetectedImpact = ImpactType.Medium;
				impactCooldownTimer = impactCooldown;
				impactCooldownMediumTimer = impactTypeCooldown;
			}
			else if (num4 >= smallImpactThreshold && impactCooldownSmallTimer <= 0f && impactCooldownTimer <= 0f)
			{
				lastDetectedImpact = ImpactType.Small;
				impactCooldownTimer = impactCooldown;
				impactCooldownSmallTimer = impactTypeCooldown;
			}
			if (lastDetectedImpact != ImpactType.None)
			{
				if (velocityBeforeImpact.sqrMagnitude < 0.01f)
				{
					velocityBeforeImpact = impactVelocityDirectionHistory[num2] * num3;
				}
				if (!ImpactHitWallCheck())
				{
					lastDetectedImpact = ImpactType.None;
					return;
				}
				ImpactPointDispatch();
				distanceTraveledAtSmallSpeed = 0f;
				distanceTraveledAtMediumSpeed = 0f;
				distanceTraveledAtBigSpeed = 0f;
				impactHistorySampleCount = 0;
			}
		}
	}

	private bool ImpactHitWallCheck()
	{
		Vector3 normalized = velocityBeforeImpact.normalized;
		normalized.y = 0f;
		if (normalized.sqrMagnitude < 1E-06f)
		{
			return false;
		}
		normalized.Normalize();
		int layerMask = (int)SemiFunc.LayerMaskGetVisionObstruct() | impactLayerMaskEnemyPlayer;
		RaycastHit[] array = Physics.RaycastAll(physGrabObject.centerPoint, normalized, 2f, layerMask);
		for (int i = 0; i < array.Length; i++)
		{
			RaycastHit raycastHit = array[i];
			if (!raycastHit.transform.IsChildOf(base.transform) && !(raycastHit.distance < enemyImpactEdgeDistance) && !(Vector3.Dot(raycastHit.normal, Vector3.up) > 0.5f))
			{
				return true;
			}
		}
		return false;
	}

	private void ImpactPointDispatch()
	{
		if (velocityBeforeImpact.sqrMagnitude < 0.01f)
		{
			return;
		}
		Vector3 normalized = velocityBeforeImpact.normalized;
		Vector3 centerPoint = physGrabObject.centerPoint;
		Quaternion quaternion = Quaternion.LookRotation(-normalized, Vector3.up);
		Vector3 vector = centerPoint + normalized * 2f;
		Vector3 vector2 = quaternion * Vector3.right;
		Vector3 vector3 = quaternion * Vector3.up;
		float num = float.MinValue;
		Vector3 position = centerPoint;
		for (int i = 0; i < 4; i++)
		{
			for (int j = 0; j < 4; j++)
			{
				float num2 = (float)j / 3f - 0.5f;
				float num3 = (float)i / 3f - 0.5f;
				if (Physics.Raycast(vector + vector2 * num2 + vector3 * num3, -normalized, out var hitInfo, 5f, impactLayerMaskPhysGrabObject) && hitInfo.transform.IsChildOf(base.transform))
				{
					float num4 = Vector3.Dot(hitInfo.point - centerPoint, normalized);
					if (num4 > num)
					{
						num = num4;
						position = hitInfo.point;
					}
				}
			}
		}
		ImpactEffectDispatch(lastDetectedImpact, position, normalized);
	}

	private void ImpactEffectDispatch(ImpactType _impactType, Vector3 _position, Vector3 _direction)
	{
		MinecartDamage(_impactType);
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("ImpactEffectRPC", RpcTarget.All, (int)_impactType, _position, _direction);
		}
		else
		{
			ImpactEffectRPC((int)_impactType, _position, _direction);
		}
	}

	private ImpactSide ImpactSideFromDirection(Vector3 _direction)
	{
		if (Vector3.Dot(_direction, base.transform.forward) >= 0f)
		{
			return impactSideFront;
		}
		return impactSideBack;
	}

	private void ImpactEffect(ImpactType _impactType, ImpactSide _side, Vector3 _position)
	{
		if (_impactType == ImpactType.None || logicCullingState == LogicCullingState.Culled)
		{
			return;
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			float num = 0f;
			if (_impactType == ImpactType.Small)
			{
				num = 18f;
			}
			if (_impactType == ImpactType.Medium)
			{
				num = 22f;
			}
			if (_impactType == ImpactType.Big)
			{
				num = 25f;
			}
			if (num > 0f)
			{
				EnemyInvestigate(_position, num);
			}
		}
		switch (_impactType)
		{
		case ImpactType.Small:
			if ((bool)_side.impactParticlesSmall)
			{
				_side.impactParticlesSmall.Play(withChildren: true);
			}
			ImpactSoundPlay(impactSoundSmall, _position);
			GameDirector.instance.CameraShake.ShakeDistance(0.4f, 3f, 8f, _position, 0.1f);
			GameDirector.instance.CameraImpact.ShakeDistance(0.8f, 3f, 8f, _position, 0.1f);
			HurtColliderStart(_side.hurtCollidersSmall, ref _side.hurtColliderSmallTimer);
			break;
		case ImpactType.Medium:
			if ((bool)_side.impactParticlesMedium)
			{
				_side.impactParticlesMedium.Play(withChildren: true);
			}
			ImpactSoundPlay(impactSoundMedium, _position);
			GameDirector.instance.CameraShake.ShakeDistance(0.8f, 3f, 8f, _position, 0.15f);
			GameDirector.instance.CameraImpact.ShakeDistance(1.6f, 3f, 8f, _position, 0.15f);
			HurtColliderStart(_side.hurtCollidersMedium, ref _side.hurtColliderMediumTimer);
			break;
		case ImpactType.Big:
			if ((bool)_side.impactParticlesBig)
			{
				_side.impactParticlesBig.Play(withChildren: true);
			}
			ImpactSoundPlay(impactSoundBig, _position);
			GameDirector.instance.CameraShake.ShakeDistance(1.6f, 3f, 8f, _position, 0.2f);
			GameDirector.instance.CameraImpact.ShakeDistance(3.2f, 3f, 8f, _position, 0.2f);
			HurtColliderStart(_side.hurtCollidersBig, ref _side.hurtColliderBigTimer);
			break;
		}
		ImpactShakeSet(_impactType);
	}

	internal void EnemyInvestigate(Vector3 _position, float _radius)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && !EnemyInvestigateBlocked())
		{
			SemiFunc.EnemyInvestigate(_position, _radius);
		}
	}

	internal bool EnemyInvestigateBlocked()
	{
		if (logicCullingState == LogicCullingState.Culled)
		{
			return true;
		}
		if (!EnemyDirector.instance)
		{
			return true;
		}
		if (onByDefault && defaultDriveState != DefaultDriveState.Cancelled)
		{
			return SemiFunc.EnemySpawnIdlePause();
		}
		return false;
	}

	private void HurtColliderStart(List<HurtCollider> _hurtColliders, ref float _timer)
	{
		foreach (HurtCollider _hurtCollider in _hurtColliders)
		{
			if ((bool)_hurtCollider && !_hurtCollider.gameObject.activeSelf)
			{
				HurtColliderIgnoreListSet(_hurtCollider);
				if (EnemyInvestigateBlocked())
				{
					_hurtCollider.OverrideEnemyInvestigateDisable(2f);
				}
				_hurtCollider.gameObject.SetActive(value: true);
				_timer = 0.2f;
			}
		}
	}

	private void HurtColliderIgnoreListSet(HurtCollider _hurtCollider)
	{
		_hurtCollider.ignoreObjects.Clear();
		_hurtCollider.ignorePlayers.Clear();
		_hurtCollider.ignoreObjects.Add(physGrabObject);
		PlayerAvatar playerAvatar = null;
		foreach (PlayerAvatar item in SemiFunc.PhysGrabObjectGetPlayerAvatarsGrabbing(physGrabObject))
		{
			if (!playerAvatar)
			{
				playerAvatar = item;
			}
			_hurtCollider.ignorePlayers.Add(item);
			_hurtCollider.ignoreObjects.Add(item.tumble.physGrabObject);
		}
		_hurtCollider.addRuckusOnVehicleImpactPlayerHit = true;
		_hurtCollider.playerCausingHurtOverride = playerAvatar;
	}

	private void HurtColliderTick()
	{
		HurtColliderTickSide(impactSideFront);
		HurtColliderTickSide(impactSideBack);
	}

	private void HurtColliderTickSide(ImpactSide _side)
	{
		HurtColliderTickCategory(_side.hurtCollidersSmall, ref _side.hurtColliderSmallTimer);
		HurtColliderTickCategory(_side.hurtCollidersMedium, ref _side.hurtColliderMediumTimer);
		HurtColliderTickCategory(_side.hurtCollidersBig, ref _side.hurtColliderBigTimer);
	}

	private void HurtColliderTickCategory(List<HurtCollider> _hurtColliders, ref float _timer)
	{
		if (_timer <= 0f)
		{
			foreach (HurtCollider _hurtCollider in _hurtColliders)
			{
				if ((bool)_hurtCollider && _hurtCollider.gameObject.activeSelf)
				{
					_hurtCollider.gameObject.SetActive(value: false);
				}
			}
		}
		if (_timer > 0f)
		{
			_timer -= Time.deltaTime;
		}
	}

	private void HurtColliderReset(ImpactSide _side)
	{
		if (_side != null)
		{
			_side.hurtColliderSmallTimer = 0f;
			_side.hurtColliderMediumTimer = 0f;
			_side.hurtColliderBigTimer = 0f;
			HurtColliderReset(_side.hurtCollidersSmall);
			HurtColliderReset(_side.hurtCollidersMedium);
			HurtColliderReset(_side.hurtCollidersBig);
		}
	}

	private void HurtColliderReset(List<HurtCollider> _hurtColliders)
	{
		if (_hurtColliders == null)
		{
			return;
		}
		foreach (HurtCollider _hurtCollider in _hurtColliders)
		{
			if ((bool)_hurtCollider && _hurtCollider.gameObject.activeSelf)
			{
				_hurtCollider.gameObject.SetActive(value: false);
			}
		}
	}

	private void EnemyImpactBoxLogic()
	{
		if (!enemyImpactBoxTransform || !fakeVelocities || !SemiFunc.IsMasterClientOrSingleplayer() || enemyImpactFreezeCooldown > 0f || !SemiFunc.PerSecond(20f, this))
		{
			return;
		}
		Vector3 velocity = fakeVelocities.velocity;
		velocity.y = 0f;
		if (velocity.magnitude < smallImpactThreshold || GetAllowedImpactType(velocity.magnitude) == ImpactType.None)
		{
			return;
		}
		Vector3 halfExtents = enemyImpactBoxTransform.localScale * 0.5f;
		halfExtents.x = Mathf.Abs(halfExtents.x);
		halfExtents.y = Mathf.Abs(halfExtents.y);
		halfExtents.z = Mathf.Abs(halfExtents.z);
		Collider[] array = Physics.OverlapBox(enemyImpactBoxTransform.position, halfExtents, enemyImpactBoxTransform.rotation, impactLayerMaskPhysGrabObject + impactLayerMaskEnemyPlayer, QueryTriggerInteraction.Collide);
		Vector3 normalized = velocity.normalized;
		float time = Mathf.Lerp(0.05f, 0.14f, Mathf.InverseLerp(smallImpactThreshold, bigImpactThreshold, velocity.magnitude));
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if (!collider.transform.IsChildOf(base.transform))
			{
				Vector3 normalized2 = (collider.transform.position - physGrabObject.centerPoint).normalized;
				if (!(Vector3.Dot(normalized, normalized2) < 0.3f) && !(Vector3.Dot(collider.transform.position - physGrabObject.centerPoint, normalized) < enemyImpactEdgeDistance) && EnemyImpactBoxHitValid(collider))
				{
					physGrabObject.FreezeForces(time, Vector3.zero, Vector3.zero);
					GameDirector.instance.CameraShake.ShakeDistance(0.4f, 3f, 8f, base.transform.position, 0.1f);
					GameDirector.instance.CameraImpact.ShakeDistance(0.8f, 3f, 8f, base.transform.position, 0.1f);
					EnemyImpactTrigger(velocity.magnitude, collider.transform.position, normalized);
					enemyImpactFreezeCooldown = 0.5f;
					break;
				}
			}
		}
	}

	private bool EnemyImpactBoxHitValid(Collider _hit)
	{
		if ((bool)_hit.GetComponentInParent<Enemy>())
		{
			return true;
		}
		if ((bool)_hit.GetComponentInParent<EnemyRigidbody>())
		{
			return true;
		}
		PlayerTumble componentInParent = _hit.GetComponentInParent<PlayerTumble>();
		if ((bool)componentInParent && componentInParent.isTumbling && !PlayerIsGrabbingCart(componentInParent.playerAvatar))
		{
			return true;
		}
		if (_hit.gameObject.CompareTag("Player"))
		{
			PlayerAvatar playerAvatar = ImpactBoxPlayerGet(_hit);
			if ((bool)playerAvatar && !PlayerIsGrabbingCart(playerAvatar))
			{
				return true;
			}
		}
		return false;
	}

	private PlayerAvatar ImpactBoxPlayerGet(Collider _hit)
	{
		PlayerAvatar componentInParent = _hit.GetComponentInParent<PlayerAvatar>();
		if ((bool)componentInParent)
		{
			return componentInParent;
		}
		PlayerController componentInParent2 = _hit.GetComponentInParent<PlayerController>();
		if ((bool)componentInParent2)
		{
			return componentInParent2.playerAvatarScript;
		}
		return null;
	}

	private bool PlayerIsGrabbingCart(PlayerAvatar _playerAvatar)
	{
		if (!_playerAvatar)
		{
			return false;
		}
		return SemiFunc.PhysGrabObjectGetPlayerAvatarsGrabbing(physGrabObject).Contains(_playerAvatar);
	}

	private void EnemyImpactTrigger(float _speed, Vector3 _position, Vector3 _direction)
	{
		ImpactType allowedImpactType = GetAllowedImpactType(_speed);
		if (allowedImpactType != ImpactType.None)
		{
			ImpactEffectDispatch(allowedImpactType, _position, _direction);
		}
	}

	public void OnHurtColliderSmallHitEnemy()
	{
		if (HurtColliderHasEnemyHit(impactSideFront.hurtCollidersSmall) || HurtColliderHasEnemyHit(impactSideBack.hurtCollidersSmall))
		{
			EntityHitSoundDispatch(0);
		}
	}

	public void OnHurtColliderMediumHitEnemy()
	{
		if (HurtColliderHasEnemyHit(impactSideFront.hurtCollidersMedium) || HurtColliderHasEnemyHit(impactSideBack.hurtCollidersMedium))
		{
			EntityHitSoundDispatch(1);
		}
	}

	public void OnHurtColliderBigHitEnemy()
	{
		if (HurtColliderHasEnemyHit(impactSideFront.hurtCollidersBig) || HurtColliderHasEnemyHit(impactSideBack.hurtCollidersBig))
		{
			EntityHitSoundDispatch(2);
		}
	}

	private bool HurtColliderHasEnemyHit(List<HurtCollider> _hurtColliders)
	{
		foreach (HurtCollider _hurtCollider in _hurtColliders)
		{
			if ((bool)_hurtCollider && (bool)_hurtCollider.onImpactEnemyEnemy)
			{
				return true;
			}
		}
		return false;
	}

	public void OnHurtColliderSmallHitPlayer()
	{
		EntityHitPlayerSoundDispatch(0);
	}

	public void OnHurtColliderMediumHitPlayer()
	{
		EntityHitPlayerSoundDispatch(1);
	}

	public void OnHurtColliderBigHitPlayer()
	{
		EntityHitPlayerSoundDispatch(2);
	}

	private void EntityHitPlayerSoundDispatch(int _size)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			EntityHitSoundDispatch(_size);
		}
		else if (base.isActiveAndEnabled && _size >= 0 && _size <= 2 && !(entityHitSoundDispatchTimer > 0f))
		{
			PlayerAvatar instance = PlayerAvatar.instance;
			if ((bool)instance && (bool)instance.photonView && instance.photonView.IsMine)
			{
				entityHitSoundDispatchTimer = Mathf.Max(0.1f, entityHitSoundCooldown);
				photonView.RPC("EntityHitSoundRequestRPC", RpcTarget.MasterClient, _size, instance.photonView.ViewID);
			}
		}
	}

	private void EntityHitSoundDispatch(int _size)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && base.isActiveAndEnabled && _size >= 0 && _size <= 2 && !(entityHitSoundDispatchTimer > 0f))
		{
			entityHitSoundDispatchTimer = Mathf.Max(0.1f, entityHitSoundCooldown);
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("EntityHitSoundRPC", RpcTarget.All, _size);
			}
			else
			{
				EntityHitSoundRPC(_size);
			}
		}
	}

	private void ImpactShakeSet(ImpactType _impactType)
	{
		float num = 0f;
		if (_impactType == ImpactType.Small)
		{
			num = impactShakeSmallIntensity;
		}
		if (_impactType == ImpactType.Medium)
		{
			num = impactShakeMediumIntensity;
		}
		if (_impactType == ImpactType.Big)
		{
			num = impactShakeBigIntensity;
		}
		if (!(num <= 0f) && (!(impactShakeTimer > 0f) || !(num < impactShakeIntensity)))
		{
			impactShakeIntensity = num;
			impactShakeTimer = impactShakeTime;
		}
	}

	private void ImpactShakeTick()
	{
		if (!impactShakeTransform)
		{
			return;
		}
		if (impactShakeTimer <= 0f)
		{
			if (impactShakeIntensity > 0f)
			{
				impactShakeIntensity = 0f;
				impactShakeTransform.localPosition = impactShakeRestPosition;
				impactShakeTransform.localRotation = impactShakeRestRotation;
			}
		}
		else
		{
			float num = Mathf.Clamp01(impactShakeTimer / Mathf.Max(0.0001f, impactShakeTime));
			Vector3 vector = UnityEngine.Random.insideUnitSphere * (impactShakeIntensity * impactShakePositionStrength * num);
			Vector3 euler = UnityEngine.Random.insideUnitSphere * (impactShakeIntensity * impactShakeRotationStrength * num);
			impactShakeTransform.localPosition = impactShakeRestPosition + vector;
			impactShakeTransform.localRotation = impactShakeRestRotation * Quaternion.Euler(euler);
			impactShakeTimer -= Time.deltaTime;
		}
	}

	private void MinecartDamage(ImpactType _impactType)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || burning || exploded)
		{
			return;
		}
		float num = 0f;
		if (_impactType == ImpactType.Small)
		{
			num = smallImpactHPLoss;
		}
		if (_impactType == ImpactType.Medium)
		{
			num = mediumImpactHPLoss;
		}
		if (_impactType == ImpactType.Big)
		{
			num = bigImpactHPLoss;
		}
		if (!(num <= 0f))
		{
			float num2 = Mathf.Max(0f, minecartHP - num);
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("MinecartHPRPC", RpcTarget.All, num2);
			}
			else
			{
				MinecartHPRPC(num2);
			}
			if (num2 <= 0f)
			{
				BurnStartDispatch();
			}
		}
	}

	private void BurnStartDispatch()
	{
		float num = UnityEngine.Random.Range(burnTimeMin, burnTimeMax);
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("BurnStartRPC", RpcTarget.All, num);
		}
		else
		{
			BurnStartRPC(num);
		}
	}

	private void SmokeStartCheck()
	{
		if (smokeStarted || minecartHP > smokeHPThreshold)
		{
			return;
		}
		smokeStarted = true;
		if (logicCullingState == LogicCullingState.Culled)
		{
			return;
		}
		ParticleSystem[] array = brokenSmokeParticles;
		foreach (ParticleSystem particleSystem in array)
		{
			if ((bool)particleSystem)
			{
				particleSystem.Play(withChildren: true);
			}
		}
	}

	private void BurnTick()
	{
		if (burning && !exploded && SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (burnTimer <= 0f)
			{
				ExplodeDispatch();
			}
			else
			{
				burnTimer -= Time.deltaTime;
			}
		}
	}

	private void FireLoopLogic()
	{
		fireLoopSound.PlayLoop(burning, 1f, 3f, 1f, soundVolume);
	}

	private void ExplodeDispatch()
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("ExplodeRPC", RpcTarget.All);
		}
		else
		{
			ExplodeRPC();
		}
	}

	private void ParticleReleaseChildren(Transform _parent)
	{
		ParticleSystem[] componentsInChildren = _parent.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		foreach (ParticleSystem particleSystem in componentsInChildren)
		{
			if ((bool)particleSystem && (!particleSystem.transform.parent || !particleSystem.transform.parent.GetComponent<ParticleSystem>()))
			{
				ParticleReleaseGroup(particleSystem);
			}
		}
	}

	private void ParticleReleaseGroup(ParticleSystem _groupRoot)
	{
		if (!_groupRoot.IsAlive(withChildren: true))
		{
			UnityEngine.Object.Destroy(_groupRoot.gameObject);
			return;
		}
		_groupRoot.transform.SetParent(null);
		ParticleSystem[] componentsInChildren = _groupRoot.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			ParticleSystem.MainModule main = componentsInChildren[i].main;
			main.stopAction = ParticleSystemStopAction.Destroy;
		}
		_groupRoot.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
	}

	[PunRPC]
	private void DefaultDriveStateRPC(int _defaultDriveStateInt, int _stateInt, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && (_defaultDriveStateInt == 1 || _defaultDriveStateInt == 2) && _stateInt >= 0 && _stateInt <= 3)
		{
			DefaultDriveStateApply((DefaultDriveState)_defaultDriveStateInt, (State)_stateInt);
		}
	}

	[PunRPC]
	private void SetStateRPC(int _newStateInt, bool _defaultDriveCancel, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			if (_defaultDriveCancel)
			{
				DefaultDriveCancel();
			}
			stateStart = true;
			currentState = (State)_newStateInt;
		}
	}

	[PunRPC]
	private void PlaySqueakRPC(int _squeakInt, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			PlaySqueak((Squeak)_squeakInt);
		}
	}

	[PunRPC]
	private void SetOnTrackRPC(bool _onTrack, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			onTrackSynced = _onTrack;
		}
	}

	[PunRPC]
	private void ButtonPressRPC(int _panelIndex, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			ButtonPress((_panelIndex == 0) ? forwardPanelVisual : backwardPanelVisual);
		}
	}

	[PunRPC]
	private void ImpactEffectRPC(int _impactTypeInt, Vector3 _position, Vector3 _velocityDirection, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			ImpactSide side = ImpactSideFromDirection(_velocityDirection);
			ImpactEffect((ImpactType)_impactTypeInt, side, _position);
		}
	}

	[PunRPC]
	private void MinecartHPRPC(float _hp, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			minecartHP = _hp;
			SmokeStartCheck();
		}
	}

	[PunRPC]
	private void BurnStartRPC(float _burnTime, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info) || burning || exploded)
		{
			return;
		}
		burning = true;
		burnTimer = _burnTime;
		if (logicCullingState == LogicCullingState.Culled)
		{
			return;
		}
		ParticleSystem[] array = brokenFireParticles;
		foreach (ParticleSystem particleSystem in array)
		{
			if ((bool)particleSystem)
			{
				particleSystem.Play(withChildren: true);
			}
		}
	}

	[PunRPC]
	private void ExplodeRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info) || exploded)
		{
			return;
		}
		exploded = true;
		burning = false;
		ParticleSystem[] array = brokenFireParticles;
		foreach (ParticleSystem particleSystem in array)
		{
			if ((bool)particleSystem)
			{
				particleSystem.Stop(withChildren: true);
			}
		}
		array = brokenSmokeParticles;
		foreach (ParticleSystem particleSystem2 in array)
		{
			if ((bool)particleSystem2)
			{
				particleSystem2.Stop(withChildren: true);
			}
		}
		if ((bool)particleScriptExplosion)
		{
			ParticlePrefabExplosion particlePrefabExplosion = particleScriptExplosion.Spawn(physGrabObject.centerPoint, 1.5f, 100, 200, 45f);
			if (EnemyInvestigateBlocked() && (bool)particlePrefabExplosion && (bool)particlePrefabExplosion.HurtCollider)
			{
				particlePrefabExplosion.HurtCollider.OverrideEnemyInvestigateDisable(2f);
			}
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			physGrabObject.impactDetector.DestroyObject();
		}
	}

	[PunRPC]
	private void EntityHitSoundRequestRPC(int _size, int _playerViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && base.isActiveAndEnabled && _size >= 0 && _size <= 2)
		{
			PhotonView photonView = PhotonView.Find(_playerViewID);
			if ((bool)photonView && (bool)photonView.GetComponent<PlayerAvatar>() && SemiFunc.OwnerOnlyRPC(_info, photonView))
			{
				EntityHitSoundDispatch(_size);
			}
		}
	}

	[PunRPC]
	private void EntityHitSoundRPC(int _size, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && base.isActiveAndEnabled && logicCullingState != LogicCullingState.Culled && _size >= 0 && _size <= 2 && !(entityHitSoundTimer > 0f))
		{
			entityHitSoundTimer = Mathf.Max(0.1f, entityHitSoundCooldown);
			switch (_size)
			{
			case 0:
				entityHitSoundSmall.Play(base.transform, soundVolume);
				break;
			case 1:
				entityHitSoundMedium.Play(base.transform, soundVolume);
				break;
			case 2:
				entityHitSoundBig.Play(base.transform, soundVolume);
				entityHitSoundBigGlobal.Play(base.transform, soundVolume);
				break;
			}
		}
	}
}
