using UnityEngine;

public class PlayerCollisionGrounded : MonoBehaviour
{
	public static PlayerCollisionGrounded instance;

	public PlayerCollisionController CollisionController;

	internal bool Grounded;

	private float GroundedTimer;

	public LayerMask LayerMask;

	private SphereCollider Collider;

	private float ColliderRadiusDefault;

	private float ColliderRadiusScaleTimer;

	[HideInInspector]
	public bool physRiding;

	[HideInInspector]
	public int physRidingID;

	[HideInInspector]
	public Vector3 physRidingPosition;

	private PhysGrabObject physRidingOverrideObject;

	private float physRidingOverrideTimer;

	internal bool onPhysObject;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
		Collider = GetComponent<SphereCollider>();
		ColliderRadiusDefault = Collider.radius;
	}

	private void GroundedCheck()
	{
		GroundedTimer -= 1f * Time.deltaTime;
		physRiding = false;
		onPhysObject = false;
		if (CollisionController.GroundedDisableTimer <= 0f)
		{
			Collider[] array = Physics.OverlapSphere(base.transform.position, Collider.radius, LayerMask, QueryTriggerInteraction.Ignore);
			if (array.Length != 0)
			{
				int num = 0;
				if (LevelGenerator.Instance.Generated)
				{
					Collider[] array2 = array;
					foreach (Collider collider in array2)
					{
						if (!collider.gameObject.CompareTag("Phys Grab Object"))
						{
							continue;
						}
						onPhysObject = true;
						PhysGrabObject physGrabObject = collider.gameObject.GetComponent<PhysGrabObject>();
						if (!physGrabObject)
						{
							physGrabObject = collider.gameObject.GetComponentInParent<PhysGrabObject>();
						}
						if (!physGrabObject || physGrabObject.physRidingDisabled)
						{
							continue;
						}
						if (!PlayerController.instance.JumpGroundedObjects.Contains(physGrabObject))
						{
							PlayerController.instance.JumpGroundedObjects.Add(physGrabObject);
						}
						if ((bool)physGrabObject.GetComponent<PlayerTumble>())
						{
							num++;
							continue;
						}
						RoomVolumeCheck roomVolumeCheck = physGrabObject.roomVolumeCheck;
						if ((bool)roomVolumeCheck && roomVolumeCheck.currentSize.magnitude > 1f)
						{
							physRiding = true;
							physRidingID = physGrabObject.photonView.ViewID;
							physRidingPosition = physGrabObject.photonView.transform.InverseTransformPoint(PlayerController.instance.transform.position);
						}
					}
				}
				if (num != array.Length)
				{
					GroundedTimer = 0.1f;
					Grounded = true;
				}
			}
		}
		PhysRidingOverrideTick();
		if (GroundedTimer < 0f)
		{
			Grounded = false;
		}
	}

	public void OverridePhysRiding(PhysGrabObject _physGrabObject)
	{
		physRidingOverrideObject = _physGrabObject;
		physRidingOverrideTimer = 0.1f;
	}

	private void PhysRidingOverrideTick()
	{
		if (!(physRidingOverrideTimer <= 0f))
		{
			if ((bool)physRidingOverrideObject)
			{
				physRiding = true;
				physRidingID = physRidingOverrideObject.photonView.ViewID;
				physRidingPosition = physRidingOverrideObject.photonView.transform.InverseTransformPoint(PlayerController.instance.transform.position);
			}
			physRidingOverrideTimer -= Time.deltaTime;
		}
	}

	private void Update()
	{
		GroundedCheck();
		CollisionController.Grounded = Grounded;
		if (!Grounded)
		{
			if (PlayerController.instance.rb.linearVelocity.magnitude < 0.1f)
			{
				ColliderRadiusScaleTimer += Time.deltaTime;
			}
			else
			{
				ColliderRadiusScaleTimer = 0f;
			}
			if (ColliderRadiusScaleTimer >= 0.5f)
			{
				Collider.radius += 0.05f * Time.deltaTime;
			}
		}
		if (PlayerController.instance.rb.linearVelocity.magnitude > 0.1f)
		{
			Collider.radius = ColliderRadiusDefault;
		}
	}
}
