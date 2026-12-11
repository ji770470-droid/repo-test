using System;
using Photon.Pun;
using UnityEngine;

public class ValuableDesertGolfcart : MonoBehaviour
{
	public enum State
	{
		Idle = 0,
		Active = 1
	}

	[HideInInspector]
	public State currentState;

	[HideInInspector]
	public float stateTimer;

	[HideInInspector]
	public float stateTimerMax;

	private bool stateStart;

	internal PhotonView photonView;

	internal PhysGrabObject physGrabObject;

	public Rigidbody rb;

	public SemiMounting mounting;

	public PhysGrabObjectImpactDetector impactDetector;

	public HurtCollider hurtCollider;

	public Transform seatTransform;

	public Transform steeringTransform;

	public Transform steeringWheelTransform;

	public float steeringWheelRotationMultiplier = 30f;

	public float steeringWheelAngleMax = 120f;

	public float steeringWheelSmoothSpeed = 5f;

	public Transform[] wheels;

	public Vector3 wheelSpinAxis = Vector3.right;

	public float wheelRadius = 0.3f;

	public float wheelRotationMultiplier = 1f;

	public float wheelSpeedSmoothSpeed = 8f;

	public float sidewaysGrip = 60f;

	public MineCartGrounded groundedTrigger;

	public float wheelGroundCheckDistance = 0.6f;

	public Sound audioEngineLoop;

	public Sound audioGallopLoop;

	public Sound audioNeigh;

	public float gallopSpeedMax = 15f;

	private float cartForwardSpeed = 10f;

	private float cartReverseSpeed = 6f;

	private float speedOverTime;

	private int throttleInput;

	private float currentSteeringAngle;

	private float targetSteeringAngle;

	private Quaternion steeringOriginalRotation;

	private SpringQuaternion steeringSpring;

	private Quaternion steeringWheelOriginalRotation;

	private float wheelForwardSpeedSmoothed;

	private Vector3 previousForward;

	private float fakeAngularVelocity;

	private float fakeAngularVelocitySmoothed;

	private float steeringWheelAngle;

	private void Awake()
	{
		photonView = GetComponent<PhotonView>();
		physGrabObject = GetComponent<PhysGrabObject>();
		if (!rb)
		{
			rb = GetComponent<Rigidbody>();
		}
		rb.maxLinearVelocity = 13.333333f;
		if (!mounting)
		{
			mounting = GetComponent<SemiMounting>();
		}
		mounting.allowInputWhileMounting = true;
		if (!impactDetector)
		{
			impactDetector = GetComponent<PhysGrabObjectImpactDetector>();
		}
	}

	private void Start()
	{
		SetState(State.Idle);
		impactDetector.onAllBreaks.AddListener(NeighOnBreak);
		if ((bool)steeringTransform)
		{
			steeringOriginalRotation = steeringTransform.localRotation;
			steeringSpring = new SpringQuaternion();
			steeringSpring.speed = 10f;
			steeringSpring.damping = 0.6f;
			steeringSpring.maxAngle = 80f;
			steeringSpring.clamp = true;
		}
		if ((bool)steeringWheelTransform)
		{
			steeringWheelOriginalRotation = steeringWheelTransform.localRotation;
		}
		previousForward = seatTransform.forward;
		previousForward.y = 0f;
	}

	private void Update()
	{
		StateMachine();
		ThrottleInputLogic();
		HurtColliderLogic();
		EngineAudioLogic();
		UpdateFakeAngularVelocity();
		UpdateSteering();
		WheelRotationLogic();
		GallopAudioLogic();
	}

	private void FixedUpdate()
	{
		WheelGripLogic();
		if (currentState == State.Active)
		{
			FixedUpdateActive();
		}
	}

	private void StateMachine()
	{
		if ((bool)Driver())
		{
			SetState(State.Active);
		}
		else
		{
			SetState(State.Idle);
		}
		switch (currentState)
		{
		case State.Idle:
			StateIdle();
			break;
		case State.Active:
			StateActive();
			break;
		}
	}

