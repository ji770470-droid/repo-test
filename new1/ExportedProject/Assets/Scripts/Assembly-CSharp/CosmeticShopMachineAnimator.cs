using System.Collections.Generic;
using UnityEngine;

public class CosmeticShopMachineAnimator : MonoBehaviour
{
	public CosmeticShopMachine controller;

	private Animator animator;

	private float shakeLayerStrength = 0.3f;

	private float shakeLayerImpulseTimer;

	private int animArrowsActive = Animator.StringToHash("ArrowsActive");

	private int animTokenActive = Animator.StringToHash("TokenActive");

	private int animConfettiCannonActive = Animator.StringToHash("ConfettiCannonActive");

	private int animPlateOn = Animator.StringToHash("PlateOn");

	private int animPlateOnImpulse = Animator.StringToHash("PlateOnImpulse");

	public List<GameObject> tokenObjects;

	public List<GameObject> tokenObjectsInserted;

	private bool tokenActive = true;

	internal bool tokenIntroDone;

	internal bool tokenImpactDone;

	[Space]
	public Transform tokenMeshFollowTransform;

	public Transform tokenMeshFollowTransformParent;

	public Transform tokenMeshTargetTransform;

	[Space]
	public AnimationCurve tokenMeshFollowCurve;

	private float tokenMeshFollowLerp;

	[Space]
	public Light tokenLight;

	public List<Color> tokenLightColors;

	public List<MeshRenderer> arrowRenderers;

	public AnimationCurve arrowEmissionCurve;

	private float arrowEmissionLerp;

	private Material arrowMaterial;

	private int shaderAlbedoColor = Shader.PropertyToID("_Color");

	private int shaderEmissionColor = Shader.PropertyToID("_EmissionColor");

	private Color arrowEmissionDefault;

	public List<MeshRenderer> plateEmissionRenderers;

	public AnimationCurve plateEmissionCurveIntro;

	public AnimationCurve plateEmissionCurveOutro;

	public List<Light> plateLights;

	private List<float> plateLightsIntensityDefault = new List<float>();

	private float plateEmissionLerp = 0.1f;

	private float plateLightLerp = 0.1f;

	private Material plateEmissionMaterial;

	private Color plateEmissionDefault;

	private float plateOnTimer;

	private bool platePlayerTarget;

	private bool platePlayerTargetPrevious;

	private PlayerAvatar platePlayerTargetAvatar;

	public List<LineRenderer> grabBeamRenderers;

	public Transform grabBeamOrigin;

	private bool grabBeamActive = true;

	private Vector3 grabBeamTargetPosition;

	private int grabBeamCount = 20;

	private List<Material> grabBeamMaterials = new List<Material>();

	public Transform grabBeamMidTransform;

	public SpringVector3 grabBeamMidSpring;

	[Space]
	public AnimationCurve grabBeamScaleIntro;

	public AnimationCurve grabBeamScaleOutro;

	private float grabBeamScaleLerp = 0.1f;

	private float grabBeamScaleTarget = 1f;

	[Space]
	public List<Transform> grabOrbTransforms;

	private List<Material> grabOrbMaterials = new List<Material>();

	private List<Transform> grabOrbChildren = new List<Transform>();

	private List<Vector3> grabOrbChildrenScale = new List<Vector3>();

	private List<Material> grabBeamAllMaterials = new List<Material>();

	private List<Color> grabBeamAllMaterialsDefaultAlbedo = new List<Color>();

	private List<Color> grabBeamAllMaterialsDefaultEmission = new List<Color>();

	[Space]
	public List<ParticleSystem> grabOrbParticles;

	public ParticleSystem tokenParticleSparkles;

	public List<Gradient> tokenParticleSparklesColors;

	[Space]
	public List<CosmeticShopMachineConfetti> confettis;

	public SpringQuaternionSystem springAntenna01;

	public SpringQuaternionSystem springAntenna02;

	public Sound soundBaseIdleLoop;

	public Sound soundBaseShakeLoop;

	[Space]
	public Transform soundBaseArrowsPosition;

	public Sound soundBaseArrowsBlinkStart;

