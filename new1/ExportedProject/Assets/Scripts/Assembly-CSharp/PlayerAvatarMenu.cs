using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAvatarMenu : MonoBehaviour
{
	public static PlayerAvatarMenu instance;

	public Transform cameraAndStuff;

	internal MenuPage parentPage;

	public bool expressionAvatar;

	public bool iconMakerAvatar;

	public bool worldAvatar;

	[Space]
	public float gamepadRotationSensitivity = 3000f;

	public float keyboardRotationSensitivity = 3000f;

	private Vector3 startPosition;

	private bool initialized;

	internal Rigidbody rb;

	private Vector3 rotationForce;

	internal PlayerAvatarVisuals playerVisuals;

	internal PlayerCosmetics playerCosmetics;

	internal PlayerExpression playerExpression;

	internal bool physGrabBeamActive;

	internal CameraZoom cameraZoom;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		playerCosmetics = GetComponentInChildren<PlayerCosmetics>();
		playerExpression = GetComponentInChildren<PlayerExpression>();
		playerVisuals = GetComponentInChildren<PlayerAvatarVisuals>();
		if ((bool)cameraAndStuff)
		{
			cameraZoom = cameraAndStuff.GetComponentInChildren<CameraZoom>();
		}
		if (!worldAvatar)
		{
			startPosition = new Vector3(0f, 0f, -2000f);
		}
		else
		{
			startPosition = base.transform.position;
		}
		if ((bool)instance && instance.startPosition == startPosition)
		{
			startPosition = new Vector3(0f, 4f, -2000f);
		}
		if (expressionAvatar)
		{
			startPosition = new Vector3(0f, 0f, -1000f);
		}
		else if (!iconMakerAvatar && !worldAvatar)
		{
			instance = this;
			parentPage = GetComponentInParent<MenuPage>();
			if ((bool)parentPage)
			{
				parentPage.playerAvatarMenu = this;
			}
		}
	}

	private void Start()
	{
		if (initialized)
		{
			return;
		}
		initialized = true;
		rb = GetComponent<Rigidbody>();
		playerVisuals.expressionAvatar = expressionAvatar;
		if (!iconMakerAvatar && !worldAvatar)
		{
			base.transform.SetParent(null);
		}
		base.transform.localScale = Vector3.one;
		if (expressionAvatar)
		{
			startPosition = new Vector3(0f, 0f, -1000f);
		}
		base.transform.position = startPosition;
		if ((bool)cameraAndStuff)
		{
			if (!iconMakerAvatar && !worldAvatar)
			{
				cameraAndStuff.SetParent(null);
			}
			cameraAndStuff.localScale = Vector3.one;
		}
	}

	public void ExpressionAvatarPrepare()
	{
		if (expressionAvatar)
		{
			base.gameObject.SetActive(value: true);
			Start();
		}
	}

	private void OnEnable()
	{
		if ((bool)cameraAndStuff)
		{
			cameraAndStuff.gameObject.SetActive(value: true);
		}
	}

	private void OnDisable()
	{
		if ((bool)cameraAndStuff)
		{
			cameraAndStuff.gameObject.SetActive(value: false);
		}
	}

	private void FixedUpdate()
	{
		if (!expressionAvatar && !worldAvatar)
		{
			rb.MovePosition(startPosition);
			if (!worldAvatar && rotationForce.magnitude > 0.1f)
			{
				rb.AddTorque(rotationForce * Time.fixedDeltaTime);
				rotationForce = Vector3.zero;
				rb.angularVelocity = Vector3.ClampMagnitude(rb.angularVelocity, 1f);
			}
		}
	}

	private void Update()
	{
		if (expressionAvatar || iconMakerAvatar || worldAvatar)
		{
			return;
		}
		if (IsUIContextActive())
		{
			UpdateRotationInput();
		}
		if ((bool)cameraZoom && physGrabBeamActive)
		{
			cameraZoom.OverrideZoomSet(80f, 0.1f, 2f, 2f, base.gameObject, 0);
		}
		if (!parentPage)
		{
			if ((bool)cameraAndStuff)
			{
				Object.Destroy(cameraAndStuff.gameObject);
			}
			Object.Destroy(base.gameObject);
		}
	}

	internal bool IsUIContextActive()
	{
		if (!MenuManager.instance || MenuManager.instance.currentMenuState != 0)
		{
			return false;
		}
		if ((bool)parentPage && !parentPage.isInteractable)
		{
			MenuPage currentMenuPage = MenuManager.instance.currentMenuPage;
			if ((bool)currentMenuPage && currentMenuPage.isInteractable && currentMenuPage.menuPageIndex == MenuPageIndex.Color)
			{
				return currentMenuPage.pageUnderThisPage == parentPage;
			}
			return false;
		}
		return true;
	}

	private void UpdateRotationInput()
	{
		if (Gamepad.current != null)
		{
			float num = Gamepad.current.rightStick.x.ReadValue();
			if (num > 0.01f || num < -0.01f)
			{
				Rotate(new Vector3(0f, (0f - num) * gamepadRotationSensitivity, 0f));
				return;
			}
		}
		if (SemiFunc.InputMode() == InputModes.MouseAndKeyboard)
		{
			float uINavigateMovementX = InputManager.instance.GetUINavigateMovementX();
			if (uINavigateMovementX != 0f)
			{
				Rotate(new Vector3(0f, (0f - uINavigateMovementX) * keyboardRotationSensitivity, 0f));
			}
		}
	}

	public void Rotate(Vector3 _rotation)
	{
		rotationForce = _rotation;
	}
}
