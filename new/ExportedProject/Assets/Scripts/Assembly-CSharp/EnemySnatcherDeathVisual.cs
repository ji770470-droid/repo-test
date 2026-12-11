using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(150)]
public class EnemySnatcherDeathVisual : MonoBehaviour
{
	private enum State
	{
		Charge = 0,
		Burst = 1,
		Fade = 2
	}

	private class Part
	{
		public Transform pivot;

		public MeshRenderer renderer;

		public Vector3[] vertices;

		public int[] triangles;

		public Bounds bounds;

		public Vector2[] uv;
	}

	private class Bit
	{
		public Transform transform;

		public Vector3 velocity;

		public Vector3 rotation;

		public float lifetime;
	}

	private class LightningPoint
	{
		public Transform bone;

		public Transform mesh;

		public Vector3[] vertices;

		public int[] triangles;

		public Bounds bounds;
	}

	private readonly List<List<LightningPoint>> lightningLimbs = new List<List<LightningPoint>>();

	private LightningPoint sparkPoint;

	private Vector3 sparkLocalPosition;

	private int nextLightningLimb;

	private readonly List<Part> parts = new List<Part>();

	private readonly List<Bit> bits = new List<Bit>();

	private readonly List<Renderer> sourceRenderers = new List<Renderer>();

	private readonly List<Mesh> ownedMeshes = new List<Mesh>();

	private readonly Dictionary<Material, Material> materials = new Dictionary<Material, Material>();

	private MaterialPropertyBlock properties;

	private State currentState;

	private float stateTimer;

	private float chargeTime;

	private EnemySnatcher snatcher;

	private BotSystemSpringPoseAnimator poseAnimator;

	private List<Transform> limbBones = new List<Transform>();

	private float sparkProgress = -1f;

	private Sound electricitySound;

	private float lightningTimer;

	private float shakePhase;

	private float buildUpWeight = 1f;

	private float chargeFlashTimer;

	private LineBetweenTwoPoints objectZapBeam;

	private LineRenderer objectZapLine;

	private Vector3 objectZapOrigin;

	private Vector3 objectZapPoint;

	private float objectZapTimer;

	private int objectZapCreateFrame;

	private float impactFlashTimer;

	private float impactStrength;

	private readonly Dictionary<Renderer, MaterialPropertyBlock> sourceProperties = new Dictionary<Renderer, MaterialPropertyBlock>();

	private Color bodyColor;

	private float gravity;

	private Vector2 bitLifetime;

	private Vector2 bitSpeed;

	private Vector2 bitSize;

	private Vector2 directionalSpeed;

	private Vector2 flashSize;

	private Vector2 flashLifetime;

	private int sparkCount;

	private int flashCount;

	private float directionalSpread;

	private Vector3 hurtDirection;

	private Color purpleColor;

	private Color pinkColor;

	private Color lightningColor;

	private ParticleSystem lightning;

	private readonly List<ParticleSystem> lightningPool = new List<ParticleSystem>();

	private ParticleSystem sparks;

	private ParticleSystem flash;

	private Light flashLight;

	private Material lightningMaterial;

	private Material sparkMaterial;

	private Material flashMaterial;

	private static readonly int overlayColor = Shader.PropertyToID("_ColorOverlay");

	private static readonly int overlayAmount = Shader.PropertyToID("_ColorOverlayAmount");

	private void Awake()
	{
		PropertiesSetup();
	}

	public void Setup(EnemySnatcher _snatcher, Transform _root, Vector3 _hurtDirection)
	{
		snatcher = _snatcher;
		poseAnimator = (_snatcher.snatcherVisuals ? _snatcher.snatcherVisuals.poseAnimator : null);
		chargeTime = _snatcher.DeathDuration;
		LimbBonesSetup();
		gravity = Mathf.Max(0f, _snatcher.deathBitsGravity) * 9.81f;
		bitLifetime = _snatcher.deathBitsLifetime;
		bitSpeed = _snatcher.deathBitsSpeed;
		bitSize = _snatcher.deathBitsSize;
		directionalSpeed = _snatcher.deathDirectionalBitsSpeed;
		directionalSpread = Mathf.Clamp01(_snatcher.deathDirectionalBitsSpread);
		flashSize = _snatcher.deathImpactSize;
		flashLifetime = _snatcher.deathImpactLifetime;
		sparkCount = Mathf.Clamp(_snatcher.deathBitsAmount + _snatcher.deathDirectionalBitsAmount, 0, 96);
		flashCount = Mathf.Clamp(_snatcher.deathImpactAmount, 0, 16);
		PaletteSetup(_snatcher);
		hurtDirection = ((_hurtDirection.sqrMagnitude > 0.001f) ? (-_hurtDirection.normalized) : Vector3.up);
		Renderer[] componentsInChildren = _root.GetComponentsInChildren<Renderer>();
		foreach (Renderer renderer in componentsInChildren)
		{
			if (renderer.enabled && !renderer.forceRenderingOff)
			{
				sourceRenderers.Add(renderer);
				MaterialPropertyBlock value = new MaterialPropertyBlock();
				renderer.GetPropertyBlock(value);
				sourceProperties.Add(renderer, value);
			}
		}
		LightningCreate();
		ParticleSystemRenderer particleSystemRenderer = (_snatcher.particleBits ? _snatcher.particleBits.GetComponent<ParticleSystemRenderer>() : null);
		Material material = (particleSystemRenderer ? particleSystemRenderer.sharedMaterial : null);
		ParticleSystemRenderer particleSystemRenderer2 = (_snatcher.particleImpact ? _snatcher.particleImpact.GetComponent<ParticleSystemRenderer>() : null);
		if (!material && (bool)particleSystemRenderer2)
		{
			material = particleSystemRenderer2.sharedMaterial;
		}
		sparkMaterial = ParticleMaterialCreate(material);
		flashMaterial = ParticleMaterialCreate(particleSystemRenderer2 ? particleSystemRenderer2.sharedMaterial : material);
		if ((bool)sparkMaterial)
		{
			sparks = ParticlesCreate("Snatcher Death Sparks", sparkMaterial, sparkCount, 1.2f);
		}
		if ((bool)flashMaterial)
		{
			flash = ParticlesCreate("Snatcher Death Flash", flashMaterial, flashCount, 0.5f);
		}
		SparksSetup();
		FlashSetup();
		DeathLightCreate();
		SourceColorApply();
		StateSet(State.Charge);
		ChargeBurstEmit();
		UnityEngine.Object.Destroy(base.gameObject, chargeTime + Mathf.Clamp(Mathf.Max(bitLifetime.x, bitLifetime.y), 0.2f, 4f) + 1f);
	}

