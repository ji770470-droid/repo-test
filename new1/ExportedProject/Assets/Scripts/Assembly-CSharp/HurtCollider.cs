using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

public class HurtCollider : MonoBehaviour
{
	public enum BreakImpact
	{
		None = 0,
		Light = 1,
		Medium = 2,
		Heavy = 3,
		Special = 4
	}

	public enum TorqueAxis
	{
		up = 0,
		down = 1,
		left = 2,
		right = 3,
		forward = 4,
		back = 5
	}

	public enum HitType
	{
		Player = 0,
		PhysObject = 1,
		Enemy = 2
	}

	public class Hit
	{
		public HitType hitType;

		public GameObject hitObject;

		public float cooldown;
	}

	public bool playerLogic = true;

	[Space]
	public bool playerKill = true;

	public int playerDamage = 10;

	public float playerDamageCooldown = 0.25f;

	public float playerHitForce;

	public bool playerRayCast;

	public float playerTumbleForce;

	public float playerTumbleTorque;

	public TorqueAxis playerTumbleTorqueAxis = TorqueAxis.down;

	public float playerTumbleTime;

	public float playerStunTime;

	public float playerTumbleImpactHurtTime;

	public int playerTumbleImpactHurtDamage;

	public float playerTumbleEnemyHurtDisableTime;

	public bool playerHitFullRuckus;

	public bool physLogic = true;

	[Space]
	public bool physDestroy = true;

	public bool physHingeDestroy = true;

	public bool physHingeBreak;

	public bool physReleaseGrab;

	public BreakImpact physImpact = BreakImpact.Medium;

	public float physDamageCooldown = 0.25f;

	public float physHitForce;

	public float physHitTorque;

	public bool physRayCast;

	public bool enemyLogic = true;

	public Enemy enemyHost;

	[Space]
	[FormerlySerializedAs("enemyDespawn")]
	public bool enemyKill = true;

	public bool enemyStun = true;

	public float enemyStunTime = 2f;

	public EnemyType enemyStunType = EnemyType.Medium;

	public float enemyFreezeTime = 0.1f;

	[Space]
	public BreakImpact enemyImpact = BreakImpact.Medium;

	public int enemyDamage;

	public float enemyDamageCooldown = 0.25f;

	public float enemyHitForce;

	public float enemyHitTorque;

	public bool enemyRayCast;

	public bool enemyHitTriggers = true;

	internal bool addRuckusOnPhysHit;

	internal bool addRuckusOnVehicleImpactPlayerHit;

	private Dictionary<PlayerAvatar, float> vehicleImpactRuckusCooldowns = new Dictionary<PlayerAvatar, float>();

	public bool deathPit;

	[Range(0f, 180f)]
	public float hitSpread = 180f;

	public List<PhysGrabObject> ignoreObjects = new List<PhysGrabObject>();

	public List<PlayerAvatar> ignorePlayers = new List<PlayerAvatar>();

	internal bool ignoreLocalPlayer;

	internal bool detectionOnly;

	internal Vector2 horizontalVerticalHitForce;

	public bool hasTimer;

	public float timer = 0.2f;

	public bool destroyOnTimerEnd;

	public bool hasCustomRaycastPosition;

	public Vector3 customRaycastPosition;

	private float timerOriginal;

	public UnityEvent onImpactAny;

	public UnityEvent onImpactPlayer;

	internal PlayerAvatar onImpactPlayerAvatar;

	public UnityEvent onImpactPhysObject;

	public UnityEvent onImpactEnemy;

	internal Enemy onImpactEnemyEnemy;

	private Collider Collider;

	private BoxCollider BoxCollider;

	private SphereCollider SphereCollider;

	private bool ColliderIsBox = true;

	private LayerMask LayerMask;

	private LayerMask RayMask;

	internal List<Hit> hits = new List<Hit>();

	private bool colliderCheckRunning;

	private bool cooldownLogicRunning;

	internal bool keepHitCooldownsOnDisable;

	private float hitCooldownPausedTime = -1f;

	internal PlayerAvatar playerCausingHurt;

	internal PlayerAvatar playerCausingHurtOverride;

	private PhysGrabObject parentPhysGrabObject;

	private float enemyInvestigateDisableTimer;

	private Vector3 applyForce;

	private Vector3 applyTorque;

