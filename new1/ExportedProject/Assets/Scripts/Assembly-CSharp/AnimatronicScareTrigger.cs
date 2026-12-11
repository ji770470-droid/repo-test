using UnityEngine;

public class AnimatronicScareTrigger : MonoBehaviour
{
	private AnimatronicScare animatronicScare;

	private void Awake()
	{
		animatronicScare = GetComponentInParent<AnimatronicScare>();
	}

	private void OnTriggerEnter(Collider _other)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || !animatronicScare.active || _other.gameObject.layer == LayerMask.NameToLayer("CollisionCheck") || _other.isTrigger)
		{
			return;
		}
		PlayerController componentInParent = _other.GetComponentInParent<PlayerController>();
		PlayerAvatar playerAvatar;
		if ((bool)componentInParent)
		{
			playerAvatar = componentInParent.playerAvatarScript;
		}
		else
		{
			playerAvatar = _other.GetComponentInParent<PlayerAvatar>();
			if (!playerAvatar)
			{
				PlayerTumble componentInParent2 = _other.GetComponentInParent<PlayerTumble>();
				if ((bool)componentInParent2)
				{
					playerAvatar = componentInParent2.playerAvatar;
				}
			}
		}
		if ((bool)playerAvatar)
		{
			animatronicScare.TriggerSet();
		}
	}
}
