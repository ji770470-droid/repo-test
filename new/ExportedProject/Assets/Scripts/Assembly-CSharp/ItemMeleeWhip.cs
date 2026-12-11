using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(ItemMelee), typeof(PhysGrabObject), typeof(PhotonView))]
public class ItemMeleeWhip : MonoBehaviour, IPunObservable
{
	public enum State
	{
		Idle = 0,
		Casting = 1,
		Holding = 2,
		Windup = 3,
		Releasing = 4,
		Retracting = 5,
		Backswing = 6,
		HoldingBackswing = 7,
		Catching = 8,
		Cracked = 9
	}

	private enum GestureAction
	{
		Prepare = 0,
		Strike = 1,
		Cancel = 2,
		Fling = 4
	}

	private sealed class CrackHitWindow
	{
		internal int sequence;

		internal float expires;

		internal float durability;

		internal PlayerAvatar holder;
	}

	private const float LowestEnemyDifficultyMultiplier = 0.65f;

	private const float NonEnemyDurabilityMultiplier = 0.2f;

	public SemiTentacle whip;

	public Transform origin;

	public float reach = 6f;

	public float catchRadius = 0.4f;

	public float castTime = 1.5f;

	public float crackTime = 0.26f;

	public float crackRecoverTime = 0.06f;

	public float retractTime = 1.5f;

	[Range(0f, 30f)]
	public float aimAssistAngle = 10f;

	public float aimAssistRadius = 1f;

	public ParticleSystem crackEffect;

	public HurtCollider crackHurtCollider;

	public float durabilityPerCrackHit = 5f;

	[Range(0f, 1f)]
	public float heldTension = 0.95f;

	public float blockedTime = 0.3f;

	public Vector2 enemyLevel1HoldTime = new Vector2(10f, 12f);

	public Vector2 enemyLevel2HoldTime = new Vector2(7f, 9f);

	public Vector2 enemyLevel3HoldTime = new Vector2(3f, 4f);

	public float tetherSlack = 0.25f;

	public float tetherSpring = 120f;

	public float tetherDamping = 18f;

	public float tetherForceMax = 150f;

	public float tetherAccelerationMax = 40f;

	public float tetherStretchMax = 2f;

	public float windupTime = 0.2f;

	public float flingSpeed = 18f;

	public float flingForceMax = 100f;

	public float releaseTime = 1f;

	public float durabilityPerFling = 5f;

	public float flingWaveSpeed = 24f;

	public float flingBendSize = 0.9f;

	public Sound soundCast = new Sound
	{
		Sounds = Array.Empty<AudioClip>()
	};

	public Sound soundCatch = new Sound
	{
		Sounds = Array.Empty<AudioClip>()
	};

	public Sound soundHoldLoop = new Sound
	{
		Sounds = Array.Empty<AudioClip>()
	};

	public Sound soundFling = new Sound
	{
		Sounds = Array.Empty<AudioClip>()
	};

	public Sound soundCrack = new Sound
	{
		Sounds = Array.Empty<AudioClip>()
	};

	public Sound soundRetract = new Sound
	{
		Sounds = Array.Empty<AudioClip>()
	};

	public Sound soundMove = new Sound
	{
		Sounds = Array.Empty<AudioClip>()
	};

	public Sound soundSwing = new Sound
	{
		Sounds = Array.Empty<AudioClip>()
	};

	public FakeVelocities fakeVelocities;

	public float moveSoundSpeed = 3.5f;

	public float moveSoundSpeedMax = 8f;

	public float moveSoundCooldown = 0.3f;

	public float swingSoundSpeed = 5f;

	public float swingSoundSpeedMax = 12f;

	public float swingSoundCooldown = 0.15f;

	internal State currentState;

	private PhotonView photonView;

	private ItemMelee melee;

	private ItemEquippable equippable;

	private ItemBattery battery;

	private PhysGrabObject physGrabObject;

	private PhysGrabObject target;

	private PlayerAvatar holder;

	private Transform castPoint;

	private Vector3 castPosition;

	private Vector3 flingDirection;

	private float flingPower;

	private float flingWaveDuration;

	private int flingWaveTimestamp;

	private Vector3 backswingDirection;

	private float tetherLength;

	private Vector3 tetherVelocity;

	private float stretchTimer;

	private float restingTension;

	private float stateTimer;

	private float enemyHoldTimer;

	private float obstructionTimer;

	private float requestTimer;

	private float backswingVisualTimer;

	private float backswingImpulseTimer;

	private Vector3 backswingVisualDirection;

	private int localGestureId;

	private int preparedGestureId;

	private readonly ItemMeleeWhipGesture gesture = new ItemMeleeWhipGesture();

	private readonly ItemMeleeWhipFlingGesture flingGesture = new ItemMeleeWhipFlingGesture();

	private Transform previousInputCamera;

	private int sequence;

	private int gestureStartSequence;

	private int targetViewID;

	private int holderViewID;

	private int publishedSequence;

	private int pendingCastSequence = -1;

	private int castTimestamp;

	private SemiTentacleCrackState castPath;

	private byte[] networkState;

	private int recoverySequence;

	private float recoveryRequestTime;

	private readonly Dictionary<int, float> recoveryReplyTimes = new Dictionary<int, float>();

	private float crackHurtTime;

	private int crackPlayerDamage;

	private bool crackPlayerKill;

	private PhysGrabObject crackHitTarget;

	private int crackHitSequence = -1;

	private int crackPlayerReportSequence = -1;

	private readonly List<CrackHitWindow> crackHitWindows = new List<CrackHitWindow>();

	private float holdSoundPitch = 1f;

	private float moveSoundTimer;

	private bool moveSoundReady = true;

	private Vector3 moveSoundVelocity;

	private const int CocoonSoundCount = 4;

	private int cocoonSoundIndex = -1;

	private float swingSoundTimer;

	private bool swingSoundReady = true;

	private Vector3 swingSoundVelocity;

	private readonly RaycastHit[] hits = new RaycastHit[64];

	private readonly Collider[] crackHits = new Collider[64];

	private readonly Collider[] aimHits = new Collider[128];

	private void Awake()
	{
		photonView = GetComponent<PhotonView>();
		melee = GetComponent<ItemMelee>();
		equippable = GetComponent<ItemEquippable>();
		battery = GetComponent<ItemBattery>();
		physGrabObject = GetComponent<PhysGrabObject>();
		restingTension = whip.tension;
		castPoint = new GameObject("Whip Cast Point").transform;
		SceneManager.MoveGameObjectToScene(castPoint.gameObject, base.gameObject.scene);
		if ((bool)crackHurtCollider)
		{
			crackHurtTime = crackHurtCollider.timer;
			crackPlayerDamage = crackHurtCollider.playerDamage;
			crackPlayerKill = crackHurtCollider.playerKill;
			crackHurtCollider.onImpactEnemy.AddListener(CrackHit);
			crackHurtCollider.onImpactPhysObject.AddListener(CrackPhysObjectHit);
			crackHurtCollider.onImpactPlayer.AddListener(CrackPlayerHit);
			crackHurtCollider.gameObject.SetActive(value: false);
			crackHurtCollider.transform.SetParent(castPoint, worldPositionStays: false);
			crackHurtCollider.addRuckusOnPhysHit = true;
		}
	}

	private void Update()
	{
		if ((bool)LevelGenerator.Instance && LevelGenerator.Instance.Generated)
		{
			ReferenceTick();
			RecoveryTick();
			VisualTick();
			HoldSoundTick();
			CocoonSoundTick();
			MoveSoundTick();
			if (!SemiFunc.IsMasterClientOrSingleplayer())
			{
				stateTimer += Time.deltaTime;
				return;
			}
			InterruptionTick();
			EnemyHoldTick();
			PlayerHoldTick();
			StateMachine();
			stateTimer += Time.deltaTime;
		}
	}

