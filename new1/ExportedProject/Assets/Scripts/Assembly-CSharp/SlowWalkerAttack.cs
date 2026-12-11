using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class SlowWalkerAttack : MonoBehaviour
{
	public enum State
	{
		Idle = 0,
		CheckInitial = 1,
		Implosion = 2,
		Delay = 3,
		CheckAttack = 4,
		Attack = 5
	}

	public Transform vacuumSphere;

	[Space(10f)]
	public GameObject attackVacuumBuildup;

	public GameObject attackVacuumHurtCollider;

	public GameObject attackImpact;

	public GameObject attackImpactHurtColliders;

	private PhotonView photonView;

	[Space(10f)]
	private List<PlayerAvatar> playersBeingVacuumed = new List<PlayerAvatar>();

	private List<PlayerTumble> playerTumbles = new List<PlayerTumble>();

	private List<PhysGrabObject> physGrabObjects = new List<PhysGrabObject>();

	private List<Enemy> enemiesInRange = new List<Enemy>();

	private List<ParticleSystem> vacuumParticles = new List<ParticleSystem>();

	private List<ParticleSystem> impactParticles = new List<ParticleSystem>();

	[Space(10f)]
	public Sound soundVacuumImpact;

	public Sound soundVacuumImpactGlobal;

	public Sound soundVacuumBuildup;

	public Sound soundImpact;

	public Sound soundImpactGlobal;

	public PhysGrabObject enemyPhysGrabObject;

	public Enemy enemy;

	[Space(10f)]
	public bool targetEnemies;

	public bool autoStart;

	public float vacuumForce = 2500f;

	public ParticleSystem standaloneParticle01;

	public ParticleSystem standaloneParticle02;

	public ParticleSystem standaloneParticle03;

	public ParticleSystem standaloneEndParticle01;

	public ParticleSystem standaloneEndParticle02;

	public Sound standaloneLoopSound;

	public Sound standaloneEndSound;

	public Light standaloneLight;

	private bool standaloneLoopPlaying;

	private float standaloneLightIntensity;

	internal State currentState;

	private bool stateStart;

	private bool stateFixed;

	private float stateTimer;

	private bool autoStartTriggered;

	public Transform clubHitPoint;

	public GameObject hurtColliderFirstHit;

	private Vector3 foundPosition;

	private bool didFindPosition;

	private Vector3 slowWalkerCenter;

	private float surgeTimer;

	private float surgeRadius = 1f;

	private float surgeForce = 6f;

	private void Start()
	{
		photonView = GetComponent<PhotonView>();
		if ((bool)attackVacuumBuildup)
		{
			vacuumParticles.AddRange(attackVacuumBuildup.GetComponentsInChildren<ParticleSystem>());
		}
		if ((bool)attackImpact)
		{
			impactParticles.AddRange(attackImpact.GetComponentsInChildren<ParticleSystem>());
		}
		if ((bool)standaloneEndParticle01)
		{
			standaloneEndParticle01.gameObject.SetActive(value: false);
		}
		if ((bool)standaloneEndParticle02)
		{
			standaloneEndParticle02.gameObject.SetActive(value: false);
		}
		if ((bool)standaloneLight)
		{
			standaloneLightIntensity = standaloneLight.intensity;
			standaloneLight.intensity = 0f;
		}
	}

	private void SuckInListUpdate()
	{
		if ((bool)clubHitPoint)
		{
			base.transform.position = clubHitPoint.position;
			RaycastHit[] array = Physics.RaycastAll(slowWalkerCenter, (clubHitPoint.position - slowWalkerCenter).normalized, 4f, LayerMask.GetMask("Default"), QueryTriggerInteraction.Ignore);
			bool flag = false;
			Vector3 point = slowWalkerCenter;
			float num = float.MaxValue;
			RaycastHit[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				RaycastHit raycastHit = array2[i];
				if (raycastHit.collider.gameObject.CompareTag("Wall"))
				{
					float num2 = Vector3.Distance(slowWalkerCenter, raycastHit.point);
					if (num2 < num)
					{
						num = num2;
						point = raycastHit.point;
						flag = true;
					}
				}
			}
			if (flag)
			{
				foundPosition = point;
				foundPosition = Vector3.MoveTowards(foundPosition, slowWalkerCenter, 0.2f);
				didFindPosition = true;
			}
			point = slowWalkerCenter;
			num = float.MaxValue;
			RaycastHit[] array3 = Physics.RaycastAll(base.transform.position, Vector3.down, 2f, LayerMask.GetMask("Default"));
			flag = false;
			array2 = array3;
			for (int i = 0; i < array2.Length; i++)
			{
				RaycastHit raycastHit2 = array2[i];
				if (raycastHit2.collider.gameObject.CompareTag("Wall"))
				{
					float num3 = Vector3.Distance(base.transform.position, raycastHit2.point);
					if (num3 < num)
					{
						num = num3;
						point = raycastHit2.point;
						flag = true;
					}
				}
			}
			if (flag)
			{
				foundPosition = point;
				didFindPosition = true;
			}
			if (didFindPosition)
			{
				base.transform.position = foundPosition;
			}
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		physGrabObjects.Clear();
		foreach (PhysGrabObject item in SemiFunc.PhysGrabObjectGetAllWithinRange(vacuumSphere.localScale.x * 0.5f, vacuumSphere.position + Vector3.up * 0.5f))
		{
			RaycastHit[] array4 = Physics.RaycastAll(item.midPoint, base.transform.position + Vector3.up * 0.5f - item.midPoint, vacuumSphere.localScale.x, LayerMask.GetMask("Default"), QueryTriggerInteraction.Ignore);
			bool flag2 = false;
			RaycastHit[] array2 = array4;
			foreach (RaycastHit raycastHit3 in array2)
			{
				if (raycastHit3.collider.gameObject.CompareTag("Wall"))
				{
					flag2 = true;
				}
			}
			if (!flag2 && !item.isPlayer && (!enemyPhysGrabObject || item != enemyPhysGrabObject))
			{
				physGrabObjects.Add(item);
			}
		}
		if (!targetEnemies)
		{
			return;
		}
		enemiesInRange.Clear();
		foreach (EnemyParent item2 in EnemyDirector.instance.enemiesSpawned)
		{
			if ((bool)item2 && (bool)item2.Enemy && item2.Enemy.HasRigidbody)
			{
				PhysGrabObject physGrabObject = item2.Enemy.Rigidbody.physGrabObject;
				if ((bool)physGrabObject && (!enemyPhysGrabObject || !(physGrabObject == enemyPhysGrabObject)) && !(Vector3.Distance(physGrabObject.midPoint, vacuumSphere.position) > vacuumSphere.localScale.x * 0.5f))
				{
					enemiesInRange.Add(item2.Enemy);
				}
			}
		}
	}

	private void StandaloneSuckInUpdate()
	{
		SuckInListPlayerUpdate();
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		physGrabObjects.Clear();
		foreach (PhysGrabObject item in SemiFunc.PhysGrabObjectGetAllWithinRange(4f, base.transform.position))
		{
			if (!item.isPlayer)
			{
				physGrabObjects.Add(item);
			}
		}
		if (!targetEnemies)
		{
			return;
		}
		enemiesInRange.Clear();
		foreach (EnemyParent item2 in EnemyDirector.instance.enemiesSpawned)
		{
			if ((bool)item2 && (bool)item2.Enemy && item2.Enemy.HasRigidbody)
			{
				PhysGrabObject physGrabObject = item2.Enemy.Rigidbody.physGrabObject;
				if ((bool)physGrabObject && !(Vector3.Distance(physGrabObject.midPoint, base.transform.position) > 4f))
				{
					enemiesInRange.Add(item2.Enemy);
				}
			}
		}
	}

	private void SuckInListPlayerUpdate()
	{
		Vector3 vector = vacuumSphere.position + Vector3.up * 2f;
		Vector3 vector2 = vector;
		playersBeingVacuumed.Clear();
		List<PlayerAvatar> collection = SemiFunc.PlayerGetAllPlayerAvatarWithinRange(vacuumSphere.localScale.x, vector);
		playersBeingVacuumed.AddRange(collection);
		playerTumbles.Clear();
		foreach (PlayerAvatar item in playersBeingVacuumed)
		{
			vector = vacuumSphere.position + Vector3.up * 2f;
			Vector3 position = item.PlayerVisionTarget.VisionTransform.position;
			Vector3 normalized = (position - vector).normalized;
			float maxDistance = Vector3.Distance(vector, position);
			RaycastHit[] array = Physics.RaycastAll(vector, normalized, maxDistance, LayerMask.GetMask("Default"), QueryTriggerInteraction.Ignore);
			bool flag = false;
			RaycastHit[] array2 = array;
			foreach (RaycastHit raycastHit in array2)
			{
				if (raycastHit.collider.gameObject.CompareTag("Wall"))
				{
					flag = true;
					break;
				}
			}
			bool flag2 = false;
			if (flag)
			{
				array2 = Physics.RaycastAll(vector, Vector3.up, vacuumSphere.localScale.x * 0.25f, LayerMask.GetMask("Default"));
				foreach (RaycastHit raycastHit2 in array2)
				{
					if (raycastHit2.collider.gameObject.CompareTag("Wall"))
					{
						flag2 = true;
						break;
					}
				}
				if (!flag2)
				{
					vector = vector2 + Vector3.up * vacuumSphere.localScale.x * 0.25f;
					normalized = (position - vector).normalized;
					maxDistance = Vector3.Distance(vector, position);
					RaycastHit[] array3 = Physics.RaycastAll(vector, normalized, maxDistance, LayerMask.GetMask("Default"));
					flag = false;
					array2 = array3;
					foreach (RaycastHit raycastHit3 in array2)
					{
						if (raycastHit3.collider.gameObject.CompareTag("Wall"))
						{
							flag = true;
							break;
						}
					}
				}
			}
			if (flag && !flag2)
			{
				array2 = Physics.RaycastAll(vector, Vector3.up, vacuumSphere.localScale.x * 0.5f, LayerMask.GetMask("Default"));
				foreach (RaycastHit raycastHit4 in array2)
				{
					if (raycastHit4.collider.gameObject.CompareTag("Wall"))
					{
						flag2 = true;
						break;
					}
				}
				if (!flag2)
				{
					vector = vector2 + Vector3.up * vacuumSphere.localScale.x * 0.5f;
					normalized = (position - vector).normalized;
					maxDistance = Vector3.Distance(vector, position);
					RaycastHit[] array4 = Physics.RaycastAll(vector, normalized, maxDistance, LayerMask.GetMask("Default"));
					flag = false;
					array2 = array4;
					foreach (RaycastHit raycastHit5 in array2)
					{
						if (raycastHit5.collider.gameObject.CompareTag("Wall"))
						{
							flag = true;
							break;
						}
					}
				}
			}
			if (flag || !item.tumble)
			{
				continue;
			}
			if (item.isTumbling)
			{
				playerTumbles.Add(item.tumble);
				if (item.isLocal)
				{
					item.physGrabber.OverrideDisableSpecialGrabPowers();
				}
				if (SemiFunc.IsMasterClientOrSingleplayer())
				{
					item.tumble.TumbleOverrideTime(2f);
					item.tumble.OverrideEnemyHurt(0.5f);
				}
			}
			if (!item.isDisabled && !item.isTumbling)
			{
				playerTumbles.Add(item.tumble);
				if (item.isLocal)
				{
					item.physGrabber.OverrideDisableSpecialGrabPowers();
				}
				if (SemiFunc.IsMasterClientOrSingleplayer())
				{
					item.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
					item.tumble.TumbleOverrideTime(2f);
					item.tumble.OverrideEnemyHurt(0.5f);
				}
			}
		}
	}

	private void StateIdle()
	{
		if (!stateFixed && stateStart && !stateFixed)
		{
			ParticlesVacuum(_play: false);
			didFindPosition = false;
			stateStart = false;
		}
	}

	private void StateCheckInitial()
	{
		if (!stateFixed)
		{
			if (stateStart && !stateFixed)
			{
				didFindPosition = false;
				SuckInListUpdate();
				stateStart = false;
				stateTimer = 0.001f;
			}
			if (SemiFunc.IsMasterClientOrSingleplayer() && stateTimer <= 0f)
			{
				StateSet(State.Implosion);
			}
		}
	}

	private void StateImplosion()
	{
		if (stateStart && !stateFixed)
		{
			ParticlesVacuum(_play: true);
			stateStart = false;
			stateTimer = (enemy ? 1.5f : 5f);
			surgeTimer = Random.Range(1f, 2f);
			if ((bool)clubHitPoint)
			{
				base.transform.position = clubHitPoint.position;
			}
			ActivateImplosionHurtColliders();
			ActiveHurtColliderFirstHit();
			GameDirector.instance.CameraImpact.ShakeDistance(5f, 6f, 15f, base.transform.position, 0.1f);
			GameDirector.instance.CameraShake.ShakeDistance(5f, 6f, 15f, base.transform.position, 0.1f);
			soundVacuumImpact.Play(base.transform.position);
			soundVacuumImpactGlobal.Play(base.transform.position);
			soundVacuumBuildup.Play(base.transform.position);
			Vector3 normalized = (base.transform.position - slowWalkerCenter).normalized;
			if (normalized != Vector3.zero)
			{
				base.transform.rotation = Quaternion.LookRotation(normalized, Vector3.up);
				float y = base.transform.rotation.eulerAngles.y;
				base.transform.rotation = Quaternion.Euler(0f, y, 0f);
			}
			SuckInListPlayerUpdate();
			if (!enemy)
			{
				if ((bool)standaloneParticle01)
				{
					standaloneParticle01.Play();
				}
				if ((bool)standaloneParticle02)
				{
					standaloneParticle02.Play();
				}
				if ((bool)standaloneParticle03)
				{
					standaloneParticle03.Play();
				}
				standaloneLoopPlaying = true;
			}
		}
		if (!enemy && !stateFixed && SemiFunc.PerSecond(5f, this))
		{
			StandaloneSuckInUpdate();
		}
		if (stateFixed)
		{
			if (!SemiFunc.IsMasterClientOrSingleplayer())
			{
				return;
			}
			bool flag = false;
			surgeTimer -= Time.fixedDeltaTime;
			if (surgeTimer <= 0f)
			{
				flag = true;
				surgeTimer = Random.Range(1f, 2f);
			}
			foreach (PlayerTumble playerTumble in playerTumbles)
			{
				if (playerTumble.isTumbling && (bool)playerTumble.physGrabObject)
				{
					Vector3 normalized2 = (vacuumSphere.position - playerTumble.physGrabObject.transform.position).normalized;
					Rigidbody rb = playerTumble.physGrabObject.rb;
					float num = MassMultiplier(rb);
					rb.AddForce(normalized2 * vacuumForce * num * Time.fixedDeltaTime, ForceMode.Force);
					Vector3 vector = SemiFunc.PhysFollowDirection(rb.transform, normalized2, rb, 10f) * 2f;
					rb.AddTorque(vector / rb.mass, ForceMode.Force);
					if (flag)
					{
						TrySurge(rb);
					}
				}
			}
			foreach (PhysGrabObject physGrabObject2 in physGrabObjects)
			{
				if ((bool)physGrabObject2)
				{
					Vector3 normalized3 = (vacuumSphere.position - physGrabObject2.transform.position).normalized;
					Rigidbody rb2 = physGrabObject2.rb;
					float num2 = MassMultiplier(rb2);
					rb2.AddForce(normalized3 * vacuumForce * num2 * Time.fixedDeltaTime, ForceMode.Force);
					Vector3 vector2 = SemiFunc.PhysFollowDirection(rb2.transform, normalized3, rb2, 10f) * 2f;
					rb2.AddTorque(vector2 / rb2.mass, ForceMode.Force);
					if (flag)
					{
						TrySurge(rb2);
					}
				}
			}
			if (targetEnemies)
			{
				foreach (Enemy item in enemiesInRange)
				{
					if (!item || !item.HasRigidbody)
					{
						continue;
					}
					PhysGrabObject physGrabObject = item.Rigidbody.physGrabObject;
					if ((bool)physGrabObject)
					{
						if (item.HasStateStunned)
						{
							item.StateStunned.Set(0.5f);
						}
						Vector3 normalized4 = (vacuumSphere.position - physGrabObject.transform.position).normalized;
						Rigidbody rb3 = physGrabObject.rb;
						float num3 = MassMultiplier(rb3);
						rb3.AddForce(normalized4 * vacuumForce * num3 * Time.fixedDeltaTime, ForceMode.Force);
						Vector3 vector3 = SemiFunc.PhysFollowDirection(rb3.transform, normalized4, rb3, 10f) * 2f;
						rb3.AddTorque(vector3 / rb3.mass, ForceMode.Force);
						if (flag)
						{
							TrySurge(rb3);
						}
					}
				}
			}
		}
		if (stateFixed)
		{
			return;
		}
		if (didFindPosition)
		{
			base.transform.position = foundPosition;
		}
		if (stateTimer <= 0f && standaloneLoopPlaying)
		{
			if ((bool)standaloneEndParticle01)
			{
				standaloneEndParticle01.transform.SetParent(null);
				standaloneEndParticle01.gameObject.SetActive(value: true);
				standaloneEndParticle01.Play();
			}
			if ((bool)standaloneEndParticle02)
			{
				standaloneEndParticle02.transform.SetParent(null);
				standaloneEndParticle02.gameObject.SetActive(value: true);
				standaloneEndParticle02.Play();
			}
			if ((bool)standaloneParticle01)
			{
				standaloneParticle01.transform.SetParent(null);
				standaloneParticle01.Stop();
				Object.Destroy(standaloneParticle01.gameObject, 3f);
			}
			if ((bool)standaloneParticle02)
			{
				standaloneParticle02.transform.SetParent(null);
				standaloneParticle02.Stop();
				Object.Destroy(standaloneParticle02.gameObject, 3f);
			}
			if ((bool)standaloneParticle03)
			{
				standaloneParticle03.transform.SetParent(null);
				standaloneParticle03.Stop();
				Object.Destroy(standaloneParticle03.gameObject, 3f);
			}
			standaloneLoopPlaying = false;
			standaloneEndSound.Play(base.transform.position);
		}
		if (SemiFunc.PerSecond(5f, this))
		{
			SuckInListPlayerUpdate();
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if ((bool)enemy && enemy.CurrentState == EnemyState.Stunned && currentState != State.Idle)
		{
			StateSet(State.Idle);
		}
		if ((bool)enemy)
		{
			enemy.Health.ObjectHurtDisable(0.5f);
		}
		if (stateTimer <= 0f)
		{
			if (autoStart)
			{
				StartCoroutine(DestroyDelayed());
			}
			else
			{
				StateSet(State.Attack);
			}
		}
	}

	private void StateDelay()
	{
		if (!stateFixed && stateStart && !stateFixed)
		{
			stateStart = false;
		}
	}

	private void StateCheckAttack()
	{
		if (!stateFixed && stateStart && !stateFixed)
		{
			stateStart = false;
		}
	}

	private void ActivateAttackHurtColliders()
	{
		if ((bool)attackImpactHurtColliders)
		{
			attackImpactHurtColliders.SetActive(value: true);
		}
	}

	private void ActivateImplosionHurtColliders()
	{
		if ((bool)attackVacuumHurtCollider)
		{
			attackVacuumHurtCollider.SetActive(value: true);
		}
	}

	private void ActiveHurtColliderFirstHit()
	{
		if ((bool)hurtColliderFirstHit)
		{
			hurtColliderFirstHit.SetActive(value: true);
		}
	}

	private void StateAttack()
	{
		if (stateFixed)
		{
			return;
		}
		if (stateStart && !stateFixed)
		{
			stateStart = false;
			stateTimer = 3.5f;
			GameDirector.instance.CameraImpact.ShakeDistance(14f, 6f, 15f, base.transform.position, 0.1f);
			GameDirector.instance.CameraShake.ShakeDistance(8f, 6f, 15f, base.transform.position, 0.3f);
			ParticlesPlayImpact();
			soundImpact.Play(base.transform.position);
			soundImpactGlobal.Play(base.transform.position);
			Vector3 normalized = (base.transform.position - slowWalkerCenter).normalized;
			if (normalized != Vector3.zero)
			{
				base.transform.rotation = Quaternion.LookRotation(normalized, Vector3.up);
			}
			ActivateAttackHurtColliders();
		}
		if (stateTimer <= 0f)
		{
			StateSet(State.Idle);
		}
	}

	private void StateMachine(bool _stateFixed)
	{
		if (_stateFixed)
		{
			stateFixed = true;
		}
		switch (currentState)
		{
		case State.Idle:
			StateIdle();
			break;
		case State.CheckInitial:
			StateCheckInitial();
			break;
		case State.Implosion:
			StateImplosion();
			break;
		case State.Attack:
			StateAttack();
			break;
		}
		if (_stateFixed && stateFixed)
		{
			stateFixed = false;
		}
	}

	private IEnumerator DestroyDelayed()
	{
		yield return new WaitForSeconds(0.3f);
		if (SemiFunc.IsMultiplayer())
		{
			PhotonNetwork.Destroy(base.gameObject);
		}
		else
		{
			Object.Destroy(base.gameObject);
		}
	}

	public void SlowWalkerAttackStart()
	{
		StateSet(State.CheckInitial);
	}

	private void Update()
	{
		if ((bool)enemyPhysGrabObject)
		{
			slowWalkerCenter = enemyPhysGrabObject.midPoint;
		}
		else
		{
			slowWalkerCenter = base.transform.position;
		}
		if (autoStart && !autoStartTriggered)
		{
			autoStartTriggered = true;
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				StateSet(State.CheckInitial);
			}
		}
		if (SemiFunc.PerSecond(1f, this) && (bool)enemy && (bool)enemy.EnemyParent && !enemy.EnemyParent.Spawned && currentState != State.Idle)
		{
			StateSet(State.Idle);
		}
		StateMachine(_stateFixed: false);
		if (stateTimer > 0f)
		{
			stateTimer -= Time.deltaTime;
		}
		standaloneLoopSound.PlayLoop(standaloneLoopPlaying, 2f, 10f);
		if ((bool)standaloneLight)
		{
			float target = (standaloneLoopPlaying ? standaloneLightIntensity : 0f);
			float maxDelta = standaloneLightIntensity / 0.2f * Time.deltaTime;
			standaloneLight.intensity = Mathf.MoveTowards(standaloneLight.intensity, target, maxDelta);
			if (standaloneLoopPlaying)
			{
				standaloneLight.intensity += (Mathf.PerlinNoise(Time.time * 12f, 0.5f) * 2f - 1f) * standaloneLightIntensity * 0.4f;
			}
		}
	}

	private void FixedUpdate()
	{
		StateMachine(_stateFixed: true);
	}

	public void StateSet(State state)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (!SemiFunc.IsMultiplayer())
		{
			if (state != currentState)
			{
				StateSetRPC(state);
			}
		}
		else if (state != currentState)
		{
			photonView.RPC("StateSetRPC", RpcTarget.All, state);
		}
	}

	[PunRPC]
	public void StateSetRPC(State state, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			currentState = state;
			stateStart = true;
		}
	}

	private void ParticlesVacuum(bool _play)
	{
		foreach (ParticleSystem vacuumParticle in vacuumParticles)
		{
			if (_play)
			{
				if (vacuumParticle.isPlaying)
				{
					vacuumParticle.Stop();
				}
				vacuumParticle.Play();
			}
			else if (vacuumParticle.isPlaying)
			{
				vacuumParticle.Stop();
			}
		}
	}

	private void ParticlesPlayImpact()
	{
		foreach (ParticleSystem impactParticle in impactParticles)
		{
			impactParticle.Play();
		}
	}

	private float MassMultiplier(Rigidbody _rb)
	{
		if (_rb.mass <= 2f)
		{
			return 1f;
		}
		return _rb.mass * 0.5f;
	}

	private void TrySurge(Rigidbody _rb)
	{
		Vector3 position = vacuumSphere.position;
		Vector3 vector = _rb.transform.position - position;
		if (!(vector.magnitude > surgeRadius))
		{
			Vector3 vector2 = ((vector.sqrMagnitude < 0.0001f) ? Random.onUnitSphere : vector.normalized);
			float num = MassMultiplier(_rb);
			_rb.AddForce(vector2 * surgeForce * num, ForceMode.Impulse);
		}
	}

	public void TrudgeAttackTest()
	{
		new List<HurtCollider>().AddRange(attackVacuumHurtCollider.GetComponentsInChildren<HurtCollider>());
	}

	private void OnDisable()
	{
		if ((bool)attackVacuumHurtCollider)
		{
			attackVacuumHurtCollider.SetActive(value: false);
		}
		if ((bool)hurtColliderFirstHit)
		{
			hurtColliderFirstHit.SetActive(value: false);
		}
		if ((bool)attackImpactHurtColliders)
		{
			attackImpactHurtColliders.SetActive(value: false);
		}
		if ((bool)attackImpact)
		{
			attackImpact.SetActive(value: false);
		}
		if ((bool)attackVacuumBuildup)
		{
			attackVacuumBuildup.SetActive(value: false);
		}
	}
}
