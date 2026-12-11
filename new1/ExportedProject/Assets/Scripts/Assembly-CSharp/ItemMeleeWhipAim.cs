using UnityEngine;

internal static class ItemMeleeWhipAim
{
	internal static float Score(Vector3 _offset, Vector3 _direction, float _reach, float _angle, float _radius)
	{
		float magnitude = _offset.magnitude;
		float num = Vector3.Dot(_offset, _direction);
		if (num <= 0.2f || magnitude > _reach || _angle <= 0f || _radius <= 0f)
		{
			return float.PositiveInfinity;
		}
		float magnitude2 = (_offset - _direction * num).magnitude;
		float num2 = Mathf.Atan2(magnitude2, num) * 57.29578f;
		if (num2 > _angle || magnitude2 > _radius)
		{
			return float.PositiveInfinity;
		}
		return num2 / _angle + magnitude / _reach * 0.1f;
	}

	internal static Vector3 LaunchDirection(Vector3 _delta, float _speed, float _gravity)
	{
		Vector3 normalized = _delta.normalized;
		Vector3 vector = new Vector3(_delta.x, 0f, _delta.z);
		float magnitude = vector.magnitude;
		if (_gravity <= 0f || _speed <= 0.01f || magnitude <= 0.05f)
		{
			return normalized;
		}
		float num = _speed * _speed;
		float num2 = num * num - _gravity * (_gravity * magnitude * magnitude + 2f * _delta.y * num);
		if (num2 < 0f)
		{
			return normalized;
		}
		float f = Mathf.Atan((num - Mathf.Sqrt(num2)) / (_gravity * magnitude));
		return (vector / magnitude * Mathf.Cos(f) + Vector3.up * Mathf.Sin(f)).normalized;
	}
}
