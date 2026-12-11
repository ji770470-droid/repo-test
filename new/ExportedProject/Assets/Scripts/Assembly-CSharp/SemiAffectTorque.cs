using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class SemiAffectTorque : MonoBehaviour
{
	public float torqueStrength = 5f;

	public float forceStrength = 2f;

	private SemiAffect semiAffect;

	private ParticleSystem particles;

	private Vector3 torqueDirection;

	private bool impulse;

	private Vector3 randomTorque;

	private float surgeIntervalTimer;

	private float surgeDuration;

	private float surgeElapsed;

	private bool surgeActive;

	private float surgeMaxBoost = 1f;

	private float surgeTiltAngle = 20f;

	private PhysGrabObject currentEnemyTarget;

	private float enemyTargetRetentionTimer;

	private const float enemyTargetConeAngle = 22.5f;

	private const float enemyTargetRange = 8f;

	private const float enemyTargetRangeSqr = 64f;

	private static readonly float enemyTargetConeCos = Mathf.Cos(MathF.PI / 8f);

	private static readonly RaycastHit[] visionRayBuffer = new RaycastHit[12];

	private static int wallLayerMaskCached;

	private static bool wallLayerMaskInit;

	private Vector3 travelHeading;

	private Vector3 lastSampledPosition;

	private bool lastSampledPositionInit;

	private float travelSampleTimer;

	private const float travelSampleInterval = 0.15f;

	private const float targetTurnBoost = 1.75f;

	private int targetMissedBlips;

	private const int targetMissedBlipsAllowed = 2;

	private Vector3 lastSeenTargetDirection;

	private bool hasLastSeenDirection;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
	private static void RuntimeInitializeOnLoad()
	{
		wallLayerMaskCached = 0;
		wallLayerMaskInit = false;
	}

	private void Awake()
	{
		semiAffect = GetComponent<SemiAffect>();
		particles = GetComponent<ParticleSystem>();
	}

	private void Start()
	{
		if ((bool)semiAffect.playerAvatar)
		{
			semiAffect.timer *= 2f;
			semiAffect.timerTotal *= 2f;
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				semiAffect.playerAvatar.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
				semiAffect.playerAvatar.tumble.TumbleOverrideTime(semiAffect.timerTotal);
			}
			if (semiAffect.playerAvatar.isLocal && (bool)PlayerAvatar.instance)
			{
				PlayerAvatar.instance.activeRollAffect = this;
			}
		}
		semiAffect.useVolumeBasedEmission = true;
		semiAffect.volumeEmissionMultiplierMin = 0.1f;
		semiAffect.volumeEmissionMultiplierMax = 1f;
		semiAffect.volumeEmissionVolumeMin = 0f;
		semiAffect.volumeEmissionVolumeMax = 1f;
		semiAffect.useVolumeBasedSize = true;
		semiAffect.volumeSizeMultiplierMin = 0.5f;
		semiAffect.volumeSizeMultiplierMax = 1f;
		semiAffect.volumeSizeVolumeMin = 0f;
		semiAffect.volumeSizeVolumeMax = 2f;
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if (semiAffect.targetPhysGrabObject != null)
		{
			foreach (PhysGrabber item in semiAffect.targetPhysGrabObject.playerGrabbing.ToList())
			{
				if (!SemiFunc.IsMultiplayer())
				{
					item.ReleaseObject(semiAffect.targetPhysGrabObject.photonView.ViewID, 0.5f);
				}
				else
				{
					item.OverrideGrabRelease(semiAffect.targetPhysGrabObject.photonView.ViewID);
				}
			}
			EnemyParent componentInParent = semiAffect.targetPhysGrabObject.GetComponentInParent<EnemyParent>();
			if ((bool)componentInParent)
			{
				componentInParent.Enemy.StateStunned.Set(semiAffect.timerTotal);
			}
		}
		surgeIntervalTimer = UnityEngine.Random.Range(1f, 3f);
		enemyTargetRetentionTimer = UnityEngine.Random.Range(0f, 1f);
	}

	private void FixedUpdate()
	{
		if (!semiAffect.targetPhysGrabObject || semiAffect.TimerNormalized() <= 0f || !SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		Rigidbody rb = semiAffect.targetPhysGrabObject.rb;
		torqueDirection = semiAffect.direction.normalized;
		semiAffect.targetPhysGrabObject.OverrideMaterial(SemiFunc.PhysicMaterialSticky());
		if ((bool)semiAffect.playerAvatar)
		{
			ApplyPlayerRollLogic(rb);
			return;
		}
		UpdateTravelHeading();
		Vector3 intendedDirection = ((!(travelHeading.sqrMagnitude > 0.0001f)) ? torqueDirection : travelHeading);
		UpdateEnemyTarget(intendedDirection);
		if ((bool)currentEnemyTarget)
		{
			Vector3 vector = currentEnemyTarget.midPoint - semiAffect.targetPhysGrabObject.midPoint;
			vector.y = 0f;
			if (vector.sqrMagnitude > 0.01f)
			{
				torqueDirection = vector.normalized;
			}
		}
		else if (hasLastSeenDirection)
		{
			torqueDirection = lastSeenTargetDirection;
		}
		float num = 0f;
		Vector3 vector2 = torqueDirection;
		if (!surgeActive)
		{
			surgeIntervalTimer -= Time.fixedDeltaTime;
			if (surgeIntervalTimer <= 0f)
			{
				surgeActive = true;
				surgeDuration = UnityEngine.Random.Range(0.5f, 2f);
				surgeMaxBoost = UnityEngine.Random.Range(1.25f, 2.5f);
				surgeElapsed = 0f;
			}
		}
		if (surgeActive)
		{
			surgeElapsed += Time.fixedDeltaTime;
			if (surgeElapsed >= surgeDuration)
			{
				surgeActive = false;
				surgeIntervalTimer = UnityEngine.Random.Range(1f, 3f);
			}
			else
			{
				num = Mathf.Sin(surgeElapsed / surgeDuration * MathF.PI);
				Vector3 axis = Vector3.Cross(Vector3.up, torqueDirection);
				if (axis.sqrMagnitude > 0.0001f)
				{
					axis.Normalize();
					vector2 = Quaternion.AngleAxis(surgeTiltAngle * num, axis) * torqueDirection;
				}
			}
		}
		float num2 = Mathf.Lerp(1f, surgeMaxBoost, num);
		float num3 = (currentEnemyTarget ? 1.75f : 1f);
		float maxSpeed = (currentEnemyTarget ? 14f : 10f);
		Vector3 vector3 = SemiFunc.PhysFollowDirection(rb.transform, torqueDirection, rb, maxSpeed);
		rb.AddTorque(vector3 * torqueStrength * 3f * rb.mass * num2 * num3, ForceMode.Force);
		Vector3 vector4 = SemiFunc.PhysFollowPosition(rb.position, rb.position + vector2, rb.linearVelocity, maxSpeed);
		rb.AddForce(vector4 * forceStrength * rb.mass * num2 * num3, ForceMode.Force);
	}

	private void UpdateTravelHeading()
	{
		Vector3 midPoint = semiAffect.targetPhysGrabObject.midPoint;
		if (!lastSampledPositionInit)
		{
			lastSampledPosition = midPoint;
			lastSampledPositionInit = true;
			travelSampleTimer = 0.15f;
			return;
		}
		travelSampleTimer -= Time.fixedDeltaTime;
		if (!(travelSampleTimer > 0f))
		{
			travelSampleTimer = 0.15f;
			Vector3 vector = midPoint - lastSampledPosition;
			vector.y = 0f;
			lastSampledPosition = midPoint;
			if (!(vector.sqrMagnitude < 0.04f))
			{
				travelHeading = vector.normalized;
			}
		}
	}

	private void UpdateEnemyTarget(Vector3 _intendedDirection)
	{
		if ((bool)currentEnemyTarget && !currentEnemyTarget.gameObject.activeInHierarchy)
		{
			ClearEnemyTarget();
		}
		enemyTargetRetentionTimer -= Time.fixedDeltaTime;
		if (enemyTargetRetentionTimer > 0f)
		{
			return;
		}
		enemyTargetRetentionTimer = UnityEngine.Random.Range(1f, 5f);
		if (!EnemyDirector.instance)
		{
			ClearEnemyTarget();
			return;
		}
		Vector3 heading = _intendedDirection;
		heading.y = 0f;
		if (heading.sqrMagnitude < 0.0001f)
		{
			return;
		}
		heading.Normalize();
		if (!wallLayerMaskInit)
		{
			wallLayerMaskCached = LayerMask.GetMask("Default");
			wallLayerMaskInit = true;
		}
		Vector3 midPoint = semiAffect.targetPhysGrabObject.midPoint;
		if ((bool)currentEnemyTarget)
		{
			if (IsEnemyVisible(currentEnemyTarget, midPoint, heading))
			{
				targetMissedBlips = 0;
				StoreLastSeenDirection(midPoint);
				return;
			}
			targetMissedBlips++;
			if (targetMissedBlips < 2)
			{
				return;
			}
			ClearEnemyTarget();
		}
		EnemyParent componentInParent = semiAffect.targetPhysGrabObject.GetComponentInParent<EnemyParent>();
		PhysGrabObject physGrabObject = FindBestEnemyInCone(midPoint, heading, componentInParent);
		if ((bool)physGrabObject)
		{
			currentEnemyTarget = physGrabObject;
			targetMissedBlips = 0;
			StoreLastSeenDirection(midPoint);
		}
	}

	private bool IsEnemyVisible(PhysGrabObject _enemyPGO, Vector3 _origin, Vector3 _heading)
	{
		Vector3 vector = _enemyPGO.midPoint - _origin;
		float sqrMagnitude = vector.sqrMagnitude;
		if (sqrMagnitude > 64f)
		{
			return false;
		}
		if (sqrMagnitude < 0.0025f)
		{
			return false;
		}
		float num = Mathf.Sqrt(sqrMagnitude);
		Vector3 direction = vector / num;
		if (_heading.x * direction.x + _heading.y * direction.y + _heading.z * direction.z < enemyTargetConeCos)
		{
			return false;
		}
		int num2 = Physics.RaycastNonAlloc(_origin, direction, visionRayBuffer, num, wallLayerMaskCached, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < num2; i++)
		{
			if (visionRayBuffer[i].collider.gameObject.CompareTag("Wall"))
			{
				return false;
			}
		}
		return true;
	}

	private PhysGrabObject FindBestEnemyInCone(Vector3 _origin, Vector3 _heading, EnemyParent _selfEnemy)
	{
		PhysGrabObject result = null;
		float num = 64f;
		List<EnemyParent> enemiesSpawned = EnemyDirector.instance.enemiesSpawned;
		for (int i = 0; i < enemiesSpawned.Count; i++)
		{
			EnemyParent enemyParent = enemiesSpawned[i];
			if (!enemyParent || ((bool)_selfEnemy && enemyParent == _selfEnemy) || !enemyParent.Enemy || !enemyParent.Enemy.HasRigidbody)
			{
				continue;
			}
			PhysGrabObject physGrabObject = enemyParent.Enemy.Rigidbody.physGrabObject;
			if (!physGrabObject || physGrabObject == semiAffect.targetPhysGrabObject)
			{
				continue;
			}
			Vector3 vector = physGrabObject.midPoint - _origin;
			float sqrMagnitude = vector.sqrMagnitude;
			if (sqrMagnitude > num || sqrMagnitude < 0.0025f)
			{
				continue;
			}
			float num2 = Mathf.Sqrt(sqrMagnitude);
			Vector3 direction = vector / num2;
			if (_heading.x * direction.x + _heading.y * direction.y + _heading.z * direction.z < enemyTargetConeCos)
			{
				continue;
			}
			int num3 = Physics.RaycastNonAlloc(_origin, direction, visionRayBuffer, num2, wallLayerMaskCached, QueryTriggerInteraction.Ignore);
			bool flag = false;
			for (int j = 0; j < num3; j++)
			{
				if (visionRayBuffer[j].collider.gameObject.CompareTag("Wall"))
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				num = sqrMagnitude;
				result = physGrabObject;
			}
		}
		return result;
	}

	private void StoreLastSeenDirection(Vector3 _origin)
	{
		if ((bool)currentEnemyTarget)
		{
			Vector3 vector = currentEnemyTarget.midPoint - _origin;
			vector.y = 0f;
			if (!(vector.sqrMagnitude < 0.01f))
			{
				lastSeenTargetDirection = vector.normalized;
				hasLastSeenDirection = true;
			}
		}
	}

	private void ClearEnemyTarget()
	{
		currentEnemyTarget = null;
		targetMissedBlips = 0;
	}

	private void ApplyPlayerRollLogic(Rigidbody _rb)
	{
		if (!semiAffect.playerAvatar.tumble.isTumbling)
		{
			semiAffect.playerAvatar.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
		}
		semiAffect.playerAvatar.tumble.TumbleOverrideTime(0.5f);
		Vector3 forward = semiAffect.playerAvatar.localCamera.GetOverrideTransform().forward;
		if (SemiFunc.OnGroundCheck(_rb.position, 1.5f, semiAffect.targetPhysGrabObject))
		{
			Vector3 vector = SemiFunc.PhysFollowDirection(_rb.transform, forward, _rb, 20f);
			_rb.AddTorque(vector * 2.5f / _rb.mass, ForceMode.Force);
			Vector3 vector2 = SemiFunc.PhysFollowPosition(_rb.position, _rb.position + forward * 2.5f, _rb.linearVelocity, 25f);
			_rb.AddForce(vector2 * 2f / _rb.mass, ForceMode.Force);
		}
		semiAffect.playerAvatar.tumble.OverrideDisableLookAtCamera(0.5f);
	}

	public float TimerNormalized()
	{
		if (!semiAffect)
		{
			return 0f;
		}
		return semiAffect.TimerNormalized();
	}

	private void OnDestroy()
	{
		if ((bool)semiAffect && (bool)semiAffect.playerAvatar && semiAffect.playerAvatar.isLocal && (bool)PlayerAvatar.instance && PlayerAvatar.instance.activeRollAffect == this)
		{
			PlayerAvatar.instance.activeRollAffect = null;
		}
	}

	private void CameraShakeLogic()
	{
		if (semiAffect.staffFeedback && semiAffect.isActiveAndEnabled)
		{
			PhysGrabObject targetPhysGrabObject = semiAffect.targetPhysGrabObject;
			if ((bool)targetPhysGrabObject && targetPhysGrabObject.gameObject.activeInHierarchy && !(semiAffect.timer <= 0f))
			{
				float num = Mathf.Clamp01(Mathf.Max(targetPhysGrabObject.rbVelocity.magnitude, targetPhysGrabObject.rbAngularVelocity.magnitude) / 8f);
				float strength = 2.5f * num * Mathf.Clamp01(semiAffect.timer / 0.5f);
				GameDirector.instance.CameraShake.ShakeDistance(strength, 1f, 5f, targetPhysGrabObject.centerPoint, 0.1f);
			}
		}
	}

	private void Update()
	{
		CameraShakeLogic();
		if (!impulse && (bool)semiAffect.targetPhysGrabObject)
		{
			impulse = true;
			Rigidbody rb = semiAffect.targetPhysGrabObject.rb;
			PhysGrabHinge component = semiAffect.targetPhysGrabObject.GetComponent<PhysGrabHinge>();
			if ((bool)component && (bool)component.joint)
			{
				component.joint.breakForce = 0f;
				component.joint.breakTorque = 0f;
			}
			randomTorque = UnityEngine.Random.insideUnitSphere.normalized;
			if (semiAffect.flatTorque)
			{
				Vector3 vector = new Vector3(UnityEngine.Random.Range(-1f, 1f), 0f, UnityEngine.Random.Range(-1f, 1f));
				if (vector.sqrMagnitude < 0.0001f)
				{
					vector = Vector3.forward;
				}
				randomTorque = vector.normalized;
			}
			if (!semiAffect.playerAvatar)
			{
				Vector3 vector2 = Vector3.Lerp(semiAffect.direction, Vector3.up, 0.5f).normalized;
				if (semiAffect.flatTorque)
				{
					vector2 = semiAffect.direction;
					vector2.y = 0f;
					if (vector2.sqrMagnitude < 0.0001f)
					{
						vector2 = Vector3.forward;
					}
					vector2.Normalize();
				}
				Vector3 vector3 = vector2 * 5f * rb.mass;
				semiAffect.targetPhysGrabObject.FreezeForces(0.1f, vector3 * 2f, randomTorque);
			}
		}
		particles.transform.Rotate(torqueDirection, 5f * Time.deltaTime);
	}
}
