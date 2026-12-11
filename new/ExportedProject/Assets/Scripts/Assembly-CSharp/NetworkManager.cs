using System;
using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using Photon.Voice.PUN;
using UnityEngine;
using UnityEngine.SceneManagement;

public class NetworkManager : MonoBehaviourPunCallbacks, IPunObservable
{
	public static NetworkManager instance;

	public float gameTime;

	public GameObject playerAvatarPrefab;

	public LocalizedAsset disconnectedHeaderLocalized;

	public LocalizedAsset disconnectedCausePrefixLocalized;

	public LocalizedAsset reasonStuckInLoadingLocalized;

	public LocalizedAsset reasonHostDisconnectedLocalized;

	public LocalizedAsset disconnectedButtonLocalized;

	public LocalizedAsset kickedHeaderLocalized;

	public LocalizedAsset kickedCauseLocalized;

	public LocalizedAsset kickedButtonLocalized;

	private List<Player> instantiatedPlayerAvatarsList = new List<Player>();

	private int instantiatedPlayerAvatars;

	private bool LoadingDone;

	internal bool leavePhotonRoom;

	internal float loadingScreenTimer;

	private bool wasKickedByServer;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Start()
	{
		instance = this;
		RunManager.instance.SceneHandoffMessagesSet(this);
		if (RunManager.instance.SceneHandoffCancelling)
		{
			if ((bool)LevelGenerator.Instance)
			{
				LevelGenerator.Instance.GenerateCancel();
			}
		}
		else if (GameManager.instance.gameMode == 1 && !PhotonNetwork.InRoom)
		{
			Debug.LogWarning("the level scene started without a photon room... the connection dropped while it was loading... leaving to the menu");
			if ((bool)LevelGenerator.Instance)
			{
				LevelGenerator.Instance.GenerateCancel();
			}
			LeavePhotonRoom();
		}
		else
		{
			if (GameManager.instance.gameMode != 1)
			{
				return;
			}
			RunManager.instance.multiplayerPool.ResourceCache[playerAvatarPrefab.name] = playerAvatarPrefab;
			PhotonNetwork.Instantiate(playerAvatarPrefab.name, Vector3.zero, Quaternion.identity, 0);
			PhotonNetwork.SerializationRate = 25;
			PhotonNetwork.SendRate = 25;
			bool flag = true;
			PhotonVoiceView[] array = UnityEngine.Object.FindObjectsByType<PhotonVoiceView>(FindObjectsSortMode.None);
			for (int i = 0; i < array.Length; i++)
			{
				if (array[i].GetComponent<PhotonView>().Owner == PhotonNetwork.LocalPlayer)
				{
					flag = false;
					break;
				}
			}
			if (flag)
			{
				PhotonNetwork.InstantiatePersistent("Voice", Vector3.zero, Quaternion.identity, 0);
			}
			base.photonView.RPC("PlayerSpawnedRPC", RpcTarget.MasterClient);
		}
	}

	public override void OnEnable()
	{
		base.OnEnable();
		PhotonNetwork.NetworkingClient.EventReceived += OnEventReceivedCustom;
	}

	public override void OnDisable()
	{
		base.OnDisable();
		PhotonNetwork.NetworkingClient.EventReceived -= OnEventReceivedCustom;
	}

