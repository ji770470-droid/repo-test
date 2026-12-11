using UnityEngine;

public class PlayerCollisionController : MonoBehaviour
{
	public Transform FollowTarget;

	public Vector3 Offset;

	public PlayerCollisionGrounded CollisionGrounded;

	[Space]
	public float GroundedDisableTimer;

	public bool Grounded;

	internal float fallDistance;

	private float fallLastY;

	private float fallDisableTimer;

	private float tumbleVelocityTime;

	private float fallLoopPitch;

	private float fallLoopStopTimer;

	private float fallLoopDisableTimer;

	private float volume;

	public Sound soundFallLoop;

	private void Update()
	{
		if (!LevelGenerator.Instance.Generated)
		{
			return;
		}
		if (GroundedDisableTimer > 0f)
		{
			GroundedDisableTimer -= Time.deltaTime;
		}
		base.transform.position = FollowTarget.position + Offset;
		base.transform.rotation = FollowTarget.rotation;
		if (PlayerController.instance.playerAvatarScript.fallDamageResetState || SemiFunc.MenuLevel())
		{
			ResetFalling();
		}
		bool flag = fallDisableTimer > 0f;
		if (fallDisableTimer > 0f)
		{
			fallDisableTimer -= Time.deltaTime;
		}
		PlayerTumble tumble = PlayerController.instance.playerAvatarScript.tumble;
		if ((bool)tumble && !Grounded && !flag && (!tumble.isTumbling || (float)tumble.physGrabObject.playerGrabbing.Count <= 0f))
		{
			if (GameDirector.instance.currentState == GameDirector.gameState.Main && fallLastY - base.transform.position.y > 0f)
			{
				fallDistance += Mathf.Abs(base.transform.position.y - fallLastY);
			}
			fallLastY = base.transform.position.y;
			if (PlayerController.instance.featherTimer > 0f || PlayerController.instance.antiGravityTimer > 0f)
			{
				fallDistance = 0f;
			}
		}
		else
		{
			fallLastY = base.transform.position.y;
			fallDistance = 0f;
		}
		if (LevelGenerator.Instance.Generated)
		{
			PlayerController.instance.playerAvatarScript.isGrounded = Grounded;
		}
		if (fallLoopDisableTimer > 0f)
		{
			fallLoopDisableTimer -= Time.deltaTime;
		}
		float num = 0f;
		bool flag2 = false;
		if ((bool)tumble && tumble.isTumbling && fallLoopDisableTimer <= 0f)
		{
			if (tumble.physGrabObject.rbVelocity.magnitude > 6f)
			{
				tumbleVelocityTime += Time.deltaTime;
				if (tumbleVelocityTime > 0.5f || tumble.physGrabObject.rbVelocity.magnitude > 8f)
				{
					if (tumble.physGrabObject.rbVelocity.magnitude > 15f)
					{
						fallLoopStopTimer = 0f;
					}
					flag2 = true;
				}
			}
			else
			{
				tumbleVelocityTime = 0f;
			}
			num = Mathf.Clamp(tumble.physGrabObject.rbVelocity.magnitude / 20f, 0.8f, 1.25f);
		}
		fallLoopPitch = Mathf.Lerp(fallLoopPitch, num, 10f * Time.deltaTime);
		if (fallLoopStopTimer > 0f)
		{
			volume = 0f;
			fallLoopStopTimer -= Time.deltaTime;
			soundFallLoop.PlayLoop(playing: false, 2f, 20f, fallLoopPitch);
			return;
		}
		if (!flag2)
		{
			volume = 0f;
		}
		else
		{
			volume = Mathf.Lerp(volume, 1f, 0.75f * Time.deltaTime);
		}
		soundFallLoop.PlayLoop(flag2, 5f, 5f, fallLoopPitch);
		soundFallLoop.LoopVolume = volume;
	}

	public void StopFallLoop()
	{
		fallLoopStopTimer = 1f;
	}

	public void OverrideDisableFallLoop(float _time)
	{
		if (_time > fallLoopDisableTimer)
		{
			fallLoopDisableTimer = _time;
		}
	}

	public void OverrideDisableFalling()
	{
		fallDisableTimer = 0.1f;
	}

	public void ResetFalling()
	{
		StopFallLoop();
		fallDistance = 0f;
	}
}
