using System;
using UnityEngine;

public class ExtractionHalloweenPillars : MonoBehaviour
{
	private enum LightState
	{
		Off = 0,
		Lighting = 1,
		On = 2,
		Extinguishing = 3
	}

	private enum RestoreState
	{
		Stable = 0,
		Rebuilding = 1,
		WaitingForClear = 2,
		Retired = 3
	}

	public Mesh segmentMesh;

	public Material segmentMaterial;

	public MeshFilter[] segmentModels;

	public float segmentFacingAngle;

	public Vector3 topMouthPosition = new Vector3(0f, 2.5f, 0.32f);

	public float pillarWidth = 0.2f;

	public float segmentHeight = 0.36f;

	public float segmentGap;

	public Vector3 topColliderCenter = new Vector3(0.00095f, 2.7378f, -0.02003f);

	public Vector3 topColliderSize = new Vector3(0.9085f, 0.9962f, 0.7444f);

	public float colliderWidthMultiplier = 0.9f;

	public float dropTime = 0.09f;

	public float bounceTime = 0.08f;

	public float bounceHeight = 0.055f;

	public PhysObjectParticles breakParticlesPrefab;

	public PhysAudio breakAudio;

	public MeshFilter[] baseModels;

	public Sound lightOnSound = new Sound();

	public Sound lightOffSound = new Sound();

	public Color faceLightColor = new Color(1f, 0.55f, 0.12f);

	public float faceLightIntensity = 1.5f;

	public float faceLightRange = 0.65f;

	private LightState[] lightStates;

	private float[] lightAmounts;

	private float[] lightStartAmounts;

	private float[] lightStartTimes;

	private AudioSource[] lightSoundSources;

	private MeshRenderer[,] segmentRenderers;

	private Light[,] faceLights;

	private MaterialPropertyBlock lightProperties;

	private Color litEmissionColor;

	private Transform pillarVisualRoot;

	private int targetLightCount;

	private float nextLightSwitchTime;

	private bool lightsVisible;

	private const float lightSwitchInterval = 0.5f;

	private const float lightFlickerTime = 0.35f;

	private Transform[] pillars;

	private BoxCollider[] colliders;

	private BoxCollider[,] segmentColliders;

	private readonly Sound pillarBreakSound = new Sound();

	private Transform[,] segments;

	private Vector3[] pillarBases;

	private int segmentCount;

	private int remainingCount;

	private int breakStartCount;

	private int breakTargetCount;

	private float heightStep;

	private float totalHeight;

	private float[] segmentHeights;

	private float[] segmentBottoms;

	private Mesh[] segmentMeshes;

	private Bounds[] segmentColliderBounds;

	private Quaternion[] segmentRotations;

	private Vector3[] segmentOffsets;

	private Vector3[] segmentScales;

	private float dropOffset;

	private RestoreState restoreState;

	private float restoreProgress;

	private int restoreFromCount;

	private float restoreFromOffset;

	private bool[] restoredColliders;

	private const float restoreTime = 0.5f;

	internal int RemainingCount => remainingCount;

	internal bool IsRetired => restoreState == RestoreState.Retired;

	internal float BreakDuration => (float)(breakStartCount - breakTargetCount) * DropCycle;

	private float DropCycle => Mathf.Max(0.01f, dropTime) + Mathf.Max(0.01f, bounceTime);

