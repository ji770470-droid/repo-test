using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(100)]
public class EnemySnatcherTeleportVisual : MonoBehaviour
{
	private enum TeleportState
	{
		None = 0,
		SpawnIn = 1,
		TeleportOut = 2
	}

	private EnemySnatcherVisuals visuals;

	private BotSystemSpringPoseAnimator poseAnimator;

	private BotSystemSpringPoseAnimatorWalk walkSystem;

	private TeleportState teleportState;

	private float teleportTimer;

	private float teleportTime;

	private int particleStreamIndex;

	private float burstTimer;

	private Transform modelRoot;

	private Transform modelRootParent;

	private int modelRootSiblingIndex;

	private Vector3 modelRootLocalPosition;

	private Quaternion modelRootLocalRotation;

	private Vector3 modelRootLocalScale;

	private Transform portalAnchor;

	private Vector3 portalAnchorLocalPosition;

	private Vector3 portalAnchorLocalForward;

	private Transform rigOffset;

	private Transform portalRoot;

	private Transform portalCore;

	private Transform portalShellA;

	private Transform portalShellB;

	private Light portalLight;

	private Mesh portalMesh;

	private static Mesh portalMeshShared;

	private static GameObject portalParticleSourceShared;

	private Material portalCoreMaterial;

	private Material portalShellMaterialA;

	private Material portalShellMaterialB;

	private ParticleSystem particleSuck;

	private ParticleSystem particlePoof;

	private ParticleSystem particleCracks;

	private readonly List<Material> runtimeMaterials = new List<Material>();

	private Vector3 portalWorldPosition;

	private Quaternion portalWorldRotation;

	internal float OutVisibility { get; private set; } = 1f;

	internal bool Active => teleportState != TeleportState.None;

	internal void Setup(EnemySnatcherVisuals _visuals, BotSystemSpringPoseAnimator _poseAnimator, BotSystemSpringPoseAnimatorWalk _walkSystem)
	{
		visuals = _visuals;
		poseAnimator = _poseAnimator;
		walkSystem = _walkSystem;
		if (!rigOffset && (bool)poseAnimator && (bool)poseAnimator.modelRoot)
		{
			modelRoot = poseAnimator.modelRoot;
			modelRootParent = modelRoot.parent;
			modelRootSiblingIndex = modelRoot.GetSiblingIndex();
			modelRootLocalPosition = modelRoot.localPosition;
			modelRootLocalRotation = modelRoot.localRotation;
			modelRootLocalScale = modelRoot.localScale;
			GameObject gameObject = new GameObject("Snatcher Teleport Rig Offset");
			rigOffset = gameObject.transform;
			rigOffset.SetParent(modelRootParent, worldPositionStays: false);
			rigOffset.SetSiblingIndex(modelRootSiblingIndex);
			modelRoot.SetParent(rigOffset, worldPositionStays: false);
			PortalCreate();
			ResetVisual();
		}
	}

	internal void SpawnIn(float _time)
	{
		if (teleportState == TeleportState.SpawnIn)
		{
			teleportTime = Mathf.Max(teleportTime, Mathf.Max(0.1f, _time));
		}
		else
		{
			TeleportBegin(TeleportState.SpawnIn, _time);
		}
	}

	internal void TeleportOut(float _time)
	{
		if (teleportState == TeleportState.TeleportOut)
		{
			teleportTime = Mathf.Max(teleportTime, Mathf.Max(0.1f, _time));
		}
		else
		{
			TeleportBegin(TeleportState.TeleportOut, _time);
		}
	}

	internal void ResetVisual()
	{
		teleportState = TeleportState.None;
		teleportTimer = 0f;
		teleportTime = 0f;
		OutVisibility = 1f;
		particleStreamIndex = 0;
		burstTimer = 0f;
		portalAnchor = null;
		RigReset();
		if ((bool)modelRoot)
		{
			modelRoot.localPosition = modelRootLocalPosition;
			modelRoot.localRotation = modelRootLocalRotation;
			modelRoot.localScale = modelRootLocalScale;
		}
		ParticleStop();
		if ((bool)portalRoot)
		{
			portalRoot.gameObject.SetActive(value: false);
		}
	}

	private void OnDisable()
	{
		ResetVisual();
	}