	private void StateIdle()
	{
		if (stateStart)
		{
			stateTimerMax = 999f;
			stateTimer = 0f;
			throttleInput = 0;
			speedOverTime = 0f;
			stateStart = false;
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
		if (stateTimer <= stateTimerMax)
		{
			stateTimer += Time.deltaTime;
		}
		if (throttleInput > 0)
		{
			speedOverTime += Time.deltaTime * 0.5f;
			speedOverTime = Mathf.Clamp(speedOverTime, 0f, 10f);
		}
		else
		{
			speedOverTime = 0f;
		}
		if (rb.linearVelocity.magnitude <= 1f)
		{
			speedOverTime = 0f;
		}
	}

	private void FixedUpdateActive()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !rb)
		{
			return;
		}
		PlayerAvatar playerAvatar = Driver();
		if ((bool)playerAvatar)
		{
			Vector3 forward = playerAvatar.localCamera.GetOverrideTransform().forward;
			if (throttleInput > 0)
			{
				Vector3 vector = forward * cartForwardSpeed;
				rb.AddForce(vector * (1f + speedOverTime), ForceMode.Acceleration);
			}
			if (throttleInput < 0)
			{
				Vector3 force = -forward * cartReverseSpeed;
				rb.AddForce(force, ForceMode.Acceleration);
			}
			Quaternion quaternion = Quaternion.Euler(0f, -90f, 0f);
			Quaternion targetRotation = Quaternion.Euler(0f, (playerAvatar.localCamera.GetOverrideTransform().rotation * quaternion).eulerAngles.y, 0f);
			Vector3 vector2 = SemiFunc.PhysFollowRotation(rb.transform, targetRotation, rb, 20f);
			rb.AddTorque(vector2 * 5f, ForceMode.Force);
			Vector3 torque = rb.angularVelocity * -5f;
			rb.AddTorque(torque, ForceMode.Force);
		}
	}

	private void WheelGripLogic()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)rb && !rb.IsSleeping() && WheelsGrounded())
		{
			Vector3 right = seatTransform.right;
			right.y = 0f;
			right = right.normalized;
			float num = Vector3.Dot(rb.linearVelocity, right);
			if (!(Mathf.Abs(num) <= 0.01f))
			{
				float num2 = 1f - Mathf.Exp((0f - sidewaysGrip) * Time.fixedDeltaTime);
				rb.AddForce(right * (0f - num) * num2, ForceMode.VelocityChange);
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

	private PlayerAvatar Driver()
	{
		if (!mounting)
		{
			return null;
		}
		PlayerAvatar playerAvatar = mounting.Driver();
		if (!playerAvatar || !playerAvatar.physGrabber.grabbed || playerAvatar.physGrabber.grabbedPhysGrabObject != physGrabObject)
		{
			return null;
		}
		return playerAvatar;
	}

	private void ThrottleInputLogic()
	{
		if (currentState != State.Active)
		{
			return;
		}
		PlayerAvatar playerAvatar = Driver();
		if ((bool)playerAvatar && playerAvatar.isLocal)
		{
			float num = 0f;
			if (InputManager.instance.VehicleInputAllowed())
			{
				num = SemiFunc.InputMovementY();
			}
			int throttle = 0;
			if (num > 0.1f)
			{
				throttle = 1;
			}
			if (num < -0.1f)
			{
				throttle = -1;
			}
			SetThrottle(throttle);
		}
	}

	private void HurtColliderLogic()
	{
		if (!hurtCollider)
		{
			return;
		}
		if (currentState != State.Active)
		{
			if (hurtCollider.gameObject.activeSelf)
			{
				hurtCollider.gameObject.SetActive(value: false);
			}
			return;
		}
		bool flag = Vector3.Dot(rb.linearVelocity, seatTransform.forward) > 5f;
		if (hurtCollider.gameObject.activeSelf != flag)
		{
			hurtCollider.gameObject.SetActive(flag);
		}
	}

	private void EngineAudioLogic()
	{
		Vector3 vector = mounting.VelocityGet();
		vector.y = 0f;
		float value = vector.magnitude * 0.5f;
		value = Mathf.Clamp(value, 1.5f, 5f);
		audioEngineLoop.PlayLoop(currentState == State.Active && mounting.MotorSoundCanPlay(), 2f, 2f, value);
	}

	private void GallopAudioLogic()
	{
		float num = Mathf.Clamp01(Mathf.Abs(wheelForwardSpeedSmoothed) / gallopSpeedMax);
		float pitchMultiplier = Mathf.Lerp(0.8f, 1.4f, num);
		audioGallopLoop.PlayLoop(currentState == State.Active && mounting.MotorSoundCanPlay(), 2f, 2f, pitchMultiplier, num);
	}

	private void NeighOnBreak()
	{
		audioNeigh.Play(rb.transform);
	}

	private void UpdateSteering()
	{
		PlayerAvatar playerAvatar = Driver();
		if (currentState == State.Active && (bool)playerAvatar)
		{
			Vector3 forward = playerAvatar.localCamera.GetOverrideTransform().forward;
			float value = Vector3.SignedAngle(seatTransform.forward, forward, Vector3.up) * 5f;
			targetSteeringAngle = Mathf.Clamp(value, -65f, 65f);
		}
		else
		{
			targetSteeringAngle = 0f;
		}
		currentSteeringAngle = Mathf.Lerp(currentSteeringAngle, targetSteeringAngle, Time.deltaTime * 8f);
		UpdateSteeringColumn();
		UpdateSteeringWheel();
	}

	private void UpdateSteeringColumn()
	{
		if ((bool)steeringTransform)
		{
			Quaternion targetRotation = Quaternion.Euler(0f, currentSteeringAngle, 0f);
			Quaternion quaternion = SemiFunc.SpringQuaternionGet(steeringSpring, targetRotation);
			steeringTransform.localRotation = steeringOriginalRotation * quaternion;
		}
	}

	private void UpdateFakeAngularVelocity()
	{
		if (SemiFunc.PerSecond(30f, this))
		{
			Vector3 forward = seatTransform.forward;
			forward.y = 0f;
			fakeAngularVelocity = Vector3.SignedAngle(previousForward, forward, Vector3.up);
			previousForward = forward;
		}
	}

	private void UpdateSteeringWheel()
	{
		if ((bool)steeringWheelTransform)
		{
			fakeAngularVelocitySmoothed = Mathf.Lerp(fakeAngularVelocitySmoothed, fakeAngularVelocity, Time.deltaTime * steeringWheelSmoothSpeed);
			steeringWheelAngle = Mathf.Clamp(fakeAngularVelocitySmoothed * steeringWheelRotationMultiplier, 0f - steeringWheelAngleMax, steeringWheelAngleMax);
			Quaternion quaternion = Quaternion.Euler(0f, 0f, steeringWheelAngle);
			steeringWheelTransform.localRotation = steeringWheelOriginalRotation * quaternion;
		}
	}

	private void WheelRotationLogic()
	{
		if (wheels == null || wheels.Length == 0)
		{
			return;
		}
		float num = MathF.PI * 2f * wheelRadius;
		if (!(num <= 0f))
		{
			float num2 = Vector3.Dot(mounting.VelocityGet(), seatTransform.forward);
			float t = 1f - Mathf.Exp((0f - wheelSpeedSmoothSpeed) * Time.deltaTime);
			wheelForwardSpeedSmoothed = Mathf.Lerp(wheelForwardSpeedSmoothed, num2, t);
			float angle = (0f - wheelForwardSpeedSmoothed) / num * 360f * wheelRotationMultiplier * Time.deltaTime;
			Transform[] array = wheels;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].Rotate(wheelSpinAxis, angle, Space.Self);
			}
		}
	}

	private void SetThrottle(int newThrottle)
	{
		if (newThrottle != throttleInput)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SetThrottleRPC", RpcTarget.All, newThrottle);
			}
			else
			{
				SetThrottleRPC(newThrottle);
			}
		}
	}

	[PunRPC]
	private void SetThrottleRPC(int newThrottle, PhotonMessageInfo info = default(PhotonMessageInfo))
	{
		PlayerAvatar playerAvatar = Driver();
		if ((bool)playerAvatar && SemiFunc.OwnerOnlyRPC(info, playerAvatar.photonView) && newThrottle >= -1 && newThrottle <= 1)
		{
			throttleInput = newThrottle;
		}
	}

	private void SetState(State newState)
	{
		if (newState != currentState && SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SetStateRPC", RpcTarget.All, (int)newState);
			}
			else
			{
				SetStateRPC((int)newState);
			}
		}
	}

	[PunRPC]
	private void SetStateRPC(int newStateInt, PhotonMessageInfo info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(info))
		{
			stateStart = true;
			currentState = (State)newStateInt;
		}
	}
}
