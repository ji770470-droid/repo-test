using System.Collections.Generic;
using UnityEngine;

public class EnemySnatcherSuspension : MonoBehaviour
{
	private struct SuspensionGroundCache
	{
		public Transform root;

		public Rigidbody attachedRigidbody;

		public bool valid;
	}

	private enum BodyPitchSupport
	{
		Hind = 0,
		Front = 1
	}

	[Tooltip("leg attachment points the body raycasts down from. rest height comes from each point's local y, so place them where the straightened leg meets the body.")]
	public List<Transform> suspensionPoints = new List<Transform>();

	[Tooltip("how far below the straightened-leg height the ground can be before that corner stops pushing")]
	public float extraDropDistance = 0.6f;

	[Tooltip("upward acceleration per meter of leg compression, per point")]
	public float springStrength = 80f;

	[Tooltip("damping on the vertical velocity at each point, kills bounce")]
	public float springDamping = 6f;

	[Tooltip("max upward acceleration one point is allowed to add")]
	public float springMaxAcceleration = 40f;

	[Tooltip("fraction of the max used to pull a corner back down when it sits above rest height, keeps it from floating over ledges")]
	public float pullDownFraction = 0.35f;

	[Tooltip("horizontal velocity damping while any leg finds ground. stands in for the foot friction the raised colliders no longer give, otherwise the body sways forever on the follow spring")]
	public float groundGrip = 8f;

	[Tooltip("angular velocity damping on all axes while grounded. planted feet resist twisting AND rocking, and this is what stops the follow torque and the upright torque from chattering against each other")]
	public float angularGrip = 6f;

	[Tooltip("multiplier for the Snatcher Rigidbody weight pressed into PhysGrabObjects through each grounded hoof. one means mass times gravity divided evenly across four legs")]
	public float physObjectFootWeightMultiplier = 1f;

	[Tooltip("seconds the physical bob target takes to ease toward the blended gait waveform")]
	public float gaitBobTargetSmoothTime = 0.09f;

	[Tooltip("maximum meters per second the eased body-height target may travel")]
	public float gaitBobTargetMaxSpeed = 3f;

	[Tooltip("extra center-of-mass acceleration per meter of missed body bob, layered over the four leg springs")]
	public float gaitBobBodyStrength = 220f;

	[Tooltip("maximum extra center-of-mass acceleration used to make the whole body follow the gait bob")]
	public float gaitBobBodyMaxAcceleration = 20f;

	[Tooltip("seconds the physical gait pitch target takes to ease toward the blended waveform")]
	public float gaitPitchTargetSmoothTime = 0.08f;

	[Tooltip("maximum degrees per second the eased gait pitch target may travel")]
	public float gaitPitchTargetMaxSpeed = 60f;

	public float gallopSpringStrength = 1200f;

	public float gallopSpringDamping = 42f;

	public float gallopMaxAcceleration = 180f;

	public float gallopTargetSmoothTime = 0.012f;

	public float gallopTargetMaxSpeed = 12f;

	public float hoofLandingForceTime = 0.1f;

	[Range(0f, 1f)]
	public float hoofLandingForceAtPoint = 0.35f;

	[Tooltip("pull a corner of the Rigidbody toward ground that its matching leg cannot currently reach")]
	public bool footingRecovery = true;

	[Tooltip("extra meters below the normal suspension probe used only to look for unreachable footing... this does not extend the hoof grounding ray")]
	public float footingRecoverySearchDistance = 0.8f;

	[Tooltip("reach deficit ignored before the corner starts pulling, preventing tiny solver errors from chattering")]
	public float footingRecoveryDeadZone = 0.04f;

	[Tooltip("reach deficit where the recovery pull reaches full strength")]
	public float footingRecoveryFullForceShortfall = 0.3f;

	[Tooltip("maximum combined acceleration from every unreachable leg.. the budget is shared so four legs cannot multiply it into a slam")]
	public float footingRecoveryMaxAcceleration = 12f;

	[Tooltip("how quickly each corner eases its recovery force in and out")]
	public float footingRecoveryResponse = 8f;

	public float missingFootingMaxAcceleration = 6f;

	[Range(0f, 2f)]
	public float missingFootingHorizontalPull = 0.8f;

	private float missingFootingWeight;

	[Tooltip("torque that steers the body toward the terrain-fit pitch, so all legs sit at their proper lengths on stairs and slopes")]
	public float uprightTorque = 0.6f;

	[Tooltip("degrees of error where the upright torque reaches full strength. below this it fades out, so it can't bang-bang around zero like an unclamped PhysFollowRotation does")]
	public float uprightTorqueDamping = 3f;

	[Tooltip("max degrees the body is allowed to pitch to fit the terrain")]
	public float maxTerrainPitch = 30f;

	private EnemyRigidbody enemyRigidbody;

	private EnemySnatcherVisuals snatcherVisuals;

	private BotSystemSpringPoseAnimatorWalk walkSystem;

	private LayerMask groundMask;

	private int physGrabLayerMask;

	private readonly RaycastHit[] suspensionHits = new RaycastHit[64];

	private readonly Dictionary<Collider, SuspensionGroundCache> suspensionGroundValidity = new Dictionary<Collider, SuspensionGroundCache>();

	private float referencesFindTimer;

	private float[] restDistances;

	private bool[] pointIsFront;

	private float wheelbase;

	private float frontErrorAverage;

	private float hindErrorAverage;

	private float frontGroundAverage;

	private float hindGroundAverage;

	private int frontGroundHits;

	private float frontSupportTimer;

	private int hindGroundHits;

	private float hindSupportTimer;

	private float smoothedBodyBobTarget;

	private float bodyBobTargetVelocity;

	private float smoothedGaitPitchTarget;

	private float gaitPitchTargetVelocity;

	private float bodyHeightOverride;

	private float bodyHeightOverrideTimer;

	private float jumpBodyHeightOverrideTimer;

	private float jumpBodyHeightTargetSmoothTime;

	private float jumpBodyHeightTargetMaxSpeed;

	private float jumpBodyHeightSpringStrength;

	private float jumpBodyHeightSpringDamping;

	private float jumpBodyHeightMaxAcceleration;

	private float jumpBodyHeightDampingMultiplier;

	private float jumpBodyHeightNormalWeight;