	public void SetupImpact(EnemySnatcher _snatcher, Vector3 _direction, float _strength)
	{
		impactStrength = Mathf.Clamp01(_strength);
		PaletteSetup(_snatcher);
		LightningCreate();
		if ((bool)lightning)
		{
			lightning.transform.localScale = Vector3.one * Mathf.Lerp(0.35f, 0.85f, impactStrength);
			if ((bool)lightningMaterial && lightningMaterial.HasProperty("_Color"))
			{
				lightningMaterial.SetColor("_Color", new Color(1f, 1f, 1f, impactStrength));
			}
			lightning.Play(withChildren: true);
		}
		ParticleSystemRenderer particleSystemRenderer = (_snatcher.particleBits ? _snatcher.particleBits.GetComponent<ParticleSystemRenderer>() : null);
		ParticleSystemRenderer particleSystemRenderer2 = (_snatcher.particleImpact ? _snatcher.particleImpact.GetComponent<ParticleSystemRenderer>() : null);
		sparkMaterial = ParticleMaterialCreate(particleSystemRenderer ? particleSystemRenderer.sharedMaterial : null);
		flashMaterial = ParticleMaterialCreate(particleSystemRenderer2 ? particleSystemRenderer2.sharedMaterial : null);
		int num = Mathf.Clamp(Mathf.RoundToInt(36f * impactStrength), 4, 36);
		if ((bool)sparkMaterial)
		{
			sparks = ParticlesCreate("Snatcher Kick Sparks", sparkMaterial, num, 0.6f);
			SparksSetup();
			sparks.Play();
			for (int i = 0; i < num; i++)
			{
				ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
				{
					position = base.transform.position,
					velocity = (_direction + UnityEngine.Random.onUnitSphere * 0.8f).normalized * UnityEngine.Random.Range(2f, 6f),
					startLifetime = UnityEngine.Random.Range(0.2f, 0.6f),
					startSize = UnityEngine.Random.Range(0.035f, 0.075f),
					startColor = Color.white
				};
				sparks.Emit(emitParams, 1);
			}
		}
		if ((bool)flashMaterial)
		{
			flash = ParticlesCreate("Snatcher Kick Flash", flashMaterial, 1, 0.2f);
			FlashSetup();
			flash.Play();
			ParticleSystem.EmitParams emitParams2 = new ParticleSystem.EmitParams
			{
				position = base.transform.position,
				startLifetime = 0.2f,
				startSize = Mathf.Lerp(0.4f, 2f, impactStrength),
				startColor = new Color(1f, 1f, 1f, impactStrength)
			};
			flash.Emit(emitParams2, 1);
		}
		DeathLightCreate();
		impactFlashTimer = 0.2f;
		flashLight.range = Mathf.Lerp(2f, 6f, impactStrength);
		flashLight.intensity = 24f * impactStrength;
		StateSet(State.Fade);
		UnityEngine.Object.Destroy(base.gameObject, 1.2f);
	}

	private void Update()
	{
		stateTimer += Time.deltaTime;
		switch (currentState)
		{
		case State.Charge:
			StateCharge();
			break;
		case State.Burst:
			StateBurst();
			break;
		case State.Fade:
			StateFade();
			break;
		}
	}

	private void LateUpdate()
	{
		if (currentState == State.Charge)
		{
			buildUpWeight = (snatcher ? snatcher.DeathBuildUpWeight : 0f);
			SourceColorApply();
			LightningFadeTick();
			if ((bool)snatcher)
			{
				DeathLightTick(snatcher.DeathChargeProgress);
			}
		}
		ObjectZapTick();
		if (!(sparkProgress < 0f))
		{
			if (sparkPoint != null && (bool)sparkPoint.mesh)
			{
				LightningImpulseEmit(sparkPoint.mesh.TransformPoint(sparkLocalPosition), sparkProgress);
			}
			sparkProgress = -1f;
			sparkPoint = null;
		}
	}

	private void OnDisable()
	{
		SourceColorRestore();
		if ((bool)flashLight)
		{
			flashLight.enabled = false;
		}
	}

	private void OnDestroy()
	{
		SourceColorRestore();
		sourceRenderers.Clear();
		foreach (Mesh ownedMesh in ownedMeshes)
		{
			if ((bool)ownedMesh)
			{
				UnityEngine.Object.Destroy(ownedMesh);
			}
		}
		foreach (Material value in materials.Values)
		{
			if ((bool)value)
			{
				UnityEngine.Object.Destroy(value);
			}
		}
		if ((bool)objectZapLine && (bool)objectZapLine.sharedMaterial)
		{
			UnityEngine.Object.Destroy(objectZapLine.sharedMaterial);
		}
		if ((bool)lightningMaterial)
		{
			UnityEngine.Object.Destroy(lightningMaterial);
		}
		if ((bool)sparkMaterial)
		{
			UnityEngine.Object.Destroy(sparkMaterial);
		}
		if ((bool)flashMaterial)
		{
			UnityEngine.Object.Destroy(flashMaterial);
		}
	}

	public void ReleaseSource()
	{
		if (currentState == State.Charge)
		{
			if ((bool)snatcher && snatcher.currentState == EnemySnatcher.State.Despawn && snatcher.DeathProgress >= 0.95f)
			{
				foreach (Renderer sourceRenderer in sourceRenderers)
				{
					if ((bool)sourceRenderer)
					{
						PartCreate(sourceRenderer);
					}
				}
				StateSet(State.Burst);
				StateBurst();
			}
			else
			{
				StateSet(State.Fade);
			}
		}
		SourceColorRestore();
		sourceRenderers.Clear();
		limbBones?.Clear();
		lightningLimbs.Clear();
		sparkPoint = null;
		sparkProgress = -1f;
		objectZapTimer = 0f;
		poseAnimator = null;
		snatcher = null;
	}

