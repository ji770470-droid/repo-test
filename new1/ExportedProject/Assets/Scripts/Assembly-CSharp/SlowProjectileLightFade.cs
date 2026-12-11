using UnityEngine;

public class SlowProjectileLightFade : MonoBehaviour
{
	internal Light targetLight;

	internal float startIntensity;

	internal float startRange;

	internal float peakIntensity;

	internal float peakRange;

	internal float fadeUpDuration;

	internal float fadeHoldDuration;

	internal float fadeDownDuration;

	[SerializeField]
	internal AnimationCurve fadeDownCurve;

	private float fadeTimer;

	private int fadePhase;

	private void Update()
	{
		fadeTimer += Time.deltaTime;
		if (fadePhase == 0)
		{
			float num = Mathf.Clamp01(fadeTimer / fadeUpDuration);
			targetLight.intensity = Mathf.Lerp(startIntensity, peakIntensity, num);
			targetLight.range = Mathf.Lerp(startRange, peakRange, num);
			if (num >= 1f)
			{
				fadePhase = 1;
				fadeTimer = 0f;
			}
		}
		else if (fadePhase == 1)
		{
			if (fadeTimer >= fadeHoldDuration)
			{
				fadePhase = 2;
				fadeTimer = 0f;
			}
		}
		else
		{
			float num2 = Mathf.Clamp01(fadeTimer / fadeDownDuration);
			targetLight.intensity = Mathf.Lerp(0f, peakIntensity, fadeDownCurve.Evaluate(num2));
			targetLight.range = Mathf.Lerp(0f, peakRange, fadeDownCurve.Evaluate(num2));
			if (num2 >= 1f)
			{
				Object.Destroy(base.gameObject);
			}
		}
	}
}
