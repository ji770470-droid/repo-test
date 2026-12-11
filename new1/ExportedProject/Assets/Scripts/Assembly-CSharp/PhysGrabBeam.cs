using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class PhysGrabBeam : MonoBehaviour
{
	public PlayerAvatar playerAvatar;

	public Transform PhysGrabPointOrigin;

	public Transform PhysGrabPointOriginClient;

	public Transform PhysGrabPointOriginLocal;

	public bool mirrorClient;

	public PhysGrabBeam mirrorSource;

	public Transform PhysGrabPoint;

	public Transform PhysGrabPointPuller;

	public Material greenScreenMaterial;

	private Material originalMaterial;

	[HideInInspector]
	public Vector3 physGrabPointPullerSmoothPosition;

	public float CurveStrength = 1f;

	public int CurveResolution = 20;

	public LineRenderer lineRendererOverCharge;

	[Header("Texture Scrolling")]
	public Vector2 scrollSpeed = new Vector2(5f, 0f);

	[HideInInspector]
	public Vector2 originalScrollSpeed;

	public LineRenderer lineRenderer;

	[HideInInspector]
	public Material lineMaterial;

	private Material lineMaterialOverCharge;

	private Vector3[] curvePointsOverChargeOffsets;

	public Transform overchargeImpact;

	private List<ParticleSystem> overchargeParticles = new List<ParticleSystem>();

	public Sound soundOverchargeImpact;

	private Color overChargeColorOriginal;

	private Color overrideBeamEffectColor;

	private float overrideBeamEffectStrength;

	private float overrideBeamEffectTimer;

	private bool overrideBeamEffectActive;

	[Header("Grab Disable")]
	public ParticleSystem grabDisableLoopParticle;

	public Light grabDisableLoopLight;

	public Transform grabDisableZapImpact;

	public Sound soundGrabDisableZap;

	public Sound soundGrabberOff;

	private List<ParticleSystem> grabDisableZapParticles = new List<ParticleSystem>();

	private float grabDisableLoopLightOriginalIntensity;

	private bool grabDisableLoopActive;

	private void Start()
	{
		if (!PhysGrabPointOriginLocal)
		{
			PhysGrabPointOriginLocal = PhysGrabPointOrigin;
		}
		if (!playerAvatar.isLocal)
		{
			PhysGrabPointOrigin = PhysGrabPointOriginClient;
		}
		if (mirrorClient)
		{
			PhysGrabPointOrigin = PhysGrabPointOriginClient;
			int layer = LayerMask.NameToLayer("MirrorReflection");
			Transform[] componentsInChildren = GetComponentsInChildren<Transform>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].gameObject.layer = layer;
			}
		}
		originalScrollSpeed = scrollSpeed;
		originalMaterial = lineRenderer.material;
		lineMaterial = lineRenderer.material;
		lineMaterialOverCharge = lineRendererOverCharge.material;
		overChargeColorOriginal = lineMaterialOverCharge.GetColor("_Color");
		overchargeParticles.AddRange(overchargeImpact.GetComponentsInChildren<ParticleSystem>());
		overchargeImpact.parent = playerAvatar.transform.parent;
		lineRenderer.enabled = false;
		if ((bool)grabDisableZapImpact)
		{
			grabDisableZapParticles.AddRange(grabDisableZapImpact.GetComponentsInChildren<ParticleSystem>());
			grabDisableZapImpact.parent = playerAvatar.transform.parent;
		}
		if ((bool)grabDisableLoopParticle)
		{
			grabDisableLoopParticle.transform.SetParent(PhysGrabPointOrigin, worldPositionStays: false);
			ParticleSystem.EmissionModule emission = grabDisableLoopParticle.emission;
			emission.enabled = false;
			if (grabDisableLoopParticle.isPlaying)
			{
				grabDisableLoopParticle.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
			}
		}
		if ((bool)grabDisableLoopLight)
		{
			grabDisableLoopLight.transform.SetParent(PhysGrabPointOrigin, worldPositionStays: false);
			grabDisableLoopLightOriginalIntensity = grabDisableLoopLight.intensity;
			if (grabDisableLoopLightOriginalIntensity <= 0f)
			{
				grabDisableLoopLightOriginalIntensity = 1f;
			}
			grabDisableLoopLight.enabled = false;
		}
		grabDisableLoopActive = false;
	}

	private void LateUpdate()
	{
		if (mirrorClient && (bool)mirrorSource)
		{
			lineRenderer.enabled = mirrorSource.lineRenderer.enabled;
			PhysGrabPoint = mirrorSource.PhysGrabPoint;
			PhysGrabPointPuller = mirrorSource.PhysGrabPointPuller;
			physGrabPointPullerSmoothPosition = mirrorSource.physGrabPointPullerSmoothPosition;
			overrideBeamEffectColor = mirrorSource.overrideBeamEffectColor;
			overrideBeamEffectStrength = mirrorSource.overrideBeamEffectStrength;
			overrideBeamEffectTimer = mirrorSource.overrideBeamEffectTimer;
			MirrorMaterialsSync();
		}
		if (!mirrorClient)
		{
			OverrideBeamEffectTick();
		}
		if (!lineRenderer.enabled)
		{
			if (lineRendererOverCharge.enabled)
			{
				lineRendererOverCharge.enabled = false;
			}
			return;
		}
		DrawCurve();
		if (!mirrorClient)
		{
			ScrollTexture();
		}
	}

	private void MirrorMaterialsSync()
	{
		if (lineRenderer.sharedMaterial != mirrorSource.lineRenderer.sharedMaterial)
		{
			lineRenderer.sharedMaterial = mirrorSource.lineRenderer.sharedMaterial;
		}
		if (lineRendererOverCharge.sharedMaterial != mirrorSource.lineRendererOverCharge.sharedMaterial)
		{
			lineRendererOverCharge.sharedMaterial = mirrorSource.lineRendererOverCharge.sharedMaterial;
		}
	}

	public void OverrideBeamEffect(Color _color, float _strength)
	{
		overrideBeamEffectColor = _color;
		overrideBeamEffectStrength = _strength;
		overrideBeamEffectTimer = 0.1f;
	}

	private void OverrideBeamEffectTick()
	{
		if (overrideBeamEffectTimer <= 0f && overrideBeamEffectActive)
		{
			lineMaterialOverCharge.SetColor("_Color", overChargeColorOriginal);
			overrideBeamEffectActive = false;
		}
		if (overrideBeamEffectTimer > 0f)
		{
			if (!overrideBeamEffectActive || lineMaterialOverCharge.GetColor("_Color") != overrideBeamEffectColor)
			{
				lineMaterialOverCharge.SetColor("_Color", overrideBeamEffectColor);
				overrideBeamEffectActive = true;
			}
			overrideBeamEffectTimer -= Time.deltaTime;
		}
	}

	private void PlayAllOverchargeParticles()
	{
		foreach (ParticleSystem overchargeParticle in overchargeParticles)
		{
			overchargeParticle.Play();
		}
	}

	public void GrabDisableLoopActive(bool _active)
	{
		if (grabDisableLoopActive == _active)
		{
			return;
		}
		grabDisableLoopActive = _active;
		if ((bool)grabDisableLoopParticle)
		{
			ParticleSystem.EmissionModule emission = grabDisableLoopParticle.emission;
			emission.enabled = _active;
			if (_active && !grabDisableLoopParticle.isPlaying)
			{
				grabDisableLoopParticle.Play();
			}
			if (!_active)
			{
				grabDisableLoopParticle.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
			}
		}
		if ((bool)grabDisableLoopLight)
		{
			grabDisableLoopLight.enabled = _active;
			if (_active)
			{
				grabDisableLoopLight.intensity = grabDisableLoopLightOriginalIntensity;
			}
		}
	}

	public void GrabDisableZap(Vector3 _position)
	{
		if ((bool)grabDisableZapImpact)
		{
			grabDisableZapImpact.position = _position;
			foreach (ParticleSystem grabDisableZapParticle in grabDisableZapParticles)
			{
				grabDisableZapParticle.Play();
			}
		}
		soundGrabDisableZap.Play(_position);
		soundGrabberOff.Play(_position);
	}

	private void OnEnable()
	{
		physGrabPointPullerSmoothPosition = PhysGrabPointPuller.position;
		if ((bool)VideoGreenScreen.instance)
		{
			lineMaterial = greenScreenMaterial;
			GetComponent<LineRenderer>().material = greenScreenMaterial;
		}
	}

	private void OnDisable()
	{
		lineMaterial = originalMaterial;
		if ((bool)lineRenderer)
		{
			lineRenderer.material = originalMaterial;
		}
	}

	public void OverChargeLaunchPlayer()
	{
		if (playerAvatar.isLocal)
		{
			CameraGlitch.Instance.PlayLong();
			PhysGrabber.instance.physGrabBeamOverChargeFloat = 0.5f;
			playerAvatar.physGrabber.ReleaseObject(-1);
		}
		Vector3 vector = -playerAvatar.localCamera.GetOverrideTransform().forward * 0.14f;
		vector += Vector3.up * 0.7f;
		overchargeImpact.rotation = Quaternion.LookRotation(vector);
		overchargeImpact.position = PhysGrabPointOrigin.position;
		if (playerAvatar.isLocal)
		{
			playerAvatar.tumble.TumbleRequest(_isTumbling: true, _playerInput: false);
			playerAvatar.tumble.TumbleForce(vector * 25f);
			playerAvatar.tumble.TumbleTorque(-playerAvatar.transform.forward * 45f);
			playerAvatar.tumble.TumbleOverrideTime(2.2f);
			playerAvatar.tumble.ImpactHurtSet(3f, 20);
		}
		soundOverchargeImpact.Play(overchargeImpact.position);
		PlayAllOverchargeParticles();
		curvePointsOverChargeOffsets = new Vector3[CurveResolution];
	}

	private void DrawCurve()
	{
		if (!PhysGrabPointPuller || !PhysGrabPointOrigin || !PhysGrabPoint)
		{
			return;
		}
		bool flag = false;
		float num = (float)(int)playerAvatar.physGrabber.physGrabBeamOverCharge / 2f;
		bool flag2 = num > 0.05f && (bool)playerAvatar.physGrabber.grabbedPhysGrabObject && playerAvatar.physGrabber.grabbedPhysGrabObject.isEnemy;
		if (overrideBeamEffectTimer > 0f)
		{
			num = Mathf.Max(num, overrideBeamEffectStrength * 100f);
			flag2 = true;
		}
		if (!flag2)
		{
			if (lineRendererOverCharge.enabled)
			{
				lineRendererOverCharge.enabled = false;
			}
		}
		else
		{
			if (!lineRendererOverCharge.enabled)
			{
				lineRendererOverCharge.enabled = true;
			}
			flag = true;
			lineRendererOverCharge.widthMultiplier = 0.5f * (num / 100f);
		}
		Vector3[] array = new Vector3[CurveResolution];
		Vector3[] array2 = new Vector3[CurveResolution];
		Vector3 position = PhysGrabPointPuller.position;
		physGrabPointPullerSmoothPosition = Vector3.Lerp(physGrabPointPullerSmoothPosition, position, Time.deltaTime * 10f);
		Vector3 p = physGrabPointPullerSmoothPosition * CurveStrength;
		if (flag && SemiFunc.PerSecond(15f, this))
		{
			float num2 = num / 100f;
			curvePointsOverChargeOffsets = new Vector3[CurveResolution];
			float num3 = 0.1f + 0.2f * num2;
			for (int i = 0; i < CurveResolution; i++)
			{
				curvePointsOverChargeOffsets[i] = new Vector3(UnityEngine.Random.Range(0f - num3, num3), UnityEngine.Random.Range(0f - num3, num3), UnityEngine.Random.Range(0f - num3, num3));
			}
		}
		for (int j = 0; j < CurveResolution; j++)
		{
			float num4 = (float)j / ((float)CurveResolution - 1f);
			if (playerAvatar.physGrabber.grabState == PhysGrabber.GrabState.Climb)
			{
				array[j] = Vector3.Lerp(PhysGrabPointOrigin.position, PhysGrabPoint.position, num4);
				Vector3 vector = Vector3.up * Mathf.Sin(Time.time * 10f + num4 * 4f) * 0.1f;
				vector *= Mathf.Sin(num4 * MathF.PI);
				array[j] += vector;
				continue;
			}
			array[j] = CalculateBezierPoint(num4, PhysGrabPointOrigin.position, p, PhysGrabPoint.position);
			if (flag && curvePointsOverChargeOffsets != null)
			{
				array2[j] = array[j];
				curvePointsOverChargeOffsets[j] = Vector3.Lerp(curvePointsOverChargeOffsets[j], Vector3.zero, Time.deltaTime * 30f);
				array2[j] += curvePointsOverChargeOffsets[j];
			}
		}
		lineRenderer.positionCount = CurveResolution;
		lineRenderer.SetPositions(array);
		if (flag)
		{
			lineRendererOverCharge.positionCount = CurveResolution;
			lineRendererOverCharge.SetPositions(array2);
		}
	}

	private Vector3 CalculateBezierPoint(float t, Vector3 p0, Vector3 p1, Vector3 p2)
	{
		return Mathf.Pow(1f - t, 2f) * p0 + 2f * (1f - t) * t * p1 + Mathf.Pow(t, 2f) * p2;
	}

	private void ScrollTexture()
	{
		if ((bool)lineMaterial)
		{
			if (playerAvatar.physGrabber.colorState == 1)
			{
				lineMaterial.mainTextureScale = new Vector2(-1f, 1f);
			}
			else
			{
				lineMaterial.mainTextureScale = new Vector2(1f, 1f);
			}
			Vector2 mainTextureOffset = Time.time * scrollSpeed;
			lineMaterial.mainTextureOffset = mainTextureOffset;
			if (lineRendererOverCharge.enabled)
			{
				lineMaterialOverCharge.mainTextureOffset = mainTextureOffset;
			}
		}
	}
}
