using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Aim : MonoBehaviour
{
	public enum State
	{
		Default = 0,
		Grabbable = 1,
		Grab = 2,
		Rotate = 3,
		Hidden = 4,
		Climbable = 5,
		Climb = 6,
		Disabled = 7,
		PushPull = 8
	}

	[Serializable]
	public class AimState
	{
		public State State;

		public Sprite Sprite;

		public Color Color;
	}

	public static Aim instance;

	[Space]
	public AnimationCurve curveIntro;

	public AnimationCurve curveOutro;

	private float animLerp;

	[Space]
	public AnimationCurve curvePushPull;

	private float animLerpPushPull;

	public Transform transformPushPull;

	[Space]
	public List<AimState> aimStates;

	private AimState defaultState;

	private Image image;

	private RectTransform rect;

	private RectTransform canvasRect;

	private Vector2 defaultPosition;

	private Vector2 grabCursorCanvasPosition;

	[Space]
	[Min(0.01f)]
	public float grabCursorReturnTime = 0.25f;

	private SpringVector3 grabCursorReturnSpring = new SpringVector3
	{
		damping = 0.75f
	};

	private float grabCursorReturnTimer;

	private float stateTimer;

	private State currentState;

	private State previousState;

	private Sprite currentSprite;

	private Color currentColor;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
		image = GetComponent<Image>();
		rect = GetComponent<RectTransform>();
		defaultPosition = rect.anchoredPosition;
		Canvas componentInParent = GetComponentInParent<Canvas>();
		if ((bool)componentInParent)
		{
			canvasRect = componentInParent.rootCanvas.transform as RectTransform;
		}
		defaultState = aimStates[0];
	}

	private void Update()
	{
		if (stateTimer > 0f)
		{
			stateTimer -= 1f * Time.deltaTime;
		}
		else if (currentState != State.Default)
		{
			animLerp = 0f;
			currentState = State.Default;
			currentSprite = defaultState.Sprite;
			currentColor = defaultState.Color;
		}
		if (currentState == previousState)
		{
			if (animLerp < 1f)
			{
				animLerp += 10f * Time.deltaTime;
				base.transform.localScale = Vector3.one * curveOutro.Evaluate(animLerp);
			}
		}
		else
		{
			animLerp += 15f * Time.deltaTime;
			base.transform.localScale = Vector3.one * curveIntro.Evaluate(animLerp);
			if (animLerp >= 1f)
			{
				image.sprite = currentSprite;
				image.color = currentColor;
				previousState = currentState;
				animLerp = 0f;
			}
		}
		if (previousState == currentState)
		{
			if (currentState == State.Rotate)
			{
				base.transform.localRotation = Quaternion.Euler(0f, 0f, base.transform.localRotation.eulerAngles.z - 100f * Time.deltaTime);
			}
			else
			{
				base.transform.localRotation = Quaternion.identity;
			}
		}
		if (previousState != currentState)
		{
			return;
		}
		if (currentState == State.PushPull)
		{
			animLerpPushPull += 1.5f * Time.deltaTime;
			if (animLerpPushPull > 1f)
			{
				animLerpPushPull = 0f;
			}
			transformPushPull.localScale = Vector3.Lerp(Vector3.one, new Vector3(0.9f, 1.2f, 1f), curvePushPull.Evaluate(animLerpPushPull));
		}
		else
		{
			transformPushPull.localScale = Vector3.one;
		}
	}

	private void LateUpdate()
	{
		UpdateGrabCursorPosition();
	}

	private void OnDisable()
	{
		ResetGrabCursorPosition();
	}

	private void UpdateGrabCursorPosition()
	{
		if ((bool)rect)
		{
			PhysGrabber physGrabber = PhysGrabber.instance;
			if (!canvasRect || !rect.parent || !physGrabber || !physGrabber.isActiveAndEnabled || !physGrabber.isLocal || !physGrabber.grabbed)
			{
				UpdateGrabCursorReturn();
				return;
			}
			Vector2 offset = physGrabber.gamepadGrabCursor.offset;
			Vector2 size = canvasRect.rect.size;
			Vector2 vector = Vector2.Scale(offset, size);
			float x = GrabCursorPixelGet(vector.x, grabCursorCanvasPosition.x);
			float y = GrabCursorPixelGet(vector.y, grabCursorCanvasPosition.y);
			grabCursorCanvasPosition = new Vector2(x, y);
			Vector3 vector2 = new Vector3(grabCursorCanvasPosition.x, grabCursorCanvasPosition.y, 0f);
			Vector3 vector3 = canvasRect.TransformVector(vector2);
			Vector3 vector4 = rect.parent.InverseTransformVector(vector3);
			Vector2 vector5 = new Vector2(vector4.x, vector4.y);
			rect.anchoredPosition = defaultPosition + vector5;
			grabCursorReturnSpring.lastPosition = new Vector3(vector4.x, vector4.y, 0f);
			grabCursorReturnSpring.springVelocity = Vector3.zero;
			grabCursorReturnTimer = Mathf.Max(0.01f, grabCursorReturnTime);
		}
	}

	private static float GrabCursorPixelGet(float position, float previous)
	{
		if (position == 0f)
		{
			return 0f;
		}
		if (Mathf.Abs(position - previous) <= 0.75f)
		{
			return previous;
		}
		return Mathf.Round(position);
	}

	private void UpdateGrabCursorReturn()
	{
		if (grabCursorReturnTimer <= 0f)
		{
			ResetGrabCursorPosition();
			return;
		}
		float num = Mathf.Min(Time.unscaledDeltaTime, grabCursorReturnTimer);
		grabCursorReturnTimer = Mathf.Max(0f, grabCursorReturnTimer - num);
		float num2 = Mathf.Max(0.01f, grabCursorReturnTime);
		grabCursorReturnSpring.speed = 10f / num2;
		Vector3 vector = SemiFunc.SpringVector3Get(grabCursorReturnSpring, Vector3.zero, num);
		Vector2 vector2 = new Vector2(vector.x, vector.y);
		rect.anchoredPosition = defaultPosition + vector2;
		if (grabCursorReturnTimer <= 0f)
		{
			ResetGrabCursorPosition();
		}
	}

	private void ResetGrabCursorPosition()
	{
		grabCursorReturnTimer = 0f;
		grabCursorCanvasPosition = Vector2.zero;
		grabCursorReturnSpring.lastPosition = Vector3.zero;
		grabCursorReturnSpring.springVelocity = Vector3.zero;
		if ((bool)rect)
		{
			rect.anchoredPosition = defaultPosition;
		}
	}

	public void SetState(State _state)
	{
		if (_state == currentState)
		{
			stateTimer = 0.25f;
		}
		else
		{
			if (currentState == State.Hidden)
			{
				return;
			}
			foreach (AimState aimState in aimStates)
			{
				if (aimState.State == _state)
				{
					currentState = aimState.State;
					currentSprite = aimState.Sprite;
					currentColor = aimState.Color;
					animLerp = 0f;
					stateTimer = 0.2f;
					break;
				}
			}
		}
	}
}
