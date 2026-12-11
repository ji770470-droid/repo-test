using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

public class ExtractionHalloweenBeams : MonoBehaviour
{
	public Transform visualRoot;

	public Transform[] poles;

	public ExtractionHalloweenPillars pillars;

	public float firstLevelHeight = 1.8f;

	[FormerlySerializedAs("tenthLevelHeight")]
	public float fifteenthLevelHeight = 5.48f;

	public Material beamMaterial;

	public float beamWidth = 0.06f;

	public Color orangeColor = new Color(1f, 0.42f, 0.015f);

	public Color yellowColor = new Color(1f, 0.9f, 0.03f);

	public Color purpleColor = new Color(0.75f, 0.015f, 0.35f);

	public Color redColor = new Color(1f, 0.015f, 0.01f);

	public float tubeTargetHeight = 15f;

	public GameObject scanElectricityPrefab;

	public EnemySpinnyParticle acceptedParticlesPrefab;

	public float acceptedParticlesLifetime = 6f;

	public ParticleSystem vehicleDriftParticles;

	public float regularSparksPerSecond = 1.5f;

	public float scanningSparksPerSecond = 12f;

	public float beamLightRange = 1.5f;

	public float beamLightIntensity = 0.6f;

	public float focusLightRange = 3f;

	public float focusLightIntensity = 1.2f;

	private ParticleSystem moonStateParticles;

	private Light focusLight;

	private Vector3 focusLightVelocity;

	private bool focusLightPositionSet;

	private readonly Light[] originLights = new Light[4];

	private readonly Light[] targetLights = new Light[4];

	private ParticleSystem[] originSparks;

	private ParticleSystem[] contactSparks;

	private readonly float[] originSparkAmounts = new float[4];

	private readonly float[] contactSparkAmounts = new float[4];

	private MaterialPropertyBlock beamProperties;

	private Vector4 beamTextureTransform;

	private readonly Vector3[] poleTops = new Vector3[4];

	private LineRenderer[] beams;

	private float warningAmount;

	private float revealAmount = 1f;

	private bool pillarsRevealed;

	private Transform extractionTube;

	private Vector3 floorCenter;

	private Vector3 scanPoint;

	private Vector3 summonStartPoint;

	private Vector3 summonStartFocusPoint;

	private readonly Vector3[] scanTargets = new Vector3[4];

	private readonly Vector3[] summonStartPoints = new Vector3[4];

	private readonly Transform[] scanElectricityPoints = new Transform[4];

	private readonly ParticleSystem[][] scanElectricityParticles = new ParticleSystem[4][];

	internal Vector3 CrossingPoint => scanPoint;

	internal float TowerHeight { get; private set; }

	internal float SummonRiseProgress => Mathf.InverseLerp(floorCenter.y, TubePoint().y, scanPoint.y);

	internal bool ScanElectricityActive { get; private set; }

	internal void Setup(BoxCollider _floor, Transform _tube, int _level)
	{
		extractionTube = _tube;
		floorCenter = _floor.transform.TransformPoint(_floor.center + Vector3.up * (_floor.size.y * 0.5f));
		scanPoint = floorCenter;
		TowerHeight = Mathf.Lerp(firstLevelHeight, fifteenthLevelHeight, Mathf.Clamp01((float)(_level - 1) / 14f));
		float towerHeight = TowerHeight;
		towerHeight = Mathf.Max(0.1f, towerHeight - (poles[0].TransformPoint(Vector3.down * 0.5f).y - floorCenter.y));
		for (int i = 0; i < 4; i++)
		{
			Transform obj = poles[i];
			Vector3 vector = obj.TransformPoint(Vector3.down * 0.5f);
			obj.position = vector + Vector3.up * (towerHeight * 0.5f);
			obj.localScale = new Vector3(pillars.pillarWidth, towerHeight, pillars.pillarWidth);
			poleTops[i] = vector + Vector3.up * towerHeight;
		}
		pillars.Setup(poles, visualRoot, towerHeight);
		for (int j = 0; j < poleTops.Length; j++)
		{
			poleTops[j] = pillars.BeamOrigin(j);
		}
		beamProperties = new MaterialPropertyBlock();
		Vector2 mainTextureScale = beamMaterial.mainTextureScale;
		Vector2 mainTextureOffset = beamMaterial.mainTextureOffset;
		beamTextureTransform = new Vector4(mainTextureScale.x, mainTextureScale.y, mainTextureOffset.x, mainTextureOffset.y);
		beams = new LineRenderer[poleTops.Length];
		for (int k = 0; k < beams.Length; k++)
		{
			beams[k] = CreateBeam("beam " + (k + 1));
		}
		SparksSetup();
		focusLight = LightCreate("beam focus light");
		focusLight.shadows = LightShadows.Soft;
		focusLight.renderMode = LightRenderMode.ForcePixel;
		ScanElectricitySetup();
		SetVisible(_visible: false);
	}

