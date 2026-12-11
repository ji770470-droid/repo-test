using Photon.Realtime;
using UnityEngine;

public class MenuSliderPlayerMicGain : MonoBehaviour
{
	internal MenuSlider menuSlider;

	internal PlayerAvatar playerAvatar;

	internal Player playerPhoton;

	private float currentValue;

	private bool fetched;

	private bool kickButtonFetched;

	private void Start()
	{
		menuSlider = GetComponent<MenuSlider>();
		SetSlider(0.5f);
	}

	private void Update()
	{
		if (!SemiFunc.IsMultiplayer())
		{
			return;
		}
		if (!playerAvatar && playerPhoton != null)
		{
			playerAvatar = SemiFunc.PlayerAvatarGetFromPhotonPlayer(playerPhoton);
		}
		if (!kickButtonFetched && ((bool)playerAvatar || playerPhoton != null))
		{
			MenuButtonKick componentInChildren = GetComponentInChildren<MenuButtonKick>();
			if ((bool)componentInChildren)
			{
				componentInChildren.Setup(playerAvatar, playerPhoton);
			}
			kickButtonFetched = true;
		}
		PlayerVoiceChat playerVoiceChat = (playerAvatar ? playerAvatar.voiceChat : SemiFunc.PlayerVoiceChatGetFromPhotonPlayer(playerPhoton));
		if (!playerVoiceChat)
		{
			SetSlider(0.5f);
			return;
		}
		if ((currentValue != (float)menuSlider.currentValue || !fetched) && (bool)playerVoiceChat)
		{
			string value = (playerAvatar ? playerAvatar.steamID : playerPhoton.UserId);
			bool flag = !string.IsNullOrEmpty(value);
			if (!fetched & flag)
			{
				playerVoiceChat.voiceGain = GameManager.instance.PlayerMicrophoneSettingGet(value);
				SetSlider(playerVoiceChat.voiceGain);
				fetched = true;
			}
			currentValue = menuSlider.currentValue;
			playerVoiceChat.voiceGain = currentValue / 200f;
			if (flag)
			{
				GameManager.instance.PlayerMicrophoneSettingSet(value, playerVoiceChat.voiceGain);
			}
		}
		menuSlider.ExtraBarSet(playerVoiceChat.clipLoudnessNoTTS * 5f);
	}

	private void SetSlider(float _value)
	{
		menuSlider.settingsValue = _value;
		menuSlider.currentValue = (int)(_value * 200f);
		menuSlider.SetBar(menuSlider.settingsValue);
		menuSlider.SetBarScaleInstant();
		currentValue = menuSlider.currentValue;
	}

	public void SliderNameSet(string name)
	{
		menuSlider = GetComponent<MenuSlider>();
		menuSlider.elementName = name;
		menuSlider.elementNameText.text = name;
	}
}
