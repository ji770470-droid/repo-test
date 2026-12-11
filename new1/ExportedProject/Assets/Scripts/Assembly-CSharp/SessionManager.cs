using System;
using System.Collections.Generic;
using UnityEngine;

public class SessionManager : MonoBehaviour
{
	public static SessionManager instance;

	public string crownedPlayerSteamID;

	internal List<string> micDeviceList = new List<string>();

	internal string micDeviceCurrent;

	internal int micDeviceCurrentIndex;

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
		string[] devices = Microphone.devices;
		foreach (string item in devices)
		{
			micDeviceList.Add(item);
		}
	}

	private void Start()
	{
		string micDevice = DataDirector.instance.micDevice;
		if (!string.IsNullOrEmpty(micDevice) && Array.IndexOf(Microphone.devices, micDevice) < 0)
		{
			MicrophoneDeviceSet("");
			DataDirector.instance.SaveSettings();
		}
		else
		{
			MicrophoneDeviceSet(micDevice);
		}
	}

	private void Update()
	{
		if (SemiFunc.PerSecond(1f, this))
		{
			MicrophoneDevicesRefresh();
		}
		if (Input.GetKey(KeyCode.LeftShift) && Input.GetKey(KeyCode.LeftControl) && Input.GetKeyDown(KeyCode.F12))
		{
			DebugCommandHandler.instance?.Execute("logs");
		}
	}

	internal void MicrophoneDeviceSet(string device)
	{
		micDeviceCurrent = device;
		DataDirector.instance.micDevice = device;
		MicrophoneDevicesRefresh();
	}

	private void MicrophoneDevicesRefresh()
	{
		string[] devices = Microphone.devices;
		foreach (string item in devices)
		{
			if (!micDeviceList.Contains(item))
			{
				micDeviceList.Add(item);
			}
		}
		if (!string.IsNullOrEmpty(micDeviceCurrent) && !micDeviceList.Contains(micDeviceCurrent))
		{
			micDeviceList.Add(micDeviceCurrent);
		}
		micDeviceCurrentIndex = micDeviceList.IndexOf(micDeviceCurrent);
		if (micDeviceCurrent == "")
		{
			micDeviceCurrentIndex = micDeviceList.Count;
		}
		if (micDeviceCurrent == null)
		{
			micDeviceCurrentIndex = micDeviceList.Count + 1;
		}
		DataDirector.instance.SettingValueSet(DataDirector.Setting.MicDevice, micDeviceCurrentIndex);
	}

	public void CrownPlayer()
	{
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return;
		}
		string steamID = "";
		foreach (KeyValuePair<string, int> item in StatsManager.instance.playerHasCrown)
		{
			if (item.Value != 0)
			{
				steamID = item.Key;
			}
		}
		PunManager.instance.CrownPlayerSync(steamID);
	}

	public PlayerAvatar CrownedPlayerGet()
	{
		if (string.IsNullOrEmpty(crownedPlayerSteamID))
		{
			return null;
		}
		return SemiFunc.PlayerAvatarGetFromSteamID(crownedPlayerSteamID);
	}

	public void ResetCrown()
	{
		crownedPlayerSteamID = "";
		StatsManager.instance.playerHasCrown.Clear();
	}

	public void Reset()
	{
		crownedPlayerSteamID = "";
		StatsManager.instance.playerHasCrown.Clear();
	}
}
