using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public class MenuPageEsc : MonoBehaviour
{
	public static MenuPageEsc instance;

	internal MenuPage menuPage;

	public GameObject playerMicrophoneVolumeSliderPrefab;

	internal Dictionary<Player, MenuSliderPlayerMicGain> playerMicGainSliders = new Dictionary<Player, MenuSliderPlayerMicGain>();

	public RectTransform mainMenuRectTransform;

	public GameObject moonsObject;

	public MenuButton customizeButton;

	public MenuElementCosmeticHighlight customizeHighlightObj;

	public MenuButton quitButton;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Start()
	{
		instance = this;
		menuPage = GetComponent<MenuPage>();
		PlayerGainSlidersUpdate();
		UpdateMenuButtonPosition();
		UpdateHighlight();
		SemiFunc.MenuNavigationBlock(quitButton, Vector2.down);
	}

	private void Update()
	{
		if (SemiFunc.MenuLevel())
		{
			menuPage.PageStateSet(MenuPage.PageState.Closing);
		}
		if (SemiFunc.InputDown(InputKey.Back) && menuPage.isInteractable && menuPage.currentPageState != MenuPage.PageState.Closing)
		{
			ButtonEventContinue();
		}
	}

	public void ButtonEventContinue()
	{
		menuPage.PageStateSet(MenuPage.PageState.Closing);
	}

	public void PlayerGainSlidersUpdate()
	{
		List<Player> list = new List<Player>();
		foreach (Player key in playerMicGainSliders.Keys)
		{
			if (key == null || !playerMicGainSliders[key])
			{
				list.Add(key);
			}
		}
		foreach (Player item in list)
		{
			playerMicGainSliders.Remove(item);
		}
		Player[] playerList = PhotonNetwork.PlayerList;
		foreach (Player player in playerList)
		{
			if (!playerMicGainSliders.ContainsKey(player) && !player.IsLocal)
			{
				PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonPlayer(player);
				float x = 375f;
				if (SemiFunc.IsMasterClient())
				{
					x = 400f;
				}
				GameObject obj = Object.Instantiate(playerMicrophoneVolumeSliderPrefab, base.transform);
				obj.transform.localPosition = new Vector3(x, 21f, 0f);
				obj.transform.localPosition += new Vector3(0f, 25f * (float)playerMicGainSliders.Count, 0f);
				MenuSliderPlayerMicGain component = obj.GetComponent<MenuSliderPlayerMicGain>();
				component.playerPhoton = player;
				component.playerAvatar = playerAvatar;
				component.SliderNameSet(playerAvatar ? playerAvatar.playerName : player.NickName);
				playerMicGainSliders.Add(player, component);
			}
		}
	}

	public void ButtonEventSelfDestruct()
	{
		if (SemiFunc.IsMultiplayer())
		{
			ChatManager.instance.PossessSelfDestruction();
		}
		else
		{
			PlayerAvatar.instance.playerHealth.Hurt(PlayerAvatar.instance.playerHealth.health, savingGrace: false);
		}
		MenuManager.instance.PageCloseAll();
	}

	public void ButtonEventQuit()
	{
		RunManager.instance.skipLoadingUI = true;
		foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
		{
			player.quitApplication = true;
		}
		GameDirector.instance.OutroStart();
		ResultScreenUI.instance.Disable();
	}

	public void ButtonEventQuitToMenu()
	{
		GameDirector.instance.OutroStart();
		ResultScreenUI.instance.Disable();
		NetworkManager.instance.leavePhotonRoom = true;
	}

	public void ButtonEventChangeColor()
	{
		if ((bool)MetaManager.instance && MetaManager.instance.saveReady)
		{
			MenuManager.instance.PageSwap(MenuPageIndex.Cosmetics);
		}
	}

	public void ButtonEventSettings()
	{
		MenuManager.instance.PageSwap(MenuPageIndex.Settings);
	}

	public void ButtonEventMoons()
	{
		MenuManager.instance.PageSwap(MenuPageIndex.Moons);
	}

	public void UpdateMenuButtonPosition()
	{
		if (RunManager.instance.moonLevel < 1)
		{
			moonsObject.SetActive(value: false);
			mainMenuRectTransform.anchoredPosition = new Vector2(mainMenuRectTransform.anchoredPosition.x, mainMenuRectTransform.anchoredPosition.y + 32f);
		}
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
		customizeButton.buttonText.margin = new Vector4(10f, 0f, flag ? 25 : 10, 0f);
		customizeButton.colorNormal = (flag ? new Color(1f, 0.55f, 0f) : Color.gray);
		customizeButton.colorHover = (flag ? new Color(1f, 0.9f, 0f) : Color.white);
	}
}
