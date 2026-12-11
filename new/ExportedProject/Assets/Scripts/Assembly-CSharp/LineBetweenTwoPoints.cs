using System;
using UnityEngine;
using UnityEngine.Rendering;

public class LineBetweenTwoPoints : MonoBehaviour
{
	public bool hasSpheres = true;

	public bool hasLights;

	public Light point1Light;

	public Light point2Light;

	public float lightRadius = 5f;

	public float lightIntensity = 1f;

	private float currentLightIntensity;

	private float hitFlashTimer;

	private float hitFlashIntensity;

	public bool hasParticles;

	public ParticleSystem point1Particles;

	private ParticleSystem point2Particles;

	private ParticleSystemRenderer[] particle1Renderers;

	private ParticleSystemRenderer[] particle2Renderers;

	private ParticleSystem[] particle1Systems;

	private ParticleSystem[] particle2Systems;

	private GameObject line;

	private GameObject sphere1;

	private GameObject sphere2;

	private Color lineColor = Color.white;

	private LineRenderer lineRenderer;

	private Vector3 pointA;

	private Vector3 pointB;

	private float lineRenderLifetime;

	private bool initialized;

	private int lineSegments = 10;

	public float baseWidth = 0.05f;

	public float baseWidthOscillation = 0.025f;

	private Vector3[] scrambleOffsets;

	private float introProgress;

	public float animationDuration = 0.1f;

	private Vector3 lastPoint1;

	private Vector3 lastPoint2;

	private bool wasDrawnLastFrame;

	private bool drawnThisFrame;

	public void SetColor(Color color)
	{
		lineColor = color;
		if (initialized)
		{
			ApplyColor();
		}
	}

	private void ApplyColor()
	{
		if (!lineRenderer)
		{
			return;
		}
		lineRenderer.material.SetColor("_EmissionColor", lineColor);
		lineRenderer.material.SetColor("_Color", lineColor);
		lineRenderer.material.SetColor("_AlbedoColor", lineColor);
		if ((bool)sphere1)
		{
			sphere1.GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", lineColor);
			sphere1.GetComponent<MeshRenderer>().material.SetColor("_Color", lineColor);
			sphere1.GetComponent<MeshRenderer>().material.SetColor("_AlbedoColor", lineColor);
		}
		if ((bool)sphere2)
		{
			sphere2.GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", lineColor);
			sphere2.GetComponent<MeshRenderer>().material.SetColor("_Color", lineColor);
			sphere2.GetComponent<MeshRenderer>().material.SetColor("_AlbedoColor", lineColor);
		}
		if (hasLights)
		{
			if ((bool)point1Light)
			{
				point1Light.color = lineColor;
			}
			if ((bool)point2Light)
			{
				point2Light.color = lineColor;
			}
		}
		if (!hasParticles)
		{
			return;
		}
		if (particle1Renderers != null)
		{
			ParticleSystemRenderer[] array = particle1Renderers;
			foreach (ParticleSystemRenderer particleSystemRenderer in array)
			{
				if ((bool)particleSystemRenderer.material)
				{
					particleSystemRenderer.material.SetColor("_EmissionColor", lineColor);
					particleSystemRenderer.material.SetColor("_Color", lineColor);
					particleSystemRenderer.material.SetColor("_AlbedoColor", lineColor);
				}
				if ((bool)particleSystemRenderer.trailMaterial)
				{
					particleSystemRenderer.trailMaterial.SetColor("_EmissionColor", lineColor);
					particleSystemRenderer.trailMaterial.SetColor("_Color", lineColor);
					particleSystemRenderer.trailMaterial.SetColor("_AlbedoColor", lineColor);
				}
			}
		}
		if (particle2Renderers != null)
		{
			ParticleSystemRenderer[] array = particle2Renderers;
			foreach (ParticleSystemRenderer particleSystemRenderer2 in array)
			{
				if ((bool)particleSystemRenderer2.material)
				{
					particleSystemRenderer2.material.SetColor("_EmissionColor", lineColor);
					particleSystemRenderer2.material.SetColor("_Color", lineColor);
					particleSystemRenderer2.material.SetColor("_AlbedoColor", lineColor);
				}
				if ((bool)particleSystemRenderer2.trailMaterial)
				{
					particleSystemRenderer2.trailMaterial.SetColor("_EmissionColor", lineColor);
					particleSystemRenderer2.trailMaterial.SetColor("_Color", lineColor);
					particleSystemRenderer2.trailMaterial.SetColor("_AlbedoColor", lineColor);
				}
			}
		}
		ParticleSystem[] array2;
		if (particle1Systems != null)
		{
			array2 = particle1Systems;
			foreach (ParticleSystem obj in array2)
			{
				ParticleSystem.MainModule main = obj.main;
				main.startColor = lineColor;
				ParticleSystem.TrailModule trails = obj.trails;
				if (trails.enabled)
				{
					trails.colorOverTrail = lineColor;
				}
			}
		}
		if (particle2Systems == null)
		{
			return;
		}
		array2 = particle2Systems;
		foreach (ParticleSystem obj2 in array2)
		{
			ParticleSystem.MainModule main2 = obj2.main;
			main2.startColor = lineColor;
			ParticleSystem.TrailModule trails2 = obj2.trails;
			if (trails2.enabled)
			{
				trails2.colorOverTrail = lineColor;
			}
		}
	}

