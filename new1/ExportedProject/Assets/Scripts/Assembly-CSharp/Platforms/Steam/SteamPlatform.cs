using System;
using System.Text;
using Steamworks;
using UnityEngine;
using UnityEngine.CrashReportHandler;

namespace Platforms.Steam
{
	public class SteamPlatform : PlatformBase
	{
		internal AuthTicket steamAuthTicket;

		private bool textInputModalOpen;

		private Action<string> textInputSubmitted;

		public void Initialise()
		{
			try
			{
				SteamClient.Init(3241660u);
			}
			catch (Exception ex)
			{
				Debug.LogError("Steamworks failed to initialize. Error: " + ex);
			}
			if (SteamClient.IsValid)
			{
				SteamUtils.OnGamepadTextInputDismissed += GamepadTextInputDismissed;
				Debug.Log("Steam - App ID: " + SteamClient.AppId.ToString());
				string platformUserId = GetPlatformUserId();
				Debug.Log("Steam - User ID: " + platformUserId);
				CrashReportHandler.SetUserMetadata("steam.app_branch", GetGameBranch() ?? "public");
				CrashReportHandler.SetUserMetadata("steam.app_id", GetGameAppId());
			}
		}

		public bool IsInitialised()
		{
			return SteamClient.IsValid;
		}

		public string GetPlatformUserId()
		{
			return SteamClient.SteamId.ToString();
		}

		public string GetGameAppId()
		{
			return SteamClient.AppId.ToString();
		}

		public string GetGameBranch()
		{
			return SteamApps.CurrentBetaName;
		}

		public string GetUsername()
		{
			return SteamClient.Name;
		}

		public string GetAuthTicket()
		{
			CancelAuthTicket();
			Debug.Log("Getting Steam Auth Ticket...");
			if (!IsInitialised())
			{
				return string.Empty;
			}
			steamAuthTicket = SteamUser.GetAuthSessionTicket(SteamClient.SteamId);
			return ParseSteamAuthTicket(steamAuthTicket);
		}

		public void CancelAuthTicket()
		{
			if (steamAuthTicket != null)
			{
				Debug.Log("Cancelling Steam Auth Ticket...");
				steamAuthTicket.Cancel();
				steamAuthTicket = null;
			}
		}

		private string ParseSteamAuthTicket(AuthTicket ticket)
		{
			StringBuilder stringBuilder = new StringBuilder();
			if (ticket == null)
			{
				return stringBuilder.ToString();
			}
			for (int i = 0; i < ticket.Data.Length; i++)
			{
				stringBuilder.AppendFormat("{0:x2}", ticket.Data[i]);
			}
			return stringBuilder.ToString();
		}

		public void OpenPlayerProfile(string otherPlayerId)
		{
			if (ulong.TryParse(otherPlayerId, out var result))
			{
				SteamId steamId = new SteamId
				{
					Value = result
				};
				if ((bool)SteamLobbyManager.instance)
				{
					SteamLobbyManager.instance.OpenSteamUserOverlay(steamId);
				}
				else
				{
					SteamFriends.OpenUserOverlay(steamId, "steamid");
				}
			}
			else
			{
				Debug.LogError("SteamLobbyManager::OpenPlayerProfile - Failed to parse user id [" + otherPlayerId + "], skipping");
			}
		}

		public bool UnlockAchievement(string achievementId)
		{
			return SteamUserStats.IndicateAchievementProgress(achievementId, 1, 1);
		}

		public bool ShowTextInput(TextInputRequest request, Action<string> onSubmitted)
		{
			if (!IsInitialised())
			{
				return false;
			}
			CloseTextInput();
			if (SteamFloatingKeyboard.Show(SteamFloatingKeyboard.Mode.SingleLine, request.screenRect))
			{
				return true;
			}
			textInputModalOpen = SteamUtils.ShowGamepadTextInput(request.password ? GamepadTextInputMode.Password : GamepadTextInputMode.Normal, GamepadTextInputLineMode.SingleLine, request.description ?? "", request.maxLength, request.text ?? "");
			if (textInputModalOpen)
			{
				textInputSubmitted = onSubmitted;
			}
			return textInputModalOpen;
		}

		public TextInputMode GetTextInputMode()
		{
			if (SteamFloatingKeyboard.IsOpen)
			{
				return TextInputMode.Inline;
			}
			if (!textInputModalOpen)
			{
				return TextInputMode.Closed;
			}
			return TextInputMode.Modal;
		}

		public void CloseTextInput()
		{
			if (SteamFloatingKeyboard.IsOpen)
			{
				SteamFloatingKeyboard.Dismiss();
			}
			textInputSubmitted = null;
		}

		private void GamepadTextInputDismissed(bool _submitted)
		{
			if (textInputModalOpen)
			{
				textInputModalOpen = false;
				Action<string> action = textInputSubmitted;
				textInputSubmitted = null;
				if (_submitted)
				{
					action?.Invoke(SteamUtils.GetEnteredGamepadText() ?? "");
				}
			}
		}

		public void OnDestroy()
		{
			SteamUtils.OnGamepadTextInputDismissed -= GamepadTextInputDismissed;
			CancelAuthTicket();
			SteamClient.Shutdown();
		}
	}
}