	public Sound soundBaseArrowsBlinkStop;

	[Space]
	public Transform soundScreenPosition;

	public Sound soundScreensSpeedUp;

	public Sound soundScreensStop;

	[Space]
	public Transform soundTokenPosition;

	public Sound soundTokenSpawn;

	public Sound soundTokenTwirl;

	public Sound soundTokenFly;

	public Sound soundTokenImpact;

	public Sound soundTokenInsert;

	[Space]
	public Transform soundPlatePosition;

	public Sound soundPlateOn;

	public Sound soundPlateOff;

	[Space]
	public Sound soundScreenIconSwitchIntro;

	public Sound soundScreenIconSwitchOutro;

	[Space]
	public Sound soundScreenCurrencyReward;

	[Space]
	public Sound soundScreenCosmeticIntro;

	public Sound soundScreenCosmeticOutro;

	[Space]
	public Sound soundScreenCosmeticFrameIntro;

	public Sound soundScreenCosmeticFrameOutro;

	[Space]
	public Sound soundScreenCosmeticRewardCommon;

	public Sound soundScreenCosmeticRewardUncommon;

	public Sound soundScreenCosmeticRewardRare;

	public Sound soundScreenCosmeticRewardUltraRare;

	[Space]
	public Sound soundCannonsShoot;

	public Sound soundCannonsIntro;

	public Sound soundCannonsOutro;

	private void Awake()
	{
		animator = GetComponent<Animator>();
		animator.keepAnimatorStateOnDisable = true;
		foreach (MeshRenderer arrowRenderer in arrowRenderers)
		{
			if (arrowMaterial == null)
			{
				arrowMaterial = arrowRenderer.material;
			}
			else
			{
				arrowRenderer.material = arrowMaterial;
			}
		}
		arrowEmissionDefault = arrowMaterial.GetColor(shaderEmissionColor);
		arrowEmissionDefault.a = 1f;
		tokenMeshFollowTransform.parent = tokenMeshFollowTransformParent;
		plateEmissionDefault = plateEmissionRenderers[0].material.GetColor(shaderEmissionColor);
		plateEmissionDefault.a = 1f;
		foreach (Light plateLight in plateLights)
		{
			plateLightsIntensityDefault.Add(plateLight.intensity);
			plateLight.intensity = 0f;
		}
		foreach (LineRenderer grabBeamRenderer in grabBeamRenderers)
		{
			grabBeamRenderer.positionCount = grabBeamCount;
			grabBeamMaterials.Add(grabBeamRenderer.material);
			grabBeamAllMaterials.Add(grabBeamRenderer.material);
		}
		int num = 0;
		foreach (Transform grabOrbTransform in grabOrbTransforms)
		{
			Renderer[] componentsInChildren = grabOrbTransform.GetComponentsInChildren<Renderer>();
			foreach (Renderer renderer in componentsInChildren)
			{
				if (!grabOrbParticles.Contains(renderer.GetComponent<ParticleSystem>()))
				{
					grabOrbMaterials.Add(renderer.material);
					grabOrbChildren.Add(renderer.transform);
					grabOrbChildrenScale.Add(renderer.transform.localScale);
					if (num != 0)
					{
						grabBeamAllMaterials.Add(renderer.material);
					}
				}
			}
			num++;
		}
		foreach (Material grabBeamAllMaterial in grabBeamAllMaterials)
		{
			grabBeamAllMaterialsDefaultAlbedo.Add(grabBeamAllMaterial.GetColor(shaderAlbedoColor));
			grabBeamAllMaterialsDefaultEmission.Add(grabBeamAllMaterial.GetColor(shaderEmissionColor));
		}
	}

	private void Update()
	{
		ShakeLogic();
		ArrowLogic();
		SpringLogic();
		TokenLogic();
		ConfettiCannonLogic();
		GrabBeamLogic();
		PlayerEyesLogic();
		PlateLogic();
		AudioLogic();
	}

