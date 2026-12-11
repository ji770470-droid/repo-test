using System.Collections;
using Photon.Pun;
using Photon.Realtime;
using Platforms;
using TMPro;
using UnityEngine;

public class MenuPageRegions : MonoBehaviourPunCallbacks
{
	internal enum Type
	{
		HostGame = 0,
		PlayRandom = 1
	}

	internal Type type;

	private bool connectedToMaster;

	public GameObject regionPrefab;

	public Transform transformStartPosition;

	public MenuScrollBox menuScrollBox;

	public CanvasGroup scrollCanvasGroup;

	public MenuLoadingGraphics loadingGraphics;

	public LocalizedAsset localizedPingText;

	public LocalizedAsset localizedPickBestRegion;

	public LocalizedAsset localizedRegionAsia;

	public LocalizedAsset localizedRegionAU;

	public LocalizedAsset localizedRegionCAE;

	public LocalizedAsset localizedRegionCN;

	public LocalizedAsset localizedRegionEU;

	public LocalizedAsset localizedRegionHK;

	public LocalizedAsset localizedRegionIN;

	public LocalizedAsset localizedRegionJP;

	public LocalizedAsset localizedRegionZA;

	public LocalizedAsset localizedRegionSA;

	public LocalizedAsset localizedRegionKR;

	public LocalizedAsset localizedRegionTR;

	public LocalizedAsset localizedRegionUAE;

	public LocalizedAsset localizedRegionUS;

	public LocalizedAsset localizedRegionUSW;

	public LocalizedAsset localizedRegionUSSC;

	private void Start()
	{
		GameManager.instance.localTest = false;
		MenuSelectableElement componentInChildren = loadingGraphics.GetComponentInChildren<MenuSelectableElement>();
		if (componentInChildren != null)
		{
			MenuManager.instance.lastHoverMenuID = componentInChildren.menuID;
		}
		StartCoroutine(GetRegions());
	}

