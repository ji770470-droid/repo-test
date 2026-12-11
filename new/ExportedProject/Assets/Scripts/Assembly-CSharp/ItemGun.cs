using Photon.Pun;
using UnityEngine;
using UnityEngine.Events;

public class ItemGun : MonoBehaviour
{
	public enum State
	{
		Idle = 0,
		OutOfAmmo = 1,
		Buildup = 2,
		Shooting = 3,
		Reloading = 4
	}

	private PhysGrabObject physGrabObject;

	private ItemToggle itemToggle;

	private ItemGunRevolver itemGunRevolver;

	public bool hasOneShot = true;

	public float shootTime = 1f;

	public bool hasBuildUp;

	public float buildUpTime = 1f;

	public int numberOfBullets = 1;

	[Range(0f, 65f)]
	public float gunRandomSpread;

	public float gunRange = 50f;

	public float distanceKeep = 0.8f;

	public float gunRecoilForce = 1f;

	public float cameraShakeMultiplier = 1f;

	public float cameraImpactMultiplier = 1f;

	public float torqueMultiplier = 1f;

	public float grabStrengthMultiplier = 1f;

	public float shootCooldown = 1f;

	public float batteryDrain = 0.1f;

	public bool batteryDrainFullBar;

	public int batteryDrainFullBars = 1;

	[Range(0f, 100f)]
	public float misfirePercentageChange = 50f;

	public AnimationCurve shootLineWidthCurve;

	public float grabVerticalOffset = -0.2f;

	public float aimVerticalOffset = -5f;

	public float investigateRadius = 20f;

	private float investigateCooldown;

	public Transform gunMuzzle;

	public GameObject bulletPrefab;

	public GameObject muzzleFlashPrefab;

	public Transform gunTrigger;

	internal HurtCollider hurtCollider;

	public Sound soundShoot;

	public Sound soundShootGlobal;

	public Sound soundNoAmmoClick;

	public Sound soundHit;

	private readonly RaycastHit[] aimHits = new RaycastHit[16];

	private Vector3 aimCorrection;

	private ItemBattery itemBattery;

	private PhotonView photonView;

	private PhysGrabObjectImpactDetector impactDetector;

	private bool prevToggleState;

	private AnimationCurve triggerAnimationCurve;

	private float triggerAnimationEval;

	private bool triggerAnimationActive;

	public UnityEvent onStateIdleStart;

	public UnityEvent onStateIdleUpdate;

	public UnityEvent onStateIdleFixedUpdate;

	[Space(20f)]
	public UnityEvent onStateOutOfAmmoStart;

	public UnityEvent onStateOutOfAmmoUpdate;

	public UnityEvent onStateOutOfAmmoFixedUpdate;

	[Space(20f)]
	public UnityEvent onStateBuildupStart;

	public UnityEvent onStateBuildupUpdate;

	public UnityEvent onStateBuildupFixedUpdate;

	[Space(20f)]
	public UnityEvent onStateShootingStart;

	public UnityEvent onStateShootingUpdate;

	public UnityEvent onStateShootingFixedUpdate;

	[Space(20f)]
	public UnityEvent onStateReloadingStart;

	public UnityEvent onStateReloadingUpdate;

	public UnityEvent onStateReloadingFixedUpdate;

	private bool hasIdleUpdate = true;

	private bool hasIdleFixedUpdate = true;

	private bool hasOutOfAmmoUpdate = true;

	private bool hasOutOfAmmoFixedUpdate = true;

	private bool hasBuildupUpdate = true;

	private bool hasBuildupFixedUpdate = true;

	private bool hasShootingUpdate = true;

	private bool hasShootingFixedUpdate = true;

	private bool hasReloadingUpdate = true;

	private bool hasReloadingFixedUpdate = true;

	private RoomVolumeCheck roomVolumeCheck;

	internal float stateTimer;

	internal float stateTimeMax;

	internal State stateCurrent;

	private State statePrev;

	private bool stateStart;

	private ItemEquippable itemEquippable;