	private void FixedUpdate()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && TargetValid(target) && HolderValid(holder) && target.playerGrabbing.Count <= 0 && !target.rb.isKinematic && (!target.isPlayer || PlayerTargetReady(target)))
		{
			if (currentState == State.Releasing)
			{
				ReleasePhysics();
			}
			else if (currentState == State.Holding || currentState == State.HoldingBackswing || currentState == State.Windup)
			{
				TetherPhysics();
			}
		}
	}

	private void OnDisable()
	{
		if ((bool)crackHurtCollider)
		{
			crackHurtCollider.gameObject.SetActive(value: false);
		}
		crackHitTarget = null;
		crackHitSequence = -1;
		crackPlayerReportSequence = -1;
		crackHitWindows.Clear();
		if ((bool)whip)
		{
			whip.SetTension(restingTension);
			whip.SpringIn();
		}
		HoldSoundStop();
		cocoonSoundIndex = -1;
		currentState = State.Idle;
		target = null;
		holder = null;
		targetViewID = 0;
		holderViewID = 0;
		stateTimer = 0f;
		enemyHoldTimer = 0f;
		obstructionTimer = 0f;
		requestTimer = 0f;
		tetherLength = 0f;
		tetherVelocity = Vector3.zero;
		stretchTimer = 0f;
		gesture.Reset();
		flingGesture.Reset();
		flingPower = 0f;
		flingWaveDuration = 0f;
		preparedGestureId = 0;
		backswingVisualTimer = 0f;
		backswingImpulseTimer = 0f;
		sequence = (SemiFunc.IsMasterClientOrSingleplayer() ? (sequence + 1) : (-1));
		gestureStartSequence = sequence;
		publishedSequence = sequence;
		pendingCastSequence = -1;
		castPath = default;
		networkState = null;
		recoverySequence = Mathf.Max(0, sequence);
		recoveryRequestTime = 0f;
		recoveryReplyTimes.Clear();
	}

	private void OnDestroy()
	{
		if ((bool)crackHurtCollider)
		{
			crackHurtCollider.onImpactEnemy.RemoveListener(CrackHit);
			crackHurtCollider.onImpactPhysObject.RemoveListener(CrackPhysObjectHit);
			crackHurtCollider.onImpactPlayer.RemoveListener(CrackPlayerHit);
		}
		if ((bool)castPoint)
		{
			UnityEngine.Object.Destroy(castPoint.gameObject);
		}
	}

	private void StateMachine()
	{
		switch (currentState)
		{
		case State.Casting:
			StateCasting();
			break;
		case State.Holding:
			StateHolding();
			break;
		case State.Windup:
			StateWindup();
			break;
		case State.Releasing:
			StateReleasing();
			break;
		case State.Retracting:
			StateRetracting();
			break;
		case State.Backswing:
			StateBackswing();
			break;
		case State.HoldingBackswing:
			StateHoldingBackswing();
			break;
		case State.Catching:
			StateCatching();
			break;
		case State.Cracked:
			StateCracked();
			break;
		case State.Idle:
			break;
		}
	}

	private void StateCasting()
	{
		if (whip.CrackReachedPoint(castPoint))
		{
			Crack();
		}
		else if (stateTimer >= castTime)
		{
			StateSet(State.Retracting);
		}
	}

	private void StateCatching()
	{
		if ((!target.isPlayer || PlayerTargetReady(target)) && whip.AttachedToPoint(target.transform))
		{
			tetherLength = Vector3.Distance(origin.position, target.centerPoint) + tetherSlack;
			stretchTimer = 0f;
			enemyHoldTimer = EnemyHoldTimeGet();
			StateSet(State.Holding);
		}
		else if (stateTimer >= castTime)
		{
			StateSet(State.Retracting);
		}
	}

	private void StateCracked()
	{
		if (!CrackHitTargetCatch() && stateTimer >= Mathf.Max(crackRecoverTime, crackHurtTime))
		{
			StateSet(State.Retracting);
		}
	}

	private void StateHolding()
	{
		if (!whip.AttachedToPoint(target.transform))
		{
			StateSet(State.Retracting);
		}
	}

	private void StateBackswing()
	{
		if (!(stateTimer < 1.25f))
		{
			preparedGestureId = 0;
			StateSet(State.Idle);
		}
	}

	private void StateHoldingBackswing()
	{
		if (!whip.AttachedToPoint(target.transform))
		{
			StateSet(State.Retracting);
		}
		else if (!(stateTimer < 1.25f))
		{
			preparedGestureId = 0;
			StateSet(State.Holding);
		}
	}

	private void StateWindup()
	{
		if (!whip.AttachedToPoint(target.transform))
		{
			StateSet(State.Retracting);
		}
		else if (!(FlingWaveElapsedGet() < flingWaveDuration))
		{
			StateSet(State.Releasing);
		}
	}

	private void StateReleasing()
	{
		if (stateTimer >= releaseTime)
		{
			StateSet(State.Retracting);
		}
	}

	private void StateRetracting()
	{
		if (whip.FullyRetracted())
		{
			StateSet(State.Idle);
		}
		else if (!(stateTimer < retractTime))
		{
			whip.SpringInDetached();
			StateSet(State.Idle);
		}
	}

	private void StateSet(State _state, bool _playFling = false)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || currentState == _state)
		{
			return;
		}
		if (_state == State.Retracting && !_playFling)
		{
			TetherVelocityCancel();
		}
		if (_state == State.Retracting || _state == State.Releasing || _state == State.Idle)
		{
			tetherVelocity = Vector3.zero;
		}
		int num = sequence + 1;
		StateApply(num, _state, target, holder, castPosition, flingDirection, backswingDirection, tetherLength, _playFling);
		pendingCastSequence = -1;
		if (SemiFunc.IsMultiplayer())
		{
			if (_state == State.Casting)
			{
				pendingCastSequence = sequence;
			}
			else
			{
				StatePublish(_playFling);
			}
		}
	}

	private void StateApply(int _sequence, State _state, PhysGrabObject _target, PlayerAvatar _holder, Vector3 _castPosition, Vector3 _flingDirection, Vector3 _backswingDirection, float _tetherLength, bool _playFling = false, bool _recovery = false)
	{
		if (_sequence <= sequence)
		{
			return;
		}
		State state = currentState;
		sequence = _sequence;
		currentState = _state;
		if ((_state == State.Idle && state != State.Backswing) || (_state == State.Holding && state == State.Catching))
		{
			gestureStartSequence = sequence;
		}
		crackHitTarget = null;
		stateTimer = 0f;
		obstructionTimer = 0f;
		target = _target;
		holder = _holder;
		castPosition = _castPosition;
		flingDirection = _flingDirection;
		backswingDirection = _backswingDirection;
		tetherLength = _tetherLength;
		if (_state == State.Backswing || _state == State.HoldingBackswing)
		{
			if (!_recovery && backswingVisualTimer <= 0f)
			{
				BackswingVisualStart(backswingDirection);
			}
		}
		else
		{
			backswingVisualTimer = 0f;
			backswingImpulseTimer = 0f;
		}
		if (_state == State.Idle || _state == State.Retracting)
		{
			enemyHoldTimer = 0f;
		}
		if (_state != State.Windup)
		{
			whip.OverrideAttachedWaveReset();
		}
		if (!_recovery && state != State.Cracked && (_state == State.Catching || _state == State.Cracked))
		{
			CrackImpactPlay();
		}
		if (_state == State.Holding && state == State.Catching)
		{
			gesture.Reset();
			flingGesture.Reset();
			requestTimer = 0f;
		}
		if (_state != State.Backswing && _state != State.HoldingBackswing)
		{
			preparedGestureId = 0;
		}
		if (_recovery || _state == State.Idle || _state == State.Releasing || _state == State.Retracting)
		{
			cocoonSoundIndex = -1;
		}
		else if (_state == State.Catching)
		{
			cocoonSoundIndex = 0;
		}
		if (!_recovery)
		{
			StateSound(_state, state, _playFling);
		}
		if ((_state == State.Retracting) & _playFling)
		{
			whip.SpringInDetached();
		}
		else if (_state == State.Releasing || _state == State.Retracting)
		{
			whip.SpringIn();
		}
		if (_state == State.Idle)
		{
			castPath = default;
			target = null;
			holder = null;
			targetViewID = 0;
			holderViewID = 0;
			tetherLength = 0f;
			stretchTimer = 0f;
		}
	}

	private void LateUpdate()
	{
		if ((bool)LevelGenerator.Instance && LevelGenerator.Instance.Generated)
		{
			InputTick();
		}
	}

	private void InputTick()
	{
		if (requestTimer > 0f)
		{
			requestTimer -= Time.deltaTime;
			gesture.Reset();
			flingGesture.Reset();
			return;
		}
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarLocal();
		if (!GestureCanUse(playerAvatar))
		{
			GestureCancel(playerAvatar);
			return;
		}
		Transform overrideTransform = playerAvatar.localCamera.GetOverrideTransform();
		if (!playerAvatar.localCamera.GetOverrideActive() && (bool)CameraAim.Instance)
		{
			overrideTransform = CameraAim.Instance.transform;
		}
		if (previousInputCamera != overrideTransform)
		{
			GestureCancel(playerAvatar);
			previousInputCamera = overrideTransform;
		}
		Vector2 input = InputManager.instance.GrabCursorLookGet(clampInput: false);
		bool gamepad = InputManager.instance.CurrentMode == InputModes.Gamepad;
		if (currentState == State.Holding || currentState == State.HoldingBackswing)
		{
			FlingInputTick(playerAvatar, overrideTransform, input, gamepad);
			return;
		}
		flingGesture.Reset();
		Vector3 _capturedAim;
		Vector3 _backswing;
		switch (gesture.Tick(overrideTransform.forward, overrideTransform.right, overrideTransform.up, input, gamepad, _throw: false, Time.deltaTime, out _capturedAim, out _backswing))
		{
		case ItemMeleeWhipGesture.Action.Prepare:
			localGestureId++;
			BackswingVisualStart(_backswing);
			GestureRequest(playerAvatar, GestureAction.Prepare, _capturedAim, _backswing);
			break;
		case ItemMeleeWhipGesture.Action.Strike:
			BackswingVisualStop();
			requestTimer = 0.3f;
			GestureRequest(playerAvatar, GestureAction.Strike, _capturedAim, _backswing);
			break;
		case ItemMeleeWhipGesture.Action.Cancel:
			BackswingVisualStop();
			GestureRequest(playerAvatar, GestureAction.Cancel, Vector3.zero, Vector3.zero);
			break;
		}
	}

	private void FlingInputTick(PlayerAvatar _player, Transform _camera, Vector2 _input, bool _gamepad)
	{
		gesture.Reset();
		Vector3 targetDirection = (target ? (whip.GrabAnchorPosition() - _camera.position) : Vector3.zero);
		Vector3 _direction;
		Vector3 _bend;
		float _power;
		switch (flingGesture.Tick(_camera.forward, _camera.right, _camera.up, _input, _gamepad, targetDirection, Time.deltaTime, out _direction, out _bend, out _power))
		{
		case ItemMeleeWhipGesture.Action.Prepare:
			localGestureId++;
			BackswingVisualStart(_bend);
			GestureRequest(_player, GestureAction.Prepare, _direction, _bend);
			break;
		case ItemMeleeWhipGesture.Action.Strike:
			BackswingVisualStop();
			requestTimer = 0.3f;
			GestureRequest(_player, GestureAction.Fling, _direction, _bend, _power);
			break;
		case ItemMeleeWhipGesture.Action.Cancel:
			BackswingVisualStop();
			GestureRequest(_player, GestureAction.Cancel, Vector3.zero, Vector3.zero);
			break;
		}
	}

	private bool GestureCanUse(PlayerAvatar _player)
	{
		if ((currentState == State.Idle || currentState == State.Holding || currentState == State.Backswing || currentState == State.HoldingBackswing) && physGrabObject.heldByLocalPlayer && (bool)PlayerController.instance && PlayerController.instance.InputDisableTimer <= 0f && Application.isFocused && (bool)InputManager.instance && !InputManager.instance.ExpressionWheelActive() && (!CameraAim.Instance || (!CameraAim.Instance.AimTargetActive && !CameraAim.Instance.overrideAimStop)) && (!GameDirector.instance || !GameDirector.instance.DisableInput) && !SemiFunc.InputHold(InputKey.Rotate) && !SemiFunc.InputHold(InputKey.PushPull) && HolderValid(_player) && melee.currentState != ItemMelee.State.Broken)
		{
			if ((bool)battery)
			{
				return battery.batteryLife > 0f;
			}
			return true;
		}
		return false;
	}

	private void GestureCancel(PlayerAvatar _player)
	{
		if (gesture.Prepared || flingGesture.Prepared)
		{
			if ((bool)_player && physGrabObject.heldByLocalPlayer)
			{
				GestureRequest(_player, GestureAction.Cancel, Vector3.zero, Vector3.zero);
			}
			BackswingVisualStop();
		}
		gesture.Reset();
		flingGesture.Reset();
	}

	private void GestureRequest(PlayerAvatar _player, GestureAction _action, Vector3 _aim, Vector3 _backswing, float _power = 0f)
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("UseRPC", RpcTarget.MasterClient, _player.photonView.ViewID, localGestureId, sequence, (int)_action, _aim, _backswing, _power);
		}
		else
		{
			GestureApply(_player, localGestureId, sequence, _action, _aim, _backswing, _power);
		}
	}

	private void GestureApply(PlayerAvatar _player, int _gestureId, int _sequence, GestureAction _action, Vector3 _aim, Vector3 _backswing, float _power = 0f)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !HolderValid(_player))
		{
			return;
		}
		switch (_action)
		{
		case GestureAction.Fling:
			if ((currentState == State.Holding || currentState == State.HoldingBackswing) && _sequence >= gestureStartSequence && _sequence <= sequence && (currentState != State.HoldingBackswing || (_gestureId == preparedGestureId && preparedGestureId != 0)) && !(holder != _player) && TargetValid(target) && target.playerGrabbing.Count <= 0 && melee.currentState != ItemMelee.State.Broken && (!battery || !(battery.batteryLife <= 0f)) && ItemMeleeWhipGesture.DirectionValid(_aim) && ItemMeleeWhipGesture.DirectionValid(_backswing) && float.IsFinite(_power) && !(_power <= 0f))
			{
				FlingStart(_aim, _backswing, Mathf.Clamp01(_power));
			}
			return;
		case GestureAction.Prepare:
			GesturePrepare(_player, _gestureId, _sequence, _aim, _backswing);
			return;
		case GestureAction.Strike:
			if (currentState == State.Idle || currentState == State.Holding)
			{
				if (_sequence >= gestureStartSequence && _sequence <= sequence)
				{
					backswingDirection = (ItemMeleeWhipGesture.DirectionValid(_backswing) ? _backswing.normalized : Vector3.zero);
					UseDirection(_player, _aim);
				}
				return;
			}
			break;
		}
		if (_gestureId == preparedGestureId && preparedGestureId != 0 && !(holder != _player) && (currentState == State.Backswing || currentState == State.HoldingBackswing))
		{
			preparedGestureId = 0;
			switch (_action)
			{
			case GestureAction.Strike:
				UseDirection(_player, _aim);
				break;
			case GestureAction.Cancel:
				StateSet((currentState != State.Backswing) ? State.Holding : State.Idle);
				break;
			}
		}
	}

	private void GesturePrepare(PlayerAvatar _player, int _gestureId, int _sequence, Vector3 _aim, Vector3 _backswing)
	{
		if (_gestureId > 0 && (currentState == State.Idle || currentState == State.Holding) && _sequence >= gestureStartSequence && _sequence <= sequence && melee.currentState != ItemMelee.State.Broken && (!battery || !(battery.batteryLife <= 0f)) && ItemMeleeWhipGesture.DirectionValid(_aim) && ItemMeleeWhipGesture.DirectionValid(_backswing) && (currentState != State.Holding || !(holder != _player)) && (currentState != State.Holding || TargetValid(target)) && (currentState != State.Idle || whip.FullyRetracted()))
		{
			preparedGestureId = _gestureId;
			flingDirection = _aim.normalized;
			backswingDirection = _backswing.normalized;
			holder = _player;
			holderViewID = _player.photonView.ViewID;
			StateSet((currentState == State.Idle) ? State.Backswing : State.HoldingBackswing);
		}
	}

	private void Use(PlayerAvatar _player)
	{
		if (HolderValid(_player))
		{
			UseDirection(_player, AimDirection(_player));
		}
	}

	private void UseDirection(PlayerAvatar _player, Vector3 _direction)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && HolderValid(_player) && melee.currentState != ItemMelee.State.Broken && (!battery || !(battery.batteryLife <= 0f)) && ItemMeleeWhipGesture.DirectionValid(_direction))
		{
			if (currentState == State.Idle || currentState == State.Backswing)
			{
				Cast(_player, _direction.normalized);
			}
			else if ((currentState == State.HoldingBackswing || (currentState == State.Holding && stateTimer >= 0.2f)) && holder == _player && TargetValid(target))
			{
				StateSet(State.Retracting);
			}
		}
	}

	private void FlingStart(Vector3 _direction, Vector3 _bend, float _power)
	{
		flingDirection = _direction.normalized;
		backswingDirection = _bend.normalized;
		flingPower = _power;
		float num = Vector3.Distance(origin.position, target.centerPoint);
		flingWaveDuration = Mathf.Clamp(Mathf.Max(windupTime, num / Mathf.Max(0.01f, flingWaveSpeed)), 0.12f, 0.5f);
		flingWaveTimestamp = PhotonNetwork.ServerTimestamp;
		StateSet(State.Windup);
	}

	private float FlingWaveElapsedGet()
	{
		return Mathf.Min(stateTimer, flingWaveDuration);
	}

	private bool HolderValid(PlayerAvatar _player)
	{
		if ((bool)_player && !_player.isDisabled && !_player.deadSet && (bool)_player.physGrabber && (bool)_player.localCamera && physGrabObject.isActiveAndEnabled && !physGrabObject.dead && physGrabObject.playerGrabbing.Contains(_player.physGrabber))
		{
			if ((bool)equippable)
			{
				if (!equippable.IsEquipped() && !equippable.isEquipping)
				{
					return !equippable.isUnequipping;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	private Vector3 AimDirection(PlayerAvatar _player)
	{
		Transform overrideTransform = _player.localCamera.GetOverrideTransform();
		Vector3 vector = _player.physGrabber.physGrabPointPullerPosition - overrideTransform.position;
		if (vector.sqrMagnitude < 0.0001f)
		{
			return overrideTransform.forward;
		}
		return vector.normalized;
	}

	private void Cast(PlayerAvatar _player, Vector3 _direction)
	{
		if (whip.FullyRetracted())
		{
			holder = _player;
			holderViewID = _player.photonView.ViewID;
			flingDirection = _direction;
			if (!CrackPositionTryGet(_player, _direction, out castPosition))
			{
				StateSet(State.Retracting);
				return;
			}
			target = null;
			targetViewID = 0;
			tetherLength = 0f;
			stretchTimer = 0f;
			StateSet(State.Casting);
		}
	}

	private bool CrackPositionTryGet(PlayerAvatar _player, Vector3 _direction, out Vector3 _position)
	{
		Vector3 position = _player.localCamera.GetOverrideTransform().position;
		_position = position + _direction * reach;
		int num = Physics.RaycastNonAlloc(position, _direction, hits, reach, SemiFunc.LayerMaskGetVisionObstruct(), QueryTriggerInteraction.Ignore);
		if (num == hits.Length)
		{
			return false;
		}
		float num2 = float.PositiveInfinity;
		PhysGrabObject physGrabObject = null;
		for (int i = 0; i < num; i++)
		{
			RaycastHit raycastHit = hits[i];
			if (!IgnoreCollider(raycastHit.collider) && !(raycastHit.distance >= num2))
			{
				num2 = raycastHit.distance;
				_position = raycastHit.point;
				physGrabObject = ColliderTargetGet(raycastHit.collider);
			}
		}
		if (!TargetValid(physGrabObject) || physGrabObject.playerGrabbing.Count > 0)
		{
			AimAssistTryGet(position, _direction, ref _position);
		}
		return CrackPathTryClip(ref _position);
	}

	private bool CrackPathTryClip(ref Vector3 _position)
	{
		Vector3 vector = _position - origin.position;
		float num = vector.magnitude;
		if (num <= 0.001f)
		{
			return true;
		}
		int num2 = Physics.RaycastNonAlloc(origin.position, vector / num, hits, num, SemiFunc.LayerMaskGetVisionObstruct(), QueryTriggerInteraction.Ignore);
		if (num2 == hits.Length)
		{
			return false;
		}
		for (int i = 0; i < num2; i++)
		{
			RaycastHit raycastHit = hits[i];
			if (!IgnoreCollider(raycastHit.collider) && !(raycastHit.distance >= num))
			{
				num = raycastHit.distance;
				_position = raycastHit.point;
			}
		}
		return true;
	}

	private void AimAssistTryGet(Vector3 _aimOrigin, Vector3 _direction, ref Vector3 _position)
	{
		if (aimAssistAngle <= 0f || aimAssistRadius <= 0f)
		{
			return;
		}
		int num = Physics.OverlapSphereNonAlloc(_aimOrigin, reach, aimHits, SemiFunc.LayerMaskGetPlayersAndPhysObjects(), QueryTriggerInteraction.Ignore);
		if (num == aimHits.Length)
		{
			return;
		}
		float num2 = float.PositiveInfinity;
		for (int i = 0; i < num; i++)
		{
			Collider collider = aimHits[i];
			if (IgnoreCollider(collider) || !ColliderSupportsClosestPoint(collider))
			{
				continue;
			}
			PhysGrabObject physGrabObject = ColliderTargetGet(collider);
			if (TargetValid(physGrabObject) && physGrabObject.playerGrabbing.Count <= 0)
			{
				float num3 = Mathf.Clamp(Vector3.Dot(collider.bounds.center - _aimOrigin, _direction), 0f, reach);
				Vector3 vector = collider.ClosestPoint(_aimOrigin + _direction * num3);
				float num4 = ItemMeleeWhipAim.Score(vector - _aimOrigin, _direction, reach, aimAssistAngle, aimAssistRadius);
				if (!(num4 >= num2) && !ObstructedFrom(_aimOrigin, vector, physGrabObject) && !Obstructed(vector, physGrabObject))
				{
					num2 = num4;
					_position = vector;
				}
			}
		}
	}

	private float FlingSpeedGet()
	{
		float result = flingSpeed * flingPower;
		if (!target || !target.rb)
		{
			return result;
		}
		return Mathf.Min(result, flingForceMax / Mathf.Max(0.01f, target.rb.mass));
	}

	private void Crack()
	{
		castPosition = whip.TipPositionGet();
		target = CrackTargetGet();
		PlayerCatchStart();
		targetViewID = (((bool)target && (bool)target.photonView) ? target.photonView.ViewID : 0);
		StateSet(target ? State.Catching : State.Cracked);
	}

	private PhysGrabObject CrackTargetGet()
	{
		int num = Physics.OverlapSphereNonAlloc(castPosition, catchRadius, crackHits, SemiFunc.LayerMaskGetVisionObstruct(), QueryTriggerInteraction.Ignore);
		if (num == crackHits.Length)
		{
			return null;
		}
		float num2 = float.PositiveInfinity;
		PhysGrabObject physGrabObject = null;
		Vector3 end = castPosition;
		for (int i = 0; i < num; i++)
		{
			Collider collider = crackHits[i];
			if (!IgnoreCollider(collider) && ColliderSupportsClosestPoint(collider))
			{
				Vector3 vector = collider.ClosestPoint(castPosition);
				float sqrMagnitude = (vector - castPosition).sqrMagnitude;
				if (!(sqrMagnitude >= num2))
				{
					num2 = sqrMagnitude;
					end = vector;
					physGrabObject = ColliderTargetGet(collider);
				}
			}
		}
		if (!TargetValid(physGrabObject) || physGrabObject.playerGrabbing.Count > 0 || Obstructed(castPosition, physGrabObject))
		{
			return null;
		}
		if (Obstructed(end, physGrabObject) || ObstructedFrom(castPosition, end, physGrabObject))
		{
			return null;
		}
		return physGrabObject;
	}

	private bool ColliderSupportsClosestPoint(Collider _collider)
	{
		if (!(_collider is BoxCollider) && !(_collider is SphereCollider) && !(_collider is CapsuleCollider))
		{
			if (_collider is MeshCollider meshCollider)
			{
				return meshCollider.convex;
			}
			return false;
		}
		return true;
	}

	private bool TargetValid(PhysGrabObject _target)
	{
		if (!_target || !_target.isActiveAndEnabled || _target.dead || !_target.rb || _target == physGrabObject || _target.transform.IsChildOf(base.transform) || _target.transform.IsChildOf(holder ? holder.transform : base.transform))
		{
			return false;
		}
		if (_target.isPlayer)
		{
			PlayerTumble component = _target.GetComponent<PlayerTumble>();
			PlayerAvatar playerAvatar = (component ? component.playerAvatar : null);
			if (!playerAvatar || playerAvatar == holder || !playerAvatar.isActiveAndEnabled || playerAvatar.isDisabled || playerAvatar.deadSet || playerAvatar.tumble != component || !component.isActiveAndEnabled)
			{
				return false;
			}
		}
		else if (_target.rb.isKinematic)
		{
			return false;
		}
		if ((bool)_target.GetComponent<PhysGrabCart>() || (bool)_target.GetComponent<PhysGrabHinge>())
		{
			return false;
		}
		if (_target.TryGetComponent<ItemEquippable>(out var component2) && component2.IsEquipped())
		{
			return false;
		}
		if (SemiFunc.IsMultiplayer() && (!_target.photonView || _target.photonView.ViewID == 0))
		{
			return false;
		}
		if (_target.isEnemy && (!_target.enemyRigidbody || !_target.enemyRigidbody.enemy.HasStateStunned))
		{
			return false;
		}
		return true;
	}

	private PhysGrabObject ColliderTargetGet(Collider _collider)
	{
		PhysGrabObject componentInParent = _collider.GetComponentInParent<PhysGrabObject>();
		if ((bool)componentInParent)
		{
			return componentInParent;
		}
		PlayerAvatar playerAvatar = _collider.GetComponentInParent<PlayerAvatar>();
		if (!playerAvatar)
		{
			PlayerController componentInParent2 = _collider.GetComponentInParent<PlayerController>();
			if ((bool)componentInParent2)
			{
				playerAvatar = componentInParent2.playerAvatarScript;
			}
		}
		if (!playerAvatar)
		{
			PlayerAvatarCollision componentInParent3 = _collider.GetComponentInParent<PlayerAvatarCollision>();
			if ((bool)componentInParent3)
			{
				playerAvatar = componentInParent3.PlayerAvatar;
			}
		}
		if (!playerAvatar)
		{
			PlayerAvatarVisuals componentInParent4 = _collider.GetComponentInParent<PlayerAvatarVisuals>();
			if ((bool)componentInParent4)
			{
				playerAvatar = componentInParent4.playerAvatar;
			}
		}
		if (!playerAvatar || !playerAvatar.tumble)
		{
			return null;
		}
		return playerAvatar.tumble.physGrabObject;
	}

	private bool PlayerTargetReady(PhysGrabObject _target)
	{
		PlayerTumble component = _target.GetComponent<PlayerTumble>();
		if ((bool)component && component.isTumbling && (bool)component.playerAvatar)
		{
			return component.playerAvatar.isTumbling;
		}
		return false;
	}

	private void PlayerCatchStart()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)target && target.isPlayer)
		{
			PlayerTumble component = target.GetComponent<PlayerTumble>();
			component.OverrideTumbleHold(0.25f);
			if (!component.isTumbling)
			{
				component.TumbleSet(_isTumbling: true, _playerInput: false);
			}
		}
	}

	private float EnemyHoldTimeGet()
	{
		if (!target.isEnemy)
		{
			return 0f;
		}
		EnemyParent.Difficulty difficulty = target.enemyRigidbody.enemy.EnemyParent.difficulty;
		Vector2 vector = enemyLevel2HoldTime;
		switch (difficulty)
		{
		case EnemyParent.Difficulty.Difficulty1:
			vector = enemyLevel1HoldTime;
			break;
		case EnemyParent.Difficulty.Difficulty3:
			vector = enemyLevel3HoldTime;
			break;
		}
		return UnityEngine.Random.Range(vector.x, vector.y);
	}

	private void EnemyHoldTick()
	{
		if ((bool)target && target.isEnemy && (currentState == State.Holding || currentState == State.HoldingBackswing || currentState == State.Windup))
		{
			if (enemyHoldTimer <= 0f)
			{
				StateSet(State.Retracting);
			}
			else
			{
				enemyHoldTimer = Mathf.Max(0f, enemyHoldTimer - Time.deltaTime);
			}
		}
	}

	private void PlayerHoldTick()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)target && target.isPlayer && (currentState == State.Catching || currentState == State.Holding || currentState == State.HoldingBackswing || currentState == State.Windup || currentState == State.Releasing) && TargetValid(target) && PlayerTargetReady(target))
		{
			target.GetComponent<PlayerTumble>().OverrideTumbleHold(0.25f);
		}
	}

	private bool IgnoreCollider(Collider _collider)
	{
		if ((bool)_collider && !_collider.transform.IsChildOf(base.transform))
		{
			if ((bool)holder)
			{
				if (!_collider.transform.IsChildOf(holder.transform))
				{
					if ((bool)holder.tumble)
					{
						return ColliderTargetGet(_collider) == holder.tumble.physGrabObject;
					}
					return false;
				}
				return true;
			}
			return false;
		}
		return true;
	}

	private bool Obstructed(Vector3 _end, PhysGrabObject _allowedTarget = null)
	{
		return ObstructedFrom(origin.position, _end, _allowedTarget);
	}

	private bool ObstructedFrom(Vector3 _start, Vector3 _end, PhysGrabObject _allowedTarget)
	{
		Vector3 vector = _end - _start;
		if (vector.sqrMagnitude <= 0.0001f)
		{
			return false;
		}
		int num = Physics.RaycastNonAlloc(_start, vector.normalized, hits, vector.magnitude, SemiFunc.LayerMaskGetVisionObstruct(), QueryTriggerInteraction.Ignore);
		if (num == hits.Length)
		{
			return true;
		}
		for (int i = 0; i < num; i++)
		{
			Collider collider = hits[i].collider;
			if (!IgnoreCollider(collider))
			{
				PhysGrabObject physGrabObject = ColliderTargetGet(collider);
				if (!physGrabObject || (!(physGrabObject == target) && !(physGrabObject == _allowedTarget)))
				{
					return true;
				}
			}
		}
		return false;
	}

	private void InterruptionTick()
	{
		if (currentState == State.Idle || currentState == State.Retracting)
		{
			return;
		}
		if (!HolderValid(holder) || (!target && (targetViewID != 0 || (currentState != State.Casting && currentState != State.Backswing && currentState != State.Cracked))))
		{
			StateSet(State.Retracting);
		}
		else
		{
			if (!target)
			{
				return;
			}
			if (!TargetValid(target) || target.playerGrabbing.Count > 0 || (target.isPlayer && currentState != State.Catching && !PlayerTargetReady(target)) || (currentState == State.Catching && Vector3.Distance(origin.position, target.centerPoint) > reach + 1f))
			{
				StateSet(State.Retracting);
				return;
			}
			if (Obstructed(target.centerPoint))
			{
				obstructionTimer += Time.deltaTime;
			}
			else
			{
				obstructionTimer = 0f;
			}
			if (obstructionTimer >= blockedTime)
			{
				StateSet(State.Retracting);
			}
		}
	}

	private void TetherPhysics()
	{
		if (tetherLength <= 0f)
		{
			return;
		}
		Vector3 vector = origin.position - target.centerPoint;
		float magnitude = vector.magnitude;
		float num = magnitude - tetherLength;
		if (TetherOverstretched(num))
		{
			return;
		}
		target.NetworkTrackerOverride();
		if (target.isEnemy)
		{
			target.enemyRigidbody.enemy.StateStunned.Set(0.2f);
		}
		TetherVelocityTick();
		if (!(magnitude <= 0.001f))
		{
			Vector3 vector2 = vector / magnitude;
			vector2.y = 0f;
			if (!(num <= 0f) && !Obstructed(target.centerPoint))
			{
				float separatingSpeed = Vector3.Dot(physGrabObject.rb.GetPointVelocity(origin.position) - target.rb.linearVelocity, vector2);
				float forceMax = Mathf.Min(tetherForceMax, target.rb.mass * tetherAccelerationMax);
				float num2 = ItemMeleeWhipTether.PullForce(num, separatingSpeed, target.rb.mass, Time.fixedDeltaTime, tetherSpring, tetherDamping, forceMax);
				target.rb.AddForce(vector2 * num2, ForceMode.Force);
				tetherVelocity += vector2 * (num2 / target.rb.mass * Time.fixedDeltaTime);
			}
		}
	}

	private void TetherVelocityTick()
	{
		float magnitude = tetherVelocity.magnitude;
		if (magnitude <= 0.0001f)
		{
			tetherVelocity = Vector3.zero;
			return;
		}
		Vector3 vector = tetherVelocity / magnitude;
		float num = Mathf.Max(0f, Vector3.Dot(target.rb.linearVelocity, vector));
		tetherVelocity = vector * (Mathf.Min(magnitude, num) * Mathf.Exp(0f - Time.fixedDeltaTime));
	}

	private void TetherVelocityCancel()
	{
		Vector3 vector = tetherVelocity;
		tetherVelocity = Vector3.zero;
		if (!target || !target.rb || target.rb.isKinematic || target.playerGrabbing.Count > 0)
		{
			return;
		}
		float magnitude = vector.magnitude;
		if (!(magnitude <= 0.01f))
		{
			Vector3 vector2 = vector / magnitude;
			float num = Mathf.Clamp(Vector3.Dot(target.rb.linearVelocity, vector2), 0f, magnitude);
			if (!(num <= 0f))
			{
				target.rb.linearVelocity -= vector2 * num;
				target.NetworkTrackerOverride(0.5f);
			}
		}
	}

	private float TargetDifficultyMultiplierGet()
	{
		if (!target.isEnemy)
		{
			return 1f;
		}
		return target.enemyRigidbody.enemy.EnemyParent.difficulty switch
		{
			EnemyParent.Difficulty.Difficulty1 => 0.65f, 
			EnemyParent.Difficulty.Difficulty3 => 1.35f, 
			_ => 1f, 
		};
	}

	private bool TetherOverstretched(float _extension)
	{
		if (_extension > tetherStretchMax)
		{
			stretchTimer += Time.fixedDeltaTime * TargetDifficultyMultiplierGet();
		}
		else
		{
			stretchTimer = 0f;
		}
		if (stretchTimer < blockedTime && _extension <= tetherStretchMax * 2f)
		{
			return false;
		}
		StateSet(State.Retracting);
		return true;
	}

	private void ReleasePhysics()
	{
		float num = FlingSpeedGet();
		if (target.isPlayer)
		{
			target.GetComponent<PlayerTumble>().OverrideTumbleHold(releaseTime);
		}
		target.rb.linearVelocity = flingDirection * num;
		target.NetworkTrackerOverride(0.5f);
		if ((bool)battery && durabilityPerFling > 0f && !SemiFunc.RunIsShop())
		{
			float num2 = (target.isEnemy ? TargetDifficultyMultiplierGet() : 0.13f);
			float num3 = durabilityPerFling * num2;
			battery.batteryLife = Mathf.Max(0f, battery.batteryLife - num3);
			battery.TriggerSmallBatteryDeduction();
		}
		StateSet(State.Retracting, _playFling: true);
	}

	private void CrackHitWindowStart()
	{
		crackHitSequence = sequence;
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		for (int num = crackHitWindows.Count - 1; num >= 0; num--)
		{
			if (crackHitWindows[num].expires <= Time.time)
			{
				crackHitWindows.RemoveAt(num);
			}
		}
		crackHitWindows.Add(new CrackHitWindow
		{
			sequence = crackHitSequence,
			expires = Time.time + Mathf.Max(3f, crackHurtTime),
			durability = durabilityPerCrackHit,
			holder = holder
		});
	}

	private void CrackHit()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		CrackDurabilityUse(crackHitSequence, null, 1f);
		if (currentState != State.Cracked || (bool)target || (bool)crackHitTarget || crackHitSequence != sequence)
		{
			return;
		}
		Enemy onImpactEnemyEnemy = crackHurtCollider.onImpactEnemyEnemy;
		if ((bool)onImpactEnemyEnemy && onImpactEnemyEnemy.HasRigidbody)
		{
			PhysGrabObject physGrabObject = onImpactEnemyEnemy.Rigidbody.physGrabObject;
			if (TargetValid(physGrabObject) && physGrabObject.playerGrabbing.Count <= 0 && !Obstructed(castPosition, physGrabObject))
			{
				crackHitTarget = physGrabObject;
			}
		}
	}

	private bool CrackHitTargetCatch()
	{
		if (!TargetValid(crackHitTarget) || crackHitTarget.playerGrabbing.Count > 0)
		{
			return false;
		}
		target = crackHitTarget;
		targetViewID = (target.photonView ? target.photonView.ViewID : 0);
		StateSet(State.Catching);
		return true;
	}

	private void CrackPhysObjectHit()
	{
		CrackDurabilityUse(crackHitSequence, null, 0.2f);
	}

	private void CrackPlayerHit()
	{
		PlayerAvatar onImpactPlayerAvatar = crackHurtCollider.onImpactPlayerAvatar;
		if ((bool)onImpactPlayerAvatar && crackHitSequence >= 0 && crackPlayerReportSequence != crackHitSequence && (!SemiFunc.IsMultiplayer() || onImpactPlayerAvatar.photonView.IsMine))
		{
			crackPlayerReportSequence = crackHitSequence;
			if (!onImpactPlayerAvatar.tumble || onImpactPlayerAvatar.tumble.physGrabObject != target)
			{
				whip.PlayerCameraWrapOverride(onImpactPlayerAvatar, crackHurtCollider.playerStunTime);
			}
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				CrackDurabilityUse(crackHitSequence, onImpactPlayerAvatar, 0.2f);
				return;
			}
			photonView.RPC("CrackPlayerHitRPC", RpcTarget.MasterClient, crackHitSequence, onImpactPlayerAvatar.photonView.ViewID);
		}
	}

	private void CrackDurabilityUse(int _sequence, PlayerAvatar _player, float _multiplier)
	{
		if (!base.isActiveAndEnabled || !SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		foreach (CrackHitWindow crackHitWindow in crackHitWindows)
		{
			if (crackHitWindow.sequence != _sequence || crackHitWindow.expires <= Time.time || crackHitWindow.durability <= 0f)
			{
				continue;
			}
			if (!_player || !(_player == crackHitWindow.holder))
			{
				float num = crackHitWindow.durability * _multiplier;
				crackHitWindow.durability = 0f;
				if ((bool)battery && !SemiFunc.RunIsShop())
				{
					battery.batteryLife = Mathf.Max(0f, battery.batteryLife - num);
					battery.TriggerSmallBatteryDeduction();
				}
			}
			break;
		}
	}

	private AudioSource SoundPlay(Sound _sound, Transform _target)
	{
		if (_sound == null || _sound.Sounds == null || _sound.Sounds.Length == 0)
		{
			return null;
		}
		return _sound.Play(_target);
	}

	private void CrackSoundPlay()
	{
		if (soundCrack != null && soundCrack.Sounds != null && soundCrack.Sounds.Length != 0)
		{
			soundCrack.Play(castPosition);
		}
	}

	private void CrackImpactPlay()
	{
		castPoint.position = castPosition;
		GameDirector.instance.CameraShake.ShakeDistance(1.5f, 2f, 8f, castPosition, 0.1f);
		GameDirector.instance.CameraImpact.ShakeDistance(3f, 2f, 8f, castPosition, 0.05f);
		if ((bool)crackEffect)
		{
			ParticleSystem particleSystem = UnityEngine.Object.Instantiate(crackEffect, castPosition, Quaternion.LookRotation(flingDirection));
			particleSystem.gameObject.SetActive(value: true);
			particleSystem.Play(withChildren: true);
			UnityEngine.Object.Destroy(particleSystem.gameObject, 3f);
		}
		if ((bool)crackHurtCollider)
		{
			crackHurtCollider.gameObject.SetActive(value: false);
			crackHurtCollider.ignoreObjects.Clear();
			crackHurtCollider.ignoreObjects.Add(physGrabObject);
			crackHurtCollider.ignorePlayers.Clear();
			if ((bool)holder)
			{
				crackHurtCollider.ignorePlayers.Add(holder);
			}
			crackHurtCollider.playerCausingHurtOverride = holder;
			crackHurtCollider.timer = crackHurtTime;
			bool flag = SemiFunc.RunIsArena() || SemiFunc.RunIsShop();
			crackHurtCollider.playerLogic = true;
			crackHurtCollider.playerDamage = (flag ? crackPlayerDamage : 0);
			crackHurtCollider.playerKill = flag && crackPlayerKill;
			CrackHitWindowStart();
			crackHurtCollider.transform.SetPositionAndRotation(castPosition, Quaternion.LookRotation(flingDirection));
			crackHurtCollider.gameObject.SetActive(value: true);
		}
	}

	private void StateSound(State _state, State _previousState, bool _playFling)
	{
		Transform transform = (target ? target.transform : origin);
		switch (_state)
		{
		case State.Casting:
			SoundPlay(soundCast, origin);
			melee.SwingFeedback();
			break;
		case State.Catching:
		case State.Cracked:
			if (_previousState != State.Cracked)
			{
				CrackSoundPlay();
			}
			break;
		case State.Holding:
			if (_previousState == State.Catching)
			{
				SoundPlay(soundCatch, transform);
			}
			break;
		case State.Retracting:
			if (_playFling)
			{
				SoundPlay(soundFling, transform);
				Vector3 position = (target ? target.centerPoint : origin.position);
				GameDirector.instance.CameraShake.ShakeDistance(2f, 2f, 8f, position, 0.1f);
				GameDirector.instance.CameraImpact.ShakeDistance(4f, 2f, 8f, position, 0.05f);
			}
			SoundPlay(soundRetract, origin);
			break;
		case State.Windup:
		case State.Releasing:
		case State.Backswing:
		case State.HoldingBackswing:
			break;
		}
	}

	private void CocoonSoundTick()
	{
		if (cocoonSoundIndex < 0)
		{
			return;
		}
		if (!whip.CocoonWrapTryGet(target, out var _progress, out var _soundTarget, out var _soundPosition))
		{
			if (cocoonSoundIndex > 0)
			{
				cocoonSoundIndex = -1;
			}
		}
		else if (!(_progress + 0.0001f < CocoonSoundProgress(cocoonSoundIndex)))
		{
			float pitchMultiplier = Mathf.Lerp(1f, 2f, (float)cocoonSoundIndex / 3f);
			CocoonSoundPlay(_soundTarget, _soundPosition, pitchMultiplier);
			cocoonSoundIndex++;
			if (cocoonSoundIndex >= 4)
			{
				cocoonSoundIndex = -1;
			}
		}
	}

	private static float CocoonSoundProgress(int _index)
	{
		float num = 1f - (float)_index / 3f;
		return 1f - num * num;
	}

	private void CocoonSoundPlay(Transform _target, Vector3 _position, float _pitchMultiplier)
	{
		if (!SoundHasClips(soundSwing))
		{
			return;
		}
		float pitch = soundSwing.Pitch;
		float pitchRandom = soundSwing.PitchRandom;
		soundSwing.Pitch = pitch * _pitchMultiplier;
		soundSwing.PitchRandom = 0f;
		try
		{
			soundSwing.Play(_target, _position);
		}
		finally
		{
			soundSwing.Pitch = pitch;
			soundSwing.PitchRandom = pitchRandom;
		}
	}

	private void HoldSoundTick()
	{
		if (soundHoldLoop == null || soundHoldLoop.Sounds == null || soundHoldLoop.Sounds.Length == 0)
		{
			return;
		}
		bool flag = (bool)target && tetherLength > 0f && (currentState == State.Holding || currentState == State.HoldingBackswing || currentState == State.Windup);
		float extension = (flag ? (Vector3.Distance(origin.position, target.centerPoint) - tetherLength) : (-1f));
		float num = (flag ? Mathf.Lerp(1f, 2f, HoldSoundTensionGet(extension)) : 1f);
		holdSoundPitch = Mathf.MoveTowards(holdSoundPitch, num, Time.deltaTime * 4f);
		Vector3 position = whip.MiddlePositionGet();
		if (flag && !soundHoldLoop.Source)
		{
			soundHoldLoop.LoopSourceCreate(position);
		}
		if ((bool)soundHoldLoop.Source)
		{
			soundHoldLoop.Source.transform.position = position;
			soundHoldLoop.PlayLoop(flag, 2f, 4f, holdSoundPitch);
			if (!flag && !soundHoldLoop.Source.isPlaying)
			{
				HoldSoundStop();
			}
		}
	}

	private float HoldSoundTensionGet(float _extension)
	{
		float num = Mathf.Clamp01(_extension / Mathf.Max(0.01f, tetherStretchMax));
		float num2 = 0f;
		if (currentState == State.HoldingBackswing)
		{
			num2 = 0.35f * Mathf.Clamp01(stateTimer / 0.15f);
		}
		if (currentState == State.Windup)
		{
			num2 = Mathf.Lerp(t: Mathf.Clamp01(FlingWaveElapsedGet() / Mathf.Max(0.01f, flingWaveDuration)), a: 0.35f, b: flingPower);
		}
		return Mathf.Max(num, num2);
	}

	private void HoldSoundStop()
	{
		holdSoundPitch = 1f;
		if (soundHoldLoop != null && (bool)soundHoldLoop.Source)
		{
			AudioSource source = soundHoldLoop.Source;
			soundHoldLoop.LoopSourceSet(null);
			UnityEngine.Object.Destroy(source.gameObject);
		}
	}

	private void MoveSoundTick()
	{
		if (moveSoundTimer > 0f)
		{
			moveSoundTimer -= Time.deltaTime;
		}
		if (swingSoundTimer > 0f)
		{
			swingSoundTimer -= Time.deltaTime;
		}
		if (!fakeVelocities)
		{
			return;
		}
		if (!physGrabObject.grabbed || physGrabObject.playerGrabbing.Count == 0 || currentState == State.Casting || currentState == State.Cracked || currentState == State.Catching || currentState == State.Windup || currentState == State.Releasing)
		{
			moveSoundReady = true;
			swingSoundReady = true;
			return;
		}
		Vector3 velocity = fakeVelocities.velocity;
		PhysGrabber physGrabber = physGrabObject.playerGrabbing[0];
		if ((bool)physGrabber && (bool)physGrabber.playerAvatar)
		{
			velocity -= physGrabber.playerAvatar.rbVelocityRaw;
		}
		float magnitude = velocity.magnitude;
		if (magnitude < swingSoundSpeed * 0.6f || Vector3.Angle(velocity, swingSoundVelocity) > 90f)
		{
			swingSoundReady = true;
		}
		if (magnitude < moveSoundSpeed * 0.6f || Vector3.Angle(velocity, moveSoundVelocity) > 100f)
		{
			moveSoundReady = true;
		}
		if (swingSoundReady && swingSoundTimer <= 0f && magnitude >= swingSoundSpeed && SoundHasClips(soundSwing))
		{
			swingSoundReady = false;
			swingSoundTimer = swingSoundCooldown;
			swingSoundVelocity = velocity;
			moveSoundReady = false;
			moveSoundTimer = moveSoundCooldown;
			moveSoundVelocity = velocity;
			float volumeMultiplier = Mathf.Lerp(0.6f, 1f, Mathf.InverseLerp(swingSoundSpeed, Mathf.Max(swingSoundSpeed, swingSoundSpeedMax), magnitude));
			soundSwing.Play(origin.position, volumeMultiplier);
		}
		else if (moveSoundReady && !(magnitude < moveSoundSpeed) && !(moveSoundTimer > 0f) && SoundHasClips(soundMove))
		{
			moveSoundReady = false;
			moveSoundTimer = moveSoundCooldown;
			moveSoundVelocity = velocity;
			float volumeMultiplier2 = Mathf.Lerp(0.5f, 1f, Mathf.InverseLerp(moveSoundSpeed, Mathf.Max(moveSoundSpeed, moveSoundSpeedMax), magnitude));
			soundMove.Play(origin.position, volumeMultiplier2);
		}
	}

	private static bool SoundHasClips(Sound _sound)
	{
		if (_sound != null && _sound.Sounds != null)
		{
			return _sound.Sounds.Length != 0;
		}
		return false;
	}

	private void BackswingVisualStart(Vector3 _direction)
	{
		backswingVisualTimer = 1.25f;
		backswingImpulseTimer = 0.1f;
		backswingVisualDirection = _direction;
		if (currentState != State.Holding && currentState != State.HoldingBackswing)
		{
			whip.AddImpulseAt(0.2f, _direction * 3f, 0.25f);
		}
	}

	private void BackswingVisualStop()
	{
		backswingVisualTimer = 0f;
		backswingImpulseTimer = 0f;
		whip.OverrideAttachedWaveReset();
	}

	private void BackswingVisualTick()
	{
		if (backswingVisualTimer <= 0f)
		{
			return;
		}
		if (currentState == State.Holding || currentState == State.HoldingBackswing)
		{
			whip.OverrideAttachedWave(backswingVisualDirection * flingBendSize * 0.35f, 0.12f);
			backswingVisualTimer = Mathf.Max(0f, backswingVisualTimer - Time.deltaTime);
			return;
		}
		if (backswingImpulseTimer > 0f)
		{
			backswingImpulseTimer -= Time.deltaTime;
			if (backswingImpulseTimer <= 0f)
			{
				whip.AddImpulseAt(0.65f, backswingVisualDirection * 4f, 0.3f);
			}
		}
		backswingVisualTimer = Mathf.Max(0f, backswingVisualTimer - Time.deltaTime);
	}

	private void FlingWaveVisualTick()
	{
		if (currentState == State.Windup && (bool)target)
		{
			float progress = FlingWaveElapsedGet() / Mathf.Max(0.01f, flingWaveDuration);
			float num = Vector3.Distance(origin.position, target.centerPoint);
			float num2 = Mathf.Min(flingBendSize, num * 0.25f) * flingPower;
			whip.OverrideAttachedWave(backswingDirection * num2, progress);
		}
	}

	private void TetherVisualTick()
	{
		float num = ((backswingVisualTimer > 0f) ? (restingTension * 0.4f) : restingTension);
		if ((bool)target && (currentState == State.Catching || currentState == State.Holding || currentState == State.HoldingBackswing || currentState == State.Windup))
		{
			num = heldTension;
		}
		whip.SetTension(Mathf.MoveTowards(whip.tension, num, Time.deltaTime * 6f));
	}

	private void ReferenceTick()
	{
		if (!target && targetViewID > 0 && SemiFunc.PerSecond(10f, this))
		{
			PhotonView photonView = PhotonView.Find(targetViewID);
			if ((bool)photonView)
			{
				target = photonView.GetComponent<PhysGrabObject>();
			}
		}
	}

	private void VisualTick()
	{
		if (!whip || !origin)
		{
			return;
		}
		TetherVisualTick();
		BackswingVisualTick();
		FlingWaveVisualTick();
		castPoint.position = castPosition;
		if (currentState == State.Casting || currentState == State.Cracked)
		{
			CastVisualTick();
		}
		else
		{
			if (currentState != State.Catching && currentState != State.Holding && currentState != State.HoldingBackswing && currentState != State.Windup)
			{
				return;
			}
			if ((bool)target && target.isPlayer)
			{
				if (PlayerTargetReady(target))
				{
					whip.ShootToPoint(target.transform);
				}
			}
			else if ((bool)target)
			{
				whip.ShootToPhysObject(target);
			}
			else
			{
				whip.SpringIn();
			}
		}
	}

	private void CastVisualTick()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			whip.CrackToPoint(castPoint, crackTime, backswingDirection);
			if (pendingCastSequence == sequence && currentState == State.Casting && whip.CrackPathTryGet(castPoint, out castPath))
			{
				castTimestamp = PhotonNetwork.ServerTimestamp - Mathf.RoundToInt(Time.deltaTime * 1000f);
				StatePublish(_playFling: false);
			}
		}
		else if (!(castPath.duration < 0.1f))
		{
			float elapsed = ItemMeleeWhipSnapshot.CastElapsed(PhotonNetwork.ServerTimestamp, castTimestamp, castPath.duration);
			whip.NetworkCrackToPoint(castPoint, castPath, elapsed);
		}
	}

	[PunRPC]
	private void CrackPlayerHitRPC(int _sequence, int _playerViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonID(_playerViewID);
			if ((bool)playerAvatar && SemiFunc.OwnerOnlyRPC(_info, playerAvatar.photonView))
			{
				CrackDurabilityUse(_sequence, playerAvatar, 0.2f);
			}
		}
	}

	[PunRPC]
	private void UseRPC(int _playerViewID, int _gestureId, int _sequence, int _action, Vector3 _aim, Vector3 _backswing, float _power, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonID(_playerViewID);
			if ((bool)playerAvatar && SemiFunc.OwnerOnlyRPC(_info, playerAvatar.photonView) && _action >= 0 && (_action <= 2 || _action == 4))
			{
				GestureApply(playerAvatar, _gestureId, _sequence, (GestureAction)_action, _aim, _backswing, _power);
			}
		}
	}

	private void StatePublish(bool _playFling)
	{
		ItemMeleeWhipSnapshot itemMeleeWhipSnapshot = new ItemMeleeWhipSnapshot
		{
			sequence = sequence,
			state = currentState,
			targetViewID = targetViewID,
			holderViewID = holderViewID,
			castPosition = castPosition,
			flingDirection = flingDirection,
			backswingDirection = backswingDirection,
			tetherLength = tetherLength,
			playFling = _playFling,
			castTimestamp = castTimestamp,
			castPath = castPath,
			flingPower = flingPower,
			flingWaveDuration = flingWaveDuration,
			flingWaveTimestamp = flingWaveTimestamp
		};
		networkState = itemMeleeWhipSnapshot.Encode();
		publishedSequence = sequence;
		pendingCastSequence = -1;
		photonView.RPC("StateRPC", RpcTarget.Others, networkState, false);
	}

	[PunRPC]
	private void StateRPC(byte[] _data, bool _recovery, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!base.isActiveAndEnabled || !SemiFunc.MasterOnlyRPC(_info) || !ItemMeleeWhipSnapshot.TryDecode(_data, out var _snapshot) || _snapshot.sequence <= sequence)
		{
			return;
		}
		PhotonView photonView = ((_snapshot.targetViewID > 0) ? PhotonView.Find(_snapshot.targetViewID) : null);
		PhysGrabObject physGrabObject = (photonView ? photonView.GetComponent<PhysGrabObject>() : null);
		PlayerAvatar playerAvatar = ((_snapshot.holderViewID > 0) ? SemiFunc.PlayerAvatarGetFromPhotonID(_snapshot.holderViewID) : null);
		targetViewID = _snapshot.targetViewID;
		holderViewID = _snapshot.holderViewID;
		if (_snapshot.state == State.Windup)
		{
			flingPower = _snapshot.flingPower;
			flingWaveDuration = _snapshot.flingWaveDuration;
			flingWaveTimestamp = _snapshot.flingWaveTimestamp;
		}
		if (_snapshot.state == State.Casting)
		{
			castPath = _snapshot.castPath;
			castTimestamp = _snapshot.castTimestamp;
		}
		else if (_recovery)
		{
			castPath = default;
		}
		if (_recovery)
		{
			BackswingVisualStop();
			if ((bool)crackHurtCollider)
			{
				crackHurtCollider.gameObject.SetActive(value: false);
			}
		}
		StateApply(_snapshot.sequence, _snapshot.state, physGrabObject, playerAvatar, _snapshot.HasImpact ? _snapshot.castPosition : castPosition, (_snapshot.HasImpact || _snapshot.state == State.Windup) ? _snapshot.flingDirection : flingDirection, _snapshot.HasBackswing ? _snapshot.backswingDirection : backswingDirection, _snapshot.HasTether ? _snapshot.tetherLength : tetherLength, _snapshot.playFling, _recovery);
		if (_snapshot.state == State.Windup)
		{
			stateTimer = ItemMeleeWhipSnapshot.CastElapsed(PhotonNetwork.ServerTimestamp, flingWaveTimestamp, flingWaveDuration);
		}
	}

	[PunRPC]
	private void SnapshotRequestRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !SemiFunc.IsMultiplayer() || _info.Sender == null || PhotonNetwork.CurrentRoom == null || PhotonNetwork.CurrentRoom.GetPlayer(_info.Sender.ActorNumber) != _info.Sender || !base.isActiveAndEnabled || pendingCastSequence == sequence)
		{
			return;
		}
		if (networkState == null)
		{
			if (currentState != State.Idle)
			{
				return;
			}
			networkState = new ItemMeleeWhipSnapshot
			{
				sequence = sequence,
				state = State.Idle
			}.Encode();
		}
		int actorNumber = _info.Sender.ActorNumber;
		if (!recoveryReplyTimes.TryGetValue(actorNumber, out var value) || !(Time.unscaledTime < value))
		{
			recoveryReplyTimes[actorNumber] = Time.unscaledTime + 1f;
			photonView.RPC("StateRPC", _info.Sender, networkState, true);
		}
	}

	private void RecoveryTick()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() && sequence < recoverySequence && PhotonNetwork.InRoom && photonView.ViewID > 0 && !(Time.unscaledTime < recoveryRequestTime))
		{
			recoveryRequestTime = Time.unscaledTime + 1f;
			photonView.RPC("SnapshotRequestRPC", RpcTarget.MasterClient);
		}
	}

	public void OnPhotonSerializeView(PhotonStream _stream, PhotonMessageInfo _info)
	{
		if (_stream.IsWriting)
		{
			_stream.SendNext(publishedSequence);
			return;
		}
		int num = (int)_stream.ReceiveNext();
		if (SemiFunc.MasterOnlyRPC(_info) && num > sequence && base.isActiveAndEnabled)
		{
			recoverySequence = Mathf.Max(recoverySequence, num);
		}
	}
}
