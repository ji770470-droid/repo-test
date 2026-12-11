using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using UnityEngine.Serialization;

public class ItemStaffZeroGravity : MonoBehaviour
{
	public enum State
	{
		Idle = 0,
		Grabbed = 1,
		Charging = 2,
		Loaded = 3,
		Casting = 4,
		Lowering = 5
	}

	public ParticleSystem loadedParticles;

	public ParticleSystem denyParticles;

	public ParticleSystem chargeUpParticles;

	public Sound denySound;

	public Sound denySoundUI;

	public Sound chargeUpSound;

	public Sound lightning01Sound;

	public Sound castSound;

	public Sound choir01Sound;

	public Sound choir02Sound;

	public Sound chargeUpSoundLoop;

	public Sound loadedLowSoundLoop;

	public Sound loadedHighSoundLoop;

	[FormerlySerializedAs("bulletPrefab")]
	public PrefabRef projectilePrefab;

	[FormerlySerializedAs("bulletSpawnPoint")]
	public Transform projectileSpawnPoint;

	public Material crystalMaterial;

	public List<Renderer> crystalRenderers;

	public Transform screenArrow;

	public Transform wingTransformL;

	public Transform wingTransformR;

	public AnimationCurve wingAnimationCurve;

	private float wingAnimTimer;

	private bool wingsLocked;

	private ItemBattery itemBattery;

	private ItemToggle itemToggle;

	private ItemEquippable itemEquippable;

	private HurtCollider hurtCollider;

	private PropLight propLight;

	private PhysGrabObject physGrabObject;

	private static readonly int EmissionColorID = Shader.PropertyToID("_EmissionColor");

	private Color offColor = new Color(0f, 0f, 0f, 1f);

	private Color loadedColor = new Color(0f, 0.5f, 1f, 1f);

	private float crystalLoadedMultiplier = 1f;

	private float initialLightIntensity = 5f;

	private bool choirPlaying;

	private bool choirLocked;

	private float lastChoirPitch01 = 1f;

	private float lastChoirPitch02 = 1f;

	private float lastChoirVolume01;

	private float lastChoirVolume02;

	private bool emissionLocked;

	private bool chargeEmissionLocked;

	private bool loadedSoundLowActive;

	private Color lightOverrideColor;

	private Color lightOverrideColorDefault;

	private Color crystalOverrideColorDefault;

	private float lightOverrideIntensity;

	private float lightOverrideIntensityDefault;

	private float lightOverrideRange;

	private float lightOverrideRangeDefault;

	private float lightOverrideTimer;

	private float lightOverrideFadeIn;

	private float lightOverrideFadeOut;

	private float lightOverrideLerp;

	private bool lightOverrideActive;

	private int lightOverridePhase;

	private float batteryTimer;

	private bool prevToggleState;

	private float castTimer;

	private float castTimerMax;

	private float droppedTimer;

	private float cameraPitch;

	private bool debug;

	private float chargingTimer;

	private float chargingTimerMax;

	private float lookUpProgress;

	private float activationThreshold = -50f;

	private List<ParticleSystem> loadedParticleChildren = new List<ParticleSystem>();

	private List<float> originalEmissionRates = new List<float>();

	public State currentState;

	private bool stateImpulse;

	private Rigidbody rb;

	public List<Collider> ignoreColliders = new List<Collider>();

	private void GetComponents()
	{
		physGrabObject = GetComponent<PhysGrabObject>();
		itemBattery = GetComponent<ItemBattery>();
		itemToggle = GetComponent<ItemToggle>();
		itemEquippable = GetComponent<ItemEquippable>();
		hurtCollider = GetComponentInChildren<HurtCollider>();
		propLight = GetComponentInChildren<PropLight>();
		rb = GetComponent<Rigidbody>();
	}

