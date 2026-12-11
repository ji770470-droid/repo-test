using System;
using System.Collections;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using Platforms;
using Steamworks;
using UnityEngine;
using UnityEngine.SceneManagement;

public class NetworkConnect : MonoBehaviourPunCallbacks
{
	private string[] CustomRoomPropertiesForLobby = new string[1] { "server_name" };

	private bool joinedRoom;

	private string RoomName;

	private bool ConnectedToMasterServer;

	private bool connectAttemptStarted;

	public GameObject punVoiceClient;

	private bool passwordCheck;

	private MenuPage menuPagePassword;

	private float passwordTimer = 2f;

	public LocalizedAsset disconnectedHeaderLocalized;

	public LocalizedAsset disconnectedCausePrefixLocalized;

	public LocalizedAsset disconnectedCauseBannedLocalized;

	public LocalizedAsset disconnectedButtonLocalized;

	public LocalizedAsset disconnectedHeaderClosedLocalized;

	public LocalizedAsset disconnectedCauseClosedLocalized;

	public LocalizedAsset disconnectedButtonClosedLocalized;

	public LocalizedAsset disconnectedHeaderVersionLocalized;

	public LocalizedAsset disconnectedCauseVersionLocalized;

	public LocalizedAsset disconnectedButtonVersionLocalized;

	private void Start()
	{
		PhotonNetwork.NickName = (PlatformManager.instance.IsInitialised() ? PlatformManager.instance.GetUsername() : Environment.MachineName);
		PhotonNetwork.AutomaticallySyncScene = false;
		DataDirector.instance.PhotonSetRegion();
		DataDirector.instance.PhotonSetVersion();
		DataDirector.instance.PhotonSetAppId();
		DataDirector.instance.PhotonLogAppIds();
		UnityEngine.Object.Instantiate(punVoiceClient, Vector3.zero, Quaternion.identity);
		PhotonNetwork.Disconnect();
		StartCoroutine(CreateLobby());
	}

	private IEnumerator WaitUntilDisconnected()
	{
		if (PhotonNetwork.NetworkingClient.State != ClientState.Disconnected && PhotonNetwork.NetworkingClient.State != ClientState.PeerCreated)
		{
			PhotonNetwork.Disconnect();
		}
		while (PhotonNetwork.NetworkingClient.State != ClientState.Disconnected && PhotonNetwork.NetworkingClient.State != ClientState.PeerCreated)
		{
			yield return null;
		}
	}

