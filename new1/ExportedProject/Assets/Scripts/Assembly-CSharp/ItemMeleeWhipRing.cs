using UnityEngine;

public class ItemMeleeWhipRing : MonoBehaviour
{
	public Transform ring;

	public Transform brokenRing;

	public FakeVelocities fakeVelocities;

	public Vector3 angleLimits = new Vector3(90f, 12f, 8f);

	public float pendulumLength = 0.025f;

	public float damping = 4.5f;

	public float sidewaysSpring = 180f;

	[Range(0f, 0.9f)]
	public float bounce = 0.55f;

	public float movementStrength = 0.6f;

	private Quaternion ringRotation;

	private Quaternion brokenRingRotation;

	private Vector3 angles;

	private Vector3 angularVelocity;

	private Vector3 previousVelocity;

	private Vector3 previousAngularVelocity;

	private Vector3 previousPosition;

	private Quaternion previousRotation;

	private float motionSuppressTimer;

	private void Awake()
	{
		ringRotation = ring.localRotation;
		brokenRingRotation = brokenRing.localRotation;
	}

	private void OnEnable()
	{
		MotionReset();
	}

	private void LateUpdate()
	{
		MotionTick(Time.deltaTime);
		VisualTick();
	}

	private void OnDisable()
	{
		MotionReset();
		VisualTick();
	}

	private void MotionReset()
	{
		angles = Vector3.zero;
		angularVelocity = Vector3.zero;
		previousVelocity = Vector3.zero;
		previousAngularVelocity = Vector3.zero;
		previousPosition = base.transform.position;
		previousRotation = base.transform.rotation;
		motionSuppressTimer = 0.12f;
	}

	private void MotionTick(float time)
	{
		if (time <= 0f)
		{
			return;
		}
		if (time > 0.25f || (base.transform.position - previousPosition).sqrMagnitude > 4f || Quaternion.Angle(previousRotation, base.transform.rotation) > 120f)
		{
			MotionReset();
			return;
		}
		previousPosition = base.transform.position;
		previousRotation = base.transform.rotation;
		Transform trackedTransform = fakeVelocities.trackedTransform;
		Vector3 vector = fakeVelocities.velocity + Vector3.Cross(fakeVelocities.angularVelocity, ring.position - trackedTransform.position);
		Vector3 vector2 = fakeVelocities.angularVelocity;
		Quaternion quaternion = Quaternion.Inverse(ring.parent.rotation * ringRotation);
		Vector3 vector3 = quaternion * (vector - previousVelocity);
		Vector3 vector4 = quaternion * (vector2 - previousAngularVelocity);
		previousVelocity = vector;
		previousAngularVelocity = vector2;
		if (motionSuppressTimer > 0f)
		{
			motionSuppressTimer = Mathf.Max(0f, motionSuppressTimer - time);
			return;
		}
		float num = Mathf.Max(0.005f, pendulumLength);
		Vector3 vector5 = Vector3.Cross(Quaternion.Euler(angles) * Vector3.down, -vector3) * (movementStrength / num) - vector4;
		angularVelocity += vector5 * 57.29578f;
		angularVelocity = Vector3.ClampMagnitude(angularVelocity, 2400f);
		Vector3 rhs = quaternion * Physics.gravity;
		int num2 = Mathf.CeilToInt(time * 120f);
		float num3 = time / (float)num2;
		for (int i = 0; i < num2; i++)
		{
			Vector3 vector6 = Vector3.Cross(Quaternion.Euler(angles) * Vector3.down, rhs) * (57.29578f / num);
			vector6.y -= angles.y * sidewaysSpring;
			vector6.z -= angles.z * sidewaysSpring;
			angularVelocity += vector6 * num3;
			angularVelocity *= Mathf.Exp((0f - damping) * num3);
			angles += angularVelocity * num3;
			LimitAxis(ref angles.x, ref angularVelocity.x, angleLimits.x, vector6.x * num3);
			LimitAxis(ref angles.y, ref angularVelocity.y, angleLimits.y, vector6.y * num3);
			LimitAxis(ref angles.z, ref angularVelocity.z, angleLimits.z, vector6.z * num3);
		}
	}

	private void LimitAxis(ref float angle, ref float velocity, float limit, float stepVelocity)
	{
		limit = Mathf.Max(0f, limit);
		float num = 0f;
		if (angle > limit)
		{
			angle = limit;
			if (velocity > 0f)
			{
				num = velocity;
			}
		}
		else if (angle < 0f - limit)
		{
			angle = 0f - limit;
			if (velocity < 0f)
			{
				num = 0f - velocity;
			}
		}
		if (!(num <= 0f))
		{
			if (num <= Mathf.Max(20f, Mathf.Abs(stepVelocity) * 1.5f))
			{
				velocity = 0f;
			}
			else
			{
				velocity *= 0f - bounce;
			}
		}
	}

	private void VisualTick()
	{
		Quaternion quaternion = Quaternion.Euler(angles);
		ring.localRotation = ringRotation * quaternion;
		brokenRing.localRotation = brokenRingRotation * quaternion;
	}
}
