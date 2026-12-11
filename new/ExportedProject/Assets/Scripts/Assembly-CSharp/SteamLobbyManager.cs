using System;
using System.Collections;
using Discord.Sdk;
using Photon.Pun;
using Platforms;
using Steamworks;
using Steamworks.Data;
using UnityEngine;

public class SteamLobbyManager : MonoBehaviour
{
	public static SteamLobbyManager instance;

	internal Lobby currentLobby;

	internal Lobby noLobby;

	internal bool joinLobby;

	private bool privateLobby;

	private int cachedMaxMembers;

	internal ulong lobbyIdToAutoJoin;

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
			UnityEngine.Object.DontDestroyOnLoad(base.gameObject);
		}
		else
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}

	private void OnEnable()
	{
		SteamMatchmaking.OnLobbyCreated += OnLobbyCreated;
		SteamMatchmaking.OnLobbyEntered += OnLobbyEntered;
		SteamFriends.OnGameLobbyJoinRequested += OnGameLobbyJoinRequested;
		SteamMatchmaking.OnLobbyDataChanged += OnLobbyDataChanged;
		SteamMatchmaking.OnLobbyMemberJoined += OnLobbyMemberJoined;
		SteamMatchmaking.OnLobbyMemberLeave += OnLobbyMemberLeft;
		SteamMatchmaking.OnLobbyMemberDataChanged += OnLobbyMemberDataChanged;
		SteamFriends.OnGameOverlayActivated += OnGameOverlayActivated;
	}

	private void OnDisable()
	{
		SteamMatchmaking.OnLobbyCreated -= OnLobbyCreated;
		SteamMatchmaking.OnLobbyEntered -= OnLobbyEntered;
		SteamFriends.OnGameLobbyJoinRequested -= OnGameLobbyJoinRequested;
		SteamMatchmaking.OnLobbyDataChanged -= OnLobbyDataChanged;
		SteamMatchmaking.OnLobbyMemberJoined -= OnLobbyMemberJoined;
		SteamMatchmaking.OnLobbyMemberLeave -= OnLobbyMemberLeft;
		SteamMatchmaking.OnLobbyMemberDataChanged -= OnLobbyMemberDataChanged;
		SteamFriends.OnGameOverlayActivated -= OnGameOverlayActivated;
	}

	private void Start()
	{
		string commandLineArg = SemiFunc.GetCommandLineArg("+connect_lobby");
		if (!string.IsNullOrEmpty(commandLineArg) && ulong.TryParse(commandLineArg, out var result) && result != 0)
		{
			lobbyIdToAutoJoin = result;
		}
	}

	private void OnLobbyMemberJoined(Lobby _lobby, Friend _friend)
	{
		Debug.Log($"Steam: Lobby member joined: {_friend.Name} ({_friend.Id})");
		SetPlayedWith();
		UpdateSteamFriendGrouping(_lobby);
		DiscordManager.instance?.activityParty?.SetCurrentSize(_lobby.MemberCount);
		DiscordManager.instance?.RefreshDiscordRichPresence();
	}

	private void OnLobbyMemberLeft(Lobby _lobby, Friend _friend)
	{
		Debug.Log($"Steam: Lobby member left: {_friend.Name} ({_friend.Id})");
		UpdateSteamFriendGrouping(_lobby);
		DiscordManager.instance?.activityParty?.SetCurrentSize(_lobby.MemberCount);
		DiscordManager.instance?.RefreshDiscordRichPresence();
		if ((bool)DebugCommandHandler.instance)
		{
			DebugCommandHandler.instance.enemyNoVision.Remove(_friend.Id.ToString());
		}
		if ((bool)EnemyDirector.instance)
		{
			EnemyDirector.instance.debugNoVision.Remove(_friend.Id.ToString());
		}
		if ((bool)GameManager.instance && SemiFunc.IsMasterClient() && GameManager.instance.maxPlayers < _lobby.MaxMembers)
		{
			GameManager.instance.SetMaxPlayers(GameManager.instance.maxPlayers);
		}
	}

	private void OnLobbyMemberDataChanged(Lobby _lobby, Friend _friend)
	{
		Debug.Log(" ");
		Debug.Log($"Steam: Lobby member data changed for: {_friend.Name} ({_friend.Id})");
		Debug.Log("I am " + SteamClient.Name);
		Debug.Log("Current Owner: " + _lobby.Owner.Name);
		if (PhotonNetwork.IsMasterClient && RunManager.instance.masterSwitched && (ulong)SteamClient.SteamId == (ulong)_lobby.Owner.Id)
		{
			Debug.Log("I am the new owner and i am locking the lobby.");
			LockLobby();
		}
	}

	internal void OnGameLobbyJoinRequested(Lobby _lobby, SteamId _steamID)
	{
		if (SemiFunc.IsSplashScreen())
		{
			lobbyIdToAutoJoin = _lobby.Id;
		}
		else
		{
			JoinSteamLobby(_lobby);
		}
	}

	private void OnLobbyDataChanged(Lobby _lobby)
	{
		if (_lobby.MaxMembers != cachedMaxMembers)
		{
			cachedMaxMembers = _lobby.MaxMembers;
			if ((bool)DiscordManager.instance && DiscordManager.instance.activityParty != null)
			{
				DiscordManager.instance.activityParty.SetMaxSize(cachedMaxMembers);
				DiscordManager.instance.RefreshDiscordRichPresence();
			}
		}
	}

	internal async void JoinSteamLobby(Lobby _lobby)
	{
		if ((ulong)_lobby.Id == (ulong)currentLobby.Id)
		{
			Debug.Log("Steam: Already in this lobby.");
			return;
		}
		PhotonNetwork.Disconnect();
		LeaveLobby();
		GameManager.instance.SetGameMode(0);
		GameManager.instance.SetConnectRandom(_connectRandom: false);
		GameManager.instance.SetLobbyType(GameManager.LobbyTypes.Private);
		if (SemiFunc.RunIsTutorial())
		{
			TutorialDirector.instance.EndTutorial();
		}
		GameDirector.instance.OutroStart();
		ResultScreenUI.instance.Disable();
		Debug.Log("Steam: Game lobby join requested: " + _lobby.Id.ToString());
		await SteamMatchmaking.JoinLobbyAsync(_lobby.Id);
		StatsManager.instance.saveFileCurrent = "";
		if (!SemiFunc.IsMainMenu())
		{
			RunManager.instance.lobbyJoin = true;
			RunManager.instance.ChangeLevel(_completedLevel: true, _levelFailed: false, RunManager.ChangeLevelType.LobbyMenu);
		}
		else
		{
			joinLobby = true;
			MenuManager.instance?.PageCloseAll();
			MenuManager.instance?.PageOpen(MenuPageIndex.Main);
		}
	}

	private void OnLobbyEntered(Lobby _lobby)
	{
		currentLobby.Leave();
		currentLobby = _lobby;
		Debug.Log("Steam: Lobby entered with ID: " + _lobby.Id.ToString());
		Debug.Log("Steam: Region: " + _lobby.GetData("Region"));
		SetPlayedWith();
		cachedMaxMembers = _lobby.MaxMembers;
		UpdateSteamFriendGrouping(_lobby);
		if ((bool)DiscordManager.instance)
		{
			DiscordManager.instance.activityParty = new ActivityParty();
			DiscordManager.instance.activityParty.SetId(_lobby.Owner.Id.ToString());
			DiscordManager.instance.activityParty.SetCurrentSize(_lobby.MemberCount);
			DiscordManager.instance.activityParty.SetMaxSize(cachedMaxMembers);
			DiscordManager.instance.activityParty.SetPrivacy(ActivityPartyPrivacy.Private);
		}
	}

	private void OnLobbyCreated(Result _result, Lobby _lobby)
	{
		if (_result == Result.OK)
		{
			Debug.Log("Steam: Lobby created with ID: " + _lobby.Id.ToString());
			return;
		}
		Debug.LogError("Steam: Failed to create lobby. Error: " + _result);
		NetworkManager.instance.LeavePhotonRoom();
	}

	public async void HostLobby(bool _open)
	{
		Debug.Log("Steam: Hosting lobby...");
		Lobby? lobby = await SteamMatchmaking.CreateLobbyAsync(GameManager.instance.maxPlayers);
		if (!lobby.HasValue)
		{
			Debug.LogError("Lobby created but not correctly instantiated.");
		}
		else if (_open)
		{
			lobby.Value.SetPublic();
			lobby.Value.SetJoinable(b: false);
			privateLobby = false;
		}
		else
		{
			lobby.Value.SetPrivate();
			lobby.Value.SetFriendsOnly();
			lobby.Value.SetJoinable(b: false);
			privateLobby = true;
		}
	}

	public void LeaveLobby()
	{
		if (SteamClient.IsValid && currentLobby.IsOwnedBy(SteamClient.SteamId))
		{
			Debug.Log("Steam: Leaving lobby... and ruining it for others.");
			currentLobby.SetData("BuildName", "");
			currentLobby.SetData("BuildBranch", "");
		}
		else
		{
			Debug.Log("Steam: Leaving lobby...");
		}
		PlatformManager.instance.CancelAuthTicket();
		if (SteamClient.IsValid)
		{
			currentLobby.Leave();
		}
		currentLobby = noLobby;
		UpdateSteamFriendGrouping(noLobby);
		if ((bool)DiscordManager.instance)
		{
			DiscordManager.instance.activityParty = null;
		}
	}

	public void UnlockLobby(bool _open)
	{
		Debug.Log("Steam: Unlocking lobby...");
		if (_open)
		{
			currentLobby.SetPublic();
			privateLobby = false;
		}
		else
		{
			currentLobby.SetPrivate();
			currentLobby.SetFriendsOnly();
			privateLobby = true;
		}
		currentLobby.SetJoinable(b: true);
	}

	public void LockLobby()
	{
		Debug.Log("Steam: Locking lobby...");
		currentLobby.SetPrivate();
		currentLobby.SetFriendsOnly();
		currentLobby.SetJoinable(b: false);
		privateLobby = true;
	}

	public void JoinLobby(SteamId _lobbyID)
	{
		Debug.Log("Steam: Joining lobby...");
		SteamMatchmaking.JoinLobbyAsync(_lobbyID);
	}

	public void SetLobbyData(string _roomName)
	{
		Debug.Log("Steam: Setting lobby data...");
		currentLobby.SetData("Region", PhotonNetwork.CloudRegion);
		currentLobby.SetData("BuildName", DataDirector.instance.PhotonVersionGet());
		currentLobby.SetData("BuildBranch", SteamApps.CurrentBetaName ?? "");
		currentLobby.SetData("RoomName", _roomName);
		if (privateLobby && !string.IsNullOrEmpty(DataDirector.instance.networkPassword))
		{
			currentLobby.SetData("HasPassword", "1");
		}
		else
		{
			currentLobby.SetData("HasPassword", "0");
		}
	}

	public void OpenSteamOverlayToJoin()
	{
		StartCoroutine(OpenOverlayOnRelease(() =>
		{
			SteamFriends.OpenOverlay("friends");
		}));
	}

	public void OpenSteamOverlayToInvite()
	{
		StartCoroutine(OpenOverlayOnRelease(() =>
		{
			if (!SteamUtils.IsOverlayEnabled)
			{
				SteamFriends.OpenOverlay("friends");
			}
			else
			{
				SteamFriends.OpenGameInviteOverlay(currentLobby.Id.Value);
			}
		}));
	}

	public void OpenSteamUserOverlay(SteamId _steamID)
	{
		StartCoroutine(OpenOverlayOnRelease(() =>
		{
			SteamFriends.OpenUserOverlay(_steamID, "steamid");
		}));
	}

	private IEnumerator OpenOverlayOnRelease(Action _open)
	{
		while (SemiFunc.InputHold(InputKey.UIClick))
		{
			yield return null;
		}
		_open();
	}

	private void OnGameOverlayActivated(bool obj)
	{
		if (obj)
		{
			InputManager.instance.ResetInput();
		}
	}

	public void SetPlayedWith()
	{
		foreach (Friend member in currentLobby.Members)
		{
			SteamFriends.SetPlayedWith(member.Id);
		}
	}

	public void UpdateSteamFriendGrouping(Lobby _lobby)
	{
		if (SteamClient.IsValid)
		{
			if (DataDirector.instance.SettingValueFetch(DataDirector.Setting.RichPresence) == 2 && (ulong)_lobby.Id != (ulong)noLobby.Id)
			{
				SteamFriends.SetRichPresence("steam_player_group", _lobby.Id.ToString());
				SteamFriends.SetRichPresence("steam_player_group_size", _lobby.MemberCount.ToString());
			}
			else
			{
				SteamFriends.SetRichPresence("steam_player_group", null);
				SteamFriends.SetRichPresence("steam_player_group_size", null);
			}
		}
	}

	public void StartAutoJoiningLobby()
	{
		Debug.Log("Auto-Connecting to lobby: " + lobbyIdToAutoJoin);
		JoinSteamLobby(new Lobby(lobbyIdToAutoJoin));
		lobbyIdToAutoJoin = 0uL;
	}
}
