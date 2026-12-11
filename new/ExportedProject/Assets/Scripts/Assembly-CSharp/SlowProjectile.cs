using Photon.Pun;
using UnityEngine;

public class SlowProjectile : MonoBehaviour
{
	private PhotonView photonView;

	private SemiAreaOfEffect areaOfEffect;

	public bool useExplosion;

	public GameObject explosionPrefab;

	public PrefabRef prefabToInstantiateOnHit;

	[HideInInspector]
	public float investigateRadiusOnHit;

	public bool useAreaOfEffect;

	public HurtCollider areaOfEffectHurtCollider;

	public GameObject hurtCollider;

	public SphereCollider hurtColliderSphereCollider;

	public GameObject projectileLightPrefab;

	public Light projectileLight;

	public ParticleSystem particles;

	public ParticleSystem particleWave;

	public Transform visualTransform;

	public float lightPeakIntensity = 3f;

	public float lightPeakRange = 5f;

	public float lightFadeUpDuration = 0.15f;

	public float lightFadeHoldDuration = 0.1f;

	public float lightFadeDownDuration = 0.5f;

	public AnimationCurve lightFadeDownCurve;

	public Sound launchSound;

	public Sound explosionSound;

	public Sound travelLoopSound;

	private bool travelLoopPlaying;

	internal PlayerAvatar playerCausingHurt;

	private GameObject spawner;

	private bool staffFeedback;

	private bool projectileContactFeedback;

	private GameObject currentExplosion;

	private Vector3 moveDirection;

	private Vector3 lastPosition;

	private Vector3 visualInitialScale;

	private Vector3 spawnPosition;

	private float speed = 10f;

	private bool destroyed;

	private bool lightDetached;

	private void Awake()
	{
		spawnPosition = base.transform.position;
		particleWave.transform.SetParent(null);
		ParticleSystem.MainModule main = particleWave.main;
		Object.Destroy(particleWave.gameObject, main.duration + main.startLifetime.constantMax);
		photonView = GetComponent<PhotonView>();
		areaOfEffect = GetComponentInChildren<SemiAreaOfEffect>();
		lastPosition = base.transform.position;
		visualInitialScale = visualTransform.localScale;
		particles.Play(withChildren: true);
		travelLoopPlaying = true;
	}

	private void Start()
	{
		hurtCollider.SetActive(value: true);
	}

	private void Update()
	{
		if (!destroyed)
		{
			if (travelLoopSound.Sounds.Length != 0)
			{
				travelLoopSound.PlayLoop(travelLoopPlaying, 0.5f, 0.5f);
			}
			base.transform.position += moveDirection * speed * Time.deltaTime;
			SemiFunc.PlayerEyesOverrideSoft(base.transform.position, 0.1f, base.gameObject, 10f);
			CollisionCheck();
			WiggleProjectilePosition();
			WiggleProjectileScale();
			AutoDestroy();
		}
	}

