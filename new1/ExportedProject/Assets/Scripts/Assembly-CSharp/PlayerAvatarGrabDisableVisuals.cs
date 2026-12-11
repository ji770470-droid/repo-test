using UnityEngine;

public class PlayerAvatarGrabDisableVisuals : MonoBehaviour
{
	public Light grabDisableLight;

	public ParticleSystem grabDisableParticles;

	private PhysGrabber physGrabber;

	private Transform physGrabBeamOrigin;

	private PlayerAvatar playerAvatar;

	private void Start()
	{
		PhysGrabBeam componentInParent = GetComponentInParent<PhysGrabBeam>();
		physGrabber = componentInParent.playerAvatar.GetComponent<PhysGrabber>();
		if (!physGrabber.isLocal)
		{
			physGrabBeamOrigin = componentInParent.PhysGrabPointOriginClient;
		}
		else
		{
			physGrabBeamOrigin = componentInParent.PhysGrabPointOrigin;
		}
		playerAvatar = componentInParent.playerAvatar;
		base.transform.parent = playerAvatar.transform.parent;
		grabDisableLight.enabled = false;
		if (grabDisableParticles.isPlaying)
		{
			grabDisableParticles.Stop();
		}
	}

	private void Update()
	{
		if (physGrabber.isLocal)
		{
			Transform overrideTransform = playerAvatar.localCamera.GetOverrideTransform();
			base.transform.position = overrideTransform.position + overrideTransform.forward * 0.5f;
		}
		else
		{
			base.transform.position = physGrabBeamOrigin.position;
		}
		if (physGrabber.overrideDisableSpecialGrabPowersTimer > 0f && !playerAvatar.isDisabled && playerAvatar.upgradeTumbleClimb > 0f)
		{
			if (!grabDisableLight.enabled)
			{
				grabDisableParticles.Play();
				grabDisableLight.enabled = true;
			}
		}
		else if (grabDisableLight.enabled)
		{
			grabDisableParticles.Stop();
			grabDisableLight.enabled = false;
		}
	}
}
