using System.Collections.Generic;
using UnityEngine;

public class ValuableSpiderPotion : MonoBehaviour
{
	public ParticleSystem destroyParticles;

	public ParticleSystem destroyParticlesArachnophobia;

	[Space]
	public GameObject particlesOnOtherPlayers;

	private PhysGrabObject physgrabObject;

	[Space]
	public PhysAudio physAudio;

	public PhysAudio physAudioArachnophobia;

	private List<PlayerAvatar> allPlayers;

	private int playerCount;

	private float activationRadius = 3f;

	private Vector3 valuablePosition;

	private List<PlayerAvatar> affectedPlayers;

	[Header("Screen Spider Effect")]
	public GameObject screenSpiderEffect;

	private void Awake()
	{
		physgrabObject = GetComponent<PhysGrabObject>();
	}

	public void DestroyParticles()
	{
		if (SemiFunc.Arachnophobia())
		{
			destroyParticlesArachnophobia.gameObject.transform.parent = null;
			destroyParticlesArachnophobia.Play();
		}
		else
		{
			destroyParticles.gameObject.transform.parent = null;
			destroyParticles.Play();
		}
		ActivateScreenSpiderEffect();
	}

	private void ActivateScreenSpiderEffect()
	{
		allPlayers = SemiFunc.PlayerGetList();
		valuablePosition = base.transform.position;
		affectedPlayers = new List<PlayerAvatar>();
		for (int i = 0; i < allPlayers.Count; i++)
		{
			if (!(Vector3.Distance(valuablePosition, allPlayers[i].transform.position) > activationRadius))
			{
				affectedPlayers.Add(allPlayers[i]);
			}
		}
		if (affectedPlayers.Contains(PlayerAvatar.instance))
		{
			CameraGlitch.Instance.PlayLong();
			Transform transform = PlayerAvatar.instance.localCamera.transform;
			GameObject obj = Object.Instantiate(screenSpiderEffect, transform.position, Quaternion.identity, transform);
			obj.transform.localPosition = Vector3.zero;
			obj.transform.localRotation = Quaternion.identity;
			obj.GetComponent<ScreenSpiderEffect>().playerAvatar = PlayerAvatar.instance;
		}
		SpawnParticlesOnAffectedPlayers();
	}

	private void SpawnParticlesOnAffectedPlayers()
	{
		for (int i = 0; i < affectedPlayers.Count; i++)
		{
			if (!affectedPlayers[i].isLocal || affectedPlayers[i].localCamera.GetOverrideActive())
			{
				Object.Instantiate(particlesOnOtherPlayers, affectedPlayers[i].transform.position, Quaternion.identity).GetComponent<SpiderSoundLoop>().playerAvatar = affectedPlayers[i];
			}
		}
	}

	public void ArachnophobiaActive()
	{
		physgrabObject.impactDetector.impactAudio = physAudioArachnophobia;
	}

	public void ArachnophobiaInactive()
	{
		physgrabObject.impactDetector.impactAudio = physAudio;
	}
}
