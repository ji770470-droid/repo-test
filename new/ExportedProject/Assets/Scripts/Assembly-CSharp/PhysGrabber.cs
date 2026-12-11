using System;
using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.InputSystem;

public class PhysGrabber : MonoBehaviour, IPunObservable
{
	[Serializable]
	public class GamepadGrabCursor
	{
		[Range(0f, 50f)]
		public float horizontalPaddingPercent = 28f;

		[Range(0f, 50f)]
		public float verticalPaddingPercent = 15f;

		[Min(0f)]
		public float moveSpeed = 10f;

		[Min(0.1f)]
		public float returnSpeed = 5f;

		[Min(0f)]
		public float meleeVerticalRotationMultiplier = 2f;

		[Range(0f, 60f)]
		public float meleeVerticalRotationLimit = 60f;

		[Min(0f)]
		public float meleeHorizontalRotationMultiplier = 2f;

		[Range(0f, 60f)]
		public float meleeHorizontalRotationLimit = 60f;

		private Vector2 position;

		public Vector2 offset { get; private set; }

		public void Tick(Vector2 input, float deltaTime, float percent = 70f, float speedPercent = 50f, float speedMultiplier = 1f)
		{
			if (percent <= 0f || speedPercent <= 0f)
			{
				Reset();
				return;
			}
			float num = Mathf.Max(returnSpeed, 0.1f);
			float num2 = Mathf.Clamp(speedPercent, 0f, 100f) * 0.02f * Mathf.Max(0f, speedMultiplier);
			float num3 = Mathf.Max(0f, deltaTime);
			float t = 1f - Mathf.Exp((0f - num) * num3 * num2);
			float num4 = Mathf.Max(0f, moveSpeed) / num;
			Vector2 vector = Vector2.ClampMagnitude(input, 1f) * num4;
			position = Vector2.Lerp(position, vector, t);
			if (input.sqrMagnitude == 0f && position.sqrMagnitude < 1E-06f)
			{
				position = Vector2.zero;
			}
			float num5 = Mathf.Sqrt(1f + position.sqrMagnitude);
			Vector2 vector2 = position / num5;
			Vector2 vector3 = EllipseSizeGet(percent);
			offset = Vector2.Scale(vector2, vector3);
		}

		public Vector2 EllipseSizeGet(float percent = 70f)
		{
			float x = Mathf.Clamp(horizontalPaddingPercent, 0f, 50f) * 0.01f;
			float y = Mathf.Clamp(verticalPaddingPercent, 0f, 50f) * 0.01f;
			Vector2 vector = new Vector2(x, y);
			Vector2 vector2 = new Vector2(0.5f - vector.x, 0.5f - vector.y);
			float num = Mathf.Clamp(percent, 0f, 100f);
			if (num <= 70f)
			{
				float num2 = num / 70f;
				return vector2 * num2;
			}
			Vector2 vector3 = Vector2.one * 0.5f;
			float t = (num - 70f) / 30f;
			return Vector2.Lerp(vector2, vector3, t);
		}

		public Vector3 DirectionGet(Vector3 forward, Vector3 right, Vector3 up, float fieldOfView, float aspect)
		{
			float num = Mathf.Tan(Mathf.Clamp(fieldOfView, 1f, 170f) * (MathF.PI / 180f) * 0.5f);
			float num2 = Mathf.Max(aspect, 0.1f);
			float num3 = offset.x * 2f * num * num2;
			float num4 = offset.y * 2f * num;
			return (forward + right * num3 + up * num4).normalized;
		}

		public Vector2 ClimbInputGet()
		{
			float num = Mathf.Max(0f, moveSpeed) / Mathf.Max(returnSpeed, 0.1f);
			if (num <= 0.0001f)
			{
				return Vector2.zero;
			}
			return Vector2.ClampMagnitude(position / num, 1f);
		}

		public float MeleePitchGet(float fieldOfView)
		{
			float num = Mathf.Tan(Mathf.Clamp(fieldOfView, 1f, 170f) * (MathF.PI / 180f) * 0.5f);
			float num2 = (0f - Mathf.Atan(offset.y * 2f * num)) * 57.29578f;
			float num3 = Mathf.Max(0f, meleeVerticalRotationMultiplier);
			float num4 = Mathf.Clamp(meleeVerticalRotationLimit, 0f, 60f);
			return Mathf.Clamp(num2 * num3, 0f - num4, num4);
		}

		public float MeleeYawGet(float fieldOfView, float aspect)
		{
			float num = Mathf.Tan(Mathf.Clamp(fieldOfView, 1f, 170f) * (MathF.PI / 180f) * 0.5f);
			float num2 = Mathf.Max(aspect, 0.1f);
			float num3 = Mathf.Atan(offset.x * 2f * num * num2) * 57.29578f;
			float num4 = Mathf.Max(0f, meleeHorizontalRotationMultiplier);
			float num5 = Mathf.Clamp(meleeHorizontalRotationLimit, 0f, 60f);
			return Mathf.Clamp(num3 * num4, 0f - num5, num5);
		}

		public void Reset()
		{
			position = Vector2.zero;
			offset = Vector2.zero;
		}
	}

	public class ClimbSwing
	{
		private Vector3 direction;

		private Vector3 angularVelocity;

		private Vector3 right;

		private Vector3 up;

		public float Length { get; private set; }

		public void Reset(Vector3 playerOffset, Vector3 viewRight, Vector3 viewUp, Vector3 playerVelocity)
		{
			Length = Mathf.Max(playerOffset.magnitude, 0.01f);
			direction = ((playerOffset.sqrMagnitude > 0.0001f) ? playerOffset.normalized : Vector3.back);
			angularVelocity = Vector3.Cross(playerOffset, playerVelocity) / Mathf.Max(playerOffset.sqrMagnitude, 0.0625f);
			right = Vector3.ProjectOnPlane(viewRight, direction);
			if (right.sqrMagnitude < 0.0001f)
			{
				right = Vector3.Cross(direction, viewUp);
			}
			if (right.sqrMagnitude < 0.0001f)
			{
				right = Vector3.ProjectOnPlane(Vector3.right, direction);
			}
			if (right.sqrMagnitude < 0.0001f)
			{
				right = Vector3.ProjectOnPlane(Vector3.forward, direction);
			}
			right.Normalize();
			up = Vector3.Cross(right, direction).normalized;
		}

		public void LengthUpdate(Vector3 playerOffset)
		{
			float length = Mathf.Max(playerOffset.magnitude, 0.01f);
			angularVelocity *= Mathf.Max(Length, 0.25f) / Mathf.Max(length, 0.25f);
			Length = length;
		}

		public void Tick(Vector2 lead, Vector3 playerOffset, float speed, float response, float coastDamping, float deltaTime)
		{
			LengthUpdate(playerOffset);
			float num = Mathf.Max(0f, deltaTime);
			if (!(num <= 0f))
			{
				int num2 = Mathf.Max(1, Mathf.CeilToInt(num * 120f));
				float deltaTime2 = num / (float)num2;
				for (int i = 0; i < num2; i++)
				{
					Step(lead, playerOffset, speed, response, coastDamping, deltaTime2);
				}
			}
		}

		private void Step(Vector2 lead, Vector3 playerOffset, float speed, float response, float coastDamping, float deltaTime)
		{
			Vector2 vector = Vector2.ClampMagnitude(lead, 1f);
			float num = Mathf.Max(0f, speed) / Mathf.Max(Length, 0.25f);
			Vector3 vector2 = (up * vector.x - right * vector.y) * num;
			float num2 = Mathf.Lerp(Mathf.Max(0f, coastDamping), Mathf.Max(0f, response), vector.magnitude);
			float num3 = 1f - Mathf.Exp((0f - num2) * deltaTime);
			Vector3 vector3 = angularVelocity * deltaTime;
			if (num2 > 0.0001f)
			{
				vector3 = vector2 * deltaTime + (angularVelocity - vector2) * (num3 / num2);
			}
			angularVelocity = Vector3.Lerp(angularVelocity, vector2, num3);
			vector3 = Vector3.ClampMagnitude(vector3, MathF.PI / 2f);
			Vector3 rhs = RotateGet(direction, vector3);
			if (playerOffset.sqrMagnitude > 0.0001f)
			{
				Vector3 normalized = playerOffset.normalized;
				float num4 = Mathf.Min(Vector3.Dot(normalized, direction), Mathf.Cos(1.3089969f));
				if (Vector3.Dot(normalized, rhs) < num4)
				{
					float num5 = 0f;
					float num6 = 1f;
					for (int i = 0; i < 10; i++)
					{
						float num7 = (num5 + num6) * 0.5f;
						Vector3 rhs2 = RotateGet(direction, vector3 * num7);
						if (Vector3.Dot(normalized, rhs2) >= num4)
						{
							num5 = num7;
						}
						else
						{
							num6 = num7;
						}
					}
					rhs = RotateGet(direction, vector3 * num5);
				}
			}
			direction = rhs;
		}

		private static Vector3 RotateGet(Vector3 value, Vector3 rotation)
		{
			float magnitude = rotation.magnitude;
			if (magnitude < 1E-06f)
			{
				return value;
			}
			Vector3 vector = rotation / magnitude;
			float num = Mathf.Cos(magnitude);
			return (value * num + Vector3.Cross(vector, value) * Mathf.Sin(magnitude) + vector * Vector3.Dot(vector, value) * (1f - num)).normalized;
		}

		public void VelocityReset()
		{
			angularVelocity = Vector3.zero;
		}

		public Vector3 DirectionGet()
		{
			return direction;
		}
	}

	private enum ColorState
	{
		Orange = 0,
		Green = 1,
		Purple = 2,
		Blue = 3
	}

	public enum GrabState
	{
		None = 0,
		Phys = 1,
		Heal = 2,
		Static = 3,
		Climb = 4
	}

	public class DiscoverSkip
	{
		public Transform transform;

		public float timer;
	}

	public GamepadGrabCursor gamepadGrabCursor = new GamepadGrabCursor();

	[Min(0f)]
	public float climbForceMultiplier = 1f;

	[Min(0f)]
	public float climbPushPullSpeed = 12f;

	[Min(0f)]
	public float climbSwingResponse = 12f;

	[Min(0f)]
	public float climbSwingCoastDamping = 1.2f;

	[Min(0f)]
	public float climbSwingDamping = 0.4f;

	[Min(0f)]
	public float climbCameraFollowStrength = 0.6f;

	[Range(0f, 1f)]
	public float climbCameraInputMultiplier = 0.2f;

	[Min(0f)]
	public float climbCameraFollowMaxSpeed = 20f;

	[Range(0f, 90f)]
	public float climbCameraFollowDeadZone = 8f;

	[Range(0f, 1f)]
	public float climbCameraVerticalInfluence = 0.5f;

	[Range(0f, 60f)]
	public float climbCameraPitchLimit = 45f;

	private readonly ClimbSwing climbSwing = new ClimbSwing();

	private int climbSwingRevision = -1;

	private Vector3 climbCameraDirection;

	private float gamepadMeleePitch;

	private float gamepadMeleePitchTarget;

	private float gamepadMeleeYaw;

	private float gamepadMeleeYawTarget;

	private ItemMelee grabbedMelee;

	private Camera playerCamera;

	[HideInInspector]
	public float grabRange = 4f;

	[HideInInspector]
	public float grabReleaseDistance = 8f;

	public static PhysGrabber instance;

	[Space]
	[HideInInspector]
	public float minDistanceFromPlayer = 1f;

	[HideInInspector]
	public float maxDistanceFromPlayer = 2.5f;

	private float minDistanceFromPlayerOriginal = 1f;

	[Space]
	public PhysGrabBeam physGrabBeamComponent;

	public GameObject physGrabBeam;

	private PhysGrabBeam physGrabBeamScript;

	public Transform physGrabPoint;

	public Transform physGrabPointPuller;

	public Transform physGrabPointPlane;

	public Transform climbStickTransform;

	public Transform climbTargetPositionTransform;

	internal GameObject physGrabPointVisual1;

	private GameObject physGrabPointVisual2;

	internal Vector3 grabbedcObjectPrevCamRelForward;

	internal Vector3 grabbedObjectPrevCamRelUp;

	internal PhysGrabObject grabbedPhysGrabObject;

	internal int grabbedPhysGrabObjectColliderID;

	internal Collider grabbedPhysGrabObjectCollider;

	internal StaticGrabObject grabbedStaticGrabObject;

	internal Rigidbody grabbedObject;

	[HideInInspector]
	public Transform grabbedObjectTransform;

	[HideInInspector]
	public float physGrabPointPullerDampen = 80f;

	[HideInInspector]
	public float springConstant = 0.9f;

	[HideInInspector]
	public float dampingConstant = 0.5f;

	[HideInInspector]
	public float forceConstant = 4f;

	[HideInInspector]
	public float forceMax = 4f;

	internal bool physGrabBeamActive;

	[HideInInspector]
	public PhotonView photonView;

	[HideInInspector]
	public bool isLocal;

	[HideInInspector]
	public bool grabbed;

	internal float grabDisableTimer;

	internal int grabRevision;

	[HideInInspector]
	public Vector3 physGrabPointPosition;

	[HideInInspector]
	public Vector3 physGrabPointPullerPosition;

	[HideInInspector]
	public PlayerAvatar playerAvatar;

	[HideInInspector]
	public Vector3 localGrabPosition;

	[HideInInspector]
	public Vector3 cameraRelativeGrabbedForward;

	[HideInInspector]
	public Vector3 cameraRelativeGrabbedUp;

	[HideInInspector]
	public Vector3 cameraRelativeGrabbedRight;

	private Transform physGrabPointVisualRotate;

	[HideInInspector]
	public Transform physGrabPointVisualGrid;

	[HideInInspector]
	public GameObject physGrabPointVisualGridObject;

	private List<GameObject> physGrabPointVisualGridObjects = new List<GameObject>();

	private float overrideMinimumGrabDistance;

	private float overrideMinimumGrabDistanceTimer;

	internal Vector3 currentGrabForce = Vector3.zero;

	internal Vector3 currentTorqueForce = Vector3.zero;

	private int prevColorState = -1;

	[HideInInspector]
	public int colorState;

	private float colorStateOverrideTimer;

	[Space]
	public LayerMask maskLayers;

	internal bool healing;

	internal ItemAttributes currentlyLookingAtItemAttributes;

	internal PhysGrabObject currentlyLookingAtPhysGrabObject;

	internal StaticGrabObject currentlyLookingAtStaticGrabObject;

	[Space]
	public Material physGrabBeamMaterial;

	public Material physGrabBeamMaterialBatteryCharge;

	[HideInInspector]
	public float physGrabForcesDisabledTimer;

	[HideInInspector]
	public float initialPressTimer;

	private bool overrideGrabRelease;

	private float overrideGrabTimer;

	internal PhysGrabObject overrideGrabTarget;

	private float overrideMinimumGrabTimer;

	private float overrideMinimumGrabDuration;

	private PhysGrabObject overrideMinimumGrabTarget;

	private float overrideBeamColorTimer;

	private Color overrideBeamColor = Color.white;

	private Color currentBeamColor = Color.white;

	private float overrideOverchargeDisableTimer;

	internal float overrideDisableSpecialGrabPowersTimer;

	private float overrideDisableSpecialGrabPowersZapCooldown;

	internal bool overrideDisableSpecialGrabPowers;

	private bool overrideDisableSpecialGrabPowersPrevious;

	private float physGrabBeamAlpha = 1f;

	private float physGrabBeamAlphaChangeTo = 1f;

	private float physGramBeamAlphaTimer;

	private float physGrabBeamAlphaChangeProgress;

	private float physGrabBeamAlphaOriginal;

	private float overrideGrabDistance;

	private float overrideGrabDistanceTimer;

	private float overrideDisableRotationControlsTimer;

	private bool overrideDisableRotationControls;

	private float overrideAlwaysGrabbableTimer;

	private Transform overrideAimTransform;

	private float overrideAimTransformTimer;

	private LayerMask mask;

	private float grabCheckTimer;

	internal float pullerDistance;

	public float gamepadPushPullSpeed = 6f;

	[Space]
	public Transform grabberAudioTransform;

	public Sound startSound;

	public Sound loopSound;

	public Sound stopSound;

	private float physRotatingTimer;

	private const float rotationReferenceFrameRate = 144f;