	private LineRenderer CreateBeam(string _name)
	{
		GameObject obj = new GameObject(_name);
		obj.transform.SetParent(visualRoot, worldPositionStays: false);
		LineRenderer lineRenderer = obj.AddComponent<LineRenderer>();
		lineRenderer.sharedMaterial = beamMaterial;
		lineRenderer.positionCount = 10;
		lineRenderer.widthMultiplier = beamWidth;
		lineRenderer.useWorldSpace = true;
		lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
		lineRenderer.receiveShadows = false;
		lineRenderer.numCapVertices = 2;
		lineRenderer.textureMode = LineTextureMode.Stretch;
		return lineRenderer;
	}

	internal Vector3 PoleTop(int _index)
	{
		return poleTops[_index];
	}

	internal void SetVisible(bool _visible)
	{
		_visible = _visible && base.isActiveAndEnabled;
		if (!_visible)
		{
			FocusLightClear();
		}
		if (_visible)
		{
			pillarsRevealed = true;
		}
		if (!_visible && base.isActiveAndEnabled && pillarsRevealed && !pillars.IsRetired)
		{
			RewardTick();
			_visible = pillars.RemainingCount > 0;
		}
		if ((bool)visualRoot && visualRoot.gameObject.activeSelf != _visible)
		{
			if (!_visible)
			{
				SparksClear();
				ScanElectricityClear();
			}
			visualRoot.gameObject.SetActive(_visible);
		}
	}

	internal void Tick(bool _warning, Collider _scanCollider, float _progress, Vector3? _warningPoint = null)
	{
		if (beams == null)
		{
			return;
		}
		if (pillars.RemainingCount == 0)
		{
			RewardTick();
			return;
		}
		revealAmount = Mathf.MoveTowards(revealAmount, 1f, Time.deltaTime * 4f);
		warningAmount = Mathf.MoveTowards(warningAmount, _warning ? 1f : 0f, Time.deltaTime * 8f);
		float t = Mathf.PerlinNoise(Time.time * 0.65f, 6.17f);
		Color color = Color.Lerp(orangeColor, yellowColor, t);
		Color color2 = Color.Lerp(purpleColor, redColor, Mathf.Lerp(0.95f, 1f, Mathf.PerlinNoise(Time.time * 2.3f, 18.2f)));
		Color color3 = Color.Lerp(color, color2, warningAmount);
		bool flag = (bool)_scanCollider && !_warning;
		bool flag2 = _warning && _warningPoint.HasValue;
		Vector3 zero = Vector3.zero;
		if (flag)
		{
			for (int i = 0; i < scanTargets.Length; i++)
			{
				scanTargets[i] = ScanTarget(_scanCollider, _progress, i);
				zero += scanTargets[i];
			}
			scanPoint = zero / scanTargets.Length;
		}
		else if (flag2)
		{
			scanPoint = _warningPoint.Value;
		}
		else
		{
			scanPoint = (pillars.BeamOrigin(0) + pillars.BeamOrigin(2)) * 0.5f;
		}
		ScanElectricityTick(flag);
		float num = revealAmount;
		if (flag)
		{
			float t2 = Mathf.Clamp01(Mathf.Min(_progress, 1f - _progress) / 0.2f);
			num *= Mathf.SmoothStep(0f, 1f, t2);
		}
		FocusLightTick(flag ? _scanCollider.bounds.center : scanPoint, color3, num);
		for (int j = 0; j < beams.Length; j++)
		{
			LineRenderer lineRenderer = beams[j];
			lineRenderer.enabled = (flag | flag2) || j < 2;
			if (!lineRenderer.enabled)
			{
				originLights[j].enabled = false;
				targetLights[j].enabled = false;
				SparkEmit(originSparks[j], originSparkAmounts, j, pillars.BeamOrigin(j), pillars.BeamOrigin((j + 2) % poleTops.Length) - pillars.BeamOrigin(j), color3, regularSparksPerSecond);
				contactSparkAmounts[j] = 0f;
				continue;
			}
			Vector3 vector = (flag ? scanTargets[j] : pillars.BeamOrigin((j + 2) % poleTops.Length));
			if (flag2)
			{
				vector = scanPoint;
			}
			Vector3 vector2 = pillars.BeamOrigin(j);
			Draw(lineRenderer, vector2, vector, color3, j, num, warningAmount, flag);
			SparksTick(j, vector2, vector, color3, flag ? _scanCollider : null);
		}
	}

