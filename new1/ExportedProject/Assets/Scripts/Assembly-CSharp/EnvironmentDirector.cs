using UnityEngine;

public class EnvironmentDirector : MonoBehaviour
{
	public static EnvironmentDirector Instance;

	private bool SetupDone;

	private Camera MainCamera;

	private Color AmbientColor;

	private Color AmbientColorNew;

	private Color AmbientColorPrevious;

	private Color AmbientColorAdaptation;

	private Color AmbientColorAdaptationNew;

	private Color AmbientColorAdaptationPrevious;

	private float AmbientTransitionLerp;

	[Space]
	public float DarkAdaptationSpeedIn = 5f;

	public float DarkAdaptationSpeedOut = 5f;

	public AnimationCurve DarkAdaptationCurve;

	private float DarkAdaptationLerp;

	private RoomAmbientLight AmbientLightOverride;

	private RoomAmbientLight AmbientLightOverridePrevious;

	internal bool AmbientLightOverrideShopFlashlight;

	private RoomFog RoomFog;

	private RoomFog RoomFogPrevious;

	private Color FogColor;

	private Color FogColorNew;

	private Color FogColorPrevious;

	private float FogStartDistance;

	private float FogStartDistanceNew;

	private float FogStartDistancePrevious;

	internal float FogEndDistance;

	private float FogEndDistanceNew;

	private float FogEndDistancePrevious;

	private float FogTransitionLerp;

	private float RoomTransitionSpeedMultiplier;

	private float spawnTransitionTimer = 1f;

	private float farClipPlaneOverride;

	private float farClipPlaneOverrideTimer;

	private bool farClipPlaneLerping;

	private Color ambientColorOverride = Color.white;

	private float ambientColorOverrideTimer;

	private Color fogColorOverride;

	private float fogColorOverrideTimer;

	private Vector2 fogDistanceOverride;

	private float fogDistanceOverrideTimer;

