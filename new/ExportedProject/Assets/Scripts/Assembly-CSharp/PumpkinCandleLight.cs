using UnityEngine;

public class PumpkinCandleLight : MonoBehaviour
{
	public enum EventMode
	{
		HalloweenOnly = 0,
		SeasonalColor = 1
	}

	public enum PositionMode
	{
		MeshCenter = 0,
		LightTransform = 1
	}

	public EventMode eventMode;

	public Color normalColor = new Color(1f, 0.85f, 0.04f, 1f);

	public Color halloweenColor = new Color(1f, 0.28f, 0.045f, 1f);

	public MeshFilter pumpkinMesh;

	public MeshRenderer pumpkinRenderer;

	public Light candleLight;

	public PositionMode positionMode;

	[Space]
	public float referenceDiameter = 0.5f;

	public float intensity = 0.18f;

	public Vector2 intensityLimits = new Vector2(0.04f, 0.35f);

	public float rangeMultiplier = 3f;

	public Vector2 rangeLimits = new Vector2(0.45f, 3f);

	[Space]
	[Range(0f, 0.25f)]
	public float flickerStrength = 0.08f;

	public float flickerSpeed = 5f;

	private float flickerSeed;

	private float flickerTime;

	private MaterialPropertyBlock emissionProperties;

	private Material emissionMaterial;

	private Color emissionColor;

	private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

	private static readonly int EmissionTexture = Shader.PropertyToID("_EmissionTexture");

	private void Awake()
	{
		if (!pumpkinMesh)
		{
			pumpkinMesh = GetComponent<MeshFilter>();
		}
		if (!pumpkinRenderer)
		{
			pumpkinRenderer = GetComponent<MeshRenderer>();
		}
		flickerSeed = Mathf.Abs((float)GetInstanceID() * 0.0137f);
		if ((bool)candleLight)
		{
			candleLight.type = LightType.Point;
			candleLight.shadows = LightShadows.None;
		}
	}

	private void OnEnable()
	{
		flickerTime = 0f;
		LightUpdate();
	}

	private void LateUpdate()
	{
		flickerTime += Time.deltaTime;
		LightUpdate();
	}

	private void OnDisable()
	{
		if ((bool)candleLight)
		{
			candleLight.enabled = false;
		}
		EmissionUpdate(1f);
	}

	private void LightUpdate()
	{
		if (!candleLight)
		{
			return;
		}
		bool flag = (bool)GameManager.instance && SemiFunc.GameEventIsHalloween();
		bool flag2 = (bool)GameManager.instance && ((eventMode == EventMode.SeasonalColor) | flag) && (bool)pumpkinRenderer && pumpkinRenderer.enabled && (bool)pumpkinMesh && (bool)pumpkinMesh.sharedMesh;
		candleLight.enabled = flag2;
		if (!flag2)
		{
			EmissionUpdate(1f);
			return;
		}
		if (eventMode == EventMode.SeasonalColor)
		{
			candleLight.color = (flag ? halloweenColor : normalColor);
		}
		Bounds bounds = pumpkinMesh.sharedMesh.bounds;
		Vector3 vector = Vector3.Scale(bounds.size, pumpkinMesh.transform.lossyScale);
		float num = Mathf.Max(Mathf.Abs(vector.x), Mathf.Abs(vector.y), Mathf.Abs(vector.z));
		float num2 = Mathf.Sqrt(num / Mathf.Max(0.01f, referenceDiameter));
		float num3 = Mathf.Clamp(intensity * num2, intensityLimits.x, intensityLimits.y);
		float num4 = Mathf.PerlinNoise(flickerSeed, flickerTime * flickerSpeed);
		float num5 = Mathf.PerlinNoise(flickerSeed + 17f, flickerTime * flickerSpeed * 2.3f);
		float num6 = ((num4 * 0.75f + num5 * 0.25f) * 2f - 1f) * flickerStrength;
		if (positionMode == PositionMode.MeshCenter)
		{
			candleLight.transform.position = pumpkinMesh.transform.TransformPoint(bounds.center);
		}
		candleLight.range = Mathf.Clamp(num * rangeMultiplier, rangeLimits.x, rangeLimits.y);
		candleLight.intensity = num3 * (1f + num6);
		EmissionUpdate(1f + num6);
	}

	private void EmissionUpdate(float strength)
	{
		if (!pumpkinRenderer)
		{
			return;
		}
		Material sharedMaterial = pumpkinRenderer.sharedMaterial;
		if ((bool)sharedMaterial && sharedMaterial.HasProperty(EmissionColor) && sharedMaterial.HasProperty(EmissionTexture) && (bool)sharedMaterial.GetTexture(EmissionTexture))
		{
			if (sharedMaterial != emissionMaterial)
			{
				emissionMaterial = sharedMaterial;
				emissionColor = sharedMaterial.GetColor(EmissionColor);
			}
			if (emissionProperties == null)
			{
				emissionProperties = new MaterialPropertyBlock();
			}
			pumpkinRenderer.GetPropertyBlock(emissionProperties);
			Color value = emissionColor * strength;
			value.a = emissionColor.a;
			emissionProperties.SetColor(EmissionColor, value);
			pumpkinRenderer.SetPropertyBlock(emissionProperties);
		}
	}
}