	internal void Setup(Transform[] _pillars, Transform _visualRoot, float _height)
	{
		pillars = _pillars;
		pillarVisualRoot = _visualRoot;
		Sound.CopySound(breakAudio.breakHeavy, pillarBreakSound);
		pillarBreakSound.Source = null;
		pillarBreakSound.Volume = 0.35f;
		pillarBreakSound.VolumeRandom = 0f;
		pillarBreakSound.PitchRandom = 0f;
		pillarBreakSound.FalloffMultiplier = breakAudio.breakHeavy.FalloffMultiplier;
		pillarBreakSound.OffscreenVolume = breakAudio.breakHeavy.OffscreenVolume;
		pillarBreakSound.OffscreenFalloff = breakAudio.breakHeavy.OffscreenFalloff;
		segmentCount = Mathf.Max(4, Mathf.CeilToInt(_height / Mathf.Max(0.1f, segmentHeight)));
		remainingCount = segmentCount;
		heightStep = _height / (float)segmentCount;
		SegmentsSetup(_height);
		pillarBases = new Vector3[pillars.Length];
		colliders = new BoxCollider[pillars.Length];
		segmentColliders = new BoxCollider[pillars.Length, segmentCount];
		restoredColliders = new bool[pillars.Length];
		segments = new Transform[pillars.Length, segmentCount];
		LightsSetup();
		Vector3 zero = Vector3.zero;
		Transform[] array = pillars;
		foreach (Transform transform in array)
		{
			zero += transform.position;
		}
		zero /= (float)pillars.Length;
		for (int j = 0; j < pillars.Length; j++)
		{
			Quaternion quaternion = Quaternion.LookRotation(Vector3.ProjectOnPlane(zero - pillars[j].position, Vector3.up), Vector3.up) * Quaternion.Euler(0f, segmentFacingAngle, 0f);
			restoredColliders[j] = true;
			pillarBases[j] = pillars[j].position - Vector3.up * (_height * 0.5f);
			colliders[j] = pillars[j].GetComponentInChildren<BoxCollider>(includeInactive: true);
			colliders[j].enabled = false;
			for (int k = 0; k < segmentCount; k++)
			{
				GameObject gameObject = new GameObject("pillar " + (j + 1) + " segment " + (k + 1));
				gameObject.transform.SetParent(_visualRoot, worldPositionStays: false);
				gameObject.transform.rotation = quaternion * segmentRotations[k];
				gameObject.transform.localScale = segmentScales[k];
				gameObject.AddComponent<MeshFilter>().sharedMesh = segmentMeshes[k];
				MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
				meshRenderer.sharedMaterial = segmentMaterial;
				segmentRenderers[j, k] = meshRenderer;
				FaceLightCreate(j, k, gameObject.transform, quaternion * Vector3.forward);
				segments[j, k] = gameObject.transform;
				GameObject obj = new GameObject("pillar " + (j + 1) + " collision " + (k + 1));
				obj.layer = colliders[j].gameObject.layer;
				obj.transform.SetParent(_visualRoot, worldPositionStays: false);
				BoxCollider boxCollider = obj.AddComponent<BoxCollider>();
				boxCollider.sharedMaterial = colliders[j].sharedMaterial;
				boxCollider.isTrigger = colliders[j].isTrigger;
				boxCollider.contactOffset = colliders[j].contactOffset;
				boxCollider.center = segmentColliderBounds[k].center;
				boxCollider.size = segmentColliderBounds[k].size;
				segmentColliders[j, k] = boxCollider;
			}
		}
		PoseTick();
		for (int l = 0; l < pillars.Length; l++)
		{
			ColliderPoseSet(l);
		}
	}

