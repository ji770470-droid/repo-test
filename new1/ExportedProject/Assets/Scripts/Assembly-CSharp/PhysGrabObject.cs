using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class PhysGrabObject : MonoBehaviour, IPunObservable
{
	public bool clientNonKinematic;

	public bool overrideTagsAndLayers = true;

	[Tooltip("Only affects objects with item/valuable volumes smaller than 0.5")]
	public bool ignoreGrabPointCentering;

	internal PhotonView photonView;

	internal PhotonTransformView photonTransformView;

	[HideInInspector]
	public Rigidbody rb;

	private bool isMaster;

	internal RoomVolumeCheck roomVolumeCheck;

	internal PhysGrabObjectImpactDetector impactDetector;

	private bool hasImpactDetector;

	internal Vector3 targetPos;

	private float distance;

	internal Quaternion targetRot;

	private float angle;

	internal Vector3 grabDisplacementCurrent;

	[HideInInspector]
	public bool dead;

	[HideInInspector]
	public bool grabbed;

	[HideInInspector]
	public bool grabbedLocal;

	public bool lookedUponWhileGrabbed = true;

	public List<PhysGrabber> playerGrabbing = new List<PhysGrabber>();

	[HideInInspector]
	public bool spawned;

	internal PlayerAvatar lastPlayerGrabbing;

	internal float grabbedTimer;

	[HideInInspector]
	public bool lightBreakImpulse;

	[HideInInspector]
	public bool mediumBreakImpulse;

	[HideInInspector]
	public bool heavyBreakImpulse;

	[HideInInspector]
	public bool lightImpactImpulse;

	[HideInInspector]
	public bool mediumImpactImpulse;

	[HideInInspector]
	public bool heavyImpactImpulse;

	[HideInInspector]
	public float enemyInteractTimer;

	private float networkTrackerOverrideTimer;

	private readonly List<Collider> networkBoundsColliders = new List<Collider>();

	private readonly List<Renderer> networkBoundsRenderers = new List<Renderer>();

	internal float angularDragOriginal;

	internal float dragOriginal;

	private ValuableObject valuableObject;

	internal bool isValuable;

	internal bool isEnemy;

	internal EnemyRigidbody enemyRigidbody;

	internal bool isPlayer;

	internal bool isMelee;

	internal bool isNonValuable;

	internal NotValuableObject notValuableObject;

	internal bool isKinematic;

	[HideInInspector]
	public float massOriginal;

	private List<(Vector3 position, double timestamp)> positionBuffer = new List<(Vector3, double)>();

	private List<(Quaternion rotation, double timestamp)> rotationBuffer = new List<(Quaternion, double)>();

	private float gradualLerp;

	private Vector3 prevTargetPos;

	private Quaternion prevTargetRot;

	internal Vector3 rbVelocity = Vector3.zero;

	internal Vector3 rbAngularVelocity = Vector3.zero;

	internal Vector3 rbVelocityBeforeImpact = Vector3.zero;

	internal Vector3 currentPosition;

	internal Quaternion currentRotation;

	private bool hasHinge;

	private PhysGrabHinge hinge;

	internal float timerZeroGravity;

	private float timerAlterDrag;

	private float alterDragValue;

	private float timerAlterAngularDrag;

	private float alterAngularDragValue;

	private float timerAlterMass;

	private float alterMassValue;

	private float timerAlterMaterial;

	private float timerAlterDeactivate = -123f;

	private float overrideFragilityTimer;

	internal float overrideDisableBreakEffectsTimer;

	private bool isActive = true;

	private PhysicsMaterial alterMaterialPrevious;

	private PhysicsMaterial alterMaterialCurrent;

	[HideInInspector]
	public Vector3 midPoint;

	[HideInInspector]
	public Vector3 midPointOffset;

	private Vector3 grabRotation;

	private bool isHidden;

	internal float grabDisableTimer;

	internal float droneTargetDisableTimer;

	internal bool heldByLocalPlayer;

	private CollisionDetectionMode previousCollisionDetectionMode;

	private Camera mainCamera;

	private float timerAlterIndestructible;

	internal Transform forceGrabPoint;

	private MapCustom mapCustom;

	private bool hasMapCustom;

	private bool isCart;

	private PhysGrabCart physGrabCart;

	[HideInInspector]
	public List<Transform> colliders = new List<Transform>();

	[HideInInspector]
	public Vector3 centerPoint;

	public Vector3 camRelForward;

	public Vector3 camRelUp;

	internal bool frozen;

	private float frozenTimer;

	private Vector3 frozenPosition;

	private Quaternion frozenRotation;

	private Vector3 frozenVelocity;

	private Vector3 frozenAngularVelocity;

	private Vector3 frozenForce;

	private Vector3 frozenTorque;

	private float overrideDragGoDownTimer;

	private float overrideAngularDragGoDownTimer;

	private float overrideMassGoDownTimer;

	internal float impactHappenedTimer;

	internal float impactLightTimer;

	internal float impactMediumTimer;

	internal float impactHeavyTimer;

	internal float breakLightTimer;

	internal float breakMediumTimer;

	internal float breakHeavyTimer;

	internal bool hasNeverBeenGrabbed = true;

	[HideInInspector]
	public Vector3 boundingBox;

	internal Vector3 spawnTorque = Vector3.zero;

	private float smoothRotationDelta;

	private bool rbIsSleepingPrevious;

	private float overrideTorqueStrengthX = 1f;

	private float overrideTorqueStrengthXTimer;

	private float overrideTorqueStrengthY = 1f;

	private float overrideTorqueStrengthYTimer;

	private float overrideTorqueStrengthZ = 1f;

	private float overrideTorqueStrengthZTimer;

	private float overrideTorqueStrength = 1f;

	private float overrideTorqueStrengthTimer;

	private float overrideGrabStrength = 1f;

	private float overrideGrabStrengthTimer;

	private float overrideGrabRelativeVerticalPosition;

	private float overrideGrabRelativeVerticalPositionTimer;

	private float overrideGrabRelativeHorizontalPosition;

	private float overrideGrabRelativeHorizontalPositionTimer;

	internal bool physRidingDisabled;

	private float overrideMinTorqueStrength;

	private float overrideMinTorqueStrengthTimer;

	private float overrideMinGrabStrength;

	private float overrideMinGrabStrengthTimer;

	private bool overrideExtraGrabStrengthDisable;

	private float overrideExtraGrabStrengthDisableTimer;

	private bool overrideExtraTorqueStrengthDisable;

	private float overrideExtraTorqueStrengthDisableTimer;

	private float overrideKinematicTimer = -1234f;

	internal bool isRotating;

	private float isRotatingTimer;

	private float itemHeightY;

	private float itemWidthX;

	private float itemLengthZ;

	private float overrideKnockOutOfGrabDisableTimer;

	internal bool overrideKnockOutOfGrabDisable;

	internal bool isGun;

	internal GameObject deathPitEffect;

	internal float deathPitEffectDisableTimer;

	private float overrideGrabForceZeroTimer;

	private bool isGrabForceZero;

	internal bool hasValuableDiscoverCustom;

	internal ValuableDiscoverCustom valuableDiscoverCustom;

	private void Awake()
	{
		object[] instantiationData = GetComponent<PhotonView>().InstantiationData;
		if (instantiationData != null && instantiationData.Length >= 3)
		{
			base.transform.localScale = new Vector3((float)instantiationData[0], (float)instantiationData[1], (float)instantiationData[2]);
		}
		photonTransformView = GetComponent<PhotonTransformView>();
		if (!photonTransformView)
		{
			Debug.LogError("No Photon Transform View found on " + base.gameObject.name);
		}
		else
		{
			photonTransformView.networkThrottleDivisorGet = NetworkThrottleDivisorGet;
		}
		isPlayer = GetComponent<PlayerTumble>();
		if (isPlayer && (bool)photonTransformView)
		{
			photonTransformView.PlayerTumbleSetup();
		}
		physGrabCart = GetComponent<PhysGrabCart>();
		isCart = physGrabCart;
		forceGrabPoint = base.transform.Find("Force Grab Point");
		rb = GetComponent<Rigidbody>();
		if (massOriginal == 0f)
		{
			massOriginal = rb.mass;
		}
		rb.isKinematic = true;
		Transform transform = base.transform.Find("Center of Mass");
		if ((bool)transform)
		{
			rb.centerOfMass = transform.localPosition;
		}
		rb.interpolation = RigidbodyInterpolation.Interpolate;
		angularDragOriginal = rb.angularDamping;
		dragOriginal = rb.linearDamping;
		impactDetector = GetComponent<PhysGrabObjectImpactDetector>();
		if ((bool)impactDetector)
		{
			hasImpactDetector = true;
		}
		valuableObject = GetComponent<ValuableObject>();
		if ((bool)valuableObject)
		{
			isValuable = true;
		}
		if (isValuable)
		{
			rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
		}
		else
		{
			rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
		}
		mapCustom = GetComponent<MapCustom>();
		if ((bool)mapCustom)
		{
			hasMapCustom = true;
		}
		Transform[] componentsInParent = GetComponentsInParent<Transform>();
		foreach (Transform transform2 in componentsInParent)
		{
			if (transform2.name.Contains("debug") || transform2.name.Contains("Debug"))
			{
				spawned = true;
			}
		}
	}

	public void TurnXYZ(Quaternion turnX, Quaternion turnY, Quaternion turnZ)
	{
		Vector3 vector = turnY * Vector3.forward;
		Vector3 vector2 = turnY * Vector3.up;
		vector = turnZ * vector;
		vector2 = turnZ * vector2;
		foreach (PhysGrabber item in playerGrabbing)
		{
			item.cameraRelativeGrabbedForward = turnX * vector;
			item.cameraRelativeGrabbedUp = turnX * vector2;
		}
	}

	public void TorqueToTarget(PhysGrabber player, Quaternion target, float strength, float dampen)
	{
		if (!rb.isKinematic)
		{
			Vector3 zero = Vector3.zero;
			Vector3 forward = base.transform.forward;
			Vector3 up = base.transform.up;
			Vector3 vector = target * Vector3.forward;
			Vector3 vector2 = (player.cameraRelativeGrabbedUp = target * Vector3.up);
			player.cameraRelativeGrabbedForward = vector;
			Vector3 vector3 = Vector3.Cross(forward, vector);
			if (vector3.sqrMagnitude > 1E-08f)
			{
				float value = Vector3.Angle(forward, vector);
				zero += vector3.normalized * Mathf.Clamp(value, 0f, 60f);
			}
			Vector3 vector4 = Vector3.Cross(up, vector2);
			if (vector4.sqrMagnitude > 1E-08f)
			{
				float value2 = Vector3.Angle(up, vector2);
				zero += vector4.normalized * Mathf.Clamp(value2, 0f, 60f);
			}
			zero *= rb.mass;
			zero = Vector3.ClampMagnitude(zero, 60f).normalized;
			if (rb.mass < 1f)
			{
				zero *= 0.75f;
			}
			if (rb.linearDamping == 0f)
			{
				rb.linearDamping = 0.05f;
			}
			if (rb.angularDamping == 0f)
			{
				rb.angularDamping = 0.05f;
			}
			float num = Vector3.Angle(base.transform.forward, vector) / 180f;
			float num2 = Vector3.Angle(base.transform.up, vector2) / 180f;
			float num3 = Mathf.Clamp01(rb.mass);
			float num4 = (num + num2) * dampen * num3;
			zero *= strength;
			zero *= num4;
			Vector3 torque = zero * num3;
			rb.AddTorque(torque, ForceMode.Impulse);
		}
	}

	private void Start()
	{
		if (!SemiFunc.IsMultiplayer() && (bool)photonTransformView)
		{
			photonTransformView.enabled = false;
			photonTransformView = null;
		}
		mainCamera = Camera.main;
		enemyRigidbody = GetComponent<EnemyRigidbody>();
		if ((bool)enemyRigidbody)
		{
			isEnemy = true;
		}
		isMelee = GetComponent<ItemMelee>();
		isGun = GetComponent<ItemGun>();
		if (!isEnemy)
		{
			notValuableObject = GetComponent<NotValuableObject>();
			isNonValuable = notValuableObject;
		}
		valuableDiscoverCustom = GetComponent<ValuableDiscoverCustom>();
		if ((bool)valuableDiscoverCustom)
		{
			hasValuableDiscoverCustom = true;
		}
		Quaternion rotation = base.transform.rotation;
		base.transform.rotation = Quaternion.identity;
		Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
		Collider[] componentsInChildren = GetComponentsInChildren<Collider>();
		bool flag = false;
		Collider[] array = componentsInChildren;
		foreach (Collider collider in array)
		{
			if (!collider.isTrigger)
			{
				if (flag)
				{
					bounds.Encapsulate(collider.bounds);
					continue;
				}
				bounds = collider.bounds;
				flag = true;
			}
		}
		itemHeightY = bounds.size.y;
		itemWidthX = bounds.size.x;
		itemLengthZ = bounds.size.z;
		base.transform.rotation = rotation;
		if (flag)
		{
			boundingBox = bounds.size;
			midPointOffset = base.transform.InverseTransformPoint(bounds.center);
		}
		else
		{
			boundingBox = Vector3.one;
			Debug.LogWarning("No colliders found on the object or its children!");
		}
		int num = 0;
		PhysGrabObjectCollider[] componentsInChildren2 = GetComponentsInChildren<PhysGrabObjectCollider>();
		foreach (PhysGrabObjectCollider physGrabObjectCollider in componentsInChildren2)
		{
			colliders.Add(physGrabObjectCollider.transform);
			physGrabObjectCollider.colliderID = num;
			num++;
		}
		roomVolumeCheck = GetComponent<RoomVolumeCheck>();
		photonView = GetComponent<PhotonView>();
		hinge = GetComponent<PhysGrabHinge>();
		if ((bool)hinge)
		{
			hasHinge = true;
		}
		if (GameManager.instance.gameMode == 1)
		{
			if (PhotonNetwork.IsMasterClient)
			{
				prevTargetPos = base.transform.position;
				prevTargetRot = base.transform.rotation;
				targetPos = base.transform.position;
				targetRot = base.transform.rotation;
				isMaster = true;
			}
			if (PhotonNetwork.IsMasterClient && spawned)
			{
				photonView.TransferOwnership(PhotonNetwork.MasterClient);
			}
		}
		if (!GameManager.Multiplayer() || PhotonNetwork.IsMasterClient)
		{
			if (!GetComponent<EnemyRigidbody>())
			{
				StartCoroutine(EnableRigidbody());
			}
		}
		else
		{
			rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
		}
		if (!overrideTagsAndLayers)
		{
			return;
		}
		foreach (Transform item in base.transform)
		{
			if (!item.CompareTag("Cart") && !item.CompareTag("Grab Area") && !item.CompareTag("Wall"))
			{
				if (item.gameObject.layer != LayerMask.NameToLayer("PlayerOnlyCollision") && item.gameObject.layer != LayerMask.NameToLayer("Triggers"))
				{
					item.gameObject.tag = "Phys Grab Object";
				}
				if (item.gameObject.layer != LayerMask.NameToLayer("IgnorePhysGrab") && item.gameObject.layer != LayerMask.NameToLayer("CollisionCheck") && item.gameObject.layer != LayerMask.NameToLayer("CartWheels") && item.gameObject.layer != LayerMask.NameToLayer("PhysGrabObjectHinge") && item.gameObject.layer != LayerMask.NameToLayer("PhysGrabObjectCart") && item.gameObject.layer != LayerMask.NameToLayer("Triggers") && item.gameObject.layer != LayerMask.NameToLayer("PlayerOnlyCollision"))
				{
					item.gameObject.layer = LayerMask.NameToLayer("PhysGrabObject");
				}
			}
		}
	}

	public void OverrideFragility(float multiplier)
	{
		if ((bool)impactDetector && isValuable)
		{
			overrideFragilityTimer = 0.1f;
			impactDetector.fragilityMultiplier = multiplier;
		}
	}

	private void OverrideVariousTick()
	{
		if (overrideKnockOutOfGrabDisableTimer <= 0f)
		{
			overrideKnockOutOfGrabDisable = false;
		}
		if (overrideKnockOutOfGrabDisableTimer > 0f)
		{
			overrideKnockOutOfGrabDisableTimer -= Time.deltaTime;
		}
	}

	private void OverrideTimersTick()
	{
		if (timerAlterDeactivate > 0f)
		{
			if (isActive)
			{
				base.transform.position = AssetManager.instance.physDisabledPosition;
			}
			isActive = false;
			rb.detectCollisions = false;
			rb.isKinematic = true;
			timerAlterDeactivate -= Time.fixedDeltaTime;
		}
		else if (timerAlterDeactivate != -123f)
		{
			OverrideDeactivateReset();
		}
		if ((bool)mapCustom && hasMapCustom && !isActive)
		{
			mapCustom.Hide();
		}
		OverrideGrabRelativePositionTick();
		OverrideKinematicLogic();
		if (timerAlterMaterial <= 0f && timerAlterMaterial != -123f)
		{
			foreach (Transform collider in colliders)
			{
				if ((bool)collider)
				{
					collider.GetComponent<Collider>().material = SemiFunc.PhysicMaterialPhysGrabObject();
				}
				else
				{
					colliders.Remove(collider);
				}
			}
			timerAlterMaterial = -123f;
			alterMaterialCurrent = null;
		}
		if (timerAlterMaterial > 0f)
		{
			timerAlterMaterial -= Time.deltaTime;
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		OverrideVariousTick();
		OverrideStrengthTick();
		if (overrideMassGoDownTimer > 0f)
		{
			overrideMassGoDownTimer -= Time.deltaTime;
		}
		if (timerAlterMass <= 0f && timerAlterMass != -123f)
		{
			if (massOriginal == 0f)
			{
				massOriginal = rb.mass;
			}
			ResetMass();
		}
		if (timerAlterMass > 0f)
		{
			rb.mass = alterMassValue;
			timerAlterMass -= Time.deltaTime;
		}
		if ((bool)impactDetector)
		{
			if (overrideFragilityTimer > 0f)
			{
				overrideFragilityTimer -= Time.deltaTime;
			}
			else if (overrideFragilityTimer != -123f)
			{
				impactDetector.fragilityMultiplier = 1f;
				overrideFragilityTimer = -123f;
			}
		}
		if (overrideAngularDragGoDownTimer > 0f)
		{
			overrideAngularDragGoDownTimer -= Time.deltaTime;
		}
		if (timerAlterAngularDrag > 0f)
		{
			rb.angularDamping = alterAngularDragValue;
			timerAlterAngularDrag -= Time.deltaTime;
		}
		else if (timerAlterAngularDrag != -123f)
		{
			rb.angularDamping = angularDragOriginal;
			timerAlterAngularDrag = -123f;
			alterAngularDragValue = 0f;
		}
		if (overrideDragGoDownTimer > 0f)
		{
			overrideDragGoDownTimer -= Time.deltaTime;
		}
		if (timerAlterDrag > 0f)
		{
			rb.linearDamping = alterDragValue;
			timerAlterDrag -= Time.deltaTime;
		}
		else if (timerAlterDrag != -123f)
		{
			rb.linearDamping = dragOriginal;
			timerAlterDrag = -123f;
			alterDragValue = 0f;
		}
		if (timerAlterIndestructible > 0f)
		{
			if ((bool)impactDetector)
			{
				impactDetector.isIndestructible = true;
			}
			timerAlterIndestructible -= Time.deltaTime;
		}
		else if (timerAlterIndestructible != -123f)
		{
			ResetIndestructible();
		}
		if (timerZeroGravity > 0f)
		{
			rb.useGravity = false;
			timerZeroGravity -= Time.deltaTime;
		}
		else if (timerZeroGravity != -123f)
		{
			rb.useGravity = true;
			timerZeroGravity = -123f;
		}
		if ((hasHinge && !hinge.dead && !hinge.broken) || !rb.useGravity)
		{
			return;
		}
		if (grabbed)
		{
			if (timerAlterAngularDrag <= 0f)
			{
				rb.angularDamping = 0.5f;
			}
			if (timerAlterDrag <= 0f)
			{
				rb.linearDamping = 0.5f;
			}
		}
		else
		{
			if (timerAlterAngularDrag <= 0f)
			{
				rb.angularDamping = angularDragOriginal;
			}
			if (timerAlterDrag <= 0f)
			{
				rb.linearDamping = dragOriginal;
			}
		}
	}

	private IEnumerator EnableRigidbody()
	{
		while (!LevelGenerator.Instance.Generated)
		{
			yield return new WaitForSeconds(0.1f);
		}
		yield return new WaitForSeconds(0.1f);
		spawned = true;
		rb.isKinematic = false;
		if (spawnTorque != Vector3.zero)
		{
			rb.AddTorque(spawnTorque, ForceMode.Impulse);
		}
	}

	private void TickImpactTimers()
	{
		if (impactHappenedTimer > 0f)
		{
			impactHappenedTimer -= Time.fixedDeltaTime;
		}
		else
		{
			rbVelocityBeforeImpact = rb.linearVelocity;
		}
		if (impactLightTimer > 0f)
		{
			impactLightTimer -= Time.fixedDeltaTime;
		}
		if (impactMediumTimer > 0f)
		{
			impactMediumTimer -= Time.fixedDeltaTime;
		}
		if (impactHeavyTimer > 0f)
		{
			impactHeavyTimer -= Time.fixedDeltaTime;
		}
		if (breakLightTimer > 0f)
		{
			breakLightTimer -= Time.fixedDeltaTime;
		}
		if (breakMediumTimer > 0f)
		{
			breakMediumTimer -= Time.fixedDeltaTime;
		}
		if (breakHeavyTimer > 0f)
		{
			breakHeavyTimer -= Time.fixedDeltaTime;
		}
	}

	public void OverrideMinTorqueStrength(float value, float time = 0.1f)
	{
		overrideMinTorqueStrengthTimer = time;
		overrideMinTorqueStrength = value;
	}

	public void OverrideMinGrabStrength(float value, float time = 0.1f)
	{
		overrideMinGrabStrengthTimer = time;
		overrideMinGrabStrength = value;
	}

	public void OverrideGrabStrength(float value, float time = 0.1f)
	{
		overrideGrabStrengthTimer = time;
		overrideGrabStrength = value;
	}

	public void OverrideTorqueStrengthX(float value, float time = 0.1f)
	{
		overrideTorqueStrengthXTimer = time;
		overrideTorqueStrengthX = value;
	}

	public void OverrideTorqueStrengthY(float value, float time = 0.1f)
	{
		overrideTorqueStrengthYTimer = time;
		overrideTorqueStrengthY = value;
	}

	public void OverrideTorqueStrengthZ(float value, float time = 0.1f)
	{
		overrideTorqueStrengthZTimer = time;
		overrideTorqueStrengthZ = value;
	}

	public void OverrideTorqueStrength(float value, float time = 0.1f)
	{
		overrideTorqueStrengthTimer = time;
		overrideTorqueStrength = value;
	}

	public void OverrideExtraGrabStrengthDisable(float time = 0.1f)
	{
		overrideExtraGrabStrengthDisableTimer = time;
		overrideExtraGrabStrengthDisable = true;
	}

	public void OverrideExtraTorqueStrengthDisable(float time = 0.1f)
	{
		overrideExtraTorqueStrengthDisableTimer = time;
		overrideExtraTorqueStrengthDisable = true;
	}

	public void OverrideKnockOutOfGrabDisable(float time = 0.1f)
	{
		overrideKnockOutOfGrabDisableTimer = time;
		overrideKnockOutOfGrabDisable = true;
	}

	public void OverrideStrengthTick()
	{
		if (overrideTorqueStrengthXTimer <= 0f)
		{
			overrideTorqueStrengthX = 1f;
		}
		if (overrideTorqueStrengthXTimer > 0f)
		{
			overrideTorqueStrengthXTimer -= Time.deltaTime;
		}
		if (overrideTorqueStrengthYTimer <= 0f)
		{
			overrideTorqueStrengthY = 1f;
		}
		if (overrideTorqueStrengthYTimer > 0f)
		{
			overrideTorqueStrengthYTimer -= Time.deltaTime;
		}
		if (overrideTorqueStrengthZTimer <= 0f)
		{
			overrideTorqueStrengthZ = 1f;
		}
		if (overrideTorqueStrengthZTimer > 0f)
		{
			overrideTorqueStrengthZTimer -= Time.deltaTime;
		}
		if (overrideTorqueStrengthTimer <= 0f)
		{
			overrideTorqueStrength = 1f;
		}
		if (overrideTorqueStrengthTimer > 0f)
		{
			overrideTorqueStrengthTimer -= Time.deltaTime;
		}
		if (overrideGrabStrengthTimer <= 0f)
		{
			overrideGrabStrength = 1f;
		}
		if (overrideGrabStrengthTimer > 0f)
		{
			overrideGrabStrengthTimer -= Time.deltaTime;
		}
		if (overrideMinTorqueStrengthTimer <= 0f)
		{
			overrideMinTorqueStrength = 0f;
		}
		if (overrideMinTorqueStrengthTimer > 0f)
		{
			overrideMinTorqueStrengthTimer -= Time.deltaTime;
		}
		if (overrideMinGrabStrengthTimer <= 0f)
		{
			overrideMinGrabStrength = 0f;
		}
		if (overrideMinGrabStrengthTimer > 0f)
		{
			overrideMinGrabStrengthTimer -= Time.deltaTime;
		}
		if (overrideExtraGrabStrengthDisableTimer <= 0f)
		{
			overrideExtraGrabStrengthDisable = false;
		}
		if (overrideExtraGrabStrengthDisableTimer > 0f)
		{
			overrideExtraGrabStrengthDisable = true;
			overrideExtraGrabStrengthDisableTimer -= Time.deltaTime;
		}
		if (overrideExtraTorqueStrengthDisableTimer <= 0f)
		{
			overrideExtraTorqueStrengthDisable = false;
		}
		if (overrideExtraTorqueStrengthDisableTimer > 0f)
		{
			overrideExtraTorqueStrengthDisable = true;
			overrideExtraTorqueStrengthDisableTimer -= Time.deltaTime;
		}
	}

	public void OverrideKinematic(float _time = 0.1f)
	{
		if (_time == 0f)
		{
			overrideKinematicTimer = 0f;
			rb.isKinematic = false;
		}
		else
		{
			overrideKinematicTimer = _time;
			rb.isKinematic = true;
		}
	}

	private void OverrideKinematicLogic()
	{
		if (overrideKinematicTimer > 0f)
		{
			overrideKinematicTimer -= Time.deltaTime;
		}
		else if (overrideKinematicTimer != -1234f)
		{
			overrideKinematicTimer = -1234f;
			if (timerAlterDeactivate <= 0f)
			{
				rb.isKinematic = false;
			}
		}
	}

	private void FixedUpdate()
	{
		TickImpactTimers();
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (!rb.IsSleeping())
			{
				Debug.DrawLine(midPoint, midPoint + Vector3.up * 5f, Color.red);
			}
			if (isValuable)
			{
				if (rb.linearVelocity.magnitude > 5f)
				{
					if (rb.collisionDetectionMode != CollisionDetectionMode.ContinuousDynamic)
					{
						rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
					}
				}
				else if (rb.collisionDetectionMode != CollisionDetectionMode.Discrete)
				{
					rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
				}
			}
			rbVelocity = rb.linearVelocity;
			rbAngularVelocity = rb.angularVelocity;
			isKinematic = rb.isKinematic;
			if (!isKinematic)
			{
				float num = 40f;
				float num2 = 30f;
				Vector3 linearVelocity = rb.linearVelocity;
				if (linearVelocity.sqrMagnitude > num * num)
				{
					rb.linearVelocity = Vector3.ClampMagnitude(linearVelocity, num);
				}
				Vector3 angularVelocity = rb.angularVelocity;
				if (angularVelocity.sqrMagnitude > num2 * num2)
				{
					rb.angularVelocity = Vector3.ClampMagnitude(angularVelocity, num2);
				}
			}
		}
		if (frozenTimer > 0f)
		{
			frozenTimer -= Time.fixedDeltaTime;
			rb.MovePosition(frozenPosition);
			rb.MoveRotation(frozenRotation);
			if (!rb.isKinematic)
			{
				rb.linearVelocity = Vector3.zero;
				rbVelocity = Vector3.zero;
				rb.angularVelocity = Vector3.zero;
				rbAngularVelocity = Vector3.zero;
			}
			return;
		}
		if (frozen)
		{
			rb.AddForce(frozenVelocity, ForceMode.VelocityChange);
			rb.AddTorque(frozenAngularVelocity, ForceMode.VelocityChange);
			rb.AddForce(frozenForce, ForceMode.Impulse);
			rb.AddTorque(frozenTorque, ForceMode.Impulse);
			frozenForce = Vector3.zero;
			frozenTorque = Vector3.zero;
			frozen = false;
			return;
		}
		if (GameManager.instance.gameMode == 0 || PhotonNetwork.IsMasterClient)
		{
			rbVelocity = rb.linearVelocity;
			rbAngularVelocity = rb.angularVelocity;
		}
		if (playerGrabbing.Count > 0)
		{
			if (hasNeverBeenGrabbed)
			{
				OverrideIndestructible(0.5f);
				hasNeverBeenGrabbed = false;
			}
			grabbed = true;
			heldByLocalPlayer = false;
			if (GameManager.Multiplayer())
			{
				foreach (PhysGrabber item in playerGrabbing)
				{
					if ((bool)item && item.photonView.IsMine)
					{
						heldByLocalPlayer = true;
					}
				}
			}
			else
			{
				heldByLocalPlayer = true;
			}
		}
		else
		{
			heldByLocalPlayer = false;
			grabbed = false;
		}
		PhysicsGrabbingManipulation();
	}

	private void PhysicsGrabbingManipulation()
	{
		if (isGrabForceZero || (GameManager.Multiplayer() && !isMaster) || rb.isKinematic)
		{
			return;
		}
		Vector3 zero = Vector3.zero;
		Vector3 zero2 = Vector3.zero;
		Vector3 zero3 = Vector3.zero;
		grabDisplacementCurrent = Vector3.zero;
		Vector3 zero4 = Vector3.zero;
		playerGrabbing.RemoveAll((PhysGrabber p) => !p || !p.playerAvatar);
		int count = playerGrabbing.Count;
		float mass = rb.mass;
		BoxCollider boxCollider = (isCart ? physGrabCart.inCart.GetComponent<BoxCollider>() : null);
		foreach (PhysGrabber item in playerGrabbing)
		{
			float num = item.forceMax;
			Vector3 position = item.playerAvatar.transform.position + Vector3.up * 0.25f;
			if (item.playerAvatar.isTumbling)
			{
				position = item.playerAvatar.tumble.physGrabObject.centerPoint;
			}
			bool flag = (bool)boxCollider && Vector3.Distance(boxCollider.ClosestPoint(position), position) < 0.01f;
			if (flag)
			{
				num *= 0.25f;
			}
			item.grabbedPhysGrabObject = this;
			if (item.physGrabForcesDisabledTimer > 0f)
			{
				continue;
			}
			Vector3 physGrabPointPullerPosition = item.physGrabPointPullerPosition;
			Transform overrideTransform = item.playerAvatar.localCamera.GetOverrideTransform();
			if (overrideGrabRelativeVerticalPositionTimer != 0f)
			{
				Vector3 up = overrideTransform.up;
				physGrabPointPullerPosition += up * overrideGrabRelativeVerticalPosition;
			}
			if (overrideGrabRelativeHorizontalPositionTimer != 0f)
			{
				Vector3 right = overrideTransform.right;
				physGrabPointPullerPosition += right * overrideGrabRelativeHorizontalPosition;
			}
			Vector3 vector = Vector3.ClampMagnitude(physGrabPointPullerPosition - item.physGrabPoint.position, num) * 10f;
			vector = Vector3.ClampMagnitude(vector, num);
			Vector3 pointVelocity = rb.GetPointVelocity(item.physGrabPoint.position);
			Vector3 vector2 = Vector3.ClampMagnitude(vector * item.springConstant - pointVelocity * item.dampingConstant, num) * 2f / mass;
			float num2 = item.grabStrength;
			if (item.playerAvatar.isTumbling)
			{
				num2 = 1f;
			}
			if (overrideExtraGrabStrengthDisable)
			{
				num2 = 1f;
			}
			if (overrideMinGrabStrengthTimer > 0f)
			{
				num2 = Mathf.Max(num2, overrideMinGrabStrength + num2 / 5f);
			}
			if (overrideGrabStrengthTimer > 0f)
			{
				num2 = overrideGrabStrength;
			}
			if (item.overrideGrabStrength != -1f)
			{
				num2 = item.overrideGrabStrength;
			}
			grabDisplacementCurrent += vector * num2;
			num2 = GrabStrengthGet(num2, 30f);
			Vector3 vector3 = vector2 * num2 * item.forceConstant;
			if (hasHinge && !hinge.dead && !hinge.broken)
			{
				vector3 *= 2f;
			}
			foreach (PhysGrabObject physGrabObject in item.playerAvatar.physObjectStander.physGrabObjects)
			{
				if (physGrabObject == this && vector3.y > 0f)
				{
					vector3.y = 0f;
				}
			}
			if (flag && vector3.y > 0f)
			{
				vector3.y = 0f;
			}
			float num3 = Mathf.Min(Vector3.Distance(physGrabPointPullerPosition, item.physGrabPoint.position) * 10f, 1f);
			vector3 *= num3;
			if (!isMelee && !isGun)
			{
				float num4 = 2f * num2 * item.forceConstant * num3 / mass;
				if (hasHinge && !hinge.dead && !hinge.broken)
				{
					num4 *= 2f;
				}
				vector3 *= GrabForceScaleGet(item, num4, count);
			}
			Vector3 vector4 = Vector3.Lerp(item.currentGrabForce, vector3, 0.8f);
			item.currentGrabForce = vector3;
			if (isMelee || isGun)
			{
				vector4 /= (float)count;
			}
			if (isPlayer && item.playerAvatar.isTumbling)
			{
				item.playerAvatar.tumble.rb.AddForceAtPosition(-vector4 * item.playerAvatar.tumble.rb.mass, item.physGrabPoint.position, ForceMode.Force);
			}
			zero3 += Vector3.Cross(item.physGrabPoint.position - rb.worldCenterOfMass, vector4 * rb.mass);
			rb.AddForceAtPosition(vector4 * rb.mass, item.physGrabPoint.position, ForceMode.Force);
			zero4 += vector3;
			if (!hasHinge || hinge.dead || hinge.broken)
			{
				Quaternion quaternion = item.GamepadMeleeRotationGet() * item.physRotation;
				Vector3 vector5 = overrideTransform.TransformDirection(quaternion * item.cameraRelativeGrabbedForward);
				Vector3 vector6 = overrideTransform.TransformDirection(quaternion * item.cameraRelativeGrabbedUp);
				Quaternion quaternion2 = Quaternion.LookRotation(vector5, vector6) * Quaternion.Inverse(rb.rotation);
				Vector3 vector7 = new Vector3(quaternion2.x, quaternion2.y, quaternion2.z);
				float magnitude = vector7.magnitude;
				if (magnitude > 0f)
				{
					float num5 = 2f * Mathf.Atan2(magnitude, Mathf.Abs(quaternion2.w));
					zero2 += vector7 * (num5 * Mathf.Sign(quaternion2.w) / (magnitude * (float)count));
				}
				Vector3 currentTorqueForce = GrabTorqueGet(item, base.transform.rotation, vector5, vector6);
				Vector3 vector8 = Vector3.Lerp(item.currentTorqueForce, currentTorqueForce, 0.9f);
				item.currentTorqueForce = currentTorqueForce;
				if (isMelee || isGun)
				{
					vector8 /= (float)count;
				}
				if (isRotating)
				{
					zero += vector8 * (item.mouseTurningVelocity.magnitude / 100f);
				}
				else
				{
					zero += vector8;
				}
			}
		}
		if (zero.magnitude > 0f)
		{
			if (isCart)
			{
				zero.z = 0f;
				zero.x = 0f;
			}
			zero = GrabTorqueStableGet(zero, zero2, zero3);
			rb.AddTorque(zero, ForceMode.Acceleration);
			rb.angularVelocity *= 0.8f;
		}
		if (zero4.magnitude > 0f)
		{
			rb.linearVelocity *= 0.98f;
		}
	}

	internal Vector3 GrabTorqueGet(PhysGrabber player, Quaternion rotation, Vector3 worldForward, Vector3 worldUp)
	{
		float mass = rb.mass;
		Vector3 vector = rotation * Vector3.forward;
		Vector3 vector2 = rotation * Vector3.up;
		Vector3 zero = Vector3.zero;
		float num = player.grabStrength;
		Vector3 vector3 = Vector3.Cross(vector, worldForward);
		if (vector3.sqrMagnitude > 0f)
		{
			zero += vector3 / vector3.magnitude * Mathf.Min(GrabAngleGet(vector, worldForward), 60f);
		}
		Vector3 vector4 = Vector3.Cross(vector2, worldUp);
		if (vector4.sqrMagnitude > 0f)
		{
			zero += vector4 / vector4.magnitude * Mathf.Min(GrabAngleGet(vector2, worldUp), 60f);
		}
		zero = Vector3.ClampMagnitude(zero, 60f).normalized;
		zero *= overrideTorqueStrength;
		if (player.mouseTurningVelocity.magnitude > 0.1f && massOriginal > 1f)
		{
			float num2 = Mathf.Max(mass, 0.1f);
			float num3 = 2f / num2;
			float num4 = 1f + boundingBox.magnitude;
			num3 += num4;
			if (num3 < 1f)
			{
				num3 = 1f;
			}
			if (num3 > 10f)
			{
				num3 = 10f;
			}
			zero *= num3;
		}
		float num5 = Mathf.Clamp01(mass);
		if (mass > 1f)
		{
			num5 *= 0.9f;
		}
		float num6 = GrabAngleGet(rotation * Vector3.forward, worldForward) / 180f;
		float num7 = GrabAngleGet(rotation * Vector3.up, worldUp) / 180f;
		float num8 = num6 + num7;
		zero *= num8 * 15f * num5 * Time.fixedDeltaTime;
		Quaternion quaternion = Quaternion.LookRotation(worldForward, worldUp);
		Vector3 vector5 = Quaternion.Inverse(rotation) * zero;
		float num9 = overrideTorqueStrengthX;
		float num10 = overrideTorqueStrengthY;
		float num11 = overrideTorqueStrengthZ;
		if (num9 > 1f)
		{
			num9 *= num8;
		}
		if (num10 > 1f)
		{
			num10 *= num8;
		}
		if (num11 > 1f)
		{
			num11 *= num8;
		}
		vector5.x *= num9;
		vector5.y *= num10;
		vector5.z *= num11;
		zero = rotation * vector5;
		Vector3 vector6 = zero * num5;
		if (overrideExtraTorqueStrengthDisable)
		{
			num = 1f;
		}
		if (player.playerAvatar.isTumbling)
		{
			num = 1f;
		}
		if (overrideMinTorqueStrengthTimer > 0f)
		{
			num = Mathf.Max(num, overrideMinTorqueStrength + num / 5f);
		}
		if (num < overrideTorqueStrength)
		{
			num = overrideTorqueStrength;
		}
		num = GrabStrengthGet(num, float.PositiveInfinity);
		if (isRotating)
		{
			num *= 5f;
		}
		Quaternion quaternion2 = quaternion * Quaternion.Inverse(rotation);
		float num12 = Mathf.Min(2f * Mathf.Atan2(new Vector3(quaternion2.x, quaternion2.y, quaternion2.z).magnitude, Mathf.Abs(quaternion2.w)) * 57.29578f / 30f, 1f);
		float num13 = num + 10f;
		Vector3 result = vector6 * num13 * num12;
		float num14 = Mathf.Max(mass * 30f, 1f);
		num14 = num14 / 7f * mass * 6f;
		num14 /= 1f + num;
		if (!isMelee)
		{
			float num15 = itemHeightY * itemHeightY;
			if (num15 > 10f)
			{
				num15 *= 2.5f;
			}
			float num16 = itemWidthX * itemWidthX;
			float num17 = itemLengthZ * itemLengthZ;
			float num18 = (num15 + num16 + num17) * 4f;
			float num19 = 1f + num18;
			num19 /= 1f + num;
			result /= num19;
		}
		result *= 6500f / num14;
		if (impactDetector.isEnemy && !impactDetector.enemyRigidbody.enemy.IsStunned())
		{
			result *= 0.25f;
		}
		return result;
	}

	private float GrabStrengthGet(float strength, float dividerLimit)
	{
		float num = ((rb.mass < 2f) ? 7f : 20f);
		float num2 = 1f + num * 0.5f;
		for (int i = 0; i < 3; i++)
		{
			float num3 = 1f / (1f + num2);
			float num4 = num2 - 1f + num3 * num3 - num * 0.5f;
			num2 -= num4 / (1f - 2f * num3 * num3 * num3);
		}
		float num5 = Mathf.Min(strength, num2);
		float t = Mathf.Min((num5 - 1f) / num, 0.9f);
		float num6 = Mathf.Lerp(num5, num5 / (1f + num5), t);
		float num7 = Mathf.Lerp(t: Mathf.Min((strength - 1f) / num, 0.9f), a: strength, b: strength / (1f + Mathf.Min(strength, dividerLimit)));
		return Mathf.Max(num6, num7);
	}

	private static float GrabAngleGet(Vector3 from, Vector3 to)
	{
		return Mathf.Atan2(Vector3.Cross(from, to).magnitude, Vector3.Dot(from, to)) * 57.29578f;
	}

	private float GrabForceScaleGet(PhysGrabber player, float gain, int grabbers)
	{
		Vector3 vector = Quaternion.Inverse(rb.rotation * rb.inertiaTensorRotation) * (player.physGrabPoint.position - rb.worldCenterOfMass);
		Vector3 inertiaTensor = rb.inertiaTensor;
		Vector3 vector2 = new Vector3((inertiaTensor.x > 0f) ? (rb.mass / inertiaTensor.x) : 0f, (inertiaTensor.y > 0f) ? (rb.mass / inertiaTensor.y) : 0f, (inertiaTensor.z > 0f) ? (rb.mass / inertiaTensor.z) : 0f);
		float num = vector.y * vector.y * vector2.z + vector.z * vector.z * vector2.y;
		float num2 = vector.x * vector.x * vector2.z + vector.z * vector.z * vector2.x;
		float num3 = vector.x * vector.x * vector2.y + vector.y * vector.y * vector2.x;
		float num4 = vector.x * vector.y * vector2.z;
		float num5 = vector.x * vector.z * vector2.y;
		float num6 = vector.y * vector.z * vector2.x;
		float num7 = num + num2 + num3;
		float num8 = num * num + num2 * num2 + num3 * num3 + 2f * (num4 * num4 + num5 * num5 + num6 * num6);
		float num9 = 1f + 0.5f * (num7 + Mathf.Sqrt(Mathf.Max(0f, 2f * num8 - num7 * num7)));
		float fixedDeltaTime = Time.fixedDeltaTime;
		float num10 = gain * num9 * (float)grabbers * (player.dampingConstant * fixedDeltaTime + player.springConstant * 20f * fixedDeltaTime * fixedDeltaTime);
		return 1f / Mathf.Max(1f, num10);
	}

	private Vector3 GrabTorqueStableGet(Vector3 torque, Vector3 rotationError, Vector3 pullTorque)
	{
		float fixedDeltaTime = Time.fixedDeltaTime;
		float num = Mathf.Clamp01(1f - rb.angularDamping * fixedDeltaTime);
		if (num <= 0.0001f)
		{
			return torque;
		}
		float magnitude = torque.magnitude;
		if (magnitude <= 0.0001f)
		{
			return torque;
		}
		Vector3 rhs = torque / magnitude;
		float num2 = Mathf.Max(0f, Vector3.Dot(rotationError, rhs));
		Quaternion quaternion = rb.rotation * rb.inertiaTensorRotation;
		Vector3 vector = Quaternion.Inverse(quaternion) * pullTorque;
		Vector3 inertiaTensor = rb.inertiaTensor;
		Vector3 vector2 = quaternion * new Vector3((inertiaTensor.x > 0f) ? (vector.x / inertiaTensor.x) : 0f, (inertiaTensor.y > 0f) ? (vector.y / inertiaTensor.y) : 0f, (inertiaTensor.z > 0f) ? (vector.z / inertiaTensor.z) : 0f);
		float num3 = 2f * magnitude / Mathf.Max(num2, 0.0001f);
		float num4 = num3 * fixedDeltaTime * fixedDeltaTime * num;
		Vector3 vector3 = (rb.angularVelocity * 0.8f + vector2 * fixedDeltaTime) * num;
		Vector3 vector4 = Quaternion.Inverse(rb.rotation) * (vector3 * (num3 * fixedDeltaTime));
		if (overrideTorqueStrengthX == 0f)
		{
			vector4.x = 0f;
		}
		if (overrideTorqueStrengthY == 0f)
		{
			vector4.y = 0f;
		}
		if (overrideTorqueStrengthZ == 0f)
		{
			vector4.z = 0f;
		}
		Vector3 result = (torque - rb.rotation * vector4) / (1f + num4);
		if (isCart)
		{
			result.x = 0f;
			result.z = 0f;
		}
		return result;
	}

	public void OverrideGrabVerticalPosition(float pos)
	{
		overrideGrabRelativeVerticalPosition = pos;
		overrideGrabRelativeVerticalPositionTimer = 0.1f;
	}

	public void OverrideGrabHorizontalPosition(float pos)
	{
		overrideGrabRelativeHorizontalPosition = pos;
		overrideGrabRelativeHorizontalPositionTimer = 0.1f;
	}

	private void OverrideGrabRelativePositionTick()
	{
		if (overrideGrabRelativeHorizontalPositionTimer <= 0f)
		{
			overrideGrabRelativeHorizontalPosition = 0f;
		}
		if (overrideGrabRelativeHorizontalPositionTimer > 0f)
		{
			overrideGrabRelativeHorizontalPositionTimer -= Time.deltaTime;
		}
		if (overrideGrabRelativeVerticalPositionTimer <= 0f)
		{
			overrideGrabRelativeVerticalPosition = 0f;
		}
		if (overrideGrabRelativeVerticalPositionTimer > 0f)
		{
			overrideGrabRelativeVerticalPositionTimer -= Time.deltaTime;
		}
	}

	public void OverrideZeroGravity(float time = 0.1f)
	{
		timerZeroGravity = time;
	}

	public void OverrideDrag(float value, float time = 0.1f)
	{
		timerAlterDrag = time;
		if (alterDragValue <= value)
		{
			alterDragValue = value;
			overrideDragGoDownTimer = 0.1f;
		}
		else if (overrideDragGoDownTimer <= 0f)
		{
			alterDragValue = value;
		}
	}

	public void OverrideAngularDrag(float value, float time = 0.1f)
	{
		timerAlterAngularDrag = time;
		if (alterAngularDragValue <= value)
		{
			alterAngularDragValue = value;
			overrideAngularDragGoDownTimer = 0.1f;
		}
		else if (overrideAngularDragGoDownTimer <= 0f)
		{
			alterAngularDragValue = value;
		}
	}

	public void OverrideIndestructible(float time = 0.1f)
	{
		timerAlterIndestructible = time;
	}

	public void OverrideDeactivate(float time = 0.1f)
	{
		timerAlterDeactivate = time;
		rb.isKinematic = true;
		if (SemiFunc.IsMasterClientOrSingleplayer() && base.transform.position != AssetManager.instance.physDisabledPosition)
		{
			Teleport(AssetManager.instance.physDisabledPosition, Quaternion.identity);
		}
	}

	public void OverrideDeactivateReset()
	{
		isActive = true;
		rb.detectCollisions = true;
		if (spawned)
		{
			rb.isKinematic = false;
		}
		timerAlterDeactivate = -123f;
	}

	public void OverrideBreakEffects(float _time)
	{
		overrideDisableBreakEffectsTimer = _time;
	}

	public void OverrideMaterial(PhysicsMaterial material, float time = 0.1f)
	{
		if (alterMaterialCurrent != alterMaterialPrevious || alterMaterialCurrent == null)
		{
			alterMaterialPrevious = alterMaterialCurrent;
			foreach (Transform collider in colliders)
			{
				if ((bool)collider)
				{
					Collider component = collider.GetComponent<Collider>();
					if ((bool)component)
					{
						component.material = material;
					}
				}
				else
				{
					colliders.Remove(collider);
				}
			}
		}
		alterMaterialCurrent = material;
		timerAlterMaterial = time;
	}

	public void ResetIndestructible()
	{
		if ((bool)impactDetector)
		{
			impactDetector.isIndestructible = false;
		}
		timerAlterIndestructible = -123f;
	}

	public void SetPositionLogic(Vector3 _position, Quaternion _rotation)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && _position == AssetManager.instance.physDisabledPosition)
		{
			ItemDrone[] array = Object.FindObjectsByType<ItemDrone>(FindObjectsSortMode.None);
			foreach (ItemDrone itemDrone in array)
			{
				if (itemDrone.magnetActive && !(itemDrone.magnetTargetPhysGrabObject != this))
				{
					itemDrone.MagnetActiveToggle(toggleBool: false);
				}
			}
		}
		if (SemiFunc.IsMultiplayer())
		{
			photonTransformView.Teleport(_position, _rotation);
			return;
		}
		base.transform.position = _position;
		base.transform.rotation = _rotation;
		rb.position = _position;
		rb.rotation = _rotation;
	}

	[PunRPC]
	private void SetPositionRPC(Vector3 position, Quaternion rotation, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (isPlayer)
		{
			PlayerTumble component = GetComponent<PlayerTumble>();
			if (!component || !component.playerAvatar || !SemiFunc.MasterAndOwnerOnlyRPC(_info, component.playerAvatar.photonView))
			{
				return;
			}
		}
		else if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		if (float.IsFinite(position.x) && float.IsFinite(position.y) && float.IsFinite(position.z) && float.IsFinite(rotation.x) && float.IsFinite(rotation.y) && float.IsFinite(rotation.z) && float.IsFinite(rotation.w))
		{
			SetPositionLogic(position, rotation);
		}
	}

	public void Teleport(Vector3 position, Quaternion rotation)
	{
		if (SemiFunc.IsMultiplayer() && !SemiFunc.IsMasterClient())
		{
			if (isPlayer)
			{
				PlayerTumble component = GetComponent<PlayerTumble>();
				if ((bool)component && (bool)component.playerAvatar && component.playerAvatar.photonView.IsMine)
				{
					photonView.RPC("SetPositionRPC", RpcTarget.MasterClient, position, rotation);
				}
			}
		}
		else
		{
			SetPositionLogic(position, rotation);
		}
	}

	public void OverrideMass(float value, float time = 0.1f)
	{
		timerAlterMass = time;
		if (alterMassValue <= value)
		{
			alterMassValue = value;
			overrideMassGoDownTimer = 0.1f;
		}
		else if (overrideMassGoDownTimer <= 0f)
		{
			alterMassValue = value;
		}
	}

	public void DeathPitEffectCreate()
	{
		if (!(deathPitEffectDisableTimer > 0f))
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("DeathPitEffectCreateRPC", RpcTarget.All);
			}
			else
			{
				DeathPitEffectCreateRPC();
			}
		}
	}

	[PunRPC]
	private void DeathPitEffectCreateRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		if (!deathPitEffect || deathPitEffect.GetComponent<DeathPitSaveEffect>().timeCurrent <= 0f)
		{
			if (isEnemy)
			{
				deathPitEffect = Object.Instantiate(AssetManager.instance.deathPitSaveEffect, enemyRigidbody.transform);
				deathPitEffect.transform.position = enemyRigidbody.enemy.CenterTransform.position;
			}
			else
			{
				deathPitEffect = Object.Instantiate(AssetManager.instance.deathPitSaveEffect, centerPoint, base.transform.rotation, base.transform);
			}
			deathPitEffect.GetComponent<DeathPitSaveEffect>().Setup(this);
		}
		else
		{
			deathPitEffect.GetComponent<DeathPitSaveEffect>().Reset();
		}
	}

	public void DisableDeathPitEffect(float _time)
	{
		deathPitEffectDisableTimer = _time;
	}

	private void DeathPitEffectUnparent()
	{
		if ((bool)deathPitEffect)
		{
			deathPitEffect.transform.parent = null;
			DeathPitSaveEffect component = deathPitEffect.GetComponent<DeathPitSaveEffect>();
			component.timeCurrent = 0f;
			component.enabled = true;
		}
	}

	public void ResetMass()
	{
		rb.mass = massOriginal;
		timerAlterMass = -123f;
		alterMassValue = 0f;
	}

	internal bool GrabHoldRotationTryGet(PhysGrabber player, Quaternion rotation, Vector3 grabPosition, out Quaternion holdRotation)
	{
		holdRotation = rotation;
		if (!rb.useGravity || !player.physGrabPoint || isCart || (hasHinge && !hinge.dead && !hinge.broken))
		{
			return true;
		}
		Vector3 vector = Vector3.Cross(grabPosition - rb.worldCenterOfMass, Physics.gravity * rb.mass / Mathf.Max(1, playerGrabbing.Count));
		Quaternion quaternion = rotation * rb.inertiaTensorRotation;
		Vector3 vector2 = Quaternion.Inverse(quaternion) * vector;
		Vector3 inertiaTensor = rb.inertiaTensor;
		Vector3 vector3 = quaternion * new Vector3((inertiaTensor.x > 0f) ? (vector2.x / inertiaTensor.x) : 0f, (inertiaTensor.y > 0f) ? (vector2.y / inertiaTensor.y) : 0f, (inertiaTensor.z > 0f) ? (vector2.z / inertiaTensor.z) : 0f);
		if (vector3.sqrMagnitude < 0.0001f)
		{
			return true;
		}
		Vector3 vector4 = vector3.normalized * 2f;
		Vector3 axis = Vector3.zero;
		float sqrMagnitude = vector3.sqrMagnitude;
		for (int i = 0; i < 12; i++)
		{
			Vector3 vector5 = GrabHoldTorqueGet(player, rotation, vector4);
			Vector3 vector6 = vector3 - vector5;
			if (vector6.sqrMagnitude < sqrMagnitude)
			{
				sqrMagnitude = vector6.sqrMagnitude;
				axis = vector4;
			}
			if (vector6.sqrMagnitude < 0.0001f)
			{
				break;
			}
			Vector3 lhs = (GrabHoldTorqueGet(player, rotation, vector4 + Vector3.right * 0.1f) - vector5) * 10f;
			Vector3 lhs2 = (GrabHoldTorqueGet(player, rotation, vector4 + Vector3.up * 0.1f) - vector5) * 10f;
			Vector3 rhs = (GrabHoldTorqueGet(player, rotation, vector4 + Vector3.forward * 0.1f) - vector5) * 10f;
			Vector3 rhs2 = Vector3.Cross(lhs2, rhs);
			float num = Vector3.Dot(lhs, rhs2);
			if (Mathf.Abs(num) < 0.0001f)
			{
				break;
			}
			Vector3 vector7 = new Vector3(Vector3.Dot(vector6, rhs2), Vector3.Dot(lhs, Vector3.Cross(vector6, rhs)), Vector3.Dot(lhs, Vector3.Cross(lhs2, vector6))) / num;
			for (int j = 0; j < 6; j++)
			{
				Vector3 vector8 = Vector3.ClampMagnitude(vector4 + vector7, 25f);
				if ((vector3 - GrabHoldTorqueGet(player, rotation, vector8)).sqrMagnitude < vector6.sqrMagnitude)
				{
					vector4 = vector8;
					break;
				}
				vector7 *= 0.5f;
			}
		}
		if (sqrMagnitude > Mathf.Max(0.0001f, vector3.sqrMagnitude * 0.0025f))
		{
			return false;
		}
		holdRotation = Quaternion.AngleAxis(axis.magnitude, axis) * rotation;
		return true;
	}

	private Vector3 GrabHoldTorqueGet(PhysGrabber player, Quaternion rotation, Vector3 correction)
	{
		Quaternion quaternion = Quaternion.AngleAxis(correction.magnitude, correction) * rotation;
		return GrabTorqueGet(player, rotation, quaternion * Vector3.forward, quaternion * Vector3.up);
	}

	internal void RotationRelease()
	{
		isRotating = false;
		isRotatingTimer = 0f;
	}

	private void IsRotatingTimer()
	{
		if (isRotatingTimer <= 0f)
		{
			isRotating = false;
		}
		if (isRotatingTimer > 0f)
		{
			isRotatingTimer -= Time.deltaTime;
		}
	}

	private void ClientVelocitySync()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() && (bool)photonTransformView)
		{
			rbVelocity = photonTransformView.receivedVelocity;
			rbAngularVelocity = photonTransformView.receivedAngularVelocity;
			isKinematic = photonTransformView.receivedRigidbodyKinematic;
			if ((bool)impactDetector)
			{
				impactDetector.isSliding = photonTransformView.receivedSliding;
			}
		}
	}

	public void NetworkTrackerOverride(float _time = 0.3f)
	{
		networkTrackerOverrideTimer = Mathf.Max(networkTrackerOverrideTimer, _time);
	}

	private bool NetworkBoundsAdd(Bounds _addBounds, ref Bounds _bounds, ref bool _hasBounds)
	{
		if (!float.IsFinite(_addBounds.center.x) || !float.IsFinite(_addBounds.center.y) || !float.IsFinite(_addBounds.center.z) || !float.IsFinite(_addBounds.extents.x) || !float.IsFinite(_addBounds.extents.y) || !float.IsFinite(_addBounds.extents.z))
		{
			return false;
		}
		if (_hasBounds)
		{
			_bounds.Encapsulate(_addBounds);
		}
		else
		{
			_bounds = _addBounds;
			_hasBounds = true;
		}
		return true;
	}

	private bool NetworkBoundsGet(out Vector3 _center, out float _radius)
	{
		_center = base.transform.position;
		_radius = 0f;
		Bounds _bounds = default;
		bool _hasBounds = false;
		networkBoundsColliders.Clear();
		GetComponentsInChildren(includeInactive: false, networkBoundsColliders);
		foreach (Collider networkBoundsCollider in networkBoundsColliders)
		{
			if ((bool)networkBoundsCollider && networkBoundsCollider.enabled && networkBoundsCollider.gameObject.activeInHierarchy && !networkBoundsCollider.isTrigger && !NetworkBoundsAdd(networkBoundsCollider.bounds, ref _bounds, ref _hasBounds))
			{
				return false;
			}
		}
		networkBoundsRenderers.Clear();
		GetComponentsInChildren(includeInactive: false, networkBoundsRenderers);
		foreach (Renderer networkBoundsRenderer in networkBoundsRenderers)
		{
			if ((bool)networkBoundsRenderer && networkBoundsRenderer.enabled && networkBoundsRenderer.gameObject.activeInHierarchy && !NetworkBoundsAdd(networkBoundsRenderer.bounds, ref _bounds, ref _hasBounds))
			{
				return false;
			}
		}
		if (!_hasBounds)
		{
			return false;
		}
		_center = _bounds.center;
		_radius = _bounds.extents.magnitude;
		if (float.IsFinite(_center.x) && float.IsFinite(_center.y) && float.IsFinite(_center.z) && float.IsFinite(_radius))
		{
			return _radius >= 0f;
		}
		return false;
	}

	private bool NetworkGrabActiveGet()
	{
		if (grabbed || grabbedLocal || playerGrabbing.Count > 0)
		{
			return true;
		}
		if (!GameDirector.instance || GameDirector.instance.PlayerList == null)
		{
			return false;
		}
		foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
		{
			PhysGrabber physGrabber = (player ? player.physGrabber : null);
			if ((bool)physGrabber && physGrabber.grabbed && physGrabber.grabbedPhysGrabObject == this)
			{
				return true;
			}
		}
		return false;
	}

	private void NetworkThrottleTick()
	{
		if (SemiFunc.IsMultiplayer() && PhotonNetwork.IsMasterClient && (bool)photonTransformView)
		{
			photonTransformView.networkSliding = (bool)impactDetector && impactDetector.isSliding;
			if (networkTrackerOverrideTimer > 0f)
			{
				networkTrackerOverrideTimer = Mathf.Max(0f, networkTrackerOverrideTimer - Time.deltaTime);
			}
		}
	}

	private int NetworkThrottleDivisorGet()
	{
		if (!this || !base.isActiveAndEnabled || !SemiFunc.IsMultiplayer() || !PhotonNetwork.IsMasterClient)
		{
			return 1;
		}
		if (!photonTransformView || isPlayer || isEnemy || NetworkGrabActiveGet())
		{
			return 1;
		}
		SemiFunc.NetworkThrottleSendViewpointsTick();
		if (!SemiFunc.NetworkThrottleReady())
		{
			return 1;
		}
		if (enemyInteractTimer > 0f || ((bool)valuableObject && valuableObject.discovered) || hasMapCustom || (hasValuableDiscoverCustom && valuableDiscoverCustom.hasCustomMap) || networkTrackerOverrideTimer > 0f || photonTransformView.InterestGroupOverrideActive() || SemiFunc.NetworkInterestExtractionExempt(centerPoint))
		{
			return 1;
		}
		if (SemiFunc.NetworkThrottleDivisor(base.transform.position, _physObject: true) == 1)
		{
			return 1;
		}
		if (!NetworkBoundsGet(out var _center, out var _radius))
		{
			return 1;
		}
		return SemiFunc.NetworkThrottleDivisor(_center, _physObject: true, _radius);
	}

	private void Update()
	{
		ClientVelocitySync();
		NetworkThrottleTick();
		if (grabbed)
		{
			for (int i = 0; i < playerGrabbing.Count; i++)
			{
				if (playerGrabbing[i].isRotating)
				{
					isRotating = true;
					isRotatingTimer = 0.1f;
				}
				if (!playerGrabbing[i] || !playerGrabbing[i].grabbed)
				{
					playerGrabbing.RemoveAt(i);
					i--;
				}
			}
		}
		IsRotatingTimer();
		midPoint = base.transform.TransformPoint(midPointOffset);
		OverrideTimersTick();
		OverrideGrabForceZeroTick();
		if (playerGrabbing.Count > 0)
		{
			lastPlayerGrabbing = playerGrabbing[playerGrabbing.Count - 1].playerAvatar;
			grabbedTimer = 3f;
		}
		else if ((bool)lastPlayerGrabbing)
		{
			grabbedTimer -= Time.deltaTime;
			if (grabbedTimer <= 0f)
			{
				lastPlayerGrabbing = null;
			}
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (enemyInteractTimer > 0f)
			{
				enemyInteractTimer -= Time.deltaTime;
				if (playerGrabbing.Count > 0)
				{
					enemyInteractTimer = 0f;
				}
			}
			if (hasImpactDetector && !impactDetector.isIndestructible)
			{
				if (heavyImpactImpulse)
				{
					impactDetector.ImpactHeavy(150f, centerPoint);
					heavyImpactImpulse = false;
				}
				if (mediumImpactImpulse)
				{
					impactDetector.ImpactMedium(80f, centerPoint);
					mediumImpactImpulse = false;
				}
				if (lightImpactImpulse)
				{
					impactDetector.ImpactLight(20f, centerPoint);
					lightImpactImpulse = false;
				}
				if (heavyBreakImpulse)
				{
					if (isValuable || isNonValuable)
					{
						impactDetector.BreakHeavy(centerPoint);
					}
					else
					{
						impactDetector.Break(0f, centerPoint, impactDetector.breakLevelHeavy);
					}
					heavyBreakImpulse = false;
				}
				if (mediumBreakImpulse)
				{
					if (isValuable || isNonValuable)
					{
						impactDetector.BreakMedium(centerPoint);
					}
					else
					{
						impactDetector.Break(0f, centerPoint, impactDetector.breakLevelMedium);
					}
					mediumBreakImpulse = false;
				}
				if (lightBreakImpulse)
				{
					if (isValuable || isNonValuable)
					{
						impactDetector.BreakLight(centerPoint);
					}
					else
					{
						impactDetector.Break(0f, centerPoint, impactDetector.breakLevelLight);
					}
					lightBreakImpulse = false;
				}
			}
			else
			{
				lightBreakImpulse = false;
				mediumBreakImpulse = false;
				heavyBreakImpulse = false;
			}
			if (overrideDisableBreakEffectsTimer > 0f)
			{
				overrideDisableBreakEffectsTimer -= Time.deltaTime;
			}
			if (dead && playerGrabbing.Count == 0)
			{
				DestroyPhysGrabObject();
			}
		}
		if (grabDisableTimer > 0f)
		{
			grabDisableTimer -= Time.deltaTime;
		}
		if (droneTargetDisableTimer > 0f)
		{
			droneTargetDisableTimer -= Time.deltaTime;
		}
		if (deathPitEffectDisableTimer > 0f)
		{
			deathPitEffectDisableTimer -= Time.deltaTime;
		}
		centerPoint = midPoint;
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !(base.transform.position.y < -50f))
		{
			return;
		}
		if (impactDetector.destroyDisable)
		{
			if (impactDetector.destroyDisableTeleport && (bool)TruckSafetySpawnPoint.instance)
			{
				Teleport(TruckSafetySpawnPoint.instance.transform.position, TruckSafetySpawnPoint.instance.transform.rotation);
			}
		}
		else
		{
			impactDetector.DestroyObject();
		}
	}

	public void EnemyInteractTimeSet()
	{
		enemyInteractTimer = 10f;
	}

	internal void FreezeForcesReset()
	{
		frozenTimer = 0f;
		frozen = false;
		frozenVelocity = Vector3.zero;
		frozenAngularVelocity = Vector3.zero;
		frozenForce = Vector3.zero;
		frozenTorque = Vector3.zero;
	}

	public void FreezeForces(float _time, Vector3 _force, Vector3 _torque)
	{
		if ((bool)rb && !rb.isKinematic)
		{
			frozenTimer = _time;
			if (!frozen)
			{
				frozenPosition = base.transform.position;
				frozenRotation = base.transform.rotation;
				frozenVelocity = rb.linearVelocity;
				frozenAngularVelocity = rb.angularVelocity;
				frozenForce = Vector3.zero;
				frozenTorque = Vector3.zero;
				frozen = true;
			}
			frozenForce += _force;
			frozenTorque += _torque;
			rb.linearVelocity = Vector3.zero;
			rb.angularVelocity = Vector3.zero;
		}
	}

	private void OnDestroy()
	{
		if ((bool)photonTransformView)
		{
			photonTransformView.networkThrottleDivisorGet = null;
			photonTransformView.ThrottleDivisorSet(1);
		}
		if (RoundDirector.instance.dollarHaulList.Contains(base.gameObject))
		{
			RoundDirector.instance.dollarHaulList.Remove(base.gameObject);
		}
		DeathPitEffectUnparent();
	}

	public void DestroyPhysGrabObject()
	{
		if (GameManager.instance.gameMode == 0)
		{
			Object.Destroy(base.gameObject);
		}
		else if (photonView.ViewID != 0 && PhotonNetwork.IsMasterClient)
		{
			if (photonView.ViewID == photonView.InstantiationId && photonView.IsMine)
			{
				PhotonNetwork.Destroy(base.gameObject);
			}
			else
			{
				photonView.RPC("DestroyPhysGrabObjectRPC", RpcTarget.All);
			}
		}
	}

	[PunRPC]
	private void DestroyPhysGrabObjectRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			Object.Destroy(base.gameObject);
		}
	}

	private void OnDisable()
	{
		RoundDirector.instance.PhysGrabObjectRemove(this);
	}

	private void OnEnable()
	{
		RoundDirector.instance.PhysGrabObjectAdd(this);
	}

	public void GrabStarted(PhysGrabber player)
	{
		if (grabbedLocal)
		{
			return;
		}
		grabbedLocal = true;
		if (GameManager.instance.gameMode == 0)
		{
			if (!playerGrabbing.Contains(player))
			{
				playerGrabbing.Add(player);
				if (SemiFunc.GameEventIsHalloween() && TryGetComponent<ExtractionHalloweenContact>(out var component))
				{
					component.InteractionRegister();
				}
			}
		}
		else
		{
			photonView.RPC("GrabStartedRPC", RpcTarget.MasterClient, player.photonView.ViewID);
		}
	}

	public void GrabEnded(PhysGrabber player)
	{
		if (!grabbedLocal)
		{
			return;
		}
		grabbedLocal = false;
		if (GameManager.instance.gameMode == 0)
		{
			Throw(player);
			if (playerGrabbing.Contains(player))
			{
				playerGrabbing.Remove(player);
			}
		}
		else
		{
			photonView.RPC("GrabEndedRPC", RpcTarget.MasterClient, player.photonView.ViewID);
		}
	}

	public void GrabLink(int playerPhotonID, int colliderID, Vector3 point, Vector3 cameraRelativeGrabbedForward, Vector3 cameraRelativeGrabbedUp, int _grabRevision)
	{
		if (photonView.ViewID != 0)
		{
			photonView.RPC("GrabLinkRPC", RpcTarget.All, playerPhotonID, colliderID, point, cameraRelativeGrabbedForward, cameraRelativeGrabbedUp, _grabRevision);
		}
	}

	[PunRPC]
	private void GrabLinkRPC(int playerPhotonID, int colliderID, Vector3 point, Vector3 cameraRelativeGrabbedForward, Vector3 cameraRelativeGrabbedUp, int _grabRevision, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		PhotonView photonView = PhotonView.Find(playerPhotonID);
		if (!photonView)
		{
			return;
		}
		PhysGrabber component = photonView.GetComponent<PhysGrabber>();
		if ((bool)component && SemiFunc.OwnerOnlyRPC(_info, component.photonView) && _grabRevision > 0)
		{
			if (!component.isLocal && component.grabRevision != _grabRevision)
			{
				component.physGrabPointPullerPosition = point;
				component.physGrabPointPuller.position = point;
				component.currentGrabForce = Vector3.zero;
				component.currentTorqueForce = Vector3.zero;
			}
			component.grabRevision = _grabRevision;
			component.physGrabPoint.position = point;
			component.localGrabPosition = base.transform.InverseTransformPoint(point);
			component.grabbedObjectTransform = base.transform;
			component.grabbedPhysGrabObjectColliderID = colliderID;
			component.grabbedPhysGrabObjectCollider = FindColliderFromID(colliderID)?.GetComponent<Collider>();
			component.prevGrabbed = component.grabbed;
			component.grabbed = true;
			component.grabbedObject = rb;
			component.grabbedPhysGrabObject = this;
			if ((bool)photonTransformView)
			{
				photonTransformView.ThrottleDivisorSet(1);
			}
			Transform overrideTransform = component.playerAvatar.localCamera.GetOverrideTransform();
			if (playerGrabbing.Count != 0)
			{
				component.cameraRelativeGrabbedForward = overrideTransform.InverseTransformDirection(base.transform.forward);
				component.cameraRelativeGrabbedUp = overrideTransform.InverseTransformDirection(base.transform.up);
			}
			else
			{
				component.cameraRelativeGrabbedForward = overrideTransform.InverseTransformDirection(base.transform.forward);
				component.cameraRelativeGrabbedUp = overrideTransform.InverseTransformDirection(base.transform.up);
				camRelForward = base.transform.InverseTransformDirection(base.transform.forward);
				camRelUp = base.transform.InverseTransformDirection(base.transform.up);
			}
			component.cameraRelativeGrabbedForward = component.cameraRelativeGrabbedForward.normalized;
			component.cameraRelativeGrabbedUp = component.cameraRelativeGrabbedUp.normalized;
			if (component.photonView.IsMine && this.photonView.ViewID != 0)
			{
				Vector3 localGrabPosition = component.localGrabPosition;
				this.photonView.RPC("GrabPointSyncRPC", RpcTarget.All, playerPhotonID, localGrabPosition);
			}
		}
	}

	[PunRPC]
	private void GrabPointSyncRPC(int playerPhotonID, Vector3 localPointInBox, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		PhysGrabber physGrabber = PhotonView.Find(playerPhotonID)?.GetComponent<PhysGrabber>();
		if ((bool)physGrabber && SemiFunc.OwnerOnlyRPC(_info, physGrabber.photonView))
		{
			physGrabber.localGrabPosition = localPointInBox;
		}
	}

	[PunRPC]
	private void GrabStartedRPC(int playerPhotonID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		PhysGrabber physGrabber = PhotonView.Find(playerPhotonID)?.GetComponent<PhysGrabber>();
		if ((bool)physGrabber && SemiFunc.OwnerOnlyRPC(_info, physGrabber.photonView) && !playerGrabbing.Contains(physGrabber))
		{
			photonView.RPC("GrabPlayerAddRPC", RpcTarget.All, playerPhotonID);
		}
	}

	[PunRPC]
	private void GrabPlayerAddRPC(int photonViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		PhysGrabber physGrabber = PhotonView.Find(photonViewID)?.GetComponent<PhysGrabber>();
		if ((bool)physGrabber)
		{
			playerGrabbing.Add(physGrabber);
			if (SemiFunc.GameEventIsHalloween() && TryGetComponent<ExtractionHalloweenContact>(out var component))
			{
				component.InteractionRegister();
			}
			if ((bool)photonTransformView)
			{
				photonTransformView.ThrottleDivisorSet(1);
			}
		}
	}

	[PunRPC]
	private void GrabPlayerRemoveRPC(int photonViewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			PhysGrabber physGrabber = PhotonView.Find(photonViewID)?.GetComponent<PhysGrabber>();
			if ((bool)physGrabber)
			{
				playerGrabbing.Remove(physGrabber);
			}
		}
	}

	private void Throw(PhysGrabber player)
	{
		float num = Mathf.Max(rb.mass * 1.5f, 1f);
		Vector3 force = Vector3.ClampMagnitude(player.physGrabPointPullerPosition - player.physGrabPoint.position, player.forceMax) * num;
		force *= 0.5f + player.throwStrength;
		rb.AddForce(force, ForceMode.Impulse);
	}

	[PunRPC]
	private void GrabEndedRPC(int playerPhotonID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		PhysGrabber physGrabber = PhotonView.Find(playerPhotonID)?.GetComponent<PhysGrabber>();
		if ((bool)physGrabber && SemiFunc.OwnerOnlyRPC(_info, physGrabber.photonView))
		{
			Throw(physGrabber);
			physGrabber.prevGrabbed = physGrabber.grabbed;
			physGrabber.grabbed = false;
			if (playerGrabbing.Contains(physGrabber))
			{
				photonView.RPC("GrabPlayerRemoveRPC", RpcTarget.All, playerPhotonID);
			}
		}
	}

	public void PhysRidingDisabledSet(bool _state)
	{
		if (!SemiFunc.IsMultiplayer())
		{
			PhysRidingDisabledRPC(_state);
			return;
		}
		photonView.RPC("PhysRidingDisabledRPC", RpcTarget.All, _state);
	}

	[PunRPC]
	private void PhysRidingDisabledRPC(bool _state, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			physRidingDisabled = _state;
		}
	}

	public void OnPhotonSerializeView(PhotonStream _stream, PhotonMessageInfo _info)
	{
	}

	public Transform FindColliderFromID(int colliderID)
	{
		foreach (Transform collider in colliders)
		{
			if (collider.GetComponent<PhysGrabObjectCollider>().colliderID == colliderID)
			{
				return collider;
			}
		}
		return null;
	}

	public void OverrideGrabForceZero()
	{
		isGrabForceZero = true;
		overrideGrabForceZeroTimer = 0.1f;
	}

	public void OverrideGrabDisable(float _time = 0.1f)
	{
		grabDisableTimer = _time;
	}

	public void OverrideDroneTargetDisable(float _time = 0.1f)
	{
		droneTargetDisableTimer = _time;
	}

	private void OverrideGrabForceZeroTick()
	{
		if (overrideGrabForceZeroTimer <= 0f)
		{
			isGrabForceZero = false;
		}
		if (overrideGrabForceZeroTimer > 0f)
		{
			overrideGrabForceZeroTimer -= Time.deltaTime;
		}
	}
}
