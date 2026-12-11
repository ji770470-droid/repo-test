using UnityEngine;

public class PumpkinDeathBurst : MonoBehaviour
{
	private enum State
	{
		Ready = 0,
		Playing = 1
	}

	public LarvaPukeDeathParticles pulp;

	public ParticleSystem bits;

	public ParticleSystem smallBits;

	public Color pulpColorMin = new Color(1f, 0.32f, 0.015f, 1f);

	public Color pulpColorMax = new Color(1f, 0.72f, 0.08f, 1f);

	public Color rindColorMin = new Color(0.75f, 0.12f, 0.005f, 1f);

	public Color rindColorMax = new Color(1f, 0.42f, 0.025f, 1f);

	public int bitCount = 28;

	public int smallBitCount = 18;

	public float referenceDiameter = 0.5f;

	public Sound soundHit = new Sound
	{
		Volume = 0.75f,
		VolumeRandom = 0.05f,
		PitchRandom = 0.04f,
		Doppler = 0f
	};

	public Sound soundSplat = new Sound
	{
		Volume = 0.65f,
		VolumeRandom = 0.05f,
		PitchRandom = 0.04f,
		Doppler = 0f
	};

	private ParticleSystem[] particleSystems;

	private State currentState;

	private float cleanupTimer;

	public void Play(float diameter, Vector3 forward)
	{
		if (currentState == State.Playing)
		{
			return;
		}
		currentState = State.Playing;
		float num = Mathf.Clamp(diameter / Mathf.Max(0.01f, referenceDiameter), 0.3f, 3f);
		Vector3 vector = Vector3.ProjectOnPlane(forward, Vector3.up);
		if (vector.sqrMagnitude < 0.001f)
		{
			vector = Vector3.forward;
		}
		base.transform.rotation = Quaternion.LookRotation(Vector3.up, vector.normalized);
		base.transform.localScale = Vector3.one * num;
		particleSystems = GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		ParticleSystem[] array = particleSystems;
		foreach (ParticleSystem particles in array)
		{
			PrepareParticles(particles, pulpColorMin, pulpColorMax);
		}
		if ((bool)pulp)
		{
			foreach (LarvaPukeDeathParticles.Emitter emitter in pulp.emitters)
			{
				if (emitter != null && (bool)emitter.particles)
				{
					emitter.particles.Play(withChildren: false);
					emitter.particles.Emit(emitter.particleCount);
				}
			}
			foreach (ParticleSystem authoredEmitter in pulp.authoredEmitters)
			{
				if ((bool)authoredEmitter)
				{
					authoredEmitter.Play(withChildren: false);
				}
			}
		}
		EmitBits(bits, bitCount, 0.055f, 0.11f);
		EmitBits(smallBits, smallBitCount, 0.025f, 0.055f);
		PlayLayer(soundHit);
		PlayLayer(soundSplat);
		cleanupTimer = 0.5f;
	}

	private void Update()
	{
		if (currentState != State.Playing)
		{
			return;
		}
		if (cleanupTimer > 0f)
		{
			cleanupTimer -= Time.deltaTime;
			return;
		}
		ParticleSystem[] array = particleSystems;
		foreach (ParticleSystem particleSystem in array)
		{
			if ((bool)particleSystem && particleSystem.IsAlive(withChildren: false))
			{
				return;
			}
		}
		Object.Destroy(base.gameObject);
	}

	private void PrepareParticles(ParticleSystem particles, Color colorMin, Color colorMax)
	{
		particles.Stop(withChildren: false, ParticleSystemStopBehavior.StopEmittingAndClear);
		ParticleSystem.MainModule main = particles.main;
		main.loop = false;
		main.playOnAwake = false;
		main.stopAction = ParticleSystemStopAction.None;
		main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
		main.scalingMode = ParticleSystemScalingMode.Hierarchy;
		main.startColor = new ParticleSystem.MinMaxGradient(colorMin, colorMax);
		ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particles.colorOverLifetime;
		if (colorOverLifetime.enabled)
		{
			ParticleSystem.MinMaxGradient color = colorOverLifetime.color;
			if (color.mode == ParticleSystemGradientMode.Gradient)
			{
				colorOverLifetime.color = WhiteGradient(color.gradient);
			}
			else if (color.mode == ParticleSystemGradientMode.TwoGradients)
			{
				colorOverLifetime.color = new ParticleSystem.MinMaxGradient(WhiteGradient(color.gradientMin), WhiteGradient(color.gradientMax));
			}
			else
			{
				colorOverLifetime.enabled = false;
			}
		}
		ParticleSystem.TrailModule trails = particles.trails;
		trails.inheritParticleColor = true;
		trails.colorOverLifetime = WhiteColors(trails.colorOverLifetime);
		trails.colorOverTrail = WhiteColors(trails.colorOverTrail);
		ParticleSystem.ColorBySpeedModule colorBySpeed = particles.colorBySpeed;
		colorBySpeed.enabled = false;
	}

	private ParticleSystem.MinMaxGradient WhiteColors(ParticleSystem.MinMaxGradient colors)
	{
		return colors.mode switch
		{
			ParticleSystemGradientMode.Gradient => new ParticleSystem.MinMaxGradient(WhiteGradient(colors.gradient)), 
			ParticleSystemGradientMode.TwoGradients => new ParticleSystem.MinMaxGradient(WhiteGradient(colors.gradientMin), WhiteGradient(colors.gradientMax)), 
			ParticleSystemGradientMode.TwoColors => new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, colors.colorMin.a), new Color(1f, 1f, 1f, colors.colorMax.a)), 
			_ => new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, colors.color.a)), 
		};
	}

	private Gradient WhiteGradient(Gradient gradient)
	{
		Gradient gradient2 = new Gradient();
		gradient2.SetKeys(new GradientColorKey[2]
		{
			new GradientColorKey(Color.white, 0f),
			new GradientColorKey(Color.white, 1f)
		}, gradient.alphaKeys);
		gradient2.mode = gradient.mode;
		return gradient2;
	}

	private void EmitBits(ParticleSystem particles, int count, float sizeMin, float sizeMax)
	{
		if ((bool)particles)
		{
			ParticleSystem.MainModule main = particles.main;
			main.startColor = new ParticleSystem.MinMaxGradient(rindColorMin, rindColorMax);
			main.startSize3D = false;
			main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
			main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
			main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.8f);
			ParticleSystem.ShapeModule shape = particles.shape;
			shape.shapeType = ParticleSystemShapeType.Sphere;
			shape.radius = 0.12f;
			shape.scale = Vector3.one;
			ParticleSystem.EmissionModule emission = particles.emission;
			emission.enabled = false;
			particles.Play(withChildren: false);
			particles.Emit(count);
		}
	}

	private void PlayLayer(Sound sound)
	{
		if (sound == null || sound.Sounds == null || sound.Sounds.Length == 0)
		{
			return;
		}
		AudioClip[] sounds = sound.Sounds;
		sound.Sounds = new AudioClip[1] { sounds[Random.Range(0, sounds.Length)] };
		try
		{
			sound.Play(base.transform.position);
		}
		finally
		{
			sound.Sounds = sounds;
		}
	}
}