	private void ShakeLogic()
	{
		if (shakeLayerImpulseTimer > 0f)
		{
			shakeLayerStrength = Mathf.Lerp(shakeLayerStrength, 5f, 20f * Time.deltaTime);
			shakeLayerImpulseTimer -= Time.deltaTime;
		}
		else if (controller.screenSpinningFast)
		{
			shakeLayerStrength = Mathf.Lerp(shakeLayerStrength, 3f, 5f * Time.deltaTime);
		}
		else
		{
			shakeLayerStrength = Mathf.Lerp(shakeLayerStrength, 0.5f, 2f * Time.deltaTime);
		}
		animator.SetLayerWeight(1, shakeLayerStrength);
	}

	private void ArrowLogic()
	{
		if (controller.stateCurrent == CosmeticShopMachine.State.Idle)
		{
			animator.SetBool(animArrowsActive, value: true);
		}
		else
		{
			animator.SetBool(animArrowsActive, value: false);
		}
		if (arrowEmissionLerp < 1f)
		{
			arrowEmissionLerp += 1f * Time.deltaTime;
			arrowMaterial.SetColor(shaderEmissionColor, Color.Lerp(Color.Lerp(Color.black, arrowEmissionDefault, 0.5f), arrowEmissionDefault, arrowEmissionCurve.Evaluate(arrowEmissionLerp)));
		}
	}

	private void SpringLogic()
	{
		springAntenna01.UpdateWorldSpace();
		springAntenna02.UpdateWorldSpace();
	}

	private void TokenLogic()
	{
		if (controller.stateCurrent == CosmeticShopMachine.State.Interact || controller.stateCurrent == CosmeticShopMachine.State.FetchReward || controller.stateCurrent == CosmeticShopMachine.State.FetchRewardDone || controller.stateCurrent == CosmeticShopMachine.State.TokenOutro)
		{
			if (!tokenActive)
			{
				tokenObjects[(int)controller.interactingRarity].SetActive(value: true);
				tokenObjectsInserted[(int)controller.interactingRarity].SetActive(value: true);
				tokenLight.color = tokenLightColors[(int)controller.interactingRarity];
				if ((bool)controller.interactingPlayer)
				{
					Transform headLookAtTransform = controller.interactingPlayer.playerAvatarVisuals.headLookAtTransform;
					GameDirector.instance.CameraShake.ShakeDistance(5f, 3f, 5f, headLookAtTransform.position, 0.1f);
					GameDirector.instance.CameraImpact.ShakeDistance(2f, 3f, 5f, headLookAtTransform.position, 0.05f);
				}
				tokenActive = true;
			}
		}
		else if (tokenActive)
		{
			foreach (GameObject tokenObject in tokenObjects)
			{
				tokenObject.SetActive(value: false);
			}
			foreach (GameObject item in tokenObjectsInserted)
			{
				item.SetActive(value: false);
			}
			tokenActive = false;
			tokenIntroDone = false;
			tokenImpactDone = false;
		}
		if (controller.stateCurrent == CosmeticShopMachine.State.Interact || controller.stateCurrent == CosmeticShopMachine.State.FetchReward || controller.stateCurrent == CosmeticShopMachine.State.FetchRewardDone)
		{
			animator.SetBool(animTokenActive, value: true);
		}
		else
		{
			animator.SetBool(animTokenActive, value: false);
		}
		if (tokenActive)
		{
			tokenMeshFollowLerp += 1f * Time.deltaTime;
			Transform transform = (controller.interactingPlayer ? controller.interactingPlayer.playerAvatarVisuals.headLookAtTransform : tokenMeshTargetTransform);
			tokenMeshFollowTransform.position = Vector3.LerpUnclamped(transform.position, tokenMeshTargetTransform.position, tokenMeshFollowCurve.Evaluate(tokenMeshFollowLerp));
			tokenMeshFollowTransform.rotation = Quaternion.LerpUnclamped(transform.rotation, tokenMeshTargetTransform.rotation, tokenMeshFollowCurve.Evaluate(tokenMeshFollowLerp));
			tokenMeshFollowTransform.localScale = tokenMeshTargetTransform.parent.localScale;
		}
		else
		{
			tokenMeshFollowLerp = 0f;
		}
	}

