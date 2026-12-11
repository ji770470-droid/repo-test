using System;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(ParticleSystem))]
public class TruckHalloweenRain : MonoBehaviour
{
	private enum State
	{
		Inactive = 0,
		Active = 1
	}

	public bool lobbyOnly;

	public Material rainMaterial;

	public Vector3 rainPosition = new Vector3(-30f, 10f, 0f);

	public Vector3 rainSize = new Vector3(32f, 1f, 14f);

	public Vector3 rainVelocity = new Vector3(5f, -32f, 0f);

	public float rainRate = 80f;

	public Color rainColor = new Color(0.6f, 0.66f, 0.72f, 0.35f);

	public float streakLength = 1.1f;

	public float streakWidth = 0.065f;

	public float streakDistance = 45f;

	public Sound rainLoop = new Sound
	{
		Type = AudioManager.AudioType.Global,
		Volume = 0.04f,
		VolumeRandom = 0f,
		PitchRandom = 0f,
		SpatialBlend = 0f,
		Doppler = 0f,
		ReverbMix = 0f
	};

	private const int rainParticleLimit = 160;

	private const int rainStreakLimit = 8;

	private const float streakVelocityWeight = 0.45f;

	private const float rainSpawnHeightNear = 1.05f;

	private const float rainSpawnHeightFar = 1.4f;

	private const float rainViewportPadding = 0.25f;

	private const float rainRecyclePadding = 0.1f;

	private State state;

	private ParticleSystem rainParticles;

	private ParticleSystemRenderer rainRenderer;

	private Transform visualRoot;

	private LineRenderer[] rainStreaks;

	private readonly ParticleSystem.Particle[] particleBuffer = new ParticleSystem.Particle[160];

	private readonly int[] streakParticleIndices = new int[8];

	private readonly float[] streakParticleDistances = new float[8];

	private bool rainSetupDone;

	private float rainDistanceNear;

	private float rainDistanceFar;

	private TruckLandscapeScroller landscapeScroller;

	private Vector3 rainWorldVelocity;

	private Vector3 rainCameraLocalVelocity;

	private float rainFieldOfViewScale;

	private float rainLifetime;

	private void Awake()
	{
		rainParticles = GetComponent<ParticleSystem>();
		rainRenderer = GetComponent<ParticleSystemRenderer>();
		rainParticles.Stop(withChildren: false, ParticleSystemStopBehavior.StopEmittingAndClear);
		ParticleSystem.MainModule main = rainParticles.main;
		main.playOnAwake = false;
		rainRenderer.enabled = false;
	}

	private void Update()
	{
		RainActiveUpdate();
		RainAudioUpdate();
	}

	private void LateUpdate()
	{
		if (state == State.Active)
		{
			RainMotionUpdate();
			RainVolumeUpdate();
			StreaksUpdate();
		}
	}

	private void OnDisable()
	{
		RainStop();
	}

	private void OnDestroy()
	{
		if ((bool)visualRoot)
		{
			UnityEngine.Object.Destroy(visualRoot.gameObject);
		}
	}

	private void RainActiveUpdate()
	{
		bool flag = (bool)GameManager.instance && (bool)RunManager.instance && (bool)GameDirector.instance && SemiFunc.GameEventIsHalloween();
		if (flag)
		{
			flag = ((!lobbyOnly) ? (SemiFunc.IsMainMenu() || SemiFunc.RunIsLobbyMenu()) : SemiFunc.RunIsLobby());
		}
		if (flag && state == State.Inactive)
		{
			RainEnable();
		}
		if (!flag && state == State.Active)
		{
			RainStop();
		}
	}

	private void RainEnable()
	{
		if ((bool)rainMaterial)
		{
			if (!rainSetupDone)
			{
				RainSetup();
			}
			state = State.Active;
			rainRenderer.enabled = true;
			visualRoot.gameObject.SetActive(value: true);
			RainMotionUpdate();
			RainVolumeUpdate();
			rainParticles.Play(withChildren: false);
		}
	}

	private void RainStop()
	{
		state = State.Inactive;
		RainAudioStop();
		if ((bool)rainParticles)
		{
			rainParticles.Stop(withChildren: false, ParticleSystemStopBehavior.StopEmittingAndClear);
		}
		if ((bool)rainRenderer)
		{
			rainRenderer.enabled = false;
		}
		if ((bool)visualRoot)
		{
			visualRoot.gameObject.SetActive(value: false);
		}
	}

