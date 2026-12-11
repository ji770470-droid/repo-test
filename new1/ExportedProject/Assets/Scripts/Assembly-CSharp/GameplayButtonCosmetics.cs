using UnityEngine;

public class GameplayButtonCosmetics : MonoBehaviour
{
	public void ButtonPressed()
	{
		GameplayManager.instance.UpdateCosmetics();
		if ((bool)PlayerExpressionsUI.instance)
		{
			PlayerCosmetics playerCosmetics = PlayerExpressionsUI.instance.playerAvatarVisuals.playerCosmetics;
			if ((bool)playerCosmetics && !playerCosmetics.firstSetup)
			{
				playerCosmetics.ToggleCosmeticsLocal();
			}
		}
		foreach (PlayerAvatar item in SemiFunc.PlayerGetAll())
		{
			PlayerCosmetics playerCosmetics2 = item.playerCosmetics;
			if ((bool)playerCosmetics2 && !playerCosmetics2.firstSetup)
			{
				playerCosmetics2.ToggleCosmeticsLocal();
			}
			if ((bool)item.playerDeathHead)
			{
				PlayerCosmetics playerCosmetics3 = item.playerDeathHead.playerCosmetics;
				if ((bool)playerCosmetics3 && !playerCosmetics3.firstSetup)
				{
					playerCosmetics3.ToggleCosmeticsLocal();
				}
			}
		}
	}
}
