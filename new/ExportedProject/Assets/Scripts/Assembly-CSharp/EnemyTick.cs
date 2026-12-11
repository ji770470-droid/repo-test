using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using UnityEngine.AI;

public class EnemyTick : MonoBehaviour
{
	public enum State
	{
		Spawn = 0,
		Idle = 1,
		Roam = 2,
		Investigate = 3,
		Notice = 4,
		Tumble = 5,
		Bite = 6,
		TumbleEnd = 7,
		MoveBackToNavmesh = 8,
		RunAway = 9,
		RunAwayIdle = 10,
		Leave = 11,
		Stun = 12,
		Despawn = 13,
		RideVehicle = 14
	}

	public Enemy enemy;

	private PlayerAvatar playerTarget;

	private PlayerAvatar networkTargetPending;

	private int networkTargetSentViewID;

	private Transform lastSeenGrabbedObject;

	private PhotonView photonView;

	public EnemyTickAnim anim;

	public GameObject healAura;

	[Header("State stuff")]
	public State currentState;

	private bool stateImpulse;

	public float stateTimer;

	private float stateTicker;

	private Vector3 targetPosition;

	private Vector3 agentDestination;

	private Vector3 backToNavmeshPosition;

	[Space]
	private Quaternion rotationTarget;

	public SpringQuaternion rotationSpring;

	[Space]
	public GrabForce grabForceZero;

	public GrabForce grabForceUngrabbable;

	public GameObject forceGrabPoint;

	private float suckTimer;

	private bool instantSuck = true;

	private float suckFrequency = 1f;

	private int healthPerSuck = 10;

	private int stolenHealth;

	[Space]
	[Header("Vehicle ride")]
	public float rideTimeMin = 15f;

	public float rideTimeMax = 120f;

	public float rideStuckAreaRadius = 3f;

	public float rideStuckAreaTimeMin = 3f;

	public float rideStuckAreaTimeMax = 5f;

	public float rideStuckAreaReverseTimeMin = 2f;

	public float rideStuckAreaReverseTimeMax = 3f;

	public float rideStuckAreaReverseSteerMin = 0.4f;

	public float rideHonkRange = 8f;

	public float rideHonkForwardDot = 0.5f;

	public float rideHonkReactionMin = 0.25f;

	public float rideHonkReactionMax = 0.7f;

	public int rideHonkBurstMin = 2;

	public int rideHonkBurstMax = 5;

	public float rideHonkBurstGapMin = 0.15f;

	public float rideHonkBurstGapMax = 0.35f;

	public float rideHonkRestMin = 0.7f;

	public float rideHonkRestMax = 1.8f;

	private float rideHonkTimer;

	private int rideHonkBurstRemaining;

	private bool rideHonkWasBlocking;

	private ItemVehicle rideVehicle;

	private Vector3 rideForward = Vector3.forward;

	private Vector3 rideTargetPoint;

	private float rideRepathTimer;

	private float rideSteer;

	private float rideThrottle;

	private float rideStuckTimer;

	private Vector3 rideStuckAreaAnchor;

	private float rideStuckAreaTimer;

	private float rideStuckAreaTriggerTime;

	private float rideReverseTimer;

	private float rideReverseSteer;

	private bool rideDriftActive;

	private float rideDriftTimer;

	private float rideDriftDirection;

	private float rideDriftCooldown;

	private float rideTurnHeldTimer;

	private bool rideMounting;

	private float rideMountTimer;

	private float rideHomeTimer;

	private float rideMountCatchDistance = 1.75f;

	private float rideMountApproachSpeed = 9f;

	private float rideImmuneGraceTimer;

	private Collider[] rideTickColliders;

	private readonly RaycastHit[] rideFeelerHits = new RaycastHit[8];

	[Space]
	[Header("Colliders")]
	public GameObject flatCollider;

	public SphereCollider bloatCollider;

	private bool bloatColliderActive;

	internal int syncedHealth = 10;

	internal bool RidingVehicle
	{
		get
		{
			if (currentState == State.RideVehicle)
			{
				return !rideMounting;
			}
			return false;
		}
	}

	internal ItemVehicle RideVehicleCurrent => rideVehicle;

	private void Awake()
	{
		enemy = GetComponent<Enemy>();
		photonView = GetComponent<PhotonView>();
	}

	private void OnEnable()
	{
		networkTargetPending = null;
		networkTargetSentViewID = 0;
	}

