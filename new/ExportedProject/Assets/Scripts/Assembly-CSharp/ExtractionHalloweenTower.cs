using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using UnityEngine.Rendering;

public class ExtractionHalloweenTower : MonoBehaviour
{
	public enum State
	{
		Inactive = 0,
		Idle = 1,
		Blocked = 2,
		Settle = 3,
		Scan = 4,
		SummonGather = 5,
		PillarBreak = 6,
		SummonRise = 7,
		SummonFlash = 8,
		SummonFade = 9,
		PillarClear = 10,
		Reward = 11,
		GoBackToNormal = 12,
		RewardPending = 13,
		Disapproved = 14
	}

	private enum SupportState
	{
		Checking = 1,
		Supported = 2
	}

	private struct PumpkinPlacement
	{
		internal Vector3 position;

		internal Quaternion rotation;

		internal Bounds placementBounds;

		internal Vector4[] spheres;
	}

	internal State currentState;

	private bool stateStart = true;

	private float stateTimer;

	private double stateStartedTime;

	private PhotonView photonView;

	private ExtractionPoint extractionPoint;

	private bool previousMaster;

	private bool setup;

	private MeshRenderer evaluationGlitch;

	private int evaluationGlitchSortingOrder;

	private int previousCheckFrame = -1;

	public GameObject evaluationScreen;

	public Material moonMaterial;

	public Texture2D moonTexture;

	public Texture2D approvedMoonTexture;

	public Texture2D disapprovedMoonTexture;

	private Material moonScreenMaterial;

	private Transform moonVoicePoint;

	private const float goBackToNormalTime = 1.2f;

	private const float approvalTime = 3.2f;

	public BoxCollider extractionFloor;

	public float floorDetectionPadding = 0.2f;

	public ExtractionHalloweenBeams beams;

	public float settleTime = 2f;

	public float scanTime = 0.55f;

	public float summonGatherTime = 0.3f;

	public float summonRiseTime = 1.75f;

	public float summonFadeTime = 0.2f;

	private const float summonFlashTime = 0.25f;

	public PrefabRef smallPumpkin;

	public PrefabRef mediumPumpkin;

	public PrefabRef bigPumpkin;

	private readonly HashSet<PhysGrabObject> objectsInside = new HashSet<PhysGrabObject>();

	private readonly List<ExtractionHalloweenContact> towerCandidate = new List<ExtractionHalloweenContact>();

	private readonly List<ExtractionHalloweenContact> lightHeightContacts = new List<ExtractionHalloweenContact>();

	private readonly List<ExtractionHalloweenContact> heightContacts = new List<ExtractionHalloweenContact>();

	private readonly HashSet<ExtractionHalloweenContact> heightContactSet = new HashSet<ExtractionHalloweenContact>();

	private readonly HashSet<ExtractionHalloweenContact> lightHeightSupported = new HashSet<ExtractionHalloweenContact>();

	private int pillarLightCount;

	private readonly Dictionary<ExtractionHalloweenContact, int> candidateIndices = new Dictionary<ExtractionHalloweenContact, int>();

	private readonly List<HashSet<Rigidbody>> candidateSupportBodies = new List<HashSet<Rigidbody>>();

	private Collider[] overlapHits = new Collider[32];

	private Collider[] towerHeightHits = new Collider[32];

	private LayerMask physGrabMask;

	private readonly List<ExtractionHalloweenContact> towerValuables = new List<ExtractionHalloweenContact>();

	private readonly Dictionary<ExtractionHalloweenContact, uint> towerInteractionVersions = new Dictionary<ExtractionHalloweenContact, uint>();

	private readonly HashSet<PhysGrabObject> evaluationObjects = new HashSet<PhysGrabObject>();

	private double blockedUntil;

	private double disapprovalCooldownUntil;

	private readonly Dictionary<ExtractionHalloweenContact, SupportState> supportStates = new Dictionary<ExtractionHalloweenContact, SupportState>();

	private readonly HashSet<ExtractionHalloweenContact> towerBases = new HashSet<ExtractionHalloweenContact>();

	private readonly List<ExtractionHalloweenContact> connectedSupports = new List<ExtractionHalloweenContact>();

	private readonly HashSet<ExtractionHalloweenContact> connectedSupportSet = new HashSet<ExtractionHalloweenContact>();

	private readonly List<ExtractionHalloweenReward.Pumpkin> pumpkins = new List<ExtractionHalloweenReward.Pumpkin>();

	private readonly List<ValuableObject> rewardValuables = new List<ValuableObject>();

	private bool rewardUsed;

	private bool rewardAccepted;

	private int acceptedBonus;

	private double rewardAcceptedTime;

	private int rewardAcceptedActor;

	private ValuableObject lastRewardPumpkin;

	private readonly List<ValuableObject> receivedPumpkinValuables = new List<ValuableObject>();

	private readonly HashSet<int> receivedPumpkins = new HashSet<int>();

	private readonly HashSet<int> receivedPumpkinSlots = new HashSet<int>();

	private readonly List<int> rewardPlacementSlots = new List<int>();

	private readonly List<Collider> scanColliders = new List<Collider>();

	private readonly List<PumpkinPlacement> rewardPlacements = new List<PumpkinPlacement>();

	private bool blocked;

	private PhysGrabObject rejectedObject;

	private PhysGrabObject warningObject;

	private Vector3 warningPoint;

	private bool hasWarningPoint;

	private bool towerCandidateValid;

	private bool hasUnrewardedValue;

	private int scanValuableIndex;

	private int scanColliderIndex;

	private Collider scanCollider;

	private double scanStartedTime;

	private float colliderScanTime;

	public ExtractionHalloweenAudio halloweenAudio;

	private float fullScanTime;

	private float completedScanTime;

	private double scannedValue;

	private int scannedBonus;

	private float audioScanProgressStart;

	private float audioScanProgressEnd;

	private double audioItemScanStartedTime;

	private float audioItemScanDuration;

	internal Transform MoonTransform { get; private set; }

	internal int recoveredBonus { get; private set; }

	private void Awake()
	{
		photonView = GetComponent<PhotonView>();
		extractionPoint = GetComponent<ExtractionPoint>();
		physGrabMask = SemiFunc.LayerMaskGetPhysGrabObject();
		PresentationDisable();
		base.enabled = false;
	}

	internal void ExtractionSetActive(bool _active)
	{
		_active = _active && SemiFunc.GameEventIsHalloween() && SemiFunc.RunIsLevel();
		if (!_active)
		{
			base.enabled = false;
			return;
		}
		if (!setup)
		{
			beams.Setup(extractionFloor, extractionPoint.extractionTube, SemiFunc.RunGetLevelsCompleted() + 1);
			evaluationGlitch = extractionPoint.emojiScreenGlitch.GetComponent<MeshRenderer>();
			evaluationGlitchSortingOrder = evaluationGlitch.sortingOrder;
			MoonSetup();
			setup = true;
			previousMaster = SemiFunc.IsMasterClientOrSingleplayer();
		}
		base.enabled = true;
	}

	private void OnEnable()
	{
		if (setup)
		{
			beams.enabled = true;
			beams.pillars.enabled = true;
			halloweenAudio.enabled = true;
			beams.SetVisible(!beams.pillars.IsRetired && beams.pillars.RemainingCount > 0);
		}
	}

	private void PresentationDisable()
	{
		beams.enabled = false;
		beams.pillars.enabled = false;
		halloweenAudio.enabled = false;
		beams.SetVisible(_visible: false);
	}

