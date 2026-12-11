using UnityEngine;

public class CosmeticCustomSpring : MonoBehaviour
{
	public enum Type
	{
		FootRight = 0,
		FootLeft = 1
	}

	public enum ImpulseDirection
	{
		Up = 0,
		Down = 1,
		Left = 2,
		Right = 3,
		Forward = 4,
		Backward = 5
	}

	public Type type;

	internal PlayerCosmetics playerCosmetics;

	[Space]
	public SpringQuaternionSystem springSystem;

	[Space]
	public ImpulseDirection impulseDirection = ImpulseDirection.Right;

	public float impulseMultiplier = 1f;

	public bool worldSpace;

	private void Update()
	{
		if (worldSpace)
		{
			springSystem.UpdateWorldSpace();
		}
		else
		{
			springSystem.UpdateLocalSpace();
		}
	}

	public void Impulse(float _force)
	{
		_force *= impulseMultiplier;
		if (!worldSpace)
		{
			switch (impulseDirection)
			{
			case ImpulseDirection.Up:
				springSystem.spring.springVelocity += Vector3.up * _force;
				break;
			case ImpulseDirection.Down:
				springSystem.spring.springVelocity += Vector3.down * _force;
				break;
			case ImpulseDirection.Right:
				springSystem.spring.springVelocity += -Vector3.right * _force;
				break;
			case ImpulseDirection.Left:
				springSystem.spring.springVelocity += -Vector3.left * _force;
				break;
			case ImpulseDirection.Forward:
				springSystem.spring.springVelocity += -Vector3.forward * _force;
				break;
			case ImpulseDirection.Backward:
				springSystem.spring.springVelocity += -Vector3.back * _force;
				break;
			}
		}
		else
		{
			switch (impulseDirection)
			{
			case ImpulseDirection.Up:
				springSystem.spring.springVelocity += springSystem.target.up * _force;
				break;
			case ImpulseDirection.Down:
				springSystem.spring.springVelocity += -springSystem.target.up * _force;
				break;
			case ImpulseDirection.Right:
				springSystem.spring.springVelocity += springSystem.target.right * _force;
				break;
			case ImpulseDirection.Left:
				springSystem.spring.springVelocity += -springSystem.target.right * _force;
				break;
			case ImpulseDirection.Forward:
				springSystem.spring.springVelocity += springSystem.target.forward * _force;
				break;
			case ImpulseDirection.Backward:
				springSystem.spring.springVelocity += -springSystem.target.forward * _force;
				break;
			}
		}
	}
}
