using Photon.Pun;
using UnityEngine;

public class ValuableStarWand : MonoBehaviour
{
	public ParticleSystem particle;

	private PropLight propLight;

	private float initialLightIntensity = 1f;

	private float targetLightIntensity;

	private Rigidbody rb;

	private PhysGrabObject physGrabObject;

	private ValuableObject valuableObject;

	public Sound sparkles;

	public Sound buildupSound;

	private int maxShotsBeforeBreak = 15;

	private bool soundPlayed;

	public PrefabRef bulletPrefab;

	public Transform bulletSpawnPoint;

	private Vector3 bulletDirection;

	private bool grabbedPrev;

	private float shootTimer;

	private float shootTimerMax = 1f;

	private bool canShoot;

	private bool readyToShoot;

	private bool shootImpulse;

	private float swingThresholdMin = 8f;

	private float swingThresholdMax = 15f;

	private float rotateOnPeakTimer;

	private bool rotateOnPeakImpulse;

	private bool rotateBackActive;

	private bool buildupSoundImpulse = true;

	private bool debug;

	private void Awake()
	{
		propLight = GetComponentInChildren<PropLight>();
		rb = GetComponent<Rigidbody>();
		physGrabObject = GetComponent<PhysGrabObject>();
		valuableObject = GetComponent<ValuableObject>();
		rotateOnPeakImpulse = true;
		shootImpulse = true;
	}

	private void Update()
	{
		DebugRuben();
		HandleShooting();
		HandleBuildupSound();
		RotateOnGrab();
		RotateOnPeak();
		HandleShootCooldown();
		SparklesVFX();
	}

	private void DebugRuben()
	{
		if (SemiFunc.KeyDownRuben(KeyCode.U))
		{
			debug = !debug;
		}
		if (SemiFunc.KeyDownRuben(KeyCode.Mouse4))
		{
			CastSpell(launch: true);
			shootTimer = 0f;
			readyToShoot = false;
			canShoot = false;
		}
		if (debug)
		{
			SemiLogger.LogRuben($"Can Shoot:{canShoot}");
			SemiLogger.LogRuben($"Ready To Shoot:{readyToShoot}");
		}
	}

	private void HandleShootCooldown()
	{
		if (!(shootTimer >= shootTimerMax))
		{
			shootTimer += Time.deltaTime;
			if (shootTimer >= shootTimerMax)
			{
				buildupSoundImpulse = true;
				canShoot = true;
			}
		}
	}

	private bool IsAngularVelocityAboveThreshold()
	{
		return rb.angularVelocity.magnitude > swingThresholdMax;
	}

	private void RotateOnGrab()
	{
		if (physGrabObject.grabbed)
		{
			if (!grabbedPrev)
			{
				shootTimer = 0f;
				canShoot = false;
				grabbedPrev = true;
				if (SemiFunc.IsMasterClientOrSingleplayer())
				{
					physGrabObject.TurnXYZ(Quaternion.Euler(-75f, 0f, 0f), Quaternion.identity, Quaternion.identity);
				}
			}
		}
		else
		{
			grabbedPrev = false;
		}
	}

