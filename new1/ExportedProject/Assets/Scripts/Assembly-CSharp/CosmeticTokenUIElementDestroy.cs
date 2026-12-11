using UnityEngine;
using UnityEngine.UI;

public class CosmeticTokenUIElementDestroy : MonoBehaviour
{
	private float animationLerp;

	private float flip;

	public RawImage mainImage;

	public RectTransform animTransform;

	public RectTransform sheenTransform;

	[Space]
	public AnimationCurve scaleCurve;

	public AnimationCurve yCurve;

	public AnimationCurve xCurve;

	public AnimationCurve rotationCurve;

	public AnimationCurve sheenCurve;

	[Space]
	public ShakeAnimation shakeAnimationX;

	public ShakeAnimation shakeAnimationY;

	public ShakeAnimation shakeAnimationRotation;

	public RectTransform shakeTransform;

	private void Awake()
	{
		flip = 1f;
		if (Random.Range(0f, 1f) < 0.5f)
		{
			flip = -1f;
		}
		shakeAnimationX.Set(2f, 1f);
		shakeAnimationY.Set(2f, 1f);
		shakeAnimationRotation.Set(20f, 1f);
	}

	private void Update()
	{
		animationLerp += 1.5f * Time.deltaTime;
		animTransform.localScale = Vector2.LerpUnclamped(Vector2.zero, Vector2.one, scaleCurve.Evaluate(animationLerp));
		animTransform.localPosition = new Vector2(30f * xCurve.Evaluate(animationLerp) * flip, 30f * yCurve.Evaluate(animationLerp));
		animTransform.localRotation = Quaternion.Euler(0f, 0f, -400f * rotationCurve.Evaluate(animationLerp) * flip);
		sheenTransform.localPosition = new Vector2(Mathf.LerpUnclamped(-100f * flip, 100f * flip, sheenCurve.Evaluate(animationLerp)), 0f);
		shakeAnimationX.UpdateShake();
		shakeAnimationY.UpdateShake();
		shakeAnimationRotation.UpdateShake();
		shakeTransform.localPosition = new Vector2(shakeAnimationX.Get(), shakeAnimationY.Get());
		shakeTransform.localEulerAngles = new Vector3(0f, 0f, shakeAnimationRotation.Get());
		if (animationLerp > 1f)
		{
			Object.Destroy(base.gameObject);
		}
	}

	public void Setup()
	{
	}
}
