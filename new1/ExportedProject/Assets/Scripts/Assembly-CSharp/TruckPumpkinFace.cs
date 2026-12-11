using System;
using UnityEngine;
using UnityEngine.Rendering;

public class TruckPumpkinFace : MonoBehaviour
{
	public Material pumpkinMaterial;

	public Material faceMaterial;

	public float glowIntensity = 2f;

	public Shader rayShader;

	public float rayLength = 0.32f;

	public float rayIntensity = 0.18f;

	private Material rayMaterial;

	private Mesh rayMesh;

	private MeshRenderer faceRenderer;

	private MaterialPropertyBlock faceProperties;

	private float glowSeed;

	private float glowTimer;

	private float glowMultiplier = 1f;

	private static readonly int glowPropertyId = Shader.PropertyToID("_Glow");

	private void Awake()
	{
		glowSeed = (float)new System.Random().NextDouble() * 1000f;
		LayerCreate("pumpkin", pumpkinMaterial, 0f);
		faceRenderer = LayerCreate("glowing face", faceMaterial, -0.004f);
		faceProperties = new MaterialPropertyBlock();
		RaysSetup();
	}

	private void OnEnable()
	{
		glowTimer = 0f;
		glowMultiplier = 1f;
	}

	private void Update()
	{
		GlowUpdate();
		GlowApply();
	}

	private void OnDestroy()
	{
		if ((bool)rayMaterial)
		{
			UnityEngine.Object.Destroy(rayMaterial);
		}
		if ((bool)rayMesh)
		{
			UnityEngine.Object.Destroy(rayMesh);
		}
	}

	private void GlowUpdate()
	{
		if ((bool)GameplayManager.instance && SemiFunc.Photosensitivity())
		{
			glowMultiplier = 1f;
		}
		else
		{
			GlowFlickerUpdate();
		}
	}

	private void GlowFlickerUpdate()
	{
		glowTimer += Time.deltaTime;
		float num = Mathf.PerlinNoise(glowSeed, glowTimer * 0.63f) - 0.5f;
		float num2 = Mathf.PerlinNoise(glowSeed + 97f, glowTimer * 4.7f) - 0.5f;
		glowMultiplier = 0.96f + num * 0.16f + num2 * 0.06f;
	}

	private void GlowApply()
	{
		faceProperties.SetFloat(glowPropertyId, glowIntensity * glowMultiplier);
		faceRenderer.SetPropertyBlock(faceProperties);
		rayMaterial.SetFloat("_Intensity", rayIntensity * glowMultiplier);
	}

	private void RaysSetup()
	{
		rayMesh = KnowledgeGlyphRayMeshUtility.Create(0.16f);
		rayMaterial = new Material(rayShader);
		rayMaterial.SetTexture("_MainTex", faceMaterial.mainTexture);
		rayMaterial.SetColor("_Color", new Color(0.3f, 1f, 0.025f, 1f));
		rayMaterial.SetFloat("_Spread", 0.16f);
		rayMaterial.SetFloat("_FlipX", 1f);
		rayMaterial.SetFloat("_Intensity", rayIntensity);
		GameObject obj = new GameObject("face rays");
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		obj.transform.localPosition = new Vector3(0f, 0f, -0.006f);
		obj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
		obj.transform.localScale = new Vector3(1f, 1f, rayLength);
		obj.AddComponent<MeshFilter>().sharedMesh = rayMesh;
		MeshRenderer meshRenderer = obj.AddComponent<MeshRenderer>();
		meshRenderer.sharedMaterial = rayMaterial;
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		meshRenderer.receiveShadows = false;
		meshRenderer.lightProbeUsage = LightProbeUsage.Off;
		meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
	}

	private MeshRenderer LayerCreate(string _name, Material _material, float _depth)
	{
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Quad);
		obj.name = _name;
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		obj.transform.localPosition = new Vector3(0f, 0f, _depth);
		Collider component = obj.GetComponent<Collider>();
		component.enabled = false;
		UnityEngine.Object.Destroy(component);
		MeshRenderer component2 = obj.GetComponent<MeshRenderer>();
		component2.sharedMaterial = _material;
		component2.shadowCastingMode = ShadowCastingMode.Off;
		return component2;
	}
}
