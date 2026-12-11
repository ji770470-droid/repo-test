using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

[CreateAssetMenu(fileName = "LocalizedAsset - CHOOSE.TABLE.ENTRY.asset", menuName = "Localization/Localized Asset")]
public class LocalizedAsset : ScriptableObject
{
	[Space]
	[SerializeField]
	private LocalizedString stringReference = new LocalizedString();

	public bool ExistsForLocale(Locale _locale = null)
	{
		if ((object)_locale == null)
		{
			_locale = LocalizationSettings.SelectedLocale;
		}
		if (!_locale)
		{
			return false;
		}
		return !string.IsNullOrWhiteSpace(LocalizationSettings.StringDatabase.GetTableEntry(stringReference.TableReference, stringReference.TableEntryReference, _locale, FallbackBehavior.DontUseFallback).Entry?.Value);
	}

	public string GetLocalizedString(Locale _locale = null)
	{
		if (!LocalizationSettings.SelectedLocale)
		{
			return null;
		}
		stringReference.LocaleOverride = _locale;
		return stringReference.GetLocalizedString();
	}

	public string GetLocalizedString(IList<object> _parameters, Locale _locale = null)
	{
		if (!LocalizationSettings.SelectedLocale)
		{
			return null;
		}
		stringReference.LocaleOverride = _locale;
		return stringReference.GetLocalizedString(_parameters);
	}

	public bool IsValid()
	{
		if (stringReference != null)
		{
			return !stringReference.IsEmpty;
		}
		return false;
	}

	public bool IsRightToLeft()
	{
		if ((bool)LocalizationManager.instance.ActiveLocale)
		{
			return LocalizationManager.instance.ActiveLocale.RightToLeft;
		}
		return false;
	}
}
