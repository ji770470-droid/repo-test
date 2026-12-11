using UnityEngine;

public class CameraAim : MonoBehaviour
{
	public readonly struct SoftFollowOptions
	{
		public readonly float maxSpeed;

		public readonly float deadZone;

		public readonly float inputMultiplier;

		public SoftFollowOptions(float maxSpeed, float deadZone, float inputMultiplier)
		{
			this.maxSpeed = Mathf.Max(0f, maxSpeed);
			this.deadZone = Mathf.Clamp(deadZone, 0f, 90f);
			this.inputMultiplier = Mathf.Clamp01(inputMultiplier);
		}
	}

	public static CameraAim Instance;

	public CameraTarget camController;

	public Transform playerTransform;

	public float AimSpeedMouse = 1f;

	public float AimSpeedGamepad = 1f;

	private float aimVertical;

	private float aimHorizontal;

	internal float aimSmoothOriginal = 2f;

	private Quaternion playerAim = Quaternion.identity;

	private Vector3 AimTargetPosition = Vector3.zero;

	public AnimationCurve AimTargetCurve;

	[Space]
	public bool AimTargetActive;

	private float AimTargetTimer;

	private float AimTargetSpeed;

	private float AimTargetLerp;

	private GameObject AimTargetObject;

	private int AimTargetPriority = 999;

	private bool AimTargetSoftActive;

	private float AimTargetSoftTimer;

	private float AimTargetSoftStrength;

	private float AimTargetSoftStrengthNoAim;

	private Vector3 AimTargetSoftPosition;

	private GameObject AimTargetSoftObject;

	private int AimTargetSoftPriority = 999;

	private SoftFollowOptions? AimTargetSoftFollow;

	private float overrideAimStopTimer;

	internal bool overrideAimStop;

	private float PlayerAimingTimer;

	private float overrideAimSmooth;

	private float overrideAimSmoothTimer;

	private float defaultSettingAmount;

	private float additiveAimY;

	private float additiveAimX;

	private float overridePlayerAimDisableTimer;

