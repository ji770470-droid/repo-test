using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class SemiAffect : MonoBehaviour
{
	[HideInInspector]
	public Transform targetTransform;

	[HideInInspector]
	public PhysGrabObject targetPhysGrabObject;

	internal float timer;

	internal float timerTotal;

	private bool setupDone;

	private ParticleSystem particles;

	private ParticleSystem[] allParticles;

	public Vector3 direction;

	public Vector3 positionOfOriginalAreaOfEffect;

	internal PlayerAvatar playerAvatar;

	internal bool staffFeedback;

	internal int networkID;

	internal int networkTargetViewID;

	internal double networkEndTime;

	internal string networkResourcePath;

	private Collider[] targetColliders;

	private int currentColliderIndex;

	private float colliderCycleTimer;

	private bool playerWasTumbling;

	internal bool overrideTransformRotation;

	internal Quaternion overrideRotation;

	internal bool useBoundsForShape;

	internal bool flatTorque;

	internal bool useVolumeBasedEmission;

	internal float volumeEmissionMultiplierMin = 0.1f;

	internal float volumeEmissionMultiplierMax = 1f;

	internal float volumeEmissionVolumeMin;

	internal float volumeEmissionVolumeMax;

	internal bool useVolumeBasedSize;

	internal float volumeSizeMultiplierMin;

	internal float volumeSizeMultiplierMax;

	internal float volumeSizeVolumeMin;

	internal float volumeSizeVolumeMax;

	private float[] originalRateMultipliers;

	private int[] originalMaxParticles;

	private float[] originalStartSizeMultipliers;

	public void Awake()
	{
		allParticles = GetComponentsInChildren<ParticleSystem>();
		particles = allParticles[0];
		particles.Play(withChildren: true);
		originalRateMultipliers = new float[allParticles.Length];
		originalMaxParticles = new int[allParticles.Length];
		originalStartSizeMultipliers = new float[allParticles.Length];
		for (int i = 0; i < allParticles.Length; i++)
		{
			ParticleSystem particleSystem = allParticles[i];
			originalRateMultipliers[i] = particleSystem.emission.rateOverTimeMultiplier;
			originalMaxParticles[i] = particleSystem.main.maxParticles;
			originalStartSizeMultipliers[i] = particleSystem.main.startSizeMultiplier;
		}
	}

	private void FetchColliders()
	{
		Collider[] componentsInChildren = targetPhysGrabObject.GetComponentsInChildren<Collider>();
		List<Collider> list = new List<Collider>();
		Collider[] array = componentsInChildren;
		foreach (Collider collider in array)
		{
			if (!collider.isTrigger)
			{
				list.Add(collider);
			}
		}
		targetColliders = list.ToArray();
		currentColliderIndex = 0;
		colliderCycleTimer = 0.01f;
	}

	private void GetColliderShape(Collider _col, out Vector3 _worldPos, out Vector3 _scale, out Quaternion _worldRot)
	{
		_worldRot = _col.transform.rotation;
		if (_col is BoxCollider boxCollider)
		{
			_worldPos = _col.transform.TransformPoint(boxCollider.center);
			_scale = Vector3.Scale(boxCollider.size, _col.transform.lossyScale);
		}
		else if (_col is SphereCollider sphereCollider)
		{
			_worldPos = _col.transform.TransformPoint(sphereCollider.center);
			float num = Mathf.Max(_col.transform.lossyScale.x, Mathf.Max(_col.transform.lossyScale.y, _col.transform.lossyScale.z));
			_scale = Vector3.one * sphereCollider.radius * 2f * num;
		}
		else if (_col is CapsuleCollider capsuleCollider)
		{
			_worldPos = _col.transform.TransformPoint(capsuleCollider.center);
			Vector3 lossyScale = _col.transform.lossyScale;
			float num2 = capsuleCollider.radius * 2f;
			float height = capsuleCollider.height;
			if (capsuleCollider.direction == 0)
			{
				float num3 = Mathf.Max(lossyScale.y, lossyScale.z);
				_scale = new Vector3(height * lossyScale.x, num2 * num3, num2 * num3);
			}
			else if (capsuleCollider.direction == 2)
			{
				float num4 = Mathf.Max(lossyScale.x, lossyScale.y);
				_scale = new Vector3(num2 * num4, num2 * num4, height * lossyScale.z);
			}
			else
			{
				float num5 = Mathf.Max(lossyScale.x, lossyScale.z);
				_scale = new Vector3(num2 * num5, height * lossyScale.y, num2 * num5);
			}
		}
		else
		{
			_worldPos = _col.bounds.center;
			_scale = _col.bounds.size;
			_worldRot = Quaternion.identity;
		}
	}

	private void SetShapeToCollider(Collider _col)
	{
		if (useBoundsForShape)
		{
			SetShapeToBounds(_col);
			return;
		}
		GetColliderShape(_col, out var _worldPos, out var _scale, out var _worldRot);
		ParticleSystem.ShapeModule shape = particles.shape;
		shape.scale = _scale;
		shape.position = base.transform.InverseTransformPoint(_worldPos);
		shape.rotation = (Quaternion.Inverse(base.transform.rotation) * _worldRot).eulerAngles;
		UpdateEmissionRateFromVolume(_scale);
	}

	private void SetShapeToBounds(Collider _col)
	{
		GetColliderShape(_col, out var _worldPos, out var _scale, out var _worldRot);
		ParticleSystem[] array = allParticles;
		foreach (ParticleSystem particleSystem in array)
		{
			ParticleSystem.ShapeModule shape = particleSystem.shape;
			shape.scale = _scale;
			shape.position = particleSystem.transform.InverseTransformPoint(_worldPos);
			shape.rotation = (Quaternion.Inverse(particleSystem.transform.rotation) * _worldRot).eulerAngles;
		}
		UpdateEmissionRateFromVolume(_scale);
	}

	private void UpdateEmissionRateFromVolume(Vector3 _scale)
	{
		if (useVolumeBasedEmission)
		{
			float value = _scale.x * _scale.y * _scale.z;
			float t = Mathf.InverseLerp(volumeEmissionVolumeMin, volumeEmissionVolumeMax, value);
			float num = Mathf.Lerp(volumeEmissionMultiplierMin, volumeEmissionMultiplierMax, t);
			for (int i = 0; i < allParticles.Length; i++)
			{
				ParticleSystem.EmissionModule emission = allParticles[i].emission;
				emission.rateOverTimeMultiplier = originalRateMultipliers[i] * num;
				ParticleSystem.MainModule main = allParticles[i].main;
				main.maxParticles = Mathf.Max(1, Mathf.RoundToInt((float)originalMaxParticles[i] * num));
			}
		}
	}

	private void UpdateSizeFromTargetVolume()
	{
		if (!useVolumeBasedSize || targetColliders == null)
		{
			return;
		}
		float num = 0f;
		Collider[] array = targetColliders;
		foreach (Collider collider in array)
		{
			if ((bool)collider)
			{
				GetColliderShape(collider, out var _, out var _scale, out var _);
				num += _scale.x * _scale.y * _scale.z;
			}
		}
		float num2 = Mathf.Lerp(volumeSizeMultiplierMin, volumeSizeMultiplierMax, Mathf.InverseLerp(volumeSizeVolumeMin, volumeSizeVolumeMax, num));
		for (int j = 0; j < allParticles.Length; j++)
		{
			ParticleSystem.MainModule main = allParticles[j].main;
			main.startSizeMultiplier = originalStartSizeMultipliers[j] * num2;
		}
	}

	public void SetupSingleplayer(Transform _targetTransform, PhysGrabObject _targetPhysGrabObject, float affectTime, PlayerAvatar _playerAvatar = null)
	{
		targetTransform = _targetTransform;
		targetPhysGrabObject = _targetPhysGrabObject;
		playerAvatar = _playerAvatar;
		if ((bool)playerAvatar)
		{
			playerWasTumbling = playerAvatar.isTumbling;
			if (!playerWasTumbling)
			{
				targetColliders = new Collider[1] { playerAvatar.playerAvatarCollision.Collider };
				currentColliderIndex = 0;
				colliderCycleTimer = 0.01f;
			}
			else
			{
				FetchColliders();
			}
		}
		else
		{
			FetchColliders();
		}
		base.transform.position = targetTransform.TransformPoint(targetPhysGrabObject.midPointOffset);
		base.transform.rotation = targetTransform.rotation;
		if (targetColliders.Length != 0)
		{
			SetShapeToCollider(targetColliders[0]);
		}
		timer = affectTime;
		timerTotal = affectTime;
		setupDone = true;
	}

	public void Setup(int photonViewID, float affectTime, int _networkID = 0, double _networkEndTime = 0.0, string _networkResourcePath = null)
	{
		networkID = _networkID;
		networkTargetViewID = photonViewID;
		networkEndTime = _networkEndTime;
		networkResourcePath = _networkResourcePath;
		PhotonView photonView = PhotonView.Find(photonViewID);
		if (photonView == null)
		{
			Object.Destroy(base.gameObject);
			return;
		}
		playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonID(photonViewID);
		targetTransform = photonView.transform;
		if ((bool)playerAvatar)
		{
			if (!playerAvatar.tumble || !playerAvatar.tumble.physGrabObject)
			{
				Object.Destroy(base.gameObject);
				return;
			}
			playerWasTumbling = playerAvatar.isTumbling;
			targetPhysGrabObject = playerAvatar.tumble.physGrabObject;
			if (playerWasTumbling)
			{
				FetchColliders();
			}
			else
			{
				targetColliders = new Collider[1] { playerAvatar.playerAvatarCollision.Collider };
				currentColliderIndex = 0;
				colliderCycleTimer = 0.01f;
			}
		}
		else
		{
			targetPhysGrabObject = photonView.GetComponent<PhysGrabObject>();
			if (!targetPhysGrabObject)
			{
				targetPhysGrabObject = photonView.GetComponentInParent<PhysGrabObject>();
				if (!targetPhysGrabObject)
				{
					targetPhysGrabObject = photonView.GetComponentInChildren<PhysGrabObject>();
					if (!targetPhysGrabObject)
					{
						Object.Destroy(base.gameObject);
						return;
					}
				}
			}
			FetchColliders();
		}
		base.transform.position = targetTransform.TransformPoint(targetPhysGrabObject.midPointOffset);
		base.transform.rotation = targetTransform.rotation;
		if (targetColliders.Length != 0)
		{
			SetShapeToCollider(targetColliders[0]);
		}
		timerTotal = affectTime;
		NetworkTimingSet(affectTime, _networkEndTime);
		setupDone = true;
	}

	public void NetworkTimingSet(float _affectTime, double _networkEndTime)
	{
		timerTotal = Mathf.Max(0f, _affectTime);
		networkEndTime = _networkEndTime;
		timer = ((_networkEndTime > 0.0) ? Mathf.Clamp((float)(_networkEndTime - PhotonNetwork.Time), 0f, timerTotal) : timerTotal);
	}

	private void Update()
	{
		if (!setupDone)
		{
			return;
		}
		if (!targetTransform)
		{
			SemiLogger.LogRuben("no target");
			particles.Stop(withChildren: true);
			return;
		}
		if ((bool)playerAvatar)
		{
			bool isTumbling = playerAvatar.isTumbling;
			if (isTumbling != playerWasTumbling)
			{
				playerWasTumbling = isTumbling;
				if (isTumbling)
				{
					targetPhysGrabObject = playerAvatar.tumble.physGrabObject;
					FetchColliders();
				}
				else
				{
					targetColliders = new Collider[1] { playerAvatar.playerAvatarCollision.Collider };
					currentColliderIndex = 0;
					colliderCycleTimer = 0.01f;
				}
			}
		}
		UpdateSizeFromTargetVolume();
		base.transform.position = targetTransform.TransformPoint(targetPhysGrabObject.midPointOffset);
		base.transform.rotation = (overrideTransformRotation ? overrideRotation : targetTransform.rotation);
		if (targetColliders != null && targetColliders.Length != 0)
		{
			colliderCycleTimer -= Time.deltaTime;
			if (colliderCycleTimer <= 0f)
			{
				colliderCycleTimer = 0.01f;
				currentColliderIndex++;
				if (currentColliderIndex >= targetColliders.Length)
				{
					currentColliderIndex = 0;
				}
			}
			if ((bool)targetColliders[currentColliderIndex])
			{
				SetShapeToCollider(targetColliders[currentColliderIndex]);
			}
		}
		else if (useBoundsForShape)
		{
			ParticleSystem[] array = allParticles;
			for (int i = 0; i < array.Length; i++)
			{
				ParticleSystem.ShapeModule shape = array[i].shape;
				shape.position = Vector3.zero;
				shape.rotation = Vector3.zero;
			}
		}
		else
		{
			ParticleSystem.ShapeModule shape2 = particles.shape;
			shape2.position = Vector3.zero;
			shape2.rotation = Vector3.zero;
		}
		timer -= Time.deltaTime;
		if (timer <= 0f || !targetTransform.gameObject.activeInHierarchy)
		{
			particles.Stop(withChildren: true);
		}
	}

	public float TimerNormalized()
	{
		if (timerTotal <= 0f)
		{
			return 0f;
		}
		return Mathf.Clamp01(timer / timerTotal);
	}
}
