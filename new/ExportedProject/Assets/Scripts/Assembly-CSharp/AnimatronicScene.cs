using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class AnimatronicScene : MonoBehaviour
{
	[Serializable]
	public class Clip
	{
		public string name;

		public float time;

		public AnimationClip clip;

		public List<ClipSound> clipSounds;

		public List<ClipText> clipTexts;
	}

	[Serializable]
	public class ClipSound
	{
		public float time;

		public AudioClip sound;

		public AudioSource source;
	}

	[Serializable]
	public class ClipText
	{
		public SemiWorldText textSource;

		[Space(5f)]
		public float timeStart;

		public float timeEnd = 999f;

		[Space(5f)]
		public string text;

		public LocalizedAsset localizedText;
	}

	[Serializable]
	public class CustomSound
	{
		public string name;

		public Transform soundTransform;

		public Sound sound = new Sound();
	}

	private PhotonView photonView;

	private bool updating;

	public bool debug;

	public int debugClipIndex;

	[Space]
	public GameObject connectedModule;

	private bool spotlightState;

	public Light spotlight;

	public Transform spotlightTransform;

	[Space]
	public AnimationCurve spotlightIntensityCurveOn;

	public AnimationCurve spotlightIntensityCurveOff;

	[Space]
	public MeshRenderer spotlightMesh;

	public Material spotlightMaterialOn;

	public Material spotlightMaterialOff;

	private float spotlightLerp;

	private float spotlightIntensity;

	private Vector3 spotlightPosition;

	private ShakeAnimation spotlightShakeX = new ShakeAnimation
	{
		updateFrequency = 0.01f
	};

	private ShakeAnimation spotlightShakeY = new ShakeAnimation
	{
		updateFrequency = 0.01f
	};

	private ShakeAnimation spotlightShakeZ = new ShakeAnimation
	{
		updateFrequency = 0.01f
	};

	[Space]
	public Sound soundSpotlightOn;

	public Sound soundSpotlightOff;

	public Transform buttonAnimTransform;

	public AnimationCurve buttonPressCurve;

	private float buttonPressLerp;

	[Space]
	public MeshRenderer buttonMesh;

	private Material buttonMaterial;

	private static readonly int buttonMaterialEmission = Shader.PropertyToID("_EmissionColor");

	public AnimationCurve buttonEmissionCurve;

	private float buttonEmissionLerp;

	public List<SpringQuaternionSystem> buttonSprings;

	[Space]
	public AudioSource buttonSpeakerSource;

	public Transform buttonSpeakerTransform;

	[Space]
	public SpringFloat buttonSpeakerSpring;

	[Space]
	public Sound buttonSoundPress;

	public Sound buttonSoundRelease;

	public Sound buttonSoundLoop;

	private float buttonSpeakerClipTimer;

	private float buttonSpeakerClipLoudness;

	private int buttonSpeakerClipSampleDataLength = 1024;

	private float[] buttonSpeakerClipSampleData;

	public Sound clipSound;

	[Space]
	public AnimationClip startClip;

	[Space]
	public List<Clip> clips = new List<Clip>();

	[Space]
	public List<CustomSound> customSounds = new List<CustomSound>();

	private Animator animator;

	private StaticGrabObject staticGrabObject;

	private List<AnimatronicSceneActor> actors = new List<AnimatronicSceneActor>();

	private float buttonPressTimer;

	private float wasActiveTimer;

	private bool active;

	private Clip activeClip;

	private int activeIndex;

	private int activeSoundIndex;

	private int activeTextIndexStart;

	private float activeTimer;

	private float activeSoundTimer;

	private float activeTextTimerStart;

	private void Awake()
	{
		photonView = GetComponent<PhotonView>();
		animator = GetComponent<Animator>();
		animator.keepAnimatorStateOnDisable = true;
		staticGrabObject = GetComponentInChildren<StaticGrabObject>();
		actors.AddRange(GetComponentsInChildren<AnimatronicSceneActor>());
		spotlight.enabled = false;
		spotlightIntensity = spotlight.intensity;
		spotlight.intensity = 0f;
		spotlightMesh.material = spotlightMaterialOff;
		spotlightPosition = spotlightTransform.localPosition;
		foreach (SpringQuaternionSystem buttonSpring in buttonSprings)
		{
			buttonSpring.Initialize();
		}
		buttonSpeakerClipSampleData = new float[buttonSpeakerClipSampleDataLength];
		if (!Application.isEditor)
		{
			debug = false;
		}
		foreach (Clip clip in clips)
		{
			float num = 0f;
			foreach (ClipSound clipSound in clip.clipSounds)
			{
				if (clipSound.time == 0f)
				{
					clipSound.time = 0.01f;
				}
				clipSound.time -= num;
				num += clipSound.time;
			}
			float num2 = 0f;
			foreach (ClipText clipText in clip.clipTexts)
			{
				if (clipText.timeStart == 0f)
				{
					clipText.timeStart = 0.01f;
				}
				clipText.timeStart -= num2;
				num2 += clipText.timeStart;
			}
		}
	}

	private void Update()
	{
		if (!active && wasActiveTimer > 0f)
		{
			wasActiveTimer -= Time.deltaTime;
		}
		ButtonLogic();
		ActiveLogic();
		SpotLightLogic();
		UpdatingLogic();
	}

	private void ButtonLogic()
	{
		if (!active && SemiFunc.IsMasterClientOrSingleplayer() && staticGrabObject.playerGrabbing.Count > 0)
		{
			Activate();
			NextClip();
		}
		if (!active && wasActiveTimer <= 0f)
		{
			return;
		}
		buttonSoundLoop.PlayLoop(active, 5f, 5f);
		if (active && buttonPressTimer > 0f)
		{
			buttonPressTimer -= Time.deltaTime;
			if (buttonPressTimer <= 0f)
			{
				staticGrabObject.gameObject.SetActive(value: false);
			}
		}
		foreach (SpringQuaternionSystem buttonSpring in buttonSprings)
		{
			buttonSpring.UpdateWorldSpace();
		}
		if (active)
		{
			buttonEmissionLerp -= Time.deltaTime * 5f;
			buttonEmissionLerp = Mathf.Clamp01(buttonEmissionLerp);
			buttonMesh.material.SetColor(buttonMaterialEmission, Color.white * buttonEmissionCurve.Evaluate(buttonEmissionLerp));
			buttonPressLerp += 1.5f * Time.deltaTime;
			buttonPressLerp = Mathf.Clamp01(buttonPressLerp);
			buttonAnimTransform.localScale = Vector3.LerpUnclamped(Vector3.one, new Vector3(1f, 0.4f, 1f), buttonPressCurve.Evaluate(buttonPressLerp));
		}
		else
		{
			buttonEmissionLerp += Time.deltaTime * 5f;
			buttonEmissionLerp = Mathf.Clamp01(buttonEmissionLerp);
			buttonMesh.material.SetColor(buttonMaterialEmission, Color.white * buttonEmissionCurve.Evaluate(buttonEmissionLerp));
			buttonPressLerp += 1.5f * Time.deltaTime;
			buttonPressLerp = Mathf.Clamp01(buttonPressLerp);
			buttonAnimTransform.localScale = Vector3.LerpUnclamped(new Vector3(1f, 0.4f, 1f), Vector3.one, buttonPressCurve.Evaluate(buttonPressLerp));
		}
		if (buttonSpeakerClipTimer <= 0f)
		{
			buttonSpeakerClipTimer = 0.01f;
			buttonSpeakerClipLoudness = 0f;
			if ((bool)buttonSpeakerSource.clip && buttonSpeakerSource.isPlaying)
			{
				buttonSpeakerSource.clip.GetData(buttonSpeakerClipSampleData, buttonSpeakerSource.timeSamples);
				float[] array = buttonSpeakerClipSampleData;
				foreach (float f in array)
				{
					buttonSpeakerClipLoudness += Mathf.Abs(f);
				}
				buttonSpeakerClipLoudness /= buttonSpeakerClipSampleDataLength;
			}
		}
		else
		{
			buttonSpeakerClipTimer -= Time.deltaTime;
		}
		buttonSpeakerTransform.localScale = Vector3.one * (1f + SemiFunc.SpringFloatGet(buttonSpeakerSpring, buttonSpeakerClipLoudness * 0.5f));
	}

	private void Activate()
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("ActivateRPC", RpcTarget.All);
		}
		else
		{
			ActivateRPC();
		}
	}

	private void NextClip()
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("NextClipRPC", RpcTarget.All);
		}
		else
		{
			NextClipRPC();
		}
	}

	private void ActiveLogic()
	{
		if (!active)
		{
			return;
		}
		foreach (AnimatronicSceneActor actor in actors)
		{
			actor.LogicUpdate();
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			activeTimer -= Time.deltaTime;
			if (activeTimer <= 0f)
			{
				NextClip();
			}
		}
		if (activeSoundIndex != -1 && activeSoundTimer > 0f)
		{
			activeSoundTimer -= Time.deltaTime;
			if (activeSoundTimer <= 0f)
			{
				clipSound.Sounds = new AudioClip[1] { activeClip.clipSounds[activeSoundIndex].sound };
				clipSound.Source = activeClip.clipSounds[activeSoundIndex].source;
				clipSound.Play(clipSound.Source.transform.position);
				if (SemiFunc.IsMasterClientOrSingleplayer())
				{
					EnemyDirector.instance.SetInvestigate(clipSound.Source.transform.position, 10f);
				}
				activeSoundIndex++;
				if (activeSoundIndex < activeClip.clipSounds.Count)
				{
					activeSoundTimer = activeClip.clipSounds[activeSoundIndex].time;
				}
			}
		}
		if (activeTextIndexStart == -1 || !(activeTextTimerStart > 0f))
		{
			return;
		}
		activeTextTimerStart -= Time.deltaTime;
		if (activeTextTimerStart <= 0f)
		{
			string text = activeClip.clipTexts[activeTextIndexStart].text;
			LocalizedAsset localizedText = activeClip.clipTexts[activeTextIndexStart].localizedText;
			SemiWorldText textSource = activeClip.clipTexts[activeTextIndexStart].textSource;
			if (localizedText != null)
			{
				text = localizedText.GetLocalizedString();
			}
			else if (Application.isEditor)
			{
				Debug.LogWarning("Missing Localization: ''" + text + "''", this);
			}
			textSource.ShowText(text, activeClip.clipTexts[activeTextIndexStart].timeEnd);
			activeTextIndexStart++;
			if (activeTextIndexStart < activeClip.clipTexts.Count)
			{
				activeTextTimerStart = activeClip.clipTexts[activeTextIndexStart].timeStart;
			}
		}
	}

	private void SpotLightLogic()
	{
		if (!updating)
		{
			return;
		}
		if (spotlightState && spotlightLerp < 1f)
		{
			if (spotlightLerp == 0f)
			{
				spotlight.enabled = true;
			}
			spotlightLerp += 5f * Time.deltaTime;
			spotlight.intensity = spotlightIntensity * spotlightIntensityCurveOn.Evaluate(spotlightLerp);
		}
		else if (!spotlightState && spotlightLerp < 1f)
		{
			spotlightLerp += 5f * Time.deltaTime;
			spotlight.intensity = spotlightIntensity * spotlightIntensityCurveOff.Evaluate(spotlightLerp);
			if (spotlightLerp >= 1f)
			{
				spotlight.enabled = false;
			}
		}
		spotlightShakeX.UpdateShake();
		spotlightShakeY.UpdateShake();
		spotlightShakeZ.UpdateShake();
		spotlightTransform.localPosition = new Vector3(spotlightPosition.x + spotlightShakeX.Get(), spotlightPosition.y + spotlightShakeY.Get(), spotlightPosition.z + spotlightShakeZ.Get());
	}

	private void UpdatingLogic()
	{
		if (active || spotlightState || !(spotlightLerp >= 1f) || spotlightShakeX.IsActive() || spotlightShakeY.IsActive() || spotlightShakeZ.IsActive())
		{
			return;
		}
		foreach (AnimatronicSceneActor actor in actors)
		{
			if (actor.IsAnimating())
			{
				return;
			}
		}
		updating = false;
	}

	[PunRPC]
	private void ActivateRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			buttonSoundPress.Play(buttonAnimTransform.position);
			buttonSprings[0].spring.springVelocity = -buttonAnimTransform.right * 3f;
			buttonPressLerp = 0f;
			active = true;
			activeIndex = -1;
			if (debug)
			{
				activeIndex = debugClipIndex - 1;
			}
			updating = true;
			buttonPressTimer = 0.25f;
			wasActiveTimer = 3f;
		}
	}

	[PunRPC]
	private void NextClipRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		activeIndex++;
		if (activeIndex >= clips.Count)
		{
			buttonPressLerp = 0f;
			buttonSprings[0].spring.springVelocity = buttonAnimTransform.right * 1f;
			buttonSoundRelease.Play(buttonAnimTransform.position);
			staticGrabObject.gameObject.SetActive(value: true);
			active = false;
			return;
		}
		activeClip = clips[activeIndex];
		if (activeClip.clipSounds.Count > 0)
		{
			activeSoundIndex = 0;
			activeSoundTimer = activeClip.clipSounds[activeSoundIndex].time;
		}
		else
		{
			activeSoundIndex = -1;
		}
		if (activeClip.clipTexts.Count > 0)
		{
			activeTextIndexStart = 0;
			activeTextTimerStart = activeClip.clipTexts[activeTextIndexStart].timeStart;
		}
		else
		{
			activeTextIndexStart = -1;
		}
		if ((bool)activeClip.clip)
		{
			animator.CrossFadeInFixedTime(activeClip.clip.name, 0.05f);
		}
		activeTimer = activeClip.time;
	}

	public void ShakeImpulseActor(int _actorIndex)
	{
		actors[_actorIndex].ShakeImpulse(0.75f, 1.5f, 0.5f);
	}

	public void ShakeImpulseActorSmall(int _actorIndex)
	{
		actors[_actorIndex].ShakeImpulse(0.75f, 1.5f, 0f);
	}

	public void ShakeImpulseActorBig(int _actorIndex)
	{
		actors[_actorIndex].ShakeImpulse(2f, 1.5f, 2f);
	}

	public void ParticleImpulseActor(int _actorIndex)
	{
		actors[_actorIndex].ParticleImpulse();
	}

	public void SoundMoveShortImpulseActor(int _actorIndex)
	{
		actors[_actorIndex].SoundMoveShortImpulse();
	}

	public void SoundMoveLongImpulseActor(int _actorIndex)
	{
		actors[_actorIndex].SoundMoveLongImpulse();
	}

	public void SpotLightOn()
	{
		spotlightState = true;
		spotlightLerp = 0f;
		spotlightMesh.material = spotlightMaterialOn;
		spotlightShakeX.Set(0.05f, 0.01f);
		spotlightShakeY.Set(0.05f, 0.01f);
		spotlightShakeZ.Set(0.05f, 0.01f);
		soundSpotlightOn.Play(spotlightTransform.position);
		EnemyDirector.instance.SetInvestigate(buttonAnimTransform.position, 30f);
	}

	public void SpotLightOff()
	{
		spotlightState = false;
		spotlightLerp = 0f;
		spotlightMesh.material = spotlightMaterialOff;
		spotlightShakeX.Set(0.05f, 0.01f);
		spotlightShakeY.Set(0.05f, 0.01f);
		spotlightShakeZ.Set(0.05f, 0.01f);
		soundSpotlightOff.Play(spotlightTransform.position);
	}

	public void SoundCustomPlay(int _soundIndex)
	{
		if (_soundIndex >= 0 && _soundIndex < customSounds.Count)
		{
			customSounds[_soundIndex].sound.Play(customSounds[_soundIndex].soundTransform.position);
		}
	}

	public void DebugRegenerate()
	{
		GameObject gameObject = null;
		AnimatronicScene[] array = UnityEngine.Object.FindObjectsByType<AnimatronicScene>(FindObjectsSortMode.None);
		foreach (AnimatronicScene animatronicScene in array)
		{
			if (animatronicScene.name.Replace("(Clone)", "") == base.name)
			{
				gameObject = animatronicScene.gameObject;
				break;
			}
		}
		if (!(gameObject == null))
		{
			UnityEngine.Object.Instantiate(base.gameObject, gameObject.transform.position, gameObject.transform.rotation);
			UnityEngine.Object.Destroy(gameObject.gameObject);
			Debug.LogWarning("Updated scene!");
		}
	}

	public void DebugPlay()
	{
		AnimatronicScene animatronicScene = null;
		AnimatronicScene[] array = UnityEngine.Object.FindObjectsByType<AnimatronicScene>(FindObjectsSortMode.None);
		foreach (AnimatronicScene animatronicScene2 in array)
		{
			if (animatronicScene2.name.Replace("(Clone)", "") == base.name)
			{
				animatronicScene = animatronicScene2;
				break;
			}
		}
		if (!(animatronicScene == null))
		{
			animatronicScene.Activate();
		}
	}
}
