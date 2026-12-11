using UnityEngine;

public class RockingChair : MonoBehaviour
{
	public Transform pivot;

	public AnimationCurve animCurve;

	public AnimationCurve animCurveY;

	private float lerp;

	private float speed = 0.5f;

	private float rotationXMultiplier = 15f;

	private float positionZMultiplier = 0.1f;

	private void Update()
	{
		lerp = (lerp + Time.deltaTime * speed) % 1f;
		float num = animCurve.Evaluate(lerp);
		float z = (num - 0.5f) * positionZMultiplier;
		float x = (num - 0.5f) * rotationXMultiplier;
		pivot.localRotation = Quaternion.Euler(x, 0f, 0f);
		pivot.localPosition = new Vector3(0f, 0f, z);
	}
}
