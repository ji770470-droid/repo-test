using System;
using UnityEngine;

public class FakeVelocities : MonoBehaviour
{
	public Transform trackedTransform;

	public Vector3 velocity;

	public Vector3 angularVelocity;

	private Quaternion _lastRotation;

	private Vector3 _lastPosition;

	private float _lastVelocityTime;

	private float _lastAngularVelocityTime;

	private void Start()
	{
		ResetVelocity();
	}

	internal void ResetVelocity()
	{
		velocity = Vector3.zero;
		angularVelocity = Vector3.zero;
		if (trackedTransform == null)
		{
			trackedTransform = base.transform;
		}
		_lastRotation = trackedTransform.rotation;
		_lastPosition = trackedTransform.position;
		_lastVelocityTime = Time.time;
		_lastAngularVelocityTime = Time.time;
	}

	private void Update()
	{
		UpdateVelocity();
		UpdateAngularVelocity();
	}

	private void UpdateVelocity()
	{
		if (SemiFunc.PerSecond(30f, this))
		{
			Vector3 position = trackedTransform.position;
			Vector3 vector = position - _lastPosition;
			float num = Time.time - _lastVelocityTime;
			if (num > 0.001f)
			{
				velocity = vector / num;
			}
			_lastPosition = position;
			_lastVelocityTime = Time.time;
		}
	}

	private void UpdateAngularVelocity()
	{
		if (SemiFunc.PerSecond(30f, this))
		{
			Quaternion rotation = trackedTransform.rotation;
			Quaternion quaternion = rotation * Quaternion.Inverse(_lastRotation);
			float num = Time.time - _lastAngularVelocityTime;
			quaternion.ToAngleAxis(out var angle, out var axis);
			if (angle > 180f)
			{
				angle -= 360f;
			}
			if (num > 0.001f)
			{
				angularVelocity = axis * (angle * (MathF.PI / 180f)) / num;
			}
			_lastRotation = rotation;
			_lastAngularVelocityTime = Time.time;
		}
	}
}
