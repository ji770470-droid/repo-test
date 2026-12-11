using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;

public class TruckHalloweenLighting : MonoBehaviour
{
	private enum LightningState
	{
		Idle = 0,
		Wait = 1,
		Strike = 2
	}

	[Serializable]
	public class LightColor
	{
		public Light light;

		public Color color = Color.white;

		public float intensityMultiplier = 1f;

		[NonSerialized]
		internal Color originalColor;

		[NonSerialized]
		internal float originalIntensity;
	}

	[Serializable]
	public class GlowPool
	{
		public Vector3 position;

		public Vector2 size = new Vector2(10f, 6f);

		[ColorUsage(false, true)]
		public Color color = Color.white;
	}

	public bool lobbyOnly;

	public LightColor[] lightColors = new LightColor[0];

	public Behaviour[] normalHalos = new Behaviour[0];

	public GameObject[] halloweenObjects = new GameObject[0];

	public GameObject[] normalObjects = new GameObject[0];

	public Renderer[] emissionRenderers = new Renderer[0];

	[ColorUsage(false, true)]
	public Color emissionColor = new Color(0.5f, 1.2f, 0.3f);

	public Renderer[] wetRenderers = new Renderer[0];

	public float wetGlossiness = 0.9f;

	public Color wetColor = new Color(0.55f, 0.55f, 0.6f);

	public Shader glowShader;

	public GlowPool[] glowPools = new GlowPool[0];

	public bool overrideFog;

	public Color fogColor = new Color(0.28f, 0.012f, 0.025f);

	public Vector2 fogDistance = new Vector2(18f, 75f);

	public Material fogMaterial;

	public Texture noiseTexture;

	public Light[] fogLights = new Light[0];

	public Color particleColor = new Color(0.35f, 0.44f, 0.33f, 0.12f);

	public Vector3 fogPosition = new Vector3(-25f, 0.5f, 0f);

	public Vector3 fogSize = new Vector3(80f, 1f, 30f);

	public Material skyMaterial;

	[ColorUsage(false, true)]
	public Color ambientColor = new Color(0.3f, 0.29f, 0.28f);

	public bool overrideGrading;

	public float saturation = 6f;

	public float contrast = -8f;

	public float bloomIntensity = 9f;

	public float bloomThreshold = 0.7f;

	public Color vignetteColor = Color.black;

	public float vignetteIntensity = 0.3f;

	public float vignetteSmoothness = 0.85f;

	public Shader lightningShader;

	public float lightningDistance = 170f;

	public float lightningWidth = 4f;

	[ColorUsage(false, true)]
	public Color lightningColor = new Color(0.45f, 1f, 0.3f);

	public float lightningIntroDelay = 0.4f;

	public float lightningIntroPower = 1.6f;

	public float lightningIntroWidth = 1.8f;

	public float lightningIntroShake = 1.5f;

	public Vector2 lightningRepeatTime = new Vector2(10f, 30f);

	public float lightningBackgroundPower = 0.55f;

	public float lightningBackgroundWidth = 0.7f;

	public float lightningBackgroundVolume = 0.45f;

	public Vector2 lightningBackgroundThunderDelay = new Vector2(1.5f, 4f);

	[ColorUsage(false, true)]
	public Color lightningSkyColor = new Color(0.25f, 0.65f, 0.15f);

	[Range(0f, 1f)]
	public float lightningSkyDarken = 0.6f;

	public Color lightningFogColor = new Color(0.1f, 0.28f, 0.06f);

	[ColorUsage(false, true)]
	public Color lightningAmbientColor = new Color(0.2f, 0.5f, 0.12f);

	public Color lightningLightColor = new Color(0.55f, 1f, 0.4f);

	public float lightningLightIntensity = 1.6f;

	public Sound lightningThunder = new Sound
	{
		SpatialBlend = 0f,
		Volume = 0.7f,
		VolumeRandom = 0.1f,
		PitchRandom = 0.08f
	};

	public Sound lightningThunderClose = new Sound
	{
		SpatialBlend = 0f,
		Volume = 0.3f,
		VolumeRandom = 0f,
		PitchRandom = 0.05f
	};

	public Vector2 lightningThunderDelay = new Vector2(0.35f, 0.8f);

	public Vector3 lightningTruckPosition = new Vector3(-24f, 4f, 0f);

	public Light[] lightningWindowLights = new Light[0];

	public float lightningWindowIntensity = 3f;

	private float lightningWindowStrength;

	private Material originalSkyMaterial;

	private Material runtimeSkyMaterial;

	private Camera skyCamera;

	private Skybox cameraSkybox;

	private bool originalSkyboxEnabled;

	private bool skyboxCreated;

	private PostProcessLayer skyPostProcessing;

	private bool originalExcludeSkybox;

	private CameraClearFlags originalClearFlags;

	private Color originalBackgroundColor;

	private TruckLandscapeScroller skyLandscapeScroller;

	private Vector2 forestScroll;

	private bool halloweenActive;

	private bool[] originalHaloStates;

	private bool[] originalHalloweenObjectStates;

	private bool[] originalNormalObjectStates;

	private MaterialPropertyBlock emissionProperties;

	private MaterialPropertyBlock wetProperties;

	private GameObject glowRoot;

	private Material glowMaterial;

	private ParticleSystem fogParticles;

	private ParticleSystemRenderer fogRenderer;

	private MaterialPropertyBlock fogProperties;

	private bool fogLightingSet;

	private readonly Vector4[] fogLightPositions = new Vector4[2];

	private readonly Vector4[] fogLightColors = new Vector4[2];

	private LightningState lightningState;

