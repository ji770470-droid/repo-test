using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class RockSlideRock : MonoBehaviour
{
	[Serializable]
	public struct SizePhysAttribute
	{
		[Tooltip("rock uses this preset once its size multiplier reaches at least this much")]
		public float minSizeMultiplier;

		public PhysAttribute preset;
	}

	public GameObject hurtColliderObject;

	public HurtCollider hurtCollider;

	[Tooltip("visual-only mesh child. gets scaled in on spawn and out on despawn so the rock never just pops in or out")]
	public Transform meshTransform;

	[Tooltip("dust/debris kicked up while the rock is moving fast. emits on the same speed gate as the slide loop and stops emitting when it slows down")]
	public ParticleSystem slideParticles;

	public Vector2 sizeRange = new Vector2(0.6f, 1.2f);

	[Tooltip("ordered light->heavy. rock picks the heaviest preset whose min size it reaches. medium++ should sit at 1x size")]
	public SizePhysAttribute[] sizePresets;

	public float impactPitchSmall = 1.3f;

	public float impactPitchBig = 0.75f;

	public float loopPitchSmall = 1.3f;

	public float loopPitchBig = 0.75f;

	[Tooltip("each rock picks a random launch kick in this range, so they don't all leave the slope at the exact same speed")]
	public Vector2 launchForce = new Vector2(6f, 10f);

	public float launchTorque = 12f;

	public float continuousForce = 14f;

	public float continuousTorque = 8f;

	public Vector2 pushDuration = new Vector2(4f, 6f);

	public float lifetime = 12f;

	[Tooltip("a rock farther than this from every player's eye is assumed unseen. keep it generous so a rock that's plainly visible across the desert never gets culled")]
	public float despawnSeeDistance = 60f;

	[Tooltip("freshly spawned rocks can't be despawned for this long, so they never vanish the instant they land")]
	public float despawnGracePeriod = 10f;

	[Tooltip("how long the mesh takes to grow in when the rock spawns")]
	public float meshScaleInTime = 0.25f;

	[Tooltip("how long the mesh takes to shrink away before the rock actually despawns")]
	public float meshScaleOutTime = 0.25f;

	[Tooltip("rock is harmless below the low end, full power at the high end, scales between")]
	public Vector2 speedRange = new Vector2(4f, 18f);

	[Tooltip("slide loop and dust particles only kick in at this speed. keep it above the speedRange low end so they don't play while the rock is just creeping along")]
	public float effectSpeed = 10f;

	[Tooltip("rock can't be broken by impacts for this long after it launches, so it never shatters the instant it slams into terrain on the way down")]
	public float spawnInvincibleTime = 2f;

	[Tooltip("rock has to be going at least this fast for a slam to shatter it, so it never breaks while gently rolling")]
	public float breakSpeed = 8f;

	[Tooltip("how much velocity it has to suddenly lose (or reverse) in a single physics step to count as a slam. a hard wall hit drops it to zero, a bounce-back reverses it, both clear this. higher = only really violent stops break it")]
	public float breakVelocityChange = 14f;

	[Tooltip("vertical slams need this many times more velocity change to break it than sideways ones. 2 = a straight-down landing has to hit twice as hard as a horizontal wall smack")]
	public float breakVerticalMultiplier = 2f;

	[Tooltip("once it's been alive this long, the rock shatters the moment its hurt collider touches anything, so it doesn't keep bouncing around hurting people forever")]
	public float hurtColliderBreakTime = 5f;

	public float hurtColliderOffset = 0.5f;

	public Vector2Int playerDamage = new Vector2Int(10, 50);

	public float playerTumbleTime = 2f;

	public Vector2Int enemyDamage = new Vector2Int(20, 120);

	public float enemyStunTime = 5f;

	public Vector2 launchPower = new Vector2(5f, 45f);

	public Sound launchSound;

	public Sound rockSlideLoop;

	private PhotonView photonView;

	private PhysGrabObject physGrabObject;

	private Rigidbody rb;

	private FakeVelocities fakeVelocities;

	private PhysGrabObjectImpactDetector impactDetector;

	private Collider seeCheckCollider;

	private static readonly List<RockSlideRock> activeRocks = new List<RockSlideRock>();

	private Vector3 moveDirection;

	private Vector3 torqueAxis;

	private float launchForceCurrent;

	private float pushTimer;

	private float lifeTimer;

	private float hurtColliderBreakTimer;

	private float despawnGraceTimer;

	private bool launched;

	private bool launchImpulsePending;

	internal float speed;

	private Vector3 travelDirection;

	private Vector3 previousVelocity;

	private float previousSpeed;

	private float spawnInvincibleTimer;

	private PhysAttribute physAttributeCurrent;

	private Vector3 meshBaseScale;

	private float meshIntroTimer;

	private bool despawning;

	private float despawnOutroTimer;

	private Vector3 baseScale;

	private float sizeMultiplier = 1f;

	private float loopPitchMultiplier = 1f;

	private float impactPitchCurrent = 1f;

	private void Awake()
	{
		physGrabObject = GetComponent<PhysGrabObject>();
		rb = GetComponent<Rigidbody>();
		fakeVelocities = GetComponent<FakeVelocities>();
		impactDetector = GetComponent<PhysGrabObjectImpactDetector>();
		photonView = GetComponent<PhotonView>();
		Collider[] componentsInChildren = GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider collider in componentsInChildren)
		{
			if (!collider.isTrigger)
			{
				seeCheckCollider = collider;
				break;
			}
		}
		baseScale = base.transform.localScale;
		meshBaseScale = meshTransform.localScale;
		meshTransform.localScale = Vector3.zero;
		travelDirection = Vector3.down;
		lifeTimer = lifetime;
		hurtColliderBreakTimer = hurtColliderBreakTime;
		despawnGraceTimer = despawnGracePeriod;
		HurtColliderSetup();
		RegisterRock();
		if ((bool)hurtColliderObject)
		{
			hurtColliderObject.SetActive(value: false);
		}
		impactDetector.onDestroy.AddListener(SlideParticlesDetach);
	}

	private void OnDestroy()
	{
		UnregisterRock();
		if (base.gameObject.scene.isLoaded)
		{
			SlideParticlesDetach();
		}
	}

	private void Update()
	{
		OverrideMassLogic();
		OverrideImpactPitchLogic();
		SpeedTick();
		SpawnInvincibleTick();
		IndestructibleTick();
		LoopSoundLogic();
		SlideParticlesLogic();
		HurtColliderActivationLogic();
		LifetimeTick();
		DespawnLogic();
		DespawnTick();
		DespawnGraceTick();
		MeshScaleLogic();
	}

	private void FixedUpdate()
	{
		LaunchImpulseFixed();
		ContinuousPushFixed();
		BreakOnHardStopFixed();
		BreakOnHeavyImpactAfterLifetimeFixed();
	}

	private void LateUpdate()
	{
		HurtColliderFollow();
	}

	public void Launch(Vector3 _direction, float _sizeMultiplier)
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("LaunchRPC", RpcTarget.All, _direction, _sizeMultiplier);
		}
		else
		{
			LaunchRPC(_direction, _sizeMultiplier);
		}
	}

	[PunRPC]
	private void LaunchRPC(Vector3 _direction, float _sizeMultiplier, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			ApplySize(_sizeMultiplier);
			moveDirection = _direction.normalized;
			travelDirection = moveDirection;
			torqueAxis = Vector3.Cross(Vector3.up, moveDirection).normalized;
			if (torqueAxis == Vector3.zero)
			{
				torqueAxis = base.transform.right;
			}
			launched = true;
			launchImpulsePending = true;
			launchForceCurrent = UnityEngine.Random.Range(launchForce.x, launchForce.y);
			pushTimer = UnityEngine.Random.Range(pushDuration.x, pushDuration.y);
			spawnInvincibleTimer = spawnInvincibleTime;
			MeshIntroStart();
			launchSound.Play(base.transform);
		}
	}

	private void ApplySize(float _sizeMultiplier)
	{
		sizeMultiplier = Mathf.Clamp(_sizeMultiplier, sizeRange.x, sizeRange.y);
		base.transform.localScale = baseScale * sizeMultiplier;
		ApplyPhysAttributePreset(sizeMultiplier);
		float t = Mathf.InverseLerp(sizeRange.x, sizeRange.y, sizeMultiplier);
		loopPitchMultiplier = Mathf.Lerp(loopPitchSmall, loopPitchBig, t);
		impactPitchCurrent = Mathf.Lerp(impactPitchSmall, impactPitchBig, t);
	}

	private void ApplyPhysAttributePreset(float _size)
	{
		physAttributeCurrent = PhysAttributeForSize(_size);
	}

	private void OverrideMassLogic()
	{
		if ((bool)physAttributeCurrent && SemiFunc.IsMasterClientOrSingleplayer())
		{
			physGrabObject.OverrideMass(physAttributeCurrent.mass);
		}
	}

	private PhysAttribute PhysAttributeForSize(float _size)
	{
		PhysAttribute physAttribute = null;
		float num = float.NegativeInfinity;
		PhysAttribute physAttribute2 = null;
		float num2 = float.PositiveInfinity;
		SizePhysAttribute[] array = sizePresets;
		for (int i = 0; i < array.Length; i++)
		{
			SizePhysAttribute sizePhysAttribute = array[i];
			if ((bool)sizePhysAttribute.preset)
			{
				if (sizePhysAttribute.minSizeMultiplier <= _size && sizePhysAttribute.minSizeMultiplier > num)
				{
					num = sizePhysAttribute.minSizeMultiplier;
					physAttribute = sizePhysAttribute.preset;
				}
				if (sizePhysAttribute.minSizeMultiplier < num2)
				{
					num2 = sizePhysAttribute.minSizeMultiplier;
					physAttribute2 = sizePhysAttribute.preset;
				}
			}
		}
		if (!physAttribute)
		{
			physAttribute = physAttribute2;
		}
		return physAttribute;
	}

	private bool ReadyForPhysics()
	{
		if (rb.isKinematic)
		{
			return false;
		}
		if ((bool)physGrabObject && !physGrabObject.spawned)
		{
			return false;
		}
		return true;
	}

	private void LaunchImpulseFixed()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && launchImpulsePending && ReadyForPhysics())
		{
			rb.AddForce(moveDirection * launchForceCurrent * rb.mass, ForceMode.Impulse);
			rb.AddTorque(torqueAxis * launchTorque * rb.mass, ForceMode.Impulse);
			launchImpulsePending = false;
		}
	}

	private void ContinuousPushFixed()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && launched && !launchImpulsePending && ReadyForPhysics() && pushTimer > 0f)
		{
			rb.AddForce(moveDirection * continuousForce, ForceMode.Acceleration);
			rb.AddTorque(torqueAxis * continuousTorque, ForceMode.Acceleration);
			pushTimer -= Time.fixedDeltaTime;
		}
	}

	private void SpawnInvincibleTick()
	{
		if (!(spawnInvincibleTimer <= 0f))
		{
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				physGrabObject.OverrideIndestructible();
			}
			spawnInvincibleTimer -= Time.deltaTime;
		}
	}

	private void IndestructibleTick()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)physGrabObject && launched && (pushTimer > 0f || speed >= speedRange.x))
		{
			physGrabObject.OverrideIndestructible();
		}
	}

	private void SpeedTick()
	{
		Vector3 vector = (fakeVelocities ? fakeVelocities.velocity : rb.linearVelocity);
		speed = vector.magnitude;
		if (speed > 0.1f)
		{
			travelDirection = Vector3.Slerp(travelDirection, vector.normalized, 10f * Time.deltaTime);
		}
	}

	private void BreakOnHardStopFixed()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !launched || launchImpulsePending || spawnInvincibleTimer > 0f || !ReadyForPhysics())
		{
			return;
		}
		Vector3 linearVelocity = rb.linearVelocity;
		if (previousSpeed >= breakSpeed)
		{
			Vector3 vector = previousVelocity - linearVelocity;
			vector.y /= Mathf.Max(breakVerticalMultiplier, 0.01f);
			if (vector.magnitude >= breakVelocityChange)
			{
				BreakRock();
			}
		}
		previousVelocity = linearVelocity;
		previousSpeed = linearVelocity.magnitude;
	}

	private void BreakOnHeavyImpactAfterLifetimeFixed()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && launched && !launchImpulsePending && !(lifeTimer > 0f) && ReadyForPhysics() && physGrabObject.impactHeavyTimer > 0f)
		{
			BreakRock();
		}
	}

	private void OnHurtColliderHit()
	{
		if (physGrabObject.grabbed)
		{
			BreakRock();
		}
		else if (hurtColliderBreakTimer <= 0f)
		{
			BreakRock();
		}
	}

	private void BreakRock()
	{
		if (!physGrabObject.dead)
		{
			launched = false;
			HurtColliderDetach();
			impactDetector.DestroyObject();
		}
	}

	private void MeshIntroStart()
	{
		meshIntroTimer = meshScaleInTime;
	}

	private void MeshScaleLogic()
	{
		float num = 1f;
		if (meshIntroTimer > 0f)
		{
			meshIntroTimer -= Time.deltaTime;
			num = MeshScaleEase(1f - meshIntroTimer / meshScaleInTime);
		}
		if (despawning)
		{
			num = MeshScaleEase(despawnOutroTimer / meshScaleOutTime);
		}
		meshTransform.localScale = meshBaseScale * num;
	}

	private float MeshScaleEase(float _t)
	{
		return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_t));
	}

	private void SlideParticlesLogic()
	{
		if (!slideParticles)
		{
			return;
		}
		if (speed >= effectSpeed)
		{
			if (!slideParticles.isEmitting)
			{
				slideParticles.Play(withChildren: true);
			}
		}
		else if (slideParticles.isEmitting)
		{
			slideParticles.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
		}
	}

	private void SlideParticlesDetach()
	{
		if ((bool)slideParticles)
		{
			ParticleSystem particleSystem = slideParticles;
			slideParticles = null;
			particleSystem.transform.SetParent(null, worldPositionStays: true);
			ParticleSystem.MainModule main = particleSystem.main;
			main.stopAction = ParticleSystemStopAction.Destroy;
			if (particleSystem.IsAlive(withChildren: true))
			{
				particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
			}
			else
			{
				UnityEngine.Object.Destroy(particleSystem.gameObject);
			}
		}
	}

	private void LoopSoundLogic()
	{
		if (rockSlideLoop.Sounds.Length != 0)
		{
			bool playing = speed >= effectSpeed;
			rockSlideLoop.PlayLoop(playing, 2f, 2f, loopPitchMultiplier);
		}
	}

	private void OverrideImpactPitchLogic()
	{
		impactDetector.OverrideImpactAudioPitch(impactPitchCurrent);
	}

	private void HurtColliderSetup()
	{
		if ((bool)hurtCollider)
		{
			hurtCollider.ignoreObjects.Add(physGrabObject);
			hurtCollider.onImpactAny.AddListener(OnHurtColliderHit);
			hurtCollider.playerLogic = true;
			hurtCollider.playerKill = false;
			hurtCollider.playerTumbleTime = playerTumbleTime;
			hurtCollider.enemyLogic = true;
			hurtCollider.enemyKill = false;
			hurtCollider.enemyStun = true;
			hurtCollider.enemyStunTime = enemyStunTime;
			hurtCollider.enemyStunType = EnemyType.VeryHeavy;
			hurtCollider.enemyImpact = HurtCollider.BreakImpact.Heavy;
			hurtCollider.physLogic = true;
			hurtCollider.physDestroy = false;
			hurtCollider.physReleaseGrab = true;
			hurtCollider.physImpact = HurtCollider.BreakImpact.Heavy;
		}
	}

	private void RegisterRock()
	{
		foreach (RockSlideRock activeRock in activeRocks)
		{
			if ((bool)activeRock)
			{
				if ((bool)activeRock.hurtCollider)
				{
					activeRock.hurtCollider.ignoreObjects.Add(physGrabObject);
				}
				if ((bool)hurtCollider)
				{
					hurtCollider.ignoreObjects.Add(activeRock.physGrabObject);
				}
			}
		}
		activeRocks.Add(this);
	}

	private void UnregisterRock()
	{
		activeRocks.Remove(this);
		foreach (RockSlideRock activeRock in activeRocks)
		{
			if ((bool)activeRock && (bool)activeRock.hurtCollider)
			{
				activeRock.hurtCollider.ignoreObjects.Remove(physGrabObject);
			}
		}
	}

	private void HurtColliderActivationLogic()
	{
		if (!hurtColliderObject)
		{
			return;
		}
		if (speed >= speedRange.x)
		{
			HurtColliderValues();
			if (!hurtColliderObject.activeSelf)
			{
				hurtColliderObject.SetActive(value: true);
			}
		}
		else if (hurtColliderObject.activeSelf)
		{
			hurtColliderObject.SetActive(value: false);
		}
	}

	private void HurtColliderValues()
	{
		if ((bool)hurtCollider)
		{
			float t = Mathf.InverseLerp(speedRange.x, speedRange.y, speed);
			float num = Mathf.Lerp(launchPower.x, launchPower.y, t);
			hurtCollider.playerDamage = Mathf.RoundToInt(Mathf.Lerp(playerDamage.x, playerDamage.y, t));
			hurtCollider.playerTumbleForce = num;
			hurtCollider.playerTumbleTorque = num;
			hurtCollider.enemyDamage = Mathf.RoundToInt(Mathf.Lerp(enemyDamage.x, enemyDamage.y, t));
			hurtCollider.enemyHitForce = num;
			hurtCollider.enemyHitTorque = num;
			hurtCollider.physHitForce = num;
			hurtCollider.physHitTorque = num;
		}
	}

	private void HurtColliderDetach()
	{
		if ((bool)hurtColliderObject)
		{
			HurtColliderValues();
			HurtColliderDamageOff();
			hurtColliderObject.transform.SetParent(null, worldPositionStays: true);
			Vector3 localScale = hurtColliderObject.transform.localScale;
			localScale.z *= 3f;
			hurtColliderObject.transform.localScale = localScale;
			hurtColliderObject.transform.rotation = Quaternion.LookRotation(travelDirection);
			hurtColliderObject.SetActive(value: true);
			UnityEngine.Object.Destroy(hurtColliderObject, 0.25f);
		}
	}

	private void HurtColliderDamageOff()
	{
		if ((bool)hurtCollider)
		{
			hurtCollider.playerDamage = 0;
			hurtCollider.enemyDamage = 0;
			hurtCollider.enemyStun = false;
			hurtCollider.enemyImpact = HurtCollider.BreakImpact.None;
			hurtCollider.physImpact = HurtCollider.BreakImpact.None;
		}
	}

	private void HurtColliderFollow()
	{
		if ((bool)hurtColliderObject && hurtColliderObject.activeSelf)
		{
			Vector3 vector = (rb ? rb.worldCenterOfMass : base.transform.position);
			hurtColliderObject.transform.position = vector + travelDirection * hurtColliderOffset;
			hurtColliderObject.transform.rotation = Quaternion.LookRotation(travelDirection);
		}
	}

	private void LifetimeTick()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (lifeTimer > 0f)
			{
				lifeTimer -= Time.deltaTime;
			}
			if (hurtColliderBreakTimer > 0f)
			{
				hurtColliderBreakTimer -= Time.deltaTime;
			}
		}
	}

	private void DespawnLogic()
	{
		if (!despawning && SemiFunc.IsMasterClientOrSingleplayer() && launched && !(despawnGraceTimer > 0f) && !(pushTimer > 0f) && SemiFunc.PerSecond(2f, this) && (lifeTimer <= 0f || rb.IsSleeping()) && !PlayerCanSee())
		{
			RequestDespawn();
		}
	}

	private void RequestDespawn()
	{
		DespawnStart();
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("DespawnRPC", RpcTarget.Others);
		}
	}

	[PunRPC]
	private void DespawnRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			DespawnStart();
		}
	}

	private void DespawnStart()
	{
		if (!despawning)
		{
			despawning = true;
			despawnOutroTimer = meshScaleOutTime;
		}
	}

	private void DespawnTick()
	{
		if (!despawning)
		{
			return;
		}
		if (despawnOutroTimer <= 0f)
		{
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				Despawn();
			}
		}
		else
		{
			despawnOutroTimer -= Time.deltaTime;
		}
	}

	private void DespawnGraceTick()
	{
		if (despawnGraceTimer > 0f)
		{
			despawnGraceTimer -= Time.deltaTime;
		}
	}

	private bool PlayerCanSee()
	{
		Vector3 vector = (rb ? rb.worldCenterOfMass : base.transform.position);
		float num = SeeCheckRadius();
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if ((bool)item && !item.isDisabled && !item.spectating)
			{
				Vector3 position = item.PlayerVisionTarget.VisionTransform.position;
				if (EyeSeesPoint(position, vector))
				{
					return true;
				}
				if (EyeSeesPoint(position, vector + Vector3.up * num))
				{
					return true;
				}
				if (EyeSeesPoint(position, vector - Vector3.up * num))
				{
					return true;
				}
				if (EyeSeesPoint(position, vector + Vector3.right * num))
				{
					return true;
				}
				if (EyeSeesPoint(position, vector - Vector3.right * num))
				{
					return true;
				}
				if (EyeSeesPoint(position, vector + Vector3.forward * num))
				{
					return true;
				}
				if (EyeSeesPoint(position, vector - Vector3.forward * num))
				{
					return true;
				}
			}
		}
		return false;
	}

	private bool EyeSeesPoint(Vector3 _eye, Vector3 _point)
	{
		Vector3 vector = _point - _eye;
		float magnitude = vector.magnitude;
		if (magnitude > despawnSeeDistance)
		{
			return false;
		}
		if (magnitude < 0.01f)
		{
			return true;
		}
		return !Physics.Raycast(_eye, vector / magnitude, magnitude, SemiFunc.LayerMaskGetVisionObstruct(), QueryTriggerInteraction.Ignore);
	}

	private float SeeCheckRadius()
	{
		if ((bool)seeCheckCollider)
		{
			return seeCheckCollider.bounds.extents.magnitude;
		}
		return base.transform.localScale.magnitude * 0.5f;
	}

	private void Despawn()
	{
		if (SemiFunc.IsMultiplayer())
		{
			PhotonNetwork.Destroy(base.gameObject);
		}
		else
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}
}