	private void ConfettiCannonLogic()
	{
		if (controller.stateCurrent == CosmeticShopMachine.State.RewardCosmeticIntro)
		{
			animator.SetBool(animConfettiCannonActive, value: true);
		}
		else
		{
			animator.SetBool(animConfettiCannonActive, value: false);
		}
	}

	private void PlateLogic()
	{
		bool flag = false;
		if (plateOnTimer > 0f)
		{
			if (platePlayerTarget)
			{
				flag = true;
			}
			plateOnTimer -= Time.deltaTime;
			animator.SetBool(animPlateOn, value: true);
			if (plateEmissionLerp < 1f)
			{
				plateEmissionLerp += 2f * Time.deltaTime;
				foreach (MeshRenderer plateEmissionRenderer in plateEmissionRenderers)
				{
					plateEmissionRenderer.material.SetColor(shaderEmissionColor, Color.Lerp(Color.black, plateEmissionDefault, plateEmissionCurveIntro.Evaluate(plateEmissionLerp)));
				}
				plateLights[0].intensity = Mathf.LerpUnclamped(0f, plateLightsIntensityDefault[0], plateEmissionCurveIntro.Evaluate(plateEmissionLerp));
			}
		}
		else
		{
			animator.SetBool(animPlateOn, value: false);
			if (plateEmissionLerp > 0f)
			{
				plateEmissionLerp -= 2f * Time.deltaTime;
				foreach (MeshRenderer plateEmissionRenderer2 in plateEmissionRenderers)
				{
					plateEmissionRenderer2.material.SetColor(shaderEmissionColor, Color.Lerp(Color.black, plateEmissionDefault, plateEmissionCurveOutro.Evaluate(plateEmissionLerp)));
				}
				plateLights[0].intensity = Mathf.LerpUnclamped(0f, plateLightsIntensityDefault[0], plateEmissionCurveOutro.Evaluate(plateEmissionLerp));
			}
		}
		if (flag)
		{
			if (plateLightLerp < 1f)
			{
				plateLightLerp += 2f * Time.deltaTime;
				plateLights[1].intensity = Mathf.LerpUnclamped(0f, plateLightsIntensityDefault[1], plateEmissionCurveIntro.Evaluate(plateLightLerp));
			}
		}
		else if (plateLightLerp > 0f)
		{
			plateLightLerp -= 2f * Time.deltaTime;
			plateLights[1].intensity = Mathf.LerpUnclamped(0f, plateLightsIntensityDefault[1], plateEmissionCurveOutro.Evaluate(plateLightLerp));
		}
	}

	public void PlateSet(PlayerAvatar _playerTarget)
	{
		plateOnTimer = 0.1f;
		if ((bool)_playerTarget)
		{
			platePlayerTargetAvatar = _playerTarget;
			platePlayerTarget = true;
		}
		else
		{
			platePlayerTarget = false;
		}
	}

