using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using UnityEngine;

public class MetaManager : MonoBehaviour
{
	internal string savePath = "MetaSave";

	internal string presetCacheFolder = "CosmeticsPresets";

	private int presetSlots = 28;

	private const int fileRetryAttempts = 5;

	private const int fileRetryDelay = 200;

	public static MetaManager instance;

	internal bool saveReady;

	private bool saveAllowed;

	internal List<int> cosmeticTokens = new List<int>();

	internal List<int> cosmeticUnlocks = new List<int>();

	internal List<int> cosmeticHistory = new List<int>();

	internal List<int> cosmeticEquipped = new List<int>();

	internal bool cosmeticPreviewEnabled;

	internal List<int> cosmeticEquippedPreview = new List<int>();

	internal int[] colorsEquipped;

	internal bool colorsPreviewEnabled;

	internal int[] colorsEquippedPreview;

	internal List<List<int>> cosmeticPresets = new List<List<int>>();

	internal List<List<int>> colorPresets = new List<List<int>>();

	private int debugBlockedOrder;

	[Space]
	public List<CosmeticTypeAsset> cosmeticTypeAssets = new List<CosmeticTypeAsset>();

	[Space]
	public List<CosmeticCategoryAsset> CosmeticCategoryAssets = new List<CosmeticCategoryAsset>();

	[Space]
	public List<CosmeticAsset> cosmeticAssets = new List<CosmeticAsset>();

	[Space]
	public List<SemiColor> colors;

	public List<SemiColor> colorsUIOrder;

	private string SavePathFull => Path.Combine(Application.persistentDataPath, savePath + ".es3");

