using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using UnityEngine.Rendering;

public class ValuableCubeOfKnowledge : MonoBehaviour
{
	public enum State
	{
		Charging = 0,
		ResetFlicker = 1,
		Finalizing = 2,
		Awakened = 3
	}

	private enum GrowthState
	{
		Idle = 0,
		Growing = 1,
		Settling = 2,
		Confirming = 3,
		Complete = 4
	}

	private class GlyphRay
	{
		public Transform transform;

		public MeshRenderer renderer;

		public Material material;

		public KnowledgeGlyphSide side;

		public Vector3 direction;

		public Vector3 surfacePosition;

		public Vector2 size;

		public float clearLength;

		public float targetLength;

		public float length;

		public float lengthVelocity;
	}

	private enum TalkState
	{
		Waiting = 0,
		Speaking = 1
	}

	private class ItemZap
	{
		public LineBetweenTwoPoints beam;

		public PhysGrabObject target;

		public Vector3 position;

		public float timer;

		public float duration;

		public float seed;

		public int startFrame;
	}

	public Shader cubeShader;

	public Shader glyphRayShader;

	public Texture2D[] glyphTextures;

	public Material sparkParticlesMaterial;

	[ColorUsage(true, true)]
	public Color chargingColor = new Color(0.04f, 4f, 0.24f, 1f);

	[ColorUsage(true, true)]
	public Color activatedColor = new Color(6f, 1.6f, 0.08f, 1f);

	[ColorUsage(true, true)]
	public Color awakenedColor = new Color(10f, 2.4f, 0.08f, 1f);

	public float inactiveEmissionStrength = 0.45f;

	public float activatedEmissionStrength = 4f;

	public float awakenedEmissionStrength = 8f;

	public float glowPulseSpeed = 4f;

	public int glyphRayLayers = 8;

	public float glyphRayGap = 0.002f;

	public float activatedGlyphRayLength = 1.4f;

	[Range(0f, 1f)]
	public float activatedGlyphRayLengthMultiplier = 0.32f;

	public float awakenedGlyphRayLength = 2.5f;

	public float glyphRaySpread = 0.16f;

	[Range(0f, 1f)]
	public float activatedGlyphRaySubtleMultiplier = 0.35f;

	[ColorUsage(true, true)]
	public Color chargingGlyphRayColor = new Color(0.03f, 1f, 0.08f, 1f);

	public float activatedGlyphRayIntensity = 1.8f;

	public float awakenedGlyphRayIntensity = 3.2f;

	[Range(0f, 1f)]
	public float awakenedRestGlyphRayLengthMultiplier = 0.22f;

	public float awakenedRestGlyphRayIntensity = 0.52f;

	public float activationLiftDuration = 2f;

	public float activationProtectionTime = 3f;

	public float awakenedProtectionTime = 6f;

	public float activationLiftDistance = 2.5f;

	public float activationPositionStrength = 18f;

	public float activationPositionDamping = 7f;

	public float activationRotationStrength = 22f;

	public float activationRotationDamping = 6f;

	public float activationLateralStrengthMultiplier = 1.6f;

	public float resetDistance = 15f;

	public float resetDistanceCheckTime = 0.25f;

	public float resetFlickerTime = 1.4f;

	public int awakenedValue = 250000;

	public float floatHeight = 6f;

	public float floatStrength = 16f;

	public float floatDamping = 5f;

	public float floatTorque = 0.7f;

	public float awakenedMoveTime = 3.5f;

	public float finalSpinTime = 5f;

	public float finalPlatformBreakEndLeadTime = 0.5f;

	public float awakenedSpinSpeed = 14f;

	public float awakenedSpinStrength = 8f;

	public float awakenedSizeMultiplier = 1.5f;

	public float growthSmoothTime = 0.12f;

	public float growthSafetyDelay = 1f;

	public float growthCorrectionTime = 0.35f;

	public float awakenedLightRange = 7f;

	public float awakenedRestLightIntensity = 2.4f;

	public float finalBuildLightRange = 16f;

	public float finalBuildLightIntensity = 2f;

	public float finalLightIntensityMultiplier = 2f;

	public float finalFlashLightRange = 30f;

	public float finalFlashIntensity = 10f;

	public int awakenedParticleRate = 12;

	public int awakenedParticleLimit = 28;

	public int finalBurstParticleCount = 24;

	public float finalFlashTime = 0.5f;

	public float finalShakeStrength = 8f;

	public float finalImpactStrength = 12f;

	public float buildupShakeStartStrength = 0.15f;

	public float buildupShakeEndStrength = 3.5f;

	public float finalShakeDistanceMin = 5f;

	public float finalShakeDistanceMax = 24f;

	public float awakenedMassMultiplier = 2.5f;

	public float activationEndFlashTime = 0.22f;

	[Range(0f, 1f)]
	public float activationEndFlashStrength = 0.65f;

	public float activationEndImpactStrength = 1.5f;

	public Sound activationSound = new Sound();

	public Sound activationLayerSound = new Sound();

	public Sound activationLayer2Sound = new Sound();

	public Sound activationLayer3Sound = new Sound();

	public Sound activationLayer4Sound = new Sound();

	public Sound activationDoneSound = new Sound();

	public Sound platformBreakSound = new Sound();

	public Sound activationLiftLoop = new Sound();

	public Sound finalBuildUpLoop = new Sound();

	public Sound finalFlashSound = new Sound();

	public Sound talkLoop = new Sound();

	public Vector2 talkQuietTime = new Vector2(30f, 180f);

	public Vector2 talkActiveTime = new Vector2(5f, 30f);

	public float talkFadeTime = 2.5f;

	public float talkTorque = 1.8f;

	private TalkState talkState;

	private System.Random talkRandom;

	private double talkNextTime;

	private double talkStartTime;

	private float talkDuration;

	private float talkNoiseSeed;

	private float talkEnvelope;

	private float talkGain;

	private float talkBass;

	private float talkMid;

	private float talkHigh;

	private float talkPitch = 1f;

	private readonly float[] talkSpectrum = new float[256];

	private readonly float[] talkSamples = new float[128];

	private PhotonView photonView;

	private ValuableObject valuableObject;

	private PhysGrabObject physGrabObject;

	private PhysGrabObjectImpactDetector impactDetector;

	private Rigidbody rb;

	private MeshRenderer cubeRenderer;

	private Material cubeMaterial;

	private Light awakenedLight;

	private ParticleSystem awakenedParticles;

	private ParticleSystem.Particle[] awakenedParticleBuffer;

	private Mesh glyphRayMesh;

	private static readonly List<ValuableCubeOfKnowledge> instances = new List<ValuableCubeOfKnowledge>();

	private readonly KnowledgePlatform[] boundPlatforms = new KnowledgePlatform[6];

	private readonly Vector3[] boundPlatformPositions = new Vector3[6];

	private readonly double[] sideActivationTimes = new double[6];

	private double resetEndTime;

	private double protectionEndTime;

	private readonly List<GlyphRay> glyphRays = new List<GlyphRay>();

	private int glyphRayCheckIndex;

	private readonly List<ParticleSystem> burstParticles = new List<ParticleSystem>();

	private const int ParticleLimit = 60;

	private const int VortexParticleLimit = 28;

	private State currentState;

	private bool stateStart = true;

	private int activatedSideMask;

	private float activationVisualTimer;

	private float activationDoneTimer;

	private float activationEndFlashTimer;

	private float activationPitch = 1f;

	private float finalSequenceTimer;

	private float finalFlashTimer;

	private KnowledgeGlyphSide recentActivatedSide;

	private int pendingAwakenedValue;

	private float targetFloatHeight;

	private Vector3 awakenedStartPosition;

	private Vector3 awakenedCenterPosition;

	private float glowPulse;

	private float destroyedTimer;

	private float platformBindTimer;

	private float platformAlignmentTimer;

	private float resetDistanceCheckTimer;

	private float resetTimer;

	private float platformAlignmentStartHeight;

	private Vector3 platformAlignmentPosition;

	private Vector3 platformAlignmentUp;

	private Quaternion platformAlignmentRotation;

	private Vector3 platformAlignmentVisualCenterLocal;

	private Vector3 previousAwakenedParticleCenter;

	private bool awakenedParticleCenterInitialized;

	public LineBetweenTwoPoints itemRejectBeamPrefab;

	public ParticleSystem itemRejectSparks;

	public ParticleSystem itemRejectImpact;

	public ParticleSystem itemRejectLightning;

	public ParticleSystem itemRejectFlash;

	public Sound itemRejectSound = new Sound();

	public float itemRejectSpeed = 10f;

	public float itemRejectUpSpeed = 5f;

	public float itemRejectZapTime = 0.3f;

	private Collider[] itemRejectColliders;

	private readonly List<PhysGrabObject> rejectedItems = new List<PhysGrabObject>();

	private readonly List<ItemZap> itemZapBeams = new List<ItemZap>();

	private float itemRejectGlowTimer;

	private float itemRejectGlow;

	private GrowthState growthState;

	private Vector3 growthStartScale;

	private Vector3 growthEndScale;

	private Vector3 growthVelocity;

	private Vector3 growthCorrectionStartScale;

	private double growthStartTime;

	private double growthSafetyTime;

	private float growthDuration;

