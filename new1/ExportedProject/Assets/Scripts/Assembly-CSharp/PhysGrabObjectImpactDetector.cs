using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using UnityEngine;
using UnityEngine.Events;

public class PhysGrabObjectImpactDetector : MonoBehaviour, IPunObservable
{
	public enum ImpactState
	{
		None = 0,
		Light = 1,
		Medium = 2,
		Heavy = 3
	}

	public bool particleDisable;

	public bool particleBreakSmokeDisable;

	public bool hasFreezeFrameOnBreakParticles = true;

	[Range(0f, 4f)]
	public float particleMultiplier = 1f;

	[Space]
	public bool playerHurtDisable;

	public bool slidingDisable;

	internal bool impactDisable;

	public bool destroyInvestigate = true;

	public bool destroyDisable;

	internal int destroyDisableLaunches;

	internal float destroyDisableLaunchesTimer;

	internal bool destroyDisableTeleport = true;

	public bool indestructibleBreakEffects = true;

	public bool canHurtLogic = true;

	[HideInInspector]
	public PhysObjectParticles particles;

	private List<Transform> colliderTransforms = new List<Transform>();

	internal EnemyRigidbody enemyRigidbody;

	[HideInInspector]
	public bool isEnemy;

	internal float enemyInteractionTimer;

	private Rigidbody rb;

	private Materials.MaterialTrigger materialTrigger = new Materials.MaterialTrigger();

	[HideInInspector]
	public float fragility = 50f;

	[HideInInspector]
	public float durability = 100f;

	private float impactLevel1 = 300f;

	private float impactLevel2 = 400f;

	private float impactLevel3 = 500f;

	private float breakLevel1Cooldown;

	private float breakLevel2Cooldown;

	private float breakLevel3Cooldown;

	private float impactLightCooldown;

	private float impactMediumCooldown;

	private float impactHeavyCooldown;

	private Vector3 previousPosition;

	private Vector3 previousRotation;

	private Camera mainCamera;

	private float impactCooldown;

	internal bool isIndestructible;

	internal float impulseTimerDeactivateImpacts = 5f;

	internal float highestVelocity;

	internal float impactForce;

	internal float resetPrevPositionTimer;

	private PhysGrabObject physGrabObject;

	private MineCart mineCart;

	private float enemyInvestigateDisableTimer;

	private PhotonView photonView;

	internal bool isHinge;

	internal bool isBrokenHinge;

	private ValuableObject valuableObject;

	private NotValuableObject notValuableObject;

	private bool isNotValuable;

	private bool breakLogic;

	[HideInInspector]
	public bool isValuable;

	private bool collisionsActive;

	private float collisionsActiveTimer;

	private float collisionActivatedBuffer;

	[HideInInspector]
	public bool isSliding;

	private float slidingTimer;

	private float slidingGain;

	private float slidingSpeedThreshold = 0.1f;

	private float slidingAudioSpeed;

	private Vector3 previousSlidingPosition;

	internal Vector3 previousVelocity;

	internal Vector3 previousAngularVelocity;

	internal Vector3 previousVelocityRaw;

	internal Vector3 previousPreviousVelocityRaw;

	private bool impactHappened;

	internal float impactDisabledTimer;

	private Vector3 contactPoint;

	internal PhysAudio impactAudio;

	private float impactAudioPitch = 1f;

	internal float impactAudioPitchMultiplier = 1f;

	private float impactAudioPitchOverride = 1f;

	private float impactAudioPitchOverrideTimer;

	private bool audioActive;

	private float impactAudioOverrideDisableTimer;

	private float colliderVolume;

	private float timerInCart;

	private float timerInSafeArea;

	internal int breakLevelHeavy;

	internal int breakLevelMedium = 1;

	internal int breakLevelLight = 2;

	private Vector3 prevPos;

	private Quaternion prevRot;

	private bool isMoving;

	private float breakForce;

	private Vector3 originalPosition;

	private Quaternion originalRotation;

	public UnityEvent onAllImpacts;

	public UnityEvent onImpactLight;

	public UnityEvent onImpactMedium;

	public UnityEvent onImpactHeavy;

	[Space(15f)]
	public UnityEvent onAllBreaks;

	public UnityEvent onBreakLight;

	public UnityEvent onBreakMedium;

	public UnityEvent onBreakHeavy;

	[Space(15f)]
	public UnityEvent onDestroy;

	public UnityEvent onHurtColliderHit;

	internal Vector3 onHurtColliderHitForce;

	internal Vector3 onHurtColliderHitTorque;

	[HideInInspector]
	public bool inCart;

	private bool inCartPrevious;

	[HideInInspector]
	public bool isCart;

	internal PhysGrabCart cart;

	private float inCartVolumeMultiplier;

	private float impactCheckTimer;

	internal PhysGrabCart currentCart;

	internal PhysGrabCart currentCartPrev;

	internal float indestructibleSpawnTimer = 5f;

	internal bool isColliding;

	internal float isCollidingTimer;

	[HideInInspector]
	public float fragilityMultiplier = 1f;

	[HideInInspector]
	public float impactFragilityMultiplier = 1f;

	private float playerHurtMultiplier = 1f;

	private float playerHurtMultiplierTimer;

	[Space(15f)]
	public bool centerPointNeedsToBeInsideCart;

	internal Vector3 centerPoint = Vector3.zero;

	private bool playerHitDisable;

	private float playerHitDisableTimer;

	private float ImpactAudioPitch => impactAudioPitch * impactAudioPitchMultiplier * ((impactAudioPitchOverrideTimer > 0f) ? impactAudioPitchOverride : 1f);

	private void Awake()
	{
		photonView = GetComponent<PhotonView>();
		physGrabObject = GetComponent<PhysGrabObject>();
		mineCart = GetComponent<MineCart>();
		rb = GetComponent<Rigidbody>();
	}

	private void Start()
	{
		inCartVolumeMultiplier = 0.6f;
		if ((bool)GetComponent<PhysGrabHinge>())
		{
			isHinge = true;
		}
		cart = GetComponent<PhysGrabCart>();
		if ((bool)cart)
		{
			isCart = true;
		}
		enemyRigidbody = GetComponent<EnemyRigidbody>();
		if ((bool)enemyRigidbody)
		{
			isEnemy = true;
		}
		previousSlidingPosition = base.transform.position;
		valuableObject = GetComponent<ValuableObject>();
		Transform transform = base.transform.Find("ForceCenterPoint");
		if ((bool)transform)
		{
			centerPoint = transform.position;
		}
		if ((bool)valuableObject)
		{
			isValuable = true;
			breakLogic = true;
			fragility = valuableObject.durabilityPreset.fragility;
			durability = valuableObject.durabilityPreset.durability;
			impactAudio = valuableObject.audioPreset;
			impactAudioPitch = valuableObject.audioPresetPitch;
		}
		else
		{
			notValuableObject = GetComponent<NotValuableObject>();
			isNotValuable = true;
			if ((bool)notValuableObject)
			{
				if ((bool)notValuableObject.durabilityPreset)
				{
					breakLogic = true;
					fragility = notValuableObject.durabilityPreset.fragility;
					durability = notValuableObject.durabilityPreset.durability;
				}
				impactAudio = notValuableObject.audioPreset;
				impactAudioPitch = notValuableObject.audioPresetPitch;
			}
		}
		if ((bool)impactAudio)
		{
			audioActive = true;
		}
		else
		{
			audioActive = false;
		}
		mainCamera = Camera.main;
		ColliderGet(base.transform);
		colliderVolume /= 200000f;
		GameObject gameObject = Object.Instantiate(Resources.Load<GameObject>("Phys Object Particles"), new Vector3(0f, 0f, 0f), Quaternion.identity);
		gameObject.transform.parent = base.transform;
		gameObject.transform.localPosition = new Vector3(0f, 0f, 0f);
		particles = gameObject.GetComponent<PhysObjectParticles>();
		particles.multiplier = 1f;
		if (isValuable)
		{
			particles.gradient = valuableObject.particleColors;
		}
		if ((bool)notValuableObject)
		{
			particles.gradient = notValuableObject.particleColors;
		}
		particles.colliderTransforms = colliderTransforms;
		originalPosition = rb.position;
		originalRotation = rb.rotation;
		materialTrigger.OverrideLayerMask = true;
		materialTrigger.LayerMask = LayerMask.GetMask("Default", "PlayerOnlyCollision");
	}

