using UnityEngine;

public class CameraCrouchRotation : MonoBehaviour
{
	public static CameraCrouchRotation instance;

	public CameraCrouchPosition CameraCrouchPosition;

	[Space]
	public float Rotation;

	public float RotationSpeed;

	public AnimationCurve RotationCurveIntro;

	public AnimationCurve RotationCurveOutro;

	[HideInInspector]
	public float RotationLerp;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Start()
	{
		RotationLerp = 1f;
	}

	private void Update()
	{
		RotationLerp += Time.deltaTime * RotationSpeed;
		RotationLerp = Mathf.Clamp01(RotationLerp);
		float num = 0f;
		num = ((!CameraCrouchPosition.Active) ? (RotationCurveOutro.Evaluate(RotationLerp) * Rotation) : (RotationCurveIntro.Evaluate(RotationLerp) * Rotation));
		if ((bool)PlayerAvatar.instance && PlayerAvatar.instance.localCamera.GetOverrideActive())
		{
			num = 0f;
		}
		num *= GameplayManager.instance.cameraAnimation;
		base.transform.localRotation = Quaternion.Euler(num, 0f, 0f);
	}
}
