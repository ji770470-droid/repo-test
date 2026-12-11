using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class ValuableShootingCowboy : MonoBehaviour
{
	public Transform arm;

	public AnimationCurve animCurve;

	[Header("Bullet")]
	public Transform gunTip;

	public HurtCollider hurtCollider;

	public LineRenderer lineRenderer;

	public AnimationCurve lineRendererWidthCurve;

	public List<ParticleSystem> shootEffects = new List<ParticleSystem>();

	public ParticleSystem breakEffect;

	public Sound soundShoot;

	public float recoilForce = 5f;

	[Header("Screenshake")]
	public float shakeStrength = 3f;

	public float shakeDuration = 0.1f;

	public float shakeDistanceMin = 3f;

	public float shakeDistanceMax = 10f;

	public Transform armShakeTransform;

	public Transform cowboyNeck;

	public Transform scarf1;

	public Transform scarf2;

	public Sound armRotationLoop;

	public Sound mechanicWhirringLoop;

	public Sound reload;

	public Sound shoot;

	public Sound sparks;

	private float bulletRange = 50f;

	private float bulletSphereRadius = 0.1f;

	private float lineRendererLerp;

	private bool lineRendererActive;

	private float hurtColliderTimer;

	private PhotonView photonView;

	private float armRotationTime = 5f;

	private float armRotationTimer;

	private float reloadTime = 2f;

	private float reloadTimer;

	private float shootTime = 0.5f;

	private float shootTimer;

	private float armReturnTime = 3f;

	private float armReturnTimer = 3f;

	private float afterShootTime = 3f;

	private float afterShootTimer;

	private float coolDownTime = 3f;

	private float coolDownTimer;

	private const float armMaxAngle = 100f;

	private float currentArmAngle = 100f;

	private bool grabbed;

	private bool shot;

	private bool reloadSound;

	private bool shakeSound;

	private int maxShotsBeforeBreak = 15;

	private PhysGrabObject physGrabObject;

	private ValuableObject valuableObject;

	private float animPhase;

	private float animWeight;

	private float animBlendSpeed = 4f;

	private float headRockSpeed = 4f;

	private const float headRockAngle = 8f;

	private float scarfWiggleSpeed = 5f;

	private const float scarfWiggleAngle = 15f;

	private void Start()
	{
		physGrabObject = GetComponent<PhysGrabObject>();
		valuableObject = GetComponent<ValuableObject>();
		photonView = GetComponent<PhotonView>();
		SetArmAngle(currentArmAngle);
	}

	private void Update()
	{
		armRotationLoop.PlayLoop(shakeSound, 1f, 1f);
		shakeSound = false;
		LineRendererLogic();
		HurtColliderTimer();
		bool active = physGrabObject.grabbed && !shot && coolDownTimer <= 0f && reloadTimer <= 0f;
		UpdateCowboyAnimations(active);
		if (coolDownTimer > 0f)
		{
			coolDownTimer -= Time.deltaTime;
			if (coolDownTimer <= 0f)
			{
				coolDownTimer = 0f;
			}
			return;
		}
		if (shot && shootTimer <= 0f)
		{
			afterShootTimer -= Time.deltaTime;
			if (afterShootTimer <= 0f)
			{
				shot = false;
				coolDownTimer = coolDownTime;
			}
		}
		if (shootTimer > 0f)
		{
			AnimateShooting();
			shootTimer -= Time.deltaTime;
		}
		else if (grabbed && armRotationTimer >= armRotationTime && !shot)
		{
			if (reloadTimer >= reloadTime)
			{
				Shoot();
				return;
			}
			if (!reloadSound)
			{
				reload.Play(base.transform.position);
				reloadSound = true;
			}
			reloadTimer += Time.deltaTime;
		}
		else if (physGrabObject.grabbed && !shot)
		{
			if (!grabbed)
			{
				grabbed = true;
				armRotationTimer = (1f - currentArmAngle / 100f) * armRotationTime;
				reloadTimer = 0f;
				reloadSound = false;
			}
			armRotationTimer += Time.deltaTime;
			float t = armRotationTimer / armRotationTime;
			SetArmAngle(Mathf.Lerp(100f, 0f, t));
			ShakeRotatingArm();
			shakeSound = true;
		}
		else if (!(currentArmAngle >= 100f))
		{
			if (grabbed)
			{
				armRotationTimer = (1f - currentArmAngle / 100f) * armRotationTime;
				armReturnTimer = currentArmAngle / 100f * armReturnTime;
				reloadTimer = 0f;
				reloadSound = false;
				grabbed = false;
			}
			shakeSound = true;
			armReturnTimer += Time.deltaTime;
			float t2 = armReturnTimer / armReturnTime;
			SetArmAngle(Mathf.Lerp(0f, 100f, t2));
			ShakeRotatingArm();
		}
	}

	private void SetArmAngle(float angle)
	{
		currentArmAngle = angle;
		arm.localRotation = Quaternion.Euler(angle, 0f, 0f);
	}

	private void Shoot()
	{
		shot = true;
		afterShootTimer = afterShootTime;
		reloadTimer = 0f;
		reloadSound = false;
		shootTimer = shootTime;
		FireBullet();
	}

	private void FireBullet()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		LoseValue();
		breakEffect.Play(withChildren: true);
		sparks.Play(armShakeTransform.position);
		physGrabObject.rb.AddForce(-gunTip.forward * recoilForce, ForceMode.Impulse);
		Vector3 vector = gunTip.position + gunTip.forward * bulletRange;
		bool flag = false;
		RaycastHit[] array = Physics.SphereCastAll(gunTip.position, bulletSphereRadius, gunTip.forward, bulletRange, LayerMask.GetMask("Player") + LayerMask.GetMask("PhysGrabObject"));
		for (int i = 0; i < array.Length; i++)
		{
			RaycastHit raycastHit = array[i];
			if (raycastHit.transform.gameObject.layer != LayerMask.NameToLayer("Player"))
			{
				continue;
			}
			PlayerController componentInParent = raycastHit.transform.GetComponentInParent<PlayerController>();
			PlayerAvatar playerAvatar = ((!componentInParent) ? raycastHit.transform.GetComponentInParent<PlayerAvatar>() : componentInParent.playerAvatarScript);
			bool flag2 = true;
			if (raycastHit.point != Vector3.zero)
			{
				Vector3 direction = raycastHit.point - gunTip.position;
				RaycastHit[] array2 = Physics.RaycastAll(gunTip.position, direction, direction.magnitude, SemiFunc.LayerMaskGetVisionObstruct(), QueryTriggerInteraction.Ignore);
				foreach (RaycastHit raycastHit2 in array2)
				{
					if (raycastHit2.transform.gameObject.layer != LayerMask.NameToLayer("Player"))
					{
						flag2 = false;
						break;
					}
				}
			}
			if (flag2)
			{
				if (raycastHit.point != Vector3.zero)
				{
					vector = raycastHit.point;
					flag = true;
				}
				else if ((bool)playerAvatar)
				{
					vector = playerAvatar.PlayerVisionTarget.VisionTransform.position;
					flag = true;
				}
				break;
			}
		}
		if (!flag)
		{
			int layerMask = (int)SemiFunc.LayerMaskGetVisionObstruct() + LayerMask.GetMask("Enemy");
			if (Physics.Raycast(gunTip.position, gunTip.forward, out var hitInfo, bulletRange, layerMask, QueryTriggerInteraction.Ignore))
			{
				vector = hitInfo.point;
			}
		}
		vector -= gunTip.forward * 0.1f;
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("BulletRPC", RpcTarget.All, vector);
		}
		else
		{
			BulletRPC(vector);
		}
	}

	[PunRPC]
	private void BulletRPC(Vector3 _hitPosition, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		Vector3 vector = _hitPosition - gunTip.position;
		shoot.Play(gunTip.transform.position);
		if ((bool)lineRenderer)
		{
			lineRenderer.gameObject.SetActive(value: true);
			lineRenderer.positionCount = 4;
			lineRenderer.SetPosition(0, gunTip.position);
			lineRenderer.SetPosition(1, gunTip.position + vector.normalized * 0.5f);
			lineRenderer.SetPosition(2, _hitPosition - vector.normalized * 0.5f);
			lineRenderer.SetPosition(3, _hitPosition);
			lineRendererActive = true;
			lineRendererLerp = 0f;
		}
		if ((bool)hurtCollider)
		{
			hurtCollider.transform.position = _hitPosition;
			hurtCollider.transform.rotation = Quaternion.LookRotation(gunTip.forward);
			hurtCollider.hasCustomRaycastPosition = true;
			hurtCollider.customRaycastPosition = hurtCollider.transform.InverseTransformPoint(gunTip.position);
			hurtCollider.gameObject.SetActive(value: true);
			hurtColliderTimer = 0.25f;
		}
		foreach (ParticleSystem shootEffect in shootEffects)
		{
			shootEffect.Play();
		}
		soundShoot.Play(gunTip.position);
		SemiFunc.CameraShakeImpactDistance(gunTip.position, shakeStrength, shakeDuration, shakeDistanceMin, shakeDistanceMax);
		SemiFunc.CameraShakeDistance(gunTip.position, shakeStrength, shakeDuration, shakeDistanceMin, shakeDistanceMax);
	}

	private void LineRendererLogic()
	{
		if (lineRendererActive && (bool)lineRenderer)
		{
			lineRenderer.widthMultiplier = lineRendererWidthCurve.Evaluate(lineRendererLerp);
			lineRendererLerp += Time.deltaTime * 5f;
			if (lineRendererLerp >= 1f)
			{
				lineRenderer.gameObject.SetActive(value: false);
				lineRendererActive = false;
			}
		}
	}

	private void HurtColliderTimer()
	{
		if (hurtColliderTimer > 0f)
		{
			hurtColliderTimer -= Time.deltaTime;
			if (hurtColliderTimer <= 0f && (bool)hurtCollider)
			{
				hurtCollider.gameObject.SetActive(value: false);
			}
		}
	}

	private void AnimateShooting()
	{
		float time = (shootTime - shootTimer) / shootTime;
		float t = animCurve.Evaluate(time);
		arm.localRotation = Quaternion.Lerp(Quaternion.identity, Quaternion.Euler(-30f, 0f, 0f), t);
	}

	private void UpdateCowboyAnimations(bool active)
	{
		animWeight = Mathf.MoveTowards(animWeight, active ? 1f : 0f, Time.deltaTime * animBlendSpeed);
		if (active)
		{
			animPhase += Time.deltaTime;
		}
		else if (animWeight <= 0f)
		{
			animPhase = 0f;
		}
		mechanicWhirringLoop.PlayLoop(active, 0.7f, 1f);
		RockHead();
		WiggleScarves();
	}

	private void RockHead()
	{
		float z = Mathf.Sin(animPhase * headRockSpeed) * 8f * animWeight;
		cowboyNeck.localRotation = Quaternion.Euler(0f, 0f, z);
	}

	private void WiggleScarves()
	{
		float num = (Mathf.Sin(animPhase * scarfWiggleSpeed) + 1f) * 0.5f * 15f * animWeight;
		if (scarf1 != null)
		{
			scarf1.localRotation = Quaternion.Euler(0f, num, 0f);
		}
		if (scarf2 != null)
		{
			scarf2.localRotation = Quaternion.Euler(0f, 0f - num, 0f);
		}
	}

	private void ShakeRotatingArm()
	{
		armShakeTransform.localRotation = Quaternion.Euler(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f));
	}

	private void LoseValue()
	{
		float valueLost = Mathf.Ceil(valuableObject.dollarValueOriginal / (float)maxShotsBeforeBreak);
		physGrabObject.impactDetector.Break(valueLost, base.transform.position, physGrabObject.impactDetector.breakLevelLight, _forceBreak: true);
	}
}
