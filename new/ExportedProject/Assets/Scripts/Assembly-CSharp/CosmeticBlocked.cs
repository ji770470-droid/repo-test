using UnityEngine;

public class CosmeticBlocked : MonoBehaviour
{
	public enum SpringDirection
	{
		X = 0,
		Y = 1,
		Z = 2,
		XZ = 3
	}

	internal bool blocked;

	private bool blockedPrevious;

	private bool debugLive;

	private bool debugBlocked;

	private float blockedSwitchTimer;

	private float blockedCooldownTimer;

	internal Cosmetic cosmetic;

	public Collider blockedCollider;

	private SphereCollider sphereCollider;

	private BoxCollider boxCollider;

	private bool colliderIsBox = true;

	public Transform transformUnblocked;

	public Transform transformBlocked;

	[Space]
	public Transform transformAnimation;

	private LayerMask layerMask;

	public float playerImpulseForce = 1f;

	public Vector3 playerImpulseDirection = Vector3.up;

	public bool separateSpringMultipliers;

	public float springMultiplier = 1f;

	public float springMultiplierBlocked = 1f;

	public float springMultiplierUnblocked = 1f;

	public SpringDirection springDirection = SpringDirection.Y;

	public SpringFloat spring;

	private void Awake()
	{
		boxCollider = blockedCollider.GetComponent<BoxCollider>();
		if (!boxCollider)
		{
			sphereCollider = blockedCollider.GetComponent<SphereCollider>();
			sphereCollider.isTrigger = true;
			if (!Mathf.Approximately(base.transform.localScale.z, base.transform.localScale.x) || !Mathf.Approximately(base.transform.localScale.z, base.transform.localScale.y))
			{
				Debug.LogError("COSMETIC BLOCKED: Sphere Collider must be uniform scale!", base.transform.gameObject);
			}
			colliderIsBox = false;
		}
		else
		{
			boxCollider.isTrigger = true;
		}
		layerMask = (int)SemiFunc.LayerMaskGetPhysGrabObject() + LayerMask.GetMask("Default") + LayerMask.GetMask("Enemy");
		transformBlocked.gameObject.SetActive(value: false);
		transformUnblocked.gameObject.SetActive(value: true);
		blockedCollider.gameObject.layer = LayerMask.NameToLayer("Triggers");
	}

	private void Start()
	{
	}

	private void Update()
	{
		if (!CollisionChecksDisabled())
		{
			CollisionLogic();
			AnimationLogic();
		}
	}

	private bool CollisionChecksDisabled()
	{
		if (!cosmetic.playerCosmetics || ((bool)cosmetic.playerCosmetics.deathHead && !cosmetic.playerCosmetics.deathHead.triggered))
		{
			return true;
		}
		return false;
	}

	private void CollisionLogic()
	{
		if (blockedCooldownTimer > 0f)
		{
			blockedCooldownTimer -= Time.deltaTime;
		}
		if (blockedSwitchTimer > 0f)
		{
			blockedSwitchTimer -= Time.deltaTime;
		}
		else
		{
			if (!SemiFunc.PerSecond(10f, this))
			{
				return;
			}
			if (!cosmetic.playerCosmetics.playerAvatarVisuals || !cosmetic.playerCosmetics.playerAvatarVisuals.isMenuAvatar)
			{
				Collider[] array;
				if (colliderIsBox)
				{
					Vector3 center = blockedCollider.transform.TransformPoint(boxCollider.center);
					Vector3 vector = new Vector3(blockedCollider.transform.lossyScale.x * boxCollider.size.x, blockedCollider.transform.lossyScale.y * boxCollider.size.y, blockedCollider.transform.lossyScale.z * boxCollider.size.z);
					array = Physics.OverlapBox(center, vector * 0.5f, blockedCollider.transform.rotation, layerMask, QueryTriggerInteraction.Collide);
				}
				else
				{
					Vector3 center2 = blockedCollider.bounds.center;
					float radius = blockedCollider.transform.lossyScale.x * sphereCollider.radius;
					array = Physics.OverlapSphere(center2, radius, layerMask, QueryTriggerInteraction.Collide);
				}
				Collider[] array2 = array;
				foreach (Collider collider in array2)
				{
					if (!(collider.transform.name == "Health Grab") && !collider.GetComponentInParent<PlayerDeathHead>() && !collider.GetComponentInParent<PlayerTumble>())
					{
						blocked = true;
						blockedCooldownTimer = 0.25f;
						return;
					}
				}
			}
			if (blockedCooldownTimer <= 0f)
			{
				blocked = false;
			}
		}
	}

	private void AnimationLogic()
	{
		if (blocked != blockedPrevious)
		{
			blockedSwitchTimer = 0.1f;
			if (blocked)
			{
				transformBlocked.gameObject.SetActive(value: true);
				transformUnblocked.gameObject.SetActive(value: false);
				float num = springMultiplier;
				if (separateSpringMultipliers)
				{
					num = springMultiplierBlocked;
				}
				spring.lastPosition = 0.5f * num;
				spring.springVelocity = -10f * num;
				if (cosmetic.cosmeticParent != null && (bool)cosmetic.cosmeticParent.springImpulse)
				{
					cosmetic.cosmeticParent.springImpulse.Impulse(_inverted: false, playerImpulseForce, playerImpulseDirection);
				}
			}
			else
			{
				transformBlocked.gameObject.SetActive(value: false);
				transformUnblocked.gameObject.SetActive(value: true);
				float num2 = springMultiplier;
				if (separateSpringMultipliers)
				{
					num2 = springMultiplierUnblocked;
				}
				spring.lastPosition = -0.5f * num2;
				spring.springVelocity = 10f * num2;
				if (cosmetic.cosmeticParent != null && (bool)cosmetic.cosmeticParent.springImpulse)
				{
					cosmetic.cosmeticParent.springImpulse.Impulse(_inverted: true, playerImpulseForce, playerImpulseDirection);
				}
			}
			blockedPrevious = blocked;
		}
		float num3 = SemiFunc.SpringFloatGet(spring, 0f);
		switch (springDirection)
		{
		case SpringDirection.X:
			transformAnimation.localScale = new Vector3(1f + num3, 1f - num3 * 0.5f, 1f - num3 * 0.5f);
			break;
		case SpringDirection.Y:
			transformAnimation.localScale = new Vector3(1f - num3 * 0.5f, 1f + num3, 1f - num3 * 0.5f);
			break;
		case SpringDirection.Z:
			transformAnimation.localScale = new Vector3(1f - num3 * 0.5f, 1f - num3 * 0.5f, 1f + num3);
			break;
		case SpringDirection.XZ:
			transformAnimation.localScale = new Vector3(1f + num3 * 0.5f, 1f - num3 * 0.5f, 1f + num3);
			break;
		}
	}
}