	private void GrabBeamLogic()
	{
		if (platePlayerTarget != platePlayerTargetPrevious)
		{
			grabBeamActive = false;
			platePlayerTargetPrevious = platePlayerTarget;
		}
		if (plateOnTimer > 0f && (platePlayerTarget || !tokenImpactDone))
		{
			if (!grabBeamActive)
			{
				grabBeamActive = true;
				animator.SetTrigger(animPlateOnImpulse);
				foreach (LineRenderer grabBeamRenderer in grabBeamRenderers)
				{
					grabBeamRenderer.enabled = true;
				}
				grabOrbTransforms[0].gameObject.SetActive(value: true);
				grabOrbParticles[0].Play();
				if (platePlayerTarget && (bool)controller.interactingPlayer && (!controller.interactingPlayer.isLocal || controller.interactingPlayer.playerAvatarVisuals.ShowSelfCheck()))
				{
					grabOrbTransforms[1].gameObject.SetActive(value: true);
					grabOrbParticles[1].Play();
				}
				else
				{
					grabOrbTransforms[1].gameObject.SetActive(value: false);
					grabOrbParticles[1].Stop();
				}
				if (platePlayerTarget)
				{
					grabBeamScaleTarget = 1f;
					int num = 0;
					foreach (Material grabBeamAllMaterial in grabBeamAllMaterials)
					{
						grabBeamAllMaterial.SetColor(shaderAlbedoColor, grabBeamAllMaterialsDefaultAlbedo[num]);
						grabBeamAllMaterial.SetColor(shaderEmissionColor, grabBeamAllMaterialsDefaultEmission[num]);
						num++;
					}
				}
				else
				{
					grabBeamScaleTarget = 0.5f;
					int num2 = 0;
					foreach (Material grabBeamAllMaterial2 in grabBeamAllMaterials)
					{
						Color value = new Color(grabBeamAllMaterialsDefaultAlbedo[num2].r, grabBeamAllMaterialsDefaultAlbedo[num2].g, grabBeamAllMaterialsDefaultAlbedo[num2].b, grabBeamAllMaterialsDefaultAlbedo[num2].a * 0.5f);
						Color value2 = Color.Lerp(grabBeamAllMaterialsDefaultEmission[num2], Color.black, 0.5f);
						grabBeamAllMaterial2.SetColor(shaderAlbedoColor, value);
						grabBeamAllMaterial2.SetColor(shaderEmissionColor, value2);
						num2++;
					}
				}
			}
			if (grabBeamScaleLerp < 1f)
			{
				grabBeamScaleLerp += 2f * Time.deltaTime;
				foreach (LineRenderer grabBeamRenderer2 in grabBeamRenderers)
				{
					grabBeamRenderer2.widthMultiplier = Mathf.LerpUnclamped(0f, grabBeamScaleTarget, grabBeamScaleIntro.Evaluate(grabBeamScaleLerp));
				}
				float num3 = 1f;
				foreach (Transform grabOrbTransform in grabOrbTransforms)
				{
					grabOrbTransform.localScale = Vector3.LerpUnclamped(Vector3.zero, Vector3.one * num3, grabBeamScaleIntro.Evaluate(grabBeamScaleLerp));
					num3 = grabBeamScaleTarget;
				}
			}
		}
		else if (grabBeamActive)
		{
			grabBeamScaleLerp -= 2f * Time.deltaTime;
			foreach (LineRenderer grabBeamRenderer3 in grabBeamRenderers)
			{
				grabBeamRenderer3.widthMultiplier = Mathf.LerpUnclamped(grabBeamScaleTarget, 0f, grabBeamScaleOutro.Evaluate(1f - grabBeamScaleLerp));
			}
			float num4 = 1f;
			foreach (Transform grabOrbTransform2 in grabOrbTransforms)
			{
				grabOrbTransform2.localScale = Vector3.LerpUnclamped(Vector3.one * num4, Vector3.zero, grabBeamScaleOutro.Evaluate(1f - grabBeamScaleLerp));
				num4 = grabBeamScaleTarget;
			}
			if (grabBeamScaleLerp <= 0f)
			{
				grabBeamScaleLerp = 0f;
				grabBeamActive = false;
				foreach (LineRenderer grabBeamRenderer4 in grabBeamRenderers)
				{
					grabBeamRenderer4.enabled = false;
				}
				foreach (Transform grabOrbTransform3 in grabOrbTransforms)
				{
					grabOrbTransform3.gameObject.SetActive(value: false);
				}
				foreach (ParticleSystem grabOrbParticle in grabOrbParticles)
				{
					grabOrbParticle.Stop();
				}
			}
		}
		if (!(grabBeamScaleLerp > 0f))
		{
			return;
		}
		if (platePlayerTarget)
		{
			if ((bool)platePlayerTargetAvatar)
			{
				grabBeamTargetPosition = platePlayerTargetAvatar.tumble.physGrabObject.centerPoint;
			}
		}
		else
		{
			grabBeamTargetPosition = tokenMeshFollowTransform.position;
		}
		Vector3[] array = new Vector3[grabBeamCount];
		for (int i = 0; i < grabBeamCount; i++)
		{
			float t = (float)i / (float)grabBeamCount;
			array[i] = SemiFunc.CalculateBezierPoint(t, grabBeamOrigin.position, grabBeamMidTransform.position, grabBeamTargetPosition);
		}
		foreach (LineRenderer grabBeamRenderer5 in grabBeamRenderers)
		{
			grabBeamRenderer5.SetPositions(array);
		}
		foreach (Material grabBeamMaterial in grabBeamMaterials)
		{
			grabBeamMaterial.mainTextureOffset = new Vector2(Time.time * -2f, 0f);
		}
		foreach (Material grabOrbMaterial in grabOrbMaterials)
		{
			grabOrbMaterial.mainTextureOffset = new Vector2(Time.time * -2f, 0f);
		}
		Vector3 targetPosition = Vector3.Lerp(grabBeamOrigin.position, grabBeamTargetPosition, 0.5f);
		targetPosition += Vector3.forward * Mathf.Sin(Time.time * 10f) * 0.05f;
		targetPosition += Vector3.right * Mathf.Sin(Time.time * 5f) * 0.05f;
		grabBeamMidTransform.position = SemiFunc.SpringVector3Get(grabBeamMidSpring, targetPosition);
		grabOrbTransforms[0].position = grabBeamOrigin.position;
		grabOrbTransforms[1].position = grabBeamTargetPosition;
		int num5 = 0;
		foreach (Transform grabOrbChild in grabOrbChildren)
		{
			Vector3 vector = grabOrbChildrenScale[num5];
			grabOrbChild.localScale = new Vector3(vector.x + Mathf.Sin(Time.time * 10f + (float)num5 * 5f) * 0.03f, vector.y + Mathf.Sin(Time.time * 5f + (float)num5 * 15f) * 0.03f, vector.z + Mathf.Sin(Time.time * 15f + (float)num5 * 20f) * 0.03f);
			num5++;
		}
	}

