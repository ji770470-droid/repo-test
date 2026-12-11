using UnityEngine;

internal sealed class ItemMeleeWhipFlingGesture
{
	private enum State
	{
		Aligning = 0,
		Ready = 1,
		Returning = 2,
		Sweeping = 3,
		Recovery = 4
	}

	private const float AimAngle = 75f;

	private const float AimPaddingAngle = 10f;

	private const float AimRestSpeed = 25f;

	private const float StartSpeed = 140f;

	private const float StrokeAngle = 24f;

	private const float StrokeTime = 0.3f;

	private const float MouseThresholdMultiplier = 0.8f;

	private State currentState;

	private Vector3 previousRight;

	private Vector3 previousUp;

	private Vector3 capturedRight;

	private Vector3 capturedUp;

	private Vector3 direction;

	private Vector3 bend;

	private Vector2 travel;

	private Vector2 previousReturnDelta;

	private float strokeTravelAngle;

	private float peakSpeed;

	private float stateTimer;

	private float quietTimer;

	private bool previousGamepad;

	internal bool Prepared => currentState == State.Sweeping;

	internal bool Ready
	{
		get
		{
			if (currentState != State.Ready)
			{
				return currentState == State.Returning;
			}
			return true;
		}
	}

	internal void Reset()
	{
		currentState = State.Aligning;
		previousRight = Vector3.zero;
		previousUp = Vector3.zero;
		stateTimer = 0f;
		quietTimer = 0f;
		travel = Vector2.zero;
		strokeTravelAngle = 0f;
		peakSpeed = 0f;
	}

	internal ItemMeleeWhipGesture.Action Tick(Vector3 _aim, Vector3 _right, Vector3 _up, Vector2 _input, bool _gamepad, Vector3 _targetDirection, float _deltaTime, out Vector3 _direction, out Vector3 _bend, out float _power)
	{
		_direction = direction;
		_bend = bend;
		_power = 0f;
		if (!ItemMeleeWhipGesture.DirectionValid(_aim) || !ItemMeleeWhipGesture.DirectionValid(_right) || !ItemMeleeWhipGesture.DirectionValid(_up) || !ItemMeleeWhipGesture.DirectionValid(_targetDirection) || (_gamepad && !float.IsFinite(_input.sqrMagnitude)) || !float.IsFinite(_deltaTime) || _deltaTime <= 0f || _deltaTime > 0.1f)
		{
			return Cancel();
		}
		Vector3 vector = (ItemMeleeWhipGesture.DirectionValid(previousRight) ? previousRight : _right.normalized);
		Vector3 vector2 = (ItemMeleeWhipGesture.DirectionValid(previousUp) ? previousUp : _up.normalized);
		previousRight = _right.normalized;
		previousUp = _up.normalized;
		if (currentState == State.Recovery)
		{
			stateTimer = Mathf.Max(0f, stateTimer - _deltaTime);
			if (stateTimer <= 0f)
			{
				Reset();
			}
			return ItemMeleeWhipGesture.Action.None;
		}
		if (Prepared && _gamepad != previousGamepad)
		{
			return Cancel();
		}
		Vector2 vector3 = (_gamepad ? ItemMeleeWhipGesture.AngularDeltaGet(_input, _gamepad: true, _deltaTime) : AimDeltaGet(_aim.normalized, vector, vector2));
		float num = vector3.magnitude / _deltaTime;
		if (_gamepad ? (vector3.magnitude > 75f) : (vector3.magnitude >= 179f))
		{
			return Cancel();
		}
		_targetDirection.Normalize();
		if (currentState == State.Aligning)
		{
			if (Vector3.Angle(_aim, _targetDirection) > 75f)
			{
				return ItemMeleeWhipGesture.Action.None;
			}
			currentState = State.Ready;
		}
		float num2 = 140f * (_gamepad ? 1f : 0.8f);
		ItemMeleeWhipGesture.Action result;
		if (Ready)
		{
			if (Vector3.Angle(Vector3.Cross(vector, vector2), _targetDirection) > 75f)
			{
				currentState = State.Aligning;
				if (Vector3.Angle(_aim, _targetDirection) <= 75f)
				{
					ReturnStart(vector3);
				}
				return ItemMeleeWhipGesture.Action.None;
			}
			if (currentState == State.Returning && num > 25f && Vector2.Dot(vector3, previousReturnDelta) > 0f)
			{
				previousReturnDelta = vector3;
				return ItemMeleeWhipGesture.Action.None;
			}
			currentState = State.Ready;
			if (num < num2)
			{
				return ItemMeleeWhipGesture.Action.None;
			}
			if (Vector3.Dot((vector * vector3.x + vector2 * vector3.y).normalized, _targetDirection) > Mathf.Sin(0.17453292f))
			{
				ReturnStart(vector3);
				return ItemMeleeWhipGesture.Action.None;
			}
			result = SweepStart(vector, vector2, vector3, num, _gamepad, _deltaTime, out _power);
		}
		else
		{
			if (Vector2.Dot(vector3, travel) < 0f && num >= num2)
			{
				ReturnStart(vector3);
				return ItemMeleeWhipGesture.Action.Cancel;
			}
			stateTimer += _deltaTime;
			quietTimer = ((num < num2) ? (quietTimer + _deltaTime) : 0f);
			if (stateTimer > 0.3f || quietTimer > 0.08f)
			{
				return Cancel();
			}
			result = SweepTick(vector3, num, out _power);
		}
		_direction = direction;
		_bend = bend;
		return result;
	}

