using System.Collections.Generic;
using UnityEngine;

public class WorldSpaceUIParent : MonoBehaviour
{
	public static WorldSpaceUIParent instance;

	internal CanvasGroup canvasGroup;

	[Space]
	public GameObject valueLostPrefab;

	public GameObject TTSPrefab;

	public GameObject playerNamePrefab;

	internal List<WorldSpaceUIValueLost> valueLostList = new List<WorldSpaceUIValueLost>();

	private float hideTimer;

	internal float hideAlpha = 1f;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
		canvasGroup = GetComponent<CanvasGroup>();
	}

	private void Update()
	{
		float num = 1f;
		if (hideTimer > 0f)
		{
			num = 0f;
			hideTimer -= Time.deltaTime;
		}
		hideAlpha = Mathf.Lerp(hideAlpha, num, Time.deltaTime * 20f);
		canvasGroup.alpha = hideAlpha;
	}

	public void ValueLostCreate(Vector3 _worldPosition, int _value)
	{
		ValueLostCreate(_worldPosition, _value, WorldSpaceUIValueLost.Style.Loss);
	}

	public void ValueLostCreate(Vector3 _worldPosition, int _value, WorldSpaceUIValueLost.Style _style)
	{
		ValueLostCreate(_worldPosition, _value, _style, 1f);
	}

	public void ValueLostCreate(Vector3 _worldPosition, int _value, WorldSpaceUIValueLost.Style _style, float _scaleMultiplier)
	{
		if ((bool)PlayerController.instance && PlayerController.instance.isActiveAndEnabled && Vector3.Distance(_worldPosition, PlayerController.instance.transform.position) > 10f)
		{
			return;
		}
		foreach (WorldSpaceUIValueLost valueLost in valueLostList)
		{
			if (_style != WorldSpaceUIValueLost.Style.ValueSet && _style != WorldSpaceUIValueLost.Style.Gain && valueLost.style == _style && Mathf.Approximately(valueLost.scaleMultiplier, _scaleMultiplier) && Vector3.Distance(valueLost.worldPosition, _worldPosition) < 1f && valueLost.timer > 0f)
			{
				valueLost.timer = 0f;
				_value += valueLost.value;
			}
		}
		WorldSpaceUIValueLost component = Object.Instantiate(valueLostPrefab, base.transform.position, base.transform.rotation, base.transform).GetComponent<WorldSpaceUIValueLost>();
		component.worldPosition = _worldPosition;
		component.value = _value;
		component.style = _style;
		component.scaleMultiplier = _scaleMultiplier;
		valueLostList.Add(component);
	}

	public void Hide()
	{
		hideTimer = 0.1f;
	}

	public void TTS(PlayerAvatar _player, string _text, float _time)
	{
		if (GameDirector.instance.currentState == GameDirector.gameState.Main && (bool)_player && (!_player.isDisabled || ((bool)_player.playerDeathHead && _player.playerDeathHead.spectated)) && !_player.isLocal)
		{
			WorldSpaceUITTS component = Object.Instantiate(TTSPrefab, base.transform.position, base.transform.rotation, base.transform).GetComponent<WorldSpaceUITTS>();
			component.text.text = _text;
			component.playerAvatar = _player;
			Transform tTSTransform = _player.playerAvatarVisuals.TTSTransform;
			if (_player.isDisabled)
			{
				tTSTransform = _player.voiceChat.transform;
				component.offsetPosition = Vector3.down * 0.3f;
			}
			else if (_player.overrideTTSPositionTimer > 0f)
			{
				tTSTransform = _player.voiceChat.transform;
				component.offsetPosition = Vector3.down * 0.3f;
			}
			component.followTransform = tTSTransform;
			component.worldPosition = component.followTransform.position + component.offsetPosition;
			component.followPosition = component.worldPosition;
			component.wordTime = _time;
			component.ttsVoice = _player.voiceChat.ttsVoice;
		}
	}

	public WorldSpaceUITTS WorldText(SemiWorldText _source, string _text, float _duration)
	{
		if (!base.isActiveAndEnabled)
		{
			return null;
		}
		WorldSpaceUITTS component = Object.Instantiate(TTSPrefab, base.transform.position, base.transform.rotation, base.transform).GetComponent<WorldSpaceUITTS>();
		RectTransform rectTransform = component.text.rectTransform;
		rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, rectTransform.rect.width * Mathf.Clamp(_source.widthMultiplier, 1f, 5f));
		component.text.text = _text;
		component.source = WorldSpaceUITTS.Source.WorldText;
		component.worldText = _source;
		component.displayTimer = _duration;
		component.followTransform = _source.transform;
		component.worldPosition = _source.transform.position;
		component.followPosition = component.worldPosition;
		return component;
	}

	public void PlayerName(PlayerAvatar _player)
	{
		if (!_player.isLocal && !SemiFunc.MenuLevel())
		{
			WorldSpaceUIPlayerName component = Object.Instantiate(playerNamePrefab, base.transform.position, base.transform.rotation, base.transform).GetComponent<WorldSpaceUIPlayerName>();
			component.playerAvatar = _player;
			component.text.text = _player.playerName;
			_player.worldSpaceUIPlayerName = component;
		}
	}
}
