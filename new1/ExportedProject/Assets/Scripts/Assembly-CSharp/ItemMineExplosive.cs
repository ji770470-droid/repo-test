using UnityEngine;

public class ItemMineExplosive : MonoBehaviour
{
	private ParticleScriptExplosion particleScriptExplosion;

	private ItemMine itemMine;

	private void Start()
	{
		particleScriptExplosion = GetComponent<ParticleScriptExplosion>();
		itemMine = GetComponent<ItemMine>();
	}

	public void OnTriggered()
	{
		if ((bool)itemMine && (bool)itemMine.activatorPlayerAvatar)
		{
			particleScriptExplosion.playerCausingHurtOverride = itemMine.activatorPlayerAvatar;
		}
		particleScriptExplosion.Spawn(base.transform.position, 1.2f, 75, 200, 4f);
	}
}
