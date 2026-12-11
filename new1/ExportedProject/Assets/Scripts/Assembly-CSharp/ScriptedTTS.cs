using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

[CreateAssetMenu(fileName = "Scripted TTS", menuName = "Localization/Scripted TTS")]
public class ScriptedTTS : ScriptableObject
{
	public enum Group
	{
		Ouch = 0,
		BetrayalFarewell = 1,
		SelfDestruct = 2,
		TruckWarning = 3,
		SelfDestructCancel = 4,
		MuseumGreen = 5,
		MuseumRed = 6,
		MuseumCountdown = 7,
		LeftBehind = 8
	}

	public List<LocalizedAsset> ouch = new List<LocalizedAsset>();

	public List<LocalizedAsset> betrayalFarewell = new List<LocalizedAsset>();

	public List<LocalizedAsset> selfDestruct = new List<LocalizedAsset>();

	public List<LocalizedAsset> truckWarning = new List<LocalizedAsset>();

	public List<LocalizedAsset> selfDestructCancel = new List<LocalizedAsset>();

	public List<LocalizedAsset> museumGreen = new List<LocalizedAsset>();

	public List<LocalizedAsset> museumRed = new List<LocalizedAsset>();

	public List<LocalizedAsset> museumCountdown = new List<LocalizedAsset>();

	public List<LocalizedAsset> leftBehind = new List<LocalizedAsset>();

	public static string GetLine(Group group, int index, string english, out string localeCode)
	{
		localeCode = "en-US";
		ScriptedTTS scriptedTTS = Resources.Load<ScriptedTTS>("Scripted TTS");
		if (!scriptedTTS)
		{
			return english;
		}
		List<LocalizedAsset> list = scriptedTTS.LinesGet(group);
		if (list == null || index < 0 || index >= list.Count)
		{
			return english;
		}
		LocalizedAsset localizedAsset = list[index];
		if (!localizedAsset || !localizedAsset.IsValid())
		{
			return english;
		}
		Locale locale = LocalizationSettings.SelectedLocale;
		if (!TTSPronunciation.LocaleSupported(locale.Identifier.Code) || !localizedAsset.ExistsForLocale(locale))
		{
			locale = LocalizationSettings.ProjectLocale;
		}
		localeCode = locale.Identifier.Code;
		return localizedAsset.GetLocalizedString(locale) ?? english;
	}

	public static string GetLeftBehind(string english, out string localeCode)
	{
		localeCode = "en-US";
		Locale selectedLocale = LocalizationSettings.SelectedLocale;
		if (!selectedLocale || !TTSPronunciation.LocaleSupported(selectedLocale.Identifier.Code) || selectedLocale.Identifier.Code.Equals("en", StringComparison.OrdinalIgnoreCase) || selectedLocale.Identifier.Code.StartsWith("en-", StringComparison.OrdinalIgnoreCase))
		{
			return english;
		}
		ScriptedTTS scriptedTTS = Resources.Load<ScriptedTTS>("Scripted TTS");
		if (!scriptedTTS || scriptedTTS.leftBehind == null || scriptedTTS.leftBehind.Count == 0)
		{
			return english;
		}
		return GetLine(Group.LeftBehind, UnityEngine.Random.Range(0, scriptedTTS.leftBehind.Count), english, out localeCode);
	}

	private List<LocalizedAsset> LinesGet(Group group)
	{
		return group switch
		{
			Group.Ouch => ouch, 
			Group.BetrayalFarewell => betrayalFarewell, 
			Group.SelfDestruct => selfDestruct, 
			Group.TruckWarning => truckWarning, 
			Group.SelfDestructCancel => selfDestructCancel, 
			Group.MuseumGreen => museumGreen, 
			Group.MuseumRed => museumRed, 
			Group.MuseumCountdown => museumCountdown, 
			Group.LeftBehind => leftBehind, 
			_ => null, 
		};
	}
}
