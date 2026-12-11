using UnityEngine;

public class ItemGrenadeShockwave : MonoBehaviour
{
	public GameObject shockwavePrefab;

	private ItemGrenade itemGrenade;

	private void Start()
	{
		itemGrenade = GetComponent<ItemGrenade>();
	}

	public void Explosion()
	{
		GameObject gameObject = Object.Instantiate(shockwavePrefab, base.transform.position, Quaternion.identity);
		if ((bool)itemGrenade && (bool)itemGrenade.activatorPlayerAvatar)
		{
			HurtCollider componentInChildren = gameObject.GetComponentInChildren<HurtCollider>(includeInactive: true);
			if ((bool)componentInChildren)
			{
				componentInChildren.playerCausingHurtOverride = itemGrenade.activatorPlayerAvatar;
			}
		}
	}
}
