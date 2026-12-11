using Photon.Pun;
using UnityEngine;

public class ValuableDesertBirdCage : MonoBehaviour
{
	public enum State
	{
		Idle = 0,
		Dead = 1
	}

	private State stateCurrent;

	private bool stateImpulse;

	private float stateTimer;

	private PhotonView photonView;

	private PhysGrabObject physGrabObject;

	private float deathTimer;

	private float chirpTimer;

	private float chirpCooldownTimer;

	private float chirpCooldownTime;

	private float enemyNearestDistance;

	private float enemyNearestDistanceMin = 3f;

	private float enemyNearestDistanceMax = 25f;

	public Transform swingTransform;

	public Transform shakeBirdTransform;

	public SpringQuaternionSystem springSwing;

	public SpringQuaternionSystem springBird;

	public SpringQuaternionSystem springBirdHead;

	public SpringQuaternionSystem springBirdBeakBot;

	public SpringQuaternionSystem springBirdBeakTop;

	public SpringQuaternionSystem springBirdTail;

	public SpringQuaternionSystem springBirdWingLeft;

	public SpringQuaternionSystem springBirdWingRight;

	private float poseAnimationMultiplierTimer;

	public ShakeAnimation shakeBirdX;

	public ShakeAnimation shakeBirdY;

	public ShakeAnimation shakeBirdRotation;

	public Sound soundChirp;

	public Sound soundDie;

	public Sound soundRevive;

	private void Awake()
	{
		photonView = GetComponent<PhotonView>();
		physGrabObject = GetComponent<PhysGrabObject>();
		springSwing.Initialize();
		springBird.Initialize();
		springBirdHead.Initialize();
		springBirdBeakBot.Initialize();
		springBirdBeakTop.Initialize();
		springBirdTail.Initialize();
		springBirdWingLeft.Initialize();
		springBirdWingRight.Initialize();
	}

	private void Update()
	{
		StateMachine();
		SpringLogic();
		SwingLogic();
		ShakeLogic();
		PoseAnimationMultiplierLogic();
		EnemyDetectionLogic();
	}

	private void StateIdle()
	{
		if (stateImpulse)
		{
			soundRevive.Play(physGrabObject.centerPoint);
			ShakeImpulse(2f);
			PoseReset();
			deathTimer = 0f;
			chirpTimer = -1f;
			chirpCooldownTimer = 2f;
			stateImpulse = false;
			return;
		}
		if (chirpTimer > 0f)
		{
			springBird.target.localEulerAngles = new Vector3(-10f, 0f, 0f);
			springBirdHead.target.localEulerAngles = new Vector3(-20f, 0f, 0f);
			springBirdWingRight.target.localEulerAngles = new Vector3(0f, 0f, -20f);
			springBirdWingLeft.target.localEulerAngles = new Vector3(0f, 0f, -20f);
			springBirdBeakBot.target.localEulerAngles = new Vector3(20f, 0f, 0f);
			springBirdBeakTop.target.localEulerAngles = new Vector3(-30f, 0f, 0f);
			chirpTimer -= Time.deltaTime;
			if (chirpTimer <= 0f)
			{
				PoseReset();
				chirpTimer = -1f;
			}
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		float num = Mathf.Lerp(0f, 8f, enemyNearestDistance / enemyNearestDistanceMax);
		if (chirpCooldownTimer > 0f)
		{
			if (chirpCooldownTime >= num * 1.5f)
			{
				chirpCooldownTimer = 0f;
			}
			chirpCooldownTimer -= Time.deltaTime;
		}
		if (enemyNearestDistance < enemyNearestDistanceMin)
		{
			deathTimer += Time.deltaTime;
			if (deathTimer > 2f && chirpCooldownTimer <= 0f)
			{
				StateSet(State.Dead);
			}
		}
		if (enemyNearestDistance < enemyNearestDistanceMax && chirpCooldownTimer <= 0f && chirpTimer <= 0f)
		{
			ChirpSet();
			if (deathTimer > 0f)
			{
				chirpCooldownTime = num / 2f;
			}
			else
			{
				chirpCooldownTime = num;
			}
			chirpCooldownTimer = chirpCooldownTime;
		}
	}

	private void StateDead()
	{
		if (stateImpulse)
		{
			stateTimer = 2f;
			ShakeImpulse(2f);
			PoseReset();
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				physGrabObject.impactDetector.BreakMedium(physGrabObject.centerPoint, _forceBreak: true);
			}
			soundDie.Play(physGrabObject.centerPoint);
			springBird.target.localEulerAngles = new Vector3(180f, 0f, 0f);
			springBirdWingRight.target.localEulerAngles = new Vector3(130f, 0f, -30f);
			springBirdWingLeft.target.localEulerAngles = new Vector3(130f, 0f, -30f);
			springBirdBeakBot.target.localEulerAngles = new Vector3(20f, 0f, 0f);
			springBirdBeakTop.target.localEulerAngles = new Vector3(-60f, 0f, 0f);
			stateImpulse = false;
		}
		else
		{
			stateTimer -= Time.deltaTime;
			if (SemiFunc.IsMasterClientOrSingleplayer() && stateTimer <= 0f && enemyNearestDistance > enemyNearestDistanceMin * 2f)
			{
				StateSet(State.Idle);
			}
		}
	}