	private float remoteRotationSampleTimer;

	private PhysGrabObject objectTurningObject;

	private Quaternion turnGridRotation;

	private Quaternion prevTurnGridRotation;

	internal Quaternion physRotation;

	private Quaternion physRotationBase;

	[HideInInspector]
	public Vector3 mouseTurningVelocity;

	[HideInInspector]
	public float grabStrength = 1f;

	[HideInInspector]
	public float throwStrength;

	internal bool debugStickyGrabber;

	[HideInInspector]
	public float stopRotationTimer;

	[HideInInspector]
	public Quaternion nextPhysRotation;

	[HideInInspector]
	public bool isRotating;

	internal float physPushPullTimer;

	private float isRotatingTimer;

	internal bool isPushing;

	internal bool isPulling;

	internal bool isPushingAndChangedRange;

	internal bool isPullingAndChangedRange;

	private float isPushingTimer;

	private float isPullingTimer;

	private float prevPullerDistance;

	private float prevPullerDistanceRange;

	internal bool prevGrabbed;

	private ItemVehicle mountedVehicle;

	private SemiMounting mountedMounting;

	private InputModes mountedVehicleInputMode;

	private float vehicleGrabReleaseTimer;

	private bool toggleGrab;

	private float toggleGrabTimer;

	private float overrideGrabPointTimer;

	private Transform overrideGrabPointTransform;

	internal float overrideGrabStrength = -1f;

	private float overrideGrabStrengthTimer;

	private Transform overrideGrabberVisualTransform;

	private float overrideGrabberVisualPositionTimer;

	internal byte physGrabBeamOverCharge;

	internal float physGrabBeamOverChargeFloat;

	private float physGrabBeamOverChargeAmount;

	private float physGrabBeamOverChargeTimer;

	private float physGrabBeamOverchargeDecreaseCooldown;

	private float physGrabBeamOverchargeInitialBoostCooldown;

	private Vector3 grabClimbPos = Vector3.zero;

	private float climbStickLength;

	private float climbHoldLength;

	private float climbHoldMaxLength;

	private const float climbVaultLength = 2f;

	private int climbGrabTimestamp;

	private int grabInputTimestamp;

	private Collider grabClimbCollider;

	private Vector3 grabClimbColliderPosition;

	private bool grabStateStart;

	private Vector3 wallClimbPosition;

	private float climbStrengthEase;

	private SpringQuaternion climbSpring;

	private List<DiscoverSkip> discoverSkipList = new List<DiscoverSkip>();

	[HideInInspector]
	public GrabState grabState;

	private bool MountedVehicleGrab
	{
		get
		{
			if (!mountedVehicle)
			{
				return mountedMounting;
			}
			return true;
		}
	}

	private bool MeleeGrabLeadGet()
	{
		if (!grabbedPhysGrabObject || !grabbedPhysGrabObject.isMelee)
		{
			return false;
		}
		if (!grabbedMelee || grabbedMelee.gameObject != grabbedPhysGrabObject.gameObject)
		{
			grabbedMelee = grabbedPhysGrabObject.GetComponent<ItemMelee>();
		}
		if ((bool)grabbedMelee)
		{
			return grabbedMelee.useMeleeGrabLead;
		}
		return false;
	}

	private void GamepadMeleeRotationReset()
	{
		gamepadMeleePitch = 0f;
		gamepadMeleePitchTarget = 0f;
		gamepadMeleeYaw = 0f;
		gamepadMeleeYawTarget = 0f;
	}

	private void GamepadMeleeRotationUpdate()
	{
		if (!grabbed || !MeleeGrabLeadGet() || isRotating || MountedVehicleGrab || grabState == GrabState.Climb || overrideAimTransformTimer > 0f || (bool)overrideGrabPointTransform || physGrabForcesDisabledTimer > 0f || !playerAvatar || playerAvatar.isDisabled || playerAvatar.deadSet)
		{
			GamepadMeleeRotationReset();
			return;
		}
		if (isLocal)
		{
			if (!InputManager.instance || InputManager.instance.CurrentMode != InputModes.Gamepad || !playerCamera)
			{
				GamepadMeleeRotationReset();
				return;
			}
			gamepadMeleePitch = gamepadGrabCursor.MeleePitchGet(playerCamera.fieldOfView);
			gamepadMeleePitchTarget = gamepadMeleePitch;
			gamepadMeleeYaw = gamepadGrabCursor.MeleeYawGet(playerCamera.fieldOfView, playerCamera.aspect);
			gamepadMeleeYawTarget = gamepadMeleeYaw;
			return;
		}
		float t = 1f - Mathf.Exp(-25f * Time.deltaTime);
		gamepadMeleePitch = Mathf.Lerp(gamepadMeleePitch, gamepadMeleePitchTarget, t);
		gamepadMeleeYaw = Mathf.Lerp(gamepadMeleeYaw, gamepadMeleeYawTarget, t);
		float num = Mathf.Abs(gamepadMeleePitchTarget - gamepadMeleePitch);
		float num2 = Mathf.Abs(gamepadMeleeYawTarget - gamepadMeleeYaw);
		if (num < 0.01f)
		{
			gamepadMeleePitch = gamepadMeleePitchTarget;
		}
		if (num2 < 0.01f)
		{
			gamepadMeleeYaw = gamepadMeleeYawTarget;
		}
	}

	internal Quaternion GamepadMeleeRotationGet()
	{
		if (!base.isActiveAndEnabled || !grabbed || !MeleeGrabLeadGet() || isRotating)
		{
			return Quaternion.identity;
		}
		return Quaternion.Euler(gamepadMeleePitch, gamepadMeleeYaw, 0f);
	}

	private bool ClimbGrabCursorActive()
	{
		if (isLocal && grabbed && grabState == GrabState.Climb)
		{
			return InputManager.instance;
		}
		return false;
	}

	internal Quaternion ClimbOrbitRotationGet(Quaternion fallback)
	{
		if (!base.isActiveAndEnabled || !grabbed || grabState != GrabState.Climb || overrideAimTransformTimer > 0f || (bool)overrideGrabPointTransform || physGrabForcesDisabledTimer > 0f || !playerAvatar || playerAvatar.isDisabled || playerAvatar.deadSet || grabStateStart || !climbStickTransform)
		{
			return fallback;
		}
		Vector3 forward = climbStickTransform.forward;
		Vector3 forward2 = new Vector3(0f - forward.x, forward.y, 0f - forward.z);
		if (forward2.sqrMagnitude < 0.0001f)
		{
			return fallback;
		}
		return Quaternion.LookRotation(forward2, Vector3.up);
	}

	private void ClimbCameraReset()
	{
		if (isLocal && (bool)CameraAim.Instance)
		{
			CameraAim.Instance.AimTargetSoftReset(base.gameObject);
		}
	}

	private void ClimbSwingReset()
	{
		climbSwingRevision = -1;
		ClimbCameraReset();
	}