	private Vector3 ScanTarget(Collider _collider, float _progress, int _index)
	{
		Vector3 vector = PhysGrabScanPoint.Get(_collider, _progress + (float)_index * 0.125f, _useBoundsFallback: true);
		Vector3 vector2 = pillars.BeamOrigin(_index);
		Vector3 vector3 = vector - vector2;
		if (_collider.Raycast(new Ray(vector2, vector3.normalized), out var hitInfo, vector3.magnitude + 0.05f))
		{
			return hitInfo.point + hitInfo.normal * 0.015f;
		}
		return _collider.ClosestPoint(vector2);
	}

	internal void SummonStart()
	{
		SparksClear();
		summonStartPoint = scanPoint;
		summonStartFocusPoint = focusLight.transform.position;
		for (int i = 0; i < summonStartPoints.Length; i++)
		{
			summonStartPoints[i] = scanTargets[i];
		}
		warningAmount = 0f;
	}

	internal void SummonGatherTick(float _progress)
	{
		Vector3 target = Vector3.Lerp(summonStartPoint, floorCenter, Mathf.SmoothStep(0f, 1f, _progress));
		SummonDraw(target, 1f, 0f, 0f, _scanElectricity: true, Mathf.SmoothStep(0f, 1f, _progress));
	}

	internal void SummonRiseTick(float _progress)
	{
		Vector3 target = Vector3.Lerp(floorCenter, TubePoint(), _progress * _progress * _progress);
		SummonDraw(target, 1f, 0f, 0f, _scanElectricity: true, 1f, Mathf.Lerp(1f, 5f, Mathf.SmoothStep(0f, 1f, _progress)), Mathf.Lerp(1f, 2f, Mathf.SmoothStep(0f, 1f, _progress)));
	}

	internal void SummonFlashTick()
	{
		SummonDraw(TubePoint(), 6f, 2.5f, 1f, _scanElectricity: true, 1f, 5f, 3f);
	}

	internal void SummonFadeTick(float _progress)
	{
		float num = 1f - _progress;
		SummonDraw(TubePoint(), 6f * num * num, 2.5f * num, num, _scanElectricity: false, 1f, 5f, 3f);
	}

	internal void RewardTick()
	{
		FocusLightClear();
		SparksClear();
		ScanElectricityClear();
		revealAmount = 0f;
		for (int i = 0; i < beams.Length; i++)
		{
			originLights[i].enabled = false;
			targetLights[i].enabled = false;
			LineRenderer obj = beams[i];
			obj.widthMultiplier = 0f;
			obj.enabled = false;
		}
	}

	private Vector3 TubePoint()
	{
		return extractionTube.position + Vector3.up * tubeTargetHeight;
	}

