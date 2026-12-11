using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

[DefaultExecutionOrder(10)]
public class BotSystemSpringPoseAnimator : MonoBehaviour
{
	[Serializable]
	public class BoneSpring
	{
		public string name;

		public Transform transform;

		public Transform mesh;

		[Tooltip("the matching bone in the current pose object")]
		public Transform targetTransform;

		public bool overrideDefaultSpringValues;

		public SpringQuaternion spring;

		[HideInInspector]
		public Quaternion originalLocal;

		[HideInInspector]
		public Quaternion targetLocal;

		[NonSerialized]
		public Quaternion rotationTargetWorld;

		[NonSerialized]
		public float rotationTargetTimer;

		[NonSerialized]
		public bool rotationTargetInstant;

		[HideInInspector]
		public int curveIndex;

		[HideInInspector]
		public Quaternion idleLocalDelta = Quaternion.identity;

		[SerializeField]
		[HideInInspector]
		public string indexPath;

		[SerializeField]
		[HideInInspector]
		public string nameOrdinalPath;
	}

	public enum LimbMotionMode
	{
		Pose = 0,
		WorldPhysics = 1
	}

	[Serializable]
	public class Limb
	{
		public string name;

		public Transform rootTransform;

		public List<BoneSpring> bones = new List<BoneSpring>();

		[Tooltip("world distance from the pose tip where the limb goes fully straight")]
		public float straightenDistance = 0.15f;

		[Tooltip("world distance where the limb is back to fully posed (keep this smaller than straighten distance)")]
		public float fullyPosedDistance = 0.05f;

		public LimbMotionMode motionMode;

		public bool worldPhysicsPositionMemory;

		[NonSerialized]
		public float worldPhysicsParentInfluence;

		[NonSerialized]
		public float worldPhysicsGravity;

		public bool worldPhysicsOwnSpringSettings;

		public float worldPhysicsEndTightness = 1f;

		public float worldPhysicsTeleportDistance = 1.25f;

		[Tooltip("how far the limb turns toward world gravity at full tilt. the remaining amount keeps the authored pose")]
		[Range(0f, 1f)]
		public float worldPhysicsGravityInfluence = 0.8f;

		[Tooltip("how much movement makes the limb trail behind the actor")]
		[Range(0f, 1f)]
		public float worldPhysicsMotionInfluence = 0.25f;

		[Tooltip("actor speed where movement trailing reaches full strength")]
		public float worldPhysicsMotionFullSpeed = 5f;

		[Tooltip("actor tilt where gravity influence reaches full strength")]
		[Range(1f, 180f)]
		public float worldPhysicsFullTiltAngle = 90f;

		[Tooltip("gravity influence at the limb root. influence grows to full strength toward the tip")]
		[Range(0f, 1f)]
		public float worldPhysicsRootInfluence = 0.25f;

		[Tooltip("maximum degrees each bone may bend away from its authored pose")]
		[Range(0f, 180f)]
		public float worldPhysicsMaxAngle = 85f;

		[Tooltip("how quickly the limb tries to reach its gravity target")]
		public float worldPhysicsSpringSpeed = 6f;

		[Tooltip("drag on the limb spring. higher values remove swinging faster")]
		public float worldPhysicsDrag = 0.8f;

		public bool UsesWorldPhysics => motionMode == LimbMotionMode.WorldPhysics;

		public bool UsesWorldPhysicsPositionMemory
		{
			get
			{
				if (UsesWorldPhysics)
				{
					return worldPhysicsPositionMemory;
				}
				return false;
			}
		}

		public BoneSpring GetRoot()
		{
			if (bones.Count <= 0)
			{
				return null;
			}
			return bones[0];
		}

		public BoneSpring GetTip()
		{
			if (bones.Count <= 0)
			{
				return null;
			}
			return bones[bones.Count - 1];
		}
	}

	[Serializable]
	public class LimbChain
	{
		public Transform root;

		public Transform[] joints;

		public Transform[] meshes;

		public Transform grabPoint;

		[HideInInspector]
		public float[] lenBind;

		[HideInInspector]
		public Vector3[] upRoot;

		[HideInInspector]
		public float[] bindMeshScaleY;

		[HideInInspector]
		public float[] bindMeshScaleZ;

		[HideInInspector]
		public Vector3 bindTipOffset;

		[HideInInspector]
		public bool isInitialized;

		[HideInInspector]
		public Vector3[] lastUp;

		[HideInInspector]
		public Vector3 lastUpRoot;

		[HideInInspector]
		public Vector3 lastFwdRoot;

		[HideInInspector]
		public Quaternion restLimbRootLocalRotation;

		[NonSerialized]
		public float stretchEngageWeight;

		[HideInInspector]
		public Vector3[] bindFwdLocal;

		[HideInInspector]
		public Vector3[] bindUpLocal;

		[HideInInspector]
		public Quaternion[] bindAxisFix;

		[HideInInspector]
		public Vector3[] lastStableAxis;

		[HideInInspector]
		public bool[] inParallelMode;

		[HideInInspector]
		public Vector3 lastStableAxisRoot;

		[HideInInspector]
		public bool inParallelModeRoot;

		[HideInInspector]
		public Vector3 bindUpRoot;

		[NonSerialized]
		public float[] solveSegmentLengths;

		[NonSerialized]
		public Quaternion[] solveRestPoseWorldRots;

		[NonSerialized]
		public Vector3[] solveRestPositions;

		[NonSerialized]
		public Quaternion[] solvePoseRotations;

		[NonSerialized]
		public Quaternion[] solveBlendedRotations;

		[NonSerialized]
		public Vector3[] solveStraightenedPositions;

		[NonSerialized]
		public Vector3[] solveFinalPositions;

		[NonSerialized]
		public Vector3[] solvePreviousUp;

		[NonSerialized]
		public Vector3[] solveStartPositions;

		[NonSerialized]
		public Quaternion[] solveStartRotations;

		[NonSerialized]
		public Vector3[] solveStartMeshScales;

		[NonSerialized]
		public Vector3 solveStartTipPosition;

		[NonSerialized]
		public Vector3[] worldPhysicsPositions;

		[NonSerialized]
		public Vector3[] worldPhysicsVelocities;

		[NonSerialized]
		public Vector3[] worldPhysicsPosePositions;

		[NonSerialized]
		public Vector3[] worldPhysicsStepPositions;

		[NonSerialized]
		public Quaternion[] worldPhysicsPoseRotations;

		[NonSerialized]
		public Vector3 worldPhysicsPreviousRootPosition;

		[NonSerialized]
		public Quaternion worldPhysicsPreviousRootRotation;

		[NonSerialized]
		public bool worldPhysicsPositionReady;

		public void EnsureSolveScratch()
		{
			int num = ((joints != null) ? joints.Length : 0);
			if (solveSegmentLengths == null || solveSegmentLengths.Length != num)
			{
				solveSegmentLengths = new float[num];
				solveRestPoseWorldRots = new Quaternion[num];
				solveRestPositions = new Vector3[num];
				solvePoseRotations = new Quaternion[num];
				solveBlendedRotations = new Quaternion[num];
				solveStraightenedPositions = new Vector3[num];
				solveFinalPositions = new Vector3[num];
				solvePreviousUp = new Vector3[num];
				solveStartPositions = new Vector3[num];
				solveStartRotations = new Quaternion[num];
				solveStartMeshScales = new Vector3[num];
			}
		}

		public void EnsureWorldPhysicsScratch()
		{
			int num = ((joints != null) ? (joints.Length + 1) : 0);
			if (worldPhysicsPositions == null || worldPhysicsPositions.Length != num)
			{
				worldPhysicsPositions = new Vector3[num];
				worldPhysicsVelocities = new Vector3[num];
				worldPhysicsPosePositions = new Vector3[num];
				worldPhysicsStepPositions = new Vector3[num];
				worldPhysicsPoseRotations = new Quaternion[Mathf.Max(0, num - 1)];
				worldPhysicsPositionReady = false;
			}
		}
	}

	public enum CurvePickMode
	{
		Sequential = 0,
		Randoms = 1
	}

	internal struct LimbStretchTarget
	{
		public Vector3 position;

		public bool instantEndpoint;

		public LimbStretchTarget(Vector3 _position, bool _instantEndpoint)
		{
			position = _position;
			instantEndpoint = _instantEndpoint;
		}
	}

	private struct LimbStretchCullingTarget
	{
		public Vector3 position;

		public int requestFrame;

		public bool positionReady;
	}

	[Tooltip("the rig's bone root that this animator drives. NOT this object, pick the bone hierarchy root.")]
	public Transform modelRoot;

	[Tooltip("optional. when set, limb up-vectors use this transform's up instead of world up. good for actors that lean or tilt.")]
	public Transform mainActorTransform;

	[Tooltip("the default/rest pose. auto-picked from 'Available Poses' if left empty.")]
	public BotSystemSpringPoseAnimatorPose mainPose;

	[Tooltip("read-only at runtime. use SetPoseByName / ImpulseSetPose to change it.")]
	public BotSystemSpringPoseAnimatorPose currentPose;

	[Tooltip("auto-filled from child Pose components. you can add poses manually too.")]
	public List<BotSystemSpringPoseAnimatorPose> availablePoses = new List<BotSystemSpringPoseAnimatorPose>();

	public float currentPoseIdleTime;

	public float defaultSpringSpeed = 15f;

	public float defaultSpringDamping = 0.5f;

	public CurvePickMode curvePickMode;

	public int randomSeed = 1234;

	[Tooltip("meters beyond the local player camera view where paused springs wake")]
	public float cullingFarClipMargin = 5f;

	[Tooltip("extra meters active springs keep running before they pause")]
	public float cullingWakeHysteresis = 2f;

	public float cullingCheckFrequency = 10f;

	public AnimationCurve defaultImpulseCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	public bool autoReturnToMain;

	public float autoReturnTime = 0.5f;

	[Range(0f, 2f)]
	public float overshootCap = 0.75f;

	public bool enableLimbStretch = true;

	public bool stretchAlongY;

	public bool lockRollOnStretch = true;

	[Tooltip("scale compensation for rigs that aren't scale 1. bump this if limbs don't reach where they should.")]
	[Range(0.1f, 10f)]
	public float rigScale = 1f;

	[Tooltip("seconds a limb eases from its idle pose onto a fresh stretch target. once engaged the endpoint tracks exactly, so instant grab points stay perfectly seated.")]
	[Range(0.01f, 0.5f)]
	public float limbStretchEngageTime = 0.12f;

	[Tooltip("if > 0, mid joints (elbows) get pushed out of a vertical cylinder this big around the body so they don't clip into it.")]
	public float bodyAvoidRadius;

	[Tooltip("transform whose XZ is the body cylinder center. falls back to mainActorTransform, then this transform.")]
	public Transform bodyAvoidCenter;

	public List<BoneSpring> bones = new List<BoneSpring>();

	public List<Limb> limbs = new List<Limb>();

	internal bool isWithinCullingDistance = true;

	private float cullingOverrideTimer;

	private bool cullingSimulationActive = true;

	private int cullingCameraRevision;

	private Vector3 cullingPositionPrevious;

	private bool cullingPositionReady;

	private int cullingStretchDistanceFrame = -1;

	private bool cullingGameplayPhysics;

	private float maxStretch = 50f;

	private BotSystemSpringPoseAnimatorPose nextPose;

	private BotSystemSpringPoseAnimatorPose previousPose;

	private float impulseTimer;

	private float impulseTime;

	private bool hasImpulse;

	private AnimationCurve impulseTransitionCurve;

	private Dictionary<Transform, Quaternion> impulseStartLocal = new Dictionary<Transform, Quaternion>();

	private Dictionary<Transform, int> perBoneCurveIndex = new Dictionary<Transform, int>();

	private Dictionary<Transform, int> previousPoseCurveIndex = new Dictionary<Transform, int>();

	private float poseHoldOverrideTimer;

	private float poseMotionSpeedOverride = 1f;

	private float poseMotionSpeedOverrideTimer;

	private float poseMotionSpeedApplied = 1f;

	private Transform boneLocalRotationOverrideTransform;

	private Quaternion boneLocalRotationOverride;

	private float boneLocalRotationOverrideTimer;

	private bool isPoseActive;

	private float tempSpringOverrideTimer;

	private Dictionary<BoneSpring, (float originalSpeed, float originalDamping)> tempSpringOriginalStates = new Dictionary<BoneSpring, (float, float)>();

	private HashSet<BoneSpring> bonesWithTempOverride = new HashSet<BoneSpring>();

	internal Dictionary<Limb, LimbStretchTarget> limbStretchTargetsScratch = new Dictionary<Limb, LimbStretchTarget>();

	private Dictionary<Limb, LimbStretchCullingTarget> limbStretchCullingTargets = new Dictionary<Limb, LimbStretchCullingTarget>();

	private HashSet<Transform> limbBonesScratch = new HashSet<Transform>();

	private HashSet<Transform> worldPhysicsBonesScratch = new HashSet<Transform>();

	private List<BoneSpring> sortedBonesScratch = new List<BoneSpring>();

	private Comparison<BoneSpring> boneDepthComparison;

	private bool sortedBonesDirty = true;

	private List<Limb> limbSolveOrderCache = new List<Limb>();

	private Comparison<Limb> limbDepthComparison;

	private bool limbSolveOrderDirty = true;

	private HashSet<string> limbWarningsLogged = new HashSet<string>();

	private Vector3 worldPhysicsVelocity;

	private Vector3 worldPhysicsPreviousPosition;

	private bool worldPhysicsMotionReady;

	private Dictionary<string, Transform> _poseBonesByPath = new Dictionary<string, Transform>();

	private BotSystemSpringPoseAnimatorPose _lastLinkedPose;

	internal const string boneIdRootToken = "ROOT[0]";

	private Dictionary<Limb, LimbChain> limbChains = new Dictionary<Limb, LimbChain>();

	private Dictionary<Limb, LimbStretchTarget> limbStretchTargets = new Dictionary<Limb, LimbStretchTarget>();

	private Dictionary<Transform, BoneSpring> boneLookup = new Dictionary<Transform, BoneSpring>();

	private const float EPS = 0.001f;

	private const float EPS_SQR = 1.0000001E-06f;

	private const float PARALLEL_ENTER = 0.995f;

	private const float PARALLEL_EXIT = 0.98f;

	internal bool CullingSimulationActive => cullingSimulationActive;

	private Transform RootSentinel
	{
		get
		{
			if (!modelRoot)
			{
				return base.transform;
			}
			return modelRoot;
		}
	}

	private void Awake()
	{
		boneDepthComparison = (BoneSpring _a, BoneSpring _b) => ((bool)_a?.transform && (bool)_b?.transform) ? GetDepth(_a.transform).CompareTo(GetDepth(_b.transform)) : 0;
		DiscoverAndEnsurePoses();
		InitBones();
		BakeIdsHere(modelRoot ? modelRoot : base.transform, _regenerateExisting: true);
		BuildLimbChains();
		Transform transform = (modelRoot ? modelRoot : base.transform);
		cullingGameplayPhysics = (bool)transform.GetComponentInChildren<Collider>(includeInactive: true) || (bool)transform.GetComponentInChildren<Rigidbody>(includeInactive: true);
		if (currentPose == null && mainPose != null)
		{
			currentPose = mainPose;
		}
	}

	private void Start()
	{
		if (currentPose != null)
		{
			_lastLinkedPose = null;
			LinkBonesToPose(currentPose);
			ReassignCurvesForPose(currentPose);
			currentPoseIdleTime = 0f;
			ApplyPoseInstant(currentPose, 1f, 0f, _freezeIdle: false);
			isPoseActive = true;
		}
	}

	private void OnDisable()
	{
		RuntimeOverridesReset();
	}

	private void RuntimeOverridesReset()
	{
		worldPhysicsMotionReady = false;
		worldPhysicsVelocity = Vector3.zero;
		PoseBlendReset();
		poseHoldOverrideTimer = 0f;
		poseMotionSpeedOverride = 1f;
		boneLocalRotationOverrideTransform = null;
		boneLocalRotationOverrideTimer = 0f;
		TempSpringOverrideReset();
		foreach (BoneSpring bone in bones)
		{
			if (bone != null)
			{
				bone.rotationTargetTimer = 0f;
				bone.rotationTargetInstant = false;
			}
		}
		poseMotionSpeedOverrideTimer = 0f;
		poseMotionSpeedApplied = 1f;
		WorldPhysicsPositionResetAll();
		cullingOverrideTimer = 0f;
		cullingSimulationActive = false;
		isWithinCullingDistance = true;
		cullingPositionReady = false;
		cullingStretchDistanceFrame = -1;
		limbStretchCullingTargets.Clear();
		limbStretchTargets.Clear();
		limbStretchTargetsScratch.Clear();
		cullingCameraRevision = 0;
	}

	internal void FullReset()
	{
		RuntimeOverridesReset();
		currentPose = mainPose;
		currentPoseIdleTime = 0f;
		_lastLinkedPose = null;
		isPoseActive = currentPose != null;
		if ((bool)currentPose)
		{
			ReassignCurvesForPose(currentPose);
			SetTargetsFromPose(currentPose, _includeIdle: false, 0f);
		}
		foreach (BoneSpring bone in bones)
		{
			if (!(bone?.transform == null))
			{
				bone.idleLocalDelta = Quaternion.identity;
				if (!currentPose)
				{
					bone.targetLocal = bone.originalLocal;
				}
				bone.transform.localRotation = bone.targetLocal;
			}
		}
		RestoreLimbBindGeometry();
		CullingWake();
		foreach (BoneSpring bone2 in bones)
		{
			if (bone2?.spring != null)
			{
				bone2.spring.setup = false;
			}
		}
	}

	private void Update()
	{
		poseMotionSpeedApplied = ((poseMotionSpeedOverrideTimer > 0f) ? Mathf.Max(0.1f, poseMotionSpeedOverride) : 1f);
		currentPoseIdleTime += Time.deltaTime * poseMotionSpeedApplied;
		if (poseMotionSpeedOverrideTimer > 0f)
		{
			poseMotionSpeedOverrideTimer = Mathf.Max(0f, poseMotionSpeedOverrideTimer - Time.deltaTime);
		}
		if (SemiFunc.PlayerCameraRevisionChanged(ref cullingCameraRevision) || SemiFunc.PerSecond(Mathf.Max(0.1f, cullingCheckFrequency), this))
		{
			CullingDistanceTick();
			CullingStretchDistanceImpulse();
		}
		else
		{
			CullingMovementTick();
		}
		UpdateImpulse();
		if (poseHoldOverrideTimer > 0f)
		{
			poseHoldOverrideTimer -= Time.deltaTime;
			if (poseHoldOverrideTimer <= 0f && !hasImpulse)
			{
				UpdateIdle();
				if (autoReturnToMain && mainPose != null && currentPose != mainPose)
				{
					ImpulseSetPose(mainPose, autoReturnTime);
				}
			}
		}
		if (tempSpringOverrideTimer > 0f)
		{
			tempSpringOverrideTimer = Mathf.Max(0f, tempSpringOverrideTimer - Time.deltaTime);
			if (tempSpringOverrideTimer <= 0f)
			{
				TempSpringOverrideReset();
			}
		}
	}