	private void SegmentsSetup(float _height)
	{
		totalHeight = _height;
		segmentHeights = new float[segmentCount];
		segmentBottoms = new float[segmentCount + 1];
		segmentMeshes = new Mesh[segmentCount];
		segmentColliderBounds = new Bounds[segmentCount];
		segmentRotations = new Quaternion[segmentCount];
		segmentOffsets = new Vector3[segmentCount];
		segmentScales = new Vector3[segmentCount];
		bool flag = segmentModels != null && segmentModels.Length != 0;
		float num = 0f;
		for (int i = 0; i < segmentCount; i++)
		{
			Quaternion quaternion = Quaternion.identity;
			Vector3 vector = Vector3.one;
			Mesh sharedMesh = segmentMesh;
			if (flag)
			{
				int num2 = 0;
				if (segmentModels.Length > 1)
				{
					num2 = i % (segmentModels.Length - 1);
				}
				if (i == segmentCount - 1)
				{
					num2 = segmentModels.Length - 1;
				}
				MeshFilter obj = segmentModels[num2];
				sharedMesh = obj.sharedMesh;
				quaternion = obj.transform.rotation;
				vector = obj.transform.lossyScale;
			}
			segmentMeshes[i] = sharedMesh;
			segmentRotations[i] = quaternion;
			segmentScales[i] = vector;
			Vector3 vector2 = Vector3.Scale(sharedMesh.bounds.size, vector);
			Vector3 vector3 = quaternion * new Vector3(vector2.x, 0f, 0f);
			Vector3 vector4 = quaternion * new Vector3(0f, vector2.y, 0f);
			Vector3 vector5 = quaternion * new Vector3(0f, 0f, vector2.z);
			segmentHeights[i] = Mathf.Abs(vector3.y) + Mathf.Abs(vector4.y) + Mathf.Abs(vector5.y);
			num += segmentHeights[i];
		}
		float num3 = Mathf.Min(segmentGap, heightStep * 0.25f);
		float num4 = Mathf.Max(0.001f, _height - num3 * (float)segmentCount) / Mathf.Max(0.001f, num);
		for (int j = 0; j < segmentCount; j++)
		{
			Bounds bounds = segmentMeshes[j].bounds;
			Vector3 vector6 = segmentScales[j] * num4;
			if (!flag)
			{
				vector6 = new Vector3(pillarWidth / bounds.size.x, (heightStep - num3) / bounds.size.y, pillarWidth / bounds.size.z);
				segmentHeights[j] = heightStep;
			}
			else
			{
				segmentHeights[j] = segmentHeights[j] * num4 + num3;
			}
			Bounds bounds2 = bounds;
			if (flag && j == segmentCount - 1)
			{
				bounds2 = new Bounds(topColliderCenter, topColliderSize);
			}
			float num5 = Mathf.Clamp(colliderWidthMultiplier, 0.1f, 1f);
			bounds2.size = Vector3.Scale(bounds2.size, new Vector3(num5, 1f, num5));
			segmentColliderBounds[j] = bounds2;
			segmentScales[j] = vector6;
			segmentOffsets[j] = Vector3.Scale(bounds.center, vector6);
			segmentBottoms[j + 1] = segmentBottoms[j] + segmentHeights[j];
		}
	}

	private void LightsSetup()
	{
		lightStates = new LightState[segmentCount];
		lightAmounts = new float[segmentCount];
		lightStartAmounts = new float[segmentCount];
		lightStartTimes = new float[segmentCount];
		lightSoundSources = new AudioSource[segmentCount];
		segmentRenderers = new MeshRenderer[pillars.Length, segmentCount];
		faceLights = new Light[pillars.Length, segmentCount];
		lightProperties = new MaterialPropertyBlock();
		litEmissionColor = segmentMaterial.GetColor("_EmissionColor");
	}

	private void FaceLightCreate(int _pillarIndex, int _index, Transform _segment, Vector3 _forward)
	{
		Bounds bounds = segmentMeshes[_index].bounds;
		Vector3 lhs = Vector3.Scale(bounds.extents, _segment.lossyScale);
		Vector3 vector = Quaternion.Inverse(_segment.rotation) * _forward;
		float num = Vector3.Dot(lhs, new Vector3(Mathf.Abs(vector.x), Mathf.Abs(vector.y), Mathf.Abs(vector.z)));
		Light light = new GameObject("face light").AddComponent<Light>();
		light.transform.position = _segment.TransformPoint(bounds.center) + _forward * (num + 0.06f) - Vector3.up * segmentHeights[_index] * 0.1f;
		light.transform.SetParent(_segment, worldPositionStays: true);
		light.type = LightType.Point;
		light.shadows = LightShadows.None;
		light.renderMode = LightRenderMode.ForcePixel;
		light.color = faceLightColor;
		light.range = faceLightRange * ((_index == segmentCount - 1) ? 1.4f : 1f);
		light.enabled = false;
		faceLights[_pillarIndex, _index] = light;
		lightProperties.SetColor("_EmissionColor", (_index == segmentCount - 1) ? litEmissionColor : Color.black);
		segmentRenderers[_pillarIndex, _index].SetPropertyBlock(lightProperties);
	}