	private void Update()
	{
		if (currentState == State.Bite && (bool)playerTarget && !playerTarget.isDisabled && playerTarget.isLocal)
		{
			playerTarget.physGrabber.OverrideColorToGreen();
			playerTarget.physGrabber.OverrideGrab(enemy.Rigidbody.physGrabObject, 0.2f, _grabRelease: true);
			PhysGrabber.instance.OverrideGrabDistance(1f);
		}
		if ((GameManager.Multiplayer() && !PhotonNetwork.IsMasterClient) || !LevelGenerator.Instance.Generated)
		{
			return;
		}
		if (enemy.IsStunned())
		{
			UpdateState(State.Stun);
		}
		else if (enemy.CurrentState == EnemyState.Despawn)
		{
			UpdateState(State.Despawn);
		}
		if ((!playerTarget || playerTarget.isDisabled) && (currentState == State.Bite || currentState == State.Tumble || currentState == State.Notice))
		{
			UpdateState(State.MoveBackToNavmesh);
		}
		if (enemy.Rigidbody.physGrabObject.playerGrabbing.Count > 0 && instantSuck && !anim.hasBeenFull && currentState != State.Bite)
		{
			foreach (PhysGrabber item in enemy.Rigidbody.physGrabObject.playerGrabbing)
			{
				if ((bool)item.playerAvatar)
				{
					if (playerTarget != item.playerAvatar)
					{
						playerTarget = item.playerAvatar;
						NetworkTargetQueue(playerTarget);
					}
					break;
				}
			}
			if (!TryHijackVehicle())
			{
				UpdateState(State.Bite);
			}
			instantSuck = false;
		}
		base.transform.rotation = SemiFunc.SpringQuaternionGet(rotationSpring, rotationTarget);
		if (bloatColliderActive)
		{
			enemy.Rigidbody.OverrideFollowRotation(0.25f, 5f);
		}
		BackToNavmeshPosition();
		TimerLogic();
		if ((double)syncedHealth >= (double)anim.maxHealth * 0.2 && !bloatColliderActive && currentState != State.RideVehicle && SemiFunc.PerSecond(5f, this))
		{
			bool flag = false;
			Collider[] array = Physics.OverlapSphere(bloatCollider.transform.position, bloatCollider.radius, SemiFunc.LayerMaskGetVisionObstruct());
			foreach (Collider collider in array)
			{
				if (!collider.gameObject.CompareTag("Phys Grab Object") || !(collider.GetComponentInParent<PhysGrabObject>() == enemy.Rigidbody.physGrabObject))
				{
					flag = true;
				}
			}
			if (!flag)
			{
				ToggleBloatCollider(_active: true);
			}
		}
		switch (currentState)
		{
		case State.Spawn:
			StateSpawn();
			break;
		case State.Idle:
			StateIdle();
			break;
		case State.Roam:
			StateRoam();
			break;
		case State.Investigate:
			StateInvestigate();
			break;
		case State.Notice:
			StateNotice();
			break;
		case State.Tumble:
			StateTumble();
			break;
		case State.Bite:
			StateBite();
			break;
		case State.TumbleEnd:
			StateTumbleEnd();
			break;
		case State.MoveBackToNavmesh:
			StateMoveBackToNavMesh();
			break;
		case State.Stun:
			StateStun();
			break;
		case State.RunAway:
			StateRunAway();
			break;
		case State.RunAwayIdle:
			RunAwayIdle();
			break;
		case State.Leave:
			StateLeave();
			break;
		case State.Despawn:
			StateDespawn();
			break;
		case State.RideVehicle:
			StateRideVehicle();
			break;
		}
	}

	private void LateUpdate()
	{
		NetworkTargetFlush();
	}

	private void NetworkTargetQueue(PlayerAvatar _target)
	{
		if (GameManager.Multiplayer() && (bool)_target)
		{
			networkTargetPending = _target;
			NetworkTargetFlush();
		}
	}

	private void NetworkTargetFlush()
	{
		PlayerAvatar playerAvatar = networkTargetPending;
		networkTargetPending = null;
		if (SemiFunc.IsMasterClientOrSingleplayer() && GameManager.Multiplayer() && (bool)playerAvatar)
		{
			int viewID = playerAvatar.photonView.ViewID;
			if (networkTargetSentViewID != viewID)
			{
				networkTargetSentViewID = viewID;
				photonView.RPC("UpdatePlayerTargetRPC", RpcTarget.Others, viewID);
			}
		}
	}

	private void StateSpawn()
	{
		if (stateImpulse)
		{
			enemy.NavMeshAgent.Warp(enemy.Rigidbody.transform.position);
			enemy.NavMeshAgent.ResetPath();
			forceGrabPoint.SetActive(value: true);
			enemy.Rigidbody.hasShakeRelease = false;
			enemy.Health.spawnValuable = false;
			enemy.Rigidbody.grabForceNeeded = grabForceUngrabbable;
			stolenHealth = 0;
			instantSuck = true;
			UpdateSyncedHealth(enemy.Health.healthCurrent);
			UpdateMassScale();
			ToggleBloatCollider(_active: false);
			stateImpulse = false;
			stateTimer = 2f;
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			UpdateState(State.Idle);
		}
	}

