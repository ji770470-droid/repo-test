using System;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using UnityEngine;

public class UpgradeStand : MonoBehaviour
{
	public enum State
	{
		Idle = 0,
		Press = 1,
		PressFail = 2,
		PressSucceed = 3,
		Charging = 4,
		ChargingRollback = 5,
		RerollCloseHatch = 6,
		RerollRollStart = 7,
		RerollRolling = 8,
		RerollRollEnd = 9,
		RerollOpenHatch = 10,
		Broken = 11
	}

	[Serializable]
	public class BuildUpStage
	{
		public MeshRenderer[] emissionMeshes;

		public Color stageColor = new Color(1f, 0.5f, 0f);

		public float lightIntensity = 1f;
	}

	private struct CachedUpgrade
	{
		public Item itemData;

		public Vector3 position;

		public Quaternion rotation;

		public int instanceID;
	}

	[Header("Refs")]
	private PhotonView photonView;

	public StaticGrabObject buttonGrabObject;

	public Transform button;

	public Transform hatch;

	public Transform upgradeCompartment;

	public Transform upgradeInsideBoxCheck;

	public GameObject hatchClosed;

	public GameObject hatchHurtCollider;

	public GameObject rerollCompartmentHurtColliders;

	public Transform allMeshesTransform;

	public LocalizedAsset interactLocalized;

	[Header("Particles")]
	public ParticleSystem hatchParticles;

	public ParticleSystem rollingParticles;

	[Header("Animation Curves")]
	public AnimationCurve buttonPressAnimationCurve;

	public AnimationCurve buttonDenyCurve;

	public AnimationCurve hatchAnimationCurve;

	public AnimationCurve rollStartShakeCurve;

	public AnimationCurve rollCurve;

	public AnimationCurve rollEndShakeCurve;

	[Header("Sounds")]
	public Sound soundButtonPress;

	public Sound soundButtonDeny;

	public Sound soundHatchClose;

	public Sound soundRollStart;

	public Sound soundRolling;

	public Sound soundRollEnd;

	public Sound soundHatchOpen;

	public Sound soundButtonTwistUp;

	public Sound soundButtonTwistDown;

	public Sound soundStageBeep;

	public Sound soundStateOn;

	public Sound soundStateOff;

	public Sound soundFluorescentLightTurnOff;

	public Sound soundRerollStart;

	public Sound soundRerollEnd;

	public Sound soundRerollTick;

	public Sound soundRerollSettle;

	public Sound soundFinalRollSqueak;

	public Sound soundHatchCloseImpact;

	public Sound soundHatchOpenImpact;

	[Header("Materials")]
	public MeshRenderer buttonRenderer;

	public Material buttonNormalMaterial;

	public Material buttonDenyMaterial;

	[Header("Springs")]
	public SpringQuaternion meshRotationSpring;

	public SpringVector3 meshPositionSpring;

	public SpringFloat buttonRotationSpring;

	[Header("Build Up")]
	public BuildUpStage[] buildUpStages = new BuildUpStage[4];

	public Light buildUpLight;

	public AnimationCurve buildUpIntroCurve;

	public AnimationCurve buildUpOutroCurve;

	public AnimationCurve flickerFadeLightCurve;

	[Header("Broken Button")]
	public GameObject buttonRubble;

	public GameObject fireHurtCollider;

	public Light fireLight;

	public ParticleSystem particleButtonBreak;

	public ParticleSystem particleFireLoop;

	public Sound soundButtonBreak;

	public Sound soundLilButtonFire;

	[Header("Break Build Up")]
	public ParticleSystem buildUpParticles;

	public Sound soundBuildUpLoop;

	public float buildUpDuration = 1.025f;

	private const float buildUpStageIntroDuration = 0.3f;

	private const float buildUpStageOutroDuration = 0.5f;

	private const float buildUpHoldAtFinalDuration = 0.5f;

	private float chargeElapsed;

	private bool[] chargeStageTriggered;

	private int rollbackTopStage;

	private int rollbackCurrentStage;

	private float rollbackCurrentStageElapsed;

	private float rollbackCurrentStageStartEmission;

	private float rollbackCurrentStageStartLightIntensity;

	private Color rollbackCurrentStageStartLightColor;

	private float rollbackCurrentStageEndLightIntensity;

	private Color rollbackCurrentStageEndLightColor;

	private bool rollbackResumeRequested;

	private bool chargingResumingFromRollback;

	private bool chargingFinishingStageForRollback;

	private float chargingFinishStageTargetElapsed;

	private const float buttonTotalRotationAngle = 180f;

	private float buttonStageRotationAngle;

	private float buttonRotationAngle;

	private float buttonRotationTarget;

	private Quaternion buttonOriginalRotation;

	public State currentState;

	private bool stateStart = true;

	private float stateTimer;

	private float stateTimerMax;

	private int rerollCount;

	private bool isBroken;

	private int maxRerollCount = -1;

	private bool breakSequenceTriggered;

	private bool skipBrokenIntroFX;

	private bool fireActive;

	private float firePerlinOffsetX;

	private float firePerlinOffsetY;

	private float fireLightFadeInTimer;

	private const float fireLightFadeInDuration = 0.35f;

	private List<CachedUpgrade> cachedUpgrades = new List<CachedUpgrade>();

	private Vector3 buttonOriginalPosition;

	private float buttonAnimationEval;

	private Vector3 hatchOriginalPosition;

	private Vector3 hatchOriginalScale;

	private float hatchAnimationEval;

	private Quaternion compartmentOriginalRotation;

	private float compartmentAnimationEval;

	private Vector3 allMeshesOriginalPosition;

	private Quaternion allMeshesOriginalRotation;

	private float soundRollingLoopTimer;

	private bool hatchParticlesPlayedOnClose;

	private bool hatchParticlesPlayedOnOpen;

	private bool hatchCloseImpactPlayed;

	private bool hatchOpenImpactPlayed;

	private bool buttonPopUpSoundPlayed;

	private int ratchetSoundsPlayed;

	private int rerollTicksPlayed;

	private const int rerollTickTotal = 12;

	private bool finalRollSqueakPlayed;

	private float buttonPopLightStartIntensity;

	private bool buttonPopLightCaptured;

	private bool rollEndBackwardJoltApplied;

	private float[] stageFlickerSpeeds;

	private bool buildUpActive;

	private float buildUpTimer;

	private bool fluorescentFlickerActive;

	private float fluorescentFlickerElapsed;

	private float fluorescentFlickerNextTime;

	private const float fluorescentFlickerDuration = 1f;

	private string cachedHoverText;

	private int RerollCost => 5 + rerollCount * 5;

