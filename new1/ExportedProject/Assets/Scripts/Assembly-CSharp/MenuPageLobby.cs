using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MenuPageLobby : MonoBehaviour
{
	public static MenuPageLobby instance;

	internal MenuPage menuPage;

	private float listCheckTimer;

	internal List<Player> lobbyPlayers = new List<Player>();

	internal List<GameObject> listObjects = new List<GameObject>();

	internal List<MenuPlayerListed> menuPlayerListedList = new List<MenuPlayerListed>();

	public GameObject menuPlayerListedPrefab;

	public RectTransform playerListTransform;

	public TextMeshProUGUI roomNameText;

	public TextMeshProUGUI chatPromptText;

	public LocalizedAsset localizedChatPromptText;

	public LocalizedAsset localizedPingText;

	public MenuButton startButton;

	public MenuButton inviteButton;

	public MenuButton leaveButton;

	public CanvasGroup joiningPlayersCanvasGroup;

	private List<string> joiningPlayers = new List<string>();

	private float joiningPlayersTimer;

	private float joiningPlayersEndTimer;

	private bool joiningPlayer;

	public MenuButton customizeButton;

	public MenuElementCosmeticHighlight customizeHighlightObj;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
		menuPage = GetComponent<MenuPage>();
		roomNameText.text = PhotonNetwork.CloudRegion + " " + PhotonNetwork.CurrentRoom?.Name;
		UpdateChatPrompt();
	}

	private void Start()
	{
		if (!SemiFunc.IsMultiplayer())
		{
			inviteButton.gameObject.SetActive(value: false);
		}
		else if (!SemiFunc.IsMasterClient())
		{
			startButton.gameObject.SetActive(value: false);
		}
		SemiFunc.MenuNavigationBlock(customizeButton, Vector2.left);
		SemiFunc.MenuNavigationBlock(leaveButton, Vector2.left);
		SemiFunc.MenuNavigationBlock(inviteButton, Vector2.right);
		LocalizationManager.instance.AddLocalizationChangedCallback(UpdateChatPrompt);
		InputGlyphs.OnGlyphsChanged += UpdateChatPrompt;
	}

	private void OnDestroy()
	{
		LocalizationManager.instance.RemoveLocalizationChangedCallback(UpdateChatPrompt);
		InputGlyphs.OnGlyphsChanged -= UpdateChatPrompt;
	}

	private void Update()
	{
		if (joiningPlayersTimer > 0f)
		{
			joiningPlayersTimer -= Time.deltaTime;
		}
		else if (joiningPlayers.Count > 0)
		{
			joiningPlayers.Clear();
		}
		if (joiningPlayers.Count > 0 || joiningPlayersEndTimer > 0f)
		{
			joiningPlayer = true;
			joiningPlayersCanvasGroup.alpha = Mathf.Lerp(joiningPlayersCanvasGroup.alpha, 1f, Time.deltaTime * 10f);
			startButton.disabled = true;
		}
		else
		{
			joiningPlayersCanvasGroup.alpha = Mathf.Lerp(joiningPlayersCanvasGroup.alpha, 0f, Time.deltaTime * 10f);
			joiningPlayer = false;
			startButton.disabled = false;
		}
		if (joiningPlayersEndTimer > 0f)
		{
			joiningPlayersEndTimer -= Time.deltaTime;
		}
		listCheckTimer -= Time.deltaTime;
		if (!(listCheckTimer <= 0f))
		{
			return;
		}
		listCheckTimer = 1f;
		Player[] playerList = PhotonNetwork.PlayerList;
		bool flag = false;
		Player[] array = playerList;
		foreach (Player player in array)
		{
			if (!lobbyPlayers.Contains(player))
			{
				PlayerAdd(player);
				flag = true;
			}
		}
		foreach (Player item in lobbyPlayers.ToList())
		{
			if (!playerList.Contains(item))
			{
				PlayerRemove(item);
				flag = true;
			}
		}
		if (flag)
		{
			listObjects.Sort((GameObject gameObject, GameObject gameObject2) => gameObject.GetComponent<MenuPlayerListed>().playerPhoton.ActorNumber.CompareTo(gameObject2.GetComponent<MenuPlayerListed>().playerPhoton.ActorNumber));
			for (int num = 0; num < listObjects.Count; num++)
			{
				listObjects[num].GetComponent<MenuPlayerListed>().listSpot = num;
				listObjects[num].transform.SetSiblingIndex(num);
			}
			KickNavigationUpdate();
		}
		foreach (GameObject listObject in listObjects)
		{
			MenuPlayerListed component = listObject.GetComponent<MenuPlayerListed>();
			if ((bool)component.playerAvatar)
			{
				if (component.playerAvatar.photonView.Owner == PhotonNetwork.MasterClient)
				{
					component.playerName.text = component.playerAvatar.playerName;
				}
				else
				{
					component.playerName.text = component.playerAvatar.playerName;
				}
				SetPingText(component.pingText, component.playerAvatar.playerPing);
			}
			else if (component.playerPhoton != null)
			{
				if (component.playerPhoton.IsMasterClient)
				{
					component.playerName.text = component.playerPhoton.NickName;
				}
				else
				{
					component.playerName.text = component.playerPhoton.NickName;
				}
				SetPingText(component.pingText, -1);
			}
		}
	}

	private void PlayerAdd(Player player)
	{
		lobbyPlayers.Add(player);
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonPlayer(player);
		GameObject gameObject = Object.Instantiate(menuPlayerListedPrefab, base.transform);
		MenuPlayerListed component = gameObject.GetComponent<MenuPlayerListed>();
		component.playerPhoton = player;
		component.playerAvatar = playerAvatar;
		component.playerHead.SetPlayer(playerAvatar);
		component.GetComponent<RectTransform>().SetParent(playerListTransform);
		MenuSliderPlayerMicGain componentInChildren = component.GetComponentInChildren<MenuSliderPlayerMicGain>();
		componentInChildren.playerPhoton = player;
		componentInChildren.playerAvatar = playerAvatar;
		if (player.IsLocal)
		{
			Object.Destroy(componentInChildren.gameObject);
		}
		component.transform.localPosition = Vector3.zero;
		listObjects.Add(gameObject);
		menuPlayerListedList.Add(component);
		component.listSpot = Mathf.Max(listObjects.Count - 1, 0);
		foreach (string joiningPlayer in joiningPlayers)
		{
			if (player.NickName == joiningPlayer)
			{
				joiningPlayers.Remove(joiningPlayer);
				joiningPlayersEndTimer = 1f;
				break;
			}
		}
	}

	private void PlayerRemove(Player player)
	{
		lobbyPlayers.Remove(player);
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonPlayer(player);
		foreach (GameObject listObject in listObjects)
		{
			MenuPlayerListed component = listObject.GetComponent<MenuPlayerListed>();
			if (component.playerAvatar == playerAvatar || component.playerPhoton == player)
			{
				component.MenuPlayerListedOutro();
				listObjects.Remove(listObject);
				menuPlayerListedList.Remove(component);
				break;
			}
		}
		for (int i = 0; i < listObjects.Count; i++)
		{
			listObjects[i].GetComponent<MenuPlayerListed>().listSpot = i;
		}
	}

	public void KickNavigationUpdate()
	{
		List<MenuSelectableElement> list = (from x in menuPlayerListedList
			where x
			orderby x.listSpot
			select x.KickSelectableGet() into x
			where x
			select x).ToList();
		for (int num = 0; num < list.Count; num++)
		{
			Navigation navigation = list[num].navigation;
			navigation.selectOnUp = ((num > 0) ? list[num - 1] : null);
			navigation.selectOnDown = ((num < list.Count - 1) ? list[num + 1] : null);
			list[num].navigation = navigation;
		}
	}

	private void SetPingText(TextMeshProUGUI _text, int _ping)
	{
		if (_ping < 0)
		{
			_text.color = new Color(0.6f, 0.6f, 0.6f);
			_text.text = "-";
			return;
		}
		if (_ping < 50)
		{
			_text.color = new Color(0.2f, 0.8f, 0.2f);
		}
		else if (_ping < 100)
		{
			_text.color = new Color(0.8f, 0.8f, 0.2f);
		}
		else if (_ping < 200)
		{
			_text.color = new Color(0.8f, 0.4f, 0.2f);
		}
		else
		{
			_text.color = new Color(0.8f, 0.2f, 0.2f);
		}
		_text.text = localizedPingText.GetLocalizedString(new object[1]
		{
			new
			{
				ping = _ping
			}
		});
	}

	public void JoiningPlayer(string playerName)
	{
		if (!joiningPlayers.Contains(playerName))
		{
			joiningPlayers.Add(playerName);
			joiningPlayersTimer = 10f;
		}
	}

	public void ChangeColorButton()
	{
		if ((bool)MetaManager.instance && MetaManager.instance.saveReady)
		{
			MenuManager.instance.PageOpenOnTop(MenuPageIndex.Cosmetics);
		}
	}

	public void UpdateChatPrompt()
	{
		string text = localizedChatPromptText?.GetLocalizedString() ?? "Press [chat] to chat";
		chatPromptText.text = SemiFunc.InputDisplayReplaceTags(text);
	}

	public void ButtonLeave()
	{
		GameDirector.instance.OutroStart();
		ResultScreenUI.instance.Disable();
		NetworkManager.instance.leavePhotonRoom = true;
	}

	public void ButtonSettings()
	{
		MenuManager.instance.PageOpenOnTop(MenuPageIndex.Settings);
	}

	public void ButtonStart()
	{
		if (joiningPlayer)
		{
			MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Deny);
			return;
		}
		if (PhotonNetwork.CurrentRoom != null)
		{
			PhotonNetwork.SetRoomOpen(_open: false);
			PhotonNetwork.CurrentRoom.IsVisible = false;
		}
		SteamLobbyManager.instance.LockLobby();
		DataDirector.instance.RunsPlayedAdd();
		if (RunManager.instance.loadLevel == 1)
		{
			RunManager.instance.ChangeLevel(_completedLevel: true, _levelFailed: false, RunManager.ChangeLevelType.Shop);
		}
		else if (RunManager.instance.loadLevel == 2)
		{
			RunManager.instance.ChangeLevel(_completedLevel: true, _levelFailed: false);
		}
		else
		{
			RunManager.instance.ChangeLevel(_completedLevel: true, _levelFailed: false, RunManager.ChangeLevelType.RunLevel);
		}
	}

	public void ButtonInvite()
	{
		SteamLobbyManager.instance.OpenSteamOverlayToInvite();
	}

	public void UpdateHighlight()
	{
		if (!customizeHighlightObj)
		{
			return;
		}
		int num = 0;
		for (int i = 0; i < MetaManager.instance.cosmeticAssets.Count; i++)
		{
			if (!MetaManager.instance.cosmeticHistory.Contains(i) && MetaManager.instance.cosmeticUnlocks.Contains(i))
			{
				CosmeticAsset cosmeticAsset = MetaManager.instance.cosmeticAssets[i];
				if ((bool)cosmeticAsset && cosmeticAsset.prefab.IsValid())
				{
					num++;
				}
			}
		}
		bool flag = num > 0;
		customizeHighlightObj.text.text = num.ToString();
		customizeButton.colorNormal = (flag ? new Color(1f, 0.55f, 0f) : Color.gray);
		customizeButton.colorHover = (flag ? new Color(1f, 0.9f, 0f) : Color.white);
	}
}
