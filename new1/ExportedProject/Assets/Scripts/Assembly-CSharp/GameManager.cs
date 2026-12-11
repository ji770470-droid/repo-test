using System;
using System.Collections.Generic;
using Photon.Pun;
using Steamworks;
using UnityEngine;

public class GameManager : MonoBehaviour
{
	public enum GameEvents
	{
		None = 0,
		Halloween = 1,
		Winter = 2
	}

	public enum LobbyTypes
	{
		Private = 0,
		Public = 1,
		Matchmaking = 2
	}

	public enum RandomMatchmakingModes
	{
		JoinOrCreate = 0,
		Create = 1,
		Join = 2
	}

	public static GameManager instance;

	private GameEvents localGameEvent;

	private bool gameEventFromHost;

	public bool localTest;

	internal bool connectRandom;

	internal Dictionary<string, float> playerMicrophoneSettings = new Dictionary<string, float>();

	internal LobbyTypes lobbyType;

	public const int maxPlayersDefault = 6;

	public int maxPlayersPhoton = 20;

	public int maxPlayers = 6;

	internal RandomMatchmakingModes matchmakingMode;

	public bool matchmakingMaxPlayers = true;

	public int gameMode { get; private set; }

	public GameEvents currentGameEvent { get; private set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		if (!instance)
		{
			instance = this;
			gameMode = 0;
			CheckForSeasonalEvent();
			UnityEngine.Object.DontDestroyOnLoad(base.gameObject);
		}
		else
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}

	public void CheckForSeasonalEvent()
	{
		DateTime dateTime;
		try
		{
			dateTime = SteamUtils.SteamServerTime.Date;
			if (dateTime.Year < 2025)
			{
				dateTime = DateTime.Now;
			}
		}
		catch
		{
			dateTime = DateTime.Now;
		}
		if ((dateTime.Month == 10 && dateTime.Day >= 15) || (dateTime.Month == 11 && dateTime.Day <= 15))
		{
			GameEventSet(GameEvents.Halloween);
		}
		else
		{
			GameEventSet(GameEvents.None);
		}
	}

	public void GameEventSet(GameEvents _event)
	{
		currentGameEvent = _event;
	}

	public void SetGameMode(int mode)
	{
		if (mode != 1 && gameEventFromHost)
		{
			currentGameEvent = localGameEvent;
			gameEventFromHost = false;
		}
		gameMode = mode;
	}

	internal void GameEventHostSet(GameEvents _event)
	{
		if (!gameEventFromHost)
		{
			localGameEvent = currentGameEvent;
		}
		currentGameEvent = _event;
		gameEventFromHost = true;
	}

	public void SetConnectRandom(bool _connectRandom)
	{
		connectRandom = _connectRandom;
	}

	public void SetLobbyType(LobbyTypes _lobbyType)
	{
		lobbyType = _lobbyType;
	}

	public static bool Multiplayer()
	{
		return instance.gameMode == 1;
	}

	public void PlayerMicrophoneSettingSet(string _name, float _value)
	{
		playerMicrophoneSettings[_name] = _value;
	}

	public float PlayerMicrophoneSettingGet(string _name)
	{
		if (playerMicrophoneSettings.ContainsKey(_name))
		{
			return playerMicrophoneSettings[_name];
		}
		return 0.5f;
	}

	public void SetMaxPlayers(int _target)
	{
		int num = Math.Clamp((_target > 0) ? _target : 6, 1, maxPlayersPhoton);
		if (maxPlayers != num)
		{
			maxPlayers = num;
			Debug.Log("Max Player Count: " + maxPlayers);
		}
		if (SemiFunc.IsMasterClient() && PhotonNetwork.CurrentRoom != null)
		{
			PhotonNetwork.CurrentRoom.MaxPlayers = Math.Max(maxPlayers, PhotonNetwork.CurrentRoom.PlayerCount);
			if ((bool)SteamLobbyManager.instance && SteamLobbyManager.instance.currentLobby.Id.IsValid)
			{
				SteamLobbyManager.instance.currentLobby.MaxMembers = PhotonNetwork.CurrentRoom.MaxPlayers;
			}
			else if ((bool)DiscordManager.instance && DiscordManager.instance.activityParty != null)
			{
				DiscordManager.instance.activityParty.SetMaxSize(PhotonNetwork.CurrentRoom.MaxPlayers);
				DiscordManager.instance.RefreshDiscordRichPresence();
			}
		}
	}

	public bool IsWIPActive(DebugCommandHandler.WIPTypes wipType)
	{
		if ((bool)DebugCommandHandler.instance && DebugCommandHandler.instance.wipTypes.Contains(wipType))
		{
			return true;
		}
		if ((bool)DebugComputerCheck.instance && !DebugComputerCheck.instance.DebugDisable && DebugComputerCheck.instance.WipDebug)
		{
			switch (wipType)
			{
			case DebugCommandHandler.WIPTypes.Cosmetic:
				if (!DebugComputerCheck.instance.WipCosmetic)
				{
					break;
				}
				goto IL_00be;
			case DebugCommandHandler.WIPTypes.Enemy:
				if (!DebugComputerCheck.instance.WipEnemy)
				{
					break;
				}
				goto IL_00be;
			case DebugCommandHandler.WIPTypes.Item:
				if (!DebugComputerCheck.instance.WipItem)
				{
					break;
				}
				goto IL_00be;
			case DebugCommandHandler.WIPTypes.Level:
				if (!DebugComputerCheck.instance.WipLevel)
				{
					break;
				}
				goto IL_00be;
			case DebugCommandHandler.WIPTypes.Module:
				if (!DebugComputerCheck.instance.WipModule)
				{
					break;
				}
				goto IL_00be;
			case DebugCommandHandler.WIPTypes.Valuable:
				{
					if (!DebugComputerCheck.instance.WipValuable)
					{
						break;
					}
					goto IL_00be;
				}
				IL_00be:
				return true;
			}
		}
		return false;
	}
}
