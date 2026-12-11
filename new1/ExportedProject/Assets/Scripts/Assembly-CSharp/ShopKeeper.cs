using System;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using TMPro;
using UnityEngine;

public class ShopKeeper : MonoBehaviour
{
	public enum State
	{
		Sleeping = 0,
		WakeUp = 1,
		GoToSleep = 2,
		Observe = 3,
		Flash = 4,
		Shock = 5,
		Hurt = 6,
		Aim = 7,
		WaitForRuckusPlayer = 8,
		SeeRuckusPlayer = 9,
		GrabRuckusPlayer = 10,
		JudgeRuckusPlayer = 11,
		Shoot = 12,
		AngryObservation = 13,
		WarnGrabPlayer = 14,
		WarnTellOff = 15,
		SeeWarnPlayer = 16,
		ScanObject = 17,
		Verdict = 18,
		ReactPositive = 19,
		ReactNegative = 20,
		NegativeGrab = 21,
		NegativeShakeToss = 22,
		PositiveGrab = 23,
		PositivePlay = 24,
		NegativeMeleeGrab = 25,
		NegativeMeleeWindup = 26,
		NegativeMeleeSwing = 27,
		NoticeItem = 28,
		DenyItem = 29
	}

	public class PlayerRuckusRecord
	{
		public PlayerAvatar victim;

		public float damageAccumulated;

		public int hitCount;

		public int tumbleCount;

		public float cooldownTimer;

		public bool angryTriggered;
	}

	public class PlayerCarryThrustRecord
	{
		public PlayerAvatar victim;

		public int thrustCount;

		public float windowTimer;

		public bool angryTriggered;
	}

	public class PlayerRuckusScoreRecord
	{
		public PlayerAvatar player;

		public float score;

		public int angryThresholdIndex;

		public float lastWarnedTime;

		public PhysGrabObject discountDeniedItem;

		public float discountDeniedTimer;
	}

	public static ShopKeeper instance;

	private PhotonView photonView;

	public BotSystemSpringPoseAnimator pose;

	public Transform detectionSphere;

	public GameObject[] sensorLights;

	public GameObject onOffSwitchLight;

	public ParticleSystem sparks;

	public GameObject skeletonSkull;

	public GameObject[] emissiveBodyParts;

	public SphereCollider awakeCollider;

	public SphereCollider sleepCollider;

	[Min(0f)]
	public float headPushRadius = 0.75f;

	public Vector3 headPushOffset = new Vector3(0f, -0.5f, 0f);

	[Min(0f)]
	public float headPushAcceleration = 30f;

	[Min(0f)]
	public float headPushSpeed = 4f;

	private List<Material> emissiveMaterials = new List<Material>();

	private Color emissionColor;

	private bool emissionEnabled = true;

	private float emissionDelay;

	private float emissionDelayDuration = 1f;

	public GameObject OnOffSwitch;

	public AnimationCurve switchOnCurve;

	public AnimationCurve switchOffCurve;

	private Material onOffSwitchMaterial;

	private Color onOffSwitchEmissionColor;

	private Vector3 onOffSwitchOriginalPosition;

	private float onOffSwitchEval;

	private bool onOffSwitchActive;

	private bool onOffSwitchTurningOff;

	private float onOffCooldown;

	private Color onOffSwitchEmissionCurrent;

	private Color onOffSwitchEmissionTarget;

	private bool sleepColliderActive;

	private SphereCollider headPushCollider;

	private Collider[] headPushColliders = new Collider[64];

	private readonly HashSet<Rigidbody> headPushRigidbodies = new HashSet<Rigidbody>();

	public Transform gunArm;

	public Transform gunCog;

	public SpringQuaternion gunCogSpring;

	public Transform gunBarrelBig;

	public Transform gunBarrelSmall;

	public AnimationCurve barrelCurveOut;

	public AnimationCurve barrelCurveIn;

	public Transform gunTipBigTransform;

	public Transform gunTipSmallTransform;

	public MeshRenderer gunBarrelMesh;

	public Color gunBarrelEmissionCharged = Color.yellow;

	private Quaternion gunArmTarget = Quaternion.identity;

	private bool gunArmSoundPlayedExtend;

	private bool gunReadyReset;

	private SpringQuaternion gunArmSpring = new SpringQuaternion();

	private Quaternion gunCogTarget = Quaternion.identity;

	private bool gunBarrelActiveOut;

	private bool gunBarrelActiveIn;

	private float gunBarrelLerp;

	private float gunBarrelLerpSpeed = 1.5f;

	public Transform aimHorizontal;

	public Transform aimVertical;

	private SpringQuaternion rotationSpringY = new SpringQuaternion();

	private SpringQuaternion rotationSpringX = new SpringQuaternion();

	private Quaternion prevAimHorizontalRot;

	private Quaternion prevAimVerticalRot;

	private float rotationSpeed = 10f;

	private float rotationDampening = 0.75f;

	public AnimationCurve BigSensorCurve;

	public AnimationCurve SmallSensorCurve;

	public Transform BigSensor;

	public Transform SmallSensor;

	public float SmallSensorLerp;

	public float SmallSensorLerpSpeed = 1f;

	public State currentState;

	public float stateTimer;

	private bool stateImpulse;

	private float stateTicker;

	private float currentStateEnterTime;

	private double currentStateNetworkStartTime;

	private int networkPlayerTargetViewID = -1;

	private int networkItemTargetViewID = -1;

	private int networkItemReactPlayerViewID = -1;

	private float networkTargetRetryTimer;

	private bool skipPendingRuckusOnNextObserve;

	public Sound hurtSound;

	public Sound shockWaveBuildUpSound;

	public Sound FlashSound;

	public Sound moveSmall;

	public Sound moveBig;

	public Sound moveLoopHorizontal;

	public Sound moveLoopVertical;

	public Sound idleLoop;

	public Sound powerOn;

	public Sound powerDown;

	public Sound lightsOn;

	public Sound lightsOff;

	public Sound smallSensorSound;

	public Sound bigSensorSound;

	public Sound onOffSwitchSoundOn;

	public Sound onOffSwitchSoundOff;

	public Sound soundHit;

	public Sound soundShoot;

	public Sound soundShootGlobal;

	public Sound bonkSound;

	public Sound shakePlayerSound;

	public Sound throwPlayerSound;

	public Transform VoiceBox;

	public AudioSource voiceBoxSource;

	public Sound voiceBoxSound;

	public List<AudioClip> voiceBoxSoundClips;

	public List<AudioClip> voiceBoxSoundClipsAngry;

	public List<AudioClip> voiceBoxSoundClipsHurt;

	public List<AudioClip> voiceBoxSoundClipsSee;

	public List<AudioClip> voiceBoxSoundClipsGrab;

	public List<AudioClip> voiceBoxSoundClipsJudge;

	private bool VoiceBoxActive;

	private bool VoiceBoxActiveAngry;

	private bool VoiceBoxActiveSee;

	private bool VoiceBoxActiveGrab;

	private bool VoiceBoxActiveJudge;

	public Sound scanSound;

	public Sound grabSound;

	public Sound releaseSound;

	public Sound grabLoop;

	public AudioSource grabLoopSource;

	public float grabLoopPitchMin = 0.6f;

	public float grabLoopPitchMax = 1f;

	public Sound itemScanSound;

	public Sound itemApproveSound;

	public Sound itemDisapproveSound;

	public Sound itemDenySound;

	public Color itemDenyBeamColor = new Color(0.5f, 0.9f, 1f);

	[Min(0.05f)]
	public float itemDenyZapTime = 0.25f;

	[Min(0f)]
	public float itemDenyPushSpeed = 8f;

	[Min(0f)]
	public float itemDenyPushUp = 2f;

	public Sound itemTossSound;

	public float itemScanDurationMin = 1f;

	public float itemScanDurationMax = 3f;

	public float itemVerdictDuration = 1.5f;

	public float itemReactDuration = 1f;

	public float itemPlayDurationMin = 2f;

	public float itemPlayDurationMax = 6f;

	public float itemReachInDuration = 12f;

	[Min(0f)]
	public float itemDislikeGrabDurationMin = 5f;

	[Min(0f)]
	public float itemDislikeGrabDurationMax = 10f;

	public Vector2 itemLikeDiscountRange = new Vector2(0.5f, 0.7f);

	[Min(0f)]
	public int itemLikeDiscountMinimumValue = 5000;

	[Min(0f)]
	public float itemDiscountDeniedRuckus = 100f;

	[Min(0f)]
	public float itemLikeVoicePitch = 1.5f;

	public PrefabRef itemLikeParticlesPrefab;

	[Min(0f)]
	public float itemLikeParticlesLifetime = 6f;

	public Color itemLikeLightColor = new Color(0.25f, 1f, 0.35f);

	[Min(0f)]
	public float itemLikeLightDuration = 1.25f;

	[Min(0f)]
	public float itemLikeLightIntensityMultiplier = 2f;

	public Color itemDislikeLightColor = Color.red;

	[Min(0f)]
	public float itemDislikeLightDuration = 1.25f;

	[Min(0f)]
	public float itemDislikeLightIntensityMultiplier = 2f;

	public PrefabRef itemDislikeAffectPrefab;

	public float itemDislikeAffectTime = 2f;

	public float itemHoldDistance = 1f;

	public float itemFollowMaxSpeed = 6f;

	public float itemGrabLightMass = 0.5f;

	public float itemGrabHeavyMass = 4f;

	public float itemGrabHeavySpeedMultiplier = 0.25f;

	public float itemGrabFollowStrength = 7f;

	public float itemGrabMaxAcceleration = 30f;

	public float itemGrabHeavyForceMultiplier = 0.65f;

	public float itemGrabAngryStrengthMultiplier = 10f;

	public float itemTossHeavyMultiplier = 0.4f;

	public float itemLookPitchMax = 40f;

	public float itemBeamScanDurationMin = 0.25f;

	public float itemBeamScanDurationMax = 1f;

	public float itemBeamIntroOutroFraction = 0.2f;

	[Min(0f)]
	public float itemPresentationRadius = 3f;

	[Range(0f, 180f)]
	public float itemPresentationConeAngle = 120f;

	[Min(2f)]
	public float itemPresentationDuration = 2f;

	[Min(0f)]
	public float itemPresentationGraceDuration = 0.35f;

	public float itemTossOutForce = 22f;

	public float itemTossOutUp = 7f;

	public float itemShakeFrequency = 8f;

	public float itemShakeAmplitude = 0.35f;

	public float itemShakeMaxSpeed = 18f;

	public float itemPlaySwingMaxSpeed = 14f;

	[Range(0f, 1f)]
	public float itemMeleeAttackChance = 0.5f;

	[Min(0f)]
	public float itemMeleeWindupDurationLight = 0.45f;

	[Min(0f)]
	public float itemMeleeWindupDurationHeavy = 0.85f;

	[Min(0f)]
	public float itemMeleeSwingDurationLight = 0.35f;

	[Min(0f)]
	public float itemMeleeSwingDurationHeavy = 0.65f;

	[Range(0f, 180f)]
	public float itemMeleeWindupAngle = 125f;

	[Range(0f, 180f)]
	public float itemMeleeFollowThroughAngle = 105f;

	[Range(0f, 1f)]
	public float itemMeleeStrengthMultiplier = 0.25f;

	[Min(0f)]
	public float itemMeleeWindupMaxSpeed = 8f;

	[Min(0f)]
	public float itemMeleeSwingMaxSpeed = 16f;

	[Min(0f)]
	public float itemMeleeAngularAccelerationLight = 55f;

	[Min(0f)]
	public float itemMeleeAngularAccelerationHeavy = 35f;

	[Min(0f)]
	public float itemMeleeMaxAngularVelocity = 14f;

	[Min(0f)]
	public float itemMeleePredictionMax = 0.65f;

	public Color itemBeamColorScan = new Color(1f, 0.55f, 0f);

	public Color itemBeamColorHoldScan = new Color(0.55f, 0.18f, 0.02f);

	public Color itemBeamColorScanLine = Color.yellow;

	[Range(0.1f, 1f)]
	public float itemBeamScanWidthMultiplier = 0.65f;

	public Color itemBeamColorPositive = new Color(0.4f, 1f, 0.5f);

	public Color itemBeamColorNegative = Color.red;

	private float grabInitialDistance = 1f;

	private const int itemDiscountAttemptLimit = 3;

	private int itemDiscountAttempts;

	internal const string itemDenyEffectsPath = "Items/Item Mine Stun";

	private ItemMineStun itemDenyEffects;

	private float itemDenyBeamTimer;

	private Vector3 itemDenyBeamPosition;

	private PhysGrabObject itemDenyBeamTarget;

	private float itemPresentationGraceTimer;

	private int itemScanSeed;

	private Vector2 itemScanAim;

	private int itemScanPresentationSeed = int.MinValue;

	private LineBetweenTwoPoints itemScanLineBetweenTwoPoints;

	private Color itemScanLineColorCurrent;

	private readonly List<Collider> itemPresentationColliders = new List<Collider>();

	private readonly Dictionary<PhysGrabber, int> itemPresentationReleasedGrabs = new Dictionary<PhysGrabber, int>();

	private int[] itemReactionSnapshotViewIDs;

	private int[] itemReactionSnapshotTimesShown;

	private int[] itemReactionSnapshotStates;

	private int[] itemReactionSnapshotValues;

	private int itemReactionSnapshotShopTotalCost = int.MinValue;

	private readonly HashSet<int> itemReactionSnapshotPendingViewIDs = new HashSet<int>();

	private float itemReactionSnapshotRetryTimer;

	private float itemReactionSnapshotRetryTimeoutTimer;

	public AnimationCurve judgeChargeCurve;

	public Sound judgeBuildUpLoop;

	public Light barrelChargeLight;

	public float barrelChargeLightMaxIntensity = 4f;

	public ParticleSystem judgeChargeParticles;

	public float judgeChargeParticlesMaxScale = 8f;

	public float judgeBuildUpPitchMin = 0.5f;

	public float judgeBuildUpPitchMax = 6f;

	public float judgeBuildUpVolumeMin;

	public float judgeBuildUpVolumeMax = 1f;

	public float judgeGunShakeMaxAngle = 3f;

	public float judgeGunShakeSpeed = 30f;

	private Material gunBarrelMaterial;

	private float judgeCharge;

	private float judgeReleaseTimer;

	private bool judgeReleaseActive;

	private float judgeChargeAtShoot;

	private Quaternion frozenAimTargetX = Quaternion.identity;

	private Quaternion frozenAimTargetY = Quaternion.identity;

	private float voiceCoolDown = 1.5f;

	private float VoiceBoxSoundTime;

	private float VoiceBoxSoundClipTimer;

	private float VoiceBoxSoundClipLoudness;

	private int VoiceBoxSoundClipSampleDataLength = 1024;

	private float[] VoiceBoxSoundClipSampleData;

	private bool moveShakeImpactReady;

	private PlayerAvatar playerTarget;

	private PlayerAvatar prevPlayerTarget;

	private bool ruckusTarget;

	private Transform itemTarget;

	private Quaternion rotationTargetX = Quaternion.identity;

	private Quaternion rotationTargetY = Quaternion.identity;

	public TextMeshProUGUI textMesh;

	public Sound soundEmojiGlitch;

	public GameObject emojiScreenGlitch;

	public Color emojiScreenGlitchColor = Color.yellow;

	public Transform lookAtEmojiHereTransform;

	public Transform emojiForcePosition;

	[HideInInspector]
	[SerializeField]
	private string[] noticeEmoji = new string[20]
	{
		"void", "grave", "void_eye", "finger_wag", "point", "jail", "fedup", "eyeclosed", "eye", "mouthsad",
		"eyesmall", "X", "!", "?", "thumbsdown", "realistic_eye", "handcuffs", "mouth", "nasty_lips", "heartbreak"
	};

	[HideInInspector]
	[SerializeField]
	private string[] shootEmoji = new string[7] { "bang", "skull", "thumbsdown", "fire", "rocketfire", "deathhead", "weird_eye" };

	[HideInInspector]
	[SerializeField]
	private string[] idleEmoji = new string[7] { "sparkle", "police", "register", "shop", "shoppingcart", "mouthhappy", "$$" };

	[HideInInspector]
	[SerializeField]
	private string[] angryEmoji = new string[11]
	{
		"handcuffs", "!", "weird_eye", "void_eye", "heartbreak", "fist", "mouthsurprised", "jail", "void", "blood",
		"grave"
	};

	[HideInInspector]
	[SerializeField]
	private string[] veryAngryEmoji = new string[13]
	{
		"angry", "fist", "finger_wag", "fedup", "disappointed", "disappointed2", "smh", "dry", "thumbsdown", "thumbsdown2",
		":(", ":|", ":/"
	};

	[HideInInspector]
	[SerializeField]
	private string[] scanEmoji = new string[8] { "eye", "eyesmall", "realistic_eye", "weird_eye", "void_eye", "?", "think", "spiral" };

	[HideInInspector]
	[SerializeField]
	private string[] approveEmoji = new string[9] { "mouthhappy", "sparkle", "$$", "heart", "hearteyes", "thumbsup", "moneyeyes", "shoppingcart", "deal" };

	[HideInInspector]
	[SerializeField]
	private string[] disapproveEmoji = new string[8] { "thumbsdown", "mouthsad", "nasty_lips", "X", "fedup", "heartbreak", "dry", "poop" };

	private List<string[]> emojiTypes;

	private int prevTypeIndex;

	private int prevEmojiIndex;

	private string currentDisplayedEmoji = "";

	private float emojiScreenGlitchTimer;

	private float emojiScreenGlitchScaleTimer;

	private bool BigSensorActive;

	private float BigSensorLerp;

	private float BigSensorLerpSpeed = 1.5f;

	private float BigSensorTimer;

	private float BigSensorDelay;

	private bool SmallSensorActive;

	private float SmallSensorTimer;

	private float SmallSensorDelay;

	public GameObject Flash;

	public GameObject shockWave;

	private bool flashActive;

	private float flashTimer;

	private float flashLength = 0.4f;

	private float flashDelay;

	private float flashDelayLength = 3f;

	public PropLight shootLight;

	public PropLight hitLight;

	public Light scanLight;

	public AnimationCurve scanLightInCurve;

	public AnimationCurve scanLightOutCurve;

	public AnimationCurve scanLightJudgeCurve;

	public Color scanLightColorSee = Color.white;

	public Color scanLightColorGrab = Color.red;

	public Color scanLightColorWarning = new Color(1f, 0.55f, 0f);

	public float scanLightSpotAngleJudge = 10f;

	public SpringQuaternion scanLightSpring = new SpringQuaternion();

	private float shootLightIntensity;

	private bool shootLightActive;

	private float hitLightIntensity;

	private bool hitLightActive;

	private float scanLightIntensityOriginal;

	private float scanLightSpotAngleOriginal;

	private float scanLightInTimer;

	private float scanLightOutTimer;

	private bool scanLightOn;

	private Vector3 scanLightAimTarget;

	private Quaternion scanLightRotationTarget = Quaternion.identity;

	private float judgeLightOutroTriggerTime = 0.2f;

	public LineRenderer lineRenderer;

	public LineRenderer linerendererSmall;

	public AnimationCurve lineRendererWidthCurve;

	public HurtCollider hurtCollider;

	private float lineRendererLerp;

	private bool lineRendererActive;

	private float hurtColliderTimer;

	public LineBetweenTwoPoints lineBetweenTwoPoints;

	public Transform lineStartPoint;

	public Transform playerPoint;

	public Transform playerPoint2;

	public Transform shopkeeperFacePoint;

	public Color lineColorSee = Color.white;

	public Color lineColorGrab = Color.red;

	public Color lineColorWarning = new Color(0.75f, 0.22f, 0.05f);

	public Color emissionColorGrab = Color.red;

	private Color lineColorCurrent;

	private float seeRayTimer;

	private int seeRayIndex;

	private float grabReachTimer;

	private bool grabReached;

	public float stuckPushForce = 8f;

	public float stuckPhaseDuration = 1f;

	public float dislodgeBackwardForce = 5f;

	public float dislodgeUpForce = 3f;

	public float dislodgeTorqueForce = 8f;

	public float ruckusWaitDistance = 16f;

	public float ruckusWaitDuration = 16f;

	private float stuckPrevDistance;

	private float stuckNotClosingTimer;

	private bool stuckActive;

	private bool stuckPhaseDislodge;

	private float stuckPhaseTimer;

	private Vector3 stuckPushDirection;

	private float beamFromSensorTimer;

	private float scanBeamOverrideTimer;

	private Vector3 scanBeamOverrideTarget;

	private bool scanBeamOverrideActive;

	private float grabBeamOverrideTimer;

	private Vector3 grabBeamOverrideTarget;

	private bool grabBeamOverrideActive;

	private bool grabBeamReleaseSoundPlayed;

	private const float beamOverrideRefresh = 0.1f;

	private PhysGrabObject itemReactObject;

	private PlayerAvatar itemReactPlayer;

	private ItemMelee itemReactMelee;

	private Rigidbody itemReactMeleeRigidbody;

	private Transform itemMeleeGripPoint;

	private Transform itemMeleeSwingPoint;

	private Collider itemMeleeHitCollider;

	private Vector3 itemMeleeHitLocalDirection;

	private float itemMeleeSwingDuration;

	private float itemMeleeSwingContactFraction;

	private float itemMeleeSwingDirection;

	private float itemMeleeMaxAngularVelocityOriginal;

	private bool itemMeleePhysicsOverrideApplied;

	private bool itemMeleeSwingImpulse;

	private bool itemVerdictPositive;

	private bool itemTossApplied;

	private float itemPlaySwingTimer;

	private Vector3 itemPlaySwingTarget;

	private bool itemReactSensorReady;

	private float itemReactSensorTimer;

	private Quaternion bigSensorMainLocalRotation;

	private float itemReactionLightTimer;

	private Light itemReactionFlashLight;

	private float itemReactionLightDuration;

	private float itemReactionLightIntensityMultiplier;

	private Color itemReactionLightColor;

	private Vector3 itemReactionLightTarget;

	private List<Collider> itemScanColliders = new List<Collider>();

	private int itemScanColliderIndex;

	private Collider itemScanCurrentCollider;

	private float itemScanBeamTimer;

	private float itemScanBeamDuration = 0.5f;

	private const float shopkeeperItemScanCooldownTime = 0.5f;

	private float shopkeeperItemScanCooldown;

	public Transform shootEffectTransform;

	public List<ParticleSystem> shootEffects;

	public Transform shootEffectSmallTransform;

	public List<ParticleSystem> shootEffectsSmall;

	public Transform hitEffectTransform;

	public List<ParticleSystem> hitEffects;

	public ParticleSystem screenBonkParticles;

	private Dictionary<PlayerAvatar, List<PlayerRuckusRecord>> ruckusRecords = new Dictionary<PlayerAvatar, List<PlayerRuckusRecord>>();

	private Dictionary<PlayerAvatar, List<PlayerCarryThrustRecord>> carryThrustRecords = new Dictionary<PlayerAvatar, List<PlayerCarryThrustRecord>>();

	private Dictionary<PlayerAvatar, PlayerRuckusScoreRecord> ruckusScores = new Dictionary<PlayerAvatar, PlayerRuckusScoreRecord>();

	private HashSet<PlayerAvatar> ruckusPunishFromScoreCache = new HashSet<PlayerAvatar>();

	private List<PlayerAvatar> ruckusRecordKeyCache = new List<PlayerAvatar>();

	private const float ruckusRecordTimer = 6f;

	private const float ruckusDamageThreshold = 20f;

	private const int ruckusHitThreshold = 3;

	private const int carryThrustThreshold = 6;

	private const float carryThrustWindow = 12f;

	private const float ruckusScoreDamageMultiplier = 5f;

	private const float ruckusScoreHit = 15f;

	private const float ruckusScoreShoot = 100f;

	private const float ruckusScoreMineActivated = 100f;

	private const float ruckusScoreExplosionDetonated = 200f;

	private const float ruckusScoreStaffCast = 200f;

	private const float ruckusScoreMeleePhysHit = 100f;

	private const float ruckusScorePhysObjectHitPlayer = 150f;

	private const float ruckusScoreVehicleImpactHitPlayer = 100f;

	private const float ruckusScoreTumble = 50f;

	private const float ruckusScoreCarryThrust = 40f;

	private const float ruckusScoreDriftPerSec = 50f;

	private const float ruckusScoreLaserPerSec = 100f;

	private const float ruckusScoreExplosive = 200f;

	private const float ruckusScoreLimit = 1000f;

	private const float ruckusScoreSleepingCap = 500f;

	private const float ruckusScoreAfterPunish = 800f;

	private const float ruckusScoreAttackShopkeeper = 100f;

	private static readonly float[] angryScoreThresholds = new float[4] { 200f, 400f, 600f, 800f };

	private const float warnCooldownTime = 5f;

	private const float angryObservationMinDuration = 1f;

	private const float angryObservationMaxDuration = 3f;

	private const float angryObservationSensorInterval = 0.4f;

	private const float ruckusJudgeRecoilDegrees = 20f;

	private const float shopkeeperAttentionRange = 15f;

	private float angryObservationSensorTimer;

	private const float warnTellOffStareMin = 1f;

	private const float warnTellOffStareMax = 2f;

	private const float warnTellOffStareHoldMaxSpeed = 6f;

	private const float warnTellOffShakeMin = 1f;

	private const float warnTellOffShakeMax = 3f;

	private const float warnTellOffShakeFrequency = 6f;

	private const float warnTellOffShakeAmplitude = 0.3f;

	private const float warnTellOffShakeMaxSpeed = 15f;

	private const float warnTellOffLectureMin = 1f;

	private const float warnTellOffLectureMax = 2f;

	private const float warnTellOffLectureMaxSpeed = 6f;

	private const float warnTellOffBonkChance = 0.5f;

	private const float warnTellOffBonkWindow = 0.13f;

	private const float warnTellOffBonkMaxSpeed = 40f;

	private const float warnTellOffPullInDuration = 0.18f;

	private const float warnTellOffThrowOutDuration = 0.22f;

	private const float warnTellOffPullInForce = 14f;

	private const float warnTellOffThrowOutForce = 22f;

	private const float warnTellOffThrowOutUp = 7f;

	private const float warnTellOffSensorInterval = 0.3f;

	private static readonly float[][] warnTellOffBonkPatterns = new float[3][]
	{
		new float[3] { 0.1f, 0.5f, 0.9f },
		new float[9] { 0f, 0.2f, 1.2f, 1.4f, 1.6f, 1.8f, 2f, 2.2f, 2.4f },
		new float[4] { 0.25f, 0.75f, 1.25f, 1.75f }
	};

	private static readonly float[] warnTellOffBonkPatternDurations = new float[3] { 1f, 2.5f, 2f };

	private float warnTellOffStareBeforeDuration;

	private float warnTellOffStareAfterDuration;

	private float warnTellOffShakeDuration;

	private float warnTellOffLectureDuration;

	private float warnTellOffBonkDuration;

	private float warnTellOffSensorTimer;

	private bool warnTellOffThrowApplied;

	private bool warnTellOffShakeEntered;

	private bool warnTellOffStareAfterEntered;

	private bool warnTellOffLectureEntered;

	private bool warnTellOffOnEmojiScreen;

	private bool warnTellOffAimFrozen;

	private int warnTellOffBonkSoundsPlayed;

	private const float warnTellOffBonkSoundProximity = 0.2f;

	private bool warnTellOffBonkActive;

	private bool warnTellOffBonkEntered;

	private int warnTellOffBonkPatternIndex;

	private int warnTellOffBonksApplied;

	private float warnTellOffShakePrevY;

	private bool warnTellOffShakeReleaseEnabled;

	private float warnTellOffShakeReleaseTime;

	private bool warnTellOffShakeReleaseFired;

	private const float warnTellOffShakeReleaseChance = 0.3f;

	private const float warnTellOffShakeReleaseMinTime = 0.5f;

	private const float warnTellOffShakeReleaseDirForce = 15f;

	private const float warnTellOffShakeReleaseAwayForce = 8f;

	private bool shakeSoundActive;

	private Rigidbody shakeSoundTarget;

	private float shakeSoundPrevY;

	private bool shakeSoundSampleReady;

	private bool shakeSoundGoingUp;

	private float shakeSoundCooldown;

	private const float shakeSoundCooldownTime = 0.05f;