	private void Awake()
	{
		BoxCollider = GetComponent<BoxCollider>();
		if (!BoxCollider)
		{
			SphereCollider = GetComponent<SphereCollider>();
			Collider = SphereCollider;
			ColliderIsBox = false;
		}
		else
		{
			Collider = BoxCollider;
		}
		Collider.isTrigger = true;
		timerOriginal = timer;
		LayerMask = (int)SemiFunc.LayerMaskGetPhysGrabObject() + LayerMask.GetMask("Player") + LayerMask.GetMask("Default") + LayerMask.GetMask("Enemy");
		RayMask = LayerMask.GetMask("Default", "PhysGrabObjectHinge");
		parentPhysGrabObject = GetComponentInParent<PhysGrabObject>();
	}

	private void OnEnable()
	{
		HitCooldownsResume();
		if (!colliderCheckRunning)
		{
			colliderCheckRunning = true;
			StartCoroutine(ColliderCheck());
		}
	}

	private void OnDisable()
	{
		enemyInvestigateDisableTimer = 0f;
		StopAllCoroutines();
		colliderCheckRunning = false;
		cooldownLogicRunning = false;
		if (keepHitCooldownsOnDisable)
		{
			hitCooldownPausedTime = Time.time;
		}
		else
		{
			hits.Clear();
		}
		vehicleImpactRuckusCooldowns.Clear();
	}

	private void HasTimerLogic()
	{
		if (!hasTimer)
		{
			return;
		}
		if (timer <= 0f)
		{
			if (destroyOnTimerEnd)
			{
				Object.Destroy(base.gameObject);
			}
			else
			{
				base.gameObject.SetActive(value: false);
				timer = timerOriginal;
			}
		}
		if (timer > 0f)
		{
			timer -= Time.deltaTime;
		}
	}

	private void HitCooldownsResume()
	{
		if (!keepHitCooldownsOnDisable || hitCooldownPausedTime < 0f)
		{
			return;
		}
		float num = Mathf.Max(0f, Time.time - hitCooldownPausedTime);
		hitCooldownPausedTime = -1f;
		for (int num2 = hits.Count - 1; num2 >= 0; num2--)
		{
			Hit hit = hits[num2];
			hit.cooldown -= num;
			if (!hit.hitObject || hit.cooldown <= 0f)
			{
				hits.RemoveAt(num2);
			}
		}
		if (hits.Count > 0 && !cooldownLogicRunning)
		{
			cooldownLogicRunning = true;
			StartCoroutine(CooldownLogic());
		}
	}

	private IEnumerator CooldownLogic()
	{
		while (hits.Count > 0)
		{
			for (int i = 0; i < hits.Count; i++)
			{
				Hit hit = hits[i];
				hit.cooldown -= Time.deltaTime;
				if (hit.cooldown <= 0f)
				{
					hits.RemoveAt(i);
					i--;
				}
			}
			yield return null;
		}
		cooldownLogicRunning = false;
	}

	private bool CanHit(GameObject hitObject, float cooldown, bool raycast, Vector3 hitPosition, HitType hitType)
	{
		foreach (Hit hit2 in hits)
		{
			if (hit2.hitObject == hitObject)
			{
				return false;
			}
		}
		Hit hit = new Hit();
		hit.hitObject = hitObject;
		hit.cooldown = cooldown;
		hit.hitType = hitType;
		hits.Add(hit);
		if (!cooldownLogicRunning)
		{
			StartCoroutine(CooldownLogic());
			cooldownLogicRunning = true;
		}
		if (raycast)
		{
			Vector3 vector = Collider.bounds.center;
			if (hasCustomRaycastPosition)
			{
				vector = base.transform.TransformPoint(customRaycastPosition);
			}
			Vector3 normalized = (hitPosition - vector).normalized;
			float maxDistance = Vector3.Distance(hitPosition, vector);
			RaycastHit[] array = Physics.RaycastAll(vector, normalized, maxDistance, RayMask, QueryTriggerInteraction.Collide);
			for (int i = 0; i < array.Length; i++)
			{
				RaycastHit raycastHit = array[i];
				if (raycastHit.collider.gameObject.CompareTag("Wall"))
				{
					PhysGrabObject componentInParent = hitObject.GetComponentInParent<PhysGrabObject>();
					PhysGrabObject componentInParent2 = raycastHit.collider.gameObject.GetComponentInParent<PhysGrabObject>();
					if (!componentInParent || componentInParent != componentInParent2)
					{
						return false;
					}
				}
			}
		}
		return true;
	}

