using System.Linq;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MenuPlayerListed : MonoBehaviour
{
	internal PlayerAvatar playerAvatar;

	internal Player playerPhoton;

	internal int listSpot;

	public TextMeshProUGUI playerName;

	public MenuPlayerHead playerHead;

	private RectTransform parentTransform;

	private Vector3 midScreenFocus;

	public TextMeshProUGUI pingText;

	private bool localFetch;

	internal bool isLocal;

	public bool isSpectate = true;

	public GameObject leftCrown;

	public GameObject rightCrown;

	public bool forceCrown;

	public bool brightName;

	[Space]
	private MenuPlayerListedSteam steamButton;

	private void Start()
	{
		parentTransform = base.transform.parent.GetComponent<RectTransform>();
		playerHead.focusPoint.SetParent(parentTransform);
		playerHead.myFocusPoint.SetParent(parentTransform);
		midScreenFocus = new Vector3(MenuManager.instance.screenUIWidth / 2, MenuManager.instance.screenUIHeight / 2, 0f) - parentTransform.localPosition - parentTransform.parent.GetComponent<RectTransform>().localPosition;
		if (forceCrown)
		{
			leftCrown.SetActive(value: true);
			rightCrown.SetActive(value: true);
			PlayerAvatar playerAvatar = null;
			if ((bool)Arena.instance)
			{
				playerAvatar = Arena.instance.winnerPlayer;
			}
			if (!playerAvatar && (bool)ArenaRace.instance)
			{
				playerAvatar = ArenaRace.instance.winnerPlayer;
			}
			if ((bool)playerAvatar)
			{
				ForcePlayer(playerAvatar);
			}
			TextMeshProUGUI componentInChildren = GetComponentInChildren<TextMeshProUGUI>();
			if ((bool)componentInChildren && (bool)this.playerAvatar)
			{
				componentInChildren.text = this.playerAvatar.playerName;
			}
		}
		steamButton = GetComponentInChildren<MenuPlayerListedSteam>();
		if ((bool)steamButton && !SemiFunc.RunIsLobbyMenu())
		{
			steamButton.gameObject.SetActive(value: false);
		}
	}

	public void ForcePlayer(PlayerAvatar _playerAvatar)
	{
		playerHead.SetPlayer(_playerAvatar);
		playerAvatar = _playerAvatar;
		localFetch = false;
	}

	private void Update()
	{
		if (!this.playerAvatar && playerPhoton != null)
		{
			PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonPlayer(playerPhoton);
			if ((bool)playerAvatar)
			{
				this.playerAvatar = playerAvatar;
				playerHead.SetPlayer(this.playerAvatar);
			}
		}
		if (SemiFunc.PerSecond(5f, this) && (bool)this.playerAvatar && !forceCrown)
		{
			bool flag = SessionManager.instance.crownedPlayerSteamID == this.playerAvatar.steamID;
			if (flag != leftCrown.activeSelf || flag != rightCrown.activeSelf)
			{
				leftCrown.SetActive(flag);
				rightCrown.SetActive(flag);
			}
		}
		if (!localFetch && ((bool)this.playerAvatar || playerPhoton != null))
		{
			MenuButtonKick componentInChildren = GetComponentInChildren<MenuButtonKick>();
			if ((bool)componentInChildren)
			{
				componentInChildren.Setup(this.playerAvatar, playerPhoton);
			}
			isLocal = (this.playerAvatar ? this.playerAvatar.isLocal : playerPhoton.IsLocal);
			localFetch = true;
			if (isLocal && (bool)steamButton)
			{
				steamButton.gameObject.SetActive(value: false);
			}
			SetupRowNavigation();
		}
		if (!forceCrown && playerHead.myFocusPoint.localPosition != midScreenFocus)
		{
			playerHead.myFocusPoint.localPosition = midScreenFocus;
		}
		if ((bool)this.playerAvatar || playerPhoton != null)
		{
			if (isSpectate && (bool)this.playerAvatar && playerName.text != this.playerAvatar.playerName)
			{
				playerName.text = this.playerAvatar.playerName;
			}
			PlayerVoiceChat playerVoiceChat = (((bool)this.playerAvatar && this.playerAvatar.voiceChatFetched) ? this.playerAvatar.voiceChat : ((playerPhoton != null) ? SemiFunc.PlayerVoiceChatGetFromPhotonPlayer(playerPhoton) : null));
			if ((bool)this.playerAvatar && (bool)this.playerAvatar.playerDeathHead && this.playerAvatar.playerDeathHead.spectated)
			{
				Color color = Color.Lerp(Color.white, Color.black, 0.9f);
				playerName.color = Color.Lerp(playerName.color, color, Time.deltaTime * 10f);
			}
			else if ((bool)playerVoiceChat && playerVoiceChat.isTalking)
			{
				Color color2 = new Color(0.6f, 0.6f, 0.4f);
				if (brightName)
				{
					color2 = Color.white;
				}
				playerName.color = Color.Lerp(playerName.color, color2, Time.deltaTime * 10f);
			}
			else
			{
				Color color3 = new Color(0.2f, 0.2f, 0.2f);
				if (brightName)
				{
					color3 = Color.white;
				}
				playerName.color = Color.Lerp(playerName.color, color3, Time.deltaTime * 10f);
			}
		}
		if (!forceCrown)
		{
			if (!SemiFunc.RunIsLobbyMenu())
			{
				base.transform.localPosition = new Vector3(-23f, -listSpot * 22, 0f);
			}
			else
			{
				base.transform.localPosition = new Vector3(0f, -listSpot * 32, 0f);
			}
		}
	}

	private void SetupRowNavigation()
	{
		MenuSelectableElement[] array = (from el in GetComponentsInChildren<MenuSelectableElement>()
			where el.interactable
			orderby el.rectTransform.TransformPoint(el.rectTransform.rect.center).x
			select el).ToArray();
		if (array.Length >= 2)
		{
			for (int num = 0; num < array.Length; num++)
			{
				Navigation navigation = array[num].navigation;
				navigation.selectOnLeft = ((num > 0) ? array[num - 1] : null);
				navigation.selectOnRight = ((num < array.Length - 1) ? array[num + 1] : null);
				array[num].navigation = navigation;
			}
		}
		if (SemiFunc.RunIsLobbyMenu() && (bool)MenuPageLobby.instance)
		{
			MenuPageLobby.instance.KickNavigationUpdate();
		}
	}

	internal MenuSelectableElement KickSelectableGet()
	{
		MenuButtonKick componentInChildren = GetComponentInChildren<MenuButtonKick>();
		if (!componentInChildren)
		{
			return null;
		}
		return componentInChildren.GetComponentInChildren<MenuSelectableElement>();
	}

	public void MenuPlayerListedOutro()
	{
		Object.Destroy(base.gameObject);
	}
}
