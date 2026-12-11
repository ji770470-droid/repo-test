using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class ValuableSmallPotion : MonoBehaviour
{
	public GameObject healAura;

	public int healthPool = 10;

	public List<ParticleSystem> breakParticles;

	public void PotionBreak()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			GameObject gameObject = ((!SemiFunc.IsMultiplayer()) ? Object.Instantiate(healAura, base.transform.position, Quaternion.identity) : PhotonNetwork.Instantiate("Enemies/" + healAura.name, base.transform.position, Quaternion.identity, 0));
			if ((bool)gameObject)
			{
				gameObject.GetComponent<EnemyTickHealAura>().healthPool = healthPool;
			}
		}
		foreach (ParticleSystem breakParticle in breakParticles)
		{
			breakParticle.transform.SetParent(null);
			breakParticle.Play(withChildren: true);
		}
	}
}