	private IEnumerator ColliderCheck()
	{
		yield return null;
		while (!LevelGenerator.Instance || !LevelGenerator.Instance.Generated)
		{
			yield return new WaitForSeconds(0.1f);
		}
		while (true)
		{
			if ((bool)playerCausingHurtOverride)
			{
				playerCausingHurt = playerCausingHurtOverride;
			}
			else if ((bool)parentPhysGrabObject)
			{
				PlayerAvatar seatedDriverForPhysObject = ItemVehicle.GetSeatedDriverForPhysObject(parentPhysGrabObject);
				if ((bool)seatedDriverForPhysObject)
				{
					playerCausingHurt = seatedDriverForPhysObject;
				}
				else if ((bool)parentPhysGrabObject.lastPlayerGrabbing)
				{
					playerCausingHurt = parentPhysGrabObject.lastPlayerGrabbing;
				}
			}
			Collider[] array;
			if (ColliderIsBox)
			{
				Vector3 center = base.transform.TransformPoint(BoxCollider.center);
				Vector3 vector = new Vector3(base.transform.lossyScale.x * BoxCollider.size.x, base.transform.lossyScale.y * BoxCollider.size.y, base.transform.lossyScale.z * BoxCollider.size.z);
				array = Physics.OverlapBox(center, vector * 0.5f, base.transform.rotation, LayerMask, QueryTriggerInteraction.Collide);
			}
			else
			{
				Vector3 center2 = Collider.bounds.center;
				float radius = base.transform.lossyScale.x * SphereCollider.radius;
				array = Physics.OverlapSphere(center2, radius, LayerMask, QueryTriggerInteraction.Collide);
			}
			if (array.Length != 0)
			{
				Collider[] array2 = array;
				foreach (Collider collider in array2)
				{
					if (playerLogic && playerDamageCooldown > 0f && collider.gameObject.CompareTag("Player"))
					{
						PlayerAvatar playerAvatar = collider.gameObject.GetComponentInParent<PlayerAvatar>();
						if (!playerAvatar)
						{
							PlayerController componentInParent = collider.gameObject.GetComponentInParent<PlayerController>();
							if ((bool)componentInParent)
							{
								playerAvatar = componentInParent.playerAvatarScript;
							}
						}
						if ((bool)playerAvatar)
						{
							PlayerHurt(playerAvatar);
						}
					}
					if (!(enemyDamageCooldown > 0f) && !(physDamageCooldown > 0f) && !(playerDamageCooldown > 0f))
					{
						continue;
					}
					if (collider.gameObject.CompareTag("Phys Grab Object"))
					{
						PhysGrabObject componentInParent2 = collider.gameObject.GetComponentInParent<PhysGrabObject>();
						if (ignoreObjects.Contains(componentInParent2) || !componentInParent2 || (componentInParent2.impactDetector.isCart && (deathPit || !componentInParent2.impactDetector.cart) && collider.transform.parent.gameObject.name != "Phys Object Collider"))
						{
							continue;
						}
						bool flag = false;
						PlayerTumble componentInParent3 = collider.gameObject.GetComponentInParent<PlayerTumble>();
						if ((bool)componentInParent3)
						{
							flag = true;
						}
						if ((playerLogic && playerDamageCooldown > 0f) & flag)
						{
							PlayerHurt(componentInParent3.playerAvatar);
						}
						if (!SemiFunc.IsMasterClientOrSingleplayer())
						{
							continue;
						}
						EnemyRigidbody enemyRigidbody = null;
						if (enemyLogic && !flag)
						{
							enemyRigidbody = collider.gameObject.GetComponentInParent<EnemyRigidbody>();
							EnemyHurtRigidbody(enemyRigidbody, componentInParent2);
						}
						if (physLogic && !enemyRigidbody && !flag && physDamageCooldown > 0f && CanHit(componentInParent2.gameObject, physDamageCooldown, physRayCast, componentInParent2.centerPoint, HitType.PhysObject))
						{
							bool flag2 = false;
							PhysGrabObjectImpactDetector componentInParent4 = collider.gameObject.GetComponentInParent<PhysGrabObjectImpactDetector>();
							if ((bool)componentInParent4)
							{
								if (enemyInvestigateDisableTimer > 0f)
								{
									componentInParent4.OverrideEnemyInvestigateDisable(enemyInvestigateDisableTimer);
								}
								if (physHingeDestroy)
								{
									PhysGrabHinge component = componentInParent2.GetComponent<PhysGrabHinge>();
									if ((bool)component)
									{
										component.DestroyHinge();
										flag2 = true;
									}
								}
								else if (physHingeBreak)
								{
									PhysGrabHinge component2 = componentInParent2.GetComponent<PhysGrabHinge>();
									if ((bool)component2 && (bool)component2.joint)
									{
										component2.joint.breakForce = 0f;
										component2.joint.breakTorque = 0f;
									}
								}
								if (!flag2)
								{
									if (physDestroy)
									{
										if (!componentInParent4.destroyDisable)
										{
											PhysGrabHinge component3 = componentInParent2.GetComponent<PhysGrabHinge>();
											if ((bool)component3)
											{
												component3.DestroyHinge();
											}
											else
											{
												componentInParent4.DestroyObject();
											}
										}
										else
										{
											PhysObjectHurt(componentInParent2, BreakImpact.Heavy, 50f, 30f, apply: true, destroyLaunch: true);
										}
										flag2 = true;
									}
									else if ((bool)componentInParent2)
									{
										if (physReleaseGrab)
										{
											foreach (PhysGrabber item in componentInParent2.playerGrabbing.ToList())
											{
												if (!SemiFunc.IsMultiplayer())
												{
													item.ReleaseObject(componentInParent2.photonView.ViewID, 0.25f);
												}
												else
												{
													item.OverrideGrabRelease(componentInParent2.photonView.ViewID, 0.25f);
												}
											}
										}
										if (PhysObjectHurt(componentInParent2, physImpact, physHitForce, physHitTorque, apply: true, destroyLaunch: false))
										{
											flag2 = true;
										}
									}
								}
							}
							if (flag2)
							{
								onImpactAny?.Invoke();
								onImpactPhysObject?.Invoke();
								if (addRuckusOnPhysHit && (bool)playerCausingHurt)
								{
									SemiFunc.PlayerShopKeeperMeleePhysHitHost(playerCausingHurt);
								}
							}
						}
						if (playerTumbleTime >= 2f && (playerTumbleTorque > 20f || playerTumbleForce > 20f || playerDamage > 30))
						{
							ItemVehicle component4 = componentInParent2.GetComponent<ItemVehicle>();
							if ((bool)component4)
							{
								component4.TumbleVehicle(playerTumbleTime / 2f);
							}
						}
					}
					else
					{
						if (!SemiFunc.IsMasterClientOrSingleplayer() || !enemyLogic)
						{
							continue;
						}
						Enemy componentInParent5 = collider.gameObject.GetComponentInParent<Enemy>();
						if ((bool)componentInParent5 && !componentInParent5.HasRigidbody && CanHit(componentInParent5.gameObject, enemyDamageCooldown, enemyRayCast, componentInParent5.transform.position, HitType.Enemy) && EnemyHurt(componentInParent5))
						{
							onImpactAny?.Invoke();
							onImpactEnemyEnemy = componentInParent5;
							onImpactEnemy?.Invoke();
						}
						if (!enemyHitTriggers)
						{
							continue;
						}
						EnemyParent componentInParent6 = collider.gameObject.GetComponentInParent<EnemyParent>();
						if ((bool)componentInParent6)
						{
							EnemyRigidbody componentInChildren = componentInParent6.GetComponentInChildren<EnemyRigidbody>();
							if ((bool)componentInChildren)
							{
								EnemyHurtRigidbody(componentInChildren, componentInChildren.physGrabObject);
							}
						}
					}
				}
			}
			yield return new WaitForSeconds(0.05f);
		}
	}