	private void RotateOnPeak()
	{
		if (IsAngularVelocityAboveThreshold() && canShoot)
		{
			if (rotateOnPeakImpulse)
			{
				rotateOnPeakImpulse = false;
				if (SemiFunc.IsMasterClientOrSingleplayer())
				{
					physGrabObject.TurnXYZ(Quaternion.Euler(-15f, 0f, 0f), Quaternion.identity, Quaternion.identity);
					rotateBackActive = true;
					rotateOnPeakTimer = 0f;
				}
			}
		}
		else
		{
			rotateOnPeakImpulse = true;
		}
		if (!rotateBackActive)
		{
			return;
		}
		rotateOnPeakTimer += Time.deltaTime;
		if (rotateOnPeakTimer >= 0.5f)
		{
			shootTimer = 0.5f;
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				physGrabObject.TurnXYZ(Quaternion.Euler(-55f, -15f, 0f), Quaternion.identity, Quaternion.identity);
			}
			rotateBackActive = false;
			rotateOnPeakTimer = 0f;
		}
	}

	private void HandleShooting()
	{
		if (!canShoot)
		{
			return;
		}
		if (IsAngularVelocityAboveThreshold())
		{
			if (shootImpulse)
			{
				shootImpulse = false;
				readyToShoot = true;
			}
		}
		else
		{
			shootImpulse = true;
		}
		if (readyToShoot && rb.angularVelocity.magnitude < swingThresholdMin)
		{
			CastSpell(launch: true);
			shootTimer = 0f;
			readyToShoot = false;
			canShoot = false;
		}
	}

	private void CastSpell(bool launch)
	{
		if (physGrabObject.impactDetector.inCart || physGrabObject.impactDetector.isIndestructible)
		{
			return;
		}
		SemiFunc.CameraShakeDistance(base.transform.position, 4f, 0.1f, 3f, 8f);
		SemiFunc.CameraShakeImpactDistance(base.transform.position, 4f, 0.1f, 3f, 8f);
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		LoseValue();
		physGrabObject.rb.AddForceAtPosition(-bulletSpawnPoint.forward * 5f, bulletSpawnPoint.position, ForceMode.Impulse);
		Vector3 zero = Vector3.zero;
		bulletDirection = Vector3.Lerp(b: (physGrabObject.playerGrabbing.Count <= 0) ? bulletSpawnPoint.forward : physGrabObject.playerGrabbing[0].playerAvatar.localCamera.GetOverrideTransform().forward, a: bulletSpawnPoint.forward, t: 0.6f);
		SlowProjectile slowProjectile = ((!SemiFunc.IsMultiplayer()) ? Object.Instantiate(bulletPrefab.Prefab, bulletSpawnPoint.position, Quaternion.LookRotation(bulletDirection)) : PhotonNetwork.Instantiate(bulletPrefab.ResourcePath, bulletSpawnPoint.position, Quaternion.LookRotation(bulletDirection), 0))?.GetComponent<SlowProjectile>();
		if (!slowProjectile)
		{
			return;
		}
		slowProjectile.SetSpawner(base.gameObject);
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
			slowProjectile.Launch(bulletDirection);
		}
	}

	private void LoseValue()
	{
		float valueLost = Mathf.Ceil(valuableObject.dollarValueOriginal / (float)maxShotsBeforeBreak);
		physGrabObject.impactDetector.Break(valueLost, base.transform.position, physGrabObject.impactDetector.breakLevelLight, _forceBreak: true);
	}

	private void SparklesVFX()
	{
		if (rb.linearVelocity.magnitude > 0.45f)
		{
			if (physGrabObject.impactDetector.inCart && physGrabObject.playerGrabbing.Count <= 0)
			{
				return;
			}
			if (particle.isStopped)
			{
				particle.Play(withChildren: true);
				if (!soundPlayed)
				{
					sparkles.Play(base.transform.position);
					soundPlayed = true;
				}
			}
			targetLightIntensity = initialLightIntensity;
		}
		else
		{
			if (particle.isPlaying)
			{
				particle.Stop(withChildren: true);
				soundPlayed = false;
			}
			targetLightIntensity = 0f;
		}
		if (propLight.lightComponent.intensity != targetLightIntensity)
		{
			propLight.lightComponent.intensity = Mathf.Lerp(propLight.lightComponent.intensity, targetLightIntensity, Time.deltaTime * 5f);
		}
	}

	private void HandleBuildupSound()
	{
		if (IsAngularVelocityAboveThreshold() && readyToShoot && buildupSoundImpulse && !physGrabObject.impactDetector.inCart && !physGrabObject.impactDetector.isIndestructible)
		{
			buildupSoundImpulse = false;
			buildupSound.Play(bulletSpawnPoint.position).transform.SetParent(base.transform);
		}
	}
}