	internal int LightCountForHeight(float _worldHeight)
	{
		int num = 0;
		for (int i = 0; i < segmentCount - 1; i++)
		{
			float num2 = pillarBases[0].y + segmentBottoms[i] + segmentHeights[i] * 0.5f;
			num2 = ((i >= targetLightCount) ? (num2 + 0.04f) : (num2 - 0.04f));
			if (_worldHeight < num2)
			{
				break;
			}
			num++;
		}
		return num;
	}

	internal void LightCountSet(int _count)
	{
		targetLightCount = Mathf.Clamp(_count, 0, segmentCount - 1);
	}

	private void LightsTick()
	{
		if (lightStates == null)
		{
			return;
		}
		if (IsRetired || !pillarVisualRoot.gameObject.activeInHierarchy)
		{
			if (lightsVisible)
			{
				LightsReset();
			}
			return;
		}
		lightsVisible = true;
		if (remainingCount > 0 && lightAmounts[segmentCount - 1] != 1f)
		{
			LightAmountSet(segmentCount - 1, 1f);
		}
		LightQueueTick();
		for (int i = 0; i < segmentCount - 1; i++)
		{
			LightFlickerTick(i);
		}
	}

	private void LightFlickerTick(int _index)
	{
		if (lightStates[_index] == LightState.Lighting || lightStates[_index] == LightState.Extinguishing)
		{
			bool flag = lightStates[_index] == LightState.Lighting;
			float num = Mathf.Clamp01((Time.time - lightStartTimes[_index]) / 0.35f);
			float num2 = Mathf.SmoothStep(lightStartAmounts[_index], flag ? 1f : 0f, num);
			if (!SemiFunc.Photosensitivity())
			{
				num2 += Mathf.Sin(num * MathF.PI * 6f) * 0.35f * (1f - num);
			}
			LightAmountSet(_index, Mathf.Clamp01(num2), Mathf.SmoothStep(0f, 1f, num));
			if (num >= 1f)
			{
				lightStates[_index] = (flag ? LightState.On : LightState.Off);
			}
		}
	}

	private void LightQueueTick()
	{
		if (Time.time < nextLightSwitchTime)
		{
			return;
		}
		for (int i = segmentCount - remainingCount; i < segmentCount - 1; i++)
		{
			bool flag = i < targetLightCount;
			bool flag2 = lightStates[i] == LightState.Lighting || lightStates[i] == LightState.On;
			if (flag != flag2)
			{
				lightStartAmounts[i] = lightAmounts[i];
				lightStartTimes[i] = Time.time;
				lightStates[i] = (flag ? LightState.Lighting : LightState.Extinguishing);
				nextLightSwitchTime = Time.time + 0.5f;
				LightSoundPlay(i, flag);
				break;
			}
		}
	}

	private void LightSoundPlay(int _index, bool _lighting)
	{
		if ((bool)lightSoundSources[_index])
		{
			lightSoundSources[_index].Stop();
		}
		Sound sound = (_lighting ? lightOnSound : lightOffSound);
		sound.Pitch = Mathf.Lerp(1f, 2f, (float)_index / (float)Mathf.Max(1, segmentCount - 2));
		Vector3 zero = Vector3.zero;
		for (int i = 0; i < pillars.Length; i++)
		{
			zero += faceLights[i, _index].transform.position;
		}
		lightSoundSources[_index] = sound.Play(zero / pillars.Length);
	}