	private void EnemyHurtRigidbody(EnemyRigidbody _enemyRigidbody, PhysGrabObject _physGrabObject)
	{
		if (enemyDamageCooldown > 0f && (bool)_enemyRigidbody && CanHit(_physGrabObject.gameObject, enemyDamageCooldown, enemyRayCast, _physGrabObject.centerPoint, HitType.Enemy) && EnemyHurt(_enemyRigidbody.enemy))
		{
			onImpactAny?.Invoke();
			onImpactEnemyEnemy = _enemyRigidbody.enemy;
			onImpactEnemy?.Invoke();
		}
	}

	private bool EnemyHurt(Enemy _enemy)
	{
		if (_enemy == enemyHost)
		{
			return false;
		}
		if (!enemyLogic)
		{
			return false;
		}
		bool flag = false;
		if (deathPit)
		{
			if (SemiFunc.MoonLevel() < 2 || !_enemy.HasHealth)
			{
				enemyKill = true;
			}
			else
			{
				enemyKill = false;
				if (_enemy.Health.deathPitCooldown <= 0f)
				{
					int damage = 120;
					if (SemiFunc.MoonLevel() == 3)
					{
						damage = 80;
					}
					else if (SemiFunc.MoonLevel() >= 4)
					{
						damage = 40;
					}
					_enemy.Health.Hurt(damage, base.transform.forward);
					_enemy.Health.DeathPitCooldown();
					_enemy.StateStunned.Set(5f);
					if (_enemy.HasRigidbody)
					{
						PhysObjectHurt(_enemy.Rigidbody.physGrabObject, BreakImpact.Heavy, 0.1f, 0.1f, apply: false, destroyLaunch: true, _enemy);
						_enemy.Rigidbody.FreezeForces(applyForce * 10f, applyTorque * 10f);
						_enemy.Freeze(0.2f);
					}
				}
			}
		}
		if (enemyKill)
		{
			if (_enemy.HasHealth)
			{
				_enemy.Health.Hurt(_enemy.Health.healthCurrent, base.transform.forward);
			}
			else if (_enemy.HasStateDespawn)
			{
				_enemy.EnemyParent.SpawnedTimerSet(0f);
				_enemy.CurrentState = EnemyState.Despawn;
				flag = true;
			}
		}
		if (!flag && !deathPit)
		{
			if (enemyStun && _enemy.HasStateStunned && _enemy.Type <= enemyStunType)
			{
				_enemy.StateStunned.Set(enemyStunTime);
			}
			if (enemyFreezeTime > 0f)
			{
				_enemy.Freeze(enemyFreezeTime);
			}
			if (_enemy.HasRigidbody)
			{
				bool apply = true;
				if (enemyFreezeTime > 0f)
				{
					apply = false;
				}
				PhysObjectHurt(_enemy.Rigidbody.physGrabObject, enemyImpact, enemyHitForce, enemyHitTorque, apply, destroyLaunch: false);
				if (enemyFreezeTime > 0f)
				{
					_enemy.Rigidbody.FreezeForces(applyForce, applyTorque);
				}
			}
			if (enemyDamage > 0 && _enemy.HasHealth)
			{
				_enemy.Health.Hurt(enemyDamage, applyForce.normalized);
			}
		}
		return true;
	}