	private void Start()
	{
		Transform transform = base.transform.Find("Line");
		if ((bool)transform)
		{
			line = transform.gameObject;
		}
		Transform transform2 = base.transform.Find("Sphere1");
		if ((bool)transform2)
		{
			sphere1 = transform2.gameObject;
		}
		Transform transform3 = base.transform.Find("Sphere2");
		if ((bool)transform3)
		{
			sphere2 = transform3.gameObject;
		}
		if ((bool)line)
		{
			lineRenderer = line.GetComponent<LineRenderer>();
			line.SetActive(value: false);
			lineRenderer.positionCount = lineSegments;
			lineRenderer.enabled = false;
		}
		scrambleOffsets = new Vector3[lineSegments];
		GenerateScrambleOffsets();
		if ((bool)sphere1)
		{
			sphere1.GetComponent<MeshRenderer>().enabled = false;
		}
		if ((bool)sphere2)
		{
			sphere2.GetComponent<MeshRenderer>().enabled = false;
		}
		if (hasLights)
		{
			if ((bool)point1Light)
			{
				point1Light.range = lightRadius;
				point1Light.intensity = 0f;
				point1Light.enabled = false;
			}
			if ((bool)point2Light)
			{
				point2Light.range = lightRadius;
				point2Light.intensity = 0f;
				point2Light.enabled = false;
			}
		}
		if (hasParticles && (bool)point1Particles)
		{
			particle1Renderers = point1Particles.GetComponentsInChildren<ParticleSystemRenderer>(includeInactive: true);
			particle1Systems = point1Particles.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
			point1Particles.Stop(withChildren: true);
			GameObject gameObject = UnityEngine.Object.Instantiate(point1Particles.gameObject, base.transform);
			point2Particles = gameObject.GetComponent<ParticleSystem>();
			particle2Renderers = gameObject.GetComponentsInChildren<ParticleSystemRenderer>(includeInactive: true);
			particle2Systems = gameObject.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
			point2Particles.Stop(withChildren: true);
			InstantiateParticleMaterials(particle1Renderers);
			InstantiateParticleMaterials(particle2Renderers);
		}
		ApplyColor();
		if (!hasSpheres)
		{
			UnityEngine.Object.Destroy(sphere1);
			UnityEngine.Object.Destroy(sphere2);
		}
		initialized = true;
	}

	private void Update()
	{
		if ((bool)lineRenderer && lineRenderer.enabled)
		{
			float num = 2f;
			lineRenderer.material.mainTextureOffset = new Vector2(Time.time * num, 0f);
			if ((bool)sphere1)
			{
				sphere1.GetComponent<MeshRenderer>().material.mainTextureOffset = new Vector2(Time.time * num, 0f);
			}
			if ((bool)sphere2)
			{
				sphere2.GetComponent<MeshRenderer>().material.mainTextureOffset = new Vector2(Time.time * num, 0f);
			}
			if (lineRenderLifetime <= 0f)
			{
				lineRenderer.enabled = false;
				lineRenderer.gameObject.SetActive(value: false);
				if ((bool)sphere1)
				{
					sphere1.GetComponent<MeshRenderer>().enabled = false;
				}
				if ((bool)sphere2)
				{
					sphere2.GetComponent<MeshRenderer>().enabled = false;
				}
				StopLightsAndParticles();
			}
			else
			{
				lineRenderLifetime -= Time.deltaTime;
			}
		}
		UpdateLightAnimation();
	}

