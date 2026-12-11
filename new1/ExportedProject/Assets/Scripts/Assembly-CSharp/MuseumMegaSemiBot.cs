using System;
using System.Collections.Generic;
using Photon.Pun;
using Strobotnik.Klattersynth;
using UnityEngine;
using UnityEngine.Audio;

public class MuseumMegaSemiBot : MonoBehaviour
{
	public enum State
	{
		Dormant = 0,
		WakeUp = 1,
		GreenLightStart = 2,
		GreenLight = 3,
		GreenLightEnding = 4,
		RedLight = 5,
		GrabStart = 6,
		GrabPullIn = 7,
		GrabGotoLaunchPose = 8,
		GrabLaunch = 9,
		RedLightToGreenLight = 10,
		Shutdown = 11
	}

	[Serializable]
	public class MegaBotPosePart
	{
		public string partName;

		public Transform bone;

		[Range(0f, 1f)]
		public float pitchWeight;

		[Range(0f, 1f)]
		public float yawWeight;

		public float noiseMaxDegrees = 3f;

		internal Quaternion startRotation;

		internal Quaternion targetRotation;

		internal float delayTimer;

		internal float duration = 0.2f;

		internal float progress = 1f;

		internal bool started;

		internal bool playsEndSound;
	}

	public class MegaBotMoveTracker
	{
		public PhysGrabObject physObject;

		public PlayerAvatar player;

		public EnemyParent enemyParent;

		public float movedTime;

		public float moveWindowTimer;

		public Vector3 lastPosition;

		public Quaternion lastRotation;

		public bool lastTumbling;

		public bool lastCrouching;

		public bool lastCrawling;
	}

	public class MegaBotSparkJoint
	{
		public Transform joint;

		public Quaternion previousLocalRotation;
	}

	public class MegaBotArmPose
	{
		public Quaternion startRotation = Quaternion.identity;

		public Quaternion poseCurrent = Quaternion.identity;

		public Quaternion poseOld = Quaternion.identity;

		public Quaternion poseNew = Quaternion.identity;

		public float lerp = 1f;

		public float duration = 0.2f;
	}

	public class MegaBotEye
	{
		public Transform bone;

		public Quaternion animFrom = Quaternion.identity;

		public Quaternion animTo = Quaternion.identity;

		public float animLerp = 1f;

		public float animDuration = 0.2f;

		public float cooldownTimer;

		public bool endSoundPlayed = true;
	}

	public class MegaBotShakeCenter
	{
		public Transform transform;

		public SpringVector3 spring = new SpringVector3();

		public Vector3 baseLocalPosition;

		public Vector3 previousPosition;

		public Vector3 fakeVelocity;

		public SpringVector3 rotationSpring = new SpringVector3();

		public Quaternion baseLocalRotation;

		public Quaternion previousParentRotation;

		public Vector3 fakeAngularVelocity;

		public bool nested;

		public float vibrationSeed;
	}

	[Serializable]
	public class MegaBotFoliageSwaySettings
	{
		public SpringVector3 springSettings = new SpringVector3
		{
			speed = 8f,
			damping = 0.2f
		};

		public float velocityInfluence = 0.05f;

		public float rotationMax = 30f;

		public float eventScale = 10f;

		public float turbulenceAmount = 300f;

		public float turbulenceFrequency = 2f;

		public float turbulenceSpeedMax = 2.5f;

		public float turbulenceResponse = 4f;

		public static MegaBotFoliageSwaySettings SmallDefaults()
		{
			return new MegaBotFoliageSwaySettings
			{
				springSettings = new SpringVector3
				{
					speed = 10f,
					damping = 0.12f
				},
				velocityInfluence = 0.06f,
				rotationMax = 35f,
				eventScale = 14f,
				turbulenceAmount = 500f,
				turbulenceFrequency = 3f,
				turbulenceSpeedMax = 2f,
				turbulenceResponse = 5f
			};
		}

		public static MegaBotFoliageSwaySettings MediumDefaults()
		{
			return new MegaBotFoliageSwaySettings
			{
				springSettings = new SpringVector3
				{
					speed = 7f,
					damping = 0.18f
				},
				velocityInfluence = 0.045f,
				rotationMax = 25f,
				eventScale = 10f,
				turbulenceAmount = 300f,
				turbulenceFrequency = 2f,
				turbulenceSpeedMax = 2.5f,
				turbulenceResponse = 4f
			};
		}

		public static MegaBotFoliageSwaySettings RigidDefaults()
		{
			return new MegaBotFoliageSwaySettings
			{
				springSettings = new SpringVector3
				{
					speed = 18f,
					damping = 0.1f
				},
				velocityInfluence = 0.02f,
				rotationMax = 10f,
				eventScale = 5f,
				turbulenceAmount = 120f,
				turbulenceFrequency = 4f,
				turbulenceSpeedMax = 3.5f,
				turbulenceResponse = 6f
			};
		}
	}

	public class MegaBotFoliageSwayPart
	{
		public Transform transform;

		public MegaBotFoliageSwaySettings settings;

		public Quaternion baseLocalRotation;

		public Vector3 tipLocalPosition;

		public Vector3 previousTipPosition;

		public Vector3 fakeTipVelocity;

		public float turbulenceStrength;

		public SpringVector3 rotationSpring = new SpringVector3();
	}

	private enum PlatformMoveState
	{
		Idle = 0,
		Ramp = 1,
		Rotate = 2,
		Settle = 3
	}

	public State currentState;

	private bool stateStart = true;

	private float stateTimer;

	private float stateTimerMax = 1f;

	private PhotonView photonView;

	public List<Transform> activationBoxes = new List<Transform>();

	public Transform eyeVisionTransform;

	public float targetRange = 25f;

	public float recentActivityGraceTime = 3f;

	private float recentActivityTimer;

	private List<RoomVolume> botRoomVolumes = new List<RoomVolume>();

	private bool botRoomVolumesWarned;

	private LayerMask roomVolumeMask;

	public float greenLightDurationMin = 1f;

	public float greenLightDurationMax = 6f;

	public float redLightDurationMin = 1f;

	public float redLightDurationMax = 6f;

	public float poseLockMin = 0.5f;

	public float poseLockMax = 2f;

	public List<MegaBotPosePart> poseParts = new List<MegaBotPosePart>();

	public AnimationCurve poseCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	public float poseDurationMin = 0.15f;

	public float poseDurationMax = 0.25f;

	public float posePartDelayMax = 0.1f;

	public float posePitchClamp = 60f;

	public float dormantNeckPitch = 35f;

	public float redLightNeckPitch = 25f;

	private float poseLockTimer;

	private bool poseStartSoundPlayed = true;

	private bool poseEndSoundPlayed = true;

	private float poseMovingLoopTimer;

	public Transform platformTransform;

	public float platformRotateSpeed = 90f;

	public AnimationCurve platformStartCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	public AnimationCurve platformSettleCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

	public float platformRampDurationMin = 0.15f;

	public float platformRampDurationMax = 0.25f;

	public float platformSettleWobbleDegrees = 1.5f;

	public float platformGreenSpinSpeed = 45f;

	public float platformRedSpinSpeed = 90f;

	public float platformYawSyncSnapAngle = 2f;

	public float platformYawSyncCorrectSpeed = 90f;

	public float platformYawSyncCatchUpMultiplier = 8f;

	private PlatformMoveState platformMoveState;

	private float platformYawCurrent;

	private float platformYawTarget;

	private float platformRampTimer;

	private float platformRampDuration = 0.2f;

	private float platformSettleTimer;

	private float platformSettleDuration = 0.2f;

	private float platformLoopTimer;

	private float platformSpinTimer;

	private float platformYawSyncOffset;

	private float platformSpinDirection = 1f;

	private float platformSpinSpeedCurrent = 45f;

	private bool platformSpinActive;

	private float greenSpinDirection = 1f;

	public Renderer eyeLeftRenderer;

	public Renderer eyeRightRenderer;

	public Light eyeLight;

	public Color eyeColorGreen = Color.green;

	public Color eyeColorYellow = Color.yellow;

	public Color eyeColorRed = Color.red;

	public float eyeEmissionIntensity = 2f;

	public float eyeLightIntensityMax = 3f;

	public Color eyeColorOff = new Color(1f, 0.25f, 0f);

	public float eyeOffGlow = 0.06f;

	public float eyeOffFire = 0.25f;

	public SpringFloat eyeIrisSpring = new SpringFloat
	{
		speed = 14f,
		damping = 0.35f
	};

	public float eyeIrisScaleGreen = 1f;

	public float eyeIrisScaleYellow = 0.75f;

	public float eyeIrisScaleRed = 0.45f;

	public float eyeCountdownIrisPunch = 0.3f;

	public float eyeFireScaleGreen = 0.25f;

	public float eyeFireScaleYellow = 1f;

	public float eyeFireScaleRed = 3f;

	public float eyeFireLerpSpeed = 4f;

	public AnimationCurve eyeFlickerOnCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	public AnimationCurve eyeFlickerOffCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	public float eyeFlickerDuration = 0.4f;

	public float eyeFlickerSoundFrequency = 60f;

	public AnimationCurve eyeFlickerSoundCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

	public AnimationCurve eyeCountdownPulseCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

	public float eyeCountdownPulseAmount = 1.5f;

	public float eyeCountdownPulseDuration = 0.35f;

	private static readonly int eyeColorID = Shader.PropertyToID("_EyeColor");

	private static readonly int irisGlowID = Shader.PropertyToID("_IrisGlow");

	private static readonly int apertureSizeID = Shader.PropertyToID("_ApertureSize");

	private static readonly int fireIntensityID = Shader.PropertyToID("_FireIntensity");

	private static readonly int grimeShiftID = Shader.PropertyToID("_GrimeShift");

	private static readonly int fireColorID = Shader.PropertyToID("_FireColor");

	private static readonly int tubeColorID = Shader.PropertyToID("_TubeColor");

	public int foliageBakeResolution = 1024;

	public float foliageWindWorldScale = 0.35f;

	public MegaBotFoliageSwaySettings foliageSwaySmall = MegaBotFoliageSwaySettings.SmallDefaults();

	public MegaBotFoliageSwaySettings foliageSwayMedium = MegaBotFoliageSwaySettings.MediumDefaults();

	public MegaBotFoliageSwaySettings foliageSwayRigid = MegaBotFoliageSwaySettings.RigidDefaults();

	private List<MegaBotFoliageSwayPart> foliageSwayParts = new List<MegaBotFoliageSwayPart>();

	private static readonly int foliageMatrixID = Shader.PropertyToID("_MegaBotFoliageMatrix");

	private static readonly int foliageBakedMaskID = Shader.PropertyToID("_FoliageBakedMask");

	private MegaSemibotFoliageSphere[] foliageSpheres = new MegaSemibotFoliageSphere[0];

	private Transform foliageAnchor;

	private bool hasFoliage;

	private List<Material> eyeMaterials = new List<Material>();

	private Color eyeColorCurrent;

	private float eyeIrisSizeBase = 0.55f;

	private float eyeFireIntensityBase = 2f;

	private Color eyeFireColorBase = new Color(1f, 0.35f, 0.05f);

	private Color eyeFireColorCurrent;

	private Color eyeFireColorTarget;

	private Color eyeTubeColorBase = new Color(0.02f, 0.02f, 0.02f);

	private Color eyeTubeColorCurrent;

	private Color eyeTubeColorTarget;

	private Color eyeAppliedTubeColor;

	private Color eyeAppliedColor;

	private Color eyeAppliedFireColor;

	private float eyeAppliedGlow = -1f;

	private float eyeAppliedIrisSize;

	private float eyeAppliedFireIntensity;

	private float eyeAppliedMultiplier;

	private float eyeIrisScaleCurrent = 1f;

	private float eyeFireScaleCurrent = 1f;

	private float eyeFireCurrent;

	private bool eyesOn;

	private float eyeFlickerOnTimer = -1f;

	private float eyeFlickerOffTimer = -1f;

	private float eyeFlickerSoundTimer;

	private float eyeCountdownPulseTimer = -1f;

	public Transform eyeLeftTransform;

	public Transform eyeRightTransform;

	public float eyeConeClamp = 50f;

	public float eyePitchClamp = 30f;

	public float eyeYawClamp = 30f;

	public float eyeRetargetAngle = 8f;

	public float eyeNoiseDegrees = 2f;

	public float eyeFrequencyMultiplier = 3f;

	private List<MegaBotEye> lookEyes = new List<MegaBotEye>();

	private Vector3 lookTargetPosition;

	private bool lookTargetActive;

	public Transform jawTopTransform;

	public Transform jawBottomTransform;

	public float mouthOpenAngleMax = 25f;

	public float mouthRetargetAmount = 0.15f;

	private Quaternion jawTopStartRotation;

	public Speech ttsSpeech;

	public int ttsVoiceFrequency = 100;

	public float ttsMouthLoudnessMultiplier = 4f;

	public float ttsGreenIntervalMin = 2.5f;

	public float ttsGreenIntervalMax = 5f;

	public float ttsRedIntervalMin = 1.5f;

	public float ttsRedIntervalMax = 3f;

	public List<string> ttsPhrasesGreen = new List<string> { "moving allowed", "dance", "run", "move your body", "keep moving", "faster", "twirl", "go go go", "entertain me", "wiggle" };

	public List<string> ttsPhrasesRed = new List<string> { "stop", "no moving", "freeze", "stand still", "do not move", "not one step", "stay" };

	private float ttsPhraseTimer;

	private bool hasTTS;

	private AudioSource ttsAudioSource;

	private float[] ttsAudioSpectrum = new float[1024];

	private float ttsTalkOpenTarget;

	private float mouthMoveTimer;

	private float mouthMoveIntensity;

	private float mouthAnimFrom;

	private float mouthAnimTo;

	private float mouthAnimLerp = 1f;

	private float mouthAnimDuration = 0.2f;

	private float mouthCooldownTimer;

	private bool mouthEndSoundPlayed = true;

	public Transform grabberAimTransform;

	public Transform grabberHoldTransform;

	public Transform grabberBeamOriginTransform;

	public Transform grabberClawRootTransform;

	public float grabberSpinSpeed = 360f;

	public Transform armAimTransform;

	public Transform armPoseTransform;

	public Vector3 armGrabPoseEuler = new Vector3(-70f, 0f, 0f);

	public Vector3 armAimOffsetEuler;

	public SpringFloat armReachSpring = new SpringFloat
	{
		speed = 15f,
		damping = 0.4f
	};

	public float armReachStretch = 0.25f;

	public ParticleSystem particlesGrabBuildUp;

	public float grabberAlignedAngle = 15f;

	public float grabBuildUpForceStartTime = 1.5f;

	public float grabBuildUpDuration = 0.5f;

	public float grabFaceAngle = 15f;

	public float grabFaceForceTime = 2f;

	public float grabCloseDistance = 1.2f;

	public float launchSpeed = 25f;

	public float launchPitchUpMax = 45f;

	public float launchPitchDownMax = 20f;

	public PrefabRef bounceAffectPrefab;

	public float bounceAffectTimeMin = 3f;

	public float bounceAffectTimeMax = 6f;

	private Vector3 armAimPoint;