	private float jumpBodyHeightBaseline;

	private float jumpBodyHeightResponse;

	private float jumpGroundVelocityY;

	private BodyPitchSupport bodyPitchSupport;

	private float rearingPitchOverride;

	private float rearingTorqueOverride;

	private float rearingOverrideTimer;

	private float rearingBasePitch;

	private float neutralSuspensionCompression;

	private bool neutralSuspensionCompressionReady;

	private float[] footingRecoveryWeights;

	private Vector3[] footingRecoveryDirections;

	private Vector3[] footingRecoveryForcePoints;

	private bool[] footingRecoveryCandidates;

	private float[] hoofLandingImpulses;

	private float[] hoofLandingImpulseTimers;

	private int[] chainForPoint;

	internal float bodyBobTarget;

	internal float gaitPitchTarget;

	internal float bodyBobResponse;

	internal int groundContactCount;

	internal bool FrontSupportActive
	{
		get
		{
			if (base.isActiveAndEnabled)
			{
				return frontSupportTimer > 0f;
			}
			return false;
		}
	}

	internal bool HindSupportActive
	{
		get
		{
			if (base.isActiveAndEnabled)
			{
				return hindSupportTimer > 0f;
			}
			return false;
		}
	}

	private void Awake()
	{
		enemyRigidbody = GetComponent<EnemyRigidbody>();
		ReferencesFind(_force: true);
		physGrabLayerMask = SemiFunc.LayerMaskGetPhysGrabObject().value;
		groundMask = LayerMask.GetMask("Default") | physGrabLayerMask;
		restDistances = new float[suspensionPoints.Count];
		pointIsFront = new bool[suspensionPoints.Count];
		footingRecoveryWeights = new float[suspensionPoints.Count];
		footingRecoveryDirections = new Vector3[suspensionPoints.Count];
		footingRecoveryForcePoints = new Vector3[suspensionPoints.Count];
		footingRecoveryCandidates = new bool[suspensionPoints.Count];
		hoofLandingImpulses = new float[suspensionPoints.Count];
		hoofLandingImpulseTimers = new float[suspensionPoints.Count];
		float num = 0f;
		float num2 = 0f;
		int num3 = 0;
		int num4 = 0;
		for (int i = 0; i < suspensionPoints.Count; i++)
		{
			restDistances[i] = suspensionPoints[i].localPosition.y;
			pointIsFront[i] = suspensionPoints[i].localPosition.z > 0f;
			if (pointIsFront[i])
			{
				num += suspensionPoints[i].localPosition.z;
				num3++;
			}
			else
			{
				num2 += suspensionPoints[i].localPosition.z;
				num4++;
			}
		}
		if (num3 > 0)
		{
			num /= (float)num3;
		}
		if (num4 > 0)
		{
			num2 /= (float)num4;
		}
		wheelbase = Mathf.Max(0.1f, num - num2);
	}

	private void OnDisable()
	{
		FullReset();
	}

	internal void FullReset()
	{
		SuspensionInactiveReset();
		JumpBodyHeightReset();
		neutralSuspensionCompression = 0f;
		neutralSuspensionCompressionReady = false;
		jumpBodyHeightBaseline = 0f;
		frontErrorAverage = 0f;
		hindErrorAverage = 0f;
		frontGroundAverage = 0f;
		hindGroundAverage = 0f;
		frontGroundHits = 0;
		hindGroundHits = 0;
		rearingPitchOverride = 0f;
		rearingTorqueOverride = 0f;
		rearingOverrideTimer = 0f;
		rearingBasePitch = 0f;
		bodyPitchSupport = BodyPitchSupport.Hind;
		ResetHoofLandingImpulses();
		suspensionGroundValidity.Clear();
	}