	private void OnDestroy()
	{
		if ((bool)modelRoot)
		{
			modelRoot.SetParent(modelRootParent, worldPositionStays: false);
			modelRoot.localPosition = modelRootLocalPosition;
			modelRoot.localRotation = modelRootLocalRotation;
			modelRoot.localScale = modelRootLocalScale;
			modelRoot.SetSiblingIndex(modelRootSiblingIndex);
		}
		RuntimeDestroy(rigOffset ? rigOffset.gameObject : null);
		RuntimeDestroy(portalRoot ? portalRoot.gameObject : null);
		foreach (Material runtimeMaterial in runtimeMaterials)
		{
			RuntimeDestroy(runtimeMaterial);
		}
		runtimeMaterials.Clear();
	}

	private void Update()
	{
		if (teleportState == TeleportState.None)
		{
			return;
		}
		if (!rigOffset)
		{
			Setup(visuals, poseAnimator, walkSystem);
			if (!rigOffset)
			{
				return;
			}
		}
		if (teleportState == TeleportState.SpawnIn)
		{
			PortalPoseTrack();
		}
		if ((bool)poseAnimator)
		{
			poseAnimator.CullingVisualOverride(0.1f);
		}
		if ((bool)walkSystem)
		{
			walkSystem.StopWalk();
		}
		float previousTimer = teleportTimer;
		teleportTimer = Mathf.Min(teleportTime, teleportTimer + Time.deltaTime);
		float progress = Mathf.Clamp01(teleportTimer / Mathf.Max(0.1f, teleportTime));
		if (teleportState == TeleportState.TeleportOut)
		{
			float num = TeleportOutCollapseGet(progress);
			OutVisibility = 1f - num * num;
		}
		PortalTick(progress);
		ParticleTick(previousTimer);
		if (!(teleportTimer < teleportTime))
		{
			TeleportComplete();
		}
	}

	private void TeleportComplete()
	{
		bool num = teleportState == TeleportState.SpawnIn;
		if (teleportState == TeleportState.TeleportOut)
		{
			OutVisibility = 0f;
		}
		teleportState = TeleportState.None;
		if (num)
		{
			RigReset();
		}
		ParticleStop();
		if ((bool)portalRoot)
		{
			portalRoot.gameObject.SetActive(value: false);
		}
		if (num && (bool)poseAnimator)
		{
			poseAnimator.CullingVisualOverride(0.5f);
		}
	}

	private void LateUpdate()
	{
		if (!rigOffset)
		{
			return;
		}
		if (teleportState == TeleportState.None)
		{
			if (OutVisibility <= 0f)
			{
				rigOffset.localScale = Vector3.zero;
			}
		}
		else
		{
			float progress = Mathf.Clamp01(teleportTimer / Mathf.Max(0.1f, teleportTime));
			RigTick(progress);
		}
	}

	private void TeleportBegin(TeleportState _state, float _time)
	{
		Setup(visuals, poseAnimator, walkSystem);
		if ((bool)rigOffset)
		{
			teleportState = _state;
			OutVisibility = 1f;
			teleportTime = Mathf.Max(0.1f, _time);
			teleportTimer = 0f;
			particleStreamIndex = 0;
			burstTimer = ((_state == TeleportState.TeleportOut) ? (teleportTime * 0.82f) : (teleportTime * 0.08f));
			Transform transform = (((bool)visuals && (bool)visuals.enemy && (bool)visuals.enemy.CenterTransform) ? visuals.enemy.CenterTransform : modelRoot);
			if ((bool)visuals && (bool)visuals.enemy)
			{
				portalAnchor = visuals.enemy.transform;
			}
			else if ((bool)visuals)
			{
				portalAnchor = visuals.transform;
			}
			else
			{
				portalAnchor = base.transform;
			}
			portalAnchorLocalPosition = portalAnchor.InverseTransformPoint(transform.position);
			Vector3 vector = (visuals ? visuals.transform.forward : base.transform.forward);
			vector.y = 0f;
			if (vector.sqrMagnitude <= 0.0001f)
			{
				vector = Vector3.forward;
			}
			portalAnchorLocalForward = portalAnchor.InverseTransformDirection(vector.normalized);
			PortalPoseTrack();
			RigReset();
			ParticleStop();
			if ((bool)walkSystem)
			{
				walkSystem.StopWalk(_immediate: true);
			}
			if ((bool)portalRoot)
			{
				portalRoot.gameObject.SetActive(value: true);
				portalRoot.position = portalWorldPosition;
				portalRoot.rotation = portalWorldRotation;
			}
			ParticlePlay();
			PortalBurst(_state == TeleportState.SpawnIn, (_state == TeleportState.SpawnIn) ? 28 : 12, 0f);
			PortalTick(0f);
		}
	}

