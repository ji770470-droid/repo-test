using System;
using Photon.Pun;
using Photon.Realtime;
using Platforms.Steam;
using UnityEngine;
using UnityEngine.Identifiers;

namespace Platforms
{
	public class PlatformManager : MonoBehaviour
	{
		public enum PlatformType
		{
			Steam = 0
		}

		public static PlatformManager instance;

		private PlatformType activePlatformType;

		private PlatformBase activePlatform;

		[Space]
		[HideInInspector]
		public SemiFunc.DevFlags developerFlags = new SemiFunc.DevFlags();

		internal SemiFunc.User developerUser = SemiFunc.User.None;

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
				Debug.Log("Unity - Installation ID: " + Identifiers.installationId);
				activePlatformType = PlatformType.Steam;
				activePlatform = new SteamPlatform();
				activePlatform.Initialise();
				SetupDeveloperMode();
			}
			else
			{
				UnityEngine.Object.Destroy(base.gameObject);
			}
		}

		public bool IsInitialised()
		{
			return activePlatform.IsInitialised();
		}

		public void SetPhotonAuthTicket()
		{
			if (activePlatform.IsInitialised())
			{
				PhotonNetwork.AuthValues = new AuthenticationValues();
				if (!GameManager.instance || !GameManager.instance.localTest)
				{
					PhotonNetwork.AuthValues.UserId = activePlatform.GetPlatformUserId();
					PhotonNetwork.AuthValues.AuthType = CustomAuthenticationType.Steam;
					string authTicket = activePlatform.GetAuthTicket();
					PhotonNetwork.AuthValues.AddAuthParameter("ticket", authTicket);
				}
			}
		}

		public void CancelAuthTicket()
		{
			activePlatform.CancelAuthTicket();
		}

		public void OpenPlayerProfile(PlayerAvatar _playerAvatar)
		{
			foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
			{
				if (item == _playerAvatar)
				{
					string otherPlayerId = ((!GameManager.Multiplayer() || !GameManager.instance.localTest) ? item.steamID : item.steamID.Substring(0, item.steamID.Length - 1));
					activePlatform.OpenPlayerProfile(otherPlayerId);
					break;
				}
			}
		}

		public void OpenPlayerProfile(string otherUserId)
		{
			activePlatform.OpenPlayerProfile(otherUserId);
		}

		public bool UnlockAchievement(string achievementId)
		{
			return activePlatform.UnlockAchievement(achievementId);
		}

		public bool ShowTextInput(TextInputRequest request, Action<string> onSubmitted)
		{
			if (activePlatform != null)
			{
				return activePlatform.ShowTextInput(request, onSubmitted);
			}
			return false;
		}

		public TextInputMode GetTextInputMode()
		{
			return activePlatform?.GetTextInputMode() ?? TextInputMode.Closed;
		}

		public void CloseTextInput()
		{
			activePlatform?.CloseTextInput();
		}

		public string GetPlatformUserId()
		{
			return activePlatform.GetPlatformUserId();
		}

		public PlatformType GetPlatformType()
		{
			return activePlatformType;
		}

		public string GetGameAppId()
		{
			return activePlatform.GetGameAppId();
		}

		public string GetGameBranch()
		{
			return activePlatform.GetGameBranch() ?? "public";
		}

		public string GetUsername()
		{
			return activePlatform.GetUsername();
		}

		public bool CanPlayMultiplayer()
		{
			return true;
		}

		public void SetupDeveloperMode()
		{
		}

		private void OnDestroy()
		{
			activePlatform?.OnDestroy();
		}
	}
}