	private void LateUpdate()
	{
		if (SemiFunc.PlayerCameraRevisionChanged(ref cullingCameraRevision))
		{
			CullingDistanceTick();
			CullingStretchDistanceImpulse();
		}
		if (cullingStretchDistanceFrame == Time.frameCount)
		{
			CullingStretchDistanceTick();
			cullingStretchDistanceFrame = -1;
		}
		bool flag = cullingOverrideTimer > 0f;
		if (flag)
		{
			cullingOverrideTimer = Mathf.Max(0f, cullingOverrideTimer - Time.deltaTime);
		}
		bool flag2 = (cullingGameplayPhysics | flag) || isWithinCullingDistance;
		if (flag2 && !cullingSimulationActive)
		{
			CullingWake();
		}
		cullingSimulationActive = flag2;
		if (!flag2)
		{
			limbStretchTargets.Clear();
			limbStretchTargetsScratch.Clear();
			ApplyBoneLocalRotationOverride();
			BoneRotationTargetTick();
			return;
		}
		if (!modelRoot)
		{
			modelRoot = base.transform;
		}
		if (!currentPose)
		{
			currentPose = mainPose;
		}
		if (bones.Count == 0)
		{
			InitBones();
		}
		if (!hasImpulse)
		{
			UpdateIdle();
		}
		WorldPhysicsMotionTick();
		if (!enableLimbStretch)
		{
			limbStretchTargets.Clear();
			limbStretchTargetsScratch.Clear();
			foreach (KeyValuePair<Limb, LimbChain> limbChain in limbChains)
			{
				if (limbChain.Value != null)
				{
					limbChain.Value.stretchEngageWeight = 0f;
				}
			}
			UpdateSprings();
			RestoreWorldPhysicsLimbs();
		}
		else
		{
			limbStretchTargetsScratch.Clear();
			foreach (KeyValuePair<Limb, LimbStretchTarget> limbStretchTarget in limbStretchTargets)
			{
				limbStretchTargetsScratch[limbStretchTarget.Key] = limbStretchTarget.Value;
			}
			limbStretchTargets.Clear();
			float num = (currentPose ? currentPose.springSpeedMultiplier : 1f) * poseMotionSpeedApplied;
			float num2 = (currentPose ? currentPose.springDampingMultiplier : 1f);
			float speed = Mathf.Max(1f, defaultSpringSpeed * num);
			float damping = Mathf.Max(0f, defaultSpringDamping * num2);
			foreach (BoneSpring item in GetBonesSortedByDepth())
			{
				if ((bool)item.transform && !limbBonesScratch.Contains(item.transform) && !worldPhysicsBonesScratch.Contains(item.transform))
				{
					if (!item.overrideDefaultSpringValues && !bonesWithTempOverride.Contains(item))
					{
						item.spring.speed = speed;
						item.spring.damping = damping;
					}
					Quaternion target = BoneWorldRotationTarget(item);
					item.transform.rotation = BoneSpringRotation(item, target);
				}
			}
			List<Limb> limbSolveOrder = GetLimbSolveOrder();
			for (int i = 0; i < limbSolveOrder.Count; i++)
			{
				Limb limb = limbSolveOrder[i];
				if (limbStretchTargetsScratch.TryGetValue(limb, out var value))
				{
					SolveLimbTo(limb, value.position, value.instantEndpoint);
					if (limb.UsesWorldPhysicsPositionMemory && limbChains.TryGetValue(limb, out var value2))
					{
						WorldPhysicsPositionSeed(value2);
					}
				}
				else
				{
					RestoreLimbIdlePose(limb);
				}
			}
		}
		ApplyBoneLocalRotationOverride();
		BoneRotationTargetTick();
	}

	private void CullingDistanceTick()
	{
		Vector3 position = (cullingPositionPrevious = (mainActorTransform ? mainActorTransform.position : base.transform.position));
		cullingPositionReady = true;
		if (cullingGameplayPhysics)
		{
			isWithinCullingDistance = true;
			return;
		}
		float num = Mathf.Max(0f, cullingFarClipMargin);
		if (isWithinCullingDistance)
		{
			num += Mathf.Max(0f, cullingWakeHysteresis);
		}
		isWithinCullingDistance = SemiFunc.InPlayerCameraLocal(position, num);
	}

	private float CullingMovementDistanceGet()
	{
		return Mathf.Max(0.5f, Mathf.Max(0f, cullingFarClipMargin) * 0.5f);
	}

	private void CullingMovementTick()
	{
		Vector3 vector = (mainActorTransform ? mainActorTransform.position : base.transform.position);
		if (cullingGameplayPhysics || isWithinCullingDistance)
		{
			cullingPositionPrevious = vector;
			cullingPositionReady = true;
			return;
		}
		if (!cullingPositionReady)
		{
			CullingDistanceTick();
			return;
		}
		float num = CullingMovementDistanceGet();
		if (!((vector - cullingPositionPrevious).sqrMagnitude < num * num))
		{
			CullingDistanceTick();
			CullingStretchDistanceImpulse();
		}
	}

	private void CullingStretchDistanceImpulse()
	{
		cullingStretchDistanceFrame = Time.frameCount;
	}

	private void CullingStretchTargetTick(Limb _limb, Vector3 _position)
	{
		if (!cullingGameplayPhysics && !isWithinCullingDistance)
		{
			int frameCount = Time.frameCount;
			if (!limbStretchCullingTargets.TryGetValue(_limb, out var value))
			{
				value = default;
			}
			float num = CullingMovementDistanceGet();
			if (!value.positionReady || value.requestFrame < frameCount - 1 || (_position - value.position).sqrMagnitude >= num * num)
			{
				CullingStretchDistanceImpulse();
			}
			value.requestFrame = frameCount;
			limbStretchCullingTargets[_limb] = value;
		}
	}

	private void CullingStretchDistanceTick()
	{
		if (cullingGameplayPhysics || isWithinCullingDistance || limbStretchTargets.Count == 0)
		{
			return;
		}
		float num = Mathf.Max(0f, cullingFarClipMargin);
		if (cullingSimulationActive)
		{
			num += Mathf.Max(0f, cullingWakeHysteresis);
		}
		bool flag = false;
		foreach (KeyValuePair<Limb, LimbStretchTarget> limbStretchTarget in limbStretchTargets)
		{
			limbStretchCullingTargets.TryGetValue(limbStretchTarget.Key, out var value);
			value.position = limbStretchTarget.Value.position;
			value.positionReady = true;
			value.requestFrame = Time.frameCount;
			limbStretchCullingTargets[limbStretchTarget.Key] = value;
			if (!flag && SemiFunc.InPlayerCameraLocal(limbStretchTarget.Value.position, num))
			{
				flag = true;
			}
		}
		if (flag)
		{
			float time = 1f / Mathf.Max(0.1f, cullingCheckFrequency) + 0.1f;
			CullingOverride(time);
		}
	}

	private void CullingWake()
	{
		if (!modelRoot)
		{
			modelRoot = base.transform;
		}
		if (bones.Count == 0)
		{
			InitBones();
		}
		worldPhysicsMotionReady = false;
		worldPhysicsVelocity = Vector3.zero;
		WorldPhysicsPositionResetAll();
		foreach (BoneSpring bone in bones)
		{
			if (bone?.spring != null && (bool)bone.transform)
			{
				bone.spring.lastRotation = bone.transform.rotation;
				bone.spring.springVelocity = Vector3.zero;
				bone.spring.setup = true;
			}
		}
		foreach (KeyValuePair<Limb, LimbChain> limbChain in limbChains)
		{
			LimbChain value = limbChain.Value;
			if (value == null || !value.isInitialized || value.joints == null)
			{
				continue;
			}
			value.stretchEngageWeight = 0f;
			int num = value.joints.Length;
			for (int i = 0; i < num; i++)
			{
				if ((bool)value.joints[i])
				{
					LimbRotationHistorySet(value, i);
					if (value.inParallelMode != null && i < value.inParallelMode.Length)
					{
						value.inParallelMode[i] = false;
					}
				}
			}
			if ((bool)value.root)
			{
				value.lastUpRoot = value.root.up;
				value.lastFwdRoot = value.root.forward;
				value.lastStableAxisRoot = value.root.up;
				value.inParallelModeRoot = false;
			}
		}
	}

	private void ApplyBoneLocalRotationOverride()
	{
		if (boneLocalRotationOverrideTimer <= 0f)
		{
			return;
		}
		boneLocalRotationOverrideTimer -= Time.deltaTime;
		if ((bool)boneLocalRotationOverrideTransform)
		{
			boneLocalRotationOverrideTransform.localRotation = boneLocalRotationOverride;
			if (boneLookup.TryGetValue(boneLocalRotationOverrideTransform, out var value))
			{
				value.spring.lastRotation = boneLocalRotationOverrideTransform.rotation;
				value.spring.springVelocity = Vector3.zero;
			}
			Limb limbContainingBone = GetLimbContainingBone(boneLocalRotationOverrideTransform);
			if (limbContainingBone != null && limbContainingBone.UsesWorldPhysicsPositionMemory && limbChains.TryGetValue(limbContainingBone, out var value2))
			{
				WorldPhysicsPositionSeed(value2);
			}
		}
	}

	private void DiscoverAndEnsurePoses()
	{
		if (availablePoses == null)
		{
			availablePoses = new List<BotSystemSpringPoseAnimatorPose>();
		}
		availablePoses.RemoveAll((BotSystemSpringPoseAnimatorPose p) => p == null);
		BotSystemSpringPoseAnimatorPose[] componentsInChildren = GetComponentsInChildren<BotSystemSpringPoseAnimatorPose>(includeInactive: true);
		foreach (BotSystemSpringPoseAnimatorPose botSystemSpringPoseAnimatorPose in componentsInChildren)
		{
			if ((bool)botSystemSpringPoseAnimatorPose && !availablePoses.Contains(botSystemSpringPoseAnimatorPose))
			{
				availablePoses.Add(botSystemSpringPoseAnimatorPose);
			}
		}
		if (mainPose == null && availablePoses.Count > 0)
		{
			BotSystemSpringPoseAnimatorPose botSystemSpringPoseAnimatorPose2 = null;
			int num2 = int.MaxValue;
			foreach (BotSystemSpringPoseAnimatorPose availablePose in availablePoses)
			{
				if ((bool)availablePose && !string.IsNullOrEmpty(availablePose.poseName) && TryExtractPoseNumber(availablePose.poseName, out var _number) && _number < num2)
				{
					num2 = _number;
					botSystemSpringPoseAnimatorPose2 = availablePose;
				}
			}
			mainPose = (botSystemSpringPoseAnimatorPose2 ? botSystemSpringPoseAnimatorPose2 : availablePoses[0]);
		}
		if (currentPose == null)
		{
			currentPose = mainPose;
		}
	}

	private static bool TryExtractPoseNumber(string _poseName, out int _number)
	{
		_number = 0;
		if (string.IsNullOrEmpty(_poseName))
		{
			return false;
		}
		int num = _poseName.LastIndexOf("Pose", StringComparison.OrdinalIgnoreCase);
		if (num < 0)
		{
			return false;
		}
		return int.TryParse(_poseName.Substring(num + 4), out _number);
	}

	private void EnsureMainPoseSet()
	{
		if (mainPose == null && availablePoses.Count > 0)
		{
			mainPose = availablePoses[0];
		}
	}

