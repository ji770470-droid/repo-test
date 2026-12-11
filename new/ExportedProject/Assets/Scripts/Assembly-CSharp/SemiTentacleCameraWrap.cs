using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(110)]
[DisallowMultipleComponent]
public class SemiTentacleCameraWrap : MonoBehaviour
{
	private enum State
	{
		Hidden = 0,
		Wrapping = 1,
		Wrapped = 2,
		Releasing = 3
	}

	private enum ScreenShaderState
	{
		Unchecked = 0,
		Ready = 1,
		Unavailable = 2
	}

	private struct WrapRequest
	{
		public int ownerId;

		public Material material;

		public Color color;

		public Color shadowColor;

		public float coverage;

		public float wrapSpeed;

		public float unwrapSpeed;

		public int tentacleCount;

		public int segmentCount;

		public int radialSegmentCount;

		public float depth;

		public float wave;

		public float transitionWaveMultiplier;

		public float transitionWaveSpeed;

		public float transitionWaveBlendSpeed;

		public float centerGapWidth;

		public float centerGapHeight;

		public float shadowBlockerSize;

		public Color lightColor;

		public float lightIntensity;

		public float lightRange;

		public float time;
	}

	public Color vignetteColor = new Color(0.16f, 0.015f, 0.09f, 1f);

	[Range(0f, 1f)]
	public float vignetteIntensity = 0.8f;

	[Range(0f, 1f)]
	public float vignetteSmoothness = 0.85f;

	private static readonly int ColorID = Shader.PropertyToID("_Color");

	private static readonly int ShadowColorID = Shader.PropertyToID("_TongueShadowColor");

	private static readonly int CenterGapID = Shader.PropertyToID("_CenterGap");

	private static readonly int GapFeatherID = Shader.PropertyToID("_GapFeather");

	private static readonly int WrapAmountID = Shader.PropertyToID("_WrapAmount");

	private static readonly int WrapLightColorID = Shader.PropertyToID("_WrapLightColor");

	private static readonly int WrapLightIntensityID = Shader.PropertyToID("_WrapLightIntensity");

	private static readonly int WrapLightRangeID = Shader.PropertyToID("_WrapLightRange");

	private static SemiTentacleCameraWrap instance;

	private static Shader screenShader;

	private static ScreenShaderState screenShaderState;

	private static float screenShaderRetryTime;

	private readonly List<Vector3> vertices = new List<Vector3>();

	private readonly List<Vector3> normals = new List<Vector3>();

	private readonly List<Vector2> uvs = new List<Vector2>();

	private readonly List<int> triangles = new List<int>();

	private PlayerLocalCamera playerCamera;

	private Camera targetCamera;

	private MeshFilter meshFilter;

	private MeshRenderer meshRenderer;

	private Transform shadowBlockerTransform;

	private MeshRenderer shadowBlockerRenderer;

	private Light wrapLight;

	private Mesh generatedMesh;

	private Mesh shadowBlockerMesh;

	private MaterialPropertyBlock propertyBlock;

	private Material material;

	private Color shadowColor;

	private Material screenMaterial;

	private Material screenMaterialSource;

	private Color color = Color.white;

	private State currentState;

	private float overrideTimer;

	private float currentAmount;

	private float targetCoverage = 1f;

	private float wrapSpeed = 4f;

	private float unwrapSpeed = 2.5f;

	private float depth = 0.12f;

	private float wave = 0.12f;

	private float transitionWaveMultiplier = 4.5f;

	private float transitionWaveSpeed = 18f;

	private float transitionWaveBlendSpeed = 8f;

	private float transitionWaveAmount;

	private float centerGapWidth = 0.084f;

	private float centerGapHeight = 0.096f;

	private float shadowBlockerSize = 6f;

	private Color lightColor = new Color(1f, 0.3f, 0.38f, 1f);

	private float lightIntensity = 0.45f;

	private float lightRange = 0.75f;

	private int tentacleCount = 12;

	private int segmentCount = 20;

	private int radialSegmentCount = 6;

	private int topologyHash;

	private float[] stripRandom;

	private float[] stripPhase;

	private float[] segmentAlong;

	private float[] segmentTipTaper;

	private Vector3[] radialNormals;

	private float gapRandom;

	private float currentGapCenter;

	private float currentGapHalfWidth;

	private float currentGapHalfHeight;