	private void RainSetup()
	{
		landscapeScroller = GetComponentInParent<TruckLandscapeScroller>();
		if (!landscapeScroller)
		{
			landscapeScroller = UnityEngine.Object.FindFirstObjectByType<TruckLandscapeScroller>();
		}
		RainParticlesSetup();
		RainRendererSetup();
		visualRoot = new GameObject("rain visuals").transform;
		visualRoot.SetParent(base.transform, worldPositionStays: false);
		StreaksCreate();
		rainSetupDone = true;
	}

	private void RainParticlesSetup()
	{
		ParticleSystem.MainModule main = rainParticles.main;
		main.loop = true;
		main.duration = 4f;
		main.startLifetime = 2f;
		main.startSpeed = 0f;
		main.startSize = new ParticleSystem.MinMaxCurve(streakWidth * 0.75f, streakWidth * 1.25f);
		main.startColor = rainColor;
		main.gravityModifier = 0f;
		main.maxParticles = 160;
		if (lobbyOnly)
		{
			main.maxParticles = 80;
		}
		main.simulationSpace = ParticleSystemSimulationSpace.World;
		main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
		ParticleSystem.EmissionModule emission = rainParticles.emission;
		emission.enabled = true;
		emission.rateOverTime = Mathf.Clamp(rainRate, 0f, 80f);
		ParticleSystem.ShapeModule shape = rainParticles.shape;
		shape.enabled = true;
		shape.shapeType = ParticleSystemShapeType.Box;
		shape.position = rainPosition;
		shape.scale = rainSize;
		ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = rainParticles.velocityOverLifetime;
		velocityOverLifetime.enabled = true;
		velocityOverLifetime.space = ParticleSystemSimulationSpace.World;
		velocityOverLifetime.x = rainVelocity.x;
		velocityOverLifetime.y = rainVelocity.y;
		velocityOverLifetime.z = rainVelocity.z;
		ParticleSystem.CollisionModule collision = rainParticles.collision;
		collision.enabled = false;
		collision.sendCollisionMessages = false;
		ParticleSystem.TriggerModule trigger = rainParticles.trigger;
		trigger.enabled = false;
	}

	private void RainRendererSetup()
	{
		RendererSetup(rainRenderer, rainMaterial);
		rainRenderer.renderMode = ParticleSystemRenderMode.Stretch;
		rainRenderer.velocityScale = streakLength * 0.45f / Mathf.Max(1f, rainVelocity.magnitude);
		rainRenderer.cameraVelocityScale = 0f;
		rainRenderer.lengthScale = streakLength * 0.55f / Mathf.Max(0.001f, streakWidth);
		rainRenderer.maxParticleSize = 0.03f;
	}

	private void RainMotionUpdate()
	{
		Vector3 vector = rainVelocity;
		if ((bool)landscapeScroller)
		{
			vector += Vector3.right * (12f * landscapeScroller.truckSpeed);
		}
		if (lobbyOnly)
		{
			vector = base.transform.TransformDirection(new Vector3(vector.x, vector.y, 0f));
		}
		if (!(vector == rainWorldVelocity))
		{
			rainWorldVelocity = vector;
			ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = rainParticles.velocityOverLifetime;
			velocityOverLifetime.x = vector.x;
			velocityOverLifetime.y = vector.y;
			velocityOverLifetime.z = vector.z;
			rainRenderer.velocityScale = streakLength * 0.45f / Mathf.Max(1f, vector.magnitude);
		}
	}

