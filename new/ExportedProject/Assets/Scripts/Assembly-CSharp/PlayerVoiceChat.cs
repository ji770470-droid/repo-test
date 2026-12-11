using System;
using System.Collections.Generic;
using System.Diagnostics;
using Photon.Pun;
using Photon.Realtime;
using Photon.Voice;
using Photon.Voice.PUN;
using Photon.Voice.Unity;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Serialization;

[Serializable]
public class PlayerVoiceChat : MonoBehaviour
{
	private sealed class LocalVoicePlaybackProcessor : IProcessor<short>, IDisposable, IProcessor<float>
	{
		private readonly object sync = new object();

		private readonly float[] loudnessSamples = new float[1024];

		private readonly float[] playbackSamples;

		private readonly AudioSyncBuffer<float> playbackBuffer;

		private readonly int samplingRate;

		private readonly int channels;

		private readonly int playbackDelaySamples;

		private int playbackSilentSamples;

		private int loudnessPosition;

		private float loudnessSum;

		private long processedFrameTimestamp;

		private bool captureEnabled = true;

		private bool playbackActive;

		private bool disposed;

		public bool PlaybackEnabled => playbackBuffer != null;

		public float CurrentAvgAmp
		{
			get
			{
				lock (sync)
				{
					if (processedFrameTimestamp == 0L || Stopwatch.GetTimestamp() - processedFrameTimestamp > Stopwatch.Frequency / 4)
					{
						LoudnessClear();
						return 0f;
					}
					return loudnessSum / (float)loudnessSamples.Length;
				}
			}
		}

		public LocalVoicePlaybackProcessor(int _samplingRate, int _channels, int _frameSamples, Photon.Voice.ILogger _logger, bool _playbackEnabled)
		{
			samplingRate = _samplingRate;
			channels = _channels;
			playbackDelaySamples = Mathf.RoundToInt((float)_samplingRate * 0.25f);
			if (_playbackEnabled)
			{
				AudioOutDelayControl.PlayDelayConfig playDelayConfig = AudioOutDelayControl.PlayDelayConfig.Default;
				playDelayConfig.Low = 250;
				playDelayConfig.High = 250;
				playDelayConfig.Max = 1000;
				playDelayConfig.SpeedUpPerc = 5;
				playbackSamples = new float[_frameSamples * _channels];
				playbackBuffer = new AudioSyncBuffer<float>(playDelayConfig, _logger, "local voice", debugInfo: false);
				playbackBuffer.Start(_samplingRate, _channels, _frameSamples);
			}
		}

		public short[] Process(short[] _samples)
		{
			ProcessedFrame(_samples, _active: true);
			return _samples;
		}

		public float[] Process(float[] _samples)
		{
			ProcessedFrame(_samples, _active: true);
			return _samples;
		}

		public void ProcessedFrame(short[] _samples, bool _active)
		{
			lock (sync)
			{
				if (disposed)
				{
					return;
				}
				processedFrameTimestamp = Stopwatch.GetTimestamp();
				bool flag = _active && captureEnabled;
				bool flag2 = playbackSamples != null && playbackSamples.Length == _samples.Length;
				for (int i = 0; i < _samples.Length; i++)
				{
					float num = (flag ? ((float)_samples[i] / 32768f) : 0f);
					float num2 = Mathf.Abs(num);
					if (flag2)
					{
						playbackSamples[i] = num;
					}
					loudnessSum -= loudnessSamples[loudnessPosition];
					loudnessSamples[loudnessPosition] = num2;
					loudnessSum += num2;
					loudnessPosition++;
					if (loudnessPosition >= loudnessSamples.Length)
					{
						loudnessPosition = 0;
					}
				}
				PlaybackUpdate(flag & flag2);
			}
		}

		public void ProcessedFrame(float[] _samples, bool _active)
		{
			lock (sync)
			{
				if (disposed)
				{
					return;
				}
				processedFrameTimestamp = Stopwatch.GetTimestamp();
				bool flag = _active && captureEnabled;
				bool flag2 = playbackSamples != null && playbackSamples.Length == _samples.Length;
				for (int i = 0; i < _samples.Length; i++)
				{
					float num = ((flag && float.IsFinite(_samples[i])) ? Mathf.Clamp(_samples[i], -1f, 1f) : 0f);
					float num2 = Mathf.Abs(num);
					if (flag2)
					{
						playbackSamples[i] = num;
					}
					loudnessSum -= loudnessSamples[loudnessPosition];
					loudnessSamples[loudnessPosition] = num2;
					loudnessSum += num2;
					loudnessPosition++;
					if (loudnessPosition >= loudnessSamples.Length)
					{
						loudnessPosition = 0;
					}
				}
				PlaybackUpdate(flag & flag2);
			}
		}

		private void PlaybackUpdate(bool _active)
		{
			if (playbackBuffer != null)
			{
				if (_active)
				{
					playbackBuffer.Push(playbackSamples);
					playbackActive = true;
				}
				else if (playbackActive)
				{
					playbackBuffer.Flush();
					playbackActive = false;
				}
			}
		}

		public void CaptureEnabledSet(bool _active)
		{
			lock (sync)
			{
				if (disposed || captureEnabled == _active)
				{
					return;
				}
				captureEnabled = _active;
				if (!_active)
				{
					processedFrameTimestamp = 0L;
					LoudnessClear();
					playbackSilentSamples = playbackDelaySamples;
					if (playbackActive)
					{
						playbackBuffer.Flush();
					}
					playbackActive = false;
				}
			}
		}

		public void Read(float[] _samples)
		{
			lock (sync)
			{
				Array.Clear(_samples, 0, _samples.Length);
				if (!disposed && playbackBuffer != null)
				{
					playbackBuffer.Service();
					playbackBuffer.Read(_samples, channels, samplingRate);
					playbackBuffer.Service();
					bool flag = !captureEnabled || processedFrameTimestamp == 0L || Stopwatch.GetTimestamp() - processedFrameTimestamp > Stopwatch.Frequency / 4;
					if (playbackSilentSamples > 0)
					{
						playbackSilentSamples = Mathf.Max(0, playbackSilentSamples - _samples.Length / channels);
						flag = true;
					}
					if (flag)
					{
						Array.Clear(_samples, 0, _samples.Length);
					}
				}
			}
		}

		private void LoudnessClear()
		{
			Array.Clear(loudnessSamples, 0, loudnessSamples.Length);
			loudnessPosition = 0;
			loudnessSum = 0f;
		}

		public void Dispose()
		{
			lock (sync)
			{
				if (!disposed)
				{
					disposed = true;
					captureEnabled = false;
					playbackActive = false;
					processedFrameTimestamp = 0L;
					LoudnessClear();
					if (playbackBuffer != null)
					{
						playbackBuffer.Stop();
					}
				}
			}
		}
	}

	public GameObject TTSprefab;

	public static PlayerVoiceChat instance;

	[FormerlySerializedAs("textToSpeech")]
	public TTSVoice ttsVoice;

	public AudioClip debugClip;

	internal bool debug;

	private float debugTalkingTimer;

	private float debugTalkingCooldown;

	internal bool inLobbyMixer;

	internal bool inLobbyMixerTTS;

	internal bool distortedOverrideActive;

	internal bool isTalking;

	private bool isTalkingPrevious;

	private float isTalkingTimer;

	internal float isTalkingStartTime;