	private float currentGapFeather;

	private int requestFrame = -1;

	private int appliedRequestFrame = -1;

	private WrapRequest pendingRequest;

	private float lightIsolationTimer;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void StaticReset()
	{
		instance = null;
		screenShader = null;
		screenShaderState = ScreenShaderState.Unchecked;
		screenShaderRetryTime = 0f;
	}

	internal static void WrapOverride(SemiTentacle _owner, PlayerAvatar _playerAvatar, Material _material, Color _color, Color _shadowColor, float _coverage, float _wrapSpeed, float _unwrapSpeed, int _tentacleCount, int _segmentCount, int _radialSegmentCount, float _depth, float _wave, float _transitionWaveMultiplier, float _transitionWaveSpeed, float _transitionWaveBlendSpeed, float _centerGapWidth, float _centerGapHeight, float _shadowBlockerSize, Color _lightColor, float _lightIntensity, float _lightRange, float _time)
	{
		if (!_owner || !_playerAvatar || !_playerAvatar.isLocal || _playerAvatar.isDisabled || !_playerAvatar.localCamera || !_material || !_material.shader || !_material.shader.isSupported || _material.shader.name == "Hidden/InternalErrorShader")
		{
			return;
		}
		if (!instance || instance.playerCamera != _playerAvatar.localCamera)
		{
			if ((bool)instance)
			{
				UnityEngine.Object.Destroy(instance.gameObject);
			}
			Camera camera = RenderCamera();
			if (!camera)
			{
				return;
			}
			GameObject obj = new GameObject("SemiTentacle Camera Wrap");
			obj.transform.SetParent(camera.transform, worldPositionStays: false);
			obj.transform.localPosition = Vector3.zero;
			obj.transform.localRotation = Quaternion.identity;
			obj.transform.localScale = Vector3.one;
			int num = LayerMask.NameToLayer("CameraWrap");
			obj.layer = ((num >= 0) ? num : _playerAvatar.localCamera.gameObject.layer);
			instance = obj.AddComponent<SemiTentacleCameraWrap>();
			instance.playerCamera = _playerAvatar.localCamera;
			instance.targetCamera = camera;
		}
		instance.Request(_owner.GetInstanceID(), _material, _color, _shadowColor, _coverage, _wrapSpeed, _unwrapSpeed, _tentacleCount, _segmentCount, _radialSegmentCount, _depth, _wave, _transitionWaveMultiplier, _transitionWaveSpeed, _transitionWaveBlendSpeed, _centerGapWidth, _centerGapHeight, _shadowBlockerSize, _lightColor, _lightIntensity, _lightRange, _time);
	}

	private static Camera RenderCamera()
	{
		Camera camera = (((bool)GameDirector.instance && (bool)GameDirector.instance.MainCamera) ? GameDirector.instance.MainCamera : Camera.main);
		if (!camera)
		{
			return null;
		}
		Camera[] componentsInChildren = camera.GetComponentsInChildren<Camera>(includeInactive: true);
		foreach (Camera camera2 in componentsInChildren)
		{
			if ((bool)camera2 && camera2.gameObject.name == "Camera Top")
			{
				return camera2;
			}
		}
		return camera;
	}

	private void RenderCameraRefresh()
	{
		if (!targetCamera)
		{
			targetCamera = RenderCamera();
		}
		if ((bool)targetCamera && !(base.transform.parent == targetCamera.transform))
		{
			base.transform.SetParent(targetCamera.transform, worldPositionStays: false);
			base.transform.localPosition = Vector3.zero;
			base.transform.localRotation = Quaternion.identity;
			base.transform.localScale = Vector3.one;
		}
	}

	private void Awake()
	{
		gapRandom = Hash(61);
		EnsureRenderer();
		StateSet(State.Hidden);
	}

	private void OnEnable()
	{
		Camera.onPreCull = (Camera.CameraCallback)Delegate.Remove(Camera.onPreCull, new Camera.CameraCallback(CameraPreCull));
		Camera.onPreCull = (Camera.CameraCallback)Delegate.Combine(Camera.onPreCull, new Camera.CameraCallback(CameraPreCull));
	}