	private void Awake()
	{
		itemGunRevolver = GetComponent<ItemGunRevolver>();
		roomVolumeCheck = GetComponent<RoomVolumeCheck>();
		itemEquippable = GetComponent<ItemEquippable>();
		physGrabObject = GetComponent<PhysGrabObject>();
		itemToggle = GetComponent<ItemToggle>();
		itemBattery = GetComponent<ItemBattery>();
		photonView = GetComponent<PhotonView>();
		impactDetector = GetComponent<PhysGrabObjectImpactDetector>();
	}

	private void Start()
	{
		triggerAnimationCurve = AssetManager.instance.animationCurveClickInOut;
		if (onStateIdleUpdate == null)
		{
			hasIdleUpdate = false;
		}
		if (onStateIdleFixedUpdate == null)
		{
			hasIdleFixedUpdate = false;
		}
		if (onStateOutOfAmmoUpdate == null)
		{
			hasOutOfAmmoUpdate = false;
		}
		if (onStateOutOfAmmoFixedUpdate == null)
		{
			hasOutOfAmmoFixedUpdate = false;
		}
		if (onStateBuildupUpdate == null)
		{
			hasBuildupUpdate = false;
		}
		if (onStateBuildupFixedUpdate == null)
		{
			hasBuildupFixedUpdate = false;
		}
		if (onStateShootingUpdate == null)
		{
			hasShootingUpdate = false;
		}
		if (onStateShootingFixedUpdate == null)
		{
			hasShootingFixedUpdate = false;
		}
		if (onStateReloadingUpdate == null)
		{
			hasReloadingUpdate = false;
		}
		if (onStateReloadingFixedUpdate == null)
		{
			hasReloadingFixedUpdate = false;
		}
	}

	private void FixedUpdate()
	{
		StateMachine(_fixedUpdate: true);
		AimTargetUpdate();
	}

	private void Update()
	{
		StateMachine(_fixedUpdate: false);
		if (physGrabObject.grabbed)
		{
			if (physGrabObject.grabbedLocal)
			{
				PhysGrabber.instance.OverrideGrabDistance(distanceKeep);
			}
			foreach (PhysGrabber item in physGrabObject.playerGrabbing)
			{
				item.OverrideDisableGrabLookAt(0.2f);
			}
		}
		if (triggerAnimationActive)
		{
			float num = 45f;
			triggerAnimationEval += Time.deltaTime * 4f;
			gunTrigger.localRotation = Quaternion.Euler(num * triggerAnimationCurve.Evaluate(triggerAnimationEval), 0f, 0f);
			if (triggerAnimationEval >= 1f)
			{
				gunTrigger.localRotation = Quaternion.Euler(0f, 0f, 0f);
				triggerAnimationActive = false;
				triggerAnimationEval = 1f;
			}
		}
		UpdateMaster();
	}