	private void Update()
	{
		OverrideEnemyInvestigateDisableTick();
		HasTimerLogic();
		VehicleImpactRuckusCooldownTick();
	}

	public void OverrideEnemyInvestigateDisable(float time = 0.1f)
	{
		enemyInvestigateDisableTimer = Mathf.Max(enemyInvestigateDisableTimer, time);
	}

	private void OverrideEnemyInvestigateDisableTick()
	{
		if (enemyInvestigateDisableTimer > 0f)
		{
			enemyInvestigateDisableTimer = Mathf.Max(0f, enemyInvestigateDisableTimer - Time.deltaTime);
		}
	}

	private void VehicleImpactRuckusCooldownTick()
	{
		if (vehicleImpactRuckusCooldowns.Count == 0)
		{
			return;
		}
		foreach (PlayerAvatar item in new List<PlayerAvatar>(vehicleImpactRuckusCooldowns.Keys))
		{
			float num = vehicleImpactRuckusCooldowns[item] - Time.deltaTime;
			if (num <= 0f)
			{
				vehicleImpactRuckusCooldowns.Remove(item);
			}
			else
			{
				vehicleImpactRuckusCooldowns[item] = num;
			}
		}
	}

	private bool VehicleImpactRuckusCanHit(PlayerAvatar _player)
	{
		if (vehicleImpactRuckusCooldowns.ContainsKey(_player))
		{
			return false;
		}
		vehicleImpactRuckusCooldowns[_player] = ((playerDamageCooldown > 0f) ? playerDamageCooldown : 0.25f);
		return true;
	}

