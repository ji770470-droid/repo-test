using UnityEngine;

internal sealed class ItemMeleeWhipGesture
{
	internal enum Action
	{
		None = 0,
		Prepare = 1,
		Strike = 2,
		Cancel = 3
	}

	private enum State
	{
		Uninitialized = 0,
		Ready = 1,
		Backswing = 2,
		Armed = 3,
		ForwardSwing = 4,
		Recovery = 5
	}

	internal const float PreparationTime = 1.15f;

	private const float RestSpeed = 25f;

	private const float RestTimeout = 0.25f;

	private const float StartSpeed = 60f;

	private const float BackswingAngleMin = 6.4f;

	private const float BackswingTimeMax = 0.35f;

	private const float PeakHold = 0.85f;

	private const float ReturnFraction = 0.5f;

	private const float ReturnAngleMin = 4f;

	private const float ReturnTimeMax = 0.45f;

	private const float ForwardSwingTimeMax = 0.6f;

	private const float ForwardStopTime = 0.04f;

	private const float GamepadBackswingAngleMin = 4.8f;

	private const float GamepadReturnAngleMin = 3f;

	private State currentState;

	private Vector3 previousAim;

	private Vector3 previousRight;

	private Vector3 previousUp;

	private Vector3 restAim;

	private Vector3 restRight;

	private Vector3 restUp;

	private Vector2 restTravel;

	private float restTimer;

	private Vector3 capturedAim;

	private Vector3 capturedRight;

	private Vector3 capturedUp;

	private Vector3 backswingDirection;

	private Vector2 strokeTravel;

	private Vector2 peakTravel;

	private float reverseTravel;

	private float stopTimer;

	private float stateTimer;

	private float forwardTimer;

	private float forwardPeakSpeed;

	private bool throwRequested;

	private bool throwMode;

	private bool previousGamepad;

	private float BackswingAngleRequired
	{
		get
		{
			if (!previousGamepad)
			{
				return 6.4f;
			}
			return 4.8f;
		}
	}

	private float ReturnAngleRequired
	{
		get
		{
			if (!previousGamepad)
			{
				return 4f;
			}
			return 3f;
		}
	}

	internal bool Prepared
	{
		get
		{
			if (currentState != State.Armed)
			{
				return currentState == State.ForwardSwing;
			}
			return true;
		}
	}

	internal void Reset()
	{
		currentState = State.Uninitialized;
		stateTimer = 0f;
	}

	internal static bool DirectionValid(Vector3 _direction)
	{
		if (float.IsFinite(_direction.x) && float.IsFinite(_direction.y) && float.IsFinite(_direction.z) && float.IsFinite(_direction.sqrMagnitude))
		{
			return _direction.sqrMagnitude > 0.0001f;
		}
		return false;
	}

	internal static Vector2 AngularDeltaGet(Vector2 _input, bool _gamepad, float _deltaTime)
	{
		if (!float.IsFinite(_input.x) || !float.IsFinite(_input.y) || !float.IsFinite(_input.sqrMagnitude) || !float.IsFinite(_deltaTime) || _deltaTime <= 0f)
		{
			return Vector2.zero;
		}
		if (_gamepad)
		{
			if (_input.magnitude < 0.22f)
			{
				return Vector2.zero;
			}
			_input = Vector2.ClampMagnitude(_input, 1f);
		}
		Vector2 vector = _input * 180f;
		if (vector.magnitude < 12f)
		{
			return Vector2.zero;
		}
		return vector * _deltaTime;
	}

	internal Action Tick(Vector3 _aim, Vector3 _right, Vector3 _up, Vector2 _input, bool _gamepad, bool _throw, float _deltaTime, out Vector3 _capturedAim, out Vector3 _backswing)
	{
		_capturedAim = capturedAim;
		_backswing = backswingDirection;
		throwRequested = _throw;
		if (!DirectionValid(_aim) || !DirectionValid(_right) || !DirectionValid(_up) || !float.IsFinite(_input.x) || !float.IsFinite(_input.y) || !float.IsFinite(_input.sqrMagnitude) || !float.IsFinite(_deltaTime) || _deltaTime <= 0f || _deltaTime > 0.25f)
		{
			return Cancel();
		}
		Vector3 oldAim = previousAim;
		Vector3 oldRight = previousRight;
		Vector3 oldUp = previousUp;
		previousAim = _aim.normalized;
		previousRight = _right.normalized;
		previousUp = _up.normalized;
		if (currentState == State.Uninitialized)
		{
			previousGamepad = _gamepad;
			RestSet(previousAim, previousRight, previousUp);
			currentState = State.Ready;
			return Action.None;
		}
		if (previousGamepad != _gamepad)
		{
			return Cancel();
		}
		Vector2 delta = AngularDeltaGet(_input, _gamepad, _deltaTime);
		if (delta.magnitude > 75f)
		{
			return Cancel();
		}
		Action action = StateTick(oldAim, oldRight, oldUp, delta, _deltaTime);
		_capturedAim = ((action == Action.Strike && throwMode) ? previousAim : capturedAim);
		_backswing = backswingDirection;
		return action;
	}

	private Action Cancel()
	{
		bool prepared = Prepared;
		Reset();
		if (!prepared)
		{
			return Action.None;
		}
		return Action.Cancel;
	}