	private bool lightningStateStart;

	private float lightningStateTimer;

	private float lightningThunderTimer;

	private float lightningFlashStrength;

	private float lightningBoltStrength;

	private float lightningPower;

	private bool lightningIntro;

	private int lightningLineCount;

	private float lightningSeed;

	private Vector3 lightningDirection;

	private readonly float[] lightningStrokeTimes = new float[4];

	private readonly float[] lightningStrokePower = new float[4];

	private LineRenderer[] lightningLines;

	private readonly float[] lightningLineWidths = new float[6];

	private Material lightningMaterial;

	private Light lightningLight;

	private readonly List<AudioSource> lightningThunderSources = new List<AudioSource>();

	private void Update()
	{
		LightingActiveUpdate();
		if (halloweenActive)
		{
			SkyScrollUpdate();
		}
		if (halloweenActive && (bool)fogParticles)
		{
			FogLightingUpdate();
		}
		if (halloweenActive && (bool)lightningShader)
		{
			LightningLogic();
		}
		EnvironmentOverride();
		if (halloweenActive && overrideGrading)
		{
			GradingOverride();
		}
	}

	private void OnDisable()
	{
		LightingRestore();
	}

	private void OnDestroy()
	{
		if ((bool)glowMaterial)
		{
			UnityEngine.Object.Destroy(glowMaterial);
		}
		if ((bool)lightningMaterial)
		{
			UnityEngine.Object.Destroy(lightningMaterial);
		}
	}

	private void LightingActiveUpdate()
	{
		bool flag = (bool)GameManager.instance && (bool)RunManager.instance && (bool)GameDirector.instance && SemiFunc.GameEventIsHalloween();
		if (flag)
		{
			flag = ((!lobbyOnly) ? (SemiFunc.IsMainMenu() || SemiFunc.RunIsLobbyMenu()) : SemiFunc.RunIsLobby());
		}
		if (flag != halloweenActive)
		{
			if (flag)
			{
				LightingEnable();
			}
			else
			{
				LightingRestore();
			}
		}
	}

	private void LightingEnable()
	{
		LightColorsSet();
		ObjectsSet();
		EmissionSet();
		WetSet();
		GlowSet(_active: true);
		FogEnable();
		SkyEnable();
		if ((bool)lightningShader)
		{
			LightningBegin();
		}
		halloweenActive = true;
	}

	private void LightingRestore()
	{
		if (halloweenActive)
		{
			LightColorsRestore();
			ObjectsRestore();
			EmissionRestore();
			WetRestore();
			GlowSet(_active: false);
			LightningStop();
			LightningThunderStop();
			FogStop();
			EnvironmentRestore();
			SkyRestore();
			halloweenActive = false;
		}
	}

	private void LightColorsSet()
	{
		LightColor[] array = lightColors;
		foreach (LightColor lightColor in array)
		{
			if ((bool)lightColor.light)
			{
				lightColor.originalColor = lightColor.light.color;
				lightColor.originalIntensity = lightColor.light.intensity;
				lightColor.light.color = lightColor.color;
				if (lightColor.intensityMultiplier != 1f)
				{
					lightColor.light.intensity *= lightColor.intensityMultiplier;
				}
			}
		}
	}

	private void LightColorsRestore()
	{
		LightColor[] array = lightColors;
		foreach (LightColor lightColor in array)
		{
			if ((bool)lightColor.light)
			{
				lightColor.light.color = lightColor.originalColor;
				if (lightColor.intensityMultiplier != 1f)
				{
					lightColor.light.intensity = lightColor.originalIntensity;
				}
			}
		}
	}

	private void ObjectsSet()
	{
		originalHaloStates = new bool[normalHalos.Length];
		for (int i = 0; i < normalHalos.Length; i++)
		{
			originalHaloStates[i] = normalHalos[i].enabled;
			normalHalos[i].enabled = false;
		}
		originalHalloweenObjectStates = new bool[halloweenObjects.Length];
		for (int j = 0; j < halloweenObjects.Length; j++)
		{
			originalHalloweenObjectStates[j] = halloweenObjects[j].activeSelf;
			halloweenObjects[j].SetActive(value: true);
		}
		originalNormalObjectStates = new bool[normalObjects.Length];
		for (int k = 0; k < normalObjects.Length; k++)
		{
			originalNormalObjectStates[k] = normalObjects[k].activeSelf;
			normalObjects[k].SetActive(value: false);
		}
	}

	private void ObjectsRestore()
	{
		for (int i = 0; i < normalHalos.Length; i++)
		{
			if ((bool)normalHalos[i])
			{
				normalHalos[i].enabled = originalHaloStates[i];
			}
		}
		for (int j = 0; j < halloweenObjects.Length; j++)
		{
			if ((bool)halloweenObjects[j])
			{
				halloweenObjects[j].SetActive(originalHalloweenObjectStates[j]);
			}
		}
		for (int k = 0; k < normalObjects.Length; k++)
		{
			if ((bool)normalObjects[k])
			{
				normalObjects[k].SetActive(originalNormalObjectStates[k]);
			}
		}
	}

