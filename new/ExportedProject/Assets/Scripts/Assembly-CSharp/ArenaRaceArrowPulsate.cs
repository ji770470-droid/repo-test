using UnityEngine;

public class ArenaRaceArrowPulsate : MonoBehaviour
{
	public Light lightSource;

	public Renderer meshRenderer;

	[SerializeField]
	private float pulsateSpeed = 2f;

	[SerializeField]
	private float emissionIntensity = 2.1f;

	[SerializeField]
	private float lightMaxIntensity = 4f;

	[SerializeField]
	private Gradient colorGradient;

	private Material material;

	private void Start()
	{
		material = meshRenderer.material;
	}

	private void Update()
	{
		float num = (Mathf.Sin(Time.time * pulsateSpeed + base.transform.localPosition.z) + 1f) * 0.5f;
		if (SemiFunc.Photosensitivity())
		{
			num = 1f;
		}
		Color color = colorGradient.Evaluate(num);
		material.SetColor("_EmissionColor", color * Mathf.Pow(2f, Mathf.Lerp(0f, emissionIntensity, num)));
		lightSource.intensity = Mathf.Lerp(0f, lightMaxIntensity, num);
		lightSource.color = color;
	}
}