	private void UpdateLightAnimation()
	{
		if (!hasLights)
		{
			return;
		}
		bool flag = drawnThisFrame || lineRenderer.enabled;
		float num = (flag ? lightIntensity : 0f);
		currentLightIntensity = Mathf.Lerp(currentLightIntensity, num, Time.deltaTime * 10f);
		float intensity = currentLightIntensity * introProgress;
		if ((bool)point1Light)
		{
			point1Light.enabled = flag || currentLightIntensity > 0.01f;
			point1Light.intensity = intensity;
		}
		if ((bool)point2Light)
		{
			point2Light.enabled = flag || currentLightIntensity > 0.01f;
			point2Light.intensity = intensity;
		}
		if (hitFlashTimer > 0f)
		{
			if ((bool)point2Light)
			{
				point2Light.enabled = true;
				point2Light.intensity = hitFlashIntensity;
			}
			hitFlashTimer -= Time.deltaTime;
		}
	}

	private void StartLightsAndParticles(Vector3 point1, Vector3 point2)
	{
		if (hasLights)
		{
			if ((bool)point1Light)
			{
				point1Light.transform.position = point1;
				point1Light.enabled = true;
			}
			if ((bool)point2Light)
			{
				point2Light.transform.position = point2;
				point2Light.enabled = true;
			}
		}
		if (!hasParticles)
		{
			return;
		}
		if ((bool)point1Particles)
		{
			point1Particles.transform.position = point1;
			point1Particles.transform.LookAt(point2);
			if (!point1Particles.isPlaying)
			{
				point1Particles.Play(withChildren: true);
			}
		}
		if ((bool)point2Particles)
		{
			point2Particles.transform.position = point2;
			point2Particles.transform.LookAt(point1);
			if (!point2Particles.isPlaying)
			{
				point2Particles.Play(withChildren: true);
			}
		}
	}

	private void UpdateLightsAndParticlesPositions(Vector3 point1, Vector3 point2)
	{
		if (hasLights)
		{
			if ((bool)point1Light)
			{
				point1Light.transform.position = point1;
			}
			if ((bool)point2Light)
			{
				point2Light.transform.position = point2;
			}
		}
		if (hasParticles)
		{
			if ((bool)point1Particles)
			{
				point1Particles.transform.position = point1;
				point1Particles.transform.LookAt(point2);
			}
			if ((bool)point2Particles)
			{
				point2Particles.transform.position = point2;
				point2Particles.transform.LookAt(point1);
			}
		}
	}

	private void InstantiateParticleMaterials(ParticleSystemRenderer[] renderers)
	{
		if (renderers == null)
		{
			return;
		}
		foreach (ParticleSystemRenderer particleSystemRenderer in renderers)
		{
			if ((bool)particleSystemRenderer.sharedMaterial)
			{
				particleSystemRenderer.material = new Material(particleSystemRenderer.sharedMaterial);
			}
			if ((bool)particleSystemRenderer.trailMaterial)
			{
				particleSystemRenderer.trailMaterial = new Material(particleSystemRenderer.trailMaterial);
			}
		}
	}

	private void StopLightsAndParticles()
	{
		if (hasParticles)
		{
			if ((bool)point1Particles && point1Particles.isPlaying)
			{
				point1Particles.Stop();
			}
			if ((bool)point2Particles && point2Particles.isPlaying)
			{
				point2Particles.Stop();
			}
		}
	}

	private void LateUpdate()
	{
		if (wasDrawnLastFrame && !drawnThisFrame && lastPoint1 != Vector3.zero)
		{
			CreateOutroCopy(lastPoint1, lastPoint2);
			StopLightsAndParticles();
		}
		wasDrawnLastFrame = drawnThisFrame;
		drawnThisFrame = false;
	}