	private void StateIdle()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = Random.Range(2f, 5f);
			instantSuck = true;
			enemy.NavMeshAgent.Warp(enemy.Rigidbody.transform.position);
			enemy.NavMeshAgent.ResetPath();
		}
		if (!SemiFunc.EnemySpawnIdlePause())
		{
			stateTimer -= Time.deltaTime;
			if (stateTimer <= 0f)
			{
				UpdateState(State.Roam);
			}
			LeaveCheck(_setLeave: true);
		}
	}

	private void StateRoam()
	{
		RotationLogic();
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 5f;
			if (!SemiFunc.EnemyRoamPoint(enemy, out agentDestination))
			{
				return;
			}
			enemy.NavMeshAgent.SetDestination(agentDestination);
			enemy.Rigidbody.notMovingTimer = 0f;
		}
		else
		{
			SemiFunc.EnemyCartJump(enemy);
			if (enemy.Rigidbody.notMovingTimer > 2f)
			{
				stateTimer -= Time.deltaTime;
			}
			if (stateTimer <= 0f || Vector3.Distance(base.transform.position, enemy.NavMeshAgent.GetPoint()) < 1.5f)
			{
				SemiFunc.EnemyCartJumpReset(enemy);
				UpdateState(State.Idle);
				return;
			}
		}
		LeaveCheck(_setLeave: true);
	}

	private void StateInvestigate()
	{
		RotationLogic();
		if (stateImpulse)
		{
			stateTimer = 5f;
			enemy.Rigidbody.notMovingTimer = 0f;
			stateImpulse = false;
		}
		else
		{
			enemy.NavMeshAgent.SetDestination(agentDestination);
			SemiFunc.EnemyCartJump(enemy);
			if (enemy.Rigidbody.notMovingTimer > 2f)
			{
				stateTimer -= Time.deltaTime;
			}
			if (stateTimer <= 0f || Vector3.Distance(base.transform.position, enemy.NavMeshAgent.GetPoint()) < 1.5f)
			{
				SemiFunc.EnemyCartJumpReset(enemy);
				UpdateState(State.Idle);
				return;
			}
		}
		LeaveCheck(_setLeave: true);
	}

	private void StateNotice()
	{
		RotationLogic();
		if (stateImpulse)
		{
			enemy.NavMeshAgent.ResetPath();
			enemy.NavMeshAgent.Warp(enemy.Rigidbody.transform.position);
			stateImpulse = false;
			stateTimer = 1f;
		}
		stateTimer -= Time.deltaTime;
		if (!(stateTimer <= 0f) || TryHijackVehicle())
		{
			return;
		}
		if (playerTarget.physGrabber.physGrabBeamActive)
		{
			if ((bool)playerTarget.physGrabber.grabbedObject)
			{
				lastSeenGrabbedObject = playerTarget.physGrabber.grabbedObject.transform;
			}
			else
			{
				lastSeenGrabbedObject = playerTarget.transform;
			}
			UpdateState(State.Tumble);
		}
		else if (anim.hasBeenFull)
		{
			UpdateState(State.RunAwayIdle);
		}
		else
		{
			UpdateState(State.Idle);
		}
	}

	private void StateTumble()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 0.25f;
			enemy.NavMeshAgent.Warp(enemy.Rigidbody.transform.position);
			enemy.NavMeshAgent.ResetPath();
			Vector3 normalized = Vector3.Lerp(lastSeenGrabbedObject.position - enemy.Rigidbody.transform.position, Vector3.up, 0.6f).normalized;
			enemy.Rigidbody.rb.AddForce(normalized * 10f, ForceMode.Impulse);
			enemy.Rigidbody.rb.AddTorque(enemy.Rigidbody.transform.right * -3f, ForceMode.Impulse);
			lastSeenGrabbedObject = null;
		}
		if (TryHijackVehicle())
		{
			return;
		}
		enemy.NavMeshAgent.Disable(0.1f);
		enemy.Rigidbody.DisableFollowPosition(0.2f, 10f);
		enemy.Rigidbody.DisableFollowRotation(0.2f, 10f);
		if (enemy.Rigidbody.rb.linearVelocity.magnitude < 1f)
		{
			stateTimer -= Time.deltaTime;
		}
		base.transform.position = enemy.Rigidbody.transform.position;
		if (playerTarget.physGrabber.physGrabBeamActive)
		{
			if ((bool)playerTarget.physGrabber.grabbedObject)
			{
				lastSeenGrabbedObject = playerTarget.physGrabber.grabbedObject.transform;
			}
			else
			{
				lastSeenGrabbedObject = playerTarget.transform;
			}
			if (Vector3.Distance(enemy.Rigidbody.transform.position, lastSeenGrabbedObject.position) < 2f)
			{
				UpdateState(State.Bite);
				lastSeenGrabbedObject = null;
				return;
			}
		}
		if (stateTimer <= 0f)
		{
			UpdateState(State.TumbleEnd);
		}
	}

	private void StateBite()
	{
		RotationLogic();
		if (stateImpulse)
		{
			suckTimer = 0f;
			stateImpulse = false;
			stateTimer = 0.5f;
		}
		PlayerGrabRotateLogic();
		enemy.Rigidbody.physGrabObject.OverrideAngularDrag(0f, 0.2f);
		enemy.Health.NonStunHurtOverride(0.2f);
		playerTarget.physGrabber.OverrideOverchargeDisable(0.2f);
		enemy.NavMeshAgent.Disable(0.2f);
		enemy.Rigidbody.DisableFollowPosition(0.2f, 10f);
		enemy.Rigidbody.DisableFollowRotation(0.2f, 10f);
		if (suckTimer > 0f)
		{
			suckTimer -= Time.deltaTime / suckFrequency;
		}
		else
		{
			suckTimer = 0f;
		}
		if (suckTimer <= 0f)
		{
			Suck();
			suckTimer = 0.8f + (float)syncedHealth * 0.01f;
		}
		bool flag = false;
		if (stateTimer <= 0f)
		{
			foreach (PhysGrabber item in enemy.Rigidbody.physGrabObject.playerGrabbing)
			{
				if (item.playerAvatar == playerTarget)
				{
					flag = true;
					break;
				}
			}
		}
		else
		{
			stateTimer -= Time.deltaTime;
			flag = true;
		}
		float num = Vector3.Distance(enemy.Rigidbody.transform.position, playerTarget.transform.position);
		bool flag2 = (num > 2.5f && enemy.Rigidbody.physGrabObject.playerGrabbing.Count > 1) || num > 4f;
		if (((enemy.Health.healthCurrent >= anim.maxHealth || !playerTarget.physGrabber.physGrabBeamActive || !flag) | flag2) && stateTimer <= 0f)
		{
			UpdateState(State.TumbleEnd);
		}
	}

	private void StateTumbleEnd()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 2f;
			enemy.Rigidbody.GrabRelease();
			base.transform.position = enemy.Rigidbody.transform.position;
		}
		enemy.NavMeshAgent.Disable(0.1f);
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			instantSuck = true;
			UpdateState(State.MoveBackToNavmesh);
		}
	}

	private void StateMoveBackToNavMesh()
	{
		RotationLogic();
		if (stateImpulse)
		{
			stateTimer = 30f;
			stateImpulse = false;
		}
		enemy.NavMeshAgent.Disable(0.1f);
		if (!enemy.Jump.jumping)
		{
			base.transform.position = Vector3.MoveTowards(base.transform.position, backToNavmeshPosition, enemy.NavMeshAgent.DefaultSpeed * Time.deltaTime);
		}
		SemiFunc.EnemyCartJump(enemy);
		enemy.Vision.StandOverride(0.25f);
		if ((Vector3.Distance(base.transform.position, enemy.Rigidbody.transform.position) > 2f || enemy.Rigidbody.notMovingTimer > 2f) && !enemy.Jump.jumping)
		{
			Vector3 normalized = (backToNavmeshPosition - enemy.Rigidbody.transform.position).normalized;
			enemy.Jump.StuckTrigger(normalized);
			base.transform.position = enemy.Rigidbody.transform.position;
			base.transform.position += normalized * 2f;
		}
		stateTimer -= Time.deltaTime;
		if (Vector3.Distance(enemy.Rigidbody.transform.position, backToNavmeshPosition) <= 0f || NavMesh.SamplePosition(enemy.Rigidbody.transform.position, out var _, 0.5f, -1))
		{
			if (anim.hasBeenFull)
			{
				forceGrabPoint.SetActive(value: false);
				enemy.Rigidbody.hasShakeRelease = true;
				enemy.Rigidbody.grabForceNeeded = grabForceZero;
				UpdateState(State.RunAwayIdle);
			}
			else
			{
				UpdateState(State.Idle);
			}
		}
		else if (stateTimer <= 0f)
		{
			enemy.EnemyParent.SpawnedTimerSet(0f);
			UpdateState(State.Despawn);
		}
	}

	private void StateStun()
	{
		playerTarget = null;
		enemy.NavMeshAgent.Disable(0.1f);
		base.transform.position = enemy.Rigidbody.transform.position;
		if (!enemy.IsStunned())
		{
			UpdateState(State.MoveBackToNavmesh);
		}
	}

	private void StateRunAway()
	{
		enemy.NavMeshAgent.OverrideAgent(4f, 12f, 0.25f);
		RotationLogic();
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 5f;
			playerTarget = null;
			bool flag = false;
			LevelPoint levelPoint = SemiFunc.LevelPointGetPlayerDistance(base.transform.position, 8f, 50f);
			if (!levelPoint)
			{
				levelPoint = SemiFunc.LevelPointGetFurthestFromPlayer(base.transform.position, 5f);
			}
			if ((bool)levelPoint && NavMesh.SamplePosition(levelPoint.transform.position + Random.insideUnitSphere * 3f, out var hit, 5f, -1) && Physics.Raycast(hit.position, Vector3.down, 5f, LayerMask.GetMask("Default")))
			{
				enemy.NavMeshAgent.SetDestination(hit.position);
				flag = true;
			}
			if (!flag)
			{
				return;
			}
			enemy.Rigidbody.notMovingTimer = 0f;
		}
		else
		{
			SemiFunc.EnemyCartJump(enemy);
			if (enemy.Rigidbody.notMovingTimer > 2f)
			{
				stateTimer -= Time.deltaTime;
			}
			if (stateTimer <= 0f || !enemy.NavMeshAgent.HasPath())
			{
				SemiFunc.EnemyCartJumpReset(enemy);
				UpdateState(State.RunAwayIdle);
			}
		}
		LeaveCheck(_setLeave: true);
	}

	private void RunAwayIdle()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 10f;
			enemy.NavMeshAgent.Warp(enemy.Rigidbody.transform.position);
			enemy.NavMeshAgent.ResetPath();
		}
		if ((bool)playerTarget)
		{
			UpdateState(State.RunAway);
			return;
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			UpdateState(State.Leave);
		}
		else
		{
			LeaveCheck(_setLeave: true);
		}
	}

	private void StateLeave()
	{
		RotationLogic();
		if (stateImpulse)
		{
			stateTimer = 5f;
			if (SemiFunc.EnemyLeavePoint(enemy, out agentDestination))
			{
				enemy.NavMeshAgent.SetDestination(agentDestination);
				enemy.Rigidbody.notMovingTimer = 0f;
				stateImpulse = false;
				SemiFunc.EnemyLeaveStart(enemy);
			}
			return;
		}
		if (enemy.Rigidbody.notMovingTimer > 2f)
		{
			stateTimer -= Time.deltaTime;
		}
		SemiFunc.EnemyCartJump(enemy);
		if (Vector3.Distance(base.transform.position, agentDestination) < 1f || stateTimer <= 0f)
		{
			SemiFunc.EnemyCartJumpReset(enemy);
			if (anim.hasBeenFull)
			{
				UpdateState(State.RunAwayIdle);
			}
			else
			{
				UpdateState(State.Idle);
			}
		}
	}

	private void StateDespawn()
	{
		if (stateImpulse)
		{
			enemy.NavMeshAgent.Warp(enemy.Rigidbody.transform.position);
			enemy.NavMeshAgent.ResetPath();
			stateImpulse = false;
		}
	}

	private void StateRideVehicle()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = Random.Range(rideTimeMin, rideTimeMax);
			instantSuck = false;
			rideRepathTimer = 0f;
			rideDriftActive = false;
			rideDriftTimer = 0f;
			rideDriftCooldown = Random.Range(3f, 6f);
			rideTurnHeldTimer = 0f;
			rideReverseTimer = 0f;
			rideStuckTimer = 0f;
			rideMounting = true;
			rideMountTimer = 1f;
			rideImmuneGraceTimer = 0f;
			rideHonkWasBlocking = false;
			rideHonkBurstRemaining = 0;
			rideHonkTimer = Random.Range(rideHonkReactionMin, rideHonkReactionMax);
			rideTickColliders = enemy.Rigidbody.GetComponentsInChildren<Collider>(includeInactive: true);
			rideForward = (rideVehicle ? rideVehicle.transform.forward : enemy.Rigidbody.transform.forward);
			rideForward.y = 0f;
			if (rideForward.sqrMagnitude < 0.001f)
			{
				rideForward = Vector3.forward;
			}
			rideForward.Normalize();
			ToggleBloatCollider(_active: false);
			if ((bool)rideVehicle)
			{
				RideStuckAreaReset();
				RideJumpToVehicle();
			}
		}
		if (!rideVehicle || rideVehicle.isFullyDestroyed || rideVehicle.currentState == ItemVehicle.State.Tumbled)
		{
			RideEnd();
			return;
		}
		if (SemiFunc.EnemyForceLeave(enemy))
		{
			RideEnd();
			return;
		}
		rideVehicle.AIRiderClaim(this);
		rideVehicle.AIRiderCollisionIgnore(rideTickColliders);
		rideVehicle.AIOverrideTumbleImmune(0.4f);
		if (rideMounting)
		{
			RideMountTick();
			return;
		}
		if (rideImmuneGraceTimer > 0f)
		{
			rideImmuneGraceTimer -= Time.deltaTime;
			RideInvincibleTick();
		}
		RideAttach();
		RideDriveLogic();
		RideHonkTick();
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			RideEnd();
		}
	}

	public void OnInvestigate()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (currentState == State.Idle || currentState == State.Roam || currentState == State.Investigate))
		{
			agentDestination = enemy.StateInvestigate.onInvestigateTriggeredPosition;
			UpdateState(State.Investigate);
		}
	}

	public void OnVision()
	{
		if ((currentState == State.Idle || currentState == State.Roam || currentState == State.Investigate || currentState == State.Leave || currentState == State.RunAway || currentState == State.RunAwayIdle) && !enemy.Jump.jumping && SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (playerTarget != enemy.Vision.onVisionTriggeredPlayer)
			{
				playerTarget = enemy.Vision.onVisionTriggeredPlayer;
				NetworkTargetQueue(playerTarget);
			}
			if (enemy.Vision.onVisionTriggeredPlayer.physGrabber.physGrabBeamActive)
			{
				UpdateState(State.Notice);
			}
		}
	}

	public void OnHurt()
	{
		anim.hurtSound.Play(base.transform.position);
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		UpdateSyncedHealth(enemy.Health.healthCurrent);
		UpdateMassScale();
		if (currentState == State.Leave)
		{
			if (anim.hasBeenFull)
			{
				UpdateState(State.RunAwayIdle);
			}
			else
			{
				UpdateState(State.Idle);
			}
		}
	}

	public void OnDeath()
	{
		GameDirector.instance.CameraShake.ShakeDistance(3f, 3f, 10f, enemy.CenterTransform.position, 0.5f);
		GameDirector.instance.CameraImpact.ShakeDistance(3f, 3f, 10f, enemy.CenterTransform.position, 0.05f);
		anim.particleImpact.Play();
		anim.particleBits.Play();
		anim.particleDirectionalBits.transform.rotation = Quaternion.LookRotation(-enemy.Health.hurtDirection.normalized);
		anim.particleDirectionalBits.Play();
		anim.deathSound.Play(base.transform.position);
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (stolenHealth > 0)
			{
				GameObject healAuraInstance = (SemiFunc.IsMultiplayer() ? PhotonNetwork.Instantiate("Enemies/" + healAura.name, enemy.CenterTransform.position, Quaternion.identity, 0) : Object.Instantiate(healAura, enemy.CenterTransform.position, Quaternion.identity));
				UpdateHealAuraHealthPool(healAuraInstance, stolenHealth);
			}
			enemy.EnemyParent.Despawn();
		}
	}

	private void UpdateState(State _state)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && _state != currentState)
		{
			NetworkTargetFlush();
			currentState = _state;
			stateImpulse = true;
			stateTimer = 0f;
			if (GameManager.Multiplayer())
			{
				photonView.RPC("UpdateStateRPC", RpcTarget.All, currentState);
			}
			else
			{
				UpdateStateRPC(currentState);
			}
		}
	}

	private void UpdateHealAuraHealthPool(GameObject _healAuraInstance, int _healthPool)
	{
		if ((bool)_healAuraInstance)
		{
			_healAuraInstance.GetComponent<EnemyTickHealAura>().healthPool = _healthPool;
			stolenHealth = 0;
		}
	}

	private void UpdateSyncedHealth(int _currentSyncedHealth)
	{
		int num = Mathf.FloorToInt((float)_currentSyncedHealth / 10f) * 10;
		if (syncedHealth != num)
		{
			syncedHealth = num;
			if (GameManager.Multiplayer())
			{
				photonView.RPC("UpdateSyncedHealthRPC", RpcTarget.All, syncedHealth);
			}
			else
			{
				UpdateSyncedHealthRPC(syncedHealth);
			}
		}
	}

	public void OnSpawn()
	{
		anim.hasBeenFull = false;
		if (SemiFunc.IsMasterClientOrSingleplayer() && SemiFunc.EnemySpawn(enemy))
		{
			UpdateState(State.Spawn);
		}
	}

	private void RotationLogic()
	{
		if (currentState == State.Tumble || currentState == State.Notice)
		{
			rotationTarget = Quaternion.LookRotation(playerTarget.transform.position - enemy.Rigidbody.transform.position);
			rotationTarget.eulerAngles = new Vector3(0f, rotationTarget.eulerAngles.y, 0f);
		}
		else if (currentState == State.Bite)
		{
			rotationTarget = Quaternion.LookRotation(playerTarget.transform.position - enemy.Rigidbody.transform.position);
			rotationTarget.eulerAngles = new Vector3(rotationTarget.eulerAngles.x, rotationTarget.eulerAngles.y, rotationTarget.eulerAngles.z);
		}
		else if (enemy.Rigidbody.velocity.magnitude > 0.1f)
		{
			rotationTarget = Quaternion.LookRotation(enemy.Rigidbody.velocity.normalized);
			rotationTarget.eulerAngles = new Vector3(0f, rotationTarget.eulerAngles.y, 0f);
		}
		else
		{
			rotationTarget = Quaternion.LookRotation(enemy.Rigidbody.transform.forward);
			rotationTarget.eulerAngles = new Vector3(0f, rotationTarget.eulerAngles.y, 0f);
		}
	}

	private void BackToNavmeshPosition()
	{
		if (SemiFunc.PerSecond(15f, this) && enemy.NavMeshAgent.OnNavmesh(enemy.Rigidbody.transform.position, 0.5f, _checkPit: true))
		{
			backToNavmeshPosition = enemy.Rigidbody.transform.position;
		}
	}

	private void Suck()
	{
		int num = anim.maxHealth - enemy.Health.healthCurrent;
		if (num > 0)
		{
			enemy.Rigidbody.rb.AddTorque(enemy.Rigidbody.transform.right * 3f, ForceMode.Impulse);
			int num2 = Mathf.Min(healthPerSuck, num);
			playerTarget.playerHealth.HurtOther(num2, playerTarget.transform.position, savingGrace: false, SemiFunc.EnemyGetIndex(enemy));
			enemy.Health.Heal(num2);
			UpdateSyncedHealth(enemy.Health.healthCurrent);
			UpdateMassScale();
			stolenHealth += num2;
		}
	}

	private void PlayerGrabRotateLogic()
	{
		if (enemy.Rigidbody.physGrabObject.playerGrabbing.Count <= 0)
		{
			return;
		}
		Quaternion turnX = Quaternion.Euler(0f, 0f, 0f);
		Quaternion turnY = Quaternion.Euler(0f, 180f, 0f);
		Quaternion turnZ = Quaternion.Euler(0f, 0f, 0f);
		bool flag = false;
		bool flag2 = true;
		foreach (PhysGrabber item in enemy.Rigidbody.physGrabObject.playerGrabbing)
		{
			if (flag2)
			{
				flag2 = false;
			}
			if (item.isRotating)
			{
				flag = true;
			}
		}
		if (!flag)
		{
			enemy.Rigidbody.physGrabObject.TurnXYZ(turnX, turnY, turnZ);
		}
		float pos = 0.4f;
		enemy.Rigidbody.physGrabObject.OverrideGrabVerticalPosition(pos);
	}

	private void TimerLogic()
	{
	}

	private void UpdateMassScale()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && !anim.hasBeenFull)
		{
			float value = Mathf.Clamp01((float)syncedHealth / (float)anim.maxHealth);
			float num = 0.5f;
			float num2 = 1.25f;
			float t = Mathf.InverseLerp(0.1f, 1f, value);
			float num3 = Mathf.Lerp(num, num2, t);
			enemy.Rigidbody.physGrabObject.OverrideMass(num3);
			enemy.Rigidbody.physGrabObject.massOriginal = num3;
		}
	}

	private bool LeaveCheck(bool _setLeave)
	{
		if (SemiFunc.EnemyForceLeave(enemy))
		{
			if (_setLeave)
			{
				UpdateState(State.Leave);
			}
			return true;
		}
		return false;
	}

	private bool TryHijackVehicle()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return false;
		}
		if ((bool)ArenaRace.instance)
		{
			return false;
		}
		if (!playerTarget)
		{
			return false;
		}
		ItemVehicle itemVehicle = RideVehicleForTarget();
		if (!itemVehicle)
		{
			return false;
		}
		if (itemVehicle.isFullyDestroyed)
		{
			return false;
		}
		if (itemVehicle.currentState == ItemVehicle.State.Tumbled)
		{
			return false;
		}
		if (itemVehicle.AIRiderClaimedByOther(this))
		{
			return false;
		}
		rideVehicle = itemVehicle;
		rideVehicle.AIRiderClaim(this);
		UpdateState(State.RideVehicle);
		return true;
	}

	private ItemVehicle RideVehicleForTarget()
	{
		ItemVehicle itemVehicle = ItemVehicle.GetVehicleForPlayer(playerTarget);
		if ((bool)itemVehicle)
		{
			return itemVehicle;
		}
		if ((bool)playerTarget.physGrabber && (bool)playerTarget.physGrabber.grabbedPhysGrabObject)
		{
			itemVehicle = playerTarget.physGrabber.grabbedPhysGrabObject.GetComponent<ItemVehicle>();
		}
		return itemVehicle;
	}

	private void RideEnd()
	{
		rideVehicle = null;
		instantSuck = true;
		UpdateState(State.MoveBackToNavmesh);
	}

	private void RideJumpToVehicle()
	{
		Rigidbody rb = enemy.Rigidbody.rb;
		Vector3 vector = rideVehicle.AIDriverSeat.position - rb.position;
		Vector3 normalized = Vector3.Lerp(vector.normalized, Vector3.up, 0.35f).normalized;
		float num = Mathf.Clamp(vector.magnitude * 1.4f, 5f, 13f);
		rb.AddForce(normalized * num, ForceMode.VelocityChange);
		rb.AddTorque(enemy.Rigidbody.transform.right * -3f, ForceMode.Impulse);
		rideHomeTimer = 1f;
	}

	private void RideMountTick()
	{
		RideInvincibleTick();
		enemy.NavMeshAgent.Disable(0.1f);
		enemy.Rigidbody.DisableFollowPosition(0.2f, 10f);
		enemy.Rigidbody.DisableFollowRotation(0.2f, 10f);
		enemy.Rigidbody.DeactivateCustomGravity(0.2f);
		enemy.Rigidbody.DisableNoGravity(0.5f);
		base.transform.position = enemy.Rigidbody.transform.position;
		Vector3 vector = rideVehicle.AIDriverSeat.position - enemy.Rigidbody.rb.position;
		if (rideHomeTimer > 0f)
		{
			rideHomeTimer -= Time.deltaTime;
			Vector3 vector2 = vector;
			vector2.y = 0f;
			Vector3 linearVelocity = enemy.Rigidbody.rb.linearVelocity;
			Vector3 current = new Vector3(linearVelocity.x, 0f, linearVelocity.z);
			Vector3 target = vector2.normalized * rideMountApproachSpeed;
			current = Vector3.MoveTowards(current, target, rideMountApproachSpeed * 2f * Time.deltaTime);
			enemy.Rigidbody.rb.linearVelocity = new Vector3(current.x, linearVelocity.y, current.z);
		}
		rideMountTimer -= Time.deltaTime;
		if (vector.magnitude < rideMountCatchDistance)
		{
			rideVehicle.AIDriverEjectPlayers();
			rideMounting = false;
			rideImmuneGraceTimer = 1f;
		}
		else if (rideMountTimer <= 0f)
		{
			RideMiss();
		}
	}

	private void RideMiss()
	{
		rideVehicle = null;
		rideMounting = false;
		instantSuck = true;
		UpdateState(State.MoveBackToNavmesh);
	}

	private void RideInvincibleTick()
	{
		enemy.Health.OverrideDamageResistance(1f, 0.5f);
		enemy.Health.ObjectHurtDisable(0.5f);
		if (enemy.HasStateStunned)
		{
			enemy.StateStunned.OverrideDisable(0.5f);
		}
		if ((bool)enemy.Rigidbody.impactDetector)
		{
			enemy.Rigidbody.impactDetector.ImpactDisable(0.5f);
		}
	}

	private void RideAttach()
	{
		enemy.NavMeshAgent.Disable(0.1f);
		enemy.Rigidbody.DisableFollowPosition(0.1f, 10f);
		enemy.Rigidbody.DisableFollowRotation(0.1f, 10f);
		enemy.Rigidbody.DeactivateCustomGravity(0.2f);
		enemy.Rigidbody.DisableNoGravity(0.5f);
	}

	private void RideDriveLogic()
	{
		RideManeuverTick();
		Vector3 vector = rideTargetPoint - rideVehicle.transform.position;
		vector.y = 0f;
		if (vector.sqrMagnitude > 1f)
		{
			Vector3 target = RideAvoidWalls(vector.normalized);
			float num = (rideDriftActive ? 4f : 2.5f);
			rideForward = Vector3.RotateTowards(rideForward, target, num * Time.deltaTime, 0f);
			rideForward.y = 0f;
			rideForward.Normalize();
		}
		if (rideReverseTimer > 0f)
		{
			rideThrottle = -1f;
			rideSteer = rideReverseSteer;
		}
		else if (rideDriftActive)
		{
			rideThrottle = 1f;
			rideSteer = rideDriftDirection;
			rideVehicle.AIOverrideDrift(rideDriftDirection, 0.2f);
		}
		else
		{
			rideThrottle = 1f;
			rideSteer = 0f;
		}
		rideVehicle.OverrideAIControl(enemy.Rigidbody.physGrabObject, rideThrottle, rideSteer, rideForward);
	}

	private void RideHonkTick()
	{
		if (!RideHonkPlayerInFront())
		{
			if (rideHonkWasBlocking)
			{
				rideHonkWasBlocking = false;
				rideHonkBurstRemaining = 0;
				rideHonkTimer = Random.Range(rideHonkReactionMin, rideHonkReactionMax);
			}
			return;
		}
		if (!rideHonkWasBlocking)
		{
			rideHonkWasBlocking = true;
			rideHonkBurstRemaining = 0;
		}
		rideHonkTimer -= Time.deltaTime;
		if (!(rideHonkTimer > 0f))
		{
			if (rideHonkBurstRemaining <= 0)
			{
				rideHonkBurstRemaining = Random.Range(rideHonkBurstMin, rideHonkBurstMax + 1);
			}
			rideVehicle.AIHonk();
			rideHonkBurstRemaining--;
			if (rideHonkBurstRemaining > 0)
			{
				rideHonkTimer = Random.Range(rideHonkBurstGapMin, rideHonkBurstGapMax);
			}
			else
			{
				rideHonkTimer = Random.Range(rideHonkRestMin, rideHonkRestMax);
			}
		}
	}

	private bool RideHonkPlayerInFront()
	{
		Vector3 forward = rideVehicle.transform.forward;
		forward.y = 0f;
		if (forward.sqrMagnitude < 0.001f)
		{
			return false;
		}
		forward.Normalize();
		Vector3 position = rideVehicle.transform.position;
		List<PlayerAvatar> list = SemiFunc.PlayerGetAllPlayerAvatarWithinRange(rideHonkRange, position, doRaycastCheck: true, SemiFunc.LayerMaskGetVisionObstruct());
		for (int i = 0; i < list.Count; i++)
		{
			Vector3 vector = list[i].transform.position - position;
			vector.y = 0f;
			float magnitude = vector.magnitude;
			if (magnitude < 0.01f)
			{
				return true;
			}
			if (Vector3.Dot(forward, vector / magnitude) >= rideHonkForwardDot)
			{
				return true;
			}
		}
		return false;
	}

	private void RideManeuverTick()
	{
		RideStuckAreaTick();
		Vector3 linearVelocity = rideVehicle.rb.linearVelocity;
		linearVelocity.y = 0f;
		float magnitude = linearVelocity.magnitude;
		if (rideDriftCooldown > 0f)
		{
			rideDriftCooldown -= Time.deltaTime;
		}
		if (rideReverseTimer > 0f)
		{
			rideReverseTimer -= Time.deltaTime;
			return;
		}
		if (rideDriftActive)
		{
			rideDriftTimer -= Time.deltaTime;
			if (rideDriftTimer <= 0f)
			{
				rideDriftActive = false;
				rideDriftCooldown = Random.Range(5f, 9f);
			}
			return;
		}
		if (magnitude < 1.5f)
		{
			rideStuckTimer += Time.deltaTime;
		}
		else
		{
			rideStuckTimer = 0f;
		}
		if (rideStuckTimer > 1.5f)
		{
			rideReverseTimer = 0.8f;
			rideReverseSteer = RideClearestSide();
			rideStuckTimer = 0f;
			rideDriftActive = false;
			RidePickTarget();
			return;
		}
		Vector3 forward = rideVehicle.transform.forward;
		forward.y = 0f;
		forward.Normalize();
		Vector3 vector = rideTargetPoint - rideVehicle.transform.position;
		vector.y = 0f;
		float f = ((vector.sqrMagnitude > 0.01f) ? Vector3.SignedAngle(forward, vector.normalized, Vector3.up) : 0f);
		rideRepathTimer -= Time.deltaTime;
		bool flag = vector.magnitude < 5f;
		if ((rideRepathTimer <= 0f) | flag)
		{
			RidePickTarget();
			vector = rideTargetPoint - rideVehicle.transform.position;
			vector.y = 0f;
			f = ((vector.sqrMagnitude > 0.01f) ? Vector3.SignedAngle(forward, vector.normalized, Vector3.up) : 0f);
		}
		float num = Mathf.Abs(f);
		if (num > 45f && num < 110f)
		{
			rideTurnHeldTimer += Time.deltaTime;
		}
		else
		{
			rideTurnHeldTimer = 0f;
		}
		if (rideVehicle.hasDrifting && rideDriftCooldown <= 0f && magnitude > rideVehicle.driftSpeedThreshold && rideTurnHeldTimer > 0.3f)
		{
			rideDriftActive = true;
			rideDriftTimer = Random.Range(1.2f, 2f);
			rideDriftDirection = Mathf.Sign(f);
			rideTurnHeldTimer = 0f;
		}
	}

	private void RidePickTarget()
	{
		rideRepathTimer = Random.Range(3.5f, 6f);
		if (SemiFunc.EnemyRoamPoint(enemy, out var _destination))
		{
			rideTargetPoint = _destination;
			return;
		}
		Vector3 vector = Quaternion.AngleAxis(Random.Range(-90f, 90f), Vector3.up) * rideForward;
		rideTargetPoint = rideVehicle.transform.position + vector * 18f;
	}

	private Vector3 RideAvoidWalls(Vector3 _goalDirection)
	{
		Vector3 forward = rideVehicle.transform.forward;
		forward.y = 0f;
		if (forward.sqrMagnitude < 0.001f)
		{
			return _goalDirection;
		}
		forward.Normalize();
		Vector3 origin = rideVehicle.transform.position + Vector3.up * 0.4f;
		Vector3 linearVelocity = rideVehicle.rb.linearVelocity;
		linearVelocity.y = 0f;
		float num = Mathf.Lerp(5f, 11f, Mathf.Clamp01(linearVelocity.magnitude / 14f));
		LayerMask mask = SemiFunc.LayerMaskGetVisionObstruct();
		float num2 = RideFeeler(origin, forward, num, mask);
		float num3 = RideFeeler(origin, Quaternion.AngleAxis(-30f, Vector3.up) * forward, num, mask);
		float num4 = RideFeeler(origin, Quaternion.AngleAxis(30f, Vector3.up) * forward, num, mask);
		float num5 = RideFeeler(origin, Quaternion.AngleAxis(-60f, Vector3.up) * forward, num, mask);
		float num6 = RideFeeler(origin, Quaternion.AngleAxis(60f, Vector3.up) * forward, num, mask);
		float num7 = Mathf.Min(num2, Mathf.Min(Mathf.Min(num3, num4), Mathf.Min(num5, num6)));
		if (num7 >= num)
		{
			return _goalDirection;
		}
		float num8 = ((num4 + num6 >= num3 + num5) ? 1f : (-1f));
		float t = 1f - Mathf.Clamp01(num7 / num);
		Vector3 vector = Quaternion.AngleAxis(Mathf.Lerp(25f, 95f, t) * num8, Vector3.up) * forward;
		return Vector3.Slerp(_goalDirection, vector, t).normalized;
	}

	private float RideClearestSide()
	{
		Vector3 forward = rideVehicle.transform.forward;
		forward.y = 0f;
		if (forward.sqrMagnitude < 0.001f)
		{
			return 1f;
		}
		forward.Normalize();
		Vector3 origin = rideVehicle.transform.position + Vector3.up * 0.4f;
		LayerMask mask = SemiFunc.LayerMaskGetVisionObstruct();
		float num = RideFeeler(origin, Quaternion.AngleAxis(-55f, Vector3.up) * forward, 8f, mask);
		if (!(RideFeeler(origin, Quaternion.AngleAxis(55f, Vector3.up) * forward, 8f, mask) >= num))
		{
			return -1f;
		}
		return 1f;
	}

	private void RideStuckAreaTick()
	{
		Vector3 vector = rideVehicle.transform.position - rideStuckAreaAnchor;
		vector.y = 0f;
		if (vector.magnitude > rideStuckAreaRadius)
		{
			RideStuckAreaReset();
		}
		else if (rideStuckAreaTimer >= rideStuckAreaTriggerTime)
		{
			RideStuckAreaEscapeStart();
		}
		else
		{
			rideStuckAreaTimer += Time.deltaTime;
		}
	}

	private void RideStuckAreaEscapeStart()
	{
		rideReverseTimer = Random.Range(rideStuckAreaReverseTimeMin, rideStuckAreaReverseTimeMax);
		rideReverseSteer = RideStuckAreaEscapeSteer();
		rideDriftActive = false;
		rideStuckTimer = 0f;
		rideTurnHeldTimer = 0f;
		RidePickTarget();
		RideStuckAreaReset();
	}

	private float RideStuckAreaEscapeSteer()
	{
		float num = Random.Range(rideStuckAreaReverseSteerMin, 1f);
		if (Random.value < 0.5f)
		{
			return 0f - num;
		}
		return num;
	}

	private void RideStuckAreaReset()
	{
		rideStuckAreaAnchor = rideVehicle.transform.position;
		rideStuckAreaTimer = 0f;
		rideStuckAreaTriggerTime = Random.Range(rideStuckAreaTimeMin, rideStuckAreaTimeMax);
	}

	private float RideFeeler(Vector3 _origin, Vector3 _direction, float _maxDistance, LayerMask _mask)
	{
		int num = Physics.RaycastNonAlloc(_origin, _direction, rideFeelerHits, _maxDistance, _mask, QueryTriggerInteraction.Ignore);
		float num2 = _maxDistance;
		for (int i = 0; i < num; i++)
		{
			Transform transform = rideFeelerHits[i].collider.transform;
			if (!transform.IsChildOf(rideVehicle.transform) && !transform.IsChildOf(enemy.Rigidbody.transform) && rideFeelerHits[i].distance < num2)
			{
				num2 = rideFeelerHits[i].distance;
			}
		}
		return num2;
	}

	[PunRPC]
	private void UpdateStateRPC(State _state, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			currentState = _state;
		}
	}

	[PunRPC]
	private void UpdateSyncedHealthRPC(int _currentSyncedHealth, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			syncedHealth = _currentSyncedHealth;
		}
	}

	[PunRPC]
	private void UpdatePlayerTargetRPC(int _photonViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if (item.photonView.ViewID == _photonViewID)
			{
				playerTarget = item;
				break;
			}
		}
	}

	private void ToggleBloatCollider(bool _active)
	{
		if (bloatColliderActive != _active)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("UpdateBloatColliderRPC", RpcTarget.All, _active);
			}
			else
			{
				UpdateBloatColliderRPC(_active);
			}
		}
	}

	[PunRPC]
	private void UpdateBloatColliderRPC(bool _active, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			bloatColliderActive = _active;
			bloatCollider.enabled = _active;
		}
	}
}
