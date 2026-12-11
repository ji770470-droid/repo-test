using System;
using Newtonsoft.Json;
using Unity.Services.RemoteConfig;
using UnityEngine;

[JsonObject(MemberSerialization.OptIn)]
[CreateAssetMenu(fileName = "MarketingMessage - ", menuName = "Other/Marketing Message", order = 0)]
public class MarketingMessage : ScriptableObject
{
	[TextArea(0, 10)]
	[JsonProperty]
	public string title;

	[TextArea(0, 10)]
	[JsonProperty]
	public string message;

	[JsonProperty]
	public string link;

	private void PreviewButton()
	{
		if (!MenuPageMain.instance)
		{
			Debug.LogWarning("Previewing your changes requires you to be on the main menu.");
		}
		else
		{
			MenuPageMain.instance.UpdateMarketingMessage();
		}
	}

	private void ImportClipboardButton()
	{
		string systemCopyBuffer = GUIUtility.systemCopyBuffer;
		if (string.IsNullOrEmpty(systemCopyBuffer))
		{
			return;
		}
		try
		{
			JsonConvert.PopulateObject(systemCopyBuffer, this);
		}
		catch (Exception ex)
		{
			Debug.LogWarning(ex);
		}
	}

	private void ImportRemoteConfigButton()
	{
		if (!Application.isPlaying || RemoteConfigService.Instance == null)
		{
			Debug.LogWarning("Importing from the remote config only works in play mode.");
			return;
		}
		if (RemoteConfigService.Instance.requestStatus != ConfigRequestStatus.Success)
		{
			Debug.LogWarning("Remote config has not been successfully imported.");
			return;
		}
		try
		{
			string json = RemoteConfigService.Instance.appConfig.GetJson("news_msg");
			if (!string.IsNullOrEmpty(json))
			{
				JsonConvert.PopulateObject(json, this);
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning(ex);
		}
	}

	private void ExportClipboardButton()
	{
		GUIUtility.systemCopyBuffer = JsonConvert.SerializeObject(this);
	}
}