	private void Update()
	{
		if (!SemiFunc.GameEventIsHalloween() || !SemiFunc.RunIsLevel())
		{
			base.enabled = false;
			return;
		}
		bool flag = IsExtractionReady();
		beams.SetVisible(flag);
		if (!flag)
		{
			StateSet(State.Inactive);
			halloweenAudio.OverrideLoop(ExtractionHalloweenAudio.Loop.None, beams.CrossingPoint);
			return;
		}
		BeamsTick();
		AudioUpdate();
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			previousMaster = false;
			return;
		}
		AuthorityUpdate();
		TowerCheckTick();
		StateMachine();
	}

	private void OnDestroy()
	{
		if ((bool)moonScreenMaterial)
		{
			UnityEngine.Object.Destroy(moonScreenMaterial);
		}
	}

	private void OnDisable()
	{
		if (setup && rewardUsed && !rewardAccepted)
		{
			beams.pillars.BreakAll();
		}
		PresentationDisable();
		if ((bool)extractionPoint)
		{
			extractionPoint.HalloweenPresentationStop();
		}
		EvaluationScreenSet(_active: false);
		if ((bool)halloweenAudio)
		{
			halloweenAudio.SoundsClear();
		}
		ScanReset();
		TowerCandidatesClear();
		rejectedObject = null;
		heightContacts.Clear();
		heightContactSet.Clear();
		warningObject = null;
		hasWarningPoint = false;
		previousCheckFrame = -1;
		pillarLightCount = -1;
		currentState = State.Inactive;
		stateStart = true;
	}

	private void StateMachine()
	{
		if (blocked && !rewardUsed && currentState != State.GoBackToNormal && currentState != State.Scan && currentState != State.Disapproved && !IsApproved())
		{
			StateSet(State.Blocked);
		}
		switch (currentState)
		{
		case State.Inactive:
			StateSet(State.Idle);
			break;
		case State.GoBackToNormal:
			StateGoBackToNormal();
			break;
		case State.Idle:
			StateIdle();
			break;
		case State.Blocked:
			StateBlocked();
			break;
		case State.Settle:
			StateSettle();
			break;
		case State.Scan:
			StateScan();
			break;
		case State.SummonGather:
			StateSummonGather();
			break;
		case State.PillarBreak:
			StatePillarBreak();
			break;
		case State.SummonRise:
			StateSummonRise();
			break;
		case State.SummonFlash:
			StateSummonFlash();
			break;
		case State.SummonFade:
			StateSummonFade();
			break;
		case State.PillarClear:
			StatePillarClear();
			break;
		case State.Reward:
			StateReward();
			break;
		case State.RewardPending:
			StateRewardPending();
			break;
		case State.Disapproved:
			StateDisapproved();
			break;
		}
	}

	private void StateIdle()
	{
		if (rewardUsed || Clock() < disapprovalCooldownUntil || !extractionPoint.HalloweenReady())
		{
			return;
		}
		if (blocked)
		{
			StateSet(State.Blocked);
		}
		else
		{
			if (!towerCandidateValid || !hasUnrewardedValue)
			{
				return;
			}
			towerValuables.Clear();
			towerValuables.AddRange(towerCandidate);
			towerInteractionVersions.Clear();
			foreach (ExtractionHalloweenContact towerValuable in towerValuables)
			{
				towerInteractionVersions.Add(towerValuable, towerValuable.interactionVersion);
			}
			evaluationObjects.Clear();
			evaluationObjects.UnionWith(objectsInside);
			StateSet(State.GoBackToNormal);
		}
	}

	private void StateGoBackToNormal()
	{
		if (!(StateElapsed() < 1.2f) && !ScanInterrupted())
		{
			StateSet(State.Settle);
		}
	}

	private void StateBlocked()
	{
		if (towerCandidate.Count == 0 || (!blocked && Clock() >= blockedUntil))
		{
			StateSet(State.Idle);
		}
	}

	private void StateSettle()
	{
		if (stateStart)
		{
			stateStart = false;
			stateTimer = settleTime;
		}
		if (!ScanInterrupted())
		{
			if (stateTimer <= 0f)
			{
				StateSet(State.Scan);
			}
			else
			{
				stateTimer -= Time.deltaTime;
			}
		}
	}

	private void StateScan()
	{
		if (stateStart)
		{
			stateStart = false;
			towerValuables.Sort((ExtractionHalloweenContact _first, ExtractionHalloweenContact _second) => _second.physGrabObject.centerPoint.y.CompareTo(_first.physGrabObject.centerPoint.y));
			scanValuableIndex = 0;
			scannedValue = 0.0;
			scannedBonus = 0;
			ScanDurationSetup();
			ScanValuableStart();
		}
		if (!ScanInterrupted() && !(ScanProgress() < 1f))
		{
			ScanAdvance();
		}
	}

	private void StateSummonGather()
	{
		if (StateProgress(summonGatherTime) >= 1f)
		{
			StateSet(State.PillarBreak);
		}
	}

	private void StatePillarBreak()
	{
		if (StateElapsed() >= beams.pillars.BreakDuration)
		{
			StateSet(State.SummonRise);
		}
	}

	private void StatePillarClear()
	{
		if (StateElapsed() >= beams.pillars.BreakDuration)
		{
			StateSet(State.Reward);
		}
	}

	private void StateSummonRise()
	{
		if (StateProgress(summonRiseTime) >= 1f)
		{
			StateSet(State.SummonFlash);
		}
	}

	private void StateSummonFlash()
	{
		if (stateStart)
		{
			stateStart = false;
			RewardSpawn();
			if (currentState != State.SummonFlash)
			{
				return;
			}
		}
		if (StateProgress(0.25f) >= 1f)
		{
			StateSet(State.SummonFade);
		}
	}

	private void StateSummonFade()
	{
		if (!(StateProgress(summonFadeTime) < 1f))
		{
			RewardSpawn();
			if (currentState == State.SummonFade)
			{
				StateSet(State.PillarClear);
			}
		}
	}

	private void StateRewardPending()
	{
		if (!(StateElapsed() < 5f))
		{
			RewardSpawn();
			if (rewardAccepted && Clock() - rewardAcceptedTime >= 30.0)
			{
				RewardRecover();
			}
			if (!rewardAccepted)
			{
				StateSet(State.PillarClear);
			}
			else
			{
				stateStartedTime = Clock();
			}
		}
	}

	private void StateDisapproved()
	{
		if (StateElapsed() >= 3.2f)
		{
			StateSet(State.Blocked);
		}
	}

	private void StateReward()
	{
		if (StateElapsed() >= 3.2f)
		{
			StateSet(State.Idle);
		}
	}

	private void AudioUpdate()
	{
		ExtractionHalloweenAudio.Loop loop = ExtractionHalloweenAudio.Loop.None;
		if (currentState == State.Idle || currentState == State.Settle)
		{
			loop = ExtractionHalloweenAudio.Loop.Idle;
		}
		if (currentState == State.Blocked)
		{
			loop = ExtractionHalloweenAudio.Loop.Deny;
		}
		if (currentState == State.Scan && (bool)scanCollider && Clock() - scanStartedTime <= (double)(colliderScanTime + 0.2f))
		{
			loop = ((Mathf.Lerp(audioScanProgressStart, audioScanProgressEnd, ScanProgress()) < 0.5f) ? ExtractionHalloweenAudio.Loop.ScanFirst : ExtractionHalloweenAudio.Loop.ScanSecond);
		}
		float num = 0f;
		switch (currentState)
		{
		case State.SummonGather:
			num = summonGatherTime;
			break;
		case State.PillarBreak:
			num = beams.pillars.BreakDuration;
			break;
		case State.SummonRise:
			num = summonRiseTime;
			break;
		case State.SummonFlash:
			num = 0.25f;
			break;
		case State.SummonFade:
			num = summonFadeTime;
			break;
		}
		if (num > 0f && StateElapsed() <= num + 0.2f)
		{
			loop = ExtractionHalloweenAudio.Loop.Summon;
		}
		float summonRiseProgress = 0f;
		if (currentState == State.SummonRise || currentState == State.SummonFlash || currentState == State.SummonFade)
		{
			summonRiseProgress = beams.SummonRiseProgress;
		}
		float scanProgress = Mathf.Clamp01((float)(Clock() - audioItemScanStartedTime) / Mathf.Max(0.01f, audioItemScanDuration));
		halloweenAudio.OverrideLoop(loop, AudioPosition(), 0.1f, summonRiseProgress, scanProgress, audioItemScanDuration);
		halloweenAudio.OverrideElectricity(beams.ScanElectricityActive, beams.CrossingPoint);
	}

	private Vector3 AudioPosition()
	{
		Vector3 crossingPoint = beams.CrossingPoint;
		State state = currentState;
		if ((uint)(state - 7) <= 4u)
		{
			Vector3 up = extractionFloor.transform.up;
			float num = Vector3.Dot(crossingPoint - evaluationGlitch.bounds.center, up);
			crossingPoint -= up * Mathf.Max(0f, num);
		}
		return crossingPoint;
	}

	private void BeamsTick()
	{
		if (currentState == State.PillarBreak || currentState == State.PillarClear)
		{
			beams.pillars.BreakTick(StateElapsed());
		}
		switch (currentState)
		{
		case State.SummonGather:
			beams.SummonGatherTick(StateProgress(summonGatherTime));
			break;
		case State.PillarBreak:
			beams.SummonGatherTick(1f);
			break;
		case State.PillarClear:
			beams.RewardTick();
			break;
		case State.SummonRise:
			beams.SummonRiseTick(StateProgress(summonRiseTime));
			break;
		case State.SummonFlash:
			beams.SummonFlashTick();
			break;
		case State.SummonFade:
			beams.SummonFadeTick(StateProgress(summonFadeTime));
			break;
		case State.Reward:
			beams.RewardTick();
			break;
		default:
			beams.Tick(currentState == State.Blocked || currentState == State.Disapproved, scanCollider, ScanProgress(), WarningPointGet());
			break;
		}
	}

	private float StateProgress(float _duration)
	{
		return Mathf.Clamp01(StateElapsed() / Mathf.Max(0.01f, _duration));
	}

	private Vector3? WarningPointGet()
	{
		if ((bool)warningObject)
		{
			warningPoint = warningObject.centerPoint;
		}
		if (hasWarningPoint)
		{
			return warningPoint;
		}
		return null;
	}

	private void WarningTargetSet(PhysGrabObject _object)
	{
		if ((bool)_object && !(warningObject == _object))
		{
			PhotonView component = _object.GetComponent<PhotonView>();
			int num = (component ? component.ViewID : 0);
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("HalloweenWarningTargetRPC", RpcTarget.All, num, _object.centerPoint);
			}
			else
			{
				HalloweenWarningTargetRPC(num, _object.centerPoint);
			}
			warningObject = _object;
		}
	}

	private float StateElapsed()
	{
		return Mathf.Max(0f, (float)(Clock() - stateStartedTime));
	}

	private bool IsExtractionReady()
	{
		if (setup && base.isActiveAndEnabled && !beams.pillars.IsRetired && SemiFunc.GameEventIsHalloween() && SemiFunc.RunIsLevel() && LevelGenerator.Instance.Generated && extractionFloor.gameObject.activeInHierarchy)
		{
			return extractionPoint.HalloweenAvailable();
		}
		return false;
	}

	private void AuthorityUpdate()
	{
		if (rewardAccepted)
		{
			previousMaster = true;
			if (currentState == State.Inactive || currentState == State.Idle || currentState == State.Blocked)
			{
				StateSet(State.SummonFade);
			}
		}
		else if (!previousMaster)
		{
			previousMaster = true;
			if (!IsApproved())
			{
				towerCandidateValid = false;
				StateSet(State.Idle);
				TowerCheck();
			}
		}
	}

	private bool ScanInterrupted()
	{
		if (!blocked && towerCandidateValid && TowerMatches())
		{
			return false;
		}
		if (!rejectedObject)
		{
			TowerMatches();
		}
		if ((bool)rejectedObject)
		{
			WarningTargetSet(rejectedObject);
		}
		StateSet((currentState == State.Scan) ? State.Disapproved : State.Blocked);
		return true;
	}

	private bool TowerMatches()
	{
		foreach (PhysGrabObject item in objectsInside)
		{
			if (!evaluationObjects.Contains(item))
			{
				ExtractionHalloweenContact component = item.GetComponent<ExtractionHalloweenContact>();
				if (!component || !towerValuables.Contains(component))
				{
					return TowerReject(item);
				}
			}
		}
		foreach (ExtractionHalloweenContact towerValuable in towerValuables)
		{
			if (!towerValuable)
			{
				return false;
			}
			if (!candidateIndices.ContainsKey(towerValuable) || !towerValuable.IsSettled())
			{
				return TowerReject(towerValuable.physGrabObject);
			}
			if (!towerInteractionVersions.TryGetValue(towerValuable, out var value) || towerValuable.interactionVersion != value)
			{
				return TowerReject(towerValuable.physGrabObject);
			}
		}
		foreach (ExtractionHalloweenContact item2 in towerCandidate)
		{
			if (!towerValuables.Contains(item2))
			{
				return TowerReject(item2.physGrabObject);
			}
		}
		return true;
	}

	private void StateSet(State _state)
	{
		if (!SemiFunc.GameEventIsHalloween() || !SemiFunc.RunIsLevel() || !SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (_state == State.Blocked && towerCandidate.Count == 0)
		{
			_state = State.Idle;
		}
		if (currentState != _state)
		{
			double num = Clock();
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("HalloweenStateRPC", RpcTarget.All, (int)_state, num);
			}
			else
			{
				HalloweenStateRPC((int)_state, num);
			}
		}
	}

	internal bool IsEvaluating()
	{
		if (!setup || !base.isActiveAndEnabled)
		{
			return false;
		}
		State state = currentState;
		if ((uint)(state - 3) <= 8u || (uint)(state - 13) <= 1u)
		{
			return true;
		}
		return false;
	}

	private void MoonSetup()
	{
		moonScreenMaterial = new Material(moonMaterial);
		moonScreenMaterial.mainTexture = moonTexture;
		GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
		gameObject.name = "moon";
		MoonTransform = gameObject.transform;
		gameObject.transform.SetParent(evaluationScreen.transform, worldPositionStays: false);
		gameObject.transform.position = evaluationGlitch.transform.TransformPoint(Vector3.down * 0.004f);
		moonVoicePoint = new GameObject("moon voice").transform;
		moonVoicePoint.position = gameObject.transform.position - gameObject.transform.forward;
		moonVoicePoint.SetParent(gameObject.transform, worldPositionStays: true);
		Collider component = gameObject.GetComponent<Collider>();
		component.enabled = false;
		UnityEngine.Object.Destroy(component);
		MeshRenderer component2 = gameObject.GetComponent<MeshRenderer>();
		component2.sharedMaterial = moonScreenMaterial;
		component2.shadowCastingMode = ShadowCastingMode.Off;
		component2.receiveShadows = false;
	}

	internal void TubeSlam()
	{
		if (setup && SemiFunc.GameEventIsHalloween() && SemiFunc.RunIsLevel())
		{
			beams.pillars.BreakAll();
			beams.SetVisible(_visible: false);
			halloweenAudio.SoundsClear();
		}
	}

	internal bool IsGoingBackToNormal()
	{
		if (setup && base.isActiveAndEnabled)
		{
			return currentState == State.GoBackToNormal;
		}
		return false;
	}

	internal bool IsApproved()
	{
		if (setup && base.isActiveAndEnabled && rewardUsed && !rewardAccepted)
		{
			if (currentState != State.SummonFlash && currentState != State.SummonFade && currentState != State.PillarClear)
			{
				return currentState == State.Reward;
			}
			return true;
		}
		return false;
	}

	internal float ApprovalFlashAmount()
	{
		if (!setup || !base.isActiveAndEnabled)
		{
			return 0f;
		}
		if (currentState == State.SummonFlash)
		{
			return 1f;
		}
		if (currentState == State.SummonFade)
		{
			return 1f - StateProgress(summonFadeTime);
		}
		return 0f;
	}

	internal bool IsDisapproved()
	{
		if (setup && base.isActiveAndEnabled)
		{
			return currentState == State.Disapproved;
		}
		return false;
	}

	internal void EvaluationScreenSet(bool _active)
	{
		_active = _active && setup && base.isActiveAndEnabled && SemiFunc.GameEventIsHalloween() && SemiFunc.RunIsLevel();
		if ((bool)evaluationGlitch)
		{
			int num = evaluationGlitchSortingOrder + (_active ? 1 : 0);
			if (evaluationGlitch.sortingOrder != num)
			{
				evaluationGlitch.sortingOrder = num;
			}
		}
		if ((bool)moonScreenMaterial)
		{
			Texture2D texture2D = (IsApproved() ? approvedMoonTexture : moonTexture);
			if (IsDisapproved())
			{
				texture2D = disapprovedMoonTexture;
			}
			if (moonScreenMaterial.mainTexture != texture2D)
			{
				moonScreenMaterial.mainTexture = texture2D;
			}
		}
		if ((bool)evaluationScreen && evaluationScreen.activeSelf != _active)
		{
			evaluationScreen.SetActive(_active);
		}
		if ((bool)halloweenAudio)
		{
			halloweenAudio.MoonVoiceUpdate(_active, IsApproved(), moonVoicePoint, IsDisapproved());
		}
	}

	internal bool ExtractionWait()
	{
		if (!setup || !base.enabled || !IsExtractionReady() || !SemiFunc.IsMasterClientOrSingleplayer())
		{
			return false;
		}
		if (rewardAccepted || IsGoingBackToNormal() || IsEvaluating())
		{
			return true;
		}
		if (rewardUsed)
		{
			return false;
		}
		TowerCheckTick();
		if (towerCandidateValid && hasUnrewardedValue)
		{
			return !blocked;
		}
		return false;
	}

	private void TowerCheckTick()
	{
		if (!rewardUsed && previousCheckFrame != Time.frameCount && (previousCheckFrame < 0 || SemiFunc.PerSecond(8f, this)))
		{
			previousCheckFrame = Time.frameCount;
			TowerCheck();
		}
	}

	private void TowerCheck()
	{
		rejectedObject = null;
		TowerEvaluate();
		if (blocked && (bool)rejectedObject)
		{
			WarningTargetSet(rejectedObject);
		}
	}

	private void TowerEvaluate()
	{
		blocked = false;
		towerCandidateValid = false;
		hasUnrewardedValue = false;
		TowerCandidatesClear();
		ObjectsInsideFind();
		HeightContactsFind();
		PillarLightHeightUpdate();
		TowerHeightTargetsFind();
		if (towerCandidate.Count == 0)
		{
			blocked = false;
			return;
		}
		TowerCollect();
		foreach (ExtractionHalloweenContact item in towerCandidate)
		{
			if ((bool)item && !IsRewardCurrency(item.gameObject) && !item.valuable.halloweenTowerRewarded && item.valuable.dollarValueCurrent > 0f)
			{
				hasUnrewardedValue = true;
			}
		}
		if (!hasUnrewardedValue)
		{
			blocked = false;
		}
		else if (!blocked)
		{
			towerCandidateValid = TowerValidate();
			blocked = !towerCandidateValid;
		}
	}

	private void ObjectsInsideFind()
	{
		objectsInside.Clear();
		float num = beams.fifteenthLevelHeight + 1f;
		Vector3 lossyScale = extractionFloor.transform.lossyScale;
		Vector3 halfExtents = Vector3.Scale(extractionFloor.size, lossyScale) * 0.5f;
		Vector3 center = extractionFloor.transform.TransformPoint(extractionFloor.center) + Vector3.up * (halfExtents.y + num * 0.5f);
		halfExtents.y = num * 0.5f;
		int num2;
		for (num2 = Physics.OverlapBoxNonAlloc(center, halfExtents, overlapHits, extractionFloor.transform.rotation, physGrabMask, QueryTriggerInteraction.Ignore); num2 == overlapHits.Length; num2 = Physics.OverlapBoxNonAlloc(center, halfExtents, overlapHits, extractionFloor.transform.rotation, physGrabMask, QueryTriggerInteraction.Ignore))
		{
			Array.Resize(ref overlapHits, overlapHits.Length * 2);
		}
		for (int i = 0; i < num2; i++)
		{
			Collider obj = overlapHits[i];
			overlapHits[i] = null;
			PhysGrabObject componentInParent = obj.GetComponentInParent<PhysGrabObject>();
			if ((bool)componentInParent && objectsInside.Add(componentInParent) && (componentInParent.grabbed || componentInParent.playerGrabbing.Count > 0))
			{
				blocked = true;
				TowerReject(componentInParent);
			}
		}
	}

	private void PillarLightHeightUpdate()
	{
		lightHeightContacts.Clear();
		lightHeightSupported.Clear();
		foreach (ExtractionHalloweenContact heightContact in heightContacts)
		{
			PhysGrabObject physGrabObject = heightContact.physGrabObject;
			if ((bool)heightContact && (bool)heightContact.valuable && !heightContact.valuable.halloweenTowerRewarded && !(heightContact.valuable.dollarValueCurrent <= 0f) && !physGrabObject.grabbed && physGrabObject.playerGrabbing.Count <= 0 && !IsRewardCurrency(physGrabObject.gameObject))
			{
				lightHeightContacts.Add(heightContact);
			}
		}
		float worldHeight = float.NegativeInfinity;
		for (int i = 0; i < lightHeightContacts.Count; i++)
		{
			bool flag = false;
			foreach (ExtractionHalloweenContact lightHeightContact in lightHeightContacts)
			{
				if (lightHeightSupported.Contains(lightHeightContact) || !PillarLightHasSupport(lightHeightContact))
				{
					continue;
				}
				lightHeightSupported.Add(lightHeightContact);
				flag = true;
				Collider[] colliders = lightHeightContact.colliders;
				foreach (Collider collider in colliders)
				{
					if ((bool)collider && collider.enabled && !collider.isTrigger && collider.gameObject.activeInHierarchy)
					{
						worldHeight = Mathf.Max(worldHeight, collider.bounds.max.y);
					}
				}
			}
			if (!flag)
			{
				break;
			}
		}
		int num = beams.pillars.LightCountForHeight(worldHeight);
		if (num != pillarLightCount)
		{
			pillarLightCount = num;
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("HalloweenPillarLightsRPC", RpcTarget.All, num);
			}
			else
			{
				HalloweenPillarLightsRPC(num);
			}
		}
	}

	private bool PillarLightHasSupport(ExtractionHalloweenContact _contact)
	{
		foreach (ExtractionHalloweenContact.Support value in _contact.supports.Values)
		{
			if (_contact.SupportIsCurrent(value))
			{
				if (IsBaseSupport(_contact, value))
				{
					return true;
				}
				ExtractionHalloweenContact componentInParent = value.collider.GetComponentInParent<ExtractionHalloweenContact>();
				if ((bool)componentInParent && lightHeightSupported.Contains(componentInParent))
				{
					return true;
				}
			}
		}
		return false;
	}

	private void TowerHeightTargetsFind()
	{
		Transform transform = extractionFloor.transform;
		Bounds bounds = new Bounds(transform.InverseTransformPoint(beams.PoleTop(0)), Vector3.zero);
		for (int i = 1; i < 4; i++)
		{
			bounds.Encapsulate(transform.InverseTransformPoint(beams.PoleTop(i)));
		}
		Vector3 halfExtents = Vector3.Scale(extractionFloor.size, transform.lossyScale) * 0.5f;
		Vector3 center = transform.TransformPoint(extractionFloor.center);
		center.y = transform.TransformPoint(bounds.center).y;
		halfExtents.y = Mathf.Max(0.01f, beams.beamWidth * 0.5f) * 1.5f;
		int num;
		for (num = Physics.OverlapBoxNonAlloc(center, halfExtents, towerHeightHits, transform.rotation, physGrabMask, QueryTriggerInteraction.Ignore); num == towerHeightHits.Length; num = Physics.OverlapBoxNonAlloc(center, halfExtents, towerHeightHits, transform.rotation, physGrabMask, QueryTriggerInteraction.Ignore))
		{
			Array.Resize(ref towerHeightHits, towerHeightHits.Length * 2);
		}
		for (int j = 0; j < num; j++)
		{
			Collider obj = towerHeightHits[j];
			towerHeightHits[j] = null;
			PhysGrabObject componentInParent = obj.GetComponentInParent<PhysGrabObject>();
			if ((bool)componentInParent && !IsRewardCurrency(componentInParent.gameObject))
			{
				ExtractionHalloweenContact component = componentInParent.GetComponent<ExtractionHalloweenContact>();
				if (!component)
				{
					blocked = true;
					TowerReject(componentInParent);
				}
				else
				{
					TowerCandidateAdd(component);
				}
			}
		}
		float num2 = center.y - halfExtents.y;
		foreach (ExtractionHalloweenContact heightContact in heightContacts)
		{
			if (IsRewardCurrency(heightContact.gameObject))
			{
				continue;
			}
			Collider[] colliders = heightContact.colliders;
			foreach (Collider collider in colliders)
			{
				if ((bool)collider && collider.enabled && !collider.isTrigger && collider.gameObject.activeInHierarchy && !(collider.bounds.max.y < num2))
				{
					TowerCandidateAdd(heightContact);
					break;
				}
			}
		}
	}

	private void HeightContactsFind()
	{
		heightContacts.Clear();
		heightContactSet.Clear();
		foreach (PhysGrabObject item in objectsInside)
		{
			HeightContactAdd(item.GetComponent<ExtractionHalloweenContact>());
		}
		for (int i = 0; i < heightContacts.Count; i++)
		{
			ExtractionHalloweenContact extractionHalloweenContact = heightContacts[i];
			foreach (ExtractionHalloweenContact.Support value in extractionHalloweenContact.contacts.Values)
			{
				if (extractionHalloweenContact.SupportIsCurrent(value))
				{
					HeightContactAdd(value.collider.GetComponentInParent<ExtractionHalloweenContact>());
				}
			}
		}
	}

	private void HeightContactAdd(ExtractionHalloweenContact _contact)
	{
		if ((bool)_contact && heightContactSet.Add(_contact))
		{
			heightContacts.Add(_contact);
		}
	}

	private void TowerCollect()
	{
		for (int i = 0; i < towerCandidate.Count; i++)
		{
			ExtractionHalloweenContact extractionHalloweenContact = towerCandidate[i];
			HashSet<Rigidbody> hashSet = candidateSupportBodies[i];
			foreach (ExtractionHalloweenContact.Support value in extractionHalloweenContact.supports.Values)
			{
				if (!extractionHalloweenContact.SupportIsCurrent(value))
				{
					continue;
				}
				hashSet.Add(value.collider.attachedRigidbody);
				if (!IsBaseSupport(extractionHalloweenContact, value))
				{
					ExtractionHalloweenContact componentInParent = value.collider.GetComponentInParent<ExtractionHalloweenContact>();
					if ((bool)componentInParent)
					{
						TowerCandidateAdd(componentInParent);
					}
				}
			}
			foreach (ExtractionHalloweenContact.Support value2 in extractionHalloweenContact.contacts.Values)
			{
				if (extractionHalloweenContact.SupportIsCurrent(value2))
				{
					ExtractionHalloweenContact componentInParent2 = value2.collider.GetComponentInParent<ExtractionHalloweenContact>();
					if ((bool)componentInParent2)
					{
						TowerCandidateAdd(componentInParent2);
					}
				}
			}
		}
	}

	private bool IsSupportedBy(ExtractionHalloweenContact _above, ExtractionHalloweenContact _below)
	{
		return candidateSupportBodies[candidateIndices[_above]].Contains(_below.physGrabObject.rb);
	}

	private void TowerCandidatesClear()
	{
		towerCandidate.Clear();
		candidateIndices.Clear();
		foreach (HashSet<Rigidbody> candidateSupportBody in candidateSupportBodies)
		{
			candidateSupportBody.Clear();
		}
	}

	private void TowerCandidateAdd(ExtractionHalloweenContact _contact)
	{
		if (!candidateIndices.ContainsKey(_contact))
		{
			candidateIndices.Add(_contact, towerCandidate.Count);
			if (candidateSupportBodies.Count == towerCandidate.Count)
			{
				candidateSupportBodies.Add(new HashSet<Rigidbody>());
			}
			towerCandidate.Add(_contact);
		}
	}

	private bool IsRewardCurrency(GameObject _object)
	{
		if (!_object.GetComponent<ExtractionHalloweenPumpkin>())
		{
			return _object.GetComponent<SurplusValuable>();
		}
		return true;
	}

	private bool TowerValidate()
	{
		supportStates.Clear();
		towerBases.Clear();
		foreach (ExtractionHalloweenContact item in towerCandidate)
		{
			if (!item)
			{
				return false;
			}
			if (!item.valuable.dollarValueSet || !item.IsSettled())
			{
				return TowerReject(item.physGrabObject);
			}
			foreach (ExtractionHalloweenContact.Support value in item.supports.Values)
			{
				if (item.SupportIsCurrent(value) && IsBaseSupport(item, value))
				{
					towerBases.Add(item);
					break;
				}
			}
			foreach (ExtractionHalloweenContact.Support value2 in item.blockedAbove.Values)
			{
				if (item.SupportIsCurrent(value2))
				{
					PhysGrabObject componentInParent = value2.collider.GetComponentInParent<PhysGrabObject>();
					return TowerReject(componentInParent ? componentInParent : item.physGrabObject);
				}
			}
			if (!FloorPathExists(item))
			{
				return TowerReject(UnsupportedObjectFind(item));
			}
			if (IsRewardCurrency(item.gameObject) || !HasValuableNeighbour(item))
			{
				return TowerReject(item.physGrabObject);
			}
		}
		if (towerBases.Count == 0)
		{
			return false;
		}
		foreach (ExtractionHalloweenContact towerBasis in towerBases)
		{
			if (!BaseSupportsTower(towerBasis))
			{
				return TowerReject(towerBasis.physGrabObject);
			}
		}
		return TowerSupportsConnected();
	}

	private bool TowerReject(PhysGrabObject _object)
	{
		if (!rejectedObject)
		{
			rejectedObject = _object;
		}
		return false;
	}

	private PhysGrabObject UnsupportedObjectFind(ExtractionHalloweenContact _contact)
	{
		connectedSupports.Clear();
		connectedSupportSet.Clear();
		connectedSupports.Add(_contact);
		connectedSupportSet.Add(_contact);
		PhysGrabObject physGrabObject = _contact.physGrabObject;
		for (int i = 0; i < connectedSupports.Count; i++)
		{
			ExtractionHalloweenContact extractionHalloweenContact = connectedSupports[i];
			if (extractionHalloweenContact.physGrabObject.centerPoint.y < physGrabObject.centerPoint.y)
			{
				physGrabObject = extractionHalloweenContact.physGrabObject;
			}
			foreach (ExtractionHalloweenContact.Support value in extractionHalloweenContact.supports.Values)
			{
				if (!extractionHalloweenContact.SupportIsCurrent(value) || IsBaseSupport(extractionHalloweenContact, value))
				{
					continue;
				}
				ExtractionHalloweenContact componentInParent = value.collider.GetComponentInParent<ExtractionHalloweenContact>();
				if (!componentInParent)
				{
					PhysGrabObject componentInParent2 = value.collider.GetComponentInParent<PhysGrabObject>();
					if ((bool)componentInParent2)
					{
						return componentInParent2;
					}
				}
				else if (candidateIndices.ContainsKey(componentInParent) && connectedSupportSet.Add(componentInParent))
				{
					connectedSupports.Add(componentInParent);
				}
			}
		}
		return physGrabObject;
	}

	private bool BaseSupportsTower(ExtractionHalloweenContact _baseContact)
	{
		foreach (ExtractionHalloweenContact item in towerCandidate)
		{
			if (!towerBases.Contains(item) && IsSupportedBy(item, _baseContact))
			{
				return true;
			}
		}
		return false;
	}

	private bool TowerSupportsConnected()
	{
		connectedSupports.Clear();
		connectedSupportSet.Clear();
		connectedSupports.Add(towerCandidate[0]);
		connectedSupportSet.Add(towerCandidate[0]);
		for (int i = 0; i < connectedSupports.Count; i++)
		{
			ExtractionHalloweenContact extractionHalloweenContact = connectedSupports[i];
			foreach (ExtractionHalloweenContact item in towerCandidate)
			{
				if (!connectedSupportSet.Contains(item) && (IsSupportedBy(extractionHalloweenContact, item) || IsSupportedBy(item, extractionHalloweenContact)))
				{
					connectedSupports.Add(item);
					connectedSupportSet.Add(item);
				}
			}
		}
		foreach (ExtractionHalloweenContact item2 in towerCandidate)
		{
			if (!connectedSupportSet.Contains(item2))
			{
				return TowerReject(item2.physGrabObject);
			}
		}
		return true;
	}

	private bool HasValuableNeighbour(ExtractionHalloweenContact _contact)
	{
		foreach (ExtractionHalloweenContact item in towerCandidate)
		{
			if (!(item == _contact) && (IsSupportedBy(_contact, item) || IsSupportedBy(item, _contact)))
			{
				return true;
			}
		}
		return false;
	}

	private bool FloorPathExists(ExtractionHalloweenContact _contact)
	{
		if (supportStates.TryGetValue(_contact, out var value))
		{
			return value == SupportState.Supported;
		}
		supportStates[_contact] = SupportState.Checking;
		bool flag = false;
		foreach (ExtractionHalloweenContact.Support value2 in _contact.supports.Values)
		{
			if (_contact.SupportIsCurrent(value2))
			{
				if (IsBaseSupport(_contact, value2))
				{
					flag = true;
					break;
				}
				ExtractionHalloweenContact componentInParent = value2.collider.GetComponentInParent<ExtractionHalloweenContact>();
				if ((bool)componentInParent && candidateIndices.ContainsKey(componentInParent) && FloorPathExists(componentInParent))
				{
					flag = true;
					break;
				}
			}
		}
		if (flag)
		{
			supportStates[_contact] = SupportState.Supported;
		}
		else
		{
			supportStates.Remove(_contact);
		}
		return flag;
	}

	private bool IsBaseSupport(ExtractionHalloweenContact _contact, ExtractionHalloweenContact.Support _support)
	{
		if (_support.collider == extractionFloor)
		{
			return true;
		}
		if (IsInside(_contact) && !_support.player && !_support.collider.attachedRigidbody && !_support.collider.GetComponentInParent<PhysGrabObject>())
		{
			return _support.point.y <= extractionFloor.bounds.max.y + Mathf.Max(0f, floorDetectionPadding) + 0.04f;
		}
		return false;
	}

	private bool IsInside(ExtractionHalloweenContact _contact)
	{
		return objectsInside.Contains(_contact.physGrabObject);
	}

	private void ScanReset()
	{
		scanCollider = null;
		scanColliders.Clear();
		scanColliderIndex = 0;
		scanValuableIndex = 0;
		colliderScanTime = 0f;
		scanStartedTime = 0.0;
		fullScanTime = 0f;
		completedScanTime = 0f;
		scannedValue = 0.0;
		scannedBonus = 0;
		audioScanProgressStart = 0f;
		audioScanProgressEnd = 0f;
		audioItemScanStartedTime = 0.0;
		audioItemScanDuration = 0f;
		towerValuables.Clear();
		towerInteractionVersions.Clear();
		evaluationObjects.Clear();
	}

	private void ScanDurationSetup()
	{
		fullScanTime = 0f;
		completedScanTime = 0f;
		foreach (ExtractionHalloweenContact towerValuable in towerValuables)
		{
			int num = 0;
			Collider[] colliders = towerValuable.colliders;
			foreach (Collider collider in colliders)
			{
				if ((bool)collider && collider.enabled && !collider.isTrigger && collider.gameObject.activeInHierarchy)
				{
					num++;
				}
			}
			if (num > 0)
			{
				fullScanTime += Mathf.Max(0.12f, scanTime / (float)num) * (float)num;
			}
		}
	}

	private void ScanValuableStart()
	{
		scanColliders.Clear();
		scanColliderIndex = 0;
		Collider[] colliders = towerValuables[scanValuableIndex].colliders;
		foreach (Collider collider in colliders)
		{
			if ((bool)collider && collider.enabled && !collider.isTrigger && collider.gameObject.activeInHierarchy)
			{
				scanColliders.Add(collider);
			}
		}
		scanColliders.Sort((Collider _first, Collider _second) => _second.bounds.center.y.CompareTo(_first.bounds.center.y));
		if (scanColliders.Count == 0)
		{
			StateSet(State.Blocked);
			return;
		}
		colliderScanTime = Mathf.Max(0.12f, scanTime / (float)scanColliders.Count);
		ScanColliderStart();
	}

	private void ScanColliderStart()
	{
		scanCollider = scanColliders[scanColliderIndex];
		ExtractionHalloweenContact extractionHalloweenContact = towerValuables[scanValuableIndex];
		int num = Array.IndexOf(extractionHalloweenContact.colliders, scanCollider);
		PhotonView component = extractionHalloweenContact.GetComponent<PhotonView>();
		double num2 = Clock();
		float num3 = completedScanTime / Mathf.Max(0.01f, fullScanTime);
		float num4 = (completedScanTime + colliderScanTime) / Mathf.Max(0.01f, fullScanTime);
		double num5 = num2 - (double)(colliderScanTime * (float)scanColliderIndex);
		float num6 = colliderScanTime * (float)scanColliders.Count;
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("HalloweenScanRPC", RpcTarget.All, component.ViewID, num, colliderScanTime, num2, num3, num4, num5, num6);
		}
		else
		{
			HalloweenScanRPC(0, num, colliderScanTime, num2, num3, num4, num5, num6);
		}
	}

	private void ScanAdvance()
	{
		completedScanTime += colliderScanTime;
		scanColliderIndex++;
		if (scanColliderIndex < scanColliders.Count)
		{
			ScanColliderStart();
			return;
		}
		TowerCheck();
		if (!ScanInterrupted())
		{
			ScanValuableAccept();
			scanValuableIndex++;
			if (scanValuableIndex < towerValuables.Count)
			{
				ScanValuableStart();
			}
			else
			{
				RewardAccept();
			}
		}
	}

	private void ScanValuableAccept()
	{
		Bounds bounds = SemiFunc.CalculateBounds(towerValuables[scanValuableIndex].gameObject, useColliders: true);
		Vector3 size = bounds.size;
		float num = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("HalloweenScanAcceptedRPC", RpcTarget.All, bounds.center, num);
		}
		else
		{
			HalloweenScanAcceptedRPC(bounds.center, num);
		}
		int num2 = ScanBonusAdd(towerValuables[scanValuableIndex].valuable);
		float t = 0f;
		if (towerValuables.Count > 1)
		{
			t = (float)scanValuableIndex / (float)(towerValuables.Count - 1);
		}
		float num3 = Mathf.Lerp(1f, 2f, t);
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("HalloweenScanValueRPC", RpcTarget.All, bounds.center, num2, num3);
		}
		else
		{
			HalloweenScanValueRPC(bounds.center, num2, num3);
		}
	}

	private int ScanBonusAdd(ValuableObject _valuable)
	{
		if (_valuable.halloweenTowerRewarded || IsRewardCurrency(_valuable.gameObject))
		{
			return 0;
		}
		scannedValue += Mathf.Max(0f, _valuable.dollarValueCurrent);
		int num = ExtractionHalloweenReward.BonusRound(scannedValue * 0.35);
		int result = num - scannedBonus;
		scannedBonus = num;
		return result;
	}

	private double Clock()
	{
		if (SemiFunc.IsMultiplayer())
		{
			return PhotonNetwork.Time;
		}
		return Time.timeAsDouble;
	}

	private float ScanProgress()
	{
		if (!scanCollider || colliderScanTime <= 0f)
		{
			return 1f;
		}
		return Mathf.Clamp01((float)(Clock() - scanStartedTime) / colliderScanTime);
	}

	private void RewardAccept()
	{
		if (rewardUsed || !SemiFunc.GameEventIsHalloween() || !SemiFunc.RunIsLevel() || !SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		rewardValuables.Clear();
		foreach (ExtractionHalloweenContact towerValuable in towerValuables)
		{
			ValuableObject valuable = towerValuable.valuable;
			if (!valuable.halloweenTowerRewarded && !IsRewardCurrency(valuable.gameObject))
			{
				rewardValuables.Add(valuable);
			}
		}
		int num = scannedBonus;
		int[] array = RewardViewIds();
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("HalloweenTowerAcceptedRPC", RpcTarget.AllBuffered, array, num, Clock());
		}
		else
		{
			HalloweenTowerAcceptedRPC(array, num, Clock());
		}
	}

	private void RewardSpawn()
	{
		if (!rewardAccepted || !SemiFunc.GameEventIsHalloween() || !SemiFunc.RunIsLevel() || !SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (pumpkins.Count > 0 && RewardPrefabsReady())
		{
			RewardPositionsPrepare();
			for (int i = 0; i < rewardPlacements.Count; i++)
			{
				int num = rewardPlacementSlots[i];
				if (!receivedPumpkinSlots.Contains(num) && !PumpkinSpawn(pumpkins[num], i))
				{
					break;
				}
			}
		}
		if (acceptedBonus > 0)
		{
			if (currentState != State.SummonFlash)
			{
				StateSet(State.RewardPending);
			}
		}
		else
		{
			ValuablesMarkRewarded();
		}
	}

	private ValuableObject RewardRecoveryTargetGet()
	{
		if ((bool)lastRewardPumpkin && lastRewardPumpkin.gameObject.activeInHierarchy)
		{
			return lastRewardPumpkin;
		}
		foreach (ValuableObject receivedPumpkinValuable in receivedPumpkinValuables)
		{
			if ((bool)receivedPumpkinValuable && receivedPumpkinValuable.gameObject.activeInHierarchy)
			{
				return receivedPumpkinValuable;
			}
		}
		foreach (ValuableObject rewardValuable in rewardValuables)
		{
			if ((bool)rewardValuable && rewardValuable.gameObject.activeInHierarchy)
			{
				return rewardValuable;
			}
		}
		return null;
	}

	private void RewardRecover()
	{
		if (!rewardAccepted || acceptedBonus <= 0 || !SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		ValuableObject valuableObject = RewardRecoveryTargetGet();
		if (!valuableObject)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("HalloweenRewardCreditRPC", RpcTarget.AllBuffered, acceptedBonus, rewardAcceptedTime);
			}
			else
			{
				HalloweenRewardCreditRPC(acceptedBonus, rewardAcceptedTime);
			}
			return;
		}
		float num = (valuableObject.dollarValueSet ? valuableObject.dollarValueCurrent : ((float)valuableObject.dollarValueOverride));
		float num2 = (valuableObject.dollarValueSet ? valuableObject.dollarValueOriginal : ((float)valuableObject.dollarValueOverride));
		int[] array = RewardViewIds();
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("HalloweenRewardRecoveryRPC", RpcTarget.AllBuffered, array, valuableObject.GetComponent<PhotonView>().ViewID, num + (float)acceptedBonus, num2 + (float)acceptedBonus);
		}
		else
		{
			RewardRecoveryApply(valuableObject, num + (float)acceptedBonus, num2 + (float)acceptedBonus, array);
		}
	}

	private void RewardRecoveryApply(ValuableObject _valuable, float _currentValue, float _originalValue, int[] _viewIds, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (rewardAccepted && acceptedBonus > 0 && (bool)_valuable)
		{
			int item = (SemiFunc.IsMultiplayer() ? _valuable.GetComponent<PhotonView>().ViewID : _valuable.GetInstanceID());
			if ((rewardValuables.Contains(_valuable) || receivedPumpkins.Contains(item)) && !float.IsNaN(_currentValue) && !float.IsInfinity(_currentValue) && !(_currentValue < (float)acceptedBonus) && !float.IsNaN(_originalValue) && !float.IsInfinity(_originalValue) && !(_originalValue < _currentValue))
			{
				RewardValueSet(_valuable, _currentValue, _originalValue);
				acceptedBonus = 0;
				HalloweenRewardCommitRPC(_viewIds, _info);
			}
		}
	}

	private void RewardValueSet(ValuableObject _valuable, float _current, float _original)
	{
		_valuable.dollarValueCurrent = _current;
		_valuable.dollarValueOriginal = _original;
		_valuable.dollarValueOverride = (int)Math.Min(2147483647.0, _current);
		_valuable.dollarValueSet = true;
		_valuable.halloweenTowerRewarded = true;
	}

	private bool RewardPrefabsReady()
	{
		foreach (ExtractionHalloweenReward.Pumpkin pumpkin in pumpkins)
		{
			PrefabRef prefabRef = PumpkinPrefab(pumpkin.size);
			if (prefabRef == null || !prefabRef.IsValid() || !prefabRef.Prefab || !prefabRef.Prefab.GetComponent<ExtractionHalloweenPumpkin>() || !prefabRef.Prefab.GetComponent<ValuableObject>())
			{
				return false;
			}
		}
		return true;
	}

	private PrefabRef PumpkinPrefab(int _size)
	{
		return _size switch
		{
			2 => bigPumpkin, 
			1 => mediumPumpkin, 
			_ => smallPumpkin, 
		};
	}

	private int[] RewardViewIds()
	{
		int[] array = new int[rewardValuables.Count];
		for (int i = 0; i < rewardValuables.Count; i++)
		{
			if ((bool)rewardValuables[i])
			{
				array[i] = rewardValuables[i].GetComponent<PhotonView>().ViewID;
			}
		}
		return array;
	}

	private void ValuablesMarkRewarded()
	{
		int[] array = RewardViewIds();
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("HalloweenRewardCommitRPC", RpcTarget.AllBuffered, array);
		}
		else
		{
			HalloweenRewardCommitRPC(array);
		}
	}

	private ValuableObject PumpkinSpawn(ExtractionHalloweenReward.Pumpkin _pumpkin, int _index)
	{
		PrefabRef prefabRef = PumpkinPrefab(_pumpkin.size);
		PumpkinPlacement pumpkinPlacement = rewardPlacements[_index];
		try
		{
			GameObject gameObject;
			if (SemiFunc.IsMultiplayer())
			{
				Vector3 localScale = prefabRef.Prefab.transform.localScale;
				gameObject = PhotonNetwork.InstantiateRoomObject(prefabRef.ResourcePath, pumpkinPlacement.position, pumpkinPlacement.rotation, 0, new object[6] { localScale.x, localScale.y, localScale.z, _pumpkin.value, photonView.ViewID, rewardAcceptedTime });
			}
			else
			{
				gameObject = UnityEngine.Object.Instantiate(prefabRef.Prefab, pumpkinPlacement.position, pumpkinPlacement.rotation);
				if ((bool)gameObject)
				{
					gameObject.GetComponent<ExtractionHalloweenPumpkin>().ValueSet(_pumpkin.value);
					RewardPumpkinReceived(gameObject.GetComponent<ValuableObject>(), _pumpkin.value, rewardAcceptedTime);
				}
			}
			if ((bool)gameObject)
			{
				gameObject.GetComponent<ExtractionHalloweenPumpkin>().spawnUpVelocity = UnityEngine.Random.Range(2f, 5f);
			}
			return gameObject ? gameObject.GetComponent<ValuableObject>() : null;
		}
		catch (Exception ex)
		{
			Debug.LogWarning("halloween pumpkin could not spawn .. keeping the remaining pumpkins pending .. " + ex.Message);
			return null;
		}
	}

	internal void RewardPumpkinReceived(ValuableObject _valuable, int _value, double _acceptedTime, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.GameEventIsHalloween() || !SemiFunc.RunIsLevel() || !rewardAccepted || _acceptedTime != rewardAcceptedTime || !_valuable || _value <= 0 || (SemiFunc.IsMultiplayer() && !SemiFunc.MasterOnlyRPC(_info) && (_info.Sender == null || _info.Sender.ActorNumber != rewardAcceptedActor)))
		{
			return;
		}
		int num = -1;
		for (int i = 0; i < pumpkins.Count; i++)
		{
			if (!receivedPumpkinSlots.Contains(i) && pumpkins[i].value == _value)
			{
				num = i;
				break;
			}
		}
		if (num >= 0 && _value <= acceptedBonus)
		{
			int item = (SemiFunc.IsMultiplayer() ? _valuable.GetComponent<PhotonView>().ViewID : _valuable.GetInstanceID());
			if (receivedPumpkins.Add(item))
			{
				receivedPumpkinValuables.Add(_valuable);
				receivedPumpkinSlots.Add(num);
				acceptedBonus -= _value;
				lastRewardPumpkin = _valuable;
			}
		}
	}

	private bool RewardPositionsPrepare()
	{
		for (int i = 0; i < 4; i++)
		{
			rewardPlacements.Clear();
			rewardPlacementSlots.Clear();
			for (int j = 0; j < pumpkins.Count; j++)
			{
				if (!receivedPumpkinSlots.Contains(j))
				{
					GameObject prefab = PumpkinPrefab(pumpkins[j].size).Prefab;
					Quaternion rotationUniform = UnityEngine.Random.rotationUniform;
					Bounds bounds = RewardBounds(prefab, rotationUniform);
					if (!RewardPosition(prefab, bounds, rotationUniform))
					{
						break;
					}
					rewardPlacementSlots.Add(j);
				}
			}
			if (rewardPlacements.Count > 0)
			{
				return true;
			}
		}
		return false;
	}

	private Bounds RewardBounds(GameObject _prefab, Quaternion _rotation)
	{
		Bounds _bounds = default;
		bool _firstBounds = true;
		Quaternion rotationToFloor = Quaternion.Inverse(extractionFloor.transform.rotation) * _rotation;
		RewardColliderBoundsAdd(_prefab, rotationToFloor, ref _bounds, ref _firstBounds);
		RewardMeshBoundsAdd(_prefab, rotationToFloor, ref _bounds, ref _firstBounds);
		_bounds.Expand(0.08f);
		return _bounds;
	}

	private void RewardColliderBoundsAdd(GameObject _prefab, Quaternion _rotationToFloor, ref Bounds _bounds, ref bool _firstBounds)
	{
		SphereCollider[] componentsInChildren = _prefab.GetComponentsInChildren<SphereCollider>();
		foreach (SphereCollider sphereCollider in componentsInChildren)
		{
			if (!sphereCollider.isTrigger)
			{
				Vector3 lossyScale = sphereCollider.transform.lossyScale;
				float num = sphereCollider.radius * Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z));
				Vector3 center = _rotationToFloor * (sphereCollider.transform.TransformPoint(sphereCollider.center) - _prefab.transform.position);
				Bounds bounds = new Bounds(center, Vector3.one * (num * 2f));
				if (_firstBounds)
				{
					_bounds = bounds;
					_firstBounds = false;
				}
				else
				{
					_bounds.Encapsulate(bounds);
				}
			}
		}
	}

	private void RewardMeshBoundsAdd(GameObject _prefab, Quaternion _rotationToFloor, ref Bounds _bounds, ref bool _firstBounds)
	{
		MeshFilter[] componentsInChildren = _prefab.GetComponentsInChildren<MeshFilter>();
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			Bounds bounds = meshFilter.sharedMesh.bounds;
			for (int j = 0; j < 8; j++)
			{
				float x = (((j & 1) == 0) ? (-1f) : 1f);
				float y = (((j & 2) == 0) ? (-1f) : 1f);
				float z = (((j & 4) == 0) ? (-1f) : 1f);
				Vector3 vector = new Vector3(x, y, z);
				Vector3 position = bounds.center + Vector3.Scale(bounds.extents, vector);
				position = _rotationToFloor * (meshFilter.transform.TransformPoint(position) - _prefab.transform.position);
				if (_firstBounds)
				{
					_bounds = new Bounds(position, Vector3.zero);
					_firstBounds = false;
				}
				else
				{
					_bounds.Encapsulate(position);
				}
			}
		}
	}

	private bool RewardPosition(GameObject _prefab, Bounds _bounds, Quaternion _rotation)
	{
		Vector4[] spheres = RewardSpheres(_prefab, _rotation);
		Transform transform = extractionFloor.transform;
		Vector3 vector = transform.TransformPoint(extractionFloor.center);
		Vector3 vector2 = Vector3.Scale(extractionFloor.size, transform.lossyScale);
		float num = Mathf.Abs(vector2.x) * 0.5f - _bounds.extents.x - 0.35f;
		float num2 = Mathf.Abs(vector2.z) * 0.5f - _bounds.extents.z - 0.35f;
		if (num <= 0f || num2 <= 0f)
		{
			return false;
		}
		float num3 = Mathf.Abs(vector2.y) * 0.5f + 0.05f;
		float num4 = Vector3.Dot(extractionPoint.surplusSpawnTransform.position - vector, transform.up) + _bounds.extents.y + 0.25f;
		if (num4 - _bounds.extents.y <= num3)
		{
			return false;
		}
		for (int i = 0; i < 128; i++)
		{
			Vector3 vector3 = new Vector3(UnityEngine.Random.Range(0f - num, num), num4, UnityEngine.Random.Range(0f - num2, num2));
			Bounds placementBounds = new Bounds(vector3, _bounds.size);
			Vector3 position = vector + transform.rotation * (vector3 - _bounds.center);
			if (RewardSpaceFree(spheres, position, placementBounds))
			{
				rewardPlacements.Add(new PumpkinPlacement
				{
					position = position,
					rotation = _rotation,
					placementBounds = placementBounds,
					spheres = spheres
				});
				return true;
			}
		}
		return false;
	}

	private Vector4[] RewardSpheres(GameObject _prefab, Quaternion _rotation)
	{
		SphereCollider[] componentsInChildren = _prefab.GetComponentsInChildren<SphereCollider>();
		Vector4[] array = new Vector4[componentsInChildren.Length];
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			SphereCollider sphereCollider = componentsInChildren[i];
			Vector3 lossyScale = sphereCollider.transform.lossyScale;
			float w = sphereCollider.radius * Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z));
			Vector3 vector = _rotation * (sphereCollider.transform.TransformPoint(sphereCollider.center) - _prefab.transform.position);
			array[i] = new Vector4(vector.x, vector.y, vector.z, w);
		}
		return array;
	}

	private bool RewardSpaceFree(Vector4[] _spheres, Vector3 _position, Bounds _placementBounds)
	{
		for (int i = 0; i < _spheres.Length; i++)
		{
			Vector4 vector = _spheres[i];
			Vector3 vector2 = _position + (Vector3)vector;
			foreach (PumpkinPlacement rewardPlacement in rewardPlacements)
			{
				if (!rewardPlacement.placementBounds.Intersects(_placementBounds))
				{
					continue;
				}
				Vector4[] spheres = rewardPlacement.spheres;
				for (int j = 0; j < spheres.Length; j++)
				{
					Vector4 vector3 = spheres[j];
					Vector3 vector4 = vector2 - rewardPlacement.position - (Vector3)vector3;
					float num = vector.w + vector3.w + 0.05f;
					if (vector4.sqrMagnitude < num * num)
					{
						return false;
					}
				}
			}
			if (Physics.CheckSphere(vector2, vector.w + 0.05f, -1, QueryTriggerInteraction.Ignore))
			{
				return false;
			}
		}
		return true;
	}

	[PunRPC]
	private void HalloweenWarningTargetRPC(int _viewId, Vector3 _point, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!setup || !base.isActiveAndEnabled || !SemiFunc.GameEventIsHalloween() || !SemiFunc.RunIsLevel() || !SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		warningObject = null;
		if (SemiFunc.IsMultiplayer() && _viewId > 0)
		{
			PhotonView photonView = PhotonView.Find(_viewId);
			if ((bool)photonView)
			{
				warningObject = photonView.GetComponent<PhysGrabObject>();
			}
		}
		warningPoint = _point;
		hasWarningPoint = true;
	}

	[PunRPC]
	private void HalloweenPillarLightsRPC(int _count, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (setup && base.isActiveAndEnabled && SemiFunc.GameEventIsHalloween() && SemiFunc.RunIsLevel() && SemiFunc.MasterOnlyRPC(_info))
		{
			pillarLightCount = _count;
			beams.pillars.LightCountSet(_count);
		}
	}

	[PunRPC]
	private void HalloweenStateRPC(int _state, double _startedTime, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!setup || !base.isActiveAndEnabled || !SemiFunc.GameEventIsHalloween() || !SemiFunc.RunIsLevel() || !SemiFunc.MasterOnlyRPC(_info) || _state < 0 || _state > 14)
		{
			return;
		}
		if ((currentState == State.PillarBreak && _state == 7) || (currentState == State.PillarClear && _state == 11))
		{
			beams.pillars.BreakTick(beams.pillars.BreakDuration);
			beams.pillars.Settle();
		}
		if (_state == 8 && currentState != State.SummonFlash && setup && base.isActiveAndEnabled)
		{
			halloweenAudio.SummonFlash(moonVoicePoint.position);
		}
		if (_state == 1 && !rewardUsed && setup)
		{
			beams.pillars.Restore();
		}
		if (_state == 14)
		{
			disapprovalCooldownUntil = _startedTime + 3.200000047683716 + 5.0;
		}
		else if (currentState == State.Disapproved)
		{
			disapprovalCooldownUntil = Math.Max(disapprovalCooldownUntil, _startedTime + 5.0);
		}
		currentState = (State)_state;
		if (currentState != State.Blocked && currentState != State.Disapproved)
		{
			warningObject = null;
			hasWarningPoint = false;
		}
		if (currentState == State.Inactive || currentState == State.Idle || currentState == State.Blocked || currentState == State.Disapproved)
		{
			ScanReset();
		}
		if (currentState == State.Inactive && setup && rewardUsed && !rewardAccepted)
		{
			beams.pillars.BreakAll();
		}
		if (currentState == State.Blocked)
		{
			blockedUntil = _startedTime + 1.0;
			if (setup && !rewardUsed)
			{
				beams.pillars.Restore();
			}
		}
		if (currentState == State.Settle && setup && !rewardUsed)
		{
			beams.pillars.Restore();
		}
		if (currentState == State.PillarBreak)
		{
			beams.pillars.BreakStart(1);
		}
		if (currentState == State.PillarClear)
		{
			beams.pillars.BreakStart(0);
		}
		stateStartedTime = _startedTime;
		stateStart = true;
		if (currentState == State.SummonGather)
		{
			beams.SummonStart();
		}
		if (currentState != State.Scan)
		{
			scanCollider = null;
		}
	}

	[PunRPC]
	private void HalloweenScanRPC(int _viewId, int _colliderIndex, float _duration, double _startedTime, float _progressStart, float _progressEnd, double _itemStartedTime, float _itemDuration, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (setup && base.isActiveAndEnabled && SemiFunc.GameEventIsHalloween() && SemiFunc.RunIsLevel() && SemiFunc.MasterOnlyRPC(_info))
		{
			colliderScanTime = _duration;
			audioScanProgressStart = Mathf.Clamp01(_progressStart);
			audioScanProgressEnd = Mathf.Clamp01(_progressEnd);
			audioItemScanStartedTime = _itemStartedTime;
			audioItemScanDuration = Mathf.Max(0.01f, _itemDuration);
			scanStartedTime = _startedTime;
			if (SemiFunc.IsMultiplayer())
			{
				PhotonView photonView = PhotonView.Find(_viewId);
				ExtractionHalloweenContact extractionHalloweenContact = (photonView ? photonView.GetComponent<ExtractionHalloweenContact>() : null);
				scanCollider = (((bool)extractionHalloweenContact && _colliderIndex >= 0 && _colliderIndex < extractionHalloweenContact.colliders.Length) ? extractionHalloweenContact.colliders[_colliderIndex] : null);
			}
		}
	}

	[PunRPC]
	private void HalloweenScanValueRPC(Vector3 _position, int _bonus, float _pitch, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (IsExtractionReady() && SemiFunc.MasterOnlyRPC(_info))
		{
			halloweenAudio.ScanAccepted(_position, _pitch);
			if (_bonus > 0 && (bool)WorldSpaceUIParent.instance)
			{
				WorldSpaceUIParent.instance.ValueLostCreate(_position, _bonus, WorldSpaceUIValueLost.Style.Gain);
			}
		}
	}

	[PunRPC]
	private void HalloweenScanAcceptedRPC(Vector3 _position, float _scale, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (IsExtractionReady() && SemiFunc.MasterOnlyRPC(_info))
		{
			beams.ValuableAccepted(_position, _scale);
		}
	}

	[PunRPC]
	private void HalloweenTowerAcceptedRPC(int[] _viewIds, int _bonus, double _startedTime, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.GameEventIsHalloween() || !SemiFunc.RunIsLevel() || !SemiFunc.MasterOnlyRPC(_info) || rewardUsed)
		{
			return;
		}
		if (SemiFunc.IsMultiplayer())
		{
			rewardValuables.Clear();
			for (int i = 0; i < _viewIds.Length; i++)
			{
				PhotonView photonView = PhotonView.Find(_viewIds[i]);
				ValuableObject valuableObject = (photonView ? photonView.GetComponent<ValuableObject>() : null);
				if ((bool)valuableObject)
				{
					rewardValuables.Add(valuableObject);
				}
			}
		}
		foreach (ValuableObject rewardValuable in rewardValuables)
		{
			if ((bool)rewardValuable)
			{
				rewardValuable.halloweenTowerRewarded = true;
			}
		}
		acceptedBonus = ExtractionHalloweenReward.BonusRound(_bonus);
		long num = BitConverter.DoubleToInt64Bits(_startedTime);
		ExtractionHalloweenReward.PumpkinsSplit(acceptedBonus, (int)(num ^ (num >> 32)), pumpkins);
		rewardAcceptedTime = _startedTime;
		rewardAcceptedActor = ((_info.Sender != null) ? _info.Sender.ActorNumber : 0);
		lastRewardPumpkin = null;
		receivedPumpkinValuables.Clear();
		receivedPumpkins.Clear();
		receivedPumpkinSlots.Clear();
		rewardUsed = true;
		rewardAccepted = true;
		HalloweenStateRPC(5, _startedTime, _info);
	}

	[PunRPC]
	private void HalloweenRewardCreditRPC(int _bonus, double _acceptedTime, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.GameEventIsHalloween() && SemiFunc.RunIsLevel() && SemiFunc.MasterOnlyRPC(_info) && rewardAccepted && _bonus > 0 && _bonus == acceptedBonus && _acceptedTime == rewardAcceptedTime)
		{
			recoveredBonus = _bonus;
			acceptedBonus = 0;
			HalloweenRewardCommitRPC(RewardViewIds(), _info);
		}
	}

	[PunRPC]
	private void HalloweenRewardRecoveryRPC(int[] _viewIds, int _targetId, float _current, float _original, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.GameEventIsHalloween() && SemiFunc.RunIsLevel() && SemiFunc.MasterOnlyRPC(_info))
		{
			PhotonView photonView = PhotonView.Find(_targetId);
			ValuableObject valuable = (photonView ? photonView.GetComponent<ValuableObject>() : null);
			RewardRecoveryApply(valuable, _current, _original, _viewIds, _info);
		}
	}

	[PunRPC]
	private void HalloweenRewardCommitRPC(int[] _viewIds, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.GameEventIsHalloween() || !SemiFunc.RunIsLevel() || !SemiFunc.MasterOnlyRPC(_info) || !rewardAccepted || acceptedBonus != 0)
		{
			return;
		}
		rewardAccepted = false;
		if (setup && base.isActiveAndEnabled)
		{
			halloweenAudio.Approve(AudioPosition());
		}
		acceptedBonus = 0;
		if (!SemiFunc.IsMultiplayer())
		{
			foreach (ValuableObject rewardValuable in rewardValuables)
			{
				if ((bool)rewardValuable)
				{
					rewardValuable.halloweenTowerRewarded = true;
				}
			}
			return;
		}
		for (int i = 0; i < _viewIds.Length; i++)
		{
			PhotonView photonView = PhotonView.Find(_viewIds[i]);
			ValuableObject valuableObject = (photonView ? photonView.GetComponent<ValuableObject>() : null);
			if ((bool)valuableObject)
			{
				valuableObject.halloweenTowerRewarded = true;
			}
		}
	}
}