	private void PortalPoseTrack()
	{
		if ((bool)portalAnchor)
		{
			portalWorldPosition = portalAnchor.TransformPoint(portalAnchorLocalPosition);
			Vector3 vector = portalAnchor.TransformDirection(portalAnchorLocalForward);
			vector.y = 0f;
			if (vector.sqrMagnitude <= 0.0001f)
			{
				vector = Vector3.forward;
			}
			portalWorldRotation = Quaternion.LookRotation(vector.normalized, Vector3.up);
		}
	}

	internal static float TeleportOutCollapseGet(float _progress)
	{
		return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 1f, _progress));
	}

	private void RigTick(float _progress)
	{
		if ((bool)rigOffset && (bool)modelRootParent)
		{
			float num2;
			float num3;
			Vector3 vector;
			if (teleportState == TeleportState.TeleportOut)
			{
				float num = TeleportOutCollapseGet(_progress);
				num2 = Mathf.Lerp(1f, 0.018f, num * num);
				num3 = 900f * num * num;
				float num4 = Mathf.Sin(_progress * MathF.PI) * 0.28f * (1f - num * 0.55f);
				float num5 = _progress * MathF.PI * 8f;
				vector = new Vector3(Mathf.Cos(num5) * num4, Mathf.Sin(num5 * 0.5f) * num4 * 0.45f, Mathf.Sin(num5) * num4);
			}
			else
			{
				float num6 = Mathf.SmoothStep(0f, 1f, _progress);
				num2 = num6;
				num3 = -720f * (1f - num6) * (1f - num6);
				float num7 = (1f - num6) * 0.2f;
				float f = (1f - _progress) * MathF.PI * 7f;
				vector = new Vector3(Mathf.Cos(f) * num7, Mathf.Sin(_progress * MathF.PI) * 0.2f, Mathf.Sin(f) * num7 - (1f - num6) * 0.55f);
			}
			Vector3 vector2 = modelRootParent.InverseTransformPoint(portalWorldPosition);
			Quaternion quaternion = Quaternion.Euler(num3 * 0.16f, num3, num3 * 0.32f);
			rigOffset.localRotation = quaternion;
			rigOffset.localScale = Vector3.one * num2;
			rigOffset.localPosition = vector2 - quaternion * (vector2 * num2) + vector;
		}
	}

	internal void RigReset()
	{
		if ((bool)rigOffset)
		{
			rigOffset.localPosition = Vector3.zero;
			rigOffset.localRotation = Quaternion.identity;
			rigOffset.localScale = Vector3.one;
		}
	}

	private Color PortalColor(float _alpha = 1f, float _brightness = 1f)
	{
		Color color = (((bool)visuals && (bool)visuals.enemySnatcher) ? visuals.enemySnatcher.deathEffectColor : new Color(1f, 0f, 0.65942335f));
		if (teleportState == TeleportState.SpawnIn)
		{
			color = new Color(1f, 0.04f, 0.3f);
		}
		return new Color(color.r * _brightness, color.g * _brightness, color.b * _brightness, _alpha);
	}

	private void PortalCreate()
	{
		GameObject gameObject = new GameObject("Snatcher Teleport Diamond");
		portalRoot = gameObject.transform;
		portalRoot.SetParent(visuals ? visuals.transform : base.transform, worldPositionStays: false);
		if (!portalMeshShared)
		{
			portalMeshShared = Resources.Load<Mesh>("Enemies/Snatcher Teleport Diamond");
		}
		portalMesh = portalMeshShared;
		portalCoreMaterial = PortalMaterial(PortalColor(0.98f, 0.02f));
		portalShellMaterialA = PortalMaterial(PortalColor(0.38f));
		portalShellMaterialB = PortalMaterial(PortalColor(0.24f, 0.65f));
		portalCore = DiamondCreate("Core", portalCoreMaterial, 10);
		portalShellA = DiamondCreate("Shell A", portalShellMaterialA, 9);
		portalShellB = DiamondCreate("Shell B", portalShellMaterialB, 8);
		portalLight = gameObject.AddComponent<Light>();
		portalLight.type = LightType.Point;
		portalLight.range = 4.5f;
		portalLight.shadows = LightShadows.None;
		particleSuck = BorrowParticle("Suck Particles Buildup", PortalColor());
		particlePoof = BorrowParticle("Particles Poof", PortalColor());
		particleCracks = BorrowParticle("Particle Cracks Suck In", PortalColor(1f, 0.65f));
		portalRoot.gameObject.SetActive(value: false);
	}

	private Transform DiamondCreate(string _name, Material _material, int _sortingOrder)
	{
		GameObject obj = new GameObject(_name);
		Transform transform = obj.transform;
		transform.SetParent(portalRoot, worldPositionStays: false);
		obj.AddComponent<MeshFilter>().sharedMesh = portalMesh;
		MeshRenderer meshRenderer = obj.AddComponent<MeshRenderer>();
		meshRenderer.sharedMaterial = _material;
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		meshRenderer.receiveShadows = false;
		meshRenderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
		meshRenderer.sortingOrder = _sortingOrder;
		return transform;
	}

	private void PortalTick(float _progress)
	{
		if ((bool)portalRoot)
		{
			portalRoot.position = portalWorldPosition;
			portalRoot.rotation = portalWorldRotation;
			_progress = Mathf.Clamp01(_progress * 2f);
			float num = ((_progress <= 0.15f) ? Mathf.SmoothStep(0f, 1f, _progress / 0.15f) : (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 1f, _progress))));
			Color color;
			Color color2;
			Color color3;
			if (teleportState == TeleportState.TeleportOut)
			{
				color = Color.Lerp(PortalColor(0.98f, 0.005f), PortalColor(0.98f, 0.12f), Mathf.Sin(_progress * MathF.PI * 6f) * 0.5f + 0.5f);
				color2 = PortalColor(0.42f * num);
				color3 = PortalColor(0.3f * num, 0.65f);
				portalLight.color = PortalColor();
				portalLight.intensity = 2.4f * num;
			}
			else
			{
				color = PortalColor(0.98f * num);
				color2 = PortalColor(0.5f * num);
				color3 = PortalColor(0.34f * num, 0.65f);
				portalLight.color = PortalColor();
				portalLight.intensity = 3.5f * num;
			}
			portalCore.localScale = new Vector3(0.52f, 0.95f, 0.64f) * num;
			portalShellA.localScale = new Vector3(0.72f, 1.28f, 0.82f) * num;
			portalShellB.localScale = new Vector3(0.9f, 1.48f, 1f) * num;
			float num2 = teleportTimer * 1.5f * 2f;
			portalCore.localRotation = Quaternion.Euler(num2 * 82f, num2 * 136f, num2 * 48f);
			portalShellA.localRotation = Quaternion.Euler(num2 * -68f, num2 * 210f, num2 * 96f);
			portalShellB.localRotation = Quaternion.Euler(num2 * 112f, num2 * -164f, num2 * -74f);
			MaterialColor(portalCoreMaterial, color, 0f);
			MaterialColor(portalShellMaterialA, color2, 0f);
			MaterialColor(portalShellMaterialB, color3, 0f);
		}
	}

	private void ParticleTick(float _previousTimer)
	{
		float num = Mathf.Max(0f, teleportTimer - _previousTimer);
		if (burstTimer > 0f)
		{
			burstTimer -= num;
			if (burstTimer <= 0f)
			{
				PortalTimedBurst(0f - burstTimer);
				burstTimer = -1f;
			}
		}
		int num2 = PortalParticleCount(teleportTimer);
		int num3 = num2 - particleStreamIndex;
		if (num3 > 0)
		{
			int num4 = Mathf.Min(24, num3);
			int num5 = num2 - num4;
			particleStreamIndex = num2;
			for (int i = num5; i < num2; i++)
			{
				PortalParticleEmit(teleportState == TeleportState.SpawnIn, i % 3 == 0, _burst: false, 0f);
			}
		}
	}

	private int PortalParticleCount(float _time)
	{
		double num = Math.Max(0.1, teleportTime * 1.5f);
		double num2 = Math.Min(Math.Max(0.0, _time * 1.5f), num);
		double num3 = ((teleportState == TeleportState.TeleportOut) ? 44.0 : 85.0);
		double num4 = ((teleportState == TeleportState.TeleportOut) ? 66.0 : (-63.75));
		double num5 = 0.5 / (60.0 * num);
		double num6 = Math.Max(0.0, num * (1.0 - num5));
		double num7 = ((!(num2 <= num6)) ? (num3 * num6 + num4 * (num6 * num6 / (2.0 * num) + num5 * num6) + (num3 + num4) * (num2 - num6)) : (num3 * num2 + num4 * (num2 * num2 / (2.0 * num) + num5 * num2)));
		return Math.Max(0, (int)Math.Floor(num7 + 1E-06));
	}

	private void PortalTimedBurst(float _age)
	{
		if (teleportState == TeleportState.SpawnIn)
		{
			GameDirector.instance.CameraShake.ShakeDistance(2f, 3f, 8f, base.transform.position, 0.15f);
			GameDirector.instance.CameraImpact.ShakeDistance(3f, 3f, 8f, base.transform.position, 0.08f);
		}
		PortalBurst(teleportState == TeleportState.SpawnIn, (teleportState == TeleportState.SpawnIn) ? 34 : 26, _age);
	}

	private void PortalBurst(bool _outward, int _amount, float _age)
	{
		for (int i = 0; i < _amount; i++)
		{
			PortalParticleEmit(_outward, i % 2 == 0, _burst: true, _age);
		}
	}

	private void PortalParticleEmit(bool _outward, bool _accent, bool _burst, float _age)
	{
		ParticleSystem particleSystem = (_outward ? particlePoof : particleSuck);
		if (_accent)
		{
			particleSystem = particleCracks;
		}
		if (!particleSystem)
		{
			return;
		}
		Vector3 onUnitSphere = UnityEngine.Random.onUnitSphere;
		onUnitSphere.y *= 1.45f;
		onUnitSphere.z *= 0.72f;
		onUnitSphere.Normalize();
		float num = (_burst ? UnityEngine.Random.Range(0.08f, 0.42f) : UnityEngine.Random.Range(0.9f, 1.65f));
		Vector3 vector;
		Vector3 vector2;
		if (_outward)
		{
			vector = portalWorldPosition + onUnitSphere * UnityEngine.Random.Range(0.02f, 0.18f);
			vector2 = onUnitSphere * UnityEngine.Random.Range(_burst ? 7f : 4f, _burst ? 13f : 8f);
		}
		else
		{
			vector = portalWorldPosition + onUnitSphere * num;
			Vector3 normalized = (portalWorldPosition - vector).normalized;
			Vector3 vector3 = Vector3.Cross(normalized, Vector3.up);
			if (vector3.sqrMagnitude <= 0.0001f)
			{
				vector3 = Vector3.right;
			}
			vector2 = normalized * UnityEngine.Random.Range(_burst ? 9f : 5f, _burst ? 15f : 10f) + vector3.normalized * UnityEngine.Random.Range(-2.5f, 2.5f);
		}
		vector2 *= 1.5f;
		_age = Mathf.Max(0f, _age);
		float num2 = UnityEngine.Random.Range(_accent ? 0.12f : 0.2f, _accent ? 0.24f : 0.42f) / 1.5f - _age;
		if (!(num2 <= 0f))
		{
			vector += vector2 * _age;
			particleSystem.Emit(new ParticleSystem.EmitParams
			{
				position = vector,
				velocity = vector2,
				startLifetime = num2,
				startSize = UnityEngine.Random.Range(_accent ? 0.08f : 0.12f, _accent ? 0.22f : 0.34f),
				rotation3D = UnityEngine.Random.insideUnitSphere * 360f,
				startColor = Color.Lerp(Color.gray, Color.white, UnityEngine.Random.value)
			}, 1);
		}
	}

	private ParticleSystem BorrowParticle(string _name, Color _tint)
	{
		ParticleSystem particleSystem = null;
		if (!portalParticleSourceShared)
		{
			portalParticleSourceShared = Resources.Load<GameObject>("Slow Walker Attack Void Staff Edition");
		}
		GameObject gameObject = portalParticleSourceShared;
		if ((bool)gameObject)
		{
			ParticleSystem[] componentsInChildren = gameObject.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
			foreach (ParticleSystem particleSystem2 in componentsInChildren)
			{
				if (!(particleSystem2.name != _name))
				{
					particleSystem = particleSystem2;
					break;
				}
			}
		}
		GameObject gameObject2;
		ParticleSystem particleSystem3;
		if ((bool)particleSystem)
		{
			gameObject2 = UnityEngine.Object.Instantiate(particleSystem.gameObject, portalRoot);
			particleSystem3 = gameObject2.GetComponent<ParticleSystem>();
		}
		else
		{
			gameObject2 = new GameObject(_name);
			gameObject2.transform.SetParent(portalRoot, worldPositionStays: false);
			particleSystem3 = gameObject2.AddComponent<ParticleSystem>();
		}
		gameObject2.name = "Pony " + _name;
		gameObject2.transform.localPosition = Vector3.zero;
		gameObject2.transform.localRotation = Quaternion.identity;
		gameObject2.transform.localScale = Vector3.one;
		ParticleSystem.MainModule main = particleSystem3.main;
		main.loop = false;
		main.playOnAwake = false;
		main.simulationSpace = ParticleSystemSimulationSpace.World;
		main.maxParticles = Mathf.Max(500, main.maxParticles);
		main.startColor = _tint;
		ParticleSystem.EmissionModule emission = particleSystem3.emission;
		emission.enabled = false;
		ParticleSystem.ShapeModule shape = particleSystem3.shape;
		shape.enabled = false;
		ParticleSystem.CollisionModule collision = particleSystem3.collision;
		collision.enabled = false;
		ParticleSystem.SubEmittersModule subEmitters = particleSystem3.subEmitters;
		subEmitters.enabled = false;
		ParticleSystem.TrailModule trails = particleSystem3.trails;
		if (trails.enabled)
		{
			trails.ratio = 1f;
			trails.inheritParticleColor = true;
			trails.dieWithParticles = true;
		}
		ParticleSystemRenderer component = particleSystem3.GetComponent<ParticleSystemRenderer>();
		if ((bool)component)
		{
			if ((bool)component.sharedMaterial)
			{
				Material material = new Material(component.sharedMaterial)
				{
					hideFlags = HideFlags.DontSave
				};
				MaterialColor(material, _tint);
				runtimeMaterials.Add(material);
				component.sharedMaterial = material;
			}
			if ((bool)component.trailMaterial)
			{
				Material material2 = new Material(component.trailMaterial)
				{
					hideFlags = HideFlags.DontSave
				};
				MaterialColor(material2, _tint);
				runtimeMaterials.Add(material2);
				component.trailMaterial = material2;
			}
		}
		particleSystem3.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		return particleSystem3;
	}

	private void ParticlePlay()
	{
		if ((bool)particleSuck)
		{
			particleSuck.Play(withChildren: true);
		}
		if ((bool)particlePoof)
		{
			particlePoof.Play(withChildren: true);
		}
		if ((bool)particleCracks)
		{
			particleCracks.Play(withChildren: true);
		}
	}

	private void ParticleStop()
	{
		if ((bool)particleSuck)
		{
			particleSuck.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		}
		if ((bool)particlePoof)
		{
			particlePoof.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		}
		if ((bool)particleCracks)
		{
			particleCracks.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		}
	}

	private Material PortalMaterial(Color _color)
	{
		Shader shader = Shader.Find("Semiwork/Particles Unlit No Fog");
		if (!shader || !shader.isSupported)
		{
			shader = Shader.Find("Particles/Standard Unlit");
		}
		if (!shader || !shader.isSupported)
		{
			shader = Shader.Find("Standard");
		}
		Material material = new Material(shader)
		{
			hideFlags = HideFlags.DontSave
		};
		material.SetOverrideTag("RenderType", "Transparent");
		if (material.HasProperty("_Mode"))
		{
			material.SetFloat("_Mode", 2f);
		}
		if (material.HasProperty("_SrcBlend"))
		{
			material.SetFloat("_SrcBlend", 5f);
		}
		if (material.HasProperty("_DstBlend"))
		{
			material.SetFloat("_DstBlend", 10f);
		}
		if (material.HasProperty("_ZWrite"))
		{
			material.SetFloat("_ZWrite", 0f);
		}
		material.EnableKeyword("_ALPHABLEND_ON");
		material.DisableKeyword("_EMISSION");
		material.renderQueue = 3000;
		MaterialColor(material, _color, 0f);
		runtimeMaterials.Add(material);
		return material;
	}

	private void MaterialColor(Material _material, Color _color, float _emission = 2.4f)
	{
		if ((bool)_material)
		{
			if (_material.HasProperty("_BaseColor"))
			{
				_material.SetColor("_BaseColor", _color);
			}
			if (_material.HasProperty("_Color"))
			{
				_material.SetColor("_Color", _color);
			}
			if (_material.HasProperty("_EmissionColor"))
			{
				_material.SetColor("_EmissionColor", _color * _emission);
			}
		}
	}

	private void RuntimeDestroy(UnityEngine.Object _object)
	{
		if ((bool)_object)
		{
			if (Application.isPlaying)
			{
				UnityEngine.Object.Destroy(_object);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate(_object);
			}
		}
	}
}