	private Quaternion grabberSpinStartRotation = Quaternion.identity;

	private float grabberSpinAngle;

	private bool grabberSpinActive;

	private float grabberSpinSettleTimer;

	private float grabberSpinSettleDuration;

	private float grabBuildUpTimer;

	private bool grabBuildUpStarted;

	private Vector3 launchDirection = Vector3.forward;

	private Quaternion armAimStartRotation = Quaternion.identity;

	private bool armAimCaptured;

	private State armAimCapturedState;

	private Quaternion armAimFrom = Quaternion.identity;

	private Quaternion armAimTo = Quaternion.identity;

	private float armAimLerp = 1f;

	private float armAimAnimDuration = 0.2f;

	private bool armAimEndSoundPlayed = true;

	private MegaBotArmPose armPoseRight = new MegaBotArmPose();

	private EnemyParent targetEnemyParent;

	public LineBetweenTwoPoints grabBeam;

	public Transform eyeLeftBeamOrigin;

	public Transform eyeRightBeamOrigin;

	public float screenShakeDistanceMin = 8f;

	public float screenShakeDistanceMax = 35f;

	public float screenShakePlatformRumble = 0.4f;

	public float screenShakeBeamRumble = 0.3f;

	public List<Transform> shakeParents = new List<Transform>();

	public SpringVector3 shakeSpringSettings = new SpringVector3
	{
		speed = 45f,
		damping = 0.25f
	};

	public float shakeVelocityInfluence = 0.15f;

	public float shakeOffsetMax = 0.5f;

	public SpringVector3 shakeRotationSpringSettings = new SpringVector3
	{
		speed = 45f,
		damping = 0.25f
	};

	public float shakeRotationInfluence = 0.03f;

	public float shakeRotationMax = 25f;

	public float shakeRotationEventScale = 10f;

	public float shakeVibrationAmount = 0.02f;

	public float shakeVibrationRotationAmount = 0.75f;

	public float shakeVibrationFrequency = 25f;

	public float shakeVibrationFullAngularSpeed = 90f;

	public float shakeVibrationResponse = 4f;

	private List<MegaBotShakeCenter> shakeCenters = new List<MegaBotShakeCenter>();

	private float shakeVibrationStrength;

	private float shakeVibrationYawPrevious;

	public ParticleSystem particleMetalSparks;

	public float sparkRateMax = 250f;

	public float sparkPlatformRadius = 2f;

	public float sparkFullAngularSpeed = 90f;

	private List<MegaBotSparkJoint> sparkJoints = new List<MegaBotSparkJoint>();

	private ParticleSystem.EmissionModule sparkEmission;

	private bool hasSparks;

	private float sparkPlatformYawPrevious;

	public ParticleSystem particleDust;

	public float dustRateMax = 40f;

	public float dustFullAngularSpeed = 90f;

	[Range(0f, 1f)]
	public float dustHeightFraction = 0.5f;

	private List<MegaBotSparkJoint> dustJoints = new List<MegaBotSparkJoint>();

	private ParticleSystem.EmissionModule dustEmission;

	private bool hasDust;

	public float playerTurnAngleThreshold = 20f;

	public float playerMoveDistanceThreshold = 0.1f;

	public float playerMoveWindowTime = 0.5f;

	public float physMoveSpeedThreshold = 0.3f;

	public float enemyMoveTriggerTime = 1f;

	public float physMoveTriggerTime = 2f;

	public int enemyGrabCountMin = 3;

	public int enemyGrabCountMax = 6;

	public float enemyGrabCooldownTime = 300f;

	private List<MegaBotMoveTracker> moveTrackers = new List<MegaBotMoveTracker>();

	private int enemyGrabsRemaining;

	private float enemyGrabCooldownTimer;

	public float pullForceMaxSpeed = 5f;

	public float stuckPhaseDuration = 1f;

	public float stuckPushForce = 6f;

	public float dislodgeBackwardForce = 8f;

	public float dislodgeUpForce = 6f;

	private bool stuckActive;

	private bool stuckPhaseDislodge;

	private float stuckPhaseTimer;

	private float stuckNotClosingTimer;

	private float stuckPrevDistance = float.MaxValue;

	private Vector3 stuckPushDirection;

	public Sound soundSqueak;

	public Transform audioPositionTransform;

	public Sound soundStartMove;

	public Sound soundEndMove;

	public Sound soundEyeStartMove;

	public Sound soundEyeEndMove;

	public Sound soundMovingLoop;

	public Sound soundPlatformStartMove;

	public Sound soundPlatformEndMove;

	public Sound soundPlatformRotatingLoop;

	public Sound soundWakeUp;

	public Sound soundEyeFlicker;

	public Sound soundGreenLight;

	public Sound soundThree;

	public Sound soundTwo;

	public Sound soundOne;

	public Sound soundEvilGrab;

	public Sound soundBuildUp;

	public Sound soundBeamGrab;

	public Sound soundBeamGrabLoop;

	public Sound soundLaunch;

	public Sound soundGoBackToGreenLight;

	public Sound soundShutDown;

	private float beamGrabLoopTimer;

	private PhysGrabObject targetPhysObject;

	private PlayerAvatar targetPlayer;

	private bool targetWasPlayer;

	private int countdownIndex;

	private LayerMask levelObstructMask;

	private readonly RaycastHit[] visionRaycastHits = new RaycastHit[16];

	private bool hasPlatform;

	private bool hasJaw;

	private bool hasGrabber;

	private bool hasEyeLight;

	private bool hasArm;

	private bool hasClaw;

	private void Awake()
	{
		photonView = GetComponent<PhotonView>();
		levelObstructMask = LayerMask.GetMask("Default");
		roomVolumeMask = LayerMask.GetMask("RoomVolume");
		if (!eyeVisionTransform)
		{
			eyeVisionTransform = base.transform;
		}
		hasPlatform = platformTransform;
		if (hasPlatform)
		{
			platformYawCurrent = platformTransform.localEulerAngles.y;
			platformYawTarget = platformYawCurrent;
		}
		hasJaw = (bool)jawTopTransform && (bool)jawBottomTransform;
		if (hasJaw)
		{
			JawDriversBuild();
			jawTopStartRotation = jawTopTransform.localRotation;
		}
		hasGrabber = (bool)grabberAimTransform && (bool)grabberHoldTransform && (bool)grabberBeamOriginTransform;
		hasArm = (bool)armAimTransform && (bool)armPoseTransform;
		if (hasArm)
		{
			armAimStartRotation = armAimTransform.localRotation;
			armPoseRight.startRotation = armPoseTransform.localRotation;
			armPoseRight.poseCurrent = armPoseRight.startRotation;
			armPoseRight.poseNew = armPoseRight.startRotation;
		}
		hasClaw = grabberClawRootTransform;
		if (hasClaw)
		{
			grabberSpinStartRotation = grabberClawRootTransform.localRotation;
		}
		if (!audioPositionTransform)
		{
			audioPositionTransform = eyeVisionTransform;
		}
		if (!ttsSpeech)
		{
			TTSMouthCreate();
		}
		hasTTS = ttsSpeech;
		if (hasTTS)
		{
			ttsAudioSource = ttsSpeech.GetComponentInParent<AudioSource>();
		}
		if ((bool)eyeLeftRenderer)
		{
			eyeMaterials.Add(eyeLeftRenderer.material);
		}
		if ((bool)eyeRightRenderer)
		{
			eyeMaterials.Add(eyeRightRenderer.material);
		}
		for (int i = 0; i < eyeMaterials.Count; i++)
		{
			eyeMaterials[i].SetVector(grimeShiftID, new Vector4((float)i * 0.53f, (float)i * 0.31f, 0f, 0f));
		}
		if (eyeMaterials.Count > 0)
		{
			if (eyeMaterials[0].HasProperty(apertureSizeID))
			{
				eyeIrisSizeBase = eyeMaterials[0].GetFloat(apertureSizeID);
				eyeFireIntensityBase = eyeMaterials[0].GetFloat(fireIntensityID);
				eyeFireColorBase = eyeMaterials[0].GetColor(fireColorID);
				eyeTubeColorBase = eyeMaterials[0].GetColor(tubeColorID);
			}
			else
			{
				Debug.LogWarning("mega semibot: eye material is not the mega semibot eyes shader, iris animation is gonna do nothing", this);
			}
		}
		eyeIrisSpring.lastPosition = eyeIrisSizeBase;
		eyeFireColorCurrent = eyeFireColorBase;
		eyeFireColorTarget = eyeFireColorBase;
		eyeTubeColorCurrent = eyeTubeColorBase;
		eyeTubeColorTarget = eyeTubeColorBase;
		hasEyeLight = eyeLight;
		if (hasEyeLight)
		{
			eyeLight.gameObject.SetActive(value: true);
		}
		poseParts.RemoveAll((MegaBotPosePart _part) => !_part.bone || _part.bone == eyeLeftTransform || _part.bone == eyeRightTransform);
		activationBoxes.RemoveAll((Transform _box) => !_box);
		LookEyesBuild();
		hasSparks = particleMetalSparks;
		if (hasSparks)
		{
			sparkEmission = particleMetalSparks.emission;
			particleMetalSparks.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
			SparkJointsBuild();
		}
		sparkPlatformYawPrevious = platformYawCurrent;
		shakeVibrationYawPrevious = platformYawCurrent;
		hasDust = particleDust;
		if (hasDust)
		{
			dustEmission = particleDust.emission;
			particleDust.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
			DustJointsBuild();
		}
		ShakeCentersBuild();
		FoliageSpheresBuild();
		FoliageSwayPartsBuild();
		MissingSetupWarnings();
	}

	private void Start()
	{
		FoliageSpheresRemove();
	}

	private void Update()
	{
		StateMachine();
		PoseTick();
		PoseLockTick();
		EyeLookTick();
		PlatformTick();
		EyesTick();
		EyeFlickerSoundTick();
		TTSMouthLogic();
		MouthTick();
		GrabberSpinTick();
		ArmPoseTick();
		ArmAimTick();
		ArmReachTick();
		SparkTick();
		DustTick();
		ShakeTick();
		FoliageSwayTick();
		GrabBuildUpParticlesStopLogic();
		PlayLoopSoundLogic();
		BotRoomVolumesFetchLogic();
		RecentActivitySenseLogic();
		EnemyGrabCooldownTick();
		FoliageAnchorTick();
		if (stateTimer <= stateTimerMax)
		{
			stateTimer += Time.deltaTime;
		}
	}

	private void FixedUpdate()
	{
		GrabPullPhysicsLogic();
	}

	private void OnDestroy()
	{
		foreach (Material eyeMaterial in eyeMaterials)
		{
			if ((bool)eyeMaterial)
			{
				UnityEngine.Object.Destroy(eyeMaterial);
			}
		}
	}

	private void StateDormant()
	{
		if (stateStart)
		{
			stateStart = false;
			stateTimerMax = 0f;
			EyesOffInstant();
			PoseNeutralApply(dormantNeckPitch);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && SemiFunc.PerSecond(5f, this) && AnyPlayerInActivationBox())
		{
			StateSet(State.WakeUp);
		}
	}

	private void StateWakeUp()
	{
		if (stateStart)
		{
			stateStart = false;
			stateTimerMax = 1.2f;
			stateTimer = 0f;
			soundWakeUp.Play(audioPositionTransform);
			PoseNeutralApply(0f);
			EyesFlickerOn(eyeColorGreen, eyeIrisScaleGreen, eyeFireScaleGreen);
			ShakeAll(0.125f);
			ScreenShakeImpact(eyeVisionTransform.position, 2f, 0.2f);
			ScreenShake(eyeVisionTransform.position, 1.5f, 0.5f);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && stateTimer >= stateTimerMax)
		{
			StateSet(State.GreenLightStart);
		}
	}

	private void StateGreenLightStart()
	{
		if (stateStart)
		{
			stateStart = false;
			stateTimerMax = 0.6f;
			stateTimer = 0f;
			soundGreenLight.Play(audioPositionTransform);
			EyesColorSet(eyeColorGreen, eyeIrisScaleGreen, eyeFireScaleGreen);
			MouthMove(0.4f, 0.5f);
			ScreenShakeImpact(eyeVisionTransform.position, 0.5f, 0.1f);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && stateTimer >= stateTimerMax)
		{
			StateSet(State.GreenLight);
		}
	}

