using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using UnityEngine;
using UnityEngine.Rendering;

public class SemiTentacleCocoon : MonoBehaviour
{
	private class CocoonBone
	{
		public Transform transform;

		public Matrix4x4 inverseBind;

		public Vector3 bindPosition;

		public Bounds bounds;
	}

	private struct BranchShape
	{
		public float axisNoise;

		public float weaveNoise;

		public float angleNoise;

		public float angleWobble;

		public float liftNoise;

		public float yarnBlend;

		public int yarnHalfPasses;

		public float pathLength;
	}

	private class ColliderShape
	{
		public int kind;

		public Vector3 center;

		public Vector3 axisX = Vector3.right;

		public Vector3 axisY = Vector3.up;

		public Vector3 axisZ = Vector3.forward;

		public Vector3 extents;

		public float radius;

		public float halfLength;

		public float minY;

		public float maxY;

		public float reach = -1f;
	}

	private class BranchPath
	{
		public float[] settings;

		public Vector3[] centers;

		public Vector3[] outwards;

		public float[] thicknessScales;

		public float[] amounts;

		public float length;

		public int routeRejectCount;
	}

	private class ProfileContour
	{
		public float height;

		public float phase;

		public float perimeter;

		public Vector2[] points;

		public float[] distances;

		public float[] parameters;
	}

	private class ColliderWrapCache
	{
		public Rigidbody rigidbody;

		public Transform actorRoot;

		public Vector3 actorScale;

		public float thickness;

		public float padding;

		public ColliderShape[] actorShapes;

		public Matrix4x4 actorToWrapMetric;

		public Matrix4x4 wrapMetricToActor;

		public Vector3 wrapOrigin;

		public Quaternion wrapRotation;

		public Bounds bounds;

		public ColliderShape[] shapes;

		public ProfileContour[] contours;

		public float perimeter;
	}

	private class ColliderProfileCache
	{
		public Bounds bounds;

		public float thickness;

		public float padding;

		public float perimeter;

		public ColliderShape[] shapes;

		public ProfileContour[] contours;
	}

	private struct ContourEdge
	{
		public Vector2 start;

		public Vector2 end;
	}

	private class CocoonMover
	{
		public Transform transform;

		public Bounds bounds;

		public int sampleCount;

		public int boneIndex;
	}

	public enum State
	{
		Hidden = 0,
		Wrapping = 1,
		Wrapped = 2,
		Releasing = 3
	}

	private class BuildResult<T>
	{
		public T value;
	}

	private class BuildJob
	{
		public Stack<IEnumerator> stack;

		public volatile bool cancel;

		public Exception exception;

		public readonly ManualResetEventSlim finished = new ManualResetEventSlim(initialState: false);
	}

	private struct BranchSegment
	{
		public float previousAlong;

		public Vector3 previous;

		public Vector2 fromProfile;

		public float along;

		public Vector3 center;

		public Vector3 outward;

		public float thicknessScale;

		public Vector2 profile;

		public int depth;
	}

	private struct RouteJoin
	{
		public int edge;

		public Vector3 point;
	}

	private enum BuildState
	{
		None = 0,
		Preparing = 1,
		PreparingWrap = 2,
		Prewarming = 3,
		Ready = 4,
		Failed = 5
	}

	private class BuildSettings
	{
		public float radius;

		public float wrapThicknessScale;

		public float wrapPadding;

		public float wrapYarn;

		public float wrapMaxLength;

		public float wrapSpacing;

		public float wrapRandomness;

		public float wrapDeformLimit;

		public float wrapWobble;

		public int wrapSegmentsPerTurn;

		public int wrapRadialSegments;

		public int roundedTipSegments;

		public int wrapBoneCount;

		public bool wrapColliderShapes;

		public AnimationCurve radiusAlongLength;
	}

	private const int BoneLimit = 8;

	private const int ProfileAngleMinimum = 16;

	private const int ProfileAngleLimit = 48;

	private const int ProfileSliceLimit = 64;

	private const int MeshSampleBudget = 512;

	private const int EdgePointLimit = 48;

	private const int polygonDirectionCount = 32;

	private const float RoundedBoxScale = 1.0905077f;

	private static readonly int WrapAmountID = Shader.PropertyToID("_WrapAmount");

	private static readonly int ColorID = Shader.PropertyToID("_Color");

	private static readonly int ShadowColorID = Shader.PropertyToID("_TongueShadowColor");

	private static readonly int MainTexID = Shader.PropertyToID("_MainTex");

	private static readonly int GlossinessID = Shader.PropertyToID("_Glossiness");

	private static readonly int MetallicID = Shader.PropertyToID("_Metallic");

	private static readonly int WobbleID = Shader.PropertyToID("_Wobble");

	private static readonly int EdgeWidthID = Shader.PropertyToID("_EdgeWidth");

	private static readonly int TubeThicknessID = Shader.PropertyToID("_TubeThickness");

	private static readonly int CocoonScaleID = Shader.PropertyToID("_CocoonScale");

	private static readonly int DeformAmountID = Shader.PropertyToID("_DeformAmount");

	private static readonly int DeformLimitID = Shader.PropertyToID("_DeformLimit");

	private static readonly int BoneRealID = Shader.PropertyToID("_CocoonBoneReal");

	private static readonly int BoneDualID = Shader.PropertyToID("_CocoonBoneDual");

	private static Material sharedMaterial;

	private static readonly List<ColliderProfileCache> colliderProfileCache = new List<ColliderProfileCache>(32);

	private static readonly List<ColliderWrapCache> colliderWrapCache = new List<ColliderWrapCache>(32);

	private static int playerVisualsLocalLayer = int.MinValue;

	private readonly Stack<BranchSegment> branchSegments = new Stack<BranchSegment>(12);

	private static readonly List<SemiTentacleCocoon> buildQueue = new List<SemiTentacleCocoon>();

	private static int buildQueueIndex;

	private static int buildFrame = -1;

	private static readonly long buildFrameTicks = Math.Max(1L, Stopwatch.Frequency / 1000);

	private static readonly long buildStepTicks = Math.Max(1L, Stopwatch.Frequency / 20000);

	private static long buildStepDeadline;

	private static readonly object buildThreadYield = new object();

	private static readonly object buildMainYield = new object();

	[ThreadStatic]
	private static BuildJob buildThreadJob;

	private static readonly List<BuildJob> buildThreadQueue = new List<BuildJob>();

	private static readonly AutoResetEvent buildThreadWake = new AutoResetEvent(initialState: false);

	private static Thread buildThread;

	private readonly Stack<IEnumerator> buildStack = new Stack<IEnumerator>(16);

	private BuildJob buildJob;

	private BuildState buildState;

	private BuildSettings buildSettings;

	private Mesh pendingMesh;

	private Vector3 buildGrabPosition;

	private Vector3 buildApproachPosition;

	private Vector3 buildActorPosition;

	private Quaternion buildActorRotation;

	private Matrix4x4 buildActorLocalToWorld;

	private Vector3 buildActorScale;

	private Vector3 buildOwnerScale;

	private int buildAnchorVersion;

	private int buildValidationFrame = -1;

	private BuildResult<bool> buildResult;

	private SemiTentacle owner;

	private MeshFilter meshFilter;

	private MeshRenderer meshRenderer;

	private GameObject lowPassTriggerObject;

	private BoxCollider lowPassTriggerCollider;

	private Mesh generatedMesh;

	private MaterialPropertyBlock propertyBlock;

	private Rigidbody targetRigidbody;

	private Rigidbody failedPrepareTarget;

	private float prepareRetryTime;

	private Transform actorRoot;

	private PlayerAvatar targetPlayerAvatar;

	private readonly List<CocoonBone> cocoonBones = new List<CocoonBone>();

	private readonly List<CocoonMover> movers = new List<CocoonMover>();

	private readonly List<CocoonMover> moverSortScratch = new List<CocoonMover>();

	private readonly Dictionary<Transform, int> moverIndices = new Dictionary<Transform, int>();

	private readonly List<Vector3> surfaceSamples = new List<Vector3>();

	private readonly List<Vector3> axisSamples = new List<Vector3>();

	private readonly List<Collider> actorColliders = new List<Collider>();

	private readonly List<Vector3> meshBuildVertices = new List<Vector3>();

	private readonly List<Vector3> meshBuildNormals = new List<Vector3>();

	private readonly List<Vector4> meshBuildTangents = new List<Vector4>();

	private readonly List<Color> meshBuildColors = new List<Color>();

	private readonly List<Vector2> meshBuildUV = new List<Vector2>();

	private readonly List<Vector3> meshBuildCenterlines = new List<Vector3>();

	private readonly List<Vector4> meshBuildBoneIndices = new List<Vector4>();

	private readonly List<Vector4> meshBuildBoneWeights = new List<Vector4>();

	private readonly List<int> meshBuildTriangles = new List<int>();

	private readonly List<Vector3> branchCenters = new List<Vector3>();

	private readonly List<Vector3> branchOutwards = new List<Vector3>();

	private readonly List<float> branchThicknessScales = new List<float>();

	private readonly List<float> branchAmounts = new List<float>();

	private readonly List<float> branchDistances = new List<float>();

	private BranchPath topBranchPath;

	private BranchPath bottomBranchPath;

	private Vector3 attachmentOffset;

	private float attachmentThicknessScale = 1f;

	private readonly Vector3[] radialDirections = new Vector3[9];

	private int radialDirectionCount;

	private readonly List<Vector3> meshVertices = new List<Vector3>();

	private readonly Vector4[] boneReal = new Vector4[8];

	private readonly Vector4[] boneDual = new Vector4[8];

	private Bounds bindBounds;

	private Bounds cocoonBounds;

	private Vector3 bindShape;

	private float cocoonThickness;

	private float cocoonMaximumDeform;

	private float boneFalloffSquared;

	private Vector2[] profileCenters;

	private float[] profileSupports;

	private readonly List<ColliderShape> colliderShapes = new List<ColliderShape>();

	private readonly Stack<List<Vector2>> polygonPool = new Stack<List<Vector2>>();

	private readonly List<List<Vector2>> slicePolygons = new List<List<Vector2>>();

	private readonly List<float> profileHeights = new List<float>();

	private readonly Vector2[] profilePreviousSamples = new Vector2[16];

	private readonly Vector2[] profileCurrentSamples = new Vector2[64];

	private readonly float[] polygonSupports = new float[32];

	private static readonly Vector2[] polygonDirections = PolygonDirectionsBuild();

	private readonly List<ProfileContour> colliderContours = new List<ProfileContour>();

	private readonly Dictionary<long, int> contourEdgeHeads = new Dictionary<long, int>();

	private int[] contourEdgeLinks = new int[0];

	private readonly List<Vector4> contourClipEdges = new List<Vector4>();

	private readonly List<int> contourClipStarts = new List<int>();

	private readonly List<ContourEdge> contourEdges = new List<ContourEdge>();

	private readonly List<Vector2> contourIntervals = new List<Vector2>();

	private Vector2[] contourMinimums = new Vector2[0];

	private Vector2[] contourMaximums = new Vector2[0];

	private bool[] contourUsed = new bool[0];

	private int[] contourGroups = new int[0];

	private float[] contourPairDistances = new float[0];

	private bool[] contourPairMeasured = new bool[0];

	private Vector2[] contourPairPointsA = new Vector2[0];

	private Vector2[] contourPairPointsB = new Vector2[0];

	private int[] contourPairHeap = new int[0];

	private int contourPairHeapCount;

	private readonly List<int> contourCandidates = new List<int>();

	private int[] contourClipRejectEdges = new int[0];

	private readonly List<int> contourCandidateStarts = new List<int>();

	private readonly Vector2[] contourBefore = new Vector2[65];

	private readonly Vector2[] contourAfter = new Vector2[65];

	private readonly float[] contourCosts = new float[65];

	private readonly float[] contourNextCosts = new float[65];

	private readonly byte[] contourSteps = new byte[4225];

	private readonly int[] contourMatches = new int[65];

	private readonly float[] contourSums = new float[65];

	private bool colliderProfileEnabled;

	private float colliderProfilePadding;

	private float colliderProfilePerimeter;

	private readonly float[] colliderSegmentCuts = new float[8];

	private int colliderRouteRejectCount;

	private Matrix4x4 actorToWrapMetric = Matrix4x4.identity;

	private Matrix4x4 wrapMetricToActor = Matrix4x4.identity;

	private Vector2[] profileDirections;

	private int profileHeightCount;

	private int profileAngleCount;

	private Vector3 wrapOrigin;

	private Quaternion wrapRotation = Quaternion.identity;

	private Quaternion wrapInverseRotation = Quaternion.identity;

	private uint wrapRandomState;

	private State currentState;

	private float currentAmount;

	private float targetAmount;

	private float currentSpeed;

	private float appliedAmount = float.NaN;

	private Vector3 appliedScale = Vector3.one;

	private bool disposeWhenHidden;

	private float disposeTimer;

	internal bool Preparing
	{
		get
		{
			if (buildState != BuildState.Preparing)
			{
				return buildState == BuildState.PreparingWrap;
			}
			return true;
		}
	}

	internal bool Prewarming => buildState == BuildState.Prewarming;

	internal State CurrentState => currentState;

	internal bool Released => currentState == State.Hidden;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void StaticReset()
	{
		OrphanedCocoonsDispose();
		if ((bool)sharedMaterial)
		{
			if (Application.isPlaying)
			{
				UnityEngine.Object.Destroy(sharedMaterial);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate(sharedMaterial);
			}
		}
		sharedMaterial = null;
		while (buildQueue.Count > 0)
		{
			SemiTentacleCocoon semiTentacleCocoon = buildQueue[buildQueue.Count - 1];
			if ((bool)semiTentacleCocoon)
			{
				semiTentacleCocoon.BuildCancel();
			}
			else
			{
				buildQueue.RemoveAt(buildQueue.Count - 1);
			}
		}
		buildQueueIndex = 0;
		buildFrame = -1;
		colliderProfileCache.Clear();
		colliderWrapCache.Clear();
		playerVisualsLocalLayer = int.MinValue;
	}

	private static void OrphanedCocoonsDispose()
	{
		SemiTentacleCocoon[] array = Resources.FindObjectsOfTypeAll<SemiTentacleCocoon>();
		foreach (SemiTentacleCocoon semiTentacleCocoon in array)
		{
			if ((bool)semiTentacleCocoon && !semiTentacleCocoon.owner && !semiTentacleCocoon.gameObject.scene.IsValid() && semiTentacleCocoon.gameObject.hideFlags == (HideFlags.DontSave | HideFlags.HideInHierarchy))
			{
				semiTentacleCocoon.DisposeAndDestroy();
			}
		}
	}

	private static void BuildQueueTick()
	{
		if (buildFrame == Time.frameCount)
		{
			return;
		}
		buildFrame = Time.frameCount;
		bool flag = BuildQueueGrabWaiting();
		long num = Stopwatch.GetTimestamp() + BuildFrameBudget(flag);
		for (int i = 0; i < 16384; i++)
		{
			if (buildQueue.Count <= 0)
			{
				break;
			}
			long timestamp = Stopwatch.GetTimestamp();
			if (timestamp >= num)
			{
				break;
			}
			if (buildQueueIndex >= buildQueue.Count)
			{
				buildQueueIndex = 0;
			}
			SemiTentacleCocoon semiTentacleCocoon = buildQueue[buildQueueIndex];
			buildQueueIndex++;
			if (!semiTentacleCocoon)
			{
				buildQueue.RemoveAt(--buildQueueIndex);
			}
			else if (!flag || !semiTentacleCocoon.Prewarming)
			{
				buildStepDeadline = Math.Min(num, timestamp + buildStepTicks);
				semiTentacleCocoon.BuildStep();
			}
		}
		buildStepDeadline = 0L;
	}

	private static bool BuildQueueGrabWaiting()
	{
		foreach (SemiTentacleCocoon item in buildQueue)
		{
			if ((bool)item && !item.Prewarming)
			{
				return true;
			}
		}
		return false;
	}

	private static long BuildFrameBudget(bool _grabWaiting)
	{
		if (!_grabWaiting)
		{
			return buildFrameTicks;
		}
		return buildFrameTicks * 2;
	}

	private static bool BuildYieldDue()
	{
		BuildJob buildJob = buildThreadJob;
		if (buildJob != null)
		{
			return buildJob.cancel;
		}
		return Stopwatch.GetTimestamp() >= buildStepDeadline;
	}

	private void BuildQueueRemove()
	{
		int num = buildQueue.IndexOf(this);
		if (num >= 0)
		{
			buildQueue.RemoveAt(num);
			if (num < buildQueueIndex)
			{
				buildQueueIndex--;
			}
		}
	}

	private bool BuildValid()
	{
		if (Prewarming)
		{
			if (LifecycleValid() && owner.CocoonPrewarmValid(this, targetRigidbody))
			{
				return BuildScaleMatches(actorRoot.lossyScale);
			}
			return false;
		}
		if (Preparing && LifecycleValid() && owner.CocoonBuildValid(this, targetRigidbody) && owner.CocoonBuildAnchorVersion == buildAnchorVersion)
		{
			return BuildScaleMatches(actorRoot.lossyScale);
		}
		return false;
	}

	private bool BuildScaleMatches(Vector3 _scale)
	{
		float num = Mathf.Max(1E-05f, buildActorScale.magnitude * 0.0001f);
		return (_scale - buildActorScale).sqrMagnitude <= num * num;
	}

	private void BuildStep()
	{
		if (buildValidationFrame != Time.frameCount)
		{
			if (!BuildValid())
			{
				if (Prewarming)
				{
					Dispose();
				}
				else
				{
					BuildCancel();
				}
				return;
			}
			buildValidationFrame = Time.frameCount;
		}
		if (buildJob != null && !BuildThreadCollect())
		{
			return;
		}
		try
		{
			IEnumerator enumerator = buildStack.Peek();
			if (enumerator.MoveNext())
			{
				object current = enumerator.Current;
				if (current is IEnumerator item)
				{
					buildStack.Push(item);
				}
				else if (current == buildThreadYield)
				{
					BuildThreadStart();
				}
			}
			else
			{
				buildStack.Pop();
				(enumerator as IDisposable)?.Dispose();
				if (buildStack.Count == 0)
				{
					BuildFinish();
				}
			}
		}
		catch (Exception exception)
		{
			BuildException(exception);
		}
	}

	private void BuildException(Exception _exception)
	{
		if (Prewarming)
		{
			PrewarmFinish();
		}
		else
		{
			BuildFailed();
		}
		UnityEngine.Debug.LogException(_exception, this);
	}

	private void BuildThreadStart()
	{
		buildJob = new BuildJob
		{
			stack = buildStack
		};
		lock (buildThreadQueue)
		{
			buildThreadQueue.Add(buildJob);
		}
		BuildThreadEnsure();
		buildThreadWake.Set();
	}

	private static void BuildThreadEnsure()
	{
		if (buildThread == null || !buildThread.IsAlive)
		{
			buildThread = new Thread(BuildThreadLoop)
			{
				Name = "SemiTentacle Cocoon Build",
				IsBackground = true,
				Priority = System.Threading.ThreadPriority.BelowNormal
			};
			buildThread.Start();
		}
	}

	private static void BuildThreadLoop()
	{
		while (true)
		{
			BuildJob buildJob = BuildThreadNext();
			if (buildJob == null)
			{
				buildThreadWake.WaitOne();
			}
			else
			{
				BuildThreadRun(buildJob);
			}
		}
	}

	private static BuildJob BuildThreadNext()
	{
		lock (buildThreadQueue)
		{
			if (buildThreadQueue.Count == 0)
			{
				return null;
			}
			BuildJob result = buildThreadQueue[0];
			buildThreadQueue.RemoveAt(0);
			return result;
		}
	}

	private static void BuildThreadRun(BuildJob _job)
	{
		buildThreadJob = _job;
		try
		{
			while (!_job.cancel && _job.stack.Count > 0)
			{
				IEnumerator enumerator = _job.stack.Peek();
				if (enumerator.MoveNext())
				{
					object current = enumerator.Current;
					if (current is IEnumerator item)
					{
						_job.stack.Push(item);
					}
					else if (current == buildMainYield)
					{
						break;
					}
				}
				else
				{
					_job.stack.Pop();
					(enumerator as IDisposable)?.Dispose();
				}
			}
		}
		catch (Exception exception)
		{
			_job.exception = exception;
		}
		finally
		{
			buildThreadJob = null;
			_job.finished.Set();
		}
	}

	private bool BuildThreadCollect()
	{
		BuildJob buildJob = this.buildJob;
		if (!buildJob.finished.IsSet)
		{
			return false;
		}
		this.buildJob = null;
		buildJob.finished.Dispose();
		if (buildJob.exception != null)
		{
			BuildException(buildJob.exception);
			return false;
		}
		if (buildStack.Count > 0)
		{
			return true;
		}
		BuildFinish();
		return false;
	}

	private void BuildThreadStop()
	{
		BuildJob buildJob = this.buildJob;
		if (buildJob != null)
		{
			buildJob.cancel = true;
			bool flag = false;
			lock (buildThreadQueue)
			{
				flag = buildThreadQueue.Remove(buildJob);
			}
			if (!flag)
			{
				BuildThreadWait(buildJob);
			}
			buildJob.finished.Dispose();
			this.buildJob = null;
		}
	}

	private static void BuildThreadWait(BuildJob _job)
	{
		Thread thread = buildThread;
		int num;
		if (thread != null)
		{
			num = (thread.IsAlive ? 1 : 0);
			if (num != 0)
			{
				thread.Priority = System.Threading.ThreadPriority.Normal;
			}
		}
		else
		{
			num = 0;
		}
		_job.finished.Wait();
		if (num != 0)
		{
			thread.Priority = System.Threading.ThreadPriority.BelowNormal;
		}
	}

	private void BuildCancel()
	{
		BuildThreadStop();
		BuildQueueRemove();
		while (buildStack.Count > 0)
		{
			(buildStack.Pop() as IDisposable)?.Dispose();
		}
		branchSegments.Clear();
		buildResult = null;
		buildSettings = null;
		buildValidationFrame = -1;
		buildState = BuildState.None;
		if ((bool)pendingMesh)
		{
			if (Application.isPlaying)
			{
				UnityEngine.Object.Destroy(pendingMesh);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate(pendingMesh);
			}
		}
		pendingMesh = null;
		topBranchPath = null;
		bottomBranchPath = null;
		SampleScratchClear();
		MeshBuildScratchClear();
	}

	private void BuildFailed()
	{
		Rigidbody rigidbody = targetRigidbody;
		Transform transform = actorRoot;
		Dispose();
		targetRigidbody = rigidbody;
		actorRoot = transform;
		failedPrepareTarget = rigidbody;
		prepareRetryTime = Time.unscaledTime + 1f;
		buildState = BuildState.Failed;
	}

	private void BuildFinish()
	{
		if (Prewarming)
		{
			PrewarmFinish();
			return;
		}
		if (!BuildValid())
		{
			Dispose();
			return;
		}
		if (!buildResult.value || !pendingMesh)
		{
			BuildFailed();
			return;
		}
		bool num = buildState == BuildState.PreparingWrap;
		float amount = targetAmount;
		float speed = currentSpeed;
		BuildQueueRemove();
		generatedMesh = pendingMesh;
		pendingMesh = null;
		meshFilter.sharedMesh = generatedMesh;
		buildState = BuildState.Ready;
		buildResult = null;
		buildSettings = null;
		topBranchPath = null;
		bottomBranchPath = null;
		failedPrepareTarget = null;
		prepareRetryTime = 0f;
		SampleScratchClear();
		ActorTransformApply();
		Hide();
		if (num)
		{
			BeginWrap(amount, speed);
		}
	}

	private void BuildSettingsCapture()
	{
		buildSettings = new BuildSettings
		{
			radius = owner.radius,
			wrapThicknessScale = owner.wrapThicknessScale,
			wrapPadding = owner.wrapPadding,
			wrapYarn = owner.wrapYarn,
			wrapMaxLength = owner.wrapMaxLength,
			wrapSpacing = owner.wrapSpacing,
			wrapRandomness = owner.wrapRandomness,
			wrapDeformLimit = owner.wrapDeformLimit,
			wrapWobble = owner.wrapWobble,
			wrapSegmentsPerTurn = owner.wrapSegmentsPerTurn,
			wrapRadialSegments = owner.wrapRadialSegments,
			roundedTipSegments = owner.roundedTipSegments,
			wrapBoneCount = owner.wrapBoneCount,
			wrapColliderShapes = owner.wrapColliderShapes
		};
		if (owner.radiusAlongLength != null)
		{
			buildSettings.radiusAlongLength = new AnimationCurve(owner.radiusAlongLength.keys)
			{
				preWrapMode = owner.radiusAlongLength.preWrapMode,
				postWrapMode = owner.radiusAlongLength.postWrapMode
			};
		}
		buildOwnerScale = owner.transform.lossyScale;
	}

	private void ProfileDirectionsBuild()
	{
		if (profileDirections == null || profileDirections.Length != profileAngleCount)
		{
			profileDirections = new Vector2[profileAngleCount];
			for (int i = 0; i < profileDirections.Length; i++)
			{
				float f = (float)i / (float)profileAngleCount * MathF.PI * 2f;
				profileDirections[i] = new Vector2(Mathf.Cos(f), Mathf.Sin(f));
			}
		}
	}

	internal bool WrapTryGet(out float _progress, out Transform _soundTarget, out Vector3 _soundPosition)
	{
		_progress = 0f;
		_soundTarget = null;
		_soundPosition = Vector3.zero;
		if (currentState != State.Wrapping && currentState != State.Wrapped)
		{
			return false;
		}
		if (!actorRoot || !targetRigidbody)
		{
			return false;
		}
		_progress = Mathf.Clamp01(currentAmount / Mathf.Max(0.0001f, targetAmount));
		_soundTarget = SoundTarget();
		_soundPosition = SoundPosition();
		return true;
	}

	internal bool PreparedFor(Rigidbody _targetRigidbody)
	{
		if ((bool)_targetRigidbody && buildState == BuildState.Ready && targetRigidbody == _targetRigidbody && (bool)actorRoot && (bool)generatedMesh)
		{
			return meshRenderer;
		}
		return false;
	}

	internal void Initialize(SemiTentacle _owner)
	{
		owner = _owner;
		base.enabled = true;
		EnsureRenderer();
		LowPassTriggerEnsure();
		Hide();
	}

	private void Update()
	{
		BuildQueueTick();
		if (!LifecycleValid())
		{
			DisposeAndDestroy();
			return;
		}
		if (!disposeWhenHidden)
		{
			if (currentState == State.Hidden)
			{
				RendererHide();
			}
			return;
		}
		disposeTimer -= Time.unscaledDeltaTime;
		if (!LifecycleValid() || disposeTimer <= 0f)
		{
			DisposeAndDestroy();
			return;
		}
		Tick(Time.unscaledDeltaTime);
		if (currentState == State.Hidden)
		{
			DisposeAndDestroy();
		}
	}

	private void OnDisable()
	{
		if (Preparing)
		{
			BuildCancel();
		}
		Hide();
	}

	private void OnBecameVisible()
	{
		UpdateCage(_force: true);
	}

	internal void Wrap(Rigidbody _targetRigidbody, Vector3 _grabWorldPosition, float _amount, float _speed)
	{
		Prepare(_targetRigidbody, _grabWorldPosition);
		BeginWrap(_amount, _speed);
	}

	internal bool Prepare(Rigidbody _targetRigidbody, Vector3 _grabWorldPosition)
	{
		if (!_targetRigidbody || !owner)
		{
			if (Preparing)
			{
				BuildCancel();
			}
			if (currentState == State.Hidden)
			{
				Hide();
			}
			return false;
		}
		if (failedPrepareTarget == _targetRigidbody && Time.unscaledTime < prepareRetryTime)
		{
			return false;
		}
		if (PreparedFor(_targetRigidbody))
		{
			return true;
		}
		Transform transform = _targetRigidbody.transform;
		if (!transform)
		{
			if (Preparing)
			{
				BuildCancel();
			}
			if (currentState == State.Hidden)
			{
				Hide();
			}
			return false;
		}
		if (Preparing && targetRigidbody == _targetRigidbody && actorRoot == transform && buildAnchorVersion == owner.CocoonBuildAnchorVersion && BuildScaleMatches(transform.lossyScale))
		{
			return false;
		}
		if (Prewarming && targetRigidbody == _targetRigidbody && actorRoot == transform && BuildScaleMatches(transform.lossyScale))
		{
			PrewarmPromote(_grabWorldPosition);
			return false;
		}
		Dispose();
		EnsureRenderer();
		BuildBegin(_targetRigidbody, transform, BuildState.Preparing);
		BuildGrabSet(_grabWorldPosition);
		return false;
	}