	private void ClimbSwingStart(Transform cameraTransform)
	{
		if (isLocal && climbSwingRevision != grabRevision)
		{
			Vector3 worldCenterOfMass = playerAvatar.tumble.rb.worldCenterOfMass;
			climbSwing.Reset(worldCenterOfMass - grabClimbPos, cameraTransform.right, cameraTransform.up, playerAvatar.tumble.rb.linearVelocity);
			climbSwingRevision = grabRevision;
			Vector3 vector = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up);
			if (vector.sqrMagnitude < 0.0001f)
			{
				vector = Vector3.Cross(cameraTransform.right, Vector3.up);
			}
			climbCameraDirection = vector.normalized;
		}
	}

	internal static Vector3 ClimbCameraDirectionGet(Vector3 velocity, Vector3 previousDirection, float verticalInfluence, float pitchLimit)
	{
		Vector3 vector = Vector3.ProjectOnPlane(velocity, Vector3.up);
		float magnitude = vector.magnitude;
		if (magnitude <= 0.5f)
		{
			vector = Vector3.ProjectOnPlane(previousDirection, Vector3.up);
		}
		if (vector.sqrMagnitude < 0.0001f)
		{
			vector = Vector3.forward;
		}
		vector.Normalize();
		float value = Mathf.Atan2(velocity.y, Mathf.Max(magnitude, 0.5f)) * Mathf.Clamp01(verticalInfluence);
		float num = Mathf.Clamp(pitchLimit, 0f, 60f) * (MathF.PI / 180f);
		value = Mathf.Clamp(value, 0f - num, num);
		return vector * Mathf.Cos(value) + Vector3.up * Mathf.Sin(value);
	}

	private Vector3 ClimbGrabTargetGet(Transform cameraTransform)
	{
		ClimbCameraReset();
		if (!playerAvatar.tumble)
		{
			return grabClimbPos;
		}
		Vector3 playerOffset = playerAvatar.tumble.rb.worldCenterOfMass - grabClimbPos;
		return grabClimbPos + ClimbLookOffsetGet(playerOffset, -cameraTransform.forward, cameraTransform.right);
	}

	internal static Vector3 ClimbLookOffsetGet(Vector3 playerOffset, Vector3 lookDirection, Vector3 lookRight)
	{
		if (playerOffset.sqrMagnitude < 0.0001f)
		{
			return playerOffset;
		}
		Vector3 normalized = playerOffset.normalized;
		Vector3 vector = Vector3.ProjectOnPlane(lookDirection, normalized);
		Vector3 vector2 = Vector3.Cross(lookRight, normalized);
		vector = Vector3.ProjectOnPlane(vector, vector2) + vector2 * (lookDirection.y * 1.25f);
		vector = Vector3.ClampMagnitude(vector, 1f);
		return (normalized + vector).normalized * playerOffset.magnitude;
	}

	private Vector3 GamepadGrabTargetGet(Transform cameraTransform, Transform aimTransform)
	{
		Vector3 result = cameraTransform.position + aimTransform.forward * pullerDistance;
		bool flag = ClimbGrabCursorActive();
		if (!grabbed || ((!grabbedPhysGrabObject || grabState == GrabState.Climb) && !flag) || MountedVehicleGrab || overrideAimTransformTimer > 0f || (bool)overrideGrabPointTransform || physGrabForcesDisabledTimer > 0f || !InputManager.instance || !playerCamera || !playerAvatar || playerAvatar.isDisabled || playerAvatar.deadSet)
		{
			gamepadGrabCursor.Reset();
			climbSwing.VelocityReset();
			ClimbCameraReset();
			return result;
		}
		if (flag)
		{
			return ClimbGrabTargetGet(cameraTransform);
		}
		ClimbCameraReset();
		bool melee = MeleeGrabLeadGet();
		int num = (flag ? 70 : InputManager.instance.GrabCursorDriftGet(melee));
		int num2 = (flag ? 50 : InputManager.instance.GrabCursorDriftSpeedGet(melee));
		if (num <= 0 || num2 <= 0)
		{
			gamepadGrabCursor.Reset();
			return result;
		}
		Vector2 input = InputManager.instance.GrabCursorLookGet(!flag);
		gamepadGrabCursor.Tick(input, Time.deltaTime, num, num2);
		if (gamepadGrabCursor.offset == Vector2.zero)
		{
			return result;
		}
		Vector3 vector = gamepadGrabCursor.DirectionGet(aimTransform.forward, cameraTransform.right, cameraTransform.up, playerCamera.fieldOfView, playerCamera.aspect);
		return cameraTransform.position + vector * pullerDistance;
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		photonView = GetComponent<PhotonView>();
	}

	private void Start()
	{
		minDistanceFromPlayerOriginal = minDistanceFromPlayer;
		StartCoroutine(LateStart());
		physGrabBeamScript = physGrabBeam.GetComponent<PhysGrabBeam>();
		physRotation = Quaternion.identity;
		physRotationBase = Quaternion.identity;
		mask = (int)SemiFunc.LayerMaskGetVisionObstruct() - LayerMask.GetMask("Player");
		playerAvatar = GetComponent<PlayerAvatar>();
		climbSpring = new SpringQuaternion();
		climbSpring.damping = 0.5f;
		climbSpring.speed = 20f;
		if (GameManager.instance.gameMode == 0 || photonView.IsMine)
		{
			isLocal = true;
			instance = this;
		}
		foreach (Transform item in physGrabPoint)
		{
			if (item.name == "Visual1")
			{
				physGrabPointVisual1 = item.gameObject;
				foreach (Transform item2 in item)
				{
					if (item2.name == "Visual2")
					{
						physGrabPointVisual2 = item2.gameObject;
					}
				}
			}
			if (item.name == "Rotate")
			{
				physGrabPointVisualRotate = item;
				item.GetComponent<PhysGrabPointRotate>().physGrabber = this;
			}
			if (!(item.name == "Grid"))
			{
				continue;
			}
			physGrabPointVisualGrid = item;
			foreach (Transform item3 in item)
			{
				physGrabPointVisualGridObject = item3.gameObject;
				physGrabPointVisualGridObject.SetActive(value: false);
			}
		}
		physGrabPoint.SetParent(base.transform.parent, worldPositionStays: true);
		PhysGrabPointDeactivate();
		physGrabPointPuller.gameObject.SetActive(value: false);
		physGrabBeam.transform.SetParent(base.transform.parent, worldPositionStays: false);
		physGrabBeam.transform.position = Vector3.zero;
		physGrabBeam.transform.rotation = Quaternion.identity;
		prevGrabbed = grabbed;
		grabbed = false;
		physGrabBeamAlphaOriginal = physGrabBeam.GetComponent<LineRenderer>().material.color.a;
		SoundsSetup();
		if (isLocal)
		{
			playerCamera = Camera.main;
			PlayerController.instance.physGrabPoint = physGrabPoint;
			physGrabPointPlane.SetParent(base.transform.parent, worldPositionStays: false);
			physGrabPointPlane.position = Vector3.zero;
			physGrabPointPlane.rotation = Quaternion.identity;
			physGrabPointPlane.SetParent(CameraAim.Instance.transform, worldPositionStays: false);
			physGrabPointPlane.localPosition = Vector3.zero;
			physGrabPointPlane.localRotation = Quaternion.identity;
		}
	}

	private void GrabStateNone()
	{
		if (grabStateStart)
		{
			grabStateStart = false;
		}
	}

	private void GrabStatePhys()
	{
		if (grabStateStart)
		{
			grabStateStart = false;
		}
	}

	private void GrabStateHeal()
	{
		if (grabStateStart)
		{
			grabStateStart = false;
		}
	}

	private void GrabStateStatic()
	{
		if (grabStateStart)
		{
			grabStateStart = false;
		}
	}

	private void GrabStateClimb()
	{
		PlayerController playerController = PlayerController.instance;
		PlayerAvatar playerAvatarScript = playerController.playerAvatarScript;
		float num = 1f + Mathf.Max(0f, playerController.EnergyStart - 100f) / 331.2614f;
		if (grabStateStart)
		{
			if (isLocal)
			{
				PhysGrabBeamActivate();
			}
			Vector3 toDirection = playerAvatar.tumble.rb.worldCenterOfMass - grabClimbPos;
			climbStickLength = Mathf.Max(toDirection.magnitude, 0.01f);
			climbHoldLength = climbStickLength;
			climbHoldMaxLength = Mathf.Max(climbHoldLength, grabRange);
			climbStickTransform.position = grabClimbPos;
			if (toDirection.sqrMagnitude > 0.0001f)
			{
				climbStickTransform.rotation = Quaternion.FromToRotation(climbStickTransform.forward, toDirection) * climbStickTransform.rotation;
			}
			climbSpring.lastRotation = climbStickTransform.rotation;
			climbSpring.springVelocity = Vector3.zero;
			if (isLocal)
			{
				Transform overrideTransform = playerAvatar.localCamera.GetOverrideTransform();
				ClimbSwingStart(overrideTransform);
			}
			climbStickTransform.localScale = new Vector3(1f, 1f, climbStickLength);
			grabStateStart = false;
			if (isLocal)
			{
				playerController.tumbleInputDisableTimer = 0f;
				playerAvatar.tumble.tumbleOverride = false;
			}
			if (isLocal && !playerController.DebugEnergy)
			{
				float num2 = 1.5f * num;
				for (float num3 = playerAvatarScript.upgradeTumbleClimb - 1f; num3 > 0f; num3--)
				{
					num2 *= 0.8738524f;
				}
				playerController.EnergyCurrent -= num2;
				playerController.EnergyCurrent = Mathf.Max(playerController.EnergyCurrent, 0f);
			}
			wallClimbPosition = playerAvatar.tumble.rb.position;
			climbSpring.damping = 1f;
			climbSpring.speed = 50f;
			climbStrengthEase = 0f;
		}
		if (isLocal && (!grabClimbCollider || !grabClimbCollider.gameObject.activeInHierarchy || grabClimbCollider.transform.position != grabClimbColliderPosition || overrideDisableSpecialGrabPowers))
		{
			ReleaseObject(-1, 0.5f);
			return;
		}
		if (isLocal && (playerAvatar.tumble.tumbleOverride || playerController.tumbleInputDisableTimer > 0f) && grabState != GrabState.Climb)
		{
			ReleaseObject(-1, 0.5f);
			return;
		}
		colorState = 3;
		colorStateOverrideTimer = 0.1f;
		physGrabPointPosition = grabClimbPos;
		physGrabPoint.position = grabClimbPos;
		if (isLocal)
		{
			if (!playerController.DebugEnergy)
			{
				float num4 = 3.85f * num;
				for (float num5 = playerAvatarScript.upgradeTumbleClimb - 1f; num5 > 0f; num5--)
				{
					num4 *= 0.8738524f;
				}
				playerController.EnergyCurrent -= num4 * Time.deltaTime;
				if (playerController.EnergyCurrent < 0f)
				{
					OverrideDisableSpecialGrabPowers();
					ReleaseObject(-1, 0.5f);
					playerController.tumbleInputDisableTimer = 3f;
					playerController.EnergyCurrent = 0f;
					playerController.sprintRechargeTimer = 0.5f;
				}
			}
			Aim.instance.SetState(Aim.State.Climb);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && playerAvatarScript.tumble.physGrabObject.rbVelocity.magnitude <= 3f)
		{
			playerAvatarScript.FallDamageResetSet(0.1f);
		}
	}

	private void StateMachine()
	{
		switch (grabState)
		{
		case GrabState.None:
			GrabStateNone();
			break;
		case GrabState.Phys:
			GrabStatePhys();
			break;
		case GrabState.Heal:
			GrabStateHeal();
			break;
		case GrabState.Static:
			GrabStateStatic();
			break;
		case GrabState.Climb:
			GrabStateClimb();
			break;
		}
	}

	private void OnDestroy()
	{
		UnityEngine.Object.Destroy(physGrabBeam);
	}

	private float ClimbStrengthGet()
	{
		float num = 14f;
		float num2 = 2f;
		for (float num3 = playerAvatar.upgradeTumbleClimb - 1f; num3 > 0f; num3--)
		{
			num += num2;
			num2 *= 0.8f;
		}
		return num;
	}

	private void ClimbTargetUpdate()
	{
		climbStickTransform.position = grabClimbPos;
		Quaternion rotation = climbStickTransform.rotation;
		Vector3 toDirection = physGrabPointPullerPosition - grabClimbPos;
		climbStickLength = Mathf.Max((playerAvatar.tumble.rb.worldCenterOfMass - grabClimbPos).magnitude, 0.01f);
		Quaternion quaternion = rotation;
		if (toDirection.sqrMagnitude > 0.0001f)
		{
			quaternion = Quaternion.FromToRotation(climbStickTransform.forward, toDirection) * rotation;
		}
		float num = Quaternion.Angle(rotation, quaternion);
		float t = 1f - Mathf.Pow(1f - Mathf.Clamp01(num / 60f), Time.fixedDeltaTime * 60f);
		Quaternion targetRotation = Quaternion.Lerp(rotation, quaternion, t);
		climbStickTransform.rotation = SemiFunc.SpringQuaternionGet(climbSpring, targetRotation, Time.fixedDeltaTime);
		climbStickTransform.localScale = new Vector3(1f, 1f, climbStickLength);
		climbTargetPositionTransform.position = grabClimbPos + climbStickTransform.forward * climbStickLength;
		wallClimbPosition = climbTargetPositionTransform.position;
	}

	internal static Vector3 ClimbPushPullForceGet(Vector3 followForce, Vector3 playerOffset, Vector3 velocity, float input, float speed, float damping)
	{
		if (input == 0f || speed <= 0f || playerOffset.sqrMagnitude < 0.0001f)
		{
			return followForce;
		}
		Vector3 normalized = playerOffset.normalized;
		float num = Vector3.Dot(velocity, normalized);
		float num2 = Mathf.Clamp(input, -1f, 1f) * speed - num * (1f + Mathf.Max(0f, damping));
		return Vector3.ProjectOnPlane(followForce, normalized) + normalized * num2;
	}

	internal static Vector3 ClimbAccelerationGet(Vector3 offset, Vector3 velocity, Vector3 steering, Vector3 gravity, float holdLength, float strength, float fullStrength, float coastDamping, float deltaTime, Vector3 vaultSteering)
	{
		float magnitude = offset.magnitude;
		if (magnitude < 0.01f)
		{
			return Vector3.zero;
		}
		Vector3 vector = offset / magnitude;
		float num = Vector3.Dot(velocity, vector);
		Vector3 vector2 = Vector3.ProjectOnPlane(velocity, vector);
		Vector3 vector3 = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(steering, vector), 1f);
		float num2 = Mathf.Max(1f, fullStrength / (1.3f + magnitude / 20f));
		float num3 = Mathf.Max(0f, vector2.magnitude - num2);
		Vector3 vector4 = vector3 * strength * 1.5f - vector2 * Mathf.Max(0f, coastDamping) - vector2.normalized * num3 * 3f;
		if (vaultSteering.y > 0f)
		{
			Vector3 normalized = vaultSteering.normalized;
			float num4 = Vector3.Dot(vector2, normalized);
			float num5 = Mathf.Clamp01(1f - num4 / (num2 * 0.4f));
			vector4 += normalized * (vaultSteering.y * fullStrength * 4f * num5);
		}
		float num6 = 64f;
		float num7 = 16f;
		float num8 = Mathf.Max(0f, deltaTime);
		float num9 = (num6 * (holdLength - magnitude) - (num7 + num6 * num8) * num) / (1f + num7 * num8 + num6 * num8 * num8) - Vector3.Dot(gravity, vector) - vector2.sqrMagnitude / Mathf.Max(magnitude, 0.25f);
		return vector4 + vector * num9;
	}

	private void ClimbHoldLengthUpdate(float _input, float _vaultPull, float _vaultPush, float _strength)
	{
		float num = Mathf.Max(0f, climbPushPullSpeed) * 0.25f;
		float value = climbHoldLength + _input * num * Time.fixedDeltaTime;
		bool flag = climbHoldLength < 2f;
		if (!(flag ? (_input < 0f) : (_input > 0f)))
		{
			float num2 = (flag ? _vaultPush : _vaultPull);
			float num3 = Mathf.Abs(climbHoldLength - 2f);
			float num4 = num2 * _strength * Mathf.Clamp01(num3 / 2f);
			float num5 = Mathf.MoveTowards(climbHoldLength, 2f, num4 * Time.fixedDeltaTime);
			value = (flag ? Mathf.Max(value, num5) : Mathf.Min(value, num5));
		}
		climbHoldLength = Mathf.Clamp(value, Mathf.Min(0.5f, climbHoldLength), climbHoldMaxLength);
	}

	private void ClimbPhysLogic()
	{
		if (grabState != GrabState.Climb || grabStateStart || !grabbed)
		{
			return;
		}
		ClimbTargetUpdate();
		if (!SemiFunc.IsMasterClientOrSingleplayer() || physGrabForcesDisabledTimer > 0f || !playerAvatar.isTumbling)
		{
			return;
		}
		Rigidbody rb = playerAvatar.tumble.rb;
		if ((bool)rb)
		{
			Vector3 worldCenterOfMass = rb.worldCenterOfMass;
			Vector3 vector = wallClimbPosition;
			float num = ClimbStrengthGet();
			climbStrengthEase = Mathf.Lerp(climbStrengthEase, num, Time.fixedDeltaTime * 2f);
			Vector3 offset = worldCenterOfMass - grabClimbPos;
			Vector3 steering = (vector - worldCenterOfMass) / Mathf.Max(offset.magnitude, 0.25f);
			float num2 = Mathf.Max(0f, climbForceMultiplier);
			float strength = climbStrengthEase * num2;
			float fullStrength = num * num2;
			Vector3 vaultSteering = Vector3.zero;
			if (isLocal || grabInputTimestamp - climbGrabTimestamp > 0)
			{
				Transform overrideTransform = playerAvatar.localCamera.GetOverrideTransform();
				Vector3 normalized = offset.normalized;
				float num3 = 0f - overrideTransform.forward.y;
				vaultSteering = Vector3.Cross(overrideTransform.right, normalized) * num3;
				float num4 = Mathf.InverseLerp(0.8f, 1f, 0f - normalized.y) * Mathf.Max(0f, num3);
				float vaultPull = Mathf.Clamp01(vaultSteering.y + num4);
				float vaultPush = Mathf.Max(0f, normalized.y) * Mathf.Max(0f, num3);
				float input = (isPushing ? 1f : 0f) - (isPulling ? 1f : 0f);
				ClimbHoldLengthUpdate(input, vaultPull, vaultPush, strength);
			}
			Vector3 force = ClimbAccelerationGet(offset, rb.linearVelocity, steering, playerAvatar.tumble.GravityAccelerationGet(), climbHoldLength, strength, fullStrength, climbSwingDamping, Time.fixedDeltaTime, vaultSteering);
			rb.AddForce(force, ForceMode.Acceleration);
			playerAvatar.tumble.OverrideLookAtCamera(0.5f, 5f, 10f);
		}
	}

	public void PhysGrabOverCharge(float _amount, float _multiplier = 1f)
	{
		if (!(overrideOverchargeDisableTimer > 0f) && !PlayerController.instance.DebugDisableOvercharge && SemiFunc.MoonLevel() >= 2)
		{
			float num = 1f;
			if (SemiFunc.MoonLevel() == 3)
			{
				num = 1.25f;
			}
			else if (SemiFunc.MoonLevel() >= 4)
			{
				num = 1.5f;
			}
			if (physGrabBeamOverChargeAmount == 0f && physGrabBeamOverchargeInitialBoostCooldown <= 0f)
			{
				physGrabBeamOverchargeInitialBoostCooldown = 1f;
				physGrabBeamOverChargeFloat += 0.1f * _multiplier * num;
			}
			physGrabBeamOverChargeAmount = _amount * num;
			physGrabBeamOverChargeTimer = 0.2f;
			physGrabBeamOverchargeDecreaseCooldown = 1.5f;
		}
	}

	private void PhysGrabOverChargeImpact()
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("PhysGrabOverChargeImpactRPC", RpcTarget.All);
		}
		else
		{
			PhysGrabOverChargeImpactRPC();
		}
	}

	[PunRPC]
	public void PhysGrabOverChargeImpactRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.OwnerOnlyRPC(_info, photonView))
		{
			physGrabBeam.GetComponent<PhysGrabBeam>().OverChargeLaunchPlayer();
		}
	}

	private void PhysGrabOverChargeLogic()
	{
		if (overrideOverchargeDisableTimer > 0f)
		{
			return;
		}
		if (physGrabBeamOverchargeInitialBoostCooldown > 0f)
		{
			physGrabBeamOverchargeInitialBoostCooldown -= Time.deltaTime;
		}
		if (physGrabBeamOverChargeFloat > 1f)
		{
			physGrabBeamOverChargeFloat = 1f;
		}
		if (!isLocal)
		{
			return;
		}
		if (!grabbed)
		{
			currentGrabForce = Vector3.zero;
			currentTorqueForce = Vector3.zero;
			physGrabBeamOverChargeAmount = 0f;
			physGrabBeamOverChargeTimer = 0f;
		}
		if (physGrabBeamOverChargeTimer <= 0f)
		{
			physGrabBeamOverChargeAmount = 0f;
		}
		if (physGrabBeamOverChargeTimer > 0f)
		{
			physGrabBeamOverChargeFloat += physGrabBeamOverChargeAmount * Time.deltaTime;
			if (physGrabBeamOverChargeFloat >= 1f)
			{
				physGrabBeamOverChargeFloat = 1f;
				OverrideGrabRelease(-1);
				PhysGrabOverChargeImpact();
				physGrabBeamOverChargeTimer = 0f;
			}
			physGrabBeamOverCharge = (byte)(physGrabBeamOverChargeFloat * 200f);
			physGrabBeamOverChargeTimer -= Time.deltaTime;
		}
		else if (physGrabBeamOverChargeFloat > 0f)
		{
			if (physGrabBeamOverchargeDecreaseCooldown > 0f)
			{
				physGrabBeamOverchargeDecreaseCooldown -= Time.deltaTime;
				return;
			}
			physGrabBeamOverChargeFloat -= 0.1f * Time.deltaTime;
			physGrabBeamOverCharge = (byte)(physGrabBeamOverChargeFloat * 200f);
		}
		else if (physGrabBeamOverCharge > 0)
		{
			physGrabBeamOverCharge = 0;
		}
	}

	public void OverrideGrabDistance(float dist)
	{
		prevPullerDistance = pullerDistance;
		pullerDistance = dist;
		overrideGrabDistance = dist;
		overrideGrabDistanceTimer = 0.1f;
	}

	public void OverrideMinimumGrabDistance(float dist)
	{
		overrideMinimumGrabDistance = dist;
		overrideMinimumGrabDistanceTimer = 0.1f;
	}

	private void OverrideGrabDistanceTick()
	{
		if (overrideGrabDistanceTimer > 0f)
		{
			overrideGrabDistanceTimer -= Time.deltaTime;
		}
		else if (overrideGrabDistanceTimer != -123f)
		{
			overrideGrabDistance = 0f;
			overrideGrabDistanceTimer = -123f;
		}
		if (overrideMinimumGrabDistanceTimer > 0f)
		{
			overrideMinimumGrabDistanceTimer -= Time.deltaTime;
		}
		else if (overrideMinimumGrabDistanceTimer != -123f)
		{
			overrideMinimumGrabDistance = 0f;
			minDistanceFromPlayer = minDistanceFromPlayerOriginal;
			overrideMinimumGrabDistanceTimer = -123f;
		}
	}

	private void OverrideGrabStrengthTick()
	{
		if (overrideGrabStrengthTimer > 0f)
		{
			overrideGrabStrengthTimer -= Time.deltaTime;
		}
		else if (overrideGrabStrengthTimer != -123f)
		{
			overrideGrabStrength = -1f;
			overrideGrabStrengthTimer = -123f;
		}
	}

	private IEnumerator LateStart()
	{
		if (!SemiFunc.MenuLevel())
		{
			while (!playerAvatar || string.IsNullOrEmpty(playerAvatar.steamID))
			{
				yield return new WaitForSeconds(0.2f);
			}
			string _steamID = SemiFunc.PlayerGetSteamID(playerAvatar);
			yield return new WaitForSeconds(0.2f);
			while (!StatsManager.instance.statsSynced && !StatsManager.instance.playerUpgradeStrength.ContainsKey(_steamID) && !StatsManager.instance.playerUpgradeThrow.ContainsKey(_steamID) && !StatsManager.instance.playerUpgradeRange.ContainsKey(_steamID))
			{
				yield return new WaitForSeconds(0.2f);
			}
			grabStrength += (float)StatsManager.instance.playerUpgradeStrength.GetValueOrDefault(_steamID, 0) * 0.2f;
			throwStrength += (float)StatsManager.instance.playerUpgradeThrow.GetValueOrDefault(_steamID, 0) * 0.3f;
			grabRange += (float)StatsManager.instance.playerUpgradeRange.GetValueOrDefault(_steamID, 0) * 1f;
		}
	}

	public void SoundsSetup()
	{
		SoundSetup(startSound);
		SoundSetup(loopSound);
		SoundSetup(stopSound);
	}

	private void SoundSetup(Sound _sound)
	{
		_sound.StoreDefault();
		if ((!SemiFunc.IsMultiplayer() || photonView.IsMine) && playerAvatar.playerAvatarVisuals.showSelfOverrideTimer <= 0f)
		{
			_sound.Volume = _sound.VolumeDefault;
			_sound.VolumeRandom = _sound.VolumeRandomDefault;
			_sound.SpatialBlend = 0f;
		}
		else
		{
			_sound.Volume = _sound.VolumeDefault * 0.5f;
			_sound.VolumeRandom = _sound.VolumeRandomDefault * 0.5f;
			_sound.SpatialBlend = 1f;
		}
	}

	public void OverrideDisableRotationControls()
	{
		overrideDisableRotationControls = true;
		overrideDisableRotationControlsTimer = 0.1f;
	}

	private void OverrideDisableRotationControlsTick()
	{
		if (overrideDisableRotationControlsTimer > 0f)
		{
			overrideDisableRotationControlsTimer -= Time.fixedDeltaTime;
			if (overrideDisableRotationControlsTimer <= 0f)
			{
				overrideDisableRotationControls = false;
			}
		}
	}

	public void OverrideGrab(PhysGrabObject target, float _grabTime = 0.1f, bool _grabRelease = false)
	{
		if (grabbed && (bool)target && grabbedPhysGrabObject != target)
		{
			ReleaseObject(-1);
		}
		overrideGrabTarget = target;
		overrideGrabTimer = _grabTime;
		overrideGrabRelease = _grabRelease;
	}

	public void OverrideMinimumGrabTime(PhysGrabObject _target, float _time = 0.1f)
	{
		if (!isLocal || !_target)
		{
			return;
		}
		if (_time <= 0f)
		{
			if (!(overrideMinimumGrabTarget != _target))
			{
				overrideMinimumGrabTimer = 0f;
				overrideMinimumGrabDuration = 0f;
				overrideMinimumGrabTarget = null;
			}
			return;
		}
		if (overrideMinimumGrabTarget != _target)
		{
			overrideMinimumGrabTimer = 0f;
			overrideMinimumGrabDuration = 0f;
		}
		overrideMinimumGrabTarget = _target;
		overrideMinimumGrabDuration = Mathf.Max(overrideMinimumGrabDuration, _time);
		overrideMinimumGrabTimer = Mathf.Max(overrideMinimumGrabTimer, overrideMinimumGrabDuration + Time.deltaTime);
		if (!grabbed || grabbedPhysGrabObject != _target)
		{
			ForceGrabPhysObject(_target, _toggleGrab: false);
			OverrideMinimumGrabTimeReacquired();
		}
	}

	private void OverrideMinimumGrabTimeTick()
	{
		if (!(overrideMinimumGrabTimer <= 0f))
		{
			overrideMinimumGrabTimer = Mathf.Max(0f, overrideMinimumGrabTimer - Time.deltaTime);
			if (!overrideMinimumGrabTarget)
			{
				overrideMinimumGrabTimer = 0f;
				overrideMinimumGrabDuration = 0f;
			}
			else if (overrideMinimumGrabTimer <= 0f)
			{
				overrideMinimumGrabTarget = null;
				overrideMinimumGrabDuration = 0f;
			}
			else if (!grabbed || grabbedPhysGrabObject != overrideMinimumGrabTarget)
			{
				ForceGrabPhysObject(overrideMinimumGrabTarget, _toggleGrab: false);
				OverrideMinimumGrabTimeReacquired();
			}
		}
	}

	private void OverrideMinimumGrabTimeReacquired()
	{
		if ((bool)overrideMinimumGrabTarget && grabbed && !(grabbedPhysGrabObject != overrideMinimumGrabTarget))
		{
			overrideMinimumGrabTimer = Mathf.Max(overrideMinimumGrabTimer, overrideMinimumGrabDuration + Time.deltaTime);
		}
	}

	private bool OverrideMinimumGrabTimeActive()
	{
		if (overrideMinimumGrabTimer > 0f && (bool)overrideMinimumGrabTarget)
		{
			return grabbedPhysGrabObject == overrideMinimumGrabTarget;
		}
		return false;
	}

	private void OverrideMinimumGrabTimeRelease(int _releaseObjectViewID)
	{
		if ((bool)overrideMinimumGrabTarget && (!grabbed || !(grabbedPhysGrabObject != overrideMinimumGrabTarget)) && (_releaseObjectViewID == -1 || ((bool)overrideMinimumGrabTarget.photonView && overrideMinimumGrabTarget.photonView.ViewID == _releaseObjectViewID)))
		{
			overrideMinimumGrabTimer = 0f;
			overrideMinimumGrabDuration = 0f;
			overrideMinimumGrabTarget = null;
		}
	}

	public void OverrideBeamColor(Color _color, float _time = 0.1f)
	{
		overrideBeamColor = _color;
		overrideBeamColorTimer = _time;
	}

	public void OverrideOverchargeDisable(float _disableTimer = 0.1f)
	{
		overrideOverchargeDisableTimer = _disableTimer;
	}

	public void OverrideGrabPoint(Transform grabPoint)
	{
		overrideGrabPointTransform = grabPoint;
		overrideGrabPointTimer = 0.1f;
	}

	public void OverrideGrabStrength(float strength, float time = 0.1f)
	{
		overrideGrabStrength = strength;
		overrideGrabStrengthTimer = time;
	}

	public void OverrideGrabberVisualPosition(Transform _target)
	{
		overrideGrabberVisualPositionTimer = 0.1f;
		overrideGrabberVisualTransform = _target;
		ApplyGrabberVisualOverride();
	}

	private void ApplyGrabberVisualOverride()
	{
		if ((bool)overrideGrabberVisualTransform)
		{
			physGrabPoint.position = overrideGrabberVisualTransform.position;
			physGrabPoint.rotation = overrideGrabberVisualTransform.rotation;
		}
	}

	public void OverrideAimTransform(Transform aimTransform, float time = 0.1f)
	{
		overrideAimTransform = aimTransform;
		overrideAimTransformTimer = time;
	}

	private void OverrideAimTransformTick()
	{
		if (overrideAimTransformTimer > 0f)
		{
			overrideAimTransformTimer -= Time.fixedDeltaTime;
			if (!overrideAimTransform)
			{
				overrideAimTransformTimer = 0f;
			}
		}
	}

	public void OverrideGrabRelease(int releaseObjectViewID, float _disableTimer = 0.5f)
	{
		if (SemiFunc.IsMultiplayer() && !SemiFunc.IsMasterClient() && !photonView.IsMine)
		{
			return;
		}
		if (!SemiFunc.IsMultiplayer())
		{
			ReleaseObject(releaseObjectViewID, _disableTimer);
			return;
		}
		Player player = (photonView ? photonView.Owner : null);
		if (player != null)
		{
			int num = ((releaseObjectViewID == -1) ? (-1) : grabRevision);
			photonView.RPC("ReleaseObjectRPC", player, false, _disableTimer, releaseObjectViewID, num);
		}
	}

	public void OverrideGrabDisable(float _time)
	{
		if (_time > grabDisableTimer)
		{
			grabDisableTimer = _time;
		}
	}

	private void OverrideGrabTick()
	{
		if (overrideGrabTimer <= 0f)
		{
			if (overrideGrabRelease && (!overrideGrabTarget || grabbedPhysGrabObject == overrideGrabTarget))
			{
				OverrideGrabRelease(-1);
			}
			overrideGrabRelease = false;
			overrideGrabTarget = null;
		}
		if (overrideGrabTimer > 0f)
		{
			overrideGrabTimer -= Time.deltaTime;
			if ((bool)overrideGrabTarget && grabbedPhysGrabObject != overrideGrabTarget)
			{
				ForceGrabPhysObject(overrideGrabTarget);
			}
		}
	}

	private void OverrideBeamColorTick()
	{
		if (overrideBeamColorTimer <= 0f && currentBeamColor == overrideBeamColor)
		{
			prevColorState = -1;
			ColorStates();
		}
		if (overrideBeamColorTimer > 0f)
		{
			if (currentBeamColor != overrideBeamColor)
			{
				ColorStateSetColor(overrideBeamColor, overrideBeamColor);
			}
			overrideBeamColorTimer -= Time.fixedDeltaTime;
		}
	}

	private void OverrideOverchargeDisableTick()
	{
		if (overrideOverchargeDisableTimer > 0f)
		{
			OverchargeResetValues();
			overrideOverchargeDisableTimer -= Time.fixedDeltaTime;
		}
	}

	private void OverrideSpecialPowersLogic()
	{
		physGrabBeamScript.GrabDisableLoopActive(overrideDisableSpecialGrabPowers);
		if (SemiFunc.IsMultiplayer() && !playerAvatar.photonView.IsMine)
		{
			return;
		}
		if (overrideDisableSpecialGrabPowersZapCooldown > 0f)
		{
			overrideDisableSpecialGrabPowersZapCooldown -= Time.deltaTime;
		}
		bool flag = false;
		if (overrideDisableSpecialGrabPowersTimer > 0f)
		{
			overrideDisableSpecialGrabPowersTimer -= Time.deltaTime;
			flag = true;
		}
		if (flag != overrideDisableSpecialGrabPowers)
		{
			overrideDisableSpecialGrabPowers = flag;
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("OverrideDisableSpecialGrabPowersSetRPC", RpcTarget.All, flag);
			}
		}
	}

	[PunRPC]
	public void OverrideDisableSpecialGrabPowersSetRPC(bool _active, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.OwnerOnlyRPC(_info, photonView))
		{
			overrideDisableSpecialGrabPowers = _active;
		}
	}

	public void OverrideDisableSpecialGrabPowers(float _time = 1f)
	{
		if (SemiFunc.IsMultiplayer() && !photonView.IsMine)
		{
			Debug.LogError("Disabling special grab powers should only be handled by the owner of the grabber!");
		}
		else
		{
			overrideDisableSpecialGrabPowersTimer = Mathf.Max(overrideDisableSpecialGrabPowersTimer, _time);
		}
	}

	private void GrabDisableZapTrigger(Vector3 _position)
	{
		if (!SemiFunc.IsMultiplayer())
		{
			GrabDisableZapRPC(_position);
			return;
		}
		photonView.RPC("GrabDisableZapRPC", RpcTarget.All, _position);
	}

	[PunRPC]
	public void GrabDisableZapRPC(Vector3 _position, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.OwnerOnlyRPC(_info, photonView))
		{
			physGrabBeamScript.GrabDisableZap(_position);
		}
	}

	public void GrabberHeal()
	{
		if (!healing)
		{
			photonView.RPC("HealStart", RpcTarget.All);
		}
	}

	private void ColorStateSetColor(Color mainColor, Color emissionColor)
	{
		currentBeamColor = mainColor;
		Material material = physGrabBeam.GetComponent<LineRenderer>().material;
		Material material2 = physGrabPointVisual1.GetComponent<MeshRenderer>().material;
		Material material3 = physGrabPointVisual2.GetComponent<MeshRenderer>().material;
		Material material4 = physGrabPointVisualRotate.GetComponent<MeshRenderer>().material;
		Light grabberLight = playerAvatar.playerAvatarVisuals.playerAvatarRightArm.grabberLight;
		Material material5 = playerAvatar.playerAvatarVisuals.playerAvatarRightArm.grabberOrbSpheres[0].GetComponent<MeshRenderer>().material;
		Material material6 = playerAvatar.playerAvatarVisuals.playerAvatarRightArm.grabberOrbSpheres[1].GetComponent<MeshRenderer>().material;
		if ((bool)material)
		{
			material.color = mainColor;
		}
		if ((bool)material)
		{
			material.SetColor("_EmissionColor", emissionColor);
		}
		if ((bool)material2)
		{
			material2.color = mainColor;
		}
		if ((bool)material2)
		{
			material2.SetColor("_EmissionColor", emissionColor);
		}
		if ((bool)material3)
		{
			material3.color = mainColor;
		}
		if ((bool)material3)
		{
			material3.SetColor("_EmissionColor", emissionColor);
		}
		if ((bool)material4)
		{
			material4.color = mainColor;
		}
		if ((bool)material4)
		{
			material4.SetColor("_EmissionColor", emissionColor);
		}
		if ((bool)grabberLight)
		{
			grabberLight.color = mainColor;
		}
		if ((bool)material5)
		{
			material5.color = mainColor;
		}
		if ((bool)material5)
		{
			material5.SetColor("_EmissionColor", emissionColor);
		}
		if ((bool)material6)
		{
			material6.color = mainColor;
		}
		if ((bool)material6)
		{
			material6.SetColor("_EmissionColor", emissionColor);
		}
	}

	public void OverrideColorToGreen(float time = 0.1f)
	{
		colorState = 1;
		colorStateOverrideTimer = time;
	}

	public void OverrideAlwaysGrabbable(float time = 0.1f)
	{
		overrideAlwaysGrabbableTimer = time;
	}

	public void OverrideColorToPurple(float time = 0.1f)
	{
		colorState = 2;
		colorStateOverrideTimer = time;
	}

	private void ColorStates()
	{
		if (prevColorState != colorState)
		{
			prevColorState = colorState;
			Color color = new Color(1f, 0.1856f, 0f, 0.15f);
			Color color2 = new Color(1f, 0.1856f, 0f, 1f);
			if (colorState == 0)
			{
				color = (VideoGreenScreen.instance ? new Color(1f, 0.1856f, 0f, 1f) : new Color(1f, 0.1856f, 0f, 0.15f));
				color2 = new Color(1f, 0.1856f, 0f, 1f);
				ColorStateSetColor(color, color2);
			}
			else if (colorState == 1)
			{
				color = (VideoGreenScreen.instance ? new Color(0f, 1f, 0f, 1f) : new Color(0f, 1f, 0f, 0.15f));
				color2 = new Color(0f, 1f, 0f, 1f);
				ColorStateSetColor(color, color2);
			}
			else if (colorState == 2)
			{
				color = (VideoGreenScreen.instance ? new Color(1f, 0f, 1f, 1f) : new Color(1f, 0f, 1f, 0.15f));
				color2 = new Color(1f, 0f, 1f, 1f);
				ColorStateSetColor(color, color2);
			}
			else if (colorState == 3)
			{
				color = (VideoGreenScreen.instance ? new Color(0f, 0.5f, 1f, 1f) : new Color(0f, 0.5f, 1f, 0.15f));
				color2 = new Color(0f, 0.5f, 1f, 1f);
				ColorStateSetColor(color, color2);
			}
		}
	}

	private void ColorStateTick()
	{
		if (colorStateOverrideTimer > 0f)
		{
			colorStateOverrideTimer -= Time.fixedDeltaTime;
		}
		else
		{
			colorState = 0;
		}
	}

	[PunRPC]
	private void HealStart(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.OwnerOnlyRPC(_info, photonView))
		{
			physGrabBeam.GetComponent<LineRenderer>().material = physGrabBeamMaterialBatteryCharge;
			physGrabPointVisual1.GetComponent<MeshRenderer>().material = physGrabBeamMaterialBatteryCharge;
			physGrabPointVisual2.GetComponent<MeshRenderer>().material = physGrabBeamMaterialBatteryCharge;
			physGrabBeam.GetComponent<PhysGrabBeam>().scrollSpeed = new Vector2(-5f, 0f);
			physGrabBeam.GetComponent<PhysGrabBeam>().lineMaterial = physGrabBeam.GetComponent<LineRenderer>().material;
			healing = true;
		}
	}

	private void ResetBeam()
	{
		if (healing)
		{
			physGrabBeam.GetComponent<LineRenderer>().material = physGrabBeamMaterial;
			physGrabPointVisual1.GetComponent<MeshRenderer>().material = physGrabBeamMaterial;
			physGrabPointVisual2.GetComponent<MeshRenderer>().material = physGrabBeamMaterial;
			physGrabBeam.GetComponent<PhysGrabBeam>().scrollSpeed = physGrabBeam.GetComponent<PhysGrabBeam>().originalScrollSpeed;
			physGrabBeam.GetComponent<PhysGrabBeam>().lineMaterial = physGrabBeam.GetComponent<LineRenderer>().material;
			healing = false;
		}
	}

	public void ChangeBeamAlpha(float alpha)
	{
		if (physGramBeamAlphaTimer == -123f)
		{
			physGrabBeamAlpha = physGrabBeamAlphaOriginal;
		}
		physGrabBeamAlphaChangeTo = alpha;
		physGramBeamAlphaTimer = 0.1f;
		physGrabBeamAlphaChangeProgress = 0f;
	}

	private void TickerBeamAlphaChange()
	{
		if (physGramBeamAlphaTimer > 0f)
		{
			physGrabBeamAlpha = Mathf.Lerp(physGrabBeamAlpha, physGrabBeamAlphaChangeTo, physGrabBeamAlphaChangeProgress);
			if (physGrabBeamAlphaChangeProgress < 1f)
			{
				physGrabBeamAlphaChangeProgress += 4f * Time.deltaTime;
				Material material = physGrabBeam.GetComponent<LineRenderer>().material;
				material.SetColor("_Color", new Color(material.color.r, material.color.g, material.color.b, physGrabBeamAlpha));
				Material material2 = physGrabPointVisual1.GetComponent<MeshRenderer>().material;
				Material material3 = physGrabPointVisual2.GetComponent<MeshRenderer>().material;
				material2.SetColor("_Color", new Color(material2.color.r, material2.color.g, material2.color.b, physGrabBeamAlpha));
				material3.SetColor("_Color", new Color(material3.color.r, material3.color.g, material3.color.b, physGrabBeamAlpha));
			}
		}
		else if (physGramBeamAlphaTimer != -123f)
		{
			physGrabBeamAlphaChangeProgress = 0f;
			Material material4 = physGrabBeam.GetComponent<LineRenderer>().material;
			material4.SetColor("_Color", new Color(material4.color.r, material4.color.g, material4.color.b, physGrabBeamAlphaOriginal));
			Material material5 = physGrabPointVisual1.GetComponent<MeshRenderer>().material;
			Material material6 = physGrabPointVisual2.GetComponent<MeshRenderer>().material;
			material5.SetColor("_Color", new Color(material5.color.r, material5.color.g, material5.color.b, physGrabBeamAlphaOriginal));
			material6.SetColor("_Color", new Color(material6.color.r, material6.color.g, material6.color.b, physGrabBeamAlphaOriginal));
			physGramBeamAlphaTimer = -123f;
		}
		if (physGramBeamAlphaTimer > 0f)
		{
			physGramBeamAlphaTimer -= Time.deltaTime;
		}
	}

	public Quaternion GetRotationInput()
	{
		Quaternion quaternion = Quaternion.AngleAxis(mouseTurningVelocity.y, Vector3.right);
		Quaternion quaternion2 = Quaternion.AngleAxis(0f - mouseTurningVelocity.x, Vector3.up);
		Quaternion quaternion3 = Quaternion.AngleAxis(mouseTurningVelocity.z, Vector3.forward);
		return quaternion2 * quaternion * quaternion3;
	}

	private Vector3 ObjectTurnAccelerationGet(float _mass)
	{
		InputManager inputManager = InputManager.instance;
		Vector3 vector = inputManager.LookInputGet(out var _device, _useStickTravel: true);
		if (_device is Gamepad)
		{
			float num = Mathf.InverseLerp(0.2f, 1f, vector.magnitude);
			float num2 = Mathf.Lerp(0.5f, 2.5f, num * num);
			float num3 = Mathf.Pow(4f, ((float)inputManager.inputPercentSettings[InputPercentSetting.RotationSensitivityGamepad] - 50f) / 50f);
			vector = Vector3.ClampMagnitude(vector * (num2 * num3), 5f);
		}
		else
		{
			vector *= Mathf.Lerp(0.2f, 2.5f, GameplayManager.instance.aimSensitivity / 100f);
			if (_device is Pointer)
			{
				if (Time.unscaledDeltaTime <= 0f)
				{
					return Vector3.zero;
				}
				vector /= Time.unscaledDeltaTime * 144f;
			}
			vector.x = Mathf.Clamp(vector.x, -5f, 5f);
			vector.y = Mathf.Clamp(vector.y, -5f, 5f);
		}
		float num4 = Mathf.Lerp(0.1f, 1f, _mass * 0.05f);
		float num5 = ((overrideGrabStrength >= 0f) ? overrideGrabStrength : grabStrength);
		if (grabbedPhysGrabObject.impactDetector.isCart)
		{
			num5 *= 0.25f;
		}
		return vector * (225f * num4 * num5);
	}

	private float ObjectTurnMassGet()
	{
		if (!grabbedPhysGrabObject.rb)
		{
			return 1f;
		}
		return Mathf.Max(1f, grabbedPhysGrabObject.rb.mass);
	}

	private void ObjectTurningInputUpdate()
	{
		if (!isLocal)
		{
			return;
		}
		bool flag = grabbed && (bool)grabbedPhysGrabObject && PlayerController.instance.InputDisableTimer <= 0f && SemiFunc.InputHold(InputKey.Rotate);
		if (flag)
		{
			isRotatingTimer = 0.1f;
		}
		if (!overrideDisableRotationControls)
		{
			bool flag2 = isRotatingTimer > 0f;
			if (flag2 && !isRotating && (bool)grabbedObjectTransform)
			{
				mouseTurningVelocity = Vector3.zero;
			}
			isRotating = flag2;
		}
		if (isRotatingTimer > 0f)
		{
			isRotatingTimer -= Time.deltaTime;
		}
		if (grabbed && (bool)grabbedPhysGrabObject)
		{
			Vector3 acceleration = (flag ? ObjectTurnAccelerationGet(ObjectTurnMassGet()) : Vector3.zero);
			ObjectTurnVelocityUpdate(acceleration, Time.deltaTime);
		}
	}

	private void ObjectTurnVelocityUpdate(Vector3 _acceleration, float _deltaTime)
	{
		float num = (isRotating ? 1f : 10f);
		float num2 = Mathf.Pow(1f - num / 144f, _deltaTime * 144f);
		mouseTurningVelocity = mouseTurningVelocity * num2 + _acceleration * ((1f - num2) / num);
		mouseTurningVelocity = Vector3.ClampMagnitude(mouseTurningVelocity, 70f);
		if (_acceleration.sqrMagnitude == 0f && mouseTurningVelocity.sqrMagnitude <= 0.0001f)
		{
			mouseTurningVelocity = Vector3.zero;
		}
	}

	private void ObjectTurningGridUpdate()
	{
		if (grabbed && (bool)grabbedPhysGrabObject && (bool)physGrabPointVisualGrid)
		{
			physGrabPointVisualGrid.position = grabbedPhysGrabObject.midPoint;
			if (isRotating && !(objectTurningObject != grabbedPhysGrabObject))
			{
				float t = (float)((Time.timeAsDouble - Time.fixedTimeAsDouble) / (double)Time.fixedDeltaTime);
				physGrabPointVisualGrid.rotation = Quaternion.Slerp(prevTurnGridRotation, turnGridRotation, t);
			}
		}
	}

	private void ObjectTurning()
	{
		if ((bool)objectTurningObject && (!grabbed || objectTurningObject != grabbedPhysGrabObject))
		{
			objectTurningObject = null;
		}
		if (!grabbedPhysGrabObject)
		{
			return;
		}
		if (!grabbed)
		{
			mouseTurningVelocity = Vector3.zero;
			physGrabPointVisualGrid.gameObject.SetActive(value: false);
			isRotating = false;
			return;
		}
		if (!isLocal && mouseTurningVelocity != Vector3.zero)
		{
			if (remoteRotationSampleTimer <= 0f)
			{
				ObjectTurnVelocityUpdate(Vector3.zero, Time.fixedDeltaTime);
			}
			if (remoteRotationSampleTimer > 0f)
			{
				remoteRotationSampleTimer -= Time.fixedDeltaTime;
			}
		}
		cameraRelativeGrabbedForward = cameraRelativeGrabbedForward.normalized;
		cameraRelativeGrabbedUp = cameraRelativeGrabbedUp.normalized;
		if (isRotating)
		{
			float num = ObjectTurnMassGet();
			if (objectTurningObject != grabbedPhysGrabObject)
			{
				turnGridRotation = physGrabPointVisualGrid.rotation;
			}
			objectTurningObject = grabbedPhysGrabObject;
			if (!isLocal || !DebugCommandHandler.instance.hideGrabber)
			{
				physGrabPointVisualGrid.gameObject.SetActive(value: true);
			}
			Transform overrideTransform = playerAvatar.localCamera.GetOverrideTransform();
			if (physRotatingTimer <= 0f)
			{
				physRotatingTimer = 0.25f;
				cameraRelativeGrabbedForward = overrideTransform.InverseTransformDirection(grabbedObjectTransform.forward);
				cameraRelativeGrabbedUp = overrideTransform.InverseTransformDirection(grabbedObjectTransform.up);
				turnGridRotation = grabbedObjectTransform.rotation;
			}
			physRotatingTimer = 0.25f;
			prevTurnGridRotation = turnGridRotation;
			float num2 = Mathf.Clamp(1f / num, 0f, 0.5f);
			if (num2 != 0f)
			{
				grabbedPhysGrabObject.OverrideAngularDrag(40f * num2);
			}
			Quaternion quaternion = Quaternion.AngleAxis(mouseTurningVelocity.y, overrideTransform.right);
			Quaternion quaternion2 = Quaternion.AngleAxis(0f - mouseTurningVelocity.x, overrideTransform.up);
			Quaternion quaternion3 = Quaternion.AngleAxis(mouseTurningVelocity.z, overrideTransform.forward);
			Quaternion quaternion4 = quaternion2 * quaternion * quaternion3;
			float value = 1f / num;
			value = Mathf.Clamp(value, 0f, 1f);
			if (num < grabbedPhysGrabObject.massOriginal && (bool)grabbedPhysGrabObject.roomVolumeCheck && grabbedPhysGrabObject.roomVolumeCheck.currentSize.magnitude > 1f)
			{
				value = 0.25f;
			}
			quaternion4 = Quaternion.SlerpUnclamped(Quaternion.identity, quaternion4, Time.fixedDeltaTime * 20f * value);
			Quaternion quaternion5 = quaternion4 * turnGridRotation;
			Quaternion rotation = grabbedObjectTransform.rotation;
			float num3 = Quaternion.Angle(rotation, quaternion5);
			float num4 = 45f;
			if (num3 > num4)
			{
				float t = num4 / num3;
				quaternion5 = Quaternion.Slerp(rotation, quaternion5, t);
			}
			cameraRelativeGrabbedForward = overrideTransform.InverseTransformDirection(grabbedObjectTransform.forward);
			cameraRelativeGrabbedUp = overrideTransform.InverseTransformDirection(grabbedObjectTransform.up);
			foreach (PhysGrabber item in grabbedPhysGrabObject.playerGrabbing)
			{
				Transform overrideTransform2 = item.playerAvatar.localCamera.GetOverrideTransform();
				item.cameraRelativeGrabbedForward = overrideTransform2.InverseTransformDirection(quaternion5 * Vector3.forward);
				item.cameraRelativeGrabbedUp = overrideTransform2.InverseTransformDirection(quaternion5 * Vector3.up);
			}
			float t2 = 1f - Mathf.Pow(71f / 72f, Time.fixedDeltaTime * 144f);
			turnGridRotation = Quaternion.Slerp(quaternion5, grabbedObjectTransform.rotation, t2);
		}
		else
		{
			ObjectTurningRelease();
			physGrabPointVisualGrid.gameObject.SetActive(value: false);
		}
	}

	private void ObjectTurningRelease()
	{
		PhysGrabObject physGrabObject = objectTurningObject;
		objectTurningObject = null;
		if (!physGrabObject || physGrabObject.isGun || physGrabObject.isMelee)
		{
			return;
		}
		mouseTurningVelocity = Vector3.zero;
		currentTorqueForce = Vector3.zero;
		foreach (PhysGrabber item in physGrabObject.playerGrabbing)
		{
			if ((bool)item && item != this && item.grabbedPhysGrabObject == physGrabObject && item.isRotating)
			{
				return;
			}
		}
		physGrabObject.RotationRelease();
		Quaternion rotation = physGrabObject.rb.rotation;
		foreach (PhysGrabber item2 in physGrabObject.playerGrabbing)
		{
			if (!item2 || item2.grabbedPhysGrabObject != physGrabObject || !item2.grabbedObjectTransform || !item2.playerAvatar || !item2.playerAvatar.localCamera)
			{
				continue;
			}
			Transform overrideTransform = item2.playerAvatar.localCamera.GetOverrideTransform();
			item2.mouseTurningVelocity = Vector3.zero;
			Quaternion rotation2 = item2.GamepadMeleeRotationGet() * item2.physRotation;
			Vector3 vector = (item2.overrideGrabPointTransform ? item2.overrideGrabPointTransform.position : item2.grabbedObjectTransform.TransformPoint(item2.localGrabPosition));
			Vector3 vector2 = Quaternion.Inverse(physGrabObject.transform.rotation) * (vector - physGrabObject.transform.position);
			vector = physGrabObject.rb.position + rotation * vector2;
			if (physGrabObject.GrabHoldRotationTryGet(item2, rotation, vector, out var holdRotation))
			{
				Quaternion quaternion = Quaternion.Inverse(rotation2) * Quaternion.Inverse(overrideTransform.rotation) * holdRotation;
				item2.cameraRelativeGrabbedForward = quaternion * Vector3.forward;
				item2.cameraRelativeGrabbedUp = quaternion * Vector3.up;
				item2.cameraRelativeGrabbedRight = quaternion * Vector3.right;
				item2.currentTorqueForce = Vector3.zero;
				if ((bool)item2.physGrabPointVisualGrid)
				{
					item2.physGrabPointVisualGrid.rotation = rotation;
				}
			}
		}
	}

	private void OverrideGrabPointTimer()
	{
		if (overrideGrabPointTimer > 0f)
		{
			overrideGrabPointTimer -= Time.fixedDeltaTime;
		}
		else
		{
			overrideGrabPointTransform = null;
		}
	}

	private void FixedUpdate()
	{
		OverrideGrabPointTimer();
		OverrideDisableRotationControlsTick();
		PhysGrabInTumbleStateLookAtCameraDirection();
		ClimbPhysLogic();
		if (isLocal && isRotating && !overrideDisableRotationControls)
		{
			SemiFunc.CameraOverrideStopAim();
		}
		ObjectTurning();
		if (physRotatingTimer > 0f)
		{
			physRotatingTimer -= Time.fixedDeltaTime;
		}
		if (stopRotationTimer > 0f)
		{
			stopRotationTimer -= Time.fixedDeltaTime;
		}
		ColorStateTick();
	}

	private void PushingPullingChecker()
	{
		if (!isLocal)
		{
			return;
		}
		if (overrideGrabDistanceTimer > 0f)
		{
			pullerDistance = overrideGrabDistance;
			prevPullerDistance = pullerDistance;
		}
		if (overrideMinimumGrabDistanceTimer > 0f && minDistanceFromPlayer < overrideMinimumGrabDistance)
		{
			minDistanceFromPlayer = overrideMinimumGrabDistance;
		}
		bool flag = grabState == GrabState.Climb && (PlayerController.instance.InputDisableTimer > 0f || GameDirector.instance.DisableInput || physGrabForcesDisabledTimer > 0f || SemiFunc.InputHold(InputKey.Rotate));
		if (!grabbed | flag)
		{
			isPushing = false;
			isPulling = false;
			isPushingTimer = 0f;
			isPullingTimer = 0f;
			prevPullerDistance = pullerDistance;
			return;
		}
		if (initialPressTimer > 0f)
		{
			prevPullerDistance = pullerDistance;
			isPushingTimer = 0f;
		}
		float num = InputManager.instance.KeyPullAndPush();
		if (num > 0f)
		{
			isPushingTimer = 0.1f;
			if (grabState == GrabState.Climb)
			{
				isPullingTimer = 0f;
			}
		}
		if (num < 0f)
		{
			isPullingTimer = 0.1f;
			if (grabState == GrabState.Climb)
			{
				isPushingTimer = 0f;
			}
		}
		if (isPushingTimer > 0f)
		{
			TutorialDirector.instance.playerPushedAndPulled = true;
			isPushing = true;
			isPushingTimer -= Time.deltaTime;
		}
		else
		{
			isPushing = false;
		}
		if (isPullingTimer > 0f)
		{
			TutorialDirector.instance.playerPushedAndPulled = true;
			isPulling = true;
			isPullingTimer -= Time.deltaTime;
		}
		else
		{
			isPulling = false;
		}
		if (overrideGrabDistanceTimer > 0f)
		{
			pullerDistance = overrideGrabDistance;
		}
	}

	public void OverridePullDistanceIncrement(float distSpeed)
	{
		pullerDistance += distSpeed;
	}

	private void OverchargeResetValues()
	{
		physGrabBeamOverCharge = 0;
		physGrabBeamOverChargeFloat = 0f;
		physGrabBeamOverChargeAmount = 0f;
		physGrabBeamOverChargeTimer = 0f;
	}

	private void OnDisable()
	{
		ClimbSwingReset();
		gamepadGrabCursor.Reset();
		GamepadMeleeRotationReset();
		mountedVehicle = null;
		mountedMounting = null;
		vehicleGrabReleaseTimer = 0f;
		OverchargeResetValues();
		overrideMinimumGrabTimer = 0f;
		overrideMinimumGrabDuration = 0f;
		overrideMinimumGrabTarget = null;
	}

	private void OnEnable()
	{
		gamepadGrabCursor.Reset();
		GamepadMeleeRotationReset();
		OverchargeResetValues();
	}

	private bool UpdateMountedVehicleGrab()
	{
		if (!isLocal)
		{
			return false;
		}
		ItemVehicle itemVehicle = ((grabbed && (bool)grabbedPhysGrabObject) ? ItemVehicle.GetVehicleForPlayer(playerAvatar) : null);
		if ((bool)itemVehicle && itemVehicle.physGrabObject != grabbedPhysGrabObject)
		{
			itemVehicle = null;
		}
		SemiMounting semiMounting = ((grabbed && (bool)grabbedPhysGrabObject) ? grabbedPhysGrabObject.GetComponent<SemiMounting>() : null);
		if ((bool)semiMounting && !semiMounting.VehicleGrabActive(playerAvatar))
		{
			semiMounting = null;
		}
		InputModes currentMode = InputManager.instance.CurrentMode;
		if (mountedMounting == semiMounting && mountedVehicle == itemVehicle && ((!itemVehicle && !semiMounting) || mountedVehicleInputMode == currentMode))
		{
			return false;
		}
		mountedVehicle = itemVehicle;
		mountedMounting = semiMounting;
		mountedVehicleInputMode = currentMode;
		InputKey key = (MountedVehicleGrab ? InputKey.VehicleGrab : InputKey.Grab);
		toggleGrab = grabbed && InputManager.instance.InputToggleGet(key);
		toggleGrabTimer = (toggleGrab ? 0.1f : 0f);
		return MountedVehicleGrab;
	}

	internal bool GrabInputActiveGet(bool grabHeld, bool grabPressed, bool vehicleGrabStarted)
	{
		bool result = grabHeld || toggleGrab;
		bool flag = grabbed && MountedVehicleGrab;
		bool flag2 = VehicleMountingLocksInput();
		bool flag3 = InputManager.instance.InputToggleGet(flag ? InputKey.VehicleGrab : InputKey.Grab);
		if (flag3)
		{
			if ((!vehicleGrabStarted && !flag2 && PlayerController.instance.InputDisableTimer <= 0f) & grabPressed)
			{
				toggleGrab = !toggleGrab;
				if (toggleGrab)
				{
					toggleGrabTimer = 0.1f;
				}
			}
		}
		else if (toggleGrab && ((flag | grabHeld) || !GameplayManager.instance.itemUnequipAutoHold))
		{
			toggleGrab = false;
		}
		if (flag2)
		{
			return true;
		}
		if (flag)
		{
			if (!flag3)
			{
				return grabHeld;
			}
			return toggleGrab;
		}
		return result;
	}

	internal bool VehicleMountingLocksInput()
	{
		if (!grabbed || !grabbedPhysGrabObject || !playerAvatar || playerAvatar.isDisabled)
		{
			return false;
		}
		if ((bool)mountedVehicle)
		{
			return mountedVehicle.MountingInProgress(playerAvatar);
		}
		if ((bool)mountedMounting)
		{
			return mountedMounting.MountingLocksInput(playerAvatar);
		}
		return false;
	}

	private void Update()
	{
		bool vehicleGrabStarted = UpdateMountedVehicleGrab();
		isPushingAndChangedRange = false;
		isPullingAndChangedRange = false;
		StateMachine();
		OverrideGrabTick();
		OverrideMinimumGrabTimeTick();
		OverrideOverchargeDisableTick();
		OverrideBeamColorTick();
		OverrideAimTransformTick();
		OverrideSpecialPowersLogic();
		OverrideDiscoverSkipListLogic();
		PushingPullingChecker();
		ColorStates();
		ObjectTurningInputUpdate();
		ObjectTurningGridUpdate();
		PhysGrabOverChargeLogic();
		if ((bool)grabbedObjectTransform && grabbedObjectTransform.name == playerAvatar.healthGrab.name)
		{
			OverrideColorToGreen();
		}
		OverrideGrabDistanceTick();
		OverrideGrabStrengthTick();
		TickerBeamAlphaChange();
		if (initialPressTimer > 0f)
		{
			initialPressTimer -= Time.deltaTime;
		}
		if (physGrabForcesDisabledTimer > 0f)
		{
			physGrabForcesDisabledTimer -= Time.deltaTime;
		}
		if (physPushPullTimer > 0f)
		{
			physPushPullTimer -= Time.deltaTime;
		}
		if (grabbed && (bool)grabbedObjectTransform)
		{
			if (!overrideGrabPointTransform)
			{
				physGrabPoint.position = grabbedObjectTransform.TransformPoint(localGrabPosition);
			}
			else
			{
				physGrabPoint.position = overrideGrabPointTransform.position;
			}
		}
		if (isLocal)
		{
			if (PlayerController.instance.InputDisableTimer <= 0f && !SemiFunc.InputHold(InputKey.Rotate))
			{
				float num = InputManager.instance.KeyPullAndPush();
				if (InputManager.instance.KeyPullAndPushAnalog(out var axis))
				{
					pullerDistance += axis * Mathf.Abs(axis) * gamepadPushPullSpeed * Time.deltaTime;
				}
				else if (num > 0f)
				{
					pullerDistance += 0.2f;
				}
				else if (num < 0f)
				{
					pullerDistance -= 0.2f;
				}
			}
			if (overrideGrabDistanceTimer > 0f)
			{
				if (overrideGrabDistance > 0f)
				{
					pullerDistance = overrideGrabDistance;
				}
			}
			else
			{
				pullerDistance = Mathf.Clamp(pullerDistance, minDistanceFromPlayer, Mathf.Min(grabRange, maxDistanceFromPlayer));
			}
			Transform overrideTransform = playerAvatar.localCamera.GetOverrideTransform();
			Transform aimTransform = ((!(overrideAimTransformTimer > 0f)) ? overrideTransform : overrideAimTransform);
			physGrabPointPlane.position = GamepadGrabTargetGet(overrideTransform, aimTransform);
			if (grabbed && (grabState == GrabState.Climb || gamepadGrabCursor.offset != Vector2.zero))
			{
				physGrabPointPullerPosition = physGrabPointPuller.position;
			}
		}
		else if (overrideGrabDistanceTimer <= 0f)
		{
			pullerDistance = Vector3.Distance(physGrabPointPuller.position, playerAvatar.localCamera.GetOverrideTransform().position);
		}
		if (isPushing && pullerDistance > prevPullerDistanceRange)
		{
			isPushingAndChangedRange = true;
		}
		if (isPulling && pullerDistance < prevPullerDistanceRange)
		{
			isPullingAndChangedRange = true;
		}
		prevPullerDistanceRange = pullerDistance;
		GamepadMeleeRotationUpdate();
		if ((bool)physGrabBeamComponent.PhysGrabPointOrigin)
		{
			grabberAudioTransform.position = physGrabBeamComponent.PhysGrabPointOrigin.position;
		}
		loopSound.PlayLoop(physGrabBeamActive, 10f, 10f);
		ShowValue();
		if (!isLocal)
		{
			return;
		}
		bool flag = SemiFunc.InputHold(InputKey.Grab);
		if (vehicleGrabReleaseTimer > 0f)
		{
			vehicleGrabReleaseTimer = (flag ? 0.1f : Mathf.Max(0f, vehicleGrabReleaseTimer - Time.deltaTime));
		}
		bool flag2 = GrabInputActiveGet(flag, SemiFunc.InputDown(InputKey.Grab), vehicleGrabStarted);
		if (!MountedVehicleGrab && debugStickyGrabber && !SemiFunc.InputHold(InputKey.Rotate))
		{
			flag2 = true;
		}
		if (toggleGrabTimer > 0f)
		{
			toggleGrabTimer -= Time.deltaTime;
		}
		else if (!grabbed && toggleGrab)
		{
			toggleGrab = false;
		}
		if (overrideGrabTimer > 0f && (bool)overrideGrabTarget && (flag || toggleGrab))
		{
			overrideGrabTarget = null;
		}
		if (overrideGrabTimer > 0f)
		{
			flag2 = true;
		}
		else if (PlayerController.instance.InputDisableTimer > 0f && !toggleGrab)
		{
			flag2 = false;
		}
		if (VehicleMountingLocksInput())
		{
			flag2 = true;
		}
		if (vehicleGrabReleaseTimer > 0f)
		{
			flag2 = false;
		}
		if (grabState == GrabState.Climb && !playerAvatar.isTumbling)
		{
			flag2 = false;
		}
		bool flag3 = false;
		if (flag2 && !grabbed)
		{
			if (grabDisableTimer <= 0f)
			{
				flag3 = true;
			}
		}
		else if (!flag2 && grabbed && !OverrideMinimumGrabTimeActive())
		{
			ReleaseObject(-1);
		}
		if (LevelGenerator.Instance.Generated && PlayerController.instance.InputDisableTimer <= 0f)
		{
			if ((grabCheckTimer <= 0f) | flag3)
			{
				grabCheckTimer = 0.02f;
				RayCheck(flag3);
			}
			else
			{
				grabCheckTimer -= Time.deltaTime;
			}
		}
		PhysGrabLogic();
		if (grabDisableTimer > 0f)
		{
			grabDisableTimer -= Time.deltaTime;
		}
	}

	private void PhysGrabLogic()
	{
		if (overrideAlwaysGrabbableTimer > 0f)
		{
			overrideAlwaysGrabbableTimer -= Time.deltaTime;
		}
		grabReleaseDistance = Mathf.Max(grabRange * 2f, 10f);
		if (!grabbed)
		{
			return;
		}
		if (grabState != GrabState.Climb)
		{
			if (physRotatingTimer > 0f)
			{
				Aim.instance.SetState(Aim.State.Rotate);
			}
			else if (physPushPullTimer > 0f)
			{
				Aim.instance.SetState(Aim.State.PushPull);
			}
			else if (overrideAlwaysGrabbableTimer > 0f || (bool)ArenaRace.instance)
			{
				Aim.instance.SetState(Aim.State.Grabbable);
			}
			else
			{
				Aim.instance.SetState(Aim.State.Grab);
			}
		}
		if (Vector3.Distance(physGrabPoint.position, playerAvatar.PlayerVisionTarget.VisionTransform.position) > grabReleaseDistance && overrideAlwaysGrabbableTimer <= 0f && !ArenaRace.instance && !OverrideMinimumGrabTimeActive())
		{
			ReleaseObject(-1);
			return;
		}
		if ((bool)grabbedPhysGrabObject)
		{
			if (!grabbedPhysGrabObject.enabled || grabbedPhysGrabObject.dead || !grabbedPhysGrabObjectCollider || !grabbedPhysGrabObjectCollider.enabled)
			{
				ReleaseObject(-1);
				return;
			}
		}
		else if ((bool)grabbedStaticGrabObject)
		{
			if (!grabbedStaticGrabObject.isActiveAndEnabled || grabbedStaticGrabObject.dead)
			{
				ReleaseObject(-1);
				return;
			}
		}
		else if (grabState != GrabState.Climb)
		{
			ReleaseObject(-1);
			return;
		}
		physGrabPointPullerPosition = physGrabPointPuller.position;
		PhysGrabStarted();
		PhysGrabBeamActivate();
	}

	private void PhysGrabBeamActivate()
	{
		if (GameManager.instance.gameMode == 0)
		{
			if (!physGrabBeamActive)
			{
				if (!isLocal || !DebugCommandHandler.instance.hideGrabber)
				{
					physGrabBeamScript.lineRenderer.enabled = true;
				}
				physGrabForcesDisabledTimer = 0f;
				physGrabBeamComponent.physGrabPointPullerSmoothPosition = physGrabPoint.position;
				physGrabBeamActive = true;
				PhysGrabStartEffects();
			}
		}
		else if (!physGrabBeamActive)
		{
			photonView.RPC("PhysGrabBeamActivateRPC", RpcTarget.All);
			physGrabBeamActive = true;
		}
	}

	public void ShowValue()
	{
		if ((!isLocal && (!SpectateCamera.instance || !SpectateCamera.instance.CheckState(SpectateCamera.State.Normal) || !(SpectateCamera.instance.player == playerAvatar) || !physGrabPoint.gameObject.activeSelf)) || !grabbed || !grabbedPhysGrabObject)
		{
			return;
		}
		ValuableObject component = grabbedPhysGrabObject.GetComponent<ValuableObject>();
		if ((bool)component)
		{
			WorldSpaceUIValue.instance.Show(grabbedPhysGrabObject, (int)component.dollarValueCurrent, _cost: false, Vector3.zero);
		}
		else if (SemiFunc.RunIsShop())
		{
			ItemAttributes component2 = grabbedPhysGrabObject.GetComponent<ItemAttributes>();
			if ((bool)component2)
			{
				WorldSpaceUIValue.instance.Show(grabbedPhysGrabObject, component2.value, _cost: true, component2.costOffset);
			}
		}
	}

	private void PhysGrabStartEffects()
	{
		startSound.Play(loopSound.Source.transform.position);
		if (!GameManager.Multiplayer() || photonView.IsMine)
		{
			GameDirector.instance.CameraImpact.Shake(0.5f, 0.1f);
		}
	}

	private void PhysGrabEndEffects()
	{
		stopSound.Play(loopSound.Source.transform.position);
		if (!GameManager.Multiplayer() || photonView.IsMine)
		{
			GameDirector.instance.CameraImpact.Shake(0.5f, 0.1f);
		}
	}

	[PunRPC]
	private void PhysGrabBeamActivateRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.OwnerOnlyRPC(_info, photonView))
		{
			PhysGrabStartEffects();
			initialPressTimer = 0.1f;
			physGrabForcesDisabledTimer = 0f;
			if (!isLocal || !DebugCommandHandler.instance.hideGrabber)
			{
				physGrabBeamScript.lineRenderer.enabled = true;
			}
			physGrabBeamComponent.physGrabPointPullerSmoothPosition = physGrabPoint.position;
			physGrabBeamActive = true;
			physGrabPointVisualRotate.GetComponent<PhysGrabPointRotate>().animationEval = 0f;
			PhysGrabPointActivate();
		}
	}

	private void PhysGrabPointDeactivate()
	{
		physGrabPointVisualGrid.parent = physGrabPoint;
		physGrabPointVisualRotate.localScale = Vector3.zero;
		physGrabPointVisualRotate.GetComponent<PhysGrabPointRotate>().animationEval = 0f;
		GridObjectsRemove();
		physGrabPoint.gameObject.SetActive(value: false);
	}

	private void PhysGrabPointActivate()
	{
		physGrabPointVisualRotate.localScale = Vector3.zero;
		PhysGrabPointRotate component = physGrabPointVisualRotate.GetComponent<PhysGrabPointRotate>();
		if ((bool)component)
		{
			component.animationEval = 0f;
			component.rotationActiveTimer = 0f;
		}
		physGrabPointVisualGrid.localPosition = Vector3.zero;
		physGrabPointVisualGrid.parent = base.transform.parent;
		physGrabPointVisualGrid.localScale = Vector3.one;
		if ((bool)grabbedObjectTransform)
		{
			grabbedPhysGrabObject = grabbedObjectTransform.GetComponent<PhysGrabObject>();
			if ((bool)grabbedPhysGrabObject && (bool)grabbedPhysGrabObject.rb)
			{
				physGrabPointVisualGrid.localRotation = grabbedPhysGrabObject.rb.rotation;
				GridObjectsInstantiate();
			}
		}
		if (grabState == GrabState.Climb)
		{
			physGrabPoint.localScale = Vector3.one * 2f;
		}
		else
		{
			physGrabPoint.localScale = Vector3.one;
		}
		physGrabPointVisualGrid.gameObject.SetActive(value: false);
		physGrabPoint.gameObject.SetActive(value: true);
		physGrabPointVisual1.SetActive(!isLocal || !DebugCommandHandler.instance.hideGrabber);
	}

	public void OverridePhysGrabForcesDisable(float _time)
	{
		physGrabForcesDisabledTimer = _time;
	}

	[PunRPC]
	private void PhysGrabBeamDeactivateRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterAndOwnerOnlyRPC(_info, photonView))
		{
			physGrabForcesDisabledTimer = 0f;
			ResetBeam();
			physGrabBeamScript.lineRenderer.enabled = false;
			PhysGrabPointDeactivate();
			physGrabBeamActive = false;
			PhysGrabEndEffects();
			GamepadMeleeRotationReset();
			physRotation = Quaternion.identity;
		}
	}

	private void PhysGrabBeamDeactivate()
	{
		if (!SemiFunc.IsMultiplayer())
		{
			PhysGrabBeamDeactivateRPC();
		}
		else
		{
			photonView.RPC("PhysGrabBeamDeactivateRPC", RpcTarget.All);
		}
	}

	public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
	{
		if (!SemiFunc.MasterAndOwnerOnlyRPC(info, info.photonView))
		{
			return;
		}
		if (stream.IsWriting)
		{
			ushort num = (ushort)((colorState & 3) | (physGrabBeamOverCharge << 5));
			if (isRotating)
			{
				num |= 4;
			}
			if (isPushing)
			{
				num |= 8;
			}
			if (isPulling)
			{
				num |= 0x10;
			}
			byte b2 = (byte)Mathf.RoundToInt(Mathf.Clamp(gamepadMeleePitch, -60f, 60f) * 2f + 120f);
			bool flag = b2 != 120;
			if (flag)
			{
				num |= 0x2000;
			}
			byte b3 = (byte)Mathf.RoundToInt(Mathf.Clamp(gamepadMeleeYaw, -60f, 60f) * 2f + 120f);
			bool num2 = b3 != 120;
			if (num2)
			{
				num |= 0x4000;
			}
			stream.SendNext(physGrabPointPullerPosition);
			stream.SendNext(physGrabPointPlane.position);
			stream.SendNext(mouseTurningVelocity.Equals(Vector3.zero) ? null : ((object)mouseTurningVelocity));
			stream.SendNext((short)num);
			if (flag)
			{
				stream.SendNext(b2);
			}
			if (num2)
			{
				stream.SendNext(b3);
			}
		}
		else
		{
			grabInputTimestamp = info.SentServerTimestamp;
			physGrabPointPullerPosition = (Vector3)stream.ReceiveNext();
			physGrabPointPuller.position = physGrabPointPullerPosition;
			physGrabPointPlane.position = (Vector3)stream.ReceiveNext();
			object obj = stream.ReceiveNext();
			mouseTurningVelocity = ((obj == null) ? Vector3.zero : ((Vector3)obj));
			remoteRotationSampleTimer = 0.1f;
			ushort num3 = (ushort)(short)stream.ReceiveNext();
			colorState = num3 & 3;
			isRotating = (num3 & 4) != 0;
			isPushing = (num3 & 8) != 0;
			isPulling = (num3 & 0x10) != 0;
			physGrabBeamOverCharge = (byte)((num3 >> 5) & 0xFF);
			float value = ((float)(((num3 & 0x2000) != 0) ? ((byte)stream.ReceiveNext()) : 120) - 120f) * 0.5f;
			gamepadMeleePitchTarget = Mathf.Clamp(value, -60f, 60f);
			float value2 = ((float)(((num3 & 0x4000) != 0) ? ((byte)stream.ReceiveNext()) : 120) - 120f) * 0.5f;
			gamepadMeleeYawTarget = Mathf.Clamp(value2, -60f, 60f);
		}
	}

	private void PhysGrabStarted()
	{
		if ((bool)grabbedPhysGrabObject)
		{
			grabbedPhysGrabObject.GrabStarted(this);
		}
		else if ((bool)grabbedStaticGrabObject)
		{
			grabbedStaticGrabObject.GrabStarted(this);
		}
		else if (grabState != GrabState.Climb)
		{
			ReleaseObject(-1);
		}
	}

	private void PhysGrabEnded()
	{
		if ((bool)grabbedPhysGrabObject)
		{
			grabbedPhysGrabObject.GrabEnded(this);
		}
		else if ((bool)grabbedStaticGrabObject)
		{
			grabbedStaticGrabObject.GrabEnded(this);
		}
		else if (grabState == GrabState.Climb && SemiFunc.IsMultiplayer())
		{
			photonView.RPC("GrabClimbEndedRPC", RpcTarget.MasterClient);
		}
	}

	private void StartGrabbingPhysObject(RaycastHit hit, PhysGrabObject _physGrabObject)
	{
		gamepadGrabCursor.Reset();
		GamepadMeleeRotationReset();
		grabbedPhysGrabObject = _physGrabObject;
		if ((bool)grabbedPhysGrabObject && grabbedPhysGrabObject.rb.IsSleeping())
		{
			grabbedPhysGrabObject.OverrideIndestructible(0.5f);
			grabbedPhysGrabObject.OverrideBreakEffects(0.5f);
		}
		grabbedObjectTransform = hit.transform;
		if ((bool)grabbedPhysGrabObject)
		{
			PhysGrabObjectCollider component = hit.collider.GetComponent<PhysGrabObjectCollider>();
			grabbedPhysGrabObjectCollider = hit.collider;
			grabbedPhysGrabObjectColliderID = component.colliderID;
			if ((bool)grabbedStaticGrabObject)
			{
				grabbedStaticGrabObject.GrabEnded(this);
				grabbedStaticGrabObject = null;
			}
		}
		else
		{
			grabbedPhysGrabObject = null;
			grabbedPhysGrabObjectCollider = null;
			grabbedPhysGrabObjectColliderID = 0;
			grabbedStaticGrabObject = grabbedObjectTransform.GetComponent<StaticGrabObject>();
			if (!grabbedStaticGrabObject)
			{
				StaticGrabObject[] componentsInParent = grabbedObjectTransform.GetComponentsInParent<StaticGrabObject>();
				foreach (StaticGrabObject staticGrabObject in componentsInParent)
				{
					if (staticGrabObject.colliderTransform == hit.collider.transform)
					{
						grabbedStaticGrabObject = staticGrabObject;
					}
				}
			}
			if (!grabbedStaticGrabObject || !grabbedStaticGrabObject.enabled)
			{
				return;
			}
		}
		GrabRevisionNext();
		PhysGrabPointActivate();
		physGrabPointPuller.gameObject.SetActive(value: true);
		grabbedObject = hit.rigidbody;
		Vector3 vector = hit.point;
		if ((bool)grabbedPhysGrabObject && (bool)grabbedPhysGrabObject.roomVolumeCheck && !grabbedPhysGrabObject.ignoreGrabPointCentering && grabbedPhysGrabObject.roomVolumeCheck.currentSize.magnitude < 0.5f)
		{
			vector = hit.collider.bounds.center;
		}
		Transform overrideTransform = playerAvatar.localCamera.GetOverrideTransform();
		float num = (pullerDistance = Vector3.Distance(overrideTransform.position, vector));
		Vector3 position = overrideTransform.position + overrideTransform.forward * num;
		physGrabPointPlane.position = position;
		physGrabPointPuller.position = position;
		if (physRotatingTimer <= 0f)
		{
			cameraRelativeGrabbedForward = overrideTransform.InverseTransformDirection(grabbedObjectTransform.forward);
			cameraRelativeGrabbedUp = overrideTransform.InverseTransformDirection(grabbedObjectTransform.up);
			cameraRelativeGrabbedRight = overrideTransform.InverseTransformDirection(grabbedObjectTransform.right);
		}
		if (GameManager.instance.gameMode == 0)
		{
			physGrabPoint.position = vector;
			if (!grabbedPhysGrabObject || !grabbedPhysGrabObject.forceGrabPoint || !grabbedPhysGrabObject.forceGrabPoint.gameObject.activeSelf)
			{
				localGrabPosition = grabbedObjectTransform.InverseTransformPoint(vector);
			}
			else
			{
				vector = grabbedPhysGrabObject.forceGrabPoint.position;
				num = (pullerDistance = 1f);
				position = overrideTransform.position + overrideTransform.forward * num - overrideTransform.up * 0.3f;
				physGrabPoint.position = vector;
				physGrabPointPlane.position = position;
				physGrabPointPuller.position = position;
				localGrabPosition = grabbedObjectTransform.InverseTransformPoint(vector);
			}
		}
		else if ((bool)grabbedPhysGrabObject)
		{
			if ((bool)grabbedPhysGrabObject.forceGrabPoint && grabbedPhysGrabObject.forceGrabPoint.gameObject.activeSelf)
			{
				vector = grabbedPhysGrabObject.forceGrabPoint.position;
				Quaternion quaternion = Quaternion.Euler(45f, 0f, 0f);
				cameraRelativeGrabbedForward = quaternion * Vector3.forward;
				cameraRelativeGrabbedUp = quaternion * Vector3.up;
				cameraRelativeGrabbedRight = quaternion * Vector3.right;
				num = (pullerDistance = 1f);
				position = overrideTransform.position + overrideTransform.forward * num - overrideTransform.up * 0.3f;
				if (!overrideGrabPointTransform)
				{
					physGrabPoint.position = vector;
				}
				else
				{
					physGrabPoint.position = overrideGrabPointTransform.position;
				}
				physGrabPointPlane.position = position;
				physGrabPointPuller.position = position;
			}
			if (isLocal)
			{
				grabbedPhysGrabObject.GrabLink(photonView.ViewID, grabbedPhysGrabObjectColliderID, vector, cameraRelativeGrabbedForward, cameraRelativeGrabbedUp, grabRevision);
			}
		}
		else if ((bool)grabbedStaticGrabObject && isLocal)
		{
			grabbedStaticGrabObject.GrabLink(photonView.ViewID, vector, grabRevision);
		}
		if (isLocal)
		{
			PlayerController.instance.physGrabObject = grabbedObjectTransform.gameObject;
			PlayerController.instance.physGrabActive = true;
		}
		initialPressTimer = 0.1f;
		prevGrabbed = grabbed;
		grabbed = true;
		if ((bool)playerAvatar.tumble)
		{
			playerAvatar.tumble.OverrideLookAtCamera(0.5f);
		}
	}

	public void RayCheck(bool _grab)
	{
		if ((playerAvatar.isDisabled || playerAvatar.deadSet) && (!playerAvatar.playerDeathHead || !playerAvatar.playerDeathHead.spectated))
		{
			return;
		}
		float maxDistance = 10f;
		if (_grab)
		{
			grabDisableTimer = 0.1f;
		}
		Transform overrideTransform = playerAvatar.localCamera.GetOverrideTransform();
		Vector3 forward = overrideTransform.forward;
		bool isTumbling = playerAvatar.isTumbling;
		PhysGrabObject physGrabObject = null;
		if (isTumbling)
		{
			physGrabObject = playerAvatar.tumble.physGrabObject;
		}
		if (!_grab)
		{
			RaycastHit[] array = Physics.SphereCastAll(playerAvatar.localCamera.transform.position, 1f, playerAvatar.localCamera.transform.forward, maxDistance, mask, QueryTriggerInteraction.Collide);
			for (int i = 0; i < array.Length; i++)
			{
				RaycastHit sphereHit = array[i];
				ValuableObject component = sphereHit.transform.GetComponent<ValuableObject>();
				if ((bool)component && (!component.discovered || component.discoveredReminder))
				{
					DiscoverLogic(sphereHit, component, null);
					continue;
				}
				PhysGrabObject component2 = sphereHit.transform.GetComponent<PhysGrabObject>();
				if ((bool)component2 && component2.hasValuableDiscoverCustom)
				{
					DiscoverLogic(sphereHit, null, component2.valuableDiscoverCustom);
				}
			}
		}
		if (grabState != GrabState.Climb && Physics.Raycast(overrideTransform.position, forward, out var hitInfo, maxDistance, mask, QueryTriggerInteraction.Ignore) && hitInfo.collider.CompareTag("Phys Grab Object"))
		{
			PhysGrabObject physGrabObject2 = hitInfo.transform.GetComponent<PhysGrabObject>();
			if ((isTumbling && physGrabObject2 == physGrabObject) || hitInfo.transform == playerAvatar.healthGrab.transform || hitInfo.distance > grabRange)
			{
				return;
			}
			if (_grab)
			{
				if ((bool)physGrabObject2 && physGrabObject2.grabDisableTimer > 0f)
				{
					return;
				}
				if (overrideGrabTimer <= 0f || !overrideGrabTarget || overrideGrabTarget == physGrabObject2)
				{
					StartGrabbingPhysObject(hitInfo, physGrabObject2);
					if (grabbed && overrideGrabTimer > 0f)
					{
						toggleGrab = true;
					}
				}
			}
			if (!grabbed)
			{
				bool flag = false;
				if (!physGrabObject2)
				{
					physGrabObject2 = hitInfo.transform.GetComponentInParent<PhysGrabObject>();
				}
				if ((bool)physGrabObject2 && physGrabObject2.grabDisableTimer <= 0f)
				{
					currentlyLookingAtPhysGrabObject = physGrabObject2;
					flag = true;
				}
				StaticGrabObject staticGrabObject = hitInfo.transform.GetComponent<StaticGrabObject>();
				if (!staticGrabObject)
				{
					staticGrabObject = hitInfo.transform.GetComponentInParent<StaticGrabObject>();
				}
				if ((bool)staticGrabObject && staticGrabObject.enabled)
				{
					currentlyLookingAtStaticGrabObject = staticGrabObject;
					staticGrabObject.ShowHoverText();
					flag = true;
				}
				ItemAttributes component3 = hitInfo.transform.GetComponent<ItemAttributes>();
				if ((bool)component3)
				{
					currentlyLookingAtItemAttributes = component3;
					component3.ShowInfo();
				}
				if (flag)
				{
					Aim.instance.SetState(Aim.State.Grabbable);
				}
			}
		}
		if (!(PlayerController.instance.playerAvatarScript.upgradeTumbleClimb > 0f) || !(PlayerController.instance.EnergyCurrent > 0f) || grabbed)
		{
			return;
		}
		float maxDistance2 = 3f + grabRange;
		if (grabState == GrabState.Climb || !Physics.Raycast(overrideTransform.position, forward, out var hitInfo2, maxDistance2, mask, QueryTriggerInteraction.Ignore) || !isTumbling || grabState == GrabState.Climb || hitInfo2.collider.gameObject.layer != LayerMask.NameToLayer("Default"))
		{
			return;
		}
		if (overrideDisableSpecialGrabPowers)
		{
			Aim.instance.SetState(Aim.State.Disabled);
			if (_grab && overrideDisableSpecialGrabPowersZapCooldown <= 0f)
			{
				GrabDisableZapTrigger(hitInfo2.point);
				overrideDisableSpecialGrabPowersZapCooldown = 0.2f;
			}
			return;
		}
		Aim.instance.SetState(Aim.State.Climbable);
		if (_grab)
		{
			grabClimbCollider = hitInfo2.collider;
			grabClimbColliderPosition = hitInfo2.collider.transform.position;
			grabClimbPos = hitInfo2.point;
			physGrabPoint.position = hitInfo2.point;
			physGrabPointPlane.position = hitInfo2.point;
			physGrabPointPuller.position = hitInfo2.point;
			physGrabPointPullerPosition = hitInfo2.point;
			physGrabPointPosition = hitInfo2.point;
			localGrabPosition = hitInfo2.point;
			initialPressTimer = 0.1f;
			prevGrabbed = grabbed;
			grabbed = true;
			physGrabPointPuller.gameObject.SetActive(value: true);
			GrabLinkClimb(hitInfo2.point);
			ClimbSwingStart(overrideTransform);
			GrabStateSet(GrabState.Climb);
			PhysGrabPointActivate();
		}
	}

	private void DiscoverLogic(RaycastHit _sphereHit, ValuableObject _valuableObject, ValuableDiscoverCustom _valuableDiscoverCustom)
	{
		Vector3 vector = _sphereHit.point;
		Collider[] array = Physics.OverlapSphere(vector, 0.01f, mask);
		bool flag = false;
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if ((bool)_valuableObject)
			{
				if (collider.transform.GetComponentInParent<ValuableObject>() != _valuableObject)
				{
					flag = true;
					break;
				}
			}
			else if (collider.transform.GetComponentInParent<PhysGrabObject>() != _valuableDiscoverCustom.physGrabObject)
			{
				flag = true;
				break;
			}
		}
		if (flag)
		{
			if ((bool)_valuableObject)
			{
				if ((bool)_valuableObject.physGrabObject)
				{
					vector = Vector3.MoveTowards(_sphereHit.point, _valuableObject.physGrabObject.centerPoint, 0.1f);
				}
			}
			else
			{
				vector = Vector3.MoveTowards(_sphereHit.point, _valuableDiscoverCustom.physGrabObject.centerPoint, 0.1f);
			}
		}
		if (((bool)_valuableObject && !_valuableObject.discovered) || ((bool)_valuableDiscoverCustom && !_valuableDiscoverCustom.discovered))
		{
			Vector3 direction = playerAvatar.localCamera.transform.position - vector;
			RaycastHit[] array3 = Physics.SphereCastAll(vector, 0.01f, direction, direction.magnitude, mask, QueryTriggerInteraction.Collide);
			bool flag2 = true;
			RaycastHit[] array4 = array3;
			for (int i = 0; i < array4.Length; i++)
			{
				RaycastHit raycastHit = array4[i];
				if ((bool)raycastHit.transform.GetComponent<PlayerTumble>())
				{
					continue;
				}
				bool flag3 = false;
				if (discoverSkipList.Count > 0)
				{
					PhysGrabObject componentInParent = raycastHit.transform.GetComponentInParent<PhysGrabObject>();
					if ((bool)componentInParent)
					{
						foreach (DiscoverSkip discoverSkip in discoverSkipList)
						{
							if (componentInParent.transform == discoverSkip.transform)
							{
								flag3 = true;
								break;
							}
						}
					}
				}
				if (!flag3 && !raycastHit.transform.CompareTag("Player") && raycastHit.transform != _sphereHit.transform && !raycastHit.transform.GetComponent<PlayerDeathHead>())
				{
					flag2 = false;
					break;
				}
			}
			if (!flag2)
			{
				return;
			}
			if ((bool)_valuableObject)
			{
				if (!_valuableObject.Discover(ValuableDiscoverGraphic.State.Discover) || !isLocal || !TruckSafetySpawnPoint.instance)
				{
					return;
				}
				float num = Vector3.Distance(playerAvatar.transform.position, TruckSafetySpawnPoint.instance.transform.position) / 20f;
				if (SemiFunc.IsMultiplayer())
				{
					List<PlayerAvatar> list = SemiFunc.PlayerGetAll();
					float num2 = 0f;
					foreach (PlayerAvatar item in list)
					{
						if (item != playerAvatar)
						{
							num2 += Vector3.Distance(item.transform.position, playerAvatar.transform.position);
						}
					}
					float num3 = num2 / (float)(list.Count - 1) / 10f;
					ProgressionManager.instance.roundPointsScouting += _valuableObject.dollarValueCurrent * (num3 + num) / 10f;
				}
				else
				{
					ProgressionManager.instance.roundPointsScouting += _valuableObject.dollarValueCurrent * num / 10f;
				}
			}
			else
			{
				_valuableDiscoverCustom.Discover();
			}
		}
		else
		{
			if (!_valuableObject || !_valuableObject.discoveredReminder)
			{
				return;
			}
			Vector3 direction2 = playerAvatar.localCamera.transform.position - vector;
			RaycastHit[] array5 = Physics.RaycastAll(vector, direction2, direction2.magnitude, mask, QueryTriggerInteraction.Collide);
			bool flag4 = true;
			RaycastHit[] array4 = array5;
			foreach (RaycastHit raycastHit2 in array4)
			{
				if (raycastHit2.collider.transform.CompareTag("Wall"))
				{
					flag4 = false;
					break;
				}
			}
			if (flag4)
			{
				_valuableObject.discoveredReminder = false;
				_valuableObject.Discover(ValuableDiscoverGraphic.State.Reminder);
			}
		}
	}

	private void ForceGrabPhysObject(PhysGrabObject _physObject, bool _toggleGrab = true)
	{
		Transform overrideTransform = playerAvatar.localCamera.GetOverrideTransform();
		Vector3 vector = _physObject.midPoint - overrideTransform.position;
		RaycastHit[] array = Physics.RaycastAll(overrideTransform.position, vector.normalized, vector.magnitude, LayerMask.GetMask("PhysGrabObject"), QueryTriggerInteraction.Ignore);
		for (int i = 0; i < array.Length; i++)
		{
			RaycastHit hit = array[i];
			if ((bool)_physObject && !(hit.collider?.GetComponentInParent<PhysGrabObject>() != _physObject))
			{
				if (grabbed)
				{
					ReleaseObject(-1);
				}
				StartGrabbingPhysObject(hit, _physObject);
				if (grabbed & _toggleGrab)
				{
					toggleGrab = true;
				}
				break;
			}
		}
	}

	private void GrabRevisionNext()
	{
		if (isLocal)
		{
			grabRevision = ((grabRevision == int.MaxValue) ? 1 : (grabRevision + 1));
		}
	}

	private void GrabLinkClimb(Vector3 point)
	{
		GrabRevisionNext();
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("GrabLinkClimbRPC", RpcTarget.All, point, grabRevision);
		}
		else
		{
			GrabLinkClimbRPC(point, grabRevision);
		}
	}

	[PunRPC]
	private void GrabLinkClimbRPC(Vector3 point, int _grabRevision, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.OwnerOnlyRPC(_info, photonView) && _grabRevision > 0)
		{
			climbGrabTimestamp = _info.SentServerTimestamp;
			grabRevision = _grabRevision;
			physGrabPoint.position = point;
			physGrabPointPosition = point;
			physGrabPointPlane.position = point;
			physGrabPointPuller.position = point;
			physGrabPointPullerPosition = point;
			grabClimbPos = point;
			localGrabPosition = point;
			grabbedObjectTransform = null;
			grabbedPhysGrabObjectColliderID = -1;
			grabbedPhysGrabObjectCollider = null;
			prevGrabbed = grabbed;
			grabbed = true;
		}
	}

	[PunRPC]
	private void GrabClimbEndedRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.OwnerOnlyRPC(_info, photonView))
		{
			prevGrabbed = grabbed;
			grabbed = false;
		}
	}

	public void ReleaseObject(int _releaseObjectViewID, float _disableTimer = 0.1f)
	{
		OverrideMinimumGrabTimeRelease(_releaseObjectViewID);
		if (!grabbed)
		{
			if (_releaseObjectViewID == -1)
			{
				return;
			}
			PhotonView photonView = PhotonView.Find(_releaseObjectViewID);
			if (!photonView)
			{
				return;
			}
			PhysGrabObject component = photonView.GetComponent<PhysGrabObject>();
			if ((bool)component)
			{
				component.photonView.RPC("GrabEndedRPC", RpcTarget.MasterClient, this.photonView.ViewID);
				return;
			}
			StaticGrabObject component2 = photonView.GetComponent<StaticGrabObject>();
			if ((bool)component2)
			{
				component2.photonView.RPC("GrabEndedRPC", RpcTarget.MasterClient, this.photonView.ViewID);
			}
			return;
		}
		if (_releaseObjectViewID != -1)
		{
			int num = -1;
			if ((bool)grabbedPhysGrabObject && (bool)grabbedPhysGrabObject.photonView)
			{
				num = grabbedPhysGrabObject.photonView.ViewID;
			}
			else if ((bool)grabbedStaticGrabObject && (bool)grabbedStaticGrabObject.photonView)
			{
				num = grabbedStaticGrabObject.photonView.ViewID;
			}
			if (num != _releaseObjectViewID)
			{
				return;
			}
		}
		overrideGrabTarget = null;
		if ((bool)physGrabPoint)
		{
			PhysGrabEnded();
			ClimbSwingReset();
			gamepadGrabCursor.Reset();
			GamepadMeleeRotationReset();
			physGrabPoint.SetParent(base.transform.parent, worldPositionStays: true);
			if (MountedVehicleGrab)
			{
				vehicleGrabReleaseTimer = 0.1f;
				toggleGrab = false;
				toggleGrabTimer = 0f;
				mountedVehicle = null;
				mountedMounting = null;
			}
			grabbedObject = null;
			grabbedObjectTransform = null;
			objectTurningObject = null;
			grabbedPhysGrabObject = null;
			grabbedStaticGrabObject = null;
			prevGrabbed = grabbed;
			grabbed = false;
			GrabStateSet(GrabState.None);
			physGrabBeamScript.lineRenderer.enabled = false;
			if (isLocal)
			{
				PlayerController.instance.physGrabObject = null;
				PlayerController.instance.physGrabActive = false;
			}
			if ((bool)physGrabPoint)
			{
				PhysGrabPointDeactivate();
			}
			if ((bool)physGrabPointPuller)
			{
				physGrabPointPuller.gameObject.SetActive(value: false);
			}
			PhysGrabBeamDeactivate();
			grabDisableTimer = _disableTimer;
		}
	}

	[PunRPC]
	public void ReleaseObjectRPC(bool _physGrabEnded, float _disableTimer, int _releaseObjectViewID, int _grabRevision = -1, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterAndOwnerOnlyRPC(_info, photonView) && (_grabRevision == -1 || _grabRevision == grabRevision) && isLocal)
		{
			bool num = grabbed;
			ReleaseObject(_releaseObjectViewID, _disableTimer);
			if (!num)
			{
				grabDisableTimer = _disableTimer;
			}
		}
	}

	private void GridObjectsInstantiate()
	{
		PhysGrabObject physGrabObject = grabbedPhysGrabObject;
		if (physGrabObject.GetComponent<PhysGrabObjectImpactDetector>().isCart)
		{
			return;
		}
		Quaternion rotation = grabbedPhysGrabObject.rb.rotation;
		grabbedPhysGrabObject.rb.rotation = Quaternion.identity;
		Collider[] componentsInChildren = physGrabObject.GetComponentsInChildren<Collider>();
		foreach (Collider collider in componentsInChildren)
		{
			if (!collider.isTrigger && collider.gameObject.activeSelf && !(collider is MeshCollider))
			{
				GameObject gameObject = UnityEngine.Object.Instantiate(physGrabPointVisualGridObject);
				gameObject.SetActive(value: true);
				SetGridObjectScale(gameObject.transform, collider);
				Quaternion rotation2 = grabbedObjectTransform.rotation;
				physGrabPointVisualGrid.rotation = Quaternion.identity;
				grabbedObjectTransform.rotation = Quaternion.identity;
				physGrabPointVisualGrid.localRotation = Quaternion.identity;
				Vector3 position = grabbedPhysGrabObject.transform.position;
				physGrabPointVisualGrid.position = grabbedPhysGrabObject.transform.TransformPoint(grabbedPhysGrabObject.midPointOffset);
				grabbedPhysGrabObject.transform.position = Vector3.zero;
				gameObject.transform.position = collider.bounds.center;
				gameObject.transform.rotation = collider.transform.rotation;
				gameObject.transform.SetParent(physGrabPointVisualGrid);
				physGrabPointVisualGridObjects.Add(gameObject);
				grabbedObjectTransform.rotation = rotation2;
				grabbedPhysGrabObject.transform.position = position;
			}
		}
		grabbedPhysGrabObject.rb.rotation = rotation.normalized;
	}

	private void SetGridObjectScale(Transform _itemEquipCubeTransform, Collider _collider)
	{
		Quaternion rotation = _collider.transform.rotation;
		_collider.transform.rotation = Quaternion.identity;
		if (_collider is BoxCollider boxCollider)
		{
			_itemEquipCubeTransform.localScale = Vector3.Scale(boxCollider.size, _collider.transform.lossyScale);
		}
		else if (_collider is SphereCollider { radius: var radius })
		{
			float num = radius * Mathf.Max(_collider.transform.lossyScale.x, _collider.transform.lossyScale.y, _collider.transform.lossyScale.z) * 2f;
			_itemEquipCubeTransform.localScale = new Vector3(num, num, num);
		}
		else if (_collider is CapsuleCollider capsuleCollider)
		{
			float num2 = capsuleCollider.radius * Mathf.Max(_collider.transform.lossyScale.x, _collider.transform.lossyScale.z) * 2f;
			float y = capsuleCollider.height * _collider.transform.lossyScale.y;
			_itemEquipCubeTransform.localScale = new Vector3(num2, y, num2);
		}
		else
		{
			_itemEquipCubeTransform.localScale = _collider.bounds.size;
		}
		_collider.transform.rotation = rotation;
	}

	public void GrabStateSet(GrabState _state)
	{
		if (isLocal && _state != grabState)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("GrabStateSetRPC", RpcTarget.All, (int)_state);
			}
			else
			{
				GrabStateSetRPC((int)_state);
			}
		}
	}

	[PunRPC]
	private void GrabStateSetRPC(int _state, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.OwnerOnlyRPC(_info, photonView))
		{
			grabState = (GrabState)_state;
			grabStateStart = true;
		}
	}

	private void GridObjectsRemove()
	{
		foreach (GameObject physGrabPointVisualGridObject in physGrabPointVisualGridObjects)
		{
			UnityEngine.Object.Destroy(physGrabPointVisualGridObject);
		}
		physGrabPointVisualGridObjects.Clear();
	}

	private void PhysGrabInTumbleStateLookAtCameraDirection()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && grabbed && grabState != GrabState.Climb && playerAvatar.isTumbling)
		{
			playerAvatar.tumble.OverrideLookAtCamera(0.5f);
		}
	}

	public void OverrideDisableGrabLookAt(float _time = 0.1f)
	{
		playerAvatar.playerAvatarVisuals.playerEyes.OverrideDisableGrabLookAt(_time);
		if ((bool)playerAvatar.tumble)
		{
			playerAvatar.tumble.OverrideDisableLookAtCamera(_time);
		}
	}

	private void LateUpdate()
	{
		if (overrideGrabberVisualPositionTimer > 0f)
		{
			ApplyGrabberVisualOverride();
			overrideGrabberVisualPositionTimer -= Time.deltaTime;
			if (overrideGrabberVisualPositionTimer <= 0f)
			{
				overrideGrabberVisualTransform = null;
			}
		}
	}

	public void SetThirdPerson(bool _state)
	{
		if (_state)
		{
			physGrabPointPlane.SetParent(playerAvatar.playerAvatarVisuals.playerAvatarRightArm.grabberTransformTarget, worldPositionStays: true);
			physGrabPointPlane.localPosition = new Vector3(0f, 0f, physGrabPointPlane.localPosition.z);
			physGrabPointPlane.localRotation = Quaternion.identity;
			if ((bool)physGrabBeamComponent)
			{
				physGrabBeamComponent.PhysGrabPointOrigin = physGrabBeamComponent.PhysGrabPointOriginClient;
			}
		}
		else
		{
			if ((bool)physGrabBeamComponent)
			{
				physGrabBeamComponent.PhysGrabPointOrigin = physGrabBeamComponent.PhysGrabPointOriginLocal;
			}
			physGrabPointPlane.SetParent(CameraAim.Instance.transform, worldPositionStays: true);
			physGrabPointPlane.localPosition = new Vector3(0f, 0f, physGrabPointPlane.localPosition.z);
			physGrabPointPlane.localRotation = Quaternion.identity;
		}
	}

	public void OverrideDiscoverSkipListSet(Transform _transform)
	{
		foreach (DiscoverSkip discoverSkip2 in discoverSkipList)
		{
			if (_transform == discoverSkip2.transform)
			{
				discoverSkip2.timer = 0.25f;
				return;
			}
		}
		DiscoverSkip discoverSkip = new DiscoverSkip();
		discoverSkip.transform = _transform;
		discoverSkip.timer = 0.25f;
		discoverSkipList.Add(discoverSkip);
	}

	private void OverrideDiscoverSkipListLogic()
	{
		for (int i = 0; i < discoverSkipList.Count; i++)
		{
			DiscoverSkip discoverSkip = discoverSkipList[i];
			if (discoverSkip.timer <= 0f)
			{
				discoverSkipList.RemoveAt(i);
				i--;
			}
			else
			{
				discoverSkip.timer -= Time.deltaTime;
			}
		}
	}
}
