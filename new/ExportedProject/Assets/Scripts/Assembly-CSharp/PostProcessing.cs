using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

public class PostProcessing : MonoBehaviour
{
	public static PostProcessing Instance;

	private bool setupDone;

	public PostProcessVolume volume;

	internal Grain grain;

	private float grainDisableTimer;

	internal Bloom bloom;

	private float bloomDisableTimer;

	private float bloomIntensity;

	private float bloomThreshold;

	internal ColorGrading colorGrading;

	private float colorGradingSaturation;

	private float colorGradingContrast;

	internal Vignette vignette;

	private Color vignetteColor;

	private float vignetteIntensity;

	private float vignetteSmoothness;

	internal MotionBlur motionBlur;

	internal LensDistortion lensDistortion;

	private float lensDistortionIntensity;

	internal ChromaticAberration chromaticAberration;

	public AnimationCurve introCurve;

	public float introSpeed;

	private float introLerp;

	private float motionBlurDefault;

	private float bloomDefault;

	private float grainIntensityDefault;

	private float grainSizeDefault;

	[Space]
	private bool lensDistortionOverrideActive;

	private float lensDistortionOverrideLerp;

	private float lensDistortionOverrideTimer;

	private float lensDistortionOverrideSpeedIn;

	private float lensDistortionOverrideSpeedOut;

	private float lensDistortionOverrideIntensity;

	private GameObject lensDistortionOverrideObject;

	private bool vignetteOverrideActive;

	private float vignetteOverrideLerp;

	private float vignetteOverrideTimer;

	private float vignetteOverrideSpeedIn;

	private float vignetteOverrideSpeedOut;

	private Color vignetteOverrideColor;

	private float vignetteOverrideIntensity;

	private float vignetteOverrideSmoothness;

	private GameObject vignetteOverrideObject;

	private int vignetteOverridePriority = 999;

	private bool saturationOverrideActive;

	private float saturationOverrideLerp;

	private float saturationOverrideTimer;

	private float saturationOverrideSpeedIn;

	private float saturationOverrideSpeedOut;

	private float saturationOverrideAmount;

	private GameObject saturationOverrideObject;

	private int saturationOverridePriority = 999;

	private bool contrastOverrideActive;

	private float contrastOverrideLerp;

	private float contrastOverrideTimer;

	private float contrastOverrideSpeedIn;

	private float contrastOverrideSpeedOut;

	private float contrastOverrideAmount;

	private GameObject contrastOverrideObject;

	private int contrastOverridePriority = 999;

	private bool grainIntensityOverrideActive;

	private float grainIntensityOverrideLerp;

	private float grainIntensityOverrideTimer;

	private float grainIntensityOverrideSpeedIn;

	private float grainIntensityOverrideSpeedOut;

	private float grainIntensityOverrideAmount;

	private GameObject grainIntensityOverrideObject;

	private bool bloomOverrideActive;

	private float bloomOverrideLerp;

	private float bloomOverrideTimer;

	private float bloomOverrideSpeedIn;

	private float bloomOverrideSpeedOut;

	private float bloomOverrideIntensity;

	private float bloomOverrideThreshold;

	private GameObject bloomOverrideObject;

