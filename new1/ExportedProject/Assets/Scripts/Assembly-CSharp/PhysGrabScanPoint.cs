using UnityEngine;

public static class PhysGrabScanPoint
{
	public static Vector3 Get(Collider _collider, float _progress, bool _useBoundsFallback = false)
	{
		Vector3 vector = Vector3.zero;
		Vector3 vector2 = Vector3.zero;
		if (_collider is BoxCollider boxCollider)
		{
			vector = boxCollider.center;
			vector2 = boxCollider.size;
		}
		else if (_collider is SphereCollider sphereCollider)
		{
			vector = sphereCollider.center;
			vector2 = Vector3.one * (sphereCollider.radius * 2f);
		}
		else if (_collider is CapsuleCollider capsuleCollider)
		{
			vector = capsuleCollider.center;
			float num = Mathf.Max(capsuleCollider.height, capsuleCollider.radius * 2f);
			float num2 = capsuleCollider.radius * 2f;
			vector2 = ((capsuleCollider.direction == 0) ? new Vector3(num, num2, num2) : ((capsuleCollider.direction != 1) ? new Vector3(num2, num2, num) : new Vector3(num2, num, num2)));
		}
		if (_useBoundsFallback && vector2 == Vector3.zero)
		{
			Bounds bounds = _collider.bounds;
			float y = Mathf.Lerp(bounds.max.y, bounds.min.y, Mathf.PingPong(_progress * 2f, 1f));
			return _collider.ClosestPoint(new Vector3(bounds.center.x, y, bounds.center.z));
		}
		Vector3 lossyScale = _collider.transform.lossyScale;
		Vector3 vector3 = new Vector3(vector2.x * Mathf.Abs(lossyScale.x), vector2.y * Mathf.Abs(lossyScale.y), vector2.z * Mathf.Abs(lossyScale.z));
		Vector3 vector4;
		float num3;
		if (vector3.x >= vector3.y && vector3.x >= vector3.z)
		{
			vector4 = Vector3.right;
			num3 = vector2.x;
		}
		else if (vector3.y >= vector3.z)
		{
			vector4 = Vector3.up;
			num3 = vector2.y;
		}
		else
		{
			vector4 = Vector3.forward;
			num3 = vector2.z;
		}
		float t = Mathf.PingPong(_progress * 2f, 1f);
		float num4 = Mathf.Lerp((0f - num3) * 0.5f, num3 * 0.5f, t);
		return _collider.transform.TransformPoint(vector + vector4 * num4);
	}
}