	[HideInInspector]
	public bool debugRuckus;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
		photonView = GetComponent<PhotonView>();
		HeadPushSetup();
		VoiceBoxSoundClipSampleData = new float[VoiceBoxSoundClipSampleDataLength];
		flashTimer = flashLength;
		flashDelay = flashDelayLength;
		onOffSwitchOriginalPosition = OnOffSwitch.transform.localPosition;
		onOffSwitchMaterial = OnOffSwitch.GetComponent<Renderer>().material;
		onOffSwitchEmissionColor = onOffSwitchMaterial.GetColor("_EmissionColor");
		onOffSwitchEmissionCurrent = onOffSwitchEmissionColor;
		onOffSwitchEmissionTarget = onOffSwitchEmissionColor * 0.1f;
		GameObject[] array = emissiveBodyParts;
		for (int i = 0; i < array.Length; i++)
		{
			Renderer component = array[i].GetComponent<Renderer>();
			if ((bool)component && (bool)component.material)
			{
				emissiveMaterials.Add(component.material);
			}
		}
		if (emissiveMaterials.Count > 0)
		{
			emissionColor = emissiveMaterials[0].GetColor("_EmissionColor");
		}
		if (textMesh == null)
		{
			Debug.LogError("TextMeshProUGUI component is not assigned.");
		}
		bigSensorMainLocalRotation = BigSensor.parent.localRotation;
		emojiTypes = new List<string[]> { noticeEmoji, shootEmoji, idleEmoji, angryEmoji, veryAngryEmoji, scanEmoji, approveEmoji, disapproveEmoji };
	}

	private void Start()
	{
		if (!RunManager.instance.multiplayerPool.ResourceCache.TryGetValue("Items/Item Mine Stun", out var value) || !value)
		{
			value = Resources.Load<GameObject>("Items/Item Mine Stun");
		}
		if ((bool)value)
		{
			itemDenyEffects = value.GetComponent<ItemMineStun>();
		}
		shootLightIntensity = shootLight.lightComponent.intensity;
		hitLightIntensity = hitLight.lightComponent.intensity;
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			currentStateNetworkStartTime = (SemiFunc.IsMultiplayer() ? PhotonNetwork.Time : ((double)Time.time));
			ShopKeeperStateSend();
			ItemReactionSnapshotSend();
		}
		if ((bool)scanLight)
		{
			scanLightIntensityOriginal = scanLight.intensity;
			scanLightSpotAngleOriginal = scanLight.spotAngle;
			itemReactionFlashLight = UnityEngine.Object.Instantiate(scanLight, scanLight.transform.parent);
			itemReactionFlashLight.name = "Item Reaction Light";
			itemReactionFlashLight.intensity = 0f;
			itemReactionFlashLight.enabled = false;
			scanLight.intensity = 0f;
			scanLight.enabled = false;
			scanLightInTimer = 0.2f;
			scanLightOutTimer = 0.2f;
		}
		if ((bool)lineBetweenTwoPoints)
		{
			itemScanLineBetweenTwoPoints = UnityEngine.Object.Instantiate(lineBetweenTwoPoints, lineBetweenTwoPoints.transform.parent);
			itemScanLineBetweenTwoPoints.name = "Item Scan Beam";
			itemScanLineBetweenTwoPoints.baseWidth *= itemBeamScanWidthMultiplier;
			itemScanLineBetweenTwoPoints.baseWidthOscillation *= itemBeamScanWidthMultiplier;
		}
		if ((bool)gunBarrelMesh)
		{
			gunBarrelMaterial = gunBarrelMesh.material;
			gunBarrelMaterial.SetColor("_EmissionColor", Color.black);
		}
		if ((bool)barrelChargeLight)
		{
			barrelChargeLight.intensity = 0f;
			barrelChargeLight.enabled = false;
		}
		if ((bool)grabLoopSource)
		{
			grabLoop.Source = grabLoopSource;
		}
		if (UnityEngine.Random.Range(0, 10) == 0 && SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SetSkullActiveRPC", RpcTarget.All);
			}
			else
			{
				SetSkullActiveRPC();
			}
		}
	}

	private void OnDisable()
	{
		itemDenyBeamTimer = 0f;
		itemDenyBeamTarget = null;
	}

	private void Update()
	{
		NetworkTargetsResolveTick();
		ItemReactionSnapshotTick();
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			StateMachine();
			if (currentState != State.Flash && currentState != State.Sleeping)
			{
				SensorBreakers();
			}
			if (shopkeeperItemScanCooldown > 0f)
			{
				shopkeeperItemScanCooldown -= Time.deltaTime;
			}
			RuckusRecordTick();
			ItemDiscountDeniedTick();
			ItemScanProximityLogic();
			if (currentState == State.Sleeping && !sleepColliderActive && SemiFunc.PerSecond(5f, this))
			{
				SemiLogger.LogJannek("CHECKING");
				if (Physics.OverlapSphere(sleepCollider.transform.position, sleepCollider.radius, SemiFunc.LayerMaskGetPlayersAndPhysObjects()).Length == 0)
				{
					ActivateSleepCollider();
				}
			}
			if (currentState != State.Sleeping && sleepColliderActive && SemiFunc.PerSecond(5f, this) && Physics.OverlapSphere(awakeCollider.transform.position, awakeCollider.radius, SemiFunc.LayerMaskGetPlayersAndPhysObjects()).Length == 0)
			{
				ActivateAwakeCollider();
			}
		}
		ItemScanPresentationSyncLogic();
		if (onOffCooldown > 0f)
		{
			onOffCooldown -= Time.deltaTime;
		}
		onOffSwitchEmissionCurrent = Color.Lerp(onOffSwitchEmissionCurrent, onOffSwitchEmissionTarget, Time.deltaTime * 10f);
		onOffSwitchMaterial.SetColor("_EmissionColor", onOffSwitchEmissionCurrent);
		if (onOffSwitchActive)
		{
			onOffSwitchEval += 5f * Time.deltaTime;
			onOffSwitchEval = Mathf.Clamp01(onOffSwitchEval);
			AnimationCurve animationCurve = (onOffSwitchTurningOff ? switchOnCurve : switchOffCurve);
			OnOffSwitch.transform.localPosition = new Vector3(onOffSwitchOriginalPosition.x, onOffSwitchOriginalPosition.y - 0.08f * animationCurve.Evaluate(onOffSwitchEval), onOffSwitchOriginalPosition.z);
			if (onOffSwitchEval >= 1f)
			{
				onOffSwitchActive = false;
			}
		}
		if (currentState == State.Flash || currentState == State.Aim || currentState == State.Shoot || currentState == State.WaitForRuckusPlayer || currentState == State.SeeRuckusPlayer || currentState == State.SeeWarnPlayer || currentState == State.GrabRuckusPlayer || currentState == State.AngryObservation || currentState == State.WarnGrabPlayer || currentState == State.WarnTellOff)
		{
			LookAtPlayer();
			if ((currentState == State.Aim || currentState == State.Shoot || currentState == State.SeeRuckusPlayer || currentState == State.SeeWarnPlayer || currentState == State.GrabRuckusPlayer || currentState == State.AngryObservation || currentState == State.WarnGrabPlayer || currentState == State.WarnTellOff) && (bool)playerTarget)
			{
				UpdateGunCogTarget();
			}
		}
		if (currentState == State.Aim || currentState == State.GrabRuckusPlayer || currentState == State.JudgeRuckusPlayer || currentState == State.WarnGrabPlayer || currentState == State.WarnTellOff || ItemControlState(currentState))
		{
			if (!gunArmSoundPlayedExtend)
			{
				moveBig.Play(gunArm.position);
			}
			gunArmSoundPlayedExtend = true;
			float num = gunArm.localEulerAngles.x;
			if (num > 180f)
			{
				num -= 360f;
			}
			if (Mathf.Abs(num - -70f) < 5f && !gunBarrelActiveOut && gunBarrelLerp < 1f)
			{
				gunBarrelActiveOut = true;
				gunBarrelActiveIn = false;
				gunBarrelLerp = 0f;
			}
		}
		else
		{
			if (gunBarrelActiveOut || gunBarrelLerp > 0f)
			{
				gunBarrelActiveOut = false;
				if (!gunBarrelActiveIn)
				{
					gunBarrelActiveIn = true;
					gunBarrelLerp = 0f;
				}
			}
			gunArmSoundPlayedExtend = false;
		}
		if (currentState == State.Sleeping)
		{
			if (pose.currentPose != pose.GetPoseByName("Sleeping"))
			{
				pose.SetPoseByName("Sleeping");
			}
			idleLoop.PlayLoop(playing: false, 10f, 10f);
			if (emissionEnabled)
			{
				emissionDelay -= Time.deltaTime;
				if (emissionDelay <= 0f)
				{
					foreach (Material emissiveMaterial in emissiveMaterials)
					{
						emissiveMaterial.SetColor("_EmissionColor", emissionColor * 0.1f);
					}
					DisplayEmoji();
					GameObject[] array = sensorLights;
					for (int i = 0; i < array.Length; i++)
					{
						array[i].SetActive(value: false);
					}
					lightsOff.Play(base.transform.position);
					emissionEnabled = false;
					emissionDelay = emissionDelayDuration;
				}
			}
		}
		else
		{
			if (!emissionEnabled)
			{
				emissionDelay -= Time.deltaTime;
				if (emissionDelay <= 0f)
				{
					foreach (Material emissiveMaterial2 in emissiveMaterials)
					{
						emissiveMaterial2.SetColor("_EmissionColor", emissionColor);
					}
					GameObject[] array = sensorLights;
					for (int i = 0; i < array.Length; i++)
					{
						array[i].SetActive(value: true);
					}
					lightsOn.Play(base.transform.position);
					emissionEnabled = true;
					emissionDelay = emissionDelayDuration;
				}
			}
			if (currentState == State.Aim || currentState == State.WaitForRuckusPlayer || currentState == State.SeeRuckusPlayer || currentState == State.GrabRuckusPlayer || currentState == State.JudgeRuckusPlayer || currentState == State.Shoot || currentState == State.AngryObservation || currentState == State.WarnTellOff || ItemNegativeState(currentState))
			{
				foreach (Material emissiveMaterial3 in emissiveMaterials)
				{
					emissiveMaterial3.SetColor("_EmissionColor", emissionColorGrab);
				}
			}
			else if (emissionEnabled)
			{
				foreach (Material emissiveMaterial4 in emissiveMaterials)
				{
					emissiveMaterial4.SetColor("_EmissionColor", emissionColor);
				}
			}
		}
		if (currentState == State.Shoot || currentState == State.Aim || currentState == State.GrabRuckusPlayer || currentState == State.JudgeRuckusPlayer || currentState == State.WarnGrabPlayer || currentState == State.WarnTellOff || ItemControlState(currentState))
		{
			if ((currentState == State.Shoot || currentState == State.Aim || currentState == State.GrabRuckusPlayer || currentState == State.JudgeRuckusPlayer || currentState == State.WarnGrabPlayer || currentState == State.WarnTellOff || ItemAimPoseState(currentState)) && pose.currentPose != pose.GetPoseByName("Aim"))
			{
				pose.SetPoseByName("Aim");
			}
			float value = Vector3.Distance(b: (!ItemControlState(currentState)) ? (playerTarget ? playerTarget.transform.position : ((grabBeamOverrideTarget != Vector3.zero) ? grabBeamOverrideTarget : base.transform.position)) : (ItemTargetValid() ? itemReactObject.centerPoint : ((grabBeamOverrideTarget != Vector3.zero) ? grabBeamOverrideTarget : base.transform.position)), a: base.transform.position);
			float num2 = Mathf.Lerp(50f, 0f, Mathf.InverseLerp(4f, 10f, value));
			gunArmTarget = Quaternion.Euler(-70f, 0f - num2, num2);
			if (currentState == State.Shoot || currentState == State.JudgeRuckusPlayer)
			{
				rotationSpringX.speed = 30f;
				rotationSpringY.speed = 40f;
				rotationSpringY.damping = 0.9f;
			}
			else
			{
				rotationSpringX.speed = 3f;
				rotationSpringY.speed = 20f;
				rotationSpringY.damping = 0.35f;
			}
			gunReadyReset = false;
		}
		else if (!gunReadyReset)
		{
			moveBig.Play(gunArm.position);
			gunArmTarget = Quaternion.Euler(0f, 0f, 0f);
			gunCogTarget.eulerAngles = new Vector3(0f, 0f, 0f);
			rotationSpringX.speed = rotationSpeed;
			rotationSpringY.speed = rotationSpeed;
			rotationSpringY.damping = rotationDampening;
			gunReadyReset = true;
		}
		if (currentState == State.WakeUp || currentState == State.Observe || currentState == State.Flash)
		{
			if (pose.currentPose != pose.GetPoseByName("Idle"))
			{
				pose.SetPoseByName("Idle");
			}
			idleLoop.PlayLoop(playing: true, 10f, 10f);
		}
		if (currentState == State.SeeRuckusPlayer || currentState == State.SeeWarnPlayer || currentState == State.WaitForRuckusPlayer)
		{
			if (pose.currentPose != pose.GetPoseByName("Shock"))
			{
				pose.SetPoseByName("Shock");
			}
			idleLoop.PlayLoop(playing: true, 10f, 10f);
		}
		if (currentState == State.Hurt && pose.currentPose != pose.GetPoseByName("Hurt"))
		{
			pose.SetPoseByName("Hurt");
		}
		if (currentState == State.Shock)
		{
			if ((bool)itemTarget)
			{
				LookAtItem();
			}
			if (pose.currentPose != pose.GetPoseByName("Shock"))
			{
				pose.SetPoseByName("Shock");
			}
		}
		if (InItemReactionFlow())
		{
			LookAtItemReactTarget();
			idleLoop.PlayLoop(playing: true, 10f, 10f);
			if (currentState == State.ReactPositive)
			{
				if (pose.currentPose != pose.GetPoseByName("Idle"))
				{
					pose.SetPoseByName("Idle");
				}
			}
			else if (ItemScanPoseState(currentState) && pose.currentPose != pose.GetPoseByName("Shock"))
			{
				pose.SetPoseByName("Shock");
			}
		}
		pose.OverrideBoneLocalRotation(BigSensor.parent, bigSensorMainLocalRotation);
		LineRendererLogic();
		HurtColliderTimer();
		SeeRuckusScanLogic();
		BeamOverridePing();
		ItemReactionBeamOverridePing();
		LineBetweenTwoPointsLogic();
		ItemScanBeamLogic();
		PlayerEyesOverrideLogic();
		ScanLightLogic();
		JudgeChargeLogic();
		GrabLoopLogic();
		BeamOverrideTick();
		BeamFromSensorTick();
		EmojiScreenGlitchLogic();
		ShakeSoundLocalLogic();
		if (currentState == State.NoticeItem || currentState == State.ScanObject || currentState == State.DenyItem)
		{
			BigSensorActive = false;
			BigSensorLerp = 0f;
		}
		else if (BigSensorActive)
		{
			if (BigSensorLerp == 0f)
			{
				bigSensorSound.Play(BigSensor.position);
			}
			BigSensorLerp += BigSensorLerpSpeed * Time.deltaTime;
			if (BigSensorLerp >= 1f)
			{
				BigSensorLerp = 0f;
				BigSensorActive = false;
			}
		}
		BigSensor.localPosition = new Vector3(0f, BigSensorCurve.Evaluate(BigSensorLerp), 0f);
		BigSensor.localEulerAngles = new Vector3(0f, BigSensorCurve.Evaluate(BigSensorLerp) * 500f, 0f);
		if (SmallSensorActive)
		{
			if (SmallSensorLerp == 0f)
			{
				smallSensorSound.Play(SmallSensor.position);
			}
			SmallSensorLerp += SmallSensorLerpSpeed * Time.deltaTime;
			if (SmallSensorLerp >= 1f)
			{
				SmallSensorLerp = 0f;
				SmallSensorActive = false;
			}
		}
		SmallSensor.localPosition = new Vector3(0f, SmallSensorCurve.Evaluate(SmallSensorLerp), 0f);
		SmallSensor.localEulerAngles = new Vector3(0f, SmallSensorCurve.Evaluate(SmallSensorLerp) * 1000f, 0f);
		if (gunBarrelActiveOut)
		{
			if (gunBarrelLerp == 0f)
			{
				moveSmall.Play(gunBarrelBig.position);
			}
			gunBarrelLerp += gunBarrelLerpSpeed * Time.deltaTime;
			if (gunBarrelLerp >= 1f)
			{
				gunBarrelLerp = 1f;
				gunBarrelActiveOut = false;
			}
			gunBarrelBig.localPosition = new Vector3(0f, barrelCurveOut.Evaluate(gunBarrelLerp), 0f);
			gunBarrelSmall.localPosition = new Vector3(0f, barrelCurveOut.Evaluate(gunBarrelLerp), 0f);
		}
		else if (gunBarrelActiveIn)
		{
			if (gunBarrelLerp == 0f)
			{
				moveSmall.Play(gunBarrelBig.position);
			}
			gunBarrelLerp += gunBarrelLerpSpeed * Time.deltaTime;
			if (gunBarrelLerp >= 1f)
			{
				gunBarrelLerp = 1f;
				gunBarrelActiveIn = false;
			}
			gunBarrelBig.localPosition = new Vector3(0f, barrelCurveIn.Evaluate(gunBarrelLerp), 0f);
			gunBarrelSmall.localPosition = new Vector3(0f, barrelCurveIn.Evaluate(gunBarrelLerp), 0f);
			if (!gunBarrelActiveIn)
			{
				gunBarrelLerp = 0f;
			}
		}
		if (VoiceBoxActive && Time.time - VoiceBoxSoundTime > voiceCoolDown)
		{
			PlayLine(UnityEngine.Random.Range(0, voiceBoxSoundClips.Count));
			VoiceBoxSoundTime = Time.time;
			VoiceBoxActive = false;
		}
		if (VoiceBoxActiveAngry && Time.time - VoiceBoxSoundTime > voiceCoolDown)
		{
			PlayLine(UnityEngine.Random.Range(0, voiceBoxSoundClipsAngry.Count), 1);
			VoiceBoxSoundTime = Time.time;
			VoiceBoxActiveAngry = false;
		}
		if (VoiceBoxActiveSee && voiceBoxSoundClipsSee.Count > 0 && Time.time - VoiceBoxSoundTime > voiceCoolDown)
		{
			PlayLine(UnityEngine.Random.Range(0, voiceBoxSoundClipsSee.Count), 2);
			VoiceBoxSoundTime = Time.time;
			VoiceBoxActiveSee = false;
		}
		if (VoiceBoxActiveGrab && voiceBoxSoundClipsGrab.Count > 0 && Time.time - VoiceBoxSoundTime > voiceCoolDown)
		{
			PlayLine(UnityEngine.Random.Range(0, voiceBoxSoundClipsGrab.Count), 3);
			VoiceBoxSoundTime = Time.time;
			VoiceBoxActiveGrab = false;
		}
		if (VoiceBoxActiveJudge && voiceBoxSoundClipsJudge.Count > 0 && Time.time - VoiceBoxSoundTime > voiceCoolDown)
		{
			PlayLine(UnityEngine.Random.Range(0, voiceBoxSoundClipsJudge.Count), 4);
			VoiceBoxSoundTime = Time.time;
			VoiceBoxActiveJudge = false;
		}
		float voiceBoxSoundClipLoudness = VoiceBoxSoundClipLoudness;
		voiceBoxSoundClipLoudness = Mathf.Log10(voiceBoxSoundClipLoudness * 10f + 1f);
		voiceBoxSoundClipLoudness = Mathf.Lerp(0.8f, 1.2f, Mathf.Clamp01(voiceBoxSoundClipLoudness / 3f));
		VoiceBox.localScale = new Vector3(voiceBoxSoundClipLoudness, voiceBoxSoundClipLoudness, voiceBoxSoundClipLoudness);
		float voiceBoxSoundClipLoudness2 = VoiceBoxSoundClipLoudness;
		voiceBoxSoundClipLoudness2 = Mathf.Log10(voiceBoxSoundClipLoudness2 * 1000f + 1f);
		voiceBoxSoundClipLoudness2 = Mathf.Lerp(0f, -0.05f, Mathf.Clamp01(voiceBoxSoundClipLoudness2 / 3f));
		VoiceBox.localPosition = new Vector3(voiceBoxSoundClipLoudness2, 0f, voiceBoxSoundClipLoudness2);
		if (VoiceBoxSoundClipTimer <= 0f)
		{
			VoiceBoxSoundClipTimer = 0.01f;
			VoiceBoxSoundClipLoudness = 0f;
			if ((bool)voiceBoxSource.clip && voiceBoxSource.isPlaying)
			{
				voiceBoxSource.clip.GetData(VoiceBoxSoundClipSampleData, voiceBoxSource.timeSamples);
				float[] voiceBoxSoundClipSampleData = VoiceBoxSoundClipSampleData;
				foreach (float f in voiceBoxSoundClipSampleData)
				{
					VoiceBoxSoundClipLoudness += Mathf.Abs(f);
				}
				VoiceBoxSoundClipLoudness /= VoiceBoxSoundClipSampleDataLength;
			}
		}
		else
		{
			VoiceBoxSoundClipTimer -= Time.deltaTime;
		}
		if (flashActive)
		{
			Flash.SetActive(value: true);
			if (flashTimer == flashLength)
			{
				FlashSound.Play(base.transform.position);
			}
			if (flashTimer > 0f)
			{
				flashTimer -= Time.deltaTime;
			}
			else
			{
				Flash.SetActive(value: false);
				flashActive = false;
				flashTimer = flashLength;
			}
		}
		if (shootLightActive)
		{
			shootLight.lightComponent.intensity -= Time.deltaTime * 20f;
			if (shootLight.lightComponent.intensity <= 0f)
			{
				shootLight.lightComponent.enabled = false;
				shootLightActive = false;
			}
		}
		if (hitLightActive)
		{
			hitLight.lightComponent.intensity -= Time.deltaTime * 20f;
			if (hitLight.lightComponent.intensity <= 0f)
			{
				hitLight.lightComponent.enabled = false;
				hitLightActive = false;
			}
		}
		aimHorizontal.localRotation = SemiFunc.SpringQuaternionGet(rotationSpringY, rotationTargetY);
		aimVertical.localRotation = SemiFunc.SpringQuaternionGet(rotationSpringX, rotationTargetX);
		rotationSpringX.damping = rotationDampening;
		gunCog.localRotation = SemiFunc.SpringQuaternionGet(gunCogSpring, gunCogTarget);
		gunArm.localRotation = SemiFunc.SpringQuaternionGet(gunArmSpring, gunArmTarget);
		gunArmSpring.speed = 20f;
		gunArmSpring.damping = 0.35f;
		float num3 = Quaternion.Angle(prevAimHorizontalRot, aimHorizontal.localRotation) / Time.deltaTime;
		if (num3 > 10f)
		{
			GameDirector.instance.CameraShake.ShakeDistance(num3 * 0.005f, 3f, 8f, base.transform.position, 0.2f);
			if (num3 > 75f && moveShakeImpactReady)
			{
				GameDirector.instance.CameraImpact.ShakeDistance(num3 * 0.005f, 3f, 8f, base.transform.position, 0.05f);
				moveShakeImpactReady = false;
			}
		}
		else
		{
			moveShakeImpactReady = true;
		}
		float num4 = Quaternion.Angle(prevAimVerticalRot, aimVertical.localRotation) / Time.deltaTime;
		prevAimHorizontalRot = aimHorizontal.localRotation;
		prevAimVerticalRot = aimVertical.localRotation;
		moveLoopHorizontal.PlayLoop(num3 > 1f, 10f, 10f, Mathf.Lerp(0.9f, 1.1f, Mathf.InverseLerp(0f, 60f, num3)));
		moveLoopVertical.PlayLoop(num4 > 1f, 10f, 10f, Mathf.Lerp(0.9f, 1.1f, Mathf.InverseLerp(0f, 60f, num4)));
	}

	private void StateMachine()
	{
		switch (currentState)
		{
		case State.Sleeping:
			StateSleeping();
			break;
		case State.WakeUp:
			StateWakeUp();
			break;
		case State.Observe:
			StateObserve();
			break;
		case State.Flash:
			StateFlash();
			break;
		case State.Shock:
			StateShock();
			break;
		case State.Hurt:
			StateHurt();
			break;
		case State.Aim:
			StateAim();
			break;
		case State.WaitForRuckusPlayer:
			StateWaitForRuckusPlayer();
			break;
		case State.SeeRuckusPlayer:
			StateSeeRuckusPlayer();
			break;
		case State.GrabRuckusPlayer:
			StateGrabRuckusPlayer();
			break;
		case State.JudgeRuckusPlayer:
			StateJudgeRuckusPlayer();
			break;
		case State.Shoot:
			StateShoot();
			break;
		case State.AngryObservation:
			StateAngryObservation();
			break;
		case State.WarnGrabPlayer:
			StateWarnGrabPlayer();
			break;
		case State.WarnTellOff:
			StateWarnTellOff();
			break;
		case State.SeeWarnPlayer:
			StateSeeWarnPlayer();
			break;
		case State.NoticeItem:
			StateNoticeItem();
			break;
		case State.DenyItem:
			StateDenyItem();
			break;
		case State.ScanObject:
			StateScanObject();
			break;
		case State.Verdict:
			StateVerdict();
			break;
		case State.ReactPositive:
			StateReactPositive();
			break;
		case State.ReactNegative:
			StateReactNegative();
			break;
		case State.NegativeGrab:
			StateNegativeGrab();
			break;
		case State.NegativeMeleeGrab:
			StateNegativeMeleeGrab();
			break;
		case State.NegativeMeleeWindup:
			StateNegativeMeleeWindup();
			break;
		case State.NegativeMeleeSwing:
			StateNegativeMeleeSwing();
			break;
		case State.NegativeShakeToss:
			StateNegativeShakeToss();
			break;
		case State.PositiveGrab:
			StatePositiveGrab();
			break;
		case State.PositivePlay:
			StatePositivePlay();
			break;
		case State.GoToSleep:
			break;
		}
	}

	public void OnTriggerEnterLogic(Collider other)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || currentState == State.Sleeping || !other.isTrigger)
		{
			return;
		}
		HurtCollider component = other.GetComponent<HurtCollider>();
		if (!component)
		{
			return;
		}
		PhysGrabObject componentInParent = component.GetComponentInParent<PhysGrabObject>();
		if ((!ItemControlState(currentState) || !componentInParent || !(componentInParent == itemReactObject)) && component.enemyDamage > 0 && !InRuckusFlow() && !InWarnFlow())
		{
			if (InItemReactionFlow())
			{
				EndItemReaction();
			}
			UpdateState(State.Hurt);
		}
	}

	private bool InRuckusFlow()
	{
		if (currentState != State.WaitForRuckusPlayer && currentState != State.SeeRuckusPlayer && currentState != State.GrabRuckusPlayer && currentState != State.JudgeRuckusPlayer)
		{
			return currentState == State.Shoot;
		}
		return true;
	}

	private bool InWarnFlow()
	{
		if (currentState != State.SeeWarnPlayer && currentState != State.WarnGrabPlayer)
		{
			return currentState == State.WarnTellOff;
		}
		return true;
	}

	private bool ShopkeeperHoldingPlayer()
	{
		if (currentState != State.GrabRuckusPlayer && currentState != State.JudgeRuckusPlayer && currentState != State.WarnGrabPlayer)
		{
			return currentState == State.WarnTellOff;
		}
		return true;
	}

	private void UpdateState(State _state)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && _state != currentState && (!InItemReactionFlow() || !itemReactObject || ItemReactionState(_state)))
		{
			OnLeavingStateVisualCleanup(currentState, _state);
			currentState = _state;
			currentStateEnterTime = Time.time;
			currentStateNetworkStartTime = (SemiFunc.IsMultiplayer() ? PhotonNetwork.Time : ((double)Time.time));
			stateImpulse = true;
			stateTimer = 0f;
			ShopKeeperStateSend();
		}
	}

	private void ShopKeeperStateSend()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			int num = (((bool)playerTarget && (bool)playerTarget.photonView) ? playerTarget.photonView.ViewID : (-1));
			int num2 = (((bool)itemReactObject && (bool)itemReactObject.photonView) ? itemReactObject.photonView.ViewID : (-1));
			int num3 = (((bool)itemReactPlayer && (bool)itemReactPlayer.photonView) ? itemReactPlayer.photonView.ViewID : (-1));
			networkPlayerTargetViewID = num;
			networkItemTargetViewID = num2;
			networkItemReactPlayerViewID = num3;
			if (GameManager.Multiplayer())
			{
				PhotonNetwork.RemoveBufferedRPCs(photonView.ViewID, "UpdateStateRPC");
				photonView.RPC("UpdateStateRPC", RpcTarget.AllBuffered, currentState, num, num2, num3, itemScanSeed, currentStateNetworkStartTime, itemDiscountAttempts, itemScanAim);
			}
			else
			{
				UpdateStateRPC(currentState, num, num2, num3, itemScanSeed, currentStateNetworkStartTime, itemDiscountAttempts, itemScanAim);
			}
		}
	}

	private void NetworkTargetsResolveTick()
	{
		if (!SemiFunc.IsMultiplayer())
		{
			return;
		}
		networkTargetRetryTimer -= Time.deltaTime;
		if (networkTargetRetryTimer > 0f)
		{
			return;
		}
		networkTargetRetryTimer = 0.25f;
		if (networkPlayerTargetViewID <= 0)
		{
			playerTarget = null;
		}
		if (networkItemReactPlayerViewID <= 0)
		{
			itemReactPlayer = null;
		}
		if (networkItemTargetViewID <= 0)
		{
			itemReactObject = null;
			itemTarget = null;
		}
		if (networkPlayerTargetViewID > 0 && (!playerTarget || !playerTarget.photonView || playerTarget.photonView.ViewID != networkPlayerTargetViewID))
		{
			foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
			{
				if ((bool)item && (bool)item.photonView && item.photonView.ViewID == networkPlayerTargetViewID)
				{
					playerTarget = item;
					break;
				}
			}
		}
		if (networkItemReactPlayerViewID > 0 && (!itemReactPlayer || !itemReactPlayer.photonView || itemReactPlayer.photonView.ViewID != networkItemReactPlayerViewID))
		{
			foreach (PlayerAvatar item2 in SemiFunc.PlayerGetList())
			{
				if ((bool)item2 && (bool)item2.photonView && item2.photonView.ViewID == networkItemReactPlayerViewID)
				{
					itemReactPlayer = item2;
					break;
				}
			}
		}
		if (networkItemTargetViewID <= 0 || ((bool)itemReactObject && (bool)itemReactObject.photonView && itemReactObject.photonView.ViewID == networkItemTargetViewID))
		{
			return;
		}
		PhotonView photonView = PhotonView.Find(networkItemTargetViewID);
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
				itemReactObject = physGrabObject;
				itemTarget = physGrabObject.transform;
			}
		}
	}

	private void OnLeavingStateVisualCleanup(State _from, State _to)
	{
		if (_from == State.DenyItem)
		{
			itemDenyBeamTimer = 0f;
			itemDenyBeamTarget = null;
		}
		bool num = _from == State.GrabRuckusPlayer || _from == State.JudgeRuckusPlayer || _from == State.WarnGrabPlayer || _from == State.WarnTellOff;
		bool flag = _to == State.GrabRuckusPlayer || _to == State.JudgeRuckusPlayer || _to == State.WarnGrabPlayer || _to == State.WarnTellOff;
		if (num && !flag)
		{
			ForceClearGrabBeamOverride(_to != State.Shoot);
		}
		bool num2 = _from == State.SeeRuckusPlayer || _from == State.SeeWarnPlayer || _from == State.WaitForRuckusPlayer;
		bool flag2 = flag || _to == State.SeeRuckusPlayer || _to == State.SeeWarnPlayer || _to == State.WaitForRuckusPlayer;
		if (num2 && !flag2)
		{
			scanBeamOverrideTimer = 0f;
			scanBeamOverrideActive = false;
			scanBeamOverrideTarget = Vector3.zero;
		}
		if (_from == State.WarnTellOff && _to != State.WarnTellOff)
		{
			warnTellOffOnEmojiScreen = false;
			warnTellOffAimFrozen = false;
		}
		if ((_from == State.WarnTellOff || _from == State.NegativeShakeToss) && shakeSoundActive && SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ShakeSoundEndRPC", RpcTarget.All);
			}
			else
			{
				ShakeSoundEndRPC();
			}
		}
		if (_from == State.AngryObservation && _to != State.AngryObservation)
		{
			VoiceBoxActiveAngry = false;
		}
		bool num3 = _from == State.GrabRuckusPlayer || _from == State.JudgeRuckusPlayer || _from == State.WarnTellOff;
		bool flag3 = _to == State.GrabRuckusPlayer || _to == State.JudgeRuckusPlayer || _to == State.WarnTellOff || _to == State.Shoot;
		if (num3 && !flag3)
		{
			judgeCharge = 0f;
			judgeReleaseActive = false;
			judgeReleaseTimer = 0f;
			grabReached = false;
			grabReachTimer = 0f;
		}
	}

	private void StateSleeping()
	{
	}

	private void StateWakeUp()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 1f;
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			UpdateState(State.Observe);
		}
	}

	private void StateObserve()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 5f;
			VoiceBoxActive = true;
			IdleScan();
			ShowNewEmoji(idleEmoji);
			if (skipPendingRuckusOnNextObserve)
			{
				skipPendingRuckusOnNextObserve = false;
			}
			else
			{
				CheckPendingRuckusActions();
				if (currentState != State.Observe)
				{
					return;
				}
			}
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			IdleScan();
			stateTimer = 5f;
			if (UnityEngine.Random.Range(0, 3) == 0)
			{
				UpdateState(State.Flash);
			}
		}
	}

	private void StateAngryObservation()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = UnityEngine.Random.Range(1f, 3f);
			VoiceBoxActiveAngry = true;
			ShowNewEmoji(angryEmoji);
			angryObservationSensorTimer = 0f;
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SmallSensorBreakerRPC", RpcTarget.All);
				photonView.RPC("BigSensorBreakerRPC", RpcTarget.All);
			}
			else
			{
				SmallSensorBreakerRPC();
				BigSensorBreakerRPC();
			}
		}
		if (!PlayerTargetValid())
		{
			UpdateState(State.Observe);
			return;
		}
		angryObservationSensorTimer -= Time.deltaTime;
		if (angryObservationSensorTimer <= 0f)
		{
			angryObservationSensorTimer = 0.4f;
			bool flag = UnityEngine.Random.Range(0, 2) == 0;
			if (SemiFunc.IsMultiplayer())
			{
				if (flag)
				{
					photonView.RPC("BigSensorBreakerRPC", RpcTarget.All);
				}
				else
				{
					photonView.RPC("SmallSensorBreakerRPC", RpcTarget.All);
				}
			}
			else if (flag)
			{
				BigSensorBreakerRPC();
			}
			else
			{
				SmallSensorBreakerRPC();
			}
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			UpdateState(State.Observe);
		}
	}

	private void TriggerAngryObservation(PlayerAvatar _offender)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)_offender && currentState == State.Observe)
		{
			playerTarget = _offender;
			prevPlayerTarget = _offender;
			if (SemiFunc.IsMultiplayer() && (bool)_offender.photonView)
			{
				photonView.RPC("UpdatePlayerTargetRPC", RpcTarget.Others, _offender.photonView.ViewID);
			}
			UpdateState(State.AngryObservation);
		}
	}

	public void WarnPlayer(PlayerAvatar _player)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)_player && !InItemReactionFlow() && currentState != State.Sleeping && currentState != State.WakeUp && (!(playerTarget == _player) || !InWarnFlow()) && !InRuckusFlow())
		{
			if ((currentState == State.WarnGrabPlayer || currentState == State.WarnTellOff) && PlayerTargetValid() && playerTarget != _player)
			{
				ThrowCurrentTargetAway();
			}
			playerTarget = _player;
			prevPlayerTarget = _player;
			if (SemiFunc.IsMultiplayer() && (bool)_player.photonView)
			{
				photonView.RPC("UpdatePlayerTargetRPC", RpcTarget.Others, _player.photonView.ViewID);
			}
			UpdateState(State.SeeWarnPlayer);
		}
	}

	private void StateSeeWarnPlayer()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 1.5f;
			VoiceBoxActiveSee = true;
			ShowNewEmoji(noticeEmoji);
		}
		if (!PlayerTargetValid())
		{
			UpdateState(State.Observe);
			return;
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			UpdateState(State.Observe);
		}
	}

	private void StateWarnGrabPlayer()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 12f;
			grabReachTimer = 0f;
			grabReached = false;
			stuckActive = false;
			stuckPhaseDislodge = false;
			stuckPhaseTimer = 0f;
			stuckNotClosingTimer = 0f;
			stuckPrevDistance = float.MaxValue;
			stuckPushDirection = Vector3.zero;
			VoiceBoxActiveAngry = true;
			grabBeamReleaseSoundPlayed = false;
			ShowNewEmoji(noticeEmoji);
			if (PlayerTargetValid())
			{
				Vector3 pos = ((playerTarget.isTumbling && (bool)playerTarget.tumble && (bool)playerTarget.tumble.rb) ? playerTarget.tumble.rb.position : playerTarget.transform.position);
				PlayGrabSound(pos);
			}
			else
			{
				PlayGrabSound(gunTipBigTransform.position);
			}
			if (PlayerTargetValid() && (bool)playerTarget.tumble && !playerTarget.isTumbling)
			{
				playerTarget.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
			}
			if (PlayerTargetValid() && (bool)playerPoint)
			{
				Vector3 vector = ((playerTarget.isTumbling && (bool)playerTarget.tumble && (bool)playerTarget.tumble.rb) ? playerTarget.tumble.rb.position : playerTarget.transform.position);
				grabInitialDistance = Mathf.Max(0.01f, Vector3.Distance(vector, playerPoint.position));
			}
			ForceReleasePlayerTargetGrabs();
		}
		if (!PlayerTargetValid())
		{
			PlayReleaseSoundOnce(playerPoint ? playerPoint.position : gunTipBigTransform.position);
			UpdateState(State.Observe);
			return;
		}
		Vector3 pos2 = ((playerTarget.isTumbling && (bool)playerTarget.tumble && (bool)playerTarget.tumble.rb) ? playerTarget.tumble.rb.position : playerTarget.transform.position);
		if (Vector3.Distance(pos2, playerPoint.position) <= 1f)
		{
			UpdateState(State.WarnTellOff);
			return;
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			PlayReleaseSoundOnce(pos2);
			UpdateState(State.Observe);
		}
	}

	private void StateWarnTellOff()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			warnTellOffStareBeforeDuration = UnityEngine.Random.Range(1f, 2f);
			warnTellOffShakeDuration = UnityEngine.Random.Range(1f, 3f);
			warnTellOffStareAfterDuration = UnityEngine.Random.Range(1f, 2f);
			warnTellOffLectureDuration = UnityEngine.Random.Range(1f, 2f);
			warnTellOffBonkActive = UnityEngine.Random.value < 0.5f;
			if (warnTellOffBonkActive)
			{
				warnTellOffBonkPatternIndex = UnityEngine.Random.Range(0, warnTellOffBonkPatterns.Length);
				warnTellOffBonkDuration = warnTellOffBonkPatternDurations[warnTellOffBonkPatternIndex];
			}
			else
			{
				warnTellOffBonkPatternIndex = 0;
				warnTellOffBonkDuration = 0f;
			}
			warnTellOffBonksApplied = 0;
			warnTellOffBonkEntered = false;
			warnTellOffShakeReleaseEnabled = UnityEngine.Random.value < 0.3f;
			warnTellOffShakeReleaseFired = false;
			warnTellOffShakeReleaseTime = (warnTellOffShakeReleaseEnabled ? UnityEngine.Random.Range(0.5f, Mathf.Max(0.6f, warnTellOffShakeDuration - 0.1f)) : (-1f));
			stateTimer = warnTellOffStareBeforeDuration + warnTellOffShakeDuration + warnTellOffStareAfterDuration + warnTellOffLectureDuration + warnTellOffBonkDuration + 0.18f + 0.22f;
			warnTellOffSensorTimer = 0f;
			warnTellOffThrowApplied = false;
			warnTellOffShakeEntered = false;
			warnTellOffStareAfterEntered = false;
			warnTellOffLectureEntered = false;
			warnTellOffBonkSoundsPlayed = 0;
			FreezeAim(rotationTargetX, rotationTargetY);
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("WarnTellOffOnEmojiScreenRPC", RpcTarget.All, false);
				photonView.RPC("WarnTellOffAimFrozenRPC", RpcTarget.All, true);
			}
			else
			{
				WarnTellOffOnEmojiScreenRPC(_on: false);
				WarnTellOffAimFrozenRPC(_frozen: true);
			}
			VoiceBoxActiveAngry = true;
			ShowNewEmoji(angryEmoji);
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SmallSensorBreakerRPC", RpcTarget.All);
				photonView.RPC("BigSensorBreakerRPC", RpcTarget.All);
			}
			else
			{
				SmallSensorBreakerRPC();
				BigSensorBreakerRPC();
			}
		}
		if (!PlayerTargetValid())
		{
			PlayReleaseSoundOnce(playerPoint ? playerPoint.position : gunTipBigTransform.position);
			UpdateState(State.Observe);
			return;
		}
		float num = warnTellOffStareBeforeDuration;
		float num2 = num + warnTellOffShakeDuration;
		float num3 = num2 + warnTellOffStareAfterDuration;
		float num4 = num3 + warnTellOffLectureDuration;
		float num5 = num4 + warnTellOffBonkDuration + 0.18f + 0.22f - stateTimer;
		if (!warnTellOffShakeEntered && num5 >= num)
		{
			warnTellOffShakeEntered = true;
			warnTellOffShakePrevY = 0f;
			if (PlayerTargetValid() && (bool)playerTarget.photonView)
			{
				int viewID = playerTarget.photonView.ViewID;
				if (SemiFunc.IsMultiplayer())
				{
					photonView.RPC("ShakeSoundStartRPC", RpcTarget.All, viewID);
				}
				else
				{
					ShakeSoundStartRPC(viewID);
				}
			}
		}
		if (!warnTellOffStareAfterEntered && num5 >= num2)
		{
			warnTellOffStareAfterEntered = true;
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ShakeSoundEndRPC", RpcTarget.All);
			}
			else
			{
				ShakeSoundEndRPC();
			}
			VoiceBoxActiveAngry = true;
			ShowNewEmoji(angryEmoji);
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SmallSensorBreakerRPC", RpcTarget.All);
				photonView.RPC("BigSensorBreakerRPC", RpcTarget.All);
			}
			else
			{
				SmallSensorBreakerRPC();
				BigSensorBreakerRPC();
			}
		}
		if (!warnTellOffLectureEntered && num5 >= num3)
		{
			warnTellOffLectureEntered = true;
			VoiceBoxActiveAngry = true;
			ShowNewEmoji(veryAngryEmoji);
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SmallSensorBreakerRPC", RpcTarget.All);
				photonView.RPC("BigSensorBreakerRPC", RpcTarget.All);
				photonView.RPC("WarnTellOffOnEmojiScreenRPC", RpcTarget.All, true);
			}
			else
			{
				SmallSensorBreakerRPC();
				BigSensorBreakerRPC();
				WarnTellOffOnEmojiScreenRPC(_on: true);
			}
		}
		if (warnTellOffBonkActive && !warnTellOffBonkEntered && num5 >= num4)
		{
			warnTellOffBonkEntered = true;
			VoiceBoxActiveAngry = true;
			ShowNewEmoji(veryAngryEmoji);
		}
		warnTellOffSensorTimer -= Time.deltaTime;
		if (warnTellOffSensorTimer <= 0f)
		{
			warnTellOffSensorTimer = 0.3f;
			bool flag = UnityEngine.Random.Range(0, 2) == 0;
			if (SemiFunc.IsMultiplayer())
			{
				if (flag)
				{
					photonView.RPC("BigSensorBreakerRPC", RpcTarget.All);
				}
				else
				{
					photonView.RPC("SmallSensorBreakerRPC", RpcTarget.All);
				}
			}
			else if (flag)
			{
				BigSensorBreakerRPC();
			}
			else
			{
				SmallSensorBreakerRPC();
			}
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			Vector3 pos = (PlayerTargetValid() ? PlayerTargetCenterPos() : (playerPoint ? playerPoint.position : gunTipBigTransform.position));
			PlayReleaseSoundOnce(pos);
			UpdateState(State.Observe);
		}
	}

	private void StateFlash()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 10f;
			flashDelay = flashDelayLength;
			NearestPlayerAsTarget();
		}
		if (SemiFunc.PerSecond(1f, this))
		{
			NearestPlayerAsTarget();
		}
		if ((bool)playerTarget && Vector3.Distance(base.transform.position, playerTarget.transform.position) < 6f)
		{
			flashDelay -= Time.deltaTime;
			if (flashDelay <= 0f && !flashActive)
			{
				if (SemiFunc.IsMultiplayer())
				{
					photonView.RPC("FlashRPC", RpcTarget.All);
				}
				else
				{
					FlashRPC();
				}
				flashDelay = flashDelayLength;
				stateTimer = flashLength + 1f;
			}
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			UpdateState(State.Observe);
		}
	}

	private void StateShock()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0.5f;
			VoiceBoxActiveAngry = true;
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("InstantiateShockWaveRPC", RpcTarget.All);
			}
			else
			{
				InstantiateShockWaveRPC();
			}
			UpdateState(State.Flash);
		}
	}

	private void StateHurt()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0.5f;
			VoiceBoxActiveAngry = true;
			ShowNewEmoji(angryEmoji);
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			UpdateState(State.Observe);
		}
	}

	private void StateAim()
	{
		if (stateImpulse)
		{
			if (!ruckusTarget)
			{
				NearestPlayerAsTarget();
			}
			ruckusTarget = false;
			stateImpulse = false;
			stateTimer = 1f;
			ShowNewEmoji(noticeEmoji);
		}
		if (!PlayerTargetValid())
		{
			UpdateState(State.Observe);
			return;
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			UpdateState(State.Shoot);
		}
	}

	private void StateWaitForRuckusPlayer()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = ruckusWaitDuration;
			VoiceBoxActiveSee = true;
			ShowNewEmoji(noticeEmoji);
		}
		if (!PlayerTargetValid())
		{
			ResolveRuckusPunishmentFailed(playerTarget);
			UpdateState(State.Observe);
			return;
		}
		if (Vector3.Distance(base.transform.position, playerTarget.transform.position) <= ruckusWaitDistance)
		{
			UpdateState(State.SeeRuckusPlayer);
			return;
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			ResolveRuckusPunishmentFailed(playerTarget);
			UpdateState(State.Observe);
		}
	}

	private void StateSeeRuckusPlayer()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 3f;
			VoiceBoxActiveSee = true;
			ShowNewEmoji(noticeEmoji);
		}
		if (!PlayerTargetValid())
		{
			ResolveRuckusPunishmentFailed(playerTarget);
			UpdateState(State.Observe);
			return;
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			ResolveRuckusPunishmentFailed(playerTarget);
			UpdateState(State.Observe);
		}
	}

	private void SeeRuckusScanLogic()
	{
		if ((currentState != State.SeeRuckusPlayer && currentState != State.SeeWarnPlayer) || !PlayerTargetValid() || !playerTarget.PlayerVisionTarget || !playerTarget.PlayerVisionTarget.VisionTransform)
		{
			return;
		}
		seeRayTimer -= Time.deltaTime;
		if (seeRayTimer > 0f)
		{
			return;
		}
		seeRayTimer = 0.1f;
		Vector3 position = playerTarget.PlayerVisionTarget.VisionTransform.position;
		Vector3 position2 = gunTipBigTransform.position;
		if (seeRayIndex > 0)
		{
			Vector3 normalized = (position - gunTipBigTransform.position).normalized;
			Vector3 normalized2 = Vector3.Cross(normalized, Vector3.up).normalized;
			if (normalized2.sqrMagnitude < 0.001f)
			{
				normalized2 = Vector3.Cross(normalized, Vector3.right).normalized;
			}
			Vector3 normalized3 = Vector3.Cross(normalized2, normalized).normalized;
			float f = UnityEngine.Random.Range(0f, MathF.PI * 2f);
			float num = UnityEngine.Random.Range(0f, 2f);
			position2 += (normalized2 * Mathf.Cos(f) + normalized3 * Mathf.Sin(f)) * num;
		}
		seeRayIndex++;
		Vector3 vector = position - position2;
		float magnitude = vector.magnitude;
		bool num2 = !Physics.Raycast(position2, vector.normalized, out var hitInfo, magnitude, LayerMask.GetMask("Default"), QueryTriggerInteraction.Ignore);
		Vector3 position3 = (scanLightAimTarget = (num2 ? position : hitInfo.point));
		scanSound.Play(position3);
		if ((bool)lineBetweenTwoPoints)
		{
			lineBetweenTwoPoints.TriggerPointSwitch();
		}
		if (num2 && SemiFunc.IsMasterClientOrSingleplayer())
		{
			UpdateState((currentState == State.SeeWarnPlayer) ? State.WarnGrabPlayer : State.GrabRuckusPlayer);
		}
	}

	private void StateGrabRuckusPlayer()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 12f;
			grabReachTimer = 0f;
			grabReached = false;
			stuckActive = false;
			stuckPhaseDislodge = false;
			stuckPhaseTimer = 0f;
			stuckNotClosingTimer = 0f;
			stuckPrevDistance = float.MaxValue;
			stuckPushDirection = Vector3.zero;
			VoiceBoxActiveGrab = true;
			grabBeamReleaseSoundPlayed = false;
			ShowNewEmoji(angryEmoji);
			if (PlayerTargetValid())
			{
				Vector3 pos = ((playerTarget.isTumbling && (bool)playerTarget.tumble && (bool)playerTarget.tumble.rb) ? playerTarget.tumble.rb.position : playerTarget.transform.position);
				PlayGrabSound(pos);
			}
			else
			{
				PlayGrabSound(gunTipBigTransform.position);
			}
			if (PlayerTargetValid() && (bool)playerTarget.tumble && !playerTarget.isTumbling)
			{
				playerTarget.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
			}
			if (PlayerTargetValid() && (bool)playerPoint)
			{
				Vector3 vector = ((playerTarget.isTumbling && (bool)playerTarget.tumble && (bool)playerTarget.tumble.rb) ? playerTarget.tumble.rb.position : playerTarget.transform.position);
				grabInitialDistance = Mathf.Max(0.01f, Vector3.Distance(vector, playerPoint.position));
			}
			ForceReleasePlayerTargetGrabs();
		}
		if (!PlayerTargetValid())
		{
			PlayReleaseSoundOnce(playerPoint ? playerPoint.position : gunTipBigTransform.position);
			ResolveRuckusPunishmentFailed(playerTarget);
			UpdateState(State.Observe);
			return;
		}
		Vector3 pos2 = ((playerTarget.isTumbling && (bool)playerTarget.tumble && (bool)playerTarget.tumble.rb) ? playerTarget.tumble.rb.position : playerTarget.transform.position);
		if (Vector3.Distance(pos2, playerPoint.position) <= 1f)
		{
			if (!grabReached)
			{
				float num = rotationTargetX.eulerAngles.x;
				if (num > 180f)
				{
					num -= 360f;
				}
				Quaternion aimX = Quaternion.Euler(num + 20f, 0f, 0f);
				FreezeAim(aimX, rotationTargetY);
				if (SemiFunc.IsMultiplayer())
				{
					photonView.RPC("BigSensorBreakerRPC", RpcTarget.All);
				}
				else
				{
					BigSensorBreakerRPC();
				}
			}
			grabReached = true;
			grabReachTimer += Time.deltaTime;
			if (grabReachTimer >= 2f)
			{
				UpdateState(State.JudgeRuckusPlayer);
				return;
			}
		}
		else
		{
			grabReachTimer = 0f;
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			PlayReleaseSoundOnce(pos2);
			ResolveRuckusPunishmentFailed(playerTarget);
			UpdateState(State.Observe);
		}
	}

	private void StateJudgeRuckusPlayer()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 1.5f;
			VoiceBoxActiveJudge = true;
			ShowNewEmoji(angryEmoji);
			float num = frozenAimTargetX.eulerAngles.x;
			if (num > 180f)
			{
				num -= 360f;
			}
			FreezeAim(Quaternion.Euler(num - 20f, 0f, 0f), frozenAimTargetY);
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SmallSensorBreakerRPC", RpcTarget.All);
				photonView.RPC("BigSensorBreakerRPC", RpcTarget.All);
			}
			else
			{
				SmallSensorBreakerRPC();
				BigSensorBreakerRPC();
			}
		}
		if (!PlayerTargetValid())
		{
			PlayReleaseSoundOnce((grabBeamOverrideTarget != Vector3.zero) ? grabBeamOverrideTarget : gunTipBigTransform.position);
			ResolveRuckusPunishmentFailed(playerTarget);
			UpdateState(State.Observe);
			return;
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			UpdateState(State.Shoot);
		}
	}

	private void StateShoot()
	{
		if (stateImpulse)
		{
			ShowNewEmoji(shootEmoji);
			Vector3 vector = aimVertical.position + aimVertical.forward * 50f;
			float radius = 1f;
			bool flag = false;
			RaycastHit[] array = Physics.SphereCastAll(aimVertical.position, radius, aimVertical.forward, 50f, LayerMask.GetMask("Player") + LayerMask.GetMask("PhysGrabObject"));
			for (int i = 0; i < array.Length; i++)
			{
				RaycastHit raycastHit = array[i];
				PlayerAvatar playerAvatar = null;
				bool flag2 = false;
				if (raycastHit.transform.gameObject.layer == LayerMask.NameToLayer("Player"))
				{
					flag2 = true;
					PlayerController componentInParent = raycastHit.transform.GetComponentInParent<PlayerController>();
					playerAvatar = ((!componentInParent) ? raycastHit.transform.GetComponentInParent<PlayerAvatar>() : componentInParent.playerAvatarScript);
				}
				else
				{
					PlayerTumble componentInParent2 = raycastHit.transform.GetComponentInParent<PlayerTumble>();
					if ((bool)componentInParent2)
					{
						playerAvatar = componentInParent2.playerAvatar;
						flag2 = true;
					}
				}
				if (!flag2)
				{
					continue;
				}
				bool flag3 = true;
				if (raycastHit.point != Vector3.zero)
				{
					Vector3 direction = raycastHit.point - aimVertical.position;
					RaycastHit[] array2 = Physics.RaycastAll(aimVertical.position, direction, direction.magnitude, SemiFunc.LayerMaskGetVisionObstruct(), QueryTriggerInteraction.Ignore);
					for (int j = 0; j < array2.Length; j++)
					{
						RaycastHit raycastHit2 = array2[j];
						if (raycastHit2.transform.gameObject.layer != LayerMask.NameToLayer("Player") && (raycastHit2.transform.gameObject.layer != LayerMask.NameToLayer("PhysGrabObject") || !raycastHit2.transform.GetComponentInParent<PlayerTumble>()))
						{
							flag3 = false;
							break;
						}
					}
				}
				if (flag3)
				{
					if (raycastHit.point != Vector3.zero)
					{
						vector = raycastHit.point;
						flag = true;
					}
					else if ((bool)playerAvatar)
					{
						vector = playerAvatar.PlayerVisionTarget.VisionTransform.position;
						flag = true;
					}
					break;
				}
			}
			if (!flag && Physics.Raycast(aimVertical.position, aimVertical.forward, out var hitInfo, 50f, (int)SemiFunc.LayerMaskGetVisionObstruct() + LayerMask.GetMask("Enemy")))
			{
				vector = hitInfo.point;
			}
			vector -= aimVertical.forward * 0.1f;
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ShootRPC", RpcTarget.All, vector);
			}
			else
			{
				ShootRPC(vector);
			}
			ForceReleasePlayerTargetGrabs();
			ResolveRuckusPunishment(playerTarget);
			stateImpulse = false;
			stateTimer = 2f;
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			UpdateState(State.Observe);
		}
	}

	private void ForceReleasePlayerTargetGrabs()
	{
		if (!playerTarget)
		{
			return;
		}
		if ((bool)playerTarget.physGrabber)
		{
			PhysGrabObject grabbedPhysGrabObject = playerTarget.physGrabber.grabbedPhysGrabObject;
			if ((bool)grabbedPhysGrabObject)
			{
				if (SemiFunc.IsMultiplayer())
				{
					playerTarget.physGrabber.OverrideGrabRelease(grabbedPhysGrabObject.photonView.ViewID);
				}
				else
				{
					playerTarget.physGrabber.ReleaseObject(grabbedPhysGrabObject.photonView.ViewID, 0.5f);
				}
			}
		}
		if ((bool)playerTarget.tumble && (bool)playerTarget.tumble.physGrabObject)
		{
			PhysGrabObject physGrabObject = playerTarget.tumble.physGrabObject;
			foreach (PhysGrabber item in physGrabObject.playerGrabbing.ToList())
			{
				if ((bool)item)
				{
					if (SemiFunc.IsMultiplayer())
					{
						item.OverrideGrabRelease(physGrabObject.photonView.ViewID);
					}
					else
					{
						item.ReleaseObject(physGrabObject.photonView.ViewID, 0.5f);
					}
				}
			}
		}
		SemiFunc.PlayerDronesDeactivate(playerTarget);
	}

	private bool ItemMeleeAttackState(State _state)
	{
		if (_state != State.NegativeMeleeGrab && _state != State.NegativeMeleeWindup)
		{
			return _state == State.NegativeMeleeSwing;
		}
		return true;
	}

	private bool ItemNegativeState(State _state)
	{
		if (_state != State.ReactNegative && _state != State.NegativeGrab && _state != State.NegativeMeleeGrab && _state != State.NegativeMeleeWindup && _state != State.NegativeMeleeSwing)
		{
			return _state == State.NegativeShakeToss;
		}
		return true;
	}

	private bool InItemReactionFlow()
	{
		return ItemReactionState(currentState);
	}

	private bool ItemReactionState(State _state)
	{
		if (_state != State.NoticeItem && _state != State.DenyItem && _state != State.ScanObject && _state != State.Verdict && _state != State.ReactPositive && _state != State.ReactNegative && _state != State.NegativeGrab && _state != State.NegativeMeleeGrab && _state != State.NegativeMeleeWindup && _state != State.NegativeMeleeSwing && _state != State.NegativeShakeToss && _state != State.PositiveGrab)
		{
			return _state == State.PositivePlay;
		}
		return true;
	}

	private bool ItemControlState(State _state)
	{
		if (_state != State.ScanObject && _state != State.Verdict && _state != State.ReactPositive && _state != State.ReactNegative && _state != State.NegativeGrab && _state != State.NegativeMeleeGrab && _state != State.NegativeMeleeWindup && _state != State.NegativeMeleeSwing && _state != State.NegativeShakeToss && _state != State.PositiveGrab)
		{
			return _state == State.PositivePlay;
		}
		return true;
	}

	private bool ItemScanPoseState(State _state)
	{
		if (_state != State.NoticeItem && _state != State.DenyItem && _state != State.ScanObject)
		{
			return _state == State.Verdict;
		}
		return true;
	}

	private bool ItemAimPoseState(State _state)
	{
		if (ItemControlState(_state) && !ItemScanPoseState(_state))
		{
			return _state != State.ReactPositive;
		}
		return false;
	}

	private bool ItemTargetValid()
	{
		if (!itemReactObject)
		{
			return false;
		}
		if (itemReactObject.dead)
		{
			return false;
		}
		if (!itemReactObject.gameObject.activeInHierarchy)
		{
			return false;
		}
		if (!itemReactObject.rb)
		{
			return false;
		}
		return true;
	}

	private Vector3 ItemPresentationOriginGet()
	{
		if (!detectionSphere)
		{
			return base.transform.position;
		}
		return detectionSphere.position;
	}

	private Vector3 ItemScanPointGet(PhysGrabObject _physGrab)
	{
		Vector3 vector = ItemPresentationOriginGet();
		Vector3 vector2 = _physGrab.centerPoint;
		float num = (vector2 - vector).sqrMagnitude;
		itemPresentationColliders.Clear();
		_physGrab.GetComponentsInChildren(includeInactive: false, itemPresentationColliders);
		foreach (Collider itemPresentationCollider in itemPresentationColliders)
		{
			if ((bool)itemPresentationCollider && itemPresentationCollider.enabled && itemPresentationCollider.gameObject.activeInHierarchy && !itemPresentationCollider.isTrigger && !(itemPresentationCollider.GetComponentInParent<PhysGrabObject>() != _physGrab))
			{
				Vector3 vector3 = itemPresentationCollider.ClosestPoint(vector);
				float sqrMagnitude = (vector3 - vector).sqrMagnitude;
				if (!(sqrMagnitude >= num))
				{
					num = sqrMagnitude;
					vector2 = vector3;
				}
			}
		}
		return vector2;
	}

	private float ItemScanDistanceGet(PhysGrabObject _physGrab)
	{
		return Vector3.Distance(ItemPresentationOriginGet(), ItemScanPointGet(_physGrab));
	}

	private bool ItemReactPlayerValid()
	{
		if (!itemReactPlayer)
		{
			return false;
		}
		if (itemReactPlayer.isDisabled)
		{
			return false;
		}
		if (itemReactPlayer.deadSet)
		{
			return false;
		}
		if (itemReactPlayer.spectating)
		{
			return false;
		}
		if (!itemReactPlayer.gameObject.activeInHierarchy)
		{
			return false;
		}
		return true;
	}

	private Vector3 ItemReactPlayerPositionGet()
	{
		if (itemReactPlayer.isTumbling && (bool)itemReactPlayer.tumble && (bool)itemReactPlayer.tumble.rb)
		{
			return itemReactPlayer.tumble.rb.worldCenterOfMass;
		}
		if ((bool)itemReactPlayer.playerAvatarCollision && (bool)itemReactPlayer.playerAvatarCollision.Collider)
		{
			CapsuleCollider collider = itemReactPlayer.playerAvatarCollision.Collider;
			return collider.transform.TransformPoint(collider.center);
		}
		if ((bool)itemReactPlayer.PlayerVisionTarget && (bool)itemReactPlayer.PlayerVisionTarget.VisionTransform)
		{
			return itemReactPlayer.PlayerVisionTarget.VisionTransform.position;
		}
		return itemReactPlayer.transform.position;
	}

	private Vector3 ItemReactPlayerVelocityGet()
	{
		if (itemReactPlayer.isTumbling && (bool)itemReactPlayer.tumble && (bool)itemReactPlayer.tumble.rb)
		{
			return itemReactPlayer.tumble.rb.linearVelocity;
		}
		return itemReactPlayer.rbVelocityRaw;
	}

	private Vector3 ItemMeleeColliderCenterGet(Collider _collider)
	{
		if (_collider is BoxCollider boxCollider)
		{
			return boxCollider.transform.TransformPoint(boxCollider.center);
		}
		if (_collider is SphereCollider sphereCollider)
		{
			return sphereCollider.transform.TransformPoint(sphereCollider.center);
		}
		if (_collider is CapsuleCollider capsuleCollider)
		{
			return capsuleCollider.transform.TransformPoint(capsuleCollider.center);
		}
		if (_collider is MeshCollider meshCollider && (bool)meshCollider.sharedMesh)
		{
			return meshCollider.transform.TransformPoint(meshCollider.sharedMesh.bounds.center);
		}
		return _collider.transform.position;
	}

	private bool ItemMeleeReferencesSet()
	{
		if (!ItemTargetValid())
		{
			return false;
		}
		ItemMelee component = itemReactObject.GetComponent<ItemMelee>();
		if (!component || !component.ForceSwingCanUse())
		{
			return false;
		}
		if (itemReactMelee == component && itemReactMeleeRigidbody == itemReactObject.rb && (bool)itemMeleeGripPoint && (bool)itemMeleeSwingPoint && (bool)itemMeleeHitCollider && itemMeleeHitLocalDirection.sqrMagnitude > 0.0001f)
		{
			return true;
		}
		Transform transform = component.ForceGrabPointGet();
		Transform transform2 = component.SwingPointGet();
		Collider collider = component.HurtColliderGet();
		if (!transform || !transform2 || !collider)
		{
			return false;
		}
		Vector3 vector = itemReactObject.transform.InverseTransformPoint(transform.position);
		Vector3 vector2 = itemReactObject.transform.InverseTransformPoint(ItemMeleeColliderCenterGet(collider)) - vector;
		if (vector2.sqrMagnitude <= 0.0001f)
		{
			vector2 = itemReactObject.transform.InverseTransformPoint(transform2.position) - vector;
		}
		if (vector2.sqrMagnitude <= 0.0001f)
		{
			return false;
		}
		itemReactMelee = component;
		itemReactMeleeRigidbody = itemReactObject.rb;
		itemMeleeGripPoint = transform;
		itemMeleeSwingPoint = transform2;
		itemMeleeHitCollider = collider;
		itemMeleeHitLocalDirection = vector2;
		itemMeleeSwingDirection = ((itemScanSeed % 2 == 0) ? (-1f) : 1f);
		return true;
	}

	private bool ItemMeleeAttackTrySetup()
	{
		if (!ItemReactPlayerValid())
		{
			return false;
		}
		if (!ItemMeleeReferencesSet())
		{
			return false;
		}
		if (UnityEngine.Random.value >= Mathf.Clamp01(itemMeleeAttackChance))
		{
			ItemMeleeReferencesClear();
			return false;
		}
		ItemMeleePhysicsOverrideApply();
		return true;
	}

	private bool ItemMeleeAttackValid()
	{
		if (!playerPoint)
		{
			return false;
		}
		if (!ItemReactPlayerValid())
		{
			return false;
		}
		return ItemMeleeReferencesSet();
	}

	private void ItemMeleePhysicsOverrideApply()
	{
		if (!itemMeleePhysicsOverrideApplied && (bool)itemReactMeleeRigidbody)
		{
			itemMeleeMaxAngularVelocityOriginal = itemReactMeleeRigidbody.maxAngularVelocity;
			itemReactMeleeRigidbody.maxAngularVelocity = Mathf.Max(itemMeleeMaxAngularVelocityOriginal, itemMeleeMaxAngularVelocity);
			itemMeleePhysicsOverrideApplied = true;
		}
	}

	private void ItemMeleePhysicsOverrideRestore()
	{
		if (itemMeleePhysicsOverrideApplied)
		{
			if ((bool)itemReactMeleeRigidbody)
			{
				itemReactMeleeRigidbody.maxAngularVelocity = itemMeleeMaxAngularVelocityOriginal;
			}
			itemMeleePhysicsOverrideApplied = false;
		}
	}

	private void ItemMeleeReferencesClear()
	{
		ItemMeleePhysicsOverrideRestore();
		itemReactMelee = null;
		itemReactMeleeRigidbody = null;
		itemMeleeGripPoint = null;
		itemMeleeSwingPoint = null;
		itemMeleeHitCollider = null;
		itemMeleeHitLocalDirection = Vector3.zero;
		itemMeleeSwingDuration = 0f;
		itemMeleeSwingContactFraction = 0f;
		itemMeleeSwingDirection = 0f;
		itemMeleeSwingImpulse = false;
	}

	private void ItemMeleeAttackClear()
	{
		if ((bool)itemReactMelee && SemiFunc.IsMasterClientOrSingleplayer())
		{
			itemReactMelee.OverrideSwingDisable(0.5f);
		}
		ItemMeleeReferencesClear();
	}

	private void ItemMeleeAttackFallback()
	{
		if (ItemTargetValid())
		{
			Vector3 centerPoint = itemReactObject.centerPoint;
			PlayReleaseSoundOnce(centerPoint);
		}
		else
		{
			PlayReleaseSoundOnce(playerPoint ? playerPoint.position : gunTipBigTransform.position);
		}
		EndItemReaction();
		UpdateState(State.Observe);
	}

	private bool ItemDiscountTargetValid(PhysGrabObject _physGrab)
	{
		if (!_physGrab)
		{
			return false;
		}
		ItemAttributes component = _physGrab.GetComponent<ItemAttributes>();
		if ((bool)component && component.shopItem)
		{
			return component.value > 0;
		}
		return false;
	}

	private bool ItemPresentationAlignmentValid(PhysGrabObject _physGrab)
	{
		Vector3 vector = (shopkeeperFacePoint ? shopkeeperFacePoint.position : ItemPresentationOriginGet());
		Vector3 obj = (shopkeeperFacePoint ? shopkeeperFacePoint.up : base.transform.forward);
		Vector3 to = _physGrab.centerPoint - vector;
		float num = Mathf.Clamp(itemPresentationConeAngle, 0f, 180f) * 0.5f;
		return Vector3.Angle(obj, to) <= num;
	}

	private bool ItemPresentationTargetValid(PhysGrabObject _physGrab, PlayerAvatar _player)
	{
		if (!_physGrab)
		{
			return false;
		}
		if (_physGrab.dead)
		{
			return false;
		}
		if (!_physGrab.gameObject.activeInHierarchy)
		{
			return false;
		}
		if (!_physGrab.rb)
		{
			return false;
		}
		if (_physGrab.isPlayer || _physGrab.isEnemy)
		{
			return false;
		}
		if (itemDiscountAttempts < 3 && !ItemDiscountTargetValid(_physGrab))
		{
			return false;
		}
		if (!_player)
		{
			return false;
		}
		if (_player.isDisabled)
		{
			return false;
		}
		if (_player.deadSet)
		{
			return false;
		}
		if (_player.spectating)
		{
			return false;
		}
		if (!_player.gameObject.activeInHierarchy)
		{
			return false;
		}
		if (ruckusScores.TryGetValue(_player, out var value) && value.discountDeniedTimer > 0f)
		{
			return false;
		}
		PhysGrabber physGrabber = _player.physGrabber;
		if (!physGrabber)
		{
			return false;
		}
		if (!physGrabber.grabbed)
		{
			return false;
		}
		if (physGrabber.grabbedPhysGrabObject != _physGrab)
		{
			return false;
		}
		if (!_physGrab.playerGrabbing.Contains(physGrabber))
		{
			return false;
		}
		if (itemPresentationReleasedGrabs.TryGetValue(physGrabber, out var value2) && value2 == physGrabber.grabRevision)
		{
			return false;
		}
		if (SemiFunc.IsMultiplayer())
		{
			if (!_physGrab.photonView || _physGrab.photonView.ViewID <= 0)
			{
				return false;
			}
			if (!_player.photonView || _player.photonView.ViewID <= 0)
			{
				return false;
			}
		}
		if (ItemScanDistanceGet(_physGrab) > Mathf.Max(0f, itemPresentationRadius))
		{
			return false;
		}
		return ItemPresentationAlignmentValid(_physGrab);
	}

	private bool ItemPresentationCanStart(PhysGrabObject _physGrab, PlayerAvatar _player)
	{
		if (!ItemPresentationTargetValid(_physGrab, _player))
		{
			return false;
		}
		if (shopkeeperItemScanCooldown > 0f)
		{
			return false;
		}
		if (currentState != State.Observe || stateImpulse)
		{
			return false;
		}
		return true;
	}

	private void ItemNoticeStart(PhysGrabObject _physGrab, PlayerAvatar _player)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && ItemPresentationCanStart(_physGrab, _player))
		{
			itemReactObject = _physGrab;
			itemReactPlayer = _player;
			itemTarget = _physGrab.transform;
			UpdateState((itemDiscountAttempts >= 3) ? State.DenyItem : State.NoticeItem);
		}
	}

	private void ItemScanProximityLogic()
	{
		if (shopkeeperItemScanCooldown > 0f || currentState != State.Observe || stateImpulse)
		{
			return;
		}
		float num = float.MaxValue;
		PhysGrabObject physGrabObject = null;
		PlayerAvatar playerAvatar = null;
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if (!item || !item.physGrabber)
			{
				continue;
			}
			PhysGrabObject grabbedPhysGrabObject = item.physGrabber.grabbedPhysGrabObject;
			if (ItemPresentationCanStart(grabbedPhysGrabObject, item))
			{
				float num2 = ItemScanDistanceGet(grabbedPhysGrabObject);
				if (!(num2 >= num))
				{
					num = num2;
					physGrabObject = grabbedPhysGrabObject;
					playerAvatar = item;
				}
			}
		}
		if ((bool)physGrabObject && (bool)playerAvatar)
		{
			ItemNoticeStart(physGrabObject, playerAvatar);
		}
	}

	private void StateNoticeItem()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = Mathf.Max(2f, itemPresentationDuration);
			itemPresentationGraceTimer = Mathf.Max(0f, itemPresentationGraceDuration);
			ShowNewEmoji(scanEmoji);
		}
		PlayerAvatar playerAvatar = ItemPresentationPlayerGet();
		if ((bool)playerAvatar)
		{
			if (itemReactPlayer != playerAvatar)
			{
				itemReactPlayer = playerAvatar;
				ShopKeeperStateSend();
			}
			itemPresentationGraceTimer = Mathf.Max(0f, itemPresentationGraceDuration);
			stateTimer -= Time.deltaTime;
			if (stateTimer > 0f)
			{
				return;
			}
			PhysGrabObject physGrab = itemReactObject;
			if (TryStartItemDiscount(physGrab, playerAvatar))
			{
				return;
			}
		}
		else
		{
			stateTimer = Mathf.Max(2f, itemPresentationDuration);
			itemPresentationGraceTimer -= Time.deltaTime;
			if (itemPresentationGraceTimer > 0f)
			{
				return;
			}
		}
		ItemNoticeCancel();
	}

	private PlayerAvatar ItemPresentationPlayerGet()
	{
		if (ItemPresentationTargetValid(itemReactObject, itemReactPlayer))
		{
			return itemReactPlayer;
		}
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if (ItemPresentationTargetValid(itemReactObject, item))
			{
				return item;
			}
		}
		return null;
	}

	private void ItemNoticeCancel()
	{
		ItemNoticeClearRefs();
		UpdateState(State.Observe);
	}

	private void ItemNoticeClearRefs()
	{
		itemReactObject = null;
		itemReactPlayer = null;
		itemTarget = null;
		itemPresentationGraceTimer = 0f;
	}

	private bool TryStartItemDiscount(PhysGrabObject _physGrab, PlayerAvatar _player)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return false;
		}
		if (currentState != State.NoticeItem)
		{
			return false;
		}
		if (!ItemPresentationTargetValid(_physGrab, _player))
		{
			return false;
		}
		if (itemDiscountAttempts >= 3)
		{
			UpdateState(State.DenyItem);
			return true;
		}
		itemDiscountAttempts++;
		itemScanAim = new Vector2(aimVertical.localEulerAngles.x, aimHorizontal.localEulerAngles.y);
		itemScanSeed = UnityEngine.Random.Range(1, int.MaxValue);
		itemScanPresentationSeed = int.MinValue;
		itemReactPlayer = _player;
		itemReactObject = _physGrab;
		itemTarget = _physGrab.transform;
		ItemGrabStart();
		UpdateState(State.ScanObject);
		return true;
	}

	private void StateDenyItem()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = Mathf.Max(0.1f, itemReactDuration);
			itemTossApplied = false;
			ShowNewEmoji(disapproveEmoji);
			ItemDiscountDeniedSet();
		}
		else
		{
			stateTimer -= Time.deltaTime;
			if (!(stateTimer > 0f))
			{
				EndItemReaction();
				UpdateState(State.Observe);
			}
		}
	}

	private void ItemDenyPhysics()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && currentState == State.DenyItem && !stateImpulse && !itemTossApplied && itemDiscountAttempts >= 3 && ItemTargetValid())
		{
			itemTossApplied = true;
			Vector3 centerPoint = itemReactObject.centerPoint;
			Vector3 vector = Vector3.ProjectOnPlane(centerPoint - ItemPresentationOriginGet(), Vector3.up);
			if (vector.sqrMagnitude < 0.0001f)
			{
				vector = Vector3.ProjectOnPlane(base.transform.forward, Vector3.up);
			}
			if (vector.sqrMagnitude < 0.0001f)
			{
				vector = Vector3.forward;
			}
			Vector3 vector2 = vector.normalized * Mathf.Max(0f, itemDenyPushSpeed) + Vector3.up * Mathf.Max(0f, itemDenyPushUp);
			ForceReleaseItemGrabs();
			itemReactObject.OverrideGrabDisable(1f);
			itemReactObject.OverrideIndestructible(1f);
			itemReactObject.OverrideBreakEffects(1f);
			ItemMelee component = itemReactObject.GetComponent<ItemMelee>();
			if ((bool)component)
			{
				component.OverrideSwingDisable(1f);
			}
			Rigidbody rb = itemReactObject.rb;
			if (!rb.isKinematic)
			{
				rb.AddForce(vector2 - rb.linearVelocity, ForceMode.VelocityChange);
			}
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ItemDenyZapRPC", RpcTarget.All, centerPoint);
			}
			else
			{
				ItemDenyZapRPC(centerPoint);
			}
		}
	}

	private void ItemDiscountDeniedSet()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && ItemReactPlayerValid())
		{
			if (!ruckusScores.TryGetValue(itemReactPlayer, out var value))
			{
				value = new PlayerRuckusScoreRecord();
				value.player = itemReactPlayer;
				ruckusScores[itemReactPlayer] = value;
			}
			value.discountDeniedItem = itemReactObject;
			value.discountDeniedTimer = Mathf.Max(0.1f, itemPresentationGraceDuration);
		}
	}

	private void ItemDiscountDeniedTick()
	{
		foreach (PlayerRuckusScoreRecord value in ruckusScores.Values)
		{
			if (value.discountDeniedTimer <= 0f)
			{
				continue;
			}
			PlayerAvatar player = value.player;
			PhysGrabObject discountDeniedItem = value.discountDeniedItem;
			PhysGrabber physGrabber = (player ? player.physGrabber : null);
			if ((bool)discountDeniedItem && !discountDeniedItem.dead && discountDeniedItem.gameObject.activeInHierarchy && (bool)physGrabber && physGrabber.grabbed && physGrabber.grabbedPhysGrabObject == discountDeniedItem && ItemScanDistanceGet(discountDeniedItem) <= Mathf.Max(0f, itemPresentationRadius))
			{
				value.discountDeniedTimer = Mathf.Max(0.1f, itemPresentationGraceDuration);
				continue;
			}
			value.discountDeniedTimer = Mathf.Max(0f, value.discountDeniedTimer - Time.deltaTime);
			if (value.discountDeniedTimer <= 0f)
			{
				value.discountDeniedItem = null;
			}
		}
	}

	private void StateScanObject()
	{
		if (!ItemTargetValid() || !ItemDiscountTargetValid(itemReactObject))
		{
			EndItemReaction();
			UpdateState(State.Observe);
			return;
		}
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = UnityEngine.Random.Range(itemScanDurationMin, itemScanDurationMax);
			VoiceBoxActive = true;
			ShowNewEmoji(scanEmoji);
			ItemScanPresentationSetup();
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			UpdateState(State.Verdict);
		}
	}

	private void StateVerdict()
	{
		if (!ItemTargetValid() || !ItemDiscountTargetValid(itemReactObject))
		{
			EndItemReaction();
			UpdateState(State.Observe);
			return;
		}
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = itemVerdictDuration;
			itemVerdictPositive = ItemVerdictPositiveGet();
			ShowNewEmoji(scanEmoji);
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SmallSensorBreakerRPC", RpcTarget.All);
				photonView.RPC("BigSensorBreakerRPC", RpcTarget.All);
			}
			else
			{
				SmallSensorBreakerRPC();
				BigSensorBreakerRPC();
			}
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			UpdateState(itemVerdictPositive ? State.ReactPositive : State.ReactNegative);
		}
	}

	private void StateReactPositive()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			PlayItemLikeVoice();
			ShowNewEmoji(approveEmoji);
			PlayItemReactionSound(_positive: true);
			ItemDiscountApply();
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("BigSensorBreakerRPC", RpcTarget.All);
			}
			else
			{
				BigSensorBreakerRPC();
			}
			UpdateState(State.PositiveGrab);
		}
	}

	private void StateReactNegative()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			ShowNewEmoji(disapproveEmoji);
			PlayItemReactionSound(_positive: false);
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("BigSensorBreakerRPC", RpcTarget.All);
			}
			else
			{
				BigSensorBreakerRPC();
			}
			State state = (ItemMeleeAttackTrySetup() ? State.NegativeMeleeGrab : State.NegativeGrab);
			UpdateState(state);
		}
	}

	private void StateNegativeGrab()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			float minInclusive = Mathf.Min(itemDislikeGrabDurationMin, itemDislikeGrabDurationMax);
			float maxInclusive = Mathf.Max(itemDislikeGrabDurationMin, itemDislikeGrabDurationMax);
			stateTimer = UnityEngine.Random.Range(minInclusive, maxInclusive);
			ShowNewEmoji(disapproveEmoji);
		}
		if (!ItemTargetValid())
		{
			PlayReleaseSoundOnce(playerPoint ? playerPoint.position : gunTipBigTransform.position);
			EndItemReaction();
			UpdateState(State.Observe);
			return;
		}
		if (Vector3.Distance(itemReactObject.centerPoint, playerPoint.position) <= itemHoldDistance)
		{
			UpdateState(State.NegativeShakeToss);
			return;
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			PlayReleaseSoundOnce(itemReactObject.centerPoint);
			EndItemReaction();
			UpdateState(State.Observe);
		}
	}

	private void StateNegativeMeleeGrab()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			float minInclusive = Mathf.Min(itemDislikeGrabDurationMin, itemDislikeGrabDurationMax);
			float maxInclusive = Mathf.Max(itemDislikeGrabDurationMin, itemDislikeGrabDurationMax);
			stateTimer = UnityEngine.Random.Range(minInclusive, maxInclusive);
			ShowNewEmoji(disapproveEmoji);
			ItemMeleePhysicsOverrideApply();
		}
		if (!ItemMeleeAttackValid())
		{
			ItemMeleeAttackFallback();
			return;
		}
		ItemMeleePhysicsOverrideApply();
		if (Vector3.Distance(itemMeleeGripPoint.position, playerPoint.position) <= itemHoldDistance)
		{
			UpdateState(State.NegativeMeleeWindup);
			return;
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			ItemMeleeAttackFallback();
		}
	}

	private void StateNegativeMeleeWindup()
	{
		if (!ItemMeleeAttackValid())
		{
			ItemMeleeAttackFallback();
			return;
		}
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = Mathf.Lerp(itemMeleeWindupDurationLight, itemMeleeWindupDurationHeavy, ItemWeightLerp());
			ShowNewEmoji(disapproveEmoji);
			ItemMeleePhysicsOverrideApply();
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			UpdateState(State.NegativeMeleeSwing);
		}
	}

	private void StateNegativeMeleeSwing()
	{
		if (!ItemMeleeAttackValid())
		{
			ItemMeleeAttackFallback();
			return;
		}
		if (stateImpulse)
		{
			stateImpulse = false;
			itemMeleeSwingDuration = Mathf.Max(0.05f, Mathf.Lerp(itemMeleeSwingDurationLight, itemMeleeSwingDurationHeavy, ItemWeightLerp()));
			stateTimer = itemMeleeSwingDuration;
			float num = Mathf.Max(0.001f, itemMeleeWindupAngle + itemMeleeFollowThroughAngle);
			itemMeleeSwingContactFraction = itemMeleeWindupAngle / num;
			itemMeleeSwingImpulse = true;
			ItemMeleePhysicsOverrideApply();
			itemReactMelee.ForceSwing(itemMeleeSwingDuration + 0.1f);
			ShowNewEmoji(disapproveEmoji);
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			itemReactMelee.OverrideSwingDisable(0.5f);
			ItemMeleePhysicsOverrideRestore();
			UpdateState(State.NegativeShakeToss);
		}
	}

	private void StateNegativeShakeToss()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 1.5f;
			if ((bool)itemReactMelee)
			{
				itemReactMelee.OverrideSwingDisable(0.5f);
			}
			ItemMeleePhysicsOverrideRestore();
			ShakeSoundItemStart(itemReactObject);
			itemTossApplied = false;
			VoiceBoxActiveAngry = true;
			ShowNewEmoji(disapproveEmoji);
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SmallSensorBreakerRPC", RpcTarget.All);
			}
			else
			{
				SmallSensorBreakerRPC();
			}
		}
		if (!ItemTargetValid())
		{
			EndItemReaction();
			UpdateState(State.Observe);
		}
		else
		{
			stateTimer -= Time.deltaTime;
		}
	}

	private void StatePositiveGrab()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = itemReachInDuration;
			ShowNewEmoji(approveEmoji);
		}
		if (!ItemTargetValid())
		{
			PlayReleaseSoundOnce(playerPoint ? playerPoint.position : gunTipBigTransform.position);
			EndItemReaction();
			UpdateState(State.Observe);
			return;
		}
		if (Vector3.Distance(itemReactObject.centerPoint, playerPoint.position) <= itemHoldDistance)
		{
			UpdateState(State.PositivePlay);
			return;
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			PlayReleaseSoundOnce(itemReactObject.centerPoint);
			EndItemReaction();
			UpdateState(State.Observe);
		}
	}

	private void StatePositivePlay()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = UnityEngine.Random.Range(itemPlayDurationMin, itemPlayDurationMax);
			VoiceBoxActive = true;
			ShowNewEmoji(approveEmoji);
			itemPlaySwingTimer = 0f;
			itemReactSensorTimer = 0f;
			PickNewPlaySwingTarget();
		}
		if (!ItemTargetValid())
		{
			EndItemReaction();
			UpdateState(State.Observe);
			return;
		}
		itemReactSensorTimer -= Time.deltaTime;
		if (itemReactSensorTimer <= 0f)
		{
			itemReactSensorTimer = UnityEngine.Random.Range(0.5f, 1.2f);
			ShowNewEmoji(approveEmoji);
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SmallSensorBreakerRPC", RpcTarget.All);
			}
			else
			{
				SmallSensorBreakerRPC();
			}
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			PlayReleaseSoundOnce(itemReactObject.centerPoint);
			EndItemReaction();
			UpdateState(State.Observe);
		}
	}

	private void PickNewPlaySwingTarget()
	{
		Vector3 vector = (playerPoint ? playerPoint.position : gunTipBigTransform.position);
		Vector3 vector2 = UnityEngine.Random.insideUnitSphere * 0.6f;
		vector2.y = Mathf.Abs(vector2.y) * 0.5f;
		itemPlaySwingTarget = vector + vector2;
	}

	private void PlayItemReactionSound(bool _positive)
	{
		Vector3 vector = (itemReactObject ? itemReactObject.centerPoint : gunTipBigTransform.position);
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("ItemReactionSoundRPC", RpcTarget.All, _positive, vector);
		}
		else
		{
			ItemReactionSoundRPC(_positive, vector);
		}
	}

	[PunRPC]
	private void ItemReactionSoundRPC(bool _positive, Vector3 _pos, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			if (_positive)
			{
				itemApproveSound.Play(_pos);
				ItemReactionLightPlay(_pos, itemLikeLightColor, itemLikeLightDuration, itemLikeLightIntensityMultiplier);
				ItemLikeParticlesPlay(_pos);
			}
			else
			{
				itemDisapproveSound.Play(_pos);
				itemDenySound.Play(_pos);
				ItemReactionLightPlay(_pos, itemDislikeLightColor, itemDislikeLightDuration, itemDislikeLightIntensityMultiplier);
			}
		}
	}

	[PunRPC]
	private void ItemDenyZapRPC(Vector3 _position, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			itemDenyBeamTimer = Mathf.Max(0.05f, itemDenyZapTime);
			itemDenyBeamPosition = _position;
			itemDenyBeamTarget = itemReactObject;
			itemDenySound.Play(shopkeeperFacePoint ? shopkeeperFacePoint.position : base.transform.position);
			if ((bool)itemDenyEffects)
			{
				itemDenyEffects.soundElectricity.Play(_position);
				ItemDenyParticlesPlay(itemDenyEffects.particleLightning, _position);
				ItemDenyParticlesPlay(itemDenyEffects.particleFlash, _position);
			}
			ItemReactionLightPlay(_position, itemDenyBeamColor, itemDenyBeamTimer, itemDislikeLightIntensityMultiplier);
		}
	}

	private void ItemDenyParticlesPlay(ParticleSystem _prefab, Vector3 _position)
	{
		if ((bool)_prefab)
		{
			ParticleSystem particleSystem = UnityEngine.Object.Instantiate(_prefab, _position, Quaternion.identity);
			particleSystem.gameObject.SetActive(value: true);
			particleSystem.Play(withChildren: true);
			ParticleSystem.MainModule main = particleSystem.main;
			UnityEngine.Object.Destroy(particleSystem.gameObject, Mathf.Max(1f, main.duration + main.startLifetime.constantMax));
		}
	}

	private void PlayItemLikeVoice()
	{
		if (voiceBoxSoundClips != null && voiceBoxSoundClips.Count != 0)
		{
			int num = UnityEngine.Random.Range(0, voiceBoxSoundClips.Count);
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ItemLikeVoiceRPC", RpcTarget.All, num, itemLikeVoicePitch);
			}
			else
			{
				ItemLikeVoiceRPC(num, itemLikeVoicePitch);
			}
		}
	}

	[PunRPC]
	private void ItemLikeVoiceRPC(int _index, float _pitch, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && voiceBoxSoundClips != null && _index >= 0 && _index < voiceBoxSoundClips.Count)
		{
			AudioClip[] sounds = new AudioClip[1] { voiceBoxSoundClips[_index] };
			voiceBoxSound.Sounds = sounds;
			float pitch = voiceBoxSound.Pitch;
			float pitchRandom = voiceBoxSound.PitchRandom;
			voiceBoxSound.Pitch = _pitch;
			voiceBoxSound.PitchRandom = 0f;
			voiceBoxSound.Play(VoiceBox.position);
			voiceBoxSound.Pitch = pitch;
			voiceBoxSound.PitchRandom = pitchRandom;
			VoiceBoxSoundTime = Time.time;
		}
	}

	private void ItemReactionLightPlay(Vector3 _position, Color _color, float _duration, float _intensityMultiplier)
	{
		itemReactionLightTarget = _position;
		itemReactionLightColor = _color;
		itemReactionLightDuration = Mathf.Max(0f, _duration);
		itemReactionLightIntensityMultiplier = Mathf.Max(0f, _intensityMultiplier);
		itemReactionLightTimer = itemReactionLightDuration;
		if ((bool)itemReactionFlashLight)
		{
			itemReactionFlashLight.enabled = true;
			itemReactionFlashLight.intensity = scanLightIntensityOriginal * itemReactionLightIntensityMultiplier;
			itemReactionFlashLight.color = itemReactionLightColor;
		}
		if ((bool)scanLight)
		{
			scanLight.enabled = false;
		}
		scanLightOn = false;
		scanLightInTimer = 0.2f;
		scanLightOutTimer = 0.2f;
	}

	private void ItemLikeParticlesPlay(Vector3 _position)
	{
		if (itemLikeParticlesPrefab != null && !(itemLikeParticlesPrefab.Prefab == null))
		{
			GameObject obj = UnityEngine.Object.Instantiate(itemLikeParticlesPrefab.Prefab, _position, Quaternion.identity);
			EnemySpinnyParticle component = obj.GetComponent<EnemySpinnyParticle>();
			if ((bool)component)
			{
				component.playOnStart = true;
			}
			UnityEngine.Object.Destroy(obj, Mathf.Max(0.1f, itemLikeParticlesLifetime));
		}
	}

	private void ForceReleaseItemGrabs()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !itemReactObject)
		{
			return;
		}
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if (!item)
			{
				continue;
			}
			PhysGrabber physGrabber = item.physGrabber;
			if ((bool)physGrabber && physGrabber.grabbed && !(physGrabber.grabbedPhysGrabObject != itemReactObject))
			{
				itemPresentationReleasedGrabs[physGrabber] = physGrabber.grabRevision;
				if (SemiFunc.IsMultiplayer())
				{
					physGrabber.OverrideGrabRelease(itemReactObject.photonView.ViewID);
				}
				else
				{
					physGrabber.ReleaseObject(itemReactObject.photonView.ViewID, 0.5f);
				}
			}
		}
	}

	private void ItemGrabStart()
	{
		if (ItemTargetValid())
		{
			grabBeamReleaseSoundPlayed = false;
			itemReactObject.OverrideGrabDisable(0.25f);
			PlayGrabSound(itemReactObject.centerPoint);
			ForceReleaseItemGrabs();
			if ((bool)playerPoint)
			{
				grabInitialDistance = Mathf.Max(0.01f, Vector3.Distance(itemReactObject.centerPoint, playerPoint.position));
			}
		}
	}

	private void EndItemReaction()
	{
		ForceClearGrabBeamOverride(_playRelease: true);
		ItemReactionClearRefs();
	}

	private void EndItemReactionSilent()
	{
		ForceClearGrabBeamOverride(_playRelease: false);
		ItemReactionClearRefs();
	}

	private void ItemReactionClearRefs()
	{
		if (ItemControlState(currentState))
		{
			ForceReleaseItemGrabs();
		}
		ItemRejectionFinish();
		ItemMeleeAttackClear();
		itemReactObject = null;
		itemReactPlayer = null;
		itemTarget = null;
		itemScanColliders.Clear();
		itemScanCurrentCollider = null;
		shopkeeperItemScanCooldown = 0.5f;
	}

	private void ItemRejectionFinish()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && ItemTargetValid() && (ItemNegativeState(currentState) || (currentState == State.Verdict && !stateImpulse && !itemVerdictPositive)))
		{
			ItemDislikeAffectApply(itemReactObject);
		}
	}

	private void BuildItemScanColliders()
	{
		itemScanColliders.Clear();
		if (!itemReactObject)
		{
			return;
		}
		Collider[] componentsInChildren = itemReactObject.GetComponentsInChildren<Collider>();
		foreach (Collider collider in componentsInChildren)
		{
			if ((bool)collider && collider.enabled && collider.gameObject.activeInHierarchy && !collider.isTrigger && (collider is BoxCollider || collider is SphereCollider || collider is CapsuleCollider))
			{
				itemScanColliders.Add(collider);
			}
		}
		System.Random random = new System.Random(itemScanSeed);
		for (int num = itemScanColliders.Count - 1; num > 0; num--)
		{
			int num2 = random.Next(0, num + 1);
			List<Collider> list = itemScanColliders;
			int i = num;
			List<Collider> list2 = itemScanColliders;
			int index = num2;
			Collider collider2 = itemScanColliders[num2];
			Collider collider3 = itemScanColliders[num];
			Collider collider4 = (list[i] = collider2);
			collider4 = (list2[index] = collider3);
		}
	}

	private void ItemScanPresentationSyncLogic()
	{
		if (currentState != State.ScanObject)
		{
			itemScanPresentationSeed = int.MinValue;
		}
		else if (ItemTargetValid() && itemScanPresentationSeed != itemScanSeed)
		{
			ItemScanPresentationSetup();
		}
	}

	private void ItemScanPresentationSetup()
	{
		if (ItemTargetValid() && itemScanPresentationSeed != itemScanSeed)
		{
			BuildItemScanColliders();
			itemScanBeamTimer = 0f;
			itemScanCurrentCollider = null;
			itemScanColliderIndex = 0;
			if (itemScanColliders.Count > 0)
			{
				itemScanBeamDuration = Mathf.Clamp(1f / (float)itemScanColliders.Count, itemBeamScanDurationMin, itemBeamScanDurationMax);
			}
			itemScanPresentationSeed = itemScanSeed;
		}
	}

	private void AdvanceItemScanCollider()
	{
		if (itemScanColliders.Count == 0)
		{
			itemScanCurrentCollider = null;
			return;
		}
		for (int i = 0; i < itemScanColliders.Count; i++)
		{
			if (itemScanColliderIndex >= itemScanColliders.Count)
			{
				itemScanColliderIndex = 0;
			}
			Collider collider = itemScanColliders[itemScanColliderIndex];
			itemScanColliderIndex = (itemScanColliderIndex + 1) % itemScanColliders.Count;
			if ((bool)collider)
			{
				itemScanCurrentCollider = collider;
				return;
			}
		}
		itemScanCurrentCollider = null;
	}

	private Vector3 GetItemScanPoint(Collider _col, float _progress)
	{
		Vector3 vector = Vector3.zero;
		Vector3 vector2 = Vector3.zero;
		if (_col is BoxCollider boxCollider)
		{
			vector = boxCollider.center;
			vector2 = boxCollider.size;
		}
		else if (_col is SphereCollider sphereCollider)
		{
			vector = sphereCollider.center;
			vector2 = Vector3.one * (sphereCollider.radius * 2f);
		}
		else if (_col is CapsuleCollider capsuleCollider)
		{
			vector = capsuleCollider.center;
			float num = Mathf.Max(capsuleCollider.height, capsuleCollider.radius * 2f);
			float num2 = capsuleCollider.radius * 2f;
			vector2 = ((capsuleCollider.direction == 0) ? new Vector3(num, num2, num2) : ((capsuleCollider.direction != 1) ? new Vector3(num2, num2, num) : new Vector3(num2, num, num2)));
		}
		Vector3 lossyScale = _col.transform.lossyScale;
		Vector3 vector3 = new Vector3(vector2.x * Mathf.Abs(lossyScale.x), vector2.y * Mathf.Abs(lossyScale.y), vector2.z * Mathf.Abs(lossyScale.z));
		Vector3 vector4;
		float num3;
		if (vector3.x >= vector3.y && vector3.x >= vector3.z)
		{
			vector4 = Vector3.right;
			num3 = vector2.x;
		}
		else if (vector3.y >= vector3.z)
		{
			vector4 = Vector3.up;
			num3 = vector2.y;
		}
		else
		{
			vector4 = Vector3.forward;
			num3 = vector2.z;
		}
		float t = Mathf.PingPong(_progress * 2f, 1f);
		float num4 = Mathf.Lerp((0f - num3) * 0.5f, num3 * 0.5f, t);
		return _col.transform.TransformPoint(vector + vector4 * num4);
	}

	private void ItemReactionBeamOverridePing()
	{
		if (ItemControlState(currentState) && ItemTargetValid())
		{
			itemReactObject.OverrideGrabDisable(0.25f);
			Vector3 target = itemReactObject.centerPoint;
			if (ItemMeleeAttackState(currentState) && ItemMeleeReferencesSet())
			{
				target = itemMeleeGripPoint.position;
			}
			GrabBeamOverride(target);
		}
	}

	private void ItemScanBeamLogic()
	{
		if (currentState != State.ScanObject || !itemScanLineBetweenTwoPoints || !shopkeeperFacePoint || !ItemTargetValid())
		{
			return;
		}
		BeamFromSensor();
		if (itemScanLineColorCurrent != itemBeamColorScanLine)
		{
			itemScanLineColorCurrent = itemBeamColorScanLine;
			itemScanLineBetweenTwoPoints.SetColor(itemBeamColorScanLine);
		}
		float num = 0f;
		if (itemScanColliders.Count > 0)
		{
			itemScanBeamDuration = Mathf.Clamp(1f / (float)itemScanColliders.Count, itemBeamScanDurationMin, itemBeamScanDurationMax);
			float num2 = Mathf.Max(0f, Time.time - currentStateEnterTime);
			int num3 = Mathf.FloorToInt(num2 / itemScanBeamDuration);
			int num4 = num3 % itemScanColliders.Count;
			Collider collider = itemScanCurrentCollider;
			itemScanCurrentCollider = itemScanColliders[num4];
			itemScanColliderIndex = (num4 + 1) % itemScanColliders.Count;
			itemScanBeamTimer = num2 - (float)num3 * itemScanBeamDuration;
			num = Mathf.Clamp01(itemScanBeamTimer / itemScanBeamDuration);
			if (itemScanCurrentCollider != collider && (bool)itemScanCurrentCollider)
			{
				PlayItemScanSound(itemScanCurrentCollider.transform.position);
			}
		}
		else
		{
			itemScanCurrentCollider = null;
			itemScanBeamTimer = 0f;
		}
		Vector3 point;
		if ((bool)itemScanCurrentCollider)
		{
			point = GetItemScanPoint(itemScanCurrentCollider, num);
			if (num >= 1f - itemBeamIntroOutroFraction)
			{
				return;
			}
		}
		else
		{
			point = itemReactObject.centerPoint;
		}
		itemScanLineBetweenTwoPoints.DrawLineAnimated(shopkeeperFacePoint.position, point);
	}

	private void PlayItemScanSound(Vector3 _position)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ItemScanSoundRPC", RpcTarget.All, _position);
			}
			else
			{
				ItemScanSoundRPC(_position);
			}
		}
	}

	[PunRPC]
	private void ItemScanSoundRPC(Vector3 _position, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			itemScanSound.Play(_position);
		}
	}

	private void LookAtItemReactTarget()
	{
		if (!ItemTargetValid())
		{
			return;
		}
		if (currentState == State.ScanObject || currentState == State.Verdict)
		{
			rotationTargetX = Quaternion.Euler(itemScanAim.x, 0f, 0f);
			rotationTargetY = Quaternion.Euler(0f, itemScanAim.y, 0f);
			return;
		}
		Vector3 vector = ((ItemControlState(currentState) && (bool)playerPoint) ? playerPoint.position : itemReactObject.centerPoint);
		if (ItemMeleeAttackState(currentState) && ItemReactPlayerValid())
		{
			vector = ItemReactPlayerPositionGet();
		}
		Vector3 forward = vector - aimHorizontal.position;
		forward.y = 0f;
		if (forward.sqrMagnitude > 0.25f)
		{
			Quaternion quaternion = Quaternion.LookRotation(forward);
			rotationTargetY = Quaternion.Inverse(aimHorizontal.parent.rotation) * quaternion;
		}
		Vector3 forward2 = aimVertical.parent.InverseTransformDirection(vector - aimVertical.position);
		if (forward2.sqrMagnitude > 0.0001f)
		{
			float num = Quaternion.LookRotation(forward2).eulerAngles.x;
			if (num > 180f)
			{
				num -= 360f;
			}
			num = Mathf.Clamp(num, 0f - itemLookPitchMax, itemLookPitchMax);
			rotationTargetX = Quaternion.Euler(num, 0f, 0f);
		}
	}

	private void DragItemLogic()
	{
		if (!ItemControlState(currentState) || !ItemTargetValid() || !SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		Rigidbody rb = itemReactObject.rb;
		itemReactObject.OverrideGrabDisable(0.25f);
		itemReactObject.OverrideIndestructible(0.25f);
		itemReactObject.OverrideZeroGravity();
		if (ItemMeleeAttackState(currentState))
		{
			if (!ItemMeleeAttackValid())
			{
				return;
			}
			ItemMeleePhysicsOverrideApply();
			if (currentState != State.NegativeMeleeSwing)
			{
				itemReactMelee.OverrideSwingDisable(0.25f);
			}
			if (!stateImpulse)
			{
				if (currentState == State.NegativeMeleeGrab)
				{
					ItemMeleeGrabLogic();
				}
				else if (currentState == State.NegativeMeleeWindup)
				{
					ItemMeleeWindupLogic();
				}
				else if (currentState == State.NegativeMeleeSwing)
				{
					ItemMeleeSwingLogic();
				}
			}
			return;
		}
		if ((bool)itemReactMelee && currentState != State.NegativeMeleeSwing)
		{
			itemReactMelee.OverrideSwingDisable(0.25f);
		}
		if (currentState == State.NegativeShakeToss)
		{
			if (stateImpulse)
			{
				return;
			}
			float num = 1.5f - stateTimer;
			float num2 = 1f;
			if (num < num2)
			{
				float y = Mathf.Sin(num * itemShakeFrequency * MathF.PI * 2f) * itemShakeAmplitude;
				Vector3 targetPosition = playerPoint.position + new Vector3(0f, y, 0f);
				Vector3 velocityChange = SemiFunc.PhysFollowPosition(rb.position, targetPosition, rb.linearVelocity, ItemGrabWeightMaxSpeed(itemShakeMaxSpeed));
				rb.AddForce(ItemGrabWeightImpulse(velocityChange), ForceMode.Impulse);
				Vector3 vector = SemiFunc.PhysFollowDirection(rb.transform, UnityEngine.Random.insideUnitSphere, rb, 12f);
				rb.AddTorque(vector / rb.mass, ForceMode.Force);
			}
			else if (!itemTossApplied)
			{
				itemTossApplied = true;
				Vector3 vector2 = (rb.position - base.transform.position).normalized;
				if (vector2.sqrMagnitude < 0.001f)
				{
					vector2 = base.transform.forward;
				}
				float num3 = Mathf.Lerp(1f, itemTossHeavyMultiplier, ItemWeightLerp());
				Vector3 force = (vector2 * itemTossOutForce + Vector3.up * itemTossOutUp) * num3;
				rb.linearVelocity = Vector3.zero;
				rb.AddForce(force, ForceMode.VelocityChange);
				rb.AddTorque(UnityEngine.Random.insideUnitSphere * itemTossOutForce * num3, ForceMode.VelocityChange);
				Vector3 position = rb.position;
				if (SemiFunc.IsMultiplayer())
				{
					photonView.RPC("ItemTossSoundRPC", RpcTarget.All, position);
				}
				else
				{
					ItemTossSoundRPC(position);
				}
				EndItemReactionSilent();
				UpdateState(State.Observe);
			}
		}
		else if (currentState == State.PositivePlay)
		{
			itemPlaySwingTimer -= Time.deltaTime;
			if (itemPlaySwingTimer <= 0f)
			{
				itemPlaySwingTimer = UnityEngine.Random.Range(0.3f, 0.8f);
				PickNewPlaySwingTarget();
			}
			Vector3 velocityChange2 = SemiFunc.PhysFollowPosition(rb.position, itemPlaySwingTarget, rb.linearVelocity, ItemGrabWeightMaxSpeed(itemPlaySwingMaxSpeed));
			rb.AddForce(ItemGrabWeightImpulse(velocityChange2), ForceMode.Impulse);
			Vector3 vector3 = SemiFunc.PhysFollowDirection(rb.transform, (itemPlaySwingTarget - rb.position).normalized, rb, 10f);
			rb.AddTorque(vector3 / rb.mass, ForceMode.Force);
		}
		else
		{
			Vector3 position2 = playerPoint.position;
			Vector3 velocityChange3 = SemiFunc.PhysFollowPosition(rb.position, position2, rb.linearVelocity, ItemGrabWeightMaxSpeed(itemFollowMaxSpeed));
			rb.AddForce(ItemGrabWeightImpulse(velocityChange3), ForceMode.Impulse);
			Vector3 normalized = (position2 - rb.position).normalized;
			Vector3 vector4 = SemiFunc.PhysFollowDirection(rb.transform, normalized, rb, 10f);
			rb.AddTorque(vector4 / rb.mass, ForceMode.Force);
		}
	}

	private bool ItemMeleeContactGet(float _predictionTime, out Vector3 _gripTarget, out Vector3 _contactDirection)
	{
		_gripTarget = Vector3.zero;
		_contactDirection = Vector3.zero;
		if (!playerPoint || !itemMeleeGripPoint || !itemMeleeSwingPoint)
		{
			return false;
		}
		Vector3 vector = ItemReactPlayerPositionGet();
		vector += ItemReactPlayerVelocityGet() * Mathf.Clamp(_predictionTime, 0f, itemMeleePredictionMax);
		_contactDirection = vector - playerPoint.position;
		if (_contactDirection.sqrMagnitude <= 0.0001f)
		{
			_contactDirection = (shopkeeperFacePoint ? shopkeeperFacePoint.up : base.transform.forward);
		}
		_contactDirection.Normalize();
		float num = itemReactObject.transform.TransformVector(itemMeleeHitLocalDirection).magnitude;
		if (num <= 0.05f)
		{
			num = Vector3.Distance(itemMeleeGripPoint.position, itemMeleeSwingPoint.position);
		}
		if (num <= 0.05f)
		{
			return false;
		}
		_gripTarget = vector - _contactDirection * num;
		return true;
	}

	private void ItemMeleeGrabLogic()
	{
		if (ItemMeleeContactGet(0f, out var _, out var _contactDirection))
		{
			Vector3 hitDirection = Quaternion.AngleAxis((0f - itemMeleeWindupAngle) * itemMeleeSwingDirection, Vector3.up) * _contactDirection;
			ItemMeleePoseFollow(playerPoint.position, hitDirection, itemFollowMaxSpeed);
		}
	}

	private void ItemMeleeWindupLogic()
	{
		float num = Mathf.Lerp(itemMeleeSwingDurationLight, itemMeleeSwingDurationHeavy, ItemWeightLerp());
		float num2 = Mathf.Max(0.001f, itemMeleeWindupAngle + itemMeleeFollowThroughAngle);
		float num3 = itemMeleeWindupAngle / num2;
		float predictionTime = stateTimer + num * num3;
		if (ItemMeleeContactGet(predictionTime, out var _gripTarget, out var _contactDirection))
		{
			Vector3 hitDirection = Quaternion.AngleAxis((0f - itemMeleeWindupAngle) * itemMeleeSwingDirection, Vector3.up) * _contactDirection;
			ItemMeleePoseFollow(_gripTarget, hitDirection, itemMeleeWindupMaxSpeed);
		}
	}

	private void ItemMeleeSwingLogic()
	{
		Rigidbody rb = itemReactObject.rb;
		if (itemMeleeSwingImpulse)
		{
			itemMeleeSwingImpulse = false;
			rb.linearVelocity *= 0.25f;
			rb.angularVelocity *= 0.25f;
		}
		float num = Mathf.Clamp01((itemMeleeSwingDuration - stateTimer) / Mathf.Max(0.01f, itemMeleeSwingDuration));
		float predictionTime = Mathf.Max(0f, itemMeleeSwingContactFraction - num) * itemMeleeSwingDuration;
		if (ItemMeleeContactGet(predictionTime, out var _gripTarget, out var _contactDirection))
		{
			Vector3 hitDirection = Quaternion.AngleAxis(Mathf.Lerp(0f - itemMeleeWindupAngle, itemMeleeFollowThroughAngle, num) * itemMeleeSwingDirection, Vector3.up) * _contactDirection;
			ItemMeleePoseFollow(_gripTarget, hitDirection, itemMeleeSwingMaxSpeed);
		}
	}

	private void ItemMeleePoseFollow(Vector3 _gripTarget, Vector3 _hitDirection, float _maxSpeed)
	{
		Rigidbody rb = itemReactObject.rb;
		Vector3 position = itemMeleeGripPoint.position;
		Vector3 pointVelocity = rb.GetPointVelocity(position);
		Vector3 velocityChange = SemiFunc.PhysFollowPosition(position, _gripTarget, pointVelocity, ItemGrabWeightMaxSpeed(_maxSpeed));
		rb.AddForceAtPosition(ItemGrabWeightImpulse(velocityChange), position, ForceMode.Impulse);
		Vector3 vector = itemReactObject.transform.TransformVector(itemMeleeHitLocalDirection);
		if (!(vector.sqrMagnitude <= 0.0001f) && !(_hitDirection.sqrMagnitude <= 0.0001f))
		{
			Quaternion.FromToRotation(vector.normalized, _hitDirection.normalized).ToAngleAxis(out var angle, out var axis);
			if (angle > 180f)
			{
				angle -= 360f;
			}
			if (!(axis.sqrMagnitude <= 0.0001f) && !float.IsNaN(axis.x) && !float.IsNaN(axis.y) && !float.IsNaN(axis.z))
			{
				Vector3 vector2 = axis.normalized * (angle * (MathF.PI / 180f) / Mathf.Max(0.01f, Time.fixedDeltaTime));
				float t = ItemWeightLerp();
				float maxLength = itemMeleeMaxAngularVelocity * Mathf.Lerp(1f, 0.65f, t);
				Vector3 vector3 = Vector3.ClampMagnitude(vector2, maxLength);
				Vector3 torque = Vector3.ClampMagnitude(maxLength: Mathf.Lerp(itemMeleeAngularAccelerationLight, itemMeleeAngularAccelerationHeavy, t) * Time.fixedDeltaTime, vector: vector3 - rb.angularVelocity);
				rb.AddTorque(torque, ForceMode.VelocityChange);
			}
		}
	}

	private float ItemWeightLerp()
	{
		float value = ((itemReactObject.massOriginal > 0f) ? itemReactObject.massOriginal : itemReactObject.rb.mass);
		return Mathf.InverseLerp(itemGrabLightMass, itemGrabHeavyMass, value);
	}

	private float ItemGrabWeightMaxSpeed(float _baseMaxSpeed)
	{
		return _baseMaxSpeed * Mathf.Lerp(1f, itemGrabHeavySpeedMultiplier, ItemWeightLerp());
	}

	private Vector3 ItemGrabWeightImpulse(Vector3 _velocityChange)
	{
		Rigidbody rb = itemReactObject.rb;
		float num = (ItemNegativeState(currentState) ? itemGrabAngryStrengthMultiplier : 1f);
		if (ItemMeleeAttackState(currentState))
		{
			num *= itemMeleeStrengthMultiplier;
		}
		float num2 = Mathf.Clamp01(itemGrabFollowStrength * num * Time.fixedDeltaTime);
		float num3 = itemGrabMaxAcceleration * num * Mathf.Lerp(1f, itemGrabHeavyForceMultiplier, ItemWeightLerp());
		return Vector3.ClampMagnitude(_velocityChange * num2, num3 * Time.fixedDeltaTime) * rb.mass;
	}

	[PunRPC]
	private void ItemTossSoundRPC(Vector3 _pos, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			itemTossSound.Play(_pos);
		}
	}

	private bool ItemVerdictPositiveGet()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return false;
		}
		if (!ItemTargetValid())
		{
			return false;
		}
		if (!ItemDiscountTargetValid(itemReactObject))
		{
			return false;
		}
		ShopKeeperItemReaction orAdd = ShopKeeperItemReaction.GetOrAdd(itemReactObject.gameObject);
		bool flag = UnityEngine.Random.Range(0, 3) == 0;
		ItemShownSet(itemReactObject, orAdd.TimesShownGet() + 1, !flag);
		return flag;
	}

	private void ItemShownSet(PhysGrabObject _physGrabObject, int _timesShown, bool _disliked)
	{
		ItemShownSetLogic(_physGrabObject, _timesShown, _disliked);
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("ItemShownSetRPC", RpcTarget.Others, _physGrabObject.photonView.ViewID, _timesShown, _disliked);
		}
		ItemReactionSnapshotSend();
	}

	[PunRPC]
	private void ItemShownSetRPC(int _photonViewID, int _timesShown, bool _disliked, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		PhotonView photonView = PhotonView.Find(_photonViewID);
		if ((bool)photonView)
		{
			PhysGrabObject component = photonView.GetComponent<PhysGrabObject>();
			if ((bool)component)
			{
				ItemShownSetLogic(component, _timesShown, _disliked);
			}
		}
	}

	private void ItemShownSetLogic(PhysGrabObject _physGrabObject, int _timesShown, bool _disliked)
	{
		ShopKeeperItemReaction orAdd = ShopKeeperItemReaction.GetOrAdd(_physGrabObject.gameObject);
		orAdd.TimesShownSet(_timesShown);
		if (_disliked)
		{
			orAdd.RejectedSet();
		}
	}

	private void ItemReactionSnapshotSend()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !SemiFunc.IsMultiplayer() || !PhotonNetwork.InRoom)
		{
			return;
		}
		ShopKeeperItemReaction[] array = UnityEngine.Object.FindObjectsByType<ShopKeeperItemReaction>(FindObjectsSortMode.None);
		List<int> list = new List<int>();
		List<int> list2 = new List<int>();
		List<int> list3 = new List<int>();
		List<int> list4 = new List<int>();
		ShopKeeperItemReaction[] array2 = array;
		foreach (ShopKeeperItemReaction shopKeeperItemReaction in array2)
		{
			if ((bool)shopKeeperItemReaction)
			{
				PhysGrabObject component = shopKeeperItemReaction.GetComponent<PhysGrabObject>();
				if ((bool)component && (bool)component.photonView && component.photonView.ViewID > 0)
				{
					ItemAttributes component2 = component.GetComponent<ItemAttributes>();
					list.Add(component.photonView.ViewID);
					list2.Add(shopKeeperItemReaction.TimesShownGet());
					list3.Add((int)shopKeeperItemReaction.StateGet());
					list4.Add(component2 ? component2.value : int.MinValue);
				}
			}
		}
		int num = (ShopManager.instance ? ShopManager.instance.totalCost : 0);
		PhotonNetwork.RemoveBufferedRPCs(photonView.ViewID, "ItemReactionSnapshotRPC");
		photonView.RPC("ItemReactionSnapshotRPC", RpcTarget.AllBuffered, list.ToArray(), list2.ToArray(), list3.ToArray(), list4.ToArray(), num);
	}

	[PunRPC]
	private void ItemReactionSnapshotRPC(int[] _viewIDs, int[] _timesShown, int[] _states, int[] _values, int _shopTotalCost, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info) || SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		itemReactionSnapshotViewIDs = _viewIDs;
		itemReactionSnapshotTimesShown = _timesShown;
		itemReactionSnapshotStates = _states;
		itemReactionSnapshotValues = _values;
		itemReactionSnapshotShopTotalCost = _shopTotalCost;
		itemReactionSnapshotRetryTimer = 0f;
		itemReactionSnapshotRetryTimeoutTimer = 5f;
		itemReactionSnapshotPendingViewIDs.Clear();
		if (_viewIDs != null)
		{
			foreach (int num in _viewIDs)
			{
				if (num > 0)
				{
					itemReactionSnapshotPendingViewIDs.Add(num);
				}
			}
		}
		ItemReactionSnapshotApply();
	}

	private void ItemReactionSnapshotApply()
	{
		if (itemReactionSnapshotViewIDs == null || itemReactionSnapshotTimesShown == null || itemReactionSnapshotStates == null || itemReactionSnapshotValues == null)
		{
			return;
		}
		if ((bool)ShopManager.instance && itemReactionSnapshotShopTotalCost != int.MinValue)
		{
			ShopManager.instance.totalCost = itemReactionSnapshotShopTotalCost;
			itemReactionSnapshotShopTotalCost = int.MinValue;
		}
		int num = Mathf.Min(itemReactionSnapshotViewIDs.Length, Mathf.Min(itemReactionSnapshotTimesShown.Length, Mathf.Min(itemReactionSnapshotStates.Length, itemReactionSnapshotValues.Length)));
		for (int i = 0; i < num; i++)
		{
			int num2 = itemReactionSnapshotViewIDs[i];
			if (!itemReactionSnapshotPendingViewIDs.Contains(num2))
			{
				continue;
			}
			PhotonView photonView = PhotonView.Find(num2);
			if (!photonView)
			{
				continue;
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
			if ((bool)physGrabObject)
			{
				ShopKeeperItemReaction orAdd = ShopKeeperItemReaction.GetOrAdd(physGrabObject.gameObject);
				orAdd.TimesShownSet(itemReactionSnapshotTimesShown[i]);
				if (itemReactionSnapshotStates[i] >= 0 && itemReactionSnapshotStates[i] <= 2)
				{
					orAdd.StateSet((ShopKeeperItemReaction.State)itemReactionSnapshotStates[i]);
				}
				ItemAttributes component = physGrabObject.GetComponent<ItemAttributes>();
				if ((bool)component && itemReactionSnapshotValues[i] != int.MinValue)
				{
					component.value = itemReactionSnapshotValues[i];
				}
				itemReactionSnapshotPendingViewIDs.Remove(num2);
			}
		}
	}

	private void ItemReactionSnapshotTick()
	{
		if (itemReactionSnapshotPendingViewIDs.Count == 0 && itemReactionSnapshotShopTotalCost == int.MinValue)
		{
			return;
		}
		itemReactionSnapshotRetryTimeoutTimer -= Time.deltaTime;
		if (itemReactionSnapshotRetryTimeoutTimer <= 0f)
		{
			itemReactionSnapshotPendingViewIDs.Clear();
			itemReactionSnapshotShopTotalCost = int.MinValue;
			return;
		}
		itemReactionSnapshotRetryTimer -= Time.deltaTime;
		if (!(itemReactionSnapshotRetryTimer > 0f))
		{
			itemReactionSnapshotRetryTimer = 0.5f;
			ItemReactionSnapshotApply();
		}
	}

	private void ItemDiscountApply()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !ItemTargetValid() || !ItemDiscountTargetValid(itemReactObject))
		{
			return;
		}
		ItemAttributes component = itemReactObject.GetComponent<ItemAttributes>();
		if (!component || !component.shopItem)
		{
			return;
		}
		float minInclusive = Mathf.Clamp01(Mathf.Min(itemLikeDiscountRange.x, itemLikeDiscountRange.y));
		float maxInclusive = Mathf.Clamp01(Mathf.Max(itemLikeDiscountRange.x, itemLikeDiscountRange.y));
		float discount = UnityEngine.Random.Range(minInclusive, maxInclusive);
		int minimumValue = Mathf.CeilToInt((float)Mathf.Max(0, itemLikeDiscountMinimumValue) / 1000f);
		int num = component.ValueDiscount(discount, minimumValue);
		if (num > 0)
		{
			Vector3 centerPoint = itemReactObject.centerPoint;
			ItemDiscountLogic(itemReactObject, centerPoint, num);
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ItemDiscountRPC", RpcTarget.Others, itemReactObject.photonView.ViewID, centerPoint, num);
			}
			ItemReactionSnapshotSend();
		}
	}

	[PunRPC]
	private void ItemDiscountRPC(int _photonViewID, Vector3 _position, int _valueLost, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		PhotonView photonView = PhotonView.Find(_photonViewID);
		if ((bool)photonView)
		{
			PhysGrabObject component = photonView.GetComponent<PhysGrabObject>();
			if ((bool)component)
			{
				ItemDiscountLogic(component, _position, _valueLost);
			}
		}
	}

	private void ItemDiscountLogic(PhysGrabObject _physGrabObject, Vector3 _position, int _valueLost)
	{
		ShopKeeperItemReaction.GetOrAdd(_physGrabObject.gameObject).DiscountSet();
		if ((bool)WorldSpaceUIParent.instance)
		{
			WorldSpaceUIParent.instance.ValueLostCreate(_position, _valueLost, WorldSpaceUIValueLost.Style.Discount);
		}
	}

	private void ItemDislikeAffectApply(PhysGrabObject _physGrabObject)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !_physGrabObject)
		{
			return;
		}
		if (SemiFunc.IsMultiplayer())
		{
			if ((bool)PunManager.instance)
			{
				int num = PunManager.instance.SemiAffectNetworkIDGet();
				double num2 = PhotonNetwork.Time + (double)itemDislikeAffectTime;
				string text = itemDislikeAffectPrefab.ResourcePath ?? string.Empty;
				photonView.RPC("ItemDislikeAffectApplyRPC", RpcTarget.All, _physGrabObject.photonView.ViewID, itemDislikeAffectTime, num, num2, text);
			}
		}
		else
		{
			ItemDislikeAffectApplyLogic(_physGrabObject, itemDislikeAffectTime, 0, 0.0, string.Empty);
		}
	}

	[PunRPC]
	private void ItemDislikeAffectApplyRPC(int _photonViewID, float _affectTime, int _affectID, double _endTime, string _resourcePath, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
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
				ItemDislikeAffectApplyLogic(physGrabObject, _affectTime, _affectID, _endTime, _resourcePath);
			}
		}
	}

	private void ItemDislikeAffectApplyLogic(PhysGrabObject _physGrabObject, float _affectTime, int _affectID, double _endTime, string _resourcePath)
	{
		if (itemDislikeAffectPrefab != null && !(itemDislikeAffectPrefab.Prefab == null))
		{
			ShopKeeperItemReaction.GetOrAdd(_physGrabObject.gameObject).RejectedSet();
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				_physGrabObject.impactHappenedTimer = 0f;
			}
			GameObject gameObject = UnityEngine.Object.Instantiate(itemDislikeAffectPrefab.Prefab, _physGrabObject.centerPoint, Quaternion.identity);
			SemiAffect component = gameObject.GetComponent<SemiAffect>();
			if (!component)
			{
				UnityEngine.Object.Destroy(gameObject);
			}
			else if (SemiFunc.IsMultiplayer())
			{
				component.Setup(_physGrabObject.photonView.ViewID, _affectTime, _affectID, _endTime, _resourcePath);
			}
			else
			{
				component.SetupSingleplayer(_physGrabObject.transform, _physGrabObject, _affectTime);
			}
		}
	}

	private int GetRandomEmojiIndex(string[] _type)
	{
		int num = UnityEngine.Random.Range(0, emojiTypes[emojiTypes.IndexOf(_type)].Length);
		int num2 = emojiTypes.IndexOf(_type);
		if (emojiTypes[num2].Length > 1 && prevTypeIndex == num2 && prevEmojiIndex == num)
		{
			num = ((emojiTypes[emojiTypes.IndexOf(_type)].Length - 1 <= num) ? (num - 1) : (num + 1));
		}
		return num;
	}

	private void DisplayEmoji(string _emoji = null)
	{
		string text = ((_emoji == null) ? string.Empty : ("<sprite name=" + _emoji + ">"));
		bool num = text != currentDisplayedEmoji;
		currentDisplayedEmoji = text;
		textMesh.text = text;
		if (num && _emoji != null)
		{
			TriggerEmojiScreenGlitch();
		}
	}

	private void TriggerEmojiScreenGlitch()
	{
		if ((!playerTarget || !playerTarget.isLocal || !SemiFunc.Photosensitivity()) && (bool)emojiScreenGlitch)
		{
			if (emojiScreenGlitchTimer <= 0f)
			{
				soundEmojiGlitch.Play(emojiScreenGlitch.transform.position);
			}
			emojiScreenGlitchTimer = 0.2f;
			emojiScreenGlitch.SetActive(value: true);
			if ((bool)textMesh)
			{
				textMesh.enabled = false;
			}
			MeshRenderer component = emojiScreenGlitch.GetComponent<MeshRenderer>();
			if ((bool)component)
			{
				component.material.SetColor("_EmissionColor", emojiScreenGlitchColor);
			}
		}
	}

	private void EmojiScreenGlitchLogic()
	{
		if (!emojiScreenGlitch || emojiScreenGlitchTimer <= 0f)
		{
			return;
		}
		MeshRenderer component = emojiScreenGlitch.GetComponent<MeshRenderer>();
		if ((bool)component)
		{
			Vector2 textureOffset = component.material.GetTextureOffset("_MainTex");
			textureOffset.y += Time.deltaTime * 15f;
			component.material.SetTextureOffset("_MainTex", textureOffset);
			emojiScreenGlitchScaleTimer -= Time.deltaTime;
			if (emojiScreenGlitchScaleTimer <= 0f)
			{
				emojiScreenGlitchScaleTimer = 1f / 30f;
				float num = UnityEngine.Random.Range(0.1f, 1f);
				component.material.SetTextureScale("_MainTex", new Vector2(num, num));
			}
		}
		emojiScreenGlitchTimer -= Time.deltaTime;
		if (emojiScreenGlitchTimer <= 0f)
		{
			emojiScreenGlitch.SetActive(value: false);
			if ((bool)textMesh)
			{
				textMesh.enabled = true;
			}
		}
	}

	private void LookAtPlayer()
	{
		if ((bool)playerTarget && (bool)playerTarget.PlayerVisionTarget && (bool)playerTarget.PlayerVisionTarget.VisionTransform)
		{
			Vector3 forward = playerTarget.PlayerVisionTarget.VisionTransform.position - aimHorizontal.position;
			forward.y = 0f;
			if (forward.sqrMagnitude > 0.0001f)
			{
				Quaternion quaternion = Quaternion.LookRotation(forward);
				rotationTargetY = Quaternion.Inverse(aimHorizontal.parent.rotation) * quaternion;
			}
			rotationTargetX = Quaternion.LookRotation(playerTarget.PlayerVisionTarget.VisionTransform.position - aimVertical.position);
			rotationTargetX.eulerAngles = new Vector3(rotationTargetX.eulerAngles.x, 0f, 0f);
		}
	}

	private void LookAtItem()
	{
		if ((bool)itemTarget)
		{
			Vector3 forward = itemTarget.position - aimHorizontal.position;
			forward.y = 0f;
			if (forward.sqrMagnitude > 0.0001f)
			{
				Quaternion quaternion = Quaternion.LookRotation(forward);
				rotationTargetY = Quaternion.Inverse(aimHorizontal.parent.rotation) * quaternion;
			}
			rotationTargetX = Quaternion.LookRotation(itemTarget.position - aimVertical.position);
			rotationTargetX.eulerAngles = new Vector3(rotationTargetX.eulerAngles.x, 0f, 0f);
		}
	}

	private void UpdateGunCogTarget()
	{
		if ((bool)playerTarget && (bool)playerTarget.PlayerVisionTarget && (bool)playerTarget.PlayerVisionTarget.VisionTransform)
		{
			Vector3 direction = playerTarget.PlayerVisionTarget.VisionTransform.position - gunCog.position;
			float num = Quaternion.LookRotation(gunCog.parent.InverseTransformDirection(direction)).eulerAngles.x;
			if (num > 180f)
			{
				num -= 360f;
			}
			gunCogTarget = Quaternion.Euler(num, 0f, 0f);
		}
	}

	private void IdleScan()
	{
		float angleY = UnityEngine.Random.Range(-90f, 90f);
		float angleX = UnityEngine.Random.Range(-10f, 45f);
		SetRandomScanRotation(angleY, angleX);
	}

	private void NearestPlayerAsTarget()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		playerTarget = SemiFunc.PlayerGetNearestPlayerAvatarWithinRange(20f, base.transform.position, doRaycastCheck: true, LayerMask.GetMask("Default"));
		if ((bool)playerTarget && playerTarget != prevPlayerTarget)
		{
			prevPlayerTarget = playerTarget;
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("UpdatePlayerTargetRPC", RpcTarget.Others, playerTarget.photonView.ViewID);
			}
		}
	}

	private void SensorBreakers()
	{
		if (SmallSensorTimer > 0f)
		{
			SmallSensorTimer -= Time.deltaTime;
		}
		else
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SmallSensorBreakerRPC", RpcTarget.All);
			}
			else
			{
				SmallSensorBreakerRPC();
			}
			SmallSensorTimer = UnityEngine.Random.Range(5f, 20f);
		}
		if (BigSensorTimer > 0f)
		{
			BigSensorTimer -= Time.deltaTime;
		}
		else if (beamFromSensorTimer <= 0f)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("BigSensorBreakerRPC", RpcTarget.All);
			}
			else
			{
				BigSensorBreakerRPC();
			}
			BigSensorTimer = UnityEngine.Random.Range(5f, 20f);
		}
	}

	private void LineRendererLogic()
	{
		if (lineRendererActive)
		{
			lineRenderer.widthMultiplier = lineRendererWidthCurve.Evaluate(lineRendererLerp);
			lineRendererLerp += Time.deltaTime * 5f;
			if (lineRendererLerp >= 1f)
			{
				lineRenderer.gameObject.SetActive(value: false);
				linerendererSmall.gameObject.SetActive(value: false);
				lineRendererActive = false;
			}
		}
	}

	private void HurtColliderTimer()
	{
		if (hurtColliderTimer > 0f)
		{
			hurtColliderTimer -= Time.deltaTime;
			if (hurtColliderTimer <= 0f)
			{
				hurtCollider.gameObject.SetActive(value: false);
			}
		}
	}

	private bool PlayerTargetValid()
	{
		if (!playerTarget)
		{
			return false;
		}
		if (playerTarget.isDisabled)
		{
			return false;
		}
		if (playerTarget.deadSet)
		{
			return false;
		}
		if (playerTarget.spectating)
		{
			return false;
		}
		if (!playerTarget.gameObject.activeInHierarchy)
		{
			return false;
		}
		return true;
	}

	private Vector3 PlayerTargetCenterPos()
	{
		if (!playerTarget)
		{
			return Vector3.zero;
		}
		if ((bool)playerTarget.tumble && (bool)playerTarget.tumble.physGrabObject)
		{
			return playerTarget.tumble.physGrabObject.centerPoint;
		}
		if ((bool)playerTarget.PlayerVisionTarget && (bool)playerTarget.PlayerVisionTarget.VisionTransform)
		{
			return playerTarget.PlayerVisionTarget.VisionTransform.position;
		}
		return playerTarget.transform.position;
	}

	private void ScanBeamOverride(Vector3 _target)
	{
		scanBeamOverrideTimer = 0.1f;
		if (_target != Vector3.zero)
		{
			scanBeamOverrideTarget = _target;
		}
		scanBeamOverrideActive = true;
	}

	private void GrabBeamOverride(Vector3 _target)
	{
		grabBeamOverrideTimer = 0.1f;
		if (_target != Vector3.zero)
		{
			grabBeamOverrideTarget = _target;
		}
		grabBeamOverrideActive = true;
		grabBeamReleaseSoundPlayed = false;
	}

	private void BeamOverridePing()
	{
		if ((currentState == State.SeeRuckusPlayer || currentState == State.SeeWarnPlayer) && PlayerTargetValid() && scanLightAimTarget != Vector3.zero)
		{
			ScanBeamOverride(scanLightAimTarget);
		}
		if ((currentState == State.GrabRuckusPlayer || currentState == State.JudgeRuckusPlayer || currentState == State.WarnGrabPlayer || currentState == State.WarnTellOff) && PlayerTargetValid())
		{
			Vector3 vector = PlayerTargetCenterPos();
			if (vector != Vector3.zero)
			{
				GrabBeamOverride(vector);
			}
		}
	}

	private void BeamOverrideTick()
	{
		if (scanBeamOverrideTimer > 0f)
		{
			scanBeamOverrideTimer -= Time.deltaTime;
			if (scanBeamOverrideTimer <= 0f)
			{
				scanBeamOverrideTimer = 0f;
				scanBeamOverrideActive = false;
				scanBeamOverrideTarget = Vector3.zero;
			}
		}
		if (!(grabBeamOverrideTimer > 0f))
		{
			return;
		}
		grabBeamOverrideTimer -= Time.deltaTime;
		if (grabBeamOverrideTimer <= 0f)
		{
			grabBeamOverrideTimer = 0f;
			if (grabBeamOverrideActive && currentState != State.Shoot && currentState != State.JudgeRuckusPlayer)
			{
				Vector3 pos = ((grabBeamOverrideTarget != Vector3.zero) ? grabBeamOverrideTarget : gunTipBigTransform.position);
				PlayReleaseSoundOnce(pos);
			}
			grabBeamOverrideActive = false;
			grabBeamOverrideTarget = Vector3.zero;
		}
	}

	private void PlayReleaseSoundOnce(Vector3 _pos)
	{
		if (grabBeamReleaseSoundPlayed)
		{
			return;
		}
		grabBeamReleaseSoundPlayed = true;
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ReleaseSoundRPC", RpcTarget.All, _pos);
			}
			else
			{
				ReleaseSoundRPC(_pos);
			}
		}
	}

	private void PlayGrabSound(Vector3 _pos)
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("GrabSoundRPC", RpcTarget.All, _pos);
		}
		else
		{
			GrabSoundRPC(_pos);
		}
	}

	[PunRPC]
	private void ReleaseSoundRPC(Vector3 _pos, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			releaseSound.Play(_pos);
		}
	}

	[PunRPC]
	private void GrabSoundRPC(Vector3 _pos, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			grabSound.Play(_pos);
		}
	}

	private void BeamFromSensor()
	{
		beamFromSensorTimer = 0.1f;
	}

	private void BeamFromSensorTick()
	{
		if (beamFromSensorTimer > 0f)
		{
			beamFromSensorTimer -= Time.deltaTime;
		}
	}

	private void LineBetweenTwoPointsLogic()
	{
		if (!lineBetweenTwoPoints || !lineStartPoint)
		{
			return;
		}
		if (itemDenyBeamTimer > 0f)
		{
			itemDenyBeamTimer = Mathf.Max(0f, itemDenyBeamTimer - Time.deltaTime);
			if ((bool)itemDenyBeamTarget && !itemDenyBeamTarget.dead && itemDenyBeamTarget.gameObject.activeInHierarchy)
			{
				itemDenyBeamPosition = itemDenyBeamTarget.centerPoint;
			}
			if (lineColorCurrent != itemDenyBeamColor)
			{
				lineColorCurrent = itemDenyBeamColor;
				lineBetweenTwoPoints.SetColor(itemDenyBeamColor);
			}
			BeamFromSensor();
			lineBetweenTwoPoints.DrawLineAnimated(lineStartPoint.position, itemDenyBeamPosition);
			if (itemDenyBeamTimer <= 0f)
			{
				itemDenyBeamTarget = null;
			}
		}
		else if (grabBeamOverrideActive)
		{
			bool flag = currentState == State.WarnGrabPlayer || currentState == State.WarnTellOff;
			bool flag2 = currentState == State.ScanObject || currentState == State.Verdict;
			bool num = currentState == State.PositiveGrab || currentState == State.PositivePlay;
			bool flag3 = ItemNegativeState(currentState);
			Color color = (num ? itemBeamColorPositive : (flag3 ? itemBeamColorNegative : ((!flag2) ? (flag ? lineColorWarning : lineColorGrab) : itemBeamColorHoldScan)));
			if (lineColorCurrent != color)
			{
				lineColorCurrent = color;
				lineBetweenTwoPoints.SetColor(color);
			}
			if (grabBeamOverrideTarget != Vector3.zero)
			{
				BeamFromSensor();
				lineBetweenTwoPoints.DrawLineAnimated(lineStartPoint.position, grabBeamOverrideTarget);
			}
		}
		else if (scanBeamOverrideActive)
		{
			Color color2 = ((currentState == State.SeeWarnPlayer) ? lineColorWarning : lineColorSee);
			if (lineColorCurrent != color2)
			{
				lineColorCurrent = color2;
				lineBetweenTwoPoints.SetColor(color2);
			}
			if (scanBeamOverrideTarget != Vector3.zero)
			{
				BeamFromSensor();
				lineBetweenTwoPoints.DrawLineAnimated(lineStartPoint.position, scanBeamOverrideTarget);
			}
		}
	}

	private void PlayerEyesOverrideLogic()
	{
		if (!IsReactiveOrAggressiveState())
		{
			return;
		}
		bool flag = IsGrabbingPlayerState() && PlayerTargetValid();
		Vector3 position = (flag ? PlayerTargetCenterPos() : Vector3.zero);
		Vector3 position2 = (shopkeeperFacePoint ? shopkeeperFacePoint.position : base.transform.position);
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if ((bool)item && !(Vector3.Distance(item.transform.position, base.transform.position) > 15f))
			{
				if (flag && item == playerTarget)
				{
					SemiFunc.PlayerEyesOverride(item, gunTipBigTransform.position, 0.1f, base.gameObject);
				}
				else if (flag)
				{
					SemiFunc.PlayerEyesOverride(item, position, 0.1f, base.gameObject);
				}
				else
				{
					SemiFunc.PlayerEyesOverride(item, position2, 0.1f, base.gameObject);
				}
			}
		}
		if (PlayerTargetValid() && playerTarget.isLocal)
		{
			if (currentState == State.WarnTellOff)
			{
				Vector3 position3 = ((warnTellOffOnEmojiScreen && (bool)lookAtEmojiHereTransform) ? lookAtEmojiHereTransform.position : ((!shopkeeperFacePoint) ? gunTipBigTransform.position : shopkeeperFacePoint.position));
				CameraAim.Instance.AimTargetSet(position3, 0.1f, 5f, base.gameObject, 100);
			}
			else if ((currentState == State.GrabRuckusPlayer || currentState == State.WarnGrabPlayer) && (bool)shopkeeperFacePoint)
			{
				CameraAim.Instance.AimTargetSet(shopkeeperFacePoint.position, 0.1f, 5f, base.gameObject, 100);
			}
			else if (currentState == State.JudgeRuckusPlayer)
			{
				CameraAim.Instance.AimTargetSet(gunTipBigTransform.position, 0.1f, 5f, base.gameObject, 100);
			}
		}
	}

	private bool IsReactiveOrAggressiveState()
	{
		if (currentState != State.Hurt && currentState != State.Shock && currentState != State.Flash && currentState != State.Aim && currentState != State.Shoot && currentState != State.WaitForRuckusPlayer && currentState != State.SeeRuckusPlayer && currentState != State.SeeWarnPlayer && currentState != State.GrabRuckusPlayer && currentState != State.JudgeRuckusPlayer && currentState != State.AngryObservation && currentState != State.WarnGrabPlayer)
		{
			return currentState == State.WarnTellOff;
		}
		return true;
	}

	private bool IsGrabbingPlayerState()
	{
		if (currentState != State.GrabRuckusPlayer && currentState != State.JudgeRuckusPlayer && currentState != State.WarnGrabPlayer)
		{
			return currentState == State.WarnTellOff;
		}
		return true;
	}

	private void GrabLoopLogic()
	{
		if (!grabLoopSource)
		{
			return;
		}
		if (grabBeamOverrideActive)
		{
			Vector3 position = ((grabBeamOverrideTarget != Vector3.zero) ? grabBeamOverrideTarget : grabLoopSource.transform.position);
			if (ItemControlState(currentState))
			{
				if (ItemTargetValid())
				{
					position = itemReactObject.centerPoint;
				}
			}
			else if ((bool)playerTarget)
			{
				position = ((playerTarget.isTumbling && (bool)playerTarget.tumble && (bool)playerTarget.tumble.rb) ? playerTarget.tumble.rb.position : playerTarget.transform.position);
			}
			grabLoopSource.transform.position = position;
			Vector3 vector = ((currentState == State.JudgeRuckusPlayer && (bool)playerPoint2) ? playerPoint2.position : playerPoint.position);
			float t = Mathf.Clamp01(Vector3.Distance(position, vector) / grabInitialDistance);
			float pitchMultiplier = Mathf.Lerp(grabLoopPitchMax, grabLoopPitchMin, t);
			grabLoop.PlayLoop(playing: true, 10f, 10f, pitchMultiplier);
		}
		else
		{
			grabLoop.PlayLoop(playing: false, 10f, 10f);
		}
	}

	private void JudgeChargeLogic()
	{
		bool flag = currentState == State.JudgeRuckusPlayer;
		bool flag2 = currentState == State.Shoot;
		bool flag3 = currentState == State.GrabRuckusPlayer;
		if (flag)
		{
			float time = Mathf.Clamp01((Time.time - currentStateEnterTime) / 1.5f);
			judgeCharge = judgeChargeCurve.Evaluate(time);
			judgeChargeAtShoot = judgeCharge;
			judgeReleaseActive = false;
			judgeReleaseTimer = 0f;
		}
		else if (flag2 && (judgeReleaseActive || judgeCharge > 0f))
		{
			if (!judgeReleaseActive)
			{
				judgeReleaseActive = true;
				judgeReleaseTimer = 0f;
				judgeChargeAtShoot = judgeCharge;
			}
			judgeReleaseTimer += Time.deltaTime;
			float num = Mathf.Clamp01(judgeReleaseTimer / 0.2f);
			judgeCharge = Mathf.Lerp(judgeChargeAtShoot, 0f, num);
			if (num >= 1f)
			{
				judgeCharge = 0f;
				judgeReleaseActive = false;
			}
		}
		else
		{
			judgeCharge = 0f;
			judgeReleaseActive = false;
			judgeReleaseTimer = 0f;
		}
		if ((bool)gunBarrelMaterial)
		{
			gunBarrelMaterial.SetColor("_EmissionColor", Color.Lerp(Color.black, gunBarrelEmissionCharged, judgeCharge));
		}
		if ((bool)barrelChargeLight)
		{
			float num2 = judgeCharge * barrelChargeLightMaxIntensity;
			if (num2 > 0.001f)
			{
				if (!barrelChargeLight.enabled)
				{
					barrelChargeLight.enabled = true;
				}
				barrelChargeLight.intensity = num2;
			}
			else
			{
				barrelChargeLight.intensity = 0f;
				if (barrelChargeLight.enabled)
				{
					barrelChargeLight.enabled = false;
				}
			}
		}
		float pitchMultiplier = Mathf.Lerp(judgeBuildUpPitchMin, judgeBuildUpPitchMax, judgeCharge);
		float volumeMultiplier = Mathf.Lerp(judgeBuildUpVolumeMin, judgeBuildUpVolumeMax, judgeCharge);
		judgeBuildUpLoop.PlayLoop(judgeCharge > 0.001f, 10f, 10f, pitchMultiplier, volumeMultiplier);
		if ((bool)judgeChargeParticles)
		{
			if (flag)
			{
				if (!judgeChargeParticles.isPlaying)
				{
					judgeChargeParticles.Play();
				}
				judgeChargeParticles.transform.localScale = Vector3.one * (judgeCharge * judgeChargeParticlesMaxScale);
			}
			else
			{
				if (judgeChargeParticles.isPlaying)
				{
					judgeChargeParticles.Stop();
				}
				judgeChargeParticles.transform.localScale = Vector3.zero;
			}
		}
		if ((flag | flag2) || (flag3 && grabReached))
		{
			rotationTargetX = frozenAimTargetX;
			rotationTargetY = frozenAimTargetY;
		}
		else if (currentState == State.WarnTellOff && warnTellOffAimFrozen)
		{
			rotationTargetY = frozenAimTargetY;
		}
		if (judgeCharge > 0.001f)
		{
			float num3 = judgeCharge * judgeGunShakeMaxAngle;
			float x = (Mathf.PerlinNoise(Time.time * judgeGunShakeSpeed, 0f) - 0.5f) * 2f * num3;
			float y = (Mathf.PerlinNoise(0f, Time.time * judgeGunShakeSpeed) - 0.5f) * 2f * num3;
			rotationTargetX *= Quaternion.Euler(x, 0f, 0f);
			rotationTargetY *= Quaternion.Euler(0f, y, 0f);
		}
	}

	private void ScanLightLogic()
	{
		if (!scanLight)
		{
			return;
		}
		if (itemReactionLightTimer > 0f)
		{
			ItemReactionLightLogic();
			return;
		}
		bool flag = currentState == State.AngryObservation;
		bool flag2 = grabBeamOverrideActive && currentState == State.WarnGrabPlayer;
		bool flag3 = grabBeamOverrideActive && currentState == State.WarnTellOff;
		bool flag4 = scanBeamOverrideActive && currentState == State.SeeWarnPlayer;
		bool flag5 = (currentState == State.NoticeItem || currentState == State.ScanObject) && ItemTargetValid();
		bool flag6 = ItemNegativeState(currentState) && ItemTargetValid();
		bool num = scanBeamOverrideActive && !flag;
		bool flag7 = grabBeamOverrideActive && currentState == State.GrabRuckusPlayer;
		bool flag8 = grabBeamOverrideActive && currentState == State.JudgeRuckusPlayer;
		bool flag9 = flag2 | flag3 | flag4;
		bool flag10 = !flag9 && (grabBeamOverrideActive | flag | flag6);
		float num2 = (flag8 ? Mathf.Max(0f, 1.5f - (Time.time - currentStateEnterTime)) : 0f);
		bool flag11 = flag8 && num2 > 0f && num2 <= judgeLightOutroTriggerTime;
		bool flag12 = ((num | flag7) || (flag8 && !flag11)) | flag | flag2 | flag3 | flag5 | flag6;
		if (flag5 | flag6)
		{
			scanLightAimTarget = itemReactObject.centerPoint;
		}
		else if ((flag | flag2 | flag3) && PlayerTargetValid() && (bool)playerTarget.PlayerVisionTarget && (bool)playerTarget.PlayerVisionTarget.VisionTransform)
		{
			scanLightAimTarget = playerTarget.PlayerVisionTarget.VisionTransform.position;
		}
		else if ((flag7 | flag8) && PlayerTargetValid() && (bool)playerTarget.PlayerVisionTarget && (bool)playerTarget.PlayerVisionTarget.VisionTransform)
		{
			scanLightAimTarget = playerTarget.PlayerVisionTarget.VisionTransform.position;
		}
		else if (grabBeamOverrideActive && grabBeamOverrideTarget != Vector3.zero)
		{
			scanLightAimTarget = grabBeamOverrideTarget;
		}
		else if (scanBeamOverrideActive && scanBeamOverrideTarget != Vector3.zero)
		{
			scanLightAimTarget = scanBeamOverrideTarget;
		}
		if (flag12 && !scanLightOn)
		{
			scanLightOn = true;
			scanLightInTimer = 0f;
			scanLightOutTimer = 0.2f;
			scanLight.enabled = true;
		}
		else if (!flag12 && scanLightOn)
		{
			scanLightOn = false;
			scanLightOutTimer = 0f;
		}
		float num3;
		if (scanLightInTimer < 0.2f)
		{
			scanLightInTimer += Time.deltaTime;
			num3 = scanLightInCurve.Evaluate(Mathf.Clamp01(scanLightInTimer / 0.2f));
		}
		else if (scanLightOutTimer < 0.2f)
		{
			scanLightOutTimer += Time.deltaTime;
			num3 = 1f - scanLightOutCurve.Evaluate(Mathf.Clamp01(scanLightOutTimer / 0.2f));
		}
		else
		{
			num3 = (scanLightOn ? 1f : 0f);
		}
		if (num3 <= 0f && !scanLightOn)
		{
			if (scanLight.enabled)
			{
				scanLight.enabled = false;
			}
		}
		else if (num3 > 0f && !scanLight.enabled)
		{
			scanLight.enabled = true;
		}
		scanLight.intensity = scanLightIntensityOriginal * num3;
		Color color = scanLightColorSee;
		if (flag5)
		{
			color = itemBeamColorScan;
		}
		else if (flag9)
		{
			color = scanLightColorWarning;
		}
		else if (flag10)
		{
			color = scanLightColorGrab;
		}
		scanLight.color = Color.Lerp(scanLight.color, color, Time.deltaTime * 15f);
		float t = 0f;
		if (flag8)
		{
			float time = Mathf.Clamp01((Time.time - currentStateEnterTime) / 1.5f);
			t = scanLightJudgeCurve.Evaluate(time);
		}
		scanLight.spotAngle = Mathf.Lerp(scanLightSpotAngleOriginal, scanLightSpotAngleJudge, t);
		if (scanLight.enabled && scanLightAimTarget != Vector3.zero)
		{
			Vector3 forward = scanLightAimTarget - scanLight.transform.position;
			if (forward.sqrMagnitude > 0.0001f)
			{
				scanLightRotationTarget = Quaternion.LookRotation(forward);
			}
			scanLight.transform.rotation = SemiFunc.SpringQuaternionGet(scanLightSpring, scanLightRotationTarget);
		}
	}

	private void ItemReactionLightLogic()
	{
		itemReactionLightTimer = Mathf.Max(0f, itemReactionLightTimer - Time.deltaTime);
		if (!itemReactionFlashLight)
		{
			itemReactionLightTimer = 0f;
			return;
		}
		if (ItemTargetValid())
		{
			itemReactionLightTarget = itemReactObject.centerPoint;
		}
		float num = Mathf.Max(0.01f, itemReactionLightDuration);
		float num2 = Mathf.SmoothStep(0f, 1f, itemReactionLightTimer / num);
		itemReactionFlashLight.enabled = num2 > 0f;
		itemReactionFlashLight.intensity = scanLightIntensityOriginal * itemReactionLightIntensityMultiplier * num2;
		itemReactionFlashLight.color = itemReactionLightColor;
		itemReactionFlashLight.spotAngle = scanLightSpotAngleOriginal;
		scanLightAimTarget = itemReactionLightTarget;
		Vector3 forward = scanLightAimTarget - itemReactionFlashLight.transform.position;
		if (forward.sqrMagnitude > 0.0001f)
		{
			scanLightRotationTarget = Quaternion.LookRotation(forward);
		}
		itemReactionFlashLight.transform.rotation = SemiFunc.SpringQuaternionGet(scanLightSpring, scanLightRotationTarget);
	}

	private void FixedUpdate()
	{
		DragPlayerLogic();
		DragItemLogic();
		ItemDenyPhysics();
		HeadPushPhysics();
	}

	private void HeadPushSetup()
	{
		if ((bool)shopkeeperFacePoint)
		{
			GameObject gameObject = new GameObject("Head Push");
			gameObject.transform.SetParent(shopkeeperFacePoint, worldPositionStays: false);
			headPushCollider = gameObject.AddComponent<SphereCollider>();
			headPushCollider.enabled = false;
		}
	}

	private void HeadPushPhysics()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || headPushRadius <= 0f || headPushAcceleration <= 0f || headPushSpeed <= 0f)
		{
			return;
		}
		SphereCollider sphereCollider = headPushCollider;
		if (!sphereCollider || !sphereCollider.gameObject.activeInHierarchy)
		{
			return;
		}
		sphereCollider.radius = headPushRadius;
		sphereCollider.center = headPushOffset;
		Vector3 position = sphereCollider.transform.TransformPoint(sphereCollider.center);
		Vector3 lossyScale = sphereCollider.transform.lossyScale;
		float radius = sphereCollider.radius * Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z));
		int num;
		for (num = Physics.OverlapSphereNonAlloc(position, radius, headPushColliders, SemiFunc.LayerMaskGetPhysGrabObject(), QueryTriggerInteraction.Ignore); num == headPushColliders.Length; num = Physics.OverlapSphereNonAlloc(position, radius, headPushColliders, SemiFunc.LayerMaskGetPhysGrabObject(), QueryTriggerInteraction.Ignore))
		{
			Array.Resize(ref headPushColliders, headPushColliders.Length * 2);
		}
		headPushRigidbodies.Clear();
		for (int i = 0; i < num; i++)
		{
			Collider collider = headPushColliders[i];
			headPushColliders[i] = null;
			if (!collider)
			{
				continue;
			}
			Rigidbody attachedRigidbody = collider.attachedRigidbody;
			if (!attachedRigidbody || attachedRigidbody.isKinematic || headPushRigidbodies.Contains(attachedRigidbody))
			{
				continue;
			}
			PhysGrabObject component = attachedRigidbody.GetComponent<PhysGrabObject>();
			if ((bool)component && !component.dead && !component.isPlayer && !component.isEnemy && (!(component == itemReactObject) || (!ItemControlState(currentState) && currentState != State.DenyItem)) && Physics.ComputePenetration(collider, collider.transform.position, collider.transform.rotation, sphereCollider, sphereCollider.transform.position, sphereCollider.transform.rotation, out var direction, out var distance))
			{
				headPushRigidbodies.Add(attachedRigidbody);
				float num2 = Mathf.Clamp(Mathf.Min(headPushSpeed, distance / Time.fixedDeltaTime) - Vector3.Dot(attachedRigidbody.linearVelocity, direction), 0f, headPushAcceleration * Time.fixedDeltaTime);
				if (!(num2 <= 0f))
				{
					component.OverrideIndestructible();
					component.OverrideBreakEffects(0.1f);
					attachedRigidbody.AddForce(direction * num2, ForceMode.VelocityChange);
				}
			}
		}
		headPushRigidbodies.Clear();
	}

	private void DragPlayerLogic()
	{
		if ((currentState != State.GrabRuckusPlayer && currentState != State.JudgeRuckusPlayer && currentState != State.WarnGrabPlayer && currentState != State.WarnTellOff) || !PlayerTargetValid())
		{
			return;
		}
		if (playerTarget.isLocal)
		{
			playerTarget.physGrabber.OverrideDisableSpecialGrabPowers();
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !playerTarget.tumble || !playerTarget.tumble.rb)
		{
			return;
		}
		if (!playerTarget.isTumbling)
		{
			playerTarget.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
			return;
		}
		Rigidbody rb = playerTarget.tumble.rb;
		playerTarget.tumble.TumbleOverrideTime(0.5f);
		float num = 1f;
		PhysGrabObject physGrabObject = playerTarget.tumble.physGrabObject;
		if ((bool)physGrabObject && physGrabObject.massOriginal > 0f)
		{
			num = Mathf.Clamp01(rb.mass / physGrabObject.massOriginal);
		}
		if (currentState == State.WarnTellOff)
		{
			if (stateImpulse)
			{
				return;
			}
			playerTarget.tumble.OverrideLookAtCamera(0.1f);
			float num2 = warnTellOffStareBeforeDuration;
			float num3 = num2 + warnTellOffShakeDuration;
			float num4 = num3 + warnTellOffStareAfterDuration;
			float num5 = num4 + warnTellOffLectureDuration;
			float num6 = num5 + warnTellOffBonkDuration;
			float num7 = num6 + 0.18f;
			float num8 = num7 + 0.22f - stateTimer;
			if (num8 < num2)
			{
				Vector3 position = playerPoint.position;
				Vector3 vector = SemiFunc.PhysFollowPosition(rb.position, position, rb.linearVelocity, 6f);
				rb.AddForce(vector * num, ForceMode.Impulse);
			}
			else if (num8 < num3)
			{
				float num9 = num8 - num2;
				float num10 = Mathf.Sin(num9 * 6f * MathF.PI * 2f) * 0.3f;
				Vector3 targetPosition = playerPoint.position + new Vector3(0f, num10, 0f);
				Vector3 vector2 = SemiFunc.PhysFollowPosition(rb.position, targetPosition, rb.linearVelocity, 15f);
				rb.AddForce(vector2 * num, ForceMode.Impulse);
				float num11 = num10 - warnTellOffShakePrevY;
				warnTellOffShakePrevY = num10;
				if (warnTellOffShakeReleaseEnabled && !warnTellOffShakeReleaseFired && warnTellOffShakeEntered && num9 >= 0.5f && num9 >= warnTellOffShakeReleaseTime && Mathf.Abs(num11) > 0.0001f)
				{
					warnTellOffShakeReleaseFired = true;
					Vector3 vector3 = ((num11 > 0f) ? Vector3.up : Vector3.down);
					Vector3 vector4 = (shopkeeperFacePoint ? shopkeeperFacePoint.position : base.transform.position);
					Vector3 vector5 = rb.position - vector4;
					vector5.y = 0f;
					if (vector5.sqrMagnitude < 0.001f)
					{
						vector5 = base.transform.forward;
					}
					vector5 = vector5.normalized;
					rb.linearVelocity = Vector3.zero;
					rb.AddForce(vector3 * 15f + vector5 * 8f, ForceMode.VelocityChange);
					Vector3 position2 = playerTarget.transform.position;
					if (SemiFunc.IsMultiplayer())
					{
						photonView.RPC("ThrowSoundAtRPC", RpcTarget.All, position2);
					}
					else
					{
						ThrowSoundAtRPC(position2);
					}
					UpdateState(State.Observe);
				}
			}
			else if (num8 < num4)
			{
				Vector3 position3 = playerPoint.position;
				Vector3 vector6 = SemiFunc.PhysFollowPosition(rb.position, position3, rb.linearVelocity, 6f);
				rb.AddForce(vector6 * num, ForceMode.Impulse);
			}
			else if (num8 < num5)
			{
				Vector3 targetPosition2 = (emojiForcePosition ? emojiForcePosition.position : (shopkeeperFacePoint ? shopkeeperFacePoint.position : rb.position));
				Vector3 vector7 = SemiFunc.PhysFollowPosition(rb.position, targetPosition2, rb.linearVelocity, 6f);
				rb.AddForce(vector7 * num, ForceMode.Impulse);
			}
			else if (warnTellOffBonkActive && num8 < num6)
			{
				Vector3 vector8 = (emojiForcePosition ? emojiForcePosition.position : (shopkeeperFacePoint ? shopkeeperFacePoint.position : rb.position));
				Vector3 vector9 = (lookAtEmojiHereTransform ? lookAtEmojiHereTransform.position : vector8);
				float[] array = warnTellOffBonkPatterns[warnTellOffBonkPatternIndex];
				float num12 = num8 - num5;
				float t = 0f;
				int num13 = -1;
				for (int i = 0; i < array.Length; i++)
				{
					float num14 = num12 - array[i];
					if (num14 >= 0f && num14 < 0.13f)
					{
						t = Mathf.Sin(num14 / 0.13f * MathF.PI);
						num13 = i;
						break;
					}
				}
				Vector3 targetPosition3 = Vector3.Lerp(vector8, vector9, t);
				Vector3 force = SemiFunc.PhysFollowPosition(rb.position, targetPosition3, rb.linearVelocity, 40f);
				rb.AddForce(force, ForceMode.VelocityChange);
				while (warnTellOffBonksApplied < array.Length && num12 >= array[warnTellOffBonksApplied])
				{
					warnTellOffBonksApplied++;
					if (SemiFunc.IsMultiplayer())
					{
						photonView.RPC("BigSensorBreakerRPC", RpcTarget.All);
					}
					else
					{
						BigSensorBreakerRPC();
					}
				}
				if (num13 >= 0 && num13 >= warnTellOffBonkSoundsPlayed && Vector3.Distance(rb.position, vector9) <= 0.2f)
				{
					warnTellOffBonkSoundsPlayed = num13 + 1;
					if (SemiFunc.IsMultiplayer())
					{
						photonView.RPC("BonkLandRPC", RpcTarget.All, vector9);
					}
					else
					{
						BonkLandRPC(vector9);
					}
				}
			}
			else if (num8 < num7)
			{
				Vector3 vector10 = (base.transform.position - rb.position).normalized;
				if (vector10.sqrMagnitude < 0.001f)
				{
					vector10 = Vector3.forward;
				}
				rb.AddForce(vector10 * 14f, ForceMode.Acceleration);
			}
			else if (!warnTellOffThrowApplied)
			{
				warnTellOffThrowApplied = true;
				Vector3 vector11 = (rb.position - base.transform.position).normalized;
				if (vector11.sqrMagnitude < 0.001f)
				{
					vector11 = Vector3.forward;
				}
				Vector3 force2 = vector11 * 22f + Vector3.up * 7f;
				rb.linearVelocity = Vector3.zero;
				rb.AddForce(force2, ForceMode.VelocityChange);
				Vector3 position4 = playerTarget.transform.position;
				if (SemiFunc.IsMultiplayer())
				{
					photonView.RPC("ThrowSoundAtRPC", RpcTarget.All, position4);
				}
				else
				{
					ThrowSoundAtRPC(position4);
				}
				UpdateState(State.Observe);
			}
			return;
		}
		Transform transform = (playerPoint2 ? playerPoint2 : playerPoint);
		Transform obj = ((currentState == State.JudgeRuckusPlayer) ? transform : playerPoint);
		Vector3 position5 = rb.position;
		Vector3 position6 = obj.position;
		if (currentState == State.JudgeRuckusPlayer)
		{
			playerTarget.tumble.OverrideLookAtCamera(0.1f);
			Vector3 vector12 = SemiFunc.PhysFollowPosition(position5, position6, rb.linearVelocity, 5f);
			rb.AddForce(vector12 * num, ForceMode.Impulse);
			return;
		}
		float num15 = Vector3.Distance(position5, position6);
		bool flag = num15 < stuckPrevDistance - 0.001f;
		if (!stuckActive)
		{
			if (flag)
			{
				stuckNotClosingTimer = 0f;
			}
			else
			{
				stuckNotClosingTimer += Time.fixedDeltaTime;
				if (stuckNotClosingTimer >= 0.5f)
				{
					EnterStuckPushPhase(position5);
				}
			}
		}
		else
		{
			stuckPhaseTimer -= Time.fixedDeltaTime;
			if (stuckPhaseTimer <= 0f)
			{
				if (stuckPhaseDislodge)
				{
					ExitStuckPhase();
				}
				else
				{
					EnterDislodgePhase();
				}
			}
		}
		stuckPrevDistance = num15;
		if (!stuckActive)
		{
			Vector3 normalized = (position6 - position5).normalized;
			Vector3 vector13 = SemiFunc.PhysFollowDirection(rb.transform, normalized, rb, 10f) * 2f;
			rb.AddTorque(vector13 / rb.mass * num, ForceMode.Force);
			Vector3 vector14 = SemiFunc.PhysFollowPosition(position5, position6, rb.linearVelocity, 5f);
			rb.AddForce(vector14 * num, ForceMode.Impulse);
		}
		if (!stuckActive)
		{
			return;
		}
		if (stuckPhaseDislodge)
		{
			Vector3 vector15 = (position5 - base.transform.position).normalized;
			if (vector15.sqrMagnitude < 0.001f)
			{
				vector15 = -Vector3.forward;
			}
			Vector3 vector16 = Vector3.Cross(Vector3.up, vector15).normalized;
			if (vector16.sqrMagnitude < 0.001f)
			{
				vector16 = Vector3.right;
			}
			rb.AddForce(vector15 * dislodgeBackwardForce, ForceMode.Force);
			rb.AddForce(Vector3.up * dislodgeUpForce, ForceMode.Force);
			rb.AddTorque(vector16 * dislodgeTorqueForce, ForceMode.Force);
		}
		else
		{
			rb.AddForce(stuckPushDirection * stuckPushForce, ForceMode.Force);
		}
	}

	private void EnterStuckPushPhase(Vector3 _currentPosition)
	{
		stuckActive = true;
		stuckPhaseDislodge = false;
		stuckPhaseTimer = stuckPhaseDuration;
		Vector3 vector = (_currentPosition - base.transform.position).normalized;
		if (vector.sqrMagnitude < 0.001f)
		{
			vector = Vector3.forward;
		}
		Vector3 normalized = Vector3.Cross(vector, Vector3.up).normalized;
		if (normalized.sqrMagnitude < 0.001f)
		{
			normalized = Vector3.Cross(vector, Vector3.right).normalized;
		}
		float angle = UnityEngine.Random.Range(0f, 360f);
		stuckPushDirection = Quaternion.AngleAxis(angle, vector) * normalized;
	}

	private void EnterDislodgePhase()
	{
		stuckActive = true;
		stuckPhaseDislodge = true;
		stuckPhaseTimer = stuckPhaseDuration;
	}

	private void ExitStuckPhase()
	{
		stuckActive = false;
		stuckPhaseDislodge = false;
		stuckPhaseTimer = 0f;
		stuckNotClosingTimer = 0f;
	}

	private void PlayLine(int index, int type = 0)
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("PlayLineRPC", RpcTarget.All, index, type);
		}
		else
		{
			PlayLineRPC(index, type);
		}
	}

	private void SetRandomScanRotation(float _angleY, float _angleX)
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("SetRandomScanRotationRPC", RpcTarget.All, _angleY, _angleX);
		}
		else
		{
			SetRandomScanRotationRPC(_angleY, _angleX);
		}
	}

	private void FreezeAim(Quaternion _aimX, Quaternion _aimY)
	{
		Vector3 eulerAngles = _aimX.eulerAngles;
		Vector3 eulerAngles2 = _aimY.eulerAngles;
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("FreezeAimRPC", RpcTarget.All, eulerAngles, eulerAngles2);
		}
		else
		{
			FreezeAimRPC(eulerAngles, eulerAngles2);
		}
	}

	private void ShowNewEmoji(string[] _type)
	{
		int num = emojiTypes.IndexOf(_type);
		int randomEmojiIndex = GetRandomEmojiIndex(_type);
		prevTypeIndex = num;
		prevEmojiIndex = randomEmojiIndex;
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("ShowNewEmojiRPC", RpcTarget.All, num, randomEmojiIndex);
		}
		else
		{
			ShowNewEmojiRPC(num, randomEmojiIndex);
		}
	}

	public void ShootAtPlayer(PlayerAvatar _player)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)_player && !InItemReactionFlow() && currentState != State.Sleeping && currentState != State.WakeUp && !InRuckusFlow())
		{
			if ((currentState == State.WarnGrabPlayer || currentState == State.WarnTellOff) && PlayerTargetValid() && playerTarget != _player)
			{
				ThrowCurrentTargetAway();
			}
			playerTarget = _player;
			prevPlayerTarget = _player;
			if (SemiFunc.IsMultiplayer() && (bool)_player.photonView)
			{
				photonView.RPC("UpdatePlayerTargetRPC", RpcTarget.Others, _player.photonView.ViewID);
			}
			ruckusTarget = true;
			if (Vector3.Distance(base.transform.position, _player.transform.position) > ruckusWaitDistance)
			{
				UpdateState(State.WaitForRuckusPlayer);
			}
			else
			{
				UpdateState(State.SeeRuckusPlayer);
			}
		}
	}

	private void ThrowCurrentTargetAway()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && PlayerTargetValid() && (bool)playerTarget.tumble && (bool)playerTarget.tumble.rb)
		{
			Rigidbody rb = playerTarget.tumble.rb;
			Vector3 vector = (rb.position - base.transform.position).normalized;
			if (vector.sqrMagnitude < 0.001f)
			{
				vector = Vector3.forward;
			}
			Vector3 force = vector * 22f + Vector3.up * 7f;
			rb.linearVelocity = Vector3.zero;
			rb.AddForce(force, ForceMode.VelocityChange);
			Vector3 position = playerTarget.transform.position;
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ThrowSoundAtRPC", RpcTarget.All, position);
			}
			else
			{
				ThrowSoundAtRPC(position);
			}
			ForceClearGrabBeamOverride(_playRelease: true);
		}
	}

	[PunRPC]
	private void ThrowSoundAtRPC(Vector3 _pos, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			throwPlayerSound.Play(_pos);
		}
	}

	public void PlayerDamagedPlayer(PlayerAvatar _attacker, PlayerAvatar _victim, int _damage, bool _tumbled, bool _killed, bool _forceRuckus = false)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !_attacker || !_victim || _attacker == _victim)
		{
			return;
		}
		if (_killed && InWarnFlow() && playerTarget == _attacker)
		{
			ShootAtPlayer(_attacker);
			return;
		}
		bool num = _tumbled || _victim.isTumbling;
		PlayerRuckusRecord playerRuckusRecord = RuckusRecordGet(_attacker, _victim);
		if (_damage > 0)
		{
			playerRuckusRecord.damageAccumulated += _damage;
		}
		playerRuckusRecord.hitCount++;
		if (num)
		{
			playerRuckusRecord.tumbleCount++;
		}
		playerRuckusRecord.cooldownTimer = 6f;
		AddRuckusScore(_attacker, 15f);
		if (_damage > 0)
		{
			AddRuckusScore(_attacker, (float)_damage * 5f);
		}
		if (num)
		{
			AddRuckusScore(_attacker, 50f);
		}
		bool flag = false;
		if (_forceRuckus)
		{
			flag = true;
		}
		else if (_killed)
		{
			flag = true;
		}
		else if (playerRuckusRecord.damageAccumulated >= 20f)
		{
			flag = true;
		}
		else if (playerRuckusRecord.hitCount >= 3)
		{
			flag = true;
		}
		if (flag)
		{
			RuckusRecordForget(_attacker);
			AddRuckusScore(_attacker, 200f);
		}
		else if ((playerRuckusRecord.hitCount >= 2 || playerRuckusRecord.damageAccumulated >= 13.200001f) && !playerRuckusRecord.angryTriggered)
		{
			playerRuckusRecord.angryTriggered = true;
			TriggerAngryObservation(_attacker);
		}
	}

	public void PlayerShotGun(PlayerAvatar _shooter)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)_shooter)
		{
			AddRuckusScore(_shooter, 100f);
		}
	}

	public void PlayerActivatedExplosive(PlayerAvatar _player)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)_player)
		{
			AddRuckusScore(_player, 200f);
		}
	}

	public void PlayerActivatedMine(PlayerAvatar _player)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)_player)
		{
			AddRuckusScore(_player, 100f);
		}
	}

	public void PlayerExplosiveDetonated(PlayerAvatar _player)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)_player)
		{
			AddRuckusScore(_player, 200f);
		}
	}

	public void PlayerStaffCast(PlayerAvatar _player)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)_player)
		{
			AddRuckusScore(_player, 200f);
		}
	}

	public void PlayerMeleeHitPhysObject(PlayerAvatar _player)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)_player)
		{
			AddRuckusScore(_player, 100f);
		}
	}

	public void PlayerDriftingTick(PlayerAvatar _driver)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)_driver)
		{
			AddRuckusScore(_driver, 50f * Time.deltaTime);
		}
	}

	public void PlayerLaserTick(PlayerAvatar _player)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)_player)
		{
			AddRuckusScore(_player, 100f * Time.deltaTime);
		}
	}

	public void PlayerVehicleImpactHitPlayer(PlayerAvatar _driver, PlayerAvatar _victim)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)_driver && (bool)_victim && !(_driver == _victim))
		{
			PlayerRuckusRecord playerRuckusRecord = RuckusRecordGet(_driver, _victim);
			playerRuckusRecord.hitCount++;
			if (_victim.isTumbling)
			{
				playerRuckusRecord.tumbleCount++;
			}
			playerRuckusRecord.cooldownTimer = 6f;
			AddRuckusScore(_driver, 100f);
			if (playerRuckusRecord.damageAccumulated >= 20f || playerRuckusRecord.hitCount >= 3)
			{
				RuckusRecordForget(_driver);
				AddRuckusScore(_driver, 200f);
			}
			else if ((playerRuckusRecord.hitCount >= 2 || playerRuckusRecord.damageAccumulated >= 13.200001f) && !playerRuckusRecord.angryTriggered)
			{
				playerRuckusRecord.angryTriggered = true;
				TriggerAngryObservation(_driver);
			}
		}
	}

	public void PlayerPhysObjectHitPlayer(PlayerAvatar _attacker, PlayerAvatar _victim, int _damage, bool _killed)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !_attacker || !_victim || _attacker == _victim)
		{
			return;
		}
		if (_killed && InWarnFlow() && playerTarget == _attacker)
		{
			ShootAtPlayer(_attacker);
			return;
		}
		bool isTumbling = _victim.isTumbling;
		PlayerRuckusRecord playerRuckusRecord = RuckusRecordGet(_attacker, _victim);
		if (_damage > 0)
		{
			playerRuckusRecord.damageAccumulated += _damage;
		}
		playerRuckusRecord.hitCount++;
		if (isTumbling)
		{
			playerRuckusRecord.tumbleCount++;
		}
		playerRuckusRecord.cooldownTimer = 6f;
		AddRuckusScore(_attacker, 150f);
		if (_killed || playerRuckusRecord.damageAccumulated >= 20f || playerRuckusRecord.hitCount >= 3)
		{
			RuckusRecordForget(_attacker);
			AddRuckusScore(_attacker, 200f);
		}
		else if ((playerRuckusRecord.hitCount >= 2 || playerRuckusRecord.damageAccumulated >= 13.200001f) && !playerRuckusRecord.angryTriggered)
		{
			playerRuckusRecord.angryTriggered = true;
			TriggerAngryObservation(_attacker);
		}
	}

	public void PlayerCarryThrust(PlayerAvatar _carrier, PlayerAvatar _victim)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !_carrier || !_victim || _carrier == _victim)
		{
			return;
		}
		PlayerCarryThrustRecord playerCarryThrustRecord = CarryThrustRecordGet(_carrier, _victim);
		playerCarryThrustRecord.thrustCount++;
		playerCarryThrustRecord.windowTimer = 12f;
		AddRuckusScore(_carrier, 40f);
		if (playerCarryThrustRecord.thrustCount >= 6)
		{
			bool flag = false;
			if ((bool)_victim.tumble && (bool)_victim.tumble.physGrabObject)
			{
				foreach (PhysGrabber item in _victim.tumble.physGrabObject.playerGrabbing)
				{
					if ((bool)item && item.playerAvatar == _carrier)
					{
						flag = true;
						break;
					}
				}
			}
			if (flag)
			{
				CarryThrustRecordForget(_carrier);
				AddRuckusScore(_carrier, 200f);
			}
			else
			{
				CarryThrustRecordForget(_carrier);
			}
		}
		else if (playerCarryThrustRecord.thrustCount >= 5 && !playerCarryThrustRecord.angryTriggered)
		{
			playerCarryThrustRecord.angryTriggered = true;
			TriggerAngryObservation(_carrier);
		}
	}

	private PlayerRuckusRecord RuckusRecordGet(PlayerAvatar _attacker, PlayerAvatar _victim)
	{
		if (!ruckusRecords.TryGetValue(_attacker, out var value))
		{
			value = new List<PlayerRuckusRecord>();
			ruckusRecords[_attacker] = value;
		}
		foreach (PlayerRuckusRecord item in value)
		{
			if (item.victim == _victim)
			{
				return item;
			}
		}
		PlayerRuckusRecord playerRuckusRecord = new PlayerRuckusRecord();
		playerRuckusRecord.victim = _victim;
		value.Add(playerRuckusRecord);
		return playerRuckusRecord;
	}

	private void RuckusRecordForget(PlayerAvatar _attacker)
	{
		if (ruckusRecords.ContainsKey(_attacker))
		{
			ruckusRecords.Remove(_attacker);
		}
	}

	private PlayerCarryThrustRecord CarryThrustRecordGet(PlayerAvatar _carrier, PlayerAvatar _victim)
	{
		if (!carryThrustRecords.TryGetValue(_carrier, out var value))
		{
			value = new List<PlayerCarryThrustRecord>();
			carryThrustRecords[_carrier] = value;
		}
		foreach (PlayerCarryThrustRecord item in value)
		{
			if (item.victim == _victim)
			{
				return item;
			}
		}
		PlayerCarryThrustRecord playerCarryThrustRecord = new PlayerCarryThrustRecord();
		playerCarryThrustRecord.victim = _victim;
		value.Add(playerCarryThrustRecord);
		return playerCarryThrustRecord;
	}

	private void CarryThrustRecordForget(PlayerAvatar _carrier)
	{
		if (carryThrustRecords.ContainsKey(_carrier))
		{
			carryThrustRecords.Remove(_carrier);
		}
	}

	private void AddRuckusScore(PlayerAvatar _player, float _amount)
	{
		if (!_player || _amount <= 0f || ((InRuckusFlow() || InWarnFlow()) && playerTarget == _player))
		{
			return;
		}
		if (!ruckusScores.TryGetValue(_player, out var value))
		{
			value = new PlayerRuckusScoreRecord();
			value.player = _player;
			ruckusScores[_player] = value;
		}
		value.score += _amount;
		if (currentState == State.Sleeping)
		{
			value.score = Mathf.Min(value.score, 500f);
		}
		bool flag = !InRuckusFlow() && !InItemReactionFlow() && currentState != State.Sleeping && currentState != State.WakeUp;
		if (value.angryThresholdIndex < angryScoreThresholds.Length)
		{
			if (flag && value.score >= angryScoreThresholds[value.angryThresholdIndex] && Time.time - value.lastWarnedTime > 5f)
			{
				while (value.angryThresholdIndex < angryScoreThresholds.Length && value.score >= angryScoreThresholds[value.angryThresholdIndex])
				{
					value.angryThresholdIndex++;
				}
				value.lastWarnedTime = Time.time;
				WarnPlayer(_player);
			}
		}
		else if (flag && value.score >= 1000f)
		{
			ruckusPunishFromScoreCache.Add(_player);
			value.score = 800f;
			ShootAtPlayer(_player);
		}
	}

	private void ClampRuckusScoresForSleep()
	{
		foreach (KeyValuePair<PlayerAvatar, PlayerRuckusScoreRecord> ruckusScore in ruckusScores)
		{
			PlayerRuckusScoreRecord value = ruckusScore.Value;
			if (value.score > 500f)
			{
				value.score = 500f;
			}
		}
	}

	private void ExcusePendingWarningsOnWake()
	{
		foreach (KeyValuePair<PlayerAvatar, PlayerRuckusScoreRecord> ruckusScore in ruckusScores)
		{
			PlayerRuckusScoreRecord value = ruckusScore.Value;
			while (value.angryThresholdIndex < angryScoreThresholds.Length && value.score >= angryScoreThresholds[value.angryThresholdIndex])
			{
				value.angryThresholdIndex++;
			}
		}
	}

	private void CheckPendingRuckusActions()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || currentState != State.Observe || ruckusScores.Count == 0)
		{
			return;
		}
		PlayerAvatar playerAvatar = null;
		float num = -1f;
		PlayerAvatar playerAvatar2 = null;
		float num2 = -1f;
		foreach (KeyValuePair<PlayerAvatar, PlayerRuckusScoreRecord> ruckusScore in ruckusScores)
		{
			PlayerRuckusScoreRecord value = ruckusScore.Value;
			PlayerAvatar player = value.player;
			if (!player || player.deadSet || player.isDisabled || player.spectating || !player.gameObject.activeInHierarchy)
			{
				continue;
			}
			if (value.angryThresholdIndex < angryScoreThresholds.Length)
			{
				if (value.score >= angryScoreThresholds[value.angryThresholdIndex] && Time.time - value.lastWarnedTime > 5f && value.score > num)
				{
					playerAvatar = player;
					num = value.score;
				}
			}
			else if (value.score >= 1000f && value.score > num2)
			{
				playerAvatar2 = player;
				num2 = value.score;
			}
		}
		if ((bool)playerAvatar)
		{
			PlayerRuckusScoreRecord playerRuckusScoreRecord = ruckusScores[playerAvatar];
			while (playerRuckusScoreRecord.angryThresholdIndex < angryScoreThresholds.Length && playerRuckusScoreRecord.score >= angryScoreThresholds[playerRuckusScoreRecord.angryThresholdIndex])
			{
				playerRuckusScoreRecord.angryThresholdIndex++;
			}
			playerRuckusScoreRecord.lastWarnedTime = Time.time;
			WarnPlayer(playerAvatar);
		}
		else if ((bool)playerAvatar2)
		{
			PlayerRuckusScoreRecord playerRuckusScoreRecord2 = ruckusScores[playerAvatar2];
			ruckusPunishFromScoreCache.Add(playerAvatar2);
			playerRuckusScoreRecord2.score = 800f;
			ShootAtPlayer(playerAvatar2);
		}
	}

	private void ResolveRuckusPunishment(PlayerAvatar _player)
	{
		if ((object)_player != null && ruckusPunishFromScoreCache.Remove(_player) && ruckusScores.TryGetValue(_player, out var value))
		{
			value.score = 800f;
		}
	}

	private void ResolveRuckusPunishmentFailed(PlayerAvatar _player)
	{
		if ((object)_player != null && ruckusPunishFromScoreCache.Remove(_player) && ruckusScores.TryGetValue(_player, out var value))
		{
			value.score = Mathf.Max(0f, 950f);
		}
	}

	private void RuckusRecordTick()
	{
		if (ruckusRecords.Count > 0)
		{
			ruckusRecordKeyCache.Clear();
			foreach (KeyValuePair<PlayerAvatar, List<PlayerRuckusRecord>> ruckusRecord in ruckusRecords)
			{
				ruckusRecordKeyCache.Add(ruckusRecord.Key);
			}
			foreach (PlayerAvatar item in ruckusRecordKeyCache)
			{
				List<PlayerRuckusRecord> list = ruckusRecords[item];
				for (int num = list.Count - 1; num >= 0; num--)
				{
					list[num].cooldownTimer -= Time.deltaTime;
					if (list[num].cooldownTimer <= 0f)
					{
						list.RemoveAt(num);
					}
				}
				if (list.Count == 0)
				{
					ruckusRecords.Remove(item);
				}
			}
		}
		if (carryThrustRecords.Count <= 0)
		{
			return;
		}
		ruckusRecordKeyCache.Clear();
		foreach (KeyValuePair<PlayerAvatar, List<PlayerCarryThrustRecord>> carryThrustRecord in carryThrustRecords)
		{
			ruckusRecordKeyCache.Add(carryThrustRecord.Key);
		}
		foreach (PlayerAvatar item2 in ruckusRecordKeyCache)
		{
			List<PlayerCarryThrustRecord> list2 = carryThrustRecords[item2];
			for (int num2 = list2.Count - 1; num2 >= 0; num2--)
			{
				list2[num2].windowTimer -= Time.deltaTime;
				if (list2[num2].windowTimer <= 0f)
				{
					list2.RemoveAt(num2);
				}
			}
			if (list2.Count == 0)
			{
				carryThrustRecords.Remove(item2);
			}
		}
	}

	public void WakeUpOrSleepLogic()
	{
		if (onOffCooldown > 0f || InRuckusFlow() || InItemReactionFlow())
		{
			return;
		}
		onOffCooldown = 0.5f;
		if (currentState == State.Sleeping)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("WakeUpRPC", RpcTarget.All);
			}
			else
			{
				WakeUpRPC();
			}
		}
		else if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("SleepRPC", RpcTarget.All);
		}
		else
		{
			SleepRPC();
		}
	}

	[PunRPC]
	private void ShootRPC(Vector3 _hitPosition, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		Vector3 vector = _hitPosition - gunTipBigTransform.position;
		lineRenderer.gameObject.SetActive(value: true);
		lineRenderer.SetPosition(0, gunTipBigTransform.position);
		lineRenderer.SetPosition(1, gunTipBigTransform.position + vector.normalized * 0.5f);
		lineRenderer.SetPosition(2, _hitPosition - vector.normalized * 0.5f);
		lineRenderer.SetPosition(3, _hitPosition);
		linerendererSmall.gameObject.SetActive(value: true);
		linerendererSmall.SetPosition(0, gunTipSmallTransform.position);
		linerendererSmall.SetPosition(1, gunTipSmallTransform.position + vector.normalized * 0.5f);
		linerendererSmall.SetPosition(2, _hitPosition - vector.normalized * 0.5f);
		linerendererSmall.SetPosition(3, _hitPosition);
		lineRendererActive = true;
		lineRendererLerp = 0f;
		hurtCollider.transform.position = _hitPosition;
		hurtCollider.transform.rotation = Quaternion.LookRotation(gunTipBigTransform.forward);
		hurtCollider.hasCustomRaycastPosition = true;
		hurtCollider.customRaycastPosition = hurtCollider.transform.InverseTransformPoint(gunTipBigTransform.position);
		hurtCollider.gameObject.SetActive(value: true);
		hurtColliderTimer = 0.25f;
		shootEffectTransform.position = gunTipBigTransform.position;
		shootEffectTransform.rotation = gunTipBigTransform.rotation;
		foreach (ParticleSystem shootEffect in shootEffects)
		{
			shootEffect.Play();
		}
		shootEffectSmallTransform.position = gunTipSmallTransform.position;
		shootEffectSmallTransform.rotation = gunTipSmallTransform.rotation;
		foreach (ParticleSystem item in shootEffectsSmall)
		{
			item.Play();
		}
		hitEffectTransform.position = _hitPosition;
		hitEffectTransform.rotation = gunTipBigTransform.rotation;
		foreach (ParticleSystem hitEffect in hitEffects)
		{
			hitEffect.Play();
		}
		shootLightActive = true;
		hitLightActive = true;
		shootLight.lightComponent.enabled = true;
		shootLight.lightComponent.intensity = shootLightIntensity;
		shootLight.originalIntensity = shootLightIntensity;
		hitLight.lightComponent.enabled = true;
		hitLight.lightComponent.intensity = hitLightIntensity;
		hitLight.originalIntensity = hitLightIntensity;
		GameDirector.instance.CameraShake.ShakeDistance(5f, 3f, 15f, gunTipBigTransform.position, 0.5f);
		GameDirector.instance.CameraImpact.ShakeDistance(8f, 3f, 15f, gunTipBigTransform.position, 0.05f);
		GameDirector.instance.CameraShake.ShakeDistance(3f, 3f, 10f, _hitPosition, 0.5f);
		GameDirector.instance.CameraImpact.ShakeDistance(3f, 3f, 10f, _hitPosition, 0.05f);
		soundShoot.Play(gunTipBigTransform.position);
		soundShootGlobal.Play(gunTipBigTransform.position);
		soundHit.Play(_hitPosition);
	}

	[PunRPC]
	private void PlayLineRPC(int index, int type, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			List<AudioClip> list = type switch
			{
				1 => voiceBoxSoundClipsAngry, 
				2 => voiceBoxSoundClipsSee, 
				3 => voiceBoxSoundClipsGrab, 
				4 => voiceBoxSoundClipsJudge, 
				_ => voiceBoxSoundClips, 
			};
			if (list != null && list.Count != 0 && index >= 0 && index < list.Count)
			{
				AudioClip[] sounds = new AudioClip[1] { list[index] };
				voiceBoxSound.Sounds = sounds;
				voiceBoxSound.Play(VoiceBox.position);
			}
		}
	}

	[PunRPC]
	private void SetRandomScanRotationRPC(float _angleY, float _angleX, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			rotationTargetY = Quaternion.Euler(0f, _angleY, 0f);
			rotationTargetX.eulerAngles = new Vector3(_angleX, 0f, 0f);
		}
	}

	[PunRPC]
	private void FreezeAimRPC(Vector3 _eulerX, Vector3 _eulerY, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			frozenAimTargetX = Quaternion.Euler(_eulerX);
			frozenAimTargetY = Quaternion.Euler(_eulerY);
		}
	}

	[PunRPC]
	private void ShowNewEmojiRPC(int _typeIndex, int _emojiIndex, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			DisplayEmoji(emojiTypes[_typeIndex][_emojiIndex]);
		}
	}

	[PunRPC]
	private void FlashRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			flashActive = true;
			BigSensorActive = true;
			SmallSensorActive = true;
			GameDirector.instance.CameraShake.ShakeDistance(3f, 3f, 15f, base.transform.position, 0.1f);
			GameDirector.instance.CameraImpact.ShakeDistance(3f, 3f, 15f, base.transform.position, 0.05f);
		}
	}

	[PunRPC]
	private void SmallSensorBreakerRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			SmallSensorActive = true;
		}
	}

	[PunRPC]
	private void BigSensorBreakerRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			BigSensorActive = true;
		}
	}

	[PunRPC]
	private void BonkLandRPC(Vector3 _bonkTarget, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		bonkSound.Play(_bonkTarget);
		if ((bool)screenBonkParticles)
		{
			screenBonkParticles.Play();
		}
		if ((bool)playerTarget && playerTarget.isLocal && !SemiFunc.Photosensitivity())
		{
			if ((bool)CameraGlitch.Instance)
			{
				CameraGlitch.Instance.PlayShort();
			}
			if ((bool)GameDirector.instance && (bool)GameDirector.instance.CameraShake)
			{
				GameDirector.instance.CameraShake.Shake(2f, 0.2f);
			}
			if ((bool)GameDirector.instance && (bool)GameDirector.instance.CameraImpact)
			{
				GameDirector.instance.CameraImpact.Shake(3f, 0.15f);
			}
		}
	}

	[PunRPC]
	private void WarnTellOffOnEmojiScreenRPC(bool _on, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			warnTellOffOnEmojiScreen = _on;
		}
	}

	[PunRPC]
	private void WarnTellOffAimFrozenRPC(bool _frozen, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			warnTellOffAimFrozen = _frozen;
		}
	}

	[PunRPC]
	private void ShakeSoundStartRPC(int _photonViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		Rigidbody target = null;
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if ((bool)item && (bool)item.photonView && item.photonView.ViewID == _photonViewID)
			{
				if ((bool)item.tumble)
				{
					target = item.tumble.rb;
				}
				break;
			}
		}
		ShakeSoundTargetSet(target);
	}

	private void ShakeSoundItemStart(PhysGrabObject _physGrabObject)
	{
		if (!_physGrabObject || !_physGrabObject.rb)
		{
			return;
		}
		if (SemiFunc.IsMultiplayer())
		{
			if ((bool)_physGrabObject.photonView && _physGrabObject.photonView.ViewID != 0)
			{
				photonView.RPC("ShakeSoundItemStartRPC", RpcTarget.All, _physGrabObject.photonView.ViewID);
			}
		}
		else
		{
			ShakeSoundTargetSet(_physGrabObject.rb);
		}
	}

	[PunRPC]
	private void ShakeSoundItemStartRPC(int _photonViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		PhotonView photonView = PhotonView.Find(_photonViewID);
		if ((bool)photonView)
		{
			PhysGrabObject component = photonView.GetComponent<PhysGrabObject>();
			if ((bool)component)
			{
				ShakeSoundTargetSet(component.rb);
			}
		}
	}

	private void ShakeSoundTargetSet(Rigidbody _target)
	{
		shakeSoundTarget = _target;
		shakeSoundActive = shakeSoundTarget != null;
		shakeSoundSampleReady = false;
		shakeSoundGoingUp = true;
		shakeSoundCooldown = 0f;
		shakeSoundPrevY = (shakeSoundTarget ? shakeSoundTarget.position.y : 0f);
		if ((bool)shakeSoundTarget)
		{
			shakePlayerSound.Play(shakeSoundTarget.position);
		}
	}

	[PunRPC]
	private void ShakeSoundEndRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			shakeSoundActive = false;
			shakeSoundTarget = null;
		}
	}

	private void ShakeSoundLocalLogic()
	{
		if (shakeSoundCooldown > 0f)
		{
			shakeSoundCooldown -= Time.deltaTime;
		}
		if (!shakeSoundActive)
		{
			return;
		}
		if (!shakeSoundTarget)
		{
			shakeSoundActive = false;
			shakeSoundTarget = null;
			return;
		}
		float y = shakeSoundTarget.position.y;
		float num = y - shakeSoundPrevY;
		if (shakeSoundSampleReady)
		{
			bool flag = num > 0f;
			if (Mathf.Abs(num) > 0.0001f && flag != shakeSoundGoingUp && shakeSoundCooldown <= 0f)
			{
				shakeSoundGoingUp = flag;
				shakeSoundCooldown = 0.05f;
				shakePlayerSound.Play(shakeSoundTarget.position);
			}
		}
		else
		{
			shakeSoundSampleReady = true;
		}
		shakeSoundPrevY = y;
	}

	[PunRPC]
	private void UpdateStateRPC(State _state, int _playerTargetViewID, int _itemTargetViewID, int _itemReactPlayerViewID, int _scanSeed, double _stateStartTime, int _discountAttempts, Vector2 _scanAim, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			if (currentState != _state)
			{
				OnLeavingStateVisualCleanup(currentState, _state);
			}
			networkPlayerTargetViewID = _playerTargetViewID;
			networkItemTargetViewID = _itemTargetViewID;
			networkItemReactPlayerViewID = _itemReactPlayerViewID;
			itemScanSeed = _scanSeed;
			itemScanAim = _scanAim;
			currentStateNetworkStartTime = _stateStartTime;
			itemDiscountAttempts = Mathf.Clamp(_discountAttempts, 0, 3);
			float num = (SemiFunc.IsMultiplayer() ? Mathf.Max(0f, (float)(PhotonNetwork.Time - _stateStartTime)) : 0f);
			currentStateEnterTime = Time.time - num;
			if (_state == State.Hurt)
			{
				sparks.Play();
				hurtSound.Play(base.transform.position);
				AudioClip audioClip = voiceBoxSoundClipsHurt[UnityEngine.Random.Range(0, voiceBoxSoundClipsHurt.Count)];
				AudioClip[] sounds = new AudioClip[1] { audioClip };
				voiceBoxSound.Sounds = sounds;
				voiceBoxSound.Play(VoiceBox.position);
				VoiceBoxSoundTime = Time.time;
			}
			if (_state == State.Shock)
			{
				shockWaveBuildUpSound.Play(base.transform.position);
			}
			if (_state == State.SeeRuckusPlayer || _state == State.SeeWarnPlayer)
			{
				seeRayTimer = 0f;
				seeRayIndex = 0;
			}
			bool num2 = InItemReactionFlow();
			bool flag = ItemReactionState(_state);
			if (num2 && !flag)
			{
				itemReactObject = null;
				itemReactPlayer = null;
				itemTarget = null;
				ItemMeleeReferencesClear();
				itemScanCurrentCollider = null;
				itemScanColliders.Clear();
			}
			currentState = _state;
			if (_state == State.ScanObject)
			{
				itemScanPresentationSeed = int.MinValue;
			}
			networkTargetRetryTimer = 0f;
			NetworkTargetsResolveTick();
		}
	}

	private void ForceClearGrabBeamOverride(bool _playRelease)
	{
		if (grabBeamOverrideActive & _playRelease)
		{
			Vector3 pos = ((grabBeamOverrideTarget != Vector3.zero) ? grabBeamOverrideTarget : gunTipBigTransform.position);
			PlayReleaseSoundOnce(pos);
		}
		grabBeamOverrideTimer = 0f;
		grabBeamOverrideActive = false;
		grabBeamOverrideTarget = Vector3.zero;
		grabBeamReleaseSoundPlayed = false;
	}

	[PunRPC]
	private void UpdatePlayerTargetRPC(int _photonViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if (item.photonView.ViewID == _photonViewID)
			{
				playerTarget = item;
				break;
			}
		}
	}

	[PunRPC]
	private void WakeUpRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && !InRuckusFlow() && !InItemReactionFlow())
		{
			ExcusePendingWarningsOnWake();
			skipPendingRuckusOnNextObserve = true;
			UpdateState(State.WakeUp);
			powerOn.Play(base.transform.position);
			onOffSwitchTurningOff = false;
			onOffSwitchEval = 0f;
			onOffSwitchActive = true;
			onOffSwitchEmissionTarget = onOffSwitchEmissionColor;
			onOffSwitchSoundOn.Play(OnOffSwitch.transform.position);
			onOffSwitchLight.SetActive(value: true);
			GameDirector.instance.CameraShake.ShakeDistance(2f, 3f, 10f, base.transform.position, 0.4f);
			GameDirector.instance.CameraImpact.ShakeDistance(1f, 3f, 10f, base.transform.position, 0.1f);
		}
	}

	[PunRPC]
	private void SleepRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && !InRuckusFlow() && !InItemReactionFlow())
		{
			ClampRuckusScoresForSleep();
			UpdateState(State.Sleeping);
			powerDown.Play(base.transform.position);
			onOffSwitchTurningOff = true;
			onOffSwitchEval = 0f;
			onOffSwitchActive = true;
			onOffSwitchEmissionTarget = onOffSwitchEmissionColor * 0.1f;
			onOffSwitchSoundOff.Play(OnOffSwitch.transform.position);
			onOffSwitchLight.SetActive(value: false);
			rotationTargetY = Quaternion.identity;
			rotationTargetX = Quaternion.identity;
			if (voiceBoxSource.isPlaying)
			{
				voiceBoxSource.Stop();
			}
			GameDirector.instance.CameraShake.ShakeDistance(2f, 3f, 10f, base.transform.position, 0.4f);
			GameDirector.instance.CameraImpact.ShakeDistance(1f, 3f, 10f, base.transform.position, 0.1f);
		}
	}

	[PunRPC]
	private void SetSkullActiveRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			skeletonSkull.SetActive(value: true);
		}
	}

	[PunRPC]
	private void InstantiateShockWaveRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			UnityEngine.Object.Instantiate(shockWave, awakeCollider.transform.position, Quaternion.identity);
		}
	}

	private void ActivateSleepCollider()
	{
		if (!sleepColliderActive)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("UpdateSleepColliderRPC", RpcTarget.All);
			}
			else
			{
				UpdateSleepColliderRPC();
			}
		}
	}

	[PunRPC]
	private void UpdateSleepColliderRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			awakeCollider.enabled = false;
			sleepColliderActive = true;
			sleepCollider.enabled = true;
			detectionSphere.position = sleepCollider.transform.position;
		}
	}

	private void ActivateAwakeCollider()
	{
		if (sleepColliderActive)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("UpdateAwakeColliderRPC", RpcTarget.All);
			}
			else
			{
				UpdateAwakeColliderRPC();
			}
		}
	}

	[PunRPC]
	private void UpdateAwakeColliderRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			sleepColliderActive = false;
			sleepCollider.enabled = false;
			awakeCollider.enabled = true;
			detectionSphere.position = awakeCollider.transform.position;
		}
	}
}