	private void RainVolumeUpdate()
	{
		if (lobbyOnly)
		{
			RainLobbyVolumeUpdate();
			return;
		}
		Camera camera = SemiFunc.MainCamera();
		if (!camera)
		{
			return;
		}
		rainCameraLocalVelocity = camera.transform.InverseTransformDirection(rainWorldVelocity);
		rainFieldOfViewScale = 2f * Mathf.Tan(camera.fieldOfView * (MathF.PI / 180f) * 0.5f);
		rainDistanceNear = Mathf.Max(camera.nearClipPlane + streakLength, 4f);
		rainDistanceFar = Mathf.Max(rainDistanceNear + 1f, Mathf.Min(camera.farClipPlane, Mathf.Max(streakDistance, Mathf.Max(rainSize.x, rainSize.z) * 2f)));
		Bounds bounds = new Bounds(base.transform.InverseTransformPoint(camera.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, rainDistanceNear))), Vector3.zero);
		for (int i = 0; i < 2; i++)
		{
			for (int j = 0; j < 4; j++)
			{
				float num = Mathf.Lerp(1.05f, 1.4f, i) + 0.25f + 0.1f;
				float num2 = 0.35f;
				Vector3 position = new Vector3(((j & 1) == 0) ? (0f - num2) : (1f + num2), ((j & 2) == 0) ? (0f - num2) : num, (i == 0) ? rainDistanceNear : rainDistanceFar);
				bounds.Encapsulate(base.transform.InverseTransformPoint(camera.ViewportToWorldPoint(position)));
			}
		}
		ParticleSystem.ShapeModule shape = rainParticles.shape;
		shape.position = bounds.center;
		shape.scale = bounds.size;
		rainLifetime = Mathf.Max(2f, base.transform.TransformVector(bounds.size).magnitude / Mathf.Max(1f, rainWorldVelocity.magnitude) + 0.25f);
		ParticleSystem.MainModule main = rainParticles.main;
		if (Mathf.Abs(main.startLifetime.constant - rainLifetime) > 0.1f)
		{
			main.startLifetime = rainLifetime;
		}
	}

	private void RainLobbyVolumeUpdate()
	{
		rainDistanceNear = 1f;
		rainDistanceFar = Mathf.Max(rainDistanceNear + 1f, streakDistance);
		rainLifetime = Mathf.Max(0.1f, (rainPosition.y + rainSize.y * 0.5f + 3f) / Mathf.Max(1f, Mathf.Abs(rainVelocity.y)));
		ParticleSystem.MainModule main = rainParticles.main;
		if (Mathf.Abs(main.startLifetime.constant - rainLifetime) > 0.01f)
		{
			main.startLifetime = rainLifetime;
		}
	}

	private void RainParticlesUpdate()
	{
		for (int i = 0; i < 8; i++)
		{
			streakParticleIndices[i] = -1;
			streakParticleDistances[i] = float.MaxValue;
		}
		Camera camera = SemiFunc.MainCamera();
		if (!camera)
		{
			return;
		}
		int particles = rainParticles.GetParticles(particleBuffer);
		Vector3 position = camera.transform.position;
		float num = streakDistance * streakDistance;
		for (int j = 0; j < particles; j++)
		{
			Vector3 vector = RainParticleUpdate(ref particleBuffer[j], camera);
			float sqrMagnitude = (particleBuffer[j].position - position).sqrMagnitude;
			if (!(sqrMagnitude > num) && !(sqrMagnitude >= streakParticleDistances[7]) && !(vector.z <= camera.nearClipPlane) && !(vector.x < 0f) && !(vector.x > 1f) && !(vector.y < 0f) && !(vector.y > 1f))
			{
				StreakParticleInsert(j, sqrMagnitude);
			}
		}
		if (particles > 0)
		{
			rainParticles.SetParticles(particleBuffer, particles);
		}
	}

	private Vector3 RainParticleUpdate(ref ParticleSystem.Particle _particle, Camera _camera)
	{
		Vector3 vector = _camera.WorldToViewportPoint(_particle.position);
		float t = Mathf.InverseLerp(rainDistanceNear, rainDistanceFar, vector.z);
		float num = Mathf.Lerp(1.05f, 1.4f, t) + 0.25f;
		if (!lobbyOnly && (vector.z < rainDistanceNear || vector.z > rainDistanceFar || vector.x < -0.35f || vector.x > 1.35f || vector.y < -0.35f || vector.y > num + 0.1f))
		{
			float value = UnityEngine.Random.value;
			value = Mathf.Lerp(rainDistanceNear, rainDistanceFar, value * value);
			t = Mathf.InverseLerp(rainDistanceNear, rainDistanceFar, value);
			num = Mathf.Lerp(1.05f, 1.4f, t) + 0.25f;
			vector = RainSpawnViewportGet(_camera, value, num);
			_particle.position = _camera.ViewportToWorldPoint(vector);
			t = Mathf.InverseLerp(rainDistanceNear, rainDistanceFar, vector.z);
			_particle.startLifetime = rainLifetime;
			_particle.remainingLifetime = _particle.startLifetime;
		}
		float num2 = Mathf.Lerp(0.85f, 1.15f, (float)(_particle.randomSeed & 0xFFFF) / 65535f);
		_particle.startSize = streakWidth * Mathf.Lerp(0.5f, 2.4f, t) * num2;
		Color color = rainColor;
		color.a *= Mathf.Lerp(0.7f, 1.1f, t);
		_particle.startColor = color;
		return vector;
	}

	private Vector3 RainSpawnViewportGet(Camera _camera, float _depth, float _height)
	{
		float num = _depth * rainFieldOfViewScale;
		if (_camera.orthographic)
		{
			num = _camera.orthographicSize * 2f;
		}
		float num2 = Mathf.Abs(rainCameraLocalVelocity.x) / Mathf.Max(0.01f, num * _camera.aspect * 1.5f);
		float num3 = Mathf.Abs(rainCameraLocalVelocity.y) / Mathf.Max(0.01f, num * (_height + 0.25f));
		float num4 = Mathf.Abs(rainCameraLocalVelocity.z) / (rainDistanceFar - rainDistanceNear);
		float num5 = UnityEngine.Random.value * (num2 + num3 + num4);
		if (num5 < num4)
		{
			_depth = rainDistanceFar - 0.01f;
			_height = 1.65f;
			if (rainCameraLocalVelocity.z > 0f)
			{
				_depth = rainDistanceNear + 0.01f;
				_height = 1.3f;
			}
			return new Vector3(UnityEngine.Random.Range(-0.25f, 1.25f), UnityEngine.Random.Range(-0.25f, _height), _depth);
		}
		if (num5 < num4 + num2)
		{
			float x = -0.25f;
			if (rainCameraLocalVelocity.x < 0f)
			{
				x = 1.25f;
			}
			return new Vector3(x, UnityEngine.Random.Range(-0.25f, _height), _depth);
		}
		if (rainCameraLocalVelocity.y > 0f)
		{
			_height = -0.25f;
		}
		return new Vector3(UnityEngine.Random.Range(-0.25f, 1.25f), _height, _depth);
	}

	private void StreaksCreate()
	{
		rainStreaks = new LineRenderer[8];
		for (int i = 0; i < rainStreaks.Length; i++)
		{
			LineRenderer lineRenderer = new GameObject("rain streak").AddComponent<LineRenderer>();
			lineRenderer.transform.SetParent(visualRoot, worldPositionStays: false);
			RendererSetup(lineRenderer, rainMaterial);
			lineRenderer.useWorldSpace = true;
			lineRenderer.positionCount = 2;
			lineRenderer.widthMultiplier = streakWidth;
			lineRenderer.startColor = rainColor;
			lineRenderer.endColor = new Color(rainColor.r, rainColor.g, rainColor.b, 0f);
			lineRenderer.numCapVertices = 0;
			lineRenderer.numCornerVertices = 0;
			lineRenderer.enabled = false;
			rainStreaks[i] = lineRenderer;
		}
	}

	private void StreaksUpdate()
	{
		RainParticlesUpdate();
		StreaksRender();
	}

	private void StreaksRender()
	{
		Vector3 normalized = rainWorldVelocity.normalized;
		for (int i = 0; i < 8; i++)
		{
			LineRenderer lineRenderer = rainStreaks[i];
			int num = streakParticleIndices[i];
			lineRenderer.enabled = num >= 0;
			if (num >= 0)
			{
				ParticleSystem.Particle particle = particleBuffer[num];
				float num2 = streakLength * 0.45f + particle.startSize * rainRenderer.lengthScale;
				lineRenderer.widthMultiplier = particle.startSize;
				lineRenderer.startColor = particle.startColor;
				lineRenderer.SetPosition(0, particle.position);
				lineRenderer.SetPosition(1, particle.position - normalized * num2);
			}
		}
	}

	private void StreakParticleInsert(int _particleIndex, float _distance)
	{
		for (int i = 0; i < 8; i++)
		{
			if (!(_distance >= streakParticleDistances[i]))
			{
				for (int num = 7; num > i; num--)
				{
					streakParticleIndices[num] = streakParticleIndices[num - 1];
					streakParticleDistances[num] = streakParticleDistances[num - 1];
				}
				streakParticleIndices[i] = _particleIndex;
				streakParticleDistances[i] = _distance;
				break;
			}
		}
	}

	private void RendererSetup(Renderer _renderer, Material _material)
	{
		_renderer.sharedMaterial = _material;
		_renderer.shadowCastingMode = ShadowCastingMode.Off;
		_renderer.receiveShadows = false;
		_renderer.lightProbeUsage = LightProbeUsage.Off;
		_renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
		_renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
	}

	private void RainAudioUpdate()
	{
		if (rainLoop == null || rainLoop.Sounds == null || rainLoop.Sounds.Length == 0)
		{
			return;
		}
		bool flag = state == State.Active;
		if (flag && !rainLoop.Source)
		{
			rainLoop.LoopSourceCreate(base.transform.position);
		}
		if ((bool)rainLoop.Source)
		{
			rainLoop.PlayLoop(flag, rainLoop.Volume * 0.5f, rainLoop.Volume);
			if (!flag && !rainLoop.Source.isPlaying)
			{
				RainAudioStop();
			}
		}
	}

	private void RainAudioStop()
	{
		if (rainLoop != null && (bool)rainLoop.Source)
		{
			AudioSource source = rainLoop.Source;
			rainLoop.LoopSourceSet(null);
			source.Stop();
			UnityEngine.Object.Destroy(source.gameObject);
		}
	}
}