	public void OnHurtPlayer()
	{
		if (destroyed)
		{
			return;
		}
		if (useExplosion)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("OnHurtPlayerRPC", RpcTarget.MasterClient, base.transform.position);
			}
			else
			{
				OnHurtPlayerRPC(base.transform.position);
			}
		}
		else if (useAreaOfEffect && SemiFunc.IsMasterClientOrSingleplayer())
		{
			HitInvestigate(base.transform.position);
			if ((bool)areaOfEffect)
			{
				areaOfEffect.DoAreaOfEffect(base.transform.position, moveDirection);
			}
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("DestroyRPC", RpcTarget.All, base.transform.position, true);
			}
			else
			{
				DestroyRPC(base.transform.position, _hit: true);
			}
		}
	}

	public void OnHurtOther()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (useExplosion)
		{
			Explosion(base.transform.position);
		}
		if (useAreaOfEffect && !destroyed)
		{
			HitInvestigate(base.transform.position);
			if ((bool)areaOfEffect)
			{
				areaOfEffect.DoAreaOfEffect(base.transform.position, moveDirection);
			}
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("DestroyRPC", RpcTarget.All, base.transform.position, true);
			}
			else
			{
				DestroyRPC(base.transform.position, _hit: true);
			}
		}
	}

	public void Launch(Vector3 direction)
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("LaunchRPC", RpcTarget.All, direction);
		}
		else
		{
			LaunchRPC(direction);
		}
	}

	public void SetSpawner(GameObject spawnerObject)
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("SetSpawnerRPC", RpcTarget.All, spawnerObject.GetComponent<PhotonView>().ViewID);
		}
		else
		{
			spawner = spawnerObject;
			StaffFeedbackSet();
		}
	}

	private void StaffFeedbackSet()
	{
		projectileContactFeedback = (bool)spawner.GetComponent<ItemStaffTorque>() || (bool)spawner.GetComponent<ItemStaffZeroGravity>();
		staffFeedback = projectileContactFeedback || (bool)spawner.GetComponent<ItemStaffVoid>();
		if ((bool)areaOfEffect)
		{
			areaOfEffect.staffFeedback = staffFeedback;
		}
	}

	private void HitInvestigate(Vector3 _position)
	{
		if (!(investigateRadiusOnHit <= 0f))
		{
			SemiFunc.EnemyInvestigate(_position, investigateRadiusOnHit);
		}
	}

	private void Explosion(Vector3 _position)
	{
		if (useExplosion && !destroyed)
		{
			HitInvestigate(_position);
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ExplosionRPC", RpcTarget.All, _position);
			}
			else
			{
				ExplosionRPC(_position);
				Object.Destroy(base.gameObject);
			}
		}
	}

	private void CollisionCheck()
	{
		if (!SemiFunc.PerSecond(15f, this))
		{
			return;
		}
		if (!hurtCollider)
		{
			lastPosition = base.transform.position;
		}
		else
		{
			if (!SemiFunc.IsMasterClientOrSingleplayer())
			{
				return;
			}
			Vector3 normalized = (base.transform.position - lastPosition).normalized;
			float num = Vector3.Distance(lastPosition, base.transform.position);
			if (num <= 0.05f)
			{
				return;
			}
			Vector3 center = (lastPosition + base.transform.position) * 0.5f;
			Quaternion orientation = Quaternion.LookRotation(normalized);
			Vector3 halfExtents = new Vector3(hurtCollider.transform.lossyScale.x * hurtColliderSphereCollider.radius, hurtCollider.transform.lossyScale.y * hurtColliderSphereCollider.radius, num * 0.5f);
			Collider[] array = Physics.OverlapBox(center, halfExtents, orientation, SemiFunc.LayerMaskGetVisionObstruct(), QueryTriggerInteraction.Ignore);
			foreach (Collider collider in array)
			{
				if (IsSpawner(collider))
				{
					continue;
				}
				Vector3 zero = Vector3.zero;
				zero = ((!Physics.Raycast(lastPosition, normalized, out var hitInfo, num, SemiFunc.LayerMaskGetVisionObstruct(), QueryTriggerInteraction.Ignore)) ? collider.ClosestPoint(lastPosition) : hitInfo.point);
				zero = GetOffsetHitPoint(zero, normalized);
				if (useExplosion)
				{
					Explosion(zero);
				}
				if (useAreaOfEffect && !destroyed)
				{
					HitInvestigate(zero);
					if ((bool)areaOfEffect)
					{
						areaOfEffect.DoAreaOfEffect(zero, moveDirection);
					}
					if (SemiFunc.IsMultiplayer())
					{
						photonView.RPC("DestroyRPC", RpcTarget.All, zero, true);
					}
					else
					{
						DestroyRPC(zero, _hit: true);
					}
				}
				lastPosition = base.transform.position;
				return;
			}
			lastPosition = base.transform.position;
		}
	}

	private void WiggleProjectilePosition()
	{
		if ((bool)visualTransform)
		{
			float num = 0.1f;
			float num2 = 15f;
			Vector3 localPosition = new Vector3(Mathf.Sin(Time.time * num2) * num, Mathf.Cos(Time.time * num2) * num, 0f);
			visualTransform.localPosition = localPosition;
		}
	}

	private void WiggleProjectileScale()
	{
		if ((bool)visualTransform)
		{
			float num = 0.05f;
			float num2 = 15f;
			Vector3 vector = new Vector3(1f, 1f, 3f);
			Vector3 localScale = new Vector3(visualInitialScale.x * (1f + Mathf.Sin(Time.time * num2) * num * vector.x), visualInitialScale.y * (1f + Mathf.Cos(Time.time * num2 * 1.5f) * num * vector.y), visualInitialScale.z * (1f + Mathf.Sin(Time.time * num2 * 1.25f) * num * vector.z));
			visualTransform.localScale = localScale;
		}
	}

	private Vector3 GetOffsetHitPoint(Vector3 _originalPoint, Vector3 _direction, float _offset = 0.05f)
	{
		return _originalPoint - _direction * _offset;
	}

	private bool IsSpawner(Collider _collider)
	{
		if (!spawner)
		{
			return false;
		}
		return _collider.transform.IsChildOf(spawner.transform);
	}

	private void DetachAndFadeLight()
	{
		if (!lightDetached && (bool)projectileLightPrefab && (bool)projectileLight)
		{
			lightDetached = true;
			projectileLightPrefab.transform.SetParent(null);
			projectileLightPrefab.transform.position += -moveDirection * 0.75f;
			SlowProjectileLightFade slowProjectileLightFade = projectileLightPrefab.AddComponent<SlowProjectileLightFade>();
			slowProjectileLightFade.targetLight = projectileLight;
			slowProjectileLightFade.startIntensity = projectileLight.intensity;
			slowProjectileLightFade.startRange = projectileLight.range;
			slowProjectileLightFade.peakIntensity = lightPeakIntensity;
			slowProjectileLightFade.peakRange = lightPeakRange;
			slowProjectileLightFade.fadeUpDuration = lightFadeUpDuration;
			slowProjectileLightFade.fadeHoldDuration = lightFadeHoldDuration;
			slowProjectileLightFade.fadeDownDuration = lightFadeDownDuration;
			slowProjectileLightFade.fadeDownCurve = lightFadeDownCurve;
		}
	}

	private void AutoDestroy()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && Vector3.Distance(base.transform.position, spawnPosition) > 20f)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("DestroyRPC", RpcTarget.All, Vector3.zero, false);
			}
			else
			{
				DestroyRPC(Vector3.zero, _hit: false);
			}
		}
	}

	[PunRPC]
	private void OnHurtPlayerRPC(Vector3 _position, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || destroyed || !float.IsFinite(_position.x) || !float.IsFinite(_position.y) || !float.IsFinite(_position.z))
		{
			return;
		}
		if (SemiFunc.IsMultiplayer())
		{
			PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonPlayer(_info.Sender);
			if (!playerAvatar || !SemiFunc.OwnerOnlyRPC(_info, playerAvatar.photonView))
			{
				return;
			}
			float num = Mathf.Clamp((float)(PhotonNetwork.ServerTimestamp - _info.SentServerTimestamp) * 0.001f, 0f, 0.5f);
			float magnitude = hurtColliderSphereCollider.bounds.extents.magnitude;
			float num2 = magnitude + speed * (num * 2f + 0.2f);
			if (Vector3.SqrMagnitude(_position - base.transform.position) > num2 * num2)
			{
				return;
			}
			Vector3 position = playerAvatar.transform.position;
			if (playerAvatar.tumble.isTumbling)
			{
				position = playerAvatar.tumble.rb.position;
			}
			if (!SemiFunc.PlayerNetworkMovementSpeedGet(playerAvatar, out var _speed))
			{
				return;
			}
			float num3 = magnitude + 2f + _speed * (num * 2f + 0.2f);
			if (Vector3.SqrMagnitude(_position - position) > num3 * num3)
			{
				return;
			}
		}
		Explosion(_position);
	}

	[PunRPC]
	private void LaunchRPC(Vector3 direction, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			moveDirection = direction.normalized;
			launchSound.Play(base.transform.position);
		}
	}

	[PunRPC]
	private void SetSpawnerRPC(int viewID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		PhotonView photonView = PhotonView.Find(viewID);
		if ((bool)photonView)
		{
			spawner = photonView.gameObject;
			StaffFeedbackSet();
			PhysGrabObject component = spawner.GetComponent<PhysGrabObject>();
			if ((bool)component)
			{
				playerCausingHurt = component.lastPlayerGrabbing;
			}
		}
		if ((bool)hurtCollider)
		{
			HurtCollider component2 = hurtCollider.GetComponent<HurtCollider>();
			if ((bool)component2)
			{
				component2.playerCausingHurt = playerCausingHurt;
				component2.playerCausingHurtOverride = playerCausingHurt;
				component2.playerHitFullRuckus = true;
			}
		}
		if ((bool)areaOfEffectHurtCollider)
		{
			areaOfEffectHurtCollider.playerCausingHurt = playerCausingHurt;
			areaOfEffectHurtCollider.playerCausingHurtOverride = playerCausingHurt;
			areaOfEffectHurtCollider.playerHitFullRuckus = true;
		}
	}

	[PunRPC]
	private void ExplosionRPC(Vector3 _position, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info) || destroyed)
		{
			return;
		}
		explosionSound.Play(base.transform.position);
		destroyed = true;
		travelLoopPlaying = false;
		DetachAndFadeLight();
		hurtColliderSphereCollider.radius *= 10f;
		hurtCollider.transform.SetParent(null);
		hurtCollider.transform.position = _position;
		Object.Destroy(hurtCollider.gameObject, 0.2f);
		SemiFunc.CameraShakeDistance(base.transform.position, 8f, 0.1f, 3f, 8f);
		SemiFunc.CameraShakeImpactDistance(base.transform.position, 13f, 0.1f, 3f, 8f);
		currentExplosion = Object.Instantiate(explosionPrefab, _position, Quaternion.identity);
		currentExplosion.transform.localScale = Vector3.one * 0.25f;
		Object.Destroy(currentExplosion, 3f);
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		SlowProjectileNearPlayerRuckusCheck(_position);
		if (prefabToInstantiateOnHit.IsValid())
		{
			if (SemiFunc.IsMultiplayer())
			{
				PhotonNetwork.Instantiate(prefabToInstantiateOnHit.ResourcePath, _position, Quaternion.identity, 0);
			}
			else
			{
				Object.Instantiate(prefabToInstantiateOnHit.Prefab, _position, Quaternion.identity);
			}
		}
		PhotonNetwork.Destroy(base.gameObject);
	}

	private void SlowProjectileNearPlayerRuckusCheck(Vector3 _position)
	{
		if (!playerCausingHurt)
		{
			return;
		}
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if ((bool)item && !(item == playerCausingHurt) && !item.deadSet && !item.isDisabled && !item.spectating && !(Vector3.Distance(item.transform.position, _position) > 5f))
			{
				SemiFunc.PlayerShopKeeperExplosionDetonatedHost(playerCausingHurt);
				break;
			}
		}
	}

	[PunRPC]
	private void DestroyRPC(Vector3 _position, bool _hit, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && !destroyed)
		{
			if (_hit && projectileContactFeedback)
			{
				SemiFunc.CameraShakeDistance(_position, 3f, 0.1f, 3f, 8f);
				SemiFunc.CameraShakeImpactDistance(_position, 6f, 0.1f, 3f, 8f);
			}
			DestroyLogic();
		}
	}

	private void DestroyLogic()
	{
		if (destroyed)
		{
			return;
		}
		destroyed = true;
		travelLoopPlaying = false;
		DetachAndFadeLight();
		particles.transform.SetParent(null);
		particles.Stop();
		Object.Destroy(particles.gameObject, 3f);
		if ((bool)areaOfEffect)
		{
			areaOfEffect.transform.SetParent(null);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			SlowProjectileNearPlayerRuckusCheck(base.transform.position);
			if (prefabToInstantiateOnHit.IsValid())
			{
				Vector3 position = base.transform.position - moveDirection.normalized * 0.1f;
				if (SemiFunc.IsMultiplayer())
				{
					PhotonNetwork.Instantiate(prefabToInstantiateOnHit.ResourcePath, position, Quaternion.identity, 0);
				}
				else
				{
					Object.Instantiate(prefabToInstantiateOnHit.Prefab, position, Quaternion.identity);
				}
			}
		}
		Object.Destroy(base.gameObject);
	}
}