	private void StateSet(State _state)
	{
		currentState = _state;
		stateTimer = 0f;
	}

	private void StateCharge()
	{
		if (!snatcher || !snatcher.isActiveAndEnabled || !snatcher.DeathActive)
		{
			ReleaseSource();
			return;
		}
		if ((bool)poseAnimator)
		{
			poseAnimator.CullingVisualOverride(0.2f);
		}
		buildUpWeight = snatcher.DeathBuildUpWeight;
		LimbShakeTick(snatcher.DeathChargeProgress);
		lightningTimer -= Time.deltaTime;
		if (lightningTimer <= 0f)
		{
			LightningImpulse();
		}
		if ((bool)snatcher.enemy && (bool)snatcher.enemy.CenterTransform)
		{
			base.transform.position = snatcher.enemy.CenterTransform.position;
		}
	}

	private void StateBurst()
	{
		if (currentState != State.Burst)
		{
			return;
		}
		StateSet(State.Fade);
		GameDirector.instance.CameraShake.ShakeDistance(10f, 5f, 15f, base.transform.position, 0.5f);
		GameDirector.instance.CameraImpact.ShakeDistance(12f, 5f, 15f, base.transform.position, 0.1f);
		LightningEmit();
		SparksSetup();
		FlashSetup();
		BurstEmit();
		if (parts.Count > 0)
		{
			for (int i = 0; i < sparkCount; i++)
			{
				BitCreate(parts[i * parts.Count / sparkCount]);
			}
		}
		foreach (Part part in parts)
		{
			part.pivot.gameObject.SetActive(value: false);
		}
	}