	private void StateGreenLight()
	{
		if (stateStart)
		{
			stateStart = false;
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				stateTimerMax = UnityEngine.Random.Range(greenLightDurationMin, greenLightDurationMax);
			}
			stateTimer = 0f;
			greenSpinDirection = 0f - greenSpinDirection;
			PoseNeutralApply(0f);
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				if (ttsPhrasesGreen.Count > 0)
				{
					TTSSay(ttsPhrasesGreen[0]);
				}
				ttsPhraseTimer = UnityEngine.Random.Range(ttsGreenIntervalMin, ttsGreenIntervalMax);
			}
		}
		PlatformSpin(greenSpinDirection, platformGreenSpinSpeed);
		GreenLightEyesLogic();
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			TTSPhraseLogic(ttsPhrasesGreen, ttsGreenIntervalMin, ttsGreenIntervalMax);
			if (stateTimer >= stateTimerMax)
			{
				StateSet(State.GreenLightEnding);
			}
		}
	}

	private void StateGreenLightEnding()
	{
		if (stateStart)
		{
			stateStart = false;
			stateTimerMax = 3f;
			stateTimer = 0f;
			countdownIndex = 0;
			EyesColorSet(eyeColorYellow, eyeIrisScaleYellow, eyeFireScaleYellow);
		}
		CountdownLogic();
		PlatformSpin(greenSpinDirection, platformGreenSpinSpeed);
		GreenLightEyesLogic();
		if (SemiFunc.IsMasterClientOrSingleplayer() && stateTimer >= stateTimerMax)
		{
			StateSet(State.RedLight);
		}
	}

	private void StateRedLight()
	{
		if (stateStart)
		{
			stateStart = false;
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				stateTimerMax = UnityEngine.Random.Range(redLightDurationMin, redLightDurationMax);
			}
			stateTimer = 0f;
			EyesColorSet(eyeColorRed, eyeIrisScaleRed, eyeFireScaleRed);
			PoseNeutralApply(redLightNeckPitch);
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				MoveTrackersBuild();
				if (ttsPhrasesRed.Count > 0)
				{
					TTSSay(ttsPhrasesRed[0]);
				}
				ttsPhraseTimer = UnityEngine.Random.Range(ttsRedIntervalMin, ttsRedIntervalMax);
			}
		}
		PlatformSpin(greenSpinDirection, platformRedSpinSpeed);
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		MoveTrackersAdoptPlayersLogic();
		MoveTrackersLogic();
		if (currentState == State.RedLight)
		{
			TTSPhraseLogic(ttsPhrasesRed, ttsRedIntervalMin, ttsRedIntervalMax);
			if (stateTimer >= stateTimerMax)
			{
				StateSet(State.RedLightToGreenLight);
			}
		}
	}

	private void StateGrabStart()
	{
		if (stateStart)
		{
			stateStart = false;
			stateTimerMax = 5f;
			stateTimer = 0f;
			grabBuildUpStarted = false;
			grabBuildUpTimer = 0f;
			poseLockTimer = 0f;
			soundEvilGrab.Play(audioPositionTransform);
			MouthMove(1f, 0.8f);
			ShakeAll(0.2f);
			ScreenShakeImpact(eyeVisionTransform.position, 2f, 0.2f);
			ScreenShake(eyeVisionTransform.position, 1.5f, 0.4f);
		}
		if (!hasGrabber)
		{
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				StateSet(State.RedLightToGreenLight);
			}
			return;
		}
		if (!TargetValid())
		{
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				StateSet(State.RedLightToGreenLight);
			}
			return;
		}
		ArmAimPointSet(targetPhysObject.centerPoint);
		GrabBuildUpLogic();
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			GrabTargetStunLogic();
			PoseSet(targetPhysObject.centerPoint, 0.5f);
			if (grabBuildUpStarted && grabBuildUpTimer >= grabBuildUpDuration && (FacingTargetEnough() || stateTimer >= grabFaceForceTime))
			{
				StateSet(State.GrabPullIn);
			}
			else if (stateTimer >= stateTimerMax)
			{
				StateSet(State.RedLightToGreenLight);
			}
		}
	}

	private void StateGrabPullIn()
	{
		if (stateStart)
		{
			stateStart = false;
			stateTimerMax = 12f;
			stateTimer = 0f;
			StuckReset();
			soundBeamGrab.Play(grabberBeamOriginTransform);
			ScreenShakeImpact(grabberBeamOriginTransform.position, 1f, 0.1f);
		}
		if (!TargetValid())
		{
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				StateSet(State.RedLightToGreenLight);
			}
			return;
		}
		ArmAimPointSet(targetPhysObject.centerPoint);
		BeamGrabLoop();
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			GrabTargetStunLogic();
			if (Vector3.Distance(targetPhysObject.centerPoint, grabberHoldTransform.position) <= grabCloseDistance)
			{
				StateSet(State.GrabGotoLaunchPose);
			}
			else if (stateTimer >= stateTimerMax)
			{
				StateSet(State.RedLightToGreenLight);
			}
		}
	}

	private void StateGrabGotoLaunchPose()
	{
		if (stateStart)
		{
			stateStart = false;
			stateTimerMax = 4f;
			stateTimer = 0f;
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				LaunchDirectionPick();
			}
		}
		if (!TargetValid())
		{
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				StateSet(State.RedLightToGreenLight);
			}
			return;
		}
		ArmAimPointSet(grabberBeamOriginTransform.position + launchDirection * 10f);
		BeamGrabLoop();
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			GrabTargetStunLogic();
			PoseSet(eyeVisionTransform.position + launchDirection * 10f, 0.5f);
			if ((ArmAimAligned() && platformMoveState == PlatformMoveState.Idle) || stateTimer >= stateTimerMax)
			{
				StateSet(State.GrabLaunch);
			}
		}
	}

	private void StateGrabLaunch()
	{
		if (stateStart)
		{
			stateStart = false;
			stateTimerMax = 0.5f;
			stateTimer = 0f;
			soundLaunch.Play(grabberBeamOriginTransform);
			MouthMove(1f, 0.5f);
			ShakeAll(0.3f);
			ScreenShakeImpact(grabberBeamOriginTransform.position, 3f, 0.25f);
			ScreenShake(grabberBeamOriginTransform.position, 2f, 0.5f);
			if (SemiFunc.IsMasterClientOrSingleplayer() && TargetValid())
			{
				LaunchTarget();
			}
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && stateTimer >= stateTimerMax)
		{
			StateSet(State.RedLightToGreenLight);
		}
	}

	private void StateRedLightToGreenLight()
	{
		if (stateStart)
		{
			stateStart = false;
			stateTimerMax = 1.5f;
			stateTimer = 0f;
			soundGoBackToGreenLight.Play(audioPositionTransform);
			PoseNeutralApply(0f);
			TargetClearLocal();
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && stateTimer >= stateTimerMax)
		{
			if (recentActivityTimer > 0f)
			{
				StateSet(State.GreenLightStart);
			}
			else
			{
				StateSet(State.Shutdown);
			}
		}
	}

	private void StateShutdown()
	{
		if (stateStart)
		{
			stateStart = false;
			stateTimerMax = 1.2f;
			stateTimer = 0f;
			soundShutDown.Play(audioPositionTransform);
			EyesFlickerOff();
			PoseNeutralApply(0f);
			ScreenShakeImpact(eyeVisionTransform.position, 1.5f, 0.2f);
			ScreenShake(eyeVisionTransform.position, 1f, 0.5f);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && stateTimer >= stateTimerMax)
		{
			StateSet(State.Dormant);
		}
	}

	private void StateMachine()
	{
		switch (currentState)
		{
		case State.Dormant:
			StateDormant();
			break;
		case State.WakeUp:
			StateWakeUp();
			break;
		case State.GreenLightStart:
			StateGreenLightStart();
			break;
		case State.GreenLight:
			StateGreenLight();
			break;
		case State.GreenLightEnding:
			StateGreenLightEnding();
			break;
		case State.RedLight:
			StateRedLight();
			break;
		case State.GrabStart:
			StateGrabStart();
			break;
		case State.GrabPullIn:
			StateGrabPullIn();
			break;
		case State.GrabGotoLaunchPose:
			StateGrabGotoLaunchPose();
			break;
		case State.GrabLaunch:
			StateGrabLaunch();
			break;
		case State.RedLightToGreenLight:
			StateRedLightToGreenLight();
			break;
		case State.Shutdown:
			StateShutdown();
			break;
		}
	}

	public void StateSet(State _newState)
	{
		if (currentState != _newState && SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (CanRPC())
			{
				photonView.RPC("StateSetRPC", RpcTarget.All, (int)_newState);
			}
			else
			{
				StateSetRPC((int)_newState);
			}
		}
	}

	private void MissingSetupWarnings()
	{
		if (!photonView)
		{
			Debug.LogWarning("mega semibot: no photonview, rpcs run locally only", this);
		}
		if (!hasPlatform)
		{
			Debug.LogWarning("mega semibot: no platform transform, platform rotation off", this);
		}
		if (!hasJaw)
		{
			Debug.LogWarning("mega semibot: jaw transforms missing, mouth off", this);
		}
		if (!hasTTS)
		{
			Debug.LogWarning("mega semibot: tts mouth creation failed, no voice", this);
		}
		if (!hasGrabber)
		{
			Debug.LogWarning("mega semibot: grabber refs missing, grabbing off", this);
		}
		if (!hasArm)
		{
			Debug.LogWarning("mega semibot: arm refs missing, arm aiming off", this);
		}
		if (!hasClaw)
		{
			Debug.LogWarning("mega semibot: no grabber claw root, hand spin off", this);
		}
		if (!hasSparks)
		{
			Debug.LogWarning("mega semibot: no metal sparks particle assigned, sparks off", this);
		}
		if (!hasDust)
		{
			Debug.LogWarning("mega semibot: no dust particle assigned, falling dust off", this);
		}
		if (hasDust && dustJoints.Count == 0)
		{
			Debug.LogWarning("mega semibot: no joints made it past the dust height cutoff, lower dust height fraction", this);
		}
		if (shakeCenters.Count == 0)
		{
			Debug.LogWarning("mega semibot: shake parents list is empty, press create shake parents on the prefab and save it", this);
		}
		if (!hasEyeLight)
		{
			Debug.LogWarning("mega semibot: no eye light assigned", this);
		}
		if (eyeMaterials.Count == 0)
		{
			Debug.LogWarning("mega semibot: no eye renderers, eye shader animation off", this);
		}
		if (activationBoxes.Count == 0)
		{
			Debug.LogWarning("mega semibot: no activation boxes, falling back to range checks", this);
		}
		if (poseParts.Count == 0)
		{
			Debug.LogWarning("mega semibot: no pose parts with bones, posing off", this);
		}
		if (lookEyes.Count == 0)
		{
			Debug.LogWarning("mega semibot: eye transforms missing, eye look off", this);
		}
		if (!bounceAffectPrefab.IsValid())
		{
			Debug.LogWarning("mega semibot: no bounce affect prefab, launch skips the bounce", this);
		}
		if (foliageSwayParts.Count == 0)
		{
			Debug.LogWarning("mega semibot: no foilage small/medium/rigid transforms found, foliage sway off", this);
		}
		FoliageBakeWarning();
	}

	private bool CanRPC()
	{
		if (SemiFunc.IsMultiplayer())
		{
			return photonView;
		}
		return false;
	}

	private bool PointInActivationBox(Vector3 _worldPosition)
	{
		if (activationBoxes.Count == 0)
		{
			return Vector3.Distance(eyeVisionTransform.position, _worldPosition) <= targetRange;
		}
		foreach (Transform activationBox in activationBoxes)
		{
			Vector3 vector = activationBox.InverseTransformPoint(_worldPosition);
			if (Mathf.Abs(vector.x) <= 0.5f && Mathf.Abs(vector.y) <= 0.5f && Mathf.Abs(vector.z) <= 0.5f)
			{
				return true;
			}
		}
		return false;
	}

	private bool PlayerInActivationBox(PlayerAvatar _player)
	{
		if (PointInActivationBox(_player.transform.position))
		{
			return true;
		}
		return PointInActivationBox(_player.PlayerVisionTarget.VisionTransform.position);
	}

	private bool AnyPlayerInActivationBox()
	{
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if (!item.isDisabled && PlayerInActivationBox(item))
			{
				return true;
			}
		}
		return false;
	}

	private void BotRoomVolumesFetchLogic()
	{
		if (botRoomVolumes.Count > 0 || !SemiFunc.LevelGenDone() || !SemiFunc.PerSecond(1f, this))
		{
			return;
		}
		Collider[] array = Physics.OverlapSphere(base.transform.position + Vector3.up, 1f, roomVolumeMask);
		foreach (Collider collider in array)
		{
			RoomVolume roomVolume = collider.GetComponent<RoomVolume>();
			if (!roomVolume)
			{
				roomVolume = collider.GetComponentInParent<RoomVolume>();
			}
			if ((bool)roomVolume && !botRoomVolumes.Contains(roomVolume))
			{
				botRoomVolumes.Add(roomVolume);
			}
		}
		if (botRoomVolumes.Count == 0 && !botRoomVolumesWarned)
		{
			botRoomVolumesWarned = true;
			Debug.LogWarning("mega semibot: found no room volume at my position, sticking to the activation box for everything", this);
		}
	}

	private bool PlayerInBotRoom(PlayerAvatar _player)
	{
		if (botRoomVolumes.Count == 0)
		{
			return PlayerInActivationBox(_player);
		}
		foreach (RoomVolume currentRoom in _player.RoomVolumeCheck.CurrentRooms)
		{
			if (botRoomVolumes.Contains(currentRoom))
			{
				return true;
			}
		}
		return false;
	}

	private bool AnyPlayerInBotRoom()
	{
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if (!item.isDisabled && PlayerInBotRoom(item))
			{
				return true;
			}
		}
		return false;
	}

	private void RecentActivitySenseLogic()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && currentState != State.Dormant)
		{
			if (recentActivityTimer > 0f)
			{
				recentActivityTimer -= Time.deltaTime;
			}
			if (SemiFunc.PerSecond(5f, this) && AnyPlayerInBotRoom())
			{
				recentActivityTimer = recentActivityGraceTime;
			}
		}
	}

	private void FoliageSpheresBuild()
	{
		foliageSpheres = GetComponentsInChildren<MegaSemibotFoliageSphere>(includeInactive: true);
		hasFoliage = foliageSpheres.Length != 0;
		foliageAnchor = (platformTransform ? platformTransform : base.transform);
	}

	private void FoliageSpheresRemove()
	{
		MegaSemibotFoliageSphere[] array = foliageSpheres;
		for (int i = 0; i < array.Length; i++)
		{
			UnityEngine.Object.Destroy(array[i].gameObject);
		}
		foliageSpheres = new MegaSemibotFoliageSphere[0];
		hasFoliage = false;
	}

	private void FoliageAnchorTick()
	{
		Shader.SetGlobalMatrix(foliageMatrixID, foliageAnchor.worldToLocalMatrix);
	}

	private List<MeshRenderer> BodyRenderersGet()
	{
		List<MeshRenderer> list = new List<MeshRenderer>();
		MeshRenderer[] componentsInChildren = GetComponentsInChildren<MeshRenderer>(includeInactive: true);
		foreach (MeshRenderer meshRenderer in componentsInChildren)
		{
			if ((bool)meshRenderer.sharedMaterial)
			{
				string text = meshRenderer.sharedMaterial.shader.name;
				if (text == "SemiWork/Mega Semibot Layered" || text == "SemiWork/Mega Semibot Platform")
				{
					list.Add(meshRenderer);
				}
			}
		}
		return list;
	}

	private List<Material> FoliageMaterialsGet()
	{
		List<Material> list = new List<Material>();
		foreach (MeshRenderer item in BodyRenderersGet())
		{
			if (!list.Contains(item.sharedMaterial))
			{
				list.Add(item.sharedMaterial);
			}
		}
		return list;
	}

	private void FoliageBakeWarning()
	{
		foreach (Material item in FoliageMaterialsGet())
		{
			if (item.IsKeywordEnabled("_FOLIAGE_ON") && !item.GetTexture(foliageBakedMaskID))
			{
				Debug.LogWarning("mega semibot: foliage is on but " + item.name + " has no baked mask, press bake foliage on the prefab", this);
			}
		}
	}

	private Vector3 VisionOriginGet()
	{
		if ((bool)eyeLeftBeamOrigin && (bool)eyeRightBeamOrigin)
		{
			return (eyeLeftBeamOrigin.position + eyeRightBeamOrigin.position) * 0.5f;
		}
		return eyeVisionTransform.position;
	}

	private bool VisionBlocked(Vector3 _targetPosition)
	{
		Vector3 vector = VisionOriginGet();
		Vector3 vector2 = _targetPosition - vector;
		float magnitude = vector2.magnitude;
		if (magnitude < 0.001f)
		{
			return false;
		}
		int num = Physics.RaycastNonAlloc(vector, vector2 / magnitude, visionRaycastHits, magnitude, levelObstructMask, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < num; i++)
		{
			if (!visionRaycastHits[i].collider.transform.IsChildOf(base.transform))
			{
				return true;
			}
		}
		return false;
	}

	private void PoseSet(Vector3 _lookPoint, float _lockTime)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && !(poseLockTimer > 0f))
		{
			if (CanRPC())
			{
				photonView.RPC("PoseSetRPC", RpcTarget.All, _lookPoint, _lockTime);
			}
			else
			{
				PoseSetRPC(_lookPoint, _lockTime);
			}
		}
	}

	private void PoseApply(Vector3 _lookPoint, float _lockTime)
	{
		Vector3 vector2;
		Vector3 vector = (vector2 = _lookPoint - eyeVisionTransform.position);
		vector2.y = 0f;
		if (vector2.sqrMagnitude < 0.001f)
		{
			vector2 = (hasPlatform ? platformTransform.forward : base.transform.forward);
		}
		Vector3 vector3 = base.transform.InverseTransformDirection(vector2.normalized);
		float yaw = Mathf.Atan2(vector3.x, vector3.z) * 57.29578f;
		float value = (0f - Mathf.Atan2(vector.y, vector2.magnitude)) * 57.29578f;
		value = Mathf.Clamp(value, 0f - posePitchClamp, posePitchClamp);
		PlatformYawTargetSet(yaw);
		PosePartsSet(value, 0f);
		lookTargetPosition = _lookPoint;
		lookTargetActive = true;
		poseLockTimer = posePartDelayMax + poseDurationMax + _lockTime;
		soundSqueak.Play(audioPositionTransform);
	}

	private void PoseNeutralApply(float _pitch)
	{
		PosePartsSet(_pitch, 0f);
		lookTargetActive = false;
		poseLockTimer = posePartDelayMax + poseDurationMax;
	}

	private void PosePartsSet(float _pitch, float _yaw)
	{
		float num = 0f;
		MegaBotPosePart megaBotPosePart = null;
		foreach (MegaBotPosePart posePart in poseParts)
		{
			posePart.startRotation = posePart.bone.localRotation;
			float num2 = UnityEngine.Random.Range(0f - posePart.noiseMaxDegrees, posePart.noiseMaxDegrees);
			float num3 = UnityEngine.Random.Range(0f - posePart.noiseMaxDegrees, posePart.noiseMaxDegrees);
			posePart.targetRotation = Quaternion.Euler(_pitch * posePart.pitchWeight + num2, _yaw * posePart.yawWeight + num3, 0f);
			posePart.delayTimer = UnityEngine.Random.Range(0f, posePartDelayMax);
			posePart.duration = UnityEngine.Random.Range(poseDurationMin, poseDurationMax);
			posePart.progress = 0f;
			posePart.started = false;
			posePart.playsEndSound = false;
			float num4 = posePart.delayTimer + posePart.duration;
			if (num4 > num)
			{
				num = num4;
				megaBotPosePart = posePart;
			}
		}
		if (megaBotPosePart != null)
		{
			megaBotPosePart.playsEndSound = true;
		}
		poseStartSoundPlayed = false;
		poseEndSoundPlayed = false;
	}

	private void PoseTick()
	{
		bool flag = false;
		foreach (MegaBotPosePart posePart in poseParts)
		{
			if (posePart.progress >= 1f)
			{
				continue;
			}
			flag = true;
			if (posePart.delayTimer > 0f)
			{
				posePart.delayTimer -= Time.deltaTime;
				continue;
			}
			if (!posePart.started)
			{
				posePart.started = true;
				PoseFirstMoverSound();
			}
			posePart.progress += Time.deltaTime / posePart.duration;
			if (posePart.progress > 1f)
			{
				posePart.progress = 1f;
			}
			posePart.bone.localRotation = Quaternion.SlerpUnclamped(posePart.startRotation, posePart.targetRotation, poseCurve.Evaluate(posePart.progress));
			if (posePart.playsEndSound && !poseEndSoundPlayed && posePart.progress >= 0.8f)
			{
				poseEndSoundPlayed = true;
				soundEndMove.Play(audioPositionTransform);
				ScreenShakeImpact(eyeVisionTransform.position, 0.75f, 0.1f);
			}
		}
		if (flag)
		{
			poseMovingLoopTimer = 0.1f;
		}
	}

	private void PoseFirstMoverSound()
	{
		if (!poseStartSoundPlayed)
		{
			poseStartSoundPlayed = true;
			soundStartMove.Play(audioPositionTransform);
		}
	}

	private void PoseLockTick()
	{
		if (poseLockTimer > 0f)
		{
			poseLockTimer -= Time.deltaTime;
		}
	}

	private void PlatformYawTargetSet(float _yaw)
	{
		if (!hasPlatform)
		{
			return;
		}
		if (platformSpinActive)
		{
			platformSpinActive = false;
			platformSpinTimer = 0f;
		}
		if (Mathf.Abs(Mathf.DeltaAngle(platformYawCurrent, _yaw)) < 1f)
		{
			platformYawTarget = _yaw;
			return;
		}
		platformYawTarget = _yaw;
		if (platformMoveState == PlatformMoveState.Idle || platformMoveState == PlatformMoveState.Settle)
		{
			platformMoveState = PlatformMoveState.Ramp;
			platformRampTimer = 0f;
			platformRampDuration = UnityEngine.Random.Range(platformRampDurationMin, platformRampDurationMax);
			soundPlatformStartMove.Play(platformTransform);
			PlatformYawSyncSend();
		}
	}

	private void PlatformYawSyncSend()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && CanRPC())
		{
			photonView.RPC("PlatformYawSyncRPC", RpcTarget.Others, platformYawCurrent);
		}
	}

	private void PlatformSpin(float _direction, float _speed)
	{
		platformSpinDirection = _direction;
		platformSpinSpeedCurrent = _speed;
		platformSpinTimer = 0.1f;
	}

	private void PlatformSpinTick()
	{
		if (platformSpinTimer <= 0f && platformSpinActive)
		{
			platformSpinActive = false;
			platformYawTarget = platformYawCurrent;
			PlatformSettleStart();
		}
		if (platformSpinTimer > 0f)
		{
			if (!platformSpinActive)
			{
				platformSpinActive = true;
				platformMoveState = PlatformMoveState.Rotate;
				soundPlatformStartMove.Play(platformTransform);
				PlatformYawSyncSend();
			}
			platformSpinTimer -= Time.deltaTime;
			platformYawCurrent += platformSpinDirection * platformSpinSpeedCurrent * Time.deltaTime;
			platformYawTarget = platformYawCurrent;
			platformLoopTimer = 0.2f;
			ScreenShake(platformTransform.position, screenShakePlatformRumble, 0.1f);
			platformTransform.localRotation = Quaternion.Euler(0f, platformYawCurrent + platformYawSyncOffset, 0f);
		}
	}

	private void PlatformYawSyncOffsetTick()
	{
		if (platformYawSyncOffset != 0f)
		{
			float num = Mathf.Max(platformYawSyncCorrectSpeed, Mathf.Abs(platformYawSyncOffset) * platformYawSyncCatchUpMultiplier);
			platformYawSyncOffset = Mathf.MoveTowards(platformYawSyncOffset, 0f, num * Time.deltaTime);
		}
	}

	private void PlatformTick()
	{
		if (!hasPlatform)
		{
			return;
		}
		PlatformYawSyncOffsetTick();
		PlatformSpinTick();
		if (platformSpinActive)
		{
			return;
		}
		float num = 0f;
		switch (platformMoveState)
		{
		case PlatformMoveState.Ramp:
		{
			platformRampTimer += Time.deltaTime;
			float speedMultiplier = platformStartCurve.Evaluate(Mathf.Clamp01(platformRampTimer / platformRampDuration));
			PlatformRotateStep(speedMultiplier);
			if (platformRampTimer >= platformRampDuration)
			{
				platformMoveState = PlatformMoveState.Rotate;
			}
			if (PlatformReachedTarget())
			{
				PlatformSettleStart();
			}
			break;
		}
		case PlatformMoveState.Rotate:
			PlatformRotateStep(1f);
			if (PlatformReachedTarget())
			{
				PlatformSettleStart();
			}
			break;
		case PlatformMoveState.Settle:
		{
			platformSettleTimer += Time.deltaTime;
			float num2 = Mathf.Clamp01(platformSettleTimer / platformSettleDuration);
			num = platformSettleCurve.Evaluate(num2) * platformSettleWobbleDegrees * Mathf.Sin(num2 * MathF.PI * 4f);
			if (platformSettleTimer >= platformSettleDuration)
			{
				platformMoveState = PlatformMoveState.Idle;
				platformYawCurrent = platformYawTarget;
				num = 0f;
			}
			break;
		}
		}
		platformTransform.localRotation = Quaternion.Euler(0f, platformYawCurrent + num + platformYawSyncOffset, 0f);
	}

	private void PlatformRotateStep(float _speedMultiplier)
	{
		float current = platformYawCurrent;
		platformYawCurrent = Mathf.MoveTowardsAngle(platformYawCurrent, platformYawTarget, platformRotateSpeed * _speedMultiplier * Time.deltaTime);
		if (Mathf.Abs(Mathf.DeltaAngle(current, platformYawCurrent)) > 0.01f)
		{
			platformLoopTimer = 0.2f;
			ScreenShake(platformTransform.position, screenShakePlatformRumble, 0.1f);
		}
	}

	private bool PlatformReachedTarget()
	{
		return Mathf.Abs(Mathf.DeltaAngle(platformYawCurrent, platformYawTarget)) < 0.5f;
	}

	private void PlatformSettleStart()
	{
		platformMoveState = PlatformMoveState.Settle;
		platformSettleTimer = 0f;
		platformSettleDuration = UnityEngine.Random.Range(platformRampDurationMin, platformRampDurationMax);
		soundPlatformEndMove.Play(platformTransform);
		ShakeAll(0.075f);
		ScreenShakeImpact(platformTransform.position, 1.5f, 0.15f);
		ScreenShake(platformTransform.position, 1f, 0.3f);
	}

	private void EyesFlickerOn(Color _color, float _irisScale, float _fireScale)
	{
		eyeColorCurrent = _color;
		eyeIrisScaleCurrent = _irisScale;
		eyeFireScaleCurrent = _fireScale;
		eyeFireColorTarget = StateTintedColor(eyeFireColorBase, _color);
		eyeTubeColorTarget = StateTintedColor(eyeTubeColorBase, _color);
		eyesOn = true;
		eyeFlickerOnTimer = 0f;
		eyeFlickerOffTimer = -1f;
		eyeFlickerSoundTimer = 0f;
	}

	private void EyesFlickerOff()
	{
		eyesOn = false;
		eyeFlickerOffTimer = 0f;
		eyeFlickerOnTimer = -1f;
		eyeFlickerSoundTimer = 0f;
	}

	private void EyesColorSet(Color _color, float _irisScale, float _fireScale)
	{
		eyeColorCurrent = _color;
		eyeIrisScaleCurrent = _irisScale;
		eyeFireScaleCurrent = _fireScale;
		eyeFireColorTarget = StateTintedColor(eyeFireColorBase, _color);
		eyeTubeColorTarget = StateTintedColor(eyeTubeColorBase, _color);
		eyesOn = true;
	}

	private Color StateTintedColor(Color _baseColor, Color _stateColor)
	{
		Color.RGBToHSV(_baseColor, out var H, out var S, out var V);
		Color.RGBToHSV(eyeColorGreen, out var H2, out var S2, out var V2);
		Color.RGBToHSV(_stateColor, out var H3, out V2, out S2);
		Color result = Color.HSVToRGB(Mathf.Repeat(H + H3 - H2, 1f), S, V, hdr: true);
		result.a = _baseColor.a;
		return result;
	}

	private void EyesOffInstant()
	{
		eyesOn = false;
		eyeFlickerOnTimer = -1f;
		eyeFlickerOffTimer = -1f;
	}

	private void EyeCountdownPulse()
	{
		eyeCountdownPulseTimer = 0f;
	}

	private void EyesTick()
	{
		float num = (eyesOn ? 1f : 0f);
		if (eyeFlickerOnTimer >= 0f)
		{
			eyeFlickerOnTimer += Time.deltaTime;
			float num2 = Mathf.Clamp01(eyeFlickerOnTimer / eyeFlickerDuration);
			num = eyeFlickerOnCurve.Evaluate(num2);
			if (num2 >= 1f)
			{
				eyeFlickerOnTimer = -1f;
			}
		}
		else if (eyeFlickerOffTimer >= 0f)
		{
			eyeFlickerOffTimer += Time.deltaTime;
			float num3 = Mathf.Clamp01(eyeFlickerOffTimer / eyeFlickerDuration);
			num = 1f - eyeFlickerOffCurve.Evaluate(num3);
			if (num3 >= 1f)
			{
				eyeFlickerOffTimer = -1f;
			}
		}
		float num4 = 0f;
		if (eyeCountdownPulseTimer >= 0f)
		{
			eyeCountdownPulseTimer += Time.deltaTime;
			float num5 = Mathf.Clamp01(eyeCountdownPulseTimer / eyeCountdownPulseDuration);
			num4 = eyeCountdownPulseCurve.Evaluate(num5);
			num *= 1f + num4 * eyeCountdownPulseAmount;
			if (num5 >= 1f)
			{
				eyeCountdownPulseTimer = -1f;
			}
		}
		float targetFloat = eyeIrisSizeBase * eyeIrisScaleCurrent * (1f - num4 * eyeCountdownIrisPunch);
		float irisSize = SemiFunc.SpringFloatGet(eyeIrisSpring, targetFloat);
		eyeFireCurrent = Mathf.Lerp(eyeFireCurrent, eyeFireIntensityBase * eyeFireScaleCurrent, Time.deltaTime * eyeFireLerpSpeed);
		eyeFireColorCurrent = Color.Lerp(eyeFireColorCurrent, eyeFireColorTarget, Time.deltaTime * eyeFireLerpSpeed);
		eyeTubeColorCurrent = Color.Lerp(eyeTubeColorCurrent, eyeTubeColorTarget, Time.deltaTime * eyeFireLerpSpeed);
		float t = 1f - Mathf.Clamp01(num);
		Color eyeColor = Color.Lerp(eyeColorCurrent, eyeColorOff, t);
		Color fireColor = Color.Lerp(eyeFireColorCurrent, eyeColorOff, t);
		float glow = Mathf.LinearToGammaSpace(Mathf.Lerp(eyeEmissionIntensity * num, eyeOffGlow, t));
		float fireIntensity = Mathf.Lerp(eyeFireCurrent * num, eyeOffFire, t);
		EyesApply(eyeColor, fireColor, glow, irisSize, fireIntensity, num);
	}

	private void EyesApply(Color _eyeColor, Color _fireColor, float _glow, float _irisSize, float _fireIntensity, float _multiplier)
	{
		if (_eyeColor == eyeAppliedColor && _fireColor == eyeAppliedFireColor && eyeTubeColorCurrent == eyeAppliedTubeColor && Mathf.Abs(_glow - eyeAppliedGlow) < 0.001f && Mathf.Abs(_irisSize - eyeAppliedIrisSize) < 0.001f && Mathf.Abs(_fireIntensity - eyeAppliedFireIntensity) < 0.001f && Mathf.Abs(_multiplier - eyeAppliedMultiplier) < 0.001f)
		{
			return;
		}
		eyeAppliedColor = _eyeColor;
		eyeAppliedFireColor = _fireColor;
		eyeAppliedTubeColor = eyeTubeColorCurrent;
		eyeAppliedGlow = _glow;
		eyeAppliedIrisSize = _irisSize;
		eyeAppliedFireIntensity = _fireIntensity;
		eyeAppliedMultiplier = _multiplier;
		foreach (Material eyeMaterial in eyeMaterials)
		{
			eyeMaterial.SetColor(eyeColorID, _eyeColor);
			eyeMaterial.SetColor(fireColorID, _fireColor);
			eyeMaterial.SetColor(tubeColorID, eyeTubeColorCurrent);
			eyeMaterial.SetFloat(irisGlowID, _glow);
			eyeMaterial.SetFloat(apertureSizeID, _irisSize);
			eyeMaterial.SetFloat(fireIntensityID, _fireIntensity);
		}
		if (hasEyeLight)
		{
			eyeLight.color = _eyeColor;
			eyeLight.intensity = eyeLightIntensityMax * _multiplier;
			eyeLight.enabled = _multiplier > 0.01f;
		}
	}

	private void EyeFlickerSoundTick()
	{
		if (!(eyeFlickerOnTimer >= 0f) && !(eyeFlickerOffTimer >= 0f))
		{
			eyeFlickerSoundTimer = 0f;
			return;
		}
		float num = ((eyeFlickerOnTimer >= 0f) ? eyeFlickerOnTimer : eyeFlickerOffTimer);
		float num2 = eyeFlickerSoundFrequency * eyeFlickerSoundCurve.Evaluate(Mathf.Clamp01(num / eyeFlickerDuration));
		if (num2 <= 0f)
		{
			eyeFlickerSoundTimer = 0f;
			return;
		}
		eyeFlickerSoundTimer -= Time.deltaTime;
		while (eyeFlickerSoundTimer <= 0f)
		{
			eyeFlickerSoundTimer += 1f / num2;
			soundEyeFlicker.Play(eyeVisionTransform);
		}
	}

	private void JawDriversBuild()
	{
		jawTopTransform = jawTopTransform.parent;
	}

	private void MouthMove(float _intensity, float _time)
	{
		mouthMoveIntensity = _intensity;
		mouthMoveTimer = _time;
	}

	private void MouthTick()
	{
		if (hasJaw)
		{
			if (mouthMoveTimer > 0f)
			{
				mouthMoveTimer -= Time.deltaTime;
			}
			MouthAnimateTick();
			MouthRetargetTick();
			float num = Mathf.Lerp(mouthAnimFrom, mouthAnimTo, poseCurve.Evaluate(mouthAnimLerp));
			jawTopTransform.localRotation = jawTopStartRotation * Quaternion.Euler((0f - num) * mouthOpenAngleMax, 0f, 0f);
		}
	}

	private void MouthAnimateTick()
	{
		if (!(mouthAnimLerp >= 1f))
		{
			mouthAnimLerp += Time.deltaTime / mouthAnimDuration;
			if (mouthAnimLerp > 1f)
			{
				mouthAnimLerp = 1f;
			}
			if (!mouthEndSoundPlayed && mouthAnimLerp >= 0.8f)
			{
				mouthEndSoundPlayed = true;
				soundEndMove.Play(jawBottomTransform);
			}
		}
	}

	private void MouthRetargetTick()
	{
		if (mouthAnimLerp < 1f)
		{
			return;
		}
		if (mouthCooldownTimer > 0f)
		{
			mouthCooldownTimer -= Time.deltaTime;
			return;
		}
		float num = MouthDesiredOpenGet();
		if (!(Mathf.Abs(num - mouthAnimTo) <= mouthRetargetAmount))
		{
			mouthAnimFrom = mouthAnimTo;
			mouthAnimTo = num;
			mouthAnimLerp = 0f;
			mouthAnimDuration = UnityEngine.Random.Range(poseDurationMin, poseDurationMax);
			mouthEndSoundPlayed = false;
			mouthCooldownTimer = UnityEngine.Random.Range(poseLockMin, poseLockMax) / eyeFrequencyMultiplier;
			soundStartMove.Play(jawBottomTransform);
		}
	}

	private float MouthDesiredOpenGet()
	{
		float num = ttsTalkOpenTarget;
		if (mouthMoveTimer > 0f)
		{
			float num2 = UnityEngine.Random.Range(0.2f, 1f) * mouthMoveIntensity;
			if (num2 > num)
			{
				num = num2;
			}
		}
		return num;
	}

	private void TTSSay(string _phrase)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && !string.IsNullOrEmpty(_phrase))
		{
			if (CanRPC())
			{
				photonView.RPC("TTSSayRPC", RpcTarget.All, _phrase);
			}
			else
			{
				TTSSayRPC(_phrase);
			}
		}
	}

	private void TTSSpeakLocal(string _phrase)
	{
		if (!hasTTS)
		{
			return;
		}
		string localeCode = "en-US";
		int num = -1;
		switch (_phrase)
		{
		case "three":
			num = 2;
			break;
		case "two":
			num = 1;
			break;
		case "one":
			num = 0;
			break;
		}
		int num2 = ttsPhrasesGreen.IndexOf(_phrase);
		if (num2 >= 0)
		{
			_phrase = ScriptedTTS.GetLine(ScriptedTTS.Group.MuseumGreen, num2, _phrase, out localeCode);
		}
		else
		{
			num2 = ttsPhrasesRed.IndexOf(_phrase);
			if (num2 >= 0)
			{
				_phrase = ScriptedTTS.GetLine(ScriptedTTS.Group.MuseumRed, num2, _phrase, out localeCode);
			}
		}
		if (num >= 0)
		{
			_phrase = ScriptedTTS.GetLine(ScriptedTTS.Group.MuseumCountdown, num, _phrase, out localeCode);
		}
		ttsSpeech.stop(allScheduled: true);
		string speechText = TTSFormatting.GetSpeechText(_phrase, localeCode);
		if (!string.IsNullOrWhiteSpace(speechText))
		{
			ttsSpeech.speak(ttsVoiceFrequency, SpeechSynth.VoicingSource.natural, speechText, bracketsAsPhonemes: true, _phrase);
		}
	}

	private void TTSPhraseLogic(List<string> _phrases, float _intervalMin, float _intervalMax)
	{
		if (_phrases.Count != 0)
		{
			if (ttsPhraseTimer > 0f)
			{
				ttsPhraseTimer -= Time.deltaTime;
				return;
			}
			ttsPhraseTimer = UnityEngine.Random.Range(_intervalMin, _intervalMax);
			TTSSay(_phrases[UnityEngine.Random.Range(0, _phrases.Count)]);
		}
	}

	private void TTSMouthLogic()
	{
		ttsTalkOpenTarget = 0f;
		if (hasTTS && (bool)ttsAudioSource && ttsAudioSource.isPlaying)
		{
			ttsAudioSource.GetSpectrumData(ttsAudioSpectrum, 0, FFTWindow.BlackmanHarris);
			float num = Mathf.Max(ttsAudioSpectrum) * 2f;
			if (!(num <= 0.005f))
			{
				ttsTalkOpenTarget = Mathf.Clamp01(num * ttsMouthLoudnessMultiplier);
			}
		}
	}

	private void TTSMouthCreate()
	{
		Transform parent = (jawBottomTransform ? jawBottomTransform.parent : base.transform);
		GameObject gameObject = new GameObject("TTS Mouth");
		gameObject.SetActive(value: false);
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		if ((bool)jawTopTransform && (bool)jawBottomTransform)
		{
			gameObject.transform.position = (jawTopTransform.position + jawBottomTransform.position) * 0.5f;
		}
		AudioSource audioSource = gameObject.AddComponent<AudioSource>();
		audioSource.playOnAwake = false;
		audioSource.spatialBlend = 1f;
		audioSource.dopplerLevel = 0f;
		audioSource.priority = 0;
		audioSource.minDistance = 12f;
		audioSource.maxDistance = 50f;
		audioSource.rolloffMode = AudioRolloffMode.Linear;
		audioSource.outputAudioMixerGroup = TTSMixerGroupGet();
		AudioEchoFilter audioEchoFilter = gameObject.AddComponent<AudioEchoFilter>();
		audioEchoFilter.delay = 180f;
		audioEchoFilter.decayRatio = 0.35f;
		audioEchoFilter.wetMix = 0.45f;
		audioEchoFilter.dryMix = 1f;
		AudioLowPassLogic audioLowPassLogic = gameObject.AddComponent<AudioLowPassLogic>();
		audioLowPassLogic.ForceStart = true;
		audioLowPassLogic.AlwaysActive = true;
		gameObject.GetComponent<AudioLowPassFilter>().cutoffFrequency = 22000f;
		ttsSpeech = gameObject.AddComponent<Speech>();
		ttsSpeech.voiceBaseFrequency = ttsVoiceFrequency;
		ttsSpeech.msPerSpeechFrame = 12;
		gameObject.SetActive(value: true);
	}

	private AudioMixerGroup TTSMixerGroupGet()
	{
		GameObject gameObject = Resources.Load<GameObject>("TTS");
		if ((bool)gameObject)
		{
			return gameObject.GetComponent<AudioSource>().outputAudioMixerGroup;
		}
		Debug.LogWarning("mega semibot: could not load the player tts prefab, tts source has no mixer group", this);
		return null;
	}

	private void GreenLightEyesLogic()
	{
		if (!SemiFunc.PerSecond(5f, this))
		{
			return;
		}
		PlayerAvatar playerAvatar = null;
		float num = 0f;
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if (!item.isDisabled && PlayerInBotRoom(item))
			{
				float num2 = Vector3.Distance(eyeVisionTransform.position, item.transform.position);
				if (!playerAvatar || num2 < num)
				{
					playerAvatar = item;
					num = num2;
				}
			}
		}
		if ((bool)playerAvatar)
		{
			lookTargetPosition = playerAvatar.PlayerVisionTarget.VisionTransform.position;
			lookTargetActive = true;
		}
		else
		{
			lookTargetActive = false;
		}
	}

	private void CountdownLogic()
	{
		if (countdownIndex == 0 && stateTimer >= 0f)
		{
			CountdownStep(soundThree, "three");
		}
		if (countdownIndex == 1 && stateTimer >= 1f)
		{
			CountdownStep(soundTwo, "two");
		}
		if (countdownIndex == 2 && stateTimer >= 2f)
		{
			CountdownStep(soundOne, "one");
		}
	}

	private void CountdownStep(Sound _countSound, string _countWord)
	{
		countdownIndex++;
		_countSound.Play(audioPositionTransform);
		TTSSpeakLocal(_countWord);
		EyeCountdownPulse();
		MouthMove(1f, 0.4f);
		ShakeAll(0.1f);
		ScreenShakeImpact(eyeVisionTransform.position, 1f, 0.1f);
	}

	private void MoveTrackersBuild()
	{
		moveTrackers.Clear();
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if (!item.isDisabled && PlayerInBotRoom(item))
			{
				MegaBotMoveTracker megaBotMoveTracker = new MegaBotMoveTracker();
				megaBotMoveTracker.player = item;
				megaBotMoveTracker.physObject = item.tumble.physGrabObject;
				megaBotMoveTracker.lastPosition = item.transform.position;
				megaBotMoveTracker.lastRotation = item.transform.rotation;
				megaBotMoveTracker.lastTumbling = item.isTumbling;
				megaBotMoveTracker.lastCrouching = item.isCrouching;
				megaBotMoveTracker.lastCrawling = item.isCrawling;
				if (item.isTumbling)
				{
					megaBotMoveTracker.lastPosition = megaBotMoveTracker.physObject.centerPoint;
					megaBotMoveTracker.lastRotation = megaBotMoveTracker.physObject.transform.rotation;
				}
				moveTrackers.Add(megaBotMoveTracker);
			}
		}
		foreach (PhysGrabObject item2 in SemiFunc.PhysGrabObjectGetAllWithinRange(targetRange, eyeVisionTransform.position))
		{
			if ((bool)item2.rb && !item2.GetComponentInParent<PlayerTumble>())
			{
				MegaBotMoveTracker megaBotMoveTracker2 = new MegaBotMoveTracker();
				megaBotMoveTracker2.physObject = item2;
				megaBotMoveTracker2.lastPosition = item2.centerPoint;
				if (item2.isEnemy)
				{
					megaBotMoveTracker2.enemyParent = item2.GetComponentInParent<EnemyParent>();
				}
				moveTrackers.Add(megaBotMoveTracker2);
			}
		}
	}

	private void MoveTrackersAdoptPlayersLogic()
	{
		if (!SemiFunc.PerSecond(5f, this))
		{
			return;
		}
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if (!item.isDisabled && PlayerInBotRoom(item) && !MoveTrackerForPlayerExists(item))
			{
				MegaBotMoveTracker megaBotMoveTracker = new MegaBotMoveTracker();
				megaBotMoveTracker.player = item;
				megaBotMoveTracker.physObject = item.tumble.physGrabObject;
				TrackerPlayerReseed(megaBotMoveTracker);
				moveTrackers.Add(megaBotMoveTracker);
			}
		}
	}

	private bool MoveTrackerForPlayerExists(PlayerAvatar _player)
	{
		foreach (MegaBotMoveTracker moveTracker in moveTrackers)
		{
			if (moveTracker.player == _player)
			{
				return true;
			}
		}
		return false;
	}

	private void MoveTrackersLogic()
	{
		MegaBotMoveTracker megaBotMoveTracker = null;
		MegaBotMoveTracker megaBotMoveTracker2 = null;
		MegaBotMoveTracker megaBotMoveTracker3 = null;
		foreach (MegaBotMoveTracker moveTracker in moveTrackers)
		{
			if (((bool)moveTracker.player && moveTracker.player.isDisabled) || (!moveTracker.player && !moveTracker.physObject))
			{
				continue;
			}
			if ((bool)moveTracker.player)
			{
				if (VisionBlocked(moveTracker.player.PlayerVisionTarget.VisionTransform.position))
				{
					TrackerPlayerReseed(moveTracker);
				}
				else if (TrackerPlayerMoving(moveTracker) && megaBotMoveTracker == null)
				{
					megaBotMoveTracker = moveTracker;
				}
				continue;
			}
			if (!TrackerPhysObjectMoving(moveTracker) || VisionBlocked(moveTracker.physObject.centerPoint))
			{
				moveTracker.movedTime = 0f;
				continue;
			}
			moveTracker.movedTime += Time.deltaTime;
			if (moveTracker.physObject.isEnemy)
			{
				if (EnemyGrabAllowed() && EnemyParentAlive(moveTracker.enemyParent) && moveTracker.movedTime >= enemyMoveTriggerTime && megaBotMoveTracker2 == null)
				{
					megaBotMoveTracker2 = moveTracker;
				}
			}
			else if (moveTracker.movedTime >= physMoveTriggerTime && megaBotMoveTracker3 == null)
			{
				megaBotMoveTracker3 = moveTracker;
			}
		}
		MegaBotMoveTracker megaBotMoveTracker4 = megaBotMoveTracker;
		if (megaBotMoveTracker4 == null)
		{
			megaBotMoveTracker4 = megaBotMoveTracker2;
		}
		if (megaBotMoveTracker4 == null)
		{
			megaBotMoveTracker4 = megaBotMoveTracker3;
		}
		if (megaBotMoveTracker4 != null && hasGrabber)
		{
			TargetSet(megaBotMoveTracker4.physObject, megaBotMoveTracker4.player);
			StateSet(State.GrabStart);
		}
	}

	private bool TrackerPlayerMoving(MegaBotMoveTracker _tracker)
	{
		PlayerAvatar player = _tracker.player;
		Vector3 vector = player.transform.position;
		Quaternion rotation = player.transform.rotation;
		if (player.isTumbling && (bool)_tracker.physObject)
		{
			vector = _tracker.physObject.centerPoint;
			rotation = _tracker.physObject.transform.rotation;
		}
		if (player.isTumbling != _tracker.lastTumbling)
		{
			TrackerPlayerReseed(_tracker);
			return false;
		}
		if (player.isMoving && !player.isTumbling)
		{
			return true;
		}
		bool num = player.isCrouching != _tracker.lastCrouching || player.isCrawling != _tracker.lastCrawling;
		_tracker.lastCrouching = player.isCrouching;
		_tracker.lastCrawling = player.isCrawling;
		if (num)
		{
			return true;
		}
		float magnitude = (vector - _tracker.lastPosition).magnitude;
		float num2 = Quaternion.Angle(_tracker.lastRotation, rotation);
		if (magnitude > playerMoveDistanceThreshold)
		{
			return true;
		}
		if (num2 > playerTurnAngleThreshold)
		{
			return true;
		}
		_tracker.moveWindowTimer += Time.deltaTime;
		if (_tracker.moveWindowTimer >= playerMoveWindowTime)
		{
			_tracker.moveWindowTimer = 0f;
			_tracker.lastPosition = vector;
			_tracker.lastRotation = rotation;
		}
		return false;
	}

	private void TrackerPlayerReseed(MegaBotMoveTracker _tracker)
	{
		PlayerAvatar player = _tracker.player;
		_tracker.lastPosition = player.transform.position;
		_tracker.lastRotation = player.transform.rotation;
		if (player.isTumbling && (bool)_tracker.physObject)
		{
			_tracker.lastPosition = _tracker.physObject.centerPoint;
			_tracker.lastRotation = _tracker.physObject.transform.rotation;
		}
		_tracker.lastTumbling = player.isTumbling;
		_tracker.lastCrouching = player.isCrouching;
		_tracker.lastCrawling = player.isCrawling;
		_tracker.moveWindowTimer = 0f;
		_tracker.movedTime = 0f;
	}

	private bool TrackerPhysObjectMoving(MegaBotMoveTracker _tracker)
	{
		Vector3 centerPoint = _tracker.physObject.centerPoint;
		float num = (centerPoint - _tracker.lastPosition).magnitude / Time.deltaTime;
		_tracker.lastPosition = centerPoint;
		return num > physMoveSpeedThreshold;
	}

	private void LookEyesBuild()
	{
		LookEyeAdd(eyeLeftTransform);
		LookEyeAdd(eyeRightTransform);
	}

	private void LookEyeAdd(Transform _eyeBone)
	{
		if ((bool)_eyeBone)
		{
			MegaBotEye megaBotEye = new MegaBotEye();
			megaBotEye.bone = _eyeBone;
			megaBotEye.cooldownTimer = UnityEngine.Random.Range(0f, poseLockMax / eyeFrequencyMultiplier);
			lookEyes.Add(megaBotEye);
		}
	}

	private void EyeLookTick()
	{
		foreach (MegaBotEye lookEye in lookEyes)
		{
			EyeAnimateTick(lookEye);
			EyeRetargetTick(lookEye);
		}
	}

	private void EyeAnimateTick(MegaBotEye _eye)
	{
		if (!(_eye.animLerp >= 1f))
		{
			_eye.animLerp += Time.deltaTime / _eye.animDuration;
			if (_eye.animLerp > 1f)
			{
				_eye.animLerp = 1f;
			}
			_eye.bone.localRotation = Quaternion.SlerpUnclamped(_eye.animFrom, _eye.animTo, poseCurve.Evaluate(_eye.animLerp));
			if (!_eye.endSoundPlayed && _eye.animLerp >= 0.8f)
			{
				_eye.endSoundPlayed = true;
				soundEyeEndMove.Play(_eye.bone);
			}
		}
	}

	private void EyeRetargetTick(MegaBotEye _eye)
	{
		if (_eye.animLerp < 1f)
		{
			return;
		}
		if (_eye.cooldownTimer > 0f)
		{
			_eye.cooldownTimer -= Time.deltaTime;
			return;
		}
		Quaternion animTo = EyeLookRotationGet(_eye.bone);
		if (!(Quaternion.Angle(_eye.animTo, animTo) <= eyeRetargetAngle))
		{
			_eye.animFrom = _eye.bone.localRotation;
			_eye.animTo = animTo;
			_eye.animLerp = 0f;
			_eye.animDuration = UnityEngine.Random.Range(poseDurationMin, poseDurationMax);
			_eye.endSoundPlayed = false;
			_eye.cooldownTimer = UnityEngine.Random.Range(poseLockMin, poseLockMax) / eyeFrequencyMultiplier;
			soundEyeStartMove.Play(_eye.bone);
		}
	}

	private Quaternion EyeLookRotationGet(Transform _eyeBone)
	{
		if (!lookTargetActive)
		{
			return Quaternion.identity;
		}
		Vector3 direction = lookTargetPosition - _eyeBone.position;
		if (direction.sqrMagnitude < 0.001f)
		{
			return Quaternion.identity;
		}
		direction = SemiFunc.ClampDirection(direction, _eyeBone.parent.forward, eyeConeClamp);
		Quaternion quaternion = Quaternion.LookRotation(direction);
		Vector3 eulerAngles = (Quaternion.Inverse(_eyeBone.parent.rotation) * quaternion).eulerAngles;
		if (eulerAngles.x > 180f)
		{
			eulerAngles.x -= 360f;
		}
		if (eulerAngles.y > 180f)
		{
			eulerAngles.y -= 360f;
		}
		float x = Mathf.Clamp(eulerAngles.x + UnityEngine.Random.Range(0f - eyeNoiseDegrees, eyeNoiseDegrees), 0f - eyePitchClamp, eyePitchClamp);
		float y = Mathf.Clamp(eulerAngles.y + UnityEngine.Random.Range(0f - eyeNoiseDegrees, eyeNoiseDegrees), 0f - eyeYawClamp, eyeYawClamp);
		return Quaternion.Euler(x, y, 0f);
	}

	private void ShakeCentersBuild()
	{
		foreach (Transform shakeParent in shakeParents)
		{
			if ((bool)shakeParent)
			{
				MegaBotShakeCenter megaBotShakeCenter = new MegaBotShakeCenter();
				megaBotShakeCenter.transform = shakeParent;
				megaBotShakeCenter.baseLocalPosition = shakeParent.localPosition;
				megaBotShakeCenter.previousPosition = shakeParent.position;
				megaBotShakeCenter.baseLocalRotation = shakeParent.localRotation;
				megaBotShakeCenter.previousParentRotation = shakeParent.parent.rotation;
				megaBotShakeCenter.nested = ShakeCenterIsNested(shakeParent);
				megaBotShakeCenter.vibrationSeed = UnityEngine.Random.Range(0f, 1000f);
				shakeCenters.Add(megaBotShakeCenter);
			}
		}
	}

	private bool ShakeCenterIsNested(Transform _shakeParent)
	{
		Transform parent = _shakeParent.parent;
		while ((bool)parent)
		{
			if (shakeParents.Contains(parent))
			{
				return true;
			}
			parent = parent.parent;
		}
		return false;
	}

	private void ShakeTick()
	{
		if (Time.deltaTime <= 0f)
		{
			return;
		}
		ShakeVibrationStrengthTick();
		foreach (MegaBotShakeCenter shakeCenter in shakeCenters)
		{
			ShakeCenterPositionTick(shakeCenter);
			ShakeCenterRotationTick(shakeCenter);
		}
	}

	private void ShakeVibrationStrengthTick()
	{
		if (hasPlatform)
		{
			float y = platformTransform.localEulerAngles.y;
			float f = Mathf.DeltaAngle(shakeVibrationYawPrevious, y);
			shakeVibrationYawPrevious = y;
			float num = Mathf.Clamp01(Mathf.Abs(f) / Time.deltaTime / Mathf.Max(shakeVibrationFullAngularSpeed, 0.01f));
			shakeVibrationStrength = Mathf.Lerp(shakeVibrationStrength, num, Time.deltaTime * shakeVibrationResponse);
		}
	}

	private Vector3 ShakeVibrationSampleGet(float _seed)
	{
		float x = Time.time * shakeVibrationFrequency;
		return new Vector3(Mathf.PerlinNoise(x, _seed) - 0.5f, Mathf.PerlinNoise(x, _seed + 17.3f) - 0.5f, Mathf.PerlinNoise(x, _seed + 39.7f) - 0.5f) * 2f;
	}

	private Vector3 ShakeCenterVibrationPositionGet(MegaBotShakeCenter _center)
	{
		if (shakeVibrationStrength < 0.01f)
		{
			return Vector3.zero;
		}
		return ShakeVibrationSampleGet(_center.vibrationSeed) * shakeVibrationAmount * shakeVibrationStrength;
	}

	private Vector3 ShakeCenterVibrationRotationGet(MegaBotShakeCenter _center)
	{
		if (shakeVibrationStrength < 0.01f)
		{
			return Vector3.zero;
		}
		return ShakeVibrationSampleGet(_center.vibrationSeed + 63.1f) * shakeVibrationRotationAmount * shakeVibrationStrength;
	}

	private void ShakeCenterPositionTick(MegaBotShakeCenter _center)
	{
		Vector3 vector = _center.transform.parent.TransformPoint(_center.baseLocalPosition);
		Vector3 vector2 = (vector - _center.previousPosition) / Time.deltaTime;
		_center.previousPosition = vector;
		Vector3 vector3 = vector2 - _center.fakeVelocity;
		_center.fakeVelocity = vector2;
		if (!_center.nested && vector3.sqrMagnitude > 0.0001f)
		{
			_center.spring.springVelocity -= vector3 * shakeVelocityInfluence * shakeSpringSettings.speed;
		}
		_center.spring.speed = shakeSpringSettings.speed;
		_center.spring.damping = shakeSpringSettings.damping;
		Vector3 vector4 = SemiFunc.SpringVector3Get(_center.spring, Vector3.zero);
		if (vector4.sqrMagnitude > shakeOffsetMax * shakeOffsetMax)
		{
			vector4 = Vector3.ClampMagnitude(vector4, shakeOffsetMax);
			_center.spring.lastPosition = vector4;
		}
		_center.transform.localPosition = _center.baseLocalPosition + _center.transform.parent.InverseTransformVector(vector4 + ShakeCenterVibrationPositionGet(_center));
	}

	private void ShakeCenterRotationTick(MegaBotShakeCenter _center)
	{
		Quaternion rotation = _center.transform.parent.rotation;
		Quaternion quaternion = rotation * Quaternion.Inverse(_center.previousParentRotation);
		_center.previousParentRotation = rotation;
		quaternion.ToAngleAxis(out var angle, out var axis);
		if (angle > 180f)
		{
			angle -= 360f;
		}
		Vector3 vector = axis * (angle / Time.deltaTime);
		Vector3 direction = vector - _center.fakeAngularVelocity;
		_center.fakeAngularVelocity = vector;
		if (!_center.nested && direction.sqrMagnitude > 0.01f)
		{
			Vector3 vector2 = _center.transform.parent.InverseTransformDirection(direction);
			_center.rotationSpring.springVelocity -= vector2 * shakeRotationInfluence * shakeRotationSpringSettings.speed;
		}
		_center.rotationSpring.speed = shakeRotationSpringSettings.speed;
		_center.rotationSpring.damping = shakeRotationSpringSettings.damping;
		Vector3 vector3 = SemiFunc.SpringVector3Get(_center.rotationSpring, Vector3.zero);
		if (vector3.sqrMagnitude > shakeRotationMax * shakeRotationMax)
		{
			vector3 = Vector3.ClampMagnitude(vector3, shakeRotationMax);
			_center.rotationSpring.lastPosition = vector3;
		}
		_center.transform.localRotation = _center.baseLocalRotation * Quaternion.Euler(vector3 + ShakeCenterVibrationRotationGet(_center));
	}

	private void ScreenShake(Vector3 _position, float _strength, float _duration)
	{
		SemiFunc.CameraShakeDistance(_position, _strength, _duration, screenShakeDistanceMin, screenShakeDistanceMax);
	}

	private void ScreenShakeImpact(Vector3 _position, float _strength, float _duration)
	{
		SemiFunc.CameraShakeImpactDistance(_position, _strength, _duration, screenShakeDistanceMin, screenShakeDistanceMax);
	}

	public void ShakeAll(float _amount)
	{
		foreach (MegaBotShakeCenter shakeCenter in shakeCenters)
		{
			shakeCenter.spring.springVelocity += UnityEngine.Random.insideUnitSphere * _amount * shakeSpringSettings.speed;
			shakeCenter.rotationSpring.springVelocity += UnityEngine.Random.insideUnitSphere * _amount * shakeRotationEventScale * shakeRotationSpringSettings.speed;
		}
		FoliageSwayKick(_amount);
	}

	private void FoliageSwayPartsBuild()
	{
		Transform[] componentsInChildren = GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform in componentsInChildren)
		{
			MegaBotFoliageSwaySettings megaBotFoliageSwaySettings = FoliageSwaySettingsGet(transform.name);
			if (megaBotFoliageSwaySettings != null)
			{
				MegaBotFoliageSwayPart megaBotFoliageSwayPart = new MegaBotFoliageSwayPart();
				megaBotFoliageSwayPart.transform = transform;
				megaBotFoliageSwayPart.settings = megaBotFoliageSwaySettings;
				megaBotFoliageSwayPart.baseLocalRotation = transform.localRotation;
				megaBotFoliageSwayPart.tipLocalPosition = FoliageSwayTipLocalGet(transform);
				megaBotFoliageSwayPart.previousTipPosition = FoliageSwayBaseTipPositionGet(megaBotFoliageSwayPart);
				foliageSwayParts.Add(megaBotFoliageSwayPart);
			}
		}
	}

	private MegaBotFoliageSwaySettings FoliageSwaySettingsGet(string _transformName)
	{
		if (_transformName.StartsWith("Foilage Small"))
		{
			return foliageSwaySmall;
		}
		if (_transformName.StartsWith("Foilage Medium"))
		{
			return foliageSwayMedium;
		}
		if (_transformName.StartsWith("Foilage Rigid"))
		{
			return foliageSwayRigid;
		}
		return null;
	}

	private Vector3 FoliageSwayTipLocalGet(Transform _foliage)
	{
		Transform[] componentsInChildren = _foliage.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform in componentsInChildren)
		{
			if (!(transform == _foliage) && transform.name.StartsWith("Foilage Tip"))
			{
				return _foliage.InverseTransformPoint(transform.position);
			}
		}
		Debug.LogWarning("mega semibot: " + _foliage.name + " has no foilage tip child, swaying around a fake 1m lever", _foliage);
		return Vector3.up;
	}

	private Vector3 FoliageSwayBaseTipPositionGet(MegaBotFoliageSwayPart _part)
	{
		Vector3 position = _part.transform.localPosition + _part.baseLocalRotation * Vector3.Scale(_part.transform.localScale, _part.tipLocalPosition);
		return _part.transform.parent.TransformPoint(position);
	}

	private void FoliageSwayTick()
	{
		if (Time.deltaTime <= 0f)
		{
			return;
		}
		foreach (MegaBotFoliageSwayPart foliageSwayPart in foliageSwayParts)
		{
			FoliageSwayPartTick(foliageSwayPart);
		}
	}

	private void FoliageSwayPartTick(MegaBotFoliageSwayPart _part)
	{
		Vector3 vector = FoliageSwayBaseTipPositionGet(_part);
		Vector3 vector2 = (vector - _part.previousTipPosition) / Time.deltaTime;
		_part.previousTipPosition = vector;
		Vector3 rhs = vector2 - _part.fakeTipVelocity;
		_part.fakeTipVelocity = vector2;
		Vector3 vector3 = _part.transform.parent.TransformPoint(_part.transform.localPosition);
		Vector3 vector4 = vector - vector3;
		float num = Mathf.Max(vector4.magnitude, 0.01f);
		Vector3 vector5 = vector4 / num;
		Quaternion quaternion = Quaternion.Inverse(_part.transform.parent.rotation * _part.baseLocalRotation);
		if (rhs.sqrMagnitude > 0.0001f)
		{
			Vector3 vector6 = Vector3.Cross(vector5, rhs) / num * 57.29578f;
			_part.rotationSpring.springVelocity -= quaternion * vector6 * _part.settings.velocityInfluence * _part.settings.springSettings.speed;
		}
		FoliageSwayTurbulenceTick(_part, vector2, vector, vector5, quaternion);
		_part.rotationSpring.speed = _part.settings.springSettings.speed;
		_part.rotationSpring.damping = _part.settings.springSettings.damping;
		Vector3 vector7 = SemiFunc.SpringVector3Get(_part.rotationSpring, Vector3.zero);
		if (vector7.sqrMagnitude > _part.settings.rotationMax * _part.settings.rotationMax)
		{
			vector7 = Vector3.ClampMagnitude(vector7, _part.settings.rotationMax);
			_part.rotationSpring.lastPosition = vector7;
		}
		_part.transform.localRotation = _part.baseLocalRotation * Quaternion.Euler(vector7);
	}

	private void FoliageSwayTurbulenceTick(MegaBotFoliageSwayPart _part, Vector3 _tipVelocity, Vector3 _tipPosition, Vector3 _leverDirection, Quaternion _worldToOffsetSpace)
	{
		float num = Mathf.Clamp01(_tipVelocity.magnitude / Mathf.Max(_part.settings.turbulenceSpeedMax, 0.01f));
		_part.turbulenceStrength = Mathf.Lerp(_part.turbulenceStrength, num, Time.deltaTime * _part.settings.turbulenceResponse);
		if (!(_part.turbulenceStrength < 0.01f))
		{
			Vector3 rhs = FoliageWindSample(_tipPosition, _part.settings.turbulenceFrequency);
			Vector3 vector = Vector3.Cross(_leverDirection, rhs);
			_part.rotationSpring.springVelocity += _worldToOffsetSpace * vector * _part.settings.turbulenceAmount * _part.turbulenceStrength * Time.deltaTime;
		}
	}

	private Vector3 FoliageWindSample(Vector3 _worldPosition, float _frequency)
	{
		float num = Time.time * _frequency;
		float num2 = _worldPosition.x * foliageWindWorldScale;
		float num3 = _worldPosition.y * foliageWindWorldScale;
		float num4 = _worldPosition.z * foliageWindWorldScale;
		return new Vector3(Mathf.PerlinNoise(num3 + num, num4 - num) - 0.5f, Mathf.PerlinNoise(num4 + num, num2 - num) - 0.5f, Mathf.PerlinNoise(num2 + num, num3 - num) - 0.5f) * 2f;
	}

	private void FoliageSwayKick(float _amount)
	{
		foreach (MegaBotFoliageSwayPart foliageSwayPart in foliageSwayParts)
		{
			foliageSwayPart.rotationSpring.springVelocity += UnityEngine.Random.insideUnitSphere * _amount * foliageSwayPart.settings.eventScale * foliageSwayPart.settings.springSettings.speed;
		}
	}

	private void SparkJointsBuild()
	{
		foreach (MegaBotPosePart posePart in poseParts)
		{
			SparkJointAdd(posePart.bone);
		}
		if (hasJaw)
		{
			SparkJointAdd(jawTopTransform);
		}
		if (hasArm)
		{
			SparkJointAdd(armAimTransform);
		}
	}

	private void SparkJointAdd(Transform _joint)
	{
		MegaBotSparkJoint megaBotSparkJoint = new MegaBotSparkJoint();
		megaBotSparkJoint.joint = _joint;
		megaBotSparkJoint.previousLocalRotation = _joint.localRotation;
		sparkJoints.Add(megaBotSparkJoint);
	}

	private void SparkTick()
	{
		if (hasSparks && !(Time.deltaTime <= 0f))
		{
			float _rate = 0f;
			Vector3 _position = Vector3.zero;
			Vector3 _direction = Vector3.forward;
			SparkCheckPlatform(ref _rate, ref _position, ref _direction);
			SparkCheckJoints(ref _rate, ref _position, ref _direction);
			SparkApply(_rate, _position, _direction);
		}
	}

	private void SparkCheckPlatform(ref float _rate, ref Vector3 _position, ref Vector3 _direction)
	{
		if (hasPlatform)
		{
			float f = Mathf.DeltaAngle(sparkPlatformYawPrevious, platformYawCurrent);
			sparkPlatformYawPrevious = platformYawCurrent;
			float num = Mathf.Clamp01(Mathf.Abs(f) / Time.deltaTime / sparkFullAngularSpeed);
			if (!(num <= _rate))
			{
				Vector3 forward = platformTransform.forward;
				Vector3 vector = Vector3.Cross(Vector3.up, forward).normalized * Mathf.Sign(f);
				_position = platformTransform.position + forward * sparkPlatformRadius;
				_direction = (-vector + Vector3.up * 0.4f).normalized;
				_rate = num;
			}
		}
	}

	private void SparkCheckJoints(ref float _rate, ref Vector3 _position, ref Vector3 _direction)
	{
		foreach (MegaBotSparkJoint sparkJoint in sparkJoints)
		{
			Quaternion localRotation = sparkJoint.joint.localRotation;
			float num = Quaternion.Angle(sparkJoint.previousLocalRotation, localRotation);
			Quaternion quaternion = localRotation * Quaternion.Inverse(sparkJoint.previousLocalRotation);
			sparkJoint.previousLocalRotation = localRotation;
			float num2 = Mathf.Clamp01(num / Time.deltaTime / sparkFullAngularSpeed);
			if (!(num2 <= _rate))
			{
				quaternion.ToAngleAxis(out var _, out var axis);
				Vector3 lhs = sparkJoint.joint.parent.rotation * axis;
				Vector3 rhs = sparkJoint.joint.position - base.transform.position;
				rhs.y = 0f;
				if (rhs.sqrMagnitude < 0.001f)
				{
					rhs = base.transform.forward;
				}
				rhs.Normalize();
				Vector3 vector = Vector3.Cross(lhs, rhs);
				if (vector.sqrMagnitude < 0.001f)
				{
					vector = sparkJoint.joint.forward;
				}
				vector.Normalize();
				_position = sparkJoint.joint.position;
				_direction = (-vector + Vector3.up * 0.2f).normalized;
				_rate = num2;
			}
		}
	}

	private void SparkApply(float _rate01, Vector3 _position, Vector3 _direction)
	{
		sparkEmission.rateOverTime = _rate01 * sparkRateMax;
		bool num = _rate01 > 0.02f;
		if (num)
		{
			particleMetalSparks.transform.position = _position;
			particleMetalSparks.transform.rotation = Quaternion.LookRotation(_direction);
		}
		if (num && !particleMetalSparks.isPlaying)
		{
			particleMetalSparks.Play(withChildren: true);
		}
		if (!num && particleMetalSparks.isPlaying)
		{
			particleMetalSparks.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
		}
	}

	private void DustJointsBuild()
	{
		List<Transform> list = new List<Transform>();
		foreach (MegaBotPosePart posePart in poseParts)
		{
			list.Add(posePart.bone);
		}
		if (hasJaw)
		{
			list.Add(jawTopTransform);
		}
		if (hasArm)
		{
			list.Add(armAimTransform);
		}
		if (hasGrabber)
		{
			list.Add(grabberAimTransform);
		}
		float num = 0f;
		foreach (Transform item in list)
		{
			float y = base.transform.InverseTransformPoint(item.position).y;
			if (y > num)
			{
				num = y;
			}
		}
		foreach (Transform item2 in list)
		{
			if (!(base.transform.InverseTransformPoint(item2.position).y < num * dustHeightFraction))
			{
				MegaBotSparkJoint megaBotSparkJoint = new MegaBotSparkJoint();
				megaBotSparkJoint.joint = item2;
				megaBotSparkJoint.previousLocalRotation = item2.localRotation;
				dustJoints.Add(megaBotSparkJoint);
			}
		}
	}

	private void DustTick()
	{
		if (!hasDust || Time.deltaTime <= 0f)
		{
			return;
		}
		float num = 0f;
		Vector3 position = Vector3.zero;
		foreach (MegaBotSparkJoint dustJoint in dustJoints)
		{
			Quaternion localRotation = dustJoint.joint.localRotation;
			float num2 = Quaternion.Angle(dustJoint.previousLocalRotation, localRotation);
			dustJoint.previousLocalRotation = localRotation;
			float num3 = Mathf.Clamp01(num2 / Time.deltaTime / dustFullAngularSpeed);
			if (!(num3 <= num))
			{
				num = num3;
				position = dustJoint.joint.position;
			}
		}
		DustApply(num, position);
	}

	private void DustApply(float _rate01, Vector3 _position)
	{
		dustEmission.rateOverTime = _rate01 * dustRateMax;
		bool num = _rate01 > 0.02f;
		if (num)
		{
			particleDust.transform.position = _position;
		}
		if (num && !particleDust.isPlaying)
		{
			particleDust.Play(withChildren: true);
		}
		if (!num && particleDust.isPlaying)
		{
			particleDust.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
		}
	}

	private void TargetSet(PhysGrabObject _physObject, PlayerAvatar _player)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (CanRPC())
			{
				int num = (_player ? _player.photonView.ViewID : _physObject.photonView.ViewID);
				photonView.RPC("TargetSetRPC", RpcTarget.All, num, _player != null);
			}
			else
			{
				targetPhysObject = _physObject;
				targetPlayer = _player;
				targetWasPlayer = _player;
				TargetEnemyParentResolve();
			}
		}
	}

	private void TargetEnemyParentResolve()
	{
		targetEnemyParent = null;
		if ((bool)targetPhysObject && targetPhysObject.isEnemy)
		{
			targetEnemyParent = targetPhysObject.GetComponentInParent<EnemyParent>();
		}
	}

	private void GrabTargetStunLogic()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && EnemyParentAlive(targetEnemyParent))
		{
			targetEnemyParent.Enemy.StateStunned.Set(1f);
		}
	}

	private void TargetClearLocal()
	{
		targetPhysObject = null;
		targetPlayer = null;
		targetEnemyParent = null;
		targetWasPlayer = false;
	}

	private bool TargetValid()
	{
		if (!targetPhysObject)
		{
			return false;
		}
		if (targetWasPlayer && !targetPlayer)
		{
			return false;
		}
		if ((bool)targetPlayer && targetPlayer.isDisabled)
		{
			return false;
		}
		if ((bool)targetEnemyParent && !EnemyParentAlive(targetEnemyParent))
		{
			return false;
		}
		return true;
	}

	private bool EnemyGrabAllowed()
	{
		return enemyGrabsRemaining > 0;
	}

	private void EnemyGrabSpend()
	{
		enemyGrabsRemaining--;
		if (enemyGrabsRemaining <= 0)
		{
			enemyGrabCooldownTimer = enemyGrabCooldownTime;
		}
	}

	private void EnemyGrabCooldownTick()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && enemyGrabsRemaining <= 0)
		{
			if (enemyGrabCooldownTimer <= 0f)
			{
				enemyGrabsRemaining = UnityEngine.Random.Range(enemyGrabCountMin, enemyGrabCountMax + 1);
			}
			if (enemyGrabCooldownTimer > 0f)
			{
				enemyGrabCooldownTimer -= Time.deltaTime;
			}
		}
	}

	private bool EnemyParentAlive(EnemyParent _enemyParent)
	{
		if (!_enemyParent)
		{
			return false;
		}
		if (!_enemyParent.Spawned)
		{
			return false;
		}
		if (!_enemyParent.Enemy)
		{
			return false;
		}
		if (_enemyParent.Enemy.HasHealth && _enemyParent.Enemy.Health.dead)
		{
			return false;
		}
		return true;
	}

	private void ArmAimPointSet(Vector3 _worldPoint)
	{
		armAimPoint = _worldPoint;
	}

	private bool GrabArmActive()
	{
		if (currentState != State.GrabStart && currentState != State.GrabPullIn && currentState != State.GrabGotoLaunchPose)
		{
			return false;
		}
		return TargetValid();
	}

	private bool FacingTargetEnough()
	{
		if (!TargetValid())
		{
			return false;
		}
		if (!hasPlatform)
		{
			return true;
		}
		Vector3 vector = targetPhysObject.centerPoint - eyeVisionTransform.position;
		vector.y = 0f;
		if (vector.sqrMagnitude < 0.001f)
		{
			return true;
		}
		Vector3 vector2 = base.transform.InverseTransformDirection(vector.normalized);
		float target = Mathf.Atan2(vector2.x, vector2.z) * 57.29578f;
		return Mathf.Abs(Mathf.DeltaAngle(platformYawCurrent, target)) <= grabFaceAngle;
	}

	private bool GrabBeamActive()
	{
		if (currentState != State.GrabPullIn && currentState != State.GrabGotoLaunchPose)
		{
			return false;
		}
		return TargetValid();
	}

	private void GrabberSpinTick()
	{
		if (!hasClaw)
		{
			return;
		}
		if (ArmExtendedActive())
		{
			if (!grabberSpinActive)
			{
				GrabberSpinStart();
			}
			grabberSpinAngle = Mathf.Repeat(grabberSpinAngle + grabberSpinSpeed * Time.deltaTime, 360f);
			grabberClawRootTransform.localRotation = grabberSpinStartRotation * Quaternion.Euler(0f, 0f, grabberSpinAngle);
		}
		else
		{
			if (grabberSpinActive)
			{
				GrabberSpinStop();
			}
			GrabberSpinSettleTick();
		}
	}

	private void GrabberSpinStart()
	{
		grabberSpinActive = true;
		soundStartMove.Play(grabberClawRootTransform);
		ShakeAll(0.075f);
		ScreenShakeImpact(grabberClawRootTransform.position, 0.75f, 0.1f);
	}

	private void GrabberSpinStop()
	{
		grabberSpinActive = false;
		grabberSpinSettleTimer = 0f;
		grabberSpinSettleDuration = UnityEngine.Random.Range(platformRampDurationMin, platformRampDurationMax);
		soundEndMove.Play(grabberClawRootTransform);
		ShakeAll(0.075f);
		ScreenShakeImpact(grabberClawRootTransform.position, 0.75f, 0.1f);
	}

	private void GrabberSpinSettleTick()
	{
		if (!(grabberSpinSettleTimer >= grabberSpinSettleDuration))
		{
			grabberSpinSettleTimer += Time.deltaTime;
			float num = Mathf.Clamp01(grabberSpinSettleTimer / grabberSpinSettleDuration);
			float num2 = platformSettleCurve.Evaluate(num) * platformSettleWobbleDegrees * Mathf.Sin(num * MathF.PI * 4f);
			if (num >= 1f)
			{
				num2 = 0f;
			}
			grabberClawRootTransform.localRotation = grabberSpinStartRotation * Quaternion.Euler(0f, 0f, grabberSpinAngle + num2);
		}
	}

	private void ArmPoseTick()
	{
		if (hasArm)
		{
			Quaternion targetRotation = armPoseRight.startRotation;
			if (ArmExtendedActive())
			{
				targetRotation = Quaternion.identity;
			}
			if (armAimCaptured)
			{
				targetRotation = Quaternion.Euler(armGrabPoseEuler);
			}
			ArmPoseAnimate(armPoseRight, armPoseTransform, targetRotation);
		}
	}

	private void ArmPoseAnimate(MegaBotArmPose _armPose, Transform _bone, Quaternion _targetRotation)
	{
		if (_armPose.poseNew != _targetRotation)
		{
			_armPose.poseOld = _armPose.poseCurrent;
			_armPose.poseNew = _targetRotation;
			_armPose.lerp = 0f;
			_armPose.duration = UnityEngine.Random.Range(poseDurationMin, poseDurationMax);
		}
		if (_armPose.lerp < 1f)
		{
			_armPose.lerp += Time.deltaTime / _armPose.duration;
			if (_armPose.lerp > 1f)
			{
				_armPose.lerp = 1f;
			}
			_armPose.poseCurrent = Quaternion.SlerpUnclamped(_armPose.poseOld, _armPose.poseNew, poseCurve.Evaluate(_armPose.lerp));
		}
		_bone.localRotation = _armPose.poseCurrent;
	}

	private bool ArmExtendedActive()
	{
		if (currentState == State.RedLight)
		{
			return true;
		}
		if (currentState != State.GrabStart && currentState != State.GrabPullIn && currentState != State.GrabGotoLaunchPose)
		{
			return currentState == State.GrabLaunch;
		}
		return true;
	}

	private void ArmAimTick()
	{
		if (!hasArm)
		{
			return;
		}
		if (GrabArmActive())
		{
			if (platformMoveState == PlatformMoveState.Idle && (!armAimCaptured || armAimCapturedState != currentState))
			{
				armAimCaptured = true;
				armAimCapturedState = currentState;
				ArmAimAnimationStart(ArmAimYawRotationGet());
			}
		}
		else if (armAimCaptured)
		{
			armAimCaptured = false;
			ArmAimAnimationStart(armAimStartRotation);
		}
		ArmAimAnimationTick();
	}

	private void ArmAimAnimationStart(Quaternion _toRotation)
	{
		armAimFrom = armAimTransform.localRotation;
		armAimTo = _toRotation;
		armAimLerp = 0f;
		armAimAnimDuration = UnityEngine.Random.Range(poseDurationMin, poseDurationMax);
		armAimEndSoundPlayed = false;
		soundSqueak.Play(armAimTransform);
		soundStartMove.Play(armAimTransform);
	}

	private void ArmAimAnimationTick()
	{
		if (!(armAimLerp >= 1f))
		{
			armAimLerp += Time.deltaTime / armAimAnimDuration;
			if (armAimLerp > 1f)
			{
				armAimLerp = 1f;
			}
			armAimTransform.localRotation = Quaternion.SlerpUnclamped(armAimFrom, armAimTo, poseCurve.Evaluate(armAimLerp));
			poseMovingLoopTimer = 0.1f;
			if (!armAimEndSoundPlayed && armAimLerp >= 0.8f)
			{
				armAimEndSoundPlayed = true;
				soundEndMove.Play(armAimTransform);
				ScreenShakeImpact(armAimTransform.position, 0.75f, 0.1f);
			}
		}
	}

	private Quaternion ArmAimYawRotationGet()
	{
		Vector3 vector = armAimPoint - armAimTransform.position;
		vector.y = 0f;
		if (vector.sqrMagnitude < 0.001f)
		{
			return armAimStartRotation;
		}
		Vector3 vector2 = armAimTransform.parent.InverseTransformDirection(vector.normalized);
		float num = Mathf.Atan2(vector2.x, vector2.z) * 57.29578f;
		return armAimStartRotation * Quaternion.Euler(0f, num + armAimOffsetEuler.y, 0f);
	}

	private void ArmReachTick()
	{
		if (hasArm)
		{
			float targetFloat = (GrabBeamActive() ? armReachStretch : 0f);
			float num = SemiFunc.SpringFloatGet(armReachSpring, targetFloat);
			armAimTransform.localScale = new Vector3(1f, 1f, 1f + num);
		}
	}

	private bool ArmAimAligned()
	{
		if (!hasArm)
		{
			return true;
		}
		if (!GrabArmActive())
		{
			return false;
		}
		if (armAimCaptured && armAimLerp >= 1f)
		{
			return armPoseRight.lerp >= 1f;
		}
		return false;
	}

	private void GrabBuildUpLogic()
	{
		if (!grabBuildUpStarted)
		{
			if (ArmAimAligned() || (stateTimer >= grabBuildUpForceStartTime && platformMoveState == PlatformMoveState.Idle))
			{
				grabBuildUpStarted = true;
				grabBuildUpTimer = 0f;
				soundBuildUp.Play(grabberBeamOriginTransform);
				if ((bool)particlesGrabBuildUp)
				{
					particlesGrabBuildUp.Play(withChildren: true);
				}
			}
		}
		else
		{
			grabBuildUpTimer += Time.deltaTime;
		}
	}

	private void BeamGrabLoop()
	{
		beamGrabLoopTimer = 0.1f;
		ScreenShake(grabberBeamOriginTransform.position, screenShakeBeamRumble, 0.1f);
		if ((bool)grabBeam && TargetValid())
		{
			grabBeam.SetColor(eyeColorRed);
			grabBeam.DrawLineAnimated(grabberBeamOriginTransform.position, targetPhysObject.centerPoint);
		}
	}

	private void GrabBuildUpParticlesStopLogic()
	{
		if (currentState != State.GrabStart && currentState != State.GrabPullIn && currentState != State.GrabGotoLaunchPose && (bool)particlesGrabBuildUp && particlesGrabBuildUp.isPlaying)
		{
			particlesGrabBuildUp.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
		}
	}

	private void GrabPullPhysicsLogic()
	{
		if ((currentState != State.GrabPullIn && currentState != State.GrabGotoLaunchPose) || !hasGrabber || !TargetValid())
		{
			return;
		}
		if ((bool)targetPlayer && targetPlayer.isLocal)
		{
			targetPlayer.physGrabber.OverrideDisableSpecialGrabPowers();
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if ((bool)targetPlayer && !targetPlayer.isTumbling)
		{
			targetPlayer.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
			return;
		}
		Rigidbody rb = targetPhysObject.rb;
		if (!rb)
		{
			return;
		}
		if ((bool)targetPlayer)
		{
			targetPlayer.tumble.TumbleOverrideTime(0.5f);
		}
		float num = 1f;
		if (targetPhysObject.massOriginal > 0f)
		{
			num = Mathf.Clamp01(rb.mass / targetPhysObject.massOriginal);
		}
		Vector3 position = rb.position;
		Vector3 position2 = grabberHoldTransform.position;
		if (currentState == State.GrabGotoLaunchPose)
		{
			targetPhysObject.OverrideZeroGravity();
			Vector3 vector = SemiFunc.PhysFollowPosition(position, position2, rb.linearVelocity, pullForceMaxSpeed);
			rb.AddForce(vector * num, ForceMode.Impulse);
			return;
		}
		StuckLogic(position, position2);
		if (!stuckActive)
		{
			Vector3 vector2 = SemiFunc.PhysFollowPosition(position, position2, rb.linearVelocity, pullForceMaxSpeed);
			rb.AddForce(vector2 * num, ForceMode.Impulse);
		}
		if (stuckActive)
		{
			if (stuckPhaseDislodge)
			{
				Vector3 normalized = (position - grabberHoldTransform.position).normalized;
				rb.AddForce(normalized * dislodgeBackwardForce, ForceMode.Force);
				rb.AddForce(Vector3.up * dislodgeUpForce, ForceMode.Force);
			}
			else
			{
				rb.AddForce(stuckPushDirection * stuckPushForce, ForceMode.Force);
			}
		}
	}

	private void StuckLogic(Vector3 _currentPosition, Vector3 _targetPosition)
	{
		float num = Vector3.Distance(_currentPosition, _targetPosition);
		bool flag = num < stuckPrevDistance - 0.001f;
		stuckPrevDistance = num;
		if (!stuckActive)
		{
			if (flag)
			{
				stuckNotClosingTimer = 0f;
				return;
			}
			stuckNotClosingTimer += Time.fixedDeltaTime;
			if (stuckNotClosingTimer >= 0.5f)
			{
				stuckActive = true;
				stuckPhaseDislodge = false;
				stuckPhaseTimer = stuckPhaseDuration;
				Vector3 normalized = (_currentPosition - grabberHoldTransform.position).normalized;
				Vector3 normalized2 = Vector3.Cross(normalized, Vector3.up).normalized;
				stuckPushDirection = Quaternion.AngleAxis(UnityEngine.Random.Range(0f, 360f), normalized) * normalized2;
			}
			return;
		}
		stuckPhaseTimer -= Time.fixedDeltaTime;
		if (stuckPhaseTimer <= 0f)
		{
			if (stuckPhaseDislodge)
			{
				StuckReset();
				return;
			}
			stuckPhaseDislodge = true;
			stuckPhaseTimer = stuckPhaseDuration;
		}
	}

	private void StuckReset()
	{
		stuckActive = false;
		stuckPhaseDislodge = false;
		stuckPhaseTimer = 0f;
		stuckNotClosingTimer = 0f;
		stuckPrevDistance = float.MaxValue;
	}

	private void LaunchDirectionPick()
	{
		float y = UnityEngine.Random.Range(0f, 360f);
		Vector3 vector = Quaternion.Euler(UnityEngine.Random.Range(0f - launchPitchUpMax, launchPitchDownMax), y, 0f) * Vector3.forward;
		if (CanRPC())
		{
			photonView.RPC("LaunchDirectionRPC", RpcTarget.All, vector);
		}
		else
		{
			LaunchDirectionRPC(vector);
		}
	}

	private void LaunchTarget()
	{
		if ((bool)targetEnemyParent)
		{
			EnemyGrabSpend();
		}
		targetPhysObject.OverrideIndestructible(1f);
		Rigidbody rb = targetPhysObject.rb;
		if ((bool)rb)
		{
			rb.linearVelocity = Vector3.zero;
			rb.AddForce(launchDirection * launchSpeed, ForceMode.VelocityChange);
		}
		BounceAffectSpawn();
	}

	private void BounceAffectSpawn()
	{
		float num = UnityEngine.Random.Range(bounceAffectTimeMin, bounceAffectTimeMax);
		if ((bool)targetEnemyParent)
		{
			targetEnemyParent.Enemy.StateStunned.Set(num);
		}
		if (!bounceAffectPrefab.IsValid())
		{
			return;
		}
		if (CanRPC())
		{
			int num2 = (targetPlayer ? targetPlayer.photonView.ViewID : targetPhysObject.photonView.ViewID);
			photonView.RPC("BounceAffectRPC", RpcTarget.All, num2, num);
		}
		else
		{
			SemiAffect component = UnityEngine.Object.Instantiate(bounceAffectPrefab.Prefab, targetPhysObject.transform.position, Quaternion.identity).GetComponent<SemiAffect>();
			if ((bool)targetPlayer)
			{
				component.SetupSingleplayer(targetPlayer.transform, targetPlayer.tumble.physGrabObject, num, targetPlayer);
			}
			else
			{
				component.SetupSingleplayer(targetPhysObject.transform, targetPhysObject, num);
			}
		}
	}

	private void PlayLoopSoundLogic()
	{
		soundMovingLoop.PlayLoop(poseMovingLoopTimer > 0f, 8f, 5f);
		soundPlatformRotatingLoop.PlayLoop(platformLoopTimer > 0f, 8f, 5f);
		soundBeamGrabLoop.PlayLoop(beamGrabLoopTimer > 0f, 4f, 2f);
		if (poseMovingLoopTimer > 0f)
		{
			poseMovingLoopTimer -= Time.deltaTime;
		}
		if (platformLoopTimer > 0f)
		{
			platformLoopTimer -= Time.deltaTime;
		}
		if (beamGrabLoopTimer > 0f)
		{
			beamGrabLoopTimer -= Time.deltaTime;
		}
	}

	[PunRPC]
	private void StateSetRPC(int _newState, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			if (currentState != (State)_newState)
			{
				stateStart = true;
				currentState = (State)_newState;
			}
		}
	}

	[PunRPC]
	private void PoseSetRPC(Vector3 _lookPoint, float _lockTime, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			PoseApply(_lookPoint, _lockTime);
		}
	}

	[PunRPC]
	private void TargetSetRPC(int _viewID, bool _isPlayer, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		targetPhysObject = null;
		if (_isPlayer)
		{
			targetPlayer = SemiFunc.PlayerAvatarGetFromPhotonID(_viewID);
			if ((bool)targetPlayer)
			{
				targetPhysObject = targetPlayer.tumble.physGrabObject;
			}
			targetEnemyParent = null;
			targetWasPlayer = true;
			return;
		}
		targetPlayer = null;
		targetWasPlayer = false;
		PhotonView photonView = PhotonView.Find(_viewID);
		if ((bool)photonView)
		{
			targetPhysObject = photonView.GetComponentInParent<PhysGrabObject>();
		}
		TargetEnemyParentResolve();
	}

	[PunRPC]
	private void LaunchDirectionRPC(Vector3 _direction, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			launchDirection = _direction.normalized;
		}
	}

	[PunRPC]
	private void PlatformYawSyncRPC(float _yaw, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && !SemiFunc.IsMasterClientOrSingleplayer())
		{
			float num = Mathf.DeltaAngle(platformYawCurrent, _yaw);
			platformYawCurrent = _yaw;
			sparkPlatformYawPrevious = _yaw;
			if (Mathf.Abs(num) < platformYawSyncSnapAngle)
			{
				shakeVibrationYawPrevious = _yaw;
			}
			else
			{
				platformYawSyncOffset += 0f - num;
			}
		}
	}

	[PunRPC]
	private void TTSSayRPC(string _phrase, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			TTSSpeakLocal(_phrase);
		}
	}

	[PunRPC]
	private void BounceAffectRPC(int _viewID, float _affectTime, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			PhotonView photonView = PhotonView.Find(_viewID);
			if ((bool)photonView)
			{
				UnityEngine.Object.Instantiate(bounceAffectPrefab.Prefab, photonView.transform.position, Quaternion.identity).GetComponent<SemiAffect>().Setup(_viewID, _affectTime);
			}
		}
	}
}
