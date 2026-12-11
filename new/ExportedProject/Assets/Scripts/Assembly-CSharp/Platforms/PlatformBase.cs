using System;

namespace Platforms
{
	public interface PlatformBase
	{
		void Initialise();

		bool IsInitialised();

		string GetAuthTicket();

		void CancelAuthTicket();

		string GetPlatformUserId();

		string GetUsername();

		string GetGameAppId();

		string GetGameBranch();

		void OpenPlayerProfile(string otherPlayerId);

		bool UnlockAchievement(string achievementId);

		bool ShowTextInput(TextInputRequest request, Action<string> onSubmitted);

		TextInputMode GetTextInputMode();

		void CloseTextInput();

		void OnDestroy();
	}
}