	private void StateFade()
	{
		if ((bool)flashLight)
		{
			impactFlashTimer = Mathf.Max(0f, impactFlashTimer - Time.deltaTime);
			flashLight.intensity = 24f * impactStrength * Mathf.Pow(impactFlashTimer / 0.2f, 2f);
			flashLight.enabled = flashLight.intensity > 0.01f;
		}
		foreach (Bit bit in bits)
		{
			if (!bit.transform.gameObject.activeSelf)
			{
				continue;
			}
			if (stateTimer >= bit.lifetime)
			{
				bit.transform.gameObject.SetActive(value: false);
				continue;
			}
			bit.velocity += Vector3.down * gravity * Time.deltaTime;
			Vector3 vector = bit.velocity * Time.deltaTime;
			if (vector.sqrMagnitude > 1E-06f && Physics.Raycast(bit.transform.position, vector.normalized, out var hitInfo, vector.magnitude + 0.015f, 68609, QueryTriggerInteraction.Ignore))
			{
				bit.transform.position = hitInfo.point + hitInfo.normal * 0.02f;
				bit.velocity = Vector3.Reflect(bit.velocity, hitInfo.normal) * 0.35f;
				bit.rotation *= 0.6f;
			}
			else
			{
				bit.transform.position += vector;
			}
			bit.transform.Rotate(bit.rotation * Time.deltaTime, Space.World);
			float num = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(bit.lifetime * 0.6f, bit.lifetime, stateTimer));
			bit.transform.localScale = Vector3.one * num;
		}
	}

	private void PaletteSetup(EnemySnatcher _snatcher)
	{
		pinkColor = _snatcher.deathEffectColor;
		purpleColor = Color.Lerp(Color.black, pinkColor, 0.65f);
		lightningColor = pinkColor;
		bodyColor = _snatcher.deathBodyColor;
	}

	private void SourceColorApply()
	{
		PropertiesSetup();
		foreach (Renderer sourceRenderer in sourceRenderers)
		{
			if ((bool)sourceRenderer)
			{
				sourceRenderer.GetPropertyBlock(properties);
				properties.SetColor(overlayColor, bodyColor);
				properties.SetFloat(overlayAmount, buildUpWeight);
				sourceRenderer.SetPropertyBlock(properties);
			}
		}
	}

	private void SourceColorRestore()
	{
		foreach (KeyValuePair<Renderer, MaterialPropertyBlock> sourceProperty in sourceProperties)
		{
			if ((bool)sourceProperty.Key)
			{
				sourceProperty.Key.SetPropertyBlock(sourceProperty.Value);
			}
		}
		sourceProperties.Clear();
	}

	private void PropertiesSetup()
	{
		if (properties == null)
		{
			properties = new MaterialPropertyBlock();
		}
	}

	private void PartCreate(Renderer _source)
	{
		Mesh mesh = null;
		MeshFilter component;
		if (_source is SkinnedMeshRenderer skinnedMeshRenderer && (bool)skinnedMeshRenderer.sharedMesh)
		{
			mesh = new Mesh();
			skinnedMeshRenderer.BakeMesh(mesh);
			ownedMeshes.Add(mesh);
		}
		else if (_source is MeshRenderer && _source.TryGetComponent<MeshFilter>(out component))
		{
			mesh = component.sharedMesh;
		}
		if (!mesh || mesh.vertexCount == 0)
		{
			return;
		}
		Transform transform = new GameObject("Snatcher Bit " + _source.name).transform;
		transform.SetParent(base.transform, worldPositionStays: false);
		transform.SetPositionAndRotation(_source.bounds.center, _source.transform.rotation);
		GameObject obj = new GameObject(_source.name);
		obj.layer = _source.gameObject.layer;
		obj.transform.SetParent(transform, worldPositionStays: false);
		obj.transform.SetPositionAndRotation(_source.transform.position, _source.transform.rotation);
		obj.transform.localScale = _source.transform.lossyScale;
		obj.AddComponent<MeshFilter>().sharedMesh = mesh;
		MeshRenderer meshRenderer = obj.AddComponent<MeshRenderer>();
		Material[] sharedMaterials = _source.sharedMaterials;
		for (int i = 0; i < sharedMaterials.Length; i++)
		{
			Material material = sharedMaterials[i];
			if (!material)
			{
				continue;
			}
			if (!materials.TryGetValue(material, out var value))
			{
				value = new Material(material);
				if (value.HasProperty(overlayAmount))
				{
					value.SetFloat(overlayAmount, 0f);
				}
				materials.Add(material, value);
			}
			sharedMaterials[i] = value;
		}
		meshRenderer.sharedMaterials = sharedMaterials;
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		meshRenderer.receiveShadows = true;
		meshRenderer.lightProbeUsage = LightProbeUsage.BlendProbes;
		parts.Add(new Part
		{
			pivot = transform,
			renderer = meshRenderer,
			vertices = (mesh.isReadable ? mesh.vertices : null),
			triangles = (mesh.isReadable ? mesh.triangles : null),
			bounds = mesh.bounds,
			uv = (mesh.isReadable ? mesh.uv : null)
		});
	}

	private void BitCreate(Part _part)
	{
		PropertiesSetup();
		float num = RangeGet(bitSize, 0.025f, 0.18f);
		Vector3 vector = PartPositionGet(_part);
		Vector3 vector2 = Vector3.right * num * 0.5f;
		Vector3 vector3 = Vector3.up * num * 0.5f;
		Vector3 vector4 = new Vector3(-0.4f, -0.3f, 0f) * num;
		Vector2 vector5 = Vector2.zero;
		Vector2 vector6 = Vector2.right;
		Vector2 vector7 = Vector2.up;
		if (_part.triangles != null && _part.triangles.Length >= 3)
		{
			int num2 = UnityEngine.Random.Range(0, _part.triangles.Length / 3) * 3;
			int num3 = _part.triangles[num2];
			int num4 = _part.triangles[num2 + 1];
			int num5 = _part.triangles[num2 + 2];
			vector2 = _part.renderer.transform.TransformPoint(_part.vertices[num3]);
			vector3 = _part.renderer.transform.TransformPoint(_part.vertices[num4]);
			vector4 = _part.renderer.transform.TransformPoint(_part.vertices[num5]);
			vector = (vector2 + vector3 + vector4) / 3f;
			float num6 = Mathf.Max(Vector3.Distance(vector2, vector3), Mathf.Max(Vector3.Distance(vector3, vector4), Vector3.Distance(vector4, vector2)));
			float num7 = Mathf.Min(1f, num / Mathf.Max(0.001f, num6));
			vector2 = (vector2 - vector) * num7;
			vector3 = (vector3 - vector) * num7;
			vector4 = (vector4 - vector) * num7;
			if (_part.uv != null && _part.uv.Length == _part.vertices.Length)
			{
				Vector2 vector8 = (_part.uv[num3] + _part.uv[num4] + _part.uv[num5]) / 3f;
				vector5 = Vector2.Lerp(vector8, _part.uv[num3], num7);
				vector6 = Vector2.Lerp(vector8, _part.uv[num4], num7);
				vector7 = Vector2.Lerp(vector8, _part.uv[num5], num7);
			}
		}
		Vector3 normalized = Vector3.Cross(vector3 - vector2, vector4 - vector2).normalized;
		if (!(normalized.sqrMagnitude < 0.01f))
		{
			Vector3 vector9 = normalized * Mathf.Min(num * 0.18f, 0.025f);
			Mesh mesh = new Mesh
			{
				name = "Snatcher Chip"
			};
			mesh.vertices = new Vector3[6]
			{
				vector2,
				vector3,
				vector4,
				vector2 - vector9,
				vector3 - vector9,
				vector4 - vector9
			};
			mesh.uv = new Vector2[6] { vector5, vector6, vector7, vector5, vector6, vector7 };
			mesh.triangles = new int[24]
			{
				0, 1, 2, 5, 4, 3, 0, 3, 4, 0,
				4, 1, 1, 4, 5, 1, 5, 2, 2, 5,
				3, 2, 3, 0
			};
			mesh.RecalculateNormals();
			mesh.RecalculateTangents();
			mesh.RecalculateBounds();
			mesh.UploadMeshData(markNoLongerReadable: true);
			ownedMeshes.Add(mesh);
			GameObject gameObject = new GameObject("Snatcher Chip " + _part.renderer.name);
			gameObject.transform.SetParent(base.transform, worldPositionStays: false);
			gameObject.transform.position = vector;
			gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
			meshRenderer.sharedMaterial = _part.renderer.sharedMaterial;
			meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
			properties.SetColor(overlayColor, Color.Lerp(purpleColor, pinkColor, UnityEngine.Random.value));
			properties.SetFloat(overlayAmount, 1f);
			meshRenderer.SetPropertyBlock(properties);
			Vector3 normalized2 = ((vector - base.transform.position).normalized + Vector3.up * 0.5f + UnityEngine.Random.insideUnitSphere * 0.35f).normalized;
			bits.Add(new Bit
			{
				transform = gameObject.transform,
				velocity = normalized2 * RangeGet(bitSpeed, 0f, 12f) + Vector3.Lerp(hurtDirection, normalized2, directionalSpread) * RangeGet(directionalSpeed, 0f, 16f) * 0.3f,
				rotation = UnityEngine.Random.onUnitSphere * UnityEngine.Random.Range(240f, 580f),
				lifetime = RangeGet(bitLifetime, 0.2f, 4f)
			});
		}
	}

	private Vector3 PartPositionGet(Part _part)
	{
		if (_part.triangles != null && _part.triangles.Length >= 3)
		{
			int num = UnityEngine.Random.Range(0, _part.triangles.Length / 3) * 3;
			Vector3 vector = _part.vertices[_part.triangles[num]];
			Vector3 vector2 = _part.vertices[_part.triangles[num + 1]];
			Vector3 vector3 = _part.vertices[_part.triangles[num + 2]];
			float num2 = Mathf.Sqrt(UnityEngine.Random.value);
			float value = UnityEngine.Random.value;
			Vector3 position = vector * (1f - num2) + vector2 * (num2 * (1f - value)) + vector3 * (num2 * value);
			return _part.renderer.transform.TransformPoint(position);
		}
		Vector3 vector4 = Vector3.Scale(UnityEngine.Random.onUnitSphere, _part.bounds.extents);
		return _part.renderer.transform.TransformPoint(_part.bounds.center + vector4);
	}

	private void PartsColorApply(Color _color, float _amount)
	{
		PropertiesSetup();
		properties.SetColor(overlayColor, _color);
		properties.SetFloat(overlayAmount, _amount);
		foreach (Part part in parts)
		{
			part.renderer.SetPropertyBlock(properties);
		}
	}

	public void ObjectZap(Vector3 _origin, Vector3 _point, float _strength)
	{
		if ((bool)snatcher && currentState == State.Charge)
		{
			if (!objectZapBeam)
			{
				ObjectZapBeamCreate();
			}
			objectZapOrigin = _origin;
			objectZapPoint = _point;
			objectZapTimer = 0.16f;
			LightningImpulseEmit(_origin, snatcher.DeathChargeProgress);
			GameObject obj = new GameObject("Snatcher Object Zap");
			obj.transform.position = _point;
			obj.AddComponent<EnemySnatcherDeathVisual>().SetupImpact(snatcher, (_point - _origin).normalized, _strength);
		}
	}

	private void ObjectZapBeamCreate()
	{
		GameObject gameObject = Resources.Load<GameObject>("Items/Line Between Two Points");
		if (!gameObject || !gameObject.TryGetComponent<LineBetweenTwoPoints>(out var component))
		{
			return;
		}
		Transform transform = gameObject.transform.Find("Line");
		if ((bool)transform)
		{
			GameObject gameObject2 = new GameObject("Snatcher Object Zap Beam");
			gameObject2.transform.SetParent(base.transform, worldPositionStays: false);
			GameObject gameObject3 = UnityEngine.Object.Instantiate(transform.gameObject, gameObject2.transform);
			gameObject3.name = "Line";
			objectZapLine = gameObject3.GetComponent<LineRenderer>();
			if (!objectZapLine || !objectZapLine.sharedMaterial)
			{
				UnityEngine.Object.Destroy(gameObject2);
				objectZapLine = null;
				return;
			}
			objectZapLine.sharedMaterial = new Material(objectZapLine.sharedMaterial);
			objectZapLine.enabled = false;
			objectZapBeam = gameObject2.AddComponent<LineBetweenTwoPoints>();
			objectZapBeam.hasSpheres = false;
			objectZapBeam.hasLights = false;
			objectZapBeam.hasParticles = false;
			objectZapBeam.baseWidth = component.baseWidth;
			objectZapBeam.baseWidthOscillation = component.baseWidthOscillation;
			objectZapBeam.animationDuration = 0.035f;
			objectZapBeam.SetColor(pinkColor);
			objectZapCreateFrame = Time.frameCount;
		}
	}

	private void ObjectZapTick()
	{
		if ((bool)objectZapBeam && !(objectZapTimer <= 0f) && Time.frameCount > objectZapCreateFrame)
		{
			if (!snatcher || currentState != State.Charge)
			{
				objectZapTimer = 0f;
				return;
			}
			objectZapTimer = Mathf.Max(0f, objectZapTimer - Time.deltaTime);
			float num = Mathf.Min(1f, objectZapTimer / 0.05f) * buildUpWeight;
			objectZapBeam.SetColor(new Color(pinkColor.r * num, pinkColor.g * num, pinkColor.b * num, 1f));
			objectZapBeam.DrawLineAnimated(objectZapOrigin, objectZapPoint);
		}
	}

	private void LightningCreate()
	{
		GameObject gameObject = Resources.Load<GameObject>("Items/Item Mine Stun");
		if (!gameObject || !gameObject.TryGetComponent<ItemMineStun>(out var component))
		{
			return;
		}
		if (component.soundElectricity != null)
		{
			electricitySound = new Sound
			{
				Sounds = component.soundElectricity.Sounds,
				Type = component.soundElectricity.Type,
				Volume = component.soundElectricity.Volume,
				VolumeRandom = component.soundElectricity.VolumeRandom,
				Pitch = component.soundElectricity.Pitch,
				PitchRandom = component.soundElectricity.PitchRandom,
				SpatialBlend = 1f,
				Doppler = 0f,
				FalloffMultiplier = component.soundElectricity.FalloffMultiplier
			};
		}
		if ((bool)component.particleLightning)
		{
			lightning = UnityEngine.Object.Instantiate(component.particleLightning, base.transform);
			lightning.name = "Snatcher Death Electricity";
			lightning.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			lightning.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
			lightning.transform.localScale = Vector3.one;
			ParticleSystem.MainModule main = lightning.main;
			main.playOnAwake = false;
			main.startColor = Color.white;
			main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
			main.stopAction = ParticleSystemStopAction.None;
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime = lightning.colorOverLifetime;
			colorOverLifetime.color = LightningColorTint(colorOverLifetime.color);
			ParticleSystem.TrailModule trails = lightning.trails;
			trails.colorOverLifetime = LightningColorTint(trails.colorOverLifetime);
			ParticleSystemRenderer component2 = lightning.GetComponent<ParticleSystemRenderer>();
			lightningMaterial = new Material(component2.sharedMaterial);
			if (lightningMaterial.HasProperty("_Color"))
			{
				lightningMaterial.SetColor("_Color", new Color(1f, 1f, 1f, 1f));
			}
			if (lightningMaterial.HasProperty("_CameraFadingEnabled"))
			{
				lightningMaterial.SetFloat("_CameraFadingEnabled", 0f);
			}
			if (lightningMaterial.HasProperty("_SoftParticlesEnabled"))
			{
				lightningMaterial.SetFloat("_SoftParticlesEnabled", 0f);
			}
			lightningMaterial.DisableKeyword("_FADING_ON");
			component2.enabled = true;
			component2.renderMode = ParticleSystemRenderMode.None;
			component2.sharedMaterial = lightningMaterial;
			component2.trailMaterial = lightningMaterial;
			lightningPool.Add(lightning);
		}
	}

	private ParticleSystem.MinMaxGradient LightningColorTint(ParticleSystem.MinMaxGradient _color)
	{
		if (_color.mode == ParticleSystemGradientMode.Color || _color.mode == ParticleSystemGradientMode.TwoColors)
		{
			_color.colorMin = LightningTintColor(_color.colorMin);
			_color.colorMax = LightningTintColor(_color.colorMax);
		}
		else
		{
			if (_color.gradientMin != null)
			{
				_color.gradientMin = LightningGradientTint(_color.gradientMin);
			}
			if (_color.gradientMax != null)
			{
				_color.gradientMax = LightningGradientTint(_color.gradientMax);
			}
		}
		return _color;
	}

	private Color LightningTintColor(Color _color)
	{
		float num = Mathf.Max(_color.r, Mathf.Max(_color.g, _color.b));
		return new Color(lightningColor.r * num, lightningColor.g * num, lightningColor.b * num, _color.a);
	}

	private Gradient LightningGradientTint(Gradient _source)
	{
		GradientColorKey[] colorKeys = _source.colorKeys;
		for (int i = 0; i < colorKeys.Length; i++)
		{
			colorKeys[i].color = LightningTintColor(colorKeys[i].color);
		}
		Gradient gradient = new Gradient();
		gradient.mode = _source.mode;
		gradient.SetKeys(colorKeys, _source.alphaKeys);
		return gradient;
	}

	private void LightningPlay(Vector3 _position, float _progress)
	{
		if (!lightning)
		{
			return;
		}
		ParticleSystem particleSystem = null;
		foreach (ParticleSystem item in lightningPool)
		{
			if ((bool)item && !item.IsAlive(withChildren: true))
			{
				particleSystem = item;
				break;
			}
		}
		if (!particleSystem)
		{
			if (lightningPool.Count >= 12)
			{
				return;
			}
			particleSystem = UnityEngine.Object.Instantiate(lightning, base.transform);
			particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			lightningPool.Add(particleSystem);
		}
		particleSystem.transform.position = _position;
		particleSystem.transform.rotation = UnityEngine.Random.rotation;
		particleSystem.transform.localScale = Vector3.one * Mathf.Lerp(1.25f, 1.75f, _progress);
		particleSystem.Play(withChildren: true);
	}

	private void LimbBonesSetup()
	{
		if (limbBones == null)
		{
			limbBones = new List<Transform>();
		}
		limbBones.Clear();
		lightningLimbs.Clear();
		if (!poseAnimator && (bool)snatcher && (bool)snatcher.snatcherVisuals)
		{
			poseAnimator = snatcher.snatcherVisuals.poseAnimator;
		}
		if (!poseAnimator)
		{
			return;
		}
		if (poseAnimator.limbs != null)
		{
			foreach (BotSystemSpringPoseAnimator.Limb limb in poseAnimator.limbs)
			{
				if (limb?.bones != null)
				{
					LightningLimbAdd(limb.bones);
				}
			}
		}
		if (lightningLimbs.Count == 0 && poseAnimator.bones != null)
		{
			LightningLimbAdd(poseAnimator.bones);
		}
		nextLightningLimb = UnityEngine.Random.Range(0, Mathf.Max(1, lightningLimbs.Count));
	}

	private void LightningLimbAdd(List<BotSystemSpringPoseAnimator.BoneSpring> _bones)
	{
		List<LightningPoint> list = new List<LightningPoint>();
		foreach (BotSystemSpringPoseAnimator.BoneSpring _bone in _bones)
		{
			if (_bone != null && (bool)_bone.transform && !limbBones.Contains(_bone.transform))
			{
				Transform transform = (_bone.mesh ? _bone.mesh : _bone.transform.Find("Mesh"));
				MeshFilter meshFilter = (transform ? transform.GetComponentInChildren<MeshFilter>() : null);
				Mesh mesh = (meshFilter ? meshFilter.sharedMesh : null);
				list.Add(new LightningPoint
				{
					bone = _bone.transform,
					mesh = (mesh ? meshFilter.transform : _bone.transform),
					vertices = (((bool)mesh && mesh.isReadable) ? mesh.vertices : null),
					triangles = (((bool)mesh && mesh.isReadable) ? mesh.triangles : null),
					bounds = (mesh ? mesh.bounds : new Bounds(Vector3.zero, Vector3.one * 0.24f))
				});
				limbBones.Add(_bone.transform);
			}
		}
		if (list.Count > 0)
		{
			lightningLimbs.Add(list);
		}
	}

	private Vector3 LightningPositionGet(LightningPoint _point)
	{
		if (_point.vertices != null && _point.triangles != null && _point.triangles.Length >= 3)
		{
			int num = UnityEngine.Random.Range(0, _point.triangles.Length / 3) * 3;
			Vector3 vector = _point.vertices[_point.triangles[num]];
			Vector3 vector2 = _point.vertices[_point.triangles[num + 1]];
			Vector3 vector3 = _point.vertices[_point.triangles[num + 2]];
			float num2 = Mathf.Sqrt(UnityEngine.Random.value);
			float value = UnityEngine.Random.value;
			Vector3 normalized = Vector3.Cross(vector2 - vector, vector3 - vector).normalized;
			return vector * (1f - num2) + vector2 * (num2 * (1f - value)) + vector3 * (num2 * value) + normalized * 0.035f;
		}
		Vector3 onUnitSphere = UnityEngine.Random.onUnitSphere;
		onUnitSphere /= Mathf.Max(Mathf.Abs(onUnitSphere.x), Mathf.Max(Mathf.Abs(onUnitSphere.y), Mathf.Abs(onUnitSphere.z)));
		return _point.bounds.center + Vector3.Scale(onUnitSphere, _point.bounds.extents) + onUnitSphere.normalized * 0.035f;
	}

	private void LightningImpulse()
	{
		float deathChargeProgress = snatcher.DeathChargeProgress;
		if (buildUpWeight <= 0.001f)
		{
			return;
		}
		lightningTimer = Mathf.Lerp(0.3f, 0.055f, deathChargeProgress * deathChargeProgress);
		if (!lightning)
		{
			LightningCreate();
		}
		if (limbBones == null || lightningLimbs.Count == 0)
		{
			LimbBonesSetup();
		}
		if (!poseAnimator || lightningLimbs.Count == 0)
		{
			LightningImpulseEmit(base.transform.position, deathChargeProgress);
			return;
		}
		List<LightningPoint> list = lightningLimbs[nextLightningLimb % lightningLimbs.Count];
		nextLightningLimb = (nextLightningLimb + 1) % lightningLimbs.Count;
		LightningPoint lightningPoint = list[UnityEngine.Random.Range(0, list.Count)];
		if ((bool)lightningPoint.bone && (bool)lightningPoint.mesh)
		{
			sparkPoint = lightningPoint;
			sparkLocalPosition = LightningPositionGet(lightningPoint);
			sparkProgress = deathChargeProgress;
			LightningJolt(list, lightningPoint, lightningPoint.mesh.TransformPoint(sparkLocalPosition), deathChargeProgress);
		}
	}

	private void LightningJolt(List<LightningPoint> _limb, LightningPoint _point, Vector3 _position, float _progress)
	{
		Vector2 deathSpringForce = snatcher.deathSpringForce;
		float num = Mathf.Lerp(Mathf.Max(0f, deathSpringForce.x), Mathf.Max(0f, deathSpringForce.y), _progress) * Mathf.Lerp(6f, 12f, _progress) * buildUpWeight;
		Vector3 onUnitSphere = UnityEngine.Random.onUnitSphere;
		float num2 = Mathf.Lerp(0.7f, 1.4f, _progress);
		int num3 = _limb.IndexOf(_point);
		for (int i = 0; i < _limb.Count; i++)
		{
			LightningPoint lightningPoint = _limb[i];
			if ((bool)lightningPoint.bone)
			{
				float num4 = ((lightningPoint == _point) ? 1f : (0.55f * Mathf.Clamp01(1f - Vector3.Distance(lightningPoint.bone.position, _position) / num2)));
				if (Mathf.Abs(i - num3) == 1)
				{
					num4 = Mathf.Max(num4, 0.7f);
				}
				if (!(num4 <= 0f))
				{
					poseAnimator.AddForceOnBone(lightningPoint.bone, onUnitSphere * (num * num4));
				}
			}
		}
	}

	private void LimbShakeTick(float _progress)
	{
		if (!poseAnimator || currentState != State.Charge)
		{
			return;
		}
		float t = _progress * _progress;
		shakePhase += Time.deltaTime * Mathf.Lerp(8f, 18f, t) * MathF.PI * 2f;
		float num = Mathf.Lerp(8f, 65f, t) * Mathf.Min(Time.deltaTime, 0.05f) * 25f * buildUpWeight;
		for (int i = 0; i < lightningLimbs.Count; i++)
		{
			List<LightningPoint> list = lightningLimbs[i];
			for (int j = 0; j < list.Count; j++)
			{
				LightningPoint lightningPoint = list[j];
				if ((bool)lightningPoint.bone)
				{
					float num2 = shakePhase + (float)i * 2.4f + (float)j * 1.7f;
					Vector3 vector = new Vector3(Mathf.Sin(num2), Mathf.Sin(num2 * 0.83f + 1.4f), Mathf.Cos(num2 * 1.13f));
					poseAnimator.AddForceOnBone(lightningPoint.bone, vector * num);
				}
			}
		}
	}

	private void LightningImpulseEmit(Vector3 _position, float _progress)
	{
		if (!(buildUpWeight <= 0.001f))
		{
			LightningPlay(_position, _progress);
			if (electricitySound != null && electricitySound.Sounds != null && electricitySound.Sounds.Length != 0)
			{
				electricitySound.Play(_position, Mathf.Lerp(0.9f, 1.5f, _progress) * buildUpWeight);
			}
		}
	}

	private void LightningEmit()
	{
		for (int i = 0; i < parts.Count; i += Mathf.Max(1, parts.Count / 5))
		{
			LightningPlay(PartPositionGet(parts[i]), 1f);
		}
	}

	private ParticleSystem ParticlesCreate(string _name, Material _material, int _count, float _lifetime)
	{
		GameObject obj = new GameObject(_name);
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		ParticleSystem particleSystem = obj.AddComponent<ParticleSystem>();
		particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
		component.sharedMaterial = _material;
		component.trailMaterial = _material;
		component.shadowCastingMode = ShadowCastingMode.Off;
		component.receiveShadows = false;
		component.maxParticleSize = 1f;
		ParticleSystem.MainModule main = particleSystem.main;
		main.loop = false;
		main.playOnAwake = false;
		main.duration = 0.01f;
		main.startLifetime = _lifetime;
		main.maxParticles = Mathf.Max(1, _count);
		main.simulationSpace = ParticleSystemSimulationSpace.World;
		main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
		ParticleSystem.EmissionModule emission = particleSystem.emission;
		emission.enabled = false;
		ParticleSystem.ShapeModule shape = particleSystem.shape;
		shape.enabled = false;
		return particleSystem;
	}

	private void SparksSetup()
	{
		if ((bool)sparks)
		{
			ParticleSystem.NoiseModule noise = sparks.noise;
			noise.enabled = true;
			noise.strength = 1.5f;
			noise.frequency = 1.3f;
			noise.scrollSpeed = 4f;
			noise.quality = ParticleSystemNoiseQuality.Low;
			ParticleSystem.TrailModule trails = sparks.trails;
			trails.enabled = true;
			trails.ratio = 1f;
			trails.lifetime = 0.35f;
			trails.minVertexDistance = 0.12f;
			trails.worldSpace = true;
			trails.dieWithParticles = true;
			trails.inheritParticleColor = true;
			trails.sizeAffectsWidth = true;
			trails.widthOverTrail = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.12f, 1f), new Keyframe(1f, 0f)));
			trails.colorOverTrail = GradientGet(Color.white, Color.white, 0.2f);
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime = sparks.colorOverLifetime;
			colorOverLifetime.enabled = true;
			colorOverLifetime.color = GradientGet(pinkColor, purpleColor, 0.2f);
			ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = sparks.sizeOverLifetime;
			sizeOverLifetime.enabled = true;
			sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
		}
	}

	private void FlashSetup()
	{
		if ((bool)flash)
		{
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime = flash.colorOverLifetime;
			colorOverLifetime.enabled = true;
			colorOverLifetime.color = GradientGet(pinkColor, purpleColor, 0.15f);
			ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = flash.sizeOverLifetime;
			sizeOverLifetime.enabled = true;
			sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.25f), new Keyframe(0.12f, 1f), new Keyframe(1f, 0f)));
		}
	}

	private void DeathLightCreate()
	{
		flashLight = new GameObject("Snatcher Death Light").AddComponent<Light>();
		flashLight.transform.SetParent(base.transform, worldPositionStays: false);
		flashLight.color = pinkColor;
		flashLight.range = 6f;
		flashLight.intensity = 0f;
		flashLight.shadows = LightShadows.None;
	}

	private void DeathLightTick(float _progress)
	{
		if ((bool)flashLight)
		{
			float t = _progress * _progress;
			chargeFlashTimer = Mathf.Max(0f, chargeFlashTimer - Time.deltaTime);
			float num = Mathf.Pow(chargeFlashTimer / 0.12f, 2f);
			flashLight.intensity = (Mathf.Lerp(3f, 24f, t) + 37f * num) * buildUpWeight;
			flashLight.range = Mathf.Lerp(6f, 12f, Mathf.Max(t, num));
			flashLight.enabled = flashLight.intensity > 0.01f;
		}
	}

	private void LightningFadeTick()
	{
		if ((bool)lightningMaterial && lightningMaterial.HasProperty("_Color"))
		{
			lightningMaterial.SetColor("_Color", new Color(1f, 1f, 1f, buildUpWeight));
		}
	}

	private Vector3 ChargePositionGet(int _index)
	{
		if (lightningLimbs.Count == 0)
		{
			return base.transform.position;
		}
		List<LightningPoint> list = lightningLimbs[_index % lightningLimbs.Count];
		LightningPoint lightningPoint = list[_index / lightningLimbs.Count % list.Count];
		if (!lightningPoint.mesh)
		{
			return base.transform.position;
		}
		return lightningPoint.mesh.TransformPoint(LightningPositionGet(lightningPoint));
	}

	private void ChargeBurstEmit()
	{
		chargeFlashTimer = 0.12f;
		if ((bool)flashLight)
		{
			flashLight.enabled = true;
			flashLight.intensity = 40f;
			flashLight.range = 12f;
		}
		if ((bool)sparks)
		{
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime = sparks.colorOverLifetime;
			colorOverLifetime.color = GradientGet(pinkColor, purpleColor, 0.5f);
			ParticleSystem.TrailModule trails = sparks.trails;
			trails.colorOverTrail = GradientGet(Color.white, Color.white, 0.5f);
			sparks.Play();
			for (int i = 0; i < sparkCount; i++)
			{
				Vector3 vector = ChargePositionGet(i);
				Vector3 normalized = ((vector - base.transform.position).normalized + UnityEngine.Random.onUnitSphere * 0.5f + Vector3.up * 0.3f).normalized;
				ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
				{
					position = vector,
					velocity = normalized * UnityEngine.Random.Range(8f, 20f),
					startLifetime = UnityEngine.Random.Range(0.25f, 0.55f),
					startSize = UnityEngine.Random.Range(0.07f, 0.14f),
					startColor = Color.white
				};
				sparks.Emit(emitParams, 1);
			}
		}
		if ((bool)flash)
		{
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime2 = flash.colorOverLifetime;
			colorOverLifetime2.color = GradientGet(pinkColor, purpleColor, 0.35f);
			flash.Play();
			for (int j = 0; j < flashCount; j++)
			{
				ParticleSystem.EmitParams emitParams2 = new ParticleSystem.EmitParams
				{
					position = ((j == 0) ? base.transform.position : ChargePositionGet(j)),
					velocity = Vector3.zero,
					startLifetime = RangeGet(flashLifetime, 0.05f, 0.3f),
					startSize = RangeGet(flashSize, 0.1f, 4f) * 1.5f,
					startColor = Color.white,
					rotation = UnityEngine.Random.Range(0f, 360f)
				};
				flash.Emit(emitParams2, 1);
			}
		}
	}

	private void BurstEmit()
	{
		if (parts.Count == 0)
		{
			return;
		}
		if ((bool)sparks)
		{
			sparks.Play();
			for (int i = 0; i < sparkCount; i++)
			{
				Part part = parts[i * parts.Count / sparkCount];
				Vector3 vector = PartPositionGet(part);
				Vector3 normalized = ((vector - base.transform.position).normalized + UnityEngine.Random.onUnitSphere * 0.5f + Vector3.up * 0.3f).normalized;
				ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
				{
					position = vector,
					velocity = normalized * UnityEngine.Random.Range(4f, 10f),
					startLifetime = UnityEngine.Random.Range(0.4f, 0.9f),
					startSize = UnityEngine.Random.Range(0.04f, 0.1f),
					startColor = Color.white
				};
				sparks.Emit(emitParams, 1);
			}
		}
		if ((bool)flash)
		{
			flash.Play();
			for (int j = 0; j < flashCount; j++)
			{
				ParticleSystem.EmitParams emitParams2 = new ParticleSystem.EmitParams
				{
					position = ((j == 0) ? base.transform.position : parts[j * parts.Count / flashCount].renderer.bounds.center),
					velocity = Vector3.zero,
					startLifetime = RangeGet(flashLifetime, 0.05f, 0.6f),
					startSize = RangeGet(flashSize, 0.1f, 4f),
					startColor = Color.white,
					rotation = UnityEngine.Random.Range(0f, 360f)
				};
				flash.Emit(emitParams2, 1);
			}
		}
	}

	private Material ParticleMaterialCreate(Material _source)
	{
		if (!_source)
		{
			return null;
		}
		Material material = new Material(_source);
		if (material.HasProperty("_Color"))
		{
			material.SetColor("_Color", Color.white);
		}
		if (material.HasProperty("_EmissionColor"))
		{
			material.SetColor("_EmissionColor", Color.black);
		}
		material.DisableKeyword("_COLORADDSUBDIFF_ON");
		material.DisableKeyword("_COLOROVERLAY_ON");
		material.DisableKeyword("_COLORCOLOR_ON");
		return material;
	}

	private Gradient GradientGet(Color _start, Color _end, float _fadeStart)
	{
		Gradient gradient = new Gradient();
		gradient.SetKeys(new GradientColorKey[2]
		{
			new GradientColorKey(_start, 0f),
			new GradientColorKey(_end, 1f)
		}, new GradientAlphaKey[3]
		{
			new GradientAlphaKey(1f, 0f),
			new GradientAlphaKey(1f, _fadeStart),
			new GradientAlphaKey(0f, 1f)
		});
		return gradient;
	}

	private float RangeGet(Vector2 _range, float _min, float _max)
	{
		float num = Mathf.Clamp(Mathf.Min(_range.x, _range.y), _min, _max);
		float maxInclusive = Mathf.Clamp(Mathf.Max(_range.x, _range.y), num, _max);
		return UnityEngine.Random.Range(num, maxInclusive);
	}
}
