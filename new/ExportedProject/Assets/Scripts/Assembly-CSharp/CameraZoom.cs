using System.Collections.Generic;
using UnityEngine;

public class CameraZoom : MonoBehaviour
{
	public static CameraZoom Instance;

	public PlayerController PlayerController;

	public List<Camera> cams;

	public float playerZoomDefault;

	public float SprintZoom;

	private float SprintZoomCurrent;

	private float TumbleVelocityZoom;

	private float zoomLerp;

	private float zoomPrev;

	private float zoomCurrent;

	private float zoomNew;

	internal float zoomFinal;

	private GameObject OverrideZoomObject;

	private float OverrideZoomTimer;

	private float OverrideZoomSpeedIn;

	private float OverrideZoomSpeedOut;

	public AnimationCurve OverrideZoomCurve;

	private int OverrideZoomPriority = 999;

	private bool OverrideActive;

	public float MinimumZoom = 5f;

	public float MaximumZoom = 170f;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		Instance = null;
	}

	private void Awake()
	{
		if ((bool)PlayerController)
		{
			Instance = this;
		}
		zoomPrev = playerZoomDefault;
		zoomNew = playerZoomDefault;
	}

	public void OverrideZoomSet(float zoom, float time, float speedIn, float speedOut, GameObject obj, int priority)
	{
		if (priority <= OverrideZoomPriority && (priority != OverrideZoomPriority || !(obj != OverrideZoomObject)))
		{
			if (obj != OverrideZoomObject)
			{
				zoomLerp = 0f;
				zoomPrev = zoomCurrent;
			}
			zoomNew = zoom;
			if ((bool)PlayerController)
			{
				SemiFunc.PlayerCameraVisibilityOverride(Mathf.Clamp(zoom, MinimumZoom, MaximumZoom));
			}
			OverrideZoomObject = obj;
			OverrideZoomTimer = time;
			OverrideZoomSpeedIn = speedIn;
			OverrideZoomSpeedOut = speedOut;
			OverrideZoomPriority = priority;
			OverrideActive = true;
		}
	}

	private void Update()
	{
		if (!LevelGenerator.Instance.Generated)
		{
			return;
		}
		float num = 0f;
		float num2 = 0f;
		if (OverrideZoomTimer > 0f)
		{
			OverrideZoomTimer -= Time.deltaTime;
			zoomLerp += Time.deltaTime * OverrideZoomSpeedIn;
		}
		else if (OverrideZoomTimer <= 0f)
		{
			if (OverrideActive)
			{
				OverrideActive = false;
				OverrideZoomObject = null;
				OverrideZoomPriority = 999;
				zoomLerp = 0f;
				zoomPrev = zoomCurrent;
				zoomNew = playerZoomDefault;
			}
			zoomLerp += Time.deltaTime * OverrideZoomSpeedOut;
		}
		zoomLerp = Mathf.Clamp01(zoomLerp);
		if ((bool)SpectateCamera.instance)
		{
			zoomLerp = 0f;
		}
		if ((bool)PlayerController && PlayerController.CanSlide)
		{
			float num3 = SprintZoom + (float)StatsManager.instance.playerUpgradeSpeed.GetValueOrDefault(PlayerController.playerAvatarScript.steamID, 0) * 2f;
			num3 *= GameplayManager.instance.cameraAnimation;
			num = Mathf.Lerp(0f, num3, PlayerController.SprintSpeedLerp);
			SprintZoomCurrent = Mathf.Lerp(SprintZoomCurrent, num, 2f * Time.deltaTime);
		}
		else
		{
			SprintZoomCurrent = Mathf.Lerp(SprintZoomCurrent, 0f, 2f * Time.deltaTime);
		}
		if ((bool)PlayerController && PlayerController.playerAvatarScript.isTumbling)
		{
			num2 = PlayerController.playerAvatarScript.tumble.physGrabObject.rbVelocity.magnitude * 5f;
			num2 = Mathf.Clamp(num2, 0f, 30f);
			num2 *= GameplayManager.instance.cameraAnimation;
			TumbleVelocityZoom = Mathf.Lerp(TumbleVelocityZoom, num2, 2f * Time.deltaTime);
		}
		else
		{
			TumbleVelocityZoom = Mathf.Lerp(TumbleVelocityZoom, 0f, 2f * Time.deltaTime);
		}
		zoomCurrent = Mathf.LerpUnclamped(zoomPrev, zoomNew, OverrideZoomCurve.Evaluate(zoomLerp));
		if ((bool)PlayerController && SemiFunc.MenuLevel() && (bool)CameraNoPlayerTarget.instance)
		{
			zoomCurrent = CameraNoPlayerTarget.instance.cam.fieldOfView;
		}
		float value = zoomCurrent + SprintZoomCurrent + TumbleVelocityZoom;
		if ((bool)PlayerController && (bool)PlayerController.playerAvatarScript && PlayerController.playerAvatarScript.localCamera.GetOverrideActive())
		{
			value = zoomCurrent;
		}
		zoomFinal = Mathf.Clamp(value, MinimumZoom, MaximumZoom);
		if ((bool)PlayerController)
		{
			float value2 = Mathf.Max(zoomCurrent, zoomNew) + Mathf.Max(SprintZoomCurrent, num) + Mathf.Max(TumbleVelocityZoom, num2);
			if ((bool)PlayerController.playerAvatarScript && PlayerController.playerAvatarScript.localCamera.GetOverrideActive())
			{
				value2 = Mathf.Max(zoomCurrent, zoomNew);
			}
			SemiFunc.PlayerCameraVisibilityOverride(Mathf.Clamp(value2, MinimumZoom, MaximumZoom));
		}
		if ((bool)PlayerController && (bool)SpectateCamera.instance)
		{
			return;
		}
		foreach (Camera cam in cams)
		{
			cam.fieldOfView = zoomFinal;
		}
	}
}
