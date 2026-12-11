using System.Linq;
using Photon.Pun;
using UnityEngine;

public class ValuableCauldronBox : MonoBehaviour
{
	private PhysGrabObjectImpactDetector impactDetector;

	private PhysGrabObject physGrabObject;

	public GameObject box;

	public GameObject cauldron;

	public ParticleSystem cardboardParticles;

	public ParticleSystem bitParticles;

	public Sound boxBreakSound;

	public PhysAudio cauldronPhysAudio;

	private bool trapTriggered;

	private PhotonView photonView;

	private ValuableObject valuableObject;

	private void Start()
	{
		physGrabObject = GetComponent<PhysGrabObject>();
		photonView = GetComponent<PhotonView>();
		valuableObject = GetComponent<ValuableObject>();
		impactDetector = GetComponent<PhysGrabObjectImpactDetector>();
		cauldron.SetActive(value: false);
	}

	public void TrapActivate()
	{
		if (!trapTriggered && SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("TrapActivateRPC", RpcTarget.All);
			}
			else
			{
				TrapActivateRPC();
			}
		}
	}

	[PunRPC]
	private void TrapActivateRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && !trapTriggered)
		{
			GrabRelease();
			boxBreakSound.Play(physGrabObject.centerPoint);
			cardboardParticles.Play(withChildren: true);
			bitParticles.Play(withChildren: true);
			Object.Destroy(box.gameObject);
			cauldron.SetActive(value: true);
			trapTriggered = true;
			impactDetector.ChangePhysAudio(cauldronPhysAudio);
		}
	}

	public void GrabRelease()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		bool flag = false;
		foreach (PhysGrabber item in physGrabObject.playerGrabbing.ToList())
		{
			if (!SemiFunc.IsMultiplayer())
			{
				item.ReleaseObject(photonView.ViewID);
			}
			else
			{
				item.OverrideGrabRelease(photonView.ViewID, 0.1f);
			}
			flag = true;
		}
		if (flag)
		{
			if (GameManager.instance.gameMode == 0)
			{
				GrabReleaseRPC();
			}
			else
			{
				photonView.RPC("GrabReleaseRPC", RpcTarget.All);
			}
		}
	}

	[PunRPC]
	private void GrabReleaseRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			GameDirector.instance.CameraShake.ShakeDistance(5f, 3f, 8f, base.transform.position, 0.5f);
			GameDirector.instance.CameraImpact.ShakeDistance(5f, 3f, 8f, base.transform.position, 0.1f);
			physGrabObject.grabDisableTimer = 1f;
		}
	}
}
