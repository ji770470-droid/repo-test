using UnityEngine;

public class ValuableRattleSnake : MonoBehaviour
{
	public Transform spring1Transform;

	public Transform spring1Target;

	public Transform spring2Transform;

	public Transform spring2Target;

	public Transform spring3Transform;

	public Transform spring3Target;

	public SpringQuaternion spring1;

	public SpringQuaternion spring2;

	public SpringQuaternion spring3;

	public Sound soundRattle;

	public Sound soundRattleShort;

	private PhysGrabObject physGrabObject;

	private Vector3 previousVelocity;

	private Vector3 lastRattlePosition;

	private Vector3 currentVelocity;

	private float distanceTraveled;

	private float currentSpeed;

	private float previousSpeed;

	private float accelerationMagnitude;

	private float directionChangeThreshold = 0.1f;

	private float minimumVelocityMagnitude = 1.5f;

	private float shortRattleDistanceThreshold = 1f;

	private float minDistanceThreshold = 0.5f;

	private float minimumAccelerationMagnitude = 2f;

	private void Start()
	{
		physGrabObject = GetComponent<PhysGrabObject>();
		previousVelocity = Vector3.zero;
		lastRattlePosition = base.transform.position;
	}

	private void Update()
	{
		spring1Transform.rotation = SemiFunc.SpringQuaternionGet(spring1, spring1Target.rotation);
		spring2Transform.rotation = SemiFunc.SpringQuaternionGet(spring2, spring2Target.rotation);
		spring3Transform.rotation = SemiFunc.SpringQuaternionGet(spring3, spring3Target.rotation);
		if (physGrabObject.playerGrabbing.Count == 0)
		{
			return;
		}
		currentVelocity = physGrabObject.rbVelocity;
		currentSpeed = currentVelocity.magnitude;
		previousSpeed = previousVelocity.magnitude;
		accelerationMagnitude = ((currentVelocity - previousVelocity) / Time.deltaTime).magnitude;
		if (currentSpeed > minimumVelocityMagnitude && previousSpeed > minimumVelocityMagnitude)
		{
			if (Vector3.Dot(currentVelocity.normalized, previousVelocity.normalized) < directionChangeThreshold)
			{
				TryPlayRattleSound();
			}
		}
		else if (currentSpeed > minimumVelocityMagnitude != previousSpeed > minimumVelocityMagnitude && accelerationMagnitude >= minimumAccelerationMagnitude)
		{
			TryPlayRattleSound();
		}
		previousVelocity = currentVelocity;
	}

	private void TryPlayRattleSound()
	{
		distanceTraveled = Vector3.Distance(base.transform.position, lastRattlePosition);
		if (distanceTraveled >= minDistanceThreshold)
		{
			((distanceTraveled < shortRattleDistanceThreshold) ? soundRattleShort : soundRattle).Play(base.transform.position);
		}
		lastRattlePosition = base.transform.position;
	}
}