	private void PlayerHurt(PlayerAvatar _player)
	{
		if (ignorePlayers.Contains(_player) || ((bool)enemyHost && (bool)_player.tumble && _player.tumble.CocoonHeld() && _player.tumble.cocoonOwner.enemy == enemyHost))
		{
			return;
		}
		if (ignoreLocalPlayer && _player.isLocal)
		{
			ignoreLocalPlayer = false;
			return;
		}
		if (detectionOnly)
		{
			CanHit(_player.gameObject, playerDamageCooldown, raycast: false, _player.transform.position, HitType.Player);
			return;
		}
		if (addRuckusOnVehicleImpactPlayerHit && SemiFunc.IsMasterClientOrSingleplayer() && (bool)playerCausingHurt && playerCausingHurt != _player && VehicleImpactRuckusCanHit(_player))
		{
			SemiFunc.PlayerVehicleImpactHitPlayerHost(playerCausingHurt, _player);
		}
		if (GameManager.Multiplayer() && !_player.photonView.IsMine)
		{
			return;
		}
		int enemyIndex = SemiFunc.EnemyGetIndex(enemyHost);
		PlayerAvatar playerAvatar = playerCausingHurt;
		int health = _player.playerHealth.health;
		bool flag = health > 0 && !_player.deadSet;
		int num = 0;
		bool flag2 = false;
		bool flag3 = false;
		if (playerKill)
		{
			onImpactAny?.Invoke();
			onImpactPlayer?.Invoke();
			num = health;
			_player.playerHealth.Hurt(_player.playerHealth.health, savingGrace: true, enemyIndex);
			flag3 = true;
		}
		else if (CanHit(_player.gameObject, playerDamageCooldown, playerRayCast, _player.PlayerVisionTarget.VisionTransform.position, HitType.Player))
		{
			num = Mathf.Min(playerDamage, health);
			_player.playerHealth.Hurt(playerDamage, savingGrace: true, enemyIndex);
			flag3 = true;
			Vector3 center = Collider.bounds.center;
			Vector3 normalized = (_player.PlayerVisionTarget.VisionTransform.position - center).normalized;
			normalized = SemiFunc.ClampDirection(normalized, base.transform.forward, hitSpread);
			bool flag4 = (bool)_player.tumble && _player.tumble.isTumbling;
			if ((bool)_player.tumble && (playerTumbleTime > 0f || playerStunTime > 0f) && _player.playerHealth.health > 0)
			{
				_player.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
				if (playerTumbleTime > 0f)
				{
					_player.tumble.TumbleOverrideTime(playerTumbleTime);
				}
				if (playerStunTime > 0f)
				{
					_player.tumble.TumbleStunTime(playerStunTime);
				}
				if (playerTumbleImpactHurtTime > 0f)
				{
					_player.tumble.ImpactHurtSet(playerTumbleImpactHurtTime, playerTumbleImpactHurtDamage);
				}
				if (playerTumbleEnemyHurtDisableTime > 0f)
				{
					_player.tumble.OverrideEnemyHurt(playerTumbleEnemyHurtDisableTime);
				}
				flag4 = true;
				flag2 = true;
			}
			if (flag4 && (playerTumbleForce > 0f || playerTumbleTorque > 0f))
			{
				flag2 = true;
				if (playerTumbleForce > 0f)
				{
					_player.tumble.TumbleForce(HitForceGet(normalized, playerTumbleForce));
				}
				if (playerTumbleTorque > 0f)
				{
					Vector3 rhs = Vector3.zero;
					if (playerTumbleTorqueAxis == TorqueAxis.up)
					{
						rhs = _player.transform.up;
					}
					if (playerTumbleTorqueAxis == TorqueAxis.down)
					{
						rhs = -_player.transform.up;
					}
					if (playerTumbleTorqueAxis == TorqueAxis.right)
					{
						rhs = _player.transform.right;
					}
					if (playerTumbleTorqueAxis == TorqueAxis.left)
					{
						rhs = -_player.transform.right;
					}
					if (playerTumbleTorqueAxis == TorqueAxis.forward)
					{
						rhs = _player.transform.forward;
					}
					if (playerTumbleTorqueAxis == TorqueAxis.back)
					{
						rhs = -_player.transform.forward;
					}
					Vector3 torque = Vector3.Cross(((_player.localCamera ? _player.localCamera.GetOverrideTransform() : _player.PlayerVisionTarget.VisionTransform).position - center).normalized, rhs) * playerTumbleTorque;
					_player.tumble.TumbleTorque(torque);
				}
			}
			if (!flag4 && playerHitForce > 0f)
			{
				PlayerController.instance.ForceImpulse(HitForceGet(normalized, playerHitForce));
			}
			if ((playerHitForce > 0f || playerDamage > 0) | flag2)
			{
				onImpactPlayerAvatar = _player;
				onImpactAny?.Invoke();
				onImpactPlayer?.Invoke();
			}
		}
		if ((flag3 & flag) && (bool)playerAvatar && playerAvatar != _player)
		{
			bool killed = num >= health;
			SemiFunc.PlayerDamagingPlayer(playerAvatar, _player, num, flag2, killed, playerHitFullRuckus);
		}
	}

