using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerDeathEffects : MonoBehaviour
{
	private bool triggered;

	public PlayerAvatarVisuals playerAvatarVisuals;

	[Space]
	public Transform followTransform;

	public Transform enableTransform;

	[Space]
	public Light deathLight;

	private float deathLightIntensityDefault;

	public ParticleSystem smokeParticles;

	public ParticleSystem fireParticles;

	public ParticleSystem bitWeakParticles;

	public ParticleSystem bitStrongParticles;

	public HurtCollider hurtCollider;

	private float hurtColliderTime = 0.5f;

	private float hurtColliderTimer;

	[Space]
	public CosmeticCategoryAsset headCategory;

	[Space]
	public Sound deathSound;

	private void Start()
	{
		deathLightIntensityDefault = deathLight.intensity;
	}

	private void Update()
	{
		base.transform.position = followTransform.position;
		base.transform.rotation = followTransform.rotation;
		if (!triggered)
		{
			return;
		}
		deathLight.intensity = Mathf.Lerp(deathLight.intensity, 0f, Time.deltaTime * 1f);
		if (smokeParticles.isStopped && bitWeakParticles.isStopped && bitStrongParticles.isStopped && deathLight.intensity < 0.01f)
		{
			base.gameObject.SetActive(value: false);
		}
		if (hurtColliderTimer > 0f)
		{
			hurtColliderTimer -= Time.deltaTime;
			if (hurtColliderTimer <= 0f)
			{
				hurtCollider.gameObject.SetActive(value: false);
			}
		}
	}

	public void Trigger()
	{
		Gradient gradient = new Gradient();
		gradient.mode = GradientMode.Fixed;
		gradient.SetKeys(GetColors(), new GradientAlphaKey[2]
		{
			new GradientAlphaKey(1f, 0f),
			new GradientAlphaKey(1f, 1f)
		});
		ParticleSystem.MainModule main = bitWeakParticles.main;
		ParticleSystem.MinMaxGradient startColor = main.startColor;
		startColor.mode = ParticleSystemGradientMode.RandomColor;
		startColor.gradient = gradient;
		main.startColor = startColor;
		ParticleSystem.MainModule main2 = bitStrongParticles.main;
		ParticleSystem.MinMaxGradient startColor2 = main2.startColor;
		startColor2.mode = ParticleSystemGradientMode.RandomColor;
		startColor2.gradient = gradient;
		main2.startColor = startColor2;
		GameDirector.instance.CameraShake.ShakeDistance(5f, 3f, 8f, base.transform.position, 0.5f);
		GameDirector.instance.CameraImpact.ShakeDistance(5f, 3f, 8f, base.transform.position, 0.1f);
		triggered = true;
		enableTransform.gameObject.SetActive(value: true);
		hurtCollider.gameObject.SetActive(value: true);
		hurtColliderTimer = hurtColliderTime;
		deathSound.Play(base.transform.position);
		smokeParticles.gameObject.SetActive(value: true);
		smokeParticles.Play();
		fireParticles.gameObject.SetActive(value: true);
		fireParticles.Play();
		bitWeakParticles.gameObject.SetActive(value: true);
		bitWeakParticles.Play();
		bitStrongParticles.gameObject.SetActive(value: true);
		bitStrongParticles.Play();
	}

	private GradientColorKey[] GetColors()
	{
		List<Color> list = new List<Color>();
		for (int i = 0; i < Enum.GetValues(typeof(SemiFunc.CosmeticType)).Length; i++)
		{
			if (list.Count >= 8)
			{
				break;
			}
			bool flag = false;
			foreach (CosmeticCategoryAsset cosmeticCategoryAsset in MetaManager.instance.CosmeticCategoryAssets)
			{
				if (cosmeticCategoryAsset.typeList.Contains((SemiFunc.CosmeticType)i) && cosmeticCategoryAsset == headCategory)
				{
					flag = true;
					break;
				}
			}
			if (flag)
			{
				continue;
			}
			if (MetaManager.instance.cosmeticTypeAssets[i].meshSwitch)
			{
				bool flag2 = false;
				foreach (Cosmetic item in playerAvatarVisuals.playerCosmetics.cosmeticEquipped)
				{
					CosmeticAsset cosmeticAsset = item.cosmeticAsset;
					if ((bool)cosmeticAsset && cosmeticAsset.type == (SemiFunc.CosmeticType)i)
					{
						if (cosmeticAsset.tintable)
						{
							SemiColor semiColor = MetaManager.instance.colors[Mathf.Max(0, playerAvatarVisuals.playerCosmetics.colorsEquipped[i])];
							list.Add(semiColor.color);
						}
						flag2 = true;
						break;
					}
				}
				if (!flag2)
				{
					SemiColor semiColor2 = MetaManager.instance.colors[Mathf.Max(0, playerAvatarVisuals.playerCosmetics.colorsEquipped[i])];
					list.Add(semiColor2.color);
				}
				continue;
			}
			foreach (Cosmetic item2 in playerAvatarVisuals.playerCosmetics.cosmeticEquipped)
			{
				CosmeticAsset cosmeticAsset2 = item2.cosmeticAsset;
				if ((bool)cosmeticAsset2 && cosmeticAsset2.type == (SemiFunc.CosmeticType)i && cosmeticAsset2.tintable)
				{
					SemiColor semiColor3 = MetaManager.instance.colors[Mathf.Max(0, playerAvatarVisuals.playerCosmetics.colorsEquipped[i])];
					list.Add(semiColor3.color);
				}
			}
		}
		GradientColorKey[] array = new GradientColorKey[list.Count];
		int num = 0;
		float num2 = 0f;
		float num3 = 1f / (float)list.Count;
		foreach (Color item3 in list)
		{
			array[num] = new GradientColorKey(item3, num2);
			num2 += num3;
			num++;
		}
		return array;
	}

	public void Reset()
	{
		base.gameObject.SetActive(value: true);
		triggered = false;
		deathLight.intensity = deathLightIntensityDefault;
		enableTransform.gameObject.SetActive(value: false);
	}
}