	private void RestSet(Vector3 _aim, Vector3 _right, Vector3 _up)
	{
		restAim = _aim;
		restRight = _right;
		restUp = _up;
		restTravel = Vector2.zero;
		restTimer = 0f;
	}

	private void ReadySet()
	{
		RestSet(previousAim, previousRight, previousUp);
		currentState = State.Ready;
	}

	private Action StateTick(Vector3 _oldAim, Vector3 _oldRight, Vector3 _oldUp, Vector2 _delta, float _deltaTime)
	{
		switch (currentState)
		{
		case State.Ready:
			return StateReady(_oldAim, _oldRight, _oldUp, _delta, _deltaTime);
		case State.Backswing:
			return StateBackswing(_delta, _deltaTime);
		case State.Armed:
			return StateArmed(_delta, _deltaTime);
		case State.ForwardSwing:
			return StateForwardSwing(_delta, _deltaTime);
		case State.Recovery:
			stateTimer -= _deltaTime;
			if (stateTimer <= 0f)
			{
				ReadySet();
			}
			break;
		}
		return Action.None;
	}

	private Action StateReady(Vector3 _oldAim, Vector3 _oldRight, Vector3 _oldUp, Vector2 _delta, float _deltaTime)
	{
		float num = _delta.magnitude / _deltaTime;
		if (num < 25f)
		{
			RestSet(previousAim, previousRight, previousUp);
			return Action.None;
		}
		if (restTimer >= 0.25f)
		{
			RestSet(_oldAim, _oldRight, _oldUp);
		}
		restTravel += _delta;
		restTimer += _deltaTime;
		if (num < 60f)
		{
			return Action.None;
		}
		capturedAim = restAim;
		capturedRight = restRight;
		capturedUp = restUp;
		strokeTravel = restTravel;
		peakTravel = strokeTravel;
		reverseTravel = 0f;
		stopTimer = 0f;
		stateTimer = 0f;
		throwMode = throwRequested;
		currentState = State.Backswing;
		if (!(peakTravel.magnitude >= BackswingAngleRequired))
		{
			return Action.None;
		}
		return Arm();
	}

	private Action StateBackswing(Vector2 _delta, float _deltaTime)
	{
		stateTimer += _deltaTime;
		strokeTravel += _delta;
		if (strokeTravel.sqrMagnitude > peakTravel.sqrMagnitude)
		{
			peakTravel = strokeTravel;
		}
		if (peakTravel.magnitude >= BackswingAngleRequired)
		{
			return Arm();
		}
		if (stateTimer > 0.35f)
		{
			ReadySet();
		}
		return Action.None;
	}

	private Action Arm()
	{
		backswingDirection = BackswingDirectionGet(peakTravel);
		reverseTravel = 0f;
		stopTimer = 0f;
		stateTimer = 0f;
		currentState = State.Armed;
		return Action.Prepare;
	}

	private Action StateArmed(Vector2 _delta, float _deltaTime)
	{
		stateTimer += _deltaTime;
		if (stateTimer >= 1.15f)
		{
			ReadySet();
			return Action.Cancel;
		}
		strokeTravel += _delta;
		float magnitude = strokeTravel.magnitude;
		float num = peakTravel.magnitude;
		if (magnitude > num)
		{
			peakTravel = strokeTravel;
			num = magnitude;
			backswingDirection = BackswingDirectionGet(peakTravel);
		}
		if (magnitude >= num * 0.85f)
		{
			stopTimer = 0f;
		}
		else
		{
			stopTimer += _deltaTime;
		}
		if (throwMode)
		{
			reverseTravel = ((num > 0.0001f) ? Vector2.Dot(peakTravel - strokeTravel, peakTravel / num) : 0f);
			if (stopTimer > 0.45f || reverseTravel < ReturnAngleRequired)
			{
				return Action.None;
			}
			forwardTimer = 0f;
			forwardPeakSpeed = _delta.magnitude / _deltaTime;
			stopTimer = 0f;
			currentState = State.ForwardSwing;
			return Action.None;
		}
		reverseTravel = num - magnitude;
		if (stopTimer > 0.45f)
		{
			return Action.None;
		}
		if (magnitude > num * 0.5f || reverseTravel < ReturnAngleRequired)
		{
			return Action.None;
		}
		return Strike();
	}

	private Action StateForwardSwing(Vector2 _delta, float _deltaTime)
	{
		stateTimer += _deltaTime;
		forwardTimer += _deltaTime;
		strokeTravel += _delta;
		float num = _delta.magnitude / _deltaTime;
		forwardPeakSpeed = Mathf.Max(forwardPeakSpeed, num);
		if (stateTimer >= 1.15f || forwardTimer >= 0.6f)
		{
			return Strike();
		}
		if (num > Mathf.Clamp(forwardPeakSpeed * 0.2f, 20f, 60f))
		{
			stopTimer = 0f;
			return Action.None;
		}
		stopTimer += _deltaTime;
		if (!(stopTimer >= 0.04f))
		{
			return Action.None;
		}
		return Strike();
	}

	private Action Strike()
	{
		currentState = State.Recovery;
		stateTimer = 0.3f;
		return Action.Strike;
	}

	private Vector3 BackswingDirectionGet(Vector2 _travel)
	{
		Vector3 direction = capturedRight * _travel.x + capturedUp * _travel.y;
		if (!DirectionValid(direction))
		{
			return capturedUp;
		}
		return direction.normalized;
	}
}