	private void Awake()
	{
		GetComponents();
		crystalMaterial = new Material(crystalMaterial);
		foreach (Renderer crystalRenderer in crystalRenderers)
		{
			crystalRenderer.material = crystalMaterial;
		}
		hurtCollider.gameObject.SetActive(value: false);
		screenArrow.gameObject.SetActive(value: false);
		loadedParticles.Stop();
		loadedParticleChildren.Add(loadedParticles);
		originalEmissionRates.Add(loadedParticles.emission.rateOverTimeMultiplier);
		foreach (Transform item in loadedParticles.transform)
		{
			ParticleSystem component = item.GetComponent<ParticleSystem>();
			if ((bool)component)
			{
				loadedParticleChildren.Add(component);
				originalEmissionRates.Add(component.emission.rateOverTimeMultiplier);
			}
		}
	}

	private void Start()
	{
		CalculateCenterOfMass();
	}

	private void Update()
	{
		SetCameraPitch();
		DebugRuben();
		StateMachine();
		UpdateChargeShake();
		UpdateCrystalEmission();
		LightOverrideTick();
		UpdateScreenArrow();
		UpdateLoadedParticleEmissionRate();
		UpdateChargeParticleEmissionRate();
		UpdateWings();
		UpdateChoirSounds();
		UpdateLoadedSoundLoops();
		UpdateChargeSoundLoop();
		UpdateBatteryUI();
		UpdateInvestigation();
	}

	private void DebugRuben()
	{
		if (debug)
		{
			castTimerMax = 0.05f;
			chargingTimerMax = 0.05f;
		}
		else
		{
			castTimerMax = 0.5f;
			chargingTimerMax = 0.5f;
		}
		if (SemiFunc.KeyDownRuben(KeyCode.U))
		{
			debug = !debug;
			SemiLogger.LogRuben($"Debug mode: {debug}");
		}
		if (SemiFunc.KeyDownRuben(KeyCode.Mouse4) && !itemEquippable.isEquipped)
		{
			CastSpell(launch: true);
		}
	}

