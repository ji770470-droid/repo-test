using System;
using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

[DefaultExecutionOrder(-20)]
public class LarvaPimpleSpawner : MonoBehaviourPunCallbacks
{
	public enum State
	{
		Dormant = 0,
		Buildup = 1,
		Release = 2,
		Recover = 3,
		DudBuildup = 4
	}

	[Serializable]
	public sealed class PimpleLayer
	{
		public Transform transform;

		[Range(0.05f, 1f)]
		public float firmness = 0.5f;

		[Range(0f, 2f)]
		public float motionAmount = 1f;

		public float phaseOffset;

		[Range(0f, 0.2f)]
		public float impactDelay;

		[NonSerialized]
		internal Vector3 positionOriginal;

		[NonSerialized]
		internal Quaternion rotationOriginal;

		[NonSerialized]
		internal Vector3 scaleOriginal;

		[NonSerialized]
		internal SpringVector3 positionSpring = new SpringVector3();

		[NonSerialized]
		internal SpringVector3 rotationSpring = new SpringVector3();

		[NonSerialized]
		internal SpringVector3 scaleSpring = new SpringVector3();
	}

	private sealed class BirthParticleSetup
	{
		public ParticleSystem particles;

		public ParticleSystem.MinMaxCurve rate;

		public float angle;

		public Vector3 localPosition;

		public Quaternion localRotation;

		public Vector3 shapeRotation;

		public bool shapeEnabled;

		public bool emissionEnabled;
	}

	[Header("References")]
	public Transform pimpleVisual;

	public Transform pimpleOpeningLayer;

	public Transform birthOrigin;

	public PimpleLayer[] pimpleLayers;

	public LarvaPimpleCrawlVisual crawlVisual;

	public SemiPuke birthPuke;

	public List<ParticleSystem> buildupParticles = new List<ParticleSystem>();

	public ParticleSystem dudBurstParticles;

	public GameObject larvaPrefab;

	public string larvaResourcePath = "Larva/Larva";

	[Header("Population")]
	public int targetLarvaCount = 8;

	public float startDelayMin = 1.5f;

	public float startDelayMax = 5f;

	public float cooldownMin = 5f;

	public float cooldownMax = 12f;

	public float coordinatorCheckTime = 0.25f;

	[Header("Birth")]
	public float birthTimeMin = 2f;

	public float birthTimeMax = 4f;

	public float releaseVelocity = 4.5f;

	public float releaseUpVelocity = 1.1f;

	public float releaseTorque = 4f;

	public float releaseJerkTime = 0.14f;

	public float releaseRetryTime = 0.1f;

	public float releaseSyncTimeout = 2f;

	public float releaseLaunchTimeout = 2f;

	public float recoverTime = 0.2f;

	[Header("Dud")]
	public float dudTimeMin = 0.5f;

	public float dudTimeMax = 1f;

	public float dudDelayMin = 7f;

	public float dudDelayMax = 15f;

	public float dudAudienceCheckTime = 3f;

	public float dudMotionAmount = 0.45f;

	public float dudImpactAmount = 0.55f;

	public int dudParticleCount = 10;

	public float dudParticleSpread = 40f;

	[Header("Camera Shake")]
	public float birthCameraShakeStrength = 2f;

	public float birthCameraImpactStrength = 4f;

	public float birthCameraShakeTime = 0.5f;

	public float birthCameraImpactTime = 0.1f;

	public float dudCameraShakeStrength = 1f;

	public float dudCameraImpactStrength = 2f;

	public float dudCameraShakeTime = 0.25f;

	public float dudCameraImpactTime = 0.05f;

	public float cameraShakeDistanceMin = 3f;

	public float cameraShakeDistanceMax = 8f;

	[Header("Pimple Motion")]
	public float dormantPulseAmount = 0.007875f;

	public float dormantPulseSpeed = 5.56875f;

	public float buildupPulseAmount = 0.0168f;

	public float buildupInflateAmount = 0.0182f;

	public float buildupSquashAmount = 0.0112f;

	public float buildupVibrationAmount = 0.0077f;

	public float buildupVibrationSpeed = 147.015f;

	public float buildupLayerTiltAngle = 10f;

	public float buildupLayerSlideAmount = 0.05f;

	public float squirtImpactTime = 1.62f;

	public float squirtImpactScaleAmount = 0.14f;

	public float squirtImpactRadialPinch = 0.72f;

	public float squirtImpactSpeed = 50.625f;

	[Header("Buildup Particles")]
	public float buildupParticleRatePeak = 30f;

	public float buildupParticleSpreadStart = 10f;

	public float buildupParticleSpreadPeak = 65f;

	[Header("Crawl Visual")]
	[Range(0f, 1f)]
	public float crawlVisibleFractionStart;

	[Range(0f, 1f)]
	public float crawlVisibleFractionPeak = 0.5f;

	[Range(0f, 1f)]
	public float crawlVisibleFractionRelease = 0.56f;

	public float crawlOpeningInset;

	public float crawlRootWiggleAngleStart = 2f;

	public float crawlRootWiggleAnglePeak = 7f;

	public float crawlBoneWiggleAngleStart = 6f;

	public float crawlBoneWiggleAnglePeak = 34f;

	public float crawlWiggleSpeedStart = 6f;

	public float crawlWiggleSpeedPeak = 26f;

	public float crawlPoseSpeedStart = 0.65f;

	public float crawlPoseSpeedPeak = 1.6f;

	public float crawlPoseAmountStart = 0.35f;

	public float crawlPoseAmountPeak = 2.2f;

	[Header("Sounds")]
	public Sound birthLoop = new Sound();

	public Sound dudSquirtSound = new Sound();

	public float birthLoopPitchStart = 1f;

	public float birthLoopPitchPeak = 2f;

	public float birthLoopGainStart;

	public float birthLoopGainPeak = 0.5f;

	public float birthLoopFadeSpeed = 10f;

	[HideInInspector]
	public State currentState;

	private static readonly List<LarvaPimpleSpawner> activePimples = new List<LarvaPimpleSpawner>();

	private static readonly List<LarvaPimpleSpawner> coordinatorBirthEligible = new List<LarvaPimpleSpawner>();

	private static readonly List<LarvaPimpleSpawner> coordinatorDudEligible = new List<LarvaPimpleSpawner>();

	private static int coordinatorFrame = -1;

	private static float coordinatorTimer;

	private Vector3 pimpleScaleOriginal = Vector3.one;

	private Vector3 openingLayerLocalPosition;

	private Quaternion openingLayerLocalRotation = Quaternion.identity;

	private float pimpleMotionPhase;

	private double stateStartTime;

	private float stateTimer;

	private float birthDuration;

	private float dudDuration;

	private float nextBirthTimer;

	private float nextDudTimer;

	private float dudAudienceCheckTimer;

	private float dudAudienceTimer;

	private float wigglePhase;

	private float squirtImpactTimer;

	private float squirtImpactAmount;

	private bool stateImpulse = true;

	private bool openingLayerCached;

	private float releaseSyncTimer;

	private float releaseRetryTimer;

	private int birthCycle;

	private int dudCycle;

	private readonly List<BirthParticleSetup> birthParticleSetups = new List<BirthParticleSetup>();

	private bool birthParticlesCached;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void StaticReset()
	{
		activePimples.Clear();
		coordinatorBirthEligible.Clear();
		coordinatorDudEligible.Clear();
		coordinatorFrame = -1;
		coordinatorTimer = 0f;
	}

	private void Awake()
	{
		if (Mathf.Approximately(buildupPulseAmount, 0.021f) && Mathf.Approximately(buildupInflateAmount, 0.02275f) && Mathf.Approximately(buildupSquashAmount, 0.014f) && Mathf.Approximately(buildupVibrationAmount, 0.009625f) && Mathf.Approximately(buildupVibrationSpeed, 133.65f))
		{
			buildupPulseAmount = 0.0168f;
			buildupInflateAmount = 0.0182f;
			buildupSquashAmount = 0.0112f;
			buildupVibrationAmount = 0.0077f;
			buildupVibrationSpeed = 147.015f;
		}
		if (Mathf.Approximately(squirtImpactTime, 0.9f) || Mathf.Approximately(squirtImpactTime, 1.08f))
		{
			squirtImpactTime = 1.62f;
		}
		if (!pimpleVisual)
		{
			pimpleVisual = base.transform;
		}
		if (!birthOrigin)
		{
			birthOrigin = base.transform;
		}
		if (!crawlVisual)
		{
			crawlVisual = GetComponentInChildren<LarvaPimpleCrawlVisual>(includeInactive: true);
		}
		if (!birthPuke)
		{
			birthPuke = GetComponentInChildren<SemiPuke>(includeInactive: true);
		}
		PimpleHierarchySetup();
		PimpleLayersCache();
		PimpleOpeningCache();
		BirthParticlesCache();
		pimpleScaleOriginal = pimpleVisual.localScale;
		if (!SetupValuesValid())
		{
			Debug.LogError("larva pimple setup values are invalid", this);
			base.enabled = false;
			return;
		}
		wigglePhase = (float)Mathf.Abs(GetInstanceID() % 997) * 0.117f;
		nextBirthTimer = RandomRange(startDelayMin, startDelayMax);
		nextDudTimer = RandomRange(dudDelayMin, dudDelayMax);
		dudAudienceCheckTimer = RandomRange(0f, dudAudienceCheckTime);
		StateSet(State.Dormant);
	}

	public override void OnEnable()
	{
		base.OnEnable();
		if (!activePimples.Contains(this))
		{
			activePimples.Add(this);
		}
	}