	private void LateUpdate()
	{
		if (requestFrame > appliedRequestFrame)
		{
			RenderCameraRefresh();
			Refresh(pendingRequest);
			appliedRequestFrame = requestFrame;
		}
		float unscaledDeltaTime = Time.unscaledDeltaTime;
		if (overrideTimer > 0f)
		{
			overrideTimer = Mathf.Max(0f, overrideTimer - unscaledDeltaTime);
		}
		if (overrideTimer <= 0f && requestFrame < Time.frameCount - 1 && (currentState == State.Wrapping || currentState == State.Wrapped))
		{
			StateSet(State.Releasing);
		}
		switch (currentState)
		{
		case State.Hidden:
			StateHidden();
			break;
		case State.Wrapping:
			StateWrapping(unscaledDeltaTime);
			break;
		case State.Wrapped:
			StateWrapped();
			break;
		case State.Releasing:
			StateReleasing(unscaledDeltaTime);
			break;
		}
		TransitionWaveTick(unscaledDeltaTime);
		if ((bool)AudioManager.instance)
		{
			AudioManager.instance.OverrideLowPassAmount(currentAmount);
		}
		if (currentState != State.Hidden)
		{
			VignetteTick();
			LightIsolationTick(unscaledDeltaTime);
			UpdateVisual();
			UpdateLighting();
		}
	}

	private void OnDisable()
	{
		overrideTimer = 0f;
		Camera.onPreCull = (Camera.CameraCallback)Delegate.Remove(Camera.onPreCull, new Camera.CameraCallback(CameraPreCull));
		currentAmount = 0f;
		transitionWaveAmount = 0f;
		lightIsolationTimer = 0f;
		if ((bool)meshRenderer)
		{
			meshRenderer.enabled = false;
		}
		LightingDisable();
	}

	private void OnDestroy()
	{
		if (instance == this)
		{
			instance = null;
		}
		Camera.onPreCull = (Camera.CameraCallback)Delegate.Remove(Camera.onPreCull, new Camera.CameraCallback(CameraPreCull));
		if ((bool)generatedMesh)
		{
			if (Application.isPlaying)
			{
				UnityEngine.Object.Destroy(generatedMesh);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate(generatedMesh);
			}
			generatedMesh = null;
		}
		if ((bool)shadowBlockerMesh)
		{
			if (Application.isPlaying)
			{
				UnityEngine.Object.Destroy(shadowBlockerMesh);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate(shadowBlockerMesh);
			}
			shadowBlockerMesh = null;
		}
		if ((bool)screenMaterial)
		{
			if (Application.isPlaying)
			{
				UnityEngine.Object.Destroy(screenMaterial);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate(screenMaterial);
			}
			screenMaterial = null;
			screenMaterialSource = null;
		}
	}

	private void Request(int _ownerId, Material _material, Color _color, Color _shadowColor, float _coverage, float _wrapSpeed, float _unwrapSpeed, int _tentacleCount, int _segmentCount, int _radialSegmentCount, float _depth, float _wave, float _transitionWaveMultiplier, float _transitionWaveSpeed, float _transitionWaveBlendSpeed, float _centerGapWidth, float _centerGapHeight, float _shadowBlockerSize, Color _lightColor, float _lightIntensity, float _lightRange, float _time)
	{
		if (!base.enabled)
		{
			base.enabled = true;
		}
		WrapRequest wrapRequest = new WrapRequest
		{
			ownerId = _ownerId,
			material = _material,
			color = _color,
			shadowColor = _shadowColor,
			coverage = Mathf.Clamp01(_coverage),
			wrapSpeed = _wrapSpeed,
			unwrapSpeed = _unwrapSpeed,
			tentacleCount = _tentacleCount,
			segmentCount = _segmentCount,
			radialSegmentCount = _radialSegmentCount,
			depth = _depth,
			wave = _wave,
			transitionWaveMultiplier = _transitionWaveMultiplier,
			transitionWaveSpeed = _transitionWaveSpeed,
			transitionWaveBlendSpeed = _transitionWaveBlendSpeed,
			centerGapWidth = _centerGapWidth,
			centerGapHeight = _centerGapHeight,
			shadowBlockerSize = _shadowBlockerSize,
			lightColor = _lightColor,
			lightIntensity = _lightIntensity,
			lightRange = _lightRange,
			time = Mathf.Max(0.05f, _time)
		};
		if (requestFrame != Time.frameCount)
		{
			requestFrame = Time.frameCount;
			pendingRequest = wrapRequest;
			return;
		}
		float coverage = Mathf.Max(pendingRequest.coverage, wrapRequest.coverage);
		float time = Mathf.Max(pendingRequest.time, wrapRequest.time);
		if (wrapRequest.ownerId <= pendingRequest.ownerId)
		{
			pendingRequest = wrapRequest;
		}
		pendingRequest.coverage = coverage;
		pendingRequest.time = time;
	}

