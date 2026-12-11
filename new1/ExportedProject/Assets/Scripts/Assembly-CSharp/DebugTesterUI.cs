using System.Collections.Generic;
using System.Linq;
using Platforms;
using UnityEngine;

public class DebugTesterUI : MonoBehaviour
{
	public static DebugTesterUI instance;

	private string text;

	private string moduleName;

	internal bool Active;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
	}

	private void Start()
	{
		if (!Debug.isDebugBuild && !PlatformManager.instance.developerFlags.debug_console && !PlatformManager.instance.developerFlags.debug_overlay)
		{
			Object.Destroy(base.gameObject);
		}
	}

	private void OnGUI()
	{
		Active = !DebugCommandHandler.instance || DebugCommandHandler.instance.debugOverlay;
		if (Active && (bool)RecordingDirector.instance && (PlatformManager.instance.developerFlags.debug_console || PlatformManager.instance.developerFlags.debug_overlay))
		{
			Active = false;
		}
		if (!Active)
		{
			return;
		}
		if (string.IsNullOrEmpty(this.text))
		{
			if (!BuildManager.instance || !PlatformManager.instance.IsInitialised())
			{
				return;
			}
			this.text = BuildManager.instance.version.title + "\n" + PlatformManager.instance.GetUsername() + " (" + PlatformManager.instance.GetPlatformUserId() + ")";
		}
		string text = this.text;
		string text2 = SemiFunc.NetworkTrafficStatsTextGet();
		if (!string.IsNullOrEmpty(text2))
		{
			text = text2 + "\n" + text;
		}
		if (!SemiFunc.MenuLevel() && !SemiFunc.RunIsLobby() && !SemiFunc.RunIsTutorial())
		{
			text = ((!SemiFunc.IsMultiplayer()) ? "Singleplayer" : (SemiFunc.IsMasterClient() ? "Multiplayer (MC)" : "Multiplayer (CL)")) + "\n" + text;
			List<RoomVolume> currentRooms = PlayerAvatar.instance?.RoomVolumeCheck.CurrentRooms.Where((RoomVolume r) => r.Module).ToList();
			List<RoomVolume> list = currentRooms;
			if (list != null && list.Any())
			{
				if (currentRooms.All((RoomVolume r) => r.MapModule == currentRooms[0].MapModule))
				{
					moduleName = currentRooms[0].Module.name.Replace("(Clone)", "");
				}
				if (moduleName != null)
				{
					text = moduleName + "\n" + text;
				}
			}
			else
			{
				moduleName = null;
			}
		}
		else
		{
			moduleName = null;
		}
		GUIStyle gUIStyle = new GUIStyle(GUI.skin.label)
		{
			fontSize = 13,
			fontStyle = FontStyle.Bold,
			alignment = TextAnchor.LowerRight,
			wordWrap = false,
			normal = new GUIStyleState
			{
				textColor = Color.white
			}
		};
		GUIStyle style = new GUIStyle(gUIStyle)
		{
			normal = new GUIStyleState
			{
				textColor = Color.black
			}
		};
		gUIStyle.CalcMinMaxWidth(new GUIContent(text), out var minWidth, out var _);
		float x = (float)Screen.width - minWidth - 4f;
		float num = gUIStyle.CalcHeight(new GUIContent(text), minWidth);
		float y = (float)Screen.height - num - 20f;
		Rect position = new Rect(x, y, minWidth, num);
		GUI.Label(new Rect(position.x + 1f, position.y + 1f, position.width, position.height), text, style);
		GUI.Label(position, text, gUIStyle);
	}
}