	private bool PhysObjectHurt(PhysGrabObject physGrabObject, BreakImpact impact, float hitForce, float hitTorque, bool apply, bool destroyLaunch, Enemy enemy = null)
	{
		if (enemyInvestigateDisableTimer > 0f && (bool)physGrabObject.impactDetector)
		{
			physGrabObject.impactDetector.OverrideEnemyInvestigateDisable(enemyInvestigateDisableTimer);
		}
		bool result = false;
		switch (impact)
		{
		case BreakImpact.Light:
			physGrabObject.lightBreakImpulse = true;
			result = true;
			break;
		case BreakImpact.Medium:
			physGrabObject.mediumBreakImpulse = true;
			result = true;
			break;
		case BreakImpact.Heavy:
			physGrabObject.heavyBreakImpulse = true;
			result = true;
			break;
		case BreakImpact.Special:
			result = true;
			break;
		}
		if ((bool)enemyHost && impact != BreakImpact.None && physGrabObject.playerGrabbing.Count <= 0 && !physGrabObject.impactDetector.isEnemy)
		{
			physGrabObject.impactDetector.enemyInteractionTimer = 2f;
		}
		if (hitForce > 0f)
		{
			if (hitForce >= 5f && physGrabObject.playerGrabbing.Count > 0 && !physGrabObject.overrideKnockOutOfGrabDisable)
			{
				foreach (PhysGrabber item in physGrabObject.playerGrabbing.ToList())
				{
					if (!SemiFunc.IsMultiplayer())
					{
						item.ReleaseObjectRPC(_physGrabEnded: true, 2f, -1);
					}
					else
					{
						item.OverrideGrabRelease(-1, 1f);
					}
				}
			}
			Vector3 center = Collider.bounds.center;
			Vector3 normalized = (physGrabObject.centerPoint - center).normalized;
			normalized = SemiFunc.ClampDirection(normalized, base.transform.forward, hitSpread);
			applyForce = HitForceGet(normalized, hitForce);
			Vector3 rhs = -physGrabObject.transform.up;
			applyTorque = Vector3.Cross(normalized, rhs) * hitTorque;
			if (destroyLaunch && !physGrabObject.rb.isKinematic)
			{
				physGrabObject.rb.linearVelocity = Vector3.zero;
				physGrabObject.rb.angularVelocity = Vector3.zero;
				physGrabObject.impactDetector.destroyDisableLaunches++;
				physGrabObject.impactDetector.destroyDisableLaunchesTimer = 10f;
				float num = 20f;
				if ((bool)enemy)
				{
					num = 3f;
				}
				Vector3 vector = Random.insideUnitSphere.normalized * 4f;
				if (physGrabObject.impactDetector.destroyDisableLaunches >= 3)
				{
					vector *= num;
					physGrabObject.impactDetector.destroyDisableLaunches = 0;
				}
				vector.y = 0f;
				if ((bool)enemy)
				{
					vector *= 0.25f;
				}
				applyForce = (Vector3.up * num + vector) * physGrabObject.rb.mass;
				applyTorque = Random.insideUnitSphere.normalized * 0.25f * physGrabObject.rb.mass;
				physGrabObject.DeathPitEffectCreate();
			}
			if (apply)
			{
				physGrabObject.rb.AddForce(applyForce, ForceMode.Impulse);
				physGrabObject.rb.AddTorque(applyTorque, ForceMode.Impulse);
				if ((bool)physGrabObject.impactDetector && physGrabObject.impactDetector.onHurtColliderHit != null)
				{
					physGrabObject.impactDetector.onHurtColliderHitForce = applyForce;
					physGrabObject.impactDetector.onHurtColliderHitTorque = applyTorque;
					physGrabObject.impactDetector.onHurtColliderHit?.Invoke();
				}
				result = true;
			}
		}
		return result;
	}