	private void UpdateMaster()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || physGrabObject.playerGrabbing.Count <= 0)
		{
			return;
		}
		Quaternion turnX = Quaternion.Euler(aimVerticalOffset, 0f, 0f);
		Quaternion turnY = Quaternion.Euler(0f, 0f, 0f);
		Quaternion identity = Quaternion.identity;
		bool flag = false;
		bool flag2 = true;
		foreach (PhysGrabber item in physGrabObject.playerGrabbing)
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
		if (!flag && (stateCurrent == State.OutOfAmmo || !gunMuzzle))
		{
			physGrabObject.TurnXYZ(turnX, turnY, identity);
		}
		float pos = grabVerticalOffset;
		physGrabObject.OverrideGrabVerticalPosition(pos);
		if (!flag)
		{
			if (stateCurrent == State.OutOfAmmo)
			{
				physGrabObject.OverrideTorqueStrength(0.01f);
				physGrabObject.OverrideExtraTorqueStrengthDisable();
				physGrabObject.OverrideExtraGrabStrengthDisable();
			}
			else if (physGrabObject.grabbed)
			{
				physGrabObject.OverrideTorqueStrength(12f);
				physGrabObject.OverrideAngularDrag(20f);
			}
		}
		if (flag)
		{
			physGrabObject.OverrideTorqueStrength(2f);
			physGrabObject.OverrideAngularDrag(20f);
		}
	}

	private void AimTargetReset()
	{
		aimCorrection = Vector3.zero;
	}

	private void OnDisable()
	{
		AimTargetReset();
	}

	private void AimTargetUpdate()
	{
		aimCorrection = Vector3.zero;
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !physGrabObject || !gunMuzzle || !physGrabObject.rb || physGrabObject.rb.isKinematic || physGrabObject.dead || physGrabObject.playerGrabbing.Count == 0 || stateCurrent == State.OutOfAmmo)
		{
			AimTargetReset();
			return;
		}
		foreach (PhysGrabber item in physGrabObject.playerGrabbing)
		{
			if (!item || item.isRotating)
			{
				AimTargetReset();
				return;
			}
		}
		bool flag = physGrabObject.playerGrabbing.Count == 1;
		Rigidbody rb = physGrabObject.rb;
		Quaternion muzzleRotation = Quaternion.Inverse(base.transform.rotation) * gunMuzzle.rotation;
		Vector3 muzzleOffset = Vector3.Scale(base.transform.InverseTransformPoint(gunMuzzle.position), base.transform.lossyScale);
		foreach (PhysGrabber item2 in physGrabObject.playerGrabbing)
		{
			if (!item2.playerAvatar || item2.playerAvatar.isDisabled || item2.playerAvatar.deadSet || !item2.playerAvatar.localCamera || item2.physGrabForcesDisabledTimer > 0f)
			{
				AimTargetReset();
				continue;
			}
			Transform overrideTransform = item2.playerAvatar.localCamera.GetOverrideTransform();
			Vector3 direction = item2.physGrabPointPullerPosition - overrideTransform.position;
			if (direction.sqrMagnitude < 0.0001f)
			{
				direction = overrideTransform.forward;
			}
			direction.Normalize();
			Vector3 aimPosition = AimPositionGet(item2, overrideTransform.position, direction, rb.position, muzzleOffset.magnitude);
			Quaternion quaternion = AimRotationGet(rb.position, aimPosition, overrideTransform.up, muzzleOffset, muzzleRotation);
			if (flag)
			{
				quaternion = AimGravityRotationGet(item2, quaternion);
			}
			Quaternion quaternion2 = Quaternion.Inverse(item2.GamepadMeleeRotationGet() * item2.physRotation) * Quaternion.Inverse(overrideTransform.rotation) * quaternion;
			item2.cameraRelativeGrabbedForward = quaternion2 * Vector3.forward;
			item2.cameraRelativeGrabbedUp = quaternion2 * Vector3.up;
		}
	}

	private Quaternion AimRotationGet(Vector3 bodyPosition, Vector3 aimPosition, Vector3 up, Vector3 muzzleOffset, Quaternion muzzleRotation)
	{
		Quaternion quaternion = Quaternion.Inverse(muzzleRotation);
		Vector3 vector = quaternion * muzzleOffset;
		Vector3 forward = aimPosition - bodyPosition;
		float z = Mathf.Sqrt(Mathf.Max(0.0001f, forward.sqrMagnitude - vector.x * vector.x - vector.y * vector.y));
		Vector3 fromDirection = new Vector3(vector.x, vector.y, z);
		return Quaternion.LookRotation(forward, up) * Quaternion.FromToRotation(fromDirection, Vector3.forward) * quaternion;
	}

	private Vector3 AimPositionGet(PhysGrabber player, Vector3 origin, Vector3 direction, Vector3 bodyPosition, float muzzleDistance)
	{
		float num = Mathf.Max(gunRange, 1f);
		int layerMask = (int)SemiFunc.LayerMaskGetVisionObstruct() | LayerMask.GetMask("Enemy");
		RaycastHit[] array = aimHits;
		int num2 = Physics.RaycastNonAlloc(origin, direction, array, num, layerMask, QueryTriggerInteraction.Ignore);
		if (num2 == array.Length)
		{
			array = Physics.RaycastAll(origin, direction, num, layerMask, QueryTriggerInteraction.Ignore);
			num2 = array.Length;
		}
		for (int i = 0; i < num2; i++)
		{
			RaycastHit raycastHit = array[i];
			if (!(raycastHit.rigidbody == physGrabObject.rb) && !raycastHit.transform.IsChildOf(base.transform) && !raycastHit.transform.IsChildOf(player.playerAvatar.transform) && raycastHit.distance < num)
			{
				num = raycastHit.distance;
			}
		}
		float num3 = Vector3.Dot(bodyPosition - origin, direction) + muzzleDistance;
		return origin + direction * Mathf.Max(num, num3 + 0.5f);
	}

	private Quaternion AimGravityRotationGet(PhysGrabber player, Quaternion rotation)
	{
		Rigidbody rb = physGrabObject.rb;
		if (!rb.useGravity || !player.physGrabPoint)
		{
			return rotation;
		}
		Vector3 vector = Quaternion.Inverse(rb.rotation) * (player.physGrabPoint.position - rb.worldCenterOfMass);
		Vector3 vector2 = Vector3.Cross(rotation * vector, Physics.gravity * rb.mass);
		Quaternion quaternion = rotation * rb.inertiaTensorRotation;
		Vector3 vector3 = Quaternion.Inverse(quaternion) * vector2;
		Vector3 inertiaTensor = rb.inertiaTensor;
		Vector3 vector4 = quaternion * new Vector3((inertiaTensor.x > 0f) ? (vector3.x / inertiaTensor.x) : 0f, (inertiaTensor.y > 0f) ? (vector3.y / inertiaTensor.y) : 0f, (inertiaTensor.z > 0f) ? (vector3.z / inertiaTensor.z) : 0f);
		if (vector4.sqrMagnitude < 0.0001f)
		{
			return rotation;
		}
		Vector3 vector5 = vector4.normalized * 2f;
		for (int i = 0; i < 8; i++)
		{
			Vector3 vector6 = AimTorqueGet(player, rotation, vector5);
			Vector3 vector7 = vector4 - vector6;
			if (vector7.sqrMagnitude < 0.0001f)
			{
				break;
			}
			Vector3 lhs = (AimTorqueGet(player, rotation, vector5 + Vector3.right * 0.1f) - vector6) * 10f;
			Vector3 lhs2 = (AimTorqueGet(player, rotation, vector5 + Vector3.up * 0.1f) - vector6) * 10f;
			Vector3 rhs = (AimTorqueGet(player, rotation, vector5 + Vector3.forward * 0.1f) - vector6) * 10f;
			Vector3 rhs2 = Vector3.Cross(lhs2, rhs);
			float num = Vector3.Dot(lhs, rhs2);
			if (Mathf.Abs(num) < 0.0001f)
			{
				break;
			}
			Vector3 vector8 = new Vector3(Vector3.Dot(vector7, rhs2), Vector3.Dot(lhs, Vector3.Cross(vector7, rhs)), Vector3.Dot(lhs, Vector3.Cross(lhs2, vector7))) / num;
			vector5 = Vector3.ClampMagnitude(vector5 + vector8, 25f);
		}
		aimCorrection = vector5;
		return Quaternion.AngleAxis(vector5.magnitude, vector5) * rotation;
	}

	private Vector3 AimTorqueGet(PhysGrabber player, Quaternion rotation, Vector3 correction)
	{
		Quaternion quaternion = Quaternion.AngleAxis(correction.magnitude, correction) * rotation;
		return physGrabObject.GrabTorqueGet(player, rotation, quaternion * Vector3.forward, quaternion * Vector3.up);
	}

	public void Misfire()
	{
		if (!roomVolumeCheck.inTruck && !physGrabObject.grabbed && !physGrabObject.hasNeverBeenGrabbed && SemiFunc.IsMasterClientOrSingleplayer() && (float)Random.Range(0, 100) < misfirePercentageChange)
		{
			Shoot();
		}
	}

	public bool Shoot()
	{
		if ((bool)itemGunRevolver)
		{
			return itemGunRevolver.TriggerPull();
		}
		bool flag = false;
		if (itemBattery.batteryLifeInt <= 0)
		{
			flag = true;
		}
		if (Random.Range(0, 10000) == 0)
		{
			flag = false;
		}
		if (flag)
		{
			return false;
		}
		if (hasOneShot)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ShootRPC", RpcTarget.All);
			}
			else
			{
				ShootRPC();
			}
			StateSet(State.Reloading);
		}
		else if (hasBuildUp)
		{
			StateSet(State.Buildup);
		}
		else
		{
			StateSet(State.Shooting);
		}
		return true;
	}

	internal void RevolverClick()
	{
		DryFireEffects(itemToggle.playerTogglePhotonID);
	}

	private void DryFireEffects(int _shooterID)
	{
		soundNoAmmoClick.Play(base.transform);
		StartTriggerAnimation();
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonID(_shooterID);
		if ((bool)playerAvatar && playerAvatar.isLocal)
		{
			SemiFunc.CameraShakeImpact(1f, 0.1f);
		}
	}

	[PunRPC]
	private void DryFireRPC(int _shooterID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			DryFireEffects(_shooterID);
		}
	}

	private void MuzzleFlash()
	{
		Object.Instantiate(muzzleFlashPrefab, gunMuzzle.position, gunMuzzle.rotation, gunMuzzle).GetComponent<ItemGunMuzzleFlash>().ActivateAllEffects();
	}

	private void StartTriggerAnimation()
	{
		triggerAnimationActive = true;
		triggerAnimationEval = 0f;
	}

	[PunRPC]
	public void ShootRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		SemiFunc.CameraShakeImpactDistance(gunMuzzle.position, 5f * cameraShakeMultiplier * cameraImpactMultiplier, 0.1f, 3f, 16f);
		SemiFunc.CameraShakeDistance(gunMuzzle.position, 0.1f * cameraShakeMultiplier, 0.1f * cameraShakeMultiplier, 3f, 16f);
		soundShoot.Play(gunMuzzle.position);
		soundShootGlobal.Play(gunMuzzle.position);
		MuzzleFlash();
		StartTriggerAnimation();
		if ((bool)itemGunRevolver)
		{
			itemGunRevolver.ShootEffects();
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (investigateRadius > 0f)
		{
			EnemyDirector.instance.SetInvestigate(base.transform.position, investigateRadius);
		}
		if ((bool)itemGunRevolver)
		{
			itemGunRevolver.RecoilSuppress();
		}
		physGrabObject.rb.AddForceAtPosition(-gunMuzzle.forward * gunRecoilForce, gunMuzzle.position, ForceMode.Impulse);
		if ((bool)physGrabObject.lastPlayerGrabbing)
		{
			SemiFunc.PlayerShopKeeperShotGunHost(physGrabObject.lastPlayerGrabbing);
		}
		if (!batteryDrainFullBar)
		{
			itemBattery.batteryLife -= batteryDrain;
		}
		else
		{
			itemBattery.RemoveFullBar(batteryDrainFullBars);
		}
		for (int i = 0; i < numberOfBullets; i++)
		{
			Vector3 endPosition = gunMuzzle.position;
			bool hit = false;
			bool flag = false;
			Vector3 vector = gunMuzzle.forward;
			if (gunRandomSpread > 0f)
			{
				float angle = Random.Range(0f, gunRandomSpread / 2f);
				float angle2 = Random.Range(0f, 360f);
				Vector3 normalized = Vector3.Cross(vector, Random.onUnitSphere).normalized;
				Quaternion quaternion = Quaternion.AngleAxis(angle, normalized);
				vector = (Quaternion.AngleAxis(angle2, vector) * quaternion * vector).normalized;
			}
			bool flag2 = Physics.Raycast(gunMuzzle.position, vector, out var hitInfo, gunRange, (int)SemiFunc.LayerMaskGetVisionObstruct() + LayerMask.GetMask("Enemy"));
			if (flag2)
			{
				endPosition = hitInfo.point;
				hit = true;
			}
			else
			{
				flag = true;
			}
			if (flag)
			{
				endPosition = gunMuzzle.position + gunMuzzle.forward * gunRange;
				hit = true;
			}
			ShootBullet(endPosition, hit, flag2);
		}
	}

	private void ShootBullet(Vector3 _endPosition, bool _hit, bool _surfaceHit)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			int num = (physGrabObject.lastPlayerGrabbing ? physGrabObject.lastPlayerGrabbing.photonView.ViewID : (-1));
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ShootBulletRPC", RpcTarget.All, _endPosition, _hit, num, _surfaceHit);
			}
			else
			{
				ShootBulletRPC(_endPosition, _hit, num, _surfaceHit);
			}
		}
	}

	[PunRPC]
	public void ShootBulletRPC(Vector3 _endPosition, bool _hit, int _shooterID, bool _surfaceHit, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			if (!physGrabObject)
			{
				physGrabObject = GetComponent<PhysGrabObject>();
			}
			if (physGrabObject.playerGrabbing.Count > 1 && physGrabObject.grabbedLocal)
			{
				PlayerAvatar.instance.physGrabber.OverrideGrabRelease(photonView.ViewID);
			}
			GameObject gameObject = Object.Instantiate(bulletPrefab, gunMuzzle.position, gunMuzzle.rotation);
			ItemGunBullet component = gameObject.GetComponent<ItemGunBullet>();
			component.hitPosition = _endPosition;
			component.bulletHit = _hit;
			component.surfaceHit = _surfaceHit;
			hurtCollider = component.GetComponentInChildren<HurtCollider>(includeInactive: true);
			soundHit.Play(_endPosition);
			component.shootLineWidthCurve = shootLineWidthCurve;
			component.ActivateAll();
			if ((bool)itemGunRevolver)
			{
				itemGunRevolver.ShootRicochet(gameObject.transform.position, _endPosition);
			}
			if ((bool)hurtCollider)
			{
				PlayerAvatar playerCausingHurt = ((_shooterID >= 0) ? SemiFunc.PlayerAvatarGetFromPhotonID(_shooterID) : physGrabObject.lastPlayerGrabbing);
				hurtCollider.playerCausingHurt = playerCausingHurt;
				hurtCollider.playerHitFullRuckus = true;
			}
		}
	}

	private void StateSet(State _state)
	{
		if (_state == stateCurrent)
		{
			return;
		}
		if (SemiFunc.IsMultiplayer())
		{
			if (SemiFunc.IsMasterClient())
			{
				photonView.RPC("StateSetRPC", RpcTarget.All, (int)_state);
			}
		}
		else
		{
			StateSetRPC((int)_state);
		}
	}

	private void ShootLogic()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || itemToggle.toggleState == prevToggleState)
		{
			return;
		}
		if (!Shoot())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("DryFireRPC", RpcTarget.All, itemToggle.playerTogglePhotonID);
			}
			else
			{
				DryFireRPC(itemToggle.playerTogglePhotonID);
			}
			physGrabObject.rb.AddForceAtPosition(-gunMuzzle.forward * 1f, gunMuzzle.position, ForceMode.Impulse);
		}
		prevToggleState = itemToggle.toggleState;
	}

	[PunRPC]
	private void StateSetRPC(int state, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			stateStart = true;
			statePrev = stateCurrent;
			stateCurrent = (State)state;
		}
	}

	private void StateMachine(bool _fixedUpdate)
	{
		switch (stateCurrent)
		{
		case State.Idle:
			StateIdle(_fixedUpdate);
			break;
		case State.OutOfAmmo:
			StateOutOfAmmo(_fixedUpdate);
			break;
		case State.Buildup:
			StateBuildup(_fixedUpdate);
			break;
		case State.Shooting:
			StateShooting(_fixedUpdate);
			break;
		case State.Reloading:
			StateReloading(_fixedUpdate);
			break;
		}
	}

	private void StateIdle(bool _fixedUpdate)
	{
		if (stateStart && !_fixedUpdate)
		{
			if (onStateIdleStart != null)
			{
				onStateIdleStart.Invoke();
			}
			stateStart = false;
			prevToggleState = itemToggle.toggleState;
		}
		if (!_fixedUpdate)
		{
			if (itemBattery.batteryLifeInt <= 0 && SemiFunc.IsMasterClientOrSingleplayer())
			{
				StateSet(State.OutOfAmmo);
				return;
			}
			ShootLogic();
			if (hasIdleUpdate)
			{
				onStateIdleUpdate.Invoke();
			}
		}
		if (_fixedUpdate && hasIdleFixedUpdate)
		{
			onStateIdleFixedUpdate.Invoke();
		}
	}

	private void StateOutOfAmmo(bool _fixedUpdate)
	{
		if (stateStart && !_fixedUpdate)
		{
			if (onStateOutOfAmmoStart != null)
			{
				onStateOutOfAmmoStart.Invoke();
			}
			stateStart = false;
			prevToggleState = itemToggle.toggleState;
		}
		if (!_fixedUpdate)
		{
			if (itemBattery.batteryLifeInt > 0)
			{
				StateSet(State.Idle);
				return;
			}
			ShootLogic();
			if (hasOutOfAmmoUpdate)
			{
				onStateOutOfAmmoUpdate.Invoke();
			}
		}
		if (_fixedUpdate && hasOutOfAmmoFixedUpdate)
		{
			onStateOutOfAmmoFixedUpdate.Invoke();
		}
	}

	private void StateBuildup(bool _fixedUpdate)
	{
		if (stateStart && !_fixedUpdate)
		{
			if (onStateBuildupStart != null)
			{
				onStateBuildupStart.Invoke();
			}
			stateTimer = 0f;
			stateTimeMax = buildUpTime;
			stateStart = false;
		}
		if (!_fixedUpdate)
		{
			if (hasBuildupUpdate)
			{
				onStateBuildupUpdate.Invoke();
			}
			stateTimer += Time.deltaTime;
			if ((bool)itemEquippable && itemEquippable.isEquipped)
			{
				StateSet(State.Idle);
			}
			if (stateTimer >= stateTimeMax && itemBattery.batteryLifeInt > 0)
			{
				StateSet(State.Shooting);
			}
		}
		if (_fixedUpdate && hasBuildupFixedUpdate)
		{
			onStateBuildupFixedUpdate.Invoke();
		}
	}

	private void StateShooting(bool _fixedUpdate)
	{
		if (stateStart && !_fixedUpdate)
		{
			stateStart = false;
			if (onStateShootingStart != null)
			{
				onStateShootingStart.Invoke();
			}
			if (!hasOneShot)
			{
				stateTimeMax = shootTime;
				stateTimer = 0f;
				investigateCooldown = 0f;
			}
			else
			{
				stateTimer = 0.001f;
			}
			if (itemBattery.batteryLifeInt > 0)
			{
				itemBattery.RemoveFullBar(1);
			}
		}
		if (!_fixedUpdate)
		{
			if (investigateRadius > 0f)
			{
				if (investigateCooldown <= 0f)
				{
					EnemyDirector.instance.SetInvestigate(base.transform.position, investigateRadius);
					investigateCooldown = 0.5f;
				}
				else
				{
					investigateCooldown -= Time.deltaTime;
				}
			}
			stateTimer += Time.deltaTime;
			if (stateTimer >= stateTimeMax || ((bool)itemEquippable && itemEquippable.isEquipped))
			{
				StateSet(State.Reloading);
			}
			if (hasShootingUpdate)
			{
				onStateShootingUpdate.Invoke();
			}
		}
		if (_fixedUpdate && hasShootingFixedUpdate)
		{
			onStateShootingFixedUpdate.Invoke();
		}
	}

	private void StateReloading(bool _fixedUpdate)
	{
		if (stateStart && !_fixedUpdate)
		{
			stateStart = false;
			if (onStateReloadingStart != null)
			{
				onStateReloadingStart.Invoke();
			}
			stateTimeMax = shootCooldown;
			stateTimer = 0f;
		}
		if (!_fixedUpdate)
		{
			stateTimer += Time.deltaTime;
			if (stateTimer >= stateTimeMax)
			{
				if (itemBattery.batteryLifeInt > 0)
				{
					StateSet(State.Idle);
				}
				else
				{
					StateSet(State.OutOfAmmo);
				}
			}
			if (hasReloadingUpdate)
			{
				onStateReloadingUpdate.Invoke();
			}
		}
		if (_fixedUpdate && hasReloadingFixedUpdate)
		{
			onStateReloadingFixedUpdate.Invoke();
		}
	}
}
