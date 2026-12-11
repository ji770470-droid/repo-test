using System;
using UnityEngine;

public sealed class ExpressionWheelPortraitCache : IDisposable
{
	private readonly PlayerExpression expression;

	private readonly PlayerAvatarVisuals visuals;

	private readonly Camera camera;

	private readonly PlayerEyes eyes;

	private readonly RenderTexture[] portraits;

	private readonly bool[] portraitReady;

	private readonly Transform[] poseTransforms;

	private readonly Vector3[] posePositions;

	private readonly Quaternion[] poseRotations;

	private readonly Vector3[] poseScales;

	private int appearanceHash = int.MinValue;

	private float retryTime;

	public ExpressionWheelPortraitCache(PlayerExpression playerExpression, PlayerAvatarVisuals playerVisuals, Camera previewCamera)
	{
		expression = playerExpression;
		visuals = playerVisuals;
		camera = previewCamera;
		eyes = visuals.playerEyes;
		portraits = new RenderTexture[expression.expressions.Count];
		portraitReady = new bool[portraits.Length];
		poseTransforms = new Transform[23]
		{
			visuals.leanTransform, visuals.tiltTransform, visuals.bodyTopUpTransform, visuals.bodyTopSideTransform, visuals.headLookAtTransform, visuals.headUpTransform, visuals.headSideTransform, eyes.eyeLeft, eyes.eyeRight, expression.eyelidLeftScale,
			expression.eyelidRightScale, expression.leftUpperEyelidRotationX, expression.leftUpperEyeLidRotationZ, expression.leftLowerEyelidRotationX, expression.leftLowerEyelidRotationZ, expression.rightUpperEyelidRotationX, expression.rightUpperEyelidRotationZ, expression.rightLowerEyelidRotationX, expression.rightLowerEyelidRotationZ, expression.pupilLeftScale,
			expression.pupilRightScale, expression.pupilLeftRotationOffset, expression.pupilRightRotationOffset
		};
		posePositions = new Vector3[poseTransforms.Length];
		poseRotations = new Quaternion[poseTransforms.Length];
		poseScales = new Vector3[poseTransforms.Length];
	}

	public Texture Get(int index)
	{
		if (index < 1 || index >= portraits.Length)
		{
			return null;
		}
		RenderTexture renderTexture = portraits[index];
		if (!portraitReady[index] || !renderTexture || !renderTexture.IsCreated())
		{
			return null;
		}
		return renderTexture;
	}

	public void Tick()
	{
		if (!camera || !eyes || !expression || !visuals || Time.unscaledTime < retryTime)
		{
			return;
		}
		int num = AppearanceHashGet();
		if (appearanceHash != num)
		{
			appearanceHash = num;
			Array.Clear(portraitReady, 0, portraitReady.Length);
		}
		int num2 = portraits.Length - 1;
		for (int i = 0; i < num2; i++)
		{
			int num3 = CaptureOrderIndexGet(i);
			RenderTexture renderTexture = portraits[num3];
			if (!portraitReady[num3] || !renderTexture || !renderTexture.IsCreated())
			{
				CaptureTry(num3);
				break;
			}
		}
	}

	private int CaptureOrderIndexGet(int captureStep)
	{
		if (captureStep == 0)
		{
			return 1;
		}
		bool num = captureStep % 2 == 0;
		int num2 = captureStep / 2;
		if (!num)
		{
			return num2 + 2;
		}
		return portraits.Length - num2;
	}

	private void CaptureTry(int expressionIndex)
	{
		try
		{
			portraitReady[expressionIndex] = false;
			Capture(expressionIndex);
			portraitReady[expressionIndex] = true;
		}
		catch (Exception exception)
		{
			retryTime = Time.unscaledTime + 5f;
			Debug.LogException(exception);
		}
	}

	private int AppearanceHashGet()
	{
		PlayerCosmetics playerCosmetics = visuals.playerCosmetics;
		int num = expression.GetInstanceID();
		if (!playerCosmetics)
		{
			return num;
		}
		foreach (int item in playerCosmetics.cosmeticEquippedRaw)
		{
			num = num * 31 + item;
		}
		if (playerCosmetics.colorsEquipped != null)
		{
			int[] colorsEquipped = playerCosmetics.colorsEquipped;
			foreach (int num2 in colorsEquipped)
			{
				num = num * 31 + num2;
			}
		}
		return num;
	}

