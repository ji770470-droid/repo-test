using Photon.Pun;
using UnityEngine;

public class PlayerAvatarCollision : MonoBehaviourPunCallbacks, IPunObservable
{
	public PlayerAvatar PlayerAvatar;

	private PlayerController PlayerController;

	public Transform CollisionTransform;

	public CapsuleCollider Collider;

	private Vector3 Scale;

	private static readonly Vector3 networkStandScale = Vector3.one;

	private static readonly Vector3 networkCrouchScale = new Vector3(1f, 0.25f, 1f);

	internal Vector3 deathHeadPosition;

	private void Start()
	{
		PlayerController = PlayerController.instance;
	}

	private void Update()
	{
		if (PlayerAvatar.isLocal)
		{
			Scale = PlayerController.PlayerCollision.transform.localScale;
			Collider.enabled = false;
		}
		CollisionTransform.localScale = Scale;
		deathHeadPosition = CollisionTransform.position + Vector3.up * (Collider.height * CollisionTransform.localScale.y - 0.18f);
	}

	public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
	{
		if (!SemiFunc.MasterAndOwnerOnlyRPC(info, PlayerAvatar.photonView))
		{
			return;
		}
		if (stream.IsWriting)
		{
			byte b2 = 0;
			if (Scale.Equals(networkStandScale))
			{
				b2 = 1;
			}
			else if (Scale.Equals(networkCrouchScale))
			{
				b2 = 2;
			}
			stream.SendNext(b2);
			stream.SendNext((b2 == 0) ? ((object)Scale) : null);
			return;
		}
		byte b3 = (byte)stream.ReceiveNext();
		object obj = stream.ReceiveNext();
		switch (b3)
		{
		case 1:
			Scale = networkStandScale;
			break;
		case 2:
			Scale = networkCrouchScale;
			break;
		case 0:
			if (obj is Vector3 scale)
			{
				Scale = scale;
			}
			break;
		}
	}

	public void SetCrouch()
	{
		Scale = PlayerCollision.instance.CrouchCollision.localScale;
		CollisionTransform.localScale = Scale;
	}
}