	private void EmissionSet()
	{
		if (emissionRenderers.Length != 0)
		{
			if (emissionProperties == null)
			{
				emissionProperties = new MaterialPropertyBlock();
			}
			emissionProperties.Clear();
			emissionProperties.SetColor("_EmissionColor", emissionColor);
			Renderer[] array = emissionRenderers;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].SetPropertyBlock(emissionProperties);
			}
		}
	}

	private void EmissionRestore()
	{
		Renderer[] array = emissionRenderers;
		foreach (Renderer renderer in array)
		{
			if ((bool)renderer)
			{
				renderer.SetPropertyBlock(null);
			}
		}
	}

	private void EnvironmentOverride()
	{
		if (halloweenActive && overrideFog && (bool)EnvironmentDirector.Instance)
		{
			EnvironmentDirector.Instance.OverrideFogColor(fogColor + lightningFogColor * (lightningFlashStrength * lightningPower));
			EnvironmentDirector.Instance.OverrideFogDistance(fogDistance);
			EnvironmentDirector.Instance.FarClipPlaneOverride(Mathf.Max(EnvironmentDirector.Instance.FogEndDistance + 1f, 600f));
			if (!lobbyOnly)
			{
				EnvironmentDirector.Instance.OverrideAmbientColor(ambientColor + lightningAmbientColor * (lightningFlashStrength * lightningPower));
			}
		}
	}

	private void EnvironmentRestore()
	{
		if (overrideFog && (bool)EnvironmentDirector.Instance)
		{
			EnvironmentDirector.Instance.OverrideFogColor(fogColor, 0f);
			EnvironmentDirector.Instance.OverrideFogDistance(fogDistance, 0f);
			EnvironmentDirector.Instance.FarClipPlaneOverride(0f, 0f);
			if (!lobbyOnly)
			{
				EnvironmentDirector.Instance.OverrideAmbientColor(Color.white, 0f);
			}
		}
	}

	private void GradingOverride()
	{
		if ((bool)PostProcessing.Instance)
		{
			PostProcessing.Instance.SaturationOverride(saturation, 3f, 3f, 0.1f, base.gameObject, 1000);
			PostProcessing.Instance.ContrastOverride(contrast, 3f, 3f, 0.1f, base.gameObject, 1000);
			if ((bool)DataDirector.instance && DataDirector.instance.SettingValueFetch(DataDirector.Setting.Bloom) == 1)
			{
				PostProcessing.Instance.BloomOverride(bloomIntensity, bloomThreshold, 3f, 3f, 0.1f, base.gameObject, 1000);
			}
			PostProcessing.Instance.VignetteOverride(vignetteColor, vignetteIntensity, vignetteSmoothness, 3f, 3f, 0.1f, base.gameObject, 1000);
		}
	}

	private void SkyEnable()
	{
		if (!skyMaterial)
		{
			return;
		}
		skyCamera = GameDirector.instance.MainCamera;
		originalClearFlags = skyCamera.clearFlags;
		originalBackgroundColor = skyCamera.backgroundColor;
		if (!skyMaterial.shader || !skyMaterial.shader.isSupported)
		{
			skyCamera.backgroundColor = fogColor;
			skyCamera.clearFlags = CameraClearFlags.Color;
			return;
		}
		cameraSkybox = skyCamera.GetComponent<Skybox>();
		skyboxCreated = !cameraSkybox;
		if (skyboxCreated)
		{
			cameraSkybox = skyCamera.gameObject.AddComponent<Skybox>();
		}
		originalSkyMaterial = cameraSkybox.material;
		originalSkyboxEnabled = cameraSkybox.enabled;
		runtimeSkyMaterial = new Material(skyMaterial);
		runtimeSkyMaterial.SetColor("_FogColor", fogColor);
		if ((bool)noiseTexture)
		{
			runtimeSkyMaterial.SetTexture("_NoiseTex", noiseTexture);
		}
		SkyScrollSetup();
		cameraSkybox.material = runtimeSkyMaterial;
		cameraSkybox.enabled = true;
		skyCamera.clearFlags = CameraClearFlags.Skybox;
		skyPostProcessing = skyCamera.GetComponent<PostProcessLayer>();
		if ((bool)skyPostProcessing)
		{
			originalExcludeSkybox = skyPostProcessing.fog.excludeSkybox;
			skyPostProcessing.fog.excludeSkybox = true;
		}
	}

	private void SkyRestore()
	{
		if (!skyCamera && !runtimeSkyMaterial)
		{
			return;
		}
		if ((bool)cameraSkybox)
		{
			cameraSkybox.material = originalSkyMaterial;
			cameraSkybox.enabled = originalSkyboxEnabled;
			if (skyboxCreated)
			{
				UnityEngine.Object.Destroy(cameraSkybox);
			}
		}
		if ((bool)runtimeSkyMaterial)
		{
			UnityEngine.Object.Destroy(runtimeSkyMaterial);
		}
		if ((bool)skyCamera)
		{
			skyCamera.clearFlags = originalClearFlags;
			skyCamera.backgroundColor = originalBackgroundColor;
		}
		if ((bool)skyPostProcessing)
		{
			skyPostProcessing.fog.excludeSkybox = originalExcludeSkybox;
		}
		skyCamera = null;
		cameraSkybox = null;
		runtimeSkyMaterial = null;
		skyPostProcessing = null;
	}

	private void SkyScrollSetup()
	{
		if (!lobbyOnly)
		{
			skyLandscapeScroller = GetComponentInParent<TruckLandscapeScroller>();
			if (!skyLandscapeScroller)
			{
				skyLandscapeScroller = UnityEngine.Object.FindFirstObjectByType<TruckLandscapeScroller>();
			}
			forestScroll = Vector2.zero;
			runtimeSkyMaterial.SetVector("_ForestScroll", Vector4.zero);
		}
	}

	private void SkyScrollUpdate()
	{
		if (!lobbyOnly && (bool)runtimeSkyMaterial)
		{
			float num = 12f;
			if ((bool)skyLandscapeScroller)
			{
				num *= skyLandscapeScroller.truckSpeed;
			}
			float num2 = num * Time.deltaTime;
			float length = MathF.PI * 2f;
			forestScroll.x = Mathf.Repeat(forestScroll.x + num2 / 600f, length);
			forestScroll.y = Mathf.Repeat(forestScroll.y + num2 / 300f, length);
			runtimeSkyMaterial.SetVector("_ForestScroll", new Vector4(forestScroll.x, forestScroll.y, 0f, 0f));
		}
	}

	private void WetSet()
	{
		if (wetRenderers.Length != 0)
		{
			if (wetProperties == null)
			{
				wetProperties = new MaterialPropertyBlock();
			}
			wetProperties.Clear();
			wetProperties.SetFloat("_Glossiness", wetGlossiness);
			wetProperties.SetColor("_Color", wetColor);
			Renderer[] array = wetRenderers;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].SetPropertyBlock(wetProperties);
			}
		}
	}

	private void WetRestore()
	{
		Renderer[] array = wetRenderers;
		foreach (Renderer renderer in array)
		{
			if ((bool)renderer)
			{
				renderer.SetPropertyBlock(null);
			}
		}
	}

	private void GlowSet(bool _active)
	{
		if ((bool)glowShader && glowPools.Length != 0)
		{
			if (_active && !glowRoot)
			{
				GlowCreate();
			}
			if ((bool)glowRoot)
			{
				glowRoot.SetActive(_active);
			}
		}
	}

	private void GlowCreate()
	{
		glowRoot = new GameObject("halloween road glow");
		glowRoot.transform.SetParent(base.transform, worldPositionStays: false);
		glowRoot.layer = base.gameObject.layer;
		glowMaterial = new Material(glowShader);
		if ((bool)noiseTexture)
		{
			glowMaterial.SetTexture("_NoiseTex", noiseTexture);
		}
		MaterialPropertyBlock materialPropertyBlock = new MaterialPropertyBlock();
		GlowPool[] array = glowPools;
		foreach (GlowPool glowPool in array)
		{
			GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Quad);
			UnityEngine.Object.Destroy(obj.GetComponent<Collider>());
			obj.layer = base.gameObject.layer;
			obj.transform.SetParent(glowRoot.transform, worldPositionStays: false);
			obj.transform.localPosition = glowPool.position;
			obj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
			obj.transform.localScale = new Vector3(glowPool.size.x, glowPool.size.y, 1f);
			MeshRenderer component = obj.GetComponent<MeshRenderer>();
			component.sharedMaterial = glowMaterial;
			component.shadowCastingMode = ShadowCastingMode.Off;
			component.receiveShadows = false;
			materialPropertyBlock.SetColor("_Color", glowPool.color);
			component.SetPropertyBlock(materialPropertyBlock);
		}
	}

	private void FogEnable()
	{
		if ((bool)fogMaterial)
		{
			if (!fogParticles)
			{
				FogCreate();
			}
			fogParticles.gameObject.SetActive(value: true);
			fogParticles.Play();
		}
	}

	private void FogStop()
	{
		if ((bool)fogParticles)
		{
			fogParticles.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			fogParticles.gameObject.SetActive(value: false);
		}
	}

	private void FogCreate()
	{
		GameObject gameObject = new GameObject("halloween fog");
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		gameObject.transform.localPosition = fogPosition;
		gameObject.layer = base.gameObject.layer;
		gameObject.SetActive(value: false);
		fogParticles = gameObject.AddComponent<ParticleSystem>();
		ParticleSystem.MainModule main = fogParticles.main;
		main.loop = true;
		main.prewarm = true;
		main.playOnAwake = false;
		main.duration = 12f;
		main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 12f);
		main.startSpeed = 0f;
		main.startSize = new ParticleSystem.MinMaxCurve(14f, 22f);
		main.startRotation = new ParticleSystem.MinMaxCurve(0f, MathF.PI * 2f);
		main.startColor = particleColor;
		main.maxParticles = 64;
		main.simulationSpace = ParticleSystemSimulationSpace.Local;
		ParticleSystem.EmissionModule emission = fogParticles.emission;
		emission.rateOverTime = 5.5f;
		ParticleSystem.ShapeModule shape = fogParticles.shape;
		shape.shapeType = ParticleSystemShapeType.Box;
		shape.scale = fogSize;
		ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = fogParticles.velocityOverLifetime;
		velocityOverLifetime.enabled = true;
		velocityOverLifetime.space = ParticleSystemSimulationSpace.Local;
		velocityOverLifetime.x = 5f;
		velocityOverLifetime.y = 0.06f;
		velocityOverLifetime.z = 0f;
		ParticleSystem.ColorOverLifetimeModule colorOverLifetime = fogParticles.colorOverLifetime;
		colorOverLifetime.enabled = true;
		Gradient gradient = new Gradient();
		gradient.SetKeys(new GradientColorKey[2]
		{
			new GradientColorKey(Color.white, 0f),
			new GradientColorKey(Color.white, 1f)
		}, new GradientAlphaKey[4]
		{
			new GradientAlphaKey(0f, 0f),
			new GradientAlphaKey(1f, 0.2f),
			new GradientAlphaKey(1f, 0.65f),
			new GradientAlphaKey(0f, 1f)
		});
		colorOverLifetime.color = gradient;
		ParticleSystemRenderer component = fogParticles.GetComponent<ParticleSystemRenderer>();
		component.sharedMaterial = fogMaterial;
		component.shadowCastingMode = ShadowCastingMode.Off;
		component.receiveShadows = false;
		component.maxParticleSize = 1f;
		fogRenderer = component;
		fogProperties = new MaterialPropertyBlock();
		fogLightingSet = false;
		if ((bool)noiseTexture)
		{
			fogProperties.SetTexture("_NoiseTex", noiseTexture);
		}
	}

	private void FogLightingUpdate()
	{
		bool flag = !fogLightingSet;
		for (int i = 0; i < fogLightPositions.Length; i++)
		{
			Light light = ((i < fogLights.Length) ? fogLights[i] : null);
			Vector4 vector = Vector4.zero;
			Vector4 vector2 = Vector4.zero;
			if ((bool)light && light.isActiveAndEnabled)
			{
				Vector3 position = light.transform.position;
				vector = new Vector4(position.x, position.y, position.z, light.range);
				vector2 = light.color * light.intensity;
			}
			if (!fogLightPositions[i].Equals(vector) || !fogLightColors[i].Equals(vector2))
			{
				fogLightPositions[i] = vector;
				fogLightColors[i] = vector2;
				flag = true;
			}
		}
		if (flag)
		{
			fogProperties.SetVectorArray("_FogLightPositions", fogLightPositions);
			fogProperties.SetVectorArray("_FogLightColors", fogLightColors);
			fogRenderer.SetPropertyBlock(fogProperties);
			fogLightingSet = true;
		}
	}

	private void LightningLogic()
	{
		switch (lightningState)
		{
		case LightningState.Wait:
			StateLightningWait();
			break;
		case LightningState.Strike:
			StateLightningStrike();
			break;
		}
	}

	private void LightningStateSet(LightningState _state, float _time = 0f)
	{
		if (lightningState != _state)
		{
			lightningState = _state;
			lightningStateStart = true;
			lightningStateTimer = _time;
		}
	}

	private void StateLightningWait()
	{
		if (GameDirector.instance.currentState != GameDirector.gameState.Main)
		{
			return;
		}
		if (lightningStateTimer <= 0f)
		{
			if (LightningAudioReady())
			{
				LightningStateSet(LightningState.Strike);
			}
		}
		else
		{
			lightningStateTimer -= Time.deltaTime;
		}
	}

	private void StateLightningStrike()
	{
		if (lightningStateStart)
		{
			lightningStateStart = false;
			if (!LightningStrikeStart())
			{
				LightningStop();
				LightningStateSet(LightningState.Wait, 2f);
				return;
			}
		}
		LightningFlashUpdate();
		LightningImpactTick();
		LightningThunderTick();
		LightningVisualsUpdate();
		if (lightningStateTimer > lightningStrokeTimes[lightningStrokeTimes.Length - 1] + 1.2f && lightningThunderTimer <= 0f)
		{
			LightningStrikeEnd();
		}
		else
		{
			lightningStateTimer += Time.deltaTime;
		}
	}

	private bool LightningBackgroundAllowed()
	{
		if (lobbyOnly)
		{
			return SemiFunc.RunIsLobby();
		}
		if (!SemiFunc.IsMainMenu())
		{
			return SemiFunc.RunIsLobbyMenu();
		}
		return true;
	}

	private void LightningBegin()
	{
		LightningAudioLoad();
		lightningIntro = SemiFunc.IsMainMenu() && DataDirector.instance.SettingValueFetch(DataDirector.Setting.RunsPlayed) > 0;
		if (lightningIntro)
		{
			LightningStateSet(LightningState.Wait, lightningIntroDelay);
		}
		else if (LightningBackgroundAllowed())
		{
			LightningStateSet(LightningState.Wait, UnityEngine.Random.Range(lightningRepeatTime.x, lightningRepeatTime.y));
		}
	}

	private bool LightningStrikeStart()
	{
		if (lightningLines == null)
		{
			LightningLinesCreate();
		}
		if (!((!lobbyOnly) ? (lightningIntro ? LightningIntroBoltCreate() : LightningBackgroundBoltCreate()) : LightningLobbyBoltCreate((UnityEngine.Random.value < 0.5f) ? (-1f) : 1f)))
		{
			return false;
		}
		lightningPower = (lightningIntro ? lightningIntroPower : lightningBackgroundPower);
		Vector2 vector = (lightningIntro ? lightningThunderDelay : lightningBackgroundThunderDelay);
		lightningThunderTimer = UnityEngine.Random.Range(vector.x, vector.y);
		LightningStrokesPick();
		return true;
	}

	private void LightningStrikeEnd()
	{
		LightningStop();
		lightningIntro = false;
		if (LightningBackgroundAllowed())
		{
			LightningStateSet(LightningState.Wait, UnityEngine.Random.Range(lightningRepeatTime.x, lightningRepeatTime.y));
		}
	}

	private void LightningStop()
	{
		lightningState = LightningState.Idle;
		lightningThunderTimer = 0f;
		lightningFlashStrength = 0f;
		lightningBoltStrength = 0f;
		lightningWindowStrength = 0f;
		LightningWindowLightsSet();
		if ((bool)runtimeSkyMaterial)
		{
			runtimeSkyMaterial.SetColor("_FlashColor", Color.clear);
		}
		if ((bool)runtimeSkyMaterial)
		{
			runtimeSkyMaterial.SetFloat("_FlashDarken", 0f);
		}
		if ((bool)lightningLight)
		{
			lightningLight.enabled = false;
		}
		if (lightningLines == null)
		{
			return;
		}
		LineRenderer[] array = lightningLines;
		foreach (LineRenderer lineRenderer in array)
		{
			if ((bool)lineRenderer)
			{
				lineRenderer.enabled = false;
			}
		}
	}

	private void LightningStrokesPick()
	{
		lightningSeed = UnityEngine.Random.Range(0f, 1000f);
		lightningStrokeTimes[0] = 0.12f;
		lightningStrokePower[0] = 1f;
		lightningStrokeTimes[1] = lightningStrokeTimes[0] + UnityEngine.Random.Range(0.06f, 0.1f);
		lightningStrokePower[1] = UnityEngine.Random.Range(0.55f, 0.8f);
		lightningStrokeTimes[2] = lightningStrokeTimes[1] + UnityEngine.Random.Range(0.12f, 0.2f);
		lightningStrokePower[2] = UnityEngine.Random.Range(0.85f, 1f);
		lightningStrokeTimes[3] = lightningStrokeTimes[2] + UnityEngine.Random.Range(0.08f, 0.14f);
		lightningStrokePower[3] = UnityEngine.Random.Range(0.3f, 0.5f);
		if (!lightningIntro && UnityEngine.Random.value < 0.5f)
		{
			lightningStrokePower[2] *= 0.4f;
		}
	}

	private void LightningFlashUpdate()
	{
		if (SemiFunc.Photosensitivity())
		{
			lightningFlashStrength = 0f;
			lightningBoltStrength = 0f;
			return;
		}
		float num = lightningStateTimer;
		float num2 = 0f;
		float num3 = 0f;
		if (num < lightningStrokeTimes[0])
		{
			num2 = Mathf.PerlinNoise(num * 60f, lightningSeed) * 0.18f;
		}
		for (int i = 0; i < lightningStrokeTimes.Length; i++)
		{
			float num4 = num - lightningStrokeTimes[i];
			if (!(num4 < 0f))
			{
				float num5 = lightningStrokePower[i] * Mathf.Clamp01(num4 / 0.012f);
				float num6 = Mathf.Exp((0f - num4) / 0.06f) + Mathf.Exp((0f - num4) / 0.35f) * 0.15f;
				float num7 = Mathf.SmoothStep(0f, 1f, num4 / 0.04f);
				float num8 = Mathf.Exp((0f - num4) / 0.2f) * 0.75f + Mathf.Exp((0f - num4) / 0.8f) * 0.25f;
				num2 = Mathf.Max(num2, num5 * num6);
				num3 = Mathf.Max(num3, lightningStrokePower[i] * num7 * num8);
			}
		}
		float num9 = lightningStrokeTimes[lightningStrokeTimes.Length - 1];
		float num10 = 1f - Mathf.InverseLerp(num9 + 0.6f, num9 + 1.2f, num);
		float num11 = Mathf.Lerp(0.7f, 1.15f, Mathf.PerlinNoise(num * 75f, lightningSeed + 17f));
		lightningFlashStrength = num2 * num11;
		lightningBoltStrength = num3 * num10 * Mathf.Lerp(0.75f, 1.1f, Mathf.PerlinNoise(num * 50f, lightningSeed + 29f));
	}

	private void LightningImpactTick()
	{
		if (lightningIntro && !SemiFunc.Photosensitivity())
		{
			float num = lightningStrokeTimes[0];
			if (lightningStateTimer < num && lightningStateTimer + Time.deltaTime >= num)
			{
				GameDirector.instance.CameraImpact.Shake(lightningIntroShake * 0.3f, 0.1f);
			}
		}
	}

	private void LightningVisualsUpdate()
	{
		float num = Mathf.Clamp01(lightningBoltStrength * 1.5f);
		float num2 = ((lightningStateTimer < lightningStrokeTimes[1]) ? 1f : 0.5f);
		Color color = new Color(lightningColor.r, lightningColor.g, lightningColor.b, Mathf.Min(lightningPower * 1.4f, 1f));
		for (int i = 0; i < lightningLines.Length; i++)
		{
			LineRenderer obj = lightningLines[i];
			float num3 = ((i == 0) ? num : (num * num2));
			if (i >= lightningLineCount)
			{
				num3 = 0f;
			}
			obj.widthMultiplier = lightningLineWidths[i] * num3;
			obj.startColor = color;
			obj.endColor = color;
			obj.enabled = num3 > 0.02f;
		}
		lightningLight.intensity = lightningLightIntensity * lightningFlashStrength * lightningPower;
		lightningLight.enabled = lightningFlashStrength > 0.01f;
		if (lobbyOnly)
		{
			LightningWindowLightsUpdate();
		}
		if ((bool)runtimeSkyMaterial)
		{
			LightningSkyUpdate();
		}
	}

	private void LightningWindowLightsUpdate()
	{
		float num = ((lightningFlashStrength > lightningWindowStrength) ? 12f : 2.5f);
		lightningWindowStrength = Mathf.MoveTowards(lightningWindowStrength, lightningFlashStrength, num * Time.deltaTime);
		if (SemiFunc.Photosensitivity())
		{
			lightningWindowStrength = 0f;
		}
		LightningWindowLightsSet();
	}

	private void LightningWindowLightsSet()
	{
		Light[] array = lightningWindowLights;
		foreach (Light light in array)
		{
			if ((bool)light)
			{
				light.intensity = lightningWindowIntensity * lightningWindowStrength * lightningPower;
				light.enabled = lightningWindowStrength > 0.01f;
			}
		}
	}

	private void LightningSkyUpdate()
	{
		float num = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, lightningFlashStrength));
		float num2 = Mathf.Lerp(0.4f, 1.3f, Mathf.PerlinNoise(lightningStateTimer * 110f, lightningSeed + 41f));
		float num3 = lightningFlashStrength * (1f - num) * num2 * lightningPower;
		runtimeSkyMaterial.SetColor("_FlashColor", new Color(lightningSkyColor.r, lightningSkyColor.g, lightningSkyColor.b, num3));
		runtimeSkyMaterial.SetFloat("_FlashDarken", num * lightningSkyDarken * Mathf.Min(lightningPower, 1f));
	}

	private bool LightningIntroBoltCreate()
	{
		float num = UnityEngine.Random.Range(48f, 64f);
		Vector2 start = new Vector2((0f - num) * 0.5f + UnityEngine.Random.Range(-4f, 4f), UnityEngine.Random.Range(4f, 7f));
		LightningBoltCreate(_end: new Vector2(start.x + num, UnityEngine.Random.Range(-3f, 0f)), _start: start, _branchBottom: -14f, _branchTop: -9f, _lineCount: lightningLines.Length, _width: lightningIntroWidth);
		return true;
	}

	private bool LightningBackgroundBoltCreate()
	{
		Camera mainCamera = GameDirector.instance.MainCamera;
		float num = Mathf.Asin(Mathf.Clamp(mainCamera.transform.forward.y, -1f, 1f)) * 57.29578f;
		float num2 = mainCamera.fieldOfView * 0.5f;
		float num3 = num2 - 1.5f;
		float num4 = Mathf.Max(0f - num2 + 2f, 4f - num);
		if (num3 - num4 < 5f)
		{
			return false;
		}
		Vector2 start = new Vector2(UnityEngine.Random.Range(-24f, 14f), num3 - UnityEngine.Random.Range(0f, 3f));
		LightningBoltCreate(_end: new Vector2(start.x + UnityEngine.Random.Range(6f, 14f), Mathf.Max(start.y - UnityEngine.Random.Range(2f, 5f), num4 + 2f)), _start: start, _branchBottom: num4, _branchTop: num4 + 2f, _lineCount: 3, _width: lightningBackgroundWidth);
		return true;
	}

	private bool LightningLobbyBoltCreate(float _side)
	{
		Vector3 vector = base.transform.TransformPoint(lightningTruckPosition);
		Quaternion view = Quaternion.LookRotation(base.transform.forward * _side, base.transform.up);
		Vector2 start = new Vector2(UnityEngine.Random.Range(-8f, 8f), UnityEngine.Random.Range(25f, 40f));
		LightningBoltCreate(_end: new Vector2(start.x + UnityEngine.Random.Range(-6f, 6f), UnityEngine.Random.Range(1f, 5f)), _start: start, _branchBottom: 0f, _branchTop: 12f, _lineCount: 3, _width: lightningBackgroundWidth, _origin: vector, _view: view);
		Vector3 normalized = Vector3.ProjectOnPlane(lightningDirection, base.transform.up).normalized;
		lightningLight.transform.position = vector + normalized * 28f + base.transform.up * 10f;
		lightningLight.transform.rotation = Quaternion.LookRotation(vector - lightningLight.transform.position, base.transform.up);
		return true;
	}

	private void LightningBoltCreate(Vector2 _start, Vector2 _end, float _branchBottom, float _branchTop, int _lineCount, float _width)
	{
		Transform transform = GameDirector.instance.MainCamera.transform;
		Quaternion view = Quaternion.LookRotation(transform.forward, Vector3.up);
		LightningBoltCreate(_start, _end, _branchBottom, _branchTop, _lineCount, _width, transform.position, view);
	}

	private void LightningBoltCreate(Vector2 _start, Vector2 _end, float _branchBottom, float _branchTop, int _lineCount, float _width, Vector3 _origin, Quaternion _view)
	{
		Vector2[] array = LightningPathCreate(_start, _end, 0.3f, (Vector2.Distance(_start, _end) > 36f) ? 64 : 32);
		LightningLineSet(0, array, _origin, _view, _width);
		lightningLineCount = _lineCount;
		for (int i = 1; i < _lineCount; i++)
		{
			float num = ((float)i - 1f) / ((float)_lineCount - 1f);
			Vector2 start = array[Mathf.RoundToInt(Mathf.Lerp((float)array.Length * 0.12f, (float)array.Length * 0.9f, Mathf.Clamp01(num + UnityEngine.Random.Range(0f, 0.2f))))];
			LightningLineSet(i, LightningPathCreate(_end: new Vector2(start.x + UnityEngine.Random.Range(-6f, 6f), UnityEngine.Random.Range(_branchBottom, _branchTop)), _start: start, _roughness: 0.4f), _origin, _view, _width * 0.6f);
		}
		Vector2 vector = (_start + _end) * 0.5f;
		lightningDirection = _view * Quaternion.Euler(0f - vector.y, vector.x, 0f) * Vector3.forward;
		lightningLight.transform.rotation = Quaternion.LookRotation(Vector3.down - lightningDirection * 0.5f);
		if ((bool)runtimeSkyMaterial)
		{
			runtimeSkyMaterial.SetVector("_FlashDirection", lightningDirection);
		}
	}

	private Vector2[] LightningPathCreate(Vector2 _start, Vector2 _end, float _roughness, int _segments = 32)
	{
		Vector2[] array = new Vector2[_segments + 1];
		array[0] = _start;
		array[_segments] = _end;
		for (int num = _segments / 2; num >= 1; num /= 2)
		{
			for (int i = num; i < _segments; i += num * 2)
			{
				Vector2 vector = array[i - num];
				Vector2 vector2 = array[i + num];
				Vector2 vector3 = new Vector2(vector.y - vector2.y, vector2.x - vector.x);
				vector3 = Vector2.ClampMagnitude(vector3, 28f);
				array[i] = (vector + vector2) * 0.5f + vector3 * UnityEngine.Random.Range(0f - _roughness, _roughness);
			}
		}
		return array;
	}

	private void LightningLineSet(int _lineIndex, Vector2[] _points, Vector3 _origin, Quaternion _view, float _width)
	{
		LineRenderer lineRenderer = lightningLines[_lineIndex];
		lineRenderer.positionCount = _points.Length;
		lightningLineWidths[_lineIndex] = lightningWidth * _width;
		for (int i = 0; i < _points.Length; i++)
		{
			Vector3 vector = _view * Quaternion.Euler(0f - _points[i].y, _points[i].x, 0f) * Vector3.forward;
			lineRenderer.SetPosition(i, _origin + vector * lightningDistance);
		}
	}

	private void LightningLinesCreate()
	{
		lightningMaterial = new Material(lightningShader);
		Transform transform = new GameObject("halloween lightning").transform;
		transform.SetParent(base.transform, worldPositionStays: false);
		lightningLines = new LineRenderer[6];
		for (int i = 0; i < lightningLines.Length; i++)
		{
			LineRenderer lineRenderer = new GameObject("bolt").AddComponent<LineRenderer>();
			lineRenderer.transform.SetParent(transform, worldPositionStays: false);
			lineRenderer.useWorldSpace = true;
			lineRenderer.sharedMaterial = lightningMaterial;
			lineRenderer.textureMode = LineTextureMode.Stretch;
			lineRenderer.alignment = LineAlignment.View;
			lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
			lineRenderer.receiveShadows = false;
			lineRenderer.lightProbeUsage = LightProbeUsage.Off;
			lineRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
			lineRenderer.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, (i == 0) ? 0.6f : 0.15f);
			lineRenderer.enabled = false;
			lightningLines[i] = lineRenderer;
		}
		lightningLight = new GameObject("halloween lightning light").AddComponent<Light>();
		lightningLight.transform.SetParent(transform, worldPositionStays: false);
		lightningLight.type = LightType.Directional;
		lightningLight.shadows = LightShadows.None;
		lightningLight.color = lightningLightColor;
		lightningLight.enabled = false;
		if (lobbyOnly)
		{
			lightningLight.type = LightType.Spot;
			lightningLight.range = 80f;
			lightningLight.spotAngle = 95f;
			lightningLight.innerSpotAngle = 60f;
			lightningLight.shadows = LightShadows.Soft;
			lightningLight.shadowResolution = LightShadowResolution.Low;
		}
	}

	private void LightningAudioLoad()
	{
		AudioClip[] sounds = lightningThunder.Sounds;
		foreach (AudioClip audioClip in sounds)
		{
			if ((bool)audioClip && audioClip.loadState == AudioDataLoadState.Unloaded)
			{
				audioClip.LoadAudioData();
			}
		}
		sounds = lightningThunderClose.Sounds;
		foreach (AudioClip audioClip2 in sounds)
		{
			if ((bool)audioClip2 && audioClip2.loadState == AudioDataLoadState.Unloaded)
			{
				audioClip2.LoadAudioData();
			}
		}
	}

	private bool LightningAudioReady()
	{
		AudioClip[] sounds = lightningThunder.Sounds;
		foreach (AudioClip clip in sounds)
		{
			if (!LightningClipReady(clip))
			{
				return false;
			}
		}
		sounds = lightningThunderClose.Sounds;
		foreach (AudioClip clip2 in sounds)
		{
			if (!LightningClipReady(clip2))
			{
				return false;
			}
		}
		return true;
	}

	private bool LightningClipReady(AudioClip _clip)
	{
		if (!_clip)
		{
			return true;
		}
		if (_clip.loadState == AudioDataLoadState.Unloaded)
		{
			_clip.LoadAudioData();
		}
		if (_clip.loadState != AudioDataLoadState.Loaded)
		{
			return _clip.loadState == AudioDataLoadState.Failed;
		}
		return true;
	}

	private void LightningThunderTick()
	{
		if (lightningThunderTimer <= 0f)
		{
			return;
		}
		lightningThunderTimer -= Time.deltaTime;
		if (lightningThunderTimer > 0f)
		{
			return;
		}
		Vector3 position = GameDirector.instance.MainCamera.transform.position;
		if (lobbyOnly)
		{
			position = lightningLight.transform.position;
		}
		if (lightningIntro)
		{
			LightningThunderPlay(lightningThunder, position, 0.5f);
			LightningThunderPlay(lightningThunderClose, position, 0.5f);
			if (!SemiFunc.Photosensitivity())
			{
				GameDirector.instance.CameraShake.Shake(lightningIntroShake, 0.8f);
			}
		}
		else
		{
			LightningThunderPlay(lightningThunder, position, lightningBackgroundVolume);
		}
	}

	private void LightningThunderPlay(Sound _sound, Vector3 _position, float _volume)
	{
		lightningThunderSources.RemoveAll((AudioSource _entry) => !_entry || !_entry.isPlaying);
		AudioManager.AudioType type = _sound.Type;
		float spatialBlend = _sound.SpatialBlend;
		if (lobbyOnly && SemiFunc.RunIsLobby())
		{
			_sound.Type = AudioManager.AudioType.Global;
			_sound.SpatialBlend = 1f;
		}
		try
		{
			AudioSource audioSource = _sound.Play(_position, _volume);
			if ((bool)audioSource)
			{
				lightningThunderSources.Add(audioSource);
			}
		}
		finally
		{
			_sound.Type = type;
			_sound.SpatialBlend = spatialBlend;
		}
	}

	private void LightningThunderStop()
	{
		foreach (AudioSource lightningThunderSource in lightningThunderSources)
		{
			if ((bool)lightningThunderSource)
			{
				lightningThunderSource.Stop();
			}
		}
		lightningThunderSources.Clear();
	}
}