	private void LightAmountSet(int _index, float _amount, float _progress = 1f)
	{
		lightAmounts[_index] = _amount;
		Color color = litEmissionColor;
		Color color2 = faceLightColor;
		if (lightStates[_index] == LightState.Lighting)
		{
			Color color3 = new Color(0.5f, 1f, 0f);
			color = Color.Lerp(color3 * litEmissionColor.maxColorComponent, litEmissionColor, _progress);
			color2 = Color.Lerp(color3 * faceLightColor.maxColorComponent, faceLightColor, _progress);
		}
		else if (lightStates[_index] == LightState.Extinguishing)
		{
			color = Color.Lerp(litEmissionColor, Color.red * litEmissionColor.maxColorComponent, _progress);
			color2 = Color.Lerp(faceLightColor, Color.red * faceLightColor.maxColorComponent, _progress);
		}
		lightProperties.SetColor("_EmissionColor", color * _amount);
		for (int i = 0; i < pillars.Length; i++)
		{
			Light light = faceLights[i, _index];
			light.color = color2;
			light.intensity = faceLightIntensity * _amount * ((_index == segmentCount - 1) ? 1.35f : 1f);
			light.enabled = _amount > 0f && segments[i, _index].gameObject.activeSelf;
			segmentRenderers[i, _index].SetPropertyBlock(lightProperties);
		}
	}

	private void LightsReset()
	{
		lightsVisible = false;
		nextLightSwitchTime = 0f;
		if (lightStates != null)
		{
			for (int i = 0; i < segmentCount; i++)
			{
				LightRowClear(i);
			}
		}
	}

	private void LightRowClear(int _index)
	{
		if ((bool)lightSoundSources[_index])
		{
			lightSoundSources[_index].Stop();
		}
		lightSoundSources[_index] = null;
		lightStates[_index] = LightState.Off;
		LightAmountSet(_index, 0f);
	}

	private void OnDisable()
	{
		LightsReset();
	}

	private float HeightForCount(int _count)
	{
		if (_count <= 0)
		{
			return 0f;
		}
		return Mathf.Max(0f, totalHeight - segmentBottoms[segmentCount - _count]);
	}

	private void Update()
	{
		if (!SemiFunc.GameEventIsHalloween() || !SemiFunc.RunIsLevel())
		{
			if (lightsVisible)
			{
				LightsReset();
			}
			return;
		}
		LightsTick();
		if (restoreState == RestoreState.Rebuilding)
		{
			restoreProgress = Mathf.Min(1f, restoreProgress + Time.deltaTime / 0.5f);
			PoseTick();
			if (restoreProgress >= 1f)
			{
				restoreState = RestoreState.WaitingForClear;
			}
		}
	}

	private void FixedUpdate()
	{
		if (!SemiFunc.GameEventIsHalloween() || !SemiFunc.RunIsLevel() || restoredColliders == null || restoreState == RestoreState.Rebuilding || IsRetired)
		{
			return;
		}
		bool flag = true;
		for (int i = 0; i < pillars.Length; i++)
		{
			if (!restoredColliders[i] && !ColliderSpaceClear(i))
			{
				flag = false;
				continue;
			}
			ColliderPoseSet(i);
			restoredColliders[i] = true;
		}
		if (flag && restoreState == RestoreState.WaitingForClear)
		{
			restoreState = RestoreState.Stable;
		}
	}

