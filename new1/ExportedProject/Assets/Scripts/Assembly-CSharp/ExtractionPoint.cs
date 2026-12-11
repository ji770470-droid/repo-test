using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using TMPro;
using UnityEngine;

public class ExtractionPoint : MonoBehaviour
{
	public enum State
	{
		None = 0,
		Idle = 1,
		Active = 2,
		Success = 3,
		Warning = 4,
		Cancel = 5,
		Extracting = 6,
		Complete = 7,
		Surplus = 8,
		TaxReturn = 9
	}

	internal enum HalloweenState
	{
		None = 0,
		GoBackToNormal = 1,
		Moon = 2,
		MoonApproved = 3,
		MoonDisapproved = 4
	}

	public enum FocusTextType
	{
		None = 0,
		FillValuables = 1,
		AvoidGrenades = 2,
		FindNext = 3,
		BackToTruck = 4
	}

	public GameObject extractionArea;

	public Sound soundButton;

	public Sound soundActivate1;

	public Sound soundActivate2;

	public Sound soundActivate3;

	public Sound soundAlarm;

	public Sound soundAlarmGlobal;

	public Sound soundAlarmFinal;

	public Sound soundCancel;

	public Sound soundEmojiGlitch;

	public Sound soundGreenLights;

	public Sound soundLightsOn;

	public Sound soundHaulIncrease;

	public Sound soundHaulDecrease;

	public Sound soundWarningLightsLoop;

	public Sound soundSuccess;

	public Sound soundSuckEnd;

	public Sound soundSuckLoop;

	public Sound soundTubeBuildup;

	public Sound soundTubeSlam;

	public Sound soundTubeSlamGlobal;

	public Sound soundTubeRaise;

	public Sound soundTubeRaiseGlobal;

	public Sound soundTubeRetract;

	public Sound soundTubeHitCeiling;

	public Sound soundTubeHitCeilingGlobal;

	public Sound jingleLocal;

	public Sound jingleGlobal;

	public Sound surplusStateStart;

	public Sound surplusStateIncreaseLoop;

	public Sound surplusStateDoneLevel1;

	public Sound surplusStateDoneLevel2;

	public Sound surplusStateDoneLevel3;

	public Sound surplusStateDoneLevel4;

	public Sound surplusDeductionStart;

	public Sound surplusDeductionLoop;

	public Sound surplusDeductionEnd;

	public Sound completeJingleLocal;

	public Sound completeJingleGlobal;

	public Sound soundPing;

	public Transform soundPingTransform;

	public Sound surplusLightOutroSound;

	public Transform safetySpawn;

	public Transform haulBar;

	private float haulBarTargetScale;

	private bool stateStart = true;

	public TextMeshPro emojiScreen;

	public TextMeshPro haulGoalScreen;

	public TextMeshPro tubeScreenText;

	public Light tubeScreenLight;

	public Light spotlight1;

	public Light spotlight2;

	public Light emojiLight;

	public float tubeScreenLightDimmedIntensity;

	private float tubeScreenLightBaseIntensity;

	private bool refreshLocalizations;

	internal FocusTextType focusTextType;

	public LocalizedAsset localizedExtractionCompleted;

	public LocalizedAsset localizedExtractionExtracting;

	public LocalizedAsset localizedExtractionLocked;

	public LocalizedAsset localizedExtractionReady;

	public LocalizedAsset localizedExtractionActive;

	public LocalizedAsset localizedExtractionTaxReturn;

	public LocalizedAsset localizedBigMessageExtractionActivated;

	public LocalizedAsset localizedBigMessageExtractionCompleted;

	public LocalizedAsset localizedFocusFillValuables;

	public LocalizedAsset localizedFocusAvoidGrenades;

	public LocalizedAsset localizedFocusFindNext;

	public LocalizedAsset localizedFocusBackToTruck;

	private string cachedLocalizedExtractionCompleted;

	private string cachedLocalizedExtractionExtracting;

	private string cachedLocalizedExtractionLocked;

	private string cachedLocalizedExtractionReady;

	private string cachedLocalizedExtractionActive;

	private string cachedLocalizedExtractionTaxReturn;

	private string cachedLocalizedBigMessageExtractionActivated;

	private string cachedLocalizedBigMessageExtractionCompleted;

	private string cachedLocalizedFocusFillValuables;

	private string cachedLocalizedFocusAvoidGrenades;

	private string cachedLocalizedFocusFindNext;

	private string cachedLocalizedFocusBackToTruck;

	private float tubeScreenChangeTimer;

	private string tubeScreenTextString = "";

	private Color tubeScreenTextColor = Color.white;

	public GameObject grossUp;

	[Space]
	public Light buttonLight;

	public MeshRenderer button;

	public Material buttonOff;

	public StaticGrabObject buttonGrabObject;

	public Material buttonDenyMaterial;

	private bool buttonActive;

	private float buttonDenyCooldown;

	public Transform buttonDenyTransform;

	public AnimationCurve buttonDenyCurve;

	private bool buttonDenyActive;

	private float buttonDenyLerp;

	[Space]
	public Material spotlightOff;

	public Material spotlightOn;

	public Transform extractionTube;

	public Transform spotlightHead1;

	public Transform spotlightHead2;

	private Color spotLightColor;

	private float stateTimer;

	private bool stateEnd;

	public AnimationCurve tubeSlamDown;

	public AnimationCurve buttonPressAnimationCurve;

	private float tubeSlamDownEval;

	private Vector3 tubeStartPosition;

	private bool thirtyFPSUpdate;

	private float thirtyFPSUpdateTimer;

	public Transform platform;

	public Transform ramp;

	private Vector3 rampStartPosition;

	[Space]
	public GameObject hurtColliders;

	public GameObject hurtColliderMain;

	private float hurtColliderMainTimer;

	[Space]
	public GameObject tubeHitParticles;

	private bool tubeHit;

	public ParticleSystem suckParticles;

	public ParticleSystem upParticles;

	public ParticleSystem ceilingParticles;

	internal PhotonView photonView;

	public GameObject roomVolume;

	public GameObject emojiScreenGlitch;

	private int amountOfValuables;

	private float suckUpVariableTimer;

	private float suckUpTimeLeft;

	private float haulUpdateEffectTimer;

	private int haulPrevious;

	private int haulCurrent;

	private bool deductedFromHaul;

	private Color originalHaulColor;

	private bool resetHaulText;

	private bool towerEvaluationScreenActive;

	private bool towerEvaluationScreenApproved;

	private bool towerEvaluationScreenDisapproved;

	private bool towerEvaluationScreenDisabled;

	internal HalloweenState halloweenState;

	private Transform[] halloweenMovingParts;

	private Vector3[] halloweenHomePositions;

	private Quaternion[] halloweenHomeRotations;

	private SpringVector3[] halloweenPositionSprings;

	private SpringQuaternion[] halloweenRotationSprings;

	private Light halloweenMoonLight;

	private bool halloweenMoonLightingActive;

	private float halloweenMoonLightOutroTimer;

	private readonly Color[] halloweenMoonPreviousColors = new Color[2];

	private readonly float[] halloweenMoonPreviousIntensities = new float[2];

	private readonly bool[] halloweenMoonPreviousEnabled = new bool[2];

	private Light[] halloweenLights;

	private Color[] halloweenLightColors;

	private float[] halloweenLightIntensities;

	private float[] halloweenLightRanges;

	private bool[] halloweenLightEnabled;

	private bool halloweenResetActive;

	private float halloweenResetTimer;

	private bool halloweenPartsResetActive;

	private float towerEvaluationScreenTimer;

	private string towerEvaluationGlitchText;

	private bool settingState;

	private float spotlight1Delay;

	private float spotlight2Delay;

	private float emojiDelay;

	private float successDelay;

	[Space]
	public GameObject valuableExtractingPrefab;

	public float extractUpwardSpeed = 2f;

	public float extractRotationSpeed = 90f;

	public float extractMaxDistance = 10f;

	[Space]
	public Transform surplusSpawnTransform;

	public Light surplusLight;

	public AnimationCurve surplusLightOutro;

	private bool surplusLightActive;

	private float surplusLightIntensity;

	private float surplusLightRange;

	private float surplusLightTimer = 5f;

	private float surplusLightLerp;

	private int haulSurplus;

	private int haulSurplusAnimated;

	private bool haulSurplusAnimatedDone;

	private int surplusLevel;

	private bool surplusIntroText;

	[HideInInspector]
	public int haulGoal;

	private bool cancelExtraction;

	private Vector3 tubeCancelPosition;

	private bool cancelTube;

	private Quaternion spotlight1StartRotation;

	private Quaternion spotlight2StartRotation;

	private Quaternion spotlight1CancelRotation;

	private Quaternion spotlight2CancelRotation;

	private bool cancelSpotlights;

	private float cancelSpotlightEval;

	private float spotlightIntensity;

	private float spotLightRange;

	private float emojiLightIntensity;

	private Color originalEmojiLightColor;

	private float emojiScreenGlitchTimer;

	private string prevEmoji;

	private string currentEmoji;

	private float buttonDelay;

	private float buttonPressEval;

	private bool buttonPressed;

	private Vector3 buttonOriginalPosition;

	private bool tubeHitCeiling;

	private bool haulGoalFetched;

	[HideInInspector]
	public bool isLocked;

	private float suckInRampEval;

	private Material buttonOriginalMaterial;

	private bool isShop;

	private bool taxReturn;

	private bool inStartRoom;

	[Space]
	public Transform shopStation;

	public Transform shopButton;

	private float shopButtonAnimationEval;

	private bool shopButtonAnimation;

	private Vector3 shopButtonOriginalPosition;

	private float initialStateTime;

	private float textBlinkTime;

	private Color textBlinkColor = Color.white;

	private Color textBlinkColorOriginal = Color.white;

	private int extractionHaul;

	private State stateSetTo;

	private float soundPingTimer;

	[Space]
	public DirtFinderMapFloor[] mapActive;

	public DirtFinderMapFloor[] mapUsed;

	public DirtFinderMapFloor[] mapInactive;

	internal State currentState = State.Idle;

	private bool isThief;

	public PrefabRef grenadeRef;

	private bool isCompletedRightAway;

	private bool extractionSurplusCompleted;

	private ExtractionHalloweenTower halloweenTower;

	private void Start()
	{
		if (SemiFunc.GameEventIsHalloween())
		{
			halloweenTower = GetComponent<ExtractionHalloweenTower>();
		}
		tubeScreenLightBaseIntensity = tubeScreenLight.intensity;
		shopButtonOriginalPosition = shopButton.localPosition;
		buttonOriginalMaterial = button.material;
		spotlight1.enabled = false;
		spotlight2.enabled = false;
		emojiLight.enabled = false;
		emojiScreen.enabled = false;
		haulGoalScreen.enabled = false;
		spotLightColor = spotlight1.color;
		tubeStartPosition = extractionTube.localPosition;
		rampStartPosition = ramp.localPosition;
		photonView = GetComponent<PhotonView>();
		originalHaulColor = haulGoalScreen.color;
		StateSet(State.Idle);
		extractionTube.localPosition = new Vector3(tubeStartPosition.x, 0f, tubeStartPosition.z);
		spotlight1StartRotation = spotlightHead1.rotation;
		spotlight2StartRotation = spotlightHead2.rotation;
		spotlightIntensity = spotlight1.intensity;
		spotLightRange = spotlight1.range;
		emojiLightIntensity = emojiLight.intensity;
		originalEmojiLightColor = emojiLight.color;
		prevEmoji = "Jannek farts on the moon!";
		buttonOriginalPosition = button.transform.localPosition;
		RoundDirector.instance.extractionPoints++;
		RoundDirector.instance.extractionPointList.Add(base.gameObject);
		surplusLightIntensity = surplusLight.intensity;
		surplusLightRange = surplusLight.range;
		surplusLight.intensity = 0f;
		surplusLight.range = 0f;
		if ((bool)GetComponentInParent<StartRoom>())
		{
			inStartRoom = true;
		}
		platform.gameObject.SetActive(value: false);
		StartCoroutine(MapHideOnStart());
		ShopSetup();
	}