	private void PlayerEyesLogic()
	{
		Vector3 vector = Vector3.zero;
		if (controller.stateCurrent == CosmeticShopMachine.State.Interact || controller.stateCurrent == CosmeticShopMachine.State.FetchReward || controller.stateCurrent == CosmeticShopMachine.State.FetchRewardDone)
		{
			vector = tokenMeshFollowTransform.position;
		}
		else if (controller.stateCurrent != CosmeticShopMachine.State.Idle)
		{
			vector = controller.screenSpinTransform.position;
		}
		if (!(vector != Vector3.zero))
		{
			return;
		}
		foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
		{
			if (Vector3.Distance(item.transform.position, base.transform.position) < 5f)
			{
				SemiFunc.PlayerEyesOverride(item, vector, 0.5f, base.gameObject);
			}
		}
	}

	private void AudioLogic()
	{
		soundBaseIdleLoop.PlayLoop(playing: true, 1f, 1f);
		float num = shakeLayerStrength / 5f;
		soundBaseShakeLoop.PlayLoop(num > 0.25f, 5f, 0.5f, 1f, Mathf.Min(1f, num));
	}

	public void EventArrowLightStart()
	{
		arrowEmissionLerp = 0f;
		soundBaseArrowsBlinkStart.Play(soundBaseArrowsPosition.position);
	}

	public void EventArrowLightStop()
	{
		soundBaseArrowsBlinkStop.Play(soundBaseArrowsPosition.position);
	}

	public void TokenParticlesStart()
	{
		soundTokenSpawn.Play(soundTokenPosition.position).transform.SetParent(soundTokenPosition);
		ParticleSystem.ColorOverLifetimeModule colorOverLifetime = tokenParticleSparkles.colorOverLifetime;
		colorOverLifetime.color = tokenParticleSparklesColors[(int)controller.interactingRarity];
		tokenParticleSparkles.Play();
	}

	public void EventTokenTwirl()
	{
		soundTokenTwirl.Play(soundTokenPosition.position).transform.SetParent(soundTokenPosition);
	}

	public void EventTokenFly()
	{
		soundTokenFly.Play(soundTokenPosition.position).transform.SetParent(soundTokenPosition);
	}