	private IEnumerator CreateLobby()
	{
		yield return WaitUntilDisconnected();
		if (GameManager.instance.connectRandom)
		{
			Debug.Log("Connect random.");
			PlatformManager.instance.SetPhotonAuthTicket();
			PhotonNetwork.PhotonServerSettings.AppSettings.FixedRegion = DataDirector.instance.networkRegion;
			yield return WaitUntilDisconnected();
			connectAttemptStarted = true;
			PhotonNetwork.ConnectUsingSettings();
		}
		else
		{
			if (!GameManager.instance.localTest && SteamLobbyManager.instance.currentLobby.Id.IsValid && !SteamLobbyVersionCheck())
			{
				yield break;
			}
			if (!GameManager.instance.localTest)
			{
				bool flag = true;
				if (SteamLobbyManager.instance.currentLobby.Id.IsValid)
				{
					flag = SteamLobbyManager.instance.currentLobby.GetData("HasPassword") == "1";
				}
				if (flag)
				{
					while (passwordTimer > 0f)
					{
						passwordTimer -= Time.deltaTime;
						yield return null;
					}
					AudioManager.instance.SetSoundSnapshot(AudioManager.SoundSnapshot.CutsceneOnly, 0.1f);
					menuPagePassword = MenuManager.instance.PageOpen(MenuPageIndex.Password);
					menuPagePassword.transform.SetParent(menuPagePassword.transform.parent.parent.parent);
					Transform _prevCursorParent = MenuCursor.instance.transform.parent;
					MenuCursor.instance.transform.SetParent(menuPagePassword.transform.parent, worldPositionStays: false);
					while ((bool)menuPagePassword)
					{
						MenuManager.instance.CutsceneSoundOverride();
						yield return null;
					}
					MenuCursor.instance.transform.SetParent(_prevCursorParent, worldPositionStays: false);
					AudioManager.instance.SetSoundSnapshot(AudioManager.SoundSnapshot.Off, 0.1f);
				}
			}
			if (!GameManager.instance.localTest)
			{
				if (SteamLobbyManager.instance.currentLobby.Id.IsValid)
				{
					RoomName = SteamLobbyManager.instance.currentLobby.GetData("RoomName");
					PhotonNetwork.PhotonServerSettings.AppSettings.FixedRegion = SteamLobbyManager.instance.currentLobby.GetData("Region");
					if (!SteamLobbyVersionCheck())
					{
						yield break;
					}
					Debug.Log("Already in lobby on Network Connect. Connecting to region: " + PhotonNetwork.PhotonServerSettings.AppSettings.FixedRegion);
				}
				else
				{
					Debug.Log("Created lobby on Network Connect.");
					PhotonNetwork.PhotonServerSettings.AppSettings.FixedRegion = DataDirector.instance.networkRegion;
					SteamLobbyManager.instance.HostLobby(_open: false);
					double _lobbyDeadline = Time.realtimeSinceStartupAsDouble + 30.0;
					while (!SteamLobbyManager.instance.currentLobby.Id.IsValid)
					{
						if (Time.realtimeSinceStartupAsDouble > _lobbyDeadline)
						{
							Debug.LogError("steam never created the lobby... check that steam is running and online... leaving to the menu");
							PhotonNetwork.Disconnect();
							SteamLobbyManager.instance.LeaveLobby();
							GameManager.instance.SetGameMode(0);
							RunManager.instance.levelCurrent = RunManager.instance.levelMainMenu;
							SceneManager.LoadSceneAsync("Reload");
							yield break;
						}
						yield return null;
					}
					RoomName = SteamLobbyManager.instance.currentLobby.Id.ToString();
				}
				PlatformManager.instance.SetPhotonAuthTicket();
			}
			else
			{
				Debug.Log("Local test mode.");
				RunManager.instance.ResetProgress();
				PhotonNetwork.AuthValues = null;
				PhotonNetwork.PhotonServerSettings.AppSettings.FixedRegion = "eu";
				if ((bool)DebugComputerCheck.instance && !DebugComputerCheck.instance.DebugDisable && !string.IsNullOrWhiteSpace(DebugComputerCheck.instance.LobbyName))
				{
					RoomName = DebugComputerCheck.instance.LobbyName;
				}
				else
				{
					RoomName = PhotonNetwork.NickName;
				}
			}
			yield return WaitUntilDisconnected();
			connectAttemptStarted = true;
			PhotonNetwork.ConnectUsingSettings();
		}
	}