	private void Refresh(WrapRequest _request)
	{
		EnsureRenderer();
		targetCoverage = _request.coverage;
		material = _request.material;
		color = _request.color;
		shadowColor = _request.shadowColor;
		wrapSpeed = Mathf.Max(0.01f, _request.wrapSpeed);
		unwrapSpeed = Mathf.Max(0.01f, _request.unwrapSpeed);
		tentacleCount = Mathf.Clamp(_request.tentacleCount, 4, 24);
		segmentCount = Mathf.Clamp(_request.segmentCount, 8, 32);
		radialSegmentCount = Mathf.Clamp(_request.radialSegmentCount, 3, 8);
		depth = Mathf.Clamp(_request.depth, 0.04f, 0.3f);
		wave = Mathf.Clamp(_request.wave, 0f, 0.5f);
		transitionWaveMultiplier = Mathf.Clamp(_request.transitionWaveMultiplier, 1f, 8f);
		transitionWaveSpeed = Mathf.Max(0.1f, _request.transitionWaveSpeed);
		transitionWaveBlendSpeed = Mathf.Max(0.1f, _request.transitionWaveBlendSpeed);
		centerGapWidth = Mathf.Clamp(_request.centerGapWidth, 0f, 0.8f);
		centerGapHeight = Mathf.Clamp(_request.centerGapHeight, 0f, 0.8f);
		shadowBlockerSize = Mathf.Max(0.1f, _request.shadowBlockerSize);
		lightColor = _request.lightColor;
		lightIntensity = Mathf.Max(0f, _request.lightIntensity) * 0.5f;
		lightRange = Mathf.Max(0.01f, _request.lightRange);
		overrideTimer = Mathf.Max(overrideTimer, _request.time);
		ScreenMaterialRefresh();
		EnsureTopology();
		if (!meshRenderer.enabled)
		{
			meshRenderer.enabled = true;
		}
		if (currentState == State.Hidden || currentState == State.Releasing)
		{
			StateSet(State.Wrapping);
		}
		if (currentState == State.Wrapped && !Mathf.Approximately(currentAmount, targetCoverage))
		{
			StateSet(State.Wrapping);
		}
	}

	private void StateHidden()
	{
	}

	private void StateWrapping(float _deltaTime)
	{
		currentAmount = Mathf.MoveTowards(currentAmount, targetCoverage, wrapSpeed * _deltaTime);
		if (Mathf.Approximately(currentAmount, targetCoverage))
		{
			StateSet(State.Wrapped);
		}
	}

	private void StateWrapped()
	{
	}

	private void StateReleasing(float _deltaTime)
	{
		currentAmount = Mathf.MoveTowards(currentAmount, 0f, unwrapSpeed * _deltaTime);
		if (!(currentAmount > 0f))
		{
			StateSet(State.Hidden);
			if ((bool)meshRenderer)
			{
				meshRenderer.enabled = false;
			}
			LightingDisable();
			base.enabled = false;
		}
	}

	private void StateSet(State _state)
	{
		if (currentState != _state)
		{
			currentState = _state;
		}
	}

	private void TransitionWaveTick(float _deltaTime)
	{
		float target = 0f;
		State state = currentState;
		if (state == State.Wrapping || state == State.Releasing)
		{
			target = 1f;
		}
		transitionWaveAmount = Mathf.MoveTowards(transitionWaveAmount, target, transitionWaveBlendSpeed * _deltaTime);
	}

	private void VignetteTick()
	{
		if ((bool)PostProcessing.Instance && !(currentAmount <= 0f))
		{
			PostProcessing.Instance.VignetteOverride(vignetteColor, vignetteIntensity, vignetteSmoothness, 8f, 5f, 0.1f, base.gameObject, 100);
		}
	}