	private int bloomOverridePriority = 999;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		Instance = null;
	}

	private void Awake()
	{
		Instance = this;
		volume.profile.TryGetSettings<Grain>(out grain);
		grainSizeDefault = grain.size.value;
		grainIntensityDefault = grain.intensity.value;
		grain.intensity.value = 1f;
		volume.profile.TryGetSettings<MotionBlur>(out motionBlur);
		motionBlurDefault = motionBlur.shutterAngle.value;
		volume.profile.TryGetSettings<LensDistortion>(out lensDistortion);
		volume.profile.TryGetSettings<Bloom>(out bloom);
		volume.profile.TryGetSettings<ColorGrading>(out colorGrading);
		volume.profile.TryGetSettings<Vignette>(out vignette);
		volume.profile.TryGetSettings<ChromaticAberration>(out chromaticAberration);
	}

	private void Update()
	{
		if (!setupDone)
		{
			return;
		}
		float value = lensDistortionIntensity;
		if (lensDistortionOverrideActive)
		{
			value = Mathf.Lerp(value, lensDistortionOverrideIntensity, lensDistortionOverrideLerp);
			if (lensDistortionOverrideTimer > 0f)
			{
				lensDistortionOverrideLerp += lensDistortionOverrideSpeedIn * Time.deltaTime;
				lensDistortionOverrideLerp = Mathf.Clamp01(lensDistortionOverrideLerp);
				lensDistortionOverrideTimer -= Time.deltaTime;
			}
			else
			{
				lensDistortionOverrideLerp -= lensDistortionOverrideSpeedOut * Time.deltaTime;
				if (lensDistortionOverrideLerp <= 0f)
				{
					lensDistortionOverrideActive = false;
					lensDistortionOverrideLerp = 0f;
				}
			}
		}
		lensDistortion.intensity.value = value;
		Color value2 = vignetteColor;
		float value3 = vignetteIntensity;
		float value4 = vignetteSmoothness;
		if (vignetteOverrideActive)
		{
			if (vignetteOverrideTimer > 0f)
			{
				value2 = Color.Lerp(value2, vignetteOverrideColor, vignetteOverrideLerp);
				value3 = Mathf.Lerp(value3, vignetteOverrideIntensity, vignetteOverrideLerp);
				value4 = Mathf.Lerp(value4, vignetteOverrideSmoothness, vignetteOverrideLerp);
				vignetteOverrideLerp += vignetteOverrideSpeedIn * Time.deltaTime;
				vignetteOverrideLerp = Mathf.Clamp01(vignetteOverrideLerp);
				vignetteOverrideTimer -= Time.deltaTime;
			}
			else
			{
				value2 = Color.Lerp(value2, vignetteOverrideColor, vignetteOverrideLerp);
				value3 = Mathf.Lerp(value3, vignetteOverrideIntensity, vignetteOverrideLerp);
				value4 = Mathf.Lerp(value4, vignetteOverrideSmoothness, vignetteOverrideLerp);
				vignetteOverrideLerp -= vignetteOverrideSpeedOut * Time.deltaTime;
				if (vignetteOverrideLerp <= 0f)
				{
					vignetteOverrideActive = false;
					vignetteOverrideLerp = 0f;
				}
			}
		}
		vignette.color.value = value2;
		vignette.intensity.value = value3;
		vignette.smoothness.value = value4;
		if (saturationOverrideActive)
		{
			if (saturationOverrideTimer > 0f)
			{
				colorGrading.saturation.value = Mathf.Lerp(colorGradingSaturation, saturationOverrideAmount, saturationOverrideLerp);
				saturationOverrideLerp += saturationOverrideSpeedIn * Time.deltaTime;
				saturationOverrideLerp = Mathf.Clamp01(saturationOverrideLerp);
				saturationOverrideTimer -= Time.deltaTime;
			}
			else
			{
				colorGrading.saturation.value = Mathf.Lerp(colorGradingSaturation, saturationOverrideAmount, saturationOverrideLerp);
				saturationOverrideLerp -= saturationOverrideSpeedOut * Time.deltaTime;
				if (saturationOverrideLerp <= 0f)
				{
					colorGrading.saturation.value = colorGradingSaturation;
					saturationOverrideActive = false;
					saturationOverrideLerp = 0f;
				}
			}
		}
		if (contrastOverrideActive)
		{
			if (contrastOverrideTimer > 0f)
			{
				colorGrading.contrast.value = Mathf.Lerp(colorGradingContrast, contrastOverrideAmount, contrastOverrideLerp);
				contrastOverrideLerp += contrastOverrideSpeedIn * Time.deltaTime;
				contrastOverrideLerp = Mathf.Clamp01(contrastOverrideLerp);
				contrastOverrideTimer -= Time.deltaTime;
			}
			else
			{
				colorGrading.contrast.value = Mathf.Lerp(colorGradingContrast, contrastOverrideAmount, contrastOverrideLerp);
				contrastOverrideLerp -= contrastOverrideSpeedOut * Time.deltaTime;
				if (contrastOverrideLerp <= 0f)
				{
					colorGrading.contrast.value = colorGradingContrast;
					contrastOverrideActive = false;
					contrastOverrideLerp = 0f;
				}
			}
		}
		float value5 = bloomIntensity;
		float value6 = bloomThreshold;
		if (bloomOverrideActive)
		{
			if (!bloom.active)
			{
				bloom.active = true;
			}
			value5 = Mathf.Lerp(value5, bloomOverrideIntensity, bloomOverrideLerp);
			value6 = Mathf.Lerp(value6, bloomOverrideThreshold, bloomOverrideLerp);
			if (bloomOverrideTimer > 0f)
			{
				bloomOverrideLerp += bloomOverrideSpeedIn * Time.deltaTime;
				bloomOverrideLerp = Mathf.Clamp01(bloomOverrideLerp);
				bloomOverrideTimer -= Time.deltaTime;
			}
			else
			{
				bloomOverrideLerp -= bloomOverrideSpeedOut * Time.deltaTime;
				if (bloomOverrideLerp <= 0f)
				{
					if (DataDirector.instance.SettingValueFetch(DataDirector.Setting.Bloom) == 0)
					{
						bloom.active = false;
					}
					bloomOverrideActive = false;
					bloomOverrideLerp = 0f;
				}
			}
		}
		bloom.intensity.value = value5;
		bloom.threshold.value = value6;
		if (bloomDisableTimer > 0f)
		{
			bloomDisableTimer -= Time.deltaTime;
			if (bloomDisableTimer <= 0f && DataDirector.instance.SettingValueFetch(DataDirector.Setting.Bloom) == 1)
			{
				bloom.active = true;
			}
		}
		if (grainIntensityOverrideActive)
		{
			if (grainIntensityOverrideTimer > 0f)
			{
				grain.intensity.value = Mathf.Lerp(grainIntensityDefault, grainIntensityOverrideAmount, grainIntensityOverrideLerp);
				grainIntensityOverrideLerp += grainIntensityOverrideSpeedIn * Time.deltaTime;
				grainIntensityOverrideLerp = Mathf.Clamp01(grainIntensityOverrideLerp);
				grainIntensityOverrideTimer -= Time.deltaTime;
			}
			else
			{
				grain.intensity.value = Mathf.Lerp(grainIntensityDefault, grainIntensityOverrideAmount, grainIntensityOverrideLerp);
				grainIntensityOverrideLerp -= grainIntensityOverrideSpeedOut * Time.deltaTime;
				if (grainIntensityOverrideLerp <= 0f)
				{
					grain.intensity.value = grainIntensityDefault;
					grainIntensityOverrideActive = false;
					grainIntensityOverrideLerp = 0f;
				}
			}
		}
		if (grainDisableTimer > 0f)
		{
			grainDisableTimer -= Time.deltaTime;
			if (grainDisableTimer <= 0f && DataDirector.instance.SettingValueFetch(DataDirector.Setting.Grain) == 1)
			{
				grain.active = true;
			}
		}
	}

	public void SpectateSet()
	{
		motionBlur.shutterAngle.value = 1f;
	}

	public void SpectateReset()
	{
		motionBlur.shutterAngle.value = motionBlurDefault;
	}

	public void Setup()
	{
		colorGrading.temperature.value = LevelGenerator.Instance.Level.ColorTemperature;
		colorGrading.colorFilter.value = LevelGenerator.Instance.Level.ColorFilter;
		colorGradingSaturation = colorGrading.saturation.value;
		colorGradingContrast = colorGrading.contrast.value;
		bloom.intensity.value = LevelGenerator.Instance.Level.BloomIntensity;
		bloomIntensity = bloom.intensity.value;
		bloom.threshold.value = LevelGenerator.Instance.Level.BloomThreshold;
		bloomThreshold = bloom.threshold.value;
		lensDistortion.intensity.value = LevelGenerator.Instance.Level.LensDistortionIntensity;
		lensDistortionIntensity = lensDistortion.intensity.value;
		vignette.color.value = LevelGenerator.Instance.Level.VignetteColor;
		vignetteColor = vignette.color.value;
		vignette.intensity.value = LevelGenerator.Instance.Level.VignetteIntensity;
		vignetteIntensity = vignette.intensity.value;
		vignette.smoothness.value = LevelGenerator.Instance.Level.VignetteSmoothness;
		vignetteSmoothness = vignette.smoothness.value;
		StartCoroutine(Intro());
		setupDone = true;
	}

	private IEnumerator Intro()
	{
		while (GameDirector.instance.currentState < GameDirector.gameState.Main)
		{
			yield return new WaitForSeconds(0.1f);
		}
		while (introLerp < 1f)
		{
			grain.intensity.value = Mathf.Lerp(0.8f, grainIntensityDefault, introCurve.Evaluate(introLerp));
			grain.size.value = Mathf.Lerp(1.5f, grainSizeDefault, introCurve.Evaluate(introLerp));
			introLerp += introSpeed * Time.deltaTime;
			yield return null;
		}
	}

	public void LensDistortionOverride(float _intensity, float _speedIn, float _speedOut, float _time, GameObject _obj)
	{
		if (!lensDistortionOverrideActive || !(_obj != lensDistortionOverrideObject))
		{
			lensDistortionOverrideActive = true;
			lensDistortionOverrideObject = _obj;
			lensDistortionOverrideTimer = _time;
			lensDistortionOverrideSpeedIn = _speedIn;
			lensDistortionOverrideSpeedOut = _speedOut;
			lensDistortionOverrideIntensity = _intensity;
		}
	}

	public void VignetteOverride(Color _color, float _intensity, float _smoothness, float _speedIn, float _speedOut, float _time, GameObject _obj, int _priority = 999)
	{
		if (!vignetteOverrideActive || (_priority <= vignetteOverridePriority && (_priority != vignetteOverridePriority || !(_obj != vignetteOverrideObject))))
		{
			_smoothness = Mathf.Clamp01(_smoothness);
			vignetteOverrideActive = true;
			vignetteOverrideObject = _obj;
			vignetteOverridePriority = _priority;
			vignetteOverrideTimer = _time;
			vignetteOverrideSpeedIn = _speedIn;
			vignetteOverrideSpeedOut = _speedOut;
			vignetteOverrideColor = _color;
			vignetteOverrideIntensity = _intensity;
			vignetteOverrideSmoothness = _smoothness;
		}
	}

	public void BloomOverride(float _intensity, float _threshold, float _speedIn, float _speedOut, float _time, GameObject _obj, int _priority = 999)
	{
		if (!bloomOverrideActive || (_priority <= bloomOverridePriority && (_priority != bloomOverridePriority || !(_obj != bloomOverrideObject))))
		{
			_threshold = Mathf.Clamp01(_threshold);
			bloomOverrideActive = true;
			bloomOverrideObject = _obj;
			bloomOverridePriority = _priority;
			bloomOverrideTimer = _time;
			bloomOverrideSpeedIn = _speedIn;
			bloomOverrideSpeedOut = _speedOut;
			bloomOverrideIntensity = _intensity;
			bloomOverrideThreshold = _threshold;
		}
	}

	public void SaturationOverride(float _amount, float _speedIn, float _speedOut, float _time, GameObject _obj, int _priority = 999)
	{
		if (!saturationOverrideActive || (_priority <= saturationOverridePriority && (_priority != saturationOverridePriority || !(_obj != saturationOverrideObject))))
		{
			saturationOverrideActive = true;
			saturationOverrideObject = _obj;
			saturationOverridePriority = _priority;
			saturationOverrideTimer = _time;
			saturationOverrideSpeedIn = _speedIn;
			saturationOverrideSpeedOut = _speedOut;
			saturationOverrideAmount = _amount;
		}
	}

	public void ContrastOverride(float _amount, float _speedIn, float _speedOut, float _time, GameObject _obj, int _priority = 999)
	{
		if (!contrastOverrideActive || (_priority <= contrastOverridePriority && (_priority != contrastOverridePriority || !(_obj != contrastOverrideObject))))
		{
			contrastOverrideActive = true;
			contrastOverrideObject = _obj;
			contrastOverridePriority = _priority;
			contrastOverrideTimer = _time;
			contrastOverrideSpeedIn = _speedIn;
			contrastOverrideSpeedOut = _speedOut;
			contrastOverrideAmount = _amount;
		}
	}

	public void ResolutionOverride(float _resolutionMultiplier = 0.2f, float _time = 0.2f)
	{
		RenderTextureMain.instance.ChangeResolution(RenderTextureMain.instance.textureWidthOriginal * _resolutionMultiplier, RenderTextureMain.instance.textureHeightOriginal * _resolutionMultiplier, _time);
	}

	public void GrainIntensityOverride(float _amount, float _speedIn, float _speedOut, float _time, GameObject _obj)
	{
		if (!grainIntensityOverrideActive || !(_obj != grainIntensityOverrideObject))
		{
			grainIntensityOverrideActive = true;
			grainIntensityOverrideObject = _obj;
			grainIntensityOverrideTimer = _time;
			grainIntensityOverrideSpeedIn = _speedIn;
			grainIntensityOverrideSpeedOut = _speedOut;
			grainIntensityOverrideAmount = _amount;
		}
	}

	public void BloomDisable(float _time)
	{
		bloomDisableTimer = _time;
		bloom.active = false;
	}

	public void GrainDisable(float _time)
	{
		grainDisableTimer = _time;
		grain.active = false;
	}
}