	public override void OnConnectedToMaster()
	{
		if (!connectAttemptStarted)
		{
			Debug.LogWarning("NetworkConnect: Ignoring OnConnectedToMaster before this instance started its own connect attempt.");
			return;
		}
		Debug.Log("Connected to Master Server");
		PhotonNetwork.LocalPlayer.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { { "PUNPersistentObjects", 1 } });
		if (GameManager.instance.connectRandom)
		{
			if (!string.IsNullOrEmpty(DataDirector.instance.networkServerName))
			{
				Debug.Log("I am creating a custom open lobby named: " + DataDirector.instance.networkServerName);
				RoomOptions roomOptions = new RoomOptions
				{
					MaxPlayers = GameManager.instance.maxPlayers,
					IsVisible = true,
					PublishUserId = true
				};
				roomOptions.CustomRoomPropertiesForLobby = CustomRoomPropertiesForLobby;
				roomOptions.CustomRoomProperties = new ExitGames.Client.Photon.Hashtable
				{
					{
						"server_name",
						DataDirector.instance.networkServerName
					},
					{ "PUNPersistentObjects", 1 }
				};
				PhotonNetwork.CreateRoom(null, roomOptions, DataDirector.instance.customLobby);
				return;
			}
			if (!string.IsNullOrEmpty(DataDirector.instance.networkJoinServerName))
			{
				Debug.Log("Joining specific open server: " + DataDirector.instance.networkJoinServerName);
				PhotonNetwork.JoinRoom(DataDirector.instance.networkJoinServerName);
				return;
			}
			RoomOptions roomOptions2 = new RoomOptions
			{
				MaxPlayers = GameManager.instance.maxPlayers,
				IsVisible = true,
				PublishUserId = true
			};
			roomOptions2.CustomRoomPropertiesForLobby = CustomRoomPropertiesForLobby;
			roomOptions2.CustomRoomProperties = new ExitGames.Client.Photon.Hashtable { { "PUNPersistentObjects", 1 } };
			byte expectedMaxPlayers = (byte)(GameManager.instance.matchmakingMaxPlayers ? 6u : 0u);
			if (GameManager.instance.matchmakingMode == GameManager.RandomMatchmakingModes.Create)
			{
				Debug.Log("I am creating an open lobby.");
				PhotonNetwork.CreateRoom(null, roomOptions2, TypedLobby.Default);
			}
			else if (GameManager.instance.matchmakingMode == GameManager.RandomMatchmakingModes.Join)
			{
				Debug.Log("I am joining an open lobby.");
				PhotonNetwork.JoinRandomRoom(null, expectedMaxPlayers, MatchmakingMode.FillRoom, TypedLobby.Default, null);
			}
			else
			{
				Debug.Log("I am joining or creating an open lobby.");
				PhotonNetwork.JoinRandomOrCreateRoom(null, expectedMaxPlayers, MatchmakingMode.FillRoom, TypedLobby.Default, null, null, roomOptions2);
			}
			return;
		}
		if (!GameManager.instance.localTest)
		{
			if (SteamClient.IsValid && SteamLobbyManager.instance.currentLobby.Id.IsValid && SteamLobbyManager.instance.currentLobby.IsOwnedBy(SteamClient.SteamId))
			{
				Debug.Log("I am the owner.");
				SteamLobbyManager.instance.SetLobbyData(RoomName);
			}
			else
			{
				Debug.Log("I am not the owner.");
			}
		}
		else
		{
			Debug.Log("I am not sure if I am the owner. Local multiplayer is enabled.");
		}
		TryJoiningRoom();
	}

	private bool SteamLobbyVersionCheck()
	{
		string text = SteamLobbyManager.instance.currentLobby.GetData("BuildName") ?? "";
		string text2 = DataDirector.instance.PhotonVersionGet();
		if (text != text2)
		{
			if (text != "")
			{
				Debug.Log("build name mismatch.. leaving lobby. build name is ''" + text + "''");
				string data = SteamLobbyManager.instance.currentLobby.GetData("BuildBranch");
				if (!text.Contains("_") && !string.IsNullOrEmpty(data))
				{
					text = text + "_" + data;
				}
				if (PlatformManager.instance.IsInitialised())
				{
					string gameBranch = PlatformManager.instance.GetGameBranch();
					if (!text2.Contains("_") && !string.IsNullOrEmpty(gameBranch))
					{
						text2 = text2 + "_" + gameBranch;
					}
				}
				string headerText = disconnectedHeaderVersionLocalized?.GetLocalizedString() ?? "Wrong Game Version";
				string bodyText = disconnectedCauseVersionLocalized?.GetLocalizedString(new object[1]
				{
					new
					{
						version = "<color=#FDFF00><b>" + text + "</b></color>",
						versionSelf = "<color=#FDFF00><b>" + text2 + "</b></color>"
					}
				}) ?? ("Your Version: <color=#FDFF00><b>" + text2 + "</b></color>\nLobby Version: <color=#FDFF00><b>" + text + "</b></color>");
				string buttonText = disconnectedButtonVersionLocalized?.GetLocalizedString() ?? "Ok Dang";
				MenuManager.instance.PagePopUpScheduled(headerText, Color.red, bodyText, buttonText, richText: true);
			}
			else
			{
				Debug.Log("lobby closed.. leaving lobby");
				string headerText2 = disconnectedHeaderClosedLocalized?.GetLocalizedString() ?? "Lobby Closed";
				string bodyText2 = disconnectedCauseClosedLocalized?.GetLocalizedString() ?? "The lobby has closed.";
				string buttonText2 = disconnectedButtonClosedLocalized?.GetLocalizedString() ?? "Ok Dang";
				MenuManager.instance.PagePopUpScheduled(headerText2, Color.red, bodyText2, buttonText2, richText: true);
			}
			PhotonNetwork.Disconnect();
			SteamLobbyManager.instance.LeaveLobby();
			GameManager.instance.SetGameMode(0);
			RunManager.instance.levelCurrent = RunManager.instance.levelMainMenu;
			SceneManager.LoadSceneAsync("Reload");
			return false;
		}
		return true;
	}

	private void TryJoiningRoom()
	{
		if (string.IsNullOrEmpty(RoomName))
		{
			Debug.LogError("NetworkConnect: RoomName was empty when trying to join. Aborting connect.");
			PhotonNetwork.Disconnect();
			SteamLobbyManager.instance.LeaveLobby();
			GameManager.instance.SetGameMode(0);
			RunManager.instance.StartCoroutine(RunManager.instance.LeaveToMainMenu());
			return;
		}
		Debug.Log("Trying to join room: " + RoomName);
		ExitGames.Client.Photon.Hashtable hashtable = new ExitGames.Client.Photon.Hashtable();
		hashtable.Add("PASSWORD", DataDirector.instance.networkPassword);
		PhotonNetwork.LocalPlayer.SetCustomProperties(hashtable);
		RoomOptions roomOptions = new RoomOptions
		{
			MaxPlayers = GameManager.instance.maxPlayers,
			IsVisible = false,
			PublishUserId = false
		};
		roomOptions.CustomRoomPropertiesForLobby = CustomRoomPropertiesForLobby;
		roomOptions.CustomRoomProperties = new ExitGames.Client.Photon.Hashtable
		{
			{
				"PASSWORD",
				DataDirector.instance.networkPassword
			},
			{ "PUNPersistentObjects", 1 }
		};
		if (!GameManager.instance.localTest && (!SteamClient.IsValid || !SteamLobbyManager.instance.currentLobby.IsOwnedBy(SteamClient.SteamId)))
		{
			if (SteamLobbyVersionCheck())
			{
				PhotonNetwork.JoinRoom(RoomName);
			}
		}
		else
		{
			PhotonNetwork.JoinOrCreateRoom(RoomName, roomOptions, DataDirector.instance.privateLobby);
		}
	}

	public override void OnCreatedRoom()
	{
		Debug.Log("Created room successfully " + PhotonNetwork.CurrentRoom.Name + " " + PhotonNetwork.CloudRegion);
	}

	public override void OnJoinedRoom()
	{
		Debug.Log("Joined room: " + PhotonNetwork.CurrentRoom.Name + " " + PhotonNetwork.CloudRegion);
		joinedRoom = true;
		PhotonNetwork.AutomaticallySyncScene = true;
		RunManager.instance.waitToChangeScene = false;
		if (PhotonNetwork.IsMasterClient && !GameManager.instance.connectRandom && !GameManager.instance.localTest && SceneManager.GetActiveScene().name == "LobbyJoin")
		{
			Debug.LogWarning("joined the steam lobby but ended up making a new photon room... the host is gone... leaving to the menu");
			string headerText = disconnectedHeaderClosedLocalized?.GetLocalizedString() ?? "Lobby Closed";
			string bodyText = disconnectedCauseClosedLocalized?.GetLocalizedString() ?? "The lobby has closed.";
			string buttonText = disconnectedButtonClosedLocalized?.GetLocalizedString() ?? "Ok Dang";
			MenuManager.instance.PagePopUpScheduled(headerText, Color.red, bodyText, buttonText, richText: true);
			PhotonNetwork.Disconnect();
			SteamLobbyManager.instance.LeaveLobby();
			GameManager.instance.SetGameMode(0);
			RunManager.instance.levelCurrent = RunManager.instance.levelMainMenu;
			SceneManager.LoadSceneAsync("Reload");
			return;
		}
		if (PhotonNetwork.IsMasterClient)
		{
			if (GameManager.instance.connectRandom)
			{
				Debug.Log("Created Open Room.");
				if (string.IsNullOrEmpty(StatsManager.instance.saveFileCurrent))
				{
					SemiFunc.SaveFileCreate();
				}
				SceneManager.LoadSceneAsync("Main");
			}
		}
		else
		{
			StatsManager.instance.saveFileCurrent = "";
		}
		if (GameManager.instance.localTest && PhotonNetwork.IsMasterClient)
		{
			PhotonNetwork.LoadLevel("Reload");
		}
	}

	public override void OnCreateRoomFailed(short returnCode, string _cause)
	{
		Debug.LogError("Failed to create room: " + _cause);
		if (_cause != null && _cause.ToLowerInvariant().Contains("max players peer room value is too big"))
		{
			string text = _cause;
			int num = _cause.LastIndexOf(':') + 1;
			if (int.TryParse(text.Substring(num, text.Length - num).Split('.')[0], out var result))
			{
				GameManager.instance.maxPlayersPhoton = result;
				GameManager.instance.maxPlayers = result;
				_cause = _cause + "\n<color=#" + ColorUtility.ToHtmlStringRGB(new Color(1f, 0.5f, 0f)) + ">Automatically adjusted max player count.</color>";
			}
		}
		string headerText = disconnectedHeaderLocalized?.GetLocalizedString() ?? "Disconnected";
		string text2 = disconnectedCausePrefixLocalized?.GetLocalizedString() ?? "Cause:";
		string buttonText = disconnectedButtonLocalized?.GetLocalizedString() ?? "Ok Dang";
		MenuManager.instance.PagePopUpScheduled(headerText, Color.red, "<b>" + text2 + "\n</b>" + _cause, buttonText, richText: true);
		PhotonNetwork.Disconnect();
		SteamLobbyManager.instance.LeaveLobby();
		GameManager.instance.SetGameMode(0);
		RunManager.instance.StartCoroutine(RunManager.instance.LeaveToMainMenu());
	}

	public override void OnJoinRoomFailed(short returnCode, string _cause)
	{
		Debug.LogError("Failed to join room: " + _cause);
		if (_cause == "UserId found in excluded list")
		{
			_cause = disconnectedCauseBannedLocalized?.GetLocalizedString() ?? "You are banned from this lobby.";
		}
		if (_cause != null && _cause.ToLowerInvariant().Contains("max players peer room value is too big"))
		{
			string text = _cause;
			int num = _cause.LastIndexOf(':') + 1;
			if (int.TryParse(text.Substring(num, text.Length - num).Split('.')[0], out var result))
			{
				GameManager.instance.maxPlayersPhoton = result;
				GameManager.instance.maxPlayers = result;
				_cause = _cause + "\n<color=#" + ColorUtility.ToHtmlStringRGB(new Color(1f, 0.5f, 0f)) + ">Automatically adjusted max player count.</color>";
			}
		}
		string headerText = disconnectedHeaderLocalized?.GetLocalizedString() ?? "Disconnected";
		string text2 = disconnectedCausePrefixLocalized?.GetLocalizedString() ?? "Cause:";
		string buttonText = disconnectedButtonLocalized?.GetLocalizedString() ?? "Ok Dang";
		MenuManager.instance.PagePopUpScheduled(headerText, Color.red, "<b>" + text2 + "\n</b>" + _cause, buttonText, richText: true);
		PhotonNetwork.Disconnect();
		SteamLobbyManager.instance.LeaveLobby();
		GameManager.instance.SetGameMode(0);
		RunManager.instance.StartCoroutine(RunManager.instance.LeaveToMainMenu());
	}

	public override void OnJoinRandomFailed(short returnCode, string _cause)
	{
		Debug.LogError("Failed to join random room: " + _cause);
		if (_cause == "UserId found in excluded list")
		{
			_cause = disconnectedCauseBannedLocalized?.GetLocalizedString() ?? "You are banned from this lobby.";
		}
		if (_cause != null && _cause.ToLowerInvariant().Contains("max players peer room value is too big"))
		{
			string text = _cause;
			int num = _cause.LastIndexOf(':') + 1;
			if (int.TryParse(text.Substring(num, text.Length - num).Split('.')[0], out var result))
			{
				GameManager.instance.maxPlayersPhoton = result;
				GameManager.instance.maxPlayers = result;
				_cause = _cause + "\n<color=#" + ColorUtility.ToHtmlStringRGB(new Color(1f, 0.5f, 0f)) + ">Automatically adjusted max player count.</color>";
			}
		}
		string headerText = disconnectedHeaderLocalized?.GetLocalizedString() ?? "Disconnected";
		string text2 = disconnectedCausePrefixLocalized?.GetLocalizedString() ?? "Cause:";
		string buttonText = disconnectedButtonLocalized?.GetLocalizedString() ?? "Ok Dang";
		MenuManager.instance.PagePopUpScheduled(headerText, Color.red, "<b>" + text2 + "\n</b>" + _cause, buttonText, richText: true);
		PhotonNetwork.Disconnect();
		SteamLobbyManager.instance.LeaveLobby();
		GameManager.instance.SetGameMode(0);
		RunManager.instance.StartCoroutine(RunManager.instance.LeaveToMainMenu());
	}

	public override void OnDisconnected(DisconnectCause _cause)
	{
		if (!NetworkManager.instance)
		{
			Debug.Log($"Disconnected from server for reason {_cause}");
			if (_cause != DisconnectCause.DisconnectByClientLogic && _cause != DisconnectCause.DisconnectByServerLogic)
			{
				string headerText = disconnectedHeaderLocalized?.GetLocalizedString() ?? "Disconnected";
				string text = disconnectedCausePrefixLocalized?.GetLocalizedString() ?? "Cause:";
				string buttonText = disconnectedButtonLocalized?.GetLocalizedString() ?? "Ok Dang";
				MenuManager.instance.PagePopUpScheduled(headerText, Color.red, "<b>" + text + "\n</b>" + _cause, buttonText, richText: true);
				PhotonNetwork.Disconnect();
				SteamLobbyManager.instance.LeaveLobby();
				GameManager.instance.SetGameMode(0);
				RunManager.instance.StartCoroutine(RunManager.instance.LeaveToMainMenu());
			}
		}
	}

	private void OnDestroy()
	{
		if (joinedRoom)
		{
			Debug.Log("Game Mode: Multiplayer");
			GameManager.instance.SetGameMode(1);
		}
		Debug.Log("NetworkConnect destroyed.");
		RunManager.instance.waitToChangeScene = false;
		DataDirector.instance.networkServerName = "";
		DataDirector.instance.networkJoinServerName = "";
	}
}