	public override void OnDisable()
	{
		float nextDelay = RandomRange(startDelayMin, startDelayMax);
		float nextDelay2 = RandomRange(dudDelayMin, dudDelayMax);
		if (currentState == State.DudBuildup)
		{
			DudCancelAuthority(dudCycle, nextDelay2);
		}
		else
		{
			int cycle = ((currentState != State.Dormant) ? birthCycle : 0);
			BirthCancelAuthority(cycle, nextDelay);
		}
		base.OnDisable();
		activePimples.Remove(this);
		if (currentState == State.DudBuildup)
		{
			DudCancelApply(nextDelay2);
		}
		else
		{
			BirthCancelApply(nextDelay);
		}
	}

	private void BirthCancelApply(float _nextDelay)
	{
		BirthLoopStop();
		BirthParticlesStop();
		BirthPukeStop();
		DudParticlesStop();
		if ((bool)crawlVisual)
		{
			crawlVisual.ResetVisual();
		}
		PimpleMotionReset();
		currentState = State.Dormant;
		stateImpulse = true;
		stateTimer = 0f;
		birthDuration = 0f;
		dudDuration = 0f;
		releaseSyncTimer = 0f;
		releaseRetryTimer = 0f;
		nextBirthTimer = Mathf.Max(0f, _nextDelay);
		nextDudTimer = RandomRange(dudDelayMin, dudDelayMax);
		dudAudienceTimer = 0f;
	}

	private void DudCancelApply(float _nextDelay)
	{
		BirthLoopStop();
		BirthParticlesStop();
		DudParticlesStop();
		if ((bool)crawlVisual)
		{
			crawlVisual.ResetVisual();
		}
		PimpleMotionReset();
		currentState = State.Dormant;
		stateImpulse = true;
		stateTimer = 0f;
		dudDuration = 0f;
		nextDudTimer = Mathf.Max(0f, _nextDelay);
	}

	public override void OnPlayerEnteredRoom(Player _newPlayer)
	{
		base.OnPlayerEnteredRoom(_newPlayer);
		if (SemiFunc.IsMasterClientOrSingleplayer() && _newPlayer != null && PhotonReady())
		{
			base.photonView.RPC("BirthSnapshotRPC", _newPlayer, (int)currentState, stateTimer, stateStartTime, birthDuration, dudDuration, nextBirthTimer, nextDudTimer, wigglePhase, birthCycle, dudCycle, releaseSyncTimer);
		}
	}

	private void Update()
	{
		StateMachine();
		DudAudienceTick();
		SquirtImpactTick();
		CoordinatorTick();
	}

	private void StateMachine()
	{
		switch (currentState)
		{
		case State.Dormant:
			StateDormant();
			break;
		case State.Buildup:
			StateBuildup();
			break;
		case State.Release:
			StateRelease();
			break;
		case State.Recover:
			StateRecover();
			break;
		case State.DudBuildup:
			StateDudBuildup();
			break;
		}
	}

