using System;
using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using UnityEngine.AI;

public class EnemyShadow : MonoBehaviour
{
	[Serializable]
	public class FingerSpring
	{
		public Transform bone;

		[HideInInspector]
		public SpringQuaternion spring;

		[HideInInspector]
		public Quaternion bindLocalRotation;

		[HideInInspector]
		public bool bindCaptured;
	}

	public enum State
	{
		Spawn = 0,
		ChooseTarget = 1,
		Despawn = 2,
		Follow = 3,
		Stun = 4,
		Slap = 5,
		CoolDown = 6,
		StuckAttack = 7,
		Leave = 8
	}

	[Header("OTHER SCRIPTS")]
	public EnemyShadowAnim anim;

	public BotSystemSpringPoseAnimator springPoseAnimator;

	public Transform torsoBend;

	public Transform headBend;

	public Transform rightArmBend;

	public Transform leftArmBend;

	public Transform leftEyePivot;

	public Transform rightEyePivot;

	public Transform rightWristPivot;

	public Transform leftWristPivot;

	public Transform leftArmPoint;

	public Transform rightArmPoint;

	public Transform neckBend;

	public Transform leftHandDownPos;

	public Transform rightHandDownPos;

	public Transform visionTransform;

	[Min(0f)]
	public float headTurnSpeed = 2f;

	[Min(0f)]
	public float eyeTurnSpeed = 12f;

	[Space]
	public AnimationCurve slapAnimationCurve = new AnimationCurve();