	private void ColliderGet(Transform transform)
	{
		if (transform.CompareTag("Phys Grab Object") && (bool)transform.GetComponent<Collider>())
		{
			colliderTransforms.Add(transform);
			Bounds bounds = transform.transform.GetComponent<Collider>().bounds;
			float num = bounds.size.x * 100f * (bounds.size.y * 100f) * (bounds.size.z * 100f);
			if ((bool)transform.GetComponent<SphereCollider>())
			{
				num *= 0.55f;
			}
			colliderVolume += num;
		}
		foreach (Transform item in transform)
		{
			ColliderGet(item);
		}
	}

	[PunRPC]
	private void InCartRPC(bool inCartState, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			inCart = inCartState;
		}
	}

	private void IndestructibleSpawnTimer()
	{
		if (indestructibleSpawnTimer > 0f)
		{
			physGrabObject.OverrideIndestructible();
			if (LevelGenerator.Instance.Generated)
			{
				indestructibleSpawnTimer -= Time.deltaTime;
			}
		}
	}

	private void OnDisable()
	{
		enemyInvestigateDisableTimer = 0f;
	}

	private void Update()
	{
		OverrideEnemyInvestigateDisableTick();
		IndestructibleSpawnTimer();
		if (GameManager.instance.gameMode == 1 && !PhotonNetwork.IsMasterClient)
		{
			return;
		}
		if (inCartPrevious != inCart)
		{
			inCartPrevious = inCart;
			if (GameManager.instance.gameMode == 1)
			{
				photonView.RPC("InCartRPC", RpcTarget.Others, inCart);
			}
		}
		bool flag = false;
		if (timerInCart > 0f)
		{
			flag = true;
			timerInCart -= Time.deltaTime;
		}
		else if ((bool)currentCart)
		{
			currentCartPrev = currentCart;
			currentCart = null;
		}
		if (timerInSafeArea > 0f)
		{
			flag = true;
			timerInSafeArea -= Time.deltaTime;
		}
		inCart = flag;
		if (isValuable && !valuableObject.dollarValueSet)
		{
			return;
		}
		if (isCollidingTimer > 0f)
		{
			isColliding = true;
			isCollidingTimer -= Time.deltaTime;
		}
		else
		{
			isColliding = false;
		}
		if (isSliding)
		{
			Vector3 vector = previousSlidingPosition;
			vector.y = 0f;
			Vector3 position = base.transform.position;
			position.y = 0f;
			float num = (position - vector).magnitude / Time.deltaTime;
			if (num >= slidingSpeedThreshold)
			{
				slidingAudioSpeed = Mathf.Lerp(slidingAudioSpeed, 1f + num * 0.01f, 10f * Time.deltaTime);
				Materials.Instance.SlideLoop(rb.worldCenterOfMass, materialTrigger, 1f, 1f + slidingAudioSpeed);
			}
			if (GameManager.instance.gameMode == 0 || PhotonNetwork.IsMasterClient)
			{
				slidingTimer -= Time.deltaTime;
				if (slidingTimer < 0f)
				{
					isSliding = false;
				}
			}
		}
		previousSlidingPosition = base.transform.position;
		if (playerHurtMultiplierTimer > 0f)
		{
			playerHurtMultiplierTimer -= Time.deltaTime;
			if (playerHurtMultiplierTimer <= 0f)
			{
				playerHurtMultiplier = 1f;
			}
		}
		if (physGrabObject.grabbed)
		{
			collisionsActiveTimer = 0.5f;
		}
		if (rb.linearVelocity.magnitude > 0.01f || rb.angularVelocity.magnitude > 0.1f)
		{
			collisionsActiveTimer = 0.5f;
		}
		if (collisionsActiveTimer > 0f)
		{
			if (!collisionsActive)
			{
				collisionActivatedBuffer = 0.1f;
			}
			collisionsActive = true;
			collisionsActiveTimer -= Time.deltaTime;
		}
		else
		{
			collisionsActive = false;
		}
		if (collisionActivatedBuffer > 0f)
		{
			collisionActivatedBuffer -= Time.deltaTime;
		}
		if (playerHitDisableTimer > 0f)
		{
			playerHitDisableTimer -= Time.deltaTime;
		}
		else if (playerHitDisable)
		{
			playerHitDisable = false;
			physGrabObject.PhysRidingDisabledSet(_state: false);
		}
		if (breakLevel1Cooldown > 0f)
		{
			breakLevel1Cooldown -= Time.deltaTime;
		}
		if (breakLevel2Cooldown > 0f)
		{
			breakLevel2Cooldown -= Time.deltaTime;
		}
		if (breakLevel3Cooldown > 0f)
		{
			breakLevel3Cooldown -= Time.deltaTime;
		}
		if (impactLightCooldown > 0f)
		{
			impactLightCooldown -= Time.deltaTime;
		}
		if (impactMediumCooldown > 0f)
		{
			impactMediumCooldown -= Time.deltaTime;
		}
		if (impactHeavyCooldown > 0f)
		{
			impactHeavyCooldown -= Time.deltaTime;
		}
		if (impactCooldown > 0f)
		{
			impactCooldown -= Time.deltaTime;
		}
		if (impulseTimerDeactivateImpacts > 0f)
		{
			impulseTimerDeactivateImpacts -= Time.deltaTime;
		}
		if (resetPrevPositionTimer > 0f)
		{
			resetPrevPositionTimer -= Time.deltaTime;
			previousPosition = Vector3.zero;
		}
		if (enemyInteractionTimer > 0f)
		{
			enemyInteractionTimer -= Time.deltaTime;
		}
		if (destroyDisableLaunchesTimer > 0f)
		{
			destroyDisableLaunchesTimer -= Time.deltaTime;
			if (destroyDisableLaunchesTimer <= 0f)
			{
				destroyDisableLaunches = 0;
			}
		}
	}

	private void FixedUpdate()
	{
		if (GameManager.instance.gameMode == 1 && !PhotonNetwork.IsMasterClient)
		{
			return;
		}
		if (inCart && !isEnemy && physGrabObject.playerGrabbing.Count == 0 && (bool)currentCart && !rb.isKinematic && !GetComponent<PlayerTumble>())
		{
			PhysGrabCart component = currentCart.GetComponent<PhysGrabCart>();
			if (component.actualVelocity.magnitude > 1f)
			{
				Vector3 linearVelocity = rb.linearVelocity;
				rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, component.actualVelocity, 30f * Time.fixedDeltaTime);
				if (rb.linearVelocity.y > linearVelocity.y)
				{
					rb.linearVelocity = new Vector3(rb.linearVelocity.x, linearVelocity.y, rb.linearVelocity.z);
				}
			}
		}
		impactHappened = false;
		breakForce = 0f;
		impactForce = 0f;
		if (impactAudioOverrideDisableTimer > 0f)
		{
			impactAudioOverrideDisableTimer -= Time.fixedDeltaTime;
		}
		if (impactAudioPitchOverrideTimer > 0f)
		{
			impactAudioPitchOverrideTimer -= Time.fixedDeltaTime;
		}
		if (impactDisable)
		{
			impactDisabledTimer = 0f;
		}
		else if (impactDisabledTimer <= 0f)
		{
			Vector3 vector = rb.linearVelocity / Time.fixedDeltaTime;
			Vector3 vector2 = rb.angularVelocity / Time.fixedDeltaTime;
			float magnitude = previousVelocity.magnitude;
			float num = Mathf.Abs(magnitude - vector.magnitude);
			float magnitude2 = previousAngularVelocity.magnitude;
			float num2 = Mathf.Abs(magnitude2 - vector2.magnitude);
			Vector3 normalized = vector.normalized;
			Vector3 normalized2 = previousVelocity.normalized;
			float num3 = Vector3.Angle(normalized, normalized2);
			Vector3 normalized3 = vector2.normalized;
			Vector3 normalized4 = previousAngularVelocity.normalized;
			float num4 = Vector3.Angle(normalized3, normalized4);
			num *= 1f;
			num2 *= 0.4f * rb.mass;
			num3 *= 0.2f;
			num4 *= 0.02f * rb.mass;
			if ((num > 1f && magnitude > 1f) || (num2 > 1f && magnitude2 > 1f) || (num3 > 1f && magnitude > 1f) || (num4 > 1f && magnitude2 > 1f))
			{
				impactHappened = true;
				float num5 = num * 2f;
				float num6 = Mathf.Max(rb.mass, 1f);
				breakForce += num5 * num6;
			}
			breakForce *= 8f;
			impactForce = breakForce / 8f * impactFragilityMultiplier;
			breakForce = breakForce * (fragility / 100f) * fragilityMultiplier;
			if (impactHappened)
			{
				if (inCart)
				{
					breakForce = 0f;
				}
				if (inCart || isCart)
				{
					impactForce *= 0.3f;
				}
			}
		}
		else
		{
			impactDisabledTimer -= Time.fixedDeltaTime;
		}
		previousPreviousVelocityRaw = previousVelocityRaw;
		previousVelocityRaw = rb.linearVelocity;
		previousVelocity = rb.linearVelocity / Time.fixedDeltaTime;
		previousAngularVelocity = rb.angularVelocity / Time.fixedDeltaTime;
		if (Vector3.Distance(prevPos, base.transform.position) > 0.01f || Quaternion.Angle(prevRot, base.transform.rotation) > 0.1f)
		{
			isMoving = true;
		}
		prevPos = base.transform.position;
		prevRot = base.transform.rotation;
	}

	public void ImpactDisable(float time)
	{
		impactDisabledTimer = time;
	}

	public void OverrideImpactAudioDisable(float time)
	{
		impactAudioOverrideDisableTimer = time;
	}

	public void OverrideImpactAudioPitch(float pitch, float time = 0.1f)
	{
		impactAudioPitchOverride = pitch;
		impactAudioPitchOverrideTimer = time;
	}

	private bool ImpactAudioActive()
	{
		if (audioActive)
		{
			return impactAudioOverrideDisableTimer <= 0f;
		}
		return false;
	}

	public void OverrideEnemyInvestigateDisable(float time = 0.1f)
	{
		enemyInvestigateDisableTimer = Mathf.Max(enemyInvestigateDisableTimer, time);
	}

	private void OverrideEnemyInvestigateDisableTick()
	{
		if ((bool)physGrabObject && physGrabObject.playerGrabbing.Count > 0)
		{
			enemyInvestigateDisableTimer = 0f;
		}
		if (enemyInvestigateDisableTimer > 0f)
		{
			enemyInvestigateDisableTimer = Mathf.Max(0f, enemyInvestigateDisableTimer - Time.deltaTime);
		}
	}

	private float EnemyInvestigateDisableTimeGet()
	{
		if ((bool)mineCart && mineCart.EnemyInvestigateBlocked())
		{
			return 2f;
		}
		if ((bool)physGrabObject && physGrabObject.playerGrabbing.Count > 0)
		{
			return 0f;
		}
		return enemyInvestigateDisableTimer;
	}

	public void EnemyInvestigate(float radius)
	{
		EnemyInvestigate(radius, base.transform.position);
	}

	internal void EnemyInvestigate(float radius, Vector3 position)
	{
		if (!(physGrabObject.enemyInteractTimer > 0f) && !inCart && !isCart && !(EnemyInvestigateDisableTimeGet() > 0f))
		{
			if ((bool)mineCart)
			{
				mineCart.EnemyInvestigate(position, radius);
			}
			else
			{
				EnemyDirector.instance.SetInvestigate(position, radius);
			}
		}
	}

	public void DestroyObject(bool effects = true, bool forced = false)
	{
		if ((destroyDisable && !forced) || !SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		EnemyRigidbody component = GetComponent<EnemyRigidbody>();
		if ((bool)component)
		{
			if (component.enemy.HasHealth)
			{
				component.enemy.Health.Hurt(999999, physGrabObject.centerPoint);
			}
			else
			{
				component.enemy.EnemyParent.Despawn();
			}
		}
		else if (!physGrabObject.dead)
		{
			physGrabObject.dead = true;
			if (destroyInvestigate)
			{
				EnemyInvestigate(15f, physGrabObject.centerPoint);
			}
			if (!SemiFunc.IsMultiplayer())
			{
				DestroyObjectRPC(effects);
			}
			else if (SemiFunc.IsMasterClient())
			{
				photonView.RPC("DestroyObjectRPC", RpcTarget.All, effects);
			}
		}
	}

	[PunRPC]
	public void DestroyObjectRPC(bool effects, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		physGrabObject.dead = true;
		if (effects)
		{
			GameDirector.instance.CameraImpact.ShakeDistance(10f, 1f, 6f, base.transform.position, 0.1f);
		}
		if ((bool)particles)
		{
			particles.particleSystemSmokeDisable = particleBreakSmokeDisable;
			Vector3 localScale = base.transform.localScale;
			particles.transform.parent = null;
			particles.DestroyParticles(rb ? rb.linearVelocity : previousVelocityRaw, localScale, hasFreezeFrameOnBreakParticles);
		}
		if (ImpactAudioActive() & effects)
		{
			AudioSource audioSource = impactAudio.destroy.Play(base.transform, physGrabObject.centerPoint);
			if ((bool)audioSource)
			{
				audioSource.pitch *= ImpactAudioPitch;
			}
		}
		onDestroy.Invoke();
	}

	public void BreakHeavy(Vector3 contactPoint, bool _forceBreak = false, float minimumValue = 0f)
	{
		float num = 0.1f * (1f + 9f * (100f - durability) / 100f);
		bool flag = false;
		if (isValuable || breakLogic)
		{
			float valueLost = 0f;
			if (isValuable)
			{
				valueLost = Mathf.Round(valuableObject.dollarValueOriginal * num);
				valueLost += Mathf.Round(Random.Range((0f - valueLost) * 0.1f, valueLost * 0.1f));
				if (minimumValue != 0f)
				{
					valueLost = Mathf.Max(valueLost, minimumValue);
				}
				valueLost = Mathf.Clamp(valueLost, 1f, valuableObject.dollarValueCurrent);
			}
			Break(valueLost, contactPoint, breakLevelHeavy, _forceBreak);
			flag = true;
		}
		if (isNotValuable && notValuableObject.hasHealth)
		{
			notValuableObject.Impact(ImpactState.Heavy);
			flag = true;
		}
		if (flag)
		{
			EnemyInvestigate(10f, contactPoint);
		}
		breakLevel3Cooldown = 0.6f;
		breakLevel2Cooldown = 0.4f;
		breakLevel1Cooldown = 0.3f;
	}

	public void BreakMedium(Vector3 contactPoint, bool _forceBreak = false)
	{
		float num = 0.05f * (1f + 9f * (100f - durability) / 100f);
		bool flag = false;
		if (isValuable || breakLogic)
		{
			float valueLost = 0f;
			if (isValuable)
			{
				valueLost = Mathf.Round(valuableObject.dollarValueOriginal * num);
				valueLost += Mathf.Round(Random.Range((0f - valueLost) * 0.1f, valueLost * 0.1f));
				valueLost = Mathf.Clamp(valueLost, 0f, valuableObject.dollarValueCurrent);
			}
			Break(valueLost, contactPoint, breakLevelMedium, _forceBreak);
			flag = true;
		}
		if (isNotValuable && notValuableObject.hasHealth)
		{
			notValuableObject.Impact(ImpactState.Medium);
			flag = true;
		}
		if (flag)
		{
			EnemyInvestigate(5f, contactPoint);
		}
		breakLevel2Cooldown = 0.4f;
		breakLevel1Cooldown = 0.3f;
	}

	public void BreakLight(Vector3 contactPoint, bool _forceBreak = false)
	{
		float num = 0.01f * (1f + 9f * (100f - durability) / 100f);
		bool flag = false;
		if (isValuable || breakLogic)
		{
			float valueLost = 0f;
			if (isValuable)
			{
				valueLost = Mathf.Round(valuableObject.dollarValueOriginal * num);
				valueLost += Mathf.Round(Random.Range((0f - valueLost) * 0.1f, valueLost * 0.1f));
				valueLost = Mathf.Clamp(valueLost, 0f, valuableObject.dollarValueCurrent);
			}
			Break(valueLost, contactPoint, breakLevelLight, _forceBreak);
			flag = true;
		}
		if (isNotValuable && notValuableObject.hasHealth)
		{
			notValuableObject.Impact(ImpactState.Light);
			flag = true;
		}
		if (flag)
		{
			EnemyInvestigate(3f, contactPoint);
		}
		breakLevel1Cooldown = 0.3f;
	}

	internal void Break(float valueLost, Vector3 _contactPoint, int breakLevel, bool _forceBreak = false)
	{
		bool flag = false;
		if (isValuable && (_forceBreak || (!isIndestructible && !destroyDisable)))
		{
			flag = true;
		}
		if (GameManager.instance.gameMode == 0)
		{
			BreakRPC(valueLost, _contactPoint, breakLevel, flag);
			return;
		}
		photonView.RPC("BreakRPC", RpcTarget.All, valueLost, _contactPoint, breakLevel, flag);
	}

	private void HealLogic(float healAmount, Vector3 healingPoint)
	{
		valuableObject.dollarValueCurrent += Mathf.Floor(healAmount);
		valuableObject.dollarValueCurrent = Mathf.Clamp(valuableObject.dollarValueCurrent, 0f, valuableObject.dollarValueOriginal);
	}

	public float Heal(float healPercent, Vector3 healingPoint)
	{
		float result = 0f;
		if (isValuable)
		{
			if (GameManager.Multiplayer())
			{
				if (PhotonNetwork.IsMasterClient)
				{
					float value = valuableObject.dollarValueOriginal * healPercent;
					value = Mathf.Clamp(value, 0f, valuableObject.dollarValueOriginal - valuableObject.dollarValueCurrent);
					if (value > 0f)
					{
						photonView.RPC("HealRPC", RpcTarget.All, value, healingPoint);
					}
					result = value;
				}
			}
			else
			{
				float value2 = valuableObject.dollarValueOriginal * healPercent;
				value2 = Mathf.Clamp(value2, 0f, valuableObject.dollarValueOriginal - valuableObject.dollarValueCurrent);
				if (value2 > 0f)
				{
					HealLogic(value2, healingPoint);
				}
				result = value2;
			}
		}
		return result;
	}

	public void PlayerHitDisableSet()
	{
		if (!playerHitDisable)
		{
			physGrabObject.PhysRidingDisabledSet(_state: true);
			playerHitDisable = true;
		}
		playerHitDisableTimer = 0.5f;
	}

	[PunRPC]
	private void HealRPC(float healAmount, Vector3 healingPoint, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			HealLogic(healAmount, healingPoint);
		}
	}

	private void ResetObject()
	{
		foreach (PhysGrabber item in physGrabObject.playerGrabbing.ToList())
		{
			if (!SemiFunc.IsMultiplayer())
			{
				item.ReleaseObject(photonView.ViewID);
			}
			else if (SemiFunc.IsMasterClient() && (bool)item.photonView && item.photonView.Owner != null)
			{
				item.OverrideGrabRelease(photonView.ViewID, 0.1f);
			}
		}
		rb.linearVelocity = Vector3.zero;
		rb.angularVelocity = Vector3.zero;
		valuableObject.dollarValueCurrent = valuableObject.dollarValueOriginal;
		rb.position = originalPosition;
		rb.rotation = originalRotation;
		base.transform.position = originalPosition;
		AssetManager.instance.soundUnequip.Play(originalPosition);
		BreakEffect(breakLevelLight, originalPosition);
		Vector3 position = physGrabObject.transform.TransformPoint(physGrabObject.midPointOffset);
		Object.Instantiate(AssetManager.instance.prefabTeleportEffect, position, Quaternion.identity).transform.localScale = Vector3.one * 2f;
	}

	[PunRPC]
	private void BreakRPC(float valueLost, Vector3 _contactPoint, int breakLevel, bool _loseValue, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		if (_loseValue)
		{
			if ((bool)valuableObject)
			{
				float dollarValueCurrent = valuableObject.dollarValueCurrent;
				valuableObject.dollarValueCurrent -= valueLost;
				bool flag = false;
				if (valuableObject.dollarValueCurrent < valuableObject.dollarValueOriginal * 0.15f)
				{
					if (!SemiFunc.RunIsTutorial())
					{
						DestroyObject();
					}
					else
					{
						if ((bool)particles)
						{
							particles.DestroyParticles(rb ? rb.linearVelocity : previousVelocityRaw, base.transform.localScale, hasFreezeFrameOnBreakParticles);
						}
						ResetObject();
						ImpactHeavy(1000f, _contactPoint);
					}
					flag = true;
				}
				if (flag)
				{
					valueLost = dollarValueCurrent;
				}
			}
			WorldSpaceUIParent.instance.ValueLostCreate(_contactPoint, (int)valueLost);
		}
		if (_loseValue || !valuableObject)
		{
			onAllBreaks.Invoke();
		}
		if (breakLevel == breakLevelHeavy)
		{
			if (_loseValue || !valuableObject)
			{
				onBreakHeavy.Invoke();
			}
			if ((bool)physGrabObject)
			{
				physGrabObject.heavyBreakImpulse = false;
			}
		}
		if (breakLevel == breakLevelMedium)
		{
			if (_loseValue || !valuableObject)
			{
				onBreakMedium.Invoke();
			}
			if ((bool)physGrabObject)
			{
				physGrabObject.mediumBreakImpulse = false;
			}
		}
		if (breakLevel == breakLevelLight)
		{
			if (_loseValue || !valuableObject)
			{
				onBreakLight.Invoke();
			}
			if ((bool)physGrabObject)
			{
				physGrabObject.lightBreakImpulse = false;
			}
		}
		BreakEffect(breakLevel, _contactPoint);
	}

	public void BreakEffect(int breakLevel, Vector3 contactPoint)
	{
		if (!particleDisable && (bool)particles && !particleBreakSmokeDisable)
		{
			particles.ImpactSmoke(5, contactPoint, colliderVolume);
		}
		if (breakLevel == breakLevelHeavy)
		{
			if (ImpactAudioActive() && (bool)impactAudio)
			{
				AudioSource audioSource = impactAudio.breakHeavy.Play(base.transform, contactPoint);
				if ((bool)audioSource)
				{
					audioSource.pitch *= ImpactAudioPitch;
				}
			}
			if ((bool)physGrabObject)
			{
				SemiFunc.PlayerEyesOverrideSoft(physGrabObject.centerPoint, 1f, base.gameObject, 10f);
			}
			GameDirector.instance.CameraImpact.ShakeDistance(5f, 1f, 6f, contactPoint, 0.1f);
			MaterialImpact(contactPoint, Materials.SoundType.Heavy);
		}
		if (breakLevel == breakLevelMedium)
		{
			if (ImpactAudioActive() && (bool)impactAudio)
			{
				AudioSource audioSource2 = impactAudio.breakMedium.Play(base.transform, contactPoint);
				if ((bool)audioSource2)
				{
					audioSource2.pitch *= ImpactAudioPitch;
				}
			}
			if ((bool)physGrabObject)
			{
				SemiFunc.PlayerEyesOverrideSoft(physGrabObject.centerPoint, 1f, base.gameObject, 5f);
			}
			GameDirector.instance.CameraImpact.ShakeDistance(3f, 1f, 6f, contactPoint, 0.1f);
			MaterialImpact(contactPoint, Materials.SoundType.Medium);
		}
		if (breakLevel != breakLevelLight)
		{
			return;
		}
		if (ImpactAudioActive() && (bool)impactAudio)
		{
			AudioSource audioSource3 = impactAudio.breakLight.Play(base.transform, contactPoint);
			if ((bool)audioSource3)
			{
				audioSource3.pitch *= ImpactAudioPitch;
			}
		}
		if ((bool)physGrabObject)
		{
			SemiFunc.PlayerEyesOverrideSoft(physGrabObject.centerPoint, 1f, base.gameObject, 3f);
		}
		GameDirector.instance.CameraImpact.ShakeDistance(1f, 1f, 6f, contactPoint, 0.1f);
		MaterialImpact(contactPoint, Materials.SoundType.Light);
	}

	public void ImpactHeavy(float force, Vector3 contactPoint)
	{
		if (GameManager.instance.gameMode == 0)
		{
			ImpactHeavyRPC(force, contactPoint);
		}
		else
		{
			photonView.RPC("ImpactHeavyRPC", RpcTarget.All, force, contactPoint);
		}
		physGrabObject.impactHappenedTimer = 0.1f;
		physGrabObject.impactHeavyTimer = 0.1f;
	}

	[PunRPC]
	private void ImpactHeavyRPC(float force, Vector3 contactPoint, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info) || !physGrabObject)
		{
			return;
		}
		SemiFunc.PlayerEyesOverrideSoft(physGrabObject.centerPoint, 1f, base.gameObject, 8f);
		if (ImpactAudioActive() && !isHinge && (bool)impactAudio)
		{
			float volumeMultiplier = ImpactSoundGetVolume(force, impactAudio.impactHeavy.Volume);
			AudioSource audioSource = impactAudio.impactHeavy.Play(base.transform, contactPoint, volumeMultiplier);
			if ((bool)audioSource)
			{
				audioSource.pitch *= ImpactAudioPitch;
			}
		}
		if (!particleDisable && !inCart && (bool)particles && !particleBreakSmokeDisable)
		{
			particles.ImpactSmoke(5, contactPoint, colliderVolume);
		}
		onAllImpacts.Invoke();
		onImpactHeavy.Invoke();
		EnemyInvestigate(1f, contactPoint);
		physGrabObject.impactHappenedTimer = 0.1f;
		physGrabObject.impactHeavyTimer = 0.1f;
	}

	public void ImpactMedium(float force, Vector3 contactPoint)
	{
		if (GameManager.instance.gameMode == 0)
		{
			ImpactMediumRPC(force, contactPoint);
		}
		else
		{
			photonView.RPC("ImpactMediumRPC", RpcTarget.All, force, contactPoint);
		}
		physGrabObject.impactHappenedTimer = 0.1f;
		physGrabObject.impactMediumTimer = 0.1f;
	}

	[PunRPC]
	private void ImpactMediumRPC(float force, Vector3 contactPoint, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info) || !physGrabObject)
		{
			return;
		}
		SemiFunc.PlayerEyesOverrideSoft(physGrabObject.centerPoint, 1f, base.gameObject, 5f);
		if (ImpactAudioActive() && !isHinge && (bool)impactAudio)
		{
			float volumeMultiplier = ImpactSoundGetVolume(force, impactAudio.impactMedium.Volume);
			AudioSource audioSource = impactAudio.impactMedium.Play(base.transform, contactPoint, volumeMultiplier);
			if ((bool)audioSource)
			{
				audioSource.pitch *= ImpactAudioPitch;
			}
		}
		onImpactMedium.Invoke();
		onAllImpacts.Invoke();
		if (!rb.isKinematic)
		{
			rb.angularVelocity *= 0.55f;
		}
		EnemyInvestigate(0.5f, contactPoint);
		physGrabObject.impactHappenedTimer = 0.1f;
		physGrabObject.impactMediumTimer = 0.1f;
	}

	private float ImpactSoundGetVolume(float force, float volume)
	{
		float num = Mathf.Clamp01(force * 0.01f);
		if (inCart)
		{
			num *= inCartVolumeMultiplier;
		}
		return Mathf.Clamp(num, 0.1f, 1f);
	}

	public void ImpactLight(float force, Vector3 contactPoint)
	{
		if (GameManager.instance.gameMode == 0)
		{
			ImpactLightRPC(force, contactPoint);
		}
		else
		{
			if (photonView.ViewID == 0)
			{
				return;
			}
			photonView.RPC("ImpactLightRPC", RpcTarget.All, force, contactPoint);
		}
		EnemyInvestigate(0.2f, contactPoint);
		physGrabObject.impactHappenedTimer = 0.1f;
		physGrabObject.impactLightTimer = 0.1f;
	}

	private void MaterialImpact(Vector3 _position, Materials.SoundType _type)
	{
		Materials.Instance.Impulse(_position + Vector3.up * 0.1f, Vector3.down, _type, footstep: false, footstepParticles: false, materialTrigger, Materials.HostType.Enemy);
	}

	[PunRPC]
	private void ImpactLightRPC(float force, Vector3 contactPoint, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info) || !physGrabObject)
		{
			return;
		}
		SemiFunc.PlayerEyesOverrideSoft(physGrabObject.centerPoint, 1f, base.gameObject, 3f);
		if (ImpactAudioActive() && !isHinge && (bool)impactAudio)
		{
			float num = ImpactSoundGetVolume(force, impactAudio.impactLight.Volume);
			if (inCart)
			{
				num *= inCartVolumeMultiplier;
			}
			AudioSource audioSource = impactAudio.impactLight.Play(base.transform, contactPoint, num);
			if ((bool)audioSource)
			{
				audioSource.pitch *= ImpactAudioPitch;
			}
		}
		if (!rb.isKinematic)
		{
			rb.angularVelocity *= 0.6f;
		}
		onAllImpacts.Invoke();
		onImpactLight.Invoke();
		physGrabObject.impactHappenedTimer = 0.1f;
		physGrabObject.impactLightTimer = 0.1f;
	}

	private void OnTriggerStay(Collider other)
	{
		if ((GameManager.instance.gameMode != 0 && !PhotonNetwork.IsMasterClient) || !other.CompareTag("Cart"))
		{
			return;
		}
		bool flag = true;
		if (centerPointNeedsToBeInsideCart)
		{
			Vector3 point = base.transform.TransformPoint(centerPoint);
			Collider component = other.GetComponent<Collider>();
			if ((bool)component && !component.bounds.Contains(point))
			{
				flag = false;
			}
		}
		if (flag)
		{
			PhysGrabCart componentInParent = other.GetComponentInParent<PhysGrabCart>();
			if ((bool)componentInParent)
			{
				currentCartPrev = currentCart;
				currentCart = componentInParent;
				currentCart.physGrabInCart.Add(physGrabObject);
				timerInCart = 0.1f;
			}
			else
			{
				timerInSafeArea = 0.1f;
			}
		}
	}

	private void OnCollisionStay(Collision collision)
	{
		if ((GameManager.instance.gameMode == 1 && !PhotonNetwork.IsMasterClient) || !collisionsActive || !isMoving)
		{
			return;
		}
		isCollidingTimer = 0.1f;
		if (!isHinge && !slidingDisable && !isCart && !inCart && !isCart && isValuable && valuableObject.volumeType >= ValuableVolume.Type.Medium && (bool)collision.gameObject.GetComponent<MaterialSurface>())
		{
			if (rb.linearVelocity.magnitude > slidingSpeedThreshold && (Mathf.Abs(rb.linearVelocity.x) > Mathf.Abs(rb.linearVelocity.y) || Mathf.Abs(rb.linearVelocity.z) > Mathf.Abs(rb.linearVelocity.y)))
			{
				isSliding = true;
				slidingTimer = 0.1f;
			}
			PhysGrabObject component = collision.gameObject.GetComponent<PhysGrabObject>();
			if ((bool)component && component.rb.linearVelocity.magnitude > rb.linearVelocity.magnitude * 0.8f)
			{
				isSliding = false;
			}
		}
		Vector3 zero = Vector3.zero;
		ContactPoint[] contacts = collision.contacts;
		foreach (ContactPoint contactPoint in contacts)
		{
			zero += contactPoint.point;
		}
		if (collision.contacts.Length != 0)
		{
			this.contactPoint = zero / collision.contacts.Length;
		}
		else
		{
			this.contactPoint = Vector3.zero;
		}
		PhysGrabObjectImpactDetector component2 = collision.gameObject.GetComponent<PhysGrabObjectImpactDetector>();
		PhysGrabObjectImpactDetector physGrabObjectImpactDetector = component2;
		if (!physGrabObjectImpactDetector && (bool)collision.rigidbody)
		{
			physGrabObjectImpactDetector = collision.rigidbody.GetComponent<PhysGrabObjectImpactDetector>();
		}
		if ((bool)physGrabObjectImpactDetector)
		{
			OverrideEnemyInvestigateDisable(physGrabObjectImpactDetector.EnemyInvestigateDisableTimeGet());
		}
		bool flag = false;
		bool flag2 = false;
		int num = 0;
		bool flag3 = false;
		flag3 = isCart && this.contactPoint.y < base.transform.position.y;
		if (impactHappened && (!isCart || !component2 || !component2.inCart) && !flag3)
		{
			if (impulseTimerDeactivateImpacts <= 0f)
			{
				if (impactForce > 150f && impactHeavyCooldown <= 0f)
				{
					flag2 = true;
					ImpactHeavy(impactForce, this.contactPoint);
					impactHeavyCooldown = 0.5f;
					impactMediumCooldown = 0.5f;
					impactLightCooldown = 0.5f;
				}
				if (impactForce > 80f && impactMediumCooldown <= 0f)
				{
					flag2 = true;
					ImpactMedium(impactForce, this.contactPoint);
					impactMediumCooldown = 0.5f;
					impactLightCooldown = 0.5f;
				}
				if (impactForce > 20f && impactLightCooldown <= 0f)
				{
					flag2 = true;
					ImpactLight(impactForce, this.contactPoint);
					impactLightCooldown = 0.5f;
				}
			}
			if (indestructibleSpawnTimer <= 0f)
			{
				float num2 = Mathf.Max(rb.mass, 1f);
				if (breakForce > impactLevel3 * num2 && breakLevel3Cooldown <= 0f && !inCart)
				{
					flag = true;
					num = 3;
				}
				if (breakForce > impactLevel2 * num2 && breakLevel2Cooldown <= 0f && !flag && !inCart)
				{
					flag = true;
					num = 2;
				}
				if (breakForce > impactLevel1 * num2 && breakLevel1Cooldown <= 0f && !flag && !inCart)
				{
					flag = true;
					num = 1;
				}
			}
		}
		bool flag4 = false;
		bool flag5 = false;
		if (flag && (!isEnemy || this.enemyRigidbody.enemy.IsStunned()))
		{
			flag4 = true;
		}
		if (flag2 && (!isEnemy || this.enemyRigidbody.enemy.IsStunned()))
		{
			flag4 = true;
		}
		if (flag && isBrokenHinge)
		{
			flag5 = true;
		}
		if (!canHurtLogic)
		{
			flag4 = false;
		}
		bool flag6 = false;
		if (playerHitDisable && (collision.transform.CompareTag("Player") || (bool)collision.transform.GetComponent<PlayerTumble>()))
		{
			playerHitDisableTimer = 0.5f;
		}
		if (!playerHitDisable && flag4 && (flag || (flag2 && isCart)))
		{
			bool flag7 = false;
			PlayerTumble playerTumble = null;
			if (collision.transform.CompareTag("Player"))
			{
				flag7 = true;
			}
			else
			{
				playerTumble = collision.transform.GetComponent<PlayerTumble>();
				if ((bool)playerTumble)
				{
					flag7 = true;
				}
			}
			if (flag7 && isCart)
			{
				if (physGrabObject.playerGrabbing.Count <= 0)
				{
					flag7 = false;
				}
				else if (Vector3.Distance(cart.inCart.GetComponent<BoxCollider>().ClosestPoint(collision.transform.position), collision.transform.position) < 0.01f)
				{
					flag7 = false;
				}
			}
			if (flag7)
			{
				PlayerController componentInParent = collision.transform.GetComponentInParent<PlayerController>();
				PlayerAvatar playerAvatar;
				if ((bool)playerTumble)
				{
					playerAvatar = playerTumble.playerAvatar;
				}
				else if ((bool)componentInParent)
				{
					playerAvatar = componentInParent.playerAvatarScript;
				}
				else
				{
					playerAvatar = collision.transform.GetComponentInParent<PlayerAvatar>();
					if (!playerAvatar)
					{
						playerAvatar = collision.transform.GetComponent<PlayerAvatar>();
					}
					if (!playerAvatar)
					{
						playerAvatar = collision.transform.GetComponentInChildren<PlayerAvatar>();
					}
					if (!playerAvatar)
					{
						PlayerPhysPusher component3 = collision.transform.GetComponent<PlayerPhysPusher>();
						if ((bool)component3)
						{
							playerAvatar = component3.Player;
						}
					}
				}
				bool flag8 = false;
				foreach (PhysGrabber item in physGrabObject.playerGrabbing)
				{
					if (item.playerAvatar == playerAvatar)
					{
						flag8 = true;
						break;
					}
				}
				if ((bool)playerAvatar && !flag8)
				{
					Vector3 vector = playerAvatar.PlayerVisionTarget.VisionTransform.transform.position - this.contactPoint;
					float magnitude = previousPreviousVelocityRaw.magnitude;
					Vector3 direction = Vector3.Lerp(previousPreviousVelocityRaw.normalized, vector.normalized, 0f);
					if (magnitude >= 3f)
					{
						PlayerAvatar playerAvatar2 = null;
						RaycastHit[] array = rb.SweepTestAll(direction, 1f, QueryTriggerInteraction.Collide);
						foreach (RaycastHit raycastHit in array)
						{
							playerAvatar2 = ImpactGetPlayer(raycastHit.collider, componentInParent, playerTumble);
							if (playerAvatar2 == playerAvatar)
							{
								break;
							}
						}
						if (!playerAvatar2)
						{
							Collider[] array2 = Physics.OverlapSphere(this.contactPoint, 0.2f, LayerMask.GetMask("Player"));
							foreach (Collider hit in array2)
							{
								playerAvatar2 = ImpactGetPlayer(hit, componentInParent, playerTumble);
								if (playerAvatar2 == playerAvatar)
								{
									break;
								}
							}
						}
						if (playerAvatar2 == playerAvatar)
						{
							bool flag9 = false;
							if (!playerAvatar.isTumbling)
							{
								foreach (PhysGrabObject physGrabObject in playerAvatar.physObjectFinder.physGrabObjects)
								{
									if (physGrabObject == this.physGrabObject && !physGrabObject.impactDetector.cart)
									{
										flag9 = true;
										break;
									}
								}
							}
							if (!flag9)
							{
								bool flag10 = false;
								float time = 0.1f;
								bool flag11 = isValuable;
								if (!flag11)
								{
									flag11 = this.physGrabObject.isNonValuable && this.physGrabObject.notValuableObject.hasHealth;
								}
								if (((!playerHurtDisable && !isIndestructible && !destroyDisable) & flag11) && (!isValuable || !playerAvatar.tumble.CocoonHeld()))
								{
									time = 0.15f;
									int num3 = Mathf.RoundToInt((float)(5 * num) * (rb.mass * 0.5f) * playerHurtMultiplier);
									int health = playerAvatar.playerHealth.health;
									bool num4 = health > 0 && !playerAvatar.deadSet;
									playerAvatar.playerHealth.HurtOther(num3, this.contactPoint, savingGrace: true);
									PlayerAvatar playerAvatar3 = ItemVehicle.GetSeatedDriverForPhysObject(this.physGrabObject);
									if (!playerAvatar3)
									{
										playerAvatar3 = this.physGrabObject.lastPlayerGrabbing;
									}
									if (num4 && (bool)playerAvatar3 && playerAvatar3 != playerAvatar)
									{
										int damage = Mathf.Min(num3, health);
										bool killed = num3 >= health;
										SemiFunc.PlayerShopKeeperPhysObjectHitPlayerHost(playerAvatar3, playerAvatar, damage, killed);
									}
									flag10 = true;
								}
								bool flag12 = false;
								if (isHinge)
								{
									if (magnitude >= 3f)
									{
										flag12 = true;
									}
								}
								else if (isCart)
								{
									if (magnitude >= 3f)
									{
										flag12 = true;
									}
								}
								else if (magnitude >= 6f)
								{
									flag12 = true;
								}
								if (flag10 | flag12)
								{
									if (!playerTumble)
									{
										playerTumble = playerAvatar.tumble;
									}
									playerTumble.TumbleRequest(_isTumbling: true, _playerInput: false);
									playerTumble.TumbleOverrideTime(2f);
									Vector3 force = vector.normalized * 4f * num;
									Vector3 torque = Vector3.Cross((playerAvatar.localCamera.GetOverrideTransform().position - this.contactPoint).normalized, playerAvatar.transform.forward) * 5f * force.magnitude;
									playerTumble.physGrabObject.FreezeForces(time, force, torque);
									playerAvatar.playerHealth.HurtFreezeOverride(time);
									this.physGrabObject.FreezeForces(time, Vector3.zero, Vector3.zero);
									flag6 = true;
									PlayerAvatar playerAvatar4 = ItemVehicle.GetSeatedDriverForPhysObject(this.physGrabObject);
									if (!playerAvatar4)
									{
										playerAvatar4 = this.physGrabObject.lastPlayerGrabbing;
									}
									if (!flag10 && (bool)playerAvatar4 && playerAvatar4 != playerAvatar && !playerAvatar.deadSet)
									{
										SemiFunc.PlayerShopKeeperPhysObjectHitPlayerHost(playerAvatar4, playerAvatar, 0, _killed: false);
									}
								}
							}
						}
					}
				}
			}
		}
		if ((flag4 | flag5) && !playerHurtDisable && enemyInteractionTimer <= 0f && !isIndestructible && !destroyDisable && ((isValuable || isEnemy) | flag5) && collision.transform.CompareTag("Enemy"))
		{
			EnemyRigidbody component4 = collision.transform.GetComponent<EnemyRigidbody>();
			if ((bool)component4 && component4.enemy.HasHealth && component4.enemy.Health.objectHurt && component4.enemy.Health.objectHurtDisableTimer <= 0f)
			{
				Vector3 vector2 = component4.physGrabObject.centerPoint - this.contactPoint;
				float magnitude2 = previousPreviousVelocityRaw.magnitude;
				Vector3 direction2 = Vector3.Lerp(previousPreviousVelocityRaw.normalized, vector2.normalized, 0.5f);
				if (magnitude2 > 2f)
				{
					EnemyRigidbody enemyRigidbody = null;
					RaycastHit[] array = rb.SweepTestAll(direction2, 1f, QueryTriggerInteraction.Collide);
					foreach (RaycastHit raycastHit2 in array)
					{
						enemyRigidbody = raycastHit2.transform.GetComponent<EnemyRigidbody>();
					}
					if (!enemyRigidbody)
					{
						Collider[] array2 = Physics.OverlapSphere(this.contactPoint, 0.2f, SemiFunc.LayerMaskGetPhysGrabObject());
						for (int i = 0; i < array2.Length; i++)
						{
							enemyRigidbody = array2[i].GetComponentInParent<EnemyRigidbody>();
						}
					}
					if (enemyRigidbody == component4)
					{
						flag6 = true;
						int num5 = Mathf.RoundToInt((float)(10 * num) * (rb.mass * 0.5f));
						num5 = Mathf.RoundToInt((float)num5 * component4.enemy.Health.objectHurtMultiplier);
						component4.enemy.Health.Hurt(num5, -vector2.normalized);
						if (isValuable)
						{
							float num6 = 0f;
							switch (valuableObject.volumeType)
							{
							case ValuableVolume.Type.Tiny:
								num6 = 0.2f;
								break;
							case ValuableVolume.Type.Small:
								num6 = 0.2f;
								break;
							case ValuableVolume.Type.Medium:
								num6 = 1f / 7f;
								break;
							case ValuableVolume.Type.Big:
								num6 = 0.1f;
								break;
							case ValuableVolume.Type.Wide:
								num6 = 0.1f;
								break;
							case ValuableVolume.Type.Tall:
								num6 = 0.1f;
								break;
							case ValuableVolume.Type.VeryTall:
								num6 = 0.1f;
								break;
							}
							num6 += Random.Range(-0.05f, 0.05f);
							BreakHeavy(this.contactPoint, _forceBreak: false, Mathf.CeilToInt(valuableObject.dollarValueOriginal * num6));
						}
						flag2 = false;
						flag = false;
						if (component4.enemy.Health.onObjectHurt != null)
						{
							if (this.physGrabObject.grabbedTimer > 0f)
							{
								component4.enemy.Health.onObjectHurtPhysObject = this.physGrabObject;
								component4.enemy.Health.onObjectHurtPlayer = this.physGrabObject.lastPlayerGrabbing;
							}
							else
							{
								component4.enemy.Health.onObjectHurtPhysObject = null;
								component4.enemy.Health.onObjectHurtPlayer = null;
							}
							component4.enemy.Health.onObjectHurt.Invoke();
						}
						Vector3 force2 = vector2.normalized * (2f * (float)num);
						component4.rb.AddForce(force2, ForceMode.Impulse);
						Vector3 normalized = vector2.normalized;
						Vector3 rhs = -component4.rb.transform.up;
						Vector3 torque2 = Vector3.Cross(normalized, rhs) * (2f * (float)num);
						component4.rb.AddTorque(torque2, ForceMode.Impulse);
						EnemyType type = component4.enemy.Type;
						if (isValuable)
						{
							if (component4.enemy.HasStateStunned && component4.enemy.Health.objectHurtStun)
							{
								float num7 = (valuableObject.physAttributePreset ? valuableObject.physAttributePreset.mass : 0f);
								float num8 = -1.5f;
								if (SemiFunc.MoonLevel() >= 1)
								{
									num8 = 0f;
								}
								bool flag13 = false;
								switch (type)
								{
								case EnemyType.VeryLight:
									if (num7 >= 0.5f + num8)
									{
										flag13 = true;
									}
									break;
								case EnemyType.Light:
									if (num7 >= 1f + num8)
									{
										flag13 = true;
									}
									break;
								case EnemyType.Medium:
									if (num7 >= 2f + num8)
									{
										flag13 = true;
									}
									break;
								case EnemyType.Heavy:
									if (num7 >= 3.5f + num8)
									{
										flag13 = true;
									}
									break;
								case EnemyType.VeryHeavy:
									if (num7 >= 5f + num8)
									{
										flag13 = true;
									}
									break;
								}
								if (flag13)
								{
									component4.enemy.StateStunned.Set(2f);
								}
							}
						}
						else if (isBrokenHinge)
						{
							if (type <= EnemyType.Medium && component4.enemy.HasStateStunned && component4.enemy.Health.objectHurtStun)
							{
								component4.enemy.StateStunned.Set(2f);
							}
							DestroyObject();
						}
					}
				}
			}
		}
		if (flag6)
		{
			if (!SemiFunc.IsMultiplayer())
			{
				ImpactEffectRPC(this.contactPoint);
			}
			else
			{
				photonView.RPC("ImpactEffectRPC", RpcTarget.All, this.contactPoint);
			}
		}
		if (!flag || !(this.physGrabObject.overrideDisableBreakEffectsTimer <= 0f))
		{
			return;
		}
		bool flag14 = isValuable;
		if (!flag14 && this.physGrabObject.isNonValuable && this.physGrabObject.notValuableObject.hasHealth)
		{
			flag14 = true;
		}
		if ((destroyDisable || isIndestructible || !flag14) && !indestructibleBreakEffects)
		{
			if (!flag2)
			{
				if (num == 1)
				{
					ImpactLight(impactForce, this.contactPoint);
				}
				if (num == 2)
				{
					ImpactMedium(impactForce, this.contactPoint);
				}
				if (num == 3)
				{
					ImpactHeavy(impactForce, this.contactPoint);
				}
			}
		}
		else
		{
			if (num == 1)
			{
				BreakLight(this.contactPoint);
			}
			if (num == 2)
			{
				BreakMedium(this.contactPoint);
			}
			if (num == 3)
			{
				BreakHeavy(this.contactPoint);
			}
		}
	}

	[PunRPC]
	private void ImpactEffectRPC(Vector3 _position, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			AssetManager.instance.PhysImpactEffect(_position);
		}
	}

	private PlayerAvatar ImpactGetPlayer(Collider _hit, PlayerController _playerController, PlayerTumble _playerTumble)
	{
		PlayerAvatar playerAvatar = null;
		if ((bool)_playerTumble)
		{
			PlayerTumble playerTumble = _hit.transform.GetComponent<PlayerTumble>();
			if (!playerTumble)
			{
				playerTumble = _hit.transform.GetComponentInParent<PlayerTumble>();
			}
			if ((bool)playerTumble)
			{
				return playerTumble.playerAvatar;
			}
		}
		playerAvatar = _hit.transform.GetComponentInParent<PlayerAvatar>();
		if (!playerAvatar)
		{
			playerAvatar = _hit.transform.GetComponent<PlayerAvatar>();
		}
		if (!playerAvatar)
		{
			playerAvatar = _hit.transform.GetComponentInChildren<PlayerAvatar>();
		}
		if (!playerAvatar)
		{
			PlayerPhysPusher component = _hit.transform.GetComponent<PlayerPhysPusher>();
			if ((bool)component)
			{
				playerAvatar = component.Player;
			}
		}
		if (!playerAvatar && (bool)_playerController)
		{
			PlayerController playerController = _hit.transform.GetComponentInParent<PlayerController>();
			if (!playerController && (bool)_hit.transform.GetComponentInParent<PlayerCollisionController>())
			{
				playerController = PlayerController.instance;
			}
			if ((bool)playerController)
			{
				playerAvatar = playerController.playerAvatarScript;
			}
		}
		return playerAvatar;
	}

	public void PlayerHurtMultiplier(float _multiplier, float _time)
	{
		playerHurtMultiplier = _multiplier;
		playerHurtMultiplierTimer = _time;
	}

	public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
	{
	}

	public void ChangePhysAudio(PhysAudio _physAudio)
	{
		impactAudio = _physAudio;
	}
}
