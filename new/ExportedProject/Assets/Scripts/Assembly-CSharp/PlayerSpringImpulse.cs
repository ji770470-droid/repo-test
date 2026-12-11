using UnityEngine;

public class PlayerSpringImpulse : MonoBehaviour
{
	public SpringQuaternion spring;

	public Vector3 defaultDirection = new Vector3(1f, 0f, 0f);

	public float defaultForce = 2f;

	private bool impulsed;

	private void Update()
	{
		base.transform.localRotation = SemiFunc.SpringQuaternionGet(spring, Quaternion.identity);
		impulsed = false;
	}

	public void Impulse(bool _inverted, float _force = 0f, Vector3 _direction = default(Vector3))
	{
		if (!impulsed)
		{
			_force = ((_force != 0f) ? (_force * defaultForce) : defaultForce);
			if (_direction == default(Vector3))
			{
				_direction = defaultDirection;
			}
			if (_inverted)
			{
				_force *= -1f;
			}
			spring.springVelocity = _direction * _force;
			impulsed = true;
		}
	}
}