	internal float voiceGain = 0.5f;

	private float voiceDistortionOvertimeTimer;

	internal PhotonView photonView;

	internal PlayerAvatar playerAvatar;

	internal AudioSource audioSource;

	private Recorder recorder;

	private Speaker speaker;

	[Space]
	public AudioMixerGroup mixerMicrophoneSound;

	public AudioMixerGroup mixerMicrophoneSoundDistorted;

	public AudioMixerGroup mixerMicrophoneSpectate;

	public AudioMixerGroup mixerTTSSound;

	public AudioMixerGroup mixerTTSSpectate;

	[Space]
	public AudioMixerSnapshot volumeOff;

	public AudioMixerSnapshot volumeOn;

	[Space]
	public AudioLowPassLogic lowPassLogic;

	public AudioLowPassLogic lowPassLogicTTS;

	private float SpatialDisableTimer;

	private int sampleDataLength = 1024;

	internal float clipLoudnessNoTTS;

	internal float clipLoudnessTTS;

	internal float clipLoudness;

	internal int clipLoudnessCrawlingCounter;

	private float[] clipSampleData;

	private float clipCheckTimer;

	private string currentDeviceName;

	private IAudioDesc microphoneSource;

	private int microphonePositionPrevious = -1;

	private float microphoneRecoveryTimer;

	private float investigateTimer;

	public AudioSource ttsAudioSource;

	private float[] ttsAudioSpectrum = new float[1024];

	internal bool TTSinstantiated;

	private float TTSPitchChangeTimer;

	private float TTSPitchChangeTarget;

	private float TTSPitchChange;

	private float TTSPitchChangeSpeed;

	private int microphoneVolumeSetting = -1;

	private int microphoneVolumeSettingPrevious = -1;

	internal float microphoneVolumeMultiplier = 1f;

	private float pitchMultiplier = 1f;

	private float overridePitchTimer;

	private float overridePitchMultiplierTarget = 1f;

	private float overridePitchOscillation;

	private float overridePitchOscillationSpeed;

	private float overridePitchSpeedIn;

	private float overridePitchSpeedOut;

	private float overridePitchLerp;

	private float overridePitchTime;

	private bool overridePitchIsActive;

	private float currentBoost;

	private float overrideAddToClipLoudnessTimer;

	private float overrideAddToClipLoudness;

	internal bool microphoneEnabled;

	private float overrideMuteTimer;

	internal bool toggleMute;

	internal float overridePositionTimer;

	internal Vector3 overridePosition;

	internal float overrideVolumeStutterTimer;

	private float overrideVolumeStutterCurrent;

	private float overrideVolumeStutterTarget;

	private float overrideVolumeStutterTargetTimer;

	internal float overrideNoTalkAnimationTimer;

	private bool overrideHearSelf;

	private float overrideHearSelfStartDelay;

	private float overrideHearSelfTimer;

	private LocalVoice localVoice;

	private bool localVoiceDebugEchoMode;

	private LocalVoicePlaybackProcessor localVoicePlaybackProcessor;

	private AudioClip localVoicePlaybackClip;

	private WebRtcAudioDsp webRtcAudioDsp;

	private bool localVoicePlaybackProcessorAdded;

	private float overrideVolumeMuteTimer;

	private const float voiceTargetInterval = 0.2f;

	private readonly HashSet<int> voiceTargetPunActors = new HashSet<int>();

	private readonly HashSet<int> voiceTargetDesiredPunActors = new HashSet<int>();

	private readonly HashSet<int> voiceTargetKnownPunActors = new HashSet<int>();

	private readonly Dictionary<int, float> voiceTargetSustainTimers = new Dictionary<int, float>();

	private float voiceTargetTimer;

	private float voiceTargetOverrideTimer;

	private int voiceActorMappingRevision = -1;

	private int voiceTargetPunPlayerCount = -1;

	private int voiceTargetPunMasterActorNumber = -1;

