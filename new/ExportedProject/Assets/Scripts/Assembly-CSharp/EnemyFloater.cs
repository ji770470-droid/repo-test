using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.AI;

public class EnemyFloater : MonoBehaviour, IInRoomCallbacks
{
	public enum State
	{
		Spawn = 0,
		Idle = 1,
		Roam = 2,
		Investigate = 3,
		Notice = 4,
		GoToPlayer = 5,
		Sneak = 6,
		ChargeAttack = 7,
		DelayAttack = 8,
		Attack = 9,
		Stun = 10,
		Leave = 11,
		Despawn = 12
	}

	internal enum HalloweenBucketState
	{
		Intact = 0,
		Broken = 1,
		Regrowing = 2,
		Dead = 3
	}

	public State currentState;

	public float stateTimer;

	public EnemyFloaterAnim animator;

	public ParticleSystem particleDeathImpact;

	public ParticleSystem particleDeathBitsFar;

	public ParticleSystem particleDeathBitsShort;

	public ParticleSystem particleDeathSmoke;

	public SpringQuaternion rotationSpring;

	private Quaternion rotationTarget;

	private bool stateImpulse = true;

	internal PlayerAvatar targetPlayer;

	public Enemy enemy;

	private PhotonView photonView;

	private Vector3 agentDestination;

	private Vector3 backToNavMeshPosition;

	private Vector3 stuckAttackTarget;

	private Vector3 targetPosition;

	private float visionTimer;

	private bool visionPrevious;

	public Transform feetTransform;

	public Transform followParentTransform;

	public AnimationCurve followParentCurve;

	private float followParentLerp;

	private float grabAggroTimer;

	private int attackCount;

	internal EnemyFloaterHalloween halloweenVisual;

	internal int halloweenBucketRevision = -1;

	internal int halloweenAttackCycle;

	private State halloweenPreviousNetworkState;

	private HalloweenBucketState halloweenBucketState;

	private HalloweenBucketState halloweenWantedState;

	private double halloweenStartedAt;

	private double halloweenNextFogCheckAt;

	private double halloweenWantedStartedAt;

	private double halloweenWantedNextFogCheckAt;

	private double halloweenRetryAt;

	private int halloweenIntent;

	private int halloweenAcceptedIntent;

	private int halloweenPendingRevision = -1;

	private string halloweenRevisionKey;

	private string halloweenSnapshotKey;

	private Room halloweenRoom;

	private EnemyParent halloweenParent;

	private float halloweenBoundsRadius;

	private bool halloweenReady;

	private bool halloweenDied;

	private double halloweenRespawnedAt = -1.0;

	private string halloweenIdentity;

	private bool halloweenNetworkStarted;

	private bool halloweenDestroyed;

	private void Awake()
	{
		photonView = GetComponent<PhotonView>();
		HalloweenAwake();
	}

	private void Start()
	{
		HalloweenStart();
	}

	private void OnDestroy()
	{
		HalloweenDestroy();
	}

