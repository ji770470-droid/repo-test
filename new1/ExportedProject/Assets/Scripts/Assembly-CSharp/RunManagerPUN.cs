using System.Collections;
using Photon.Pun;
using Steamworks;
using UnityEngine;

public class RunManagerPUN : MonoBehaviour
{
	internal PhotonView photonView;

	private RunManager runManager;

	private void Start()
	{
		photonView = GetComponent<PhotonView>();
		runManager = RunManager.instance;
		runManager.runManagerPUN = this;
		runManager.levelIsShop = SemiFunc.IsLevelShop(runManager.levelCurrent);
		runManager.restarting = false;
		runManager.restartingDone = false;
		if (PhotonNetwork.IsMasterClient && GameManager.instance.connectRandom)
		{
			if (!SteamLobbyManager.instance.currentLobby.Id.IsValid)
			{
				StartCoroutine(HostSteamLobby());
			}
			else if (SemiFunc.RunIsLobbyMenu())
			{
				SendJoinSteamLobby();
			}
		}
	}

	private void SendJoinSteamLobby()
	{
		SteamLobbyManager.instance.UnlockLobby(_open: true);
		photonView.RPC("JoinSteamLobbyRPC", RpcTarget.OthersBuffered, SteamLobbyManager.instance.currentLobby.Id.ToString());
	}

	private IEnumerator HostSteamLobby()
	{
		SteamLobbyManager.instance.HostLobby(_open: true);
		double _lobbyDeadline = Time.realtimeSinceStartupAsDouble + 30.0;
		while (!SteamLobbyManager.instance.currentLobby.Id.IsValid)
		{
			if (Time.realtimeSinceStartupAsDouble > _lobbyDeadline)
			{
				Debug.LogError("steam never created the open lobby... check that steam is running and online... the room stays private");
				yield break;
			}
			yield return null;
		}
		Debug.Log("Created open lobby with ID: " + SteamLobbyManager.instance.currentLobby.Id.ToString());
		SteamLobbyManager.instance.SetLobbyData(PhotonNetwork.CurrentRoom.Name);
		SendJoinSteamLobby();
	}

	[PunRPC]
	private void JoinSteamLobbyRPC(string _steamID, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			Debug.Log("I got the lobby id: " + _steamID);
			SteamId lobbyID = new SteamId
			{
				Value = ulong.Parse(_steamID)
			};
			SteamLobbyManager.instance.JoinLobby(lobbyID);
		}
	}

	[PunRPC]
	private void UpdateLevelRPC(string _levelName, int _levelsCompleted, bool _gameOver, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			runManager.UpdateLevel(_levelName, _levelsCompleted, _gameOver);
		}
	}

	[PunRPC]
	private void AllPlayersDeadRPC(bool _set, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			RunManager.instance.allPlayersDead = _set;
		}
	}
}
