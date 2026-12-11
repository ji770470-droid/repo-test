using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class ValuableHorseOnWheels : Trap
{
	public enum State
	{
		Inactive = 0,
		Idle = 1,
		MoveForward = 2
	}

	[Header("Animation")]
	public Transform wheel1;

	public Transform wheel2;

	public Transform wheel3;

	public Transform wheel4;

	private float wheelSpeed = 720f;

	[Header("Movement")]
	public Transform centerTransform;

	private float targetSpeed = 4f;

	private float sidewaysGrip = 0.2f;

	private Vector3 boxSize = new Vector3(0.16f, 0.1f, 0.42f);

	[Header("Colliders")]
	public List<Collider> horseColliders;

	public PhysicsMaterial defaultPhysicMaterial;

	public PhysicsMaterial movingPhysicMaterial;

	private PhysGrabObjectImpactDetector impactDetector;

	private bool stuck;

	private float stuckTime;

	private Vector3 previousPosition;

	private State currentState;

	private bool stateImpulse;

	private float stateTimer;

	private float playerNearTimer;

	public Sound soundMove;

	protected override void Start()
	{
		base.Start();
		impactDetector = GetComponent<PhysGrabObjectImpactDetector>();
		currentState = State.Inactive;
	}

	protected override void Update()
	{
		base.Update();
		soundMove.PlayLoop(currentState == State.MoveForward, 0.8f, 0.8f);
		if (currentState == State.MoveForward)
		{
			Vector3 eulers = new Vector3(wheelSpeed, 0f, 0f) * Time.deltaTime;
			wheel1.Rotate(eulers, Space.Self);
			wheel2.Rotate(eulers, Space.Self);
			wheel3.Rotate(eulers, Space.Self);
			wheel4.Rotate(eulers, Space.Self);
		}
		StateMachine(_fixedUpdate: false);
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (SemiFunc.PerSecond(5f, this))
		{
			if (currentState == State.Inactive)
			{
				return;
			}
			if (impactDetector.inCart || physGrabObject.playerGrabbing.Count > 0)
			{
				UpdateState(State.Idle);
				return;
			}
			bool flag = false;
			Vector3 position = centerTransform.position;
			if (currentState != State.MoveForward && currentState != State.Inactive)
			{
				UpdateState(State.MoveForward);
			}
			Collider[] array = Physics.OverlapBox(position, boxSize / 2f, base.transform.rotation, SemiFunc.LayerMaskGetVisionObstruct());
			for (int i = 0; i < array.Length; i++)
			{
				if (!array[i].GetComponentInParent<ValuableHorseOnWheels>())
				{
					flag = true;
					if (currentState != State.MoveForward && currentState != State.Inactive)
					{
						UpdateState(State.MoveForward);
					}
					break;
				}
			}
			if (!flag)
			{
				UpdateState(State.Idle);
			}
			else
			{
				StuckCheck();
			}
		}
		if (stuck)
		{
			stuckTime += Time.deltaTime;
			if (stuckTime >= 15f)
			{
				UpdateState(State.Inactive);
			}
		}
	}

	public void FixedUpdate()
	{
		StateMachine(_fixedUpdate: true);
	}

	private void StateInactive(bool _fixedUpdate)
	{
		if (!_fixedUpdate && physGrabObject.grabbed)
		{
			UpdateState(State.Idle);
		}
	}

	private void StateIdle(bool _fixedUpdate)
	{
		if (_fixedUpdate || !stateImpulse)
		{
			return;
		}
		foreach (Collider horseCollider in horseColliders)
		{
			if (!(horseCollider == null))
			{
				horseCollider.material = defaultPhysicMaterial;
			}
		}
		stateImpulse = false;
	}

	private void StateMoveForward(bool _fixedUpdate)
	{
		if (!_fixedUpdate)
		{
			return;
		}
		if (stateImpulse)
		{
			stateTimer = 2f;
			foreach (Collider horseCollider in horseColliders)
			{
				if (!(horseCollider == null))
				{
					horseCollider.material = movingPhysicMaterial;
				}
			}
			stateImpulse = false;
		}
		stateTimer -= Time.fixedDeltaTime;
		if (stateTimer <= 0f)
		{
			stateTimer = 2.5f;
			if (Random.Range(0f, 1f) > 0.5f)
			{
				TurnHorse();
			}
		}
		Vector3 linearVelocity = physGrabObject.rb.linearVelocity;
		Vector3 forward = base.transform.forward;
		forward.y = 0f;
		forward.Normalize();
		float num = Vector3.Dot(linearVelocity, forward);
		float num2 = targetSpeed - num;
		physGrabObject.rb.AddForce(forward * num2 * Time.fixedDeltaTime, ForceMode.Impulse);
		Vector3 vector = linearVelocity - Vector3.Project(linearVelocity, forward);
		vector.y = 0f;
		physGrabObject.rb.AddForce(-vector * sidewaysGrip, ForceMode.VelocityChange);
		Vector3 torque = new Vector3(0f, Mathf.Sin(Time.time * 10f) * 0.006f, 0f);
		physGrabObject.rb.AddTorque(torque, ForceMode.Impulse);
		if (playerNearTimer >= 0f)
		{
			playerNearTimer -= Time.deltaTime;
			return;
		}
		playerNearTimer = 1f;
		bool flag = false;
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if (Vector3.Distance(item.transform.position, base.transform.position) < 25f)
			{
				flag = true;
				break;
			}
		}
		if (!flag)
		{
			UpdateState(State.Inactive);
		}
	}

	private void UpdateState(State _state)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && _state != currentState)
		{
			stuck = false;
			stuckTime = 0f;
			currentState = _state;
			stateImpulse = true;
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("UpdateStateRPC", RpcTarget.All, currentState);
			}
			else
			{
				UpdateStateRPC(currentState);
			}
		}
	}

	[PunRPC]
	private void UpdateStateRPC(State _state, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			currentState = _state;
		}
	}

	private void StateMachine(bool _fixedUpdate)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			switch (currentState)
			{
			case State.Inactive:
				StateInactive(_fixedUpdate);
				break;
			case State.Idle:
				StateIdle(_fixedUpdate);
				break;
			case State.MoveForward:
				StateMoveForward(_fixedUpdate);
				break;
			}
		}
	}

	private void TurnHorse()
	{
		Vector3 torque = new Vector3(0f, Random.Range(-1f, 1f) * 0.1f, 0f);
		physGrabObject.rb.AddTorque(torque, ForceMode.Impulse);
	}

	private void StuckCheck()
	{
		if (currentState != State.Inactive && currentState != State.Idle)
		{
			Transform transform = (wheel1 ? wheel1 : base.transform);
			float magnitude = (transform.position - previousPosition).magnitude;
			previousPosition = transform.position;
			if (magnitude >= 0.2f)
			{
				stuck = false;
				stuckTime = 0f;
			}
			else
			{
				stuck = true;
			}
		}
	}
}
