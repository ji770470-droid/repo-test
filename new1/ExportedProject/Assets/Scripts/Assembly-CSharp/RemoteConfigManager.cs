using System;
using System.Linq;
using System.Runtime.InteropServices;
using Newtonsoft.Json;
using Platforms;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using Unity.Services.RemoteConfig;
using UnityEngine;

public class RemoteConfigManager : MonoBehaviour
{
	[StructLayout(LayoutKind.Sequential, Size = 1)]
	public struct userAttributes
	{
	}

	public struct appAttributes
	{
		public string appBranch;

		public string platformType;
	}

	public struct filterAttributes
	{
		public string[] key;

		public string[] type;

		public string[] schemaId;
	}

	public static RemoteConfigManager instance;

	public bool fetching;

	private bool firstFetch = true;

	private filterAttributes lastFilterAttributes;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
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
	}

	private void Start()
	{
		if (string.IsNullOrEmpty(Application.cloudProjectId))
		{
			Debug.LogWarning("[RemoteConfig] No cloud project linked, skipping initialization.");
			return;
		}
		RemoteConfigService.Instance.SetEnvironmentID("55c5c421-60c3-4d9b-a704-971bf9c83ed4");
		if (PlatformManager.instance.IsInitialised())
		{
			RemoteConfigService.Instance.SetCustomUserID(PlatformManager.instance.GetPlatformUserId());
		}
		RemoteConfigService.Instance.FetchCompleted += ApplyRemoteConfig;
		FetchRemoteConfig();
	}

	internal async void FetchRemoteConfig(filterAttributes _filterAttributes = default(filterAttributes))
	{
		_ = 1;
		try
		{
			if (Application.internetReachability == NetworkReachability.NotReachable)
			{
				return;
			}
			if (UnityServices.State == ServicesInitializationState.Uninitialized)
			{
				InitializationOptions initializationOptions = new InitializationOptions();
				initializationOptions.SetEnvironmentName("production");
				await UnityServices.InitializeAsync(initializationOptions);
			}
			if (!AuthenticationService.Instance.IsSignedIn)
			{
				await AuthenticationService.Instance.SignInAnonymouslyAsync();
				Debug.Log("Unity - Player ID: " + AuthenticationService.Instance.PlayerId);
			}
			if (!fetching)
			{
				fetching = true;
				lastFilterAttributes = _filterAttributes;
				userAttributes userAttributes2 = default;
				appAttributes appAttributes2 = default;
				if (PlatformManager.instance.IsInitialised())
				{
					appAttributes2.appBranch = PlatformManager.instance.GetGameBranch();
					appAttributes2.platformType = PlatformManager.instance.GetPlatformType().ToString();
				}
				RemoteConfigService.Instance.FetchConfigs(userAttributes2, appAttributes2, _filterAttributes);
			}
		}
		catch (Exception message)
		{
			Debug.LogError(message);
		}
	}

	private void OnDestroy()
	{
		RemoteConfigService.Instance.FetchCompleted -= ApplyRemoteConfig;
	}

	private void ApplyRemoteConfig(ConfigResponse configResponse)
	{
		fetching = false;
		if (configResponse.status != ConfigRequestStatus.Success)
		{
			return;
		}
		switch (configResponse.requestOrigin)
		{
		case ConfigOrigin.Default:
			Debug.Log("[RemoteConfig] No settings loaded this session and no local cache file exists; using default values.");
			break;
		case ConfigOrigin.Cached:
			Debug.Log("[RemoteConfig] No settings loaded this session; using cached values from a previous session.");
			break;
		case ConfigOrigin.Remote:
			Debug.Log("[RemoteConfig] New settings loaded this session; update values accordingly.");
			break;
		}
		if (!Application.isEditor)
		{
			if (lastFilterAttributes.key == null || lastFilterAttributes.key.Length == 0 || lastFilterAttributes.key.Contains("news_msg"))
			{
				try
				{
					string json = RemoteConfigService.Instance.appConfig.GetJson("news_msg");
					if ((bool)MenuManager.instance)
					{
						JsonConvert.PopulateObject(json, MenuManager.instance.marketingMessage);
						if ((bool)MenuPageMain.instance)
						{
							MenuPageMain.instance.UpdateMarketingMessage();
						}
					}
				}
				catch (Exception message)
				{
					Debug.LogWarning(message);
				}
			}
			if (lastFilterAttributes.key == null || lastFilterAttributes.key.Length == 0 || lastFilterAttributes.key.Contains("dev_flags"))
			{
				try
				{
					string json2 = RemoteConfigService.Instance.appConfig.GetJson("dev_flags");
					if ((bool)PlatformManager.instance)
					{
						bool debug_console = PlatformManager.instance.developerFlags.debug_console;
						bool debug_overlay = PlatformManager.instance.developerFlags.debug_overlay;
						JsonConvert.PopulateObject(json2, PlatformManager.instance.developerFlags);
						if (Enum.TryParse<SemiFunc.User>(PlatformManager.instance.developerFlags.debug_user, ignoreCase: true, out var result) && result != PlatformManager.instance.developerUser)
						{
							PlatformManager.instance.developerUser = result;
							Debug.Log("DEVELOPER MODE: " + result.ToString().ToUpper() + " (REMOTE CONFIG)");
						}
						if ((bool)DebugCommandHandler.instance)
						{
							if (debug_console != PlatformManager.instance.developerFlags.debug_console)
							{
								DebugCommandHandler.instance.RegisterDevCommands();
							}
							if (firstFetch && !Debug.isDebugBuild)
							{
								if (PlatformManager.instance.developerFlags.debug_overlay)
								{
									DebugCommandHandler.instance.debugOverlay = true;
								}
							}
							else if (!firstFetch && !PlatformManager.instance.developerFlags.debug_console && debug_overlay != PlatformManager.instance.developerFlags.debug_overlay)
							{
								DebugCommandHandler.instance.debugOverlay = PlatformManager.instance.developerFlags.debug_overlay;
							}
						}
					}
				}
				catch (Exception message2)
				{
					Debug.LogWarning(message2);
				}
			}
		}
		firstFetch = false;
	}
}