	public void DrawLine(Vector3 point1, Vector3 point2)
	{
		drawnThisFrame = true;
		introProgress = 1f;
		lineRenderer.gameObject.SetActive(value: true);
		lineRenderer.enabled = true;
		if ((bool)sphere1)
		{
			sphere1.GetComponent<MeshRenderer>().enabled = true;
			sphere1.transform.position = point1;
		}
		if ((bool)sphere2)
		{
			sphere2.GetComponent<MeshRenderer>().enabled = true;
			sphere2.transform.position = point2;
		}
		float num = 2f;
		if ((bool)sphere1)
		{
			sphere1.transform.localScale = new Vector3(lineRenderer.startWidth * num, lineRenderer.startWidth * num, lineRenderer.startWidth * num);
		}
		if ((bool)sphere2)
		{
			sphere2.transform.localScale = new Vector3(lineRenderer.endWidth * num, lineRenderer.endWidth * num, lineRenderer.endWidth * num);
		}
		lineRenderer.SetPosition(0, point1);
		lineRenderer.SetPosition(1, point2);
		lineRenderLifetime = 0.01f;
		StartLightsAndParticles(point1, point2);
	}

	private void GenerateScrambleOffsets()
	{
		if (scrambleOffsets == null)
		{
			scrambleOffsets = new Vector3[lineSegments];
		}
		for (int i = 0; i < lineSegments; i++)
		{
			scrambleOffsets[i] = new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f));
		}
	}

	public void DrawLineAnimated(Vector3 point1, Vector3 point2)
	{
		if (!wasDrawnLastFrame && !drawnThisFrame)
		{
			introProgress = 0f;
			lineRenderer.startWidth = 0f;
			lineRenderer.endWidth = 0f;
			GenerateScrambleOffsets();
			StartLightsAndParticles(point1, point2);
		}
		drawnThisFrame = true;
		lineRenderer.gameObject.SetActive(value: true);
		lineRenderer.enabled = true;
		lineRenderer.positionCount = lineSegments;
		lastPoint1 = point1;
		lastPoint2 = point2;
		float num = 1f - introProgress;
		float num2 = introProgress;
		for (int i = 0; i < lineSegments; i++)
		{
			float num3 = (float)i / (float)(lineSegments - 1);
			Vector3 vector = Vector3.Lerp(point1, point2, num3);
			float num4 = Mathf.Sin(num3 * MathF.PI);
			Vector3 vector2 = scrambleOffsets[i] * num4 * num * 0.15f;
			lineRenderer.SetPosition(i, vector + vector2);
		}
		float num5 = baseWidth * num2;
		float num6 = baseWidthOscillation * num2;
		lineRenderer.startWidth = num5 + Mathf.Sin(Time.time * 5f) * num6;
		lineRenderer.endWidth = num5 + Mathf.Cos(Time.time * 5f) * num6;
		if ((bool)sphere1)
		{
			sphere1.GetComponent<MeshRenderer>().enabled = true;
			sphere1.transform.position = point1;
			float num7 = lineRenderer.startWidth * 2f;
			sphere1.transform.localScale = new Vector3(num7, num7, num7);
		}
		if ((bool)sphere2)
		{
			sphere2.GetComponent<MeshRenderer>().enabled = true;
			sphere2.transform.position = point2;
			float num8 = lineRenderer.endWidth * 2f;
			sphere2.transform.localScale = new Vector3(num8, num8, num8);
		}
		UpdateLightsAndParticlesPositions(point1, point2);
		lineRenderLifetime = 0.01f;
		if (introProgress < 1f)
		{
			introProgress += Time.deltaTime / animationDuration;
			if (introProgress > 1f)
			{
				introProgress = 1f;
			}
		}
	}

	public void DrawLineLightning(Vector3 _point1, Vector3 _point2, float _width, float _flashIntensity, float _seed)
	{
		DrawLineAnimated(_point1, _point2);
		lineRenderer.startWidth = _width;
		lineRenderer.endWidth = _width * 0.65f;
		if ((bool)sphere1)
		{
			sphere1.transform.localScale = Vector3.one * (_width * 2f);
		}
		if ((bool)sphere2)
		{
			sphere2.transform.localScale = Vector3.one * (_width * 1.3f);
		}
		DrawLightningArc(lineRenderer, _point1, _point2, _seed);
		hitFlashIntensity = _flashIntensity;
		hitFlashTimer = 0.1f;
	}

	public static void DrawLightningArc(LineRenderer _line, Vector3 _point1, Vector3 _point2, float _seed, float _amount = 1f)
	{
		Vector3 vector = _point2 - _point1;
		Vector3 normalized = vector.normalized;
		Vector3 vector2 = Vector3.Cross(normalized, Vector3.up);
		if (vector2.sqrMagnitude < 0.001f)
		{
			vector2 = Vector3.Cross(normalized, Vector3.right);
		}
		vector2.Normalize();
		Vector3 normalized2 = Vector3.Cross(vector2, normalized).normalized;
		float magnitude = vector.magnitude;
		float num = Mathf.Min(magnitude * 0.2f, 0.65f);
		float num2 = Mathf.Min(magnitude * 0.12f, 0.28f);
		float num3 = Mathf.Floor(Time.time * 45f);
		for (int i = 0; i < _line.positionCount; i++)
		{
			float num4 = (float)i / (float)(_line.positionCount - 1);
			float num5 = Mathf.Sin(num4 * MathF.PI);
			float num6 = Mathf.PerlinNoise(_seed + (float)i * 13.7f, num3 * 1.73f) * 2f - 1f;
			float num7 = Mathf.PerlinNoise(_seed + (float)i * 7.3f + 91f, num3 * 2.17f) * 2f - 1f;
			Vector3 vector3 = (vector2 * (num6 * num2) + normalized2 * (num + num7 * num2)) * num5;
			_line.SetPosition(i, Vector3.Lerp(_point1, _point2, num4) + vector3 * _amount);
		}
	}

	public void TriggerPointSwitch()
	{
		if (lastPoint1 != Vector3.zero)
		{
			CreateOutroCopy(lastPoint1, lastPoint2);
		}
		introProgress = 0f;
		GenerateScrambleOffsets();
	}

	private void CreateOutroCopy(Vector3 point1, Vector3 point2)
	{
		GameObject gameObject = new GameObject("BeamOutroCopy");
		gameObject.transform.position = Vector3.zero;
		LineRenderer lineRenderer = gameObject.AddComponent<LineRenderer>();
		lineRenderer.positionCount = lineSegments;
		lineRenderer.material = new Material(this.lineRenderer.material);
		lineRenderer.startWidth = this.lineRenderer.startWidth;
		lineRenderer.endWidth = this.lineRenderer.endWidth;
		lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
		lineRenderer.receiveShadows = false;
		for (int i = 0; i < lineSegments; i++)
		{
			float t = (float)i / (float)(lineSegments - 1);
			lineRenderer.SetPosition(i, Vector3.Lerp(point1, point2, t));
		}
		GameObject gameObject2 = null;
		GameObject gameObject3 = null;
		if (hasSpheres && (bool)sphere1 && (bool)sphere2)
		{
			gameObject2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			gameObject2.transform.position = point1;
			gameObject2.transform.localScale = sphere1.transform.localScale;
			MeshRenderer component = gameObject2.GetComponent<MeshRenderer>();
			component.material = new Material(sphere1.GetComponent<MeshRenderer>().material);
			component.shadowCastingMode = ShadowCastingMode.Off;
			component.receiveShadows = false;
			UnityEngine.Object.Destroy(gameObject2.GetComponent<Collider>());
			gameObject3 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			gameObject3.transform.position = point2;
			gameObject3.transform.localScale = sphere2.transform.localScale;
			MeshRenderer component2 = gameObject3.GetComponent<MeshRenderer>();
			component2.material = new Material(sphere2.GetComponent<MeshRenderer>().material);
			component2.shadowCastingMode = ShadowCastingMode.Off;
			component2.receiveShadows = false;
			UnityEngine.Object.Destroy(gameObject3.GetComponent<Collider>());
		}
		Light light = null;
		Light light2 = null;
		if (hasLights && (bool)point1Light && (bool)point2Light)
		{
			GameObject obj = new GameObject("OutroLight1");
			obj.transform.position = point1;
			light = obj.AddComponent<Light>();
			light.color = lineColor;
			light.range = lightRadius;
			light.intensity = currentLightIntensity;
			light.shadows = LightShadows.None;
			GameObject obj2 = new GameObject("OutroLight2");
			obj2.transform.position = point2;
			light2 = obj2.AddComponent<Light>();
			light2.color = lineColor;
			light2.range = lightRadius;
			light2.intensity = currentLightIntensity;
			light2.shadows = LightShadows.None;
		}
		gameObject.AddComponent<BeamOutroAnimator>().Initialize(lineRenderer, point1, point2, lineSegments, baseWidth, baseWidthOscillation, gameObject2, gameObject3, light, light2, animationDuration);
	}
}