	private void FixedUpdate()
	{
		frontSupportTimer = Mathf.Max(0f, frontSupportTimer - Time.fixedDeltaTime);
		hindSupportTimer = Mathf.Max(0f, hindSupportTimer - Time.fixedDeltaTime);
		BodyHeightOverrideTick();
		ReferencesFindTick();
		JumpBodyHeightOverrideTick();
		RearingOverrideTick();
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			SuspensionInactiveReset();
			return;
		}
		if ((bool)walkSystem)
		{
			walkSystem.GameplaySimulationOverride();
			if (!walkSystem.CullingSimulationActive)
			{
				SuspensionInactiveReset();
				return;
			}
		}
		if (SuspensionBlocked())
		{
			SuspensionInactiveReset();
			return;
		}
		float num = 0f;
		if (jumpBodyHeightOverrideTimer <= 0f && (bool)snatcherVisuals)
		{
			num = snatcherVisuals.RigidbodyBobTarget();
		}
		bodyBobTarget = num + bodyHeightOverride;
		gaitPitchTarget = (snatcherVisuals ? snatcherVisuals.RigidbodyPitchTarget() : 0f);
		GaitBobTargetTick();
		GaitPitchTargetTick();
		SuspensionForces();
		GaitBobBodyForce();
		ApplyPhysObjectFootWeight();
		TerrainAlignTorque();
		HoofLandingImpulseTick();
	}

	private void SuspensionInactiveReset()
	{
		frontSupportTimer = 0f;
		hindSupportTimer = 0f;
		bodyBobTarget = 0f;
		ResetGaitBob();
		ResetFootingRecovery();
		ResetPhysObjectFootWeight();
		ResetHoofLandingImpulses();
	}

	public void OverrideBodyHeight(float _height, float _time = 0.1f)
	{
		bodyHeightOverride = _height;
		bodyHeightOverrideTimer = Mathf.Max(bodyHeightOverrideTimer, _time);
	}

	internal void JumpBodyHeightBegin()
	{
		jumpBodyHeightOverrideTimer = 0f;
		jumpBodyHeightBaseline = (neutralSuspensionCompressionReady ? neutralSuspensionCompression : 0f);
		jumpBodyHeightResponse = 0f;
		jumpGroundVelocityY = 0f;
		jumpBodyHeightNormalWeight = 0f;
		smoothedBodyBobTarget = 0f;
		bodyBobTargetVelocity = 0f;
	}

	internal void OverrideJumpBodyHeight(float _height, float _springStrength, float _springDamping, float _maxAcceleration, float _dampingMultiplier, float _targetSmoothTime, float _targetMaxSpeed, float _time = 0.1f, float _normalSuspensionWeight = 0f)
	{
		if (jumpBodyHeightOverrideTimer <= 0f)
		{
			JumpBodyHeightBegin();
		}
		OverrideBodyHeight(_height, _time);
		jumpBodyHeightSpringStrength = Mathf.Max(0.1f, _springStrength);
		jumpBodyHeightSpringDamping = Mathf.Max(0f, _springDamping);
		jumpBodyHeightMaxAcceleration = Mathf.Max(0.1f, _maxAcceleration);
		jumpBodyHeightDampingMultiplier = Mathf.Clamp01(_dampingMultiplier);
		jumpBodyHeightNormalWeight = Mathf.Clamp01(_normalSuspensionWeight);
		jumpBodyHeightTargetSmoothTime = Mathf.Max(0.005f, _targetSmoothTime);
		jumpBodyHeightTargetMaxSpeed = Mathf.Max(0.1f, _targetMaxSpeed);
		jumpBodyHeightOverrideTimer = Mathf.Max(jumpBodyHeightOverrideTimer, _time);
	}

	internal void JumpBodyHeightReset()
	{
		jumpBodyHeightOverrideTimer = 0f;
		bodyHeightOverrideTimer = 0f;
		bodyHeightOverride = 0f;
		jumpBodyHeightResponse = 0f;
		jumpGroundVelocityY = 0f;
		jumpBodyHeightNormalWeight = 0f;
		smoothedBodyBobTarget = 0f;
		bodyBobTargetVelocity = 0f;
	}

	internal bool JumpBodyHeightSettled(float _heightTolerance, float _velocityTolerance)
	{
		if (jumpBodyHeightOverrideTimer <= 0f || groundContactCount <= 0)
		{
			return false;
		}
		float f = enemyRigidbody.rb.linearVelocity.y - jumpGroundVelocityY;
		_heightTolerance = Mathf.Max(0.001f, _heightTolerance);
		if (Mathf.Abs(smoothedBodyBobTarget) <= _heightTolerance && Mathf.Abs(jumpBodyHeightResponse) <= _heightTolerance)
		{
			return Mathf.Abs(f) <= Mathf.Max(0.01f, _velocityTolerance);
		}
		return false;
	}

	internal bool JumpLandingSupportConfigured()
	{
		if (suspensionPoints != null && suspensionPoints.Count > 0 && restDistances != null)
		{
			return restDistances.Length == suspensionPoints.Count;
		}
		return false;
	}

	internal bool JumpLandingSupport()
	{
		if ((bool)snatcherVisuals && (bool)snatcherVisuals.enemySnatcher && !snatcherVisuals.enemySnatcher.CeilingLandingAllowed)
		{
			return false;
		}
		if (!JumpLandingSupportConfigured())
		{
			return false;
		}
		for (int i = 0; i < suspensionPoints.Count; i++)
		{
			Transform transform = suspensionPoints[i];
			if (!transform)
			{
				continue;
			}
			float num = Mathf.Max(0.05f, restDistances[i]);
			float maxDistance = num + Mathf.Max(0.05f, extraDropDistance);
			float y = enemyRigidbody.rb.GetPointVelocity(transform.position).y;
			int num2 = Physics.RaycastNonAlloc(transform.position, Vector3.down, suspensionHits, maxDistance, groundMask, QueryTriggerInteraction.Ignore);
			for (int j = 0; j < num2; j++)
			{
				RaycastHit raycastHit = suspensionHits[j];
				if (!ValidSuspensionGround(raycastHit.collider) || Vector3.Dot(raycastHit.normal, Vector3.up) < 0.35f)
				{
					continue;
				}
				float num3 = (raycastHit.collider.attachedRigidbody ? raycastHit.collider.attachedRigidbody.GetPointVelocity(raycastHit.point).y : 0f);
				float num4 = y - num3;
				if (!(num4 > 0.1f))
				{
					float num5 = Mathf.Max(0f, (0f - num4) * Time.fixedDeltaTime);
					if (!(raycastHit.distance > num + num5 + 0.05f))
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	internal bool JumpLandingGroundPresent()
	{
		if ((bool)snatcherVisuals && (bool)snatcherVisuals.enemySnatcher && !snatcherVisuals.enemySnatcher.CeilingLandingAllowed)
		{
			return false;
		}
		if (!JumpLandingSupportConfigured())
		{
			return false;
		}
		for (int i = 0; i < suspensionPoints.Count; i++)
		{
			Transform transform = suspensionPoints[i];
			if (!transform)
			{
				continue;
			}
			float maxDistance = Mathf.Max(0.05f, restDistances[i]) + Mathf.Max(0.05f, extraDropDistance);
			int num = Physics.RaycastNonAlloc(transform.position, Vector3.down, suspensionHits, maxDistance, groundMask, QueryTriggerInteraction.Ignore);
			for (int j = 0; j < num; j++)
			{
				RaycastHit raycastHit = suspensionHits[j];
				if (ValidSuspensionGround(raycastHit.collider) && !(Vector3.Dot(raycastHit.normal, Vector3.up) < 0.35f))
				{
					return true;
				}
			}
		}
		return false;
	}

	public void OverrideRearingPitch(float _pitch, float _torque, float _time = 0.1f)
	{
		OverrideBodyPitch(_pitch, _torque, BodyPitchSupport.Hind, _time);
	}

	public void OverrideBackKickPitch(float _pitch, float _torque, float _time = 0.1f)
	{
		OverrideBodyPitch(_pitch, _torque, BodyPitchSupport.Front, _time);
	}

	private void OverrideBodyPitch(float _pitch, float _torque, BodyPitchSupport _support, float _time)
	{
		if ((bool)enemyRigidbody && (bool)enemyRigidbody.rb)
		{
			if (rearingOverrideTimer <= 0f || bodyPitchSupport != _support)
			{
				rearingBasePitch = Mathf.Clamp(Mathf.DeltaAngle(0f, enemyRigidbody.rb.rotation.eulerAngles.x), 0f - maxTerrainPitch, maxTerrainPitch);
			}
			bodyPitchSupport = _support;
			rearingPitchOverride = _pitch;
			rearingTorqueOverride = Mathf.Max(0.01f, _torque);
			rearingOverrideTimer = Mathf.Max(rearingOverrideTimer, _time);
		}
	}

	private bool BodyPitchPointUnsupported(int _pointIndex)
	{
		if (rearingOverrideTimer <= 0f)
		{
			return false;
		}
		if (bodyPitchSupport != BodyPitchSupport.Front)
		{
			return pointIsFront[_pointIndex];
		}
		return !pointIsFront[_pointIndex];
	}

	internal bool RearingLandingReady(float _pitchOffset, float _pitchTolerance, float _angularSpeedTolerance)
	{
		if (!enemyRigidbody || !enemyRigidbody.rb)
		{
			return true;
		}
		Rigidbody rb = enemyRigidbody.rb;
		float current = Mathf.DeltaAngle(0f, rb.rotation.eulerAngles.x);
		float target = rearingBasePitch + _pitchOffset;
		float num = Mathf.Abs(Mathf.DeltaAngle(current, target));
		float num2 = Mathf.Abs(Vector3.Dot(rb.angularVelocity, rb.transform.right)) * 57.29578f;
		if (num <= Mathf.Max(0.1f, _pitchTolerance))
		{
			return num2 <= Mathf.Max(0f, _angularSpeedTolerance);
		}
		return false;
	}

	internal void HoofLandingImpulse(int _chainIndex, float _velocity)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || _velocity <= 0f || !walkSystem || walkSystem.chains == null || _chainIndex < 0 || _chainIndex >= walkSystem.chains.Count || hoofLandingImpulses == null || hoofLandingImpulseTimers == null || hoofLandingImpulses.Length != suspensionPoints.Count || hoofLandingImpulseTimers.Length != suspensionPoints.Count)
		{
			return;
		}
		for (int i = 0; i < suspensionPoints.Count; i++)
		{
			if (ChainIndexForPoint(i) == _chainIndex)
			{
				if ((bool)suspensionPoints[i])
				{
					hoofLandingImpulses[i] = Mathf.Max(hoofLandingImpulses[i], _velocity);
					hoofLandingImpulseTimers[i] = Mathf.Max(hoofLandingImpulseTimers[i], Mathf.Max(0.02f, hoofLandingForceTime));
				}
				break;
			}
		}
	}

	private void HoofLandingImpulseTick()
	{
		if (hoofLandingImpulses == null || hoofLandingImpulseTimers == null || !enemyRigidbody || !enemyRigidbody.rb)
		{
			return;
		}
		Vector3 vector = ((Physics.gravity.sqrMagnitude > 1E-06f) ? Physics.gravity.normalized : Vector3.down);
		float num = Mathf.Max(0.02f, hoofLandingForceTime);
		float num2 = Mathf.Clamp01(hoofLandingForceAtPoint);
		for (int i = 0; i < hoofLandingImpulses.Length; i++)
		{
			float num3 = hoofLandingImpulses[i];
			float num4 = hoofLandingImpulseTimers[i];
			if (num3 <= 0f || num4 <= 0f || !suspensionPoints[i])
			{
				hoofLandingImpulses[i] = 0f;
				hoofLandingImpulseTimers[i] = 0f;
				continue;
			}
			float num5 = Mathf.Min(Time.fixedDeltaTime, num4) / Mathf.Max(0.0001f, Time.fixedDeltaTime);
			Vector3 vector2 = vector * (enemyRigidbody.rb.mass * num3 / num * num5);
			if (num2 < 1f)
			{
				enemyRigidbody.rb.AddForce(vector2 * (1f - num2), ForceMode.Force);
			}
			if (num2 > 0f)
			{
				enemyRigidbody.rb.AddForceAtPosition(vector2 * num2, suspensionPoints[i].position, ForceMode.Force);
			}
			hoofLandingImpulseTimers[i] = Mathf.Max(0f, num4 - Time.fixedDeltaTime);
			if (!(hoofLandingImpulseTimers[i] > 0f))
			{
				hoofLandingImpulses[i] = 0f;
			}
		}
	}

	private void ResetHoofLandingImpulses()
	{
		if (hoofLandingImpulses == null)
		{
			return;
		}
		for (int i = 0; i < hoofLandingImpulses.Length; i++)
		{
			hoofLandingImpulses[i] = 0f;
			if (hoofLandingImpulseTimers != null && i < hoofLandingImpulseTimers.Length)
			{
				hoofLandingImpulseTimers[i] = 0f;
			}
		}
	}

	private void BodyHeightOverrideTick()
	{
		if (bodyHeightOverrideTimer <= 0f)
		{
			bodyHeightOverride = 0f;
		}
		else
		{
			bodyHeightOverrideTimer -= Time.fixedDeltaTime;
		}
	}

	private void JumpBodyHeightOverrideTick()
	{
		if (!(jumpBodyHeightOverrideTimer <= 0f))
		{
			jumpBodyHeightOverrideTimer -= Time.fixedDeltaTime;
			if (!(jumpBodyHeightOverrideTimer > 0f))
			{
				jumpBodyHeightOverrideTimer = 0f;
				jumpBodyHeightResponse = 0f;
				jumpGroundVelocityY = 0f;
			}
		}
	}

	private void RearingOverrideTick()
	{
		if (rearingOverrideTimer <= 0f)
		{
			rearingPitchOverride = 0f;
			rearingTorqueOverride = 0f;
		}
		else
		{
			rearingOverrideTimer -= Time.fixedDeltaTime;
		}
	}

	private void ReferencesFindTick()
	{
		if (!snatcherVisuals || !walkSystem)
		{
			if (referencesFindTimer <= 0f)
			{
				ReferencesFind();
			}
			if (referencesFindTimer > 0f)
			{
				referencesFindTimer -= Time.fixedDeltaTime;
			}
		}
	}

	private void ReferencesFind(bool _force = false)
	{
		if ((!snatcherVisuals || !walkSystem) && (_force || !(referencesFindTimer > 0f)))
		{
			referencesFindTimer = 1f;
			if (!snatcherVisuals)
			{
				snatcherVisuals = FindMatchingVisuals();
			}
			if (!walkSystem && (bool)snatcherVisuals)
			{
				walkSystem = snatcherVisuals.walkSystem;
			}
		}
	}

	private EnemySnatcherVisuals FindMatchingVisuals()
	{
		Enemy enemy = (enemyRigidbody ? enemyRigidbody.enemy : null);
		EnemySnatcherVisuals[] componentsInChildren;
		if ((bool)enemy)
		{
			componentsInChildren = enemy.transform.root.GetComponentsInChildren<EnemySnatcherVisuals>(includeInactive: true);
			foreach (EnemySnatcherVisuals enemySnatcherVisuals in componentsInChildren)
			{
				if (enemySnatcherVisuals.enemy == enemy)
				{
					return enemySnatcherVisuals;
				}
			}
		}
		componentsInChildren = base.transform.root.GetComponentsInChildren<EnemySnatcherVisuals>(includeInactive: true);
		foreach (EnemySnatcherVisuals enemySnatcherVisuals2 in componentsInChildren)
		{
			if (!enemy || enemySnatcherVisuals2.enemy == enemy)
			{
				return enemySnatcherVisuals2;
			}
		}
		if ((bool)enemy)
		{
			componentsInChildren = Object.FindObjectsByType<EnemySnatcherVisuals>(FindObjectsInactive.Include, FindObjectsSortMode.None);
			foreach (EnemySnatcherVisuals enemySnatcherVisuals3 in componentsInChildren)
			{
				if (enemySnatcherVisuals3.enemy == enemy)
				{
					return enemySnatcherVisuals3;
				}
			}
		}
		return null;
	}

	private bool SuspensionBlocked()
	{
		if ((bool)snatcherVisuals && (bool)snatcherVisuals.enemySnatcher && snatcherVisuals.enemySnatcher.CeilingPhysicsActive)
		{
			return true;
		}
		if ((bool)snatcherVisuals && (bool)snatcherVisuals.enemySnatcher && snatcherVisuals.enemySnatcher.DeathActive)
		{
			return true;
		}
		if (enemyRigidbody.enemy.IsStunned())
		{
			return true;
		}
		if (enemyRigidbody.enemy.HasJump && enemyRigidbody.enemy.Jump.jumping)
		{
			return true;
		}
		if (enemyRigidbody.enemy.HasJump && enemyRigidbody.enemy.Jump.SnatcherLandingPending() && jumpBodyHeightOverrideTimer <= 0f)
		{
			return true;
		}
		if (enemyRigidbody.grabbed)
		{
			return true;
		}
		if (enemyRigidbody.frozen)
		{
			return true;
		}
		return false;
	}

	private void SuspensionForces()
	{
		float num = 0f;
		float num2 = 0f;
		int num3 = 0;
		int num4 = 0;
		float num5 = 0f;
		float num6 = 0f;
		int num7 = 0;
		float num8 = 0f;
		int num9 = 0;
		float num10 = 0f;
		frontGroundHits = 0;
		hindGroundHits = 0;
		groundContactCount = 0;
		for (int i = 0; i < suspensionPoints.Count; i++)
		{
			Transform transform = suspensionPoints[i];
			if (BodyPitchPointUnsupported(i))
			{
				FootingRecoveryCandidateTick(i, transform.position, _groundFound: false, Vector3.zero);
				continue;
			}
			float num11 = Mathf.Max(0.05f, restDistances[i]);
			float num12 = Mathf.Max(0.05f, num11 + smoothedBodyBobTarget);
			float rayDistance = Mathf.Max(num11, num12) + extraDropDistance;
			float num13 = 0f - extraDropDistance;
			_ = extraDropDistance;
			bool flag = false;
			float num14 = 0f;
			Collider _collider = null;
			float num15 = 0f;
			Vector3 _point = Vector3.zero;
			if (TryGetLegGround(i, transform.position, rayDistance, out _point, out _collider, out var _, out var _))
			{
				num15 = Mathf.Max(0f, transform.position.y - _point.y);
				num13 = num11 - num15;
				float num16 = num12 - num15;
				flag = true;
				num14 = _point.y;
				num7++;
				num8 += num13;
				num9++;
				float num17 = (((bool)_collider && (bool)_collider.attachedRigidbody) ? _collider.attachedRigidbody.GetPointVelocity(_point).y : 0f);
				num10 += num17;
				float num18 = enemyRigidbody.rb.GetPointVelocity(transform.position).y - num17;
				float num19 = springStrength;
				float num20 = springDamping;
				float num21 = springMaxAcceleration;
				float num22 = pullDownFraction;
				float t = GallopSuspensionWeight();
				int num23 = Mathf.Max(1, suspensionPoints.Count);
				num19 = Mathf.Lerp(num19, Mathf.Max(0f, gallopSpringStrength) / (float)num23, t);
				num20 = Mathf.Lerp(num20, Mathf.Max(0f, gallopSpringDamping) / (float)num23, t);
				num21 = Mathf.Lerp(num21, Mathf.Max(0f, gallopMaxAcceleration) / (float)num23, t);
				num22 = Mathf.Lerp(num22, 1f, t);
				if (jumpBodyHeightOverrideTimer > 0f)
				{
					int num24 = Mathf.Max(1, suspensionPoints.Count);
					num19 = Mathf.Lerp(jumpBodyHeightSpringStrength / (float)num24, springStrength, jumpBodyHeightNormalWeight);
					num20 = Mathf.Lerp(jumpBodyHeightSpringDamping * jumpBodyHeightDampingMultiplier / (float)num24, springDamping, jumpBodyHeightNormalWeight);
					num21 = Mathf.Lerp(jumpBodyHeightMaxAcceleration / (float)num24, springMaxAcceleration, jumpBodyHeightNormalWeight);
					num22 = Mathf.Lerp(1f, pullDownFraction, jumpBodyHeightNormalWeight);
				}
				float value = num16 * num19 - num18 * num20;
				value = Mathf.Clamp(value, (0f - num21) * num22, num21);
				Mathf.Clamp(num13 * springStrength - num18 * springDamping, (0f - springMaxAcceleration) * pullDownFraction, springMaxAcceleration);
				enemyRigidbody.rb.AddForceAtPosition(Vector3.up * value, transform.position, ForceMode.Acceleration);
			}
			bool flag2 = flag;
			Vector3 _point2 = _point;
			if (!flag2 && footingRecovery && footingRecoverySearchDistance > 0f)
			{
				flag2 = (bool)walkSystem && walkSystem.TryFindFootingBeyondHoof(ChainIndexForPoint(i), footingRecoverySearchDistance, out _point2, out var _);
			}
			FootingRecoveryCandidateTick(i, transform.position, flag2, _point2);
			if (pointIsFront[i])
			{
				num += num13;
				num3++;
				if (flag)
				{
					num5 += num14;
					frontGroundHits++;
				}
			}
			else
			{
				num2 += num13;
				num4++;
				if (flag)
				{
					num6 += num14;
					hindGroundHits++;
				}
			}
		}
		if (frontGroundHits > 0)
		{
			frontSupportTimer = 0.1f;
		}
		if (hindGroundHits > 0)
		{
			hindSupportTimer = 0.1f;
		}
		ApplyFootingRecoveryForces();
		frontErrorAverage = ((num3 > 0) ? (num / (float)num3) : 0f);
		hindErrorAverage = ((num4 > 0) ? (num2 / (float)num4) : 0f);
		frontGroundAverage = ((frontGroundHits > 0) ? (num5 / (float)frontGroundHits) : 0f);
		hindGroundAverage = ((hindGroundHits > 0) ? (num6 / (float)hindGroundHits) : 0f);
		groundContactCount = num7;
		jumpGroundVelocityY = ((num7 > 0) ? (num10 / (float)num7) : 0f);
		if (num9 > 0)
		{
			float num25 = num8 / (float)num9;
			if (!neutralSuspensionCompressionReady)
			{
				neutralSuspensionCompression = num25;
				neutralSuspensionCompressionReady = true;
				if (jumpBodyHeightOverrideTimer > 0f)
				{
					jumpBodyHeightBaseline = num25;
				}
			}
			else if (jumpBodyHeightOverrideTimer <= 0f)
			{
				float num26 = ((Mathf.Abs(smoothedBodyBobTarget) < 0.005f) ? 8f : 0.5f);
				float t2 = 1f - Mathf.Exp((0f - num26) * Time.fixedDeltaTime);
				neutralSuspensionCompression = Mathf.Lerp(neutralSuspensionCompression, num25, t2);
			}
			float num27 = ((jumpBodyHeightOverrideTimer > 0f) ? jumpBodyHeightBaseline : neutralSuspensionCompression);
			bodyBobResponse = num27 - num25;
			jumpBodyHeightResponse = bodyBobResponse;
		}
		else
		{
			bodyBobResponse = 0f;
			jumpBodyHeightResponse = 0f;
		}
		GroundGrip(num7);
	}

	private void FootingRecoveryCandidateTick(int _index, Vector3 _forcePoint, bool _groundFound, Vector3 _groundPoint)
	{
		if (footingRecoveryWeights == null || _index < 0 || _index >= footingRecoveryWeights.Length)
		{
			return;
		}
		float target = 0f;
		footingRecoveryForcePoints[_index] = _forcePoint;
		if ((footingRecovery & _groundFound) && (bool)walkSystem && walkSystem.TryGetLegReachShortfall(ChainIndexForPoint(_index), _groundPoint, out var _legOrigin, out var _, out var _shortfall))
		{
			Vector3 vector = _groundPoint - _legOrigin;
			if (vector.sqrMagnitude > 1E-06f && Vector3.Dot(vector.normalized, Vector3.down) > 0.1f)
			{
				footingRecoveryDirections[_index] = vector.normalized;
				float num = Mathf.Max(0f, footingRecoveryDeadZone);
				float num2 = ((footingRecoveryWeights[_index] > 0.001f) ? (num * 0.5f) : num);
				if (_shortfall > num2)
				{
					target = Mathf.InverseLerp(num2, Mathf.Max(num2 + 0.001f, footingRecoveryFullForceShortfall), _shortfall);
				}
			}
		}
		if (footingRecovery && (bool)walkSystem)
		{
			float num3 = walkSystem.CompactFootingPull(ChainIndexForPoint(_index), out var _direction);
			if (num3 > 0f)
			{
				target = num3;
				footingRecoveryDirections[_index] = (_direction * Mathf.Max(0f, missingFootingHorizontalPull) + Vector3.down).normalized;
			}
		}
		footingRecoveryWeights[_index] = Mathf.MoveTowards(footingRecoveryWeights[_index], target, Mathf.Max(0.01f, footingRecoveryResponse) * Time.fixedDeltaTime);
		footingRecoveryCandidates[_index] = footingRecoveryWeights[_index] > 0.001f && footingRecoveryDirections[_index].sqrMagnitude > 0.5f;
	}

	private void ApplyFootingRecoveryForces()
	{
		missingFootingWeight = 0f;
		if (!footingRecovery || footingRecoveryWeights == null || !enemyRigidbody || !enemyRigidbody.rb)
		{
			return;
		}
		float num = 0f;
		for (int i = 0; i < footingRecoveryWeights.Length; i++)
		{
			if (footingRecoveryCandidates[i] && !BodyPitchPointUnsupported(i))
			{
				num += footingRecoveryWeights[i];
			}
		}
		if (num <= 0.001f)
		{
			return;
		}
		float num2 = Mathf.Max(1f, num);
		float num3 = Mathf.Max(0f, footingRecoveryMaxAcceleration);
		for (int j = 0; j < footingRecoveryWeights.Length; j++)
		{
			if (footingRecoveryCandidates[j] && !BodyPitchPointUnsupported(j))
			{
				float num4 = (walkSystem ? walkSystem.CompactFootingPull(ChainIndexForPoint(j), out var _) : 0f);
				missingFootingWeight = Mathf.Clamp01(missingFootingWeight + num4);
				float num5 = ((num4 > 0f) ? Mathf.Min(num3, Mathf.Max(0f, missingFootingMaxAcceleration)) : num3) * footingRecoveryWeights[j] / num2;
				enemyRigidbody.rb.AddForceAtPosition(footingRecoveryDirections[j] * num5, footingRecoveryForcePoints[j], ForceMode.Acceleration);
			}
		}
		if (missingFootingWeight > 0.05f)
		{
			enemyRigidbody.DisableFollowPosition(0.1f, 3f);
			enemyRigidbody.WarpDisable(0.1f);
		}
	}

	private bool TryGetLegGround(int _index, Vector3 _origin, float _rayDistance, out Vector3 _point, out Collider _collider, out bool _usedLegSupport, out bool _usedDirectSupport)
	{
		_point = Vector3.zero;
		_collider = null;
		_usedLegSupport = false;
		_usedDirectSupport = false;
		int num = ChainIndexForPoint(_index);
		Vector3 _normal;
		if ((bool)walkSystem && num >= 0 && num < walkSystem.chains.Count)
		{
			BotSystemSpringPoseAnimatorWalk.WalkChain walkChain = walkSystem.chains[num];
			if (walkSystem.CompactFootingOwnsChain(walkChain))
			{
				if (walkChain.compactFootingState != BotSystemSpringPoseAnimatorWalk.CompactFootingState.Supported)
				{
					return false;
				}
				if (!walkSystem.TryGetStableGroundContact(num, out _point, out _normal, out _collider))
				{
					return false;
				}
				float num2 = _origin.y - _point.y;
				_usedLegSupport = num2 >= -0.05f && num2 <= _rayDistance + 0.1f;
				return _usedLegSupport;
			}
		}
		Vector3 _point2 = Vector3.zero;
		Collider _collider2 = null;
		bool flag = false;
		if ((bool)walkSystem && walkSystem.TryGetStableGroundContact(ChainIndexForPoint(_index), out _point2, out _normal, out _collider2))
		{
			float num3 = _origin.y - _point2.y;
			flag = num3 >= -0.05f && num3 <= _rayDistance + 0.1f;
		}
		bool flag2 = TryGetDirectGround(_origin, _rayDistance, out var _point3, out var _collider3);
		if (flag & flag2)
		{
			if (IsPhysGrabGround(_collider2) && _point2.y > _point3.y + 0.005f)
			{
				_point = _point2;
				_collider = _collider2;
				_usedLegSupport = true;
			}
			else
			{
				_point = _point3;
				_collider = _collider3;
				_usedDirectSupport = true;
			}
			return true;
		}
		if (flag)
		{
			_point = _point2;
			_collider = _collider2;
			_usedLegSupport = true;
			return true;
		}
		if (flag2)
		{
			_point = _point3;
			_collider = _collider3;
			_usedDirectSupport = true;
			return true;
		}
		return false;
	}

	private bool TryGetDirectGround(Vector3 _origin, float _rayDistance, out Vector3 _point, out Collider _collider)
	{
		_point = Vector3.zero;
		_collider = null;
		float num = float.MaxValue;
		int num2 = Physics.RaycastNonAlloc(_origin, Vector3.down, suspensionHits, _rayDistance, groundMask, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < num2; i++)
		{
			RaycastHit raycastHit = suspensionHits[i];
			if (!(raycastHit.distance >= num) && ValidSuspensionGround(raycastHit.collider) && !(Vector3.Dot(raycastHit.normal, Vector3.up) < 0.35f))
			{
				num = raycastHit.distance;
				_point = raycastHit.point;
				_collider = raycastHit.collider;
			}
		}
		return num < float.MaxValue;
	}

	private bool ValidSuspensionGround(Collider _collider)
	{
		if (!_collider || !_collider.enabled || _collider.isTrigger || !_collider.gameObject.activeInHierarchy)
		{
			return false;
		}
		Transform root = _collider.transform.root;
		Rigidbody attachedRigidbody = _collider.attachedRigidbody;
		if (attachedRigidbody == enemyRigidbody.rb)
		{
			return false;
		}
		if (suspensionGroundValidity.TryGetValue(_collider, out var value) && value.root == root && value.attachedRigidbody == attachedRigidbody)
		{
			return value.valid;
		}
		bool flag = !_collider.GetComponentInParent<EnemyRigidbody>();
		suspensionGroundValidity[_collider] = new SuspensionGroundCache
		{
			root = root,
			attachedRigidbody = attachedRigidbody,
			valid = flag
		};
		return flag;
	}

	private bool IsPhysGrabGround(Collider _collider)
	{
		if (!_collider)
		{
			return false;
		}
		return (physGrabLayerMask & (1 << _collider.gameObject.layer)) != 0;
	}

	private int ChainIndexForPoint(int _pointIndex)
	{
		if (chainForPoint == null || chainForPoint.Length != suspensionPoints.Count)
		{
			BuildChainMap();
		}
		if (chainForPoint == null || _pointIndex < 0 || _pointIndex >= chainForPoint.Length)
		{
			return _pointIndex;
		}
		return chainForPoint[_pointIndex];
	}

	private void BuildChainMap()
	{
		if (!walkSystem || walkSystem.chains == null || walkSystem.chains.Count == 0)
		{
			return;
		}
		chainForPoint = new int[suspensionPoints.Count];
		bool[] array = new bool[walkSystem.chains.Count];
		for (int i = 0; i < suspensionPoints.Count; i++)
		{
			chainForPoint[i] = Mathf.Min(i, walkSystem.chains.Count - 1);
			if (!suspensionPoints[i])
			{
				continue;
			}
			float num = float.MaxValue;
			int num2 = -1;
			for (int j = 0; j < walkSystem.chains.Count; j++)
			{
				if (array[j])
				{
					continue;
				}
				BotSystemSpringPoseAnimatorWalk.WalkChain walkChain = walkSystem.chains[j];
				if (walkChain != null && walkChain.bones != null && walkChain.bones.Count != 0 && (bool)walkChain.bones[0])
				{
					Vector3 vector = walkChain.bones[0].position - suspensionPoints[i].position;
					vector.y = 0f;
					if (!(vector.sqrMagnitude >= num))
					{
						num = vector.sqrMagnitude;
						num2 = j;
					}
				}
			}
			if (num2 >= 0)
			{
				chainForPoint[i] = num2;
				array[num2] = true;
			}
		}
	}

	private void ApplyPhysObjectFootWeight()
	{
		ResetPhysObjectFootWeight();
		if (!walkSystem || !enemyRigidbody || !enemyRigidbody.rb || physObjectFootWeightMultiplier <= 0f)
		{
			return;
		}
		Vector3 gravity = Physics.gravity;
		if (gravity.sqrMagnitude <= 1E-06f)
		{
			return;
		}
		float num = enemyRigidbody.rb.mass * gravity.magnitude * physObjectFootWeightMultiplier / 4f;
		Vector3 normalized = gravity.normalized;
		for (int i = 0; i < walkSystem.chains.Count; i++)
		{
			if (walkSystem.TryGetGroundedPhysGrabContact(i, out var _point, out var _rigidbody, out var _weight) && (bool)_rigidbody && !_rigidbody.isKinematic && !(_rigidbody == enemyRigidbody.rb))
			{
				if (_rigidbody.TryGetComponent<PhysGrabObjectImpactDetector>(out var component))
				{
					component.OverrideEnemyInvestigateDisable();
				}
				float num2 = num * _weight;
				_rigidbody.AddForceAtPosition(normalized * num2, _point, ForceMode.Force);
			}
		}
	}

	private void ResetPhysObjectFootWeight()
	{
	}

	private float GallopSuspensionWeight()
	{
		if (jumpBodyHeightOverrideTimer > 0f || !snatcherVisuals)
		{
			return 0f;
		}
		return snatcherVisuals.RigidbodyGallopStyleWeight();
	}

	private void GaitBobTargetTick()
	{
		float num = ((jumpBodyHeightOverrideTimer > 0f) ? jumpBodyHeightTargetSmoothTime : Mathf.Lerp(gaitBobTargetSmoothTime, gallopTargetSmoothTime, GallopSuspensionWeight()));
		float num2 = ((jumpBodyHeightOverrideTimer > 0f) ? jumpBodyHeightTargetMaxSpeed : Mathf.Lerp(gaitBobTargetMaxSpeed, gallopTargetMaxSpeed, GallopSuspensionWeight()));
		smoothedBodyBobTarget = Mathf.SmoothDamp(smoothedBodyBobTarget, bodyBobTarget, ref bodyBobTargetVelocity, Mathf.Max(0.005f, num), Mathf.Max(0.1f, num2), Time.fixedDeltaTime);
	}

	private void GaitBobBodyForce()
	{
		if (!(jumpBodyHeightOverrideTimer > 0f) && (bool)walkSystem && !(walkSystem.walkWeight <= 0.001f) && groundContactCount > 0)
		{
			float num = smoothedBodyBobTarget - bodyBobResponse;
			float num2 = Mathf.Max(0f, gaitBobBodyMaxAcceleration);
			float num3 = Mathf.Clamp(num * Mathf.Max(0f, gaitBobBodyStrength), 0f - num2, num2);
			enemyRigidbody.rb.AddForce(Vector3.up * (num3 * (1f - GallopSuspensionWeight())), ForceMode.Acceleration);
		}
	}

	private void GaitPitchTargetTick()
	{
		smoothedGaitPitchTarget = Mathf.SmoothDamp(smoothedGaitPitchTarget, gaitPitchTarget, ref gaitPitchTargetVelocity, Mathf.Max(0.01f, Mathf.Lerp(gaitPitchTargetSmoothTime, 0.035f, GallopSuspensionWeight())), Mathf.Max(1f, Mathf.Lerp(gaitPitchTargetMaxSpeed, 150f, GallopSuspensionWeight())), Time.fixedDeltaTime);
	}

	private void ResetGaitBob()
	{
		smoothedBodyBobTarget = 0f;
		bodyBobTargetVelocity = 0f;
		smoothedGaitPitchTarget = 0f;
		gaitPitchTargetVelocity = 0f;
		gaitPitchTarget = 0f;
		bodyBobResponse = 0f;
		groundContactCount = 0;
	}

	private void ResetFootingRecovery()
	{
		missingFootingWeight = 0f;
		if (footingRecoveryWeights != null)
		{
			for (int i = 0; i < footingRecoveryWeights.Length; i++)
			{
				footingRecoveryWeights[i] = 0f;
				footingRecoveryDirections[i] = Vector3.zero;
				footingRecoveryForcePoints[i] = Vector3.zero;
				footingRecoveryCandidates[i] = false;
			}
		}
	}

	private void GroundGrip(int _groundedCount)
	{
		if (_groundedCount > 0)
		{
			Vector3 linearVelocity = enemyRigidbody.rb.linearVelocity;
			linearVelocity.y = 0f;
			enemyRigidbody.rb.AddForce(-linearVelocity * groundGrip * (1f - missingFootingWeight * 0.5f), ForceMode.Acceleration);
			enemyRigidbody.rb.AddTorque(-enemyRigidbody.rb.angularVelocity * angularGrip * (1f - missingFootingWeight * 0.5f), ForceMode.Acceleration);
		}
	}

	private void TerrainAlignTorque()
	{
		float x;
		if (rearingOverrideTimer > 0f)
		{
			x = rearingBasePitch + rearingPitchOverride;
		}
		else
		{
			x = ((frontGroundHits <= 0 || hindGroundHits <= 0) ? (Mathf.DeltaAngle(0f, enemyRigidbody.rb.rotation.eulerAngles.x) - Mathf.Atan2(frontErrorAverage - hindErrorAverage, wheelbase) * 57.29578f) : ((0f - Mathf.Atan2(frontGroundAverage - hindGroundAverage, wheelbase)) * 57.29578f));
			x = Mathf.Clamp(x + smoothedGaitPitchTarget, 0f - maxTerrainPitch, maxTerrainPitch);
		}
		Quaternion targetRotation = Quaternion.Euler(x, enemyRigidbody.rb.rotation.eulerAngles.y, 0f);
		float num = Quaternion.Angle(enemyRigidbody.transform.rotation, targetRotation);
		float num2 = ((rearingOverrideTimer > 0f) ? rearingTorqueOverride : uprightTorque) * Mathf.Clamp(num / Mathf.Max(0.1f, uprightTorqueDamping), 0f, 1f);
		num2 *= 1f - missingFootingWeight * 0.65f;
		if (!(num2 <= 0f))
		{
			Vector3 vector = SemiFunc.PhysFollowRotation(enemyRigidbody.transform, targetRotation, enemyRigidbody.rb, num2);
			if ((bool)snatcherVisuals && (bool)snatcherVisuals.enemySnatcher && (snatcherVisuals.enemySnatcher.currentState == EnemySnatcher.State.BackKickTurn || snatcherVisuals.enemySnatcher.FrontPunchActive))
			{
				vector = Vector3.ProjectOnPlane(vector, Vector3.up);
			}
			enemyRigidbody.rb.AddTorque(vector, ForceMode.Impulse);
		}
	}
}