	private void InitBones()
	{
		if (!modelRoot)
		{
			modelRoot = base.transform;
		}
		if (modelRoot == null)
		{
			return;
		}
		Dictionary<Transform, BoneSpring> dictionary = new Dictionary<Transform, BoneSpring>();
		foreach (BoneSpring bone in bones)
		{
			if (bone?.transform != null)
			{
				dictionary[bone.transform] = bone;
			}
		}
		bones.Clear();
		Transform[] componentsInChildren = modelRoot.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform in componentsInChildren)
		{
			if (!(transform == modelRoot) && transform.name.Contains("Main") && !IsTransformPartOfExistingPose(transform))
			{
				BoneSpring boneSpring = new BoneSpring();
				boneSpring.name = transform.name;
				boneSpring.transform = transform;
				if (dictionary.ContainsKey(transform) && dictionary[transform].overrideDefaultSpringValues)
				{
					boneSpring.overrideDefaultSpringValues = true;
					boneSpring.spring = dictionary[transform].spring;
				}
				else
				{
					boneSpring.spring = new SpringQuaternion();
				}
				boneSpring.originalLocal = transform.localRotation;
				boneSpring.targetLocal = boneSpring.originalLocal;
				if (boneSpring.spring == null)
				{
					boneSpring.spring = new SpringQuaternion();
				}
				boneSpring.spring.lastRotation = transform.rotation;
				boneSpring.spring.springVelocity = Vector3.zero;
				boneSpring.spring.setup = true;
				bones.Add(boneSpring);
			}
		}
		boneLookup.Clear();
		foreach (BoneSpring bone2 in bones)
		{
			if ((bool)bone2?.transform)
			{
				boneLookup[bone2.transform] = bone2;
			}
		}
		sortedBonesDirty = true;
		perBoneCurveIndex.Clear();
		ReassignCurvesForPose(currentPose);
	}

	private string GetFullPath(Transform _t)
	{
		string text = _t.name;
		Transform parent = _t.parent;
		while (parent != null && parent != modelRoot)
		{
			text = parent.name + "/" + text;
			parent = parent.parent;
		}
		return text;
	}

	private string GetPathFromPoseRoot(Transform _t, Transform _poseRoot)
	{
		string text = _t.name;
		Transform parent = _t.parent;
		while (parent != null && parent != _poseRoot)
		{
			text = parent.name + "/" + text;
			parent = parent.parent;
		}
		return text;
	}

	private bool IsLimbRootName(string _n)
	{
		if (!string.IsNullOrEmpty(_n))
		{
			return _n.StartsWith("Limb Root");
		}
		return false;
	}

	private bool IsTransparentWrapper(Transform _t)
	{
		if (!_t)
		{
			return false;
		}
		if (!IsLimbRootName(_t.name))
		{
			return _t.name.Contains("IdleOffset");
		}
		return true;
	}

	private Transform GetVisibleParent(Transform _t, Transform _stop)
	{
		if (!_t || _t == _stop)
		{
			return null;
		}
		Transform parent = _t.parent;
		while (parent != null && parent != _stop && IsTransparentWrapper(parent))
		{
			parent = parent.parent;
		}
		return parent;
	}

	private Transform GetVisibleChildOnPath(Transform _visibleParent, Transform _descendant)
	{
		if (!_visibleParent || !_descendant)
		{
			return null;
		}
		Transform transform = _descendant;
		while ((bool)transform && transform.parent != _visibleParent)
		{
			transform = transform.parent;
		}
		if (!transform)
		{
			return null;
		}
		while ((bool)transform && IsTransparentWrapper(transform))
		{
			Transform transform2 = _descendant;
			while ((bool)transform2 && transform2.parent != transform)
			{
				transform2 = transform2.parent;
			}
			transform = transform2;
		}
		return transform;
	}

	private IEnumerable<Transform> FirstNonTransparentDescendants(Transform _wrapper)
	{
		for (int i = 0; i < _wrapper.childCount; i++)
		{
			Transform child = _wrapper.GetChild(i);
			if (IsTransparentWrapper(child))
			{
				foreach (Transform item in FirstNonTransparentDescendants(child))
				{
					yield return item;
				}
			}
			else
			{
				yield return child;
			}
		}
	}

	private List<Transform> GetVisibleChildren(Transform _parent)
	{
		List<Transform> list = new List<Transform>();
		if (!_parent)
		{
			return list;
		}
		for (int i = 0; i < _parent.childCount; i++)
		{
			Transform child = _parent.GetChild(i);
			if (child.name.Contains("IdleOffset"))
			{
				continue;
			}
			if (IsLimbRootName(child.name))
			{
				foreach (Transform item in FirstNonTransparentDescendants(child))
				{
					list.Add(item);
				}
			}
			else
			{
				list.Add(child);
			}
		}
		return list;
	}

	private int[] GetVisibleIndexPath(Transform _t, Transform _root)
	{
		List<int> list = new List<int>();
		Transform transform = _t;
		while (transform != null && transform != _root)
		{
			Transform visibleParent = GetVisibleParent(transform, _root);
			if (!visibleParent)
			{
				break;
			}
			List<Transform> visibleChildren = GetVisibleChildren(visibleParent);
			Transform visibleChildOnPath = GetVisibleChildOnPath(visibleParent, transform);
			int num = visibleChildren.IndexOf(visibleChildOnPath);
			if (num < 0)
			{
				break;
			}
			list.Add(num);
			transform = visibleParent;
		}
		list.Reverse();
		return list.ToArray();
	}

	private Transform FollowVisibleIndexPath(int[] _path, Transform _root)
	{
		if ((bool)_root && (_path == null || _path.Length == 0))
		{
			return _root;
		}
		Transform transform = _root;
		for (int i = 0; i < _path.Length; i++)
		{
			List<Transform> visibleChildren = GetVisibleChildren(transform);
			int num = _path[i];
			if (num < 0 || num >= visibleChildren.Count)
			{
				return null;
			}
			transform = visibleChildren[num];
		}
		return transform;
	}

	private void ReassignCurvesForPose(BotSystemSpringPoseAnimatorPose _pose)
	{
		perBoneCurveIndex.Clear();
		if (_pose == null)
		{
			return;
		}
		if (curvePickMode == CurvePickMode.Sequential)
		{
			int num = 0;
			{
				foreach (BoneSpring bone in bones)
				{
					int curveIndexForBone = _pose.GetCurveIndexForBone(num);
					perBoneCurveIndex[bone.transform] = curveIndexForBone;
					num++;
				}
				return;
			}
		}
		System.Random rng = new System.Random(randomSeed);
		foreach (BoneSpring bone2 in bones)
		{
			int randomCurveIndex = _pose.GetRandomCurveIndex(rng);
			perBoneCurveIndex[bone2.transform] = randomCurveIndex;
		}
	}

	private void UpdateImpulse()
	{
		if (!hasImpulse)
		{
			return;
		}
		impulseTimer += Time.deltaTime;
		if (!cullingGameplayPhysics && !isWithinCullingDistance && cullingOverrideTimer <= 0f)
		{
			if (impulseTimer >= impulseTime)
			{
				BotSystemSpringPoseAnimatorPose botSystemSpringPoseAnimatorPose = (nextPose ? nextPose : currentPose);
				if ((bool)botSystemSpringPoseAnimatorPose)
				{
					SetTargetsFromPose(botSystemSpringPoseAnimatorPose, _includeIdle: true, currentPoseIdleTime);
				}
				PoseBlendReset();
			}
			return;
		}
		float num = ((impulseTime <= 0.0001f) ? 1f : Mathf.Clamp01(impulseTimer / impulseTime));
		float value = ((impulseTransitionCurve != null) ? impulseTransitionCurve.Evaluate(num) : num);
		value = Mathf.Clamp(value, 0f - overshootCap, 1f + overshootCap);
		BotSystemSpringPoseAnimatorPose botSystemSpringPoseAnimatorPose2 = (nextPose ? nextPose : currentPose);
		if ((bool)botSystemSpringPoseAnimatorPose2)
		{
			SetTargetsFromPose(botSystemSpringPoseAnimatorPose2, _includeIdle: true, currentPoseIdleTime);
			foreach (BoneSpring bone in bones)
			{
				if (!(bone?.transform == null) && impulseStartLocal.TryGetValue(bone.transform, out var value2))
				{
					bone.targetLocal = Quaternion.SlerpUnclamped(value2, bone.targetLocal, value);
				}
			}
		}
		if (impulseTimer >= impulseTime)
		{
			PoseBlendReset();
		}
	}

	private void PoseBlendReset()
	{
		hasImpulse = false;
		impulseTimer = 0f;
		impulseTime = 0f;
		nextPose = null;
		impulseTransitionCurve = null;
		previousPose = null;
		previousPoseCurveIndex.Clear();
		impulseStartLocal.Clear();
	}

	private void UpdateIdle()
	{
		if (!isPoseActive)
		{
			return;
		}
		if (currentPose == null)
		{
			if (!(mainPose != null))
			{
				Debug.LogWarning("currentPose and mainPose are both null on " + base.gameObject.name + ", nothing to animate");
				return;
			}
			currentPose = mainPose;
		}
		SetTargetsFromPose(currentPose, _includeIdle: true, currentPoseIdleTime);
	}

	private Quaternion GetAnimatedPoseLocal(BotSystemSpringPoseAnimatorPose _pose, BoneSpring _mainBone, float _idleTime, bool _freezeIdle)
	{
		if (_pose == null || _mainBone?.transform == null)
		{
			return _mainBone?.originalLocal ?? Quaternion.identity;
		}
		BotSystemSpringPoseAnimatorPose.BoneOffset boneDataForMain = _pose.GetBoneDataForMain(_mainBone.transform);
		if (boneDataForMain == null || boneDataForMain.bone == null)
		{
			return _mainBone.originalLocal;
		}
		Quaternion localRotation = boneDataForMain.bone.localRotation;
		int curveIndex = 0;
		if (perBoneCurveIndex.TryGetValue(_mainBone.transform, out var value))
		{
			curveIndex = value;
		}
		float curveEval = _pose.GetCurveEval(curveIndex, _freezeIdle ? 1f : _idleTime, boneDataForMain.curveOffset);
		if ((bool)boneDataForMain.idleOffsetTransform)
		{
			Quaternion quaternion = Quaternion.Slerp(Quaternion.identity, boneDataForMain.idleOffsetTransform.localRotation, boneDataForMain.amount * curveEval);
			if (!boneDataForMain.additive)
			{
				return quaternion;
			}
			return localRotation * quaternion;
		}
		Quaternion quaternion2 = Quaternion.Euler(boneDataForMain.offsetEuler * (boneDataForMain.amount * curveEval));
		if (!boneDataForMain.additive)
		{
			return quaternion2;
		}
		return localRotation * quaternion2;
	}

	public void SetTargetsFromPose(BotSystemSpringPoseAnimatorPose _pose, bool _includeIdle, float _idleTime, float _amountMul = 1f)
	{
		if (_pose == null)
		{
			return;
		}
		LinkBonesToPose(_pose);
		foreach (BoneSpring bone in bones)
		{
			if (bone?.transform == null)
			{
				continue;
			}
			if (!bone.targetTransform)
			{
				bone.idleLocalDelta = Quaternion.identity;
				bone.targetLocal = bone.originalLocal;
				continue;
			}
			Quaternion localRotation = bone.targetTransform.localRotation;
			if (!_includeIdle)
			{
				bone.idleLocalDelta = Quaternion.identity;
				bone.targetLocal = localRotation;
				continue;
			}
			BotSystemSpringPoseAnimatorPose.BoneOffset boneDataForMain = _pose.GetBoneDataForMain(bone.transform);
			if (boneDataForMain == null)
			{
				bone.targetLocal = localRotation;
				continue;
			}
			int curveIndex = (perBoneCurveIndex.TryGetValue(bone.transform, out var value) ? value : 0);
			float curveEval = _pose.GetCurveEval(curveIndex, _idleTime, boneDataForMain.curveOffset);
			float num = boneDataForMain.amount * _amountMul;
			Quaternion quaternion;
			if ((bool)boneDataForMain.idleOffsetTransform)
			{
				Quaternion localRotation2 = boneDataForMain.idleOffsetTransform.localRotation;
				quaternion = Quaternion.Slerp(Quaternion.identity, localRotation2, num * curveEval);
			}
			else
			{
				quaternion = Quaternion.Euler(boneDataForMain.offsetEuler * (num * curveEval));
			}
			bone.idleLocalDelta = quaternion;
			bone.targetLocal = (boneDataForMain.additive ? (localRotation * quaternion) : quaternion);
		}
	}

	private void ApplyPoseInstant(BotSystemSpringPoseAnimatorPose _pose, float _poseLerp, float _idleTime, bool _freezeIdle)
	{
		if (_pose == null)
		{
			return;
		}
		LinkBonesToPose(_pose);
		foreach (BoneSpring bone in bones)
		{
			if (!bone.transform)
			{
				continue;
			}
			if (hasImpulse && previousPose != null && nextPose != null)
			{
				Quaternion quaternion = (bone.transform.parent ? bone.transform.parent.rotation : Quaternion.identity);
				BotSystemSpringPoseAnimatorPose.BoneOffset boneDataForMain = previousPose.GetBoneDataForMain(bone.transform);
				Quaternion quaternion2 = boneDataForMain?.targetWorldRotation ?? Quaternion.identity;
				bool num = boneDataForMain != null && Mathf.Abs(quaternion2.x * quaternion2.x + quaternion2.y * quaternion2.y + quaternion2.z * quaternion2.z + quaternion2.w * quaternion2.w - 1f) < 0.01f;
				Quaternion quaternion3 = (modelRoot ? modelRoot.rotation : Quaternion.identity);
				Quaternion quaternion4 = ((boneDataForMain != null) ? (quaternion3 * boneDataForMain.targetWorldRotation) : (quaternion * bone.originalLocal));
				Quaternion quaternion5 = (num ? (Quaternion.Inverse(quaternion) * quaternion4) : bone.originalLocal);
				int curveIndex = 0;
				if (previousPoseCurveIndex.TryGetValue(bone.transform, out var value))
				{
					curveIndex = value;
				}
				float curveEval = previousPose.GetCurveEval(curveIndex, _freezeIdle ? 1f : _idleTime, boneDataForMain?.curveOffset ?? 0f);
				Quaternion quaternion6 = quaternion5;
				if (boneDataForMain != null)
				{
					float amount = boneDataForMain.amount;
					if ((bool)boneDataForMain.idleOffsetTransform)
					{
						Quaternion localRotation = boneDataForMain.idleOffsetTransform.localRotation;
						Quaternion quaternion7 = Quaternion.Slerp(Quaternion.identity, localRotation, amount * curveEval);
						quaternion6 = (boneDataForMain.additive ? (quaternion5 * quaternion7) : quaternion7);
					}
					else
					{
						Quaternion quaternion8 = Quaternion.Euler(boneDataForMain.offsetEuler * (amount * curveEval));
						quaternion6 = (boneDataForMain.additive ? (quaternion5 * quaternion8) : quaternion8);
					}
				}
				BotSystemSpringPoseAnimatorPose.BoneOffset boneDataForMain2 = nextPose.GetBoneDataForMain(bone.transform);
				Quaternion quaternion9 = boneDataForMain2?.targetWorldRotation ?? Quaternion.identity;
				bool num2 = boneDataForMain2 != null && Mathf.Abs(quaternion9.x * quaternion9.x + quaternion9.y * quaternion9.y + quaternion9.z * quaternion9.z + quaternion9.w * quaternion9.w - 1f) < 0.01f;
				Quaternion quaternion10 = (modelRoot ? modelRoot.rotation : Quaternion.identity);
				Quaternion quaternion11 = ((boneDataForMain2 != null) ? (quaternion10 * boneDataForMain2.targetWorldRotation) : (quaternion * bone.originalLocal));
				Quaternion quaternion12 = (num2 ? (Quaternion.Inverse(quaternion) * quaternion11) : bone.originalLocal);
				int curveIndex2 = 0;
				if (perBoneCurveIndex.TryGetValue(bone.transform, out var value2))
				{
					curveIndex2 = value2;
				}
				float curveEval2 = nextPose.GetCurveEval(curveIndex2, _freezeIdle ? 1f : _idleTime, boneDataForMain2?.curveOffset ?? 0f);
				Quaternion quaternion13 = quaternion12;
				if (boneDataForMain2 != null)
				{
					float amount2 = boneDataForMain2.amount;
					if ((bool)boneDataForMain2.idleOffsetTransform)
					{
						Quaternion localRotation2 = boneDataForMain2.idleOffsetTransform.localRotation;
						Quaternion quaternion14 = Quaternion.Slerp(Quaternion.identity, localRotation2, amount2 * curveEval2);
						quaternion13 = (boneDataForMain2.additive ? (quaternion12 * quaternion14) : quaternion14);
					}
					else
					{
						Quaternion quaternion15 = Quaternion.Euler(boneDataForMain2.offsetEuler * (amount2 * curveEval2));
						quaternion13 = (boneDataForMain2.additive ? (quaternion12 * quaternion15) : quaternion15);
					}
				}
				bone.targetLocal = Quaternion.SlerpUnclamped(quaternion6, quaternion13, _poseLerp);
				continue;
			}
			if (!bone.targetTransform)
			{
				bone.idleLocalDelta = Quaternion.identity;
				bone.targetLocal = Quaternion.SlerpUnclamped(bone.targetLocal, bone.originalLocal, _poseLerp);
				continue;
			}
			Quaternion localRotation3 = bone.targetTransform.localRotation;
			BotSystemSpringPoseAnimatorPose.BoneOffset boneDataForMain3 = _pose.GetBoneDataForMain(bone.transform);
			if (boneDataForMain3 == null)
			{
				bone.targetLocal = Quaternion.SlerpUnclamped(bone.originalLocal, localRotation3, _poseLerp);
				continue;
			}
			int num3 = 0;
			num3 = (perBoneCurveIndex.TryGetValue(bone.transform, out var value3) ? value3 : 0);
			float curveEval3 = _pose.GetCurveEval(num3, _freezeIdle ? 1f : _idleTime, boneDataForMain3.curveOffset);
			float amount3 = boneDataForMain3.amount;
			if ((bool)boneDataForMain3.idleOffsetTransform)
			{
				Quaternion localRotation4 = boneDataForMain3.idleOffsetTransform.localRotation;
				Quaternion quaternion16 = (bone.idleLocalDelta = Quaternion.Slerp(Quaternion.identity, localRotation4, amount3 * curveEval3));
				Quaternion quaternion17 = (boneDataForMain3.additive ? (localRotation3 * quaternion16) : quaternion16);
				bone.targetLocal = Quaternion.SlerpUnclamped(localRotation3, quaternion17, _poseLerp);
			}
			else
			{
				Quaternion quaternion18 = (bone.idleLocalDelta = Quaternion.Euler(boneDataForMain3.offsetEuler * (amount3 * curveEval3)));
				Quaternion quaternion19 = (boneDataForMain3.additive ? (localRotation3 * quaternion18) : quaternion18);
				bone.targetLocal = Quaternion.SlerpUnclamped(localRotation3, quaternion19, _poseLerp);
			}
		}
	}

	private void UpdateSprings()
	{
		float num = 1f;
		float num2 = 1f;
		if (currentPose != null)
		{
			num = currentPose.springSpeedMultiplier * poseMotionSpeedApplied;
			num2 = currentPose.springDampingMultiplier;
		}
		float num3 = defaultSpringSpeed * num;
		float num4 = defaultSpringDamping * num2;
		if (num3 <= 0f)
		{
			Debug.LogWarning($"spring speed went bad ({num3}) on {base.gameObject.name}, clamping to 1");
			num3 = 1f;
		}
		if (num4 < 0f)
		{
			Debug.LogWarning($"spring damping went bad ({num4}) on {base.gameObject.name}, clamping to 0");
			num4 = 0f;
		}
		foreach (BoneSpring item in GetBonesSortedByDepth())
		{
			if ((bool)item.transform && !worldPhysicsBonesScratch.Contains(item.transform))
			{
				if (!item.overrideDefaultSpringValues && !bonesWithTempOverride.Contains(item))
				{
					item.spring.speed = num3;
					item.spring.damping = num4;
				}
				Quaternion target = BoneWorldRotationTarget(item);
				item.transform.rotation = BoneSpringRotation(item, target);
			}
		}
	}

	private Quaternion BoneWorldRotationTarget(BoneSpring _bone)
	{
		if (_bone.rotationTargetTimer > 0f)
		{
			return _bone.rotationTargetWorld;
		}
		Transform parent = _bone.transform.parent;
		if (!parent)
		{
			return _bone.targetLocal;
		}
		return parent.rotation * _bone.targetLocal;
	}

	private Quaternion BoneSpringRotation(BoneSpring _bone, Quaternion _target)
	{
		if (!BoneRotationFinite(_target))
		{
			return _bone.transform.rotation;
		}
		if (!BoneRotationFinite(_bone.spring.lastRotation) || !WorldPhysicsPositionFinite(_bone.spring.springVelocity))
		{
			_bone.spring.lastRotation = _bone.transform.rotation;
			_bone.spring.springVelocity = Vector3.zero;
			_bone.spring.setup = true;
		}
		if (_bone.rotationTargetTimer <= 0f || !_bone.rotationTargetInstant)
		{
			float deltaTime = Time.deltaTime;
			if (deltaTime <= 0f)
			{
				return _bone.spring.lastRotation;
			}
			float num = Mathf.Max(4f * Mathf.Max(0.01f, _bone.spring.speed), 2f * _bone.spring.springVelocity.magnitude);
			deltaTime = Mathf.Min(deltaTime, 16f / num);
			int num2 = Mathf.Clamp(Mathf.CeilToInt(num * deltaTime), 1, 16);
			float deltaTime2 = deltaTime / (float)num2;
			for (int i = 0; i < num2; i++)
			{
				SemiFunc.SpringQuaternionGet(_bone.spring, _target, deltaTime2);
			}
			return _bone.spring.lastRotation;
		}
		_bone.spring.lastRotation = _target;
		_bone.spring.springVelocity = Vector3.zero;
		return _target;
	}

	private static bool BoneRotationFinite(Quaternion _rotation)
	{
		if (float.IsFinite(_rotation.x) && float.IsFinite(_rotation.y) && float.IsFinite(_rotation.z) && float.IsFinite(_rotation.w))
		{
			return Quaternion.Dot(_rotation, _rotation) > 1.0000001E-06f;
		}
		return false;
	}

	private void BoneRotationTargetTick()
	{
		foreach (BoneSpring bone in bones)
		{
			if (bone != null && !(bone.rotationTargetTimer <= 0f))
			{
				bone.rotationTargetTimer = Mathf.Max(0f, bone.rotationTargetTimer - Time.deltaTime);
				if (bone.rotationTargetTimer <= 0f)
				{
					bone.rotationTargetInstant = false;
				}
			}
		}
	}

	private int GetDepth(Transform _t)
	{
		int num = 0;
		Transform transform = _t;
		Transform transform2 = (modelRoot ? modelRoot : base.transform);
		while (transform != null && transform != transform2)
		{
			num++;
			transform = transform.parent;
		}
		return num;
	}

	private List<BoneSpring> GetBonesSortedByDepth()
	{
		if (boneDepthComparison == null)
		{
			boneDepthComparison = (BoneSpring _a, BoneSpring _b) => ((bool)_a?.transform && (bool)_b?.transform) ? GetDepth(_a.transform).CompareTo(GetDepth(_b.transform)) : 0;
		}
		if (sortedBonesDirty || sortedBonesScratch.Count != bones.Count)
		{
			sortedBonesScratch.Clear();
			sortedBonesScratch.AddRange(bones);
			sortedBonesScratch.Sort(boneDepthComparison);
			sortedBonesDirty = false;
		}
		return sortedBonesScratch;
	}

	private List<Limb> GetLimbSolveOrder()
	{
		if (limbSolveOrderDirty)
		{
			if (limbDepthComparison == null)
			{
				limbDepthComparison = (Limb _a, Limb _b) => GetDepth(_a.rootTransform).CompareTo(GetDepth(_b.rootTransform));
			}
			limbSolveOrderCache.Clear();
			foreach (Limb limb in limbs)
			{
				if (limb != null && (bool)limb.rootTransform)
				{
					limbSolveOrderCache.Add(limb);
				}
			}
			limbSolveOrderCache.Sort(limbDepthComparison);
			limbSolveOrderDirty = false;
		}
		return limbSolveOrderCache;
	}

	private bool IsTransformPartOfExistingPose(Transform _t)
	{
		if (!_t)
		{
			return false;
		}
		Transform transform = _t;
		while (transform != null)
		{
			if (transform.GetComponent<BotSystemSpringPoseAnimatorPose>() != null)
			{
				return true;
			}
			if (transform == modelRoot)
			{
				break;
			}
			transform = transform.parent;
		}
		return false;
	}

	private void BakeIdsHere(Transform _root, bool _regenerateExisting)
	{
		if ((bool)_root)
		{
			AssignRecursive(_root, "", "ROOT[0]", _regenerateExisting);
		}
	}

	private void AssignRecursive(Transform _t, string _idxPath, string _nameOrdPath, bool _regen)
	{
		if (boneLookup.TryGetValue(_t, out var value) && (_regen || string.IsNullOrEmpty(value.indexPath) || string.IsNullOrEmpty(value.nameOrdinalPath)))
		{
			value.indexPath = _idxPath;
			value.nameOrdinalPath = _nameOrdPath;
		}
		int childCount = _t.childCount;
		Dictionary<string, int> dictionary = new Dictionary<string, int>(childCount);
		for (int i = 0; i < childCount; i++)
		{
			Transform child = _t.GetChild(i);
			dictionary.TryGetValue(child.name, out var value2);
			dictionary[child.name] = value2 + 1;
			string idxPath = (string.IsNullOrEmpty(_idxPath) ? i.ToString() : $"{_idxPath}/{i}");
			string nameOrdPath = $"{_nameOrdPath}/{child.name}[{value2}]";
			AssignRecursive(child, idxPath, nameOrdPath, _regen);
		}
	}

	private void BuildMainMaps(out Dictionary<string, Transform> _byIndex, out Dictionary<string, Transform> _byNameOrd)
	{
		_byIndex = new Dictionary<string, Transform>(1024);
		_byNameOrd = new Dictionary<string, Transform>(1024);
		Transform t = (modelRoot ? modelRoot : base.transform);
		WalkBuildMaps(t, "", "ROOT[0]", _byIndex, _byNameOrd);
	}

	private void WalkBuildMaps(Transform _t, string _idxPath, string _nameOrdPath, Dictionary<string, Transform> _byIndex, Dictionary<string, Transform> _byNameOrd)
	{
		if (boneLookup.TryGetValue(_t, out var value) && !string.IsNullOrEmpty(value.indexPath))
		{
			_byIndex[value.indexPath] = _t;
			if (!string.IsNullOrEmpty(value.nameOrdinalPath))
			{
				_byNameOrd[value.nameOrdinalPath] = _t;
			}
		}
		else
		{
			if (!_byIndex.ContainsKey(_idxPath))
			{
				_byIndex[_idxPath] = _t;
			}
			if (!_byNameOrd.ContainsKey(_nameOrdPath))
			{
				_byNameOrd[_nameOrdPath] = _t;
			}
		}
		Dictionary<string, int> dictionary = new Dictionary<string, int>(_t.childCount);
		for (int i = 0; i < _t.childCount; i++)
		{
			Transform child = _t.GetChild(i);
			dictionary.TryGetValue(child.name, out var value2);
			dictionary[child.name] = value2 + 1;
			string idxPath = (string.IsNullOrEmpty(_idxPath) ? i.ToString() : $"{_idxPath}/{i}");
			string nameOrdPath = $"{_nameOrdPath}/{child.name}[{value2}]";
			WalkBuildMaps(child, idxPath, nameOrdPath, _byIndex, _byNameOrd);
		}
	}

	private void LinkBonesToPose(BotSystemSpringPoseAnimatorPose _pose)
	{
		if (_pose == null || _lastLinkedPose == _pose)
		{
			return;
		}
		_lastLinkedPose = _pose;
		_pose.InvalidateBoneDataCache();
		_pose.BuildPoseMaps(out var _byIndex, out var _byNameOrd);
		Transform[] array = null;
		Dictionary<Transform, Transform> matches = null;
		Dictionary<Transform, string> names = null;
		int num = 0;
		foreach (BoneSpring bone in bones)
		{
			if (bone?.transform == null)
			{
				continue;
			}
			Transform transform = ResolvePoseTarget(bone, _byIndex, _byNameOrd, out var _adhocIdx, out var _adhocNameOrd);
			if (transform != null && !string.IsNullOrEmpty(_adhocIdx))
			{
				bone.indexPath = _adhocIdx;
				bone.nameOrdinalPath = _adhocNameOrd;
			}
			if (transform == null)
			{
				if (array == null)
				{
					array = _pose.GetComponentsInChildren<Transform>(includeInactive: true);
					matches = new Dictionary<Transform, Transform>();
					names = new Dictionary<Transform, string>();
				}
				transform = FindMatchingBoneInPose(bone.transform, _pose.transform, array, matches, names);
				if (transform != null)
				{
					BotSystemSpringPoseAnimatorPose.BoneOffset boneData = _pose.GetBoneData(transform);
					if (boneData != null && !string.IsNullOrEmpty(bone.indexPath))
					{
						boneData.indexPath = bone.indexPath;
						boneData.nameOrdinalPath = bone.nameOrdinalPath;
					}
					num++;
				}
			}
			bone.targetTransform = transform;
			if (!(transform != null))
			{
				continue;
			}
			BotSystemSpringPoseAnimatorPose.BoneOffset boneData2 = _pose.GetBoneData(transform);
			if (boneData2 != null)
			{
				boneData2.linkedMainRigBone = bone.transform;
			}
			if (string.IsNullOrEmpty(bone.indexPath) || string.IsNullOrEmpty(bone.nameOrdinalPath))
			{
				_pose.GetIdsForPoseBone(transform, out var _idx, out var _nameOrd);
				if (!string.IsNullOrEmpty(_idx) && string.IsNullOrEmpty(bone.indexPath))
				{
					bone.indexPath = _idx;
				}
				if (!string.IsNullOrEmpty(_nameOrd) && string.IsNullOrEmpty(bone.nameOrdinalPath))
				{
					bone.nameOrdinalPath = _nameOrd;
				}
			}
		}
		if (num > 0)
		{
			Debug.LogWarning($"[{base.name}] linked {num} bone(s) to pose '{_pose.poseName}' by name matching, the baked ids are stale. press REPAIR on the animator to make it stick.");
		}
		_pose.InvalidateBoneDataCache();
	}

	private Transform ResolvePoseTarget(BoneSpring _b, Dictionary<string, Transform> _poseByIndex, Dictionary<string, Transform> _poseByNameOrd, out string _adhocIdx, out string _adhocNameOrd)
	{
		_adhocIdx = null;
		_adhocNameOrd = null;
		Transform value = null;
		if (!string.IsNullOrEmpty(_b.indexPath))
		{
			_poseByIndex.TryGetValue(_b.indexPath, out value);
		}
		if (value != null && value.name != _b.transform.name)
		{
			value = null;
		}
		if (value == null && !string.IsNullOrEmpty(_b.nameOrdinalPath))
		{
			_poseByNameOrd.TryGetValue(_b.nameOrdinalPath, out value);
		}
		if (value == null && (string.IsNullOrEmpty(_b.indexPath) || string.IsNullOrEmpty(_b.nameOrdinalPath)))
		{
			string text = "";
			string text2 = "ROOT[0]";
			List<Transform> list = new List<Transform>();
			Transform parent = _b.transform;
			Transform transform = (modelRoot ? modelRoot : base.transform);
			while ((bool)parent && parent != transform)
			{
				list.Add(parent);
				parent = parent.parent;
			}
			list.Reverse();
			foreach (Transform item in list)
			{
				int siblingIndex = item.GetSiblingIndex();
				text = (string.IsNullOrEmpty(text) ? siblingIndex.ToString() : $"{text}/{siblingIndex}");
				int num = 0;
				for (int i = 0; i < siblingIndex; i++)
				{
					if (item.parent.GetChild(i).name == item.name)
					{
						num++;
					}
				}
				text2 = $"{text2}/{item.name}[{num}]";
			}
			if (_poseByIndex.TryGetValue(text, out value) && value.name != _b.transform.name)
			{
				value = null;
			}
			if (value == null)
			{
				_poseByNameOrd.TryGetValue(text2, out value);
			}
			if (value != null)
			{
				_adhocIdx = text;
				_adhocNameOrd = text2;
			}
		}
		return value;
	}

	private string NormalizeBoneName(string _s)
	{
		if (string.IsNullOrEmpty(_s))
		{
			return _s;
		}
		return Regex.Replace(Regex.Replace(Regex.Replace(_s.Trim(), "\\s+", " "), "\\d+", "").Replace("_", " ").Replace("-", " "), "\\s+", " ").Trim().ToLowerInvariant();
	}

	private Transform FindMatchingBoneInPose(Transform _runtimeBone, Transform _poseRoot)
	{
		if (!_runtimeBone || !_poseRoot)
		{
			return null;
		}
		return FindMatchingBoneInPose(_runtimeBone, _poseRoot, _poseRoot.GetComponentsInChildren<Transform>(includeInactive: true), new Dictionary<Transform, Transform>(), new Dictionary<Transform, string>());
	}

	private string NormalizedBoneNameGet(Transform _bone, Dictionary<Transform, string> _names)
	{
		if (!_names.TryGetValue(_bone, out var value))
		{
			value = NormalizeBoneName(_bone.name);
			_names.Add(_bone, value);
		}
		return value;
	}

	private Transform FindMatchingBoneInPose(Transform _runtimeBone, Transform _poseRoot, Transform[] _allInPose, Dictionary<Transform, Transform> _matches, Dictionary<Transform, string> _names)
	{
		if (!_runtimeBone || !_poseRoot)
		{
			return null;
		}
		if (_matches.TryGetValue(_runtimeBone, out var value))
		{
			return value;
		}
		Transform transform = null;
		if ((bool)_runtimeBone.parent && _runtimeBone.parent != modelRoot)
		{
			transform = FindMatchingBoneInPose(_runtimeBone.parent, _poseRoot, _allInPose, _matches, _names);
		}
		string text = NormalizedBoneNameGet(_runtimeBone, _names);
		List<Transform> list = new List<Transform>();
		if (transform != null)
		{
			for (int i = 0; i < transform.childCount; i++)
			{
				Transform child = transform.GetChild(i);
				if (NormalizedBoneNameGet(child, _names) == text)
				{
					list.Add(child);
				}
			}
		}
		if (list.Count == 0)
		{
			foreach (Transform transform2 in _allInPose)
			{
				if (NormalizedBoneNameGet(transform2, _names) == text)
				{
					list.Add(transform2);
				}
			}
		}
		if (list.Count == 0)
		{
			_matches[_runtimeBone] = null;
			return null;
		}
		if (list.Count == 1)
		{
			return _matches[_runtimeBone] = list[0];
		}
		int siblingIndex = _runtimeBone.GetSiblingIndex();
		list.Sort((Transform _a, Transform _b) => _a.GetSiblingIndex().CompareTo(_b.GetSiblingIndex()));
		if (siblingIndex < list.Count)
		{
			Transform transform4 = list[siblingIndex];
			return _matches[_runtimeBone] = transform4;
		}
		return _matches[_runtimeBone] = list[0];
	}

	private List<Transform> GetSiblingsWithSameNormalizedName(Transform _t)
	{
		List<Transform> list = new List<Transform>();
		if (!_t || !_t.parent)
		{
			return list;
		}
		string text = NormalizeBoneName(_t.name);
		for (int i = 0; i < _t.parent.childCount; i++)
		{
			Transform child = _t.parent.GetChild(i);
			if (NormalizeBoneName(child.name) == text)
			{
				list.Add(child);
			}
		}
		return list;
	}

	private int GetBoneMatchScore(Transform _runtimeBone, Transform _poseBone, Transform _runtimeRoot, Transform _poseRoot)
	{
		int num = 0;
		List<string> parentChain = GetParentChain(_runtimeBone, _runtimeRoot);
		List<string> parentChain2 = GetParentChain(_poseBone, _poseRoot);
		int num2 = Mathf.Min(parentChain.Count, parentChain2.Count);
		for (int i = 1; i <= num2; i++)
		{
			int index = parentChain.Count - i;
			int index2 = parentChain2.Count - i;
			if (!(parentChain[index] == parentChain2[index2]))
			{
				break;
			}
			num += 10;
		}
		if (_runtimeBone.GetSiblingIndex() == _poseBone.GetSiblingIndex())
		{
			num += 100;
		}
		return num;
	}

	private List<string> GetParentChain(Transform _target, Transform _root)
	{
		List<string> list = new List<string>();
		Transform parent = _target.parent;
		while (parent != null && parent != _root)
		{
			list.Insert(0, parent.name);
			parent = parent.parent;
		}
		return list;
	}

	private void RepairPoseChildIndexPathsRuntime()
	{
		if (modelRoot == null)
		{
			return;
		}
		foreach (BotSystemSpringPoseAnimatorPose availablePose in availablePoses)
		{
			if (availablePose == null)
			{
				continue;
			}
			foreach (BotSystemSpringPoseAnimatorPose.BoneOffset boneOffset in availablePose.boneOffsets)
			{
				if ((bool)boneOffset.bone)
				{
					boneOffset.childIndexPath = GetVisibleIndexPath(boneOffset.bone, availablePose.transform);
				}
			}
		}
		_lastLinkedPose = null;
	}

	public void ImpulseSetPose(BotSystemSpringPoseAnimatorPose _pose, float _time)
	{
		ImpulseSetPose(_pose, _time, defaultImpulseCurve);
	}

	public void ImpulseSetPose(BotSystemSpringPoseAnimatorPose _pose, float _time, AnimationCurve _transitionCurve)
	{
		if (_pose == null)
		{
			return;
		}
		ClearAllLimbStretches();
		poseHoldOverrideTimer = 0.1f;
		isPoseActive = true;
		if (!hasImpulse || !(nextPose == _pose))
		{
			PoseBlendReset();
			if (currentPose != _pose)
			{
				currentPose = _pose;
				ReassignCurvesForPose(currentPose);
				LinkBonesToPose(currentPose);
			}
			SetTargetsFromPose(currentPose, _includeIdle: true, currentPoseIdleTime);
		}
	}

	public void BlendToPose(BotSystemSpringPoseAnimatorPose _pose, float _time)
	{
		BlendToPose(_pose, _time, defaultImpulseCurve);
	}

	public void BlendToPose(BotSystemSpringPoseAnimatorPose _pose, float _time, AnimationCurve _transitionCurve)
	{
		if (_pose == null)
		{
			return;
		}
		if (_time <= 0.0001f)
		{
			ImpulseSetPose(_pose, 0f, _transitionCurve);
			return;
		}
		ClearAllLimbStretches();
		poseHoldOverrideTimer = Mathf.Max(poseHoldOverrideTimer, Mathf.Max(0.1f, _time + Time.deltaTime));
		isPoseActive = true;
		if (hasImpulse && nextPose == _pose)
		{
			return;
		}
		if (!hasImpulse && currentPose == _pose)
		{
			SetTargetsFromPose(currentPose, _includeIdle: true, currentPoseIdleTime);
			return;
		}
		PoseBlendReset();
		foreach (BoneSpring bone in bones)
		{
			if (!(bone?.transform == null))
			{
				impulseStartLocal[bone.transform] = bone.transform.localRotation;
			}
		}
		currentPose = _pose;
		currentPoseIdleTime = 0f;
		nextPose = _pose;
		impulseTime = Mathf.Max(0.0001f, _time);
		impulseTimer = 0f;
		hasImpulse = true;
		impulseTransitionCurve = _transitionCurve ?? defaultImpulseCurve;
		ReassignCurvesForPose(currentPose);
		LinkBonesToPose(currentPose);
		foreach (BoneSpring bone2 in bones)
		{
			if (!(bone2?.transform == null) && impulseStartLocal.TryGetValue(bone2.transform, out var value))
			{
				bone2.targetLocal = value;
			}
		}
	}

	internal bool PoseBlendComplete(BotSystemSpringPoseAnimatorPose _pose)
	{
		if (currentPose == _pose)
		{
			return !hasImpulse;
		}
		return false;
	}

	public void OverridePoseMotionSpeed(float _speedMultiplier, float _time = 0.1f)
	{
		poseMotionSpeedOverride = Mathf.Max(0.1f, _speedMultiplier);
		poseMotionSpeedApplied = poseMotionSpeedOverride;
		poseMotionSpeedOverrideTimer = Mathf.Max(poseMotionSpeedOverrideTimer, Mathf.Max(0f, _time));
	}

	public BotSystemSpringPoseAnimatorPose GetPoseByName(string _poseNameToFind)
	{
		if (string.IsNullOrEmpty(_poseNameToFind))
		{
			return null;
		}
		for (int i = 0; i < availablePoses.Count; i++)
		{
			BotSystemSpringPoseAnimatorPose botSystemSpringPoseAnimatorPose = availablePoses[i];
			if ((bool)botSystemSpringPoseAnimatorPose && string.Equals(botSystemSpringPoseAnimatorPose.poseName, _poseNameToFind, StringComparison.OrdinalIgnoreCase))
			{
				return botSystemSpringPoseAnimatorPose;
			}
		}
		return null;
	}

	public void SetPoseByName(string _poseNameToSet, float _transitionTime = 0.5f)
	{
		if (string.IsNullOrEmpty(_poseNameToSet))
		{
			Debug.LogWarning("tried to set a pose with no name on " + base.gameObject.name);
			return;
		}
		BotSystemSpringPoseAnimatorPose poseByName = GetPoseByName(_poseNameToSet);
		if ((bool)poseByName)
		{
			ImpulseSetPose(poseByName, _transitionTime);
		}
		else
		{
			Debug.LogWarning("no pose called '" + _poseNameToSet + "' in availablePoses on " + base.gameObject.name);
		}
	}

	public void OverrideBoneLocalRotation(Transform _bone, Quaternion _localRotation, float _time = 0.1f)
	{
		if ((bool)_bone && BoneRotationFinite(_localRotation) && float.IsFinite(_time) && !(_time <= 0f))
		{
			boneLocalRotationOverrideTransform = _bone;
			boneLocalRotationOverride = _localRotation;
			boneLocalRotationOverrideTimer = Mathf.Max(boneLocalRotationOverrideTimer, _time);
		}
	}

	public void DeactivatePose()
	{
		isPoseActive = false;
		ResetTargetsToOriginal();
	}

	public void DeactivatePoseAll()
	{
		isPoseActive = false;
		ResetTargetsToOriginal();
	}

	private void ResetTargetsToOriginal()
	{
		foreach (BoneSpring bone in bones)
		{
			if (!(bone?.transform == null))
			{
				bone.targetLocal = bone.originalLocal;
				bone.idleLocalDelta = Quaternion.identity;
			}
		}
	}

	private BoneSpring NearestAncestorInMap(Transform _t, Dictionary<Transform, BoneSpring> _map)
	{
		Transform transform = (_t ? _t.parent : null);
		Transform rootSentinel = RootSentinel;
		while (transform != null && transform != rootSentinel)
		{
			if (_map.TryGetValue(transform, out var value))
			{
				return value;
			}
			transform = transform.parent;
		}
		return null;
	}

	private int CompareByHierarchy(BoneSpring _a, BoneSpring _b)
	{
		if (_a == null || _b == null || !_a.transform || !_b.transform)
		{
			return 0;
		}
		List<Transform> list = new List<Transform>();
		List<Transform> list2 = new List<Transform>();
		Transform rootSentinel = RootSentinel;
		Transform parent = _a.transform;
		while (parent != null && parent != rootSentinel)
		{
			list.Insert(0, parent);
			parent = parent.parent;
		}
		Transform parent2 = _b.transform;
		while (parent2 != null && parent2 != rootSentinel)
		{
			list2.Insert(0, parent2);
			parent2 = parent2.parent;
		}
		int num = Mathf.Min(list.Count, list2.Count);
		for (int i = 0; i < num; i++)
		{
			if (list[i] != list2[i])
			{
				return list[i].GetSiblingIndex().CompareTo(list2[i].GetSiblingIndex());
			}
		}
		return list.Count.CompareTo(list2.Count);
	}

	private string StripMain(string _s)
	{
		if (!string.IsNullOrEmpty(_s))
		{
			return _s.Replace("Main", "").Trim();
		}
		return _s;
	}

	public Limb GetLimbByName(string _limbName)
	{
		if (string.IsNullOrEmpty(_limbName))
		{
			return null;
		}
		foreach (Limb limb in limbs)
		{
			if (string.Equals(limb.name, _limbName, StringComparison.OrdinalIgnoreCase))
			{
				return limb;
			}
		}
		return null;
	}

	internal bool TryGetBoneSpring(Transform _bone, out BoneSpring _result)
	{
		return boneLookup.TryGetValue(_bone, out _result);
	}

	internal bool OverrideBoneWorldRotationTarget(Transform _bone, Quaternion _worldRotation, bool _instant = false, float _time = 0.1f)
	{
		if (!_bone || !boneLookup.TryGetValue(_bone, out var value))
		{
			return false;
		}
		if (!BoneRotationFinite(_worldRotation) || !float.IsFinite(_time) || _time <= 0f)
		{
			return false;
		}
		value.rotationTargetWorld = _worldRotation;
		value.rotationTargetTimer = Mathf.Max(value.rotationTargetTimer, _time);
		value.rotationTargetInstant = _instant;
		if (_instant)
		{
			value.spring.lastRotation = _worldRotation;
			value.spring.springVelocity = Vector3.zero;
			_bone.rotation = _worldRotation;
		}
		return true;
	}

	internal void ReleaseBoneWorldRotationTarget(Transform _bone)
	{
		if ((bool)_bone && boneLookup.TryGetValue(_bone, out var value))
		{
			value.rotationTargetTimer = 0f;
			value.rotationTargetInstant = false;
		}
	}

	public Limb GetLimbContainingBone(Transform _bone)
	{
		if (!_bone)
		{
			return null;
		}
		foreach (Limb limb in limbs)
		{
			foreach (BoneSpring bone in limb.bones)
			{
				if (bone.transform == _bone)
				{
					return limb;
				}
			}
		}
		return null;
	}

	internal bool LimbUsesWorldPhysics(Transform _bone)
	{
		return GetLimbContainingBone(_bone)?.UsesWorldPhysics ?? false;
	}

	private static Vector3 SafeNormalize(Vector3 _v, Vector3 _fallback)
	{
		float sqrMagnitude = _v.sqrMagnitude;
		if (!(sqrMagnitude > 1.0000001E-06f))
		{
			return _fallback;
		}
		return _v / Mathf.Sqrt(sqrMagnitude);
	}

	private Vector3 BuildStableUpWithHysteresis(Vector3 _forward, Vector3 _upRef, Vector3 _prevUp, Vector3 _bindUp, ref Vector3 _stableAxis, ref bool _inParallelMode)
	{
		_forward = SafeNormalize(_forward, Vector3.forward);
		Vector3 vector = SafeNormalize(_upRef, Vector3.up);
		float num = Mathf.Abs(Vector3.Dot(_forward, vector));
		if (_inParallelMode)
		{
			if (num < 0.98f)
			{
				_inParallelMode = false;
			}
		}
		else if (num > 0.995f)
		{
			_inParallelMode = true;
		}
		if (_inParallelMode)
		{
			Vector3 v = Vector3.ProjectOnPlane(_stableAxis, _forward);
			if (v.sqrMagnitude > 1.0000001E-06f)
			{
				return _stableAxis = SafeNormalize(v, _stableAxis);
			}
			v = Vector3.ProjectOnPlane(_bindUp, _forward);
			if (v.sqrMagnitude > 1.0000001E-06f)
			{
				return _stableAxis = SafeNormalize(v, _bindUp);
			}
			v = Vector3.ProjectOnPlane(_prevUp, _forward);
			if (v.sqrMagnitude > 1.0000001E-06f)
			{
				return _stableAxis = SafeNormalize(v, _prevUp);
			}
			Vector3 v2 = Vector3.Cross(_forward, _bindUp);
			if (v2.sqrMagnitude > 1.0000001E-06f)
			{
				return _stableAxis = SafeNormalize(Vector3.Cross(SafeNormalize(v2, Vector3.right), _forward), Vector3.up);
			}
			_stableAxis = BuildStableUp(_forward, vector, _prevUp);
			return _stableAxis;
		}
		Vector3 v3 = Vector3.ProjectOnPlane(vector, _forward);
		if (v3.sqrMagnitude > 1.0000001E-06f)
		{
			return _stableAxis = SafeNormalize(v3, vector);
		}
		_stableAxis = vector;
		return vector;
	}

	private static Vector3 BuildStableUp(Vector3 _forward, Vector3 _upRef, Vector3 _prevUp)
	{
		_forward = SafeNormalize(_forward, Vector3.forward);
		Vector3 vector = SafeNormalize(_upRef, Vector3.up);
		if (Mathf.Abs(Vector3.Dot(_forward, vector)) > 0.995f && _prevUp.sqrMagnitude > 1.0000001E-06f)
		{
			Vector3 v = Vector3.ProjectOnPlane(_prevUp, _forward);
			if (v.sqrMagnitude > 1.0000001E-06f)
			{
				return SafeNormalize(v, vector);
			}
		}
		Vector3 v2 = Vector3.ProjectOnPlane(vector, _forward);
		if (v2.sqrMagnitude > 1.0000001E-06f)
		{
			return SafeNormalize(v2, vector);
		}
		v2 = Vector3.ProjectOnPlane((Mathf.Abs(_forward.y) < 0.95f) ? Vector3.up : Vector3.right, _forward);
		return SafeNormalize(v2, Vector3.up);
	}

	private static Quaternion LookRotationNoRoll(Vector3 _forward, Vector3 _upRef, Vector3 _prevUp, out Vector3 _usedUp)
	{
		if (_forward.sqrMagnitude < 1.0000001E-06f)
		{
			_usedUp = ((_prevUp.sqrMagnitude > 1.0000001E-06f) ? _prevUp : Vector3.up);
			return Quaternion.LookRotation(Vector3.forward, _usedUp);
		}
		_forward = SafeNormalize(_forward, Vector3.forward);
		_usedUp = BuildStableUp(_forward, _upRef, _prevUp);
		return Quaternion.LookRotation(_forward, _usedUp);
	}

	private Quaternion LookRotationNoRollWithHysteresis(Vector3 _forward, Vector3 _upRef, Vector3 _prevUp, Vector3 _bindUp, ref Vector3 _stableAxis, ref bool _inParallelMode, out Vector3 _usedUp)
	{
		if (_forward.sqrMagnitude < 1.0000001E-06f)
		{
			_usedUp = ((_prevUp.sqrMagnitude > 1.0000001E-06f) ? _prevUp : _bindUp);
			return Quaternion.LookRotation(Vector3.forward, _usedUp);
		}
		_forward = SafeNormalize(_forward, Vector3.forward);
		_usedUp = BuildStableUpWithHysteresis(_forward, _upRef, _prevUp, _bindUp, ref _stableAxis, ref _inParallelMode);
		Vector3 vector = Vector3.ProjectOnPlane(_prevUp, _forward);
		if (vector.sqrMagnitude > 1.0000001E-06f)
		{
			vector.Normalize();
			float value = Vector3.SignedAngle(vector, _usedUp, _forward);
			float num = Mathf.Min(45f, 1080f * Mathf.Max(0f, Time.deltaTime));
			_usedUp = Quaternion.AngleAxis(Mathf.Clamp(value, 0f - num, num), _forward) * vector;
		}
		_stableAxis = _usedUp;
		return Quaternion.LookRotation(_forward, _usedUp);
	}

	private static Quaternion RemoveRoll(Quaternion _q, Vector3 _upRef, Vector3 _prevUp, out Vector3 _usedUp)
	{
		return LookRotationNoRoll(_q * Vector3.forward, _upRef, _prevUp, out _usedUp);
	}

	private static Quaternion FromToRotationSafe(Vector3 _from, Vector3 _to)
	{
		Vector3 vector = SafeNormalize(_from, Vector3.forward);
		Vector3 vector2 = SafeNormalize(_to, vector);
		float num = Vector3.Dot(vector, vector2);
		if (num < -0.9999f)
		{
			Vector3 rhs = ((Mathf.Abs(vector.y) < 0.95f) ? Vector3.up : Vector3.right);
			Vector3 axis = SafeNormalize(Vector3.Cross(vector, rhs), Vector3.up);
			return Quaternion.AngleAxis(180f, axis);
		}
		if (num > 0.9999f)
		{
			return Quaternion.identity;
		}
		return Quaternion.FromToRotation(vector, vector2);
	}

	private static Vector3 TransportUp(Vector3 _prevFwd, Vector3 _newFwd, Vector3 _prevUp)
	{
		Vector3 vector = SafeNormalize(_newFwd, Vector3.forward);
		return SafeNormalize(Vector3.ProjectOnPlane(FromToRotationSafe(SafeNormalize((_prevFwd.sqrMagnitude < 1.0000001E-06f) ? vector : _prevFwd, vector), vector) * ((_prevUp.sqrMagnitude < 1.0000001E-06f) ? Vector3.up : _prevUp), vector), Vector3.up);
	}

	private static Quaternion LookRotationNoRollTransport(Vector3 _forward, Vector3 _upRef, ref Vector3 _prevFwd, ref Vector3 _prevUp, float _maxTwistDegPerSec = 1080f)
	{
		if (_forward.sqrMagnitude < 1.0000001E-06f)
		{
			Vector3 forward = ((_prevFwd.sqrMagnitude > 1.0000001E-06f) ? _prevFwd : Vector3.forward);
			Vector3 upwards = ((_prevUp.sqrMagnitude > 1.0000001E-06f) ? _prevUp : Vector3.up);
			return Quaternion.LookRotation(forward, upwards);
		}
		Vector3 vector = SafeNormalize(_forward, Vector3.forward);
		Vector3 vector2 = TransportUp(_prevFwd, vector, _prevUp);
		Vector3 v = Vector3.ProjectOnPlane(SafeNormalize(_upRef, Vector3.up), vector);
		Vector3 to = ((v.sqrMagnitude > 1.0000001E-06f) ? SafeNormalize(v, Vector3.up) : vector2);
		Vector3 vector3 = vector2;
		float num = Mathf.Min(45f, _maxTwistDegPerSec * Mathf.Max(0f, Time.deltaTime));
		Vector3 vector4 = Quaternion.AngleAxis(Mathf.Clamp(Vector3.SignedAngle(vector3, to, vector), 0f - num, num), vector) * vector3;
		_prevFwd = vector;
		_prevUp = vector4;
		return Quaternion.LookRotation(vector, vector4);
	}

	private Quaternion LookRotationNoRollTransportWithHysteresis(Vector3 _forward, Vector3 _upRef, Vector3 _bindUp, ref Vector3 _prevFwd, ref Vector3 _prevUp, ref Vector3 _stableAxis, ref bool _inParallelMode, float _maxTwistDegPerSec = 1080f)
	{
		if (_forward.sqrMagnitude < 1.0000001E-06f)
		{
			Vector3 forward = ((_prevFwd.sqrMagnitude > 1.0000001E-06f) ? _prevFwd : Vector3.forward);
			Vector3 upwards = ((_prevUp.sqrMagnitude > 1.0000001E-06f) ? _prevUp : _bindUp);
			return Quaternion.LookRotation(forward, upwards);
		}
		Vector3 vector = SafeNormalize(_forward, Vector3.forward);
		Vector3 vector2 = TransportUp(_prevFwd, vector, _prevUp);
		float num = Mathf.Abs(Vector3.Dot(vector, SafeNormalize(_upRef, Vector3.up)));
		if (_inParallelMode)
		{
			if (num < 0.98f)
			{
				_inParallelMode = false;
			}
		}
		else if (num > 0.995f)
		{
			_inParallelMode = true;
		}
		Vector3 to;
		if (_inParallelMode)
		{
			Vector3 v = Vector3.ProjectOnPlane(_stableAxis, vector);
			if (v.sqrMagnitude > 1.0000001E-06f)
			{
				to = SafeNormalize(v, _stableAxis);
			}
			else
			{
				v = Vector3.ProjectOnPlane(_bindUp, vector);
				to = ((!(v.sqrMagnitude > 1.0000001E-06f)) ? vector2 : SafeNormalize(v, _bindUp));
			}
		}
		else
		{
			Vector3 v2 = Vector3.ProjectOnPlane(SafeNormalize(_upRef, Vector3.up), vector);
			to = ((v2.sqrMagnitude > 1.0000001E-06f) ? SafeNormalize(v2, Vector3.up) : vector2);
		}
		Vector3 vector3 = vector2;
		float num2 = Mathf.Min(45f, _maxTwistDegPerSec * Mathf.Max(0f, Time.deltaTime));
		Vector3 vector4 = Quaternion.AngleAxis(Mathf.Clamp(Vector3.SignedAngle(vector3, to, vector), 0f - num2, num2), vector) * vector3;
		_prevFwd = vector;
		_prevUp = vector4;
		_stableAxis = vector4;
		return Quaternion.LookRotation(vector, vector4);
	}

	private void CaptureBind(LimbChain _c)
	{
		if (_c == null || _c.root == null || _c.joints == null || _c.joints.Length < 2)
		{
			return;
		}
		int num = _c.joints.Length - 1;
		_c.lenBind = new float[num];
		_c.upRoot = new Vector3[num];
		_c.bindMeshScaleY = new float[num + 1];
		_c.bindMeshScaleZ = new float[num + 1];
		for (int i = 0; i < num; i++)
		{
			Transform transform = _c.joints[i];
			Transform transform2 = _c.joints[i + 1];
			if ((bool)transform && (bool)transform2)
			{
				Vector3 vector = transform2.position - transform.position;
				_c.lenBind[i] = vector.magnitude;
				Vector3 up = transform.up;
				_c.upRoot[i] = _c.root.InverseTransformDirection(up);
				if (_c.meshes != null && i < _c.meshes.Length && (bool)_c.meshes[i])
				{
					_c.bindMeshScaleY[i] = _c.meshes[i].localScale.y;
					_c.bindMeshScaleZ[i] = _c.meshes[i].localScale.z;
				}
				else
				{
					_c.bindMeshScaleY[i] = 1f;
					_c.bindMeshScaleZ[i] = 1f;
				}
			}
		}
		if (_c.meshes != null && num < _c.meshes.Length && (bool)_c.meshes[num])
		{
			_c.bindMeshScaleY[num] = _c.meshes[num].localScale.y;
			_c.bindMeshScaleZ[num] = _c.meshes[num].localScale.z;
		}
		else
		{
			_c.bindMeshScaleY[num] = 1f;
			_c.bindMeshScaleZ[num] = 1f;
		}
		if (_c.grabPoint != null && _c.joints.Length != 0)
		{
			Transform transform3 = _c.joints[_c.joints.Length - 1];
			if (transform3 != null)
			{
				_c.bindTipOffset = transform3.InverseTransformVector(_c.grabPoint.position - transform3.position);
			}
		}
		else
		{
			_c.bindTipOffset = Vector3.zero;
		}
		_c.lastUp = new Vector3[num + 1];
		_c.lastUpRoot = (_c.root ? _c.root.up : Vector3.up);
		_c.lastFwdRoot = (_c.root ? _c.root.forward : Vector3.forward);
		_c.bindUpRoot = (_c.root ? _c.root.up : Vector3.up);
		_c.lastStableAxisRoot = _c.bindUpRoot;
		_c.inParallelModeRoot = false;
		Transform parent = _c.root.parent;
		if (parent != null && IsLimbRootName(parent.name))
		{
			_c.restLimbRootLocalRotation = parent.localRotation;
		}
		else
		{
			_c.restLimbRootLocalRotation = Quaternion.identity;
		}
		_c.bindFwdLocal = new Vector3[num + 1];
		_c.bindUpLocal = new Vector3[num + 1];
		_c.bindAxisFix = new Quaternion[num + 1];
		for (int j = 0; j < num; j++)
		{
			Transform transform4 = _c.joints[j];
			Transform transform5 = _c.joints[j + 1];
			if (!transform4 || !transform5)
			{
				_c.bindFwdLocal[j] = Vector3.forward;
				_c.bindUpLocal[j] = Vector3.up;
				_c.bindAxisFix[j] = Quaternion.identity;
				continue;
			}
			Vector3 vector2 = transform4.InverseTransformDirection(transform5.position - transform4.position);
			vector2 = ((vector2.sqrMagnitude > 1.0000001E-06f) ? vector2.normalized : Vector3.forward);
			Vector3 vector3 = (transform4 ? transform4.InverseTransformDirection(transform4.up) : Vector3.up);
			vector3 = ((vector3.sqrMagnitude > 1.0000001E-06f) ? vector3.normalized : Vector3.up);
			vector3 = BuildStableUp(vector2, vector3, Vector3.zero);
			_c.bindFwdLocal[j] = vector2;
			_c.bindUpLocal[j] = vector3;
			_c.bindAxisFix[j] = Quaternion.LookRotation(vector2, vector3);
		}
		Transform transform6 = _c.joints[num];
		Vector3 vector4 = ((!transform6 || !(_c.bindTipOffset.sqrMagnitude > 1.0000001E-06f)) ? ((num > 0) ? _c.bindFwdLocal[num - 1] : Vector3.forward) : _c.bindTipOffset.normalized);
		Vector3 vector5 = (transform6 ? transform6.InverseTransformDirection(transform6.up) : Vector3.up);
		vector5 = ((vector5.sqrMagnitude > 1.0000001E-06f) ? vector5.normalized : Vector3.up);
		vector5 = BuildStableUp(vector4, vector5, Vector3.zero);
		_c.bindFwdLocal[num] = vector4;
		_c.bindUpLocal[num] = vector5;
		_c.bindAxisFix[num] = Quaternion.LookRotation(vector4, vector5);
		_c.lastStableAxis = new Vector3[num + 1];
		_c.inParallelMode = new bool[num + 1];
		for (int k = 0; k <= num; k++)
		{
			LimbRotationHistorySet(_c, k);
			_c.inParallelMode[k] = false;
		}
		_c.isInitialized = true;
	}

	private void SolveTo(LimbChain _c, Vector3 _target, float _straightenDist = 0.15f, float _fullyPosedDist = 0.05f, bool _instantEndpoint = false)
	{
		if (_c == null || !_c.isInitialized || _c.root == null || _c.joints == null || !WorldPhysicsPositionFinite(_target) || Time.deltaTime <= 0f)
		{
			return;
		}
		int num = _c.joints.Length - 1;
		if (num < 1)
		{
			return;
		}
		for (int i = 0; i <= num; i++)
		{
			if (!_c.joints[i])
			{
				return;
			}
		}
		_c.stretchEngageWeight = Mathf.MoveTowards(_c.stretchEngageWeight, 1f, Time.deltaTime / Mathf.Max(0.01f, limbStretchEngageTime));
		float num2 = Mathf.SmoothStep(0f, 1f, _c.stretchEngageWeight);
		if (_c.lastUp == null || _c.lastUp.Length != num + 1)
		{
			_c.lastUp = new Vector3[num + 1];
			for (int j = 0; j <= num; j++)
			{
				LimbRotationHistorySet(_c, j);
			}
		}
		if (_c.lastStableAxis == null || _c.lastStableAxis.Length != num + 1)
		{
			_c.lastStableAxis = new Vector3[num + 1];
			_c.inParallelMode = new bool[num + 1];
			for (int k = 0; k <= num; k++)
			{
				_c.lastStableAxis[k] = (_c.joints[k] ? _c.joints[k].TransformDirection(_c.bindUpLocal[k]) : Vector3.up);
				_c.inParallelMode[k] = false;
			}
		}
		float num3 = (currentPose ? currentPose.springSpeedMultiplier : 1f) * poseMotionSpeedApplied;
		float num4 = (currentPose ? currentPose.springDampingMultiplier : 1f);
		float speed = Mathf.Max(1f, defaultSpringSpeed * num3);
		float damping = Mathf.Max(0f, defaultSpringDamping * num4);
		_c.EnsureSolveScratch();
		if (num2 < 1f)
		{
			LimbStretchEngageCapture(_c);
		}
		Array.Copy(_c.lastUp, _c.solvePreviousUp, num + 1);
		float[] solveSegmentLengths = _c.solveSegmentLengths;
		for (int l = 0; l < num; l++)
		{
			solveSegmentLengths[l] = _c.lenBind[l];
		}
		bool flag = (bool)_c.grabPoint && _c.grabPoint != _c.joints[num] && _c.bindTipOffset.sqrMagnitude > 0.001f;
		solveSegmentLengths[num] = (flag ? _c.bindTipOffset.magnitude : ((num > 0) ? (_c.lenBind[num - 1] * 0.5f) : 1f));
		Transform parent = _c.root.parent;
		Transform transform = (parent ? parent.parent : null);
		bool flag2 = parent != null && IsLimbRootName(parent.name);
		Quaternion quaternion;
		Vector3 vector;
		if (flag2)
		{
			quaternion = (transform ? transform.rotation : Quaternion.identity) * _c.restLimbRootLocalRotation;
			vector = parent.position + quaternion * _c.root.localPosition;
		}
		else
		{
			quaternion = (_c.joints[0].parent ? _c.joints[0].parent.rotation : Quaternion.identity);
			vector = _c.joints[0].position;
		}
		Quaternion[] solveRestPoseWorldRots = _c.solveRestPoseWorldRots;
		Quaternion quaternion2 = quaternion;
		for (int m = 0; m <= num; m++)
		{
			Quaternion quaternion3 = ((!boneLookup.TryGetValue(_c.joints[m], out var value)) ? _c.joints[m].localRotation : value.targetLocal);
			solveRestPoseWorldRots[m] = quaternion2 * quaternion3;
			quaternion2 = solveRestPoseWorldRots[m];
		}
		Vector3[] solveRestPositions = _c.solveRestPositions;
		solveRestPositions[0] = vector;
		for (int n = 0; n < num; n++)
		{
			Vector3 vector2 = solveRestPoseWorldRots[n] * _c.bindFwdLocal[n];
			solveRestPositions[n + 1] = solveRestPositions[n] + vector2 * solveSegmentLengths[n];
		}
		Vector3 vector3 = (flag ? (solveRestPositions[num] + solveRestPoseWorldRots[num] * _c.bindTipOffset) : (solveRestPositions[num] + solveRestPoseWorldRots[num] * _c.bindFwdLocal[num] * solveSegmentLengths[num]));
		float num5 = Vector3.Distance(_target, vector3);
		float num6;
		if (num5 <= _fullyPosedDist)
		{
			num6 = 0f;
		}
		else if (num5 >= _straightenDist)
		{
			num6 = 1f;
		}
		else
		{
			float num7 = _straightenDist - _fullyPosedDist;
			if (num7 > 0.001f)
			{
				float t = (num5 - _fullyPosedDist) / num7;
				num6 = Mathf.SmoothStep(0f, 1f, t);
			}
			else
			{
				num6 = 1f;
			}
		}
		if (flag2)
		{
			Quaternion localRotation;
			if (num6 <= 0.001f)
			{
				localRotation = _c.restLimbRootLocalRotation;
			}
			else
			{
				Vector3 forward = _target - parent.position;
				Vector3 upRef = (mainActorTransform ? mainActorTransform.up : Vector3.up);
				Quaternion quaternion4 = LookRotationNoRollTransportWithHysteresis(forward, upRef, _c.bindUpRoot, ref _c.lastFwdRoot, ref _c.lastUpRoot, ref _c.lastStableAxisRoot, ref _c.inParallelModeRoot, 720f);
				Quaternion quaternion5 = (transform ? (Quaternion.Inverse(transform.rotation) * quaternion4) : quaternion4);
				localRotation = Quaternion.Slerp(_c.restLimbRootLocalRotation, quaternion5, num6);
			}
			if (num2 < 1f)
			{
				parent.localRotation = Quaternion.Slerp(parent.localRotation, localRotation, num2);
			}
			else
			{
				parent.localRotation = localRotation;
			}
			if (num6 <= 0.001f)
			{
				_c.lastFwdRoot = parent.forward;
				_c.lastUpRoot = parent.up;
				_c.lastStableAxisRoot = _c.lastUpRoot;
				_c.inParallelModeRoot = false;
			}
			if (boneLookup.TryGetValue(parent, out var value2))
			{
				Quaternion lastRotation = (transform ? (transform.rotation * parent.localRotation) : parent.localRotation);
				value2.spring.lastRotation = lastRotation;
				value2.spring.springVelocity = Vector3.zero;
			}
		}
		if (num6 <= 0.001f)
		{
			for (int num8 = 0; num8 <= num; num8++)
			{
				Transform transform2 = _c.joints[num8];
				if (!transform2)
				{
					continue;
				}
				if (boneLookup.TryGetValue(transform2, out var value3))
				{
					if (!value3.overrideDefaultSpringValues && !bonesWithTempOverride.Contains(value3))
					{
						value3.spring.speed = speed;
						value3.spring.damping = damping;
					}
					Quaternion target = BoneWorldRotationTarget(value3);
					transform2.rotation = BoneSpringRotation(value3, target);
				}
				LimbRotationHistorySet(_c, num8);
				if (_c.inParallelMode != null && num8 < _c.inParallelMode.Length)
				{
					_c.inParallelMode[num8] = false;
				}
				if (_c.meshes != null && num8 < _c.meshes.Length && (bool)_c.meshes[num8] && num8 < num)
				{
					Transform transform3 = _c.meshes[num8];
					transform3.localScale = (stretchAlongY ? new Vector3(transform3.localScale.x, _c.bindMeshScaleY[num8], transform3.localScale.z) : new Vector3(transform3.localScale.x, transform3.localScale.y, _c.bindMeshScaleZ[num8]));
				}
			}
			Vector3[] solveFinalPositions = _c.solveFinalPositions;
			solveFinalPositions[0] = _c.joints[0].position;
			for (int num9 = 0; num9 < num; num9++)
			{
				Vector3 vector4 = _c.joints[num9].rotation * _c.bindFwdLocal[num9];
				solveFinalPositions[num9 + 1] = solveFinalPositions[num9] + vector4 * _c.lenBind[num9];
			}
			for (int num10 = 1; num10 <= num; num10++)
			{
				_c.joints[num10].position = solveFinalPositions[num10];
			}
			Transform transform4 = _c.joints[num];
			if ((bool)transform4)
			{
				Vector3 forward2 = _target - transform4.position;
				if (forward2.sqrMagnitude > 1.0000001E-06f)
				{
					Vector3 upRef2 = (mainActorTransform ? mainActorTransform.up : Vector3.up);
					Vector3 bindUp = transform4.TransformDirection(_c.bindUpLocal[num]);
					Quaternion quaternion6 = LookRotationNoRollWithHysteresis(forward2, upRef2, _c.solvePreviousUp[num], bindUp, ref _c.lastStableAxis[num], ref _c.inParallelMode[num], out var _usedUp);
					transform4.rotation = quaternion6 * Quaternion.Inverse(_c.bindAxisFix[num]);
					_c.lastUp[num] = _usedUp;
					if (boneLookup.TryGetValue(transform4, out var value4))
					{
						value4.spring.lastRotation = transform4.rotation;
					}
				}
				LimbRotationHistorySet(_c, num);
				if (_c.meshes != null && num < _c.meshes.Length && (bool)_c.meshes[num])
				{
					Transform transform5 = _c.meshes[num];
					float magnitude = (((bool)_c.grabPoint && _c.grabPoint != _c.joints[num] && _c.bindTipOffset.sqrMagnitude > 0.001f) ? transform4.TransformVector(_c.bindTipOffset) : (transform4.forward * ((num > 0) ? (_c.lenBind[num - 1] * 0.5f) : 1f))).magnitude;
					float num11 = Vector3.Distance(transform4.position, _target);
					float value5 = ((magnitude > 0.001f) ? (num11 / magnitude) : 1f);
					value5 = Mathf.Clamp(value5, 0.1f, maxStretch);
					transform5.localScale = (stretchAlongY ? new Vector3(transform5.localScale.x, _c.bindMeshScaleY[num] * value5, transform5.localScale.z) : new Vector3(transform5.localScale.x, transform5.localScale.y, _c.bindMeshScaleZ[num] * value5));
				}
			}
			if (flag)
			{
				Transform transform6 = _c.joints[num];
				Vector3 vector5 = transform6.position + transform6.rotation * _c.bindTipOffset;
				_c.grabPoint.position = (_instantEndpoint ? _target : vector5);
			}
			if (num2 < 1f)
			{
				LimbStretchEngageApply(_c, num2);
			}
			return;
		}
		Quaternion[] solvePoseRotations = _c.solvePoseRotations;
		for (int num12 = 0; num12 <= num; num12++)
		{
			if (boneLookup.TryGetValue(_c.joints[num12], out var value6))
			{
				Quaternion target2 = BoneWorldRotationTarget(value6);
				if (!value6.overrideDefaultSpringValues && !bonesWithTempOverride.Contains(value6))
				{
					value6.spring.speed = speed;
					value6.spring.damping = damping;
				}
				solvePoseRotations[num12] = BoneSpringRotation(value6, target2);
			}
			else
			{
				solvePoseRotations[num12] = _c.joints[num12].rotation;
			}
		}
		Vector3 position = _c.joints[0].position;
		Vector3 vector6 = _target - position;
		float magnitude2 = vector6.magnitude;
		Vector3 vector7 = ((magnitude2 > 0.001f) ? vector6.normalized : Vector3.forward);
		Quaternion[] solveBlendedRotations = _c.solveBlendedRotations;
		Vector3[] solveStraightenedPositions = _c.solveStraightenedPositions;
		solveStraightenedPositions[0] = position;
		for (int num13 = 0; num13 <= num; num13++)
		{
			Vector3 vector8 = _target - solveStraightenedPositions[num13];
			Vector3 forward3 = ((vector8.sqrMagnitude > 0.001f) ? vector8.normalized : vector7);
			Vector3 vector9 = solvePoseRotations[num13] * _c.bindUpLocal[num13];
			Vector3 vector10 = (mainActorTransform ? mainActorTransform.up : Vector3.up);
			Vector3 upRef3 = Vector3.Lerp(vector9, vector10, num6);
			Vector3 bindUp2 = (_c.joints[num13] ? _c.joints[num13].TransformDirection(_c.bindUpLocal[num13]) : Vector3.up);
			Quaternion quaternion7 = LookRotationNoRollWithHysteresis(forward3, upRef3, _c.solvePreviousUp[num13], bindUp2, ref _c.lastStableAxis[num13], ref _c.inParallelMode[num13], out var _usedUp2) * Quaternion.Inverse(_c.bindAxisFix[num13]);
			solveBlendedRotations[num13] = Quaternion.Slerp(solvePoseRotations[num13], quaternion7, num6);
			_c.lastUp[num13] = _usedUp2;
			if (num13 < num)
			{
				Vector3 vector11 = solveBlendedRotations[num13] * _c.bindFwdLocal[num13];
				solveStraightenedPositions[num13 + 1] = solveStraightenedPositions[num13] + vector11 * solveSegmentLengths[num13];
			}
		}
		Vector3 vector12 = solveStraightenedPositions[num];
		if (flag)
		{
			vector12 += solveBlendedRotations[num] * (_c.bindTipOffset * rigScale);
		}
		else
		{
			vector12 += solveBlendedRotations[num] * _c.bindFwdLocal[num] * solveSegmentLengths[num] * rigScale;
		}
		float num14 = Vector3.Distance(position, vector12);
		float num15 = ((num14 > 0.001f) ? (magnitude2 / num14) : 1f);
		float value7 = Mathf.Lerp(1f, num15, num6);
		value7 = Mathf.Clamp(value7, 0.1f, maxStretch);
		Vector3[] solveFinalPositions2 = _c.solveFinalPositions;
		solveFinalPositions2[0] = position;
		for (int num16 = 0; num16 < num; num16++)
		{
			Vector3 vector13 = solveBlendedRotations[num16] * _c.bindFwdLocal[num16];
			float num17 = solveSegmentLengths[num16] * value7;
			solveFinalPositions2[num16 + 1] = solveFinalPositions2[num16] + vector13 * num17;
		}
		if (bodyAvoidRadius > 0f && num >= 2)
		{
			Vector3 position2 = (bodyAvoidCenter ? bodyAvoidCenter : (mainActorTransform ? mainActorTransform : base.transform)).position;
			float num18 = bodyAvoidRadius * num6;
			bool flag3 = false;
			Vector3 vector14 = solveFinalPositions2[0] - position2;
			vector14.y = 0f;
			Vector3 rhs = ((vector14.sqrMagnitude > 0.001f) ? vector14.normalized : Vector3.right);
			for (int num19 = 1; num19 < num; num19++)
			{
				Vector3 vector15 = solveFinalPositions2[num19];
				Vector3 lhs = vector15 - position2;
				lhs.y = 0f;
				if (Vector3.Dot(lhs, rhs) < num18)
				{
					solveFinalPositions2[num19] = new Vector3(position2.x + rhs.x * num18, vector15.y, position2.z + rhs.z * num18);
					flag3 = true;
				}
			}
			if (flag3)
			{
				for (int num20 = 0; num20 < num; num20++)
				{
					Vector3 vector16 = solveFinalPositions2[num20 + 1] - solveFinalPositions2[num20];
					if (!(vector16.sqrMagnitude < 0.001f))
					{
						Vector3 normalized = vector16.normalized;
						Vector3 upRef4 = (mainActorTransform ? mainActorTransform.up : Vector3.up);
						Vector3 bindUp3 = _c.joints[num20].TransformDirection(_c.bindUpLocal[num20]);
						Quaternion quaternion8 = LookRotationNoRollWithHysteresis(normalized, upRef4, _c.solvePreviousUp[num20], bindUp3, ref _c.lastStableAxis[num20], ref _c.inParallelMode[num20], out var _usedUp3);
						solveBlendedRotations[num20] = Quaternion.Slerp(solvePoseRotations[num20], quaternion8 * Quaternion.Inverse(_c.bindAxisFix[num20]), num6);
						_c.lastUp[num20] = _usedUp3;
					}
				}
			}
		}
		for (int num21 = 0; num21 < num; num21++)
		{
			Transform transform7 = _c.joints[num21];
			if ((bool)transform7)
			{
				transform7.rotation = solveBlendedRotations[num21];
				transform7.position = solveFinalPositions2[num21];
				LimbRotationHistorySet(_c, num21);
				if (boneLookup.TryGetValue(transform7, out var value8))
				{
					value8.spring.lastRotation = solveBlendedRotations[num21];
				}
				if (_c.meshes != null && num21 < _c.meshes.Length && (bool)_c.meshes[num21])
				{
					Transform transform8 = _c.meshes[num21];
					float magnitude3 = (solveFinalPositions2[num21 + 1] - solveFinalPositions2[num21]).magnitude;
					float num22 = _c.lenBind[num21];
					float value9 = ((num22 > 0.001f) ? (magnitude3 / num22) : 1f);
					value9 = Mathf.Clamp(value9, 0.1f, maxStretch);
					transform8.localScale = (stretchAlongY ? new Vector3(transform8.localScale.x, _c.bindMeshScaleY[num21] * value9, transform8.localScale.z) : new Vector3(transform8.localScale.x, transform8.localScale.y, _c.bindMeshScaleZ[num21] * value9));
				}
			}
		}
		Transform transform9 = _c.joints[num];
		if ((bool)transform9)
		{
			transform9.position = solveFinalPositions2[num];
			Vector3 forward4 = _target - transform9.position;
			if (forward4.sqrMagnitude > 1.0000001E-06f)
			{
				Vector3 upRef5 = (mainActorTransform ? mainActorTransform.up : Vector3.up);
				Vector3 bindUp4 = transform9.TransformDirection(_c.bindUpLocal[num]);
				Quaternion quaternion9 = LookRotationNoRollWithHysteresis(forward4, upRef5, _c.solvePreviousUp[num], bindUp4, ref _c.lastStableAxis[num], ref _c.inParallelMode[num], out var _usedUp4);
				transform9.rotation = quaternion9 * Quaternion.Inverse(_c.bindAxisFix[num]);
				_c.lastUp[num] = _usedUp4;
				if (boneLookup.TryGetValue(transform9, out var value10))
				{
					value10.spring.lastRotation = transform9.rotation;
				}
			}
			LimbRotationHistorySet(_c, num);
			if (_c.meshes != null && num < _c.meshes.Length && (bool)_c.meshes[num])
			{
				Transform transform10 = _c.meshes[num];
				float magnitude4 = (((bool)_c.grabPoint && _c.grabPoint != _c.joints[num] && _c.bindTipOffset.sqrMagnitude > 0.001f) ? transform9.TransformVector(_c.bindTipOffset) : (transform9.forward * ((num > 0) ? (_c.lenBind[num - 1] * 0.5f) : 1f))).magnitude;
				float num23 = Vector3.Distance(transform9.position, _target);
				float value11 = ((magnitude4 > 0.001f) ? (num23 / magnitude4) : 1f);
				value11 = Mathf.Clamp(value11, 0.1f, maxStretch);
				transform10.localScale = (stretchAlongY ? new Vector3(transform10.localScale.x, _c.bindMeshScaleY[num] * value11, transform10.localScale.z) : new Vector3(transform10.localScale.x, transform10.localScale.y, _c.bindMeshScaleZ[num] * value11));
			}
		}
		if (flag)
		{
			Vector3 vector17 = (transform9 ? (transform9.position + transform9.rotation * _c.bindTipOffset) : _target);
			float t2 = (_instantEndpoint ? 1f : num6);
			_c.grabPoint.position = Vector3.Lerp(vector17, _target, t2);
		}
		else if (_instantEndpoint && (bool)_c.grabPoint)
		{
			_c.grabPoint.position = _target;
		}
		if (num2 < 1f)
		{
			LimbStretchEngageApply(_c, num2);
		}
	}

	private void LimbRotationHistorySet(LimbChain _chain, int _index)
	{
		if (_chain?.joints == null || _index < 0 || _index >= _chain.joints.Length)
		{
			return;
		}
		Transform transform = _chain.joints[_index];
		if ((bool)transform)
		{
			Vector3 direction = ((_chain.bindUpLocal != null && _index < _chain.bindUpLocal.Length) ? _chain.bindUpLocal[_index] : Vector3.up);
			Vector3 vector = transform.TransformDirection(direction);
			if (_chain.lastUp != null && _index < _chain.lastUp.Length)
			{
				_chain.lastUp[_index] = vector;
			}
			if (_chain.lastStableAxis != null && _index < _chain.lastStableAxis.Length)
			{
				_chain.lastStableAxis[_index] = vector;
			}
		}
	}

	private void LimbStretchEngageCapture(LimbChain _chain)
	{
		for (int i = 0; i < _chain.joints.Length; i++)
		{
			Transform transform = _chain.joints[i];
			_chain.solveStartPositions[i] = transform.position;
			_chain.solveStartRotations[i] = transform.rotation;
			if (_chain.meshes != null && i < _chain.meshes.Length && (bool)_chain.meshes[i])
			{
				_chain.solveStartMeshScales[i] = _chain.meshes[i].localScale;
			}
		}
		if ((bool)_chain.grabPoint)
		{
			_chain.solveStartTipPosition = _chain.grabPoint.position;
		}
	}

	private void LimbStretchEngageApply(LimbChain _chain, float _weight)
	{
		int num = _chain.joints.Length - 1;
		Transform transform = _chain.joints[num];
		float num2 = (_chain.grabPoint ? Mathf.Lerp(Vector3.Distance(_chain.solveStartPositions[num], _chain.solveStartTipPosition), Vector3.Distance(transform.position, _chain.grabPoint.position), _weight) : 0f);
		for (int i = 0; i < _chain.joints.Length; i++)
		{
			Transform transform2 = _chain.joints[i];
			_chain.solveFinalPositions[i] = transform2.position;
			_chain.solveBlendedRotations[i] = Quaternion.Slerp(_chain.solveStartRotations[i], transform2.rotation, _weight);
			if (i > 0)
			{
				float num3 = Vector3.Distance(_chain.solveStartPositions[i - 1], _chain.solveStartPositions[i]);
				float num4 = Vector3.Distance(_chain.solveFinalPositions[i - 1], transform2.position);
				_chain.solveSegmentLengths[i - 1] = Mathf.Lerp(num3, num4, _weight);
			}
		}
		for (int j = 0; j < _chain.joints.Length; j++)
		{
			Transform transform3 = _chain.joints[j];
			transform3.rotation = _chain.solveBlendedRotations[j];
			LimbRotationHistorySet(_chain, j);
			if (boneLookup.TryGetValue(transform3, out var value))
			{
				value.spring.lastRotation = transform3.rotation;
			}
			if (_chain.meshes != null && j < _chain.meshes.Length && (bool)_chain.meshes[j])
			{
				Transform transform4 = _chain.meshes[j];
				transform4.localScale = Vector3.Lerp(_chain.solveStartMeshScales[j], transform4.localScale, _weight);
			}
		}
		_chain.solveFinalPositions[0] = Vector3.Lerp(_chain.solveStartPositions[0], _chain.solveFinalPositions[0], _weight);
		for (int k = 1; k < _chain.joints.Length; k++)
		{
			_chain.solveFinalPositions[k] = _chain.solveFinalPositions[k - 1] + _chain.solveBlendedRotations[k - 1] * _chain.bindFwdLocal[k - 1] * _chain.solveSegmentLengths[k - 1];
		}
		for (int l = 0; l < _chain.joints.Length; l++)
		{
			_chain.joints[l].position = _chain.solveFinalPositions[l];
		}
		if (!_chain.grabPoint || _chain.grabPoint == transform)
		{
			return;
		}
		Vector3 position = transform.position + transform.rotation * _chain.bindFwdLocal[num] * num2;
		if (_chain.meshes != null && num < _chain.meshes.Length && (bool)_chain.meshes[num])
		{
			float magnitude = transform.TransformVector(_chain.bindTipOffset).magnitude;
			float num5 = ((magnitude > 0.001f) ? Mathf.Clamp(num2 / magnitude, 0.1f, maxStretch) : 1f);
			Transform obj = _chain.meshes[num];
			Vector3 localScale = obj.localScale;
			if (stretchAlongY)
			{
				localScale.y = _chain.bindMeshScaleY[num] * num5;
			}
			else
			{
				localScale.z = _chain.bindMeshScaleZ[num] * num5;
			}
			obj.localScale = localScale;
		}
		_chain.grabPoint.position = position;
	}

	private void CollectMainChain(Transform _root, List<Transform> _results)
	{
		_results.Clear();
		if (!(_root == null) && _root.name.Contains("Main"))
		{
			DfsAllMainBones(_root, _results);
		}
	}

	private void DfsAllMainBones(Transform _t, List<Transform> _results)
	{
		if (_t == null || !_t.name.Contains("Main"))
		{
			return;
		}
		_results.Add(_t);
		List<Transform> list = new List<Transform>();
		for (int i = 0; i < _t.childCount; i++)
		{
			Transform child = _t.GetChild(i);
			if (child.name.Contains("Main"))
			{
				list.Add(child);
			}
		}
		foreach (Transform item in list)
		{
			DfsAllMainBones(item, _results);
		}
	}

	private Transform FindGrabPointRecursive(Transform _parent)
	{
		if (!_parent)
		{
			return null;
		}
		for (int i = 0; i < _parent.childCount; i++)
		{
			Transform child = _parent.GetChild(i);
			if (child.name.Contains("Tip") || child.name.Contains("End") || child.name.Contains("Grab") || child.name.Contains("Target"))
			{
				return child;
			}
		}
		for (int j = 0; j < _parent.childCount; j++)
		{
			Transform child2 = _parent.GetChild(j);
			Transform transform = FindGrabPointRecursive(child2);
			if (transform != null)
			{
				return transform;
			}
		}
		return null;
	}

	public void BuildLimbChains()
	{
		limbChains.Clear();
		limbBonesScratch.Clear();
		foreach (Limb limb in limbs)
		{
			if (limb == null || limb.rootTransform == null)
			{
				continue;
			}
			Transform parent = limb.rootTransform.parent;
			if (parent != null && (!limb.rootTransform.parent || !IsLimbRootName(limb.rootTransform.parent.name)))
			{
				string n = "Limb Root - " + limb.name;
				Transform transform = parent.Find(n);
				Transform transform2;
				if ((bool)transform)
				{
					transform2 = transform;
				}
				else
				{
					transform2 = new GameObject(n).transform;
					transform2.SetParent(parent, worldPositionStays: false);
					transform2.localPosition = limb.rootTransform.localPosition;
					transform2.localRotation = Quaternion.identity;
					transform2.localScale = Vector3.one;
				}
				limb.rootTransform.SetParent(transform2, worldPositionStays: true);
			}
			limb.bones = new List<BoneSpring>();
			List<Transform> list = new List<Transform>();
			CollectMainChain(limb.rootTransform, list);
			foreach (Transform _boneTransform in list)
			{
				BoneSpring boneSpring = bones.Find((BoneSpring _b) => _b?.transform == _boneTransform);
				if (boneSpring != null)
				{
					limb.bones.Add(boneSpring);
					continue;
				}
				BoneSpring boneSpring2 = new BoneSpring();
				boneSpring2.name = _boneTransform.name;
				boneSpring2.transform = _boneTransform;
				boneSpring2.spring = new SpringQuaternion();
				boneSpring2.originalLocal = _boneTransform.localRotation;
				boneSpring2.targetLocal = boneSpring2.originalLocal;
				boneSpring2.spring.lastRotation = _boneTransform.rotation;
				boneSpring2.spring.setup = true;
				limb.bones.Add(boneSpring2);
				bones.Add(boneSpring2);
				boneLookup[_boneTransform] = boneSpring2;
			}
			foreach (BoneSpring bone in limb.bones)
			{
				if (bone?.transform == null)
				{
					continue;
				}
				Transform mesh = null;
				for (int num = 0; num < bone.transform.childCount; num++)
				{
					Transform child = bone.transform.GetChild(num);
					if (child.name == "Mesh" || child.name.Contains("Mesh"))
					{
						mesh = child;
						break;
					}
				}
				bone.mesh = mesh;
			}
			if (limb.bones.Count < 2)
			{
				continue;
			}
			LimbChain limbChain = new LimbChain();
			limbChain.root = limb.bones[0].transform;
			List<Transform> list2 = new List<Transform>();
			List<Transform> list3 = new List<Transform>();
			foreach (BoneSpring bone2 in limb.bones)
			{
				if ((bool)bone2?.transform)
				{
					list2.Add(bone2.transform);
					list3.Add(bone2?.mesh);
				}
			}
			limbChain.joints = list2.ToArray();
			limbChain.meshes = list3.ToArray();
			Transform transform3 = limbChain.joints[limbChain.joints.Length - 1];
			Transform grabPoint = transform3;
			if ((bool)transform3)
			{
				Transform transform4 = FindGrabPointRecursive(transform3);
				if (transform4 == null && transform3.childCount > 0 && limbChain.joints.Length >= 2)
				{
					Vector3 normalized = (transform3.position - limbChain.joints[limbChain.joints.Length - 2].position).normalized;
					float num2 = 0f;
					Transform[] componentsInChildren = transform3.GetComponentsInChildren<Transform>();
					foreach (Transform transform5 in componentsInChildren)
					{
						if (!(transform5 == transform3))
						{
							float num4 = Vector3.Dot(transform5.position - transform3.position, normalized);
							if (num4 > num2)
							{
								num2 = num4;
								transform4 = transform5;
							}
						}
					}
				}
				if (transform4 != null)
				{
					grabPoint = transform4;
				}
			}
			limbChain.grabPoint = grabPoint;
			CaptureBind(limbChain);
			limbChain.worldPhysicsPositionReady = false;
			limbChains[limb] = limbChain;
			if (limbChain.isInitialized)
			{
				Transform[] joints = limbChain.joints;
				foreach (Transform item in joints)
				{
					limbBonesScratch.Add(item);
				}
			}
		}
		sortedBonesDirty = true;
		limbSolveOrderDirty = true;
		WorldPhysicsBonesBuild();
	}

	public void SolveLimbTo(Limb _limb, Vector3 _target, bool _instantEndpoint = false)
	{
		if (_limb != null && limbChains.TryGetValue(_limb, out var value))
		{
			SolveTo(value, _target, _limb.straightenDistance, _limb.fullyPosedDistance, _instantEndpoint);
		}
	}

	public void StretchLimbToPoint(string _limbName, Vector3 _target, bool _instantEndpoint = false)
	{
		if (!WorldPhysicsPositionFinite(_target))
		{
			return;
		}
		Limb limbByName = GetLimbByName(_limbName);
		if (limbByName == null)
		{
			if (limbWarningsLogged.Add(_limbName))
			{
				Debug.LogWarning("no limb called '" + _limbName + "' on " + base.gameObject.name + ". limbs i got: " + string.Join(", ", limbs.ConvertAll((Limb _l) => _l?.name ?? "null")));
			}
		}
		else if (!limbChains.ContainsKey(limbByName))
		{
			if (limbWarningsLogged.Add(_limbName + "/chain"))
			{
				Debug.LogWarning("limb '" + _limbName + "' on " + base.gameObject.name + " has no chain built yet. call BuildLimbChains first.");
			}
		}
		else
		{
			limbStretchTargets[limbByName] = new LimbStretchTarget(_target, _instantEndpoint);
			CullingStretchTargetTick(limbByName, _target);
		}
	}

	public bool TryGetLimbPoseTipPosition(string _limbName, out Vector3 _position)
	{
		_position = Vector3.zero;
		Limb limbByName = GetLimbByName(_limbName);
		if (limbByName == null)
		{
			return false;
		}
		if (!limbChains.TryGetValue(limbByName, out var value))
		{
			return false;
		}
		if (value == null || !value.isInitialized || value.joints == null || value.joints.Length == 0)
		{
			return false;
		}
		int num = value.joints.Length - 1;
		bool flag = (bool)value.grabPoint && value.grabPoint != value.joints[num] && value.bindTipOffset.sqrMagnitude > 0.001f;
		Transform parent = value.root.parent;
		Transform transform = (parent ? parent.parent : null);
		Quaternion quaternion;
		Vector3 vector;
		if (parent != null && IsLimbRootName(parent.name))
		{
			quaternion = (transform ? transform.rotation : Quaternion.identity) * value.restLimbRootLocalRotation;
			vector = parent.position + quaternion * value.root.localPosition;
		}
		else
		{
			quaternion = (value.joints[0].parent ? value.joints[0].parent.rotation : Quaternion.identity);
			vector = value.joints[0].position;
		}
		value.EnsureSolveScratch();
		float[] solveSegmentLengths = value.solveSegmentLengths;
		for (int i = 0; i < num; i++)
		{
			solveSegmentLengths[i] = value.lenBind[i];
		}
		solveSegmentLengths[num] = (flag ? value.bindTipOffset.magnitude : ((num > 0) ? (value.lenBind[num - 1] * 0.5f) : 1f));
		Quaternion quaternion2 = quaternion;
		Vector3 vector2 = vector;
		Quaternion quaternion3 = Quaternion.identity;
		for (int j = 0; j <= num; j++)
		{
			Quaternion quaternion4 = ((!boneLookup.TryGetValue(value.joints[j], out var value2)) ? value.joints[j].localRotation : value2.targetLocal);
			quaternion3 = quaternion2 * quaternion4;
			quaternion2 = quaternion3;
			if (j < num)
			{
				Vector3 vector3 = quaternion3 * value.bindFwdLocal[j];
				vector2 += vector3 * solveSegmentLengths[j];
			}
		}
		_position = (flag ? (vector2 + quaternion3 * value.bindTipOffset) : (vector2 + quaternion3 * value.bindFwdLocal[num] * solveSegmentLengths[num]));
		return true;
	}

	public void ClearLimbStretch(string _limbName)
	{
		Limb limbByName = GetLimbByName(_limbName);
		if (limbByName != null)
		{
			limbStretchTargets.Remove(limbByName);
		}
	}

	public void ClearAllLimbStretches()
	{
		limbStretchTargets.Clear();
	}

	public bool AddForceOnBone(Transform _bone, Vector3 _worldForce)
	{
		if (!_bone || !WorldPhysicsPositionFinite(_worldForce) || !boneLookup.TryGetValue(_bone, out var value) || value?.spring == null)
		{
			return false;
		}
		foreach (KeyValuePair<Limb, LimbChain> limbChain in limbChains)
		{
			Limb key = limbChain.Key;
			LimbChain value2 = limbChain.Value;
			if (!key.UsesWorldPhysicsPositionMemory || value2?.joints == null || WorldPhysicsPositionOwned(value2))
			{
				continue;
			}
			for (int i = 0; i < value2.joints.Length; i++)
			{
				if (!(value2.joints[i] != _bone))
				{
					if (!value2.worldPhysicsPositionReady || !WorldPhysicsPositionStateFinite(value2))
					{
						WorldPhysicsPositionSeed(value2);
					}
					Vector3 rhs = value2.worldPhysicsPositions[i + 1] - value2.worldPhysicsPositions[i];
					Vector3 vector = Vector3.Cross(Vector3.ClampMagnitude(_worldForce, 600f) * 0.02f, rhs);
					value2.worldPhysicsVelocities[i + 1] = Vector3.ClampMagnitude(value2.worldPhysicsVelocities[i + 1] + vector, 6f);
					return true;
				}
			}
		}
		value.spring.springVelocity = Vector3.ClampMagnitude(value.spring.springVelocity + _worldForce, 600f);
		return true;
	}

	public bool AddWorldVelocityToLimb(Transform _bone, Vector3 _worldVelocity)
	{
		if (!_bone || !WorldPhysicsPositionFinite(_worldVelocity))
		{
			return false;
		}
		Limb limbContainingBone = GetLimbContainingBone(_bone);
		if (limbContainingBone == null || !limbContainingBone.UsesWorldPhysicsPositionMemory || !limbChains.TryGetValue(limbContainingBone, out var value) || value?.joints == null || value.joints.Length < 2 || WorldPhysicsPositionOwned(value))
		{
			return false;
		}
		if (!value.worldPhysicsPositionReady || !WorldPhysicsPositionStateFinite(value))
		{
			WorldPhysicsPositionSeed(value);
		}
		int num = value.worldPhysicsVelocities.Length - 1;
		Vector3 vector = Vector3.ClampMagnitude(_worldVelocity, 24f);
		for (int i = 1; i <= num; i++)
		{
			float num2 = Mathf.Lerp(0.45f, 1f, (float)i / (float)num);
			value.worldPhysicsVelocities[i] = Vector3.ClampMagnitude(value.worldPhysicsVelocities[i] + vector * num2, 24f);
		}
		return true;
	}

	public bool SetForceOnBone(Transform _bone, Vector3 _worldForce)
	{
		if (!_bone || !boneLookup.TryGetValue(_bone, out var value) || value?.spring == null)
		{
			return false;
		}
		value.spring.springVelocity = _worldForce;
		return true;
	}

	public void SetRandomForceOnAllBones(float _minForce, float _maxForce)
	{
		foreach (BoneSpring bone in bones)
		{
			if (bone?.spring != null)
			{
				Vector3 onUnitSphere = UnityEngine.Random.onUnitSphere;
				float num = UnityEngine.Random.Range(_minForce, _maxForce);
				bone.spring.springVelocity = onUnitSphere * num;
			}
		}
	}

	public void SetTempSpeedAndDampingOnAllBones(float _speed, float _damping, float _duration = 0.1f)
	{
		if (!float.IsFinite(_speed) || !float.IsFinite(_damping) || !float.IsFinite(_duration) || _duration <= 0f)
		{
			return;
		}
		_speed = Mathf.Max(0.01f, _speed);
		_damping = Mathf.Max(0f, _damping);
		foreach (BoneSpring bone in bones)
		{
			if (bone?.spring != null)
			{
				if (!tempSpringOriginalStates.ContainsKey(bone))
				{
					tempSpringOriginalStates[bone] = (bone.spring.speed, bone.spring.damping);
				}
				bonesWithTempOverride.Add(bone);
				bone.spring.speed = _speed;
				bone.spring.damping = _damping;
			}
		}
		tempSpringOverrideTimer = _duration;
	}

	private void TempSpringOverrideReset()
	{
		foreach (KeyValuePair<BoneSpring, (float, float)> tempSpringOriginalState in tempSpringOriginalStates)
		{
			BoneSpring key = tempSpringOriginalState.Key;
			if (key?.spring != null)
			{
				key.spring.speed = tempSpringOriginalState.Value.Item1;
				key.spring.damping = tempSpringOriginalState.Value.Item2;
			}
		}
		tempSpringOverrideTimer = 0f;
		tempSpringOriginalStates.Clear();
		bonesWithTempOverride.Clear();
	}

	private void RestoreLimbIdlePose(Limb _limb)
	{
		if (_limb == null || !limbChains.TryGetValue(_limb, out var value) || value == null || !value.isInitialized || value.joints == null)
		{
			return;
		}
		int num = value.joints.Length - 1;
		if (num < 1)
		{
			return;
		}
		value.stretchEngageWeight = 0f;
		float num2 = (currentPose ? currentPose.springSpeedMultiplier : 1f) * poseMotionSpeedApplied;
		float num3 = (currentPose ? currentPose.springDampingMultiplier : 1f);
		float num4 = Mathf.Max(1f, defaultSpringSpeed * num2);
		float poseDamping = Mathf.Max(0f, defaultSpringDamping * num3);
		Transform parent = value.root.parent;
		if (parent != null && IsLimbRootName(parent.name))
		{
			float num5 = (_limb.UsesWorldPhysics ? Mathf.Max(0.01f, _limb.worldPhysicsSpringSpeed) : num4);
			parent.localRotation = Quaternion.Slerp(parent.localRotation, value.restLimbRootLocalRotation, 1f - Mathf.Exp((0f - num5) * Time.deltaTime));
		}
		bool flag = _limb.UsesWorldPhysicsPositionMemory && WorldPhysicsPositionOwned(value);
		if (_limb.UsesWorldPhysicsPositionMemory && !flag)
		{
			RestoreWorldPhysicsPositionPose(_limb, value, num4, poseDamping);
			return;
		}
		for (int i = 0; i < num; i++)
		{
			Transform transform = value.joints[i];
			if ((bool)transform && boneLookup.TryGetValue(transform, out var value2))
			{
				SetLimbSpringValues(_limb, value2, num4, poseDamping, i, value.joints.Length);
				Quaternion target = LimbWorldRotationTarget(_limb, value, i, value2);
				transform.rotation = BoneSpringRotation(value2, target);
				LimbRotationHistorySet(value, i);
			}
		}
		if (boneLookup.TryGetValue(value.joints[num], out var value3))
		{
			SetLimbSpringValues(_limb, value3, num4, poseDamping, num, value.joints.Length);
			Quaternion target2 = LimbWorldRotationTarget(_limb, value, num, value3);
			value.joints[num].rotation = BoneSpringRotation(value3, target2);
			LimbRotationHistorySet(value, num);
		}
		value.EnsureSolveScratch();
		Vector3[] solveFinalPositions = value.solveFinalPositions;
		for (int j = 0; j <= num; j++)
		{
			solveFinalPositions[j] = value.joints[j].position;
		}
		for (int k = 0; k < num; k++)
		{
			float num6 = value.lenBind[k];
			Vector3 vector = value.joints[k].rotation * value.bindFwdLocal[k];
			solveFinalPositions[k + 1] = solveFinalPositions[k] + vector * num6;
		}
		for (int l = 0; l <= num; l++)
		{
			value.joints[l].position = solveFinalPositions[l];
		}
		RestoreLimbMeshScale(value);
		if ((bool)value.grabPoint && value.grabPoint != value.joints[num])
		{
			value.grabPoint.position = value.joints[num].position + value.joints[num].rotation * value.bindTipOffset;
		}
		if (_limb.UsesWorldPhysicsPositionMemory)
		{
			WorldPhysicsPositionSeed(value);
		}
		else
		{
			value.worldPhysicsPositionReady = false;
		}
	}

	private void RestoreLimbBindGeometry()
	{
		foreach (Limb item in GetLimbSolveOrder())
		{
			if (!limbChains.TryGetValue(item, out var value) || value == null || !value.isInitialized || !value.root || value.joints == null)
			{
				continue;
			}
			Transform parent = value.root.parent;
			if ((bool)parent && IsLimbRootName(parent.name))
			{
				parent.localRotation = value.restLimbRootLocalRotation;
			}
			for (int i = 1; i < value.joints.Length; i++)
			{
				Transform transform = value.joints[i];
				Transform transform2 = value.joints[i - 1];
				if ((bool)transform && (bool)transform2 && value.lenBind != null && i <= value.lenBind.Length && value.bindFwdLocal != null && i <= value.bindFwdLocal.Length)
				{
					transform.position = transform2.position + transform2.rotation * value.bindFwdLocal[i - 1] * value.lenBind[i - 1];
				}
			}
			RestoreLimbMeshScale(value);
			if (value.joints.Length != 0)
			{
				Transform transform3 = value.joints[value.joints.Length - 1];
				if ((bool)transform3 && (bool)value.grabPoint && value.grabPoint != transform3)
				{
					value.grabPoint.position = transform3.TransformPoint(value.bindTipOffset);
				}
			}
		}
	}

	private void RestoreLimbMeshScale(LimbChain _chain)
	{
		if (_chain?.joints == null)
		{
			return;
		}
		for (int i = 0; i < _chain.joints.Length; i++)
		{
			if (_chain.meshes == null || i >= _chain.meshes.Length || !_chain.meshes[i])
			{
				continue;
			}
			Transform transform = _chain.meshes[i];
			Vector3 localScale = transform.localScale;
			if (stretchAlongY)
			{
				if (_chain.bindMeshScaleY == null || i >= _chain.bindMeshScaleY.Length || localScale.y == _chain.bindMeshScaleY[i])
				{
					continue;
				}
				localScale.y = _chain.bindMeshScaleY[i];
			}
			else
			{
				if (_chain.bindMeshScaleZ == null || i >= _chain.bindMeshScaleZ.Length || localScale.z == _chain.bindMeshScaleZ[i])
				{
					continue;
				}
				localScale.z = _chain.bindMeshScaleZ[i];
			}
			transform.localScale = localScale;
		}
	}

	private void SetLimbSpringValues(Limb _limb, BoneSpring _bone, float _poseSpeed, float _poseDamping, int _boneIndex = -1, int _boneCount = 0)
	{
		if (!bonesWithTempOverride.Contains(_bone))
		{
			if (_limb.UsesWorldPhysicsPositionMemory && _limb.worldPhysicsOwnSpringSettings)
			{
				float num = ((_boneCount >= 2 && _boneIndex >= _boneCount - 2) ? Mathf.Max(1f, _limb.worldPhysicsEndTightness) : 1f);
				_bone.spring.speed = Mathf.Max(0.01f, _limb.worldPhysicsSpringSpeed * num);
				_bone.spring.damping = Mathf.Max(0f, _limb.worldPhysicsDrag * num);
			}
			else if (!_bone.overrideDefaultSpringValues)
			{
				_bone.spring.speed = (_limb.UsesWorldPhysics ? Mathf.Max(0.01f, _limb.worldPhysicsSpringSpeed) : _poseSpeed);
				_bone.spring.damping = (_limb.UsesWorldPhysics ? Mathf.Max(0f, _limb.worldPhysicsDrag) : _poseDamping);
			}
		}
	}

	private bool WorldPhysicsPositionOwned(LimbChain _chain)
	{
		if (_chain?.joints == null)
		{
			return false;
		}
		if (boneLocalRotationOverrideTimer > 0f && (bool)boneLocalRotationOverrideTransform)
		{
			for (int i = 0; i < _chain.joints.Length; i++)
			{
				if (_chain.joints[i] == boneLocalRotationOverrideTransform)
				{
					return true;
				}
			}
		}
		for (int j = 0; j < _chain.joints.Length; j++)
		{
			if ((bool)_chain.joints[j] && boneLookup.TryGetValue(_chain.joints[j], out var value) && value.rotationTargetTimer > 0f)
			{
				return true;
			}
		}
		return false;
	}

	private Quaternion WorldPhysicsPositionRootRotation(LimbChain _chain)
	{
		if ((bool)_chain?.root)
		{
			Transform parent = _chain.root.parent;
			if ((bool)parent)
			{
				return parent.rotation;
			}
		}
		if ((bool)mainActorTransform)
		{
			return mainActorTransform.rotation;
		}
		return base.transform.rotation;
	}

	private float WorldPhysicsPositionSegmentLength(LimbChain _chain, int _segmentIndex)
	{
		int num = _chain.joints.Length;
		if (_segmentIndex < num - 1 && _chain.lenBind != null && _segmentIndex < _chain.lenBind.Length)
		{
			return Mathf.Max(0.001f, _chain.lenBind[_segmentIndex]);
		}
		float magnitude = _chain.bindTipOffset.magnitude;
		if (magnitude > 0.001f)
		{
			return magnitude;
		}
		if (_chain.lenBind != null && _chain.lenBind.Length != 0)
		{
			return Mathf.Max(0.001f, _chain.lenBind[_chain.lenBind.Length - 1]);
		}
		return 0.1f;
	}

	private Vector3 WorldPhysicsPositionSegmentLocal(LimbChain _chain, int _segmentIndex)
	{
		if (_segmentIndex == _chain.joints.Length - 1 && _chain.bindTipOffset.sqrMagnitude > 1.0000001E-06f)
		{
			return _chain.bindTipOffset;
		}
		return ((_chain.bindFwdLocal != null && _segmentIndex < _chain.bindFwdLocal.Length) ? _chain.bindFwdLocal[_segmentIndex] : Vector3.forward).normalized * WorldPhysicsPositionSegmentLength(_chain, _segmentIndex);
	}

	private void WorldPhysicsPositionSeed(LimbChain _chain)
	{
		if (_chain?.joints != null && _chain.joints.Length >= 2)
		{
			_chain.EnsureWorldPhysicsScratch();
			int num = _chain.joints.Length;
			for (int i = 0; i < num; i++)
			{
				Vector3 vector = (_chain.joints[i] ? _chain.joints[i].position : _chain.root.position);
				_chain.worldPhysicsPositions[i] = vector;
				_chain.worldPhysicsVelocities[i] = Vector3.zero;
			}
			Transform transform = _chain.joints[num - 1];
			_chain.worldPhysicsPositions[num] = transform.position + transform.rotation * WorldPhysicsPositionSegmentLocal(_chain, num - 1);
			_chain.worldPhysicsVelocities[num] = Vector3.zero;
			_chain.worldPhysicsPreviousRootPosition = _chain.root.position;
			_chain.worldPhysicsPreviousRootRotation = WorldPhysicsPositionRootRotation(_chain);
			_chain.worldPhysicsPositionReady = true;
		}
	}

	private void WorldPhysicsPositionResetAll()
	{
		foreach (KeyValuePair<Limb, LimbChain> limbChain in limbChains)
		{
			if (limbChain.Value != null)
			{
				limbChain.Value.worldPhysicsPositionReady = false;
			}
		}
	}

	private bool WorldPhysicsPositionFinite(Vector3 _value)
	{
		if (!float.IsNaN(_value.x) && !float.IsInfinity(_value.x) && !float.IsNaN(_value.y) && !float.IsInfinity(_value.y) && !float.IsNaN(_value.z))
		{
			return !float.IsInfinity(_value.z);
		}
		return false;
	}

	private bool WorldPhysicsPositionStateFinite(LimbChain _chain)
	{
		if (_chain?.worldPhysicsPositions == null || _chain.worldPhysicsVelocities == null)
		{
			return false;
		}
		for (int i = 0; i < _chain.worldPhysicsPositions.Length; i++)
		{
			if (!WorldPhysicsPositionFinite(_chain.worldPhysicsPositions[i]) || !WorldPhysicsPositionFinite(_chain.worldPhysicsVelocities[i]))
			{
				return false;
			}
		}
		return true;
	}

	private bool WorldPhysicsPositionPoseBuild(Limb _limb, LimbChain _chain, float _poseSpeed, float _poseDamping)
	{
		int num = _chain.joints.Length;
		_chain.worldPhysicsPosePositions[0] = _chain.root.position;
		for (int i = 0; i < num; i++)
		{
			Transform transform = _chain.joints[i];
			if (!transform || !boneLookup.TryGetValue(transform, out var value))
			{
				return false;
			}
			SetLimbSpringValues(_limb, value, _poseSpeed, _poseDamping, i, num);
			Quaternion quaternion = ((i == 0) ? (transform.parent ? (transform.parent.rotation * value.targetLocal) : value.targetLocal) : (_chain.worldPhysicsPoseRotations[i - 1] * value.targetLocal));
			_chain.worldPhysicsPoseRotations[i] = quaternion;
			_chain.worldPhysicsPosePositions[i + 1] = _chain.worldPhysicsPosePositions[i] + quaternion * WorldPhysicsPositionSegmentLocal(_chain, i);
		}
		return true;
	}

	private void WorldPhysicsPositionCarry(Limb _limb, LimbChain _chain, float _deltaTime)
	{
		Vector3 position = _chain.root.position;
		Quaternion quaternion = WorldPhysicsPositionRootRotation(_chain);
		Vector3 vector = position - _chain.worldPhysicsPreviousRootPosition;
		Quaternion quaternion2 = quaternion * Quaternion.Inverse(_chain.worldPhysicsPreviousRootRotation);
		float num = 0f;
		for (int i = 0; i < _chain.joints.Length; i++)
		{
			num += WorldPhysicsPositionSegmentLength(_chain, i);
		}
		float num2 = vector.magnitude / Mathf.Max(0.0001f, _deltaTime);
		float num3 = Quaternion.Angle(_chain.worldPhysicsPreviousRootRotation, quaternion) * (MathF.PI / 180f) * num / Mathf.Max(0.0001f, _deltaTime);
		float num4 = Mathf.Clamp01(Mathf.Max(num2, num3) / Mathf.Max(0.1f, _limb.worldPhysicsMotionFullSpeed)) * Mathf.Clamp01(_limb.worldPhysicsMotionInfluence);
		int num5 = _chain.worldPhysicsPositions.Length - 1;
		for (int j = 1; j <= num5; j++)
		{
			float t = (float)j / (float)num5;
			float value = num4 * Mathf.Lerp(Mathf.Clamp01(_limb.worldPhysicsRootInfluence), 1f, t);
			float t2 = 1f - Mathf.Clamp01(value);
			Vector3 vector2 = position + quaternion2 * (_chain.worldPhysicsPositions[j] - _chain.worldPhysicsPreviousRootPosition);
			_chain.worldPhysicsPositions[j] = Vector3.Lerp(_chain.worldPhysicsPositions[j], vector2, t2);
			_chain.worldPhysicsVelocities[j] = Quaternion.Slerp(Quaternion.identity, quaternion2, t2) * _chain.worldPhysicsVelocities[j];
		}
		_chain.worldPhysicsPositions[0] = position;
		_chain.worldPhysicsVelocities[0] = Vector3.zero;
		_chain.worldPhysicsPreviousRootPosition = position;
		_chain.worldPhysicsPreviousRootRotation = quaternion;
	}

	private Quaternion WorldPhysicsPositionFollowRotation(LimbChain _chain, int _boneIndex, Quaternion _parentRotation)
	{
		if (_boneIndex == 0)
		{
			return _chain.worldPhysicsPoseRotations[0];
		}
		return _parentRotation * Quaternion.Inverse(_chain.worldPhysicsPoseRotations[_boneIndex - 1]) * _chain.worldPhysicsPoseRotations[_boneIndex];
	}

	private void WorldPhysicsPositionConstraints(Limb _limb, LimbChain _chain)
	{
		Vector3[] worldPhysicsPositions = _chain.worldPhysicsPositions;
		int num = worldPhysicsPositions.Length;
		float maxRadiansDelta = Mathf.Max(0f, _limb.worldPhysicsMaxAngle) * (MathF.PI / 180f);
		float num2 = Mathf.Clamp01(_limb.worldPhysicsParentInfluence);
		for (int i = 0; i < 4; i++)
		{
			worldPhysicsPositions[0] = _chain.root.position;
			for (int j = 1; j < num; j++)
			{
				Vector3 vector = worldPhysicsPositions[j] - worldPhysicsPositions[j - 1];
				float magnitude = vector.magnitude;
				if (!(magnitude <= 0.001f))
				{
					float num3 = (magnitude - WorldPhysicsPositionSegmentLength(_chain, j - 1)) / magnitude;
					if (j == 1)
					{
						worldPhysicsPositions[j] -= vector * num3;
						continue;
					}
					Vector3 vector2 = vector * (num3 * 0.5f);
					worldPhysicsPositions[j - 1] += vector2;
					worldPhysicsPositions[j] -= vector2;
				}
			}
			worldPhysicsPositions[0] = _chain.root.position;
			Quaternion parentRotation = _chain.worldPhysicsPoseRotations[0];
			for (int k = 0; k < num - 1; k++)
			{
				Vector3 vector3 = _chain.worldPhysicsPosePositions[k + 1] - _chain.worldPhysicsPosePositions[k];
				vector3 = ((vector3.sqrMagnitude > 1.0000001E-06f) ? vector3.normalized : Vector3.forward);
				Quaternion quaternion = ((num2 > 0f) ? WorldPhysicsPositionFollowRotation(_chain, k, parentRotation) : Quaternion.identity);
				Vector3 fromDirection = quaternion * WorldPhysicsPositionSegmentLocal(_chain, k);
				if (num2 > 0f)
				{
					vector3 = Vector3.Slerp(vector3, fromDirection.normalized, num2).normalized;
				}
				Vector3 vector4 = worldPhysicsPositions[k + 1] - worldPhysicsPositions[k];
				vector4 = ((vector4.sqrMagnitude > 1.0000001E-06f) ? vector4.normalized : vector3);
				Vector3 normalized = Vector3.RotateTowards(vector3, vector4, maxRadiansDelta, 0f).normalized;
				worldPhysicsPositions[k + 1] = worldPhysicsPositions[k] + normalized * WorldPhysicsPositionSegmentLength(_chain, k);
				if (num2 > 0f)
				{
					parentRotation = Quaternion.FromToRotation(fromDirection, normalized) * quaternion;
				}
			}
		}
	}

	private void WorldPhysicsPositionSimulate(Limb _limb, LimbChain _chain, float _frameDelta)
	{
		int num = Mathf.Clamp(Mathf.CeilToInt(_frameDelta * 60f), 1, 6);
		float num2 = _frameDelta / (float)num;
		Vector3 to = -((Physics.gravity.sqrMagnitude > 1.0000001E-06f) ? Physics.gravity.normalized : Vector3.down);
		float num3 = Mathf.Clamp01(Vector3.Angle((mainActorTransform ? mainActorTransform : base.transform).up, to) / Mathf.Max(1f, _limb.worldPhysicsFullTiltAngle));
		Vector3 vector = Physics.gravity * Mathf.Max(Mathf.Max(0f, _limb.worldPhysicsGravity), num3 * Mathf.Clamp01(_limb.worldPhysicsGravityInfluence));
		int num4 = _chain.worldPhysicsPositions.Length - 1;
		float num5 = Mathf.Clamp01(_limb.worldPhysicsParentInfluence);
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j <= num4; j++)
			{
				_chain.worldPhysicsStepPositions[j] = _chain.worldPhysicsPositions[j];
			}
			_chain.worldPhysicsPositions[0] = _chain.root.position;
			_chain.worldPhysicsVelocities[0] = Vector3.zero;
			Quaternion parentRotation = _chain.worldPhysicsPoseRotations[0];
			for (int k = 1; k <= num4; k++)
			{
				int num6 = Mathf.Min(k - 1, _chain.joints.Length - 1);
				BoneSpring boneSpring = boneLookup[_chain.joints[num6]];
				float t = (float)k / (float)num4;
				float num7 = Mathf.Lerp(Mathf.Clamp01(_limb.worldPhysicsRootInfluence), 1f, t);
				float num8 = Mathf.Max(0.01f, boneSpring.spring.speed);
				float num9 = Mathf.Max(0f, boneSpring.spring.damping);
				num9 *= Mathf.Lerp(1f, num8 * 2f, num5);
				Vector3 vector2 = _chain.worldPhysicsPosePositions[k];
				if (num5 > 0f)
				{
					Quaternion quaternion = WorldPhysicsPositionFollowRotation(_chain, num6, parentRotation);
					Vector3 vector3 = quaternion * WorldPhysicsPositionSegmentLocal(_chain, num6);
					vector2 = Vector3.Lerp(vector2, _chain.worldPhysicsStepPositions[k - 1] + vector3, num5);
					Vector3 toDirection = _chain.worldPhysicsStepPositions[k] - _chain.worldPhysicsStepPositions[k - 1];
					parentRotation = Quaternion.FromToRotation(vector3, toDirection) * quaternion;
				}
				_chain.worldPhysicsVelocities[k] *= Mathf.Exp((0f - num9) * num2);
				_chain.worldPhysicsVelocities[k] += (vector2 - _chain.worldPhysicsPositions[k]) * (num8 * num8 * num2);
				_chain.worldPhysicsVelocities[k] += vector * (num7 * num2);
				_chain.worldPhysicsPositions[k] += _chain.worldPhysicsVelocities[k] * num2;
			}
			WorldPhysicsPositionConstraints(_limb, _chain);
			for (int l = 1; l <= num4; l++)
			{
				_chain.worldPhysicsVelocities[l] = (_chain.worldPhysicsPositions[l] - _chain.worldPhysicsStepPositions[l]) / num2;
			}
		}
	}

	private void WorldPhysicsPositionApply(LimbChain _chain)
	{
		int num = _chain.joints.Length;
		Quaternion quaternion = Quaternion.identity;
		for (int i = 0; i < num; i++)
		{
			Transform transform = _chain.joints[i];
			if (!transform || !boneLookup.TryGetValue(transform, out var value))
			{
				quaternion = _chain.worldPhysicsPoseRotations[i];
				continue;
			}
			Quaternion quaternion2 = ((i != 0) ? quaternion : (transform.parent ? transform.parent.rotation : Quaternion.identity)) * value.targetLocal;
			Vector3 vector = quaternion2 * _chain.bindFwdLocal[i];
			Vector3 vector2 = _chain.worldPhysicsPositions[i + 1] - _chain.worldPhysicsPositions[i];
			vector2 = ((vector2.sqrMagnitude > 1.0000001E-06f) ? vector2.normalized : vector);
			Quaternion quaternion3 = (transform.rotation = Quaternion.FromToRotation(vector, vector2) * quaternion2);
			quaternion = quaternion3;
			value.spring.lastRotation = quaternion3;
			value.spring.springVelocity = Vector3.zero;
			value.spring.setup = true;
			LimbRotationHistorySet(_chain, i);
		}
		for (int j = 0; j < num; j++)
		{
			if ((bool)_chain.joints[j])
			{
				_chain.joints[j].position = _chain.worldPhysicsPositions[j];
			}
		}
		RestoreLimbMeshScale(_chain);
		if ((bool)_chain.grabPoint && _chain.grabPoint != _chain.joints[num - 1])
		{
			_chain.grabPoint.position = _chain.worldPhysicsPositions[num];
		}
	}

	private void RestoreWorldPhysicsPositionPose(Limb _limb, LimbChain _chain, float _poseSpeed, float _poseDamping)
	{
		_chain.EnsureWorldPhysicsScratch();
		if (!_chain.worldPhysicsPositionReady || !WorldPhysicsPositionStateFinite(_chain))
		{
			WorldPhysicsPositionSeed(_chain);
		}
		float deltaTime = Time.deltaTime;
		Vector3 position = _chain.root.position;
		Quaternion quaternion = WorldPhysicsPositionRootRotation(_chain);
		bool flag = Vector3.Distance(_chain.worldPhysicsPreviousRootPosition, position) > Mathf.Max(0.1f, _limb.worldPhysicsTeleportDistance) || Quaternion.Angle(_chain.worldPhysicsPreviousRootRotation, quaternion) > 100f || deltaTime <= 0f;
		if (flag)
		{
			WorldPhysicsPositionSeed(_chain);
		}
		if (!WorldPhysicsPositionPoseBuild(_limb, _chain, _poseSpeed, _poseDamping))
		{
			return;
		}
		if (flag)
		{
			WorldPhysicsPositionApply(_chain);
			return;
		}
		WorldPhysicsPositionCarry(_limb, _chain, deltaTime);
		WorldPhysicsPositionSimulate(_limb, _chain, Mathf.Min(deltaTime, 0.1f));
		if (!WorldPhysicsPositionStateFinite(_chain))
		{
			WorldPhysicsPositionSeed(_chain);
			WorldPhysicsPositionPoseBuild(_limb, _chain, _poseSpeed, _poseDamping);
		}
		WorldPhysicsPositionApply(_chain);
	}

	private Quaternion LimbWorldRotationTarget(Limb _limb, LimbChain _chain, int _boneIndex, BoneSpring _bone)
	{
		Quaternion quaternion = BoneWorldRotationTarget(_bone);
		if (!_limb.UsesWorldPhysics || _limb.UsesWorldPhysicsPositionMemory || _bone.rotationTargetTimer > 0f)
		{
			return quaternion;
		}
		if (_chain.bindFwdLocal == null || _boneIndex < 0 || _boneIndex >= _chain.bindFwdLocal.Length)
		{
			return quaternion;
		}
		Vector3 vector = ((Physics.gravity.sqrMagnitude > 1.0000001E-06f) ? Physics.gravity.normalized : Vector3.down);
		Vector3 to = -vector;
		float num = Mathf.Clamp01(Vector3.Angle((mainActorTransform ? mainActorTransform : base.transform).up, to) / Mathf.Max(1f, _limb.worldPhysicsFullTiltAngle));
		float num2 = Mathf.Clamp01(worldPhysicsVelocity.magnitude / Mathf.Max(0.1f, _limb.worldPhysicsMotionFullSpeed)) * Mathf.Clamp01(_limb.worldPhysicsMotionInfluence);
		float num3 = Mathf.Max(num * Mathf.Clamp01(_limb.worldPhysicsGravityInfluence), num2);
		float t = ((_chain.joints.Length > 1) ? ((float)_boneIndex / (float)(_chain.joints.Length - 1)) : 1f);
		num3 *= Mathf.Lerp(Mathf.Clamp01(_limb.worldPhysicsRootInfluence), 1f, t);
		if (num3 <= 0.0001f)
		{
			return quaternion;
		}
		Vector3 vector2 = vector;
		if (worldPhysicsVelocity.sqrMagnitude > 1.0000001E-06f && num2 > 0f)
		{
			vector2 = Vector3.Slerp(vector, -worldPhysicsVelocity.normalized, num2).normalized;
		}
		Vector3 vector3 = quaternion * _chain.bindFwdLocal[_boneIndex];
		Vector3 normalized = Vector3.Slerp(vector3, vector2, Mathf.Clamp01(num3)).normalized;
		float num4 = Mathf.Max(0f, _limb.worldPhysicsMaxAngle);
		float num5 = Vector3.Angle(vector3, normalized);
		if (num5 > num4 && num5 > 0.0001f)
		{
			normalized = Vector3.Slerp(vector3, normalized, num4 / num5).normalized;
		}
		return Quaternion.FromToRotation(vector3, normalized) * quaternion;
	}

	private void WorldPhysicsBonesBuild()
	{
		worldPhysicsBonesScratch.Clear();
		foreach (Limb limb in limbs)
		{
			if (limb == null || !limb.UsesWorldPhysics)
			{
				continue;
			}
			foreach (BoneSpring bone in limb.bones)
			{
				if ((bool)bone?.transform)
				{
					worldPhysicsBonesScratch.Add(bone.transform);
				}
			}
		}
	}

	private void WorldPhysicsMotionTick()
	{
		if (worldPhysicsBonesScratch.Count == 0)
		{
			worldPhysicsMotionReady = false;
			worldPhysicsVelocity = Vector3.zero;
			return;
		}
		Transform transform = (mainActorTransform ? mainActorTransform : base.transform);
		if (!worldPhysicsMotionReady || Time.deltaTime <= 0f)
		{
			worldPhysicsPreviousPosition = transform.position;
			worldPhysicsVelocity = Vector3.zero;
			worldPhysicsMotionReady = true;
		}
		else
		{
			Vector3 vector = (transform.position - worldPhysicsPreviousPosition) / Time.deltaTime;
			worldPhysicsPreviousPosition = transform.position;
			float t = 1f - Mathf.Exp(-12f * Time.deltaTime);
			worldPhysicsVelocity = Vector3.Lerp(worldPhysicsVelocity, vector, t);
		}
	}

	private void RestoreWorldPhysicsLimbs()
	{
		foreach (Limb item in GetLimbSolveOrder())
		{
			if (item != null && item.UsesWorldPhysics)
			{
				RestoreLimbIdlePose(item);
			}
		}
	}

	public void CullingOverride(float _time)
	{
		cullingOverrideTimer = Mathf.Max(cullingOverrideTimer, Mathf.Max(0f, _time));
	}

	public void CullingVisualOverride(float _time)
	{
		if (isWithinCullingDistance)
		{
			CullingOverride(_time);
		}
		else if (!cullingGameplayPhysics)
		{
			CullingMovementTick();
			if (isWithinCullingDistance)
			{
				CullingOverride(_time);
			}
		}
	}

	public void CullingOverrideForPlayerDistance(float _distance, float _time = 0.5f)
	{
		if (!float.IsFinite(_distance))
		{
			return;
		}
		if (!SemiFunc.PlayerCameraLocalViewGet(out var _, out var _visibilityDistance))
		{
			CullingOverride(_time);
			return;
		}
		float num = Mathf.Max(0f, cullingFarClipMargin) + Mathf.Max(0f, cullingWakeHysteresis);
		if (_distance <= _visibilityDistance + num)
		{
			CullingOverride(_time);
		}
	}
}