	private void StateMachine()
	{
		switch (stateCurrent)
		{
		case State.Idle:
			StateIdle();
			break;
		case State.Dead:
			StateDead();
			break;
		}
	}

	private void StateSet(State _state)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && _state != stateCurrent)
		{
			if (GameManager.Multiplayer())
			{
				photonView.RPC("StateSetRPC", RpcTarget.All, _state);
			}
			else
			{
				StateSetRPC(_state);
			}
		}
	}

	private void SpringLogic()
	{
		springSwing.UpdateWorldSpace();
		springBird.UpdateWorldSpace();
		springBirdHead.UpdateWorldSpace();
		springBirdBeakBot.UpdateLocalSpace();
		springBirdBeakTop.UpdateLocalSpace();
		springBirdTail.UpdateWorldSpace();
		springBirdWingLeft.UpdateWorldSpace();
		springBirdWingRight.UpdateWorldSpace();
	}

	private void SwingLogic()
	{
		float num = Vector3.Dot(base.transform.forward, Vector3.up);
		if (stateCurrent == State.Idle)
		{
			swingTransform.localEulerAngles = new Vector3(num * 30f, 0f, 0f);
		}
		else
		{
			swingTransform.localEulerAngles = new Vector3(num * 15f, 0f, 0f);
		}
	}

	private void ShakeImpulse(float _multiplier)
	{
		shakeBirdX.Set(0.02f * _multiplier, 0.0025f * _multiplier);
		shakeBirdY.Set(0.02f * _multiplier, 0.0025f * _multiplier);
		shakeBirdRotation.Set(1f * _multiplier, 0.3f * _multiplier);
	}

	private void ShakeLogic()
	{
		shakeBirdX.UpdateShake();
		shakeBirdY.UpdateShake();
		shakeBirdRotation.UpdateShake();
		shakeBirdTransform.localPosition = new Vector2(shakeBirdX.Get(), shakeBirdY.Get());
		shakeBirdTransform.localRotation = Quaternion.Euler(shakeBirdRotation.Get(), 0f, 0f);
	}

	private void PoseReset()
	{
		springSwing.target.localRotation = Quaternion.identity;
		springBird.target.localRotation = Quaternion.identity;
		springBirdHead.target.localRotation = Quaternion.identity;
		springBirdBeakBot.target.localRotation = Quaternion.identity;
		springBirdBeakTop.target.localRotation = Quaternion.identity;
		springBirdTail.target.localRotation = Quaternion.identity;
		springBirdWingLeft.target.localRotation = Quaternion.identity;
		springBirdWingRight.target.localRotation = Quaternion.identity;
	}

	private void PoseAnimationMultiplier(float _multiplier, float _time)
	{
		poseAnimationMultiplierTimer = _time;
		springSwing.spring.speed = springSwing.speedDefault * _multiplier;
		springBird.spring.speed = springBird.speedDefault * _multiplier;
		springBirdHead.spring.speed = springBirdHead.speedDefault * _multiplier;
		springBirdBeakBot.spring.speed = springBirdBeakBot.speedDefault * _multiplier;
		springBirdBeakTop.spring.speed = springBirdBeakTop.speedDefault * _multiplier;
		springBirdTail.spring.speed = springBirdTail.speedDefault * _multiplier;
		springBirdWingLeft.spring.speed = springBirdWingLeft.speedDefault * _multiplier;
		springBirdWingRight.spring.speed = springBirdWingRight.speedDefault * _multiplier;
	}

	private void PoseAnimationMultiplierLogic()
	{
		if (poseAnimationMultiplierTimer > 0f)
		{
			poseAnimationMultiplierTimer -= Time.deltaTime;
			if (poseAnimationMultiplierTimer <= 0f)
			{
				PoseAnimationMultiplier(1f, 0f);
			}
		}
	}

	private void ChirpSet()
	{
		if (GameManager.Multiplayer())
		{
			photonView.RPC("ChirpRPC", RpcTarget.All);
		}
		else
		{
			ChirpRPC();
		}
	}

	private void EnemyDetectionLogic()
	{
		if (!SemiFunc.PerSecond(3f, this))
		{
			return;
		}
		enemyNearestDistance = 999f;
		if (SemiFunc.PlayerNearestDistance(physGrabObject.centerPoint) < enemyNearestDistanceMax + 5f)
		{
			Enemy enemy = SemiFunc.EnemyGetNearest(physGrabObject.centerPoint, enemyNearestDistanceMax + 5f, _raycast: false);
			if ((bool)enemy)
			{
				enemyNearestDistance = Vector3.Distance(physGrabObject.centerPoint, enemy.CenterTransform.position);
			}
		}
	}

	[PunRPC]
	private void StateSetRPC(State _state, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			stateCurrent = _state;
			stateImpulse = true;
			stateTimer = 0f;
			StateMachine();
		}
	}

	[PunRPC]
	private void ChirpRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			soundChirp.Play(physGrabObject.centerPoint);
			ShakeImpulse(1f);
			PoseAnimationMultiplier(2f, 0.5f);
			chirpTimer = 0.25f;
		}
	}
}
