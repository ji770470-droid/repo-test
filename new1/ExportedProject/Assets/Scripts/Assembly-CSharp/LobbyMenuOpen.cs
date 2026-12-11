using Photon.Pun;
using UnityEngine;

public class LobbyMenuOpen : MonoBehaviour
{
	public static LobbyMenuOpen instance;

	public float timer = 2f;

	private bool opened;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
	}

	private void Update()
	{
		if (opened)
		{
			return;
		}
		timer -= Time.deltaTime;
		if (!(timer <= 0f))
		{
			return;
		}
		GameDirector.instance.CameraShake.Shake(0.25f, 0.05f);
		GameDirector.instance.CameraImpact.Shake(0.25f, 0.05f);
		MenuManager.instance.PageOpen(MenuPageIndex.Lobby);
		if (SemiFunc.IsMasterClient())
		{
			PhotonNetwork.SetRoomOpen(_open: true);
			if (!GameManager.instance.connectRandom)
			{
				SteamLobbyManager.instance.UnlockLobby(_open: false);
			}
			else
			{
				PhotonNetwork.CurrentRoom.IsVisible = true;
			}
		}
		opened = true;
	}
}
