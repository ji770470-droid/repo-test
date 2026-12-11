using Platforms;
using UnityEngine;

public class SemiLogger : MonoBehaviour
{
	[HideInCallstack]
	public static void Log(SemiFunc.User _user, object _message, GameObject _obj, Color? color, bool editorOnly, bool debugOnly)
	{
		if ((bool)SteamLobbyManager.instance && PlatformManager.instance.developerFlags.debug_logs && SemiFunc.DebugUser(_user, editorOnly, debugOnly))
		{
			string arg = ColorUtility.ToHtmlStringRGB(color ?? Color.Lerp(Color.gray, Color.white, 0.4f));
			Debug.Log($"<color=#{arg}>{_message}</color>", _obj);
		}
	}

	[HideInCallstack]
	public static void LogDev(object _message, GameObject _obj = null, Color? color = null, bool editorOnly = true, bool debugOnly = true)
	{
		Log(SemiFunc.User.None, _message, _obj, color, editorOnly, debugOnly);
	}

	[HideInCallstack]
	public static void LogAxel(object _message, GameObject _obj = null, Color? color = null, bool editorOnly = true, bool debugOnly = true)
	{
		Log(SemiFunc.User.Axel, _message, _obj, color, editorOnly, debugOnly);
	}

	[HideInCallstack]
	public static void LogJannek(object _message, GameObject _obj = null, Color? color = null, bool editorOnly = true, bool debugOnly = true)
	{
		Log(SemiFunc.User.Jannek, _message, _obj, color, editorOnly, debugOnly);
	}

	[HideInCallstack]
	public static void LogRobin(object _message, GameObject _obj = null, Color? color = null, bool editorOnly = true, bool debugOnly = true)
	{
		Log(SemiFunc.User.Robin, _message, _obj, color, editorOnly, debugOnly);
	}

	[HideInCallstack]
	public static void LogRuben(object _message, GameObject _obj = null, Color? color = null, bool editorOnly = true, bool debugOnly = true)
	{
		Log(SemiFunc.User.Ruben, _message, _obj, color, editorOnly, debugOnly);
	}

	[HideInCallstack]
	public static void LogWalter(object _message, GameObject _obj = null, Color? color = null, bool editorOnly = true, bool debugOnly = true)
	{
		Log(SemiFunc.User.Walter, _message, _obj, color, editorOnly, debugOnly);
	}

	[HideInCallstack]
	public static void LogMonika(object _message, GameObject _obj = null, Color? color = null, bool editorOnly = true, bool debugOnly = true)
	{
		Log(SemiFunc.User.Monika, _message, _obj, color, editorOnly, debugOnly);
	}

	[HideInCallstack]
	public static void LogJenson(object _message, GameObject _obj = null, Color? color = null, bool editorOnly = true, bool debugOnly = true)
	{
		Log(SemiFunc.User.Jenson, _message, _obj, color, editorOnly, debugOnly);
	}

	[HideInCallstack]
	public static void LogDanny(object _message, GameObject _obj = null, Color? color = null, bool editorOnly = true, bool debugOnly = true)
	{
		Log(SemiFunc.User.Danny, _message, _obj, color, editorOnly, debugOnly);
	}
}
