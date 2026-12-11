using Photon.Pun;
using UnityEngine;

public class ValuableArcticSnowBike : MonoBehaviour
{
	public enum State
	{
		Idle = 0,
		Active = 1
	}

	public State currentState;

	public float stateTimer;

	public float stateTimerMax;

	private bool stateStart;

	private PhysGrabObject physGrabObject;

	internal PhotonView photonView;

	public Rigidbody rb;

	public SemiMounting mounting;

	public Transform seatTransform;

	public Transform steeringTransform;

	public Sound audioEngineLoop;

	[Space]
	public float bikeForwardSpeed = 6f;

	public float bikeReverseSpeed = 4f;

	public float bikeSpeedMax = 8f;

	public float bikeReverseSpeedMax = 3f;

	public float bikeDeceleration = 3f;

	public float bikeBrakeStrength = 12f;

	public float bikeGripStrength = 8f;

	public ItemVehicle.VehicleGamepad gamepad = new ItemVehicle.VehicleGamepad();

	public float bikeBalanceStrength = 80f;

	public float bikeBalanceDamping = 5f;

	[Range(0f, 0.75f)]
	public float bikeLiftAmount = 0.25f;

	private PlayerAvatar previousDriver;

	private int throttleInput;

	private int steeringInput;

	private int sentThrottleInput;

	private int sentSteeringInput;

	private float driveYaw;

	private float gamepadYaw;

	private float driveInputSendTimer;

	private float currentSteeringAngle;

	private float targetSteeringAngle;

	private Quaternion steeringOriginalRotation;

	private SpringQuaternion steeringSpring;

	public HurtCollider hurtCollider;

	private void Awake()
	{
		photonView = GetComponent<PhotonView>();
		physGrabObject = GetComponent<PhysGrabObject>();
		stateStart = true;
		if (!rb)
		{
			rb = GetComponent<Rigidbody>();
		}
		if (!mounting)
		{
			mounting = GetComponent<SemiMounting>();
		}
	}

	private void Start()
	{
		SetState(State.Idle);
		if ((bool)steeringTransform)
		{
			steeringOriginalRotation = steeringTransform.localRotation;
			steeringSpring = new SpringQuaternion();
			steeringSpring.speed = 10f;
			steeringSpring.damping = 0.6f;
			steeringSpring.maxAngle = 80f;
			steeringSpring.clamp = true;
		}
	}

	private void Update()
	{
		if (stateTimer <= stateTimerMax)
		{
			stateTimer += Time.deltaTime;
		}
		StateMachine();
		DriveInputLogic();
		DriveHeadingUpdate();
		HurtColliderLogic();
		EngineAudioLogic();
		UpdateSteering();
	}

	private void OnDisable()
	{
		currentState = State.Idle;
		stateStart = true;
		DriveReset();
		previousDriver = null;
		if (audioEngineLoop != null && (bool)audioEngineLoop.Source)
		{
			audioEngineLoop.Stop();
		}
		if ((bool)hurtCollider)
		{
			hurtCollider.gameObject.SetActive(value: false);
		}
	}

	private void FixedUpdate()
	{
		if (currentState == State.Active)
		{
			FixedUpdateActive();
		}
	}

	private void StateMachine()
	{
		PlayerAvatar playerAvatar = Driver();
		DriverRefresh(playerAvatar);
		if ((bool)playerAvatar)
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
		if ((bool)Driver())
		{
			physGrabObject.OverrideMaterial(SemiFunc.PhysicMaterialSlipperyPlus());
		}
	}

