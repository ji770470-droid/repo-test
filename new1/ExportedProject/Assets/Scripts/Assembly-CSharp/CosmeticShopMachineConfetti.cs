using System.Collections.Generic;
using UnityEngine;

public class CosmeticShopMachineConfetti : MonoBehaviour
{
	public GameObject activeObject;

	private float activeTimer;

	[Space]
	public ParticleSystem smoke;

	public List<Gradient> smokeGradients;

	[Space]
	public ParticleSystem fastLines;

	public List<Gradient> fastLinesGradients;

	[Space]
	public ParticleSystem swirlLines;

	public List<Gradient> swirlLinesGradients;

	[Space]
	public ParticleSystem sparkles;

	public List<Gradient> sparklesGradients;

	[Space]
	public List<ParticleSystem> confetti;

	public List<Gradient> confettiGradients;

	private void Awake()
	{
		activeObject.SetActive(value: false);
	}

	private void Update()
	{
		if (activeTimer > 0f)
		{
			activeTimer -= Time.deltaTime;
			if (activeTimer <= 0f)
			{
				activeObject.SetActive(value: false);
			}
		}
	}

	public void Set(SemiFunc.Rarity _rarity)
	{
		activeObject.SetActive(value: true);
		activeTimer = 3f;
		ParticleSystem.ColorOverLifetimeModule colorOverLifetime = smoke.colorOverLifetime;
		colorOverLifetime.color = smokeGradients[(int)_rarity];
		ParticleSystem.ColorOverLifetimeModule colorOverLifetime2 = fastLines.colorOverLifetime;
		colorOverLifetime2.color = fastLinesGradients[(int)_rarity];
		ParticleSystem.ColorOverLifetimeModule colorOverLifetime3 = swirlLines.colorOverLifetime;
		colorOverLifetime3.color = swirlLinesGradients[(int)_rarity];
		ParticleSystem.ColorOverLifetimeModule colorOverLifetime4 = sparkles.colorOverLifetime;
		colorOverLifetime4.color = sparklesGradients[(int)_rarity];
		foreach (ParticleSystem item in confetti)
		{
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime5 = item.colorOverLifetime;
			colorOverLifetime5.color = confettiGradients[(int)_rarity];
		}
	}
}