	private void ShopSetup()
	{
		isShop = SemiFunc.RunIsShop();
		if (!isShop)
		{
			PhotonView[] componentsInChildren = shopStation.GetComponentsInChildren<PhotonView>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				PhotonNetwork.LocalCleanPhotonView(componentsInChildren[i]);
			}
			Object.Destroy(shopStation.gameObject);
		}
		else
		{
			ShopManager.instance.isThief = false;
			ShopManager.instance.extractionPoint = base.transform;
			RoundDirector.instance.extractionPointSurplus = 0;
		}
	}

	public void RefreshLocalizations()
	{
		refreshLocalizations = true;
		haulUpdateEffectTimer = 0.3f;
		cachedLocalizedExtractionCompleted = localizedExtractionCompleted?.GetLocalizedString() ?? "COMPLETED";
		cachedLocalizedExtractionExtracting = localizedExtractionExtracting?.GetLocalizedString() ?? "EXTRACTING";
		cachedLocalizedExtractionLocked = localizedExtractionLocked?.GetLocalizedString() ?? "LOCKED";
		cachedLocalizedExtractionReady = localizedExtractionReady?.GetLocalizedString() ?? "READY";
		cachedLocalizedExtractionActive = localizedExtractionActive?.GetLocalizedString() ?? "ACTIVE";
		cachedLocalizedExtractionTaxReturn = localizedExtractionTaxReturn?.GetLocalizedString() ?? "TAX RETURN";
		cachedLocalizedBigMessageExtractionActivated = localizedBigMessageExtractionActivated?.GetLocalizedString() ?? "EXTRACTION ACTIVATED";
		cachedLocalizedBigMessageExtractionCompleted = localizedBigMessageExtractionCompleted?.GetLocalizedString() ?? "EXTRACTION COMPLETED";
		cachedLocalizedFocusFillValuables = localizedFocusFillValuables?.GetLocalizedString() ?? "Fill the extraction point with valuables";
		cachedLocalizedFocusAvoidGrenades = localizedFocusAvoidGrenades?.GetLocalizedString() ?? "Avoid the grenades!";
		cachedLocalizedFocusFindNext = localizedFocusFindNext?.GetLocalizedString() ?? "Find the next extraction point";
		cachedLocalizedFocusBackToTruck = localizedFocusBackToTruck?.GetLocalizedString() ?? "Get back to the truck!";
		RefreshFocusTextLocalizations();
	}

	private void SetFocusTextType(FocusTextType _type)
	{
		focusTextType = _type;
		foreach (GameObject extractionPoint in RoundDirector.instance.extractionPointList)
		{
			if (!(extractionPoint == base.gameObject))
			{
				extractionPoint.GetComponent<ExtractionPoint>().focusTextType = FocusTextType.None;
			}
		}
		RefreshFocusTextLocalizations();
	}

	private void RefreshFocusTextLocalizations()
	{
		switch (focusTextType)
		{
		case FocusTextType.FillValuables:
			SemiFunc.UIFocusText(cachedLocalizedFocusFillValuables, Color.white, AssetManager.instance.colorYellow);
			break;
		case FocusTextType.AvoidGrenades:
			SemiFunc.UIFocusText(cachedLocalizedFocusAvoidGrenades, Color.red, Color.red);
			break;
		case FocusTextType.FindNext:
			SemiFunc.UIFocusText(cachedLocalizedFocusFindNext, Color.white, AssetManager.instance.colorYellow);
			break;
		case FocusTextType.BackToTruck:
			SemiFunc.UIFocusText(cachedLocalizedFocusBackToTruck, Color.white, AssetManager.instance.colorYellow);
			break;
		}
	}

	private IEnumerator MapHideOnStart()
	{
		while (!LevelGenerator.Instance.Generated)
		{
			yield return new WaitForSeconds(0.1f);
		}
		yield return new WaitForSeconds(1f);
		DirtFinderMapFloor[] array = mapActive;
		foreach (DirtFinderMapFloor dirtFinderMapFloor in array)
		{
			if ((bool)dirtFinderMapFloor.MapObject)
			{
				dirtFinderMapFloor.MapObject.Hide();
			}
		}
		array = mapUsed;
		foreach (DirtFinderMapFloor dirtFinderMapFloor2 in array)
		{
			if ((bool)dirtFinderMapFloor2.MapObject)
			{
				dirtFinderMapFloor2.MapObject.Hide();
			}
		}
	}

	public void ActivateTheFirstExtractionPointAutomaticallyWhenAPlayerLeaveTruck()
	{
		OnClick();
	}

	public void UpdateLock(bool locked)
	{
		if (isLocked != locked)
		{
			isLocked = locked;
			refreshLocalizations = true;
		}
	}

	public void OnClick()
	{
		if (isLocked || !StateIs(State.Idle))
		{
			return;
		}
		if (SemiFunc.IsMultiplayer())
		{
			if (SemiFunc.IsNotMasterClient())
			{
				RoundDirector.instance.RequestExtractionPointActivation(photonView.ViewID);
			}
			if (SemiFunc.IsMasterClient())
			{
				RoundDirector.instance.ExtractionPointActivate(photonView.ViewID);
			}
		}
		else
		{
			ButtonPress();
			RoundDirector.instance.extractionPointActive = true;
			RoundDirector.instance.extractionPointCurrent = this;
			RoundDirector.instance.ExtractionPointsLock(base.gameObject);
		}
	}

	public void ButtonPress()
	{
		if (StateIs(State.Idle))
		{
			StateSet(State.Active);
		}
	}

	private void SetLightsEmissionColor(Color color)
	{
		Material[] materials = spotlightHead1.GetComponentInChildren<MeshRenderer>().materials;
		for (int i = 0; i < materials.Length; i++)
		{
			materials[i].SetColor("_EmissionColor", color);
		}
		materials = spotlightHead2.GetComponentInChildren<MeshRenderer>().materials;
		for (int i = 0; i < materials.Length; i++)
		{
			materials[i].SetColor("_EmissionColor", color);
		}
	}

	private void TextBlink(Color textColorOriginal, Color textColor, float time)
	{
		textBlinkTime = time;
		textBlinkColor = textColor;
		textBlinkColorOriginal = textColorOriginal;
	}

	private void TextBlinkLogic()
	{
		if (textBlinkTime > 0f)
		{
			textBlinkTime -= Time.deltaTime;
			if (textBlinkTime <= 0f)
			{
				haulGoalScreen.color = textBlinkColorOriginal;
			}
			else
			{
				haulGoalScreen.color = textBlinkColor;
			}
		}
	}

	private bool ShopHasItems()
	{
		if (!ShopManager.instance)
		{
			return false;
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			return ShopManager.instance.shoppingList.Count > 0;
		}
		return ShopManager.instance.shoppingListItemNames.Count > 0;
	}

	public void OnShopClick()
	{
		if (StateIs(State.Active) && !(tubeSlamDownEval < 1f))
		{
			if (haulGoal >= haulCurrent && ShopHasItems())
			{
				StateSet(State.Success);
			}
			else
			{
				StateSet(State.Cancel);
			}
		}
	}

	private void ShopButtonAnimation()
	{
		if (shopButtonAnimation)
		{
			shopButtonAnimationEval += Time.deltaTime * 2f;
			shopButtonAnimationEval = Mathf.Clamp01(shopButtonAnimationEval);
			float num = buttonPressAnimationCurve.Evaluate(shopButtonAnimationEval);
			Color color = new Color(1f, 0.5f, 0f, 1f);
			shopButton.GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", Color.Lerp(color, Color.white, num));
			num = Mathf.Clamp(num, 0.5f, 1f);
			shopButton.localScale = new Vector3(1f, num, 1f);
			if (shopButtonAnimationEval >= 1f)
			{
				shopButtonAnimation = false;
				shopButtonAnimationEval = 0f;
			}
		}
	}

	public void HitCeiling()
	{
		ceilingParticles.Play();
		soundTubeHitCeiling.Play(extractionTube.position);
		soundTubeHitCeilingGlobal.Play(extractionTube.position);
		GameDirector.instance.CameraImpact.ShakeDistance(5f, 3f, 8f, extractionTube.position, 0.1f);
		GameDirector.instance.CameraShake.ShakeDistance(5f, 3f, 8f, extractionTube.position, 0.1f);
	}

	private void EmojiScreenGlitch(Color color)
	{
		if (emojiScreenGlitchTimer <= 0f)
		{
			soundEmojiGlitch.Play(emojiScreen.transform.position);
		}
		emojiScreenGlitchTimer = 0.2f;
		emojiScreenGlitch.SetActive(value: true);
		emojiScreen.enabled = false;
		emojiScreenGlitch.GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", color);
	}

	private void HaulGoalSet(int value)
	{
		if (SemiFunc.IsMultiplayer())
		{
			if (SemiFunc.IsMasterClient())
			{
				photonView.RPC("HaulGoalSetRPC", RpcTarget.All, value);
			}
		}
		else
		{
			HaulGoalSetRPC(value);
		}
	}

	[PunRPC]
	public void HaulGoalSetRPC(int value, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			haulGoal = value;
			RoundDirector.instance.extractionHaulGoal = value;
			haulGoalFetched = true;
		}
	}

	private void ResetLights()
	{
		spotlight1.range = spotLightRange;
		spotlight2.range = spotLightRange;
		spotlight1.intensity = spotlightIntensity;
		spotlight2.intensity = spotlightIntensity;
		emojiLight.intensity = emojiLightIntensity;
	}

	private void EmojiScreenGlitchLogic()
	{
		if (emojiDelay > 0f)
		{
			return;
		}
		currentEmoji = emojiScreen.text;
		if (prevEmoji != currentEmoji)
		{
			prevEmoji = currentEmoji;
			EmojiScreenGlitch(Color.yellow);
		}
		if (!(emojiScreenGlitchTimer <= 0f))
		{
			Vector2 textureOffset = emojiScreenGlitch.GetComponent<MeshRenderer>().material.GetTextureOffset("_MainTex");
			textureOffset.y += Time.deltaTime * 15f;
			emojiScreenGlitch.GetComponent<MeshRenderer>().material.SetTextureOffset("_MainTex", textureOffset);
			emojiScreenGlitchTimer -= Time.deltaTime;
			if (thirtyFPSUpdate)
			{
				float num = Random.Range(0.1f, 1f);
				emojiScreenGlitch.GetComponent<MeshRenderer>().material.SetTextureScale("_MainTex", new Vector2(num, num));
			}
			if (emojiScreenGlitchTimer <= 0f)
			{
				emojiScreenGlitch.SetActive(value: false);
				emojiScreen.enabled = true;
			}
		}
	}

	private void HaulInternalStatsUpdate()
	{
		haulPrevious = haulCurrent;
		haulCurrent = RoundDirector.instance.currentHaul + RoundDirector.instance.extractionPointSurplus;
		if (isShop)
		{
			haulCurrent = SemiFunc.ShopGetTotalCost() * 1000;
			haulGoal = SemiFunc.StatGetRunCurrency() * 1000;
		}
	}

	private void HaulChecker()
	{
		HaulInternalStatsUpdate();
		if (haulPrevious != haulCurrent)
		{
			haulUpdateEffectTimer = 0.3f;
			if (haulCurrent > haulPrevious)
			{
				deductedFromHaul = false;
				soundHaulIncrease.Play(emojiScreen.transform.position);
			}
			else
			{
				deductedFromHaul = true;
				soundHaulDecrease.Play(emojiScreen.transform.position);
			}
			haulPrevious = haulCurrent;
		}
		if (haulUpdateEffectTimer > 0f)
		{
			haulUpdateEffectTimer -= Time.deltaTime;
			haulUpdateEffectTimer = Mathf.Max(0f, haulUpdateEffectTimer);
			Color color = Color.white;
			if (deductedFromHaul)
			{
				color = Color.red;
			}
			if (isShop)
			{
				color = Color.red;
				if (deductedFromHaul)
				{
					color = Color.white;
				}
			}
			haulGoalScreen.color = color;
			if (thirtyFPSUpdate)
			{
				haulGoalScreen.text = GlitchyText();
			}
			resetHaulText = false;
		}
		else if (!resetHaulText)
		{
			haulGoalScreen.color = originalHaulColor;
			SetHaulText();
			resetHaulText = true;
		}
		if (isShop)
		{
			return;
		}
		if (SemiFunc.GameEventIsHalloween() && (bool)halloweenTower && halloweenTower.ExtractionWait())
		{
			successDelay = 1.5f;
		}
		else if (haulGoal - haulCurrent <= 0 && haulGoalFetched)
		{
			successDelay -= Time.deltaTime;
			if (successDelay <= 0f)
			{
				StateSet(State.Success);
			}
		}
		else
		{
			successDelay = 1.5f;
		}
	}

	internal bool HalloweenAvailable()
	{
		if (!towerEvaluationScreenDisabled && base.gameObject.activeInHierarchy && SemiFunc.GameEventIsHalloween() && SemiFunc.RunIsLevel() && !isShop && (StateIs(State.Active) || StateIs(State.Success) || StateIs(State.Surplus) || StateIs(State.Warning)))
		{
			return !isCompletedRightAway;
		}
		return false;
	}

	internal bool HalloweenReady()
	{
		if (HalloweenAvailable() && StateIs(State.Active) && halloweenMovingParts != null && !stateStart && !settingState && stateSetTo == State.None && buttonDelay <= 0f && emojiDelay <= 0f && spotlight1Delay <= 0f && spotlight2Delay <= 0f && tubeSlamDownEval >= 1f && (!buttonPressed || buttonPressEval >= 1f) && buttonDenyCooldown <= 0f)
		{
			return !buttonDenyActive;
		}
		return false;
	}

	internal int HalloweenRewardCredit()
	{
		if (!SemiFunc.GameEventIsHalloween() || !SemiFunc.RunIsLevel() || isShop || !halloweenTower || StateIs(State.Complete))
		{
			return 0;
		}
		return halloweenTower.recoveredBonus;
	}

	private bool HalloweenScanInterrupt()
	{
		if (!SemiFunc.GameEventIsHalloween() || !halloweenTower || !halloweenTower.ExtractionWait())
		{
			return false;
		}
		StateSet(State.Active);
		return true;
	}

	private bool HalloweenInterruptible(State _state)
	{
		if (SemiFunc.GameEventIsHalloween() && SemiFunc.RunIsLevel() && !isShop)
		{
			if (_state != State.Success && _state != State.Surplus)
			{
				return _state == State.Warning;
			}
			return true;
		}
		return false;
	}

	private void HalloweenInterruptReset()
	{
		if (SemiFunc.GameEventIsHalloween() && !isShop && halloweenMovingParts != null)
		{
			haulGoalScreen.isRightToLeftText = false;
			textBlinkTime = 0f;
			SetLightsEmissionColor(spotLightColor);
			HalloweenPartsResetStart();
		}
	}

	private void HalloweenPartsResetStart()
	{
		if (halloweenMovingParts != null && !halloweenPartsResetActive)
		{
			halloweenPartsResetActive = true;
			for (int i = 0; i < halloweenMovingParts.Length; i++)
			{
				Transform transform = halloweenMovingParts[i];
				SpringVector3 obj = halloweenPositionSprings[i];
				obj.lastPosition = transform.localPosition;
				obj.springVelocity = Vector3.zero;
				SpringQuaternion obj2 = halloweenRotationSprings[i];
				obj2.lastRotation = transform.localRotation;
				obj2.springVelocity = Vector3.zero;
				obj2.setup = true;
			}
		}
	}

	private void HalloweenPartsResetTick()
	{
		if (!halloweenPartsResetActive)
		{
			return;
		}
		if (!StateIs(State.Active) || stateStart)
		{
			HalloweenPartsResetFinish();
			return;
		}
		bool flag = buttonDenyActive || buttonDenyCooldown > 0f;
		bool flag2 = true;
		for (int i = 0; i < halloweenMovingParts.Length; i++)
		{
			if (!flag || i < 4)
			{
				Transform obj = halloweenMovingParts[i];
				SpringVector3 springVector = halloweenPositionSprings[i];
				SpringQuaternion springQuaternion = halloweenRotationSprings[i];
				obj.localPosition = SemiFunc.SpringVector3Get(springVector, halloweenHomePositions[i]);
				obj.localRotation = SemiFunc.SpringQuaternionGet(springQuaternion, halloweenHomeRotations[i]);
				float num = Vector3.Distance(obj.localPosition, halloweenHomePositions[i]);
				float num2 = Quaternion.Angle(obj.localRotation, halloweenHomeRotations[i]);
				if (num > 0.0005f || num2 > 0.05f || springVector.springVelocity.sqrMagnitude > 0.0001f || springQuaternion.springVelocity.sqrMagnitude > 0.0001f)
				{
					flag2 = false;
				}
			}
		}
		if (flag2)
		{
			HalloweenPartsResetFinish();
		}
	}

	private void HalloweenPartsResetFinish()
	{
		if (!halloweenPartsResetActive)
		{
			return;
		}
		halloweenPartsResetActive = false;
		if (!StateIs(State.Active) || stateStart)
		{
			return;
		}
		bool flag = buttonDenyActive || buttonDenyCooldown > 0f;
		for (int i = 0; i < halloweenMovingParts.Length; i++)
		{
			if (!flag || i < 4)
			{
				halloweenMovingParts[i].localPosition = halloweenHomePositions[i];
				halloweenMovingParts[i].localRotation = halloweenHomeRotations[i];
				halloweenPositionSprings[i].springVelocity = Vector3.zero;
				halloweenRotationSprings[i].springVelocity = Vector3.zero;
			}
		}
	}

	private void HalloweenActivationSet(bool _active)
	{
		if ((bool)halloweenTower)
		{
			_active = _active && SemiFunc.GameEventIsHalloween() && SemiFunc.RunIsLevel() && !isShop;
			if (_active && halloweenMovingParts == null)
			{
				HalloweenPresentationSetup();
			}
			halloweenTower.ExtractionSetActive(_active);
		}
	}

	private void HalloweenPresentationSetup()
	{
		halloweenMovingParts = new Transform[6] { extractionTube, ramp, spotlightHead1, spotlightHead2, button.transform, buttonDenyTransform };
		halloweenHomePositions = new Vector3[halloweenMovingParts.Length];
		halloweenHomeRotations = new Quaternion[halloweenMovingParts.Length];
		halloweenPositionSprings = new SpringVector3[halloweenMovingParts.Length];
		halloweenRotationSprings = new SpringQuaternion[halloweenMovingParts.Length];
		for (int i = 0; i < halloweenMovingParts.Length; i++)
		{
			halloweenHomePositions[i] = halloweenMovingParts[i].localPosition;
			halloweenHomeRotations[i] = halloweenMovingParts[i].localRotation;
			halloweenPositionSprings[i] = new SpringVector3
			{
				damping = 0.65f,
				speed = 14f
			};
			halloweenRotationSprings[i] = new SpringQuaternion
			{
				damping = 0.65f,
				speed = 14f
			};
		}
		halloweenHomePositions[0] = new Vector3(tubeStartPosition.x, tubeStartPosition.y * tubeSlamDown.Evaluate(1f), tubeStartPosition.z);
		halloweenHomePositions[4] = buttonOriginalPosition - Vector3.forward * (0.1f * buttonPressAnimationCurve.Evaluate(1f));
		halloweenLights = new Light[6] { spotlight1, spotlight2, emojiLight, tubeScreenLight, surplusLight, buttonLight };
		halloweenLightColors = halloweenLights.Select((Light _light) => _light.color).ToArray();
		halloweenLightIntensities = halloweenLights.Select((Light _light) => _light.intensity).ToArray();
		halloweenLightRanges = halloweenLights.Select((Light _light) => _light.range).ToArray();
		bool[] obj = new bool[6] { true, true, true, false, false, false };
		obj[3] = tubeScreenLight.enabled;
		obj[4] = surplusLight.enabled;
		halloweenLightEnabled = obj;
		halloweenLightIntensities[3] = tubeScreenLightDimmedIntensity;
		halloweenLightIntensities[4] = 0f;
		halloweenLightRanges[4] = 0f;
	}

	private void HalloweenStateUpdate()
	{
		HalloweenState halloweenState = HalloweenState.None;
		if (HalloweenReady() && (bool)halloweenTower)
		{
			if (halloweenTower.IsGoingBackToNormal())
			{
				halloweenState = HalloweenState.GoBackToNormal;
			}
			else if (halloweenTower.IsDisapproved())
			{
				halloweenState = HalloweenState.MoonDisapproved;
			}
			else if (halloweenTower.IsApproved())
			{
				halloweenState = HalloweenState.MoonApproved;
			}
			else if (halloweenTower.IsEvaluating())
			{
				halloweenState = HalloweenState.Moon;
			}
		}
		if (this.halloweenState != halloweenState)
		{
			if (halloweenState != HalloweenState.Moon && halloweenState != HalloweenState.MoonApproved && halloweenState != HalloweenState.MoonDisapproved)
			{
				bool outro = halloweenState == HalloweenState.None && HalloweenReady() && (this.halloweenState == HalloweenState.MoonApproved || this.halloweenState == HalloweenState.MoonDisapproved);
				HalloweenMoonLightingRestore(outro);
			}
			if (this.halloweenState == HalloweenState.GoBackToNormal)
			{
				HalloweenPresentationRestore();
			}
			this.halloweenState = halloweenState;
			if (halloweenState == HalloweenState.Moon || halloweenState == HalloweenState.MoonApproved || halloweenState == HalloweenState.MoonDisapproved)
			{
				Color color = ((halloweenState == HalloweenState.MoonDisapproved) ? new Color(1f, 0.2f, 0.08f) : new Color(1f, 0.85f, 0.4f));
				halloweenTower.beams.MoonStateBurst(color, halloweenTower.MoonTransform);
			}
			if (halloweenState == HalloweenState.GoBackToNormal)
			{
				HalloweenResetStart();
			}
		}
	}

	private void HalloweenResetStart()
	{
		if (HalloweenReady() && !halloweenResetActive)
		{
			halloweenResetActive = true;
			halloweenResetTimer = 0f;
			HalloweenPartsResetStart();
			cancelTube = false;
			cancelSpotlights = false;
			cancelSpotlightEval = 0f;
			buttonDenyLerp = 0f;
			textBlinkTime = 0f;
			haulUpdateEffectTimer = 0f;
			tubeSlamDownEval = 1f;
			buttonPressEval = 1f;
			spotlight1Delay = 0f;
			spotlight2Delay = 0f;
			emojiDelay = 0f;
			surplusLightActive = false;
			surplusLightTimer = 5f;
			surplusLightLerp = 0f;
			tubeHit = false;
			tubeHitCeiling = true;
			suckInRampEval = 0f;
			hurtColliders.SetActive(value: false);
			hurtColliderMain.SetActive(value: false);
			tubeHitParticles.SetActive(value: false);
			suckParticles.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			upParticles.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ceilingParticles.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			grossUp.SetActive(value: false);
			SetHaulText();
			EmojiScreenGlitch(Color.yellow);
		}
	}

	private void HalloweenPresentationUpdate()
	{
		HalloweenMoonLightingUpdate();
		HalloweenPartsResetTick();
		if (halloweenState != HalloweenState.GoBackToNormal || !halloweenResetActive || !HalloweenReady())
		{
			return;
		}
		float t = Mathf.Clamp01(halloweenResetTimer / 0.8f);
		for (int i = 0; i < halloweenLights.Length; i++)
		{
			Light obj = halloweenLights[i];
			float num = 1f;
			if (!SemiFunc.Photosensitivity())
			{
				num = Mathf.Lerp(0.35f + 0.65f * Mathf.PerlinNoise((float)i * 19f, halloweenResetTimer * 24f), 1f, t);
			}
			obj.color = Color.Lerp(obj.color, halloweenLightColors[i], Mathf.Clamp01(Time.deltaTime * 12f));
			obj.intensity = halloweenLightIntensities[i] * num;
			obj.range = halloweenLightRanges[i];
			obj.enabled = halloweenLightEnabled[i];
		}
		SetLightsEmissionColor(spotlight1.color);
		haulGoalScreen.color = originalHaulColor;
		halloweenResetTimer += Time.deltaTime;
	}

	private void HalloweenMoonLightingSetup()
	{
		GameObject gameObject = new GameObject("moon spotlight");
		gameObject.transform.SetParent(surplusLight.transform.parent, worldPositionStays: false);
		gameObject.transform.localPosition = surplusLight.transform.localPosition;
		gameObject.transform.localRotation = surplusLight.transform.localRotation;
		halloweenMoonLight = gameObject.AddComponent<Light>();
		halloweenMoonLight.enabled = false;
		halloweenMoonLight.type = surplusLight.type;
		halloweenMoonLight.spotAngle = surplusLight.spotAngle;
		halloweenMoonLight.innerSpotAngle = surplusLight.innerSpotAngle;
		halloweenMoonLight.range = surplusLightRange;
		halloweenMoonLight.intensity = surplusLightIntensity;
		halloweenMoonLight.shadows = surplusLight.shadows;
		halloweenMoonLight.shadowStrength = surplusLight.shadowStrength;
		halloweenMoonLight.shadowBias = surplusLight.shadowBias;
		halloweenMoonLight.shadowNormalBias = surplusLight.shadowNormalBias;
		halloweenMoonLight.shadowNearPlane = surplusLight.shadowNearPlane;
		halloweenMoonLight.cullingMask = surplusLight.cullingMask;
		halloweenMoonLight.renderMode = surplusLight.renderMode;
		halloweenMoonLight.cookie = surplusLight.cookie;
		halloweenMoonLight.cookieSize = surplusLight.cookieSize;
	}

	private void HalloweenMoonLightingUpdate()
	{
		if (!HalloweenReady() || (halloweenState != HalloweenState.Moon && halloweenState != HalloweenState.MoonApproved && halloweenState != HalloweenState.MoonDisapproved))
		{
			HalloweenMoonLightingRestore();
			HalloweenMoonLightOutroTick();
			return;
		}
		Color color = ((halloweenState == HalloweenState.MoonApproved) ? surplusLight.color : new Color(1f, 0.015f, 0.005f));
		if (!halloweenMoonLightingActive)
		{
			HalloweenMoonLightOutroStop();
			if (!halloweenMoonLight)
			{
				HalloweenMoonLightingSetup();
			}
			for (int i = 0; i < 2; i++)
			{
				Light light = halloweenLights[i];
				halloweenMoonPreviousColors[i] = light.color;
				halloweenMoonPreviousIntensities[i] = light.intensity;
				halloweenMoonPreviousEnabled[i] = light.enabled;
			}
			halloweenMoonLightingActive = true;
		}
		float t = (SemiFunc.Photosensitivity() ? 0f : halloweenTower.ApprovalFlashAmount());
		halloweenMoonLight.color = Color.Lerp(color, new Color(1f, 0.95f, 0.65f), t);
		halloweenMoonLight.intensity = surplusLightIntensity * Mathf.Lerp(1f, 2.5f, t);
		halloweenMoonLight.enabled = true;
		if (spotlight1.color != color || spotlight2.color != color)
		{
			SetSpotlightColor(color);
		}
		spotlight1.enabled = true;
		spotlight2.enabled = true;
	}

	private void HalloweenMoonLightingRestore(bool _outro = false)
	{
		if (halloweenMoonLightingActive)
		{
			halloweenMoonLightingActive = false;
			if (_outro)
			{
				halloweenMoonLightOutroTimer = 0.5f;
				surplusLightOutroSound.Play(base.transform.position);
			}
			else
			{
				HalloweenMoonLightOutroStop();
			}
			for (int i = 0; i < 2; i++)
			{
				Light obj = halloweenLights[i];
				obj.color = halloweenMoonPreviousColors[i];
				obj.intensity = halloweenMoonPreviousIntensities[i];
				obj.enabled = halloweenMoonPreviousEnabled[i];
			}
			SetLightsEmissionColor(halloweenMoonPreviousColors[0]);
		}
	}

	private void HalloweenMoonLightOutroTick()
	{
		if (halloweenMoonLightOutroTimer <= 0f)
		{
			return;
		}
		if (!HalloweenReady())
		{
			HalloweenMoonLightOutroStop();
			return;
		}
		float num = Mathf.Clamp01(1f - halloweenMoonLightOutroTimer * 2f);
		float t = (SemiFunc.Photosensitivity() ? (1f - num) : surplusLightOutro.Evaluate(num));
		halloweenMoonLight.intensity = Mathf.Lerp(0f, surplusLightIntensity, t);
		halloweenMoonLightOutroTimer = Mathf.Max(0f, halloweenMoonLightOutroTimer - Time.deltaTime);
		if (halloweenMoonLightOutroTimer <= 0f)
		{
			HalloweenMoonLightOutroStop();
		}
	}

	private void HalloweenMoonLightOutroStop()
	{
		halloweenMoonLightOutroTimer = 0f;
		if ((bool)halloweenMoonLight)
		{
			halloweenMoonLight.enabled = false;
			halloweenMoonLight.color = surplusLight.color;
			halloweenMoonLight.intensity = surplusLightIntensity;
		}
	}

	private void HalloweenPresentationRestore()
	{
		if (!halloweenResetActive)
		{
			return;
		}
		halloweenResetActive = false;
		halloweenResetTimer = 0f;
		if (!StateIs(State.Active) || stateStart)
		{
			return;
		}
		bool flag = buttonDenyActive || buttonDenyCooldown > 0f;
		for (int i = 0; i < halloweenLights.Length; i++)
		{
			if (!flag || i != 5)
			{
				Light obj = halloweenLights[i];
				obj.color = halloweenLightColors[i];
				obj.intensity = halloweenLightIntensities[i];
				obj.range = halloweenLightRanges[i];
				obj.enabled = halloweenLightEnabled[i];
			}
		}
		SetLightsEmissionColor(spotLightColor);
		if (!flag)
		{
			button.material = buttonOff;
		}
		haulGoalScreen.color = originalHaulColor;
		emojiScreen.enabled = true;
	}

	private void OnEnable()
	{
		towerEvaluationScreenDisabled = false;
		if (halloweenMovingParts != null && currentState != State.Idle && currentState != State.Complete)
		{
			HalloweenActivationSet(_active: true);
		}
	}

	private void OnDisable()
	{
		towerEvaluationScreenDisabled = true;
		HalloweenActivationSet(_active: false);
	}

	internal void HalloweenPresentationStop()
	{
		HalloweenMoonLightingRestore();
		HalloweenMoonLightOutroStop();
		if (halloweenState == HalloweenState.GoBackToNormal)
		{
			HalloweenPresentationRestore();
		}
		HalloweenPartsResetFinish();
		if (towerEvaluationScreenActive && StateIs(State.Active) && !stateStart && (bool)haulGoalScreen && (bool)emojiScreen && (bool)grossUp)
		{
			towerEvaluationScreenActive = false;
			SetHaulText();
			haulGoalScreen.color = originalHaulColor;
		}
		halloweenState = HalloweenState.None;
		towerEvaluationScreenActive = false;
		towerEvaluationScreenApproved = false;
		towerEvaluationScreenDisapproved = false;
		towerEvaluationScreenTimer = 0f;
		if ((bool)halloweenTower)
		{
			halloweenTower.EvaluationScreenSet(_active: false);
		}
	}

	private bool TowerEvaluationActive()
	{
		if (HalloweenReady() && (bool)halloweenTower)
		{
			return halloweenTower.IsEvaluating();
		}
		return false;
	}

	private void TowerEvaluationScreenUpdate()
	{
		bool flag = TowerEvaluationActive();
		if ((bool)halloweenTower)
		{
			halloweenTower.EvaluationScreenSet(flag);
		}
		if (!StateIs(State.Active) || stateStart)
		{
			towerEvaluationScreenActive = false;
			towerEvaluationScreenApproved = false;
			towerEvaluationScreenDisapproved = false;
			towerEvaluationScreenTimer = 0f;
			return;
		}
		bool flag2 = flag && halloweenTower.IsApproved();
		bool flag3 = flag && halloweenTower.IsDisapproved();
		if (towerEvaluationScreenActive != flag || towerEvaluationScreenApproved != flag2 || towerEvaluationScreenDisapproved != flag3)
		{
			towerEvaluationScreenActive = flag;
			towerEvaluationScreenApproved = flag2;
			towerEvaluationScreenDisapproved = flag3;
			towerEvaluationScreenTimer = (flag2 ? 0f : 0.2f);
			towerEvaluationGlitchText = GlitchyText();
			UpdateEmojiText();
			EmojiScreenGlitch(Color.yellow);
		}
		TowerEvaluationTextUpdate();
	}

	private void TowerEvaluationTextUpdate()
	{
		if (towerEvaluationScreenTimer > 0f)
		{
			if (thirtyFPSUpdate)
			{
				towerEvaluationGlitchText = GlitchyText();
			}
			haulGoalScreen.text = towerEvaluationGlitchText;
			haulGoalScreen.color = Color.white;
			towerEvaluationScreenTimer = Mathf.Max(0f, towerEvaluationScreenTimer - Time.deltaTime);
			if (towerEvaluationScreenTimer > 0f)
			{
				return;
			}
			if (!towerEvaluationScreenActive)
			{
				SetHaulText();
				haulGoalScreen.color = originalHaulColor;
			}
		}
		if (towerEvaluationScreenActive)
		{
			haulGoalScreen.text = (towerEvaluationScreenApproved ? "THE MOON APPROVES!" : "THE MOON IS JUDGING");
			if (towerEvaluationScreenDisapproved)
			{
				haulGoalScreen.text = "THE MOON DISAPPROVES";
			}
			haulGoalScreen.color = new Color(1f, 0.96f, 0.78f);
		}
	}

	private void UpdateEmojiText()
	{
		if (TowerEvaluationActive())
		{
			SetEmojiScreen("");
			return;
		}
		if (haulCurrent == 0)
		{
			SetEmojiScreen("<sprite name=:'(>");
			if (isShop)
			{
				SetEmojiScreen("<sprite name=shoppingcart>");
				if (isThief)
				{
					SetEmojiScreen("<sprite name=thief>");
				}
			}
			return;
		}
		float num = (float)haulCurrent / (float)haulGoal;
		string[] array = new string[6] { "<sprite name=:'(>", "<sprite name=:(>", "<sprite name=mellow>", "<sprite name=:)>", "<sprite name=:D>", "<sprite name=cryinglaughing>" };
		if (isShop)
		{
			num = 0f;
			array = new string[1] { "<sprite name=shoppingcart>" };
			if (isThief)
			{
				array = new string[1] { "<sprite name=thief>" };
			}
		}
		int value = Mathf.FloorToInt(num * (float)(array.Length - 1));
		value = Mathf.Clamp(value, 0, array.Length - 1);
		SetEmojiScreen(array[value]);
	}

	private void ThirtyFPS()
	{
		if (thirtyFPSUpdateTimer > 0f)
		{
			thirtyFPSUpdateTimer -= Time.deltaTime;
			thirtyFPSUpdateTimer = Mathf.Max(0f, thirtyFPSUpdateTimer);
		}
		else
		{
			thirtyFPSUpdate = true;
			thirtyFPSUpdateTimer = 1f / 30f;
		}
	}

	private void Update()
	{
		ShopButtonAnimation();
		bool playing = tubeHit && tubeSlamDownEval > 0.8f && StateIs(State.Extracting);
		soundSuckLoop.PlayLoop(playing, 2f, 2f);
		bool playing2 = StateIs(State.Warning);
		soundWarningLightsLoop.PlayLoop(playing2, 2f, 2f);
		bool playing3 = StateIs(State.Surplus) && !haulSurplusAnimatedDone && !surplusIntroText;
		surplusStateIncreaseLoop.PlayLoop(playing3, 2f, 2f);
		ThirtyFPS();
		if ((bool)halloweenTower && halloweenTower.isActiveAndEnabled)
		{
			HalloweenStateUpdate();
		}
		HaulBarAnimateScale();
		StateCancel();
		StateIdle();
		StateActive();
		StateSuccess();
		StateSurplus();
		StateWarning();
		StateExtracting();
		StateComplete();
		StateTaxReturn();
		if ((bool)halloweenTower && halloweenTower.isActiveAndEnabled)
		{
			HalloweenPresentationUpdate();
			TowerEvaluationScreenUpdate();
		}
		EmojiScreenGlitchLogic();
		TextBlinkLogic();
		SurplusLightLogic();
		TubeScreenTextChangeLogic();
		stateEnd = false;
		thirtyFPSUpdate = false;
		if (stateTimer > 0f)
		{
			if (initialStateTime == 0f)
			{
				initialStateTime = stateTimer;
			}
			stateTimer -= Time.deltaTime;
			stateTimer = Mathf.Max(0f, stateTimer);
		}
		else if (!stateEnd && stateTimer != -123f)
		{
			stateEnd = true;
			stateTimer = -123f;
			initialStateTime = 0f;
		}
		if (stateSetTo != State.None)
		{
			currentState = stateSetTo;
			stateStart = true;
			settingState = false;
			stateEnd = false;
			stateSetTo = State.None;
		}
		if (SemiFunc.IsMasterClientOrSingleplayer() && isLocked && buttonGrabObject.enabled && buttonGrabObject.playerGrabbing.Count > 0 && buttonDenyCooldown <= 0f)
		{
			foreach (PhysGrabber item in buttonGrabObject.playerGrabbing.ToList())
			{
				if (!SemiFunc.IsMultiplayer())
				{
					item.ReleaseObject(buttonGrabObject.photonView.ViewID);
				}
				else if (SemiFunc.IsMasterClient() && (bool)item.photonView && item.photonView.Owner != null)
				{
					item.OverrideGrabRelease(buttonGrabObject.photonView.ViewID, 1.5f);
				}
			}
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ButtonDenyRPC", RpcTarget.All);
			}
			else
			{
				ButtonDenyRPC();
			}
		}
		if (buttonDenyCooldown > 0f)
		{
			buttonDenyCooldown -= Time.deltaTime;
			if (buttonDenyCooldown <= 0f)
			{
				buttonLight.enabled = false;
				button.material = buttonOff;
				buttonGrabObject.enabled = true;
			}
		}
		if (buttonDenyActive)
		{
			buttonDenyLerp += 0.75f * Time.deltaTime;
			buttonDenyLerp = Mathf.Clamp01(buttonDenyLerp);
			buttonDenyTransform.localPosition = new Vector3(0f, 0f, -0.06f * buttonDenyCurve.Evaluate(buttonDenyLerp));
			if (buttonDenyLerp >= 1f)
			{
				buttonDenyActive = false;
				buttonDenyLerp = 0f;
			}
		}
	}

	private void StateIdle()
	{
		if (!StateIs(State.Idle))
		{
			return;
		}
		if (stateStart || refreshLocalizations)
		{
			stateStart = false;
			refreshLocalizations = false;
			if (isLocked)
			{
				string text = cachedLocalizedExtractionLocked;
				if (tubeScreenTextString != text)
				{
					TubeScreenTextChange(text, Color.red);
				}
			}
			else
			{
				Color color = new Color(1f, 0.5f, 0f);
				string text2 = cachedLocalizedExtractionReady;
				if (tubeScreenTextString != text2)
				{
					TubeScreenTextChange(text2, color);
				}
			}
			ButtonToggle(!isLocked);
		}
		if (!isLocked)
		{
			if (soundPingTimer <= 0f && !SemiFunc.RunIsTutorial() && !SemiFunc.RunIsRecording())
			{
				soundPing.Play(soundPingTransform.position);
				soundPingTimer = 4f;
			}
			else
			{
				soundPingTimer -= Time.deltaTime;
			}
		}
	}

	private void StateActive()
	{
		if (!StateIs(State.Active))
		{
			return;
		}
		if (halloweenState != HalloweenState.None && HalloweenReady())
		{
			HaulChecker();
			return;
		}
		if (stateStart || refreshLocalizations)
		{
			string text = cachedLocalizedExtractionActive;
			if (tubeScreenTextString != text)
			{
				TubeScreenTextChange(text, Color.green, silent: true);
			}
			refreshLocalizations = false;
		}
		if (stateStart)
		{
			extractionArea.SetActive(value: false);
			taxReturn = false;
			DirtFinderMapFloor[] array = mapInactive;
			foreach (DirtFinderMapFloor dirtFinderMapFloor in array)
			{
				if ((bool)dirtFinderMapFloor.MapObject)
				{
					dirtFinderMapFloor.MapObject.Hide();
				}
			}
			array = mapActive;
			foreach (DirtFinderMapFloor dirtFinderMapFloor2 in array)
			{
				if ((bool)dirtFinderMapFloor2.MapObject)
				{
					dirtFinderMapFloor2.MapObject.Show();
				}
			}
			platform.gameObject.SetActive(value: true);
			emojiLight.enabled = true;
			ButtonToggle(_active: false);
			emojiScreen.enabled = true;
			haulGoalScreen.enabled = true;
			spotlight1.enabled = false;
			spotlight2.enabled = false;
			emojiLight.enabled = false;
			emojiScreen.enabled = false;
			roomVolume.SetActive(value: true);
			tubeSlamDownEval = 0f;
			emojiLight.color = originalEmojiLightColor;
			emojiDelay = 2f;
			ResetLightIntensity();
			spotlight1Delay = 1f;
			spotlight2Delay = 1.5f;
			successDelay = 0f;
			tubeHitCeiling = false;
			ResetLights();
			if (cancelExtraction)
			{
				buttonPressed = false;
				tubeSlamDownEval = 1f;
				cancelExtraction = false;
				spotlight1Delay = 0f;
				spotlight2Delay = 0f;
				emojiDelay = 0f;
				HalloweenInterruptReset();
			}
			else
			{
				if (!isShop)
				{
					if (!inStartRoom)
					{
						SemiFunc.EnemyInvestigate(base.transform.position, 20f);
					}
					jingleLocal.Play(base.transform.position);
					jingleGlobal.Play(base.transform.position);
				}
				buttonDelay = 0.5f;
				buttonPressed = true;
				GameDirector.instance.CameraImpact.ShakeDistance(3f, 3f, 8f, button.transform.position, 0.1f);
				GameDirector.instance.CameraShake.ShakeDistance(3f, 3f, 8f, button.transform.position, 0.1f);
				soundButton.Play(button.transform.position);
				int value = RoundDirector.instance.haulGoal / RoundDirector.instance.extractionPoints;
				if (isShop)
				{
					value = SemiFunc.StatGetRunCurrency() * 1000;
				}
				HaulGoalSet(value);
			}
			haulGoalScreen.color = originalHaulColor;
			currentEmoji = emojiScreen.text;
			stateStart = false;
			HaulInternalStatsUpdate();
			SetHaulText();
			UpdateEmojiText();
		}
		if (!tubeHitCeiling && buttonPressed && tubeSlamDownEval > 0.8f)
		{
			tubeHitCeiling = true;
			HitCeiling();
		}
		if (buttonPressed)
		{
			if (buttonPressEval < 1f)
			{
				buttonPressEval += 8f * Time.deltaTime;
				buttonPressEval = Mathf.Min(1f, buttonPressEval);
				float num = buttonPressAnimationCurve.Evaluate(buttonPressEval);
				button.transform.localPosition = new Vector3(buttonOriginalPosition.x, buttonOriginalPosition.y, buttonOriginalPosition.z - 0.1f * num);
			}
			if (emojiDelay > 0f && !isShop)
			{
				SemiFunc.UIBigMessage(cachedLocalizedBigMessageExtractionActivated, "{!}", 25f, Color.white, Color.white);
				SetFocusTextType(FocusTextType.FillValuables);
			}
		}
		if (buttonDelay >= 0f)
		{
			buttonDelay -= Time.deltaTime;
		}
		if (spotlight1Delay <= 0f)
		{
			if (!spotlight1.enabled)
			{
				if (buttonPressed)
				{
					soundActivate1.Play(spotlight1.transform.position);
					GameDirector.instance.CameraImpact.ShakeDistance(3f, 3f, 8f, spotlight1.transform.position, 0.1f);
					GameDirector.instance.CameraShake.ShakeDistance(3f, 3f, 8f, spotlight1.transform.position, 0.1f);
				}
				spotlight1.enabled = true;
				spotlight1.color = spotLightColor;
			}
		}
		else if (buttonDelay <= 0f)
		{
			spotlight1Delay -= Time.deltaTime;
		}
		if (spotlight2Delay <= 0f)
		{
			if (!spotlight2.enabled)
			{
				if (buttonPressed)
				{
					soundActivate2.Play(spotlight2.transform.position);
					GameDirector.instance.CameraImpact.ShakeDistance(3f, 3f, 8f, spotlight2.transform.position, 0.1f);
					GameDirector.instance.CameraShake.ShakeDistance(3f, 3f, 8f, spotlight2.transform.position, 0.1f);
				}
				spotlight2.enabled = true;
				spotlight2.color = spotLightColor;
			}
		}
		else if (buttonDelay <= 0f)
		{
			spotlight2Delay -= Time.deltaTime;
		}
		if (emojiDelay <= 0f)
		{
			if (!emojiLight.enabled)
			{
				if (buttonPressed)
				{
					soundActivate3.Play(emojiScreen.transform.position);
					GameDirector.instance.CameraImpact.ShakeDistance(3f, 3f, 8f, emojiScreen.transform.position, 0.1f);
					GameDirector.instance.CameraShake.ShakeDistance(3f, 3f, 8f, emojiScreen.transform.position, 0.1f);
				}
				emojiLight.enabled = true;
				emojiScreen.enabled = true;
				SetHaulText();
			}
		}
		else
		{
			if (buttonDelay <= 0f)
			{
				emojiDelay -= Time.deltaTime;
			}
			if (thirtyFPSUpdate)
			{
				haulGoalScreen.text = GlitchyText();
			}
		}
		if (tubeSlamDownEval < 1f && buttonDelay <= 0f)
		{
			if (tubeSlamDownEval == 0f)
			{
				tubeHitParticles.SetActive(value: true);
				upParticles.Play();
				soundTubeRaise.Play(base.transform.position);
				soundTubeRaiseGlobal.Play(base.transform.position);
				GameDirector.instance.CameraImpact.ShakeDistance(8f, 3f, 8f, extractionTube.position, 0.1f);
				GameDirector.instance.CameraShake.ShakeDistance(8f, 3f, 8f, extractionTube.position, 0.1f);
			}
			tubeSlamDownEval += 2f * Time.deltaTime;
			tubeSlamDownEval = Mathf.Min(1f, tubeSlamDownEval);
			tubeScreenLight.intensity = Mathf.Lerp(tubeScreenLightBaseIntensity, tubeScreenLightDimmedIntensity, tubeSlamDownEval);
			float num2 = tubeSlamDown.Evaluate(tubeSlamDownEval);
			extractionTube.localPosition = new Vector3(tubeStartPosition.x, tubeStartPosition.y * num2, tubeStartPosition.z);
		}
		if (!isCompletedRightAway)
		{
			HaulChecker();
		}
	}

	private void HaulBarAnimateScale()
	{
		float value = Mathf.Lerp(haulBar.localScale.x, haulBarTargetScale, Time.deltaTime * 10f);
		value = Mathf.Clamp01(value);
		if (float.IsNaN(value))
		{
			value = 0f;
		}
		haulBar.localScale = new Vector3(value, 1f, 1f);
		haulBar.localScale = new Vector3(Mathf.Min(1f, haulBar.localScale.x), 1f, 1f);
	}

	private void SetHaulText()
	{
		if (!isShop)
		{
			string text = "<color=#bd4300>$</color>";
			haulGoalScreen.text = text + SemiFunc.DollarGetString(Mathf.Max(0, haulCurrent));
			haulBarTargetScale = (float)haulCurrent / (float)haulGoal;
		}
		else
		{
			string text2 = "<color=#bd4300>$</color>";
			haulGoalScreen.text = text2 + SemiFunc.DollarGetString(haulGoal - haulCurrent);
			if (haulGoal - haulCurrent < 0)
			{
				haulGoalScreen.text = SemiFunc.DollarGetString(haulGoal - haulCurrent);
				haulGoalScreen.color = Color.red;
			}
		}
		UpdateEmojiText();
	}

	private void SetEmojiScreen(string emoji, bool creepyFace = false)
	{
		if (creepyFace)
		{
			grossUp.SetActive(value: true);
		}
		else
		{
			grossUp.SetActive(value: false);
		}
		emojiScreen.text = "<size=100>|</size>" + emoji + "<size=100>|</size>";
		emojiScreen.color = new Color(1f, 1f, 1f, 0f);
	}

	private void ShopButtonPushVisualsStart()
	{
		if (isShop && !shopButtonAnimation)
		{
			shopButton.localScale = new Vector3(1f, 0.1f, 1f);
			soundButton.Play(shopButton.position);
			shopButtonAnimationEval = 0f;
			shopButtonAnimation = true;
		}
	}

	private void StateSuccess()
	{
		if (!StateIs(State.Success) || HalloweenScanInterrupt())
		{
			return;
		}
		if (refreshLocalizations)
		{
			refreshLocalizations = false;
		}
		if (stateStart)
		{
			ShopButtonPushVisualsStart();
			ResetLights();
			ResetLightIntensity();
			extractionArea.SetActive(value: false);
			SetSpotlightColor(Color.green);
			tubeSlamDownEval = 0f;
			tubeHitParticles.SetActive(value: false);
			haulGoalScreen.text = "$" + SemiFunc.DollarGetString(Mathf.Max(0, RoundDirector.instance.haulGoal - RoundDirector.instance.currentHaul));
			stateStart = false;
			SetEmojiScreen("<sprite name=check>");
			emojiLight.color = Color.green;
			EmojiScreenGlitch(Color.green);
			emojiDelay = 0f;
			soundSuccess.Play(base.transform.position);
			soundGreenLights.Play(base.transform.position);
			haulGoalScreen.text = "!!!!!!!!!";
			haulGoalScreen.color = Color.green;
			stateTimer = 2f;
			if (isShop)
			{
				stateTimer = 1f;
			}
			GameDirector.instance.CameraImpact.ShakeDistance(5f, 3f, 8f, haulGoalScreen.transform.position, 0.1f);
			GameDirector.instance.CameraShake.ShakeDistance(5f, 3f, 8f, haulGoalScreen.transform.position, 0.1f);
		}
		if (!isCompletedRightAway)
		{
			CancelExtraction();
		}
		if (!stateEnd || (SemiFunc.GameEventIsHalloween() && (bool)halloweenTower && halloweenTower.ExtractionWait()))
		{
			return;
		}
		if (isShop)
		{
			StateSet(State.Warning);
			return;
		}
		haulSurplus = Mathf.Abs(RoundDirector.instance.currentHaul - haulGoal);
		if (haulSurplus > 0)
		{
			StateSet(State.Surplus);
		}
		else
		{
			StateSet(State.Warning);
		}
	}

	private void StateSurplus()
	{
		if (!StateIs(State.Surplus) || HalloweenScanInterrupt())
		{
			return;
		}
		if (refreshLocalizations)
		{
			refreshLocalizations = false;
		}
		if (stateStart)
		{
			if (RoundDirector.instance.extractionPointsCompleted != RoundDirector.instance.extractionPoints - 1)
			{
				taxReturn = true;
			}
			ResetLights();
			ResetLightIntensity();
			extractionArea.SetActive(value: false);
			SetSpotlightColor(Color.green);
			SetEmojiScreen("<sprite name=surplus>");
			emojiLight.color = Color.green;
			EmojiScreenGlitch(Color.green);
			emojiDelay = 0f;
			tubeSlamDownEval = 0f;
			tubeHitParticles.SetActive(value: false);
			stateStart = false;
			surplusStateStart.Play(base.transform.position);
			soundGreenLights.Play(base.transform.position);
			haulGoalScreen.text = cachedLocalizedExtractionTaxReturn;
			haulGoalScreen.isRightToLeftText = (bool)localizedExtractionTaxReturn && localizedExtractionTaxReturn.IsRightToLeft();
			haulGoalScreen.color = Color.green;
			haulSurplusAnimated = 0;
			haulSurplusAnimatedDone = false;
			surplusIntroText = true;
			cancelExtraction = true;
			GameDirector.instance.CameraImpact.ShakeDistance(3f, 3f, 8f, haulGoalScreen.transform.position, 0.1f);
			GameDirector.instance.CameraShake.ShakeDistance(2f, 3f, 8f, haulGoalScreen.transform.position, 0.1f);
			if (haulSurplus < 1000)
			{
				stateTimer = 4f;
				surplusLevel = 1;
			}
			else if (haulSurplus >= 1000 && haulSurplus < 5000)
			{
				stateTimer = 5f;
				surplusLevel = 2;
			}
			else if (haulSurplus >= 5000 && haulSurplus < 10000)
			{
				stateTimer = 6f;
				surplusLevel = 3;
			}
			else if (haulSurplus >= 10000 && haulSurplus < 20000)
			{
				stateTimer = 7f;
				surplusLevel = 4;
			}
			else if (haulSurplus >= 20000 && haulSurplus < 50000)
			{
				stateTimer = 8f;
				surplusLevel = 4;
			}
			else if (haulSurplus >= 50000)
			{
				stateTimer = 9f;
				surplusLevel = 4;
			}
		}
		if (!isCompletedRightAway)
		{
			CancelExtraction();
		}
		if (!haulSurplusAnimatedDone)
		{
			haulSurplus = Mathf.Abs(RoundDirector.instance.currentHaul - haulGoal);
		}
		float num = 1.5f;
		if (stateTimer < initialStateTime - num)
		{
			surplusIntroText = false;
			haulGoalScreen.isRightToLeftText = false;
			if (haulSurplusAnimated < haulSurplus && initialStateTime != 0f)
			{
				float num2 = 2f;
				float value = (initialStateTime - num - stateTimer) / (initialStateTime - num - num2);
				value = Mathf.Clamp01(value);
				surplusStateIncreaseLoop.LoopPitch = 1f + value;
				haulSurplusAnimated = (int)((float)haulSurplus * value);
				haulGoalScreen.text = "+$" + SemiFunc.DollarGetString(haulSurplusAnimated);
			}
			else if (!haulSurplusAnimatedDone && initialStateTime != 0f)
			{
				haulSurplus = Mathf.Abs(haulCurrent - haulGoal);
				SetEmojiScreen("<sprite name=moneyeyes>");
				GameDirector.instance.CameraImpact.ShakeDistance(3f, 3f, 8f, haulGoalScreen.transform.position, 0.1f);
				GameDirector.instance.CameraShake.ShakeDistance(2f, 3f, 8f, haulGoalScreen.transform.position, 0.1f);
				haulSurplusAnimatedDone = true;
				TextBlink(Color.green, Color.white, 0.5f);
				if (surplusLevel == 1)
				{
					surplusStateDoneLevel1.Play(base.transform.position);
				}
				if (surplusLevel == 2)
				{
					surplusStateDoneLevel2.Play(base.transform.position);
				}
				if (surplusLevel == 3)
				{
					surplusStateDoneLevel3.Play(base.transform.position);
				}
				if (surplusLevel == 4)
				{
					surplusStateDoneLevel4.Play(base.transform.position);
				}
			}
		}
		if (stateEnd && !isCompletedRightAway)
		{
			StateSet(State.Warning);
		}
	}

	private void SpawnTaxReturn()
	{
		if (RoundDirector.instance.extractionPointSurplus > 0)
		{
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				GameObject gameObject = AssetManager.instance.surplusValuableSmall;
				if (RoundDirector.instance.extractionPointSurplus > 10000)
				{
					gameObject = AssetManager.instance.surplusValuableBig;
				}
				else if (RoundDirector.instance.extractionPointSurplus > 5000)
				{
					gameObject = AssetManager.instance.surplusValuableMedium;
				}
				GameObject gameObject2 = null;
				gameObject2 = (SemiFunc.IsMultiplayer() ? PhotonNetwork.InstantiateRoomObject("Valuables/" + gameObject.name, surplusSpawnTransform.position, Quaternion.identity, 0) : Object.Instantiate(gameObject, surplusSpawnTransform.position, Quaternion.identity));
				if ((bool)gameObject2)
				{
					gameObject2.GetComponent<ValuableObject>().dollarValueOverride = RoundDirector.instance.extractionPointSurplus;
					gameObject2.GetComponent<PhysGrabObject>().spawnTorque = Random.insideUnitSphere * 0.05f;
				}
			}
			surplusLightActive = true;
			surplusLight.intensity = surplusLightIntensity;
			surplusLight.range = surplusLightRange;
		}
		RoundDirector.instance.extractionPointSurplus = 0;
	}

	private bool CancelExtraction()
	{
		haulCurrent = RoundDirector.instance.currentHaul + RoundDirector.instance.extractionPointSurplus;
		if (isShop)
		{
			haulCurrent = SemiFunc.ShopGetTotalCost() * 1000;
		}
		if (!isShop)
		{
			if (haulGoal - haulCurrent > 0)
			{
				StateSet(State.Cancel);
				return true;
			}
		}
		else if (haulCurrent > haulGoal || !ShopHasItems())
		{
			StateSet(State.Cancel);
			return true;
		}
		return false;
	}

	private void ResetLightIntensity()
	{
		emojiLight.intensity = emojiLightIntensity;
		spotlight1.intensity = spotlightIntensity;
		spotlight2.intensity = spotlightIntensity;
	}

	private void StateWarning()
	{
		if (!StateIs(State.Warning) || HalloweenScanInterrupt())
		{
			return;
		}
		if (refreshLocalizations)
		{
			refreshLocalizations = false;
		}
		if (stateStart)
		{
			ResetLights();
			SetSpotlightColor(Color.red);
			ResetLightIntensity();
			spotlight1.intensity = spotlightIntensity * 2f;
			spotlight2.intensity = spotlightIntensity * 2f;
			spotlight1.range *= 2f;
			spotlight2.range *= 2f;
			SetEmojiScreen("<sprite name=!>");
			emojiLight.color = Color.red;
			EmojiScreenGlitch(Color.red);
			stateTimer = 3f;
			stateStart = false;
			haulGoalScreen.text = "3";
			haulGoalScreen.color = Color.red;
			soundAlarm.Play(emojiScreen.transform.position);
			soundAlarmGlobal.Play(emojiScreen.transform.position);
			SemiFunc.EnemyInvestigate(base.transform.position, 20f);
			extractionArea.SetActive(value: true);
			Material material = extractionArea.GetComponent<MeshRenderer>().material;
			if (SemiFunc.Photosensitivity())
			{
				material.SetFloat("_SpinSpeed", 0f);
			}
			else
			{
				material.SetFloat("_SpinSpeed", 2f);
			}
			HaulInternalStatsUpdate();
			SetHaulText();
		}
		float num = Vector3.Distance(base.transform.position, PlayerAvatar.instance.playerTransform.position);
		if ((bool)EnvironmentDirector.Instance && num <= 10f)
		{
			EnvironmentDirector.Instance.FarClipPlaneOverride(Mathf.Max(18f, EnvironmentDirector.Instance.FogEndDistance));
		}
		if (stateTimer > 0f)
		{
			string text = Mathf.CeilToInt(stateTimer).ToString();
			if (haulGoalScreen.text != text)
			{
				soundAlarm.Play(emojiScreen.transform.position);
				soundAlarmGlobal.Play(emojiScreen.transform.position);
				haulGoalScreen.text = text;
			}
		}
		else if (thirtyFPSUpdate)
		{
			haulGoalScreen.text = GlitchyText();
		}
		if (!SemiFunc.Photosensitivity())
		{
			spotlightHead1.Rotate(0f, 500f * Time.deltaTime, 0f);
			spotlightHead2.Rotate(0f, -500f * Time.deltaTime, 0f);
		}
		if (!isCompletedRightAway)
		{
			CancelExtraction();
		}
		if (stateEnd)
		{
			StateSet(State.Extracting);
		}
	}

	private void SetSpotlightColor(Color color)
	{
		spotlight1.color = color;
		spotlight2.color = color;
		SetLightsEmissionColor(color);
		spotlight1.intensity = spotlightIntensity;
		spotlight2.intensity = spotlightIntensity;
	}

	private void StateCancel()
	{
		if (!StateIs(State.Cancel))
		{
			return;
		}
		if (refreshLocalizations)
		{
			refreshLocalizations = false;
		}
		if (stateStart)
		{
			ShopButtonPushVisualsStart();
			taxReturn = false;
			extractionArea.SetActive(value: false);
			SetEmojiScreen("<sprite name=X>");
			emojiLight.color = Color.red;
			emojiLight.intensity = emojiLightIntensity;
			haulGoalScreen.color = Color.red;
			ResetLights();
			spotlight1CancelRotation = spotlightHead1.rotation;
			spotlight2CancelRotation = spotlightHead2.rotation;
			if (spotlight1CancelRotation != spotlight1StartRotation || spotlight2CancelRotation != spotlight2StartRotation)
			{
				cancelSpotlights = true;
			}
			cancelSpotlightEval = 0f;
			ResetLightIntensity();
			SetSpotlightColor(Color.red);
			foreach (ItemValuableBox valuableBoxHaul in RoundDirector.instance.valuableBoxHaulList)
			{
				if ((bool)valuableBoxHaul)
				{
					valuableBoxHaul.CancelExtraction();
				}
			}
			foreach (GameObject dollarHaul in RoundDirector.instance.dollarHaulList)
			{
				if ((bool)dollarHaul)
				{
					dollarHaul.GetComponent<ValuableObject>().committedToExtraction = false;
				}
			}
			stateTimer = 1f;
			stateStart = false;
			suckParticles.Stop();
			soundCancel.Play(base.transform.position);
			cancelExtraction = true;
			GameDirector.instance.CameraImpact.ShakeDistance(8f, 3f, 8f, emojiScreen.transform.position, 0.1f);
			GameDirector.instance.CameraShake.ShakeDistance(8f, 3f, 8f, emojiScreen.transform.position, 0.1f);
			if (cancelTube)
			{
				tubeCancelPosition = extractionTube.localPosition;
				tubeSlamDownEval = 0f;
				stateTimer = 2f;
				soundTubeRetract.Play(base.transform.position);
				tubeHitCeiling = false;
			}
		}
		if (cancelTube && !tubeHitCeiling && tubeSlamDownEval > 0.8f)
		{
			tubeHitCeiling = true;
			HitCeiling();
		}
		if (thirtyFPSUpdate)
		{
			haulGoalScreen.text = GlitchyText();
		}
		if (cancelTube)
		{
			if (tubeSlamDownEval < 1f)
			{
				tubeSlamDownEval += 4f * Time.deltaTime;
				tubeSlamDownEval = Mathf.Min(1f, tubeSlamDownEval);
				tubeScreenLight.intensity = Mathf.Lerp(tubeScreenLightBaseIntensity, tubeScreenLightDimmedIntensity, tubeSlamDownEval);
				float num = tubeSlamDown.Evaluate(tubeSlamDownEval);
				extractionTube.localPosition = new Vector3(tubeStartPosition.x, tubeStartPosition.y * num, tubeStartPosition.z);
			}
			else
			{
				cancelTube = false;
			}
		}
		if (cancelSpotlights)
		{
			if (cancelSpotlightEval < 1f)
			{
				cancelSpotlightEval += 4f * Time.deltaTime;
				cancelSpotlightEval = Mathf.Min(1f, cancelSpotlightEval);
				float t = tubeSlamDown.Evaluate(cancelSpotlightEval);
				spotlightHead1.rotation = Quaternion.Lerp(spotlight1CancelRotation, spotlight1StartRotation, t);
				spotlightHead2.rotation = Quaternion.Lerp(spotlight2CancelRotation, spotlight2StartRotation, t);
			}
			else
			{
				cancelSpotlights = false;
			}
		}
		if (stateEnd)
		{
			StateSet(State.Active);
		}
	}

	private void StateExtracting()
	{
		if (!StateIs(State.Extracting))
		{
			extractionSurplusCompleted = false;
			return;
		}
		if (refreshLocalizations)
		{
			refreshLocalizations = false;
		}
		if (stateStart)
		{
			Color color = new Color(1f, 0.5f, 0f);
			string text = cachedLocalizedExtractionExtracting;
			TubeScreenTextChange(text, color);
			if (SemiFunc.IsMasterClientOrSingleplayer())
			{
				foreach (ItemValuableBox valuableBoxHaul in RoundDirector.instance.valuableBoxHaulList)
				{
					if ((bool)valuableBoxHaul)
					{
						valuableBoxHaul.ScreenMessage(ItemValuableBox.Message.Extract, ItemValuableBox.MessageType.Success);
					}
				}
			}
			cancelTube = true;
			extractionArea.SetActive(value: false);
			ResetLights();
			stateTimer = 5f;
			tubeHit = false;
			stateStart = false;
			cancelExtraction = false;
			soundTubeBuildup.Play(base.transform.position);
			soundAlarmFinal.Play(emojiScreen.transform.position);
			tubeSlamDownEval = 0f;
			if (isShop)
			{
				hurtColliderMainTimer = 0.25f;
			}
			else
			{
				hurtColliderMainTimer = 1f;
			}
			CurrencyUI.instance.FetchCurrency();
			if (isShop)
			{
				stateTimer = 2f;
			}
			HaulInternalStatsUpdate();
			SetHaulText();
			SetEmojiScreen("<sprite name=creepycrying>", creepyFace: true);
		}
		if (tubeSlamDownEval > 0f && tubeSlamDownEval < 0.8f)
		{
			hurtColliderMain.SetActive(value: false);
			hurtColliders.SetActive(value: true);
		}
		else
		{
			hurtColliders.SetActive(value: false);
		}
		if (tubeSlamDownEval > 0.8f && !tubeHit)
		{
			tubeHitParticles.SetActive(value: true);
			GameDirector.instance.CameraImpact.ShakeDistance(10f, 3f, 8f, extractionTube.position, 0.1f);
			GameDirector.instance.CameraShake.ShakeDistance(6f, 3f, 8f, extractionTube.position, 0.1f);
			suckParticles.Play();
			tubeHit = true;
			foreach (ItemValuableBox valuableBoxHaul2 in RoundDirector.instance.valuableBoxHaulList)
			{
				if ((bool)valuableBoxHaul2)
				{
					valuableBoxHaul2.TriggerExtracting();
				}
			}
			amountOfValuables = RoundDirector.instance.dollarHaulList.Count;
			foreach (CosmeticWorldObject cosmeticWorldObject in RoundDirector.instance.cosmeticWorldObjects)
			{
				if ((bool)cosmeticWorldObject && cosmeticWorldObject.inExtraction)
				{
					amountOfValuables++;
				}
			}
			suckUpTimeLeft = stateTimer;
			suckUpVariableTimer = suckUpTimeLeft / (float)amountOfValuables;
			soundTubeSlam.Play(base.transform.position);
			soundTubeSlamGlobal.Play(base.transform.position);
			if (SemiFunc.GameEventIsHalloween() && (bool)halloweenTower)
			{
				halloweenTower.TubeSlam();
			}
			if (!isShop)
			{
				if (!isCompletedRightAway)
				{
					RoundDirector.instance.HaulCheck();
				}
			}
			else
			{
				ShopManager.instance.ShopCheck();
			}
			extractionHaul = haulGoal;
			if (!isCompletedRightAway && CancelExtraction())
			{
				return;
			}
		}
		if (cancelExtraction)
		{
			return;
		}
		if (tubeHit)
		{
			if (!isShop)
			{
				if (!isCompletedRightAway)
				{
					SemiFunc.UIBigMessage(cachedLocalizedBigMessageExtractionCompleted, "{check}", 25f, Color.white, Color.white);
				}
				else
				{
					SemiFunc.UIBigMessage("EXTRACTION POINT SKIPPED", "{:O}", 25f, Color.white, Color.white);
				}
				haulSurplus = Mathf.Abs(haulCurrent - haulGoal);
				if (RoundDirector.instance.extractionPointsCompleted == RoundDirector.instance.extractionPoints - 1)
				{
					extractionHaul = RoundDirector.instance.extractionHaulGoal + RoundDirector.instance.extractionPointSurplus;
				}
				if (!extractionSurplusCompleted)
				{
					ExtractionPointSurplus();
					RoundDirector.instance.ExtractionCompletedAllCheck();
					extractionSurplusCompleted = true;
					if (!isShop && !isCompletedRightAway && !taxReturn && CalculateSurplus() > 0 && RoundDirector.instance.extractionPointsCompleted != RoundDirector.instance.extractionPoints - 1)
					{
						taxReturn = true;
					}
				}
				HaulUI.instance.Hide();
				ShopCostUI.instance.Show();
				CurrencyUI.instance.Show();
				CosmeticWorldObjectUI.instance.Show();
				float num = stateTimer / suckUpTimeLeft;
				ShopCostUI.instance.animatedValue = Mathf.CeilToInt(Mathf.Lerp(0f, Mathf.Ceil(extractionHaul / 1000), 1f - num));
			}
			if (suckUpVariableTimer <= 0f)
			{
				if (!isShop)
				{
					DestroyTheFirstPhysObjectsInHaulList();
				}
				else
				{
					DestroyTheFirstPhysObjectsInShopList();
				}
				suckUpVariableTimer = suckUpTimeLeft / (float)amountOfValuables;
			}
			else
			{
				suckUpVariableTimer -= Time.deltaTime;
			}
			if (hurtColliderMainTimer > 0f)
			{
				hurtColliderMainTimer -= Time.deltaTime;
				if (hurtColliderMainTimer <= 0f)
				{
					hurtColliderMain.SetActive(value: true);
				}
			}
			GameDirector.instance.CameraImpact.ShakeDistance(2f, 3f, 8f, extractionTube.position, 0.5f);
			GameDirector.instance.CameraShake.ShakeDistance(2f, 3f, 8f, extractionTube.position, 0.5f);
		}
		if (tubeSlamDownEval < 1f)
		{
			if (!SemiFunc.Photosensitivity())
			{
				spotlightHead1.Rotate(0f, 500f * Time.deltaTime, 0f);
				spotlightHead2.Rotate(0f, -500f * Time.deltaTime, 0f);
			}
			if (thirtyFPSUpdate)
			{
				haulGoalScreen.text = GlitchyText();
			}
			tubeSlamDownEval += 2f * Time.deltaTime;
			tubeSlamDownEval = Mathf.Min(1f, tubeSlamDownEval);
			tubeScreenLight.intensity = Mathf.Lerp(tubeScreenLightDimmedIntensity, tubeScreenLightBaseIntensity, tubeSlamDownEval);
			float num2 = tubeSlamDown.Evaluate(tubeSlamDownEval);
			extractionTube.localPosition = new Vector3(tubeStartPosition.x, tubeStartPosition.y * (1f - num2), tubeStartPosition.z);
			spotlight1.intensity = 6f * (1f - num2);
			spotlight2.intensity = 6f * (1f - num2);
			emojiLight.intensity = 5f * (1f - num2);
		}
		if (tubeHit && !isShop)
		{
			extractionTube.localPosition = new Vector3(0f, 0f + 0.025f * Mathf.Sin(Time.time * 60f), 0f);
			suckInRampEval += 2f * Time.deltaTime;
			suckInRampEval = Mathf.Min(1f, suckInRampEval);
			float num3 = tubeSlamDown.Evaluate(suckInRampEval);
			ramp.localPosition = new Vector3(rampStartPosition.x, rampStartPosition.y - 0.05f * num3, rampStartPosition.z * (1f - num3));
		}
		if ((double)stateTimer <= 0.3)
		{
			upParticles.Play();
		}
		if (stateEnd)
		{
			hurtColliderMain.SetActive(value: false);
			if (!taxReturn)
			{
				StateSet(State.Complete);
			}
			else
			{
				StateSet(State.TaxReturn);
			}
			tubeHitParticles.SetActive(value: false);
			if (!isShop)
			{
				DestroyAllPhysObjectsInHaulList();
				roomVolume.SetActive(value: false);
			}
			else
			{
				DestroyAllPhysObjectsInShoppingList();
			}
		}
	}

	private string GlitchyText()
	{
		string text = "";
		for (int i = 0; i < 9; i++)
		{
			bool flag = false;
			if (Random.Range(0, 4) == 0 && i <= 5)
			{
				text += "TAX";
				i += 2;
				flag = true;
			}
			if (Random.Range(0, 3) == 0 && !flag)
			{
				text += "$";
				flag = true;
			}
			if (!flag)
			{
				text += Random.Range(0, 10);
			}
		}
		return text;
	}

	private void ThiefPunishment()
	{
		if (SemiFunc.ShopGetTotalCost() <= 0)
		{
			return;
		}
		isThief = true;
		ShopManager.instance.isThief = true;
		SetEmojiScreen("<sprite name=thief>");
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (TruckScreenText.instance.playerChatBoxState == TruckScreenText.PlayerChatBoxState.Idle)
			{
				TruckScreenText.instance.GotoPage(3);
			}
			if (SemiFunc.IsMultiplayer())
			{
				for (int i = 0; i < 5; i++)
				{
					PhotonNetwork.InstantiateRoomObject(grenadeRef.ResourcePath, base.transform.position + base.transform.up * 0.2f + base.transform.up * (0.2f * (float)i), Quaternion.identity, 0);
				}
			}
			else
			{
				for (int j = 0; j < 5; j++)
				{
					Object.Instantiate(grenadeRef.Prefab, base.transform.position + base.transform.up * 0.2f + base.transform.up * (0.2f * (float)j), Quaternion.identity);
				}
			}
		}
		SetFocusTextType(FocusTextType.AvoidGrenades);
	}

	private void StateTaxReturn()
	{
		if (StateIs(State.TaxReturn))
		{
			if (refreshLocalizations)
			{
				refreshLocalizations = false;
			}
			if (stateStart)
			{
				cancelTube = false;
				tubeHitCeiling = false;
				tubeSlamDownEval = 0f;
				extractionArea.SetActive(value: false);
				tubeHitParticles.SetActive(value: true);
				soundSuckEnd.Play(base.transform.position);
				suckParticles.Stop();
				spotlightHead1.rotation = spotlight1StartRotation;
				spotlightHead2.rotation = spotlight2StartRotation;
				stateStart = false;
				int num = SemiFunc.StatGetRunCurrency();
				extractionHaul = Mathf.CeilToInt(extractionHaul / 1000);
				SemiFunc.StatSetRunCurrency(num + extractionHaul);
				SemiFunc.StatSetRunTotalHaul(SemiFunc.StatGetRunTotalHaul() + extractionHaul);
				CurrencyUI.instance.FetchCurrency();
				RoundDirector.instance.ExtractionCompleted();
				platform.gameObject.SetActive(value: false);
				completeJingleGlobal.Play(base.transform.position);
				completeJingleLocal.Play(base.transform.position);
				GameDirector.instance.CameraImpact.ShakeDistance(6f, 3f, 8f, base.transform.position, 0.1f);
				GameDirector.instance.CameraShake.ShakeDistance(4f, 3f, 8f, base.transform.position, 0.1f);
				GoalUI.instance.SemiUISpringShakeY(10f, 2f, 0.2f);
				stateTimer = 3f;
			}
			CurrencyUI.instance.Show();
			CosmeticWorldObjectUI.instance.Show();
			HaulUI.instance.Hide();
			if (!tubeHitCeiling && tubeSlamDownEval > 0.8f)
			{
				tubeHitCeiling = true;
				HitCeiling();
				string text = cachedLocalizedExtractionTaxReturn;
				TubeScreenTextChange(text, Color.green);
				SpawnTaxReturn();
			}
			if (tubeSlamDownEval < 1f)
			{
				tubeSlamDownEval += 2f * Time.deltaTime;
				tubeSlamDownEval = Mathf.Min(1f, tubeSlamDownEval);
				float num2 = tubeSlamDown.Evaluate(tubeSlamDownEval);
				extractionTube.localPosition = new Vector3(tubeStartPosition.x, 2.2f * num2, tubeStartPosition.z);
			}
			if (stateEnd)
			{
				StateSet(State.Complete);
			}
		}
	}

	private void StateComplete()
	{
		if (!StateIs(State.Complete))
		{
			return;
		}
		if (refreshLocalizations)
		{
			refreshLocalizations = false;
		}
		if (stateStart)
		{
			string text = cachedLocalizedExtractionCompleted;
			TubeScreenTextChange(text, Color.green);
			extractionArea.SetActive(value: false);
			cancelTube = false;
			if (!shopStation)
			{
				DirtFinderMapFloor[] array = mapActive;
				foreach (DirtFinderMapFloor dirtFinderMapFloor in array)
				{
					if ((bool)dirtFinderMapFloor.MapObject)
					{
						dirtFinderMapFloor.MapObject.Hide();
					}
				}
				array = mapUsed;
				foreach (DirtFinderMapFloor dirtFinderMapFloor2 in array)
				{
					if ((bool)dirtFinderMapFloor2.MapObject)
					{
						dirtFinderMapFloor2.MapObject.Show();
					}
				}
			}
			suckParticles.Stop();
			tubeSlamDownEval = 0f;
			stateStart = false;
			if (!taxReturn)
			{
				tubeHitParticles.SetActive(value: true);
				soundSuckEnd.Play(base.transform.position);
			}
			soundTubeRaise.Play(base.transform.position);
			soundTubeRaiseGlobal.Play(base.transform.position);
			tubeHitCeiling = false;
			spotlightHead1.rotation = spotlight1StartRotation;
			spotlightHead2.rotation = spotlight2StartRotation;
			if (!isShop)
			{
				RoundDirector.instance.extractionPointActive = false;
				RoundDirector.instance.ExtractionPointsUnlock();
				if (!taxReturn)
				{
					HaulInternalStatsUpdate();
					extractionHaul = haulGoal + haulSurplus;
					int num = SemiFunc.StatGetRunTotalHaul();
					int num2 = SemiFunc.StatGetRunCurrency();
					extractionHaul = Mathf.CeilToInt(extractionHaul / 1000);
					SemiFunc.StatSetRunCurrency(num2 + extractionHaul);
					SemiFunc.StatSetRunTotalHaul(num + extractionHaul);
					CurrencyUI.instance.FetchCurrency();
					RoundDirector.instance.ExtractionCompleted();
					platform.gameObject.SetActive(value: false);
					completeJingleGlobal.Play(base.transform.position);
					completeJingleLocal.Play(base.transform.position);
				}
				stateTimer = 3f;
				if (RoundDirector.instance.extractionPointsCompleted < RoundDirector.instance.extractionPoints)
				{
					SetFocusTextType(FocusTextType.FindNext);
				}
				else
				{
					SetFocusTextType(FocusTextType.BackToTruck);
				}
			}
			else
			{
				cancelExtraction = true;
				isThief = false;
				ShopManager.instance.isThief = false;
				stateTimer = 1f;
				ThiefPunishment();
				HaulInternalStatsUpdate();
				SetHaulText();
			}
			GameDirector.instance.CameraImpact.ShakeDistance(8f, 3f, 8f, base.transform.position, 0.1f);
			GameDirector.instance.CameraShake.ShakeDistance(8f, 3f, 8f, base.transform.position, 0.1f);
		}
		if (!isShop && stateTimer > 0f)
		{
			CurrencyUI.instance.Show();
			CosmeticWorldObjectUI.instance.Show();
		}
		if (!tubeHitCeiling && tubeSlamDownEval > 0.8f)
		{
			tubeHitCeiling = true;
			HitCeiling();
		}
		if (tubeSlamDownEval < 1f)
		{
			tubeSlamDownEval += 2f * Time.deltaTime;
			tubeSlamDownEval = Mathf.Min(1f, tubeSlamDownEval);
			tubeScreenLight.intensity = Mathf.Lerp(tubeScreenLightBaseIntensity, tubeScreenLightDimmedIntensity, tubeSlamDownEval);
			float num3 = tubeSlamDown.Evaluate(1f - tubeSlamDownEval);
			if (taxReturn)
			{
				extractionTube.localPosition = new Vector3(tubeStartPosition.x, Mathf.LerpUnclamped(tubeStartPosition.y, 2.2f, num3), tubeStartPosition.z);
			}
			else
			{
				extractionTube.localPosition = new Vector3(tubeStartPosition.x, tubeStartPosition.y * (1f - num3), tubeStartPosition.z);
			}
		}
		if (stateEnd && isShop)
		{
			cancelExtraction = true;
			StateSet(State.Active);
		}
	}

	private void ExtractionPointSurplus()
	{
		if (SemiFunc.IsMultiplayer())
		{
			if (SemiFunc.IsMasterClient())
			{
				int num = CalculateSurplus();
				photonView.RPC("ExtractionPointSurplusRPC", RpcTarget.All, num);
			}
		}
		else
		{
			int surplus = CalculateSurplus();
			ExtractionPointSurplusRPC(surplus);
		}
	}

	private int CalculateSurplus()
	{
		int num = haulCurrent - haulGoal;
		return Mathf.Max(0, num);
	}

	private void SurplusLightLogic()
	{
		if (!surplusLightActive)
		{
			return;
		}
		if (surplusLightTimer > 0f)
		{
			surplusLightTimer -= Time.deltaTime;
			if (surplusLightTimer <= 0f)
			{
				surplusLightOutroSound.Play(base.transform.position);
			}
			return;
		}
		surplusLightLerp += 2f * Time.deltaTime;
		surplusLight.intensity = Mathf.Lerp(0f, surplusLightIntensity, surplusLightOutro.Evaluate(surplusLightLerp));
		if (surplusLightLerp >= 1f)
		{
			surplusLight.intensity = 0f;
			surplusLight.range = 0f;
			surplusLightActive = false;
		}
	}

	[PunRPC]
	public void ExtractionPointSurplusRPC(int surplus, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			RoundDirector.instance.extractionPointSurplus = surplus;
		}
	}

	private void StateSet(State newState)
	{
		if (settingState || ((newState == State.Success || newState == State.Surplus || newState == State.Warning || newState == State.Extracting) && SemiFunc.GameEventIsHalloween() && (bool)halloweenTower && halloweenTower.ExtractionWait()))
		{
			return;
		}
		if (SemiFunc.IsMultiplayer())
		{
			if (SemiFunc.IsMasterClient() && stateSetTo == State.None)
			{
				settingState = true;
				photonView.RPC("StateSetRPC", RpcTarget.All, newState);
			}
		}
		else if (stateSetTo == State.None)
		{
			settingState = true;
			StateSetRPC(newState);
		}
	}

	[PunRPC]
	public void StateSetRPC(State state, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			switch (state)
			{
			case State.Active:
				HalloweenActivationSet(_active: true);
				break;
			case State.Idle:
			case State.Complete:
				HalloweenActivationSet(_active: false);
				break;
			}
			if (state == State.Active && (HalloweenInterruptible(currentState) || HalloweenInterruptible(stateSetTo)))
			{
				cancelExtraction = true;
			}
			stateSetTo = state;
			stateTimer = 0f;
			stateEnd = true;
		}
	}

	private bool StateIs(State state)
	{
		return currentState == state;
	}

	internal bool ShopExtractionInProgress()
	{
		if (!isShop)
		{
			return false;
		}
		State state = ((stateSetTo != State.None) ? stateSetTo : currentState);
		if (state != State.Success && state != State.Warning)
		{
			return state == State.Extracting;
		}
		return true;
	}

	private void DestroyTheFirstPhysObjectsInHaulList()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && !ExtractCosmeticWorldObject(_extractAll: false) && RoundDirector.instance.dollarHaulList.Count != 0 && (bool)RoundDirector.instance.dollarHaulList[0] && (bool)RoundDirector.instance.dollarHaulList[0].GetComponent<PhysGrabObject>())
		{
			ValuableObject component = RoundDirector.instance.dollarHaulList[0].GetComponent<ValuableObject>();
			RoundDirector.instance.totalHaul += (int)component.dollarValueCurrent;
			float localPlayerHaulScore = component.GetLocalPlayerHaulScore(base.gameObject);
			if (localPlayerHaulScore > 0f)
			{
				ProgressionManager.instance.roundPointsHauling += component.dollarValueCurrent / 10f * localPlayerHaulScore;
			}
			SpawnExtractingVisuals(RoundDirector.instance.dollarHaulList[0].GetComponent<PhysGrabObject>());
			RoundDirector.instance.dollarHaulList[0].GetComponent<PhysGrabObject>().DestroyPhysGrabObject();
			RoundDirector.instance.dollarHaulList.RemoveAt(0);
		}
	}

	private void DestroyTheFirstPhysObjectsInShopList()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer() || ShopManager.instance.shoppingList.Count == 0)
		{
			return;
		}
		ItemAttributes itemAttributes = ShopManager.instance.shoppingList[0];
		if ((bool)itemAttributes && (bool)itemAttributes.GetComponent<PhysGrabObject>() && SemiFunc.StatGetRunCurrency() - itemAttributes.value >= 0)
		{
			SemiFunc.StatSetRunCurrency(SemiFunc.StatGetRunCurrency() - itemAttributes.value);
			StatsManager.instance.ItemPurchase(itemAttributes.item.name);
			if (itemAttributes.item.itemType == SemiFunc.itemType.item_upgrade)
			{
				StatsManager.instance.AddItemsUpgradesPurchased(itemAttributes.item.name);
			}
			if (itemAttributes.item.itemType == SemiFunc.itemType.power_crystal)
			{
				StatsManager.instance.runStats["chargingStationChargeTotal"] += 17;
				if (StatsManager.instance.runStats["chargingStationChargeTotal"] > 100)
				{
					StatsManager.instance.runStats["chargingStationChargeTotal"] = 100;
				}
				Debug.Log("Charging station charge total: " + StatsManager.instance.runStats["chargingStationChargeTotal"]);
			}
			itemAttributes.GetComponent<PhysGrabObject>().DestroyPhysGrabObject();
			ShopManager.instance.shoppingList.RemoveAt(0);
		}
		SemiFunc.ShopUpdateCost();
	}

	private void DestroyAllPhysObjectsInShoppingList()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
		{
			if (player.playerDeathHead.inExtractionPoint)
			{
				float localPlayerHaulScore = player.playerDeathHead.GetLocalPlayerHaulScore(base.gameObject);
				if (localPlayerHaulScore > 0f)
				{
					ProgressionManager.instance.roundPointsSupport += 100f * localPlayerHaulScore;
				}
			}
			player.playerDeathHead.Revive();
		}
		List<ItemAttributes> list = new List<ItemAttributes>();
		foreach (ItemAttributes shopping in ShopManager.instance.shoppingList)
		{
			if (!shopping || !shopping.GetComponent<PhysGrabObject>() || SemiFunc.StatGetRunCurrency() - shopping.value < 0)
			{
				continue;
			}
			SemiFunc.StatSetRunCurrency(SemiFunc.StatGetRunCurrency() - shopping.GetComponent<ItemAttributes>().value);
			StatsManager.instance.ItemPurchase(shopping.item.name);
			if (shopping.item.itemType == SemiFunc.itemType.item_upgrade)
			{
				StatsManager.instance.AddItemsUpgradesPurchased(shopping.item.name);
			}
			if (shopping.item.itemType == SemiFunc.itemType.power_crystal)
			{
				StatsManager.instance.runStats["chargingStationChargeTotal"] += 17;
				if (StatsManager.instance.runStats["chargingStationChargeTotal"] > 100)
				{
					StatsManager.instance.runStats["chargingStationChargeTotal"] = 100;
				}
			}
			shopping.GetComponent<PhysGrabObject>().DestroyPhysGrabObject();
			list.Add(shopping);
		}
		foreach (ItemAttributes item in list)
		{
			ShopManager.instance.shoppingList.Remove(item);
		}
		SemiFunc.ShopUpdateCost();
	}

	private void DestroyAllPhysObjectsInHaulList()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		foreach (PlayerAvatar player in GameDirector.instance.PlayerList)
		{
			if (player.playerDeathHead.inExtractionPoint)
			{
				float localPlayerHaulScore = player.playerDeathHead.GetLocalPlayerHaulScore(base.gameObject);
				if (localPlayerHaulScore > 0f)
				{
					ProgressionManager.instance.roundPointsSupport += 100f * localPlayerHaulScore;
				}
			}
			player.playerDeathHead.Revive();
		}
		foreach (GameObject dollarHaul in RoundDirector.instance.dollarHaulList)
		{
			if ((bool)dollarHaul && (bool)dollarHaul.GetComponent<PhysGrabObject>())
			{
				ValuableObject component = dollarHaul.GetComponent<ValuableObject>();
				RoundDirector.instance.totalHaul += (int)component.dollarValueCurrent;
				float localPlayerHaulScore2 = component.GetLocalPlayerHaulScore(base.gameObject);
				if (localPlayerHaulScore2 > 0f)
				{
					ProgressionManager.instance.roundPointsHauling += component.dollarValueCurrent / 10f * localPlayerHaulScore2;
				}
				SpawnExtractingVisuals(dollarHaul.GetComponent<PhysGrabObject>());
				dollarHaul.GetComponent<PhysGrabObject>().DestroyPhysGrabObject();
			}
		}
		RoundDirector.instance.dollarHaulList.Clear();
		ExtractCosmeticWorldObject(_extractAll: true);
		foreach (ItemValuableBox item in new List<ItemValuableBox>(RoundDirector.instance.valuableBoxHaulList))
		{
			if ((bool)item)
			{
				RoundDirector.instance.totalHaul += (int)item.ExtractionValue;
				item.OnExtracted();
				PhysGrabObject component2 = item.GetComponent<PhysGrabObject>();
				if ((bool)component2)
				{
					SpawnExtractingVisuals(component2);
					component2.DestroyPhysGrabObject();
				}
			}
		}
		RoundDirector.instance.valuableBoxHaulList.Clear();
	}

	private bool ExtractCosmeticWorldObject(bool _extractAll)
	{
		foreach (CosmeticWorldObject cosmeticWorldObject in RoundDirector.instance.cosmeticWorldObjects)
		{
			if ((bool)cosmeticWorldObject && cosmeticWorldObject.inExtraction)
			{
				cosmeticWorldObject.Extract();
				if (!_extractAll)
				{
					return true;
				}
			}
		}
		return false;
	}

	private void SpawnExtractingVisuals(PhysGrabObject target)
	{
		if (!valuableExtractingPrefab || !target)
		{
			return;
		}
		MeshRenderer[] componentsInChildren = target.GetComponentsInChildren<MeshRenderer>();
		foreach (MeshRenderer meshRenderer in componentsInChildren)
		{
			MeshFilter component = meshRenderer.GetComponent<MeshFilter>();
			if ((bool)component)
			{
				ValuableExtracting component2 = Object.Instantiate(valuableExtractingPrefab, meshRenderer.transform.position, meshRenderer.transform.rotation).GetComponent<ValuableExtracting>();
				if ((bool)component2)
				{
					component2.Initialize(component.sharedMesh, meshRenderer.sharedMaterials, meshRenderer.transform.lossyScale, extractUpwardSpeed, extractRotationSpeed, extractMaxDistance);
				}
			}
		}
	}

	private void TubeScreenTextChange(string text, Color color, bool silent = false)
	{
		if (tubeScreenTextString != text && !silent)
		{
			soundActivate2.Play(base.transform.position);
		}
		tubeScreenTextString = text;
		tubeScreenChangeTimer = 0.2f;
		tubeScreenText.isRightToLeftText = false;
		tubeScreenText.color = Color.white;
		tubeScreenLight.color = Color.white;
		tubeScreenTextColor = color;
	}

	private void TubeScreenTextChangeLogic()
	{
		if (tubeScreenChangeTimer > 0f)
		{
			tubeScreenChangeTimer -= Time.deltaTime;
			if (thirtyFPSUpdate)
			{
				tubeScreenText.text = GlitchyText();
			}
			if (tubeScreenChangeTimer <= 0f)
			{
				tubeScreenText.text = tubeScreenTextString;
				tubeScreenText.color = tubeScreenTextColor;
				tubeScreenLight.color = tubeScreenTextColor;
				tubeScreenText.isRightToLeftText = (bool)LocalizationManager.instance.ActiveLocale && LocalizationManager.instance.ActiveLocale.RightToLeft;
			}
		}
	}

	private void ButtonToggle(bool _active)
	{
		if (buttonActive != _active)
		{
			if (buttonDenyCooldown > 0f)
			{
				buttonDenyCooldown = 0f;
			}
			if (_active)
			{
				button.material = buttonOriginalMaterial;
				buttonGrabObject.enabled = true;
				buttonLight.enabled = true;
			}
			else
			{
				button.material = buttonOff;
				buttonGrabObject.enabled = true;
				buttonLight.enabled = false;
			}
			if (currentState != State.Idle)
			{
				buttonGrabObject.enabled = false;
			}
			buttonActive = _active;
		}
	}

	[PunRPC]
	private void ButtonDenyRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			buttonDenyActive = true;
			buttonDenyLerp = 0f;
			GameDirector.instance.CameraImpact.ShakeDistance(5f, 3f, 8f, emojiScreen.transform.position, 0.1f);
			GameDirector.instance.CameraShake.ShakeDistance(5f, 3f, 8f, emojiScreen.transform.position, 0.1f);
			soundCancel.Play(base.transform.position);
			buttonLight.enabled = true;
			button.material = buttonDenyMaterial;
			buttonGrabObject.enabled = false;
			buttonDenyCooldown = 1f;
			PlayerAvatar playerAvatarScript = PlayerController.instance.playerAvatarScript;
			if (!playerAvatarScript.isDisabled && Vector3.Distance(playerAvatarScript.transform.position, base.transform.position) < 10f && TutorialDirector.instance.TutorialSettingCheck(DataDirector.Setting.TutorialOnlyOneExtraction, 1))
			{
				TutorialDirector.instance.ActivateTip("Only One Extraction", 2f, _interrupt: false);
			}
		}
	}

	internal void UpdateHaulTextShop()
	{
		if (SemiFunc.RunIsShop() && currentState == State.Active)
		{
			resetHaulText = false;
			HaulChecker();
		}
	}
}