	private void SummonDraw(Vector3 _target, float _width, float _electricity, float _brightness, bool _scanElectricity = true, float _gatherProgress = 1f, float _lightRangeMultiplier = 1f, float _lightIntensityMultiplier = 1f)
	{
		scanPoint = _target;
		Color color = Color.Lerp(orangeColor, yellowColor, Mathf.PerlinNoise(Time.time * 0.65f, 6.17f));
		if (SemiFunc.Photosensitivity())
		{
			_brightness = 0f;
			_width = Mathf.Min(_width, 1f);
		}
		Color color2 = Color.Lerp(color, new Color(4f, 3.5f, 1.5f, 1f), _brightness);
		for (int i = 0; i < beams.Length; i++)
		{
			LineRenderer lineRenderer = beams[i];
			lineRenderer.enabled = true;
			Vector3 vector = _target;
			if (_gatherProgress < 1f)
			{
				vector = Vector3.Lerp(summonStartPoints[i], floorCenter, _gatherProgress);
			}
			scanTargets[i] = vector;
			Draw(lineRenderer, pillars.BeamOrigin(i), vector, color2, i, _width, _electricity);
			if (_width > 0f)
			{
				SparkEmit(originSparks[i], originSparkAmounts, i, pillars.BeamOrigin(i), vector - pillars.BeamOrigin(i), color2, regularSparksPerSecond * Mathf.Clamp01(_width));
			}
		}
		Vector3 zero = Vector3.zero;
		Vector3[] array = scanTargets;
		foreach (Vector3 vector2 in array)
		{
			zero += vector2;
		}
		zero = zero / scanTargets.Length + (summonStartFocusPoint - summonStartPoint) * (1f - _gatherProgress);
		FocusLightTick(zero, color2, _width, _smooth: false);
		focusLight.range *= _lightRangeMultiplier;
		if (!SemiFunc.Photosensitivity())
		{
			focusLight.intensity *= _lightIntensityMultiplier;
		}
		ScanElectricityTick(_scanElectricity);
	}

