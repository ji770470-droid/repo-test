using System;
using UnityEngine;

internal static class SemiTentacleCrackPath
{
	internal static Vector3 TipPosition(Vector3 _start, Vector3 _control, Vector3 _end, float _progress)
	{
		float num = Mathf.Clamp01(_progress);
		return SemiFunc.CalculateBezierPoint(num * num, _start, _control, _end);
	}

	internal static float LoopRadius(float _distance, float _progress)
	{
		if (_progress <= 0f || _progress >= 1f)
		{
			return 0f;
		}
		float num = Mathf.Clamp(_distance * 0.11f, 0.15f, 0.75f);
		float num2 = Mathf.Sin(_progress * MathF.PI);
		float num3 = num * num2;
		float num4 = 1f - _progress * 0.35f;
		return num3 * num4;
	}

	internal static Vector3 LoopOffset(Vector3 _forward, Vector3 _axis, float _distance, float _progress, float _along)
	{
		if (_along <= 0f || _along >= 1f)
		{
			return Vector3.zero;
		}
		float num = Mathf.Lerp(0.18f, 1.15f, _progress * _progress);
		float num2 = Mathf.Lerp(0.45f, 0.16f, _progress);
		float num3 = (_along - num) / num2;
		if (num3 <= -1f || num3 >= 1f)
		{
			return Vector3.zero;
		}
		float f = (num3 + 1f) * MathF.PI;
		float num4 = LoopRadius(_distance, _progress) * Mathf.Sin(_along * MathF.PI);
		Vector3 vector = _axis * (1f - Mathf.Cos(f));
		Vector3 vector2 = _forward * Mathf.Sin(f);
		return (vector - vector2) * num4;
	}
}
