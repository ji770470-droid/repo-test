using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class Cauldron : MonoBehaviour
{
	public Transform sphereChecker;

	public ParticleSystem sparkParticles;

	public ParticleSystem windParticles;

	public Light lightGreen;

	public GameObject explosion;

	public GameObject hurtCollider;

	private float checkTimer;

	private bool cauldronActive;

	private float explosionTimer;

	private float hurtColliderTimer;

	private PhotonView photonView;

	public Transform liquid;

	private Renderer liquidRenderer;

	public Sound soundExplosion;

	public Sound soundLoop;

	private float safetyTimer;

	[Space]
	public PrefabRef affectPrefab;

	public Transform affectPoint;

	public bool affectDirectionFlat;

	public float affectRadius = 4f;

	public float affectTimeMin = 5f;

	public float affectTimeMax = 7f;

	public float affectHurtColliderDelay = 0.15f;

	public float affectPlayerLaunchForce = 15f;

	private bool affectFired;

	private float hurtColliderDelay;

	private void Start()
	{
		photonView = GetComponent<PhotonView>();
		if ((bool)liquid)
		{
			liquidRenderer = liquid.GetComponent<Renderer>();
		}
	}

	private void Update()
	{
		if (!liquid)
		{
			return;
		}
		float loopPitch = 1f;
		if (lightGreen.gameObject.activeSelf)
		{
			loopPitch = 1f + lightGreen.intensity / 8f * 5f;
		}
		soundLoop.LoopPitch = loopPitch;
		soundLoop.PlayLoop(cauldronActive, 1f, 1f);
		float num = 1f;
		if (cauldronActive && lightGreen.gameObject.activeSelf)
		{
			num = 1f + lightGreen.intensity * 20f;
			GameDirector.instance.CameraShake.ShakeDistance(num / 30f, 0f, 3f, liquid.position, 0.5f);
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && explosionTimer <= 0f)
		{
			checkTimer += Time.deltaTime;
			if (checkTimer > 1f)
			{
				bool flag = cauldronActive;
				cauldronActive = false;
				Collider[] array = Physics.OverlapSphere(sphereChecker.position, sphereChecker.localScale.x * 0.5f, SemiFunc.LayerMaskGetPlayersAndPhysObjects(), QueryTriggerInteraction.Ignore);
				foreach (Collider collider in array)
				{
					if ((bool)collider)
					{
						if ((bool)collider.GetComponentInParent<PhysGrabObject>())
						{
							cauldronActive = true;
							break;
						}
						if ((bool)collider.GetComponentInParent<PlayerAvatar>())
						{
							cauldronActive = true;
							break;
						}
						if ((bool)collider.GetComponentInParent<PlayerController>())
						{
							cauldronActive = true;
							break;
						}
					}
				}
				if (cauldronActive && !flag)
				{
					CookStart();
				}
				if (!cauldronActive & flag)
				{
					if (SemiFunc.IsMultiplayer())
					{
						photonView.RPC("EndCookRPC", RpcTarget.All);
					}
					else
					{
						EndCookRPC();
					}
				}
				checkTimer = 0f;
			}
		}
		if (explosionTimer > 0f)
		{
			explosionTimer -= Time.deltaTime;
			if (explosionTimer <= 0f && (bool)explosion)
			{
				explosion.gameObject.SetActive(value: false);
			}
		}
		if (hurtColliderDelay > 0f)
		{
			hurtColliderDelay -= Time.deltaTime;
			if (hurtColliderDelay <= 0f)
			{
				if ((bool)hurtCollider)
				{
					hurtCollider.gameObject.SetActive(value: true);
				}
				hurtColliderTimer = 0.5f;
			}
		}
		if (hurtColliderTimer > 0f)
		{
			hurtColliderTimer -= Time.deltaTime;
			if (hurtColliderTimer <= 0f)
			{
				if ((bool)hurtCollider)
				{
					hurtCollider.SetActive(value: false);
				}
			}
			else if ((bool)hurtCollider)
			{
				hurtCollider.SetActive(value: true);
			}
		}
		if (cauldronActive)
		{
			if (!sparkParticles.isPlaying)
			{
				sparkParticles.Play();
			}
			if (!windParticles.isPlaying)
			{
				windParticles.Play();
			}
			if (!lightGreen.gameObject.activeSelf)
			{
				lightGreen.gameObject.SetActive(value: true);
				lightGreen.intensity = 0f;
				return;
			}
			lightGreen.intensity += Time.deltaTime * 2f;
			lightGreen.intensity = Mathf.Clamp(lightGreen.intensity, 0f, 8f);
			float num2 = Mathf.Abs(lightGreen.intensity / 8f);
			lightGreen.range = 4f + 1f * Mathf.Sin(Time.time * 10f) * num2;
			if (lightGreen.intensity > 7.5f)
			{
				safetyTimer += Time.deltaTime;
				if (safetyTimer > 3f)
				{
					EndCook();
				}
				if (SemiFunc.IsMasterClientOrSingleplayer())
				{
					Explosion();
				}
			}
			return;
		}
		if (lightGreen.gameObject.activeSelf)
		{
			lightGreen.intensity -= Time.deltaTime * 20f;
			lightGreen.intensity = Mathf.Clamp(lightGreen.intensity, 0f, 8f);
			if (lightGreen.intensity < 0.1f)
			{
				lightGreen.gameObject.SetActive(value: false);
			}
		}
		sparkParticles.Stop();
		windParticles.Stop();
	}

	private void Explosion()
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("ExplosionRPC", RpcTarget.All);
		}
		else
		{
			ExplosionRPC();
		}
	}

	[PunRPC]
	public void EndCookRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			EndCook();
		}
	}

	private void EndCook()
	{
		cauldronActive = false;
		safetyTimer = 0f;
	}

	[PunRPC]
	public void ExplosionRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			GameDirector.instance.CameraShake.ShakeDistance(6f, 3f, 8f, liquid.position, 0.1f);
			GameDirector.instance.CameraImpact.ShakeDistance(10f, 3f, 8f, liquid.position, 0.1f);
			soundExplosion.Play(liquid.position);
			explosion.gameObject.SetActive(value: true);
			explosionTimer = 3f;
			ExplosionEffect();
			HurtColliderActivate();
			EndCook();
		}
	}

	private void HurtColliderActivate()
	{
		if (affectPrefab != null && affectPrefab.IsValid())
		{
			hurtColliderDelay = affectHurtColliderDelay;
			return;
		}
		hurtCollider.gameObject.SetActive(value: true);
		hurtColliderTimer = 0.5f;
	}

	private void CookStart()
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("CookStartRPC", RpcTarget.All);
		}
		else
		{
			CookStartRPC();
		}
	}

	[PunRPC]
	public void CookStartRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			cauldronActive = true;
			affectFired = false;
		}
	}

	private void ExplosionEffect()
	{
		PrefabRef prefabRef = affectPrefab;
		if (prefabRef == null || !prefabRef.IsValid() || !SemiFunc.IsMasterClientOrSingleplayer() || affectFired)
		{
			return;
		}
		affectFired = true;
		Vector3 vector = (affectPoint ? affectPoint.position : liquid.position);
		List<PlayerAvatar> list = SemiFunc.PlayerGetAllPlayerAvatarWithinRange(affectRadius, vector);
		List<PhysGrabObject> list2 = SemiFunc.PhysGrabObjectGetAllWithinRange(affectRadius, vector);
		if (SemiFunc.IsMultiplayer())
		{
			List<int> list3 = new List<int>();
			List<float> list4 = new List<float>();
			List<float> list5 = new List<float>();
			List<float> list6 = new List<float>();
			List<float> list7 = new List<float>();
			foreach (PlayerAvatar item in list)
			{
				if ((bool)item)
				{
					AddAffectTarget(item.photonView.ViewID, item.transform.position, vector, list3, list4, list5, list6, list7);
					PlayerAffectLaunch(item, vector);
				}
			}
			foreach (PhysGrabObject item2 in list2)
			{
				if ((bool)item2 && !item2.isPlayer)
				{
					AddAffectTarget(item2.photonView.ViewID, item2.transform.position, vector, list3, list4, list5, list6, list7);
				}
			}
			if (list3.Count > 0)
			{
				photonView.RPC("CauldronAffectRPC", RpcTarget.All, list3.ToArray(), list4.ToArray(), list5.ToArray(), list6.ToArray(), list7.ToArray(), vector);
			}
			return;
		}
		foreach (PlayerAvatar item3 in list)
		{
			if ((bool)item3)
			{
				SpawnAffect(prefabRef, item3.transform, item3.tumble.physGrabObject, item3, AffectDirection(item3.transform.position, vector), Random.Range(affectTimeMin, affectTimeMax), vector);
				PlayerAffectLaunch(item3, vector);
			}
		}
		foreach (PhysGrabObject item4 in list2)
		{
			if ((bool)item4 && !item4.isPlayer)
			{
				SpawnAffect(prefabRef, item4.transform, item4, null, AffectDirection(item4.transform.position, vector), Random.Range(affectTimeMin, affectTimeMax), vector);
			}
		}
	}

	private void AddAffectTarget(int _viewID, Vector3 _targetPosition, Vector3 _origin, List<int> _viewIDs, List<float> _times, List<float> _dirX, List<float> _dirY, List<float> _dirZ)
	{
		if (!_viewIDs.Contains(_viewID))
		{
			Vector3 vector = AffectDirection(_targetPosition, _origin);
			_viewIDs.Add(_viewID);
			_times.Add(Random.Range(affectTimeMin, affectTimeMax));
			_dirX.Add(vector.x);
			_dirY.Add(vector.y);
			_dirZ.Add(vector.z);
		}
	}

	[PunRPC]
	public void CauldronAffectRPC(int[] _viewIDs, float[] _affectTimes, float[] _dirX, float[] _dirY, float[] _dirZ, Vector3 _position, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		PrefabRef prefabRef = affectPrefab;
		if (prefabRef == null)
		{
			return;
		}
		for (int i = 0; i < _viewIDs.Length; i++)
		{
			PhotonView photonView = PhotonView.Find(_viewIDs[i]);
			if ((bool)photonView)
			{
				SemiAffect component = Object.Instantiate(prefabRef.Prefab, photonView.transform.position, Quaternion.identity).GetComponent<SemiAffect>();
				component.positionOfOriginalAreaOfEffect = _position;
				component.direction = new Vector3(_dirX[i], _dirY[i], _dirZ[i]);
				component.flatTorque = affectDirectionFlat;
				component.Setup(_viewIDs[i], _affectTimes[i]);
			}
		}
	}

	private void SpawnAffect(PrefabRef _prefab, Transform _targetTransform, PhysGrabObject _targetPhysObject, PlayerAvatar _playerAvatar, Vector3 _direction, float _time, Vector3 _origin)
	{
		SemiAffect component = Object.Instantiate(_prefab.Prefab, _targetTransform.position, Quaternion.identity).GetComponent<SemiAffect>();
		component.positionOfOriginalAreaOfEffect = _origin;
		component.direction = _direction;
		component.flatTorque = affectDirectionFlat;
		component.SetupSingleplayer(_targetTransform, _targetPhysObject, _time, _playerAvatar);
	}

	private void PlayerAffectLaunch(PlayerAvatar _player, Vector3 _origin)
	{
		Vector3 vector = _player.transform.position - _origin;
		vector.y = Mathf.Abs(vector.y) + 0.5f;
		if (vector.sqrMagnitude < 0.0001f)
		{
			vector = Vector3.up;
		}
		vector.Normalize();
		_player.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
		_player.tumble.TumbleForce(vector * affectPlayerLaunchForce);
	}

	private Vector3 AffectDirection(Vector3 _targetPosition, Vector3 _origin)
	{
		if (affectDirectionFlat)
		{
			Vector3 vector = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
			if (vector.sqrMagnitude < 0.0001f)
			{
				return Vector3.forward;
			}
			return vector.normalized;
		}
		Vector3 vector2 = _targetPosition - _origin;
		vector2.y = Mathf.Abs(vector2.y) + 0.5f;
		if (vector2.sqrMagnitude < 0.0001f)
		{
			return Vector3.up;
		}
		return vector2.normalized;
	}
}