	public AnimationCurve slapScaleCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	public AnimationCurve reachOutSlapCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	public AnimationCurve reachOutSlapScaleCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	public AnimationCurve reachOutStuckCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	public AnimationCurve reachOutStuckScaleCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	public AnimationCurve returnHandsCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	public AnimationCurve returnHandsScaleCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	public AnimationCurve cooldownScaleCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	public AnimationCurve handGrowCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	public AnimationCurve reachRotCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	public AnimationCurve returnRotCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	public AnimationCurve handBendCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	public AnimationCurve bodyAvoidCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	public AnimationCurve wristReachZCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.25f, -1f), new Keyframe(0.6f, 0.75f), new Keyframe(1f, 0f));

	public AnimationCurve wristReturnZCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.25f, 0.75f), new Keyframe(0.65f, -0.5f), new Keyframe(1f, 0f));

	public float wristZAmount = 60f;

	public AnimationCurve slapYCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.4f, 1f), new Keyframe(0.92f, 0f), new Keyframe(1f, -0.25f));

	public float slapYAmount = 70f;

	public float handsLockDuration = 0.3f;

	private float handsLockTimer;

	private Vector3 handsLockPosLocal;

	public AnimationCurve reachArcCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.45f, 1f), new Keyframe(1f, 0f));

	public Vector3 reachArcAmount = new Vector3(0f, 0.4f, -0.15f);

	public float elbowOutwardAmount = 0.5f;

	public float elbowOutwardSpeed = 1.5f;

	public AnimationCurve idleHandsLoopCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.25f, 1f), new Keyframe(0.5f, 0f), new Keyframe(0.75f, -1f), new Keyframe(1f, 0f));

	public float idleHandsLoopDuration = 3f;

	public float idleHandsYAmount = 0.04f;

	public Vector3 idleHandsRotAmount = new Vector3(4f, 0f, 3f);

	private const float reachOutSlapDuration = 0.36f;

	private const float reachOutStuckDuration = 0.36f;

	private const float returnHandsDuration = 1.5f;

	private const float cooldownScaleDuration = 30f;

	private const float handGrowDuration = 0.33f;

	private const float reachRotDuration = 0.3f;

	private const float returnRotDuration = 1.5f;

	private const float handBendDuration = 1.5f;

	private const float bodyAvoidDuration = 0.3f;

	[Header("Hand animators")]
	public Animator leftHandAnimator;

	public Animator rightHandAnimator;

	public List<FingerSpring> rightFingers = new List<FingerSpring>();

	public List<FingerSpring> leftFingers = new List<FingerSpring>();

	[Min(0.01f)]
	public float fingerSpringSpeed = 15f;

	[Range(0f, 2f)]
	public float fingerSpringDamping = 0.5f;

	public float fingerShakeForce = 50f;

	public float fingerIdleJiggleAmount = 2f;

	public float fingerIdleJiggleSpeed = 1.5f;

	public float fingerReachSpeedMultiplier = 4.8f;

	public float fingerReachAmountMultiplier = 1.2f;

	[Range(0f, 1f)]
	public float fingerSlapDampening = 0.15f;

	public AnimationCurve moveBackSpikeCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0f));

	public float moveBackSpikeSpeed = 22f;

	public float fingerClapForce = 200f;

	public float fingerPostSlapJiggleSpeed = 45f;

	public float fingerPostSlapJiggleAmount = 22f;

	public float postSlapVibrationDuration = 1f;

	[Space]
	[Header("COLLIDERS")]
	public Collider topCollider;

	public List<Collider> crouchColliders = new List<Collider>();

	public List<Transform> shootingColliders = new List<Transform>();

	[Header("Collision Checkers (From Top to Bottom)")]
	public List<Transform> collisionCheckers = new List<Transform>();

	[Header("Hurt Collider")]
	public GameObject hurtCollider;

	public GameObject hurtColliderWave;

	[Space]
	[Header("Hand movement range")]
	public Transform handArea;

	public Transform handAreaUnder;

	public Transform handAreaUnderSlapReady;

	[Space]
	private Quaternion horizontalRotationTarget = Quaternion.identity;

	public SpringQuaternion horizontalRotationSpring;

	[Header("Hair Springs")]
	public SpringQuaternion hairSpring1 = new SpringQuaternion();

	public Transform hairPivot1;

	public Transform hairTarget1;

	public SpringQuaternion hairSpring2 = new SpringQuaternion();

	public Transform hairPivot2;

	public Transform hairTarget2;

	public SpringQuaternion hairSpring3 = new SpringQuaternion();

	public Transform hairPivot3;

	public Transform hairTarget3;

	public SpringQuaternion hairSpring4 = new SpringQuaternion();

	public Transform hairPivot4;

	public Transform hairTarget4;

	[HideInInspector]
	public State currentState;

	[Space]
	public GameObject screenVeinEffect;

	private HurtCollider hurtColliderScript;

	private HurtCollider hurtColliderWaveScript;

	private State previousState;

	private PlayerAvatar actualPlayerTarget;

	private PlayerAvatar playerTarget;

	private PlayerAvatar playerTargetPrevious;

	private Enemy enemy;

	private PhotonView photonView;

	private GameObject activeCollider;

	private EnemyShadowScreenVeinEffect activeVeinEffect;

	private List<float> torsoBends = new List<float> { 57f, 88f, 130f };

	private List<float> headBends = new List<float> { -79f, -100f, -108f };

	private List<float> neckBends = new List<float> { 21f, 18f, -20f };

	private int bendState;

	private bool stateImpulse = true;

	private bool closeEnoughToLook;

	private bool seesTarget = true;

	private bool closeEnoughToReachOut;

	private bool closeEnoughToSlap;

	private bool bendStateChangedCollider;

	private bool stateChangedClient;

	private bool reachDownToPlayer;

	private bool isStuckAttacking;

	private bool annoyed;

	private bool skipTargetTell;

	private bool seesTargetPrevious = true;

	private bool slapNetValid;

	private bool firstTimeColliderCheck;

	private bool reachingActive;

	private float handGrowEntry;

	private float reachAnimTimer;

	private float returnAnimTimer;

	private float handGrowAnimTimer;

	private State previousReachState;

	private float reachPosCurveTPrev;

	private float reachScaleCurveTPrev;

	private float slapScaleCurveTPrev;

	private float returnPosCurveTPrev;

	private float returnScaleCurveTPrev;

	private float reachRotCurveTPrev;

	private float returnRotCurveTPrev;

	private int previousBendStateForHands = -1;

	private float reachInitialDistance;

	private float postSlapVibrationTimer;

	private float rightWristLastZOffset;

	private float leftWristLastZOffset;

	private float rightWristLastYOffset;

	private float leftWristLastYOffset;

	private float bodyAvoidRightTimer;

	private float bodyAvoidLeftTimer;

	private float bodyAvoidRightCurveTPrev;

	private float bodyAvoidLeftCurveTPrev;

	private Vector3 originalRightWristPosition;

	private Vector3 originalRightWristRotation;

	private Vector3 originalLeftWristPosition;

	private Vector3 originalLeftWristRotation;

	private Vector3 rightHandSlapLocation;

	private Vector3 leftHandSlapLocation;

	private Vector3 rightWristSlapRotation = new Vector3(6.04f, -12f, 354f);

	private Vector3 leftWristSlapRotation = new Vector3(6.45f, 12f, 9f);

	private Vector3 agentDestination;

	private Vector3 stuckAttackTarget;

	private List<Vector3> rightBendHandPoses = new List<Vector3>
	{
		new Vector3(0.17f, 2.05f, 0.3f),
		new Vector3(0.185f, 1.9f, 0.5f),
		new Vector3(0.25f, 1.6f, 0.7f)
	};

	private List<Vector3> leftBendHandPoses = new List<Vector3>
	{
		new Vector3(-0.17f, 2.05f, 0.3f),
		new Vector3(-0.185f, 1.9f, 0.5f),
		new Vector3(-0.25f, 1.6f, 0.7f)
	};

	private float stateTimer;

	private float stateTimerClient;

	private float defaultBodyAvoidRadius;

	private float handMoveDistance = 3f;

	private float slapDistance = 1.5f;

	private float slapDuration = 0.3f;

	private float torsoBendingSpeed = 1.7f;

	private float maxHandSize = 3f;

	private float distanceFromPlayer;

	private float postStunTimer;

	private float noSeeTimer;

	private float annoyedTimer;

	private float annoyedFollowTimer;

	private float waveColliderActiveTime;

	private int stuckAttackAttempts;

	private double slapStartTimeNetwork;

	private bool visionBlocked;

	private float visionBlockedCheckTime;

	private void Awake()
	{
		enemy = GetComponent<Enemy>();
		photonView = GetComponent<PhotonView>();
		hurtColliderScript = hurtCollider.GetComponent<HurtCollider>();
		hurtColliderWaveScript = hurtColliderWave.GetComponent<HurtCollider>();
		originalRightWristPosition = rightWristPivot.localPosition;
		originalRightWristRotation = rightWristPivot.localEulerAngles;
		originalLeftWristPosition = leftWristPivot.localPosition;
		originalLeftWristRotation = leftWristPivot.localEulerAngles;
		activeCollider = topCollider.gameObject;
		previousState = currentState;
		if (springPoseAnimator.bodyAvoidRadius <= 0f)
		{
			springPoseAnimator.bodyAvoidRadius = 1f;
		}
		if (!springPoseAnimator.bodyAvoidCenter)
		{
			springPoseAnimator.bodyAvoidCenter = base.transform;
		}
		defaultBodyAvoidRadius = springPoseAnimator.bodyAvoidRadius;
	}

	private void Start()
	{
		rightWristPivot.localPosition = originalRightWristPosition;
		leftWristPivot.localPosition = originalLeftWristPosition;
		rightWristPivot.localRotation = Quaternion.Euler(originalRightWristRotation);
		leftWristPivot.localRotation = Quaternion.Euler(originalLeftWristRotation);
		rightWristPivot.localScale = Vector3.one;
		leftWristPivot.localScale = Vector3.one;
		rightHandAnimator.Play("SlapHand", 0, 0f);
		rightHandAnimator.speed = 0f;
		leftHandAnimator.Play("SlapHand", 0, 0f);
		leftHandAnimator.speed = 0f;
		StretchLimbs();
	}

	private void Update()
	{
		distanceFromPlayer = DistanceFromPlayer();
		closeEnoughToReachOut = distanceFromPlayer < handMoveDistance;
		closeEnoughToLook = distanceFromPlayer < 7f;
		reachDownToPlayer = closeEnoughToReachOut && playerTarget.transform.position.y - base.transform.position.y < 0.2f;
		stateChangedClient = false;
		if (previousState != currentState)
		{
			stateChangedClient = true;
			previousState = currentState;
			stateTimerClient = 0f;
		}
		if (postStunTimer > 0f)
		{
			postStunTimer -= Time.deltaTime;
		}
		stateTimerClient += Time.deltaTime;
		if (playerTarget != playerTargetPrevious)
		{
			if (!skipTargetTell)
			{
				if ((bool)playerTargetPrevious && playerTargetPrevious.isLocal && (!playerTarget || !playerTarget.isLocal))
				{
					PlayerTargetStopTell();
				}
				else if ((bool)playerTarget && playerTarget.isLocal)
				{
					PlayerTargetTell();
				}
			}
			playerTargetPrevious = playerTarget;
			skipTargetTell = false;
		}
		BendLogic();
		GeneralRotationLogic();
		SpringLogic();
		HandLogic();
		anim.TurnSoundLogic(headBend, enemy.Rigidbody.rb, torsoBend);
		if (currentState == State.Slap)
		{
			if (stateChangedClient)
			{
				anim.ToggleWooshLines(_state: true);
			}
			Slap();
		}
		else
		{
			if (hurtCollider.activeSelf)
			{
				hurtCollider.SetActive(value: false);
			}
			if (hurtColliderWave.activeSelf && waveColliderActiveTime > 0f)
			{
				waveColliderActiveTime -= Time.deltaTime;
				if (waveColliderActiveTime <= 0f)
				{
					hurtColliderWave.SetActive(value: false);
					hurtColliderWaveScript.playerLogic = true;
				}
			}
			anim.ToggleWooshLines(_state: false);
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (closeEnoughToReachOut)
		{
			if (!VisionBlocked())
			{
				noSeeTimer = 0f;
			}
			else
			{
				noSeeTimer += Time.deltaTime;
			}
			seesTarget = noSeeTimer < 1f;
		}
		else
		{
			seesTarget = false;
			noSeeTimer = 1f;
		}
		if (seesTarget != seesTargetPrevious && closeEnoughToReachOut)
		{
			seesTargetPrevious = seesTarget;
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("UpdateSeesTargetRPC", RpcTarget.Others, seesTarget);
			}
		}
		if (annoyedTimer > 0f)
		{
			annoyedTimer -= Time.deltaTime;
		}
		if (enemy.CurrentState == EnemyState.Despawn)
		{
			UpdateState(State.Despawn);
		}
		else if (enemy.IsStunned())
		{
			UpdateState(State.Stun);
		}
		else if (currentState == State.Follow && (!playerTarget || playerTarget.isDisabled))
		{
			UpdateState(State.ChooseTarget);
		}
		switch (currentState)
		{
		case State.Spawn:
			StateSpawn();
			break;
		case State.Despawn:
			StateDespawn();
			break;
		case State.Follow:
			StateFollow();
			break;
		case State.Stun:
			StateStun();
			break;
		case State.ChooseTarget:
			StateChooseTarget();
			break;
		case State.Slap:
			StateSlap();
			break;
		case State.CoolDown:
			StateCoolDown();
			break;
		case State.StuckAttack:
			StateStuckAttack();
			break;
		case State.Leave:
			StateLeave();
			break;
		}
	}

	private void UpdateState(State _nextState)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || _nextState == currentState)
		{
			return;
		}
		SemiLogger.LogMonika("Change state to : " + _nextState);
		stateImpulse = true;
		currentState = _nextState;
		if (GameManager.Multiplayer())
		{
			photonView.RPC("UpdateStateRPC", RpcTarget.Others, _nextState);
		}
		if (_nextState == State.Slap)
		{
			Vector3 localPosition = rightWristPivot.localPosition;
			Vector3 localPosition2 = leftWristPivot.localPosition;
			double num = PhotonNetwork.Time + 0.06;
			ApplySlapStart(num, localPosition, localPosition2);
			if (GameManager.Multiplayer())
			{
				photonView.RPC("StartSlapRPC", RpcTarget.Others, num, localPosition, localPosition2);
			}
		}
	}

	[PunRPC]
	private void UpdateStateRPC(State _nextState, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			currentState = _nextState;
		}
	}

	private void UpdatePlayerTarget(PlayerAvatar _player)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (SemiFunc.IsMultiplayer() && _player != playerTarget)
		{
			int num = -1;
			if ((bool)_player)
			{
				num = _player.photonView.ViewID;
			}
			photonView.RPC("UpdatePlayerTargetRPC", RpcTarget.Others, num, skipTargetTell);
		}
		playerTarget = _player;
	}

	[PunRPC]
	private void UpdatePlayerTargetRPC(int photonViewID, bool _skipTell, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			skipTargetTell = _skipTell;
			playerTarget = SemiFunc.PlayerAvatarGetFromPhotonID(photonViewID);
		}
	}

	private void UpdateBendState(int _bendState)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && _bendState != bendState)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("UpdateBendStateRPC", RpcTarget.All, _bendState);
			}
			else
			{
				UpdateBendStateRPC(_bendState);
			}
			bendStateChangedCollider = true;
			firstTimeColliderCheck = true;
		}
	}

	[PunRPC]
	private void UpdateBendStateRPC(int _bendState, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		bendState = _bendState;
		if (activeCollider.activeSelf)
		{
			activeCollider.SetActive(value: false);
		}
		foreach (Transform shootingCollider in shootingColliders)
		{
			if (shootingCollider.gameObject.activeSelf)
			{
				shootingCollider.gameObject.SetActive(value: false);
			}
		}
		if (bendState != -1)
		{
			shootingColliders[bendState].gameObject.SetActive(value: true);
		}
	}

	private void EnableHurtCollider(Vector3 _pos)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("EnableHurtColliderRPC", RpcTarget.All, _pos);
			}
			else
			{
				HurtColliderLogic(_pos);
			}
		}
	}

	private IEnumerator EnableWaveColliderDelayed(Vector3 _pos)
	{
		yield return new WaitForSeconds(0.06f);
		hurtColliderWave.transform.position = _pos + base.transform.forward * 1f;
		hurtColliderWave.SetActive(value: true);
		waveColliderActiveTime = 0.2f;
	}

	[PunRPC]
	private void EnableHurtColliderRPC(Vector3 _pos, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			HurtColliderLogic(_pos);
		}
	}

	private void HurtColliderLogic(Vector3 _pos)
	{
		hurtCollider.transform.position = _pos;
		hurtCollider.SetActive(value: true);
		StartCoroutine(EnableWaveColliderDelayed(_pos));
		anim.PlayClapSound();
		anim.PlaySlapParticles(_pos);
		anim.ClapCameraShake();
		ShakeFingers(fingerClapForce);
		postSlapVibrationTimer = postSlapVibrationDuration;
		Vector3 position = (rightWristPivot.position + leftWristPivot.position) * 0.5f;
		handsLockPosLocal = base.transform.InverseTransformPoint(position);
		handsLockTimer = handsLockDuration;
	}

	[PunRPC]
	private void ToggleTopColliderRPC(bool _active, int _bendState, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			Collider collider = ((_bendState != -1) ? crouchColliders[_bendState] : topCollider);
			collider.gameObject.SetActive(_active);
			activeCollider = collider.gameObject;
		}
	}

	private void ApplySlapStart(double _slapStartTimeNetwork, Vector3 _rightStartLocal, Vector3 _leftStartLocal)
	{
		slapStartTimeNetwork = _slapStartTimeNetwork;
		slapNetValid = PhotonNetwork.IsConnected && PhotonNetwork.InRoom;
		rightHandSlapLocation = _rightStartLocal;
		leftHandSlapLocation = _leftStartLocal;
		anim.ToggleWooshLines(_state: true);
		anim.clapTell.Play(enemy.CenterTransform.position);
	}

	[PunRPC]
	private void StartSlapRPC(double t0, Vector3 rightStartLocal, Vector3 leftStartLocal, PhotonMessageInfo info)
	{
		if (SemiFunc.MasterOnlyRPC(info))
		{
			ApplySlapStart(t0, rightStartLocal, leftStartLocal);
		}
	}

	[PunRPC]
	private void UpdateSeesTargetRPC(bool _seesTarget, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			seesTarget = _seesTarget;
		}
	}

	private void StateSpawn()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 2f;
			springPoseAnimator.CullingVisualOverride(2f);
			skipTargetTell = false;
			annoyed = false;
			annoyedFollowTimer = 0f;
			actualPlayerTarget = null;
			playerTargetPrevious = null;
			UpdatePlayerTarget(null);
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f && !SemiFunc.EnemySpawnIdlePause())
		{
			if (!playerTarget)
			{
				UpdateState(State.ChooseTarget);
			}
			else
			{
				UpdateState(State.Follow);
			}
		}
	}

	private void StateDespawn()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			ResetNavMesh();
		}
	}

	private void StateStun()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			ResetNavMesh();
			UpdatePlayerTarget(null);
		}
		if (!enemy.IsStunned())
		{
			postStunTimer = 2f;
			UpdateState(State.ChooseTarget);
		}
	}

	private void StateFollow()
	{
		if (stateImpulse)
		{
			if (!isStuckAttacking)
			{
				enemy.Rigidbody.notMovingTimer = 0f;
			}
			else
			{
				enemy.Rigidbody.notMovingTimer = 1f;
			}
			stateImpulse = false;
			stateTimer = 5f;
		}
		if (annoyed && annoyedFollowTimer > 0f)
		{
			if (currentState == State.Leave)
			{
				annoyedFollowTimer = 0f;
				annoyed = false;
			}
			else
			{
				annoyedFollowTimer -= Time.deltaTime;
				if (annoyedFollowTimer <= 0f)
				{
					UpdateState(State.ChooseTarget);
					return;
				}
			}
		}
		if (!enemy.OnScreen.OnScreenAny && enemy.PlayerDistance.PlayerDistanceClosest >= 5f && SemiFunc.EnemyForceLeave(enemy))
		{
			UpdateState(State.Leave);
			return;
		}
		if ((bool)playerTarget)
		{
			if (reachDownToPlayer && distanceFromPlayer < 1f)
			{
				if (!HandsInPositionToSlap())
				{
					Vector3 normalized = (playerTarget.transform.position - base.transform.position).normalized;
					agentDestination = base.transform.position - normalized * 3f;
					enemy.NavMeshAgent.SetDestination(agentDestination);
				}
				else
				{
					enemy.NavMeshAgent.ResetPath();
				}
			}
			else
			{
				enemy.NavMeshAgent.SetDestination(playerTarget.transform.position);
			}
		}
		if (enemy.Rigidbody.notMovingTimer > 3f)
		{
			if (!isStuckAttacking)
			{
				AttackNearestPhysObjectOrFollow();
				return;
			}
			stuckAttackAttempts++;
			if (stuckAttackAttempts >= 5)
			{
				stuckAttackTarget = Vector3.zero;
				stuckAttackAttempts = 0;
				isStuckAttacking = false;
				UpdateState(State.Leave);
				return;
			}
			stuckAttackTarget = SemiFunc.EnemyGetNearestPhysObject(enemy);
			if (!(stuckAttackTarget == Vector3.zero) && !(Vector3.Distance(base.transform.position, stuckAttackTarget) > 5f))
			{
				UpdateState(State.StuckAttack);
				return;
			}
			stuckAttackTarget = Vector3.zero;
			stuckAttackAttempts = 0;
			isStuckAttacking = false;
		}
		if (enemy.Rigidbody.notMovingTimer > 2f)
		{
			stateTimer -= Time.deltaTime;
			if (stateTimer < 0f)
			{
				UpdateState(State.Leave);
				return;
			}
		}
		if (HandsInPositionToSlap() || (HandsInDownPositionToSlap() && postStunTimer <= 0f))
		{
			isStuckAttacking = false;
			UpdateState(State.Slap);
		}
	}

	private void StateSlap()
	{
		if (stateImpulse)
		{
			ResetNavMesh();
			stateTimer = 0f;
			stateImpulse = false;
		}
		if (slapNetValid)
		{
			if (NetNow() >= slapStartTimeNetwork + (double)slapDuration)
			{
				UpdateState(State.CoolDown);
			}
			return;
		}
		stateTimer += Time.deltaTime;
		if (stateTimer >= slapDuration)
		{
			UpdateState(State.CoolDown);
		}
	}

	private void StateChooseTarget()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 1f;
			if (annoyed && (bool)actualPlayerTarget && !actualPlayerTarget.isDisabled)
			{
				skipTargetTell = true;
				UpdatePlayerTarget(actualPlayerTarget);
				annoyed = false;
				actualPlayerTarget = null;
			}
			else
			{
				List<PlayerAvatar> list = SemiFunc.PlayerGetList();
				int count = list.Count;
				int index = UnityEngine.Random.Range(0, count);
				UpdatePlayerTarget(list[index]);
			}
			ResetNavMesh();
		}
		if (!playerTarget || playerTarget.isDisabled)
		{
			stateImpulse = true;
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			UpdateState(State.Follow);
		}
	}

	private void StateCoolDown()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			if (isStuckAttacking)
			{
				stateTimer = 0f;
			}
			else
			{
				stateTimer = 2f;
			}
		}
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			if (isStuckAttacking)
			{
				UpdateState(State.Follow);
			}
			else
			{
				UpdateState(State.ChooseTarget);
			}
		}
	}

	private void StateStuckAttack()
	{
		if (stateImpulse)
		{
			enemy.NavMeshAgent.ResetPath();
			enemy.NavMeshAgent.Warp(enemy.Rigidbody.transform.position);
			isStuckAttacking = true;
			stateTimer = 1.5f;
			stateImpulse = false;
		}
		enemy.NavMeshAgent.Stop(0.2f);
		stateTimer -= Time.deltaTime;
		if (stateTimer <= 0f)
		{
			UpdateState(State.Slap);
		}
	}

	private void StateLeave()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			stateTimer = 30f;
			bool flag = false;
			LevelPoint levelPoint = SemiFunc.LevelPointGetFurthestFromPlayer(base.transform.position, 5f);
			if ((bool)levelPoint && NavMesh.SamplePosition(levelPoint.transform.position + UnityEngine.Random.insideUnitSphere * 3f, out var hit, 5f, -1) && Physics.Raycast(hit.position, Vector3.down, 5f, LayerMask.GetMask("Default")))
			{
				agentDestination = hit.position;
				flag = true;
			}
			if (!flag)
			{
				return;
			}
			SemiFunc.EnemyLeaveStart(enemy);
			enemy.Rigidbody.notMovingTimer = 0f;
			annoyedTimer = 5f;
			UpdatePlayerTarget(null);
		}
		enemy.NavMeshAgent.OverrideAgent(2.5f, 30f, 0.1f);
		enemy.NavMeshAgent.SetDestination(agentDestination);
		if (Vector3.Distance(base.transform.position, agentDestination) <= 1f)
		{
			if (stateTimer > 0f)
			{
				stateTimer -= Time.deltaTime;
				if (enemy.PlayerDistance.PlayerDistanceClosest <= 15f)
				{
					stateTimer = 0f;
				}
			}
			else if ((bool)playerTarget)
			{
				UpdateState(State.Follow);
			}
			else
			{
				UpdateState(State.ChooseTarget);
			}
		}
		else if (enemy.Rigidbody.notMovingTimer >= 3f)
		{
			AttackNearestPhysObjectOrFollow();
			if (enemy.Rigidbody.notMovingTimer >= 10f)
			{
				enemy.EnemyParent.SpawnedTimerSet(0f);
				UpdateState(State.Despawn);
			}
		}
	}

	public void OnSpawn()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && SemiFunc.EnemySpawn(enemy))
		{
			UpdateState(State.Spawn);
		}
		anim.spawnTriggerImpulse = true;
	}

	public void OnTouchPlayer()
	{
		if (!(playerTarget == enemy.Rigidbody.onTouchPlayerAvatar) || currentState == State.Leave)
		{
			GetAnnoyed(enemy.Rigidbody.onTouchPlayerAvatar);
		}
	}

	public void OnTouchPlayerGrabbedObject()
	{
		if (!(playerTarget == enemy.Rigidbody.onTouchPlayerGrabbedObjectAvatar) || currentState == State.Leave)
		{
			GetAnnoyed(enemy.Rigidbody.onTouchPlayerGrabbedObjectAvatar);
		}
	}

	public void OnGrabbed()
	{
		if (!(playerTarget == enemy.Rigidbody.onGrabbedPlayerAvatar) || currentState == State.Leave)
		{
			GetAnnoyed(enemy.Rigidbody.onGrabbedPlayerAvatar);
		}
	}

	public void OnHurt()
	{
		anim.PlayHurtSound();
		if (SemiFunc.IsMasterClientOrSingleplayer() && currentState == State.Leave)
		{
			if ((bool)playerTarget)
			{
				UpdateState(State.Follow);
			}
			else
			{
				UpdateState(State.ChooseTarget);
			}
		}
	}

	public void OnDeath()
	{
		GameDirector.instance.CameraShake.ShakeDistance(5f, 3f, 8f, base.transform.position, 0.5f);
		GameDirector.instance.CameraImpact.ShakeDistance(5f, 3f, 8f, base.transform.position, 0.1f);
		anim.PlayDeathParticles();
		anim.PlayDeathSound();
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			UpdateState(State.Despawn);
			enemy.EnemyParent.SpawnedTimerSet(0f);
			enemy.EnemyParent.Despawn();
		}
	}

	private void BendLogic()
	{
		if (SemiFunc.PerSecond(5f, this) && SemiFunc.IsMasterClientOrSingleplayer())
		{
			CheckBendState();
		}
		BendingColliderLogic();
		TorsoRotationLogic();
		NeckRotationLogic();
		ArmRotationLogic();
		HeadRotationLogic();
		EyeRotationLogic();
		FaceHairDown();
	}

	private void CheckBendState()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && currentState != State.CoolDown)
		{
			int num = GetBendState();
			if (num != bendState)
			{
				UpdateBendState(num);
			}
		}
	}

	private int GetBendState()
	{
		if (reachDownToPlayer || currentState == State.Leave)
		{
			return 2;
		}
		for (int num = collisionCheckers.Count - 1; num >= 0; num--)
		{
			if (IsColliding(collisionCheckers[num], collisionCheckers[num].position))
			{
				return num;
			}
		}
		return -1;
	}

	private void BendingColliderLogic()
	{
		if (!bendStateChangedCollider || (!SemiFunc.PerSecond(1f, this) && !firstTimeColliderCheck))
		{
			return;
		}
		firstTimeColliderCheck = false;
		Collider collider = ((bendState != -1) ? crouchColliders[bendState] : topCollider);
		if (!IsCollidingCapsule(collider.transform.position, collider.GetComponent<CapsuleCollider>()))
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ToggleTopColliderRPC", RpcTarget.All, true, bendState);
			}
			else
			{
				ToggleTopColliderRPC(_active: true, bendState);
			}
			bendStateChangedCollider = false;
		}
	}

	private void TorsoRotationLogic()
	{
		float x = 0f;
		float t = Time.deltaTime * torsoBendingSpeed;
		if (bendState != -1)
		{
			x = torsoBends[bendState];
		}
		torsoBend.localRotation = Quaternion.Slerp(torsoBend.localRotation, Quaternion.Euler(x, 0f, 0f), t);
	}

	private void NeckRotationLogic()
	{
		float x = 0f;
		if (bendState != -1)
		{
			x = neckBends[bendState];
		}
		neckBend.localRotation = Quaternion.Slerp(neckBend.localRotation, Quaternion.Euler(x, 0f, 0f), Time.deltaTime * torsoBendingSpeed);
	}

	private void HeadRotationLogic()
	{
		Quaternion quaternion = ((bendState == -1) ? Quaternion.identity : (Quaternion.identity * Quaternion.Euler(headBends[bendState], 0f, 0f)));
		if (closeEnoughToLook && currentState != State.Leave)
		{
			Vector3 lookTargetWorld = GetLookTargetWorld();
			quaternion = BuildClampedLocalRotation(headBend, torsoBend, lookTargetWorld, 80f, 50f, 50f);
		}
		headBend.localRotation = Quaternion.Slerp(headBend.localRotation, quaternion, Time.deltaTime * headTurnSpeed);
	}

	private void EyeRotationLogic()
	{
		if (!closeEnoughToLook)
		{
			leftEyePivot.localRotation = Quaternion.Slerp(leftEyePivot.localRotation, Quaternion.identity, Time.deltaTime * eyeTurnSpeed);
			rightEyePivot.localRotation = Quaternion.Slerp(rightEyePivot.localRotation, Quaternion.identity, Time.deltaTime * eyeTurnSpeed);
			return;
		}
		Vector3 lookTargetWorld = GetLookTargetWorld();
		Quaternion quaternion = BuildClampedLocalRotation(leftEyePivot, headBend, lookTargetWorld, 25f, 20f, 25f);
		leftEyePivot.localRotation = Quaternion.Slerp(leftEyePivot.localRotation, quaternion, Time.deltaTime * eyeTurnSpeed);
		rightEyePivot.localRotation = Quaternion.Slerp(rightEyePivot.localRotation, quaternion, Time.deltaTime * eyeTurnSpeed);
	}

	private void GeneralRotationLogic()
	{
		if (currentState != State.CoolDown)
		{
			if (currentState == State.StuckAttack)
			{
				if (Vector3.Distance(stuckAttackTarget, enemy.Rigidbody.transform.position) > 0.1f)
				{
					horizontalRotationTarget = Quaternion.LookRotation(stuckAttackTarget - enemy.Rigidbody.transform.position);
					horizontalRotationTarget.eulerAngles = new Vector3(0f, horizontalRotationTarget.eulerAngles.y, 0f);
				}
			}
			else if (enemy.NavMeshAgent.AgentVelocity.sqrMagnitude > 0.01f && (!closeEnoughToReachOut || currentState == State.Leave))
			{
				horizontalRotationTarget = Quaternion.LookRotation(enemy.NavMeshAgent.AgentVelocity.normalized);
				horizontalRotationTarget.eulerAngles = new Vector3(0f, horizontalRotationTarget.eulerAngles.y, 0f);
			}
			else if (closeEnoughToLook || closeEnoughToReachOut)
			{
				Vector3 vector = GetLookTargetWorld() - base.transform.position;
				vector.y = 0f;
				if (vector.sqrMagnitude > 0.0001f)
				{
					horizontalRotationTarget = Quaternion.LookRotation(vector.normalized);
				}
			}
		}
		base.transform.rotation = SemiFunc.SpringQuaternionGet(horizontalRotationSpring, horizontalRotationTarget);
	}

	private void ArmRotationLogic()
	{
		rightArmBend.position = rightArmPoint.position;
		leftArmBend.position = leftArmPoint.position;
	}

	private void FaceHairDown()
	{
		Vector3 forward = headBend.forward;
		forward.y = 0f;
		forward.Normalize();
		if ((bool)hairTarget1)
		{
			hairTarget1.rotation = Quaternion.LookRotation(forward, Vector3.up);
		}
		if ((bool)hairTarget2)
		{
			hairTarget2.rotation = Quaternion.LookRotation(forward, Vector3.up);
		}
		if ((bool)hairTarget3)
		{
			hairTarget3.rotation = Quaternion.LookRotation(forward, Vector3.up);
		}
		if ((bool)hairTarget4)
		{
			hairTarget4.rotation = Quaternion.LookRotation(forward, Vector3.up);
		}
	}

	private void HandLogic()
	{
		bool flag = currentState == State.Slap || currentState == State.StuckAttack || currentState == State.CoolDown || (currentState == State.Follow && closeEnoughToReachOut && postStunTimer <= 0f && seesTarget);
		bool flag2 = !flag || currentState == State.CoolDown;
		bool flag3 = currentState != previousReachState;
		bool num = flag && !reachingActive;
		bool flag4 = !flag && reachingActive;
		bool flag5 = (flag && reachingActive) & flag3;
		bool flag6 = flag2 & flag3;
		reachingActive = flag;
		if (num)
		{
			reachAnimTimer = 0f;
			handGrowAnimTimer = 0f;
			reachPosCurveTPrev = 0f;
			reachScaleCurveTPrev = 0f;
			reachRotCurveTPrev = 0f;
			rightWristLastZOffset = 0f;
			leftWristLastZOffset = 0f;
			rightWristLastYOffset = 0f;
			leftWristLastYOffset = 0f;
			CaptureReachInitialDistance();
		}
		else if (flag5)
		{
			reachAnimTimer = 0f;
			reachPosCurveTPrev = 0f;
			reachScaleCurveTPrev = 0f;
			if (currentState == State.Slap)
			{
				slapScaleCurveTPrev = 0f;
			}
			CaptureReachInitialDistance();
		}
		if (flag4)
		{
			returnAnimTimer = 0f;
			returnPosCurveTPrev = 0f;
			returnRotCurveTPrev = 0f;
			rightWristLastZOffset = 0f;
			leftWristLastZOffset = 0f;
			rightWristLastYOffset = 0f;
			leftWristLastYOffset = 0f;
		}
		if (bendState != previousBendStateForHands && !flag)
		{
			returnAnimTimer = 0f;
			returnPosCurveTPrev = 0f;
		}
		previousBendStateForHands = bendState;
		if (flag6)
		{
			returnScaleCurveTPrev = 0f;
			if (currentState == State.CoolDown)
			{
				returnAnimTimer = 0f;
				returnPosCurveTPrev = 0f;
			}
		}
		previousReachState = currentState;
		if (flag)
		{
			reachAnimTimer += Time.deltaTime;
			handGrowAnimTimer += Time.deltaTime;
			float time = Mathf.Clamp01(handGrowAnimTimer / 0.33f);
			handGrowEntry = handGrowCurve.Evaluate(time);
		}
		else
		{
			handGrowEntry = 0f;
		}
		if (flag2)
		{
			returnAnimTimer += Time.deltaTime;
		}
		if (flag && currentState != State.CoolDown)
		{
			float t = IncrementalCurveFactor(reachRotCurve, handGrowAnimTimer, 0.3f, ref reachRotCurveTPrev);
			float time2 = Mathf.Clamp01(handGrowAnimTimer / 0.3f);
			float num2 = wristReachZCurve.Evaluate(time2) * wristZAmount;
			float num3 = 0f;
			if (currentState == State.Slap)
			{
				float time3 = (slapNetValid ? Mathf.Clamp01((float)((PhotonNetwork.Time - slapStartTimeNetwork) / (double)slapDuration)) : Mathf.Clamp01(stateTimerClient / slapDuration));
				num3 = slapYCurve.Evaluate(time3) * slapYAmount;
			}
			Quaternion quaternion = Quaternion.Slerp(rightWristPivot.localRotation * Quaternion.Inverse(Quaternion.Euler(0f, rightWristLastYOffset, rightWristLastZOffset)), Quaternion.Euler(rightWristSlapRotation), t);
			rightWristPivot.localRotation = quaternion * Quaternion.Euler(0f, num3, num2);
			rightWristLastYOffset = num3;
			rightWristLastZOffset = num2;
			Quaternion quaternion2 = Quaternion.Slerp(leftWristPivot.localRotation * Quaternion.Inverse(Quaternion.Euler(0f, leftWristLastYOffset, leftWristLastZOffset)), Quaternion.Euler(leftWristSlapRotation), t);
			leftWristPivot.localRotation = quaternion2 * Quaternion.Euler(0f, 0f - num3, 0f - num2);
			leftWristLastYOffset = 0f - num3;
			leftWristLastZOffset = 0f - num2;
		}
		else if (!flag)
		{
			float t2 = IncrementalCurveFactor(returnRotCurve, returnAnimTimer, 1.5f, ref returnRotCurveTPrev);
			float time4 = Mathf.Clamp01(returnAnimTimer / 1.5f);
			float num4 = wristReturnZCurve.Evaluate(time4) * wristZAmount;
			float num5 = IdleLoopValue();
			Quaternion quaternion3 = Quaternion.Euler(idleHandsRotAmount * num5);
			Quaternion quaternion4 = Quaternion.Euler(idleHandsRotAmount.x * num5, (0f - idleHandsRotAmount.y) * num5, (0f - idleHandsRotAmount.z) * num5);
			Quaternion quaternion5 = Quaternion.Slerp(rightWristPivot.localRotation * Quaternion.Inverse(Quaternion.Euler(0f, rightWristLastYOffset, rightWristLastZOffset)), Quaternion.Euler(originalRightWristRotation) * quaternion3, t2);
			rightWristPivot.localRotation = quaternion5 * Quaternion.Euler(0f, 0f, num4);
			rightWristLastYOffset = 0f;
			rightWristLastZOffset = num4;
			Quaternion quaternion6 = Quaternion.Slerp(leftWristPivot.localRotation * Quaternion.Inverse(Quaternion.Euler(0f, leftWristLastYOffset, leftWristLastZOffset)), Quaternion.Euler(originalLeftWristRotation) * quaternion4, t2);
			leftWristPivot.localRotation = quaternion6 * Quaternion.Euler(0f, 0f, 0f - num4);
			leftWristLastYOffset = 0f;
			leftWristLastZOffset = 0f - num4;
		}
		if (currentState == State.Slap)
		{
			float t3 = IncrementalCurveFactor(slapScaleCurve, reachAnimTimer, slapDuration, ref slapScaleCurveTPrev);
			Vector3 vector = Vector3.one * maxHandSize;
			rightWristPivot.localScale = Vector3.Lerp(rightWristPivot.localScale, vector, t3);
			leftWristPivot.localScale = Vector3.Lerp(leftWristPivot.localScale, vector, t3);
		}
		else if (currentState == State.Follow && closeEnoughToReachOut && postStunTimer <= 0f && seesTarget)
		{
			ReachOutHandsToSlap();
		}
		else if (currentState == State.StuckAttack)
		{
			ReachOutHandsToStuckTarget();
		}
		else if (currentState == State.CoolDown)
		{
			ReturnHandsToDefaultPosition();
			ShakeHands();
		}
		else
		{
			ReturnHandsToDefaultPosition();
		}
		StretchLimbs();
	}

	private void StretchLimbs()
	{
		springPoseAnimator.StretchLimbToPoint("Left Arm", leftWristPivot.position, _instantEndpoint: true);
		springPoseAnimator.StretchLimbToPoint("Right Arm", rightWristPivot.position, _instantEndpoint: true);
	}

	private void ReachOutHandsToSlap()
	{
		Vector3 handTarget = GetHandTarget(_rightHand: true);
		Vector3 handTarget2 = GetHandTarget(_rightHand: false);
		float duration = Mathf.Max(0.36f, reachInitialDistance / 3.5f);
		float factor = IncrementalCurveFactor(reachOutSlapCurve, reachAnimTimer, duration, ref reachPosCurveTPrev);
		float t = IncrementalCurveFactor(reachOutSlapScaleCurve, reachAnimTimer, duration, ref reachScaleCurveTPrev);
		Vector3 vector = ComputeReachArcOffset(duration);
		Vector3 _rightTarget = handTarget + vector;
		Vector3 _leftTarget = handTarget2 + vector;
		ApplyLinkedWallClamp(ref _rightTarget, ref _leftTarget);
		UpdateHandPositionTo(rightWristPivot, _rightHand: true, _rightTarget, factor);
		UpdateHandPositionTo(leftWristPivot, _rightHand: false, _leftTarget, factor);
		float num = ((distanceFromPlayer - slapDistance <= 0f) ? 1f : (1f - Mathf.Clamp01((distanceFromPlayer - slapDistance) / (handMoveDistance - slapDistance)))) * handGrowEntry;
		float num2 = 1f + (maxHandSize - 1f) * num;
		leftHandAnimator.Play("SlapHand", 0, num);
		rightHandAnimator.Play("SlapHand", 0, num);
		Vector3 vector2 = Vector3.one * num2;
		rightWristPivot.localScale = Vector3.Lerp(rightWristPivot.localScale, vector2, t);
		leftWristPivot.localScale = Vector3.Lerp(leftWristPivot.localScale, vector2, t);
	}

	private void ReachOutHandsToStuckTarget()
	{
		if (!(stuckAttackTarget == Vector3.zero))
		{
			float num = Vector3.Distance(base.transform.position, stuckAttackTarget);
			float num2 = 0.3f;
			Vector3 vector = stuckAttackTarget + base.transform.right * num2 - base.transform.forward * 0.6f;
			Vector3 vector2 = stuckAttackTarget - base.transform.right * num2 - base.transform.forward * 0.6f;
			float duration = Mathf.Max(0.36f, reachInitialDistance / 3.5f);
			float factor = IncrementalCurveFactor(reachOutStuckCurve, reachAnimTimer, duration, ref reachPosCurveTPrev);
			float t = IncrementalCurveFactor(reachOutStuckScaleCurve, reachAnimTimer, duration, ref reachScaleCurveTPrev);
			Vector3 vector3 = ComputeReachArcOffset(duration);
			Vector3 _rightTarget = vector + vector3;
			Vector3 _leftTarget = vector2 + vector3;
			ApplyLinkedWallClamp(ref _rightTarget, ref _leftTarget);
			UpdateHandPositionTo(rightWristPivot, _rightHand: true, _rightTarget, factor);
			UpdateHandPositionTo(leftWristPivot, _rightHand: false, _leftTarget, factor);
			float num3 = ((num - slapDistance <= 0f) ? 1f : (1f - Mathf.Clamp01((num - slapDistance) / (handMoveDistance - slapDistance)))) * handGrowEntry;
			float num4 = 1f + (maxHandSize - 1f) * num3;
			leftHandAnimator.Play("SlapHand", 0, num3);
			rightHandAnimator.Play("SlapHand", 0, num3);
			Vector3 vector4 = Vector3.one * num4;
			rightWristPivot.localScale = Vector3.Lerp(rightWristPivot.localScale, vector4, t);
			leftWristPivot.localScale = Vector3.Lerp(leftWristPivot.localScale, vector4, t);
		}
	}

	private Vector3 ComputeReachArcOffset(float _duration)
	{
		if (_duration <= 0.0001f)
		{
			return Vector3.zero;
		}
		float time = Mathf.Clamp01(reachAnimTimer / _duration);
		float num = reachArcCurve.Evaluate(time);
		return base.transform.TransformDirection(reachArcAmount) * num;
	}

	private float IdleLoopValue()
	{
		if (idleHandsLoopDuration <= 0.0001f)
		{
			return 0f;
		}
		float time = Mathf.Repeat(Time.time / idleHandsLoopDuration, 1f);
		return idleHandsLoopCurve.Evaluate(time);
	}

	private float ComputeWallSafeReach(Transform _armPoint, Vector3 _targetWorld)
	{
		if (!_armPoint)
		{
			return -1f;
		}
		Vector3 position = _armPoint.position;
		Vector3 vector = _targetWorld - position;
		float magnitude = vector.magnitude;
		if (magnitude <= 0.01f)
		{
			return magnitude;
		}
		Vector3 direction = vector / magnitude;
		RaycastHit[] array = Physics.RaycastAll(position, direction, magnitude, SemiFunc.LayerMaskGetVisionObstruct(), QueryTriggerInteraction.Ignore);
		float num = -1f;
		for (int i = 0; i < array.Length; i++)
		{
			RaycastHit raycastHit = array[i];
			if (raycastHit.collider.CompareTag("Wall") && !raycastHit.transform.IsChildOf(enemy.EnemyParent.transform) && (!playerTarget || !(raycastHit.collider.GetComponentInParent<PlayerAvatar>() == playerTarget)) && (num < 0f || raycastHit.distance < num))
			{
				num = raycastHit.distance;
			}
		}
		if (!(num >= 0f))
		{
			return magnitude;
		}
		return Mathf.Max(0f, num - 0.05f);
	}

	private void ApplyLinkedWallClamp(ref Vector3 _rightTarget, ref Vector3 _leftTarget)
	{
		if (!rightArmPoint || !leftArmPoint)
		{
			return;
		}
		float num = Vector3.Distance(rightArmPoint.position, _rightTarget);
		float num2 = Vector3.Distance(leftArmPoint.position, _leftTarget);
		float num3 = ComputeWallSafeReach(rightArmPoint, _rightTarget);
		float num4 = ComputeWallSafeReach(leftArmPoint, _leftTarget);
		bool num5 = num3 < num - 0.001f;
		bool flag = num4 < num2 - 0.001f;
		if (num5 || flag)
		{
			float num6 = Mathf.Min(num3, num4);
			Vector3 normalized = (_rightTarget - rightArmPoint.position).normalized;
			Vector3 normalized2 = (_leftTarget - leftArmPoint.position).normalized;
			if (normalized.sqrMagnitude > 0.0001f)
			{
				_rightTarget = rightArmPoint.position + normalized * Mathf.Min(num, num6);
			}
			if (normalized2.sqrMagnitude > 0.0001f)
			{
				_leftTarget = leftArmPoint.position + normalized2 * Mathf.Min(num2, num6);
			}
		}
	}

	private float IncrementalCurveFactor(AnimationCurve _curve, float _timer, float _duration, ref float _prev)
	{
		if (_curve == null || _duration <= 0f)
		{
			return 1f;
		}
		if (_timer >= _duration)
		{
			_prev = 1f;
			return Mathf.Clamp01(Time.deltaTime * 8f);
		}
		float time = Mathf.Clamp01(_timer / _duration);
		float num = _curve.Evaluate(time);
		float value;
		if (num >= 0.9999f || _prev >= 0.9999f)
		{
			value = 1f;
		}
		else
		{
			float num2 = 1f - _prev;
			value = ((num2 > 0.0001f) ? ((num - _prev) / num2) : 1f);
		}
		value = Mathf.Clamp01(value);
		_prev = num;
		return value;
	}

	private void UpdateHandPositionTo(Transform _wrist, bool _rightHand, Vector3 _handTarget, float _factor)
	{
		float num = (_rightHand ? Mathf.Abs(_wrist.localPosition.x - rightHandDownPos.localPosition.x) : Mathf.Abs(_wrist.localPosition.x - leftHandDownPos.localPosition.x));
		if ((bool)playerTarget && playerTarget.isCrouching && _wrist.position.y - (playerTarget.transform.position.y + 0.2f) > 0.2f && num > 0.25f)
		{
			_handTarget = (_rightHand ? new Vector3(rightHandDownPos.position.x, _handTarget.y, rightHandDownPos.position.z) : new Vector3(leftHandDownPos.position.x, _handTarget.y, leftHandDownPos.position.z));
		}
		Vector3 vector = Vector3.Lerp(_wrist.position, _handTarget, _factor);
		Vector3 vector2 = handArea.position - handArea.localScale / 2f;
		Vector3 vector3 = handArea.position + handArea.localScale / 2f;
		if ((bool)playerTarget && playerTarget.isCrouching)
		{
			vector2 = handAreaUnder.position - handAreaUnder.localScale / 2f;
			vector3 = handAreaUnder.position + handAreaUnder.localScale / 2f;
		}
		if (vector.x < vector2.x)
		{
			vector.x = vector2.x;
		}
		else if (vector.x > vector3.x)
		{
			vector.x = vector3.x;
		}
		if (vector.y < vector2.y)
		{
			vector.y = vector2.y;
		}
		else if (vector.y > vector3.y)
		{
			vector.y = vector3.y;
		}
		if (vector.z < vector2.z)
		{
			vector.z = vector2.z;
		}
		else if (vector.z > vector3.z)
		{
			vector.z = vector3.z;
		}
		Vector3 position = base.transform.InverseTransformPoint(vector);
		if (position.z < 0f)
		{
			position.z = 0f;
			vector = base.transform.TransformPoint(position);
		}
		Vector3 position2 = base.transform.position;
		Vector3 vector4 = vector - position2;
		float y = vector4.y;
		vector4.y = 0f;
		float magnitude = vector4.magnitude;
		float num2 = (_rightHand ? bodyAvoidRightTimer : bodyAvoidLeftTimer);
		float _prev = (_rightHand ? bodyAvoidRightCurveTPrev : bodyAvoidLeftCurveTPrev);
		if (bendState == -1 && magnitude < 1f)
		{
			Vector3 lhs = ((!(magnitude > 0.0001f)) ? (base.transform.right * (_rightHand ? 1f : (-1f))) : (vector4 / magnitude));
			Vector3 forward = base.transform.forward;
			forward.y = 0f;
			if (forward.sqrMagnitude > 0.0001f)
			{
				forward.Normalize();
			}
			float num3 = Vector3.Dot(lhs, forward);
			if (num3 < 0f)
			{
				lhs -= forward * num3;
				lhs = ((!(lhs.sqrMagnitude > 0.0001f)) ? (base.transform.right * (_rightHand ? 1f : (-1f))) : lhs.normalized);
			}
			Vector3 vector5 = new Vector3(position2.x + lhs.x * 1f, position2.y + y, position2.z + lhs.z * 1f);
			num2 += Time.deltaTime;
			float t = IncrementalCurveFactor(bodyAvoidCurve, num2, 0.3f, ref _prev);
			vector = Vector3.Lerp(vector, vector5, t);
		}
		else
		{
			num2 = 0f;
			_prev = 0f;
		}
		if (_rightHand)
		{
			bodyAvoidRightTimer = num2;
			bodyAvoidRightCurveTPrev = _prev;
		}
		else
		{
			bodyAvoidLeftTimer = num2;
			bodyAvoidLeftCurveTPrev = _prev;
		}
		_wrist.position = vector;
	}

	private void ReturnHandsToDefaultPosition(bool _pos = true, bool _scale = true, bool _anim = true)
	{
		if (_anim)
		{
			AnimatorStateInfo currentAnimatorStateInfo = leftHandAnimator.GetCurrentAnimatorStateInfo(0);
			AnimatorStateInfo currentAnimatorStateInfo2 = rightHandAnimator.GetCurrentAnimatorStateInfo(0);
			float normalizedTime = Mathf.Lerp(currentAnimatorStateInfo.normalizedTime % 1f, 0f, Time.deltaTime * 6f);
			float normalizedTime2 = Mathf.Lerp(currentAnimatorStateInfo2.normalizedTime % 1f, 0f, Time.deltaTime * 6f);
			leftHandAnimator.Play("SlapHand", 0, normalizedTime);
			leftHandAnimator.speed = 0f;
			rightHandAnimator.Play("SlapHand", 0, normalizedTime2);
			rightHandAnimator.speed = 0f;
		}
		if (_pos)
		{
			bool num = bendState != -1;
			AnimationCurve curve = (num ? handBendCurve : returnHandsCurve);
			float duration = (num ? 1.5f : 1.5f);
			float t = IncrementalCurveFactor(curve, returnAnimTimer, duration, ref returnPosCurveTPrev);
			Vector3 vector = (num ? rightBendHandPoses[bendState] : originalRightWristPosition);
			Vector3 vector2 = (num ? leftBendHandPoses[bendState] : originalLeftWristPosition);
			float num2 = IdleLoopValue();
			Vector3 vector3 = Vector3.up * (num2 * idleHandsYAmount);
			vector += vector3;
			vector2 += vector3;
			rightWristPivot.localPosition = Vector3.Lerp(rightWristPivot.localPosition, vector, t);
			leftWristPivot.localPosition = Vector3.Lerp(leftWristPivot.localPosition, vector2, t);
		}
		if (_scale)
		{
			bool num3 = bendState != -1;
			AnimationCurve curve2 = (num3 ? handBendCurve : returnHandsCurve);
			float duration2 = (num3 ? 1.5f : 1.5f);
			float t2 = IncrementalCurveFactor(curve2, returnAnimTimer, duration2, ref returnScaleCurveTPrev);
			rightWristPivot.localScale = Vector3.Lerp(rightWristPivot.localScale, Vector3.one, t2);
			leftWristPivot.localScale = Vector3.Lerp(leftWristPivot.localScale, Vector3.one, t2);
		}
	}

	private Vector3 GetHandTarget(bool _rightHand)
	{
		float num = (((bool)playerTarget && (playerTarget.isCrouching || playerTarget.isCrawling || playerTarget.isTumbling)) ? 0.2f : 1.2f);
		if (_rightHand)
		{
			if ((bool)playerTarget)
			{
				return playerTarget.transform.position + Vector3.up * num - base.transform.forward * 0.6f + base.transform.right * 0.3f;
			}
			return rightWristPivot.position;
		}
		if ((bool)playerTarget)
		{
			return playerTarget.transform.position + Vector3.up * num - base.transform.forward * 0.6f - base.transform.right * 0.3f;
		}
		return leftWristPivot.position;
	}

	public void GetAnnoyed(PlayerAvatar _nearbyPlayer)
	{
		if (SemiFunc.EnemySpawnIdlePause() || !SemiFunc.IsMasterClientOrSingleplayer() || annoyedTimer > 0f)
		{
			return;
		}
		if (!SemiFunc.IsMultiplayer())
		{
			if (currentState == State.Leave)
			{
				UpdateState(State.Follow);
			}
		}
		else
		{
			if (!_nearbyPlayer)
			{
				_nearbyPlayer = GetNearestPlayer();
			}
			if (playerTarget != _nearbyPlayer)
			{
				skipTargetTell = true;
				actualPlayerTarget = playerTarget;
				annoyedFollowTimer = 5f;
				annoyed = true;
				UpdatePlayerTarget(_nearbyPlayer);
				UpdateState(State.Follow);
			}
			else if (currentState == State.Leave)
			{
				UpdateState(State.Follow);
			}
		}
		annoyedTimer = 10f;
	}

	public void SkipShockwave()
	{
		if (hurtColliderScript.onImpactPlayerAvatar.isLocal)
		{
			hurtColliderWaveScript.playerLogic = false;
		}
	}

	private void Slap()
	{
		float num = (slapNetValid ? Mathf.Clamp01((float)((PhotonNetwork.Time - slapStartTimeNetwork) / (double)slapDuration)) : Mathf.Clamp01(stateTimerClient / slapDuration));
		if (num >= 0.92f && SemiFunc.IsMasterClientOrSingleplayer())
		{
			Vector3 pos = (rightWristPivot.position + leftWristPivot.position) * 0.5f + base.transform.forward * 0.2f;
			EnableHurtCollider(pos);
		}
		float num2 = slapAnimationCurve.Evaluate(num);
		rightWristPivot.localPosition = rightHandSlapLocation + Vector3.right * num2;
		leftWristPivot.localPosition = leftHandSlapLocation - Vector3.right * num2;
	}

	private void SpringLogic()
	{
		hairPivot1.localRotation = SemiFunc.SpringQuaternionGet(hairSpring1, hairTarget1.localRotation);
		hairPivot2.localRotation = SemiFunc.SpringQuaternionGet(hairSpring2, hairTarget2.localRotation);
		hairPivot3.localRotation = SemiFunc.SpringQuaternionGet(hairSpring3, hairTarget3.localRotation);
		hairPivot3.localRotation = Quaternion.Euler(Mathf.Min(hairPivot3.localRotation.eulerAngles.x, 0f), hairPivot3.localRotation.eulerAngles.y, hairPivot3.localRotation.eulerAngles.z);
		hairPivot4.localRotation = SemiFunc.SpringQuaternionGet(hairSpring4, hairTarget4.localRotation);
	}

	private void ResetNavMesh()
	{
		enemy.NavMeshAgent.ResetPath();
		enemy.NavMeshAgent.Warp(enemy.Rigidbody.transform.position);
	}

	private void ShakeHands()
	{
		Vector3 localPosition = rightWristPivot.localPosition + UnityEngine.Random.insideUnitSphere * 0.01f;
		if (localPosition.x < rightWristPivot.localPosition.x && localPosition.x < rightHandSlapLocation.x)
		{
			localPosition.x = rightWristPivot.localPosition.x + UnityEngine.Random.Range(0.005f, 0.01f);
		}
		Vector3 localPosition2 = leftWristPivot.localPosition + UnityEngine.Random.insideUnitSphere * 0.01f;
		if (localPosition2.x > leftWristPivot.localPosition.x && localPosition2.x > leftHandSlapLocation.x)
		{
			localPosition2.x = leftWristPivot.localPosition.x - UnityEngine.Random.Range(0.005f, 0.01f);
		}
		rightWristPivot.localPosition = localPosition;
		leftWristPivot.localPosition = localPosition2;
	}

	private void LateUpdate()
	{
		if (postSlapVibrationTimer > 0f)
		{
			postSlapVibrationTimer -= Time.deltaTime;
		}
		UpdateElbowOutwardMotion();
		ApplyHandsLock();
		UpdateFingerSprings(rightFingers);
		UpdateFingerSprings(leftFingers);
	}

	private void ApplyHandsLock()
	{
		if (!(handsLockTimer <= 0f))
		{
			handsLockTimer -= Time.deltaTime;
			Vector3 position = base.transform.TransformPoint(handsLockPosLocal);
			rightWristPivot.position = position;
			leftWristPivot.position = position;
			rightWristPivot.localRotation = Quaternion.Euler(rightWristSlapRotation);
			leftWristPivot.localRotation = Quaternion.Euler(leftWristSlapRotation);
			rightWristLastYOffset = 0f;
			rightWristLastZOffset = 0f;
			leftWristLastYOffset = 0f;
			leftWristLastZOffset = 0f;
		}
	}

	private void UpdateElbowOutwardMotion()
	{
		if (currentState != State.Slap && currentState != State.StuckAttack && (currentState != State.Follow || !closeEnoughToReachOut || !seesTarget))
		{
			springPoseAnimator.bodyAvoidRadius = 0f;
			return;
		}
		float num = Mathf.PerlinNoise(Time.time * elbowOutwardSpeed, 0.31f);
		float num2 = Mathf.PerlinNoise(Time.time * elbowOutwardSpeed * 0.73f, 7.4f);
		float num3 = Mathf.Clamp01((num + num2 * 0.5f) / 1.5f) * elbowOutwardAmount;
		springPoseAnimator.bodyAvoidRadius = defaultBodyAvoidRadius + num3;
	}

	private void CaptureReachInitialDistance()
	{
		if (currentState == State.StuckAttack && stuckAttackTarget != Vector3.zero)
		{
			reachInitialDistance = Vector3.Distance(rightWristPivot.position, stuckAttackTarget);
		}
		else if ((bool)playerTarget)
		{
			reachInitialDistance = Vector3.Distance(rightWristPivot.position, GetHandTarget(_rightHand: true));
		}
		else
		{
			reachInitialDistance = 0f;
		}
	}

	private void UpdateFingerSprings(List<FingerSpring> _fingers)
	{
		float num = Vector3.Distance(rightWristPivot.localPosition, originalRightWristPosition);
		float num2 = Vector3.Distance(leftWristPivot.localPosition, originalLeftWristPosition);
		float t = Mathf.Clamp01((num + num2) * 0.5f / slapDistance);
		float num4;
		if (postSlapVibrationDuration > 0.0001f)
		{
			float num3 = Mathf.Clamp01(postSlapVibrationTimer / postSlapVibrationDuration);
			num4 = num3 * num3;
		}
		else
		{
			num4 = 0f;
		}
		float num5 = fingerIdleJiggleSpeed;
		float num6 = fingerIdleJiggleAmount;
		float num7 = fingerSpringSpeed;
		float num8;
		float num9;
		float speed;
		if (num4 > 0f || currentState == State.CoolDown)
		{
			num8 = Mathf.Lerp(num5, fingerPostSlapJiggleSpeed, num4);
			num9 = Mathf.Lerp(num6, fingerPostSlapJiggleAmount, num4);
			speed = Mathf.Lerp(num7, fingerPostSlapJiggleSpeed, num4);
		}
		else
		{
			float num10 = Mathf.Lerp(1f, fingerReachSpeedMultiplier, t);
			float num11 = Mathf.Lerp(1f, fingerReachAmountMultiplier, t);
			num8 = num5 * num10;
			num9 = num6 * num11;
			speed = num7 * num10;
		}
		if (currentState == State.Slap)
		{
			num9 *= fingerSlapDampening;
		}
		if (!reachingActive)
		{
			float time = Mathf.Clamp01(returnAnimTimer / 1.5f);
			float num12 = moveBackSpikeCurve.Evaluate(time);
			if (num12 > 0f)
			{
				num8 = Mathf.Lerp(num8, moveBackSpikeSpeed, num12);
				speed = Mathf.Lerp(speed, moveBackSpikeSpeed, num12);
			}
		}
		float num13 = Time.time * num8;
		for (int i = 0; i < _fingers.Count; i++)
		{
			FingerSpring fingerSpring = _fingers[i];
			if ((bool)fingerSpring.bone)
			{
				if (fingerSpring.spring == null)
				{
					fingerSpring.spring = new SpringQuaternion();
				}
				if (!fingerSpring.bindCaptured)
				{
					fingerSpring.bindLocalRotation = fingerSpring.bone.localRotation;
					fingerSpring.bindCaptured = true;
				}
				fingerSpring.spring.speed = speed;
				fingerSpring.spring.damping = fingerSpringDamping;
				Quaternion targetRotation = Quaternion.identity;
				if (num9 > 0f)
				{
					float num14 = (float)i * 7.13f;
					targetRotation = Quaternion.Euler(new Vector3(Mathf.PerlinNoise(num13 + num14, 0.5f) - 0.5f, Mathf.PerlinNoise(num13 + num14 + 100f, 0.5f) - 0.5f, Mathf.PerlinNoise(num13 + num14 + 200f, 0.5f) - 0.5f) * (2f * num9));
				}
				Quaternion rotation = fingerSpring.bone.rotation;
				Quaternion quaternion = SemiFunc.SpringQuaternionGet(fingerSpring.spring, targetRotation);
				fingerSpring.bone.rotation = rotation * quaternion;
				if (handsLockTimer > 0f)
				{
					fingerSpring.bone.localRotation = fingerSpring.bindLocalRotation;
				}
				else if (postSlapVibrationTimer > 0f)
				{
					Vector3 localEulerAngles = fingerSpring.bone.localEulerAngles;
					localEulerAngles.y = fingerSpring.bindLocalRotation.eulerAngles.y;
					fingerSpring.bone.localEulerAngles = localEulerAngles;
				}
			}
		}
	}

	public void ShakeFingers()
	{
		ShakeFingers(fingerShakeForce);
	}

	public void ShakeFingers(float _force)
	{
		KickFingerSprings(rightFingers, _force);
		KickFingerSprings(leftFingers, _force);
	}

	private void KickFingerSprings(List<FingerSpring> _fingers, float _force)
	{
		for (int i = 0; i < _fingers.Count; i++)
		{
			FingerSpring fingerSpring = _fingers[i];
			if (fingerSpring.spring == null)
			{
				fingerSpring.spring = new SpringQuaternion();
			}
			fingerSpring.spring.springVelocity = UnityEngine.Random.onUnitSphere * _force;
		}
	}

	private void AttackNearestPhysObjectOrFollow()
	{
		stuckAttackTarget = Vector3.zero;
		if (enemy.Rigidbody.notMovingTimer > 3f)
		{
			stuckAttackTarget = SemiFunc.EnemyGetNearestPhysObject(enemy);
		}
		if (stuckAttackTarget == Vector3.zero || Vector3.Distance(base.transform.position, stuckAttackTarget) > 5f)
		{
			UpdateState(State.Leave);
			return;
		}
		stuckAttackAttempts = 0;
		UpdateState(State.StuckAttack);
	}

	private void PlayerTargetTell()
	{
		if ((bool)playerTarget && playerTarget.isLocal && !playerTarget.isDisabled)
		{
			anim.playTargetedSound(playerTarget.transform.position);
			PostProcessing.Instance.VignetteOverride(new Color(0.5f, 0f, 0f), 0.3f, 1f, 3f, 1f, 0.5f, base.gameObject);
			PostProcessing.Instance.SaturationOverride(-20f, 3f, 1f, 0.5f, base.gameObject);
			PostProcessing.Instance.ContrastOverride(5f, 3f, 1f, 0.5f, base.gameObject);
			GameDirector.instance.CameraImpact.Shake(1f, 0.1f);
			GameDirector.instance.CameraShake.Shake(1f, 0.25f);
			if (!activeVeinEffect)
			{
				Transform overrideTransform = playerTarget.localCamera.GetOverrideTransform();
				GameObject gameObject = UnityEngine.Object.Instantiate(screenVeinEffect, overrideTransform);
				gameObject.transform.localPosition = Vector3.zero;
				gameObject.transform.localRotation = Quaternion.identity;
				activeVeinEffect = gameObject.GetComponent<EnemyShadowScreenVeinEffect>();
			}
			if ((bool)activeVeinEffect)
			{
				activeVeinEffect.Active();
			}
		}
	}

	private void PlayerTargetStopTell()
	{
		if ((bool)playerTargetPrevious && playerTargetPrevious.isLocal && !playerTargetPrevious.isDisabled)
		{
			anim.PlayUntargetedSound(playerTargetPrevious.transform.position);
			PostProcessing.Instance.VignetteOverride(new Color(0.3f, 0.6f, 0.5f), 0.15f, 1f, 2f, 1f, 0.3f, base.gameObject);
			PostProcessing.Instance.SaturationOverride(10f, 2f, 1f, 0.3f, base.gameObject);
			PostProcessing.Instance.ContrastOverride(-3f, 2f, 1f, 0.3f, base.gameObject);
			GameDirector.instance.CameraImpact.Shake(0.5f, 0.05f);
			GameDirector.instance.CameraShake.Shake(1.5f, 0.1f);
		}
	}

	private Vector3 GetLookTargetWorld()
	{
		if (!playerTarget)
		{
			return base.transform.position + base.transform.forward;
		}
		return PlayerTargetEyePos();
	}

	private Vector3 PlayerTargetEyePos()
	{
		Vector3 position;
		if (SemiFunc.IsMultiplayer() && !playerTarget.isLocal)
		{
			position = playerTarget.playerAvatarVisuals.headLookAtTransform.position;
		}
		else
		{
			position = playerTarget.localCamera.GetOverrideTransform().position;
			position.y -= 0.3f;
		}
		return position;
	}

	private Quaternion BuildClampedLocalRotation(Transform _pivot, Transform _parent, Vector3 _targetWorld, float _yawLimit, float _pitchUpLimit, float _pitchDownLimit)
	{
		Vector3 vector = _targetWorld - _pivot.position;
		if (vector.sqrMagnitude <= 0.0001f)
		{
			return Quaternion.identity;
		}
		Quaternion quaternion = Quaternion.LookRotation(vector.normalized, _parent ? _parent.up : Vector3.up);
		Quaternion quaternion2 = Quaternion.Inverse(_parent.rotation) * quaternion;
		Vector3 eulerAngles = (Quaternion.Inverse(Quaternion.identity) * quaternion2).eulerAngles;
		float value = Normalize180(eulerAngles.x);
		float value2 = Normalize180(eulerAngles.y);
		Quaternion quaternion3 = Quaternion.Euler(y: Mathf.Clamp(value2, 0f - _yawLimit, _yawLimit), x: Mathf.Clamp(value, 0f - _pitchUpLimit, _pitchDownLimit), z: 0f);
		return Quaternion.identity * quaternion3;
	}

	private float Normalize180(float angle)
	{
		angle %= 360f;
		if (angle > 180f)
		{
			angle -= 360f;
		}
		if (angle < -180f)
		{
			angle += 360f;
		}
		return angle;
	}

	private float DistanceFromPlayer()
	{
		if (!playerTarget)
		{
			return float.PositiveInfinity;
		}
		Vector3 position = playerTarget.transform.position;
		Vector3 position2 = base.transform.position;
		position.y = 0f;
		position2.y = 0f;
		return Vector3.Distance(position, position2);
	}

	private Collider[] GetCollidingColliders(Transform _collisionChecker, Vector3 _pos)
	{
		return Physics.OverlapBox(_pos, _collisionChecker.lossyScale / 2f, _collisionChecker.rotation, SemiFunc.LayerMaskGetVisionObstruct());
	}

	private Collider[] GetCollidingCollidersCapsule(Vector3 _pos, CapsuleCollider _capsuleReference)
	{
		Transform transform = _capsuleReference.transform;
		Vector3 lossyScale = transform.lossyScale;
		float num;
		float num2;
		Vector3 vector;
		switch (_capsuleReference.direction)
		{
		case 0:
			num = _capsuleReference.radius * Mathf.Max(lossyScale.y, lossyScale.z);
			num2 = _capsuleReference.height * lossyScale.x;
			vector = transform.right;
			break;
		case 1:
			num = _capsuleReference.radius * Mathf.Max(lossyScale.x, lossyScale.z);
			num2 = _capsuleReference.height * lossyScale.y;
			vector = transform.up;
			break;
		case 2:
			num = _capsuleReference.radius * Mathf.Max(lossyScale.x, lossyScale.y);
			num2 = _capsuleReference.height * lossyScale.z;
			vector = transform.forward;
			break;
		default:
			num = _capsuleReference.radius * Mathf.Max(lossyScale.x, lossyScale.z);
			num2 = _capsuleReference.height * lossyScale.y;
			vector = transform.up;
			break;
		}
		float num3 = Mathf.Max(0f, num2 / 2f - num);
		Vector3 point = _pos + vector * num3;
		Vector3 point2 = _pos - vector * num3;
		return Physics.OverlapCapsule(point, point2, num, SemiFunc.LayerMaskGetVisionObstruct());
	}

	private PlayerAvatar GetNearestPlayer()
	{
		PlayerAvatar result = null;
		List<PlayerAvatar> list = SemiFunc.PlayerGetList();
		float num = float.PositiveInfinity;
		foreach (PlayerAvatar item in list)
		{
			float num2 = Vector3.Distance(item.transform.position, base.transform.position);
			if (num2 < num)
			{
				num = num2;
				result = item;
			}
		}
		return result;
	}

	private bool IsColliding(Transform _collisionChecker, Vector3 _pos)
	{
		Collider[] collidingColliders = GetCollidingColliders(_collisionChecker, _pos);
		for (int i = 0; i < collidingColliders.Length; i++)
		{
			if (!collidingColliders[i].transform.IsChildOf(enemy.EnemyParent.transform))
			{
				return true;
			}
		}
		return false;
	}

	private bool IsCollidingCapsule(Vector3 _pos, CapsuleCollider _capsuleReference)
	{
		Collider[] collidingCollidersCapsule = GetCollidingCollidersCapsule(_pos, _capsuleReference);
		for (int i = 0; i < collidingCollidersCapsule.Length; i++)
		{
			if (!collidingCollidersCapsule[i].transform.IsChildOf(enemy.EnemyParent.transform))
			{
				return true;
			}
		}
		return false;
	}

	private bool HandsInPositionToSlap()
	{
		float num = Vector3.Distance(rightWristPivot.position, GetHandTarget(_rightHand: true));
		float num2 = Vector3.Distance(leftWristPivot.position, GetHandTarget(_rightHand: false));
		if (num < 0.15f)
		{
			return num2 < 0.15f;
		}
		return false;
	}

	private bool HandsInDownPositionToSlap()
	{
		Vector3 vector = handAreaUnderSlapReady.position - handAreaUnderSlapReady.localScale / 2f;
		Vector3 vector2 = handAreaUnderSlapReady.position + handAreaUnderSlapReady.localScale / 2f;
		bool num = rightWristPivot.position.x >= vector.x && rightWristPivot.position.x <= vector2.x && rightWristPivot.position.y >= vector.y && rightWristPivot.position.y <= vector2.y && rightWristPivot.position.z >= vector.z && rightWristPivot.position.z <= vector2.z;
		bool flag = leftWristPivot.position.x >= vector.x && leftWristPivot.position.x <= vector2.x && leftWristPivot.position.y >= vector.y && leftWristPivot.position.y <= vector2.y && leftWristPivot.position.z >= vector.z && leftWristPivot.position.z <= vector2.z;
		return num & flag;
	}

	private bool VisionBlocked()
	{
		if (Time.time - visionBlockedCheckTime > 0.2f && (bool)playerTarget)
		{
			Vector3 position = playerTarget.PlayerVisionTarget.VisionTransform.position;
			visionBlockedCheckTime = Time.time;
			Vector3 direction = position - visionTransform.position;
			visionBlocked = Physics.Raycast(visionTransform.position, direction, direction.magnitude, LayerMask.GetMask("Default") + LayerMask.GetMask("PhysGrabObjectHinge"), QueryTriggerInteraction.Ignore);
		}
		return visionBlocked;
	}

	private static double NetNow()
	{
		if (!SemiFunc.IsMultiplayer())
		{
			return Time.time;
		}
		return PhotonNetwork.Time;
	}
}