	public void TokenParticlesEnd()
	{
		soundTokenInsert.Play(soundBaseArrowsPosition.position);
		tokenParticleSparkles.Stop();
	}

	public void EventTokenSlotImpulse()
	{
		GameDirector.instance.CameraShake.ShakeDistance(2f, 3f, 5f, tokenMeshTargetTransform.position, 0.1f);
		GameDirector.instance.CameraImpact.ShakeDistance(2f, 3f, 5f, tokenMeshTargetTransform.position, 0.05f);
		soundTokenImpact.Play(soundBaseArrowsPosition.position);
		shakeLayerImpulseTimer = 0.5f;
		tokenImpactDone = true;
	}

	public void EventTokenIntroDone()
	{
		tokenIntroDone = true;
	}

	public void EventTokenOutroDone()
	{
		GameDirector.instance.CameraShake.ShakeDistance(2f, 3f, 5f, tokenMeshTargetTransform.position, 0.1f);
		GameDirector.instance.CameraImpact.ShakeDistance(2f, 3f, 5f, tokenMeshTargetTransform.position, 0.05f);
		shakeLayerImpulseTimer = 0.5f;
	}

	public void EventConfettiCannonImpulse()
	{
		GameDirector.instance.CameraShake.ShakeDistance(2f, 3f, 5f, tokenMeshTargetTransform.position, 0.1f);
		GameDirector.instance.CameraImpact.ShakeDistance(2f, 3f, 5f, tokenMeshTargetTransform.position, 0.05f);
		shakeLayerImpulseTimer = 0.5f;
		foreach (CosmeticShopMachineConfetti confetti in confettis)
		{
			confetti.Set(controller.interactingRarity);
		}
		soundCannonsShoot.Play(soundBaseArrowsPosition.position);
	}

	public void EventScreensSpeedUp()
	{
		soundScreensSpeedUp.Play(soundScreenPosition.position);
	}

	public void EventScreensStop()
	{
		soundScreensStop.Play(soundScreenPosition.position);
	}

	public void EventPlateOn()
	{
		soundPlateOn.Play(soundPlatePosition.position);
	}

	public void EventPlateOff()
	{
		soundPlateOff.Play(soundPlatePosition.position);
	}

	public void EventScreenIconSwitchIntro()
	{
		soundScreenIconSwitchIntro.Play(soundScreenPosition.position);
	}

	public void EventScreenIconSwitchOutro()
	{
		soundScreenIconSwitchOutro.Play(soundScreenPosition.position);
	}

	public void EventScreenCurrencyReward()
	{
		soundScreenCurrencyReward.Play(soundScreenPosition.position);
	}

	public void EventScreenCosmeticIntro()
	{
		soundScreenCosmeticIntro.Play(soundScreenPosition.position);
	}

	public void EventScreenCosmeticOutro()
	{
		soundScreenCosmeticOutro.Play(soundScreenPosition.position);
	}

	public void EventScreenCosmeticFrameIntro()
	{
		soundScreenCosmeticFrameIntro.Play(soundScreenPosition.position);
	}

	public void EventScreenCosmeticFrameOutro()
	{
		soundScreenCosmeticFrameOutro.Play(soundScreenPosition.position);
	}

	public void EventScreenCosmeticReward()
	{
		switch (controller.interactingRarity)
		{
		case SemiFunc.Rarity.Common:
			soundScreenCosmeticRewardCommon.Play(soundScreenPosition.position);
			break;
		case SemiFunc.Rarity.Uncommon:
			soundScreenCosmeticRewardUncommon.Play(soundScreenPosition.position);
			break;
		case SemiFunc.Rarity.Rare:
			soundScreenCosmeticRewardRare.Play(soundScreenPosition.position);
			break;
		case SemiFunc.Rarity.UltraRare:
			soundScreenCosmeticRewardUltraRare.Play(soundScreenPosition.position);
			break;
		}
	}

	public void EventCannonsIntro()
	{
		soundCannonsIntro.Play(soundBaseArrowsPosition.position);
	}

	public void EventCannonsOutro()
	{
		soundCannonsOutro.Play(soundBaseArrowsPosition.position);
	}
}
