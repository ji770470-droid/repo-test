using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways]
[RequireComponent(typeof(Renderer))]
public class MirrorReflection : MonoBehaviour
{
	public enum NormalAxis
	{
		Up = 0,
		Down = 1,
		Forward = 2,
		Back = 3,
		Right = 4,
		Left = 5
	}

	public NormalAxis surfaceNormal;

	public int textureSize = 1024;

	[Range(0.1f, 1f)]
	public float resolutionScale = 1f;

	public bool disablePixelLights;

	public int renderEveryNthFrame = 1;

	public float renderDistanceMax;

	public LayerMask reflectLayers = -1;

	public bool clipBehindSurface = true;

	public float clipPlaneOffset = 0.05f;

	public bool reflectSkybox = true;

	public float cullingFovBoost = 40f;

	public bool fogEnabled;

	public Shader fogBlitShader;

	public Color fogColor = Color.black;

	public float fogStartDistance = 5f;

	public float fogEndDistance = 25f;

	public bool showLocalPlayer = true;

	private Renderer mirrorRenderer;

	private Camera reflectionCamera;

	private Skybox reflectionSkybox;

	private RenderTexture reflectionTexture;

	private RenderTexture reflectionRawTexture;

	private RenderTexture reflectionDepthTexture;

	private Material fogBlitMaterial;

	private bool fogShaderWarned;

	private MaterialPropertyBlock propertyBlock;

	private int reflectionTextureSize;

	private bool reflectionDepthActive;

	private int renderFrameLast = -1000;

	private Vector3 renderCameraPositionLast;

	private Quaternion renderCameraRotationLast = Quaternion.identity;

	private float distanceFadeCurrent;

	private readonly Plane[] frustumPlanes = new Plane[6];

	private const float obliqueFarClipMultiplier = 2f;

	private static readonly int reflectionTexProperty = Shader.PropertyToID("_ReflectionTex");

	private static readonly int reflectionDepthTexProperty = Shader.PropertyToID("_ReflectionDepthTex");

	private static readonly int inverseViewProjectionProperty = Shader.PropertyToID("_ReflectionInverseViewProjection");

	private static readonly int cameraPositionProperty = Shader.PropertyToID("_ReflectionCameraPosition");

	private static readonly int fogColorProperty = Shader.PropertyToID("_MirrorFogColor");

	private static readonly int fogParamsProperty = Shader.PropertyToID("_MirrorFogParams");

	private static readonly int distanceFadeProperty = Shader.PropertyToID("_MirrorDistanceFade");

	private PlayerAvatar activeLocalPlayer;

	private Renderer[] localVisualRenderers;

	private ShadowCastingMode[] localVisualModes;

	private int[] localVisualLayersOriginal;

	private readonly List<Renderer> gatherBuffer = new List<Renderer>();

	private readonly List<Renderer> localVisualFound = new List<Renderer>();

	private int layerMirrorReflection = -1;

	private int layerPlayerVisualsLocal = -1;

	private int layerTopLayer = -1;

	private int layerTopLayerOnly = -1;

	private bool layersResolved;

	private int realBeamLineLayer;

	private int realBeamOverChargeLayer;

	private static FlashlightController mirrorFlashlight;

	private static PhysGrabBeam mirrorBeam;