	private float overrideNoSmoothTimer;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		Instance = null;
	}

	private void Awake()
	{
		Instance = this;
	}

	public void AimTargetSet(Vector3 position, float time, float speed, GameObject obj, int priority)
	{
		if (priority <= AimTargetPriority && (!(obj != AimTargetObject) || AimTargetLerp == 0f))
		{
			AimTargetActive = true;
			AimTargetObject = obj;
			AimTargetPosition = position;
			AimTargetTimer = time;
			AimTargetSpeed = speed;
			AimTargetPriority = priority;
		}
	}

	public void AimTargetSoftSet(Vector3 position, float time, float strength, float strengthNoAim, GameObject obj, int priority)
	{
		AimTargetSoftSet(position, time, strength, strengthNoAim, obj, priority, null);
	}

	public void AimTargetSoftSet(Vector3 position, float time, float strength, float strengthNoAim, GameObject obj, int priority, SoftFollowOptions? follow)
	{
		if (follow.HasValue)
		{
			if (!obj || !obj.activeInHierarchy || (AimTargetSoftTimer > 0f && !AimTargetSoftFollow.HasValue))
			{
				return;
			}
		}
		else if (AimTargetSoftFollow.HasValue && priority < 999)
		{
			AimTargetSoftClear();
		}
		if (priority <= AimTargetSoftPriority && (priority != AimTargetSoftPriority || !(obj != AimTargetSoftObject)) && (!AimTargetSoftObject || !(obj != AimTargetSoftObject)))
		{
			if (obj != AimTargetSoftObject)
			{
				PlayerAimingTimer = 0f;
			}
			AimTargetSoftPosition = position;
			AimTargetSoftTimer = (follow.HasValue ? Mathf.Max(0f, time) : time);
			AimTargetSoftStrength = (follow.HasValue ? Mathf.Max(0f, strength) : strength);
			AimTargetSoftStrengthNoAim = (follow.HasValue ? Mathf.Max(0f, strengthNoAim) : strengthNoAim);
			AimTargetSoftObject = obj;
			AimTargetSoftPriority = priority;
			AimTargetSoftFollow = follow;
		}
	}

	public void OverrideAimStop()
	{
		overrideAimStopTimer = 0.2f;
	}

	public void AdditiveAimY(float _amount)
	{
		additiveAimY += _amount;
	}

	public void AdditiveAimX(float _amount)
	{
		additiveAimX += _amount;
	}

	private void OverrideAimStopTick()
	{
		if (overrideAimStopTimer > 0f)
		{
			overrideAimStop = true;
			overrideAimStopTimer -= Time.deltaTime;
		}
		else
		{
			overrideAimStop = false;
		}
	}

	public void AimTargetSoftReset(GameObject source)
	{
		if (!(AimTargetSoftObject != source))
		{
			AimTargetSoftClear();
		}
	}

	private void AimTargetSoftClear()
	{
		AimTargetSoftTimer = 0f;
		AimTargetSoftObject = null;
		AimTargetSoftPriority = 999;
		AimTargetSoftFollow = null;
	}

	private void AimTargetSoftTick()
	{
		if (AimTargetSoftFollow.HasValue)
		{
			AimTargetSoftTimer = Mathf.Max(0f, AimTargetSoftTimer - Time.deltaTime);
			if (AimTargetSoftTimer <= 0f || !AimTargetSoftObject || !AimTargetSoftObject.activeInHierarchy)
			{
				AimTargetSoftClear();
			}
		}
	}

	private bool AimTargetSoftFollowActive()
	{
		if (AimTargetSoftFollow.HasValue && AimTargetSoftTimer > 0f && !GameDirector.instance.DisableInput && AimTargetTimer <= 0f && AimTargetLerp <= 0f && overrideAimStopTimer <= 0f && !overrideAimStop)
		{
			return overridePlayerAimDisableTimer <= 0f;
		}
		return false;
	}

	internal static float AimTargetSoftStepGet(float angle, float strength, float maxSpeed, float deadZone, float deltaTime)
	{
		float num = Mathf.Max(0f, deltaTime);
		float num2 = Mathf.Max(0f, angle - Mathf.Max(0f, deadZone));
		float num3 = 1f - Mathf.Exp((0f - Mathf.Max(0f, strength)) * num);
		return Mathf.Min(num2 * num3, Mathf.Max(0f, maxSpeed) * num);
	}

	private Quaternion AimTargetSoftRotationGet(Quaternion rotation)
	{
		float num = AimTargetSoftStrength;
		if (PlayerAimingTimer <= 0f)
		{
			num = AimTargetSoftStrengthNoAim;
		}
		if (!AimTargetSoftFollow.HasValue)
		{
			Quaternion quaternion = Quaternion.LookRotation(AimTargetSoftPosition - base.transform.position);
			float t = 1f - Mathf.Exp((0f - num) * Time.deltaTime);
			return Quaternion.Slerp(rotation, quaternion, t);
		}
		if (!AimTargetSoftFollowActive())
		{
			return rotation;
		}
		Vector3 direction = AimTargetSoftPosition - base.transform.position;
		if (direction.sqrMagnitude < 0.0001f)
		{
			return rotation;
		}
		if ((bool)base.transform.parent)
		{
			direction = base.transform.parent.InverseTransformDirection(direction);
		}
		float magnitude = new Vector2(direction.x, direction.z).magnitude;
		float value = (0f - Mathf.Atan2(direction.y, magnitude)) * 57.29578f;
		float y = rotation.eulerAngles.y;
		if (magnitude > 0.01f * direction.magnitude)
		{
			y = Mathf.Atan2(direction.x, direction.z) * 57.29578f;
		}
		Quaternion to = Quaternion.Euler(Mathf.Clamp(value, -70f, 80f), y, 0f);
		float angle = Quaternion.Angle(rotation, to);
		SoftFollowOptions value2 = AimTargetSoftFollow.Value;
		float maxDegreesDelta = AimTargetSoftStepGet(angle, num, value2.maxSpeed, value2.deadZone, Time.deltaTime);
		return Quaternion.RotateTowards(rotation, to, maxDegreesDelta);
	}

	private void OnDisable()
	{
		if (AimTargetSoftFollow.HasValue)
		{
			AimTargetSoftClear();
		}
	}

	internal static float AimInputTimeScaleGet(InputModes inputMode, float deltaTime)
	{
		if (inputMode != InputModes.Gamepad)
		{
			return 1f;
		}
		return Mathf.Max(0f, deltaTime) * 60f;
	}

	public float AimSpeedGet()
	{
		return AimSpeedMouse;
	}

	private void Update()
	{
		AimTargetSoftTick();
		if (AimTargetTimer > 0f || (AimTargetSoftTimer > 0f && !AimTargetSoftFollow.HasValue) || overrideAimSmoothTimer > 0f)
		{
			defaultSettingAmount = Mathf.Lerp(defaultSettingAmount, 1f, 10f * Time.deltaTime);
		}
		else
		{
			defaultSettingAmount = Mathf.Lerp(defaultSettingAmount, 0f, 10f * Time.deltaTime);
		}
		float num = Mathf.Lerp(GameplayManager.instance.cameraSmoothing / 100f, (float)DataDirector.instance.cameraSmoothingDefault / 100f, defaultSettingAmount);
		float t = Mathf.Lerp(GameplayManager.instance.aimSensitivity / 100f, (float)DataDirector.instance.aimSensitivityDefault / 100f, defaultSettingAmount);
		AimSpeedMouse = Mathf.Lerp(0.2f, 4f, t);
		if (GameDirector.instance.currentState >= GameDirector.gameState.Main)
		{
			if (!GameDirector.instance.DisableInput && AimTargetTimer <= 0f && !overrideAimStop && overridePlayerAimDisableTimer <= 0f)
			{
				InputManager.instance.mouseSensitivity = 0.05f;
				Vector2 vector = new Vector2(SemiFunc.InputMouseX(), SemiFunc.InputMouseY());
				if (InputManager.instance.AimInvertVerticalGet())
				{
					vector.y *= -1f;
				}
				if (AimTargetSoftTimer > 0f && !AimTargetSoftFollow.HasValue)
				{
					vector = ((!(vector.magnitude > 1f)) ? Vector2.zero : vector.normalized);
					vector *= AimInputTimeScaleGet(SemiFunc.InputMode(), Time.deltaTime);
				}
				else if (InputManager.instance.AimIsGamepad())
				{
					vector = InputManager.instance.GamepadAimDeltaGet();
				}
				else
				{
					vector *= AimSpeedGet();
					if (AimTargetSoftFollowActive())
					{
						vector *= AimTargetSoftFollow.Value.inputMultiplier;
					}
				}
				aimHorizontal += vector[0];
				if (aimHorizontal > 360f)
				{
					aimHorizontal -= 360f;
				}
				if (aimHorizontal < -360f)
				{
					aimHorizontal += 360f;
				}
				aimVertical += 0f - vector[1];
				aimVertical = Mathf.Clamp(aimVertical, -70f, 80f);
				playerAim = Quaternion.Euler(aimVertical, aimHorizontal, 0f);
				if (num != 0f)
				{
					playerAim = Quaternion.RotateTowards(base.transform.localRotation, playerAim, 10000f * Time.deltaTime);
				}
				if (vector.magnitude > 0f)
				{
					PlayerAimingTimer = 0.1f;
				}
			}
			if (PlayerAimingTimer > 0f)
			{
				PlayerAimingTimer -= Time.deltaTime;
			}
			if (overridePlayerAimDisableTimer > 0f)
			{
				aimHorizontal = Mathf.Lerp(aimHorizontal, 0f, 1f * Time.deltaTime);
				aimVertical = Mathf.Lerp(aimVertical, 0f, 1f * Time.deltaTime);
				playerAim = Quaternion.Euler(aimVertical, aimHorizontal, 0f);
				overridePlayerAimDisableTimer -= Time.deltaTime;
			}
			if (AimTargetTimer > 0f)
			{
				AimTargetTimer -= Time.deltaTime;
				AimTargetLerp += Time.deltaTime * AimTargetSpeed;
				AimTargetLerp = Mathf.Clamp01(AimTargetLerp);
			}
			else if (AimTargetLerp > 0f)
			{
				SetPlayerAim(base.transform.localRotation, _setRotation: false);
				AimTargetLerp = 0f;
				AimTargetPriority = 999;
				AimTargetActive = false;
			}
			Quaternion rotation = Quaternion.LerpUnclamped(playerAim, Quaternion.LookRotation(AimTargetPosition - base.transform.position), AimTargetCurve.Evaluate(AimTargetLerp));
			if (AimTargetSoftTimer > 0f && AimTargetTimer <= 0f)
			{
				rotation = AimTargetSoftRotationGet(rotation);
				if (!AimTargetSoftFollow.HasValue)
				{
					AimTargetSoftTimer -= Time.deltaTime;
					if (AimTargetSoftTimer <= 0f)
					{
						AimTargetSoftClear();
					}
				}
			}
			float num2 = (aimSmoothOriginal = Mathf.Lerp(50f, 8f, num));
			if (overrideAimSmoothTimer > 0f)
			{
				num2 = overrideAimSmooth;
			}
			base.transform.localRotation = Quaternion.Euler(base.transform.localRotation.eulerAngles.x + additiveAimY, base.transform.localRotation.eulerAngles.y + additiveAimX, base.transform.localRotation.eulerAngles.z);
			rotation = Quaternion.Euler(rotation.eulerAngles.x + additiveAimY, rotation.eulerAngles.y + additiveAimX, rotation.eulerAngles.z);
			if (overrideNoSmoothTimer > 0f)
			{
				overrideNoSmoothTimer -= Time.deltaTime;
				base.transform.localRotation = rotation;
			}
			else if ((overrideAimSmoothTimer > 0f && PlayerController.instance.overrideLookSpeedTarget == 0f) || (overrideAimSmoothTimer <= 0f && GameplayManager.instance.cameraSmoothing == 0f))
			{
				base.transform.localRotation = rotation;
			}
			else
			{
				float t2 = 1f - Mathf.Exp((0f - num2) * Time.deltaTime);
				base.transform.localRotation = Quaternion.Slerp(base.transform.localRotation, rotation, t2);
			}
			SetPlayerAim(rotation, _setRotation: false);
		}
		if (SemiFunc.MenuLevel() && (bool)CameraNoPlayerTarget.instance)
		{
			base.transform.localRotation = CameraNoPlayerTarget.instance.transform.rotation;
		}
		if (overrideAimSmoothTimer > 0f)
		{
			overrideAimSmoothTimer -= Time.deltaTime;
		}
		additiveAimY = 0f;
		additiveAimX = 0f;
		OverrideAimStopTick();
	}

	public void SetPlayerAim(Quaternion _rotation, bool _setRotation)
	{
		if (_rotation.eulerAngles.x > 180f)
		{
			aimVertical = _rotation.eulerAngles.x - 360f;
		}
		else
		{
			aimVertical = _rotation.eulerAngles.x;
		}
		aimHorizontal = _rotation.eulerAngles.y;
		playerAim = Quaternion.Euler(aimVertical, aimHorizontal, 0f);
		if (_setRotation)
		{
			base.transform.localRotation = playerAim;
		}
	}

	public void OverrideAimSmooth(float _smooth, float _time)
	{
		overrideAimSmooth = _smooth;
		overrideAimSmoothTimer = _time;
	}

	public void OverrideNoSmooth(float _time)
	{
		overrideNoSmoothTimer = _time;
	}

	public void OverridePlayerAimDisable(bool _set)
	{
		if (_set)
		{
			aimHorizontal = 0f;
			aimVertical = 0f;
			playerAim = Quaternion.Euler(aimVertical, aimHorizontal, 0f);
			base.transform.localRotation = playerAim;
		}
		overridePlayerAimDisableTimer = 0.1f;
	}

	public void OverridePlayerAimDisableReset()
	{
		overridePlayerAimDisableTimer = 0f;
	}
}
