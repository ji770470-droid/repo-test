using UnityEngine;

public class CosmeticLookDown : MonoBehaviour
{
	public Transform directionTransform;

	public Transform targetTransform;

	[Space]
	public float lerpSpeed = 30f;

	internal float lookDownAmount;

	private void Update()
	{
		lookDownAmount = Vector3.Dot(directionTransform.forward, Vector3.down);
		Quaternion localRotation = targetTransform.localRotation;
		if (lookDownAmount > 0f)
		{
			targetTransform.up = Vector3.up;
			targetTransform.localRotation = SemiFunc.ClampTwist(targetTransform.localRotation, Vector3.up, 0f, 0f, out var _);
		}
		else
		{
			targetTransform.localEulerAngles = Vector3.zero;
		}
		targetTransform.localRotation = Quaternion.Lerp(localRotation, targetTransform.localRotation, lerpSpeed * Time.deltaTime);
	}
}