	private IEnumerator GetRegions()
	{
		PhotonNetwork.Disconnect();
		while (PhotonNetwork.NetworkingClient.State != ClientState.Disconnected && PhotonNetwork.NetworkingClient.State != ClientState.PeerCreated)
		{
			yield return null;
		}
		DataDirector.instance.PhotonSetVersion();
		DataDirector.instance.PhotonSetAppId();
		DataDirector.instance.PhotonLogAppIds();
		PlatformManager.instance.SetPhotonAuthTicket();
		PhotonNetwork.PhotonServerSettings.AppSettings.FixedRegion = "";
		ServerSettings.ResetBestRegionCodeInPreferences();
		PhotonNetwork.ConnectUsingSettings();
		while (!connectedToMaster)
		{
			yield return null;
		}
		loadingGraphics.SetDone();
		yield return new WaitForSecondsRealtime(0.3f);
		Vector3 _position = transformStartPosition.position;
		GameObject obj = Object.Instantiate(regionPrefab, _position, Quaternion.identity, transformStartPosition.parent);
		MenuElementRegion component = obj.GetComponent<MenuElementRegion>();
		component.textName.text = localizedPickBestRegion?.GetLocalizedString() ?? "Pick Best Region";
		component.textName.isRightToLeftText = (bool)localizedPickBestRegion && localizedPickBestRegion.IsRightToLeft();
		component.textName.alignment = (component.textName.isRightToLeftText ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft);
		component.textName.color = Color.white;
		component.textPing.text = "";
		component.parentPage = this;
		component.regionCode = "";
		MenuSelectableElement component2 = obj.GetComponent<MenuSelectableElement>();
		if (component2 != null)
		{
			MenuManager.instance.lastHoverMenuID = component2.menuID;
		}
		float _pitch = 0f;
		Region[] array = PhotonNetwork.NetworkingClient.RegionHandler.EnabledRegions.ToArray();
		foreach (Region region in array)
		{
			_position = new Vector3(_position.x, _position.y - 32f, _position.z);
			string code = region.Code;
			LocalizedAsset localizedAsset = null;
			switch (code)
			{
			case "asia":
				localizedAsset = localizedRegionAsia;
				break;
			case "au":
				localizedAsset = localizedRegionAU;
				break;
			case "cae":
				localizedAsset = localizedRegionCAE;
				break;
			case "cn":
				localizedAsset = localizedRegionCN;
				break;
			case "eu":
				localizedAsset = localizedRegionEU;
				break;
			case "hk":
				localizedAsset = localizedRegionHK;
				break;
			case "in":
				localizedAsset = localizedRegionIN;
				break;
			case "jp":
				localizedAsset = localizedRegionJP;
				break;
			case "za":
				localizedAsset = localizedRegionZA;
				break;
			case "sa":
				localizedAsset = localizedRegionSA;
				break;
			case "kr":
				localizedAsset = localizedRegionKR;
				break;
			case "tr":
				localizedAsset = localizedRegionTR;
				break;
			case "uae":
				localizedAsset = localizedRegionUAE;
				break;
			case "us":
				localizedAsset = localizedRegionUS;
				break;
			case "usw":
				localizedAsset = localizedRegionUSW;
				break;
			case "ussc":
				localizedAsset = localizedRegionUSSC;
				break;
			}
			MenuElementRegion component3 = Object.Instantiate(regionPrefab, _position, Quaternion.identity, transformStartPosition.parent).GetComponent<MenuElementRegion>();
			component3.textName.text = localizedAsset?.GetLocalizedString() ?? code;
			component3.textName.isRightToLeftText = (bool)localizedAsset && localizedAsset.IsRightToLeft();
			if (!localizedAsset)
			{
				Debug.LogWarning("Missing localisation for region: " + code);
			}
			if (component3.textName.isRightToLeftText)
			{
				component3.textName.alignment = TextAlignmentOptions.MidlineRight;
				component3.textPing.alignment = TextAlignmentOptions.MidlineLeft;
			}
			else
			{
				component3.textName.alignment = TextAlignmentOptions.MidlineLeft;
				component3.textPing.alignment = TextAlignmentOptions.MidlineRight;
			}
			string ping;
			if (region.Ping > 999 || region.Ping == RegionPinger.PingWhenFailed)
			{
				ping = ">999";
				component3.textPing.color = new Color(0.8f, 0.2f, 0.2f);
			}
			else
			{
				if (region.Ping < 50)
				{
					component3.textPing.color = new Color(0.2f, 0.8f, 0.2f);
				}
				else if (region.Ping < 100)
				{
					component3.textPing.color = new Color(0.8f, 0.8f, 0.2f);
				}
				else
				{
					component3.textPing.color = new Color(0.8f, 0.4f, 0.2f);
				}
				ping = region.Ping.ToString();
			}
			component3.textPing.text = localizedPingText.GetLocalizedString(new object[1]
			{
				new { ping }
			});
			component3.parentPage = this;
			component3.regionCode = region.Code;
			float pitch = MenuManager.instance.soundPageIntro.Pitch;
			MenuManager.instance.soundPageIntro.Pitch = 1f + _pitch;
			MenuManager.instance.soundPageIntro.Play(Vector3.zero, 0.75f);
			MenuManager.instance.soundPageIntro.Pitch = pitch;
			_pitch += 0.1f;
			yield return new WaitForSecondsRealtime(0.15f);
		}
		PhotonNetwork.Disconnect();
		menuScrollBox.RecalculateScrollHeight();
		menuScrollBox.enabled = true;
		while (scrollCanvasGroup.alpha < 0.99f)
		{
			scrollCanvasGroup.alpha += Time.deltaTime * 5f;
			yield return null;
		}
		scrollCanvasGroup.alpha = 1f;
	}

	public override void OnConnectedToMaster()
	{
		connectedToMaster = true;
	}

	private void Update()
	{
		if (SemiFunc.InputDown(InputKey.Back) && MenuManager.instance.currentMenuPageIndex == MenuPageIndex.Regions)
		{
			ExitPage();
		}
	}

	public void ExitPage()
	{
		MenuManager.instance.PageCloseAll();
		MenuPage menuPage = MenuManager.instance.PageOpen(MenuPageIndex.Main);
		MenuManager.instance.PageSelectButtonByEvent(menuPage, (type == Type.HostGame) ? "ButtonEventHostGame" : "ButtonEventPlayRandom");
	}

	public void PickRegion(string _region)
	{
		DataDirector.instance.networkRegion = _region;
		if (type == Type.HostGame)
		{
			SemiFunc.MainMenuSetMultiplayer();
			MenuManager.instance.PageCloseAll();
			MenuManager.instance.PageOpen(MenuPageIndex.Saves);
		}
		else
		{
			MenuManager.instance.PageCloseAll();
			MenuManager.instance.PageOpen(MenuPageIndex.PublicGameChoice);
		}
	}

	private void OnDestroy()
	{
		PhotonNetwork.Disconnect();
	}
}
