using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class ValuableWizardCrystal : MonoBehaviour
{
	public PrefabRef affectPrefab;

	[Space]
	public float affectRadius = 3f;

	public float affectTimeMin = 5f;

	public float affectTimeMax = 15f;

	[Space]
	public float purpleSmokeRadius = 18f;

	public float purpleSmokeTimeMin = 3.5f;

	public float purpleSmokeTimeMax = 5f;

	public int purpleSmokeParticles = 36;

	[Space]
	public Sound rollStaffHitSound;

	[Space]
	public float floorSearchDistance = 6f;

	public float floorContactMemoryTime = 0.25f;

	private PhysGrabObject physGrabObject;

	private PhysGrabObjectImpactDetector impactDetector;

	private PhotonView photonView;

	private Vector3 floorHitPosition;

	private Vector3 floorHitNormal = Vector3.up;

	private float floorContactTimer;

	private void Awake()
	{
		physGrabObject = GetComponent<PhysGrabObject>();
		impactDetector = GetComponent<PhysGrabObjectImpactDetector>();
		photonView = GetComponent<PhotonView>();
		if ((bool)impactDetector)
		{
			impactDetector.onDestroy.AddListener(Destroyed);
		}
	}

	private void Update()
	{
		if (floorContactTimer > 0f)
		{
			floorContactTimer -= Time.deltaTime;
		}
	}

	private void OnCollisionEnter(Collision _collision)
	{
		FloorContactSet(_collision);
	}

	private void OnCollisionStay(Collision _collision)
	{
		FloorContactSet(_collision);
	}

	private void OnDestroy()
	{
		if ((bool)impactDetector)
		{
			impactDetector.onDestroy.RemoveListener(Destroyed);
		}
	}

	private void Destroyed()
	{
		Vector3 position = (physGrabObject ? physGrabObject.transform.TransformPoint(physGrabObject.midPointOffset) : base.transform.position);
		PurpleSmokeSpawn(position);
		rollStaffHitSound.Play(position);
		FloorHitGet(out var _position, out var _);
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			List<PlayerAvatar> players = SemiFunc.PlayerGetAllPlayerAvatarWithinRange(affectRadius, _position);
			List<PhysGrabObject> physObjects = SemiFunc.PhysGrabObjectGetAllWithinRange(affectRadius, _position);
			if (SemiFunc.IsMultiplayer())
			{
				AffectMultiplayer(players, physObjects, _position);
			}
			else
			{
				AffectSingleplayer(players, physObjects, _position);
			}
		}
	}

	private void AffectMultiplayer(List<PlayerAvatar> _players, List<PhysGrabObject> _physObjects, Vector3 _position)
	{
		if (!photonView)
		{
			return;
		}
		List<int> list = new List<int>();
		List<float> list2 = new List<float>();
		List<float> list3 = new List<float>();
		List<float> list4 = new List<float>();
		List<float> list5 = new List<float>();
		foreach (PlayerAvatar _player in _players)
		{
			if ((bool)_player)
			{
				AffectTargetAdd(_player.photonView.ViewID, _player.transform.position, _position, 0.5f, list, list2, list3, list4, list5);
			}
		}
		foreach (PhysGrabObject _physObject in _physObjects)
		{
			if ((bool)_physObject && !(_physObject == physGrabObject) && !_physObject.isPlayer && !_physObject.dead)
			{
				AffectTargetAdd(_physObject.photonView.ViewID, _physObject.transform.position, _position, 1f, list, list2, list3, list4, list5);
			}
		}
		photonView.RPC("CrystalDestroyedEffectRPC", RpcTarget.All, list.ToArray(), list2.ToArray(), list3.ToArray(), list4.ToArray(), list5.ToArray(), _position);
	}

	private void AffectTargetAdd(int _viewID, Vector3 _targetPosition, Vector3 _origin, float _timeMultiplier, List<int> _viewIDs, List<float> _times, List<float> _directionX, List<float> _directionY, List<float> _directionZ)
	{
		if (_viewID > 0 && !_viewIDs.Contains(_viewID))
		{
			Vector3 vector = AffectDirection(_targetPosition, _origin);
			_viewIDs.Add(_viewID);
			_times.Add(Random.Range(affectTimeMin, affectTimeMax) * _timeMultiplier);
			_directionX.Add(vector.x);
			_directionY.Add(vector.y);
			_directionZ.Add(vector.z);
		}
	}

	[PunRPC]
	public void CrystalDestroyedEffectRPC(int[] _viewIDs, float[] _times, float[] _directionX, float[] _directionY, float[] _directionZ, Vector3 _position, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info) || affectPrefab == null || !affectPrefab.IsValid())
		{
			return;
		}
		for (int i = 0; i < _viewIDs.Length; i++)
		{
			PhotonView photonView = PhotonView.Find(_viewIDs[i]);
			if ((bool)photonView)
			{
				GameObject gameObject = Object.Instantiate(affectPrefab.Prefab, photonView.transform.position, Quaternion.identity);
				SemiAffect component = gameObject.GetComponent<SemiAffect>();
				if (!component)
				{
					Object.Destroy(gameObject);
					continue;
				}
				component.positionOfOriginalAreaOfEffect = _position;
				component.direction = new Vector3(_directionX[i], _directionY[i], _directionZ[i]);
				component.flatTorque = true;
				component.Setup(_viewIDs[i], _times[i]);
			}
		}
	}

	private void AffectSingleplayer(List<PlayerAvatar> _players, List<PhysGrabObject> _physObjects, Vector3 _position)
	{
		if (affectPrefab == null || !affectPrefab.IsValid())
		{
			return;
		}
		foreach (PlayerAvatar _player in _players)
		{
			if ((bool)_player)
			{
				AffectSpawn(_player.transform, _player.tumble.physGrabObject, _player, AffectDirection(_player.transform.position, _position), Random.Range(affectTimeMin, affectTimeMax) * 0.5f, _position);
			}
		}
		List<PhysGrabObject> list = new List<PhysGrabObject>();
		foreach (PhysGrabObject _physObject in _physObjects)
		{
			if ((bool)_physObject && !(_physObject == physGrabObject) && !_physObject.isPlayer && !_physObject.dead && !list.Contains(_physObject))
			{
				list.Add(_physObject);
				AffectSpawn(_physObject.transform, _physObject, null, AffectDirection(_physObject.transform.position, _position), Random.Range(affectTimeMin, affectTimeMax), _position);
			}
		}
	}

	private void AffectSpawn(Transform _targetTransform, PhysGrabObject _targetPhysObject, PlayerAvatar _playerAvatar, Vector3 _direction, float _time, Vector3 _position)
	{
		GameObject gameObject = Object.Instantiate(affectPrefab.Prefab, _targetTransform.position, Quaternion.identity);
		SemiAffect component = gameObject.GetComponent<SemiAffect>();
		if (!component)
		{
			Object.Destroy(gameObject);
			return;
		}
		component.positionOfOriginalAreaOfEffect = _position;
		component.direction = _direction;
		component.flatTorque = true;
		component.SetupSingleplayer(_targetTransform, _targetPhysObject, _time, _playerAvatar);
	}

	private Vector3 AffectDirection(Vector3 _targetPosition, Vector3 _origin)
	{
		Vector3 vector = _targetPosition - _origin;
		vector.y = 0f;
		if (vector.sqrMagnitude > 0.0001f)
		{
			return vector.normalized;
		}
		Vector2 insideUnitCircle = Random.insideUnitCircle;
		if (insideUnitCircle.sqrMagnitude < 0.0001f)
		{
			return Vector3.forward;
		}
		insideUnitCircle.Normalize();
		return new Vector3(insideUnitCircle.x, 0f, insideUnitCircle.y);
	}

	private void PurpleSmokeSpawn(Vector3 _position)
	{
		GameObject gameObject = Resources.Load<GameObject>("Effects/Part Prefab Explosion");
		if ((bool)gameObject)
		{
			ParticlePrefabExplosion component = gameObject.GetComponent<ParticlePrefabExplosion>();
			if ((bool)component && (bool)component.particleSmoke)
			{
				float num = Mathf.Max(0.1f, purpleSmokeRadius);
				float min = Mathf.Max(0.1f, purpleSmokeTimeMin);
				float num2 = Mathf.Max(min, purpleSmokeTimeMax);
				int num3 = Mathf.Clamp(purpleSmokeParticles, 1, 100);
				ParticleSystem particleSystem = Object.Instantiate(component.particleSmoke, _position, Quaternion.identity);
				particleSystem.transform.SetParent(null, worldPositionStays: true);
				ParticleSystem.MainModule main = particleSystem.main;
				main.loop = false;
				main.playOnAwake = false;
				main.duration = 0.15f;
				main.startLifetime = new ParticleSystem.MinMaxCurve(min, num2);
				main.startSpeed = new ParticleSystem.MinMaxCurve(num / num2 * 0.6f, num / num2 * 0.9f);
				main.startSize = new ParticleSystem.MinMaxCurve(num * 0.22f, num * 0.37f);
				main.startColor = Color.white;
				main.maxParticles = num3;
				main.simulationSpace = ParticleSystemSimulationSpace.World;
				ParticleSystem.ShapeModule shape = particleSystem.shape;
				shape.radius = num * 0.07f;
				shape.radiusThickness = 1f;
				ParticleSystem.EmissionModule emission = particleSystem.emission;
				emission.rateOverTime = 0f;
				emission.SetBursts(new ParticleSystem.Burst[1]
				{
					new ParticleSystem.Burst(0f, (short)num3)
				});
				Gradient gradient = new Gradient();
				gradient.SetKeys(new GradientColorKey[3]
				{
					new GradientColorKey(new Color(0.85f, 0.22f, 1f), 0f),
					new GradientColorKey(new Color(0.55f, 0.08f, 0.85f), 0.55f),
					new GradientColorKey(new Color(0.22f, 0.02f, 0.4f), 1f)
				}, new GradientAlphaKey[3]
				{
					new GradientAlphaKey(0.6f, 0f),
					new GradientAlphaKey(0.35f, 0.65f),
					new GradientAlphaKey(0f, 1f)
				});
				ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particleSystem.colorOverLifetime;
				colorOverLifetime.enabled = true;
				colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);
				main.stopAction = ParticleSystemStopAction.Destroy;
				particleSystem.Play(withChildren: true);
			}
		}
	}

	private void FloorContactSet(Collision _collision)
	{
		int mask = LayerMask.GetMask("Default", "StaticGrabObject");
		int layer = _collision.collider.gameObject.layer;
		if ((mask & (1 << layer)) == 0)
		{
			return;
		}
		float num = 0.25f;
		Vector3 vector = Vector3.zero;
		Vector3 vector2 = Vector3.up;
		for (int i = 0; i < _collision.contactCount; i++)
		{
			ContactPoint contact = _collision.GetContact(i);
			if (!(contact.normal.y <= num))
			{
				num = contact.normal.y;
				vector = contact.point;
				vector2 = contact.normal;
			}
		}
		if (!(num <= 0.25f))
		{
			floorHitPosition = vector;
			floorHitNormal = vector2;
			floorContactTimer = floorContactMemoryTime;
		}
	}

	private void FloorHitGet(out Vector3 _position, out Vector3 _normal)
	{
		if (floorContactTimer > 0f)
		{
			_position = floorHitPosition;
			_normal = floorHitNormal;
			return;
		}
		Vector3 vector = (physGrabObject ? physGrabObject.centerPoint : base.transform.position);
		Vector3 origin = vector + Vector3.up * 0.5f;
		int mask = LayerMask.GetMask("Default", "StaticGrabObject");
		if (Physics.Raycast(origin, Vector3.down, out var hitInfo, floorSearchDistance + 0.5f, mask, QueryTriggerInteraction.Ignore))
		{
			_position = hitInfo.point;
			_normal = hitInfo.normal;
		}
		else
		{
			_position = vector;
			_normal = Vector3.up;
		}
	}
}
