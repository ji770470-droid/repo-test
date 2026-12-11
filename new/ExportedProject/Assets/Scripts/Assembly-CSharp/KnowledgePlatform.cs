using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class KnowledgePlatform : MonoBehaviour
{
	public enum State
	{
		Dormant = 0,
		Near = 1,
		Connected = 2,
		Activating = 3,
		Activated = 4,
		ResetFlicker = 5,
		Finalizing = 6,
		Broken = 7
	}

	private class BreakBit
	{
		public Transform transform;

		public Vector3 velocity;

		public Vector3 rotation;

		public float delay;

		public float timer;
	}

	private class GlyphRay
	{
		public Transform transform;

		public MeshRenderer renderer;

		public Material material;

		public Vector3 position;

		public Vector2 size;
	}

	public KnowledgeGlyphSide glyphSide;

	public Shader glyphShader;

	public Shader glyphRayShader;

	public Texture2D[] glyphTextures;

	public Mesh[] platformMeshes;

	public Material sparkParticlesMaterial;

	public Sound activationLoop = new Sound();

	public float platformColliderPadding = 0.02f;

	public float detectionRadius = 1.35f;

	public float detectionDistance = 1.6f;

	public float connectionLateralDistance = 0.32f;

	public float connectionPlacementEase = 1.3f;

	public float connectionSurfaceDistance = 0.26f;

	[Range(0f, 1f)]
	public float connectionNormalDot = 0.94f;

	public float activationTime = 0.65f;

	public float dormantIntensity = 0.08f;

	public float nearIntensity = 1.2f;

	public float connectedIntensity = 4.5f;

	public float activatedIntensity = 7f;

	public float intensitySpeed = 14f;

	public float resetFlickerTime = 1.4f;

	[ColorUsage(true, true)]
	public Color chargingGlyphColor = new Color(0.035f, 1.1f, 0.12f, 1f);

	[ColorUsage(true, true)]
	public Color finalGlyphColor = new Color(1f, 0.24f, 0.01f, 1f);

	[Range(0f, 1f)]
	public float glyphRayShortLengthMultiplier = 0.3f;

	public float finalGlyphRayIntensity = 1.35f;

	public float activationGlyphRayIntensity = 0.72f;

	public float finalEnergyTime = 0.65f;

	public int glyphRayLayers = 9;

	public float glyphRayLength = 1.8f;

	public float glyphRaySpread = 0.18f;

	public float glyphRayIntensity = 0.32f;

	public float connectionShakeStrength = 3.5f;

	public float connectionImpactStrength = 4.5f;

	public float connectionShakeDistanceMin = 3f;

	public float connectionShakeDistanceMax = 12f;

	public float connectionLightFlash = 12f;

	public float connectionLightFlashTime = 0.22f;

	public float connectionCubeImpulse = 1.4f;

	public float breakFlashTime = 0.28f;

	public float breakFlashRange = 9f;

	public float breakFlashIntensity = 8f;

	public float breakShakeStrength = 1.5f;

	public float breakImpactStrength = 4f;

	public float breakShakeDistanceMin = 3f;

	public float breakShakeDistanceMax = 18f;

	public int breakBitCount = 20;

	public int breakParticleCount = 24;

	public float breakSuctionSpeed = 8f;

	public float breakSuctionAcceleration = 5f;

	public float breakBitLifetime = 3.5f;

	private static readonly List<KnowledgePlatform> instances = new List<KnowledgePlatform>();

	private static ParticleSystem breakLightningSource;

	private Collider[] detectionHits = new Collider[32];

	private LayerMask detectionMask;

	private readonly List<BreakBit> breakBits = new List<BreakBit>();

	private readonly List<GlyphRay> glyphRays = new List<GlyphRay>();

	private readonly BoxCollider[] rampColliders = new BoxCollider[4];

	private MeshFilter baseMeshFilter;

	private MeshRenderer baseRenderer;

	private MeshRenderer glyphRenderer;

	private Collider platformCollider;

	private ValuableCubeOfKnowledge candidateCube;

	private ValuableCubeOfKnowledge boundCube;

	private Material baseMaterial;

	private Material glyphMaterial;

	private Material breakGlowMaterial;

	private Mesh glyphRayMesh;

	private Light platformLight;

	private State currentState;

	private bool stateStart = true;

	private float candidateTimer;

	private float candidateFindTimer;

	private float activationTimer;

	private float activationVisualTimer;

	private float resetTimer;

	private float lightFlashTimer;

	private float finalEnergyTimer;

	private float finalBreakDelayTimer;

	private float breakFlashTimer;

	private float currentIntensity;

	private Vector3 breakTargetPosition;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instances.Clear();
		breakLightningSource = null;
	}

	private void Awake()
	{
		detectionMask = SemiFunc.LayerMaskGetPhysGrabObject();
		ReferencesGet();
		VisualSetup();
		BreakLightningSourceGet();
	}

	private void OnEnable()
	{
		candidateFindTimer = 0f;
		if (!instances.Contains(this))
		{
			instances.Add(this);
		}
	}

	private void Update()
	{
		CandidateTick();
		StateMachine();
		VisualLogic();
		BreakBitsLogic();
		ActivationLoopLogic();
	}

	private void OnDisable()
	{
		AudioCleanup();
		instances.Remove(this);
	}

	private void OnDestroy()
	{
		AudioCleanup();
		instances.Remove(this);
		foreach (BreakBit breakBit in breakBits)
		{
			if ((bool)breakBit.transform)
			{
				Object.Destroy(breakBit.transform.gameObject);
			}
		}
		foreach (GlyphRay glyphRay in glyphRays)
		{
			if ((bool)glyphRay.material)
			{
				Object.Destroy(glyphRay.material);
			}
		}
		if ((bool)baseMaterial)
		{
			Object.Destroy(baseMaterial);
		}
		if ((bool)glyphMaterial)
		{
			Object.Destroy(glyphMaterial);
		}
		if ((bool)breakGlowMaterial)
		{
			Object.Destroy(breakGlowMaterial);
		}
		if ((bool)glyphRayMesh)
		{
			Object.Destroy(glyphRayMesh);
		}
	}

	private void StateMachine()
	{
		switch (currentState)
		{
		case State.Dormant:
			StateDormant();
			break;
		case State.Near:
			StateNear();
			break;
		case State.Connected:
			StateConnected();
			break;
		case State.Activating:
			StateActivating();
			break;
		case State.Activated:
			StateActivated();
			break;
		case State.ResetFlicker:
			StateResetFlicker();
			break;
		case State.Finalizing:
			StateFinalizing();
			break;
		case State.Broken:
			StateBroken();
			break;
		}
	}

	private void StateDormant()
	{
		if (stateStart)
		{
			stateStart = false;
			activationTimer = 0f;
		}
		CandidateFind();
		if (candidateTimer > 0f)
		{
			StateSet(State.Near);
		}
	}

	private void StateNear()
	{
		if (stateStart)
		{
			stateStart = false;
			activationTimer = 0f;
		}
		CandidateFind();
		if (candidateTimer <= 0f)
		{
			candidateCube = null;
			StateSet(State.Dormant);
		}
		else if (ConnectionCorrectGet())
		{
			StateSet(State.Connected);
		}
	}

	private void StateConnected()
	{
		if (stateStart)
		{
			stateStart = false;
			activationTimer = 0f;
		}
		CandidateFind();
		if (candidateTimer <= 0f)
		{
			candidateCube = null;
			StateSet(State.Dormant);
			return;
		}
		if (!ConnectionCorrectGet())
		{
			StateSet(State.Near);
			return;
		}
		activationTimer += Time.deltaTime;
		if (!(activationTimer < activationTime) && SemiFunc.IsMasterClientOrSingleplayer())
		{
			activationTimer = 0f;
			candidateCube.SideActivate(glyphSide, this);
		}
	}

	private void StateActivated()
	{
		if (stateStart)
		{
			stateStart = false;
		}
		if (!boundCube || !boundCube.isActiveAndEnabled)
		{
			StateSet(State.ResetFlicker);
		}
	}

	private void StateActivating()
	{
		if (stateStart)
		{
			stateStart = false;
		}
		if (!boundCube || !boundCube.isActiveAndEnabled)
		{
			StateSet(State.ResetFlicker);
			return;
		}
		activationVisualTimer -= Time.deltaTime;
		if (activationVisualTimer <= 0f)
		{
			StateSet(State.Activated);
		}
	}

	private void StateResetFlicker()
	{
		if (stateStart)
		{
			stateStart = false;
			resetTimer = resetFlickerTime;
			candidateCube = null;
			candidateTimer = 0f;
			activationTimer = 0f;
			activationVisualTimer = 0f;
		}
		resetTimer -= Time.deltaTime;
		if (!(resetTimer > 0f))
		{
			boundCube = null;
			StateSet(State.Dormant);
		}
	}

	private void StateFinalizing()
	{
		if (stateStart)
		{
			stateStart = false;
			finalEnergyTimer = finalEnergyTime;
			PlatformCollidersDisable();
		}
		if ((bool)boundCube)
		{
			float num = boundCube.PlatformBreakTimeLeftGet(glyphSide);
			finalBreakDelayTimer = Mathf.Max(0f, num);
			finalEnergyTimer = Mathf.Clamp(num + finalEnergyTime, 0f, finalEnergyTime);
		}
		else
		{
			finalBreakDelayTimer = Mathf.Max(0f, finalBreakDelayTimer - Time.deltaTime);
			if (finalBreakDelayTimer <= 0f)
			{
				finalEnergyTimer -= Time.deltaTime;
			}
		}
		if (finalEnergyTimer <= 0f)
		{
			StateSet(State.Broken);
		}
	}

	private void StateBroken()
	{
		if (!stateStart)
		{
			return;
		}
		stateStart = false;
		breakTargetPosition = (boundCube ? boundCube.transform.position : (base.transform.position + base.transform.up * 1.5f));
		PlatformCollidersDisable();
		if ((bool)baseRenderer)
		{
			baseRenderer.enabled = false;
		}
		if ((bool)glyphRenderer)
		{
			glyphRenderer.enabled = false;
		}
		breakFlashTimer = breakFlashTime;
		foreach (GlyphRay glyphRay in glyphRays)
		{
			if ((bool)glyphRay.renderer)
			{
				glyphRay.renderer.enabled = false;
			}
		}
		BreakFlashCreate();
		BreakLightningCreate();
		BreakBurstCreate();
		BreakBitsCreate();
		if ((bool)boundCube)
		{
			boundCube.PlatformBreakSoundPlay(glyphSide, ConnectionPositionGet());
		}
		if ((bool)GameDirector.instance)
		{
			Vector3 position = ConnectionPositionGet();
			SemiFunc.CameraShakeDistance(position, breakShakeStrength, 0.2f, breakShakeDistanceMin, breakShakeDistanceMax);
			SemiFunc.CameraShakeImpactDistance(position, breakImpactStrength, 0.1f, breakShakeDistanceMin, breakShakeDistanceMax);
		}
	}

	private void StateSet(State _state)
	{
		if (currentState != _state)
		{
			currentState = _state;
			stateStart = true;
		}
	}

	private void CandidateFind()
	{
		if ((bool)boundCube || candidateFindTimer > 0f)
		{
			return;
		}
		candidateFindTimer = 0.05f;
		if (!ValuableCubeOfKnowledge.AnyCanConnectGet(glyphSide))
		{
			return;
		}
		Vector3 center = base.transform.position + base.transform.up * detectionDistance * 0.5f;
		Vector3 halfExtents = new Vector3(detectionRadius, detectionDistance * 0.5f, detectionRadius);
		int num;
		for (num = Physics.OverlapBoxNonAlloc(center, halfExtents, detectionHits, base.transform.rotation, detectionMask, QueryTriggerInteraction.Ignore); num == detectionHits.Length; num = Physics.OverlapBoxNonAlloc(center, halfExtents, detectionHits, base.transform.rotation, detectionMask, QueryTriggerInteraction.Ignore))
		{
			detectionHits = new Collider[detectionHits.Length * 2];
		}
		ValuableCubeOfKnowledge valuableCubeOfKnowledge = null;
		float num2 = float.MaxValue;
		Vector3 vector = ConnectionPositionGet();
		for (int i = 0; i < num; i++)
		{
			ValuableCubeOfKnowledge componentInParent = detectionHits[i].GetComponentInParent<ValuableCubeOfKnowledge>();
			if ((bool)componentInParent && componentInParent.CanConnectGet(glyphSide))
			{
				float num3 = Vector3.SqrMagnitude(vector - componentInParent.SideWorldPositionGet(glyphSide));
				if (!(num3 >= num2))
				{
					valuableCubeOfKnowledge = componentInParent;
					num2 = num3;
				}
			}
		}
		if ((bool)valuableCubeOfKnowledge)
		{
			candidateCube = valuableCubeOfKnowledge;
			candidateTimer = 0.12f;
		}
	}

	private void CandidateTick()
	{
		if (candidateFindTimer > 0f)
		{
			candidateFindTimer = Mathf.Max(0f, candidateFindTimer - Time.deltaTime);
		}
		if (candidateTimer > 0f)
		{
			candidateTimer -= Time.deltaTime;
		}
		if (lightFlashTimer > 0f)
		{
			lightFlashTimer -= Time.deltaTime;
		}
	}

	private bool ConnectionCorrectGet()
	{
		if (!candidateCube || !candidateCube.CanConnectGet(glyphSide))
		{
			return false;
		}
		Vector3 vector = candidateCube.SideWorldPositionGet(glyphSide) - ConnectionPositionGet();
		float num = Mathf.Abs(Vector3.Dot(vector, base.transform.up));
		float magnitude = Vector3.ProjectOnPlane(vector, base.transform.up).magnitude;
		if (num <= connectionSurfaceDistance * connectionPlacementEase)
		{
			return magnitude <= connectionLateralDistance * connectionPlacementEase;
		}
		return false;
	}

	private Vector3 ConnectionPositionGet()
	{
		BoxCollider boxCollider = platformCollider as BoxCollider;
		if ((bool)boxCollider)
		{
			return base.transform.TransformPoint(boxCollider.center + Vector3.up * boxCollider.size.y * 0.5f);
		}
		if ((bool)platformCollider)
		{
			return platformCollider.ClosestPoint(platformCollider.bounds.center + base.transform.up * platformCollider.bounds.size.magnitude);
		}
		return base.transform.position + base.transform.up * 0.1f;
	}

	public Vector3 AlignmentPositionGet()
	{
		return ConnectionPositionGet();
	}

	public static KnowledgePlatform ClosestGet(KnowledgeGlyphSide _side, Vector3 _position)
	{
		KnowledgePlatform result = null;
		float num = 0.0025000002f;
		foreach (KnowledgePlatform instance in instances)
		{
			if ((bool)instance && instance.glyphSide == _side && instance.CanBindGet())
			{
				float num2 = Vector3.SqrMagnitude(instance.AlignmentPositionGet() - _position);
				if (!(num2 >= num))
				{
					result = instance;
					num = num2;
				}
			}
		}
		return result;
	}

	public static bool AnyWithinDistanceGet(Vector3 _position, float _distance)
	{
		float num = _distance * _distance;
		foreach (KnowledgePlatform instance in instances)
		{
			if ((bool)instance && instance.isActiveAndEnabled && Vector3.SqrMagnitude(instance.transform.position - _position) <= num)
			{
				return true;
			}
		}
		return false;
	}

	private bool CanBindGet()
	{
		if (!boundCube && currentState != State.Finalizing)
		{
			return currentState != State.Broken;
		}
		return false;
	}

	private void ActivationLoopLogic()
	{
		if (activationLoop == null || activationLoop.Sounds == null || activationLoop.Sounds.Length == 0)
		{
			return;
		}
		bool flag = currentState == State.Activating && activationVisualTimer > 0f && (bool)boundCube && boundCube.isActiveAndEnabled;
		Vector3 position = ConnectionPositionGet();
		if (!activationLoop.Source & flag)
		{
			activationLoop.LoopSourceCreate(position);
		}
		if ((bool)activationLoop.Source)
		{
			activationLoop.Source.transform.position = position;
			activationLoop.StartTimeOverride = 0f;
			float pitchMultiplier = (boundCube ? boundCube.ActivationPitchGet() : 1f);
			activationLoop.PlayLoop(flag, 4f, 8f, pitchMultiplier);
			if (!flag && !activationLoop.Source.isPlaying)
			{
				AudioCleanup();
			}
		}
	}

	private void AudioCleanup()
	{
		if (activationLoop != null && (bool)activationLoop.Source)
		{
			activationLoop.Source.Stop();
			Object.Destroy(activationLoop.Source.gameObject);
			activationLoop.Source = null;
		}
	}

	public void ActivationApply(ValuableCubeOfKnowledge _cube, float _visualTime)
	{
		if ((bool)_cube && (!boundCube || !(boundCube != _cube)) && currentState != State.Broken)
		{
			boundCube = _cube;
			candidateCube = _cube;
			candidateTimer = 0f;
			activationVisualTimer = Mathf.Max(0f, _visualTime);
			StateSet((activationVisualTimer > 0f) ? State.Activating : State.Activated);
			if (activationVisualTimer > 0f)
			{
				ConnectionEvent();
			}
		}
	}

	public void ResetBegin(ValuableCubeOfKnowledge _cube, float _time)
	{
		if (!(boundCube != _cube) && currentState != State.Finalizing && currentState != State.Broken)
		{
			StateSet(State.ResetFlicker);
			StateResetFlicker();
			resetTimer = Mathf.Max(0f, _time);
			if (resetTimer <= 0f)
			{
				StateResetFlicker();
			}
		}
	}

	public void CubeDestroyed(ValuableCubeOfKnowledge _cube)
	{
		if (!(boundCube != _cube) && currentState != State.Broken)
		{
			if (currentState == State.Finalizing)
			{
				StateSet(State.Broken);
			}
			else
			{
				StateSet(State.ResetFlicker);
			}
		}
	}

	public void BreakBegin(ValuableCubeOfKnowledge _cube, float _delay = 0f)
	{
		if (!(boundCube != _cube) && currentState != State.Finalizing && currentState != State.Broken)
		{
			finalBreakDelayTimer = Mathf.Max(0f, _delay);
			StateSet(State.Finalizing);
		}
	}

	private void ConnectionEvent()
	{
		Vector3 position = ConnectionPositionGet();
		lightFlashTimer = connectionLightFlashTime;
		ConnectionBurstCreate(position);
		SemiFunc.CameraShakeDistance(position, connectionShakeStrength, 0.32f, connectionShakeDistanceMin, connectionShakeDistanceMax);
		SemiFunc.CameraShakeImpactDistance(position, connectionImpactStrength, 0.12f, connectionShakeDistanceMin, connectionShakeDistanceMax);
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			boundCube.ConnectionImpactApply(base.transform.up * connectionCubeImpulse);
		}
	}

	private void ReferencesGet()
	{
		platformCollider = GetComponent<Collider>();
		for (int i = 0; i < rampColliders.Length; i++)
		{
			Transform transform = base.transform.Find("Ramp " + i);
			rampColliders[i] = (transform ? transform.GetComponent<BoxCollider>() : null);
		}
		Transform transform2 = base.transform.Find("Base");
		Transform transform3 = base.transform.Find("Glyph");
		if ((bool)transform2)
		{
			baseMeshFilter = transform2.GetComponent<MeshFilter>();
			baseRenderer = transform2.GetComponent<MeshRenderer>();
		}
		if ((bool)transform3)
		{
			glyphRenderer = transform3.GetComponent<MeshRenderer>();
		}
	}

	private void VisualSetup()
	{
		PlatformMeshApply();
		Shader shader = Shader.Find("Standard");
		if ((bool)baseRenderer && (bool)baseRenderer.sharedMaterial)
		{
			baseMaterial = new Material(baseRenderer.sharedMaterial);
			if (baseMaterial.HasProperty("_EmissionColor"))
			{
				baseMaterial.EnableKeyword("_EMISSION");
			}
		}
		else if ((bool)shader)
		{
			baseMaterial = new Material(shader);
			baseMaterial.color = new Color(0.035f, 0.09f, 0.1f, 1f);
			baseMaterial.SetFloat("_Metallic", 0.65f);
			baseMaterial.SetFloat("_Glossiness", 0.72f);
			baseMaterial.EnableKeyword("_EMISSION");
		}
		if ((bool)shader)
		{
			breakGlowMaterial = new Material(shader);
			breakGlowMaterial.color = new Color(1f, 0.22f, 0.015f, 1f);
			breakGlowMaterial.EnableKeyword("_EMISSION");
			breakGlowMaterial.SetColor("_EmissionColor", new Color(7f, 1.3f, 0.04f));
		}
		Shader shader2 = (glyphShader ? glyphShader : Shader.Find("Semiwork/Knowledge Glyph"));
		if ((bool)shader2)
		{
			glyphMaterial = new Material(shader2);
		}
		if ((bool)baseRenderer && (bool)baseMaterial)
		{
			baseRenderer.sharedMaterial = baseMaterial;
		}
		if ((bool)glyphRenderer && (bool)glyphMaterial)
		{
			glyphRenderer.sharedMaterial = glyphMaterial;
		}
		GameObject gameObject = new GameObject("Glyph Light");
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		gameObject.transform.localPosition = Vector3.up * 0.25f;
		platformLight = gameObject.AddComponent<Light>();
		platformLight.type = LightType.Point;
		platformLight.shadows = LightShadows.None;
		platformLight.color = chargingGlyphColor;
		platformLight.range = 4.5f;
		platformLight.intensity = 0f;
		GlyphTextureApply();
		GlyphRaysSetup();
	}

	private void GlyphTextureApply()
	{
		if (!glyphMaterial || glyphTextures == null)
		{
			return;
		}
		int num = (int)glyphSide;
		if (num < 0 || num >= glyphTextures.Length || !glyphTextures[num])
		{
			return;
		}
		glyphMaterial.SetTexture("_MainTex", glyphTextures[num]);
		glyphMaterial.SetColor("_Color", chargingGlyphColor);
		glyphMaterial.SetColor("_BaseColor", new Color(0.001f, 0.018f, 0.011f, 1f));
		foreach (GlyphRay glyphRay in glyphRays)
		{
			if ((bool)glyphRay.material)
			{
				glyphRay.material.SetTexture("_MainTex", glyphTextures[num]);
			}
		}
	}

	private void VisualLogic()
	{
		float target = dormantIntensity;
		switch (currentState)
		{
		case State.Near:
			target = nearIntensity;
			break;
		case State.Connected:
			target = connectedIntensity;
			break;
		case State.Activating:
			target = activatedIntensity;
			break;
		case State.Activated:
			target = activatedIntensity;
			break;
		case State.Finalizing:
			target = activatedIntensity;
			break;
		case State.ResetFlicker:
		{
			float num = Mathf.Clamp01(resetTimer / resetFlickerTime);
			float num2 = ((Mathf.PingPong(Time.time * 22f, 1f) > 0.46f) ? 1f : 0.08f);
			if (SemiFunc.Photosensitivity())
			{
				num2 = 1f;
			}
			target = activatedIntensity * num * num2;
			break;
		}
		case State.Broken:
			target = 0f;
			break;
		}
		currentIntensity = Mathf.MoveTowards(currentIntensity, target, intensitySpeed * Time.deltaTime);
		float num3 = ActivationEndFlashGet();
		if ((bool)glyphMaterial)
		{
			glyphMaterial.SetFloat("_Intensity", currentIntensity * (1f + num3));
		}
		float t = Mathf.Max(EnergyAmountGet(), num3);
		Color color = Color.Lerp(chargingGlyphColor, finalGlyphColor, t);
		if ((bool)glyphMaterial)
		{
			glyphMaterial.SetColor("_Color", color);
		}
		if ((bool)baseMaterial && baseMaterial.HasProperty("_EmissionColor"))
		{
			float t2 = Mathf.InverseLerp(dormantIntensity, activatedIntensity, currentIntensity);
			Color color2 = new Color(0.001f, 0.018f, 0.011f);
			Color color3 = Color.Lerp(chargingGlyphColor * currentIntensity * 0.22f, finalGlyphColor * currentIntensity * 0.22f, t);
			baseMaterial.SetColor("_EmissionColor", Color.Lerp(color2, color3, t2));
		}
		if ((bool)platformLight)
		{
			if (currentState == State.Broken)
			{
				float num4 = (SemiFunc.Photosensitivity() ? 0f : Mathf.Clamp01(breakFlashTimer / Mathf.Max(0.01f, breakFlashTime)));
				platformLight.enabled = num4 > 0f;
				platformLight.range = Mathf.Lerp(4.5f, breakFlashRange, num4);
				platformLight.intensity = breakFlashIntensity * num4 * num4;
				platformLight.color = finalGlyphColor;
			}
			else
			{
				float num5 = ((!SemiFunc.Photosensitivity() && lightFlashTimer > 0f) ? (connectionLightFlash * lightFlashTimer / connectionLightFlashTime) : 0f);
				platformLight.enabled = true;
				platformLight.range = 4.5f;
				platformLight.intensity = currentIntensity * 0.55f + num5;
				platformLight.color = color;
			}
			breakFlashTimer = Mathf.Max(0f, breakFlashTimer - Time.deltaTime);
		}
		GlyphRaysLogic();
	}

	private float ActivationEndFlashGet()
	{
		if (currentState != State.Activated || !boundCube)
		{
			return 0f;
		}
		return boundCube.ActivationEndFlashGet(glyphSide);
	}

	private float FinalEnergyAmountGet()
	{
		if (currentState != State.Finalizing)
		{
			return 0f;
		}
		if (finalBreakDelayTimer > 0f)
		{
			return 0f;
		}
		float num = 1f - finalEnergyTimer / Mathf.Max(0.01f, finalEnergyTime);
		return Mathf.SmoothStep(0f, 1f, num * 4f);
	}

	private float EnergyAmountGet()
	{
		if (currentState == State.Activating)
		{
			return 1f;
		}
		return FinalEnergyAmountGet();
	}

	private void PlatformMeshApply()
	{
		if ((bool)baseMeshFilter && platformMeshes != null)
		{
			int num = (int)glyphSide;
			if (num >= 0 && num < platformMeshes.Length && (bool)platformMeshes[num])
			{
				baseMeshFilter.sharedMesh = platformMeshes[num];
				PlatformColliderApply();
			}
		}
	}

	private void PlatformColliderApply()
	{
		BoxCollider boxCollider = platformCollider as BoxCollider;
		if ((bool)boxCollider && (bool)baseMeshFilter && (bool)baseMeshFilter.sharedMesh)
		{
			Bounds bounds = baseMeshFilter.sharedMesh.bounds;
			Vector3 localScale = baseMeshFilter.transform.localScale;
			Vector3 vector = Vector3.Scale(bounds.size, AbsVectorGet(localScale));
			Quaternion localRotation = baseMeshFilter.transform.localRotation;
			Vector3 vector2 = AbsVectorGet(localRotation * Vector3.right);
			Vector3 vector3 = AbsVectorGet(localRotation * Vector3.up);
			Vector3 vector4 = AbsVectorGet(localRotation * Vector3.forward);
			Vector3 vector5 = vector2 * vector.x + vector3 * vector.y + vector4 * vector.z;
			Vector3 center = baseMeshFilter.transform.localPosition + localRotation * Vector3.Scale(bounds.center, localScale);
			boxCollider.center = center;
			boxCollider.size = vector5 + Vector3.one * platformColliderPadding;
			PlatformRampsApply(boxCollider);
		}
	}

	private void PlatformRampsApply(BoxCollider _platform)
	{
		Vector3 size = _platform.size;
		float num = size.y / Mathf.Sin(0.61086524f);
		float num2 = Mathf.Min(0.02f, size.y * 0.25f);
		for (int i = 0; i < rampColliders.Length; i++)
		{
			BoxCollider boxCollider = rampColliders[i];
			if ((bool)boxCollider)
			{
				Quaternion quaternion = Quaternion.Euler(0f, (float)i * 90f, 0f);
				Quaternion quaternion2 = quaternion * Quaternion.Euler(35f, 0f, 0f);
				float num3 = ((i % 2 == 0) ? size.z : size.x);
				float x = ((i % 2 == 0) ? size.x : size.z);
				Vector3 vector = _platform.center + Vector3.up * (size.y * 0.5f) + quaternion * Vector3.forward * (num3 * 0.5f);
				boxCollider.transform.localPosition = vector + quaternion2 * Vector3.forward * (num * 0.5f) - quaternion2 * Vector3.up * (num2 * 0.5f);
				boxCollider.transform.localRotation = quaternion2;
				boxCollider.transform.localScale = Vector3.one;
				boxCollider.center = Vector3.zero;
				boxCollider.size = new Vector3(x, num2, num);
			}
		}
	}

	private void PlatformCollidersDisable()
	{
		if ((bool)platformCollider)
		{
			platformCollider.enabled = false;
		}
		for (int i = 0; i < rampColliders.Length; i++)
		{
			if ((bool)rampColliders[i])
			{
				rampColliders[i].enabled = false;
			}
		}
	}

	private Vector3 AbsVectorGet(Vector3 _vector)
	{
		return new Vector3(Mathf.Abs(_vector.x), Mathf.Abs(_vector.y), Mathf.Abs(_vector.z));
	}

	private void GlyphRaysSetup()
	{
		if ((bool)glyphRenderer && glyphRayLayers > 0)
		{
			MeshFilter component = glyphRenderer.GetComponent<MeshFilter>();
			Shader shader = (glyphRayShader ? glyphRayShader : Shader.Find("Semiwork/Knowledge Glyph Ray"));
			if ((bool)component && (bool)component.sharedMesh && (bool)shader)
			{
				Bounds bounds = component.sharedMesh.bounds;
				Vector3 localScale = glyphRenderer.transform.localScale;
				Vector3 vector = Vector3.Scale(bounds.center, localScale);
				Vector2 vector2 = new Vector2(Mathf.Abs(bounds.size.x * localScale.x), Mathf.Abs(bounds.size.y * localScale.y));
				Rect rect = KnowledgeGlyphSideUtility.GlyphUvRectGet(glyphSide);
				Vector2 vector3 = new Vector2(1f - rect.center.x, rect.center.y) - Vector2.one * 0.5f;
				Vector3 vector4 = vector + new Vector3(vector3.x * vector2.x, vector3.y * vector2.y, 0.001f);
				Vector3 vector5 = glyphRenderer.transform.localPosition + glyphRenderer.transform.localRotation * vector4;
				Vector2 size = Vector2.Scale(vector2, rect.size);
				glyphRayMesh = KnowledgeGlyphRayMeshUtility.Create(glyphRaySpread);
				GameObject gameObject = new GameObject("Glyph Ray");
				gameObject.transform.SetParent(base.transform, worldPositionStays: false);
				gameObject.transform.localRotation = glyphRenderer.transform.localRotation;
				gameObject.transform.localPosition = vector5;
				gameObject.transform.localScale = new Vector3(size.x, size.y, 0f);
				gameObject.AddComponent<MeshFilter>().sharedMesh = glyphRayMesh;
				MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
				Material material = new Material(shader);
				material.SetColor("_Color", chargingGlyphColor);
				material.SetFloat("_Fade", 1f);
				material.SetFloat("_Spread", glyphRaySpread);
				material.SetFloat("_FlipX", 1f);
				material.SetTextureScale("_MainTex", rect.size);
				material.SetTextureOffset("_MainTex", rect.position);
				meshRenderer.sharedMaterial = material;
				meshRenderer.enabled = false;
				meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
				meshRenderer.receiveShadows = false;
				meshRenderer.lightProbeUsage = LightProbeUsage.Off;
				meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
				glyphRays.Add(new GlyphRay
				{
					transform = gameObject.transform,
					renderer = meshRenderer,
					material = material,
					position = vector5,
					size = size
				});
				GlyphTextureApply();
			}
		}
	}

	private void GlyphRaysLogic()
	{
		float num = ((!SemiFunc.Photosensitivity() && lightFlashTimer > 0f) ? (connectionLightFlash * lightFlashTimer / connectionLightFlashTime) : 0f);
		float t = Mathf.InverseLerp(dormantIntensity, activatedIntensity, currentIntensity);
		float num2 = Mathf.SmoothStep(0f, 1f, t);
		float t2 = FinalEnergyAmountGet();
		float t3 = Mathf.Max((currentState == State.Activating) ? 1f : ActivationEndFlashGet(), t2);
		float z = Mathf.Lerp(glyphRayLength * glyphRayShortLengthMultiplier * num2, glyphRayLength, t3);
		float num3 = Mathf.Lerp(0.03f, glyphRayIntensity, num2) + num * 0.025f;
		float num4 = Mathf.Lerp(activationGlyphRayIntensity, finalGlyphRayIntensity, t2);
		float num5 = Mathf.Lerp(num3, num4, t3);
		foreach (GlyphRay glyphRay in glyphRays)
		{
			if ((bool)glyphRay.transform && (bool)glyphRay.renderer && (bool)glyphRay.material)
			{
				bool flag = currentState != State.Dormant && currentState != State.Broken && num5 > 0.025f;
				if (glyphRay.renderer.enabled != flag)
				{
					glyphRay.renderer.enabled = flag;
				}
				if (flag)
				{
					glyphRay.transform.localPosition = glyphRay.position;
					glyphRay.transform.localScale = new Vector3(glyphRay.size.x, glyphRay.size.y, z);
					glyphRay.material.SetFloat("_Intensity", num5);
					glyphRay.material.SetColor("_Color", Color.Lerp(chargingGlyphColor, finalGlyphColor, t3));
				}
			}
		}
	}

	private void ConnectionBurstCreate(Vector3 _position)
	{
		if (SemiFunc.Photosensitivity())
		{
			return;
		}
		int num = (boundCube ? boundCube.ParticleBurstCountGet(32) : 26);
		if (num > 0)
		{
			GameObject obj = new GameObject("Knowledge Connection Burst");
			obj.transform.position = _position;
			ParticleSystem particleSystem = obj.AddComponent<ParticleSystem>();
			particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
			if ((bool)component && (bool)sparkParticlesMaterial)
			{
				component.sharedMaterial = sparkParticlesMaterial;
			}
			ParticleSystem.MainModule main = particleSystem.main;
			main.loop = false;
			main.playOnAwake = false;
			main.duration = 0.01f;
			main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.7f);
			main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
			main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.12f);
			main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.12f, 0.01f), new Color(1f, 0.8f, 0.12f));
			main.maxParticles = num;
			main.stopAction = ParticleSystemStopAction.Destroy;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			ParticleSystem.ShapeModule shape = particleSystem.shape;
			shape.shapeType = ParticleSystemShapeType.Hemisphere;
			shape.radius = 0.35f;
			ParticleSystem.EmissionModule emission = particleSystem.emission;
			emission.rateOverTime = 0f;
			emission.rateOverDistance = 0f;
			emission.SetBursts(new ParticleSystem.Burst[1]
			{
				new ParticleSystem.Burst(0f, (short)num)
			});
			ParticleSizeEndZeroApply(particleSystem);
			if ((bool)boundCube)
			{
				boundCube.ParticleBurstRegister(particleSystem);
			}
			particleSystem.Play();
		}
	}

	private void ParticleSizeEndZeroApply(ParticleSystem _particles)
	{
		ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = _particles.sizeOverLifetime;
		sizeOverLifetime.enabled = true;
		sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f, 0f, 0f), new Keyframe(0.72f, 0.85f, -0.3f, -0.3f), new Keyframe(1f, 0f, -4f, -4f)));
	}

	private void BreakBurstCreate()
	{
		if (SemiFunc.Photosensitivity())
		{
			return;
		}
		int num = Mathf.Clamp(breakParticleCount, 1, 6);
		int num2 = (boundCube ? boundCube.ParticleBurstCountGet(num) : num);
		if (num2 > 0)
		{
			GameObject obj = new GameObject("Knowledge Platform Break Burst");
			obj.transform.position = ConnectionPositionGet();
			obj.transform.rotation = base.transform.rotation * Quaternion.Euler(-90f, 0f, 0f);
			ParticleSystem particleSystem = obj.AddComponent<ParticleSystem>();
			particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
			if ((bool)component)
			{
				component.sharedMaterial = sparkParticlesMaterial;
				component.trailMaterial = sparkParticlesMaterial;
				component.renderMode = ParticleSystemRenderMode.Billboard;
				component.shadowCastingMode = ShadowCastingMode.Off;
				component.receiveShadows = false;
			}
			ParticleSystem.MainModule main = particleSystem.main;
			main.loop = false;
			main.playOnAwake = false;
			main.duration = 0.01f;
			main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
			main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 9f);
			main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
			main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.3f, 0.015f), new Color(1f, 0.9f, 0.25f));
			main.maxParticles = num2;
			main.stopAction = ParticleSystemStopAction.Destroy;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			ParticleSystem.ShapeModule shape = particleSystem.shape;
			shape.shapeType = ParticleSystemShapeType.Hemisphere;
			shape.radius = 0.35f;
			ParticleSystem.EmissionModule emission = particleSystem.emission;
			emission.rateOverTime = 0f;
			emission.rateOverDistance = 0f;
			emission.SetBursts(new ParticleSystem.Burst[1]
			{
				new ParticleSystem.Burst(0f, (short)num2)
			});
			ParticleSizeEndZeroApply(particleSystem);
			ParticleSystem.TrailModule trails = particleSystem.trails;
			trails.enabled = true;
			trails.ratio = 1f;
			trails.lifetime = 0.3f;
			trails.minVertexDistance = 0.2f;
			trails.worldSpace = true;
			trails.dieWithParticles = true;
			trails.sizeAffectsWidth = true;
			trails.inheritParticleColor = true;
			trails.widthOverTrail = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.15f, 1f), new Keyframe(1f, 0f)));
			Gradient gradient = new Gradient();
			gradient.SetKeys(new GradientColorKey[2]
			{
				new GradientColorKey(Color.white, 0f),
				new GradientColorKey(new Color(1f, 0.3f, 0.015f), 1f)
			}, new GradientAlphaKey[2]
			{
				new GradientAlphaKey(1f, 0f),
				new GradientAlphaKey(0f, 1f)
			});
			trails.colorOverTrail = new ParticleSystem.MinMaxGradient(gradient);
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particleSystem.colorOverLifetime;
			colorOverLifetime.enabled = true;
			colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);
			if ((bool)boundCube)
			{
				boundCube.ParticleBurstRegister(particleSystem);
			}
			particleSystem.Play();
		}
	}

	private void BreakLightningSourceGet()
	{
		if (!breakLightningSource)
		{
			GameObject gameObject = Resources.Load<GameObject>("Items/Item Mine Stun");
			if ((bool)gameObject && gameObject.TryGetComponent<ItemMineStun>(out var component))
			{
				breakLightningSource = component.particleLightning;
			}
		}
	}

	private void BreakLightningCreate()
	{
		if (SemiFunc.Photosensitivity() || !breakLightningSource)
		{
			return;
		}
		int num = (boundCube ? boundCube.ParticleBurstCountGet(3) : 3);
		if (num > 0)
		{
			ParticleSystem particleSystem = Object.Instantiate(breakLightningSource, ConnectionPositionGet(), base.transform.rotation);
			particleSystem.name = "Knowledge Platform Electricity";
			particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			particleSystem.transform.localScale = Vector3.one;
			ParticleSystem.MainModule main = particleSystem.main;
			main.loop = false;
			main.playOnAwake = false;
			main.prewarm = false;
			main.duration = 0.01f;
			main.startDelay = 0f;
			main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.4f);
			main.startColor = new Color(1f, 0.62f, 0.06f, 1f);
			main.maxParticles = num;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
			main.stopAction = ParticleSystemStopAction.Destroy;
			ParticleSystem.EmissionModule emission = particleSystem.emission;
			emission.enabled = true;
			emission.rateOverTime = 0f;
			emission.rateOverDistance = 0f;
			emission.SetBursts(new ParticleSystem.Burst[1]
			{
				new ParticleSystem.Burst(0f, (short)num)
			});
			ParticleSystem.SubEmittersModule subEmitters = particleSystem.subEmitters;
			subEmitters.enabled = false;
			ParticleSystem.LightsModule lights = particleSystem.lights;
			lights.enabled = false;
			ParticleSystem.NoiseModule noise = particleSystem.noise;
			noise.quality = ParticleSystemNoiseQuality.Low;
			noise.octaveCount = 1;
			Gradient gradient = new Gradient();
			gradient.SetKeys(new GradientColorKey[2]
			{
				new GradientColorKey(new Color(1f, 0.85f, 0.35f), 0f),
				new GradientColorKey(new Color(1f, 0.3f, 0.01f), 1f)
			}, new GradientAlphaKey[3]
			{
				new GradientAlphaKey(1f, 0f),
				new GradientAlphaKey(1f, 0.35f),
				new GradientAlphaKey(0f, 1f)
			});
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particleSystem.colorOverLifetime;
			colorOverLifetime.enabled = true;
			colorOverLifetime.color = gradient;
			ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = particleSystem.sizeOverLifetime;
			sizeOverLifetime.enabled = true;
			sizeOverLifetime.separateAxes = false;
			sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.5f, 0.8f), new Keyframe(1f, 0f)));
			ParticleSystem.TrailModule trails = particleSystem.trails;
			trails.worldSpace = true;
			trails.dieWithParticles = true;
			trails.lifetime = 0.2f;
			trails.minVertexDistance = 0.12f;
			trails.inheritParticleColor = true;
			trails.colorOverLifetime = Color.white;
			trails.colorOverTrail = gradient;
			ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
			Material material = new Material(component.sharedMaterial);
			material.SetColor("_Color", Color.white);
			material.SetColor("_EmissionColor", Color.black);
			material.DisableKeyword("_COLORADDSUBDIFF_ON");
			material.DisableKeyword("_COLOROVERLAY_ON");
			material.DisableKeyword("_COLORCOLOR_ON");
			component.sharedMaterial = material;
			component.trailMaterial = material;
			component.shadowCastingMode = ShadowCastingMode.Off;
			component.receiveShadows = false;
			Object.Destroy(material, 1f);
			Object.Destroy(particleSystem.gameObject, 0.8f);
			if ((bool)boundCube)
			{
				boundCube.ParticleBurstRegister(particleSystem);
			}
			particleSystem.Play();
		}
	}

	private void BreakFlashCreate()
	{
		if (!SemiFunc.Photosensitivity() && (!boundCube || boundCube.ParticleBurstCountGet(1) > 0))
		{
			GameObject obj = new GameObject("Knowledge Platform Particle Flash");
			obj.transform.position = ConnectionPositionGet();
			ParticleSystem particleSystem = obj.AddComponent<ParticleSystem>();
			particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
			component.sharedMaterial = sparkParticlesMaterial;
			component.renderMode = ParticleSystemRenderMode.Billboard;
			component.shadowCastingMode = ShadowCastingMode.Off;
			component.receiveShadows = false;
			ParticleSystem.MainModule main = particleSystem.main;
			main.loop = false;
			main.playOnAwake = false;
			main.duration = 0.01f;
			main.startLifetime = 0.18f;
			main.startSpeed = 0f;
			main.startSize = 2.5f;
			main.startColor = new Color(1f, 0.75f, 0.18f, 0.9f);
			main.maxParticles = 1;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			main.stopAction = ParticleSystemStopAction.Destroy;
			ParticleSystem.ShapeModule shape = particleSystem.shape;
			shape.enabled = false;
			ParticleSystem.EmissionModule emission = particleSystem.emission;
			emission.rateOverTime = 0f;
			emission.rateOverDistance = 0f;
			emission.SetBursts(new ParticleSystem.Burst[1]
			{
				new ParticleSystem.Burst(0f, 1)
			});
			ParticleSizeEndZeroApply(particleSystem);
			if ((bool)boundCube)
			{
				boundCube.ParticleBurstRegister(particleSystem);
			}
			particleSystem.Play();
		}
	}

	private void BreakBitsCreate()
	{
		int num = Mathf.Clamp(breakBitCount, 1, 8);
		int num2 = Mathf.Clamp(breakParticleCount, 0, 1);
		for (int i = 0; i < num + num2; i++)
		{
			bool flag = i >= num;
			GameObject gameObject = GameObject.CreatePrimitive((!flag) ? PrimitiveType.Cube : PrimitiveType.Sphere);
			gameObject.name = (flag ? "Knowledge Particle" : "Knowledge Platform Bit");
			Collider component = gameObject.GetComponent<Collider>();
			if ((bool)component)
			{
				Object.Destroy(component);
			}
			MeshRenderer component2 = gameObject.GetComponent<MeshRenderer>();
			if ((bool)component2)
			{
				component2.sharedMaterial = ((flag && (bool)breakGlowMaterial) ? breakGlowMaterial : baseMaterial);
			}
			Vector3 position = new Vector3(Random.Range(-1.05f, 1.05f), Random.Range(0.04f, 0.22f), Random.Range(-1.05f, 1.05f));
			gameObject.transform.position = base.transform.TransformPoint(position);
			gameObject.transform.localScale = (flag ? (Vector3.one * Random.Range(0.025f, 0.07f)) : new Vector3(Random.Range(0.08f, 0.24f), Random.Range(0.04f, 0.12f), Random.Range(0.08f, 0.24f)));
			breakBits.Add(new BreakBit
			{
				transform = gameObject.transform,
				velocity = base.transform.up * Random.Range(1.2f, 3.8f) + Random.insideUnitSphere * 1.4f,
				rotation = Random.insideUnitSphere * 420f,
				delay = Random.Range(0.05f, 0.8f),
				timer = breakBitLifetime
			});
		}
	}

	private void BreakBitsLogic()
	{
		if (currentState != State.Broken || breakBits.Count <= 0)
		{
			return;
		}
		if ((bool)boundCube)
		{
			breakTargetPosition = boundCube.transform.position;
		}
		for (int num = breakBits.Count - 1; num >= 0; num--)
		{
			BreakBit breakBit = breakBits[num];
			if (!breakBit.transform)
			{
				breakBits.RemoveAt(num);
			}
			else
			{
				breakBit.timer -= Time.deltaTime;
				breakBit.transform.Rotate(breakBit.rotation * Time.deltaTime, Space.Self);
				if (breakBit.delay > 0f)
				{
					breakBit.delay -= Time.deltaTime;
					breakBit.transform.position += breakBit.velocity * Time.deltaTime;
				}
				else
				{
					Vector3 vector = breakTargetPosition - breakBit.transform.position;
					Vector3 vector2 = vector.normalized * breakSuctionSpeed;
					breakBit.velocity = Vector3.Lerp(breakBit.velocity, vector2, breakSuctionAcceleration * Time.deltaTime);
					breakBit.transform.position += breakBit.velocity * Time.deltaTime;
					breakBit.transform.localScale = Vector3.MoveTowards(breakBit.transform.localScale, Vector3.zero, Time.deltaTime * 0.16f);
					if (vector.sqrMagnitude < 0.04f)
					{
						breakBit.timer = 0f;
					}
				}
				if (!(breakBit.timer > 0f))
				{
					breakBit.transform.localScale = Vector3.zero;
					Object.Destroy(breakBit.transform.gameObject);
					breakBits.RemoveAt(num);
				}
			}
		}
	}
}