	internal void ValuableAccepted(Vector3 _position, float _scale)
	{
		EnemySpinnyParticle enemySpinnyParticle = Object.Instantiate(acceptedParticlesPrefab, _position, Quaternion.identity, visualRoot);
		enemySpinnyParticle.transform.localScale *= Mathf.Clamp(_scale, 0.75f, 2f);
		ParticleSystem[] componentsInChildren = enemySpinnyParticle.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			ParticleSystem.MainModule main = componentsInChildren[i].main;
			main.scalingMode = ParticleSystemScalingMode.Hierarchy;
		}
		enemySpinnyParticle.playOnStart = true;
		Object.Destroy(enemySpinnyParticle.gameObject, Mathf.Max(0.1f, acceptedParticlesLifetime));
	}

	private void SparksSetup()
	{
		ParticleSystem component = vehicleDriftParticles.transform.Find("Particles Drifting (1)").GetComponent<ParticleSystem>();
		originSparks = new ParticleSystem[poleTops.Length];
		contactSparks = new ParticleSystem[poleTops.Length];
		for (int i = 0; i < poleTops.Length; i++)
		{
			originLights[i] = LightCreate("beam origin light " + (i + 1));
			targetLights[i] = LightCreate("beam target light " + (i + 1));
			originSparks[i] = SparkCreate(component, "beam origin sparks " + (i + 1));
			contactSparks[i] = SparkCreate(component, "beam contact sparks " + (i + 1));
		}
	}

	private ParticleSystem SparkCreate(ParticleSystem _source, string _name)
	{
		ParticleSystem particleSystem = Object.Instantiate(_source, visualRoot);
		particleSystem.name = _name;
		particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		particleSystem.transform.localScale = Vector3.one;
		ParticleSystem.MainModule main = particleSystem.main;
		main.playOnAwake = false;
		main.simulationSpace = ParticleSystemSimulationSpace.World;
		main.startSpeedMultiplier *= 0.5f;
		main.startLifetimeMultiplier *= 2f;
		main.maxParticles = 24;
		ParticleSystem.EmissionModule emission = particleSystem.emission;
		emission.enabled = false;
		ParticleSystem.ShapeModule shape = particleSystem.shape;
		shape.shapeType = ParticleSystemShapeType.Cone;
		shape.angle = 35f;
		shape.radius = 0.025f;
		shape.position = Vector3.zero;
		shape.rotation = Vector3.zero;
		shape.scale = Vector3.one;
		ParticleSystem.TrailModule trails = particleSystem.trails;
		trails.minVertexDistance = 0.025f;
		trails.widthOverTrailMultiplier *= 4f;
		ParticleSystem.CollisionModule collision = particleSystem.collision;
		collision.colliderForce = 0f;
		collision.sendCollisionMessages = false;
		return particleSystem;
	}

	private void SparksTick(int _index, Vector3 _origin, Vector3 _target, Color _color, Collider _scanCollider)
	{
		float rate = (_scanCollider ? scanningSparksPerSecond : regularSparksPerSecond);
		SparkEmit(originSparks[_index], originSparkAmounts, _index, _origin, _target - _origin, _color, rate);
		Vector3 vector = _target - _origin;
		RaycastHit hitInfo2;
		if ((bool)_scanCollider)
		{
			if (_scanCollider.Raycast(new Ray(_origin, vector.normalized), out var hitInfo, vector.magnitude + 0.05f))
			{
				SparkEmit(contactSparks[_index], contactSparkAmounts, _index, hitInfo.point + hitInfo.normal * 0.05f, hitInfo.normal, _color, rate);
			}
			else
			{
				contactSparkAmounts[_index] = 0f;
			}
		}
		else if (Physics.SphereCast(_origin, beamWidth * 0.5f, vector.normalized, out hitInfo2, vector.magnitude, SemiFunc.LayerMaskGetPhysGrabObject(), QueryTriggerInteraction.Ignore) && (bool)hitInfo2.collider.GetComponentInParent<ValuableObject>())
		{
			SparkEmit(contactSparks[_index], contactSparkAmounts, _index, hitInfo2.point + hitInfo2.normal * 0.05f, hitInfo2.normal, _color, rate);
		}
		else
		{
			contactSparkAmounts[_index] = 0f;
		}
	}

	private void SparkEmit(ParticleSystem _sparks, float[] _amounts, int _index, Vector3 _position, Vector3 _direction, Color _color, float _rate)
	{
		Quaternion rotation = ((_direction.sqrMagnitude > 0.0001f) ? Quaternion.LookRotation(_direction.normalized) : Quaternion.identity);
		_sparks.transform.SetPositionAndRotation(_position, rotation);
		_amounts[_index] += Mathf.Max(0f, _rate) * Mathf.Min(Time.deltaTime, 0.1f);
		int num = Mathf.FloorToInt(_amounts[_index]);
		if (num != 0)
		{
			_amounts[_index] -= num;
			if (!_sparks.isPlaying)
			{
				_sparks.Play(withChildren: false);
			}
			ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
			{
				startColor = _color
			};
			_sparks.Emit(emitParams, Mathf.Min(num, 4));
		}
	}

	private void ScanElectricitySetup()
	{
		for (int i = 0; i < scanElectricityPoints.Length; i++)
		{
			GameObject gameObject = Object.Instantiate(scanElectricityPrefab, visualRoot);
			scanElectricityPoints[i] = gameObject.transform;
			scanElectricityParticles[i] = gameObject.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
			ParticleSystem[] array = scanElectricityParticles[i];
			foreach (ParticleSystem obj in array)
			{
				ParticleSystem.MainModule main = obj.main;
				main.stopAction = ParticleSystemStopAction.None;
				obj.Stop(withChildren: false, ParticleSystemStopBehavior.StopEmittingAndClear);
				main.loop = true;
				main.playOnAwake = false;
			}
		}
	}

	private void ScanElectricityTick(bool _scanning)
	{
		if (!_scanning)
		{
			ScanElectricityClear();
			return;
		}
		ScanElectricityActive = true;
		for (int i = 0; i < scanElectricityPoints.Length; i++)
		{
			scanElectricityPoints[i].position = scanTargets[i];
			ParticleSystem[] array = scanElectricityParticles[i];
			foreach (ParticleSystem particleSystem in array)
			{
				if (!particleSystem.isPlaying)
				{
					particleSystem.Play(withChildren: false);
				}
			}
		}
	}

	private void ScanElectricityClear()
	{
		ScanElectricityActive = false;
		ParticleSystem[][] array = scanElectricityParticles;
		foreach (ParticleSystem[] array2 in array)
		{
			if (array2 == null)
			{
				continue;
			}
			ParticleSystem[] array3 = array2;
			foreach (ParticleSystem particleSystem in array3)
			{
				if (particleSystem.isPlaying || particleSystem.particleCount > 0)
				{
					particleSystem.Stop(withChildren: false, ParticleSystemStopBehavior.StopEmittingAndClear);
				}
			}
		}
	}

	private void SparksClear()
	{
		if (originSparks == null)
		{
			return;
		}
		for (int i = 0; i < originSparks.Length; i++)
		{
			if (originSparks[i].isPlaying || originSparks[i].particleCount > 0)
			{
				originSparks[i].Stop(withChildren: false, ParticleSystemStopBehavior.StopEmittingAndClear);
			}
			if (contactSparks[i].isPlaying || contactSparks[i].particleCount > 0)
			{
				contactSparks[i].Stop(withChildren: false, ParticleSystemStopBehavior.StopEmittingAndClear);
			}
			originSparkAmounts[i] = 0f;
			contactSparkAmounts[i] = 0f;
		}
	}

	private Light LightCreate(string _name)
	{
		GameObject obj = new GameObject(_name);
		obj.transform.SetParent(visualRoot, worldPositionStays: false);
		Light light = obj.AddComponent<Light>();
		light.type = LightType.Point;
		light.shadows = LightShadows.None;
		light.range = beamLightRange;
		light.enabled = false;
		return light;
	}

	private void FocusLightTick(Vector3 _position, Color _color, float _width, bool _smooth = true)
	{
		if (!focusLightPositionSet || !_smooth)
		{
			focusLight.transform.position = _position;
			focusLightVelocity = Vector3.zero;
			focusLightPositionSet = true;
		}
		if (_smooth)
		{
			focusLight.transform.position = Vector3.SmoothDamp(focusLight.transform.position, _position, ref focusLightVelocity, 0.18f);
		}
		float num = 1f;
		if (!SemiFunc.Photosensitivity())
		{
			num = Mathf.Lerp(0.8f, 1.2f, Mathf.PerlinNoise(Time.time * 0.9f, 31.7f));
		}
		focusLight.color = _color;
		focusLight.range = focusLightRange;
		focusLight.intensity = focusLightIntensity * Mathf.Clamp(_width, 0f, 2f) * num;
		focusLight.enabled = _width > 0f;
	}

	private void FocusLightClear()
	{
		if ((bool)focusLight)
		{
			focusLight.enabled = false;
			focusLight.intensity = 0f;
		}
		focusLightVelocity = Vector3.zero;
		focusLightPositionSet = false;
	}

	private void LightTick(Light _light, Vector3 _position, Color _color, float _width)
	{
		_light.transform.position = _position;
		_light.color = _color;
		_light.range = beamLightRange;
		_light.intensity = beamLightIntensity * Mathf.Clamp(_width, 0f, 2f);
		_light.enabled = _width > 0f;
	}

	private void Draw(LineRenderer _line, Vector3 _from, Vector3 _to, Color _color, int _seed, float _width, float _electricity, bool _scanning = false)
	{
		LightTick(originLights[_seed], _from, _color, _width);
		LightTick(targetLights[_seed], _to, _color, _width);
		bool flag = SemiFunc.Photosensitivity();
		Color value = _color * 4f;
		value.a = 1f;
		beamProperties.SetColor("_Color", value);
		beamProperties.SetColor("_EmissionColor", value);
		Vector4 value2 = beamTextureTransform;
		value2.z += Mathf.Repeat(Time.time * 5f, 1f);
		beamProperties.SetVector("_MainTex_ST", value2);
		_line.SetPropertyBlock(beamProperties);
		_line.startColor = Color.white;
		_line.endColor = Color.white;
		float num = 1f;
		if (!flag)
		{
			num += 0.2f * Mathf.PerlinNoise(Time.time * 1.8f, (float)_seed + 1f);
		}
		float num2 = 1f;
		if (_scanning && !flag)
		{
			num2 += Mathf.Sin(Time.time * 5f + (float)_seed * 1.7f) * 0.15f;
		}
		_line.widthMultiplier = beamWidth * _width * num * num2;
		float amount = (flag ? 0f : Mathf.Clamp01(_electricity));
		LineBetweenTwoPoints.DrawLightningArc(_line, _from, _to, (float)_seed * 37.1f, amount);
	}

	internal void MoonStateBurst(Color _color, Transform _moon)
	{
		if (base.isActiveAndEnabled && (bool)VehicleUI.instance && (bool)VehicleUI.instance.speedParticles && SemiFunc.GameEventIsHalloween() && SemiFunc.RunIsLevel())
		{
			if (!moonStateParticles)
			{
				MoonStateParticlesCreate();
			}
			moonStateParticles.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			moonStateParticles.transform.SetPositionAndRotation(_moon.position - _moon.forward * 0.08f, _moon.rotation);
			ParticleSystem.MainModule main = moonStateParticles.main;
			_color.a = (SemiFunc.Photosensitivity() ? 0.4f : 0.9f);
			main.startColor = _color;
			moonStateParticles.Play();
			moonStateParticles.Emit(SemiFunc.Photosensitivity() ? 20 : 48);
		}
	}

	private void MoonStateParticlesCreate()
	{
		moonStateParticles = Object.Instantiate(VehicleUI.instance.speedParticles, base.transform, worldPositionStays: false);
		moonStateParticles.name = "moon state lines";
		moonStateParticles.gameObject.layer = base.gameObject.layer;
		moonStateParticles.transform.localScale = Vector3.one;
		moonStateParticles.gameObject.SetActive(value: true);
		moonStateParticles.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		MoonStateParticleMotionSetup();
		MoonStateParticleTrailsSetup();
		MoonStateParticleRendererSetup();
	}

	private void MoonStateParticleMotionSetup()
	{
		ParticleSystem.MainModule main = moonStateParticles.main;
		main.loop = false;
		main.playOnAwake = false;
		main.duration = 0.22f;
		main.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.22f);
		main.startSpeed = new ParticleSystem.MinMaxCurve(14f, 20f);
		main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.035f);
		main.simulationSpace = ParticleSystemSimulationSpace.World;
		main.scalingMode = ParticleSystemScalingMode.Shape;
		main.maxParticles = 64;
		main.stopAction = ParticleSystemStopAction.None;
		ParticleSystem.EmissionModule emission = moonStateParticles.emission;
		emission.enabled = false;
		ParticleSystem.ShapeModule shape = moonStateParticles.shape;
		shape.shapeType = ParticleSystemShapeType.Circle;
		shape.position = Vector3.zero;
		shape.rotation = Vector3.zero;
		shape.radius = 0.65f;
		shape.radiusThickness = 0f;
		shape.scale = Vector3.one;
		ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = moonStateParticles.velocityOverLifetime;
		velocityOverLifetime.enabled = false;
	}

	private void MoonStateParticleTrailsSetup()
	{
		ParticleSystem.TrailModule trails = moonStateParticles.trails;
		trails.lifetime = 0.3f;
		trails.worldSpace = true;
		trails.dieWithParticles = true;
		trails.sizeAffectsWidth = true;
		trails.widthOverTrail = 1f;
		trails.colorOverLifetime = Color.white;
		trails.colorOverTrail = Color.white;
		ParticleSystem.ColorOverLifetimeModule colorOverLifetime = moonStateParticles.colorOverLifetime;
		colorOverLifetime.enabled = true;
		Gradient gradient = new Gradient();
		gradient.SetKeys(new GradientColorKey[2]
		{
			new GradientColorKey(Color.white, 0f),
			new GradientColorKey(Color.white, 1f)
		}, new GradientAlphaKey[3]
		{
			new GradientAlphaKey(1f, 0f),
			new GradientAlphaKey(1f, 0.25f),
			new GradientAlphaKey(0f, 1f)
		});
		colorOverLifetime.color = gradient;
	}

	private void MoonStateParticleRendererSetup()
	{
		ParticleSystemRenderer component = moonStateParticles.GetComponent<ParticleSystemRenderer>();
		component.trailMaterial = beamMaterial;
		component.sharedMaterial = beamMaterial;
		component.shadowCastingMode = ShadowCastingMode.Off;
		component.receiveShadows = false;
		MaterialPropertyBlock materialPropertyBlock = new MaterialPropertyBlock();
		materialPropertyBlock.SetColor("_Color", Color.white);
		component.SetPropertyBlock(materialPropertyBlock);
	}

	private void OnDisable()
	{
		if ((bool)moonStateParticles)
		{
			moonStateParticles.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		}
		SparksClear();
		ScanElectricityClear();
		warningAmount = 0f;
		revealAmount = 1f;
		SetVisible(_visible: false);
	}
}
