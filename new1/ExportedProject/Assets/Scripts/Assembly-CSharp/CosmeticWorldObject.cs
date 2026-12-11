using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class CosmeticWorldObject : MonoBehaviour
{
	public enum BlinkType
	{
		None = 0,
		HealthHigh = 1,
		HealthMedium = 2,
		HealthLow = 3,
		Extraction = 4,
		Healed = 5,
		Exploding = 6
	}

	[Serializable]
	public class BlinkClass
	{
		public BlinkType type;

		[Space]
		public bool soundPlayOnce;

		public Sound sound;

		[Space]
		public int blinkCount;

		[Space]
		public float blinkIntervalOn;

		public float blinkIntervalOff;
	}

	internal PhysGrabObject physGrabObject;

	private NotValuableObject notValuableObject;

	private PhotonView photonView;

	internal Vector3 spawnPosition;

	private RoomVolumeCheck roomVolumeCheck;

	internal ValuableVolumeDebugDisplay valuableVolumeDebugDisplay;

	private ValuableDiscoverCustom discoverCustom;

	public SemiFunc.Rarity rarity;

	internal bool inExtraction;

	public CosmeticWorldObjectHealth health;

	public Gradient healthGradient;

	private int materialColorProperty = Shader.PropertyToID("_Color");

	private int materialEmissionProperty = Shader.PropertyToID("_EmissionColor");

	public SpringFloat healthAmountSpring;

	private float healthAmountTarget;

	public AnimationCurve healthFlashCurve;

	private float healthFlashLerp;

	private float healTimer;

	private PhysGrabObjectGrabArea grabArea;

	private bool healButtonState;

	public MeshRenderer blinkRenderer;

	public AnimationCurve blinkCurve;

	private Color blinkMaterialColor;

	private float blinkMaterialColorLerp;

	public List<BlinkClass> blinkSetups;

	private Material blinkMaterial;

	private Color blinkMaterialDefault;

	private BlinkType blinkType;

	private BlinkClass blinkClass;

	private bool blinking;

	private bool blinkState;

	private int blinkCount;

	private float blinkTimer;

	private bool exploding;

	private float explodingTime;

	private float explodingTimer;

	[Space]
	public SpringQuaternion ringRotationSpring;

	private Quaternion ringRotationTarget = Quaternion.identity;

	private Quaternion ringRotationTargetSpring = Quaternion.identity;

	private float ringRotationTargetCooldown;

	public SpringFloat buttonSpring;

	public Sound soundRingMove;

	public Sound soundButtonPress;

	public Sound soundButtonRelease;

	[Space]
	public Sound soundExplodingStart;

	public Sound soundExplodingLoop;

	public List<ParticleSystem> particlesExploding;

	private bool tutorialActive;

	private ParticleScriptExplosion particleScriptExplosion;

	private void Awake()
	{
		blinkMaterial = blinkRenderer.material;
		blinkMaterialDefault = blinkMaterial.GetColor(materialEmissionProperty);
		photonView = GetComponent<PhotonView>();
		spawnPosition = base.transform.position;
		physGrabObject = GetComponent<PhysGrabObject>();
		notValuableObject = GetComponent<NotValuableObject>();
		valuableVolumeDebugDisplay = GetComponent<ValuableVolumeDebugDisplay>();
		roomVolumeCheck = GetComponent<RoomVolumeCheck>();
		grabArea = GetComponent<PhysGrabObjectGrabArea>();
		discoverCustom = GetComponent<ValuableDiscoverCustom>();
		particleScriptExplosion = GetComponent<ParticleScriptExplosion>();
	}

	private void Start()
	{
		if (!LevelGenerator.Instance.Generated)
		{
			ValuableDirector.instance.cosmeticWorldObjectSpawnAmount++;
		}
		RoundDirector.instance.cosmeticWorldObjects.Add(this);
		if (TutorialDirector.instance.TutorialSettingCheck(DataDirector.Setting.TutorialCosmeticWorldObject1, 1))
		{
			tutorialActive = true;
		}
	}

	private void Update()
	{
		BlinkLogic();
		ExtractionEnterLogic();
		ExplodingLogic();
		HealthLogic();
		TutorialLogic();
	}

	private void HealthLogic()
	{
		float num = (float)notValuableObject.healthCurrent / (float)notValuableObject.healthMax;
		if (num != healthAmountTarget && SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (num < healthAmountTarget)
			{
				if ((double)num > 0.66)
				{
					BlinkStart(BlinkType.HealthHigh);
				}
				else if ((double)num > 0.33)
				{
					BlinkStart(BlinkType.HealthMedium);
				}
				else
				{
					BlinkStart(BlinkType.HealthLow);
				}
			}
			else if (num > healthAmountTarget)
			{
				BlinkStart(BlinkType.Healed, _forced: true);
			}
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("HealthUpdateRPC", RpcTarget.All, num);
			}
			else
			{
				HealthUpdateRPC(num);
			}
		}
		float num2 = SemiFunc.SpringFloatGet(healthAmountSpring, healthAmountTarget);
		if (healthFlashLerp < 1f)
		{
			healthFlashLerp += 3f * Time.deltaTime;
			healthFlashLerp = Mathf.Clamp01(healthFlashLerp);
		}
		Color value = Color.Lerp(Color.white, healthGradient.Evaluate(num2), healthFlashLerp);
		health.healthMaterial.SetColor(materialColorProperty, value);
		health.healthMaterial.SetColor(materialEmissionProperty, value);
		health.healthTransform.localScale = new Vector3(num2, health.healthTransform.localScale.y, health.healthTransform.localScale.z);
		float num3 = Vector3.Dot(health.forwardTransform.forward, Vector3.up);
		if (num3 < 0.75f && num3 > -0.75f)
		{
			health.rotationHelperTransform.rotation = Quaternion.LookRotation(Vector3.up);
			ringRotationTarget = health.rotationHelperTransform.localRotation;
			ringRotationTarget.eulerAngles = new Vector3(0f, ringRotationTarget.eulerAngles.y, 0f);
			health.rotationHelperTransform.localRotation = Quaternion.identity;
		}
		if (ringRotationTargetCooldown <= 0f)
		{
			if (ringRotationTargetSpring != ringRotationTarget)
			{
				Quaternion quaternion = ringRotationTargetSpring;
				ringRotationTargetSpring = Quaternion.RotateTowards(ringRotationTargetSpring, ringRotationTarget, 45f);
				if (Quaternion.Angle(ringRotationTargetSpring, ringRotationTarget) < 10f)
				{
					ringRotationTargetSpring = ringRotationTarget;
				}
				float num4 = Quaternion.Angle(quaternion, ringRotationTargetSpring);
				if (num4 >= 10f)
				{
					soundRingMove.Pitch = 2f - Mathf.Clamp01(num4 / 45f) * 1.5f;
					soundRingMove.Play(physGrabObject.centerPoint);
				}
			}
			ringRotationTargetCooldown = 0.2f;
		}
		else
		{
			ringRotationTargetCooldown -= Time.deltaTime;
		}
		if (float.IsNaN(ringRotationSpring.lastRotation.normalized.eulerAngles.x))
		{
			ringRotationSpring.lastRotation = Quaternion.identity;
			ringRotationTargetSpring = Quaternion.identity;
		}
		Quaternion quaternion2 = SemiFunc.SpringQuaternionGet(ringRotationSpring, ringRotationTargetSpring);
		if (health.ringTransform.localRotation != quaternion2)
		{
			health.ringTransform.localRotation = quaternion2;
		}
		foreach (PhysGrabber listOfAllGrabber in grabArea.listOfAllGrabbers)
		{
			listOfAllGrabber.OverrideGrabPoint(grabArea.grabAreas[0].grabAreaTransform);
			listOfAllGrabber.OverrideColorToGreen();
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (grabArea.listOfAllGrabbers.Count > 0)
			{
				healTimer += Time.deltaTime;
				if (healTimer >= 1f)
				{
					foreach (PhysGrabber listOfAllGrabber2 in grabArea.listOfAllGrabbers)
					{
						PlayerAvatar playerAvatar = listOfAllGrabber2.playerAvatar;
						if (notValuableObject.healthCurrent != notValuableObject.healthMax && playerAvatar.playerHealth.health > 10)
						{
							notValuableObject.healthCurrent += 20;
							notValuableObject.healthCurrent = Mathf.Clamp(notValuableObject.healthCurrent, 0, notValuableObject.healthMax);
							playerAvatar.playerHealth.HurtOther(10, Vector3.zero, savingGrace: false, -1, hurtByHeal: true);
						}
					}
					healTimer = 0f;
				}
			}
			else
			{
				healTimer = 0f;
			}
		}
		if (grabArea.listOfAllGrabbers.Count > 0)
		{
			if (!healButtonState)
			{
				healButtonState = true;
				soundButtonPress.Play(physGrabObject.centerPoint);
				health.grabIconMaterial.SetColor(materialEmissionProperty, health.grabIconColorActive);
				health.grabIconMaterial.mainTextureOffset = new Vector2(0.5f, 0f);
				buttonSpring.springVelocity = -15f;
			}
			health.buttonTransform.localScale = new Vector3(1f, 1f, SemiFunc.SpringFloatGet(buttonSpring, 0.5f));
		}
		else
		{
			if (healButtonState)
			{
				healButtonState = false;
				soundButtonRelease.Play(physGrabObject.centerPoint);
				health.grabIconMaterial.SetColor(materialEmissionProperty, health.grabIconColorInactive);
				health.grabIconMaterial.mainTextureOffset = new Vector2(0f, 0f);
				buttonSpring.springVelocity = 20f;
			}
			health.buttonTransform.localScale = new Vector3(1f, 1f, SemiFunc.SpringFloatGet(buttonSpring, 1f));
		}
	}

	[PunRPC]
	private void HealthUpdateRPC(float _healthAmount, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			healthAmountTarget = _healthAmount;
			healthFlashLerp = 0f;
		}
	}

	private void BlinkLogic()
	{
		if (blinking)
		{
			blinkTimer -= Time.deltaTime;
			if (blinkTimer <= 0f)
			{
				if (blinkState)
				{
					blinkTimer = blinkClass.blinkIntervalOn;
					if (blinkClass.type != BlinkType.Exploding)
					{
						blinkCount++;
					}
					if (blinkCount >= blinkClass.blinkCount)
					{
						blinking = false;
					}
					blinkState = false;
				}
				else
				{
					blinkTimer = blinkClass.blinkIntervalOff;
					if (!blinkClass.soundPlayOnce || blinkCount == 0)
					{
						if (blinkClass.type == BlinkType.Exploding)
						{
							blinkClass.sound.Pitch = 1f + explodingTime * 0.25f;
							blinkClass.sound.Play(physGrabObject.centerPoint);
						}
						else
						{
							blinkClass.sound.Play(physGrabObject.centerPoint);
						}
					}
					blinkState = true;
				}
				blinkMaterialColorLerp = 0f;
			}
		}
		if (blinkMaterialColorLerp < 1f)
		{
			blinkMaterialColorLerp += 15f * Time.deltaTime;
			if (blinkState)
			{
				blinkMaterialColor = Color.Lerp(blinkMaterialDefault, Color.black, blinkCurve.Evaluate(blinkMaterialColorLerp));
			}
			else
			{
				blinkMaterialColor = Color.Lerp(Color.black, blinkMaterialDefault, blinkCurve.Evaluate(blinkMaterialColorLerp));
			}
			blinkMaterial.SetColor(materialEmissionProperty, blinkMaterialColor);
		}
	}

	private void BlinkStart(BlinkType _type, bool _forced = false)
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && (_forced || !blinking || _type > blinkType))
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("BlinkStartRPC", RpcTarget.All, _type);
			}
			else
			{
				BlinkStartRPC(_type);
			}
		}
	}

	[PunRPC]
	private void BlinkStartRPC(BlinkType _type, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			blinkType = _type;
			blinkClass = blinkSetups.Find((BlinkClass x) => x.type == blinkType);
			blinking = true;
			blinkState = false;
			blinkCount = 0;
			blinkTimer = 0f;
		}
	}

	private void ExtractionEnterLogic()
	{
		if (inExtraction != roomVolumeCheck.inExtractionPoint)
		{
			inExtraction = roomVolumeCheck.inExtractionPoint;
			if (inExtraction)
			{
				BlinkStart(BlinkType.Extraction);
			}
		}
	}

	public void Extract()
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("ExtractRPC", RpcTarget.All);
		}
		else
		{
			ExtractRPC();
		}
		physGrabObject.DestroyPhysGrabObject();
	}

	[PunRPC]
	private void ExtractRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info) || !inExtraction)
		{
			return;
		}
		int count = RoundDirector.instance.cosmeticWorldObjectsExtracted.Count;
		int num = ValuableDirector.instance.CosmeticWorldObjectLevelLoopsClampedGet();
		if (ValuableDirector.instance.cosmeticWorldObjectDebug == ValuableDirector.CosmeticWorldObjectDebug.Normal && count > num)
		{
			if (!Debug.isDebugBuild)
			{
				return;
			}
			Debug.LogError($"Attempted to extract more cosmetic boxes than expected. This will not work in release versions! [Extracted: {count}, Expected: {num}]");
		}
		CosmeticWorldObjectUI.instance.Add(rarity);
		RoundDirector.instance.CosmeticWorldObjectExtracted(rarity);
	}

	private void ExplodingLogic()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (!exploding && notValuableObject.healthCurrent <= 0)
			{
				if (SemiFunc.IsMultiplayer())
				{
					photonView.RPC("ExplodingSetRPC", RpcTarget.All, true);
				}
				else
				{
					ExplodingSetRPC(_exploding: true);
				}
				BlinkStart(BlinkType.Exploding, _forced: true);
				explodingTimer = 4f;
			}
			if (exploding)
			{
				if (notValuableObject.healthCurrent > 1)
				{
					if (SemiFunc.IsMultiplayer())
					{
						photonView.RPC("ExplodingSetRPC", RpcTarget.All, false);
					}
					else
					{
						ExplodingSetRPC(_exploding: false);
					}
				}
				else
				{
					notValuableObject.healthCurrent = 1;
					explodingTimer -= Time.deltaTime;
					if (explodingTimer <= 0f)
					{
						physGrabObject.impactDetector.DestroyObject();
					}
				}
			}
		}
		explodingTime += Time.deltaTime;
		soundExplodingLoop.PlayLoop(exploding, 5f, 5f, 0.75f + explodingTime * 0.1f);
	}

	[PunRPC]
	private void ExplodingSetRPC(bool _exploding, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		exploding = _exploding;
		explodingTime = 0f;
		if (exploding)
		{
			soundExplodingStart.Play(physGrabObject.centerPoint);
			if (SemiFunc.Photosensitivity())
			{
				return;
			}
			{
				foreach (ParticleSystem item in particlesExploding)
				{
					item.Play();
				}
				return;
			}
		}
		foreach (ParticleSystem item2 in particlesExploding)
		{
			item2.Stop();
		}
	}

	private void TutorialLogic()
	{
		if (!tutorialActive || !SemiFunc.PerSecond(5f, this) || !discoverCustom.discovered || !SemiFunc.OnScreen(physGrabObject.centerPoint, 0.2f, 0.2f))
		{
			return;
		}
		Vector3 vector = SemiFunc.PlayerGetLocal().localCamera.transform.position - physGrabObject.centerPoint;
		if (!(vector.magnitude > 8f) && !Physics.Raycast(physGrabObject.centerPoint, vector.normalized, out var _, vector.magnitude, LayerMask.GetMask("Default")))
		{
			if (TutorialDirector.instance.TutorialSettingCheck(DataDirector.Setting.TutorialCosmeticWorldObject1, 1))
			{
				TutorialDirector.instance.ActivateTip("CosmeticWorldObject1", 0f, _interrupt: false, 7f, _scaleDown: false);
				TutorialDirector.instance.ScheduleTip("CosmeticWorldObject2", 7f, _interrupt: false, 7f, _scaleDown: false);
			}
			tutorialActive = false;
		}
	}

	public void OnBreakDestroy()
	{
		switch (rarity)
		{
		case SemiFunc.Rarity.Common:
			particleScriptExplosion.Spawn(physGrabObject.centerPoint, 0.3f, 10, 30);
			break;
		case SemiFunc.Rarity.Uncommon:
			particleScriptExplosion.Spawn(physGrabObject.centerPoint, 0.5f, 20, 50);
			break;
		case SemiFunc.Rarity.Rare:
			particleScriptExplosion.Spawn(physGrabObject.centerPoint, 0.75f, 30, 75);
			break;
		case SemiFunc.Rarity.UltraRare:
			particleScriptExplosion.Spawn(physGrabObject.centerPoint, 1f, 40, 100);
			break;
		}
	}
}
