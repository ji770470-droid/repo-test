using System;
using UnityEngine;

public class BeamOutroAnimator : MonoBehaviour
{
	private LineRenderer lineRenderer;

	private Vector3 point1;

	private Vector3 point2;

	private int segments;

	private float baseWidth;

	private float baseWidthOscillation;

	private Vector3[] scrambleOffsets;

	private float progress;

	private float duration = 0.1f;

	private GameObject sphere1;

	private GameObject sphere2;

	private Vector3 sphere1StartScale;

	private Vector3 sphere2StartScale;

	private Light light1;

	private Light light2;

	private float light1StartIntensity;

	private float light2StartIntensity;

	public void Initialize(LineRenderer lr, Vector3 p1, Vector3 p2, int segs, float bw, float bwo, GameObject s1, GameObject s2, Light l1 = null, Light l2 = null, float dur = 0.1f)
	{
		lineRenderer = lr;
		point1 = p1;
		point2 = p2;
		segments = segs;
		baseWidth = bw;
		baseWidthOscillation = bwo;
		sphere1 = s1;
		sphere2 = s2;
		light1 = l1;
		light2 = l2;
		duration = dur;
		if ((bool)sphere1)
		{
			sphere1StartScale = sphere1.transform.localScale;
		}
		if ((bool)sphere2)
		{
			sphere2StartScale = sphere2.transform.localScale;
		}
		if ((bool)light1)
		{
			light1StartIntensity = light1.intensity;
		}
		if ((bool)light2)
		{
			light2StartIntensity = light2.intensity;
		}
		scrambleOffsets = new Vector3[segments];
		for (int i = 0; i < segments; i++)
		{
			scrambleOffsets[i] = new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f));
		}
		UnityEngine.Object.Destroy(base.gameObject, duration);
		if ((bool)sphere1)
		{
			UnityEngine.Object.Destroy(sphere1, duration);
		}
		if ((bool)sphere2)
		{
			UnityEngine.Object.Destroy(sphere2, duration);
		}
		if ((bool)light1)
		{
			UnityEngine.Object.Destroy(light1.gameObject, duration);
		}
		if ((bool)light2)
		{
			UnityEngine.Object.Destroy(light2.gameObject, duration);
		}
	}

	private void Update()
	{
		progress += Time.deltaTime / duration;
		if (progress > 1f)
		{
			progress = 1f;
		}
		float num = progress;
		float num2 = 1f - progress;
		for (int i = 0; i < segments; i++)
		{
			float num3 = (float)i / (float)(segments - 1);
			Vector3 vector = Vector3.Lerp(point1, point2, num3);
			float num4 = Mathf.Sin(num3 * MathF.PI);
			Vector3 vector2 = scrambleOffsets[i] * num4 * num * 0.15f;
			lineRenderer.SetPosition(i, vector + vector2);
		}
		float num5 = baseWidth * num2;
		float num6 = baseWidthOscillation * num2;
		lineRenderer.startWidth = num5 + Mathf.Sin(Time.time * 5f) * num6;
		lineRenderer.endWidth = num5 + Mathf.Cos(Time.time * 5f) * num6;
		if ((bool)sphere1)
		{
			sphere1.transform.localScale = sphere1StartScale * num2;
		}
		if ((bool)sphere2)
		{
			sphere2.transform.localScale = sphere2StartScale * num2;
		}
		if ((bool)light1)
		{
			light1.intensity = light1StartIntensity * num2;
		}
		if ((bool)light2)
		{
			light2.intensity = light2StartIntensity * num2;
		}
	}
}