	private void Start()
	{
		buttonOriginalPosition = button.localPosition;
		buttonOriginalRotation = button.localRotation;
		hatchOriginalPosition = hatch.localPosition;
		hatchOriginalScale = hatch.localScale;
		compartmentOriginalRotation = upgradeCompartment.localRotation;
		allMeshesOriginalPosition = allMeshesTransform.localPosition;
		allMeshesOriginalRotation = allMeshesTransform.localRotation;
		photonView = GetComponent<PhotonView>();
		chargeStageTriggered = new bool[buildUpStages.Length];
		ResetBuildUpVisuals();
		buttonStageRotationAngle = 180f / (float)buildUpStages.Length;
		buttonRotationSpring.speed = 80f;
		buttonRotationSpring.damping = 0.25f;
		meshRotationSpring.speed *= 0.75f;
		meshPositionSpring.speed *= 0.75f;
		RecalculateRerollText();
		LocalizationManager.instance.AddLocalizationChangedCallback(RecalculateRerollText);
	}

	private void OnDestroy()
	{
		LocalizationManager.instance.RemoveLocalizationChangedCallback(RecalculateRerollText);
	}

	private void RecalculateRerollText()
	{
		string cost = "<color=#FF0000><nobr>-" + SemiFunc.DollarGetString(RerollCost) + "k</nobr></color>";
		buttonGrabObject.hoverText = interactLocalized.GetLocalizedString(new object[1]
		{
			new { cost }
		});
	}

	private void Update()
	{
		HandleCostDisplay();
		StateMachine();
		UpdateButtonRotationSpring();
		ApplyButtonRotation();
		UpdateMeshSprings();
		UpdateFire();
		UpdateBuildUp();
		UpdateFluorescentFlicker();
		if (stateTimer <= stateTimerMax)
		{
			stateTimer += Time.deltaTime;
		}
	}

	private void UpdateBuildUp()
	{
		if (buildUpActive && soundBuildUpLoop != null)
		{
			buildUpTimer += Time.deltaTime;
			float t = Mathf.Clamp01(buildUpTimer / buildUpDuration);
			float pitchMultiplier = Mathf.Lerp(1f, 4f, t);
			float volumeMultiplier = Mathf.Lerp(0f, 0.6f, t);
			soundBuildUpLoop.PlayLoop(playing: true, 100f, 100f, pitchMultiplier, volumeMultiplier);
		}
	}

	private void UpdateFluorescentFlicker()
	{
		if (fluorescentFlickerActive && soundFluorescentLightTurnOff != null)
		{
			fluorescentFlickerElapsed += Time.deltaTime;
			if (fluorescentFlickerElapsed >= 1f)
			{
				fluorescentFlickerActive = false;
			}
			else if (fluorescentFlickerElapsed >= fluorescentFlickerNextTime)
			{
				float num = fluorescentFlickerElapsed / 1f;
				float volumeMultiplier = Mathf.Lerp(0.5f, 0.1f, num);
				soundFluorescentLightTurnOff.Pitch = 4f + UnityEngine.Random.Range(0f, 3f);
				soundFluorescentLightTurnOff.Play(base.transform.position, volumeMultiplier);
				float num2 = Mathf.Lerp(0.06f, 0.4f, Mathf.Pow(num, 1.5f));
				float num3 = Mathf.Lerp(0.008f, 0.5f, num * num);
				float num4 = num2 + UnityEngine.Random.Range(0f - num3, num3);
				fluorescentFlickerNextTime = fluorescentFlickerElapsed + Mathf.Max(0.005f, num4);
			}
		}
	}

	private void UpdateButtonRotationSpring()
	{
		buttonRotationAngle = SemiFunc.SpringFloatGet(buttonRotationSpring, buttonRotationTarget);
	}

	private void UpdateMeshSprings()
	{
		if (StateIs(State.RerollRollStart) || StateIs(State.RerollRolling) || StateIs(State.RerollRollEnd))
		{
			meshRotationSpring.springVelocity += new Vector3(UnityEngine.Random.Range(-4f, 4f), UnityEngine.Random.Range(-4f, 4f), UnityEngine.Random.Range(-4f, 4f)) * (Time.deltaTime * 10f);
			meshPositionSpring.springVelocity += new Vector3(UnityEngine.Random.Range(-0.8f, 0.8f), UnityEngine.Random.Range(-0.8f, 0.8f), UnityEngine.Random.Range(-0.8f, 0.8f)) * (Time.deltaTime * 2f);
		}
		allMeshesTransform.localRotation = SemiFunc.SpringQuaternionGet(meshRotationSpring, allMeshesOriginalRotation);
		allMeshesTransform.localPosition = SemiFunc.SpringVector3Get(meshPositionSpring, allMeshesOriginalPosition);
	}

	private void HandleCostDisplay()
	{
		if (!isBroken && StateIs(State.Charging) && buttonGrabObject.playerGrabbing.Contains(PhysGrabber.instance))
		{
			buttonGrabObject.ShowHoverText();
		}
	}

	private void StateMachine()
	{
		switch (currentState)
		{
		case State.Idle:
			StateIdle();
			break;
		case State.Press:
			StatePress();
			break;
		case State.PressFail:
			StatePressFail();
			break;
		case State.PressSucceed:
			StatePressSucceed();
			break;
		case State.Charging:
			StateCharging();
			break;
		case State.ChargingRollback:
			StateChargingRollback();
			break;
		case State.RerollCloseHatch:
			StateRerollCloseHatch();
			break;
		case State.RerollRollStart:
			StateRerollRollStart();
			break;
		case State.RerollRolling:
			StateRerollRolling();
			break;
		case State.RerollRollEnd:
			StateRerollRollEnd();
			break;
		case State.RerollOpenHatch:
			StateRerollOpenHatch();
			break;
		case State.Broken:
			StateBroken();
			break;
		}
	}

	public bool StateIs(State state)
	{
		return currentState == state;
	}

