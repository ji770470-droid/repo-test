using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

public class LocalizationManager : MonoBehaviour
{
	public static LocalizationManager instance;

	public LocaleAsset ActiveLocale;

	public List<LocaleAsset> AvailableLocales = new List<LocaleAsset>();

	public readonly Dictionary<string, LocaleAsset> Locales = new Dictionary<string, LocaleAsset>();

	private LocaleAsset ttsLocale;

	private bool ttsLocaleLoaded;

	private const string ES3TTSLocaleKey = "TTSLocale";

	private const string savedTTSLocaleFilename = "CurrentTTSLocale.es3";

	private const string ES3LocaleKey = "Locale";

	private const string savedLocaleFilename = "CurrentLocale.es3";

	private readonly List<LocalizationChangedEvent> localizationChangedEvents = new List<LocalizationChangedEvent>();

	private Action localizationChangedCallbacks = () =>
	{
	};

	private static readonly List<(StringTable table, string key, string original)> localizationOverrideOriginals = new List<(StringTable, string, string)>();

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
		localizationOverrideOriginals.Clear();
	}

	private void Awake()
	{
		if (!instance)
		{
			instance = this;
			UnityEngine.Object.DontDestroyOnLoad(base.gameObject);
		}
		else
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
		LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
		LoadLocalizationOverrides(LocalizationSettings.SelectedLocale);
		AvailableLocales.ForEach((LocaleAsset _locale) =>
		{
			if ((bool)_locale.LocaleReference && !string.IsNullOrEmpty(_locale.LocaleReference.Identifier.Code))
			{
				Locales.Add(_locale.LocaleReference.Identifier.Code, _locale);
			}
		});
	}

	private void Start()
	{
		LoadLocalizationOverrides(LocalizationSettings.SelectedLocale);
		LoadSavedLocale();
		LoadSavedTTSLocale();
	}

	private void OnDestroy()
	{
		LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
	}

	private void OnApplicationQuit()
	{
		RevertLocalizationOverrides();
	}

	public void AddLocalizationChangedEvent(LocalizationChangedEvent _event)
	{
		localizationChangedEvents.Add(_event);
	}

	public void RemoveLocalizationChangedEvent(LocalizationChangedEvent _event)
	{
		localizationChangedEvents.Remove(_event);
	}

	public void AddLocalizationChangedCallback(Action _callback)
	{
		localizationChangedCallbacks = (Action)Delegate.Combine(localizationChangedCallbacks, _callback);
	}

	public void RemoveLocalizationChangedCallback(Action _callback)
	{
		localizationChangedCallbacks = (Action)Delegate.Remove(localizationChangedCallbacks, _callback);
	}

	private void OnLocaleChanged(Locale _locale)
	{
		ActiveLocale = Locales.GetValueOrDefault(_locale.Identifier.Code, ActiveLocale);
		LoadLocalizationOverrides(_locale);
		NotifyLocalizationChanged();
	}

	public void UpdateLocalizationOverrides()
	{
		LoadLocalizationOverrides(LocalizationSettings.SelectedLocale);
		NotifyLocalizationChanged();
	}

	public void SwitchLocale(LocaleAsset _localeAsset, bool _save = true)
	{
		LocalizationSettings.SelectedLocale = _localeAsset.LocaleReference;
		ActiveLocale = _localeAsset;
		NotifyLocalizationChanged();
		if (_save)
		{
			SaveLocale();
		}
	}

	private void NotifyLocalizationChanged()
	{
		localizationChangedEvents.ForEach((LocalizationChangedEvent _event) =>
		{
			_event.OnLocaleChange();
		});
		localizationChangedCallbacks();
	}

	private static void SaveLocale()
	{
		ES3Settings settings = new ES3Settings(ES3.Location.Cache)
		{
			path = "CurrentLocale.es3"
		};
		string value = (LocalizationSettings.SelectedLocale ? LocalizationSettings.SelectedLocale.Identifier.Code : "en-US");
		ES3.Save("Locale", value, settings);
		try
		{
			ES3.StoreCachedFile(settings);
		}
		catch (Exception message)
		{
			Debug.LogError(message);
		}
	}

	private void LoadSavedLocale()
	{
		try
		{
			ES3Settings settings = new ES3Settings("CurrentLocale.es3", ES3.Location.File);
			string text = (LocalizationSettings.SelectedLocale ? LocalizationSettings.SelectedLocale.Identifier.Code : "en-US");
			if (!ES3.FileExists(settings))
			{
				LocaleAsset localeAsset = Locales.GetValueOrDefault(text, ActiveLocale);
				if (!localeAsset.CanSetOnLoad)
				{
					localeAsset = ActiveLocale;
				}
				if (!(localeAsset == ActiveLocale) || !(LocalizationSettings.SelectedLocale == localeAsset.LocaleReference))
				{
					SwitchLocale(localeAsset, _save: false);
				}
			}
			else
			{
				string key = ES3.LoadString("Locale", text, settings);
				LocaleAsset localeAsset = Locales.GetValueOrDefault(key, ActiveLocale);
				if (!(ActiveLocale == localeAsset) || !(LocalizationSettings.SelectedLocale == localeAsset.LocaleReference))
				{
					SwitchLocale(localeAsset, _save: false);
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogError("Failed to load saved locale: " + ex.Message);
		}
	}

	public string TTSLocaleGetCode()
	{
		LocaleAsset localeAsset = TTSLocaleGet();
		return TTSPronunciation.LocaleCodeGet(((bool)localeAsset && (bool)localeAsset.LocaleReference) ? localeAsset.LocaleReference.Identifier.Code : SemiFunc.LocaleGetCode());
	}

	public LocaleAsset TTSLocaleGet()
	{
		if (!ttsLocaleLoaded)
		{
			LoadSavedTTSLocale();
		}
		return ttsLocale;
	}

	public void SwitchTTSLocale(LocaleAsset _localeAsset)
	{
		if ((bool)_localeAsset && (!_localeAsset.Enabled || !_localeAsset.LocaleReference))
		{
			return;
		}
		if (!ttsLocaleLoaded)
		{
			LoadSavedTTSLocale();
		}
		if (ttsLocale == _localeAsset)
		{
			return;
		}
		ttsLocale = _localeAsset;
		ES3Settings settings = new ES3Settings(ES3.Location.Cache)
		{
			path = "CurrentTTSLocale.es3"
		};
		ES3.Save("TTSLocale", ttsLocale ? ttsLocale.LocaleReference.Identifier.Code : "", settings);
		try
		{
			ES3.StoreCachedFile(settings);
		}
		catch (Exception message)
		{
			Debug.LogError(message);
		}
	}

	private void LoadSavedTTSLocale()
	{
		if (ttsLocaleLoaded)
		{
			return;
		}
		ttsLocaleLoaded = true;
		try
		{
			ES3Settings settings = new ES3Settings("CurrentTTSLocale.es3", ES3.Location.File);
			if (ES3.FileExists(settings))
			{
				string key = ES3.LoadString("TTSLocale", "", settings);
				if (Locales.TryGetValue(key, out var value) && value.Enabled)
				{
					ttsLocale = value;
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogError("Failed to load the saved TTS locale: " + ex.Message);
		}
	}

	private static void RevertLocalizationOverrides()
	{
		for (int num = localizationOverrideOriginals.Count - 1; num >= 0; num--)
		{
			var (stringTable, key, text) = localizationOverrideOriginals[num];
			if ((bool)stringTable)
			{
				if (text == null)
				{
					stringTable.RemoveEntry(key);
				}
				else
				{
					StringTableEntry entry = stringTable.GetEntry(key);
					if (entry != null)
					{
						entry.Value = text;
					}
				}
			}
		}
		localizationOverrideOriginals.Clear();
	}

	private static void LoadLocalizationOverrides(Locale _locale)
	{
		RevertLocalizationOverrides();
		if ((bool)DataDirector.instance && DataDirector.instance.SettingValueFetch(DataDirector.Setting.CustomTranslations) == 0)
		{
			return;
		}
		string path = Path.Combine(Application.streamingAssetsPath, "Localizations");
		if (!Directory.Exists(path))
		{
			return;
		}
		string[] files = Directory.GetFiles(path, "*.tsv");
		foreach (string path2 in files)
		{
			string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(path2);
			try
			{
				using FileStream stream = new FileStream(path2, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
				using StreamReader streamReader = new StreamReader(stream);
				string[] array = streamReader.ReadToEnd().Split(new string[2] { "\n", "\r\n" }, StringSplitOptions.None);
				StringTable table = LocalizationSettings.StringDatabase.GetTable(fileNameWithoutExtension, _locale);
				if (table == null)
				{
					Debug.LogWarning("[Localization] Failed to load overrides for '" + fileNameWithoutExtension + "': Table not found");
					continue;
				}
				int num = 0;
				string[] array2 = array;
				foreach (string text in array2)
				{
					if (string.IsNullOrWhiteSpace(text))
					{
						continue;
					}
					string[] array3 = text.Split('\t');
					if (array3.Length == 2)
					{
						array3[1] = array3[1].Replace("\\n", "\n");
						StringTableEntry entry = table.GetEntry(array3[0]);
						if (entry != null)
						{
							localizationOverrideOriginals.Add((table, array3[0], entry.Value));
							entry.Value = array3[1];
						}
						else
						{
							localizationOverrideOriginals.Add((table, array3[0], null));
							table.AddEntry(array3[0], array3[1]);
						}
						num++;
					}
				}
				Debug.Log($"[Localization] Loaded {num} overrides for '{fileNameWithoutExtension}'.");
			}
			catch (Exception ex)
			{
				Debug.LogError("[Localization] Failed to load overrides for '" + fileNameWithoutExtension + "': " + ex.Message);
			}
		}
	}
}