	private void UpdateInvestigation()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && SemiFunc.PerSecond(1f, this) && IsGrabbed() && !IsBroken())
		{
			float num = Mathf.Clamp01(Mathf.InverseLerp(0f, activationThreshold, cameraPitch));
			if ((currentState == State.Grabbed || currentState == State.Charging) && num > 0.05f)
			{
				SemiFunc.EnemyInvestigate(base.transform.position, Mathf.Lerp(8f, 18f, num));
			}
		}
	}

	private void StateMachine()
	{
		switch (currentState)
		{
		case State.Idle:
			StateIdle();
			break;
		case State.Grabbed:
			StateGrabbed();
			break;
		case State.Charging:
			StateCharging();
			break;
		case State.Loaded:
			StateLoaded();
			break;
		case State.Casting:
			StateCasting();
			break;
		case State.Lowering:
			StateLowering();
			break;
		}
	}

	private void StateSet(State _newState)
	{
		if (currentState != _newState)
		{
			currentState = _newState;
			stateImpulse = true;
		}
	}

	private void StateIdle()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			screenArrow.gameObject.SetActive(value: false);
			loadedParticles.Stop(withChildren: true);
			chargeUpParticles.Stop(withChildren: true);
			chargingTimer = 0f;
			castTimer = 0f;
		}
		if (IsGrabbed())
		{
			StateSet(State.Grabbed);
		}
	}

	private void StateGrabbed()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			if (!IsBroken())
			{
				screenArrow.gameObject.SetActive(value: true);
			}
			if (!IsBroken())
			{
				chargeUpParticles.Play(withChildren: true);
			}
		}
		if (!IsGrabbed())
		{
			StateSet(State.Idle);
			return;
		}
		AlignToWorldUp();
		OnTogglePressed();
		if (cameraPitch < activationThreshold && !IsBroken())
		{
			StateSet(State.Charging);
		}
	}

	private void StateCharging()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			if (!IsBroken())
			{
				screenArrow.gameObject.SetActive(value: true);
			}
			chargingTimer = 0f;
			chargeUpSound.Play(projectileSpawnPoint);
			ChargeImpact(2f);
		}
		if (!IsGrabbed())
		{
			StateSet(State.Idle);
			return;
		}
		AlignToWorldUp();
		OnTogglePressed();
		if (cameraPitch >= activationThreshold)
		{
			StateSet(State.Grabbed);
			return;
		}
		chargingTimer += Time.deltaTime;
		if (chargingTimer >= chargingTimerMax)
		{
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				physGrabObject.rb.AddForceAtPosition(projectileSpawnPoint.forward * 3f, projectileSpawnPoint.position, ForceMode.Impulse);
			}
			LightningSFX();
			loadedParticles.Play();
			OverrideLightAndCrystal(Color.white, 25f, 10f, 0.1f, 0.05f, 0.5f);
			StateSet(State.Loaded);
		}
	}

	private void StateLoaded()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			screenArrow.gameObject.SetActive(value: false);
			SemiFunc.EnemyInvestigate(base.transform.position, 7.5f);
		}
		if (!IsGrabbed())
		{
			denyParticles.Play(withChildren: true);
			denySound.Play(projectileSpawnPoint);
			OverrideLightAndCrystal(loadedColor, 1f, 0f, 0.1f);
			StateSet(State.Idle);
			return;
		}
		OnTogglePressed();
		if (!physGrabObject.isRotating)
		{
			Quaternion turnX = Quaternion.Euler(75f, 0f, 0f);
			Quaternion turnY = Quaternion.Euler(0f, 0f, 0f);
			Quaternion turnZ = Quaternion.Euler(0f, 0f, 0f);
			physGrabObject.TurnXYZ(turnX, turnY, turnZ);
		}
	}

	private void StateCasting()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			castSound.Play(projectileSpawnPoint);
			ChargeImpact(3f);
			screenArrow.gameObject.SetActive(value: false);
			loadedParticles.Stop();
			chargeUpParticles.Stop(withChildren: true);
			castTimer = 0f;
		}
		if (!IsGrabbed())
		{
			StateSet(State.Idle);
			return;
		}
		castTimer += Time.deltaTime;
		if (castTimer >= castTimerMax)
		{
			CastSpell(launch: true);
			StateSet(State.Lowering);
		}
	}

	private void StateLowering()
	{
		if (stateImpulse)
		{
			stateImpulse = false;
			droppedTimer = 0f;
		}
		if (!IsGrabbed())
		{
			droppedTimer += Time.deltaTime;
			if (droppedTimer > 2f)
			{
				StateSet(State.Idle);
			}
			return;
		}
		droppedTimer = 0f;
		AlignToWorldUp();
		OnTogglePressed();
		if (cameraPitch >= activationThreshold)
		{
			StateSet(State.Grabbed);
		}
	}

	private void OnTogglePressed()
	{
		if (itemToggle.toggleState == prevToggleState)
		{
			return;
		}
		prevToggleState = itemToggle.toggleState;
		if (currentState == State.Loaded)
		{
			StateSet(State.Casting);
			return;
		}
		OverrideLightAndCrystal(loadedColor, 1f, 0f, 0.1f);
		denySound.Play(projectileSpawnPoint);
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			physGrabObject.rb.AddForce(Random.insideUnitSphere.normalized * 1f, ForceMode.Impulse);
		}
		denyParticles.Play(withChildren: true);
		if (physGrabObject.grabbedLocal && !IsBroken())
		{
			denySoundUI.Play(projectileSpawnPoint);
			BatteryUI.instance.DenyShake();
			SemiFunc.CameraShake(0.5f, 0.1f);
			SemiFunc.CameraShakeImpact(1f, 0.1f);
		}
	}

	private void CastSpell(bool launch)
	{
		if (itemBattery.batteryLifeInt <= 0 || physGrabObject.impactDetector.inCart)
		{
			return;
		}
		OverrideLightAndCrystal(Color.white, 15f, 0f, 0.1f);
		SemiFunc.CameraShakeDistance(projectileSpawnPoint.position, 3f, 0.1f, 3f, 8f);
		SemiFunc.CameraShakeImpactDistance(projectileSpawnPoint.position, 6f, 0.1f, 3f, 8f);
		batteryTimer = 0.5f;
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		if ((bool)physGrabObject.lastPlayerGrabbing)
		{
			SemiFunc.PlayerShopKeeperStaffCastHost(physGrabObject.lastPlayerGrabbing);
		}
		ConsumeAmmo();
		if (physGrabObject.grabbedLocal)
		{
			PlayerController.instance.ForceImpulse(-projectileSpawnPoint.forward * 10f);
		}
		physGrabObject.rb.AddForceAtPosition(-projectileSpawnPoint.forward * 5f, projectileSpawnPoint.position, ForceMode.Impulse);
		Vector3 vector = ((physGrabObject.playerGrabbing.Count <= 0) ? projectileSpawnPoint.forward : physGrabObject.playerGrabbing[0].playerAvatar.localCamera.GetOverrideTransform().forward);
		float t = 0.8f;
		if (physGrabObject.isRotating)
		{
			t = 0f;
		}
		Vector3 vector2 = Vector3.Lerp(projectileSpawnPoint.forward, vector, t);
		SlowProjectile slowProjectile = ((!SemiFunc.IsMultiplayer()) ? Object.Instantiate(projectilePrefab.Prefab, projectileSpawnPoint.position, Quaternion.LookRotation(vector2)) : PhotonNetwork.Instantiate(projectilePrefab.ResourcePath, projectileSpawnPoint.position, Quaternion.LookRotation(vector2), 0))?.GetComponent<SlowProjectile>();
		if (!slowProjectile)
		{
			return;
		}
		slowProjectile.SetSpawner(base.gameObject);
		slowProjectile.playerCausingHurt = physGrabObject.lastPlayerGrabbing;
		slowProjectile.investigateRadiusOnHit = 24f;
		if ((bool)slowProjectile.hurtCollider)
		{
			HurtCollider component = slowProjectile.hurtCollider.GetComponent<HurtCollider>();
			if ((bool)component)
			{
				component.ignoreObjects.Add(physGrabObject);
			}
		}
		if (launch)
		{
			slowProjectile.Launch(vector2);
		}
	}

	private void ConsumeAmmo()
	{
		itemBattery.RemoveFullBar(1);
	}

	private void UpdateScreenArrow()
	{
		if (screenArrow.gameObject.activeSelf)
		{
			float num = 0.025f;
			float num2 = 10f;
			float num3 = 8f;
			float y = Mathf.Sin(Mathf.Floor(Time.time * num3) / num3 * num2) * num;
			Vector3 localPosition = new Vector3(0f, y, 0f);
			screenArrow.localPosition = localPosition;
		}
	}

	private void UpdateChargeParticleEmissionRate()
	{
		if (!IsGrabbed() || IsBroken())
		{
			chargeUpParticles.Stop(withChildren: true);
			loadedParticles.Stop(withChildren: true);
			return;
		}
		if (cameraPitch > activationThreshold && currentState == State.Loaded)
		{
			chargeEmissionLocked = true;
		}
		if (currentState != State.Loaded)
		{
			chargeEmissionLocked = false;
		}
		float num = 5f;
		num = ((!chargeEmissionLocked) ? Mathf.Lerp(0f, 25f, Mathf.InverseLerp(0f, activationThreshold, cameraPitch)) : 5f);
		ParticleSystem.EmissionModule emission = chargeUpParticles.emission;
		emission.rateOverTime = num;
		foreach (Transform item in chargeUpParticles.transform)
		{
			ParticleSystem component = item.GetComponent<ParticleSystem>();
			if ((bool)component)
			{
				ParticleSystem.EmissionModule emission2 = component.emission;
				emission2.rateOverTime = num;
			}
		}
	}

	private void UpdateLoadedParticleEmissionRate()
	{
		if (currentState != State.Loaded && currentState != State.Casting)
		{
			emissionLocked = false;
		}
		else
		{
			if (!SemiFunc.PerSecond(10f, this))
			{
				return;
			}
			if (currentState == State.Loaded && cameraPitch > activationThreshold)
			{
				emissionLocked = true;
			}
			float num = 1f;
			if (emissionLocked)
			{
				num = 0.1f;
			}
			if (currentState == State.Casting)
			{
				num = 1f;
			}
			float num2 = num;
			for (int i = 0; i < loadedParticleChildren.Count; i++)
			{
				ParticleSystem.EmissionModule emission = loadedParticleChildren[i].emission;
				float num3 = num2;
				if (i == 1)
				{
					num3 = Mathf.Lerp(0.01f, 1f, num);
				}
				emission.rateOverTimeMultiplier = originalEmissionRates[i] * num3;
			}
		}
	}

	private void UpdateCrystalEmission()
	{
		bool flag = currentState == State.Loaded || currentState == State.Casting;
		float num = 0f;
		float intensity = 0f;
		if (IsGrabbed() && !IsBroken())
		{
			if (flag)
			{
				num = crystalLoadedMultiplier;
				intensity = initialLightIntensity;
				float num2 = Mathf.Sin(Time.time * 12f) * 1f;
				num += num2 / 10f;
				intensity += num2 / 1f;
			}
			else
			{
				num = Mathf.Lerp(0f, crystalLoadedMultiplier, lookUpProgress);
				intensity = Mathf.Lerp(0f, initialLightIntensity, lookUpProgress);
			}
		}
		Color value = loadedColor * (num * 3f);
		if (lightOverrideActive)
		{
			if (IsGrabbed())
			{
				lightOverrideIntensityDefault = intensity;
				crystalOverrideColorDefault = value;
			}
		}
		else
		{
			crystalMaterial.SetColor(EmissionColorID, value);
			propLight.SetIntensity(intensity);
		}
	}

	public void OverrideLightAndCrystal(Color _color, float _intensity, float _holdTime, float _fadeIn = 0.2f, float _fadeOut = 0.2f)
	{
		OverrideLightAndCrystal(_color, _intensity, -1f, _holdTime, _fadeIn, _fadeOut);
	}

	public void OverrideLightAndCrystal(Color _color, float _intensity, float _range, float _holdTime, float _fadeIn, float _fadeOut)
	{
		if (!lightOverrideActive)
		{
			lightOverrideColorDefault = propLight.lightComponent.color;
			lightOverrideIntensityDefault = propLight.lightComponent.intensity;
			lightOverrideRangeDefault = propLight.lightComponent.range;
			crystalOverrideColorDefault = crystalMaterial.GetColor(EmissionColorID);
		}
		lightOverrideColor = _color;
		lightOverrideIntensity = _intensity;
		lightOverrideRange = ((_range < 0f) ? lightOverrideRangeDefault : _range);
		lightOverrideTimer = _holdTime;
		lightOverrideFadeIn = _fadeIn;
		lightOverrideFadeOut = _fadeOut;
		lightOverrideLerp = 0f;
		lightOverridePhase = 0;
		lightOverrideActive = true;
	}

	private void LightOverrideTick()
	{
		if (!lightOverrideActive)
		{
			return;
		}
		if (lightOverridePhase == 0)
		{
			lightOverrideLerp = Mathf.MoveTowards(lightOverrideLerp, 1f, Time.deltaTime / lightOverrideFadeIn);
			if (lightOverrideLerp >= 0.999f)
			{
				lightOverrideLerp = 1f;
				lightOverridePhase = 1;
			}
		}
		else if (lightOverridePhase == 1)
		{
			lightOverrideTimer -= Time.deltaTime;
			if (lightOverrideTimer <= 0f)
			{
				lightOverridePhase = 2;
			}
		}
		else
		{
			lightOverrideLerp = Mathf.MoveTowards(lightOverrideLerp, 0f, Time.deltaTime / lightOverrideFadeOut);
		}
		propLight.lightComponent.color = Color.Lerp(lightOverrideColorDefault, lightOverrideColor, lightOverrideLerp);
		propLight.lightComponent.intensity = Mathf.Lerp(lightOverrideIntensityDefault, lightOverrideIntensity, lightOverrideLerp);
		propLight.lightComponent.range = Mathf.Lerp(lightOverrideRangeDefault, lightOverrideRange, lightOverrideLerp);
		crystalMaterial.SetColor(EmissionColorID, Color.Lerp(crystalOverrideColorDefault, lightOverrideColor, lightOverrideLerp));
		if (lightOverrideLerp <= 0.001f)
		{
			lightOverrideLerp = 0f;
			lightOverrideActive = false;
		}
	}

	private void UpdateWings()
	{
		float target = ((IsGrabbed() && !IsBroken()) ? 1f : 0f);
		float num = Mathf.MoveTowards(wingTransformL.localScale.x, target, Time.deltaTime * 20f);
		if (debug)
		{
			num = 1f;
		}
		wingTransformL.localScale = Vector3.one * num;
		wingTransformR.localScale = Vector3.one * num;
		float num2 = Mathf.InverseLerp(0f, activationThreshold, cameraPitch);
		if (IsBroken() || !IsGrabbed())
		{
			num2 = 0f;
		}
		if ((currentState == State.Loaded || currentState == State.Casting) && cameraPitch > activationThreshold)
		{
			num2 = 1f;
		}
		float num3 = Mathf.Lerp(1f, 8f, num2);
		if (wingAnimTimer > 1f)
		{
			wingAnimTimer = 0f;
		}
		else
		{
			wingAnimTimer += Time.deltaTime * num3;
		}
		float num4 = Mathf.Max(25f, 75f * num2);
		float num5 = Mathf.Max(15f, 30f * num2);
		float time = (wingAnimTimer + 0.2f) % 1f;
		Vector3 localEulerAngles = new Vector3(Mathf.Lerp(0f - num4, num4, wingAnimationCurve.Evaluate(wingAnimTimer)), 0f, Mathf.Lerp(0f - num5, num5 + 45f, wingAnimationCurve.Evaluate(time)));
		wingTransformL.localEulerAngles = localEulerAngles;
		wingTransformR.localEulerAngles = new Vector3(localEulerAngles.x, localEulerAngles.y, localEulerAngles.z);
	}

	private void UpdateChoirSounds()
	{
		bool flag = currentState == State.Loaded || currentState == State.Casting;
		if (!flag)
		{
			choirLocked = false;
		}
		if (physGrabObject.playerGrabbing.Count <= 0)
		{
			choir01Sound.PlayLoop(playing: false, 2f, 1f, lastChoirPitch01, lastChoirVolume01);
			choir02Sound.PlayLoop(playing: false, 2f, 1f, lastChoirPitch02, lastChoirVolume02);
			return;
		}
		float t = Mathf.InverseLerp(-10f, activationThreshold, cameraPitch);
		float t2 = Mathf.InverseLerp(0f, activationThreshold, cameraPitch);
		if (flag && cameraPitch > activationThreshold)
		{
			choirLocked = true;
		}
		choirPlaying = cameraPitch < 0f && !choirLocked && !IsBroken();
		float num = Mathf.InverseLerp(0f, -15f, cameraPitch);
		float num2 = Mathf.InverseLerp(-15f, -40f, cameraPitch);
		float pitchMultiplier = (choirLocked ? 1f : Mathf.Lerp(0.75f, 1f, t));
		float pitchMultiplier2 = (choirLocked ? 1f : Mathf.Lerp(0.75f, 1f, t2));
		float volumeMultiplier = num * (1f - num2);
		float volumeMultiplier2 = num2;
		lastChoirPitch01 = pitchMultiplier;
		lastChoirPitch02 = pitchMultiplier2;
		lastChoirVolume01 = volumeMultiplier;
		lastChoirVolume02 = volumeMultiplier2;
		choir01Sound.PlayLoop(choirPlaying, 2f, 1f, pitchMultiplier, volumeMultiplier);
		choir02Sound.PlayLoop(choirPlaying, 2f, 1f, pitchMultiplier2, volumeMultiplier2);
	}

	private void UpdateChargeSoundLoop()
	{
		bool playing = currentState == State.Grabbed;
		float volumeMultiplier = Mathf.Clamp01(Mathf.InverseLerp(0f, activationThreshold, cameraPitch));
		if (IsBroken())
		{
			volumeMultiplier = 0f;
		}
		chargeUpSoundLoop.PlayLoop(playing, 2f, 1f, 1f, volumeMultiplier);
	}

	private void UpdateLoadedSoundLoops()
	{
		if (currentState != State.Loaded && currentState != State.Casting)
		{
			loadedHighSoundLoop.PlayLoop(playing: false, 2f, 1f);
			loadedLowSoundLoop.PlayLoop(playing: false, 2f, 1f);
			loadedSoundLowActive = false;
			return;
		}
		if (cameraPitch > activationThreshold)
		{
			loadedSoundLowActive = true;
		}
		loadedHighSoundLoop.PlayLoop(!loadedSoundLowActive, 2f, 1f);
		loadedLowSoundLoop.PlayLoop(loadedSoundLowActive, 2f, 1f);
	}

	private void UpdateChargeShake()
	{
		if (!physGrabObject.grabbedLocal || itemEquippable.isEquipped || IsBroken())
		{
			return;
		}
		float strengthAdd = 0f;
		if (currentState == State.Grabbed)
		{
			strengthAdd = Mathf.Lerp(0f, 4f, lookUpProgress);
		}
		else if (currentState == State.Charging)
		{
			float t = Mathf.Clamp01(chargingTimer / Mathf.Max(chargingTimerMax, 0.01f));
			if (stateImpulse)
			{
				t = 0f;
			}
			strengthAdd = Mathf.Lerp(4f, 6f, t);
		}
		else if (currentState == State.Casting)
		{
			float t2 = Mathf.Clamp01(castTimer / Mathf.Max(castTimerMax, 0.01f));
			if (stateImpulse)
			{
				t2 = 0f;
			}
			strengthAdd = Mathf.Lerp(2f, 5f, t2);
		}
		GameDirector.instance.CameraShake.Shake(strengthAdd, 0.1f);
	}

	private void LightningSFX()
	{
		lightning01Sound.Play(projectileSpawnPoint);
		ChargeImpact(5f);
	}

	private void ChargeImpact(float _strength)
	{
		if (physGrabObject.grabbedLocal && !itemEquippable.isEquipped && !IsBroken())
		{
			SemiFunc.CameraShakeImpact(_strength, 0.08f);
		}
	}

	private void UpdateBatteryUI()
	{
		if (physGrabObject.grabbedLocal)
		{
			bool num = currentState == State.Loaded || currentState == State.Casting || batteryTimer > 0f || IsBroken();
			if (batteryTimer > 0f)
			{
				batteryTimer -= Time.deltaTime;
			}
			if (!num)
			{
				BatteryUI.instance.OverrideColor(Color.grey, 0.3f);
			}
		}
	}

	private void AlignToWorldUp()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && currentState != State.Loaded && currentState != State.Casting)
		{
			PhysGrabber physGrabber = physGrabObject.playerGrabbing[0];
			Transform overrideTransform = physGrabber.playerAvatar.localCamera.GetOverrideTransform();
			Quaternion quaternion = Quaternion.Inverse(overrideTransform.rotation);
			Vector3 forward = overrideTransform.forward;
			forward.y = 0f;
			forward.Normalize();
			physGrabber.cameraRelativeGrabbedForward = quaternion * forward;
			physGrabber.cameraRelativeGrabbedUp = quaternion * Vector3.up;
		}
	}

	private bool IsBroken()
	{
		return itemBattery.batteryLifeInt <= 0;
	}

	private bool IsGrabbed()
	{
		return physGrabObject.playerGrabbing.Count > 0;
	}

	private void SetCameraPitch()
	{
		if (physGrabObject.playerGrabbing.Count > 0 && (bool)physGrabObject.playerGrabbing[0].playerAvatar && (bool)physGrabObject.playerGrabbing[0].playerAvatar.localCamera)
		{
			float num = physGrabObject.playerGrabbing[0].playerAvatar.localCamera.GetOverrideTransform().eulerAngles.x;
			if (num > 180f)
			{
				num -= 360f;
			}
			cameraPitch = num;
			lookUpProgress = Mathf.InverseLerp(0f, activationThreshold, cameraPitch);
		}
	}

	private void CalculateCenterOfMass()
	{
		foreach (Collider ignoreCollider in ignoreColliders)
		{
			ignoreCollider.enabled = false;
		}
		rb.ResetInertiaTensor();
		Vector3 inertiaTensor = rb.inertiaTensor;
		Quaternion inertiaTensorRotation = rb.inertiaTensorRotation;
		foreach (Collider ignoreCollider2 in ignoreColliders)
		{
			ignoreCollider2.enabled = true;
		}
		rb.inertiaTensor = inertiaTensor;
		rb.inertiaTensorRotation = inertiaTensorRotation;
	}
}