	internal static Vector2 AimDeltaGet(Vector3 _aim, Vector3 _right, Vector3 _up)
	{
		Vector3 rhs = Vector3.Cross(_right, _up);
		Vector2 vector = new Vector2(Vector3.Dot(_aim, _right), Vector3.Dot(_aim, _up));
		float num = Mathf.Atan2(vector.magnitude, Vector3.Dot(_aim, rhs)) * 57.29578f;
		return ((vector.sqrMagnitude > 0f) ? vector.normalized : Vector2.right) * num;
	}

	private void ReturnStart(Vector2 _delta)
	{
		currentState = State.Returning;
		previousReturnDelta = _delta;
	}

	private ItemMeleeWhipGesture.Action SweepStart(Vector3 _right, Vector3 _up, Vector2 _delta, float _speed, bool _gamepad, float _deltaTime, out float _power)
	{
		_power = 0f;
		capturedRight = _right;
		capturedUp = _up;
		previousGamepad = _gamepad;
		travel = _delta;
		strokeTravelAngle = _delta.magnitude;
		peakSpeed = _speed;
		stateTimer = _deltaTime;
		quietTimer = 0f;
		currentState = State.Sweeping;
		bend = (capturedRight * _delta.x + capturedUp * _delta.y).normalized;
		direction = bend;
		float num = 24f * (_gamepad ? 1f : 0.8f);
		if (!(travel.magnitude >= num))
		{
			return ItemMeleeWhipGesture.Action.Prepare;
		}
		return Strike(bend, bend, _speed, out _power);
	}

	private ItemMeleeWhipGesture.Action SweepTick(Vector2 _delta, float _speed, out float _power)
	{
		_power = 0f;
		float num = (previousGamepad ? 1f : 0.8f);
		float num2 = 140f * num;
		travel += _delta;
		strokeTravelAngle += _delta.magnitude;
		peakSpeed = Mathf.Max(peakSpeed, _speed);
		if (travel.magnitude < strokeTravelAngle * 0.85f)
		{
			return Cancel();
		}
		if (travel.magnitude < 24f * num || _speed < num2)
		{
			return ItemMeleeWhipGesture.Action.None;
		}
		Vector3 normalized = (capturedRight * travel.x + capturedUp * travel.y).normalized;
		float speed = (previousGamepad ? peakSpeed : (strokeTravelAngle / stateTimer));
		return Strike(normalized, normalized, speed, out _power);
	}

	private ItemMeleeWhipGesture.Action Strike(Vector3 _direction, Vector3 _bend, float _speed, out float _power)
	{
		direction = _direction;
		bend = _bend;
		_power = Mathf.Lerp(0.4f, 1f, Mathf.InverseLerp(90f, 180f, _speed));
		currentState = State.Recovery;
		stateTimer = 0.3f;
		return ItemMeleeWhipGesture.Action.Strike;
	}

	private ItemMeleeWhipGesture.Action Cancel()
	{
		bool prepared = Prepared;
		Reset();
		if (!prepared)
		{
			return ItemMeleeWhipGesture.Action.None;
		}
		return ItemMeleeWhipGesture.Action.Cancel;
	}
}