	private float voiceTargetAudioSourceSpatialBlend;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		photonView = GetComponent<PhotonView>();
		recorder = GetComponent<Recorder>();
		audioSource = GetComponent<AudioSource>();
		speaker = GetComponent<Speaker>();
		voiceTargetAudioSourceSpatialBlend = (audioSource ? audioSource.spatialBlend : 0f);
		if (!UnityEngine.Debug.isDebugBuild)
		{
			recorder.DebugEchoMode = false;
		}
		foreach (PlayerVoiceChat voiceChat in RunManager.instance.voiceChats)
		{
			PhotonView component = voiceChat.GetComponent<PhotonView>();
			if (photonView.Owner == component.Owner)
			{
				UnityEngine.Object.Destroy(base.gameObject);
				return;
			}
		}
		RunManager.instance.voiceChats.Add(this);
	}

	private void Start()
	{
		clipSampleData = new float[sampleDataLength];
		if (photonView.IsMine)
		{
			if ((bool)instance)
			{
				UnityEngine.Object.Destroy(base.gameObject);
				return;
			}
			MenuSliderMicrophone.MicrophonePreviewStopAll();
			instance = this;
			audioSource.volume = 0f;
			voiceGain = 0f;
		}
		UnityEngine.Object.DontDestroyOnLoad(base.gameObject);
		ToggleMixer(_lobby: true);
	}

	private void PhotonVoiceCreated(PhotonVoiceCreatedParams _params)
	{
		if (!photonView.IsMine)
		{
			return;
		}
		LocalVoiceAudioShort localVoiceAudioShort = _params.Voice as LocalVoiceAudioShort;
		LocalVoiceAudioFloat localVoiceAudioFloat = _params.Voice as LocalVoiceAudioFloat;
		if (localVoiceAudioShort != null || localVoiceAudioFloat != null)
		{
			LocalVoiceReset();
			localVoice = _params.Voice;
			microphoneSource = _params.AudioDesc;
			MicrophoneRecoveryReset();
			localVoiceDebugEchoMode = recorder.DebugEchoMode;
			int channels = Mathf.Max(1, localVoice.Info.Channels);
			PunVoiceClient existingInstance = PunVoiceClient.ExistingInstance;
			Photon.Voice.ILogger logger2;
			if (!existingInstance)
			{
				Photon.Voice.ILogger logger = new Photon.Voice.Unity.Logger(LogLevel.Warning);
				logger2 = logger;
			}
			else
			{
				logger2 = existingInstance.Logger;
			}
			Photon.Voice.ILogger logger3 = logger2;
			bool flag = false;
			flag = !recorder.DebugEchoMode;
			localVoicePlaybackProcessor = new LocalVoicePlaybackProcessor(localVoice.Info.SamplingRate, channels, localVoice.Info.FrameDurationSamples, logger3, flag);
			webRtcAudioDsp = GetComponent<WebRtcAudioDsp>();
			if (localVoiceAudioShort != null && (bool)webRtcAudioDsp && webRtcAudioDsp.enabled && webRtcAudioDsp.IsSupported)
			{
				webRtcAudioDsp.ProcessedFrameCallbackSet(localVoicePlaybackProcessor.ProcessedFrame);
			}
			else if (localVoiceAudioShort != null)
			{
				localVoiceAudioShort.AddPostProcessor(localVoicePlaybackProcessor);
				localVoicePlaybackProcessorAdded = true;
			}
			else
			{
				localVoiceAudioFloat.AddPostProcessor(localVoicePlaybackProcessor);
				localVoicePlaybackProcessorAdded = true;
			}
			if (localVoicePlaybackProcessor.PlaybackEnabled)
			{
				localVoicePlaybackClip = AudioClip.Create("voice local", localVoice.Info.SamplingRate * 4, channels, localVoice.Info.SamplingRate, stream: true, localVoicePlaybackProcessor.Read);
				audioSource.clip = localVoicePlaybackClip;
				audioSource.loop = true;
				audioSource.Play();
			}
		}
	}

	private void PhotonVoiceRemoved()
	{
		LocalVoiceReset();
	}

	private void LocalVoiceDebugEchoTick()
	{
		if (photonView.IsMine && (bool)recorder && localVoice != null)
		{
			bool debugEchoMode = recorder.DebugEchoMode;
			if (localVoiceDebugEchoMode != debugEchoMode)
			{
				localVoiceDebugEchoMode = debugEchoMode;
				recorder.RestartRecording();
			}
		}
	}

	private void LocalVoiceReset()
	{
		if ((bool)webRtcAudioDsp)
		{
			webRtcAudioDsp.ProcessedFrameCallbackSet(null);
		}
		if (localVoicePlaybackProcessor != null && localVoicePlaybackProcessorAdded)
		{
			if (localVoice is LocalVoiceAudioShort localVoiceAudioShort)
			{
				localVoiceAudioShort.RemoveProcessor(localVoicePlaybackProcessor);
			}
			else if (localVoice is LocalVoiceAudioFloat localVoiceAudioFloat)
			{
				localVoiceAudioFloat.RemoveProcessor(localVoicePlaybackProcessor);
			}
		}
		if (localVoicePlaybackProcessor != null)
		{
			localVoicePlaybackProcessor.Dispose();
		}
		localVoice = null;
		microphoneSource = null;
		MicrophoneRecoveryReset();
		localVoicePlaybackProcessor = null;
		webRtcAudioDsp = null;
		localVoicePlaybackProcessorAdded = false;
		if ((bool)localVoicePlaybackClip)
		{
			if ((bool)audioSource && audioSource.clip == localVoicePlaybackClip)
			{
				audioSource.Stop();
				audioSource.clip = null;
			}
			UnityEngine.Object.Destroy(localVoicePlaybackClip);
			localVoicePlaybackClip = null;
		}
	}

	public void OverrideVoiceDistortion(float _time = 0.1f)
	{
		voiceDistortionOvertimeTimer = _time;
	}

	private void OverrideVoiceDistortionTick()
	{
		if (voiceDistortionOvertimeTimer > 0f)
		{
			voiceDistortionOvertimeTimer -= Time.deltaTime;
			if (audioSource.outputAudioMixerGroup != mixerMicrophoneSoundDistorted)
			{
				ToggleMixer(inLobbyMixer, _distorted: true);
			}
			distortedOverrideActive = true;
		}
		else if (distortedOverrideActive)
		{
			if (audioSource.outputAudioMixerGroup != mixerMicrophoneSound)
			{
				ToggleMixer(inLobbyMixer);
			}
			distortedOverrideActive = false;
		}
	}

	public void OverrideClipLoudnessAnimationValue(float _value)
	{
		overrideAddToClipLoudness = _value;
		overrideAddToClipLoudnessTimer = 0.1f;
	}

	private void OverrideClipLoudnessAnimationValueTick()
	{
		if (overrideAddToClipLoudnessTimer > 0f)
		{
			overrideAddToClipLoudnessTimer -= Time.deltaTime;
		}
		else
		{
			overrideAddToClipLoudness = 0f;
		}
	}

	public static void VoiceTargetPlayersInvalidate()
	{
		if ((bool)instance)
		{
			instance.voiceTargetTimer = 0f;
		}
	}

	private void VoiceTargetsAll(float _time = 0f)
	{
		if (photonView.IsMine && (bool)recorder)
		{
			voiceTargetOverrideTimer = Mathf.Max(voiceTargetOverrideTimer, _time);
			voiceTargetTimer = 0f;
			VoiceTargetPlayersAllResolve(PunVoiceClient.ExistingInstance);
		}
	}

	private void VoiceTargetsFailOpen(bool _preserveTargets = false)
	{
		if (photonView.IsMine && (bool)recorder)
		{
			voiceTargetTimer = 0f;
			VoiceTargetPlayersFailOpen(PunVoiceClient.ExistingInstance);
			if (!_preserveTargets)
			{
				voiceTargetPunActors.Clear();
			}
		}
	}

	private void VoiceTargetPlayersFailOpen(PunVoiceClient _voiceClient)
	{
		if (!_voiceClient || !_voiceClient.VoiceActorTargetsAllResolve(out var _voiceActorNumbers))
		{
			VoiceTargetPlayersSet(null);
		}
		else if (!recorder.TargetPlayersMatch(null))
		{
			VoiceTargetPlayersSet(_voiceActorNumbers);
		}
	}

	private void VoiceTargetPlayersSet(int[] _voiceActorNumbers)
	{
		if (!recorder.TargetPlayersMatch(_voiceActorNumbers))
		{
			recorder.TargetPlayers = _voiceActorNumbers;
		}
	}

	public static ushort VoiceNetworkPingGet()
	{
		PunVoiceClient existingInstance = PunVoiceClient.ExistingInstance;
		if (!existingInstance || existingInstance.Client == null || !existingInstance.Client.InRoom)
		{
			return 0;
		}
		LoadBalancingPeer loadBalancingPeer = existingInstance.Client.LoadBalancingPeer;
		if (loadBalancingPeer == null || loadBalancingPeer.RoundTripTime <= 0 || loadBalancingPeer.RoundTripTimeVariance < 0)
		{
			return 0;
		}
		return (ushort)Mathf.Clamp((float)loadBalancingPeer.RoundTripTime + (float)loadBalancingPeer.RoundTripTimeVariance * 2f, 1f, 65535f);
	}

	private bool VoiceTargetMovementMarginGet(PlayerAvatar _player, out float _margin)
	{
		_margin = 0f;
		if (!SemiFunc.PlayerCameraStateAgeGet(_player, out var _age) || !SemiFunc.PlayerNetworkMovementSpeedGet(_player, out var _speed) || !SemiFunc.PlayerNetworkMovementSpeedGet(playerAvatar, out var _speed2))
		{
			return false;
		}
		ushort num = VoiceNetworkPingGet();
		if (num == 0 || _player.clientVoicePing == 0 || PhotonNetwork.SerializationRate <= 0 || PhotonNetwork.SendRate <= 0)
		{
			return false;
		}
		float num2 = ((float)(int)num + (float)(int)_player.clientVoicePing) * 0.0005f;
		float num3 = 0.2f + Time.unscaledDeltaTime + 1f / (float)PhotonNetwork.SerializationRate + 1f / (float)PhotonNetwork.SendRate;
		_margin = _speed * _age + (_speed + _speed2) * (num2 + num3);
		if (float.IsFinite(_margin))
		{
			return _margin >= 0f;
		}
		return false;
	}

	private void VoiceTargetPlayersTick()
	{
		if (!photonView.IsMine || !recorder)
		{
			return;
		}
		float unscaledDeltaTime = Time.unscaledDeltaTime;
		PunVoiceClient existingInstance = PunVoiceClient.ExistingInstance;
		if ((bool)existingInstance && voiceActorMappingRevision != existingInstance.VoiceActorMappingRevision)
		{
			voiceActorMappingRevision = existingInstance.VoiceActorMappingRevision;
			voiceTargetTimer = 0f;
		}
		int num = 0;
		int num2 = -1;
		if (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null)
		{
			foreach (KeyValuePair<int, Player> player in PhotonNetwork.CurrentRoom.Players)
			{
				Player value = player.Value;
				if (value != null && !value.IsInactive)
				{
					num++;
				}
			}
			if (PhotonNetwork.MasterClient != null && !PhotonNetwork.MasterClient.IsInactive)
			{
				num2 = PhotonNetwork.MasterClient.ActorNumber;
			}
		}
		if (voiceTargetPunPlayerCount != num || voiceTargetPunMasterActorNumber != num2)
		{
			voiceTargetPunPlayerCount = num;
			voiceTargetPunMasterActorNumber = num2;
			voiceTargetTimer = 0f;
		}
		if (!GameDirector.instance || GameDirector.instance.currentState != GameDirector.gameState.Main)
		{
			voiceTargetOverrideTimer = Mathf.Max(voiceTargetOverrideTimer, 0.6f);
		}
		if (inLobbyMixer || voiceTargetOverrideTimer > 0f)
		{
			if (voiceTargetOverrideTimer > 0f)
			{
				voiceTargetOverrideTimer = Mathf.Max(0f, voiceTargetOverrideTimer - unscaledDeltaTime);
			}
			if (voiceTargetTimer > 0f)
			{
				voiceTargetTimer -= unscaledDeltaTime;
				return;
			}
			voiceTargetTimer = 0.5f;
			VoiceTargetPlayersAllResolve(existingInstance);
			return;
		}
		if (SemiFunc.PlayerCameraTransitionActive())
		{
			VoiceTargetsFailOpen(_preserveTargets: true);
			return;
		}
		if (voiceTargetTimer > 0f)
		{
			voiceTargetTimer -= unscaledDeltaTime;
			return;
		}
		voiceTargetTimer = 0.2f;
		if (!playerAvatar || !GameDirector.instance || !PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null || PhotonNetwork.LocalPlayer == null || !VoiceTargetAudioSourceSafe())
		{
			VoiceTargetsFailOpen();
			return;
		}
		HashSet<int> hashSet = voiceTargetDesiredPunActors;
		HashSet<int> hashSet2 = voiceTargetKnownPunActors;
		hashSet.Clear();
		hashSet2.Clear();
		Vector3 position = base.transform.position;
		if (!VoicePositionValid(position))
		{
			VoiceTargetsFailOpen();
			return;
		}
		foreach (PlayerAvatar player2 in GameDirector.instance.PlayerList)
		{
			if (!player2 || player2 == playerAvatar || !player2.photonView || player2.photonView.Owner == null || player2.photonView.Owner.IsInactive)
			{
				continue;
			}
			int ownerActorNr = player2.photonView.OwnerActorNr;
			hashSet2.Add(ownerActorNr);
			if (player2.deadSet || player2.isDisabled || !player2.isActiveAndEnabled)
			{
				hashSet.Add(ownerActorNr);
				voiceTargetSustainTimers[ownerActorNr] = 3f;
				continue;
			}
			bool flag = VoiceTargetMovementMarginGet(player2, out var _margin);
			float num3 = (voiceTargetPunActors.Contains(ownerActorNr) ? 60f : 45f) + _margin;
			float rangeSquared = num3 * num3;
			bool flag2 = VoiceTargetAvatarInView(player2, _margin);
			if (VoicePositionValid(player2.transform.position))
			{
				flag2 |= VoicePositionInRange(position, player2.transform.position, rangeSquared);
			}
			else
			{
				flag = false;
			}
			if ((bool)player2.PlayerVisionTarget && (bool)player2.PlayerVisionTarget.VisionTransform && VoicePositionValid(player2.PlayerVisionTarget.VisionTransform.position))
			{
				flag2 |= VoicePositionInRange(position, player2.PlayerVisionTarget.VisionTransform.position, rangeSquared);
			}
			else
			{
				flag = false;
			}
			if (player2.voiceChatFetched && (bool)player2.voiceChat)
			{
				Vector3 position2 = player2.voiceChat.transform.position;
				if (VoicePositionValid(position2))
				{
					flag2 |= VoicePositionInRange(position, position2, rangeSquared);
				}
				else
				{
					flag = false;
				}
				if (player2.voiceChat.overridePositionTimer > 0f)
				{
					if (VoicePositionValid(player2.voiceChat.overridePosition))
					{
						flag2 |= VoicePositionInRange(position, player2.voiceChat.overridePosition, rangeSquared);
					}
					else
					{
						flag = false;
					}
				}
			}
			else
			{
				flag = false;
			}
			if (SemiFunc.PlayerCameraStateAgeGet(player2, out var _))
			{
				if (VoicePositionValid(player2.clientCameraPosition))
				{
					flag2 |= VoicePositionInRange(position, player2.clientCameraPosition, rangeSquared);
				}
				else
				{
					flag = false;
				}
				if (VoicePositionValid(player2.clientCameraViewPosition))
				{
					flag2 |= VoicePositionInRange(position, player2.clientCameraViewPosition, rangeSquared);
				}
				else
				{
					flag = false;
				}
			}
			else
			{
				flag = false;
			}
			float value2;
			if (!flag | flag2)
			{
				hashSet.Add(ownerActorNr);
				voiceTargetSustainTimers[ownerActorNr] = 3f;
			}
			else if (voiceTargetSustainTimers.TryGetValue(ownerActorNr, out value2) && value2 > 0f)
			{
				hashSet.Add(ownerActorNr);
				voiceTargetSustainTimers[ownerActorNr] = value2 - 0.2f;
			}
		}
		if (PhotonNetwork.MasterClient != null && !PhotonNetwork.MasterClient.IsLocal && !PhotonNetwork.MasterClient.IsInactive)
		{
			int actorNumber = PhotonNetwork.MasterClient.ActorNumber;
			hashSet.Add(actorNumber);
			voiceTargetSustainTimers[actorNumber] = 3f;
		}
		foreach (KeyValuePair<int, Player> player3 in PhotonNetwork.CurrentRoom.Players)
		{
			Player value3 = player3.Value;
			if (value3 != null && !value3.IsInactive && !value3.IsLocal && !hashSet2.Contains(value3.ActorNumber))
			{
				VoiceTargetsFailOpen();
				return;
			}
		}
		foreach (KeyValuePair<int, float> voiceTargetSustainTimer in voiceTargetSustainTimers)
		{
			if (!hashSet2.Contains(voiceTargetSustainTimer.Key))
			{
				voiceTargetPunActors.Add(voiceTargetSustainTimer.Key);
			}
		}
		foreach (int voiceTargetPunActor in voiceTargetPunActors)
		{
			if (!hashSet2.Contains(voiceTargetPunActor))
			{
				voiceTargetSustainTimers.Remove(voiceTargetPunActor);
			}
		}
		voiceTargetPunActors.Clear();
		foreach (int item in hashSet)
		{
			voiceTargetPunActors.Add(item);
		}
		VoiceTargetPlayersResolve(existingInstance);
	}

	private bool VoiceTargetAvatarInView(PlayerAvatar _player, float _movementMargin)
	{
		if (!SemiFunc.PlayerCameraStateAgeGet(_player, out var _) || !VoicePositionValid(_player.clientCameraViewPosition) || !float.IsFinite(_player.clientCameraVisibilityDistance) || _player.clientCameraVisibilityDistance <= 0f || !float.IsFinite(_movementMargin) || _movementMargin < 0f)
		{
			return true;
		}
		PlayerAvatarVisuals playerAvatarVisuals = playerAvatar.playerAvatarVisuals;
		if (!playerAvatarVisuals || !playerAvatarVisuals.attachPointJawTop)
		{
			return true;
		}
		Vector3 position = playerAvatar.transform.position;
		Vector3 position2 = playerAvatarVisuals.attachPointJawTop.position;
		Vector3 position3 = base.transform.position;
		if (!VoicePositionValid(position) || !VoicePositionValid(position2) || !VoicePositionValid(position3))
		{
			return true;
		}
		float num = _player.clientCameraVisibilityDistance + 3f + _movementMargin;
		float num2 = num * num;
		if (!float.IsFinite(num2))
		{
			return true;
		}
		if (!VoicePositionInRange(position, _player.clientCameraViewPosition, num2) && !VoicePositionInRange(position2, _player.clientCameraViewPosition, num2))
		{
			return VoicePositionInRange(position3, _player.clientCameraViewPosition, num2);
		}
		return true;
	}

	private bool VoiceTargetAudioSourceSafe()
	{
		if (!audioSource || voiceTargetAudioSourceSpatialBlend < 1f)
		{
			return false;
		}
		if (!float.IsFinite(audioSource.maxDistance) || audioSource.maxDistance <= 0f || audioSource.maxDistance > 45f)
		{
			return false;
		}
		if (audioSource.rolloffMode == AudioRolloffMode.Linear)
		{
			return true;
		}
		if (audioSource.rolloffMode != AudioRolloffMode.Custom)
		{
			return false;
		}
		AnimationCurve customCurve = audioSource.GetCustomCurve(AudioSourceCurveType.CustomRolloff);
		if (customCurve == null || customCurve.length == 0)
		{
			return false;
		}
		float f = customCurve.Evaluate(1f);
		if (float.IsFinite(f))
		{
			return Mathf.Abs(f) <= 0.001f;
		}
		return false;
	}

	private static bool VoicePositionValid(Vector3 _position)
	{
		if (float.IsFinite(_position.x) && float.IsFinite(_position.y) && float.IsFinite(_position.z))
		{
			return _position.sqrMagnitude <= 1000000f;
		}
		return false;
	}

	private static bool VoicePositionInRange(Vector3 _senderPosition, Vector3 _receiverPosition, float _rangeSquared)
	{
		Vector3 vector = _senderPosition - _receiverPosition;
		if (float.IsFinite(vector.x) && float.IsFinite(vector.y) && float.IsFinite(vector.z))
		{
			return vector.sqrMagnitude <= _rangeSquared;
		}
		return false;
	}

	private void VoiceTargetPlayersAllResolve(PunVoiceClient _voiceClient)
	{
		if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null || PhotonNetwork.LocalPlayer == null)
		{
			VoiceTargetsFailOpen();
			return;
		}
		voiceTargetPunActors.Clear();
		foreach (KeyValuePair<int, Player> player in PhotonNetwork.CurrentRoom.Players)
		{
			Player value = player.Value;
			if (value != null && !value.IsInactive && !value.IsLocal)
			{
				voiceTargetPunActors.Add(value.ActorNumber);
			}
		}
		VoiceTargetPlayersResolve(_voiceClient);
	}

	private void VoiceTargetPlayersResolve(PunVoiceClient _voiceClient)
	{
		if (!_voiceClient || !_voiceClient.VoiceActorTargetsResolve(voiceTargetPunActors, out var _voiceActorNumbers))
		{
			VoiceTargetPlayersFailOpen(_voiceClient);
			return;
		}
		if (recorder.TargetPlayersMatch(null) && PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null)
		{
			bool flag = true;
			int num = 0;
			foreach (KeyValuePair<int, Player> player in PhotonNetwork.CurrentRoom.Players)
			{
				Player value = player.Value;
				if (value != null && !value.IsInactive && !value.IsLocal)
				{
					num++;
					if (!voiceTargetPunActors.Contains(value.ActorNumber))
					{
						flag = false;
						break;
					}
				}
			}
			if (num == 0)
			{
				VoiceTargetPlayersSet(_voiceActorNumbers);
				return;
			}
			if ((flag && voiceTargetPunActors.Count == num) || isTalking)
			{
				return;
			}
		}
		VoiceTargetPlayersSet(_voiceActorNumbers);
	}

	private bool MicrophoneOwnerIsLocal()
	{
		if (!photonView || !photonView.IsMine)
		{
			return false;
		}
		if (SemiFunc.IsMultiplayer())
		{
			if (PhotonNetwork.InRoom)
			{
				return photonView.Owner == PhotonNetwork.LocalPlayer;
			}
			return false;
		}
		if ((bool)playerAvatar)
		{
			return playerAvatar.isLocal;
		}
		return false;
	}

	private void MicrophoneDeviceTick()
	{
		if (!MicrophoneOwnerIsLocal() || !recorder || !SessionManager.instance)
		{
			return;
		}
		string micDeviceCurrent = SessionManager.instance.micDeviceCurrent;
		string[] devices = Microphone.devices;
		microphoneEnabled = micDeviceCurrent == "" && devices.Length != 0;
		if (!string.IsNullOrEmpty(micDeviceCurrent))
		{
			string[] array = devices;
			for (int i = 0; i < array.Length; i++)
			{
				if (!(array[i] != micDeviceCurrent))
				{
					microphoneEnabled = true;
					break;
				}
			}
		}
		if (currentDeviceName != micDeviceCurrent)
		{
			currentDeviceName = micDeviceCurrent;
			if (currentDeviceName == "")
			{
				recorder.MicrophoneDevice = DeviceInfo.Default;
			}
			else if (currentDeviceName != null)
			{
				recorder.MicrophoneDevice = new DeviceInfo(currentDeviceName);
			}
			MicrophoneRecoveryReset();
		}
		if (recorder.SourceType != Recorder.InputSourceType.Microphone)
		{
			return;
		}
		PunVoiceClient existingInstance = PunVoiceClient.ExistingInstance;
		bool flag = microphoneEnabled && (!recorder.RecordWhenJoined || ((bool)existingInstance && existingInstance.Client != null && existingInstance.Client.InRoom));
		if (recorder.RecordingEnabled != flag)
		{
			if (flag)
			{
				MenuSliderMicrophone.MicrophonePreviewStopAll();
			}
			recorder.RecordingEnabled = flag;
			MicrophoneRecoveryReset();
		}
		MicrophoneRecoveryTick();
	}

	private void MicrophoneRecoveryReset()
	{
		microphonePositionPrevious = -1;
		microphoneRecoveryTimer = 3f;
	}

	private void MicrophoneRecoveryTick()
	{
		if (!recorder.RecordingEnabled || recorder.SourceType != Recorder.InputSourceType.Microphone || recorder.MicrophoneType != Recorder.MicType.Unity || (recorder.StopRecordingWhenPaused && !Application.isFocused) || (microphoneSource != null && !(microphoneSource is MicWrapper) && !(microphoneSource is MicWrapperPusher)))
		{
			MicrophoneRecoveryReset();
			return;
		}
		if (microphoneSource != null && microphoneSource.Error == null && Microphone.IsRecording(currentDeviceName))
		{
			int position = Microphone.GetPosition(currentDeviceName);
			float num = 1f;
			if (position >= 0 && (position != microphonePositionPrevious || Time.unscaledDeltaTime >= num))
			{
				microphonePositionPrevious = position;
				microphoneRecoveryTimer = 3f;
				return;
			}
		}
		microphoneRecoveryTimer -= Time.unscaledDeltaTime;
		if (!(microphoneRecoveryTimer > 0f))
		{
			recorder.RestartRecording();
			MicrophoneRecoveryReset();
		}
	}

	private void TransmitEnabledTick()
	{
		if (MicrophoneOwnerIsLocal() && (bool)recorder)
		{
			bool flag = true;
			if (!microphoneEnabled || DataDirector.instance.toggleMute || (DataDirector.instance.SettingValueFetch(DataDirector.Setting.PushToTalk) == 1 && !SemiFunc.InputHold(InputKey.PushToTalk)))
			{
				flag = false;
			}
			if (toggleMute != DataDirector.instance.toggleMute)
			{
				toggleMute = DataDirector.instance.toggleMute;
				PhotonNetwork.RemoveBufferedRPCs(photonView.ViewID, "ToggleMuteRPC");
				photonView.RPC("ToggleMuteRPC", RpcTarget.OthersBuffered, toggleMute);
			}
			if (localVoicePlaybackProcessor != null)
			{
				localVoicePlaybackProcessor.CaptureEnabledSet(flag);
			}
			recorder.TransmitEnabled = flag;
		}
	}

	private void FixedUpdate()
	{
		OverridePitchTick();
		OverrideClipLoudnessAnimationValueTick();
		OverrideVoiceDistortionTick();
	}

	private void TtsInitialize()
	{
		if (!TTSinstantiated && (bool)playerAvatar)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(TTSprefab, base.transform);
			gameObject.transform.localPosition = Vector3.zero;
			gameObject.transform.localRotation = Quaternion.identity;
			ttsVoice = gameObject.GetComponent<TTSVoice>();
			ttsAudioSource = ttsVoice.GetComponent<AudioSource>();
			lowPassLogicTTS = ttsAudioSource.GetComponent<AudioLowPassLogic>();
			lowPassLogicTTS.Fetch = true;
			lowPassLogicTTS.Setup();
			ttsVoice.PlayerAvatarBind(playerAvatar);
			TtsRoutingSet();
			TTSinstantiated = true;
		}
	}

	private void Update()
	{
		LocalVoiceDebugEchoTick();
		OverridePitchLogic();
		OverrideVolumeStutterLogic();
		if (photonView.IsMine)
		{
			microphoneVolumeSetting = DataDirector.instance.SettingValueFetch(DataDirector.Setting.MicVolume);
			if (microphoneVolumeSetting != microphoneVolumeSettingPrevious)
			{
				microphoneVolumeSettingPrevious = microphoneVolumeSetting;
				PhotonNetwork.RemoveBufferedRPCs(photonView.ViewID, "MicrophoneVolumeSettingRPC");
				photonView.RPC("MicrophoneVolumeSettingRPC", RpcTarget.OthersBuffered, microphoneVolumeSetting);
			}
		}
		microphoneVolumeMultiplier = (float)microphoneVolumeSetting * 0.01f;
		TtsInitialize();
		MicrophoneDeviceTick();
		TransmitEnabledTick();
		if (clipCheckTimer <= 0f)
		{
			clipCheckTimer = 0.001f;
			clipLoudness = 0f;
			clipLoudnessTTS = 0f;
			clipLoudnessNoTTS = 0f;
			if (photonView.IsMine && localVoicePlaybackProcessor != null)
			{
				if (recorder.TransmitEnabled)
				{
					clipLoudness = localVoicePlaybackProcessor.CurrentAvgAmp;
					clipLoudnessNoTTS = clipLoudness;
				}
			}
			else if (!debug && (bool)speaker)
			{
				clipLoudness = speaker.CurrentAvgAmp;
				clipLoudnessNoTTS = clipLoudness;
			}
			else if ((bool)audioSource && (bool)audioSource.clip && audioSource.isPlaying)
			{
				audioSource.clip.GetData(clipSampleData, audioSource.timeSamples);
				float[] array = clipSampleData;
				foreach (float f in array)
				{
					clipLoudness += Mathf.Abs(f);
				}
				clipLoudness /= sampleDataLength;
				clipLoudnessNoTTS = clipLoudness;
			}
			clipLoudness *= microphoneVolumeMultiplier;
			clipLoudnessNoTTS *= microphoneVolumeMultiplier;
			clipLoudness += overrideAddToClipLoudness;
			if ((bool)ttsVoice && ttsAudioSource.isPlaying)
			{
				ttsAudioSource.GetSpectrumData(ttsAudioSpectrum, 0, FFTWindow.BlackmanHarris);
				float num = (clipLoudnessTTS = Mathf.Max(ttsAudioSpectrum) * 2f);
				if (num > clipLoudness)
				{
					clipLoudness = num;
				}
			}
			if (clipLoudness > 0.05f)
			{
				clipLoudnessCrawlingCounter++;
			}
			else
			{
				clipLoudnessCrawlingCounter = 0;
			}
		}
		else
		{
			clipCheckTimer -= Time.deltaTime;
		}
		if (photonView.IsMine)
		{
			if (!debug)
			{
				if (clipLoudness > 0.005f)
				{
					isTalking = true;
					isTalkingTimer = 0.5f;
				}
			}
			else if (debugTalkingTimer > 0f)
			{
				debugTalkingTimer -= Time.deltaTime;
				isTalkingTimer = 1f;
				isTalking = true;
				if (debugTalkingTimer <= 0f)
				{
					debugTalkingCooldown = UnityEngine.Random.Range(3f, 10f);
				}
			}
			else
			{
				debugTalkingCooldown -= Time.deltaTime;
				if (debugTalkingCooldown <= 0f)
				{
					debugTalkingTimer = UnityEngine.Random.Range(1f, 6f);
				}
			}
			if (isTalkingTimer > 0f)
			{
				isTalkingTimer -= Time.deltaTime;
				if (isTalkingTimer <= 0f)
				{
					isTalking = false;
				}
			}
		}
		if (debug)
		{
			if (isTalking)
			{
				lowPassLogic.Volume = Mathf.Lerp(lowPassLogic.Volume, 1f, Time.deltaTime * 20f);
				if ((bool)lowPassLogicTTS)
				{
					lowPassLogicTTS.Volume = lowPassLogic.Volume;
				}
			}
			else
			{
				lowPassLogic.Volume = Mathf.Lerp(lowPassLogic.Volume, 0f, Time.deltaTime * 20f);
				if ((bool)lowPassLogicTTS)
				{
					lowPassLogicTTS.Volume = lowPassLogic.Volume;
				}
			}
		}
		if (SemiFunc.IsMultiplayer() && SemiFunc.IsMasterClient())
		{
			if ((bool)playerAvatar)
			{
				bool flag = (bool)playerAvatar.playerDeathHead && playerAvatar.playerDeathHead.spectated;
				if (!playerAvatar.isDisabled | flag)
				{
					bool flag2 = false;
					if (flag)
					{
						if (clipLoudness > 0.05f)
						{
							flag2 = true;
						}
					}
					else if (playerAvatar.isCrawling)
					{
						if (clipLoudnessCrawlingCounter > 10)
						{
							flag2 = true;
						}
					}
					else if (playerAvatar.isCrouching)
					{
						if (clipLoudness > 0.05f)
						{
							flag2 = true;
						}
					}
					else if (clipLoudness > 0.025f)
					{
						flag2 = true;
					}
					if (flag2 && investigateTimer <= 0f)
					{
						Vector3 position = playerAvatar.PlayerVisionTarget.VisionTransform.transform.position;
						if (flag)
						{
							position = playerAvatar.playerDeathHead.physGrabObject.centerPoint;
						}
						investigateTimer = 1f;
						EnemyDirector.instance.SetInvestigate(position, 5f);
					}
				}
			}
			if (investigateTimer >= 0f)
			{
				investigateTimer -= Time.deltaTime;
			}
		}
		if (SpatialDisableTimer > 0f || inLobbyMixer || (photonView.IsMine && overrideHearSelfTimer <= 0f))
		{
			audioSource.spatialBlend = 0f;
			SpatialDisableTimer -= Time.deltaTime;
		}
		else
		{
			audioSource.spatialBlend = 1f;
		}
		if (photonView.IsMine)
		{
			bool flag3 = false;
			if (overrideHearSelfTimer > 0f)
			{
				overrideHearSelf = true;
				overrideHearSelfTimer -= Time.deltaTime;
				if (overrideHearSelfStartDelay > 0f)
				{
					overrideHearSelfStartDelay -= Time.deltaTime;
				}
				else
				{
					flag3 = true;
				}
			}
			else
			{
				overrideHearSelf = false;
			}
			if (flag3)
			{
				voiceGain = 0.5f;
			}
			else
			{
				voiceGain = 0f;
			}
		}
		float volume = voiceGain * microphoneVolumeMultiplier;
		lowPassLogic.Volume = volume;
		if ((bool)lowPassLogicTTS && (bool)playerAvatar)
		{
			if (playerAvatar.isCrouching)
			{
				lowPassLogicTTS.Volume = 0.8f;
			}
			else
			{
				lowPassLogicTTS.Volume = 1f;
			}
			lowPassLogicTTS.Volume *= overrideVolumeStutterCurrent;
		}
		lowPassLogic.Volume *= overrideVolumeStutterCurrent;
		bool flag4 = false;
		if (overrideMuteTimer > 0f)
		{
			flag4 = true;
			overrideMuteTimer -= Time.deltaTime;
		}
		if (flag4 || (MicrophoneOwnerIsLocal() && !recorder.TransmitEnabled))
		{
			clipLoudnessNoTTS = 0f;
			if (!flag4)
			{
				clipLoudness = clipLoudnessTTS;
			}
			else
			{
				clipLoudness = 0f;
			}
			audioSource.volume = 0f;
			if (flag4 && (bool)ttsAudioSource)
			{
				ttsAudioSource.volume = 0f;
			}
			lowPassLogic.Volume = 0f;
			if (flag4 || clipLoudnessTTS <= 0.005f)
			{
				isTalking = false;
			}
		}
		if (photonView.IsMine && isTalking != isTalkingPrevious)
		{
			isTalkingPrevious = isTalking;
			if (isTalking)
			{
				isTalkingStartTime = Time.time;
			}
			photonView.RPC("IsTalkingRPC", RpcTarget.Others, isTalking);
		}
		VoiceTargetPlayersTick();
		if (overrideVolumeMuteTimer > 0f)
		{
			overrideVolumeMuteTimer -= Time.deltaTime;
			audioSource.volume = 0f;
			if ((bool)ttsAudioSource)
			{
				ttsAudioSource.volume = 0f;
			}
			lowPassLogic.Volume = 0f;
		}
		if (overridePositionTimer > 0f)
		{
			overridePositionTimer -= Time.deltaTime;
			if (overridePositionTimer <= 0f)
			{
				if (photonView.IsMine)
				{
					VoiceTargetsAll(0.6f);
				}
				else
				{
					VoiceTargetPlayersInvalidate();
				}
			}
			if ((bool)playerAvatar && playerAvatar.isDisabled)
			{
				base.transform.position = overridePosition;
			}
		}
		if (overrideNoTalkAnimationTimer > 0f)
		{
			overrideNoTalkAnimationTimer -= Time.deltaTime;
		}
	}

	private void LateUpdate()
	{
		TtsFollowVoiceSettings();
	}

	private void OnDestroy()
	{
		LocalVoiceReset();
		RunManager.instance.voiceChats.Remove(this);
	}

	private void OnApplicationPause(bool _paused)
	{
		if (_paused && (bool)photonView && photonView.IsMine && localVoicePlaybackProcessor != null)
		{
			localVoicePlaybackProcessor.CaptureEnabledSet(_active: false);
		}
	}

	private void TtsFollowVoiceSettings()
	{
		if (!ttsVoice)
		{
			return;
		}
		TtsRoutingSet();
		if (!playerAvatar)
		{
			return;
		}
		if (playerAvatar.isCrouching || playerAvatar.isCrawling)
		{
			ttsVoice.setVoice(1);
		}
		else
		{
			ttsVoice.setVoice(0);
		}
		if (SemiFunc.IsMultiplayer())
		{
			float num = Mathf.Lerp(0.7f, 1.3f, (playerAvatar.PlayerVisionTarget.VisionTransform.transform.forward.y + 1f) / 1.5f) + TTSPitchChange;
			num *= pitchMultiplier;
			if (playerAvatar.isDisabled)
			{
				num = 1f;
			}
			ttsAudioSource.pitch = audioSource.pitch * num;
		}
	}

	private void TtsRoutingSet()
	{
		if (!ttsAudioSource)
		{
			return;
		}
		if (SemiFunc.IsMultiplayer())
		{
			ttsAudioSource.spatialBlend = audioSource.spatialBlend;
		}
		if (inLobbyMixer != inLobbyMixerTTS)
		{
			inLobbyMixerTTS = inLobbyMixer;
			if (inLobbyMixer)
			{
				ttsAudioSource.outputAudioMixerGroup = mixerTTSSpectate;
			}
			else
			{
				ttsAudioSource.outputAudioMixerGroup = mixerTTSSound;
			}
		}
	}

	public void SetDebug()
	{
		debug = true;
		audioSource.Stop();
		audioSource.clip = debugClip;
		audioSource.time = UnityEngine.Random.Range(0f, debugClip.length);
		audioSource.loop = true;
		if (photonView.IsMine)
		{
			audioSource.pitch = 0.8f * pitchMultiplier;
			audioSource.volume = 0.3f;
			lowPassLogic.Volume = 0.3f;
		}
		else
		{
			audioSource.pitch = 1.25f * pitchMultiplier;
		}
		audioSource.Play();
	}

	public void ToggleMixer(bool _lobby, bool _distorted = false)
	{
		lowPassLogic.Setup();
		bool flag = inLobbyMixer;
		if (_lobby)
		{
			inLobbyMixer = true;
			if (photonView.IsMine)
			{
				volumeOn.TransitionTo(0.1f);
			}
			audioSource.spatialBlend = 0f;
			base.transform.position = new Vector3(1000f, 1000f, 1000f);
			audioSource.outputAudioMixerGroup = mixerMicrophoneSpectate;
		}
		else
		{
			inLobbyMixer = false;
			if (photonView.IsMine)
			{
				volumeOff.TransitionTo(0.1f);
				if ((bool)AudioManager.instance)
				{
					AudioManager.instance.SetSoundSnapshot(AudioManager.SoundSnapshot.On, 0.5f);
				}
			}
			if (_distorted)
			{
				audioSource.outputAudioMixerGroup = mixerMicrophoneSoundDistorted;
			}
			else
			{
				audioSource.outputAudioMixerGroup = mixerMicrophoneSound;
			}
			if ((bool)ttsAudioSource)
			{
				ttsAudioSource.outputAudioMixerGroup = mixerTTSSound;
			}
		}
		TtsRoutingSet();
		if (photonView.IsMine)
		{
			voiceTargetTimer = 0f;
			if (_lobby)
			{
				VoiceTargetsAll();
			}
			else if (flag)
			{
				VoiceTargetsAll(0.6f);
			}
		}
	}

	[PunRPC]
	public void IsTalkingRPC(bool _isTalking, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.OwnerOnlyRPC(_info, photonView))
		{
			isTalking = _isTalking;
			if (isTalking)
			{
				isTalkingStartTime = Time.time;
			}
		}
	}

	[PunRPC]
	public void MicrophoneVolumeSettingRPC(int _volume, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		photonView = GetComponent<PhotonView>();
		if (SemiFunc.OwnerOnlyRPC(_info, photonView))
		{
			_volume = Mathf.Clamp(_volume, 0, 100);
			microphoneVolumeSetting = _volume;
		}
	}

	[PunRPC]
	public void ToggleMuteRPC(bool _toggleMute, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		photonView = GetComponent<PhotonView>();
		if (SemiFunc.OwnerOnlyRPC(_info, photonView))
		{
			toggleMute = _toggleMute;
		}
	}

	public void SpatialDisable(float _time)
	{
		if (!photonView.IsMine)
		{
			SpatialDisableTimer = _time;
		}
	}

	public void OverridePitch(float _multiplier, float _timeIn, float _timeOut, float _overrideTimer = 0.1f, float _oscillation = 0f, float _oscillationSpeed = 0f)
	{
		float num = overridePitchMultiplierTarget;
		overridePitchMultiplierTarget = _multiplier;
		overridePitchSpeedIn = _timeIn;
		overridePitchSpeedOut = _timeOut;
		overridePitchTimer = _overrideTimer;
		overridePitchTime = _overrideTimer;
		overridePitchOscillation = _oscillation;
		overridePitchOscillationSpeed = _oscillationSpeed;
		overridePitchIsActive = true;
		if (overridePitchIsActive && num < 0f && overridePitchMultiplierTarget < num)
		{
			overridePitchIsActive = false;
		}
		if (overridePitchIsActive && num > 0f && overridePitchMultiplierTarget > num)
		{
			overridePitchIsActive = false;
		}
	}

	public void OverridePitchCancel()
	{
		overridePitchMultiplierTarget = 1f;
		overridePitchSpeedIn = 0.1f;
		overridePitchSpeedOut = 0.1f;
		overridePitchTimer = 0f;
		overridePitchTime = 0f;
		overridePitchIsActive = false;
	}

	private void OverridePitchTick()
	{
		if (overridePitchTimer <= 0f)
		{
			overridePitchIsActive = false;
		}
		if (overridePitchTimer > 0f)
		{
			overridePitchIsActive = true;
			overridePitchTimer -= Time.fixedDeltaTime;
		}
	}

	private void OverridePitchLogic()
	{
		audioSource.pitch = pitchMultiplier;
		if (!overridePitchIsActive && overridePitchLerp < 0.05f)
		{
			pitchMultiplier = 1f;
			return;
		}
		if (overridePitchTimer > 0f)
		{
			overridePitchLerp += Time.deltaTime / overridePitchSpeedIn;
			if (overridePitchLerp > 1f)
			{
				overridePitchLerp = 1f;
			}
		}
		else
		{
			overridePitchLerp -= Time.deltaTime / overridePitchSpeedOut;
			if (overridePitchLerp < 0f)
			{
				overridePitchLerp = 0f;
			}
		}
		float num = Mathf.Sin(Time.time * overridePitchOscillationSpeed) * (overridePitchOscillation * overridePitchLerp);
		if (overridePitchOscillationSpeed == 0f)
		{
			num = 0f;
		}
		pitchMultiplier = Mathf.Lerp(1f, overridePitchMultiplierTarget, overridePitchLerp) + num;
	}

	public void OverrideMute(float _time)
	{
		overrideMuteTimer = _time;
	}

	public void OverridePosition(Vector3 _position, float _time)
	{
		if (overridePositionTimer <= 0f || (_position - overridePosition).sqrMagnitude > 100f)
		{
			base.transform.position = _position;
			VoiceTargetsAll(Mathf.Max(_time, 0.6f));
			if (instance != this)
			{
				VoiceTargetPlayersInvalidate();
			}
		}
		overridePosition = _position;
		overridePositionTimer = _time;
	}

	public void OverridePositionActivate(Vector3 _position, float _time)
	{
		OverridePosition(_position, _time);
		base.transform.position = _position;
		VoiceTargetsAll(Mathf.Max(_time, 0.6f));
	}

	public void OverrideVolumeStutter(float _time)
	{
		overrideVolumeStutterTimer = _time;
	}

	public void OverrideVolumeStutterLogic()
	{
		if (overrideVolumeStutterTimer > 0f)
		{
			overrideVolumeStutterTimer -= Time.deltaTime;
			if (overrideVolumeStutterTargetTimer > 0f)
			{
				overrideVolumeStutterTargetTimer -= Time.deltaTime;
			}
			else if (overrideVolumeStutterTarget != 0f && UnityEngine.Random.Range(0, 100) <= 75)
			{
				overrideVolumeStutterTarget = 0f;
				overrideVolumeStutterTargetTimer = 0.1f;
			}
			else if (overrideVolumeStutterTarget != 0.5f && UnityEngine.Random.Range(0, 100) <= 75)
			{
				overrideVolumeStutterTarget = 0.5f;
				overrideVolumeStutterTargetTimer = 0.25f;
			}
			else
			{
				overrideVolumeStutterTarget = 1f;
				overrideVolumeStutterTargetTimer = 0.5f;
			}
			overrideVolumeStutterCurrent = Mathf.Lerp(overrideVolumeStutterCurrent, overrideVolumeStutterTarget, 50f * Time.deltaTime);
		}
		else
		{
			overrideVolumeStutterCurrent = Mathf.Lerp(overrideVolumeStutterCurrent, 1f, 50f * Time.deltaTime);
			overrideVolumeStutterTargetTimer = 0f;
		}
	}

	public void OverrideNoTalkAnimation(float _time)
	{
		overrideNoTalkAnimationTimer = _time;
	}

	public void OverrideHearSelf(float _startDelay, float _time)
	{
		if (photonView.IsMine)
		{
			overrideHearSelfTimer = _time;
			if (!overrideHearSelf)
			{
				overrideHearSelfStartDelay = _startDelay;
			}
		}
	}

	public void OverrideDisableEnemyInvestigate(float _time = 1f)
	{
		investigateTimer = _time;
	}

	public void OverrideVolumeMute(float _time = 0.1f)
	{
		overrideVolumeMuteTimer = _time;
	}
}
