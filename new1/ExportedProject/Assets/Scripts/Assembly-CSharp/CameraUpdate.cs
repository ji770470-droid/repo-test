using System.Collections.Generic;
using UnityEngine;

public class CameraUpdate : MonoBehaviour
{
	public float updateRate = 0.5f;

	private float updateTimer;

	public Color ambientLight = Color.black;

	public List<Camera> cams;

	private void Awake()
	{
		foreach (Camera cam in cams)
		{
			cam.enabled = false;
		}
	}

	private void LateUpdate()
	{
		if (updateTimer <= 0f - updateRate)
		{
			Color color = RenderSettings.ambientLight;
			RenderSettings.ambientLight = ambientLight;
			foreach (Camera cam in cams)
			{
				cam.Render();
			}
			RenderSettings.ambientLight = color;
			updateTimer += updateRate;
		}
		else
		{
			updateTimer -= Time.deltaTime;
		}
	}
}