	public void StateSet(State newState)
	{
		if (currentState != newState && SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("StateSetRPC", RpcTarget.All, (int)newState);
			}
			else
			{
				StateSetRPC((int)newState);
			}
		}
	}

	[PunRPC]
	private void StateSetRPC(int _newState, PhotonMessageInfo info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(info))
		{
			if (currentState != (State)_newState)
			{
				stateStart = true;
				currentState = (State)_newState;
			}
		}
	}

	private void SyncRerollCount()
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("SyncRerollCountRPC", RpcTarget.Others, rerollCount);
		}
	}

	[PunRPC]
	private void SyncRerollCountRPC(int _rerollCount, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			rerollCount = _rerollCount;
			RecalculateRerollText();
		}
	}

	private void SyncMaxRerollCount()
	{
		if (SemiFunc.IsMultiplayer())
		{
			photonView.RPC("SyncMaxRerollCountRPC", RpcTarget.Others, maxRerollCount);
		}
	}

	[PunRPC]
	private void SyncMaxRerollCountRPC(int _maxRerollCount, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			maxRerollCount = _maxRerollCount;
		}
	}

	private void SetBroken()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("SetBrokenRPC", RpcTarget.All);
			}
			else
			{
				SetBrokenRPC();
			}
		}
	}

	[PunRPC]
	private void SetBrokenRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			isBroken = true;
			StateSet(State.Broken);
		}
	}

	public void OnClick()
	{
		if ((StateIs(State.Idle) || StateIs(State.Broken)) && SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (isBroken)
			{
				StateSet(State.PressFail);
			}
			else
			{
				StateSet(State.Press);
			}
		}
	}

	public void OnRelease()
	{
	}

	private void StateIdle()
	{
		if (stateStart)
		{
			stateTimerMax = 0f;
			stateTimer = 0f;
			button.localPosition = buttonOriginalPosition;
			buttonAnimationEval = 0f;
			if (buttonRenderer != null && buttonNormalMaterial != null)
			{
				buttonRenderer.material = buttonNormalMaterial;
			}
			buttonRotationTarget = 0f;
			chargingFinishingStageForRollback = false;
			ResetBuildUpVisuals();
			if (!isBroken && !buttonGrabObject.gameObject.activeSelf)
			{
				buttonGrabObject.gameObject.SetActive(value: true);
			}
			stateStart = false;
		}
	}

	private void StatePress()
	{
		if (!stateStart)
		{
			return;
		}
		stateTimerMax = 0.001f;
		stateTimer = 0f;
		stateStart = false;
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.StatGetRunCurrency() >= RerollCost && AnyUpgradesInside())
			{
				StateSet(State.Charging);
			}
			else
			{
				StateSet(State.PressFail);
			}
		}
	}

	private void StatePressFail()
	{
		if (stateStart)
		{
			stateTimerMax = 0.3f;
			stateTimer = 0f;
			buttonAnimationEval = 0f;
			if (soundButtonDeny != null)
			{
				soundButtonDeny.Play(button.position);
			}
			if (buttonRenderer != null && buttonDenyMaterial != null)
			{
				buttonRenderer.material = buttonDenyMaterial;
			}
			GameDirector.instance.CameraImpact.ShakeDistance(2f, 3f, 8f, button.position, 0.1f);
			GameDirector.instance.CameraShake.ShakeDistance(2f, 3f, 8f, button.position, 0.1f);
			stateStart = false;
		}
		buttonAnimationEval += 3f * Time.deltaTime;
		buttonAnimationEval = Mathf.Clamp01(buttonAnimationEval);
		float num = buttonDenyCurve.Evaluate(buttonAnimationEval);
		buttonRotationTarget = 22.5f * num;
		if (SemiFunc.IsMasterClientOrSingleplayer() && stateTimer >= stateTimerMax)
		{
			if (isBroken)
			{
				StateSet(State.Broken);
			}
			else
			{
				StateSet(State.Idle);
			}
		}
	}

	private void StatePressSucceed()
	{
		if (stateStart)
		{
			if (SemiFunc.IsMasterClientOrSingleplayer() && (SemiFunc.StatGetRunCurrency() < RerollCost || !AnyUpgradesInside()))
			{
				stateTimerMax = float.MaxValue;
				stateStart = false;
				StateSet(State.PressFail);
				return;
			}
			stateTimerMax = 0.3f;
			stateTimer = 0f;
			buttonAnimationEval = 0f;
			if (soundButtonPress != null)
			{
				soundButtonPress.Play(button.position);
			}
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				SemiFunc.StatSetRunCurrency(SemiFunc.StatGetRunCurrency() - RerollCost);
				if ((bool)RoundDirector.instance.extractionPointCurrent)
				{
					RoundDirector.instance.extractionPointCurrent.UpdateHaulTextShop();
				}
				if (maxRerollCount < 0)
				{
					maxRerollCount = UnityEngine.Random.Range(1, 4);
					SyncMaxRerollCount();
				}
				rerollCount++;
				RecalculateRerollText();
				SyncRerollCount();
				if (CurrencyUI.instance != null)
				{
					CurrencyUI.instance.FetchCurrency();
				}
			}
			GameDirector.instance.CameraImpact.ShakeDistance(2f, 3f, 8f, button.position, 0.1f);
			GameDirector.instance.CameraShake.ShakeDistance(2f, 3f, 8f, button.position, 0.1f);
			stateStart = false;
		}
		buttonAnimationEval += 8f * Time.deltaTime;
		buttonAnimationEval = Mathf.Clamp01(buttonAnimationEval);
		float num = buttonPressAnimationCurve.Evaluate(buttonAnimationEval);
		button.localPosition = new Vector3(buttonOriginalPosition.x, buttonOriginalPosition.y - 0.06f * num, buttonOriginalPosition.z);
		if (SemiFunc.IsMasterClientOrSingleplayer() && stateTimer >= stateTimerMax)
		{
			StateSet(State.RerollCloseHatch);
		}
	}

	private void StateCharging()
	{
		if (stateStart)
		{
			stateTimerMax = 0f;
			stateTimer = 0f;
			if (!chargingResumingFromRollback)
			{
				chargeElapsed = 0f;
				for (int i = 0; i < chargeStageTriggered.Length; i++)
				{
					chargeStageTriggered[i] = false;
				}
				ResetBuildUpVisuals();
				buttonRotationTarget = 0f;
			}
			if ((bool)buildUpLight)
			{
				buildUpLight.gameObject.SetActive(value: true);
			}
			chargingResumingFromRollback = false;
			chargingFinishingStageForRollback = false;
			stateStart = false;
		}
		float num = (float)buildUpStages.Length * 0.3f;
		if (SemiFunc.IsMasterClientOrSingleplayer() && chargeElapsed < num)
		{
			if (buttonGrabObject.playerGrabbing.Count > 0)
			{
				chargingFinishingStageForRollback = false;
			}
			else if (!chargingFinishingStageForRollback)
			{
				chargingFinishingStageForRollback = true;
				int num2 = Mathf.Clamp(Mathf.FloorToInt(chargeElapsed / 0.3f), 0, buildUpStages.Length - 1);
				chargingFinishStageTargetElapsed = (float)(num2 + 1) * 0.3f - 0.001f;
			}
		}
		chargeElapsed += Time.deltaTime;
		bool flag = false;
		if (chargingFinishingStageForRollback && chargeElapsed >= chargingFinishStageTargetElapsed)
		{
			chargeElapsed = chargingFinishStageTargetElapsed;
			flag = true;
		}
		buttonRotationTarget = ComputeChargingButtonTarget(chargeElapsed);
		for (int j = 0; j < buildUpStages.Length; j++)
		{
			float num3 = (float)j * 0.3f;
			if (chargeElapsed < num3)
			{
				continue;
			}
			BuildUpStage stage = buildUpStages[j];
			if (!chargeStageTriggered[j])
			{
				chargeStageTriggered[j] = true;
				if (soundStageBeep != null)
				{
					soundStageBeep.Pitch = Mathf.Lerp(0.8f, 1.4f, (float)j / (float)(buildUpStages.Length - 1));
					soundStageBeep.Play(base.transform.position);
				}
				if (soundStateOn != null)
				{
					soundStateOn.Play(base.transform.position);
				}
				if (soundButtonTwistUp != null)
				{
					soundButtonTwistUp.Pitch = 1f + (float)j * 0.2f;
					soundButtonTwistUp.Play(button.position);
				}
			}
			float num4 = Mathf.Clamp01((chargeElapsed - num3) / 0.3f);
			float value = (SemiFunc.Photosensitivity() ? num4 : buildUpIntroCurve.Evaluate(num4));
			ApplyStageEmission(stage, value);
		}
		UpdateBuildUpLight(chargeElapsed);
		if (SemiFunc.IsMasterClientOrSingleplayer() & flag)
		{
			StateSet(State.ChargingRollback);
			return;
		}
		float num5 = num + 0.5f;
		if (SemiFunc.IsMasterClientOrSingleplayer() && chargeElapsed >= num5)
		{
			if (SemiFunc.StatGetRunCurrency() >= RerollCost && AnyUpgradesInside())
			{
				StateSet(State.PressSucceed);
			}
			else
			{
				StateSet(State.PressFail);
			}
		}
	}

	private void StateChargingRollback()
	{
		if (stateStart)
		{
			stateTimerMax = 0.5f;
			stateTimer = 0f;
			rollbackResumeRequested = false;
			rollbackTopStage = Mathf.Clamp(Mathf.FloorToInt(chargeElapsed / 0.3f), 0, buildUpStages.Length - 1);
			BeginSubstageOutro(rollbackTopStage);
			stateStart = false;
		}
		if (rollbackCurrentStage < 0)
		{
			return;
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			rollbackResumeRequested = buttonGrabObject.playerGrabbing.Count > 0;
		}
		rollbackCurrentStageElapsed += Time.deltaTime;
		float num = Mathf.Clamp01(rollbackCurrentStageElapsed / 0.5f);
		float num2 = (SemiFunc.Photosensitivity() ? num : buildUpOutroCurve.Evaluate(num));
		float num3 = 1f - num2;
		ApplyStageEmission(buildUpStages[rollbackCurrentStage], rollbackCurrentStageStartEmission * num3);
		if ((bool)buildUpLight)
		{
			buildUpLight.intensity = Mathf.Lerp(rollbackCurrentStageEndLightIntensity, rollbackCurrentStageStartLightIntensity, num3);
			buildUpLight.color = Color.Lerp(rollbackCurrentStageEndLightColor, rollbackCurrentStageStartLightColor, num3);
		}
		if (!(num >= 1f))
		{
			return;
		}
		ApplyStageEmission(buildUpStages[rollbackCurrentStage], 0f);
		if (SemiFunc.IsMasterClientOrSingleplayer() && rollbackResumeRequested)
		{
			int num4 = rollbackCurrentStage;
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ResumeChargingFromRollbackRPC", RpcTarget.All, num4);
			}
			else
			{
				ResumeChargingFromRollbackRPC(num4);
			}
			return;
		}
		rollbackCurrentStage--;
		if (rollbackCurrentStage < 0)
		{
			ResetBuildUpVisuals();
			buttonRotationTarget = 0f;
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				StateSet(State.Idle);
			}
		}
		else
		{
			BeginSubstageOutro(rollbackCurrentStage);
		}
	}

	[PunRPC]
	private void ResumeChargingFromRollbackRPC(int stageJustRolledBack, PhotonMessageInfo info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(info))
		{
			chargeElapsed = (float)stageJustRolledBack * 0.3f;
			for (int i = 0; i < chargeStageTriggered.Length; i++)
			{
				chargeStageTriggered[i] = i < stageJustRolledBack;
			}
			chargingResumingFromRollback = true;
			rollbackResumeRequested = false;
			stateStart = true;
			currentState = State.Charging;
		}
	}

	private void BeginSubstageOutro(int stageIndex)
	{
		rollbackCurrentStage = stageIndex;
		rollbackCurrentStageElapsed = 0f;
		BuildUpStage buildUpStage = buildUpStages[stageIndex];
		rollbackCurrentStageStartEmission = ((stageIndex == rollbackTopStage) ? Mathf.Clamp01(GetStageIntroValue(stageIndex, chargeElapsed)) : 1f);
		if ((bool)buildUpLight)
		{
			rollbackCurrentStageStartLightIntensity = buildUpLight.intensity;
			rollbackCurrentStageStartLightColor = buildUpLight.color;
		}
		else
		{
			rollbackCurrentStageStartLightIntensity = 0f;
			rollbackCurrentStageStartLightColor = Color.black;
		}
		if (stageIndex == 0)
		{
			rollbackCurrentStageEndLightIntensity = 0f;
			rollbackCurrentStageEndLightColor = buildUpStage.stageColor;
		}
		else
		{
			BuildUpStage buildUpStage2 = buildUpStages[stageIndex - 1];
			rollbackCurrentStageEndLightIntensity = buildUpStage2.lightIntensity;
			rollbackCurrentStageEndLightColor = buildUpStage2.stageColor;
		}
		buttonRotationTarget = (float)stageIndex * buttonStageRotationAngle;
		if (soundStageBeep != null)
		{
			soundStageBeep.Pitch = Mathf.Lerp(0.8f, 1.4f, (float)stageIndex / (float)(buildUpStages.Length - 1));
			soundStageBeep.Play(base.transform.position);
		}
		if (soundStateOff != null)
		{
			soundStateOff.Play(base.transform.position);
		}
		if (soundButtonTwistDown != null)
		{
			soundButtonTwistDown.Pitch = 1f + (float)stageIndex * 0.2f;
			soundButtonTwistDown.Play(button.position);
		}
	}

	private float GetStageIntroValue(int stageIndex, float chargeTime)
	{
		float num = (float)stageIndex * 0.3f;
		if (chargeTime < num)
		{
			return 0f;
		}
		float num2 = Mathf.Clamp01((chargeTime - num) / 0.3f);
		if (!SemiFunc.Photosensitivity())
		{
			return buildUpIntroCurve.Evaluate(num2);
		}
		return num2;
	}

	private void ApplyStageEmission(BuildUpStage stage, float value)
	{
		if (stage.emissionMeshes == null)
		{
			return;
		}
		Color value2 = Color.Lerp(Color.black, stage.stageColor, Mathf.Clamp01(value));
		MeshRenderer[] emissionMeshes = stage.emissionMeshes;
		foreach (MeshRenderer meshRenderer in emissionMeshes)
		{
			if ((bool)meshRenderer)
			{
				Material material = meshRenderer.material;
				material.EnableKeyword("_EMISSION");
				material.SetColor("_EmissionColor", value2);
			}
		}
	}

	private void UpdateBuildUpLight(float chargeTime)
	{
		if ((bool)buildUpLight)
		{
			float max = (float)buildUpStages.Length * 0.3f;
			float num = Mathf.Clamp(chargeTime, 0f, max);
			int num2 = Mathf.FloorToInt(num / 0.3f);
			if (num2 >= buildUpStages.Length)
			{
				num2 = buildUpStages.Length - 1;
			}
			float num3 = (float)num2 * 0.3f;
			float num4 = Mathf.Clamp01((num - num3) / 0.3f);
			float t = (SemiFunc.Photosensitivity() ? num4 : buildUpIntroCurve.Evaluate(num4));
			float num5 = ((num2 == 0) ? 0f : buildUpStages[num2 - 1].lightIntensity);
			Color color = ((num2 == 0) ? buildUpStages[0].stageColor : buildUpStages[num2 - 1].stageColor);
			buildUpLight.intensity = Mathf.Lerp(num5, buildUpStages[num2].lightIntensity, t);
			buildUpLight.color = Color.Lerp(color, buildUpStages[num2].stageColor, t);
		}
	}

	private void ResetBuildUpVisuals()
	{
		BuildUpStage[] array = buildUpStages;
		foreach (BuildUpStage stage in array)
		{
			ApplyStageEmission(stage, 0f);
		}
		if ((bool)buildUpLight)
		{
			buildUpLight.intensity = 0f;
			buildUpLight.gameObject.SetActive(value: false);
		}
	}

	private float ComputeChargingButtonTarget(float chargeTime)
	{
		return (float)Mathf.Clamp(Mathf.FloorToInt(chargeTime / 0.3f) + 1, 0, buildUpStages.Length) * buttonStageRotationAngle;
	}

	private void ApplyButtonRotation()
	{
		button.localRotation = buttonOriginalRotation * Quaternion.Euler(0f, buttonRotationAngle, 0f);
	}

	private void StateRerollCloseHatch()
	{
		if (stateStart)
		{
			stateTimerMax = 0.4f;
			stateTimer = 0f;
			hatchAnimationEval = 0f;
			hatchParticlesPlayedOnClose = false;
			hatchCloseImpactPlayed = false;
			if (buttonGrabObject.gameObject.activeSelf)
			{
				buttonGrabObject.gameObject.SetActive(value: false);
			}
			if (hatchParticles != null)
			{
				hatchParticles.Play(withChildren: true);
			}
			if (soundHatchClose != null)
			{
				soundHatchClose.Play(hatch.position);
			}
			if (soundRerollStart != null)
			{
				soundRerollStart.Play(base.transform.position);
			}
			GameDirector.instance.CameraImpact.ShakeDistance(3f, 3f, 8f, hatch.position, 0.1f);
			GameDirector.instance.CameraShake.ShakeDistance(3f, 3f, 8f, hatch.position, 0.1f);
			stateStart = false;
		}
		hatchAnimationEval += 1f / stateTimerMax * Time.deltaTime;
		hatchAnimationEval = Mathf.Clamp01(hatchAnimationEval);
		float t = hatchAnimationCurve.Evaluate(hatchAnimationEval);
		hatch.localPosition = new Vector3(hatchOriginalPosition.x, Mathf.Lerp(-0.714f, -0.146f, t), hatchOriginalPosition.z);
		hatch.localScale = new Vector3(hatchOriginalScale.x, Mathf.Lerp(0.655f, 1f, t), hatchOriginalScale.z);
		if (hatchAnimationEval >= 0.2f)
		{
			if (hatchClosed != null)
			{
				hatchClosed.SetActive(value: true);
			}
			if (hatchHurtCollider != null)
			{
				hatchHurtCollider.SetActive(value: true);
			}
		}
		if (hatchAnimationEval >= 0.5f && !hatchParticlesPlayedOnClose)
		{
			hatchParticlesPlayedOnClose = true;
			if (hatchParticles != null)
			{
				hatchParticles.Play(withChildren: true);
			}
		}
		if (hatchAnimationEval >= 0.2f && !hatchCloseImpactPlayed)
		{
			hatchCloseImpactPlayed = true;
			if (soundHatchCloseImpact != null)
			{
				soundHatchCloseImpact.Play(hatch.position);
			}
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && stateTimer >= stateTimerMax)
		{
			StateSet(State.RerollRollStart);
		}
	}

	private void StateRerollRollStart()
	{
		if (stateStart)
		{
			stateTimerMax = 0.3f;
			stateTimer = 0f;
			compartmentAnimationEval = 0f;
			if (hatchHurtCollider != null)
			{
				hatchHurtCollider.SetActive(value: false);
			}
			if (soundRollStart != null)
			{
				soundRollStart.Play(upgradeCompartment.position);
			}
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				CacheAndDestroyUpgrades();
			}
			GameDirector.instance.CameraImpact.ShakeDistance(3f, 3f, 8f, upgradeCompartment.position, 0.1f);
			GameDirector.instance.CameraShake.ShakeDistance(3f, 3f, 8f, upgradeCompartment.position, 0.1f);
			meshRotationSpring.springVelocity += new Vector3(5f, 0f, 0f);
			meshPositionSpring.springVelocity += new Vector3(0f, 2f, 0f);
			stateStart = false;
		}
		compartmentAnimationEval += 1f / stateTimerMax * Time.deltaTime;
		compartmentAnimationEval = Mathf.Clamp01(compartmentAnimationEval);
		float num = rollStartShakeCurve.Evaluate(compartmentAnimationEval);
		upgradeCompartment.localRotation = compartmentOriginalRotation * Quaternion.Euler(num * 20f, 0f, 0f);
		if (SemiFunc.IsMasterClientOrSingleplayer() && stateTimer >= stateTimerMax)
		{
			StateSet(State.RerollRolling);
		}
	}

	private void StateRerollRolling()
	{
		if (stateStart)
		{
			stateTimerMax = 0.5f;
			stateTimer = 0f;
			compartmentAnimationEval = 0f;
			rerollTicksPlayed = 0;
			finalRollSqueakPlayed = false;
			if (rerollCompartmentHurtColliders != null)
			{
				rerollCompartmentHurtColliders.SetActive(value: true);
			}
			if (rollingParticles != null)
			{
				rollingParticles.Play(withChildren: true);
			}
			if (soundRolling != null)
			{
				soundRolling.Play(upgradeCompartment.position);
			}
			stateStart = false;
		}
		compartmentAnimationEval += 1f / stateTimerMax * Time.deltaTime;
		compartmentAnimationEval = Mathf.Clamp01(compartmentAnimationEval);
		float num = rollCurve.Evaluate(compartmentAnimationEval);
		upgradeCompartment.localRotation = compartmentOriginalRotation * Quaternion.Euler(num * 360f, 0f, 0f);
		float num2 = stateTimerMax / 12f;
		while (rerollTicksPlayed < 12 && stateTimer >= (float)rerollTicksPlayed * num2)
		{
			if (soundRerollTick != null)
			{
				int num3 = rerollTicksPlayed / 3;
				soundRerollTick.Pitch = num3 switch
				{
					2 => 2f, 
					1 => 1.5f, 
					0 => 1f, 
					_ => 1f, 
				};
				soundRerollTick.Play(upgradeCompartment.position);
			}
			rerollTicksPlayed++;
		}
		if (compartmentAnimationEval >= 0.9f && !finalRollSqueakPlayed)
		{
			finalRollSqueakPlayed = true;
			if (soundFinalRollSqueak != null)
			{
				soundFinalRollSqueak.Play(upgradeCompartment.position);
			}
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && stateTimer >= stateTimerMax)
		{
			StateSet(State.RerollRollEnd);
		}
	}

	private void StateRerollRollEnd()
	{
		if (stateStart)
		{
			stateTimerMax = 0.625f;
			stateTimer = 0f;
			compartmentAnimationEval = 0f;
			if (rerollCompartmentHurtColliders != null)
			{
				rerollCompartmentHurtColliders.SetActive(value: false);
			}
			if (rollingParticles != null)
			{
				rollingParticles.Stop(withChildren: true);
			}
			if (soundRollEnd != null)
			{
				soundRollEnd.Play(upgradeCompartment.position);
			}
			if (soundRerollSettle != null)
			{
				soundRerollSettle.Play(upgradeCompartment.position);
			}
			GameDirector.instance.CameraImpact.ShakeDistance(3f, 3f, 8f, upgradeCompartment.position, 0.1f);
			GameDirector.instance.CameraShake.ShakeDistance(3f, 3f, 8f, upgradeCompartment.position, 0.1f);
			meshRotationSpring.springVelocity += new Vector3(15f, 0f, 0f);
			meshPositionSpring.springVelocity += new Vector3(0f, 1f, 0f);
			rollEndBackwardJoltApplied = false;
			if (maxRerollCount > 0 && rerollCount >= maxRerollCount)
			{
				buildUpActive = true;
				buildUpTimer = 0f;
				if (!SemiFunc.Photosensitivity() && buildUpParticles != null)
				{
					buildUpParticles.Play(withChildren: true);
				}
			}
			stateStart = false;
		}
		if (!rollEndBackwardJoltApplied && stateTimer >= 0.2f)
		{
			rollEndBackwardJoltApplied = true;
			meshRotationSpring.springVelocity += new Vector3(-7.5f, 0f, 0f);
		}
		compartmentAnimationEval += 1f / stateTimerMax * Time.deltaTime;
		compartmentAnimationEval = Mathf.Clamp01(compartmentAnimationEval);
		float num = rollEndShakeCurve.Evaluate(compartmentAnimationEval);
		upgradeCompartment.localRotation = compartmentOriginalRotation * Quaternion.Euler(num * 15f, 0f, 0f);
		if (SemiFunc.IsMasterClientOrSingleplayer() && stateTimer >= stateTimerMax)
		{
			StateSet(State.RerollOpenHatch);
		}
	}

	private void StateRerollOpenHatch()
	{
		float num = 0.4f;
		float num2 = 0.2f;
		float num3 = 0.2f;
		float num4 = 1.2f;
		if (stateStart)
		{
			stateTimerMax = num + num2 + num3 + num4;
			stateTimer = 0f;
			hatchAnimationEval = 1f;
			hatchParticlesPlayedOnOpen = false;
			hatchOpenImpactPlayed = false;
			buttonPopUpSoundPlayed = false;
			buttonPopLightCaptured = false;
			ratchetSoundsPlayed = 0;
			breakSequenceTriggered = false;
			fluorescentFlickerActive = false;
			if (stageFlickerSpeeds == null || stageFlickerSpeeds.Length != buildUpStages.Length)
			{
				stageFlickerSpeeds = new float[buildUpStages.Length];
			}
			for (int i = 0; i < stageFlickerSpeeds.Length; i++)
			{
				stageFlickerSpeeds[i] = (SemiFunc.Photosensitivity() ? 1f : UnityEngine.Random.Range(1f, 1.36f));
			}
			if (hatchParticles != null)
			{
				hatchParticles.Play(withChildren: true);
			}
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				SpawnNewUpgrades();
				cachedUpgrades.Clear();
			}
			if (soundHatchOpen != null)
			{
				soundHatchOpen.Play(hatch.position);
			}
			if (soundRerollEnd != null)
			{
				soundRerollEnd.Play(base.transform.position);
			}
			meshRotationSpring.springVelocity += new Vector3(3.75f, 0f, 0f);
			GameDirector.instance.CameraImpact.ShakeDistance(3f, 3f, 8f, hatch.position, 0.1f);
			GameDirector.instance.CameraShake.ShakeDistance(3f, 3f, 8f, hatch.position, 0.1f);
			stateStart = false;
		}
		float num5 = Mathf.Clamp01(stateTimer / num);
		hatchAnimationEval = 1f - num5;
		float t = hatchAnimationCurve.Evaluate(hatchAnimationEval);
		hatch.localPosition = new Vector3(hatchOriginalPosition.x, Mathf.Lerp(-0.714f, -0.146f, t), hatchOriginalPosition.z);
		hatch.localScale = new Vector3(hatchOriginalScale.x, Mathf.Lerp(0.655f, 1f, t), hatchOriginalScale.z);
		if (hatchAnimationEval <= 0.5f && !hatchParticlesPlayedOnOpen)
		{
			hatchParticlesPlayedOnOpen = true;
			if (hatchParticles != null)
			{
				hatchParticles.Play(withChildren: true);
			}
		}
		if (hatchAnimationEval <= 0.8f && !hatchOpenImpactPlayed)
		{
			hatchOpenImpactPlayed = true;
			if (soundHatchOpenImpact != null)
			{
				soundHatchOpenImpact.Play(hatch.position);
			}
		}
		if (hatchAnimationEval <= 0.7f && hatchClosed != null)
		{
			hatchClosed.SetActive(value: false);
		}
		bool flag = maxRerollCount > 0 && rerollCount >= maxRerollCount;
		if (stateTimer >= num)
		{
			if (flag && !breakSequenceTriggered)
			{
				breakSequenceTriggered = true;
				TriggerButtonBreak();
			}
			if (!buttonPopLightCaptured)
			{
				buttonPopLightCaptured = true;
				if ((bool)buildUpLight)
				{
					buttonPopLightStartIntensity = buildUpLight.intensity;
				}
			}
			if (!flag)
			{
				if (!fluorescentFlickerActive)
				{
					fluorescentFlickerActive = true;
					fluorescentFlickerElapsed = 0f;
					fluorescentFlickerNextTime = 0f;
				}
				if (!buttonPopUpSoundPlayed)
				{
					buttonPopUpSoundPlayed = true;
					if (soundButtonPress != null)
					{
						soundButtonPress.Play(button.position);
					}
				}
				float num6 = Mathf.Clamp01((stateTimer - num) / num2);
				buttonAnimationEval = 1f - num6;
				float num7 = buttonPressAnimationCurve.Evaluate(buttonAnimationEval);
				button.localPosition = new Vector3(buttonOriginalPosition.x, buttonOriginalPosition.y - 0.06f * num7, buttonOriginalPosition.z);
				float num8 = 1.5f;
				float num9 = Mathf.Clamp01((stateTimer - num) / num8);
				float t2 = (SemiFunc.Photosensitivity() ? num9 : flickerFadeLightCurve.Evaluate(num9));
				if ((bool)buildUpLight)
				{
					buildUpLight.intensity = Mathf.Lerp(buttonPopLightStartIntensity, 0f, t2);
				}
				for (int j = 0; j < buildUpStages.Length; j++)
				{
					float num10 = Mathf.Clamp01(num9 * stageFlickerSpeeds[j]);
					float num11 = (SemiFunc.Photosensitivity() ? num10 : flickerFadeLightCurve.Evaluate(num10));
					ApplyStageEmission(buildUpStages[j], 1f - num11);
				}
			}
		}
		float num12 = num + num2 + num3;
		float num13 = num12 - 0.1f;
		float num14 = 0.15f / 4f;
		if (!flag && stateTimer >= num13)
		{
			float num15 = stateTimer - num13;
			while (ratchetSoundsPlayed < 4 && num15 >= (float)ratchetSoundsPlayed * num14)
			{
				if (soundButtonTwistDown != null)
				{
					soundButtonTwistDown.Pitch = 1f + (float)ratchetSoundsPlayed * 0.2f;
					soundButtonTwistDown.Play(button.position);
				}
				ratchetSoundsPlayed++;
			}
		}
		if (!flag && stateTimer >= num12)
		{
			buttonRotationTarget = 0f;
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && stateTimer >= stateTimerMax)
		{
			if (flag)
			{
				SetBroken();
			}
			else
			{
				StateSet(State.Idle);
			}
		}
	}

	private void TriggerButtonBreak()
	{
		skipBrokenIntroFX = true;
		fireActive = true;
		fireLightFadeInTimer = 0f;
		firePerlinOffsetX = UnityEngine.Random.Range(0f, 100f);
		firePerlinOffsetY = UnityEngine.Random.Range(0f, 100f);
		if (buildUpActive)
		{
			buildUpActive = false;
			if (buildUpParticles != null)
			{
				buildUpParticles.Stop(withChildren: true);
			}
			if (soundBuildUpLoop != null)
			{
				soundBuildUpLoop.Stop();
			}
		}
		if (particleButtonBreak != null)
		{
			particleButtonBreak.Play(withChildren: true);
		}
		if (particleFireLoop != null)
		{
			particleFireLoop.Play(withChildren: true);
		}
		if (soundButtonBreak != null)
		{
			soundButtonBreak.Play(button.position);
		}
		if (buttonRenderer != null)
		{
			buttonRenderer.enabled = false;
		}
		if (button != null)
		{
			button.gameObject.SetActive(value: false);
		}
		if (buttonGrabObject != null)
		{
			buttonGrabObject.gameObject.SetActive(value: false);
		}
		if (buttonRubble != null)
		{
			buttonRubble.SetActive(value: true);
		}
		if (fireHurtCollider != null)
		{
			fireHurtCollider.SetActive(value: true);
		}
		if (fireLight != null)
		{
			fireLight.gameObject.SetActive(value: true);
			fireLight.enabled = true;
			fireLight.intensity = 1f;
		}
		BuildUpStage[] array = buildUpStages;
		foreach (BuildUpStage stage in array)
		{
			ApplyStageEmission(stage, 0f);
		}
		if ((bool)buildUpLight)
		{
			buildUpLight.intensity = 0f;
			buildUpLight.gameObject.SetActive(value: false);
		}
		meshRotationSpring.springVelocity += new Vector3(-7.5f, 0f, 0f);
		meshPositionSpring.springVelocity += new Vector3(0f, 0.5f, 0f);
		GameDirector.instance.CameraImpact.ShakeDistance(4f, 4f, 10f, button.position, 0.2f);
		GameDirector.instance.CameraShake.ShakeDistance(4f, 4f, 10f, button.position, 0.2f);
	}

	private void UpdateFire()
	{
		if (!fireActive)
		{
			return;
		}
		if (soundLilButtonFire != null)
		{
			soundLilButtonFire.PlayLoop(playing: true, 3f, 3f);
		}
		if (fireLight != null)
		{
			if (fireLightFadeInTimer < 0.35f)
			{
				fireLightFadeInTimer += Time.deltaTime;
			}
			float num = Mathf.Clamp01(fireLightFadeInTimer / 0.35f);
			float t = Mathf.PerlinNoise(Time.time * 9f + firePerlinOffsetX, firePerlinOffsetY);
			float num2 = Mathf.Lerp(1f, 1.6f, t);
			fireLight.intensity = num2 * num;
		}
	}

	private void StateBroken()
	{
		if (!stateStart)
		{
			return;
		}
		if (buttonRenderer != null && buttonDenyMaterial != null)
		{
			buttonRenderer.material = buttonDenyMaterial;
		}
		if (!skipBrokenIntroFX)
		{
			if (soundButtonDeny != null)
			{
				soundButtonDeny.Play(button.position);
			}
			GameDirector.instance.CameraImpact.ShakeDistance(3f, 3f, 8f, button.position, 0.2f);
			GameDirector.instance.CameraShake.ShakeDistance(3f, 3f, 8f, button.position, 0.2f);
		}
		skipBrokenIntroFX = false;
		stateStart = false;
	}

	private Dictionary<string, int> GetCurrentlyDisplayedUpgradeCounts(List<int> excludeItems = null)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		ItemUpgrade[] array = UnityEngine.Object.FindObjectsByType<ItemUpgrade>(FindObjectsSortMode.None);
		foreach (ItemUpgrade itemUpgrade in array)
		{
			ItemAttributes component = itemUpgrade.GetComponent<ItemAttributes>();
			if (component != null && component.item != null && (excludeItems == null || !excludeItems.Contains(itemUpgrade.gameObject.GetInstanceID())))
			{
				string key = component.item.name;
				dictionary.TryAdd(key, 0);
				dictionary[key]++;
			}
		}
		return dictionary;
	}

	private bool AnyUpgradesInside()
	{
		Vector3 position = upgradeInsideBoxCheck.position;
		Vector3 halfExtents = upgradeInsideBoxCheck.localScale / 2f;
		Collider[] array = Physics.OverlapBox(position, halfExtents, upgradeInsideBoxCheck.rotation);
		foreach (Collider collider in array)
		{
			ItemUpgrade itemUpgrade = collider.GetComponent<ItemUpgrade>();
			if (itemUpgrade == null)
			{
				itemUpgrade = collider.GetComponentInParent<ItemUpgrade>();
			}
			if ((bool)itemUpgrade)
			{
				ItemAttributes component = itemUpgrade.GetComponent<ItemAttributes>();
				if ((bool)component && (bool)component.item)
				{
					return true;
				}
			}
		}
		return false;
	}

	private void CacheAndDestroyUpgrades()
	{
		cachedUpgrades.Clear();
		Vector3 position = upgradeInsideBoxCheck.position;
		Vector3 halfExtents = upgradeInsideBoxCheck.localScale / 2f;
		Collider[] array = Physics.OverlapBox(position, halfExtents, upgradeInsideBoxCheck.rotation);
		foreach (Collider collider in array)
		{
			ItemUpgrade itemUpgrade = collider.GetComponent<ItemUpgrade>();
			if (itemUpgrade == null)
			{
				itemUpgrade = collider.GetComponentInParent<ItemUpgrade>();
			}
			if (!(itemUpgrade != null))
			{
				continue;
			}
			ItemAttributes component = itemUpgrade.GetComponent<ItemAttributes>();
			if (!(component != null) || !(component.item != null))
			{
				continue;
			}
			cachedUpgrades.Add(new CachedUpgrade
			{
				itemData = component.item,
				position = itemUpgrade.transform.position,
				rotation = itemUpgrade.transform.rotation,
				instanceID = itemUpgrade.gameObject.GetInstanceID()
			});
			PhotonView component2 = itemUpgrade.GetComponent<PhotonView>();
			if (component2 != null)
			{
				if (SemiFunc.IsMultiplayer())
				{
					PhotonNetwork.Destroy(component2.gameObject);
				}
				else
				{
					UnityEngine.Object.Destroy(component2.gameObject);
				}
			}
		}
	}

	private void SpawnNewUpgrades()
	{
		List<int> list = new List<int>();
		foreach (CachedUpgrade cachedUpgrade in cachedUpgrades)
		{
			list.Add(cachedUpgrade.instanceID);
		}
		Dictionary<string, int> currentlyDisplayedUpgradeCounts = GetCurrentlyDisplayedUpgradeCounts(list);
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		foreach (CachedUpgrade cachedUpgrade2 in cachedUpgrades)
		{
			Item weightedUpgradeExcluding = GetWeightedUpgradeExcluding(cachedUpgrade2.itemData, currentlyDisplayedUpgradeCounts, dictionary);
			if (!(weightedUpgradeExcluding != null))
			{
				continue;
			}
			string key = weightedUpgradeExcluding.name;
			dictionary.TryAdd(key, 0);
			dictionary[key]++;
			if (ShopManager.instance != null && ShopManager.instance.itemRotateHelper != null)
			{
				ShopManager.instance.itemRotateHelper.transform.parent = base.transform;
				ShopManager.instance.itemRotateHelper.transform.position = cachedUpgrade2.position;
				ShopManager.instance.itemRotateHelper.transform.localRotation = weightedUpgradeExcluding.spawnRotationOffset;
				Quaternion rotation = ShopManager.instance.itemRotateHelper.transform.rotation;
				ShopManager.instance.itemRotateHelper.transform.parent = ShopManager.instance.transform;
				if (SemiFunc.IsMultiplayer())
				{
					PhotonNetwork.InstantiateRoomObject(weightedUpgradeExcluding.prefab.ResourcePath, cachedUpgrade2.position, rotation, 0);
				}
				else
				{
					UnityEngine.Object.Instantiate(weightedUpgradeExcluding.prefab.Prefab, cachedUpgrade2.position, rotation);
				}
			}
			else if (SemiFunc.IsMultiplayer())
			{
				PhotonNetwork.InstantiateRoomObject(weightedUpgradeExcluding.prefab.ResourcePath, cachedUpgrade2.position, cachedUpgrade2.rotation, 0);
			}
			else
			{
				UnityEngine.Object.Instantiate(weightedUpgradeExcluding.prefab.Prefab, cachedUpgrade2.position, cachedUpgrade2.rotation);
			}
		}
	}

	private Item GetWeightedUpgradeExcluding(Item excludeItem, Dictionary<string, int> displayedCounts, Dictionary<string, int> selectedDuringReroll, bool secondAttempt = false)
	{
		List<Item> list = new List<Item>();
		int num = SemiFunc.StatGetRunCurrency();
		IEnumerable<Item> enumerable = StatsManager.instance.itemDictionary.Values;
		if ((bool)GameManager.instance && GameManager.instance.IsWIPActive(DebugCommandHandler.WIPTypes.Item))
		{
			List<Item> list2 = enumerable.Where((Item x) => x.status == Item.Status.Finalized).ToList();
			if (list2.Count > 0)
			{
				enumerable = list2;
			}
		}
		foreach (Item item in enumerable)
		{
			if (item.itemType != SemiFunc.itemType.item_upgrade || (!secondAttempt && item == excludeItem))
			{
				continue;
			}
			string text = item.name;
			int num2 = SemiFunc.StatGetItemsPurchased(item.name);
			int num3 = (displayedCounts.ContainsKey(text) ? displayedCounts[text] : 0);
			int num4 = (selectedDuringReroll.ContainsKey(text) ? selectedDuringReroll[text] : 0);
			int num5 = num2 + num3 + num4;
			if ((item.maxAmountInShop <= 0 || num5 < item.maxAmountInShop) && (!item.maxPurchase || StatsManager.instance.GetItemsUpgradesPurchasedTotal(text) < item.maxPurchaseAmount) && (item.minPlayerCount <= 1 || GameDirector.instance.PlayerList.Count >= item.minPlayerCount))
			{
				float num6 = ShopManager.instance.UpgradeValueGet(item.value.valueMax / 1000f * ShopManager.instance.itemValueMultiplier, item);
				float num7 = Mathf.Max(1f, num6);
				if (secondAttempt || num7 <= (float)num || UnityEngine.Random.Range(0, 4) == 0)
				{
					list.Add(item);
				}
			}
		}
		if (list.Count == 0)
		{
			if (!secondAttempt)
			{
				return GetWeightedUpgradeExcluding(excludeItem, displayedCounts, selectedDuringReroll, secondAttempt: true);
			}
			return null;
		}
		if (secondAttempt && list.Count > 1 && list.Contains(excludeItem))
		{
			list.Remove(excludeItem);
		}
		return list[UnityEngine.Random.Range(0, list.Count)];
	}
}