	private string SavePathLegacyBackup => Path.Combine(Application.persistentDataPath, savePath + ".bak");

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		if (instance == null)
		{
			instance = this;
			UnityEngine.Object.DontDestroyOnLoad(base.gameObject);
			for (int i = 0; i < colors.Count; i++)
			{
				colors[i].color = new Color(colors[i].color.r, colors[i].color.g, colors[i].color.b, 1f);
			}
			if (Application.isEditor)
			{
				savePath += "Editor";
			}
			ColorsInitialize();
			PresetsInitialize();
			int num = cosmeticAssets.Count((CosmeticAsset x) => !x);
			if (num > 0)
			{
				Debug.LogError($"MetaManager contains {num} null cosmetics assets!");
			}
			for (int num2 = 0; num2 < cosmeticAssets.Count; num2++)
			{
				if ((bool)cosmeticAssets[num2] && (string.IsNullOrWhiteSpace(cosmeticAssets[num2].assetId) || cosmeticAssets[num2].assetId.StartsWith("vanilla:")))
				{
					cosmeticAssets[num2].assetId = $"vanilla:{num2}";
				}
			}
		}
		else
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}

	private void Start()
	{
		Load();
		if (saveReady && (bool)DebugComputerCheck.instance && !DebugComputerCheck.instance.DebugDisable && DebugComputerCheck.instance.ItemDebug)
		{
			if (DebugComputerCheck.instance.CosmeticUnlockAll)
			{
				CosmeticUnlockAll();
			}
			if (DebugComputerCheck.instance.CosmeticReset)
			{
				Reset();
			}
		}
	}

	private void OnValidate()
	{
		if (SemiFunc.OnValidateCheck())
		{
			return;
		}
		colors = colors.Distinct().ToList();
		colorsUIOrder.RemoveAll((SemiColor item) => !item || !colors.Contains(item));
		foreach (SemiColor color in colors)
		{
			if ((bool)color && !colorsUIOrder.Contains(color))
			{
				colorsUIOrder.Add(color);
			}
		}
	}

	private ES3Settings MakeSettings(string _path)
	{
		return new ES3Settings(_path, ES3.Location.File)
		{
			encryptionType = ES3.EncryptionType.AES,
			encryptionPassword = StatsManager.instance.totallyNormalString
		};
	}

	private List<string> GetBackups()
	{
		return Directory.GetFiles(Application.persistentDataPath, savePath + "_BACKUP*.es3").OrderByDescending(SemiFunc.GetBackupNumber).ToList();
	}

	private bool CreateBackup(string _path)
	{
		if (!SemiFunc.IsMainEditor() || !File.Exists(_path))
		{
			return false;
		}
		try
		{
			List<string> backups = GetBackups();
			int num = ((backups.Count <= 0) ? 1 : (SemiFunc.GetBackupNumber(backups[0]) + 1));
			File.Copy(_path, Path.Combine(Application.persistentDataPath, $"{savePath}_BACKUP{num}.es3"), overwrite: true);
			foreach (string item in GetBackups().Skip(3))
			{
				SemiFunc.DeleteFileSafe(item);
			}
			return true;
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[MetaSave] Could not back up " + Path.GetFileName(_path) + ": " + ex.Message);
			return false;
		}
	}

	public void Save()
	{
		if (!SemiFunc.IsMainEditor() || !saveAllowed)
		{
			return;
		}
		try
		{
			ES3Settings eS3Settings = MakeSettings(SavePathFull);
			eS3Settings.location = ES3.Location.Cache;
			ES3.Save("cosmeticTokens", cosmeticTokens, eS3Settings);
			ES3.Save("cosmeticUnlocks", cosmeticUnlocks, eS3Settings);
			ES3.Save("cosmeticHistory", cosmeticHistory, eS3Settings);
			ES3.Save("cosmeticEquipped", cosmeticEquipped, eS3Settings);
			ES3.Save("cosmeticPresets", cosmeticPresets, eS3Settings);
			ES3.Save("colorPresets", colorPresets, eS3Settings);
			ES3.Save("colorsEquipped", colorsEquipped, eS3Settings);
			ES3.StoreCachedFile(eS3Settings);
		}
		catch (Exception arg)
		{
			Debug.LogError($"[MetaSave] Save failed: {arg}");
		}
	}

	private bool TryLoad(string _path)
	{
		if (!File.Exists(_path))
		{
			return false;
		}
		try
		{
			ES3Settings settings = MakeSettings(_path);
			if (!ES3.FileExists(settings))
			{
				return false;
			}
			if (ES3.KeyExists("cosmeticTokens", settings))
			{
				cosmeticTokens = ES3.Load<List<int>>("cosmeticTokens", settings);
			}
			if (ES3.KeyExists("cosmeticUnlocks", settings))
			{
				cosmeticUnlocks = ES3.Load<List<int>>("cosmeticUnlocks", settings);
			}
			if (ES3.KeyExists("cosmeticHistory", settings))
			{
				cosmeticHistory = ES3.Load<List<int>>("cosmeticHistory", settings);
			}
			if (ES3.KeyExists("cosmeticEquipped", settings))
			{
				cosmeticEquipped = ES3.Load<List<int>>("cosmeticEquipped", settings);
			}
			foreach (int item in cosmeticEquipped.ToList())
			{
				if (item < 0 || item >= cosmeticAssets.Count)
				{
					Debug.LogError("Invalid equipped cosmetic index: " + item);
					cosmeticEquipped.Remove(item);
				}
			}
			if (ES3.KeyExists("cosmeticPresets", settings))
			{
				List<List<int>> list = ES3.Load<List<List<int>>>("cosmeticPresets", settings);
				if (list != null)
				{
					int num = Mathf.Min(cosmeticPresets.Count, list.Count);
					for (int i = 0; i < num; i++)
					{
						cosmeticPresets[i] = list[i];
					}
				}
			}
			if (ES3.KeyExists("colorPresets", settings))
			{
				List<List<int>> list2 = ES3.Load<List<List<int>>>("colorPresets", settings);
				if (list2 != null)
				{
					int num2 = Mathf.Min(colorPresets.Count, list2.Count);
					for (int j = 0; j < num2; j++)
					{
						colorPresets[j] = list2[j];
					}
				}
			}
			if (ES3.KeyExists("colorsEquipped", settings))
			{
				int[] array = ES3.Load<int[]>("colorsEquipped", settings);
				if (array != null)
				{
					int num3 = Mathf.Min(colorsEquipped.Length, array.Length);
					for (int k = 0; k < num3; k++)
					{
						colorsEquipped[k] = array[k];
					}
				}
			}
			return true;
		}
		catch (Exception arg)
		{
			Debug.LogError($"[MetaSave] Failed to load {Path.GetFileName(_path)}: {arg}");
			return false;
		}
	}

	private bool TryLoadRetry(string _path)
	{
		if (!File.Exists(_path))
		{
			return false;
		}
		for (int i = 1; i < 5; i++)
		{
			if (TryLoad(_path))
			{
				return true;
			}
			Thread.Sleep(200);
		}
		return TryLoad(_path);
	}

	private void Load()
	{
		if (File.Exists(SavePathLegacyBackup))
		{
			CreateBackup(SavePathLegacyBackup);
			SemiFunc.DeleteFileSafe(SavePathLegacyBackup);
		}
		if (TryLoadRetry(SavePathFull))
		{
			Debug.Log("[MetaSave] " + savePath + ".es3 found");
			CreateBackup(SavePathFull);
			saveAllowed = true;
			saveReady = true;
			return;
		}
		List<string> backups = GetBackups();
		foreach (string item in backups)
		{
			if (TryLoadRetry(item))
			{
				Debug.LogWarning("[MetaSave] " + savePath + ".es3 restored from " + Path.GetFileName(item));
				SemiFunc.DeleteFileSafe(SavePathFull);
				saveAllowed = true;
				Save();
				saveReady = true;
				return;
			}
		}
		if (File.Exists(SavePathFull) || backups.Count > 0)
		{
			Debug.LogError("[MetaSave] " + savePath + " exists but could not be loaded - saving disabled this session");
			saveReady = true;
			return;
		}
		Debug.LogWarning("[MetaSave] " + savePath + ".es3 not found - creating new");
		saveAllowed = true;
		Save();
		saveReady = true;
	}

	public void Reset()
	{
		cosmeticTokens.Clear();
		cosmeticUnlocks.Clear();
		cosmeticHistory.Clear();
		cosmeticEquipped.Clear();
		cosmeticPresets.Clear();
		for (int i = 0; i < presetSlots; i++)
		{
			cosmeticPresets.Add(new List<int>());
		}
		string path = (Application.isEditor ? Path.Combine("Cache", "Editor") : "Cache");
		SemiFunc.DeleteDirectoriesRecursive(Path.Combine(Application.persistentDataPath, path, "Icons", presetCacheFolder));
		CosmeticTokenUI.instance?.Setup();
		if ((bool)MenuManager.instance.currentMenuPage)
		{
			MenuPageColor component = MenuManager.instance.currentMenuPage.GetComponent<MenuPageColor>();
			if ((bool)component)
			{
				component.ConfirmButton();
			}
			MenuPageCosmetics component2 = MenuManager.instance.currentMenuPage.GetComponent<MenuPageCosmetics>();
			if ((bool)component2)
			{
				component2.ConfirmButton();
			}
		}
		SemiFunc.DeleteFileSafe(SavePathFull);
		foreach (string backup in GetBackups())
		{
			SemiFunc.DeleteFileSafe(backup);
		}
		Save();
	}

	public bool CosmeticHistoryAdd(CosmeticAsset _cosmeticAsset)
	{
		int num = cosmeticAssets.IndexOf(_cosmeticAsset);
		if (num == -1)
		{
			Debug.LogError("Failed to add cosmetic to history: " + _cosmeticAsset.name);
			return false;
		}
		if (cosmeticHistory.Contains(num))
		{
			Debug.LogError("Cosmetic already in history: " + _cosmeticAsset.name);
			return false;
		}
		cosmeticHistory.Add(num);
		return true;
	}

	public bool CosmeticUnlock(CosmeticAsset _cosmeticAsset)
	{
		int num = cosmeticAssets.IndexOf(_cosmeticAsset);
		if (num == -1)
		{
			Debug.LogError("Failed to unlock cosmetic: " + _cosmeticAsset.name);
			return false;
		}
		if (cosmeticUnlocks.Contains(num))
		{
			Debug.LogError("Cosmetic already unlocked: " + _cosmeticAsset.name);
			return false;
		}
		cosmeticUnlocks.Add(num);
		Save();
		return true;
	}

	public bool CosmeticLock(CosmeticAsset _cosmeticAsset)
	{
		int num = cosmeticAssets.IndexOf(_cosmeticAsset);
		if (num == -1)
		{
			Debug.LogError("Failed to lock cosmetic: " + _cosmeticAsset.name);
			return false;
		}
		if (!cosmeticUnlocks.Contains(num))
		{
			Debug.LogError("Cosmetic already locked: " + _cosmeticAsset.name);
			return false;
		}
		cosmeticUnlocks.Remove(num);
		Save();
		return true;
	}

	public bool CosmeticUnlockAll()
	{
		bool flag = false;
		for (int i = 0; i < cosmeticAssets.Count; i++)
		{
			if (!cosmeticUnlocks.Contains(i))
			{
				cosmeticUnlocks.Add(i);
				flag = true;
				if ((bool)cosmeticAssets[i])
				{
					SemiLogger.LogDev("Force unlocked cosmetic: " + cosmeticAssets[i].name);
				}
			}
		}
		if (flag)
		{
			Save();
		}
		return flag;
	}

	private List<int> GetPossibleCosmetics(SemiFunc.Rarity _rarity, bool _requireFinalized)
	{
		List<int> list = new List<int>();
		foreach (CosmeticAsset cosmeticAsset in cosmeticAssets)
		{
			if ((bool)cosmeticAsset && cosmeticAsset.rarity == _rarity && cosmeticAsset.prefab.IsValid() && (!_requireFinalized || cosmeticAsset.status != CosmeticAsset.Status.Finalized))
			{
				int item = cosmeticAssets.IndexOf(cosmeticAsset);
				if (!cosmeticUnlocks.Contains(item))
				{
					list.Add(item);
				}
			}
		}
		return list;
	}

	public CosmeticAsset CosmeticLockedGet(SemiFunc.Rarity _rarity)
	{
		bool flag = (bool)GameManager.instance && GameManager.instance.IsWIPActive(DebugCommandHandler.WIPTypes.Cosmetic);
		List<int> possibleCosmetics = GetPossibleCosmetics(_rarity, flag);
		if ((possibleCosmetics.Count == 0) & flag)
		{
			possibleCosmetics = GetPossibleCosmetics(_rarity, _requireFinalized: false);
		}
		if (possibleCosmetics.Count == 0)
		{
			return null;
		}
		possibleCosmetics.Shuffle();
		int index = possibleCosmetics[UnityEngine.Random.Range(0, possibleCosmetics.Count)];
		return cosmeticAssets[index];
	}

	public bool CosmeticEquip(CosmeticAsset _cosmeticAssetNew, bool _isPreview)
	{
		if (_cosmeticAssetNew == null)
		{
			Debug.LogError("Missing cosmetic in equip");
			return false;
		}
		int num = cosmeticAssets.IndexOf(_cosmeticAssetNew);
		if (num == -1)
		{
			Debug.LogError("Cosmetic not in asset list: " + _cosmeticAssetNew.name);
			return false;
		}
		if (!cosmeticUnlocks.Contains(num))
		{
			Debug.LogError("Cosmetic not unlocked: " + _cosmeticAssetNew.name);
			return false;
		}
		List<int> list;
		if (_isPreview)
		{
			if (!cosmeticEquippedPreview.Contains(num))
			{
				cosmeticEquippedPreview.Add(num);
			}
			list = cosmeticEquippedPreview.ToList();
		}
		else
		{
			if (cosmeticEquipped.Contains(num))
			{
				return false;
			}
			cosmeticEquipped.Add(num);
			list = cosmeticEquipped.ToList();
		}
		foreach (CosmeticAsset item in GetCosmeticsToUnequip(list, _cosmeticAssetNew))
		{
			CosmeticUnequip(item, _isPreview);
		}
		if (_isPreview)
		{
			if ((bool)_cosmeticAssetNew.defaultColor)
			{
				colorsEquippedPreview[(int)_cosmeticAssetNew.type] = colors.IndexOf(_cosmeticAssetNew.defaultColor);
			}
			else
			{
				colorsEquippedPreview[(int)_cosmeticAssetNew.type] = 0;
			}
		}
		else if ((bool)_cosmeticAssetNew.defaultColor)
		{
			colorsEquipped[(int)_cosmeticAssetNew.type] = colors.IndexOf(_cosmeticAssetNew.defaultColor);
		}
		else
		{
			colorsEquipped[(int)_cosmeticAssetNew.type] = 0;
		}
		return true;
	}

	public bool CosmeticUnequip(CosmeticAsset _cosmeticAsset, bool _isPreview, bool _resetColor = true)
	{
		if (_cosmeticAsset == null)
		{
			Debug.LogError("Missing cosmetic in unequip");
			return false;
		}
		int num = cosmeticAssets.IndexOf(_cosmeticAsset);
		if (num == -1)
		{
			Debug.LogError("Cosmetic not in asset list: " + _cosmeticAsset.name);
			return false;
		}
		int num2 = 0;
		CosmeticTypeAsset cosmeticTypeAsset = cosmeticTypeAssets[(int)_cosmeticAsset.type];
		if ((bool)cosmeticTypeAsset && !cosmeticTypeAsset.canEquipMultiple && (bool)_cosmeticAsset.defaultColor)
		{
			num2 = colors.IndexOf(_cosmeticAsset.defaultColor);
		}
		if (_isPreview)
		{
			if (!cosmeticEquippedPreview.Contains(num))
			{
				return false;
			}
			int index = cosmeticEquippedPreview.IndexOf(num);
			cosmeticEquippedPreview.RemoveAt(index);
			if (_resetColor || num2 == colorsEquippedPreview[(int)_cosmeticAsset.type])
			{
				colorsEquippedPreview[(int)_cosmeticAsset.type] = 0;
			}
		}
		else
		{
			if (!cosmeticEquipped.Contains(num))
			{
				return false;
			}
			int index2 = cosmeticEquipped.IndexOf(num);
			cosmeticEquipped.RemoveAt(index2);
			if (_resetColor || num2 == colorsEquipped[(int)_cosmeticAsset.type])
			{
				colorsEquipped[(int)_cosmeticAsset.type] = 0;
			}
		}
		return true;
	}

	public List<CosmeticAsset> GetCosmeticsToUnequip(List<int> _cosmeticEquipped, CosmeticAsset _cosmeticAssetNew)
	{
		List<CosmeticAsset> list = new List<CosmeticAsset>();
		if (!_cosmeticAssetNew)
		{
			return list;
		}
		CosmeticTypeAsset cosmeticTypeAsset = cosmeticTypeAssets[(int)_cosmeticAssetNew.type];
		foreach (int item in _cosmeticEquipped)
		{
			CosmeticAsset cosmeticAsset = cosmeticAssets[item];
			if (!cosmeticAsset || cosmeticAsset == _cosmeticAssetNew)
			{
				continue;
			}
			CosmeticTypeAsset cosmeticTypeAsset2 = cosmeticTypeAssets[(int)cosmeticAsset.type];
			bool flag = false;
			if ((cosmeticAsset.type == _cosmeticAssetNew.type && !cosmeticTypeAsset.canEquipMultiple) || cosmeticTypeAsset.disabledTypeList.Contains(cosmeticTypeAsset2.type) || cosmeticTypeAsset2.disabledTypeList.Contains(cosmeticTypeAsset.type))
			{
				list.Add(cosmeticAsset);
				flag = true;
			}
			if (flag)
			{
				continue;
			}
			foreach (CosmeticCustomCondition.Type disabledCustomType in cosmeticTypeAsset.disabledCustomTypeList)
			{
				if (cosmeticAsset.customTypeList.Contains(disabledCustomType) || cosmeticTypeAsset2.customTypeList.Contains(disabledCustomType))
				{
					list.Add(cosmeticAsset);
					flag = true;
					break;
				}
			}
			if (flag)
			{
				continue;
			}
			foreach (CosmeticCustomCondition.Type disabledCustomType2 in cosmeticTypeAsset2.disabledCustomTypeList)
			{
				if (_cosmeticAssetNew.customTypeList.Contains(disabledCustomType2) || cosmeticTypeAsset.customTypeList.Contains(disabledCustomType2))
				{
					list.Add(cosmeticAsset);
					flag = true;
					break;
				}
			}
		}
		return list;
	}

	public void CosmeticPreviewSet(bool _state)
	{
		if (!_state)
		{
			cosmeticEquippedPreview = new List<int>();
		}
		cosmeticPreviewEnabled = _state;
		colorsPreviewEnabled = _state;
	}

	public bool CosmeticPlayerUpdateLocal(bool _synced, bool _forced = false)
	{
		PlayerAvatar playerAvatar = SemiFunc.PlayerGetLocal();
		if (!playerAvatar)
		{
			return false;
		}
		bool result = false;
		PlayerCosmetics playerCosmetics = playerAvatar.playerCosmetics;
		if ((bool)playerCosmetics && !playerCosmetics.firstSetup && (_synced | _forced))
		{
			playerCosmetics.SetupCosmetics(_synced, _forced);
			playerCosmetics.SetupColors(_synced);
			result = true;
		}
		if ((bool)playerAvatar.playerDeathHead && (_synced | _forced))
		{
			PlayerCosmetics playerCosmetics2 = playerAvatar.playerDeathHead.playerCosmetics;
			if ((bool)playerCosmetics2 && !playerCosmetics2.firstSetup)
			{
				playerCosmetics2.SetupCosmetics(_synced, _forced);
				playerCosmetics2.SetupColors(_synced);
				result = true;
			}
		}
		if ((bool)PlayerExpressionsUI.instance && (_synced | _forced))
		{
			PlayerCosmetics playerCosmetics3 = PlayerExpressionsUI.instance.playerAvatarVisuals.playerCosmetics;
			if ((bool)playerCosmetics3 && !playerCosmetics3.firstSetup)
			{
				playerCosmetics3.SetupCosmetics(_synced: false, _forced);
				playerCosmetics3.SetupColors(_synced: false);
				result = true;
			}
		}
		if ((bool)PlayerAvatarMenu.instance)
		{
			PlayerCosmetics playerCosmetics4 = PlayerAvatarMenu.instance.playerCosmetics;
			if ((bool)playerCosmetics4 && !playerCosmetics4.firstSetup)
			{
				playerCosmetics4.SetupCosmetics(_synced: false, _forced);
				playerCosmetics4.SetupColors(_synced: false);
				result = true;
			}
		}
		return result;
	}

	public void CosmeticTokenAdd(SemiFunc.Rarity _rarity)
	{
		cosmeticTokens.Add((int)_rarity);
		CosmeticTokenUI.instance.Setup();
		Save();
	}

	public void CosmeticTokenRemove()
	{
		if (cosmeticTokens.Count != 0)
		{
			cosmeticTokens.RemoveAt(cosmeticTokens.Count - 1);
			CosmeticTokenUI.instance.Setup();
			Save();
		}
	}

	private void ColorsInitialize()
	{
		colorsEquipped = new int[Enum.GetValues(typeof(SemiFunc.CosmeticType)).Length];
		for (int i = 0; i < colorsEquipped.Length; i++)
		{
			colorsEquipped[i] = 0;
		}
	}

	public void CosmeticColorSet(int _index, int _colorID)
	{
		colorsEquipped[_index] = _colorID;
	}

	private void PresetsInitialize()
	{
		cosmeticPresets.Clear();
		colorPresets.Clear();
		for (int i = 0; i < presetSlots; i++)
		{
			cosmeticPresets.Add(new List<int>());
			colorPresets.Add(new List<int>());
		}
	}

	public void CosmeticPresetSet(int _index, List<int> _cosmeticEquipped, List<int> _colorsEquipped)
	{
		cosmeticPresets[_index] = _cosmeticEquipped.ToList();
		colorPresets[_index] = _colorsEquipped.ToList();
	}

	public void CosmeticTypeAssetSort()
	{
		cosmeticTypeAssets = cosmeticTypeAssets.OrderBy((CosmeticTypeAsset x) => x.type).ToList();
	}
}
