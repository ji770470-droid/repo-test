using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public class ValuableDirector : MonoBehaviour
{
	public enum ValuableDebug
	{
		Normal = 0,
		All = 1,
		None = 2
	}

	public enum CosmeticWorldObjectDebug
	{
		Normal = 0,
		All = 1,
		None = 2
	}

	private enum VolumeSetupState
	{
		Idle = 0,
		Running = 1,
		Ready = 2,
		Cancelled = 3
	}

	[Serializable]
	public class CosmeticWorldObjectSetup
	{
		public PrefabRef prefab;

		public ValuableVolume.Type volume;

		public SemiFunc.Rarity rarity;

		public AnimationCurve chanceCurve;
	}

	public static ValuableDirector instance;

	private PhotonView PhotonView;

	internal ValuableDebug valuableDebug;

	internal CosmeticWorldObjectDebug cosmeticWorldObjectDebug;

	internal bool setupComplete;

	internal bool valuablesSpawned;

	private VolumeSetupState volumeSetupState;

	private const double volumeSetupFrameBudget = 0.004;

	private const double spawnFrameTime = 0.002;

	private List<Player> valuableSpawnPlayerReadyList = new List<Player>();

	internal int valuableSpawnPlayerReady;

	internal int valuableSpawnAmount;

	internal int valuableTargetAmount = -1;

	private List<Player> switchSetupPlayerReadyList = new List<Player>();

	internal int switchSetupPlayerReady;

	internal string resourcePath = "Valuables/";

	public AnimationCurve totalMaxValueCurve1;

	public AnimationCurve totalMaxValueCurve2;

	private float totalMaxValue;

	private float totalCurrentValue;

	private int totalMaxAmount = 50;

	[Space(20f)]
	public AnimationCurve tinyMaxAmountCurve1;

	public AnimationCurve tinyMaxAmountCurve2;

	public int tinyChance;

	private int tinyMaxAmount;

	internal string tinyPath = "01 Tiny";

	private List<PrefabRef> tinyValuables = new List<PrefabRef>();

	private List<ValuableVolume> tinyVolumes = new List<ValuableVolume>();

	[Space]
	public AnimationCurve smallMaxAmountCurve1;

	public AnimationCurve smallMaxAmountCurve2;

	public int smallChance;

	private int smallMaxAmount;

	internal string smallPath = "02 Small";

	private List<PrefabRef> smallValuables = new List<PrefabRef>();

	private List<ValuableVolume> smallVolumes = new List<ValuableVolume>();

	[Space]
	public AnimationCurve mediumMaxAmountCurve1;

	public AnimationCurve mediumMaxAmountCurve2;

	public int mediumChance;

	private int mediumMaxAmount;

	internal string mediumPath = "03 Medium";

	private List<PrefabRef> mediumValuables = new List<PrefabRef>();

	private List<ValuableVolume> mediumVolumes = new List<ValuableVolume>();

	[Space]
	public AnimationCurve bigMaxAmountCurve1;

	public AnimationCurve bigMaxAmountCurve2;

	public int bigChance;

	private int bigMaxAmount;

	internal string bigPath = "04 Big";

	private List<PrefabRef> bigValuables = new List<PrefabRef>();

	private List<ValuableVolume> bigVolumes = new List<ValuableVolume>();

	[Space]
	public AnimationCurve wideMaxAmountCurve1;

	public AnimationCurve wideMaxAmountCurve2;

	public int wideChance;

	private int wideMaxAmount;

	internal string widePath = "05 Wide";

	private List<PrefabRef> wideValuables = new List<PrefabRef>();

	private List<ValuableVolume> wideVolumes = new List<ValuableVolume>();

	[Space]
	public AnimationCurve tallMaxAmountCurve1;

	public AnimationCurve tallMaxAmountCurve2;

	public int tallChance;

	private int tallMaxAmount;

	internal string tallPath = "06 Tall";

	private List<PrefabRef> tallValuables = new List<PrefabRef>();

	private List<ValuableVolume> tallVolumes = new List<ValuableVolume>();

	[Space]
	public AnimationCurve veryTallMaxAmountCurve1;

	public AnimationCurve veryTallMaxAmountCurve2;

	public int veryTallChance;

	private int veryTallMaxAmount;

	internal string veryTallPath = "07 Very Tall";

	private List<PrefabRef> veryTallValuables = new List<PrefabRef>();

	private List<ValuableVolume> veryTallVolumes = new List<ValuableVolume>();

	[Space(20f)]
	public List<ValuableObject> valuableList = new List<ValuableObject>();

	public AnimationCurve cosmeticWorldObjectsSpawnCurve;

	public int cosmeticWorldObjectsLevelLoop;

	public int cosmeticWorldObjectsLevelLoopsMax;

	[Space]
	public List<CosmeticWorldObjectSetup> cosmeticWorldObjectSetups;

	private List<Player> cosmeticWorldObjectSpawnPlayerReadyList = new List<Player>();

	internal int cosmeticWorldObjectSpawnPlayerReady;

	internal int cosmeticWorldObjectSpawnAmount;

	internal int cosmeticWorldObjectTargetAmount = -1;

	private float softLockCheckTimer;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
		PhotonView = GetComponent<PhotonView>();
	}

	private void Start()
	{
		if (SemiFunc.IsMultiplayer() && !SemiFunc.IsMasterClient())
		{
			StartCoroutine(SetupClient());
		}
		if (SemiFunc.IsMasterClientOrSingleplayer())
		{
			StartCoroutine(SoftLockLogic());
		}
	}

	private IEnumerator SoftLockLogic()
	{
		if (!LevelGenerator.Instance.Generated)
		{
			yield return new WaitForSeconds(0.1f);
		}
		while (true)
		{
			yield return new WaitForSeconds(5f);
			if (!SoftLockExtractionCheck())
			{
				continue;
			}
			float _totalValue = 0f;
			List<ValuableObject> list = UnityEngine.Object.FindObjectsByType<ValuableObject>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).ToList();
			foreach (ValuableObject item in list)
			{
				if ((bool)item && (!item.physGrabObject || !item.physGrabObject.dead))
				{
					_totalValue += item.dollarValueCurrent;
					yield return null;
				}
			}
			if (!(_totalValue < (float)RoundDirector.instance.extractionHaulGoal))
			{
				continue;
			}
			float _spawnTargetValue = (float)RoundDirector.instance.extractionHaulGoal - _totalValue;
			List<ValuableVolume> _valuableVolumes = UnityEngine.Object.FindObjectsByType<ValuableVolume>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).ToList();
			_valuableVolumes = _valuableVolumes.FindAll((ValuableVolume x) => x.VolumeType <= ValuableVolume.Type.Big);
			if (_valuableVolumes.Count <= 0)
			{
				continue;
			}
			int _volumeIndex = 0;
			while (_spawnTargetValue > 0f && SoftLockExtractionCheck())
			{
				ValuableVolume valuableVolume = _valuableVolumes[_volumeIndex];
				if ((bool)valuableVolume)
				{
					bool flag = false;
					foreach (PlayerAvatar item2 in SemiFunc.PlayerGetList())
					{
						if ((bool)item2 && Vector3.Distance(item2.transform.position, valuableVolume.transform.position) < 20f)
						{
							flag = true;
							break;
						}
					}
					if (!flag && valuableVolume.OverlapBoxCheck(SemiFunc.LayerMaskGetPhysGrabObject()).Length == 0)
					{
						PrefabRef prefabRef = null;
						switch (valuableVolume.VolumeType)
						{
						case ValuableVolume.Type.Tiny:
							if (tinyValuables.Count > 0)
							{
								prefabRef = tinyValuables[UnityEngine.Random.Range(0, tinyValuables.Count)];
							}
							break;
						case ValuableVolume.Type.Small:
							if (smallValuables.Count > 0)
							{
								prefabRef = smallValuables[UnityEngine.Random.Range(0, smallValuables.Count)];
							}
							break;
						case ValuableVolume.Type.Medium:
							if (mediumValuables.Count > 0)
							{
								prefabRef = mediumValuables[UnityEngine.Random.Range(0, mediumValuables.Count)];
							}
							break;
						case ValuableVolume.Type.Big:
							if (bigValuables.Count > 0)
							{
								prefabRef = bigValuables[UnityEngine.Random.Range(0, bigValuables.Count)];
							}
							break;
						}
						if (prefabRef != null)
						{
							ValuableObject valuableObject = SpawnValuable(prefabRef, valuableVolume);
							if (!valuableObject)
							{
								break;
							}
							_spawnTargetValue -= valuableObject.dollarValueCurrent;
						}
					}
				}
				yield return new WaitForSeconds(0.1f);
				_volumeIndex++;
				if (_volumeIndex >= _valuableVolumes.Count)
				{
					_volumeIndex = 0;
				}
			}
		}
	}

	private bool SoftLockExtractionCheck()
	{
		if (valuableDebug == ValuableDebug.Normal && RoundDirector.instance.extractionPointActive && (bool)RoundDirector.instance.extractionPointCurrent && RoundDirector.instance.extractionPointCurrent.currentState == ExtractionPoint.State.Active)
		{
			return true;
		}
		return false;
	}

	public IEnumerator SetupClient()
	{
		while (valuableTargetAmount == -1)
		{
			yield return new WaitForSeconds(0.1f);
		}
		while (valuableSpawnAmount < valuableTargetAmount)
		{
			yield return new WaitForSeconds(0.1f);
		}
		PhotonView.RPC("PlayerReadyValuableRPC", RpcTarget.MasterClient);
		while (cosmeticWorldObjectTargetAmount == -1)
		{
			yield return new WaitForSeconds(0.1f);
		}
		while (cosmeticWorldObjectSpawnAmount < cosmeticWorldObjectTargetAmount)
		{
			yield return new WaitForSeconds(0.1f);
		}
		PhotonView.RPC("PlayerReadyCosmeticWorldObjectRPC", RpcTarget.MasterClient);
	}

	public IEnumerator SetupHost()
	{
		if (SemiFunc.RunGetDifficultyMultiplier2() > 0f && !SemiFunc.RunIsArena())
		{
			float time = SemiFunc.RunGetDifficultyMultiplier2();
			totalMaxValue = Mathf.RoundToInt(totalMaxValueCurve2.Evaluate(time));
			tinyMaxAmount = Mathf.RoundToInt(tinyMaxAmountCurve2.Evaluate(time));
			smallMaxAmount = Mathf.RoundToInt(smallMaxAmountCurve2.Evaluate(time));
			mediumMaxAmount = Mathf.RoundToInt(mediumMaxAmountCurve2.Evaluate(time));
			bigMaxAmount = Mathf.RoundToInt(bigMaxAmountCurve2.Evaluate(time));
			wideMaxAmount = Mathf.RoundToInt(wideMaxAmountCurve2.Evaluate(time));
			tallMaxAmount = Mathf.RoundToInt(tallMaxAmountCurve2.Evaluate(time));
			veryTallMaxAmount = Mathf.RoundToInt(veryTallMaxAmountCurve2.Evaluate(time));
		}
		else
		{
			float time2 = SemiFunc.RunGetDifficultyMultiplier1();
			if (SemiFunc.RunIsArena())
			{
				time2 = 0.75f;
			}
			totalMaxValue = Mathf.RoundToInt(totalMaxValueCurve1.Evaluate(time2));
			tinyMaxAmount = Mathf.RoundToInt(tinyMaxAmountCurve1.Evaluate(time2));
			smallMaxAmount = Mathf.RoundToInt(smallMaxAmountCurve1.Evaluate(time2));
			mediumMaxAmount = Mathf.RoundToInt(mediumMaxAmountCurve1.Evaluate(time2));
			bigMaxAmount = Mathf.RoundToInt(bigMaxAmountCurve1.Evaluate(time2));
			wideMaxAmount = Mathf.RoundToInt(wideMaxAmountCurve1.Evaluate(time2));
			tallMaxAmount = Mathf.RoundToInt(tallMaxAmountCurve1.Evaluate(time2));
			veryTallMaxAmount = Mathf.RoundToInt(veryTallMaxAmountCurve1.Evaluate(time2));
		}
		if (SemiFunc.RunIsArena())
		{
			totalMaxAmount /= 2;
			tinyMaxAmount /= 3;
			smallMaxAmount /= 3;
			mediumMaxAmount /= 3;
			bigMaxAmount /= 3;
			wideMaxAmount /= 2;
			tallMaxAmount /= 2;
			veryTallMaxAmount /= 2;
		}
		foreach (LevelValuables valuablePreset in LevelGenerator.Instance.Level.ValuablePresets)
		{
			tinyValuables.AddRange(valuablePreset.tiny);
			smallValuables.AddRange(valuablePreset.small);
			mediumValuables.AddRange(valuablePreset.medium);
			bigValuables.AddRange(valuablePreset.big);
			wideValuables.AddRange(valuablePreset.wide);
			tallValuables.AddRange(valuablePreset.tall);
			veryTallValuables.AddRange(valuablePreset.veryTall);
		}
		if ((bool)GameManager.instance && GameManager.instance.IsWIPActive(DebugCommandHandler.WIPTypes.Valuable))
		{
			tinyValuables = GetPossibleValuables(tinyValuables);
			smallValuables = GetPossibleValuables(smallValuables);
			mediumValuables = GetPossibleValuables(mediumValuables);
			bigValuables = GetPossibleValuables(bigValuables);
			wideValuables = GetPossibleValuables(wideValuables);
			tallValuables = GetPossibleValuables(tallValuables);
			veryTallValuables = GetPossibleValuables(veryTallValuables);
		}
		List<ValuableVolume> list = UnityEngine.Object.FindObjectsByType<ValuableVolume>(FindObjectsSortMode.None).ToList();
		tinyVolumes = list.FindAll((ValuableVolume x) => x.VolumeType == ValuableVolume.Type.Tiny);
		tinyVolumes.Shuffle();
		smallVolumes = list.FindAll((ValuableVolume x) => x.VolumeType == ValuableVolume.Type.Small);
		smallVolumes.Shuffle();
		mediumVolumes = list.FindAll((ValuableVolume x) => x.VolumeType == ValuableVolume.Type.Medium);
		mediumVolumes.Shuffle();
		bigVolumes = list.FindAll((ValuableVolume x) => x.VolumeType == ValuableVolume.Type.Big);
		bigVolumes.Shuffle();
		wideVolumes = list.FindAll((ValuableVolume x) => x.VolumeType == ValuableVolume.Type.Wide);
		wideVolumes.Shuffle();
		tallVolumes = list.FindAll((ValuableVolume x) => x.VolumeType == ValuableVolume.Type.Tall);
		tallVolumes.Shuffle();
		veryTallVolumes = list.FindAll((ValuableVolume x) => x.VolumeType == ValuableVolume.Type.VeryTall);
		veryTallVolumes.Shuffle();
		if (valuableDebug == ValuableDebug.All)
		{
			totalMaxAmount = list.Count;
			totalMaxValue = 99999f;
			tinyMaxAmount = tinyVolumes.Count;
			smallMaxAmount = smallVolumes.Count;
			mediumMaxAmount = mediumVolumes.Count;
			bigMaxAmount = bigVolumes.Count;
			wideMaxAmount = wideVolumes.Count;
			tallMaxAmount = tallVolumes.Count;
			veryTallMaxAmount = veryTallVolumes.Count;
		}
		if (valuableDebug == ValuableDebug.None || LevelGenerator.Instance.Level.ValuablePresets.Count <= 0)
		{
			totalMaxAmount = 0;
			tinyMaxAmount = 0;
			smallMaxAmount = 0;
			mediumMaxAmount = 0;
			bigMaxAmount = 0;
			wideMaxAmount = 0;
			tallMaxAmount = 0;
			veryTallMaxAmount = 0;
		}
		valuableTargetAmount = 0;
		string[] _names = new string[7] { "Tiny", "Small", "Medium", "Big", "Wide", "Tall", "Very Tall" };
		int[] _maxAmount = new int[7] { tinyMaxAmount, smallMaxAmount, mediumMaxAmount, bigMaxAmount, wideMaxAmount, tallMaxAmount, veryTallMaxAmount };
		List<ValuableVolume>[] _volumes = new List<ValuableVolume>[7] { tinyVolumes, smallVolumes, mediumVolumes, bigVolumes, wideVolumes, tallVolumes, veryTallVolumes };
		_ = new string[7] { tinyPath, smallPath, mediumPath, bigPath, widePath, tallPath, veryTallPath };
		int[] _chance = new int[7] { tinyChance, smallChance, mediumChance, bigChance, wideChance, tallChance, veryTallChance };
		List<PrefabRef>[] _valuables = new List<PrefabRef>[7] { tinyValuables, smallValuables, mediumValuables, bigValuables, wideValuables, tallValuables, veryTallValuables };
		int[] _volumeIndex = new int[7];
		yield return LevelGenerator.Instance.PrefabsPrepare(_valuables.SelectMany((List<PrefabRef> _list) => _list));
		double realtimeSinceStartupAsDouble = Time.realtimeSinceStartupAsDouble;
		for (int _i = 0; _i < totalMaxAmount; _i++)
		{
			float num = -1f;
			int num2 = -1;
			for (int num3 = 0; num3 < _names.Length; num3++)
			{
				if (_volumeIndex[num3] < _maxAmount[num3] && _volumeIndex[num3] < _volumes[num3].Count && _valuables[num3].Count != 0)
				{
					int num4 = UnityEngine.Random.Range(0, _chance[num3]);
					if ((float)num4 > num)
					{
						num = num4;
						num2 = num3;
					}
				}
			}
			if (num2 == -1)
			{
				break;
			}
			ValuableVolume volume = _volumes[num2][_volumeIndex[num2]];
			PrefabRef valuable = _valuables[num2][UnityEngine.Random.Range(0, _valuables[num2].Count)];
			SpawnValuable(valuable, volume);
			_volumeIndex[num2]++;
			if (Time.realtimeSinceStartupAsDouble - realtimeSinceStartupAsDouble >= 0.002)
			{
				yield return null;
				realtimeSinceStartupAsDouble = Time.realtimeSinceStartupAsDouble;
			}
		}
		if (valuableTargetAmount < totalMaxAmount && (bool)DebugComputerCheck.instance && (DebugComputerCheck.instance.DebugDisable || !DebugComputerCheck.instance.LevelDebug || !DebugComputerCheck.instance.ModuleOverrideActive || DebugComputerCheck.instance.ModuleOverride == null))
		{
			for (int num5 = 0; num5 < _names.Length; num5++)
			{
				if (_volumeIndex[num5] < _maxAmount[num5])
				{
					Debug.LogError("Could not spawn enough ''" + _names[num5] + "'' valuables!");
				}
			}
		}
		if (SemiFunc.IsMultiplayer())
		{
			PhotonView.RPC("ValuablesTargetSetRPC", RpcTarget.All, valuableTargetAmount);
		}
		valuableSpawnPlayerReady++;
		while (!SetupPlayersReady(valuableSpawnPlayerReadyList))
		{
			yield return null;
		}
		cosmeticWorldObjectTargetAmount = 0;
		if (cosmeticWorldObjectDebug == CosmeticWorldObjectDebug.Normal && SemiFunc.RunIsLevel())
		{
			yield return LevelGenerator.Instance.PrefabsPrepare(cosmeticWorldObjectSetups.Select((CosmeticWorldObjectSetup _setup) => _setup.prefab));
			int _i = CosmeticWorldObjectLevelLoopsGet();
			int _cosmeticWorldObjectLevelLoopsClamped = CosmeticWorldObjectLevelLoopsClampedGet();
			double realtimeSinceStartupAsDouble2 = Time.realtimeSinceStartupAsDouble;
			for (int _i2 = 0; _i2 <= _cosmeticWorldObjectLevelLoopsClamped; _i2++)
			{
				float time3 = ((_i2 >= _i) ? ((float)(RunManager.instance.levelsCompleted % cosmeticWorldObjectsLevelLoop) / (float)cosmeticWorldObjectsLevelLoop) : 1f);
				int num6 = Mathf.RoundToInt(cosmeticWorldObjectsSpawnCurve.Evaluate(time3) * 100f);
				if (RunManager.instance.cosmeticWorldObjectBadLuckCount > 0)
				{
					num6 += Mathf.RoundToInt((float)RunManager.instance.cosmeticWorldObjectBadLuckCount * 25f);
				}
				if (UnityEngine.Random.Range(0, 100) >= num6)
				{
					continue;
				}
				CosmeticWorldObjectSetup cosmeticWorldObjectSetup = null;
				float num7 = -1f;
				foreach (CosmeticWorldObjectSetup cosmeticWorldObjectSetup2 in cosmeticWorldObjectSetups)
				{
					int maxExclusive = Mathf.RoundToInt(cosmeticWorldObjectSetup2.chanceCurve.Evaluate(time3) * 100f);
					int num8 = UnityEngine.Random.Range(0, maxExclusive);
					if ((float)num8 > num7)
					{
						num7 = num8;
						cosmeticWorldObjectSetup = cosmeticWorldObjectSetup2;
					}
				}
				if (cosmeticWorldObjectSetup != null)
				{
					SpawnCosmeticWorldObject(cosmeticWorldObjectSetup.rarity, _volumeIndex, _volumes);
					if (Time.realtimeSinceStartupAsDouble - realtimeSinceStartupAsDouble2 >= 0.002)
					{
						yield return null;
						realtimeSinceStartupAsDouble2 = Time.realtimeSinceStartupAsDouble;
					}
				}
			}
		}
		else if (cosmeticWorldObjectDebug == CosmeticWorldObjectDebug.All)
		{
			SpawnCosmeticWorldObject(SemiFunc.Rarity.Common, _volumeIndex, _volumes);
			yield return null;
			SpawnCosmeticWorldObject(SemiFunc.Rarity.Uncommon, _volumeIndex, _volumes);
			yield return null;
			SpawnCosmeticWorldObject(SemiFunc.Rarity.Rare, _volumeIndex, _volumes);
			yield return null;
			SpawnCosmeticWorldObject(SemiFunc.Rarity.UltraRare, _volumeIndex, _volumes);
			yield return null;
		}
		if (SemiFunc.IsMultiplayer())
		{
			PhotonView.RPC("CosmeticWorldObjectTargetSetRPC", RpcTarget.All, cosmeticWorldObjectTargetAmount);
		}
		yield return null;
		cosmeticWorldObjectSpawnPlayerReady++;
		while (!SetupPlayersReady(cosmeticWorldObjectSpawnPlayerReadyList))
		{
			yield return null;
		}
		VolumesAndSwitchSetup();
		while (!VolumesAndSwitchReady())
		{
			yield return null;
		}
		setupComplete = true;
	}

	private List<PrefabRef> GetPossibleValuables(List<PrefabRef> _valuables)
	{
		List<PrefabRef> list = _valuables.Where((PrefabRef x) => x.IsFinalized).ToList();
		if (list.Count <= 0)
		{
			return _valuables;
		}
		return list;
	}

	private ValuableObject SpawnValuable(PrefabRef _valuable, ValuableVolume _volume)
	{
		GameObject gameObject = ((GameManager.instance.gameMode != 0) ? PhotonNetwork.InstantiateRoomObject(_valuable.ResourcePath, _volume.transform.position, _volume.transform.rotation, 0) : UnityEngine.Object.Instantiate(_valuable.Prefab, _volume.transform.position, _volume.transform.rotation));
		if (!gameObject)
		{
			Debug.LogError("couldn't spawn valuable " + _valuable.ResourcePath + " in module " + SemiFunc.ModuleNameGet(_volume.transform) + "... check its prefab ref in the valuable list... it needs a prefab inside a Resources folder or a loaded asset bundle... skipping it so the level can finish loading", _volume);
			return null;
		}
		ValuableObject component = gameObject.GetComponent<ValuableObject>();
		component.DollarValueSetLogic();
		valuableTargetAmount++;
		totalCurrentValue += component.dollarValueCurrent * 0.001f;
		if (totalCurrentValue > totalMaxValue)
		{
			totalMaxAmount = valuableTargetAmount;
		}
		return component;
	}

	[PunRPC]
	private void ValuablesTargetSetRPC(int _amount, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			valuableTargetAmount = _amount;
		}
	}

	[PunRPC]
	private void PlayerReadyValuableRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && !valuableSpawnPlayerReadyList.Contains(_info.Sender))
		{
			valuableSpawnPlayerReadyList.Add(_info.Sender);
			valuableSpawnPlayerReady++;
		}
	}

	public int CosmeticWorldObjectLevelLoopsGet()
	{
		return RunManager.instance.levelsCompleted / cosmeticWorldObjectsLevelLoop;
	}

	public int CosmeticWorldObjectLevelLoopsClampedGet()
	{
		return Mathf.Clamp(CosmeticWorldObjectLevelLoopsGet(), 0, cosmeticWorldObjectsLevelLoopsMax);
	}

	private void SpawnCosmeticWorldObject(SemiFunc.Rarity _cosmeticRarity, int[] _volumeIndex, List<ValuableVolume>[] _volumes)
	{
		int volume = (int)cosmeticWorldObjectSetups[(int)_cosmeticRarity].volume;
		if (_volumeIndex[volume] < _volumes[volume].Count)
		{
			ValuableVolume valuableVolume = _volumes[volume][_volumeIndex[volume]];
			_volumeIndex[volume]++;
			PrefabRef prefab = cosmeticWorldObjectSetups[(int)_cosmeticRarity].prefab;
			GameObject gameObject = ((GameManager.instance.gameMode != 0) ? PhotonNetwork.InstantiateRoomObject(prefab.ResourcePath, valuableVolume.transform.position, valuableVolume.transform.rotation, 0) : UnityEngine.Object.Instantiate(prefab.Prefab, valuableVolume.transform.position, valuableVolume.transform.rotation));
			if (!gameObject)
			{
				Debug.LogError("couldn't spawn cosmetic world object " + prefab.ResourcePath + " in module " + SemiFunc.ModuleNameGet(valuableVolume.transform) + "... check its prefab ref in the cosmetic world object setups... it needs a prefab inside a Resources folder... skipping it so the level can finish loading", valuableVolume);
			}
			else
			{
				cosmeticWorldObjectTargetAmount++;
				RunManager.instance.cosmeticWorldObjectBadLuckCount = 0;
			}
		}
	}

	[PunRPC]
	private void CosmeticWorldObjectTargetSetRPC(int _amount, PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info))
		{
			cosmeticWorldObjectTargetAmount = _amount;
		}
	}

	[PunRPC]
	private void PlayerReadyCosmeticWorldObjectRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && !cosmeticWorldObjectSpawnPlayerReadyList.Contains(_info.Sender))
		{
			cosmeticWorldObjectSpawnPlayerReadyList.Add(_info.Sender);
			cosmeticWorldObjectSpawnPlayerReady++;
		}
	}

	public void VolumesAndSwitchSetup()
	{
		if (GameManager.instance.gameMode == 0)
		{
			VolumesAndSwitchSetupRPC();
		}
		else
		{
			PhotonView.RPC("VolumesAndSwitchSetupRPC", RpcTarget.All);
		}
	}

	[PunRPC]
	private void VolumesAndSwitchSetupRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.MasterOnlyRPC(_info) && volumeSetupState == VolumeSetupState.Idle && VolumesAndSwitchSetupActive())
		{
			volumeSetupState = VolumeSetupState.Running;
			StartCoroutine(VolumesAndSwitchSetupRoutine());
		}
	}

	private IEnumerator VolumesAndSwitchSetupRoutine()
	{
		double realtimeSinceStartupAsDouble = Time.realtimeSinceStartupAsDouble;
		ValuableVolume[] array = UnityEngine.Object.FindObjectsByType<ValuableVolume>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		ValuableVolume[] array2 = array;
		foreach (ValuableVolume _volume in array2)
		{
			if (Time.realtimeSinceStartupAsDouble - realtimeSinceStartupAsDouble >= 0.004)
			{
				yield return null;
				realtimeSinceStartupAsDouble = Time.realtimeSinceStartupAsDouble;
			}
			if (!VolumesAndSwitchSetupActive())
			{
				yield break;
			}
			if ((bool)_volume)
			{
				try
				{
					_volume.Setup();
				}
				catch (Exception exception)
				{
					Debug.LogError("valuable volume " + _volume.name + " in module " + SemiFunc.ModuleNameGet(_volume.transform) + " broke during setup... the exception below shows where... skipping it so loading can finish", _volume);
					Debug.LogException(exception, _volume);
				}
			}
		}
		ValuablePropSwitch[] array3 = UnityEngine.Object.FindObjectsByType<ValuablePropSwitch>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		ValuablePropSwitch[] array4 = array3;
		foreach (ValuablePropSwitch _switch in array4)
		{
			if (Time.realtimeSinceStartupAsDouble - realtimeSinceStartupAsDouble >= 0.004)
			{
				yield return null;
				realtimeSinceStartupAsDouble = Time.realtimeSinceStartupAsDouble;
			}
			if (!VolumesAndSwitchSetupActive())
			{
				yield break;
			}
			if ((bool)_switch)
			{
				try
				{
					_switch.Setup();
				}
				catch (Exception exception2)
				{
					Debug.LogError("valuable prop switch " + _switch.name + " in module " + SemiFunc.ModuleNameGet(_switch.transform) + " broke during setup... the exception below shows where... skipping it so loading can finish", _switch);
					Debug.LogException(exception2, _switch);
				}
			}
		}
		if (VolumesAndSwitchSetupActive())
		{
			volumeSetupState = VolumeSetupState.Ready;
			if (GameManager.instance.gameMode == 0)
			{
				VolumesAndSwitchReadyRPC();
			}
			else
			{
				PhotonView.RPC("VolumesAndSwitchReadyRPC", RpcTarget.MasterClient);
			}
		}
	}

	private bool VolumesAndSwitchSetupActive()
	{
		if (base.isActiveAndEnabled && (!NetworkManager.instance || !NetworkManager.instance.leavePhotonRoom))
		{
			return true;
		}
		volumeSetupState = VolumeSetupState.Cancelled;
		return false;
	}

	private bool VolumesAndSwitchReady()
	{
		if (volumeSetupState == VolumeSetupState.Ready)
		{
			return SetupPlayersReady(switchSetupPlayerReadyList);
		}
		return false;
	}

	private bool SetupPlayersReady(List<Player> _readyPlayers)
	{
		if (!SemiFunc.IsMultiplayer())
		{
			return true;
		}
		Room currentRoom = PhotonNetwork.CurrentRoom;
		if (currentRoom == null || currentRoom.PlayerCount == 0)
		{
			return false;
		}
		foreach (Player value in currentRoom.Players.Values)
		{
			if (!value.IsLocal && !_readyPlayers.Contains(value))
			{
				return false;
			}
		}
		return true;
	}

	[PunRPC]
	private void VolumesAndSwitchReadyRPC(PhotonMessageInfo _info = default(PhotonMessageInfo))
	{
		if (SemiFunc.IsMasterClientOrSingleplayer() && !switchSetupPlayerReadyList.Contains(_info.Sender))
		{
			switchSetupPlayerReadyList.Add(_info.Sender);
			switchSetupPlayerReady++;
		}
	}
}