	private static bool insideRendering;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		insideRendering = false;
		mirrorFlashlight = null;
		mirrorBeam = null;
	}

	private void OnEnable()
	{
		mirrorRenderer = GetComponent<Renderer>();
		Camera.onPreCull = (Camera.CameraCallback)Delegate.Combine(Camera.onPreCull, new Camera.CameraCallback(CameraPreCull));
	}

	private void OnDisable()
	{
		Camera.onPreCull = (Camera.CameraCallback)Delegate.Remove(Camera.onPreCull, new Camera.CameraCallback(CameraPreCull));
		CleanUp();
	}

	private void OnDestroy()
	{
		Camera.onPreCull = (Camera.CameraCallback)Delegate.Remove(Camera.onPreCull, new Camera.CameraCallback(CameraPreCull));
	}

	private void CameraPreCull(Camera _camera)
	{
		if (!ShouldRender(_camera))
		{
			return;
		}
		insideRendering = true;
		try
		{
			RenderReflection(_camera);
		}
		catch (Exception ex)
		{
			Debug.LogWarning("mirror couldn't render its reflection this frame: " + ex.Message, this);
		}
		finally
		{
			insideRendering = false;
		}
	}

	private bool ShouldRender(Camera _camera)
	{
		if (insideRendering)
		{
			return false;
		}
		if (!base.enabled || !mirrorRenderer || !mirrorRenderer.enabled)
		{
			return false;
		}
		if (!mirrorRenderer.sharedMaterial)
		{
			return false;
		}
		if (!_camera)
		{
			return false;
		}
		if ((_camera.cullingMask & (1 << mirrorRenderer.gameObject.layer)) == 0)
		{
			return false;
		}
		if (_camera.cameraType == CameraType.Reflection || _camera.cameraType == CameraType.Preview)
		{
			return false;
		}
		if (Vector3.Dot(GetSurfaceNormal(), _camera.transform.position - base.transform.position) <= 0f)
		{
			return false;
		}
		GeometryUtility.CalculateFrustumPlanes(_camera, frustumPlanes);
		if (!GeometryUtility.TestPlanesAABB(frustumPlanes, mirrorRenderer.bounds))
		{
			return false;
		}
		return true;
	}

	private bool RenderThrottled(Camera _sourceCamera)
	{
		if (distanceFadeCurrent >= 1f)
		{
			return true;
		}
		if (renderEveryNthFrame > 1 && !SourceCameraMoved(_sourceCamera) && Time.frameCount < renderFrameLast + renderEveryNthFrame)
		{
			return true;
		}
		renderFrameLast = Time.frameCount;
		renderCameraPositionLast = _sourceCamera.transform.position;
		renderCameraRotationLast = _sourceCamera.transform.rotation;
		return false;
	}

	private bool SourceCameraMoved(Camera _sourceCamera)
	{
		if ((_sourceCamera.transform.position - renderCameraPositionLast).sqrMagnitude > 1E-06f)
		{
			return true;
		}
		if (Quaternion.Angle(_sourceCamera.transform.rotation, renderCameraRotationLast) > 0.01f)
		{
			return true;
		}
		return false;
	}

	private float QualityFogDistanceScale()
	{
		if (!GraphicsManager.instance)
		{
			return 1f;
		}
		return GraphicsManager.instance.mirrorFogDistanceScale;
	}

	private bool QualityPixelLightsDisabled()
	{
		if (!GraphicsManager.instance)
		{
			return false;
		}
		return GraphicsManager.instance.mirrorPixelLightsDisabled;
	}

	private bool QualityDistanceCulling()
	{
		if (!GraphicsManager.instance)
		{
			return false;
		}
		return GraphicsManager.instance.mirrorDistanceCulling;
	}

	private float QualityResolutionScale()
	{
		if (!GraphicsManager.instance)
		{
			return 1f;
		}
		return GraphicsManager.instance.mirrorResolutionScale;
	}

	private void RenderReflection(Camera _sourceCamera)
	{
		DistanceFadeSet(_sourceCamera);
		if ((bool)reflectionTexture && RenderThrottled(_sourceCamera))
		{
			return;
		}
		EnsureResources();
		ResolveLayers();
		CopyCameraSettings(_sourceCamera, reflectionCamera);
		Vector3 position = base.transform.position;
		Vector3 vector = GetSurfaceNormal();
		float num = Mathf.Abs(Vector3.Dot(vector, _sourceCamera.transform.position - position));
		float zFar = _sourceCamera.farClipPlane;
		if (fogEnabled)
		{
			float num2 = 2f;
			zFar = Mathf.Min(_sourceCamera.farClipPlane, num + fogEndDistance * QualityFogDistanceScale() + num2);
		}
		int pixelLightCount = QualitySettings.pixelLightCount;
		bool softParticles = QualitySettings.softParticles;
		float shadowDistance = QualitySettings.shadowDistance;
		bool fog = RenderSettings.fog;
		bool flag = false;
		try
		{
			if (disablePixelLights || QualityPixelLightsDisabled())
			{
				QualitySettings.pixelLightCount = 0;
			}
			QualitySettings.softParticles = false;
			QualitySettings.shadowDistance = Mathf.Min(shadowDistance, zFar);
			RenderSettings.fog = false;
			float w = 0f - Vector3.Dot(vector, position) - clipPlaneOffset;
			Matrix4x4 matrix4x = PlaneReflectionMatrix(new Vector4(vector.x, vector.y, vector.z, w));
			Vector3 position2 = _sourceCamera.transform.position;
			Vector3 position3 = matrix4x.MultiplyPoint(position2);
			reflectionCamera.transform.position = position3;
			Vector3 forward = Vector3.Reflect(_sourceCamera.transform.forward, vector);
			Vector3 upwards = Vector3.Reflect(_sourceCamera.transform.up, vector);
			reflectionCamera.transform.rotation = Quaternion.LookRotation(forward, upwards);
			reflectionCamera.ResetWorldToCameraMatrix();
			Matrix4x4 worldToCameraMatrix = reflectionCamera.worldToCameraMatrix;
			reflectionCamera.ResetProjectionMatrix();
			if (clipBehindSurface)
			{
				Vector4 clipPlane = CameraSpacePlane(worldToCameraMatrix, position, vector, 1f);
				clipPlane.w = Mathf.Min(clipPlane.w, 0f - reflectionCamera.nearClipPlane);
				if (!ObliqueClipHasView(clipPlane))
				{
					return;
				}
				reflectionCamera.projectionMatrix = ObliqueProjection(clipPlane);
			}
			Matrix4x4 matrix4x2 = Matrix4x4.Perspective(Mathf.Min(179f, _sourceCamera.fieldOfView + cullingFovBoost), _sourceCamera.aspect, 0.05f, zFar);
			float num3 = 1f - 2f / (float)reflectionTextureSize;
			matrix4x2.m00 *= num3;
			matrix4x2.m11 *= num3;
			reflectionCamera.cullingMatrix = matrix4x2 * worldToCameraMatrix;
			if (fogEnabled)
			{
				FogPropertiesSet(num);
				reflectionCamera.targetTexture = null;
				reflectionCamera.SetTargetBuffers(reflectionRawTexture.colorBuffer, reflectionDepthTexture.depthBuffer);
			}
			else
			{
				reflectionCamera.targetTexture = reflectionTexture;
			}
			if (showLocalPlayer)
			{
				LocalVisualsShowStart();
				flag = true;
			}
			reflectionCamera.Render();
			if (fogEnabled)
			{
				FogPassApply();
			}
		}
		finally
		{
			if (flag)
			{
				LocalVisualsShowStop();
			}
			RenderSettings.fog = fog;
			QualitySettings.pixelLightCount = pixelLightCount;
			QualitySettings.softParticles = softParticles;
			QualitySettings.shadowDistance = shadowDistance;
		}
	}

	private void DistanceFadeSet(Camera _sourceCamera)
	{
		distanceFadeCurrent = 0f;
		if (renderDistanceMax > 0f && QualityDistanceCulling())
		{
			float num = renderDistanceMax * 0.7f;
			float num2 = renderDistanceMax * 0.9f;
			float value = Vector3.Distance(_sourceCamera.transform.position, base.transform.position);
			distanceFadeCurrent = Mathf.InverseLerp(num, num2, value);
		}
		if (propertyBlock == null)
		{
			propertyBlock = new MaterialPropertyBlock();
		}
		mirrorRenderer.GetPropertyBlock(propertyBlock);
		propertyBlock.SetFloat(distanceFadeProperty, distanceFadeCurrent);
		propertyBlock.SetColor(fogColorProperty, fogColor);
		mirrorRenderer.SetPropertyBlock(propertyBlock);
	}

	private Vector3 GetSurfaceNormal()
	{
		if (surfaceNormal == NormalAxis.Up)
		{
			return base.transform.up;
		}
		if (surfaceNormal == NormalAxis.Down)
		{
			return -base.transform.up;
		}
		if (surfaceNormal == NormalAxis.Forward)
		{
			return base.transform.forward;
		}
		if (surfaceNormal == NormalAxis.Back)
		{
			return -base.transform.forward;
		}
		if (surfaceNormal == NormalAxis.Right)
		{
			return base.transform.right;
		}
		return -base.transform.right;
	}

	private bool ObliqueClipHasView(Vector4 _clipPlane)
	{
		Vector4 vector = reflectionCamera.projectionMatrix.inverse * new Vector4(Mathf.Sign(_clipPlane.x), Mathf.Sign(_clipPlane.y), 1f, 1f);
		return Vector4.Dot(_clipPlane, vector) > 0f;
	}

	private Matrix4x4 ObliqueProjection(Vector4 _clipPlane)
	{
		float farClipPlane = reflectionCamera.farClipPlane;
		reflectionCamera.farClipPlane = farClipPlane * 2f;
		reflectionCamera.ResetProjectionMatrix();
		Matrix4x4 result = reflectionCamera.CalculateObliqueMatrix(_clipPlane);
		reflectionCamera.farClipPlane = farClipPlane;
		return result;
	}

	private void LocalVisualsShowStart()
	{
		activeLocalPlayer = SemiFunc.PlayerAvatarLocal();
		if (!activeLocalPlayer)
		{
			return;
		}
		EnsureMirrorFlashlight();
		EnsureMirrorBeam();
		if ((bool)mirrorBeam && (bool)mirrorBeam.mirrorSource)
		{
			realBeamLineLayer = mirrorBeam.mirrorSource.lineRenderer.gameObject.layer;
			realBeamOverChargeLayer = mirrorBeam.mirrorSource.lineRendererOverCharge.gameObject.layer;
			mirrorBeam.mirrorSource.lineRenderer.gameObject.layer = layerTopLayerOnly;
			mirrorBeam.mirrorSource.lineRendererOverCharge.gameObject.layer = layerTopLayerOnly;
		}
		if (localVisualRenderers == null || SemiFunc.PerSecond(10f, this))
		{
			GatherLocalVisualRenderers();
		}
		for (int i = 0; i < localVisualRenderers.Length; i++)
		{
			Renderer renderer = localVisualRenderers[i];
			if ((bool)renderer)
			{
				localVisualModes[i] = renderer.shadowCastingMode;
				localVisualLayersOriginal[i] = renderer.gameObject.layer;
				renderer.shadowCastingMode = ShadowCastingMode.On;
				renderer.gameObject.layer = layerMirrorReflection;
			}
		}
	}

	private void LocalVisualsShowStop()
	{
		if (localVisualRenderers != null)
		{
			for (int i = 0; i < localVisualRenderers.Length; i++)
			{
				Renderer renderer = localVisualRenderers[i];
				if ((bool)renderer)
				{
					renderer.shadowCastingMode = localVisualModes[i];
					renderer.gameObject.layer = localVisualLayersOriginal[i];
				}
			}
		}
		if ((bool)mirrorBeam && (bool)mirrorBeam.mirrorSource)
		{
			mirrorBeam.mirrorSource.lineRenderer.gameObject.layer = realBeamLineLayer;
			mirrorBeam.mirrorSource.lineRendererOverCharge.gameObject.layer = realBeamOverChargeLayer;
		}
	}

	private void EnsureMirrorFlashlight()
	{
		if ((bool)mirrorFlashlight)
		{
			return;
		}
		FlashlightController flashlightController = activeLocalPlayer.flashlightController;
		if ((bool)flashlightController)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(flashlightController.gameObject, activeLocalPlayer.transform);
			gameObject.name = "Mirror Flashlight";
			mirrorFlashlight = gameObject.GetComponent<FlashlightController>();
			mirrorFlashlight.mirrorClient = true;
			if ((bool)mirrorFlashlight.spotlight)
			{
				mirrorFlashlight.spotlight.cullingMask = 0;
			}
			FlashlightBob[] componentsInChildren = gameObject.GetComponentsInChildren<FlashlightBob>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].enabled = false;
			}
			FlashlightSprint[] componentsInChildren2 = gameObject.GetComponentsInChildren<FlashlightSprint>(includeInactive: true);
			for (int i = 0; i < componentsInChildren2.Length; i++)
			{
				componentsInChildren2[i].enabled = false;
			}
		}
	}

	private void EnsureMirrorBeam()
	{
		if (!mirrorBeam)
		{
			PhysGrabBeam physGrabBeam = (activeLocalPlayer.physGrabber ? activeLocalPlayer.physGrabber.physGrabBeamComponent : null);
			if ((bool)physGrabBeam)
			{
				GameObject obj = UnityEngine.Object.Instantiate(physGrabBeam.gameObject, activeLocalPlayer.transform);
				obj.name = "Mirror Grab Beam";
				obj.SetActive(value: true);
				mirrorBeam = obj.GetComponent<PhysGrabBeam>();
				mirrorBeam.mirrorClient = true;
				mirrorBeam.mirrorSource = physGrabBeam;
			}
		}
	}

	private void GatherLocalVisualRenderers()
	{
		gatherBuffer.Clear();
		activeLocalPlayer.transform.root.GetComponentsInChildren(includeInactive: true, gatherBuffer);
		localVisualFound.Clear();
		for (int i = 0; i < gatherBuffer.Count; i++)
		{
			Renderer renderer = gatherBuffer[i];
			if ((renderer.gameObject.layer == layerPlayerVisualsLocal || renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly) && !renderer.GetComponentInParent<FlashlightController>())
			{
				localVisualFound.Add(renderer);
			}
		}
		if (localVisualRenderers == null || localVisualRenderers.Length != localVisualFound.Count)
		{
			localVisualRenderers = new Renderer[localVisualFound.Count];
			localVisualModes = new ShadowCastingMode[localVisualFound.Count];
			localVisualLayersOriginal = new int[localVisualFound.Count];
		}
		localVisualFound.CopyTo(localVisualRenderers);
	}

	private void ResolveLayers()
	{
		if (!layersResolved)
		{
			layersResolved = true;
			layerMirrorReflection = LayerMask.NameToLayer("MirrorReflection");
			layerPlayerVisualsLocal = LayerMask.NameToLayer("PlayerVisualsLocal");
			layerTopLayer = LayerMask.NameToLayer("TopLayer");
			layerTopLayerOnly = LayerMask.NameToLayer("TopLayerOnly");
		}
	}

	private void EnsureResources()
	{
		int num = Mathf.Max(16, Mathf.RoundToInt((float)textureSize * resolutionScale * QualityResolutionScale()));
		if (!reflectionTexture || reflectionTextureSize != num || reflectionDepthActive != fogEnabled)
		{
			if ((bool)reflectionTexture)
			{
				UnityEngine.Object.DestroyImmediate(reflectionTexture);
			}
			if ((bool)reflectionRawTexture)
			{
				UnityEngine.Object.DestroyImmediate(reflectionRawTexture);
			}
			if ((bool)reflectionDepthTexture)
			{
				UnityEngine.Object.DestroyImmediate(reflectionDepthTexture);
			}
			reflectionRawTexture = null;
			reflectionDepthTexture = null;
			int depth = 24;
			if (fogEnabled)
			{
				depth = 0;
			}
			reflectionTexture = new RenderTexture(num, num, depth);
			reflectionTexture.name = "mirror reflection " + GetInstanceID();
			reflectionTexture.isPowerOfTwo = true;
			reflectionTexture.hideFlags = HideFlags.DontSave;
			reflectionTextureSize = num;
			reflectionDepthActive = fogEnabled;
			if (fogEnabled)
			{
				reflectionRawTexture = new RenderTexture(num, num, 0);
				reflectionRawTexture.name = "mirror reflection raw " + GetInstanceID();
				reflectionRawTexture.isPowerOfTwo = true;
				reflectionRawTexture.hideFlags = HideFlags.DontSave;
				reflectionDepthTexture = new RenderTexture(num, num, 24, RenderTextureFormat.Depth);
				reflectionDepthTexture.name = "mirror reflection depth " + GetInstanceID();
				reflectionDepthTexture.isPowerOfTwo = true;
				reflectionDepthTexture.hideFlags = HideFlags.DontSave;
				reflectionDepthTexture.filterMode = FilterMode.Point;
			}
			if (propertyBlock == null)
			{
				propertyBlock = new MaterialPropertyBlock();
			}
			mirrorRenderer.GetPropertyBlock(propertyBlock);
			propertyBlock.SetTexture(reflectionTexProperty, reflectionTexture);
			mirrorRenderer.SetPropertyBlock(propertyBlock);
		}
		if (fogEnabled)
		{
			EnsureFogMaterial();
		}
		if (!reflectionCamera)
		{
			GameObject gameObject = new GameObject("mirror reflection cam " + GetInstanceID(), typeof(Camera), typeof(Skybox));
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			reflectionCamera = gameObject.GetComponent<Camera>();
			reflectionCamera.enabled = false;
			reflectionCamera.cameraType = CameraType.Reflection;
			reflectionSkybox = gameObject.GetComponent<Skybox>();
		}
	}

	private void CopyCameraSettings(Camera _source, Camera _destination)
	{
		_destination.backgroundColor = _source.backgroundColor;
		_destination.farClipPlane = _source.farClipPlane;
		_destination.nearClipPlane = 0.01f;
		_destination.orthographic = _source.orthographic;
		_destination.fieldOfView = _source.fieldOfView;
		_destination.aspect = _source.aspect;
		_destination.orthographicSize = _source.orthographicSize;
		_destination.cullingMask = -17 & reflectLayers.value;
		if (layerMirrorReflection >= 0)
		{
			_destination.cullingMask |= 1 << layerMirrorReflection;
		}
		if (layerTopLayer >= 0)
		{
			_destination.cullingMask &= ~(1 << layerTopLayer);
		}
		if (layerTopLayerOnly >= 0)
		{
			_destination.cullingMask &= ~(1 << layerTopLayerOnly);
		}
		_destination.allowHDR = false;
		_destination.allowMSAA = false;
		_destination.renderingPath = RenderingPath.Forward;
		_destination.depthTextureMode = DepthTextureMode.Depth;
		_destination.useOcclusionCulling = false;
		if (fogEnabled)
		{
			_destination.clearFlags = CameraClearFlags.Color;
			_destination.backgroundColor = fogColor;
		}
		else if (reflectSkybox)
		{
			_destination.clearFlags = CameraClearFlags.Skybox;
			Skybox component = _source.GetComponent<Skybox>();
			if ((bool)component && (bool)reflectionSkybox && (bool)component.material)
			{
				reflectionSkybox.material = component.material;
			}
		}
		else
		{
			_destination.clearFlags = _source.clearFlags;
		}
	}

	private void EnsureFogMaterial()
	{
		if ((bool)fogBlitMaterial)
		{
			return;
		}
		Shader shader = fogBlitShader;
		if (!shader)
		{
			shader = Shader.Find("Hidden/Semiwork/MirrorFog");
		}
		if (!shader)
		{
			if (!fogShaderWarned)
			{
				Debug.LogWarning("mirror is missing its fog shader, reflection will show up unfogged", this);
			}
			fogShaderWarned = true;
		}
		else
		{
			fogBlitMaterial = new Material(shader);
			fogBlitMaterial.hideFlags = HideFlags.HideAndDontSave;
		}
	}

	private void FogPropertiesSet(float _surfaceDistance)
	{
		if ((bool)fogBlitMaterial)
		{
			Matrix4x4 inverse = (GL.GetGPUProjectionMatrix(reflectionCamera.projectionMatrix, renderIntoTexture: true) * reflectionCamera.worldToCameraMatrix).inverse;
			float num = QualityFogDistanceScale();
			fogBlitMaterial.SetTexture(reflectionDepthTexProperty, reflectionDepthTexture);
			fogBlitMaterial.SetMatrix(inverseViewProjectionProperty, inverse);
			fogBlitMaterial.SetVector(cameraPositionProperty, reflectionCamera.transform.position);
			fogBlitMaterial.SetColor(fogColorProperty, fogColor);
			fogBlitMaterial.SetVector(fogParamsProperty, new Vector4(_surfaceDistance + fogStartDistance * num, _surfaceDistance + fogEndDistance * num, 1f, 0f));
		}
	}

	private void FogPassApply()
	{
		RenderTexture active = RenderTexture.active;
		if ((bool)fogBlitMaterial)
		{
			Graphics.Blit(reflectionRawTexture, reflectionTexture, fogBlitMaterial);
		}
		else
		{
			Graphics.Blit(reflectionRawTexture, reflectionTexture);
		}
		RenderTexture.active = active;
	}

	private void CleanUp()
	{
		if ((bool)reflectionCamera)
		{
			UnityEngine.Object.DestroyImmediate(reflectionCamera.gameObject);
			reflectionCamera = null;
		}
		if ((bool)reflectionTexture)
		{
			UnityEngine.Object.DestroyImmediate(reflectionTexture);
			reflectionTexture = null;
		}
		if ((bool)reflectionRawTexture)
		{
			UnityEngine.Object.DestroyImmediate(reflectionRawTexture);
			reflectionRawTexture = null;
		}
		if ((bool)reflectionDepthTexture)
		{
			UnityEngine.Object.DestroyImmediate(reflectionDepthTexture);
			reflectionDepthTexture = null;
		}
		if ((bool)fogBlitMaterial)
		{
			UnityEngine.Object.DestroyImmediate(fogBlitMaterial);
			fogBlitMaterial = null;
		}
	}

	private static Matrix4x4 PlaneReflectionMatrix(Vector4 _plane)
	{
		Vector3 vector = new Vector3(_plane.x, _plane.y, _plane.z);
		float w = _plane.w;
		Matrix4x4 identity = Matrix4x4.identity;
		identity.SetColumn(0, new Vector4(1f - 2f * vector.x * vector.x, -2f * vector.x * vector.y, -2f * vector.x * vector.z, 0f));
		identity.SetColumn(1, new Vector4(-2f * vector.x * vector.y, 1f - 2f * vector.y * vector.y, -2f * vector.y * vector.z, 0f));
		identity.SetColumn(2, new Vector4(-2f * vector.x * vector.z, -2f * vector.y * vector.z, 1f - 2f * vector.z * vector.z, 0f));
		identity.SetColumn(3, new Vector4(-2f * w * vector.x, -2f * w * vector.y, -2f * w * vector.z, 1f));
		return identity;
	}

	private Vector4 CameraSpacePlane(Matrix4x4 _worldToCamera, Vector3 _position, Vector3 _normal, float _sign)
	{
		Vector3 point = _position + _normal * clipPlaneOffset;
		Vector3 lhs = _worldToCamera.MultiplyPoint(point);
		Vector3 rhs = _worldToCamera.MultiplyVector(_normal).normalized * _sign;
		return new Vector4(rhs.x, rhs.y, rhs.z, 0f - Vector3.Dot(lhs, rhs));
	}
}
