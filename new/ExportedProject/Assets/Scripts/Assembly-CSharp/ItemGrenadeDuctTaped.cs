using Photon.Pun;
using UnityEngine;

public class ItemGrenadeDuctTaped : MonoBehaviour
{
	public GameObject grenadePrefab;

	private ParticleScriptExplosion particleScriptExplosion;

	private PhotonView photonView;

	private ItemGrenade itemGrenade;

	public Sound soundExplosion;

	public Sound soundExplosionGlobal;

	private void Start()
	{
		particleScriptExplosion = GetComponent<ParticleScriptExplosion>();
		photonView = GetComponent<PhotonView>();
		itemGrenade = GetComponent<ItemGrenade>();
	}

	public void Explosion()
	{
		PlayerAvatar playerAvatar = (itemGrenade ? itemGrenade.activatorPlayerAvatar : null);
		if (!SemiFunc.IsMultiplayer())
		{
			for (int i = 0; i < 3; i++)
			{
				Vector3 vector = new Vector3(0f, 0.2f * (float)i, 0f);
				GameObject gameObject = Object.Instantiate(grenadePrefab, base.transform.position + vector, Quaternion.identity);
				gameObject.GetComponent<ItemGrenadeHuman>().Spawn();
				if ((bool)playerAvatar)
				{
					ItemGrenade component = gameObject.GetComponent<ItemGrenade>();
					if ((bool)component)
					{
						component.SetActivator(playerAvatar);
					}
				}
			}
		}
		else if (SemiFunc.IsMasterClient())
		{
			for (int j = 0; j < 3; j++)
			{
				Vector3 vector2 = new Vector3(0f, 0.2f * (float)j, 0f);
				GameObject gameObject2 = PhotonNetwork.Instantiate("Items/Item Grenade Human", base.transform.position + vector2, Quaternion.identity, 0);
				gameObject2.GetComponent<ItemGrenadeHuman>().Spawn();
				if ((bool)playerAvatar)
				{
					ItemGrenade component2 = gameObject2.GetComponent<ItemGrenade>();
					if ((bool)component2)
					{
						component2.SetActivator(playerAvatar);
					}
				}
			}
		}
		if ((bool)playerAvatar)
		{
			particleScriptExplosion.playerCausingHurtOverride = playerAvatar;
		}
		particleScriptExplosion.playerHitFullRuckusOverride = true;
		particleScriptExplosion.Spawn(base.transform.position, 0.8f, 50, 100, 4f, onlyParticleEffect: false, disableSound: true);
		soundExplosion.Play(base.transform.position);
		soundExplosionGlobal.Play(base.transform.position);
	}
}
