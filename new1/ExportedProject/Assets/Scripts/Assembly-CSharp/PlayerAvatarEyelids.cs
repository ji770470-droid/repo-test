using UnityEngine;

public class PlayerAvatarEyelids : MonoBehaviour
{
	private PlayerAvatarVisuals playerVisuals;

	private void Start()
	{
		playerVisuals = GetComponentInParent<PlayerAvatarVisuals>();
	}

	private void Update()
	{
		Quaternion localRotation = base.transform.localRotation;
		base.transform.localRotation = Quaternion.LookRotation(base.transform.forward, playerVisuals.transform.up);
		base.transform.localRotation = Quaternion.Euler(localRotation.x, localRotation.y, base.transform.localRotation.eulerAngles.z);
	}
}
