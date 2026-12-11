using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(50)]
public class BotSystemSpringPoseAnimatorWalk : MonoBehaviour
{
	public enum MirrorAxis
	{
		X = 0,
		Y = 1,
		Z = 2,
		None = 3
	}

	public enum WalkMotionDirection
	{
		Forward = 0,
		Sideways = 1
	}

	public enum CompactFootingState
	{
		None = 0,
		Search = 1,
		Step = 2,
		Supported = 3,
		Dangle = 4,
		Return = 5
	}

	public enum FootEndpointState
	{
		Free = 0,
		Approaching = 1,
		Grounded = 2
	}

	public enum NetworkGroundingCorrectionState
	{
		None = 0,
		Approach = 1,
		Release = 2
	}

	[Serializable]
	public class WalkSpline
	{
		[Tooltip("loop control points in walk space. the curve passes through every point.")]
		public List<Vector3> controlPoints = new List<Vector3>();

		[NonSerialized]
		private Vector3 center;

		[NonSerialized]
		private int centerFrame = -1;

		[NonSerialized]
		private Vector3[] sampleControlPoints;

		[NonSerialized]
		private Vector3[] samples;

		[NonSerialized]
		private float sampleOffset;

		[NonSerialized]
		private ulong sampleMask;

		public Vector3 Sample(float _t)
		{
			int count = controlPoints.Count;
			switch (count)
			{
			case 0:
				return Vector3.zero;
			case 1:
				return controlPoints[0];
			default:
			{
				_t = Mathf.Repeat(_t, 1f);
				float num = _t * (float)count;
				int num2 = Mathf.FloorToInt(num);
				if (num2 >= count)
				{
					num2 = count - 1;
				}
				float num3 = num - (float)num2;
				Vector3 vector = controlPoints[(num2 - 1 + count) % count];
				Vector3 vector2 = controlPoints[num2];
				Vector3 vector3 = controlPoints[(num2 + 1) % count];
				Vector3 vector4 = controlPoints[(num2 + 2) % count];
				return 0.5f * (2f * vector2 + (-vector + vector3) * num3 + (2f * vector - 5f * vector2 + 4f * vector3 - vector4) * (num3 * num3) + (-vector + 3f * vector2 - 3f * vector3 + vector4) * (num3 * num3 * num3));
			}
			}
		}

		internal Vector3[] SamplesGet(float _offset, int _sampleStep)
		{
			Center();
			if (!SampleCacheMatches(_offset))
			{
				if (samples == null)
				{
					samples = new Vector3[64];
				}
				if (sampleControlPoints == null || sampleControlPoints.Length != controlPoints.Count)
				{
					sampleControlPoints = new Vector3[controlPoints.Count];
				}
				controlPoints.CopyTo(sampleControlPoints);
				sampleOffset = _offset;
				sampleMask = 0uL;
			}
			ulong num = ((_sampleStep == 2) ? 6148914691236517205uL : ulong.MaxValue);
			if ((sampleMask & num) == num)
			{
				return samples;
			}
			for (int i = 0; i < 64; i += _sampleStep)
			{
				ulong num2 = (ulong)(1L << i);
				if ((sampleMask & num2) == 0L)
				{
					samples[i] = Sample((float)i / 64f + _offset);
					sampleMask |= num2;
				}
			}
			return samples;
		}

		private bool SampleCacheMatches(float _offset)
		{
			if (samples == null || sampleControlPoints == null || sampleControlPoints.Length != controlPoints.Count || BitConverter.SingleToInt32Bits(sampleOffset) != BitConverter.SingleToInt32Bits(_offset))
			{
				return false;
			}
			for (int i = 0; i < controlPoints.Count; i++)
			{
				Vector3 vector = controlPoints[i];
				Vector3 vector2 = sampleControlPoints[i];
				if (BitConverter.SingleToInt32Bits(vector.x) != BitConverter.SingleToInt32Bits(vector2.x) || BitConverter.SingleToInt32Bits(vector.y) != BitConverter.SingleToInt32Bits(vector2.y) || BitConverter.SingleToInt32Bits(vector.z) != BitConverter.SingleToInt32Bits(vector2.z))
				{
					return false;
				}
			}
			return true;
		}

		public Vector3 SampleTangent(float _t)
		{
			return Sample(_t + 0.01f) - Sample(_t - 0.01f);
		}

		public Vector3 Center()
		{
			if (Application.isPlaying && centerFrame == Time.frameCount)
			{
				return center;
			}
			if (controlPoints == null || controlPoints.Count == 0)
			{
				center = Vector3.zero;
				centerFrame = Time.frameCount;
				return center;
			}
			Vector3 zero = Vector3.zero;
			foreach (Vector3 controlPoint in controlPoints)
			{
				zero += controlPoint;
			}
			center = zero / controlPoints.Count;
			centerFrame = Time.frameCount;
			return center;
		}

		public WalkSpline Copy()
		{
			WalkSpline walkSpline = new WalkSpline();
			if (controlPoints != null)
			{
				walkSpline.controlPoints.AddRange(controlPoints);
			}
			return walkSpline;
		}
	}

	[Serializable]
	public class WalkMotionJoint
	{
		[Tooltip("spline loop for this joint in this motion")]
		public WalkSpline spline = new WalkSpline();

		[Range(0f, 1f)]
		[Tooltip("phase offset for this joint in this motion")]
		public float curveOffset;

		public WalkMotionJoint Copy()
		{
			return new WalkMotionJoint
			{
				spline = ((spline != null) ? spline.Copy() : new WalkSpline()),
				curveOffset = curveOffset
			};
		}
	}

	[Serializable]
	public class WalkMotionChain
	{
		[Tooltip("chain these joint splines belong to")]
		public string chainName;

		public List<WalkMotionJoint> joints = new List<WalkMotionJoint>();

		public WalkMotionChain Copy()
		{
			WalkMotionChain walkMotionChain = new WalkMotionChain
			{
				chainName = chainName
			};
			if (joints != null)
			{
				foreach (WalkMotionJoint joint in joints)
				{
					walkMotionChain.joints.Add((joint != null) ? joint.Copy() : new WalkMotionJoint());
				}
			}
			return walkMotionChain;
		}
	}

	[Serializable]
	public class WalkMotion
	{
		[Tooltip("name used by locomotion controllers and by the scene-view motion picker")]
		public string name = "Walk";

		[Tooltip("relative cycle speed for this motion. this is blended with the spline shape, so transitions never change cadence abruptly.")]
		public float playbackSpeed = 1f;

		[Tooltip("forward motions blend by travel speed.. sideways motions blend in as movement turns across the body")]
		public WalkMotionDirection direction;

		[Tooltip("travel speed where this motion is fully representative. neighboring motions are automatically lerped around it.")]
		public float referenceSpeed;

		[Tooltip("one authored spline set per source chain")]
		public List<WalkMotionChain> chains = new List<WalkMotionChain>();

		[NonSerialized]
		public float currentWeight;

		[NonSerialized]
		public float targetWeight;

		[NonSerialized]
		public float weightVelocity;

		[NonSerialized]
		public Dictionary<string, WalkMotionChain> chainLookup;

		[NonSerialized]
		public bool chainLookupReady;

		public WalkMotion Copy(string _newName)
		{
			WalkMotion walkMotion = new WalkMotion
			{
				name = _newName,
				playbackSpeed = playbackSpeed,
				direction = direction,
				referenceSpeed = referenceSpeed
			};
			if (chains != null)
			{
				foreach (WalkMotionChain chain in chains)
				{
					walkMotion.chains.Add((chain != null) ? chain.Copy() : new WalkMotionChain());
				}
			}
			return walkMotion;
		}
	}

	private sealed class GroundColliderCache
	{
		internal Transform parent;

		internal Transform root;

		internal EnemyRigidbody enemyRigidbody;

		internal PhysGrabObject physGrabObject;

		internal bool enemyRigidbodyCached;

		internal bool enemyRigidbodyFound;

		internal bool physGrabObjectCached;

		internal bool physGrabObjectFound;
	}

	[Serializable]
	public class WalkJoint
	{
		[Tooltip("the spline loop this bone start rides")]
		public WalkSpline spline = new WalkSpline();

		[Range(0f, 1f)]
		[Tooltip("offset along the loop, phase-shifts this joint against the others in the chain")]
		public float curveOffset;

		[Tooltip("enable a soft rotational range. the joint moves freely inside it, then gains progressively stronger spring and damping resistance outside it.")]
		public bool limitBend;

		[Tooltip("negative edge of the joint's free bend range, degrees from the bone above it. 0 = straight. motion beyond this stays possible but is progressively resisted.")]
		[Range(-180f, 180f)]
		public float bendMin = -90f;

		[Tooltip("positive edge of the joint's free bend range. motion beyond this stays possible but is progressively resisted.")]
		[Range(-180f, 180f)]
		public float bendMax = 90f;

		[Tooltip("degrees this joint's hinge axis is turned about walk-space up, away from the chain's shared sideways axis. 0 = the joint bends straight forward and back like the rest of the chain. mirrored chains flip it automatically.")]
		[Range(-90f, 90f)]
		public float hingeYaw;

		[Tooltip("how rigidly this joint is held inside the leg's bend plane. 0 = free sideways drift, 1 = a pure hinge. the lower joints of most real legs have no sideways articulation and want values near 1.")]
		[Range(0f, 1f)]
		public float outOfPlaneStiffness;

		[Tooltip("use an authored soft twist range for this bone instead of the automatic horse-leg range")]
		public bool limitRoll;

		[Range(-180f, 180f)]
		public float rollMin = -15f;

		[Range(-180f, 180f)]
		public float rollMax = 15f;

		[NonSerialized]
		public bool autoLimitBend;

		[NonSerialized]
		public float autoBendMin;

		[NonSerialized]
		public float autoBendMax;

		[NonSerialized]
		public Vector3 loopCenter;

		[NonSerialized]
		public bool loopCenterCached;

		public Vector3 LoopCenter()
		{
			if (loopCenterCached)
			{
				return loopCenter;
			}
			Vector3 zero = Vector3.zero;
			foreach (Vector3 controlPoint in spline.controlPoints)
			{
				zero += controlPoint;
			}
			loopCenter = ((spline.controlPoints.Count > 0) ? (zero / spline.controlPoints.Count) : Vector3.zero);
			loopCenterCached = true;
			return loopCenter;
		}
	}

	[Serializable]
	public class WalkChain
	{
		public string name = "leg";

		[Tooltip("hip first, foot last. every bone start becomes a point on a spline.")]
		public List<Transform> bones = new List<Transform>();

		[Tooltip("one per bone. joint 0 only gets used when 'Root On Spline' is on.")]
		public List<WalkJoint> joints = new List<WalkJoint>();

		[Tooltip("off = the hip stays glued to the body and the thigh just aims down the chain")]
		public bool rootOnSpline;

		[Range(0f, 1f)]
		[Tooltip("phase against the other chains. 0.5 = opposite step.")]
		public float phaseOffset;

		[Tooltip("on = the foot aims along its spline travel direction instead of keeping the pose rotation")]
		public bool footAimAlongTangent;

		[Tooltip("optional. the loops ride this transform instead of walk space, so set it to the chest or hip bone and the leg is properly attached to the body. loop points stay authored in walk space, converted at bind.")]
		public Transform attachTransform;

		[Tooltip("leave empty for own splines. set to another chain's name to ride its splines instead.")]
		public string mirrorOf = "";

		[Tooltip("which axis of walk space gets flipped. None = same loops without flipping, good for back legs.")]
		public MirrorAxis mirrorAxis;

		[Tooltip("walk space offset added to the borrowed loops. push a horse's back legs backwards with this.")]
		public Vector3 sourcePositionOffset = Vector3.zero;

		[NonSerialized]
		public CompactFootingState compactFootingState;

		[NonSerialized]
		public float compactFootingProbeTimer;

		[NonSerialized]
		public float compactFootingMissTime;

		[NonSerialized]
		public float compactFootingStepTimer;

		[NonSerialized]
		public float compactFootingPullWeight;

		[NonSerialized]
		public float compactFootingBlend;

		[NonSerialized]
		public int compactFootingSearchIndex;

		[NonSerialized]
		public Vector3 compactFootingStart;

		[NonSerialized]
		public Collider compactFootingSupport;

		[NonSerialized]
		public Vector3 compactFootingSupportLocalPosition;

		[NonSerialized]
		public Vector3 compactFootingSupportLocalPoint;

		[NonSerialized]
		public Vector3 compactFootingSupportLocalNormal;

		[NonSerialized]
		public SpringVector3 compactFootingSpring = new SpringVector3();

		[NonSerialized]
		public float groundSnapOffset;

		[NonSerialized]
		public float groundSnapOffsetVelocity;

		[NonSerialized]
		public float footPlantOverReachTime;

		[NonSerialized]
		public float footLevelWeight;

		[NonSerialized]
		public Vector3 groundNormalSmoothed;

		[NonSerialized]
		public bool footFrameCaptured;

		[NonSerialized]
		public Vector3 footFrameForwardLocal;

		[NonSerialized]
		public Vector3 footFrameUpLocal;

		[NonSerialized]
		public Quaternion footFrameLocalInverse;

		[NonSerialized]
		public float footLoopGroundY;

		[NonSerialized]
		public bool footLoopGroundYCached;

		[NonSerialized]
		public Vector3[] footMotionSamples;

		[NonSerialized]
		public int footMotionSamplesFrame = -1;

		[NonSerialized]
		public int footMotionSamplesJoint = -1;

		[NonSerialized]
		public int footMotionSamplesRevision;

		[NonSerialized]
		public ulong footMotionSamplesMask;

		[NonSerialized]
		public Vector3 footMotionTravelDirection;

		[NonSerialized]
		public int footMotionTravelDirectionFrame = -1;

		[NonSerialized]
		public int footMotionTravelDirectionRevision = -1;

		[NonSerialized]
		public Vector3 bindRootWalkLocal;

		[NonSerialized]
		public Quaternion steerYawRotation;

		[NonSerialized]
		public float steerYawLimit;

		[NonSerialized]
		public float steerLateralReach;

		[NonSerialized]
		public float steerLateralReachTarget;

		[NonSerialized]
		public float steerLateralReachVelocity;

		[NonSerialized]
		public float steerTargetYaw;

		[NonSerialized]
		public float steerCurrentYaw;

		[NonSerialized]
		public float steerYawVelocity;

		[NonSerialized]
		public float steerLead;

		[NonSerialized]
		public float steerLeadTarget;

		[NonSerialized]
		public float steerLeadVelocity;

		[NonSerialized]
		public float steerWeight;

		[NonSerialized]
		public float steerWeightVelocity;

		[NonSerialized]
		public float steerTimer;

		[NonSerialized]
		public Vector3 footPlantPosition;

		[NonSerialized]
		public float footPlantWeight;

		[NonSerialized]
		public float footPlantWeightVelocity;

		[NonSerialized]
		public float footPlantCarryWeight;

		[NonSerialized]
		public float footPlantStepTimer;

		[NonSerialized]
		public float footPlantStepTime;

		[NonSerialized]
		public float footPlantStepBlend;

		[NonSerialized]
		public float footPlantStepLiftHeight;

		[NonSerialized]
		public Vector3 footPlantStepStartWorld;

		[NonSerialized]
		public Vector3 footPlantStepTargetWorld;

		[NonSerialized]
		public Transform footPlantStepSupportTransform;

		[NonSerialized]
		public Collider footPlantStepSupportCollider;

		[NonSerialized]
		public Vector3 footPlantStepSupportLocalPosition;

		[NonSerialized]
		public bool footPlantActive;

		[NonSerialized]
		public FootEndpointState footEndpointState;

		[NonSerialized]
		public Vector3 footGroundLockOffset;

		[NonSerialized]
		public Vector3 footGroundLockVelocity;

		[NonSerialized]
		public Vector3 footGroundLockTarget;

		[NonSerialized]
		public Vector3 footGroundLockSupportLocalPosition;

		[NonSerialized]
		public Quaternion footGroundLockSupportRotation;

		[NonSerialized]
		public Vector3 appliedFootPosition;

		[NonSerialized]
		public Quaternion appliedFootRotation;

		[NonSerialized]
		public int appliedFootFrame = -1;

		[NonSerialized]
		public int gaitGroundFrame = -1;

		[NonSerialized]
		public float gaitGroundBaseY;

		[NonSerialized]
		public bool footGroundLockTargetValid;

		[NonSerialized]
		public bool footGroundLockPlant;

		[NonSerialized]
		public Transform footGroundLockSupportTransform;

		[NonSerialized]
		public float landingGroundApproachTimer;

		[NonSerialized]
		public float landingGroundApproachSpeed;

		[NonSerialized]
		public bool footPlantSuppressed;

		[NonSerialized]
		public bool footPlantLateralReleased;

		[NonSerialized]
		public bool footPlantReachReleased;

		[NonSerialized]
		public Transform footPlantSupportTransform;

		[NonSerialized]
		public Collider footPlantSupportCollider;

		[NonSerialized]
		public Vector3 footPlantSupportLocalPosition;

		[NonSerialized]
		public Quaternion footGroundRotation;

		[NonSerialized]
		public Quaternion footGroundSupportLocalRotation;

		[NonSerialized]
		public Transform footGroundRotationSupportTransform;

		[NonSerialized]
		public bool footGroundRotationCaptured;

		[NonSerialized]
		public Transform footToe;

		[NonSerialized]
		public Transform footHeel;

		[NonSerialized]
		public bool footSoleSearched;

		[NonSerialized]
		public bool footSoleWarned;

		[NonSerialized]
		public float footSoleRetryTimer;

		[NonSerialized]
		public float footSwingTimer;

		[NonSerialized]
		public bool idleGroundCaptured;

		[NonSerialized]
		public float poseOverrideTimer;

		[NonSerialized]
		public float poseOverrideWeight;

		[NonSerialized]
		public float poseOverrideWeightVelocity;

		[NonSerialized]
		public float poseGroundingBlendTimer;

		[NonSerialized]
		public Vector3 idleGroundPosition;

		[NonSerialized]
		public Quaternion idleGroundRotation;

		[NonSerialized]
		public Transform idleGroundSupportTransform;

		[NonSerialized]
		public Collider idleGroundSupportCollider;

		[NonSerialized]
		public Vector3 idleGroundSupportLocalPosition;

		[NonSerialized]
		public Quaternion idleGroundSupportLocalRotation;

		[NonSerialized]
		public Vector3 idleGroundCaptureWorldPosition;

		[NonSerialized]
		public Quaternion idleGroundCaptureWorldRotation;

		[NonSerialized]
		public float idleGroundInvalidTimer;

		[NonSerialized]
		public Vector3 idleGroundStanceLocalPosition;

		[NonSerialized]
		public bool idleGroundStanceValid;

		[NonSerialized]
		public float idleStanceError;

		[NonSerialized]
		public bool groundSupportValid;

		[NonSerialized]
		public Collider groundSupportCollider;

		[NonSerialized]
		public Transform groundSupportTransform;

		[NonSerialized]
		public Vector3 groundSupportLocalPoint;

		[NonSerialized]
		public Vector3 groundSupportLocalNormal;

		[NonSerialized]
		public Vector3 groundSupportWorldPoint;

		[NonSerialized]
		public Vector3 groundSupportWorldNormal;

		[NonSerialized]
		public float groundSupportAge;

		[NonSerialized]
		public float groundSupportMissTime;

		[NonSerialized]
		public Collider groundCandidateCollider;

		[NonSerialized]
		public Vector3 groundCandidateWorldPoint;

		[NonSerialized]
		public Vector3 groundCandidateWorldNormal;

		[NonSerialized]
		public float groundCandidateTime;

		[NonSerialized]
		public float strideZTrim = 1f;

		[NonSerialized]
		public bool strideZTrimCached;

		[NonSerialized]
		public float effectiveStrideCached;

		[NonSerialized]
		public float motionWeight = 1f;

		[NonSerialized]
		public bool recoveryStepActive;

		[NonSerialized]
		public float recoveryStepProgress;

		[NonSerialized]
		public float recoveryStepWeight;

		[NonSerialized]
		public float recoveryStepLiftHeight;

		[NonSerialized]
		public Vector3 recoveryStepStartWorld;

		[NonSerialized]
		public Vector3 recoveryStepTargetWorld;

		[NonSerialized]
		public Transform recoveryStepSupportTransform;

		[NonSerialized]
		public Vector3 recoveryStepSupportLocalPosition;

		[NonSerialized]
		public bool recoveryStepTargetValid;

		[NonSerialized]
		public bool footingStepRequested;

		[NonSerialized]
		public int landingSurfaceSearchIndex;

		[NonSerialized]
		public bool stopSplineCollapseActive;

		[NonSerialized]
		public float stopSplineHorizontalCollapse;

		[NonSerialized]
		public float stopSplineVerticalCollapse;

		[NonSerialized]
		public float stopSplineReleaseWeight;

		[NonSerialized]
		public Vector3 stopSplineStandingFootWorld;

		[NonSerialized]
		public Vector3 stopSplineStandingFootTargetWorld;

		[NonSerialized]
		public Vector3 stopSplineStandingFootVelocity;

		[NonSerialized]
		public Vector3[] stopSplineStandingPositions;

		[NonSerialized]
		public float stopSplineStabilityWeight;

		[NonSerialized]
		public Transform stopSplineSupportTransform;

		[NonSerialized]
		public Vector3 stopSplineSupportLocalPosition;

		[NonSerialized]
		public float footClearance;

		[NonSerialized]
		public float actualFootClearance;

		[NonSerialized]
		public float splineAuthority;

		[NonSerialized]
		public Vector3 splineFootTargetWorld;

		[NonSerialized]
		public bool hasAttach;

		[NonSerialized]
		public Matrix4x4 attachBindMatrix;

		[NonSerialized]
		public Quaternion attachBindRotation;

		[NonSerialized]
		public float[] lenBind;

		[NonSerialized]
		public float bindTotalLength;

		[NonSerialized]
		public int bindTotalLengthCount = -1;

		[NonSerialized]
		public Vector3[] bindLocalPosition;

		[NonSerialized]
		public Vector3[] bindRightWalkSpace;

		[NonSerialized]
		public Vector3[] lastSolveRightWorld;

		[NonSerialized]
		public Quaternion[] bindAxisFix;

		[NonSerialized]
		public Transform[] meshes;

		[NonSerialized]
		public float[] bindMeshScaleY;

		[NonSerialized]
		public float[] bindMeshScaleZ;

		[NonSerialized]
		public Vector3[] solvePositions;

		[NonSerialized]
		public Vector3[] splineTargetPositions;

		[NonSerialized]
		public Vector3[] posePositions;

		[NonSerialized]
		public Quaternion[] poseRotations;

		[NonSerialized]
		public Quaternion[] poseReferenceLocalRotations;

		[NonSerialized]
		public Vector3[] poseReferencePositions;

		[NonSerialized]
		public Quaternion[] poseReferenceRotations;

		[NonSerialized]
		public float[] poseBendAngles;

		[NonSerialized]
		public SpringVector3[] legFollowSprings;

		[NonSerialized]
		public bool legFollowReady;

		[NonSerialized]
		public float legSpringRangeTimer;

		[NonSerialized]
		public float legSpringRangeWeight;

		[NonSerialized]
		public Vector3[] continuityPositions;

		[NonSerialized]
		public Vector3[] continuityTargets;

		[NonSerialized]
		public Vector3[] continuitySamples;

		[NonSerialized]
		public Vector3[] continuityDirections;

		[NonSerialized]
		public Vector3 continuityRoot;

		[NonSerialized]
		public Quaternion continuityRotation;

		[NonSerialized]
		public int continuityFrame = -1;

		[NonSerialized]
		public Vector3 legFollowFrameRoot;

		[NonSerialized]
		public Quaternion legFollowFrameRotation;

		[NonSerialized]
		public float[] softBendPreviousAngles;

		[NonSerialized]
		public bool[] softBendPreviousValid;

		[NonSerialized]
		public Vector3[] jointHingeAxesWorld;

		[NonSerialized]
		public int softBendDynamicsFrame = -1;

		[NonSerialized]
		public float networkGroundingTimer;

		[NonSerialized]
		public bool networkGroundingPlant;

		[NonSerialized]
		public Vector3 networkGroundingTargetWorld;

		[NonSerialized]
		public Vector3 networkGroundingPosition;

		[NonSerialized]
		public Vector3 networkGroundingPositionVelocity;

		[NonSerialized]
		public Vector3 networkGroundingNormalWorld;

		[NonSerialized]
		public Transform networkGroundingSupportTransform;

		[NonSerialized]
		public Vector3 networkGroundingSupportLocalPosition;

		[NonSerialized]
		public Vector3 networkGroundingSupportLocalNormal;

		[NonSerialized]
		public NetworkGroundingCorrectionState networkRotationCorrectionState;

		[NonSerialized]
		public float networkRotationCorrectionTimer;

		[NonSerialized]
		public float networkRotationCorrectionWeight;

		[NonSerialized]
		public float networkRotationCorrectionStartWeight;

		[NonSerialized]
		public Quaternion[] networkRotationCorrectionTargets;

		[NonSerialized]
		public WalkChain mirrorSource;

		[NonSerialized]
		public bool bindCaptured;
	}

	private sealed class HorseGaitProfile
	{
		public readonly string name;

		public readonly WalkMotionDirection direction;

		public readonly float referenceSpeed;

		public readonly float playbackSpeed;

		public readonly float stanceFraction;

		public readonly float strideHalfPerLegLength;

		public readonly float liftPerLegLength;

		public readonly float jointFlexion;

		public readonly float lateralHalfPerLegLength;

		public readonly float stanceCompression;

		public readonly bool sideStep;

		public HorseGaitProfile(string _name, WalkMotionDirection _direction, float _referenceSpeed, float _playbackSpeed, float _stanceFraction, float _strideHalfPerLegLength, float _liftPerLegLength, float _jointFlexion, float _lateralHalfPerLegLength, float _stanceCompression, bool _sideStep = false)
		{
			name = _name;
			direction = _direction;
			referenceSpeed = _referenceSpeed;
			playbackSpeed = _playbackSpeed;
			stanceFraction = _stanceFraction;
			strideHalfPerLegLength = _strideHalfPerLegLength;
			liftPerLegLength = _liftPerLegLength;
			jointFlexion = _jointFlexion;
			lateralHalfPerLegLength = _lateralHalfPerLegLength;
			stanceCompression = _stanceCompression;
			sideStep = _sideStep;
		}
	}

	[Tooltip("the pose animator this walk layers on top of. auto-grabbed from this object or its parents if empty.")]
	public BotSystemSpringPoseAnimator poseAnimator;

	[Tooltip("splines live in this transform's local space so they travel and turn with the actor. falls back to the animator's main actor transform, then this transform.")]
	public Transform walkSpace;

	[Tooltip("full walk cycles per second at speed multiplier 1")]
	public float defaultCyclesPerSecond = 1f;

	[Tooltip("seconds to blend the walk in over the pose")]
	public float blendInTime = 0.15f;

	[Tooltip("seconds to blend back out to the pose")]
	public float blendOutTime = 0.25f;

	[Tooltip("seconds a limb takes to hand control between the walk solver and a spring pose override")]
	public float chainPoseOverrideBlendTime = 0.1f;

	[Tooltip("response time used when lerping between named motion splines and their playback speeds")]
	public float motionBlendTime = 0.16f;

	[Tooltip("response time for stride scale and step lead. every gait hand-off deforms the loops smoothly instead of resizing them in one frame, no matter how hard the gait code yanks them")]
	public float strideScaleSmoothTime = 0.1f;

	public float networkGroundingPositionSmoothTime = 0.055f;

	public float networkGroundingMaxCorrectionSpeed = 5f;

	public float networkGroundingFirmDistance = 0.004f;

	public float networkGroundingHoldTime = 0.22f;

	public float networkRotationCorrectionInTime = 0.045f;

	public float networkRotationCorrectionOutTime = 0.12f;

	[Range(0f, 90f)]
	public float networkRotationCorrectionMaxTwist = 30f;

	public float networkPhaseCorrectionSmoothTime = 0.06f;

	public float networkPhaseCorrectionMaxSpeed = 2.5f;

	public float cullingWakeBlendTime = 0.12f;

	[Tooltip("keeps every leg segment at its authored length instead of stretching the meshes between spline points")]
	public bool preserveBoneLengths = true;

	[Tooltip("rigid-chain solver passes... more passes hold both the hip and hoof more accurately")]
	[Range(2f, 12f)]
	public int lengthSolveIterations = 8;

	[Tooltip("how strongly the exact-length solver keeps knees, hocks and lower joints oriented toward their sampled spline positions")]
	[Range(0f, 1f)]
	public float splineAdherence = 0.9f;

	[Tooltip("constraint sweeps used to find the closest rigid leg shape to all sampled spline joints")]
	[Range(1f, 6f)]
	public int splineAdherenceIterations = 3;

	[Tooltip("fraction of full leg extension available to the solver. reserves a small amount of bend so stride scaling and grounding cannot straighten the leg and erase its lift arc")]
	[Range(0.9f, 0.999f)]
	public float splineReachSafety = 0.985f;

	[Tooltip("fraction of the remaining horizontal reach used as a continuous soft zone. authored gallop targets are compressed through this zone instead of stopping against a hard reach circle")]
	[Range(0.02f, 0.4f)]
	public float splineReachSoftZone = 0.18f;

	[Tooltip("how much the mid joints ride along with the body's bob, sway and flinches. fades out down the chain so the feet always stay put.")]
	[Range(0f, 1f)]
	public float bodyFollow = 0.75f;

	[Tooltip("makes every leg joint follow its solved position through one connected spring chain. the body-side root stays exact while knees, hocks and the hoof move smoothly.")]
	public bool springLegJoints = true;

	[Tooltip("natural frequency of the articulated-joint follow. lower is slower and softer.")]
	public float legSpringSpeed = 9f;

	[Tooltip("below 1 lets it rebound a little... 0.68 is soft without wobbling all over the place")]
	[Range(0.1f, 1.5f)]
	public float legSpringDamping = 0.68f;

	[Tooltip("maximum world-space follow-through for a joint. the hoof automatically uses a tighter part of this range so grounding stays precise.")]
	public float legSpringMaxLag = 0.09f;

	[Tooltip("root movement at 60 fps that counts as a teleport. slower frames allow more movement so fast running keeps its joint follow.")]
	public float legSpringTeleportDistance = 0.75f;

	[Tooltip("how quickly a joint outside its authored bend range is urged back. the further past the edge the harder it pushes, so the edge never snaps")]
	public float softBendLimitReturnSpeed = 8f;

	[Tooltip("removes outward joint motion after crossing a bend edge. resistance grows with overtravel while inward motion remains free.")]
	[Range(0f, 1f)]
	public float softBendLimitDamping = 0.65f;

	[Tooltip("degrees a joint may travel beyond its soft range before the distant emergency bound. this safety bound only stops impossible foldovers... normal motion uses the soft force")]
	[Range(5f, 90f)]
	public float softBendLimitMaxOvertravel = 10f;

	[Tooltip("joints without authored bend limits derive them from every authored motion plus the bind pose. the leg then physically cannot bend outside what its own gaits and stance actually use")]
	public bool autoBendLimits = true;

	[Tooltip("degrees of freedom added around the sampled bend range of each auto-limited joint")]
	public float autoBendLimitMargin = 15f;

	public bool autoRollLimits = true;

	[Range(0f, 90f)]
	public float autoRollRootLimit = 22f;

	[Range(0f, 90f)]
	public float autoRollLowerLimit = 10f;

	[Range(1f, 90f)]
	public float softRollLimitMaxOvertravel = 20f;

	[Range(0f, 1f)]
	public float softRollLimitDamping = 0.8f;

	public float softRollLimitReturnSpeed = 720f;

	[Tooltip("maximum degrees a stride may turn away from the horse's forward axis. sideways movement still steps diagonally instead of throwing the legs straight out sideways.")]
	[Range(0f, 90f)]
	public float maxStepSteerAngle = 30f;

	[Tooltip("maximum extra sideways meters a hoof may reach away from its authored pose. this also releases a planted hoof before the hip can drag the leg farther.")]
	public float maxFootLateralOffset = 0.2f;

	[Tooltip("response time for per-leg steering direction.. stops velocity noise or state changes from snapping a stride sideways")]
	public float steerSmoothTime = 0.12f;

	[Tooltip("maximum degrees per second a stride direction can turn")]
	public float steerMaxAngularSpeed = 240f;

	[Tooltip("response time for forward step lead changes")]
	public float steerLeadSmoothTime = 0.1f;

	[Tooltip("time for a chain to blend between shared steering and its own front/back steering source")]
	public float steerOwnershipBlendTime = 0.08f;

	[Tooltip("each leg raycasts down from its base and shifts the whole leg so steps land on stairs and slopes. off = loops play back exactly as authored.")]
	public bool groundSnap;

	[Tooltip("extra layers the feet snap to. leave empty for Default; PhysGrabObject layers are always included.")]
	public LayerMask groundSnapMask;

	[Tooltip("minimum length of the downward footing probe. hits beyond the leg's own reach are rejected, so a long probe is safe and only helps find low footing")]
	public float groundSnapRayDown = 2.5f;

	[Tooltip("meters the grounding ray continues beyond the current hoof target along the hip-to-hoof line")]
	public float groundSnapRayPastFoot = 0.2f;

	[Tooltip("max meters a leg gets pushed up or dropped down by the correction")]
	public float groundSnapMaxAdjust = 0.75f;

	[Tooltip("meters per second the correction is allowed to change, keeps steps from popping")]
	public float groundSnapAdjustSpeed = 6f;

	[Tooltip("response time for the height correction. the ease in and out is what gives every step its weight instead of a constant-speed slide")]
	public float groundSnapAdjustSmoothTime = 0.06f;

	[Tooltip("minimum seconds a leg keeps its chosen support collider before another surface may replace it")]
	public float groundSnapContactHoldTime = 0.12f;

	[Tooltip("seconds a different collider must remain the best ground before the leg commits to it... stops contact spam at seams and overlapping props")]
	public float groundSnapSwitchConfirmTime = 0.06f;

	[Tooltip("seconds a chosen support survives a missed raycast, so triangle edges and small gaps cannot flicker grounding")]
	public float groundSnapMissGraceTime = 0.12f;

	[Tooltip("maximum horizontal distance between the leg base and its remembered support before that stale support is released")]
	public float groundSnapContactLeash = 0.55f;

	[Tooltip("meters a physics support may carry a standing hoof from its planted point before the horse finds new footing")]
	public float groundSnapIdleSupportLeash = 0.35f;

	[Tooltip("maximum horizontal distance between a standing hoof and its leg origin before the horse finds new footing")]
	public float groundSnapIdleOriginLeash = 0.65f;

	[Tooltip("horizontal distance from the authored idle hoof position that requests a corrective step while standing")]
	public float groundSnapIdlePoseTolerance = 0.08f;

	[Tooltip("seconds the standing support must stay outside either leash before a new footing step begins")]
	public float groundSnapIdleReplantTime = 0.08f;

	[Tooltip("degrees a physics support may twist a standing hoof away from its planted rotation before the horse finds new footing")]
	public float groundSnapIdleTwistLimit = 50f;

	[Tooltip("meters the current ground surface may sit above or below a standing hoof's captured point before the horse finds new footing. catches stale captures when the floor under the horse changes")]
	public float groundSnapIdleVerticalLeash = 0.3f;

	[Tooltip("seconds after a footing recovery ends before the standing checks may start another one. re-footing can never chain into an endless stepping loop")]
	public float footingRecoveryCooldown = 1f;

	[Tooltip("how quickly the chosen point follows the actor across the same surface. collider choice stays locked while the point keeps up with the leg")]
	public float groundSnapSurfaceFollowSpeed = 18f;

	[Tooltip("holds stance feet in world space so the body travels over them instead of sliding them over the floor")]
	public bool footPlant;

	[Tooltip("meters above the authored lowest hoof point that still count as ground contact")]
	public float footPlantHeight = 0.025f;

	[Tooltip("a planted hoof must rise this high before it releases.. the gap from plant height stops contact chatter")]
	public float footPlantReleaseHeight = 0.04f;

	[Tooltip("how quickly a hoof grips and releases its planted position")]
	public float footPlantBlendSpeed = 18f;

	[Tooltip("response time for how much the planted foot takes over, so choosing a ground point never moves the hoof there in one frame")]
	public float footPlantBlendSmoothTime = 0.08f;

	[Tooltip("response time for the standing hoof lock when entering or leaving idle")]
	public float idleGroundBlendTime = 0.08f;

	[Tooltip("hoof lift above its stop-settle standing target needed before that target may re-derive under the still-gliding body. a hoof that is down holds its spot like a plant instead of skating along")]
	public float stopRetargetLiftHeight = 0.04f;

	[Tooltip("response time for the stop standing point when a lifted hoof updates where it needs to land")]
	public float stopRetargetSmoothTime = 0.08f;

	[Tooltip("maximum world speed of that standing-point correction, so a new ground result can never pop a whole leg sideways")]
	public float stopRetargetMaxSpeed = 3f;

	[Tooltip("seconds the knees take to gain their extra standing stability during a stop")]
	public float stopJointStabilityBlendTime = 0.12f;

	[Tooltip("extra hinge-plane support while the stride is shrinking and the hooves are finding standing ground")]
	[Range(0f, 1f)]
	public float stopJointPlaneStrength = 0.9f;

	[Tooltip("how much positional spring lag remains in the knees at full stop stability")]
	[Range(0.05f, 1f)]
	public float stopJointSpringLagScale = 0.3f;

	[Tooltip("distance from the selected support point where the smooth approach becomes a firm ground lock")]
	public float footGroundLockDistance = 0.015f;

	[Tooltip("seconds the last little grounding gap takes to ease shut after the lock engages, so becoming firm never reads as a step")]
	public float footGroundLockEaseTime = 0.06f;

	[Tooltip("response time for the sole-leveling grip so a support change can never step the hoof rotation in one frame")]
	public float footSoleLevelSmoothTime = 0.04f;

	[Tooltip("shapes how much of the planted-foot correction reaches each joint. 1 moves the whole leg progressively, higher values keep more motion in the lower leg")]
	public float footPlantChainFalloff = 1.2f;

	[Tooltip("fraction of a cycle the released hoof spends easing its horizontal catch-up into the swing arc. the hoof lifts with the spline immediately, only its forward drift is spread out.")]
	[Range(0.02f, 0.5f)]
	public float footPlantCarryPhase = 0.18f;

	[Tooltip("seconds the release carry may last at most, so a paused cycle can never hold a hoof")]
	public float footPlantCarryMaxTime = 0.5f;

	[Tooltip("fraction of the chain's stretch limit where a trailing planted hoof breaks over and lets go, like a real hoof rolling off its toe. stops fast gaits from dragging a planted hoof into the air.")]
	[Range(0.8f, 1f)]
	public float footPlantReachRelease = 0.975f;

	[Tooltip("scales every leg's stride so all hooves cover the same ground per cycle as the authored average. legs with a shorter authored stroke stop lunging forward at lift-off to catch up.")]
	public bool strideEqualize = true;

	[Tooltip("keeps each hoof's complete orientation inside a natural cone around its ground-leveled pose heading. pitch, yaw AND roll are all limited, so a hoof can never twist upside down")]
	public bool footRotationLimits = true;

	[Tooltip("maximum degrees the toe may point down from the leveled sole. 90 is a fully pointed ballerina foot")]
	[Range(0f, 90f)]
	public float footPitchDownLimit = 90f;

	[Tooltip("maximum degrees the toe may tilt up from the leveled sole")]
	[Range(0f, 90f)]
	public float footPitchUpLimit = 35f;

	[Tooltip("maximum degrees the toe may swing left or right of the pose heading")]
	[Range(0f, 90f)]
	public float footYawLimit = 20f;

	[Tooltip("maximum degrees the sole may bank around the toe-heel line")]
	[Range(0f, 90f)]
	public float footRollLimit = 20f;

	[Tooltip("degrees before each edge where resistance starts. rotation is compressed through this zone and approaches the edge without ever stopping against it")]
	[Range(1f, 45f)]
	public float footRotationSoftZone = 12f;

	public List<WalkChain> chains = new List<WalkChain>();

	[Tooltip("any number of named spline animations. use the scene-view picker to duplicate, rename and edit them quickly.")]
	public List<WalkMotion> motions = new List<WalkMotion>();

	[SerializeField]
	[HideInInspector]
	private int horseMotionPresetVersion;

	[NonSerialized]
	private bool motionLibraryReady;

	internal float walkPhase;

	internal float walkPhaseDelta;

	internal float walkWeight;

	internal float walkStrideScale = 1f;

	internal float walkStepLead;

	private Quaternion walkMoveYawRotation = Quaternion.identity;

	private bool walkMoveYawActive;

	private float walkImpulseTimer;

	private float walkWeightVelocity;

	private float walkStrideScaleTarget = 1f;

	private float walkStrideScaleVelocity;

	private float walkStepLeadTarget;

	private float walkStepLeadVelocity;

	private float poseLocomotionTimer;

	private float poseLocomotionWeight;

	private float idleGroundImpulseTimer;

	private float idleGroundWeight;

	private float idleGroundWeightVelocity;

	private float footingRecoveryRequestTimer;

	private float footingRecoveryCooldownTimer;

	private bool footingRecoveryActive;

	internal float walkSpeedMultiplier = 1f;

	private bool phaseHeldForRecovery;

	private bool bindsCaptured;

	private float requestedMotionBlendTime;

	private bool motionWeightsInitialized;

	private bool motionAggregatesCached;

	private int motionSampleRevision;

	private float motionWeightSumCached;

	private float blendedMotionPlaybackSpeedCached = 1f;

	private float sidewaysMotionWeightCached;

	private float networkPhaseTarget;

	private float networkPhaseSpeed;

	private float networkPhaseTimer;

	private float networkPhaseVelocity;

	private float gameplaySimulationOverrideTimer;

	private float compactFootingTimer;

	private float gaitGroundingTimer;

	private float legContinuityTimer;

	private float legContinuityWeight;

	private float swingLiftTimer;

	private float swingLiftScale = 1f;

	private float swingLiftScaleTarget = 1f;

	private float swingLiftScaleVelocity;

	private float compactFootingMinimumRadius;

	private float compactFootingMaximumInset;

	private float compactFootingStepTime;

	private float compactFootingSearchInterval;

	private bool poseCullingActivePrevious = true;

	private float cullingWakeBlendTimer;

	private HashSet<string> walkWarningsLogged = new HashSet<string>();

	private readonly RaycastHit[] groundSnapHits = new RaycastHit[64];

	private readonly Dictionary<Collider, GroundColliderCache> groundColliderCaches = new Dictionary<Collider, GroundColliderCache>();

	private int groundSnapDefaultMask;

	private int physGrabLayerMask;

	private int cachedGroundSnapMaskValue;

	private int combinedGroundSnapMask;

	private bool combinedGroundSnapMaskCached;

	private float ceilingGroundingTimer;

	private float groundUpSign = 1f;

	private const float maxStretch = 50f;

	private const float minimumActiveSpeedMultiplier = 0.01f;

	private const int currentHorseMotionPresetVersion = 1;

	private static readonly float[] autoBendSampleScales = new float[3] { 0f, 1f, 2.2f };

	private static readonly HorseGaitProfile[] horseGaitProfiles = new HorseGaitProfile[5]
	{
		new HorseGaitProfile("Walk", WalkMotionDirection.Forward, 1.25f, 0.98f, 0.625f, 0.34f, 0.22f, 0.1f, 0.008f, 0.012f),
		new HorseGaitProfile("Trot", WalkMotionDirection.Forward, 2.2f, 1.5f, 0.4375f, 0.35f, 0.24f, 0.16f, 0.006f, 0.018f),
		new HorseGaitProfile("Run / Canter", WalkMotionDirection.Forward, 3f, 1.5f, 0.4f, 0.37f, 0.27f, 0.21f, 0.008f, 0.025f),
		new HorseGaitProfile("Full Stride / Gallop", WalkMotionDirection.Forward, 4.2f, 1.7f, 0.3f, 0.4f, 0.3f, 0.25f, 0.01f, 0.03f),
		new HorseGaitProfile("Side Step", WalkMotionDirection.Sideways, 1f, 0.95f, 0.625f, 0.18f, 0.23f, 0.18f, 0.14f, 0.014f, _sideStep: true)
	};

	internal bool CullingSimulationActive
	{
		get
		{
			if (poseCullingActivePrevious)
			{
				if ((bool)poseAnimator)
				{
					return poseAnimator.CullingSimulationActive;
				}
				return true;
			}
			return false;
		}
	}

	private Vector3 GroundUp => Vector3.up * groundUpSign;

	public bool WalkActive => walkWeight > 0f;

	internal bool LegContinuityActive => legContinuityWeight > 0f;

	private void Awake()
	{
		groundColliderCaches.Clear();
		groundSnapDefaultMask = LayerMask.GetMask("Default");
		physGrabLayerMask = SemiFunc.LayerMaskGetPhysGrabObject().value;
		if ((bool)GetComponent<BotSystemSpringPoseAnimatorPose>())
		{
			Debug.LogWarning("walk component on '" + base.name + "' sits on a pose object, that's a leftover from duplicating the rig. disabling it, remove the component when you get a chance.");
			base.enabled = false;
			return;
		}
		FindPoseAnimator();
		ResolveWalkSpace();
		EnsureMotionLibrary();
		InitializeMotionWeights();
		CaptureBinds();
		LinkMirrorSources();
	}

	private void OnDisable()
	{
		RuntimeOverridesReset();
	}

	private void RuntimeOverridesReset()
	{
		ceilingGroundingTimer = 0f;
		groundUpSign = 1f;
		ResetAllGrounding();
		foreach (WalkChain chain in chains)
		{
			if (chain != null)
			{
				chain.poseOverrideTimer = 0f;
				chain.poseOverrideWeight = 0f;
				chain.poseOverrideWeightVelocity = 0f;
				chain.poseGroundingBlendTimer = 0f;
				chain.footSwingTimer = 0f;
				chain.legSpringRangeTimer = 0f;
				chain.legSpringRangeWeight = 0f;
			}
		}
		groundColliderCaches.Clear();
		poseLocomotionTimer = 0f;
		poseLocomotionWeight = 0f;
		gameplaySimulationOverrideTimer = 0f;
		poseCullingActivePrevious = false;
		cullingWakeBlendTimer = 0f;
	}

	internal void FullReset()
	{
		RestoreBindGeometry();
		walkStrideScaleTarget = 1f;
		walkStepLeadTarget = 0f;
		walkStepLead = 0f;
		walkStepLeadVelocity = 0f;
		RuntimeOverridesReset();
		ResetWalkPhase();
		networkPhaseSpeed = 0f;
		InitializeMotionWeights();
	}

	private void RestoreBindGeometry()
	{
		bool flag = (bool)poseAnimator && poseAnimator.stretchAlongY;
		foreach (WalkChain chain in chains)
		{
			if (chain == null || !chain.bindCaptured || chain.bones == null)
			{
				continue;
			}
			for (int i = 0; i < chain.bones.Count; i++)
			{
				Transform transform = chain.bones[i];
				if ((bool)transform && chain.bindLocalPosition != null && i < chain.bindLocalPosition.Length)
				{
					transform.localPosition = chain.bindLocalPosition[i];
				}
				if (chain.meshes == null || i >= chain.meshes.Length || !chain.meshes[i])
				{
					continue;
				}
				Transform transform2 = chain.meshes[i];
				Vector3 localScale = transform2.localScale;
				if (flag)
				{
					if (chain.bindMeshScaleY == null || i >= chain.bindMeshScaleY.Length)
					{
						continue;
					}
					localScale.y = chain.bindMeshScaleY[i];
				}
				else
				{
					if (chain.bindMeshScaleZ == null || i >= chain.bindMeshScaleZ.Length)
					{
						continue;
					}
					localScale.z = chain.bindMeshScaleZ[i];
				}
				transform2.localScale = localScale;
			}
		}
	}

	private void LateUpdate()
	{
		CeilingGroundingTick();
		if (Time.deltaTime <= 0f)
		{
			walkPhaseDelta = 0f;
			return;
		}
		bool num = gameplaySimulationOverrideTimer > 0f;
		if (gameplaySimulationOverrideTimer > 0f)
		{
			gameplaySimulationOverrideTimer = Mathf.Max(0f, gameplaySimulationOverrideTimer - Time.deltaTime);
		}
		bool flag = num || !poseAnimator || poseAnimator.CullingSimulationActive;
		gaitGroundingTimer = Mathf.Max(0f, gaitGroundingTimer - Time.deltaTime);
		LegContinuityOverrideTick();
		SwingLiftOverrideTick();
		PoseOverrideTick();
		CompactFootingOverrideTick();
		PoseLocomotionTick();
		IdleGroundTick();
		WalkImpulseTick();
		StrideScaleTick();
		MotionBlendTick();
		WalkPhaseTick();
		foreach (WalkChain chain in chains)
		{
			if (chain != null && chain.footSwingTimer > 0f)
			{
				chain.footSwingTimer = Mathf.Max(0f, chain.footSwingTimer - Time.deltaTime);
			}
			ChainLegSpringRangeTick(chain);
			SteeringTick(chain);
			if (chain != null && chain.steerTimer > 0f)
			{
				chain.steerTimer = Mathf.Max(0f, chain.steerTimer - Time.deltaTime);
			}
		}
		if (!flag)
		{
			poseCullingActivePrevious = false;
			GroundSupportRefreshTick();
			return;
		}
		if (!poseCullingActivePrevious)
		{
			CullingWake();
		}
		poseCullingActivePrevious = true;
		CullingWakeBlendTick();
		ApplyWalk();
	}

	internal void GameplaySimulationOverride(float _time = 0.1f)
	{
		_time = Mathf.Max(0f, _time);
		gameplaySimulationOverrideTimer = Mathf.Max(gameplaySimulationOverrideTimer, _time);
		if ((bool)poseAnimator)
		{
			poseAnimator.CullingOverride(_time);
		}
	}

	internal void OverrideCompactFooting(float _minimumRadius, float _maximumInset, float _stepTime, float _searchInterval, float _time = 0.1f)
	{
		compactFootingTimer = Mathf.Max(compactFootingTimer, _time);
		compactFootingMinimumRadius = Mathf.Max(0.08f, _minimumRadius);
		compactFootingMaximumInset = Mathf.Max(0f, _maximumInset);
		compactFootingStepTime = Mathf.Max(0.08f, _stepTime);
		compactFootingSearchInterval = Mathf.Max(0.03f, _searchInterval);
	}

	private void CompactFootingOverrideTick()
	{
		compactFootingTimer = Mathf.Max(0f, compactFootingTimer - Time.deltaTime);
		foreach (WalkChain chain in chains)
		{
			if (chain != null)
			{
				chain.compactFootingBlend = Mathf.MoveTowards(chain.compactFootingBlend, CompactFootingOwnsChain(chain) ? 1f : 0f, Time.deltaTime / 0.12f);
				if (!(compactFootingTimer > 0f) || !(groundUpSign > 0f) || !(chain.poseOverrideTimer <= 0f) || !(chain.poseOverrideWeight < 0.001f))
				{
					CompactFootingReset(chain);
				}
			}
		}
	}

	private void CompactFootingReset(WalkChain _chain)
	{
		_chain.compactFootingState = CompactFootingState.None;
		_chain.compactFootingProbeTimer = 0f;
		_chain.compactFootingMissTime = 0f;
		_chain.compactFootingStepTimer = 0f;
		_chain.compactFootingSearchIndex = 0;
		_chain.compactFootingSupport = null;
		_chain.compactFootingPullWeight = 0f;
	}

	private Vector3 CompactFootingCenter()
	{
		Vector3 zero = Vector3.zero;
		int num = 0;
		foreach (WalkChain chain in chains)
		{
			if (chain != null && chain.bindCaptured)
			{
				zero += walkSpace.TransformPoint(chain.bindRootWalkLocal);
				num++;
			}
		}
		if (num <= 0)
		{
			return walkSpace.position;
		}
		return zero / num;
	}

	internal bool CompactFootingOwnsChain(WalkChain _chain)
	{
		if (compactFootingTimer > 0f && _chain != null)
		{
			return _chain.compactFootingState != CompactFootingState.None;
		}
		return false;
	}

	internal float CompactFootingPull(int _index, out Vector3 _direction)
	{
		_direction = Vector3.zero;
		if (compactFootingTimer <= 0f || _index < 0 || _index >= chains.Count)
		{
			return 0f;
		}
		WalkChain walkChain = chains[_index];
		if (walkChain == null || walkChain.compactFootingPullWeight <= 0f || walkChain.bones.Count < 2 || !walkChain.bones[0])
		{
			return 0f;
		}
		_direction = Vector3.ProjectOnPlane(walkChain.bones[0].position - CompactFootingCenter(), Vector3.up).normalized;
		return walkChain.compactFootingPullWeight;
	}

	private bool CompactFootingProbe(WalkChain _chain, Vector3 _candidate, out RaycastHit _hit, out Vector3 _target, float _reachMargin = 0f)
	{
		_hit = default;
		_target = _candidate;
		Vector3 vector = _chain.posePositions[0];
		float num = ChainMaxReach(_chain);
		Vector3 origin = new Vector3(_candidate.x, vector.y + 0.1f, _candidate.z);
		if (!TryFindGroundHit(origin, Vector3.down, num + 0.2f, GroundSnapCombinedMask(), out _hit))
		{
			return false;
		}
		if (_hit.normal.y < 0.45f)
		{
			return false;
		}
		_target = _hit.point + Vector3.up * FootSoleLift(_chain, _chain.bones.Count);
		if ((_target - vector).sqrMagnitude > (num + _reachMargin) * (num + _reachMargin))
		{
			return false;
		}
		return true;
	}

	private bool CompactFootingCandidate(WalkChain _chain, Vector3 _candidate, out RaycastHit _hit, out Vector3 _target)
	{
		if (!CompactFootingProbe(_chain, _candidate, out _hit, out _target))
		{
			return false;
		}
		float num = Mathf.Min(0.04f, compactFootingMinimumRadius * 0.25f);
		for (int i = 0; i < 4; i++)
		{
			Vector3 vector = ((i < 2) ? Vector3.right : Vector3.forward);
			vector *= ((i % 2 == 0) ? 1f : (-1f)) * num;
			if (!CompactFootingProbe(_chain, _candidate + vector, out var _hit2, out var _))
			{
				return false;
			}
			if (_hit2.collider != _hit.collider || Mathf.Abs(_hit2.point.y - _hit.point.y) > num * 2f)
			{
				return false;
			}
		}
		foreach (WalkChain chain in chains)
		{
			if (chain != null && chain != _chain && (bool)chain.compactFootingSupport && (chain.compactFootingState == CompactFootingState.Step || chain.compactFootingState == CompactFootingState.Supported || chain.compactFootingState == CompactFootingState.Return))
			{
				Vector3 vector2 = chain.compactFootingSupport.transform.TransformPoint(chain.compactFootingSupportLocalPosition);
				if (Vector3.ProjectOnPlane(_target - vector2, Vector3.up).sqrMagnitude < num * num * 4f)
				{
					return false;
				}
			}
		}
		return true;
	}

	private void CompactFootingSearchBegin(WalkChain _chain)
	{
		_chain.compactFootingState = CompactFootingState.Search;
		_chain.compactFootingProbeTimer = 0f;
		_chain.compactFootingSearchIndex = 0;
		_chain.compactFootingSupport = null;
		_chain.compactFootingSpring.lastPosition = FootVisiblePosition(_chain, _chain.bones[_chain.bones.Count - 1]);
		_chain.compactFootingSpring.springVelocity = Vector3.zero;
	}

	private void CompactFootingStepBegin(WalkChain _chain, RaycastHit _hit, Vector3 _target, CompactFootingState _state)
	{
		_chain.compactFootingState = _state;
		_chain.compactFootingStepTimer = 0f;
		_chain.compactFootingStart = FootVisiblePosition(_chain, _chain.bones[_chain.bones.Count - 1]);
		_chain.compactFootingSupport = _hit.collider;
		_chain.compactFootingSupportLocalPosition = _hit.collider.transform.InverseTransformPoint(_target);
		_chain.compactFootingSupportLocalPoint = _hit.collider.transform.InverseTransformPoint(_hit.point);
		_chain.compactFootingSupportLocalNormal = _hit.collider.transform.InverseTransformDirection(_hit.normal);
		_chain.compactFootingProbeTimer = compactFootingSearchInterval;
	}

	private void CompactFootingContactsRelease(WalkChain _chain)
	{
		ClearGroundSupport(_chain);
		_chain.footPlantActive = false;
		_chain.footPlantWeight = 0f;
		_chain.footPlantWeightVelocity = 0f;
		_chain.footPlantCarryWeight = 0f;
		_chain.footPlantSupportTransform = null;
		_chain.footPlantSupportCollider = null;
		_chain.idleGroundCaptured = false;
		_chain.footingStepRequested = false;
		_chain.footEndpointState = FootEndpointState.Free;
		_chain.footGroundLockTargetValid = false;
		FootPlantStepReset(_chain);
		ClearChainRecoveryStep(_chain);
	}

	private void CompactFootingPlant(WalkChain _chain, Vector3 _target)
	{
		Transform transform = _chain.compactFootingSupport.transform;
		_chain.groundSupportValid = true;
		_chain.groundSupportCollider = _chain.compactFootingSupport;
		_chain.groundSupportTransform = transform;
		_chain.groundSupportLocalPoint = _chain.compactFootingSupportLocalPoint;
		_chain.groundSupportLocalNormal = _chain.compactFootingSupportLocalNormal;
		_chain.groundSupportWorldPoint = transform.TransformPoint(_chain.groundSupportLocalPoint);
		_chain.groundSupportWorldNormal = transform.TransformDirection(_chain.groundSupportLocalNormal).normalized;
		_chain.groundSupportMissTime = 0f;
		_chain.footPlantPosition = _target;
		_chain.footPlantActive = true;
		_chain.footPlantWeight = 1f;
		_chain.footPlantCarryWeight = 1f;
		_chain.footPlantLateralReleased = false;
		_chain.footPlantReachReleased = false;
		_chain.footPlantSupportTransform = transform;
		_chain.footPlantSupportCollider = _chain.compactFootingSupport;
		_chain.footPlantSupportLocalPosition = _chain.compactFootingSupportLocalPosition;
	}

	private bool CompactFootingTick(WalkChain _chain, Vector3[] _positions, int _n, float _clearance)
	{
		if (compactFootingTimer <= 0f || !groundSnap || groundUpSign < 0f || _chain.poseOverrideTimer > 0f || _chain.poseOverrideWeight > 0.001f)
		{
			return false;
		}
		if (_chain.networkGroundingTimer > 0f)
		{
			CompactFootingReset(_chain);
			return false;
		}
		_chain.compactFootingProbeTimer = Mathf.Max(0f, _chain.compactFootingProbeTimer - Time.deltaTime);
		_chain.compactFootingPullWeight = Mathf.MoveTowards(_chain.compactFootingPullWeight, (_chain.compactFootingState == CompactFootingState.Dangle) ? 1f : 0f, Time.deltaTime * 4f);
		if (gaitGroundingTimer > 0f && _clearance > footPlantReleaseHeight && walkWeight > 0.1f && !phaseHeldForRecovery)
		{
			if (_chain.compactFootingState != CompactFootingState.None)
			{
				CompactFootingContactsRelease(_chain);
			}
			CompactFootingReset(_chain);
			return false;
		}
		Vector3 vector = _chain.posePositions[_n - 1];
		if (_chain.compactFootingState == CompactFootingState.None)
		{
			if (_chain.recoveryStepActive || _chain.footPlantStepTimer > 0f || (_clearance > footPlantReleaseHeight && walkWeight > 0.1f))
			{
				return false;
			}
			if (_chain.compactFootingProbeTimer > 0f)
			{
				return false;
			}
			_chain.compactFootingProbeTimer = compactFootingSearchInterval;
			Vector3 candidate = _positions[_n - 1];
			if (_chain.footPlantActive)
			{
				candidate = _chain.footPlantPosition;
			}
			else if (_chain.idleGroundCaptured)
			{
				candidate = _chain.idleGroundPosition;
			}
			float reachMargin = ((_chain.footEndpointState == FootEndpointState.Grounded) ? (ChainTotalLength(_chain) * 0.15f) : 0f);
			if (CompactFootingProbe(_chain, candidate, out var _, out var _, reachMargin) && (ChainFootContactSupported(_chain) || (_chain.footPlantActive && walkStrideScaleTarget > 0f && !phaseHeldForRecovery)))
			{
				_chain.compactFootingMissTime = 0f;
				return false;
			}
			_chain.compactFootingMissTime += compactFootingSearchInterval;
			if (_chain.compactFootingMissTime < 0.12f)
			{
				return false;
			}
			CompactFootingSearchBegin(_chain);
		}
		CompactFootingState compactFootingState = _chain.compactFootingState;
		if (compactFootingState == CompactFootingState.Step || compactFootingState == CompactFootingState.Supported || compactFootingState == CompactFootingState.Return)
		{
			Collider compactFootingSupport = _chain.compactFootingSupport;
			bool flag = (bool)compactFootingSupport && ValidGroundCollider(compactFootingSupport);
			Vector3 vector2 = (flag ? compactFootingSupport.transform.TransformPoint(_chain.compactFootingSupportLocalPosition) : Vector3.zero);
			float num = ChainMaxReach(_chain);
			flag = flag && (vector2 - _positions[0]).sqrMagnitude <= num * num;
			if (flag && _chain.compactFootingProbeTimer <= 0f)
			{
				_chain.compactFootingProbeTimer = compactFootingSearchInterval;
				flag = CompactFootingProbe(_chain, vector2, out var _hit2, out var _target2) && _hit2.collider == compactFootingSupport && Mathf.Abs(_target2.y - vector2.y) < 0.1f;
				if (flag && compactFootingState == CompactFootingState.Supported && CompactFootingCandidate(_chain, vector, out var _hit3, out var _target3))
				{
					CompactFootingStepBegin(_chain, _hit3, _target3, CompactFootingState.Return);
					compactFootingSupport = _chain.compactFootingSupport;
					compactFootingState = CompactFootingState.Return;
					vector2 = _target3;
				}
				else if (flag && compactFootingState == CompactFootingState.Supported && _chain.footPlantReachReleased)
				{
					CompactFootingStepBegin(_chain, _hit2, vector2, CompactFootingState.Step);
					compactFootingState = CompactFootingState.Step;
				}
			}
			if (flag)
			{
				_chain.footingStepRequested = false;
				if (compactFootingState != CompactFootingState.Supported)
				{
					CompactFootingContactsRelease(_chain);
					_chain.compactFootingStepTimer = Mathf.Min(compactFootingStepTime, _chain.compactFootingStepTimer + Time.deltaTime);
					float num2 = Mathf.SmoothStep(0f, 1f, _chain.compactFootingStepTimer / compactFootingStepTime);
					Vector3 target = Vector3.Lerp(_chain.compactFootingStart, vector2, num2);
					target.y += Mathf.Sin(num2 * MathF.PI) * Mathf.Max(0.08f, Mathf.Min(0.22f, FootLiftHeight(_chain)));
					CompactFootingApply(_positions, _n, target);
					if (_chain.compactFootingStepTimer < compactFootingStepTime)
					{
						return true;
					}
					_chain.compactFootingState = CompactFootingState.Supported;
				}
				CompactFootingPlant(_chain, vector2);
				CompactFootingApply(_positions, _n, vector2);
				if (compactFootingState == CompactFootingState.Return)
				{
					_chain.idleGroundPosition = vector2;
					_chain.idleGroundRotation = FootVisibleRotation(_chain, _chain.bones[_n - 1]);
					_chain.idleGroundSupportTransform = compactFootingSupport.transform;
					_chain.idleGroundSupportCollider = compactFootingSupport;
					_chain.idleGroundSupportLocalPosition = compactFootingSupport.transform.InverseTransformPoint(vector2);
					_chain.idleGroundSupportLocalRotation = Quaternion.Inverse(compactFootingSupport.transform.rotation) * _chain.idleGroundRotation;
					_chain.idleGroundCaptureWorldPosition = vector2;
					_chain.idleGroundCaptureWorldRotation = _chain.idleGroundRotation;
					_chain.idleGroundCaptured = true;
					_chain.idleGroundInvalidTimer = 0f;
					CompactFootingReset(_chain);
				}
				return true;
			}
			CompactFootingSearchBegin(_chain);
		}
		CompactFootingContactsRelease(_chain);
		ClearGroundSupport(_chain);
		if (_chain.compactFootingProbeTimer <= 0f)
		{
			_chain.compactFootingProbeTimer = compactFootingSearchInterval;
			if (CompactFootingCandidate(_chain, vector, out var _hit4, out var _target4))
			{
				CompactFootingStepBegin(_chain, _hit4, _target4, CompactFootingState.Return);
			}
			else
			{
				_chain.compactFootingSearchIndex++;
				Vector3 vector3 = CompactFootingCenter();
				Vector3 vector4 = Vector3.ProjectOnPlane(vector - vector3, Vector3.up);
				float num3 = Mathf.Min(compactFootingMaximumInset, Mathf.Max(0f, vector4.magnitude - compactFootingMinimumRadius));
				Vector3 candidate2 = vector - vector4.normalized * (num3 * (float)Mathf.Min(6, _chain.compactFootingSearchIndex) / 6f);
				if (_chain.compactFootingSearchIndex > 6)
				{
					int num4 = _chain.compactFootingSearchIndex - 7;
					float f = (float)(num4 % 8) * MathF.PI * 0.25f;
					float num5 = num3 * ((num4 < 8) ? 0.5f : 1f);
					Vector3 vector5 = ((vector4.sqrMagnitude > 0.0001f) ? (-vector4.normalized) : walkSpace.forward);
					Vector3 vector6 = Vector3.Cross(Vector3.up, vector5);
					candidate2 = vector + (vector5 * Mathf.Cos(f) + vector6 * Mathf.Sin(f)) * num5;
				}
				if (_chain.compactFootingSearchIndex > 22)
				{
					int num6 = _chain.compactFootingSearchIndex - 23;
					candidate2 = new Vector3(_positions[0].x, vector.y, _positions[0].z);
					if (num6 > 0)
					{
						float f2 = (float)(num6 - 1) * MathF.PI * 0.25f;
						float num7 = Mathf.Min(compactFootingMaximumInset, ChainMaxReach(_chain) * 0.25f);
						candidate2 += new Vector3(Mathf.Cos(f2), 0f, Mathf.Sin(f2)) * num7;
					}
				}
				if (CompactFootingCandidate(_chain, candidate2, out var _hit5, out var _target5))
				{
					CompactFootingStepBegin(_chain, _hit5, _target5, CompactFootingState.Step);
				}
				else if (_chain.compactFootingSearchIndex >= 6)
				{
					_chain.compactFootingState = CompactFootingState.Dangle;
					if (_chain.compactFootingSearchIndex >= 31)
					{
						_chain.compactFootingSearchIndex = 0;
					}
				}
			}
		}
		Vector3 targetPosition = _positions[0] + Vector3.down * (ChainMaxReach(_chain) * 0.96f);
		_chain.compactFootingSpring.speed = 9f;
		_chain.compactFootingSpring.damping = 0.65f;
		Vector3 target2 = SemiFunc.SpringVector3Get(_chain.compactFootingSpring, targetPosition);
		if (_chain.compactFootingState == CompactFootingState.Step || _chain.compactFootingState == CompactFootingState.Return)
		{
			target2 = _chain.compactFootingStart;
		}
		CompactFootingApply(_positions, _n, target2);
		return true;
	}

	private void CompactFootingApply(Vector3[] _positions, int _n, Vector3 _target)
	{
		Vector3 vector = _target - _positions[_n - 1];
		for (int i = 1; i < _n; i++)
		{
			_positions[i] += vector * Mathf.SmoothStep(0f, 1f, (float)i / (float)(_n - 1));
		}
	}

	public void WalkImpulse(float _speedMultiplier = 1f, float _strideScale = 1f, Vector3 _worldMoveDirection = default(Vector3), float _stepLead = 0f)
	{
		walkImpulseTimer = 0.1f;
		phaseHeldForRecovery = false;
		walkSpeedMultiplier = Mathf.Max(0.01f, _speedMultiplier);
		walkStrideScaleTarget = _strideScale;
		walkStepLeadTarget = _stepLead;
		Vector3 vector = walkSpace.InverseTransformDirection(_worldMoveDirection);
		vector.y = 0f;
		walkMoveYawActive = vector.sqrMagnitude > 0.0001f;
		if (walkMoveYawActive)
		{
			walkMoveYawRotation = Quaternion.Euler(0f, Mathf.Atan2(vector.x, vector.z) * 57.29578f, 0f);
		}
	}

	public void WalkImpulseReverse(float _speedMultiplier = 1f, float _strideScale = 1f)
	{
		float num = Mathf.Max(0.01f, Mathf.Abs(_speedMultiplier));
		WalkImpulse(num, _strideScale);
		walkSpeedMultiplier = 0f - num;
	}

	public void HoldWalkForRecovery(float _strideScale = 1f)
	{
		walkImpulseTimer = 0.1f;
		phaseHeldForRecovery = true;
		walkSpeedMultiplier = 0f;
		walkStrideScaleTarget = _strideScale;
		walkStepLeadTarget = 0f;
	}

	public void ResetWalkPhase(float _phase = 0f)
	{
		walkPhase = Mathf.Repeat(_phase, 1f);
		walkPhaseDelta = 0f;
		networkPhaseTarget = walkPhase;
		networkPhaseSpeed = 0f;
		networkPhaseTimer = 0f;
		networkPhaseVelocity = 0f;
	}

	internal float RecoveryPipelineAuthority()
	{
		if (!CullingSimulationActive || chains == null)
		{
			return 0f;
		}
		float value = PipelineAuthority();
		foreach (WalkChain chain in chains)
		{
			if (chain != null)
			{
				float num = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(chain.poseOverrideWeight));
				value = Mathf.Min(value, num);
			}
		}
		return Mathf.Clamp01(value);
	}

	internal bool ChainFootLifted(WalkChain _chain, float _heightFraction = 0.2f)
	{
		if (_chain == null)
		{
			return false;
		}
		float num = Mathf.Max(0.005f, FootLiftHeight(_chain) * Mathf.Clamp01(_heightFraction));
		return _chain.actualFootClearance >= num;
	}

	internal bool ChainGroundingSupported(WalkChain _chain)
	{
		if (_chain == null || _chain.footEndpointState != FootEndpointState.Grounded)
		{
			return false;
		}
		if (_chain.bones == null || _chain.bones.Count == 0 || !_chain.bones[_chain.bones.Count - 1])
		{
			return false;
		}
		if (!RefreshGroundSupportWorld(_chain))
		{
			return false;
		}
		if (!GroundSupportMatchesGrounding(_chain, _chain.footGroundLockPlant))
		{
			return false;
		}
		return GroundSupportMatchesFootHeight(_chain, _chain.bones[_chain.bones.Count - 1].position.y);
	}

	internal bool ChainFootContactSupported(WalkChain _chain, bool _previousContact = false)
	{
		if (_chain == null || _chain.footPlantStepTimer > 0f || _chain.recoveryStepActive)
		{
			return false;
		}
		if (_chain.bones == null || _chain.bones.Count == 0 || !_chain.bones[_chain.bones.Count - 1])
		{
			return false;
		}
		if (!RefreshGroundSupportWorld(_chain))
		{
			return false;
		}
		FindFootSole(_chain);
		Vector3 rhs = ((_chain.groundSupportWorldNormal.sqrMagnitude > 0.5f) ? _chain.groundSupportWorldNormal.normalized : GroundUp);
		float f = Vector3.Dot(_chain.bones[_chain.bones.Count - 1].position - GroundUp * FootSoleLift(_chain, _chain.bones.Count) - _chain.groundSupportWorldPoint, rhs);
		if ((bool)_chain.footToe && (bool)_chain.footHeel)
		{
			f = Mathf.Min(Vector3.Dot(_chain.footToe.position - _chain.groundSupportWorldPoint, rhs), Vector3.Dot(_chain.footHeel.position - _chain.groundSupportWorldPoint, rhs));
		}
		float num = (_previousContact ? Mathf.Max(footPlantHeight, footPlantReleaseHeight) : footPlantHeight);
		return Mathf.Abs(f) <= Mathf.Max(0.01f, num);
	}

	internal bool ChainGroundingTargetSupported(WalkChain _chain)
	{
		if (_chain == null || !_chain.idleGroundCaptured)
		{
			return false;
		}
		if (!RefreshGroundSupportWorld(_chain))
		{
			return false;
		}
		if (!GroundSupportMatchesGrounding(_chain, _plantGrounding: false))
		{
			return false;
		}
		return GroundSupportMatchesFootHeight(_chain, _chain.idleGroundPosition.y);
	}

	internal bool ChainGroundingSettled(WalkChain _chain)
	{
		if (!ChainGroundingSupported(_chain) || !_chain.idleGroundCaptured)
		{
			return false;
		}
		float num = Mathf.Max(0.002f, footGroundLockDistance * 0.25f);
		if (_chain.footGroundLockOffset.magnitude > num)
		{
			return false;
		}
		return IdlePoseFootingError(_chain, _chain.idleGroundPosition) <= Mathf.Max(0.01f, groundSnapIdlePoseTolerance);
	}

	public bool HasMotion(string _motionName)
	{
		return FindMotion(_motionName) != null;
	}

	public void SelectMotion(string _motionName, float _blendTime = -1f)
	{
		SetMotionWeights(_motionName, 1f, null, 0f, null, 0f, null, 0f, _blendTime);
	}

	public void SetMotionWeights(string _motion0, float _weight0, string _motion1 = null, float _weight1 = 0f, string _motion2 = null, float _weight2 = 0f, string _motion3 = null, float _weight3 = 0f, float _blendTime = -1f)
	{
		EnsureMotionLibrary();
		if (!motionWeightsInitialized)
		{
			InitializeMotionWeights();
		}
		foreach (WalkMotion motion in motions)
		{
			if (motion != null)
			{
				motion.targetWeight = 0f;
			}
		}
		float num = 0f;
		num += SetMotionTarget(_motion0, _weight0);
		num += SetMotionTarget(_motion1, _weight1);
		num += SetMotionTarget(_motion2, _weight2);
		num += SetMotionTarget(_motion3, _weight3);
		if (num <= 0.0001f)
		{
			if (motions.Count > 0 && motions[0] != null)
			{
				motions[0].targetWeight = 1f;
			}
		}
		else
		{
			foreach (WalkMotion motion2 in motions)
			{
				if (motion2 != null)
				{
					motion2.targetWeight /= num;
				}
			}
		}
		requestedMotionBlendTime = ((_blendTime > 0f) ? _blendTime : motionBlendTime);
	}

	public void SetLocomotionMotion(float _travelSpeed, float _sidewaysWeight, float _blendTime = -1f)
	{
		EnsureMotionLibrary();
		FindMotionPair(WalkMotionDirection.Forward, _travelSpeed, out var _lower, out var _upper, out var _blend);
		FindMotionPair(WalkMotionDirection.Sideways, _travelSpeed, out var _lower2, out var _upper2, out var _blend2);
		float num = ((_lower2 != null) ? Mathf.Clamp01(_sidewaysWeight) : 0f);
		float num2 = 1f - num;
		SetMotionWeights(_lower?.name, num2 * (1f - _blend), _upper?.name, num2 * _blend, _lower2?.name, num * (1f - _blend2), _upper2?.name, num * _blend2, _blendTime);
	}

	private void FindMotionPair(WalkMotionDirection _direction, float _travelSpeed, out WalkMotion _lower, out WalkMotion _upper, out float _blend)
	{
		_lower = null;
		_upper = null;
		_blend = 0f;
		_travelSpeed = Mathf.Max(0f, _travelSpeed);
		foreach (WalkMotion motion in motions)
		{
			if (motion != null && motion.direction == _direction)
			{
				if (motion.referenceSpeed <= _travelSpeed && (_lower == null || motion.referenceSpeed > _lower.referenceSpeed))
				{
					_lower = motion;
				}
				if (motion.referenceSpeed >= _travelSpeed && (_upper == null || motion.referenceSpeed < _upper.referenceSpeed))
				{
					_upper = motion;
				}
			}
		}
		if (_lower == null)
		{
			_lower = _upper;
		}
		if (_upper == null)
		{
			_upper = _lower;
		}
		if (_lower != null && _upper != null && _lower != _upper)
		{
			_blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_lower.referenceSpeed, _upper.referenceSpeed, _travelSpeed));
		}
	}

	private float SetMotionTarget(string _motionName, float _weight)
	{
		if (string.IsNullOrWhiteSpace(_motionName) || _weight <= 0f)
		{
			return 0f;
		}
		WalkMotion walkMotion = FindMotion(_motionName);
		if (walkMotion == null)
		{
			if (walkWarningsLogged.Add("motion/" + _motionName))
			{
				Debug.LogWarning("walk motion '" + _motionName + "' does not exist on " + base.gameObject.name);
			}
			return 0f;
		}
		walkMotion.targetWeight += _weight;
		return _weight;
	}

	private WalkMotion FindMotion(string _motionName)
	{
		if (motions == null || string.IsNullOrWhiteSpace(_motionName))
		{
			return null;
		}
		foreach (WalkMotion motion in motions)
		{
			if (motion != null && string.Equals(motion.name, _motionName, StringComparison.OrdinalIgnoreCase))
			{
				return motion;
			}
		}
		return null;
	}

	public void GroundIdle()
	{
		idleGroundImpulseTimer = 0.1f;
		if (!bindsCaptured)
		{
			CaptureBinds();
		}
		if (walkWeight <= 0f && idleGroundWeight <= 0f)
		{
			ResetSolveAxes();
		}
		foreach (WalkChain chain in chains)
		{
			CaptureIdleGrounding(chain);
		}
	}

	private void CaptureIdleGrounding(WalkChain _chain)
	{
		if (_chain == null || !_chain.bindCaptured || _chain.poseOverrideTimer > 0f || _chain.idleGroundCaptured || _chain.bones == null || _chain.bones.Count < 2 || _chain.recoveryStepActive || _chain.footPlantStepTimer > 0f)
		{
			return;
		}
		Transform transform = _chain.bones[_chain.bones.Count - 1];
		if ((bool)transform && BuildPosePositions(_chain, _chain.bones.Count))
		{
			Vector3 vector = FootVisiblePosition(_chain, transform);
			SetIdleStancePosition(_chain, StanceFootPosition(_chain, vector));
			AcquireGroundSupportForIdle(_chain, transform);
			_chain.idleGroundPosition = vector;
			_chain.idleGroundRotation = FootVisibleRotation(_chain, transform);
			if (RefreshGroundSupportWorld(_chain) && GroundSupportMatchesFootHeight(_chain, _chain.idleGroundPosition.y))
			{
				_chain.idleGroundPosition.y = GroundSupportFootHeight(_chain);
				_chain.idleGroundSupportTransform = _chain.groundSupportTransform;
				_chain.idleGroundSupportCollider = _chain.groundSupportCollider;
				_chain.idleGroundSupportLocalPosition = _chain.idleGroundSupportTransform.InverseTransformPoint(_chain.idleGroundPosition);
				_chain.idleGroundSupportLocalRotation = Quaternion.Inverse(_chain.idleGroundSupportTransform.rotation) * _chain.idleGroundRotation;
			}
			else
			{
				_chain.idleGroundSupportTransform = null;
				_chain.idleGroundSupportCollider = null;
			}
			_chain.idleGroundCaptureWorldPosition = _chain.idleGroundPosition;
			_chain.idleGroundCaptureWorldRotation = _chain.idleGroundRotation;
			_chain.idleGroundInvalidTimer = 0f;
			_chain.idleGroundCaptured = true;
		}
	}

	public void ReacquireChainGrounding(WalkChain _chain)
	{
		if (_chain != null && _chain.bones != null && _chain.bones.Count != 0)
		{
			if (!bindsCaptured)
			{
				CaptureBinds();
			}
			ChainPoseGroundingRelease(_chain);
			_chain.poseOverrideTimer = 0f;
			_chain.poseOverrideWeightVelocity = 0f;
			_chain.groundSnapOffset = 0f;
			_chain.groundSnapOffsetVelocity = 0f;
			_chain.footPlantOverReachTime = 0f;
			_chain.footPlantSuppressed = false;
			_chain.footLevelWeight = 0f;
			_chain.footGroundLockOffset = Vector3.zero;
			_chain.footGroundLockVelocity = Vector3.zero;
			_chain.footGroundLockTarget = Vector3.zero;
			_chain.footGroundLockTargetValid = false;
			_chain.footGroundLockPlant = false;
			_chain.footGroundLockSupportTransform = null;
			_chain.idleStanceError = 0f;
			idleGroundImpulseTimer = 0.1f;
			CaptureIdleGrounding(_chain);
		}
	}

	public bool ReacquireChainGroundingOnSurface(WalkChain _chain, float _searchRadius = 0f, float _approachSpeed = 0f, float _approachTime = 2f)
	{
		if (_chain == null || _chain.bones == null || _chain.bones.Count < 2)
		{
			return false;
		}
		if (!bindsCaptured)
		{
			CaptureBinds();
		}
		Transform transform = _chain.bones[_chain.bones.Count - 1];
		if (!transform || !_chain.bones[0])
		{
			return false;
		}
		if (!BuildPosePositions(_chain, _chain.bones.Count))
		{
			return false;
		}
		ChainPoseGroundingRelease(_chain);
		Vector3 vector = _chain.posePositions[_chain.bones.Count - 1];
		Vector3 _footTarget = vector;
		Vector3 position = _chain.bones[0].position;
		float minimumProbeBelowLegBase = ChainMaxReach(_chain) + FootSoleLift(_chain, _chain.bones.Count) + 0.001f;
		bool flag = GroundFootTarget(_chain, position, ref _footTarget, minimumProbeBelowLegBase);
		if (!flag && _searchRadius > 0f)
		{
			Vector3 vector2 = vector;
			Vector3 vector3 = Vector3.ProjectOnPlane(position - vector2, Vector3.up);
			if (vector3.sqrMagnitude < 0.0001f && (bool)walkSpace)
			{
				vector3 = Vector3.ProjectOnPlane(walkSpace.position - vector2, Vector3.up);
			}
			if (vector3.sqrMagnitude < 0.0001f)
			{
				vector3 = Vector3.forward;
			}
			vector3.Normalize();
			Vector3 normalized = Vector3.Cross(Vector3.up, vector3).normalized;
			int num = Mathf.Abs(_chain.landingSurfaceSearchIndex) % 12;
			int num2 = num % 6;
			Vector3 vector4 = vector3;
			switch (num2)
			{
			case 1:
				vector4 = (vector3 + normalized).normalized;
				break;
			case 2:
				vector4 = (vector3 - normalized).normalized;
				break;
			case 3:
				vector4 = normalized;
				break;
			case 4:
				vector4 = -normalized;
				break;
			case 5:
				vector4 = -vector3;
				break;
			}
			float num3 = Mathf.Min(Mathf.Max(0f, _searchRadius), ChainMaxReach(_chain) * 0.4f);
			float num4 = ((num >= 6) ? 1f : 0.5f);
			_footTarget = vector2 + vector4 * (num3 * num4);
			ClampGroundTargetToReach(_chain, position, ref _footTarget);
			flag = GroundFootTarget(_chain, position, ref _footTarget, minimumProbeBelowLegBase);
			_chain.landingSurfaceSearchIndex = (num + 1) % 12;
		}
		if (!flag)
		{
			_chain.poseOverrideTimer = Mathf.Max(_chain.poseOverrideTimer, 0.1f);
			return false;
		}
		_chain.landingSurfaceSearchIndex = 0;
		_chain.poseOverrideTimer = 0f;
		_chain.poseOverrideWeightVelocity = 0f;
		_chain.groundSnapOffset = 0f;
		_chain.groundSnapOffsetVelocity = 0f;
		_chain.footPlantOverReachTime = 0f;
		_chain.footPlantSuppressed = false;
		_chain.footLevelWeight = 0f;
		_chain.footGroundLockOffset = Vector3.zero;
		_chain.footGroundLockVelocity = Vector3.zero;
		_chain.footGroundLockTarget = Vector3.zero;
		_chain.footGroundLockTargetValid = false;
		_chain.footGroundLockPlant = false;
		_chain.footGroundLockSupportTransform = null;
		_chain.idleStanceError = 0f;
		SetIdleStancePosition(_chain, _footTarget);
		_chain.idleGroundPosition = _footTarget;
		_chain.idleGroundRotation = _chain.poseRotations[_chain.bones.Count - 1];
		_chain.idleGroundSupportTransform = _chain.groundSupportTransform;
		_chain.idleGroundSupportCollider = _chain.groundSupportCollider;
		if ((bool)_chain.idleGroundSupportTransform)
		{
			_chain.idleGroundSupportLocalPosition = _chain.idleGroundSupportTransform.InverseTransformPoint(_footTarget);
			_chain.idleGroundSupportLocalRotation = Quaternion.Inverse(_chain.idleGroundSupportTransform.rotation) * _chain.idleGroundRotation;
		}
		_chain.idleGroundCaptureWorldPosition = _footTarget;
		_chain.idleGroundCaptureWorldRotation = _chain.idleGroundRotation;
		_chain.idleGroundInvalidTimer = 0f;
		_chain.idleGroundCaptured = true;
		float num5 = Mathf.Max(0f, _approachSpeed);
		if (num5 > 0f)
		{
			_chain.poseOverrideWeight = 1f;
			_chain.poseOverrideWeightVelocity = 0f;
			_chain.footEndpointState = FootEndpointState.Approaching;
			_chain.footGroundLockOffset = FootVisiblePosition(_chain, transform) - _footTarget;
			_chain.footGroundLockTarget = _footTarget;
			_chain.footGroundLockTargetValid = true;
			_chain.footGroundLockPlant = false;
			_chain.footGroundLockSupportTransform = _chain.idleGroundSupportTransform;
			_chain.footGroundLockSupportLocalPosition = (_chain.idleGroundSupportTransform ? _chain.idleGroundSupportLocalPosition : _footTarget);
			_chain.footGroundLockSupportRotation = (_chain.idleGroundSupportTransform ? _chain.idleGroundSupportTransform.rotation : Quaternion.identity);
			_chain.landingGroundApproachSpeed = Mathf.Max(0.1f, num5);
			_chain.landingGroundApproachTimer = Mathf.Max(0.1f, _approachTime);
		}
		else
		{
			_chain.landingGroundApproachTimer = 0f;
			_chain.landingGroundApproachSpeed = 0f;
		}
		idleGroundImpulseTimer = Mathf.Max(idleGroundImpulseTimer, 0.1f);
		return true;
	}

	internal void RefreshChainGroundingStance(WalkChain _chain, bool _restorePoseRotation = false)
	{
		if (_chain == null || !_chain.idleGroundCaptured || _chain.bones == null || _chain.bones.Count < 2 || !BuildPosePositions(_chain, _chain.bones.Count))
		{
			return;
		}
		SetIdleStancePosition(_chain, _chain.posePositions[_chain.posePositions.Length - 1]);
		if (_restorePoseRotation)
		{
			_chain.idleGroundRotation = _chain.poseRotations[_chain.bones.Count - 1];
			_chain.idleGroundCaptureWorldRotation = _chain.idleGroundRotation;
			if ((bool)_chain.idleGroundSupportTransform)
			{
				_chain.idleGroundSupportLocalRotation = Quaternion.Inverse(_chain.idleGroundSupportTransform.rotation) * _chain.idleGroundRotation;
			}
		}
	}

	internal bool ReleaseChainPoseOverride(WalkChain _chain)
	{
		if (_chain == null)
		{
			return true;
		}
		_chain.poseOverrideTimer = 0f;
		if (_chain.poseOverrideWeightVelocity > 0f)
		{
			_chain.poseOverrideWeightVelocity = 0f;
		}
		return _chain.poseOverrideWeight <= 0.0005f;
	}

	public void ReacquireGrounding(bool _preservePoseOverrides = false)
	{
		if (_preservePoseOverrides)
		{
			if (!bindsCaptured)
			{
				CaptureBinds();
			}
			foreach (WalkChain chain in chains)
			{
				if (chain != null)
				{
					if (chain.poseOverrideTimer > 0f)
					{
						chain.poseOverrideWeight = 1f;
						chain.poseOverrideWeightVelocity = 0f;
					}
					else
					{
						ReacquireChainGrounding(chain);
					}
				}
			}
			GroundIdle();
			return;
		}
		ResetFootingStepRequests();
		ResetIdleGrounding();
		if (!bindsCaptured)
		{
			CaptureBinds();
		}
		ResetFootPlants();
		foreach (WalkChain chain2 in chains)
		{
			if (chain2 != null)
			{
				ClearGroundSupport(chain2);
				chain2.poseOverrideTimer = 0f;
			}
		}
		GroundIdle();
	}

	public bool NeedsNewFooting()
	{
		if (footingRecoveryCooldownTimer > 0f)
		{
			return false;
		}
		bool result = footingRecoveryRequestTimer > 0f;
		if (chains == null)
		{
			return result;
		}
		foreach (WalkChain chain in chains)
		{
			if (chain != null && !CompactFootingOwnsChain(chain) && chain.footingStepRequested)
			{
				result = true;
			}
		}
		if (!groundSnap || idleGroundWeight < 0.5f)
		{
			return result;
		}
		float num = Mathf.Max(0f, groundSnapIdleReplantTime);
		foreach (WalkChain chain2 in chains)
		{
			if (chain2 == null || CompactFootingOwnsChain(chain2) || !chain2.idleGroundCaptured || chain2.bones == null || chain2.bones.Count == 0 || !chain2.bones[0])
			{
				continue;
			}
			RefreshIdleGroundPose(chain2);
			bool flag = IdlePoseFootingError(chain2, chain2.idleGroundPosition) > Mathf.Max(0.01f, groundSnapIdlePoseTolerance);
			bool flag2 = false;
			if (IsPhysGrabGround(chain2.idleGroundSupportCollider))
			{
				flag2 = (chain2.idleGroundPosition - chain2.idleGroundCaptureWorldPosition).sqrMagnitude > groundSnapIdleSupportLeash * groundSnapIdleSupportLeash;
				if (!flag2 && Quaternion.Angle(chain2.idleGroundRotation, chain2.idleGroundCaptureWorldRotation) > Mathf.Max(5f, groundSnapIdleTwistLimit))
				{
					flag2 = true;
				}
			}
			bool flag3 = (chain2.idleGroundPosition - chain2.bones[0].position).magnitude > ChainMaxReach(chain2) + 0.02f;
			bool num2 = RefreshGroundSupportWorld(chain2) && !GroundSupportMatchesFootHeight(chain2, chain2.idleGroundPosition.y);
			int num3 = 0;
			if (flag)
			{
				num3 |= 1;
			}
			if (flag2)
			{
				num3 |= 2;
			}
			if (flag3)
			{
				num3 |= 4;
			}
			if (num2)
			{
				num3 |= 8;
			}
			if (num3 == 0)
			{
				chain2.idleGroundInvalidTimer = 0f;
				continue;
			}
			chain2.idleGroundInvalidTimer += Mathf.Max(0f, Time.deltaTime);
			if (!(chain2.idleGroundInvalidTimer < num))
			{
				chain2.footingStepRequested = true;
				result = true;
			}
		}
		return result;
	}

	public void BeginFootingRecovery()
	{
		footingRecoveryRequestTimer = 0f;
		footingRecoveryActive = true;
		if (chains == null)
		{
			return;
		}
		foreach (WalkChain chain in chains)
		{
			if (chain != null && chain.idleGroundCaptured && !(IdlePoseFootingError(chain, chain.idleGroundPosition) <= Mathf.Max(0.01f, groundSnapIdlePoseTolerance)))
			{
				chain.footingStepRequested = true;
			}
		}
	}

	public void EndFootingRecovery()
	{
		if (footingRecoveryActive)
		{
			footingRecoveryCooldownTimer = Mathf.Max(footingRecoveryCooldownTimer, footingRecoveryCooldown);
		}
		footingRecoveryActive = false;
	}

	internal bool ChainNeedsFootingStep(WalkChain _chain)
	{
		if (_chain == null || _chain.bones == null || _chain.bones.Count < 2 || !_chain.bones[0])
		{
			return false;
		}
		if (CompactFootingOwnsChain(_chain) || _chain.footPlantStepTimer > 0f)
		{
			return false;
		}
		if (_chain.footingStepRequested)
		{
			return true;
		}
		if (!_chain.idleGroundCaptured)
		{
			return false;
		}
		return _chain.idleGroundInvalidTimer >= Mathf.Max(0f, groundSnapIdleReplantTime);
	}

	internal float ChainFootingError(WalkChain _chain)
	{
		if (_chain == null || _chain.bones == null || _chain.bones.Count < 2 || !_chain.bones[_chain.bones.Count - 1])
		{
			return 0f;
		}
		Transform transform = _chain.bones[_chain.bones.Count - 1];
		return IdlePoseFootingError(_chain, transform.position);
	}

	private float IdlePoseFootingError(WalkChain _chain, Vector3 _footPosition)
	{
		if (_chain == null || !_chain.bindCaptured || _chain.bones == null || _chain.bones.Count < 2)
		{
			return 0f;
		}
		Vector3 vector = IdleStanceFootPosition(_chain, _footPosition) - _footPosition;
		vector.y = 0f;
		_chain.idleStanceError = vector.magnitude;
		return _chain.idleStanceError;
	}

	private void SetIdleStancePosition(WalkChain _chain, Vector3 _position)
	{
		if (_chain != null && (bool)walkSpace)
		{
			_chain.idleGroundStanceLocalPosition = walkSpace.InverseTransformPoint(_position);
			_chain.idleGroundStanceValid = true;
		}
	}

	private Vector3 IdleStanceFootPosition(WalkChain _chain, Vector3 _fallback)
	{
		if (_chain == null || !_chain.idleGroundStanceValid || !walkSpace)
		{
			return _fallback;
		}
		return walkSpace.TransformPoint(_chain.idleGroundStanceLocalPosition);
	}

	internal void BeginChainFootingStep(WalkChain _chain)
	{
		if (_chain == null || !_chain.bindCaptured || _chain.bones == null || _chain.bones.Count < 2)
		{
			return;
		}
		int count = _chain.bones.Count;
		Transform transform = _chain.bones[count - 1];
		if ((bool)transform && (bool)_chain.bones[0] && BuildPosePositions(_chain, count))
		{
			if (!_chain.idleGroundStanceValid)
			{
				SetIdleStancePosition(_chain, _chain.posePositions[count - 1]);
			}
			Vector3 _footTarget = ClampFootLateralPoint(_chain, IdleStanceFootPosition(_chain, _chain.posePositions[count - 1]));
			bool flag = GroundFootTarget(_chain, _chain.posePositions[0], ref _footTarget);
			Transform transform2 = (flag ? _chain.groundSupportTransform : null);
			Vector3 recoveryStepSupportLocalPosition = (transform2 ? transform2.InverseTransformPoint(_footTarget) : Vector3.zero);
			Vector3 startWorld = FootVisiblePosition(_chain, transform);
			float liftHeight = Mathf.Max(FootLiftHeight(_chain), Mathf.Abs(_footTarget.y - startWorld.y) * 0.35f + 0.06f);
			PrepareChainRecoveryStep(_chain, startWorld, liftHeight);
			_chain.recoveryStepTargetWorld = _footTarget;
			_chain.recoveryStepSupportTransform = transform2;
			_chain.recoveryStepSupportLocalPosition = recoveryStepSupportLocalPosition;
			_chain.recoveryStepTargetValid = flag;
			_chain.idleGroundCaptured = false;
			_chain.idleGroundSupportTransform = null;
			_chain.idleGroundSupportCollider = null;
			_chain.idleGroundInvalidTimer = 0f;
			_chain.footingStepRequested = false;
		}
	}

	internal void CompleteChainFootingStep(WalkChain _chain, bool _keepRecoveryStep = false)
	{
		if (_chain == null)
		{
			return;
		}
		Transform transform = ((_chain.bones != null && _chain.bones.Count >= 2) ? _chain.bones[_chain.bones.Count - 1] : null);
		if (!transform)
		{
			ClearChainRecoveryStep(_chain);
			return;
		}
		Vector3 _footTarget = transform.position;
		bool num = _chain.posePositions != null && _chain.posePositions.Length != 0 && GroundFootTarget(_chain, _chain.posePositions[0], ref _footTarget);
		_chain.idleGroundPosition = transform.position;
		_chain.idleGroundRotation = transform.rotation;
		if (num && RefreshGroundSupportWorld(_chain) && GroundSupportMatchesFootHeight(_chain, _chain.idleGroundPosition.y))
		{
			_chain.idleGroundSupportTransform = _chain.groundSupportTransform;
			_chain.idleGroundSupportCollider = _chain.groundSupportCollider;
			_chain.idleGroundSupportLocalPosition = _chain.idleGroundSupportTransform.InverseTransformPoint(_chain.idleGroundPosition);
			_chain.idleGroundSupportLocalRotation = Quaternion.Inverse(_chain.idleGroundSupportTransform.rotation) * _chain.idleGroundRotation;
		}
		else
		{
			_chain.idleGroundSupportTransform = null;
			_chain.idleGroundSupportCollider = null;
		}
		_chain.idleGroundCaptureWorldPosition = _chain.idleGroundPosition;
		_chain.idleGroundCaptureWorldRotation = _chain.idleGroundRotation;
		_chain.idleGroundInvalidTimer = 0f;
		_chain.idleGroundCaptured = true;
		_chain.footingStepRequested = false;
		idleGroundImpulseTimer = Mathf.Max(idleGroundImpulseTimer, 0.1f);
		if (_chain.stopSplineCollapseActive)
		{
			_chain.stopSplineStandingFootWorld = _chain.idleGroundPosition;
			_chain.stopSplineStandingFootTargetWorld = _chain.idleGroundPosition;
			_chain.stopSplineStandingFootVelocity = Vector3.zero;
			_chain.stopSplineSupportTransform = _chain.idleGroundSupportTransform;
			_chain.stopSplineSupportLocalPosition = (_chain.stopSplineSupportTransform ? _chain.stopSplineSupportTransform.InverseTransformPoint(_chain.idleGroundPosition) : Vector3.zero);
		}
		if (!_keepRecoveryStep)
		{
			ClearChainRecoveryStep(_chain);
		}
	}

	private void AcquireGroundSupportForIdle(WalkChain _chain, Transform _foot)
	{
		if (groundSnap && _chain.bones != null && _chain.bones.Count != 0 && (bool)_chain.bones[0] && (bool)_foot)
		{
			GetGroundRay(_chain.bones[0].position, FootVisiblePosition(_chain, _foot), out var _origin, out var _direction, out var _distance);
			int mask = GroundSnapCombinedMask();
			if (TryFindGroundHit(_origin, _direction, _distance, mask, out var _bestHit))
			{
				SetGroundSupport(_chain, _bestHit);
			}
		}
	}

	private bool GroundFootTarget(WalkChain _chain, Vector3 _legBase, ref Vector3 _footTarget, float _minimumProbeBelowLegBase = 0f)
	{
		ClearGroundSupport(_chain);
		if (!groundSnap)
		{
			return false;
		}
		int mask = GroundSnapCombinedMask();
		float num = FootSoleLift(_chain, _chain.bones.Count);
		for (int i = 0; i < 4; i++)
		{
			GetGroundRay(_legBase, _footTarget, out var _origin, out var _direction, out var _distance);
			if (_minimumProbeBelowLegBase > 0f)
			{
				_distance = Mathf.Max(_distance, (_origin.y - _legBase.y) * groundUpSign + _minimumProbeBelowLegBase);
			}
			if (!TryFindGroundHit(_origin, _direction, _distance, mask, out var _bestHit))
			{
				return false;
			}
			_footTarget.y = _bestHit.point.y + num * groundUpSign;
			Vector3 vector = _footTarget;
			ClampGroundTargetToReach(_chain, _legBase, ref _footTarget);
			float num2 = ChainMaxReach(_chain);
			float num3 = num2 + 0.001f;
			if (num2 <= 0f || (_footTarget - _legBase).sqrMagnitude > num3 * num3)
			{
				return false;
			}
			Vector3 vector2 = _footTarget - vector;
			vector2.y = 0f;
			if (!(vector2.sqrMagnitude > 1E-06f))
			{
				SetGroundSupport(_chain, _bestHit);
				return true;
			}
		}
		return false;
	}

	private float GroundSupportFootHeight(WalkChain _chain)
	{
		return _chain.groundSupportWorldPoint.y + FootSoleLift(_chain, _chain.bones.Count) * groundUpSign;
	}

	private bool GroundSupportMatchesFootHeight(WalkChain _chain, float _footHeight)
	{
		return Mathf.Abs(GroundSupportFootHeight(_chain) - _footHeight) <= Mathf.Max(0.05f, groundSnapIdleVerticalLeash);
	}

	private void ClampGroundTargetToReach(WalkChain _chain, Vector3 _legBase, ref Vector3 _footTarget)
	{
		Vector3 vector = _footTarget - _legBase;
		float num = ChainMaxReach(_chain);
		if (num <= 0f || vector.sqrMagnitude <= num * num)
		{
			return;
		}
		float num2 = num * num - vector.y * vector.y;
		if (!(num2 <= 0f))
		{
			Vector3 vector2 = new Vector3(vector.x, 0f, vector.z);
			float magnitude = vector2.magnitude;
			if (!(magnitude < 0.0001f))
			{
				vector2 *= Mathf.Sqrt(num2) / magnitude;
				_footTarget = _legBase + vector2 + Vector3.up * vector.y;
			}
		}
	}

	private void GetGroundRay(Vector3 _legBase, Vector3 _footPosition, out Vector3 _origin, out Vector3 _direction, out float _distance)
	{
		float num = Mathf.Max(_legBase.y * groundUpSign, _footPosition.y * groundUpSign + 0.05f);
		_origin = new Vector3(_footPosition.x, num * groundUpSign, _footPosition.z);
		_direction = -GroundUp;
		_distance = num - _footPosition.y * groundUpSign + Mathf.Max(Mathf.Max(0f, groundSnapRayPastFoot), groundSnapMaxAdjust);
		_distance = Mathf.Max(_distance, groundSnapRayDown);
	}

	public void ReleaseIdleGrounding(bool _immediate = false)
	{
		idleGroundImpulseTimer = 0f;
		if (_immediate)
		{
			ResetIdleGrounding();
		}
	}

	public void OverrideChainForPoseName(string _chainName, float _time = 0.1f)
	{
		WalkChain walkChain = FindChain(_chainName);
		if (walkChain == null)
		{
			if (walkWarningsLogged.Add(_chainName + "/pose override"))
			{
				Debug.LogWarning("no walk chain called '" + _chainName + "' to override on " + base.gameObject.name);
			}
		}
		else
		{
			OverrideChainForPose(walkChain, _time);
		}
	}

	public void OverrideChainForPose(WalkChain _chain, float _time = 0.1f)
	{
		if (_chain != null)
		{
			_chain.poseOverrideTimer = Mathf.Max(_chain.poseOverrideTimer, Mathf.Max(0f, _time));
			ChainPoseGroundingRelease(_chain);
		}
	}

	public void BlendChainForPose(WalkChain _chain, float _time = 0.1f)
	{
		if (_chain == null)
		{
			return;
		}
		_chain.poseOverrideTimer = Mathf.Max(_chain.poseOverrideTimer, Mathf.Max(0f, _time));
		_chain.poseGroundingBlendTimer = Mathf.Max(_chain.poseGroundingBlendTimer, Mathf.Max(0f, _time));
		if ((bool)poseAnimator && _chain.bones != null)
		{
			foreach (Transform bone in _chain.bones)
			{
				poseAnimator.ReleaseBoneWorldRotationTarget(bone);
			}
		}
		if (!(_chain.poseOverrideWeight < 0.995f))
		{
			ChainPoseGroundingRelease(_chain);
		}
	}

	private void ChainPoseGroundingRelease(WalkChain _chain)
	{
		_chain.poseGroundingBlendTimer = 0f;
		_chain.idleGroundCaptured = false;
		_chain.idleGroundStanceValid = false;
		_chain.idleGroundSupportTransform = null;
		_chain.idleGroundSupportCollider = null;
		_chain.idleGroundInvalidTimer = 0f;
		_chain.footEndpointState = FootEndpointState.Free;
		_chain.landingGroundApproachTimer = 0f;
		_chain.landingGroundApproachSpeed = 0f;
		_chain.networkGroundingTimer = 0f;
		_chain.networkGroundingPlant = false;
		_chain.networkGroundingPositionVelocity = Vector3.zero;
		_chain.networkGroundingSupportTransform = null;
		_chain.networkRotationCorrectionState = NetworkGroundingCorrectionState.None;
		_chain.networkRotationCorrectionTimer = 0f;
		_chain.networkRotationCorrectionWeight = 0f;
		_chain.networkRotationCorrectionStartWeight = 0f;
		FootPlantStepReset(_chain);
		FootGroundRotationReset(_chain);
		_chain.footPlantActive = false;
		_chain.footPlantWeight = 0f;
		_chain.footPlantWeightVelocity = 0f;
		_chain.footPlantCarryWeight = 0f;
		_chain.footPlantLateralReleased = false;
		_chain.footPlantReachReleased = false;
		_chain.footPlantSupportTransform = null;
		_chain.footPlantSupportCollider = null;
		_chain.footingStepRequested = false;
		_chain.legFollowReady = false;
		ClearChainRecoveryStep(_chain);
		ClearChainStopSplineCollapse(_chain);
		ClearGroundSupport(_chain);
	}

	private void ResetFootingStepRequests()
	{
		if (chains == null)
		{
			return;
		}
		foreach (WalkChain chain in chains)
		{
			if (chain != null)
			{
				chain.footingStepRequested = false;
			}
		}
	}

	public void StopWalk(bool _immediate = false)
	{
		walkImpulseTimer = 0f;
		if (_immediate)
		{
			ResetAllGrounding();
		}
	}

	public void ResetAllGrounding()
	{
		gaitGroundingTimer = 0f;
		legContinuityTimer = 0f;
		legContinuityWeight = 0f;
		swingLiftTimer = 0f;
		swingLiftScale = 1f;
		swingLiftScaleTarget = 1f;
		swingLiftScaleVelocity = 0f;
		compactFootingTimer = 0f;
		foreach (WalkChain chain in chains)
		{
			if (chain != null)
			{
				CompactFootingReset(chain);
				chain.compactFootingBlend = 0f;
			}
		}
		walkImpulseTimer = 0f;
		phaseHeldForRecovery = false;
		walkSpeedMultiplier = 0f;
		footingRecoveryRequestTimer = 0f;
		footingRecoveryCooldownTimer = 0f;
		footingRecoveryActive = false;
		walkStrideScale = walkStrideScaleTarget;
		walkStrideScaleVelocity = 0f;
		ResetIdleGrounding();
		ResetSteering();
		ResetChainOverrides(_clearStopSplineCollapse: true);
		walkWeight = 0f;
		walkWeightVelocity = 0f;
		ResetFootPlants();
		networkPhaseTarget = walkPhase;
		networkPhaseTimer = 0f;
		networkPhaseVelocity = 0f;
		foreach (WalkChain chain2 in chains)
		{
			if (chain2 != null)
			{
				ClearChainRecoveryStep(chain2);
				ClearChainStopSplineCollapse(chain2);
				ClearGroundSupport(chain2);
				chain2.groundSnapOffset = 0f;
				chain2.groundSnapOffsetVelocity = 0f;
				chain2.groundNormalSmoothed = GroundUp;
				chain2.footPlantOverReachTime = 0f;
				chain2.footEndpointState = FootEndpointState.Free;
				chain2.footGroundLockOffset = Vector3.zero;
				chain2.footGroundLockVelocity = Vector3.zero;
				chain2.footGroundLockTarget = Vector3.zero;
				chain2.footGroundLockTargetValid = false;
				chain2.footGroundLockPlant = false;
				chain2.footGroundLockSupportTransform = null;
				chain2.networkGroundingTimer = 0f;
				chain2.networkGroundingPlant = false;
				chain2.networkGroundingPositionVelocity = Vector3.zero;
				chain2.networkGroundingSupportTransform = null;
				chain2.networkRotationCorrectionState = NetworkGroundingCorrectionState.None;
				chain2.networkRotationCorrectionTimer = 0f;
				chain2.networkRotationCorrectionWeight = 0f;
				chain2.networkRotationCorrectionStartWeight = 0f;
			}
		}
		ResetSolveAxes();
	}

	public void SteerChain(string _chainName, Vector3 _worldMoveDirection, float _stepLead = 0f, float _maxYaw = -1f, float _lateralReach = -1f)
	{
		WalkChain walkChain = FindChain(_chainName);
		if (walkChain == null)
		{
			if (walkWarningsLogged.Add(_chainName + "/steer"))
			{
				Debug.LogWarning("no walk chain called '" + _chainName + "' to steer on " + base.gameObject.name);
			}
		}
		else
		{
			SteerChain(walkChain, _worldMoveDirection, _stepLead, _maxYaw, _lateralReach);
		}
	}

	public void SteerChain(WalkChain _chain, Vector3 _worldMoveDirection, float _stepLead = 0f, float _maxYaw = -1f, float _lateralReach = -1f)
	{
		if (_chain == null)
		{
			return;
		}
		_chain.steerYawLimit = Mathf.Clamp((_maxYaw >= 0f) ? _maxYaw : maxStepSteerAngle, 0f, 179f);
		Vector3 vector = walkSpace.InverseTransformDirection(_worldMoveDirection);
		vector.y = 0f;
		if (!(vector.sqrMagnitude <= 0.0001f))
		{
			float target = Mathf.Atan2(vector.x, vector.z) * 57.29578f;
			float num = Mathf.DeltaAngle(0f, target);
			if (Mathf.Abs(num) > Mathf.Max(135f, _chain.steerYawLimit) && Mathf.Abs(_chain.steerTargetYaw) >= _chain.steerYawLimit - 1f && Mathf.Sign(num) != Mathf.Sign(_chain.steerTargetYaw))
			{
				num = 0f - num;
			}
			_chain.steerTargetYaw = Mathf.Clamp(num, 0f - _chain.steerYawLimit, _chain.steerYawLimit);
			_chain.steerLeadTarget = _stepLead;
			_chain.steerLateralReachTarget = Mathf.Max(0f, _lateralReach - maxFootLateralOffset);
			_chain.steerTimer = 0.1f;
		}
	}

	internal void CaptureChainSteering(WalkChain _chain, out float _yaw, out float _lead)
	{
		_yaw = 0f;
		_lead = 0f;
		if (_chain != null)
		{
			float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_chain.steerWeight));
			_yaw = Mathf.DeltaAngle(0f, ChainSteerRotation(_chain).eulerAngles.y);
			_lead = Mathf.Lerp(walkStepLead, _chain.steerLead, t);
			_chain.steerCurrentYaw = _yaw;
			_chain.steerTargetYaw = _yaw;
			_chain.steerYawVelocity = 0f;
			_chain.steerYawRotation = Quaternion.Euler(0f, _yaw, 0f);
			_chain.steerLead = _lead;
			_chain.steerLeadTarget = _lead;
			_chain.steerLeadVelocity = 0f;
			_chain.steerWeight = 1f;
			_chain.steerWeightVelocity = 0f;
			_chain.steerTimer = 0.1f;
		}
	}

	internal void HoldChainSteering(WalkChain _chain, float _yaw, float _lead, float _neutralWeight)
	{
		if (_chain != null)
		{
			float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_neutralWeight));
			_chain.steerTargetYaw = Mathf.LerpAngle(_yaw, 0f, t);
			_chain.steerLeadTarget = Mathf.Lerp(_lead, 0f, t);
			_chain.steerTimer = 0.1f;
		}
	}

	private WalkChain FindChain(string _chainName)
	{
		foreach (WalkChain chain in chains)
		{
			if (chain != null && string.Equals(chain.name, _chainName, StringComparison.OrdinalIgnoreCase))
			{
				return chain;
			}
		}
		return null;
	}

	internal void SetChainRecovery(WalkChain _chain, float _motionWeight, bool _releaseFootPlant)
	{
		if (_chain == null)
		{
			return;
		}
		_chain.motionWeight = Mathf.Clamp01(_motionWeight);
		if (_releaseFootPlant)
		{
			if (!_chain.footPlantSuppressed)
			{
				_chain.footPlantActive = false;
			}
			_chain.footPlantSuppressed = true;
		}
		else
		{
			_chain.footPlantSuppressed = false;
		}
	}

	internal void ClearChainRecoveryStep(WalkChain _chain)
	{
		if (_chain != null)
		{
			_chain.recoveryStepActive = false;
			_chain.recoveryStepProgress = 0f;
			_chain.recoveryStepWeight = 0f;
			_chain.recoveryStepTargetValid = false;
			_chain.recoveryStepSupportTransform = null;
		}
	}

	internal void PrepareChainRecoveryStep(WalkChain _chain, Vector3 _startWorld, float _liftHeight)
	{
		ClearChainRecoveryStep(_chain);
		if (_chain != null)
		{
			_chain.recoveryStepLiftHeight = Mathf.Max(0f, _liftHeight);
			_chain.recoveryStepStartWorld = _startWorld;
		}
	}

	internal void SetChainRecoveryStep(WalkChain _chain, float _progress)
	{
		if (_chain != null)
		{
			_chain.recoveryStepActive = true;
			_chain.recoveryStepProgress = Mathf.Clamp01(_progress);
			_chain.recoveryStepWeight = 1f;
		}
	}

	internal void BlendOutChainRecoveryStep(WalkChain _chain, float _maxDelta)
	{
		if (_chain != null && _chain.recoveryStepActive)
		{
			_chain.recoveryStepWeight = Mathf.MoveTowards(_chain.recoveryStepWeight, 0f, _maxDelta);
			if (!(_chain.recoveryStepWeight > 0f))
			{
				_chain.recoveryStepActive = false;
				_chain.recoveryStepProgress = 0f;
			}
		}
	}

	internal void PrepareChainStopSplineCollapse(WalkChain _chain)
	{
		if (_chain == null || !_chain.bindCaptured || _chain.bones == null || _chain.bones.Count < 2)
		{
			return;
		}
		float stopSplineStabilityWeight = (_chain.stopSplineCollapseActive ? _chain.stopSplineStabilityWeight : 0f);
		if (BuildPosePositions(_chain, _chain.bones.Count))
		{
			int num = _chain.bones.Count - 1;
			Vector3 _footTarget = ((_chain.posePositions != null && _chain.posePositions.Length > num) ? _chain.posePositions[num] : _chain.bones[num].position);
			if (_chain.posePositions != null && _chain.posePositions.Length != 0)
			{
				GroundFootTarget(_chain, _chain.posePositions[0], ref _footTarget);
			}
			_chain.stopSplineStandingFootWorld = _footTarget;
			_chain.stopSplineStandingFootTargetWorld = _footTarget;
			_chain.stopSplineStandingFootVelocity = Vector3.zero;
			_chain.stopSplineSupportTransform = (_chain.groundSupportValid ? _chain.groundSupportTransform : null);
			_chain.stopSplineSupportLocalPosition = (_chain.stopSplineSupportTransform ? _chain.stopSplineSupportTransform.InverseTransformPoint(_footTarget) : Vector3.zero);
			_chain.stopSplineHorizontalCollapse = 0f;
			_chain.stopSplineVerticalCollapse = 0f;
			_chain.stopSplineReleaseWeight = 0f;
			_chain.stopSplineStabilityWeight = stopSplineStabilityWeight;
			_chain.stopSplineCollapseActive = true;
		}
	}

	private void RefreshStopSplineStandingTarget(WalkChain _chain, Vector3[] _positions, int _n)
	{
		bool num = _chain.stopSplineVerticalCollapse > 0f;
		bool flag = (_chain.bones[_n - 1].position.y - _chain.stopSplineStandingFootTargetWorld.y) * groundUpSign > Mathf.Max(0.005f, stopRetargetLiftHeight);
		if (!num & flag)
		{
			Vector3 _footTarget = _chain.posePositions[_n - 1];
			if (GroundFootTarget(_chain, _chain.posePositions[0], ref _footTarget))
			{
				_chain.stopSplineStandingFootTargetWorld = _footTarget;
				_chain.stopSplineSupportTransform = (_chain.groundSupportValid ? _chain.groundSupportTransform : null);
				_chain.stopSplineSupportLocalPosition = (_chain.stopSplineSupportTransform ? _chain.stopSplineSupportTransform.InverseTransformPoint(_footTarget) : Vector3.zero);
			}
		}
		if ((bool)_chain.stopSplineSupportTransform)
		{
			Vector3 vector = _chain.stopSplineSupportTransform.TransformPoint(_chain.stopSplineSupportLocalPosition);
			if (GroundingTargetInvalid(_chain, _positions[0], vector))
			{
				_chain.stopSplineSupportTransform = null;
			}
			else
			{
				_chain.stopSplineStandingFootTargetWorld = vector;
			}
		}
		_chain.stopSplineStandingFootWorld = Vector3.SmoothDamp(_chain.stopSplineStandingFootWorld, _chain.stopSplineStandingFootTargetWorld, ref _chain.stopSplineStandingFootVelocity, Mathf.Max(0.01f, stopRetargetSmoothTime), Mathf.Max(0.1f, stopRetargetMaxSpeed), Time.deltaTime);
	}

	internal void SetChainStopSplineCollapse(WalkChain _chain, float _horizontal, float _vertical)
	{
		if (_chain != null)
		{
			_chain.stopSplineCollapseActive = true;
			_chain.stopSplineHorizontalCollapse = Mathf.Clamp01(_horizontal);
			_chain.stopSplineVerticalCollapse = Mathf.Clamp01(_vertical);
			_chain.stopSplineReleaseWeight = 0f;
			_chain.stopSplineStabilityWeight = Mathf.MoveTowards(_chain.stopSplineStabilityWeight, 1f, Time.deltaTime / Mathf.Max(0.01f, stopJointStabilityBlendTime));
		}
	}

	internal bool ChainStopFootingGrounded(WalkChain _chain, float _tolerance)
	{
		if (_chain == null || !_chain.stopSplineCollapseActive)
		{
			return false;
		}
		if (_chain.bones == null || _chain.bones.Count == 0 || !_chain.bones[_chain.bones.Count - 1])
		{
			return false;
		}
		return (_chain.bones[_chain.bones.Count - 1].position - _chain.stopSplineStandingFootTargetWorld).sqrMagnitude <= _tolerance * _tolerance;
	}

	internal float ChainStopStandingDrift(WalkChain _chain)
	{
		if (_chain == null || !_chain.stopSplineCollapseActive || !_chain.bindCaptured || _chain.bones == null || _chain.bones.Count < 2)
		{
			return 0f;
		}
		if (!BuildPosePositions(_chain, _chain.bones.Count))
		{
			return 0f;
		}
		Vector3 vector = _chain.posePositions[_chain.bones.Count - 1] - _chain.stopSplineStandingFootTargetWorld;
		vector.y = 0f;
		return vector.magnitude;
	}

	internal bool ChainStopFootLifted(WalkChain _chain)
	{
		if (_chain == null || !_chain.stopSplineCollapseActive)
		{
			return false;
		}
		if (_chain.bones == null || _chain.bones.Count == 0 || !_chain.bones[_chain.bones.Count - 1])
		{
			return false;
		}
		return (_chain.bones[_chain.bones.Count - 1].position.y - _chain.stopSplineStandingFootTargetWorld.y) * groundUpSign > Mathf.Max(0.005f, stopRetargetLiftHeight);
	}

	internal void BlendOutChainStopSplineCollapse(WalkChain _chain, float _maxDelta)
	{
		if (_chain != null && _chain.stopSplineCollapseActive)
		{
			_chain.stopSplineReleaseWeight = Mathf.MoveTowards(_chain.stopSplineReleaseWeight, 1f, _maxDelta);
			_chain.stopSplineStabilityWeight = Mathf.MoveTowards(_chain.stopSplineStabilityWeight, 0f, _maxDelta);
			if (!(_chain.stopSplineReleaseWeight < 1f) && !(_chain.stopSplineStabilityWeight > 0f))
			{
				ClearChainStopSplineCollapse(_chain);
			}
		}
	}

	internal void ClearChainStopSplineCollapse(WalkChain _chain)
	{
		if (_chain != null)
		{
			_chain.stopSplineCollapseActive = false;
			_chain.stopSplineHorizontalCollapse = 0f;
			_chain.stopSplineVerticalCollapse = 0f;
			_chain.stopSplineReleaseWeight = 0f;
			_chain.stopSplineStabilityWeight = 0f;
			_chain.stopSplineStandingFootTargetWorld = Vector3.zero;
			_chain.stopSplineStandingFootVelocity = Vector3.zero;
			_chain.stopSplineSupportTransform = null;
		}
	}

	private void PoseOverrideTick()
	{
		if (chains == null)
		{
			return;
		}
		foreach (WalkChain chain in chains)
		{
			if (chain == null)
			{
				continue;
			}
			float num = ((chain.poseOverrideTimer > 0f) ? 1f : 0f);
			chain.poseOverrideWeight = Mathf.SmoothDamp(chain.poseOverrideWeight, num, ref chain.poseOverrideWeightVelocity, Mathf.Max(0.01f, chainPoseOverrideBlendTime), float.PositiveInfinity, Time.deltaTime);
			if (chain.poseOverrideTimer > 0f)
			{
				chain.poseOverrideTimer -= Time.deltaTime;
			}
			if (chain.poseGroundingBlendTimer > 0f)
			{
				chain.poseGroundingBlendTimer = Mathf.Max(0f, chain.poseGroundingBlendTimer - Time.deltaTime);
			}
			if (chain.landingGroundApproachTimer > 0f)
			{
				chain.landingGroundApproachTimer = Mathf.Max(0f, chain.landingGroundApproachTimer - Time.deltaTime);
				if (chain.landingGroundApproachTimer <= 0f)
				{
					chain.landingGroundApproachSpeed = 0f;
				}
			}
			if (num <= 0f && chain.poseOverrideWeight < 0.0005f && Mathf.Abs(chain.poseOverrideWeightVelocity) < 0.01f)
			{
				chain.poseOverrideWeight = 0f;
				chain.poseOverrideWeightVelocity = 0f;
			}
			else if (num >= 1f && chain.poseOverrideWeight > 0.9995f && Mathf.Abs(chain.poseOverrideWeightVelocity) < 0.01f)
			{
				chain.poseOverrideWeight = 1f;
				chain.poseOverrideWeightVelocity = 0f;
			}
		}
	}

	private void IdleGroundTick()
	{
		if (footingRecoveryRequestTimer > 0f)
		{
			footingRecoveryRequestTimer -= Time.deltaTime;
		}
		if (footingRecoveryCooldownTimer > 0f)
		{
			footingRecoveryCooldownTimer -= Time.deltaTime;
		}
		float num = ((idleGroundImpulseTimer > 0f) ? 1f : 0f);
		if (idleGroundImpulseTimer > 0f)
		{
			idleGroundImpulseTimer -= Time.deltaTime;
		}
		idleGroundWeight = Mathf.SmoothDamp(idleGroundWeight, num, ref idleGroundWeightVelocity, Mathf.Max(0.01f, idleGroundBlendTime), float.PositiveInfinity, Time.deltaTime);
		if (!(num > 0f) && !(idleGroundWeight >= 0.0005f) && !(Mathf.Abs(idleGroundWeightVelocity) >= 0.01f))
		{
			ResetIdleGrounding();
		}
	}

	private void ResetIdleGrounding()
	{
		idleGroundImpulseTimer = 0f;
		idleGroundWeight = 0f;
		idleGroundWeightVelocity = 0f;
		foreach (WalkChain chain in chains)
		{
			if (chain != null)
			{
				chain.idleGroundCaptured = false;
				chain.idleGroundStanceValid = false;
				chain.idleGroundSupportTransform = null;
				chain.idleGroundSupportCollider = null;
				chain.idleGroundInvalidTimer = 0f;
				chain.idleStanceError = 0f;
				chain.landingGroundApproachTimer = 0f;
				chain.landingGroundApproachSpeed = 0f;
				if (!chain.footPlantActive)
				{
					chain.footEndpointState = FootEndpointState.Free;
				}
			}
		}
	}

	private void WalkImpulseTick()
	{
		float num = walkWeight;
		float num2 = ((walkImpulseTimer > 0f) ? 1f : 0f);
		if (walkImpulseTimer > 0f)
		{
			walkImpulseTimer -= Time.deltaTime;
		}
		float num3 = ((num2 > walkWeight) ? blendInTime : blendOutTime);
		if (num3 <= 0f)
		{
			walkWeight = num2;
			walkWeightVelocity = 0f;
		}
		else
		{
			walkWeight = Mathf.SmoothDamp(walkWeight, num2, ref walkWeightVelocity, num3, float.PositiveInfinity, Time.deltaTime);
		}
		if (num2 <= 0f && walkWeight < 0.0005f && Mathf.Abs(walkWeightVelocity) < 0.01f)
		{
			walkWeight = 0f;
			walkWeightVelocity = 0f;
		}
		else if (num2 >= 1f && walkWeight > 0.9995f && Mathf.Abs(walkWeightVelocity) < 0.01f)
		{
			walkWeight = 1f;
			walkWeightVelocity = 0f;
		}
		if (num > 0f && walkWeight <= 0f)
		{
			phaseHeldForRecovery = false;
			ResetChainOverrides(_clearStopSplineCollapse: false);
			ResetFootPlants(idleGroundWeight > 0f);
		}
		if (num <= 0f && walkWeight > 0f && idleGroundWeight <= 0f)
		{
			ResetSolveAxes();
		}
	}

	private void StrideScaleTick()
	{
		float smoothTime = Mathf.Max(0.01f, strideScaleSmoothTime);
		walkStrideScale = Mathf.SmoothDamp(walkStrideScale, walkStrideScaleTarget, ref walkStrideScaleVelocity, smoothTime, float.PositiveInfinity, Time.deltaTime);
		walkStepLead = Mathf.SmoothDamp(walkStepLead, walkStepLeadTarget, ref walkStepLeadVelocity, smoothTime, float.PositiveInfinity, Time.deltaTime);
	}

	private void MotionBlendTick()
	{
		if (!motionWeightsInitialized)
		{
			InitializeMotionWeights();
		}
		if (motions == null || motions.Count == 0)
		{
			MotionAggregatesRefresh();
			return;
		}
		bool flag = false;
		float smoothTime = Mathf.Max(0.01f, (requestedMotionBlendTime > 0f) ? requestedMotionBlendTime : motionBlendTime);
		foreach (WalkMotion motion in motions)
		{
			if (motion != null)
			{
				float currentWeight = motion.currentWeight;
				motion.currentWeight = Mathf.SmoothDamp(motion.currentWeight, motion.targetWeight, ref motion.weightVelocity, smoothTime, float.PositiveInfinity, Time.deltaTime);
				if (Mathf.Abs(motion.currentWeight - motion.targetWeight) < 0.0005f && Mathf.Abs(motion.weightVelocity) < 0.01f)
				{
					motion.currentWeight = motion.targetWeight;
					motion.weightVelocity = 0f;
				}
				if (motion.currentWeight != currentWeight)
				{
					motionSampleRevision++;
				}
				if (Mathf.Abs(motion.currentWeight - currentWeight) > 1E-05f)
				{
					flag = true;
				}
			}
		}
		if (flag)
		{
			InvalidateMotionCaches();
		}
		MotionAggregatesRefresh();
	}

	private void InitializeMotionWeights()
	{
		if (motions == null)
		{
			motions = new List<WalkMotion>();
		}
		for (int i = 0; i < motions.Count; i++)
		{
			WalkMotion walkMotion = motions[i];
			if (walkMotion != null)
			{
				walkMotion.currentWeight = ((i == 0) ? 1f : 0f);
				walkMotion.targetWeight = walkMotion.currentWeight;
				walkMotion.weightVelocity = 0f;
			}
		}
		requestedMotionBlendTime = motionBlendTime;
		motionWeightsInitialized = true;
		motionAggregatesCached = false;
		motionSampleRevision++;
	}

	private float MotionWeightSum()
	{
		if (!motionAggregatesCached)
		{
			MotionAggregatesRefresh();
		}
		return motionWeightSumCached;
	}

	private float BlendedMotionPlaybackSpeed()
	{
		if (!motionAggregatesCached)
		{
			MotionAggregatesRefresh();
		}
		return blendedMotionPlaybackSpeedCached;
	}

	private void MotionAggregatesRefresh()
	{
		sidewaysMotionWeightCached = 0f;
		float num = 0f;
		if (motions != null)
		{
			foreach (WalkMotion motion in motions)
			{
				if (motion != null)
				{
					num += Mathf.Max(0f, motion.currentWeight);
				}
			}
		}
		motionWeightSumCached = num;
		if (num <= 0.0001f)
		{
			blendedMotionPlaybackSpeedCached = 1f;
			motionAggregatesCached = true;
			return;
		}
		float num2 = 0f;
		foreach (WalkMotion motion2 in motions)
		{
			if (motion2 != null && !(motion2.currentWeight <= 0f))
			{
				num2 += Mathf.Max(0.05f, motion2.playbackSpeed) * (motion2.currentWeight / num);
				if (motion2.direction == WalkMotionDirection.Sideways)
				{
					sidewaysMotionWeightCached += motion2.currentWeight / num;
				}
			}
		}
		blendedMotionPlaybackSpeedCached = Mathf.Max(0.05f, num2);
		motionAggregatesCached = true;
	}

	private void InvalidateMotionCaches()
	{
		motionAggregatesCached = false;
		motionSampleRevision++;
		foreach (WalkChain chain in chains)
		{
			if (chain != null)
			{
				chain.footLoopGroundYCached = false;
				chain.strideZTrimCached = false;
			}
		}
	}

	private void ResetSteering()
	{
		walkStepLead = 0f;
		walkStepLeadTarget = 0f;
		walkStepLeadVelocity = 0f;
		walkMoveYawActive = false;
		foreach (WalkChain chain in chains)
		{
			if (chain != null)
			{
				chain.steerTargetYaw = 0f;
				chain.steerCurrentYaw = 0f;
				chain.steerYawVelocity = 0f;
				chain.steerYawRotation = Quaternion.identity;
				chain.steerYawLimit = 0f;
				chain.steerLateralReach = 0f;
				chain.steerLateralReachTarget = 0f;
				chain.steerLateralReachVelocity = 0f;
				chain.steerLead = 0f;
				chain.steerLeadTarget = 0f;
				chain.steerLeadVelocity = 0f;
				chain.steerWeight = 0f;
				chain.steerWeightVelocity = 0f;
				chain.steerTimer = 0f;
			}
		}
	}

	private void ResetChainOverrides(bool _clearStopSplineCollapse)
	{
		foreach (WalkChain chain in chains)
		{
			if (chain != null)
			{
				chain.motionWeight = 1f;
				chain.footPlantSuppressed = false;
				chain.footPlantLateralReleased = false;
				chain.footPlantReachReleased = false;
				chain.footingStepRequested = false;
				ClearChainRecoveryStep(chain);
				if (_clearStopSplineCollapse)
				{
					ClearChainStopSplineCollapse(chain);
				}
				if (_clearStopSplineCollapse)
				{
					chain.legFollowReady = false;
				}
			}
		}
	}

	private void WalkPhaseTick()
	{
		float num = 0f;
		walkPhaseDelta = 0f;
		if (walkWeight > 0f && !phaseHeldForRecovery)
		{
			float num2 = ((Mathf.Abs(walkSpeedMultiplier) >= 0.01f) ? walkSpeedMultiplier : 0.01f);
			num = Time.deltaTime * defaultCyclesPerSecond * num2 * BlendedMotionPlaybackSpeed();
			walkPhase = Mathf.Repeat(walkPhase + num, 1f);
		}
		float num3 = walkPhase;
		NetworkPhaseCorrectionTick();
		float num4 = Mathf.DeltaAngle(num3 * 360f, walkPhase * 360f) / 360f;
		walkPhaseDelta = num + num4;
	}

	private void ApplyWalk()
	{
		if (walkWeight <= 0f && idleGroundWeight <= 0f)
		{
			foreach (WalkChain chain in chains)
			{
				if (chain != null && (!(chain.footPlantStepTimer <= 0f) || !(chain.footPlantStepBlend <= 0f)))
				{
					ResetFootPlants();
					break;
				}
			}
			GroundSupportRefreshTick();
			return;
		}
		if (!bindsCaptured)
		{
			CaptureBinds();
		}
		foreach (WalkChain chain2 in chains)
		{
			ApplyChain(chain2);
		}
	}

	private void SteeringTick(WalkChain _chain)
	{
		if (_chain != null)
		{
			_chain.steerCurrentYaw = Mathf.SmoothDamp(_chain.steerCurrentYaw, _chain.steerTargetYaw, ref _chain.steerYawVelocity, Mathf.Max(0.01f, steerSmoothTime), Mathf.Max(1f, steerMaxAngularSpeed), Time.deltaTime);
			_chain.steerYawRotation = Quaternion.Euler(0f, _chain.steerCurrentYaw, 0f);
			_chain.steerLead = Mathf.SmoothDamp(_chain.steerLead, _chain.steerLeadTarget, ref _chain.steerLeadVelocity, Mathf.Max(0.01f, steerLeadSmoothTime), float.PositiveInfinity, Time.deltaTime);
			float target = ((_chain.steerTimer > 0f) ? _chain.steerLateralReachTarget : 0f);
			_chain.steerLateralReach = Mathf.SmoothDamp(_chain.steerLateralReach, target, ref _chain.steerLateralReachVelocity, Mathf.Max(0.01f, steerSmoothTime), float.PositiveInfinity, Time.deltaTime);
			float num = ((_chain.steerTimer > 0f) ? 1f : 0f);
			_chain.steerWeight = Mathf.SmoothDamp(_chain.steerWeight, num, ref _chain.steerWeightVelocity, Mathf.Max(0.01f, steerOwnershipBlendTime), float.PositiveInfinity, Time.deltaTime);
			if (num <= 0f && _chain.steerWeight < 0.0005f && Mathf.Abs(_chain.steerWeightVelocity) < 0.01f)
			{
				_chain.steerWeight = 0f;
				_chain.steerWeightVelocity = 0f;
			}
		}
	}

	public void OverrideCeilingGrounding(float _time = 0.1f)
	{
		ceilingGroundingTimer = Mathf.Max(ceilingGroundingTimer, _time);
		GroundUpSet(-1f);
	}

	public void CeilingGroundingReset()
	{
		ceilingGroundingTimer = 0f;
		GroundUpSet(1f);
	}

	private void CeilingGroundingTick()
	{
		if (ceilingGroundingTimer > 0f)
		{
			ceilingGroundingTimer = Mathf.Max(0f, ceilingGroundingTimer - Time.deltaTime);
		}
		if (ceilingGroundingTimer <= 0f)
		{
			GroundUpSet(1f);
		}
	}

	private void GroundUpSet(float _sign)
	{
		if (groundUpSign != _sign)
		{
			groundUpSign = _sign;
			ResetAllGrounding();
		}
	}

	public void OverridePoseLocomotion(float _time = 0.1f)
	{
		poseLocomotionTimer = Mathf.Max(poseLocomotionTimer, Mathf.Max(0f, _time));
	}

	private void PoseLocomotionTick()
	{
		if (poseLocomotionTimer > 0f)
		{
			poseLocomotionTimer = Mathf.Max(0f, poseLocomotionTimer - Time.deltaTime);
			poseLocomotionWeight = 1f;
		}
		else if (poseLocomotionWeight > 0f)
		{
			poseLocomotionWeight = Mathf.MoveTowards(poseLocomotionWeight, 0f, Time.deltaTime / Mathf.Max(0.01f, chainPoseOverrideBlendTime));
		}
	}

	private void BuildPoseReferencePositions(WalkChain _chain, int _n)
	{
		if (_chain.poseReferencePositions == null || _chain.poseReferencePositions.Length != _n)
		{
			_chain.poseReferencePositions = new Vector3[_n];
			_chain.poseReferenceRotations = new Quaternion[_n];
			_chain.poseBendAngles = new float[_n];
		}
		for (int num = 0; num < _n; num++)
		{
			Transform transform = _chain.bones[num];
			Transform parent = transform.parent;
			int num2;
			if (num > 0)
			{
				num2 = ((parent == _chain.bones[num - 1]) ? 1 : 0);
				if (num2 != 0)
				{
					Vector3 vector = Vector3.Scale(_chain.bindLocalPosition[num], parent.lossyScale);
					_chain.poseReferencePositions[num] = _chain.poseReferencePositions[num - 1] + _chain.poseReferenceRotations[num - 1] * vector;
					goto IL_00ed;
				}
			}
			else
			{
				num2 = 0;
			}
			_chain.poseReferencePositions[num] = (parent ? parent.TransformPoint(_chain.bindLocalPosition[num]) : transform.position);
			goto IL_00ed;
			IL_00ed:
			Quaternion quaternion = Quaternion.identity;
			if (num2 != 0)
			{
				quaternion = _chain.poseReferenceRotations[num - 1];
			}
			else if ((bool)parent)
			{
				quaternion = parent.rotation;
			}
			_chain.poseReferenceRotations[num] = quaternion * _chain.poseReferenceLocalRotations[num];
		}
	}

	private bool BuildPosePositions(WalkChain _chain, int _n)
	{
		if (_chain == null || !_chain.bindCaptured || _chain.bones == null || _chain.bones.Count != _n || _n < 2 || _chain.bindLocalPosition == null || _chain.bindLocalPosition.Length != _n)
		{
			return false;
		}
		if (_chain.posePositions == null || _chain.posePositions.Length != _n)
		{
			_chain.posePositions = new Vector3[_n];
		}
		if (_chain.poseRotations == null || _chain.poseRotations.Length != _n)
		{
			_chain.poseRotations = new Quaternion[_n];
		}
		for (int num = 0; num < _n; num++)
		{
			Transform transform = _chain.bones[num];
			if (!transform)
			{
				return false;
			}
			Transform parent = transform.parent;
			int num2;
			if (num > 0)
			{
				num2 = ((parent == _chain.bones[num - 1]) ? 1 : 0);
				if (num2 != 0)
				{
					Vector3 vector = Vector3.Scale(_chain.bindLocalPosition[num], parent.lossyScale);
					_chain.posePositions[num] = _chain.posePositions[num - 1] + _chain.poseRotations[num - 1] * vector;
					goto IL_0138;
				}
			}
			else
			{
				num2 = 0;
			}
			_chain.posePositions[num] = (parent ? parent.TransformPoint(_chain.bindLocalPosition[num]) : transform.position);
			goto IL_0138;
			IL_0138:
			Quaternion quaternion = Quaternion.identity;
			if (num2 != 0)
			{
				quaternion = _chain.poseRotations[num - 1];
			}
			else if ((bool)parent)
			{
				quaternion = parent.rotation;
			}
			if ((bool)poseAnimator && poseAnimator.TryGetBoneSpring(transform, out var _result))
			{
				_chain.poseRotations[num] = quaternion * _result.targetLocal;
			}
			else
			{
				_chain.poseRotations[num] = transform.rotation;
			}
		}
		if (poseLocomotionWeight > 0f)
		{
			SetIdleStancePosition(_chain, _chain.posePositions[_n - 1]);
		}
		return true;
	}

	private void ApplyChain(WalkChain _chain)
	{
		if (_chain == null || !_chain.bindCaptured || _chain.bones == null)
		{
			return;
		}
		_chain.footClearance = 0f;
		if (_chain.poseOverrideWeight >= 0.999f)
		{
			return;
		}
		_chain.actualFootClearance = 0f;
		_chain.splineAuthority = 0f;
		int count = _chain.bones.Count;
		NetworkRotationCorrectionTick(_chain);
		WalkChain walkChain = ((_chain.mirrorSource != null) ? _chain.mirrorSource : _chain);
		if (walkChain.joints == null || walkChain.joints.Count < count)
		{
			return;
		}
		float num = walkWeight * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_chain.motionWeight));
		if (!BuildPosePositions(_chain, count))
		{
			return;
		}
		if (poseLocomotionWeight > 0f)
		{
			BuildPoseReferencePositions(_chain, count);
		}
		Vector3 mirrorScale = MirrorScale(_chain);
		Vector3[] solvePositions = _chain.solvePositions;
		float num2 = 0f;
		bool flag = false;
		for (int i = 0; i < count; i++)
		{
			if (!_chain.bones[i])
			{
				return;
			}
			Vector3 vector = _chain.posePositions[i];
			if (i == 0 && !_chain.rootOnSpline)
			{
				solvePositions[0] = vector;
				continue;
			}
			if (!HasJointSpline(walkChain, i))
			{
				solvePositions[i] = vector;
				continue;
			}
			Vector3 local = SampleJointLocal(_chain, walkChain, i, SampleTime(_chain), mirrorScale);
			Vector3 vector2 = LoopPointToWorld(_chain, local);
			if (poseLocomotionWeight > 0f)
			{
				vector2 += (vector - _chain.poseReferencePositions[i]) * poseLocomotionWeight;
			}
			solvePositions[i] = Vector3.Lerp(vector, vector2, num);
			if (i == count - 1)
			{
				num2 = local.y;
				flag = true;
			}
		}
		if (flag)
		{
			ApplySwingLift(_chain, walkChain, solvePositions, count, num2, mirrorScale, num);
		}
		BodyFollowTick(_chain, solvePositions, count, num);
		GroundSnapTick(_chain, walkChain, solvePositions, count, num2, flag, mirrorScale, num);
		if (!CompactFootingOwnsChain(_chain))
		{
			GroundNormalTick(_chain);
		}
		ApplyStopSplineCollapse(_chain, solvePositions, count);
		ConstrainChainStretch(_chain, solvePositions, count, _softenAuthoredStride: true);
		ConstrainChainLateral(_chain, solvePositions, count);
		CaptureSplineTargets(_chain, solvePositions, count);
		float clearance = (((compactFootingTimer > 0f) & flag) ? ((num2 - FootLoopGroundY(_chain, walkChain, count - 1, mirrorScale)) * Mathf.Abs(walkSpace.lossyScale.y)) : 0f);
		bool num3 = CompactFootingTick(_chain, solvePositions, count, clearance);
		bool networkGroundingApplied = false;
		if (!num3)
		{
			ApplyRecoveryStep(_chain, solvePositions, count);
			networkGroundingApplied = FootPlantTick(_chain, walkChain, solvePositions, count, num2, flag, mirrorScale, num);
		}
		if (num3)
		{
			GroundNormalTick(_chain);
		}
		float num4 = PipelineAuthority() * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_chain.poseOverrideWeight)));
		Vector3 footPosition = FootGroundingTarget(_chain, solvePositions[count - 1]);
		Quaternion _rotationTarget = FootRotationTarget(_chain, walkChain, footPosition, count, mirrorScale, num, num4);
		FootSoleGroundTargetTick(_chain, ref _rotationTarget, networkGroundingApplied);
		if (_chain.compactFootingState == CompactFootingState.Supported)
		{
			_chain.compactFootingSupportLocalPosition = _chain.footPlantSupportLocalPosition;
		}
		if (!num3)
		{
			ApplyIdleGrounding(_chain, solvePositions, count);
		}
		FootEndpointStateTick(_chain, solvePositions, count);
		if (_chain.footEndpointState == FootEndpointState.Free)
		{
			FootSoleFloorClamp(_chain, solvePositions, count, _rotationTarget);
		}
		ConstrainChainStretch(_chain, solvePositions, count, _softenAuthoredStride: false);
		if (preserveBoneLengths)
		{
			Vector3 vector3 = solvePositions[0];
			Vector3 vector4 = solvePositions[count - 1];
			if (!ApplyLegContinuity(_chain, solvePositions, count, vector3, vector4))
			{
				SolveRigidChain(_chain, solvePositions, count, vector3, vector4);
				float num5 = (_chain.recoveryStepActive ? (PipelineAuthority() * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_chain.recoveryStepWeight))) : 0f);
				_chain.footPlantStepBlend = Mathf.MoveTowards(_chain.footPlantStepBlend, (_chain.footPlantStepTimer > 0f) ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, footPlantBlendSmoothTime));
				num5 = Mathf.Max(num5, PipelineAuthority() * Mathf.SmoothStep(0f, 1f, _chain.footPlantStepBlend));
				num5 = Mathf.Max(num5, PipelineAuthority() * Mathf.SmoothStep(0f, 1f, _chain.compactFootingBlend));
				_chain.splineAuthority = 1f - num5;
				ApplySplineAdherence(_chain, solvePositions, count, _chain.splineAuthority, vector3, vector4);
				SolveRigidChain(_chain, solvePositions, count, vector3, vector4);
				ConstrainChainBend(_chain, solvePositions, count, vector3, vector4);
				ApplyLegJointSpring(_chain, solvePositions, count, vector3, vector4);
			}
		}
		else
		{
			_chain.legFollowReady = false;
		}
		FootSoleClearanceTick(_chain, solvePositions, count, _rotationTarget, num4);
		float num6 = _chain.splineFootTargetWorld.y - _chain.footClearance;
		_chain.actualFootClearance = solvePositions[count - 1].y - num6;
		for (int j = 0; j < count - 1; j++)
		{
			Transform transform = _chain.bones[j];
			Vector3 vector5 = solvePositions[j + 1] - solvePositions[j];
			if (!(vector5.sqrMagnitude < 1E-06f))
			{
				Vector3 previousRight = _chain.lastSolveRightWorld[j];
				Vector3 rightRef = ChainPoseRightReference(_chain, j, vector5);
				Quaternion worldRotation = LookRotationStable(vector5, rightRef, ref _chain.lastSolveRightWorld[j]) * Quaternion.Inverse(_chain.bindAxisFix[j]);
				worldRotation = ApplyNetworkRotationCorrection(_chain, j, worldRotation);
				worldRotation = ApplySoftRollLimit(_chain, walkChain, j, vector5, worldRotation);
				worldRotation = LimitSolvedBoneTwist(_chain, j, vector5, worldRotation, previousRight);
				if (num4 < 0.999f)
				{
					worldRotation = Quaternion.Slerp(transform.rotation, worldRotation, num4);
					transform.position = Vector3.Lerp(transform.position, solvePositions[j], num4);
				}
				else
				{
					transform.position = solvePositions[j];
				}
				_chain.lastSolveRightWorld[j] = worldRotation * (_chain.bindAxisFix[j] * Vector3.right);
				SetSpringRotationTarget(transform, worldRotation, _instant: true);
				ScaleMesh(_chain, j, vector5.magnitude / Mathf.Max(0.0001f, _chain.lenBind[j]), num);
			}
		}
		ApplyFoot(_chain, solvePositions, count, num, num4, _rotationTarget);
	}

	private void ApplyIdleGrounding(WalkChain _chain, Vector3[] _positions, int _n)
	{
		if (_chain.idleGroundCaptured && !(idleGroundWeight <= 0f) && !(_chain.footPlantStepTimer > 0f))
		{
			RefreshIdleGroundPose(_chain);
			float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(idleGroundWeight));
			if (GroundingTargetInvalid(_chain, _positions[0], _chain.idleGroundPosition))
			{
				Transform transform = _chain.bones[_n - 1];
				Vector3 footPosition = (transform ? transform.position : _positions[_n - 1]);
				Quaternion footRotation = (transform ? transform.rotation : _chain.idleGroundRotation);
				RejectIdleGroundingTarget(_chain, footPosition, footRotation);
				_positions[_n - 1] = Vector3.Lerp(_positions[_n - 1], footPosition, t);
			}
			else
			{
				_positions[_n - 1] = Vector3.Lerp(_positions[_n - 1], _chain.idleGroundPosition, t);
			}
		}
	}

	private bool GroundingTargetInvalid(WalkChain _chain, Vector3 _origin, Vector3 _target)
	{
		if (GroundingTargetBeyondReach(_chain, _origin, _target))
		{
			return true;
		}
		Vector3 vector = IdleStanceFootPosition(_chain, StanceFootPosition(_chain, _origin));
		Vector3 vector2 = _target - vector;
		vector2.y = 0f;
		float num = Mathf.Max(0.05f, groundSnapIdleOriginLeash);
		return vector2.sqrMagnitude > num * num;
	}

	private bool GroundingTargetBeyondReach(WalkChain _chain, Vector3 _origin, Vector3 _target)
	{
		Vector3 vector = _target - _origin;
		float num = ChainTotalLength(_chain) * 1.15f;
		if (num > 0f)
		{
			return vector.sqrMagnitude > num * num;
		}
		return false;
	}

	private Vector3 StanceFootPosition(WalkChain _chain, Vector3 _fallback)
	{
		if (_chain.posePositions == null || _chain.bones == null || _chain.posePositions.Length != _chain.bones.Count || _chain.posePositions.Length == 0)
		{
			return _fallback;
		}
		return _chain.posePositions[_chain.posePositions.Length - 1];
	}

	private void RejectIdleGroundingTarget(WalkChain _chain, Vector3 _footPosition, Quaternion _footRotation)
	{
		_chain.idleGroundPosition = _footPosition;
		_chain.idleGroundRotation = _footRotation;
		_chain.idleGroundSupportTransform = null;
		_chain.idleGroundSupportCollider = null;
		_chain.idleGroundInvalidTimer = 0f;
		_chain.stopSplineSupportTransform = null;
		ClearGroundSupport(_chain);
		if (!(idleGroundWeight < 0.5f))
		{
			RequestNewFooting(_chain);
		}
	}

	private void RejectFootPlantTarget(WalkChain _chain, Vector3 _footPosition)
	{
		_chain.footPlantPosition = _footPosition;
		_chain.footPlantActive = false;
		_chain.footPlantLateralReleased = false;
		_chain.footPlantReachReleased = true;
		_chain.footPlantSupportTransform = null;
		_chain.footPlantSupportCollider = null;
		_chain.stopSplineSupportTransform = null;
		ClearGroundSupport(_chain);
		RequestNewFooting(_chain);
	}

	private void RequestNewFooting(WalkChain _chain)
	{
		footingRecoveryRequestTimer = Mathf.Max(footingRecoveryRequestTimer, 0.1f);
		_chain.footingStepRequested = true;
	}

	private void ResetChainSolveState(WalkChain _chain)
	{
		if (_chain == null)
		{
			return;
		}
		_chain.continuityFrame = -1;
		_chain.gaitGroundFrame = -1;
		_chain.appliedFootFrame = -1;
		FootGroundRotationReset(_chain);
		_chain.legFollowReady = false;
		_chain.softBendDynamicsFrame = -1;
		_chain.footEndpointState = FootEndpointState.Free;
		_chain.footGroundLockTargetValid = false;
		_chain.footGroundLockSupportTransform = null;
		if (_chain.softBendPreviousValid != null)
		{
			Array.Clear(_chain.softBendPreviousValid, 0, _chain.softBendPreviousValid.Length);
		}
		if (_chain.legFollowSprings != null)
		{
			SpringVector3[] legFollowSprings = _chain.legFollowSprings;
			foreach (SpringVector3 springVector in legFollowSprings)
			{
				if (springVector != null)
				{
					springVector.springVelocity = Vector3.zero;
				}
			}
		}
		if (_chain.lastSolveRightWorld != null && _chain.bindRightWalkSpace != null)
		{
			for (int j = 0; j < _chain.lastSolveRightWorld.Length && j < _chain.bindRightWalkSpace.Length; j++)
			{
				_chain.lastSolveRightWorld[j] = LoopDirectionToWorld(_chain, _chain.bindRightWalkSpace[j]);
			}
		}
	}

	private void RefreshIdleGroundPose(WalkChain _chain)
	{
		if ((bool)_chain.idleGroundSupportTransform)
		{
			_chain.idleGroundPosition = _chain.idleGroundSupportTransform.TransformPoint(_chain.idleGroundSupportLocalPosition);
			_chain.idleGroundRotation = _chain.idleGroundSupportTransform.rotation * _chain.idleGroundSupportLocalRotation;
		}
	}

	private void ApplyRecoveryStep(WalkChain _chain, Vector3[] _positions, int _n)
	{
		if (_chain.recoveryStepActive && !(_chain.recoveryStepWeight <= 0f) && _chain.posePositions != null)
		{
			RefreshRecoveryStepTarget(_chain);
			Vector3 vector = (_chain.recoveryStepTargetValid ? _chain.recoveryStepTargetWorld : _chain.posePositions[_n - 1]);
			float num = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_chain.recoveryStepProgress));
			Vector3 vector2 = Vector3.Lerp(_chain.recoveryStepStartWorld, vector, num);
			vector2.y += Mathf.Sin(num * MathF.PI) * _chain.recoveryStepLiftHeight * groundUpSign;
			float t = PipelineAuthority() * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_chain.recoveryStepWeight));
			_positions[_n - 1] = Vector3.Lerp(_positions[_n - 1], vector2, t);
		}
	}

	private float PipelineAuthority()
	{
		return Mathf.Max(walkWeight, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(idleGroundWeight))) * CullingWakeAuthority();
	}

	private void RefreshRecoveryStepTarget(WalkChain _chain)
	{
		if (_chain.recoveryStepTargetValid && (bool)_chain.recoveryStepSupportTransform)
		{
			_chain.recoveryStepTargetWorld = _chain.recoveryStepSupportTransform.TransformPoint(_chain.recoveryStepSupportLocalPosition);
		}
	}

	private void ApplyStopSplineCollapse(WalkChain _chain, Vector3[] _positions, int _n)
	{
		if (_chain.stopSplineCollapseActive && _chain.posePositions != null && _chain.posePositions.Length >= _n)
		{
			RefreshStopSplineStandingTarget(_chain, _positions, _n);
			float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_chain.stopSplineHorizontalCollapse));
			float num = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_chain.stopSplineVerticalCollapse));
			float t2 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_chain.stopSplineReleaseWeight));
			Vector3 vector = _chain.posePositions[_n - 1];
			Vector3 vector2 = _positions[_n - 1] - vector;
			vector2.y = 0f;
			Vector3 vector3 = _chain.stopSplineStandingFootWorld - vector;
			vector3.y = 0f;
			if (num > 0f)
			{
				BuildStopSplineStandingPositions(_chain, _positions, _n);
			}
			for (int i = 1; i < _n; i++)
			{
				float num2 = (float)i / (float)(_n - 1);
				Vector3 vector4 = _positions[i];
				Vector3 vector5 = vector4 - vector2 * num2 + vector3 * num2;
				Vector3 vector6 = Vector3.Lerp(vector4, vector5, t);
				Vector3 vector7 = ((num > 0f) ? Vector3.Lerp(vector6, _chain.stopSplineStandingPositions[i], num) : vector6);
				_positions[i] = Vector3.Lerp(vector7, vector4, t2);
			}
		}
	}

	private void BuildStopSplineStandingPositions(WalkChain _chain, Vector3[] _positions, int _n)
	{
		if (_chain.stopSplineStandingPositions == null || _chain.stopSplineStandingPositions.Length != _n)
		{
			_chain.stopSplineStandingPositions = new Vector3[_n];
		}
		Vector3 vector = _positions[0] - _chain.posePositions[0];
		for (int i = 0; i < _n; i++)
		{
			_chain.stopSplineStandingPositions[i] = _chain.posePositions[i] + vector;
		}
		SolveRigidChain(_chain, _chain.stopSplineStandingPositions, _n, _positions[0], _chain.stopSplineStandingFootWorld);
	}

	private float ChainLateralReach(WalkChain _chain)
	{
		if (maxFootLateralOffset <= 0f)
		{
			return maxFootLateralOffset;
		}
		return maxFootLateralOffset + Mathf.Max(0f, _chain.steerLateralReach) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_chain.steerWeight));
	}

	private void ConstrainChainLateral(WalkChain _chain, Vector3[] _positions, int _n)
	{
		if (maxFootLateralOffset <= 0f || _chain.posePositions == null || _chain.posePositions.Length < _n)
		{
			return;
		}
		Vector3 vector = LoopDirectionToWorld(_chain, Vector3.right);
		if (!(vector.sqrMagnitude < 1E-06f))
		{
			vector.Normalize();
			for (int i = 1; i < _n; i++)
			{
				float num = Vector3.Dot(_positions[i] - _chain.posePositions[i], vector);
				float t = (float)i / (float)(_n - 1);
				float limit = ChainLateralReach(_chain) * Mathf.Lerp(0.35f, 1f, t);
				float num2 = SoftLateralLimit(num, limit);
				_positions[i] -= vector * (num - num2);
				_ = _n - 1;
			}
		}
	}

	private float SoftLateralLimit(float _lateral, float _limit)
	{
		float num = Mathf.Abs(_lateral);
		float num2 = _limit * 0.3f;
		float num3 = _limit - num2;
		if (num <= num3)
		{
			return _lateral;
		}
		float num4 = num - num3;
		return Mathf.Sign(_lateral) * (num3 + num2 * (num4 / (num2 + num4)));
	}

	internal float ChainTotalLength(WalkChain _chain)
	{
		if (_chain.lenBind != null && _chain.lenBind.Length >= _chain.bones.Count)
		{
			if (_chain.bindTotalLengthCount == _chain.bones.Count)
			{
				return _chain.bindTotalLength;
			}
			float num = 0f;
			for (int i = 0; i < _chain.bones.Count - 1; i++)
			{
				num += Mathf.Max(0.0001f, _chain.lenBind[i]);
			}
			_chain.bindTotalLength = num;
			_chain.bindTotalLengthCount = _chain.bones.Count;
			return _chain.bindTotalLength;
		}
		float num2 = 0f;
		for (int j = 0; j < _chain.bones.Count - 1; j++)
		{
			if (!_chain.bones[j] || !_chain.bones[j + 1])
			{
				return 0f;
			}
			num2 += Vector3.Distance(_chain.bones[j].position, _chain.bones[j + 1].position);
		}
		return num2;
	}

	private void ConstrainChainBend(WalkChain _chain, Vector3[] _positions, int _n, Vector3 _rootTarget, Vector3 _footTarget)
	{
		if (!preserveBoneLengths || _n < 3)
		{
			return;
		}
		WalkChain walkChain = ((_chain.mirrorSource != null) ? _chain.mirrorSource : _chain);
		if (walkChain.joints == null || walkChain.joints.Count < _n)
		{
			return;
		}
		bool flag = false;
		bool flag2 = false;
		for (int i = 1; i < _n - 1; i++)
		{
			if (JointBendLimits(_chain, walkChain.joints[i], i, out var _, out var _))
			{
				flag = true;
			}
			if (JointOutOfPlaneStiffness(_chain, walkChain, i) > 0f)
			{
				flag2 = true;
			}
		}
		if ((!flag && !flag2) || !BuildJointHingeAxes(_chain, _n, _rootTarget, _footTarget))
		{
			return;
		}
		Vector3[] jointHingeAxesWorld = _chain.jointHingeAxesWorld;
		if (flag && _chain.softBendDynamicsFrame != Time.frameCount)
		{
			if (_chain.softBendDynamicsFrame < Time.frameCount - 1 && _chain.softBendPreviousValid != null)
			{
				Array.Clear(_chain.softBendPreviousValid, 0, _chain.softBendPreviousValid.Length);
			}
			_chain.softBendDynamicsFrame = Time.frameCount;
			if (ApplySoftChainBendForces(_chain, walkChain, _positions, _n, jointHingeAxesWorld))
			{
				RecoverConstrainedFootTarget(_chain, walkChain, _positions, _n, jointHingeAxesWorld, _footTarget);
			}
		}
		if (flag2)
		{
			ApplyOutOfPlaneStiffness(_chain, walkChain, _positions, _n, jointHingeAxesWorld, _rootTarget);
		}
		float num = Vector3.Distance(_positions[_n - 1], _footTarget);
		float num2 = Mathf.Max(0.02f, ChainTotalLength(_chain) * 0.05f);
		Vector3 vector = ((!FootEndpointGrounded(_chain) && (!_chain.stopSplineCollapseActive || !(_chain.stopSplineVerticalCollapse > 0f)) && num > num2) ? Vector3.MoveTowards(_positions[_n - 1], _footTarget, num2) : _footTarget);
		if (num > Mathf.Max(0.0001f, ChainTotalLength(_chain) * 0.0001f))
		{
			_positions[0] = _rootTarget;
			_positions[_n - 1] = vector;
			ProjectChainLengths(_chain, _positions, _n, _rootTarget, vector);
		}
		_positions[0] = _rootTarget;
		_positions[_n - 1] = vector;
		if (flag)
		{
			StoreSoftBendState(_chain, _positions, _n, jointHingeAxesWorld);
		}
	}

	private bool BuildJointHingeAxes(WalkChain _chain, int _n, Vector3 _rootTarget, Vector3 _footTarget)
	{
		if (_chain.jointHingeAxesWorld == null || _chain.jointHingeAxesWorld.Length != _n)
		{
			_chain.jointHingeAxesWorld = new Vector3[_n];
		}
		Vector3 planeNormal = _footTarget - _rootTarget;
		Quaternion quaternion = JointSteerRotation(_chain);
		bool result = false;
		for (int i = 0; i < _n; i++)
		{
			Vector3 vector = LoopDirectionToWorld(_chain, quaternion * JointHingeLocalAxis(_chain, i));
			if (poseLocomotionWeight > 0f)
			{
				Quaternion quaternion2 = _chain.poseRotations[0] * Quaternion.Inverse(_chain.poseReferenceRotations[0]);
				vector = Quaternion.Slerp(Quaternion.identity, quaternion2, poseLocomotionWeight) * vector;
			}
			Vector3 vector2 = Vector3.ProjectOnPlane(vector, planeNormal);
			if (vector2.sqrMagnitude < 1E-06f)
			{
				vector2 = vector;
			}
			if (vector2.sqrMagnitude < 1E-06f)
			{
				_chain.jointHingeAxesWorld[i] = Vector3.zero;
				continue;
			}
			_chain.jointHingeAxesWorld[i] = vector2.normalized;
			if (poseLocomotionWeight > 0f && i > 0 && i < _n - 1)
			{
				_chain.poseBendAngles[i] = ChainJointBend(_chain.posePositions, i, _chain.jointHingeAxesWorld[i]);
			}
			result = true;
		}
		return result;
	}

	private Quaternion JointSteerRotation(WalkChain _chain)
	{
		Quaternion quaternion = ChainSteerRotation(_chain);
		quaternion = Quaternion.Slerp(quaternion, Quaternion.identity, Mathf.Clamp01(sidewaysMotionWeightCached));
		if (!_chain.stopSplineCollapseActive)
		{
			return quaternion;
		}
		float num = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_chain.stopSplineVerticalCollapse));
		float num2 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_chain.stopSplineReleaseWeight));
		float t = num * (1f - num2);
		return Quaternion.Slerp(quaternion, Quaternion.identity, t);
	}

	internal Vector3 JointHingeLocalAxis(WalkChain _chain, int _jointIndex)
	{
		WalkChain walkChain = _chain.mirrorSource;
		if (walkChain == null && !string.IsNullOrEmpty(_chain.mirrorOf))
		{
			WalkChain walkChain2 = FindChain(_chain.mirrorOf);
			if (walkChain2 != null && walkChain2 != _chain)
			{
				walkChain = walkChain2;
			}
		}
		bool num = walkChain != null;
		if (walkChain == null)
		{
			walkChain = _chain;
		}
		float num2 = 0f;
		if (walkChain.joints != null && _jointIndex >= 0 && _jointIndex < walkChain.joints.Count && walkChain.joints[_jointIndex] != null)
		{
			num2 = walkChain.joints[_jointIndex].hingeYaw;
		}
		Vector3 vector = ((num2 != 0f) ? (Quaternion.Euler(0f, num2, 0f) * Vector3.right) : Vector3.right);
		if (num)
		{
			vector = MirrorHingeAxis(vector, _chain.mirrorAxis);
		}
		return vector;
	}

	private static Vector3 MirrorHingeAxis(Vector3 _axis, MirrorAxis _mirrorAxis)
	{
		return _mirrorAxis switch
		{
			MirrorAxis.X => new Vector3(_axis.x, 0f - _axis.y, 0f - _axis.z), 
			MirrorAxis.Y => new Vector3(0f - _axis.x, _axis.y, 0f - _axis.z), 
			MirrorAxis.Z => new Vector3(0f - _axis.x, 0f - _axis.y, _axis.z), 
			_ => _axis, 
		};
	}

	private float JointOutOfPlaneStiffness(WalkChain _chain, WalkChain _source, int _jointIndex)
	{
		if (_source.joints == null || _jointIndex < 0 || _jointIndex >= _source.joints.Count || _source.joints[_jointIndex] == null)
		{
			return 0f;
		}
		float num = Mathf.Clamp01(_source.joints[_jointIndex].outOfPlaneStiffness);
		float t = (_chain.stopSplineCollapseActive ? (Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_chain.stopSplineStabilityWeight)) * Mathf.Clamp01(stopJointPlaneStrength)) : 0f);
		return Mathf.Lerp(num, 1f, t);
	}

	private void ApplyOutOfPlaneStiffness(WalkChain _chain, WalkChain _source, Vector3[] _positions, int _n, Vector3[] _axes, Vector3 _rootTarget)
	{
		bool flag = false;
		for (int i = 1; i < _n - 1; i++)
		{
			float num = JointOutOfPlaneStiffness(_chain, _source, i);
			if (num <= 0f)
			{
				continue;
			}
			Vector3 vector = _axes[i];
			if (!(vector.sqrMagnitude < 0.5f))
			{
				float num2 = Vector3.Dot(_positions[i] - _rootTarget, vector);
				if (!(Mathf.Abs(num2) < 1E-05f))
				{
					_positions[i] -= vector * (num2 * num);
					flag = true;
				}
			}
		}
		if (flag)
		{
			ProjectChainLengths(_chain, _positions, _n, _rootTarget, _positions[_n - 1]);
		}
	}

	private bool ApplySoftChainBendForces(WalkChain _chain, WalkChain _source, Vector3[] _positions, int _n, Vector3[] _axes)
	{
		bool result = false;
		for (int i = 1; i < _n - 1; i++)
		{
			if (!JointBendLimits(_chain, _source.joints[i], i, out var _min, out var _max))
			{
				continue;
			}
			Vector3 axis = _axes[i];
			if (axis.sqrMagnitude < 0.5f)
			{
				continue;
			}
			float num = PoseBendAngle(ChainJointBend(_positions, i, axis), _min, _max);
			if (SoftBendViolation(_min, _max, num, out var _excess, out var _directionToRange))
			{
				float num2 = Mathf.Max(1f, softBendLimitMaxOvertravel);
				float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_excess / num2));
				float num3 = Mathf.Max(0.1f, softBendLimitReturnSpeed) * Mathf.Lerp(0.2f, 1f, t);
				float num4 = _excess * (1f - Mathf.Exp((0f - num3) * Mathf.Max(0f, Time.deltaTime)));
				float num5 = 0f;
				if (_chain.softBendPreviousAngles != null && _chain.softBendPreviousValid != null && i < _chain.softBendPreviousAngles.Length && i < _chain.softBendPreviousValid.Length && _chain.softBendPreviousValid[i] && Time.deltaTime > 1E-05f)
				{
					float num6 = Mathf.DeltaAngle(_chain.softBendPreviousAngles[i], num) / Time.deltaTime;
					num5 = Mathf.Max(0f, (0f - num6) * _directionToRange);
				}
				float num7 = num5 * Mathf.Max(0f, Time.deltaTime) * Mathf.Clamp01(softBendLimitDamping) * Mathf.Lerp(0.25f, 1f, t);
				float num8 = Mathf.Min(_excess, num4 + num7);
				float num9 = Mathf.Max(0f, _excess - num2);
				num8 = Mathf.Max(num8, num9);
				if (!(num8 < 0.001f))
				{
					float angle = _directionToRange * num8;
					RotateChainBelowJoint(_positions, _n, i, axis, angle);
					result = true;
				}
			}
		}
		return result;
	}

	private void RecoverConstrainedFootTarget(WalkChain _chain, WalkChain _source, Vector3[] _positions, int _n, Vector3[] _axes, Vector3 _footTarget)
	{
		float num = Mathf.Max(0.0001f, ChainTotalLength(_chain) * 0.0001f);
		float num2 = num * num;
		float num3 = (_positions[_n - 1] - _footTarget).sqrMagnitude;
		if (num3 <= num2)
		{
			return;
		}
		int num4 = Mathf.Max(96, lengthSolveIterations * 24);
		for (int i = 0; i < num4; i++)
		{
			for (int j = 0; j < _n - 1; j++)
			{
				int num5 = _n - 2 - j;
				if (i % 2 != 0)
				{
					num5 = ((j < _n - 2) ? (j + 1) : 0);
				}
				Vector3 vector = _axes[num5];
				if (vector.sqrMagnitude < 0.5f)
				{
					continue;
				}
				Vector3 vector2 = Vector3.ProjectOnPlane(_positions[_n - 1] - _positions[num5], vector);
				Vector3 to = Vector3.ProjectOnPlane(_footTarget - _positions[num5], vector);
				if (!(vector2.sqrMagnitude < 1E-06f) && !(to.sqrMagnitude < 1E-06f))
				{
					float num6 = Vector3.SignedAngle(vector2, to, vector);
					if (num5 > 0 && JointBendLimits(_chain, _source.joints[num5], num5, out var _min, out var _max))
					{
						float bend = PoseBendAngle(ChainJointBend(_positions, num5, vector), _min, _max);
						num6 = SoftBendRecoveryDelta(_chain, _min, _max, bend, num6);
					}
					if (!(Mathf.Abs(num6) < 0.001f))
					{
						RotateChainBelowJoint(_positions, _n, num5, vector, num6);
					}
				}
			}
			float sqrMagnitude = (_positions[_n - 1] - _footTarget).sqrMagnitude;
			if (sqrMagnitude <= num2)
			{
				break;
			}
			if ((i & 1) != 0)
			{
				if (sqrMagnitude >= num3)
				{
					break;
				}
				num3 = sqrMagnitude;
			}
		}
	}

	private float SoftBendRecoveryDelta(WalkChain _chain, float _min, float _max, float _bend, float _desiredDelta)
	{
		if (Mathf.Abs(_desiredDelta) < 0.001f)
		{
			return 0f;
		}
		float num = BendRangeExcess(_bend, _min, _max);
		float num2 = BendRangeExcess(_bend + _desiredDelta, _min, _max);
		float num3 = _desiredDelta;
		if (num2 > num + 0.0001f)
		{
			float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(num2 / Mathf.Max(1f, softBendLimitMaxOvertravel)));
			float num4 = Mathf.Clamp01(softBendLimitDamping) * Mathf.Lerp(0.15f, 0.9f, t);
			num3 *= 1f - num4;
		}
		float min = Mathf.Max(-179.9f, _min - Mathf.Max(1f, softBendLimitMaxOvertravel));
		float max = Mathf.Min(179.9f, _max + Mathf.Max(1f, softBendLimitMaxOvertravel));
		float num5 = _bend + num3;
		float num6 = Mathf.Clamp(num5, min, max);
		Mathf.Abs(num5 - num6);
		num3 = num6 - _bend;
		Mathf.Abs(_desiredDelta - num3);
		return num3;
	}

	private bool JointBendLimits(WalkChain _chain, WalkJoint _joint, int _jointIndex, out float _min, out float _max)
	{
		_min = 0f;
		_max = 0f;
		if (_joint == null)
		{
			return false;
		}
		if (_joint.limitBend)
		{
			_min = Mathf.Min(_joint.bendMin, _joint.bendMax);
			_max = Mathf.Max(_joint.bendMin, _joint.bendMax);
		}
		else
		{
			if (!_joint.autoLimitBend)
			{
				return false;
			}
			_min = _joint.autoBendMin;
			_max = _joint.autoBendMax;
		}
		if (poseLocomotionWeight > 0f && _chain.poseBendAngles != null && _jointIndex < _chain.poseBendAngles.Length)
		{
			float num = PoseBendAngle(_chain.poseBendAngles[_jointIndex], _min, _max);
			_min = Mathf.Min(_min, Mathf.Lerp(_min, Mathf.Max(-179.9f, num - 6f), poseLocomotionWeight));
			_max = Mathf.Max(_max, Mathf.Lerp(_max, Mathf.Min(179.9f, num + 6f), poseLocomotionWeight));
		}
		return true;
	}

	private float PoseBendAngle(float _angle, float _min, float _max)
	{
		if (poseLocomotionWeight <= 0f)
		{
			return _angle;
		}
		float num = (_min + _max) * 0.5f;
		return num + Mathf.DeltaAngle(num, _angle);
	}

	private bool SoftBendViolation(float _min, float _max, float _bend, out float _excess, out float _directionToRange)
	{
		if (_bend < _min)
		{
			_excess = _min - _bend;
			_directionToRange = 1f;
			return true;
		}
		if (_bend > _max)
		{
			_excess = _bend - _max;
			_directionToRange = -1f;
			return true;
		}
		_excess = 0f;
		_directionToRange = 0f;
		return false;
	}

	private float BendRangeExcess(float _bend, float _min, float _max)
	{
		if (_bend < _min)
		{
			return _min - _bend;
		}
		if (_bend > _max)
		{
			return _bend - _max;
		}
		return 0f;
	}

	private void StoreSoftBendState(WalkChain _chain, Vector3[] _positions, int _n, Vector3[] _axes)
	{
		if (_chain.softBendPreviousAngles == null || _chain.softBendPreviousAngles.Length != _n)
		{
			_chain.softBendPreviousAngles = new float[_n];
		}
		if (_chain.softBendPreviousValid == null || _chain.softBendPreviousValid.Length != _n)
		{
			_chain.softBendPreviousValid = new bool[_n];
		}
		for (int i = 1; i < _n - 1; i++)
		{
			if (_axes[i].sqrMagnitude < 0.5f)
			{
				_chain.softBendPreviousValid[i] = false;
				continue;
			}
			_chain.softBendPreviousAngles[i] = ChainJointBend(_positions, i, _axes[i]);
			_chain.softBendPreviousValid[i] = true;
		}
	}

	private float ChainJointBend(Vector3[] _positions, int _jointIndex, Vector3 _axis)
	{
		Vector3 vector = Vector3.ProjectOnPlane(_positions[_jointIndex] - _positions[_jointIndex - 1], _axis);
		Vector3 to = Vector3.ProjectOnPlane(_positions[_jointIndex + 1] - _positions[_jointIndex], _axis);
		if (vector.sqrMagnitude < 1E-06f || to.sqrMagnitude < 1E-06f)
		{
			return 0f;
		}
		return Vector3.SignedAngle(vector, to, _axis);
	}

	private void RotateChainBelowJoint(Vector3[] _positions, int _n, int _jointIndex, Vector3 _axis, float _angle)
	{
		Quaternion quaternion = Quaternion.AngleAxis(_angle, _axis);
		for (int i = _jointIndex + 1; i < _n; i++)
		{
			_positions[i] = _positions[_jointIndex] + quaternion * (_positions[i] - _positions[_jointIndex]);
		}
	}

	internal float ChainMaxReach(WalkChain _chain)
	{
		return ChainTotalLength(_chain) * Mathf.Clamp(splineReachSafety, 0.9f, 0.999f);
	}

	private void ConstrainChainStretch(WalkChain _chain, Vector3[] _positions, int _n, bool _softenAuthoredStride)
	{
		if (!preserveBoneLengths || _n < 2 || _chain.lenBind == null || _chain.lenBind.Length < _n)
		{
			return;
		}
		float num = ChainMaxReach(_chain);
		Vector3 vector = _positions[_n - 1] - _positions[0];
		Vector3 vector2 = Vector3.up * vector.y;
		Vector3 vector3 = vector - vector2;
		Vector3 vector4;
		if (_softenAuthoredStride && Mathf.Abs(vector.y) < num)
		{
			float num2 = Mathf.Sqrt(Mathf.Max(0f, num * num - vector.y * vector.y));
			float num3 = Mathf.Max(0.0001f, num2 * Mathf.Clamp(splineReachSoftZone, 0.02f, 0.4f));
			float num4 = Mathf.Max(0f, num2 - num3);
			float magnitude = vector3.magnitude;
			if (magnitude <= num4)
			{
				return;
			}
			float num5 = magnitude - num4;
			float num6 = num4 + num3 * (num5 / (num3 + num5));
			vector4 = vector2 + ((magnitude > 1E-06f) ? (vector3 * (num6 / magnitude)) : Vector3.zero);
		}
		else
		{
			if (vector.sqrMagnitude <= num * num)
			{
				return;
			}
			if (Mathf.Abs(vector.y) >= num)
			{
				vector4 = vector.normalized * num;
			}
			else
			{
				float num7 = Mathf.Sqrt(Mathf.Max(0f, num * num - vector.y * vector.y));
				vector4 = vector2 + ((vector3.sqrMagnitude > 1E-06f) ? (vector3.normalized * num7) : Vector3.zero);
			}
		}
		Vector3 vector5 = _positions[0] + vector4 - _positions[_n - 1];
		for (int i = 1; i < _n; i++)
		{
			float t = (float)i / (float)(_n - 1);
			_positions[i] += vector5 * Mathf.SmoothStep(0f, 1f, t);
		}
	}

	private void CaptureSplineTargets(WalkChain _chain, Vector3[] _positions, int _n)
	{
		if (_chain.splineTargetPositions == null || _chain.splineTargetPositions.Length != _n)
		{
			_chain.splineTargetPositions = new Vector3[_n];
		}
		for (int i = 0; i < _n; i++)
		{
			_chain.splineTargetPositions[i] = _positions[i];
		}
		_chain.splineFootTargetWorld = _positions[_n - 1];
	}

	private void ApplySplineAdherence(WalkChain _chain, Vector3[] _positions, int _n, float _authority, Vector3 _rootAnchor, Vector3 _footAnchor)
	{
		float num = Mathf.Clamp01(splineAdherence * _authority);
		if (num <= 0f || _n < 3 || _chain.splineTargetPositions == null || _chain.splineTargetPositions.Length < _n)
		{
			return;
		}
		int num2 = Mathf.Max(1, splineAdherenceIterations);
		float t = 1f - Mathf.Pow(1f - num, 1f / (float)num2);
		for (int i = 0; i < num2; i++)
		{
			for (int j = 1; j < _n - 1; j++)
			{
				_positions[j] = Vector3.Lerp(_positions[j], _chain.splineTargetPositions[j], t);
			}
			ProjectChainLengths(_chain, _positions, _n, _rootAnchor, _footAnchor);
		}
	}

	private void ProjectChainLengths(WalkChain _chain, Vector3[] _positions, int _n, Vector3 _rootAnchor, Vector3 _footAnchor)
	{
		int num = Mathf.Max(2, lengthSolveIterations);
		for (int i = 0; i < num; i++)
		{
			_positions[0] = _rootAnchor;
			_positions[_n - 1] = _footAnchor;
			for (int j = 0; j < _n - 1; j++)
			{
				ProjectBoneLength(_chain, _positions, _n, j);
			}
			_positions[0] = _rootAnchor;
			_positions[_n - 1] = _footAnchor;
			for (int num2 = _n - 2; num2 >= 0; num2--)
			{
				ProjectBoneLength(_chain, _positions, _n, num2);
			}
		}
		_positions[0] = _rootAnchor;
		_positions[_n - 1] = _footAnchor;
	}

	private void ProjectBoneLength(WalkChain _chain, Vector3[] _positions, int _n, int _segmentIndex)
	{
		int num = _segmentIndex + 1;
		Vector3 vector = _positions[num] - _positions[_segmentIndex];
		float magnitude = vector.magnitude;
		if (!(magnitude < 1E-06f))
		{
			float num2 = ((_segmentIndex == 0) ? 0f : 1f);
			float num3 = ((num == _n - 1) ? 0f : 1f);
			float num4 = num2 + num3;
			if (!(num4 <= 0f))
			{
				float num5 = Mathf.Max(0.0001f, _chain.lenBind[_segmentIndex]);
				Vector3 vector2 = vector * ((magnitude - num5) / (magnitude * num4));
				_positions[_segmentIndex] += vector2 * num2;
				_positions[num] -= vector2 * num3;
			}
		}
	}

	public void OverrideSwingLift(float _scale, float _time = 0.1f)
	{
		swingLiftScaleTarget = Mathf.Max(1f, _scale);
		swingLiftTimer = Mathf.Max(0f, _time);
	}

	private void SwingLiftOverrideTick()
	{
		swingLiftTimer = Mathf.Max(0f, swingLiftTimer - Time.deltaTime);
		if (swingLiftTimer <= 0f)
		{
			swingLiftScaleTarget = 1f;
		}
		if (swingLiftScale != swingLiftScaleTarget || swingLiftScaleVelocity != 0f)
		{
			swingLiftScale = Mathf.SmoothDamp(swingLiftScale, swingLiftScaleTarget, ref swingLiftScaleVelocity, 0.12f);
			if (!(Mathf.Abs(swingLiftScale - swingLiftScaleTarget) > 0.0001f) && !(Mathf.Abs(swingLiftScaleVelocity) > 0.0001f))
			{
				swingLiftScale = swingLiftScaleTarget;
				swingLiftScaleVelocity = 0f;
			}
		}
	}

	private void ApplySwingLift(WalkChain _chain, WalkChain _source, Vector3[] _positions, int _n, float _footLocalY, Vector3 _mirrorScale, float _chainWeight)
	{
		if (!(swingLiftScale <= 1f) && !(groundUpSign < 0f) && !(poseLocomotionWeight > 0f) && !(_chain.poseOverrideWeight > 0f) && !_chain.recoveryStepActive && !_chain.stopSplineCollapseActive && !CompactFootingOwnsChain(_chain) && _n >= 3)
		{
			float num = (_footLocalY - FootLoopGroundY(_chain, _source, _n - 1, _mirrorScale)) * Mathf.Abs(walkSpace.lossyScale.y);
			float num2 = Mathf.Max(0.02f, footPlantHeight * 2f);
			float num3 = Mathf.Max(0f, num - num2);
			float num4 = num3 * (swingLiftScale - 1f) * _chainWeight * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(num3 / num2));
			for (int i = 1; i < _n; i++)
			{
				float num5 = Mathf.Min(1f, (float)i / (float)(_n - 2));
				_positions[i] += Vector3.up * (num4 * num5 * num5);
			}
		}
	}

	public void OverrideGaitGrounding(float _time = 0.1f)
	{
		gaitGroundingTimer = Mathf.Max(gaitGroundingTimer, Mathf.Max(0f, _time));
	}

	private bool GaitGroundingActive(WalkChain _chain)
	{
		if (gaitGroundingTimer > 0f && groundUpSign > 0f && walkWeight > 0.5f && _chain.motionWeight > 0.5f && _chain.poseOverrideWeight <= 0f && !_chain.recoveryStepActive)
		{
			return !CompactFootingOwnsChain(_chain);
		}
		return false;
	}

	public void OverrideLegContinuity(float _weight, float _time = 0.1f)
	{
		legContinuityWeight = Mathf.Clamp01(_weight);
		legContinuityTimer = Mathf.Max(0f, _time);
	}

	private void LegContinuityOverrideTick()
	{
		legContinuityTimer = Mathf.Max(0f, legContinuityTimer - Time.deltaTime);
		if (legContinuityTimer <= 0f)
		{
			legContinuityWeight = 0f;
		}
	}

	private bool ApplyLegContinuity(WalkChain _chain, Vector3[] _positions, int _n, Vector3 _root, Vector3 _foot)
	{
		if (legContinuityWeight <= 0f || groundUpSign < 0f || poseLocomotionWeight > 0f || CompactFootingOwnsChain(_chain) || _n < 3)
		{
			_chain.continuityFrame = -1;
			return false;
		}
		Quaternion quaternion = ((_chain.hasAttach && (bool)_chain.attachTransform) ? _chain.attachTransform.rotation : walkSpace.rotation);
		float num = legSpringTeleportDistance * Mathf.Max(1f, Time.deltaTime * 60f);
		if (_chain.continuityPositions == null || _chain.continuityPositions.Length != _n)
		{
			_chain.continuityPositions = new Vector3[_n];
			_chain.continuityTargets = new Vector3[_n];
			_chain.continuitySamples = new Vector3[_n];
			_chain.continuityDirections = new Vector3[_n - 1];
			_chain.continuityFrame = -1;
		}
		if (_chain.continuityFrame != Time.frameCount - 1 || Vector3.Distance(_root, _chain.continuityRoot) > num)
		{
			for (int i = 0; i < _n; i++)
			{
				_chain.continuityPositions[i] = _chain.bones[i].position;
			}
			Array.Copy(_positions, _chain.continuityTargets, _n);
			_chain.continuityRoot = _root;
			_chain.continuityRotation = quaternion;
		}
		Quaternion quaternion2 = quaternion * Quaternion.Inverse(_chain.continuityRotation);
		for (int j = 0; j < _n; j++)
		{
			_chain.continuityPositions[j] = _root + quaternion2 * (_chain.continuityPositions[j] - _chain.continuityRoot);
			_chain.continuityTargets[j] = _root + quaternion2 * (_chain.continuityTargets[j] - _chain.continuityRoot);
		}
		Vector3 normalized = Vector3.ProjectOnPlane(LoopDirectionToWorld(_chain, JointSteerRotation(_chain) * JointHingeLocalAxis(_chain, 0)), _foot - _root).normalized;
		if (normalized.sqrMagnitude < 0.5f)
		{
			_chain.continuityFrame = -1;
			return false;
		}
		WalkChain walkChain = _chain.mirrorSource ?? _chain;
		float terminalBend = Vector3.SignedAngle(_chain.posePositions[_n - 2] - _chain.posePositions[_n - 3], _chain.posePositions[_n - 1] - _chain.posePositions[_n - 2], normalized);
		ContinuousLegAdvance(_chain.continuityPositions, _chain.continuityTargets, _positions, _chain.continuitySamples, _chain.lenBind, _chain.continuityDirections, walkChain.joints, _root, _foot, normalized, Time.deltaTime, terminalBend);
		Array.Copy(_chain.continuityPositions, _positions, _n);
		if (_chain.legFollowSprings == null || _chain.legFollowSprings.Length != _n)
		{
			_chain.legFollowSprings = new SpringVector3[_n];
			for (int k = 0; k < _n; k++)
			{
				_chain.legFollowSprings[k] = new SpringVector3();
			}
		}
		for (int l = 0; l < _n; l++)
		{
			_chain.legFollowSprings[l].lastPosition = _positions[l];
			_chain.legFollowSprings[l].springVelocity = Vector3.zero;
		}
		_chain.legFollowReady = true;
		_chain.legFollowFrameRoot = _root;
		_chain.legFollowFrameRotation = quaternion;
		_chain.continuityRoot = _root;
		_chain.continuityRotation = quaternion;
		_chain.continuityFrame = Time.frameCount;
		return true;
	}

	private static void ContinuousLegSolve(Vector3[] _positions, Vector3[] _targets, Vector3[] _directions, List<WalkJoint> _joints, Vector3 _axis, float _angleStep, float _terminalBend)
	{
		int num = _positions.Length - 1;
		for (int i = 0; i < num; i++)
		{
			_directions[i] = (_positions[i + 1] - _positions[i]).normalized;
		}
		for (int j = 0; j < 8; j++)
		{
			for (int num2 = num - 1; num2 >= 0; num2--)
			{
				float num3 = 0f;
				float num4 = 0f;
				for (int k = num2 + 1; k <= num; k++)
				{
					float num5 = ((k == num) ? 32f : 1f);
					Vector3 lhs = Vector3.ProjectOnPlane(_positions[k] - _positions[num2], _axis);
					Vector3 rhs = Vector3.ProjectOnPlane(_targets[k] - _positions[num2], _axis);
					num3 += Vector3.Dot(_axis, Vector3.Cross(lhs, rhs)) * num5;
					num4 += Vector3.Dot(lhs, rhs) * num5;
				}
				float num6 = Mathf.Atan2(num3, num4) * 57.29578f;
				Vector3 to = _positions[num2 + 1] - _positions[num2];
				float num7 = Vector3.SignedAngle(_directions[0], to, _axis);
				if (num2 > 0)
				{
					WalkJoint walkJoint = _joints[num2];
					float num8 = Vector3.SignedAngle(_positions[num2] - _positions[num2 - 1], to, _axis);
					if (walkJoint.limitBend || walkJoint.autoLimitBend)
					{
						float min = (walkJoint.limitBend ? walkJoint.bendMin : walkJoint.autoBendMin);
						float max = (walkJoint.limitBend ? walkJoint.bendMax : walkJoint.autoBendMax);
						if (num2 == num - 1)
						{
							if (_terminalBend < -1f)
							{
								max = Mathf.Min(max, 0f);
							}
							else if (_terminalBend > 1f)
							{
								min = Mathf.Max(min, 0f);
							}
						}
						num6 = Mathf.Clamp(num8 + num6, min, max) - num8;
					}
					num7 = Mathf.DeltaAngle(Vector3.SignedAngle(_directions[num2 - 1], _directions[num2], _axis), num8);
				}
				num6 = Mathf.Clamp(num7 + num6, 0f - _angleStep, _angleStep) - num7;
				Quaternion quaternion = Quaternion.AngleAxis(num6, _axis);
				for (int l = num2 + 1; l <= num; l++)
				{
					_positions[l] = _positions[num2] + quaternion * (_positions[l] - _positions[num2]);
				}
			}
		}
	}

	private static void ContinuousLegAdvance(Vector3[] _positions, Vector3[] _previousTargets, Vector3[] _targets, Vector3[] _samples, float[] _lengths, Vector3[] _directions, List<WalkJoint> _joints, Vector3 _root, Vector3 _foot, Vector3 _axis, float _deltaTime, float _terminalBend)
	{
		int num = Mathf.Clamp(Mathf.CeilToInt(_deltaTime * 120f), 1, 8);
		for (int i = 0; i < _positions.Length - 1; i++)
		{
			_directions[i] = _positions[i + 1] - _positions[i];
		}
		_positions[0] = _root;
		for (int j = 0; j < _positions.Length - 1; j++)
		{
			Vector3 normalized = Vector3.ProjectOnPlane(_directions[j], _axis).normalized;
			if (normalized.sqrMagnitude < 0.5f)
			{
				normalized = (_targets[j + 1] - _targets[j]).normalized;
			}
			_positions[j + 1] = _positions[j] + normalized * _lengths[j];
		}
		for (int k = 1; k <= num; k++)
		{
			float t = (float)k / (float)num;
			for (int l = 0; l < _samples.Length; l++)
			{
				_samples[l] = Vector3.Lerp(_previousTargets[l], _targets[l], t);
			}
			ContinuousLegSolve(_positions, _samples, _directions, _joints, _axis, 1440f * _deltaTime / (float)num, _terminalBend);
		}
		Array.Copy(_targets, _previousTargets, _targets.Length);
	}

	public void OverrideChainLegSpringRange(WalkChain _chain, float _time = 0.1f)
	{
		if (_chain != null)
		{
			_chain.legSpringRangeTimer = Mathf.Max(_chain.legSpringRangeTimer, Mathf.Max(0f, _time));
			if (_chain.legSpringRangeTimer > 0f)
			{
				_chain.legSpringRangeWeight = 1f;
			}
		}
	}

	private void ChainLegSpringRangeTick(WalkChain _chain)
	{
		if (_chain != null && !(_chain.legSpringRangeWeight <= 0f))
		{
			_chain.legSpringRangeTimer = Mathf.Max(0f, _chain.legSpringRangeTimer - Time.deltaTime);
			if (!(_chain.legSpringRangeTimer > 0f))
			{
				_chain.legSpringRangeWeight = Mathf.MoveTowards(_chain.legSpringRangeWeight, 0f, Time.deltaTime / Mathf.Max(0.01f, chainPoseOverrideBlendTime));
			}
		}
	}

	private void ApplyLegJointSpring(WalkChain _chain, Vector3[] _positions, int _n, Vector3 _rootAnchor, Vector3 _footAnchor)
	{
		if (!springLegJoints || _n < 2 || Time.deltaTime <= 0f)
		{
			_chain.legFollowReady = false;
			return;
		}
		if (_chain.legFollowSprings == null || _chain.legFollowSprings.Length != _n)
		{
			_chain.legFollowSprings = new SpringVector3[_n];
			for (int i = 0; i < _n; i++)
			{
				_chain.legFollowSprings[i] = new SpringVector3();
			}
			_chain.legFollowReady = false;
		}
		Quaternion quaternion = ((_chain.hasAttach && (bool)_chain.attachTransform) ? _chain.attachTransform.rotation : walkSpace.rotation);
		Vector3 vector = _rootAnchor - _chain.legFollowFrameRoot;
		float num = legSpringTeleportDistance * Mathf.Max(1f, Time.deltaTime * 60f);
		if (!_chain.legFollowReady || vector.sqrMagnitude > num * num)
		{
			for (int j = 0; j < _n; j++)
			{
				SpringVector3 obj = _chain.legFollowSprings[j];
				obj.lastPosition = _positions[j];
				obj.springVelocity = Vector3.zero;
			}
			_chain.legFollowFrameRoot = _rootAnchor;
			_chain.legFollowFrameRotation = quaternion;
			_chain.legFollowReady = true;
			return;
		}
		bool flag = _chain.footEndpointState != FootEndpointState.Free || (_chain.stopSplineCollapseActive && _chain.stopSplineVerticalCollapse > 0f);
		float num2 = ((_chain.legSpringRangeWeight > 0f) ? Mathf.Lerp(legSpringMaxLag, Mathf.Max(legSpringMaxLag, ChainTotalLength(_chain)), _chain.legSpringRangeWeight) : legSpringMaxLag);
		Quaternion quaternion2 = quaternion * Quaternion.Inverse(_chain.legFollowFrameRotation);
		for (int k = 1; k < _n; k++)
		{
			if (!flag || k != _n - 1)
			{
				SpringVector3 springVector = _chain.legFollowSprings[k];
				springVector.lastPosition = _rootAnchor + quaternion2 * (springVector.lastPosition - _chain.legFollowFrameRoot);
				springVector.springVelocity = quaternion2 * springVector.springVelocity;
			}
		}
		_chain.legFollowFrameRoot = _rootAnchor;
		_chain.legFollowFrameRotation = quaternion;
		for (int l = 1; l < _n; l++)
		{
			if (flag && l == _n - 1)
			{
				SpringVector3 obj2 = _chain.legFollowSprings[l];
				obj2.lastPosition = _footAnchor;
				obj2.springVelocity = Vector3.zero;
				_positions[l] = _footAnchor;
				continue;
			}
			float t = (float)l / (float)(_n - 1);
			SpringVector3 springVector2 = _chain.legFollowSprings[l];
			springVector2.speed = Mathf.Max(1f, legSpringSpeed * Mathf.Lerp(0.86f, 1.12f, t));
			springVector2.damping = Mathf.Max(0.01f, legSpringDamping * Mathf.Lerp(0.95f, 1.05f, t));
			Vector3 vector2 = _positions[l];
			Vector3 vector3 = SemiFunc.SpringVector3Get(springVector2, vector2);
			Vector3 vector4 = vector3 - vector2;
			float num3 = ((l < _n - 1) ? num2 : legSpringMaxLag);
			float num4 = Mathf.Max(0.001f, num3) * Mathf.Lerp(1f, 0.35f, t);
			if (_chain.stopSplineCollapseActive)
			{
				float t2 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_chain.stopSplineStabilityWeight));
				num4 *= Mathf.Lerp(1f, Mathf.Clamp(stopJointSpringLagScale, 0.05f, 1f), t2);
			}
			float magnitude = vector4.magnitude;
			float num5 = num4;
			if (magnitude > num5)
			{
				Vector3 vector5 = vector4 / magnitude;
				float num6 = Mathf.Max(0.0001f, num4 * 0.5f);
				float num7 = magnitude - num5;
				float num8 = num5 + num6 * (1f - Mathf.Exp((0f - num7) / num6));
				vector3 = (springVector2.lastPosition = vector2 + vector5 * num8);
				float num9 = Vector3.Dot(springVector2.springVelocity, vector5);
				float num10 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(num7 / num6));
				if (num9 > 0f)
				{
					springVector2.springVelocity -= vector5 * (num9 * num10);
				}
			}
			_positions[l] = vector3;
		}
		Vector3 vector6 = _positions[_n - 1];
		_positions[0] = _rootAnchor;
		ProjectChainLengths(_chain, _positions, _n, _rootAnchor, vector6);
		ConstrainChainBend(_chain, _positions, _n, _rootAnchor, vector6);
		_positions[0] = _rootAnchor;
		_positions[_n - 1] = vector6;
		for (int m = 1; m < _n; m++)
		{
			_chain.legFollowSprings[m].lastPosition = _positions[m];
		}
	}

	private void ApplyFoot(WalkChain _chain, Vector3[] _positions, int _n, float _chainWeight, float _writeAuthority, Quaternion _rotationTarget)
	{
		Transform transform = _chain.bones[_n - 1];
		if ((bool)transform)
		{
			float num = ((FootEndpointGrounded(_chain) && _chain.poseGroundingBlendTimer <= 0f && _chain.poseOverrideTimer <= 0f && _chain.poseOverrideWeight <= 0.0005f) ? 1f : _writeAuthority);
			if (num < 0.999f)
			{
				transform.position = Vector3.Lerp(transform.position, _positions[_n - 1], num);
			}
			else
			{
				transform.position = _positions[_n - 1];
			}
			SetSpringRotationTarget(transform, _rotationTarget, _instant: true);
			_chain.appliedFootPosition = transform.position;
			_chain.appliedFootRotation = transform.rotation;
			_chain.appliedFootFrame = Time.frameCount;
			ScaleMesh(_chain, _n - 1, 1f, _chainWeight);
		}
	}

	private Quaternion FootRotationTarget(WalkChain _chain, WalkChain _source, Vector3 _footPosition, int _n, Vector3 _mirrorScale, float _chainWeight, float _writeAuthority)
	{
		Transform transform = _chain.bones[_n - 1];
		if (!transform)
		{
			return Quaternion.identity;
		}
		Quaternion quaternion = ((_writeAuthority < 0.999f) ? transform.rotation : FootVisibleRotation(_chain, transform));
		Quaternion _rotationTarget = ((_chain.footSwingTimer > 0f && _chain.poseRotations != null) ? _chain.poseRotations[_n - 1] : transform.rotation);
		if (FootEndpointGrounded(_chain) && (_chain.footPlantActive || (_chain.idleGroundCaptured && (idleGroundImpulseTimer > 0f || walkWeight <= 0f))) && _chain.poseGroundingBlendTimer <= 0f && _chain.poseOverrideTimer <= 0f && _chain.poseOverrideWeight <= 0.0005f)
		{
			_rotationTarget = FootGroundRotationTarget(_chain, transform, _n);
			FootGroundRotationStepTick(_chain, _rotationTarget, _n);
			if (_writeAuthority < 0.999f)
			{
				_rotationTarget = Quaternion.Slerp(quaternion, _rotationTarget, _writeAuthority);
			}
			return Quaternion.RotateTowards(quaternion, _rotationTarget, Mathf.Max(0f, softRollLimitReturnSpeed * Time.deltaTime));
		}
		FootGroundRotationReset(_chain);
		if (_chain.footAimAlongTangent && HasJointSpline(_source, _n - 1))
		{
			float num = SampleTime(_chain);
			Vector3 local = SampleJointLocal(_chain, _source, _n - 1, num + 0.01f, _mirrorScale) - SampleJointLocal(_chain, _source, _n - 1, num - 0.01f, _mirrorScale);
			Vector3 vector = LoopDirectionToWorld(_chain, local);
			if (vector.sqrMagnitude > 1E-06f)
			{
				Vector3 rightRef = ChainPoseRightReference(_chain, _n - 1, vector);
				Quaternion quaternion2 = LookRotationStable(vector, rightRef, ref _chain.lastSolveRightWorld[_n - 1]) * Quaternion.Inverse(_chain.bindAxisFix[_n - 1]);
				_rotationTarget = Quaternion.Slerp(_rotationTarget, quaternion2, _chainWeight);
			}
		}
		if (_chain.recoveryStepActive && _chain.poseRotations != null && _chain.poseRotations.Length >= _n)
		{
			float t = PipelineAuthority() * Mathf.SmoothStep(0f, 1f, _chain.recoveryStepProgress) * Mathf.SmoothStep(0f, 1f, _chain.recoveryStepWeight);
			_rotationTarget = Quaternion.Slerp(_rotationTarget, _chain.poseRotations[_n - 1], t);
		}
		if (_chain.stopSplineCollapseActive && _chain.poseRotations != null && _chain.poseRotations.Length >= _n)
		{
			float t2 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_chain.stopSplineVerticalCollapse));
			_rotationTarget = Quaternion.Slerp(_rotationTarget, _chain.poseRotations[_n - 1], t2);
		}
		if (_chain.idleGroundCaptured && idleGroundWeight > 0f)
		{
			RefreshIdleGroundPose(_chain);
			float t3 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(idleGroundWeight));
			_rotationTarget = Quaternion.Slerp(_rotationTarget, _chain.idleGroundRotation, t3);
		}
		FootSwingRotationTick(_chain, transform, _n, _chainWeight, ref _rotationTarget);
		_rotationTarget = ApplyNetworkRotationCorrection(_chain, _n - 1, _rotationTarget);
		FootSoleLevelTick(_chain, transform, _footPosition, ref _rotationTarget);
		FootRotationLimitTick(_chain, transform, _n, ref _rotationTarget);
		if (_writeAuthority < 0.999f)
		{
			_rotationTarget = Quaternion.Slerp(quaternion, _rotationTarget, _writeAuthority);
		}
		return Quaternion.RotateTowards(quaternion, _rotationTarget, Mathf.Max(0f, softRollLimitReturnSpeed * Time.deltaTime));
	}

	private void FootGroundRotationReset(WalkChain _chain)
	{
		_chain.footGroundRotationCaptured = false;
		_chain.footGroundRotationSupportTransform = null;
	}

	private Quaternion FootGroundRotationTarget(WalkChain _chain, Transform _foot, int _n)
	{
		Transform transform = (_chain.footPlantActive ? _chain.footPlantSupportTransform : _chain.idleGroundSupportTransform);
		if (!_chain.footGroundRotationCaptured || _chain.footGroundRotationSupportTransform != transform)
		{
			_chain.footGroundRotation = FootVisibleRotation(_chain, _foot);
			_chain.footGroundSupportLocalRotation = (transform ? (Quaternion.Inverse(transform.rotation) * _chain.footGroundRotation) : _chain.footGroundRotation);
			_chain.footGroundRotationSupportTransform = transform;
			_chain.footGroundRotationCaptured = true;
		}
		Quaternion quaternion = (transform ? (transform.rotation * _chain.footGroundSupportLocalRotation) : _chain.footGroundRotation);
		if (!CaptureFootFrame(_chain, _foot, _n))
		{
			return quaternion;
		}
		Vector3 vector = ((_chain.groundNormalSmoothed.sqrMagnitude > 0.5f) ? _chain.groundNormalSmoothed.normalized : GroundUp);
		Vector3 forward = Vector3.ProjectOnPlane(quaternion * _chain.footFrameForwardLocal, vector);
		if (forward.sqrMagnitude < 1E-06f)
		{
			return quaternion;
		}
		return Quaternion.LookRotation(forward, vector) * _chain.footFrameLocalInverse;
	}

	private void FootGroundRotationStepTick(WalkChain _chain, Quaternion _rotation, int _n)
	{
		if (!footRotationLimits || !_chain.footFrameCaptured || _chain.poseRotations == null || _chain.poseRotations.Length < _n)
		{
			return;
		}
		Vector3 vector = ((_chain.groundNormalSmoothed.sqrMagnitude > 0.5f) ? _chain.groundNormalSmoothed.normalized : GroundUp);
		Vector3 vector2 = Vector3.ProjectOnPlane(_chain.poseRotations[_n - 1] * _chain.footFrameForwardLocal, vector);
		Vector3 to = Vector3.ProjectOnPlane(_rotation * _chain.footFrameForwardLocal, vector);
		if (!(vector2.sqrMagnitude <= 1E-06f) && !(to.sqrMagnitude <= 1E-06f) && !(Mathf.Abs(Vector3.SignedAngle(vector2, to, vector)) <= Mathf.Max(0.1f, footYawLimit)))
		{
			if (_chain.footPlantActive)
			{
				_chain.footPlantReachReleased = true;
			}
			else
			{
				RequestNewFooting(_chain);
			}
		}
	}

	private Vector3 FootGroundingTarget(WalkChain _chain, Vector3 _fallback)
	{
		if (_chain.footPlantActive)
		{
			RefreshFootPlantSupport(_chain);
			return _chain.footPlantPosition;
		}
		if (!_chain.idleGroundCaptured || (idleGroundImpulseTimer <= 0f && walkWeight > 0f))
		{
			return _fallback;
		}
		RefreshIdleGroundPose(_chain);
		return _chain.idleGroundPosition;
	}

	private void FootSoleGroundTargetTick(WalkChain _chain, ref Quaternion _rotationTarget, bool _networkGroundingApplied)
	{
		bool footPlantActive = _chain.footPlantActive;
		bool flag = _chain.idleGroundCaptured && (idleGroundImpulseTimer > 0f || walkWeight <= 0f);
		if (!footPlantActive && !flag)
		{
			return;
		}
		Transform transform = _chain.bones[_chain.bones.Count - 1];
		if (!transform)
		{
			return;
		}
		FindFootSole(_chain);
		if ((!_chain.footToe && !_chain.footHeel) || !RefreshGroundSupportWorld(_chain) || _networkGroundingApplied || _chain.networkGroundingTimer > 0f)
		{
			return;
		}
		if (!GroundSupportMatchesGrounding(_chain, footPlantActive))
		{
			FootSoleGroundTargetRelease(_chain, transform, footPlantActive, ref _rotationTarget);
			return;
		}
		Vector3 vector = FootGroundingTarget(_chain, transform.position);
		Vector3 vector2 = ((_chain.groundSupportWorldNormal.sqrMagnitude > 0.5f) ? _chain.groundSupportWorldNormal.normalized : GroundUp);
		float num = float.MaxValue;
		if ((bool)_chain.footToe)
		{
			Vector3 vector3 = Quaternion.Inverse(transform.rotation) * (_chain.footToe.position - transform.position);
			num = Mathf.Min(num, Vector3.Dot(vector + _rotationTarget * vector3 - _chain.groundSupportWorldPoint, vector2));
		}
		if ((bool)_chain.footHeel)
		{
			Vector3 vector4 = Quaternion.Inverse(transform.rotation) * (_chain.footHeel.position - transform.position);
			num = Mathf.Min(num, Vector3.Dot(vector + _rotationTarget * vector4 - _chain.groundSupportWorldPoint, vector2));
		}
		if (num == float.MaxValue || Mathf.Abs(num) <= 1E-05f)
		{
			return;
		}
		Vector3 vector5 = -vector2 * num;
		Vector3 vector6 = vector + vector5;
		Transform transform2 = _chain.bones[0];
		float num2 = ChainMaxReach(_chain);
		float num3 = num2 + 0.001f;
		if (!transform2 || num2 <= 0f || (vector6 - transform2.position).sqrMagnitude > num3 * num3)
		{
			FootSoleGroundTargetRelease(_chain, transform, footPlantActive, ref _rotationTarget);
			return;
		}
		vector = vector6;
		if (footPlantActive)
		{
			_chain.footPlantPosition = vector;
			if ((bool)_chain.footPlantSupportTransform)
			{
				_chain.footPlantSupportLocalPosition = _chain.footPlantSupportTransform.InverseTransformPoint(vector);
			}
			return;
		}
		_chain.idleGroundPosition = vector;
		if ((bool)_chain.idleGroundSupportTransform)
		{
			_chain.idleGroundSupportLocalPosition = _chain.idleGroundSupportTransform.InverseTransformPoint(vector);
		}
		_chain.idleGroundCaptureWorldPosition += vector5;
	}

	private void FootSoleGroundTargetRelease(WalkChain _chain, Transform _foot, bool _plantGrounding, ref Quaternion _rotationTarget)
	{
		if (_plantGrounding)
		{
			_chain.footPlantReachReleased = true;
			RequestNewFooting(_chain);
		}
		else
		{
			RejectIdleGroundingTarget(_chain, _foot.position, _foot.rotation);
			RequestNewFooting(_chain);
			_chain.poseOverrideTimer = Mathf.Max(_chain.poseOverrideTimer, 0.1f);
		}
		ClearGroundSupport(_chain);
		_rotationTarget = FootVisibleRotation(_chain, _foot);
		int num = _chain.bones.Count - 1;
		if (_chain.lastSolveRightWorld != null && num < _chain.lastSolveRightWorld.Length)
		{
			_chain.lastSolveRightWorld[num] = _rotationTarget * (_chain.bindAxisFix[num] * Vector3.right);
		}
	}

	private bool GroundSupportMatchesGrounding(WalkChain _chain, bool _plantGrounding)
	{
		Collider collider = (_plantGrounding ? _chain.footPlantSupportCollider : _chain.idleGroundSupportCollider);
		Transform transform = (_plantGrounding ? _chain.footPlantSupportTransform : _chain.idleGroundSupportTransform);
		if (!collider && !transform)
		{
			return true;
		}
		if ((bool)collider && collider == _chain.groundSupportCollider)
		{
			return true;
		}
		Collider groundSupportCollider = _chain.groundSupportCollider;
		if ((bool)collider && (bool)groundSupportCollider)
		{
			Rigidbody attachedRigidbody = collider.attachedRigidbody;
			Rigidbody attachedRigidbody2 = groundSupportCollider.attachedRigidbody;
			if ((bool)attachedRigidbody && attachedRigidbody == attachedRigidbody2)
			{
				return true;
			}
		}
		Transform groundSupportTransform = _chain.groundSupportTransform;
		if (!transform || !groundSupportTransform)
		{
			return false;
		}
		if (transform == groundSupportTransform)
		{
			return true;
		}
		if (groundSupportTransform.IsChildOf(transform))
		{
			return true;
		}
		return transform.IsChildOf(groundSupportTransform);
	}

	private void FindFootSole(WalkChain _chain)
	{
		if ((bool)_chain.footToe && (bool)_chain.footHeel)
		{
			return;
		}
		if (_chain.footSoleSearched)
		{
			_chain.footSoleRetryTimer -= Time.deltaTime;
			if (_chain.footSoleRetryTimer > 0f)
			{
				return;
			}
		}
		_chain.footSoleSearched = true;
		_chain.footSoleRetryTimer = 1f;
		if (_chain.bones == null || _chain.bones.Count == 0 || !_chain.bones[0])
		{
			return;
		}
		Transform[] componentsInChildren = _chain.bones[0].GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform in componentsInChildren)
		{
			if (transform.name == "Foot Toe" && !_chain.footToe)
			{
				_chain.footToe = transform;
			}
			if (transform.name == "Foot Heel" && !_chain.footHeel)
			{
				_chain.footHeel = transform;
			}
		}
		if ((footPlant || groundSnap) && (!_chain.footToe || !_chain.footHeel) && !_chain.footSoleWarned)
		{
			_chain.footSoleWarned = true;
			Debug.LogWarning("walk chain '" + _chain.name + "' has no 'Foot Toe' + 'Foot Heel' transforms under '" + _chain.bones[0].name + "', grounding falls back to the foot bone pivot");
		}
	}

	private float FootSoleLift(WalkChain _chain, int _n)
	{
		FindFootSole(_chain);
		if (!_chain.footToe && !_chain.footHeel)
		{
			return 0f;
		}
		Transform transform = _chain.bones[_n - 1];
		if (!transform || _chain.poseRotations == null || _chain.poseRotations.Length < _n)
		{
			return 0f;
		}
		Quaternion quaternion = _chain.poseRotations[_n - 1];
		float result = 0f;
		if ((bool)_chain.footToe)
		{
			result = Mathf.Max(result, (0f - (quaternion * transform.InverseTransformPoint(_chain.footToe.position)).y) * groundUpSign);
		}
		if ((bool)_chain.footHeel)
		{
			result = Mathf.Max(result, (0f - (quaternion * transform.InverseTransformPoint(_chain.footHeel.position)).y) * groundUpSign);
		}
		return result;
	}

	private void FootSoleClearanceTick(WalkChain _chain, Vector3[] _positions, int _n, Quaternion _rotationTarget, float _writeAuthority)
	{
		if ((_writeAuthority < 0.999f && !FootEndpointGrounded(_chain)) || _chain.poseGroundingBlendTimer > 0f || _chain.poseOverrideTimer > 0f || _chain.poseOverrideWeight > 0.0005f || (_chain.footEndpointState == FootEndpointState.Grounded && !GroundSupportMatchesGrounding(_chain, _chain.footPlantActive)))
		{
			return;
		}
		Vector3 vector = _positions[_n - 1];
		FootSoleFloorClamp(_chain, _positions, _n, _rotationTarget);
		Vector3 vector2 = _positions[_n - 1] - vector;
		if (vector2.sqrMagnitude <= 1E-10f)
		{
			return;
		}
		Vector3 vector3 = _positions[0];
		Vector3 vector4 = _positions[_n - 1];
		if (preserveBoneLengths)
		{
			if (_chain.continuityFrame == Time.frameCount)
			{
				_positions[_n - 1] = vector;
				ContinuousLegContact(_chain, _positions, _n, vector4);
			}
			else
			{
				ProjectChainLengths(_chain, _positions, _n, vector3, vector4);
				ConstrainChainBend(_chain, _positions, _n, vector3, vector4);
				_positions[0] = vector3;
				_positions[_n - 1] = vector4;
			}
		}
		if (_chain.footEndpointState != FootEndpointState.Free && _chain.footGroundLockTargetValid)
		{
			_chain.footGroundLockOffset += vector2;
		}
		if (_chain.legFollowReady && _chain.legFollowSprings != null && _chain.legFollowSprings.Length == _n)
		{
			for (int i = 1; i < _n; i++)
			{
				_chain.legFollowSprings[i].lastPosition = _positions[i];
			}
			SpringVector3 springVector = _chain.legFollowSprings[_n - 1];
			Vector3 normalized = vector2.normalized;
			float num = Vector3.Dot(springVector.springVelocity, normalized);
			if (num < 0f)
			{
				springVector.springVelocity -= normalized * num;
			}
		}
	}

	private void ContinuousLegContact(WalkChain _chain, Vector3[] _positions, int _n, Vector3 _foot)
	{
		Vector3 normalized = Vector3.ProjectOnPlane(LoopDirectionToWorld(_chain, JointSteerRotation(_chain) * JointHingeLocalAxis(_chain, 0)), _foot - _positions[0]).normalized;
		if (normalized.sqrMagnitude < 0.5f)
		{
			return;
		}
		Vector3 rhs = ((_chain.groundSupportWorldNormal.sqrMagnitude > 0.5f) ? _chain.groundSupportWorldNormal.normalized : GroundUp);
		WalkChain walkChain = _chain.mirrorSource ?? _chain;
		Vector3[] continuityDirections = _chain.continuityDirections;
		for (int i = 0; i < _n - 1; i++)
		{
			continuityDirections[i] = _positions[i + 1] - _positions[i];
		}
		float num = 360f * Time.deltaTime;
		float num2 = Vector3.SignedAngle(_chain.posePositions[_n - 2] - _chain.posePositions[_n - 3], _chain.posePositions[_n - 1] - _chain.posePositions[_n - 2], normalized);
		for (int j = 0; j < 8; j++)
		{
			float num3 = Vector3.Dot(_foot - _positions[_n - 1], rhs);
			if (num3 <= 0.0001f)
			{
				break;
			}
			float num4 = 0f;
			for (int k = 0; k < _n - 1; k++)
			{
				float num5 = Vector3.Dot(Vector3.Cross(normalized, _positions[_n - 1] - _positions[k]), rhs);
				num4 += num5 * num5;
			}
			if (num4 < 1E-06f)
			{
				break;
			}
			for (int l = 0; l < _n - 1; l++)
			{
				float num6 = Vector3.Dot(Vector3.Cross(normalized, _positions[_n - 1] - _positions[l]), rhs);
				float num7 = num3 * num6 / num4 * 57.29578f;
				float num8 = Vector3.SignedAngle(continuityDirections[0], _positions[1] - _positions[0], normalized);
				if (l > 0)
				{
					float current = Vector3.SignedAngle(continuityDirections[l - 1], continuityDirections[l], normalized);
					float num9 = Vector3.SignedAngle(_positions[l] - _positions[l - 1], _positions[l + 1] - _positions[l], normalized);
					num8 = Mathf.DeltaAngle(current, num9);
					WalkJoint walkJoint = walkChain.joints[l];
					if (walkJoint.limitBend || walkJoint.autoLimitBend)
					{
						float num10 = (walkJoint.limitBend ? walkJoint.bendMin : walkJoint.autoBendMin);
						float num11 = (walkJoint.limitBend ? walkJoint.bendMax : walkJoint.autoBendMax);
						if (l == _n - 2)
						{
							if (num2 < -1f)
							{
								num11 = Mathf.Min(num11, 0f);
							}
							else if (num2 > 1f)
							{
								num10 = Mathf.Max(num10, 0f);
							}
						}
						num7 = Mathf.Clamp(num7, Mathf.Min(0f, num10 - num9), Mathf.Max(0f, num11 - num9));
					}
				}
				num7 = Mathf.Clamp(num8 + num7, 0f - num, num) - num8;
				Quaternion quaternion = Quaternion.AngleAxis(num7, normalized);
				for (int m = l + 1; m < _n; m++)
				{
					_positions[m] = _positions[l] + quaternion * (_positions[m] - _positions[l]);
				}
			}
		}
		Array.Copy(_positions, _chain.continuityPositions, _n);
	}

	private void FootSoleFloorClamp(WalkChain _chain, Vector3[] _positions, int _n, Quaternion _rotationTarget)
	{
		FindFootSole(_chain);
		if ((!_chain.footToe && !_chain.footHeel) || !RefreshGroundSupportWorld(_chain))
		{
			return;
		}
		Vector3 vector = ((_chain.groundSupportWorldNormal.sqrMagnitude > 0.5f) ? _chain.groundSupportWorldNormal.normalized : GroundUp);
		Vector3 vector2 = _chain.groundSupportWorldPoint;
		if (_chain.footEndpointState == FootEndpointState.Approaching || _chain.footPlantStepTimer > 0f || _chain.recoveryStepActive || (!_chain.footPlantActive && (_chain.footPlantCarryWeight > 0f || _chain.footPlantWeight > 0f)))
		{
			GetGroundRay(_positions[0], _positions[_n - 1], out var _origin, out var _direction, out var _distance);
			if (!TryFindGroundHit(_origin, _direction, _distance, GroundSnapCombinedMask(), out var _bestHit))
			{
				return;
			}
			vector2 = _bestHit.point;
			vector = _bestHit.normal;
		}
		Transform transform = _chain.bones[_n - 1];
		if ((bool)transform)
		{
			Quaternion quaternion = Quaternion.Inverse(transform.rotation);
			float num = float.MinValue;
			if ((bool)_chain.footToe)
			{
				num = Mathf.Max(num, 0f - Vector3.Dot(_rotationTarget * (quaternion * (_chain.footToe.position - transform.position)), vector));
			}
			if ((bool)_chain.footHeel)
			{
				num = Mathf.Max(num, 0f - Vector3.Dot(_rotationTarget * (quaternion * (_chain.footHeel.position - transform.position)), vector));
			}
			float num2 = Vector3.Dot(_positions[_n - 1] - vector2, vector);
			if (!(num2 >= num))
			{
				_positions[_n - 1] += vector * (num - num2);
			}
		}
	}

	private void FootRotationLimitTick(WalkChain _chain, Transform _foot, int _n, ref Quaternion _rotationTarget)
	{
		if (!footRotationLimits || !CaptureFootFrame(_chain, _foot, _n))
		{
			return;
		}
		Vector3 vector = ((_chain.groundNormalSmoothed.sqrMagnitude > 0.5f) ? _chain.groundNormalSmoothed : GroundUp);
		Vector3 vector2 = Vector3.ProjectOnPlane(_chain.poseRotations[_n - 1] * _chain.footFrameForwardLocal, vector);
		if (!(vector2.sqrMagnitude < 1E-06f))
		{
			vector2.Normalize();
			Vector3 vector3 = _rotationTarget * _chain.footFrameForwardLocal;
			Vector3 vector4 = _rotationTarget * _chain.footFrameUpLocal;
			Vector3 vector5 = Vector3.ProjectOnPlane(vector3, vector);
			float angle = 0f;
			if (vector5.sqrMagnitude < 1E-06f)
			{
				vector5 = vector2;
			}
			else
			{
				vector5.Normalize();
				angle = Vector3.SignedAngle(vector2, vector5, vector);
			}
			float num = Vector3.SignedAngle(vector5, vector3, Vector3.Cross(vector, vector5).normalized);
			float angle2 = FootRotationSoftLimit(angle, footYawLimit);
			float angle3 = ((num >= 0f) ? FootRotationSoftEdge(num, footPitchDownLimit) : (0f - FootRotationSoftEdge(0f - num, footPitchUpLimit)));
			Vector3 vector6 = Quaternion.AngleAxis(angle2, vector) * vector2;
			Vector3 normalized = Vector3.Cross(vector, vector6).normalized;
			Vector3 vector7 = Quaternion.AngleAxis(angle3, normalized) * vector6;
			Vector3 vector8 = Vector3.ProjectOnPlane(vector, vector7);
			if (vector8.sqrMagnitude < 1E-06f)
			{
				vector8 = Vector3.Cross(vector7, normalized);
			}
			vector8.Normalize();
			Vector3 to = Vector3.ProjectOnPlane(vector4, vector7);
			float angle4 = ((to.sqrMagnitude < 1E-06f) ? 0f : Vector3.SignedAngle(vector8, to, vector7));
			Quaternion quaternion = Quaternion.AngleAxis(FootRotationSoftLimit(angle4, footRollLimit), vector7) * Quaternion.LookRotation(vector7, vector8);
			_rotationTarget = quaternion * _chain.footFrameLocalInverse;
		}
	}

	private bool CaptureFootFrame(WalkChain _chain, Transform _foot, int _n)
	{
		if (_chain.footFrameCaptured)
		{
			return true;
		}
		FindFootSole(_chain);
		if (!_chain.footToe || !_chain.footHeel || _chain.poseRotations == null || _chain.poseRotations.Length < _n)
		{
			return false;
		}
		Vector3 vector = _foot.InverseTransformPoint(_chain.footToe.position) - _foot.InverseTransformPoint(_chain.footHeel.position);
		if (vector.sqrMagnitude < 1E-06f)
		{
			return false;
		}
		vector.Normalize();
		Vector3 vector2 = ((groundUpSign < 0f && (bool)walkSpace) ? walkSpace.up : GroundUp);
		Vector3 vector3 = Quaternion.Inverse(_chain.poseRotations[_n - 1]) * vector2;
		vector3 -= vector * Vector3.Dot(vector3, vector);
		if (vector3.sqrMagnitude < 1E-06f)
		{
			return false;
		}
		vector3.Normalize();
		_chain.footFrameForwardLocal = vector;
		_chain.footFrameUpLocal = vector3;
		_chain.footFrameLocalInverse = Quaternion.Inverse(Quaternion.LookRotation(vector, vector3));
		_chain.footFrameCaptured = true;
		return true;
	}

	private float FootRotationSoftLimit(float _angle, float _limit)
	{
		if (_angle >= 0f)
		{
			return FootRotationSoftEdge(_angle, _limit);
		}
		return 0f - FootRotationSoftEdge(0f - _angle, _limit);
	}

	private float FootRotationSoftEdge(float _angle, float _limit)
	{
		float num = Mathf.Clamp(footRotationSoftZone, 1f, Mathf.Max(1f, _limit));
		float num2 = Mathf.Max(0f, _limit - num);
		if (_angle <= num2)
		{
			return _angle;
		}
		float num3 = _angle - num2;
		return num2 + num * (num3 / (num + num3));
	}

	public void OverrideFootCycleRotation(WalkChain _chain, float _time = 0.1f)
	{
		if (_chain != null)
		{
			_chain.footSwingTimer = Mathf.Max(0f, _time);
		}
	}

	private void FootSwingRotationTick(WalkChain _chain, Transform _foot, int _n, float _chainWeight, ref Quaternion _rotationTarget)
	{
		if (_chain.footSwingTimer <= 0f || _chainWeight <= 0f || groundUpSign < 0f || poseLocomotionWeight > 0f || _chain.poseOverrideTimer > 0f || _chain.poseOverrideWeight > 0f || _chain.recoveryStepActive || _chain.stopSplineCollapseActive || (_chain.footPlantActive && FootEndpointGrounded(_chain)) || !CaptureFootFrame(_chain, _foot, _n) || _chain.splineTargetPositions == null || _chain.splineTargetPositions.Length < _n)
		{
			return;
		}
		Vector3 vector = ((_chain.groundNormalSmoothed.sqrMagnitude > 0.5f) ? _chain.groundNormalSmoothed.normalized : GroundUp);
		Vector3 vector2 = Vector3.ProjectOnPlane(_chain.poseRotations[_n - 1] * _chain.footFrameForwardLocal, vector);
		if (!(vector2.sqrMagnitude < 1E-06f))
		{
			Vector3 normalized = Vector3.Cross(vector, vector2).normalized;
			Vector3 vector3 = Vector3.ProjectOnPlane(_chain.posePositions[_n - 1] - _chain.posePositions[_n - 2], normalized);
			Vector3 to = Vector3.ProjectOnPlane(_chain.splineTargetPositions[_n - 1] - _chain.splineTargetPositions[_n - 2], normalized);
			if (!(vector3.sqrMagnitude < 1E-06f) && !(to.sqrMagnitude < 1E-06f))
			{
				float num = Vector3.SignedAngle(vector3, to, normalized);
				float num2 = Vector3.SignedAngle(vector2, _rotationTarget * _chain.footFrameForwardLocal, normalized);
				num = Mathf.Clamp(num2 + num, -89f, 89f) - num2;
				_rotationTarget = Quaternion.AngleAxis(num, normalized) * _rotationTarget;
			}
		}
	}

	private void FootSoleLevelTick(WalkChain _chain, Transform _foot, Vector3 _footPosition, ref Quaternion _rotationTarget)
	{
		FindFootSole(_chain);
		if (!_chain.footToe || !_chain.footHeel)
		{
			return;
		}
		bool flag = _chain.footSwingTimer > 0f && !FootEndpointGrounded(_chain);
		if (flag)
		{
			_footPosition = FootVisiblePosition(_chain, _foot);
		}
		Quaternion quaternion = Quaternion.Inverse(_foot.rotation);
		Vector3 vector = quaternion * (_chain.footToe.position - _foot.position);
		Vector3 vector2 = quaternion * (_chain.footHeel.position - _foot.position);
		Vector3 vector3 = _footPosition + _rotationTarget * vector;
		Vector3 vector4 = _footPosition + _rotationTarget * vector2;
		Vector3 vector5 = vector3 - vector4;
		if (vector5.sqrMagnitude < 1E-06f)
		{
			return;
		}
		Vector3 vector6 = ((_chain.groundNormalSmoothed.sqrMagnitude > 0.5f) ? _chain.groundNormalSmoothed : GroundUp);
		float num = (flag ? 0f : Mathf.Clamp01(_chain.footPlantWeight));
		if (RefreshGroundSupportWorld(_chain))
		{
			float num2 = Mathf.Min(Vector3.Dot(vector3 - _chain.groundSupportWorldPoint, vector6), Vector3.Dot(vector4 - _chain.groundSupportWorldPoint, vector6));
			float num3 = 1f - Mathf.Clamp01(num2 / Mathf.Max(0.005f, footPlantReleaseHeight * 2f));
			num = Mathf.Max(num, num3);
		}
		float t = 1f - Mathf.Exp((0f - Time.deltaTime) / Mathf.Max(0.01f, footSoleLevelSmoothTime));
		_chain.footLevelWeight = Mathf.Lerp(_chain.footLevelWeight, num, t);
		float footLevelWeight = _chain.footLevelWeight;
		if (!(footLevelWeight <= 0.001f))
		{
			Vector3 toDirection = vector5 - vector6 * Vector3.Dot(vector5, vector6);
			if (!(toDirection.sqrMagnitude < 1E-06f))
			{
				Quaternion quaternion2 = Quaternion.FromToRotation(vector5, toDirection);
				_rotationTarget = Quaternion.Slerp(_rotationTarget, quaternion2 * _rotationTarget, footLevelWeight);
			}
		}
	}

	private float SampleTime(WalkChain _chain)
	{
		return Mathf.Repeat(walkPhase + _chain.phaseOffset, 1f);
	}

	private bool HasJointSpline(WalkChain _source, int _jointIndex)
	{
		if (_source?.joints == null || _jointIndex < 0 || _jointIndex >= _source.joints.Count)
		{
			return false;
		}
		WalkJoint walkJoint = _source.joints[_jointIndex];
		if (walkJoint?.spline != null && walkJoint.spline.controlPoints.Count >= 2)
		{
			return true;
		}
		if (motions == null)
		{
			return false;
		}
		foreach (WalkMotion motion in motions)
		{
			WalkMotionJoint motionJoint = GetMotionJoint(motion, _source, _jointIndex);
			if (motionJoint?.spline != null && motionJoint.spline.controlPoints.Count >= 2)
			{
				return true;
			}
		}
		return false;
	}

	private Vector3 SampleMotionJointRaw(WalkChain _source, int _jointIndex, float _cycleTime, out Vector3 _center)
	{
		_center = Vector3.zero;
		if (_source?.joints == null || _jointIndex < 0 || _jointIndex >= _source.joints.Count)
		{
			return Vector3.zero;
		}
		WalkJoint walkJoint = _source.joints[_jointIndex];
		WalkSpline walkSpline = walkJoint?.spline;
		bool flag = walkSpline != null && walkSpline.controlPoints.Count >= 2;
		if (MotionWeightSum() <= 0.0001f)
		{
			if (!flag)
			{
				return Vector3.zero;
			}
			_center = walkSpline.Center();
			return walkSpline.Sample(_cycleTime + (walkJoint?.curveOffset ?? 0f));
		}
		Vector3 zero = Vector3.zero;
		float num = 0f;
		foreach (WalkMotion motion in motions)
		{
			if (motion != null && !(motion.currentWeight <= 1E-05f))
			{
				WalkMotionJoint motionJoint = GetMotionJoint(motion, _source, _jointIndex);
				WalkSpline walkSpline2 = motionJoint?.spline;
				bool flag2 = walkSpline2 != null && walkSpline2.controlPoints.Count >= 2;
				float num2 = 0f;
				if (motionJoint != null)
				{
					num2 = motionJoint.curveOffset;
				}
				else if (walkJoint != null)
				{
					num2 = walkJoint.curveOffset;
				}
				if (!flag2)
				{
					walkSpline2 = walkSpline;
					flag2 = flag;
				}
				if (flag2)
				{
					float num3 = Mathf.Max(0f, motion.currentWeight);
					zero += walkSpline2.Sample(_cycleTime + num2) * num3;
					_center += walkSpline2.Center() * num3;
					num += num3;
				}
			}
		}
		if (num <= 0.0001f)
		{
			if (!flag)
			{
				return Vector3.zero;
			}
			_center = walkSpline.Center();
			return walkSpline.Sample(_cycleTime + (walkJoint?.curveOffset ?? 0f));
		}
		_center /= num;
		return zero / num;
	}

	internal Vector3 SampleJointLocal(WalkChain _chain, WalkChain _source, int _jointIndex, float _time, Vector3 _mirrorScale)
	{
		Vector3 vector = SampleMotionJointRaw(_source, _jointIndex, _time, out var _center);
		float num = Mathf.Max(0f, walkStrideScale);
		float num2 = Mathf.Min(1f, num);
		float num3 = num * StrideZTrim(_chain);
		if (num2 != 1f)
		{
			vector.x = _center.x + (vector.x - _center.x) * num2;
		}
		if (num3 != 1f)
		{
			vector.z = _center.z + (vector.z - _center.z) * num3;
		}
		if (_chain.mirrorSource != null)
		{
			vector = Vector3.Scale(vector, _mirrorScale) + _chain.sourcePositionOffset;
			_center = Vector3.Scale(_center, _mirrorScale) + _chain.sourcePositionOffset;
		}
		float num4 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_chain.steerWeight));
		float num5 = Mathf.Lerp(walkStepLead, _chain.steerLead, num4);
		if (walkMoveYawActive || num4 > 0.0001f)
		{
			Quaternion quaternion = ChainSteerRotation(_chain);
			Vector3 vector2 = vector - _center;
			if (sidewaysMotionWeightCached > 0.0001f)
			{
				Vector3 vector3 = FootMotionTravelDirection(_source);
				vector3.x *= num2;
				vector3.z *= num3;
				if (_chain.mirrorSource != null)
				{
					vector3 = Vector3.Scale(vector3, _mirrorScale);
				}
				if (vector3.sqrMagnitude > 1E-06f)
				{
					float num6 = Mathf.Atan2(vector3.x, vector3.z) * 57.29578f * (walkMoveYawActive ? 1f : num4);
					vector2 = Quaternion.Euler(0f, 0f - num6, 0f) * vector2;
				}
			}
			vector = _center + quaternion * vector2;
			if (num5 != 0f)
			{
				vector += quaternion * Vector3.forward * (num5 * ((float)_jointIndex / (float)(_chain.bones.Count - 1)));
			}
		}
		return vector;
	}

	private Vector3 FootMotionTravelDirection(WalkChain _source)
	{
		if (Application.isPlaying && _source.footMotionTravelDirectionFrame == Time.frameCount && _source.footMotionTravelDirectionRevision == motionSampleRevision)
		{
			return _source.footMotionTravelDirection;
		}
		_source.footMotionTravelDirectionFrame = Time.frameCount;
		_source.footMotionTravelDirectionRevision = motionSampleRevision;
		_source.footMotionTravelDirection = Vector3.forward;
		int num = _source.bones.Count - 1;
		if (num < 1 || !HasJointSpline(_source, num))
		{
			return _source.footMotionTravelDirection;
		}
		Vector3[] array = FootMotionSamplesGet(_source, num, 2);
		float num2 = float.MaxValue;
		for (int i = 0; i < 64; i += 2)
		{
			num2 = Mathf.Min(num2, array[i].y);
		}
		float num3 = Mathf.Max(0.001f, footPlantHeight / Mathf.Max(0.001f, Mathf.Abs(walkSpace.lossyScale.y)));
		Vector3 zero = Vector3.zero;
		for (int j = 0; j < 64; j += 2)
		{
			int num4 = (j + 2) % 64;
			if (!(array[j].y > num2 + num3) && !(array[num4].y > num2 + num3))
			{
				zero += array[j] - array[num4];
			}
		}
		zero.y = 0f;
		if (zero.sqrMagnitude > 1E-06f)
		{
			_source.footMotionTravelDirection = zero.normalized;
		}
		return _source.footMotionTravelDirection;
	}

	private Quaternion ChainSteerRotation(WalkChain _chain)
	{
		float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_chain.steerWeight));
		float value = (walkMoveYawActive ? Mathf.DeltaAngle(0f, walkMoveYawRotation.eulerAngles.y) : 0f);
		float num = Mathf.Max(maxStepSteerAngle, _chain.steerYawLimit);
		float y = Mathf.Lerp(Mathf.Clamp(value, 0f - num, num), _chain.steerCurrentYaw, t);
		return Quaternion.Euler(0f, y, 0f);
	}

	private void BodyFollowTick(WalkChain _chain, Vector3[] _positions, int _n, float _chainWeight)
	{
		if (bodyFollow <= 0f || _chain.hasAttach || _chain.rootOnSpline || _n < 3)
		{
			return;
		}
		Vector3 vector = (_positions[0] - walkSpace.TransformPoint(_chain.bindRootWalkLocal)) * (bodyFollow * _chainWeight);
		if (!(vector.sqrMagnitude < 1E-07f))
		{
			for (int i = 1; i < _n - 1; i++)
			{
				_positions[i] += vector * (1f - (float)i / (float)(_n - 1));
			}
		}
	}

	private void GroundSnapTick(WalkChain _chain, WalkChain _source, Vector3[] _positions, int _n, float _footLocalY, bool _footOnSpline, Vector3 _mirrorScale, float _chainWeight)
	{
		if (!groundSnap)
		{
			ClearGroundSupport(_chain);
			return;
		}
		float num = 0f;
		int mask = GroundSnapCombinedMask();
		Vector3 footPosition = FootGroundingTarget(_chain, _positions[_n - 1]);
		GetGroundRay(_positions[0], footPosition, out var _origin, out var _direction, out var _distance);
		if (SemiFunc.IsMasterClientOrSingleplayer() || !(_chain.networkGroundingTimer > 0f))
		{
			UpdateStableGroundSupport(_chain, _origin, _positions[0], footPosition, _direction, _distance, mask);
		}
		else
		{
			RefreshGroundSupportWorld(_chain);
		}
		if (_footOnSpline && RefreshGroundSupportWorld(_chain))
		{
			Vector3 vector = _positions[_n - 1];
			float num2 = (_footLocalY - FootLoopGroundY(_chain, _source, _n - 1, _mirrorScale)) * Mathf.Abs(walkSpace.lossyScale.y);
			float num3 = vector.y - num2 * groundUpSign;
			if (GaitGroundingActive(_chain))
			{
				if (_chain.gaitGroundFrame == Time.frameCount - 1)
				{
					_chain.groundSnapOffset -= (num3 - _chain.gaitGroundBaseY) * groundUpSign;
				}
				_chain.gaitGroundBaseY = num3;
				_chain.gaitGroundFrame = Time.frameCount;
			}
			else
			{
				_chain.gaitGroundFrame = -1;
			}
			num = Mathf.Clamp((_chain.groundSupportWorldPoint.y - vector.y) * groundUpSign + num2 + FootSoleLift(_chain, _n), 0f - groundSnapMaxAdjust, groundSnapMaxAdjust);
		}
		float num4 = Mathf.Max(_chainWeight, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(idleGroundWeight)));
		_chain.groundSnapOffset = Mathf.SmoothDamp(_chain.groundSnapOffset, num * num4, ref _chain.groundSnapOffsetVelocity, Mathf.Max(0.01f, groundSnapAdjustSmoothTime), Mathf.Max(0.1f, groundSnapAdjustSpeed), Time.deltaTime);
		if (!(Mathf.Abs(_chain.groundSnapOffset) < 0.0001f))
		{
			for (int i = 1; i < _n; i++)
			{
				_positions[i].y += _chain.groundSnapOffset * ((float)i / (float)(_n - 1)) * groundUpSign;
			}
		}
	}

	private void GroundSupportRefreshTick()
	{
		foreach (WalkChain chain in chains)
		{
			if (chain != null)
			{
				RefreshGroundSupportWorld(chain);
				NetworkRotationCorrectionTick(chain);
				if (chain.networkGroundingTimer > 0f)
				{
					chain.networkGroundingTimer = Mathf.Max(0f, chain.networkGroundingTimer - Time.deltaTime);
				}
			}
		}
	}

	private void GroundNormalTick(WalkChain _chain)
	{
		Vector3 groundNormalSmoothed = GroundUp;
		if (_chain.groundSupportValid && _chain.groundSupportWorldNormal.sqrMagnitude > 0.5f)
		{
			groundNormalSmoothed = _chain.groundSupportWorldNormal;
		}
		if (_chain.groundNormalSmoothed.sqrMagnitude < 0.5f)
		{
			_chain.groundNormalSmoothed = groundNormalSmoothed;
			return;
		}
		float t = 1f - Mathf.Exp((0f - Time.deltaTime) / Mathf.Max(0.01f, footSoleLevelSmoothTime));
		_chain.groundNormalSmoothed = Vector3.Slerp(_chain.groundNormalSmoothed, groundNormalSmoothed, t).normalized;
	}

	private void UpdateStableGroundSupport(WalkChain _chain, Vector3 _rayOrigin, Vector3 _legBase, Vector3 _footPosition, Vector3 _direction, float _distance, int _mask)
	{
		float num = Mathf.Max(0f, Time.deltaTime);
		if (_chain.groundSupportValid)
		{
			_chain.groundSupportAge += num;
		}
		float num2 = ChainTotalLength(_chain) * 1.02f;
		if (TryFindGroundHit(_rayOrigin, _direction, _distance, _mask, out var _bestHit) && _bestHit.distance <= num2)
		{
			if (!_chain.groundSupportValid || !_chain.groundSupportCollider)
			{
				SetGroundSupport(_chain, _bestHit);
				return;
			}
			if (_bestHit.collider == _chain.groundSupportCollider)
			{
				_chain.groundSupportMissTime = 0f;
				ClearGroundCandidate(_chain);
				FollowGroundSupportPoint(_chain, _bestHit, num);
				return;
			}
			_chain.groundSupportMissTime = 0f;
			if (_chain.groundCandidateCollider == _bestHit.collider)
			{
				_chain.groundCandidateTime += num;
			}
			else
			{
				_chain.groundCandidateCollider = _bestHit.collider;
				_chain.groundCandidateTime = 0f;
			}
			_chain.groundCandidateWorldPoint = _bestHit.point;
			_chain.groundCandidateWorldNormal = _bestHit.normal;
			bool num3 = _chain.groundSupportAge >= Mathf.Max(0f, groundSnapContactHoldTime);
			bool flag = _chain.groundCandidateTime >= Mathf.Max(0f, groundSnapSwitchConfirmTime);
			if (num3 & flag)
			{
				SetGroundSupport(_chain, _bestHit);
			}
		}
		else
		{
			ClearGroundCandidate(_chain);
			if (!_chain.groundSupportValid)
			{
				return;
			}
			_chain.groundSupportMissTime += num;
		}
		if (RefreshGroundSupportWorld(_chain))
		{
			Vector3 vector = _footPosition - _chain.groundSupportWorldPoint;
			vector.y = 0f;
			float num4 = ChainTotalLength(_chain) * 1.15f;
			if (_chain.groundSupportMissTime > Mathf.Max(0f, groundSnapMissGraceTime) || vector.sqrMagnitude > groundSnapContactLeash * groundSnapContactLeash || (_legBase - _chain.groundSupportWorldPoint).sqrMagnitude > num4 * num4)
			{
				ClearGroundSupport(_chain);
			}
		}
	}

	private bool TryFindGroundHit(Vector3 _origin, Vector3 _direction, float _distance, int _mask, out RaycastHit _bestHit)
	{
		_bestHit = default;
		float num = float.MaxValue;
		int num2 = Physics.RaycastNonAlloc(_origin, _direction, groundSnapHits, _distance, _mask, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < num2; i++)
		{
			RaycastHit raycastHit = groundSnapHits[i];
			if (!(raycastHit.distance >= num) && ValidGroundCollider(raycastHit.collider) && (!(groundUpSign < 0f) || (!(Vector3.Dot(raycastHit.normal, GroundUp) < 0.98f) && !raycastHit.rigidbody)))
			{
				num = raycastHit.distance;
				_bestHit = raycastHit;
			}
		}
		return num < float.MaxValue;
	}

	private bool ValidGroundCollider(Collider _collider)
	{
		if (!_collider || !_collider.enabled || _collider.isTrigger || !_collider.gameObject.activeInHierarchy)
		{
			return false;
		}
		if (_collider.transform.IsChildOf(base.transform))
		{
			return false;
		}
		if ((bool)walkSpace && _collider.transform.IsChildOf(walkSpace))
		{
			return false;
		}
		if ((bool)GroundEnemyRigidbodyGet(_collider))
		{
			return false;
		}
		return true;
	}

	private void SetGroundSupport(WalkChain _chain, RaycastHit _hit)
	{
		_chain.groundSupportValid = true;
		_chain.groundSupportCollider = _hit.collider;
		_chain.groundSupportTransform = _hit.collider.transform;
		_chain.groundSupportLocalPoint = _chain.groundSupportTransform.InverseTransformPoint(_hit.point);
		_chain.groundSupportLocalNormal = _chain.groundSupportTransform.InverseTransformDirection(_hit.normal).normalized;
		_chain.groundSupportWorldPoint = _hit.point;
		_chain.groundSupportWorldNormal = _hit.normal;
		_chain.groundSupportAge = 0f;
		_chain.groundSupportMissTime = 0f;
		ClearGroundCandidate(_chain);
	}

	private void FollowGroundSupportPoint(WalkChain _chain, RaycastHit _hit, float _deltaTime)
	{
		if ((bool)_chain.groundSupportTransform)
		{
			Vector3 groundSupportLocalPoint = _chain.groundSupportTransform.InverseTransformPoint(_hit.point);
			Vector3 normalized = _chain.groundSupportTransform.InverseTransformDirection(_hit.normal).normalized;
			float t = 1f - Mathf.Exp((0f - Mathf.Max(0.1f, groundSnapSurfaceFollowSpeed)) * _deltaTime);
			_chain.groundSupportLocalPoint = groundSupportLocalPoint;
			_chain.groundSupportLocalNormal = Vector3.Slerp(_chain.groundSupportLocalNormal, normalized, t).normalized;
			RefreshGroundSupportWorld(_chain);
		}
	}

	private bool RefreshGroundSupportWorld(WalkChain _chain)
	{
		if (!_chain.groundSupportValid || !_chain.groundSupportCollider || !_chain.groundSupportTransform || !_chain.groundSupportCollider.enabled || !_chain.groundSupportCollider.gameObject.activeInHierarchy)
		{
			ClearGroundSupport(_chain);
			return false;
		}
		_chain.groundSupportWorldPoint = _chain.groundSupportTransform.TransformPoint(_chain.groundSupportLocalPoint);
		_chain.groundSupportWorldNormal = _chain.groundSupportTransform.TransformDirection(_chain.groundSupportLocalNormal).normalized;
		return true;
	}

	private void ClearGroundCandidate(WalkChain _chain)
	{
		_chain.groundCandidateCollider = null;
		_chain.groundCandidateTime = 0f;
	}

	private void ClearGroundSupport(WalkChain _chain)
	{
		_chain.groundSupportValid = false;
		_chain.groundSupportCollider = null;
		_chain.groundSupportTransform = null;
		_chain.groundSupportAge = 0f;
		_chain.groundSupportMissTime = 0f;
		ClearGroundCandidate(_chain);
	}

	private int GroundSnapCombinedMask()
	{
		int value = groundSnapMask.value;
		if (combinedGroundSnapMaskCached && cachedGroundSnapMaskValue == value)
		{
			return combinedGroundSnapMask;
		}
		cachedGroundSnapMaskValue = value;
		combinedGroundSnapMask = ((value != 0) ? value : groundSnapDefaultMask) | physGrabLayerMask;
		combinedGroundSnapMaskCached = true;
		return combinedGroundSnapMask;
	}

	private bool IsPhysGrabGround(Collider _collider)
	{
		if (!_collider)
		{
			return false;
		}
		return (physGrabLayerMask & (1 << _collider.gameObject.layer)) != 0;
	}

	internal bool TryGetStableGroundContact(int _chainIndex, out Vector3 _point, out Vector3 _normal, out Collider _collider)
	{
		_point = Vector3.zero;
		_normal = Vector3.up;
		_collider = null;
		if (chains == null || _chainIndex < 0 || _chainIndex >= chains.Count)
		{
			return false;
		}
		WalkChain walkChain = chains[_chainIndex];
		if (walkChain == null || (CompactFootingOwnsChain(walkChain) && walkChain.compactFootingState != CompactFootingState.Supported) || !RefreshGroundSupportWorld(walkChain))
		{
			return false;
		}
		if (!ChainFootContactSupported(walkChain))
		{
			return false;
		}
		_point = walkChain.groundSupportWorldPoint;
		_normal = walkChain.groundSupportWorldNormal;
		_collider = walkChain.groundSupportCollider;
		return true;
	}

	internal bool TryGetGroundedPhysGrabContact(int _chainIndex, out Vector3 _point, out Rigidbody _rigidbody, out float _weight)
	{
		_point = Vector3.zero;
		_rigidbody = null;
		_weight = 0f;
		if (chains == null || _chainIndex < 0 || _chainIndex >= chains.Count)
		{
			return false;
		}
		WalkChain walkChain = chains[_chainIndex];
		if (walkChain == null)
		{
			return false;
		}
		Collider collider = null;
		float num = (walkChain.idleGroundCaptured ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(idleGroundWeight)) : 0f);
		if (num > 0.001f && IsPhysGrabGround(walkChain.idleGroundSupportCollider))
		{
			RefreshIdleGroundPose(walkChain);
			_point = walkChain.idleGroundPosition;
			collider = walkChain.idleGroundSupportCollider;
			_weight = num;
		}
		float num2 = (walkChain.footPlantActive ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(walkChain.footPlantWeight)) : 0f);
		if (num2 > _weight && IsPhysGrabGround(walkChain.footPlantSupportCollider))
		{
			RefreshFootPlantSupport(walkChain);
			_point = walkChain.footPlantPosition;
			collider = walkChain.footPlantSupportCollider;
			_weight = num2;
		}
		if (!collider || !collider.enabled || !collider.gameObject.activeInHierarchy || _weight <= 0.001f)
		{
			return false;
		}
		PhysGrabObject physGrabObject = GroundPhysGrabObjectGet(collider);
		if (!physGrabObject || !physGrabObject.rb)
		{
			return false;
		}
		_rigidbody = physGrabObject.rb;
		return true;
	}

	private GroundColliderCache GroundColliderCacheGet(Collider _collider)
	{
		if (!groundColliderCaches.TryGetValue(_collider, out var value))
		{
			value = new GroundColliderCache();
			groundColliderCaches.Add(_collider, value);
		}
		Transform parent = _collider.transform.parent;
		Transform root = _collider.transform.root;
		if (value.parent == parent && value.root == root)
		{
			return value;
		}
		value.parent = parent;
		value.root = root;
		value.enemyRigidbody = null;
		value.physGrabObject = null;
		value.enemyRigidbodyCached = false;
		value.enemyRigidbodyFound = false;
		value.physGrabObjectCached = false;
		value.physGrabObjectFound = false;
		return value;
	}

	private EnemyRigidbody GroundEnemyRigidbodyGet(Collider _collider)
	{
		GroundColliderCache groundColliderCache = GroundColliderCacheGet(_collider);
		if (!groundColliderCache.enemyRigidbodyCached || (groundColliderCache.enemyRigidbodyFound && (!groundColliderCache.enemyRigidbody || !_collider.transform.IsChildOf(groundColliderCache.enemyRigidbody.transform))))
		{
			groundColliderCache.enemyRigidbody = _collider.GetComponentInParent<EnemyRigidbody>();
			groundColliderCache.enemyRigidbodyCached = true;
			groundColliderCache.enemyRigidbodyFound = groundColliderCache.enemyRigidbody;
		}
		return groundColliderCache.enemyRigidbody;
	}

	private PhysGrabObject GroundPhysGrabObjectGet(Collider _collider)
	{
		GroundColliderCache groundColliderCache = GroundColliderCacheGet(_collider);
		if (!groundColliderCache.physGrabObjectCached || (groundColliderCache.physGrabObjectFound && (!groundColliderCache.physGrabObject || !_collider.transform.IsChildOf(groundColliderCache.physGrabObject.transform))))
		{
			groundColliderCache.physGrabObject = _collider.GetComponentInParent<PhysGrabObject>();
			groundColliderCache.physGrabObjectCached = true;
			groundColliderCache.physGrabObjectFound = groundColliderCache.physGrabObject;
		}
		return groundColliderCache.physGrabObject;
	}

	internal bool TryGetLegReachShortfall(int _chainIndex, Vector3 _groundPoint, out Vector3 _legOrigin, out float _maxReach, out float _shortfall)
	{
		_legOrigin = Vector3.zero;
		_maxReach = 0f;
		_shortfall = 0f;
		if (chains == null || _chainIndex < 0 || _chainIndex >= chains.Count)
		{
			return false;
		}
		WalkChain walkChain = chains[_chainIndex];
		if (walkChain == null || walkChain.bones == null || walkChain.bones.Count < 2 || !walkChain.bones[0])
		{
			return false;
		}
		_legOrigin = walkChain.bones[0].position;
		_maxReach = ChainMaxReach(walkChain);
		if (_maxReach <= 0.001f)
		{
			return false;
		}
		_shortfall = Mathf.Max(0f, Vector3.Distance(_legOrigin, _groundPoint) - _maxReach);
		return true;
	}

	internal bool TryGetPlantedLegBodyLiftHeadroom(out float _headroom)
	{
		_headroom = float.MaxValue;
		bool flag = false;
		if (chains == null)
		{
			return false;
		}
		foreach (WalkChain chain in chains)
		{
			if (chain != null && (chain.footPlantActive || !(chain.footPlantWeight <= 0.2f)) && chain.bones != null && chain.bones.Count >= 2 && (bool)chain.bones[0])
			{
				Vector3 vector = chain.bones[0].position - chain.footPlantPosition;
				float magnitude = new Vector2(vector.x, vector.z).magnitude;
				float num = ChainMaxReach(chain);
				if (!(num <= 0.001f))
				{
					float num2 = ((magnitude < num) ? Mathf.Sqrt(Mathf.Max(0f, num * num - magnitude * magnitude)) : 0f);
					float num3 = Mathf.Max(0f, num2 - Mathf.Max(0f, vector.y * groundUpSign));
					_headroom = Mathf.Min(_headroom, num3);
					flag = true;
				}
			}
		}
		if (!flag)
		{
			_headroom = 0f;
		}
		return flag;
	}

	internal bool TryFindFootingBeyondHoof(int _chainIndex, float _extraDistance, out Vector3 _point, out Collider _collider)
	{
		_point = Vector3.zero;
		_collider = null;
		if (!groundSnap || chains == null || _chainIndex < 0 || _chainIndex >= chains.Count)
		{
			return false;
		}
		WalkChain walkChain = chains[_chainIndex];
		if (walkChain == null || walkChain.bones == null || walkChain.bones.Count < 2 || !walkChain.bones[0] || !walkChain.bones[walkChain.bones.Count - 1])
		{
			return false;
		}
		GetGroundRay(walkChain.bones[0].position, walkChain.bones[walkChain.bones.Count - 1].position, out var _origin, out var _direction, out var _distance);
		_distance += Mathf.Max(0f, _extraDistance);
		int mask = GroundSnapCombinedMask();
		if (!TryFindGroundHit(_origin, _direction, _distance, mask, out var _bestHit))
		{
			return false;
		}
		_point = _bestHit.point;
		_collider = _bestHit.collider;
		return true;
	}

	private Vector3[] FootMotionSamplesGet(WalkChain _source, int _footIndex, int _sampleStep = 1)
	{
		if (_source.footMotionSamples == null || _source.footMotionSamples.Length != 64)
		{
			_source.footMotionSamples = new Vector3[64];
			_source.footMotionSamplesFrame = -1;
		}
		if (!Application.isPlaying || _source.footMotionSamplesFrame != Time.frameCount || _source.footMotionSamplesJoint != _footIndex || _source.footMotionSamplesRevision != motionSampleRevision)
		{
			_source.footMotionSamplesFrame = Time.frameCount;
			_source.footMotionSamplesJoint = _footIndex;
			_source.footMotionSamplesRevision = motionSampleRevision;
			_source.footMotionSamplesMask = 0uL;
		}
		ulong num = ((_sampleStep == 2) ? 6148914691236517205uL : ulong.MaxValue);
		if ((_source.footMotionSamplesMask & num) == num)
		{
			return _source.footMotionSamples;
		}
		FootMotionSamplesFill(_source, _footIndex, _sampleStep);
		return _source.footMotionSamples;
	}

	private void FootMotionSamplesFill(WalkChain _source, int _footIndex, int _sampleStep)
	{
		Vector3[] footMotionSamples = _source.footMotionSamples;
		ulong footMotionSamplesMask = _source.footMotionSamplesMask;
		for (int i = 0; i < 64; i += _sampleStep)
		{
			if ((footMotionSamplesMask & (ulong)(1L << i)) == 0L)
			{
				footMotionSamples[i] = Vector3.zero;
			}
		}
		int num;
		object obj;
		if (_source.joints != null && _footIndex >= 0)
		{
			num = ((_footIndex < _source.joints.Count) ? 1 : 0);
			if (num != 0)
			{
				obj = _source.joints[_footIndex];
				goto IL_0067;
			}
		}
		else
		{
			num = 0;
		}
		obj = null;
		goto IL_0067;
		IL_0067:
		WalkJoint walkJoint = (WalkJoint)obj;
		WalkSpline walkSpline = walkJoint?.spline;
		bool flag = walkSpline != null && walkSpline.controlPoints.Count >= 2;
		float num2 = walkJoint?.curveOffset ?? 0f;
		float num3 = 0f;
		if (num != 0 && !(MotionWeightSum() <= 0.0001f))
		{
			foreach (WalkMotion motion in motions)
			{
				if (motion == null || motion.currentWeight <= 1E-05f)
				{
					continue;
				}
				WalkMotionJoint motionJoint = GetMotionJoint(motion, _source, _footIndex);
				WalkSpline walkSpline2 = motionJoint?.spline;
				bool flag2 = walkSpline2 != null && walkSpline2.controlPoints.Count >= 2;
				float offset = motionJoint?.curveOffset ?? num2;
				if (!flag2)
				{
					walkSpline2 = walkSpline;
					flag2 = flag;
				}
				if (!flag2)
				{
					continue;
				}
				float num4 = Mathf.Max(0f, motion.currentWeight);
				Vector3[] array = walkSpline2.SamplesGet(offset, _sampleStep);
				for (int j = 0; j < 64; j += _sampleStep)
				{
					if ((footMotionSamplesMask & (ulong)(1L << j)) == 0L)
					{
						footMotionSamples[j] += array[j] * num4;
					}
				}
				num3 += num4;
			}
		}
		Vector3[] array2 = (((num3 <= 0.0001f) & flag) ? walkSpline.SamplesGet(num2, _sampleStep) : null);
		for (int k = 0; k < 64; k += _sampleStep)
		{
			ulong num5 = (ulong)(1L << k);
			if ((footMotionSamplesMask & num5) == 0L)
			{
				footMotionSamples[k] = ((!(num3 <= 0.0001f)) ? (footMotionSamples[k] / num3) : ((array2 != null) ? array2[k] : Vector3.zero));
				_source.footMotionSamplesMask |= num5;
			}
		}
	}

	private float FootLoopGroundY(WalkChain _chain, WalkChain _source, int _footIndex, Vector3 _mirrorScale)
	{
		if (_chain.footLoopGroundYCached)
		{
			return _chain.footLoopGroundY;
		}
		if (!HasJointSpline(_source, _footIndex))
		{
			return 0f;
		}
		float num = float.MaxValue;
		Vector3[] array = FootMotionSamplesGet(_source, _footIndex, 2);
		for (int i = 0; i < 32; i++)
		{
			Vector3 vector = array[i * 2];
			if (_chain.mirrorSource != null)
			{
				vector = Vector3.Scale(vector, _mirrorScale) + _chain.sourcePositionOffset;
			}
			if (vector.y < num)
			{
				num = vector.y;
			}
		}
		_chain.footLoopGroundY = num;
		_chain.footLoopGroundYCached = true;
		return num;
	}

	private float StrideZTrim(WalkChain _chain)
	{
		if (!strideEqualize || !footPlant)
		{
			return 1f;
		}
		WalkChain obj = ((_chain.mirrorSource != null) ? _chain.mirrorSource : _chain);
		if (!obj.strideZTrimCached)
		{
			CacheStrideTrims();
		}
		return obj.strideZTrim;
	}

	private void CacheStrideTrims()
	{
		float num = 0f;
		int num2 = 0;
		foreach (WalkChain chain in chains)
		{
			if (chain != null && chain.mirrorSource == null)
			{
				chain.effectiveStrideCached = ChainEffectiveStride(chain);
				if (!(chain.effectiveStrideCached <= 0.01f))
				{
					num += chain.effectiveStrideCached;
					num2++;
				}
			}
		}
		float num3 = ((num2 > 0) ? (num / (float)num2) : 0f);
		foreach (WalkChain chain2 in chains)
		{
			if (chain2 != null && chain2.mirrorSource == null)
			{
				float effectiveStrideCached = chain2.effectiveStrideCached;
				chain2.strideZTrim = ((effectiveStrideCached > 0.01f && num3 > 0f) ? (num3 / effectiveStrideCached) : 1f);
				chain2.strideZTrimCached = true;
			}
		}
	}

	private float ChainEffectiveStride(WalkChain _chain)
	{
		if (_chain.bones == null || _chain.bones.Count == 0 || _chain.joints == null)
		{
			return 0f;
		}
		int num = _chain.bones.Count - 1;
		if (num >= _chain.joints.Count)
		{
			return 0f;
		}
		if (!HasJointSpline(_chain, num))
		{
			return 0f;
		}
		Vector3[] array = FootMotionSamplesGet(_chain, num);
		float num2 = float.MaxValue;
		for (int i = 0; i < 64; i++)
		{
			num2 = Mathf.Min(num2, array[i].y);
		}
		float num3 = float.MaxValue;
		float num4 = float.MinValue;
		int num5 = 0;
		for (int j = 0; j < 64; j++)
		{
			Vector3 vector = array[j];
			if (!(vector.y - num2 > footPlantHeight))
			{
				num5++;
				num3 = Mathf.Min(num3, vector.z);
				num4 = Mathf.Max(num4, vector.z);
			}
		}
		if (num5 < 2)
		{
			return 0f;
		}
		return (num4 - num3) / ((float)num5 / 64f);
	}

	internal float FootLiftCycle(WalkChain _chain)
	{
		if (_chain == null || _chain.bones == null || _chain.bones.Count == 0)
		{
			return 0f;
		}
		WalkChain walkChain = ((_chain.mirrorSource != null) ? _chain.mirrorSource : _chain);
		int num = _chain.bones.Count - 1;
		if (walkChain.joints == null || num >= walkChain.joints.Count)
		{
			return 0f;
		}
		if (!HasJointSpline(walkChain, num))
		{
			return 0f;
		}
		Vector3 vector = MirrorScale(_chain);
		float num2 = float.MinValue;
		float t = 0f;
		Vector3[] array = FootMotionSamplesGet(walkChain, num);
		for (int i = 0; i < 64; i++)
		{
			float num3 = (float)i / 64f;
			Vector3 vector2 = array[i];
			if (_chain.mirrorSource != null)
			{
				vector2 = Vector3.Scale(vector2, vector) + _chain.sourcePositionOffset;
			}
			if (!(vector2.y <= num2))
			{
				num2 = vector2.y;
				t = num3;
			}
		}
		return Mathf.Repeat(t, 1f);
	}

	internal float FootLiftHeight(WalkChain _chain)
	{
		if (_chain == null || _chain.bones == null || _chain.bones.Count == 0)
		{
			return 0f;
		}
		WalkChain walkChain = ((_chain.mirrorSource != null) ? _chain.mirrorSource : _chain);
		int num = _chain.bones.Count - 1;
		if (walkChain.joints == null || num >= walkChain.joints.Count)
		{
			return 0f;
		}
		if (!HasJointSpline(walkChain, num))
		{
			return 0f;
		}
		Vector3 vector = MirrorScale(_chain);
		float num2 = float.MinValue;
		float num3 = float.MaxValue;
		Vector3[] array = FootMotionSamplesGet(walkChain, num);
		for (int i = 0; i < 64; i++)
		{
			Vector3 vector2 = array[i];
			if (_chain.mirrorSource != null)
			{
				vector2 = Vector3.Scale(vector2, vector) + _chain.sourcePositionOffset;
			}
			num2 = Mathf.Max(num2, vector2.y);
			num3 = Mathf.Min(num3, vector2.y);
		}
		return Mathf.Max(0f, num2 - num3) * Mathf.Abs(walkSpace.lossyScale.y);
	}

	private bool FootPlantTick(WalkChain _chain, WalkChain _source, Vector3[] _positions, int _n, float _footLocalY, bool _footOnSpline, Vector3 _mirrorScale, float _chainWeight)
	{
		if (NetworkGroundingCorrectionTick(_chain, _positions, _n))
		{
			return true;
		}
		if (!footPlant || !_footOnSpline)
		{
			return false;
		}
		RefreshFootPlantSupport(_chain);
		if (_chain.footPlantActive && GaitGroundingActive(_chain) && GroundingTargetBeyondReach(_chain, _positions[0], _chain.footPlantPosition))
		{
			_chain.footPlantActive = false;
			_chain.footPlantReachReleased = true;
		}
		if (_chain.footPlantActive && GroundingTargetBeyondReach(_chain, _positions[0], _chain.footPlantPosition))
		{
			if (_chainWeight > 0.01f && !_chain.footPlantSuppressed && !_chain.recoveryStepActive && FootPlantStepBegin(_chain, _source, _n, _mirrorScale))
			{
				FootPlantStepTick(_chain, _positions, _n);
				return false;
			}
			RejectFootPlantTarget(_chain, FootVisiblePosition(_chain, _chain.bones[_n - 1]));
		}
		float num = FootLoopGroundY(_chain, _source, _n - 1, _mirrorScale);
		float num2 = (_chain.footClearance = (_footLocalY - num) * Mathf.Abs(walkSpace.lossyScale.y));
		bool flag = _chain.recoveryStepActive && _chain.recoveryStepWeight >= 0.5f;
		bool flag2 = _chainWeight > 0.01f;
		if (_chain.footPlantStepTimer > 0f && !_chain.footPlantSuppressed && !flag)
		{
			FootPlantStepTick(_chain, _positions, _n);
			return false;
		}
		if ((_chain.footPlantSuppressed | flag) || !flag2)
		{
			FootPlantStepReset(_chain);
			_chain.footPlantActive = false;
			_chain.footPlantLateralReleased = false;
			_chain.footPlantReachReleased = false;
			FootPlantWeightTick(_chain, 0f);
			_chain.footPlantCarryWeight = Mathf.MoveTowards(_chain.footPlantCarryWeight, 0f, footPlantBlendSpeed * Time.deltaTime);
			if (_chain.footPlantWeight <= 0f && _chain.footPlantCarryWeight <= 0f)
			{
				_chain.footPlantSupportTransform = null;
				_chain.footPlantSupportCollider = null;
			}
			ApplyFootPlantCorrection(_chain, _positions, _n, _chainWeight);
			return false;
		}
		if (_chain.footPlantLateralReleased && num2 > footPlantReleaseHeight)
		{
			_chain.footPlantLateralReleased = false;
		}
		if (!_chain.footPlantLateralReleased && (_chain.footPlantActive || _chain.footPlantWeight > 0f) && maxFootLateralOffset > 0f && Mathf.Abs(FootLateralOffset(_chain, _chain.footPlantPosition)) > ChainLateralReach(_chain) + 0.001f)
		{
			_chain.footPlantLateralReleased = true;
		}
		FootPlantReachReleaseCheck(_chain, _positions, num2);
		if (_chain.footPlantLateralReleased || _chain.footPlantReachReleased)
		{
			if (_chain.footPlantActive && num2 <= footPlantReleaseHeight && FootPlantStepBegin(_chain, _source, _n, _mirrorScale))
			{
				FootPlantStepTick(_chain, _positions, _n);
				return false;
			}
			_chain.footPlantActive = false;
			FootPlantWeightTick(_chain, 0f);
			FootPlantCarryFade(_chain);
			if (_chain.footPlantWeight <= 0f && _chain.footPlantCarryWeight <= 0f)
			{
				_chain.footPlantSupportTransform = null;
				_chain.footPlantSupportCollider = null;
			}
			ApplyFootPlantCorrection(_chain, _positions, _n, _chainWeight);
			return false;
		}
		float num3 = (_chain.footPlantActive ? Mathf.Max(footPlantHeight, footPlantReleaseHeight) : footPlantHeight);
		bool flag3 = num2 <= num3 && (!groundSnap || RefreshGroundSupportWorld(_chain));
		Vector3 _footTarget = _positions[_n - 1] - Vector3.up * (num2 * groundUpSign);
		if (flag3 && !_chain.footPlantActive && groundSnap)
		{
			flag3 = GroundFootTarget(_chain, _positions[0], ref _footTarget);
		}
		if (flag3 && !_chain.footPlantActive)
		{
			_chain.footingStepRequested = false;
			_chain.footPlantPosition = _footTarget;
			if (RefreshGroundSupportWorld(_chain))
			{
				_chain.footPlantSupportTransform = _chain.groundSupportTransform;
				_chain.footPlantSupportCollider = _chain.groundSupportCollider;
				_chain.footPlantSupportLocalPosition = _chain.footPlantSupportTransform.InverseTransformPoint(_chain.footPlantPosition);
			}
			else
			{
				_chain.footPlantSupportTransform = null;
				_chain.footPlantSupportCollider = null;
			}
		}
		_chain.footPlantActive = flag3;
		FootPlantWeightTick(_chain, flag3 ? 1f : 0f);
		if (flag3)
		{
			_chain.footPlantCarryWeight = 1f;
		}
		else
		{
			FootPlantCarryFade(_chain);
		}
		if (!_chain.footPlantActive && _chain.footPlantWeight <= 0f && _chain.footPlantCarryWeight <= 0f)
		{
			_chain.footPlantSupportTransform = null;
			_chain.footPlantSupportCollider = null;
		}
		ApplyFootPlantCorrection(_chain, _positions, _n, _chainWeight);
		return false;
	}

	private bool FootPlantStepBegin(WalkChain _chain, WalkChain _source, int _n, Vector3 _mirrorScale)
	{
		if (GaitGroundingActive(_chain))
		{
			return false;
		}
		if (_chain.footSwingTimer > 0f && !FootEndpointGrounded(_chain))
		{
			return false;
		}
		float num = FootLoopGroundY(_chain, _source, _n - 1, _mirrorScale);
		float num2 = Mathf.Max(0.001f, footPlantHeight / Mathf.Max(0.001f, Mathf.Abs(walkSpace.lossyScale.y)));
		Vector3 vector = LoopDirectionToWorld(_chain, ChainSteerRotation(_chain) * Vector3.forward);
		if (walkSpeedMultiplier < 0f)
		{
			vector = -vector;
		}
		Vector3 point = _chain.bones[_n - 1].position;
		float num3 = float.MinValue;
		for (int i = 0; i < 32; i++)
		{
			Vector3 local = SampleJointLocal(_chain, _source, _n - 1, (float)i / 32f, _mirrorScale);
			if (!(local.y > num + num2))
			{
				Vector3 vector2 = LoopPointToWorld(_chain, local);
				if (poseLocomotionWeight > 0f)
				{
					vector2 += (_chain.posePositions[_n - 1] - _chain.poseReferencePositions[_n - 1]) * poseLocomotionWeight;
				}
				float num4 = Vector3.Dot(vector2 - _chain.bones[0].position, vector);
				if (!(num4 <= num3))
				{
					num3 = num4;
					point = vector2;
				}
			}
		}
		if (num3 == float.MinValue)
		{
			return false;
		}
		point = ClampFootLateralPoint(_chain, point);
		if (!GroundFootTarget(_chain, _chain.posePositions[0], ref point))
		{
			return false;
		}
		float num5 = Mathf.Abs(defaultCyclesPerSecond * walkSpeedMultiplier * BlendedMotionPlaybackSpeed());
		_chain.footPlantStepTime = Mathf.Clamp(footPlantCarryPhase / Mathf.Max(0.1f, num5), 0.08f, Mathf.Max(0.08f, footPlantCarryMaxTime));
		_chain.footPlantStepTimer = _chain.footPlantStepTime;
		_chain.idleGroundCaptured = false;
		_chain.idleGroundSupportTransform = null;
		_chain.idleGroundSupportCollider = null;
		_chain.footPlantStepStartWorld = FootVisiblePosition(_chain, _chain.bones[_n - 1]);
		_chain.footPlantStepTargetWorld = point;
		_chain.footPlantStepLiftHeight = Mathf.Max(0.06f, Mathf.Max(FootLiftHeight(_chain) * 0.6f, Mathf.Abs(point.y - _chain.footPlantStepStartWorld.y) * 0.35f));
		_chain.footPlantStepSupportTransform = _chain.groundSupportTransform;
		_chain.footPlantStepSupportCollider = _chain.groundSupportCollider;
		_chain.footPlantStepSupportLocalPosition = (_chain.footPlantStepSupportTransform ? _chain.footPlantStepSupportTransform.InverseTransformPoint(point) : Vector3.zero);
		_chain.footPlantActive = false;
		_chain.footPlantWeight = 0f;
		_chain.footPlantWeightVelocity = 0f;
		_chain.footPlantCarryWeight = 0f;
		_chain.footEndpointState = FootEndpointState.Free;
		_chain.footGroundLockTargetValid = false;
		return true;
	}

	private void FootPlantStepTick(WalkChain _chain, Vector3[] _positions, int _n)
	{
		if ((bool)_chain.footPlantStepSupportTransform)
		{
			_chain.footPlantStepTargetWorld = _chain.footPlantStepSupportTransform.TransformPoint(_chain.footPlantStepSupportLocalPosition);
		}
		_chain.footPlantStepTimer = Mathf.Max(0f, _chain.footPlantStepTimer - Time.deltaTime);
		float num = Mathf.SmoothStep(0f, 1f, 1f - _chain.footPlantStepTimer / Mathf.Max(0.01f, _chain.footPlantStepTime));
		Vector3 vector = Vector3.Lerp(_chain.footPlantStepStartWorld, _chain.footPlantStepTargetWorld, num);
		vector.y += Mathf.Sin(num * MathF.PI) * _chain.footPlantStepLiftHeight * groundUpSign;
		Vector3 vector2 = vector - _positions[_n - 1];
		for (int i = 1; i < _n; i++)
		{
			_positions[i] += vector2 * Mathf.Pow((float)i / (float)(_n - 1), footPlantChainFalloff);
		}
		if (!(_chain.footPlantStepTimer > 0f))
		{
			Vector3 _footTarget = _chain.footPlantStepTargetWorld;
			if (!GroundFootTarget(_chain, _positions[0], ref _footTarget) || (_footTarget - _chain.footPlantStepTargetWorld).sqrMagnitude > footPlantReleaseHeight * footPlantReleaseHeight)
			{
				FootPlantStepReset(_chain);
				RejectFootPlantTarget(_chain, FootVisiblePosition(_chain, _chain.bones[_n - 1]));
				_chain.footPlantWeight = 1f;
				_chain.footPlantWeightVelocity = 0f;
				_chain.footPlantCarryWeight = 1f;
				ApplyFootPlantCorrection(_chain, _positions, _n, walkWeight * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_chain.motionWeight)));
				return;
			}
			_chain.footPlantPosition = _chain.footPlantStepTargetWorld;
			_chain.footPlantActive = true;
			_chain.footPlantWeight = 1f;
			_chain.footPlantWeightVelocity = 0f;
			_chain.footPlantCarryWeight = 1f;
			_chain.footPlantLateralReleased = false;
			_chain.footPlantReachReleased = false;
			_chain.footPlantOverReachTime = 0f;
			_chain.footPlantSupportTransform = _chain.groundSupportTransform;
			_chain.footPlantSupportCollider = _chain.groundSupportCollider;
			_chain.footPlantSupportLocalPosition = (_chain.footPlantSupportTransform ? _chain.footPlantSupportTransform.InverseTransformPoint(_chain.footPlantPosition) : Vector3.zero);
			FootPlantStepReset(_chain);
		}
	}

	private void FootPlantStepReset(WalkChain _chain)
	{
		_chain.footPlantStepTimer = 0f;
		_chain.footPlantStepSupportTransform = null;
		_chain.footPlantStepSupportCollider = null;
	}

	private void FootPlantWeightTick(WalkChain _chain, float _target)
	{
		_chain.footPlantWeight = Mathf.SmoothDamp(_chain.footPlantWeight, Mathf.Clamp01(_target), ref _chain.footPlantWeightVelocity, Mathf.Max(0.01f, footPlantBlendSmoothTime), Mathf.Max(0.1f, footPlantBlendSpeed), Time.deltaTime);
		if (!(Mathf.Abs(_chain.footPlantWeight - _target) > 0.0005f) && !(Mathf.Abs(_chain.footPlantWeightVelocity) > 0.01f))
		{
			_chain.footPlantWeight = Mathf.Clamp01(_target);
			_chain.footPlantWeightVelocity = 0f;
		}
	}

	private void RefreshFootPlantSupport(WalkChain _chain)
	{
		if ((bool)_chain.footPlantSupportTransform)
		{
			_chain.footPlantPosition = _chain.footPlantSupportTransform.TransformPoint(_chain.footPlantSupportLocalPosition);
		}
	}

	private void FootPlantReachReleaseCheck(WalkChain _chain, Vector3[] _positions, float _clearance)
	{
		if (_chain.footPlantReachReleased)
		{
			_chain.footPlantOverReachTime = 0f;
			if (_clearance > footPlantReleaseHeight)
			{
				_chain.footPlantReachReleased = false;
			}
			return;
		}
		if (!_chain.footPlantActive || _chain.lenBind == null)
		{
			_chain.footPlantOverReachTime = 0f;
			return;
		}
		float num = Vector3.Distance(_chain.footPlantPosition, _positions[0]);
		if (num > ChainMaxReach(_chain) + 0.03f)
		{
			_chain.footPlantOverReachTime += Time.deltaTime;
			if (_chain.footPlantOverReachTime >= 0.12f)
			{
				_chain.footPlantReachReleased = true;
			}
			return;
		}
		_chain.footPlantOverReachTime = 0f;
		Vector3 vector = LoopDirectionToWorld(_chain, ChainSteerRotation(_chain) * Vector3.forward);
		if (walkSpeedMultiplier < 0f)
		{
			vector = -vector;
		}
		if (!(Vector3.Dot(_chain.footPlantPosition - _positions[0], vector) >= 0f) && num > ChainMaxReach(_chain) * footPlantReachRelease)
		{
			_chain.footPlantReachReleased = true;
		}
	}

	private void FootPlantCarryFade(WalkChain _chain)
	{
		float maxDelta = Mathf.Max(Mathf.Abs(walkPhaseDelta) / Mathf.Max(0.02f, footPlantCarryPhase), Time.deltaTime / Mathf.Max(0.05f, footPlantCarryMaxTime));
		_chain.footPlantCarryWeight = Mathf.MoveTowards(_chain.footPlantCarryWeight, 0f, maxDelta);
	}

	private void ApplyFootPlantCorrection(WalkChain _chain, Vector3[] _positions, int _n, float _chainWeight)
	{
		if (_chain.footPlantWeight <= 0f && _chain.footPlantCarryWeight <= 0f)
		{
			return;
		}
		if (!_chain.footPlantActive && _chain.footEndpointState == FootEndpointState.Approaching && _chain.footGroundLockTargetValid && _chain.footGroundLockPlant)
		{
			Vector3 vector = FootVisiblePosition(_chain, _chain.bones[_n - 1]);
			Transform footPlantSupportTransform = _chain.footPlantSupportTransform;
			if ((bool)footPlantSupportTransform && footPlantSupportTransform == _chain.footGroundLockSupportTransform)
			{
				Quaternion quaternion = footPlantSupportTransform.rotation * Quaternion.Inverse(_chain.footGroundLockSupportRotation);
				vector = footPlantSupportTransform.TransformPoint(_chain.footGroundLockSupportLocalPosition) + quaternion * (vector - _chain.footGroundLockTarget);
			}
			_chain.footPlantPosition = vector;
			if ((bool)footPlantSupportTransform)
			{
				_chain.footPlantSupportLocalPosition = footPlantSupportTransform.InverseTransformPoint(vector);
			}
		}
		Vector3 footPlantPosition = _chain.footPlantPosition;
		float num = Mathf.Clamp01(_chain.footPlantWeight);
		Vector3 vector2 = footPlantPosition - _positions[_n - 1];
		float num2 = (_chain.footPlantActive ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_chain.footPlantCarryWeight)));
		float num3 = Mathf.Max(num, num2);
		float num4 = (_chain.footPlantActive ? num : (num * num));
		Vector3 vector3 = new Vector3(vector2.x * num3, vector2.y * num4, vector2.z * num3) * _chainWeight;
		if (!(vector3.sqrMagnitude <= 1E-07f))
		{
			for (int i = 1; i < _n; i++)
			{
				float num5 = Mathf.Pow((float)i / (float)(_n - 1), footPlantChainFalloff);
				_positions[i] += vector3 * num5;
			}
		}
	}

	private bool FootEndpointGrounded(WalkChain _chain)
	{
		if (_chain != null)
		{
			return _chain.footEndpointState == FootEndpointState.Grounded;
		}
		return false;
	}

	private Vector3 FootVisiblePosition(WalkChain _chain, Transform _foot)
	{
		if (_chain.appliedFootFrame >= 0 && _chain.appliedFootFrame >= Time.frameCount - 1)
		{
			return _chain.appliedFootPosition;
		}
		if (!_foot)
		{
			return Vector3.zero;
		}
		return _foot.position;
	}

	private Quaternion FootVisibleRotation(WalkChain _chain, Transform _foot)
	{
		if (_chain.appliedFootFrame >= 0 && _chain.appliedFootFrame >= Time.frameCount - 1)
		{
			return _chain.appliedFootRotation;
		}
		if (!_foot)
		{
			return Quaternion.identity;
		}
		return _foot.rotation;
	}

	private void FootEndpointStateTick(WalkChain _chain, Vector3[] _positions, int _n)
	{
		if (_chain == null || _positions == null || _n < 2 || _positions.Length < _n || _chain.bones == null || _chain.bones.Count < _n)
		{
			if (_chain != null)
			{
				_chain.footEndpointState = FootEndpointState.Free;
				_chain.footGroundLockTargetValid = false;
				_chain.landingGroundApproachTimer = 0f;
				_chain.landingGroundApproachSpeed = 0f;
			}
			return;
		}
		if (_chain.idleGroundCaptured && idleGroundWeight > 0f)
		{
			RefreshIdleGroundPose(_chain);
		}
		bool footPlantActive = _chain.footPlantActive;
		bool flag = _chain.idleGroundCaptured && (idleGroundImpulseTimer > 0f || walkWeight <= 0f);
		if (!footPlantActive && !flag)
		{
			_chain.footEndpointState = FootEndpointState.Free;
			_chain.footGroundLockTargetValid = false;
			_chain.landingGroundApproachTimer = 0f;
			_chain.landingGroundApproachSpeed = 0f;
			return;
		}
		Vector3 vector = (footPlantActive ? _chain.footPlantPosition : _chain.idleGroundPosition);
		Transform transform = (footPlantActive ? _chain.footPlantSupportTransform : _chain.idleGroundSupportTransform);
		Transform transform2 = _chain.bones[_n - 1];
		if (!transform2)
		{
			return;
		}
		Vector3 vector2 = FootVisiblePosition(_chain, transform2);
		float num = Mathf.Max(0.001f, footGroundLockDistance);
		float num2 = num / Mathf.Max(0.01f, footGroundLockEaseTime);
		bool flag2 = !_chain.footGroundLockTargetValid || _chain.footGroundLockPlant != footPlantActive || _chain.footGroundLockSupportTransform != transform;
		int num3;
		Vector3 vector3;
		if (_chain.footGroundLockTargetValid)
		{
			num3 = ((_chain.footGroundLockSupportTransform == transform) ? 1 : 0);
			if (num3 != 0 && (bool)transform)
			{
				vector3 = transform.TransformPoint(_chain.footGroundLockSupportLocalPosition);
				goto IL_0190;
			}
		}
		else
		{
			num3 = 0;
		}
		vector3 = _chain.footGroundLockTarget;
		goto IL_0190;
		IL_0190:
		Vector3 vector4 = vector3;
		bool flag3 = (vector - vector4).sqrMagnitude > 1E-06f;
		bool flag4 = (flag2 | flag3) || _chain.footEndpointState == FootEndpointState.Free;
		FootEndpointState footEndpointState = _chain.footEndpointState;
		if (num3 != 0 && (bool)transform && footEndpointState == FootEndpointState.Grounded)
		{
			vector2 = vector4 + transform.rotation * Quaternion.Inverse(_chain.footGroundLockSupportRotation) * (vector2 - _chain.footGroundLockTarget);
		}
		if (flag4)
		{
			if (!_chain.footGroundLockTargetValid || footEndpointState == FootEndpointState.Free)
			{
				_chain.footGroundLockVelocity = Vector3.zero;
			}
			_chain.footGroundLockOffset = vector2 - vector;
			_chain.footEndpointState = ((!(_chain.footGroundLockOffset.sqrMagnitude <= num * num)) ? FootEndpointState.Approaching : FootEndpointState.Grounded);
		}
		else if ((bool)transform)
		{
			Quaternion quaternion = transform.rotation * Quaternion.Inverse(_chain.footGroundLockSupportRotation);
			_chain.footGroundLockOffset = quaternion * _chain.footGroundLockOffset;
			_chain.footGroundLockVelocity = quaternion * _chain.footGroundLockVelocity;
		}
		_chain.footGroundLockTarget = vector;
		_chain.footGroundLockTargetValid = true;
		_chain.footGroundLockPlant = footPlantActive;
		_chain.footGroundLockSupportTransform = transform;
		_chain.footGroundLockSupportLocalPosition = (transform ? transform.InverseTransformPoint(vector) : vector);
		_chain.footGroundLockSupportRotation = (transform ? transform.rotation : Quaternion.identity);
		num2 = Mathf.Max(num2, (_chain.landingGroundApproachTimer > 0f) ? _chain.landingGroundApproachSpeed : groundSnapAdjustSpeed);
		if (Time.deltaTime > 0f && (_chain.footGroundLockOffset.sqrMagnitude > 0f || _chain.footGroundLockVelocity.sqrMagnitude > 0f))
		{
			_chain.footGroundLockOffset = Vector3.SmoothDamp(_chain.footGroundLockOffset, Vector3.zero, ref _chain.footGroundLockVelocity, Mathf.Max(0.01f, footGroundLockEaseTime), num2, Time.deltaTime);
			if (_chain.footGroundLockOffset.sqrMagnitude <= 1E-10f && _chain.footGroundLockVelocity.sqrMagnitude <= 0.0001f)
			{
				_chain.footGroundLockOffset = Vector3.zero;
				_chain.footGroundLockVelocity = Vector3.zero;
			}
		}
		_positions[_n - 1] = vector + _chain.footGroundLockOffset;
		if (_chain.footGroundLockOffset.sqrMagnitude <= num * num)
		{
			_chain.footEndpointState = FootEndpointState.Grounded;
			_chain.landingGroundApproachTimer = 0f;
			_chain.landingGroundApproachSpeed = 0f;
		}
		if (_chain.footEndpointState == FootEndpointState.Grounded && (flag4 || footEndpointState != FootEndpointState.Grounded))
		{
			ReseedGroundedChainDynamics(_chain);
		}
	}

	private void ReseedGroundedChainDynamics(WalkChain _chain)
	{
		if (_chain.legFollowSprings != null && _chain.legFollowSprings.Length != 0)
		{
			SpringVector3 springVector = _chain.legFollowSprings[_chain.legFollowSprings.Length - 1];
			if (springVector != null)
			{
				springVector.lastPosition = _chain.footGroundLockTarget + _chain.footGroundLockOffset;
				springVector.springVelocity = Vector3.zero;
			}
		}
	}

	private float FootLateralOffset(WalkChain _chain, Vector3 _point)
	{
		if (_chain.posePositions == null || _chain.posePositions.Length == 0)
		{
			return 0f;
		}
		Vector3 vector = LoopDirectionToWorld(_chain, Vector3.right);
		if (vector.sqrMagnitude < 1E-06f)
		{
			return 0f;
		}
		return Vector3.Dot(_point - _chain.posePositions[_chain.posePositions.Length - 1], vector.normalized);
	}

	private Vector3 ClampFootLateralPoint(WalkChain _chain, Vector3 _point)
	{
		if (maxFootLateralOffset <= 0f)
		{
			return _point;
		}
		Vector3 vector = LoopDirectionToWorld(_chain, Vector3.right);
		if (vector.sqrMagnitude < 1E-06f)
		{
			return _point;
		}
		vector.Normalize();
		float num = FootLateralOffset(_chain, _point);
		float num2 = SoftLateralLimit(num, ChainLateralReach(_chain));
		return _point - vector * (num - num2);
	}

	private void SolveRigidChain(WalkChain _chain, Vector3[] _positions, int _n, Vector3 _root, Vector3 _target)
	{
		if (_n < 2 || _chain.lenBind == null || _chain.lenBind.Length < _n)
		{
			return;
		}
		float num = ChainTotalLength(_chain);
		Vector3 vector = _target - _root;
		if (vector.sqrMagnitude >= num * num)
		{
			Vector3 vector2 = ((vector.sqrMagnitude > 1E-06f) ? vector.normalized : Vector3.down);
			_positions[0] = _root;
			for (int i = 1; i < _n; i++)
			{
				_positions[i] = _positions[i - 1] + vector2 * _chain.lenBind[i - 1];
			}
			return;
		}
		float num2 = Mathf.Max(0.0001f, num * 0.0001f);
		float num3 = num2 * num2;
		for (int j = 0; j < lengthSolveIterations; j++)
		{
			_positions[_n - 1] = _target;
			for (int num4 = _n - 2; num4 >= 0; num4--)
			{
				Vector3 vector3 = _positions[num4] - _positions[num4 + 1];
				if (vector3.sqrMagnitude < 1E-06f)
				{
					vector3 = _chain.bones[num4].position - _chain.bones[num4 + 1].position;
				}
				if (vector3.sqrMagnitude < 1E-06f)
				{
					vector3 = Vector3.up;
				}
				_positions[num4] = _positions[num4 + 1] + vector3.normalized * _chain.lenBind[num4];
			}
			_positions[0] = _root;
			for (int k = 1; k < _n; k++)
			{
				Vector3 vector4 = _positions[k] - _positions[k - 1];
				if (vector4.sqrMagnitude < 1E-06f)
				{
					vector4 = _chain.bones[k].position - _chain.bones[k - 1].position;
				}
				if (vector4.sqrMagnitude < 1E-06f)
				{
					vector4 = Vector3.down;
				}
				_positions[k] = _positions[k - 1] + vector4.normalized * _chain.lenBind[k - 1];
			}
			if ((_positions[_n - 1] - _target).sqrMagnitude <= num3)
			{
				break;
			}
		}
	}

	private void ResetFootPlants(bool _preserveSteps = false)
	{
		foreach (WalkChain chain in chains)
		{
			if (chain != null && (!_preserveSteps || !(chain.footPlantStepTimer > 0f)))
			{
				FootPlantStepReset(chain);
				FootGroundRotationReset(chain);
				chain.footPlantStepBlend = 0f;
				chain.footPlantActive = false;
				chain.footPlantWeight = 0f;
				if (!chain.idleGroundCaptured || idleGroundWeight <= 0f)
				{
					chain.footEndpointState = FootEndpointState.Free;
				}
				chain.footPlantWeightVelocity = 0f;
				chain.footPlantCarryWeight = 0f;
				chain.footPlantLateralReleased = false;
				chain.footPlantReachReleased = false;
				chain.footPlantSupportTransform = null;
				chain.footPlantSupportCollider = null;
				chain.footLevelWeight = 0f;
				chain.footClearance = 0f;
				chain.actualFootClearance = 0f;
				chain.splineAuthority = 0f;
			}
		}
	}

	private void ResetSolveAxes()
	{
		foreach (WalkChain chain in chains)
		{
			if (chain != null && chain.bindCaptured)
			{
				ResetChainSolveState(chain);
			}
		}
	}

	private Vector3 MirrorScale(WalkChain _chain)
	{
		if (_chain.mirrorSource == null)
		{
			return Vector3.one;
		}
		Vector3 result = Vector3.one;
		if (_chain.mirrorAxis == MirrorAxis.X)
		{
			result = new Vector3(-1f, 1f, 1f);
		}
		else if (_chain.mirrorAxis == MirrorAxis.Y)
		{
			result = new Vector3(1f, -1f, 1f);
		}
		else if (_chain.mirrorAxis == MirrorAxis.Z)
		{
			result = new Vector3(1f, 1f, -1f);
		}
		return result;
	}

	private Vector3 ChainPoseRightReference(WalkChain _chain, int _boneIndex, Vector3 _direction)
	{
		if (_chain.poseRotations != null && _chain.bindAxisFix != null && _boneIndex >= 0 && _boneIndex < _chain.poseRotations.Length && _boneIndex < _chain.bindAxisFix.Length)
		{
			Quaternion quaternion = _chain.poseRotations[_boneIndex] * _chain.bindAxisFix[_boneIndex];
			Vector3 vector = quaternion * Vector3.right;
			Vector3 fromDirection = quaternion * Vector3.forward;
			if (_direction.sqrMagnitude > 1E-06f && fromDirection.sqrMagnitude > 1E-06f)
			{
				vector = Quaternion.FromToRotation(fromDirection, _direction.normalized) * vector;
			}
			if (vector.sqrMagnitude > 1E-06f)
			{
				return vector;
			}
		}
		return LoopDirectionToWorld(_chain, _chain.bindRightWalkSpace[_boneIndex]);
	}

	private Quaternion ApplySoftRollLimit(WalkChain _chain, WalkChain _source, int _boneIndex, Vector3 _direction, Quaternion _worldRotation)
	{
		if (_source?.joints == null || _boneIndex < 0 || _boneIndex >= _source.joints.Count || _chain.bindAxisFix == null || _boneIndex >= _chain.bindAxisFix.Length || _direction.sqrMagnitude <= 1E-06f)
		{
			return _worldRotation;
		}
		WalkJoint walkJoint = _source.joints[_boneIndex];
		if (walkJoint == null)
		{
			return _worldRotation;
		}
		float num;
		float num2;
		if (walkJoint.limitRoll)
		{
			num = Mathf.Min(walkJoint.rollMin, walkJoint.rollMax);
			num2 = Mathf.Max(walkJoint.rollMin, walkJoint.rollMax);
		}
		else
		{
			if (!autoRollLimits)
			{
				return _worldRotation;
			}
			float t = ((_chain.bones.Count > 2) ? Mathf.Clamp01((float)_boneIndex / (float)(_chain.bones.Count - 2)) : 1f);
			float num3 = Mathf.Lerp(Mathf.Max(0f, autoRollRootLimit), Mathf.Max(0f, autoRollLowerLimit), t);
			num = 0f - num3;
			num2 = num3;
		}
		Vector3 normalized = _direction.normalized;
		Vector3 vector = Vector3.ProjectOnPlane(ChainPoseRightReference(_chain, _boneIndex, _direction), normalized);
		Vector3 to = Vector3.ProjectOnPlane(_worldRotation * (_chain.bindAxisFix[_boneIndex] * Vector3.right), normalized);
		if (vector.sqrMagnitude <= 1E-06f || to.sqrMagnitude <= 1E-06f)
		{
			return _worldRotation;
		}
		float num4 = Vector3.SignedAngle(vector, to, normalized);
		if (num4 >= num && num4 <= num2)
		{
			return _worldRotation;
		}
		float num5 = ((num4 < num) ? num : num2);
		float num6 = ((num4 < num) ? (-1f) : 1f);
		float num7 = Mathf.Abs(num4 - num5);
		float num8 = Mathf.Max(1f, softRollLimitMaxOvertravel);
		float num9 = num8 * (num7 / (num8 + num7));
		float num10 = Mathf.Lerp(Mathf.Min(num7, num8), num9, Mathf.Clamp01(softRollLimitDamping));
		float target = num5 + num6 * num10;
		return Quaternion.AngleAxis(Mathf.DeltaAngle(num4, target), normalized) * _worldRotation;
	}

	private Quaternion LimitSolvedBoneTwist(WalkChain _chain, int _boneIndex, Vector3 _direction, Quaternion _worldRotation, Vector3 _previousRight)
	{
		if (_direction.sqrMagnitude <= 1E-06f)
		{
			return _worldRotation;
		}
		Vector3 normalized = _direction.normalized;
		Vector3 vector = Vector3.ProjectOnPlane(_worldRotation * (_chain.bindAxisFix[_boneIndex] * Vector3.right), normalized);
		Vector3 vector2 = Vector3.ProjectOnPlane(_previousRight, normalized);
		if (vector.sqrMagnitude <= 1E-06f)
		{
			vector = vector2;
		}
		if (vector.sqrMagnitude <= 1E-06f)
		{
			vector = Vector3.Cross(normalized, Vector3.up);
		}
		if (vector.sqrMagnitude <= 1E-06f)
		{
			vector = Vector3.Cross(normalized, Vector3.forward);
		}
		vector.Normalize();
		if (vector2.sqrMagnitude > 1E-06f)
		{
			vector2.Normalize();
			float value = Vector3.SignedAngle(vector2, vector, normalized);
			float num = Mathf.Max(0f, softRollLimitReturnSpeed * Time.deltaTime);
			vector = Quaternion.AngleAxis(Mathf.Clamp(value, 0f - num, num), normalized) * vector2;
		}
		return Quaternion.LookRotation(normalized, Vector3.Cross(normalized, vector).normalized) * Quaternion.Inverse(_chain.bindAxisFix[_boneIndex]);
	}

	private Quaternion LookRotationStable(Vector3 _forward, Vector3 _rightRef, ref Vector3 _lastRight)
	{
		Vector3 normalized = _forward.normalized;
		Vector3 vector = Vector3.ProjectOnPlane(_rightRef, normalized);
		Vector3 vector2 = Vector3.ProjectOnPlane(_lastRight, normalized);
		bool num = vector.sqrMagnitude > 2.5E-05f;
		bool flag = vector2.sqrMagnitude > 1E-06f;
		Vector3 vector3;
		if (num)
		{
			vector3 = vector.normalized;
			if (flag)
			{
				vector2.Normalize();
				float value = Vector3.SignedAngle(vector2, vector3, normalized);
				float num2 = Mathf.Max(0f, softRollLimitReturnSpeed * Time.deltaTime);
				vector3 = Quaternion.AngleAxis(Mathf.Clamp(value, 0f - num2, num2), normalized) * vector2;
			}
		}
		else if (flag)
		{
			vector3 = vector2.normalized;
		}
		else
		{
			vector3 = Vector3.ProjectOnPlane(walkSpace.right, normalized);
			if (vector3.sqrMagnitude < 1E-06f)
			{
				vector3 = Vector3.ProjectOnPlane(walkSpace.forward, normalized);
			}
			if (vector3.sqrMagnitude < 1E-06f)
			{
				vector3 = Vector3.Cross(normalized, Vector3.up);
			}
			if (vector3.sqrMagnitude < 1E-06f)
			{
				vector3 = Vector3.Cross(normalized, Vector3.forward);
			}
			vector3.Normalize();
		}
		_lastRight = vector3;
		return Quaternion.LookRotation(normalized, Vector3.Cross(normalized, vector3).normalized);
	}

	private void SetSpringRotationTarget(Transform _bone, Quaternion _rotation, bool _instant = false)
	{
		if ((bool)poseAnimator)
		{
			poseAnimator.OverrideBoneWorldRotationTarget(_bone, _rotation, _instant);
		}
	}

	internal void ApplyNetworkPhaseSnapshot(float _phase, float _phaseSpeed, float _age)
	{
		networkPhaseSpeed = Mathf.Clamp(_phaseSpeed, -8f, 8f);
		networkPhaseTarget = Mathf.Repeat(_phase + networkPhaseSpeed * Mathf.Max(0f, _age), 1f);
		networkPhaseTimer = Mathf.Max(0.12f, networkPhaseCorrectionSmoothTime * 4f);
		networkPhaseVelocity = 0f;
	}

	internal void ApplyNetworkGroundingSnapshot(int _chainIndex, Vector3 _targetWorld, Vector3 _normalWorld, Transform _supportTransform, bool _plantGrounding, Quaternion[] _boneLocalRotations, int _boneRotationCount, float _holdTime)
	{
		if (_holdTime <= 0f || chains == null || _chainIndex < 0 || _chainIndex >= chains.Count)
		{
			return;
		}
		if (!bindsCaptured)
		{
			CaptureBinds();
		}
		WalkChain walkChain = chains[_chainIndex];
		if (walkChain == null || !walkChain.bindCaptured || walkChain.bones == null || walkChain.bones.Count < 2 || walkChain.poseOverrideTimer > 0f)
		{
			return;
		}
		Transform transform = walkChain.bones[0];
		Transform transform2 = walkChain.bones[walkChain.bones.Count - 1];
		if (!transform || !transform2 || GroundingTargetBeyondReach(walkChain, transform.position, _targetWorld))
		{
			return;
		}
		walkChain.networkGroundingTargetWorld = _targetWorld;
		walkChain.networkGroundingPosition = transform2.position;
		walkChain.networkGroundingPositionVelocity = Vector3.zero;
		walkChain.networkGroundingNormalWorld = ((_normalWorld.sqrMagnitude > 0.5f) ? _normalWorld.normalized : GroundUp);
		walkChain.networkGroundingSupportTransform = _supportTransform;
		walkChain.networkGroundingPlant = _plantGrounding;
		if ((bool)_supportTransform)
		{
			walkChain.networkGroundingSupportLocalPosition = _supportTransform.InverseTransformPoint(_targetWorld);
			walkChain.networkGroundingSupportLocalNormal = _supportTransform.InverseTransformDirection(walkChain.networkGroundingNormalWorld).normalized;
		}
		walkChain.networkGroundingTimer = Mathf.Max(0.01f, _holdTime);
		int count = walkChain.bones.Count;
		if (_boneLocalRotations == null || _boneRotationCount != count || _boneLocalRotations.Length < count)
		{
			if (walkChain.networkRotationCorrectionWeight > 0f)
			{
				walkChain.networkRotationCorrectionState = NetworkGroundingCorrectionState.Release;
				walkChain.networkRotationCorrectionTimer = Mathf.Max(0.01f, networkRotationCorrectionOutTime);
				walkChain.networkRotationCorrectionStartWeight = walkChain.networkRotationCorrectionWeight;
			}
			return;
		}
		if (walkChain.networkRotationCorrectionTargets == null || walkChain.networkRotationCorrectionTargets.Length != count)
		{
			walkChain.networkRotationCorrectionTargets = new Quaternion[count];
		}
		for (int i = 0; i < count; i++)
		{
			walkChain.networkRotationCorrectionTargets[i] = _boneLocalRotations[i];
		}
		walkChain.networkRotationCorrectionState = NetworkGroundingCorrectionState.Approach;
		walkChain.networkRotationCorrectionTimer = Mathf.Max(0.01f, networkRotationCorrectionInTime);
		walkChain.networkRotationCorrectionStartWeight = walkChain.networkRotationCorrectionWeight;
	}

	private void CullingWake()
	{
		networkPhaseTarget = walkPhase;
		networkPhaseTimer = 0f;
		networkPhaseVelocity = 0f;
		cullingWakeBlendTimer = Mathf.Max(0.01f, cullingWakeBlendTime);
		foreach (WalkChain chain in chains)
		{
			if (chain != null)
			{
				bool num = chain.poseOverrideTimer > 0f;
				chain.networkGroundingTimer = 0f;
				chain.networkGroundingPositionVelocity = Vector3.zero;
				chain.networkRotationCorrectionState = NetworkGroundingCorrectionState.None;
				chain.networkRotationCorrectionTimer = 0f;
				chain.networkRotationCorrectionWeight = 0f;
				chain.networkRotationCorrectionStartWeight = 0f;
				if (num)
				{
					ChainPoseGroundingRelease(chain);
					chain.poseOverrideWeight = 1f;
					chain.poseOverrideWeightVelocity = 0f;
				}
				else
				{
					chain.footGroundLockOffset = Vector3.zero;
					chain.footGroundLockVelocity = Vector3.zero;
					chain.footGroundLockTargetValid = false;
					chain.footGroundLockSupportTransform = null;
					chain.legFollowReady = false;
				}
			}
		}
		if (walkWeight > 0f || idleGroundWeight > 0f)
		{
			ReacquireGrounding(_preservePoseOverrides: true);
		}
		ResetSolveAxes();
	}

	private void CullingWakeBlendTick()
	{
		if (!(cullingWakeBlendTimer <= 0f))
		{
			cullingWakeBlendTimer = Mathf.Max(0f, cullingWakeBlendTimer - Time.deltaTime);
		}
	}

	private float CullingWakeAuthority()
	{
		if (cullingWakeBlendTimer <= 0f)
		{
			return 1f;
		}
		float value = 1f - cullingWakeBlendTimer / Mathf.Max(0.01f, cullingWakeBlendTime);
		return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(value));
	}

	private void NetworkPhaseCorrectionTick()
	{
		if (!(networkPhaseTimer <= 0f))
		{
			networkPhaseTarget = Mathf.Repeat(networkPhaseTarget + networkPhaseSpeed * Time.deltaTime, 1f);
			float num = Mathf.SmoothDampAngle(walkPhase * 360f, networkPhaseTarget * 360f, ref networkPhaseVelocity, Mathf.Max(0.01f, networkPhaseCorrectionSmoothTime), Mathf.Max(36f, networkPhaseCorrectionMaxSpeed * 360f), Time.deltaTime);
			walkPhase = Mathf.Repeat(num / 360f, 1f);
			networkPhaseTimer = Mathf.Max(0f, networkPhaseTimer - Time.deltaTime);
			if (networkPhaseTimer <= 0f)
			{
				networkPhaseVelocity = 0f;
			}
		}
	}

	private void NetworkRotationCorrectionTick(WalkChain _chain)
	{
		if (_chain.poseOverrideTimer > 0f || _chain.poseOverrideWeight > 0.0005f)
		{
			return;
		}
		switch (_chain.networkRotationCorrectionState)
		{
		case NetworkGroundingCorrectionState.Approach:
		{
			_chain.networkRotationCorrectionTimer = Mathf.Max(0f, _chain.networkRotationCorrectionTimer - Time.deltaTime);
			float value2 = 1f - _chain.networkRotationCorrectionTimer / Mathf.Max(0.01f, networkRotationCorrectionInTime);
			_chain.networkRotationCorrectionWeight = Mathf.Lerp(_chain.networkRotationCorrectionStartWeight, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(value2)));
			if (!(_chain.networkRotationCorrectionTimer > 0f))
			{
				_chain.networkRotationCorrectionState = NetworkGroundingCorrectionState.Release;
				_chain.networkRotationCorrectionTimer = Mathf.Max(0.01f, networkRotationCorrectionOutTime);
				_chain.networkRotationCorrectionWeight = 1f;
				_chain.networkRotationCorrectionStartWeight = 1f;
			}
			break;
		}
		case NetworkGroundingCorrectionState.Release:
		{
			_chain.networkRotationCorrectionTimer = Mathf.Max(0f, _chain.networkRotationCorrectionTimer - Time.deltaTime);
			float value = 1f - _chain.networkRotationCorrectionTimer / Mathf.Max(0.01f, networkRotationCorrectionOutTime);
			_chain.networkRotationCorrectionWeight = Mathf.Lerp(_chain.networkRotationCorrectionStartWeight, 0f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(value)));
			if (!(_chain.networkRotationCorrectionTimer > 0f))
			{
				_chain.networkRotationCorrectionState = NetworkGroundingCorrectionState.None;
				_chain.networkRotationCorrectionWeight = 0f;
				_chain.networkRotationCorrectionStartWeight = 0f;
			}
			break;
		}
		default:
			_chain.networkRotationCorrectionWeight = 0f;
			_chain.networkRotationCorrectionStartWeight = 0f;
			break;
		}
	}

	private Quaternion ApplyNetworkRotationCorrection(WalkChain _chain, int _boneIndex, Quaternion _worldRotation)
	{
		if (_chain.networkRotationCorrectionWeight <= 0f || _chain.networkRotationCorrectionTargets == null || _boneIndex < 0 || _boneIndex >= _chain.networkRotationCorrectionTargets.Length || _boneIndex >= _chain.bones.Count || _chain.bindAxisFix == null || _boneIndex >= _chain.bindAxisFix.Length)
		{
			return _worldRotation;
		}
		Transform transform = _chain.bones[_boneIndex];
		if (!transform)
		{
			return _worldRotation;
		}
		Quaternion quaternion = (transform.parent ? transform.parent.rotation : Quaternion.identity) * _chain.networkRotationCorrectionTargets[_boneIndex];
		Quaternion quaternion2 = _chain.bindAxisFix[_boneIndex];
		Quaternion quaternion3 = _worldRotation * quaternion2;
		Quaternion quaternion4 = quaternion * quaternion2;
		Vector3 vector = quaternion3 * Vector3.forward;
		Vector3 vector2 = Vector3.ProjectOnPlane(quaternion3 * Vector3.up, vector);
		Vector3 to = Vector3.ProjectOnPlane(quaternion4 * Vector3.up, vector);
		if (vector2.sqrMagnitude <= 1E-06f || to.sqrMagnitude <= 1E-06f)
		{
			return _worldRotation;
		}
		float value = Vector3.SignedAngle(vector2, to, vector);
		float num = Mathf.Max(0f, networkRotationCorrectionMaxTwist);
		Quaternion quaternion5 = Quaternion.AngleAxis(Mathf.Clamp(value, 0f - num, num), vector) * _worldRotation;
		return Quaternion.Slerp(_worldRotation, quaternion5, Mathf.Clamp01(_chain.networkRotationCorrectionWeight));
	}

	private bool NetworkGroundingCorrectionTick(WalkChain _chain, Vector3[] _positions, int _n)
	{
		if (_chain.networkGroundingTimer <= 0f)
		{
			return false;
		}
		_chain.networkGroundingTimer = Mathf.Max(0f, _chain.networkGroundingTimer - Time.deltaTime);
		if (_chain.recoveryStepActive || _chain.footPlantStepTimer > 0f)
		{
			_chain.networkGroundingTimer = 0f;
			_chain.networkGroundingPositionVelocity = Vector3.zero;
			_chain.networkGroundingSupportTransform = null;
			return false;
		}
		if (_chain.poseOverrideTimer > 0f || _chain.poseOverrideWeight > 0.0005f)
		{
			return false;
		}
		Vector3 vector = _chain.networkGroundingTargetWorld;
		Vector3 vector2 = _chain.networkGroundingNormalWorld;
		if ((bool)_chain.networkGroundingSupportTransform)
		{
			vector = _chain.networkGroundingSupportTransform.TransformPoint(_chain.networkGroundingSupportLocalPosition);
			vector2 = _chain.networkGroundingSupportTransform.TransformDirection(_chain.networkGroundingSupportLocalNormal).normalized;
		}
		if (GroundingTargetBeyondReach(_chain, _positions[0], vector))
		{
			_chain.networkGroundingTimer = 0f;
			_chain.networkGroundingPositionVelocity = Vector3.zero;
			_chain.networkGroundingSupportTransform = null;
			_chain.networkRotationCorrectionState = NetworkGroundingCorrectionState.Release;
			_chain.networkRotationCorrectionTimer = Mathf.Max(0.01f, networkRotationCorrectionOutTime);
			_chain.networkRotationCorrectionStartWeight = _chain.networkRotationCorrectionWeight;
			return false;
		}
		_chain.networkGroundingPosition = Vector3.SmoothDamp(_chain.networkGroundingPosition, vector, ref _chain.networkGroundingPositionVelocity, Mathf.Max(0.01f, networkGroundingPositionSmoothTime), Mathf.Max(0.1f, networkGroundingMaxCorrectionSpeed), Time.deltaTime);
		if (Vector3.Distance(_chain.networkGroundingPosition, vector) <= Mathf.Max(0.001f, networkGroundingFirmDistance))
		{
			_chain.networkGroundingPosition = vector;
			_chain.networkGroundingPositionVelocity = Vector3.zero;
		}
		_chain.footingStepRequested = false;
		Transform transform = _chain.bones[_n - 1];
		if (_chain.networkGroundingPlant)
		{
			_chain.footPlantPosition = _chain.networkGroundingPosition;
			_chain.footPlantActive = true;
			_chain.footPlantSuppressed = false;
			_chain.footPlantLateralReleased = false;
			_chain.footPlantReachReleased = false;
			_chain.footPlantSupportTransform = _chain.networkGroundingSupportTransform;
			_chain.footPlantSupportCollider = null;
			if ((bool)_chain.footPlantSupportTransform)
			{
				_chain.footPlantSupportLocalPosition = _chain.footPlantSupportTransform.InverseTransformPoint(_chain.footPlantPosition);
			}
			FootPlantWeightTick(_chain, 1f);
			_chain.footPlantCarryWeight = 1f;
		}
		else
		{
			_chain.footPlantActive = false;
			_chain.idleGroundCaptured = true;
			_chain.idleGroundPosition = _chain.networkGroundingPosition;
			_chain.idleGroundRotation = (transform ? transform.rotation : Quaternion.identity);
			_chain.idleGroundSupportTransform = _chain.networkGroundingSupportTransform;
			_chain.idleGroundSupportCollider = null;
			if ((bool)_chain.idleGroundSupportTransform)
			{
				_chain.idleGroundSupportLocalPosition = _chain.idleGroundSupportTransform.InverseTransformPoint(_chain.idleGroundPosition);
				_chain.idleGroundSupportLocalRotation = Quaternion.Inverse(_chain.idleGroundSupportTransform.rotation) * _chain.idleGroundRotation;
			}
			_chain.idleGroundCaptureWorldPosition = _chain.idleGroundPosition;
			_chain.idleGroundCaptureWorldRotation = _chain.idleGroundRotation;
			_chain.idleGroundInvalidTimer = 0f;
		}
		float t = 1f - Mathf.Exp((0f - Time.deltaTime) / Mathf.Max(0.01f, networkGroundingPositionSmoothTime));
		_chain.groundNormalSmoothed = Vector3.Slerp((_chain.groundNormalSmoothed.sqrMagnitude > 0.5f) ? _chain.groundNormalSmoothed : GroundUp, vector2, t).normalized;
		Vector3 vector3 = _chain.networkGroundingPosition - _positions[_n - 1];
		for (int i = 1; i < _n; i++)
		{
			float num = Mathf.Pow((float)i / (float)(_n - 1), footPlantChainFalloff);
			_positions[i] += vector3 * num;
		}
		return true;
	}

	private void ScaleMesh(WalkChain _chain, int _index, float _stretchFactor, float _chainWeight)
	{
		if (_chain.meshes == null || _index >= _chain.meshes.Length)
		{
			return;
		}
		Transform transform = _chain.meshes[_index];
		if (!transform)
		{
			return;
		}
		_stretchFactor = Mathf.Clamp(Mathf.Lerp(1f, _stretchFactor, _chainWeight), 0.1f, 50f);
		bool num = (bool)poseAnimator && poseAnimator.stretchAlongY;
		Vector3 localScale = transform.localScale;
		if (num)
		{
			float num2 = _chain.bindMeshScaleY[_index] * _stretchFactor;
			if (localScale.y == num2)
			{
				return;
			}
			localScale.y = num2;
		}
		else
		{
			float num3 = _chain.bindMeshScaleZ[_index] * _stretchFactor;
			if (localScale.z == num3)
			{
				return;
			}
			localScale.z = num3;
		}
		transform.localScale = localScale;
	}

	internal void EnsureMotionLibrary()
	{
		if (Application.isPlaying && motionLibraryReady)
		{
			return;
		}
		InvalidateMotionLookups();
		if (motions == null)
		{
			motions = new List<WalkMotion>();
		}
		if (horseMotionPresetVersion < 1 && HasBuildableHorseChain())
		{
			InstallHorseMotionPreset();
		}
		if (motions.Count == 0)
		{
			motions.Add(CreateMotionFromLegacy("Walk"));
		}
		for (int num = motions.Count - 1; num >= 0; num--)
		{
			if (motions[num] == null)
			{
				motions.RemoveAt(num);
				motionWeightsInitialized = false;
			}
		}
		foreach (WalkMotion motion in motions)
		{
			if (string.IsNullOrWhiteSpace(motion.name))
			{
				motion.name = UniqueMotionName("Motion", motion);
			}
			motion.playbackSpeed = Mathf.Max(0.05f, motion.playbackSpeed);
			if (motion.chains == null)
			{
				motion.chains = new List<WalkMotionChain>();
			}
			foreach (WalkChain chain in chains)
			{
				if (chain != null)
				{
					EnsureMotionChain(motion, chain);
				}
			}
		}
		motionLibraryReady = Application.isPlaying;
	}

	private bool HasBuildableHorseChain()
	{
		if (chains == null)
		{
			return false;
		}
		foreach (WalkChain chain in chains)
		{
			if (chain?.bones != null && chain.bones.Count >= 2)
			{
				return true;
			}
		}
		return false;
	}

	internal void InstallHorseMotionPreset()
	{
		ResolveWalkSpace();
		List<WalkMotion> list = new List<WalkMotion>();
		HorseGaitProfile[] array = horseGaitProfiles;
		foreach (HorseGaitProfile profile in array)
		{
			list.Add(CreateHorseMotion(profile));
		}
		motions = list;
		horseMotionPresetVersion = 1;
		motionWeightsInitialized = false;
		InvalidateMotionCaches();
	}

	private WalkMotion CreateHorseMotion(HorseGaitProfile _profile)
	{
		WalkMotion walkMotion = new WalkMotion
		{
			name = _profile.name,
			playbackSpeed = _profile.playbackSpeed,
			direction = _profile.direction,
			referenceSpeed = _profile.referenceSpeed
		};
		if (chains == null)
		{
			return walkMotion;
		}
		foreach (WalkChain chain in chains)
		{
			if (chain != null)
			{
				WalkMotionChain walkMotionChain = new WalkMotionChain
				{
					chainName = chain.name
				};
				int num = ((chain.joints != null) ? chain.joints.Count : 0);
				for (int i = 0; i < num; i++)
				{
					walkMotionChain.joints.Add(new WalkMotionJoint
					{
						spline = CreateHorseGaitSpline(chain, i, _profile),
						curveOffset = 0f
					});
				}
				walkMotion.chains.Add(walkMotionChain);
			}
		}
		return walkMotion;
	}

	private HorseGaitProfile FindHorseGaitProfile(WalkMotion _motion)
	{
		if (_motion == null)
		{
			return null;
		}
		HorseGaitProfile[] array = horseGaitProfiles;
		foreach (HorseGaitProfile horseGaitProfile in array)
		{
			if (string.Equals(horseGaitProfile.name, _motion.name, StringComparison.OrdinalIgnoreCase))
			{
				return horseGaitProfile;
			}
		}
		string text = (_motion.name ?? string.Empty).ToLowerInvariant();
		if (_motion.direction == WalkMotionDirection.Sideways || text.Contains("side"))
		{
			return horseGaitProfiles[4];
		}
		if (text.Contains("gallop") || text.Contains("stride"))
		{
			return horseGaitProfiles[3];
		}
		if (text.Contains("canter") || text.Contains("run"))
		{
			return horseGaitProfiles[2];
		}
		if (text.Contains("trot"))
		{
			return horseGaitProfiles[1];
		}
		if (text.Contains("walk"))
		{
			return horseGaitProfiles[0];
		}
		return null;
	}

	private WalkSpline CreateHorseGaitSpline(WalkChain _chain, int _jointIndex, HorseGaitProfile _profile)
	{
		WalkJoint walkJoint = ((_chain?.joints != null && _jointIndex >= 0 && _jointIndex < _chain.joints.Count) ? _chain.joints[_jointIndex] : null);
		WalkSpline result = ((walkJoint?.spline != null) ? walkJoint.spline.Copy() : new WalkSpline());
		if (_chain?.bones == null || _jointIndex < 0 || _jointIndex >= _chain.bones.Count || !_chain.bones[_jointIndex] || !walkSpace)
		{
			return result;
		}
		int count = _chain.bones.Count;
		float num = HorseChainLengthLocal(_chain);
		if (num <= 0.0001f)
		{
			return result;
		}
		Vector3 vector = HorseJointBaseline(_chain, _jointIndex);
		float num2 = ((count <= 1) ? 1f : ((float)_jointIndex / (float)(count - 1)));
		float num3 = Mathf.Lerp(_chain.rootOnSpline ? 0.08f : 0f, 1f, Mathf.Pow(num2, 1.32f));
		float num4 = Mathf.Pow(num2, 1.06f) * (1f + _profile.jointFlexion * 1.5f * Mathf.Sin(MathF.PI * num2));
		bool flag = IsHindChain(_chain);
		float num5 = (flag ? 1.06f : 1f);
		float num6 = (flag ? 1.1f : 1f);
		float num7 = num * _profile.strideHalfPerLegLength * num3 * num5;
		float num8 = num * _profile.liftPerLegLength * num4 * num6;
		float num9 = Mathf.Min(maxFootLateralOffset * 0.82f, num * _profile.lateralHalfPerLegLength) * num3;
		float num10 = num * _profile.stanceCompression * Mathf.Sin(MathF.PI * num2);
		float num11 = num * _profile.jointFlexion * Mathf.Sin(MathF.PI * num2) * 0.22f;
		WalkSpline walkSpline = new WalkSpline();
		for (int i = 0; i < 16; i++)
		{
			float num12 = (float)i / 16f;
			Vector3 zero = Vector3.zero;
			if (num12 < _profile.stanceFraction)
			{
				float num13 = num12 / Mathf.Max(0.01f, _profile.stanceFraction);
				float num14 = Mathf.Lerp(1f, -1f, num13);
				zero.z = num7 * num14;
				zero.y = (0f - num10) * Mathf.Sin(MathF.PI * num13);
				if (_profile.sideStep)
				{
					zero.x = num9 * num14;
					zero.z *= 0.45f;
				}
				else
				{
					zero.x = num9 * 0.25f * Mathf.Sin(num12 * MathF.PI * 2f);
				}
			}
			else
			{
				float num15 = (num12 - _profile.stanceFraction) / Mathf.Max(0.01f, 1f - _profile.stanceFraction);
				float t = num15 * num15 * (3f - 2f * num15);
				float num16 = Mathf.Lerp(-1f, 1f, t);
				float f = Mathf.Clamp01(num15 + (1f - num2) * 0.06f + (flag ? 0.025f : 0f));
				float num17 = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(MathF.PI * Mathf.Pow(f, flag ? 0.9f : 0.96f))), 1.12f);
				float num18 = Mathf.Sin(MathF.PI * num15);
				zero.z = num7 * num16 + num11 * num18 * (0.5f - num15);
				zero.y = num8 * num17;
				if (_profile.sideStep)
				{
					zero.x = num9 * num16 + num9 * 0.18f * num18;
					zero.z *= 0.45f;
				}
				else
				{
					zero.x = num9 * num18 * Mathf.Sin(MathF.PI * num2);
				}
			}
			walkSpline.controlPoints.Add(vector + zero);
		}
		return walkSpline;
	}

	private float HorseChainLengthLocal(WalkChain _chain)
	{
		float num = 0f;
		if (_chain?.bones == null || !walkSpace)
		{
			return num;
		}
		for (int i = 0; i < _chain.bones.Count - 1; i++)
		{
			if ((bool)_chain.bones[i] && (bool)_chain.bones[i + 1])
			{
				Vector3 vector = walkSpace.InverseTransformPoint(_chain.bones[i].position);
				Vector3 vector2 = walkSpace.InverseTransformPoint(_chain.bones[i + 1].position);
				num += Vector3.Distance(vector, vector2);
			}
		}
		return num;
	}

	private Vector3 HorseJointBaseline(WalkChain _chain, int _jointIndex)
	{
		Vector3 result = walkSpace.InverseTransformPoint(_chain.bones[_jointIndex].position);
		WalkSpline walkSpline = ((_chain.joints == null || _jointIndex >= _chain.joints.Count) ? null : _chain.joints[_jointIndex]?.spline);
		if (walkSpline?.controlPoints == null || walkSpline.controlPoints.Count == 0)
		{
			return result;
		}
		float num = 0f;
		float y = float.MaxValue;
		float num2 = float.MaxValue;
		float num3 = float.MinValue;
		foreach (Vector3 controlPoint in walkSpline.controlPoints)
		{
			num += controlPoint.x;
			y = Mathf.Min(y, controlPoint.y);
			num2 = Mathf.Min(num2, controlPoint.z);
			num3 = Mathf.Max(num3, controlPoint.z);
		}
		return new Vector3(num / (float)walkSpline.controlPoints.Count, y, (num2 + num3) * 0.5f);
	}

	private bool IsHindChain(WalkChain _chain)
	{
		string text = (_chain?.name ?? string.Empty).ToLowerInvariant();
		if (!text.Contains("hind") && !text.Contains("back"))
		{
			return text.Contains("rear");
		}
		return true;
	}

	private WalkMotion CreateMotionFromLegacy(string _name)
	{
		WalkMotion walkMotion = new WalkMotion
		{
			name = _name,
			playbackSpeed = 1f
		};
		foreach (WalkChain chain in chains)
		{
			if (chain != null)
			{
				walkMotion.chains.Add(CreateMotionChainFromLegacy(chain));
			}
		}
		return walkMotion;
	}

	private WalkMotionChain CreateMotionChainFromLegacy(WalkChain _chain)
	{
		WalkMotionChain walkMotionChain = new WalkMotionChain
		{
			chainName = _chain.name
		};
		if (_chain.joints != null)
		{
			foreach (WalkJoint joint in _chain.joints)
			{
				walkMotionChain.joints.Add(new WalkMotionJoint
				{
					spline = ((joint?.spline != null) ? joint.spline.Copy() : new WalkSpline()),
					curveOffset = (joint?.curveOffset ?? 0f)
				});
			}
		}
		return walkMotionChain;
	}

	private WalkMotionChain EnsureMotionChain(WalkMotion _motion, WalkChain _chain)
	{
		WalkMotionChain walkMotionChain = FindMotionChain(_motion, _chain.name);
		if (walkMotionChain == null)
		{
			walkMotionChain = CreateMotionChainFromLegacy(_chain);
			_motion.chains.Add(walkMotionChain);
			_motion.chainLookupReady = false;
			return walkMotionChain;
		}
		if (walkMotionChain.joints == null)
		{
			walkMotionChain.joints = new List<WalkMotionJoint>();
		}
		while (walkMotionChain.joints.Count < _chain.joints.Count)
		{
			int count = walkMotionChain.joints.Count;
			WalkJoint walkJoint = _chain.joints[count];
			walkMotionChain.joints.Add(new WalkMotionJoint
			{
				spline = ((walkJoint?.spline != null) ? walkJoint.spline.Copy() : new WalkSpline()),
				curveOffset = (walkJoint?.curveOffset ?? 0f)
			});
		}
		return walkMotionChain;
	}

	private WalkMotionChain FindMotionChain(WalkMotion _motion, string _chainName)
	{
		if (_motion?.chains == null)
		{
			return null;
		}
		if (Application.isPlaying)
		{
			if (!_motion.chainLookupReady)
			{
				if (_motion.chainLookup == null)
				{
					_motion.chainLookup = new Dictionary<string, WalkMotionChain>(StringComparer.OrdinalIgnoreCase);
				}
				else
				{
					_motion.chainLookup.Clear();
				}
				foreach (WalkMotionChain chain in _motion.chains)
				{
					if (chain != null && chain.chainName != null && !_motion.chainLookup.ContainsKey(chain.chainName))
					{
						_motion.chainLookup.Add(chain.chainName, chain);
					}
				}
				_motion.chainLookupReady = true;
			}
			if (_chainName != null)
			{
				_motion.chainLookup.TryGetValue(_chainName, out var value);
				return value;
			}
		}
		foreach (WalkMotionChain chain2 in _motion.chains)
		{
			if (chain2 != null && string.Equals(chain2.chainName, _chainName, StringComparison.OrdinalIgnoreCase))
			{
				return chain2;
			}
		}
		return null;
	}

	private void InvalidateMotionLookups()
	{
		motionSampleRevision++;
		if (motions == null)
		{
			return;
		}
		foreach (WalkMotion motion in motions)
		{
			if (motion != null)
			{
				motion.chainLookupReady = false;
			}
		}
	}

	internal WalkMotionJoint GetMotionJoint(WalkMotion _motion, WalkChain _chain, int _jointIndex, bool _create = false)
	{
		if (_motion == null || _chain == null || _jointIndex < 0)
		{
			return null;
		}
		WalkMotionChain walkMotionChain = FindMotionChain(_motion, _chain.name);
		if ((walkMotionChain == null) & _create)
		{
			walkMotionChain = EnsureMotionChain(_motion, _chain);
		}
		if (walkMotionChain?.joints == null)
		{
			return null;
		}
		if (_create)
		{
			while (walkMotionChain.joints.Count <= _jointIndex)
			{
				WalkJoint walkJoint = ((_jointIndex < _chain.joints.Count) ? _chain.joints[walkMotionChain.joints.Count] : null);
				walkMotionChain.joints.Add(new WalkMotionJoint
				{
					spline = ((walkJoint?.spline != null) ? walkJoint.spline.Copy() : new WalkSpline()),
					curveOffset = (walkJoint?.curveOffset ?? 0f)
				});
			}
		}
		if (_jointIndex >= walkMotionChain.joints.Count)
		{
			return null;
		}
		return walkMotionChain.joints[_jointIndex];
	}

	private string UniqueMotionName(string _baseName, WalkMotion _ignore = null)
	{
		_baseName = (string.IsNullOrWhiteSpace(_baseName) ? "Motion" : _baseName.Trim());
		string _candidate = _baseName;
		int num = 2;
		while (motions != null && motions.Exists((WalkMotion _motion) => _motion != null && _motion != _ignore && string.Equals(_motion.name, _candidate, StringComparison.OrdinalIgnoreCase)))
		{
			_candidate = _baseName + " " + num;
			num++;
		}
		return _candidate;
	}

	private void FindPoseAnimator()
	{
		if (!poseAnimator)
		{
			poseAnimator = GetComponent<BotSystemSpringPoseAnimator>();
			if (!poseAnimator)
			{
				poseAnimator = GetComponentInParent<BotSystemSpringPoseAnimator>();
			}
		}
	}

	private void ResolveWalkSpace()
	{
		if (!walkSpace)
		{
			if ((bool)poseAnimator && (bool)poseAnimator.mainActorTransform)
			{
				walkSpace = poseAnimator.mainActorTransform;
			}
			else
			{
				walkSpace = base.transform;
			}
		}
	}

	public void CaptureBinds()
	{
		FindPoseAnimator();
		ResolveWalkSpace();
		EnsureMotionLibrary();
		foreach (WalkChain chain in chains)
		{
			CaptureChainBind(chain);
		}
		bindsCaptured = true;
		foreach (WalkChain chain2 in chains)
		{
			CaptureAutoBendLimits(chain2);
		}
	}

	private void CaptureAutoBendLimits(WalkChain _chain)
	{
		if (_chain?.joints == null || _chain.bones == null || !_chain.bindCaptured || !string.IsNullOrEmpty(_chain.mirrorOf))
		{
			return;
		}
		int count = _chain.bones.Count;
		if (count < 3 || _chain.joints.Count < count)
		{
			return;
		}
		for (int i = 1; i < count - 1; i++)
		{
			WalkJoint walkJoint = _chain.joints[i];
			if (walkJoint == null)
			{
				continue;
			}
			walkJoint.autoLimitBend = false;
			if (!autoBendLimits || walkJoint.limitBend)
			{
				continue;
			}
			float _min = float.MaxValue;
			float _max = float.MinValue;
			Vector3 axis = JointHingeLocalAxis(_chain, i);
			AccumulateAutoBend(BindWalkPosition(_chain, i - 1), BindWalkPosition(_chain, i), BindWalkPosition(_chain, i + 1), axis, ref _min, ref _max);
			if (motions != null)
			{
				foreach (WalkMotion motion in motions)
				{
					if (motion == null)
					{
						continue;
					}
					float[] array = autoBendSampleScales;
					foreach (float scale in array)
					{
						for (int k = 0; k < 24; k++)
						{
							float time = (float)k / 24f;
							Vector3 vector = AutoBendSamplePoint(_chain, motion, i - 1, time, scale);
							Vector3 vector2 = AutoBendSamplePoint(_chain, motion, i, time, scale);
							Vector3 vector3 = AutoBendSamplePoint(_chain, motion, i + 1, time, scale);
							AccumulateAutoBend(vector, vector2, vector3, axis, ref _min, ref _max);
						}
					}
				}
			}
			if (!(_min > _max))
			{
				float num = Mathf.Max(0f, autoBendLimitMargin);
				walkJoint.autoBendMin = Mathf.Max(-179f, _min - num);
				walkJoint.autoBendMax = Mathf.Min(179f, _max + num);
				walkJoint.autoLimitBend = true;
			}
		}
	}

	private Vector3 BindWalkPosition(WalkChain _chain, int _index)
	{
		return walkSpace.InverseTransformPoint(_chain.bones[_index].position);
	}

	private Vector3 AutoBendSamplePoint(WalkChain _chain, WalkMotion _motion, int _index, float _time, float _scale)
	{
		if (_index == 0 && !_chain.rootOnSpline)
		{
			return BindWalkPosition(_chain, _index);
		}
		if (!TrySampleMotionJoint(_chain, _motion, _index, _time, out var _local, out var _center))
		{
			return BindWalkPosition(_chain, _index);
		}
		float num = Mathf.Min(1f, _scale);
		_local.x = _center.x + (_local.x - _center.x) * num;
		_local.z = _center.z + (_local.z - _center.z) * _scale;
		return _local;
	}

	private bool TrySampleMotionJoint(WalkChain _chain, WalkMotion _motion, int _jointIndex, float _time, out Vector3 _local, out Vector3 _center)
	{
		_local = Vector3.zero;
		_center = Vector3.zero;
		WalkJoint walkJoint = ((_jointIndex < _chain.joints.Count) ? _chain.joints[_jointIndex] : null);
		WalkMotionJoint motionJoint = GetMotionJoint(_motion, _chain, _jointIndex);
		WalkSpline walkSpline = motionJoint?.spline;
		float num = motionJoint?.curveOffset ?? walkJoint?.curveOffset ?? 0f;
		if (walkSpline == null || walkSpline.controlPoints.Count < 2)
		{
			walkSpline = walkJoint?.spline;
		}
		if (walkSpline == null || walkSpline.controlPoints.Count < 2)
		{
			return false;
		}
		_local = walkSpline.Sample(_time + num);
		_center = walkSpline.Center();
		return true;
	}

	private void AccumulateAutoBend(Vector3 _a, Vector3 _b, Vector3 _c, Vector3 _axis, ref float _min, ref float _max)
	{
		Vector3 vector = Vector3.ProjectOnPlane(_b - _a, _axis);
		Vector3 to = Vector3.ProjectOnPlane(_c - _b, _axis);
		if (!(vector.sqrMagnitude < 1E-06f) && !(to.sqrMagnitude < 1E-06f))
		{
			float num = Vector3.SignedAngle(vector, to, _axis);
			_min = Mathf.Min(_min, num);
			_max = Mathf.Max(_max, num);
		}
	}

	private void CaptureChainBind(WalkChain _chain)
	{
		if (_chain == null)
		{
			return;
		}
		_chain.appliedFootFrame = -1;
		FootGroundRotationReset(_chain);
		_chain.bindCaptured = false;
		_chain.idleGroundStanceValid = false;
		_chain.footFrameCaptured = false;
		_chain.strideZTrimCached = false;
		_chain.strideZTrim = 1f;
		_chain.legFollowReady = false;
		_chain.legFollowSprings = null;
		_chain.softBendPreviousAngles = null;
		_chain.softBendPreviousValid = null;
		_chain.softBendDynamicsFrame = -1;
		int num = ((_chain.bones != null) ? _chain.bones.Count : 0);
		if (num < 2)
		{
			return;
		}
		for (int i = 0; i < num; i++)
		{
			if (!_chain.bones[i])
			{
				if (walkWarningsLogged.Add(_chain.name + "/bones"))
				{
					Debug.LogWarning("walk chain '" + _chain.name + "' on " + base.gameObject.name + " has a missing bone, skipping the whole chain");
				}
				return;
			}
		}
		_chain.lenBind = new float[num];
		_chain.bindLocalPosition = new Vector3[num];
		_chain.bindRightWalkSpace = new Vector3[num];
		_chain.lastSolveRightWorld = new Vector3[num];
		_chain.bindAxisFix = new Quaternion[num];
		_chain.meshes = new Transform[num];
		_chain.bindMeshScaleY = new float[num];
		_chain.bindMeshScaleZ = new float[num];
		_chain.solvePositions = new Vector3[num];
		_chain.splineTargetPositions = new Vector3[num];
		_chain.posePositions = new Vector3[num];
		_chain.poseRotations = new Quaternion[num];
		_chain.poseReferenceLocalRotations = new Quaternion[num];
		_chain.softBendPreviousAngles = new float[num];
		_chain.softBendPreviousValid = new bool[num];
		for (int j = 0; j < num; j++)
		{
			Transform transform = _chain.bones[j];
			_chain.bindLocalPosition[j] = transform.localPosition;
			BotSystemSpringPoseAnimatorPose botSystemSpringPoseAnimatorPose = (poseAnimator ? poseAnimator.mainPose : null);
			BotSystemSpringPoseAnimatorPose.BoneOffset boneOffset = (botSystemSpringPoseAnimatorPose ? botSystemSpringPoseAnimatorPose.GetBoneDataForMain(transform) : null);
			_chain.poseReferenceLocalRotations[j] = ((boneOffset != null && (bool)boneOffset.bone) ? boneOffset.bone.localRotation : (((bool)poseAnimator && poseAnimator.TryGetBoneSpring(transform, out var _result)) ? _result.originalLocal : transform.localRotation));
			Transform transform2 = FindMeshChild(transform);
			_chain.meshes[j] = transform2;
			_chain.bindMeshScaleY[j] = (transform2 ? transform2.localScale.y : 1f);
			_chain.bindMeshScaleZ[j] = (transform2 ? transform2.localScale.z : 1f);
			Vector3 direction;
			if (j < num - 1)
			{
				direction = _chain.bones[j + 1].position - transform.position;
				_chain.lenBind[j] = direction.magnitude;
			}
			else
			{
				direction = transform.position - _chain.bones[j - 1].position;
				_chain.lenBind[j] = direction.magnitude;
			}
			Vector3 vector = transform.InverseTransformDirection(direction);
			vector = ((vector.sqrMagnitude > 1E-06f) ? vector.normalized : Vector3.forward);
			Vector3 lhs = transform.InverseTransformDirection(transform.up);
			Vector3 vector2 = Vector3.Cross(lhs, vector);
			if (vector2.sqrMagnitude < 1E-06f)
			{
				vector2 = Vector3.right;
			}
			vector2.Normalize();
			lhs = Vector3.Cross(vector, vector2);
			if (lhs.sqrMagnitude < 1E-06f)
			{
				lhs = Vector3.up;
			}
			lhs = lhs.normalized;
			_chain.bindAxisFix[j] = Quaternion.LookRotation(vector, lhs);
			_chain.bindRightWalkSpace[j] = walkSpace.InverseTransformDirection(transform.TransformDirection(vector2));
			_chain.lastSolveRightWorld[j] = transform.TransformDirection(vector2);
		}
		float num2 = 0f;
		for (int k = 0; k < num - 1; k++)
		{
			num2 += Mathf.Max(0.0001f, _chain.lenBind[k]);
		}
		_chain.bindTotalLength = num2;
		_chain.bindTotalLengthCount = num;
		_chain.bindRootWalkLocal = walkSpace.InverseTransformPoint(_chain.bones[0].position);
		_chain.hasAttach = _chain.attachTransform;
		if (_chain.hasAttach)
		{
			_chain.attachBindMatrix = _chain.attachTransform.worldToLocalMatrix * walkSpace.localToWorldMatrix;
			_chain.attachBindRotation = Quaternion.Inverse(_chain.attachTransform.rotation) * walkSpace.rotation;
		}
		_chain.bindCaptured = true;
		EnsureFootSoleMarkers(_chain);
	}

	private void EnsureFootSoleMarkers(WalkChain _chain)
	{
		if (!Application.isPlaying || _chain.bones == null || _chain.bones.Count < 2 || !_chain.bones[0])
		{
			return;
		}
		Transform[] componentsInChildren = _chain.bones[0].GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform in componentsInChildren)
		{
			if (transform.name == "Foot Toe" && !_chain.footToe)
			{
				_chain.footToe = transform;
			}
			if (transform.name == "Foot Heel" && !_chain.footHeel)
			{
				_chain.footHeel = transform;
			}
		}
		if ((bool)_chain.footToe && (bool)_chain.footHeel)
		{
			return;
		}
		Transform transform2 = _chain.bones[_chain.bones.Count - 1];
		if (!transform2)
		{
			return;
		}
		Renderer componentInChildren = transform2.GetComponentInChildren<Renderer>();
		if ((bool)componentInChildren)
		{
			Bounds bounds = componentInChildren.bounds;
			Vector3 forward = walkSpace.forward;
			forward.y = 0f;
			if (forward.sqrMagnitude < 1E-06f)
			{
				forward = Vector3.forward;
			}
			forward.Normalize();
			float num = Mathf.Abs(bounds.extents.x * forward.x) + Mathf.Abs(bounds.extents.z * forward.z);
			Vector3 vector = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
			if (!_chain.footToe)
			{
				_chain.footToe = CreateFootSoleMarker(transform2, "Foot Toe", vector + forward * num);
			}
			if (!_chain.footHeel)
			{
				_chain.footHeel = CreateFootSoleMarker(transform2, "Foot Heel", vector - forward * num);
			}
		}
	}

	private Transform CreateFootSoleMarker(Transform _foot, string _name, Vector3 _worldPosition)
	{
		Transform obj = new GameObject(_name).transform;
		obj.SetParent(_foot, worldPositionStays: false);
		obj.position = _worldPosition;
		return obj;
	}

	private Vector3 LoopPointToWorld(WalkChain _chain, Vector3 _local)
	{
		if (_chain.hasAttach && (bool)_chain.attachTransform)
		{
			return _chain.attachTransform.TransformPoint(_chain.attachBindMatrix.MultiplyPoint3x4(_local));
		}
		return walkSpace.TransformPoint(_local);
	}

	private Vector3 LoopDirectionToWorld(WalkChain _chain, Vector3 _local)
	{
		if (_chain.hasAttach && (bool)_chain.attachTransform)
		{
			return _chain.attachTransform.rotation * (_chain.attachBindRotation * _local);
		}
		return walkSpace.TransformDirection(_local);
	}

	private Transform FindMeshChild(Transform _bone)
	{
		for (int i = 0; i < _bone.childCount; i++)
		{
			Transform child = _bone.GetChild(i);
			if (child.name.Contains("Mesh"))
			{
				return child;
			}
		}
		return null;
	}

	internal void BuildDefaultLoops(WalkChain _chain)
	{
		ResolveWalkSpace();
		if (_chain == null || _chain.bones == null || _chain.bones.Count < 2)
		{
			return;
		}
		while (_chain.joints.Count < _chain.bones.Count)
		{
			_chain.joints.Add(new WalkJoint());
		}
		float num = 0f;
		for (int i = 0; i < _chain.bones.Count - 1; i++)
		{
			if (!_chain.bones[i] || !_chain.bones[i + 1])
			{
				return;
			}
			num += Vector3.Distance(_chain.bones[i].position, _chain.bones[i + 1].position);
		}
		float num2 = Mathf.Max(0.05f, num * 0.35f);
		float num3 = Mathf.Max(0.03f, num * 0.15f);
		for (int j = 0; j < _chain.bones.Count; j++)
		{
			WalkJoint walkJoint = _chain.joints[j];
			walkJoint.spline.controlPoints.Clear();
			Vector3 vector = walkSpace.InverseTransformPoint(_chain.bones[j].position);
			float t = ((_chain.bones.Count <= 1) ? 1f : ((float)j / (float)(_chain.bones.Count - 1)));
			float num4 = num2 * Mathf.Lerp(0.3f, 1f, t);
			float num5 = num3 * Mathf.Lerp(0.3f, 1f, t);
			walkJoint.spline.controlPoints.Add(vector + new Vector3(0f, 0f, num4));
			walkJoint.spline.controlPoints.Add(vector + new Vector3(0f, num5, 0f));
			walkJoint.spline.controlPoints.Add(vector + new Vector3(0f, 0f, 0f - num4));
			walkJoint.spline.controlPoints.Add(vector + new Vector3(0f, (0f - num5) * 0.3f, 0f));
		}
		EnsureMotionLibrary();
	}

	internal void BuildDefaultLoops(WalkChain _chain, WalkMotion _motion)
	{
		ResolveWalkSpace();
		if (_chain == null || _motion == null || _chain.bones == null || _chain.bones.Count < 2)
		{
			return;
		}
		EnsureMotionLibrary();
		WalkMotionChain walkMotionChain = EnsureMotionChain(_motion, _chain);
		HorseGaitProfile horseGaitProfile = FindHorseGaitProfile(_motion);
		if (horseGaitProfile != null)
		{
			while (walkMotionChain.joints.Count < _chain.joints.Count)
			{
				walkMotionChain.joints.Add(new WalkMotionJoint());
			}
			for (int i = 0; i < _chain.joints.Count; i++)
			{
				walkMotionChain.joints[i].spline = CreateHorseGaitSpline(_chain, i, horseGaitProfile);
				walkMotionChain.joints[i].curveOffset = 0f;
			}
			_motion.playbackSpeed = horseGaitProfile.playbackSpeed;
			_motion.direction = horseGaitProfile.direction;
			_motion.referenceSpeed = horseGaitProfile.referenceSpeed;
			InvalidateMotionCaches();
			return;
		}
		float num = 0f;
		for (int j = 0; j < _chain.bones.Count - 1; j++)
		{
			if (!_chain.bones[j] || !_chain.bones[j + 1])
			{
				return;
			}
			num += Vector3.Distance(_chain.bones[j].position, _chain.bones[j + 1].position);
		}
		float num2 = Mathf.Max(0.05f, num * 0.35f);
		float num3 = Mathf.Max(0.03f, num * 0.15f);
		for (int k = 0; k < _chain.bones.Count; k++)
		{
			WalkMotionJoint walkMotionJoint = walkMotionChain.joints[k];
			if (walkMotionJoint.spline == null)
			{
				walkMotionJoint.spline = new WalkSpline();
			}
			walkMotionJoint.spline.controlPoints.Clear();
			Vector3 vector = walkSpace.InverseTransformPoint(_chain.bones[k].position);
			float t = ((_chain.bones.Count <= 1) ? 1f : ((float)k / (float)(_chain.bones.Count - 1)));
			float num4 = num2 * Mathf.Lerp(0.3f, 1f, t);
			float num5 = num3 * Mathf.Lerp(0.3f, 1f, t);
			walkMotionJoint.spline.controlPoints.Add(vector + new Vector3(0f, 0f, num4));
			walkMotionJoint.spline.controlPoints.Add(vector + new Vector3(0f, num5, 0f));
			walkMotionJoint.spline.controlPoints.Add(vector + new Vector3(0f, 0f, 0f - num4));
			walkMotionJoint.spline.controlPoints.Add(vector + new Vector3(0f, (0f - num5) * 0.3f, 0f));
		}
		InvalidateMotionCaches();
	}

	private void LinkMirrorSources()
	{
		foreach (WalkChain chain in chains)
		{
			if (chain == null)
			{
				continue;
			}
			chain.mirrorSource = null;
			if (string.IsNullOrEmpty(chain.mirrorOf))
			{
				continue;
			}
			foreach (WalkChain chain2 in chains)
			{
				if (chain2 != null && chain2 != chain && string.Equals(chain2.name, chain.mirrorOf, StringComparison.OrdinalIgnoreCase))
				{
					chain.mirrorSource = chain2;
					break;
				}
			}
			if (chain.mirrorSource == null && walkWarningsLogged.Add(chain.name + "/mirror"))
			{
				Debug.LogWarning("walk chain '" + chain.name + "' on " + base.gameObject.name + " mirrors '" + chain.mirrorOf + "' but no chain has that name");
			}
		}
	}
}