	private void Update()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			FloatingAnimation();
			if (enemy.CurrentState == EnemyState.Despawn && !enemy.IsStunned() && currentState == State.Idle)
			{
				UpdateState(State.Despawn);
			}
			if (enemy.IsStunned())
			{
				UpdateState(State.Stun);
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
			case State.GoToPlayer:
				StateGoToPlayer();
				break;
			case State.Sneak:
				StateSneak();
				break;
			case State.ChargeAttack:
				StateChargeAttack();
				break;
			case State.DelayAttack:
				StateDelayAttack();
				break;
			case State.Attack:
				StateAttack();
				break;
			case State.Stun:
				StateStun();
				break;
			case State.Leave:
				StateLeave();
				break;
			case State.Despawn:
				StateDespawn();
				break;
			}
			RotationLogic();
			TimerLogic();
		}
	}

	public void StateSpawn()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 1f;
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			UpdateState(State.Idle);
		}
	}

	public void StateIdle()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 1f;
			enemy.NavMeshAgent.Warp(feetTransform.position);
			enemy.NavMeshAgent.ResetPath();
		}
		if (!SemiFunc.EnemySpawnIdlePause())
		{
			stateTimer -= Time.deltaTime;
			if (stateTimer <= 0f)
			{
				UpdateState(State.Roam);
			}
			if (SemiFunc.EnemyForceLeave(enemy))
			{
				UpdateState(State.Leave);
			}
		}
	}

	public void StateRoam()
	{
		if (stateImpulse)
		{
			stateTimer = 5f;
			bool flag = false;
			LevelPoint levelPoint = SemiFunc.LevelPointGet(base.transform.position, 10f, 25f);
			if (!levelPoint)
			{
				levelPoint = SemiFunc.LevelPointGet(base.transform.position, 0f, 999f);
			}
			if ((bool)levelPoint && NavMesh.SamplePosition(levelPoint.transform.position + Random.insideUnitSphere * 3f, out var hit, 5f, -1) && Physics.Raycast(hit.position, Vector3.down, 5f, LayerMask.GetMask("Default")))
			{
				agentDestination = hit.position;
				flag = true;
			}
			if (!flag)
			{
				return;
			}
			enemy.Rigidbody.notMovingTimer = 0f;
			stateImpulse = false;
		}
		else
		{
			enemy.NavMeshAgent.SetDestination(agentDestination);
			if (enemy.Rigidbody.notMovingTimer > 3f)
			{
				stateTimer -= Time.deltaTime;
			}
			if (stateTimer <= 0f || Vector3.Distance(base.transform.position, agentDestination) < 1f)
			{
				UpdateState(State.Idle);
			}
		}
		if (SemiFunc.EnemyForceLeave(enemy))
		{
			UpdateState(State.Leave);
		}
	}

	public void StateInvestigate()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 5f;
			enemy.Rigidbody.notMovingTimer = 0f;
		}
		else
		{
			enemy.NavMeshAgent.SetDestination(agentDestination);
			if (enemy.Rigidbody.notMovingTimer > 2f)
			{
				stateTimer -= Time.deltaTime;
			}
			if (stateTimer <= 0f)
			{
				UpdateState(State.Idle);
				return;
			}
			if (Vector3.Distance(base.transform.position, agentDestination) < 2f)
			{
				UpdateState(State.Idle);
			}
		}
		if (SemiFunc.EnemyForceLeave(enemy))
		{
			UpdateState(State.Leave);
		}
	}

	public void StateNotice()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 1f;
			enemy.NavMeshAgent.Warp(feetTransform.position);
			enemy.NavMeshAgent.ResetPath();
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			if ((bool)targetPlayer && Vector3.Distance(feetTransform.position, targetPlayer.transform.position) < 2.5f)
			{
				UpdateState(State.ChargeAttack);
			}
			else
			{
				UpdateState(State.GoToPlayer);
			}
		}
	}

	public void StateGoToPlayer()
	{
		if (!targetPlayer)
		{
			UpdateState(State.Idle);
			return;
		}
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 2f;
		}
		targetPosition = targetPlayer.transform.position;
		enemy.NavMeshAgent.SetDestination(targetPosition);
		enemy.NavMeshAgent.OverrideAgent(2f, enemy.NavMeshAgent.DefaultAcceleration, 0.2f);
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			UpdateState(State.Idle);
		}
		else if (Vector3.Distance(feetTransform.position, enemy.NavMeshAgent.GetPoint()) < 2f && stateTimer > 1.5f)
		{
			UpdateState(State.ChargeAttack);
		}
	}

	public void StateSneak()
	{
		if (!targetPlayer)
		{
			UpdateState(State.Idle);
			return;
		}
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 2f;
			enemy.Rigidbody.notMovingTimer = 0f;
			enemy.NavMeshAgent.Warp(feetTransform.position);
			enemy.NavMeshAgent.ResetPath();
		}
		targetPosition = targetPlayer.transform.position;
		enemy.NavMeshAgent.SetDestination(targetPosition);
		enemy.NavMeshAgent.OverrideAgent(1.5f, enemy.NavMeshAgent.DefaultAcceleration, 0.2f);
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			UpdateState(State.Idle);
		}
		else if (Vector3.Distance(feetTransform.position, enemy.NavMeshAgent.GetPoint()) < 2f || enemy.OnScreen.OnScreenAny)
		{
			UpdateState(State.Notice);
		}
	}

	public void StateChargeAttack()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 7f;
			enemy.NavMeshAgent.Warp(feetTransform.position);
			enemy.NavMeshAgent.ResetPath();
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			UpdateState(State.DelayAttack);
		}
	}

	public void StateDelayAttack()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 3f;
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			UpdateState(State.Attack);
		}
	}

	public void StateAttack()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 2f;
			attackCount++;
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			if (attackCount >= 3 || Random.Range(0f, 1f) <= 0.3f)
			{
				attackCount = 0;
				UpdateState(State.Leave);
			}
			else
			{
				UpdateState(State.Idle);
			}
		}
	}

	public void StateStun()
	{
		enemy.NavMeshAgent.Disable(0.1f);
		base.transform.position = enemy.Rigidbody.transform.position;
		if (!enemy.IsStunned())
		{
			UpdateState(State.Idle);
		}
	}

	public void StateLeave()
	{
		if (stateImpulse)
		{
			stateTimer = 5f;
			bool flag = false;
			LevelPoint levelPoint = SemiFunc.LevelPointGetPlayerDistance(base.transform.position, 30f, 50f);
			if (!levelPoint)
			{
				levelPoint = SemiFunc.LevelPointGetFurthestFromPlayer(base.transform.position, 5f);
			}
			if ((bool)levelPoint && NavMesh.SamplePosition(levelPoint.transform.position + Random.insideUnitSphere * 3f, out var hit, 5f, -1) && Physics.Raycast(hit.position, Vector3.down, 5f, LayerMask.GetMask("Default")))
			{
				agentDestination = hit.position;
				flag = true;
			}
			if (!flag)
			{
				return;
			}
			stateImpulse = false;
			SemiFunc.EnemyLeaveStart(enemy);
		}
		if (enemy.Rigidbody.notMovingTimer > 3f)
		{
			stateTimer -= Time.deltaTime;
		}
		enemy.NavMeshAgent.SetDestination(agentDestination);
		enemy.NavMeshAgent.OverrideAgent(1.5f, enemy.NavMeshAgent.DefaultAcceleration, 0.2f);
		if (Vector3.Distance(base.transform.position, agentDestination) < 1f || stateTimer <= 0f)
		{
			UpdateState(State.Idle);
		}
	}

	public void StateDespawn()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			enemy.NavMeshAgent.Warp(feetTransform.position);
			enemy.NavMeshAgent.ResetPath();
		}
	}

	public void OnSpawn()
	{
		HalloweenSpawn();
		if (SemiFunc.IsMasterClientOrSingleplayer() && SemiFunc.EnemySpawn(enemy))
		{
			UpdateState(State.Spawn);
		}
	}

	public void OnHurt()
	{
		animator.sfxHurt.Play(animator.transform.position);
		if (SemiFunc.IsMasterClientOrSingleplayer() && currentState == State.Leave)
		{
			UpdateState(State.Idle);
		}
	}

	public void OnDeath()
	{
		HalloweenDeath();
		particleDeathImpact.transform.position = enemy.CenterTransform.position;
		particleDeathImpact.Play();
		particleDeathBitsFar.transform.position = enemy.CenterTransform.position;
		particleDeathBitsFar.Play();
		particleDeathBitsShort.transform.position = enemy.CenterTransform.position;
		particleDeathBitsShort.Play();
		particleDeathSmoke.transform.position = enemy.CenterTransform.position;
		particleDeathSmoke.Play();
		animator.SfxDeath();
		GameDirector.instance.CameraShake.ShakeDistance(5f, 3f, 10f, base.transform.position, 0.5f);
		GameDirector.instance.CameraImpact.ShakeDistance(5f, 3f, 10f, base.transform.position, 0.05f);
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			enemy.EnemyParent.Despawn();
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
		if (enemy.CurrentState == EnemyState.Despawn)
		{
			return;
		}
		if (currentState == State.Roam || currentState == State.Idle || currentState == State.Investigate || currentState == State.Leave)
		{
			targetPlayer = enemy.Vision.onVisionTriggeredPlayer;
			if (!enemy.OnScreen.OnScreenAny)
			{
				UpdateState(State.Sneak);
			}
			else
			{
				UpdateState(State.Notice);
			}
			if (GameManager.Multiplayer())
			{
				photonView.RPC("TargetPlayerRPC", RpcTarget.All, targetPlayer.photonView.ViewID);
			}
		}
		else if ((currentState == State.GoToPlayer || currentState == State.Sneak) && targetPlayer == enemy.Vision.onVisionTriggeredPlayer)
		{
			stateTimer = 2f;
		}
	}

	public void OnGrabbed()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || grabAggroTimer > 0f || currentState != State.Leave)
		{
			return;
		}
		grabAggroTimer = 60f;
		PlayerAvatar onGrabbedPlayerAvatar = enemy.Rigidbody.onGrabbedPlayerAvatar;
		if (onGrabbedPlayerAvatar.transform.position.y - enemy.transform.position.y > 1.15f || onGrabbedPlayerAvatar.transform.position.y - enemy.transform.position.y < -1f)
		{
			return;
		}
		targetPlayer = onGrabbedPlayerAvatar;
		if (!enemy.IsStunned())
		{
			if (GameManager.Multiplayer())
			{
				photonView.RPC("NoticeRPC", RpcTarget.All, targetPlayer.photonView.ViewID);
			}
			else
			{
				NoticeRPC(targetPlayer.photonView.ViewID);
			}
		}
		UpdateState(State.Notice);
	}

	private void UpdateState(State _state)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && _state != currentState)
		{
			enemy.Rigidbody.notMovingTimer = 0f;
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

	private void FloatingAnimation()
	{
		float num = 0.1f;
		float num2 = 0.4f;
		float t = followParentCurve.Evaluate(followParentLerp);
		float num3 = Mathf.Lerp(0f - num, num, t);
		float num4 = 0f;
		Vector3 localPosition = new Vector3(followParentTransform.localPosition.x, num3 + num4, followParentTransform.localPosition.z);
		followParentLerp += Time.deltaTime * num2;
		if (followParentLerp > 1f)
		{
			followParentLerp = 0f;
		}
		followParentTransform.localPosition = localPosition;
	}

	private void RotationLogic()
	{
		if (currentState == State.Notice)
		{
			if ((bool)targetPlayer && Vector3.Distance(targetPlayer.transform.position, enemy.Rigidbody.transform.position) > 0.1f)
			{
				rotationTarget = Quaternion.LookRotation(targetPlayer.transform.position - enemy.Rigidbody.transform.position);
				rotationTarget.eulerAngles = new Vector3(0f, rotationTarget.eulerAngles.y, 0f);
			}
		}
		else if (enemy.NavMeshAgent.AgentVelocity.normalized.magnitude > 0.1f)
		{
			rotationTarget = Quaternion.LookRotation(enemy.NavMeshAgent.AgentVelocity.normalized);
			rotationTarget.eulerAngles = new Vector3(0f, rotationTarget.eulerAngles.y, 0f);
		}
		base.transform.rotation = SemiFunc.SpringQuaternionGet(rotationSpring, rotationTarget);
	}

	private void TimerLogic()
	{
		visionTimer -= Time.deltaTime;
	}

	[PunRPC]
	private void UpdateStateRPC(State _state, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			if (_state == State.ChargeAttack && halloweenPreviousNetworkState != State.ChargeAttack)
			{
				halloweenAttackCycle++;
			}
			halloweenPreviousNetworkState = _state;
			currentState = _state;
			if (currentState == State.Spawn)
			{
				animator.OnSpawn();
			}
		}
	}

	[PunRPC]
	private void TargetPlayerRPC(int _playerID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
		{
			if (player.photonView.ViewID == _playerID)
			{
				targetPlayer = player;
				break;
			}
		}
	}

	[PunRPC]
	private void NoticeRPC(int _playerID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			animator.NoticeSet(_playerID);
		}
	}

	internal double HalloweenNow()
	{
		if (GameManager.Multiplayer())
		{
			return PhotonNetwork.Time;
		}
		return Time.timeAsDouble;
	}

	internal double HalloweenElapsed(double _startedAt)
	{
		double num = HalloweenNow() - _startedAt;
		if (GameManager.Multiplayer() && num < -2147483.648)
		{
			num += 4294967.296;
		}
		return num;
	}

	private void HalloweenAwake()
	{
		if (!SemiFunc.GameEventIsHalloween())
		{
			return;
		}
		halloweenParent = GetComponentInParent<EnemyParent>();
		halloweenVisual = halloweenParent.GetComponentInChildren<EnemyFloaterHalloween>(includeInactive: true);
		if ((bool)halloweenVisual)
		{
			PhotonNetwork.AddCallbackTarget(this);
			Bounds bounds = new Bounds(halloweenVisual.transform.position, Vector3.zero);
			Renderer[] componentsInChildren = halloweenVisual.GetComponentsInChildren<Renderer>(includeInactive: true);
			foreach (Renderer renderer in componentsInChildren)
			{
				bounds.Encapsulate(renderer.bounds);
			}
			halloweenBoundsRadius = Vector3.Distance(halloweenVisual.transform.position, bounds.center) + bounds.extents.magnitude;
			if (GameManager.Multiplayer())
			{
				halloweenVisual.SetBucketState(3, HalloweenNow(), _effects: false);
			}
		}
	}

	private void HalloweenStart()
	{
		if (!halloweenVisual || halloweenNetworkStarted || (GameManager.Multiplayer() && string.IsNullOrEmpty(halloweenIdentity)))
		{
			return;
		}
		halloweenNetworkStarted = true;
		if (!GameManager.Multiplayer())
		{
			HalloweenApply(0, HalloweenBucketState.Intact, HalloweenNow(), 0.0, _effects: false);
			return;
		}
		halloweenRoom = PhotonNetwork.CurrentRoom;
		string text = "floater.halloween." + halloweenIdentity;
		halloweenRevisionKey = text + ".revision";
		halloweenSnapshotKey = text + ".snapshot";
		HalloweenRead(_effects: false);
		if (SemiFunc.IsMasterClientOrSingleplayer() && !halloweenReady)
		{
			HalloweenWant(HalloweenBucketState.Intact, HalloweenNow(), 0.0);
		}
	}

	internal void HalloweenIdentity(string _identity)
	{
		halloweenIdentity = _identity;
	}

	internal void HalloweenNetworkTick()
	{
		HalloweenStart();
		if (halloweenNetworkStarted && SemiFunc.IsMasterClientOrSingleplayer())
		{
			HalloweenRetry();
			HalloweenTick();
		}
	}

	private void HalloweenTick()
	{
		if (!halloweenVisual || !halloweenVisual.gameObject.activeInHierarchy || !SemiFunc.IsMasterClientOrSingleplayer() || halloweenWantedState == HalloweenBucketState.Dead)
		{
			return;
		}
		if (enemy.IsStunned() || currentState == State.Stun)
		{
			if (halloweenWantedState != HalloweenBucketState.Broken)
			{
				double num = HalloweenNow();
				HalloweenWant(HalloweenBucketState.Broken, num, num + 10.0);
			}
		}
		else
		{
			if (!halloweenReady)
			{
				return;
			}
			switch (halloweenWantedState)
			{
			case HalloweenBucketState.Broken:
				HalloweenBrokenTick();
				break;
			case HalloweenBucketState.Regrowing:
				if (HalloweenElapsed(halloweenWantedStartedAt) >= (double)halloweenVisual.bucketRegrowTime)
				{
					HalloweenWant(HalloweenBucketState.Intact, HalloweenNow(), 0.0);
				}
				break;
			}
		}
	}

	private void HalloweenBrokenTick()
	{
		if (!(HalloweenElapsed(halloweenWantedNextFogCheckAt) < 0.0) && SemiFunc.PerSecond(0.1f, this))
		{
			double startedAt = HalloweenNow();
			if (currentState != State.Attack && !SemiFunc.InPlayerCameraAny(halloweenVisual.transform.position, halloweenBoundsRadius))
			{
				HalloweenWant(HalloweenBucketState.Regrowing, startedAt, 0.0);
			}
		}
	}

	private void HalloweenDeath()
	{
		if ((bool)halloweenVisual)
		{
			halloweenDied = true;
			halloweenRespawnedAt = -1.0;
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				HalloweenWant(HalloweenBucketState.Dead, HalloweenNow(), 0.0);
			}
		}
	}

	private void HalloweenSpawn()
	{
		if ((bool)halloweenVisual)
		{
			bool num = halloweenDied || halloweenWantedState == HalloweenBucketState.Dead;
			halloweenDied = false;
			if (num)
			{
				halloweenRespawnedAt = HalloweenNow();
			}
			if (num && SemiFunc.IsMasterClientOrSingleplayer())
			{
				HalloweenWant(HalloweenBucketState.Regrowing, halloweenRespawnedAt, 0.0);
			}
		}
	}

	private void HalloweenWant(HalloweenBucketState _state, double _startedAt, double _nextFogCheckAt)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (!halloweenReady || halloweenWantedState != _state || halloweenWantedStartedAt != _startedAt || halloweenWantedNextFogCheckAt != _nextFogCheckAt))
		{
			halloweenWantedState = _state;
			halloweenWantedStartedAt = _startedAt;
			halloweenWantedNextFogCheckAt = _nextFogCheckAt;
			halloweenIntent++;
			if (!GameManager.Multiplayer())
			{
				halloweenAcceptedIntent = halloweenIntent;
				HalloweenApply(halloweenBucketRevision + 1, _state, _startedAt, _nextFogCheckAt, _effects: true);
			}
			else
			{
				HalloweenPublish();
			}
		}
	}

	private void HalloweenPublish()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && halloweenPendingRevision < 0 && halloweenRoom != null && halloweenRoom == PhotonNetwork.CurrentRoom)
		{
			Hashtable hashtable = new Hashtable { 
			{
				248,
				PhotonNetwork.LocalPlayer.ActorNumber
			} };
			object obj = halloweenRoom.CustomProperties[halloweenRevisionKey];
			int num;
			if (obj is int)
			{
				num = (int)obj;
				hashtable[halloweenRevisionKey] = num;
			}
			else
			{
				num = -1;
			}
			int num2 = num + 1;
			object[] value = new object[3]
			{
				(int)halloweenWantedState,
				halloweenWantedStartedAt,
				halloweenWantedNextFogCheckAt
			};
			halloweenPendingRevision = num2;
			halloweenRetryAt = HalloweenNow() + 2.0;
			if (!halloweenRoom.SetCustomProperties(new Hashtable
			{
				{ halloweenRevisionKey, num2 },
				{ halloweenSnapshotKey, value }
			}, hashtable))
			{
				halloweenPendingRevision = -1;
			}
		}
	}

	private void HalloweenRetry()
	{
		if (!GameManager.Multiplayer() || halloweenRoom == null || HalloweenElapsed(halloweenRetryAt) < 0.0)
		{
			return;
		}
		if (halloweenPendingRevision >= 0)
		{
			HalloweenRead(_effects: false);
			if (HalloweenElapsed(halloweenRetryAt) < 0.0)
			{
				return;
			}
			halloweenPendingRevision = -1;
		}
		if (!halloweenReady || halloweenWantedState != halloweenBucketState || halloweenWantedStartedAt != halloweenStartedAt || halloweenWantedNextFogCheckAt != halloweenNextFogCheckAt)
		{
			HalloweenPublish();
		}
	}

	private void HalloweenRead(bool _effects)
	{
		if (halloweenRoom != null && !string.IsNullOrEmpty(halloweenRevisionKey) && halloweenRoom.CustomProperties[halloweenRevisionKey] is int num && halloweenRoom.CustomProperties[halloweenSnapshotKey] is object[] array && array.Length == 3 && array[0] is int num2 && num2 >= 0 && num2 <= 3 && array[1] is double num3 && !double.IsNaN(num3) && !double.IsInfinity(num3) && array[2] is double num4 && !double.IsNaN(num4) && !double.IsInfinity(num4) && num >= halloweenBucketRevision)
		{
			if (halloweenWantedState == (HalloweenBucketState)num2 && halloweenWantedStartedAt == num3 && halloweenWantedNextFogCheckAt == num4)
			{
				halloweenAcceptedIntent = halloweenIntent;
			}
			bool flag = SemiFunc.IsMasterClientOrSingleplayer() && halloweenIntent > halloweenAcceptedIntent;
			if (halloweenPendingRevision >= 0 && num >= halloweenPendingRevision)
			{
				halloweenPendingRevision = -1;
			}
			if (num > halloweenBucketRevision)
			{
				bool effects = _effects && halloweenReady && halloweenBucketState != (HalloweenBucketState)num2;
				HalloweenApply(num, (HalloweenBucketState)num2, num3, num4, effects, flag);
			}
			if (flag)
			{
				HalloweenPublish();
			}
		}
	}

	private void HalloweenApply(int _revision, HalloweenBucketState _state, double _startedAt, double _nextFogCheckAt, bool _effects, bool _keepIntent = false)
	{
		halloweenBucketRevision = _revision;
		halloweenBucketState = _state;
		halloweenStartedAt = _startedAt;
		halloweenNextFogCheckAt = _nextFogCheckAt;
		halloweenReady = true;
		if (halloweenRespawnedAt >= 0.0 && (_state == HalloweenBucketState.Regrowing || HalloweenElapsed(_startedAt) <= HalloweenElapsed(halloweenRespawnedAt)))
		{
			halloweenRespawnedAt = -1.0;
		}
		if (!_keepIntent)
		{
			halloweenWantedState = _state;
			halloweenWantedStartedAt = _startedAt;
			halloweenWantedNextFogCheckAt = _nextFogCheckAt;
		}
		halloweenVisual.SetBucketState((int)_state, _startedAt, _effects);
	}

	internal void HalloweenDestroy()
	{
		if (!halloweenDestroyed)
		{
			halloweenDestroyed = true;
			PhotonNetwork.RemoveCallbackTarget(this);
			if (PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient && halloweenRoom != null && halloweenRoom == PhotonNetwork.CurrentRoom && !string.IsNullOrEmpty(halloweenRevisionKey))
			{
				halloweenRoom.SetCustomProperties(new Hashtable
				{
					{ halloweenRevisionKey, null },
					{ halloweenSnapshotKey, null }
				}, new Hashtable { 
				{
					248,
					PhotonNetwork.LocalPlayer.ActorNumber
				} });
			}
		}
	}

	void IInRoomCallbacks.OnRoomPropertiesUpdate(Hashtable _properties)
	{
		if (!string.IsNullOrEmpty(halloweenSnapshotKey) && _properties.ContainsKey(halloweenSnapshotKey))
		{
			HalloweenRead(_effects: true);
		}
	}

	void IInRoomCallbacks.OnMasterClientSwitched(Player _player)
	{
		halloweenPendingRevision = -1;
		halloweenAcceptedIntent = halloweenIntent;
		HalloweenRead(_effects: false);
		halloweenWantedState = halloweenBucketState;
		halloweenWantedStartedAt = halloweenStartedAt;
		halloweenWantedNextFogCheckAt = halloweenNextFogCheckAt;
		if (!PhotonNetwork.IsMasterClient || !halloweenVisual)
		{
			return;
		}
		if (halloweenDied || enemy.Health.dead)
		{
			HalloweenWant(HalloweenBucketState.Dead, HalloweenNow(), 0.0);
			return;
		}
		if (enemy.IsStunned())
		{
			double num = HalloweenNow();
			if (halloweenBucketState != HalloweenBucketState.Broken)
			{
				HalloweenWant(HalloweenBucketState.Broken, num, num + 10.0);
				return;
			}
			halloweenWantedNextFogCheckAt = num + 10.0;
			halloweenNextFogCheckAt = halloweenWantedNextFogCheckAt;
			return;
		}
		if (halloweenRespawnedAt >= 0.0 && halloweenBucketState != HalloweenBucketState.Regrowing && HalloweenElapsed(halloweenRespawnedAt) < HalloweenElapsed(halloweenStartedAt))
		{
			HalloweenWant(HalloweenBucketState.Regrowing, halloweenRespawnedAt, 0.0);
			return;
		}
		if (halloweenBucketState == HalloweenBucketState.Broken)
		{
			halloweenWantedNextFogCheckAt = HalloweenNow() + 10.0;
			halloweenNextFogCheckAt = halloweenWantedNextFogCheckAt;
		}
		if (!halloweenReady)
		{
			HalloweenWant(HalloweenBucketState.Intact, HalloweenNow(), 0.0);
		}
	}

	void IInRoomCallbacks.OnPlayerEnteredRoom(Player _player)
	{
	}

	void IInRoomCallbacks.OnPlayerLeftRoom(Player _player)
	{
	}

	void IInRoomCallbacks.OnPlayerPropertiesUpdate(Player _player, Hashtable _properties)
	{
	}
}
