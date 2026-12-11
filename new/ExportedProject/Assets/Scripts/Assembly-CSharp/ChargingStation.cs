using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public class ChargingStation : MonoBehaviour
{
	public static ChargingStation instance;

	private int maxCrystals = 10;

	private int energyPerCrystal = 10;

	private PhotonView photonView;

	private Transform chargeBar;

	private Vector3 chargeBarMaxScale = Vector3.one;

	internal int chargeTotal = 100;

	private float chargeFloat = 1f;

	private float chargeScale = 1f;

	private float chargeScaleTarget = 1f;

	internal int chargeInt;

	public int chargeSegments = 40;

	private int chargeSegmentCurrent;

	private float batteryChargeCost;

	public AnimationCurve chargeCurve;

	private float chargeCurveTime;

	private Transform chargeArea;

	private float chargeAreaCheckTimer;

	private List<ItemBattery> itemsCharging = new List<ItemBattery>();

	private Transform lockedTransform;

	public Light barLight;

	public LocalizedAsset localizedFocusTruckIntro;

	public GameObject meshObject;

	private Material chargingStationEmissionMaterial;

	private bool isCharging;

	private Light light1;

	private Light light2;

	private float lightsFlickerOnTimer = -1f;

	private float lightsFlickerOffTimer = -1f;

	private List<Light> stationLights = new List<Light>();

	private List<float> stationLightMaxIntensities = new List<float>();

	public Sound soundStart;

	public Sound soundStop;

	public Sound soundLoop;

	public Transform crystalCylinder;

	public List<Transform> crystals = new List<Transform>();

	public ParticleSystem lightParticle;

	public ParticleSystem fireflyParticles;

	public ParticleSystem bitsParticles;

	public ParticleSystem chargeParticles;

	public Sound soundPowerCrystalBreak;

	private float crystalCooldown;

	public Item item;

	public GameObject subtleLight;

	public Transform chargeLaserMesh;

	public Transform laserPoint;

	public LineBetweenTwoPoints chargeLaser;

	public float chargeBeamScanDurationMax = 1f;

	public float chargeBeamScanDurationMin = 0.25f;

	public float chargeBeamIntroOutroFraction = 0.2f;

	public SpringQuaternion laserMeshTiltSpring = new SpringQuaternion
	{
		speed = 8f
	};

	public float laserMeshTiltMaxAngle = 5f;

	public AnimationCurve chargeLaserFlickerOnCurve;

	public AnimationCurve chargeLaserFlickerOffCurve;

	public AnimationCurve chargeLaserIntroBounceCurve;

	public AnimationCurve chargeLaserSettleBounceCurve;

	public float chargeLaserShakeAmount = 0.02f;

	public float chargeLaserBounceShakePosition = 0.1f;

	public float chargeLaserBounceShakeRotation = 8f;

	public float chargeLaserIntroBounceDuration = 0.35f;

	public float chargeLaserSettleBounceDuration = 0.35f;

	private Material chargeLaserMaterial;

	private Quaternion laserMeshBaseRotation = Quaternion.identity;

	private Vector3 chargeLaserBasePosition;

	private Vector3 meshTiltTargetWorld;

	private bool meshTiltTargetValid;

	private float chargeLaserFlickerOnTimer = -1f;

	private float chargeLaserFlickerOffTimer = -1f;

	private float chargeLaserIntroBounceTimer = -1f;

	private float chargeLaserSettleBounceTimer = -1f;

	private float chargeLaserShakeTimer;

	private Vector3 chargeLaserShakeFrom;

	private Vector3 chargeLaserShakeTo;

	private Vector3 chargeLaserShakeRotationFrom;

	private Vector3 chargeLaserShakeRotationTo;

	private Dictionary<ItemBattery, List<Collider>> scanColliders = new Dictionary<ItemBattery, List<Collider>>();

	private Dictionary<ItemBattery, int> scanColliderIndex = new Dictionary<ItemBattery, int>();

	private List<ItemBattery> scanOrder = new List<ItemBattery>();

	private int scanCursor;

	private Collider scanCurrentCollider;

	private ItemBattery scanCurrentItem;

	private float scanTimer;

	private float scanDuration = 1f;

	private bool scanLostTargetOutro;

	private int lastSentSegment = -1;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
	}

	private void Start()
	{
		batteryChargeCost = 1f / (float)energyPerCrystal / 100f;
		foreach (Transform item in crystalCylinder)
		{
			crystals.Add(item);
		}
		chargingStationEmissionMaterial = meshObject.GetComponent<Renderer>().material;
		chargeBar = base.transform.Find("Charge");
		if ((bool)chargeBar)
		{
			chargeBarMaxScale = chargeBar.localScale;
		}
		if ((bool)chargeLaser)
		{
			chargeLaser.SetColor(Color.yellow);
		}
		if ((bool)chargeLaserMesh)
		{
			laserMeshBaseRotation = chargeLaserMesh.localRotation;
			chargeLaserBasePosition = chargeLaserMesh.localPosition;
			Renderer component = chargeLaserMesh.GetComponent<Renderer>();
			if ((bool)component)
			{
				chargeLaserMaterial = component.material;
				chargeLaserMaterial.SetColor("_EmissionColor", Color.black);
			}
		}
		photonView = GetComponent<PhotonView>();
		chargeArea = base.transform.Find("Charge Area");
		lockedTransform = base.transform.Find("Locked");
		light1 = base.transform.Find("Light1").GetComponent<Light>();
		light2 = base.transform.Find("Light2").GetComponent<Light>();
		if (!SemiFunc.RunIsShop())
		{
			if ((bool)lockedTransform)
			{
				Object.Destroy(lockedTransform.gameObject);
			}
			SetupStationLights();
		}
		else
		{
			if ((bool)subtleLight)
			{
				Object.Destroy(subtleLight);
			}
			if ((bool)chargeArea)
			{
				Object.Destroy(chargeArea.gameObject);
			}
			if ((bool)chargeBar)
			{
				Object.Destroy(chargeBar.gameObject);
			}
			Object.Destroy(light1.gameObject);
			Object.Destroy(light2.gameObject);
		}
		chargeInt = SemiFunc.StatGetItemsPurchased("Item Power Crystal");
		int num = maxCrystals + 1;
		int num2 = Mathf.RoundToInt((float)(chargeInt * energyPerCrystal / maxCrystals) * (float)energyPerCrystal);
		StatsManager.instance.runStats.TryGetValue("chargingStationChargeTotal", out chargeTotal);
		if (chargeTotal > num2)
		{
			chargeTotal = num2;
		}
		StatsManager.instance.runStats["chargingStationChargeTotal"] = chargeTotal;
		int num3 = Mathf.Clamp(Mathf.CeilToInt((float)chargeTotal / (float)energyPerCrystal), 0, maxCrystals);
		while (crystals.Count > num3 && num > 0 && crystals.Count != 0)
		{
			if ((bool)crystals[0])
			{
				Object.Destroy(crystals[0].gameObject);
			}
			crystals.RemoveAt(0);
			num--;
		}
		chargeFloat = (float)chargeTotal / 100f;
		chargeSegmentCurrent = Mathf.RoundToInt(chargeFloat * (float)chargeSegments);
		if (chargeInt <= 0)
		{
			OutOfCrystalsShutdown();
		}
		chargeScale = chargeFloat;
		chargeScaleTarget = (float)chargeSegmentCurrent / (float)chargeSegments;
		if ((bool)chargeBar)
		{
			chargeBar.localScale = new Vector3(chargeScale * chargeBarMaxScale.x, chargeBarMaxScale.y, chargeBarMaxScale.z);
		}
		num = maxCrystals + 1;
		while (crystals.Count > chargeInt && num > 0 && crystals.Count != 0)
		{
			if ((bool)crystals[0])
			{
				Object.Destroy(crystals[0].gameObject);
			}
			crystals.RemoveAt(0);
			num--;
		}
		if (crystals.Count == 0)
		{
			OutOfCrystalsShutdown();
		}
		StartCoroutine(MissionText());
	}

	private void Update()
	{
		if (!SemiFunc.RunIsShop() && !RunManager.instance.levelIsShop)
		{
			if (chargeTotal <= 0)
			{
				CrystalsItShouldHave();
			}
			chargeScaleTarget = (float)chargeSegmentCurrent / (float)chargeSegments;
			soundLoop.PlayLoop(isCharging, 2f, 2f);
			UpdateItemsInRange();
			AnimateChargeBar();
			ChargingEffects();
			UpdateChargeBeam();
			UpdateLaserMeshTilt();
			UpdateLaserMeshEmission();
			if (isCharging && crystals.Count > 0)
			{
				float value = 0.5f + Mathf.PingPong(Time.time * 5f, 0.5f);
				Color value2 = Color.yellow * Mathf.LinearToGammaSpace(value);
				chargingStationEmissionMaterial.SetColor("_EmissionColor", value2);
			}
			else
			{
				chargingStationEmissionMaterial.SetColor("_EmissionColor", Color.black);
			}
			UpdateStationLights();
			if (SemiFunc.IsMasterClientOrSingleplayer() && !RunManager.instance.restarting)
			{
				ChargeAreaCheck();
				chargeSegmentCurrent = Mathf.RoundToInt(chargeFloat * (float)chargeSegments);
			}
		}
	}

	private void StopCharge()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("StopChargeRPC", RpcTarget.All);
			}
			else
			{
				StopChargeRPC();
			}
		}
	}

	[PunRPC]
	public void StopChargeRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			soundStop.Play(base.transform.position);
			isCharging = false;
			chargeLaserFlickerOffTimer = 0f;
			chargeLaserFlickerOnTimer = -1f;
			chargeLaserSettleBounceTimer = 0f;
			chargeLaserIntroBounceTimer = -1f;
			lightsFlickerOffTimer = 0f;
			lightsFlickerOnTimer = -1f;
		}
	}

	private void StartCharge()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("StartChargeRPC", RpcTarget.All);
			}
			else
			{
				StartChargeRPC();
			}
		}
	}

	[PunRPC]
	public void StartChargeRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			soundStart.Play(base.transform.position);
			isCharging = true;
			chargeLaserFlickerOnTimer = 0f;
			chargeLaserFlickerOffTimer = -1f;
			chargeLaserIntroBounceTimer = 0f;
			chargeLaserSettleBounceTimer = -1f;
			lightsFlickerOnTimer = 0f;
			lightsFlickerOffTimer = -1f;
		}
	}

	private void SetupStationLights()
	{
		if ((bool)barLight)
		{
			AddStationLight(barLight);
		}
		if ((bool)light1)
		{
			AddStationLight(light1);
		}
		if ((bool)light2)
		{
			AddStationLight(light2);
		}
		if ((bool)subtleLight)
		{
			Light component = subtleLight.GetComponent<Light>();
			if ((bool)component)
			{
				AddStationLight(component);
			}
		}
	}

	private void AddStationLight(Light _light)
	{
		stationLights.Add(_light);
		stationLightMaxIntensities.Add(_light.intensity);
		_light.intensity = 0f;
		_light.enabled = false;
	}

	private void UpdateStationLights()
	{
		bool flag = isCharging && crystals.Count > 0;
		float num = 0f;
		bool flag2 = false;
		if (lightsFlickerOnTimer >= 0f)
		{
			lightsFlickerOnTimer += Time.deltaTime;
			float num2 = Mathf.Clamp01(lightsFlickerOnTimer / 0.2f);
			num = chargeLaserFlickerOnCurve.Evaluate(num2);
			flag2 = flag;
			if (num2 >= 1f)
			{
				lightsFlickerOnTimer = -1f;
			}
		}
		else if (lightsFlickerOffTimer >= 0f)
		{
			lightsFlickerOffTimer += Time.deltaTime;
			float t = chargeCurve.Evaluate(lightsFlickerOffTimer);
			num = Mathf.Lerp(1f, 0f, t);
			flag2 = num > 0f;
			if (lightsFlickerOffTimer >= 1f)
			{
				lightsFlickerOffTimer = -1f;
				num = 0f;
				flag2 = false;
			}
		}
		else if (flag)
		{
			num = 1f;
			flag2 = true;
		}
		for (int i = 0; i < stationLights.Count; i++)
		{
			Light light = stationLights[i];
			if ((bool)light)
			{
				light.enabled = flag2;
				light.intensity = num * stationLightMaxIntensities[i];
			}
		}
	}

	private void OutOfCrystalsShutdown()
	{
		chargingStationEmissionMaterial.SetColor("_EmissionColor", Color.black);
		if (isCharging && lightsFlickerOffTimer < 0f)
		{
			lightsFlickerOffTimer = 0f;
			lightsFlickerOnTimer = -1f;
		}
		if ((bool)subtleLight)
		{
			Color color = new Color(0.1f, 0.1f, 0.2f);
			subtleLight.GetComponent<Light>().color = color;
		}
	}

	public IEnumerator MissionText()
	{
		while (LevelGenerator.Instance.Generated)
		{
			yield return new WaitForSeconds(0.1f);
		}
		yield return new WaitForSeconds(2f);
		if (SemiFunc.RunIsLobby())
		{
			SemiFunc.UIFocusText(localizedFocusTruckIntro?.GetLocalizedString() ?? "Enjoy the ride, recharge stuff and GEAR UP!", Color.white, AssetManager.instance.colorYellow);
		}
	}

	private void CrystalsItShouldHave()
	{
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			int num = Mathf.Clamp(Mathf.CeilToInt((float)chargeTotal / (float)energyPerCrystal), 0, maxCrystals);
			if (crystals.Count > num)
			{
				DestroyCrystal();
			}
		}
	}

	private void UpdateItemsInRange()
	{
		if (!chargeArea)
		{
			return;
		}
		chargeAreaCheckTimer += Time.deltaTime;
		if (chargeAreaCheckTimer < 0.5f)
		{
			return;
		}
		chargeAreaCheckTimer = 0f;
		Collider[] array = Physics.OverlapBox(chargeArea.position, chargeArea.lossyScale / 2f, chargeArea.rotation, SemiFunc.LayerMaskGetPhysGrabObject());
		itemsCharging.Clear();
		Collider[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			ItemBattery componentInParent = array2[i].GetComponentInParent<ItemBattery>();
			if ((bool)componentInParent && componentInParent.batteryLife < 100f && !itemsCharging.Contains(componentInParent))
			{
				itemsCharging.Add(componentInParent);
			}
		}
	}

	private void ChargeAreaCheck()
	{
		if (SemiFunc.RunIsShop() || RunManager.instance.levelIsShop)
		{
			return;
		}
		if (chargeFloat <= 0f)
		{
			if (isCharging)
			{
				StopCharge();
			}
			return;
		}
		float num = ChargeItems();
		if (num > 0f)
		{
			if (!isCharging)
			{
				StartCharge();
			}
			StatsManager.instance.runStats["chargingStationCharge"] = chargeInt;
			StatsManager.instance.runStats["chargingStationChargeTotal"] = chargeTotal;
		}
		if (isCharging)
		{
			CrystalsItShouldHave();
		}
		int num2 = Mathf.CeilToInt(chargeFloat * (float)chargeSegments);
		if (SemiFunc.IsMasterClient() && num2 != lastSentSegment)
		{
			lastSentSegment = num2;
			PhotonNetwork.RemoveBufferedRPCs(photonView.ViewID, "ChargingStationSegmentChangedRPC");
			photonView.RPC("ChargingStationSegmentChangedRPC", RpcTarget.AllBuffered, (byte)num2);
		}
		if (num <= 0f && isCharging)
		{
			StopCharge();
		}
	}

	private float ChargeItems()
	{
		float num = 0f;
		foreach (ItemBattery item in itemsCharging)
		{
			if (chargeFloat <= 0f)
			{
				break;
			}
			if ((bool)item && !(item.batteryLife >= 100f))
			{
				float amount = Mathf.Min(20f * Time.deltaTime, chargeFloat / batteryChargeCost);
				amount = item.ReceiveCharge(amount);
				chargeFloat = Mathf.Max(0f, chargeFloat - amount * batteryChargeCost);
				num += amount;
			}
		}
		chargeTotal = Mathf.Clamp((int)(chargeFloat * 100f), 0, 100);
		return num;
	}

	[PunRPC]
	private void ChargingStationSegmentChangedRPC(byte segment, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			chargeSegmentCurrent = segment;
			if (!SemiFunc.IsMasterClientOrSingleplayer())
			{
				chargeFloat = (float)(int)segment / (float)chargeSegments;
				chargeTotal = Mathf.RoundToInt(chargeFloat * 100f);
			}
			lastSentSegment = segment;
		}
	}

	private void ChargingEffects()
	{
		if ((bool)chargeParticles)
		{
			if (isCharging && !chargeParticles.isPlaying)
			{
				chargeParticles.Play(withChildren: true);
			}
			else if (!isCharging && chargeParticles.isPlaying)
			{
				chargeParticles.Stop();
			}
		}
		if (isCharging)
		{
			TutorialDirector.instance.playerUsedChargingStation = true;
			crystalCylinder.localRotation = Quaternion.Euler(90f, 0f, Mathf.PingPong(Time.time * 150f, 5f) - 2.5f);
			int num = 0;
			foreach (Transform crystal in crystals)
			{
				if ((bool)crystal)
				{
					num++;
					float value = 0.1f + Mathf.PingPong((Time.time + (float)num) * 5f, 1f);
					Color value2 = Color.yellow * Mathf.LinearToGammaSpace(value);
					crystal.GetComponent<Renderer>().material.SetColor("_EmissionColor", value2);
				}
			}
			crystalCooldown = 0f;
			return;
		}
		crystalCylinder.localRotation = Quaternion.Euler(90f, 0f, 0f);
		foreach (Transform crystal2 in crystals)
		{
			if ((bool)crystal2)
			{
				crystalCooldown += Time.deltaTime * 0.5f;
				float num2 = chargeCurve.Evaluate(crystalCooldown);
				float value3 = Mathf.Lerp(1f, 0.1f, num2);
				Color value4 = Color.yellow * Mathf.LinearToGammaSpace(value3);
				crystal2.GetComponent<Renderer>().material.SetColor("_EmissionColor", value4);
				crystalCylinder.localRotation = Quaternion.Euler(90f, 0f, (Mathf.PingPong(Time.time * 250f, 10f) - 5f) * (1f - num2));
			}
		}
	}

	private void UpdateChargeBeam()
	{
		if (!chargeLaser)
		{
			return;
		}
		SyncScanEntries();
		if (scanOrder.Count > 0)
		{
			scanDuration = Mathf.Clamp(1f / (float)scanOrder.Count, chargeBeamScanDurationMin, chargeBeamScanDurationMax);
		}
		bool flag = (bool)scanCurrentItem && !scanColliders.ContainsKey(scanCurrentItem);
		bool flag2 = (bool)scanCurrentItem && scanCurrentCollider == null;
		bool flag3 = !isCharging && (scanCurrentCollider != null || scanCurrentItem != null);
		if (!scanLostTargetOutro && (flag | flag2 | flag3))
		{
			scanLostTargetOutro = true;
			scanCurrentCollider = null;
			scanCurrentItem = null;
			scanTimer = 0f;
		}
		scanTimer += Time.deltaTime;
		if (scanLostTargetOutro)
		{
			meshTiltTargetValid = false;
			float num = Mathf.Max(scanDuration * chargeBeamIntroOutroFraction, 0.1f);
			if (scanTimer >= num)
			{
				scanLostTargetOutro = false;
				scanTimer = 0f;
				if (isCharging && scanOrder.Count > 0)
				{
					AdvanceScan();
				}
			}
			return;
		}
		if (!isCharging || scanOrder.Count == 0)
		{
			scanCurrentCollider = null;
			scanCurrentItem = null;
			scanTimer = 0f;
			meshTiltTargetValid = false;
			return;
		}
		if (!scanCurrentCollider)
		{
			AdvanceScan();
			scanTimer = 0f;
		}
		if (scanTimer >= scanDuration)
		{
			AdvanceScan();
			scanTimer = 0f;
		}
		if (!scanCurrentCollider)
		{
			meshTiltTargetValid = false;
			return;
		}
		float num2 = Mathf.Clamp01(scanTimer / scanDuration);
		float num3 = 1f - chargeBeamIntroOutroFraction;
		Vector3 point = (meshTiltTargetWorld = PhysGrabScanPoint.Get(scanCurrentCollider, num2));
		meshTiltTargetValid = true;
		if (num2 < num3)
		{
			Vector3 point2 = (laserPoint ? laserPoint.position : base.transform.position);
			chargeLaser.DrawLineAnimated(point2, point);
		}
	}

	private void UpdateLaserMeshEmission()
	{
		if (!chargeLaserMaterial)
		{
			return;
		}
		float value = 0f;
		if (chargeLaserFlickerOnTimer >= 0f)
		{
			chargeLaserFlickerOnTimer += Time.deltaTime;
			float num = Mathf.Clamp01(chargeLaserFlickerOnTimer / 0.2f);
			value = chargeLaserFlickerOnCurve.Evaluate(num);
			if (num >= 1f)
			{
				chargeLaserFlickerOnTimer = -1f;
			}
		}
		else if (chargeLaserFlickerOffTimer >= 0f)
		{
			chargeLaserFlickerOffTimer += Time.deltaTime;
			float num2 = Mathf.Clamp01(chargeLaserFlickerOffTimer / 0.5f);
			value = 1f - chargeLaserFlickerOffCurve.Evaluate(num2);
			if (num2 >= 1f)
			{
				chargeLaserFlickerOffTimer = -1f;
			}
		}
		else if (isCharging)
		{
			value = 0.5f + Mathf.PingPong(Time.time * 5f, 0.5f);
		}
		Color value2 = Color.yellow * Mathf.LinearToGammaSpace(value);
		chargeLaserMaterial.SetColor("_EmissionColor", value2);
	}

	private void UpdateLaserMeshTilt()
	{
		if (!chargeLaserMesh)
		{
			return;
		}
		float num = 0f;
		if (chargeLaserIntroBounceTimer >= 0f)
		{
			chargeLaserIntroBounceTimer += Time.deltaTime;
			float num2 = chargeLaserIntroBounceTimer / chargeLaserIntroBounceDuration;
			if (num2 >= 1f)
			{
				chargeLaserIntroBounceTimer = -1f;
			}
			else
			{
				num = chargeLaserIntroBounceCurve.Evaluate(num2);
			}
		}
		float num3 = 0f;
		if (chargeLaserSettleBounceTimer >= 0f)
		{
			chargeLaserSettleBounceTimer += Time.deltaTime;
			float num4 = chargeLaserSettleBounceTimer / chargeLaserSettleBounceDuration;
			if (num4 >= 1f)
			{
				chargeLaserSettleBounceTimer = -1f;
			}
			else
			{
				num3 = 1f - chargeLaserSettleBounceCurve.Evaluate(num4);
			}
		}
		float num5 = Mathf.Max(num, num3);
		Vector3 vector = Vector3.zero;
		Vector3 euler = Vector3.zero;
		if (isCharging || num5 > 0f)
		{
			float num6 = 1f / 24f;
			chargeLaserShakeTimer += Time.deltaTime;
			if (chargeLaserShakeTimer >= num6)
			{
				chargeLaserShakeTimer -= num6;
				float num7 = chargeLaserShakeAmount + num5 * chargeLaserBounceShakePosition;
				float num8 = num5 * chargeLaserBounceShakeRotation;
				chargeLaserShakeFrom = chargeLaserShakeTo;
				chargeLaserShakeTo = Random.insideUnitSphere * num7;
				chargeLaserShakeRotationFrom = chargeLaserShakeRotationTo;
				chargeLaserShakeRotationTo = Random.insideUnitSphere * num8;
			}
			float t = Mathf.Clamp01(chargeLaserShakeTimer / num6);
			vector = Vector3.Lerp(chargeLaserShakeFrom, chargeLaserShakeTo, t);
			euler = Vector3.Lerp(chargeLaserShakeRotationFrom, chargeLaserShakeRotationTo, t);
		}
		Quaternion targetRotation = laserMeshBaseRotation;
		if (meshTiltTargetValid)
		{
			Transform parent = chargeLaserMesh.parent;
			Vector3 normalized = ((parent ? parent.InverseTransformPoint(meshTiltTargetWorld) : meshTiltTargetWorld) - chargeLaserBasePosition).normalized;
			if (normalized.sqrMagnitude > 0.0001f)
			{
				Quaternion to = Quaternion.FromToRotation(laserMeshBaseRotation * Vector3.down, normalized) * laserMeshBaseRotation;
				targetRotation = Quaternion.RotateTowards(laserMeshBaseRotation, to, laserMeshTiltMaxAngle);
			}
		}
		Quaternion quaternion = SemiFunc.SpringQuaternionGet(laserMeshTiltSpring, targetRotation);
		chargeLaserMesh.localPosition = chargeLaserBasePosition + vector;
		chargeLaserMesh.localRotation = quaternion * Quaternion.Euler(euler);
	}

	private void SyncScanEntries()
	{
		for (int num = scanOrder.Count - 1; num >= 0; num--)
		{
			ItemBattery itemBattery = scanOrder[num];
			if (!itemBattery || !itemsCharging.Contains(itemBattery))
			{
				scanColliders.Remove(itemBattery);
				scanColliderIndex.Remove(itemBattery);
				scanOrder.RemoveAt(num);
				if (scanCursor > num)
				{
					scanCursor--;
				}
			}
		}
		foreach (ItemBattery item in itemsCharging)
		{
			if ((bool)item && !scanColliders.ContainsKey(item))
			{
				List<Collider> list = BuildColliderList(item);
				ShuffleList(list);
				scanColliders[item] = list;
				scanColliderIndex[item] = 0;
				scanOrder.Add(item);
			}
		}
	}

	private void AdvanceScan()
	{
		if (scanOrder.Count == 0)
		{
			scanCurrentCollider = null;
			scanCurrentItem = null;
			return;
		}
		for (int i = 0; i < scanOrder.Count; i++)
		{
			if (scanCursor >= scanOrder.Count)
			{
				scanCursor = 0;
			}
			ItemBattery itemBattery = scanOrder[scanCursor];
			scanCursor = (scanCursor + 1) % scanOrder.Count;
			if ((bool)itemBattery && scanColliders.TryGetValue(itemBattery, out var value) && value.Count != 0)
			{
				int num = scanColliderIndex[itemBattery] % value.Count;
				Collider collider = value[num];
				scanColliderIndex[itemBattery] = (num + 1) % value.Count;
				if ((bool)collider)
				{
					scanCurrentCollider = collider;
					scanCurrentItem = itemBattery;
					return;
				}
			}
		}
		scanCurrentCollider = null;
		scanCurrentItem = null;
	}

	private List<Collider> BuildColliderList(ItemBattery _item)
	{
		List<Collider> list = new List<Collider>();
		Collider[] componentsInChildren = _item.GetComponentsInChildren<Collider>();
		foreach (Collider collider in componentsInChildren)
		{
			if ((bool)collider && collider.enabled && collider.gameObject.activeInHierarchy && !collider.isTrigger && (collider is BoxCollider || collider is SphereCollider || collider is CapsuleCollider))
			{
				list.Add(collider);
			}
		}
		return list;
	}

	private void ShuffleList<T>(List<T> _list)
	{
		for (int num = _list.Count - 1; num > 0; num--)
		{
			int num2 = Random.Range(0, num + 1);
			int index = num;
			int index2 = num2;
			T val = _list[num2];
			T val2 = _list[num];
			T val3 = (_list[index] = val);
			val3 = (_list[index2] = val2);
		}
	}

	private void AnimateChargeBar()
	{
		if ((bool)chargeBar && !Mathf.Approximately(chargeScale, chargeScaleTarget))
		{
			chargeCurveTime += Time.deltaTime;
			chargeScale = Mathf.Lerp(chargeScale, chargeScaleTarget, chargeCurve.Evaluate(chargeCurveTime));
			chargeBar.localScale = new Vector3(chargeScale * chargeBarMaxScale.x, chargeBarMaxScale.y, chargeBarMaxScale.z);
		}
	}

	private void DestroyCrystal()
	{
		if (crystals.Count >= 1 && SemiFunc.IsMasterClientOrSingleplayer())
		{
			if (SemiFunc.IsMultiplayer())
			{
				photonView.RPC("ChargingStationCrystalBrokenRPC", RpcTarget.AllBuffered);
			}
			else
			{
				ChargingStationCrystalBrokenRPC();
			}
		}
	}

	[PunRPC]
	private void ChargingStationCrystalBrokenRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (!SemiFunc.MasterOnlyRPC(_info))
		{
			return;
		}
		chargeInt = Mathf.Max(chargeInt - 1, 0);
		StatsManager.instance.runStats["chargingStationCharge"] = chargeInt;
		StatsManager.instance.SetItemPurchase(item, StatsManager.instance.GetItemPurchased(item) - 1);
		if (crystals.Count != 0)
		{
			Transform transform = crystals[0];
			Vector3 position = Vector3.zero;
			if ((bool)transform)
			{
				position = transform.position + transform.up * 0.1f;
				lightParticle.transform.position = position;
				fireflyParticles.transform.position = position;
				bitsParticles.transform.position = position;
			}
			lightParticle.Play();
			fireflyParticles.Play();
			bitsParticles.Play();
			crystals.RemoveAt(0);
			if ((bool)transform)
			{
				soundPowerCrystalBreak.Play(position);
				Object.Destroy(transform.gameObject);
			}
			if (crystals.Count == 0)
			{
				OutOfCrystalsShutdown();
			}
		}
	}
}
