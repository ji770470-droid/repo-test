using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

[ExecuteAlways]
[DefaultExecutionOrder(105)]
[DisallowMultipleComponent]
[RequireComponent(typeof(SkinnedMeshRenderer))]
public class SemiTentacle : MonoBehaviour
{
	public enum MotionType
	{
		Impulse = 0,
		Curl = 1,
		Wave = 2
	}

	public enum ExtensionState
	{
		Free = 0,
		Shoot = 1,
		Whip = 2,
		Attached = 3,
		Release = 4,
		Retract = 5,
		Retracted = 6
	}

	private enum WhipMotion
	{
		Linear = 0,
		Crack = 1
	}

	private enum PlayerCameraWrapState
	{
		Waiting = 0,
		Active = 1
	}

	[Serializable]
	public class MotionPreset
	{
		public string name = "Motion";

		public MotionType type;

		[Tooltip("impulse speed, curl amount or wave push.. depends on the motion type")]
		public float strength = 1f;

		public float duration = 1f;

		[Tooltip("how many wiggles per second for wave motions")]
		public float frequency = 4f;

		[Tooltip("how many waves fit from root to tip")]
		public float spatialWaves = 1.5f;

		[Tooltip("how many turns the coil gets for curl motions")]
		public float curlTurns = 1.25f;

		[Range(0f, 1f)]
		[Tooltip("how hard a curl motion pulls the tentacle into its coil")]
		public float shapeStiffness = 0.7f;

		[Tooltip("local direction for the impulse, the wave sway or the curl axis")]
		public Vector3 localDirection = Vector3.right;

		[Tooltip("how strong the motion is from root to tip")]
		public AnimationCurve alongTentacle = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