	private void Capture(int index)
	{
		RenderTexture renderTexture = portraits[index];
		if (!renderTexture)
		{
			renderTexture = new RenderTexture(128, 128, 24, RenderTextureFormat.ARGB32)
			{
				name = "Expression Wheel Portrait " + index,
				filterMode = FilterMode.Bilinear,
				wrapMode = TextureWrapMode.Clamp,
				useMipMap = false,
				autoGenerateMips = false,
				antiAliasing = 1,
				hideFlags = HideFlags.DontSave
			};
			portraits[index] = renderTexture;
		}
		if (!renderTexture.IsCreated() && !renderTexture.Create())
		{
			throw new InvalidOperationException("expression portrait render texture could not be created");
		}
		RenderTexture active = RenderTexture.active;
		Matrix4x4 projectionMatrix = camera.projectionMatrix;
		RenderTexture targetTexture = camera.targetTexture;
		Vector3 position = camera.transform.position;
		Quaternion rotation = camera.transform.rotation;
		bool orthographic = camera.orthographic;
		float orthographicSize = camera.orthographicSize;
		float fieldOfView = camera.fieldOfView;
		float aspect = camera.aspect;
		float nearClipPlane = camera.nearClipPlane;
		float farClipPlane = camera.farClipPlane;
		Rect rect = camera.rect;
		CameraClearFlags clearFlags = camera.clearFlags;
		Color backgroundColor = camera.backgroundColor;
		bool activeSelf = expression.eyelidLeft.activeSelf;
		bool activeSelf2 = expression.eyelidRight.activeSelf;
		PoseSave();
		try
		{
			ExpressionSettings expressionSettings = expression.expressions[index];
			visuals.leanTransform.localRotation = Quaternion.identity;
			visuals.tiltTransform.localRotation = Quaternion.identity;
			visuals.bodyTopUpTransform.localRotation = Quaternion.identity;
			visuals.bodyTopSideTransform.localRotation = Quaternion.identity;
			visuals.headLookAtTransform.localRotation = Quaternion.identity;
			visuals.headSideTransform.localRotation = Quaternion.identity;
			visuals.headUpTransform.localRotation = Quaternion.Euler(expressionSettings.headTiltAmount, 0f, 0f);
			eyes.eyeLeft.localRotation = Quaternion.identity;
			eyes.eyeRight.localRotation = Quaternion.identity;
			expression.eyelidLeft.SetActive(value: true);
			expression.eyelidRight.SetActive(value: true);
			expression.eyelidLeftScale.localScale = Vector3.one;
			expression.eyelidRightScale.localScale = Vector3.one;
			EyePoseSet(expressionSettings.leftEye, expression.leftUpperEyelidRotationX, expression.leftUpperEyeLidRotationZ, expression.leftLowerEyelidRotationX, expression.leftLowerEyelidRotationZ, expression.pupilLeftScale);
			EyePoseSet(expressionSettings.rightEye, expression.rightUpperEyelidRotationX, expression.rightUpperEyelidRotationZ, expression.rightLowerEyelidRotationX, expression.rightLowerEyelidRotationZ, expression.pupilRightScale);
			Vector3 vector = (eyes.eyeLeft.position + eyes.eyeRight.position) * 0.5f;
			float num = Vector3.Distance(eyes.eyeLeft.position, eyes.eyeRight.position);
			float num2 = 2f;
			float orthographicSize2 = Mathf.Max(0.18f, num * 1.8f) / num2;
			camera.transform.position = vector - camera.transform.forward * 1f;
			camera.orthographic = true;
			camera.orthographicSize = orthographicSize2;
			camera.nearClipPlane = 0.01f;
			camera.farClipPlane = 4f;
			camera.aspect = 1f;
			camera.rect = new Rect(0f, 0f, 1f, 1f);
			camera.clearFlags = CameraClearFlags.Color;
			camera.backgroundColor = Color.clear;
			camera.targetTexture = renderTexture;
			camera.ResetProjectionMatrix();
			camera.Render();
		}
		finally
		{
			PoseRestore();
			expression.eyelidLeft.SetActive(activeSelf);
			expression.eyelidRight.SetActive(activeSelf2);
			camera.targetTexture = targetTexture;
			camera.transform.SetPositionAndRotation(position, rotation);
			camera.orthographic = orthographic;
			camera.orthographicSize = orthographicSize;
			camera.fieldOfView = fieldOfView;
			camera.nearClipPlane = nearClipPlane;
			camera.farClipPlane = farClipPlane;
			camera.rect = rect;
			camera.aspect = aspect;
			camera.clearFlags = clearFlags;
			camera.backgroundColor = backgroundColor;
			camera.projectionMatrix = projectionMatrix;
			RenderTexture.active = active;
		}
	}

	private static void EyePoseSet(EyeSettings settings, Transform upperClosed, Transform upperAngle, Transform lowerClosed, Transform lowerAngle, Transform pupil)
	{
		upperClosed.localRotation = Quaternion.Euler(settings.upperLidClosedPercent, 0f, 0f);
		upperAngle.localRotation = Quaternion.Euler(0f, 0f, settings.upperLidAngle);
		lowerClosed.localRotation = Quaternion.Euler(settings.lowerLidClosedPercent, 0f, 0f);
		lowerAngle.localRotation = Quaternion.Euler(0f, 0f, settings.lowerLidAngle);
		pupil.localScale = Vector3.one * Mathf.Clamp(settings.pupilSize, 0.25f, 2.5f);
	}

	private void PoseSave()
	{
		for (int i = 0; i < poseTransforms.Length; i++)
		{
			Transform transform = poseTransforms[i];
			posePositions[i] = transform.localPosition;
			poseRotations[i] = transform.localRotation;
			poseScales[i] = transform.localScale;
		}
	}

	private void PoseRestore()
	{
		for (int i = 0; i < poseTransforms.Length; i++)
		{
			Transform obj = poseTransforms[i];
			obj.localPosition = posePositions[i];
			obj.localRotation = poseRotations[i];
			obj.localScale = poseScales[i];
		}
	}

	public void Dispose()
	{
		RenderTexture[] array = portraits;
		foreach (RenderTexture renderTexture in array)
		{
			if ((bool)renderTexture)
			{
				renderTexture.Release();
				UnityEngine.Object.Destroy(renderTexture);
			}
		}
	}
}
