using UnityEngine;

public class GameplayButtonRichPresence : MonoBehaviour
{
	public void ButtonPressed()
	{
		SteamLobbyManager.instance?.UpdateSteamFriendGrouping(SteamLobbyManager.instance.currentLobby);
		RunManager.instance?.UpdateSteamRichPresence();
	}
}