		[Tooltip("strength over the whole curl or wave motion")]
		public AnimationCurve envelope = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.12f, 1f), new Keyframe(0.72f, 1f), new Keyframe(1f, 0f));
	}

	private class ActiveMotion
	{
		public MotionPreset preset;

		public float age;
	}

	private class CurlMotionPose
	{
		public Vector3[] targets;

		public float[] weights;
	}

	public Transform attachPoint;

	[Range(0f, 1f)]
	[Tooltip("0 keeps all of the authored slack and 1 pulls the tentacle tight between both points")]
	public float tension = 0.5f;

	[Tooltip("main speed for shooting out and springing back in")]
	public float grabSpeed = 30f;

	[Range(0f, 1f)]
	public float grabDamping = 0.72f;

	[Tooltip("bone length the tentacle keeps while shot out, extra bones get added for long grabs and removed once it springs back, 0 keeps the authored bone count")]
	public float grabBoneLength = 0.3f;

	public float physObjectAttachDistance = 0.12f;

	[Range(0f, 0.15f)]
	public float grabLaunchWaveStrength = 0.075f;

	public float grabLaunchWaveFrequency = 10f;

	[Range(0.5f, 8f)]
	public float grabLaunchSpatialWaves = 2.25f;

	[Range(0.05f, 1f)]
	public float grabLaunchWaveStraighten = 0.7f;

	public float grabLaunchWaveBlendSpeed = 5f;

	[Range(0f, 1f)]
	[Tooltip("how much of the grabbed rigidbody gets covered")]
	public float wrapAmount = 1f;

	[Tooltip("how fast the cocoon wraps around the grabbed rigidbody")]
	public float wrapSpeed = 4f;

	public float physObjectWrapSpeedMultiplier = 4f;

	[Tooltip("how fast the cocoon lets go before the real tongue springs back")]
	public float unwrapSpeed = 2.5f;

	public Color wrapColor = Color.white;

	public float wrapThicknessScale = 1.05f;

	public float wrapPadding = 0.006f;

	[Tooltip("props also sample their collider shapes so the wrap hugs the real silhouette instead of renderer bounds")]
	public bool wrapColliderShapes = true;

	[Tooltip("quietly prepares the wrap outline of every valuable in the level on the build thread so a first grab only pays for the strand")]
	public bool wrapPrewarmValuables = true;

	[Range(0.55f, 0.95f)]
	public float wrapSpacing = 0.72f;

	[Tooltip("maximum wrapping strand length... the full target span stays prioritized and 0 means unlimited")]
	public float wrapMaxLength = 18f;

	[Range(4f, 16f)]
	public int wrapSegmentsPerTurn = 8;

	[Range(3f, 8f)]
	public int wrapRadialSegments = 5;

	[Range(0f, 0.05f)]
	public float wrapWobble = 0.006f;

	[Range(0f, 1f)]
	public float wrapRandomness = 0.55f;

	[Range(0f, 1f)]
	[Tooltip("blends the winding toward random ball-of-yarn passes on compact targets, elongated targets stay mostly coiled")]
	public float wrapYarn = 1f;

	[Range(0.001f, 0.2f)]
	public float wrapEdgeWidth = 0.04f;

	public float wrapLowPassPadding = 0.08f;

	[Range(0f, 1f)]
	[Tooltip("how much the cocoon follows the rig sideways, outward bulges always push out fully so meshes never poke through")]
	public float wrapDeformAmount = 0.45f;

	[Range(0f, 1f)]
	[Tooltip("maximum rig bulge compared to the actor size")]
	public float wrapDeformLimit = 0.3f;

	[Range(4f, 8f)]
	public int wrapBoneCount = 8;

	[Range(0f, 1f)]
	[Tooltip("how much of the caught local player's camera gets covered")]
	public float cameraWrapCoverage = 1f;

	[Range(4f, 24f)]
	public int cameraWrapTentacleCount = 12;

	[Range(8f, 32f)]
	public int cameraWrapSegments = 20;

	[Range(3f, 8f)]
	public int cameraWrapRadialSegments = 6;

	[Range(0.04f, 0.3f)]
	public float cameraWrapDepth = 0.12f;

	[Range(0f, 0.5f)]
	public float cameraWrapWave = 0.12f;

	[Range(1f, 8f)]
	public float cameraWrapTransitionWaveMultiplier = 4.5f;

	public float cameraWrapTransitionWaveSpeed = 18f;

	public float cameraWrapTransitionWaveBlendSpeed = 8f;

	[Range(0f, 0.8f)]
	public float cameraWrapCenterGapWidth = 0.084f;

	[Range(0f, 0.8f)]
	public float cameraWrapCenterGapHeight = 0.096f;

	public float cameraWrapShadowSize = 6f;

	public Color cameraWrapLightColor = new Color(1f, 0.3f, 0.38f, 1f);

	public float cameraWrapLightIntensity = 0.45f;

	public float cameraWrapLightRange = 0.75f;

	public Sound cocoonIntroSound = new Sound();

	public Sound cocoonLoopSound = new Sound();

	public Sound cocoonOutroSound = new Sound();

	public float cocoonLoopFadeInSpeed = 5f;

	public float cocoonLoopFadeOutSpeed = 5f;

	[Tooltip("how many simulated sections are generated per meter")]
	public float resolution = 12f;

	[Tooltip("length from the attachment point to where the rounded tip starts")]
	public float length = 1.15f;

	public float radius = 0.045f;

	public int radialSegments = 8;

	[Tooltip("extra rings for the rounded tip")]
	public int roundedTipSegments = 4;

	[Tooltip("which way the tentacle points at rest, in this transform's local space")]
	public Vector3 initialLocalDirection = Vector3.forward;

	public AnimationCurve radiusAlongLength = AnimationCurve.Linear(0f, 1f, 1f, 1f);

	public Material material;

	[Tooltip("metres along the tentacle for each texture repeat ... 0 stretches it once from root to tip")]
	public float textureRepeatLength;

	public Color shadowColor = new Color(0.14f, 0.04f, 0.22f, 1f);

	[Tooltip("keep posing when no camera sees it ... world collisions still simulate inside the fog distance")]
	public bool simulateWhenOffscreen = true;

	public float fogCullingMargin = 5f;

	public ShadowCastingMode shadowCasting = ShadowCastingMode.On;

	public bool receiveShadows = true;

	[Tooltip("world space pull.. ignores the attachment rotation on purpose so dangly bits always fall straight down")]
	public Vector3 gravity = new Vector3(0f, -16f, 0f);

	[Range(0f, 1f)]
	[Tooltip("how much speed it keeps each 60 hz step")]
	public float velocityDamping = 0.985f;

	[Range(0f, 1f)]
	[Tooltip("how strongly it tries to straighten ... low stays floppy, high feels firm")]
	public float bendStiffness = 0.08f;

	[Tooltip("smallest bend radius in metres ... bigger makes wider curves, 0 lets it fold freely")]
	public float minimumBendRadius = 0.2f;

	[Range(0f, 1f)]
	[Tooltip("how hard the base sticks out along initial local direction")]
	public float rootDirectionStiffness = 0.28f;

	[Range(0f, 6f)]
	[Tooltip("extra short bones that blend the stiff attachment into the floppy tentacle")]
	public int rootTransitionBones = 3;

	[Range(0.15f, 1f)]
	[Tooltip("length of the first base bone compared to a normal one")]
	public float rootTransitionBoneScale = 0.35f;

	public int constraintIterations = 8;

	public float simulationRate = 60f;

	public int maxSubsteps = 4;

	[Tooltip("if the attachment jumps further than this it counts as a teleport and the whole shape comes along")]
	public float teleportDistance = 2f;

	public bool collideWithWorld;

	[Tooltip("cheap ray contacts.. skips the points when no walls or floors are close")]
	public bool collisionLight;

	public LayerMask collisionLightLayers = 1;

	[Range(0f, 2f)]
	[Tooltip("how slidey it is.. 0 is ice, 1 grips on slopes up to 45 degrees, 2 barely slides at all")]
	public float collisionLightFriction = 0.6f;

	public LayerMask collisionLayers = -1;

	[Tooltip("hierarchy the collision checks ignore.. leave empty to use the closest parent rigidbody or just this tentacle")]
	public Transform collisionIgnoreRoot;

	[Range(0.1f, 1.5f)]
	public float collisionRadiusScale = 0.75f;

	[Range(0f, 1f)]
	public float collisionFriction = 0.35f;

	public List<MotionPreset> motions = new List<MotionPreset>
	{
		new MotionPreset
		{
			name = "Flick",
			type = MotionType.Impulse,
			strength = 2.2f,
			localDirection = new Vector3(1f, 0.15f, 0.2f)
		},
		new MotionPreset
		{
			name = "Curl",
			type = MotionType.Curl,
			strength = 1f,
			duration = 1.2f,
			curlTurns = 1.25f,
			shapeStiffness = 0.72f,
			localDirection = Vector3.right
		},
		new MotionPreset
		{
			name = "Wave",
			type = MotionType.Wave,
			strength = 32f,
			duration = 1.35f,
			frequency = 4f,
			spatialWaves = 1.5f,
			localDirection = Vector3.right
		}
	};

	private const int RenderSubdivisions = 2;

	private SkinnedMeshRenderer skinnedRenderer;

	private Mesh generatedMesh;

	private Transform[] generatedBones;

	private readonly List<Vector3> meshVertices = new List<Vector3>();

	private readonly List<Vector3> meshNormals = new List<Vector3>();

	private readonly List<Vector2> meshUVs = new List<Vector2>();

	private readonly List<BoneWeight> meshWeights = new List<BoneWeight>();

	private readonly List<int> meshTriangles = new List<int>();

	private readonly List<float> meshRingDistances = new List<float>();

	private readonly List<float> meshRingRadii = new List<float>();

	private readonly List<float> meshRingNormalZ = new List<float>();

	private BoneWeight[] meshBoneWeights;

	private Matrix4x4[] meshBindPoses;

	private Vector3[] positions;

	private Vector3[] previousPositions;

	private Vector3[] stepStartPositions;

	private Vector3[] collisionContactNormals;

	private Vector3[] renderPreviousPositions;

	private Vector3[] renderedPositions;

	private Vector3[] renderTangents;

	private float[] renderSegmentLengths;

	private Vector3[] renderSamplePositions;

	private Vector3[] renderSampleTangents;

	private Vector3[] transportedUps;

	private float[] boneAlongCache;

	private float[] solverSegmentLengths;

	private float[] solverBendWeights;

	private float[] solverBendAngles;

	private float[] solverBendCosines;

	private float solverCachedLength = -1f;

	private float solverCachedBendRadius = -1f;

	private float[] solverRootStiffness;

	private readonly List<ActiveMotion> activeMotions = new List<ActiveMotion>();

	private readonly List<CurlMotionPose> curlMotionPoses = new List<CurlMotionPose>();

	private int curlMotionPoseCount;

	private RaycastHit[] collisionHits = new RaycastHit[12];

	private Collider[] collisionOverlaps = new Collider[16];

	private Bounds[] collisionBounds = new Bounds[16];

	private SphereCollider collisionProbe;

	private Transform collisionOwnerRoot;

	private static SphereCollider sharedCollisionProbe;

	private static int collisionProbeUsers;

	private readonly Collider[] grabPlayerReachHits = new Collider[32];

	private readonly List<Collider> grabColliders = new List<Collider>();

	private readonly SpringVector3 grabSpring = new SpringVector3();

	private static readonly int ShadowColorID = Shader.PropertyToID("_TongueShadowColor");

	private Material tongueMaterial;

	private Material tongueMaterialSource;

	private SemiTentacleCocoon cocoon;

	private Transform grabPoint;

	private Rigidbody grabRigidbody;

	private Rigidbody releaseRigidbody;

	private PlayerAvatar grabPlayerAvatar;

	private Transform grabAnchorTransform;

	private Collider grabAnchorCollider;

	private Vector3 grabAnchorLocalPosition;

	private int grabAnchorVersion;

	private Vector3 grabPlayerReachPreviousLocalPosition;

	private Vector3 grabRestTipNormalized;

	private bool grabPlayerReached;

	private bool grabPlayerReachTracked;

	private ExtensionState extensionState;

	private float grabTightenTimer;

	private float grabOverrideTimer;

	private int grabOverrideFrame = -1;

	private float slackLengthOverride;

	private float slackLengthOverrideTimer;

	private Rigidbody cocoonPrewarmRigidbody;

	private float cocoonPrewarmTimer;

	private int cocoonPrewarmValuableIndex;

	private bool cocoonPrewarmValuablesDone;

	private Vector3 attachedWaveOffset;

	private float attachedWaveProgress;

	private float attachedWaveOverrideTimer;

	private float whipTimer;

	private float whipElapsedOverride;

	private int whipElapsedOverrideFrame = -1;

	private float whipDuration;

	private Vector3 whipStartPosition;

	private WhipMotion whipMotion;

	private Vector3 whipControlPosition;

	private Vector3 whipLoopDirection;

	private float whipCrackDistance;

	private float retractTimer;

	private Vector3 retractAnchorPosition;

	private Quaternion retractAnchorRotation;

	private float retractedTimer;

	private float grabLaunchWaveAmount;

	private float grabLaunchWaveTime;

	private float grabLaunchWaveStartDistance;

	private float grabWrapAmount;

	private float grabWrapSpeed;

	private bool grabWrapAllowed;

	private float cocoonLoopOverrideTimer;

	private int cocoonLoopOverrideFrame = -1;

	private PlayerAvatar cocoonLoopPlayer;

	private AudioSource cocoonLoopRuntimeSource;

	private SemiTentacleCocoon detachedCocoon;

	private PlayerAvatar playerCameraWrapPlayer;

	private float playerCameraWrapTimer;

	private PlayerCameraWrapState playerCameraWrapState;

	private Vector3 lastAnchorPosition;

	private Vector3 frameAnchorPosition;

	private Quaternion frameAnchorRotation;

	private Vector3 frameAttachmentPosition;

	private bool frameHasAttachment;

	private float simulationAccumulator;

	private bool simulationReady;

	private bool fogCullingActive;

	private bool fogCullingRendererForceRenderingOff;

	private bool rebuildRequested = true;

	private int builtConfigurationHash;

	private int builtSegmentCount;

	private int dynamicBodySegments;

	private float builtLength;

	internal int CocoonBuildAnchorVersion => grabAnchorVersion;

	internal Vector3 CocoonBuildGrabPosition => GrabAnchorPosition();

	internal event Action<PlayerAvatar> PlayerReached;

	private void Awake()
	{
		if (Application.isPlaying)
		{
			EnemySnatcherVisuals componentInParent = GetComponentInParent<EnemySnatcherVisuals>(includeInactive: true);
			if ((bool)componentInParent && (bool)componentInParent.tongue && !(componentInParent.tongue == this) && (bool)GetComponentInParent<BotSystemSpringPoseAnimatorPose>(includeInactive: true))
			{
				base.enabled = false;
			}
		}
	}

	private void OnEnable()
	{
		CollisionOwnerCache();
		EnsureRenderer();
		Rebuild(_preserveMotion: false);
	}

	private void OnTransformParentChanged()
	{
		CollisionOwnerCache();
	}

	private void OnDisable()
	{
		FogCullingSet(_culled: false);
		CocoonAudioLoopStop();
		releaseRigidbody = grabRigidbody;
		CocoonReleaseForDisable();
		PlayerCameraWrapReset();
		grabPoint = null;
		grabRigidbody = null;
		grabPlayerAvatar = null;
		grabWrapAllowed = false;
		grabOverrideTimer = 0f;
		grabOverrideFrame = -1;
		OverrideSlackLengthReset();
		OverrideAttachedWaveReset();
		CocoonPrewarmReset();
		grabRestTipNormalized = Vector3.zero;
		grabSpring.lastPosition = base.transform.position;
		grabSpring.springVelocity = Vector3.zero;
		whipTimer = 0f;
		whipElapsedOverrideFrame = -1;
		retractTimer = 0f;
		retractedTimer = 0f;
		activeMotions.Clear();
		GrabAnchorReset();
		ExtensionStateSet(ExtensionState.Free);
		GrabLaunchWaveReset();
		PlayerGrabReachReset();
		DestroyGeneratedObjects();
		CollisionProbeDestroy();
		TongueMaterialReset();
		simulationReady = false;
	}

	private void OnDestroy()
	{
		PlayerCameraWrapReset();
		CollisionProbeDestroy();
		DestroyCocoon();
		if ((bool)detachedCocoon)
		{
			GameObject obj = detachedCocoon.gameObject;
			detachedCocoon.Dispose();
			detachedCocoon = null;
			if (Application.isPlaying)
			{
				UnityEngine.Object.Destroy(obj);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate(obj);
			}
		}
	}

	private void Update()
	{
		if (!Application.isPlaying)
		{
			if (rebuildRequested || generatedMesh == null || builtConfigurationHash != ConfigurationHash())
			{
				Rebuild(_preserveMotion: false);
			}
			SetRestPose();
			Array.Copy(positions, previousPositions, positions.Length);
			Array.Copy(positions, stepStartPositions, positions.Length);
			Array.Copy(positions, renderPreviousPositions, positions.Length);
			lastAnchorPosition = base.transform.position;
			UpdateBoneTransforms();
		}
	}

	private void LateUpdate()
	{
		if (!Application.isPlaying)
		{
			return;
		}
		OverrideSlackLengthTick();
		OverrideAttachedWaveTick();
		CocoonPrewarmTick();
		DynamicResolutionTick();
		if (rebuildRequested || generatedMesh == null || builtConfigurationHash != ConfigurationHash())
		{
			Rebuild(_preserveMotion: true);
		}
		if (!simulationReady)
		{
			InitializeSimulation();
		}
		Vector3 vector = base.transform.position - lastAnchorPosition;
		float num = teleportDistance * teleportDistance;
		bool num2 = vector.sqrMagnitude > num;
		if (num2)
		{
			CarryWithAnchor(_alwaysCarry: false);
		}
		ExtensionStateMachine();
		PlayerCameraWrapTick();
		if (num2)
		{
			bool flag = HasAttachment();
			Vector3 position = base.transform.position;
			Quaternion rotation = base.transform.rotation;
			Vector3 attachmentPosition = (flag ? AttachmentPosition() : CurrentTipPosition());
			SimulationRecover(position, rotation, flag, attachmentPosition);
		}
		bool flag2 = FogSpanVisible();
		if (fogCullingActive & flag2)
		{
			bool flag3 = HasAttachment();
			Vector3 attachmentPosition2 = (flag3 ? AttachmentPosition() : CurrentTipPosition());
			SimulationRecover(base.transform.position, base.transform.rotation, flag3, attachmentPosition2);
		}
		FogCullingSet(!flag2);
		bool flag4 = simulateWhenOffscreen || !skinnedRenderer || skinnedRenderer.isVisible;
		if (!flag2 || (!flag4 && !collideWithWorld))
		{
			if (!flag2)
			{
				AdvanceMotions(Time.deltaTime);
				simulationAccumulator = 0f;
			}
			CarryWithAnchor(_alwaysCarry: true);
			PinAttachment();
			FrameAnchorsCapture();
			if (flag2)
			{
				RendererBoundsUpdate();
			}
		}
		else
		{
			CarryWithAnchor(_alwaysCarry: false);
			SimulateFrame();
			PinAttachment();
			if (flag4)
			{
				UpdateBoneTransforms(_interpolateSimulation: true);
			}
			RendererBoundsUpdate();
		}
	}

	private void RendererBoundsUpdate()
	{
		if (!skinnedRenderer)
		{
			return;
		}
		Bounds localBounds = new Bounds(Vector3.zero, Vector3.zero);
		Matrix4x4 worldToLocalMatrix = base.transform.worldToLocalMatrix;
		if (positions != null)
		{
			Vector3[] array = positions;
			foreach (Vector3 vector in array)
			{
				if (VectorFinite(vector))
				{
					localBounds.Encapsulate(worldToLocalMatrix.MultiplyPoint3x4(vector));
				}
			}
		}
		Vector3 vector2 = (HasAttachment() ? AttachmentPosition() : CurrentTipPosition());
		if (VectorFinite(vector2))
		{
			localBounds.Encapsulate(worldToLocalMatrix.MultiplyPoint3x4(vector2));
		}
		if ((bool)grabPoint)
		{
			Vector3 vector3 = GrabAnchorPosition();
			if (VectorFinite(vector3))
			{
				localBounds.Encapsulate(worldToLocalMatrix.MultiplyPoint3x4(vector3));
			}
		}
		localBounds.Expand(Mathf.Max(0.05f, radius * 6f));
		skinnedRenderer.localBounds = localBounds;
	}

	private bool FogSpanVisible()
	{
		Camera camera = (((bool)GameDirector.instance && (bool)GameDirector.instance.MainCamera) ? GameDirector.instance.MainCamera : Camera.main);
		if (!camera)
		{
			return true;
		}
		float num = ((RenderSettings.fogEndDistance > 0f) ? RenderSettings.fogEndDistance : camera.farClipPlane);
		float num2 = Mathf.Max(0f, fogCullingMargin);
		float num3 = Mathf.Max(0.01f, num) + num2;
		float num4 = (fogCullingActive ? (num3 - Mathf.Min(num2, 2f)) : num3);
		float num5 = num4 * num4;
		Vector3 position = camera.transform.position;
		Vector3 vector = base.transform.position;
		if (!VectorFinite(position) || !VectorFinite(vector))
		{
			return true;
		}
		if ((position - vector).sqrMagnitude <= num5)
		{
			return true;
		}
		if (positions != null && positions.Length != 0)
		{
			for (int i = 0; i < positions.Length; i++)
			{
				Vector3 vector2 = positions[i];
				if (!VectorFinite(vector2))
				{
					return true;
				}
				if (PointSegmentDistanceSqr(position, vector, vector2) <= num5)
				{
					return true;
				}
				vector = vector2;
			}
		}
		Vector3 vector3 = (HasAttachment() ? AttachmentPosition() : CurrentTipPosition());
		if (!VectorFinite(vector3))
		{
			return true;
		}
		if (PointSegmentDistanceSqr(position, base.transform.position, vector3) <= num5)
		{
			return true;
		}
		if ((bool)grabPoint)
		{
			Vector3 vector4 = GrabAnchorPosition();
			if (!VectorFinite(vector4))
			{
				return true;
			}
			if (PointSegmentDistanceSqr(position, base.transform.position, vector4) <= num5)
			{
				return true;
			}
			if (PointSegmentDistanceSqr(position, vector3, vector4) <= num5)
			{
				return true;
			}
		}
		return false;
	}

	private float PointSegmentDistanceSqr(Vector3 _point, Vector3 _start, Vector3 _end)
	{
		Vector3 vector = _end - _start;
		float sqrMagnitude = vector.sqrMagnitude;
		if (sqrMagnitude <= 1E-06f)
		{
			return (_point - _start).sqrMagnitude;
		}
		float num = Mathf.Clamp01(Vector3.Dot(_point - _start, vector) / sqrMagnitude);
		Vector3 vector2 = _start + vector * num;
		return (_point - vector2).sqrMagnitude;
	}

	private void FogCullingSet(bool _culled)
	{
		if (_culled)
		{
			if (!fogCullingActive)
			{
				fogCullingActive = true;
				if ((bool)skinnedRenderer)
				{
					fogCullingRendererForceRenderingOff = skinnedRenderer.forceRenderingOff;
				}
			}
			if ((bool)skinnedRenderer)
			{
				skinnedRenderer.forceRenderingOff = true;
			}
		}
		else if (fogCullingActive)
		{
			fogCullingActive = false;
			if ((bool)skinnedRenderer)
			{
				skinnedRenderer.forceRenderingOff = fogCullingRendererForceRenderingOff;
			}
			fogCullingRendererForceRenderingOff = false;
		}
	}

	public void PlayMotion(string _motionName)
	{
		if (string.IsNullOrEmpty(_motionName))
		{
			return;
		}
		if (motions == null)
		{
			Debug.LogWarning("semi tentacle on " + base.name + " has no motion library set up", this);
			return;
		}
		MotionPreset _preset = motions.Find((MotionPreset _motion) => _motion != null && string.Equals(_motion.name, _motionName, StringComparison.OrdinalIgnoreCase));
		if (_preset == null)
		{
			Debug.LogWarning("semi tentacle on " + base.name + " has no motion called '" + _motionName + "'", this);
		}
		else if (_preset.type == MotionType.Impulse)
		{
			Vector3 direction = ((_preset.localDirection.sqrMagnitude > 0.0001f) ? _preset.localDirection.normalized : Vector3.right);
			AddImpulse(base.transform.TransformDirection(direction) * _preset.strength, _preset.alongTentacle);
		}
		else
		{
			activeMotions.RemoveAll((ActiveMotion _motion) => _motion.preset == _preset);
			activeMotions.Add(new ActiveMotion
			{
				preset = _preset,
				age = 0f
			});
		}
	}

	public void PlayCurl()
	{
		PlayMotion("Curl");
	}

	public void PlayWave()
	{
		PlayMotion("Wave");
	}

	public void PlayFlick()
	{
		PlayMotion("Flick");
	}

	public void AddImpulse(Vector3 _worldVelocity)
	{
		AddImpulse(_worldVelocity, null);
	}

	public void AddLocalImpulse(Vector3 _localVelocity)
	{
		AddImpulse(base.transform.TransformDirection(_localVelocity), null);
	}

	public void AddImpulseAt(float _normalizedPosition, Vector3 _worldVelocity, float _normalizedRadius = 0.2f)
	{
		if (!simulationReady)
		{
			InitializeSimulation();
		}
		float num = 1f / Mathf.Max(15f, simulationRate);
		float num2 = Mathf.Max(0.001f, _normalizedRadius);
		int num3 = DynamicPointCount();
		for (int i = 1; i < num3; i++)
		{
			float num4 = BoneAlong(i, builtSegmentCount);
			float num5 = Mathf.Clamp01(_normalizedPosition);
			float num6 = Mathf.Abs(num4 - num5);
			float num7 = Mathf.Clamp01(1f - num6 / num2);
			num7 = num7 * num7 * (3f - 2f * num7);
			Vector3 vector = _worldVelocity * (num7 * num);
			previousPositions[i] -= vector;
		}
	}

	public void StopMotions()
	{
		activeMotions.Clear();
	}

	public void StopMotion(string _motionName)
	{
		if (!string.IsNullOrEmpty(_motionName))
		{
			activeMotions.RemoveAll((ActiveMotion _motion) => _motion.preset != null && string.Equals(_motion.preset.name, _motionName, StringComparison.OrdinalIgnoreCase));
		}
	}

	public void SetLength(float _length)
	{
		length = Mathf.Max(0.05f, _length);
		Rebuild(_preserveMotion: true);
	}

	public void SetResolution(float _resolution)
	{
		resolution = Mathf.Max(0.1f, _resolution);
		Rebuild(_preserveMotion: true);
	}

	public void SetTension(float _tension)
	{
		tension = Mathf.Clamp01(_tension);
	}

	public void OverrideSlackLength(float _length, float _time = 0.1f)
	{
		if (float.IsFinite(_length) && float.IsFinite(_time))
		{
			slackLengthOverride = Mathf.Max(0f, _length);
			slackLengthOverrideTimer = Mathf.Max(0f, _time);
		}
	}

	private void OverrideSlackLengthTick()
	{
		if (slackLengthOverrideTimer <= 0f)
		{
			slackLengthOverride = 0f;
		}
		if (slackLengthOverrideTimer > 0f)
		{
			slackLengthOverrideTimer = Mathf.Max(0f, slackLengthOverrideTimer - Time.deltaTime);
		}
	}

	private void OverrideSlackLengthReset()
	{
		slackLengthOverride = 0f;
		slackLengthOverrideTimer = 0f;
	}

	public void CocoonPrewarm(PhysGrabObject _physGrabObject, float _time = 0.1f)
	{
		if ((bool)_physGrabObject && (bool)_physGrabObject.rb && float.IsFinite(_time))
		{
			cocoonPrewarmRigidbody = _physGrabObject.rb;
			cocoonPrewarmTimer = Mathf.Max(0f, _time);
		}
	}

	private void CocoonPrewarmTick()
	{
		if (cocoonPrewarmTimer <= 0f)
		{
			cocoonPrewarmRigidbody = null;
		}
		if (cocoonPrewarmTimer > 0f)
		{
			if (SemiFunc.PerSecond(20f, this))
			{
				CocoonPrewarmStart();
			}
			cocoonPrewarmTimer = Mathf.Max(0f, cocoonPrewarmTimer - Time.deltaTime);
		}
		if (cocoonPrewarmTimer <= 0f)
		{
			CocoonPrewarmValuablesTick();
		}
	}

	private void CocoonPrewarmValuablesTick()
	{
		if (!wrapPrewarmValuables || !wrapColliderShapes || cocoonPrewarmValuablesDone || (bool)grabRigidbody || extensionState == ExtensionState.Shoot || extensionState == ExtensionState.Whip || extensionState == ExtensionState.Attached || ((bool)cocoon && (cocoon.Preparing || cocoon.Prewarming || cocoon.CurrentState != SemiTentacleCocoon.State.Hidden)))
		{
			return;
		}
		ValuableDirector instance = ValuableDirector.instance;
		if (!instance || cocoonPrewarmValuableIndex >= instance.valuableList.Count)
		{
			cocoonPrewarmValuablesDone = true;
			return;
		}
		ValuableObject valuableObject = instance.valuableList[cocoonPrewarmValuableIndex];
		cocoonPrewarmValuableIndex++;
		if ((bool)valuableObject && (bool)valuableObject.physGrabObject && (bool)valuableObject.physGrabObject.rb)
		{
			Rigidbody rb = valuableObject.physGrabObject.rb;
			if (!SemiTentacleCocoon.ColliderWrapCached(rb, radius, wrapThicknessScale, wrapPadding))
			{
				EnsureCocoon();
				cocoon.Prewarm(rb);
			}
		}
	}

	private void CocoonPrewarmStart()
	{
		if ((bool)cocoonPrewarmRigidbody && wrapColliderShapes && !grabRigidbody && extensionState != ExtensionState.Shoot && extensionState != ExtensionState.Whip && extensionState != ExtensionState.Attached && (!cocoon || (!cocoon.Preparing && !cocoon.Prewarming && cocoon.CurrentState == SemiTentacleCocoon.State.Hidden)) && !SemiTentacleCocoon.ColliderWrapCached(cocoonPrewarmRigidbody, radius, wrapThicknessScale, wrapPadding))
		{
			EnsureCocoon();
			cocoon.Prewarm(cocoonPrewarmRigidbody);
		}
	}

	private void CocoonPrewarmReset()
	{
		cocoonPrewarmRigidbody = null;
		cocoonPrewarmTimer = 0f;
		cocoonPrewarmValuableIndex = 0;
		cocoonPrewarmValuablesDone = false;
	}

	public void OverrideAttachedWave(Vector3 _worldOffset, float _progress, float _time = 0.1f)
	{
		if (VectorFinite(_worldOffset) && float.IsFinite(_progress) && float.IsFinite(_time))
		{
			attachedWaveOffset = _worldOffset;
			attachedWaveProgress = Mathf.Clamp01(_progress);
			attachedWaveOverrideTimer = Mathf.Max(0f, _time);
		}
	}

	private void OverrideAttachedWaveTick()
	{
		if (attachedWaveOverrideTimer <= 0f)
		{
			OverrideAttachedWaveReset();
		}
		if (attachedWaveOverrideTimer > 0f)
		{
			attachedWaveOverrideTimer = Mathf.Max(0f, attachedWaveOverrideTimer - Time.deltaTime);
		}
	}

	public void OverrideAttachedWaveReset()
	{
		attachedWaveOffset = Vector3.zero;
		attachedWaveProgress = 0f;
		attachedWaveOverrideTimer = 0f;
	}

	public void SetGrabSpeed(float _grabSpeed)
	{
		grabSpeed = Mathf.Max(0.1f, _grabSpeed);
	}

	public void AttachToPoint(Transform _attachPoint)
	{
		if (Application.isPlaying && GrabLifecycleActive())
		{
			SpringIn();
			return;
		}
		DestroyCocoon();
		ExtensionStateSet(ExtensionState.Free);
		grabPoint = null;
		grabRigidbody = null;
		releaseRigidbody = null;
		grabPlayerAvatar = null;
		grabWrapAllowed = false;
		GrabAnchorReset();
		PlayerGrabReachReset();
		grabOverrideTimer = 0f;
		grabOverrideFrame = -1;
		grabSpring.springVelocity = Vector3.zero;
		GrabLaunchWaveReset();
		OverrideSlackLengthReset();
		attachPoint = _attachPoint;
		InitializeSimulation();
		UpdateBoneTransforms();
	}

	public void DetachFromPoint()
	{
		if (Application.isPlaying && GrabLifecycleActive())
		{
			SpringIn();
			return;
		}
		DestroyCocoon();
		ExtensionStateSet(ExtensionState.Free);
		grabPoint = null;
		grabRigidbody = null;
		releaseRigidbody = null;
		grabPlayerAvatar = null;
		grabWrapAllowed = false;
		GrabAnchorReset();
		PlayerGrabReachReset();
		grabOverrideTimer = 0f;
		grabOverrideFrame = -1;
		grabSpring.springVelocity = Vector3.zero;
		GrabLaunchWaveReset();
		OverrideSlackLengthReset();
		attachPoint = null;
		InitializeSimulation();
		UpdateBoneTransforms();
	}

	public void ShootToPoint(Transform _grabPoint, float _time = 0.1f)
	{
		ShootToPointTarget(_grabPoint, wrapAmount, wrapSpeed, _wrapAllowed: true, _time);
	}

	internal void ShootToPoint(Transform _grabPoint, bool _wrapAllowed, float _time = 0.1f)
	{
		ShootToPointTarget(_grabPoint, wrapAmount, wrapSpeed, _wrapAllowed, _time);
	}

	internal void WhipToPoint(Transform _grabPoint, float _duration, float _time = 0.1f)
	{
		ShootToPointTarget(_grabPoint, wrapAmount, wrapSpeed, _wrapAllowed: false, _time);
		if ((bool)_grabPoint && !(grabPoint != _grabPoint) && extensionState != ExtensionState.Whip && extensionState == ExtensionState.Shoot)
		{
			whipTimer = 0f;
			whipDuration = Mathf.Max(0.1f, _duration);
			whipStartPosition = grabSpring.lastPosition;
			ExtensionStateSet(ExtensionState.Whip);
		}
	}

	internal void CrackToPoint(Transform _grabPoint, float _duration, Vector3 _backswing, float _time = 0.1f)
	{
		if (!float.IsFinite(_duration) || !float.IsFinite(_time) || !VectorFinite(_backswing))
		{
			return;
		}
		ShootToPointTarget(_grabPoint, wrapAmount, wrapSpeed, _wrapAllowed: false, _time);
		if ((bool)_grabPoint && !(grabPoint != _grabPoint) && extensionState != ExtensionState.Whip && extensionState == ExtensionState.Shoot)
		{
			whipTimer = 0f;
			whipDuration = Mathf.Max(0.1f, _duration);
			whipStartPosition = grabSpring.lastPosition;
			Vector3 vector = (GrabAnchorPosition() - base.transform.position).normalized;
			if (vector.sqrMagnitude <= 0.0001f)
			{
				vector = base.transform.forward;
			}
			whipCrackDistance = Vector3.Distance(base.transform.position, GrabAnchorPosition());
			whipLoopDirection = Vector3.ProjectOnPlane(_backswing, vector).normalized;
			if (whipLoopDirection.sqrMagnitude <= 0.0001f)
			{
				whipLoopDirection = StableLocalUp(vector);
			}
			Vector3 normalized = (whipLoopDirection - vector * 0.45f).normalized;
			float num = Mathf.Clamp(whipCrackDistance * 0.3f, 0.2f, 1.5f);
			whipControlPosition = whipStartPosition + normalized * num;
			whipMotion = WhipMotion.Crack;
			ExtensionStateSet(ExtensionState.Whip);
		}
	}

	internal bool CrackPathTryGet(Transform _grabPoint, out SemiTentacleCrackState _path)
	{
		_path = default;
		if (!_grabPoint || grabPoint != _grabPoint || extensionState != ExtensionState.Whip || whipMotion != WhipMotion.Crack)
		{
			return false;
		}
		_path = new SemiTentacleCrackState
		{
			start = whipStartPosition,
			control = whipControlPosition,
			loopDirection = whipLoopDirection,
			distance = whipCrackDistance,
			duration = whipDuration
		};
		return true;
	}

	internal void NetworkCrackToPoint(Transform _grabPoint, SemiTentacleCrackState _path, float _elapsed)
	{
		if (float.IsFinite(_elapsed) && !(_path.duration < 0.1f))
		{
			ShootToPointTarget(_grabPoint, wrapAmount, wrapSpeed, _wrapAllowed: false, 0.1f);
			if ((bool)_grabPoint && !(grabPoint != _grabPoint) && (extensionState == ExtensionState.Shoot || extensionState == ExtensionState.Whip))
			{
				whipStartPosition = _path.start;
				whipControlPosition = _path.control;
				whipLoopDirection = _path.loopDirection;
				whipCrackDistance = _path.distance;
				whipDuration = _path.duration;
				whipMotion = WhipMotion.Crack;
				whipElapsedOverride = Mathf.Clamp(_elapsed, 0f, whipDuration);
				whipElapsedOverrideFrame = Time.frameCount;
				ExtensionStateSet(ExtensionState.Whip);
			}
		}
	}

	internal bool CrackReachedPoint(Transform _grabPoint)
	{
		if ((bool)_grabPoint && grabPoint == _grabPoint && extensionState == ExtensionState.Whip && whipMotion == WhipMotion.Crack && whipTimer >= whipDuration)
		{
			return (TipPositionGet() - GrabAnchorPosition()).sqrMagnitude <= 0.0004f;
		}
		return false;
	}

	internal Vector3 TipPositionGet()
	{
		if (extensionState != ExtensionState.Whip)
		{
			return CurrentTipPosition();
		}
		return grabSpring.lastPosition;
	}

	internal Vector3 MiddlePositionGet()
	{
		if (renderSamplePositions == null || renderSamplePositions.Length < 2)
		{
			return base.transform.position;
		}
		float num = (float)(renderSamplePositions.Length - 1) * 0.5f;
		int num2 = Mathf.FloorToInt(num);
		return Vector3.Lerp(renderSamplePositions[num2], renderSamplePositions[num2 + 1], num - (float)num2);
	}

	public void ShootToPoint(Transform _grabPoint, float _wrapAmount, float _wrapSpeed, float _time = 0.1f)
	{
		ShootToPointTarget(_grabPoint, _wrapAmount, _wrapSpeed, _wrapAllowed: true, _time);
	}

	private void ShootToPointTarget(Transform _grabPoint, float _wrapAmount, float _wrapSpeed, bool _wrapAllowed, float _time)
	{
		if (!_grabPoint)
		{
			SpringIn();
			return;
		}
		bool flag = grabPoint == _grabPoint;
		PlayerAvatar playerAvatar = (flag ? grabPlayerAvatar : GrabPlayerAvatar(_grabPoint));
		Rigidbody rigidbody = (playerAvatar ? PlayerGrabRigidbody(playerAvatar) : ((!flag || !grabRigidbody) ? GrabRigidbody(_grabPoint) : grabRigidbody));
		ShootToTarget(_grabPoint, rigidbody, playerAvatar, _wrapAmount, _wrapSpeed, _wrapAllowed, _time);
	}

	public void ShootToPhysObject(PhysGrabObject _physGrabObject, float _time = 0.1f)
	{
		if (!_physGrabObject || !_physGrabObject.rb)
		{
			SpringIn();
		}
		else
		{
			ShootToTarget(_physGrabObject.transform, _physGrabObject.rb, null, wrapAmount, wrapSpeed * Mathf.Max(1f, physObjectWrapSpeedMultiplier), _wrapAllowed: true, _time);
		}
	}

	private void ShootToTarget(Transform _grabPoint, Rigidbody _rigidbody, PlayerAvatar _playerAvatar, float _wrapAmount, float _wrapSpeed, bool _wrapAllowed, float _time)
	{
		grabOverrideTimer = Mathf.Max(0.1f, _time);
		grabOverrideFrame = Time.frameCount;
		if ((bool)detachedCocoon)
		{
			SpringIn();
			return;
		}
		float num = Mathf.Clamp01(_wrapAmount);
		float num2 = Mathf.Max(0.01f, _wrapSpeed);
		bool flag = !Mathf.Approximately(grabWrapAmount, num) || !Mathf.Approximately(grabWrapSpeed, num2);
		bool num3 = grabPoint == _grabPoint;
		bool flag2 = grabPlayerAvatar == _playerAvatar;
		bool flag3 = (num3 & flag2) && grabRigidbody == _rigidbody;
		bool flag4 = extensionState == ExtensionState.Whip && !flag3;
		if (flag3 && (bool)_playerAvatar && PlayerGrabReady(_playerAvatar, _rigidbody) && !GrabAnchorValid(_rigidbody))
		{
			GrabAnchorSet(_grabPoint, _rigidbody);
		}
		bool flag5 = flag3 && GrabAnchorReady(_rigidbody, _playerAvatar);
		if (!flag3 && GrabLifecycleActive() && !flag4)
		{
			SpringIn();
			return;
		}
		if (flag3 && !flag5 && extensionState != ExtensionState.Whip)
		{
			if (!_playerAvatar)
			{
				SpringIn();
			}
			return;
		}
		grabWrapAmount = num;
		grabWrapSpeed = num2;
		grabWrapAllowed = _wrapAllowed || ((bool)cocoon && !cocoon.Released);
		grabPlayerAvatar = _playerAvatar;
		if (!flag3)
		{
			releaseRigidbody = null;
			PlayerGrabReachReset();
		}
		if (!flag3)
		{
			GrabAnchorSet(_grabPoint, _rigidbody);
		}
		grabRigidbody = _rigidbody;
		if ((bool)_rigidbody && grabWrapAllowed)
		{
			EnsureCocoon();
			if (!flag5 || !cocoon.PreparedFor(_rigidbody))
			{
				if (flag5)
				{
					cocoon.Prepare(_rigidbody, GrabAnchorPosition());
				}
				else
				{
					cocoon.PrepareNewGrab(_rigidbody, GrabAnchorPosition());
				}
			}
			if (flag5 && extensionState == ExtensionState.Attached && (flag || cocoon.CurrentState == SemiTentacleCocoon.State.Hidden))
			{
				cocoon.BeginWrap(grabWrapAmount, grabWrapSpeed);
			}
		}
		else if ((bool)cocoon && (!_rigidbody || cocoon.Preparing))
		{
			DestroyCocoon();
		}
		if ((!flag5 && (!flag3 || extensionState != ExtensionState.Whip)) || (extensionState != ExtensionState.Shoot && extensionState != ExtensionState.Whip && extensionState != ExtensionState.Attached))
		{
			if (extensionState == ExtensionState.Free)
			{
				GrabRestTipCapture();
				grabSpring.springVelocity = Vector3.zero;
			}
			grabSpring.lastPosition = CurrentTipPosition();
			grabPoint = _grabPoint;
			ExtensionStateSet(ExtensionState.Shoot);
		}
	}

	internal void NetworkAttachToPoint(Transform _grabPoint)
	{
		NetworkAttachToPoint(_grabPoint, _wrapAllowed: true);
	}

	internal void NetworkAttachToPoint(Transform _grabPoint, bool _wrapAllowed)
	{
		ShootToPoint(_grabPoint, _wrapAllowed);
		NetworkAttachPreparedPoint(_grabPoint, _wrapAllowed);
	}

	internal void NetworkAttachToPhysObject(PhysGrabObject _physGrabObject)
	{
		ShootToPhysObject(_physGrabObject);
		NetworkAttachPreparedPoint(_physGrabObject ? _physGrabObject.transform : null, _wrapAllowed: true);
	}

	private void NetworkAttachPreparedPoint(Transform _grabPoint, bool _wrapAllowed)
	{
		if (extensionState != ExtensionState.Attached && (bool)_grabPoint && !(grabPoint != _grabPoint) && GrabAnchorReady(grabRigidbody, grabPlayerAvatar) && GrabPointReached())
		{
			grabSpring.lastPosition = GrabAnchorPosition();
			grabSpring.springVelocity = Vector3.zero;
			ExtensionStateSet(ExtensionState.Attached);
			if (_wrapAllowed && (bool)cocoon)
			{
				cocoon.BeginWrap(grabWrapAmount, grabWrapSpeed);
			}
		}
	}

	public void SpringIn()
	{
		if ((bool)cocoon && cocoon.Released)
		{
			DestroyCocoon();
		}
		if ((extensionState != ExtensionState.Free || (bool)grabPoint || ((bool)cocoon && !cocoon.Released)) && extensionState != ExtensionState.Release && extensionState != ExtensionState.Retract && extensionState != ExtensionState.Retracted)
		{
			grabOverrideTimer = 0f;
			grabOverrideFrame = -1;
			releaseRigidbody = grabRigidbody;
			if ((bool)cocoon && !cocoon.Released)
			{
				cocoon.Release(unwrapSpeed);
				ExtensionStateSet(ExtensionState.Release);
			}
			else
			{
				BeginRetract();
			}
		}
	}

	internal void SpringInDetached()
	{
		if ((bool)cocoon)
		{
			DestroyCocoon();
		}
		if ((extensionState != ExtensionState.Free || (bool)grabPoint) && extensionState != ExtensionState.Retract && extensionState != ExtensionState.Retracted)
		{
			grabOverrideTimer = 0f;
			grabOverrideFrame = -1;
			releaseRigidbody = grabRigidbody;
			BeginRetract();
		}
	}

	internal bool AttachedToPoint(Transform _point)
	{
		if (!_point || extensionState != ExtensionState.Attached || grabPoint != _point || !grabRigidbody || !GrabAnchorReady(grabRigidbody, grabPlayerAvatar) || !GrabAnchorValid(grabRigidbody))
		{
			return false;
		}
		if ((bool)grabPlayerAvatar && grabRigidbody != PlayerGrabRigidbody(grabPlayerAvatar))
		{
			return false;
		}
		return true;
	}

	internal bool ReachedPoint(Transform _point)
	{
		if (!_point || (extensionState != ExtensionState.Shoot && extensionState != ExtensionState.Attached) || grabPoint != _point || !grabRigidbody)
		{
			return false;
		}
		if ((bool)grabPlayerAvatar && grabRigidbody != PlayerGrabRigidbody(grabPlayerAvatar))
		{
			return false;
		}
		if (extensionState != ExtensionState.Attached)
		{
			return GrabPointReached();
		}
		return true;
	}

	internal bool CocoonWrapTryGet(PhysGrabObject _physGrabObject, out float _progress, out Transform _soundTarget, out Vector3 _soundPosition)
	{
		_progress = 0f;
		_soundTarget = null;
		_soundPosition = Vector3.zero;
		if (!base.isActiveAndEnabled || !_physGrabObject || !_physGrabObject.isActiveAndEnabled || !cocoon)
		{
			return false;
		}
		if (!AttachedToPoint(_physGrabObject.transform) || grabRigidbody != _physGrabObject.rb)
		{
			return false;
		}
		return cocoon.WrapTryGet(out _progress, out _soundTarget, out _soundPosition);
	}

	internal bool WrappedAround(PhysGrabObject _physGrabObject)
	{
		if (!_physGrabObject || !_physGrabObject.rb || !cocoon)
		{
			return false;
		}
		if (!AttachedToPoint(_physGrabObject.transform))
		{
			return false;
		}
		if (grabRigidbody != _physGrabObject.rb)
		{
			return false;
		}
		return cocoon.CurrentState == SemiTentacleCocoon.State.Wrapped;
	}

	internal bool FullyRetractedFrom(Rigidbody _rigidbody)
	{
		if (!_rigidbody || releaseRigidbody != _rigidbody)
		{
			return false;
		}
		if ((bool)detachedCocoon)
		{
			return false;
		}
		if (!base.isActiveAndEnabled)
		{
			return true;
		}
		if ((bool)cocoon && !cocoon.Released)
		{
			return false;
		}
		if (extensionState != ExtensionState.Retracted)
		{
			return extensionState == ExtensionState.Free;
		}
		return true;
	}

	internal bool UnwrappedFrom(Rigidbody _rigidbody)
	{
		if (!_rigidbody || releaseRigidbody != _rigidbody)
		{
			return false;
		}
		if ((bool)detachedCocoon)
		{
			return false;
		}
		if (!base.isActiveAndEnabled)
		{
			return true;
		}
		if ((bool)cocoon)
		{
			return cocoon.Released;
		}
		return true;
	}

	internal bool Unwrapped()
	{
		if ((bool)detachedCocoon)
		{
			return false;
		}
		if (!base.isActiveAndEnabled)
		{
			return true;
		}
		if ((bool)cocoon)
		{
			return cocoon.Released;
		}
		return true;
	}

	internal bool FullyRetracted()
	{
		if ((bool)detachedCocoon)
		{
			return false;
		}
		if (!base.isActiveAndEnabled)
		{
			return true;
		}
		if ((bool)cocoon && !cocoon.Released)
		{
			return false;
		}
		if (extensionState != ExtensionState.Retracted)
		{
			return extensionState == ExtensionState.Free;
		}
		return true;
	}

	private void BeginRetract()
	{
		OverrideSlackLengthReset();
		grabSpring.lastPosition = CurrentTipPosition();
		if (extensionState == ExtensionState.Free)
		{
			grabSpring.springVelocity = Vector3.zero;
		}
		grabPoint = null;
		grabRigidbody = null;
		grabPlayerAvatar = null;
		grabWrapAllowed = false;
		GrabAnchorReset();
		PlayerGrabReachReset();
		ExtensionStateSet(ExtensionState.Retract);
	}

	public void RetractImmediate()
	{
		if (Application.isPlaying && GrabLifecycleActive())
		{
			SpringIn();
			return;
		}
		GrabRestTipCapture();
		DestroyCocoon();
		grabPoint = null;
		grabRigidbody = null;
		releaseRigidbody = null;
		grabPlayerAvatar = null;
		grabWrapAllowed = false;
		GrabAnchorReset();
		PlayerGrabReachReset();
		grabOverrideTimer = 0f;
		grabOverrideFrame = -1;
		grabSpring.lastPosition = GrabRestTipPosition();
		grabSpring.springVelocity = Vector3.zero;
		GrabLaunchWaveReset();
		OverrideSlackLengthReset();
		ExtensionStateSet(ExtensionState.Retracted);
		if (positions != null)
		{
			InitializeSimulation();
			UpdateBoneTransforms();
		}
	}

	public void RebuildTentacle()
	{
		Rebuild(Application.isPlaying);
	}

	public void ResetSimulation()
	{
		activeMotions.Clear();
		InitializeSimulation();
		UpdateBoneTransforms();
	}

	private void TestCurl()
	{
		if (Application.isPlaying)
		{
			PlayCurl();
		}
	}

	private void TestWave()
	{
		if (Application.isPlaying)
		{
			PlayWave();
		}
	}

	private void TestFlick()
	{
		if (Application.isPlaying)
		{
			PlayFlick();
		}
	}

	private Material TongueMaterialGet()
	{
		if (!material || !material.shader || material.shader.name != "Standard" || material.GetFloat("_Mode") != 0f)
		{
			TongueMaterialReset();
			return material;
		}
		if ((bool)tongueMaterial && tongueMaterialSource != material)
		{
			TongueMaterialReset();
		}
		if (!tongueMaterial)
		{
			Shader shader = Resources.Load<Shader>("SemiTentacle Tongue");
			if (!shader || !shader.isSupported)
			{
				return material;
			}
			tongueMaterial = new Material(material)
			{
				name = "SemiTentacle Tongue Material",
				shader = shader,
				hideFlags = HideFlags.HideAndDontSave
			};
			tongueMaterialSource = material;
		}
		tongueMaterial.SetColor(ShadowColorID, shadowColor);
		return tongueMaterial;
	}

	private void TongueMaterialReset()
	{
		if ((bool)tongueMaterial)
		{
			if ((bool)skinnedRenderer && skinnedRenderer.sharedMaterial == tongueMaterial)
			{
				skinnedRenderer.sharedMaterial = material;
			}
			if (Application.isPlaying)
			{
				UnityEngine.Object.Destroy(tongueMaterial);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate(tongueMaterial);
			}
			tongueMaterial = null;
			tongueMaterialSource = null;
		}
	}

	private void EnsureRenderer()
	{
		skinnedRenderer = GetComponent<SkinnedMeshRenderer>();
		if (!skinnedRenderer)
		{
			skinnedRenderer = base.gameObject.AddComponent<SkinnedMeshRenderer>();
		}
		skinnedRenderer.updateWhenOffscreen = simulateWhenOffscreen;
		skinnedRenderer.shadowCastingMode = shadowCasting;
		skinnedRenderer.receiveShadows = receiveShadows;
		skinnedRenderer.skinnedMotionVectors = true;
		skinnedRenderer.sharedMaterial = TongueMaterialGet();
	}

	private void Rebuild(bool _preserveMotion)
	{
		Vector3[] array = positions;
		Vector3[] array2 = previousPositions;
		float num = ((builtLength > 0f) ? builtLength : length);
		EnsureRenderer();
		if ((bool)skinnedRenderer && skinnedRenderer.sharedMesh == generatedMesh)
		{
			skinnedRenderer.sharedMesh = null;
		}
		builtSegmentCount = DesiredSegmentCount();
		AllocateSimulationArrays();
		CreateBones();
		BuildMesh();
		if (_preserveMotion && array != null && array.Length > 1)
		{
			ResampleState(array, positions);
			ScaleStateFromAnchor(positions, array[0], base.transform.position, length / Mathf.Max(0.001f, num));
			if (array2 != null && array2.Length == array.Length)
			{
				ResampleState(array2, previousPositions);
				ScaleStateFromAnchor(previousPositions, array2[0], base.transform.position, length / Mathf.Max(0.001f, num));
			}
			else
			{
				Array.Copy(positions, previousPositions, positions.Length);
			}
			positions[0] = base.transform.position;
			previousPositions[0] = base.transform.position;
			Array.Copy(positions, renderPreviousPositions, positions.Length);
			simulationReady = true;
		}
		else
		{
			InitializeSimulation();
		}
		builtConfigurationHash = ConfigurationHash();
		builtLength = length;
		rebuildRequested = false;
		PinAttachment();
		UpdateBoneTransforms();
	}

	private void CreateBones()
	{
		Transform[] array = generatedBones;
		int num = builtSegmentCount * 2 + 1;
		if (array == null || array.Length != num)
		{
			generatedBones = new Transform[num];
		}
		Vector3 vector = InitialLocalDirection();
		Quaternion localRotation = Quaternion.LookRotation(vector, StableLocalUp(vector));
		for (int i = 0; i < generatedBones.Length; i++)
		{
			Transform transform = ((array != null && i < array.Length) ? array[i] : null);
			if (!transform)
			{
				transform = new GameObject($"SemiTentacle Bone {i:00}")
				{
					hideFlags = (HideFlags.DontSave | HideFlags.HideInHierarchy)
				}.transform;
			}
			transform.SetParent(base.transform, worldPositionStays: false);
			float num2 = length * RenderBoneAlong(i);
			transform.localPosition = vector * num2;
			transform.localRotation = localRotation;
			generatedBones[i] = transform;
		}
		if (array != null && array.Length > num)
		{
			for (int j = num; j < array.Length; j++)
			{
				GeneratedBoneDestroy(array[j]);
			}
		}
	}

	private void BuildMesh()
	{
		int num = radialSegments + 1;
		int num2 = generatedBones.Length + Mathf.Max(0, roundedTipSegments - 1);
		int num3 = num2 * num + 1;
		int triangleIndexCount = Mathf.Max(0, num2 - 1) * radialSegments * 6 + radialSegments * 3;
		MeshScratchPrepare(num3, triangleIndexCount, num2);
		if (!generatedMesh)
		{
			generatedMesh = new Mesh
			{
				hideFlags = HideFlags.DontSave
			};
		}
		else
		{
			generatedMesh.Clear();
		}
		generatedMesh.name = base.name + " SemiTentacle Mesh";
		generatedMesh.indexFormat = ((num3 > 65535) ? IndexFormat.UInt32 : IndexFormat.UInt16);
		List<Vector3> list = meshVertices;
		List<Vector3> list2 = meshNormals;
		List<Vector2> list3 = meshUVs;
		List<BoneWeight> list4 = meshWeights;
		List<int> list5 = meshTriangles;
		List<float> list6 = meshRingDistances;
		List<float> list7 = meshRingRadii;
		List<float> list8 = meshRingNormalZ;
		Vector3 vector = InitialLocalDirection();
		Vector3 vector2 = StableLocalUp(vector);
		Vector3 normalized = Vector3.Cross(vector2, vector).normalized;
		for (int i = 0; i < generatedBones.Length; i++)
		{
			float num4 = RenderBoneAlong(i);
			list6.Add(length * num4);
			float num5 = ((radiusAlongLength != null) ? radiusAlongLength.Evaluate(num4) : 1f);
			float item = radius * Mathf.Max(0.01f, num5);
			list7.Add(item);
			list8.Add(0f);
		}
		float num6 = list7[list7.Count - 1];
		for (int j = 1; j < roundedTipSegments; j++)
		{
			float f = (float)j / (float)roundedTipSegments * MathF.PI * 0.5f;
			list6.Add(length + Mathf.Sin(f) * num6);
			list7.Add(Mathf.Cos(f) * num6);
			list8.Add(Mathf.Sin(f));
		}
		for (int k = 0; k < list6.Count; k++)
		{
			float num7 = list6[k];
			float num8 = list7[k];
			float num9 = list8[k];
			float num10 = Mathf.Sqrt(Mathf.Max(0f, 1f - num9 * num9));
			BoneWeight item2 = new BoneWeight
			{
				boneIndex0 = Mathf.Min(k, generatedBones.Length - 1),
				weight0 = 1f
			};
			for (int l = 0; l <= radialSegments; l++)
			{
				float num11 = (float)l / (float)radialSegments;
				float f2 = num11 * MathF.PI * 2f;
				Vector3 vector3 = new Vector3(Mathf.Cos(f2), Mathf.Sin(f2), 0f);
				Vector3 vector4 = normalized * vector3.x + vector2 * vector3.y;
				Vector3 vector5 = vector * num7;
				Vector3 vector6 = vector4 * num8;
				list.Add(vector5 + vector6);
				list2.Add((vector4 * num10 + vector * num9).normalized);
				float y = num7 / Mathf.Max(0.001f, length + num6);
				list3.Add(new Vector2(num11, y));
				list4.Add(item2);
			}
		}
		for (int m = 0; m < list6.Count - 1; m++)
		{
			int num12 = m * num;
			int num13 = (m + 1) * num;
			for (int n = 0; n < radialSegments; n++)
			{
				int num14 = num12 + n;
				int item3 = num14 + 1;
				int num15 = num13 + n;
				int item4 = num15 + 1;
				list5.Add(num14);
				list5.Add(item3);
				list5.Add(num15);
				list5.Add(item3);
				list5.Add(item4);
				list5.Add(num15);
			}
		}
		int count = list.Count;
		list.Add(vector * (length + num6));
		list2.Add(vector);
		list3.Add(new Vector2(0.5f, 1f));
		list4.Add(new BoneWeight
		{
			boneIndex0 = generatedBones.Length - 1,
			weight0 = 1f
		});
		int num16 = (list6.Count - 1) * num;
		for (int num17 = 0; num17 < radialSegments; num17++)
		{
			list5.Add(num16 + num17);
			list5.Add(num16 + num17 + 1);
			list5.Add(count);
		}
		if (meshBoneWeights == null || meshBoneWeights.Length != list4.Count)
		{
			meshBoneWeights = new BoneWeight[list4.Count];
		}
		list4.CopyTo(meshBoneWeights);
		if (meshBindPoses == null || meshBindPoses.Length != generatedBones.Length)
		{
			meshBindPoses = new Matrix4x4[generatedBones.Length];
		}
		Matrix4x4 localToWorldMatrix = base.transform.localToWorldMatrix;
		for (int num18 = 0; num18 < generatedBones.Length; num18++)
		{
			meshBindPoses[num18] = generatedBones[num18].worldToLocalMatrix * localToWorldMatrix;
		}
		generatedMesh.SetVertices(list);
		generatedMesh.SetNormals(list2);
		generatedMesh.SetUVs(0, list3);
		generatedMesh.boneWeights = meshBoneWeights;
		generatedMesh.bindposes = meshBindPoses;
		generatedMesh.SetTriangles(list5, 0, calculateBounds: false);
		generatedMesh.RecalculateTangents();
		generatedMesh.RecalculateBounds();
		skinnedRenderer.sharedMesh = generatedMesh;
		skinnedRenderer.bones = generatedBones;
		skinnedRenderer.rootBone = base.transform;
		skinnedRenderer.localBounds = new Bounds(Vector3.zero, Vector3.one * (length * 2f + radius * 6f));
		skinnedRenderer.updateWhenOffscreen = simulateWhenOffscreen;
		skinnedRenderer.shadowCastingMode = shadowCasting;
		skinnedRenderer.receiveShadows = receiveShadows;
		skinnedRenderer.sharedMaterial = TongueMaterialGet();
	}

	private void MeshScratchPrepare(int _vertexCount, int _triangleIndexCount, int _ringCount)
	{
		meshVertices.Clear();
		meshNormals.Clear();
		meshUVs.Clear();
		meshWeights.Clear();
		meshTriangles.Clear();
		meshRingDistances.Clear();
		meshRingRadii.Clear();
		meshRingNormalZ.Clear();
		if (meshVertices.Capacity < _vertexCount)
		{
			meshVertices.Capacity = _vertexCount;
		}
		if (meshNormals.Capacity < _vertexCount)
		{
			meshNormals.Capacity = _vertexCount;
		}
		if (meshUVs.Capacity < _vertexCount)
		{
			meshUVs.Capacity = _vertexCount;
		}
		if (meshWeights.Capacity < _vertexCount)
		{
			meshWeights.Capacity = _vertexCount;
		}
		if (meshTriangles.Capacity < _triangleIndexCount)
		{
			meshTriangles.Capacity = _triangleIndexCount;
		}
		if (meshRingDistances.Capacity < _ringCount)
		{
			meshRingDistances.Capacity = _ringCount;
		}
		if (meshRingRadii.Capacity < _ringCount)
		{
			meshRingRadii.Capacity = _ringCount;
		}
		if (meshRingNormalZ.Capacity < _ringCount)
		{
			meshRingNormalZ.Capacity = _ringCount;
		}
	}

	private void GeneratedBoneDestroy(Transform _bone)
	{
		if ((bool)_bone)
		{
			if (Application.isPlaying)
			{
				UnityEngine.Object.Destroy(_bone.gameObject);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate(_bone.gameObject);
			}
		}
	}

	private float RenderBoneAlong(int _boneIndex)
	{
		int num = Mathf.Min(_boneIndex / 2, builtSegmentCount);
		int boneIndex = Mathf.Min(num + 1, builtSegmentCount);
		float t = (float)(_boneIndex % 2) / 2f;
		float num2 = BoneAlong(num, builtSegmentCount);
		float num3 = BoneAlong(boneIndex, builtSegmentCount);
		return Mathf.Lerp(num2, num3, t);
	}

	private void AllocateSimulationArrays()
	{
		int num = builtSegmentCount + 1;
		positions = new Vector3[num];
		previousPositions = new Vector3[num];
		stepStartPositions = new Vector3[num];
		collisionContactNormals = new Vector3[num];
		renderPreviousPositions = new Vector3[num];
		renderedPositions = new Vector3[num];
		renderTangents = new Vector3[num];
		renderSegmentLengths = new float[num];
		int num2 = builtSegmentCount * 2 + 1;
		renderSamplePositions = new Vector3[num2];
		renderSampleTangents = new Vector3[num2];
		transportedUps = new Vector3[num2];
		boneAlongCache = new float[num];
		solverSegmentLengths = new float[num];
		solverBendWeights = new float[num];
		solverBendAngles = new float[num];
		solverBendCosines = new float[num];
		solverCachedLength = -1f;
		solverCachedBendRadius = -1f;
		solverRootStiffness = new float[num];
		for (int i = 0; i < num; i++)
		{
			boneAlongCache[i] = BoneAlongUncached(i, builtSegmentCount);
		}
	}

	private void DestroyGeneratedObjects()
	{
		if ((bool)skinnedRenderer && skinnedRenderer.sharedMesh == generatedMesh)
		{
			skinnedRenderer.sharedMesh = null;
		}
		if (generatedBones != null)
		{
			Transform[] array = generatedBones;
			foreach (Transform bone in array)
			{
				GeneratedBoneDestroy(bone);
			}
		}
		generatedBones = null;
		if ((bool)generatedMesh)
		{
			if (Application.isPlaying)
			{
				UnityEngine.Object.Destroy(generatedMesh);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate(generatedMesh);
			}
		}
		generatedMesh = null;
	}

	private int ConfigurationHash()
	{
		return (((((((((17 * 31 + DesiredSegmentCount()) * 31 + radialSegments) * 31 + roundedTipSegments) * 31 + length.GetHashCode()) * 31 + radius.GetHashCode()) * 31 + textureRepeatLength.GetHashCode()) * 31 + initialLocalDirection.GetHashCode()) * 31 + rootTransitionBones) * 31 + rootTransitionBoneScale.GetHashCode()) * 31 + ((radiusAlongLength != null) ? radiusAlongLength.length : 0);
	}

	private void ExtensionStateMachine()
	{
		grabSpring.speed = Mathf.Max(0.1f, grabSpeed);
		grabSpring.damping = Mathf.Clamp01(grabDamping);
		if ((bool)cocoon)
		{
			cocoon.Tick(Time.deltaTime);
		}
		CocoonAudioLoopTick();
		if (grabOverrideTimer > 0f)
		{
			grabOverrideTimer = Mathf.Max(0f, grabOverrideTimer - Time.deltaTime);
		}
		if (grabOverrideTimer <= 0f && grabOverrideFrame < Time.frameCount - 1 && (extensionState == ExtensionState.Shoot || extensionState == ExtensionState.Whip || extensionState == ExtensionState.Attached))
		{
			SpringIn();
		}
		switch (extensionState)
		{
		case ExtensionState.Free:
			StateExtensionFree();
			break;
		case ExtensionState.Shoot:
			StateExtensionShoot();
			break;
		case ExtensionState.Whip:
			StateExtensionWhip();
			break;
		case ExtensionState.Attached:
			StateExtensionAttached();
			break;
		case ExtensionState.Release:
			StateExtensionRelease();
			break;
		case ExtensionState.Retract:
			StateExtensionRetract();
			break;
		case ExtensionState.Retracted:
			StateExtensionRetracted();
			break;
		}
		GrabLaunchWaveTick(Time.deltaTime);
	}

	private void StateExtensionFree()
	{
		if ((bool)cocoon)
		{
			DestroyCocoon();
		}
	}

	private void StateExtensionShoot()
	{
		if (!grabPoint)
		{
			SpringIn();
			return;
		}
		Vector3 vector = GrabAnchorPosition();
		Vector3 lastPosition = grabSpring.lastPosition;
		grabSpring.lastPosition = SemiFunc.SpringVector3Get(grabSpring, vector);
		PlayerGrabReachTick(lastPosition, grabSpring.lastPosition);
		if (!GrabPointReached())
		{
			return;
		}
		grabSpring.lastPosition = vector;
		grabSpring.springVelocity = Vector3.zero;
		if (GrabAnchorReady(grabRigidbody, grabPlayerAvatar))
		{
			ExtensionStateSet(ExtensionState.Attached);
			if (grabWrapAllowed && (bool)cocoon && (bool)grabRigidbody)
			{
				cocoon.BeginWrap(grabWrapAmount, grabWrapSpeed);
			}
		}
	}

	private void StateExtensionWhip()
	{
		if (!grabPoint)
		{
			SpringIn();
			return;
		}
		whipTimer = ((whipElapsedOverrideFrame == Time.frameCount) ? whipElapsedOverride : Mathf.Min(whipDuration, whipTimer + Time.deltaTime));
		float num = Mathf.Clamp01(whipTimer / Mathf.Max(0.1f, whipDuration));
		grabSpring.lastPosition = ((whipMotion == WhipMotion.Crack) ? SemiTentacleCrackPath.TipPosition(whipStartPosition, whipControlPosition, GrabAnchorPosition(), num) : Vector3.Lerp(whipStartPosition, GrabAnchorPosition(), num));
		grabSpring.springVelocity = Vector3.zero;
	}

	private float GrabAttachDistance()
	{
		if (!grabPlayerAvatar)
		{
			return Mathf.Max(0.02f, physObjectAttachDistance);
		}
		return 0.02f;
	}

	private bool GrabPointReached()
	{
		if ((bool)grabPlayerAvatar && grabPlayerReached)
		{
			return true;
		}
		float num = GrabAttachDistance();
		return (grabSpring.lastPosition - GrabAnchorPosition()).sqrMagnitude <= num * num;
	}

	private void StateExtensionAttached()
	{
		if (!grabPoint)
		{
			SpringIn();
			return;
		}
		if (!GrabAnchorReady(grabRigidbody, grabPlayerAvatar))
		{
			ExtensionStateSet(ExtensionState.Shoot);
			return;
		}
		grabSpring.lastPosition = GrabAnchorPosition();
		grabSpring.springVelocity = Vector3.zero;
		CameraWrapOverride();
	}

	private void CameraWrapOverride()
	{
		if (grabWrapAllowed && (bool)cocoon && (cocoon.CurrentState == SemiTentacleCocoon.State.Wrapping || cocoon.CurrentState == SemiTentacleCocoon.State.Wrapped))
		{
			CameraWrapOverride(grabPlayerAvatar, grabWrapAmount, grabWrapSpeed);
		}
	}

	internal void PlayerCameraWrapOverride(PlayerAvatar _player, float _duration)
	{
		if (Application.isPlaying && base.isActiveAndEnabled && !(_duration <= 0f) && !float.IsNaN(_duration) && !float.IsInfinity(_duration) && (bool)_player && _player.isLocal && _player.isActiveAndEnabled && !_player.isDisabled && !_player.deadSet)
		{
			if (playerCameraWrapPlayer != _player || playerCameraWrapTimer <= 0f)
			{
				PlayerCameraWrapReset();
			}
			playerCameraWrapPlayer = _player;
			playerCameraWrapTimer = Mathf.Max(playerCameraWrapTimer, _duration);
		}
	}

	private void PlayerCameraWrapTick()
	{
		if (playerCameraWrapTimer <= 0f || !playerCameraWrapPlayer || !playerCameraWrapPlayer.isLocal || !playerCameraWrapPlayer.isActiveAndEnabled || playerCameraWrapPlayer.isDisabled || playerCameraWrapPlayer.deadSet || !playerCameraWrapPlayer.tumble)
		{
			PlayerCameraWrapReset();
			return;
		}
		bool flag = PlayerGrabReady(playerCameraWrapPlayer, playerCameraWrapPlayer.tumble.rb);
		if (playerCameraWrapState == PlayerCameraWrapState.Active && !flag)
		{
			PlayerCameraWrapReset();
			return;
		}
		if (((playerCameraWrapState == PlayerCameraWrapState.Waiting) & flag) && playerCameraWrapPlayer.tumble.tumbleSetTimer <= 0f && (bool)playerCameraWrapPlayer.localCamera)
		{
			PlayerCameraWrapStart();
		}
		if (playerCameraWrapState == PlayerCameraWrapState.Active)
		{
			CameraWrapOverride(playerCameraWrapPlayer, wrapAmount, wrapSpeed);
			CocoonAudioLoopOverride(playerCameraWrapPlayer);
		}
		playerCameraWrapTimer = Mathf.Max(0f, playerCameraWrapTimer - Time.deltaTime);
	}

	private void PlayerCameraWrapStart()
	{
		Transform overrideTransform = playerCameraWrapPlayer.localCamera.GetOverrideTransform();
		if ((bool)overrideTransform)
		{
			playerCameraWrapState = PlayerCameraWrapState.Active;
			CocoonAudioIntro(overrideTransform, overrideTransform.position);
		}
	}

	private void PlayerCameraWrapReset()
	{
		if (playerCameraWrapState == PlayerCameraWrapState.Active && Application.isPlaying && base.isActiveAndEnabled && (bool)playerCameraWrapPlayer && playerCameraWrapPlayer.isLocal && playerCameraWrapPlayer.isActiveAndEnabled && !playerCameraWrapPlayer.isDisabled && !playerCameraWrapPlayer.deadSet && (bool)playerCameraWrapPlayer.localCamera)
		{
			Transform overrideTransform = playerCameraWrapPlayer.localCamera.GetOverrideTransform();
			if ((bool)overrideTransform)
			{
				CocoonAudioOutro(overrideTransform, overrideTransform.position);
			}
		}
		playerCameraWrapState = PlayerCameraWrapState.Waiting;
		playerCameraWrapTimer = 0f;
		playerCameraWrapPlayer = null;
	}

	private void CameraWrapOverride(PlayerAvatar _player, float _amount, float _speed)
	{
		if (!_player || !_player.isLocal || _player.isDisabled || !_player.localCamera)
		{
			return;
		}
		float num = Mathf.Clamp01(_amount * cameraWrapCoverage);
		if (!(num <= 0f))
		{
			Material sharedMaterial = material;
			if (!sharedMaterial && (bool)skinnedRenderer)
			{
				sharedMaterial = skinnedRenderer.sharedMaterial;
			}
			if ((bool)sharedMaterial)
			{
				SemiTentacleCameraWrap.WrapOverride(this, _player, sharedMaterial, wrapColor, shadowColor, num, _speed, unwrapSpeed, cameraWrapTentacleCount, cameraWrapSegments, cameraWrapRadialSegments, cameraWrapDepth, cameraWrapWave, cameraWrapTransitionWaveMultiplier, cameraWrapTransitionWaveSpeed, cameraWrapTransitionWaveBlendSpeed, cameraWrapCenterGapWidth, cameraWrapCenterGapHeight, cameraWrapShadowSize, cameraWrapLightColor, cameraWrapLightIntensity, cameraWrapLightRange, 0.05f);
			}
		}
	}

	private void StateExtensionRelease()
	{
		if ((bool)grabPoint)
		{
			grabSpring.lastPosition = GrabAnchorPosition();
			grabSpring.springVelocity = Vector3.zero;
		}
		if (!cocoon || cocoon.Released)
		{
			if ((bool)cocoon)
			{
				DestroyCocoon();
			}
			BeginRetract();
		}
	}

	private void StateExtensionRetract()
	{
		Quaternion quaternion = base.transform.rotation * Quaternion.Inverse(retractAnchorRotation);
		grabSpring.lastPosition = base.transform.position + quaternion * (grabSpring.lastPosition - retractAnchorPosition);
		retractAnchorPosition = base.transform.position;
		retractAnchorRotation = base.transform.rotation;
		retractTimer -= Time.deltaTime;
		Vector3 vector = GrabRestTipPosition();
		grabSpring.lastPosition = SemiFunc.SpringVector3Get(grabSpring, vector);
		bool flag = (grabSpring.lastPosition - vector).sqrMagnitude <= 0.0001f;
		if (flag || !(retractTimer > 0f))
		{
			if (flag)
			{
				grabSpring.lastPosition = vector;
			}
			grabSpring.springVelocity = Vector3.zero;
			ExtensionStateSet(ExtensionState.Retracted);
		}
	}

	private void StateExtensionRetracted()
	{
		if (retractedTimer > 0f)
		{
			retractedTimer -= Time.deltaTime;
		}
		else
		{
			ExtensionStateSet(ExtensionState.Free);
		}
	}

	private void ExtensionStateSet(ExtensionState _state)
	{
		if (extensionState != _state)
		{
			extensionState = _state;
			OverrideAttachedWaveReset();
			grabTightenTimer = ((_state == ExtensionState.Attached) ? 0.15f : 0f);
			if (extensionState != ExtensionState.Whip)
			{
				whipElapsedOverrideFrame = -1;
				whipMotion = WhipMotion.Linear;
				whipControlPosition = Vector3.zero;
				whipLoopDirection = Vector3.zero;
				whipCrackDistance = 0f;
			}
			if (extensionState == ExtensionState.Shoot && (bool)grabPlayerAvatar)
			{
				grabLaunchWaveStartDistance = Mathf.Max(0.02f, Vector3.Distance(grabSpring.lastPosition, GrabAnchorPosition()));
				grabLaunchWaveAmount = 1f;
				grabLaunchWaveTime = 0f;
			}
			else if (extensionState == ExtensionState.Shoot || extensionState == ExtensionState.Whip)
			{
				GrabLaunchWaveReset();
			}
			if (extensionState == ExtensionState.Retract)
			{
				float value = 12f / Mathf.Max(0.1f, grabSpeed);
				retractTimer = Mathf.Clamp(value, 0.2f, 2f);
				retractAnchorPosition = base.transform.position;
				retractAnchorRotation = base.transform.rotation;
			}
			if (extensionState == ExtensionState.Retracted)
			{
				retractedTimer = 0.05f;
			}
		}
	}

	private bool GrabLifecycleActive()
	{
		if ((bool)cocoon && !cocoon.Released)
		{
			return true;
		}
		return extensionState != ExtensionState.Free;
	}

	private void GrabLaunchWaveTick(float _deltaTime)
	{
		float target = 0f;
		if (extensionState == ExtensionState.Shoot && (bool)grabPoint && (bool)grabPlayerAvatar)
		{
			float num = Vector3.Distance(grabSpring.lastPosition, GrabAnchorPosition());
			float num2 = Mathf.Max(0.02f, grabLaunchWaveStartDistance * grabLaunchWaveStraighten);
			float t = Mathf.Clamp01(num / num2);
			target = Mathf.SmoothStep(0f, 1f, t);
		}
		grabLaunchWaveAmount = Mathf.MoveTowards(grabLaunchWaveAmount, target, grabLaunchWaveBlendSpeed * _deltaTime);
		if (grabLaunchWaveAmount > 0f)
		{
			grabLaunchWaveTime += _deltaTime;
		}
		else
		{
			grabLaunchWaveTime = 0f;
		}
	}

	private void GrabLaunchWaveReset()
	{
		grabLaunchWaveAmount = 0f;
		grabLaunchWaveTime = 0f;
		grabLaunchWaveStartDistance = 0f;
	}

	private void EnsureCocoon()
	{
		if (!cocoon)
		{
			GameObject gameObject = new GameObject("SemiTentacle Cocoon");
			if (base.gameObject.scene.IsValid() && base.gameObject.scene.isLoaded)
			{
				SceneManager.MoveGameObjectToScene(gameObject, base.gameObject.scene);
			}
			cocoon = gameObject.AddComponent<SemiTentacleCocoon>();
			cocoon.Initialize(this);
		}
	}

	private void DestroyCocoon()
	{
		if ((bool)cocoon)
		{
			GameObject obj = cocoon.gameObject;
			cocoon.Dispose();
			cocoon = null;
			if (Application.isPlaying)
			{
				UnityEngine.Object.Destroy(obj);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate(obj);
			}
		}
	}

	private void CocoonReleaseForDisable()
	{
		if ((bool)cocoon)
		{
			if (cocoon.Released)
			{
				DestroyCocoon();
				return;
			}
			SemiTentacleCocoon semiTentacleCocoon = cocoon;
			cocoon = null;
			detachedCocoon = semiTentacleCocoon;
			semiTentacleCocoon.ReleaseAndDispose(unwrapSpeed);
		}
	}

	internal bool CocoonBuildValid(SemiTentacleCocoon _cocoon, Rigidbody _targetRigidbody)
	{
		if (base.isActiveAndEnabled && (bool)_cocoon && cocoon == _cocoon && (bool)_targetRigidbody && grabRigidbody == _targetRigidbody && grabWrapAllowed && GrabAnchorReady(_targetRigidbody, grabPlayerAvatar))
		{
			if (extensionState != ExtensionState.Shoot && extensionState != ExtensionState.Whip)
			{
				return extensionState == ExtensionState.Attached;
			}
			return true;
		}
		return false;
	}

	internal bool CocoonPrewarmValid(SemiTentacleCocoon _cocoon, Rigidbody _targetRigidbody)
	{
		if (base.isActiveAndEnabled && (bool)_cocoon && cocoon == _cocoon && (bool)_targetRigidbody && cocoonPrewarmRigidbody == _targetRigidbody)
		{
			return cocoonPrewarmTimer > 0f;
		}
		return false;
	}

	internal bool CocoonOwns(SemiTentacleCocoon _cocoon)
	{
		if (!(cocoon == _cocoon))
		{
			return detachedCocoon == _cocoon;
		}
		return true;
	}

	internal void CocoonReleaseDisposed(SemiTentacleCocoon _cocoon)
	{
		if (cocoon == _cocoon)
		{
			cocoon = null;
		}
		if (detachedCocoon == _cocoon)
		{
			detachedCocoon = null;
		}
	}

	private void GrabAnchorSet(Transform _target, Rigidbody _targetRigidbody)
	{
		grabAnchorVersion++;
		grabAnchorTransform = _target;
		grabAnchorCollider = null;
		Vector3 vector = (grabPlayerAvatar ? PlayerGrabMidPoint(grabPlayerAvatar) : _target.position);
		grabAnchorLocalPosition = _target.InverseTransformPoint(vector);
		if (!_targetRigidbody)
		{
			return;
		}
		grabColliders.Clear();
		_targetRigidbody.GetComponentsInChildren(includeInactive: true, grabColliders);
		bool includeTriggers = false;
		if (!GrabColliderBounds(_targetRigidbody, _includeTriggers: false, out var _combinedBounds))
		{
			includeTriggers = true;
			if (!GrabColliderBounds(_targetRigidbody, _includeTriggers: true, out _combinedBounds))
			{
				return;
			}
		}
		Vector3 origin = CurrentTipPosition();
		if (GrabAnchorRaycast(_targetRigidbody, includeTriggers, origin, vector, out var _surfaceCollider, out var _surfacePosition))
		{
			GrabAnchorApply(_surfaceCollider, _surfacePosition);
		}
		else if ((vector - _combinedBounds.center).sqrMagnitude > 0.0001f && GrabAnchorRaycast(_targetRigidbody, includeTriggers, origin, _combinedBounds.center, out _surfaceCollider, out _surfacePosition))
		{
			GrabAnchorApply(_surfaceCollider, _surfacePosition);
		}
		else if (GrabAnchorClosest(_targetRigidbody, includeTriggers, origin, out _surfaceCollider, out _surfacePosition))
		{
			GrabAnchorApply(_surfaceCollider, _surfacePosition);
		}
	}

	private Vector3 PlayerGrabMidPoint(PlayerAvatar _playerAvatar)
	{
		if ((bool)_playerAvatar.tumble && _playerAvatar.tumble.isTumbling && (bool)_playerAvatar.tumble.physGrabObject)
		{
			return _playerAvatar.tumble.physGrabObject.centerPoint;
		}
		Vector3 position = _playerAvatar.transform.position;
		if (!_playerAvatar.PlayerVisionTarget || !_playerAvatar.PlayerVisionTarget.VisionTransform)
		{
			return position;
		}
		return (position + _playerAvatar.PlayerVisionTarget.VisionTransform.position) * 0.5f;
	}

	private Rigidbody GrabRigidbody(Transform _target)
	{
		EnemyParent componentInParent = _target.GetComponentInParent<EnemyParent>();
		if ((bool)componentInParent)
		{
			Enemy enemy = componentInParent.Enemy;
			if ((bool)enemy && (bool)enemy.Rigidbody && (bool)enemy.Rigidbody.rb)
			{
				return enemy.Rigidbody.rb;
			}
			EnemyRigidbody componentInChildren = componentInParent.GetComponentInChildren<EnemyRigidbody>(includeInactive: true);
			if ((bool)componentInChildren && (bool)componentInChildren.rb)
			{
				return componentInChildren.rb;
			}
		}
		return _target.GetComponentInParent<Rigidbody>();
	}

	private PlayerAvatar GrabPlayerAvatar(Transform _target)
	{
		PlayerTumble componentInParent = _target.GetComponentInParent<PlayerTumble>();
		if ((bool)componentInParent && (bool)componentInParent.playerAvatar)
		{
			return componentInParent.playerAvatar;
		}
		PlayerAvatarVisuals componentInParent2 = _target.GetComponentInParent<PlayerAvatarVisuals>();
		if ((bool)componentInParent2 && (bool)componentInParent2.playerAvatar)
		{
			return componentInParent2.playerAvatar;
		}
		PlayerAvatar componentInParent3 = _target.GetComponentInParent<PlayerAvatar>();
		if ((bool)componentInParent3)
		{
			return componentInParent3;
		}
		PlayerController componentInParent4 = _target.GetComponentInParent<PlayerController>();
		if ((bool)componentInParent4 && (bool)componentInParent4.playerAvatarScript)
		{
			return componentInParent4.playerAvatarScript;
		}
		return _target.GetComponentInChildren<PlayerAvatar>();
	}

	private Rigidbody PlayerGrabRigidbody(PlayerAvatar _playerAvatar)
	{
		if ((bool)_playerAvatar.tumble && (bool)_playerAvatar.tumble.rb)
		{
			return _playerAvatar.tumble.rb;
		}
		if (_playerAvatar.isLocal && (bool)PlayerController.instance && PlayerController.instance.playerAvatarScript == _playerAvatar && (bool)PlayerController.instance.rb)
		{
			return PlayerController.instance.rb;
		}
		return _playerAvatar.GetComponent<Rigidbody>();
	}

	private bool PlayerGrabReady(PlayerAvatar _playerAvatar, Rigidbody _targetRigidbody)
	{
		if ((bool)_playerAvatar && (bool)_playerAvatar.tumble && _playerAvatar.tumble.isTumbling && _playerAvatar.isTumbling && (bool)_playerAvatar.tumble.rb)
		{
			return _targetRigidbody == _playerAvatar.tumble.rb;
		}
		return false;
	}

	private void PlayerGrabReachTick(Vector3 _previousPosition, Vector3 _currentPosition)
	{
		if (!grabPlayerAvatar || grabPlayerReached)
		{
			return;
		}
		Transform transform = grabPlayerAvatar.transform;
		if (grabPlayerReachTracked)
		{
			_previousPosition = transform.TransformPoint(grabPlayerReachPreviousLocalPosition);
		}
		grabPlayerReachPreviousLocalPosition = transform.InverseTransformPoint(_currentPosition);
		grabPlayerReachTracked = true;
		float num = GrabAttachDistance();
		if ((_currentPosition - GrabAnchorPosition()).sqrMagnitude <= num * num)
		{
			PlayerGrabReachSet();
			return;
		}
		Collider collider = PlayerGrabContactCollider(grabPlayerAvatar);
		if (!collider)
		{
			return;
		}
		Vector3 lossyScale = base.transform.lossyScale;
		float num2 = Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z));
		float num3 = Mathf.Max(0.02f, radius * num2);
		int layerMask = 1 << collider.gameObject.layer;
		int num4 = Physics.OverlapCapsuleNonAlloc(_previousPosition, _currentPosition, num3, grabPlayerReachHits, layerMask, QueryTriggerInteraction.Collide);
		for (int i = 0; i < num4; i++)
		{
			if (!(grabPlayerReachHits[i] != collider))
			{
				PlayerGrabReachSet();
				break;
			}
		}
	}

	private void PlayerGrabReachSet()
	{
		if (!grabPlayerReached)
		{
			grabPlayerReached = true;
			PlayerReached?.Invoke(grabPlayerAvatar);
		}
	}

	private Collider PlayerGrabContactCollider(PlayerAvatar _playerAvatar)
	{
		if (!_playerAvatar)
		{
			return null;
		}
		if ((bool)grabAnchorCollider && GrabColliderValid(grabAnchorCollider, grabRigidbody))
		{
			return grabAnchorCollider;
		}
		if (_playerAvatar.isLocal && (bool)PlayerController.instance && PlayerController.instance.playerAvatarScript == _playerAvatar)
		{
			Collider col = PlayerController.instance.col;
			if ((bool)col && col.enabled && col.gameObject.activeInHierarchy)
			{
				return col;
			}
		}
		if (!_playerAvatar.playerAvatarCollision)
		{
			return null;
		}
		CapsuleCollider collider = _playerAvatar.playerAvatarCollision.Collider;
		if (!collider || !collider.enabled || !collider.gameObject.activeInHierarchy)
		{
			return null;
		}
		return collider;
	}

	private void PlayerGrabReachReset()
	{
		grabPlayerReached = false;
		grabPlayerReachTracked = false;
		grabPlayerReachPreviousLocalPosition = Vector3.zero;
	}

	private bool GrabColliderBounds(Rigidbody _targetRigidbody, bool _includeTriggers, out Bounds _combinedBounds)
	{
		_combinedBounds = default;
		bool flag = false;
		foreach (Collider grabCollider in grabColliders)
		{
			if (GrabColliderValid(grabCollider, _targetRigidbody) && grabCollider.isTrigger == _includeTriggers)
			{
				if (!flag)
				{
					_combinedBounds = grabCollider.bounds;
					flag = true;
				}
				else
				{
					_combinedBounds.Encapsulate(grabCollider.bounds);
				}
			}
		}
		return flag;
	}

	private bool GrabAnchorRaycast(Rigidbody _targetRigidbody, bool _includeTriggers, Vector3 _origin, Vector3 _targetPosition, out Collider _surfaceCollider, out Vector3 _surfacePosition)
	{
		_surfaceCollider = null;
		_surfacePosition = _targetPosition;
		Vector3 vector = _targetPosition - _origin;
		float magnitude = vector.magnitude;
		if (magnitude <= 0.0001f)
		{
			return false;
		}
		Ray ray = new Ray(_origin, vector / magnitude);
		float num = float.MaxValue;
		float maxDistance = magnitude + Mathf.Max(0.05f, radius);
		foreach (Collider grabCollider in grabColliders)
		{
			if (GrabColliderValid(grabCollider, _targetRigidbody) && grabCollider.isTrigger == _includeTriggers && grabCollider.Raycast(ray, out var hitInfo, maxDistance) && !(hitInfo.distance >= num))
			{
				num = hitInfo.distance;
				_surfaceCollider = grabCollider;
				_surfacePosition = hitInfo.point;
			}
		}
		return _surfaceCollider;
	}

	private bool GrabAnchorClosest(Rigidbody _targetRigidbody, bool _includeTriggers, Vector3 _origin, out Collider _surfaceCollider, out Vector3 _surfacePosition)
	{
		_surfaceCollider = null;
		_surfacePosition = _origin;
		float num = float.MaxValue;
		foreach (Collider grabCollider in grabColliders)
		{
			if (GrabColliderValid(grabCollider, _targetRigidbody) && grabCollider.isTrigger == _includeTriggers)
			{
				Vector3 vector = grabCollider.ClosestPoint(_origin);
				float sqrMagnitude = (vector - _origin).sqrMagnitude;
				if (!(sqrMagnitude >= num))
				{
					num = sqrMagnitude;
					_surfaceCollider = grabCollider;
					_surfacePosition = vector;
				}
			}
		}
		return _surfaceCollider;
	}

	private bool GrabColliderValid(Collider _collider, Rigidbody _targetRigidbody)
	{
		if ((bool)_collider && _collider.enabled && _collider.gameObject.activeInHierarchy)
		{
			return _collider.attachedRigidbody == _targetRigidbody;
		}
		return false;
	}

	private void GrabAnchorApply(Collider _surfaceCollider, Vector3 _surfacePosition)
	{
		if ((bool)_surfaceCollider)
		{
			grabAnchorCollider = _surfaceCollider;
			grabAnchorTransform = _surfaceCollider.transform;
			grabAnchorLocalPosition = grabAnchorTransform.InverseTransformPoint(_surfacePosition);
		}
	}

	private bool GrabAnchorValid(Rigidbody _targetRigidbody)
	{
		if (!grabAnchorTransform)
		{
			return false;
		}
		if (!grabPlayerAvatar)
		{
			return true;
		}
		if ((bool)grabAnchorCollider)
		{
			return GrabColliderValid(grabAnchorCollider, _targetRigidbody);
		}
		return false;
	}

	private bool GrabAnchorReady(Rigidbody _targetRigidbody, PlayerAvatar _playerAvatar)
	{
		if (!_targetRigidbody || !grabAnchorTransform)
		{
			return false;
		}
		if (!_playerAvatar)
		{
			return true;
		}
		if (!PlayerGrabReady(_playerAvatar, _targetRigidbody))
		{
			return false;
		}
		return GrabAnchorValid(_targetRigidbody);
	}

	internal Vector3 GrabAnchorPosition()
	{
		if ((bool)grabAnchorTransform)
		{
			return grabAnchorTransform.TransformPoint(grabAnchorLocalPosition);
		}
		if ((bool)grabPoint)
		{
			return grabPoint.position;
		}
		return grabSpring.lastPosition;
	}

	private void GrabAnchorReset()
	{
		grabAnchorVersion++;
		grabAnchorTransform = null;
		grabAnchorCollider = null;
		grabAnchorLocalPosition = Vector3.zero;
	}

	private Vector3 CurrentTipPosition()
	{
		if (positions == null || positions.Length == 0)
		{
			return base.transform.position;
		}
		return positions[positions.Length - 1];
	}

	private void GrabRestTipCapture()
	{
		if (!attachPoint)
		{
			float num = Mathf.Max(0.05f, length);
			Vector3 vector = base.transform.InverseTransformPoint(CurrentTipPosition());
			if (vector.sqrMagnitude <= 1E-06f)
			{
				vector = InitialLocalDirection() * num;
			}
			if (vector.magnitude > num)
			{
				vector = vector.normalized * num;
			}
			grabRestTipNormalized = vector / num;
		}
	}

	private Vector3 GrabRestTipPosition()
	{
		if ((bool)attachPoint)
		{
			return attachPoint.position;
		}
		Vector3 vector = grabRestTipNormalized;
		if (vector.sqrMagnitude <= 1E-06f)
		{
			vector = InitialLocalDirection();
		}
		return base.transform.TransformPoint(vector * Mathf.Max(0.05f, length));
	}

	private bool HasAttachment()
	{
		if (extensionState != ExtensionState.Free && extensionState != ExtensionState.Retracted)
		{
			return true;
		}
		return attachPoint;
	}

	private Vector3 AttachmentPosition()
	{
		switch (extensionState)
		{
		case ExtensionState.Shoot:
		case ExtensionState.Whip:
		case ExtensionState.Retract:
			return grabSpring.lastPosition;
		case ExtensionState.Attached:
		case ExtensionState.Release:
			return GrabAnchorPosition();
		case ExtensionState.Retracted:
			return GrabRestTipPosition();
		default:
			if (!attachPoint)
			{
				return base.transform.position;
			}
			return attachPoint.position;
		}
	}

	internal void CocoonAudioIntro(Transform _target, Vector3 _position)
	{
		CocoonAudioPlay(cocoonIntroSound, _target, _position);
	}

	internal void CocoonAudioOutro(Transform _target, Vector3 _position)
	{
		CocoonAudioPlay(cocoonOutroSound, _target, _position);
	}

	internal void CocoonAudioLoopOverride(PlayerAvatar _playerAvatar)
	{
		if ((bool)_playerAvatar && _playerAvatar.isLocal && (bool)_playerAvatar.localCamera)
		{
			cocoonLoopPlayer = _playerAvatar;
			cocoonLoopOverrideTimer = 0.1f;
			cocoonLoopOverrideFrame = Time.frameCount;
		}
	}

	private void CocoonAudioPlay(Sound _sound, Transform _target, Vector3 _position)
	{
		if (_sound != null && _sound.Sounds != null && _sound.Sounds.Length != 0)
		{
			AudioSource source;
			if ((bool)_sound.Source)
			{
				_sound.Source.transform.position = _position;
				source = _sound.Play(_position);
			}
			else
			{
				source = (_target ? _sound.Play(_target, _position) : _sound.Play(_position));
			}
			CocoonAudioLowPassIgnore(source);
		}
	}

	private void CocoonAudioLowPassIgnore(AudioSource _source)
	{
		if ((bool)_source)
		{
			AudioLowPassLogic component = _source.GetComponent<AudioLowPassLogic>();
			if ((bool)component)
			{
				component.IgnoreLowPassSet();
			}
		}
	}

	private void CocoonAudioLoopTick()
	{
		if (cocoonLoopOverrideTimer > 0f)
		{
			cocoonLoopOverrideTimer = Mathf.Max(0f, cocoonLoopOverrideTimer - Time.deltaTime);
		}
		if (cocoonLoopSound == null || cocoonLoopSound.Sounds == null || cocoonLoopSound.Sounds.Length == 0)
		{
			CocoonAudioLoopSourceDestroy();
			cocoonLoopPlayer = null;
			return;
		}
		bool flag = (cocoonLoopOverrideTimer > 0f || cocoonLoopOverrideFrame >= Time.frameCount - 1) && (bool)cocoonLoopPlayer && cocoonLoopPlayer.isLocal && !cocoonLoopPlayer.isDisabled && (bool)cocoonLoopPlayer.localCamera;
		Transform transform = null;
		if ((bool)cocoonLoopPlayer && (bool)cocoonLoopPlayer.localCamera)
		{
			transform = cocoonLoopPlayer.localCamera.GetOverrideTransform();
			if (!transform)
			{
				flag = false;
			}
		}
		if (flag)
		{
			CocoonAudioLoopSourceEnsure(transform.position);
		}
		if (!cocoonLoopSound.Source)
		{
			if (!flag)
			{
				cocoonLoopPlayer = null;
			}
			return;
		}
		if ((bool)transform)
		{
			cocoonLoopSound.Source.transform.position = transform.position;
		}
		cocoonLoopSound.PlayLoop(flag, Mathf.Max(0.01f, cocoonLoopFadeInSpeed), Mathf.Max(0.01f, cocoonLoopFadeOutSpeed));
		if (!flag && !cocoonLoopSound.Source.isPlaying)
		{
			cocoonLoopPlayer = null;
			CocoonAudioLoopSourceDestroy();
		}
	}

	private void CocoonAudioLoopSourceEnsure(Vector3 _position)
	{
		if (!cocoonLoopSound.Source)
		{
			cocoonLoopRuntimeSource = cocoonLoopSound.LoopSourceCreate(_position);
		}
	}

	private void CocoonAudioLoopSourceDestroy()
	{
		if (cocoonLoopSound == null)
		{
			return;
		}
		if ((bool)cocoonLoopRuntimeSource)
		{
			GameObject obj = cocoonLoopRuntimeSource.gameObject;
			cocoonLoopRuntimeSource.Stop();
			cocoonLoopRuntimeSource = null;
			cocoonLoopSound.LoopSourceSet(null);
			if (Application.isPlaying)
			{
				UnityEngine.Object.Destroy(obj);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate(obj);
			}
		}
		else if (!cocoonLoopSound.Source)
		{
			cocoonLoopSound.LoopSourceSet(null);
		}
	}

	private void CocoonAudioLoopStop()
	{
		cocoonLoopOverrideTimer = 0f;
		cocoonLoopOverrideFrame = -1;
		cocoonLoopPlayer = null;
		if ((bool)cocoonLoopRuntimeSource)
		{
			CocoonAudioLoopSourceDestroy();
		}
		else if (cocoonLoopSound != null && (bool)cocoonLoopSound.Source)
		{
			cocoonLoopSound.Source.Stop();
		}
	}

	private void InitializeSimulation()
	{
		if (builtSegmentCount < 2)
		{
			builtSegmentCount = DesiredSegmentCount();
		}
		if (positions == null || positions.Length != builtSegmentCount + 1)
		{
			AllocateSimulationArrays();
		}
		SetRestPose();
		Array.Copy(positions, previousPositions, positions.Length);
		Array.Copy(positions, stepStartPositions, positions.Length);
		Array.Copy(positions, renderPreviousPositions, positions.Length);
		Array.Clear(collisionContactNormals, 0, collisionContactNormals.Length);
		Array.Copy(positions, renderedPositions, positions.Length);
		lastAnchorPosition = base.transform.position;
		FrameAnchorsCapture();
		simulationAccumulator = 0f;
		simulationReady = true;
	}

	private void SetRestPose()
	{
		if (builtSegmentCount < 2)
		{
			builtSegmentCount = DesiredSegmentCount();
		}
		if (positions == null || positions.Length != builtSegmentCount + 1)
		{
			AllocateSimulationArrays();
		}
		if (HasAttachment())
		{
			Vector3 vector = AttachmentPosition();
			for (int i = 0; i < positions.Length; i++)
			{
				positions[i] = Vector3.Lerp(base.transform.position, vector, BoneAlong(i, builtSegmentCount));
			}
			return;
		}
		Vector3 normalized = base.transform.TransformDirection(InitialLocalDirection()).normalized;
		for (int j = 0; j < positions.Length; j++)
		{
			Vector3 position = base.transform.position;
			float num = length * BoneAlong(j, builtSegmentCount);
			positions[j] = position + normalized * num;
		}
	}

	private void CarryWithAnchor(bool _alwaysCarry)
	{
		Vector3 position = base.transform.position;
		Vector3 vector = position - lastAnchorPosition;
		float sqrMagnitude = vector.sqrMagnitude;
		if (simulationReady && sqrMagnitude > 0f && (_alwaysCarry || sqrMagnitude > teleportDistance * teleportDistance))
		{
			for (int i = 0; i < positions.Length; i++)
			{
				positions[i] += vector;
				previousPositions[i] += vector;
				stepStartPositions[i] += vector;
				renderPreviousPositions[i] += vector;
				renderedPositions[i] += vector;
			}
			if (!_alwaysCarry && (extensionState == ExtensionState.Shoot || extensionState == ExtensionState.Whip))
			{
				grabSpring.lastPosition += vector;
				if (extensionState == ExtensionState.Whip)
				{
					whipStartPosition += vector;
					if (whipMotion == WhipMotion.Crack)
					{
						whipControlPosition += vector;
					}
				}
			}
			frameAnchorPosition += vector;
			frameAnchorRotation = base.transform.rotation;
		}
		lastAnchorPosition = position;
	}

	private void SimulateFrame()
	{
		Vector3 position = base.transform.position;
		Quaternion rotation = base.transform.rotation;
		bool flag = HasAttachment();
		Vector3 vector = (flag ? AttachmentPosition() : positions[positions.Length - 1]);
		if (!VectorFinite(vector))
		{
			vector = (VectorFinite(frameAttachmentPosition) ? frameAttachmentPosition : position);
		}
		if (!SimulationStateFinite())
		{
			SimulationRecover(position, rotation, flag, vector);
			return;
		}
		float num = 1f / Mathf.Max(15f, simulationRate);
		float num2 = Mathf.Min(Time.deltaTime, num * (float)Mathf.Max(1, maxSubsteps));
		float num3 = simulationAccumulator;
		simulationAccumulator += num2;
		float num4 = simulationAccumulator;
		int num5 = 0;
		while (num4 >= num && num5 < maxSubsteps)
		{
			num4 -= num;
			num5++;
		}
		Vector3 vector2 = (VectorFinite(frameAnchorPosition) ? frameAnchorPosition : position);
		Quaternion quaternion = (QuaternionFinite(frameAnchorRotation) ? frameAnchorRotation : rotation);
		Vector3 vector3 = (((frameHasAttachment | flag) && VectorFinite(frameAttachmentPosition)) ? frameAttachmentPosition : vector);
		for (int i = 0; i < num5; i++)
		{
			float num6 = Mathf.Clamp((float)(i + 1) * num - num3, 0f, num2);
			float t = ((num2 > 0f) ? (num6 / num2) : 0f);
			SimulateStep(num, Vector3.Lerp(vector2, position, t), Quaternion.Slerp(quaternion, rotation, t), flag, Vector3.Lerp(vector3, vector, t));
		}
		simulationAccumulator = ((num5 >= maxSubsteps) ? Mathf.Min(num4, num) : num4);
		if (!SimulationStateFinite())
		{
			SimulationRecover(position, rotation, flag, vector);
		}
		else
		{
			FrameAnchorsCapture(position, rotation, flag, vector);
		}
	}

	private void FrameAnchorsCapture()
	{
		if (positions != null && positions.Length != 0)
		{
			Vector3 position = base.transform.position;
			Quaternion rotation = base.transform.rotation;
			bool flag = HasAttachment();
			Vector3 vector = (flag ? AttachmentPosition() : positions[positions.Length - 1]);
			if (!VectorFinite(vector))
			{
				vector = position;
			}
			FrameAnchorsCapture(position, rotation, flag, vector);
		}
	}

	private void FrameAnchorsCapture(Vector3 _rootPosition, Quaternion _rootRotation, bool _hasAttachment, Vector3 _attachmentPosition)
	{
		frameAnchorPosition = _rootPosition;
		frameAnchorRotation = _rootRotation;
		frameHasAttachment = _hasAttachment;
		frameAttachmentPosition = _attachmentPosition;
	}

	private bool SimulationStateFinite()
	{
		if (positions == null || previousPositions == null || positions.Length == 0 || positions.Length != previousPositions.Length)
		{
			return false;
		}
		for (int i = 0; i < positions.Length; i++)
		{
			if (!VectorFinite(positions[i]) || !VectorFinite(previousPositions[i]))
			{
				return false;
			}
		}
		return true;
	}

	private void SimulationRecover(Vector3 _rootPosition, Quaternion _rootRotation, bool _hasAttachment, Vector3 _attachmentPosition)
	{
		if (VectorFinite(_rootPosition))
		{
			if (!QuaternionFinite(_rootRotation))
			{
				_rootRotation = Quaternion.identity;
			}
			if (!VectorFinite(_attachmentPosition))
			{
				_attachmentPosition = _rootPosition;
			}
			Vector3 vector = _rootRotation * InitialLocalDirection();
			Vector3 vector2 = (_hasAttachment ? _attachmentPosition : (_rootPosition + vector * Mathf.Max(0.05f, length)));
			for (int i = 0; i < positions.Length; i++)
			{
				positions[i] = Vector3.Lerp(_rootPosition, vector2, BoneAlong(i, builtSegmentCount));
			}
			Array.Copy(positions, previousPositions, positions.Length);
			Array.Copy(positions, stepStartPositions, positions.Length);
			Array.Copy(positions, renderPreviousPositions, positions.Length);
			Array.Copy(positions, renderedPositions, positions.Length);
			Array.Clear(transportedUps, 0, transportedUps.Length);
			Array.Clear(collisionContactNormals, 0, collisionContactNormals.Length);
			lastAnchorPosition = _rootPosition;
			simulationAccumulator = 0f;
			simulationReady = true;
			FrameAnchorsCapture(_rootPosition, _rootRotation, _hasAttachment, _attachmentPosition);
		}
	}

	private static bool VectorFinite(Vector3 _value)
	{
		if (!float.IsNaN(_value.x) && !float.IsInfinity(_value.x) && !float.IsNaN(_value.y) && !float.IsInfinity(_value.y) && !float.IsNaN(_value.z))
		{
			return !float.IsInfinity(_value.z);
		}
		return false;
	}

	private static bool QuaternionFinite(Quaternion _value)
	{
		if (float.IsNaN(_value.x) || float.IsInfinity(_value.x) || float.IsNaN(_value.y) || float.IsInfinity(_value.y) || float.IsNaN(_value.z) || float.IsInfinity(_value.z) || float.IsNaN(_value.w) || float.IsInfinity(_value.w))
		{
			return false;
		}
		return _value.x * _value.x + _value.y * _value.y + _value.z * _value.z + _value.w * _value.w > 1E-06f;
	}

	private void ScaleStateFromAnchor(Vector3[] _state, Vector3 _oldAnchor, Vector3 _newAnchor, float _scale)
	{
		for (int i = 0; i < _state.Length; i++)
		{
			Vector3 vector = _state[i] - _oldAnchor;
			_state[i] = _newAnchor + vector * _scale;
		}
	}

	private void SimulateStep(float _deltaTime, Vector3 _rootPosition, Quaternion _rootRotation, bool _hasAttachment, Vector3 _attachmentPosition)
	{
		float num = Mathf.Pow(Mathf.Clamp01(velocityDamping), _deltaTime * 60f);
		int num2 = (_hasAttachment ? (positions.Length - 1) : positions.Length);
		Array.Copy(positions, renderPreviousPositions, positions.Length);
		if (collideWithWorld)
		{
			Array.Copy(positions, stepStartPositions, positions.Length);
		}
		positions[0] = _rootPosition;
		previousPositions[0] = _rootPosition;
		if (_hasAttachment)
		{
			int num3 = positions.Length - 1;
			positions[num3] = _attachmentPosition;
			previousPositions[num3] = _attachmentPosition;
		}
		for (int i = 1; i < num2; i++)
		{
			Vector3 vector = positions[i];
			Vector3 vector2 = (vector - previousPositions[i]) * num;
			previousPositions[i] = vector;
			Vector3 vector3 = vector + vector2;
			Vector3 vector4 = gravity * (_deltaTime * _deltaTime);
			positions[i] = vector3 + vector4;
		}
		float simulationLength = SimulationLength(_rootPosition, _hasAttachment, _attachmentPosition);
		SolverSegmentLengthsUpdate(simulationLength);
		if (activeMotions.Count > 0)
		{
			ApplyWaveForces(_deltaTime, _rootRotation, num2);
		}
		ApplyGrabLaunchWave(_rootPosition, _rootRotation, _hasAttachment, _attachmentPosition, num2);
		ApplyCrackLoop(_rootPosition, _attachmentPosition, num2);
		SolveDistanceConstraints(constraintIterations, CurlTargetsPrepare(constraintIterations, _rootPosition, _rootRotation, num2), _rootPosition, _rootRotation, _hasAttachment, _attachmentPosition, num2);
		TightenAttached(_deltaTime, _rootPosition, _attachmentPosition, num2);
		if (!_hasAttachment && minimumBendRadius > 0f)
		{
			SolveFreeBendLimits(_rootRotation);
		}
		if (ResolveWorldCollisions(num2))
		{
			for (int j = 1; j < num2; j++)
			{
				previousPositions[j] -= positions[j];
			}
			SolveDistanceConstraints(2, _applyMotionTargets: false, _rootPosition, _rootRotation, _hasAttachment, _attachmentPosition, num2, _applyShape: false);
			for (int k = 1; k < num2; k++)
			{
				previousPositions[k] += positions[k];
			}
		}
		if (activeMotions.Count > 0)
		{
			AdvanceMotions(_deltaTime);
		}
	}

	private void TightenAttached(float _deltaTime, Vector3 _rootPosition, Vector3 _attachmentPosition, int _dynamicPointCount)
	{
		if (extensionState != ExtensionState.Attached || slackLengthOverride > 0f)
		{
			return;
		}
		float t = _deltaTime / Mathf.Max(_deltaTime, grabTightenTimer);
		grabTightenTimer = Mathf.Max(0f, grabTightenTimer - _deltaTime);
		Vector3 vector = Vector3.ProjectOnPlane(attachedWaveOffset, _attachmentPosition - _rootPosition);
		float num = Mathf.Lerp(-0.28f, 1.28f, attachedWaveProgress);
		for (int i = 1; i < _dynamicPointCount; i++)
		{
			float num2 = boneAlongCache[i];
			Vector3 vector2 = Vector3.Lerp(_rootPosition, _attachmentPosition, num2);
			float num3 = Mathf.Abs(num2 - num) / 0.28f;
			if (vector.sqrMagnitude > 0f && num3 < 1f)
			{
				float num4 = 0.5f + 0.5f * Mathf.Cos(num3 * MathF.PI);
				float num5 = Mathf.Sin(num2 * MathF.PI);
				vector2 += vector * (num4 * num5);
			}
			positions[i] = Vector3.Lerp(positions[i], vector2, t);
			previousPositions[i] = Vector3.Lerp(previousPositions[i], vector2, t);
		}
	}

	private void SolverSegmentLengthsUpdate(float _simulationLength)
	{
		float num = Mathf.Max(0f, _simulationLength);
		float num2 = Mathf.Max(0f, minimumBendRadius);
		if (num == solverCachedLength && num2 == solverCachedBendRadius)
		{
			return;
		}
		solverCachedLength = num;
		solverCachedBendRadius = num2;
		for (int i = 1; i < solverSegmentLengths.Length; i++)
		{
			float num3 = boneAlongCache[i] - boneAlongCache[i - 1];
			solverSegmentLengths[i] = num * num3;
		}
		for (int j = 1; j < solverBendWeights.Length - 1; j++)
		{
			float num4 = solverSegmentLengths[j];
			float num5 = solverSegmentLengths[j + 1];
			solverBendWeights[j] = num4 / Mathf.Max(1E-06f, num4 + num5);
			if (num2 <= 0f)
			{
				solverBendAngles[j] = MathF.PI;
				solverBendCosines[j] = -1f;
				continue;
			}
			float num6 = num4 + num5;
			float num7 = 4f * num2;
			float num8 = 2f * Mathf.Atan(num6 / num7);
			solverBendAngles[j] = num8;
			solverBendCosines[j] = Mathf.Cos(num8);
		}
	}

	private void SolveDistanceConstraints(int _iterations, bool _applyMotionTargets, Vector3 _rootPosition, Quaternion _rootRotation, bool _hasAttachment, Vector3 _attachmentPosition, int _dynamicPointCount, bool _applyShape = true)
	{
		float num = 0f;
		if (_applyShape)
		{
			float f = 1f - Mathf.Clamp01(bendStiffness);
			float p = 1f / (float)Mathf.Max(1, _iterations);
			num = 1f - Mathf.Pow(f, p);
		}
		float num2 = 0f;
		if (_applyShape && (extensionState != ExtensionState.Attached || slackLengthOverride > 0f))
		{
			num2 = rootDirectionStiffness * (_hasAttachment ? (1f - Mathf.Clamp01(tension)) : 1f);
		}
		int num3 = Mathf.Min(Mathf.Max(1, rootTransitionBones), positions.Length - 1);
		Vector3 normalized = (_rootRotation * InitialLocalDirection()).normalized;
		for (int i = 1; i <= num3; i++)
		{
			float num4 = 1f - (float)(i - 1) / (float)num3;
			float num5 = Mathf.Clamp01(num2 * num4 * num4);
			float f2 = 1f - num5;
			float p2 = 1f / (float)Mathf.Max(1, _iterations);
			solverRootStiffness[i] = 1f - Mathf.Pow(f2, p2);
		}
		for (int j = 0; j < _iterations; j++)
		{
			positions[0] = _rootPosition;
			if (_hasAttachment)
			{
				positions[positions.Length - 1] = _attachmentPosition;
			}
			if (_applyMotionTargets)
			{
				ApplyCurlTargets(_dynamicPointCount);
			}
			if (_hasAttachment)
			{
				positions[positions.Length - 1] = _attachmentPosition;
			}
			if (num2 > 0f)
			{
				for (int k = 1; k <= num3; k++)
				{
					Vector3 vector = positions[k - 1] + normalized * solverSegmentLengths[k];
					positions[k] = Vector3.Lerp(positions[k], vector, solverRootStiffness[k]);
				}
			}
			if (num > 0f)
			{
				for (int l = 1; l < positions.Length - 1; l++)
				{
					Vector3 vector2 = Vector3.Lerp(positions[l - 1], positions[l + 1], solverBendWeights[l]);
					positions[l] = Vector3.Lerp(positions[l], vector2, num);
				}
			}
			if (_applyShape && minimumBendRadius > 0f)
			{
				bool reverse = j % 2 != 0;
				SolveBendLimits(_dynamicPointCount, _rootRotation, reverse);
			}
			for (int m = 1; m < positions.Length; m++)
			{
				Vector3 vector3 = positions[m] - positions[m - 1];
				float magnitude = vector3.magnitude;
				if (magnitude <= 1E-05f)
				{
					continue;
				}
				float num6 = solverSegmentLengths[m];
				if (_applyShape || !(magnitude <= num6))
				{
					float num7 = (magnitude - num6) / magnitude;
					if (m == 1)
					{
						positions[m] -= vector3 * num7;
						continue;
					}
					if (_hasAttachment && m == positions.Length - 1)
					{
						positions[m - 1] += vector3 * num7;
						continue;
					}
					Vector3 vector4 = vector3 * (num7 * 0.5f);
					positions[m - 1] += vector4;
					positions[m] -= vector4;
				}
			}
			positions[0] = _rootPosition;
			if (_hasAttachment)
			{
				positions[positions.Length - 1] = _attachmentPosition;
			}
		}
		positions[0] = _rootPosition;
		if (_hasAttachment)
		{
			positions[positions.Length - 1] = _attachmentPosition;
		}
	}

	private void SolveFreeBendLimits(Quaternion _rootRotation)
	{
		Vector3 vector = (_rootRotation * InitialLocalDirection()).normalized;
		for (int i = 1; i < positions.Length; i++)
		{
			Vector3 vector2 = positions[i] - positions[i - 1];
			if (vector2.sqrMagnitude <= 1E-10f)
			{
				vector2 = vector;
			}
			else
			{
				vector2.Normalize();
			}
			if (i > 1)
			{
				float num = solverBendCosines[i - 1];
				float num2 = Vector3.Dot(vector, vector2);
				if (num2 < num)
				{
					Vector3 rhs = vector2 - vector * num2;
					if (rhs.sqrMagnitude <= 1E-08f)
					{
						rhs = renderPreviousPositions[i] - renderPreviousPositions[i - 1];
						rhs -= vector * Vector3.Dot(vector, rhs);
						if (rhs.sqrMagnitude <= 1E-08f)
						{
							rhs = Vector3.ProjectOnPlane(_rootRotation * Vector3.up, vector);
						}
						if (rhs.sqrMagnitude <= 1E-08f)
						{
							rhs = Vector3.ProjectOnPlane(_rootRotation * Vector3.right, vector);
						}
					}
					Vector3 vector3 = vector * num;
					Vector3 normalized = rhs.normalized;
					float num3 = Mathf.Sqrt(Mathf.Max(0f, 1f - num * num));
					vector2 = vector3 + normalized * num3;
				}
			}
			Vector3 vector4 = positions[i - 1] + vector2 * solverSegmentLengths[i] - positions[i];
			float num4 = solverSegmentLengths[i] * 0.25f;
			if (vector4.sqrMagnitude > num4 * num4)
			{
				vector4 = vector4.normalized * num4;
			}
			positions[i] += vector4;
			previousPositions[i] += vector4;
			vector = positions[i] - positions[i - 1];
			if (vector.sqrMagnitude <= 1E-10f)
			{
				vector = vector2;
			}
			else
			{
				vector.Normalize();
			}
		}
	}

	private void SolveBendLimits(int _dynamicPointCount, Quaternion _rootRotation, bool _reverse)
	{
		int num = ((!_reverse) ? 1 : (positions.Length - 2));
		int num2 = ((!_reverse) ? (positions.Length - 1) : 0);
		int num3 = ((!_reverse) ? 1 : (-1));
		for (int i = num; i != num2; i += num3)
		{
			Vector3 vector = positions[i] - positions[i - 1];
			Vector3 rhs = positions[i + 1] - positions[i];
			float sqrMagnitude = vector.sqrMagnitude;
			float sqrMagnitude2 = rhs.sqrMagnitude;
			if (sqrMagnitude <= 1E-10f || sqrMagnitude2 <= 1E-10f)
			{
				continue;
			}
			float num4 = Vector3.Dot(vector, rhs);
			float num5 = solverBendCosines[i];
			float num6 = num5 * num5 * sqrMagnitude * sqrMagnitude2;
			if ((num4 >= 0f && (num5 <= 0f || num4 * num4 >= num6)) || (num4 < 0f && num5 < 0f && num4 * num4 <= num6))
			{
				continue;
			}
			float num7 = 1f / Mathf.Sqrt(sqrMagnitude);
			float num8 = 1f / Mathf.Sqrt(sqrMagnitude2);
			vector *= num7;
			rhs *= num8;
			float num9 = Mathf.Acos(Mathf.Clamp(Vector3.Dot(vector, rhs), -1f, 1f));
			Vector3 lhs = Vector3.Cross(vector, rhs);
			if (lhs.sqrMagnitude <= 1E-08f)
			{
				lhs = Vector3.Cross(renderPreviousPositions[i] - renderPreviousPositions[i - 1], renderPreviousPositions[i + 1] - renderPreviousPositions[i]);
				lhs -= vector * Vector3.Dot(lhs, vector);
				if (lhs.sqrMagnitude <= 1E-08f)
				{
					lhs = Vector3.Cross(vector, _rootRotation * Vector3.up);
				}
				if (lhs.sqrMagnitude <= 1E-08f)
				{
					lhs = Vector3.Cross(vector, _rootRotation * Vector3.right);
				}
			}
			lhs.Normalize();
			Vector3 vector2 = Vector3.Cross(lhs, vector) * num7;
			Vector3 vector3 = Vector3.Cross(lhs, rhs) * num8;
			Vector3 vector4 = -vector2 - vector3;
			float num10 = ((i > 1) ? 1f : 0f);
			float num11 = ((i + 1 < _dynamicPointCount) ? 1f : 0f);
			float num12 = vector2.sqrMagnitude * num10;
			float sqrMagnitude3 = vector4.sqrMagnitude;
			float num13 = vector3.sqrMagnitude * num11;
			float num14 = num12 + sqrMagnitude3 + num13;
			if (!(num14 <= 1E-06f))
			{
				float num15 = (num9 - solverBendAngles[i]) / num14;
				float num16 = num15 * num15 * Mathf.Max(num12, Mathf.Max(sqrMagnitude3, num13));
				float num17 = 0.5f / Mathf.Max(num7, num8);
				if (num16 > num17 * num17)
				{
					num15 *= num17 / Mathf.Sqrt(num16);
				}
				positions[i - 1] -= vector2 * (num15 * num10);
				positions[i] -= vector4 * num15;
				positions[i + 1] -= vector3 * (num15 * num11);
			}
		}
	}

	private void ApplyWaveForces(float _deltaTime, Quaternion _rootRotation, int _dynamicPointCount)
	{
		foreach (ActiveMotion activeMotion in activeMotions)
		{
			MotionPreset preset = activeMotion.preset;
			if (preset != null && preset.type == MotionType.Wave)
			{
				float time = Mathf.Clamp01(activeMotion.age / Mathf.Max(0.01f, preset.duration));
				float num = EvaluateCurve(preset.envelope, time, 1f);
				Vector3 vector = ((preset.localDirection.sqrMagnitude > 0.0001f) ? preset.localDirection.normalized : Vector3.right);
				Vector3 normalized = (_rootRotation * vector).normalized;
				for (int i = 1; i < _dynamicPointCount; i++)
				{
					float num2 = BoneAlong(i, builtSegmentCount);
					float num3 = EvaluateCurve(preset.alongTentacle, num2, num2);
					float num4 = num2 * preset.spatialWaves * MathF.PI * 2f;
					float num5 = activeMotion.age * preset.frequency * MathF.PI * 2f;
					float num6 = Mathf.Sin(num4 - num5) * preset.strength * num * num3;
					Vector3 vector2 = normalized * num6;
					positions[i] += vector2 * (_deltaTime * _deltaTime);
				}
			}
		}
	}

	private void ApplyGrabLaunchWave(Vector3 _rootPosition, Quaternion _rootRotation, bool _hasAttachment, Vector3 _attachmentPosition, int _dynamicPointCount)
	{
		if (grabLaunchWaveAmount <= 0.0001f || !_hasAttachment)
		{
			return;
		}
		Vector3 lhs = _attachmentPosition - _rootPosition;
		float magnitude = lhs.magnitude;
		if (!(magnitude <= 0.0001f))
		{
			lhs /= magnitude;
			Vector3 vector = Vector3.Cross(lhs, _rootRotation * Vector3.up);
			if (vector.sqrMagnitude <= 0.0001f)
			{
				vector = Vector3.Cross(lhs, _rootRotation * Vector3.right);
			}
			vector.Normalize();
			Vector3 normalized = Vector3.Cross(lhs, vector).normalized;
			float num = Mathf.SmoothStep(0f, 1f, grabLaunchWaveAmount);
			float num2 = magnitude * grabLaunchWaveStrength * num;
			float num3 = grabLaunchWaveTime * grabLaunchWaveFrequency * MathF.PI * 2f;
			float t = Mathf.Clamp01(num * 0.9f);
			for (int i = 1; i < _dynamicPointCount; i++)
			{
				float num4 = BoneAlong(i, builtSegmentCount);
				float num5 = Mathf.Sin(num4 * MathF.PI) * Mathf.Lerp(0.45f, 1f, num4);
				float num6 = num4 * grabLaunchSpatialWaves * MathF.PI * 2f - num3;
				Vector3 vector2 = vector * Mathf.Sin(num6) + normalized * (Mathf.Cos(num6 * 0.73f) * 0.28f);
				Vector3 vector3 = Vector3.Lerp(_rootPosition, _attachmentPosition, num4) + vector2 * (num2 * num5);
				Vector3 vector4 = positions[i];
				positions[i] = Vector3.Lerp(vector4, vector3, t);
				previousPositions[i] += positions[i] - vector4;
			}
		}
	}

	private void ApplyCrackLoop(Vector3 _rootPosition, Vector3 _tipPosition, int _dynamicPointCount)
	{
		if (extensionState != ExtensionState.Whip || whipMotion != WhipMotion.Crack)
		{
			return;
		}
		float num = Mathf.Clamp01(whipTimer / Mathf.Max(0.1f, whipDuration));
		if (!(num <= 0f) && !(num >= 1f))
		{
			Vector3 normalized = (GrabAnchorPosition() - _rootPosition).normalized;
			for (int i = 1; i < _dynamicPointCount; i++)
			{
				float num2 = BoneAlong(i, builtSegmentCount);
				Vector3 vector = SemiTentacleCrackPath.LoopOffset(normalized, whipLoopDirection, whipCrackDistance, num, num2);
				Vector3 vector2 = Vector3.Lerp(_rootPosition, _tipPosition, num2) + vector;
				Vector3 vector3 = positions[i];
				float t = Mathf.Clamp01(num / 0.18f) * 0.75f;
				positions[i] = Vector3.Lerp(vector3, vector2, t);
				previousPositions[i] += positions[i] - vector3;
			}
		}
	}

	private bool CurlTargetsPrepare(int _iterations, Vector3 _rootPosition, Quaternion _rootRotation, int _dynamicPointCount)
	{
		curlMotionPoseCount = 0;
		foreach (ActiveMotion activeMotion in activeMotions)
		{
			MotionPreset preset = activeMotion.preset;
			if (preset == null || preset.type != MotionType.Curl)
			{
				continue;
			}
			float time = Mathf.Clamp01(activeMotion.age / Mathf.Max(0.01f, preset.duration));
			float num = EvaluateCurve(preset.envelope, time, 1f);
			float num2 = Mathf.Clamp(preset.strength * num, -1.5f, 1.5f);
			if (!(Mathf.Abs(num2) <= 0.0001f))
			{
				if (curlMotionPoseCount >= curlMotionPoses.Count)
				{
					curlMotionPoses.Add(new CurlMotionPose());
				}
				CurlMotionPose curlMotionPose = curlMotionPoses[curlMotionPoseCount];
				if (curlMotionPose.targets == null || curlMotionPose.targets.Length != positions.Length)
				{
					curlMotionPose.targets = new Vector3[positions.Length];
					curlMotionPose.weights = new float[positions.Length];
				}
				Vector3 vector = ((preset.localDirection.sqrMagnitude > 0.0001f) ? preset.localDirection.normalized : Vector3.right);
				Vector3 normalized = (_rootRotation * vector).normalized;
				Vector3 normalized2 = (_rootRotation * InitialLocalDirection()).normalized;
				float num3 = Mathf.Clamp01(preset.shapeStiffness * Mathf.Abs(num));
				float f = 1f - num3;
				float p = 1f / (float)Mathf.Max(1, _iterations);
				float num4 = 1f - Mathf.Pow(f, p);
				curlMotionPose.targets[0] = _rootPosition;
				for (int i = 1; i < _dynamicPointCount; i++)
				{
					float num5 = (boneAlongCache[i - 1] + boneAlongCache[i]) * 0.5f;
					Vector3 vector2 = Quaternion.AngleAxis((0f - preset.curlTurns) * 360f * num5 * num2, normalized) * normalized2;
					curlMotionPose.targets[i] = curlMotionPose.targets[i - 1] + vector2 * solverSegmentLengths[i];
					float num6 = boneAlongCache[i];
					float num7 = EvaluateCurve(preset.alongTentacle, num6, num6);
					curlMotionPose.weights[i] = num4 * num7;
				}
				curlMotionPoseCount++;
			}
		}
		return curlMotionPoseCount > 0;
	}

	private void ApplyCurlTargets(int _dynamicPointCount)
	{
		for (int i = 0; i < curlMotionPoseCount; i++)
		{
			CurlMotionPose curlMotionPose = curlMotionPoses[i];
			for (int j = 1; j < _dynamicPointCount; j++)
			{
				positions[j] = Vector3.Lerp(positions[j], curlMotionPose.targets[j], curlMotionPose.weights[j]);
			}
		}
	}

	private void AdvanceMotions(float _deltaTime)
	{
		for (int num = activeMotions.Count - 1; num >= 0; num--)
		{
			ActiveMotion activeMotion = activeMotions[num];
			activeMotion.age += _deltaTime;
			if (activeMotion.preset == null || activeMotion.age >= Mathf.Max(0.01f, activeMotion.preset.duration))
			{
				activeMotions.RemoveAt(num);
			}
		}
	}

	private bool ResolveWorldCollisions(int _dynamicPointCount)
	{
		if (!collideWithWorld || _dynamicPointCount <= 1)
		{
			return false;
		}
		float collisionRadius = CollisionRadius();
		Bounds bounds = CollisionTravelBounds(_dynamicPointCount, collisionRadius);
		Transform ignoreRoot = CollisionIgnoreRoot();
		if (collisionLight)
		{
			if (!Physics.CheckBox(bounds.center, bounds.extents, Quaternion.identity, collisionLightLayers, QueryTriggerInteraction.Ignore))
			{
				Array.Clear(collisionContactNormals, 0, collisionContactNormals.Length);
				return false;
			}
			return ResolveWorldCollisionsLight(_dynamicPointCount, collisionRadius, ignoreRoot);
		}
		int num = CollisionCandidates(bounds, ignoreRoot);
		if (num == 0)
		{
			return false;
		}
		Vector3 supportNormal = -gravity.normalized;
		bool result = false;
		for (int i = 1; i < _dynamicPointCount; i++)
		{
			if (CollisionPointResolve(i, collisionRadius, num, ignoreRoot, supportNormal))
			{
				result = true;
			}
		}
		return result;
	}

	private Bounds CollisionTravelBounds(int _dynamicPointCount, float _collisionRadius)
	{
		Vector3 vector = stepStartPositions[1];
		Vector3 vector2 = vector;
		for (int i = 1; i < _dynamicPointCount; i++)
		{
			Vector3 rhs = Vector3.Min(stepStartPositions[i], positions[i]);
			vector = Vector3.Min(vector, rhs);
			Vector3 rhs2 = Vector3.Max(stepStartPositions[i], positions[i]);
			vector2 = Vector3.Max(vector2, rhs2);
		}
		Vector3 center = (vector + vector2) * 0.5f;
		Vector3 vector3 = vector2 - vector;
		Vector3 vector4 = Vector3.one * (_collisionRadius * 4f);
		return new Bounds(center, vector3 + vector4);
	}

	private int CollisionCandidates(Bounds _bounds, Transform _ignoreRoot)
	{
		int num;
		for (num = Physics.OverlapBoxNonAlloc(_bounds.center, _bounds.extents, collisionOverlaps, Quaternion.identity, collisionLayers, QueryTriggerInteraction.Ignore); num == collisionOverlaps.Length; num = Physics.OverlapBoxNonAlloc(_bounds.center, _bounds.extents, collisionOverlaps, Quaternion.identity, collisionLayers, QueryTriggerInteraction.Ignore))
		{
			Array.Resize(ref collisionOverlaps, collisionOverlaps.Length * 2);
		}
		if (collisionBounds.Length < collisionOverlaps.Length)
		{
			Array.Resize(ref collisionBounds, collisionOverlaps.Length);
		}
		int num2 = 0;
		for (int i = 0; i < num; i++)
		{
			Collider collider = collisionOverlaps[i];
			if ((bool)collider && (!_ignoreRoot || !collider.transform.IsChildOf(_ignoreRoot)))
			{
				collisionOverlaps[num2] = collider;
				collisionBounds[num2] = collider.bounds;
				num2++;
			}
		}
		Array.Clear(collisionOverlaps, num2, collisionOverlaps.Length - num2);
		return num2;
	}

	private bool CollisionPointResolve(int _index, float _radius, int _candidateCount, Transform _ignoreRoot, Vector3 _supportNormal)
	{
		Vector3 _position = stepStartPositions[_index];
		Vector3 vector = positions[_index];
		if (!CollisionPointNearby(_position, vector, _radius, _candidateCount))
		{
			return false;
		}
		Vector3 _velocity = vector - previousPositions[_index];
		float _friction = Mathf.Clamp01(collisionFriction);
		float num = Mathf.Max(0.0001f, _radius * 0.01f);
		bool flag = CollisionOverlapResolve(ref _position, ref _velocity, ref _friction, _radius, num, _candidateCount, _supportNormal);
		Vector3 vector2 = _position - stepStartPositions[_index];
		vector += vector2;
		for (int i = 0; i < 3; i++)
		{
			Vector3 vector3 = vector - _position;
			float magnitude = vector3.magnitude;
			if (magnitude <= 1E-05f)
			{
				break;
			}
			Vector3 vector4 = vector3 / magnitude;
			if (!CollisionSweep(_position, vector4, magnitude, _radius, _ignoreRoot, out var _hit))
			{
				_position = vector;
				break;
			}
			flag = true;
			float num2 = Mathf.Max(0f, _hit.distance - num);
			_position += vector4 * num2;
			Vector3 vector5 = vector - _position;
			float num3 = Mathf.Min(0f, Vector3.Dot(vector5, _hit.normal));
			vector5 -= _hit.normal * num3;
			vector = _position + vector5;
			CollisionVelocityResolve(ref _velocity, _hit.normal, ref _friction);
		}
		if (CollisionOverlapResolve(ref _position, ref _velocity, ref _friction, _radius, num, _candidateCount, _supportNormal))
		{
			flag = true;
		}
		if (!flag)
		{
			return false;
		}
		CollisionPointApply(_index, _position, _velocity, _radius);
		return true;
	}

	private bool CollisionPointNearby(Vector3 _from, Vector3 _target, float _radius, int _candidateCount)
	{
		Vector3 center = (_from + _target) * 0.5f;
		Vector3 vector = Vector3.Max(_from, _target) - Vector3.Min(_from, _target);
		Vector3 vector2 = Vector3.one * (_radius * 2f);
		Bounds bounds = new Bounds(center, vector + vector2);
		for (int i = 0; i < _candidateCount; i++)
		{
			if (bounds.Intersects(collisionBounds[i]))
			{
				return true;
			}
		}
		return false;
	}

	private bool CollisionSweep(Vector3 _origin, Vector3 _direction, float _distance, float _radius, Transform _ignoreRoot, out RaycastHit _hit)
	{
		int num;
		for (num = Physics.SphereCastNonAlloc(_origin, _radius, _direction, collisionHits, _distance, collisionLayers, QueryTriggerInteraction.Ignore); num == collisionHits.Length; num = Physics.SphereCastNonAlloc(_origin, _radius, _direction, collisionHits, _distance, collisionLayers, QueryTriggerInteraction.Ignore))
		{
			Array.Resize(ref collisionHits, collisionHits.Length * 2);
		}
		return CollisionNearestHit(num, _ignoreRoot, out _hit);
	}

	private bool CollisionNearestHit(int _count, Transform _ignoreRoot, out RaycastHit _hit)
	{
		_hit = default;
		float num = float.PositiveInfinity;
		for (int i = 0; i < _count; i++)
		{
			RaycastHit raycastHit = collisionHits[i];
			Collider collider = raycastHit.collider;
			if ((bool)collider && (!_ignoreRoot || !collider.transform.IsChildOf(_ignoreRoot)) && !(raycastHit.distance >= num))
			{
				num = raycastHit.distance;
				_hit = raycastHit;
			}
		}
		return num < float.PositiveInfinity;
	}

	private bool CollisionOverlapResolve(ref Vector3 _position, ref Vector3 _velocity, ref float _friction, float _radius, float _skin, int _candidateCount, Vector3 _supportNormal)
	{
		Vector3 startPosition = _position;
		bool result = false;
		for (int i = 0; i < 2; i++)
		{
			bool flag = false;
			for (int j = 0; j < _candidateCount; j++)
			{
				if (!(collisionBounds[j].SqrDistance(_position) >= _radius * _radius))
				{
					Collider collider = collisionOverlaps[j];
					Transform transform = collider.transform;
					if ((Physics.ComputePenetration(CollisionProbeGet(_radius), _position, Quaternion.identity, collider, transform.position, transform.rotation, out var direction, out var distance) || (i <= 0 && CollisionMeshSupport(collider, _position, _supportNormal, _radius, _skin, out direction, out distance))) && !(distance <= 0f))
					{
						_position += direction * (distance + _skin);
						CollisionVelocityResolve(ref _velocity, direction, ref _friction);
						flag = true;
						result = true;
					}
				}
			}
			if (!flag)
			{
				break;
			}
		}
		if (CollisionMeshSupportRestore(ref _position, ref _velocity, ref _friction, startPosition, _supportNormal, _radius, _skin, _candidateCount))
		{
			result = true;
		}
		return result;
	}

	private bool CollisionMeshSupportRestore(ref Vector3 _position, ref Vector3 _velocity, ref float _friction, Vector3 _startPosition, Vector3 _supportNormal, float _radius, float _skin, int _candidateCount)
	{
		float num = Vector3.Dot(_startPosition - _position, _supportNormal);
		if (num <= _skin)
		{
			return false;
		}
		float num2 = _radius + _skin + num;
		Vector3 origin = _position + _supportNormal * num2;
		Ray ray = new Ray(origin, -_supportNormal);
		float num3 = _radius * 2f + _skin + num;
		RaycastHit raycastHit = default;
		for (int i = 0; i < _candidateCount; i++)
		{
			if (collisionOverlaps[i] is MeshCollider { convex: false } meshCollider && collisionBounds[i].IntersectRay(ray, out var distance) && !(distance > num3) && meshCollider.Raycast(ray, out var hitInfo, num3) && !(Vector3.Dot(hitInfo.normal, _supportNormal) <= 0f))
			{
				raycastHit = hitInfo;
				num3 = hitInfo.distance;
			}
		}
		if (!raycastHit.collider)
		{
			return false;
		}
		float num4 = Vector3.Dot(_position - raycastHit.point, raycastHit.normal);
		float num5 = _radius - num4;
		if (num5 <= 0f)
		{
			return false;
		}
		_position += raycastHit.normal * (num5 + _skin);
		CollisionVelocityResolve(ref _velocity, raycastHit.normal, ref _friction);
		return true;
	}

	private bool CollisionMeshSupport(Collider _collider, Vector3 _position, Vector3 _supportNormal, float _radius, float _skin, out Vector3 _normal, out float _depth)
	{
		_normal = Vector3.zero;
		_depth = 0f;
		if (!(_collider is MeshCollider { convex: false } meshCollider) || _supportNormal == Vector3.zero)
		{
			return false;
		}
		float num = _radius + _skin;
		Vector3 origin = _position + _supportNormal * num;
		Ray ray = new Ray(origin, -_supportNormal);
		float maxDistance = _radius * 2f + _skin;
		if (!meshCollider.Raycast(ray, out var hitInfo, maxDistance))
		{
			return false;
		}
		_normal = hitInfo.normal;
		float num2 = Vector3.Dot(_position - hitInfo.point, _normal);
		_depth = _radius - num2;
		return _depth > 0f;
	}

	private SphereCollider CollisionProbeGet(float _radius)
	{
		if (!sharedCollisionProbe)
		{
			collisionProbeUsers = 0;
			GameObject gameObject = new GameObject("Tentacle Collision Probe");
			Rigidbody rigidbody = gameObject.AddComponent<Rigidbody>();
			rigidbody.isKinematic = true;
			rigidbody.useGravity = false;
			rigidbody.detectCollisions = false;
			sharedCollisionProbe = gameObject.AddComponent<SphereCollider>();
			sharedCollisionProbe.isTrigger = true;
			if (Application.isPlaying)
			{
				UnityEngine.Object.DontDestroyOnLoad(gameObject);
			}
		}
		if (collisionProbe != sharedCollisionProbe)
		{
			collisionProbe = sharedCollisionProbe;
			collisionProbeUsers++;
		}
		if (collisionProbe.radius != _radius)
		{
			collisionProbe.radius = _radius;
		}
		return collisionProbe;
	}

	private void CollisionProbeDestroy()
	{
		SphereCollider sphereCollider = collisionProbe;
		collisionProbe = null;
		if ((bool)sphereCollider && !(sphereCollider != sharedCollisionProbe))
		{
			collisionProbeUsers--;
			if (collisionProbeUsers <= 0)
			{
				CollisionProbeSharedDestroy();
			}
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void CollisionProbeSharedDestroy()
	{
		SphereCollider sphereCollider = sharedCollisionProbe;
		sharedCollisionProbe = null;
		collisionProbeUsers = 0;
		if ((bool)sphereCollider)
		{
			if (Application.isPlaying)
			{
				UnityEngine.Object.Destroy(sphereCollider.gameObject);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate(sphereCollider.gameObject);
			}
		}
	}

	private void CollisionVelocityResolve(ref Vector3 _velocity, Vector3 _normal, ref float _friction)
	{
		float num = Mathf.Max(0f, Vector3.Dot(_velocity, _normal));
		Vector3 vector = _normal * num;
		Vector3 vector2 = Vector3.ProjectOnPlane(_velocity, _normal) * (1f - _friction);
		_velocity = vector + vector2;
		_friction = 0f;
	}

	private bool ResolveWorldCollisionsLight(int _dynamicPointCount, float _collisionRadius, Transform _ignoreRoot)
	{
		bool result = false;
		Vector3 vector = -gravity.normalized;
		for (int i = 1; i < _dynamicPointCount; i++)
		{
			if (CollisionLightTravelHit(i, _collisionRadius, _ignoreRoot, out var _hit) && CollisionLightPointResolve(i, _hit, _collisionRadius))
			{
				result = true;
				continue;
			}
			Vector3 vector2 = collisionContactNormals[i];
			if (vector2 == Vector3.zero)
			{
				vector2 = vector;
			}
			if (vector2 != Vector3.zero && CollisionLightSurfaceHit(i, vector2, _collisionRadius, _ignoreRoot, out var _hit2) && CollisionLightPointResolve(i, _hit2, _collisionRadius))
			{
				result = true;
			}
			else
			{
				collisionContactNormals[i] = Vector3.zero;
			}
		}
		return result;
	}

	private bool CollisionLightTravelHit(int _index, float _collisionRadius, Transform _ignoreRoot, out RaycastHit _hit)
	{
		_hit = default;
		Vector3 vector = stepStartPositions[_index];
		Vector3 vector2 = positions[_index] - vector;
		float magnitude = vector2.magnitude;
		if (magnitude <= 1E-05f)
		{
			return false;
		}
		Vector3 direction = vector2 / magnitude;
		float num = magnitude + _collisionRadius;
		return CollisionLightRay(vector, direction, num, _ignoreRoot, out _hit);
	}

	private bool CollisionLightSurfaceHit(int _index, Vector3 _normal, float _collisionRadius, Transform _ignoreRoot, out RaycastHit _hit)
	{
		Vector3 origin = positions[_index] + _normal * _collisionRadius;
		Vector3 direction = -_normal;
		float num = _collisionRadius * 3f;
		return CollisionLightRay(origin, direction, num, _ignoreRoot, out _hit);
	}

	private bool CollisionLightRay(Vector3 _origin, Vector3 _direction, float _length, Transform _ignoreRoot, out RaycastHit _hit)
	{
		if (!Physics.Raycast(_origin, _direction, out _hit, _length, collisionLightLayers, QueryTriggerInteraction.Ignore))
		{
			return false;
		}
		if (!_ignoreRoot || !_hit.collider.transform.IsChildOf(_ignoreRoot))
		{
			return true;
		}
		int num;
		for (num = Physics.RaycastNonAlloc(_origin, _direction, collisionHits, _length, collisionLightLayers, QueryTriggerInteraction.Ignore); num == collisionHits.Length; num = Physics.RaycastNonAlloc(_origin, _direction, collisionHits, _length, collisionLightLayers, QueryTriggerInteraction.Ignore))
		{
			Array.Resize(ref collisionHits, collisionHits.Length * 2);
		}
		return CollisionNearestHit(num, _ignoreRoot, out _hit);
	}

	private bool CollisionLightPointResolve(int _index, RaycastHit _hit, float _collisionRadius)
	{
		Vector3 normal = _hit.normal;
		float num = Vector3.Dot(positions[_index] - _hit.point, normal);
		float num2 = _collisionRadius - num;
		if (num2 < -0.0001f)
		{
			return false;
		}
		collisionContactNormals[_index] = normal;
		if (num2 <= 0f)
		{
			return true;
		}
		Vector3 vector = positions[_index] - previousPositions[_index];
		float num3 = Vector3.Dot(vector, normal);
		Vector3 vector2 = vector - normal * num3;
		float magnitude = vector2.magnitude;
		float num4 = 0f;
		if (magnitude > 1E-05f)
		{
			float num5 = collisionLightFriction * num2;
			num4 = Mathf.Min(1f, num5 / magnitude);
		}
		Vector3 resolvedPosition = positions[_index] + normal * num2;
		Vector3 vector3 = vector2 * (1f - num4);
		Vector3 vector4 = normal * Mathf.Max(0f, num3);
		Vector3 resolvedVelocity = vector3 + vector4;
		CollisionPointApply(_index, resolvedPosition, resolvedVelocity, _collisionRadius);
		return true;
	}

	private void CollisionPointApply(int _index, Vector3 _resolvedPosition, Vector3 _resolvedVelocity, float _radius)
	{
		Vector3 vector = _resolvedPosition - positions[_index];
		float magnitude = vector.magnitude;
		if (!(magnitude <= 1E-06f))
		{
			float num = _radius * 0.1f;
			float num2 = magnitude / (magnitude + num);
			Vector3 vector2 = vector / magnitude;
			Vector3 lhs = positions[_index] - stepStartPositions[_index];
			float num3 = Mathf.Max(0f, 0f - Vector3.Dot(lhs, vector2));
			float num4 = _radius * 30f / Mathf.Max(15f, simulationRate);
			float num5 = magnitude * num2;
			float num6 = num3 + num4;
			float num7 = Mathf.Min(num5, num6);
			Vector3 vector3 = Vector3.Lerp(positions[_index] - previousPositions[_index], _resolvedVelocity, num2);
			positions[_index] += vector2 * num7;
			previousPositions[_index] = positions[_index] - vector3;
		}
	}

	private float CollisionRadius()
	{
		return radius * Mathf.Max(0.1f, collisionRadiusScale);
	}

	private void CollisionOwnerCache()
	{
		Rigidbody componentInParent = GetComponentInParent<Rigidbody>(includeInactive: true);
		collisionOwnerRoot = (componentInParent ? componentInParent.transform : base.transform);
	}

	private Transform CollisionIgnoreRoot()
	{
		if ((bool)collisionIgnoreRoot)
		{
			return collisionIgnoreRoot;
		}
		if (!collisionOwnerRoot)
		{
			return base.transform;
		}
		return collisionOwnerRoot;
	}

	private void AddImpulse(Vector3 _worldVelocity, AnimationCurve _distribution)
	{
		if (!simulationReady)
		{
			InitializeSimulation();
		}
		float num = 1f / Mathf.Max(15f, simulationRate);
		int num2 = DynamicPointCount();
		for (int i = 1; i < num2; i++)
		{
			float num3 = BoneAlong(i, builtSegmentCount);
			float num4 = (_distribution?.Evaluate(num3) ?? (num3 * num3)) * num;
			Vector3 vector = _worldVelocity * num4;
			previousPositions[i] -= vector;
		}
	}

	private void UpdateBoneTransforms(bool _interpolateSimulation = false)
	{
		if (generatedBones == null || positions == null || generatedBones.Length != (positions.Length - 1) * 2 + 1)
		{
			return;
		}
		Vector3[] array = positions;
		if (_interpolateSimulation && renderPreviousPositions != null && renderedPositions != null && renderPreviousPositions.Length == positions.Length && renderedPositions.Length == positions.Length)
		{
			float num = 1f / Mathf.Max(15f, simulationRate);
			float t = Mathf.Clamp01(simulationAccumulator / num);
			Vector3 vector = Vector3.Lerp(renderPreviousPositions[0], positions[0], t);
			Vector3 vector2 = base.transform.position - vector;
			for (int i = 0; i < positions.Length; i++)
			{
				Vector3 vector3 = Vector3.Lerp(renderPreviousPositions[i], positions[i], t);
				renderedPositions[i] = vector3 + vector2;
			}
			array = renderedPositions;
		}
		if (HasAttachment())
		{
			array[^1] = AttachmentPosition();
		}
		RenderSamplesUpdate(array);
		Vector3 up = base.transform.up;
		for (int j = 0; j < generatedBones.Length; j++)
		{
			Vector3 vector4 = renderSampleTangents[j].normalized;
			if (vector4.sqrMagnitude <= 0.0001f)
			{
				vector4 = generatedBones[j].forward;
			}
			Vector3 vector5 = ((j > 0) ? transportedUps[j - 1] : up);
			vector5 = Vector3.ProjectOnPlane(vector5, vector4).normalized;
			if (vector5.sqrMagnitude <= 0.0001f)
			{
				vector5 = Vector3.ProjectOnPlane(base.transform.right, vector4).normalized;
			}
			if (vector5.sqrMagnitude <= 0.0001f)
			{
				vector5 = Vector3.up;
			}
			Quaternion quaternion = Quaternion.LookRotation(vector4, vector5);
			transportedUps[j] = quaternion * Vector3.up;
			generatedBones[j].SetPositionAndRotation(renderSamplePositions[j], quaternion);
		}
		UpdateTextureCoordinates();
	}

	private void UpdateTextureCoordinates()
	{
		if (textureRepeatLength <= 0f)
		{
			return;
		}
		float num = Mathf.Max(0.001f, textureRepeatLength);
		int num2 = radialSegments + 1;
		Transform transform = generatedBones[generatedBones.Length - 1];
		float num3 = 0f;
		for (int i = 0; i < meshRingDistances.Count; i++)
		{
			if (i > 0)
			{
				if (i < renderSamplePositions.Length)
				{
					num3 += Vector3.Distance(renderSamplePositions[i - 1], renderSamplePositions[i]);
				}
				else
				{
					float x = meshRingRadii[i] - meshRingRadii[i - 1];
					float z = meshRingDistances[i] - meshRingDistances[i - 1];
					Vector3 vector = new Vector3(x, 0f, z);
					num3 += transform.TransformVector(vector).magnitude;
				}
			}
			float y = num3 / num;
			int num4 = i * num2;
			for (int j = 0; j < num2; j++)
			{
				Vector2 value = meshUVs[num4 + j];
				value.y = y;
				meshUVs[num4 + j] = value;
			}
		}
		int index = meshRingDistances.Count - 1;
		float num5 = meshRingRadii[generatedBones.Length - 1];
		Vector3 vector2 = new Vector3(0f - meshRingRadii[index], 0f, length + num5 - meshRingDistances[index]);
		num3 += transform.TransformVector(vector2).magnitude;
		meshUVs[meshUVs.Count - 1] = new Vector2(0.5f, num3 / num);
		generatedMesh.SetUVs(0, meshUVs);
	}

	private void RenderSamplesUpdate(Vector3[] _points)
	{
		for (int i = 1; i < _points.Length; i++)
		{
			renderSegmentLengths[i] = (_points[i] - _points[i - 1]).magnitude;
		}
		for (int j = 0; j < _points.Length; j++)
		{
			renderTangents[j] = RenderTangent(_points, j);
		}
		for (int k = 0; k < _points.Length - 1; k++)
		{
			Vector3 vector = _points[k];
			Vector3 vector2 = _points[k + 1];
			float num = renderSegmentLengths[k + 1];
			Vector3 vector3 = renderTangents[k] * num;
			Vector3 vector4 = renderTangents[k + 1] * num;
			if (num > 1E-05f)
			{
				Vector3 vector5 = (vector2 - vector) / num;
				Vector3 vector6 = vector3 - vector5 * Vector3.Dot(vector3, vector5);
				Vector3 vector7 = vector4 - vector5 * Vector3.Dot(vector4, vector5);
				float num2 = Mathf.Max(vector6.sqrMagnitude, vector7.sqrMagnitude);
				float num3 = Mathf.Min(radius * 0.25f, num * 0.125f) * 3f;
				if (num2 > num3 * num3)
				{
					float num4 = num3 / Mathf.Sqrt(num2);
					vector3 *= num4;
					vector4 *= num4;
				}
			}
			int num5 = k * 2;
			renderSamplePositions[num5] = vector;
			renderSampleTangents[num5] = renderTangents[k];
			Vector3 vector8 = (vector + vector2) * 0.5f;
			Vector3 vector9 = (vector3 - vector4) * 0.125f;
			renderSamplePositions[num5 + 1] = vector8 + vector9;
			Vector3 vector10 = (vector2 - vector) * 1.5f;
			Vector3 vector11 = (vector3 + vector4) * 0.25f;
			renderSampleTangents[num5 + 1] = vector10 - vector11;
		}
		int num6 = renderSamplePositions.Length - 1;
		renderSamplePositions[num6] = _points[^1];
		renderSampleTangents[num6] = renderTangents[_points.Length - 1];
	}

	private Vector3 RenderTangent(Vector3[] _points, int _index)
	{
		float num = renderSegmentLengths[_index];
		float num2 = ((_index + 1 < _points.Length) ? renderSegmentLengths[_index + 1] : 0f);
		Vector3 vector = ((num > 1E-05f) ? ((_points[_index] - _points[_index - 1]) / num) : Vector3.zero);
		Vector3 vector2 = ((num2 > 1E-05f) ? ((_points[_index + 1] - _points[_index]) / num2) : Vector3.zero);
		if (num <= 1E-05f)
		{
			return vector2;
		}
		if (num2 <= 1E-05f)
		{
			return vector;
		}
		Vector3 vector3 = vector * num2 + vector2 * num;
		float num3 = num + num2;
		Vector3 vector4 = vector3 / num3;
		if (Vector3.Dot(vector4, vector) < 0f || Vector3.Dot(vector4, vector2) < 0f)
		{
			vector4 = (vector + vector2) * 0.5f;
		}
		return vector4;
	}

	private void ResampleState(Vector3[] _source, Vector3[] _destination)
	{
		for (int i = 0; i < _destination.Length; i++)
		{
			float num = (float)i / (float)(_destination.Length - 1) * (float)(_source.Length - 1);
			int num2 = Mathf.Clamp(Mathf.FloorToInt(num), 0, _source.Length - 1);
			int num3 = Mathf.Min(num2 + 1, _source.Length - 1);
			float t = num - (float)num2;
			_destination[i] = Vector3.Lerp(_source[num2], _source[num3], t);
		}
	}

	private void PinAttachment()
	{
		if (positions != null && previousPositions != null && positions.Length != 0)
		{
			positions[0] = base.transform.position;
			previousPositions[0] = base.transform.position;
			if (HasAttachment())
			{
				int num = positions.Length - 1;
				Vector3 vector = AttachmentPosition();
				positions[num] = vector;
				previousPositions[num] = vector;
			}
		}
	}

	private int DynamicPointCount()
	{
		if (!HasAttachment())
		{
			return positions.Length;
		}
		return positions.Length - 1;
	}

	private int DesiredSegmentCount()
	{
		float num = Mathf.Max(0.05f, length);
		float num2 = Mathf.Max(0.1f, resolution);
		return Mathf.Clamp(Mathf.Max(Mathf.Clamp(Mathf.CeilToInt(num * num2), 2, 128), dynamicBodySegments) + Mathf.Clamp(rootTransitionBones, 0, 6), 2, 128);
	}

	private void DynamicResolutionTick()
	{
		if (grabBoneLength > 0f && (extensionState == ExtensionState.Shoot || extensionState == ExtensionState.Whip || extensionState == ExtensionState.Attached || extensionState == ExtensionState.Release))
		{
			Vector3 vector = GrabAnchorPosition() - base.transform.position;
			float num = (float)dynamicBodySegments * grabBoneLength;
			if (!(vector.sqrMagnitude <= num * num))
			{
				int num2 = Mathf.Clamp(Mathf.CeilToInt(vector.magnitude / grabBoneLength), 0, 128);
				if (num2 > dynamicBodySegments)
				{
					dynamicBodySegments = num2;
				}
			}
		}
		else if (extensionState == ExtensionState.Free || extensionState == ExtensionState.Retracted)
		{
			dynamicBodySegments = 0;
		}
	}

	private float BoneAlong(int _boneIndex, int _segmentCount)
	{
		int num = Mathf.Clamp(_boneIndex, 0, Mathf.Max(0, _segmentCount));
		if (_segmentCount == builtSegmentCount && boneAlongCache != null && boneAlongCache.Length == _segmentCount + 1)
		{
			return boneAlongCache[num];
		}
		return BoneAlongUncached(num, _segmentCount);
	}

	private float BoneAlongUncached(int _boneIndex, int _segmentCount)
	{
		if (_segmentCount <= 0)
		{
			return 0f;
		}
		int num = Mathf.Clamp(_boneIndex, 0, _segmentCount);
		int num2 = Mathf.Min(Mathf.Clamp(rootTransitionBones, 0, 6), Mathf.Max(0, _segmentCount - 2));
		if (num2 <= 0)
		{
			return (float)num / (float)_segmentCount;
		}
		float num3 = Mathf.Clamp(rootTransitionBoneScale, 0.15f, 1f);
		float num4 = (float)num2 * num3;
		float num5 = (1f - num3) * (float)(num2 - 1) * 0.5f;
		float num6 = num4 + num5;
		float num7 = num6 + (float)_segmentCount - (float)num2;
		if (num > num2)
		{
			return (num6 + (float)num - (float)num2) / num7;
		}
		float num8 = (float)num * num3;
		float num9 = (1f - num3) * (float)(num - 1) * (float)num / (2f * (float)num2);
		return Mathf.Clamp01((num8 + num9) / num7);
	}

	private float SegmentLength(int _segmentIndex, int _segmentCount, float _totalLength)
	{
		float num = Mathf.Max(0f, _totalLength);
		float num2 = BoneAlong(_segmentIndex, _segmentCount);
		float num3 = BoneAlong(_segmentIndex - 1, _segmentCount);
		return num * (num2 - num3);
	}

	private float SimulationLength(Vector3 _rootPosition, bool _hasAttachment, Vector3 _attachmentPosition)
	{
		float result = Mathf.Max(0.001f, length);
		if (!_hasAttachment)
		{
			return result;
		}
		float num = Vector3.Distance(_rootPosition, _attachmentPosition);
		if (extensionState == ExtensionState.Attached && slackLengthOverride <= 0f)
		{
			return Mathf.Max(0.001f, num);
		}
		float num2 = Mathf.Clamp(grabLaunchWaveStrength * grabLaunchSpatialWaves * 1.35f, 0f, 0.45f);
		float num3 = Mathf.SmoothStep(0f, 1f, grabLaunchWaveAmount);
		float num4 = num2 * num3;
		float num5 = num * (1f + num4);
		if (extensionState == ExtensionState.Whip && whipMotion == WhipMotion.Crack)
		{
			float progress = Mathf.Clamp01(whipTimer / Mathf.Max(0.1f, whipDuration));
			num5 += SemiTentacleCrackPath.LoopRadius(whipCrackDistance, progress) * MathF.PI * 2f;
		}
		if (extensionState == ExtensionState.Shoot || extensionState == ExtensionState.Whip || extensionState == ExtensionState.Release || extensionState == ExtensionState.Retract || extensionState == ExtensionState.Retracted)
		{
			return Mathf.Max(result, num5);
		}
		float num6 = Mathf.Max(result, num);
		if (extensionState == ExtensionState.Attached && slackLengthOverride > 0f)
		{
			num6 = Mathf.Max(num6, slackLengthOverride);
		}
		float num7 = Mathf.Lerp(num6, num, Mathf.Clamp01(tension));
		return Mathf.Max(result, Mathf.Max(num7, num5));
	}

	private Vector3 InitialLocalDirection()
	{
		if (!(initialLocalDirection.sqrMagnitude > 0.0001f))
		{
			return Vector3.forward;
		}
		return initialLocalDirection.normalized;
	}

	private Vector3 StableLocalUp(Vector3 _forward)
	{
		Vector3 normalized = Vector3.ProjectOnPlane(Vector3.up, _forward).normalized;
		if (normalized.sqrMagnitude <= 0.0001f)
		{
			normalized = Vector3.ProjectOnPlane(Vector3.right, _forward).normalized;
		}
		return normalized;
	}

	private float EvaluateCurve(AnimationCurve _curve, float _time, float _fallback)
	{
		if (_curve == null || _curve.length <= 0)
		{
			return _fallback;
		}
		return _curve.Evaluate(_time);
	}
}