	private void StateDormant()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			if ((bool)crawlVisual)
			{
				crawlVisual.ResetVisual();
			}
			BirthParticlesStop();
		}
		nextBirthTimer = Mathf.Max(0f, nextBirthTimer - Time.deltaTime);
		nextDudTimer = Mathf.Max(0f, nextDudTimer - Time.deltaTime);
		PimpleMotionDormant();
		BirthLoopTick(_active: false, birthLoopPitchStart, birthLoopGainStart);
	}

	private void StateBuildup()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			if ((bool)crawlVisual)
			{
				crawlVisual.Prepare(birthOrigin, crawlVisibleFractionStart, crawlOpeningInset);
			}
			BirthParticlesStop();
		}
		stateTimer = StateRemainingTime(BuildupDuration());
		float num = BuildupDuration();
		float num2 = ((num <= 0f) ? 1f : (1f - stateTimer / num));
		pimpleMotionPhase = PimpleMotionPhaseAt(BuildupDuration() - stateTimer, BuildupDuration(), 1f);
		PimpleMotionBuildup(num2);
		CrawlVisualTick(num2);
		float t = Smooth(num2);
		BirthLoopTick(_active: true, Mathf.Lerp(birthLoopPitchStart, birthLoopPitchPeak, t), Mathf.Lerp(birthLoopGainStart, birthLoopGainPeak, t));
		BirthParticlesTick(num2);
		if (stateTimer <= 0f && SemiFunc.IsMasterClientOrSingleplayer())
		{
			BirthPeakAuthority();
		}
	}

	private void StateRelease()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			BirthLoopStop();
			BirthParticlesStop();
		}
		stateTimer = Mathf.Max(0f, stateTimer - Time.deltaTime);
		releaseSyncTimer = Mathf.Max(0f, releaseSyncTimer - Time.deltaTime);
		releaseRetryTimer = Mathf.Max(0f, releaseRetryTimer - Time.deltaTime);
		float progress = ((releaseJerkTime <= 0f) ? 1f : (1f - stateTimer / releaseJerkTime));
		PimpleMotionRelease(progress);
		CrawlVisualReleaseTick(progress);
		if (stateTimer <= 0f && releaseRetryTimer <= 0f && SemiFunc.IsMasterClientOrSingleplayer())
		{
			releaseRetryTimer = Mathf.Max(0.05f, releaseRetryTime);
			BirthSpawnAuthority();
		}
		if (currentState == State.Release && releaseSyncTimer <= 0f)
		{
			BirthSpawnCommitApply();
		}
	}

	private void StateRecover()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			BirthLoopStop();
			if ((bool)crawlVisual)
			{
				crawlVisual.ResetVisual();
			}
		}
		stateTimer = Mathf.Max(0f, stateTimer - Time.deltaTime);
		PimpleMotionRecover();
		if (stateTimer <= 0f)
		{
			nextBirthTimer = RandomRange(cooldownMin, cooldownMax);
			StateSet(State.Dormant);
		}
	}

	private void StateDudBuildup()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			BirthLoopStop();
			BirthParticlesStop();
			DudParticlesStop();
			if ((bool)crawlVisual)
			{
				crawlVisual.ResetVisual();
			}
		}
		nextBirthTimer = Mathf.Max(0f, nextBirthTimer - Time.deltaTime);
		stateTimer = StateRemainingTime(DudBuildupDuration());
		float num = DudBuildupDuration();
		float progress = ((num <= 0f) ? 1f : (1f - stateTimer / num));
		pimpleMotionPhase = PimpleMotionPhaseAt(DudBuildupDuration() - stateTimer, DudBuildupDuration(), dudMotionAmount);
		PimpleMotionDudBuildup(progress);
		if (stateTimer <= 0f && SemiFunc.IsMasterClientOrSingleplayer())
		{
			DudPeakAuthority();
		}
	}

	private void StateSet(State _state)
	{
		if (currentState != _state || stateImpulse)
		{
			currentState = _state;
			stateImpulse = true;
			switch (currentState)
			{
			case State.Buildup:
				stateTimer = BuildupDuration();
				break;
			case State.Release:
				stateTimer = Mathf.Max(0.02f, releaseJerkTime);
				releaseSyncTimer = Mathf.Max(releaseJerkTime + 0.2f, releaseSyncTimeout);
				releaseRetryTimer = 0f;
				break;
			case State.Recover:
				stateTimer = recoverTime;
				break;
			case State.DudBuildup:
				stateTimer = DudBuildupDuration();
				break;
			default:
				stateTimer = 0f;
				break;
			}
		}
	}

	private static void CoordinatorTick()
	{
		if (coordinatorFrame == Time.frameCount)
		{
			return;
		}
		coordinatorFrame = Time.frameCount;
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		coordinatorTimer = Mathf.Max(0f, coordinatorTimer - Time.deltaTime);
		if (coordinatorTimer > 0f)
		{
			return;
		}
		float num = float.MaxValue;
		int num2 = 8;
		int num3 = 0;
		bool flag = false;
		coordinatorBirthEligible.Clear();
		coordinatorDudEligible.Clear();
		List<LarvaPimpleSpawner> list = coordinatorBirthEligible;
		List<LarvaPimpleSpawner> list2 = coordinatorDudEligible;
		for (int num4 = activePimples.Count - 1; num4 >= 0; num4--)
		{
			LarvaPimpleSpawner larvaPimpleSpawner = activePimples[num4];
			if (!larvaPimpleSpawner)
			{
				activePimples.RemoveAt(num4);
			}
			else
			{
				num = Mathf.Min(num, Mathf.Max(0.05f, larvaPimpleSpawner.coordinatorCheckTime));
				num2 = Mathf.Max(num2, Mathf.Max(8, larvaPimpleSpawner.targetLarvaCount));
				if (larvaPimpleSpawner.currentState == State.Buildup || larvaPimpleSpawner.currentState == State.Release)
				{
					num3++;
				}
				if (larvaPimpleSpawner.currentState == State.DudBuildup)
				{
					flag = true;
				}
				if ((larvaPimpleSpawner.currentState == State.Dormant || larvaPimpleSpawner.currentState == State.DudBuildup) && larvaPimpleSpawner.nextBirthTimer <= 0f && larvaPimpleSpawner.BirthReady())
				{
					list.Add(larvaPimpleSpawner);
				}
				if (larvaPimpleSpawner.currentState == State.Dormant && larvaPimpleSpawner.nextDudTimer <= 0f && larvaPimpleSpawner.DudReady())
				{
					list2.Add(larvaPimpleSpawner);
				}
			}
		}
		if (num == float.MaxValue)
		{
			num = 0.25f;
		}
		coordinatorTimer = num;
		if (list.Count == 0 && (flag || list2.Count == 0))
		{
			return;
		}
		int num5 = 0;
		Larva[] array = UnityEngine.Object.FindObjectsByType<Larva>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
		foreach (Larva larva in array)
		{
			if ((bool)larva && larva.isActiveAndEnabled)
			{
				num5++;
			}
		}
		if (num5 + num3 < num2)
		{
			if (list.Count > 0)
			{
				list[UnityEngine.Random.Range(0, list.Count)].BirthStartAuthority();
			}
		}
		else if (!flag && list2.Count > 0)
		{
			list2[UnityEngine.Random.Range(0, list2.Count)].DudStartAuthority();
		}
	}

	private void DudAudienceTick()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			dudAudienceTimer = 0f;
			return;
		}
		dudAudienceCheckTimer = Mathf.Max(0f, dudAudienceCheckTimer - Time.deltaTime);
		dudAudienceTimer = Mathf.Max(0f, dudAudienceTimer - Time.deltaTime);
		if (dudAudienceCheckTimer > 0f)
		{
			return;
		}
		dudAudienceCheckTimer = Mathf.Max(0.1f, dudAudienceCheckTime);
		dudAudienceTimer = 0f;
		if ((bool)GameDirector.instance && GameDirector.instance.PlayerList != null)
		{
			float num = Mathf.Max(0f, RenderSettings.fogEndDistance);
			Vector3 position = (birthOrigin ? birthOrigin.position : base.transform.position);
			if (num > 0f && (bool)SemiFunc.PlayerGetNearestPlayerAvatarWithinRange(num, position))
			{
				dudAudienceTimer = dudAudienceCheckTimer + 0.1f;
			}
		}
	}

	private void BirthStartAuthority()
	{
		bool flag = currentState == State.Dormant || currentState == State.DudBuildup;
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !flag || !BirthReady())
		{
			return;
		}
		float num = RandomRange(birthTimeMin, birthTimeMax);
		float num2 = UnityEngine.Random.Range(0f, MathF.PI * 2f);
		int num3 = ((birthCycle == int.MaxValue) ? 1 : (birthCycle + 1));
		double num4 = StateClock();
		if (SemiFunc.IsMultiplayer())
		{
			if (PhotonReady())
			{
				base.photonView.RPC("BirthStartRPC", RpcTarget.All, num, num2, num3, num4);
			}
		}
		else
		{
			BirthStartRPC(num, num2, num3, num4);
		}
	}

	private void BirthPeakAuthority()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || currentState != State.Buildup)
		{
			return;
		}
		if (SemiFunc.IsMultiplayer())
		{
			if (PhotonReady())
			{
				base.photonView.RPC("BirthPeakRPC", RpcTarget.All, birthCycle);
			}
		}
		else
		{
			BirthPeakRPC(birthCycle);
		}
	}

	private void DudStartAuthority()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || currentState != State.Dormant || !DudReady())
		{
			return;
		}
		float num = RandomRange(dudTimeMin, dudTimeMax);
		float num2 = UnityEngine.Random.Range(0f, MathF.PI * 2f);
		int num3 = ((dudCycle == int.MaxValue) ? 1 : (dudCycle + 1));
		float num4 = RandomRange(dudDelayMin, dudDelayMax);
		double num5 = StateClock();
		if (SemiFunc.IsMultiplayer())
		{
			if (PhotonReady())
			{
				base.photonView.RPC("DudStartRPC", RpcTarget.All, num, num2, num3, num4, num5);
			}
		}
		else
		{
			DudStartRPC(num, num2, num3, num4, num5);
		}
	}

	private void DudPeakAuthority()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || currentState != State.DudBuildup)
		{
			return;
		}
		if (SemiFunc.IsMultiplayer())
		{
			if (PhotonReady())
			{
				base.photonView.RPC("DudPeakRPC", RpcTarget.All, dudCycle);
			}
		}
		else
		{
			DudPeakRPC(dudCycle);
		}
	}

	private void DudCancelAuthority(int _cycle, float _nextDelay)
	{
		if (SemiFunc.IsMultiplayer() && SemiFunc.IsMasterClientOrSingleplayer() && _cycle > 0 && PhotonReady())
		{
			base.photonView.RPC("DudCancelRPC", RpcTarget.Others, _cycle, _nextDelay);
		}
	}

	private void BirthCancelAuthority(int _cycle, float _nextDelay)
	{
		if (SemiFunc.IsMultiplayer() && SemiFunc.IsMasterClientOrSingleplayer() && _cycle > 0 && PhotonReady())
		{
			base.photonView.RPC("BirthCancelRPC", RpcTarget.Others, _cycle, _nextDelay);
		}
	}

	[PunRPC]
	private void BirthStartRPC(float _duration, float _phase, int _cycle, double _startTime, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && _cycle > 0 && _cycle != birthCycle && Finite(_duration) && Finite(_phase) && Finite(_startTime))
		{
			if (currentState == State.DudBuildup)
			{
				DudCancelApply(nextDudTimer);
			}
			else if (currentState != State.Dormant)
			{
				BirthCancelApply(0f);
			}
			birthCycle = _cycle;
			birthDuration = Mathf.Clamp(_duration, Mathf.Min(birthTimeMin, birthTimeMax), Mathf.Max(birthTimeMin, birthTimeMax));
			wigglePhase = _phase;
			stateStartTime = _startTime;
			stateTimer = StateRemainingTime(BuildupDuration());
			pimpleMotionPhase = PimpleMotionPhaseAt(BuildupDuration() - stateTimer, BuildupDuration(), 1f);
			StateSet(State.Buildup);
			stateTimer = StateRemainingTime(BuildupDuration());
		}
	}

	[PunRPC]
	private void BirthCancelRPC(int _cycle, float _nextDelay, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && _cycle > 0 && Finite(_nextDelay))
		{
			birthCycle = _cycle;
			BirthCancelApply(Mathf.Clamp(_nextDelay, Mathf.Min(startDelayMin, startDelayMax), Mathf.Max(startDelayMin, startDelayMax)));
		}
	}

	[PunRPC]
	private void DudStartRPC(float _duration, float _phase, int _cycle, float _nextDelay, double _startTime, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && currentState == State.Dormant && _cycle > 0 && _cycle != dudCycle && Finite(_duration) && Finite(_phase) && Finite(_nextDelay) && Finite(_startTime))
		{
			dudCycle = _cycle;
			dudDuration = Mathf.Clamp(_duration, Mathf.Min(dudTimeMin, dudTimeMax), Mathf.Max(dudTimeMin, dudTimeMax));
			nextDudTimer = Mathf.Clamp(_nextDelay, Mathf.Min(dudDelayMin, dudDelayMax), Mathf.Max(dudDelayMin, dudDelayMax));
			wigglePhase = _phase;
			stateStartTime = _startTime;
			stateTimer = StateRemainingTime(DudBuildupDuration());
			pimpleMotionPhase = PimpleMotionPhaseAt(DudBuildupDuration() - stateTimer, DudBuildupDuration(), dudMotionAmount);
			StateSet(State.DudBuildup);
			stateTimer = StateRemainingTime(DudBuildupDuration());
		}
	}

	[PunRPC]
	private void DudPeakRPC(int _cycle, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && currentState == State.DudBuildup && _cycle == dudCycle)
		{
			DudReleaseEffect();
			StateSet(State.Dormant);
		}
	}

	[PunRPC]
	private void DudCancelRPC(int _cycle, float _nextDelay, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && currentState == State.DudBuildup && _cycle > 0 && _cycle == dudCycle && Finite(_nextDelay))
		{
			DudCancelApply(Mathf.Clamp(_nextDelay, Mathf.Min(dudDelayMin, dudDelayMax), Mathf.Max(dudDelayMin, dudDelayMax)));
		}
	}

	[PunRPC]
	private void BirthSnapshotRPC(int _state, float _stateTimer, double _stateStartTime, float _birthDuration, float _dudDuration, float _nextBirthTimer, float _nextDudTimer, float _wigglePhase, int _birthCycle, int _dudCycle, float _releaseSyncTimer, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && _state >= 0 && _state <= 4 && _birthCycle >= 0 && _dudCycle >= 0 && Finite(_stateTimer) && Finite(_stateStartTime) && Finite(_birthDuration) && Finite(_dudDuration) && Finite(_nextBirthTimer) && Finite(_nextDudTimer) && Finite(_wigglePhase) && Finite(_releaseSyncTimer))
		{
			birthCycle = _birthCycle;
			dudCycle = _dudCycle;
			birthDuration = Mathf.Clamp(_birthDuration, Mathf.Min(birthTimeMin, birthTimeMax), Mathf.Max(birthTimeMin, birthTimeMax));
			dudDuration = Mathf.Clamp(_dudDuration, Mathf.Min(dudTimeMin, dudTimeMax), Mathf.Max(dudTimeMin, dudTimeMax));
			stateStartTime = _stateStartTime;
			switch (_state)
			{
			case 1:
				stateTimer = StateRemainingTime(BuildupDuration());
				break;
			case 4:
				stateTimer = StateRemainingTime(DudBuildupDuration());
				break;
			default:
				stateTimer = Mathf.Max(0f, _stateTimer);
				break;
			}
			nextBirthTimer = Mathf.Max(0f, _nextBirthTimer);
			nextDudTimer = Mathf.Max(0f, _nextDudTimer);
			releaseSyncTimer = Mathf.Max(0f, _releaseSyncTimer);
			releaseRetryTimer = 0f;
			wigglePhase = _wigglePhase;
			switch (_state)
			{
			case 1:
				pimpleMotionPhase = PimpleMotionPhaseAt(BuildupDuration() - stateTimer, BuildupDuration(), 1f);
				break;
			case 4:
				pimpleMotionPhase = PimpleMotionPhaseAt(DudBuildupDuration() - stateTimer, DudBuildupDuration(), dudMotionAmount);
				break;
			}
			currentState = (State)_state;
			stateImpulse = true;
		}
	}

	private void BirthLoopTick(bool _active, float _pitch, float _gain)
	{
		if ((bool)birthLoop.Source && birthLoop.Sounds != null && birthLoop.Sounds.Length != 0)
		{
			birthLoop.PlayLoop(_active, birthLoopFadeSpeed, birthLoopFadeSpeed, _pitch, Mathf.Clamp01(_gain));
		}
	}

	private void BirthLoopStop()
	{
		if ((bool)birthLoop.Source)
		{
			birthLoop.Source.Stop();
		}
	}

	private void DudReleaseEffect()
	{
		if ((bool)birthOrigin && (bool)birthPuke && (bool)dudBurstParticles)
		{
			PimpleOpeningSync();
			SquirtImpactImpulse(dudImpactAmount);
			CameraShakeDud();
			birthPuke.transform.SetPositionAndRotation(birthOrigin.position, birthOrigin.rotation);
			dudBurstParticles.transform.SetPositionAndRotation(birthOrigin.position, birthOrigin.rotation);
			dudBurstParticles.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ParticleSystem.ShapeModule shape = dudBurstParticles.shape;
			shape.enabled = true;
			shape.angle = Mathf.Clamp(dudParticleSpread, 0f, 90f);
			shape.rotation = Vector3.zero;
			ParticleSystem.CollisionModule collision = dudBurstParticles.collision;
			collision.enabled = false;
			EnemySlowMouthParticlePukeCollision component = dudBurstParticles.GetComponent<EnemySlowMouthParticlePukeCollision>();
			if ((bool)component)
			{
				component.enabled = false;
			}
			dudBurstParticles.Emit(Mathf.Max(1, dudParticleCount));
			if (dudSquirtSound != null)
			{
				dudSquirtSound.Play(birthOrigin);
			}
		}
	}

	[PunRPC]
	private void BirthPeakRPC(int _cycle, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && currentState == State.Buildup && _cycle == birthCycle)
		{
			pimpleMotionPhase = PimpleMotionPhaseAt(BuildupDuration(), BuildupDuration(), 1f);
			StateSet(State.Release);
		}
	}

	private void BirthSpawnAuthority()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || currentState != State.Release || !BirthReady())
		{
			return;
		}
		if (SemiFunc.IsMultiplayer())
		{
			if (PhotonReady())
			{
				base.photonView.RPC("BirthSpawnCommitRPC", RpcTarget.All, birthCycle);
			}
		}
		else
		{
			BirthSpawnCommitRPC(birthCycle);
		}
	}

	[PunRPC]
	private void BirthSpawnCommitRPC(int _cycle, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info) || currentState != State.Release || _cycle != birthCycle)
		{
			return;
		}
		BirthSpawnCommitApply();
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			bool flag = SpawnLarva(SpawnPrefabGet());
			BirthSpawnResultApply(flag);
			if (SemiFunc.IsMultiplayer() && PhotonReady())
			{
				base.photonView.RPC("BirthSpawnResultRPC", RpcTarget.Others, _cycle, flag);
			}
		}
	}

	[PunRPC]
	private void BirthSpawnResultRPC(int _cycle, bool _spawned, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && _cycle == birthCycle && currentState == State.Recover)
		{
			BirthSpawnResultApply(_spawned);
		}
	}

	private void BirthSpawnCommitApply()
	{
		if (currentState == State.Release)
		{
			StateSet(State.Recover);
			BirthParticlesStop();
			if ((bool)crawlVisual)
			{
				crawlVisual.ResetVisual();
			}
		}
	}

	private void BirthSpawnResultApply(bool _spawned)
	{
		if (_spawned && currentState == State.Recover)
		{
			SquirtImpactImpulse();
			CameraShakeBirth();
			if ((bool)birthPuke && (bool)birthOrigin)
			{
				birthPuke.PukeActive(birthOrigin.position, birthOrigin.rotation);
			}
		}
	}

	private void CameraShakeBirth()
	{
		CameraShakeApply(birthCameraShakeStrength, birthCameraImpactStrength, birthCameraShakeTime, birthCameraImpactTime);
	}

	private void CameraShakeDud()
	{
		CameraShakeApply(dudCameraShakeStrength, dudCameraImpactStrength, dudCameraShakeTime, dudCameraImpactTime);
	}

	private void CameraShakeApply(float _shakeStrength, float _impactStrength, float _shakeTime, float _impactTime)
	{
		if ((bool)GameDirector.instance && (bool)GameDirector.instance.CameraShake && (bool)GameDirector.instance.CameraImpact)
		{
			Vector3 position = (birthOrigin ? birthOrigin.position : base.transform.position);
			float distanceMin = Mathf.Max(0f, cameraShakeDistanceMin);
			float distanceMax = Mathf.Max(distanceMin, cameraShakeDistanceMax);
			GameDirector.instance.CameraShake.ShakeDistance(Mathf.Max(0f, _shakeStrength), distanceMin, distanceMax, position, Mathf.Max(0f, _shakeTime));
			GameDirector.instance.CameraImpact.ShakeDistance(Mathf.Max(0f, _impactStrength), distanceMin, distanceMax, position, Mathf.Max(0f, _impactTime));
		}
	}

	private bool PhotonReady()
	{
		if (!PhotonNetwork.InRoom || !PhotonNetwork.IsConnectedAndReady || PhotonNetwork.MasterClient == null)
		{
			return false;
		}
		if (!base.photonView || base.photonView.ViewID == 0)
		{
			return false;
		}
		return PhotonView.Find(base.photonView.ViewID) == base.photonView;
	}

	private GameObject SpawnPrefabGet()
	{
		if (SemiFunc.IsMultiplayer())
		{
			if (string.IsNullOrWhiteSpace(larvaResourcePath))
			{
				return null;
			}
			return Resources.Load<GameObject>(larvaResourcePath);
		}
		return larvaPrefab;
	}

	private bool SpawnPrefabValid(GameObject _spawnPrefab)
	{
		if (!_spawnPrefab || !birthOrigin || !crawlVisual || !birthPuke)
		{
			return false;
		}
		Larva component = _spawnPrefab.GetComponent<Larva>();
		Rigidbody component2 = _spawnPrefab.GetComponent<Rigidbody>();
		PhysGrabObject component3 = _spawnPrefab.GetComponent<PhysGrabObject>();
		if (!component || !component.enabled || !component2 || !component3 || !component3.enabled)
		{
			return false;
		}
		if (SemiFunc.IsMultiplayer() && !_spawnPrefab.GetComponent<PhotonView>())
		{
			return false;
		}
		BotSystemSpringPoseAnimator componentInChildren = _spawnPrefab.GetComponentInChildren<BotSystemSpringPoseAnimator>(includeInactive: true);
		Transform transform = PrefabRigTransformFind(componentInChildren, "Larva Middle Back Main");
		Transform transform2 = PrefabRigTransformFind(componentInChildren, "Larva Middle Front Main");
		if ((bool)transform && (bool)transform2)
		{
			return transform != transform2;
		}
		return false;
	}

	private bool BirthReady()
	{
		if (SemiFunc.IsMultiplayer() && !PhotonReady())
		{
			return false;
		}
		return SpawnPrefabValid(SpawnPrefabGet());
	}

	private bool DudReady()
	{
		if (dudAudienceTimer <= 0f || !birthOrigin || !birthPuke || !dudBurstParticles)
		{
			return false;
		}
		if (dudSquirtSound == null || dudSquirtSound.Sounds == null || dudSquirtSound.Sounds.Length == 0)
		{
			return false;
		}
		if (SemiFunc.IsMultiplayer() && !PhotonReady())
		{
			return false;
		}
		return true;
	}

	private bool SpawnLarva(GameObject _spawnPrefab)
	{
		if (!SpawnPrefabValid(_spawnPrefab))
		{
			return false;
		}
		bool flag = SemiFunc.IsMultiplayer();
		GameObject gameObject = null;
		try
		{
			LarvaSpawnTransform(_spawnPrefab, out var _position, out var _rotation);
			gameObject = ((!flag) ? UnityEngine.Object.Instantiate(_spawnPrefab, _position, _rotation) : PhotonNetwork.InstantiateRoomObject(larvaResourcePath, _position, _rotation, 0));
			if (!gameObject)
			{
				return false;
			}
			Larva component = gameObject.GetComponent<Larva>();
			Rigidbody component2 = gameObject.GetComponent<Rigidbody>();
			PhysGrabObject component3 = gameObject.GetComponent<PhysGrabObject>();
			if (!component || !component.enabled || !component2 || !component3 || !component3.enabled || component3.rb != component2)
			{
				SpawnedRemoveSafe(gameObject, flag);
				return false;
			}
			Vector3 velocity = birthOrigin.forward * releaseVelocity + birthOrigin.up * releaseUpVelocity;
			Vector3 angularVelocity = UnityEngine.Random.onUnitSphere * releaseTorque;
			component.StartCoroutine(SpawnLaunch(gameObject, component3, component2, velocity, angularVelocity, releaseLaunchTimeout, flag));
			return true;
		}
		catch (Exception ex)
		{
			SpawnedRemoveSafe(gameObject, flag);
			Debug.LogError("larva pimple spawn broke... " + ex.Message, this);
			return false;
		}
	}

	private static IEnumerator SpawnLaunch(GameObject _spawned, PhysGrabObject _physGrabObject, Rigidbody _rb, Vector3 _velocity, Vector3 _angularVelocity, float _timeout, bool _multiplayer)
	{
		float _timer = Mathf.Max(0.01f, _timeout);
		while ((bool)_spawned && (bool)_physGrabObject && (bool)_rb && (!_physGrabObject.spawned || _rb.isKinematic))
		{
			if (_multiplayer && (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient))
			{
				yield break;
			}
			_timer = Mathf.Max(0f, _timer - Time.deltaTime);
			if (_timer <= 0f)
			{
				SpawnedRemoveSafe(_spawned, _multiplayer);
				yield break;
			}
			yield return null;
		}
		if (!_spawned || !_physGrabObject || !_rb || _rb.isKinematic)
		{
			SpawnedRemoveSafe(_spawned, _multiplayer);
		}
		else if (!_multiplayer || (PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient))
		{
			try
			{
				_rb.linearVelocity = _velocity;
				_rb.angularVelocity = _angularVelocity;
			}
			catch (Exception ex)
			{
				Debug.LogError("larva pimple launch broke.. " + ex.Message, _spawned);
				SpawnedRemoveSafe(_spawned, _multiplayer);
			}
		}
	}

	private static void SpawnedRemoveSafe(GameObject _spawned, bool _multiplayer)
	{
		if (!_spawned || (_multiplayer && (!PhotonNetwork.InRoom || !PhotonNetwork.IsConnectedAndReady || !PhotonNetwork.IsMasterClient)))
		{
			return;
		}
		try
		{
			if (_multiplayer && (bool)_spawned.GetComponent<PhotonView>())
			{
				PhotonNetwork.Destroy(_spawned);
			}
			else
			{
				UnityEngine.Object.Destroy(_spawned);
			}
		}
		catch (Exception ex)
		{
			Debug.LogError("larva pimple cleanup broke... " + ex.Message, _spawned);
		}
	}

	private void LarvaSpawnTransform(GameObject _spawnPrefab, out Vector3 _position, out Quaternion _rotation)
	{
		float num = (crawlVisual ? crawlVisual.DistanceForVisibleFraction(crawlVisibleFractionRelease, crawlOpeningInset) : (-0.07f));
		_position = birthOrigin.position + birthOrigin.forward * num;
		_rotation = (((bool)crawlVisual && (bool)crawlVisual.visualRoot) ? crawlVisual.visualRoot.rotation : Quaternion.LookRotation(birthOrigin.forward, birthOrigin.up));
		BotSystemSpringPoseAnimator componentInChildren = _spawnPrefab.GetComponentInChildren<BotSystemSpringPoseAnimator>(includeInactive: true);
		Transform transform = PrefabRigTransformFind(componentInChildren, "Larva Middle Back Main");
		Transform transform2 = PrefabRigTransformFind(componentInChildren, "Larva Middle Front Main");
		if (!transform || !transform2)
		{
			return;
		}
		Vector3 vector = _spawnPrefab.transform.InverseTransformDirection(transform2.position - transform.position);
		if (!(vector.sqrMagnitude < 0.0001f))
		{
			if (!crawlVisual || !crawlVisual.visualRoot)
			{
				_rotation = birthOrigin.rotation * Quaternion.FromToRotation(vector.normalized, Vector3.forward);
			}
			Vector3 vector2 = _spawnPrefab.transform.InverseTransformPoint(transform.position);
			Vector3 vector3 = _rotation * Vector3.Scale(vector2, _spawnPrefab.transform.localScale);
			_position -= vector3;
		}
	}

	private static Transform PrefabRigTransformFind(BotSystemSpringPoseAnimator _animator, string _name)
	{
		Transform transform = (((bool)_animator && (bool)_animator.modelRoot) ? _animator.modelRoot : null);
		if (!transform)
		{
			return null;
		}
		Transform transform2 = null;
		Transform[] componentsInChildren = transform.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform3 in componentsInChildren)
		{
			if ((bool)transform3 && !(transform3.name != _name))
			{
				if ((bool)transform2)
				{
					return null;
				}
				transform2 = transform3;
			}
		}
		return transform2;
	}

	private void CrawlVisualTick(float _progress)
	{
		if ((bool)crawlVisual)
		{
			float t = Smooth(_progress);
			crawlVisual.Tick(birthOrigin, Mathf.Lerp(crawlVisibleFractionStart, crawlVisibleFractionPeak, t), crawlOpeningInset, Mathf.Lerp(crawlRootWiggleAngleStart, crawlRootWiggleAnglePeak, t), Mathf.Lerp(crawlBoneWiggleAngleStart, crawlBoneWiggleAnglePeak, t), Mathf.Lerp(crawlWiggleSpeedStart, crawlWiggleSpeedPeak, t), Mathf.Lerp(crawlPoseSpeedStart, crawlPoseSpeedPeak, t), Mathf.Lerp(crawlPoseAmountStart, crawlPoseAmountPeak, t));
		}
	}

	private void CrawlVisualReleaseTick(float _progress)
	{
		if ((bool)crawlVisual)
		{
			float t = Smooth(_progress);
			crawlVisual.Tick(birthOrigin, Mathf.Lerp(crawlVisibleFractionPeak, crawlVisibleFractionRelease, t), crawlOpeningInset, crawlRootWiggleAnglePeak * Mathf.Lerp(1f, 1.3f, t), crawlBoneWiggleAnglePeak * Mathf.Lerp(1f, 1.25f, t), crawlWiggleSpeedPeak * Mathf.Lerp(1f, 1.2f, t), crawlPoseSpeedPeak, crawlPoseAmountPeak * Mathf.Lerp(1f, 1.15f, t));
		}
	}

	private void BirthParticlesCache()
	{
		if (birthParticlesCached)
		{
			return;
		}
		birthParticlesCached = true;
		if (!birthPuke || buildupParticles == null)
		{
			return;
		}
		HashSet<ParticleSystem> hashSet = new HashSet<ParticleSystem>();
		foreach (ParticleSystem buildupParticle in buildupParticles)
		{
			if ((bool)buildupParticle && hashSet.Add(buildupParticle))
			{
				ParticleSystem.EmissionModule emission = buildupParticle.emission;
				ParticleSystem.ShapeModule shape = buildupParticle.shape;
				birthParticleSetups.Add(new BirthParticleSetup
				{
					particles = buildupParticle,
					rate = emission.rateOverTime,
					angle = shape.angle,
					localPosition = buildupParticle.transform.localPosition,
					localRotation = buildupParticle.transform.localRotation,
					shapeRotation = shape.rotation,
					shapeEnabled = shape.enabled,
					emissionEnabled = emission.enabled
				});
			}
		}
	}

	private void BirthParticlesTick(float _progress)
	{
		BirthParticlesCache();
		if (!birthPuke || !birthOrigin || birthParticleSetups.Count == 0)
		{
			return;
		}
		birthPuke.transform.SetPositionAndRotation(birthOrigin.position, birthOrigin.rotation);
		float num = Smooth(_progress);
		float num2 = Mathf.Max(0f, buildupParticleRatePeak) * num / (float)birthParticleSetups.Count;
		float num3 = Mathf.Clamp(buildupParticleSpreadStart, 0f, 90f);
		float num4 = Mathf.Clamp(buildupParticleSpreadPeak, 0f, 90f);
		float angle = Mathf.Lerp(num3, num4, num);
		foreach (BirthParticleSetup birthParticleSetup in birthParticleSetups)
		{
			if ((bool)birthParticleSetup.particles)
			{
				birthParticleSetup.particles.transform.localPosition = Vector3.zero;
				birthParticleSetup.particles.transform.localRotation = Quaternion.identity;
				ParticleSystem.EmissionModule emission = birthParticleSetup.particles.emission;
				emission.enabled = true;
				emission.rateOverTime = num2;
				ParticleSystem.ShapeModule shape = birthParticleSetup.particles.shape;
				shape.enabled = true;
				shape.angle = angle;
				shape.rotation = Vector3.zero;
				if (num2 <= 0.001f)
				{
					birthParticleSetup.particles.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
				}
				else if (!birthParticleSetup.particles.isPlaying)
				{
					birthParticleSetup.particles.Play(withChildren: true);
				}
			}
		}
	}

	private void BirthParticlesStop()
	{
		BirthParticlesCache();
		foreach (BirthParticleSetup birthParticleSetup in birthParticleSetups)
		{
			if ((bool)birthParticleSetup.particles)
			{
				birthParticleSetup.particles.transform.localPosition = birthParticleSetup.localPosition;
				birthParticleSetup.particles.transform.localRotation = birthParticleSetup.localRotation;
				birthParticleSetup.particles.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
				ParticleSystem.EmissionModule emission = birthParticleSetup.particles.emission;
				emission.rateOverTime = birthParticleSetup.rate;
				emission.enabled = birthParticleSetup.emissionEnabled;
				ParticleSystem.ShapeModule shape = birthParticleSetup.particles.shape;
				shape.angle = birthParticleSetup.angle;
				shape.rotation = birthParticleSetup.shapeRotation;
				shape.enabled = birthParticleSetup.shapeEnabled;
			}
		}
	}

	private void DudParticlesStop()
	{
		if ((bool)dudBurstParticles)
		{
			dudBurstParticles.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		}
	}

	private void BirthPukeStop()
	{
		if (!birthPuke)
		{
			return;
		}
		birthPuke.PukeStop();
		birthPuke.state = SemiPuke.State.None;
		if ((bool)birthPuke.pukeLight)
		{
			birthPuke.pukeLight.intensity = 0f;
			birthPuke.pukeLight.enabled = false;
		}
		ParticleSystem[] componentsInChildren = birthPuke.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		foreach (ParticleSystem particleSystem in componentsInChildren)
		{
			if ((bool)particleSystem)
			{
				particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			}
		}
		SoundSourceStop(birthPuke.soundPukeStart);
		SoundSourceStop(birthPuke.soundPukeLoop);
		SoundSourceStop(birthPuke.soundPukeEnd);
	}

	private static void SoundSourceStop(Sound _sound)
	{
		if (_sound != null && (bool)_sound.Source)
		{
			_sound.Source.Stop();
		}
	}

	private void PimpleMotionDormant()
	{
		PimpleMotionApply(0f, 0f, _integratePhase: true, 0.2f);
	}

	private void PimpleMotionBuildup(float _progress)
	{
		PimpleMotionApply(_progress, 0f, _integratePhase: false);
	}

	private void PimpleMotionDudBuildup(float _progress)
	{
		PimpleMotionApply(Smooth(_progress) * Mathf.Clamp01(dudMotionAmount), 0f, _integratePhase: false);
	}

	private void PimpleMotionRelease(float _progress)
	{
		float num = Smooth(_progress);
		PimpleMotionApply(1f, Mathf.Sin(num * MathF.PI));
	}

	private void PimpleMotionApply(float _progress, float _releaseImpulse, bool _integratePhase = true, float _motionMultiplier = 1f)
	{
		if (pimpleLayers == null)
		{
			return;
		}
		float num = Smooth(_progress);
		float num2 = Mathf.Lerp(dormantPulseSpeed, buildupVibrationSpeed, num * num);
		if (_integratePhase)
		{
			pimpleMotionPhase += Time.deltaTime * Mathf.Max(0f, num2);
		}
		if ((bool)pimpleVisual)
		{
			pimpleVisual.localScale = pimpleScaleOriginal;
		}
		PimpleLayer[] array = pimpleLayers;
		foreach (PimpleLayer pimpleLayer in array)
		{
			if (pimpleLayer != null && (bool)pimpleLayer.transform)
			{
				float t = Mathf.Clamp(pimpleLayer.firmness, 0.05f, 1f);
				float num3 = Mathf.Lerp(1.5f, 0.78f, t);
				float num4 = Mathf.Max(0f, pimpleLayer.motionAmount) * Mathf.Max(0f, _motionMultiplier);
				float num5 = pimpleMotionPhase * Mathf.Lerp(0.78f, 1.18f, t) + pimpleLayer.phaseOffset + wigglePhase;
				float num6 = Mathf.Sin(num5);
				float num7 = Mathf.Sin(num5 * 0.73f + 1.4f);
				float num8 = Mathf.Sin(num5 * 2.43f + 0.35f);
				float num9 = Mathf.Sin(num5 * 0.47f + pimpleLayer.phaseOffset * 0.61f + 0.8f);
				float num10 = Mathf.Lerp(dormantPulseAmount, buildupPulseAmount, num);
				float num11 = (num6 * num10 + num9 * num10 * Mathf.Lerp(0.55f, 0.25f, t) + num8 * buildupVibrationAmount * num * num) * num4 * num3;
				float num12 = buildupInflateAmount * num * num4 * Mathf.Lerp(1f, 0.7f, t);
				float num13 = _releaseImpulse * Mathf.Lerp(0.3f, 0.14f, t) * num4;
				float num14 = (num7 + num9 * 0.42f) * Mathf.Lerp(0.025f, 0.044f, num) * num4 * num3;
				float num15 = Mathf.Max(0.35f, 1f + num12 + num11 + num13);
				float y = Mathf.Max(0.35f, 1f - buildupSquashAmount * num * num4 - num11 * 0.38f - num13 * 0.55f);
				Vector3 targetScale = Vector3.Scale(pimpleLayer.scaleOriginal, new Vector3(num15 * (1f + num14), y, num15 * (1f - num14)));
				targetScale = SquirtImpactScale(pimpleLayer, targetScale);
				float num16 = buildupLayerSlideAmount * Mathf.Lerp(0.15f, 1f, num) * num4 * num3;
				Vector3 targetPosition = pimpleLayer.positionOriginal + new Vector3(num7 * num16, num13 * 0.025f, (num8 * 0.72f + num9 * 0.48f) * num16);
				float num17 = buildupLayerTiltAngle * Mathf.Lerp(0.15f, 1f, num) * num4 * num3;
				Vector3 targetPosition2 = new Vector3((num7 * 0.72f + num8 * 0.18f + num9 * 0.35f) * num17, (num6 * 0.34f + num8 * 0.16f - num9 * 0.22f) * num17, (num6 * 0.68f - num7 * 0.2f + num9 * 0.42f) * num17);
				pimpleLayer.transform.localScale = SemiFunc.SpringVector3Get(pimpleLayer.scaleSpring, targetScale);
				pimpleLayer.transform.localPosition = SemiFunc.SpringVector3Get(pimpleLayer.positionSpring, targetPosition);
				Vector3 euler = SemiFunc.SpringVector3Get(pimpleLayer.rotationSpring, targetPosition2);
				pimpleLayer.transform.localRotation = pimpleLayer.rotationOriginal * Quaternion.Euler(euler);
			}
		}
		PimpleOpeningSync();
	}

	private void PimpleMotionRecover()
	{
		if (pimpleLayers == null)
		{
			return;
		}
		PimpleLayer[] array = pimpleLayers;
		foreach (PimpleLayer pimpleLayer in array)
		{
			if (pimpleLayer != null && (bool)pimpleLayer.transform)
			{
				Vector3 targetPosition = SquirtImpactScale(pimpleLayer, pimpleLayer.scaleOriginal);
				pimpleLayer.transform.localScale = SemiFunc.SpringVector3Get(pimpleLayer.scaleSpring, targetPosition);
				pimpleLayer.transform.localPosition = SemiFunc.SpringVector3Get(pimpleLayer.positionSpring, pimpleLayer.positionOriginal);
				Vector3 euler = SemiFunc.SpringVector3Get(pimpleLayer.rotationSpring, Vector3.zero);
				pimpleLayer.transform.localRotation = pimpleLayer.rotationOriginal * Quaternion.Euler(euler);
			}
		}
		PimpleOpeningSync();
	}

	private void PimpleMotionReset()
	{
		pimpleMotionPhase = 0f;
		squirtImpactTimer = 0f;
		squirtImpactAmount = 0f;
		if ((bool)pimpleVisual)
		{
			pimpleVisual.localScale = pimpleScaleOriginal;
		}
		if (pimpleLayers == null)
		{
			return;
		}
		PimpleLayer[] array = pimpleLayers;
		foreach (PimpleLayer pimpleLayer in array)
		{
			if (pimpleLayer != null && (bool)pimpleLayer.transform)
			{
				pimpleLayer.transform.localPosition = pimpleLayer.positionOriginal;
				pimpleLayer.transform.localRotation = pimpleLayer.rotationOriginal;
				pimpleLayer.transform.localScale = pimpleLayer.scaleOriginal;
				PimpleLayerSpringReset(pimpleLayer);
			}
		}
		PimpleOpeningSync();
	}

	private void PimpleHierarchySetup()
	{
		if (pimpleLayers == null || !pimpleOpeningLayer)
		{
			return;
		}
		Transform transform = null;
		PimpleLayer[] array = pimpleLayers;
		foreach (PimpleLayer pimpleLayer in array)
		{
			if (pimpleLayer != null && (bool)pimpleLayer.transform && !(pimpleLayer.transform == pimpleOpeningLayer))
			{
				transform = pimpleLayer.transform;
				break;
			}
		}
		if ((bool)transform && pimpleOpeningLayer.parent != transform)
		{
			pimpleOpeningLayer.SetParent(transform, worldPositionStays: true);
		}
		if ((bool)crawlVisual && crawlVisual.transform.parent != pimpleOpeningLayer)
		{
			crawlVisual.transform.SetParent(pimpleOpeningLayer, worldPositionStays: true);
		}
	}

	private void PimpleLayersCache()
	{
		if (pimpleLayers == null)
		{
			return;
		}
		PimpleLayer[] array = pimpleLayers;
		foreach (PimpleLayer pimpleLayer in array)
		{
			if (pimpleLayer != null && (bool)pimpleLayer.transform)
			{
				pimpleLayer.positionOriginal = pimpleLayer.transform.localPosition;
				pimpleLayer.rotationOriginal = pimpleLayer.transform.localRotation;
				pimpleLayer.scaleOriginal = pimpleLayer.transform.localScale;
				PimpleLayerSpringReset(pimpleLayer);
			}
		}
	}

	private static void PimpleLayerSpringReset(PimpleLayer _layer)
	{
		if (_layer != null)
		{
			float t = Mathf.Clamp(_layer.firmness, 0.05f, 1f);
			float num = Mathf.Lerp(4.5f, 11.5f, t) * 2.25f;
			float damping = Mathf.Lerp(0.12f, 0.32f, t);
			float speed = Mathf.Lerp(7.5f, 15.5f, t) * 4.05f;
			float damping2 = Mathf.Lerp(0.1f, 0.26f, t) * 1.5f;
			PimpleLayer pimpleLayer = _layer;
			if (pimpleLayer.positionSpring == null)
			{
				pimpleLayer.positionSpring = new SpringVector3();
			}
			pimpleLayer = _layer;
			if (pimpleLayer.rotationSpring == null)
			{
				pimpleLayer.rotationSpring = new SpringVector3();
			}
			pimpleLayer = _layer;
			if (pimpleLayer.scaleSpring == null)
			{
				pimpleLayer.scaleSpring = new SpringVector3();
			}
			_layer.positionSpring.speed = num;
			_layer.positionSpring.damping = damping;
			_layer.positionSpring.lastPosition = _layer.positionOriginal;
			_layer.positionSpring.springVelocity = Vector3.zero;
			_layer.rotationSpring.speed = num * 0.9f;
			_layer.rotationSpring.damping = damping;
			_layer.rotationSpring.lastPosition = Vector3.zero;
			_layer.rotationSpring.springVelocity = Vector3.zero;
			_layer.scaleSpring.speed = speed;
			_layer.scaleSpring.damping = damping2;
			_layer.scaleSpring.lastPosition = _layer.scaleOriginal;
			_layer.scaleSpring.springVelocity = Vector3.zero;
		}
	}

	private void SquirtImpactImpulse(float _amount = 1f)
	{
		float num = Mathf.Clamp01(_amount);
		squirtImpactTimer = Mathf.Max(squirtImpactTimer, squirtImpactTime);
		squirtImpactAmount = Mathf.Max(squirtImpactAmount, num);
		if (pimpleLayers == null)
		{
			return;
		}
		PimpleLayer[] array = pimpleLayers;
		foreach (PimpleLayer pimpleLayer in array)
		{
			if (pimpleLayer != null && (bool)pimpleLayer.transform)
			{
				float t = Mathf.Clamp(pimpleLayer.firmness, 0.05f, 1f);
				float num2 = Mathf.Lerp(1.45f, 0.82f, t);
				float num3 = Mathf.Max(0f, pimpleLayer.motionAmount);
				float num4 = squirtImpactScaleAmount * num * num3 * num2;
				Vector3 vector = new Vector3(Mathf.Sin(pimpleLayer.phaseOffset + 0.9f), 0f, Mathf.Cos(pimpleLayer.phaseOffset + 0.9f));
				pimpleLayer.scaleSpring.springVelocity += new Vector3((0f - num4) * squirtImpactRadialPinch * 2.2f, num4 * 3.4f, (0f - num4) * squirtImpactRadialPinch * 2.2f);
				pimpleLayer.positionSpring.springVelocity += (vector * 0.11f + Vector3.up * 0.08f) * num4;
				pimpleLayer.rotationSpring.springVelocity += new Vector3(vector.z * 52f, vector.x * 28f, (0f - vector.x) * 52f) * num4;
			}
		}
	}

	private void SquirtImpactTick()
	{
		if (squirtImpactTimer > 0f)
		{
			squirtImpactTimer = Mathf.Max(0f, squirtImpactTimer - Time.deltaTime);
			if (squirtImpactTimer <= 0f)
			{
				squirtImpactAmount = 0f;
			}
		}
	}

	private Vector3 SquirtImpactScale(PimpleLayer _layer, Vector3 _targetScale)
	{
		if (_layer == null || squirtImpactTimer <= 0f || squirtImpactTime <= 0f)
		{
			return _targetScale;
		}
		float num = squirtImpactTime - squirtImpactTimer;
		float num2 = Mathf.Max(0f, _layer.impactDelay);
		if (num < num2)
		{
			return _targetScale;
		}
		float num3 = Mathf.Max(0.01f, squirtImpactTime - num2);
		float num4 = Mathf.Clamp01((num - num2) / num3);
		float num5 = Smooth(1f - num4);
		float t = Mathf.Clamp(_layer.firmness, 0.05f, 1f);
		float num6 = Mathf.Lerp(1.25f, 0.85f, t);
		float num7 = Mathf.Max(0f, squirtImpactSpeed);
		float num8 = Mathf.Cos((num - num2) * num7) * num5 * squirtImpactScaleAmount * squirtImpactAmount * Mathf.Max(0f, _layer.motionAmount) * num6;
		float num9 = Mathf.Clamp01(squirtImpactRadialPinch);
		Vector3 vector = new Vector3(Mathf.Max(0.35f, 1f - num8 * num9), Mathf.Max(0.35f, 1f + num8), Mathf.Max(0.35f, 1f - num8 * num9));
		return Vector3.Scale(_targetScale, vector);
	}

	private void PimpleOpeningCache()
	{
		openingLayerCached = false;
		if ((bool)pimpleOpeningLayer && (bool)birthOrigin)
		{
			openingLayerLocalPosition = pimpleOpeningLayer.InverseTransformPoint(birthOrigin.position);
			openingLayerLocalRotation = Quaternion.Inverse(pimpleOpeningLayer.rotation) * birthOrigin.rotation;
			openingLayerCached = true;
		}
	}

	private void PimpleOpeningSync()
	{
		if (!openingLayerCached)
		{
			PimpleOpeningCache();
		}
		if (openingLayerCached && (bool)pimpleOpeningLayer && (bool)birthOrigin)
		{
			birthOrigin.SetPositionAndRotation(pimpleOpeningLayer.TransformPoint(openingLayerLocalPosition), pimpleOpeningLayer.rotation * openingLayerLocalRotation);
		}
	}

	private bool SetupValuesValid()
	{
		float[] array = new float[68]
		{
			startDelayMin, startDelayMax, cooldownMin, cooldownMax, coordinatorCheckTime, birthTimeMin, birthTimeMax, releaseVelocity, releaseUpVelocity, releaseTorque,
			releaseJerkTime, releaseRetryTime, releaseSyncTimeout, recoverTime, releaseLaunchTimeout, dudTimeMin, dudTimeMax, dudDelayMin, dudDelayMax, dudAudienceCheckTime,
			dudMotionAmount, dudImpactAmount, dudParticleSpread, birthCameraShakeStrength, birthCameraImpactStrength, birthCameraShakeTime, birthCameraImpactTime, dudCameraShakeStrength, dudCameraImpactStrength, dudCameraShakeTime,
			dudCameraImpactTime, cameraShakeDistanceMin, cameraShakeDistanceMax, dormantPulseAmount, dormantPulseSpeed, buildupPulseAmount, buildupInflateAmount, buildupSquashAmount, buildupVibrationAmount, buildupVibrationSpeed,
			buildupLayerTiltAngle, buildupLayerSlideAmount, squirtImpactTime, squirtImpactScaleAmount, squirtImpactRadialPinch, squirtImpactSpeed, buildupParticleRatePeak, buildupParticleSpreadStart, buildupParticleSpreadPeak, crawlVisibleFractionStart,
			crawlVisibleFractionPeak, crawlVisibleFractionRelease, crawlOpeningInset, crawlRootWiggleAngleStart, crawlRootWiggleAnglePeak, crawlBoneWiggleAngleStart, crawlBoneWiggleAnglePeak, crawlWiggleSpeedStart, crawlWiggleSpeedPeak, crawlPoseSpeedStart,
			crawlPoseSpeedPeak, crawlPoseAmountStart, crawlPoseAmountPeak, birthLoopPitchStart, birthLoopPitchPeak, birthLoopGainStart, birthLoopGainPeak, birthLoopFadeSpeed
		};
		for (int i = 0; i < array.Length; i++)
		{
			if (!Finite(array[i]))
			{
				return false;
			}
		}
		if (targetLarvaCount < 8 || startDelayMin < 0f || startDelayMax < 0f || cooldownMin < 0f || cooldownMax < 0f || coordinatorCheckTime <= 0f)
		{
			return false;
		}
		if (birthTimeMin < 2f || birthTimeMax > 4f || birthTimeMin > birthTimeMax)
		{
			return false;
		}
		if (dudTimeMin < 0.5f || dudTimeMax > 1f || dudTimeMin > dudTimeMax || dudDelayMin < 0f || dudDelayMax < dudDelayMin || !Mathf.Approximately(dudAudienceCheckTime, 3f) || dudMotionAmount < 0f || dudMotionAmount > 1f || dudImpactAmount < 0f || dudImpactAmount > 1f || dudParticleCount <= 0 || dudParticleSpread < 0f || dudParticleSpread > 90f)
		{
			return false;
		}
		if (birthCameraShakeStrength < 0f || birthCameraImpactStrength < 0f || birthCameraShakeTime <= 0f || birthCameraImpactTime <= 0f || dudCameraShakeStrength < 0f || dudCameraImpactStrength < 0f || dudCameraShakeTime <= 0f || dudCameraImpactTime <= 0f || cameraShakeDistanceMin < 0f || cameraShakeDistanceMax <= cameraShakeDistanceMin)
		{
			return false;
		}
		if (releaseVelocity < 0f || releaseUpVelocity < 0f || releaseTorque < 0f || releaseJerkTime <= 0f || releaseRetryTime <= 0f || releaseSyncTimeout < releaseJerkTime || releaseLaunchTimeout <= 0f || recoverTime <= 0f)
		{
			return false;
		}
		if (dormantPulseAmount < 0f || dormantPulseAmount > 0.5f || dormantPulseSpeed < 0f || buildupPulseAmount < 0f || buildupPulseAmount > 0.75f || buildupInflateAmount < 0f || buildupInflateAmount > 0.75f || buildupSquashAmount < 0f || buildupSquashAmount >= 1f)
		{
			return false;
		}
		if (buildupVibrationAmount < 0f || buildupVibrationAmount > 0.5f || buildupVibrationSpeed < 0f || buildupLayerTiltAngle < 0f || buildupLayerTiltAngle > 45f || buildupLayerSlideAmount < 0f)
		{
			return false;
		}
		if (squirtImpactTime <= 0f || squirtImpactTime > 2.5f || squirtImpactScaleAmount <= 0f || squirtImpactScaleAmount > 0.75f || squirtImpactRadialPinch < 0f || squirtImpactRadialPinch > 1f || squirtImpactSpeed <= 0f)
		{
			return false;
		}
		if (buildupParticleRatePeak < 0f || buildupParticleSpreadStart < 0f || buildupParticleSpreadPeak > 90f || buildupParticleSpreadStart > buildupParticleSpreadPeak)
		{
			return false;
		}
		if (crawlVisibleFractionStart < 0f || crawlVisibleFractionStart > crawlVisibleFractionPeak || crawlVisibleFractionPeak > crawlVisibleFractionRelease || crawlVisibleFractionRelease > 0.75f || crawlOpeningInset < 0f)
		{
			return false;
		}
		if (crawlRootWiggleAngleStart < 0f || crawlRootWiggleAngleStart > crawlRootWiggleAnglePeak || crawlBoneWiggleAngleStart < 0f || crawlBoneWiggleAngleStart > crawlBoneWiggleAnglePeak)
		{
			return false;
		}
		if (crawlWiggleSpeedStart < 0f || crawlWiggleSpeedStart > crawlWiggleSpeedPeak || crawlPoseSpeedStart <= 0f || crawlPoseSpeedStart > crawlPoseSpeedPeak || crawlPoseAmountStart < 0f || crawlPoseAmountStart > crawlPoseAmountPeak)
		{
			return false;
		}
		if (pimpleLayers == null || pimpleLayers.Length != 2 || !pimpleOpeningLayer || buildupParticles == null || buildupParticles.Count == 0 || !dudBurstParticles)
		{
			return false;
		}
		PimpleLayer pimpleLayer = null;
		PimpleLayer pimpleLayer2 = null;
		HashSet<Transform> hashSet = new HashSet<Transform>();
		bool flag = false;
		PimpleLayer[] array2 = pimpleLayers;
		foreach (PimpleLayer pimpleLayer3 in array2)
		{
			if (pimpleLayer3 == null || !pimpleLayer3.transform || !hashSet.Add(pimpleLayer3.transform))
			{
				return false;
			}
			if (!Finite(pimpleLayer3.firmness) || pimpleLayer3.firmness < 0.05f || pimpleLayer3.firmness > 1f || !Finite(pimpleLayer3.motionAmount) || pimpleLayer3.motionAmount < 0f || !Finite(pimpleLayer3.phaseOffset) || !Finite(pimpleLayer3.impactDelay) || pimpleLayer3.impactDelay < 0f || pimpleLayer3.impactDelay >= squirtImpactTime)
			{
				return false;
			}
			if (pimpleLayer3.transform == pimpleOpeningLayer)
			{
				flag = true;
				pimpleLayer = pimpleLayer3;
			}
			else if (pimpleLayer2 == null)
			{
				pimpleLayer2 = pimpleLayer3;
			}
		}
		if (pimpleLayer == null || pimpleLayer2 == null || pimpleLayer2.firmness >= pimpleLayer.firmness || pimpleLayer2.impactDelay <= pimpleLayer.impactDelay)
		{
			return false;
		}
		if (pimpleLayer.transform.parent != pimpleLayer2.transform || !crawlVisual || crawlVisual.transform.parent != pimpleLayer.transform || !birthOrigin || birthOrigin.parent != pimpleVisual)
		{
			return false;
		}
		if (!flag)
		{
			return false;
		}
		foreach (ParticleSystem buildupParticle in buildupParticles)
		{
			if (!buildupParticle || (bool)buildupParticle.GetComponent<EnemySlowMouthParticlePukeCollision>())
			{
				return false;
			}
		}
		if (!birthPuke || !birthOrigin || dudBurstParticles.transform.parent != birthOrigin)
		{
			return false;
		}
		if (dudBurstParticles.collision.enabled)
		{
			return false;
		}
		if ((bool)dudBurstParticles.GetComponent<EnemySlowMouthParticlePukeCollision>())
		{
			return false;
		}
		if (dudBurstParticles.main.simulationSpace != ParticleSystemSimulationSpace.World)
		{
			return false;
		}
		if (dudSquirtSound == null || (bool)dudSquirtSound.Source || dudSquirtSound.Sounds == null || dudSquirtSound.Sounds.Length == 0)
		{
			return false;
		}
		AudioClip[] sounds = dudSquirtSound.Sounds;
		for (int i = 0; i < sounds.Length; i++)
		{
			if (!sounds[i])
			{
				return false;
			}
		}
		if (!SoundLoopSourceReady(birthLoop))
		{
			return false;
		}
		if (!SoundLowPassReady(birthLoop) || !SoundLowPassReady(dudSquirtSound))
		{
			return false;
		}
		if (!SoundLowPassReady(birthPuke.soundPukeStart) || !SoundLowPassReady(birthPuke.soundPukeLoop) || !SoundLowPassReady(birthPuke.soundPukeEnd))
		{
			return false;
		}
		if (birthLoopPitchStart > 0f && birthLoopPitchPeak >= birthLoopPitchStart && birthLoopGainStart >= 0f && Mathf.Approximately(birthLoopGainPeak, 0.5f))
		{
			return birthLoopFadeSpeed >= 0f;
		}
		return false;
	}

	private static bool SoundLoopSourceReady(Sound _sound)
	{
		if (_sound == null || !_sound.Source || _sound.Type != AudioManager.AudioType.Default || !_sound.Source.outputAudioMixerGroup)
		{
			return false;
		}
		if (!Mathf.Approximately(_sound.Source.minDistance, 3f) || !Mathf.Approximately(_sound.Source.maxDistance, 15f) || _sound.Source.rolloffMode != AudioRolloffMode.Custom)
		{
			return false;
		}
		AnimationCurve customCurve = _sound.Source.GetCustomCurve(AudioSourceCurveType.CustomRolloff);
		if (customCurve == null || customCurve.length != 2 || !Mathf.Approximately(customCurve[0].time, 2f / 15f) || !Mathf.Approximately(customCurve[0].value, 1f) || !Mathf.Approximately(customCurve[1].time, 1f) || !Mathf.Approximately(customCurve[1].value, 0f))
		{
			return false;
		}
		AudioLowPassFilter component = _sound.Source.GetComponent<AudioLowPassFilter>();
		AnimationCurve animationCurve = (component ? component.customCutoffCurve : null);
		if (animationCurve != null && animationCurve.length == 1 && Mathf.Approximately(animationCurve[0].value, 5f / 22f))
		{
			return _sound.Source.GetComponent<AudioLowPassLogic>();
		}
		return false;
	}

	private static bool SoundLowPassReady(Sound _sound)
	{
		if (_sound == null)
		{
			return false;
		}
		if (!_sound.Source)
		{
			return true;
		}
		if ((bool)_sound.Source.GetComponent<AudioLowPassFilter>())
		{
			return _sound.Source.GetComponent<AudioLowPassLogic>();
		}
		return false;
	}

	private float BuildupDuration()
	{
		return Mathf.Max(0.05f, birthDuration);
	}

	private float DudBuildupDuration()
	{
		return Mathf.Max(0.05f, dudDuration);
	}

	private static bool Finite(float _value)
	{
		if (!float.IsNaN(_value))
		{
			return !float.IsInfinity(_value);
		}
		return false;
	}

	private static bool Finite(double _value)
	{
		if (!double.IsNaN(_value))
		{
			return !double.IsInfinity(_value);
		}
		return false;
	}

	private double StateClock()
	{
		if (!SemiFunc.IsMultiplayer())
		{
			return Time.timeAsDouble;
		}
		return PhotonNetwork.Time;
	}

	private float StateRemainingTime(float _duration)
	{
		if (!Finite(stateStartTime))
		{
			return 0f;
		}
		float num = Mathf.Max(0f, (float)(StateClock() - stateStartTime));
		return Mathf.Max(0f, _duration - num);
	}

	private float PimpleMotionPhaseAt(float _elapsed, float _duration, float _motionAmount)
	{
		_duration = Mathf.Max(0.05f, _duration);
		_elapsed = Mathf.Clamp(_elapsed, 0f, _duration);
		int num = 32;
		float num2 = _elapsed / (float)num;
		float num3 = 0f;
		float num4 = Mathf.Clamp01(_motionAmount);
		for (int i = 0; i < num; i++)
		{
			float num5 = Mathf.Clamp01(((float)i + 0.5f) * num2 / _duration);
			float num6 = Smooth((num4 < 0.999f) ? (Smooth(num5) * num4) : num5);
			float num7 = Mathf.Lerp(dormantPulseSpeed, buildupVibrationSpeed, num6 * num6);
			num3 += Mathf.Max(0f, num7) * num2;
		}
		return num3;
	}

	private static float Smooth(float _value)
	{
		_value = Mathf.Clamp01(_value);
		return _value * _value * (3f - 2f * _value);
	}

	private static float RandomRange(float _a, float _b)
	{
		if (!Finite(_a) || !Finite(_b))
		{
			return 0f;
		}
		return UnityEngine.Random.Range(Mathf.Min(_a, _b), Mathf.Max(_a, _b));
	}
}
