using System;
using System.Collections;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public class ItemGunRevolver : MonoBehaviourPunCallbacks
{
	public enum State
	{
		Ready = 0,
		Spinning = 1,
		Settling = 2,
		Recover = 3,
		Indexing = 4
	}

	private enum FlickState
	{
		Ready = 0,
		Sampling = 1,
		Driving = 2,
		Rearming = 3
	}

	internal State currentState;

	private bool stateStart = true;

	private float stateTimer;

	private double motionRemainder;

	private const double motionStep = 1.0 / 240.0;

	public Transform chamberPivot;

	public GameObject[] bullets = new GameObject[6];

	public Transform hammerPivot;

	[Range(1f, 15f)]
	public float alignmentTolerance = 5f;

	public float indexTime = 0.065f;

	public float recoverTime = 0.035f;

	public float settleTime = 0.055f;

	[Range(0f, 0.9f)]
	public float catchStrength = 0.65f;

	public ParticleSystem muzzleSparks;

	public ParticleSystem chamberSparks;

	public Sound soundShootLayer = new Sound
	{
		Sounds = Array.Empty<AudioClip>()
	};

	public Sound soundChamberClick = new Sound();

	public Sound soundRicochet = new Sound();

	public float angularAccelerationThreshold = 240f;

	public float angularJerkThreshold = 8000f;

	public float flickAngularSpeed = 10f;

	public float flickAngle = 18f;

	public float angularRattleStrength = 3f;

	public float spinDrag = 600f;

	public float spinSpeedMax = 3300f;

	public float settlingSpeed = 90f;

	private ItemGun itemGun;

	private ItemBattery itemBattery;

	private ItemEquippable itemEquippable;

	private PhysGrabObject physGrabObject;

	private Rigidbody body;

	private Quaternion chamberRotation;

	private Quaternion hammerRotation;

	private Vector3 previousAngularVelocity;

	private Vector3 previousAngularAcceleration;

	private Vector3 previousPosition;

	private Quaternion previousRotation;

	private float rattleSuppressTimer;

	private double shootCooldownTimer;

	private float pendingTriggerTimer;

	private FlickState flickState = FlickState.Rearming;

	private float flickTimer;

	private Quaternion flickStartRotation;

	private Vector3 flickStartAngularVelocity;

	private float flickAngularPeak;

	private Vector3 flickAxis;

	private float flickAngularTravel;

	private float networkTimer;

	private bool networkDirty;

	private int loadedChambers;

	private int previousBatteryRounds = -1;

	private float chamberAngle;

	private float chamberSpeed;

	private float indexStartAngle;

	private float indexTargetAngle;

	private float triggerTimer;

	private const int chamberCount = 6;

	private const float chamberStep = 60f;

	private void Awake()
	{
		itemGun = GetComponent<ItemGun>();
		itemBattery = GetComponent<ItemBattery>();
		itemEquippable = GetComponent<ItemEquippable>();
		physGrabObject = GetComponent<PhysGrabObject>();
		body = GetComponent<Rigidbody>();
		chamberRotation = chamberPivot.localRotation;
		hammerRotation = hammerPivot.localRotation;
	}

	public override void OnEnable()
	{
		base.OnEnable();
		RattleReset();
		StartCoroutine(SnapshotRequest());
	}

	public override void OnDisable()
	{
		base.OnDisable();
		StopAllCoroutines();
		chamberSpeed = 0f;
		triggerTimer = 0f;
		shootCooldownTimer = 0.0;
		pendingTriggerTimer = 0f;
		currentState = State.Ready;
		stateStart = true;
		motionRemainder = 0.0;
		networkDirty = true;
		if ((bool)hammerPivot)
		{
			hammerPivot.localRotation = hammerRotation;
		}
		if ((bool)muzzleSparks)
		{
			muzzleSparks.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		}
		if ((bool)chamberSparks)
		{
			chamberSparks.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		}
	}

	private void Update()
	{
		BatteryUpdate();
		MotionUpdate(Time.deltaTime);
		PendingTriggerUpdate();
		VisualUpdate();
		NetworkUpdate();
		if (shootCooldownTimer > 0.0)
		{
			shootCooldownTimer = Math.Max(0.0, shootCooldownTimer - (double)Time.deltaTime);
		}
	}

	private void FixedUpdate()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			rattleSuppressTimer = Mathf.Max(0f, rattleSuppressTimer - Time.fixedDeltaTime);
		}
		else
		{
			RattleUpdate();
		}
	}

	public override void OnMasterClientSwitched(Player newMasterClient)
	{
		float num = rattleSuppressTimer;
		RattleReset();
		rattleSuppressTimer = Mathf.Max(rattleSuppressTimer, num);
		networkTimer = 0f;
		networkDirty = true;
		StopAllCoroutines();
		StartCoroutine(SnapshotRequest());
	}

	private void StateReady()
	{
		if (stateStart)
		{
			stateStart = false;
			chamberSpeed = 0f;
		}
	}

	private void StateSpinning(float time, bool playSound)
	{
		stateStart = false;
		SpinUpdate(time, playSound);
		if (Mathf.Abs(chamberSpeed) <= settlingSpeed)
		{
			SettleStart();
		}
	}

	private void StateSettling(float time, bool playSound)
	{
		stateStart = false;
		ChamberIndexUpdate(SettleDuration(), time, playSound);
	}

	private void StateRecover(float time)
	{
		if (stateStart)
		{
			stateStart = false;
		}
		if (stateTimer <= 0f)
		{
			IndexStart();
		}
		else
		{
			stateTimer = Mathf.Max(0f, stateTimer - time);
		}
	}

	private void StateIndexing(float time, bool playSound)
	{
		stateStart = false;
		ChamberIndexUpdate(indexTime, time, playSound);
	}

	private void StateMachine(float time, bool playSound = true)
	{
		switch (currentState)
		{
		case State.Ready:
			StateReady();
			break;
		case State.Spinning:
			StateSpinning(time, playSound);
			break;
		case State.Settling:
			StateSettling(time, playSound);
			break;
		case State.Recover:
			StateRecover(time);
			break;
		case State.Indexing:
			StateIndexing(time, playSound);
			break;
		}
	}

	private void StateSet(State state)
	{
		if (currentState != state)
		{
			currentState = state;
			stateStart = true;
		}
	}

	private void MotionUpdate(float time, bool playSound = true)
	{
		motionRemainder += Mathf.Clamp(time, 0f, 10f);
		while (motionRemainder + 1E-07 >= 1.0 / 240.0)
		{
			motionRemainder = Math.Max(0.0, motionRemainder - 1.0 / 240.0);
			StateMachine(0.004166667f, playSound);
			if (currentState == State.Ready)
			{
				motionRemainder = 0.0;
				break;
			}
		}
	}

	internal bool TriggerPull()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return true;
		}
		if (itemEquippable.isEquipped || body.isKinematic || physGrabObject.dead)
		{
			return true;
		}
		if (currentState == State.Recover || currentState == State.Indexing)
		{
			return true;
		}
		if (shootCooldownTimer > 0.0)
		{
			return true;
		}
		if (currentState == State.Settling)
		{
			pendingTriggerTimer = SettleDuration() + 0.05f;
			return true;
		}
		pendingTriggerTimer = 0f;
		BatteryUpdate();
		int num = ChamberGet();
		bool num2 = Mathf.Abs(Mathf.DeltaAngle(chamberAngle, Mathf.Round(chamberAngle / 60f) * 60f)) <= alignmentTolerance;
		bool flag = (loadedChambers & (1 << num)) != 0;
		bool flag2 = (num2 & flag) && Mathf.Abs(chamberSpeed) <= settlingSpeed && itemBattery.batteryLifeInt > 0;
		chamberSpeed = 0f;
		rattleSuppressTimer = recoverTime + indexTime;
		FlickRearm();
		shootCooldownTimer = Mathf.Max(recoverTime + indexTime, itemGun.shootCooldown);
		stateTimer = recoverTime;
		motionRemainder = 0.0;
		StateSet(State.Recover);
		if (flag2 && !SemiFunc.RunIsShop() && !RoundDirector.instance.debugInfiniteBattery)
		{
			loadedChambers &= ~(1 << num);
		}
		if (SemiFunc.IsMultiplayer())
		{
			base.photonView.RPC("TriggerRPC", RpcTarget.All, flag2, loadedChambers, chamberAngle);
		}
		else
		{
			TriggerRPC(flag2, loadedChambers, chamberAngle);
		}
		if (flag2)
		{
			previousBatteryRounds = Mathf.Clamp(itemBattery.batteryLifeInt, 0, 6);
		}
		return true;
	}

	private void PendingTriggerUpdate()
	{
		if (!(pendingTriggerTimer <= 0f))
		{
			if (currentState == State.Ready)
			{
				pendingTriggerTimer = 0f;
				TriggerPull();
			}
			else
			{
				pendingTriggerTimer = Mathf.Max(0f, pendingTriggerTimer - Time.deltaTime);
			}
		}
	}

	private void IndexStart()
	{
		indexStartAngle = chamberAngle;
		indexTargetAngle = (Mathf.Round(chamberAngle / 60f) + 1f) * 60f;
		stateTimer = indexTime;
		StateSet(State.Indexing);
	}

	private void SettleStart()
	{
		indexStartAngle = chamberAngle;
		indexTargetAngle = Mathf.Round(chamberAngle / 60f) * 60f;
		chamberSpeed = 0f;
		stateTimer = SettleDuration();
		StateSet(State.Settling);
	}

	private float SettleDuration()
	{
		return Mathf.Max(0.01f, settleTime);
	}

	private void ChamberIndexUpdate(float duration, float time, bool playSound)
	{
		if (!(stateTimer < 0f))
		{
			float t = 1f - stateTimer / Mathf.Max(0.01f, duration);
			ChamberMove(Mathf.Lerp(indexStartAngle, indexTargetAngle, Mathf.SmoothStep(0f, 1f, t)), playSound);
			if (stateTimer <= 0f)
			{
				stateTimer = -1f;
				StateSet(State.Ready);
			}
			else
			{
				stateTimer = Mathf.Max(0f, stateTimer - time);
			}
		}
	}

	private void SpinUpdate(float time, bool playSound = true)
	{
		float num = Mathf.Min(time, 0.5f);
		while (num > 0f && chamberSpeed != 0f)
		{
			float num2 = Mathf.Min(num, 0.004166667f);
			float num3 = Mathf.MoveTowards(chamberSpeed, 0f, Mathf.Max(1f, spinDrag) * num2);
			float num4 = Mathf.Abs(Mathf.DeltaAngle(chamberAngle, Mathf.Round(chamberAngle / 60f) * 60f));
			float num5 = 1f - catchStrength * Mathf.Exp((0f - num4) * num4 / 12.5f) * Mathf.Lerp(1f, 0.05f, Mathf.Abs(chamberSpeed) / 900f);
			ChamberMove(chamberAngle + (chamberSpeed + num3) * 0.5f * num2 * num5, playSound);
			chamberSpeed = num3;
			num -= num2;
		}
	}

	private void ChamberMove(float angle, bool playSound = true)
	{
		float num = Mathf.DeltaAngle(chamberAngle, angle);
		float num2 = chamberAngle + num;
		int num3 = Mathf.FloorToInt((num2 + 0.001f) / 60f) - Mathf.FloorToInt((chamberAngle + 0.001f) / 60f);
		if (num < 0f)
		{
			num3 = Mathf.CeilToInt((chamberAngle - 0.001f) / 60f) - Mathf.CeilToInt((num2 - 0.001f) / 60f);
		}
		chamberAngle = Mathf.Repeat(angle, 360f);
		if ((num3 > 0) & playSound)
		{
			ChamberClick();
		}
	}

	internal void ShootRicochet(Vector3 startPosition, Vector3 endPosition)
	{
		Vector3 position = startPosition;
		Camera camera = SemiFunc.MainCamera();
		Vector3 vector = endPosition - startPosition;
		float sqrMagnitude = vector.sqrMagnitude;
		if ((bool)camera && sqrMagnitude > 1E-06f)
		{
			float num = Mathf.Clamp01(Vector3.Dot(camera.transform.position - startPosition, vector) / sqrMagnitude);
			position += vector * num;
		}
		soundRicochet.Play(position);
	}

	private void ChamberClick()
	{
		soundChamberClick.Play(chamberPivot);
	}

	private int ChamberGet()
	{
		int num = Mathf.RoundToInt(chamberAngle / 60f) % 6;
		return (6 - num) % 6;
	}

	private void BatteryUpdate()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		int num = Mathf.Clamp(itemBattery.batteryLifeInt, 0, 6);
		if (num == previousBatteryRounds)
		{
			return;
		}
		int num2 = 0;
		for (int i = 0; i < 6; i++)
		{
			if ((loadedChambers & (1 << i)) != 0)
			{
				num2++;
			}
		}
		for (int j = 0; j < 6; j++)
		{
			if (num2 == num)
			{
				break;
			}
			int num3 = 1 << (ChamberGet() + j) % 6;
			if (num2 < num && (loadedChambers & num3) == 0)
			{
				loadedChambers |= num3;
				num2++;
			}
			else if (num2 > num && (loadedChambers & num3) != 0)
			{
				loadedChambers &= ~num3;
				num2--;
			}
		}
		previousBatteryRounds = num;
		networkDirty = true;
	}

	private void RattleReset()
	{
		previousAngularVelocity = body.angularVelocity;
		previousAngularAcceleration = Vector3.zero;
		previousPosition = body.position;
		previousRotation = body.rotation;
		rattleSuppressTimer = 0.25f;
		FlickRearm();
	}

	private void RattleUpdate()
	{
		Vector3 vector = body.angularVelocity - previousAngularVelocity;
		Vector3 vector2 = vector / Time.fixedDeltaTime;
		Vector3 angularJerk = (vector2 - previousAngularAcceleration) / Time.fixedDeltaTime;
		previousAngularAcceleration = vector2;
		float num = Vector3.Distance(body.position, previousPosition);
		if (flickState == FlickState.Ready)
		{
			flickStartRotation = previousRotation;
			flickStartAngularVelocity = previousAngularVelocity;
		}
		previousAngularVelocity = body.angularVelocity;
		previousPosition = body.position;
		previousRotation = body.rotation;
		if (itemEquippable.isEquipped || body.isKinematic || physGrabObject.dead || num > 1f)
		{
			rattleSuppressTimer = 0.25f;
			FlickRearm();
			return;
		}
		if (rattleSuppressTimer > 0f)
		{
			rattleSuppressTimer = Mathf.Max(0f, rattleSuppressTimer - Time.fixedDeltaTime);
			FlickRearm();
			return;
		}
		switch (flickState)
		{
		case FlickState.Ready:
			FlickStart(vector2, angularJerk);
			break;
		case FlickState.Sampling:
			FlickSample();
			break;
		case FlickState.Driving:
			FlickDrive();
			break;
		case FlickState.Rearming:
			FlickRearmUpdate(vector);
			break;
		}
	}

	internal void RecoilSuppress()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			rattleSuppressTimer = Mathf.Max(rattleSuppressTimer, itemGun.shootCooldown + 0.2f);
			FlickRearm();
		}
	}

	private void FlickStart(Vector3 angularAcceleration, Vector3 angularJerk)
	{
		float magnitude = angularAcceleration.magnitude;
		if (!(magnitude <= angularAccelerationThreshold) && !(Vector3.Dot(angularAcceleration, body.angularVelocity) <= 0f) && !(Vector3.Dot(angularJerk, angularAcceleration) <= angularJerkThreshold * magnitude))
		{
			flickState = FlickState.Sampling;
			flickTimer = 0.06f;
			flickAngularPeak = 0f;
			flickAngularTravel = 0f;
			Vector3 lhs = Quaternion.Inverse(flickStartRotation) * (body.angularVelocity - flickStartAngularVelocity);
			flickAxis = Vector3.back;
			if (Mathf.Abs(lhs.x) * 0.7f > Mathf.Abs(Vector3.Dot(lhs, flickAxis)))
			{
				flickAxis = Vector3.right * 0.7f;
			}
			if (Mathf.Abs(lhs.y) * 0.7f > Mathf.Abs(Vector3.Dot(lhs, flickAxis)))
			{
				flickAxis = Vector3.down * 0.7f;
			}
			FlickSample();
		}
	}

	private void FlickSample()
	{
		if (flickTimer <= 0f)
		{
			FlickRearm();
			return;
		}
		float num = FlickAngularGet();
		if (flickAngularPeak != 0f && num * flickAngularPeak <= 0f)
		{
			FlickRearm();
			return;
		}
		flickAngularTravel += num * 57.29578f * Time.fixedDeltaTime;
		if (Mathf.Abs(num) > Mathf.Abs(flickAngularPeak))
		{
			flickAngularPeak = num;
		}
		if (Mathf.Abs(num) >= flickAngularSpeed && Mathf.Abs(flickAngularTravel) >= flickAngle)
		{
			FlickSpin(flickAngularPeak * 57.29578f * angularRattleStrength);
			flickState = FlickState.Driving;
		}
		else
		{
			flickTimer = Mathf.Max(0f, flickTimer - Time.fixedDeltaTime);
		}
	}

	private void FlickDrive()
	{
		if (flickTimer <= 0f)
		{
			FlickRearm();
			return;
		}
		float num = FlickAngularGet();
		if (Mathf.Sign(num) == Mathf.Sign(flickAngularPeak) && Mathf.Abs(num) > Mathf.Abs(flickAngularPeak))
		{
			FlickSpin((num - flickAngularPeak) * 57.29578f * angularRattleStrength);
			flickAngularPeak = num;
		}
		flickTimer = Mathf.Max(0f, flickTimer - Time.fixedDeltaTime);
	}

	private float FlickAngularGet()
	{
		return Vector3.Dot(Quaternion.Inverse(flickStartRotation) * (body.angularVelocity - flickStartAngularVelocity), flickAxis);
	}

	private void FlickSpin(float impulse)
	{
		chamberSpeed = Mathf.Clamp(chamberSpeed + impulse, 0f - spinSpeedMax, spinSpeedMax);
		StateSet(State.Spinning);
		networkDirty = true;
	}

	private void FlickRearm()
	{
		flickState = FlickState.Rearming;
		flickTimer = 0.12f;
	}

	private void FlickRearmUpdate(Vector3 angularChange)
	{
		if (angularChange.magnitude > angularAccelerationThreshold * Time.fixedDeltaTime * 0.25f || body.angularVelocity.magnitude > flickAngularSpeed)
		{
			flickTimer = 0.12f;
		}
		else if (flickTimer <= 0f)
		{
			flickState = FlickState.Ready;
		}
		else
		{
			flickTimer = Mathf.Max(0f, flickTimer - Time.fixedDeltaTime);
		}
	}

	internal void ShootEffects()
	{
		soundShootLayer.Play(itemGun.gunMuzzle);
		TriggerVisual();
		SparksPlay(muzzleSparks);
		SparksPlay(chamberSparks);
	}

	private void SparksPlay(ParticleSystem particles)
	{
		if ((bool)particles)
		{
			particles.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
			particles.Play(withChildren: true);
		}
	}

	internal void TriggerVisual()
	{
		triggerTimer = 0.075f;
	}

	private void VisualUpdate()
	{
		chamberPivot.localRotation = chamberRotation * Quaternion.AngleAxis(chamberAngle, Vector3.forward);
		for (int i = 0; i < 6; i++)
		{
			bool flag = (loadedChambers & (1 << i)) != 0;
			if (bullets[i].activeSelf != flag)
			{
				bullets[i].SetActive(flag);
			}
		}
		float x = 0f;
		if (triggerTimer > 0f)
		{
			x = Mathf.Sin(triggerTimer / 0.075f * MathF.PI) * -32f;
			triggerTimer = Mathf.Max(0f, triggerTimer - Time.deltaTime);
		}
		hammerPivot.localRotation = hammerRotation * Quaternion.Euler(x, 0f, 0f);
	}

	private void NetworkUpdate()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (networkTimer > 0f)
		{
			networkTimer = Mathf.Max(0f, networkTimer - Time.deltaTime);
		}
		else if (networkDirty)
		{
			networkDirty = false;
			networkTimer = 0.1f;
			if (SemiFunc.IsMultiplayer())
			{
				SnapshotSend(RpcTarget.Others);
			}
		}
	}

	private IEnumerator SnapshotRequest()
	{
		yield return null;
		if (SemiFunc.IsMultiplayer() && !SemiFunc.IsMasterClientOrSingleplayer())
		{
			while (PhotonNetwork.InRoom && base.photonView.ViewID == 0)
			{
				yield return null;
			}
			if (PhotonNetwork.InRoom)
			{
				base.photonView.RPC("SnapshotRequestRPC", RpcTarget.MasterClient);
			}
		}
	}

	private void SnapshotSend(RpcTarget target)
	{
		base.photonView.RPC("ChamberRPC", target, (int)currentState, chamberAngle, chamberSpeed, indexStartAngle, indexTargetAngle, stateTimer, (float)motionRemainder, loadedChambers, (float)shootCooldownTimer, rattleSuppressTimer, itemBattery.batteryLife, itemBattery.isCharging);
	}

	private float PacketAge(PhotonMessageInfo info)
	{
		if (!SemiFunc.IsMultiplayer())
		{
			return 0f;
		}
		return Mathf.Clamp((float)(PhotonNetwork.ServerTimestamp - info.SentServerTimestamp) * 0.001f, 0f, 10f);
	}

	private int RoundsCount(int rounds)
	{
		int num = 0;
		for (int i = 0; i < 6; i++)
		{
			if ((rounds & (1 << i)) != 0)
			{
				num++;
			}
		}
		return num;
	}

	[PunRPC]
	private void SnapshotRequestRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && PhotonNetwork.InRoom && _info.Sender != null && PhotonNetwork.CurrentRoom.GetPlayer(_info.Sender.ActorNumber) == _info.Sender)
		{
			networkDirty = true;
		}
	}

	[PunRPC]
	private void ChamberRPC(int state, float angle, float speed, float startAngle, float targetAngle, float timer, float remainder, int rounds, float cooldown, float suppression, float charge, bool charging, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && state >= 0 && state <= 4 && rounds >= 0 && rounds < 64 && float.IsFinite(angle) && float.IsFinite(speed) && float.IsFinite(startAngle) && float.IsFinite(targetAngle) && float.IsFinite(timer) && float.IsFinite(remainder) && float.IsFinite(cooldown) && float.IsFinite(suppression) && float.IsFinite(charge))
		{
			currentState = (State)state;
			stateStart = true;
			chamberAngle = angle;
			chamberSpeed = speed;
			indexStartAngle = startAngle;
			indexTargetAngle = targetAngle;
			stateTimer = timer;
			motionRemainder = Mathf.Clamp(remainder, 0f, 0.004166667f);
			loadedChambers = rounds;
			previousBatteryRounds = RoundsCount(rounds);
			itemBattery.NetworkSnapshotApply(previousBatteryRounds, charge, charging);
			float num = PacketAge(_info);
			shootCooldownTimer = Mathf.Max(0f, cooldown - num);
			rattleSuppressTimer = Mathf.Max(0f, suppression - num);
			MotionUpdate(num, playSound: false);
			VisualUpdate();
		}
	}

	[PunRPC]
	private void TriggerRPC(bool fired, int rounds, float angle, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info) || rounds < 0 || rounds >= 64 || !float.IsFinite(angle))
		{
			return;
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			loadedChambers = rounds;
			previousBatteryRounds = RoundsCount(rounds);
			chamberAngle = angle;
			chamberSpeed = 0f;
			motionRemainder = 0.0;
			stateTimer = recoverTime;
			StateSet(State.Recover);
			float num = PacketAge(_info);
			shootCooldownTimer = Mathf.Max(0f, Mathf.Max(recoverTime + indexTime, itemGun.shootCooldown) - num);
			float num2 = recoverTime + indexTime;
			if (fired)
			{
				num2 = Mathf.Max(num2, itemGun.shootCooldown + 0.2f);
			}
			rattleSuppressTimer = Mathf.Max(0f, num2 - num);
			MotionUpdate(num, playSound: false);
		}
		if (fired)
		{
			itemGun.ShootRPC(_info);
		}
		else
		{
			itemGun.RevolverClick();
			TriggerVisual();
		}
		VisualUpdate();
	}
}