	[PunRPC]
	public void PlayerSpawnedRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		Room currentRoom = PhotonNetwork.CurrentRoom;
		if (PhotonNetwork.IsMasterClient && _info.Sender != null && currentRoom != null && currentRoom.GetPlayer(_info.Sender.ActorNumber) == _info.Sender && !instantiatedPlayerAvatarsList.Contains(_info.Sender))
		{
			instantiatedPlayerAvatarsList.Add(_info.Sender);
			instantiatedPlayerAvatars++;
		}
	}

	[PunRPC]
	private void GameEventSetRPC(int _event, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && !LevelGenerator.Instance.AllPlayersReady && Enum.IsDefined(typeof(GameManager.GameEvents), _event))
		{
			GameManager.instance.GameEventHostSet((GameManager.GameEvents)_event);
		}
	}

	[PunRPC]
	public void AllPlayerSpawnedRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			LevelGenerator.Instance.AllPlayersReady = true;
		}
	}

	public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
	{
		if (SemiFunc.MasterOnlyRPC(info))
		{
			if (stream.IsWriting)
			{
				stream.SendNext(instantiatedPlayerAvatars);
			}
			else
			{
				instantiatedPlayerAvatars = (int)stream.ReceiveNext();
			}
		}
	}

	private bool PlayerAvatarsReady()
	{
		instantiatedPlayerAvatars = 0;
		Room currentRoom = PhotonNetwork.CurrentRoom;
		if (currentRoom == null || currentRoom.PlayerCount == 0)
		{
			return false;
		}
		foreach (Player value in currentRoom.Players.Values)
		{
			if (instantiatedPlayerAvatarsList.Contains(value))
			{
				instantiatedPlayerAvatars++;
			}
		}
		return instantiatedPlayerAvatars == currentRoom.PlayerCount;
	}

	private void Update()
	{
		if (RunManager.instance.SceneHandoffCancelling)
		{
			return;
		}
		if (GameManager.instance.gameMode == 1 && PhotonNetwork.IsMasterClient && !LoadingDone && PlayerAvatarsReady())
		{
			base.photonView.RPC("GameEventSetRPC", RpcTarget.OthersBuffered, (int)GameManager.instance.currentGameEvent);
			base.photonView.RPC("AllPlayerSpawnedRPC", RpcTarget.AllBuffered);
			LoadingDone = true;
		}
		if (LoadingScreenActive())
		{
			loadingScreenTimer += Time.deltaTime;
			if (StuckInLoading() && SemiFunc.InputDown(InputKey.Back))
			{
				TriggerLeavePhotonRoomForcedStuckInLoading();
			}
		}
		else
		{
			loadingScreenTimer = 0f;
		}
	}

	private bool LoadingScreenActive()
	{
		if (GameDirector.instance.currentState == GameDirector.gameState.Load || GameDirector.instance.currentState == GameDirector.gameState.EndWait || (GameDirector.instance.currentState == GameDirector.gameState.Start && !LoadingUI.instance.levelAnimationCompleted))
		{
			return !MenuPagePassword.instance;
		}
		return false;
	}

	internal bool StuckInLoading()
	{
		if (!RunManager.instance.SceneHandoffCancelling && loadingScreenTimer >= 25f)
		{
			return LoadingScreenActive();
		}
		return false;
	}

	public void LeavePhotonRoom()
	{
		leavePhotonRoom = false;
		RunManager.instance.LeavePhotonRoom();
	}

	public override void OnPlayerEnteredRoom(Player newPlayer)
	{
		SemiFunc.PlayerCameraRemoteRevisionImpulse();
		Debug.Log("Player entered room: " + newPlayer.NickName + " (" + newPlayer.UserId + ")");
		if ((bool)MenuPageLobby.instance)
		{
			MenuPageLobby.instance.JoiningPlayer(newPlayer.NickName);
		}
		if (PhotonNetwork.IsMasterClient && (bool)StatsManager.instance)
		{
			StatsManager.instance.NetworkSyncShadowReset();
		}
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonPlayer(newPlayer);
		if ((bool)playerAvatar && !string.IsNullOrEmpty(newPlayer.UserId) && !GameManager.instance.localTest)
		{
			playerAvatar.AddToStatsManagerForced(newPlayer.NickName, newPlayer.UserId);
		}
	}

	public override void OnPlayerLeftRoom(Player otherPlayer)
	{
		PlayerObjectsLeave(otherPlayer);
		SemiFunc.PlayerCameraRemoteRevisionImpulse();
		Debug.Log("Player left room: " + otherPlayer.NickName + " (" + otherPlayer.UserId + ")");
	}

	private void PlayerObjectsLeave(Player _player)
	{
		if (_player == null || _player.IsInactive || leavePhotonRoom || !PhotonNetwork.InRoom)
		{
			return;
		}
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonPlayer(_player);
		if (!playerAvatar)
		{
			return;
		}
		if ((bool)playerAvatar.playerDeathHead)
		{
			playerAvatar.playerDeathHead.transform.SetParent(null, worldPositionStays: true);
			playerAvatar.playerDeathHead.gameObject.SetActive(value: false);
		}
		if ((bool)playerAvatar.tumble)
		{
			playerAvatar.tumble.transform.SetParent(null, worldPositionStays: true);
			playerAvatar.tumble.gameObject.SetActive(value: false);
		}
		if (PhotonNetwork.IsMasterClient)
		{
			if ((bool)playerAvatar.playerDeathHead)
			{
				PhotonNetwork.Destroy(playerAvatar.playerDeathHead.gameObject);
			}
			if ((bool)playerAvatar.tumble)
			{
				PhotonNetwork.Destroy(playerAvatar.tumble.gameObject);
			}
		}
	}

	public override void OnMasterClientSwitched(Player _newMasterClient)
	{
		Debug.Log("Master client left...");
		string headerText = disconnectedHeaderLocalized?.GetLocalizedString() ?? "Disconnected";
		string text = disconnectedCausePrefixLocalized?.GetLocalizedString() ?? "Cause:";
		string text2 = reasonHostDisconnectedLocalized?.GetLocalizedString() ?? "Host disconnected";
		string buttonText = disconnectedButtonLocalized?.GetLocalizedString() ?? "Ok Dang";
		MenuManager.instance.PagePopUpScheduled(headerText, Color.red, "<b>" + text + "</b>\n" + text2, buttonText, richText: true);
		TriggerLeavePhotonRoomForced();
	}

	public void TriggerLeavePhotonRoomForcedStuckInLoading()
	{
		TriggerLeavePhotonRoomForced();
		string headerText = disconnectedHeaderLocalized?.GetLocalizedString() ?? "Disconnected";
		string text = disconnectedCausePrefixLocalized?.GetLocalizedString() ?? "Cause:";
		string text2 = reasonStuckInLoadingLocalized?.GetLocalizedString() ?? "Stuck in loading";
		string buttonText = disconnectedButtonLocalized?.GetLocalizedString() ?? "Ok Dang";
		MenuManager.instance.PagePopUpScheduled(headerText, Color.red, "<b>" + text + "</b>\n" + text2, buttonText, richText: true);
	}

	public void TriggerLeavePhotonRoomForced()
	{
		if (RunManager.instance.SceneHandoffActive)
		{
			RunManager.instance.SceneHandoffCancel(null);
			return;
		}
		leavePhotonRoom = true;
		if ((bool)LevelGenerator.Instance)
		{
			LevelGenerator.Instance.GenerateCancel();
		}
		GameDirector.instance.currentState = GameDirector.gameState.Main;
		GameDirector.instance.OutroStart();
		ResultScreenUI.instance.Disable();
	}

	public override void OnDisconnected(DisconnectCause cause)
	{
		Debug.Log($"Disconnected from server for reason {cause}");
		if (cause == DisconnectCause.ApplicationQuit)
		{
			return;
		}
		if (RunManager.instance.SceneHandoffActive)
		{
			RunManager.instance.SceneHandoffCancel(cause);
		}
		else
		{
			if (cause == DisconnectCause.DisconnectByClientLogic || cause == DisconnectCause.DisconnectByServerLogic)
			{
				return;
			}
			NetworkDisconnectReport(cause);
			string headerText = disconnectedHeaderLocalized?.GetLocalizedString() ?? "Disconnected";
			string text = disconnectedCausePrefixLocalized?.GetLocalizedString() ?? "Cause:";
			string buttonText = disconnectedButtonLocalized?.GetLocalizedString() ?? "Ok Dang";
			bool flag = cause == DisconnectCause.DisconnectByDisconnectMessage && wasKickedByServer;
			wasKickedByServer = false;
			string text2 = cause.ToString();
			if (cause == DisconnectCause.DisconnectByDisconnectMessage && !string.IsNullOrEmpty(PhotonNetwork.NetworkingClient.DisconnectMessage))
			{
				text2 = PhotonNetwork.NetworkingClient.DisconnectMessage;
			}
			if (SemiFunc.IsMainMenu())
			{
				MenuManager.instance.PageCloseAll();
				MenuManager.instance.PageOpen(MenuPageIndex.Main);
				if (!flag)
				{
					MenuManager.instance.PagePopUp(headerText, Color.red, "<b>" + text + "\n</b>" + text2, buttonText, richText: true);
				}
				return;
			}
			if (!flag)
			{
				MenuManager.instance.PagePopUpScheduled(headerText, Color.red, "<b>" + text + "\n</b>" + text2, buttonText, richText: true);
			}
			leavePhotonRoom = true;
			if ((bool)LevelGenerator.Instance)
			{
				LevelGenerator.Instance.GenerateCancel();
			}
			LeavePhotonRoom();
		}
	}

	private void OnEventReceivedCustom(EventData photonEvent)
	{
		if (photonEvent.Code == 199)
		{
			Debug.Log("You were kicked by the server.");
			wasKickedByServer = true;
			string headerText = kickedHeaderLocalized?.GetLocalizedString() ?? "Kicked";
			string bodyText = kickedCauseLocalized?.GetLocalizedString() ?? "You were kicked by the host.";
			string buttonText = kickedButtonLocalized?.GetLocalizedString() ?? "Ok Dang";
			MenuManager.instance.PagePopUpScheduled(headerText, Color.red, bodyText, buttonText, richText: true);
			TriggerLeavePhotonRoomForced();
		}
	}

	public void DestroyRunObjects()
	{
		if (SemiFunc.IsMultiplayer())
		{
			Debug.Log("destroyed the run network objects");
			PhotonNetwork.DestroyNonPersistent();
		}
	}

	public void DestroyAll()
	{
		if (SemiFunc.IsMultiplayer())
		{
			Debug.Log("Destroyed all network objects.");
			PhotonNetwork.DestroyAll();
		}
	}

	public void KickPlayer(Player _playerAvatar)
	{
		if (SemiFunc.IsMasterClient())
		{
			object[] eventContent = new object[1] { _playerAvatar.ActorNumber };
			RaiseEventOptions raiseEventOptions = new RaiseEventOptions
			{
				Receivers = ReceiverGroup.All
			};
			PhotonNetwork.RaiseEvent(123, eventContent, raiseEventOptions, SendOptions.SendReliable);
		}
	}

	public void BanPlayer(Player _playerAvatar)
	{
		if (SemiFunc.IsMasterClient())
		{
			object[] eventContent = new object[1] { _playerAvatar.ActorNumber };
			RaiseEventOptions raiseEventOptions = new RaiseEventOptions
			{
				Receivers = ReceiverGroup.All
			};
			PhotonNetwork.RaiseEvent(124, eventContent, raiseEventOptions, SendOptions.SendReliable);
		}
	}

	private void OnApplicationQuit()
	{
	}

	private static void NetworkDisconnectReport(DisconnectCause _cause)
	{
		try
		{
			LoadBalancingClient networkingClient = PhotonNetwork.NetworkingClient;
			LoadBalancingPeer loadBalancingPeer = networkingClient?.LoadBalancingPeer;
			if (loadBalancingPeer != null)
			{
				SystemConnectionSummary systemConnectionSummary = networkingClient.SystemConnectionSummary;
				string text = ((systemConnectionSummary != null) ? $"{systemConnectionSummary} ({systemConnectionSummary.ToInt()})" : "none");
				int num = ((loadBalancingPeer.TimestampOfLastSocketReceive > 0) ? (loadBalancingPeer.ConnectionTime - loadBalancingPeer.TimestampOfLastSocketReceive) : (-1));
				string text2 = (GameDirector.instance ? GameDirector.instance.currentState.ToString() : "none");
				float num2 = (instance ? instance.loadingScreenTimer : 0f);
				Debug.LogError($"network disconnect report: cause={_cause}, summary={text}, build={Application.version}, scene={SceneManager.GetActiveScene().name}, game={text2}, loading={num2:0.0}s, receiveGap={num}ms, rtt={loadBalancingPeer.RoundTripTime}ms, rttVariance={loadBalancingPeer.RoundTripTimeVariance}ms, resends={loadBalancingPeer.ResentReliableCommands}");
			}
		}
		catch (Exception ex)
		{
			Debug.LogError("couldn't write the disconnect report... " + ex.Message);
		}
	}
}