	private float growthCorrectionTimer;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instances.Clear();
	}

	private void Awake()
	{
		photonView = GetComponent<PhotonView>();
		valuableObject = GetComponent<ValuableObject>();
		physGrabObject = GetComponent<PhysGrabObject>();
		impactDetector = GetComponent<PhysGrabObjectImpactDetector>();
		rb = GetComponent<Rigidbody>();
		cubeRenderer = GetComponentInChildren<MeshRenderer>();
		itemRejectColliders = GetComponentsInChildren<Collider>();
		CubeMaterialSetup();
		GlyphRaysSetup();
		if ((bool)impactDetector)
		{
			impactDetector.onDestroy.AddListener(Destroyed);
		}
	}

	private void OnEnable()
	{
		if (!instances.Contains(this))
		{
			instances.Add(this);
		}
	}

	private void Update()
	{
		if (destroyedTimer > 0f || ((bool)physGrabObject && physGrabObject.dead))
		{
			AudioCleanup();
			return;
		}
		ItemZapTick();
		StateMachine();
		ProtectionTick();
		ActivationHoldLogic();
		GrowthLogic();
		PlatformBindingsTick();
		DistanceResetLogic();
		activationEndFlashTimer = ((currentState == State.Charging) ? Mathf.Max(0f, activationEndFlashTimer - Time.deltaTime) : 0f);
		TalkLogic();
		GlowLogic();
		FinalBuildShakeLogic();
		AudioLogic();
	}

	private void FixedUpdate()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)rb && (bool)physGrabObject && !physGrabObject.dead && !(destroyedTimer > 0f))
		{
			ItemRejectPhysics();
			TalkPhysics();
			if (currentState == State.Finalizing)
			{
				AwakenedFloatFixedUpdate();
			}
			else
			{
				PlatformAlignmentFixedUpdate();
			}
		}
	}

	private void OnDisable()
	{
		instances.Remove(this);
		ItemZapCleanup();
		rejectedItems.Clear();
		AudioCleanup();
	}

	private void OnDestroy()
	{
		instances.Remove(this);
		if ((bool)impactDetector)
		{
			impactDetector.onDestroy.RemoveListener(Destroyed);
		}
		Destroyed();
		foreach (GlyphRay glyphRay in glyphRays)
		{
			if ((bool)glyphRay.material)
			{
				UnityEngine.Object.Destroy(glyphRay.material);
			}
		}
		if ((bool)cubeMaterial)
		{
			UnityEngine.Object.Destroy(cubeMaterial);
		}
		if ((bool)glyphRayMesh)
		{
			UnityEngine.Object.Destroy(glyphRayMesh);
		}
		AudioCleanup();
	}

	private void StateMachine()
	{
		switch (currentState)
		{
		case State.Charging:
			StateCharging();
			break;
		case State.ResetFlicker:
			StateResetFlicker();
			break;
		case State.Finalizing:
			StateFinalizing();
			break;
		case State.Awakened:
			StateAwakened();
			break;
		}
	}

	private void StateCharging()
	{
		if (stateStart)
		{
			stateStart = false;
		}
	}

	private void StateFinalizing()
	{
		if (stateStart)
		{
			stateStart = false;
			finalSequenceTimer = 0f;
			activationVisualTimer = 0f;
			platformAlignmentTimer = 0f;
			awakenedStartPosition = (rb ? rb.position : base.transform.position);
			awakenedCenterPosition = Vector3.zero;
			int num = 0;
			for (int i = 0; i < boundPlatformPositions.Length; i++)
			{
				awakenedCenterPosition += boundPlatformPositions[i];
				num++;
			}
			if (num > 0)
			{
				awakenedCenterPosition /= (float)num;
			}
			else
			{
				awakenedCenterPosition = awakenedStartPosition;
			}
			targetFloatHeight = awakenedCenterPosition.y + floatHeight;
			AwakenedVisualSetup();
			for (int j = 0; j < boundPlatforms.Length; j++)
			{
				if ((bool)boundPlatforms[j])
				{
					boundPlatforms[j].BreakBegin(this, PlatformBreakDelayGet(j));
				}
			}
		}
		finalSequenceTimer = Mathf.Max(0f, (float)(GrowthTimeGet() - growthStartTime));
		float num2 = awakenedMoveTime + finalSpinTime;
		if (!(finalSequenceTimer < num2) && SemiFunc.IsMasterClientOrSingleplayer())
		{
			FinalBurst();
		}
	}

	private void StateAwakened()
	{
		if (stateStart)
		{
			stateStart = false;
			TalkScheduleBegin();
		}
	}

	private void StateResetFlicker()
	{
		if (stateStart)
		{
			stateStart = false;
			resetTimer = Mathf.Max(0f, (float)(resetEndTime - GrowthTimeGet()));
			platformAlignmentTimer = 0f;
			activationVisualTimer = 0f;
			for (int i = 0; i < boundPlatforms.Length; i++)
			{
				if ((bool)boundPlatforms[i])
				{
					boundPlatforms[i].ResetBegin(this, resetTimer);
				}
			}
		}
		resetTimer = Mathf.Max(0f, (float)(resetEndTime - GrowthTimeGet()));
		if (!(resetTimer > 0f))
		{
			activatedSideMask = 0;
			for (int j = 0; j < boundPlatforms.Length; j++)
			{
				boundPlatforms[j] = null;
				boundPlatformPositions[j] = Vector3.zero;
			}
			StateSet(State.Charging);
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

	public bool SideActivate(KnowledgeGlyphSide _side, KnowledgePlatform _platform)
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return false;
		}
		if (!_platform || !valuableObject || !valuableObject.dollarValueSet)
		{
			return false;
		}
		if (!CanConnectGet(_side))
		{
			return false;
		}
		Vector3 vector = _platform.AlignmentPositionGet();
		if (SemiFunc.IsMultiplayer())
		{
			if (!photonView || photonView.ViewID == 0)
			{
				return false;
			}
			photonView.RPC("SideActivateRPC", RpcTarget.AllBuffered, (int)_side, vector, _platform.transform.rotation, GrowthTimeGet());
		}
		else
		{
			SideActivateApply(_side, vector, _platform.transform.rotation, GrowthTimeGet());
		}
		return true;
	}

	[PunRPC]
	private void SideActivateRPC(int _side, Vector3 _platformPosition, Quaternion _platformRotation, double _startTime, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && _side >= 0 && _side < 6)
		{
			SideActivateApply((KnowledgeGlyphSide)_side, _platformPosition, _platformRotation, _startTime);
		}
	}

	private void SideActivateApply(KnowledgeGlyphSide _side, Vector3 _platformPosition, Quaternion _platformRotation, double _startTime)
	{
		if (currentState == State.ResetFlicker)
		{
			StateResetFlicker();
		}
		if (currentState != State.Charging || SideActivatedGet(_side))
		{
			return;
		}
		activatedSideMask |= 1 << (int)_side;
		recentActivatedSide = _side;
		sideActivationTimes[(int)_side] = _startTime;
		float num = Mathf.Max(0f, (float)(GrowthTimeGet() - _startTime));
		activationVisualTimer = Mathf.Max(0f, activationLiftDuration - num);
		protectionEndTime = _startTime + (double)activationLiftDuration + 0.20000000298023224 + (double)activationProtectionTime;
		boundPlatformPositions[(int)_side] = _platformPosition;
		PlatformBind((int)_side);
		if (activationVisualTimer > 0f)
		{
			physGrabObject.OverrideGrabDisable(0.2f);
			ActivationGrabsRelease();
			PlatformAlignmentBegin(_side, _platformPosition, _platformRotation);
		}
		if (num < activationLiftDuration + 0.2f)
		{
			ActivationSoundPlay(_platformPosition);
			activationDoneTimer = Mathf.Max(0f, activationDoneTimer - num);
		}
		if (activatedSideMask == 63 && SemiFunc.IsMasterClientOrSingleplayer())
		{
			int num2 = awakenedValue;
			Vector3 localScale = base.transform.localScale;
			Vector3 vector = localScale * awakenedSizeMultiplier;
			double num3 = GrowthTimeGet();
			float num4 = Mathf.Max(0.01f, awakenedMoveTime + finalSpinTime);
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("AwakenRPC", RpcTarget.AllBuffered, num2, localScale, vector, num3, num4);
			}
			else
			{
				AwakenApply(num2, localScale, vector, num3, num4);
			}
		}
	}

	[PunRPC]
	private void AwakenRPC(int _value, Vector3 _startScale, Vector3 _endScale, double _startTime, float _duration, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			AwakenApply(_value, _startScale, _endScale, _startTime, _duration);
		}
	}

	private void AwakenApply(int _value, Vector3 _startScale, Vector3 _endScale, double _startTime, float _duration)
	{
		if (currentState != State.Finalizing && currentState != State.Awakened)
		{
			pendingAwakenedValue = _value;
			GrowthBeginApply(_startScale, _endScale, _startTime, _duration);
			StateSet(State.Finalizing);
			StateFinalizing();
		}
	}

	private void FinalBurst()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && currentState == State.Finalizing && (bool)valuableObject && (bool)physGrabObject && !physGrabObject.dead)
		{
			int num = pendingAwakenedValue;
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("FinalBurstRPC", RpcTarget.OthersBuffered, num, growthEndScale);
				FinalBurstApply(num, growthEndScale);
			}
			else
			{
				FinalBurstApply(num, growthEndScale);
			}
		}
	}

	[PunRPC]
	private void FinalBurstRPC(int _value, Vector3 _endScale, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			FinalBurstApply(_value, _endScale);
		}
	}

	private void FinalBurstApply(int _value, Vector3 _endScale)
	{
		if (currentState == State.Finalizing && (bool)valuableObject && (bool)physGrabObject && !physGrabObject.dead)
		{
			int num = Mathf.Max(0, _value - Mathf.RoundToInt(valuableObject.dollarValueOriginal));
			valuableObject.dollarValueOriginal = _value;
			valuableObject.dollarValueCurrent = _value;
			valuableObject.dollarValueSet = true;
			if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)RoundDirector.instance)
			{
				RoundDirector.instance.haulGoalMax += num;
			}
			if ((bool)WorldSpaceUIParent.instance)
			{
				WorldSpaceUIParent.instance.ValueLostCreate(cubeRenderer ? cubeRenderer.bounds.center : base.transform.position, _value, WorldSpaceUIValueLost.Style.ValueSet, 5f);
			}
			GrowthEndApply(_endScale);
			protectionEndTime = GrowthTimeGet() + (double)awakenedProtectionTime;
			ProtectionTick();
			finalFlashTimer = finalFlashTime;
			FinalBurstCreate();
			AwakenedMassApply();
			Vector3 position = (cubeRenderer ? cubeRenderer.bounds.center : base.transform.position);
			FinalFlashShake(position);
			SoundPitchPlay(activationLiftLoop, position, activationPitch);
			if (finalFlashSound != null && finalFlashSound.Sounds != null && finalFlashSound.Sounds.Length != 0)
			{
				finalFlashSound.Play(position);
			}
			StateSet(State.Awakened);
			ItemRejectExisting();
		}
	}

	public bool SideActivatedGet(KnowledgeGlyphSide _side)
	{
		return (activatedSideMask & (1 << (int)_side)) != 0;
	}

	private void PlatformBindingsTick()
	{
		if (currentState != State.Charging && currentState != State.Finalizing && currentState != State.Awakened)
		{
			return;
		}
		platformBindTimer -= Time.deltaTime;
		if (platformBindTimer > 0f)
		{
			return;
		}
		platformBindTimer = 0.25f;
		for (int i = 0; i < boundPlatforms.Length; i++)
		{
			if (!boundPlatforms[i] && SideActivatedGet((KnowledgeGlyphSide)i))
			{
				PlatformBind(i);
			}
		}
	}

	private void PlatformBind(int _side)
	{
		if (_side < 0 || _side >= boundPlatforms.Length || (bool)boundPlatforms[_side])
		{
			return;
		}
		KnowledgePlatform knowledgePlatform = KnowledgePlatform.ClosestGet((KnowledgeGlyphSide)_side, boundPlatformPositions[_side]);
		if ((bool)knowledgePlatform)
		{
			boundPlatforms[_side] = knowledgePlatform;
			float visualTime = Mathf.Max(0f, activationLiftDuration - (float)(GrowthTimeGet() - sideActivationTimes[_side]));
			knowledgePlatform.ActivationApply(this, visualTime);
			if (currentState == State.Finalizing)
			{
				knowledgePlatform.BreakBegin(this, PlatformBreakDelayGet(_side));
			}
			if (currentState == State.Awakened)
			{
				knowledgePlatform.BreakBegin(this);
			}
		}
	}

	public static bool AnyCanConnectGet(KnowledgeGlyphSide _side)
	{
		foreach (ValuableCubeOfKnowledge instance in instances)
		{
			if ((bool)instance && instance.CanConnectGet(_side))
			{
				return true;
			}
		}
		return false;
	}

	public bool CanConnectGet(KnowledgeGlyphSide _side)
	{
		if (base.isActiveAndEnabled && destroyedTimer <= 0f && currentState == State.Charging && activationDoneTimer <= 0f && !SideActivatedGet(_side) && (bool)valuableObject && valuableObject.dollarValueSet && (bool)physGrabObject)
		{
			return !physGrabObject.dead;
		}
		return false;
	}

	public void ConnectionImpactApply(Vector3 _impulse)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)rb)
		{
			rb.AddForce(_impulse, ForceMode.Impulse);
		}
	}

	private void DistanceResetLogic()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || currentState != State.Charging || activatedSideMask == 0 || activatedSideMask == 63)
		{
			return;
		}
		resetDistanceCheckTimer -= Time.deltaTime;
		if (resetDistanceCheckTimer > 0f)
		{
			return;
		}
		resetDistanceCheckTimer = resetDistanceCheckTime;
		if (!KnowledgePlatform.AnyWithinDistanceGet(base.transform.position, resetDistance))
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("DormantResetRPC", RpcTarget.AllBuffered, GrowthTimeGet());
			}
			else
			{
				DormantResetApply(GrowthTimeGet());
			}
		}
	}

	[PunRPC]
	private void DormantResetRPC(double _startTime, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			DormantResetApply(_startTime);
		}
	}

	private void DormantResetApply(double _startTime)
	{
		if (currentState == State.Charging && activatedSideMask != 0 && activatedSideMask != 63)
		{
			resetEndTime = _startTime + (double)resetFlickerTime;
			activationDoneTimer = 0f;
			StateSet(State.ResetFlicker);
			StateResetFlicker();
		}
	}

	public Vector3 SideWorldNormalGet(KnowledgeGlyphSide _side)
	{
		Vector3 direction = KnowledgeGlyphSideUtility.LocalDirectionGet(_side);
		if (!cubeRenderer)
		{
			return base.transform.TransformDirection(direction).normalized;
		}
		return cubeRenderer.transform.TransformDirection(direction).normalized;
	}

	public Vector3 SideWorldPositionGet(KnowledgeGlyphSide _side)
	{
		if (!cubeRenderer)
		{
			return base.transform.position;
		}
		Vector3 vector = KnowledgeGlyphSideUtility.LocalDirectionGet(_side);
		Bounds localBounds = cubeRenderer.localBounds;
		float num = Mathf.Abs(vector.x) * localBounds.extents.x + Mathf.Abs(vector.y) * localBounds.extents.y + Mathf.Abs(vector.z) * localBounds.extents.z;
		Vector3 position = localBounds.center + vector * num;
		return cubeRenderer.transform.TransformPoint(position);
	}

	private void CubeMaterialSetup()
	{
		if (!cubeRenderer)
		{
			return;
		}
		Shader shader = (cubeShader ? cubeShader : Shader.Find("Semiwork/Cube of Knowledge Activated"));
		if (!shader)
		{
			return;
		}
		Material sharedMaterial = cubeRenderer.sharedMaterial;
		cubeMaterial = new Material(shader);
		if ((bool)sharedMaterial)
		{
			if (sharedMaterial.HasProperty("_MainTex"))
			{
				cubeMaterial.SetTexture("_MainTex", sharedMaterial.GetTexture("_MainTex"));
			}
			if (sharedMaterial.HasProperty("_EmissionMap"))
			{
				cubeMaterial.SetTexture("_EmissionMap", sharedMaterial.GetTexture("_EmissionMap"));
			}
			if (sharedMaterial.HasProperty("_Color"))
			{
				cubeMaterial.SetColor("_Color", sharedMaterial.GetColor("_Color"));
			}
			if (sharedMaterial.HasProperty("_EmissionColor"))
			{
				cubeMaterial.SetColor("_EmissionColor", sharedMaterial.GetColor("_EmissionColor"));
			}
			if (sharedMaterial.HasProperty("_Glossiness"))
			{
				cubeMaterial.SetFloat("_Glossiness", sharedMaterial.GetFloat("_Glossiness"));
			}
		}
		cubeRenderer.sharedMaterial = cubeMaterial;
	}

	private void FinalBuildShakeLogic()
	{
		if (currentState == State.Finalizing && (bool)GameDirector.instance)
		{
			float num = Mathf.Clamp01((float)(GrowthTimeGet() - growthStartTime) / Mathf.Max(0.01f, growthDuration));
			float strength = Mathf.Lerp(buildupShakeStartStrength, buildupShakeEndStrength, num * num);
			SemiFunc.CameraShakeDistance(cubeRenderer ? cubeRenderer.bounds.center : base.transform.position, strength, 0.1f, finalShakeDistanceMin, finalShakeDistanceMax);
		}
	}

	private void FinalFlashShake(Vector3 _position)
	{
		if ((bool)GameDirector.instance)
		{
			SemiFunc.CameraShakeDistance(_position, finalShakeStrength, 0.5f, finalShakeDistanceMin, finalShakeDistanceMax);
			SemiFunc.CameraShakeImpactDistance(_position, finalImpactStrength, 0.12f, finalShakeDistanceMin, finalShakeDistanceMax);
		}
	}

	private void GlowLogic()
	{
		itemRejectGlow = Mathf.SmoothStep(0f, 1f, itemRejectGlowTimer / 0.3f);
		glowPulse = (SemiFunc.Photosensitivity() ? 0.5f : (Mathf.Sin(Time.time * glowPulseSpeed) * 0.5f + 0.5f));
		if ((bool)cubeMaterial)
		{
			float w = ((currentState == State.Finalizing || currentState == State.Awakened) ? 1f : 0f);
			Vector4 value = new Vector4(SideGlowGet(KnowledgeGlyphSide.Right), SideGlowGet(KnowledgeGlyphSide.Left), SideGlowGet(KnowledgeGlyphSide.Top), SideGlowGet(KnowledgeGlyphSide.Bottom));
			Vector4 value2 = new Vector4(SideGlowGet(KnowledgeGlyphSide.Front), SideGlowGet(KnowledgeGlyphSide.Back), glowPulse, w);
			Vector4 value3 = new Vector4(SideHotGet(KnowledgeGlyphSide.Right), SideHotGet(KnowledgeGlyphSide.Left), SideHotGet(KnowledgeGlyphSide.Top), SideHotGet(KnowledgeGlyphSide.Bottom));
			Vector4 value4 = new Vector4(SideHotGet(KnowledgeGlyphSide.Front), SideHotGet(KnowledgeGlyphSide.Back), 0f, 0f);
			cubeMaterial.SetVector("_SideActivationA", value);
			cubeMaterial.SetVector("_SideActivationB", value2);
			cubeMaterial.SetVector("_SideHotA", value3);
			cubeMaterial.SetVector("_SideHotB", value4);
			cubeMaterial.SetColor("_ActiveEmissionColor", chargingColor);
			cubeMaterial.SetColor("_AwakenedEmissionColor", awakenedColor);
			cubeMaterial.SetFloat("_InactiveEmissionStrength", inactiveEmissionStrength);
			cubeMaterial.SetFloat("_ActiveEmissionStrength", activatedEmissionStrength);
			cubeMaterial.SetFloat("_AwakenedEmissionStrength", awakenedEmissionStrength * (1f + AwakenedGlowGet(talkGain) * 0.9f + AwakenedGlowGet(talkMid) * 0.7f));
		}
		if ((bool)awakenedLight)
		{
			float num = Mathf.SmoothStep(0f, 1f, finalSequenceTimer / Mathf.Max(0.01f, awakenedMoveTime + finalSpinTime));
			float num2 = (SemiFunc.Photosensitivity() ? 0f : Mathf.Clamp01(finalFlashTimer / Mathf.Max(0.01f, finalFlashTime)));
			if (num2 > 0f)
			{
				awakenedLight.range = Mathf.Lerp(awakenedLightRange, finalFlashLightRange, num2);
				awakenedLight.intensity = Mathf.Lerp(awakenedRestLightIntensity, finalFlashIntensity * finalLightIntensityMultiplier, num2);
			}
			else if (currentState == State.Finalizing)
			{
				awakenedLight.range = Mathf.Lerp(0.25f, finalBuildLightRange, num);
				awakenedLight.intensity = finalBuildLightIntensity * finalLightIntensityMultiplier * num;
			}
			else
			{
				awakenedLight.range = awakenedLightRange + AwakenedGlowGet(talkBass) * 3f;
				awakenedLight.intensity = awakenedRestLightIntensity * (Mathf.Lerp(0.92f, 1.03f, glowPulse) + AwakenedGlowGet(talkGain) * 2.5f + AwakenedGlowGet(talkBass) * 1.5f);
				awakenedLight.color = Color.Lerp(new Color(1f, 0.28f, 0.02f), new Color(1f, 0.65f, 0.16f), AwakenedGlowGet(talkHigh) * 0.65f);
			}
		}
		AwakenedParticlesLogic();
		GlyphRaysLogic();
		itemRejectGlowTimer = Mathf.Max(0f, itemRejectGlowTimer - Time.deltaTime);
	}

	private float AwakenedGlowGet(float _voice)
	{
		if (SemiFunc.Photosensitivity())
		{
			return 0f;
		}
		return Mathf.Max(_voice, itemRejectGlow);
	}

	public float ActivationEndFlashGet(KnowledgeGlyphSide _side)
	{
		if (SemiFunc.Photosensitivity())
		{
			return 0f;
		}
		if (currentState != State.Charging || recentActivatedSide != _side)
		{
			return 0f;
		}
		float num = Mathf.Clamp01(activationEndFlashTimer / Mathf.Max(0.01f, activationEndFlashTime));
		return num * num * activationEndFlashStrength;
	}

	private float SideHotGet(KnowledgeGlyphSide _side)
	{
		if (SemiFunc.Photosensitivity())
		{
			return 0f;
		}
		if (currentState != State.Charging || recentActivatedSide != _side)
		{
			return 0f;
		}
		if (activationVisualTimer > 0f)
		{
			return 1f;
		}
		return ActivationEndFlashGet(_side);
	}

	private float SideGlowGet(KnowledgeGlyphSide _side)
	{
		if (currentState == State.Finalizing || currentState == State.Awakened)
		{
			return 1f;
		}
		if (currentState == State.ResetFlicker)
		{
			float num = Mathf.Clamp01(resetTimer / Mathf.Max(0.01f, resetFlickerTime));
			float num2 = ((Mathf.PingPong(Time.time * 22f, 1f) > 0.46f) ? 1f : 0.08f);
			if (SemiFunc.Photosensitivity())
			{
				num2 = 1f;
			}
			if (!SideActivatedGet(_side))
			{
				return 0f;
			}
			return num * num2;
		}
		if (!SideActivatedGet(_side))
		{
			return 0f;
		}
		return 1f;
	}

	private void GlyphRaysSetup()
	{
		if (!cubeRenderer || glyphRayLayers <= 0 || glyphTextures == null)
		{
			return;
		}
		Shader shader = (glyphRayShader ? glyphRayShader : Shader.Find("Semiwork/Knowledge Glyph Ray"));
		if (!shader)
		{
			return;
		}
		glyphRayMesh = KnowledgeGlyphRayMeshUtility.Create(glyphRaySpread);
		Bounds localBounds = cubeRenderer.localBounds;
		for (int i = 0; i < 6; i++)
		{
			if (i < glyphTextures.Length && (bool)glyphTextures[i])
			{
				KnowledgeGlyphSide knowledgeGlyphSide = (KnowledgeGlyphSide)i;
				Vector3 vector = KnowledgeGlyphSideUtility.LocalDirectionGet(knowledgeGlyphSide);
				float num = Mathf.Abs(vector.x) * localBounds.extents.x + Mathf.Abs(vector.y) * localBounds.extents.y + Mathf.Abs(vector.z) * localBounds.extents.z;
				Vector3 surfacePosition = localBounds.center + vector * num;
				Vector2 vector2 = GlyphRaySizeGet(vector, localBounds.size) * 0.9f;
				Rect rect = KnowledgeGlyphSideUtility.GlyphUvRectGet(knowledgeGlyphSide);
				Vector2 size = Vector2.Scale(vector2, rect.size);
				Vector2 vector3 = rect.center - Vector2.one * 0.5f;
				Vector3 upwards = GlyphRayUpGet(knowledgeGlyphSide);
				Quaternion quaternion = Quaternion.LookRotation(vector, upwards);
				surfacePosition += quaternion * new Vector3(vector3.x * vector2.x, vector3.y * vector2.y, 0f);
				GameObject gameObject = new GameObject($"Glyph Ray {knowledgeGlyphSide}");
				gameObject.transform.SetParent(cubeRenderer.transform, worldPositionStays: false);
				gameObject.transform.localRotation = quaternion;
				gameObject.AddComponent<MeshFilter>().sharedMesh = glyphRayMesh;
				MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
				Material material = new Material(shader);
				material.SetTexture("_MainTex", glyphTextures[i]);
				material.SetColor("_Color", chargingGlyphRayColor);
				material.SetFloat("_Fade", 1f);
				material.SetFloat("_Spread", glyphRaySpread);
				meshRenderer.sharedMaterial = material;
				meshRenderer.enabled = false;
				meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
				meshRenderer.receiveShadows = false;
				material.SetTextureScale("_MainTex", rect.size);
				material.SetTextureOffset("_MainTex", rect.position);
				meshRenderer.lightProbeUsage = LightProbeUsage.Off;
				meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
				glyphRays.Add(new GlyphRay
				{
					transform = gameObject.transform,
					renderer = meshRenderer,
					material = material,
					side = knowledgeGlyphSide,
					direction = vector,
					surfacePosition = surfacePosition,
					size = size
				});
			}
		}
	}

	private void GlyphRaysLogic()
	{
		GlyphRayObstructionTick();
		float num = activatedGlyphRayIntensity * activatedGlyphRaySubtleMultiplier;
		float num2 = Mathf.Max(1f, activatedColor.maxColorComponent);
		Color color = activatedColor / num2;
		color.a = 1f;
		float num3 = ((currentState == State.Finalizing) ? Mathf.SmoothStep(0f, 1f, finalSequenceTimer / Mathf.Max(0.01f, awakenedMoveTime + finalSpinTime)) : 0f);
		float num4 = ((currentState == State.Awakened) ? 1f : 0f);
		foreach (GlyphRay glyphRay in glyphRays)
		{
			if (!glyphRay.transform || !glyphRay.renderer || !glyphRay.material)
			{
				continue;
			}
			float num5 = SideGlowGet(glyphRay.side);
			if (glyphRay.renderer.enabled != num5 > 0f)
			{
				glyphRay.renderer.enabled = num5 > 0f;
			}
			if (num5 <= 0f)
			{
				continue;
			}
			float t = SideHotGet(glyphRay.side);
			float t2 = Mathf.Max(t, Mathf.Max(num3, num4));
			float num6 = activatedGlyphRayLength * activatedGlyphRayLengthMultiplier;
			float num7 = num;
			num6 = Mathf.Lerp(num6, activatedGlyphRayLength, t);
			if (num3 > 0f)
			{
				num6 = Mathf.Lerp(num6, awakenedGlyphRayLength, num3);
			}
			if (num4 > 0f)
			{
				num6 = awakenedGlyphRayLength * awakenedRestGlyphRayLengthMultiplier;
			}
			num7 = Mathf.Lerp(num7, activatedGlyphRayIntensity, t);
			if (num3 > 0f)
			{
				num7 = Mathf.Lerp(num7, awakenedGlyphRayIntensity, num3);
			}
			if (num4 > 0f)
			{
				int num8 = (int)glyphRay.side % 3;
				float voice = talkBass;
				if (num8 == 1)
				{
					voice = talkMid;
				}
				if (num8 == 2)
				{
					voice = talkHigh;
				}
				voice = AwakenedGlowGet(voice);
				num6 += awakenedGlyphRayLength * (voice * 0.45f + AwakenedGlowGet(talkGain) * 0.12f);
				num7 = awakenedRestGlyphRayIntensity + voice * 2.2f + AwakenedGlowGet(talkGain) * 0.6f;
			}
			num7 *= Mathf.Lerp(0.92f, 1.04f, glowPulse);
			float target = Mathf.Min(num6, glyphRay.targetLength);
			glyphRay.length = Mathf.SmoothDamp(glyphRay.length, target, ref glyphRay.lengthVelocity, 0.6f, float.PositiveInfinity, Time.deltaTime);
			if (glyphRay.length > glyphRay.clearLength)
			{
				glyphRay.length = glyphRay.clearLength;
				glyphRay.lengthVelocity = Mathf.Min(0f, glyphRay.lengthVelocity);
			}
			glyphRay.transform.localPosition = glyphRay.surfacePosition + glyphRay.direction * glyphRayGap;
			glyphRay.transform.localScale = new Vector3(glyphRay.size.x, glyphRay.size.y, glyphRay.length);
			glyphRay.material.SetFloat("_Intensity", num7 * num5);
			glyphRay.material.SetColor("_Color", Color.Lerp(chargingGlyphRayColor, color, t2));
		}
	}

	private void GlyphRayObstructionTick()
	{
		if (glyphRays.Count == 0 || !SemiFunc.PerSecond(30f, this))
		{
			return;
		}
		for (int i = 0; i < glyphRays.Count; i++)
		{
			GlyphRay glyphRay = glyphRays[glyphRayCheckIndex];
			glyphRayCheckIndex = (glyphRayCheckIndex + 1) % glyphRays.Count;
			if ((bool)glyphRay.transform && !(SideGlowGet(glyphRay.side) <= 0f))
			{
				GlyphRayObstructionCheck(glyphRay);
				break;
			}
		}
	}

	private void GlyphRayObstructionCheck(GlyphRay _ray)
	{
		Transform obj = cubeRenderer.transform;
		Vector3 vector = obj.TransformVector(_ray.direction);
		float num = Mathf.Max(0.01f, vector.magnitude);
		vector /= num;
		Vector3 vector2 = obj.TransformPoint(_ray.surfacePosition + _ray.direction * glyphRayGap);
		float num2 = Mathf.Max(activatedGlyphRayLength, awakenedGlyphRayLength * Mathf.Max(1f, awakenedRestGlyphRayLengthMultiplier + 0.57f));
		float num3 = Mathf.Abs(Vector3.Dot(obj.TransformVector(_ray.surfacePosition - cubeRenderer.localBounds.center), vector)) + 0.02f;
		vector2 -= vector * num3;
		float maxDistance = Mathf.Max(0f, num2) * num + num3 + 0.08f;
		float num4 = 0.5f * (1f + Mathf.Max(0f, glyphRaySpread));
		Vector3 vector3 = obj.TransformVector(_ray.transform.localRotation * Vector3.right) * (_ray.size.x * num4);
		Vector3 vector4 = obj.TransformVector(_ray.transform.localRotation * Vector3.up) * (_ray.size.y * num4);
		_ray.clearLength = num2 + 0.08f / num;
		for (int i = 0; i < 5; i++)
		{
			Vector3 vector5 = Vector3.zero;
			if (i > 0)
			{
				vector5 = vector3 * (((i & 1) == 0) ? (-1f) : 1f) + vector4 * ((i < 3) ? (-1f) : 1f);
			}
			if (Physics.Raycast(vector2 + vector5, vector, out var hitInfo, maxDistance, 1, QueryTriggerInteraction.Ignore))
			{
				_ray.clearLength = Mathf.Min(_ray.clearLength, Mathf.Max(0f, (hitInfo.distance - num3) / num));
			}
		}
		_ray.targetLength = Mathf.Max(0f, _ray.clearLength - 0.08f / num);
	}

	private Vector2 GlyphRaySizeGet(Vector3 _direction, Vector3 _size)
	{
		if (Mathf.Abs(_direction.x) > 0.5f)
		{
			return new Vector2(_size.z, _size.y);
		}
		if (Mathf.Abs(_direction.y) > 0.5f)
		{
			return new Vector2(_size.x, _size.z);
		}
		return new Vector2(_size.x, _size.y);
	}

	private Vector3 GlyphRayUpGet(KnowledgeGlyphSide _side)
	{
		return _side switch
		{
			KnowledgeGlyphSide.Top => Vector3.back, 
			KnowledgeGlyphSide.Bottom => Vector3.forward, 
			_ => Vector3.up, 
		};
	}

	private void AwakenedVisualSetup()
	{
		if ((bool)awakenedLight)
		{
			return;
		}
		GameObject gameObject = new GameObject("Knowledge Glow");
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		gameObject.transform.position = (cubeRenderer ? cubeRenderer.bounds.center : base.transform.position);
		awakenedLight = gameObject.AddComponent<Light>();
		awakenedLight.type = LightType.Point;
		awakenedLight.color = new Color(1f, 0.28f, 0.02f);
		awakenedLight.range = 0.25f;
		awakenedLight.intensity = 0f;
		awakenedLight.shadows = LightShadows.None;
		awakenedParticles = gameObject.AddComponent<ParticleSystem>();
		awakenedParticles.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		ParticleSystemRenderer component = awakenedParticles.GetComponent<ParticleSystemRenderer>();
		if ((bool)component)
		{
			if ((bool)sparkParticlesMaterial)
			{
				component.sharedMaterial = sparkParticlesMaterial;
			}
			if ((bool)sparkParticlesMaterial)
			{
				component.trailMaterial = sparkParticlesMaterial;
			}
			component.renderMode = ParticleSystemRenderMode.Billboard;
		}
		ParticleSystem.MainModule main = awakenedParticles.main;
		main.loop = true;
		main.playOnAwake = false;
		main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
		main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.1f);
		main.startSize = new ParticleSystem.MinMaxCurve(0.0225f, 0.07f);
		main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.18f, 0.01f), new Color(1f, 0.75f, 0.08f));
		main.maxParticles = Mathf.Clamp(awakenedParticleLimit, 1, 28);
		main.simulationSpace = ParticleSystemSimulationSpace.World;
		ParticleSystem.EmissionModule emission = awakenedParticles.emission;
		emission.rateOverTime = awakenedParticleRate;
		ParticleSystem.ShapeModule shape = awakenedParticles.shape;
		shape.shapeType = ParticleSystemShapeType.Sphere;
		shape.radius = 1.5f;
		shape.radiusThickness = 0.35f;
		ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = awakenedParticles.velocityOverLifetime;
		velocityOverLifetime.enabled = true;
		velocityOverLifetime.space = ParticleSystemSimulationSpace.World;
		velocityOverLifetime.orbitalX = new ParticleSystem.MinMaxCurve(0.3f);
		velocityOverLifetime.orbitalY = new ParticleSystem.MinMaxCurve(1.2f);
		velocityOverLifetime.radial = new ParticleSystem.MinMaxCurve(-0.18f);
		ParticleSystem.NoiseModule noise = awakenedParticles.noise;
		noise.enabled = true;
		noise.strength = 0.35f;
		noise.frequency = 0.6f;
		noise.scrollSpeed = 0.2f;
		ParticleSystem.CollisionModule collision = awakenedParticles.collision;
		collision.enabled = true;
		collision.type = ParticleSystemCollisionType.World;
		collision.mode = ParticleSystemCollisionMode.Collision3D;
		collision.quality = ParticleSystemCollisionQuality.Low;
		collision.collidesWith = 1;
		collision.bounce = new ParticleSystem.MinMaxCurve(0.35f);
		collision.dampen = new ParticleSystem.MinMaxCurve(0.12f);
		collision.lifetimeLoss = new ParticleSystem.MinMaxCurve(0f);
		collision.radiusScale = 0.25f;
		collision.maxCollisionShapes = 12;
		collision.enableDynamicColliders = false;
		ParticleSizeEndZeroApply(awakenedParticles);
		ParticleTrailsApply(awakenedParticles, _final: false);
		awakenedParticleBuffer = new ParticleSystem.Particle[main.maxParticles];
		previousAwakenedParticleCenter = awakenedParticles.transform.position;
		awakenedParticleCenterInitialized = true;
		awakenedParticles.Play();
	}

	private void AwakenedParticlesLogic()
	{
		if ((bool)awakenedParticles)
		{
			AwakenedParticlesFollowLogic();
			float t = ((currentState == State.Finalizing) ? Mathf.Clamp01(finalSequenceTimer / Mathf.Max(0.01f, awakenedMoveTime + finalSpinTime)) : 0f);
			ParticleSystem.EmissionModule emission = awakenedParticles.emission;
			int num = Mathf.Clamp(awakenedParticleRate, 1, 12);
			emission.rateOverTime = ((currentState == State.Finalizing) ? Mathf.Lerp((float)num * 0.75f, (float)num * 1.6f, t) : ((float)num * (0.5f + AwakenedGlowGet(talkHigh) * 1.5f + AwakenedGlowGet(talkGain) * 0.5f)));
			t = Mathf.Max(t, AwakenedGlowGet(talkMid) * 0.5f + AwakenedGlowGet(talkGain) * 0.25f);
			ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = awakenedParticles.velocityOverLifetime;
			velocityOverLifetime.orbitalX = new ParticleSystem.MinMaxCurve(Mathf.Lerp(0.3f, 1.15f, t));
			velocityOverLifetime.orbitalY = new ParticleSystem.MinMaxCurve(Mathf.Lerp(1.2f, 6f, t * t));
			velocityOverLifetime.orbitalZ = new ParticleSystem.MinMaxCurve(Mathf.Lerp(0.18f, 0.9f, t));
			velocityOverLifetime.radial = new ParticleSystem.MinMaxCurve(Mathf.Lerp(-0.18f, -0.9f, t));
			ParticleSystem.NoiseModule noise = awakenedParticles.noise;
			noise.strength = Mathf.Lerp(0.55f, 2f, t);
			noise.frequency = Mathf.Lerp(0.7f, 2f, t);
			noise.scrollSpeed = Mathf.Lerp(0.4f, 3f, t);
		}
	}

	private void AwakenedParticlesFollowLogic()
	{
		Vector3 position = awakenedParticles.transform.position;
		if (!awakenedParticleCenterInitialized)
		{
			previousAwakenedParticleCenter = position;
			awakenedParticleCenterInitialized = true;
			return;
		}
		Vector3 vector = position - previousAwakenedParticleCenter;
		previousAwakenedParticleCenter = position;
		if (!(vector.sqrMagnitude <= 1E-07f) && awakenedParticleBuffer != null)
		{
			int particles = awakenedParticles.GetParticles(awakenedParticleBuffer);
			for (int i = 0; i < particles; i++)
			{
				awakenedParticleBuffer[i].position += vector;
			}
			awakenedParticles.SetParticles(awakenedParticleBuffer, particles);
		}
	}

	public int ParticleBurstCountGet(int _requested)
	{
		int num = 32 - boundPlatforms.Length;
		for (int num2 = burstParticles.Count - 1; num2 >= 0; num2--)
		{
			if (!burstParticles[num2])
			{
				burstParticles.RemoveAt(num2);
			}
			else
			{
				num -= burstParticles[num2].main.maxParticles;
			}
		}
		return Mathf.Clamp(_requested, 0, Mathf.Max(0, num));
	}

	public void ParticleBurstRegister(ParticleSystem _particles)
	{
		if ((bool)_particles && !burstParticles.Contains(_particles))
		{
			burstParticles.Add(_particles);
		}
	}

	private void FinalBurstCreate()
	{
		if (SemiFunc.Photosensitivity())
		{
			return;
		}
		int num = ParticleBurstCountGet(Mathf.Clamp(finalBurstParticleCount, 1, 24));
		if (num <= 0)
		{
			return;
		}
		GameObject obj = new GameObject("Knowledge Final Burst");
		obj.transform.position = (cubeRenderer ? cubeRenderer.bounds.center : base.transform.position);
		ParticleSystem particleSystem = obj.AddComponent<ParticleSystem>();
		particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
		if ((bool)component)
		{
			if ((bool)sparkParticlesMaterial)
			{
				component.sharedMaterial = sparkParticlesMaterial;
			}
			if ((bool)sparkParticlesMaterial)
			{
				component.trailMaterial = sparkParticlesMaterial;
			}
			component.renderMode = ParticleSystemRenderMode.None;
			component.enableGPUInstancing = true;
		}
		ParticleSystem.MainModule main = particleSystem.main;
		main.loop = false;
		main.playOnAwake = false;
		main.duration = 0.01f;
		main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.15f);
		main.startSpeed = new ParticleSystem.MinMaxCurve(8f, 18f);
		main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
		main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.16f, 0.01f), new Color(1f, 0.9f, 0.16f));
		main.maxParticles = num;
		main.stopAction = ParticleSystemStopAction.Destroy;
		main.simulationSpace = ParticleSystemSimulationSpace.World;
		ParticleSystem.ShapeModule shape = particleSystem.shape;
		shape.shapeType = ParticleSystemShapeType.Sphere;
		shape.radius = 0.32f;
		shape.radiusThickness = 1f;
		ParticleSystem.NoiseModule noise = particleSystem.noise;
		noise.enabled = true;
		noise.strength = 2.2f;
		noise.frequency = 1.3f;
		noise.scrollSpeed = 4f;
		ParticleSystem.EmissionModule emission = particleSystem.emission;
		emission.rateOverTime = 0f;
		emission.rateOverDistance = 0f;
		emission.SetBursts(new ParticleSystem.Burst[1]
		{
			new ParticleSystem.Burst(0f, (short)num)
		});
		ParticleSizeEndZeroApply(particleSystem);
		ParticleTrailsApply(particleSystem, _final: true);
		ParticleBurstRegister(particleSystem);
		particleSystem.Play();
	}

	private void ParticleSizeEndZeroApply(ParticleSystem _particles)
	{
		ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = _particles.sizeOverLifetime;
		sizeOverLifetime.enabled = true;
		sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f, 0f, 0f), new Keyframe(0.75f, 0.82f, -0.35f, -0.35f), new Keyframe(1f, 0f, -4f, -4f)));
	}

	private void ParticleTrailsApply(ParticleSystem _particles, bool _final)
	{
		ParticleSystem.TrailModule trails = _particles.trails;
		trails.enabled = true;
		trails.ratio = 1f;
		trails.lifetime = new ParticleSystem.MinMaxCurve(_final ? 0.72f : 0.32f);
		trails.minVertexDistance = (_final ? 0.18f : 0.12f);
		trails.worldSpace = true;
		trails.dieWithParticles = false;
		trails.sizeAffectsWidth = true;
		trails.inheritParticleColor = false;
		trails.widthOverTrail = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f, 0f, 8f), new Keyframe(_final ? 0.08f : 0.16f, 1f, 0f, 0f), new Keyframe(1f, 0f, -2f, 0f)));
		Gradient gradient = new Gradient();
		gradient.SetKeys(new GradientColorKey[2]
		{
			new GradientColorKey(new Color(1f, 0.88f, 0.18f), 0f),
			new GradientColorKey(new Color(1f, 0.18f, 0.01f), 1f)
		}, new GradientAlphaKey[4]
		{
			new GradientAlphaKey(0f, 0f),
			new GradientAlphaKey(1f, 0.08f),
			new GradientAlphaKey(0.75f, 0.72f),
			new GradientAlphaKey(0f, 1f)
		});
		trails.colorOverLifetime = new ParticleSystem.MinMaxGradient(gradient);
		trails.colorOverTrail = new ParticleSystem.MinMaxGradient(gradient);
	}

	public float ActivationPitchGet()
	{
		return activationPitch;
	}

	private void ActivationSoundPlay(Vector3 _position)
	{
		int num = 0;
		for (int i = 0; i < boundPlatforms.Length; i++)
		{
			if ((activatedSideMask & (1 << i)) != 0)
			{
				num++;
			}
		}
		activationPitch = 1f + (float)Mathf.Clamp(num - 1, 0, 5) * 0.1f;
		activationDoneTimer = Mathf.Max(0f, activationLiftDuration) + 0.2f;
		activationEndFlashTimer = 0f;
		SoundPitchPlay(activationLiftLoop, _position, activationPitch);
		SoundPitchPlay(activationSound, _position, activationPitch);
		SoundPitchPlay(activationLayerSound, _position, activationPitch);
		SoundPitchPlay(activationLayer2Sound, _position, activationPitch);
		SoundPitchPlay(activationLayer3Sound, _position, activationPitch);
		SoundPitchPlay(activationLayer4Sound, _position, activationPitch);
	}

	public void PlatformBreakSoundPlay(KnowledgeGlyphSide _side, Vector3 _position)
	{
		SoundPitchPlay(platformBreakSound, _position, 2f + (float)Mathf.Clamp((int)_side, 0, 5) * 0.2f);
	}

	private void SoundPitchPlay(Sound _sound, Vector3 _position, float _pitch)
	{
		if (_sound != null && _sound.Sounds != null && _sound.Sounds.Length != 0)
		{
			_sound.Pitch = _pitch;
			_sound.PitchRandom = 0f;
			_sound.Doppler = 0f;
			_sound.Play(_position);
		}
	}

	private void ActivationEndTick()
	{
		if (currentState != State.Charging || !physGrabObject || physGrabObject.dead)
		{
			activationDoneTimer = 0f;
		}
		else
		{
			if (activationDoneTimer <= 0f)
			{
				return;
			}
			activationDoneTimer = Mathf.Max(0f, activationDoneTimer - Time.deltaTime);
			if (!(activationDoneTimer > 0f))
			{
				Vector3 position = (cubeRenderer ? cubeRenderer.bounds.center : base.transform.position);
				SoundPitchPlay(activationDoneSound, position, activationPitch);
				SoundPitchPlay(activationLiftLoop, position, activationPitch);
				activationEndFlashTimer = activationEndFlashTime;
				if ((bool)GameDirector.instance)
				{
					SemiFunc.CameraShakeImpactDistance(position, activationEndImpactStrength, 0.1f, 3f, 12f);
				}
			}
		}
	}

	private void AudioLogic()
	{
		ActivationEndTick();
		if (activationVisualTimer > 0f)
		{
			activationVisualTimer -= Time.deltaTime;
		}
		if (finalFlashTimer > 0f)
		{
			finalFlashTimer -= Time.deltaTime;
		}
		bool playing = currentState == State.Finalizing;
		float t = Mathf.Clamp01(finalSequenceTimer / Mathf.Max(0.01f, awakenedMoveTime + finalSpinTime));
		SoundLoopLogic(finalBuildUpLoop, playing, 0.2f, 8f, Mathf.Lerp(1f, 2f, t));
	}

	private void SoundLoopLogic(Sound _sound, bool _playing, float _fadeInSpeed, float _fadeOutSpeed, float _pitch)
	{
		if (_sound != null && _sound.Sounds != null && _sound.Sounds.Length != 0)
		{
			Vector3 position = (cubeRenderer ? cubeRenderer.bounds.center : base.transform.position);
			if (!_sound.Source & _playing)
			{
				_sound.LoopSourceCreate(position);
			}
			if ((bool)_sound.Source)
			{
				_sound.Source.transform.position = position;
				_sound.StartTimeOverride = 0f;
				_sound.PlayLoop(_playing, _fadeInSpeed, _fadeOutSpeed, _pitch);
			}
		}
	}

	private void AudioCleanup()
	{
		TalkCleanup();
		activationDoneTimer = 0f;
		activationEndFlashTimer = 0f;
		if (activationLiftLoop != null && (bool)activationLiftLoop.Source)
		{
			UnityEngine.Object.Destroy(activationLiftLoop.Source.gameObject);
			activationLiftLoop.Source = null;
		}
		if (finalBuildUpLoop != null && (bool)finalBuildUpLoop.Source)
		{
			UnityEngine.Object.Destroy(finalBuildUpLoop.Source.gameObject);
			finalBuildUpLoop.Source = null;
		}
	}

	private void TalkScheduleBegin()
	{
		talkRandom = new System.Random((photonView.ViewID * 397) ^ growthStartTime.GetHashCode());
		talkState = TalkState.Waiting;
		talkNextTime = growthStartTime + (double)growthDuration + (double)TalkTimeGet(talkQuietTime);
	}

	private float TalkTimeGet(Vector2 _range)
	{
		float num = Mathf.Max(0.1f, _range.x);
		return Mathf.Lerp(num, Mathf.Max(num, _range.y), (float)talkRandom.NextDouble());
	}

	private void TalkLogic()
	{
		if (currentState != State.Awakened)
		{
			return;
		}
		if (talkRandom == null)
		{
			TalkScheduleBegin();
		}
		double num = GrowthTimeGet();
		while (num >= talkNextTime)
		{
			switch (talkState)
			{
			case TalkState.Waiting:
				talkState = TalkState.Speaking;
				talkStartTime = talkNextTime;
				talkDuration = TalkTimeGet(talkActiveTime);
				talkNoiseSeed = (float)talkRandom.NextDouble() * 1000f;
				talkNextTime = talkStartTime + (double)talkDuration;
				break;
			case TalkState.Speaking:
				talkState = TalkState.Waiting;
				talkNextTime += TalkTimeGet(talkQuietTime);
				break;
			}
		}
		TalkAudioLogic(num);
		TalkSpectrumLogic();
		TalkInvestigateLogic();
	}

	private void TalkAudioLogic(double _time)
	{
		talkEnvelope = 0f;
		bool flag = talkState == TalkState.Speaking;
		if (flag)
		{
			float num = (float)(_time - talkStartTime);
			float num2 = Mathf.Min(Mathf.Max(0.01f, talkFadeTime), talkDuration * 0.4f);
			talkEnvelope = Mathf.SmoothStep(0f, 1f, Mathf.Min(num / num2, (talkDuration - num) / num2));
			float num3 = Mathf.PerlinNoise(num * 0.057f, talkNoiseSeed + 13f) * 2f;
			float num4 = Mathf.PerlinNoise(num * 0.17f + num3, talkNoiseSeed) * 0.5f + Mathf.PerlinNoise(num * 0.63f, talkNoiseSeed + 37f) * 0.32f + Mathf.PerlinNoise(num * 1.47f, talkNoiseSeed + 79f) * 0.18f;
			float num5 = Mathf.Lerp(0.8f, 1.2f, Mathf.Clamp01((num4 - 0.5f) * 2f + 0.5f));
			talkPitch = Mathf.Clamp(Mathf.Lerp(talkPitch, num5, 1f - Mathf.Exp(-8f * Time.deltaTime)), 0.8f, 1.2f);
		}
		if (talkLoop.Sounds != null && talkLoop.Sounds.Length != 0)
		{
			Vector3 position = (cubeRenderer ? cubeRenderer.bounds.center : base.transform.position);
			if (flag && !talkLoop.Source)
			{
				talkLoop.LoopSourceCreate(position);
			}
			if ((bool)talkLoop.Source)
			{
				talkLoop.Source.transform.position = position;
				talkLoop.PlayLoop(flag, 10f, 10f, talkPitch, talkEnvelope);
				talkLoop.Source.pitch = talkPitch;
			}
		}
	}

	private void TalkSpectrumLogic()
	{
		float num = 0f;
		float num2 = 0f;
		float num3 = 0f;
		float num4 = 0f;
		if (talkEnvelope > 0f && (bool)talkLoop.Source && talkLoop.Source.isPlaying)
		{
			talkLoop.Source.GetOutputData(talkSamples, 0);
			talkLoop.Source.GetSpectrumData(talkSpectrum, 0, FFTWindow.BlackmanHarris);
			float[] array = talkSamples;
			foreach (float num5 in array)
			{
				num += num5 * num5;
			}
			num = Mathf.Clamp01(Mathf.Sqrt(num / (float)talkSamples.Length) * 12f) * talkEnvelope;
			for (int j = 1; j < talkSpectrum.Length; j++)
			{
				if (j < 6)
				{
					num2 += talkSpectrum[j];
				}
				else if (j < 32)
				{
					num3 += talkSpectrum[j];
				}
				else
				{
					num4 += talkSpectrum[j];
				}
			}
			num2 = Mathf.Clamp01(Mathf.Sqrt(num2) * 4f) * talkEnvelope;
			num3 = Mathf.Clamp01(Mathf.Sqrt(num3) * 4f) * talkEnvelope;
			num4 = Mathf.Clamp01(Mathf.Sqrt(num4) * 6f) * talkEnvelope;
		}
		float t = 1f - Mathf.Exp(-18f * Time.deltaTime);
		talkGain = Mathf.Lerp(talkGain, num, t);
		talkBass = Mathf.Lerp(talkBass, num2, t);
		talkMid = Mathf.Lerp(talkMid, num3, t);
		talkHigh = Mathf.Lerp(talkHigh, num4, t);
	}

	private void TalkInvestigateLogic()
	{
		if (talkState == TalkState.Speaking && SemiFunc.IsMasterClientOrSingleplayer() && (bool)EnemyDirector.instance && SemiFunc.PerSecond(1f, this))
		{
			SemiFunc.EnemyInvestigate(physGrabObject.centerPoint, 90f);
		}
	}

	private void TalkPhysics()
	{
		if (currentState == State.Awakened && talkState == TalkState.Speaking && !(talkGain <= 0.001f) && !rb.isKinematic)
		{
			float num = (float)(GrowthTimeGet() - talkStartTime);
			Vector3 vector = new Vector3(Mathf.PerlinNoise(num * 0.86f, talkNoiseSeed + 101f) * 2f - 1f, Mathf.PerlinNoise(num * 0.74f, talkNoiseSeed + 149f) * 2f - 1f, Mathf.PerlinNoise(num * 1.06f, talkNoiseSeed + 197f) * 2f - 1f);
			float num2 = talkTorque * talkGain;
			Vector3 vector2 = (vector.normalized * (num2 * 0.6f) - rb.angularVelocity) * Mathf.Min(80f, 1f / Time.fixedDeltaTime);
			rb.AddTorque(Vector3.ClampMagnitude(vector2, num2 * 40f), ForceMode.Acceleration);
		}
	}

	private void TalkCleanup()
	{
		talkEnvelope = 0f;
		talkGain = 0f;
		talkBass = 0f;
		talkMid = 0f;
		talkHigh = 0f;
		if ((bool)talkLoop.Source)
		{
			UnityEngine.Object.Destroy(talkLoop.Source.gameObject);
			talkLoop.Source = null;
		}
	}

	private double GrowthTimeGet()
	{
		if (!SemiFunc.IsMultiplayer())
		{
			return Time.timeAsDouble;
		}
		return PhotonNetwork.Time;
	}

	private void GrowthBeginApply(Vector3 _startScale, Vector3 _endScale, double _startTime, float _duration)
	{
		growthStartScale = _startScale;
		growthEndScale = _endScale;
		growthStartTime = _startTime;
		growthDuration = Mathf.Max(0.01f, _duration);
		growthVelocity = Vector3.zero;
		growthState = GrowthState.Growing;
	}

	private void GrowthEndApply(Vector3 _endScale)
	{
		if ((bool)impactDetector)
		{
			impactDetector.impactAudioPitchMultiplier = 0.65f;
		}
		growthEndScale = _endScale;
		growthSafetyTime = GrowthTimeGet() + (double)Mathf.Max(1f, growthSafetyDelay);
		growthState = GrowthState.Settling;
	}

	private void GrowthLogic()
	{
		if (!physGrabObject || physGrabObject.dead)
		{
			return;
		}
		switch (growthState)
		{
		case GrowthState.Growing:
		{
			float t = Mathf.Clamp01((float)(GrowthTimeGet() - growthStartTime) / growthDuration);
			Vector3 scale = Vector3.Lerp(growthStartScale, growthEndScale, Mathf.SmoothStep(0f, 1f, t));
			GrowthScaleSmooth(scale);
			break;
		}
		case GrowthState.Settling:
			GrowthScaleSmooth(growthEndScale);
			if (GrowthTimeGet() >= growthSafetyTime)
			{
				GrowthConfirm();
			}
			break;
		case GrowthState.Confirming:
		{
			growthCorrectionTimer += Time.deltaTime;
			float num = Mathf.Clamp01(growthCorrectionTimer / Mathf.Max(0.1f, growthCorrectionTime));
			base.transform.localScale = Vector3.Lerp(growthCorrectionStartScale, growthEndScale, Mathf.SmoothStep(0f, 1f, num));
			if (num >= 1f)
			{
				base.transform.localScale = growthEndScale;
				growthState = GrowthState.Complete;
			}
			break;
		}
		}
	}

	private void GrowthScaleSmooth(Vector3 _scale)
	{
		base.transform.localScale = Vector3.SmoothDamp(base.transform.localScale, _scale, ref growthVelocity, Mathf.Max(0.01f, growthSmoothTime), float.PositiveInfinity, Time.deltaTime);
	}

	private void GrowthConfirm()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && growthState == GrowthState.Settling && currentState == State.Awakened)
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("GrowthConfirmRPC", RpcTarget.OthersBuffered, growthEndScale);
			}
			GrowthConfirmApply(growthEndScale);
		}
	}

	[PunRPC]
	private void GrowthConfirmRPC(Vector3 _endScale, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			GrowthConfirmApply(_endScale);
		}
	}

	private void GrowthConfirmApply(Vector3 _endScale)
	{
		if (currentState == State.Awakened && growthState != GrowthState.Confirming && growthState != GrowthState.Complete)
		{
			if ((bool)impactDetector)
			{
				impactDetector.impactAudioPitchMultiplier = 0.65f;
			}
			growthEndScale = _endScale;
			growthCorrectionStartScale = base.transform.localScale;
			growthCorrectionTimer = 0f;
			growthVelocity = Vector3.zero;
			growthState = GrowthState.Confirming;
		}
	}

	private void ProtectionTick()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (bool)physGrabObject && !physGrabObject.dead && !(GrowthTimeGet() >= protectionEndTime))
		{
			physGrabObject.OverrideIndestructible();
		}
	}

	private void ActivationHoldLogic()
	{
		if ((bool)physGrabObject && !physGrabObject.dead && (currentState == State.Finalizing || (currentState == State.Charging && activationVisualTimer > 0f)))
		{
			physGrabObject.OverrideZeroGravity(0.2f);
			physGrabObject.OverrideGrabDisable(0.2f);
			ActivationGrabsRelease();
		}
	}

	private void ActivationGrabsRelease()
	{
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarLocal();
		if ((bool)playerAvatar && (bool)playerAvatar.physGrabber)
		{
			PhysGrabber physGrabber = playerAvatar.physGrabber;
			if (physGrabber.grabbed && !(physGrabber.grabbedPhysGrabObject != physGrabObject))
			{
				physGrabber.ReleaseObject(photonView.ViewID, 0.2f);
			}
		}
	}

	private void PlatformAlignmentBegin(KnowledgeGlyphSide _side, Vector3 _position, Quaternion _rotation)
	{
		Vector3 vector = (rb ? rb.position : base.transform.position);
		Quaternion rotation = (rb ? rb.rotation : base.transform.rotation);
		platformAlignmentPosition = _position;
		platformAlignmentUp = _rotation * Vector3.up;
		Vector3 vector2 = (cubeRenderer ? cubeRenderer.bounds.center : vector);
		platformAlignmentVisualCenterLocal = (rb ? rb.transform.InverseTransformPoint(vector2) : Vector3.zero);
		platformAlignmentStartHeight = Mathf.Max(0f, Vector3.Dot(vector2 - _position, platformAlignmentUp));
		Vector3 normalized = Vector3.ProjectOnPlane(_rotation * Vector3.forward, platformAlignmentUp).normalized;
		if (normalized.sqrMagnitude < 0.01f)
		{
			normalized = Vector3.ProjectOnPlane(_rotation * Vector3.right, platformAlignmentUp).normalized;
		}
		Vector3 forward = KnowledgeGlyphSideUtility.LocalDirectionGet(_side);
		Vector3 upwards = GlyphRayUpGet(_side);
		Quaternion quaternion = Quaternion.LookRotation(-platformAlignmentUp, normalized) * Quaternion.Inverse(Quaternion.LookRotation(forward, upwards));
		Quaternion rotation2 = (cubeRenderer ? (Quaternion.Inverse(rotation) * cubeRenderer.transform.rotation) : Quaternion.identity);
		platformAlignmentRotation = quaternion * Quaternion.Inverse(rotation2);
		platformAlignmentTimer = activationVisualTimer;
	}

	private void PlatformAlignmentFixedUpdate()
	{
		if (platformAlignmentTimer <= 0f)
		{
			return;
		}
		bool num = platformAlignmentTimer <= Time.fixedDeltaTime;
		platformAlignmentTimer = Mathf.Max(0f, platformAlignmentTimer - Time.fixedDeltaTime);
		physGrabObject.OverrideZeroGravity(0.2f);
		float num2 = Mathf.Max(0.01f, activationLiftDuration);
		float value = 1f - platformAlignmentTimer / num2;
		float num3 = Mathf.Lerp(t: 1f - Mathf.Pow(1f - Mathf.Clamp01(value), 3f), a: platformAlignmentStartHeight, b: activationLiftDistance);
		Vector3 vector = Vector3.Scale(platformAlignmentVisualCenterLocal, rb.transform.lossyScale);
		Vector3 vector2 = platformAlignmentRotation * vector;
		Vector3 vector3 = platformAlignmentPosition + platformAlignmentUp * num3 - vector2;
		if (num)
		{
			Vector3 vector4 = rb.position + vector2;
			Vector3 vector5 = Vector3.ProjectOnPlane(platformAlignmentPosition - vector4, platformAlignmentUp);
			rb.MovePosition(rb.position + vector5);
			rb.MoveRotation(platformAlignmentRotation);
			rb.linearVelocity = Vector3.Project(rb.linearVelocity, platformAlignmentUp);
			rb.angularVelocity = Vector3.zero;
			return;
		}
		Vector3 vector6 = vector3 - rb.position;
		Vector3 vector7 = Vector3.ProjectOnPlane(vector6, platformAlignmentUp);
		Vector3 force = (vector6 + vector7 * (activationLateralStrengthMultiplier - 1f)) * activationPositionStrength - rb.linearVelocity * activationPositionDamping;
		rb.AddForce(force, ForceMode.Acceleration);
		(platformAlignmentRotation * Quaternion.Inverse(rb.rotation)).ToAngleAxis(out var angle, out var axis);
		if (angle > 180f)
		{
			angle -= 360f;
		}
		if (!float.IsNaN(axis.x))
		{
			Vector3 torque = axis * (angle * (MathF.PI / 180f) * activationRotationStrength) - rb.angularVelocity * activationRotationDamping;
			rb.AddTorque(torque, ForceMode.Acceleration);
		}
	}

	private void AwakenedFloatFixedUpdate()
	{
		physGrabObject.OverrideZeroGravity(0.2f);
		float num = Mathf.Max(0.01f, awakenedMoveTime);
		float t = Mathf.Clamp01(finalSequenceTimer / num);
		float t2 = Mathf.SmoothStep(0f, 1f, t);
		Vector3 force = (Vector3.Lerp(b: new Vector3(awakenedCenterPosition.x, targetFloatHeight, awakenedCenterPosition.z), a: awakenedStartPosition, t: t2) - rb.position) * floatStrength - rb.linearVelocity * floatDamping;
		rb.AddForce(force, ForceMode.Acceleration);
		float num2 = Mathf.Max(0.01f, awakenedMoveTime + finalSpinTime);
		float num3 = Mathf.Pow(Mathf.Clamp01(finalSequenceTimer / num2), 2f);
		Vector3 torque = (Vector3.up * awakenedSpinSpeed * num3 - rb.angularVelocity) * awakenedSpinStrength;
		rb.AddTorque(torque, ForceMode.Acceleration);
		rb.AddTorque(new Vector3(0.35f, 0f, 0.2f) * floatTorque * num3, ForceMode.Acceleration);
	}

	public bool ItemRejectActive()
	{
		if (base.isActiveAndEnabled && currentState == State.Awakened && (bool)physGrabObject && !physGrabObject.dead)
		{
			return destroyedTimer <= 0f;
		}
		return false;
	}

	public static bool ItemRejectInRange(PhysGrabObject _item, float _range)
	{
		if (!_item || _item.dead)
		{
			return false;
		}
		foreach (ValuableCubeOfKnowledge instance in instances)
		{
			if (!instance.ItemRejectActive())
			{
				continue;
			}
			Collider[] array = instance.itemRejectColliders;
			foreach (Collider collider in array)
			{
				if ((bool)collider && collider.enabled && !collider.isTrigger && collider.gameObject.activeInHierarchy && (collider.ClosestPoint(_item.transform.position) - _item.transform.position).sqrMagnitude <= _range * _range)
				{
					return instance.ItemReject(_item);
				}
			}
		}
		return false;
	}

	public bool ItemReject(PhysGrabObject _item)
	{
		if (!ItemRejectActive() || !_item || _item.dead)
		{
			return false;
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return true;
		}
		ItemToggle component = _item.GetComponent<ItemToggle>();
		if (!component || !component.toggleState)
		{
			return true;
		}
		ItemDrone component2 = _item.GetComponent<ItemDrone>();
		ItemOrb component3 = _item.GetComponent<ItemOrb>();
		if (!component2 && !component3)
		{
			return false;
		}
		if ((bool)component2)
		{
			component2.RejectFromCube();
		}
		if ((bool)component3)
		{
			component3.RejectFromCube();
		}
		rejectedItems.Add(_item);
		Vector3 centerPoint = _item.centerPoint;
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("ItemRejectZapRPC", RpcTarget.All, _item.photonView.ViewID, centerPoint);
		}
		else
		{
			ItemRejectZap(_item, centerPoint);
		}
		return true;
	}

	private void ItemRejectExisting()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		foreach (ItemDrone activeDrone in ItemDrone.activeDrones)
		{
			if (activeDrone.magnetActive && activeDrone.magnetTargetPhysGrabObject == physGrabObject)
			{
				ItemReject(activeDrone.GetComponent<PhysGrabObject>());
			}
		}
		ItemOrb[] array = UnityEngine.Object.FindObjectsByType<ItemOrb>(FindObjectsSortMode.None);
		foreach (ItemOrb itemOrb in array)
		{
			if (itemOrb.currentState == ItemOrb.State.Active)
			{
				ItemRejectInRange(itemOrb.GetComponent<PhysGrabObject>(), itemOrb.orbRadius);
			}
		}
	}

	private void ItemRejectPhysics()
	{
		foreach (PhysGrabObject rejectedItem in rejectedItems)
		{
			if ((bool)rejectedItem && !rejectedItem.dead && (bool)rejectedItem.rb && !rejectedItem.rb.isKinematic)
			{
				Vector3 vector = Vector3.ProjectOnPlane(rejectedItem.centerPoint - physGrabObject.centerPoint, Vector3.up);
				if (vector.sqrMagnitude < 0.0001f)
				{
					vector = base.transform.forward;
				}
				Vector3 vector2 = vector.normalized * itemRejectSpeed + Vector3.up * itemRejectUpSpeed;
				rejectedItem.OverrideGrabDisable(0.75f);
				rejectedItem.OverrideIndestructible(0.75f);
				rejectedItem.OverrideBreakEffects(0.75f);
				rejectedItem.rb.AddForce(vector2 - rejectedItem.rb.linearVelocity, ForceMode.VelocityChange);
				rejectedItem.rb.AddTorque(Vector3.Cross(Vector3.up, vector.normalized) * 8f, ForceMode.VelocityChange);
			}
		}
		rejectedItems.Clear();
	}

	[PunRPC]
	private void ItemRejectZapRPC(int _viewId, Vector3 _position, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			PhotonView photonView = PhotonView.Find(_viewId);
			ItemRejectZap(photonView ? photonView.GetComponent<PhysGrabObject>() : null, _position);
		}
	}

	private void ItemRejectZap(PhysGrabObject _item, Vector3 _position)
	{
		itemRejectGlowTimer = 0.3f;
		if ((bool)_item)
		{
			_item.OverrideGrabDisable(0.75f);
			PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarLocal();
			if ((bool)playerAvatar && (bool)playerAvatar.physGrabber && playerAvatar.physGrabber.grabbedPhysGrabObject == _item)
			{
				playerAvatar.physGrabber.ReleaseObject(_item.photonView.ViewID, 0.75f);
			}
		}
		ItemRejectVisualsPlay(_item, _position);
		itemRejectSound.Play(_position);
	}

	private void ItemRejectVisualsPlay(PhysGrabObject _item, Vector3 _position)
	{
		if (!SemiFunc.Photosensitivity())
		{
			LineBetweenTwoPoints lineBetweenTwoPoints = UnityEngine.Object.Instantiate(itemRejectBeamPrefab);
			lineBetweenTwoPoints.SetColor(awakenedColor);
			lineBetweenTwoPoints.animationDuration = 0.025f;
			lineBetweenTwoPoints.lightRadius = 4.5f;
			float num = Mathf.Max(0.05f, itemRejectZapTime);
			itemZapBeams.Add(new ItemZap
			{
				beam = lineBetweenTwoPoints,
				target = _item,
				position = _position,
				timer = num,
				duration = num,
				seed = UnityEngine.Random.Range(0f, 1000f),
				startFrame = Time.frameCount
			});
			ItemRejectParticlesPlay(itemRejectSparks, _position, 1.5f);
			ItemRejectParticlesPlay(itemRejectImpact, _position, 1.25f);
			ItemRejectParticlesPlay(itemRejectLightning, _position, 1.5f);
			ItemRejectParticlesPlay(itemRejectFlash, _position, 1.25f);
		}
	}

	private void ItemRejectParticlesPlay(ParticleSystem _prefab, Vector3 _position, float _scale)
	{
		ParticleSystem particleSystem = UnityEngine.Object.Instantiate(_prefab, _position, Quaternion.identity);
		particleSystem.transform.localScale *= _scale;
		particleSystem.gameObject.SetActive(value: true);
		particleSystem.Play(withChildren: true);
		ParticleSystem.MainModule main = particleSystem.main;
		UnityEngine.Object.Destroy(particleSystem.gameObject, Mathf.Max(2f, main.duration + main.startLifetime.constantMax));
	}

	private void ItemZapTick()
	{
		if (SemiFunc.Photosensitivity())
		{
			if (itemZapBeams.Count > 0)
			{
				ItemZapCleanup();
			}
			return;
		}
		for (int num = itemZapBeams.Count - 1; num >= 0; num--)
		{
			ItemZap itemZap = itemZapBeams[num];
			if (itemZap.startFrame != Time.frameCount)
			{
				if (itemZap.timer <= 0f)
				{
					UnityEngine.Object.Destroy(itemZap.beam.gameObject);
					itemZapBeams.RemoveAt(num);
				}
				else
				{
					if ((bool)itemZap.target && !itemZap.target.dead)
					{
						itemZap.position = itemZap.target.centerPoint;
					}
					float num2 = itemZap.duration - itemZap.timer;
					float num3 = Mathf.SmoothStep(0f, 1f, num2 / 0.025f) * Mathf.SmoothStep(0f, 1f, itemZap.timer / 0.06f);
					float num4 = Mathf.Lerp(0.85f, 1.15f, Mathf.PerlinNoise(num2 * 90f, itemZap.seed));
					float width = 0.14f * num3 * num4;
					float flashIntensity = 8f * num3 * Mathf.Exp((0f - num2) * 18f);
					itemZap.beam.DrawLineLightning(physGrabObject.centerPoint, itemZap.position, width, flashIntensity, itemZap.seed);
					itemZap.timer = Mathf.Max(0f, itemZap.timer - Time.deltaTime);
				}
			}
		}
	}

	private void ItemZapCleanup()
	{
		itemRejectGlowTimer = 0f;
		itemRejectGlow = 0f;
		foreach (ItemZap itemZapBeam in itemZapBeams)
		{
			if ((bool)itemZapBeam.beam)
			{
				UnityEngine.Object.Destroy(itemZapBeam.beam.gameObject);
			}
		}
		itemZapBeams.Clear();
	}

	private void AwakenedMassApply()
	{
		if ((bool)rb)
		{
			float num = (((bool)physGrabObject && physGrabObject.massOriginal > 0f) ? physGrabObject.massOriginal : rb.mass);
			float num2 = Mathf.Max(0.01f, num * awakenedMassMultiplier);
			rb.mass = num2;
			if ((bool)physGrabObject)
			{
				physGrabObject.massOriginal = num2;
			}
		}
	}

	private void Destroyed()
	{
		if (destroyedTimer > 0f)
		{
			return;
		}
		destroyedTimer = 1f;
		ItemZapCleanup();
		rejectedItems.Clear();
		platformAlignmentTimer = 0f;
		activationVisualTimer = 0f;
		AudioCleanup();
		for (int i = 0; i < boundPlatforms.Length; i++)
		{
			if ((bool)boundPlatforms[i])
			{
				boundPlatforms[i].CubeDestroyed(this);
			}
		}
	}

	private float PlatformBreakDelayGet(int _side)
	{
		float num = Mathf.Max(0.01f, awakenedMoveTime + finalSpinTime);
		float num2 = 0.65f;
		float num3 = Mathf.Max(0f, num - Mathf.Max(0.9f, finalPlatformBreakEndLeadTime) - num2) * Mathf.Clamp01((float)_side / 5f);
		return Mathf.Max(0f, num3 - finalSequenceTimer);
	}

	public float PlatformBreakTimeLeftGet(KnowledgeGlyphSide _side)
	{
		float num = Mathf.Max(0.01f, awakenedMoveTime + finalSpinTime);
		return Mathf.Max(0f, num - Mathf.Max(0.9f, finalPlatformBreakEndLeadTime) - 0.65f) * Mathf.Clamp01((float)_side / 5f) - Mathf.Max(0f, (float)(GrowthTimeGet() - growthStartTime));
	}
}