	private static Shader ScreenShaderGet()
	{
		switch (screenShaderState)
		{
		case ScreenShaderState.Ready:
			return screenShader;
		case ScreenShaderState.Unavailable:
			if ((bool)screenShader || Time.realtimeSinceStartup < screenShaderRetryTime)
			{
				return null;
			}
			break;
		}
		screenShader = Resources.Load<Shader>("SemiTentacle Camera Wrap");
		if (!screenShader)
		{
			screenShaderState = ScreenShaderState.Unavailable;
			screenShaderRetryTime = Time.realtimeSinceStartup + 1f;
			return null;
		}
		screenShaderState = (screenShader.isSupported ? ScreenShaderState.Ready : ScreenShaderState.Unavailable);
		if (screenShaderState != ScreenShaderState.Ready)
		{
			return null;
		}
		return screenShader;
	}

	private void ScreenMaterialRefresh()
	{
		Shader shader = ScreenShaderGet();
		if ((bool)shader)
		{
			if (!screenMaterial)
			{
				screenMaterial = new Material(shader)
				{
					name = "SemiTentacle Camera Wrap Material",
					hideFlags = HideFlags.DontSave
				};
			}
			if (screenMaterialSource != material)
			{
				screenMaterial.CopyPropertiesFromMaterial(material);
				screenMaterialSource = material;
			}
			if (meshRenderer.sharedMaterial != screenMaterial)
			{
				meshRenderer.sharedMaterial = screenMaterial;
			}
			meshRenderer.receiveShadows = false;
			LightingDisable();
		}
		else
		{
			if (meshRenderer.sharedMaterial != material)
			{
				meshRenderer.sharedMaterial = material;
			}
			meshRenderer.receiveShadows = true;
			EnsureLighting();
			if (shadowBlockerRenderer.sharedMaterial != material)
			{
				shadowBlockerRenderer.sharedMaterial = material;
			}
			ApplyMaterial();
		}
	}

	private void EnsureRenderer()
	{
		if (!meshFilter)
		{
			meshFilter = GetComponent<MeshFilter>();
		}
		if (!meshFilter)
		{
			meshFilter = base.gameObject.AddComponent<MeshFilter>();
		}
		if (!meshRenderer)
		{
			meshRenderer = GetComponent<MeshRenderer>();
		}
		if (!meshRenderer)
		{
			meshRenderer = base.gameObject.AddComponent<MeshRenderer>();
		}
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		meshRenderer.receiveShadows = true;
		meshRenderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
		if (propertyBlock == null)
		{
			propertyBlock = new MaterialPropertyBlock();
		}
	}

	private void EnsureLighting()
	{
		if (!shadowBlockerTransform)
		{
			GameObject gameObject = new GameObject("SemiTentacle Shadow Blocker");
			gameObject.layer = base.gameObject.layer;
			shadowBlockerTransform = gameObject.transform;
			shadowBlockerTransform.SetParent(base.transform, worldPositionStays: false);
			MeshFilter meshFilter = gameObject.AddComponent<MeshFilter>();
			shadowBlockerRenderer = gameObject.AddComponent<MeshRenderer>();
			shadowBlockerRenderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
			shadowBlockerRenderer.receiveShadows = false;
			shadowBlockerRenderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
			shadowBlockerMesh = new Mesh
			{
				name = "SemiTentacle Shadow Blocker Mesh",
				hideFlags = HideFlags.DontSave
			};
			shadowBlockerMesh.SetVertices(new Vector3[8]
			{
				new Vector3(-0.5f, -0.5f, 0f),
				new Vector3(0.5f, -0.5f, 0f),
				new Vector3(0.5f, 0.5f, 0f),
				new Vector3(-0.5f, 0.5f, 0f),
				new Vector3(-0.5f, -0.5f, 0f),
				new Vector3(-0.5f, 0.5f, 0f),
				new Vector3(0.5f, 0.5f, 0f),
				new Vector3(0.5f, -0.5f, 0f)
			});
			shadowBlockerMesh.SetTriangles(new int[12]
			{
				0, 2, 1, 0, 3, 2, 4, 6, 5, 4,
				7, 6
			}, 0);
			shadowBlockerMesh.RecalculateBounds();
			meshFilter.sharedMesh = shadowBlockerMesh;
			shadowBlockerRenderer.enabled = false;
		}
		if (!wrapLight)
		{
			GameObject gameObject2 = new GameObject("SemiTentacle Wrap Light");
			gameObject2.layer = base.gameObject.layer;
			gameObject2.transform.SetParent(base.transform, worldPositionStays: false);
			wrapLight = gameObject2.AddComponent<Light>();
			wrapLight.type = LightType.Point;
			wrapLight.shadows = LightShadows.None;
			wrapLight.renderMode = LightRenderMode.ForcePixel;
			wrapLight.bounceIntensity = 0f;
			wrapLight.cullingMask = 1 << base.gameObject.layer;
			wrapLight.enabled = false;
		}
	}

