using UnityEngine;

public class BreakableFloorTrigger : MonoBehaviour
{
	private BreakableFloor breakableFloor;

	private void Awake()
	{
		breakableFloor = GetComponentInParent<BreakableFloor>();
	}

	private void OnTriggerEnter(Collider _other)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || _other.gameObject.layer == LayerMask.NameToLayer("CollisionCheck") || _other.isTrigger || PlayerNearby() == null)
		{
			return;
		}
		bool instantBreak = false;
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
					if (componentInParent2.breakableFloorTimer > 0f)
					{
						instantBreak = true;
					}
				}
			}
		}
		if ((bool)playerAvatar && (bool)playerAvatar.tumble)
		{
			playerAvatar.tumble.breakableFloorTimer = 2f;
			Trigger(_quickBreak: false, instantBreak);
			return;
		}
		if ((bool)_other.GetComponentInParent<EnemyRigidbody>())
		{
			Trigger(_quickBreak: true, _instantBreak: false);
			return;
		}
		PhysGrabObject componentInParent3 = _other.GetComponentInParent<PhysGrabObject>();
		if ((bool)componentInParent3 && componentInParent3.rb.mass > 5f)
		{
			Trigger(_quickBreak: false, _instantBreak: false);
		}
	}

	private PlayerAvatar PlayerNearby()
	{
		PlayerAvatar result = null;
		float num = float.MaxValue;
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if (item.isDisabled)
			{
				PlayerDeathHead playerDeathHead = item.playerDeathHead;
				if (playerDeathHead.spectated)
				{
					float num2 = Vector3.Distance(playerDeathHead.transform.position, base.transform.position);
					if (num2 < num)
					{
						result = item;
						num = num2;
					}
				}
			}
			else
			{
				float num3 = Vector3.Distance(item.transform.position, base.transform.position);
				if (num3 < num)
				{
					result = item;
					num = num3;
				}
			}
		}
		if (num <= 20f)
		{
			return result;
		}
		return null;
	}

	private void Trigger(bool _quickBreak, bool _instantBreak)
	{
		if (LevelGenerator.Instance.Generated)
		{
			breakableFloor.TriggerImpulse(_quickBreak, _instantBreak);
		}
	}
}
