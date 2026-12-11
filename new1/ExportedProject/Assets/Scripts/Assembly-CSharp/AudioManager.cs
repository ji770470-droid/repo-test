using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Audio;

public class AudioManager : MonoBehaviour
{
	public enum AudioType
	{
		Default = 0,
		HighFalloff = 1,
		Footstep = 2,
		MaterialImpact = 3,
		Cutscene = 4,
		AmbienceBreaker = 5,
		LowFalloff = 6,
		Global = 7,
		HigherFalloff = 8,
		Attack = 9,
		Persistent = 10
	}

	public enum SoundSnapshot
	{
		Off = 0,
		On = 1,
		Spectate = 2,
		CutsceneOnly = 3
	}

	public static AudioManager instance;

	public Transform SoundsParent;

	public Transform MusicParent;

	[Space]
	public AudioMixer MasterMixer;

	public AudioMixerGroup PersistentSoundGroup;

	public AudioMixerGroup SoundMasterGroup;

	public AudioMixerGroup MusicMasterGroup;

	public AudioMixerGroup MicrophoneSoundGroup;

	public AudioMixerGroup MicrophoneSpectateGroup;

	public AudioMixerGroup TTSSoundGroup;

	public AudioMixerGroup TTSSpectateGroup;

	public AnimationCurve VolumeCurve;

	[Space]
	public AudioListenerFollow AudioListener;

	[Space]
	public float lowpassValueMin = 1000f;

	public float lowpassValueMax = 22000f;

	public GameObject AudioDefault;

	public GameObject AudioHighFalloff;

	public GameObject AudioFootstep;

	public GameObject AudioMaterialImpact;

	public GameObject AudioCutscene;

	public GameObject AudioAmbienceBreaker;

	public GameObject AudioMaterialSlidingLoop;

	public GameObject AudioLowFalloff;

	public GameObject AudioGlobal;

	public GameObject AudioHigherFalloff;

	public GameObject AudioAttack;

	public GameObject AudioPersistent;

	public AudioMixerSnapshot volumeOff;

	public AudioMixerSnapshot volumeOn;

	public AudioMixerSnapshot volumeSpectate;

	public AudioMixerSnapshot volumeCutsceneOnly;

	public List<LevelAmbience> levelAmbiences;

	private SoundSnapshot currentSnapshot;

	internal List<AudioLoopDistance> audioLoopDistances = new List<AudioLoopDistance>();

	internal float overrideLowPassActiveTimer;

	internal float overrideLowPassAmount;

	private int overrideLowPassRequestFrame = -1;

	internal bool pushToTalk;

	public List<AudioLowPassLogic> lowPassComponents = new List<AudioLowPassLogic>();

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
		lowPassComponents = Object.FindObjectsByType<AudioLowPassLogic>(FindObjectsSortMode.None).ToList();
	}

	private void Start()
	{
		UpdateAll();
	}

	private void Update()
	{
		MasterMixer.SetFloat("Volume", Mathf.Lerp(-80f, 0f, VolumeCurve.Evaluate((float)DataDirector.instance.SettingValueFetch(DataDirector.Setting.MasterVolume) * 0.01f)));
		MusicMasterGroup.audioMixer.SetFloat("MusicVolume", Mathf.Lerp(-80f, 0f, VolumeCurve.Evaluate((float)DataDirector.instance.SettingValueFetch(DataDirector.Setting.MusicVolume) * 0.01f)));
		float value = Mathf.Lerp(-80f, 0f, VolumeCurve.Evaluate((float)DataDirector.instance.SettingValueFetch(DataDirector.Setting.SfxVolume) * 0.01f));
		SoundMasterGroup.audioMixer.SetFloat("SoundVolume", value);
		PersistentSoundGroup.audioMixer.SetFloat("PersistentVolume", value);
		float value2 = Mathf.Lerp(-80f, 0f, VolumeCurve.Evaluate((float)DataDirector.instance.SettingValueFetch(DataDirector.Setting.ProximityVoice) * 0.01f));
		MicrophoneSoundGroup.audioMixer.SetFloat("MicrophoneVolume", value2);
		MicrophoneSpectateGroup.audioMixer.SetFloat("MicrophoneVolume", value2);
		float value3 = Mathf.Lerp(-80f, 0f, VolumeCurve.Evaluate((float)DataDirector.instance.SettingValueFetch(DataDirector.Setting.TextToSpeechVolume) * 0.01f));
		TTSSoundGroup.audioMixer.SetFloat("TTSVolume", value3);
		TTSSpectateGroup.audioMixer.SetFloat("TTSVolume", value3);
		int count = lowPassComponents.Count;
		for (int i = 0; i < count; i++)
		{
			if ((bool)lowPassComponents[i])
			{
				lowPassComponents[i].UpdateMe();
			}
		}
		OverrideLowPassActiveTick();
	}

	public void OverrideLowPassActive(float _time = 0.1f)
	{
		OverrideLowPassAmount(1f, _time);
	}

	public void OverrideLowPassAmount(float _amount, float _time = 0.1f)
	{
		_amount = Mathf.Clamp01(_amount);
		if (!(_amount <= 0f))
		{
			if (overrideLowPassRequestFrame == Time.frameCount)
			{
				overrideLowPassAmount = Mathf.Max(overrideLowPassAmount, _amount);
				overrideLowPassActiveTimer = Mathf.Max(overrideLowPassActiveTimer, _time);
			}
			else
			{
				overrideLowPassRequestFrame = Time.frameCount;
				overrideLowPassAmount = _amount;
				overrideLowPassActiveTimer = _time;
			}
		}
	}

	private void OverrideLowPassActiveTick()
	{
		if (overrideLowPassActiveTimer <= 0f)
		{
			overrideLowPassAmount = 0f;
		}
		if (overrideLowPassActiveTimer > 0f)
		{
			overrideLowPassActiveTimer -= Time.deltaTime;
		}
	}

	public void UpdateAll()
	{
		UpdatePushToTalk();
	}

	public void SetSoundSnapshot(SoundSnapshot _snapShot, float _transitionTime)
	{
		if (_snapShot != currentSnapshot)
		{
			currentSnapshot = _snapShot;
			switch (_snapShot)
			{
			case SoundSnapshot.Off:
				volumeOff.TransitionTo(_transitionTime);
				break;
			case SoundSnapshot.On:
				volumeOn.TransitionTo(_transitionTime);
				break;
			case SoundSnapshot.Spectate:
				volumeSpectate.TransitionTo(_transitionTime);
				break;
			case SoundSnapshot.CutsceneOnly:
				volumeCutsceneOnly.TransitionTo(_transitionTime);
				break;
			}
		}
	}

	public void RestartAudioLoopDistances()
	{
		foreach (AudioLoopDistance audioLoopDistance in audioLoopDistances)
		{
			if (audioLoopDistance.isActiveAndEnabled)
			{
				audioLoopDistance.Restart();
			}
		}
	}

	public void UpdatePushToTalk()
	{
		if (DataDirector.instance.SettingValueFetch(DataDirector.Setting.PushToTalk) == 1)
		{
			pushToTalk = true;
		}
		else
		{
			pushToTalk = false;
		}
	}
}
