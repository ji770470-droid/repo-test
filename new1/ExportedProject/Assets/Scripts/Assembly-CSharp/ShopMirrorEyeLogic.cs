using System.Collections.Generic;
using UnityEngine;

public class ShopMirrorEyeLogic : MonoBehaviour
{
	public Transform mirrorTransform;

	private List<PlayerAvatar> players = new List<PlayerAvatar>();

	private BoxCollider mirrorCollider;

	private void Awake()
	{
		mirrorCollider = GetComponent<BoxCollider>();
	}

	private void Update()
	{
		if (SemiFunc.PerSecond(1f, this))
		{
			players.Clear();
			Collider[] array = Physics.OverlapBox(mirrorCollider.transform.position, mirrorCollider.transform.lossyScale / 2f, mirrorCollider.transform.rotation, SemiFunc.LayerMaskGetPlayersAndPhysObjects());
			foreach (Collider collider in array)
			{
				PlayerController componentInParent = collider.GetComponentInParent<PlayerController>();
				PlayerAvatar playerAvatar;
				if ((bool)componentInParent)
				{
					playerAvatar = componentInParent.playerAvatarScript;
				}
				else
				{
					playerAvatar = collider.GetComponentInParent<PlayerAvatar>();
					if (!playerAvatar)
					{
						PlayerTumble componentInParent2 = collider.GetComponentInParent<PlayerTumble>();
						if ((bool)componentInParent2)
						{
							playerAvatar = componentInParent2.playerAvatar;
						}
					}
				}
				if ((bool)playerAvatar && !players.Contains(playerAvatar))
				{
					players.Add(playerAvatar);
				}
			}
		}
		foreach (PlayerAvatar player in players)
		{
			if ((bool)player && !(Vector3.Dot(-mirrorTransform.forward, player.localCamera.transform.forward) < 0f))
			{
				Vector3 position = player.playerAvatarVisuals.headLookAtTransform.position;
				Vector3 vector = mirrorTransform.InverseTransformPoint(position);
				vector = new Vector3(vector.x, vector.y, 0f - vector.z);
				Vector3 position2 = mirrorTransform.TransformPoint(vector);
				player.playerAvatarVisuals.playerEyes.Override(position2, 1f, base.gameObject);
			}
		}
	}
}