	private float extractionTransitionLerp;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		Instance = null;
	}

	private void Awake()
	{
		Instance = this;
	}

	private void Start()
	{
		MainCamera = Camera.main;
	}

	private void Update()
	{
		if (SetupDone)
		{
			AmbientLightLogic();
			if (ambientColorOverrideTimer > 0f)
			{
				ambientColorOverrideTimer -= Time.deltaTime;
			}
			FogLogic();
			if (fogColorOverrideTimer > 0f)
			{
				fogColorOverrideTimer -= Time.deltaTime;
			}
			if (fogDistanceOverrideTimer > 0f)
			{
				fogDistanceOverrideTimer -= Time.deltaTime;
			}
			if (RoundDirector.instance.allExtractionPointsCompleted)
			{
				extractionTransitionLerp += Time.deltaTime * 5f;
				extractionTransitionLerp = Mathf.Clamp01(extractionTransitionLerp);
			}
			if (GameDirector.instance.currentState >= GameDirector.gameState.Main)
			{
				spawnTransitionTimer -= Time.deltaTime;
			}
			if (farClipPlaneOverrideTimer > 0f)
			{
				farClipPlaneOverrideTimer -= Time.deltaTime;
			}
		}
	}

	public void Setup()
	{
		FogColor = LevelGenerator.Instance.Level.FogColor;
		FogColorNew = FogColor;
		FogColorPrevious = FogColor;
		FogStartDistance = LevelGenerator.Instance.Level.FogStartDistance;
		FogStartDistanceNew = FogStartDistance;
		FogStartDistancePrevious = FogStartDistance;
		FogEndDistance = LevelGenerator.Instance.Level.FogEndDistance;
		FogEndDistanceNew = FogEndDistance;
		FogEndDistancePrevious = FogEndDistance;
		DarkAdaptationLerp = 0.1f;
		AmbientColor = LevelGenerator.Instance.Level.AmbientColor;
		AmbientColorPrevious = AmbientColor;
		AmbientColorNew = AmbientColor;
		AmbientColorAdaptation = LevelGenerator.Instance.Level.AmbientColorAdaptation;
		AmbientColorAdaptationPrevious = AmbientColorAdaptation;
		AmbientColorAdaptationNew = AmbientColorAdaptation;
		if (LevelGenerator.Instance.Level.AmbiencePresets.Count > 0)
		{
			AmbienceLoop.instance.Setup();
			AmbienceBreakers.instance.Setup();
		}
		else
		{
			Debug.LogError("Level is missing ambience preset!");
		}
		SetupDone = true;
	}

	private void AmbientLightLogic()
	{
		RoomVolumeCheck roomVolumeCheck = PlayerController.instance.playerAvatarScript.RoomVolumeCheck;
		if (roomVolumeCheck.CurrentRooms.Count == 1 && !roomVolumeCheck.CurrentRooms[0].Extraction)
		{
			AmbientLightOverride = roomVolumeCheck.CurrentRooms[0].RoomAmbientLight;
		}
		else if ((bool)roomVolumeCheck.CurrentRooms.Find((RoomVolume r) => r.priorityVolume))
		{
			int num = -9999;
			RoomVolume roomVolume = null;
			foreach (RoomVolume currentRoom in roomVolumeCheck.CurrentRooms)
			{
				if (currentRoom.priorityVolume && currentRoom.priority > num)
				{
					num = currentRoom.priority;
					roomVolume = currentRoom;
				}
			}
			if ((bool)roomVolume)
			{
				AmbientLightOverride = roomVolume.RoomAmbientLight;
			}
		}
		else
		{
			foreach (RoomVolume currentRoom2 in roomVolumeCheck.CurrentRooms)
			{
				if (!currentRoom2.Extraction && currentRoom2.RoomAmbientLight == null)
				{
					AmbientLightOverride = null;
					break;
				}
			}
		}
		if (AmbientLightOverride != AmbientLightOverridePrevious)
		{
			AmbientTransitionLerp = 0f;
			if ((bool)AmbientLightOverride)
			{
				AmbientColorNew = AmbientLightOverride.color;
				AmbientColorAdaptationNew = AmbientLightOverride.colorAdaptation;
				AmbientLightOverrideShopFlashlight = AmbientLightOverride.shopActivateFlashlight;
				RoomTransitionSpeedMultiplier = roomVolumeCheck.CurrentRooms[0].RoomTransitionSpeedMultiplier;
			}
			else
			{
				AmbientColorNew = LevelGenerator.Instance.Level.AmbientColor;
				AmbientColorAdaptationNew = LevelGenerator.Instance.Level.AmbientColorAdaptation;
				AmbientLightOverrideShopFlashlight = false;
				RoomTransitionSpeedMultiplier = 1f;
			}
			AmbientColorPrevious = AmbientColor;
			AmbientColorAdaptationPrevious = AmbientColorAdaptation;
			AmbientLightOverridePrevious = AmbientLightOverride;
		}
		if (AmbientTransitionLerp < 1f)
		{
			float num2 = (0.05f + SemiFunc.PlayerAvatarLocal().localCamera.positionVelocity * 0.2f) * RoomTransitionSpeedMultiplier;
			if (spawnTransitionTimer > 0f)
			{
				AmbientTransitionLerp = 1f;
			}
			AmbientTransitionLerp += num2 * Time.deltaTime;
			AmbientTransitionLerp = Mathf.Clamp01(AmbientTransitionLerp);
			AmbientColor = Color.Lerp(AmbientColorPrevious, AmbientColorNew, DarkAdaptationCurve.Evaluate(AmbientTransitionLerp));
			AmbientColorAdaptation = Color.Lerp(AmbientColorAdaptationPrevious, AmbientColorAdaptationNew, DarkAdaptationCurve.Evaluate(AmbientTransitionLerp));
		}
		Color color = AmbientColor;
		Color ambientColorAdaptation = AmbientColorAdaptation;
		if (ambientColorOverrideTimer > 0f)
		{
			color = ambientColorOverride;
			ambientColorAdaptation = ambientColorOverride;
		}
		if (RoundDirector.instance.allExtractionPointsCompleted)
		{
			color = Color.Lerp(AmbientColor, Color.black, 0.5f * extractionTransitionLerp);
			ambientColorAdaptation = AmbientColorAdaptation;
		}
		Color ambientLight = RenderSettings.ambientLight;
		if (!FlashlightController.Instance.LightActive)
		{
			if (DarkAdaptationLerp < 1f)
			{
				DarkAdaptationLerp += Time.deltaTime * DarkAdaptationSpeedIn;
				DarkAdaptationLerp = Mathf.Clamp01(DarkAdaptationLerp);
			}
			ambientLight = Color.Lerp(color, ambientColorAdaptation, DarkAdaptationCurve.Evaluate(DarkAdaptationLerp));
		}
		else
		{
			if (DarkAdaptationLerp > 0f)
			{
				DarkAdaptationLerp -= Time.deltaTime * DarkAdaptationSpeedOut;
				DarkAdaptationLerp = Mathf.Clamp01(DarkAdaptationLerp);
			}
			ambientLight = Color.Lerp(color, ambientColorAdaptation, DarkAdaptationCurve.Evaluate(DarkAdaptationLerp));
		}
		if (RenderSettings.ambientLight != ambientLight)
		{
			RenderSettings.ambientLight = ambientLight;
		}
	}

	private void FogLogic()
	{
		RoomVolumeCheck roomVolumeCheck = PlayerController.instance.playerAvatarScript.RoomVolumeCheck;
		if (roomVolumeCheck.CurrentRooms.Count == 1 && !roomVolumeCheck.CurrentRooms[0].Extraction)
		{
			RoomFog = roomVolumeCheck.CurrentRooms[0].RoomFog;
		}
		else if ((bool)roomVolumeCheck.CurrentRooms.Find((RoomVolume r) => r.priorityVolume))
		{
			int num = -9999;
			RoomVolume roomVolume = null;
			foreach (RoomVolume currentRoom in roomVolumeCheck.CurrentRooms)
			{
				if (currentRoom.priorityVolume && currentRoom.priority > num)
				{
					num = currentRoom.priority;
					roomVolume = currentRoom;
				}
			}
			if ((bool)roomVolume)
			{
				RoomFog = roomVolume.RoomFog;
			}
		}
		else
		{
			foreach (RoomVolume currentRoom2 in roomVolumeCheck.CurrentRooms)
			{
				if (!currentRoom2.Extraction && currentRoom2.RoomFog == null)
				{
					RoomFog = null;
					break;
				}
			}
		}
		if (RoomFog != RoomFogPrevious)
		{
			FogTransitionLerp = 0f;
			if ((bool)RoomFog)
			{
				FogColorNew = RoomFog.fogColor;
				FogStartDistanceNew = RoomFog.fogStartDistance;
				FogEndDistanceNew = RoomFog.fogEndDistance;
				RoomTransitionSpeedMultiplier = roomVolumeCheck.CurrentRooms[0].RoomTransitionSpeedMultiplier;
			}
			else
			{
				FogColorNew = LevelGenerator.Instance.Level.FogColor;
				FogStartDistanceNew = LevelGenerator.Instance.Level.FogStartDistance;
				FogEndDistanceNew = LevelGenerator.Instance.Level.FogEndDistance;
				RoomTransitionSpeedMultiplier = 1f;
			}
			FogColorPrevious = FogColor;
			FogStartDistancePrevious = FogStartDistance;
			FogEndDistancePrevious = FogEndDistance;
			RoomFogPrevious = RoomFog;
		}
		if (FogTransitionLerp < 1f)
		{
			float num2 = (0.05f + SemiFunc.PlayerAvatarLocal().localCamera.positionVelocity * 0.2f) * RoomTransitionSpeedMultiplier;
			if (spawnTransitionTimer > 0f)
			{
				FogTransitionLerp = 1f;
			}
			FogTransitionLerp += num2 * Time.deltaTime;
			FogTransitionLerp = Mathf.Clamp01(FogTransitionLerp);
			FogColor = Color.Lerp(FogColorPrevious, FogColorNew, DarkAdaptationCurve.Evaluate(FogTransitionLerp));
			FogStartDistance = Mathf.Lerp(FogStartDistancePrevious, FogStartDistanceNew, DarkAdaptationCurve.Evaluate(FogTransitionLerp));
			FogEndDistance = Mathf.Lerp(FogEndDistancePrevious, FogEndDistanceNew, DarkAdaptationCurve.Evaluate(FogTransitionLerp));
		}
		Color color = ((fogColorOverrideTimer > 0f) ? fogColorOverride : FogColor);
		float num3 = FogEndDistance;
		if (RoundDirector.instance.allExtractionPointsCompleted)
		{
			color = Color.Lerp(FogColor, Color.black, 0.5f * extractionTransitionLerp);
			num3 = Mathf.Lerp(FogEndDistance, FogEndDistance * 0.75f, extractionTransitionLerp);
		}
		if (RenderSettings.fogColor != color)
		{
			RenderSettings.fogColor = color;
			MainCamera.backgroundColor = color;
		}
		float num4 = ((fogDistanceOverrideTimer > 0f) ? fogDistanceOverride.x : FogStartDistance);
		if (RenderSettings.fogStartDistance != num4)
		{
			RenderSettings.fogStartDistance = num4;
		}
		bool flag = farClipPlaneOverrideTimer > 0f;
		float num5 = (flag ? farClipPlaneOverride : (num3 + 1f));
		if (fogDistanceOverrideTimer > 0f)
		{
			num3 = fogDistanceOverride.y;
		}
		if (flag)
		{
			farClipPlaneLerping = true;
		}
		float num6;
		if (farClipPlaneLerping)
		{
			num6 = Mathf.Lerp(MainCamera.farClipPlane, num5, Time.deltaTime * 2f);
			if (!flag && Mathf.Abs(num6 - num5) < 0.01f)
			{
				num6 = num5;
				farClipPlaneLerping = false;
			}
		}
		else
		{
			num6 = num5;
		}
		if (RenderSettings.fogEndDistance != num3 || MainCamera.farClipPlane != num6)
		{
			RenderSettings.fogEndDistance = num3;
			if (!SpectateCamera.instance || !SpectateCamera.instance.CheckState(SpectateCamera.State.Death))
			{
				MainCamera.farClipPlane = num6;
			}
		}
	}

	public void OverrideAmbientColor(Color _color, float _time = 0.1f)
	{
		ambientColorOverride = _color;
		ambientColorOverrideTimer = _time;
	}

	public void OverrideFogColor(Color _color, float _time = 0.1f)
	{
		fogColorOverride = _color;
		fogColorOverrideTimer = _time;
	}

	public void OverrideFogDistance(Vector2 _distance, float _time = 0.1f)
	{
		float num = Mathf.Max(0f, _distance.x);
		fogDistanceOverride = new Vector2(num, Mathf.Max(num + 1f, _distance.y));
		fogDistanceOverrideTimer = _time;
	}

	public void FarClipPlaneOverride(float _amount = 11f, float _time = 0.2f)
	{
		farClipPlaneOverride = _amount;
		farClipPlaneOverrideTimer = _time;
	}
}
