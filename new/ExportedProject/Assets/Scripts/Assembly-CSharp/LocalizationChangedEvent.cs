using System;
using System.Collections.Generic;
using Platforms;
using UnityEngine;
using UnityEngine.Events;
using WebSocketSharp;

public class LocalizationChangedEvent : MonoBehaviour
{
	[Serializable]
	public class PlatformLocalizedAsset
	{
		public PlatformManager.PlatformType platformType;

		public LocalizedAsset localizedAsset;
	}

	public LocalizedAsset localizedAsset;

	public List<PlatformLocalizedAsset> platformLocalizedAssets = new List<PlatformLocalizedAsset>();

	public UnityEvent<string> onLocalizationChanged;

	public UnityEvent<bool> onTextDirectionalityChanged;

	public bool localizedAssetRequired = true;

	private void Start()
	{
		LocalizationManager.instance.AddLocalizationChangedEvent(this);
		OnLocaleChange();
	}

	private void OnDestroy()
	{
		if ((bool)LocalizationManager.instance)
		{
			LocalizationManager.instance.RemoveLocalizationChangedEvent(this);
		}
	}

	public void OnLocaleChange()
	{
		LocalizedAsset localizedAsset = GetLocalizedAsset();
		string text = localizedAsset?.GetLocalizedString();
		bool arg = false;
		if ((bool)localizedAsset)
		{
			arg = localizedAsset.IsRightToLeft();
		}
		else if ((bool)LocalizationManager.instance.ActiveLocale)
		{
			arg = LocalizationManager.instance.ActiveLocale.RightToLeft;
		}
		if (text.IsNullOrEmpty() && localizedAssetRequired)
		{
			SemiLogger.LogDev("Localization missing for: " + base.gameObject.name, base.gameObject);
			return;
		}
		onLocalizationChanged?.Invoke(text);
		onTextDirectionalityChanged?.Invoke(arg);
	}

	public LocalizedAsset GetLocalizedAsset()
	{
		if (!PlatformManager.instance)
		{
			return localizedAsset;
		}
		PlatformManager.PlatformType _platformType = PlatformManager.instance.GetPlatformType();
		PlatformLocalizedAsset platformLocalizedAsset = platformLocalizedAssets.Find((PlatformLocalizedAsset x) => x.platformType == _platformType);
		if (platformLocalizedAsset == null || !platformLocalizedAsset.localizedAsset)
		{
			return localizedAsset;
		}
		return platformLocalizedAsset.localizedAsset;
	}
}
