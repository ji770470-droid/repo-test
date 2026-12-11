using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class StaticGrabObject : MonoBehaviour
{
	internal PhotonView photonView;

	public Transform colliderTransform;

	public Transform uiPosition;

	public string hoverText;

	[HideInInspector]
	public Vector3 velocity;

	[HideInInspector]
	public bool grabbed;

	public List<PhysGrabber> playerGrabbing = new List<PhysGrabber>();

	[HideInInspector]
	public bool dead;

	private void Start()
	{
		photonView = GetComponent<PhotonView>();
		if (GameManager.instance.gameMode == 1 && PhotonNetwork.IsMasterClient)
		{
			photonView.TransferOwnership(PhotonNetwork.MasterClient);
		}
	}

	private void Update()
	{
		if (grabbed)
		{
			for (int i = 0; i < playerGrabbing.Count; i++)
			{
				if (!playerGrabbing[i])
				{
					playerGrabbing.RemoveAt(i);
					i--;
				}
			}
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		velocity = Vector3.zero;
		foreach (PhysGrabber item in playerGrabbing)
		{
			if ((bool)item && (bool)item.physGrabPoint)
			{
				Vector3 vector = (item.physGrabPointPullerPosition - item.physGrabPoint.position) * 5f;
				velocity += vector * Time.deltaTime;
			}
		}
		if (dead && playerGrabbing.Count == 0)
		{
			DestroyPhysGrabObject();
		}
	}

	private void OnDisable()
	{
		playerGrabbing.Clear();
		grabbed = false;
	}

	public void GrabLink(int playerPhotonID, Vector3 point, int _grabRevision)
	{
		photonView.RPC("GrabLinkRPC", RpcTarget.All, playerPhotonID, point, _grabRevision);
	}

	[PunRPC]
	private void GrabLinkRPC(int playerPhotonID, Vector3 point, int _grabRevision, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		PhysGrabber physGrabber = PhotonView.Find(playerPhotonID)?.GetComponent<PhysGrabber>();
		if ((bool)physGrabber && SemiFunc.MasterAndOwnerOnlyRPC(_info, physGrabber.photonView) && _grabRevision > 0)
		{
			physGrabber.grabRevision = _grabRevision;
			physGrabber.physGrabPoint.position = point;
			physGrabber.localGrabPosition = colliderTransform.InverseTransformPoint(point);
			physGrabber.grabbedObjectTransform = colliderTransform;
			physGrabber.grabbed = true;
			if (physGrabber.photonView.IsMine)
			{
				Vector3 localPosition = physGrabber.physGrabPoint.localPosition;
				photonView.RPC("GrabPointSyncRPC", RpcTarget.MasterClient, playerPhotonID, localPosition);
			}
		}
	}

	[PunRPC]
	private void GrabPointSyncRPC(int playerPhotonID, Vector3 localPointInBox, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		PhysGrabber physGrabber = PhotonView.Find(playerPhotonID)?.GetComponent<PhysGrabber>();
		if ((bool)physGrabber && SemiFunc.OwnerOnlyRPC(_info, physGrabber.photonView))
		{
			physGrabber.physGrabPoint.localPosition = localPointInBox;
		}
	}

	public void GrabStarted(PhysGrabber player)
	{
		if (grabbed)
		{
			return;
		}
		grabbed = true;
		if (!SemiFunc.IsMultiplayer())
		{
			if (!playerGrabbing.Contains(player))
			{
				playerGrabbing.Add(player);
			}
		}
		else
		{
			photonView.RPC("GrabStartedRPC", RpcTarget.MasterClient, player.photonView.ViewID);
		}
	}

	[PunRPC]
	private void GrabStartedRPC(int playerPhotonID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			PhysGrabber physGrabber = PhotonView.Find(playerPhotonID)?.GetComponent<PhysGrabber>();
			if ((bool)physGrabber && SemiFunc.MasterAndOwnerOnlyRPC(_info, physGrabber.photonView) && !playerGrabbing.Contains(physGrabber))
			{
				playerGrabbing.Add(physGrabber);
			}
		}
	}

	public void GrabEnded(PhysGrabber player)
	{
		if (!grabbed)
		{
			return;
		}
		grabbed = false;
		if (GameManager.instance.gameMode == 0)
		{
			if (playerGrabbing.Contains(player))
			{
				playerGrabbing.Remove(player);
			}
		}
		else
		{
			photonView.RPC("GrabEndedRPC", RpcTarget.MasterClient, player.photonView.ViewID);
		}
	}

	[PunRPC]
	private void GrabEndedRPC(int playerPhotonID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		PhysGrabber physGrabber = PhotonView.Find(playerPhotonID)?.GetComponent<PhysGrabber>();
		if ((bool)physGrabber && SemiFunc.MasterAndOwnerOnlyRPC(_info, physGrabber.photonView))
		{
			physGrabber.grabbed = false;
			if (playerGrabbing.Contains(physGrabber))
			{
				playerGrabbing.Remove(physGrabber);
			}
		}
	}

	private void DestroyPhysGrabObject()
	{
		if (!SemiFunc.IsMultiplayer())
		{
			DestroyPhysObjectFailsafe();
			Object.Destroy(base.gameObject);
		}
		else
		{
			photonView.RPC("DestroyPhysGrabObjectRPC", RpcTarget.All);
		}
	}

	[PunRPC]
	private void DestroyPhysGrabObjectRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			DestroyPhysObjectFailsafe();
			Object.Destroy(base.gameObject);
		}
	}

	private void DestroyPhysObjectFailsafe()
	{
		foreach (Transform item in base.transform)
		{
			if (item.CompareTag("Phys Grab Controller"))
			{
				item.SetParent(null);
			}
		}
	}

	public void ShowHoverText()
	{
		if (!string.IsNullOrEmpty(hoverText))
		{
			ItemInfoUI.instance.ItemInfoText(null, hoverText);
		}
	}
}