	private void FixedUpdateActive()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)rb && (bool)Driver())
		{
			BalancePhysics();
			if (mounting.SeatFullyMounted(0))
			{
				DrivePhysics();
				Quaternion targetRotation = Quaternion.Euler(0f, driveYaw - 90f, 0f);
				Vector3 lhs = SemiFunc.PhysFollowRotation(rb.transform, targetRotation, rb, 20f);
				rb.AddTorque(Vector3.up * Vector3.Dot(lhs, Vector3.up) * 5f, ForceMode.Force);
				Vector3 force = -Physics.gravity * rb.mass * Mathf.Clamp(bikeLiftAmount, 0f, 0.75f);
				rb.AddForce(force, ForceMode.Force);
			}
		}
	}

	private void BalancePhysics()
	{
		Vector3 vector = Vector3.Cross(base.transform.up, Vector3.up);
		rb.AddTorque(vector * bikeBalanceStrength, ForceMode.Force);
		rb.AddTorque(-rb.angularVelocity * bikeBalanceDamping, ForceMode.Force);
	}

	private void DrivePhysics()
	{
		Vector3 normalized = Vector3.ProjectOnPlane(seatTransform.forward, Vector3.up).normalized;
		Vector3 vector = Vector3.ProjectOnPlane(rb.linearVelocity, Vector3.up);
		float num = Vector3.Dot(vector, normalized);
		float num2 = (float)throttleInput * 0.01f;
		float target = num2 * ((num2 > 0f) ? bikeSpeedMax : bikeReverseSpeedMax);
		float num3 = ((num2 > 0f) ? bikeForwardSpeed : bikeReverseSpeed);
		if (Mathf.Abs(num2) < 0.01f)
		{
			num3 = bikeDeceleration;
		}
		else if (num * num2 < 0f)
		{
			num3 = bikeBrakeStrength;
		}
		float num4 = Mathf.MoveTowards(num, target, Mathf.Max(0f, num3) * Time.fixedDeltaTime);
		rb.AddForce(normalized * ((num4 - num) / Time.fixedDeltaTime), ForceMode.Acceleration);
		Vector3 vector2 = vector - normalized * num;
		float num5 = 1f - Mathf.Exp((0f - Mathf.Max(0f, bikeGripStrength)) * Time.fixedDeltaTime);
		rb.AddForce(-vector2 * (num5 / Time.fixedDeltaTime), ForceMode.Acceleration);
	}

	private void UpdateSteering()
	{
		if ((bool)steeringTransform)
		{
			PlayerAvatar playerAvatar = Driver();
			if (currentState == State.Active && (bool)playerAvatar)
			{
				Vector3 to = Quaternion.Euler(0f, driveYaw, 0f) * Vector3.forward;
				float value = Vector3.SignedAngle(seatTransform.forward, to, Vector3.up) * 5f;
				targetSteeringAngle = Mathf.Clamp(value, -65f, 65f);
			}
			else
			{
				targetSteeringAngle = 0f;
			}
			currentSteeringAngle = Mathf.Lerp(currentSteeringAngle, targetSteeringAngle, Time.deltaTime * 8f);
			Quaternion targetRotation = Quaternion.Euler(0f, currentSteeringAngle, 0f);
			Quaternion quaternion = SemiFunc.SpringQuaternionGet(steeringSpring, targetRotation);
			steeringTransform.localRotation = steeringOriginalRotation * quaternion;
		}
	}

	private PlayerAvatar Driver()
	{
		if (!mounting || !mounting.isActiveAndEnabled)
		{
			return null;
		}
		PlayerAvatar playerAvatar = mounting.Driver();
		if (!playerAvatar || playerAvatar.isDisabled)
		{
			return null;
		}
		return playerAvatar;
	}

	private void DriverRefresh(PlayerAvatar driver)
	{
		if (!(driver == previousDriver))
		{
			DriveReset();
			previousDriver = driver;
			if ((bool)driver)
			{
				driveYaw = driver.localCamera.GetOverrideTransform().eulerAngles.y;
				gamepadYaw = YawGet(seatTransform.forward);
			}
		}
	}

	private void DriveReset()
	{
		throttleInput = 0;
		steeringInput = 0;
		sentThrottleInput = 0;
		sentSteeringInput = 0;
		driveInputSendTimer = 0f;
		gamepad.InputReset();
	}

	private void DriveInputLogic()
	{
		PlayerAvatar playerAvatar = Driver();
		if (!playerAvatar || !playerAvatar.isLocal || !InputManager.instance)
		{
			return;
		}
		InputManager instance = InputManager.instance;
		float num = 0f;
		float num2 = 0f;
		if (instance.CurrentMode == InputModes.Gamepad)
		{
			instance.OverrideVehicleGamepad();
			instance.VehicleGamepadInputUpdate(gamepad, allowDrifting: false);
			num = gamepad.throttle;
		}
		else
		{
			gamepad.InputReset();
			num = instance.VehicleThrottleGet();
			num2 = instance.VehicleSteeringGet();
		}
		if (!mounting.SeatFullyMounted(0))
		{
			num = 0f;
			num2 = 0f;
		}
		int num3 = Mathf.RoundToInt(num * 100f);
		int num4 = Mathf.RoundToInt(num2 * 100f);
		driveInputSendTimer = Mathf.Max(0f, driveInputSendTimer - Time.deltaTime);
		if ((num3 != sentThrottleInput || num4 != sentSteeringInput) && (!(driveInputSendTimer > 0f) || (num3 == 0 && num4 == 0)))
		{
			driveInputSendTimer = 0.05f;
			sentThrottleInput = num3;
			sentSteeringInput = num4;
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("RequestDriveInputRPC", RpcTarget.MasterClient, playerAvatar.photonView.ViewID, num3, num4);
			}
			else
			{
				RequestDriveInputRPC(playerAvatar.photonView.ViewID, num3, num4);
			}
		}
	}

	private void DriveHeadingUpdate()
	{
		PlayerAvatar playerAvatar = Driver();
		if ((bool)playerAvatar)
		{
			float y = playerAvatar.localCamera.GetOverrideTransform().eulerAngles.y;
			if (playerAvatar.isLocal && gamepad.currentState != ItemVehicle.VehicleGamepad.State.Keyboard)
			{
				GamepadHeadingUpdate(playerAvatar);
				return;
			}
			driveYaw = y + (float)steeringInput * 0.45f;
			gamepadYaw = driveYaw;
		}
	}

	private void GamepadHeadingUpdate(PlayerAvatar driver)
	{
		if (mounting.SeatFullyMounted(0) && InputManager.instance.VehicleGamepadLookAllowed())
		{
			float vehicleYaw = YawGet(seatTransform.forward);
			float magnitude = Vector3.ProjectOnPlane(rb.linearVelocity, Vector3.up).magnitude;
			gamepadYaw = gamepad.SteeringYawGet(gamepadYaw, vehicleYaw, magnitude / Mathf.Max(bikeSpeedMax, 1f), Time.deltaTime);
			driveYaw = gamepadYaw;
			if ((bool)CameraAim.Instance)
			{
				Vector3 vector = Quaternion.Euler(gamepad.CameraPitchGet(InputManager.instance.VehicleGamepadLookGet(), GameplayManager.instance.aimInvertVertical), gamepadYaw, 0f) * Vector3.forward;
				Vector3 position = driver.localCamera.GetOverrideTransform().position;
				CameraAim.Instance.AimTargetSoftSet(position + vector * 10f, 0.1f, 12f, 12f, base.gameObject, 50);
			}
		}
	}

	private float YawGet(Vector3 direction)
	{
		return Mathf.Atan2(direction.x, direction.z) * 57.29578f;
	}

	private void HurtColliderLogic()
	{
		if ((bool)hurtCollider)
		{
			bool flag = currentState == State.Active && (bool)Driver() && Vector3.Dot(rb.linearVelocity, seatTransform.forward) > 5f;
			if (hurtCollider.gameObject.activeSelf != flag)
			{
				hurtCollider.gameObject.SetActive(flag);
			}
		}
	}

	private void EngineAudioLogic()
	{
		Vector3 vector = mounting.VelocityGet();
		vector.y = 0f;
		float value = vector.magnitude * 0.5f;
		value = Mathf.Clamp(value, 1.5f, 5f);
		audioEngineLoop.PlayLoop(currentState == State.Active && (bool)Driver() && mounting.MotorSoundCanPlay(), 2f, 2f, value);
	}

	[PunRPC]
	private void RequestDriveInputRPC(int playerPhotonID, int throttle, int steering, PhotonMessageInfo info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		PlayerAvatar playerAvatar = Driver();
		if (!playerAvatar || playerAvatar.photonView.ViewID != playerPhotonID || !SemiFunc.OwnerOnlyRPC(info, playerAvatar.photonView) || throttle < -100 || throttle > 100 || steering < -100 || steering > 100)
		{
			return;
		}
		DriverRefresh(playerAvatar);
		if (throttle != throttleInput || steering != steeringInput)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SetDriveInputRPC", RpcTarget.All, playerPhotonID, throttle, steering);
			}
			else
			{
				SetDriveInputRPC(playerPhotonID, throttle, steering);
			}
		}
	}

	[PunRPC]
	private void SetDriveInputRPC(int playerPhotonID, int throttle, int steering, PhotonMessageInfo info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(info))
		{
			PlayerAvatar playerAvatar = Driver();
			if ((bool)playerAvatar && playerAvatar.photonView.ViewID == playerPhotonID && throttle >= -100 && throttle <= 100 && steering >= -100 && steering <= 100)
			{
				DriverRefresh(playerAvatar);
				throttleInput = throttle;
				steeringInput = steering;
			}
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
