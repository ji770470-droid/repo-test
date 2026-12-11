using UnityEngine;

public class KineticUngrabbablePhysGrabObject : MonoBehaviour
{
	private PhysGrabObject physGrabObject;

	private void Start()
	{
		physGrabObject = GetComponent<PhysGrabObject>();
	}

	private void Update()
	{
		physGrabObject.OverrideKinematic();
		physGrabObject.OverrideGrabDisable();
		physGrabObject.OverrideDroneTargetDisable();
	}
}
