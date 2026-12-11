using UnityEngine;

public class SemiAffectBounce : MonoBehaviour
{
	private SemiAffect semiAffect;

	public float bounceSpeedMin = 12f;

	public float bounceDetectAngle = 45f;

	public float bounceDetectSpeedDropFraction = 0.5f;

	public float bounceCooldownDuration = 0.15f;

	public float bounceEffectSpeedThreshold = 2f;

	public float bounceHomingAngle = 25f;

	public float bounceHomingRange = 30f;

	public float bounceHomingChance = 0.3f;

	public float bounceScatterAngle = 40f;

	public float travelSpeedMinimum = 45f;

	public float fakedGravityStrength = 5f;

	public ParticleSystem particlesBounce;

	public Sound soundBounce;

	private Rigidbody targetRb;

	private Vector3 masterVelocityPrevious;

	private float masterBounceCooldownTimer;

	private Vector3 observedPositionPrevious;

	private Vector3 observedVelocityPrevious;

	private float observedBounceCooldownTimer;

	private bool observedStarted;

	private void Awake()
	{
		semiAffect = GetComponent<SemiAffect>();
	}

	private void Start()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !semiAffect.targetPhysGrabObject)
		{
			return;
		}
		if ((bool)semiAffect.playerAvatar)
		{
			if (!semiAffect.playerAvatar.isTumbling)
			{
				semiAffect.playerAvatar.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
			}
			semiAffect.playerAvatar.tumble.TumbleOverrideTime(semiAffect.timerTotal);
		}
		targetRb = semiAffect.targetPhysGrabObject.rb;
		masterVelocityPrevious = targetRb.linearVelocity;
	}

	private void Update()
	{
		if ((bool)semiAffect.targetPhysGrabObject && !(semiAffect.TimerNormalized() <= 0f))
		{
			KeepTargetSafe();
			ObservedBounceEffectLogic();
			if (observedBounceCooldownTimer > 0f)
			{
				observedBounceCooldownTimer -= Time.deltaTime;
			}
		}
	}

	private void FixedUpdate()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)semiAffect && (bool)semiAffect.targetPhysGrabObject && (bool)targetRb && !(semiAffect.TimerNormalized() <= 0f))
		{
			MasterBounceLogic();
			MasterFakedGravityLogic();
			MasterMinimumSpeedLogic();
			if (masterBounceCooldownTimer > 0f)
			{
				masterBounceCooldownTimer -= Time.fixedDeltaTime;
			}
			masterVelocityPrevious = targetRb.linearVelocity;
		}
	}

	private void KeepTargetSafe()
	{
		semiAffect.targetPhysGrabObject.OverrideIndestructible();
		semiAffect.targetPhysGrabObject.OverrideZeroGravity();
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)semiAffect.playerAvatar)
		{
			if (!semiAffect.playerAvatar.isTumbling)
			{
				semiAffect.playerAvatar.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
			}
			semiAffect.playerAvatar.tumble.TumbleOverrideTime(0.5f);
			semiAffect.playerAvatar.FallDamageResetSet(0.1f);
		}
	}

	private void MasterBounceLogic()
	{
		if (masterBounceCooldownTimer > 0f)
		{
			return;
		}
		Vector3 linearVelocity = targetRb.linearVelocity;
		float magnitude = masterVelocityPrevious.magnitude;
		if (!(magnitude <= 1f))
		{
			float num = Vector3.Angle(masterVelocityPrevious, linearVelocity);
			bool flag = linearVelocity.magnitude < magnitude * bounceDetectSpeedDropFraction;
			if (!(num <= bounceDetectAngle) || flag)
			{
				Vector3 normalized = (linearVelocity - masterVelocityPrevious).normalized;
				Vector3 naturalDirection = Vector3.Reflect(masterVelocityPrevious.normalized, normalized);
				naturalDirection = BounceHomingDirection(naturalDirection);
				float num2 = Mathf.Max(magnitude, bounceSpeedMin);
				targetRb.linearVelocity = naturalDirection * num2;
				masterBounceCooldownTimer = bounceCooldownDuration;
			}
		}
	}

	private void MasterFakedGravityLogic()
	{
		targetRb.linearVelocity += Vector3.down * fakedGravityStrength * Time.fixedDeltaTime;
	}

	private void MasterMinimumSpeedLogic()
	{
		Vector3 linearVelocity = targetRb.linearVelocity;
		float magnitude = linearVelocity.magnitude;
		if (!(magnitude >= travelSpeedMinimum) && !(magnitude <= 0.01f))
		{
			targetRb.linearVelocity = linearVelocity.normalized * travelSpeedMinimum;
		}
	}

	private Vector3 BounceHomingDirection(Vector3 _naturalDirection)
	{
		if (Random.value > bounceHomingChance)
		{
			return BounceScatterDirection(_naturalDirection);
		}
		Vector3 centerPoint = semiAffect.targetPhysGrabObject.centerPoint;
		if (BounceHomingPlayerFind(centerPoint, _naturalDirection, out var _targetPoint))
		{
			return (_targetPoint - centerPoint).normalized;
		}
		if (BounceHomingEnemyFind(centerPoint, _naturalDirection, out var _targetPoint2))
		{
			return (_targetPoint2 - centerPoint).normalized;
		}
		return BounceScatterDirection(_naturalDirection);
	}

	private Vector3 BounceScatterDirection(Vector3 _naturalDirection)
	{
		Vector3 normalized = Vector3.Cross(_naturalDirection, Random.onUnitSphere).normalized;
		return Quaternion.AngleAxis(bounceScatterAngle * Random.value * Random.value, normalized) * _naturalDirection;
	}

	private bool BounceHomingPlayerFind(Vector3 _origin, Vector3 _naturalDirection, out Vector3 _targetPoint)
	{
		_targetPoint = Vector3.zero;
		float num = bounceHomingRange;
		bool result = false;
		foreach (PlayerAvatar item in SemiFunc.PlayerGetAllPlayerAvatarWithinRange(bounceHomingRange, _origin, doRaycastCheck: true, SemiFunc.LayerMaskGetVisionObstruct()))
		{
			if (item == semiAffect.playerAvatar)
			{
				continue;
			}
			Vector3 center = item.playerAvatarCollision.Collider.bounds.center;
			if (!(Vector3.Angle(_naturalDirection, center - _origin) > bounceHomingAngle))
			{
				float num2 = Vector3.Distance(_origin, center);
				if (!(num2 >= num))
				{
					num = num2;
					_targetPoint = center;
					result = true;
				}
			}
		}
		return result;
	}

	private bool BounceHomingEnemyFind(Vector3 _origin, Vector3 _naturalDirection, out Vector3 _targetPoint)
	{
		_targetPoint = Vector3.zero;
		if (!EnemyDirector.instance)
		{
			return false;
		}
		float num = bounceHomingRange;
		bool result = false;
		EnemyParent componentInParent = semiAffect.targetPhysGrabObject.GetComponentInParent<EnemyParent>();
		foreach (EnemyParent item in EnemyDirector.instance.enemiesSpawned)
		{
			if (!item || item.DespawnedTimer > 0f || item == componentInParent || !item.Enemy)
			{
				continue;
			}
			Vector3 position = item.Enemy.CenterTransform.position;
			if (!(Vector3.Angle(_naturalDirection, position - _origin) > bounceHomingAngle))
			{
				float num2 = Vector3.Distance(_origin, position);
				if (!(num2 >= num) && !BounceHomingWallBlocked(_origin, position))
				{
					num = num2;
					_targetPoint = position;
					result = true;
				}
			}
		}
		return result;
	}

	private bool BounceHomingWallBlocked(Vector3 _origin, Vector3 _targetPoint)
	{
		Vector3 direction = _targetPoint - _origin;
		RaycastHit[] array = Physics.RaycastAll(_origin, direction, direction.magnitude, SemiFunc.LayerMaskGetVisionObstruct(), QueryTriggerInteraction.Ignore);
		foreach (RaycastHit raycastHit in array)
		{
			if (raycastHit.collider.gameObject.CompareTag("Wall"))
			{
				return true;
			}
		}
		return false;
	}

	private void ObservedBounceEffectLogic()
	{
		if (Time.deltaTime <= 0f)
		{
			return;
		}
		Vector3 centerPoint = semiAffect.targetPhysGrabObject.centerPoint;
		if (!observedStarted)
		{
			observedStarted = true;
			observedPositionPrevious = centerPoint;
			return;
		}
		Vector3 to = (centerPoint - observedPositionPrevious) / Time.deltaTime;
		observedPositionPrevious = centerPoint;
		if (observedBounceCooldownTimer <= 0f && observedVelocityPrevious.magnitude > bounceEffectSpeedThreshold && Vector3.Angle(observedVelocityPrevious, to) > bounceDetectAngle)
		{
			BounceEffect(centerPoint);
			observedBounceCooldownTimer = bounceCooldownDuration;
		}
		observedVelocityPrevious = to;
	}

	private void BounceEffect(Vector3 _position)
	{
		if ((bool)particlesBounce)
		{
			particlesBounce.transform.position = _position;
			particlesBounce.Play(withChildren: true);
		}
		soundBounce.Play(_position);
	}
}