	private void UpdateLighting()
	{
		if ((bool)screenMaterial)
		{
			ApplyMaterial();
		}
		else if ((bool)shadowBlockerRenderer && (bool)wrapLight)
		{
			float num = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(currentAmount));
			float y = Mathf.Lerp(0.01f, shadowBlockerSize, num);
			shadowBlockerTransform.localPosition = new Vector3(0f, 0f, Mathf.Max(0.012f, depth * 0.16f));
			shadowBlockerTransform.localScale = new Vector3(shadowBlockerSize, y, 1f);
			shadowBlockerRenderer.enabled = num > 0.001f;
			wrapLight.color = lightColor;
			wrapLight.range = lightRange;
			wrapLight.intensity = lightIntensity * num;
			wrapLight.enabled = wrapLight.intensity > 0.001f;
		}
	}

	private void LightIsolationTick(float _deltaTime)
	{
		lightIsolationTimer -= _deltaTime;
		if (lightIsolationTimer > 0f)
		{
			return;
		}
		lightIsolationTimer = 0.5f;
		int num = LayerMask.NameToLayer("CameraWrap");
		if (num < 0 || base.gameObject.layer != num)
		{
			return;
		}
		int num2 = 1 << num;
		if ((bool)screenMaterial)
		{
			return;
		}
		Light[] array = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (Light light in array)
		{
			if ((bool)light && !(light == wrapLight) && light.shadows == LightShadows.None && (light.cullingMask & num2) != 0)
			{
				light.cullingMask &= ~num2;
			}
		}
		if ((bool)wrapLight)
		{
			wrapLight.cullingMask = num2;
		}
	}

	private void CameraPreCull(Camera _camera)
	{
		if (!_camera || _camera == targetCamera)
		{
			return;
		}
		int num = LayerMask.NameToLayer("CameraWrap");
		if (num >= 0 && base.gameObject.layer == num)
		{
			int num2 = 1 << num;
			if ((_camera.cullingMask & num2) != 0)
			{
				_camera.cullingMask &= ~num2;
			}
		}
	}

	private void LightingDisable()
	{
		if ((bool)shadowBlockerRenderer)
		{
			shadowBlockerRenderer.enabled = false;
		}
		if ((bool)wrapLight)
		{
			wrapLight.intensity = 0f;
			wrapLight.enabled = false;
		}
	}

	private void ApplyMaterial()
	{
		if ((bool)meshRenderer && (bool)material && propertyBlock != null)
		{
			Color color = (material.HasProperty(ColorID) ? material.GetColor(ColorID) : Color.white);
			Color value = new Color(color.r * this.color.r, color.g * this.color.g, color.b * this.color.b, color.a * this.color.a);
			propertyBlock.Clear();
			propertyBlock.SetColor(ColorID, value);
			propertyBlock.SetColor(ShadowColorID, shadowColor);
			if ((bool)screenMaterial)
			{
				propertyBlock.SetVector(CenterGapID, new Vector4(currentGapCenter, 0f, currentGapHalfWidth, currentGapHalfHeight));
				propertyBlock.SetFloat(GapFeatherID, currentGapFeather);
				propertyBlock.SetFloat(WrapAmountID, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(currentAmount)));
				propertyBlock.SetColor(WrapLightColorID, lightColor);
				propertyBlock.SetFloat(WrapLightIntensityID, lightIntensity);
				propertyBlock.SetFloat(WrapLightRangeID, lightRange);
			}
			meshRenderer.SetPropertyBlock(propertyBlock);
		}
	}

	private void EnsureTopology()
	{
		int num = tentacleCount;
		num = num * 31 + segmentCount;
		num = num * 31 + radialSegmentCount;
		if ((bool)generatedMesh && topologyHash == num && stripRandom != null && segmentAlong != null && radialNormals != null)
		{
			return;
		}
		topologyHash = num;
		if ((bool)generatedMesh)
		{
			if (Application.isPlaying)
			{
				UnityEngine.Object.Destroy(generatedMesh);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate(generatedMesh);
			}
		}
		int num2 = tentacleCount * (segmentCount + 1) * (radialSegmentCount + 1);
		vertices.Clear();
		normals.Clear();
		uvs.Clear();
		triangles.Clear();
		vertices.Capacity = Mathf.Max(vertices.Capacity, num2);
		normals.Capacity = Mathf.Max(normals.Capacity, num2);
		uvs.Capacity = Mathf.Max(uvs.Capacity, num2);
		triangles.Capacity = Mathf.Max(triangles.Capacity, tentacleCount * segmentCount * radialSegmentCount * 6);
		stripRandom = new float[tentacleCount];
		stripPhase = new float[tentacleCount];
		segmentAlong = new float[segmentCount + 1];
		segmentTipTaper = new float[segmentCount + 1];
		radialNormals = new Vector3[radialSegmentCount + 1];
		float num3 = 1f - Mathf.Max(2f / (float)segmentCount, 0.1f);
		for (int i = 0; i <= segmentCount; i++)
		{
			float num4 = (float)i / (float)segmentCount;
			float num5 = Mathf.InverseLerp(1f, num3, num4);
			segmentAlong[i] = num4;
			segmentTipTaper[i] = Mathf.Sqrt(Mathf.Clamp01(1f - (1f - num5) * (1f - num5)));
		}
		for (int j = 0; j <= radialSegmentCount; j++)
		{
			float f = (float)j / (float)radialSegmentCount * MathF.PI * 2f;
			radialNormals[j] = new Vector3(0f, Mathf.Cos(f), Mathf.Sin(f));
		}
		for (int k = 0; k < tentacleCount; k++)
		{
			stripRandom[k] = Hash(k);
			stripPhase[k] = (float)k * 1.73f;
			int count = vertices.Count;
			for (int l = 0; l <= segmentCount; l++)
			{
				float num6 = segmentAlong[l];
				for (int m = 0; m <= radialSegmentCount; m++)
				{
					vertices.Add(Vector3.zero);
					normals.Add(radialNormals[m]);
					uvs.Add(new Vector2(num6 * 4f, (float)m / (float)radialSegmentCount));
				}
			}
			int num7 = radialSegmentCount + 1;
			for (int n = 0; n < segmentCount; n++)
			{
				int num8 = count + n * num7;
				int num9 = num8 + num7;
				for (int num10 = 0; num10 < radialSegmentCount; num10++)
				{
					int item = num8 + num10;
					int item2 = num9 + num10;
					int item3 = num8 + num10 + 1;
					int item4 = num9 + num10 + 1;
					triangles.Add(item);
					triangles.Add(item3);
					triangles.Add(item2);
					triangles.Add(item2);
					triangles.Add(item3);
					triangles.Add(item4);
				}
			}
		}
		generatedMesh = new Mesh
		{
			name = "SemiTentacle Camera Wrap Mesh",
			indexFormat = ((num2 > 65535) ? IndexFormat.UInt32 : IndexFormat.UInt16),
			hideFlags = HideFlags.DontSave
		};
		generatedMesh.MarkDynamic();
		generatedMesh.SetVertices(vertices);
		generatedMesh.SetNormals(normals);
		generatedMesh.SetUVs(0, uvs);
		generatedMesh.SetTriangles(triangles, 0, calculateBounds: false);
		meshFilter.sharedMesh = generatedMesh;
	}

	private void UpdateVisual()
	{
		if (!generatedMesh || !meshRenderer)
		{
			return;
		}
		if (!targetCamera)
		{
			RenderCameraRefresh();
		}
		if (!targetCamera)
		{
			return;
		}
		float fieldOfView = targetCamera.fieldOfView;
		float aspect = targetCamera.aspect;
		float num = Mathf.Tan(fieldOfView * 0.5f * (MathF.PI / 180f)) * depth;
		float num2 = num * Mathf.Max(0.1f, aspect);
		float num3 = num * 1.12f;
		float num4 = num3 * 2f;
		float num5 = num4 / (float)tentacleCount;
		float num6 = (0f - num2) * 1.28f;
		float num7 = num2 * 1.28f;
		int num8 = Mathf.Max(1, Mathf.CeilToInt(targetCoverage * (float)tentacleCount));
		float num9 = targetCoverage * (float)tentacleCount;
		float num10 = currentAmount / Mathf.Max(0.001f, targetCoverage);
		float unscaledTime = Time.unscaledTime;
		float t = Mathf.SmoothStep(0f, 1f, transitionWaveAmount);
		float num11 = wave * Mathf.Lerp(1f, transitionWaveMultiplier, t);
		float num12 = Mathf.Lerp(4f, transitionWaveSpeed, t);
		float num13 = Mathf.Lerp(1f, 2.2f, t);
		float num14 = gapRandom;
		float num15 = num2 * centerGapWidth * Mathf.Lerp(0.9f, 1.05f, num14);
		float num16 = (num14 - 0.5f) * num2 * centerGapWidth * 0.45f;
		float num17 = 0f;
		float num18 = 0f;
		if (num15 > 0f && centerGapHeight > 0f)
		{
			float num19 = float.MaxValue;
			for (int i = 0; i < tentacleCount; i++)
			{
				float num20 = stripRandom[i];
				float num21 = 0f - num3 + num5 * ((float)i + 0.5f);
				float num22 = (num20 - 0.5f) * num5 * 0.16f;
				num19 = Mathf.Min(num19, Mathf.Abs(num21 + num22));
			}
			num17 = num3 * centerGapHeight;
			float num23 = num17 + num5 * (0.84f + num11);
			num18 = Mathf.Max(0f, num23 - num19);
		}
		currentGapCenter = num16;
		currentGapHalfWidth = num15;
		currentGapHalfHeight = num17;
		currentGapFeather = ((num18 > 0f) ? Mathf.Max(num5 * 1.35f, Mathf.Min(num15, num17) * 0.75f) : 0f);
		int num24 = 0;
		for (int j = 0; j < tentacleCount; j++)
		{
			float num25 = Mathf.Clamp01(num9 - (float)j);
			float num26 = ((num8 <= 1) ? 0f : ((float)j / (float)(num8 - 1) * 0.7f));
			float num27 = ((num25 > 0f) ? Mathf.Clamp01((num10 - num26) / 0.3f) : 0f);
			float t2 = 1f - Mathf.Pow(1f - num27, 3f);
			float num28 = Mathf.Lerp(num6, num7, t2);
			float num29 = stripRandom[j];
			float num30 = num5 * Mathf.Lerp(0.72f, 0.84f, num29) * num25;
			float num31 = 0f - num3 + num5 * ((float)j + 0.5f);
			float num32 = (num29 - 0.5f) * num5 * 0.16f;
			float num33 = stripPhase[j];
			float num34 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(num27 * 8f));
			float num35 = ((num31 + num32 >= 0f) ? 1f : (-1f));
			for (int k = 0; k <= segmentCount; k++)
			{
				float num36 = segmentAlong[k];
				float num37 = Mathf.Lerp(num6, num28, num36);
				float num38 = num36 * MathF.PI * 2f * Mathf.Lerp(1f, 1.6f, num29) * num13 + num33 + unscaledTime * num12;
				float num39 = num31 + num32 + Mathf.Sin(num38) * num5 * num11;
				float z = depth + Mathf.Cos(num38 * 0.73f) * num5 * num11 * 0.18f + (float)j * 5E-05f;
				float num40 = segmentTipTaper[k];
				if (num18 > 0f)
				{
					float num41 = Mathf.Max(num5 * 0.3f, num15 * 0.18f);
					float num42 = 1f - Mathf.SmoothStep(num15, num15 + num41, Mathf.Abs(num37 - num16));
					num39 += num35 * num18 * num42;
				}
				float num43 = num30 * num34 * num40;
				for (int l = 0; l <= radialSegmentCount; l++)
				{
					Vector3 vector = radialNormals[l];
					vertices[num24] = new Vector3(num37, num39, z) + vector * num43;
					num24++;
				}
			}
		}
		generatedMesh.SetVertices(vertices, 0, vertices.Count, MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds);
		generatedMesh.bounds = new Bounds(new Vector3(0f, 0f, depth), new Vector3(num2 * 3.2f, num4 * 1.8f, Mathf.Max(0.1f, num4)));
	}

	private float Hash(int _value)
	{
		return Mathf.Repeat(Mathf.Sin(((float)_value + 1f) * 12.9898f) * 43758.547f, 1f);
	}
}