	internal void Prewarm(Rigidbody _targetRigidbody)
	{
		if ((bool)_targetRigidbody && (bool)owner && !Preparing && !Prewarming && currentState == State.Hidden && (!(failedPrepareTarget == _targetRigidbody) || !(Time.unscaledTime < prepareRetryTime)))
		{
			Transform transform = _targetRigidbody.transform;
			if ((bool)transform)
			{
				Dispose();
				EnsureRenderer();
				BuildBegin(_targetRigidbody, transform, BuildState.Prewarming);
			}
		}
	}

	private void PrewarmPromote(Vector3 _grabWorldPosition)
	{
		buildState = BuildState.Preparing;
		buildAnchorVersion = owner.CocoonBuildAnchorVersion;
		buildValidationFrame = -1;
		BuildGrabSet(_grabWorldPosition);
	}

	private void PrewarmFinish()
	{
		if ((bool)targetRigidbody && !ColliderWrapCached(targetRigidbody, buildSettings.radius, buildSettings.wrapThicknessScale, buildSettings.wrapPadding))
		{
			ColliderWrapStore(null, default);
		}
		Dispose();
	}

	private void BuildBegin(Rigidbody _targetRigidbody, Transform _actorRoot, BuildState _state)
	{
		targetRigidbody = _targetRigidbody;
		actorRoot = _actorRoot;
		targetPlayerAvatar = TargetPlayerAvatar(_targetRigidbody);
		buildActorScale = actorRoot.lossyScale;
		buildAnchorVersion = owner.CocoonBuildAnchorVersion;
		BuildSettingsCapture();
		base.transform.SetParent(null, worldPositionStays: false);
		ActorTransformApply();
		VisibilityApply();
		buildState = _state;
		buildResult = new BuildResult<bool>();
		buildStack.Push(BuildForTarget());
		buildQueue.Add(this);
	}

	private void BuildGrabSet(Vector3 _grabWorldPosition)
	{
		buildGrabPosition = actorRoot.InverseTransformPoint(_grabWorldPosition);
		buildApproachPosition = actorRoot.InverseTransformPoint(owner.transform.position);
		WrapRandomReset(targetRigidbody, buildGrabPosition);
	}

	internal bool PrepareNewGrab(Rigidbody _targetRigidbody, Vector3 _grabWorldPosition)
	{
		if (currentState != State.Hidden)
		{
			return false;
		}
		if (failedPrepareTarget == _targetRigidbody && Time.unscaledTime < prepareRetryTime)
		{
			return false;
		}
		if (!Preparing && !Prewarming)
		{
			buildState = BuildState.None;
		}
		return Prepare(_targetRigidbody, _grabWorldPosition);
	}

	internal void BeginWrap(float _amount, float _speed)
	{
		if (Preparing)
		{
			targetAmount = Mathf.Clamp01(_amount);
			currentSpeed = Mathf.Max(0.01f, _speed);
			if (targetAmount <= 0f)
			{
				BuildCancel();
				Hide();
			}
			else
			{
				buildState = BuildState.PreparingWrap;
			}
			return;
		}
		if (buildState != BuildState.Ready || !generatedMesh || !meshRenderer || !meshRenderer.sharedMaterial)
		{
			if (currentState == State.Hidden)
			{
				Hide();
			}
			return;
		}
		targetAmount = Mathf.Clamp01(_amount);
		currentSpeed = Mathf.Max(0.01f, _speed);
		if (targetAmount <= 0f)
		{
			Release(owner.unwrapSpeed);
			return;
		}
		bool num = currentState == State.Hidden;
		currentState = ((!(Mathf.Abs(currentAmount - targetAmount) <= 0.0001f)) ? State.Wrapping : State.Wrapped);
		VisibilityApply();
		RefreshProperties();
		UpdateCage(_force: true);
		if (!meshRenderer.enabled)
		{
			meshRenderer.enabled = true;
		}
		LowPassTriggerUpdate(cocoonBounds);
		if (num)
		{
			owner.CocoonAudioIntro(SoundTarget(), SoundPosition());
		}
	}

	internal void Release(float _speed)
	{
		if (Preparing)
		{
			BuildCancel();
		}
		if (currentState != State.Hidden && currentState != State.Releasing)
		{
			if ((bool)owner)
			{
				owner.CocoonAudioOutro(SoundTarget(), SoundPosition());
			}
			currentSpeed = Mathf.Max(0.01f, _speed);
			targetAmount = 0f;
			currentState = State.Releasing;
		}
	}

	internal void ReleaseAndDispose(float _speed)
	{
		disposeWhenHidden = true;
		disposeTimer = Mathf.Clamp(currentAmount / Mathf.Max(0.01f, _speed) + 0.25f, 0.25f, 2.5f);
		if (currentState == State.Hidden)
		{
			DisposeAndDestroy();
			return;
		}
		Release(_speed);
		base.transform.SetParent(null, worldPositionStays: true);
		actorRoot = null;
		targetPlayerAvatar = null;
		LowPassTriggerDisable();
		base.enabled = true;
	}

	internal void Tick(float _deltaTime)
	{
		if (!LifecycleValid())
		{
			DisposeAndDestroy();
			return;
		}
		ActorTransformApply();
		switch (currentState)
		{
		case State.Hidden:
			StateHidden();
			break;
		case State.Wrapping:
			StateWrapping(_deltaTime);
			break;
		case State.Wrapped:
			StateWrapped();
			break;
		case State.Releasing:
			StateReleasing(_deltaTime);
			break;
		}
		VisibilityApply();
		if (currentState != State.Hidden)
		{
			UpdateCage(_force: false);
		}
		if ((bool)owner && (currentState == State.Wrapping || currentState == State.Wrapped))
		{
			owner.CocoonAudioLoopOverride(targetPlayerAvatar);
		}
	}

	internal void Dispose()
	{
		BuildCancel();
		Hide();
		LowPassTriggerDisable();
		if ((bool)meshFilter && meshFilter.sharedMesh == generatedMesh)
		{
			meshFilter.sharedMesh = null;
		}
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
		targetRigidbody = null;
		failedPrepareTarget = null;
		prepareRetryTime = 0f;
		actorRoot = null;
		targetPlayerAvatar = null;
		SampleScratchClear();
		MeshBuildScratchClear();
	}

	private bool LifecycleValid()
	{
		if (!owner || !owner.CocoonOwns(this) || !targetRigidbody || !targetRigidbody.gameObject.activeInHierarchy)
		{
			return false;
		}
		if (disposeWhenHidden)
		{
			return true;
		}
		if (owner.isActiveAndEnabled && (bool)actorRoot)
		{
			return actorRoot.gameObject.activeInHierarchy;
		}
		return false;
	}

	private void DisposeAndDestroy()
	{
		disposeWhenHidden = false;
		SemiTentacle semiTentacle = owner;
		owner = null;
		Hide();
		if ((bool)semiTentacle)
		{
			semiTentacle.CocoonReleaseDisposed(this);
		}
		Dispose();
		if (base.gameObject.activeSelf)
		{
			base.gameObject.SetActive(value: false);
		}
		if (Application.isPlaying)
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
		else
		{
			UnityEngine.Object.DestroyImmediate(base.gameObject);
		}
	}

	private void SampleScratchClear()
	{
		axisSamples.Clear();
		surfaceSamples.Clear();
		meshVertices.Clear();
		movers.Clear();
		moverSortScratch.Clear();
		moverIndices.Clear();
		actorColliders.Clear();
	}

	private void MeshBuildScratchPrepare(int _vertexCapacity, int _triangleCapacity)
	{
		MeshBuildScratchClear();
		if (meshBuildVertices.Capacity < _vertexCapacity)
		{
			meshBuildVertices.Capacity = _vertexCapacity;
		}
		if (meshBuildNormals.Capacity < _vertexCapacity)
		{
			meshBuildNormals.Capacity = _vertexCapacity;
		}
		if (meshBuildTangents.Capacity < _vertexCapacity)
		{
			meshBuildTangents.Capacity = _vertexCapacity;
		}
		if (meshBuildColors.Capacity < _vertexCapacity)
		{
			meshBuildColors.Capacity = _vertexCapacity;
		}
		if (meshBuildUV.Capacity < _vertexCapacity)
		{
			meshBuildUV.Capacity = _vertexCapacity;
		}
		if (meshBuildCenterlines.Capacity < _vertexCapacity)
		{
			meshBuildCenterlines.Capacity = _vertexCapacity;
		}
		if (meshBuildBoneIndices.Capacity < _vertexCapacity)
		{
			meshBuildBoneIndices.Capacity = _vertexCapacity;
		}
		if (meshBuildBoneWeights.Capacity < _vertexCapacity)
		{
			meshBuildBoneWeights.Capacity = _vertexCapacity;
		}
		if (meshBuildTriangles.Capacity < _triangleCapacity)
		{
			meshBuildTriangles.Capacity = _triangleCapacity;
		}
	}

	private void MeshBuildScratchClear()
	{
		meshBuildVertices.Clear();
		meshBuildNormals.Clear();
		meshBuildTangents.Clear();
		meshBuildColors.Clear();
		meshBuildUV.Clear();
		meshBuildCenterlines.Clear();
		meshBuildBoneIndices.Clear();
		meshBuildBoneWeights.Clear();
		meshBuildTriangles.Clear();
		branchCenters.Clear();
		branchOutwards.Clear();
		branchThicknessScales.Clear();
		branchAmounts.Clear();
	}

	private void StateHidden()
	{
		RendererHide();
	}

	private Vector3 SoundPosition()
	{
		if ((bool)actorRoot)
		{
			return actorRoot.TransformPoint(cocoonBounds.center);
		}
		if ((bool)targetRigidbody)
		{
			return targetRigidbody.worldCenterOfMass;
		}
		if (!owner)
		{
			return base.transform.position;
		}
		return owner.transform.position;
	}

	private Transform SoundTarget()
	{
		if ((bool)actorRoot)
		{
			return actorRoot;
		}
		if ((bool)targetRigidbody)
		{
			return targetRigidbody.transform;
		}
		if (!owner)
		{
			return base.transform;
		}
		return owner.transform;
	}

	private void StateWrapping(float _deltaTime)
	{
		currentAmount = Mathf.MoveTowards(currentAmount, targetAmount, currentSpeed * _deltaTime);
		if (Mathf.Abs(currentAmount - targetAmount) <= 0.0001f)
		{
			currentState = State.Wrapped;
		}
	}

	private void StateWrapped()
	{
	}

	private void StateReleasing(float _deltaTime)
	{
		currentAmount = Mathf.MoveTowards(currentAmount, 0f, currentSpeed * _deltaTime);
		if (!(currentAmount > 0f))
		{
			Hide();
		}
	}

	private void Hide()
	{
		currentAmount = 0f;
		targetAmount = 0f;
		currentState = State.Hidden;
		RendererHide();
		LowPassTriggerDisable();
	}

	private void RendererHide()
	{
		if ((bool)meshRenderer)
		{
			if (meshRenderer.enabled)
			{
				meshRenderer.enabled = false;
			}
			if (meshRenderer.shadowCastingMode != ShadowCastingMode.Off)
			{
				meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
			}
		}
	}

	private void EnsureRenderer()
	{
		if (!meshFilter)
		{
			meshFilter = GetComponent<MeshFilter>();
		}
		if (!meshFilter)
		{
			meshFilter = base.gameObject.AddComponent<MeshFilter>();
		}
		if (!meshRenderer)
		{
			meshRenderer = GetComponent<MeshRenderer>();
		}
		if (!meshRenderer)
		{
			meshRenderer = base.gameObject.AddComponent<MeshRenderer>();
		}
		meshRenderer.sharedMaterial = SharedMaterial();
		VisibilityApply();
		if (currentState == State.Hidden)
		{
			RendererHide();
		}
		meshRenderer.receiveShadows = !owner || owner.receiveShadows;
		if (propertyBlock == null)
		{
			propertyBlock = new MaterialPropertyBlock();
		}
	}

	private void LowPassTriggerEnsure()
	{
		if (!lowPassTriggerObject || !lowPassTriggerCollider)
		{
			lowPassTriggerObject = new GameObject("Cocoon Low Pass Trigger");
			lowPassTriggerObject.SetActive(value: false);
			lowPassTriggerObject.transform.SetParent(base.transform, worldPositionStays: false);
			lowPassTriggerCollider = lowPassTriggerObject.AddComponent<BoxCollider>();
			lowPassTriggerObject.AddComponent<LowPassTrigger>();
		}
	}

	private void LowPassTriggerUpdate(Bounds _bounds)
	{
		if (!targetPlayerAvatar || currentState == State.Hidden)
		{
			LowPassTriggerDisable();
			return;
		}
		LowPassTriggerEnsure();
		float num = (owner ? Mathf.Max(0f, owner.wrapLowPassPadding) : 0.08f);
		lowPassTriggerCollider.center = _bounds.center;
		lowPassTriggerCollider.size = _bounds.size + Vector3.one * (num * 2f);
		if (!lowPassTriggerObject.activeSelf)
		{
			lowPassTriggerObject.SetActive(value: true);
		}
	}

	private void LowPassTriggerDisable()
	{
		if ((bool)lowPassTriggerObject && lowPassTriggerObject.activeSelf)
		{
			lowPassTriggerObject.SetActive(value: false);
		}
	}

	private Material SharedMaterial()
	{
		if ((bool)sharedMaterial)
		{
			return sharedMaterial;
		}
		Shader shader = Resources.Load<Shader>("SemiTentacle Cocoon");
		if (!shader)
		{
			shader = Shader.Find("Semiwork/SemiTentacle Cocoon");
		}
		if (!shader || !shader.isSupported || shader.name == "Hidden/InternalErrorShader")
		{
			return null;
		}
		sharedMaterial = new Material(shader)
		{
			name = "SemiTentacle Cocoon Runtime",
			hideFlags = HideFlags.HideAndDontSave
		};
		return sharedMaterial;
	}

	private IEnumerator BuildForTarget()
	{
		buildActorPosition = actorRoot.position;
		buildActorRotation = actorRoot.rotation;
		buildActorLocalToWorld = actorRoot.localToWorldMatrix;
		buildOwnerScale = owner.transform.lossyScale;
		if (!SurfaceSamples(targetRigidbody, actorRoot, out var _bounds))
		{
			yield break;
		}
		bindBounds = _bounds;
		GatherCocoonBones();
		if (Prewarming && !colliderProfileEnabled)
		{
			yield break;
		}
		yield return null;
		BuildResult<Bounds> _boundsResult = new BuildResult<Bounds>();
		ColliderShape[] _actorShapes = (colliderProfileEnabled ? ColliderActorShapes() : null);
		if (!ColliderWrapRestore(_actorShapes, _boundsResult))
		{
			yield return buildThreadYield;
			yield return WrapSpaceBuild(_bounds, _boundsResult);
			yield return BuildSurfaceProfile(_boundsResult.value);
			yield return buildMainYield;
			if (_actorShapes != null)
			{
				ColliderWrapStore(_actorShapes, _boundsResult.value);
			}
		}
		if (!Prewarming)
		{
			buildGrabPosition = actorRoot.InverseTransformPoint(owner.CocoonBuildGrabPosition);
			buildApproachPosition = actorRoot.InverseTransformPoint(owner.transform.position);
			Vector3 _grabLocalPosition = ActorToWrapPoint(buildGrabPosition);
			Vector3 _approachLocalPosition = ActorToWrapPoint(buildApproachPosition);
			yield return buildThreadYield;
			yield return BuildMesh(_boundsResult.value, _grabLocalPosition, _approachLocalPosition, buildResult);
		}
	}

	private void ActorTransformApply()
	{
		if ((bool)actorRoot)
		{
			Vector3 position = actorRoot.position;
			Quaternion rotation = actorRoot.rotation;
			Vector3 lossyScale = actorRoot.lossyScale;
			if (!base.transform.position.Equals(position))
			{
				base.transform.position = position;
			}
			if (!base.transform.rotation.Equals(rotation))
			{
				base.transform.rotation = rotation;
			}
			if (!base.transform.localScale.Equals(lossyScale))
			{
				base.transform.localScale = lossyScale;
			}
		}
	}

	private PlayerAvatar TargetPlayerAvatar(Rigidbody _targetRigidbody)
	{
		PlayerTumble component = _targetRigidbody.GetComponent<PlayerTumble>();
		if ((bool)component && (bool)component.playerAvatar)
		{
			return component.playerAvatar;
		}
		PlayerAvatar component2 = _targetRigidbody.GetComponent<PlayerAvatar>();
		if ((bool)component2)
		{
			return component2;
		}
		PlayerController component3 = _targetRigidbody.GetComponent<PlayerController>();
		if ((bool)component3 && (bool)component3.playerAvatarScript)
		{
			return component3.playerAvatarScript;
		}
		return null;
	}

	private void VisibilityApply()
	{
		if (!meshRenderer)
		{
			return;
		}
		int num = (actorRoot ? actorRoot.gameObject.layer : base.gameObject.layer);
		bool flag = currentState != State.Hidden && currentAmount > 0.0001f;
		ShadowCastingMode shadowCastingMode = ShadowCastingMode.Off;
		if (flag)
		{
			shadowCastingMode = ((!owner) ? ShadowCastingMode.On : owner.shadowCasting);
		}
		if ((bool)targetPlayerAvatar && targetPlayerAvatar.isLocal && (bool)targetPlayerAvatar.playerAvatarVisuals)
		{
			if (playerVisualsLocalLayer == int.MinValue)
			{
				playerVisualsLocalLayer = LayerMask.NameToLayer("PlayerVisualsLocal");
			}
			if (playerVisualsLocalLayer >= 0)
			{
				num = playerVisualsLocalLayer;
			}
			if (flag)
			{
				shadowCastingMode = targetPlayerAvatar.playerAvatarVisuals.localVisibility;
			}
		}
		if (base.gameObject.layer != num)
		{
			base.gameObject.layer = num;
		}
		if (meshRenderer.shadowCastingMode != shadowCastingMode)
		{
			meshRenderer.shadowCastingMode = shadowCastingMode;
		}
	}

	private bool SurfaceSamples(Rigidbody _targetRigidbody, Transform _actorRoot, out Bounds _bounds)
	{
		surfaceSamples.Clear();
		movers.Clear();
		moverIndices.Clear();
		meshVertices.Clear();
		float sampleSpacing = Mathf.Max(0.005f, buildSettings.radius * Mathf.Max(0.1f, buildSettings.wrapThicknessScale)) * 2f;
		ColliderShapesCollect(_targetRigidbody, _actorRoot, sampleSpacing);
		if (surfaceSamples.Count == 0)
		{
			ColliderSurfaceSamples(_targetRigidbody, _actorRoot, sampleSpacing);
		}
		_bounds = default;
		bool flag = false;
		foreach (Vector3 surfaceSample in surfaceSamples)
		{
			if (!flag)
			{
				_bounds = new Bounds(surfaceSample, Vector3.zero);
				flag = true;
			}
			else
			{
				_bounds.Encapsulate(surfaceSample);
			}
		}
		if (!flag)
		{
			return false;
		}
		float num = Mathf.Max(0.05f, buildSettings.radius * 4f);
		Vector3 size = _bounds.size;
		size.x = Mathf.Max(num, size.x);
		size.y = Mathf.Max(num, size.y);
		size.z = Mathf.Max(num, size.z);
		_bounds.size = size;
		return true;
	}

	private int MoverIndex(Transform _transform)
	{
		if (moverIndices.TryGetValue(_transform, out var value))
		{
			return value;
		}
		value = movers.Count;
		movers.Add(new CocoonMover
		{
			transform = _transform,
			boneIndex = -1
		});
		moverIndices.Add(_transform, value);
		return value;
	}

	private void AddSample(Vector3 _position, int _moverIndex)
	{
		if (Finite(_position))
		{
			surfaceSamples.Add(_position);
			CocoonMover cocoonMover = movers[_moverIndex];
			if (cocoonMover.sampleCount == 0)
			{
				cocoonMover.bounds = new Bounds(_position, Vector3.zero);
			}
			else
			{
				cocoonMover.bounds.Encapsulate(_position);
			}
			cocoonMover.sampleCount++;
		}
	}

	private void ColliderSurfaceSamples(Rigidbody _targetRigidbody, Transform _actorRoot, float _sampleSpacing)
	{
		actorColliders.Clear();
		_actorRoot.GetComponentsInChildren(includeInactive: true, actorColliders);
		Matrix4x4 worldToLocalMatrix = _actorRoot.worldToLocalMatrix;
		foreach (Collider actorCollider in actorColliders)
		{
			if ((bool)actorCollider && actorCollider.enabled && actorCollider.gameObject.activeInHierarchy && !actorCollider.isTrigger && !(actorCollider.attachedRigidbody != _targetRigidbody))
			{
				AddColliderSamples(actorCollider, worldToLocalMatrix, _sampleSpacing);
			}
		}
	}

	private void AddColliderSamples(Collider _collider, Matrix4x4 _worldToActor, float _sampleSpacing)
	{
		int moverIndex = MoverIndex(_collider.transform);
		Matrix4x4 localToActor = _worldToActor * _collider.transform.localToWorldMatrix;
		if (_collider is BoxCollider boxCollider)
		{
			AddBoxEdgeSamples(new Bounds(boxCollider.center, boxCollider.size), localToActor, moverIndex, _sampleSpacing);
		}
		else if (_collider is SphereCollider sphereCollider)
		{
			AddSphereSamples(sphereCollider.center, sphereCollider.radius, localToActor, moverIndex, _sampleSpacing);
		}
		else if (_collider is CapsuleCollider capsule)
		{
			AddCapsuleSamples(capsule, localToActor, moverIndex, _sampleSpacing);
		}
		else if (_collider is MeshCollider meshCollider && (bool)meshCollider.sharedMesh)
		{
			if (!meshCollider.sharedMesh.isReadable || !AddMeshSamples(meshCollider.sharedMesh, localToActor, moverIndex))
			{
				AddBoxEdgeSamples(meshCollider.sharedMesh.bounds, localToActor, moverIndex, _sampleSpacing);
			}
		}
		else
		{
			AddWorldBoundsSamples(_collider.bounds, _worldToActor, moverIndex);
		}
	}