	internal void Restore()
	{
		if (restoreState == RestoreState.Stable && (remainingCount != segmentCount || dropOffset != 0f))
		{
			MeshFilter[] array = baseModels;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].gameObject.SetActive(value: true);
			}
			restoreFromCount = remainingCount;
			restoreFromOffset = dropOffset;
			restoreProgress = 0f;
			restoreState = RestoreState.Rebuilding;
			for (int j = 0; j < restoredColliders.Length; j++)
			{
				restoredColliders[j] = false;
			}
			remainingCount = segmentCount;
			dropOffset = 0f;
			PoseTick();
		}
	}

	private float RestoreAmount()
	{
		if (restoreState != RestoreState.Rebuilding)
		{
			return 1f;
		}
		float num = restoreProgress - 1f;
		return 1f + 2.70158f * num * num * num + 1.70158f * num * num;
	}

	internal Vector3 Top(int _pillarIndex)
	{
		float num = HeightForCount(remainingCount) + dropOffset;
		if (restoreState == RestoreState.Rebuilding)
		{
			num = Mathf.LerpUnclamped(HeightForCount(restoreFromCount) + restoreFromOffset, num, RestoreAmount());
		}
		return pillarBases[_pillarIndex] + Vector3.up * num;
	}

	internal Vector3 BeamOrigin(int _pillarIndex)
	{
		if (segmentModels == null || segmentModels.Length == 0)
		{
			return Top(_pillarIndex);
		}
		return segments[_pillarIndex, segmentCount - 1].TransformPoint(topMouthPosition);
	}

	private bool ColliderSpaceClear(int _pillarIndex)
	{
		for (int i = segmentCount - remainingCount; i < segmentCount; i++)
		{
			Transform transform = segments[_pillarIndex, i];
			Bounds bounds = segmentColliderBounds[i];
			Vector3 center = transform.TransformPoint(bounds.center);
			Vector3 halfExtents = Vector3.Scale(bounds.extents, transform.lossyScale) + Vector3.one * 0.025f;
			Collider[] array = Physics.OverlapBox(center, halfExtents, transform.rotation, -1, QueryTriggerInteraction.Ignore);
			foreach (Collider collider in array)
			{
				if ((bool)collider.attachedRigidbody || collider is CharacterController)
				{
					return false;
				}
			}
		}
		return true;
	}

	private void ColliderPoseSet(int _pillarIndex)
	{
		float num = HeightForCount(remainingCount);
		pillars[_pillarIndex].position = pillarBases[_pillarIndex] + Vector3.up * (dropOffset + num * 0.5f);
		pillars[_pillarIndex].localScale = new Vector3(pillarWidth, Mathf.Max(0.001f, num), pillarWidth);
		for (int i = 0; i < segmentCount; i++)
		{
			BoxCollider boxCollider = segmentColliders[_pillarIndex, i];
			boxCollider.enabled = i >= segmentCount - remainingCount;
			if (boxCollider.enabled)
			{
				Transform transform = segments[_pillarIndex, i];
				boxCollider.transform.SetPositionAndRotation(transform.position, transform.rotation);
				boxCollider.transform.localScale = transform.localScale;
			}
		}
	}

	internal void BreakAll()
	{
		if (IsRetired || segments == null || !SemiFunc.GameEventIsHalloween() || !SemiFunc.RunIsLevel())
		{
			return;
		}
		restoreState = RestoreState.Retired;
		LightsReset();
		Vector3 zero = Vector3.zero;
		int num = 0;
		for (int i = 0; i < pillars.Length; i++)
		{
			for (int j = 0; j < segmentCount; j++)
			{
				Transform transform = segments[i, j];
				segmentColliders[i, j].enabled = false;
				if (transform.gameObject.activeSelf)
				{
					Vector3 size = Vector3.Scale(segmentMeshes[j].bounds.size, transform.lossyScale);
					if (size.sqrMagnitude > 0.0001f)
					{
						Vector3 vector = transform.TransformPoint(segmentMeshes[j].bounds.center);
						PhysObjectParticles physObjectParticles = UnityEngine.Object.Instantiate(breakParticlesPrefab, vector, Quaternion.identity);
						physObjectParticles.multiplier = 0.6f;
						physObjectParticles.DestroyParticles(vector, size, transform.rotation);
						zero += vector;
						num++;
					}
					transform.gameObject.SetActive(value: false);
				}
			}
			colliders[i].enabled = false;
		}
		BasesBreak();
		remainingCount = 0;
		breakStartCount = 0;
		breakTargetCount = 0;
		dropOffset = 0f;
		if (num > 0)
		{
			BreakSoundPlay(zero / num, segmentCount - 1);
		}
	}

	internal void BreakStart(int _remaining)
	{
		if (!IsRetired)
		{
			restoreState = RestoreState.Stable;
			breakStartCount = remainingCount;
			breakTargetCount = Mathf.Clamp(_remaining, 0, remainingCount);
			dropOffset = 0f;
		}
	}

	internal void BreakTick(float _elapsed)
	{
		if (IsRetired)
		{
			return;
		}
		int num = Mathf.Min(breakStartCount - breakTargetCount, Mathf.FloorToInt(_elapsed / DropCycle) + 1);
		while (remainingCount > breakStartCount - num)
		{
			BreakBottom();
		}
		dropOffset = 0f;
		if (_elapsed < BreakDuration && remainingCount > 0)
		{
			float num2 = _elapsed % DropCycle;
			if (num2 < dropTime)
			{
				float num3 = num2 / Mathf.Max(0.01f, dropTime);
				dropOffset = segmentHeights[segmentCount - remainingCount - 1] * (1f - num3 * num3);
			}
			else
			{
				float num4 = Mathf.Clamp01((num2 - dropTime) / Mathf.Max(0.01f, bounceTime));
				dropOffset = Mathf.Min(bounceHeight, segmentHeights[segmentCount - remainingCount - 1] * 0.2f) * Mathf.Sin(num4 * MathF.PI) * (1f - num4);
			}
		}
		PoseTick();
	}

	internal void Settle()
	{
		if (!IsRetired)
		{
			dropOffset = 0f;
			PoseTick();
		}
	}

	private void BreakBottom()
	{
		int num = segmentCount - remainingCount;
		LightRowClear(num);
		Vector3 zero = Vector3.zero;
		for (int i = 0; i < pillars.Length; i++)
		{
			Transform transform = segments[i, num];
			Vector3 vector = transform.TransformPoint(segmentMeshes[num].bounds.center);
			PhysObjectParticles physObjectParticles = UnityEngine.Object.Instantiate(breakParticlesPrefab, vector, Quaternion.identity);
			physObjectParticles.multiplier = 0.6f;
			physObjectParticles.DestroyParticles(vector, Vector3.Scale(segmentMeshes[num].bounds.size, transform.lossyScale), transform.rotation);
			zero += vector;
			transform.gameObject.SetActive(value: false);
			segmentColliders[i, num].enabled = false;
		}
		BreakSoundPlay(zero / pillars.Length, num);
		remainingCount--;
		if (remainingCount == 0)
		{
			BasesBreak();
		}
	}

	private void BasesBreak()
	{
		MeshFilter[] array = baseModels;
		foreach (MeshFilter meshFilter in array)
		{
			if (meshFilter.gameObject.activeSelf)
			{
				Transform transform = meshFilter.transform;
				Bounds bounds = meshFilter.sharedMesh.bounds;
				Vector3 position = transform.TransformPoint(bounds.center);
				PhysObjectParticles physObjectParticles = UnityEngine.Object.Instantiate(breakParticlesPrefab, position, Quaternion.identity);
				physObjectParticles.multiplier = 0.6f;
				physObjectParticles.DestroyParticles(position, Vector3.Scale(bounds.size, transform.lossyScale), transform.rotation);
				meshFilter.gameObject.SetActive(value: false);
			}
		}
	}

	private void BreakSoundPlay(Vector3 _position, int _index)
	{
		pillarBreakSound.Pitch = Mathf.Lerp(1f, 1.5f, (float)_index / (float)Mathf.Max(1, segmentCount - 1));
		pillarBreakSound.Play(_position);
	}

	private void PoseTick()
	{
		int num = segmentCount - remainingCount;
		for (int i = 0; i < pillars.Length; i++)
		{
			for (int j = 0; j < segmentCount; j++)
			{
				Transform transform = segments[i, j];
				transform.gameObject.SetActive(j >= num);
				if (j < num)
				{
					continue;
				}
				float num2 = segmentBottoms[j] - segmentBottoms[num] + segmentHeights[j] * 0.5f + dropOffset;
				float num3 = 1f;
				if (restoreState == RestoreState.Rebuilding)
				{
					int num4 = j - (segmentCount - restoreFromCount);
					float num5 = segmentHeights[j] * 0.5f + restoreFromOffset;
					if (num4 >= 0)
					{
						num5 += segmentBottoms[j] - segmentBottoms[segmentCount - restoreFromCount];
					}
					num2 = Mathf.LerpUnclamped(num5, num2, RestoreAmount());
					if (num4 < 0)
					{
						num3 = Mathf.Clamp01(restoreProgress * 2f);
					}
				}
				transform.localScale = segmentScales[j] * num3;
				transform.position = pillarBases[i] + Vector3.up * num2 - transform.rotation * (segmentOffsets[j] * num3);
			}
		}
	}
}