	private Vector3 HitForceGet(Vector3 _direction, float _force)
	{
		if (horizontalVerticalHitForce.sqrMagnitude <= 0f)
		{
			return _direction * _force;
		}
		Vector3 vector = Vector3.ProjectOnPlane(_direction, Vector3.up);
		if (vector.sqrMagnitude < 0.0001f)
		{
			vector = Vector3.ProjectOnPlane(base.transform.forward, Vector3.up);
		}
		if (vector.sqrMagnitude < 0.0001f)
		{
			vector = Vector3.forward;
		}
		return vector.normalized * horizontalVerticalHitForce.x + Vector3.up * horizontalVerticalHitForce.y;
	}

	private void OnDrawGizmos()
	{
		BoxCollider component = GetComponent<BoxCollider>();
		SphereCollider component2 = GetComponent<SphereCollider>();
		if ((bool)component2 && (!Mathf.Approximately(base.transform.localScale.z, base.transform.localScale.x) || !Mathf.Approximately(base.transform.localScale.z, base.transform.localScale.y)))
		{
			Debug.LogError($"Sphere Collider must be uniform scale: ({base.transform.localScale.x}, {base.transform.localScale.y}, {base.transform.localScale.z})", base.transform.gameObject);
		}
		Gizmos.color = new Color(1f, 0f, 0.39f, 6f);
		Gizmos.matrix = base.transform.localToWorldMatrix;
		if ((bool)component)
		{
			Gizmos.DrawWireCube(component.center, component.size);
		}
		if ((bool)component2)
		{
			Gizmos.DrawWireSphere(component2.center, component2.radius);
		}
		Gizmos.color = new Color(1f, 0f, 0.39f, 0.2f);
		if ((bool)component)
		{
			Gizmos.DrawCube(component.center, component.size);
		}
		if ((bool)component2)
		{
			Gizmos.DrawSphere(component2.center, component2.radius);
		}
		Gizmos.color = Color.white;
		Gizmos.matrix = Matrix4x4.identity;
		Vector3 vector = Vector3.zero;
		if ((bool)component)
		{
			vector = component.bounds.center;
		}
		if ((bool)component2)
		{
			vector = component2.bounds.center;
		}
		Vector3 vector2 = vector + base.transform.forward * 0.5f;
		Gizmos.DrawLine(vector, vector2);
		Gizmos.DrawLine(vector2, vector2 + Vector3.LerpUnclamped(-base.transform.forward, -base.transform.right, 0.5f) * 0.25f);
		Gizmos.DrawLine(vector2, vector2 + Vector3.LerpUnclamped(-base.transform.forward, base.transform.right, 0.5f) * 0.25f);
		if (hitSpread < 180f)
		{
			Gizmos.color = new Color(1f, 1f, 1f, 0.2f);
			Vector3 vector3 = (Quaternion.AngleAxis(hitSpread, base.transform.right) * base.transform.forward).normalized * 1.5f;
			Vector3 vector4 = (Quaternion.AngleAxis(0f - hitSpread, base.transform.right) * base.transform.forward).normalized * 1.5f;
			Vector3 vector5 = (Quaternion.AngleAxis(hitSpread, base.transform.up) * base.transform.forward).normalized * 1.5f;
			Vector3 vector6 = (Quaternion.AngleAxis(0f - hitSpread, base.transform.up) * base.transform.forward).normalized * 1.5f;
			Gizmos.DrawRay(vector, vector3);
			Gizmos.DrawRay(vector, vector4);
			Gizmos.DrawRay(vector, vector5);
			Gizmos.DrawRay(vector, vector6);
			Gizmos.DrawLineStrip(new Vector3[4]
			{
				vector + vector3,
				vector + vector5,
				vector + vector4,
				vector + vector6
			}, looped: true);
		}
		else if (hitSpread > 180f)
		{
			Debug.LogError("Hit Spread cannot be greater than 180 degrees");
		}
		if (hasCustomRaycastPosition)
		{
			Gizmos.color = Color.blue;
			Gizmos.DrawWireSphere(base.transform.TransformPoint(customRaycastPosition), 0.2f);
		}
	}
}