	private void AddBoxEdgeSamples(Bounds _localBounds, Matrix4x4 _localToActor, int _moverIndex, float _sampleSpacing)
	{
		Vector3 min = _localBounds.min;
		Vector3 max = _localBounds.max;
		for (int i = 0; i < 3; i++)
		{
			for (int j = 0; j < 4; j++)
			{
				Vector3 point = min;
				Vector3 point2 = min;
				point2[i] = max[i];
				int index = (i + 1) % 3;
				int index2 = (i + 2) % 3;
				if ((j & 1) != 0)
				{
					point[index] = max[index];
					point2[index] = max[index];
				}
				if ((j & 2) != 0)
				{
					point[index2] = max[index2];
					point2[index2] = max[index2];
				}
				Vector3 vector = _localToActor.MultiplyPoint3x4(point);
				Vector3 vector2 = _localToActor.MultiplyPoint3x4(point2);
				int num = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(vector, vector2) / Mathf.Max(0.01f, _sampleSpacing)) + 1, 2, 48);
				for (int k = 0; k < num; k++)
				{
					AddSample(Vector3.Lerp(vector, vector2, (float)k / (float)(num - 1)), _moverIndex);
				}
			}
		}
	}

	private void AddSphereSamples(Vector3 _center, float _radius, Matrix4x4 _localToActor, int _moverIndex, float _sampleSpacing)
	{
		int num = Mathf.Clamp(Mathf.CeilToInt(_radius * MathF.PI / Mathf.Max(0.01f, _sampleSpacing)), 3, 12);
		for (int i = 0; i <= num; i++)
		{
			float f = ((float)i / (float)num - 0.5f) * MathF.PI;
			float num2 = Mathf.Cos(f) * _radius;
			float y = Mathf.Sin(f) * _radius;
			int num3 = Mathf.Clamp(Mathf.CeilToInt(num2 * MathF.PI * 2f / Mathf.Max(0.01f, _sampleSpacing)), 1, 24);
			for (int j = 0; j < num3; j++)
			{
				float f2 = (float)j / (float)num3 * MathF.PI * 2f;
				Vector3 point = _center + new Vector3(Mathf.Cos(f2) * num2, y, Mathf.Sin(f2) * num2);
				AddSample(_localToActor.MultiplyPoint3x4(point), _moverIndex);
			}
		}
	}

	private void AddCapsuleSamples(CapsuleCollider _capsule, Matrix4x4 _localToActor, int _moverIndex, float _sampleSpacing)
	{
		Vector3 vector = Vector3.up;
		Vector3 vector2 = Vector3.right;
		Vector3 vector3 = Vector3.forward;
		if (_capsule.direction == 0)
		{
			vector = Vector3.right;
			vector2 = Vector3.up;
		}
		else if (_capsule.direction == 2)
		{
			vector = Vector3.forward;
			vector3 = Vector3.up;
		}
		float num = Mathf.Max(0f, _capsule.height * 0.5f - _capsule.radius);
		AddSphereSamples(_capsule.center + vector * num, _capsule.radius, _localToActor, _moverIndex, _sampleSpacing);
		if (num <= 0.0001f)
		{
			return;
		}
		AddSphereSamples(_capsule.center - vector * num, _capsule.radius, _localToActor, _moverIndex, _sampleSpacing);
		int num2 = Mathf.Clamp(Mathf.CeilToInt(num * 2f / Mathf.Max(0.01f, _sampleSpacing)), 1, 12);
		int num3 = Mathf.Clamp(Mathf.CeilToInt(_capsule.radius * MathF.PI * 2f / Mathf.Max(0.01f, _sampleSpacing)), 4, 24);
		for (int i = 0; i <= num2; i++)
		{
			float num4 = Mathf.Lerp(0f - num, num, (float)i / (float)num2);
			for (int j = 0; j < num3; j++)
			{
				float f = (float)j / (float)num3 * MathF.PI * 2f;
				Vector3 point = _capsule.center + vector * num4 + (vector2 * Mathf.Cos(f) + vector3 * Mathf.Sin(f)) * _capsule.radius;
				AddSample(_localToActor.MultiplyPoint3x4(point), _moverIndex);
			}
		}
	}

	private void AddWorldBoundsSamples(Bounds _bounds, Matrix4x4 _worldToActor, int _moverIndex)
	{
		Vector3 min = _bounds.min;
		Vector3 max = _bounds.max;
		for (int i = 0; i < 2; i++)
		{
			for (int j = 0; j < 2; j++)
			{
				for (int k = 0; k < 2; k++)
				{
					Vector3 point = new Vector3((i == 0) ? min.x : max.x, (j == 0) ? min.y : max.y, (k == 0) ? min.z : max.z);
					AddSample(_worldToActor.MultiplyPoint3x4(point), _moverIndex);
				}
			}
		}
	}

	private IEnumerator WrapSpaceBuild(Bounds _actorBounds, BuildResult<Bounds> _result)
	{
		actorToWrapMetric = (colliderProfileEnabled ? (Matrix4x4.TRS(buildActorPosition, buildActorRotation, Vector3.one).inverse * buildActorLocalToWorld) : Matrix4x4.identity);
		wrapMetricToActor = actorToWrapMetric.inverse;
		for (int _index = 0; _index < surfaceSamples.Count; _index++)
		{
			surfaceSamples[_index] = actorToWrapMetric.MultiplyPoint3x4(surfaceSamples[_index]);
			if ((_index & 0x3F) == 63)
			{
				yield return null;
			}
		}
		wrapOrigin = Vector3.zero;
		for (int _index = 0; _index < surfaceSamples.Count; _index++)
		{
			wrapOrigin += surfaceSamples[_index];
			if ((_index & 0x3F) == 63)
			{
				yield return null;
			}
		}
		if (surfaceSamples.Count > 0)
		{
			wrapOrigin /= (float)surfaceSamples.Count;
		}
		else
		{
			wrapOrigin = _actorBounds.center;
		}
		BuildResult<Vector3[]> _axesResult = new BuildResult<Vector3[]>();
		yield return WrapAxes(_axesResult);
		Vector3 upwards = _axesResult.value[1];
		Vector3 forward = _axesResult.value[2];
		wrapRotation = Quaternion.LookRotation(forward, upwards);
		wrapInverseRotation = Quaternion.Inverse(wrapRotation);
		Bounds _wrapBounds = default;
		bool _boundsSet = false;
		for (int _index = 0; _index < surfaceSamples.Count; _index++)
		{
			Vector3 vector = wrapInverseRotation * (surfaceSamples[_index] - wrapOrigin);
			surfaceSamples[_index] = vector;
			if (!_boundsSet)
			{
				_wrapBounds = new Bounds(vector, Vector3.zero);
				_boundsSet = true;
			}
			else
			{
				_wrapBounds.Encapsulate(vector);
			}
			if ((_index & 0x3F) == 63)
			{
				yield return null;
			}
		}
		if (!_boundsSet)
		{
			_wrapBounds = new Bounds(Vector3.zero, _actorBounds.size);
		}
		float num = Mathf.Max(0.05f, buildSettings.radius * 4f);
		Vector3 size = _wrapBounds.size;
		size.x = Mathf.Max(num, size.x);
		size.y = Mathf.Max(num, size.y);
		size.z = Mathf.Max(num, size.z);
		_wrapBounds.size = size;
		if (colliderProfileEnabled)
		{
			yield return ColliderShapesToWrap(_result);
		}
		else
		{
			_result.value = _wrapBounds;
		}
	}

	private IEnumerator WrapAxes(BuildResult<Vector3[]> _result)
	{
		axisSamples.Clear();
		if (axisSamples.Capacity < surfaceSamples.Count)
		{
			axisSamples.Capacity = surfaceSamples.Count;
		}
		float _xx = 0f;
		float _xy = 0f;
		float _xz = 0f;
		float _yy = 0f;
		float _yz = 0f;
		float _zz = 0f;
		for (int _index = 0; _index < surfaceSamples.Count; _index++)
		{
			Vector3 item = surfaceSamples[_index] - wrapOrigin;
			axisSamples.Add(item);
			_xx += item.x * item.x;
			_xy += item.x * item.y;
			_xz += item.x * item.z;
			_yy += item.y * item.y;
			_yz += item.y * item.z;
			_zz += item.z * item.z;
			if ((_index & 0x3F) == 63)
			{
				yield return null;
			}
		}
		PrincipalAxes(_xx, _xy, _xz, _yy, _yz, _zz, out var _axisX, out var _axisY, out var _axisZ);
		Vector3[] array = new Vector3[6]
		{
			Vector3.up,
			Vector3.right,
			Vector3.forward,
			_axisX,
			_axisY,
			_axisZ
		};
		float _bestScore = float.MaxValue;
		float _bestArea = float.MaxValue;
		float _bestLength = 0f;
		Vector3 _wrapX = Vector3.right;
		Vector3 _wrapY = Vector3.up;
		BuildResult<Vector3> _measureResult = new BuildResult<Vector3>();
		Vector3[] array2 = array;
		foreach (Vector3 direction in array2)
		{
			Vector3 _axis = DirectionStable(direction);
			if (_axis.sqrMagnitude <= 0.0001f)
			{
				continue;
			}
			Vector3 _baseX = Vector3.ProjectOnPlane(Vector3.right, _axis).normalized;
			if (_baseX.sqrMagnitude <= 0.0001f)
			{
				_baseX = Vector3.ProjectOnPlane(Vector3.forward, _axis).normalized;
			}
			if (_baseX.sqrMagnitude <= 0.0001f)
			{
				continue;
			}
			for (int _rotationIndex = 0; _rotationIndex < 12; _rotationIndex++)
			{
				Vector3 _x = Quaternion.AngleAxis((float)_rotationIndex * 15f, _axis) * _baseX;
				Vector3 normalized = Vector3.Cross(_x, _axis).normalized;
				yield return WrapAxisMeasure(_x, _axis, normalized, _measureResult);
				float _score = _measureResult.value.x;
				float _area = _measureResult.value.y;
				float _length = _measureResult.value.z;
				yield return null;
				if (!(_score > _bestScore + 0.0001f) && (!(Mathf.Abs(_score - _bestScore) <= 0.0001f) || !(_area > _bestArea + 0.0001f)) && (!(Mathf.Abs(_score - _bestScore) <= 0.0001f) || !(Mathf.Abs(_area - _bestArea) <= 0.0001f) || !(_length <= _bestLength)))
				{
					_bestScore = _score;
					_bestArea = _area;
					_bestLength = _length;
					_wrapX = _x;
					_wrapY = _axis;
				}
			}
		}
		_wrapX = DirectionStable(_wrapX);
		Vector3 normalized2 = Vector3.Cross(_wrapX, _wrapY).normalized;
		_wrapX = Vector3.Cross(_wrapY, normalized2).normalized;
		_result.value = new Vector3[3] { _wrapX, _wrapY, normalized2 };
	}

	private IEnumerator WrapAxisMeasure(Vector3 _x, Vector3 _y, Vector3 _z, BuildResult<Vector3> _result)
	{
		float _minimumX = float.MaxValue;
		float _maximumX = float.MinValue;
		float _minimumY = float.MaxValue;
		float _maximumY = float.MinValue;
		float _minimumZ = float.MaxValue;
		float _maximumZ = float.MinValue;
		for (int _index = 0; _index < axisSamples.Count; _index++)
		{
			Vector3 lhs = axisSamples[_index];
			float num = Vector3.Dot(lhs, _x);
			float num2 = Vector3.Dot(lhs, _y);
			float num3 = Vector3.Dot(lhs, _z);
			_minimumX = ((_minimumX < num) ? _minimumX : num);
			_maximumX = ((_maximumX > num) ? _maximumX : num);
			_minimumY = ((_minimumY < num2) ? _minimumY : num2);
			_maximumY = ((_maximumY > num2) ? _maximumY : num2);
			_minimumZ = ((_minimumZ < num3) ? _minimumZ : num3);
			_maximumZ = ((_maximumZ > num3) ? _maximumZ : num3);
			if ((_index & 0x3F) == 63)
			{
				yield return null;
			}
		}
		float num4 = Mathf.Max(0f, _maximumX - _minimumX);
		float num5 = Mathf.Max(0f, _maximumZ - _minimumZ);
		_result.value = new Vector3(num4 + num5, num4 * num5, Mathf.Max(0f, _maximumY - _minimumY));
	}

	private void PrincipalAxes(float _xx, float _xy, float _xz, float _yy, float _yz, float _zz, out Vector3 _axisX, out Vector3 _axisY, out Vector3 _axisZ)
	{
		float[,] array = new float[3, 3]
		{
			{ _xx, _xy, _xz },
			{ _xy, _yy, _yz },
			{ _xz, _yz, _zz }
		};
		float[,] array2 = new float[3, 3]
		{
			{ 1f, 0f, 0f },
			{ 0f, 1f, 0f },
			{ 0f, 0f, 1f }
		};
		for (int i = 0; i < 12; i++)
		{
			int num = 0;
			int num2 = 1;
			float num3 = Mathf.Abs(array[0, 1]);
			if (Mathf.Abs(array[0, 2]) > num3)
			{
				num = 0;
				num2 = 2;
				num3 = Mathf.Abs(array[0, 2]);
			}
			if (Mathf.Abs(array[1, 2]) > num3)
			{
				num = 1;
				num2 = 2;
				num3 = Mathf.Abs(array[1, 2]);
			}
			if (num3 <= 1E-06f)
			{
				break;
			}
			float f = 0.5f * Mathf.Atan2(2f * array[num, num2], array[num2, num2] - array[num, num]);
			float num4 = Mathf.Cos(f);
			float num5 = Mathf.Sin(f);
			float num6 = array[num, num];
			float num7 = array[num2, num2];
			float num8 = array[num, num2];
			for (int j = 0; j < 3; j++)
			{
				if (j != num && j != num2)
				{
					float num9 = array[j, num];
					float num10 = array[j, num2];
					array[j, num] = num4 * num9 - num5 * num10;
					array[num, j] = array[j, num];
					array[j, num2] = num5 * num9 + num4 * num10;
					array[num2, j] = array[j, num2];
				}
			}
			array[num, num] = num4 * num4 * num6 - 2f * num5 * num4 * num8 + num5 * num5 * num7;
			array[num2, num2] = num5 * num5 * num6 + 2f * num5 * num4 * num8 + num4 * num4 * num7;
			array[num, num2] = 0f;
			array[num2, num] = 0f;
			for (int k = 0; k < 3; k++)
			{
				float num11 = array2[k, num];
				float num12 = array2[k, num2];
				array2[k, num] = num4 * num11 - num5 * num12;
				array2[k, num2] = num5 * num11 + num4 * num12;
			}
		}
		_axisX = new Vector3(array2[0, 0], array2[1, 0], array2[2, 0]).normalized;
		_axisY = new Vector3(array2[0, 1], array2[1, 1], array2[2, 1]).normalized;
		_axisZ = new Vector3(array2[0, 2], array2[1, 2], array2[2, 2]).normalized;
	}

	private Vector3 DirectionStable(Vector3 _direction)
	{
		if (_direction.sqrMagnitude <= 0.0001f)
		{
			return Vector3.zero;
		}
		_direction.Normalize();
		float num = Mathf.Abs(_direction.x);
		float num2 = Mathf.Abs(_direction.y);
		float num3 = Mathf.Abs(_direction.z);
		if (num >= num2 && num >= num3 && _direction.x < 0f)
		{
			_direction = -_direction;
		}
		else if (num2 >= num3 && _direction.y < 0f)
		{
			_direction = -_direction;
		}
		else if (_direction.z < 0f)
		{
			_direction = -_direction;
		}
		return _direction;
	}

	private Vector3 ActorToWrapPoint(Vector3 _point)
	{
		return wrapInverseRotation * (actorToWrapMetric.MultiplyPoint3x4(_point) - wrapOrigin);
	}

	private Vector3 WrapToActorPoint(Vector3 _point)
	{
		return wrapMetricToActor.MultiplyPoint3x4(wrapOrigin + wrapRotation * _point);
	}

	private Vector3 WrapToActorVector(Vector3 _vector)
	{
		return wrapMetricToActor.MultiplyVector(wrapRotation * _vector);
	}

	private void WrapRandomReset(Rigidbody _targetRigidbody, Vector3 _grabPosition)
	{
		wrapRandomState = (uint)(_targetRigidbody.GetInstanceID() * 73856093);
		wrapRandomState ^= (uint)(Time.frameCount * 19349663);
		wrapRandomState ^= (uint)(Mathf.RoundToInt(_grabPosition.x * 1000f) * 83492791);
		wrapRandomState ^= (uint)(Mathf.RoundToInt(_grabPosition.y * 1000f) * 297121507);
		wrapRandomState ^= (uint)(Mathf.RoundToInt(_grabPosition.z * 1000f) * 433494437);
		if (wrapRandomState == 0)
		{
			wrapRandomState = 2463534242u;
		}
	}

	private float WrapRandomValue()
	{
		wrapRandomState ^= wrapRandomState << 13;
		wrapRandomState ^= wrapRandomState >> 17;
		wrapRandomState ^= wrapRandomState << 5;
		return (float)(wrapRandomState & 0xFFFFFF) / 16777215f;
	}

	private float WrapRandomRange(float _minimum, float _maximum)
	{
		return Mathf.Lerp(_minimum, _maximum, WrapRandomValue());
	}

	private bool AddMeshSamples(Mesh _mesh, Matrix4x4 _localToActor, int _moverIndex)
	{
		if (!_mesh || !_mesh.isReadable || _mesh.vertexCount <= 0)
		{
			return false;
		}
		meshVertices.Clear();
		_mesh.GetVertices(meshVertices);
		bool result = false;
		int num = Mathf.Max(1, Mathf.CeilToInt((float)meshVertices.Count / 512f));
		for (int i = 0; i < meshVertices.Count; i += num)
		{
			Vector3 vector = _localToActor.MultiplyPoint3x4(meshVertices[i]);
			if (Finite(vector))
			{
				AddSample(vector, _moverIndex);
				result = true;
			}
		}
		return result;
	}

	private bool ColliderShapesCollect(Rigidbody _targetRigidbody, Transform _actorRoot, float _sampleSpacing)
	{
		colliderShapes.Clear();
		colliderContours.Clear();
		colliderProfileEnabled = false;
		if (!buildSettings.wrapColliderShapes)
		{
			return false;
		}
		actorColliders.Clear();
		_actorRoot.GetComponentsInChildren(includeInactive: true, actorColliders);
		Matrix4x4 worldToLocalMatrix = _actorRoot.worldToLocalMatrix;
		foreach (Collider actorCollider in actorColliders)
		{
			if (!actorCollider || !actorCollider.enabled || !actorCollider.gameObject.activeInHierarchy || actorCollider.isTrigger || actorCollider.attachedRigidbody != _targetRigidbody)
			{
				continue;
			}
			Transform transform = actorCollider.transform;
			Vector3 lossyScale = transform.lossyScale;
			lossyScale = new Vector3(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z));
			Quaternion rotation = transform.rotation;
			ColliderShape colliderShape = new ColliderShape
			{
				axisX = rotation * Vector3.right,
				axisY = rotation * Vector3.up,
				axisZ = rotation * Vector3.forward
			};
			if (actorCollider is SphereCollider sphereCollider)
			{
				colliderShape.kind = 1;
				colliderShape.center = transform.TransformPoint(sphereCollider.center);
				colliderShape.radius = sphereCollider.radius * Mathf.Max(lossyScale.x, Mathf.Max(lossyScale.y, lossyScale.z));
			}
			else if (actorCollider is CapsuleCollider capsuleCollider)
			{
				colliderShape.kind = 2;
				colliderShape.center = transform.TransformPoint(capsuleCollider.center);
				int direction = capsuleCollider.direction;
				Vector3 zero = Vector3.zero;
				zero[direction] = 1f;
				colliderShape.axisY = rotation * zero;
				zero = Vector3.zero;
				zero[(direction + 1) % 3] = 1f;
				colliderShape.axisX = rotation * zero;
				colliderShape.radius = capsuleCollider.radius * Mathf.Max(lossyScale[(direction + 1) % 3], lossyScale[(direction + 2) % 3]);
				colliderShape.halfLength = Mathf.Max(0f, capsuleCollider.height * lossyScale[direction] * 0.5f - colliderShape.radius);
			}
			else if (actorCollider is BoxCollider boxCollider)
			{
				colliderShape.center = transform.TransformPoint(boxCollider.center);
				colliderShape.extents = Vector3.Scale(boxCollider.size * 0.5f, lossyScale);
			}
			else if (actorCollider is MeshCollider meshCollider && (bool)meshCollider.sharedMesh)
			{
				Bounds bounds = meshCollider.sharedMesh.bounds;
				colliderShape.center = transform.TransformPoint(bounds.center);
				colliderShape.extents = Vector3.Scale(bounds.extents, lossyScale);
			}
			else
			{
				Bounds bounds2 = actorCollider.bounds;
				colliderShape.center = bounds2.center;
				colliderShape.extents = bounds2.extents;
				colliderShape.axisX = Vector3.right;
				colliderShape.axisY = Vector3.up;
				colliderShape.axisZ = Vector3.forward;
			}
			colliderShapes.Add(colliderShape);
			int moverIndex = MoverIndex(transform);
			for (int i = -1; i <= 1; i++)
			{
				for (int j = -1; j <= 1; j++)
				{
					for (int k = -1; k <= 1; k++)
					{
						if (i != 0 || j != 0 || k != 0)
						{
							Vector3 point = ColliderShapeSupportPoint(colliderShape, new Vector3(i, j, k));
							AddSample(worldToLocalMatrix.MultiplyPoint3x4(point), moverIndex);
						}
					}
				}
			}
		}
		colliderProfileEnabled = colliderShapes.Count > 0;
		return colliderProfileEnabled;
	}

	private Vector3 ColliderShapeSupportPoint(ColliderShape _shape, Vector3 _direction)
	{
		if (_shape.kind != 0)
		{
			float num = ((Vector3.Dot(_shape.axisY, _direction) >= 0f) ? _shape.halfLength : (0f - _shape.halfLength));
			return _shape.center + _shape.axisY * num + _direction.normalized * _shape.radius;
		}
		return _shape.center + _shape.axisX * ((Vector3.Dot(_shape.axisX, _direction) >= 0f) ? _shape.extents.x : (0f - _shape.extents.x)) + _shape.axisY * ((Vector3.Dot(_shape.axisY, _direction) >= 0f) ? _shape.extents.y : (0f - _shape.extents.y)) + _shape.axisZ * ((Vector3.Dot(_shape.axisZ, _direction) >= 0f) ? _shape.extents.z : (0f - _shape.extents.z));
	}

	private IEnumerator ColliderShapesToWrap(BuildResult<Bounds> _result)
	{
		Vector3 _origin = buildActorPosition + buildActorRotation * wrapOrigin;
		Quaternion _inverse = Quaternion.Inverse(buildActorRotation * wrapRotation);
		Bounds _bounds = default;
		for (int _index = 0; _index < colliderShapes.Count; _index++)
		{
			ColliderShape colliderShape = colliderShapes[_index];
			colliderShape.center = _inverse * (colliderShape.center - _origin);
			colliderShape.axisX = _inverse * colliderShape.axisX;
			colliderShape.axisY = _inverse * colliderShape.axisY;
			colliderShape.axisZ = _inverse * colliderShape.axisZ;
			Vector3 vector = new Vector3(ColliderShapeSupportPoint(colliderShape, Vector3.left).x, ColliderShapeSupportPoint(colliderShape, Vector3.down).y, ColliderShapeSupportPoint(colliderShape, Vector3.back).z);
			Vector3 vector2 = new Vector3(ColliderShapeSupportPoint(colliderShape, Vector3.right).x, ColliderShapeSupportPoint(colliderShape, Vector3.up).y, ColliderShapeSupportPoint(colliderShape, Vector3.forward).z);
			colliderShape.minY = vector.y;
			colliderShape.maxY = vector2.y;
			if (_index == 0)
			{
				_bounds = new Bounds((vector + vector2) * 0.5f, vector2 - vector);
			}
			else
			{
				_bounds.Encapsulate(vector);
				_bounds.Encapsulate(vector2);
			}
			if ((_index & 0xF) == 15)
			{
				yield return null;
			}
		}
		_result.value = _bounds;
	}

	private float ColliderShapeReach(ColliderShape _shape)
	{
		if (_shape.reach < 0f)
		{
			_shape.reach = ((_shape.kind == 0) ? _shape.extents.magnitude : (_shape.radius + _shape.halfLength));
		}
		return _shape.reach;
	}

	private bool ColliderShapeBeyond(ColliderShape _shape, Vector3 _point, float _minimum)
	{
		float num = _minimum + ColliderShapeReach(_shape) + 0.0001f;
		if (num <= 0f)
		{
			return true;
		}
		return (_point - _shape.center).sqrMagnitude >= num * num;
	}

	private float ColliderShapeDistanceOnly(ColliderShape _shape, Vector3 _point)
	{
		Vector3 vector = _point - _shape.center;
		if (_shape.kind != 0)
		{
			float num = Mathf.Clamp(Vector3.Dot(vector, _shape.axisY), 0f - _shape.halfLength, _shape.halfLength);
			return (vector - _shape.axisY * num).magnitude - _shape.radius;
		}
		Vector3 vector2 = new Vector3(Vector3.Dot(vector, _shape.axisX), Vector3.Dot(vector, _shape.axisY), Vector3.Dot(vector, _shape.axisZ));
		float magnitude = new Vector3(Mathf.Max(0f, Mathf.Abs(vector2.x) - _shape.extents.x), Mathf.Max(0f, Mathf.Abs(vector2.y) - _shape.extents.y), Mathf.Max(0f, Mathf.Abs(vector2.z) - _shape.extents.z)).magnitude;
		if (magnitude > 1E-06f)
		{
			return magnitude;
		}
		float num2 = Mathf.Abs(vector2.x) - _shape.extents.x;
		if (Mathf.Abs(vector2.y) - _shape.extents.y > num2)
		{
			num2 = Mathf.Abs(vector2.y) - _shape.extents.y;
		}
		if (Mathf.Abs(vector2.z) - _shape.extents.z > num2)
		{
			num2 = Mathf.Abs(vector2.z) - _shape.extents.z;
		}
		return num2;
	}

	private float ColliderShapeDistance(ColliderShape _shape, Vector3 _point, out Vector3 _normal)
	{
		Vector3 vector = _point - _shape.center;
		if (_shape.kind != 0)
		{
			float num = Mathf.Clamp(Vector3.Dot(vector, _shape.axisY), 0f - _shape.halfLength, _shape.halfLength);
			Vector3 vector2 = vector - _shape.axisY * num;
			float magnitude = vector2.magnitude;
			_normal = ((magnitude > 1E-06f) ? (vector2 / magnitude) : _shape.axisX);
			return magnitude - _shape.radius;
		}
		Vector3 vector3 = new Vector3(Vector3.Dot(vector, _shape.axisX), Vector3.Dot(vector, _shape.axisY), Vector3.Dot(vector, _shape.axisZ));
		Vector3 vector4 = new Vector3(Mathf.Max(0f, Mathf.Abs(vector3.x) - _shape.extents.x), Mathf.Max(0f, Mathf.Abs(vector3.y) - _shape.extents.y), Mathf.Max(0f, Mathf.Abs(vector3.z) - _shape.extents.z));
		float magnitude2 = vector4.magnitude;
		if (magnitude2 > 1E-06f)
		{
			_normal = (_shape.axisX * (vector4.x * Mathf.Sign(vector3.x)) + _shape.axisY * (vector4.y * Mathf.Sign(vector3.y)) + _shape.axisZ * (vector4.z * Mathf.Sign(vector3.z))) / magnitude2;
			return magnitude2;
		}
		int num2 = 0;
		float num3 = Mathf.Abs(vector3.x) - _shape.extents.x;
		if (Mathf.Abs(vector3.y) - _shape.extents.y > num3)
		{
			num3 = Mathf.Abs(vector3.y) - _shape.extents.y;
			num2 = 1;
		}
		if (Mathf.Abs(vector3.z) - _shape.extents.z > num3)
		{
			num3 = Mathf.Abs(vector3.z) - _shape.extents.z;
			num2 = 2;
		}
		_normal = num2 switch
		{
			1 => _shape.axisY, 
			0 => _shape.axisX, 
			_ => _shape.axisZ, 
		};
		_normal *= ((vector3[num2] >= 0f) ? 1f : (-1f));
		return num3;
	}

	private float ColliderShapeSupport(ColliderShape _shape, Vector2 _direction, float _height, float _padding)
	{
		if (_shape.kind != 0)
		{
			Vector3 vector = _shape.center - _shape.axisY * _shape.halfLength;
			Vector3 vector2 = _shape.axisY * (_shape.halfLength * 2f);
			float num = _shape.radius + _padding;
			float num2 = _direction.x * vector2.x + _direction.y * vector2.z;
			float num3 = ((num2 >= 0f) ? 1f : 0f);
			if (Mathf.Abs(vector2.y) > 1E-06f)
			{
				float num4 = (_height - num - vector.y) / vector2.y;
				float num5 = (_height + num - vector.y) / vector2.y;
				if (num4 > num5)
				{
					float num6 = num4;
					num4 = num5;
					num5 = num6;
				}
				num4 = Mathf.Clamp01(num4);
				num5 = Mathf.Clamp01(num5);
				float num7 = num * num2 * Mathf.Sign(vector2.y) / Mathf.Sqrt(num2 * num2 + vector2.y * vector2.y);
				num3 = Mathf.Clamp((_height + num7 - vector.y) / vector2.y, num4, num5);
			}
			Vector3 vector3 = vector + vector2 * num3;
			float num8 = vector3.y - _height;
			return _direction.x * vector3.x + _direction.y * vector3.z + Mathf.Sqrt(Mathf.Max(0f, num * num - num8 * num8));
		}
		float _horizontalX = _direction.x * _shape.axisX.x + _direction.y * _shape.axisX.z;
		float _horizontalY = _direction.x * _shape.axisY.x + _direction.y * _shape.axisY.z;
		float _horizontalZ = _direction.x * _shape.axisZ.x + _direction.y * _shape.axisZ.z;
		double num9 = (double)_shape.extents.x * (double)Math.Abs(_shape.axisX.y) + (double)_shape.extents.y * (double)Math.Abs(_shape.axisY.y) + (double)_shape.extents.z * (double)Math.Abs(_shape.axisZ.y) + (double)_padding;
		double _heightOffset = Math.Max(0.0 - num9, Math.Min(num9, (double)_height - (double)_shape.center.y));
		double val = Math.Min(Support(-65536.0), Support(65536.0));
		val = Math.Min(val, Support(0.0));
		if ((double)Math.Abs(_shape.axisX.y) > 1E-09)
		{
			val = Math.Min(val, Support((0.0 - (double)_horizontalX) / (double)_shape.axisX.y));
		}
		if ((double)Math.Abs(_shape.axisY.y) > 1E-09)
		{
			val = Math.Min(val, Support((0.0 - (double)_horizontalY) / (double)_shape.axisY.y));
		}
		if ((double)Math.Abs(_shape.axisZ.y) > 1E-09)
		{
			val = Math.Min(val, Support((0.0 - (double)_horizontalZ) / (double)_shape.axisZ.y));
		}
		for (int i = 0; i < 8; i++)
		{
			double num10 = _heightOffset - (((i & 1) == 0) ? (-1.0) : 1.0) * (double)_shape.extents.x * (double)_shape.axisX.y - (((i & 2) == 0) ? (-1.0) : 1.0) * (double)_shape.extents.y * (double)_shape.axisY.y - (((i & 4) == 0) ? (-1.0) : 1.0) * (double)_shape.extents.z * (double)_shape.axisZ.y;
			if (!(Math.Abs(num10) >= (double)_padding))
			{
				double slope = num10 / Math.Sqrt((double)_padding * (double)_padding - num10 * num10);
				val = Math.Min(val, Support(slope));
			}
		}
		return _direction.x * _shape.center.x + _direction.y * _shape.center.z + (float)val;
		double Support(double _slope)
		{
			return (double)_shape.extents.x * Math.Abs((double)_horizontalX + _slope * (double)_shape.axisX.y) + (double)_shape.extents.y * Math.Abs((double)_horizontalY + _slope * (double)_shape.axisY.y) + (double)_shape.extents.z * Math.Abs((double)_horizontalZ + _slope * (double)_shape.axisZ.y) + (double)_padding * Math.Sqrt(1.0 + _slope * _slope) - _slope * _heightOffset;
		}
	}

	private static Vector2[] PolygonDirectionsBuild()
	{
		Vector2[] array = new Vector2[32];
		for (int i = 0; i < 32; i++)
		{
			float f = (float)i * MathF.PI * 2f / 32f;
			array[i] = new Vector2(Mathf.Cos(f), Mathf.Sin(f));
		}
		return array;
	}

	private List<Vector2> PolygonRent()
	{
		if (polygonPool.Count <= 0)
		{
			return new List<Vector2>(32);
		}
		return polygonPool.Pop();
	}

	private void PolygonReturn(List<Vector2> _polygon)
	{
		if (_polygon != null && polygonPool.Count < 256)
		{
			_polygon.Clear();
			polygonPool.Push(_polygon);
		}
	}

	private void SlicePolygonsReturn()
	{
		for (int i = 0; i < slicePolygons.Count; i++)
		{
			PolygonReturn(slicePolygons[i]);
		}
		slicePolygons.Clear();
	}

	private List<Vector2> ColliderShapePolygon(ColliderShape _shape, float _height, float _padding)
	{
		float[] array = polygonSupports;
		Vector2[] array2 = polygonDirections;
		for (int i = 0; i < 32; i++)
		{
			array[i] = ColliderShapeSupport(_shape, array2[i], _height, _padding) + 2E-05f;
		}
		List<Vector2> list = PolygonRent();
		for (int j = 0; j < 32; j++)
		{
			int num = (j + 1) % 32;
			Vector2 vector = array2[j];
			Vector2 vector2 = array2[num];
			float num2 = ContourCross(vector, vector2);
			Vector2 vector3 = new Vector2((array[j] * vector2.y - vector.y * array[num]) / num2, (vector.x * array[num] - array[j] * vector2.x) / num2);
			if (list.Count == 0 || (list[list.Count - 1] - vector3).sqrMagnitude > 1E-08f)
			{
				list.Add(vector3);
			}
		}
		if (list.Count > 1 && (list[0] - list[list.Count - 1]).sqrMagnitude < 1E-08f)
		{
			list.RemoveAt(list.Count - 1);
		}
		return list;
	}

	private float ContourCross(Vector2 _a, Vector2 _b)
	{
		return _a.x * _b.y - _a.y * _b.x;
	}

	private bool ContourContains(List<Vector2> _polygon, Vector2 _point)
	{
		for (int i = 0; i < _polygon.Count; i++)
		{
			Vector2 vector = _polygon[i];
			Vector2 vector2 = _polygon[(i + 1) % _polygon.Count];
			if ((vector2.x - vector.x) * (_point.y - vector.y) - (vector2.y - vector.y) * (_point.x - vector.x) < -1E-05f)
			{
				return false;
			}
		}
		return true;
	}

	private bool ContourClip(List<Vector2> _polygon, Vector2 _start, Vector2 _end, out float _lower, out float _upper, bool _keepShared)
	{
		_lower = 0f;
		_upper = 1f;
		float num = _end.x - _start.x;
		float num2 = _end.y - _start.y;
		for (int i = 0; i < _polygon.Count; i++)
		{
			Vector2 vector = _polygon[i];
			Vector2 vector2 = _polygon[(i + 1) % _polygon.Count];
			float num3 = vector2.x - vector.x;
			float num4 = vector2.y - vector.y;
			float num5 = num3 * (_start.y - vector.y) - num4 * (_start.x - vector.x);
			float num6 = num3 * num2 - num4 * num;
			if (Mathf.Abs(num6) < 1E-07f)
			{
				if (num5 < -1E-06f)
				{
					return false;
				}
				if (_keepShared && Mathf.Abs(num5) < 1E-06f && num3 * num + num4 * num2 > 0f)
				{
					return false;
				}
				continue;
			}
			float num7 = (0f - num5) / num6;
			if (num6 > 0f)
			{
				_lower = Mathf.Max(_lower, num7);
			}
			else
			{
				_upper = Mathf.Min(_upper, num7);
			}
			if (_lower >= _upper - 1E-06f)
			{
				return false;
			}
		}
		return _lower < _upper;
	}

	private float ContourBoundsGap(List<Vector2> _a, List<Vector2> _b)
	{
		Vector2 vector = _a[0];
		Vector2 lhs = vector;
		foreach (Vector2 item in _a)
		{
			vector = Vector2.Min(vector, item);
			lhs = Vector2.Max(lhs, item);
		}
		Vector2 vector2 = _b[0];
		Vector2 lhs2 = vector2;
		foreach (Vector2 item2 in _b)
		{
			vector2 = Vector2.Min(vector2, item2);
			lhs2 = Vector2.Max(lhs2, item2);
		}
		float num = Mathf.Max(vector.x - lhs2.x, vector2.x - lhs.x);
		float num2 = Mathf.Max(vector.y - lhs2.y, vector2.y - lhs.y);
		return Mathf.Max(num, num2);
	}

	private float ContourPairDistance(List<Vector2> _a, List<Vector2> _b, out Vector2 _pointA, out Vector2 _pointB)
	{
		_pointA = _a[0];
		_pointB = _b[0];
		if (ContourContains(_a, _pointB))
		{
			_pointA = _pointB;
			return 0f;
		}
		if (ContourContains(_b, _pointA))
		{
			_pointB = _pointA;
			return 0f;
		}
		float num = float.MaxValue;
		bool flag = ContourBoundsGap(_a, _b) <= 0.001f;
		for (int i = 0; i < 2; i++)
		{
			List<Vector2> list = ((i == 0) ? _a : _b);
			List<Vector2> list2 = ((i == 0) ? _b : _a);
			for (int j = 0; j < list.Count; j++)
			{
				Vector2 vector = list[j];
				Vector2 end = list[(j + 1) % list.Count];
				if (flag && ContourClip(list2, vector, end, out var _lower, out var _, _keepShared: false))
				{
					_pointA = Vector2.Lerp(vector, end, _lower);
					_pointB = _pointA;
					return 0f;
				}
				for (int k = 0; k < list2.Count; k++)
				{
					Vector2 vector2 = list2[k];
					Vector2 vector3 = list2[(k + 1) % list2.Count];
					float num2 = vector3.x - vector2.x;
					float num3 = vector3.y - vector2.y;
					float num4 = vector.x - vector2.x;
					float num5 = vector.y - vector2.y;
					float num6 = num2 * num2 + num3 * num3;
					float num7 = ((num6 > 1E-07f) ? Mathf.Clamp01((num4 * num2 + num5 * num3) / num6) : 0f);
					Vector2 vector4 = new Vector2(vector2.x + num2 * num7, vector2.y + num3 * num7);
					float num8 = vector4.x - vector.x;
					float num9 = vector4.y - vector.y;
					float num10 = num8 * num8 + num9 * num9;
					if (!(num10 >= num))
					{
						num = num10;
						_pointA = ((i == 0) ? vector : vector4);
						_pointB = ((i == 0) ? vector4 : vector);
					}
				}
			}
		}
		return num;
	}

	private int ContourGroup(int[] _groups, int _index)
	{
		while (_groups[_index] != _index)
		{
			_groups[_index] = _groups[_groups[_index]];
			_index = _groups[_index];
		}
		return _index;
	}

	private void ContourConnectScratchPrepare(int _count)
	{
		int num = _count * _count;
		if (contourGroups.Length < _count)
		{
			contourGroups = new int[Mathf.NextPowerOfTwo(_count)];
		}
		if (contourMinimums.Length < _count)
		{
			int num2 = Mathf.NextPowerOfTwo(_count);
			contourMinimums = new Vector2[num2];
			contourMaximums = new Vector2[num2];
		}
		if (contourPairDistances.Length < num)
		{
			int num3 = Mathf.NextPowerOfTwo(num);
			contourPairDistances = new float[num3];
			contourPairMeasured = new bool[num3];
			contourPairPointsA = new Vector2[num3];
			contourPairPointsB = new Vector2[num3];
			contourPairHeap = new int[num3];
		}
		Array.Clear(contourPairMeasured, 0, num);
		contourPairHeapCount = 0;
	}

	private bool ContourPairBefore(int _pair, int _other)
	{
		float num = contourPairDistances[_pair];
		float num2 = contourPairDistances[_other];
		if (!(num < num2))
		{
			if (num == num2)
			{
				return _pair < _other;
			}
			return false;
		}
		return true;
	}

	private void ContourPairPush(int _pair)
	{
		int num = contourPairHeapCount++;
		while (num > 0)
		{
			int num2 = (num - 1) / 2;
			if (!ContourPairBefore(_pair, contourPairHeap[num2]))
			{
				break;
			}
			contourPairHeap[num] = contourPairHeap[num2];
			num = num2;
		}
		contourPairHeap[num] = _pair;
	}

	private int ContourPairPop()
	{
		int result = contourPairHeap[0];
		int num = contourPairHeap[--contourPairHeapCount];
		int num2 = 0;
		while (true)
		{
			int num3 = num2 * 2 + 1;
			if (num3 >= contourPairHeapCount)
			{
				break;
			}
			if (num3 + 1 < contourPairHeapCount && ContourPairBefore(contourPairHeap[num3 + 1], contourPairHeap[num3]))
			{
				num3++;
			}
			if (!ContourPairBefore(contourPairHeap[num3], num))
			{
				break;
			}
			contourPairHeap[num2] = contourPairHeap[num3];
			num2 = num3;
		}
		if (contourPairHeapCount > 0)
		{
			contourPairHeap[num2] = num;
		}
		return result;
	}

	private int ContourClosestPair(int[] _groups, int _count)
	{
		while (contourPairHeapCount > 0)
		{
			int num = ContourPairPop();
			if (contourPairDistances[num] >= float.MaxValue)
			{
				return -1;
			}
			if (ContourGroup(_groups, num / _count) != ContourGroup(_groups, num % _count))
			{
				return num;
			}
		}
		return -1;
	}

	private IEnumerator ContourConnect(List<List<Vector2>> _polygons, float _padding)
	{
		int _count = _polygons.Count;
		ContourConnectScratchPrepare(_count);
		int[] _groups = contourGroups;
		float[] _distances = contourPairDistances;
		bool[] _measured = contourPairMeasured;
		Vector2[] _pointsA = contourPairPointsA;
		Vector2[] _pointsB = contourPairPointsB;
		Vector2[] _minimums = contourMinimums;
		Vector2[] _maximums = contourMaximums;
		for (int i = 0; i < _count; i++)
		{
			_groups[i] = i;
		}
		for (int _index = 0; _index < _count; _index++)
		{
			if (BuildYieldDue())
			{
				yield return null;
			}
			_minimums[_index] = _polygons[_index][0];
			_maximums[_index] = _minimums[_index];
			foreach (Vector2 item in _polygons[_index])
			{
				_minimums[_index] = Vector2.Min(_minimums[_index], item);
				_maximums[_index] = Vector2.Max(_maximums[_index], item);
			}
		}
		for (int _index = 0; _index < _count; _index++)
		{
			for (int _b = _index + 1; _b < _count; _b++)
			{
				if (BuildYieldDue())
				{
					yield return null;
				}
				if (ContourGroup(_groups, _index) != ContourGroup(_groups, _b) && !(_maximums[_index].x < _minimums[_b].x) && !(_maximums[_b].x < _minimums[_index].x) && !(_maximums[_index].y < _minimums[_b].y) && !(_maximums[_b].y < _minimums[_index].y))
				{
					bool flag = ContourContains(_polygons[_index], _polygons[_b][0]) || ContourContains(_polygons[_b], _polygons[_index][0]);
					int num = 0;
					while (!flag && num < _polygons[_index].Count)
					{
						flag = ContourClip(_polygons[_b], _polygons[_index][num], _polygons[_index][(num + 1) % _polygons[_index].Count], out var _, out var _, _keepShared: false);
						num++;
					}
					if (flag)
					{
						_groups[ContourGroup(_groups, _b)] = ContourGroup(_groups, _index);
					}
				}
			}
		}
		for (int _index = 0; _index < _count; _index++)
		{
			if (BuildYieldDue())
			{
				yield return null;
			}
			for (int j = _index + 1; j < _count; j++)
			{
				if (ContourGroup(_groups, _index) != ContourGroup(_groups, j))
				{
					int num2 = _index * _count + j;
					float num3 = Mathf.Max(0f, Mathf.Max(_minimums[_index].x - _maximums[j].x, _minimums[j].x - _maximums[_index].x));
					float num4 = Mathf.Max(0f, Mathf.Max(_minimums[_index].y - _maximums[j].y, _minimums[j].y - _maximums[_index].y));
					_distances[num2] = Mathf.Max(0f, num3 * num3 + num4 * num4 - 1E-08f);
					ContourPairPush(num2);
				}
			}
		}
		int _steps = _count * (_count - 1) / 2 + _count - 1;
		for (int _index = 0; _index < _steps; _index++)
		{
			if (BuildYieldDue())
			{
				yield return null;
			}
			int num5 = ContourClosestPair(_groups, _count);
			if (num5 < 0)
			{
				break;
			}
			int _b = num5 / _count;
			int index = num5 % _count;
			if (!_measured[num5])
			{
				_distances[num5] = ContourPairDistance(_polygons[_b], _polygons[index], out _pointsA[num5], out _pointsB[num5]);
				_measured[num5] = true;
				ContourPairPush(num5);
				continue;
			}
			if (_distances[num5] <= 1E-08f)
			{
				_groups[ContourGroup(_groups, index)] = ContourGroup(_groups, _b);
				continue;
			}
			Vector2 vector = _pointsA[num5];
			Vector2 vector2 = _pointsB[num5];
			Vector2 vector3 = vector2 - vector;
			ColliderShape shape = new ColliderShape
			{
				kind = 2,
				center = new Vector3((vector.x + vector2.x) * 0.5f, 0f, (vector.y + vector2.y) * 0.5f),
				axisY = new Vector3(vector3.x, 0f, vector3.y).normalized,
				halfLength = vector3.magnitude * 0.5f,
				radius = _padding
			};
			List<Vector2> _polygon = ColliderShapePolygon(shape, 0f, 0f);
			_polygons.Add(_polygon);
			_groups[ContourGroup(_groups, index)] = ContourGroup(_groups, _b);
			for (int _other = 0; _other < _count; _other++)
			{
				if (BuildYieldDue())
				{
					yield return null;
				}
				if (ContourGroup(_groups, _other) != ContourGroup(_groups, _b) && !(ContourBoundsGap(_polygon, _polygons[_other]) > 0.001f) && ContourPairDistance(_polygon, _polygons[_other], out var _, out var _) <= 1E-08f)
				{
					_groups[ContourGroup(_groups, _other)] = ContourGroup(_groups, _b);
				}
			}
		}
	}

	private bool ContourClipPrepared(int _polygon, Vector2 _start, Vector2 _end, out float _lower, out float _upper, bool _keepShared, ref int _rejectEdge)
	{
		_lower = 0f;
		_upper = 1f;
		Vector2 delta = _end - _start;
		int num = contourClipStarts[_polygon];
		int num2 = contourClipStarts[_polygon + 1];
		if (_rejectEdge >= num && _rejectEdge < num2 && !ContourClipEdge(_rejectEdge, _start, delta, _keepShared, ref _lower, ref _upper))
		{
			return false;
		}
		for (int i = num; i < num2; i++)
		{
			if (i != _rejectEdge && !ContourClipEdge(i, _start, delta, _keepShared, ref _lower, ref _upper))
			{
				_rejectEdge = i;
				return false;
			}
		}
		return _lower < _upper;
	}

	private bool ContourClipEdge(int _index, Vector2 _start, Vector2 _delta, bool _keepShared, ref float _lower, ref float _upper)
	{
		Vector4 vector = contourClipEdges[_index];
		float num = vector.z * (_start.y - vector.y) - vector.w * (_start.x - vector.x);
		float num2 = vector.z * _delta.y - vector.w * _delta.x;
		if (Mathf.Abs(num2) < 1E-07f)
		{
			if (num < -1E-06f)
			{
				return false;
			}
			if (_keepShared && Mathf.Abs(num) < 1E-06f && vector.z * _delta.x + vector.w * _delta.y > 0f)
			{
				return false;
			}
			return true;
		}
		float num3 = (0f - num) / num2;
		if (num2 > 0f)
		{
			_lower = Mathf.Max(_lower, num3);
		}
		else
		{
			_upper = Mathf.Min(_upper, num3);
		}
		return _lower < _upper - 1E-06f;
	}

	private void ContourCandidatesBuild(int _count)
	{
		contourCandidates.Clear();
		contourCandidateStarts.Clear();
		if (contourClipRejectEdges.Length < _count)
		{
			contourClipRejectEdges = new int[Mathf.NextPowerOfTwo(_count)];
		}
		for (int i = 0; i < _count; i++)
		{
			contourClipRejectEdges[i] = -1;
		}
		for (int j = 0; j < _count; j++)
		{
			contourCandidateStarts.Add(contourCandidates.Count);
			for (int k = 0; k < _count; k++)
			{
				if (k != j && !(contourMaximums[j].x < contourMinimums[k].x) && !(contourMinimums[j].x > contourMaximums[k].x) && !(contourMaximums[j].y < contourMinimums[k].y) && !(contourMinimums[j].y > contourMaximums[k].y))
				{
					contourCandidates.Add(k);
				}
			}
		}
		contourCandidateStarts.Add(contourCandidates.Count);
	}

	private IEnumerator ContourUnion(List<List<Vector2>> _polygons, BuildResult<List<Vector2>> _result)
	{
		contourClipEdges.Clear();
		contourClipStarts.Clear();
		foreach (List<Vector2> _polygon in _polygons)
		{
			if (BuildYieldDue())
			{
				yield return null;
			}
			contourClipStarts.Add(contourClipEdges.Count);
			for (int i = 0; i < _polygon.Count; i++)
			{
				Vector2 vector = _polygon[i];
				Vector2 vector2 = _polygon[(i + 1) % _polygon.Count] - vector;
				contourClipEdges.Add(new Vector4(vector.x, vector.y, vector2.x, vector2.y));
			}
		}
		contourClipStarts.Add(contourClipEdges.Count);
		List<ContourEdge> _edges = contourEdges;
		_edges.Clear();
		List<Vector2> _intervals = contourIntervals;
		if (contourMinimums.Length < _polygons.Count)
		{
			int num = Mathf.NextPowerOfTwo(_polygons.Count);
			contourMinimums = new Vector2[num];
			contourMaximums = new Vector2[num];
		}
		Vector2[] _minimums = contourMinimums;
		Vector2[] _maximums = contourMaximums;
		for (int _shape = 0; _shape < _polygons.Count; _shape++)
		{
			if (BuildYieldDue())
			{
				yield return null;
			}
			Vector2 vector3 = _polygons[_shape][0];
			Vector2 vector4 = vector3;
			foreach (Vector2 item in _polygons[_shape])
			{
				vector3 = Vector2.Min(vector3, item);
				vector4 = Vector2.Max(vector4, item);
			}
			_minimums[_shape] = vector3 - Vector2.one * 1E-05f;
			_maximums[_shape] = vector4 + Vector2.one * 1E-05f;
		}
		ContourCandidatesBuild(_polygons.Count);
		for (int _shape = 0; _shape < _polygons.Count; _shape++)
		{
			if (BuildYieldDue())
			{
				yield return null;
			}
			List<Vector2> _polygon = _polygons[_shape];
			int _candidateLast = contourCandidateStarts[_shape + 1];
			for (int _point = 0; _point < _polygon.Count; _point++)
			{
				if (BuildYieldDue())
				{
					yield return null;
				}
				Vector2 vector5 = _polygon[_point];
				Vector2 vector6 = _polygon[(_point + 1) % _polygon.Count];
				Vector2 vector7 = Vector2.Min(vector5, vector6);
				Vector2 vector8 = Vector2.Max(vector5, vector6);
				_intervals.Clear();
				for (int j = contourCandidateStarts[_shape]; j < _candidateLast; j++)
				{
					int num2 = contourCandidates[j];
					if (!(vector8.x < _minimums[num2].x) && !(vector7.x > _maximums[num2].x) && !(vector8.y < _minimums[num2].y) && !(vector7.y > _maximums[num2].y) && ContourClipPrepared(num2, vector5, vector6, out var _lower, out var _upper, _shape < num2, ref contourClipRejectEdges[num2]))
					{
						_intervals.Add(new Vector2(_lower, _upper));
					}
				}
				if (_intervals.Count > 1)
				{
					_intervals.Sort((Vector2 _a, Vector2 _b) => _a.x.CompareTo(_b.x));
				}
				float num3 = 0f;
				foreach (Vector2 item2 in _intervals)
				{
					if (item2.x > num3 + 1E-06f)
					{
						_edges.Add(new ContourEdge
						{
							start = Vector2.Lerp(vector5, vector6, num3),
							end = Vector2.Lerp(vector5, vector6, item2.x)
						});
					}
					num3 = Mathf.Max(num3, item2.y);
				}
				if (num3 < 0.999999f)
				{
					_edges.Add(new ContourEdge
					{
						start = Vector2.Lerp(vector5, vector6, num3),
						end = vector6
					});
				}
			}
		}
		Dictionary<long, int> _heads = contourEdgeHeads;
		_heads.Clear();
		if (contourEdgeLinks.Length < _edges.Count)
		{
			contourEdgeLinks = new int[Mathf.NextPowerOfTwo(_edges.Count)];
		}
		int[] _links = contourEdgeLinks;
		for (int _shape = 0; _shape < _edges.Count; _shape++)
		{
			if (BuildYieldDue())
			{
				yield return null;
			}
			Vector2 start = _edges[_shape].start;
			int num4 = Mathf.FloorToInt(start.x * 2500f);
			int num5 = Mathf.FloorToInt(start.y * 2500f);
			long key = ((long)num4 << 32) | (uint)num5;
			_links[_shape] = (_heads.TryGetValue(key, out var value) ? value : (-1));
			_heads[key] = _shape;
		}
		if (contourUsed.Length < _edges.Count)
		{
			contourUsed = new bool[Mathf.NextPowerOfTwo(_edges.Count)];
		}
		bool[] _used = contourUsed;
		Array.Clear(_used, 0, _edges.Count);
		List<Vector2> _best = PolygonRent();
		float _bestArea = float.MinValue;
		for (int _shape = 0; _shape < _edges.Count; _shape++)
		{
			if (BuildYieldDue())
			{
				yield return null;
			}
			if (_used[_shape])
			{
				continue;
			}
			List<Vector2> _polygon = PolygonRent();
			int _candidateLast = _shape;
			Vector2 _start = _edges[_shape].start;
			float _area = 0f;
			for (int _point = 0; _point <= _edges.Count; _point++)
			{
				if (BuildYieldDue())
				{
					yield return null;
				}
				if (_candidateLast < 0 || _used[_candidateLast])
				{
					break;
				}
				_used[_candidateLast] = true;
				ContourEdge contourEdge = _edges[_candidateLast];
				_polygon.Add(contourEdge.start);
				_area += ContourCross(contourEdge.start, contourEdge.end);
				if ((contourEdge.end - _start).sqrMagnitude < 4E-08f)
				{
					if (_area > _bestArea)
					{
						_bestArea = _area;
						PolygonReturn(_best);
						_best = _polygon;
					}
					break;
				}
				Vector2 lhs = contourEdge.end - contourEdge.start;
				int num6 = -1;
				float num7 = float.MaxValue;
				int num8 = Mathf.FloorToInt(contourEdge.end.x * 2500f);
				int num9 = Mathf.FloorToInt(contourEdge.end.y * 2500f);
				for (int num10 = -1; num10 <= 1; num10++)
				{
					for (int num11 = -1; num11 <= 1; num11++)
					{
						long key2 = ((long)(num8 + num10) << 32) | (uint)(num9 + num11);
						if (!_heads.TryGetValue(key2, out var value2))
						{
							continue;
						}
						while (value2 >= 0)
						{
							if (!_used[value2] && !((_edges[value2].start - contourEdge.end).sqrMagnitude > 4E-08f))
							{
								Vector2 rhs = _edges[value2].end - _edges[value2].start;
								float num12 = Mathf.Atan2(ContourCross(lhs, rhs), Vector2.Dot(lhs, rhs));
								if (!(num12 > num7) && (num12 != num7 || num6 < 0 || value2 <= num6))
								{
									num7 = num12;
									num6 = value2;
								}
							}
							value2 = _links[value2];
						}
					}
				}
				_candidateLast = num6;
			}
			if (_polygon != _best)
			{
				PolygonReturn(_polygon);
			}
		}
		_result.value = _best;
	}

	private IEnumerator ColliderSliceBuild(float _height, float _padding, BuildResult<List<Vector2>> _result, List<ColliderShape> _shapes = null)
	{
		SlicePolygonsReturn();
		List<List<Vector2>> _polygons = slicePolygons;
		foreach (ColliderShape _shape in _shapes ?? colliderShapes)
		{
			if (BuildYieldDue())
			{
				yield return null;
			}
			if (!(_height < _shape.minY - _padding) && !(_height > _shape.maxY + _padding))
			{
				List<Vector2> list = ColliderShapePolygon(_shape, _height, _padding);
				if (list.Count >= 3)
				{
					_polygons.Add(list);
				}
				else
				{
					PolygonReturn(list);
				}
			}
		}
		if (_polygons.Count == 0)
		{
			_result.value = PolygonRent();
			yield break;
		}
		yield return ContourConnect(_polygons, _padding);
		yield return ContourUnion(_polygons, _result);
		SlicePolygonsReturn();
		List<Vector2> _points = _result.value;
		if (_points.Count < 3)
		{
			yield break;
		}
		List<Vector2> _rounded = PolygonRent();
		for (int _index = 0; _index < _points.Count; _index++)
		{
			if (BuildYieldDue())
			{
				yield return null;
			}
			Vector2 vector = _points[(_index + _points.Count - 1) % _points.Count];
			Vector2 vector2 = _points[_index];
			Vector2 vector3 = _points[(_index + 1) % _points.Count];
			Vector2 vector4 = vector2 - vector;
			Vector2 vector5 = vector3 - vector2;
			if (ContourCross(vector4, vector5) >= -1E-06f)
			{
				_rounded.Add(vector2);
				continue;
			}
			float num = Mathf.Min(_padding * 0.75f, Mathf.Min(vector4.magnitude, vector5.magnitude) * 0.25f);
			Vector2 vector6 = vector2 - vector4.normalized * num;
			Vector2 vector7 = vector2 + vector5.normalized * num;
			for (int i = 0; i <= 4; i++)
			{
				float t = (float)i * 0.25f;
				_rounded.Add(Vector2.Lerp(Vector2.Lerp(vector6, vector2, t), Vector2.Lerp(vector2, vector7, t), t));
			}
		}
		PolygonReturn(_points);
		_result.value = _rounded;
	}

	private float ColliderSegmentDistance(ColliderShape _shape, Vector3 _start, Vector3 _end)
	{
		Vector3 vector = _end - _start;
		if (_shape.kind != 0)
		{
			Vector3 vector2 = _shape.axisY * (_shape.halfLength * 2f);
			Vector3 vector3 = _shape.center - vector2 * 0.5f;
			Vector3 rhs = _start - vector3;
			float sqrMagnitude = vector.sqrMagnitude;
			float sqrMagnitude2 = vector2.sqrMagnitude;
			float num = Vector3.Dot(vector2, rhs);
			float num2 = 0f;
			float num3 = 0f;
			if (sqrMagnitude < 1E-08f)
			{
				num3 = ((sqrMagnitude2 > 1E-08f) ? Mathf.Clamp01(num / sqrMagnitude2) : 0f);
			}
			else
			{
				float num4 = Vector3.Dot(vector, rhs);
				if (sqrMagnitude2 < 1E-08f)
				{
					num2 = Mathf.Clamp01((0f - num4) / sqrMagnitude);
				}
				else
				{
					float num5 = Vector3.Dot(vector, vector2);
					float num6 = sqrMagnitude * sqrMagnitude2 - num5 * num5;
					if (num6 > sqrMagnitude * sqrMagnitude2 * 1E-06f)
					{
						num2 = Mathf.Clamp01((num5 * num - num4 * sqrMagnitude2) / num6);
					}
					num3 = (num5 * num2 + num) / sqrMagnitude2;
					if (num3 < 0f)
					{
						num3 = 0f;
						num2 = Mathf.Clamp01((0f - num4) / sqrMagnitude);
					}
					else if (num3 > 1f)
					{
						num3 = 1f;
						num2 = Mathf.Clamp01((num5 - num4) / sqrMagnitude);
					}
				}
			}
			return Vector3.Distance(_start + vector * num2, vector3 + vector2 * num3) - _shape.radius;
		}
		Vector3 lhs = _start - _shape.center;
		Vector3 vector4 = new Vector3(Vector3.Dot(lhs, _shape.axisX), Vector3.Dot(lhs, _shape.axisY), Vector3.Dot(lhs, _shape.axisZ));
		Vector3 vector5 = new Vector3(Vector3.Dot(vector, _shape.axisX), Vector3.Dot(vector, _shape.axisY), Vector3.Dot(vector, _shape.axisZ));
		colliderSegmentCuts[0] = 0f;
		colliderSegmentCuts[1] = 1f;
		int num7 = 2;
		for (int i = 0; i < 3; i++)
		{
			if (Mathf.Abs(vector5[i]) < 1E-08f)
			{
				continue;
			}
			for (int j = -1; j <= 1; j += 2)
			{
				float num8 = (_shape.extents[i] * (float)j - vector4[i]) / vector5[i];
				if (num8 > 0f && num8 < 1f)
				{
					colliderSegmentCuts[num7++] = num8;
				}
			}
		}
		Array.Sort(colliderSegmentCuts, 0, num7);
		float f = float.MaxValue;
		for (int k = 0; k < num7 - 1; k++)
		{
			float num9 = colliderSegmentCuts[k];
			float num10 = colliderSegmentCuts[k + 1];
			Vector3 vector6 = vector4 + vector5 * ((num9 + num10) * 0.5f);
			float num11 = 0f;
			float num12 = 0f;
			for (int l = 0; l < 3; l++)
			{
				if (!(Mathf.Abs(vector6[l]) <= _shape.extents[l]))
				{
					num11 += vector5[l] * vector5[l];
					num12 += vector5[l] * (vector4[l] - Mathf.Sign(vector6[l]) * _shape.extents[l]);
				}
			}
			float num13 = ((num11 > 1E-08f) ? Mathf.Clamp((0f - num12) / num11, num9, num10) : num9);
			Vector3 vector7 = vector4 + vector5 * num13;
			f = Mathf.Min(f, new Vector3(Mathf.Max(0f, Mathf.Abs(vector7.x) - _shape.extents.x), Mathf.Max(0f, Mathf.Abs(vector7.y) - _shape.extents.y), Mathf.Max(0f, Mathf.Abs(vector7.z) - _shape.extents.z)).sqrMagnitude);
		}
		return Mathf.Sqrt(f);
	}

	private bool ColliderSegmentClear(Vector3 _start, Vector3 _end, float _radius)
	{
		Vector3 vector = _end - _start;
		float sqrMagnitude = vector.sqrMagnitude;
		float num = Mathf.Min(_start.y, _end.y);
		float num2 = Mathf.Max(_start.y, _end.y);
		foreach (ColliderShape colliderShape in colliderShapes)
		{
			if (!(num - colliderShape.maxY > _radius) && !(colliderShape.minY - num2 > _radius))
			{
				float num3 = ((sqrMagnitude > 1E-08f) ? Mathf.Clamp01(Vector3.Dot(colliderShape.center - _start, vector) / sqrMagnitude) : 0f);
				float num4 = ColliderShapeReach(colliderShape) + _radius + 1E-05f;
				if (!((_start + vector * num3 - colliderShape.center).sqrMagnitude > num4 * num4) && ColliderSegmentDistance(colliderShape, _start, _end) < _radius - 1E-05f)
				{
					return false;
				}
			}
		}
		return true;
	}

	private float ColliderTaperDistance(Vector3 _offset, Vector3 _travel, float _radius, float _radiusTravel, float _lower, float _upper)
	{
		double num = (double)_travel.x * (double)_travel.x + (double)_travel.y * (double)_travel.y + (double)_travel.z * (double)_travel.z;
		double num2 = (double)_offset.x * (double)_travel.x + (double)_offset.y * (double)_travel.y + (double)_offset.z * (double)_travel.z;
		double num3 = (double)_offset.x * (double)_offset.x + (double)_offset.y * (double)_offset.y + (double)_offset.z * (double)_offset.z;
		float result = Mathf.Min((_offset + _travel * _lower).magnitude - _radius - _radiusTravel * _lower, (_offset + _travel * _upper).magnitude - _radius - _radiusTravel * _upper);
		if (num <= (double)_radiusTravel * (double)_radiusTravel + 1E-12)
		{
			return result;
		}
		double num4 = Math.Max(0.0, num3 - num2 * num2 / num);
		float num5 = Mathf.Clamp((float)((0.0 - num2) / num + (double)_radiusTravel * Math.Sqrt(num4 / (num * (num - (double)_radiusTravel * (double)_radiusTravel)))), _lower, _upper);
		return Mathf.Min(result, (_offset + _travel * num5).magnitude - _radius - _radiusTravel * num5);
	}

	private bool ColliderSegmentTaperClear(Vector3 _start, Vector3 _end, float _startRadius, float _endRadius)
	{
		float num = Mathf.Max(_startRadius, _endRadius);
		if (ColliderSegmentClear(_start, _end, num))
		{
			return true;
		}
		float num2 = _endRadius - _startRadius;
		if (Mathf.Abs(num2) < 1E-06f)
		{
			return false;
		}
		Vector3 vector = _end - _start;
		float num3 = Mathf.Min(_start.y, _end.y);
		float num4 = Mathf.Max(_start.y, _end.y);
		foreach (ColliderShape colliderShape in colliderShapes)
		{
			if (num3 - colliderShape.maxY > num || colliderShape.minY - num4 > num || ColliderSegmentDistance(colliderShape, _start, _end) >= num - 1E-05f)
			{
				continue;
			}
			Vector3 vector2 = _start - colliderShape.center;
			if (colliderShape.kind == 1)
			{
				if (ColliderTaperDistance(vector2, vector, _startRadius + colliderShape.radius, num2, 0f, 1f) < -1E-05f)
				{
					return false;
				}
				continue;
			}
			int num5 = 2;
			colliderSegmentCuts[0] = 0f;
			colliderSegmentCuts[1] = 1f;
			if (colliderShape.kind == 2)
			{
				float num6 = Vector3.Dot(vector2, colliderShape.axisY);
				float num7 = Vector3.Dot(vector, colliderShape.axisY);
				if (Mathf.Abs(num7) > 1E-08f)
				{
					for (int i = -1; i <= 1; i += 2)
					{
						float num8 = ((float)i * colliderShape.halfLength - num6) / num7;
						if (num8 > 0f && num8 < 1f)
						{
							colliderSegmentCuts[num5++] = num8;
						}
					}
				}
				Array.Sort(colliderSegmentCuts, 0, num5);
				for (int j = 0; j < num5 - 1; j++)
				{
					float num9 = colliderSegmentCuts[j];
					float num10 = colliderSegmentCuts[j + 1];
					float f = num6 + num7 * ((num9 + num10) * 0.5f);
					Vector3 offset = vector2;
					Vector3 travel = vector;
					if (Mathf.Abs(f) > colliderShape.halfLength)
					{
						offset -= colliderShape.axisY * (Mathf.Sign(f) * colliderShape.halfLength);
					}
					else
					{
						offset -= colliderShape.axisY * num6;
						travel -= colliderShape.axisY * num7;
					}
					if (ColliderTaperDistance(offset, travel, _startRadius + colliderShape.radius, num2, num9, num10) < -1E-05f)
					{
						return false;
					}
				}
				continue;
			}
			Vector3 vector3 = new Vector3(Vector3.Dot(vector2, colliderShape.axisX), Vector3.Dot(vector2, colliderShape.axisY), Vector3.Dot(vector2, colliderShape.axisZ));
			Vector3 vector4 = new Vector3(Vector3.Dot(vector, colliderShape.axisX), Vector3.Dot(vector, colliderShape.axisY), Vector3.Dot(vector, colliderShape.axisZ));
			for (int k = 0; k < 3; k++)
			{
				if (Mathf.Abs(vector4[k]) < 1E-08f)
				{
					continue;
				}
				for (int l = -1; l <= 1; l += 2)
				{
					float num11 = ((float)l * colliderShape.extents[k] - vector3[k]) / vector4[k];
					if (num11 > 0f && num11 < 1f)
					{
						colliderSegmentCuts[num5++] = num11;
					}
				}
			}
			Array.Sort(colliderSegmentCuts, 0, num5);
			for (int m = 0; m < num5 - 1; m++)
			{
				float num12 = colliderSegmentCuts[m];
				float num13 = colliderSegmentCuts[m + 1];
				Vector3 vector5 = vector3 + vector4 * ((num12 + num13) * 0.5f);
				Vector3 zero = Vector3.zero;
				Vector3 zero2 = Vector3.zero;
				for (int n = 0; n < 3; n++)
				{
					if (!(Mathf.Abs(vector5[n]) <= colliderShape.extents[n]))
					{
						zero[n] = vector3[n] - Mathf.Sign(vector5[n]) * colliderShape.extents[n];
						zero2[n] = vector4[n];
					}
				}
				if (ColliderTaperDistance(zero, zero2, _startRadius, num2, num12, num13) < -1E-05f)
				{
					return false;
				}
			}
		}
		return true;
	}

	private Vector3 ColliderPointClear(Vector3 _point, float _radius, out Vector3 _outward)
	{
		float num = ColliderProfileDistance(_point, out _outward);
		float num2 = _radius + Mathf.Max(0.001f, buildSettings.wrapPadding * 0.25f);
		if (num >= num2)
		{
			return _point;
		}
		Vector3 vector = ColliderProfileDirection(_point);
		if (vector.sqrMagnitude < 1E-06f)
		{
			vector = _outward;
		}
		vector.Normalize();
		float num3 = 0f;
		for (int i = 0; i < 128; i++)
		{
			float num4 = num2 - ColliderProfileDistance(_point + vector * num3, out _outward);
			if (num4 <= 0f)
			{
				return _point + vector * num3;
			}
			num3 += num4 + 2E-05f;
		}
		foreach (ColliderShape colliderShape in colliderShapes)
		{
			Vector3 vector2 = ColliderShapeSupportPoint(colliderShape, vector);
			num3 = Mathf.Max(num3, Vector3.Dot(vector2 - _point, vector) + num2);
		}
		_point += vector * (num3 + 2E-05f);
		ColliderProfileDistance(_point, out _outward);
		return _point;
	}

	private IEnumerator ColliderRouteJoin(List<Vector3> _points, Vector3 _point, float _radius, BuildResult<RouteJoin> _result)
	{
		int _edge = -1;
		Vector3 _join = _point;
		float _minimum = float.MaxValue;
		for (int _index = 0; _index < _points.Count; _index++)
		{
			if (BuildYieldDue())
			{
				yield return null;
			}
			Vector3 vector = _points[_index];
			Vector3 vector2 = _points[(_index + 1) % _points.Count] - vector;
			float num = ((vector2.sqrMagnitude > 1E-08f) ? Mathf.Clamp01(Vector3.Dot(_point - vector, vector2) / vector2.sqrMagnitude) : 0f);
			Vector3 vector3 = vector + vector2 * num;
			float sqrMagnitude = (vector3 - _point).sqrMagnitude;
			if (!(sqrMagnitude >= _minimum) && ColliderSegmentClear(_point, vector3, _radius))
			{
				_minimum = sqrMagnitude;
				_join = vector3;
				_edge = _index;
			}
		}
		_result.value = new RouteJoin
		{
			edge = _edge,
			point = _join
		};
	}

	private IEnumerator ColliderRoute(Vector3 _start, Vector3 _end, Vector3 _outward, float _startRadius, float _endRadius, BuildResult<List<Vector3>> _result)
	{
		_result.value = null;
		if (ColliderProfileDistance(_start, out var _normal) < _startRadius - 1E-05f || ColliderProfileDistance(_end, out _normal) < _endRadius - 1E-05f)
		{
			yield break;
		}
		float num = Mathf.Max(_startRadius, _endRadius);
		Vector3 _forward = (_end - _start).normalized;
		Vector3 _side = _outward - _forward * Vector3.Dot(_outward, _forward);
		if (_side.sqrMagnitude < 0.0001f)
		{
			_side = Vector3.Cross(_forward, (Mathf.Abs(_forward.y) < 0.9f) ? Vector3.up : Vector3.right);
		}
		_side.Normalize();
		float _padding = Mathf.Max(colliderProfilePadding, num + Mathf.Max(0.001f, buildSettings.wrapPadding));
		for (int _attempt = 0; _attempt < 4; _attempt++)
		{
			Vector3 vector = Quaternion.AngleAxis((float)_attempt * 45f, _forward) * _side;
			Quaternion _rotation = Quaternion.LookRotation(vector, Vector3.Cross(vector, _forward));
			Quaternion _inverse = Quaternion.Inverse(_rotation);
			List<ColliderShape> _shapes = new List<ColliderShape>(colliderShapes.Count);
			foreach (ColliderShape _shape in colliderShapes)
			{
				if (BuildYieldDue())
				{
					yield return null;
				}
				ColliderShape colliderShape = new ColliderShape
				{
					kind = _shape.kind,
					center = _inverse * (_shape.center - _start),
					axisX = _inverse * _shape.axisX,
					axisY = _inverse * _shape.axisY,
					axisZ = _inverse * _shape.axisZ,
					extents = _shape.extents,
					radius = _shape.radius,
					halfLength = _shape.halfLength
				};
				colliderShape.minY = ColliderShapeSupportPoint(colliderShape, Vector3.down).y;
				colliderShape.maxY = ColliderShapeSupportPoint(colliderShape, Vector3.up).y;
				_shapes.Add(colliderShape);
			}
			BuildResult<List<Vector2>> _sliceResult = new BuildResult<List<Vector2>>();
			yield return ColliderSliceBuild(0f, _padding, _sliceResult, _shapes);
			List<Vector2> value = _sliceResult.value;
			if (value.Count < 3)
			{
				PolygonReturn(value);
				continue;
			}
			List<Vector3> _points = new List<Vector3>(value.Count);
			foreach (Vector2 item in value)
			{
				_points.Add(_start + _rotation * new Vector3(item.x, 0f, item.y));
			}
			PolygonReturn(value);
			BuildResult<RouteJoin> _joinResult = new BuildResult<RouteJoin>();
			yield return ColliderRouteJoin(_points, _start, _startRadius, _joinResult);
			int _startEdge = _joinResult.value.edge;
			Vector3 _startJoin = _joinResult.value.point;
			if (_startEdge < 0)
			{
				continue;
			}
			yield return ColliderRouteJoin(_points, _end, _endRadius, _joinResult);
			int _endEdge = _joinResult.value.edge;
			Vector3 _endJoin = _joinResult.value.point;
			if (_endEdge < 0)
			{
				continue;
			}
			List<Vector3> _best = null;
			float _bestLength = float.MaxValue;
			for (int _direction = -1; _direction <= 1; _direction += 2)
			{
				List<Vector3> _route = new List<Vector3> { _startJoin };
				int num2 = ((_direction > 0) ? ((_startEdge + 1) % _points.Count) : _startEdge);
				int num3 = ((_direction > 0) ? ((_endEdge + 1) % _points.Count) : _endEdge);
				for (int i = 0; i < _points.Count; i++)
				{
					if (num2 == num3)
					{
						break;
					}
					_route.Add(_points[num2]);
					num2 = (num2 + _direction + _points.Count) % _points.Count;
				}
				_route.Add(_endJoin);
				_route.Add(_end);
				Vector3 _previous = _start;
				float _length = 0f;
				foreach (Vector3 _point in _route)
				{
					if (BuildYieldDue())
					{
						yield return null;
					}
					_length += Vector3.Distance(_previous, _point);
					_previous = _point;
				}
				_previous = _start;
				float _previousRadius = _startRadius;
				float _travel = 0f;
				foreach (Vector3 _point in _route)
				{
					if (BuildYieldDue())
					{
						yield return null;
					}
					_travel += Vector3.Distance(_previous, _point);
					float num4 = Mathf.Lerp(_startRadius, _endRadius, Mathf.Clamp01(_travel / Mathf.Max(1E-06f, _length)));
					if (!ColliderSegmentTaperClear(_previous, _point, _previousRadius, num4))
					{
						_length = float.MaxValue;
						break;
					}
					_previous = _point;
					_previousRadius = num4;
				}
				if (!(_length >= _bestLength))
				{
					_bestLength = _length;
					_best = _route;
				}
			}
			if (_best != null)
			{
				_result.value = _best;
				break;
			}
		}
	}

	private Vector2 ContourCenter(Vector2[] _points)
	{
		Vector2 zero = Vector2.zero;
		foreach (Vector2 vector in _points)
		{
			zero += vector;
		}
		if (_points.Length == 0)
		{
			return zero;
		}
		return zero / _points.Length;
	}

	private Vector2 ContourPoint(ProfileContour _contour, float _phase)
	{
		float num = Mathf.Repeat(ContourPhase(_contour, _phase) + _contour.phase, 1f) * _contour.perimeter;
		int num2 = 0;
		int num3 = _contour.points.Length;
		while (num3 - num2 > 1)
		{
			int num4 = (num2 + num3) / 2;
			if (_contour.distances[num4] <= num)
			{
				num2 = num4;
			}
			else
			{
				num3 = num4;
			}
		}
		float num5 = _contour.distances[num2 + 1] - _contour.distances[num2];
		float t = ((num5 > 1E-06f) ? ((num - _contour.distances[num2]) / num5) : 0f);
		return Vector2.Lerp(_contour.points[num2], _contour.points[(num2 + 1) % _contour.points.Length], t);
	}

	private float ContourPhase(ProfileContour _contour, float _phase)
	{
		_phase = Mathf.Repeat(_phase, 1f);
		if (_contour.parameters == null)
		{
			return _phase;
		}
		int num = 0;
		int num2 = _contour.parameters.Length - 1;
		while (num2 - num > 1)
		{
			int num3 = (num + num2) / 2;
			if (_contour.parameters[num3] <= _phase)
			{
				num = num3;
			}
			else
			{
				num2 = num3;
			}
		}
		float num4 = Mathf.InverseLerp(_contour.parameters[num], _contour.parameters[num2], _phase);
		return ((float)num + num4) / (float)(_contour.parameters.Length - 1);
	}

	private float ContourMaterialPhase(ProfileContour _contour, float _phase)
	{
		_phase = Mathf.Repeat(_phase, 1f);
		if (_contour.parameters == null)
		{
			return _phase;
		}
		float num = _phase * (float)(_contour.parameters.Length - 1);
		int num2 = Mathf.Min(Mathf.FloorToInt(num), _contour.parameters.Length - 2);
		return Mathf.Lerp(_contour.parameters[num2], _contour.parameters[num2 + 1], num - (float)num2);
	}

	private IEnumerator ContourCorrespondence(ProfileContour _previous, ProfileContour _current)
	{
		Vector2[] _before = contourBefore;
		Vector2[] _after = contourAfter;
		float[] _costs = contourCosts;
		float[] _nextCosts = contourNextCosts;
		byte[] _steps = contourSteps;
		for (int _index = 0; _index <= 64; _index++)
		{
			if (BuildYieldDue())
			{
				yield return null;
			}
			_before[_index] = ContourPoint(_previous, (_index == 64) ? 0f : ((float)_index / 64f));
			_after[_index] = ContourPoint(_current, (_index == 64) ? 0f : ((float)_index / 64f));
			_costs[_index] = float.MaxValue;
		}
		float _maximumCost = 0f;
		for (int _index = 0; _index <= 64; _index++)
		{
			if (BuildYieldDue())
			{
				yield return null;
			}
			float num = _before[_index].x - _after[_index].x;
			float num2 = _before[_index].y - _after[_index].y;
			_maximumCost += num * num + num2 * num2;
		}
		_maximumCost += Mathf.Max(1f, _maximumCost) * 1E-06f;
		int _previousFirst = 0;
		int _previousLast = -1;
		float _penalty = colliderProfilePadding * colliderProfilePadding * 0.02f;
		for (int _index = 0; _index <= 64; _index++)
		{
			if (BuildYieldDue())
			{
				yield return null;
			}
			Vector2 vector = _before[_index];
			int num3 = _previousFirst;
			int num4 = 65;
			int num5 = -1;
			for (int i = num3; i <= 64; i++)
			{
				float num6 = ((_index > 0 && i > _previousFirst && i <= _previousLast + 1) ? _costs[i - 1] : float.MaxValue);
				byte b2 = 0;
				if (_index == 0 && i == 0)
				{
					num6 = 0f;
				}
				if (_index > 0 && i <= _previousLast && _costs[i] + _penalty < num6)
				{
					num6 = _costs[i] + _penalty;
					b2 = 1;
				}
				if (i > num3 && _nextCosts[i - 1] + _penalty < num6)
				{
					num6 = _nextCosts[i - 1] + _penalty;
					b2 = 2;
				}
				if (num6 > _maximumCost)
				{
					_nextCosts[i] = float.MaxValue;
					if (i > _previousLast + 1)
					{
						break;
					}
					continue;
				}
				Vector2 vector2 = _after[i];
				float num7 = vector.x - vector2.x;
				float num8 = vector.y - vector2.y;
				float num9 = num6 + (num7 * num7 + num8 * num8);
				if (num9 > _maximumCost)
				{
					_nextCosts[i] = float.MaxValue;
					if (i > _previousLast + 1)
					{
						break;
					}
				}
				else
				{
					_nextCosts[i] = num9;
					num4 = Mathf.Min(num4, i);
					num5 = i;
					_steps[_index * 65 + i] = b2;
				}
			}
			_previousFirst = num4;
			_previousLast = num5;
			float[] array = _costs;
			_costs = _nextCosts;
			_nextCosts = array;
		}
		int[] _matches = contourMatches;
		float[] _sums = contourSums;
		Array.Clear(_matches, 0, 65);
		Array.Clear(_sums, 0, 65);
		int _previousIndex = 64;
		int _currentIndex = 64;
		while (true)
		{
			if (BuildYieldDue())
			{
				yield return null;
			}
			_matches[_currentIndex]++;
			_sums[_currentIndex] += _previousIndex;
			if (_previousIndex == 0 && _currentIndex == 0)
			{
				break;
			}
			byte num10 = _steps[_previousIndex * 65 + _currentIndex];
			if (num10 != 2)
			{
				_previousIndex--;
			}
			if (num10 != 1)
			{
				_currentIndex--;
			}
		}
		_current.parameters = new float[65];
		for (int _index = 1; _index < 64; _index++)
		{
			if (BuildYieldDue())
			{
				yield return null;
			}
			float num11 = _sums[_index] / (float)Mathf.Max(1, _matches[_index]) / 64f;
			_current.parameters[_index] = Mathf.Lerp(num11, (float)_index / 64f, 0.15f);
		}
		_current.parameters[64] = 1f;
	}

	private IEnumerator ColliderProfileBuild(Bounds _bounds)
	{
		colliderContours.Clear();
		colliderProfilePerimeter = 0f;
		float _thickness = Mathf.Max(0.005f, buildSettings.radius * Mathf.Max(0.1f, buildSettings.wrapThicknessScale));
		colliderProfilePadding = _thickness + Mathf.Max(0f, buildSettings.wrapPadding);
		if (ColliderProfileRestore(_bounds, _thickness))
		{
			yield break;
		}
		List<float> _heights = profileHeights;
		_heights.Clear();
		float _minimum = _bounds.min.y - colliderProfilePadding + 0.0001f;
		float _maximum = _bounds.max.y + colliderProfilePadding - 0.0001f;
		int num = Mathf.Clamp(Mathf.CeilToInt((_maximum - _minimum) / Mathf.Max(0.02f, _thickness)) + 1, 8, 64);
		for (int i = 0; i < num; i++)
		{
			_heights.Add(Mathf.Lerp(_minimum, _maximum, (float)i / (float)(num - 1)));
		}
		foreach (ColliderShape _shape in colliderShapes)
		{
			if (BuildYieldDue())
			{
				yield return null;
			}
			_heights.Add(Mathf.Clamp(_shape.minY - colliderProfilePadding + 0.0001f, _minimum, _maximum));
			_heights.Add(_shape.minY);
			_heights.Add(_shape.center.y);
			_heights.Add(_shape.maxY);
			_heights.Add(Mathf.Clamp(_shape.maxY + colliderProfilePadding - 0.0001f, _minimum, _maximum));
		}
		_heights.Sort();
		float _previousHeight = float.MinValue;
		float _sliceMerge = Mathf.Max(0.0002f, _thickness * 0.35f);
		BuildResult<List<Vector2>> _sliceResult = new BuildResult<List<Vector2>>();
		foreach (float _height in _heights)
		{
			if (BuildYieldDue())
			{
				yield return null;
			}
			if (_height - _previousHeight < _sliceMerge)
			{
				continue;
			}
			_previousHeight = _height;
			yield return ColliderSliceBuild(_height, colliderProfilePadding, _sliceResult);
			List<Vector2> _points = _sliceResult.value;
			if (_points.Count < 3)
			{
				PolygonReturn(_points);
				continue;
			}
			ProfileContour _contour = new ProfileContour
			{
				height = _height,
				points = _points.ToArray(),
				distances = new float[_points.Count + 1]
			};
			for (int _index = 0; _index < _points.Count; _index++)
			{
				if (BuildYieldDue())
				{
					yield return null;
				}
				_contour.perimeter += Vector2.Distance(_points[_index], _points[(_index + 1) % _points.Count]);
				_contour.distances[_index + 1] = _contour.perimeter;
			}
			PolygonReturn(_points);
			if (_contour.perimeter < 1E-05f)
			{
				continue;
			}
			if (colliderContours.Count > 0)
			{
				ProfileContour _previous = colliderContours[colliderContours.Count - 1];
				float _bestScore = float.MaxValue;
				float _bestPhase = 0f;
				Vector2[] _previousSamples = profilePreviousSamples;
				Vector2[] _currentSamples = profileCurrentSamples;
				for (int j = 0; j < _previousSamples.Length; j++)
				{
					_previousSamples[j] = ContourPoint(_previous, (float)j / 16f);
				}
				for (int k = 0; k < _currentSamples.Length; k++)
				{
					_currentSamples[k] = ContourPoint(_contour, (float)k / 64f);
				}
				for (int _index = 0; _index < 64; _index++)
				{
					if (BuildYieldDue())
					{
						yield return null;
					}
					_contour.phase = (float)_index / 64f;
					float num2 = 0f;
					for (int l = 0; l < 16; l++)
					{
						num2 += (_previousSamples[l] - _currentSamples[(_index + l * 4) % 64]).sqrMagnitude;
					}
					if (!(num2 >= _bestScore))
					{
						_bestScore = num2;
						_bestPhase = _contour.phase;
					}
				}
				_contour.phase = _bestPhase;
				yield return ContourCorrespondence(_previous, _contour);
			}
			colliderProfilePerimeter = Mathf.Max(colliderProfilePerimeter, _contour.perimeter);
			colliderContours.Add(_contour);
		}
		ColliderProfileStore(_bounds, _thickness);
	}

	private static float WrapThickness(float _radius, float _thicknessScale)
	{
		return Mathf.Max(0.005f, _radius * Mathf.Max(0.1f, _thicknessScale));
	}

	internal static bool ColliderWrapCached(Rigidbody _targetRigidbody, float _radius, float _thicknessScale, float _wrapPadding)
	{
		float num = WrapThickness(_radius, _thicknessScale);
		float num2 = num + Mathf.Max(0f, _wrapPadding);
		foreach (ColliderWrapCache item in colliderWrapCache)
		{
			if (!(item.rigidbody != _targetRigidbody) && (bool)item.actorRoot && !(Mathf.Abs(item.thickness - num) > 1E-06f) && !(Mathf.Abs(item.padding - num2) > 1E-06f) && !((item.actorRoot.lossyScale - item.actorScale).sqrMagnitude > 1E-08f))
			{
				return true;
			}
		}
		return false;
	}

	private ColliderShape[] ColliderActorShapes()
	{
		Quaternion quaternion = Quaternion.Inverse(buildActorRotation);
		ColliderShape[] array = new ColliderShape[colliderShapes.Count];
		for (int i = 0; i < colliderShapes.Count; i++)
		{
			ColliderShape colliderShape = colliderShapes[i];
			array[i] = new ColliderShape
			{
				kind = colliderShape.kind,
				center = quaternion * (colliderShape.center - buildActorPosition),
				axisX = quaternion * colliderShape.axisX,
				axisY = quaternion * colliderShape.axisY,
				axisZ = quaternion * colliderShape.axisZ,
				extents = colliderShape.extents,
				radius = colliderShape.radius,
				halfLength = colliderShape.halfLength
			};
		}
		return array;
	}

	private bool ColliderActorShapesMatch(ColliderShape[] _cached, ColliderShape[] _shapes)
	{
		if (_cached == null || _cached.Length != _shapes.Length)
		{
			return false;
		}
		for (int i = 0; i < _shapes.Length; i++)
		{
			ColliderShape colliderShape = _cached[i];
			ColliderShape colliderShape2 = _shapes[i];
			if (colliderShape.kind != colliderShape2.kind || (colliderShape.center - colliderShape2.center).sqrMagnitude > 1E-06f || (colliderShape.axisX - colliderShape2.axisX).sqrMagnitude > 1E-06f || (colliderShape.axisY - colliderShape2.axisY).sqrMagnitude > 1E-06f || (colliderShape.axisZ - colliderShape2.axisZ).sqrMagnitude > 1E-06f || (colliderShape.extents - colliderShape2.extents).sqrMagnitude > 1E-06f || Mathf.Abs(colliderShape.radius - colliderShape2.radius) > 0.001f || Mathf.Abs(colliderShape.halfLength - colliderShape2.halfLength) > 0.001f)
			{
				return false;
			}
		}
		return true;
	}

	private bool ColliderWrapRestore(ColliderShape[] _actorShapes, BuildResult<Bounds> _result)
	{
		if (_actorShapes == null)
		{
			return false;
		}
		float num = WrapThickness(buildSettings.radius, buildSettings.wrapThicknessScale);
		float num2 = num + Mathf.Max(0f, buildSettings.wrapPadding);
		for (int num3 = SemiTentacleCocoon.colliderWrapCache.Count - 1; num3 >= 0; num3--)
		{
			ColliderWrapCache colliderWrapCache = SemiTentacleCocoon.colliderWrapCache[num3];
			if (!(colliderWrapCache.rigidbody != targetRigidbody) && colliderWrapCache.shapes != null && !(Mathf.Abs(colliderWrapCache.thickness - num) > 1E-06f) && !(Mathf.Abs(colliderWrapCache.padding - num2) > 1E-06f) && !((colliderWrapCache.actorScale - buildActorScale).sqrMagnitude > 1E-08f) && ColliderActorShapesMatch(colliderWrapCache.actorShapes, _actorShapes))
			{
				actorToWrapMetric = colliderWrapCache.actorToWrapMetric;
				wrapMetricToActor = colliderWrapCache.wrapMetricToActor;
				wrapOrigin = colliderWrapCache.wrapOrigin;
				wrapRotation = colliderWrapCache.wrapRotation;
				wrapInverseRotation = Quaternion.Inverse(wrapRotation);
				colliderShapes.Clear();
				colliderShapes.AddRange(colliderWrapCache.shapes);
				colliderContours.Clear();
				colliderContours.AddRange(colliderWrapCache.contours);
				colliderProfilePadding = colliderWrapCache.padding;
				colliderProfilePerimeter = colliderWrapCache.perimeter;
				_result.value = colliderWrapCache.bounds;
				SemiTentacleCocoon.colliderWrapCache.RemoveAt(num3);
				SemiTentacleCocoon.colliderWrapCache.Add(colliderWrapCache);
				return true;
			}
		}
		return false;
	}

	private void ColliderWrapStore(ColliderShape[] _actorShapes, Bounds _bounds)
	{
		for (int num = SemiTentacleCocoon.colliderWrapCache.Count - 1; num >= 0; num--)
		{
			ColliderWrapCache colliderWrapCache = SemiTentacleCocoon.colliderWrapCache[num];
			if (!colliderWrapCache.rigidbody || colliderWrapCache.rigidbody == targetRigidbody)
			{
				SemiTentacleCocoon.colliderWrapCache.RemoveAt(num);
			}
		}
		if (SemiTentacleCocoon.colliderWrapCache.Count >= 32)
		{
			SemiTentacleCocoon.colliderWrapCache.RemoveAt(0);
		}
		float num2 = WrapThickness(buildSettings.radius, buildSettings.wrapThicknessScale);
		bool flag = _actorShapes != null && colliderContours.Count > 0;
		SemiTentacleCocoon.colliderWrapCache.Add(new ColliderWrapCache
		{
			rigidbody = targetRigidbody,
			actorRoot = actorRoot,
			actorScale = buildActorScale,
			thickness = num2,
			padding = num2 + Mathf.Max(0f, buildSettings.wrapPadding),
			actorShapes = (flag ? _actorShapes : null),
			actorToWrapMetric = actorToWrapMetric,
			wrapMetricToActor = wrapMetricToActor,
			wrapOrigin = wrapOrigin,
			wrapRotation = wrapRotation,
			bounds = _bounds,
			shapes = (flag ? colliderShapes.ToArray() : null),
			contours = (flag ? colliderContours.ToArray() : null),
			perimeter = colliderProfilePerimeter
		});
	}

	private bool ColliderProfileRestore(Bounds _bounds, float _thickness)
	{
		lock (colliderProfileCache)
		{
			return ColliderProfileCacheRestore(_bounds, _thickness);
		}
	}

	private bool ColliderProfileCacheRestore(Bounds _bounds, float _thickness)
	{
		for (int num = SemiTentacleCocoon.colliderProfileCache.Count - 1; num >= 0; num--)
		{
			ColliderProfileCache colliderProfileCache = SemiTentacleCocoon.colliderProfileCache[num];
			if (colliderProfileCache.shapes.Length == colliderShapes.Count && !(Mathf.Abs(colliderProfileCache.thickness - _thickness) > 1E-06f) && !(Mathf.Abs(colliderProfileCache.padding - colliderProfilePadding) > 1E-06f) && !((colliderProfileCache.bounds.center - _bounds.center).sqrMagnitude > 1E-08f) && !((colliderProfileCache.bounds.extents - _bounds.extents).sqrMagnitude > 1E-08f))
			{
				bool flag = true;
				for (int i = 0; i < colliderShapes.Count; i++)
				{
					ColliderShape colliderShape = colliderShapes[i];
					ColliderShape colliderShape2 = colliderProfileCache.shapes[i];
					if (colliderShape2.kind != colliderShape.kind || (colliderShape2.center - colliderShape.center).sqrMagnitude > 1E-08f || Mathf.Abs(colliderShape2.radius - colliderShape.radius) > 1E-06f || Mathf.Abs(colliderShape2.halfLength - colliderShape.halfLength) > 1E-06f || (colliderShape2.axisY * colliderShape2.halfLength - colliderShape.axisY * colliderShape.halfLength).sqrMagnitude > 1E-08f || (colliderShape2.axisX * colliderShape2.extents.x - colliderShape.axisX * colliderShape.extents.x).sqrMagnitude > 1E-08f || (colliderShape2.axisY * colliderShape2.extents.y - colliderShape.axisY * colliderShape.extents.y).sqrMagnitude > 1E-08f || (colliderShape2.axisZ * colliderShape2.extents.z - colliderShape.axisZ * colliderShape.extents.z).sqrMagnitude > 1E-08f)
					{
						flag = false;
						break;
					}
				}
				if (flag)
				{
					colliderProfilePerimeter = colliderProfileCache.perimeter;
					colliderContours.AddRange(colliderProfileCache.contours);
					SemiTentacleCocoon.colliderProfileCache.RemoveAt(num);
					SemiTentacleCocoon.colliderProfileCache.Add(colliderProfileCache);
					return true;
				}
			}
		}
		return false;
	}

	private void ColliderProfileStore(Bounds _bounds, float _thickness)
	{
		if (colliderContours.Count == 0)
		{
			return;
		}
		lock (colliderProfileCache)
		{
			ColliderProfileCacheStore(_bounds, _thickness);
		}
	}

	private void ColliderProfileCacheStore(Bounds _bounds, float _thickness)
	{
		ColliderShape[] array = new ColliderShape[colliderShapes.Count];
		for (int i = 0; i < colliderShapes.Count; i++)
		{
			ColliderShape colliderShape = colliderShapes[i];
			array[i] = new ColliderShape
			{
				kind = colliderShape.kind,
				center = colliderShape.center,
				axisX = colliderShape.axisX,
				axisY = colliderShape.axisY,
				axisZ = colliderShape.axisZ,
				extents = colliderShape.extents,
				radius = colliderShape.radius,
				halfLength = colliderShape.halfLength,
				minY = colliderShape.minY,
				maxY = colliderShape.maxY
			};
		}
		if (colliderProfileCache.Count >= 32)
		{
			colliderProfileCache.RemoveAt(0);
		}
		colliderProfileCache.Add(new ColliderProfileCache
		{
			bounds = _bounds,
			thickness = _thickness,
			padding = colliderProfilePadding,
			perimeter = colliderProfilePerimeter,
			shapes = array,
			contours = colliderContours.ToArray()
		});
	}

	private void ColliderProfileRows(float _height, out int _lower, out int _upper, out float _blend)
	{
		_lower = 0;
		_upper = colliderContours.Count - 1;
		while (_upper - _lower > 1)
		{
			int num = (_lower + _upper) / 2;
			if (colliderContours[num].height <= _height)
			{
				_lower = num;
			}
			else
			{
				_upper = num;
			}
		}
		_blend = Mathf.InverseLerp(colliderContours[_lower].height, colliderContours[_upper].height, _height);
	}

	private float ColliderProfileArc(Vector2 _from, Vector2 _to)
	{
		if (!colliderProfileEnabled || colliderContours.Count == 0)
		{
			return 0f;
		}
		ColliderProfileRows(Mathf.Min(_from.x, _to.x), out var _lower, out var _upper, out var _blend);
		ColliderProfileRows(Mathf.Max(_from.x, _to.x), out _upper, out var _upper2, out _blend);
		float num = _from.y / (MathF.PI * 2f);
		float num2 = _to.y / (MathF.PI * 2f);
		float result = 0f;
		for (int i = _lower; i <= _upper2; i++)
		{
			ProfileContour profileContour = colliderContours[i];
			float num3 = Mathf.Floor(num) + ContourPhase(profileContour, num);
			float num4 = Mathf.Floor(num2) + ContourPhase(profileContour, num2);
			result = Mathf.Max(result, Mathf.Abs(num4 - num3) * profileContour.perimeter);
		}
		return result;
	}

	private Vector3 ColliderProfilePoint(float _height, float _angle, out Vector3 _outward)
	{
		ColliderProfileRows(_height, out var _lower, out var _upper, out var _blend);
		float num = _angle / (MathF.PI * 2f);
		Vector2 vector = Vector2.Lerp(ContourPoint(colliderContours[_lower], num), ContourPoint(colliderContours[_upper], num), _blend);
		Vector3 vector2 = new Vector3(vector.x, Mathf.Clamp(_height, colliderContours[0].height, colliderContours[colliderContours.Count - 1].height), vector.y);
		Vector2 vector3 = Vector2.Lerp(ContourPoint(colliderContours[_lower], num - 0.0001f), ContourPoint(colliderContours[_upper], num - 0.0001f), _blend);
		Vector2 vector4 = Vector2.Lerp(ContourPoint(colliderContours[_lower], num + 0.0001f), ContourPoint(colliderContours[_upper], num + 0.0001f), _blend) - vector3;
		Vector3 _normal = new Vector3(vector4.y, 0f, 0f - vector4.x);
		_outward = _normal.normalized;
		float num2 = ColliderProfileDistance(vector2, out var _normal2);
		if (num2 < colliderProfilePadding - 1E-05f)
		{
			Vector3 vector5 = ColliderProfileDirection(vector2);
			if (vector5.sqrMagnitude < 0.0001f)
			{
				vector5 = ((_outward.sqrMagnitude > 0.0001f) ? _outward : _normal2);
			}
			float num3 = 0f;
			for (int i = 0; i < 128; i++)
			{
				float num4 = colliderProfilePadding - ColliderProfileDistance(vector2 + vector5 * num3, out _normal);
				if (num4 < 1E-05f)
				{
					break;
				}
				num3 += num4;
			}
			vector2 += vector5 * (num3 + 2E-05f);
			num2 = ColliderProfileDistance(vector2, out _normal2);
		}
		if (num2 < colliderProfilePadding * 1.5f)
		{
			_outward = _normal2;
		}
		return vector2;
	}

	private Vector3 ColliderProfileDirection(Vector3 _point)
	{
		float num = float.MaxValue;
		ColliderShape colliderShape = null;
		Vector3 _normal = Vector3.zero;
		if (colliderShapes.Count == 1)
		{
			colliderShape = colliderShapes[0];
			num = ColliderShapeDistance(colliderShape, _point, out _normal);
		}
		else
		{
			foreach (ColliderShape colliderShape2 in colliderShapes)
			{
				if (!(_point.y - colliderShape2.maxY >= num) && !(colliderShape2.minY - _point.y >= num) && !ColliderShapeBeyond(colliderShape2, _point, num))
				{
					float num2 = ColliderShapeDistanceOnly(colliderShape2, _point);
					if (!(num2 >= num))
					{
						num = num2;
						colliderShape = colliderShape2;
					}
				}
			}
			if (colliderShape == null)
			{
				return _normal;
			}
			ColliderShapeDistance(colliderShape, _point, out _normal);
		}
		if (colliderShape.kind == 0 && num < 0f)
		{
			Vector3 lhs = _point - colliderShape.center;
			Vector3 zero = Vector3.zero;
			float num3 = float.MinValue;
			for (int i = 0; i < 3; i++)
			{
				zero[i] = Mathf.Abs(Vector3.Dot(lhs, i switch
				{
					1 => colliderShape.axisY, 
					0 => colliderShape.axisX, 
					_ => colliderShape.axisZ, 
				})) - colliderShape.extents[i];
				num3 = Mathf.Max(num3, zero[i]);
			}
			_normal = Vector3.zero;
			for (int j = 0; j < 3; j++)
			{
				float num4 = Mathf.Exp((zero[j] - num3) / Mathf.Max(0.001f, colliderProfilePadding * 0.5f));
				Vector3 vector = j switch
				{
					1 => colliderShape.axisY, 
					0 => colliderShape.axisX, 
					_ => colliderShape.axisZ, 
				};
				_normal += vector * (Mathf.Sign(Vector3.Dot(lhs, vector)) * num4);
			}
		}
		return _normal.normalized;
	}

	private float ColliderProfileDistance(Vector3 _point, out Vector3 _normal)
	{
		if (colliderShapes.Count == 1)
		{
			return ColliderShapeDistance(colliderShapes[0], _point, out _normal);
		}
		float num = float.MaxValue;
		ColliderShape colliderShape = null;
		_normal = Vector3.up;
		foreach (ColliderShape colliderShape2 in colliderShapes)
		{
			if (!(_point.y - colliderShape2.maxY >= num) && !(colliderShape2.minY - _point.y >= num) && !ColliderShapeBeyond(colliderShape2, _point, num))
			{
				float num2 = ColliderShapeDistanceOnly(colliderShape2, _point);
				if (!(num2 >= num))
				{
					num = num2;
					colliderShape = colliderShape2;
				}
			}
		}
		if (colliderShape != null)
		{
			ColliderShapeDistance(colliderShape, _point, out _normal);
		}
		return num;
	}

	private float ColliderProfileAngle(float _height, Vector2 _point)
	{
		if (colliderContours.Count == 0)
		{
			return 0f;
		}
		ColliderProfileRows(_height, out var _lower, out var _upper, out var _blend);
		ProfileContour profileContour = colliderContours[(_blend < 0.5f) ? _lower : _upper];
		float num = float.MaxValue;
		float phase = 0f;
		for (int i = 0; i < profileContour.points.Length; i++)
		{
			Vector2 vector = profileContour.points[i];
			Vector2 vector2 = profileContour.points[(i + 1) % profileContour.points.Length] - vector;
			float num2 = ((vector2.sqrMagnitude > 1E-07f) ? Mathf.Clamp01(Vector2.Dot(_point - vector, vector2) / vector2.sqrMagnitude) : 0f);
			float sqrMagnitude = (vector + vector2 * num2 - _point).sqrMagnitude;
			if (!(sqrMagnitude >= num))
			{
				num = sqrMagnitude;
				phase = (profileContour.distances[i] + vector2.magnitude * num2) / profileContour.perimeter - profileContour.phase;
			}
		}
		return ContourMaterialPhase(profileContour, phase) * MathF.PI * 2f;
	}

	private IEnumerator BuildSurfaceProfile(Bounds _bounds)
	{
		if (colliderProfileEnabled)
		{
			yield return ColliderProfileBuild(_bounds);
			yield break;
		}
		float _thickness = Mathf.Max(0.005f, buildSettings.radius * Mathf.Max(0.1f, buildSettings.wrapThicknessScale));
		profileHeightCount = Mathf.Clamp(Mathf.CeilToInt(_bounds.size.y / Mathf.Max(0.02f, _thickness)) + 1, 8, 64);
		float num = Mathf.Max(_bounds.extents.x, _bounds.extents.z);
		profileAngleCount = Mathf.Clamp(Mathf.CeilToInt(num * MathF.PI * 2f / Mathf.Max(0.04f, _thickness * 2f)), 16, 48);
		ProfileDirectionsBuild();
		profileCenters = new Vector2[profileHeightCount];
		profileSupports = new float[profileHeightCount * profileAngleCount];
		float _sliceHeight = _bounds.size.y / (float)Mathf.Max(1, profileHeightCount - 1);
		float _sliceWindow = _thickness + _sliceHeight * 0.5f;
		float[] _minimumX = new float[profileHeightCount];
		float[] _maximumX = new float[profileHeightCount];
		float[] _minimumZ = new float[profileHeightCount];
		float[] _maximumZ = new float[profileHeightCount];
		bool[] _valid = new bool[profileHeightCount];
		for (int i = 0; i < profileHeightCount; i++)
		{
			_minimumX[i] = float.MaxValue;
			_maximumX[i] = float.MinValue;
			_minimumZ[i] = float.MaxValue;
			_maximumZ[i] = float.MinValue;
		}
		int _sampleIndex = 0;
		foreach (Vector3 surfaceSample in surfaceSamples)
		{
			ProfileSliceRange(surfaceSample.y, _bounds, _sliceHeight, _sliceWindow, out var _first, out var _last);
			for (int j = _first; j <= _last; j++)
			{
				_minimumX[j] = ((_minimumX[j] < surfaceSample.x) ? _minimumX[j] : surfaceSample.x);
				_maximumX[j] = ((_maximumX[j] > surfaceSample.x) ? _maximumX[j] : surfaceSample.x);
				_minimumZ[j] = ((_minimumZ[j] < surfaceSample.z) ? _minimumZ[j] : surfaceSample.z);
				_maximumZ[j] = ((_maximumZ[j] > surfaceSample.z) ? _maximumZ[j] : surfaceSample.z);
				_valid[j] = true;
			}
			int num2 = _sampleIndex + 1;
			_sampleIndex = num2;
			if ((num2 & 0x3F) == 0)
			{
				yield return null;
			}
		}
		yield return null;
		ProfileSliceGapFill(_minimumX, _valid);
		ProfileSliceGapFill(_maximumX, _valid);
		ProfileSliceGapFill(_minimumZ, _valid);
		ProfileSliceGapFill(_maximumZ, _valid);
		for (int k = 0; k < profileHeightCount; k++)
		{
			profileCenters[k] = ((_minimumX[k] <= _maximumX[k]) ? new Vector2((_minimumX[k] + _maximumX[k]) * 0.5f, (_minimumZ[k] + _maximumZ[k]) * 0.5f) : new Vector2(_bounds.center.x, _bounds.center.z));
		}
		Vector2[] _smoothedCenters = new Vector2[profileHeightCount];
		for (int _iteration = 0; _iteration < 2; _iteration++)
		{
			for (int l = 0; l < profileHeightCount; l++)
			{
				Vector2 vector = profileCenters[Mathf.Max(0, l - 1)];
				Vector2 vector2 = profileCenters[Mathf.Min(profileHeightCount - 1, l + 1)];
				_smoothedCenters[l] = Vector2.Lerp(profileCenters[l], (vector + profileCenters[l] + vector2) / 3f, 0.35f);
			}
			Vector2[] array = profileCenters;
			profileCenters = _smoothedCenters;
			_smoothedCenters = array;
			yield return null;
		}
		_sampleIndex = 0;
		foreach (Vector3 surfaceSample2 in surfaceSamples)
		{
			ProfileSliceRange(surfaceSample2.y, _bounds, _sliceHeight, _sliceWindow, out var _first2, out var _last2);
			for (int m = _first2; m <= _last2; m++)
			{
				float num3 = _bounds.min.y + (float)m * _sliceHeight;
				float num4 = Mathf.Max(0f, Mathf.Abs(surfaceSample2.y - num3) - _sliceHeight * 0.5f);
				float num5 = _thickness - Mathf.Sqrt(Mathf.Max(0f, _thickness * _thickness - num4 * num4));
				Vector2 lhs = new Vector2(surfaceSample2.x, surfaceSample2.z) - profileCenters[m];
				int num6 = m * profileAngleCount;
				for (int n = 0; n < profileAngleCount; n++)
				{
					float num7 = Vector2.Dot(lhs, profileDirections[n]) - num5;
					float num8 = ((0f > num7) ? 0f : num7);
					if (num8 > profileSupports[num6 + n])
					{
						profileSupports[num6 + n] = num8;
					}
				}
			}
			int num2 = _sampleIndex + 1;
			_sampleIndex = num2;
			if ((num2 & 0x3F) == 0)
			{
				yield return null;
			}
		}
		yield return null;
		ProfileSupportsGapFill(_valid);
		float num9 = Mathf.Max(0f, buildSettings.wrapPadding) + _thickness;
		for (int num10 = 0; num10 < profileSupports.Length; num10++)
		{
			profileSupports[num10] += num9;
		}
		yield return null;
		ProfileSmoothLift(_thickness);
		yield return null;
	}

	private void ProfileSliceRange(float _y, Bounds _bounds, float _sliceHeight, float _sliceWindow, out int _first, out int _last)
	{
		float num = _y - _bounds.min.y;
		_first = Mathf.Clamp(Mathf.CeilToInt((num - _sliceWindow) / _sliceHeight), 0, profileHeightCount - 1);
		_last = Mathf.Clamp(Mathf.FloorToInt((num + _sliceWindow) / _sliceHeight), 0, profileHeightCount - 1);
	}

	private void ProfileSliceGapFill(float[] _values, bool[] _valid)
	{
		for (int i = 0; i < profileHeightCount; i++)
		{
			if (_valid[i])
			{
				continue;
			}
			ProfileValidNeighbors(i, _valid, out var _below, out var _above);
			if (_below >= 0 || _above >= 0)
			{
				if (_below < 0)
				{
					_values[i] = _values[_above];
				}
				else if (_above < 0)
				{
					_values[i] = _values[_below];
				}
				else
				{
					_values[i] = Mathf.Lerp(_values[_below], _values[_above], (float)(i - _below) / (float)(_above - _below));
				}
			}
		}
	}

	private void ProfileSupportsGapFill(bool[] _valid)
	{
		for (int i = 0; i < profileHeightCount; i++)
		{
			if (_valid[i])
			{
				continue;
			}
			ProfileValidNeighbors(i, _valid, out var _below, out var _above);
			if (_below < 0 && _above < 0)
			{
				continue;
			}
			int num = i * profileAngleCount;
			int num2 = Mathf.Max(0, _below) * profileAngleCount;
			int num3 = Mathf.Max(0, _above) * profileAngleCount;
			for (int j = 0; j < profileAngleCount; j++)
			{
				Vector2 rhs = profileDirections[j];
				float num4 = ((_below < 0) ? 0f : (profileSupports[num2 + j] + Vector2.Dot(profileCenters[_below] - profileCenters[i], rhs)));
				float num5 = ((_above < 0) ? 0f : (profileSupports[num3 + j] + Vector2.Dot(profileCenters[_above] - profileCenters[i], rhs)));
				if (_below < 0)
				{
					profileSupports[num + j] = Mathf.Max(0f, num5);
				}
				else if (_above < 0)
				{
					profileSupports[num + j] = Mathf.Max(0f, num4);
				}
				else
				{
					profileSupports[num + j] = Mathf.Max(0f, Mathf.Lerp(num4, num5, (float)(i - _below) / (float)(_above - _below)));
				}
			}
		}
	}

	private void ProfileValidNeighbors(int _height, bool[] _valid, out int _below, out int _above)
	{
		_below = -1;
		_above = -1;
		for (int num = _height - 1; num >= 0; num--)
		{
			if (_valid[num])
			{
				_below = num;
				break;
			}
		}
		for (int i = _height + 1; i < profileHeightCount; i++)
		{
			if (_valid[i])
			{
				_above = i;
				break;
			}
		}
	}

	private void ProfileSmoothLift(float _thickness)
	{
		float[] array = new float[profileSupports.Length];
		for (int i = 0; i < profileHeightCount; i++)
		{
			for (int j = 0; j < profileAngleCount; j++)
			{
				int num = i * profileAngleCount + j;
				int num2 = i * profileAngleCount + (j + profileAngleCount - 1) % profileAngleCount;
				int num3 = i * profileAngleCount + (j + 1) % profileAngleCount;
				int num4 = Mathf.Max(0, i - 1);
				int num5 = Mathf.Min(profileHeightCount - 1, i + 1);
				Vector2 rhs = profileDirections[j];
				float num6 = profileSupports[num4 * profileAngleCount + j] + Vector2.Dot(profileCenters[num4] - profileCenters[i], rhs);
				float num7 = profileSupports[num5 * profileAngleCount + j] + Vector2.Dot(profileCenters[num5] - profileCenters[i], rhs);
				float num8 = Mathf.Clamp(((profileSupports[num] * 2f + profileSupports[num2] + profileSupports[num3] + num6 + num7) / 6f - profileSupports[num]) * 0.6f, 0f, _thickness * 0.2f);
				array[num] = profileSupports[num] + num8;
			}
		}
		profileSupports = array;
	}

	private Vector2 ProfileCenter(float _y, Bounds _bounds)
	{
		if (colliderProfileEnabled && colliderContours.Count > 0)
		{
			ColliderProfileRows(_y, out var _lower, out var _upper, out var _blend);
			return Vector2.Lerp(ContourCenter(colliderContours[_lower].points), ContourCenter(colliderContours[_upper].points), _blend);
		}
		if (profileCenters == null || profileCenters.Length == 0)
		{
			return new Vector2(_bounds.center.x, _bounds.center.z);
		}
		float num = Mathf.InverseLerp(_bounds.min.y, _bounds.max.y, Mathf.Clamp(_y, _bounds.min.y, _bounds.max.y)) * (float)(profileHeightCount - 1);
		int num2 = Mathf.Clamp(Mathf.FloorToInt(num), 0, profileHeightCount - 1);
		int num3 = Mathf.Min(profileHeightCount - 1, num2 + 1);
		return Vector2.Lerp(profileCenters[num2], profileCenters[num3], num - (float)num2);
	}

	private float ProfileRadius(float _y, float _angle, Bounds _bounds)
	{
		if (profileSupports == null || profileSupports.Length == 0)
		{
			return Mathf.Max(_bounds.extents.x, _bounds.extents.z);
		}
		float num = Mathf.InverseLerp(_bounds.min.y, _bounds.max.y, Mathf.Clamp(_y, _bounds.min.y, _bounds.max.y)) * (float)(profileHeightCount - 1);
		int num2 = Mathf.Clamp(Mathf.FloorToInt(num), 0, profileHeightCount - 1);
		int num3 = Mathf.Min(profileHeightCount - 1, num2 + 1);
		float t = num - (float)num2;
		Vector2 lhs = new Vector2(Mathf.Cos(_angle), Mathf.Sin(_angle));
		float result = float.MaxValue;
		for (int i = 0; i < profileAngleCount; i++)
		{
			float num4 = Vector2.Dot(lhs, profileDirections[i]);
			if (!(num4 <= 0.0001f))
			{
				float num5 = Mathf.Lerp(profileSupports[num2 * profileAngleCount + i], profileSupports[num3 * profileAngleCount + i], t);
				result = Mathf.Min(result, num5 / num4);
			}
		}
		return result;
	}

	private Vector3 ProfilePoint(float _y, float _angle, Bounds _bounds, float _capHeight, out Vector3 _outward)
	{
		if (colliderProfileEnabled && colliderContours.Count > 0)
		{
			return ColliderProfilePoint(_y, _angle, out _outward);
		}
		float num = 1f;
		float y = 0f;
		if (_y > _bounds.max.y)
		{
			float num2 = Mathf.Clamp01((_y - _bounds.max.y) / Mathf.Max(0.001f, _capHeight));
			num = Mathf.Sqrt(Mathf.Max(0f, 1f - num2 * num2));
			y = num2;
		}
		else if (_y < _bounds.min.y)
		{
			float num3 = Mathf.Clamp01((_bounds.min.y - _y) / Mathf.Max(0.001f, _capHeight));
			num = Mathf.Sqrt(Mathf.Max(0f, 1f - num3 * num3));
			y = 0f - num3;
		}
		float y2 = Mathf.Clamp(_y, _bounds.min.y, _bounds.max.y);
		Vector2 vector = ProfileCenter(y2, _bounds);
		Vector2 vector2 = new Vector2(Mathf.Cos(_angle), Mathf.Sin(_angle));
		float num4 = ProfileRadius(y2, _angle, _bounds) * num;
		_outward = new Vector3(vector2.x * num, y, vector2.y * num).normalized;
		return new Vector3(vector.x + vector2.x * num4, _y, vector.y + vector2.y * num4);
	}

	private void GatherCocoonBones()
	{
		cocoonBones.Clear();
		BonePropertiesReset();
		AddCocoonBone(actorRoot);
		cocoonBones[0].bounds = bindBounds;
		moverSortScratch.Clear();
		foreach (CocoonMover mover in movers)
		{
			mover.boneIndex = -1;
			if ((bool)mover.transform && !(mover.transform == actorRoot) && mover.sampleCount > 0)
			{
				moverSortScratch.Add(mover);
			}
		}
		moverSortScratch.Sort((CocoonMover _a, CocoonMover _b) => _b.bounds.size.sqrMagnitude.CompareTo(_a.bounds.size.sqrMagnitude));
		int num = Mathf.Clamp(buildSettings.wrapBoneCount, 4, 8);
		foreach (CocoonMover item in moverSortScratch)
		{
			if (cocoonBones.Count >= num)
			{
				break;
			}
			AddCocoonBone(item.transform);
			int num2 = cocoonBones.Count - 1;
			cocoonBones[num2].bounds = item.bounds;
			item.boneIndex = num2;
		}
		foreach (CocoonMover item2 in moverSortScratch)
		{
			if (item2.boneIndex >= 0)
			{
				continue;
			}
			int num3 = 0;
			Transform parent = item2.transform.parent;
			while ((bool)parent)
			{
				int num4 = CocoonBoneIndex(parent);
				if (num4 >= 0)
				{
					num3 = num4;
					break;
				}
				if (parent == actorRoot)
				{
					break;
				}
				parent = parent.parent;
			}
			item2.boneIndex = num3;
			if (num3 > 0)
			{
				cocoonBones[num3].bounds.Encapsulate(item2.bounds.min);
				cocoonBones[num3].bounds.Encapsulate(item2.bounds.max);
			}
		}
	}

	private void AddCocoonBone(Transform _boneTransform)
	{
		if ((bool)_boneTransform && CocoonBoneIndex(_boneTransform) < 0)
		{
			Matrix4x4 matrix4x = actorRoot.worldToLocalMatrix * _boneTransform.localToWorldMatrix;
			Vector3 vector = matrix4x.MultiplyPoint3x4(Vector3.zero);
			cocoonBones.Add(new CocoonBone
			{
				transform = _boneTransform,
				inverseBind = matrix4x.inverse,
				bindPosition = vector,
				bounds = new Bounds(vector, Vector3.zero)
			});
		}
	}

	private int CocoonBoneIndex(Transform _boneTransform)
	{
		for (int i = 0; i < cocoonBones.Count; i++)
		{
			if (cocoonBones[i].transform == _boneTransform)
			{
				return i;
			}
		}
		return -1;
	}

	private void BoneWeights(Vector3 _position, out Vector4 _indices, out Vector4 _weights)
	{
		int num = -1;
		float num2 = float.MaxValue;
		for (int i = 1; i < cocoonBones.Count; i++)
		{
			float num3 = DistancePointBoundsSquared(_position, cocoonBones[i].bounds);
			if (!(num3 >= num2))
			{
				num2 = num3;
				num = i;
			}
		}
		if (num < 0)
		{
			_indices = Vector4.zero;
			_weights = new Vector4(1f, 0f, 0f, 0f);
		}
		else
		{
			float num4 = boneFalloffSquared / (num2 + boneFalloffSquared) * 0.82f;
			_indices = new Vector4(num, 0f, 0f, 0f);
			_weights = new Vector4(num4, 1f - num4, 0f, 0f);
		}
	}

	private float DistancePointBoundsSquared(Vector3 _point, Bounds _bounds)
	{
		Vector3 vector = _bounds.ClosestPoint(_point);
		return (_point - vector).sqrMagnitude;
	}

	private IEnumerator BuildMesh(Bounds _bounds, Vector3 _grabLocalPosition, Vector3 _approachLocalPosition, BuildResult<bool> _result)
	{
		_result.value = false;
		float _thickness = Mathf.Max(0.005f, buildSettings.radius * Mathf.Max(0.1f, buildSettings.wrapThicknessScale));
		float num = Mathf.Max(buildSettings.radius * 2f, bindBounds.extents.magnitude * 0.08f);
		boneFalloffSquared = num * num;
		bindShape = CageShape(_bounds);
		float _capHeight = bindShape.z;
		float _startY = Mathf.Clamp(_grabLocalPosition.y, _bounds.min.y, _bounds.max.y);
		Vector2 vector = ProfileCenter(_startY, _bounds);
		Vector2 vector2 = new Vector2(_grabLocalPosition.x - vector.x, _grabLocalPosition.z - vector.y);
		if (vector2.sqrMagnitude <= 0.0001f)
		{
			vector2 = new Vector2(_approachLocalPosition.x - vector.x, _approachLocalPosition.z - vector.y);
		}
		if (vector2.sqrMagnitude <= 0.0001f)
		{
			vector2 = Vector2.up;
		}
		float _startAngle = Mathf.Atan2(vector2.y, vector2.x);
		if (colliderProfileEnabled)
		{
			_startAngle = ColliderProfileAngle(_startY, new Vector2(_grabLocalPosition.x, _grabLocalPosition.z));
		}
		Vector3 vector3 = buildOwnerScale;
		float num2 = Mathf.Max(Mathf.Abs(vector3.x), Mathf.Abs(vector3.y), Mathf.Abs(vector3.z));
		if (!colliderProfileEnabled)
		{
			Vector3 vector4 = buildActorScale;
			num2 /= Mathf.Max(0.0001f, Mathf.Abs(vector4.x), Mathf.Abs(vector4.y), Mathf.Abs(vector4.z));
		}
		attachmentThicknessScale = buildSettings.radius * BranchRadiusScale(1f) * num2 / _thickness;
		Vector3 vector5 = ProfilePoint(_startY, _startAngle, _bounds, _capHeight, out var _outward);
		attachmentOffset = _grabLocalPosition - (vector5 + _outward * ((attachmentThicknessScale - 1f) * _thickness));
		float num3 = _thickness * 2f * Mathf.Clamp(buildSettings.wrapSpacing, 0.55f, 0.95f);
		float _randomness = Mathf.Clamp01(buildSettings.wrapRandomness);
		num3 *= Mathf.Lerp(1f, WrapRandomRange(0.9f, 1f), _randomness);
		float _windingDirection = ((_randomness > 0f && WrapRandomValue() < 0.5f) ? (-1f) : 1f);
		float _topOrganicSeed = WrapRandomRange(1f, 999f);
		float _bottomOrganicSeed = WrapRandomRange(1001f, 1999f);
		float _topEndY = _bounds.max.y + _capHeight;
		float _bottomEndY = _bounds.min.y - _capHeight;
		float _topDistance = Mathf.Abs(_topEndY - _startY);
		float _bottomDistance = Mathf.Abs(_bottomEndY - _startY);
		float _desiredTopTurns = BranchTurnCount(_topDistance, num3);
		float _desiredBottomTurns = BranchTurnCount(_bottomDistance, num3);
		BuildResult<float> _turnScaleResult = new BuildResult<float>();
		yield return WrapTurnScale(_bounds, _startY, _topEndY, _bottomEndY, _startAngle, _capHeight, _thickness, _windingDirection, _randomness, _topOrganicSeed, _bottomOrganicSeed, _desiredTopTurns, _desiredBottomTurns, Mathf.Max(0f, buildSettings.wrapMaxLength), _turnScaleResult);
		float value = _turnScaleResult.value;
		if (colliderProfileEnabled && ((topBranchPath != null && topBranchPath.routeRejectCount > 0) || (bottomBranchPath != null && bottomBranchPath.routeRejectCount > 0)))
		{
			yield break;
		}
		float turns = Mathf.Max(0.25f, _desiredTopTurns * value);
		float _bottomTurns = Mathf.Max(0.25f, _desiredBottomTurns * value);
		float pitch = BranchPitch(_topDistance, turns);
		float _bottomPitch = BranchPitch(_bottomDistance, _bottomTurns);
		int num4 = BranchSegmentCount(_topDistance, turns, _thickness);
		int _bottomSegments = BranchSegmentCount(_bottomDistance, _bottomTurns, _thickness);
		int _radialSegments = Mathf.Clamp(buildSettings.wrapRadialSegments, 3, 8);
		RadialDirectionsBuild(_radialSegments);
		int num5 = _radialSegments + 1;
		int vertexCapacity = (num4 + _bottomSegments + 2) * num5;
		int triangleCapacity = (num4 + _bottomSegments) * _radialSegments * 6;
		MeshBuildScratchPrepare(vertexCapacity, triangleCapacity);
		List<Vector3> _vertices = meshBuildVertices;
		List<Vector3> _normals = meshBuildNormals;
		List<Vector4> _tangents = meshBuildTangents;
		List<Color> _colors = meshBuildColors;
		List<Vector2> _uv = meshBuildUV;
		List<Vector3> _centerlines = meshBuildCenterlines;
		List<Vector4> _boneIndices = meshBuildBoneIndices;
		List<Vector4> _boneWeights = meshBuildBoneWeights;
		List<int> _triangles = meshBuildTriangles;
		BuildResult<bool> _branchResult = new BuildResult<bool>();
		yield return AddBranch(_bounds, _startY, _topEndY, _startAngle, _capHeight, pitch, _thickness, turns, _windingDirection, _randomness, _topOrganicSeed, num4, _radialSegments, _vertices, _normals, _tangents, _colors, _uv, _centerlines, _boneIndices, _boneWeights, _triangles, _branchResult);
		if (!_branchResult.value)
		{
			MeshBuildScratchClear();
			yield break;
		}
		yield return AddBranch(_bounds, _startY, _bottomEndY, _startAngle, _capHeight, _bottomPitch, _thickness, _bottomTurns, 0f - _windingDirection, _randomness, _bottomOrganicSeed, _bottomSegments, _radialSegments, _vertices, _normals, _tangents, _colors, _uv, _centerlines, _boneIndices, _boneWeights, _triangles, _branchResult);
		if (!_branchResult.value)
		{
			MeshBuildScratchClear();
			yield break;
		}
		float num6 = Mathf.Max(_bounds.extents.x, Mathf.Max(_bounds.extents.y, _bounds.extents.z));
		float _maximumDeform = num6 * Mathf.Clamp01(buildSettings.wrapDeformLimit);
		Bounds _meshBounds = ((_vertices.Count > 0) ? new Bounds(_vertices[0], Vector3.zero) : bindBounds);
		for (int _index = 1; _index < _vertices.Count; _index++)
		{
			_meshBounds.Encapsulate(_vertices[_index]);
			if ((_index & 0x7F) == 0)
			{
				yield return null;
			}
		}
		float num7 = _maximumDeform + Mathf.Max(0f, buildSettings.wrapWobble);
		_meshBounds.Expand(num7 * 2f);
		yield return buildMainYield;
		if ((bool)meshFilter && meshFilter.sharedMesh == generatedMesh)
		{
			meshFilter.sharedMesh = null;
		}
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
		pendingMesh = new Mesh
		{
			name = owner.name + " Cocoon Mesh",
			indexFormat = ((_vertices.Count > 65535) ? IndexFormat.UInt32 : IndexFormat.UInt16),
			hideFlags = HideFlags.DontSave
		};
		yield return null;
		pendingMesh.SetVertices(_vertices);
		yield return null;
		pendingMesh.SetNormals(_normals);
		yield return null;
		pendingMesh.SetTangents(_tangents);
		yield return null;
		pendingMesh.SetColors(_colors);
		yield return null;
		pendingMesh.SetUVs(0, _uv);
		yield return null;
		pendingMesh.SetUVs(1, _centerlines);
		yield return null;
		pendingMesh.SetUVs(2, _boneIndices);
		yield return null;
		pendingMesh.SetUVs(3, _boneWeights);
		yield return null;
		pendingMesh.SetTriangles(_triangles, 0, calculateBounds: false);
		yield return null;
		cocoonThickness = _thickness;
		cocoonMaximumDeform = _maximumDeform;
		cocoonBounds = _meshBounds;
		pendingMesh.bounds = cocoonBounds;
		yield return null;
		pendingMesh.UploadMeshData(markNoLongerReadable: true);
		yield return null;
		MeshBuildScratchClear();
		_result.value = true;
	}

	private float BranchTurnCount(float _distance, float _pitch)
	{
		return Mathf.Max(0.25f, _distance / Mathf.Max(0.001f, _pitch));
	}

	private float BranchPitch(float _distance, float _turns)
	{
		return _distance / Mathf.Max(0.25f, _turns);
	}

	private int BranchSegmentCount(float _distance, float _turns, float _thickness)
	{
		int num = Mathf.CeilToInt(_turns * (float)Mathf.Clamp(buildSettings.wrapSegmentsPerTurn, 4, 16));
		int num2 = Mathf.CeilToInt(_distance / Mathf.Max(0.04f, _thickness * 1.5f));
		return Mathf.Clamp(Mathf.Max(num, num2), 4, 768);
	}

	private IEnumerator WrapTurnScale(Bounds _bounds, float _startY, float _topEndY, float _bottomEndY, float _startAngle, float _capHeight, float _thickness, float _windingDirection, float _randomness, float _topOrganicSeed, float _bottomOrganicSeed, float _desiredTopTurns, float _desiredBottomTurns, float _maxLength, BuildResult<float> _result)
	{
		topBranchPath = null;
		bottomBranchPath = null;
		BuildResult<float> _estimateResult;
		if (colliderProfileEnabled && _maxLength > 0f)
		{
			_estimateResult = new BuildResult<float>();
			float _targetLength = _maxLength * 0.94f;
			yield return Estimate(1f);
			float _upperLength = _estimateResult.value;
			float _lowerScale = 0f;
			float _upperScale = 1f;
			float _selectedScale = 1f;
			if (_upperLength > _targetLength)
			{
				yield return Estimate(0f);
				float _lowerLength = _estimateResult.value;
				_selectedScale = 0f;
				for (int _iteration = 0; _iteration < 5; _iteration++)
				{
					if (!(_lowerLength < _targetLength))
					{
						break;
					}
					float t = Mathf.Clamp((_targetLength - _lowerLength) / Mathf.Max(0.0001f, _upperLength - _lowerLength), 0.1f, 0.9f);
					float _scale = Mathf.Lerp(_lowerScale, _upperScale, t);
					yield return Estimate(_scale);
					float value = _estimateResult.value;
					if (value <= _targetLength)
					{
						_lowerScale = _scale;
						_lowerLength = value;
						_selectedScale = _scale;
					}
					else
					{
						_upperScale = _scale;
						_upperLength = value;
					}
					if (Mathf.Abs(value - _targetLength) <= _thickness * 2f)
					{
						break;
					}
				}
			}
			for (int _iteration = 0; _iteration < 4; _iteration++)
			{
				if (_iteration == 3)
				{
					_selectedScale = 0f;
				}
				float turns = Mathf.Max(0.25f, _desiredTopTurns * _selectedScale);
				float _lowerLength = Mathf.Max(0.25f, _desiredBottomTurns * _selectedScale);
				float distance = Mathf.Abs(_topEndY - _startY);
				float _scale = Mathf.Abs(_bottomEndY - _startY);
				yield return BuildBranch(_bounds, _startY, _topEndY, _startAngle, _capHeight, BranchPitch(distance, turns), _thickness, turns, _windingDirection, _randomness, _topOrganicSeed, BranchSegmentCount(distance, turns, _thickness), _maxLength + _thickness, _savePath: true);
				yield return BuildBranch(_bounds, _startY, _bottomEndY, _startAngle, _capHeight, BranchPitch(_scale, _lowerLength), _thickness, _lowerLength, 0f - _windingDirection, _randomness, _bottomOrganicSeed, BranchSegmentCount(_scale, _lowerLength, _thickness), _maxLength + _thickness, _savePath: true);
				float num = topBranchPath.length + bottomBranchPath.length;
				bool flag = topBranchPath.routeRejectCount == 0 && bottomBranchPath.routeRejectCount == 0;
				if (flag && num <= _maxLength)
				{
					_result.value = _selectedScale;
					yield break;
				}
				if (_selectedScale <= 0f)
				{
					if (!flag)
					{
						_result.value = 0f;
						yield break;
					}
					float num2 = Mathf.Min(1f, _maxLength / Mathf.Max(1E-06f, num));
					BranchPathTrim(topBranchPath, topBranchPath.length * num2, _thickness);
					BranchPathTrim(bottomBranchPath, bottomBranchPath.length * num2, _thickness);
					_result.value = 0f;
					yield break;
				}
				_selectedScale *= Mathf.Min(0.8f, _maxLength / num * 0.9f);
			}
			_result.value = _selectedScale;
			yield break;
		}
		if (_maxLength <= 0f)
		{
			_result.value = 1f;
			yield break;
		}
		BuildResult<float> _lengthResult = new BuildResult<float>();
		yield return WrapLength(_bounds, _startY, _topEndY, _bottomEndY, _startAngle, _capHeight, _thickness, _windingDirection, _randomness, _topOrganicSeed, _bottomOrganicSeed, _desiredTopTurns, _desiredBottomTurns, 1f, _lengthResult);
		if (_lengthResult.value <= _maxLength)
		{
			_result.value = 1f;
			yield break;
		}
		yield return WrapLength(_bounds, _startY, _topEndY, _bottomEndY, _startAngle, _capHeight, _thickness, _windingDirection, _randomness, _topOrganicSeed, _bottomOrganicSeed, _desiredTopTurns, _desiredBottomTurns, 0f, _lengthResult);
		if (_lengthResult.value >= _maxLength)
		{
			_result.value = 0f;
			yield break;
		}
		float _minimumScale = 0f;
		float _maximumScale = 1f;
		for (int _iteration = 0; _iteration < 12; _iteration++)
		{
			float _selectedScale = (_minimumScale + _maximumScale) * 0.5f;
			yield return WrapLength(_bounds, _startY, _topEndY, _bottomEndY, _startAngle, _capHeight, _thickness, _windingDirection, _randomness, _topOrganicSeed, _bottomOrganicSeed, _desiredTopTurns, _desiredBottomTurns, _selectedScale, _lengthResult);
			if (_lengthResult.value <= _maxLength)
			{
				_minimumScale = _selectedScale;
			}
			else
			{
				_maximumScale = _selectedScale;
			}
		}
		_result.value = _minimumScale;
		IEnumerator Estimate(float num3)
		{
			yield return ColliderBranchEstimate(_bounds, _startY, _topEndY, _startAngle, _capHeight, _thickness, Mathf.Max(0.25f, _desiredTopTurns * num3), _windingDirection, _randomness, _topOrganicSeed, _estimateResult);
			float _topLength = _estimateResult.value;
			yield return ColliderBranchEstimate(_bounds, _startY, _bottomEndY, _startAngle, _capHeight, _thickness, Mathf.Max(0.25f, _desiredBottomTurns * num3), 0f - _windingDirection, _randomness, _bottomOrganicSeed, _estimateResult);
			_estimateResult.value += _topLength;
		}
	}

	private IEnumerator ColliderBranchEstimate(Bounds _bounds, float _startY, float _endY, float _startAngle, float _capHeight, float _thickness, float _turns, float _windingDirection, float _randomness, float _organicSeed, BuildResult<float> _result)
	{
		float _pitch = BranchPitch(Mathf.Abs(_endY - _startY), _turns);
		BranchShape _shape = BranchShapeGet(_bounds, _capHeight, _pitch, _turns, _organicSeed);
		int _segments = Mathf.Clamp(Mathf.CeilToInt(_turns * 24f), 32, 192);
		Vector3 _previous = BranchCenter(_bounds, _startY, _endY, _startAngle, _capHeight, _pitch, _thickness, _turns, _windingDirection, _randomness, _organicSeed, in _shape, 0f, out var _outward, out var _thicknessScale, out var _profile);
		float _length = 0f;
		for (int _index = 1; _index <= _segments; _index++)
		{
			yield return null;
			Vector3 vector = BranchCenter(_bounds, _startY, _endY, _startAngle, _capHeight, _pitch, _thickness, _turns, _windingDirection, _randomness, _organicSeed, in _shape, (float)_index / (float)_segments, out _outward, out _thicknessScale, out _profile);
			_length += Vector3.Distance(_previous, vector);
			_previous = vector;
		}
		_result.value = _length;
	}

	private void BranchPathTrim(BranchPath _path, float _limit, float _thickness)
	{
		float num = 0f;
		int num2 = _path.centers.Length;
		for (int i = 1; i < num2; i++)
		{
			float num3 = Vector3.Distance(_path.centers[i - 1], _path.centers[i]);
			if (num + num3 < _limit)
			{
				num += num3;
				continue;
			}
			float t = Mathf.Clamp01((_limit - num) / Mathf.Max(1E-06f, num3));
			_path.centers[i] = Vector3.Lerp(_path.centers[i - 1], _path.centers[i], t);
			_path.outwards[i] = Vector3.Lerp(_path.outwards[i - 1], _path.outwards[i], t).normalized;
			_path.thicknessScales[i] = Mathf.Lerp(_path.thicknessScales[i - 1], _path.thicknessScales[i], t);
			_path.amounts[i] = Mathf.Lerp(_path.amounts[i - 1], _path.amounts[i], t);
			num2 = i + 1;
			break;
		}
		Array.Resize(ref _path.centers, num2);
		Array.Resize(ref _path.outwards, num2);
		Array.Resize(ref _path.thicknessScales, num2);
		Array.Resize(ref _path.amounts, num2);
		float num4 = Mathf.Max(1E-06f, _path.amounts[num2 - 1]);
		float num5 = Mathf.Min(_limit * 0.25f, _thickness * 6f);
		float num6 = 0f;
		for (int num7 = num2 - 1; num7 >= 0; num7--)
		{
			if (num7 < num2 - 1)
			{
				num6 += Vector3.Distance(_path.centers[num7], _path.centers[num7 + 1]);
			}
			float num8 = Mathf.Clamp01(1f - num6 / Mathf.Max(0.0001f, num5));
			_path.thicknessScales[num7] *= Mathf.Min(1f, Mathf.Lerp(1f, BranchRadiusScale(num8), Mathf.SmoothStep(0f, 1f, num8)));
			_path.amounts[num7] /= num4;
		}
		_path.length = _limit;
	}

	private IEnumerator WrapLength(Bounds _bounds, float _startY, float _topEndY, float _bottomEndY, float _startAngle, float _capHeight, float _thickness, float _windingDirection, float _randomness, float _topOrganicSeed, float _bottomOrganicSeed, float _desiredTopTurns, float _desiredBottomTurns, float _turnScale, BuildResult<float> _result)
	{
		float distance = Mathf.Abs(_topEndY - _startY);
		float distance2 = Mathf.Abs(_bottomEndY - _startY);
		float turns = Mathf.Max(0.25f, _desiredTopTurns * _turnScale);
		float _bottomTurns = Mathf.Max(0.25f, _desiredBottomTurns * _turnScale);
		float pitch = BranchPitch(distance, turns);
		float _bottomPitch = BranchPitch(distance2, _bottomTurns);
		int segments = BranchSegmentCount(distance, turns, _thickness);
		int _bottomSegments = BranchSegmentCount(distance2, _bottomTurns, _thickness);
		BuildResult<float> _branchResult = new BuildResult<float>();
		yield return BranchLength(_bounds, _startY, _topEndY, _startAngle, _capHeight, pitch, _thickness, turns, _windingDirection, _randomness, _topOrganicSeed, segments, _branchResult);
		float _topLength = _branchResult.value;
		yield return BranchLength(_bounds, _startY, _bottomEndY, _startAngle, _capHeight, _bottomPitch, _thickness, _bottomTurns, 0f - _windingDirection, _randomness, _bottomOrganicSeed, _bottomSegments, _branchResult);
		_result.value = _topLength + _branchResult.value;
	}

	private IEnumerator BranchLength(Bounds _bounds, float _startY, float _endY, float _startAngle, float _capHeight, float _pitch, float _thickness, float _turns, float _windingDirection, float _randomness, float _organicSeed, int _segments, BuildResult<float> _result)
	{
		yield return BuildBranch(_bounds, _startY, _endY, _startAngle, _capHeight, _pitch, _thickness, _turns, _windingDirection, _randomness, _organicSeed, _segments, (colliderProfileEnabled && buildSettings.wrapMaxLength > 0f) ? (buildSettings.wrapMaxLength + _thickness) : float.MaxValue);
		if (colliderProfileEnabled)
		{
			float num = 0f;
			for (int i = 1; i < branchCenters.Count; i++)
			{
				num += Vector3.Distance(branchCenters[i - 1], branchCenters[i]);
			}
			_result.value = num;
			yield break;
		}
		Vector3 _previousWorld = buildActorLocalToWorld.MultiplyPoint3x4(WrapToActorPoint(branchCenters[0]));
		float _length = 0f;
		for (int _index = 1; _index < branchCenters.Count; _index++)
		{
			yield return null;
			Vector3 vector = buildActorLocalToWorld.MultiplyPoint3x4(WrapToActorPoint(branchCenters[_index]));
			_length += Vector3.Distance(_previousWorld, vector);
			_previousWorld = vector;
		}
		_result.value = _length;
	}

	private BranchShape BranchShapeGet(Bounds _bounds, float _capHeight, float _pitch, float _turns, float _organicSeed)
	{
		float num = (colliderProfileEnabled ? colliderProfilePerimeter : (MathF.PI * (_bounds.extents.x + _bounds.extents.z + _capHeight * 2f)));
		float num2 = _pitch * _turns;
		float num3 = num * _turns;
		float num4 = YarnBlend(_bounds, _capHeight);
		int num5 = YarnHalfPasses(_bounds, _pitch, _turns);
		float num6 = num2 * (float)num5;
		float num7 = num * (float)num5 * 0.381966f;
		return new BranchShape
		{
			axisNoise = Mathf.PerlinNoise(_organicSeed + 67.193f, 0f),
			weaveNoise = Mathf.PerlinNoise(_organicSeed + 7.77f, 0f),
			angleNoise = Mathf.PerlinNoise(_organicSeed, 0f),
			angleWobble = Mathf.PerlinNoise(_organicSeed + 3.37f, 0f),
			liftNoise = Mathf.PerlinNoise(_organicSeed + 31.731f, 0f),
			yarnBlend = num4,
			yarnHalfPasses = num5,
			pathLength = Mathf.Max(0.0001f, Mathf.Lerp(Mathf.Sqrt(num2 * num2 + num3 * num3), Mathf.Sqrt(num6 * num6 + num7 * num7), num4))
		};
	}

	private float BranchRadiusScale(float _along)
	{
		return Mathf.Max(0.01f, (buildSettings.radiusAlongLength != null) ? buildSettings.radiusAlongLength.Evaluate(_along) : 1f);
	}

	private Vector3 BranchCenter(Bounds _bounds, float _startY, float _endY, float _startAngle, float _capHeight, float _pitch, float _thickness, float _turns, float _windingDirection, float _randomness, float _organicSeed, in BranchShape _shape, float _along, out Vector3 _outward, out float _thicknessScale, out Vector2 _profile)
	{
		float num = _along * Mathf.Max(1f, _turns);
		float num2 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_along * 4f));
		float num3 = Mathf.Sin(_along * MathF.PI);
		float num4 = Mathf.PerlinNoise(_organicSeed + 67.193f, num * 0.32f) - _shape.axisNoise;
		float num5 = Mathf.Min(_pitch * 0.5f, _thickness * 2.5f);
		float num6 = Mathf.PerlinNoise(_organicSeed + 7.77f, num * 0.3f) - _shape.weaveNoise;
		float num7 = Mathf.PerlinNoise(_organicSeed, num * 0.55f) - _shape.angleNoise;
		float num8 = Mathf.PerlinNoise(_organicSeed + 3.37f, num * 1.7f) - _shape.angleWobble;
		float num9 = (num7 * 2f + num8 * 0.6f) * _randomness * num2;
		float num10 = num4 * num5 * _randomness * num3;
		float num11 = Mathf.Lerp(_startY, _endY, _along) + num10 + num6 * _pitch * 1.8f * _randomness * num3;
		float num12 = _startAngle + _along * _turns * MathF.PI * 2f * _windingDirection + num9;
		float yarnBlend = _shape.yarnBlend;
		if (yarnBlend > 0f)
		{
			int yarnHalfPasses = _shape.yarnHalfPasses;
			float t = 0.5f - 0.5f * Mathf.Cos(MathF.PI * _along * (float)yarnHalfPasses);
			float num13 = Mathf.Lerp(_startY, _endY, t) + num10;
			float num14 = _startAngle + _along * (float)yarnHalfPasses * 2.39996f * _windingDirection + num9 * 1.4f;
			num11 = Mathf.Lerp(num11, num13, yarnBlend);
			num12 = Mathf.Lerp(num12, num14, yarnBlend);
		}
		_profile = new Vector2(num11, num12);
		Vector3 vector = ProfilePoint(num11, num12, _bounds, _capHeight, out _outward);
		float f = Mathf.PerlinNoise(_organicSeed + 31.731f, num * 0.4f) - _shape.liftNoise;
		float t2 = Mathf.Lerp(Mathf.PerlinNoise(_organicSeed + 113.491f, num * 0.28f), Mathf.PerlinNoise(_organicSeed + 193.117f, num * 0.83f), 0.35f);
		float num15 = Mathf.Min(_shape.pathLength * 0.25f, _thickness * 6f);
		float num16 = Mathf.Clamp01(1f - (1f - _along) * _shape.pathLength / Mathf.Max(0.0001f, num15));
		_thicknessScale = Mathf.Lerp(1f, Mathf.Lerp(0.72f, 1.3f, t2), _randomness * num2 * (1f - num16));
		_thicknessScale *= Mathf.Lerp(1f, BranchRadiusScale(num16), Mathf.SmoothStep(0f, 1f, num16));
		float num17 = BranchAttachmentBlend(in _shape, _thickness, _along);
		_thicknessScale = Mathf.Lerp(attachmentThicknessScale, _thicknessScale, num17);
		float num18 = (_thicknessScale - 1f) * _thickness;
		float num19 = Mathf.Abs(f) * _thickness * _randomness * 0.45f * num2;
		return vector + _outward * (num18 + num19) + attachmentOffset * (1f - num17);
	}

	private float BranchAttachmentBlend(in BranchShape _shape, float _thickness, float _along)
	{
		float num = Mathf.Min(_shape.pathLength * 0.25f, Mathf.Max(_thickness * 4f, attachmentOffset.magnitude * 2f));
		return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_along * _shape.pathLength / Mathf.Max(0.0001f, num)));
	}

	private float YarnBlend(Bounds _bounds, float _capHeight)
	{
		float num = Mathf.Min(_bounds.size.x, _bounds.size.z);
		float num2 = Mathf.Max(0.001f, _bounds.size.y + _capHeight * 2f);
		return Mathf.Clamp01(buildSettings.wrapYarn) * Mathf.Clamp01(num / num2);
	}

	private int YarnHalfPasses(Bounds _bounds, float _pitch, float _turns)
	{
		int num = Mathf.CeilToInt((_bounds.extents.x + _bounds.extents.z) * 0.5f * MathF.PI * 2f / Mathf.Max(0.01f, _pitch));
		int num2 = Mathf.Max(1, Mathf.RoundToInt(Mathf.Min(Mathf.Max(1f, _turns), num)));
		if (num2 % 2 == 0)
		{
			num2--;
		}
		return Mathf.Max(1, num2);
	}

	private void RadialDirectionsBuild(int _radialSegments)
	{
		if (radialDirectionCount != _radialSegments)
		{
			radialDirectionCount = _radialSegments;
			for (int i = 0; i <= _radialSegments; i++)
			{
				float num = (float)i / (float)_radialSegments;
				float f = num * MathF.PI * 2f;
				radialDirections[i] = new Vector3(Mathf.Cos(f), Mathf.Sin(f), num);
			}
		}
	}

	private IEnumerator BuildBranch(Bounds _bounds, float _startY, float _endY, float _startAngle, float _capHeight, float _pitch, float _thickness, float _turns, float _windingDirection, float _randomness, float _organicSeed, int _segments, float _lengthLimit = float.MaxValue, bool _savePath = false)
	{
		BranchShape _shape = BranchShapeGet(_bounds, _capHeight, _pitch, _turns, _organicSeed);
		int num = _segments + 1;
		branchCenters.Clear();
		branchOutwards.Clear();
		branchThicknessScales.Clear();
		branchAmounts.Clear();
		colliderRouteRejectCount = 0;
		float[] _settings = null;
		if (colliderProfileEnabled)
		{
			_settings = new float[17]
			{
				_bounds.center.x,
				_bounds.center.y,
				_bounds.center.z,
				_bounds.extents.x,
				_bounds.extents.y,
				_bounds.extents.z,
				_startY,
				_endY,
				_startAngle,
				_capHeight,
				_pitch,
				_thickness,
				_turns,
				_windingDirection,
				_randomness,
				_organicSeed,
				_segments
			};
			BranchPath branchPath = ((_endY >= _startY) ? topBranchPath : bottomBranchPath);
			if (!_savePath && _lengthLimit == float.MaxValue && branchPath != null)
			{
				bool flag = branchPath.settings.Length == _settings.Length;
				int num2 = 0;
				while (flag && num2 < _settings.Length)
				{
					flag = branchPath.settings[num2].Equals(_settings[num2]);
					num2++;
				}
				if (flag)
				{
					branchCenters.AddRange(branchPath.centers);
					branchOutwards.AddRange(branchPath.outwards);
					branchThicknessScales.AddRange(branchPath.thicknessScales);
					branchAmounts.AddRange(branchPath.amounts);
					colliderRouteRejectCount = branchPath.routeRejectCount;
					yield break;
				}
			}
		}
		if (branchCenters.Capacity < num)
		{
			branchCenters.Capacity = num;
		}
		if (branchOutwards.Capacity < num)
		{
			branchOutwards.Capacity = num;
		}
		if (branchThicknessScales.Capacity < num)
		{
			branchThicknessScales.Capacity = num;
		}
		if (branchAmounts.Capacity < num)
		{
			branchAmounts.Capacity = num;
		}
		float num3 = Mathf.Max(0.0001f, _thickness * 0.05f);
		float _maximumErrorSquared = num3 * num3;
		float _length = 0f;
		Vector2 _previousProfile = Vector2.zero;
		for (int _i = 0; _i <= _segments; _i++)
		{
			yield return null;
			if (_length >= _lengthLimit)
			{
				break;
			}
			float num4 = (float)_i / (float)_segments;
			Vector3 vector = Center(num4, out var _outward, out var _thicknessScale, out var _profile);
			if (_i > 0)
			{
				yield return AddPoint((float)(_i - 1) / (float)_segments, branchCenters[branchCenters.Count - 1], _previousProfile, num4, vector, _outward, _thicknessScale, _profile, 0);
				if (colliderRouteRejectCount > 0)
				{
					break;
				}
				_previousProfile = _profile;
				continue;
			}
			branchCenters.Add(vector);
			branchOutwards.Add(_outward);
			branchThicknessScales.Add(_thicknessScale);
			branchAmounts.Add(num4);
			if (colliderProfileEnabled && attachmentOffset.sqrMagnitude > 1E-08f)
			{
				Vector3 vector2 = ColliderPointClear(vector, 0f, out var _outward2);
				if ((vector2 - vector).sqrMagnitude > 1E-08f)
				{
					_length += Vector3.Distance(vector, vector2);
					branchCenters.Add(vector2);
					branchOutwards.Add(_outward2);
					branchThicknessScales.Add(_thicknessScale);
					branchAmounts.Add(num4);
				}
			}
			_previousProfile = _profile;
			_profile = default;
		}
		if (_savePath)
		{
			BranchPath branchPath2 = new BranchPath
			{
				settings = _settings,
				centers = branchCenters.ToArray(),
				outwards = branchOutwards.ToArray(),
				thicknessScales = branchThicknessScales.ToArray(),
				amounts = branchAmounts.ToArray(),
				length = _length,
				routeRejectCount = colliderRouteRejectCount
			};
			if (_endY >= _startY)
			{
				topBranchPath = branchPath2;
			}
			else
			{
				bottomBranchPath = branchPath2;
			}
		}
		IEnumerator AddPoint(float _previousAlong, Vector3 _previous, Vector2 _fromProfile, float _along, Vector3 _center, Vector3 outward, float thicknessScale, Vector2 profile, int _depth)
		{
			branchSegments.Clear();
			branchSegments.Push(new BranchSegment
			{
				previousAlong = _previousAlong,
				previous = _previous,
				fromProfile = _fromProfile,
				along = _along,
				center = _center,
				outward = outward,
				thicknessScale = thicknessScale,
				profile = profile,
				depth = _depth
			});
			while (branchSegments.Count > 0)
			{
				yield return null;
				BranchSegment branchSegment = branchSegments.Pop();
				_previousAlong = branchSegment.previousAlong;
				_previous = branchSegment.previous;
				_fromProfile = branchSegment.fromProfile;
				_along = branchSegment.along;
				_center = branchSegment.center;
				outward = branchSegment.outward;
				thicknessScale = branchSegment.thicknessScale;
				profile = branchSegment.profile;
				_depth = branchSegment.depth;
				if (_length >= _lengthLimit)
				{
					break;
				}
				float num5 = (_previousAlong + _along) * 0.5f;
				Vector3 vector3 = Center(num5, out var _outward3, out var _thicknessScale2, out var _profile2);
				Vector3 vector4 = _center - _previous;
				float sqrMagnitude = vector4.sqrMagnitude;
				float num6 = ((sqrMagnitude > 1E-06f) ? Mathf.Clamp01(Vector3.Dot(vector3 - _previous, vector4) / sqrMagnitude) : 0f);
				Vector3 vector5 = vector3 - (_previous + vector4 * num6);
				float num7 = ColliderProfileArc(_fromProfile, _profile2) + ColliderProfileArc(_profile2, profile);
				float num8 = vector4.x * vector4.x + vector4.z * vector4.z;
				bool flag2 = num7 > _thickness * 0.5f && num7 * num7 > num8 + _maximumErrorSquared * 4f;
				bool flag3 = (vector5.sqrMagnitude > _maximumErrorSquared) | flag2;
				if ((_depth < 10) & flag3)
				{
					branchSegments.Push(new BranchSegment
					{
						previousAlong = num5,
						previous = vector3,
						fromProfile = _profile2,
						along = _along,
						center = _center,
						outward = outward,
						thicknessScale = thicknessScale,
						profile = profile,
						depth = _depth + 1
					});
					branchSegments.Push(new BranchSegment
					{
						previousAlong = _previousAlong,
						previous = _previous,
						fromProfile = _fromProfile,
						along = num5,
						center = vector3,
						outward = _outward3,
						thicknessScale = _thicknessScale2,
						profile = _profile2,
						depth = _depth + 1
					});
				}
				else
				{
					_previous = branchCenters[branchCenters.Count - 1];
					_previousAlong = branchAmounts[branchAmounts.Count - 1];
					float num9 = _thickness * branchThicknessScales[branchThicknessScales.Count - 1];
					float num10 = _thickness * thicknessScale;
					if (colliderProfileEnabled && attachmentOffset.sqrMagnitude > 1E-08f)
					{
						num9 = Mathf.Max(0f, num9 - attachmentOffset.magnitude * (1f - BranchAttachmentBlend(in _shape, _thickness, _previousAlong)));
						num10 = Mathf.Max(0f, num10 - attachmentOffset.magnitude * (1f - BranchAttachmentBlend(in _shape, _thickness, _along)));
					}
					if (colliderProfileEnabled && !ColliderSegmentTaperClear(_previous, _center, num9, num10))
					{
						BuildResult<List<Vector3>> _routeResult = new BuildResult<List<Vector3>>();
						yield return ColliderRoute(_previous, _center, outward + branchOutwards[branchOutwards.Count - 1], num9, num10, _routeResult);
						List<Vector3> _route = _routeResult.value;
						if (_route == null)
						{
							colliderRouteRejectCount++;
							break;
						}
						float _routeLength = 0f;
						Vector3 _last = _previous;
						foreach (Vector3 _point in _route)
						{
							yield return null;
							_routeLength += Vector3.Distance(_last, _point);
							_last = _point;
						}
						float _travel = 0f;
						float _startThickness = branchThicknessScales[branchThicknessScales.Count - 1];
						foreach (Vector3 _point in _route)
						{
							yield return null;
							if (_length >= _lengthLimit)
							{
								break;
							}
							float num11 = Vector3.Distance(branchCenters[branchCenters.Count - 1], _point);
							_travel += num11;
							_length += num11;
							float t = ((_routeLength > 1E-06f) ? (_travel / _routeLength) : 1f);
							ColliderProfileDistance(_point, out var _normal);
							branchCenters.Add(_point);
							branchOutwards.Add(_normal);
							branchThicknessScales.Add(Mathf.Lerp(_startThickness, thicknessScale, t));
							branchAmounts.Add(Mathf.Lerp(_previousAlong, _along, t));
						}
					}
					else
					{
						_length += Vector3.Distance(branchCenters[branchCenters.Count - 1], _center);
						branchCenters.Add(_center);
						branchOutwards.Add(outward);
						branchThicknessScales.Add(thicknessScale);
						branchAmounts.Add(_along);
					}
				}
			}
		}
		Vector3 Center(float _along, out Vector3 outward, out float reference, out Vector2 profile)
		{
			Vector3 vector3 = BranchCenter(_bounds, _startY, _endY, _startAngle, _capHeight, _pitch, _thickness, _turns, _windingDirection, _randomness, _organicSeed, in _shape, _along, out outward, out reference, out profile);
			if (!colliderProfileEnabled || _along <= 0f)
			{
				return vector3;
			}
			float radius = Mathf.Max(0f, _thickness * reference - attachmentOffset.magnitude * (1f - BranchAttachmentBlend(in _shape, _thickness, _along)));
			return ColliderPointClear(vector3, radius, out outward);
		}
	}

	private float BranchTipRound(float _thickness)
	{
		branchDistances.Clear();
		branchDistances.Add(0f);
		if (branchCenters.Count < 2)
		{
			return 0f;
		}
		for (int i = 1; i < branchCenters.Count; i++)
		{
			branchDistances.Add(branchDistances[i - 1] + Vector3.Distance(branchCenters[i - 1], branchCenters[i]));
		}
		float num = branchDistances[branchDistances.Count - 1];
		float num2 = Mathf.Min(num * 0.25f, _thickness * branchThicknessScales[branchThicknessScales.Count - 1]);
		int num3 = Mathf.Clamp(buildSettings.roundedTipSegments, 1, 12);
		int j = 1;
		for (int k = 0; k < num3; k++)
		{
			float f = (float)k / (float)num3 * MathF.PI * 0.5f;
			float num4;
			for (num4 = num - num2 + Mathf.Sin(f) * num2; j < branchDistances.Count - 1 && branchDistances[j] < num4; j++)
			{
			}
			float num5 = branchDistances[j - 1];
			float num6 = branchDistances[j];
			if (!(num4 - num5 <= 1E-06f) && !(num6 - num4 <= 1E-06f))
			{
				float t = (num4 - num5) / (num6 - num5);
				branchCenters.Insert(j, Vector3.Lerp(branchCenters[j - 1], branchCenters[j], t));
				branchOutwards.Insert(j, Vector3.Lerp(branchOutwards[j - 1], branchOutwards[j], t).normalized);
				branchThicknessScales.Insert(j, Mathf.Lerp(branchThicknessScales[j - 1], branchThicknessScales[j], t));
				branchAmounts.Insert(j, Mathf.Lerp(branchAmounts[j - 1], branchAmounts[j], t));
				branchDistances.Insert(j, num4);
			}
		}
		for (int l = 0; l < branchCenters.Count; l++)
		{
			float num7 = Mathf.Clamp01((branchDistances[l] - num + num2) / Mathf.Max(1E-06f, num2));
			branchThicknessScales[l] *= Mathf.Sqrt(Mathf.Max(0f, 1f - num7 * num7));
		}
		return num2;
	}

	private IEnumerator AddBranch(Bounds _bounds, float _startY, float _endY, float _startAngle, float _capHeight, float _pitch, float _thickness, float _turns, float _windingDirection, float _randomness, float _organicSeed, int _segments, int _radialSegments, List<Vector3> _vertices, List<Vector3> _normals, List<Vector4> _tangents, List<Color> _colors, List<Vector2> _uv, List<Vector3> _centerlines, List<Vector4> _boneIndices, List<Vector4> _boneWeights, List<int> _triangles, BuildResult<bool> _result)
	{
		_result.value = false;
		yield return BuildBranch(_bounds, _startY, _endY, _startAngle, _capHeight, _pitch, _thickness, _turns, _windingDirection, _randomness, _organicSeed, _segments);
		if (colliderRouteRejectCount > 0 || branchCenters.Count < 2)
		{
			yield break;
		}
		float _tipLength = BranchTipRound(_thickness);
		List<Vector3> _centers = branchCenters;
		List<Vector3> _outwards = branchOutwards;
		List<float> _thicknessScales = branchThicknessScales;
		_segments = _centers.Count - 1;
		int _ringVertexCount = _radialSegments + 1;
		int _branchVertexStart = _vertices.Count;
		for (int _i = 0; _i <= _segments; _i++)
		{
			Vector3 vector = _centers[Mathf.Max(0, _i - 1)];
			Vector3 vector2 = (_centers[Mathf.Min(_segments, _i + 1)] - vector).normalized;
			if (vector2.sqrMagnitude <= 0.0001f)
			{
				vector2 = Vector3.up;
			}
			Vector3 vector3 = Vector3.ProjectOnPlane(_outwards[_i], vector2).normalized;
			if (vector3.sqrMagnitude <= 0.0001f)
			{
				vector3 = Vector3.ProjectOnPlane(Vector3.forward, vector2).normalized;
			}
			if (vector3.sqrMagnitude <= 0.0001f)
			{
				vector3 = Vector3.right;
			}
			Vector3 normalized = Vector3.Cross(vector2, vector3).normalized;
			Vector3 vector4 = WrapToActorPoint(_centers[_i]);
			Vector3 normalized2 = WrapToActorVector(_outwards[_i]).normalized;
			Vector4 item = new Vector4(normalized2.x, normalized2.y, normalized2.z, 1f);
			float num = Mathf.Clamp01((branchDistances[_i] - branchDistances[_segments] + _tipLength) / Mathf.Max(1E-06f, _tipLength));
			float num2 = Mathf.Sqrt(Mathf.Max(0f, 1f - num * num));
			float x = branchAmounts[_i];
			BoneWeights(vector4, out var _indices, out var _weights);
			if (_i == 0)
			{
				_weights = new Vector4(0f, 1f, 0f, 0f);
			}
			for (int i = 0; i <= _radialSegments; i++)
			{
				Vector3 vector5 = radialDirections[i];
				Vector3 normalized3 = (vector3 * vector5.x + normalized * vector5.y).normalized;
				Vector3 normalized4 = WrapToActorVector(normalized3).normalized;
				Vector3 normalized5 = WrapToActorVector(normalized3 * num2 + vector2 * num).normalized;
				Color item2 = new Color(_thicknessScales[_i], normalized5.x * 0.5f + 0.5f, normalized5.y * 0.5f + 0.5f, normalized5.z * 0.5f + 0.5f);
				Vector3 vector6 = (colliderProfileEnabled ? WrapToActorVector(normalized3 * _thickness * _thicknessScales[_i]) : (normalized4 * _thickness * _thicknessScales[_i]));
				_vertices.Add(vector4 + vector6);
				_normals.Add(normalized4);
				_tangents.Add(item);
				_colors.Add(item2);
				_uv.Add(new Vector2(x, vector5.z));
				_centerlines.Add(vector4);
				_boneIndices.Add(_indices);
				_boneWeights.Add(_weights);
			}
			yield return null;
		}
		for (int _i = 0; _i < _segments; _i++)
		{
			int num3 = _branchVertexStart + _i * _ringVertexCount;
			int num4 = num3 + _ringVertexCount;
			for (int j = 0; j < _radialSegments; j++)
			{
				int num5 = num3 + j;
				int item3 = num5 + 1;
				int num6 = num4 + j;
				int item4 = num6 + 1;
				_triangles.Add(num5);
				_triangles.Add(item3);
				_triangles.Add(num6);
				_triangles.Add(item3);
				_triangles.Add(item4);
				_triangles.Add(num6);
			}
			yield return null;
		}
		_result.value = true;
	}

	private Vector3 CageShape(Bounds _bounds)
	{
		float thickness = Mathf.Max(0.005f, buildSettings.radius * Mathf.Max(0.1f, buildSettings.wrapThicknessScale));
		return CageShape(_bounds, thickness);
	}

	private Vector3 CageShape(Bounds _bounds, float _thickness)
	{
		float num = Mathf.Max(0f, buildSettings.wrapPadding);
		if (colliderProfileEnabled)
		{
			return new Vector3(_bounds.extents.x + num + _thickness, _bounds.extents.z + num + _thickness, num + _thickness);
		}
		float x = (_bounds.extents.x + num + _thickness) * 1.0905077f;
		float y = (_bounds.extents.z + num + _thickness) * 1.0905077f;
		float z = Mathf.Max(_thickness * 2f, Mathf.Min(Mathf.Max(x, y) * 0.35f, _bounds.extents.y * 0.5f));
		return new Vector3(x, y, z);
	}

	private void UpdateCage(bool _force)
	{
		if (!generatedMesh || !meshRenderer || propertyBlock == null || (!_force && !meshRenderer.isVisible))
		{
			return;
		}
		bool flag = (bool)actorRoot && UpdateBoneProperties();
		float num = Mathf.Clamp01(currentAmount);
		bool flag2 = !appliedAmount.Equals(num);
		Vector3 vector = ((colliderProfileEnabled && (bool)actorRoot) ? actorRoot.lossyScale : Vector3.one);
		bool flag3 = !appliedScale.Equals(vector);
		if (_force || flag || flag2 || flag3)
		{
			if (_force | flag3)
			{
				appliedScale = vector;
				propertyBlock.SetVector(CocoonScaleID, vector);
			}
			if (_force | flag2)
			{
				propertyBlock.SetFloat(WrapAmountID, num);
				appliedAmount = num;
			}
			if (_force | flag)
			{
				propertyBlock.SetVectorArray(BoneRealID, boneReal);
				propertyBlock.SetVectorArray(BoneDualID, boneDual);
			}
			meshRenderer.SetPropertyBlock(propertyBlock);
		}
	}

	private void BonePropertiesReset()
	{
		for (int i = 0; i < 8; i++)
		{
			boneReal[i] = new Vector4(0f, 0f, 0f, 1f);
			boneDual[i] = Vector4.zero;
		}
	}

	private bool UpdateBoneProperties()
	{
		int num = Mathf.Min(8, cocoonBones.Count);
		if (num <= 1)
		{
			return false;
		}
		bool result = false;
		Matrix4x4 worldToLocalMatrix = actorRoot.worldToLocalMatrix;
		for (int i = 1; i < num; i++)
		{
			CocoonBone cocoonBone = cocoonBones[i];
			if (!cocoonBone.transform)
			{
				if (BonePropertySet(i, new Vector4(0f, 0f, 0f, 1f), Vector4.zero))
				{
					result = true;
				}
				continue;
			}
			Matrix4x4 matrix = worldToLocalMatrix * cocoonBone.transform.localToWorldMatrix * cocoonBone.inverseBind;
			Quaternion quaternion = MatrixRotation(matrix);
			Vector3 vector = matrix.MultiplyPoint3x4(Vector3.zero);
			Quaternion quaternion2 = new Quaternion(vector.x, vector.y, vector.z, 0f) * quaternion;
			Vector4 realValue = new Vector4(quaternion.x, quaternion.y, quaternion.z, quaternion.w);
			Vector4 dualValue = new Vector4(quaternion2.x * 0.5f, quaternion2.y * 0.5f, quaternion2.z * 0.5f, quaternion2.w * 0.5f);
			if (BonePropertySet(i, realValue, dualValue))
			{
				result = true;
			}
		}
		return result;
	}

	private bool BonePropertySet(int _index, Vector4 _realValue, Vector4 _dualValue)
	{
		if (boneReal[_index].Equals(_realValue) && boneDual[_index].Equals(_dualValue))
		{
			return false;
		}
		boneReal[_index] = _realValue;
		boneDual[_index] = _dualValue;
		return true;
	}

	private Quaternion MatrixRotation(Matrix4x4 _matrix)
	{
		Vector3 vector = _matrix.MultiplyVector(Vector3.forward);
		Vector3 vector2 = _matrix.MultiplyVector(Vector3.up);
		if (!Finite(vector) || !Finite(vector2) || vector.sqrMagnitude <= 1E-06f)
		{
			return Quaternion.identity;
		}
		vector.Normalize();
		vector2 = Vector3.ProjectOnPlane(vector2, vector).normalized;
		if (vector2.sqrMagnitude <= 1E-06f)
		{
			vector2 = Vector3.ProjectOnPlane(Vector3.up, vector).normalized;
		}
		if (vector2.sqrMagnitude <= 1E-06f)
		{
			vector2 = Vector3.ProjectOnPlane(Vector3.right, vector).normalized;
		}
		return Quaternion.LookRotation(vector, vector2);
	}

	private void RefreshProperties()
	{
		if (!meshRenderer || propertyBlock == null)
		{
			return;
		}
		Material material = (owner ? owner.material : null);
		Color value = (owner ? owner.wrapColor : Color.white);
		Texture value2 = Texture2D.whiteTexture;
		float value3 = 0.35f;
		float value4 = 0f;
		if ((bool)material)
		{
			if (material.HasProperty(ColorID))
			{
				value *= material.GetColor(ColorID);
			}
			if ((bool)material.mainTexture)
			{
				value2 = material.mainTexture;
			}
			if (material.HasProperty(GlossinessID))
			{
				value3 = material.GetFloat(GlossinessID);
			}
			if (material.HasProperty(MetallicID))
			{
				value4 = material.GetFloat(MetallicID);
			}
		}
		propertyBlock.Clear();
		appliedAmount = float.NaN;
		propertyBlock.SetFloat(WrapAmountID, Mathf.Clamp01(currentAmount));
		propertyBlock.SetColor(ColorID, value);
		propertyBlock.SetColor(ShadowColorID, owner ? owner.shadowColor : new Color(0.14f, 0.04f, 0.22f, 1f));
		propertyBlock.SetTexture(MainTexID, value2);
		propertyBlock.SetFloat(GlossinessID, value3);
		propertyBlock.SetFloat(MetallicID, value4);
		propertyBlock.SetFloat(WobbleID, owner ? Mathf.Max(0f, owner.wrapWobble) : 0f);
		propertyBlock.SetFloat(EdgeWidthID, owner ? Mathf.Max(0.001f, owner.wrapEdgeWidth) : 0.04f);
		propertyBlock.SetFloat(TubeThicknessID, cocoonThickness);
		propertyBlock.SetFloat(DeformAmountID, owner ? Mathf.Clamp01(owner.wrapDeformAmount) : 0f);
		propertyBlock.SetFloat(DeformLimitID, cocoonMaximumDeform);
	}

	private bool Finite(Vector3 _value)
	{
		if (!float.IsNaN(_value.x) && !float.IsInfinity(_value.x) && !float.IsNaN(_value.y) && !float.IsInfinity(_value.y) && !float.IsNaN(_value.z))
		{
			return !float.IsInfinity(_value.z);
		}
		return false;
	}

	private void OnDestroy()
	{
		if ((bool)owner)
		{
			owner.CocoonReleaseDisposed(this);
		}
		owner = null;
		Dispose();
	}
}
