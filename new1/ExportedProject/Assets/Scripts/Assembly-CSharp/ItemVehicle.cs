using System;
using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class ItemVehicle : MonoBehaviour
{
	[Serializable]
	public class VehicleSeat
	{
		public Transform seatTransform;

		public Transform firstMountTransform;

		public Transform grabPoint;

		public Transform grabPointVisual;

		public float followForce = 20f;

		public float downSeatForce = 0.2f;

		public float playerMass = 1f;

		public float addStabilizationForce;

		[HideInInspector]
		public PlayerAvatar seatedPlayer;

		[HideInInspector]
		public float grabbedTimer;

		[HideInInspector]
		public float takeASeatTimer;

		[HideInInspector]
		public bool reachedFirstMount;

		[NonSerialized]
		public float mountFinishTimer;

		[NonSerialized]
		public float mountSettleTimer;
	}

	[Serializable]
	public class DestructionState
	{
		public GameObject[] meshesToActivate;
	}

	[Serializable]
	public class DriftLightSettings
	{
		public Color color = Color.white;

		public float intensity = 2f;

		public float flickerAmount = 0.5f;

		public float flickerSpeed = 20f;

		public float pulseIntensity;

		public float pulseSpeed = 5f;
	}

	[Serializable]
	public class DriftLevelSettings
	{
		public float rollAngle;

		public float yawOffset;

		public float meshHorizontalOffset;

		public float meshYRotationOffset;

		public float meshDownOffset;

		public float meshForwardOffset;
	}

	public enum ImpactType
	{
		None = 0,
		Small = 1,
		Medium = 2,
		Big = 3
	}

	[Serializable]
	public class VehicleGamepad
	{
		public enum State
		{
			Keyboard = 0,
			Driving = 1,
			DriftLeft = 2,
			DriftRight = 3
		}

		[Range(0f, 0.5f)]
		public float stickDeadzone;

		[Range(0f, 1f)]
		public float steeringCurve = 0.15f;

		[Min(1f)]
		public float turnSpeed = 220f;

		[Min(1f)]
		public float highSpeedTurnSpeed = 160f;

		[Min(0.01f)]
		public float driftTurnAccelerationTime = 2f;

		[Min(0.1f)]
		public float driftCounterSteerSoftAngle = 20f;

		[Range(0f, 75f)]
		public float driftCounterSteerAngle = 40f;

		private float driftTurnAccelerationTimer;

		private float previousTurnDirection;

		public State currentState { get; private set; }

		public float steer { get; private set; }

		public float throttle { get; private set; }

		public float DriftDirection
		{
			get
			{
				if (currentState != State.DriftLeft)
				{
					if (currentState != State.DriftRight)
					{
						return 0f;
					}
					return 1f;
				}
				return -1f;
			}
		}

		public void InputUpdate(Vector2 stick, float acceleration, float brake, bool leftShoulder, bool rightShoulder)
		{
			float value = Mathf.Abs(stick.x);
			float num = Mathf.InverseLerp(stickDeadzone, 1f, value);
			float num2 = Mathf.Sign(stick.x);
			float num3 = num * num2;
			float num4 = Mathf.Clamp01(acceleration);
			float num5 = Mathf.Clamp01(brake);
			float num6 = num4 - num5;
			State state = State.Driving;
			if (leftShoulder & rightShoulder)
			{
				if (DriftDirection != 0f)
				{
					state = currentState;
				}
				else if (Mathf.Abs(num3) > 0.1f)
				{
					state = ((num3 < 0f) ? State.DriftLeft : State.DriftRight);
				}
			}
			else if (leftShoulder)
			{
				state = State.DriftLeft;
			}
			else if (rightShoulder)
			{
				state = State.DriftRight;
			}
			currentState = state;
			steer = num3;
			throttle = num6;
		}

		public void InputReset()
		{
			currentState = State.Keyboard;
			steer = 0f;
			throttle = 0f;
		}

		public float SteeringGet()
		{
			float num = steer * steer * steer;
			return Mathf.Lerp(steer, num, steeringCurve);
		}

		public void CameraTurnReset()
		{
			driftTurnAccelerationTimer = 0f;
			previousTurnDirection = 0f;
		}

		public float CameraTurnSpeedUpdate(bool drifting, float deltaTime)
		{
			if (!drifting || steer == 0f)
			{
				CameraTurnReset();
				return 1f;
			}
			float num = Mathf.Sign(steer);
			if (num != previousTurnDirection)
			{
				driftTurnAccelerationTimer = 0f;
			}
			previousTurnDirection = num;
			float num2 = Mathf.Max(driftTurnAccelerationTime, 0.01f);
			float t = driftTurnAccelerationTimer / num2;
			float result = Mathf.Lerp(1f, 2.2f, t);
			float num3 = Mathf.Max(deltaTime, 0f);
			driftTurnAccelerationTimer = Mathf.Min(num2, driftTurnAccelerationTimer + num3);
			return result;
		}

		public float SteeringYawGet(float yaw, float vehicleYaw, float speedRatio, float deltaTime, float turnSpeedMultiplier = 1f)
		{
			float num = SteeringGet();
			float num2 = Mathf.Lerp(t: Mathf.Clamp01(speedRatio), a: turnSpeed, b: highSpeedTurnSpeed);
			float num3 = num * num2 * turnSpeedMultiplier * deltaTime;
			float target = yaw + num3;
			float num4 = Mathf.Clamp(Mathf.DeltaAngle(vehicleYaw, target), -75f, 75f);
			return vehicleYaw + num4;
		}

		public float DriftCameraYawGet(float yaw, float targetYaw, float vehicleYaw, float yawOffset, float deltaTime)
		{
			if (Mathf.Abs(yawOffset) < 0.001f)
			{
				return targetYaw;
			}
			float num = 0f - Mathf.Sign(yawOffset);
			float num2 = Mathf.DeltaAngle(vehicleYaw, yaw) * num;
			float num3 = Mathf.DeltaAngle(vehicleYaw, targetYaw) * num;
			float num4 = Mathf.Clamp(driftCounterSteerAngle, 0f, 75f);
			if (num2 > num4)
			{
				float t = 1f - Mathf.Exp(-12f * deltaTime);
				float num5 = Mathf.Lerp(num2, num4, t);
				num3 = Mathf.Min(num3, num5);
			}
			else if (num3 > num2)
			{
				float num6 = num3 - num2;
				float num7 = num4 - num2;
				float num8 = Mathf.Max(driftCounterSteerSoftAngle, 0.1f);
				float num9 = 1f - Mathf.Exp((0f - num6) / num8);
				float num10 = num7 * num9;
				num3 = num2 + Mathf.Min(num6, num10);
			}
			float num11 = num3 * num;
			return vehicleYaw + num11;
		}

		public float CameraPitchGet(float look, bool inverted)
		{
			float num = Mathf.Clamp(look, -1f, 1f);
			float num2 = (inverted ? 20f : (-20f));
			return num * num2;
		}
	}

	public enum State
	{
		Idle = 0,
		Active = 1,
		Tumbled = 2
	}

	private struct CachedComponents
	{
		public ItemVehicle vehicle;

		public Enemy enemy;

		public EnemyRigidbody enemyRigidbody;

		public ValuableObject valuable;

		public PlayerTumble playerTumble;

		public PlayerAvatar playerAvatar;

		public PlayerController playerController;

		public bool initialized;
	}

	public State currentState;

	public float stateTimer;

	public float stateTimerMax;

	private bool stateStart;

	public Transform steeringTransform;

	public Rigidbody rb;

	public HurtCollider hurtColliderSmall;

	public HurtCollider hurtColliderMedium;

	public HurtCollider hurtColliderBig;

	public Transform enemyImpactBoxTransform;

	public Transform bumperCarBoxTransform;

	private PhysGrabObjectGrabArea grabArea;

	public VehicleSeat[] seats;

	public float forceMultiplier = 1f;

	public float maxSpeedKmh = 100f;

	public float softMaxSpeedKmh = 60f;

	public float softMaxSpeedDecayRate = 5f;

	public float maxRBVelocity = 30f;

	public float maxRBAngularVelocity = 10f;

	private float seatedLimitsTimer;

	public float minDownwardVelocity = 5f;

	public float maxDownwardVelocity = 20f;

	public float downwardVelocityMinSpeed = 2f;

	public float downwardVelocityMaxSpeed = 15f;

	public float stabilizationForce = 80f;

	public float angularDrag = 5f;

	public float maxTiltAngle = 75f;

	public float tiltCorrectionTorque = 50f;

	public float liftForce = 45f;

	public float boostLiftForceMultiplier = 2f;

	public float playerLiftForce = 10f;

	public float turnMultiplier = 6f;

	public float maxTurnForce = 10f;

	public float forwardLiftMultiplier = 0.5f;

	public float forwardTiltTorque = 2f;

	public float maxForwardLift = 10f;

	public float vehicleSeatDownForce = 100f;

	public float rollTowardSeatForce = 10f;

	public Collider[] vehicleColliders;

	public float maxForwardSpeed = 10f;

	public float maxReverseSpeed = 5f;

	public float forwardAcceleration = 0.5f;

	public float reverseAcceleration = 0.3f;

	public float deceleration = 0.05f;

	public float hyperAcceleration = 0.3f;

	public float hyperMaxSpeed = 20f;

	public bool isRacingVehicle;

	public float speedWhenNotInARace = 0.5f;

	public float airborneTargetPitch = -10f;

	public float airbornePitchSpeed = 5f;

	public float airbornePitchStrength = 20f;

	public float airborneBlendSpeed = 3f;

	public float airborneSteeringMultiplier = 0.7f;

	public float fallGravityAcceleration = 15f;

	public float fallGravityMax = 60f;

	public float fallGravityMinDownwardVelocity = 1f;

	public float fallGravityTopSpeed = 61f;

	public float fallGravityEaseInDuration = 2f;

	public float fallDamageThresholdPercent = 0.8f;

	public float fallDamageTumbleDuration = 3f;

	public HurtCollider fallDamageHurtCollider;

	public bool enableRampBoost = true;

	public float rampBoostMinSlopeAngle = 10f;

	public float rampBoostMaxSlopeAngle = 45f;

	public float rampBoostForce = 5f;

	public float rampBoostMinSpeed = 3f;

	public float steeringSpeed = 10f;

	public float steeringDamping = 0.6f;

	public float maxSteeringAngle = 65f;

	public float velocityRedirectStrength = 0.7f;

	public float manualTurnExtraAngle = 45f;

	public float yawSpringStrength = 50f;

	public float yawSpringDamping = 8f;

	public float yawAngularDrag = 8f;

	public bool hasDrifting;

	public float driftSpeedThreshold = 8f;

	public float driftAngleThreshold = 25f;

	public float driftMinDuration = 0.5f;

	public float driftForce = 20f;

	public float driftYawBoost = 1.2f;

	public float driftRedirectMultiplier = 0.3f;

	public float driftTurningSpeed = 5f;

	public float driftMaxSpeed = 12f;

	public float driftMinSpeedRatio = 0.3f;

	public float driftSpeedRampUpTime = 3f;

	public float driftExitBoost = 5f;

	public float driftDrag = 2f;

	public float driftDragDefault = 1f;

	public float driftDragSmoothTime = 0.1f;

	public float driftLowSpeedDrag = 40f;

	public float driftLowSpeedEaseDuration = 0.02f;

	public float driftLowSpeedStartDragMultiplier = 2f;

	public Transform driftingParticlesTransform;

	public ParticleSystem driftParticles;

	public ParticleSystem driftParticlesLevel1;

	public ParticleSystem driftParticlesLevel2;

	public ParticleSystem driftParticlesLevel3;

	public ParticleSystem driftBoostLevel0ReachedParticles;

	public ParticleSystem driftBoostLevel1ReachedParticles;

	public ParticleSystem driftBoostLevel2ReachedParticles;

	public ParticleSystem driftBoostLevel3ReachedParticles;

	public ParticleSystem driftBoostLevel1Particles;

	public ParticleSystem driftBoostLevel2Particles;

	public ParticleSystem driftBoostLevel3Particles;

	public Light driftLight;

	public DriftLightSettings[] driftLightSettings = new DriftLightSettings[4]
	{
		new DriftLightSettings
		{
			color = Color.white,
			intensity = 2f,
			flickerAmount = 0.5f,
			flickerSpeed = 20f,
			pulseIntensity = 0f,
			pulseSpeed = 5f
		},
		new DriftLightSettings
		{
			color = Color.yellow,
			intensity = 3f,
			flickerAmount = 0.6f,
			flickerSpeed = 25f,
			pulseIntensity = 0.3f,
			pulseSpeed = 6f
		},
		new DriftLightSettings
		{
			color = new Color(1f, 0.5f, 0f),
			intensity = 4f,
			flickerAmount = 0.7f,
			flickerSpeed = 30f,
			pulseIntensity = 0.5f,
			pulseSpeed = 8f
		},
		new DriftLightSettings
		{
			color = Color.red,
			intensity = 5f,
			flickerAmount = 0.8f,
			flickerSpeed = 35f,
			pulseIntensity = 0.7f,
			pulseSpeed = 10f
		}
	};

	public DriftLevelSettings[] driftLevelSettings = new DriftLevelSettings[4]
	{
		new DriftLevelSettings
		{
			rollAngle = 45f,
			yawOffset = 30f,
			meshHorizontalOffset = 0.3f,
			meshYRotationOffset = 10f,
			meshDownOffset = 0.3f,
			meshForwardOffset = 0.3f
		},
		new DriftLevelSettings
		{
			rollAngle = 50f,
			yawOffset = 35f,
			meshHorizontalOffset = 0.35f,
			meshYRotationOffset = 12f,
			meshDownOffset = 0.35f,
			meshForwardOffset = 0.35f
		},
		new DriftLevelSettings
		{
			rollAngle = 55f,
			yawOffset = 40f,
			meshHorizontalOffset = 0.4f,
			meshYRotationOffset = 14f,
			meshDownOffset = 0.4f,
			meshForwardOffset = 0.4f
		},
		new DriftLevelSettings
		{
			rollAngle = 60f,
			yawOffset = 45f,
			meshHorizontalOffset = 0.45f,
			meshYRotationOffset = 16f,
			meshDownOffset = 0.45f,
			meshForwardOffset = 0.45f
		}
	};

	public float driftLoopMinPitch = 0.8f;

	public float driftLoopMaxPitch = 1.5f;

	private bool isDrifting;

	private float driftTimer;

	private float driftDirectionMismatchTimer;

	private float driftSwitchImpactCooldown;

	private float driftIntensity;

	private float driftLightLerp;

	private bool driftLightFadingIn;

	private int driftLightCurrentLevel;

	private Color driftLightCurrentColor;

	private float driftLightCurrentIntensity;

	private float driftLightCurrentFlickerAmount;

	private float driftLightCurrentFlickerSpeed;

	private float driftLightCurrentPulseIntensity;

	private float driftLightCurrentPulseSpeed;

	private float driftCurrentRollAngle;

	private float driftCurrentYawOffset;

	private float driftCurrentMeshHorizontalOffset;

	private float driftCurrentMeshYRotationOffset;

	private float driftCurrentMeshDownOffset;

	private float driftCurrentMeshForwardOffset;

	private float driftSmoothedSteerOffset;

	private float driftSteerOffsetVelocity;

	private float driftMeshHorizontalVelocity;

	private float driftMeshYRotationVelocity;

	private float driftMeshDownVelocity;

	private float driftMeshForwardVelocity;

	private float driftDirection;

	private float driftExitSnapTimer;

	private float driftDurationTimer;

	private float driftCooldownTimer;

	private float driftStateChangeCooldown;

	private float driftLowSpeedEaseProgress;

	private float driftOriginalAngularDrag;

	private bool driftQueuedWhileAirborne;

	private float driftQueuedDirection;

	private float postDriftStabilizationBlend;

	private float smoothDragTarget;

	private float smoothDragCurrent;

	private float smoothDragVelocity;

	private float smoothAngularDragTarget;

	private float smoothAngularDragCurrent;

	private float smoothAngularDragVelocity;

	private float targetCameraYaw;

	private float driftStartSpeed;

	private float driftSpeedSampleSum;

	private int driftSpeedSampleCount;

	private float driftExitDelayTimer;

	private int driftExitPendingBoostLevel;

	private bool driftExitPendingSpeedRestore;

	private float driftExitPendingRestoreSpeed;

	private bool driftPausedByAirborne;

	private int driftPausedBoostLevel;

	private float driftPausedBoostProgress;

	public float driftBoostTimeAtFullSpeed = 4f;

	public float driftBoostTimeAtLowSpeed = 8f;

	public float driftBoostFullSpeedThreshold = 16f;

	public float driftBoostSpeedOverTimeRate = 5f;

	public float driftBoostHyperSpeedRate = 5f;

	public float driftBoostLevel1Threshold = 0.2f;

	public float driftBoostLevel1ForwardBoost = 3f;

	public float driftBoostLevel1Duration = 0.5f;

	public float driftBoostLevel1SpeedBoostMultiplier = 0.35f;

	public float driftBoostLevel2Threshold = 0.66f;

	public float driftBoostLevel2ForwardBoost = 5f;

	public float driftBoostLevel2Duration = 0.8f;

	public float driftBoostLevel2SpeedBoostMultiplier = 0.5f;

	public float driftBoostLevel3Threshold = 1f;

	public float driftBoostLevel3ForwardBoost = 8f;

	public float driftBoostLevel3Duration = 1.5f;

	public float driftBoostLevel3SpeedBoostMultiplier = 1f;

	private int driftBoostLevel;

	private float driftBoostProgress;

	private float driftBoostGraceTimer;

	private float driftBoostActiveTimer;

	private float driftBoostActiveMultiplier;

	private int driftBoostActivatedLevel;

	private float driftBoostActiveForce;

	private Vector3 driftBoostActiveDirection;

	private float driftBoostConstantDuration = 1f;

	private float driftBoostFadeDuration = 0.5f;

	public bool enableMovementPhysics = true;

	public bool enableStabilizationPhysics = true;

	public bool enableSteeringPhysics = true;

	public bool enableDriftPhysics = true;

	public bool enableAirbornePhysics = true;

	public bool enableWheelPhysics = true;

	public bool enablePlayerPhysics = true;

	public bool enableStairApproachAssist = true;

	public Transform frontGroundedTransform;

	public Transform backGroundedTransform;

	public float airborneLiftForce = 10f;

	public float maxGroundedAngle = 40f;

	private bool isFrontGrounded;

	private bool isBackGrounded;

	private bool isFrontColliding;

	private bool isBackColliding;

	private float groundCheckTimer;

	private float frontUngroundedTimer;

	private float backUngroundedTimer;

	private float landingFrontLiftCooldown;

	private float landingFrontDownForceGraceTimer;

	private float landingBackDownForceGraceTimer;

	private float landingAlignTimer;

	private float landingBothWheelsWindow;

	private float landingBufferedSpeed;

	private float landingPitchFullStrengthTimer;

	private float[] airborneSpeedBuffer = new float[75];

	private int airborneSpeedBufferIndex;

	private int airborneSpeedBufferCount;

	private float frontLiftUpCooldown;

	private float frontLiftDownCooldown;

	private float continuousAirborneTimer;

	private float nosediveCooldownTimer;

	private bool wasFrontGroundedLastFrame;

	private bool wasBackGroundedLastFrame;

	private float airborneBlend;

	private float airborneAnimatedPitch;

	private float airborneWindPitch = 1f;

	private float airborneWindPitchVelocity;

	private bool airborneWindActive;

	private bool wasFullyAirborne;

	private float pitchStabilizationBlend = 1f;

	private float previousPitchAngle;

	private float pitchChangeAccumulator;

	private float pitchChangeTimer;

	private float peakRecentSpeed;

	private float peakSpeedTimer;

	private float peakSpeedOverTime;

	private float peakHyperSpeedOverTime;

	public Transform wheelFront;

	public Transform wheelFrontForcePoint;

	public float wheelFrontForceMin = 10f;

	public float wheelFrontForceMax = 30f;

	public float wheelFrontForceMaxSpeed = 15f;

	public Transform wheelBack;

	public Transform wheelBackForcePoint;

	public float wheelBackForceMin = 10f;

	public float wheelBackForceMax = 30f;

	public float wheelBackForceMaxSpeed = 15f;

	public float wheelGroundingRayDistance = 0.2f;

	public float wheelGroundingForce = 50f;

	public Light frontLight;

	public Renderer frontLightRenderer;

	public Color frontLightEmissionColor = Color.white;

	public Light backLight;

	public Renderer backLightRenderer;

	public Color backLightEmissionColor = Color.red;

	public float lightFlickerDuration = 0.2f;

	public float lightMinOnDuration = 0.5f;

	public bool hasBackingUpBeeps;

	public float backingUpBeepInterval = 0.5f;

	private float frontLightFlickerTimer;

	private float frontLightOnTimer;

	private float backLightOnTimer;

	private bool frontLightOn;

	private bool backLightOn;

	private float backingUpBeepTimer;

	private bool frontLightFlickerOff;

	private float overrideFrontLightOffTimer;

	private bool overrideFrontLightOffActive;

	private float frontLightPhotosensitiveLerp;

	private float backLightPhotosensitiveLerp;

	public Light boostLight;

	public AnimationCurve boostLightCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

	public float boostLightDuration = 1.5f;

	public float boostLightIntensityLevel1 = 5f;

	public float boostLightIntensityLevel2 = 8f;

	public float boostLightIntensityLevel3 = 10f;

	private float boostLightTimer;

	private int boostLightActiveLevel;

	private float boostLightBaseIntensity;

	private Color boostLightTargetColor;

	public Transform meshTransform;

	public float meshOffsetSmoothTime = 0.06f;

	public float meshRotationXSmoothTime = 0.3f;

	public float meshDismountSpeed = 30f;

	public float meshTeleportDistance = 2f;

	public float meshMaxForwardOffset = 0.85f;

	public float meshTiltPushDistance = 0.5f;

	public float meshTiltPushSmoothTime = 0.3f;

	public float meshUptiltForwardOffset = 1f;

	public float meshUptiltDownOffset = 0.5f;

	public bool enableNonLocalMeshPrediction = true;

	public float nonLocalMeshPredictionLookahead = 0.12f;

	public float nonLocalMeshPredictionSmoothTime = 0.08f;

	public float nonLocalMeshPredictionCalmSmoothTime = 0.4f;

	public float nonLocalMeshPredictionCalmGapDistance = 0.15f;

	public float nonLocalMeshPredictionCatchUpGapDistance = 1.5f;

	public float nonLocalMeshPredictionMinSpeedRampRange = 3f;

	public float nonLocalMeshPredictionMaxPositionOffset = 2f;

	public float nonLocalMeshPredictionMaxRotationOffset = 25f;

	public float nonLocalMeshPredictionSnapDistance = 5f;

	public float nonLocalMeshPredictionSnapAngle = 90f;

	public float nonLocalMeshPredictionMinSpeed = 6f;

	public float wobbleMinVelocity = 1.5f;

	public float wobbleMinDeceleration = 0.1f;

	public float wobbleMaxDeceleration = 5f;

	public float wobbleForceDeadzone = 0.02f;

	public float wobbleCooldown = 0.3f;

	public float wobblePositionStrength = 0.06f;

	public float wobbleRotationStrength = 30f;

	public float wobblePositionMax = 0.3f;

	public float wobbleRotationMax = 40f;

	public float wobbleSpringStiffness = 500f;

	public float wobbleSpringDamping = 35f;

	public float driftRumblePositionStrength = 0.02f;

	public float driftRumbleRotationStrength = 2f;

	public float driftRumbleSpeed = 30f;

	public float driftRumbleBoostMultiplier = 2f;

	public MeshRenderer grabMesh;

	private Material grabMaterial;

	private int grabVisualState;

	private int grabVisualStatePrevious = -1;

	public Renderer hoverEffectRenderer;

	public Renderer hoverEffectFrontRenderer;

	public Renderer hoverEffectBackRenderer;

	public Vector2 hoverEffectScrollSpeed = new Vector2(0.15f, 0f);

	public float hoverEffectScrollNoiseSpeed = 0.2f;

	public float hoverEffectScrollNoiseStrength = 0.5f;

	public float hoverEffectRotateSpeedX = 80f;

	public float hoverEffectRotateSpeedZ = 50f;

	public float hoverEffectRotateNoiseSpeed = 0.3f;

	public float hoverEffectRotateNoiseStrength = 0.7f;

	public float hoverEffectScaleNoiseSpeed = 0.3f;

	public float hoverEffectScaleNoiseStrength = 0.25f;

	public float hoverEffectScrollOffsetPerMesh = 0.33f;

	private Material[] hoverEffectMaterials;

	private Transform[] hoverEffectTransforms;

	private float[] hoverEffectNoiseSeeds;

	private Vector3[] hoverEffectOriginalScales;

	private Transform meshOriginalParent;

	private Vector3 meshOriginalLocalPosition;

	private Quaternion meshOriginalLocalRotation;

	private bool meshDeparented;

	private Vector3 meshPreviousPosition;

	private Quaternion meshPreviousRotation;

	private Vector3 meshCalculatedVelocity;

	private Vector3 meshCalculatedAngularVelocity;

	private int localSeatIndex = -1;

	private bool localMeshFollowResetPending = true;

	private Vector3 smoothedCameraOffset;

	private Vector3 smoothedCameraOffsetVelocity;

	private bool smoothedCameraOffsetInitialized;

	private float forwardClampExcess;

	private float forwardClampExcessVelocity;

	private Vector3 previousFrameOffset;

	private bool previousFrameOffsetValid;

	private Vector3 previousCameraPosition;

	private bool previousCameraPositionValid;

	private Vector3[] offsetBuffer = new Vector3[12];

	private int offsetBufferIndex;

	private int offsetBufferCount;

	private Quaternion smoothedTargetRotation;

	private bool smoothedTargetRotationValid;

	private float meshRotationXVelocity;

	private float meshRotationYVelocity;

	private float meshRotationZVelocity;

	private float meshTiltPushCurrent;

	private float meshTiltPushVelocity;

	private float meshDriftPushCurrent;

	private float meshDriftPushVelocity;

	private float meshDriftHorizontalPushCurrent;

	private float meshDriftHorizontalPushVelocity;

	private float meshDriftYRotationCurrent;

	private float meshDriftYRotationVelocity;

	private float meshDriftForwardPushCurrent;

	private float meshDriftForwardPushVelocity;

	private float meshUptiltCurrentForward;

	private float meshUptiltForwardVelocity;

	private float meshUptiltCurrentDown;

	private float meshUptiltDownVelocity;

	private Vector3 wobblePreviousFakeVelocity;

	private float wobbleMovingTimer;

	private float wobbleCooldownTimer;

	private float wobblePositionOffset;

	private float wobblePositionSpringVelocity;

	private Vector3 wobbleDirection;

	private Vector3 wobbleDirectionSmoothed;

	private float previousWobblePositionOffset;

	private float previousWobbleRotationOffset;

	private float wobbleRotationOffset;

	private float wobbleRotationSpringVelocity;

	private float driftRumblePositionOffset;

	private float driftRumbleRotationOffset;

	private float driftRumbleIntensity;

	private float sparkShakePositionOffset;

	private float sparkShakeRotationOffset;

	private float sparkShakePositionTarget;

	private float sparkShakeRotationTarget;

	private float sparkShakeIntensity;

	private float sparkShakeUpdateTimer;

	private float sparkImpactShakeIntensity;

	private Vector3 sparkImpactShakePositionOffset;

	private Vector3 sparkImpactShakeRotationOffset;

	private Vector3 impactShakePositionOffset;

	private Vector3 impactShakeRotationOffset;

	private float impactShakeIntensity;

	private float impactShakeDecaySpeed;

	private float driftMeshOffsetBlend;

	private float velocityPitchAudioCurrent;

	private float velocityPitchAudioVelocity;

	private float smoothTurnPitch;

	private float meshAppliedBaseOffsetX;

	private float meshAppliedBaseOffsetY;

	private Vector3 nonLocalMeshPositionApplied;

	private Quaternion nonLocalMeshRotationApplied = Quaternion.identity;

	internal Vector3 meshVisualPositionOffset;

	internal Vector3 meshVisualRotationEulerOffset;

	private Vector3 nonLocalPredictedMeshWorldPosition;

	private Quaternion nonLocalPredictedMeshWorldRotation = Quaternion.identity;

	private bool nonLocalMeshPredictionInitialized;

	private Vector3 nonLocalSmoothedLinearVelocity;

	private Vector3 nonLocalSmoothedAngularVelocity;

	private bool nonLocalSmoothedVelocityInitialized;

	private int nonLocalMeshPredictionWallLayer;

	public float nonLocalMeshPredictionVelocitySmoothTime = 0.25f;

	public bool nonLocalMeshPredictionNetworkTimed;

	public float nonLocalMeshPredictionMaxExtrapolation = 0.4f;

	[Range(0f, 1f)]
	public float nonLocalMeshPredictionTurnFollow = 1f;

	public float nonLocalMeshPredictionExtraLead;

	public bool networkRigidbodyExtrapolate;

	public float nonLocalMeshPredictionAngularSmoothTime = 0.2f;

	public float nonLocalMeshPredictionRotationCalmSmoothTime = 0.4f;

	public float nonLocalMeshPredictionTimedCalmSmoothTime = 0.15f;

	public float nonLocalMeshPredictionTimedMaxRotation = 12f;

	public float nonLocalMeshPredictionAlongSmoothTime = 0.5f;

	[Range(0f, 1f)]
	public float nonLocalMeshPredictionMinForwardStep = 0.5f;

	public bool nonLocalMeshPredictionPacketClock = true;

	private int nonLocalPacketTimestamp;

	private float nonLocalPacketAge;

	private float nonLocalPacketLocalTime;

	private PhotonTransformView nonLocalPhotonTransformView;

	private Collider[] nonLocalPredictionColliders;

	private Collider[] nonLocalPredictionOverlap = new Collider[16];

	private float nonLocalPredictionColliderRadius;

	public float impactDetectionWindow = 0.1f;

	public float impactCooldown = 0.2f;

	public float impactTypeCooldown = 0.5f;

	public float smallImpactThreshold = 5f;

	public float mediumImpactThreshold = 10f;

	public float bigImpactThreshold = 20f;

	public float smallImpactDistanceRequired = 1f;

	public float mediumImpactDistanceRequired = 2f;

	public float bigImpactDistanceRequired = 3f;

	public float durabilityLossMultiplier = 1f;

	public float smallImpactDurabilityLoss = 0.05f;

	public float mediumImpactDurabilityLoss = 0.2f;

	public float bigImpactDurabilityLoss = 1f;

	public float smallImpactEnemyDurabilityLossLevel1 = 0.02f;

	public float smallImpactEnemyDurabilityLossLevel2 = 0.04f;

	public float smallImpactEnemyDurabilityLossLevel3 = 0.06f;

	public float smallImpactEnemyDurabilityCooldown = 0.5f;

	public float mediumImpactEnemyDurabilityLossLevel1 = 0.1f;

	public float mediumImpactEnemyDurabilityLossLevel2 = 0.15f;

	public float mediumImpactEnemyDurabilityLossLevel3 = 0.2f;

	public float mediumImpactEnemyDurabilityCooldown = 0.5f;

	public float bigImpactEnemyDurabilityLossLevel1 = 0.3f;

	public float bigImpactEnemyDurabilityLossLevel2 = 0.5f;

	public float bigImpactEnemyDurabilityLossLevel3 = 1f;

	public float bigImpactEnemyDurabilityCooldown = 0.5f;

	public Transform midpointTransform;

	public Transform impactTransform;

	public float impactShakePositionStrength = 0.12f;

	public float impactShakeRotationStrength = 8f;

	public float impactShakeDecayRate = 15f;

	public float impactShakeSmallIntensity = 0.3f;

	public float impactShakeMediumIntensity = 0.6f;

	public float impactShakeBigIntensity = 1f;

	public ParticleSystem impactParticlesSmall;

	public ParticleSystem impactParticlesMedium;

	public ParticleSystem impactParticlesBig;

	public ParticleSystem fallDamageParticles;

	public ParticleSystem nosediveParticles;

	public ParticleSystem nosediveParticlesHeavy;

	public ParticleSystem particlesForGoingFast;

	public ParticleSystem tumbleParticles;

	public float upsideDownTumbleThreshold = 1.5f;

	public float upsideDownTumbleDuration = 3f;

	internal FakeVelocities fakeVelocities;

	private float[] impactVelocityHistory;

	private Vector3[] impactVelocityDirectionHistory;

	private int impactHistoryIndex;

	private int impactHistorySampleCount;

	private ImpactType lastDetectedImpact;

	private float impactCooldownTimer;

	private Vector3 velocityBeforeImpact;

	private ImpactType pendingImpactType;

	private float pendingImpactConfirmTimer;

	private float pendingVelocityDrop;

	private float pendingOldestVelocity;

	private float pendingNewestVelocity;

	private int pendingOldestIndex;

	private float smoothedPitchAngle;

	private float smoothedPitchSpringTorque;

	private float smoothedAngularDragMagnitude;

	private float pitchStabAirborneGraceTimer;

	private float pitchSlopeTransitionTimer;

	private float lastValidSlopeAngle;

	private float lastValidSlopeTimer;

	private float groundSlopePitchAngle;

	private float previousGroundSlopePitchAngle;

	private bool groundSlopeValid;

	private float impactCooldownSmall;

	private float impactCooldownMedium;

	private float impactCooldownBig;

	private float impactStartupTimer;

	private float landingImpactCooldown;

	private float distanceTraveledAtSmallSpeed;

	private float distanceTraveledAtMediumSpeed;

	private float distanceTraveledAtBigSpeed;

	private Vector3 lastPositionForDistanceTracking;

	private bool goingFastParticlesPlaying;

	private float goingFastParticlesCooldown;

	private bool localPlayerIsMounted;

	private float soundEffectVolume;

	public float soundEffectVolumeForMountedPlayer = 1f;

	public float soundEffectVolumeForOthers = 1f;

	public Sound audioEngineLoop;

	public Sound hyperSpeedLoop;

	public Sound airborneWindLoop;

	public Sound engineStartSound;

	public Sound engineStopSound;

	public float minEnginePitch = 1.5f;

	public float maxEnginePitch = 5f;

	public Sound backingUpBeepSound;

	public float velocityPitchUpForce = 5f;

	public float velocityPitchUpMax = 10f;

	public float velocityPitchDownForce = 5f;

	public float velocityPitchDownMax = 10f;

	public float velocityPitchSmoothTime = 0.2f;

	public float velocityPitchYawForce = 2f;

	public float velocityPitchYawMax = 8f;

	public Sound driftStartSound;

	public Sound driftLoopSound;

	public Sound driftLoopLevel1Sound;

	public Sound driftLoopLevel2Sound;

	public Sound driftLoopLevel3Sound;

	public Sound driftEndSound;

	public Sound driftBoostLevel1ReachedSound;

	public Sound driftBoostLevel2ReachedSound;

	public Sound driftBoostLevel3ReachedSound;

	public Sound driftBoostLevel1Sound;

	public Sound driftBoostLevel2Sound;

	public Sound driftBoostLevel3Sound;

	public Sound impactSoundSmall;

	public Sound impactSoundMedium;

	public Sound impactSoundBig;

	public Sound entityHitSoundSmall;

	public Sound entityHitSoundMedium;

	public Sound entityHitSoundBig;

	public Sound entityHitSoundBigGlobal;

	public Sound wobbleImpactSound;

	public Sound fallDamageSound;

	public Sound nosediveSound;

	public Sound nosediveSoundHeavy;

	public Sound tumbleSound;

	public Sound tumbleStartSound;

	public Sound tumbleEndSound;

	public Sound tumbleWarningBeep;

	public Sound damageSmokeLoopSound;

	public Sound damageFireLoopSound;

	public Sound valuableBoxBreakBuildup;

	public Sound vehicleFixSound;

	public Sound vehicleBreakSound;

	public Sound turnLoopSound;

	public Sound sparkLoopLeft;

	public Sound sparkLoopRight;

	public Sound sparkStartSound;

	public Sound sparkEndSound;

	public Sound honkSound;

	public float aiHonkPitchMin = 0.9f;

	public float aiHonkPitchMax = 1.25f;

	public Transform sparkTransformLeft;

	public Transform sparkTransformRight;

	public ParticleSystem sparkParticlesLeft;

	public ParticleSystem sparkParticlesRight;

	public BoxCollider sparkColliderLeft;

	public BoxCollider sparkColliderRight;

	public Light sparkLightLeft;

	public Light sparkLightRight;

	public float sparkMinSpeed = 3f;

	public float sparkMaxSpeed = 15f;

	public float sparkMinPitch = 0.8f;

	public float sparkMaxPitch = 1.5f;

	public float sparkMinGain = 0.1f;

	public float sparkMaxGain = 1f;

	private float sparkLeftOverrideTimer;

	private float sparkRightOverrideTimer;

	private bool sparkLeftActive;

	private bool sparkRightActive;

	private float sparkLeftCooldownTimer;

	private float sparkRightCooldownTimer;

	private float sparkLightLeftLerp;

	private float sparkLightRightLerp;

	private float sparkLeftStartBurstTimer;

	private float sparkRightStartBurstTimer;

	private float sparkLeftStopBurstTimer;

	private float sparkRightStopBurstTimer;

	private float sparkLeftLastMultiplier;

	private float sparkRightLastMultiplier;

	private float[] sparkLeftDefaultEmissions;

	private int[] sparkLeftDefaultMaxParticles;

	private ParticleSystem[] sparkLeftAllParticles;

	private float[] sparkRightDefaultEmissions;

	private int[] sparkRightDefaultMaxParticles;

	private ParticleSystem[] sparkRightAllParticles;

	private LayerMask sparkLayerMask;

	public DestructionState[] destructionStates;

	public ParticleSystem stateChangeParticles;

	public ParticleSystem destroyParticles;

	public ParticleSystem damageSmoke;

	public ParticleSystem damageFire;

	public Light fireLight;

	public float fireLightIntensity = 3f;

	public float fireLightFlickerAmount = 1f;

	public Transform explosionPosTransform;

	public ItemValuableBox valuableBox;

	public ParticleSystem valuableBoxBreakBuildupParticle;

	public ParticleSystem valuableBoxComebackParticle;

	public ParticleSystem vehicleFixParticles;

	private ParticleScriptExplosion explosionScript;

	private ItemBattery itemBattery;

	private float prevBatteryLife;

	private int currentDestructionStateIndex = -1;

	private float fireWarningTimer;

	private float valuableBoxExplosionTimer;

	private float valuableBoxExplosionTimerMax;

	private bool valuableBoxExplosionPending;

	private float damageSmokeOverrideTimer;

	private float damageFireOverrideTimer;

	private float fireLightLerp;

	internal bool isFullyDestroyed;

	private bool canTriggerExplosion = true;

	private float vehicleExistenceTimer;

	internal PhysGrabObject physGrabObject;

	internal PhotonView photonView;

	private float lookAtTimer;

	private float currentSteeringAngle;

	private float targetSteeringAngle;

	private Quaternion steeringOriginalRotation;

	private SpringQuaternion steeringSpring;

	private Vector3 smoothedSteeringTarget;

	private bool smoothedSteeringTargetInitialized;

	internal float speedOverTime;

	internal float hyperSpeedOverTime;

	private float seatSlowdownRate;

	private float seatVelocityDrag;

	private float previousVelocityMagnitude;

	private float impactSpeedLossTimer;

	private float hurtColliderTimerSmall;

	private float hurtColliderTimerMedium;

	private float hurtColliderTimerBig;

	private float enemyHitCooldownTimerSmall;

	private float enemyHitCooldownTimerMedium;

	private float enemyHitCooldownTimerBig;

	private float enemyImpactFreezeCooldown;

	private Dictionary<int, float> bumperCarPairCooldowns;

	public float bumperCarForceMultiplier = 1f;

	public float bumperCarSideTackleMultiplier = 1.5f;

	private const float bumperCarPairCooldownDuration = 0.5f;

	private const float bumperCarProximityRadius = 20f;

	private const float bumperCarBounceForceSmall = 8f;

	private const float bumperCarBounceForceMedium = 16f;

	private const float bumperCarBounceForceBig = 28f;

	private float tumbleTimer;

	private float tumbleBlinkTimer;

	private bool tumbleBlinkRed;

	private bool arenaRaceTumbleYawPending;

	private float upsideDownTimer;

	private float velocityMismatchTimer;

	private float currentFallGravity;

	private float accumulatedFallVelocity;

	private float currentCustomGravitySpeed;

	private float fallGravityStartHeight;

	private bool fallDamageActive;

	private bool fallDamageDisabled;

	private bool wasAirborneLastFrame;

	private float vehicleUprightAngle;

	private float uprightMultiplier;

	private float stairClimbBoost;

	private float stairAssistActiveTimer;

	private float stairAssistCooldown;

	private Vector3 horizontalVelocity;

	private float currentSpeed;

	private bool isAnyWheelGrounded;

	private bool isVehicleAirborne;

	private float wallAheadScale;

	private float[] pitchHistory = new float[50];

	private int pitchHistoryIndex;

	private int pitchHistoryFillCount;

	private float airborneAnimatedPeakTarget;

	private float currentPitchAngle;

	private PlayerAvatar currentDriver;

	private bool currentDriverFullyMounted;

	private float inputY;

	private bool hasAnySeatedPlayerCached;

	private float dismountLowSpeedTimer;

	private bool dismountedDefaultMaterial;

	private bool unmountedFrictionActive;

	private bool unmountedFrictionWaitingForSlow;

	private float unmountedFrictionEaseTimer;

	private float honkCooldownTimer;

	private AudioSource activeHonkSource;

	private int activeHonkSeatIndex = -1;

	private float activeHonkPitch = 1f;

	private static int emissionColorID = -1;

	private static int layerMaskDefaultPhysGrab = -1;

	private static int layerMaskDefaultEnemyPlayer = -1;

	private static int layerMaskGroundCheck = -1;

	private static int layerMaskPhysGrabObject = -1;

	private static List<ItemVehicle> allActiveVehicles = new List<ItemVehicle>();

	private static Dictionary<Transform, CachedComponents> componentCache = new Dictionary<Transform, CachedComponents>();

	private static float componentCacheClearTimer;

	private Material cachedFrontLightMaterial;

	private Material cachedBackLightMaterial;

	private float torqueOverrideTimer;

	private Quaternion torqueOverrideRotation;

	internal float torqueOverrideSpring = 300f;

	internal float torqueOverrideDamping = 25f;

	private float activeTorqueOverrideSpring;

	private float activeTorqueOverrideDamping;

	private float yawOverrideTimer;

	private Vector3 yawOverrideDirection;

	private float pitchOverrideTimer;

	private float pitchOverrideAngle;

	private float customGravityOverrideTimer;

	private float loopModeOverrideTimer;

	private float cameraLookForwardOverrideTimer;

	public VehicleGamepad gamepad = new VehicleGamepad();

	private PlayerAvatar gamepadDriver;

	private Vector3 gamepadSteeringDirection;

	private const float RumbleEnginePower = 0.12f;

	private const float RumbleThrottlePower = 0.045f;

	private const float RumbleRoadPower = 0.035f;

	private const float RumbleTirePower = 0.18f;

	private const float RumbleBrakePower = 0.14f;

	private const float RumbleBumpPower = 0.07f;

	private const float RumbleLowPowerMax = 0.24f;

	private const float RumbleHighPowerMax = 0.35f;

	private readonly RaycastHit[] rumbleGroundHits = new RaycastHit[8];

	private float rumbleEnginePhase;

	private float rumbleTravel;

	private float rumbleGroundedTimer;

	private float rumbleLowPower;

	private float rumbleHighPower;

	private float aiControlTimer;

	private float aiControlInputThrottle;

	private float aiControlInputSteer;

	private Vector3 aiControlForwardReference = Vector3.forward;

	private PhysGrabObject aiRiderPhysObj;

	private EnemyTick aiRiderClaimant;

	private float aiRiderClaimTimer;

	private float aiTumbleImmuneTimer;

	private float aiDriftOverrideTimer;

	private float aiDriftOverrideDirection;

	private Collider[] aiRiderIgnoredColliders;

	private Collider[] aiVehicleAllColliders;

	private float aiRiderIgnoreTimer;

	private float tuningSpeedMultiplier = 1f;

	private float tuningAccelerationMultiplier = 1f;

	private float tuningSteeringMultiplier = 1f;

	private float tuningDriftBoostMultiplier = 1f;

	private float tuningYawMultiplier = 1f;

	private float originalMaxForwardSpeed;

	private float originalMaxReverseSpeed;

	private float originalHyperMaxSpeed;

	private float originalDriftMaxSpeed;

	private float originalForwardAcceleration;

	private float originalHyperAcceleration;

	private float originalSteeringSpeed;

	private float originalYawSpringStrength;

	private float originalDriftForce;

	private float originalDriftExitBoost;

	private float originalDriftBoostLevel1ForwardBoost;

	private float originalDriftBoostLevel2ForwardBoost;

	private float originalDriftBoostLevel3ForwardBoost;

	private float originalDriftDrag;

	private float originalDriftLowSpeedDrag;

	[HideInInspector]
	public float catchUpMultiplier = 1f;

	private float racingOutsideRaceForceCompensation = 1f;

	private float draftingRaycastTimer;

	private float draftingActiveTimer;

	private float vehicleUIKmh;

	private Vector3 VehicleUp
	{
		get
		{
			if (!(loopModeOverrideTimer > 0f))
			{
				return Vector3.up;
			}
			return base.transform.up;
		}
	}

	private Vector3 VehicleDown
	{
		get
		{
			if (!(loopModeOverrideTimer > 0f))
			{
				return Vector3.down;
			}
			return -base.transform.up;
		}
	}

	private bool GamepadControlActive
	{
		get
		{
			if (!AIControlActive && gamepad.currentState != VehicleGamepad.State.Keyboard && (bool)Driver && Driver.isLocal)
			{
				return DriverFullyMounted;
			}
			return false;
		}
	}

	private float ControlThrottle
	{
		get
		{
			if (!AIControlActive)
			{
				if (!Driver)
				{
					return 0f;
				}
				return Driver.InputDirectionRaw.z;
			}
			return aiControlInputThrottle;
		}
	}

	internal bool AIControlActive => aiControlTimer > 0f;

	internal bool AITumbleImmune => aiTumbleImmuneTimer > 0f;

	internal Transform AIDriverSeat
	{
		get
		{
			if (seats == null || seats.Length == 0 || !seats[0].seatTransform)
			{
				return base.transform;
			}
			return seats[0].seatTransform;
		}
	}

	internal Transform AIDriverGrabPoint
	{
		get
		{
			if (seats == null || seats.Length == 0 || !seats[0].grabPoint)
			{
				return AIDriverSeat;
			}
			return seats[0].grabPoint;
		}
	}

	private bool HasDriverControl
	{
		get
		{
			if (!AIControlActive)
			{
				if ((bool)currentDriver)
				{
					return currentDriverFullyMounted;
				}
				return false;
			}
			return true;
		}
	}

	private float ControlInputX
	{
		get
		{
			if (!AIControlActive)
			{
				if (!Driver)
				{
					return 0f;
				}
				return Driver.InputDirectionRaw.x;
			}
			return aiControlInputSteer;
		}
	}

	private Vector3 ControlCameraForward
	{
		get
		{
			if (!AIControlActive)
			{
				return Driver.localCamera.GetOverrideTransform().forward;
			}
			return aiControlForwardReference;
		}
	}

	private PlayerAvatar Driver
	{
		get
		{
			if (seats == null || seats.Length == 0)
			{
				return null;
			}
			PlayerAvatar seatedPlayer = seats[0].seatedPlayer;
			if (!PlayerPhysicsReady(seatedPlayer))
			{
				return null;
			}
			return seatedPlayer;
		}
	}

	private bool DriverFullyMounted
	{
		get
		{
			if (seats == null || seats.Length == 0)
			{
				return false;
			}
			if (seats[0].seatedPlayer == null)
			{
				return false;
			}
			if (seats[0].reachedFirstMount || seats[0].firstMountTransform == null)
			{
				return seats[0].mountFinishTimer <= 0f;
			}
			return false;
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Init()
	{
		emissionColorID = -1;
		layerMaskDefaultPhysGrab = -1;
		layerMaskDefaultEnemyPlayer = -1;
		layerMaskGroundCheck = -1;
		layerMaskPhysGrabObject = -1;
		allActiveVehicles = new List<ItemVehicle>();
		componentCache = new Dictionary<Transform, CachedComponents>();
		componentCacheClearTimer = 0f;
	}

	private static void InitCachedStatics()
	{
		if (emissionColorID == -1)
		{
			emissionColorID = Shader.PropertyToID("_EmissionColor");
			layerMaskDefaultPhysGrab = LayerMask.GetMask("Default", "PhysGrabObject");
			layerMaskDefaultEnemyPlayer = LayerMask.GetMask("Default", "Enemy", "Player");
			layerMaskGroundCheck = LayerMask.GetMask("Default", "PhysGrabObject", "PhysGrabObjectHinge", "PhysGrabObjectCart");
			layerMaskPhysGrabObject = LayerMask.GetMask("PhysGrabObject");
		}
	}

	private static CachedComponents GetCachedComponents(Collider _col)
	{
		Transform key = _col.transform;
		if (componentCache.TryGetValue(key, out var value) && value.initialized)
		{
			return value;
		}
		value = new CachedComponents
		{
			vehicle = _col.GetComponentInParent<ItemVehicle>(),
			enemy = _col.GetComponentInParent<Enemy>(),
			enemyRigidbody = _col.GetComponentInParent<EnemyRigidbody>(),
			valuable = _col.GetComponentInParent<ValuableObject>(),
			playerTumble = _col.GetComponentInParent<PlayerTumble>(),
			playerAvatar = _col.GetComponentInParent<PlayerAvatar>(),
			playerController = _col.GetComponentInParent<PlayerController>(),
			initialized = true
		};
		componentCache[key] = value;
		return value;
	}

	internal void OverrideDisableCustomGravity(float _duration)
	{
		customGravityOverrideTimer = _duration;
	}

	internal void OverrideLoopMode(float _duration)
	{
		loopModeOverrideTimer = _duration;
	}

	internal void OverrideCameraLookForward(float _duration)
	{
		cameraLookForwardOverrideTimer = _duration;
	}

	private void GamepadInputReset()
	{
		gamepad.InputReset();
		gamepadDriver = null;
		GamepadCameraReset();
		smoothedSteeringTargetInitialized = false;
	}

	private void GamepadInputUpdate()
	{
		PlayerAvatar driver = Driver;
		if (gamepadDriver != driver)
		{
			GamepadInputReset();
			gamepadDriver = driver;
		}
		if (!driver || !driver.isLocal || !InputManager.instance)
		{
			return;
		}
		VehicleGamepad.State num = gamepad.currentState;
		if (InputManager.instance.CurrentMode == InputModes.Gamepad)
		{
			InputManager.instance.OverrideVehicleGamepad();
			if (currentState == State.Active && DriverFullyMounted && !driver.isDisabled && !AIControlActive)
			{
				InputManager.instance.VehicleGamepadInputUpdate(gamepad);
			}
			else
			{
				gamepad.InputUpdate(Vector2.zero, 0f, 0f, leftShoulder: false, rightShoulder: false);
			}
		}
		else
		{
			gamepad.InputReset();
		}
		bool flag = num != gamepad.currentState;
		bool flag2 = num == VehicleGamepad.State.Keyboard || gamepad.currentState == VehicleGamepad.State.Keyboard;
		if (flag & flag2)
		{
			smoothedSteeringTargetInitialized = false;
			GamepadCameraReset();
		}
	}

	internal Vector3 GamepadInputDirectionGet(PlayerAvatar player, Vector3 input)
	{
		if (!player || !player.isLocal || Driver != player || !InputManager.instance)
		{
			return input;
		}
		GamepadInputUpdate();
		if (!InputManager.instance.VehicleInputAllowed())
		{
			return Vector3.zero;
		}
		if (gamepad.currentState == VehicleGamepad.State.Keyboard)
		{
			return input;
		}
		return new Vector3(gamepad.DriftDirection, 0f, gamepad.throttle);
	}

	private void GamepadCameraReset()
	{
		gamepadSteeringDirection = Vector3.zero;
		gamepad.CameraTurnReset();
	}

	private void GamepadCameraUpdate(PlayerAvatar player)
	{
		if (!GamepadControlActive || currentState != State.Active)
		{
			GamepadCameraReset();
			return;
		}
		if (!CameraAim.Instance || !player.localCamera)
		{
			GamepadCameraReset();
			return;
		}
		if (!InputManager.instance.VehicleGamepadLookAllowed())
		{
			GamepadCameraReset();
			return;
		}
		Vector3 normalized = Vector3.ProjectOnPlane(base.transform.forward, Vector3.up).normalized;
		if (normalized.sqrMagnitude < 0.01f)
		{
			GamepadCameraReset();
			return;
		}
		if (gamepadSteeringDirection.sqrMagnitude < 0.01f)
		{
			gamepadSteeringDirection = normalized;
		}
		float vehicleYaw = Mathf.Atan2(normalized.x, normalized.z) * 57.29578f;
		float yaw = Mathf.Atan2(gamepadSteeringDirection.x, gamepadSteeringDirection.z) * 57.29578f;
		float num = currentSpeed * 7.2f;
		float num2 = Mathf.Max(maxSpeedKmh * catchUpMultiplier, 1f);
		float speedRatio = num / num2;
		float turnSpeedMultiplier = gamepad.CameraTurnSpeedUpdate(isDrifting, Time.deltaTime);
		float num3 = gamepad.SteeringYawGet(yaw, vehicleYaw, speedRatio, Time.deltaTime, turnSpeedMultiplier);
		if (isDrifting)
		{
			DriftSteeringOffsetsGet(out var steerOffset, out var yawOffset);
			float yawOffset2 = steerOffset + yawOffset;
			num3 = gamepad.DriftCameraYawGet(yaw, num3, vehicleYaw, yawOffset2, Time.deltaTime);
		}
		yaw = num3;
		gamepadSteeringDirection = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
		Transform overrideTransform = player.localCamera.GetOverrideTransform();
		float look = InputManager.instance.VehicleGamepadLookGet();
		Vector3 vector = Quaternion.Euler(gamepad.CameraPitchGet(look, InputManager.instance.AimInvertVerticalGet()), yaw, 0f) * Vector3.forward;
		Vector3 position = overrideTransform.position + vector * 10f;
		CameraAim.Instance.AimTargetSoftSet(position, 0.1f, 12f, 12f, base.gameObject, 50);
	}

	internal void AIRiderClaim(EnemyTick _tick)
	{
		aiRiderClaimant = _tick;
		aiRiderClaimTimer = 0.5f;
	}

	internal bool AIRiderClaimedByOther(EnemyTick _tick)
	{
		if (aiRiderClaimTimer <= 0f)
		{
			return false;
		}
		if ((bool)aiRiderClaimant)
		{
			return aiRiderClaimant != _tick;
		}
		return false;
	}

	internal void AIOverrideTumbleImmune(float _duration)
	{
		if (_duration > aiTumbleImmuneTimer)
		{
			aiTumbleImmuneTimer = _duration;
		}
	}

	internal void AIOverrideDrift(float _direction, float _duration)
	{
		aiDriftOverrideDirection = _direction;
		if (_duration > aiDriftOverrideTimer)
		{
			aiDriftOverrideTimer = _duration;
		}
	}

	internal void OverrideAIControl(PhysGrabObject _rider, float _throttle, float _steer, Vector3 _forwardReference)
	{
		aiRiderPhysObj = _rider;
		aiControlInputThrottle = Mathf.Clamp(_throttle, -1f, 1f);
		aiControlInputSteer = Mathf.Clamp(_steer, -1f, 1f);
		if (_forwardReference.sqrMagnitude > 0.001f)
		{
			aiControlForwardReference = _forwardReference.normalized;
		}
		aiControlTimer = 0.25f;
	}

	private void AIControlReset()
	{
		aiRiderPhysObj = null;
		aiControlInputThrottle = 0f;
		aiControlInputSteer = 0f;
		aiControlForwardReference = base.transform.forward;
		aiDriftOverrideTimer = 0f;
		aiDriftOverrideDirection = 0f;
		driftTimer = 0f;
		driftDirection = 0f;
		driftQueuedWhileAirborne = false;
		if (isDrifting)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SetDriftingRPC", RpcTarget.All, false);
			}
			else
			{
				SetDriftingLocal(_drifting: false);
			}
		}
	}

	internal void AIDriverEjectPlayers()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		for (int i = 0; i < seats.Length; i++)
		{
			PlayerAvatar seatedPlayer = seats[i].seatedPlayer;
			if (!(seatedPlayer == null))
			{
				ClearSeat(i);
				if ((bool)seatedPlayer.physGrabber)
				{
					seatedPlayer.physGrabber.OverrideGrabRelease(physGrabObject.photonView.ViewID);
				}
				if ((bool)seatedPlayer.tumble)
				{
					Vector3 normalized = (Vector3.up * 1.2f - base.transform.forward * 0.5f + base.transform.right * UnityEngine.Random.Range(-0.3f, 0.3f)).normalized;
					seatedPlayer.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
					seatedPlayer.tumble.TumbleForce(normalized * 5f);
					seatedPlayer.tumble.TumbleTorque(-seatedPlayer.transform.right * 5.5f);
				}
			}
		}
	}

	internal void AIRiderCollisionIgnore(Collider[] _riderColliders)
	{
		if (_riderColliders != null)
		{
			if (aiRiderIgnoredColliders != _riderColliders)
			{
				AIRiderCollisionRestore();
				aiRiderIgnoredColliders = _riderColliders;
				AIRiderCollisionSet(_ignore: true);
			}
			aiRiderIgnoreTimer = 0.5f;
		}
	}

	private void AIRiderCollisionSet(bool _ignore)
	{
		if (aiRiderIgnoredColliders == null)
		{
			return;
		}
		if (aiVehicleAllColliders == null)
		{
			aiVehicleAllColliders = GetComponentsInChildren<Collider>(includeInactive: true);
		}
		for (int i = 0; i < aiVehicleAllColliders.Length; i++)
		{
			if (!aiVehicleAllColliders[i])
			{
				continue;
			}
			for (int j = 0; j < aiRiderIgnoredColliders.Length; j++)
			{
				if ((bool)aiRiderIgnoredColliders[j])
				{
					Physics.IgnoreCollision(aiVehicleAllColliders[i], aiRiderIgnoredColliders[j], _ignore);
				}
			}
		}
	}

	private void AIRiderCollisionRestore()
	{
		if (aiRiderIgnoredColliders != null)
		{
			AIRiderCollisionSet(_ignore: false);
			aiRiderIgnoredColliders = null;
		}
	}

	private bool AIRiderHasCollider(Collider _collider)
	{
		if (aiRiderIgnoredColliders == null)
		{
			return false;
		}
		for (int i = 0; i < aiRiderIgnoredColliders.Length; i++)
		{
			if (aiRiderIgnoredColliders[i] == _collider)
			{
				return true;
			}
		}
		return false;
	}

	private void ApplyAIRiderForces()
	{
		if (AIControlActive && (bool)aiRiderPhysObj && (bool)aiRiderPhysObj.rb && seats != null && seats.Length != 0)
		{
			VehicleSeat vehicleSeat = seats[0];
			Rigidbody rigidbody = aiRiderPhysObj.rb;
			aiRiderPhysObj.OverrideZeroGravity(0.2f);
			aiRiderPhysObj.OverrideMass(vehicleSeat.playerMass);
			if ((bool)aiRiderPhysObj.impactDetector)
			{
				aiRiderPhysObj.impactDetector.ImpactDisable(0.2f);
			}
			Vector3 vector = vehicleSeat.seatTransform.position - rigidbody.position;
			if (vector.magnitude > 2f)
			{
				rigidbody.position = vehicleSeat.seatTransform.position;
				rigidbody.rotation = vehicleSeat.seatTransform.rotation;
				rigidbody.linearVelocity = rb.GetPointVelocity(vehicleSeat.seatTransform.position);
				rigidbody.angularVelocity = rb.angularVelocity;
			}
			else
			{
				rigidbody.linearVelocity = rb.GetPointVelocity(rigidbody.position) + vector / Time.fixedDeltaTime * 0.5f;
				rigidbody.angularVelocity = rb.angularVelocity;
				Vector3 torque = SemiFunc.PhysFollowRotation(rigidbody.transform, vehicleSeat.seatTransform.rotation, rigidbody, 1f);
				rigidbody.AddTorque(torque, ForceMode.Impulse);
			}
		}
	}

	private Vector3 FilterUpwardForce(Vector3 force)
	{
		if (force.magnitude < 0.001f)
		{
			return force;
		}
		float num = Vector3.Angle(force.normalized, Vector3.up);
		if (num >= 45f)
		{
			return force;
		}
		if (num <= 10f)
		{
			return Vector3.zero;
		}
		float num2 = Mathf.InverseLerp(10f, 45f, num);
		return force * num2;
	}

	private bool PlayerPhysicsReady(PlayerAvatar _player)
	{
		if ((bool)_player && (bool)_player.tumble)
		{
			return _player.tumble.rb;
		}
		return false;
	}

	public static ItemVehicle GetVehicleForPlayer(PlayerAvatar _player)
	{
		if (!_player)
		{
			return null;
		}
		for (int i = 0; i < allActiveVehicles.Count; i++)
		{
			ItemVehicle itemVehicle = allActiveVehicles[i];
			if (!itemVehicle || itemVehicle.seats == null)
			{
				continue;
			}
			for (int j = 0; j < itemVehicle.seats.Length; j++)
			{
				if (itemVehicle.seats[j].seatedPlayer == _player)
				{
					return itemVehicle;
				}
			}
		}
		return null;
	}

	internal bool MountingInProgress(PlayerAvatar player)
	{
		if (!player || player.isDisabled || currentState == State.Tumbled)
		{
			return false;
		}
		VehicleSeat[] array = seats;
		foreach (VehicleSeat vehicleSeat in array)
		{
			if (vehicleSeat.seatedPlayer == player)
			{
				return vehicleSeat.mountFinishTimer > 0f;
			}
		}
		return false;
	}

	private void MountFinishTick()
	{
		VehicleSeat[] array = seats;
		foreach (VehicleSeat vehicleSeat in array)
		{
			PlayerAvatar seatedPlayer = vehicleSeat.seatedPlayer;
			if (!seatedPlayer || vehicleSeat.mountFinishTimer <= 0f)
			{
				continue;
			}
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				vehicleSeat.mountFinishTimer = Mathf.Max(0f, vehicleSeat.mountFinishTimer - Time.deltaTime);
			}
			if (vehicleSeat.mountFinishTimer <= 0f && !ArenaRace.instance && SemiFunc.IsMasterClientOrSingleplayer())
			{
				if ((bool)seatedPlayer.tumble && (bool)seatedPlayer.tumble.rb)
				{
					seatedPlayer.tumble.rb.linearVelocity = rb.GetPointVelocity(seatedPlayer.tumble.rb.position);
					seatedPlayer.tumble.rb.angularVelocity = rb.angularVelocity;
				}
				seatedPlayer.physGrabber.OverrideGrabRelease(physGrabObject.photonView.ViewID);
				ClearSeat(Array.IndexOf(seats, vehicleSeat));
			}
			else
			{
				if (seatedPlayer.isDisabled || currentState == State.Tumbled || !PlayerPhysicsReady(seatedPlayer))
				{
					continue;
				}
				Rigidbody rigidbody = seatedPlayer.tumble.rb;
				float num = Vector3.Distance(rigidbody.position, vehicleSeat.seatTransform.position);
				float magnitude = (rigidbody.linearVelocity - rb.GetPointVelocity(rigidbody.position)).magnitude;
				float num2 = Quaternion.Angle(rigidbody.rotation, vehicleSeat.seatTransform.rotation);
				if ((vehicleSeat.reachedFirstMount || !vehicleSeat.firstMountTransform) && num <= 0.15f && magnitude <= 1f && num2 <= 15f)
				{
					vehicleSeat.mountSettleTimer += Time.deltaTime;
					if (vehicleSeat.mountSettleTimer >= 0.1f && SemiFunc.IsMasterClientOrSingleplayer())
					{
						int num3 = Array.IndexOf(seats, vehicleSeat);
						if (SemiFunc.IsMultiplayer())
						{
							photonView.RPC("FinishSeatMountRPC", RpcTarget.All, num3, seatedPlayer.photonView.ViewID);
						}
						else
						{
							FinishSeatMountRPC(num3, seatedPlayer.photonView.ViewID);
						}
						continue;
					}
				}
				else
				{
					vehicleSeat.mountSettleTimer = 0f;
				}
				vehicleSeat.grabbedTimer = Mathf.Max(vehicleSeat.grabbedTimer, 0.5f);
				vehicleSeat.takeASeatTimer = Mathf.Max(vehicleSeat.takeASeatTimer, 0.2f);
				if (seatedPlayer.isLocal)
				{
					PlayerController.instance.tumbleInputDisableTimer = Mathf.Max(PlayerController.instance.tumbleInputDisableTimer, 0.2f);
				}
			}
		}
	}

	public static PlayerAvatar GetSeatedDriverForPhysObject(PhysGrabObject _physObject)
	{
		if (!_physObject)
		{
			return null;
		}
		for (int i = 0; i < allActiveVehicles.Count; i++)
		{
			ItemVehicle itemVehicle = allActiveVehicles[i];
			if (!itemVehicle || itemVehicle.physGrabObject != _physObject)
			{
				continue;
			}
			if (itemVehicle.seats == null)
			{
				return null;
			}
			for (int j = 0; j < itemVehicle.seats.Length; j++)
			{
				if (itemVehicle.seats[j].seatedPlayer != null)
				{
					return itemVehicle.seats[j].seatedPlayer;
				}
			}
			return null;
		}
		return null;
	}

	private void OnEnable()
	{
		allActiveVehicles.Add(this);
	}

	private void OnDisable()
	{
		GamepadInputReset();
		DrivingRumbleReset();
		allActiveVehicles.Remove(this);
		AIRiderCollisionRestore();
	}

	private void Awake()
	{
		photonView = GetComponent<PhotonView>();
		if (!rb)
		{
			rb = GetComponent<Rigidbody>();
		}
		bumperCarPairCooldowns = new Dictionary<int, float>();
		pitchHistory = new float[50];
		pitchHistoryFillCount = 0;
	}

	private void Start()
	{
		StartCoroutine(LateStart());
		InitCachedStatics();
		SetState(State.Idle);
		fakeVelocities = GetComponent<FakeVelocities>();
		nonLocalPhotonTransformView = GetComponent<PhotonTransformView>();
		sparkLayerMask = SemiFunc.LayerMaskGetVisionObstruct();
		nonLocalMeshPredictionWallLayer = LayerMask.NameToLayer("Default");
		if ((bool)sparkParticlesLeft)
		{
			sparkLeftAllParticles = sparkParticlesLeft.GetComponentsInChildren<ParticleSystem>();
			sparkLeftDefaultEmissions = new float[sparkLeftAllParticles.Length];
			sparkLeftDefaultMaxParticles = new int[sparkLeftAllParticles.Length];
			for (int i = 0; i < sparkLeftAllParticles.Length; i++)
			{
				sparkLeftDefaultEmissions[i] = sparkLeftAllParticles[i].emission.rateOverTime.constant;
				sparkLeftDefaultMaxParticles[i] = sparkLeftAllParticles[i].main.maxParticles;
			}
		}
		if ((bool)sparkParticlesRight)
		{
			sparkRightAllParticles = sparkParticlesRight.GetComponentsInChildren<ParticleSystem>();
			sparkRightDefaultEmissions = new float[sparkRightAllParticles.Length];
			sparkRightDefaultMaxParticles = new int[sparkRightAllParticles.Length];
			for (int j = 0; j < sparkRightAllParticles.Length; j++)
			{
				sparkRightDefaultEmissions[j] = sparkRightAllParticles[j].emission.rateOverTime.constant;
				sparkRightDefaultMaxParticles[j] = sparkRightAllParticles[j].main.maxParticles;
			}
		}
		itemBattery = GetComponent<ItemBattery>();
		physGrabObject = GetComponent<PhysGrabObject>();
		grabArea = GetComponent<PhysGrabObjectGrabArea>();
		explosionScript = GetComponent<ParticleScriptExplosion>();
		originalMaxForwardSpeed = maxForwardSpeed;
		originalMaxReverseSpeed = maxReverseSpeed;
		originalHyperMaxSpeed = hyperMaxSpeed;
		originalDriftMaxSpeed = driftMaxSpeed;
		originalForwardAcceleration = forwardAcceleration;
		originalHyperAcceleration = hyperAcceleration;
		originalSteeringSpeed = steeringSpeed;
		originalYawSpringStrength = yawSpringStrength;
		originalDriftForce = driftForce;
		originalDriftExitBoost = driftExitBoost;
		originalDriftBoostLevel1ForwardBoost = driftBoostLevel1ForwardBoost;
		originalDriftBoostLevel2ForwardBoost = driftBoostLevel2ForwardBoost;
		originalDriftBoostLevel3ForwardBoost = driftBoostLevel3ForwardBoost;
		originalDriftDrag = driftDrag;
		originalDriftLowSpeedDrag = driftLowSpeedDrag;
		if ((bool)steeringTransform)
		{
			steeringOriginalRotation = steeringTransform.localRotation;
			steeringSpring = new SpringQuaternion();
			steeringSpring.speed = steeringSpeed;
			steeringSpring.damping = steeringDamping;
			steeringSpring.maxAngle = 80f;
			steeringSpring.clamp = true;
		}
		prevBatteryLife = (itemBattery ? itemBattery.batteryLife : 100f);
		InitializeDestructionStates();
		smoothDragCurrent = driftDragDefault;
		smoothDragTarget = driftDragDefault;
		smoothAngularDragCurrent = (rb ? rb.angularDamping : 5f);
		smoothAngularDragTarget = smoothAngularDragCurrent;
		if ((bool)meshTransform)
		{
			meshOriginalParent = meshTransform.parent;
			meshOriginalLocalPosition = meshTransform.localPosition;
			meshOriginalLocalRotation = meshTransform.localRotation;
			meshPreviousPosition = meshOriginalParent.position;
			meshPreviousRotation = meshOriginalParent.rotation;
		}
		if ((bool)grabMesh)
		{
			grabMaterial = grabMesh.material;
		}
		Renderer[] array = new Renderer[3] { hoverEffectRenderer, hoverEffectFrontRenderer, hoverEffectBackRenderer };
		List<Material> list = new List<Material>();
		List<Transform> list2 = new List<Transform>();
		for (int k = 0; k < array.Length; k++)
		{
			if ((bool)array[k])
			{
				list.Add(array[k].material);
				list2.Add(array[k].transform);
			}
		}
		hoverEffectMaterials = list.ToArray();
		hoverEffectTransforms = list2.ToArray();
		hoverEffectNoiseSeeds = new float[hoverEffectTransforms.Length];
		hoverEffectOriginalScales = new Vector3[hoverEffectTransforms.Length];
		for (int l = 0; l < hoverEffectTransforms.Length; l++)
		{
			hoverEffectNoiseSeeds[l] = UnityEngine.Random.Range(0f, 1000f);
			hoverEffectOriginalScales[l] = hoverEffectTransforms[l].localScale;
		}
		if ((bool)frontLightRenderer)
		{
			cachedFrontLightMaterial = frontLightRenderer.material;
		}
		if ((bool)backLightRenderer)
		{
			cachedBackLightMaterial = backLightRenderer.material;
		}
		int num = Mathf.CeilToInt(9f) + 1;
		impactVelocityHistory = new float[num];
		impactVelocityDirectionHistory = new Vector3[num];
		lastPositionForDistanceTracking = base.transform.position;
		if ((bool)impactTransform)
		{
			impactTransform.SetParent(null);
		}
	}

	private IEnumerator LateStart()
	{
		while (!LevelGenerator.Instance.Generated)
		{
			yield return new WaitForSeconds(0.1f);
		}
		if ((bool)ArenaRace.instance)
		{
			fallDamageDisabled = true;
			ItemAttributes component = GetComponent<ItemAttributes>();
			if ((bool)component)
			{
				component.disableUI = true;
			}
			if ((bool)itemBattery)
			{
				itemBattery.suppressBatteryUI = true;
			}
		}
	}

	private void OnDestroy()
	{
		if ((bool)impactTransform)
		{
			UnityEngine.Object.Destroy(impactTransform.gameObject);
		}
		if ((bool)meshTransform && meshDeparented)
		{
			UnityEngine.Object.Destroy(meshTransform.gameObject);
		}
		if (seats == null)
		{
			return;
		}
		for (int i = 0; i < seats.Length; i++)
		{
			if (seats[i] != null && (bool)seats[i].seatedPlayer)
			{
				seats[i].seatedPlayer.playerAvatarVisuals.MountSeatVisualClear();
			}
		}
	}

	private void UpdateCatchUpMultiplier()
	{
		if (!ArenaRace.instance || ArenaRace.instance.currentState != ArenaRace.States.RaceActive || !ArenaRace.instance.crownActivated)
		{
			catchUpMultiplier = 1f;
			draftingActiveTimer = 0f;
			return;
		}
		Vector3 crownCurrentPosition = ArenaRace.instance.crownCurrentPosition;
		float value = Vector2.Distance(new Vector2(base.transform.position.x, base.transform.position.z), new Vector2(crownCurrentPosition.x, crownCurrentPosition.z));
		float num = Mathf.Lerp(1f, 1.2f, Mathf.InverseLerp(10f, 20f, value));
		draftingRaycastTimer -= Time.deltaTime;
		if (draftingRaycastTimer <= 0f)
		{
			draftingRaycastTimer = 0.2f;
			if (Physics.Raycast(base.transform.position, base.transform.forward, out var hitInfo, 8f))
			{
				ItemVehicle componentInParent = hitInfo.collider.GetComponentInParent<ItemVehicle>();
				if ((bool)componentInParent && componentInParent != this)
				{
					draftingActiveTimer = 0.5f;
				}
			}
		}
		if (draftingActiveTimer > 0f)
		{
			draftingActiveTimer -= Time.deltaTime;
			catchUpMultiplier = Mathf.MoveTowards(catchUpMultiplier, 1.2f, 1f / 15f * Time.deltaTime);
		}
		else if (catchUpMultiplier > num)
		{
			catchUpMultiplier = Mathf.MoveTowards(catchUpMultiplier, num, 1f / 15f * Time.deltaTime);
		}
		else
		{
			catchUpMultiplier = num;
		}
	}

	private void ApplyTuningMultipliers()
	{
		UpdateCatchUpMultiplier();
		int num;
		float num2;
		if (isRacingVehicle && !ArenaRace.instance && !AIControlActive)
		{
			num = ((!AITumbleImmune) ? 1 : 0);
			if (num != 0)
			{
				num2 = speedWhenNotInARace;
				goto IL_003e;
			}
		}
		else
		{
			num = 0;
		}
		num2 = 1f;
		goto IL_003e;
		IL_003e:
		float num3 = num2;
		if (num != 0 && speedWhenNotInARace > 0.0001f)
		{
			_ = 1f / speedWhenNotInARace;
		}
		racingOutsideRaceForceCompensation = ((num3 > 0.0001f) ? (1f / num3) : 1f);
		maxForwardSpeed = originalMaxForwardSpeed * tuningSpeedMultiplier * catchUpMultiplier * num3;
		maxReverseSpeed = originalMaxReverseSpeed * tuningSpeedMultiplier * num3;
		hyperMaxSpeed = originalHyperMaxSpeed * tuningSpeedMultiplier * catchUpMultiplier * num3;
		driftMaxSpeed = originalDriftMaxSpeed * tuningSpeedMultiplier * catchUpMultiplier * num3;
		forwardAcceleration = originalForwardAcceleration * tuningAccelerationMultiplier * catchUpMultiplier;
		hyperAcceleration = originalHyperAcceleration * tuningAccelerationMultiplier * catchUpMultiplier;
		steeringSpeed = originalSteeringSpeed * tuningSteeringMultiplier;
		yawSpringStrength = originalYawSpringStrength * tuningYawMultiplier;
		driftForce = originalDriftForce * tuningSpeedMultiplier * catchUpMultiplier * num3;
		driftExitBoost = originalDriftExitBoost * tuningDriftBoostMultiplier * catchUpMultiplier * num3;
		driftBoostLevel1ForwardBoost = originalDriftBoostLevel1ForwardBoost * tuningDriftBoostMultiplier * catchUpMultiplier * num3;
		driftBoostLevel2ForwardBoost = originalDriftBoostLevel2ForwardBoost * tuningDriftBoostMultiplier * catchUpMultiplier * num3;
		driftBoostLevel3ForwardBoost = originalDriftBoostLevel3ForwardBoost * tuningDriftBoostMultiplier * catchUpMultiplier * num3;
		driftDrag = originalDriftDrag;
		driftLowSpeedDrag = originalDriftLowSpeedDrag;
	}

	private void Update()
	{
		MountFinishTick();
		NetworkExtrapolateTick();
		GamepadInputUpdate();
		if ((bool)Driver && Driver.isLocal)
		{
			GamepadCameraUpdate(Driver);
		}
		LocalMeshUpdate();
		GrabberVisualOverrideAllSeated();
		if (Time.time > componentCacheClearTimer)
		{
			componentCache.Clear();
			componentCacheClearTimer = Time.time + 5f;
		}
		if (physGrabObject.grabbed)
		{
			foreach (PhysGrabber item in physGrabObject.playerGrabbing)
			{
				item.OverrideDisableGrabLookAt(0.2f);
			}
			physGrabObject.OverrideKnockOutOfGrabDisable(0.2f);
		}
		ApplyTuningMultipliers();
		if (aiControlTimer > 0f)
		{
			aiControlTimer -= Time.deltaTime;
			if (aiControlTimer <= 0f)
			{
				AIControlReset();
			}
		}
		if (aiRiderClaimTimer > 0f)
		{
			aiRiderClaimTimer -= Time.deltaTime;
			if (aiRiderClaimTimer <= 0f)
			{
				aiRiderClaimant = null;
			}
		}
		if (aiTumbleImmuneTimer > 0f)
		{
			aiTumbleImmuneTimer -= Time.deltaTime;
		}
		if (aiDriftOverrideTimer > 0f)
		{
			aiDriftOverrideTimer -= Time.deltaTime;
		}
		if (aiRiderIgnoreTimer > 0f)
		{
			aiRiderIgnoreTimer -= Time.deltaTime;
			if (aiRiderIgnoreTimer <= 0f)
			{
				AIRiderCollisionRestore();
			}
		}
		bool flag = false;
		for (int i = 0; i < seats.Length; i++)
		{
			VehicleSeat vehicleSeat = seats[i];
			if ((bool)ArenaRace.instance && vehicleSeat.seatedPlayer != null)
			{
				vehicleSeat.grabbedTimer = 1f;
				flag = true;
			}
			else if (vehicleSeat.grabbedTimer > 0f)
			{
				vehicleSeat.grabbedTimer -= Time.deltaTime;
				flag = true;
			}
			else if (vehicleSeat.seatedPlayer != null && SemiFunc.IsMasterClientOrSingleplayer())
			{
				ClearSeat(i);
			}
			if (vehicleSeat.takeASeatTimer > 0f)
			{
				vehicleSeat.takeASeatTimer -= Time.deltaTime;
			}
		}
		hasAnySeatedPlayerCached = false;
		localPlayerIsMounted = false;
		for (int j = 0; j < seats.Length; j++)
		{
			if (seats[j].seatedPlayer != null)
			{
				hasAnySeatedPlayerCached = true;
				if (seats[j].seatedPlayer.isLocal)
				{
					localPlayerIsMounted = true;
				}
			}
		}
		soundEffectVolume = (localPlayerIsMounted ? soundEffectVolumeForMountedPlayer : soundEffectVolumeForOthers);
		if (!hasAnySeatedPlayerCached && !AIControlActive && !physGrabObject.grabbed)
		{
			if ((fakeVelocities ? fakeVelocities.velocity.magnitude : 0f) < 1f)
			{
				dismountLowSpeedTimer += Time.deltaTime;
				if (dismountLowSpeedTimer >= 1f && !dismountedDefaultMaterial)
				{
					physGrabObject.OverrideMaterial(SemiFunc.PhysicMaterialDefault(), 0.2f);
					dismountedDefaultMaterial = true;
				}
			}
			else
			{
				dismountLowSpeedTimer = 0f;
			}
			Vector3 vector = (fakeVelocities ? fakeVelocities.velocity : Vector3.zero);
			float magnitude = new Vector3(vector.x, 0f, vector.z).magnitude;
			if (!unmountedFrictionActive)
			{
				if (unmountedFrictionWaitingForSlow)
				{
					if (magnitude < 1f)
					{
						unmountedFrictionActive = true;
						unmountedFrictionWaitingForSlow = false;
					}
				}
				else if (magnitude < 4f)
				{
					unmountedFrictionActive = true;
				}
				else
				{
					unmountedFrictionWaitingForSlow = true;
				}
			}
			if (unmountedFrictionActive)
			{
				unmountedFrictionEaseTimer = Mathf.Min(unmountedFrictionEaseTimer + Time.deltaTime, 1f);
			}
		}
		else
		{
			dismountLowSpeedTimer = 0f;
			dismountedDefaultMaterial = false;
			unmountedFrictionActive = false;
			unmountedFrictionWaitingForSlow = false;
			unmountedFrictionEaseTimer = 0f;
		}
		bool flag2 = (bool)itemBattery && itemBattery.batteryLife <= 0f && fireWarningTimer <= 0f;
		if (currentState != State.Tumbled)
		{
			if ((flag || AIControlActive || AITumbleImmune) && !flag2)
			{
				SetState(State.Active);
			}
			else
			{
				SetState(State.Idle);
			}
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && currentState == State.Active && !AITumbleImmune)
		{
			if (Vector3.Dot(base.transform.up, VehicleUp) < 0f)
			{
				upsideDownTimer += Time.deltaTime;
				if (upsideDownTimer >= upsideDownTumbleThreshold)
				{
					TumbleVehicle(upsideDownTumbleDuration);
					upsideDownTimer = 0f;
				}
			}
			else
			{
				upsideDownTimer = 0f;
			}
		}
		else
		{
			upsideDownTimer = 0f;
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && currentState == State.Active && (bool)rb && !isDrifting && !AIControlActive && !AITumbleImmune)
		{
			Vector3 linearVelocity = rb.linearVelocity;
			linearVelocity.y = 0f;
			if (linearVelocity.magnitude > 5f)
			{
				Vector3 forward = base.transform.forward;
				forward.y = 0f;
				forward.Normalize();
				if (Vector3.Dot(linearVelocity.normalized, forward) < 0.2f)
				{
					velocityMismatchTimer += Time.deltaTime;
					if (velocityMismatchTimer >= 0.5f)
					{
						TumbleVehicle(UnityEngine.Random.Range(1f, 2f));
						velocityMismatchTimer = 0f;
					}
				}
				else
				{
					velocityMismatchTimer = 0f;
				}
			}
			else
			{
				velocityMismatchTimer = 0f;
			}
		}
		else
		{
			velocityMismatchTimer = 0f;
		}
		UpdateDestructionState();
		UpdateValuableBoxExplosion();
		DamageParticlesTick();
		UpdateSparks();
		UpdateHurtColliderTimer();
		UpdateEnemyHitCooldownTimers();
		if (stateTimer <= stateTimerMax)
		{
			stateTimer += Time.deltaTime;
		}
		if (lookAtTimer > 0f)
		{
			lookAtTimer -= Time.deltaTime;
		}
		if (vehicleExistenceTimer < 3f)
		{
			vehicleExistenceTimer += Time.deltaTime;
		}
		StateMachine();
		DrivingRumbleUpdate();
		LoopFailsafe();
		Vector3 linearVelocity2 = rb.linearVelocity;
		linearVelocity2.y = 0f;
		float num = maxForwardSpeed + hyperMaxSpeed;
		float t = Mathf.Clamp01(linearVelocity2.magnitude / num);
		float num2 = Mathf.Lerp(minEnginePitch, maxEnginePitch, t);
		float num3 = 0f;
		float num4 = (fakeVelocities ? fakeVelocities.velocity.y : 0f);
		if (num4 > 0f && velocityPitchUpForce > 0f)
		{
			num3 += Mathf.Clamp(num4 / velocityPitchUpForce, 0f, 1f) * velocityPitchUpMax;
		}
		else if (num4 < 0f && velocityPitchDownForce > 0f)
		{
			num3 -= Mathf.Clamp((0f - num4) / velocityPitchDownForce, 0f, 1f) * velocityPitchDownMax;
		}
		if (velocityPitchYawForce > 0f)
		{
			float num5 = (fakeVelocities ? Mathf.Abs(fakeVelocities.angularVelocity.y) : 0f);
			num3 += Mathf.Clamp(num5 / velocityPitchYawForce, 0f, 1f) * velocityPitchYawMax;
		}
		velocityPitchAudioCurrent = Mathf.SmoothDamp(velocityPitchAudioCurrent, num3, ref velocityPitchAudioVelocity, velocityPitchSmoothTime);
		num2 += velocityPitchAudioCurrent;
		audioEngineLoop.PlayLoop(currentState == State.Active, 2f, 2f, num2, soundEffectVolume);
		audioEngineLoop.Source.dopplerLevel = (localPlayerIsMounted ? 0f : audioEngineLoop.Doppler);
		if (currentState == State.Active && SemiFunc.IsMasterClientOrSingleplayer() && SemiFunc.PerSecond(1f, this))
		{
			float range = Mathf.Lerp(0.5f, 16f, t);
			SemiFunc.EnemyInvestigate(base.transform.position, range);
		}
		hyperSpeedLoop.PlayLoop(goingFastParticlesPlaying, 2f, 2f, 1f, soundEffectVolume);
		hyperSpeedLoop.Source.dopplerLevel = (localPlayerIsMounted ? 0f : hyperSpeedLoop.Doppler);
		float num6 = (fakeVelocities ? Mathf.Abs(fakeVelocities.angularVelocity.y) : 0f);
		bool playing = num6 > 0.5f && currentState == State.Active;
		float num7 = Mathf.Lerp(1f, 2f, Mathf.Clamp01(num6 / 5f));
		smoothTurnPitch = Mathf.Lerp(smoothTurnPitch, num7, Time.deltaTime * 5f);
		turnLoopSound.PlayLoop(playing, 1f, 0.5f, smoothTurnPitch, soundEffectVolume);
		turnLoopSound.Source.dopplerLevel = (localPlayerIsMounted ? 0f : turnLoopSound.Doppler);
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			bool flag3 = continuousAirborneTimer >= 0.5f;
			if (flag3 != airborneWindActive)
			{
				airborneWindActive = flag3;
				if (SemiFunc.IsMultiplayer())
				{
					photonView.RPC("AirborneWindRPC", RpcTarget.Others, airborneWindActive);
				}
			}
		}
		float target = ((base.transform.forward.y >= 0f) ? Mathf.Lerp(0.75f, 1f, Mathf.Clamp01(base.transform.forward.y / 0.7f)) : Mathf.Lerp(0.75f, 1.65f, Mathf.Clamp01((0f - base.transform.forward.y) / 0.7f)));
		airborneWindPitch = Mathf.SmoothDamp(airborneWindPitch, target, ref airborneWindPitchVelocity, 0.3f);
		airborneWindLoop.PlayLoop(airborneWindActive, 1f, 0.1f, airborneWindPitch, soundEffectVolume);
		airborneWindLoop.Source.dopplerLevel = (localPlayerIsMounted ? 0f : airborneWindLoop.Doppler);
		if (hasDrifting)
		{
			float pitchMultiplier = Mathf.Lerp(driftLoopMinPitch, driftLoopMaxPitch, driftIntensity / 10f);
			float t2 = Mathf.Clamp01(new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).magnitude / (maxForwardSpeed + hyperMaxSpeed));
			float volumeMultiplier = soundEffectVolume * Mathf.Lerp(0.1f, 1f, t2);
			driftLoopSound.PlayLoop(isDrifting, 2f, 2f, pitchMultiplier, volumeMultiplier);
			driftLoopSound.Source.dopplerLevel = (localPlayerIsMounted ? 0f : driftLoopSound.Doppler);
			driftLoopLevel1Sound.PlayLoop(isDrifting && driftBoostLevel == 1, 2f, 2f, pitchMultiplier, volumeMultiplier);
			driftLoopLevel1Sound.Source.dopplerLevel = (localPlayerIsMounted ? 0f : driftLoopLevel1Sound.Doppler);
			driftLoopLevel2Sound.PlayLoop(isDrifting && driftBoostLevel == 2, 2f, 2f, pitchMultiplier, volumeMultiplier);
			driftLoopLevel2Sound.Source.dopplerLevel = (localPlayerIsMounted ? 0f : driftLoopLevel2Sound.Doppler);
			driftLoopLevel3Sound.PlayLoop(isDrifting && driftBoostLevel == 3, 2f, 2f, pitchMultiplier, volumeMultiplier);
			driftLoopLevel3Sound.Source.dopplerLevel = (localPlayerIsMounted ? 0f : driftLoopLevel3Sound.Doppler);
			if ((bool)driftLight && this.driftLightSettings != null && this.driftLightSettings.Length != 0)
			{
				if (driftLightFadingIn)
				{
					driftLightLerp = Mathf.MoveTowards(driftLightLerp, 1f, Time.deltaTime / 0.2f);
				}
				else
				{
					driftLightLerp = Mathf.MoveTowards(driftLightLerp, 0f, Time.deltaTime / 0.2f);
					if (driftLightLerp <= 0f)
					{
						driftLight.enabled = false;
					}
				}
				int num8 = Mathf.Clamp(driftBoostLevel, 0, this.driftLightSettings.Length - 1);
				DriftLightSettings driftLightSettings = this.driftLightSettings[num8];
				if (num8 != driftLightCurrentLevel)
				{
					driftLightCurrentLevel = num8;
					driftLightCurrentIntensity = driftLightSettings.intensity * 4f;
				}
				float t3 = 1f - Mathf.Exp(-10f * Time.deltaTime);
				driftLightCurrentColor = Color.Lerp(driftLightCurrentColor, driftLightSettings.color, t3);
				driftLightCurrentIntensity = Mathf.Lerp(driftLightCurrentIntensity, driftLightSettings.intensity, t3);
				driftLightCurrentFlickerAmount = Mathf.Lerp(driftLightCurrentFlickerAmount, driftLightSettings.flickerAmount, t3);
				driftLightCurrentFlickerSpeed = Mathf.Lerp(driftLightCurrentFlickerSpeed, driftLightSettings.flickerSpeed, t3);
				driftLightCurrentPulseIntensity = Mathf.Lerp(driftLightCurrentPulseIntensity, driftLightSettings.pulseIntensity, t3);
				driftLightCurrentPulseSpeed = Mathf.Lerp(driftLightCurrentPulseSpeed, driftLightSettings.pulseSpeed, t3);
				if (driftLight.enabled)
				{
					float num9 = Mathf.PerlinNoise(Time.time * driftLightCurrentFlickerSpeed, 0f) * driftLightCurrentFlickerAmount;
					float num10 = Mathf.Sin(Time.time * driftLightCurrentPulseSpeed) * driftLightCurrentPulseIntensity;
					float num11 = driftLightCurrentIntensity + num9 + num10;
					driftLight.intensity = num11 * driftLightLerp;
					driftLight.color = driftLightCurrentColor;
				}
			}
			if (this.driftLevelSettings != null && this.driftLevelSettings.Length != 0)
			{
				int num12 = Mathf.Clamp(driftBoostLevel, 0, this.driftLevelSettings.Length - 1);
				DriftLevelSettings driftLevelSettings = this.driftLevelSettings[num12];
				float num13 = (isDrifting ? 12.5f : 20f);
				float t4 = 1f - Mathf.Exp((0f - num13) * Time.deltaTime);
				float num14 = (isDrifting ? driftLevelSettings.rollAngle : 0f);
				float num15 = (isDrifting ? driftLevelSettings.yawOffset : 0f);
				driftCurrentRollAngle = Mathf.Lerp(driftCurrentRollAngle, num14, t4);
				driftCurrentYawOffset = Mathf.Lerp(driftCurrentYawOffset, num15, t4);
				float num16 = (isDrifting ? 400f : 600f);
				float num17 = (isDrifting ? 30f : 40f);
				int num18 = Mathf.CeilToInt(Time.deltaTime / 0.02f);
				if (num18 < 1)
				{
					num18 = 1;
				}
				float num19 = Time.deltaTime / (float)num18;
				float num20 = (isDrifting ? driftLevelSettings.meshHorizontalOffset : 0f);
				float num21 = (isDrifting ? driftLevelSettings.meshYRotationOffset : 0f);
				float num22 = (isDrifting ? driftLevelSettings.meshDownOffset : 0f);
				float num23 = (isDrifting ? driftLevelSettings.meshForwardOffset : 0f);
				for (int k = 0; k < num18; k++)
				{
					float num24 = num20 - driftCurrentMeshHorizontalOffset;
					driftMeshHorizontalVelocity += (num24 * num16 - driftMeshHorizontalVelocity * num17) * num19;
					driftCurrentMeshHorizontalOffset += driftMeshHorizontalVelocity * num19;
					float num25 = num21 - driftCurrentMeshYRotationOffset;
					driftMeshYRotationVelocity += (num25 * num16 - driftMeshYRotationVelocity * num17) * num19;
					driftCurrentMeshYRotationOffset += driftMeshYRotationVelocity * num19;
					float num26 = num22 - driftCurrentMeshDownOffset;
					driftMeshDownVelocity += (num26 * num16 - driftMeshDownVelocity * num17) * num19;
					driftCurrentMeshDownOffset += driftMeshDownVelocity * num19;
					float num27 = num23 - driftCurrentMeshForwardOffset;
					driftMeshForwardVelocity += (num27 * num16 - driftMeshForwardVelocity * num17) * num19;
					driftCurrentMeshForwardOffset += driftMeshForwardVelocity * num19;
				}
			}
			if ((bool)driftingParticlesTransform)
			{
				float num28 = Mathf.Sign(Vector3.SignedAngle(base.transform.up, VehicleUp, base.transform.forward));
				float target2 = (isDrifting ? (70f * num28) : 0f);
				Vector3 localEulerAngles = driftingParticlesTransform.localEulerAngles;
				float z = Mathf.MoveTowards((localEulerAngles.z > 180f) ? (localEulerAngles.z - 360f) : localEulerAngles.z, target2, Time.deltaTime * 360f);
				driftingParticlesTransform.localEulerAngles = new Vector3(localEulerAngles.x, localEulerAngles.y, z);
			}
			if ((bool)boostLight && boostLightTimer > 0f)
			{
				boostLightTimer -= Time.deltaTime;
				float time = 1f - boostLightTimer / boostLightDuration;
				float num29 = boostLightCurve.Evaluate(time);
				boostLight.intensity = boostLightBaseIntensity * num29;
				if (boostLightTimer <= 0f)
				{
					boostLight.enabled = false;
				}
			}
			if (SemiFunc.IsMasterClientOrSingleplayer() && isDrifting && !AIControlActive)
			{
				bool flag4 = Driver != null && Mathf.Abs(ControlInputX) > 0.1f;
				if (Driver == null || !flag4)
				{
					if (SemiFunc.IsMultiplayer())
					{
						photonView.RPC("SetDriftingRPC", RpcTarget.All, false);
					}
					else
					{
						SetDriftingLocal(_drifting: false);
					}
				}
				else if (Driver != null)
				{
					SemiFunc.PlayerShopKeeperDriftingHost(Driver);
				}
			}
		}
		if (honkCooldownTimer > 0f)
		{
			honkCooldownTimer -= Time.deltaTime;
		}
		if (localSeatIndex >= 0 && honkCooldownTimer <= 0f && SemiFunc.InputDown(InputKey.Interact))
		{
			honkCooldownTimer = 0.1f;
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("HonkRPC", RpcTarget.All, localSeatIndex);
			}
			else
			{
				PlayHonk(localSeatIndex);
			}
		}
		UpdateHonkPitch();
		float num30 = (fakeVelocities ? fakeVelocities.velocity.magnitude : 0f);
		int num31;
		if (currentState == State.Idle)
		{
			num31 = ((num30 <= 0.5f) ? 1 : 0);
			if (num31 != 0)
			{
				goto IL_1438;
			}
		}
		else
		{
			num31 = 0;
		}
		UpdateSteering();
		goto IL_1438;
		IL_1438:
		UpdateLights();
		UpdateGrabVisual();
		UpdateHoverEffect();
		UpdateImpactDetection();
		UpdateImpactDistanceTracking();
		if (num31 == 0)
		{
			UpdateEnemyImpactBoxCheck();
		}
		if (num31 == 0)
		{
			UpdateBumperCarCollisions();
		}
		TumbleEffects();
		UpdateVehicleUI();
	}

	private void LoopFailsafe()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || (currentState == State.Active && (bool)rb && !rb.isKinematic))
		{
			return;
		}
		continuousAirborneTimer = 0f;
		if (goingFastParticlesPlaying)
		{
			goingFastParticlesPlaying = false;
			goingFastParticlesCooldown = 0.5f;
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("GoingFastParticlesRPC", RpcTarget.All, false);
			}
			else
			{
				GoingFastParticlesRPC(_play: false);
			}
		}
	}

	private void LateUpdate()
	{
		NonLocalMeshPredictionUpdate();
		GrabberVisualOverrideAllSeated();
		EnforcePhotosensitivity();
	}

	private void GrabberVisualOverrideAllSeated()
	{
		if (seats == null)
		{
			return;
		}
		for (int i = 0; i < seats.Length; i++)
		{
			VehicleSeat vehicleSeat = seats[i];
			PlayerAvatar seatedPlayer = vehicleSeat.seatedPlayer;
			if (!(seatedPlayer == null) && !(vehicleSeat.grabPointVisual == null) && (bool)seatedPlayer.physGrabber)
			{
				seatedPlayer.physGrabber.OverrideGrabberVisualPosition(vehicleSeat.grabPointVisual);
				if (seatedPlayer.isLocal)
				{
					seatedPlayer.physGrabber.OverrideDisableRotationControls();
				}
			}
		}
	}

	private void FixedUpdate()
	{
		if (currentState == State.Active)
		{
			FixedUpdateActive();
			return;
		}
		speedOverTime = Mathf.Max(0f, speedOverTime - Time.fixedDeltaTime * deceleration * 2f);
		hyperSpeedOverTime = Mathf.Max(0f, hyperSpeedOverTime - Time.fixedDeltaTime * deceleration * 2f);
		if (currentState == State.Tumbled && (bool)ArenaRace.instance)
		{
			ApplySeatedPlayerForces();
			if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)rb)
			{
				if (arenaRaceTumbleYawPending)
				{
					arenaRaceTumbleYawPending = false;
					float num = UnityEngine.Random.Range(10f, 20f) * ((UnityEngine.Random.value < 0.5f) ? (-1f) : 1f);
					rb.AddTorque(VehicleUp * num, ForceMode.Impulse);
				}
				float value = Vector3.Angle(base.transform.up, VehicleUp);
				float num2 = 1f - Mathf.InverseLerp(90f, 180f, value);
				float num3 = Vector3.SignedAngle(base.transform.up, VehicleUp, base.transform.forward) * 0.5f * num2;
				float num4 = (0f - rb.angularVelocity.z) * 2f * num2;
				VehicleAddTorque(base.transform.forward * (num3 + num4), ForceMode.Force);
				if (rb.linearVelocity.magnitude > 20f)
				{
					rb.linearVelocity = rb.linearVelocity.normalized * 20f;
				}
			}
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)rb && physGrabObject.grabbed && !hasAnySeatedPlayerCached && (currentState != State.Tumbled || !ArenaRace.instance))
		{
			float value2 = Vector3.Angle(base.transform.up, VehicleUp);
			float num5 = 1f - Mathf.InverseLerp(90f, 180f, value2);
			float num6 = Vector3.SignedAngle(base.transform.up, VehicleUp, base.transform.forward) * 0.5f * num5;
			float num7 = (0f - rb.angularVelocity.z) * 2f * num5;
			VehicleAddTorque(base.transform.forward * (num6 + num7), ForceMode.Force);
			float num8 = Vector3.SignedAngle(base.transform.up, VehicleUp, base.transform.right) * 0.5f * num5;
			float num9 = (0f - rb.angularVelocity.x) * 2f * num5;
			VehicleAddTorque(base.transform.right * (num8 + num9), ForceMode.Force);
		}
		if (!rb || currentState != State.Idle || isVehicleAirborne || physGrabObject.grabbed)
		{
			return;
		}
		Vector3 linearVelocity = rb.linearVelocity;
		Vector3 current = new Vector3(linearVelocity.x, 0f, linearVelocity.z);
		float magnitude = current.magnitude;
		if ((unmountedFrictionActive || magnitude < 1f) && magnitude > 0.01f)
		{
			if (!unmountedFrictionActive)
			{
				unmountedFrictionActive = true;
				unmountedFrictionEaseTimer = 0f;
			}
			float t = Mathf.Clamp01(unmountedFrictionEaseTimer);
			float num10 = Mathf.Lerp(2f, 10f, t);
			current = Vector3.MoveTowards(current, Vector3.zero, num10 * Time.fixedDeltaTime);
			rb.linearVelocity = new Vector3(current.x, linearVelocity.y, current.z);
		}
	}

	private void StateMachine()
	{
		switch (currentState)
		{
		case State.Idle:
			StateIdle();
			break;
		case State.Active:
			StateActive();
			break;
		case State.Tumbled:
			StateTumbled();
			break;
		}
	}

	private void StateIdle()
	{
		if (stateStart)
		{
			stateTimerMax = 999f;
			stateTimer = 0f;
			stateStart = false;
		}
		if (physGrabObject.grabbed && !hasAnySeatedPlayerCached)
		{
			physGrabObject.OverrideMaterial(SemiFunc.PhysicMaterialDefault());
			dismountLowSpeedTimer = 0f;
			dismountedDefaultMaterial = false;
			unmountedFrictionActive = false;
			unmountedFrictionWaitingForSlow = false;
			unmountedFrictionEaseTimer = 0f;
		}
	}

	private void StateActive()
	{
		if (stateStart)
		{
			stateTimerMax = 999f;
			stateTimer = 0f;
			stateStart = false;
		}
		for (int i = 0; i < seats.Length; i++)
		{
			VehicleSeat vehicleSeat = seats[i];
			PlayerAvatar seatedPlayer = vehicleSeat.seatedPlayer;
			if (!seatedPlayer)
			{
				continue;
			}
			if (seatedPlayer.isDisabled)
			{
				if (SemiFunc.IsMasterClientOrSingleplayer())
				{
					ClearSeat(i);
				}
			}
			else
			{
				if (!PlayerPhysicsReady(seatedPlayer))
				{
					continue;
				}
				PlayerTumble tumble = seatedPlayer.tumble;
				bool flag = groundSlopeValid && Mathf.Abs(groundSlopePitchAngle) > 8f;
				physGrabObject.OverrideMaterial(flag ? SemiFunc.PhysicMaterialDefault() : SemiFunc.PhysicMaterialSlippery());
				if ((bool)ArenaRace.instance)
				{
					vehicleSeat.grabbedTimer = Mathf.Max(vehicleSeat.grabbedTimer, 0.5f);
					if (!seatedPlayer.physGrabber.grabbed || seatedPlayer.physGrabber.grabbedPhysGrabObject != physGrabObject)
					{
						SemiFunc.PhysGrabberForceGrab(seatedPlayer.physGrabber, physGrabObject);
					}
				}
				else if (seatedPlayer.physGrabber.grabbed && seatedPlayer.physGrabber.grabbedPhysGrabObject == physGrabObject)
				{
					vehicleSeat.grabbedTimer = Mathf.Max(vehicleSeat.grabbedTimer, 0.5f);
				}
				seatedPlayer.playerAvatarVisuals.DisableTumbleMoveAnimation();
				tumble.OverrideDisableTumbleMoveSound(0.2f);
				if (seatedPlayer.isLocal)
				{
					tumble.OverrideTumbleUIDisable(0.2f);
					PlayerController.instance.CollisionController.OverrideDisableFallLoop(0.2f);
				}
				if (SemiFunc.IsMasterClientOrSingleplayer())
				{
					tumble.TumbleOverrideTime(0.5f);
					tumble.OverrideDisableLookAtCamera(0.5f);
					tumble.playerAvatar.FallDamageResetSet(0.5f);
					seatedPlayer.physGrabber.OverrideGrabStrength(0f);
					seatedPlayer.physGrabber.OverrideDisableRotationControls();
					tumble.physGrabObject.OverrideIndestructible(0.5f);
					tumble.impactHurtTimer = 0f;
					if (!tumble.isTumbling && SemiFunc.PerSecond(2f, this))
					{
						tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
					}
				}
				seatedPlayer.physGrabber.OverrideGrabPoint(vehicleSeat.grabPoint);
				float num = Vector3.Distance(tumble.rb.position, vehicleSeat.seatTransform.position);
				float t = Mathf.Clamp01((speedOverTime + hyperSpeedOverTime) / (maxForwardSpeed + hyperMaxSpeed));
				float num2 = (ArenaRace.instance ? 999f : Mathf.Lerp(1.8f, 2.5f, t));
				if (num > num2 && vehicleSeat.takeASeatTimer <= 0f)
				{
					seatedPlayer.physGrabber.OverrideGrabRelease(physGrabObject.photonView.ViewID);
					if (SemiFunc.IsMasterClientOrSingleplayer())
					{
						tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
						tumble.TumbleOverrideTime(0.5f);
					}
				}
				if (!ArenaRace.instance && currentState == State.Active && num > 0.4f && vehicleSeat.takeASeatTimer <= 0f)
				{
					TumbleVehicle(1f);
				}
				if (num > 0.3f && i == 0 && !ArenaRace.instance)
				{
					float t2 = Mathf.InverseLerp(0.3f, 0.5f, num);
					seatSlowdownRate = Mathf.Lerp(0f, 50f, t2);
					seatVelocityDrag = Mathf.Lerp(1f, 10f, t2);
				}
				if (vehicleSeat.reachedFirstMount || vehicleSeat.firstMountTransform == null)
				{
					CameraPosition.instance.OverrideSpeed(50f);
				}
				if (stateTimer > 1.5f && seatedPlayer.physGrabber.overrideDisableSpecialGrabPowers)
				{
					TumbleVehicle(1f);
				}
			}
		}
	}

	private void StateTumbled()
	{
		if (stateStart)
		{
			stateTimerMax = tumbleTimer;
			stateTimer = 0f;
			stateStart = false;
			speedOverTime = 0f;
			hyperSpeedOverTime = 0f;
			tumbleStartSound.Play(base.transform, soundEffectVolume);
			groundSlopeValid = false;
			groundSlopePitchAngle = 0f;
			previousGroundSlopePitchAngle = 0f;
			lastValidSlopeAngle = 0f;
			lastValidSlopeTimer = 0f;
			pitchHistory = new float[50];
			pitchHistoryFillCount = 0;
			pitchHistoryIndex = 0;
			if ((bool)ArenaRace.instance)
			{
				arenaRaceTumbleYawPending = true;
			}
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				for (int i = 0; i < seats.Length; i++)
				{
					if (seats[i].seatedPlayer != null)
					{
						ClearSeat(i);
					}
				}
				if (!ArenaRace.instance)
				{
					PhysGrabber[] array = physGrabObject.playerGrabbing.ToArray();
					for (int j = 0; j < array.Length; j++)
					{
						if ((bool)array[j])
						{
							array[j].OverrideGrabRelease(physGrabObject.photonView.ViewID);
						}
					}
				}
			}
		}
		for (int k = 0; k < seats.Length; k++)
		{
			VehicleSeat vehicleSeat = seats[k];
			PlayerAvatar seatedPlayer = vehicleSeat.seatedPlayer;
			if (!seatedPlayer || !PlayerPhysicsReady(seatedPlayer))
			{
				continue;
			}
			PlayerTumble tumble = seatedPlayer.tumble;
			if (seatedPlayer.isLocal)
			{
				tumble.OverrideTumbleUIDisable(0.2f);
				PlayerController.instance.CollisionController.OverrideDisableFallLoop(0.2f);
			}
			tumble.OverrideDisableTumbleMoveSound(0.2f);
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				tumble.TumbleOverrideTime(0.5f);
				tumble.OverrideDisableLookAtCamera(0.5f);
			}
			if ((bool)ArenaRace.instance)
			{
				vehicleSeat.grabbedTimer = Mathf.Max(vehicleSeat.grabbedTimer, 0.5f);
				if (seatedPlayer.isLocal)
				{
					PlayerController.instance.InputDisable(0.2f);
					PlayerController.instance.InputDirectionRaw = Vector3.zero;
					seatedPlayer.physGrabber.OverrideGrab(physGrabObject, 0.5f);
					seatedPlayer.physGrabber.OverrideAlwaysGrabbable(0.5f);
				}
				if ((bool)vehicleSeat.grabPoint)
				{
					seatedPlayer.physGrabber.OverrideGrabPoint(vehicleSeat.grabPoint);
				}
			}
		}
		if (!(stateTimer >= stateTimerMax))
		{
			return;
		}
		tumbleEndSound.Play(base.transform, soundEffectVolume);
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (hasAnySeatedPlayerCached)
			{
				SetState(State.Active);
			}
			else
			{
				SetState(State.Idle);
			}
		}
	}

	private void FixedUpdateActive()
	{
		if (seatSlowdownRate > 0f)
		{
			speedOverTime = Mathf.Max(0f, speedOverTime - seatSlowdownRate * Time.fixedDeltaTime);
			hyperSpeedOverTime = Mathf.Max(0f, hyperSpeedOverTime - seatSlowdownRate * Time.fixedDeltaTime);
			rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, Vector3.zero, 1f - Mathf.Exp((0f - seatVelocityDrag) * Time.fixedDeltaTime));
			seatSlowdownRate = 0f;
			seatVelocityDrag = 0f;
		}
		AllPhysicsManipulations();
	}

	private void AllPhysicsManipulations()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)rb && !rb.isKinematic)
		{
			if (customGravityOverrideTimer > 0f)
			{
				customGravityOverrideTimer -= Time.fixedDeltaTime;
			}
			if (loopModeOverrideTimer > 0f)
			{
				loopModeOverrideTimer -= Time.fixedDeltaTime;
			}
			if (stairAssistActiveTimer > 0f)
			{
				stairAssistActiveTimer -= Time.fixedDeltaTime;
			}
			PerformGroundCheck();
			UpdatePhysicsState();
			UpdateWallAheadDetection();
			ApplyTorqueOverride();
			ApplyVehicleMovement();
			ApplyVehicleStabilization();
			ApplyAntiFlip();
			ApplySeatedPlayerForces();
			ApplyAIRiderForces();
			ApplyVehicleSteering();
			ApplyVehicleDrift();
			UpdateSmoothDrag();
			UpdateDriftBoostActive();
			ApplyVehicleAirborne();
			ApplyVehicleWheelForces();
			ApplyStairApproachAssist();
			ApplyWheelGrounding();
			ApplySlopeDownforce();
			ApplyLandingAlign();
			ApplyRampBoost();
			UpdateDriftSpeedSampling();
			UpdateDriftExitDelay();
			ApplyVelocityLimits();
		}
	}

	private void UpdatePhysicsState()
	{
		vehicleUprightAngle = Vector3.Angle(base.transform.up, VehicleUp);
		uprightMultiplier = Mathf.InverseLerp(90f, 80f, vehicleUprightAngle);
		if (groundSlopeValid && groundSlopePitchAngle > 70f)
		{
			uprightMultiplier *= Mathf.InverseLerp(75f, 70f, groundSlopePitchAngle);
		}
		isAnyWheelGrounded = isFrontGrounded || isBackGrounded;
		stairClimbBoost = ((isFrontGrounded && isBackGrounded) ? (1f + Mathf.InverseLerp(0f, 45f, vehicleUprightAngle) * 0.5f * wallAheadScale) : 1f);
		isVehicleAirborne = !isFrontGrounded && !isBackGrounded;
		if (loopModeOverrideTimer > 0f)
		{
			horizontalVelocity = rb.linearVelocity - Vector3.Dot(rb.linearVelocity, base.transform.up) * base.transform.up;
		}
		else
		{
			horizontalVelocity = rb.linearVelocity;
			horizontalVelocity.y = 0f;
		}
		currentSpeed = horizontalVelocity.magnitude;
		Vector3 forward = base.transform.forward;
		forward.y = 0f;
		forward.Normalize();
		currentPitchAngle = Vector3.SignedAngle(forward, base.transform.forward, base.transform.right);
		currentDriver = Driver;
		currentDriverFullyMounted = DriverFullyMounted;
		inputY = 0f;
		if (AIControlActive)
		{
			inputY = aiControlInputThrottle;
		}
		else if ((bool)currentDriver && currentDriverFullyMounted)
		{
			inputY = ControlThrottle;
		}
		if (isVehicleAirborne)
		{
			airborneSpeedBuffer[airborneSpeedBufferIndex] = rb.linearVelocity.magnitude;
			airborneSpeedBufferIndex = (airborneSpeedBufferIndex + 1) % airborneSpeedBuffer.Length;
			if (airborneSpeedBufferCount < airborneSpeedBuffer.Length)
			{
				airborneSpeedBufferCount++;
			}
		}
		float num = (ArenaRace.instance ? 12f : 4f);
		if (wasAirborneLastFrame && !isVehicleAirborne)
		{
			landingAlignTimer = 1f;
			if (continuousAirborneTimer >= 0.3f)
			{
				landingBothWheelsWindow = 1f;
				float num2 = 0f;
				for (int i = 0; i < airborneSpeedBufferCount; i++)
				{
					if (airborneSpeedBuffer[i] > num2)
					{
						num2 = airborneSpeedBuffer[i];
					}
				}
				landingBufferedSpeed = Mathf.Min(num2, maxRBVelocity);
			}
			airborneSpeedBufferCount = 0;
			airborneSpeedBufferIndex = 0;
		}
		if (landingBothWheelsWindow > 0f)
		{
			if (isVehicleAirborne)
			{
				landingBothWheelsWindow = 0f;
			}
			else
			{
				landingBothWheelsWindow -= Time.fixedDeltaTime;
				float num3 = Mathf.Abs(currentPitchAngle);
				if (inputY > 0.1f && landingBufferedSpeed > 1f && vehicleUprightAngle < 30f && num3 < 30f)
				{
					Vector3 forward2 = base.transform.forward;
					forward2.y = Mathf.Clamp(forward2.y, -0.15f, 0.5f);
					forward2.Normalize();
					float num4 = Mathf.Max(rb.linearVelocity.magnitude, landingBufferedSpeed);
					float num5 = 1f - Mathf.InverseLerp(25f, 40f, num3);
					float num6 = Mathf.Clamp01(landingBothWheelsWindow) * num5;
					rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, forward2 * num4, num6 * Time.fixedDeltaTime * 10f);
				}
			}
		}
		if (landingAlignTimer > 0f)
		{
			landingAlignTimer -= Time.fixedDeltaTime;
		}
		if (!(landingAlignTimer > 0f) && previousVelocityMagnitude - currentSpeed >= num)
		{
			if ((bool)ArenaRace.instance)
			{
				impactSpeedLossTimer = 0.5f;
			}
			else
			{
				speedOverTime = 0f;
				hyperSpeedOverTime = 0f;
			}
		}
		if (impactSpeedLossTimer > 0f)
		{
			impactSpeedLossTimer -= Time.fixedDeltaTime;
			speedOverTime = Mathf.MoveTowards(speedOverTime, 0f, maxForwardSpeed * Time.fixedDeltaTime / 0.5f);
			hyperSpeedOverTime = Mathf.MoveTowards(hyperSpeedOverTime, 0f, hyperMaxSpeed * Time.fixedDeltaTime / 0.5f);
		}
		previousVelocityMagnitude = currentSpeed;
	}

	private void ApplyVehicleMovement()
	{
		if (!enableMovementPhysics)
		{
			return;
		}
		if (HasDriverControl)
		{
			bool flag = isFrontGrounded && isBackGrounded && vehicleUprightAngle < 55f;
			bool flag2 = (groundSlopeValid && groundSlopePitchAngle < -8f) || (lastValidSlopeTimer > 0f && lastValidSlopeAngle > 8f);
			Vector3 forward;
			if (flag)
			{
				forward = base.transform.forward;
			}
			else if (flag2)
			{
				forward = base.transform.forward;
			}
			else
			{
				forward = base.transform.forward;
				forward.y = 0f;
				forward.Normalize();
			}
			if (forward.y < 0f)
			{
				forward.y = 0f;
				if (forward.sqrMagnitude > 0.001f)
				{
					forward.Normalize();
				}
			}
			if (wallAheadScale < 1f && forward.y > 0f && (!groundSlopeValid || !(groundSlopePitchAngle > 5f)))
			{
				forward.y *= wallAheadScale;
				forward.Normalize();
			}
			Vector3 vector = forward;
			float num = 1f;
			if (isVehicleAirborne)
			{
				Vector3 controlCameraForward = ControlCameraForward;
				controlCameraForward.y = 0f;
				controlCameraForward.Normalize();
				float t = (flag2 ? 0f : Mathf.Clamp01(accumulatedFallVelocity / 2f));
				vector = Vector3.Lerp(forward, controlCameraForward, t).normalized;
				num = 1f;
			}
			if ((!isFrontGrounded || !isBackGrounded) && !flag2)
			{
				float num2 = Mathf.Clamp(Mathf.Asin(base.transform.forward.y) * 57.29578f, -45f, 45f);
				Vector3 normalized = Vector3.Cross(VehicleUp, vector).normalized;
				vector = Quaternion.AngleAxis(0f - num2, normalized) * vector;
			}
			bool flag3 = isDrifting && Mathf.Abs(ControlInputX) > 0.1f;
			bool flag4 = driftBoostActiveTimer > 0f;
			if ((inputY > 0f && !flag3) | flag4)
			{
				float num3 = (flag4 ? 1f : inputY);
				Vector3 force = vector * maxForwardSpeed * num3 * racingOutsideRaceForceCompensation * (1f + speedOverTime * 2f + hyperSpeedOverTime * 2f) * uprightMultiplier * stairClimbBoost * num;
				VehicleAddForce(force, ForceMode.Acceleration);
				speedOverTime += Time.fixedDeltaTime * forwardAcceleration * forceMultiplier;
				speedOverTime = Mathf.Clamp(speedOverTime, 0f, maxForwardSpeed);
				if (speedOverTime >= maxForwardSpeed)
				{
					hyperSpeedOverTime += Time.fixedDeltaTime * hyperAcceleration * forceMultiplier;
					hyperSpeedOverTime = Mathf.Clamp(hyperSpeedOverTime, 0f, hyperMaxSpeed);
				}
				if (flag)
				{
					float num4 = Mathf.Min(horizontalVelocity.magnitude * forwardLiftMultiplier, maxForwardLift) * wallAheadScale;
					float num5 = Mathf.Clamp01(speedOverTime / maxForwardSpeed);
					float num6 = ((hyperMaxSpeed > 0f) ? (Mathf.Clamp01(hyperSpeedOverTime / hyperMaxSpeed) * 0.25f) : 0f);
					float num7 = (flag4 ? boostLiftForceMultiplier : 1f);
					float num8 = num4 + liftForce * (num5 + num6) * num7;
					if (AIControlActive)
					{
						num8 = 0f;
					}
					if ((!groundSlopeValid || !(groundSlopePitchAngle < 0f)) && !(base.transform.forward.y < 0f))
					{
						VehicleAddForce(VehicleUp * num8, ForceMode.Force);
						int num9 = 0;
						for (int i = 0; i < seats.Length; i++)
						{
							if (seats[i].seatedPlayer != null)
							{
								num9++;
							}
						}
						if (num9 > 1)
						{
							VehicleAddForce(VehicleUp * playerLiftForce * (num9 - 1), ForceMode.Force);
						}
					}
				}
			}
			else if (inputY < 0f && !flag4)
			{
				float t2 = Mathf.Clamp01(fakeVelocities.velocity.magnitude / maxForwardSpeed);
				float num10 = Mathf.Lerp(1f, 0.2f, t2);
				if (isVehicleAirborne)
				{
					num10 *= 0.25f;
				}
				VehicleAddForce(-forward * maxReverseSpeed * 10f * num10, ForceMode.Force);
				speedOverTime = 0f;
				hyperSpeedOverTime = 0f;
			}
			else
			{
				float num11 = (isVehicleAirborne ? 0.1f : 1f);
				if (isDrifting)
				{
					speedOverTime += Time.fixedDeltaTime * forwardAcceleration * 0.25f * forceMultiplier;
					speedOverTime = Mathf.Clamp(speedOverTime, 0f, maxForwardSpeed);
					hyperSpeedOverTime = Mathf.Max(0f, hyperSpeedOverTime - Time.fixedDeltaTime * deceleration * 2f * num11);
				}
				else
				{
					speedOverTime = Mathf.Max(0f, speedOverTime - Time.fixedDeltaTime * deceleration * num11);
				}
				hyperSpeedOverTime = Mathf.Max(0f, hyperSpeedOverTime - Time.fixedDeltaTime * deceleration * num11);
				if (speedOverTime > 0f || hyperSpeedOverTime > 0f)
				{
					Vector3 vector2 = forward * maxForwardSpeed;
					float num12 = 1f;
					if (isDrifting)
					{
						float num13 = (fakeVelocities ? fakeVelocities.velocity.magnitude : 0f);
						num12 = Mathf.Lerp(0.05f, 1f, Mathf.Clamp01(num13 / (maxForwardSpeed + hyperMaxSpeed)));
					}
					VehicleAddForce(vector2 * racingOutsideRaceForceCompensation * (1f + speedOverTime + hyperSpeedOverTime) * uprightMultiplier * stairClimbBoost * num12, ForceMode.Acceleration);
				}
				else if (horizontalVelocity.magnitude < 0.3f)
				{
					if (loopModeOverrideTimer <= 0f)
					{
						rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
					}
				}
				else
				{
					VehicleAddForce(-horizontalVelocity, ForceMode.Acceleration);
				}
			}
		}
		else
		{
			speedOverTime = Mathf.Max(0f, speedOverTime - Time.fixedDeltaTime * deceleration);
			if (horizontalVelocity.magnitude < 0.3f)
			{
				if (loopModeOverrideTimer <= 0f)
				{
					rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
				}
			}
			else
			{
				VehicleAddForce(-horizontalVelocity * 0.5f, ForceMode.Acceleration);
			}
		}
		if (vehicleUprightAngle > 80f)
		{
			speedOverTime = 0f;
			hyperSpeedOverTime = 0f;
		}
	}

	internal void OverrideTorque(Transform _target, float _duration, int _forceDriftBoostLevel = 0, float _spring = -1f, float _damping = -1f)
	{
		torqueOverrideRotation = Quaternion.LookRotation(_target.forward, Vector3.up);
		torqueOverrideTimer = _duration;
		activeTorqueOverrideSpring = ((_spring > 0f) ? _spring : torqueOverrideSpring);
		activeTorqueOverrideDamping = ((_damping > 0f) ? _damping : torqueOverrideDamping);
		if (_forceDriftBoostLevel > 0)
		{
			driftBoostActiveDirection = _target.forward;
			driftBoostLevel = _forceDriftBoostLevel;
			ApplyDriftBoost();
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("DriftBoostEffectsRPC", RpcTarget.All, _forceDriftBoostLevel);
			}
			else
			{
				DriftBoostEffects(_forceDriftBoostLevel);
			}
			driftBoostLevel = 0;
			driftBoostProgress = 0f;
		}
	}

	internal void OverrideYaw(Vector3 _direction, float _duration, int _forceDriftBoostLevel = 0)
	{
		Vector3 vector = _direction;
		vector.y = 0f;
		vector.Normalize();
		yawOverrideDirection = vector;
		yawOverrideTimer = _duration;
		if (_forceDriftBoostLevel > 0)
		{
			driftBoostActiveDirection = _direction;
			driftBoostLevel = _forceDriftBoostLevel;
			ApplyDriftBoost();
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("DriftBoostEffectsRPC", RpcTarget.All, _forceDriftBoostLevel);
			}
			else
			{
				DriftBoostEffects(_forceDriftBoostLevel);
			}
			driftBoostLevel = 0;
			driftBoostProgress = 0f;
		}
	}

	internal void OverridePitch(float _angle, float _duration)
	{
		pitchOverrideAngle = _angle;
		pitchOverrideTimer = _duration;
	}

	private void ApplyTorqueOverride()
	{
		if (!(torqueOverrideTimer <= 0f))
		{
			torqueOverrideTimer -= Time.fixedDeltaTime;
			Quaternion targetRotation = torqueOverrideRotation;
			SemiFunc.PhysFollowRotationTorque(rb, targetRotation, activeTorqueOverrideSpring, activeTorqueOverrideDamping);
		}
	}

	private void ApplyVehicleStabilization()
	{
		if (!enableStabilizationPhysics || (!hasAnySeatedPlayerCached && !AIControlActive && !AITumbleImmune) || loopModeOverrideTimer > 0f || torqueOverrideTimer > 0f)
		{
			return;
		}
		float num = stabilizationForce;
		for (int i = 0; i < seats.Length; i++)
		{
			if (seats[i].seatedPlayer != null)
			{
				num += seats[i].addStabilizationForce;
			}
		}
		Vector3 vector = (fakeVelocities ? fakeVelocities.velocity : Vector3.zero);
		Vector3 vector2 = vector;
		vector2.y = 0f;
		float magnitude = vector2.magnitude;
		float num2 = Mathf.Clamp01(magnitude / 5f);
		if (isAnyWheelGrounded)
		{
			num2 = Mathf.Max(num2, 0.5f);
		}
		float num3 = ((magnitude > 0.1f) ? (Mathf.Atan2(vector.y, magnitude) * 57.29578f) : 0f);
		bool flag = isFrontGrounded && isBackGrounded;
		if (isFrontColliding && isBackColliding)
		{
			pitchSlopeTransitionTimer = 0f;
		}
		else if (pitchSlopeTransitionTimer == 0f && Mathf.Abs(smoothedPitchAngle) > 15f)
		{
			pitchSlopeTransitionTimer = 0.5f;
		}
		float num4 = smoothedPitchAngle;
		if (pitchOverrideTimer > 0f)
		{
			smoothedPitchAngle = Mathf.Lerp(smoothedPitchAngle, pitchOverrideAngle, Time.fixedDeltaTime * 10f);
			pitchOverrideTimer -= Time.fixedDeltaTime;
		}
		else if (flag && groundSlopeValid)
		{
			float num5 = Mathf.Clamp(groundSlopePitchAngle, -45f, 45f);
			float num6 = ((Mathf.Abs(num5 - smoothedPitchAngle) > 15f) ? 30f : 15f);
			smoothedPitchAngle = Mathf.Lerp(smoothedPitchAngle, num5, Time.fixedDeltaTime * num6);
		}
		else if (pitchStabAirborneGraceTimer > 0f && groundSlopeValid && (!isVehicleAirborne || !(driftBoostActiveTimer > 0f)))
		{
			float num7 = Mathf.Clamp(groundSlopePitchAngle, -45f, 45f);
			float num8 = ((Mathf.Abs(num7 - smoothedPitchAngle) > 15f) ? 20f : 10f);
			smoothedPitchAngle = Mathf.Lerp(smoothedPitchAngle, num7, Time.fixedDeltaTime * num8);
		}
		else
		{
			float num9 = (isVehicleAirborne ? (-10f) : 0f);
			float num10 = Mathf.Clamp(Mathf.Min(num3 * num2, num9), -25f, 25f);
			smoothedPitchAngle = Mathf.Lerp(smoothedPitchAngle, num10, Time.fixedDeltaTime * 7.5f);
		}
		if (pitchSlopeTransitionTimer > 0f)
		{
			smoothedPitchAngle = num4;
			smoothedPitchSpringTorque = 0f;
			pitchStabilizationBlend = 0f;
			pitchSlopeTransitionTimer -= Time.fixedDeltaTime;
		}
		Vector3 forward = base.transform.forward;
		forward.y = 0f;
		forward.Normalize();
		Vector3 to = Quaternion.AngleAxis(0f - smoothedPitchAngle, base.transform.right) * forward;
		Vector3 up = base.transform.up;
		Vector3 rhs = VehicleUp;
		bool flag2 = HasDriverControl && Mathf.Abs(ControlInputX) > 0.1f;
		if (isDrifting && (flag2 || driftTimer > 0f))
		{
			float t = driftLowSpeedEaseProgress * driftLowSpeedEaseProgress * (3f - 2f * driftLowSpeedEaseProgress);
			float num11 = Mathf.Lerp(0.05f, 1f, t);
			rhs = Quaternion.AngleAxis(driftCurrentRollAngle * num11 * driftDirection, base.transform.forward) * VehicleUp;
			postDriftStabilizationBlend = 1f;
		}
		else
		{
			postDriftStabilizationBlend = Mathf.MoveTowards(postDriftStabilizationBlend, 0f, Time.fixedDeltaTime * 5f);
		}
		Vector3 vector3 = Vector3.Cross(up, rhs);
		float num12 = Mathf.InverseLerp(80f, 60f, vehicleUprightAngle);
		float num13 = Mathf.Clamp01(driftExitSnapTimer) * 2f;
		float num14 = Mathf.Lerp(1.2f, 4f, postDriftStabilizationBlend) + num13;
		float num15 = maxForwardSpeed + hyperMaxSpeed;
		float num16 = (isDrifting ? 1f : Mathf.Lerp(1f, 3f, Mathf.Clamp01(currentSpeed / num15)));
		float num17 = Mathf.Lerp(1f, 1.25f, Mathf.Clamp01(currentSpeed * 3.6f * 2f / maxSpeedKmh));
		Vector3 torque = Vector3.Project(vector3, base.transform.forward) * num * num12 * num14 * num16 * num17;
		VehicleAddTorque(torque, ForceMode.Force);
		float num18 = Mathf.Max(1f, num16);
		Vector3 vector4 = new Vector3(rb.angularVelocity.x, 0f, rb.angularVelocity.z);
		float num19 = (isVehicleAirborne ? 0.3f : 1f);
		float num20 = Mathf.Min(vector4.magnitude * angularDrag * num18 * num19, 40f);
		smoothedAngularDragMagnitude = Mathf.Lerp(smoothedAngularDragMagnitude, num20, Time.fixedDeltaTime * 10f);
		Vector3 torque2 = ((vector4.sqrMagnitude > 0.001f) ? vector4.normalized : Vector3.zero) * (0f - smoothedAngularDragMagnitude);
		VehicleAddTorque(torque2, ForceMode.Force);
		if (torqueOverrideTimer > 0f)
		{
			return;
		}
		Vector3 rhs2 = (isVehicleAirborne ? Vector3.up : base.transform.up);
		float num21 = Vector3.Dot(rb.angularVelocity, rhs2) * (0f - yawAngularDrag);
		VehicleAddTorque(VehicleUp * num21, ForceMode.Force);
		bool flag3 = HasDriverControl && Mathf.Abs(ControlInputX) > 0.1f;
		bool flag4 = isDrifting || (flag3 && isAnyWheelGrounded);
		bool flag5 = isFrontGrounded && isBackGrounded && pitchOverrideTimer <= 0f && !groundSlopeValid;
		float num22 = ((lastValidSlopeAngle > 10f && lastValidSlopeTimer > 0f) ? 0.35f : 0.15f);
		if (isAnyWheelGrounded)
		{
			pitchStabAirborneGraceTimer = num22;
		}
		else
		{
			pitchStabAirborneGraceTimer -= Time.fixedDeltaTime;
		}
		if (isVehicleAirborne)
		{
			float num23 = continuousAirborneTimer;
			continuousAirborneTimer += Time.fixedDeltaTime;
			if (num23 < 0.12f && continuousAirborneTimer >= 0.12f && rb.linearVelocity.y > 1f && currentSpeed >= rampBoostMinSpeed)
			{
				if (SemiFunc.IsMultiplayer())
				{
					photonView.RPC("TakeoffCameraShakeRPC", RpcTarget.All);
				}
				else
				{
					TakeoffCameraShakeRPC();
				}
			}
		}
		if (wasAirborneLastFrame && !isVehicleAirborne)
		{
			smoothedPitchSpringTorque = 0f;
			landingFrontLiftCooldown = 1f;
			landingPitchFullStrengthTimer = 1f;
			if (isBackGrounded && !isFrontGrounded)
			{
				landingFrontDownForceGraceTimer = 1.5f;
			}
			if (isFrontGrounded && !isBackGrounded)
			{
				landingBackDownForceGraceTimer = 1f;
			}
			bool flag6 = false;
			if (isFrontGrounded && !isBackGrounded && continuousAirborneTimer >= 0.5f && nosediveCooldownTimer <= 0f)
			{
				bool flag7 = continuousAirborneTimer >= 1.5f;
				if (SemiFunc.IsMultiplayer())
				{
					photonView.RPC("NosediveLandingEffectsRPC", RpcTarget.All, flag7);
				}
				else
				{
					NosediveLandingEffects(flag7);
				}
				nosediveCooldownTimer = 1f;
				flag6 = true;
			}
			if (continuousAirborneTimer >= 0.5f && !flag6)
			{
				wobbleDirection = -base.transform.up;
				wobblePositionSpringVelocity += 1.5f * wobblePositionStrength * 0.5f * 60f;
				wobblePositionSpringVelocity = Mathf.Clamp(wobblePositionSpringVelocity, (0f - wobblePositionMax) * 30f, wobblePositionMax * 30f);
				wobbleRotationSpringVelocity += 1.5f * wobbleRotationStrength * 60f;
				wobbleRotationSpringVelocity = Mathf.Clamp(wobbleRotationSpringVelocity, (0f - wobbleRotationMax) * 30f, wobbleRotationMax * 30f);
				wobbleCooldownTimer = Mathf.Max(wobbleCooldownTimer, 0.5f);
			}
			if (continuousAirborneTimer >= 0.3f && !flag6 && !fallDamageActive)
			{
				if (SemiFunc.IsMultiplayer())
				{
					photonView.RPC("LandingCameraShakeRPC", RpcTarget.All, landingBufferedSpeed);
				}
				else
				{
					LandingCameraShakeRPC(landingBufferedSpeed);
				}
			}
			continuousAirborneTimer = 0f;
		}
		if (landingFrontLiftCooldown > 0f)
		{
			landingFrontLiftCooldown -= Time.fixedDeltaTime;
		}
		if (nosediveCooldownTimer > 0f)
		{
			nosediveCooldownTimer -= Time.fixedDeltaTime;
		}
		if (landingFrontDownForceGraceTimer > 0f)
		{
			if (isFrontGrounded)
			{
				landingFrontDownForceGraceTimer = 0f;
			}
			else
			{
				landingFrontDownForceGraceTimer -= Time.fixedDeltaTime;
			}
		}
		if (landingBackDownForceGraceTimer > 0f)
		{
			if (isBackGrounded)
			{
				landingBackDownForceGraceTimer = 0f;
			}
			else
			{
				landingBackDownForceGraceTimer -= Time.fixedDeltaTime;
			}
		}
		bool flag8 = isVehicleAirborne && pitchOverrideTimer <= 0f && pitchStabAirborneGraceTimer <= 0f;
		float num24 = ((flag4 | flag5 | flag8) ? 0f : 1f);
		if (pitchOverrideTimer > 0f && isVehicleAirborne && airborneBlend > 0.5f)
		{
			num24 = 1f;
		}
		if (flag8 && num24 == 0f)
		{
			pitchStabilizationBlend = 0f;
		}
		else
		{
			pitchStabilizationBlend = Mathf.MoveTowards(pitchStabilizationBlend, num24, Time.fixedDeltaTime * 5f);
		}
		float value = (0f - Vector3.Dot(rb.angularVelocity, base.transform.right)) * num * 0.1f;
		value = Mathf.Clamp(value, -60f, 60f);
		if (pitchStabilizationBlend > 0.01f)
		{
			float value2 = Mathf.Clamp(Vector3.SignedAngle(base.transform.forward, to, base.transform.right), -15f, 15f) * num * 0.1f * num2;
			value2 = Mathf.Clamp(value2, -40f, 40f);
			smoothedPitchSpringTorque = Mathf.Lerp(smoothedPitchSpringTorque, value2, Time.fixedDeltaTime * 8f);
			float num25 = 1f;
			if (isAnyWheelGrounded && groundSlopeValid && groundSlopePitchAngle < 0f)
			{
				num25 = 1f - Mathf.Clamp01(Mathf.Abs(groundSlopePitchAngle) / 90f);
			}
			bool flag9 = isAnyWheelGrounded && groundSlopeValid && currentPitchAngle + groundSlopePitchAngle > 5f;
			float num26 = ((isAnyWheelGrounded && currentPitchAngle > 0f && !flag9) ? 0.3f : 1f);
			float num27;
			if (flag9)
			{
				num27 = 5f;
				if (HasDriverControl && inputY > 0.1f)
				{
					Vector3 forward2 = base.transform.forward;
					forward2.y = 0f;
					if (forward2.sqrMagnitude > 0.001f)
					{
						forward2.Normalize();
						VehicleAddForce(forward2 * rb.mass * Mathf.Abs(Physics.gravity.y) * 2f, ForceMode.Force);
					}
					if ((bool)wheelFrontForcePoint)
					{
						VehicleAddForceAtPosition(Vector3.up * rb.mass * Mathf.Abs(Physics.gravity.y) * 1.5f, wheelFrontForcePoint.position, ForceMode.Force);
					}
				}
			}
			else
			{
				num27 = ((landingPitchFullStrengthTimer > 0f) ? 0.75f : (0.25f * num25)) * num26;
			}
			float num28 = (smoothedPitchSpringTorque + value) * pitchStabilizationBlend * num27;
			VehicleAddTorque(base.transform.right * num28, ForceMode.Force);
		}
		if (landingPitchFullStrengthTimer > 0f)
		{
			landingPitchFullStrengthTimer -= Time.fixedDeltaTime;
		}
		else
		{
			smoothedPitchSpringTorque = Mathf.Lerp(smoothedPitchSpringTorque, 0f, Time.fixedDeltaTime * 8f);
			if (flag5)
			{
				VehicleAddTorque(base.transform.right * value * 3f, ForceMode.Force);
			}
		}
		bool flag10 = false;
		for (int j = 0; j < seats.Length; j++)
		{
			if (seats[j].seatedPlayer != null && (seats[j].takeASeatTimer > 0f || !seats[j].reachedFirstMount))
			{
				flag10 = true;
				break;
			}
		}
		if (flag10)
		{
			if (!ArenaRace.instance && rb.linearVelocity.y > 0f)
			{
				float num29 = Mathf.Min(rb.linearVelocity.y * vehicleSeatDownForce, vehicleSeatDownForce);
				VehicleAddForce(VehicleDown * num29, ForceMode.Force);
			}
			if (!ArenaRace.instance)
			{
				smoothDragTarget = 2f;
			}
			float num30 = 1f - Mathf.InverseLerp(90f, 180f, vehicleUprightAngle);
			float num31 = Vector3.SignedAngle(base.transform.up, VehicleUp, base.transform.forward) * 0.5f * num30;
			float num32 = (0f - rb.angularVelocity.z) * 2f * num30;
			VehicleAddTorque(base.transform.forward * (num31 + num32), ForceMode.Force);
			float num33 = Vector3.SignedAngle(base.transform.up, VehicleUp, base.transform.right) * 0.5f * num30;
			float num34 = (0f - rb.angularVelocity.x) * 2f * num30;
			VehicleAddTorque(base.transform.right * (num33 + num34), ForceMode.Force);
		}
	}

	private void ApplyAntiFlip()
	{
		if (torqueOverrideTimer > 0f || loopModeOverrideTimer > 0f)
		{
			return;
		}
		float num = Vector3.Dot(base.transform.up, VehicleUp);
		float num2 = -0.3f;
		if (!(num > num2))
		{
			float t = Mathf.InverseLerp(num2, -1f, num);
			t = Mathf.Lerp(0.5f, 1f, t);
			Vector3 vector = Vector3.Cross(base.transform.up, VehicleUp);
			if (vector.sqrMagnitude < 0.01f)
			{
				vector = base.transform.right;
			}
			vector.Normalize();
			float num3 = 3000f * t;
			VehicleAddTorque(vector * num3, ForceMode.Acceleration);
			float num4 = 30f * t;
			VehicleAddTorque(-rb.angularVelocity * num4, ForceMode.Acceleration);
		}
	}

	private void DriftSteeringOffsetsGet(out float steerOffset, out float yawOffset)
	{
		float t = driftLowSpeedEaseProgress * driftLowSpeedEaseProgress * (3f - 2f * driftLowSpeedEaseProgress);
		float num = (isDrifting ? Mathf.Lerp(0.1f, 1f, t) : 1f);
		steerOffset = ((isDrifting && Mathf.Abs(ControlInputX) > 0.1f) ? (25f * num * (0f - driftDirection)) : 0f);
		yawOffset = driftCurrentYawOffset * num * (0f - driftDirection);
	}

	private void ApplyVehicleSteering()
	{
		if (torqueOverrideTimer > 0f || loopModeOverrideTimer > 0f || !enableSteeringPhysics || !HasDriverControl)
		{
			return;
		}
		Vector3 vector = (isVehicleAirborne ? Vector3.up : base.transform.up);
		Vector3 controlCameraForward = ControlCameraForward;
		controlCameraForward.y = 0f;
		controlCameraForward.Normalize();
		float target = Mathf.Atan2(controlCameraForward.x, controlCameraForward.z) * 57.29578f;
		if (isDrifting)
		{
			float num = Mathf.DeltaAngle(targetCameraYaw, target);
			targetCameraYaw += num * driftTurningSpeed * Time.fixedDeltaTime;
		}
		else
		{
			targetCameraYaw = target;
		}
		Vector3 vector2 = new Vector3(Mathf.Sin(targetCameraYaw * (MathF.PI / 180f)), 0f, Mathf.Cos(targetCameraYaw * (MathF.PI / 180f)));
		Vector3 forward = base.transform.forward;
		forward.y = 0f;
		forward.Normalize();
		float controlInputX = ControlInputX;
		bool flag = Mathf.Abs(controlInputX) > 0.1f;
		float magnitude = rb.linearVelocity.magnitude;
		float num2 = (fakeVelocities ? fakeVelocities.velocity.magnitude : 0f);
		float num3 = (isDrifting ? driftYawBoost : 1f);
		Vector3 target2 = ((!flag) ? vector2 : (Quaternion.AngleAxis(controlInputX * manualTurnExtraAngle, Vector3.up) * vector2));
		float num4 = Mathf.Clamp01(speedOverTime / driftBoostFullSpeedThreshold);
		bool flag2 = Mathf.Abs(driftCurrentYawOffset) > 0.5f;
		bool flag3 = Mathf.Abs(driftSmoothedSteerOffset) > 0.5f;
		if (isDrifting | flag2 | flag3)
		{
			DriftSteeringOffsetsGet(out var steerOffset, out var yawOffset);
			float smoothTime = (isDrifting ? 0.002f : 0.001f);
			driftSmoothedSteerOffset = Mathf.SmoothDamp(driftSmoothedSteerOffset, steerOffset, ref driftSteerOffsetVelocity, smoothTime);
			target2 = Quaternion.AngleAxis(driftSmoothedSteerOffset + yawOffset, Vector3.up) * vector2;
			if (isDrifting)
			{
				smoothDragTarget = Mathf.Lerp(driftLowSpeedDrag, driftDrag, num4);
			}
		}
		UpdateDriftBoostProgress(num4);
		float t = Mathf.Clamp01(num2 / (maxForwardSpeed + hyperMaxSpeed));
		float num5 = (isDrifting ? 999f : Mathf.Lerp(999f, 220f, t));
		if (!smoothedSteeringTargetInitialized)
		{
			smoothedSteeringTarget = target2;
			smoothedSteeringTargetInitialized = true;
		}
		smoothedSteeringTarget = Vector3.RotateTowards(smoothedSteeringTarget, target2, num5 * (MathF.PI / 180f) * Time.fixedDeltaTime, 0f);
		smoothedSteeringTarget.y = 0f;
		smoothedSteeringTarget.Normalize();
		if (yawOverrideTimer > 0f)
		{
			smoothedSteeringTarget = Vector3.RotateTowards(smoothedSteeringTarget, yawOverrideDirection, MathF.PI * 4f * Time.fixedDeltaTime, 0f);
			smoothedSteeringTarget.y = 0f;
			smoothedSteeringTarget.Normalize();
			yawOverrideTimer -= Time.fixedDeltaTime;
		}
		Vector3 to = smoothedSteeringTarget;
		float num6 = Vector3.SignedAngle(forward, to, vector);
		float num7 = Mathf.Abs(num6);
		float num8 = ((num7 < 15f) ? Mathf.Lerp(0.15f, 1f, num7 / 15f) : 1f);
		bool num9 = isDrifting && Mathf.Abs(controlInputX) < 0.1f;
		float num10 = Mathf.Clamp01(driftDirectionMismatchTimer / 0.1f);
		num10 = num10 * num10 * (3f - 2f * num10);
		float num11 = Mathf.Lerp(0.5f, 1.5f, num10);
		float num12 = (num9 ? 0.8f : (isDrifting ? num11 : 1f));
		if (driftExitSnapTimer > 0f)
		{
			if (flag)
			{
				driftExitSnapTimer = 0f;
			}
			else
			{
				driftExitSnapTimer -= Time.fixedDeltaTime;
			}
		}
		float num13 = Mathf.Lerp(1f, 2f, t);
		float num14 = yawSpringStrength * num8 * num12 * num13;
		float num15 = Mathf.Lerp(1f, 2f, t);
		float num16 = yawSpringDamping * num15;
		float num17 = num6 * num14;
		float num18 = (0f - Vector3.Dot(rb.angularVelocity, vector)) * num16;
		float num19 = 1f;
		if (isDrifting)
		{
			float t2 = Mathf.Clamp01((fakeVelocities ? fakeVelocities.velocity.magnitude : 0f) / (maxForwardSpeed + hyperMaxSpeed));
			num19 = Mathf.Lerp(0.333f, 1f, t2);
		}
		float t3 = Mathf.Clamp01(num2 / 4f);
		t3 = Mathf.Lerp(0.3f, 1f, t3);
		float num20 = (num17 + num18) * num3 * num19 * (isDrifting ? 1f : t3);
		VehicleAddTorque(base.transform.up * num20, ForceMode.Acceleration);
		float num21 = maxForwardSpeed + hyperMaxSpeed;
		float num22 = Mathf.Min(magnitude, num21);
		if (isVehicleAirborne)
		{
			float num23 = velocityRedirectStrength * 0.3f;
			Vector3 vector3 = base.transform.forward * magnitude - rb.linearVelocity;
			vector3.y = 0f;
			VehicleAddForce(vector3 * num23 * num22, ForceMode.Acceleration);
			return;
		}
		float num24 = ((hasDrifting && isDrifting) ? (velocityRedirectStrength * driftRedirectMultiplier) : velocityRedirectStrength);
		if (groundSlopeValid && groundSlopePitchAngle < -10f)
		{
			num24 *= Mathf.Lerp(1f, 0.15f, Mathf.Clamp01(Mathf.Abs(groundSlopePitchAngle) / 45f));
		}
		Vector3 vector4 = base.transform.forward * magnitude - rb.linearVelocity;
		if (!groundSlopeValid || !(Mathf.Abs(groundSlopePitchAngle) > 10f))
		{
			vector4.y = 0f;
		}
		else if (wallAheadScale < 1f)
		{
			vector4.y = Mathf.Min(vector4.y, 0f) * wallAheadScale;
		}
		Vector3 force = vector4 * num24 * num22;
		VehicleAddForce(force, ForceMode.Acceleration);
	}

	private void ApplyVehicleDrift()
	{
		if (!enableDriftPhysics || loopModeOverrideTimer > 0f || !hasDrifting || !HasDriverControl)
		{
			return;
		}
		Vector3 controlCameraForward = ControlCameraForward;
		controlCameraForward.y = 0f;
		controlCameraForward.Normalize();
		Vector3 forward = base.transform.forward;
		forward.y = 0f;
		forward.Normalize();
		float controlInputX = ControlInputX;
		bool flag = Mathf.Abs(controlInputX) > 0.1f;
		float f = Vector3.SignedAngle(to: (!flag) ? controlCameraForward : (Quaternion.AngleAxis(controlInputX * manualTurnExtraAngle, Vector3.up) * controlCameraForward), from: forward, axis: Vector3.up);
		float num = driftAngleThreshold * 0.5f;
		float num2 = ((Mathf.Abs(controlInputX) > 0.1f) ? Mathf.Sign(controlInputX) : 0f);
		float f2 = Vector3.SignedAngle(Vector3.up, base.transform.up, base.transform.forward);
		float num3 = Mathf.Sign(f2);
		if (Mathf.Abs(f2) < 5f)
		{
			num3 = 0f;
		}
		if (driftCooldownTimer > 0f)
		{
			driftCooldownTimer -= Time.fixedDeltaTime;
		}
		float num4 = (fakeVelocities ? fakeVelocities.velocity.magnitude : 0f);
		float num5 = num2;
		if (isVehicleAirborne)
		{
			if (flag && driftCooldownTimer <= 0f)
			{
				driftQueuedWhileAirborne = true;
				driftQueuedDirection = num5;
			}
			else if (!flag)
			{
				driftQueuedWhileAirborne = false;
			}
		}
		bool flag2 = flag && Mathf.Abs(f) > num && isBackGrounded && driftCooldownTimer <= 0f;
		if (((driftQueuedWhileAirborne && isBackGrounded) & flag) && driftCooldownTimer <= 0f)
		{
			driftQueuedWhileAirborne = false;
			flag2 = true;
			num5 = driftQueuedDirection;
		}
		if ((isDrifting & flag) && num3 != 0f && num5 != 0f && num5 != num3)
		{
			driftDirectionMismatchTimer += Time.fixedDeltaTime;
			driftTimer = driftMinDuration;
			driftDirection = Mathf.MoveTowards(driftDirection, num5, Time.fixedDeltaTime * 10f);
			driftSwitchImpactCooldown = 0.5f;
			impactHistorySampleCount = 0;
		}
		else
		{
			driftDirectionMismatchTimer = 0f;
			if (flag2 && (!isDrifting || (num5 != 0f && (num5 == num3 || num3 == 0f))))
			{
				if (!isDrifting)
				{
					driftLowSpeedEaseProgress = 1f;
					Vector3 linearVelocity = rb.linearVelocity;
					float y = linearVelocity.y;
					float magnitude = new Vector3(linearVelocity.x, 0f, linearVelocity.z).magnitude;
					Vector3 controlCameraForward2 = ControlCameraForward;
					controlCameraForward2.y = 0f;
					controlCameraForward2.Normalize();
					Vector3 vector = controlCameraForward2 * magnitude;
					rb.linearVelocity = new Vector3(vector.x, y, vector.z);
				}
				driftTimer = driftMinDuration;
				driftDirection = num5;
			}
			else if ((isDrifting & flag) && num5 != 0f && (num5 == num3 || num3 == 0f))
			{
				driftTimer = driftMinDuration;
				driftDirection = num5;
			}
		}
		bool flag3 = Mathf.Abs(controlInputX) <= 0.1f;
		if ((driftTimer > 0f) & flag3)
		{
			driftTimer = 0f;
		}
		else if (driftTimer > 0f)
		{
			driftTimer -= Time.fixedDeltaTime;
		}
		if (isVehicleAirborne)
		{
			if (isDrifting && !driftPausedByAirborne)
			{
				driftPausedByAirborne = true;
				driftPausedBoostLevel = driftBoostLevel;
				driftPausedBoostProgress = driftBoostProgress;
			}
			driftTimer = 0f;
		}
		if (driftExitSnapTimer > 0f)
		{
			driftTimer = 0f;
		}
		if (driftStateChangeCooldown > 0f)
		{
			driftStateChangeCooldown -= Time.fixedDeltaTime;
		}
		if (AIControlActive && aiDriftOverrideTimer > 0f)
		{
			driftDirection = ((aiDriftOverrideDirection >= 0f) ? 1f : (-1f));
			driftTimer = driftMinDuration;
		}
		bool flag4 = driftTimer > 0f;
		if (flag4 != isDrifting && driftStateChangeCooldown <= 0f)
		{
			driftStateChangeCooldown = 0.1f;
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SetDriftingRPC", RpcTarget.All, flag4);
			}
			else
			{
				SetDriftingLocal(flag4);
			}
		}
		if (!isVehicleAirborne && driftPausedByAirborne && !isDrifting)
		{
			driftPausedByAirborne = false;
		}
		Vector3 linearVelocity2 = rb.linearVelocity;
		linearVelocity2.y = 0f;
		driftIntensity = (linearVelocity2 - Vector3.Project(linearVelocity2, base.transform.forward)).magnitude;
		if (!isDrifting)
		{
			return;
		}
		driftDurationTimer += Time.fixedDeltaTime;
		if (!isVehicleAirborne)
		{
			if (driftLowSpeedEaseProgress < 1f)
			{
				driftLowSpeedEaseProgress += Time.fixedDeltaTime / driftLowSpeedEaseDuration;
				driftLowSpeedEaseProgress = Mathf.Clamp01(driftLowSpeedEaseProgress);
			}
			float t = driftLowSpeedEaseProgress * driftLowSpeedEaseProgress * (3f - 2f * driftLowSpeedEaseProgress);
			smoothAngularDragTarget = Mathf.Lerp(6f, driftOriginalAngularDrag, t);
			Vector3 controlCameraForward3 = ControlCameraForward;
			controlCameraForward3.y = 0f;
			controlCameraForward3.Normalize();
			Vector3 vector2 = Vector3.Cross(Vector3.up, controlCameraForward3);
			float num6 = Mathf.Clamp01(num4 / (maxForwardSpeed + hyperMaxSpeed));
			float num7 = Mathf.Lerp(0.05f, 1f, num6);
			float num8 = num6 * num6;
			Vector3 forward2 = base.transform.forward;
			forward2.y = 0f;
			forward2.Normalize();
			Vector3 forward3 = base.transform.forward;
			if (wallAheadScale < 1f && forward3.y > 0f)
			{
				forward3.y *= wallAheadScale;
				forward3.Normalize();
			}
			VehicleAddForce(vector2 * driftForce * 10f * driftDirection * (num8 * 3.5f), ForceMode.Force);
			VehicleAddForce(controlCameraForward3 * driftForce * num7, ForceMode.Force);
			VehicleAddForce(forward3 * driftForce * 5f * num7, ForceMode.Force);
			Vector3 obj = (fakeVelocities ? new Vector3(fakeVelocities.velocity.x, 0f, fakeVelocities.velocity.z) : Vector3.zero);
			float magnitude2 = (obj - Vector3.Project(obj, forward2)).magnitude;
			float num9 = 1f - Mathf.Clamp01(magnitude2 / Mathf.Max(num4, 0.1f));
			float num10 = Mathf.Max(driftForce * 10f * (num8 * 3.5f) * num9, 0.1f);
			VehicleAddForce(forward3 * num10, ForceMode.Force);
			Vector3 vector3 = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
			Vector3 vector4 = ((!(vector3.sqrMagnitude > 1f)) ? base.transform.forward : Vector3.ProjectOnPlane(vector3.normalized, base.transform.up).normalized);
			float num11 = (0f - Physics.gravity.y) * vector4.y;
			if (num11 > 0f)
			{
				VehicleAddForce(vector4 * num11, ForceMode.Acceleration);
			}
		}
	}

	private void ApplyVehicleAirborne()
	{
		if (!enableAirbornePhysics)
		{
			return;
		}
		bool flag = !isFrontGrounded && !isBackGrounded;
		if (flag)
		{
			airborneBlend = Mathf.MoveTowards(airborneBlend, 1f, Time.fixedDeltaTime * airborneBlendSpeed);
		}
		else
		{
			airborneBlend = Mathf.MoveTowards(airborneBlend, 0f, Time.fixedDeltaTime * airborneBlendSpeed);
		}
		if (!flag)
		{
			pitchHistory[pitchHistoryIndex] = (groundSlopeValid ? groundSlopePitchAngle : currentPitchAngle);
			pitchHistoryIndex = (pitchHistoryIndex + 1) % pitchHistory.Length;
			if (pitchHistoryFillCount < pitchHistory.Length)
			{
				pitchHistoryFillCount++;
			}
		}
		if (flag)
		{
			float num = 0f - currentPitchAngle;
			if (!wasFullyAirborne)
			{
				int num2 = Mathf.Min(pitchHistoryFillCount, 50);
				float num3 = num;
				for (int i = 0; i < num2; i++)
				{
					int num4 = (pitchHistoryIndex - 1 - i + pitchHistory.Length) % pitchHistory.Length;
					if (pitchHistory[num4] > num3)
					{
						num3 = pitchHistory[num4];
					}
				}
				airborneAnimatedPitch = num3;
				airborneAnimatedPeakTarget = 0f - num3;
			}
			float num5 = airborneTargetPitch;
			float num6 = ((airborneAnimatedPitch > num5) ? 1.275f : 0f);
			float num7 = airbornePitchSpeed * (1f + num6);
			airborneAnimatedPitch = Mathf.MoveTowards(airborneAnimatedPitch, num5, Time.fixedDeltaTime * num7);
		}
		wasFullyAirborne = flag;
		if (flag && airborneBlend > 0f && airbornePitchStrength > 0f)
		{
			float num8 = 0f - currentPitchAngle;
			float num9 = Vector3.Dot(rb.angularVelocity, base.transform.right);
			float num10 = Mathf.Clamp(airborneAnimatedPitch - num8, -15f, 15f);
			float num11 = ((num10 > 0f) ? 1.5f : 1f);
			float num12 = (0f - num10) * airbornePitchStrength * num11;
			float num13 = (0f - num9) * airbornePitchStrength * 0.5f;
			VehicleAddTorque(base.transform.right * (num12 + num13) * airborneBlend, ForceMode.Force);
		}
		if (isVehicleAirborne)
		{
			bool flag2 = lastValidSlopeTimer > 0f && lastValidSlopeAngle > 10f;
			if ((customGravityOverrideTimer > 0f) | flag2)
			{
				currentFallGravity = 0f;
				accumulatedFallVelocity = 0f;
				currentCustomGravitySpeed = 0f;
				if (AIControlActive)
				{
					currentCustomGravitySpeed = fallGravityTopSpeed;
				}
			}
			else
			{
				if (rb.linearVelocity.y > 0.1f)
				{
					currentFallGravity = 0f;
					accumulatedFallVelocity = 0f;
					currentCustomGravitySpeed = 0f;
				}
				else
				{
					if (currentFallGravity <= 0f)
					{
						fallGravityStartHeight = base.transform.position.y;
					}
					currentFallGravity += fallGravityAcceleration * Time.fixedDeltaTime;
					currentFallGravity = Mathf.Min(currentFallGravity, fallGravityMax);
					accumulatedFallVelocity += Time.fixedDeltaTime;
				}
				float num14 = Mathf.Clamp01(accumulatedFallVelocity / fallGravityEaseInDuration);
				num14 = num14 * num14 * num14;
				currentCustomGravitySpeed = num14 * fallGravityTopSpeed;
				if (AIControlActive)
				{
					currentCustomGravitySpeed = fallGravityTopSpeed;
				}
				float num15 = fallGravityStartHeight - base.transform.position.y;
				float num16 = fallGravityMax * fallDamageThresholdPercent;
				if (currentFallGravity >= num16 && num15 >= 6f && !fallDamageDisabled)
				{
					fallDamageActive = true;
				}
			}
		}
		else if (!isVehicleAirborne)
		{
			if (wasAirborneLastFrame && fallDamageActive)
			{
				TriggerFallDamageLanding();
			}
			if (wasAirborneLastFrame && airborneBlend > 0.3f)
			{
				landingImpactCooldown = 0.5f;
				impactHistorySampleCount = 0;
				distanceTraveledAtSmallSpeed = 0f;
				distanceTraveledAtMediumSpeed = 0f;
				distanceTraveledAtBigSpeed = 0f;
			}
			currentFallGravity = 0f;
			accumulatedFallVelocity = 0f;
			currentCustomGravitySpeed = 0f;
			fallDamageActive = false;
		}
		wasAirborneLastFrame = isVehicleAirborne;
		wasFrontGroundedLastFrame = isFrontGrounded;
		wasBackGroundedLastFrame = isBackGrounded;
	}

	private void ApplyVehicleWheelForces()
	{
		if (!enableWheelPhysics || (isFrontGrounded && isBackGrounded && airborneBlend <= 0f))
		{
			return;
		}
		Vector3 linearVelocity = rb.linearVelocity;
		if (linearVelocity.magnitude < 0.5f)
		{
			return;
		}
		float num = Vector3.Dot(linearVelocity, base.transform.forward);
		bool flag = num > 0f;
		bool flag2 = num < 0f;
		int layerMask = layerMaskDefaultPhysGrab;
		if (frontLiftUpCooldown > 0f)
		{
			frontLiftUpCooldown -= Time.fixedDeltaTime;
		}
		if (frontLiftDownCooldown > 0f)
		{
			frontLiftDownCooldown -= Time.fixedDeltaTime;
		}
		if (flag && (bool)wheelFront && (bool)wheelFrontForcePoint && landingFrontLiftCooldown <= 0f)
		{
			RaycastHit hitInfo2;
			if (isFrontGrounded && frontLiftUpCooldown <= 0f)
			{
				Vector3 halfExtents = wheelFront.localScale * 0.5f;
				halfExtents.x = Mathf.Abs(halfExtents.x);
				halfExtents.y = Mathf.Abs(halfExtents.y);
				halfExtents.z = Mathf.Abs(halfExtents.z);
				Collider[] array = Physics.OverlapBox(wheelFront.position, halfExtents, wheelFront.rotation, layerMask, QueryTriggerInteraction.Ignore);
				for (int i = 0; i < array.Length; i++)
				{
					if (array[i].transform.IsChildOf(base.transform) || array[i].attachedRigidbody == rb)
					{
						continue;
					}
					float num2 = wallAheadScale;
					Vector3 vector = array[i].ClosestPoint(wheelFront.position) - wheelFront.position;
					if (vector.sqrMagnitude > 0.0001f && Physics.Raycast(wheelFront.position, vector.normalized, out var hitInfo, vector.magnitude + 0.5f, layerMask, QueryTriggerInteraction.Ignore))
					{
						float num3 = Vector3.Angle(hitInfo.normal, Vector3.up);
						if (num3 > 50f)
						{
							float num4 = Mathf.Clamp01(1f - (num3 - 50f) / 40f);
							num2 = Mathf.Min(num2, num4);
						}
					}
					float num5 = Mathf.Abs(num);
					float t = Mathf.Clamp01(num5 / wheelFrontForceMaxSpeed);
					float num6 = Mathf.Lerp(wheelFrontForceMin, wheelFrontForceMax, t);
					float num7 = Mathf.Clamp01((speedOverTime + hyperSpeedOverTime) / (maxForwardSpeed + hyperMaxSpeed));
					float num8 = ((isFrontGrounded && isBackGrounded) ? (3f + num7 * 1f) : 1f);
					VehicleAddForceAtPosition(Vector3.up * num5 * num6 * num2 * num8, wheelFrontForcePoint.position, ForceMode.Force);
					frontLiftDownCooldown = 1f;
					break;
				}
			}
			else if (isBackGrounded && frontLiftDownCooldown <= 0f && Physics.Raycast(wheelFrontForcePoint.position, Vector3.down, out hitInfo2, 1f) && hitInfo2.collider.gameObject.layer == LayerMask.NameToLayer("Default"))
			{
				float num9 = Mathf.Abs(num);
				float t2 = Mathf.Clamp01(num9 / wheelFrontForceMaxSpeed);
				float num10 = Mathf.Lerp(wheelFrontForceMin, wheelFrontForceMax, t2);
				VehicleAddForceAtPosition(Vector3.down * num9 * num10 * 0.5f, wheelFrontForcePoint.position, ForceMode.Force);
				frontLiftUpCooldown = 1f;
			}
		}
		bool flag3 = groundSlopeValid && Mathf.Abs(groundSlopePitchAngle) > 10f;
		if (((landingFrontDownForceGraceTimer > 0f && landingFrontDownForceGraceTimer <= 1f) & flag) && (bool)wheelFrontForcePoint && isBackGrounded && !isFrontGrounded && !flag3)
		{
			float num11 = Mathf.Abs(num);
			float t3 = Mathf.Clamp01(num11 / wheelFrontForceMaxSpeed);
			float num12 = Mathf.Lerp(wheelFrontForceMin, wheelFrontForceMax, t3);
			VehicleAddForceAtPosition(Vector3.down * num11 * num12 * 0.5f, wheelFrontForcePoint.position, ForceMode.Force);
		}
		if (landingBackDownForceGraceTimer > 0f && (bool)wheelBackForcePoint && isFrontGrounded && !isBackGrounded && !flag3)
		{
			float num13 = Mathf.Abs(num);
			float t4 = Mathf.Clamp01(num13 / wheelBackForceMaxSpeed);
			float num14 = Mathf.Lerp(wheelBackForceMin, wheelBackForceMax, t4);
			VehicleAddForceAtPosition(Vector3.down * num13 * num14 * 0.5f, wheelBackForcePoint.position, ForceMode.Force);
		}
		if (isFrontGrounded && !isBackGrounded && (bool)wheelBackForcePoint)
		{
			float num15 = rb.mass * Mathf.Abs(Physics.gravity.y) * 3f;
			VehicleAddForceAtPosition(Vector3.down * num15, wheelBackForcePoint.position, ForceMode.Force);
			Vector3 forward = base.transform.forward;
			forward.y = 0f;
			if (forward.sqrMagnitude > 0.001f)
			{
				forward.Normalize();
				float num16 = rb.mass * Mathf.Abs(Physics.gravity.y) * 1f;
				VehicleAddForce(forward * num16, ForceMode.Force);
			}
		}
		if (!flag2 || !wheelBack || !wheelBackForcePoint)
		{
			return;
		}
		Vector3 halfExtents2 = wheelBack.localScale * 0.5f;
		halfExtents2.x = Mathf.Abs(halfExtents2.x);
		halfExtents2.y = Mathf.Abs(halfExtents2.y);
		halfExtents2.z = Mathf.Abs(halfExtents2.z);
		Collider[] array2 = Physics.OverlapBox(wheelBack.position, halfExtents2, wheelBack.rotation, layerMask, QueryTriggerInteraction.Ignore);
		for (int j = 0; j < array2.Length; j++)
		{
			if (array2[j].transform.IsChildOf(base.transform) || array2[j].attachedRigidbody == rb)
			{
				continue;
			}
			float num17 = wallAheadScale;
			Vector3 vector2 = array2[j].ClosestPoint(wheelBack.position) - wheelBack.position;
			if (vector2.sqrMagnitude > 0.0001f && Physics.Raycast(wheelBack.position, vector2.normalized, out var hitInfo3, vector2.magnitude + 0.5f, layerMask, QueryTriggerInteraction.Ignore))
			{
				float num18 = Vector3.Angle(hitInfo3.normal, Vector3.up);
				if (num18 > 50f)
				{
					float num19 = Mathf.Clamp01(1f - (num18 - 50f) / 40f);
					num17 = Mathf.Min(num17, num19);
				}
			}
			float num20 = Mathf.Abs(num);
			float t5 = Mathf.Clamp01(num20 / wheelBackForceMaxSpeed);
			float num21 = Mathf.Lerp(wheelBackForceMin, wheelBackForceMax, t5);
			VehicleAddForceAtPosition(VehicleUp * num20 * num21 * num17, wheelBackForcePoint.position, ForceMode.Force);
			break;
		}
	}

	private void ApplyWheelGrounding()
	{
		float num = (fakeVelocities ? fakeVelocities.velocity.magnitude : 0f);
		if (num < 0.5f)
		{
			return;
		}
		LayerMask layerMask = SemiFunc.LayerMaskGetVisionObstruct();
		float num2 = num / (maxForwardSpeed + hyperMaxSpeed);
		float num3 = (groundSlopeValid ? Mathf.Abs(groundSlopePitchAngle) : 0f);
		float num4 = 1f;
		float num5 = Mathf.Lerp(1f, 3f, Mathf.Clamp01(num3 / 45f));
		int num6;
		float num7;
		if (isVehicleAirborne)
		{
			num6 = ((pitchStabAirborneGraceTimer > 0f) ? 1 : 0);
			if (num6 != 0)
			{
				num7 = 0.5f;
				goto IL_00b9;
			}
		}
		else
		{
			num6 = 0;
		}
		num7 = (isVehicleAirborne ? 0f : 1f);
		goto IL_00b9;
		IL_00b9:
		float num8 = num7;
		float t = Mathf.Clamp01((vehicleUprightAngle - 30f) / 30f);
		Vector3 vector = Vector3.Lerp(VehicleDown, Vector3.down, t);
		float num9 = Mathf.Lerp(4f, 8f, num2);
		Vector3 force = vector * wheelGroundingForce * num9 * num2 * num4 * num8;
		float maxDistance = ((num6 != 0) ? (wheelGroundingRayDistance * 2f * num5) : (wheelGroundingRayDistance * num5));
		Vector3 direction = Vector3.Lerp(VehicleDown, Vector3.down, t);
		if ((bool)wheelFront && (bool)wheelFrontForcePoint && Physics.Raycast(wheelFront.position, direction, maxDistance, layerMask, QueryTriggerInteraction.Ignore))
		{
			VehicleAddForceAtPosition(force, wheelFrontForcePoint.position, ForceMode.Force);
		}
		if ((bool)wheelBack && (bool)wheelBackForcePoint && Physics.Raycast(wheelBack.position, direction, maxDistance, layerMask, QueryTriggerInteraction.Ignore))
		{
			VehicleAddForceAtPosition(force, wheelBackForcePoint.position, ForceMode.Force);
		}
	}

	private void ApplySlopeDownforce()
	{
		bool flag = (groundSlopeValid ? (groundSlopePitchAngle < -3f) : (lastValidSlopeAngle > 5f && Vector3.Dot(rb.linearVelocity, VehicleDown) > 0.5f));
		float num;
		if (groundSlopeValid)
		{
			num = Mathf.Abs(groundSlopePitchAngle);
			if (isVehicleAirborne)
			{
				lastValidSlopeAngle = num;
				lastValidSlopeTimer = 1f;
			}
			if (wasAirborneLastFrame && !isVehicleAirborne)
			{
				lastValidSlopeAngle = 0f;
				lastValidSlopeTimer = 0f;
			}
		}
		else
		{
			if (!(lastValidSlopeTimer > 0f))
			{
				return;
			}
			num = lastValidSlopeAngle;
			lastValidSlopeTimer -= Time.fixedDeltaTime;
		}
		if (groundSlopeValid && groundSlopePitchAngle > 70f)
		{
			float num2 = Mathf.InverseLerp(70f, 80f, groundSlopePitchAngle);
			VehicleAddForce(-base.transform.forward * rb.mass * Mathf.Abs(Physics.gravity.y) * num2, ForceMode.Force);
		}
		if (num < 5f || !flag)
		{
			return;
		}
		float f = num * (MathF.PI / 180f);
		float num3 = Mathf.Abs(Physics.gravity.y) * Mathf.Sin(f);
		VehicleAddForce(base.transform.forward * rb.mass * num3, ForceMode.Force);
		float num4 = Mathf.Abs(Physics.gravity.y) * Mathf.Cos(f);
		float num5 = (flag ? Mathf.Lerp(1f, 0.1f, Mathf.Clamp01(num / 30f)) : 1f);
		float num6 = (isAnyWheelGrounded ? (1f - Mathf.Clamp01(num / 90f)) : 1f);
		Vector3 vector = (isAnyWheelGrounded ? Vector3.down : (-base.transform.up));
		VehicleAddForce(vector * rb.mass * num4 * num5 * num6, ForceMode.Force);
		if (airborneBlend > 0.01f)
		{
			float num7 = Mathf.Abs(Physics.gravity.y) * Mathf.Clamp01(airborneBlend * 2f);
			VehicleAddForce(Vector3.down * rb.mass * num7, ForceMode.Force);
		}
		Vector3 linearVelocity = rb.linearVelocity;
		if (!(linearVelocity.magnitude < 0.5f))
		{
			Vector3 up = base.transform.up;
			float num8 = Vector3.Dot(linearVelocity, up);
			if (num8 > 0f)
			{
				float num9 = Mathf.Clamp01(num / 25f);
				Vector3 linearVelocity2 = linearVelocity - up * num8 * num9;
				rb.linearVelocity = linearVelocity2;
			}
		}
	}

	private void ApplyStairApproachAssist()
	{
		if (!enableStairApproachAssist || !wheelFront || !wheelFrontForcePoint || !HasDriverControl || inputY <= 0f || isVehicleAirborne || !isAnyWheelGrounded || vehicleUprightAngle > 30f)
		{
			return;
		}
		if (stairAssistCooldown > 0f)
		{
			stairAssistCooldown -= Time.fixedDeltaTime;
			return;
		}
		Vector3 forward = base.transform.forward;
		forward.y = 0f;
		forward.Normalize();
		Vector3 position = wheelFront.position;
		_ = rb.linearVelocity.magnitude;
		float num = Vector3.Dot(rb.linearVelocity, forward);
		if (!(speedOverTime >= 0.5f) || !(num < 1.5f))
		{
			return;
		}
		LayerMask layerMask = SemiFunc.LayerMaskGetVisionObstruct();
		bool flag = false;
		int num2 = 0;
		float num3 = float.MaxValue;
		float num4 = float.MinValue;
		for (int i = 0; i < 3; i++)
		{
			if (Physics.Raycast(position + Vector3.up * (0.05f + (float)i * 0.15f), forward, out var hitInfo, 1.2f, layerMask, QueryTriggerInteraction.Ignore) && !hitInfo.transform.IsChildOf(base.transform))
			{
				flag = true;
				num2++;
				if (hitInfo.distance < num3)
				{
					num3 = hitInfo.distance;
				}
				if (hitInfo.distance > num4)
				{
					num4 = hitInfo.distance;
				}
			}
		}
		if (flag)
		{
			if (num2 >= 3 && num4 - num3 < 0.15f)
			{
				Vector3 forward2 = base.transform.forward;
				forward2.y = 0f;
				forward2.Normalize();
				float num5 = Vector3.SignedAngle(base.transform.forward, forward2, base.transform.right);
				float num6 = Vector3.Dot(rb.angularVelocity, base.transform.right);
				float num7 = num5 * 10f - num6 * 5f;
				VehicleAddTorque(base.transform.right * num7, ForceMode.Force);
				stairAssistActiveTimer = 0.15f;
			}
			else
			{
				float t = Mathf.InverseLerp(0.5f, 2f, speedOverTime);
				float num8 = Mathf.Lerp(60f, 150f, t);
				float num9 = Mathf.Lerp(10f, 25f, t);
				VehicleAddForceAtPosition(Vector3.up * num8, wheelFrontForcePoint.position, ForceMode.Force);
				VehicleAddForce(forward * num9, ForceMode.Acceleration);
				stairAssistActiveTimer = 0.15f;
			}
		}
	}

	private void ApplyLandingAlign()
	{
		if (landingAlignTimer <= 0f || isVehicleAirborne || !groundSlopeValid || vehicleUprightAngle > 60f)
		{
			return;
		}
		Vector3 linearVelocity = rb.linearVelocity;
		float magnitude = linearVelocity.magnitude;
		if (magnitude < 1f)
		{
			return;
		}
		Vector3 forward = base.transform.forward;
		forward.y = 0f;
		forward.Normalize();
		Vector3 vector = Vector3.Cross(Quaternion.AngleAxis(0f - groundSlopePitchAngle, base.transform.right) * forward, base.transform.right).normalized;
		if (Vector3.Dot(vector, Vector3.up) < 0f)
		{
			vector = -vector;
		}
		float num = Mathf.Clamp01(landingAlignTimer);
		float num2 = Mathf.Abs(0f - currentPitchAngle - groundSlopePitchAngle);
		if (num2 < 45f)
		{
			float num3 = Vector3.Dot(linearVelocity, vector);
			if (num3 > 0.5f)
			{
				float num4 = 1f - Mathf.InverseLerp(20f, 45f, num2);
				Vector3 vector2 = linearVelocity - vector * num3 * num * num4;
				rb.linearVelocity = vector2.normalized * magnitude;
			}
		}
		if (isFrontGrounded && isBackGrounded)
		{
			float num5 = 0f - currentPitchAngle - groundSlopePitchAngle;
			if (Mathf.Abs(num5) > 2f)
			{
				float num6 = Mathf.Clamp(num5, -15f, 15f) * 2f * num;
				VehicleAddTorque(base.transform.right * num6, ForceMode.Force);
			}
		}
	}

	private void ApplyRampBoost()
	{
		if (enableRampBoost && groundSlopeValid && !(groundSlopePitchAngle < rampBoostMinSlopeAngle) && !(groundSlopePitchAngle > 70f) && !isVehicleAirborne && isFrontGrounded && isBackGrounded && !(inputY <= 0.1f) && !(Mathf.Asin(base.transform.forward.y) * 57.29578f < -5f) && !(new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).magnitude < rampBoostMinSpeed))
		{
			float num = Mathf.InverseLerp(rampBoostMinSlopeAngle, rampBoostMaxSlopeAngle, groundSlopePitchAngle);
			float num2 = rampBoostForce * catchUpMultiplier * 10f * num * inputY;
			VehicleAddForce(base.transform.forward * num2, ForceMode.Acceleration);
		}
	}

	private void ApplySeatedPlayerForces()
	{
		if (!enablePlayerPhysics)
		{
			return;
		}
		for (int i = 0; i < seats.Length; i++)
		{
			VehicleSeat vehicleSeat = seats[i];
			PlayerAvatar seatedPlayer = vehicleSeat.seatedPlayer;
			if (!seatedPlayer || !PlayerPhysicsReady(seatedPlayer))
			{
				continue;
			}
			PlayerTumble tumble = seatedPlayer.tumble;
			tumble.physGrabObject.OverrideMaterial(SemiFunc.PhysicMaterialSlippery());
			tumble.physGrabObject.OverrideZeroGravity(0.2f);
			tumble.physGrabObject.impactDetector.ImpactDisable(0.2f);
			seatedPlayer.physGrabber.OverridePhysGrabForcesDisable(0.2f);
			if (seatedPlayer.isLocal)
			{
				tumble.OverrideTumbleUIDisable(0.2f);
			}
			if (loopModeOverrideTimer > 0f)
			{
				tumble.DisableCustomGravity(0.2f);
			}
			bool flag = loopModeOverrideTimer > 0f || Mathf.Abs(Mathf.DeltaAngle(base.transform.eulerAngles.z, 0f)) <= 10f;
			float num = Vector3.Distance(tumble.rb.position, vehicleSeat.seatTransform.position);
			if (!ArenaRace.instance && num > 0.5f && vehicleSeat.reachedFirstMount && vehicleSeat.firstMountTransform != null)
			{
				vehicleSeat.reachedFirstMount = false;
			}
			if (vehicleSeat.reachedFirstMount || vehicleSeat.firstMountTransform == null)
			{
				if (!tumble.rb.isKinematic)
				{
					Vector3 pointVelocity = rb.GetPointVelocity(tumble.rb.position);
					tumble.rb.linearVelocity = pointVelocity;
					Vector3 vector = vehicleSeat.seatTransform.position - tumble.rb.position;
					tumble.rb.linearVelocity += vector / Time.fixedDeltaTime * 0.5f;
					tumble.rb.angularVelocity = rb.angularVelocity;
					Vector3 torque = SemiFunc.PhysFollowRotation(tumble.transform, vehicleSeat.seatTransform.rotation, tumble.rb, 1f);
					tumble.rb.AddTorque(torque, ForceMode.Impulse);
				}
			}
			else
			{
				Transform transform;
				if (!vehicleSeat.reachedFirstMount && vehicleSeat.firstMountTransform != null)
				{
					transform = vehicleSeat.firstMountTransform;
					if ((Vector3.Distance(tumble.rb.position, vehicleSeat.firstMountTransform.position) <= 0.05f) & flag)
					{
						vehicleSeat.reachedFirstMount = true;
					}
				}
				else
				{
					transform = vehicleSeat.seatTransform;
				}
				Vector3 position = transform.position;
				Vector3 direction = tumble.rb.position - vehicleSeat.seatTransform.position;
				Vector3 vector2 = base.transform.InverseTransformDirection(direction);
				if (num > 0.3f)
				{
					float num2 = Mathf.Max(0f, 0f - vector2.z);
					float num3 = num2 * 0.3f;
					float x = vector2.x;
					float num4 = Mathf.Sign(x) * Mathf.Max(0f, Mathf.Abs(x) - 0.2f) * 0.5f;
					if (Mathf.Abs(x) < 0.3f && num2 > 0.3f)
					{
						num4 = 0.5f;
					}
					position += base.transform.up * num3 + base.transform.right * num4;
				}
				Vector3 vector3 = SemiFunc.PhysFollowPosition(tumble.rb.position, position, tumble.rb.linearVelocity, vehicleSeat.followForce);
				tumble.rb.AddForce(vector3 * vehicleSeat.followForce * Time.fixedDeltaTime, ForceMode.Impulse);
				Vector3 torque2 = SemiFunc.PhysFollowRotation(tumble.transform, transform.rotation, tumble.rb, 3f);
				tumble.rb.AddTorque(torque2, ForceMode.Impulse);
			}
			tumble.physGrabObject.OverrideMass(vehicleSeat.playerMass);
			if (vehicleUprightAngle < 90f)
			{
				bool num5 = isFrontGrounded && isBackGrounded;
				bool flag2 = groundSlopeValid && groundSlopePitchAngle < -3f;
				bool num6 = !num5 | flag2;
				Vector3 vector4 = -vehicleSeat.seatTransform.up;
				Vector3 vector5 = (num6 ? Vector3.up : VehicleUp);
				tumble.rb.AddForce(vector4 * vehicleSeat.downSeatForce * 2f, ForceMode.Force);
				VehicleAddForce(vector5 * vehicleSeat.downSeatForce * 2f, ForceMode.Force);
			}
		}
	}

	private void ApplyVelocityLimits()
	{
		if (hasAnySeatedPlayerCached || AIControlActive || AITumbleImmune)
		{
			seatedLimitsTimer = 1f;
			physGrabObject.OverrideZeroGravity(0.2f);
		}
		else if (seatedLimitsTimer > 0f)
		{
			seatedLimitsTimer -= Time.fixedDeltaTime;
		}
		float num = currentCustomGravitySpeed * Time.fixedDeltaTime;
		Vector3 vector = ((loopModeOverrideTimer > 0f || base.transform.forward.y > 0f) ? (-base.transform.up) : Vector3.down);
		rb.linearVelocity += vector * num;
		if (isDrifting)
		{
			Vector3 vector2 = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
			float t = Mathf.Clamp01(driftStartSpeed / (maxForwardSpeed + hyperMaxSpeed));
			float num2 = Mathf.Lerp(Mathf.Lerp(driftMaxSpeed * driftMinSpeedRatio, driftMaxSpeed, t), t: (driftSpeedRampUpTime > 0f) ? Mathf.Clamp01(driftDurationTimer / driftSpeedRampUpTime) : 1f, b: driftMaxSpeed * 1.2f);
			if (vector2.magnitude > num2)
			{
				vector2 = vector2.normalized * num2;
				rb.linearVelocity = new Vector3(vector2.x, rb.linearVelocity.y, vector2.z);
			}
		}
		Vector3 vector3 = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
		float magnitude = vector3.magnitude;
		float num3 = magnitude * 3.6f * 2f;
		bool num4 = (groundSlopeValid ? (groundSlopePitchAngle < -10f) : (lastValidSlopeTimer > 0f && lastValidSlopeAngle > 10f));
		float num5 = (groundSlopeValid ? Mathf.Abs(groundSlopePitchAngle) : lastValidSlopeAngle);
		float num6 = (num4 ? Mathf.Lerp(1f, 2f, Mathf.Clamp01(num5 / 45f)) : 1f);
		float num7 = maxSpeedKmh * catchUpMultiplier;
		float num8 = softMaxSpeedKmh * catchUpMultiplier;
		float num9 = (isVehicleAirborne ? 0.15f : 1f);
		Vector3 vector4 = ((magnitude > 0.001f) ? (vector3 / magnitude) : Vector3.zero);
		if (num3 > num7 * num6)
		{
			float num10 = num7 * num6 / 3.6f / 2f;
			float num11 = Mathf.Lerp(magnitude, num10, 1f - Mathf.Exp(-10f * num9 * Time.fixedDeltaTime));
			rb.linearVelocity = new Vector3(vector4.x * num11, rb.linearVelocity.y, vector4.z * num11);
		}
		else if (!isDrifting && num3 > num8 * num6)
		{
			float maxDelta = softMaxSpeedDecayRate * num9 * Time.fixedDeltaTime;
			float num12 = Mathf.MoveTowards(num3, num8 * num6, maxDelta) / 3.6f / 2f;
			rb.linearVelocity = new Vector3(vector4.x * num12, rb.linearVelocity.y, vector4.z * num12);
		}
		if (!(seatedLimitsTimer > 0f))
		{
			return;
		}
		Vector3 vector5 = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
		if (vector5.magnitude > maxRBVelocity)
		{
			vector5 = vector5.normalized * maxRBVelocity;
			rb.linearVelocity = new Vector3(vector5.x, rb.linearVelocity.y, vector5.z);
		}
		float num13 = maxRBVelocity;
		if (rb.linearVelocity.y > num13)
		{
			rb.linearVelocity = new Vector3(rb.linearVelocity.x, num13, rb.linearVelocity.z);
		}
		bool flag = groundSlopeValid && Mathf.Abs(groundSlopePitchAngle) > 10f;
		if (rb.linearVelocity.y < 0f - num13 && !flag)
		{
			rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f - num13, rb.linearVelocity.z);
		}
		if (rb.angularVelocity.magnitude > maxRBAngularVelocity)
		{
			rb.angularVelocity = rb.angularVelocity.normalized * maxRBAngularVelocity;
		}
		if (isVehicleAirborne)
		{
			return;
		}
		if (!groundSlopeValid || !(groundSlopePitchAngle < -10f))
		{
			float magnitude2 = horizontalVelocity.magnitude;
			float t2 = Mathf.InverseLerp(downwardVelocityMinSpeed, downwardVelocityMaxSpeed, magnitude2);
			float num14 = Mathf.Lerp(maxDownwardVelocity, minDownwardVelocity, t2);
			if (rb.linearVelocity.y < 0f - num14)
			{
				rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f - num14, rb.linearVelocity.z);
			}
		}
		if (wallAheadScale < 0.5f && rb.linearVelocity.y > 1f && (!groundSlopeValid || !(groundSlopePitchAngle > 10f)))
		{
			float y = Mathf.Lerp(rb.linearVelocity.y, Mathf.Min(rb.linearVelocity.y, 1f), 1f - wallAheadScale);
			rb.linearVelocity = new Vector3(rb.linearVelocity.x, y, rb.linearVelocity.z);
		}
	}

	private void UpdateSteering()
	{
		if (!steeringTransform)
		{
			return;
		}
		PlayerAvatar driver = Driver;
		bool flag = AIControlActive || ((bool)driver && DriverFullyMounted);
		if ((currentState == State.Active) & flag)
		{
			Vector3 controlCameraForward = ControlCameraForward;
			controlCameraForward.y = 0f;
			controlCameraForward.Normalize();
			Vector3 forward = base.transform.forward;
			forward.y = 0f;
			forward.Normalize();
			float controlInputX = ControlInputX;
			if (Mathf.Abs(controlInputX) > 0.1f)
			{
				Vector3 to = Quaternion.AngleAxis(controlInputX * manualTurnExtraAngle, Vector3.up) * controlCameraForward;
				targetSteeringAngle = Vector3.SignedAngle(forward, to, Vector3.up);
			}
			else
			{
				targetSteeringAngle = Vector3.SignedAngle(forward, controlCameraForward, Vector3.up);
			}
			targetSteeringAngle = Mathf.Clamp(targetSteeringAngle, 0f - maxSteeringAngle, maxSteeringAngle);
		}
		else
		{
			targetSteeringAngle = 0f;
		}
		float num = ((driftBoostActiveTimer > 0f) ? 6f : 1f);
		currentSteeringAngle = Mathf.Lerp(currentSteeringAngle, targetSteeringAngle, 1f - Mathf.Exp(-8f * num * Time.deltaTime));
		Quaternion targetRotation = Quaternion.Euler(0f, currentSteeringAngle, 0f);
		Quaternion quaternion = SemiFunc.SpringQuaternionGet(steeringSpring, targetRotation);
		steeringTransform.localRotation = steeringOriginalRotation * quaternion;
	}

	public void GrabSeat(int _seatIndex)
	{
		if (_seatIndex < 0 || _seatIndex >= seats.Length || _seatIndex >= grabArea.grabAreas.Count || currentState == State.Tumbled || AIControlActive || (destructionStates != null && destructionStates.Length != 0 && currentDestructionStateIndex == destructionStates.Length - 1))
		{
			return;
		}
		VehicleSeat vehicleSeat = seats[_seatIndex];
		if (vehicleSeat.grabbedTimer <= 0f)
		{
			List<PhysGrabber> listOfGrabbers = grabArea.grabAreas[_seatIndex].listOfGrabbers;
			if (listOfGrabbers.Count == 0)
			{
				return;
			}
			PlayerAvatar playerAvatar = listOfGrabbers[listOfGrabbers.Count - 1].playerAvatar;
			if (SemiFunc.IsMultiplayer())
			{
				if (SemiFunc.IsMasterClientOrSingleplayer())
				{
					photonView.RPC("SetSeatGrabberRPC", RpcTarget.All, _seatIndex, playerAvatar.photonView.ViewID);
				}
				else
				{
					photonView.RPC("RequestSeatRPC", RpcTarget.MasterClient, _seatIndex, playerAvatar.photonView.ViewID);
				}
			}
			else
			{
				SetSeatGrabber(_seatIndex, playerAvatar);
			}
		}
		vehicleSeat.grabbedTimer = 0.5f;
	}

	public void GrabSeat0()
	{
		GrabSeat(0);
	}

	public void GrabSeat1()
	{
		GrabSeat(1);
	}

	public void GrabSeat2()
	{
		GrabSeat(2);
	}

	public void GrabSeat3()
	{
		GrabSeat(3);
	}

	public void ForceSeatPlayer(int _seatIndex, PlayerAvatar _player)
	{
		if (_seatIndex >= 0 && _seatIndex < seats.Length && !(seats[_seatIndex].seatedPlayer == _player))
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SetSeatGrabberRPC", RpcTarget.All, _seatIndex, _player.photonView.ViewID);
			}
			else
			{
				SetSeatGrabber(_seatIndex, _player);
			}
		}
	}

	public void TumbleVehicle(float _time)
	{
		if (currentState == State.Tumbled || isFullyDestroyed || AITumbleImmune)
		{
			return;
		}
		tumbleTimer = _time;
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("TumbleVehicleRPC", RpcTarget.All, _time);
			}
			else
			{
				TumbleVehicleRPC(_time);
			}
		}
	}

	private void PlayHonk(int _seatIndex)
	{
		PlayHonkInternal(GetHonkPitchForSeat(_seatIndex), _seatIndex);
	}

	internal void AIHonk()
	{
		float num = UnityEngine.Random.Range(aiHonkPitchMin, aiHonkPitchMax);
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("AIHonkRPC", RpcTarget.All, num);
		}
		else
		{
			PlayHonkInternal(num, -1);
		}
	}

	[PunRPC]
	private void AIHonkRPC(float _pitch, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			PlayHonkInternal(_pitch, -1);
		}
	}

	private void PlayHonkInternal(float _pitch, int _seatIndex)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			EnemyDirector.instance.SetInvestigate(base.transform.position, 35f);
		}
		honkSound.Pitch = _pitch;
		activeHonkSource = honkSound.Play(base.transform, soundEffectVolume);
		activeHonkSeatIndex = _seatIndex;
		activeHonkPitch = _pitch;
	}

	private float GetHonkPitchForSeat(int _seatIndex)
	{
		if (_seatIndex < 0 || _seatIndex >= seats.Length)
		{
			return 1f;
		}
		PlayerAvatar seatedPlayer = seats[_seatIndex].seatedPlayer;
		if (!seatedPlayer || !seatedPlayer.localCamera)
		{
			return 1f;
		}
		Vector3 forward = seatedPlayer.localCamera.GetOverrideTransform().forward;
		if (forward.y >= 0f)
		{
			return Mathf.Lerp(1.1f, 2.2f, forward.y);
		}
		return Mathf.Lerp(0.7f, 1.1f, forward.y + 1f);
	}

	private void UpdateHonkPitch()
	{
		if ((bool)activeHonkSource)
		{
			if (!activeHonkSource.isPlaying)
			{
				activeHonkSource = null;
			}
			else if (activeHonkSeatIndex >= 0 && activeHonkSeatIndex < seats.Length && (bool)seats[activeHonkSeatIndex].seatedPlayer)
			{
				float honkPitchForSeat = GetHonkPitchForSeat(activeHonkSeatIndex);
				float t = 1f - Mathf.Exp(-12f * Time.deltaTime);
				activeHonkPitch = Mathf.Lerp(activeHonkPitch, honkPitchForSeat, t);
				activeHonkSource.pitch = activeHonkPitch;
			}
		}
	}

	[PunRPC]
	public void SetSeatGrabberRPC(int _seatIndex, int _playerAvatarPhotonID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonID(_playerAvatarPhotonID);
			if ((bool)playerAvatar)
			{
				SetSeatGrabber(_seatIndex, playerAvatar);
			}
		}
	}

	[PunRPC]
	private void SetStateRPC(int _newStateInt, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			if (_newStateInt == 1 && currentState != State.Active)
			{
				engineStartSound.Play(base.transform, soundEffectVolume);
			}
			else if (_newStateInt != 1 && currentState == State.Active)
			{
				engineStopSound.Play(base.transform, soundEffectVolume);
			}
			stateStart = true;
			currentState = (State)_newStateInt;
		}
	}

	[PunRPC]
	private void AirborneWindRPC(bool _active, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			airborneWindActive = _active;
		}
	}

	[PunRPC]
	private void TumbleVehicleRPC(float _time, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && !AITumbleImmune)
		{
			if (currentState != State.Tumbled)
			{
				RiderCameraShake(1.5f, 3f, 0.1f);
			}
			tumbleTimer = _time;
			stateStart = true;
			currentState = State.Tumbled;
		}
	}

	[PunRPC]
	private void RequestSeatRPC(int _seatIndex, int _playerAvatarPhotonID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && _seatIndex >= 0 && _seatIndex < seats.Length && !(seats[_seatIndex].grabbedTimer > 0f) && currentState != State.Tumbled && !AIControlActive)
		{
			PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonID(_playerAvatarPhotonID);
			if ((bool)playerAvatar && SemiFunc.OwnerOnlyRPC(_info, playerAvatar.photonView))
			{
				photonView.RPC("SetSeatGrabberRPC", RpcTarget.All, _seatIndex, _playerAvatarPhotonID);
				seats[_seatIndex].grabbedTimer = 0.5f;
			}
		}
	}

	[PunRPC]
	private void FinishSeatMountRPC(int seatIndex, int playerPhotonID, PhotonMessageInfo info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(info) && seatIndex >= 0 && seatIndex < seats.Length)
		{
			VehicleSeat vehicleSeat = seats[seatIndex];
			if ((bool)vehicleSeat.seatedPlayer && vehicleSeat.seatedPlayer.photonView.ViewID == playerPhotonID)
			{
				vehicleSeat.reachedFirstMount = true;
				vehicleSeat.mountFinishTimer = 0f;
			}
		}
	}

	[PunRPC]
	private void ClearSeatRPC(int _seatIndex, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info) || _seatIndex < 0 || _seatIndex >= seats.Length || (bool)ArenaRace.instance)
		{
			return;
		}
		VehicleSeat vehicleSeat = seats[_seatIndex];
		if ((bool)vehicleSeat.seatedPlayer)
		{
			vehicleSeat.seatedPlayer.playerAvatarVisuals.MountSeatVisualClear();
		}
		vehicleSeat.seatedPlayer = null;
		vehicleSeat.mountFinishTimer = 0f;
		vehicleSeat.mountSettleTimer = 0f;
		vehicleSeat.reachedFirstMount = false;
		vehicleSeat.grabbedTimer = 0f;
		if (_seatIndex == 0)
		{
			GamepadInputReset();
			speedOverTime = 0f;
			hyperSpeedOverTime = 0f;
			previousVelocityMagnitude = 0f;
			driftTimer = 0f;
			driftIntensity = 0f;
			frontUngroundedTimer = 0f;
			backUngroundedTimer = 0f;
			isFrontColliding = false;
			isBackColliding = false;
			if (isDrifting)
			{
				SetDriftingLocal(_drifting: false);
			}
			driftPausedByAirborne = false;
			driftBoostGraceTimer = 0f;
			driftExitDelayTimer = 0f;
			driftExitPendingBoostLevel = 0;
			driftBoostLevel = 0;
			driftBoostProgress = 0f;
		}
	}

	[PunRPC]
	private void SetDriftingRPC(bool _drifting, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			SetDriftingLocal(_drifting);
		}
	}

	private void SetDriftingLocal(bool _drifting)
	{
		if (isDrifting == _drifting)
		{
			return;
		}
		isDrifting = _drifting;
		if (isDrifting)
		{
			if (!SemiFunc.IsMasterClientOrSingleplayer())
			{
				driftLowSpeedEaseProgress = 1f;
			}
			driftBoostActiveTimer = 0f;
			if ((bool)driftParticles)
			{
				driftParticles.Play(withChildren: true);
			}
			if ((bool)driftBoostLevel0ReachedParticles)
			{
				driftBoostLevel0ReachedParticles.Play(withChildren: true);
			}
			driftStartSound.Play(base.transform, soundEffectVolume);
			driftLightFadingIn = true;
			if ((bool)driftLight)
			{
				driftLight.enabled = true;
			}
			if (this.driftLightSettings != null && this.driftLightSettings.Length != 0)
			{
				DriftLightSettings driftLightSettings = this.driftLightSettings[0];
				driftLightCurrentColor = driftLightSettings.color;
				driftLightCurrentIntensity = driftLightSettings.intensity;
				driftLightCurrentFlickerAmount = driftLightSettings.flickerAmount;
				driftLightCurrentFlickerSpeed = driftLightSettings.flickerSpeed;
				driftLightCurrentPulseIntensity = driftLightSettings.pulseIntensity;
				driftLightCurrentPulseSpeed = driftLightSettings.pulseSpeed;
			}
			if (this.driftLevelSettings != null && this.driftLevelSettings.Length != 0)
			{
				DriftLevelSettings driftLevelSettings = this.driftLevelSettings[0];
				driftCurrentRollAngle = driftLevelSettings.rollAngle;
				driftCurrentYawOffset = driftLevelSettings.yawOffset;
				driftCurrentMeshHorizontalOffset = driftLevelSettings.meshHorizontalOffset;
				driftCurrentMeshYRotationOffset = driftLevelSettings.meshYRotationOffset;
				driftCurrentMeshDownOffset = driftLevelSettings.meshDownOffset;
				driftCurrentMeshForwardOffset = driftLevelSettings.meshForwardOffset;
				driftMeshHorizontalVelocity = 0f;
				driftMeshYRotationVelocity = 0f;
				driftMeshDownVelocity = 0f;
				driftMeshForwardVelocity = 0f;
			}
			driftExitSnapTimer = 0f;
			driftDurationTimer = 0f;
			driftOriginalAngularDrag = rb.angularDamping;
			if (driftBoostGraceTimer > 0f)
			{
				driftExitDelayTimer = 0f;
				driftExitPendingBoostLevel = 0;
				driftBoostGraceTimer = 0f;
			}
			else
			{
				driftBoostLevel = 0;
				driftBoostProgress = 0f;
			}
			if (driftPausedByAirborne)
			{
				driftBoostLevel = driftPausedBoostLevel;
				driftBoostProgress = driftPausedBoostProgress;
				driftPausedByAirborne = false;
				if (driftBoostLevel >= 3 && (bool)driftParticlesLevel3)
				{
					driftParticlesLevel3.Play(withChildren: true);
				}
				else if (driftBoostLevel >= 2 && (bool)driftParticlesLevel2)
				{
					driftParticlesLevel2.Play(withChildren: true);
				}
				else if (driftBoostLevel >= 1 && (bool)driftParticlesLevel1)
				{
					driftParticlesLevel1.Play(withChildren: true);
				}
			}
			driftStartSpeed = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).magnitude;
			driftSpeedSampleSum = 0f;
			driftSpeedSampleCount = 0;
			return;
		}
		if ((bool)driftParticles)
		{
			driftParticles.Stop(withChildren: true);
		}
		if ((bool)driftParticlesLevel1)
		{
			driftParticlesLevel1.Stop(withChildren: true);
		}
		if ((bool)driftParticlesLevel2)
		{
			driftParticlesLevel2.Stop(withChildren: true);
		}
		if ((bool)driftParticlesLevel3)
		{
			driftParticlesLevel3.Stop(withChildren: true);
		}
		driftLightFadingIn = false;
		smoothDragCurrent = driftDragDefault;
		smoothDragTarget = driftDragDefault;
		smoothDragVelocity = 0f;
		smoothAngularDragCurrent = ((driftOriginalAngularDrag > 0f) ? driftOriginalAngularDrag : rb.angularDamping);
		smoothAngularDragTarget = smoothAngularDragCurrent;
		smoothAngularDragVelocity = 0f;
		if (!driftPausedByAirborne)
		{
			driftEndSound.Play(base.transform, soundEffectVolume);
			driftCooldownTimer = 0.2f;
			if (Mathf.Abs(Vector3.SignedAngle(base.transform.up, VehicleUp, base.transform.forward)) > 25f && driftDurationTimer > 0.2f)
			{
				driftExitSnapTimer = 1f;
			}
		}
		float num = ((driftSpeedSampleCount > 0) ? (driftSpeedSampleSum / (float)driftSpeedSampleCount) : 0f);
		driftExitPendingSpeedRestore = num < driftMaxSpeed * 0.5f;
		driftExitPendingRestoreSpeed = driftStartSpeed;
		driftExitPendingBoostLevel = driftBoostLevel;
		driftExitDelayTimer = 0.2f;
		driftBoostGraceTimer = 0.5f;
		driftBoostLevel = 0;
		driftBoostProgress = 0f;
	}

	private void ApplyDriftBoost()
	{
		if (driftBoostLevel > 0)
		{
			float num = 0f;
			float num2 = 0f;
			switch (driftBoostLevel)
			{
			case 1:
				num = driftBoostLevel1ForwardBoost;
				_ = driftBoostLevel1Duration;
				num2 = driftBoostLevel1SpeedBoostMultiplier;
				break;
			case 2:
				num = driftBoostLevel2ForwardBoost;
				_ = driftBoostLevel2Duration;
				num2 = driftBoostLevel2SpeedBoostMultiplier;
				break;
			case 3:
				num = driftBoostLevel3ForwardBoost;
				_ = driftBoostLevel3Duration;
				num2 = driftBoostLevel3SpeedBoostMultiplier;
				break;
			}
			driftBoostActiveForce += num;
			driftBoostActiveTimer = Mathf.Max(driftBoostActiveTimer, driftBoostConstantDuration + driftBoostFadeDuration);
			smoothDragCurrent = driftDragDefault;
			smoothDragTarget = driftDragDefault;
			smoothDragVelocity = 0f;
			smoothAngularDragCurrent = ((driftOriginalAngularDrag > 0f) ? driftOriginalAngularDrag : rb.angularDamping);
			smoothAngularDragTarget = smoothAngularDragCurrent;
			smoothAngularDragVelocity = 0f;
			driftBoostActiveMultiplier = num2;
			driftBoostActivatedLevel = driftBoostLevel;
		}
	}

	private void DriftBoostEffects(int _level)
	{
		if (_level >= 1 && _level <= 3)
		{
			float num = Mathf.Lerp(0.75f, 2f, (float)(_level - 1) * 0.5f);
			RiderCameraShake(num, num * 2f, 0.1f);
		}
		switch (_level)
		{
		case 1:
			driftBoostLevel1Sound.Play(base.transform, soundEffectVolume);
			if ((bool)driftBoostLevel1Particles)
			{
				driftBoostLevel1Particles.Play(withChildren: true);
			}
			break;
		case 2:
			driftBoostLevel2Sound.Play(base.transform, soundEffectVolume);
			if ((bool)driftBoostLevel2Particles)
			{
				driftBoostLevel2Particles.Play(withChildren: true);
			}
			break;
		case 3:
			driftBoostLevel3Sound.Play(base.transform, soundEffectVolume);
			if ((bool)driftBoostLevel3Particles)
			{
				driftBoostLevel3Particles.Play(withChildren: true);
			}
			break;
		}
		if ((bool)boostLight)
		{
			boostLightTimer = boostLightDuration;
			boostLightActiveLevel = _level;
			int num2 = Mathf.Clamp(_level, 0, driftLightSettings.Length - 1);
			boostLightTargetColor = driftLightSettings[num2].color;
			switch (_level)
			{
			case 1:
				boostLightBaseIntensity = boostLightIntensityLevel1;
				break;
			case 2:
				boostLightBaseIntensity = boostLightIntensityLevel2;
				break;
			case 3:
				boostLightBaseIntensity = boostLightIntensityLevel3;
				break;
			default:
				boostLightBaseIntensity = boostLightIntensityLevel1;
				break;
			}
			boostLight.color = boostLightTargetColor;
			boostLight.enabled = true;
		}
	}

	[PunRPC]
	private void DriftBoostEffectsRPC(int _level, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			DriftBoostEffects(_level);
		}
	}

	private void UpdateDriftSpeedSampling()
	{
		if (isDrifting)
		{
			driftSpeedSampleSum += new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).magnitude;
			driftSpeedSampleCount++;
		}
	}

	private void UpdateDriftExitDelay()
	{
		if (driftExitDelayTimer <= 0f || isVehicleAirborne || isDrifting || (HasDriverControl && Mathf.Abs(ControlInputX) > 0.1f))
		{
			return;
		}
		driftExitDelayTimer -= Time.fixedDeltaTime;
		if (driftExitDelayTimer > 0f)
		{
			return;
		}
		if (driftExitPendingBoostLevel > 0)
		{
			driftBoostActiveDirection = base.transform.forward;
			driftBoostLevel = driftExitPendingBoostLevel;
			ApplyDriftBoost();
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("DriftBoostEffectsRPC", RpcTarget.All, driftExitPendingBoostLevel);
			}
			else
			{
				DriftBoostEffects(driftExitPendingBoostLevel);
			}
			driftBoostLevel = 0;
			driftBoostProgress = 0f;
			driftBoostGraceTimer = 0f;
		}
		if (driftExitPendingSpeedRestore)
		{
			Vector3 forward = base.transform.forward;
			forward.y = 0f;
			forward.Normalize();
			Vector3 vector = forward * driftExitPendingRestoreSpeed;
			rb.linearVelocity = new Vector3(vector.x, rb.linearVelocity.y, vector.z);
		}
		if (driftExitBoost > 0f)
		{
			Vector3 force = base.transform.forward * driftExitBoost;
			Vector3 force2 = FilterUpwardForce(force);
			VehicleAddForce(force2, ForceMode.VelocityChange);
		}
		driftExitPendingBoostLevel = 0;
		driftExitPendingSpeedRestore = false;
	}

	private void UpdateDriftBoostProgress(float _dragBlend)
	{
		if (!isDrifting)
		{
			if (driftBoostGraceTimer > 0f)
			{
				if (!isVehicleAirborne)
				{
					driftBoostGraceTimer -= Time.fixedDeltaTime;
				}
				if (driftBoostGraceTimer <= 0f)
				{
					driftBoostProgress = 0f;
					driftBoostLevel = 0;
				}
			}
			else
			{
				driftBoostProgress = 0f;
				driftBoostLevel = 0;
			}
			return;
		}
		driftBoostGraceTimer = 0f;
		if ((fakeVelocities ? fakeVelocities.velocity.magnitude : 0f) < 2f)
		{
			return;
		}
		float num = Mathf.Lerp(driftBoostTimeAtLowSpeed, driftBoostTimeAtFullSpeed, _dragBlend);
		if (num <= 0f)
		{
			num = 1f;
		}
		driftBoostProgress += Time.fixedDeltaTime / num;
		driftBoostProgress = Mathf.Clamp01(driftBoostProgress);
		int num2 = driftBoostLevel;
		if (driftBoostProgress >= driftBoostLevel3Threshold)
		{
			driftBoostLevel = 3;
		}
		else if (driftBoostProgress >= driftBoostLevel2Threshold)
		{
			driftBoostLevel = 2;
		}
		else if (driftBoostProgress >= driftBoostLevel1Threshold)
		{
			driftBoostLevel = 1;
		}
		else
		{
			driftBoostLevel = 0;
		}
		if (driftBoostLevel > num2)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("DriftBoostLevelRPC", RpcTarget.All, driftBoostLevel);
			}
			else
			{
				OnDriftBoostLevelReached(driftBoostLevel);
			}
		}
	}

	[PunRPC]
	private void DriftBoostLevelRPC(int _level, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			driftBoostLevel = _level;
			OnDriftBoostLevelReached(_level);
		}
	}

	private void OnDriftBoostLevelReached(int _level)
	{
		switch (_level)
		{
		case 1:
			driftBoostLevel1ReachedSound.Play(base.transform, soundEffectVolume);
			if ((bool)driftBoostLevel1ReachedParticles)
			{
				driftBoostLevel1ReachedParticles.Play(withChildren: true);
			}
			if ((bool)driftParticlesLevel1)
			{
				driftParticlesLevel1.Play(withChildren: true);
			}
			break;
		case 2:
			driftBoostLevel2ReachedSound.Play(base.transform, soundEffectVolume);
			if ((bool)driftBoostLevel2ReachedParticles)
			{
				driftBoostLevel2ReachedParticles.Play(withChildren: true);
			}
			if ((bool)driftParticlesLevel1)
			{
				driftParticlesLevel1.Stop(withChildren: true);
			}
			if ((bool)driftParticlesLevel2)
			{
				driftParticlesLevel2.Play(withChildren: true);
			}
			break;
		case 3:
			driftBoostLevel3ReachedSound.Play(base.transform, soundEffectVolume);
			if ((bool)driftBoostLevel3ReachedParticles)
			{
				driftBoostLevel3ReachedParticles.Play(withChildren: true);
			}
			if ((bool)driftParticlesLevel2)
			{
				driftParticlesLevel2.Stop(withChildren: true);
			}
			if ((bool)driftParticlesLevel3)
			{
				driftParticlesLevel3.Play(withChildren: true);
			}
			break;
		}
	}

	private void UpdateDriftBoostActive()
	{
		if (driftBoostActiveTimer <= 0f)
		{
			driftBoostActiveForce = 0f;
			return;
		}
		driftBoostActiveTimer -= Time.fixedDeltaTime;
		float num = 1f;
		float num2 = driftBoostActiveTimer;
		if (num2 <= driftBoostFadeDuration)
		{
			num = num2 / driftBoostFadeDuration;
		}
		if (driftBoostActiveForce > 0f)
		{
			Vector3 force = ((torqueOverrideTimer > 0f) ? driftBoostActiveDirection : base.transform.forward) * driftBoostActiveForce * num;
			Vector3 force2 = FilterUpwardForce(force);
			VehicleAddForce(force2, ForceMode.Acceleration);
		}
		float num3 = driftBoostActiveMultiplier * Time.fixedDeltaTime;
		float num4 = (isDrifting ? 0.5f : 1f);
		hyperSpeedOverTime += driftBoostHyperSpeedRate * catchUpMultiplier * num3 * num4 * forceMultiplier;
		speedOverTime += driftBoostSpeedOverTimeRate * catchUpMultiplier * num3 * num4 * forceMultiplier;
		hyperSpeedOverTime = Mathf.Min(hyperSpeedOverTime, hyperMaxSpeed);
		speedOverTime = Mathf.Min(speedOverTime, maxForwardSpeed);
	}

	private void UpdateSmoothDrag()
	{
		_ = smoothDragCurrent;
		if (!isDrifting)
		{
			smoothDragTarget = driftDragDefault;
			smoothAngularDragTarget = ((driftOriginalAngularDrag > 0f) ? driftOriginalAngularDrag : rb.angularDamping);
		}
		smoothDragCurrent = Mathf.SmoothDamp(smoothDragCurrent, smoothDragTarget, ref smoothDragVelocity, driftDragSmoothTime);
		smoothAngularDragCurrent = Mathf.SmoothDamp(smoothAngularDragCurrent, smoothAngularDragTarget, ref smoothAngularDragVelocity, driftDragSmoothTime);
		if (!isDrifting)
		{
			physGrabObject.OverrideDrag(smoothDragCurrent, 0.05f);
			physGrabObject.OverrideAngularDrag(smoothAngularDragCurrent, 0.05f);
		}
	}

	[PunRPC]
	private void ImpactEffectRPC(int _impactTypeInt, Vector3 _position, Vector3 _velocityDirection, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		switch ((ImpactType)_impactTypeInt)
		{
		case ImpactType.Small:
		{
			Color gray = Color.cyan;
			break;
		}
		case ImpactType.Medium:
		{
			Color gray = Color.blue;
			break;
		}
		case ImpactType.Big:
		{
			Color gray = new Color(0.5f, 0f, 1f);
			break;
		}
		default:
		{
			Color gray = Color.gray;
			break;
		}
		}
		if ((bool)impactTransform)
		{
			impactTransform.position = _position;
			if (_velocityDirection.sqrMagnitude > 0.01f)
			{
				impactTransform.rotation = Quaternion.LookRotation(_velocityDirection);
			}
		}
		ImpactEffect((ImpactType)_impactTypeInt);
	}

	[PunRPC]
	private void HonkRPC(int _seatIndex, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (_seatIndex >= 0 && _seatIndex < seats.Length)
		{
			PlayerAvatar seatedPlayer = seats[_seatIndex].seatedPlayer;
			if ((bool)seatedPlayer && SemiFunc.OwnerOnlyRPC(_info, seatedPlayer.photonView))
			{
				PlayHonk(_seatIndex);
			}
		}
	}

	private void SetSeatGrabber(int _seatIndex, PlayerAvatar _playerAvatar)
	{
		if (_seatIndex < 0 || _seatIndex >= seats.Length || AIControlActive)
		{
			return;
		}
		if (_seatIndex == 0)
		{
			GamepadInputReset();
		}
		VehicleSeat obj = seats[_seatIndex];
		obj.seatedPlayer = _playerAvatar;
		obj.reachedFirstMount = false;
		if ((bool)_playerAvatar)
		{
			if ((SemiFunc.IsMasterClientOrSingleplayer() || _playerAvatar.isLocal) && (bool)_playerAvatar.tumble)
			{
				_playerAvatar.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
			}
			if (_playerAvatar.isLocal)
			{
				PlayerController.instance.tumbleInputDisableTimer = 1f;
			}
			if ((bool)_playerAvatar.tumble)
			{
				_playerAvatar.tumble.physGrabObject.impactDetector.ImpactDisable(0.5f);
			}
		}
		if ((bool)physGrabObject && (bool)physGrabObject.impactDetector)
		{
			physGrabObject.impactDetector.ImpactDisable(0.5f);
		}
		obj.takeASeatTimer = 1f;
		obj.mountFinishTimer = 6f;
		obj.mountSettleTimer = 0f;
		if (_seatIndex == 0 && steeringSpring != null)
		{
			currentSteeringAngle = 0f;
			targetSteeringAngle = 0f;
			steeringSpring.setup = false;
			steeringSpring.springVelocity = Vector3.zero;
		}
	}

	private void ClearSeat(int _seatIndex)
	{
		if (_seatIndex >= 0 && _seatIndex < seats.Length && !ArenaRace.instance)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ClearSeatRPC", RpcTarget.All, _seatIndex);
			}
			else
			{
				ClearSeatRPC(_seatIndex);
			}
		}
	}

	private void SetState(State _newState)
	{
		if (_newState != currentState && SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SetStateRPC", RpcTarget.All, (int)_newState);
			}
			else
			{
				SetStateRPC((int)_newState);
			}
		}
	}

	private void InitializeDestructionStates()
	{
		if (destructionStates != null && destructionStates.Length != 0)
		{
			int destructionStateFromBattery = GetDestructionStateFromBattery();
			if (destructionStateFromBattery >= 0)
			{
				SetDestructionStateLocal(destructionStateFromBattery);
			}
		}
	}

	private int GetDestructionStateFromBattery()
	{
		if (destructionStates == null || destructionStates.Length == 0)
		{
			return -1;
		}
		if (!itemBattery)
		{
			return 0;
		}
		float batteryLife = itemBattery.batteryLife;
		if (batteryLife <= 0f)
		{
			return destructionStates.Length - 1;
		}
		if (batteryLife >= 100f)
		{
			return 0;
		}
		float num = 100f / (float)(destructionStates.Length - 1);
		return Mathf.Clamp(Mathf.FloorToInt((100f - batteryLife) / num), 0, destructionStates.Length - 2);
	}

	private void UpdateDestructionState()
	{
		if (destructionStates == null || destructionStates.Length == 0 || !itemBattery)
		{
			return;
		}
		int num = destructionStates.Length - 1;
		bool flag = currentDestructionStateIndex == num;
		if (itemBattery.batteryLife > 0f && itemBattery.batteryLife <= 20f && !flag)
		{
			OverrideDamageSmoke(0.2f);
		}
		if (fireWarningTimer > 0f)
		{
			if (!(itemBattery.batteryLife > 0f))
			{
				OverrideDamageFire(0.2f);
				fireWarningTimer -= Time.deltaTime;
				if (fireWarningTimer <= 0f)
				{
					ChangeDestructionState(num);
				}
				return;
			}
			fireWarningTimer = 0f;
		}
		if (!canTriggerExplosion && itemBattery.batteryLife >= 20f)
		{
			canTriggerExplosion = true;
		}
		if (itemBattery.batteryLife <= 0f && !flag && fireWarningTimer <= 0f && vehicleExistenceTimer >= 3f && canTriggerExplosion)
		{
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				float num2 = UnityEngine.Random.Range(4f, 8f);
				if (SemiFunc.IsMultiplayer())
				{
					photonView.RPC("StartFireWarningRPC", RpcTarget.All, num2);
				}
				else
				{
					StartFireWarningRPC(num2);
				}
			}
			prevBatteryLife = itemBattery.batteryLife;
		}
		else if (itemBattery.batteryLife != prevBatteryLife)
		{
			int destructionStateFromBattery = GetDestructionStateFromBattery();
			if (destructionStateFromBattery != currentDestructionStateIndex)
			{
				ChangeDestructionState(destructionStateFromBattery);
			}
			prevBatteryLife = itemBattery.batteryLife;
		}
	}

	[PunRPC]
	private void StartFireWarningRPC(float _delay, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			fireWarningTimer = _delay;
		}
	}

	private void SetDestructionStateLocal(int _stateIndex)
	{
		if (destructionStates == null || destructionStates.Length == 0 || _stateIndex < 0 || _stateIndex >= destructionStates.Length)
		{
			return;
		}
		for (int i = 0; i < destructionStates.Length; i++)
		{
			DestructionState destructionState = destructionStates[i];
			if (destructionState.meshesToActivate == null)
			{
				continue;
			}
			bool active = i == _stateIndex;
			for (int j = 0; j < destructionState.meshesToActivate.Length; j++)
			{
				if (destructionState.meshesToActivate[j] != null)
				{
					destructionState.meshesToActivate[j].SetActive(active);
				}
			}
		}
		if (_stateIndex == destructionStates.Length - 1)
		{
			if ((bool)grabMesh)
			{
				grabMesh.gameObject.SetActive(value: false);
			}
			isFullyDestroyed = true;
			canTriggerExplosion = false;
			if ((bool)frontLight)
			{
				frontLight.enabled = false;
			}
			if ((bool)backLight)
			{
				backLight.enabled = false;
			}
			if ((bool)driftLight)
			{
				driftLight.enabled = false;
			}
			Material material = EnsureFrontLightMaterial();
			if ((bool)material)
			{
				material.SetColor(emissionColorID, Color.black);
			}
			Material material2 = EnsureBackLightMaterial();
			if ((bool)material2)
			{
				material2.SetColor(emissionColorID, Color.black);
			}
			if ((bool)valuableBox)
			{
				valuableBox.gameObject.SetActive(value: false);
			}
		}
		else
		{
			if ((bool)grabMesh)
			{
				grabMesh.gameObject.SetActive(value: true);
			}
			isFullyDestroyed = false;
			if ((bool)frontLight)
			{
				frontLight.enabled = true;
			}
			if ((bool)backLight)
			{
				backLight.enabled = true;
			}
			if ((bool)driftLight)
			{
				driftLight.enabled = hasDrifting && (driftLightFadingIn || driftLightLerp > 0f);
			}
		}
		currentDestructionStateIndex = _stateIndex;
	}

	private void ChangeDestructionState(int _stateIndex)
	{
		if (destructionStates != null && destructionStates.Length != 0 && _stateIndex >= 0 && _stateIndex < destructionStates.Length && _stateIndex != currentDestructionStateIndex && SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ChangeDestructionStateRPC", RpcTarget.All, _stateIndex);
			}
			else
			{
				ChangeDestructionStateRPC(_stateIndex);
			}
		}
	}

	[PunRPC]
	private void ChangeDestructionStateRPC(int _stateIndex, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info) || destructionStates == null || destructionStates.Length == 0 || _stateIndex < 0 || _stateIndex >= destructionStates.Length)
		{
			return;
		}
		if (currentDestructionStateIndex >= 0 && currentDestructionStateIndex < destructionStates.Length)
		{
			DestructionState destructionState = destructionStates[currentDestructionStateIndex];
			if (destructionState.meshesToActivate != null)
			{
				for (int i = 0; i < destructionState.meshesToActivate.Length; i++)
				{
					if (destructionState.meshesToActivate[i] != null)
					{
						destructionState.meshesToActivate[i].SetActive(value: false);
					}
				}
			}
		}
		DestructionState destructionState2 = destructionStates[_stateIndex];
		if (destructionState2.meshesToActivate != null)
		{
			for (int j = 0; j < destructionState2.meshesToActivate.Length; j++)
			{
				if (destructionState2.meshesToActivate[j] != null)
				{
					destructionState2.meshesToActivate[j].SetActive(value: true);
				}
			}
		}
		bool flag = vehicleExistenceTimer < 3f;
		bool flag2 = currentDestructionStateIndex >= 0 && _stateIndex < currentDestructionStateIndex;
		bool flag3 = currentDestructionStateIndex >= 0 && _stateIndex > currentDestructionStateIndex;
		if (!flag)
		{
			if (flag2)
			{
				if ((bool)vehicleFixParticles)
				{
					vehicleFixParticles.Play(withChildren: true);
				}
				vehicleFixSound.Play(base.transform, soundEffectVolume);
			}
			else if (flag3)
			{
				if ((bool)stateChangeParticles)
				{
					stateChangeParticles.Play(withChildren: true);
				}
				vehicleBreakSound.Play(base.transform, soundEffectVolume);
				GameDirector.instance.CameraShake.ShakeDistance(2.4f, 3f, 8f, base.transform.position, 0.3f);
				GameDirector.instance.CameraImpact.ShakeDistance(4f, 3f, 8f, base.transform.position, 0.3f);
			}
		}
		if (_stateIndex == destructionStates.Length - 1)
		{
			if ((bool)grabMesh)
			{
				grabMesh.gameObject.SetActive(value: false);
			}
			isFullyDestroyed = true;
			if ((bool)frontLight)
			{
				frontLight.enabled = false;
			}
			if ((bool)backLight)
			{
				backLight.enabled = false;
			}
			if ((bool)driftLight)
			{
				driftLight.enabled = false;
			}
			Material material = EnsureFrontLightMaterial();
			if ((bool)material)
			{
				material.SetColor(emissionColorID, Color.black);
			}
			Material material2 = EnsureBackLightMaterial();
			if ((bool)material2)
			{
				material2.SetColor(emissionColorID, Color.black);
			}
			if (flag3 && !flag)
			{
				if ((bool)destroyParticles)
				{
					destroyParticles.Play(withChildren: true);
				}
				if ((bool)explosionScript && (bool)explosionPosTransform)
				{
					explosionScript.Spawn(explosionPosTransform.position, 1.5f, 100, 200, 45f);
				}
				if ((bool)valuableBox && valuableBox.gameObject.activeSelf)
				{
					valuableBoxExplosionPending = true;
					valuableBoxExplosionTimerMax = UnityEngine.Random.Range(1f, 3f);
					valuableBoxExplosionTimer = valuableBoxExplosionTimerMax;
				}
			}
			else if ((bool)valuableBox)
			{
				valuableBox.gameObject.SetActive(value: false);
			}
		}
		else if (isFullyDestroyed)
		{
			if ((bool)grabMesh)
			{
				grabMesh.gameObject.SetActive(value: true);
			}
			isFullyDestroyed = false;
			valuableBoxExplosionPending = false;
			canTriggerExplosion = false;
			if ((bool)frontLight)
			{
				frontLight.enabled = true;
			}
			if ((bool)backLight)
			{
				backLight.enabled = true;
			}
			if ((bool)driftLight)
			{
				driftLight.enabled = hasDrifting && (driftLightFadingIn || driftLightLerp > 0f);
			}
			Material material3 = EnsureFrontLightMaterial();
			if ((bool)material3)
			{
				material3.SetColor(emissionColorID, frontLightEmissionColor);
			}
			Material material4 = EnsureBackLightMaterial();
			if ((bool)material4)
			{
				material4.SetColor(emissionColorID, backLightEmissionColor);
			}
			if ((bool)valuableBox && !valuableBox.gameObject.activeSelf)
			{
				valuableBox.gameObject.SetActive(value: true);
				if ((bool)valuableBoxComebackParticle)
				{
					valuableBoxComebackParticle.Play(withChildren: true);
				}
			}
		}
		currentDestructionStateIndex = _stateIndex;
	}

	private void UpdateValuableBoxExplosion()
	{
		float t = ((valuableBoxExplosionTimerMax > 0f) ? (1f - valuableBoxExplosionTimer / valuableBoxExplosionTimerMax) : 0f);
		float pitchMultiplier = Mathf.Lerp(1f, 2f, t);
		valuableBoxBreakBuildup.PlayLoop(valuableBoxExplosionPending, 2f, 2f, pitchMultiplier, soundEffectVolume);
		valuableBoxBreakBuildup.Source.dopplerLevel = (localPlayerIsMounted ? 0f : valuableBoxBreakBuildup.Doppler);
		if ((bool)valuableBoxBreakBuildupParticle)
		{
			if (valuableBoxExplosionPending && !valuableBoxBreakBuildupParticle.isPlaying)
			{
				valuableBoxBreakBuildupParticle.Play(withChildren: true);
			}
			else if (!valuableBoxExplosionPending && valuableBoxBreakBuildupParticle.isPlaying)
			{
				valuableBoxBreakBuildupParticle.Stop(withChildren: true);
			}
		}
		if (!valuableBoxExplosionPending)
		{
			return;
		}
		valuableBoxExplosionTimer -= Time.deltaTime;
		if (!(valuableBoxExplosionTimer <= 0f))
		{
			return;
		}
		valuableBoxExplosionPending = false;
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ValuableBoxExplodeRPC", RpcTarget.All);
			}
			else
			{
				ValuableBoxExplodeRPC();
			}
		}
	}

	[PunRPC]
	private void ValuableBoxExplodeRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && (bool)valuableBox && valuableBox.gameObject.activeSelf)
		{
			Vector3 position = valuableBox.transform.position;
			if ((bool)explosionScript)
			{
				explosionScript.Spawn(position, 1f, 50, 100);
			}
			valuableBox.gameObject.SetActive(value: false);
		}
	}

	public void OverrideDamageSmoke(float _time)
	{
		if (damageSmokeOverrideTimer <= 0f && (bool)damageSmoke)
		{
			damageSmoke.Play(withChildren: true);
		}
		damageSmokeOverrideTimer = _time;
	}

	public void OverrideDamageFire(float _time)
	{
		if (damageFireOverrideTimer <= 0f && (bool)damageFire)
		{
			damageFire.Play(withChildren: true);
		}
		damageFireOverrideTimer = _time;
	}

	private void DamageParticlesTick()
	{
		if (damageSmokeOverrideTimer > 0f)
		{
			damageSmokeOverrideTimer -= Time.deltaTime;
			if (damageSmokeOverrideTimer <= 0f && (bool)damageSmoke && damageSmoke.isPlaying)
			{
				damageSmoke.Stop(withChildren: true);
			}
		}
		if (damageFireOverrideTimer > 0f)
		{
			damageFireOverrideTimer -= Time.deltaTime;
			if (damageFireOverrideTimer <= 0f && (bool)damageFire && damageFire.isPlaying)
			{
				damageFire.Stop(withChildren: true);
			}
		}
		bool playing = damageSmokeOverrideTimer > 0f;
		bool flag = damageFireOverrideTimer > 0f;
		damageSmokeLoopSound.PlayLoop(playing, 1f, 3f, 1f, soundEffectVolume);
		if ((bool)damageSmokeLoopSound.Source)
		{
			damageSmokeLoopSound.Source.dopplerLevel = (localPlayerIsMounted ? 0f : damageSmokeLoopSound.Doppler);
		}
		damageFireLoopSound.PlayLoop(flag, 1f, 3f, 1f, soundEffectVolume);
		if ((bool)damageFireLoopSound.Source)
		{
			damageFireLoopSound.Source.dopplerLevel = (localPlayerIsMounted ? 0f : damageFireLoopSound.Doppler);
		}
		if (!fireLight)
		{
			return;
		}
		if (flag)
		{
			if (!fireLight.enabled)
			{
				fireLight.enabled = true;
			}
			fireLightLerp = Mathf.MoveTowards(fireLightLerp, 1f, Time.deltaTime / 0.3f);
		}
		else
		{
			fireLightLerp = Mathf.MoveTowards(fireLightLerp, 0f, Time.deltaTime / 0.5f);
			if (fireLightLerp <= 0f && fireLight.enabled)
			{
				fireLight.enabled = false;
			}
		}
		if (fireLight.enabled)
		{
			float num = Mathf.PerlinNoise(Time.time * 15f, 0f) * fireLightFlickerAmount;
			float num2 = Mathf.PerlinNoise(Time.time * 23f, 100f) * fireLightFlickerAmount * 0.5f;
			float num3 = fireLightIntensity + num + num2;
			fireLight.intensity = num3 * fireLightLerp;
		}
	}

	private bool SparkCheckSide(BoxCollider _collider)
	{
		Vector3 center = _collider.transform.TransformPoint(_collider.center);
		Vector3 halfExtents = Vector3.Scale(_collider.size * 0.5f, _collider.transform.lossyScale);
		halfExtents.x = Mathf.Abs(halfExtents.x);
		halfExtents.y = Mathf.Abs(halfExtents.y);
		halfExtents.z = Mathf.Abs(halfExtents.z);
		Collider[] array = Physics.OverlapBox(center, halfExtents, _collider.transform.rotation, sparkLayerMask, QueryTriggerInteraction.Ignore);
		foreach (Collider collider in array)
		{
			if (collider.transform.IsChildOf(base.transform))
			{
				continue;
			}
			bool flag = false;
			for (int j = 0; j < seats.Length; j++)
			{
				if ((bool)seats[j].seatedPlayer && collider.transform.IsChildOf(seats[j].seatedPlayer.transform))
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				return true;
			}
		}
		return false;
	}

	private void OverrideSparkLeft()
	{
		if (sparkLeftCooldownTimer > 0f)
		{
			return;
		}
		if (!sparkLeftActive)
		{
			sparkLeftActive = true;
			sparkLeftStartBurstTimer = 0.3f;
			if ((bool)sparkParticlesLeft)
			{
				sparkParticlesLeft.Play(withChildren: true);
			}
			if ((bool)sparkLightLeft)
			{
				sparkLightLeft.enabled = true;
			}
			if ((bool)sparkTransformLeft)
			{
				sparkStartSound.Play(sparkTransformLeft, SparkSpeedVolume() * soundEffectVolume);
			}
		}
		sparkLeftOverrideTimer = 0.05f;
	}

	private void OverrideSparkRight()
	{
		if (sparkRightCooldownTimer > 0f)
		{
			return;
		}
		if (!sparkRightActive)
		{
			sparkRightActive = true;
			sparkRightStartBurstTimer = 0.3f;
			if ((bool)sparkParticlesRight)
			{
				sparkParticlesRight.Play(withChildren: true);
			}
			if ((bool)sparkLightRight)
			{
				sparkLightRight.enabled = true;
			}
			if ((bool)sparkTransformRight)
			{
				sparkStartSound.Play(sparkTransformRight, SparkSpeedVolume() * soundEffectVolume);
			}
		}
		sparkRightOverrideTimer = 0.05f;
	}

	private void OverrideSparkLeftTick()
	{
		if (sparkLeftCooldownTimer > 0f)
		{
			sparkLeftCooldownTimer -= Time.deltaTime;
		}
		if (sparkLeftOverrideTimer <= 0f && sparkLeftActive)
		{
			sparkLeftActive = false;
			sparkLeftCooldownTimer = UnityEngine.Random.Range(0.1f, 0.2f);
			sparkLeftStopBurstTimer = 0.1f;
			SparkStopShake();
			if ((bool)sparkTransformLeft)
			{
				sparkEndSound.Play(sparkTransformLeft, SparkSpeedVolume() * soundEffectVolume);
			}
		}
		if (sparkLeftOverrideTimer > 0f)
		{
			sparkLeftOverrideTimer -= Time.deltaTime;
		}
		if (sparkLeftStopBurstTimer > 0f)
		{
			sparkLeftStopBurstTimer -= Time.deltaTime;
			if (sparkLeftStopBurstTimer <= 0f && (bool)sparkParticlesLeft && sparkParticlesLeft.isPlaying)
			{
				sparkParticlesLeft.Stop(withChildren: true);
			}
		}
		if (sparkLeftStartBurstTimer > 0f)
		{
			sparkLeftStartBurstTimer -= Time.deltaTime;
		}
	}

	private void OverrideSparkRightTick()
	{
		if (sparkRightCooldownTimer > 0f)
		{
			sparkRightCooldownTimer -= Time.deltaTime;
		}
		if (sparkRightOverrideTimer <= 0f && sparkRightActive)
		{
			sparkRightActive = false;
			sparkRightCooldownTimer = UnityEngine.Random.Range(0.1f, 0.2f);
			sparkRightStopBurstTimer = 0.1f;
			SparkStopShake();
			if ((bool)sparkTransformRight)
			{
				sparkEndSound.Play(sparkTransformRight, SparkSpeedVolume() * soundEffectVolume);
			}
		}
		if (sparkRightOverrideTimer > 0f)
		{
			sparkRightOverrideTimer -= Time.deltaTime;
		}
		if (sparkRightStopBurstTimer > 0f)
		{
			sparkRightStopBurstTimer -= Time.deltaTime;
			if (sparkRightStopBurstTimer <= 0f && (bool)sparkParticlesRight && sparkParticlesRight.isPlaying)
			{
				sparkParticlesRight.Stop(withChildren: true);
			}
		}
		if (sparkRightStartBurstTimer > 0f)
		{
			sparkRightStartBurstTimer -= Time.deltaTime;
		}
	}

	private float SparkBurstMultiplier(float _startTimer, float _stopTimer)
	{
		if (_startTimer > 0f)
		{
			return Mathf.Lerp(1f, 4f, _startTimer / 0.3f);
		}
		if (_stopTimer > 0f)
		{
			return Mathf.Lerp(1f, 4f, _stopTimer / 0.1f);
		}
		return 1f;
	}

	private float SparkSpeedVolume()
	{
		float value = (fakeVelocities ? fakeVelocities.velocity.magnitude : 0f);
		float t = Mathf.InverseLerp(sparkMinSpeed, sparkMaxSpeed, value);
		return Mathf.Lerp(0.25f, 0.75f, t);
	}

	private void UpdateSparks()
	{
		float num = (fakeVelocities ? fakeVelocities.velocity.magnitude : 0f);
		float num2 = maxForwardSpeed + hyperMaxSpeed;
		int num3;
		if (num >= sparkMinSpeed && num >= num2 * 0.7f && currentState == State.Active)
		{
			num3 = ((!isDrifting) ? 1 : 0);
			if (num3 != 0 && (bool)sparkColliderLeft && SparkCheckSide(sparkColliderLeft))
			{
				OverrideSparkRight();
			}
		}
		else
		{
			num3 = 0;
		}
		if (num3 != 0 && (bool)sparkColliderRight && SparkCheckSide(sparkColliderRight))
		{
			OverrideSparkLeft();
		}
		OverrideSparkLeftTick();
		OverrideSparkRightTick();
		float t = Mathf.InverseLerp(sparkMinSpeed, sparkMaxSpeed, num);
		float pitchMultiplier = Mathf.Lerp(sparkMinPitch, sparkMaxPitch, t);
		float num4 = SparkSpeedVolume();
		float num5 = Mathf.Lerp(0.5f, 1f, t);
		float num6 = SparkBurstMultiplier(sparkLeftStartBurstTimer, sparkLeftStopBurstTimer);
		float num7 = SparkBurstMultiplier(sparkRightStartBurstTimer, sparkRightStopBurstTimer);
		float num8 = num5 * num6;
		float num9 = num5 * num7;
		bool flag = sparkLeftActive || sparkLeftStopBurstTimer > 0f;
		bool flag2 = sparkRightActive || sparkRightStopBurstTimer > 0f;
		if (flag && sparkLeftAllParticles != null)
		{
			for (int i = 0; i < sparkLeftAllParticles.Length; i++)
			{
				ParticleSystem.EmissionModule emission = sparkLeftAllParticles[i].emission;
				emission.rateOverTime = new ParticleSystem.MinMaxCurve(sparkLeftDefaultEmissions[i] * num8);
				ParticleSystem.MainModule main = sparkLeftAllParticles[i].main;
				main.maxParticles = Mathf.Max(1, Mathf.CeilToInt((float)sparkLeftDefaultMaxParticles[i] * num8));
			}
			sparkLeftLastMultiplier = num8;
		}
		sparkLoopLeft.PlayLoop(sparkLeftActive, 2f, 10f, pitchMultiplier, num4 * soundEffectVolume);
		sparkLoopLeft.Source.dopplerLevel = (localPlayerIsMounted ? 0f : sparkLoopLeft.Doppler);
		if (flag2 && sparkRightAllParticles != null)
		{
			for (int j = 0; j < sparkRightAllParticles.Length; j++)
			{
				ParticleSystem.EmissionModule emission2 = sparkRightAllParticles[j].emission;
				emission2.rateOverTime = new ParticleSystem.MinMaxCurve(sparkRightDefaultEmissions[j] * num9);
				ParticleSystem.MainModule main2 = sparkRightAllParticles[j].main;
				main2.maxParticles = Mathf.Max(1, Mathf.CeilToInt((float)sparkRightDefaultMaxParticles[j] * num9));
			}
			sparkRightLastMultiplier = num9;
		}
		sparkLoopRight.PlayLoop(sparkRightActive, 2f, 10f, pitchMultiplier, num4 * soundEffectVolume);
		sparkLoopRight.Source.dopplerLevel = (localPlayerIsMounted ? 0f : sparkLoopRight.Doppler);
		if ((bool)sparkLightLeft)
		{
			if (flag)
			{
				sparkLightLeftLerp = Mathf.MoveTowards(sparkLightLeftLerp, 1f, Time.deltaTime / 0.2f);
			}
			else
			{
				sparkLightLeftLerp = Mathf.MoveTowards(sparkLightLeftLerp, 0f, Time.deltaTime / 0.1f);
				if (sparkLightLeftLerp <= 0f && sparkLightLeft.enabled)
				{
					sparkLightLeft.enabled = false;
				}
			}
			if (sparkLightLeft.enabled)
			{
				float num10 = Mathf.PerlinNoise(Time.time * 8f, 42f) * 0.2f - 0.1f;
				float num11 = Mathf.Lerp(0.5f, 2f, sparkLeftLastMultiplier);
				sparkLightLeft.intensity = (num11 + num10) * sparkLightLeftLerp;
			}
		}
		if ((bool)sparkLightRight)
		{
			if (flag2)
			{
				sparkLightRightLerp = Mathf.MoveTowards(sparkLightRightLerp, 1f, Time.deltaTime / 0.2f);
			}
			else
			{
				sparkLightRightLerp = Mathf.MoveTowards(sparkLightRightLerp, 0f, Time.deltaTime / 0.1f);
				if (sparkLightRightLerp <= 0f && sparkLightRight.enabled)
				{
					sparkLightRight.enabled = false;
				}
			}
			if (sparkLightRight.enabled)
			{
				float num12 = Mathf.PerlinNoise(Time.time * 8f, 137f) * 0.2f - 0.1f;
				float num13 = Mathf.Lerp(0.5f, 2f, sparkRightLastMultiplier);
				sparkLightRight.intensity = (num13 + num12) * sparkLightRightLerp;
			}
		}
		float num14 = ((sparkLeftActive || sparkRightActive) ? Mathf.Max(sparkLeftLastMultiplier, sparkRightLastMultiplier) : 0f);
		float maxDelta = ((num14 > sparkShakeIntensity) ? (Time.deltaTime / 0.6f) : (Time.deltaTime / 0.6f));
		sparkShakeIntensity = Mathf.MoveTowards(sparkShakeIntensity, num14, maxDelta);
		if (sparkShakeIntensity > 0f)
		{
			sparkShakeUpdateTimer -= Time.deltaTime;
			if (sparkShakeUpdateTimer <= 0f)
			{
				sparkShakeUpdateTimer = 1f / 30f;
				float num15 = Time.time * 30f;
				float num16 = (Mathf.PerlinNoise(num15, 200f) - 0.5f) * 2f + (Mathf.PerlinNoise(num15 * 2.3f, 210f) - 0.5f);
				float num17 = (Mathf.PerlinNoise(220f, num15) - 0.5f) * 2f + (Mathf.PerlinNoise(230f, num15 * 1.7f) - 0.5f);
				sparkShakePositionTarget = num16 * 0.0275f * sparkShakeIntensity;
				sparkShakeRotationTarget = num17 * 1.32f * sparkShakeIntensity;
			}
			float t2 = 1f - Mathf.Exp(-60f * Time.deltaTime);
			sparkShakePositionOffset = Mathf.Lerp(sparkShakePositionOffset, sparkShakePositionTarget, t2);
			sparkShakeRotationOffset = Mathf.Lerp(sparkShakeRotationOffset, sparkShakeRotationTarget, t2);
			GameDirector.instance.CameraShake.ShakeDistance(0.39f * sparkShakeIntensity, 0.5f, 8f, base.transform.position, 0.075f);
		}
		else
		{
			sparkShakePositionOffset = 0f;
			sparkShakeRotationOffset = 0f;
			sparkShakePositionTarget = 0f;
			sparkShakeRotationTarget = 0f;
			sparkShakeUpdateTimer = 0f;
		}
	}

	private void SparkStopShake()
	{
		sparkImpactShakeIntensity = Mathf.Max(sparkImpactShakeIntensity, 0.195f);
		GameDirector.instance.CameraShake.ShakeDistance(0.975f, 3f, 8f, base.transform.position, 0.15f);
		GameDirector.instance.CameraImpact.ShakeDistance(1.625f, 3f, 8f, base.transform.position, 0.2f);
	}

	private void UpdateSparkImpactShake()
	{
		if (sparkImpactShakeIntensity <= 0.001f)
		{
			sparkImpactShakePositionOffset = Vector3.zero;
			sparkImpactShakeRotationOffset = Vector3.zero;
			sparkImpactShakeIntensity = 0f;
		}
		else
		{
			sparkImpactShakePositionOffset = UnityEngine.Random.insideUnitSphere * sparkImpactShakeIntensity * impactShakePositionStrength;
			sparkImpactShakeRotationOffset = UnityEngine.Random.insideUnitSphere * sparkImpactShakeIntensity * impactShakeRotationStrength;
			sparkImpactShakeIntensity -= sparkImpactShakeIntensity * (Time.deltaTime / 0.08f);
		}
	}

	private void UpdateHurtColliderTimer()
	{
		if (AITumbleImmune)
		{
			hurtColliderTimerSmall = 0f;
			hurtColliderTimerMedium = 0f;
			hurtColliderTimerBig = 0f;
			if ((bool)hurtColliderSmall && hurtColliderSmall.gameObject.activeSelf)
			{
				hurtColliderSmall.gameObject.SetActive(value: false);
			}
			if ((bool)hurtColliderMedium && hurtColliderMedium.gameObject.activeSelf)
			{
				hurtColliderMedium.gameObject.SetActive(value: false);
			}
			if ((bool)hurtColliderBig && hurtColliderBig.gameObject.activeSelf)
			{
				hurtColliderBig.gameObject.SetActive(value: false);
			}
			return;
		}
		if (hurtColliderTimerSmall <= 0f && (bool)hurtColliderSmall && hurtColliderSmall.gameObject.activeSelf)
		{
			hurtColliderSmall.gameObject.SetActive(value: false);
		}
		if (hurtColliderTimerSmall > 0f)
		{
			hurtColliderTimerSmall -= Time.deltaTime;
		}
		if (hurtColliderTimerMedium <= 0f && (bool)hurtColliderMedium && hurtColliderMedium.gameObject.activeSelf)
		{
			hurtColliderMedium.gameObject.SetActive(value: false);
		}
		if (hurtColliderTimerMedium > 0f)
		{
			hurtColliderTimerMedium -= Time.deltaTime;
		}
		if (hurtColliderTimerBig <= 0f && (bool)hurtColliderBig && hurtColliderBig.gameObject.activeSelf)
		{
			hurtColliderBig.gameObject.SetActive(value: false);
		}
		if (hurtColliderTimerBig > 0f)
		{
			hurtColliderTimerBig -= Time.deltaTime;
		}
	}

	private void SetupHurtColliderIgnoreList(HurtCollider _hurtCollider)
	{
		_hurtCollider.ignoreObjects.Clear();
		_hurtCollider.ignorePlayers.Clear();
		_hurtCollider.ignoreObjects.Add(physGrabObject);
		_hurtCollider.addRuckusOnVehicleImpactPlayerHit = true;
		PlayerAvatar playerAvatar = null;
		for (int i = 0; i < seats.Length; i++)
		{
			if (seats[i].seatedPlayer != null)
			{
				if (!playerAvatar)
				{
					playerAvatar = seats[i].seatedPlayer;
				}
				_hurtCollider.ignoreObjects.Add(seats[i].seatedPlayer.tumble.physGrabObject);
				_hurtCollider.ignorePlayers.Add(seats[i].seatedPlayer);
			}
		}
		_hurtCollider.playerCausingHurtOverride = playerAvatar;
		if (!ArenaRace.instance)
		{
			return;
		}
		for (int j = 0; j < allActiveVehicles.Count; j++)
		{
			ItemVehicle itemVehicle = allActiveVehicles[j];
			if (itemVehicle == this)
			{
				continue;
			}
			if ((bool)itemVehicle.physGrabObject)
			{
				_hurtCollider.ignoreObjects.Add(itemVehicle.physGrabObject);
			}
			for (int k = 0; k < itemVehicle.seats.Length; k++)
			{
				PlayerAvatar seatedPlayer = itemVehicle.seats[k].seatedPlayer;
				if (seatedPlayer != null)
				{
					_hurtCollider.ignoreObjects.Add(seatedPlayer.tumble.physGrabObject);
					_hurtCollider.ignorePlayers.Add(seatedPlayer);
				}
			}
		}
		List<PlayerAvatar> list = SemiFunc.PlayerGetList();
		for (int l = 0; l < list.Count; l++)
		{
			PlayerAvatar playerAvatar2 = list[l];
			if (playerAvatar2.tumble.isTumbling)
			{
				if (!_hurtCollider.ignorePlayers.Contains(playerAvatar2))
				{
					_hurtCollider.ignorePlayers.Add(playerAvatar2);
				}
				if (!_hurtCollider.ignoreObjects.Contains(playerAvatar2.tumble.physGrabObject))
				{
					_hurtCollider.ignoreObjects.Add(playerAvatar2.tumble.physGrabObject);
				}
			}
		}
	}

	private void UpdateEnemyImpactBoxCheck()
	{
		if (!enemyImpactBoxTransform || !SemiFunc.IsMasterClientOrSingleplayer() || AITumbleImmune || (physGrabObject.grabbed && !hasAnySeatedPlayerCached))
		{
			return;
		}
		if (enemyImpactFreezeCooldown > 0f)
		{
			enemyImpactFreezeCooldown -= Time.deltaTime;
		}
		else
		{
			if (!SemiFunc.PerSecond(20f, this) || !fakeVelocities)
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
			int layerMask = (int)SemiFunc.LayerMaskGetPhysGrabObject() + layerMaskDefaultEnemyPlayer;
			Collider[] array = Physics.OverlapBox(enemyImpactBoxTransform.position, halfExtents, enemyImpactBoxTransform.rotation, layerMask, QueryTriggerInteraction.Collide);
			Vector3 normalized = velocity.normalized;
			float time = Mathf.Lerp(0.05f, 0.14f, Mathf.InverseLerp(smallImpactThreshold, bigImpactThreshold, velocity.magnitude));
			for (int i = 0; i < array.Length; i++)
			{
				if (array[i].transform.IsChildOf(base.transform) || AIRiderHasCollider(array[i]))
				{
					continue;
				}
				Vector3 normalized2 = (array[i].transform.position - physGrabObject.centerPoint).normalized;
				if (Vector3.Dot(normalized, normalized2) < 0.3f)
				{
					continue;
				}
				CachedComponents cachedComponents = GetCachedComponents(array[i]);
				if ((bool)cachedComponents.vehicle && cachedComponents.vehicle != this)
				{
					if ((hasAnySeatedPlayerCached && cachedComponents.vehicle.hasAnySeatedPlayerCached) || !cachedComponents.vehicle.fakeVelocities)
					{
						continue;
					}
					Vector3 velocity2 = cachedComponents.vehicle.fakeVelocities.velocity;
					velocity2.y = 0f;
					Vector3 vector = velocity - velocity2;
					float magnitude = vector.magnitude;
					float value = Vector3.Dot(velocity.normalized, velocity2.normalized);
					float num = Mathf.Lerp(smallImpactThreshold, smallImpactThreshold * 3f, Mathf.Clamp01(value));
					if (magnitude >= num)
					{
						float time2 = Mathf.Lerp(0.05f, 0.14f, Mathf.InverseLerp(smallImpactThreshold, bigImpactThreshold, magnitude));
						physGrabObject.FreezeForces(time2, Vector3.zero, Vector3.zero);
						if ((bool)cachedComponents.vehicle.physGrabObject)
						{
							cachedComponents.vehicle.physGrabObject.FreezeForces(time2, Vector3.zero, Vector3.zero);
						}
						GameDirector.instance.CameraShake.ShakeDistance(0.4f, 3f, 8f, base.transform.position, 0.1f);
						GameDirector.instance.CameraImpact.ShakeDistance(0.8f, 3f, 8f, base.transform.position, 0.1f);
						TriggerEnemyImpact(magnitude, array[i].transform.position, vector.normalized);
						enemyImpactFreezeCooldown = 0.5f;
						break;
					}
					continue;
				}
				if ((bool)cachedComponents.enemy)
				{
					physGrabObject.FreezeForces(time, Vector3.zero, Vector3.zero);
					GameDirector.instance.CameraShake.ShakeDistance(0.4f, 3f, 8f, base.transform.position, 0.1f);
					GameDirector.instance.CameraImpact.ShakeDistance(0.8f, 3f, 8f, base.transform.position, 0.1f);
					TriggerEnemyImpact(velocity.magnitude, array[i].transform.position, normalized);
					enemyImpactFreezeCooldown = 0.5f;
					break;
				}
				if ((bool)cachedComponents.enemyRigidbody)
				{
					physGrabObject.FreezeForces(time, Vector3.zero, Vector3.zero);
					GameDirector.instance.CameraShake.ShakeDistance(0.4f, 3f, 8f, base.transform.position, 0.1f);
					GameDirector.instance.CameraImpact.ShakeDistance(0.8f, 3f, 8f, base.transform.position, 0.1f);
					TriggerEnemyImpact(velocity.magnitude, array[i].transform.position, normalized);
					enemyImpactFreezeCooldown = 0.5f;
					break;
				}
				if ((bool)cachedComponents.valuable)
				{
					ValuableVolume.Type volumeType = cachedComponents.valuable.volumeType;
					if (volumeType == ValuableVolume.Type.Big || volumeType == ValuableVolume.Type.Wide || volumeType == ValuableVolume.Type.Tall || volumeType == ValuableVolume.Type.VeryTall)
					{
						physGrabObject.FreezeForces(time, Vector3.zero, Vector3.zero);
						GameDirector.instance.CameraShake.ShakeDistance(0.4f, 3f, 8f, base.transform.position, 0.1f);
						GameDirector.instance.CameraImpact.ShakeDistance(0.8f, 3f, 8f, base.transform.position, 0.1f);
						TriggerEnemyImpact(velocity.magnitude, array[i].transform.position, normalized);
						enemyImpactFreezeCooldown = 0.5f;
						break;
					}
				}
				if ((bool)cachedComponents.playerTumble && cachedComponents.playerTumble.isTumbling)
				{
					bool flag = false;
					for (int j = 0; j < seats.Length; j++)
					{
						if (seats[j].seatedPlayer == cachedComponents.playerTumble.playerAvatar)
						{
							flag = true;
							break;
						}
					}
					if (!flag)
					{
						physGrabObject.FreezeForces(time, Vector3.zero, Vector3.zero);
						GameDirector.instance.CameraShake.ShakeDistance(0.4f, 3f, 8f, base.transform.position, 0.1f);
						GameDirector.instance.CameraImpact.ShakeDistance(0.8f, 3f, 8f, base.transform.position, 0.1f);
						TriggerEnemyImpact(velocity.magnitude, array[i].transform.position, normalized);
						enemyImpactFreezeCooldown = 0.5f;
						break;
					}
				}
				if (!array[i].gameObject.CompareTag("Player"))
				{
					continue;
				}
				PlayerAvatar playerAvatar = cachedComponents.playerAvatar;
				if (!playerAvatar && (bool)cachedComponents.playerController)
				{
					playerAvatar = cachedComponents.playerController.playerAvatarScript;
				}
				if (!playerAvatar)
				{
					continue;
				}
				bool flag2 = false;
				for (int k = 0; k < seats.Length; k++)
				{
					if (seats[k].seatedPlayer == playerAvatar)
					{
						flag2 = true;
						break;
					}
				}
				if (!flag2)
				{
					physGrabObject.FreezeForces(time, Vector3.zero, Vector3.zero);
					GameDirector.instance.CameraShake.ShakeDistance(0.4f, 3f, 8f, base.transform.position, 0.1f);
					GameDirector.instance.CameraImpact.ShakeDistance(0.8f, 3f, 8f, base.transform.position, 0.1f);
					TriggerEnemyImpact(velocity.magnitude, array[i].transform.position, normalized);
					enemyImpactFreezeCooldown = 0.5f;
					break;
				}
			}
		}
	}

	private void TriggerEnemyImpact(float _speed, Vector3 _position, Vector3 _direction)
	{
		ImpactType allowedImpactType = GetAllowedImpactType(_speed);
		if (allowedImpactType != ImpactType.None)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ImpactEffectRPC", RpcTarget.All, (int)allowedImpactType, _position, _direction);
			}
			else
			{
				ImpactEffectRPC((int)allowedImpactType, _position, _direction);
			}
		}
	}

	private void UpdateBumperCarCollisions()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !hasAnySeatedPlayerCached || !fakeVelocities || !SemiFunc.PerSecond(20f, this))
		{
			return;
		}
		int num = (photonView ? photonView.ViewID : GetInstanceID());
		Vector3 velocity = fakeVelocities.velocity;
		velocity.y = 0f;
		Vector3 centerPoint = physGrabObject.centerPoint;
		for (int i = 0; i < allActiveVehicles.Count; i++)
		{
			ItemVehicle itemVehicle = allActiveVehicles[i];
			if (itemVehicle == this || !itemVehicle.fakeVelocities || !itemVehicle.physGrabObject)
			{
				continue;
			}
			int num2 = (itemVehicle.photonView ? itemVehicle.photonView.ViewID : itemVehicle.GetInstanceID());
			if (num <= num2)
			{
				Vector3 centerPoint2 = itemVehicle.physGrabObject.centerPoint;
				if (!((centerPoint - centerPoint2).sqrMagnitude > 400f) && (!bumperCarPairCooldowns.TryGetValue(num2, out var value) || !(Time.time < value)) && CheckBumperCarOverlap(itemVehicle, centerPoint, out var _contactPoint))
				{
					ProcessBumperCarImpact(itemVehicle, velocity, centerPoint, centerPoint2, _contactPoint);
				}
			}
		}
	}

	private bool CheckBumperCarOverlap(ItemVehicle _other, Vector3 _myPosition, out Vector3 _contactPoint)
	{
		_contactPoint = Vector3.zero;
		if (!bumperCarBoxTransform)
		{
			return false;
		}
		Vector3 halfExtents = bumperCarBoxTransform.localScale * 0.5f;
		halfExtents.x = Mathf.Abs(halfExtents.x);
		halfExtents.y = Mathf.Abs(halfExtents.y);
		halfExtents.z = Mathf.Abs(halfExtents.z);
		Collider[] array = Physics.OverlapBox(bumperCarBoxTransform.position, halfExtents, bumperCarBoxTransform.rotation, layerMaskPhysGrabObject, QueryTriggerInteraction.Collide);
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i].transform.IsChildOf(_other.transform))
			{
				_contactPoint = array[i].ClosestPoint(_myPosition);
				return true;
			}
		}
		return false;
	}

	private void ProcessBumperCarImpact(ItemVehicle _other, Vector3 _myVelocity, Vector3 _myPosition, Vector3 _otherPosition, Vector3 _contactPoint)
	{
		Vector3 velocity = _other.fakeVelocities.velocity;
		velocity.y = 0f;
		Vector3 vector = _myVelocity - velocity;
		float magnitude = vector.magnitude;
		Vector3 vector2 = _otherPosition - _myPosition;
		vector2.y = 0f;
		if (vector2.sqrMagnitude < 0.001f)
		{
			vector2 = Vector3.forward;
		}
		vector2.Normalize();
		float num = 0f;
		float t = 0f;
		if (_myVelocity.sqrMagnitude > 0.01f && velocity.sqrMagnitude > 0.01f)
		{
			num = Vector3.Dot(_myVelocity.normalized, velocity.normalized);
			if (num > 0.3f)
			{
				float num2 = Mathf.Abs(Vector3.Dot(_myVelocity.normalized, vector2));
				float num3 = Mathf.Abs(Vector3.Dot(velocity.normalized, vector2));
				t = Mathf.Clamp01(1f - (num2 + num3) * 0.5f) * Mathf.Clamp01(num);
			}
		}
		float num4 = Mathf.Lerp(1f, bumperCarSideTackleMultiplier, t);
		float num5 = magnitude * num4;
		float value = ((_myVelocity.sqrMagnitude > 0.01f && velocity.sqrMagnitude > 0.01f) ? Vector3.Dot(_myVelocity.normalized, velocity.normalized) : (-1f));
		float num6 = Mathf.Lerp(smallImpactThreshold, smallImpactThreshold * 2f, Mathf.Clamp01(value));
		if (!(num5 < num6))
		{
			ImpactType bumperCarImpactType = GetBumperCarImpactType(num5);
			float num7;
			switch (bumperCarImpactType)
			{
			case ImpactType.None:
				return;
			case ImpactType.Small:
				num7 = 8f;
				break;
			case ImpactType.Medium:
				num7 = 16f;
				break;
			case ImpactType.Big:
				num7 = 28f;
				break;
			default:
				num7 = 0f;
				break;
			}
			float num8 = num7;
			float magnitude2 = _myVelocity.magnitude;
			float magnitude3 = velocity.magnitude;
			float num9 = magnitude2 + magnitude3;
			float num10 = ((num9 > 0.01f) ? (magnitude3 / num9 + 0.5f) : 1f);
			float num11 = ((num9 > 0.01f) ? (magnitude2 / num9 + 0.5f) : 1f);
			Vector3 vector3 = -vector2 * num8 * num10;
			Vector3 vector4 = vector2 * num8 * num11;
			float time = Mathf.Lerp(0.05f, 0.14f, Mathf.InverseLerp(smallImpactThreshold, bigImpactThreshold, num5));
			physGrabObject.FreezeForces(time, vector3 * forceMultiplier * bumperCarForceMultiplier, Vector3.zero);
			if ((bool)_other.physGrabObject)
			{
				_other.physGrabObject.FreezeForces(time, vector4 * _other.forceMultiplier * _other.bumperCarForceMultiplier, Vector3.zero);
			}
			Vector3 normalized = vector.normalized;
			TriggerBumperCarImpact(bumperCarImpactType, _contactPoint, normalized);
			_other.TriggerBumperCarImpact(bumperCarImpactType, _contactPoint, -normalized);
			int key = (_other.photonView ? _other.photonView.ViewID : _other.GetInstanceID());
			int key2 = (photonView ? photonView.ViewID : GetInstanceID());
			bumperCarPairCooldowns[key] = Time.time + 0.5f;
			_other.bumperCarPairCooldowns[key2] = Time.time + 0.5f;
			enemyImpactFreezeCooldown = 0.5f;
			_other.enemyImpactFreezeCooldown = 0.5f;
		}
	}

	private void TriggerBumperCarImpact(ImpactType _impactType, Vector3 _position, Vector3 _direction)
	{
		if (_impactType != ImpactType.None)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ImpactEffectRPC", RpcTarget.All, (int)_impactType, _position, _direction);
			}
			else
			{
				ImpactEffectRPC((int)_impactType, _position, _direction);
			}
		}
	}

	private ImpactType GetBumperCarImpactType(float _speed)
	{
		if (_speed >= bigImpactThreshold)
		{
			return ImpactType.Big;
		}
		if (_speed >= mediumImpactThreshold)
		{
			return ImpactType.Medium;
		}
		if (_speed >= smallImpactThreshold)
		{
			return ImpactType.Small;
		}
		return ImpactType.None;
	}

	private void PerformGroundCheck()
	{
		_ = isFrontColliding;
		_ = isBackColliding;
		int layerMask = layerMaskGroundCheck;
		bool flag = false;
		isFrontColliding = false;
		if ((bool)frontGroundedTransform)
		{
			Vector3 halfExtents = frontGroundedTransform.localScale * 0.5f;
			halfExtents.x = Mathf.Abs(halfExtents.x);
			halfExtents.y = Mathf.Abs(halfExtents.y);
			halfExtents.z = Mathf.Abs(halfExtents.z);
			Collider[] array = Physics.OverlapBox(frontGroundedTransform.position, halfExtents, frontGroundedTransform.rotation, layerMask, QueryTriggerInteraction.Ignore);
			for (int i = 0; i < array.Length; i++)
			{
				if (!array[i].transform.IsChildOf(base.transform))
				{
					isFrontColliding = true;
					float maxDistance = frontGroundedTransform.localScale.y + 0.5f;
					if (Physics.Raycast(frontGroundedTransform.position, VehicleDown, out var hitInfo, maxDistance, layerMask, QueryTriggerInteraction.Ignore) && Vector3.Angle(hitInfo.normal, VehicleUp) <= maxGroundedAngle)
					{
						flag = true;
					}
					break;
				}
			}
		}
		bool flag2 = false;
		isBackColliding = false;
		if ((bool)backGroundedTransform)
		{
			Vector3 halfExtents2 = backGroundedTransform.localScale * 0.5f;
			halfExtents2.x = Mathf.Abs(halfExtents2.x);
			halfExtents2.y = Mathf.Abs(halfExtents2.y);
			halfExtents2.z = Mathf.Abs(halfExtents2.z);
			Collider[] array2 = Physics.OverlapBox(backGroundedTransform.position, halfExtents2, backGroundedTransform.rotation, layerMask, QueryTriggerInteraction.Ignore);
			for (int j = 0; j < array2.Length; j++)
			{
				if (!array2[j].transform.IsChildOf(base.transform))
				{
					isBackColliding = true;
					float maxDistance2 = backGroundedTransform.localScale.y + 0.5f;
					if (Physics.Raycast(backGroundedTransform.position, VehicleDown, out var hitInfo2, maxDistance2, layerMask, QueryTriggerInteraction.Ignore) && Vector3.Angle(hitInfo2.normal, VehicleUp) <= maxGroundedAngle)
					{
						flag2 = true;
					}
					break;
				}
			}
		}
		float num = (groundSlopeValid ? Mathf.Abs(groundSlopePitchAngle) : ((lastValidSlopeTimer > 0f) ? lastValidSlopeAngle : 0f));
		float num2 = ((num > 10f) ? Mathf.Lerp(0.1f, 0.25f, Mathf.Clamp01((num - 10f) / 30f)) : 0.08f);
		if (flag)
		{
			isFrontGrounded = true;
			frontUngroundedTimer = num2;
		}
		else
		{
			isFrontGrounded = frontUngroundedTimer > 0f;
		}
		if (flag2)
		{
			isBackGrounded = true;
			backUngroundedTimer = num2;
		}
		else
		{
			isBackGrounded = backUngroundedTimer > 0f;
		}
		if (frontUngroundedTimer > 0f)
		{
			frontUngroundedTimer -= Time.fixedDeltaTime;
		}
		if (backUngroundedTimer > 0f)
		{
			backUngroundedTimer -= Time.fixedDeltaTime;
		}
		groundSlopeValid = false;
		if (!wheelFront || !wheelBack)
		{
			return;
		}
		float maxDistance3 = ((isVehicleAirborne && lastValidSlopeTimer > 0f) ? 4f : 2f);
		bool num3 = Physics.Raycast(wheelFront.position, Vector3.down, out var hitInfo3, maxDistance3, layerMask, QueryTriggerInteraction.Ignore);
		bool flag3 = Physics.Raycast(wheelBack.position, Vector3.down, out var hitInfo4, maxDistance3, layerMask, QueryTriggerInteraction.Ignore);
		if (!(num3 & flag3))
		{
			return;
		}
		Vector3 vector = hitInfo3.point - hitInfo4.point;
		Vector3 vector2 = vector;
		vector2.y = 0f;
		float magnitude = vector2.magnitude;
		if (!(magnitude > 0.01f))
		{
			return;
		}
		groundSlopePitchAngle = Mathf.Atan2(vector.y, magnitude) * 57.29578f;
		groundSlopeValid = true;
		bool num4 = previousGroundSlopePitchAngle < -10f;
		bool flag4 = groundSlopePitchAngle > 5f;
		if ((num4 & flag4) && groundSlopePitchAngle < 45f)
		{
			float magnitude2 = rb.linearVelocity.magnitude;
			if (magnitude2 > 2f)
			{
				Vector3 normalized = vector.normalized;
				if (Vector3.Dot(rb.linearVelocity, -hitInfo3.normal) > magnitude2 * 0.3f)
				{
					Vector3 vector3 = Vector3.ProjectOnPlane(rb.linearVelocity, hitInfo3.normal);
					if (vector3.magnitude > 0.1f)
					{
						rb.linearVelocity = vector3.normalized * magnitude2 * 0.9f;
					}
					else
					{
						rb.linearVelocity = normalized * magnitude2 * 0.8f;
					}
				}
			}
		}
		previousGroundSlopePitchAngle = groundSlopePitchAngle;
	}

	private void UpdateWallAheadDetection()
	{
		wallAheadScale = 1f;
		if (!(currentSpeed < 2f))
		{
			float num = Mathf.Max(0f, Mathf.Asin(Mathf.Clamp(base.transform.forward.y, -1f, 1f)) * 57.29578f);
			float num2 = (groundSlopeValid ? Mathf.Max(0f, groundSlopePitchAngle) : 0f);
			float num3 = Mathf.Max(0f, num - num2 - 8f);
			if (num3 > 0f)
			{
				float num4 = Mathf.Clamp01((currentSpeed - 3f) / 7f);
				wallAheadScale = 1f - Mathf.Clamp01(num3 / 20f) * num4;
			}
			float num5 = Mathf.Abs(Vector3.SignedAngle(base.transform.up, Vector3.up, base.transform.forward));
			float num6 = Mathf.Max(0f, num5 - 15f);
			if (num6 > 0f && isFrontColliding)
			{
				float num7 = Mathf.Clamp01((currentSpeed - 3f) / 7f);
				float num8 = 1f - Mathf.Clamp01(num6 / 30f) * num7;
				wallAheadScale = Mathf.Min(wallAheadScale, num8);
			}
		}
	}

	private void DrivingRumbleReset()
	{
		rumbleEnginePhase = 0f;
		rumbleTravel = 0f;
		rumbleGroundedTimer = 0f;
		rumbleLowPower = 0f;
		rumbleHighPower = 0f;
	}

	private void DrivingRumbleUpdate()
	{
		if (currentState != State.Active || !LocalRiderGet() || !InputManager.instance || !InputManager.instance.VehicleGamepadInputAllowed() || Time.timeScale <= 0f)
		{
			DrivingRumbleReset();
			return;
		}
		Vector3 vector = (fakeVelocities ? fakeVelocities.velocity : rb.linearVelocity);
		Vector3 vector2 = (fakeVelocities ? fakeVelocities.angularVelocity : rb.angularVelocity);
		Vector3 lhs = Vector3.ProjectOnPlane(vector, base.transform.up);
		float magnitude = lhs.magnitude;
		float num = Mathf.Clamp01(magnitude / Mathf.Max(1f, maxForwardSpeed + hyperMaxSpeed));
		float num2 = Mathf.InverseLerp(0.2f, 1.5f, magnitude);
		float num3 = ControlThrottle;
		if (GamepadControlActive)
		{
			num3 = gamepad.throttle;
		}
		float num4 = Mathf.Clamp01(Mathf.Abs(num3));
		if (RumbleWheelGrounded(frontGroundedTransform) || RumbleWheelGrounded(backGroundedTransform))
		{
			rumbleGroundedTimer = 0.06f;
		}
		float num5 = ((rumbleGroundedTimer > 0f) ? num2 : 0f);
		if (rumbleGroundedTimer > 0f)
		{
			rumbleGroundedTimer = Mathf.Max(0f, rumbleGroundedTimer - Time.deltaTime);
		}
		rumbleEnginePhase = Mathf.Repeat(rumbleEnginePhase + Mathf.Lerp(8f, 18f, num) * Time.deltaTime * MathF.PI * 2f, MathF.PI * 2f);
		rumbleTravel = Mathf.Repeat(rumbleTravel + magnitude * Time.deltaTime, 1000f);
		float num6 = 0.85f + Mathf.Sin(rumbleEnginePhase) * 0.15f;
		float num7 = (num2 * Mathf.Lerp(0.3f, 1f, num) * 0.12f + num4 * 0.045f) * num6;
		float num8 = num5 * num * 0.035f * Mathf.Lerp(0.4f, 1f, Mathf.PerlinNoise(rumbleTravel * 1.5f, 0f));
		float value = Mathf.Abs(Vector3.Dot(lhs, base.transform.right));
		float value2 = Mathf.Abs(Vector3.Dot(vector2, base.transform.up)) * magnitude;
		float num9 = Mathf.Max(Mathf.InverseLerp(2f, 25f, value2) * 0.35f, Mathf.InverseLerp(0.75f, 6f, value));
		if (isDrifting)
		{
			num9 = Mathf.Max(num9, Mathf.Lerp(0.35f, 1f, (float)driftBoostLevel / 3f));
		}
		float num10 = num5 * num9 * 0.18f * (0.75f + 0.25f * Mathf.Sin(rumbleEnginePhase * 0.5f));
		float num11 = 0f;
		if (Vector3.Dot(lhs, base.transform.forward) * num3 < -0.5f)
		{
			num11 = num5 * num4 * 0.14f;
		}
		float magnitude2 = Vector3.ProjectOnPlane(vector2, base.transform.up).magnitude;
		float num12 = num5 * Mathf.InverseLerp(0.5f, 4f, magnitude2) * 0.07f;
		float target = Mathf.Min(0.24f, num7 + num11 * 0.6f + num12);
		float target2 = Mathf.Min(0.35f, num7 * 0.3f + num8 + num10 + num11 + num12);
		rumbleLowPower = Mathf.MoveTowards(rumbleLowPower, target, 1.5f * Time.deltaTime);
		rumbleHighPower = Mathf.MoveTowards(rumbleHighPower, target2, 3f * Time.deltaTime);
		InputManager.instance.GamepadRumbleContinuous(rumbleLowPower, rumbleHighPower);
	}

	private bool RumbleWheelGrounded(Transform _wheel)
	{
		if (!_wheel)
		{
			return false;
		}
		float maxDistance = Mathf.Abs(_wheel.localScale.y) + 0.5f;
		int num = Physics.RaycastNonAlloc(_wheel.position, -base.transform.up, rumbleGroundHits, maxDistance, layerMaskGroundCheck, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < num; i++)
		{
			RaycastHit raycastHit = rumbleGroundHits[i];
			if (!raycastHit.transform.IsChildOf(base.transform) && Vector3.Angle(raycastHit.normal, base.transform.up) <= maxGroundedAngle)
			{
				return true;
			}
		}
		return false;
	}

	private PlayerAvatar LocalRiderGet()
	{
		for (int i = 0; i < seats.Length; i++)
		{
			VehicleSeat vehicleSeat = seats[i];
			PlayerAvatar seatedPlayer = vehicleSeat.seatedPlayer;
			if ((bool)seatedPlayer && seatedPlayer.isLocal && !seatedPlayer.isDisabled && !seatedPlayer.deadSet && (vehicleSeat.reachedFirstMount || !vehicleSeat.firstMountTransform) && !(vehicleSeat.mountFinishTimer > 0f))
			{
				return seatedPlayer;
			}
		}
		return null;
	}

	private void RiderCameraShake(float _shake, float _impact, float _time)
	{
		if ((bool)LocalRiderGet())
		{
			GameDirector.instance.CameraShake.Shake(_shake, _time);
			GameDirector.instance.CameraImpact.Shake(_impact, _time);
		}
	}

	[PunRPC]
	private void TakeoffCameraShakeRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			RiderCameraShake(1f, 2f, 0.08f);
		}
	}

	[PunRPC]
	private void LandingCameraShakeRPC(float _speed, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && float.IsFinite(_speed))
		{
			float t = Mathf.InverseLerp(4f, 25f, _speed);
			float strength = Mathf.Lerp(0.3f, 2.5f, t);
			float strength2 = Mathf.Lerp(0.6f, 5f, t);
			wobbleImpactSound.Play(meshTransform, soundEffectVolume);
			GameDirector.instance.CameraShake.ShakeDistance(strength, 3f, 8f, base.transform.position, 0.12f);
			GameDirector.instance.CameraImpact.ShakeDistance(strength2, 3f, 8f, base.transform.position, 0.08f);
		}
	}

	private void TriggerFallDamageLanding()
	{
		TumbleVehicle(fallDamageTumbleDuration);
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("FallDamageLandingRPC", RpcTarget.All);
		}
		else
		{
			FallDamageLandingEffects();
		}
	}

	[PunRPC]
	private void FallDamageLandingRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			FallDamageLandingEffects();
		}
	}

	private void FallDamageLandingEffects()
	{
		Vector3 position = base.transform.position;
		if ((bool)fallDamageParticles)
		{
			fallDamageParticles.Play(withChildren: true);
		}
		fallDamageSound.Play(position, soundEffectVolume);
		entityHitSoundBigGlobal.Play(position, soundEffectVolume);
		impactSoundBig.Play(position, soundEffectVolume);
		GameDirector.instance.CameraShake.ShakeDistance(3.2f, 3f, 12f, position, 0.3f);
		GameDirector.instance.CameraImpact.ShakeDistance(6.4f, 3f, 12f, position, 0.3f);
		if ((bool)fallDamageHurtCollider)
		{
			SetupHurtColliderIgnoreList(fallDamageHurtCollider);
			fallDamageHurtCollider.gameObject.SetActive(value: true);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			ApplyEnemyHitDurabilityLoss(mediumImpactDurabilityLoss);
		}
	}

	private void NosediveLandingEffects(bool _heavy)
	{
		Vector3 position = meshTransform.position;
		float num = (_heavy ? 3f : 1.5f);
		wobbleDirection = base.transform.forward;
		wobblePositionSpringVelocity += num * wobblePositionStrength * 0.5f * 60f;
		wobblePositionSpringVelocity = Mathf.Clamp(wobblePositionSpringVelocity, (0f - wobblePositionMax) * 30f, wobblePositionMax * 30f);
		wobbleRotationSpringVelocity += num * wobbleRotationStrength * 60f;
		wobbleRotationSpringVelocity = Mathf.Clamp(wobbleRotationSpringVelocity, (0f - wobbleRotationMax) * 30f, wobbleRotationMax * 30f);
		wobbleCooldownTimer = Mathf.Max(wobbleCooldownTimer, 0.5f);
		if (_heavy)
		{
			sparkEndSound.Play(position, soundEffectVolume);
			nosediveSoundHeavy.Play(position, soundEffectVolume);
			if ((bool)nosediveParticlesHeavy)
			{
				nosediveParticlesHeavy.Play(withChildren: true);
			}
			GameDirector.instance.CameraShake.ShakeDistance(3.2f, 3f, 12f, position, 0.3f);
			GameDirector.instance.CameraImpact.ShakeDistance(6.4f, 3f, 12f, position, 0.3f);
			TriggerImpactShake(ImpactType.Big);
		}
		else
		{
			sparkEndSound.Play(position, 0.3f * soundEffectVolume);
			nosediveSound.Play(position, soundEffectVolume);
			if ((bool)nosediveParticles)
			{
				nosediveParticles.Play(withChildren: true);
			}
			GameDirector.instance.CameraShake.ShakeDistance(1.2f, 3f, 8f, position, 0.2f);
			GameDirector.instance.CameraImpact.ShakeDistance(2.4f, 3f, 8f, position, 0.2f);
			TriggerImpactShake(ImpactType.Medium);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			VehicleAddTorque(-base.transform.right * 15f, ForceMode.Impulse);
		}
	}

	[PunRPC]
	private void NosediveLandingEffectsRPC(bool _heavy, PhotonMessageInfo _info)
	{
		if (SemiFunc.OwnerOnlyRPC(_info, photonView))
		{
			NosediveLandingEffects(_heavy);
		}
	}

	private void DeparentMesh()
	{
		if ((bool)meshTransform && !meshDeparented)
		{
			meshPreviousPosition = meshOriginalParent.position;
			meshPreviousRotation = meshOriginalParent.rotation;
			meshTransform.SetParent(null, worldPositionStays: true);
			meshDeparented = true;
		}
	}

	private void ReparentMesh()
	{
		if ((bool)meshTransform && meshDeparented)
		{
			meshTransform.SetParent(meshOriginalParent, worldPositionStays: true);
			meshTransform.localPosition = meshOriginalLocalPosition;
			meshTransform.localRotation = meshOriginalLocalRotation;
			meshDeparented = false;
		}
	}

	private void CalculateMeshVelocity()
	{
		if (!meshOriginalParent)
		{
			return;
		}
		Vector3 position = meshOriginalParent.position;
		Quaternion rotation = meshOriginalParent.rotation;
		if (Time.deltaTime > 0f)
		{
			meshCalculatedVelocity = (position - meshPreviousPosition) / Time.deltaTime;
			(rotation * Quaternion.Inverse(meshPreviousRotation)).ToAngleAxis(out var angle, out var axis);
			if (angle > 180f)
			{
				angle -= 360f;
			}
			meshCalculatedAngularVelocity = axis * (angle * (MathF.PI / 180f) / Time.deltaTime);
		}
		meshPreviousPosition = position;
		meshPreviousRotation = rotation;
	}

	private void UpdateMeshWobble()
	{
		int num = Mathf.CeilToInt(Time.deltaTime / 0.02f);
		if (num < 1)
		{
			num = 1;
		}
		float num2 = Time.deltaTime / (float)num;
		if (wobbleCooldownTimer > 0f)
		{
			wobbleCooldownTimer -= Time.deltaTime;
		}
		Vector3 vector = (fakeVelocities ? fakeVelocities.velocity : Vector3.zero);
		bool flag = vector.y > -0.5f && wobblePreviousFakeVelocity.y < 0f - wobbleMinVelocity;
		Vector3 vector2 = wobblePreviousFakeVelocity;
		vector2.y = 0f;
		Vector3 vector3 = vector;
		vector3.y = 0f;
		float num3 = vector2.magnitude - vector3.magnitude;
		bool flag2 = num3 >= wobbleMinDeceleration && vector2.magnitude >= wobbleMinVelocity;
		if (SemiFunc.IsMasterClientOrSingleplayer() && wobbleCooldownTimer <= 0f && (flag2 | flag))
		{
			float num4;
			if (flag2)
			{
				wobbleDirection = vector2.normalized;
				num4 = Mathf.InverseLerp(wobbleMinDeceleration, wobbleMaxDeceleration, num3);
			}
			else
			{
				wobbleDirection = -base.transform.up;
				float value = Mathf.Abs(wobblePreviousFakeVelocity.y) - Mathf.Abs(vector.y);
				num4 = Mathf.InverseLerp(wobbleMinDeceleration, wobbleMaxDeceleration, value);
			}
			if (num4 < wobbleForceDeadzone)
			{
				num4 = 0f;
			}
			if (num4 > 0f)
			{
				ApplyWobbleTrigger(num4, wobbleDirection);
				if (SemiFunc.IsMultiplayer())
				{
					photonView.RPC("WobbleTriggerRPC", RpcTarget.Others, num4, wobbleDirection);
				}
			}
		}
		wobblePreviousFakeVelocity = vector;
		for (int i = 0; i < num; i++)
		{
			float num5 = 0f - wobblePositionOffset;
			wobblePositionSpringVelocity += (num5 * wobbleSpringStiffness - wobblePositionSpringVelocity * wobbleSpringDamping) * num2;
			wobblePositionOffset += wobblePositionSpringVelocity * num2;
			wobblePositionOffset = Mathf.Clamp(wobblePositionOffset, 0f - wobblePositionMax, wobblePositionMax);
			if (wobblePositionOffset >= wobblePositionMax && wobblePositionSpringVelocity > 0f)
			{
				wobblePositionSpringVelocity = 0f;
			}
			if (wobblePositionOffset <= 0f - wobblePositionMax && wobblePositionSpringVelocity < 0f)
			{
				wobblePositionSpringVelocity = 0f;
			}
			float num6 = 0f - wobbleRotationOffset;
			wobbleRotationSpringVelocity += (num6 * wobbleSpringStiffness - wobbleRotationSpringVelocity * wobbleSpringDamping) * num2;
			wobbleRotationOffset += wobbleRotationSpringVelocity * num2;
			wobbleRotationOffset = Mathf.Clamp(wobbleRotationOffset, 0f - wobbleRotationMax, wobbleRotationMax);
			if (wobbleRotationOffset >= wobbleRotationMax && wobbleRotationSpringVelocity > 0f)
			{
				wobbleRotationSpringVelocity = 0f;
			}
			if (wobbleRotationOffset <= 0f - wobbleRotationMax && wobbleRotationSpringVelocity < 0f)
			{
				wobbleRotationSpringVelocity = 0f;
			}
		}
		float num7 = wobblePositionMax * 0.5f;
		float num8 = wobbleRotationMax * 0.5f;
		wobblePositionOffset = Mathf.Clamp(wobblePositionOffset, previousWobblePositionOffset - num7, previousWobblePositionOffset + num7);
		wobbleRotationOffset = Mathf.Clamp(wobbleRotationOffset, previousWobbleRotationOffset - num8, previousWobbleRotationOffset + num8);
		previousWobblePositionOffset = wobblePositionOffset;
		previousWobbleRotationOffset = wobbleRotationOffset;
		if (Mathf.Abs(wobblePositionOffset) < 0.001f && Mathf.Abs(wobblePositionSpringVelocity) < 0.1f)
		{
			wobblePositionOffset = 0f;
			wobblePositionSpringVelocity = 0f;
		}
		if (Mathf.Abs(wobbleRotationOffset) < 0.01f && Mathf.Abs(wobbleRotationSpringVelocity) < 0.1f)
		{
			wobbleRotationOffset = 0f;
			wobbleRotationSpringVelocity = 0f;
		}
		if (wobbleDirectionSmoothed == Vector3.zero)
		{
			wobbleDirectionSmoothed = wobbleDirection;
		}
		else
		{
			wobbleDirectionSmoothed = Vector3.Lerp(wobbleDirectionSmoothed, wobbleDirection, 1f - Mathf.Exp(-10f * Time.deltaTime));
		}
	}

	private void ApplyWobbleTrigger(float _force, Vector3 _direction)
	{
		wobbleDirection = _direction;
		wobblePositionSpringVelocity += _force * wobblePositionStrength * 0.5f * 60f;
		wobblePositionSpringVelocity = Mathf.Clamp(wobblePositionSpringVelocity, (0f - wobblePositionMax) * 30f, wobblePositionMax * 30f);
		wobbleRotationSpringVelocity += _force * wobbleRotationStrength * 60f;
		wobbleRotationSpringVelocity = Mathf.Clamp(wobbleRotationSpringVelocity, (0f - wobbleRotationMax) * 30f, wobbleRotationMax * 30f);
		meshRotationXVelocity = 0f;
		wobbleCooldownTimer = wobbleCooldown;
		wobbleImpactSound.Play(meshTransform, soundEffectVolume * _force);
	}

	[PunRPC]
	private void WobbleTriggerRPC(float _force, Vector3 _direction, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			ApplyWobbleTrigger(_force, _direction);
		}
	}

	private void UpdateDriftRumble()
	{
		float target = (isDrifting ? 1f : 0f);
		driftRumbleIntensity = Mathf.MoveTowards(driftRumbleIntensity, target, Time.deltaTime / 0.15f);
		if (driftRumbleIntensity <= 0f)
		{
			driftRumblePositionOffset = 0f;
			driftRumbleRotationOffset = 0f;
			return;
		}
		float num = Mathf.Lerp(1f, driftRumbleBoostMultiplier, (float)driftBoostLevel / 3f);
		float num2 = Time.time * driftRumbleSpeed;
		float num3 = (Mathf.PerlinNoise(num2, 0f) - 0.5f) * 2f + (Mathf.PerlinNoise(num2 * 2.7f, 5f) - 0.5f);
		float num4 = (Mathf.PerlinNoise(0f, num2) - 0.5f) * 2f + (Mathf.PerlinNoise(10f, num2 * 2.3f) - 0.5f);
		driftRumblePositionOffset = num3 * driftRumblePositionStrength * driftRumbleIntensity * num;
		driftRumbleRotationOffset = num4 * driftRumbleRotationStrength * driftRumbleIntensity * num;
	}

	private void UpdateImpactShake()
	{
		if (impactShakeIntensity <= 0.001f)
		{
			impactShakePositionOffset = Vector3.zero;
			impactShakeRotationOffset = Vector3.zero;
			impactShakeIntensity = 0f;
		}
		else
		{
			impactShakePositionOffset = UnityEngine.Random.insideUnitSphere * impactShakeIntensity * impactShakePositionStrength;
			impactShakeRotationOffset = UnityEngine.Random.insideUnitSphere * impactShakeIntensity * impactShakeRotationStrength;
			impactShakeIntensity *= Mathf.Exp((0f - impactShakeDecayRate) * Time.deltaTime);
		}
	}

	private void TriggerImpactShake(ImpactType _impactType)
	{
		float num = _impactType switch
		{
			ImpactType.Small => impactShakeSmallIntensity, 
			ImpactType.Medium => impactShakeMediumIntensity, 
			ImpactType.Big => impactShakeBigIntensity, 
			_ => 0f, 
		};
		if (!(num <= impactShakeIntensity))
		{
			impactShakeIntensity = num;
			impactShakeDecaySpeed = impactShakeDecayRate;
		}
	}

	private void LocalMeshUpdate()
	{
		if (!meshTransform)
		{
			return;
		}
		if (meshDeparented)
		{
			meshTransform.position -= impactShakePositionOffset + sparkImpactShakePositionOffset;
			meshTransform.rotation *= Quaternion.Inverse(Quaternion.Euler(impactShakeRotationOffset + sparkImpactShakeRotationOffset));
			meshTransform.position -= nonLocalMeshPositionApplied;
			meshTransform.rotation *= Quaternion.Inverse(nonLocalMeshRotationApplied);
		}
		else
		{
			meshTransform.localPosition = meshOriginalLocalPosition;
			meshTransform.localRotation = meshOriginalLocalRotation;
		}
		nonLocalMeshPositionApplied = Vector3.zero;
		nonLocalMeshRotationApplied = Quaternion.identity;
		CalculateMeshVelocity();
		localSeatIndex = -1;
		for (int i = 0; i < seats.Length; i++)
		{
			VehicleSeat vehicleSeat = seats[i];
			PlayerAvatar seatedPlayer = vehicleSeat.seatedPlayer;
			if (PlayerPhysicsReady(seatedPlayer) && seatedPlayer.isLocal && (bool)seatedPlayer.localCamera && (bool)vehicleSeat.seatTransform)
			{
				localSeatIndex = i;
				break;
			}
		}
		UpdateMeshWobble();
		UpdateDriftRumble();
		if (cameraLookForwardOverrideTimer > 0f)
		{
			cameraLookForwardOverrideTimer -= Time.deltaTime;
		}
		if (localSeatIndex >= 0)
		{
			VehicleSeat vehicleSeat2 = seats[localSeatIndex];
			PlayerAvatar seatedPlayer2 = vehicleSeat2.seatedPlayer;
			if (Vector3.Distance(seatedPlayer2.tumble.rb.position, vehicleSeat2.seatTransform.position) < 2f)
			{
				if (!meshDeparented)
				{
					DeparentMesh();
				}
				if (localMeshFollowResetPending)
				{
					Vector3 position = meshOriginalParent.TransformPoint(meshOriginalLocalPosition);
					Quaternion rotation = base.transform.rotation * meshOriginalLocalRotation;
					meshTransform.position = position;
					meshTransform.rotation = rotation;
					smoothedCameraOffset = Vector3.zero;
					smoothedCameraOffsetVelocity = Vector3.zero;
					smoothedCameraOffsetInitialized = false;
					forwardClampExcess = 0f;
					forwardClampExcessVelocity = 0f;
					previousFrameOffset = Vector3.zero;
					previousFrameOffsetValid = false;
					offsetBufferCount = 0;
					offsetBufferIndex = 0;
					smoothedTargetRotation = rotation;
					smoothedTargetRotationValid = false;
					meshRotationXVelocity = 0f;
					meshRotationYVelocity = 0f;
					meshRotationZVelocity = 0f;
					meshTiltPushCurrent = 0f;
					meshTiltPushVelocity = 0f;
					meshDriftPushCurrent = 0f;
					meshDriftPushVelocity = 0f;
					meshDriftHorizontalPushCurrent = 0f;
					meshDriftHorizontalPushVelocity = 0f;
					meshDriftForwardPushCurrent = 0f;
					meshDriftForwardPushVelocity = 0f;
					meshDriftYRotationCurrent = 0f;
					meshDriftYRotationVelocity = 0f;
					meshUptiltCurrentForward = 0f;
					meshUptiltForwardVelocity = 0f;
					meshUptiltCurrentDown = 0f;
					meshUptiltDownVelocity = 0f;
					meshAppliedBaseOffsetX = 0f;
					meshAppliedBaseOffsetY = 0f;
					driftMeshOffsetBlend = 0f;
					localMeshFollowResetPending = false;
				}
				Vector3 position2 = seatedPlayer2.localCamera.GetOverrideTransform().position;
				Vector3 vector = meshOriginalParent.TransformPoint(meshOriginalLocalPosition) - position2;
				Vector3 forward = seatedPlayer2.localCamera.GetOverrideTransform().forward;
				forward.y = 0f;
				forward.Normalize();
				float num = Vector3.Dot(vector, forward);
				float target = Mathf.Max(0f, num - meshMaxForwardOffset);
				forwardClampExcess = Mathf.SmoothDamp(forwardClampExcess, target, ref forwardClampExcessVelocity, 0.02f, float.PositiveInfinity, Time.smoothDeltaTime);
				if (forwardClampExcess > 0.001f)
				{
					vector -= forward * forwardClampExcess;
				}
				Vector3 vector2 = vector;
				if (!previousFrameOffsetValid)
				{
					previousFrameOffset = vector;
					previousFrameOffsetValid = true;
					for (int j = 0; j < offsetBuffer.Length; j++)
					{
						offsetBuffer[j] = vector;
					}
					offsetBufferCount = offsetBuffer.Length;
					offsetBufferIndex = 0;
				}
				else
				{
					float t = 1f - Mathf.Exp(-60f * Time.smoothDeltaTime);
					Vector3 vector3 = Vector3.Lerp(previousFrameOffset, vector, t);
					Vector3 vector4 = vector3 - previousFrameOffset;
					float num2 = 0.15f;
					if (vector4.sqrMagnitude > num2 * num2)
					{
						vector3 = previousFrameOffset + vector4.normalized * num2;
					}
					previousFrameOffset = vector3;
					offsetBuffer[offsetBufferIndex] = previousFrameOffset;
					offsetBufferIndex = (offsetBufferIndex + 1) % offsetBuffer.Length;
					if (offsetBufferCount < offsetBuffer.Length)
					{
						offsetBufferCount++;
					}
					Vector3 zero = Vector3.zero;
					for (int k = 0; k < offsetBufferCount; k++)
					{
						zero += offsetBuffer[k];
					}
					vector2 = zero / offsetBufferCount;
				}
				if (Vector3.Distance(meshTransform.position, position2 + vector2) > meshTeleportDistance)
				{
					smoothedCameraOffset = vector2;
					smoothedCameraOffsetVelocity = Vector3.zero;
					forwardClampExcess = 0f;
					forwardClampExcessVelocity = 0f;
					previousFrameOffset = vector;
					for (int l = 0; l < offsetBuffer.Length; l++)
					{
						offsetBuffer[l] = vector;
					}
					offsetBufferCount = offsetBuffer.Length;
					offsetBufferIndex = 0;
					smoothedTargetRotation = base.transform.rotation * meshOriginalLocalRotation;
					smoothedTargetRotationValid = true;
					meshRotationXVelocity = 0f;
					meshRotationYVelocity = 0f;
					meshRotationZVelocity = 0f;
					smoothedCameraOffsetInitialized = true;
				}
				if (!smoothedCameraOffsetInitialized)
				{
					smoothedCameraOffset = vector2;
					smoothedCameraOffsetVelocity = Vector3.zero;
					meshRotationXVelocity = 0f;
					meshRotationYVelocity = 0f;
					meshRotationZVelocity = 0f;
					smoothedCameraOffsetInitialized = true;
				}
				else
				{
					float num3 = ((driftBoostActiveTimer > 0f) ? (meshOffsetSmoothTime * 0.5f) : meshOffsetSmoothTime);
					float num4 = Mathf.Clamp01(Mathf.Abs(base.transform.forward.y) / 0.7f);
					float num5 = Mathf.Clamp01(rb.linearVelocity.magnitude / 10f);
					num3 = Mathf.Lerp(num3, Time.smoothDeltaTime * 2f, num4 * num5);
					smoothedCameraOffset = Vector3.SmoothDamp(smoothedCameraOffset, vector2, ref smoothedCameraOffsetVelocity, num3, float.PositiveInfinity, Time.smoothDeltaTime);
					Vector3 vector5 = vector2 - smoothedCameraOffset;
					if (vector5.sqrMagnitude > 0.0001f)
					{
						Vector3 normalized = vector5.normalized;
						float num6 = Vector3.Dot(smoothedCameraOffsetVelocity, normalized);
						Vector3 vector6 = smoothedCameraOffsetVelocity - num6 * normalized;
						float num7 = 1f - Mathf.Exp(-8f * Time.smoothDeltaTime);
						smoothedCameraOffsetVelocity = num6 * normalized + vector6 * (1f - num7);
					}
					float num8 = 1f - Mathf.Exp(-4f * Time.smoothDeltaTime);
					smoothedCameraOffsetVelocity *= 1f - num8 * 0.3f;
				}
				float target2 = Mathf.Clamp01(Mathf.Abs(base.transform.forward.y) / 0.94f);
				meshTiltPushCurrent = Mathf.SmoothDamp(meshTiltPushCurrent, target2, ref meshTiltPushVelocity, meshTiltPushSmoothTime);
				Vector3 vector7 = -meshTransform.up * meshTiltPushCurrent * meshTiltPushDistance;
				float t2 = driftLowSpeedEaseProgress * driftLowSpeedEaseProgress * (3f - 2f * driftLowSpeedEaseProgress);
				float num9 = Mathf.Lerp(0f, 1f, t2);
				driftMeshOffsetBlend = Mathf.MoveTowards(driftMeshOffsetBlend, isDrifting ? 1f : 0f, Time.deltaTime / 0.2f);
				float num10 = driftMeshOffsetBlend * driftMeshOffsetBlend * (3f - 2f * driftMeshOffsetBlend);
				float t3 = Mathf.Clamp01(new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).magnitude / (maxForwardSpeed + hyperMaxSpeed));
				float num11 = Mathf.Lerp(0.1f, 1f, t3);
				float num12 = num9 * num10 * num11;
				float num13 = driftDirection;
				if (!SemiFunc.IsMasterClientOrSingleplayer() && currentDriver != null)
				{
					float controlInputX = ControlInputX;
					if (Mathf.Abs(controlInputX) > 0.1f)
					{
						num13 = Mathf.Sign(controlInputX);
					}
				}
				float target3 = driftCurrentMeshDownOffset * num12;
				meshDriftPushCurrent = Mathf.SmoothDamp(meshDriftPushCurrent, target3, ref meshDriftPushVelocity, 0.03f);
				Vector3 vector8 = -meshTransform.up * meshDriftPushCurrent;
				float target4 = driftCurrentMeshHorizontalOffset * num12 * (0f - num13);
				meshDriftHorizontalPushCurrent = Mathf.SmoothDamp(meshDriftHorizontalPushCurrent, target4, ref meshDriftHorizontalPushVelocity, 0.03f);
				Vector3 right = seatedPlayer2.localCamera.GetOverrideTransform().right;
				right.y = 0f;
				right.Normalize();
				Vector3 vector9 = right * meshDriftHorizontalPushCurrent;
				float target5 = driftCurrentMeshForwardOffset * num12;
				meshDriftForwardPushCurrent = Mathf.SmoothDamp(meshDriftForwardPushCurrent, target5, ref meshDriftForwardPushVelocity, 0.03f);
				Vector3 forward2 = seatedPlayer2.localCamera.GetOverrideTransform().forward;
				forward2.y = 0f;
				forward2.Normalize();
				Vector3 vector10 = forward2 * meshDriftForwardPushCurrent;
				float target6 = driftCurrentMeshYRotationOffset * num12 * (0f - num13);
				meshDriftYRotationCurrent = Mathf.SmoothDamp(meshDriftYRotationCurrent, target6, ref meshDriftYRotationVelocity, 0.03f);
				Vector3 vector11 = wobbleDirectionSmoothed * wobblePositionOffset + -meshTransform.up * driftRumblePositionOffset + meshTransform.right * sparkShakePositionOffset;
				Vector3 vector12 = position2 + smoothedCameraOffset + vector7 + vector8 + vector9 + vector10;
				float num14 = Vector3.Dot(vector12 - position2, forward);
				if (num14 > meshMaxForwardOffset)
				{
					vector12 -= forward * (num14 - meshMaxForwardOffset);
				}
				float num15 = Mathf.Clamp01(Mathf.Abs(base.transform.forward.y) / 0.7071f);
				meshUptiltCurrentForward = Mathf.SmoothDamp(meshUptiltCurrentForward, num15 * meshUptiltForwardOffset, ref meshUptiltForwardVelocity, meshTiltPushSmoothTime);
				meshUptiltCurrentDown = Mathf.SmoothDamp(meshUptiltCurrentDown, num15 * meshUptiltDownOffset, ref meshUptiltDownVelocity, meshTiltPushSmoothTime);
				vector12 += forward * meshUptiltCurrentForward - Vector3.up * meshUptiltCurrentDown;
				vector12 += vector11;
				Quaternion quaternion = base.transform.rotation * meshOriginalLocalRotation;
				if (!smoothedTargetRotationValid)
				{
					smoothedTargetRotation = quaternion;
					smoothedTargetRotationValid = true;
				}
				else
				{
					float t4 = 1f - Mathf.Exp(-15f * Time.smoothDeltaTime);
					smoothedTargetRotation = Quaternion.Slerp(smoothedTargetRotation, quaternion, t4);
				}
				Quaternion quaternion2 = smoothedTargetRotation;
				Vector3 eulerAngles = meshTransform.rotation.eulerAngles;
				eulerAngles.x -= meshAppliedBaseOffsetX;
				eulerAngles.y -= meshAppliedBaseOffsetY;
				Vector3 eulerAngles2 = quaternion2.eulerAngles;
				float t5 = 1f - Mathf.Exp(-120f * Time.smoothDeltaTime);
				float num16 = Mathf.LerpAngle(eulerAngles.x, eulerAngles2.x, t5);
				float num17 = Mathf.LerpAngle(eulerAngles.y, eulerAngles2.y, t5);
				float z = Mathf.LerpAngle(eulerAngles.z, eulerAngles2.z, t5);
				meshAppliedBaseOffsetX = driftRumbleRotationOffset + sparkShakeRotationOffset;
				meshAppliedBaseOffsetY = meshDriftYRotationCurrent;
				meshTransform.position = vector12;
				Quaternion quaternion3 = Quaternion.Euler(num16 + meshAppliedBaseOffsetX, num17 + meshAppliedBaseOffsetY, z);
				meshTransform.rotation = quaternion3 * Quaternion.AngleAxis(wobbleRotationOffset, Vector3.right);
			}
			else
			{
				smoothedCameraOffsetInitialized = false;
				previousFrameOffsetValid = false;
				smoothedTargetRotationValid = false;
				localMeshFollowResetPending = true;
				bool num18 = meshDeparented;
				if (!meshDeparented)
				{
					DeparentMesh();
				}
				Vector3 position3 = meshOriginalParent.TransformPoint(meshOriginalLocalPosition);
				Quaternion rotation2 = meshOriginalParent.rotation * meshOriginalLocalRotation;
				if (num18)
				{
					meshTransform.position = Vector3.Lerp(meshTransform.position, position3, 1f - Mathf.Exp((0f - meshDismountSpeed) * Time.deltaTime));
					meshTransform.rotation = Quaternion.Slerp(meshTransform.rotation, rotation2, 1f - Mathf.Exp(-5f * Time.deltaTime));
				}
				else
				{
					meshTransform.position = position3;
					meshTransform.rotation = rotation2;
				}
			}
			if ((bool)ArenaRace.instance && seatedPlayer2.isLocal)
			{
				seatedPlayer2.physGrabber.OverrideAlwaysGrabbable(0.5f);
			}
		}
		else
		{
			smoothedCameraOffsetInitialized = false;
			previousFrameOffsetValid = false;
			smoothedTargetRotationValid = false;
			localMeshFollowResetPending = true;
			if (meshDeparented && !HasNonLocalSeatedPlayer())
			{
				Vector3 vector13 = meshOriginalParent.TransformPoint(meshOriginalLocalPosition);
				Quaternion quaternion4 = meshOriginalParent.rotation * meshOriginalLocalRotation;
				float num19 = Vector3.Distance(meshTransform.position, vector13);
				meshTransform.position = Vector3.Lerp(meshTransform.position, vector13, 1f - Mathf.Exp((0f - meshDismountSpeed) * Time.deltaTime));
				meshTransform.rotation = Quaternion.Slerp(meshTransform.rotation, quaternion4, 1f - Mathf.Exp(-5f * Time.deltaTime));
				float num20 = Quaternion.Angle(meshTransform.rotation, quaternion4);
				if (num19 < 0.01f && num20 < 1f)
				{
					ReparentMesh();
				}
			}
		}
		UpdateImpactShake();
		UpdateSparkImpactShake();
		if ((bool)meshTransform && (impactShakeIntensity > 0f || sparkImpactShakeIntensity > 0f))
		{
			meshTransform.position += impactShakePositionOffset + sparkImpactShakePositionOffset;
			meshTransform.rotation *= Quaternion.Euler(impactShakeRotationOffset + sparkImpactShakeRotationOffset);
		}
		if (localSeatIndex < 0 && (bool)meshTransform)
		{
			nonLocalMeshPositionApplied = wobbleDirectionSmoothed * wobblePositionOffset + meshTransform.right * sparkShakePositionOffset;
			nonLocalMeshRotationApplied = Quaternion.Euler(wobbleRotationOffset + sparkShakeRotationOffset, 0f, 0f);
			meshTransform.position += nonLocalMeshPositionApplied;
			meshTransform.rotation *= nonLocalMeshRotationApplied;
		}
		if (!meshTransform)
		{
			return;
		}
		meshVisualPositionOffset = wobbleDirectionSmoothed * wobblePositionOffset + meshTransform.right * sparkShakePositionOffset + impactShakePositionOffset + sparkImpactShakePositionOffset;
		meshVisualRotationEulerOffset = new Vector3(wobbleRotationOffset + sparkShakeRotationOffset, 0f, 0f) + impactShakeRotationOffset + sparkImpactShakeRotationOffset;
		Quaternion quaternion5 = Quaternion.Euler(meshVisualRotationEulerOffset);
		Quaternion rotationOffset = base.transform.rotation * quaternion5 * Quaternion.Inverse(base.transform.rotation);
		for (int m = 0; m < seats.Length; m++)
		{
			if (seats[m].seatedPlayer != null)
			{
				seats[m].seatedPlayer.playerAvatarVisuals.MountOffsetOverride(meshVisualPositionOffset, rotationOffset, base.transform.position);
			}
		}
	}

	private bool HasNonLocalSeatedPlayer()
	{
		if (seats == null)
		{
			return false;
		}
		for (int i = 0; i < seats.Length; i++)
		{
			if (seats[i].seatedPlayer != null && !seats[i].seatedPlayer.isLocal)
			{
				return true;
			}
		}
		return false;
	}

	private void NonLocalMeshPredictionReset()
	{
		nonLocalMeshPredictionInitialized = false;
		nonLocalSmoothedVelocityInitialized = false;
	}

	private void NonLocalMeshPredictionWallClamp(Vector3 _actualMeshPos)
	{
		Vector3 vector = nonLocalPredictedMeshWorldPosition - _actualMeshPos;
		float magnitude = vector.magnitude;
		if (magnitude < 0.02f)
		{
			return;
		}
		Vector3 vector2 = vector / magnitude;
		RaycastHit[] array = rb.SweepTestAll(vector2, magnitude, QueryTriggerInteraction.Ignore);
		float num = float.MaxValue;
		RaycastHit[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			RaycastHit raycastHit = array2[i];
			if (!(raycastHit.distance <= 0f) && raycastHit.collider.gameObject.layer == nonLocalMeshPredictionWallLayer)
			{
				bool num2 = raycastHit.normal.y > 0.6f;
				bool flag = Vector3.Dot(vector2, raycastHit.normal) < -0.5f;
				if ((!num2 || flag) && raycastHit.distance < num)
				{
					num = raycastHit.distance;
				}
			}
		}
		if (num < magnitude)
		{
			nonLocalPredictedMeshWorldPosition = _actualMeshPos + vector2 * Mathf.Max(0f, num - 0.05f);
		}
	}

	private void NetworkExtrapolateTick()
	{
		if (!networkRigidbodyExtrapolate || SemiFunc.IsMasterClientOrSingleplayer() || !nonLocalPhotonTransformView)
		{
			return;
		}
		nonLocalPhotonTransformView.OverrideExtrapolate(nonLocalMeshPredictionMaxExtrapolation);
		for (int i = 0; i < seats.Length; i++)
		{
			PlayerAvatar seatedPlayer = seats[i].seatedPlayer;
			if (PlayerPhysicsReady(seatedPlayer) && (bool)seatedPlayer.tumble.physGrabObject && (bool)seatedPlayer.tumble.physGrabObject.photonTransformView)
			{
				seatedPlayer.tumble.physGrabObject.photonTransformView.OverrideExtrapolate(nonLocalMeshPredictionMaxExtrapolation);
			}
		}
	}

	private void NonLocalMeshPredictionLookaheadTargetGet(Vector3 _actualMeshPosition, Quaternion _actualMeshRotation, out Vector3 _targetPosition, out Quaternion _targetRotation, out Vector3 _linearVelocity, out Vector3 _angularVelocity)
	{
		Vector3 velocity = fakeVelocities.velocity;
		Vector3 angularVelocity = fakeVelocities.angularVelocity;
		if (!nonLocalSmoothedVelocityInitialized)
		{
			nonLocalSmoothedLinearVelocity = velocity;
			nonLocalSmoothedAngularVelocity = angularVelocity;
			nonLocalSmoothedVelocityInitialized = true;
		}
		else
		{
			float t = 1f - Mathf.Exp((0f - Time.smoothDeltaTime) / Mathf.Max(0.001f, nonLocalMeshPredictionVelocitySmoothTime));
			nonLocalSmoothedLinearVelocity = Vector3.Lerp(nonLocalSmoothedLinearVelocity, velocity, t);
			nonLocalSmoothedAngularVelocity = Vector3.Lerp(nonLocalSmoothedAngularVelocity, angularVelocity, t);
		}
		_linearVelocity = nonLocalSmoothedLinearVelocity;
		float magnitude = _linearVelocity.magnitude;
		float num = Mathf.InverseLerp(nonLocalMeshPredictionMinSpeed, nonLocalMeshPredictionMinSpeed + nonLocalMeshPredictionMinSpeedRampRange, magnitude);
		Vector3 vector = _linearVelocity * nonLocalMeshPredictionLookahead * num;
		float magnitude2 = vector.magnitude;
		if (magnitude2 > nonLocalMeshPredictionMaxPositionOffset)
		{
			vector *= nonLocalMeshPredictionMaxPositionOffset / magnitude2;
		}
		_angularVelocity = nonLocalSmoothedAngularVelocity;
		float magnitude3 = _angularVelocity.magnitude;
		Quaternion quaternion = Quaternion.identity;
		if (magnitude3 > 0.001f)
		{
			float num2 = magnitude3 * 57.29578f * nonLocalMeshPredictionLookahead * num;
			if (num2 > nonLocalMeshPredictionMaxRotationOffset)
			{
				num2 = nonLocalMeshPredictionMaxRotationOffset;
			}
			quaternion = Quaternion.AngleAxis(num2, _angularVelocity / magnitude3);
		}
		_targetPosition = _actualMeshPosition + vector;
		_targetRotation = quaternion * _actualMeshRotation;
	}

	private void NonLocalMeshPredictionNetworkTargetGet(Vector3 _actualMeshPosition, Quaternion _actualMeshRotation, out Vector3 _targetPosition, out Quaternion _targetRotation, out Vector3 _linearVelocity, out Vector3 _angularVelocity)
	{
		Vector3 _position = base.transform.position;
		Quaternion _rotation = base.transform.rotation;
		_linearVelocity = rb.linearVelocity;
		_angularVelocity = rb.angularVelocity;
		if (!SemiFunc.IsMasterClientOrSingleplayer() && (bool)nonLocalPhotonTransformView && nonLocalPhotonTransformView.receivedAny)
		{
			float value = NonLocalPacketAgeGet() + nonLocalMeshPredictionExtraLead;
			value = Mathf.Clamp(value, 0f, nonLocalMeshPredictionMaxExtrapolation);
			_position = nonLocalPhotonTransformView.NetworkPositionGet();
			_rotation = nonLocalPhotonTransformView.NetworkRotationGet();
			_linearVelocity = nonLocalPhotonTransformView.receivedVelocity;
			_angularVelocity = NonLocalSmoothedAngularVelocityGet(nonLocalPhotonTransformView.receivedAngularVelocity);
			NonLocalMeshPredictionExtrapolate(ref _position, ref _rotation, ref _linearVelocity, _angularVelocity, value);
		}
		Quaternion quaternion = Quaternion.Inverse(base.transform.rotation);
		Vector3 vector = quaternion * (_actualMeshPosition - base.transform.position);
		Quaternion quaternion2 = quaternion * _actualMeshRotation;
		_targetPosition = _position + _rotation * vector;
		_targetRotation = _rotation * quaternion2;
	}

	private float NonLocalPacketAgeGet()
	{
		float result = (float)(PhotonNetwork.ServerTimestamp - nonLocalPhotonTransformView.receivedServerTimestamp) * 0.001f;
		if (!nonLocalMeshPredictionPacketClock)
		{
			return result;
		}
		if (nonLocalPacketTimestamp != nonLocalPhotonTransformView.receivedServerTimestamp)
		{
			nonLocalPacketTimestamp = nonLocalPhotonTransformView.receivedServerTimestamp;
			nonLocalPacketAge = result;
			nonLocalPacketLocalTime = Time.time;
		}
		return nonLocalPacketAge + (Time.time - nonLocalPacketLocalTime);
	}

	private Vector3 NonLocalSmoothedAngularVelocityGet(Vector3 _rawAngularVelocity)
	{
		if (!nonLocalSmoothedVelocityInitialized)
		{
			nonLocalSmoothedAngularVelocity = _rawAngularVelocity;
			nonLocalSmoothedVelocityInitialized = true;
		}
		else
		{
			float t = 1f - Mathf.Exp((0f - Time.deltaTime) / Mathf.Max(0.001f, nonLocalMeshPredictionAngularSmoothTime));
			nonLocalSmoothedAngularVelocity = Vector3.Lerp(nonLocalSmoothedAngularVelocity, _rawAngularVelocity, t);
		}
		return nonLocalSmoothedAngularVelocity;
	}

	private void NonLocalMeshPredictionExtrapolate(ref Vector3 _position, ref Quaternion _rotation, ref Vector3 _velocity, Vector3 _angularVelocity, float _time)
	{
		if (!(_time <= 0f))
		{
			int num = Mathf.Clamp(Mathf.CeilToInt(_time / 0.02f), 1, 30);
			float num2 = _time / (float)num;
			Quaternion quaternion = Quaternion.AngleAxis(_angularVelocity.y * nonLocalMeshPredictionTurnFollow * 57.29578f * num2 * 0.5f, Vector3.up);
			for (int i = 0; i < num; i++)
			{
				_velocity = quaternion * _velocity;
				_position += _velocity * num2;
				_velocity = quaternion * _velocity;
			}
			float num3 = Mathf.Min(_angularVelocity.magnitude * 57.29578f * _time, nonLocalMeshPredictionTimedMaxRotation);
			if (num3 > 0.01f)
			{
				_rotation = Quaternion.AngleAxis(num3, _angularVelocity.normalized) * _rotation;
			}
		}
	}

	private void NonLocalMeshPredictionSplitCorrect(Vector3 _targetPosition, Vector3 _linearVelocity, float _sideLerp, float _catchUp, float _deltaTime)
	{
		Vector3 vector = _targetPosition - nonLocalPredictedMeshWorldPosition;
		float magnitude = _linearVelocity.magnitude;
		if (magnitude < 1f)
		{
			nonLocalPredictedMeshWorldPosition += vector * _sideLerp;
			return;
		}
		Vector3 vector2 = _linearVelocity / magnitude;
		Vector3 vector3 = vector2 * Vector3.Dot(vector, vector2);
		Vector3 vector4 = vector - vector3;
		float num = Mathf.Lerp(nonLocalMeshPredictionAlongSmoothTime, nonLocalMeshPredictionSmoothTime, _catchUp);
		float num2 = 1f - Mathf.Exp((0f - _deltaTime) / Mathf.Max(0.001f, num));
		float num3 = Vector3.Dot(vector3, vector2) * num2;
		if (_catchUp < 1f)
		{
			float num4 = (0f - magnitude) * _deltaTime * (1f - nonLocalMeshPredictionMinForwardStep);
			num3 = Mathf.Max(num3, num4);
		}
		nonLocalPredictedMeshWorldPosition += vector4 * _sideLerp + vector2 * num3;
	}

	private void NonLocalPredictionCollidersCache()
	{
		if (nonLocalPredictionColliders != null)
		{
			return;
		}
		List<Collider> list = new List<Collider>();
		Bounds bounds = new Bounds(base.transform.position, Vector3.zero);
		Collider[] componentsInChildren = GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider collider in componentsInChildren)
		{
			if (!collider.isTrigger && !(collider.attachedRigidbody != rb))
			{
				list.Add(collider);
				bounds.Encapsulate(collider.bounds);
			}
		}
		nonLocalPredictionColliders = list.ToArray();
		nonLocalPredictionColliderRadius = Vector3.Distance(base.transform.position, bounds.center) + bounds.extents.magnitude + 0.2f;
	}

	private void NonLocalMeshPredictionDepenetrate(Vector3 _actualMeshPosition, Quaternion _actualMeshRotation)
	{
		NonLocalPredictionCollidersCache();
		if (nonLocalPredictionColliders.Length == 0)
		{
			return;
		}
		Quaternion quaternion = Quaternion.Inverse(base.transform.rotation);
		Quaternion rotation = quaternion * _actualMeshRotation;
		Vector3 vector = quaternion * (_actualMeshPosition - base.transform.position);
		Quaternion quaternion2 = nonLocalPredictedMeshWorldRotation * Quaternion.Inverse(rotation);
		Vector3 vector2 = nonLocalPredictedMeshWorldPosition - quaternion2 * vector;
		int num = Physics.OverlapSphereNonAlloc(vector2, nonLocalPredictionColliderRadius, nonLocalPredictionOverlap, 1 << nonLocalMeshPredictionWallLayer, QueryTriggerInteraction.Ignore);
		if (num == 0)
		{
			return;
		}
		Vector3 zero = Vector3.zero;
		Collider[] array = nonLocalPredictionColliders;
		foreach (Collider collider in array)
		{
			if (!collider || !collider.enabled)
			{
				continue;
			}
			Transform transform = collider.transform;
			Vector3 vector3 = vector2 + quaternion2 * (quaternion * (transform.position - base.transform.position));
			Quaternion rotationA = quaternion2 * (quaternion * transform.rotation);
			for (int j = 0; j < num; j++)
			{
				Collider collider2 = nonLocalPredictionOverlap[j];
				if ((bool)collider2 && !(collider2.attachedRigidbody == rb) && Physics.ComputePenetration(collider, vector3 + zero, rotationA, collider2, collider2.transform.position, collider2.transform.rotation, out var direction, out var distance) && (!(direction.y > 0.6f) || !(distance < 0.1f)))
				{
					zero += direction * distance;
				}
			}
		}
		nonLocalPredictedMeshWorldPosition += zero;
	}

	private void NonLocalMeshPredictionUpdate()
	{
		if (!enableNonLocalMeshPrediction || !meshTransform || !meshOriginalParent || !fakeVelocities)
		{
			return;
		}
		if (localSeatIndex >= 0 || !HasNonLocalSeatedPlayer())
		{
			NonLocalMeshPredictionReset();
			return;
		}
		if (!meshDeparented)
		{
			DeparentMesh();
		}
		bool flag = nonLocalMeshPredictionNetworkTimed || (bool)ArenaRace.instance;
		float num = (flag ? Time.deltaTime : Time.smoothDeltaTime);
		Vector3 vector = meshOriginalParent.TransformPoint(meshOriginalLocalPosition);
		Quaternion quaternion = meshOriginalParent.rotation * meshOriginalLocalRotation;
		Vector3 _targetPosition;
		Quaternion _targetRotation;
		Vector3 _linearVelocity;
		Vector3 _angularVelocity;
		if (flag)
		{
			NonLocalMeshPredictionNetworkTargetGet(vector, quaternion, out _targetPosition, out _targetRotation, out _linearVelocity, out _angularVelocity);
		}
		else
		{
			NonLocalMeshPredictionLookaheadTargetGet(vector, quaternion, out _targetPosition, out _targetRotation, out _linearVelocity, out _angularVelocity);
		}
		float magnitude = _angularVelocity.magnitude;
		Vector3 axis = Vector3.up;
		if (magnitude > 0.001f)
		{
			axis = _angularVelocity / magnitude;
		}
		Vector3 vector2 = (flag ? _targetPosition : vector);
		Quaternion quaternion2 = (flag ? _targetRotation : quaternion);
		if (!nonLocalMeshPredictionInitialized || (flag && SemiFunc.IsMasterClientOrSingleplayer()))
		{
			nonLocalPredictedMeshWorldPosition = _targetPosition;
			nonLocalPredictedMeshWorldRotation = _targetRotation;
			nonLocalMeshPredictionInitialized = true;
		}
		if (!flag || !SemiFunc.IsMasterClientOrSingleplayer())
		{
			nonLocalPredictedMeshWorldPosition += _linearVelocity * num;
		}
		if (magnitude > 0.001f && (!flag || !SemiFunc.IsMasterClientOrSingleplayer()))
		{
			nonLocalPredictedMeshWorldRotation = Quaternion.AngleAxis(magnitude * 57.29578f * num, axis) * nonLocalPredictedMeshWorldRotation;
		}
		float value = Vector3.Distance(nonLocalPredictedMeshWorldPosition, _targetPosition);
		float num2 = Mathf.InverseLerp(nonLocalMeshPredictionCalmGapDistance, nonLocalMeshPredictionCatchUpGapDistance, value);
		float num3 = Mathf.Lerp(flag ? nonLocalMeshPredictionTimedCalmSmoothTime : nonLocalMeshPredictionCalmSmoothTime, nonLocalMeshPredictionSmoothTime, num2);
		float num4 = 1f - Mathf.Exp((0f - num) / Mathf.Max(0.001f, num3));
		if (flag && nonLocalMeshPredictionAlongSmoothTime > 0f)
		{
			NonLocalMeshPredictionSplitCorrect(_targetPosition, _linearVelocity, num4, num2, num);
		}
		else
		{
			nonLocalPredictedMeshWorldPosition = Vector3.Lerp(nonLocalPredictedMeshWorldPosition, _targetPosition, num4);
		}
		if (Vector3.Distance(nonLocalPredictedMeshWorldPosition, vector2) > nonLocalMeshPredictionSnapDistance)
		{
			nonLocalPredictedMeshWorldPosition = vector2;
		}
		if (flag)
		{
			NonLocalMeshPredictionDepenetrate(vector, quaternion);
		}
		else
		{
			NonLocalMeshPredictionWallClamp(vector);
		}
		float value2 = Quaternion.Angle(nonLocalPredictedMeshWorldRotation, _targetRotation);
		float t = Mathf.InverseLerp(3f, 30f, value2);
		float num5 = Mathf.Lerp(flag ? nonLocalMeshPredictionRotationCalmSmoothTime : nonLocalMeshPredictionCalmSmoothTime, nonLocalMeshPredictionSmoothTime, t);
		float t2 = 1f - Mathf.Exp((0f - num) / Mathf.Max(0.001f, num5));
		nonLocalPredictedMeshWorldRotation = Quaternion.Slerp(nonLocalPredictedMeshWorldRotation, _targetRotation, t2);
		if (Quaternion.Angle(nonLocalPredictedMeshWorldRotation, quaternion2) > nonLocalMeshPredictionSnapAngle)
		{
			nonLocalPredictedMeshWorldRotation = quaternion2;
		}
		Vector3 vector3 = nonLocalPredictedMeshWorldPosition - vector;
		Quaternion quaternion3 = nonLocalPredictedMeshWorldRotation * Quaternion.Inverse(quaternion);
		Vector3 vector4 = vector + nonLocalMeshPositionApplied + impactShakePositionOffset + sparkImpactShakePositionOffset;
		Quaternion quaternion4 = quaternion * nonLocalMeshRotationApplied * Quaternion.Euler(impactShakeRotationOffset + sparkImpactShakeRotationOffset);
		Vector3 position = base.transform.position;
		meshTransform.position = position + quaternion3 * (vector4 - position) + vector3;
		meshTransform.rotation = quaternion3 * quaternion4;
		Quaternion quaternion5 = Quaternion.Euler(meshVisualRotationEulerOffset);
		Quaternion quaternion6 = base.transform.rotation * quaternion5 * Quaternion.Inverse(base.transform.rotation);
		Quaternion rotationOffset = quaternion3 * quaternion6;
		Vector3 positionOffset = meshVisualPositionOffset + vector3;
		for (int i = 0; i < seats.Length; i++)
		{
			PlayerAvatar seatedPlayer = seats[i].seatedPlayer;
			if (!(seatedPlayer != null) || seatedPlayer.isLocal)
			{
				continue;
			}
			Vector3 vector5 = Vector3.zero;
			Quaternion quaternion7 = Quaternion.identity;
			bool num6 = seats[i].seatTransform != null;
			if (num6)
			{
				Vector3 vector6 = seats[i].seatTransform.position - position + meshVisualPositionOffset;
				vector5 = position + quaternion3 * vector6 + vector3;
				quaternion7 = quaternion3 * quaternion6 * seats[i].seatTransform.rotation;
				if ((bool)seatedPlayer.tumble && (bool)seatedPlayer.tumble.followPosition)
				{
					vector5 += quaternion7 * seatedPlayer.tumble.followPosition.localPosition;
				}
				vector5 += quaternion7 * Vector3.up * 0.05f;
			}
			seatedPlayer.playerAvatarVisuals.MountOffsetOverride(positionOffset, rotationOffset, base.transform.position);
			if (num6)
			{
				seatedPlayer.playerAvatarVisuals.MountSeatVisualOverride(vector5, quaternion7);
				seatedPlayer.playerAvatarVisuals.transform.position = vector5;
				seatedPlayer.playerAvatarVisuals.transform.rotation = quaternion7;
			}
			else
			{
				seatedPlayer.playerAvatarVisuals.MountSeatVisualClear();
			}
		}
	}

	private Material EnsureFrontLightMaterial()
	{
		if (!frontLightRenderer)
		{
			return null;
		}
		if (!cachedFrontLightMaterial)
		{
			cachedFrontLightMaterial = frontLightRenderer.material;
		}
		return cachedFrontLightMaterial;
	}

	private Material EnsureBackLightMaterial()
	{
		if (!backLightRenderer)
		{
			return null;
		}
		if (!cachedBackLightMaterial)
		{
			cachedBackLightMaterial = backLightRenderer.material;
		}
		return cachedBackLightMaterial;
	}

	private void UpdateLights()
	{
		if (isFullyDestroyed)
		{
			return;
		}
		PlayerAvatar driver = Driver;
		bool flag = (bool)itemBattery && itemBattery.batteryLife <= 0f;
		bool flag2 = (driver != null || AIControlActive) && !flag;
		bool flag3 = ((!AIControlActive) ? (flag2 && driver != null && DriverFullyMounted && ControlThrottle < 0f) : (flag2 && aiControlInputThrottle < 0f));
		bool flag4 = SemiFunc.Photosensitivity();
		if ((bool)frontLight && (bool)frontLightRenderer)
		{
			bool flag5 = flag2 && !overrideFrontLightOffActive;
			float num2;
			if (flag4)
			{
				float target = (flag5 ? 1f : 0f);
				float num = 0.5f;
				frontLightPhotosensitiveLerp = Mathf.MoveTowards(frontLightPhotosensitiveLerp, target, Time.deltaTime * num);
				num2 = frontLightPhotosensitiveLerp;
				frontLightOn = flag5;
				frontLightOnTimer = 0f;
				frontLightFlickerTimer = 0f;
				frontLightFlickerOff = false;
			}
			else
			{
				if (flag5 && !frontLightOn)
				{
					frontLightFlickerTimer = lightFlickerDuration;
					frontLightOnTimer = lightMinOnDuration;
					frontLightOn = true;
					frontLightFlickerOff = false;
				}
				else if (!flag5 && frontLightOn)
				{
					if (overrideFrontLightOffActive)
					{
						frontLightOnTimer = 0f;
					}
					if (frontLightOnTimer <= 0f && !frontLightFlickerOff)
					{
						frontLightFlickerTimer = lightFlickerDuration;
						frontLightFlickerOff = true;
					}
				}
				if (frontLightOnTimer > 0f)
				{
					frontLightOnTimer -= Time.deltaTime;
				}
				num2 = (frontLightOn ? 1f : 0f);
				if (frontLightFlickerTimer > 0f)
				{
					frontLightFlickerTimer -= Time.deltaTime;
					num2 = UnityEngine.Random.Range(0.2f, 0.9f);
					if (frontLightFlickerTimer <= 0f && frontLightFlickerOff)
					{
						frontLightOn = false;
						frontLightFlickerOff = false;
						num2 = 0f;
					}
				}
				frontLightPhotosensitiveLerp = num2;
			}
			frontLight.enabled = num2 > 0.01f;
			frontLight.color = frontLightEmissionColor * num2;
			Color value = ((num2 > 0.01f) ? (frontLightEmissionColor * num2) : Color.black);
			Material material = EnsureFrontLightMaterial();
			if ((bool)material)
			{
				material.SetColor(emissionColorID, value);
			}
		}
		if ((bool)backLight && (bool)backLightRenderer)
		{
			bool flag6 = flag3;
			if (flag4)
			{
				float target2 = (flag6 ? 1f : 0f);
				float num3 = 0.5f;
				backLightPhotosensitiveLerp = Mathf.MoveTowards(backLightPhotosensitiveLerp, target2, Time.deltaTime * num3);
				float num4 = backLightPhotosensitiveLerp;
				backLightOn = flag6;
				backLightOnTimer = 0f;
				backLight.enabled = num4 > 0.01f;
				backLight.color = backLightEmissionColor * num4;
				Color value2 = ((num4 > 0.01f) ? (backLightEmissionColor * num4) : Color.black);
				Material material2 = EnsureBackLightMaterial();
				if ((bool)material2)
				{
					material2.SetColor(emissionColorID, value2);
				}
			}
			else
			{
				if (flag6 && !backLightOn)
				{
					backLightOnTimer = lightMinOnDuration;
					backLightOn = true;
				}
				else if (!flag6 && backLightOn && backLightOnTimer <= 0f)
				{
					backLightOn = false;
				}
				if (backLightOnTimer > 0f)
				{
					backLightOnTimer -= Time.deltaTime;
				}
				backLight.enabled = backLightOn;
				backLight.color = backLightEmissionColor;
				Color value3 = (backLightOn ? backLightEmissionColor : Color.black);
				Material material3 = EnsureBackLightMaterial();
				if ((bool)material3)
				{
					material3.SetColor(emissionColorID, value3);
				}
				backLightPhotosensitiveLerp = (backLightOn ? 1f : 0f);
			}
		}
		if (hasBackingUpBeeps)
		{
			if (flag3)
			{
				if (backingUpBeepTimer <= 0f)
				{
					backingUpBeepSound.Play(base.transform, soundEffectVolume);
					backingUpBeepTimer = backingUpBeepInterval;
				}
				backingUpBeepTimer -= Time.deltaTime;
			}
			else
			{
				backingUpBeepTimer = 0f;
			}
		}
		OverrideFrontLightOffTick();
	}

	public void OverrideFrontLightOff()
	{
		overrideFrontLightOffTimer = 0.1f;
		if (!overrideFrontLightOffActive)
		{
			overrideFrontLightOffActive = true;
		}
	}

	private void OverrideFrontLightOffTick()
	{
		if (overrideFrontLightOffActive)
		{
			overrideFrontLightOffTimer -= Time.deltaTime;
			if (overrideFrontLightOffTimer <= 0f)
			{
				overrideFrontLightOffActive = false;
			}
		}
	}

	private void EnforcePhotosensitivity()
	{
		if (SemiFunc.Photosensitivity())
		{
			if ((bool)driftLight && driftLight.enabled)
			{
				driftLight.enabled = false;
			}
			if ((bool)boostLight && boostLight.enabled)
			{
				boostLight.enabled = false;
			}
			if ((bool)fireLight && fireLight.enabled)
			{
				fireLight.enabled = false;
			}
			if ((bool)sparkLightLeft && sparkLightLeft.enabled)
			{
				sparkLightLeft.enabled = false;
			}
			if ((bool)sparkLightRight && sparkLightRight.enabled)
			{
				sparkLightRight.enabled = false;
			}
			StopParticleForPhotosensitivity(driftParticles);
			StopParticleForPhotosensitivity(driftParticlesLevel1);
			StopParticleForPhotosensitivity(driftParticlesLevel2);
			StopParticleForPhotosensitivity(driftParticlesLevel3);
			StopParticleForPhotosensitivity(driftBoostLevel0ReachedParticles);
			StopParticleForPhotosensitivity(driftBoostLevel1ReachedParticles);
			StopParticleForPhotosensitivity(driftBoostLevel2ReachedParticles);
			StopParticleForPhotosensitivity(driftBoostLevel3ReachedParticles);
			StopParticleForPhotosensitivity(driftBoostLevel1Particles);
			StopParticleForPhotosensitivity(driftBoostLevel2Particles);
			StopParticleForPhotosensitivity(driftBoostLevel3Particles);
			StopParticleForPhotosensitivity(impactParticlesSmall);
			StopParticleForPhotosensitivity(impactParticlesMedium);
			StopParticleForPhotosensitivity(impactParticlesBig);
			StopParticleForPhotosensitivity(fallDamageParticles);
			StopParticleForPhotosensitivity(nosediveParticles);
			StopParticleForPhotosensitivity(nosediveParticlesHeavy);
			StopParticleForPhotosensitivity(particlesForGoingFast);
			StopParticleForPhotosensitivity(tumbleParticles);
			StopParticleForPhotosensitivity(sparkParticlesLeft);
			StopParticleForPhotosensitivity(sparkParticlesRight);
			StopParticleForPhotosensitivity(stateChangeParticles);
			StopParticleForPhotosensitivity(destroyParticles);
			StopParticleForPhotosensitivity(damageSmoke);
			StopParticleForPhotosensitivity(damageFire);
			StopParticleForPhotosensitivity(valuableBoxBreakBuildupParticle);
			StopParticleForPhotosensitivity(valuableBoxComebackParticle);
			StopParticleForPhotosensitivity(vehicleFixParticles);
		}
	}

	private void StopParticleForPhotosensitivity(ParticleSystem _particleSystem)
	{
		if ((bool)_particleSystem && _particleSystem.isPlaying)
		{
			_particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		}
	}

	private void TumbleEffects()
	{
		bool flag = currentState == State.Tumbled;
		tumbleSound.PlayLoop(flag, 2f, 2f, 1f, soundEffectVolume);
		tumbleSound.Source.dopplerLevel = (localPlayerIsMounted ? 0f : tumbleSound.Doppler);
		if ((bool)tumbleParticles)
		{
			if (flag && !tumbleParticles.isPlaying)
			{
				tumbleParticles.Play(withChildren: true);
			}
			else if (!flag && tumbleParticles.isPlaying)
			{
				tumbleParticles.Stop(withChildren: true);
			}
		}
		if (flag)
		{
			tumbleBlinkTimer -= Time.deltaTime;
			if (!(tumbleBlinkTimer <= 0f))
			{
				return;
			}
			tumbleBlinkRed = !tumbleBlinkRed;
			if (tumbleBlinkRed)
			{
				tumbleBlinkTimer = 0.25f;
				tumbleWarningBeep.Play(base.transform, soundEffectVolume);
				if (!ArenaRace.instance && (bool)grabMaterial)
				{
					grabMaterial.SetColor(emissionColorID, Color.red);
				}
			}
			else
			{
				tumbleBlinkTimer = 0.45f;
				if (!ArenaRace.instance && (bool)grabMaterial)
				{
					grabMaterial.SetColor(emissionColorID, Color.green);
				}
			}
		}
		else
		{
			if (tumbleBlinkTimer != 0f || tumbleBlinkRed)
			{
				grabVisualStatePrevious = -1;
			}
			tumbleBlinkTimer = 0f;
			tumbleBlinkRed = false;
		}
	}

	private void UpdateGrabVisual()
	{
		if (!grabMaterial)
		{
			return;
		}
		if ((bool)ArenaRace.instance)
		{
			if (grabVisualState != 2)
			{
				grabVisualState = 2;
				grabVisualStatePrevious = 2;
				grabMaterial.SetColor(emissionColorID, Color.green);
				grabMaterial.mainTextureOffset = new Vector2(-0.5f, 0f);
			}
		}
		else
		{
			if (!SemiFunc.IsMasterClientOrSingleplayer())
			{
				return;
			}
			bool flag = (bool)grabArea && grabArea.listOfAllGrabbers.Count > 0;
			if (seats.Length != 0 && seats[0].seatedPlayer != null && seats[0].reachedFirstMount)
			{
				grabVisualState = 2;
			}
			else if (flag)
			{
				grabVisualState = 1;
			}
			else
			{
				grabVisualState = 0;
			}
			if (grabVisualState != grabVisualStatePrevious)
			{
				grabVisualStatePrevious = grabVisualState;
				if (SemiFunc.IsMultiplayer())
				{
					photonView.RPC("SetGrabVisualRPC", RpcTarget.All, grabVisualState);
				}
				else
				{
					SetGrabVisualRPC(grabVisualState);
				}
			}
		}
	}

	[PunRPC]
	private void SetGrabVisualRPC(int _state, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && (bool)grabMaterial)
		{
			switch (_state)
			{
			case 0:
				grabMaterial.SetColor(emissionColorID, Color.red);
				grabMaterial.mainTextureOffset = new Vector2(0f, 0f);
				break;
			case 1:
			{
				Color value = new Color(1f, 0.46f, 0f);
				grabMaterial.SetColor(emissionColorID, value);
				grabMaterial.mainTextureOffset = new Vector2(-0.5f, 0f);
				break;
			}
			default:
				grabMaterial.SetColor(emissionColorID, Color.green);
				grabMaterial.mainTextureOffset = new Vector2(-0.5f, 0f);
				break;
			}
		}
	}

	private void UpdateHoverEffect()
	{
		if (hoverEffectTransforms != null)
		{
			float deltaTime = Time.deltaTime;
			float time = Time.time;
			for (int i = 0; i < hoverEffectTransforms.Length; i++)
			{
				float num = hoverEffectNoiseSeeds[i];
				float num2 = (Mathf.PerlinNoise(num, time * hoverEffectScrollNoiseSpeed) - 0.5f) * 2f * hoverEffectScrollNoiseStrength;
				float num3 = time + (float)i * hoverEffectScrollOffsetPerMesh + num2;
				hoverEffectMaterials[i].mainTextureOffset = num3 * hoverEffectScrollSpeed;
				float num4 = (Mathf.PerlinNoise(num + 100f, time * hoverEffectRotateNoiseSpeed) - 0.5f) * 2f * hoverEffectRotateNoiseStrength;
				float num5 = (Mathf.PerlinNoise(num + 200f, time * hoverEffectRotateNoiseSpeed) - 0.5f) * 2f * hoverEffectRotateNoiseStrength;
				float xAngle = hoverEffectRotateSpeedX * (1f + num4) * deltaTime;
				float zAngle = hoverEffectRotateSpeedZ * 5f * (1f + num5) * deltaTime;
				hoverEffectTransforms[i].Rotate(xAngle, 0f, zAngle, Space.Self);
				float num6 = (Mathf.PerlinNoise(num + 300f, time * hoverEffectScaleNoiseSpeed) - 0.5f) * 2f * hoverEffectScaleNoiseStrength;
				hoverEffectTransforms[i].localScale = hoverEffectOriginalScales[i] * (1f + num6);
			}
		}
	}

	private void UpdateImpactDistanceTracking()
	{
		if (!fakeVelocities || (physGrabObject.grabbed && !hasAnySeatedPlayerCached))
		{
			return;
		}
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
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (goingFastParticlesCooldown > 0f)
		{
			goingFastParticlesCooldown -= Time.deltaTime;
			return;
		}
		bool flag = magnitude >= bigImpactThreshold && distanceTraveledAtBigSpeed >= bigImpactDistanceRequired;
		if (flag && !goingFastParticlesPlaying)
		{
			goingFastParticlesPlaying = true;
			goingFastParticlesCooldown = 0.5f;
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("GoingFastParticlesRPC", RpcTarget.All, true);
			}
			else
			{
				GoingFastParticlesRPC(_play: true);
			}
		}
		else if (!flag && goingFastParticlesPlaying)
		{
			goingFastParticlesPlaying = false;
			goingFastParticlesCooldown = 0.5f;
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("GoingFastParticlesRPC", RpcTarget.All, false);
			}
			else
			{
				GoingFastParticlesRPC(_play: false);
			}
		}
	}

	[PunRPC]
	private void GoingFastParticlesRPC(bool _play, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && (bool)particlesForGoingFast)
		{
			if (_play)
			{
				particlesForGoingFast.Play(withChildren: true);
			}
			else
			{
				particlesForGoingFast.Stop(withChildren: true);
			}
		}
	}

	private ImpactType GetAllowedImpactType(float _speed)
	{
		if (_speed >= bigImpactThreshold)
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

	private void UpdateImpactDetection()
	{
		if (!fakeVelocities || !SemiFunc.IsMasterClientOrSingleplayer() || (physGrabObject.grabbed && !hasAnySeatedPlayerCached) || driftDirectionMismatchTimer > 0f)
		{
			return;
		}
		if (driftSwitchImpactCooldown > 0f)
		{
			driftSwitchImpactCooldown -= Time.deltaTime;
			return;
		}
		impactStartupTimer += Time.deltaTime;
		if (impactStartupTimer < 5f)
		{
			return;
		}
		if (landingImpactCooldown > 0f)
		{
			landingImpactCooldown -= Time.deltaTime;
		}
		else
		{
			if ((groundSlopeValid && Mathf.Abs(groundSlopePitchAngle) > 5f) || (lastValidSlopeTimer > 0f && lastValidSlopeAngle > 5f))
			{
				return;
			}
			lastDetectedImpact = ImpactType.None;
			if (impactCooldownTimer > 0f)
			{
				impactCooldownTimer -= Time.deltaTime;
			}
			if (impactCooldownSmall > 0f)
			{
				impactCooldownSmall -= Time.deltaTime;
			}
			if (impactCooldownMedium > 0f)
			{
				impactCooldownMedium -= Time.deltaTime;
			}
			if (impactCooldownBig > 0f)
			{
				impactCooldownBig -= Time.deltaTime;
			}
			if (!SemiFunc.PerSecond(30f, this))
			{
				return;
			}
			Vector3 velocity = fakeVelocities.velocity;
			Vector3 vector = velocity;
			vector.y = 0f;
			float num = (maxForwardSpeed + hyperMaxSpeed) * 1.2f;
			float num2 = Mathf.Min(vector.magnitude, num);
			Vector3 normalized = velocity.normalized;
			int num3 = impactHistoryIndex;
			float num4 = impactVelocityHistory[num3];
			if (impactHistorySampleCount >= impactVelocityHistory.Length && num4 > num2)
			{
				velocityBeforeImpact = impactVelocityDirectionHistory[num3] * num4;
			}
			impactVelocityHistory[impactHistoryIndex] = num2;
			impactVelocityDirectionHistory[impactHistoryIndex] = normalized;
			impactHistoryIndex = (impactHistoryIndex + 1) % impactVelocityHistory.Length;
			if (impactHistorySampleCount < impactVelocityHistory.Length)
			{
				impactHistorySampleCount++;
			}
			else
			{
				if ((bool)rb && Mathf.Abs(rb.angularVelocity.y) > 0.5f)
				{
					return;
				}
				float num5 = num4 - num2;
				ImpactType allowedImpactType = GetAllowedImpactType(num4);
				if (allowedImpactType == ImpactType.None)
				{
					return;
				}
				float num6 = (isDrifting ? 1.5f : 1f);
				if (allowedImpactType == ImpactType.Big && num5 >= bigImpactThreshold * num6 && impactCooldownBig <= 0f)
				{
					lastDetectedImpact = ImpactType.Big;
					impactCooldownTimer = impactCooldown;
					impactCooldownBig = impactTypeCooldown;
				}
				else if (allowedImpactType >= ImpactType.Medium && num5 >= mediumImpactThreshold * num6 && impactCooldownMedium <= 0f && impactCooldownTimer <= 0f)
				{
					lastDetectedImpact = ImpactType.Medium;
					impactCooldownTimer = impactCooldown;
					impactCooldownMedium = impactTypeCooldown;
				}
				else if (num5 >= smallImpactThreshold * num6 && impactCooldownSmall <= 0f && impactCooldownTimer <= 0f)
				{
					lastDetectedImpact = ImpactType.Small;
					impactCooldownTimer = impactCooldown;
					impactCooldownSmall = impactTypeCooldown;
				}
				if (lastDetectedImpact == ImpactType.None)
				{
					return;
				}
				if (velocityBeforeImpact.sqrMagnitude < 0.01f)
				{
					velocityBeforeImpact = impactVelocityDirectionHistory[num3] * num4;
				}
				Vector3 origin = (midpointTransform ? midpointTransform.position : base.transform.position);
				Vector3 normalized2 = velocityBeforeImpact.normalized;
				normalized2.y = 0f;
				normalized2.Normalize();
				bool flag = false;
				RaycastHit[] array = Physics.RaycastAll(origin, normalized2, 2f, SemiFunc.LayerMaskGetVisionObstruct());
				for (int i = 0; i < array.Length; i++)
				{
					if (!array[i].transform.IsChildOf(base.transform) && !(Vector3.Dot(array[i].normal, Vector3.up) > 0.5f))
					{
						flag = true;
						_ = array[i].transform.name;
						break;
					}
				}
				if (!flag)
				{
					lastDetectedImpact = ImpactType.None;
					return;
				}
				PositionOfImpact();
				if ((bool)itemBattery && !ArenaRace.instance)
				{
					float num7 = 0f;
					if (lastDetectedImpact == ImpactType.Small)
					{
						num7 = smallImpactDurabilityLoss;
					}
					else if (lastDetectedImpact == ImpactType.Medium)
					{
						num7 = mediumImpactDurabilityLoss;
					}
					else if (lastDetectedImpact == ImpactType.Big)
					{
						num7 = bigImpactDurabilityLoss;
					}
					num7 /= 1.2f;
					num7 *= durabilityLossMultiplier;
					itemBattery.batteryLife -= num7;
					if (itemBattery.batteryLife < 0f)
					{
						itemBattery.batteryLife = 0f;
					}
					if (localPlayerIsMounted)
					{
						itemBattery.TriggerSmallBatteryDeduction();
					}
				}
				distanceTraveledAtSmallSpeed = 0f;
				distanceTraveledAtMediumSpeed = 0f;
				distanceTraveledAtBigSpeed = 0f;
				impactHistorySampleCount = 0;
			}
		}
	}

	public ImpactType GetLastImpact()
	{
		return lastDetectedImpact;
	}

	public bool HasImpact()
	{
		return lastDetectedImpact != ImpactType.None;
	}

	public bool HasImpact(ImpactType _minimumType)
	{
		return lastDetectedImpact >= _minimumType;
	}

	private void PositionOfImpact()
	{
		if (!midpointTransform || !impactTransform || velocityBeforeImpact.sqrMagnitude < 0.01f)
		{
			return;
		}
		Vector3 normalized = velocityBeforeImpact.normalized;
		Vector3 vector = midpointTransform.position + normalized * 2f;
		Vector3 vector2 = -normalized;
		Quaternion quaternion = Quaternion.LookRotation(vector2, Vector3.up);
		Vector3 vector3 = quaternion * Vector3.right;
		Vector3 vector4 = quaternion * Vector3.up;
		float num = 1f;
		float num2 = 1f;
		int num3 = 4;
		int num4 = 4;
		float num5 = float.MinValue;
		Vector3 vector5 = midpointTransform.position;
		bool flag = false;
		for (int i = 0; i < num4; i++)
		{
			for (int j = 0; j < num3; j++)
			{
				float num6 = ((float)j / (float)(num3 - 1) - 0.5f) * num;
				float num7 = ((float)i / (float)(num4 - 1) - 0.5f) * num2;
				Vector3 origin = vector + vector3 * num6 + vector4 * num7;
				Vector3 direction = vector2;
				if (Physics.Raycast(origin, direction, out var hitInfo, 5f, layerMaskPhysGrabObject) && hitInfo.transform.IsChildOf(base.transform))
				{
					float num8 = Vector3.Dot(hitInfo.point - midpointTransform.position, normalized);
					if (num8 > num5)
					{
						num5 = num8;
						vector5 = hitInfo.point;
						flag = true;
					}
				}
			}
		}
		Vector3 vector6 = (flag ? vector5 : midpointTransform.position);
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("ImpactEffectRPC", RpcTarget.All, (int)lastDetectedImpact, vector6, normalized);
		}
		else
		{
			ImpactEffectRPC((int)lastDetectedImpact, vector6, normalized);
		}
	}

	private void ImpactEffect(ImpactType _impactType)
	{
		if (_impactType == ImpactType.None)
		{
			return;
		}
		Vector3 position = impactTransform.position;
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			float num = _impactType switch
			{
				ImpactType.Small => 18f, 
				ImpactType.Medium => 22f, 
				ImpactType.Big => 25f, 
				_ => 0f, 
			};
			if (num > 0f)
			{
				SemiFunc.EnemyInvestigate(position, num);
			}
		}
		switch (_impactType)
		{
		case ImpactType.Small:
			if ((bool)impactParticlesSmall)
			{
				impactParticlesSmall.Play(withChildren: true);
			}
			impactSoundSmall.Play(position, soundEffectVolume);
			GameDirector.instance.CameraShake.ShakeDistance(1f, 3f, 8f, position, 0.1f);
			GameDirector.instance.CameraImpact.ShakeDistance(2f, 3f, 8f, position, 0.1f);
			if (hasAnySeatedPlayerCached && !AITumbleImmune && (bool)hurtColliderSmall && !hurtColliderSmall.gameObject.activeSelf)
			{
				SetupHurtColliderIgnoreList(hurtColliderSmall);
				hurtColliderSmall.gameObject.SetActive(value: true);
				hurtColliderTimerSmall = 0.2f;
			}
			break;
		case ImpactType.Medium:
			if ((bool)impactParticlesMedium)
			{
				impactParticlesMedium.Play(withChildren: true);
			}
			impactSoundMedium.Play(position, soundEffectVolume);
			GameDirector.instance.CameraShake.ShakeDistance(2.5f, 3f, 8f, position, 0.15f);
			GameDirector.instance.CameraImpact.ShakeDistance(5f, 3f, 8f, position, 0.15f);
			if (hasAnySeatedPlayerCached && !AITumbleImmune && (bool)hurtColliderMedium && !hurtColliderMedium.gameObject.activeSelf)
			{
				SetupHurtColliderIgnoreList(hurtColliderMedium);
				hurtColliderMedium.gameObject.SetActive(value: true);
				hurtColliderTimerMedium = 0.2f;
			}
			break;
		case ImpactType.Big:
			if ((bool)impactParticlesBig)
			{
				impactParticlesBig.Play(withChildren: true);
			}
			impactSoundBig.Play(position, soundEffectVolume);
			GameDirector.instance.CameraShake.ShakeDistance(5f, 3f, 8f, position, 0.2f);
			GameDirector.instance.CameraImpact.ShakeDistance(10f, 3f, 8f, position, 0.2f);
			if (hasAnySeatedPlayerCached && !AITumbleImmune && (bool)hurtColliderBig && !hurtColliderBig.gameObject.activeSelf)
			{
				SetupHurtColliderIgnoreList(hurtColliderBig);
				hurtColliderBig.gameObject.SetActive(value: true);
				hurtColliderTimerBig = 0.2f;
			}
			break;
		}
		TriggerImpactShake(_impactType);
	}

	public void OnHurtColliderSmallHitEnemy()
	{
		if (enemyHitCooldownTimerSmall > 0f || !hurtColliderSmall)
		{
			return;
		}
		Enemy onImpactEnemyEnemy = hurtColliderSmall.onImpactEnemyEnemy;
		if ((bool)onImpactEnemyEnemy)
		{
			float damage = onImpactEnemyEnemy.EnemyParent.difficulty switch
			{
				EnemyParent.Difficulty.Difficulty1 => smallImpactEnemyDurabilityLossLevel1, 
				EnemyParent.Difficulty.Difficulty2 => smallImpactEnemyDurabilityLossLevel2, 
				EnemyParent.Difficulty.Difficulty3 => smallImpactEnemyDurabilityLossLevel3, 
				_ => smallImpactEnemyDurabilityLossLevel1, 
			};
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("EntityHitSoundRPC", RpcTarget.All, 0);
			}
			else
			{
				EntityHitSoundRPC(0);
			}
			ApplyEnemyHitDurabilityLoss(damage);
			enemyHitCooldownTimerSmall = smallImpactEnemyDurabilityCooldown;
		}
	}

	public void OnHurtColliderMediumHitEnemy()
	{
		if (enemyHitCooldownTimerMedium > 0f || !hurtColliderMedium)
		{
			return;
		}
		Enemy onImpactEnemyEnemy = hurtColliderMedium.onImpactEnemyEnemy;
		if ((bool)onImpactEnemyEnemy)
		{
			float damage = onImpactEnemyEnemy.EnemyParent.difficulty switch
			{
				EnemyParent.Difficulty.Difficulty1 => mediumImpactEnemyDurabilityLossLevel1, 
				EnemyParent.Difficulty.Difficulty2 => mediumImpactEnemyDurabilityLossLevel2, 
				EnemyParent.Difficulty.Difficulty3 => mediumImpactEnemyDurabilityLossLevel3, 
				_ => mediumImpactEnemyDurabilityLossLevel1, 
			};
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("EntityHitSoundRPC", RpcTarget.All, 1);
			}
			else
			{
				EntityHitSoundRPC(1);
			}
			ApplyEnemyHitDurabilityLoss(damage);
			enemyHitCooldownTimerMedium = mediumImpactEnemyDurabilityCooldown;
		}
	}

	public void OnHurtColliderBigHitEnemy()
	{
		if (enemyHitCooldownTimerBig > 0f || !hurtColliderBig)
		{
			return;
		}
		Enemy onImpactEnemyEnemy = hurtColliderBig.onImpactEnemyEnemy;
		if ((bool)onImpactEnemyEnemy)
		{
			float damage = onImpactEnemyEnemy.EnemyParent.difficulty switch
			{
				EnemyParent.Difficulty.Difficulty1 => bigImpactEnemyDurabilityLossLevel1, 
				EnemyParent.Difficulty.Difficulty2 => bigImpactEnemyDurabilityLossLevel2, 
				EnemyParent.Difficulty.Difficulty3 => bigImpactEnemyDurabilityLossLevel3, 
				_ => bigImpactEnemyDurabilityLossLevel1, 
			};
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("EntityHitSoundRPC", RpcTarget.All, 2);
			}
			else
			{
				EntityHitSoundRPC(2);
			}
			ApplyEnemyHitDurabilityLoss(damage);
			enemyHitCooldownTimerBig = bigImpactEnemyDurabilityCooldown;
		}
	}

	[PunRPC]
	private void EntityHitSoundRPC(int _size)
	{
		switch (_size)
		{
		case 0:
			entityHitSoundSmall.Play(base.transform, soundEffectVolume);
			break;
		case 1:
			entityHitSoundMedium.Play(base.transform, soundEffectVolume);
			break;
		case 2:
			entityHitSoundBig.Play(base.transform, soundEffectVolume);
			entityHitSoundBigGlobal.Play(base.transform, soundEffectVolume);
			break;
		}
	}

	private void ApplyEnemyHitDurabilityLoss(float damage)
	{
		if ((bool)itemBattery && !ArenaRace.instance)
		{
			damage /= 1.2f;
			damage *= durabilityLossMultiplier;
			itemBattery.batteryLife -= damage;
			if (itemBattery.batteryLife < 0f)
			{
				itemBattery.batteryLife = 0f;
			}
			if (localPlayerIsMounted)
			{
				itemBattery.TriggerSmallBatteryDeduction();
			}
		}
	}

	private void UpdateEnemyHitCooldownTimers()
	{
		if (enemyHitCooldownTimerSmall > 0f)
		{
			enemyHitCooldownTimerSmall -= Time.deltaTime;
		}
		if (enemyHitCooldownTimerMedium > 0f)
		{
			enemyHitCooldownTimerMedium -= Time.deltaTime;
		}
		if (enemyHitCooldownTimerBig > 0f)
		{
			enemyHitCooldownTimerBig -= Time.deltaTime;
		}
	}

	private void PlayerHitFeedback(HurtCollider _hurtCollider, int _size)
	{
		PlayerAvatar playerAvatar = (_hurtCollider.playerKill ? PlayerAvatar.instance : _hurtCollider.onImpactPlayerAvatar);
		if (!playerAvatar)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("EntityHitSoundRPC", RpcTarget.All, _size);
			}
			else
			{
				EntityHitSoundRPC(_size);
			}
		}
		else if (!SemiFunc.IsMultiplayer() || playerAvatar.photonView.IsMine)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("PlayerHitFeedbackRPC", RpcTarget.All, _size, playerAvatar.photonView.ViewID);
			}
			else
			{
				PlayerHitFeedbackRPC(_size, playerAvatar.photonView.ViewID);
			}
		}
	}

	[PunRPC]
	private void PlayerHitFeedbackRPC(int _size, int _playerViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonID(_playerViewID);
		if ((bool)playerAvatar && SemiFunc.OwnerOnlyRPC(_info, playerAvatar.photonView) && _size >= 0 && _size <= 2)
		{
			EntityHitSoundRPC(_size);
			if (!playerAvatar.isLocal)
			{
				float num = Mathf.Lerp(1f, 2f, (float)_size * 0.5f);
				RiderCameraShake(num, num * 2f, 0.1f);
			}
		}
	}

	public void OnHurtColliderSmallHitPlayer()
	{
		PlayerHitFeedback(hurtColliderSmall, 0);
	}

	public void OnHurtColliderMediumHitPlayer()
	{
		PlayerHitFeedback(hurtColliderMedium, 1);
	}

	public void OnHurtColliderBigHitPlayer()
	{
		PlayerHitFeedback(hurtColliderBig, 2);
	}

	private void UpdateVehicleUI()
	{
		if (!VehicleUI.instance)
		{
			return;
		}
		bool flag = false;
		for (int i = 0; i < seats.Length; i++)
		{
			if (seats[i].seatedPlayer != null && seats[i].seatedPlayer.isLocal)
			{
				flag = true;
				break;
			}
		}
		if (flag)
		{
			if (SemiFunc.PerSecond(5f, this))
			{
				Vector3 vector = (fakeVelocities ? fakeVelocities.velocity : Vector3.zero);
				vector.y = 0f;
				vehicleUIKmh = vector.magnitude * 3.6f * 2f;
			}
			VehicleUI.instance.ShowSpeed(vehicleUIKmh);
			if ((bool)valuableBox && valuableBox.gameObject.activeSelf)
			{
				VehicleUI.instance.ShowValuableBoxValue((int)valuableBox.CurrentValue);
			}
			else
			{
				VehicleUI.instance.HideValuableBoxValue();
			}
		}
	}

	private void VehicleAddForce(Vector3 force, ForceMode mode)
	{
		if (!float.IsNaN(force.x) && !float.IsNaN(force.y) && !float.IsNaN(force.z))
		{
			rb.AddForce(force * forceMultiplier, mode);
		}
	}

	private void VehicleAddTorque(Vector3 torque, ForceMode mode)
	{
		if (!float.IsNaN(torque.x) && !float.IsNaN(torque.y) && !float.IsNaN(torque.z))
		{
			rb.AddTorque(torque * forceMultiplier, mode);
		}
	}

	internal void VehicleAddForceAtPosition(Vector3 force, Vector3 position, ForceMode mode)
	{
		if (!float.IsNaN(force.x) && !float.IsNaN(force.y) && !float.IsNaN(force.z))
		{
			rb.AddForceAtPosition(force * forceMultiplier, position, mode);
		}
	}
}
