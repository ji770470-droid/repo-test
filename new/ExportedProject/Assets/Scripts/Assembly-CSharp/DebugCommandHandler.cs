using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Photon.Pun;
using Platforms;
using UnityEngine;

public class DebugCommandHandler : MonoBehaviour
{
	public class ChatCommand
	{
		public string Name { get; }

		public string Description { get; }

		public Action<bool, string[]> Execute { get; }

		public Func<bool, string, string[], List<string>> Suggest { get; }

		public Func<bool> IsEnabled { get; }

		public bool IsDebug { get; }

		public ChatCommand(string name, string description, Action<bool, string[]> execute, Func<bool, string, string[], List<string>> suggest = null, Func<bool> isEnabled = null, bool debugOnly = true)
		{
			Name = name.ToLower();
			Description = description;
			Execute = execute;
			Suggest = suggest ?? new Func<bool, string, string[], List<string>>(DefaultSuggest);
			IsEnabled = isEnabled ?? ((Func<bool>)(() => true));
			IsDebug = debugOnly;
		}

		private List<string> DefaultSuggest(bool isDebugConsole, string partial, string[] args)
		{
			return new List<string>();
		}
	}

	public enum WIPTypes
	{
		Cosmetic = 0,
		Enemy = 1,
		Item = 2,
		Level = 3,
		Module = 4,
		Valuable = 5
	}

	private struct ItemFloorSpot
	{
		public Item item;

		public Vector3 position;

		public Quaternion rotation;

		public float radius;
	}

	public static DebugCommandHandler instance;

	internal readonly Dictionary<string, ChatCommand> _commands = new Dictionary<string, ChatCommand>();

	internal readonly HashSet<string> _devCommands = new HashSet<string>();

	internal List<string> cmdHistory = new List<string>();

	private List<PrefabRef> debugStartRooms = new List<PrefabRef>();

	private List<PrefabRef> debugModules = new List<PrefabRef>();

	private Level moduleLevel;

	private PrefabRef moduleStartRoom;

	private PrefabRef moduleObject;

	internal bool debugOverlay = true;

	internal bool infiniteEnergy;

	internal bool hideGrabber;

	internal bool hideItemLabels;

	internal bool godMode;

	internal bool arenaRaceLoop;

	internal List<string> enemyNoVision = new List<string>();

	private bool debugFreeCam;

	private Vector3 freecamPosition;

	private Vector3 freecamSmoothedPosition;

	private Vector3 freecamVelocity;

	private float freecamSpeed = 12f;

	private bool freecamSmoothing;

	private const float FreecamSmoothTime = 0.2f;

	private const float FreecamRotationSmoothAtRest = 40f;

	private const float FreecamRotationSmoothAtMaxSpeed = 8f;

	private List<InputKey> freecamKeysToDisable = new List<InputKey>
	{
		InputKey.Movement,
		InputKey.Jump,
		InputKey.Map,
		InputKey.Crouch,
		InputKey.Sprint,
		InputKey.Scroll
	};

	private List<InputKey> freecamKeysToDisableMenu = new List<InputKey>
	{
		InputKey.Movement,
		InputKey.Jump,
		InputKey.Map,
		InputKey.Crouch,
		InputKey.Sprint
	};

	internal HashSet<WIPTypes> wipTypes = new HashSet<WIPTypes>();

	private Coroutine itemFloorCoroutine;

	private const float ItemFloorStartRadius = 1.6f;

	private const float ItemFloorMaxRadius = 14f;

	private const float ItemFloorSpiralPitch = 1.1f;

	private const float ItemFloorSpiralStep = 0.15f;

	private const float ItemFloorGap = 0.2f;

	private const float ItemFloorHeightTolerance = 0.6f;

	private const float ItemFloorDropHeight = 0.1f;

	private const float ItemFloorSpawnDelayTime = 0.04f;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	public void Register(ChatCommand cmd)
	{
		if (cmd == null)
		{
			throw new ArgumentNullException("cmd");
		}
		if (!_commands.TryAdd(cmd.Name, cmd))
		{
			Debug.LogWarning("Command '" + cmd.Name + "' is already registered.");
		}
	}

	public void RegisterDev(ChatCommand cmd)
	{
		Register(cmd);
		_devCommands.Add(cmd.Name);
	}

	public void Unregister(string cmdName)
	{
		if (cmdName == null)
		{
			throw new ArgumentNullException("cmdName");
		}
		_devCommands.Remove(cmdName);
		_commands.Remove(cmdName);
	}

	internal bool Execute(string input, bool isDebugConsole = false)
	{
		if (string.IsNullOrWhiteSpace(input))
		{
			return false;
		}
		string[] array = input.TrimStart('/').Split(' ', StringSplitOptions.RemoveEmptyEntries);
		if (array.Length == 0)
		{
			return false;
		}
		string[] arg = array.Skip(1).ToArray();
		if (!_commands.TryGetValue(array[0].ToLower(), out var value) || !value.IsEnabled() || (!isDebugConsole && value.IsDebug))
		{
			return false;
		}
		try
		{
			value.Execute?.Invoke(isDebugConsole, arg);
			if (array[0].ToLower() != "clearhistory")
			{
				string cmdNameForHistory = "/" + input.TrimStart('/').TrimEnd();
				cmdHistory = cmdHistory.Where((string x) => x != cmdNameForHistory).ToList();
				cmdHistory.Add(cmdNameForHistory);
				if (cmdHistory.Count > 10)
				{
					cmdHistory.RemoveAt(0);
				}
			}
		}
		catch (Exception message)
		{
			Debug.LogError(message);
		}
		return true;
	}

	internal List<string> GetSuggestions(string partial, bool isDebugConsole = false)
	{
		if (partial == null)
		{
			partial = string.Empty;
		}
		if (partial == "" && cmdHistory.Count > 0)
		{
			return cmdHistory.AsEnumerable().Reverse().ToList();
		}
		string[] tokens = partial.TrimStart('/').Split(' ');
		switch (tokens.Length)
		{
		case 0:
			return (from kvp in _commands
				where kvp.Value.IsEnabled() && (isDebugConsole || !kvp.Value.IsDebug)
				orderby kvp.Value.IsDebug, kvp.Key
				select "/" + kvp.Key).ToList();
		case 1:
			return (from kvp in _commands
				where kvp.Value.IsEnabled() && (isDebugConsole || !kvp.Value.IsDebug) && kvp.Key.StartsWith(tokens[0].ToLower())
				orderby kvp.Value.IsDebug, kvp.Key
				select "/" + kvp.Key).ToList();
		default:
		{
			string[] array = tokens.Skip(1).ToArray();
			if (!_commands.TryGetValue(tokens[0].ToLower(), out var value) || !value.IsEnabled() || (!isDebugConsole && value.IsDebug))
			{
				return new List<string>();
			}
			string arg = ((array.Length != 0) ? array[^1] : string.Empty);
			return value.Suggest?.Invoke(isDebugConsole, arg, array) ?? new List<string>();
		}
		}
	}

	public void CommandSuccessEffect()
	{
		MenuManager.instance?.MenuEffectClick(MenuManager.MenuClickEffectType.Confirm, null, 1f, 1f, soundOnly: true);
	}

	public void CommandFailedEffect()
	{
		MenuManager.instance?.MenuEffectClick(MenuManager.MenuClickEffectType.Deny, null, 1f, 1f, soundOnly: true);
	}

	public bool IsInGame()
	{
		if (!SemiFunc.IsSplashScreen() && !SemiFunc.IsMainMenu())
		{
			return !SemiFunc.RunIsTutorial();
		}
		return false;
	}

	private void Awake()
	{
		debugOverlay = Debug.isDebugBuild && !Application.isEditor;
		if (instance == null)
		{
			instance = this;
		}
		else if (instance != this)
		{
			instance.debugFreeCam = false;
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}

	private void ResetLevelProgress()
	{
		if (!SemiFunc.RunIsLobbyMenu() && !SemiFunc.RunIsShop() && StatsManager.instance.savedLobbyTypes.Contains(GameManager.instance.lobbyType))
		{
			RunManager.instance.ResetProgress();
			if (!string.IsNullOrEmpty(StatsManager.instance.saveFileCurrent) && File.Exists(Application.persistentDataPath + "/saves/" + StatsManager.instance.saveFileCurrent + "/" + StatsManager.instance.saveFileCurrent + ".es3"))
			{
				StatsManager.instance.LoadGame(StatsManager.instance.saveFileCurrent, null);
			}
			else
			{
				StatsManager.instance.SaveFileCreate(StatsManager.instance.saveFileCurrent);
			}
		}
	}

	private void SemiWorldTextCommand(string[] _args)
	{
		string text = string.Join(" ", _args);
		if (string.IsNullOrWhiteSpace(text))
		{
			SemiWorldTextCommandFailed("usage: semiworldtext <text>");
			return;
		}
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarLocal();
		if (!playerAvatar)
		{
			SemiWorldTextCommandFailed("no local player found");
			return;
		}
		SemiWorldText semiWorldText = null;
		float num = float.PositiveInfinity;
		SemiWorldText[] array = UnityEngine.Object.FindObjectsByType<SemiWorldText>(FindObjectsSortMode.None);
		foreach (SemiWorldText semiWorldText2 in array)
		{
			if (semiWorldText2.isActiveAndEnabled)
			{
				float sqrMagnitude = (semiWorldText2.transform.position - playerAvatar.transform.position).sqrMagnitude;
				if (!(sqrMagnitude >= num))
				{
					semiWorldText = semiWorldText2;
					num = sqrMagnitude;
				}
			}
		}
		if (!semiWorldText)
		{
			SemiWorldTextCommandFailed("no active SemiWorldText found");
			return;
		}
		float num2 = SemiWorldTextReadingDuration(text);
		if (!semiWorldText.ShowTextFromCommand(text, num2))
		{
			SemiWorldTextCommandFailed("could not send the text... check the nearest anchor's PhotonView or run the command as host");
			return;
		}
		CommandSuccessEffect();
		DebugConsoleUI.instance?.SetResponseText($"world text sent for {num2:0.0} seconds", Color.white);
	}

	private static float SemiWorldTextReadingDuration(string _text)
	{
		int count = Regex.Matches(_text, "\\S+").Count;
		int lengthInTextElements = new StringInfo(_text).LengthInTextElements;
		return Mathf.Max(3f, 1.5f + Mathf.Max((float)count / 3f, (float)lengthInTextElements / 12f));
	}

	private void SemiWorldTextCommandFailed(string _message)
	{
		CommandFailedEffect();
		DebugConsoleUI.instance?.SetResponseText(_message, Color.red);
	}

	private void SemiWorldTextSequenceCommand(string[] _args)
	{
		if (_args.Length != 0)
		{
			SemiWorldTextCommandFailed("usage: semiworldtextsequence");
			return;
		}
		PlayerAvatar playerAvatar = SemiFunc.PlayerAvatarLocal();
		if (!playerAvatar)
		{
			SemiWorldTextCommandFailed("no local player found");
			return;
		}
		SemiWorldTextSequence semiWorldTextSequence = null;
		float num = float.PositiveInfinity;
		SemiWorldTextSequence[] array = UnityEngine.Object.FindObjectsByType<SemiWorldTextSequence>(FindObjectsSortMode.None);
		foreach (SemiWorldTextSequence semiWorldTextSequence2 in array)
		{
			if (semiWorldTextSequence2.isActiveAndEnabled)
			{
				float sqrMagnitude = (semiWorldTextSequence2.transform.position - playerAvatar.transform.position).sqrMagnitude;
				if (!(sqrMagnitude >= num))
				{
					semiWorldTextSequence = semiWorldTextSequence2;
					num = sqrMagnitude;
				}
			}
		}
		if (!semiWorldTextSequence)
		{
			SemiWorldTextCommandFailed("no active SemiWorldTextSequence found");
			return;
		}
		if (!semiWorldTextSequence.StartSequenceFromCommand())
		{
			SemiWorldTextCommandFailed("could not start the sequence.. check its PhotonView or run the command as host");
			return;
		}
		CommandSuccessEffect();
		DebugConsoleUI.instance?.SetResponseText("nearest world text sequence start sent", Color.white);
	}

	internal void RegisterDevCommands()
	{
		if (!PlatformManager.instance)
		{
			return;
		}
		if (PlatformManager.instance.developerFlags.debug_console)
		{
			debugStartRooms = Resources.LoadAll<GameObject>("Level/Debug/Start Room").Select((GameObject module) =>
			{
				PrefabRef prefabRef = new PrefabRef();
				prefabRef.SetPrefab(module);
				return prefabRef;
			}).OrderBy((PrefabRef x) => x.PrefabName, StringComparer.OrdinalIgnoreCase)
				.ToList();
			debugModules = Resources.LoadAll<GameObject>("Level/Debug/Modules").Select((GameObject module) =>
			{
				PrefabRef prefabRef = new PrefabRef();
				prefabRef.SetPrefab(module);
				return prefabRef;
			}).OrderBy((PrefabRef x) => x.PrefabName, StringComparer.OrdinalIgnoreCase)
				.ToList();
			RegisterDev(new ChatCommand("semiworldtextsequence", "start the nearest world text sequence", (bool _isDebugConsole, string[] _args) =>
			{
				SemiWorldTextSequenceCommand(_args);
			}, null, () => IsInGame()));
			RegisterDev(new ChatCommand("semiworldtext", "show text at the nearest world text", (bool _isDebugConsole, string[] _args) =>
			{
				SemiWorldTextCommand(_args);
			}, null, () => IsInGame()));
			RegisterDev(new ChatCommand("freecam", "Toggle freecam", (bool isDebugConsole, string[] args) =>
			{
				if (args.Length == 0 || !float.TryParse(args[0], out var result))
				{
					freecamPosition = GameDirector.instance.MainCamera.transform.position;
					freecamSmoothedPosition = freecamPosition;
					freecamVelocity = Vector3.zero;
					debugFreeCam = !debugFreeCam;
					Debug.Log($"Command Used: /freecam toggle {debugFreeCam}");
				}
				else if (result < 0.1f)
				{
					if (debugFreeCam)
					{
						debugFreeCam = false;
						Debug.Log($"Command Used: /freecam toggle {debugFreeCam}");
					}
				}
				else
				{
					if (!debugFreeCam)
					{
						freecamPosition = GameDirector.instance.MainCamera.transform.position;
						freecamSmoothedPosition = freecamPosition;
						freecamVelocity = Vector3.zero;
						debugFreeCam = true;
						Debug.Log($"Command Used: /freecam toggle {debugFreeCam}");
					}
					freecamSpeed = Mathf.Clamp(result, 0.1f, 100f);
				}
				CommandSuccessEffect();
				DebugConsoleUI.instance?.SetResponseText(debugFreeCam ? $"Freecam: <color=green>Enabled</color> (Speed: <color=green>{freecamSpeed:0.##}</color>)" : "Freecam: <color=red>Disabled</color>", Color.white);
			}, null, () => !SemiFunc.RunIsLobbyMenu() && IsInGame()));
			RegisterDev(new ChatCommand("fcsmooth", "Toggle freecam movement and look smoothing, eases acceleration/deceleration", (bool isDebugConsole, string[] args) =>
			{
				freecamSmoothing = !freecamSmoothing;
				if (!freecamSmoothing)
				{
					freecamVelocity = Vector3.zero;
				}
				Debug.Log($"Command Used: /fcsmooth toggle {freecamSmoothing}");
				CommandSuccessEffect();
				DebugConsoleUI.instance?.SetResponseText(freecamSmoothing ? "Freecam Smoothing: <color=green>Enabled</color>" : "Freecam Smoothing: <color=red>Disabled</color>", Color.white);
			}, null, () => !SemiFunc.RunIsLobbyMenu() && IsInGame()));
			RegisterDev(new ChatCommand("maxplayers", "Change the max player count", (bool isDebugConsole, string[] args) =>
			{
				if (args.Length == 0 || !int.TryParse(args[0], out var result))
				{
					CommandFailedEffect();
				}
				else if (result < 2 || result > GameManager.instance.maxPlayersPhoton)
				{
					CommandFailedEffect();
				}
				else
				{
					GameManager.instance.SetMaxPlayers(result);
					Debug.Log($"Command Used: /maxplayers {result}");
					CommandSuccessEffect();
					DebugConsoleUI.instance?.SetResponseText($"Max Players: <color=green>{GameManager.instance.maxPlayers}</color>", Color.white);
				}
			}, (bool isDebugConsole, string partial, string[] args) => (args.Length > 1) ? new List<string>() : (from n in Enumerable.Range(2, GameManager.instance.maxPlayersPhoton - 1)
				select n.ToString() into g
				where args.Length == 0 || g.StartsWith(args[0])
				select g).ToList(), SemiFunc.IsMasterClient));
			RegisterDev(new ChatCommand("overlay", "Toggle debug overlay", (bool isDebugConsole, string[] args) =>
			{
				debugOverlay = !debugOverlay;
				CommandSuccessEffect();
				DebugConsoleUI.instance?.SetResponseText(debugOverlay ? "Debug Overlay: <color=green>Enabled</color>" : "Debug Overlay: <color=red>Disabled</color>", Color.white);
			}));
			return;
		}
		foreach (string item in _devCommands.ToList())
		{
			Unregister(item);
		}
	}

	private void Start()
	{
		Register(new ChatCommand("cinematic", "Disables the hud", (bool isDebugConsole, string[] args) =>
		{
			GameDirector.instance.CommandRecordingDirectorToggle();
			CommandSuccessEffect();
		}, null, () => !SemiFunc.RunIsLobbyMenu() && IsInGame(), debugOnly: false));
		Register(new ChatCommand("clearhistory", "Clears the command history", (bool isDebugConsole, string[] args) =>
		{
			cmdHistory.Clear();
			CommandSuccessEffect();
		}));
		Register(new ChatCommand("cosmetic", "Various commands for cosmetics", (bool isDebugConsole, string[] args) =>
		{
			if (args.Length == 0)
			{
				CommandFailedEffect();
			}
			else
			{
				string typedRest = string.Join(' ', args.Skip(1));
				switch (args[0])
				{
				case "import":
				{
					string[] array = typedRest.Split('|');
					if (array.Length == 2)
					{
						foreach (int item2 in MetaManager.instance.cosmeticEquipped.ToList())
						{
							if (item2 >= 0 && item2 < MetaManager.instance.cosmeticAssets.Count)
							{
								CosmeticAsset cosmeticAsset2 = MetaManager.instance.cosmeticAssets[item2];
								MetaManager.instance.CosmeticUnequip(cosmeticAsset2, _isPreview: false);
							}
						}
						List<int> list = (from s in array[0].Split(',')
							select (!int.TryParse(s, out var result)) ? (-1) : result).ToList();
						int num = 0;
						foreach (int item3 in list)
						{
							if (item3 >= 0 && item3 < MetaManager.instance.cosmeticAssets.Count && MetaManager.instance.cosmeticUnlocks.Contains(item3))
							{
								CosmeticAsset cosmeticAssetNew = MetaManager.instance.cosmeticAssets[item3];
								if (MetaManager.instance.CosmeticEquip(cosmeticAssetNew, _isPreview: false))
								{
									num++;
								}
							}
						}
						List<int> list2 = (from s in array[1].Split(',')
							select (!int.TryParse(s, out var result)) ? (-1) : result).ToList();
						int num2 = 0;
						for (int num3 = 0; num3 < list2.Count; num3++)
						{
							if (num3 >= 0 && num3 < MetaManager.instance.colorsEquipped.Length)
							{
								int colorID = list2[num3];
								MetaManager.instance.CosmeticColorSet(num3, colorID);
								num2++;
							}
						}
						MetaManager.instance.Save();
						MetaManager.instance.CosmeticPreviewSet(_state: false);
						MetaManager.instance.CosmeticPlayerUpdateLocal(_synced: true);
						Debug.Log("Command Used: /cosmetic import " + typedRest);
						CommandSuccessEffect();
						DebugConsoleUI.instance?.SetResponseText($"Cosmetic Import: Equipped {num}/{list.Count} cosmetics and {num2}/{list2.Count} colors", Color.white);
						return;
					}
					break;
				}
				case "export":
				{
					string text = string.Join(",", MetaManager.instance.cosmeticEquipped);
					string text2 = string.Join(",", MetaManager.instance.colorsEquipped);
					string text3 = text + "|" + text2;
					GUIUtility.systemCopyBuffer = "/cosmetic import " + text3;
					Debug.Log("Command Used: /cosmetic export " + text3);
					CommandSuccessEffect();
					DebugConsoleUI.instance?.SetResponseText("Cosmetic Export: Copied to clipboard", Color.white);
					return;
				}
				case "clearhistory":
					if (isDebugConsole && Debug.isDebugBuild)
					{
						MetaManager.instance.cosmeticHistory.Clear();
						Debug.Log("Command Used: /cosmetic clearhistory");
						CommandSuccessEffect();
						DebugConsoleUI.instance?.SetResponseText("Cosmetic History: Cleared", Color.white);
						return;
					}
					break;
				case "unlock":
					if (isDebugConsole && Debug.isDebugBuild)
					{
						if (typedRest == "all")
						{
							if (MetaManager.instance.CosmeticUnlockAll())
							{
								Debug.Log("Command Used: /cosmetic unlock all");
								CommandSuccessEffect();
								DebugConsoleUI.instance?.SetResponseText("Cosmetic Unlock: All", Color.white);
								return;
							}
						}
						else
						{
							CosmeticAsset cosmeticAsset = MetaManager.instance.cosmeticAssets.FirstOrDefault((CosmeticAsset x) => Regex.Replace(x.name, "^Cosmetic - ", "").ToLower() == typedRest.ToLower());
							if ((bool)cosmeticAsset && MetaManager.instance.CosmeticUnlock(cosmeticAsset))
							{
								Debug.Log("Command Used: /cosmetic unlock " + cosmeticAsset.name);
								CommandSuccessEffect();
								DebugConsoleUI.instance?.SetResponseText("Cosmetic Unlock: " + cosmeticAsset.name, Color.white);
								return;
							}
						}
					}
					break;
				}
				CommandFailedEffect();
			}
		}, (bool isDebugConsole, string partial, string[] args) =>
		{
			List<string> list = new List<string> { "export", "import" };
			if (isDebugConsole && Debug.isDebugBuild)
			{
				list = (from x in list.Concat(new List<string> { "clearhistory", "unlock" })
					orderby x
					select x).ToList();
			}
			if (args.Length <= 1)
			{
				return list.Where((string g) => args.Length == 0 || g.ToLower().StartsWith(args[0].ToLower())).ToList();
			}
			List<string> source = new List<string>();
			if (args[0] == "unlock" && isDebugConsole && Debug.isDebugBuild)
			{
				source = (from x in MetaManager.instance.cosmeticAssets
					where (bool)x && !MetaManager.instance.cosmeticUnlocks.Contains(MetaManager.instance.cosmeticAssets.IndexOf(x)) && x.prefab.IsValid()
					select Regex.Replace(x.name, "^Cosmetic - ", "").ToLower() into x
					orderby x
					select x).Prepend("all").ToList();
			}
			string typedRest = ((args.Length > 1) ? string.Join(' ', args[1..]).ToLower() : "");
			if (!string.IsNullOrEmpty(typedRest))
			{
				source = source.Where((string x) => x.StartsWith(typedRest)).ToList();
			}
			return source.OrderBy((string x) => x).ToList();
		}, () => (bool)MetaManager.instance && MetaManager.instance.saveReady));
		Register(new ChatCommand("greenscreen", "Toggles a green screen", (bool isDebugConsole, string[] args) =>
		{
			GameDirector.instance.CommandGreenScreenToggle();
			CommandSuccessEffect();
		}, null, () => !SemiFunc.RunIsLobbyMenu() && IsInGame(), debugOnly: false));
		Register(new ChatCommand("help", "List all enabled commands", (bool isDebugConsole, string[] args) =>
		{
			List<ChatCommand> list = (from chatCommand2 in _commands.Values
				where isDebugConsole || !chatCommand2.IsDebug
				orderby chatCommand2.IsDebug, chatCommand2.Name
				select chatCommand2).ToList();
			if (args.Length == 0)
			{
				List<ChatCommand> list2 = list.Where((ChatCommand x) => x.IsEnabled()).ToList();
				if (list2.Count > 0)
				{
					Debug.Log("Enabled Commands:");
					foreach (ChatCommand item4 in list2)
					{
						Debug.Log(item4.Name + " - " + item4.Description);
					}
				}
				List<ChatCommand> list3 = list.Where((ChatCommand x) => !x.IsEnabled()).ToList();
				if (list3.Count > 0)
				{
					Debug.Log("Disabled Commands:");
					foreach (ChatCommand item5 in list3)
					{
						Debug.Log(item5.Name + " - " + item5.Description);
					}
				}
				DebugConsoleUI.instance?.SetResponseText($"Check the Player.log file for the list of commands\nEnabled Commands: <color=green>{list2.Count}/{list.Count}</color>", Color.white);
				CommandSuccessEffect();
			}
			else
			{
				ChatCommand chatCommand = list.FirstOrDefault((ChatCommand chatCommand2) => chatCommand2.Name == args[0]);
				if (chatCommand == null)
				{
					DebugConsoleUI.instance?.SetResponseText("No command named '" + args[0] + "'.", Color.red);
					CommandFailedEffect();
				}
				else
				{
					Debug.Log(chatCommand.Name + ": " + chatCommand.Description);
					DebugConsoleUI.instance?.SetResponseText("<color=green>" + chatCommand.Name + "</color>: " + chatCommand.Description, Color.white);
					CommandSuccessEffect();
				}
			}
		}, (bool isDebugConsole, string partial, string[] args) => (args.Length > 1) ? new List<string>() : (from chatCommand in _commands.Values
			where chatCommand.IsEnabled() && (isDebugConsole || !chatCommand.IsDebug)
			orderby chatCommand.IsDebug, chatCommand.Name
			select chatCommand.Name into n
			where n.StartsWith(partial)
			select n).ToList(), null, debugOnly: false));
		Register(new ChatCommand("hideitemlabels", "Hides the item label whilst grabbing an item", (bool isDebugConsole, string[] args) =>
		{
			hideItemLabels = !hideItemLabels;
			Debug.Log($"Command Used: /hideitemlabels {hideItemLabels}");
			CommandSuccessEffect();
			DebugConsoleUI.instance?.SetResponseText(hideItemLabels ? "Item Labels: <color=red>Hidden</color>" : "Item Labels: <color=green>Visible</color>", Color.white);
		}, null, () => IsInGame(), debugOnly: false));
		Register(new ChatCommand("hidegrabber", "Disables the visuals for the phys grabber", (bool isDebugConsole, string[] args) =>
		{
			hideGrabber = !hideGrabber;
			if ((bool)PhysGrabber.instance)
			{
				if (hideGrabber)
				{
					PhysGrabber.instance.physGrabPointVisual1.SetActive(value: false);
					PhysGrabber.instance.physGrabBeamComponent.lineRenderer.enabled = false;
				}
				else
				{
					PhysGrabber.instance.physGrabPointVisual1.SetActive(value: true);
					if (PhysGrabber.instance.physGrabBeamActive)
					{
						PhysGrabber.instance.physGrabBeamComponent.lineRenderer.enabled = true;
					}
				}
			}
			Debug.Log($"Command Used: /hidegrabber {hideGrabber}");
			CommandSuccessEffect();
			DebugConsoleUI.instance?.SetResponseText(hideGrabber ? "Phys Grabber: <color=red>Hidden</color>" : "Phys Grabber: <color=green>Visible</color>", Color.white);
		}, null, () => IsInGame(), debugOnly: false));
		Register(new ChatCommand("logs", "Opens the Player.log file", (bool isDebugConsole, string[] args) =>
		{
			string text = Application.persistentDataPath + "/Player.log";
			if (File.Exists(text))
			{
				SemiFunc.OpenFile(text);
			}
			else
			{
				Debug.LogWarning("Log file not found at: " + text);
			}
			CommandSuccessEffect();
		}, null, null, debugOnly: false));
		Register(new ChatCommand("configreload", "Reloads the remote config", (bool isDebugConsole, string[] args) =>
		{
			RemoteConfigManager.instance.FetchRemoteConfig();
			Debug.Log("Command Used: /configreload");
			CommandSuccessEffect();
			DebugConsoleUI.instance?.SetResponseText("Reloading Remote Config", Color.white);
		}, null, null, debugOnly: false));
		Register(new ChatCommand("saves", "Opens the saves folder", (bool isDebugConsole, string[] args) =>
		{
			string text = Application.persistentDataPath + "/saves/";
			if (Directory.Exists(text))
			{
				SemiFunc.OpenFile(text);
			}
			else
			{
				Debug.LogWarning("Saves folder not found at: " + text);
			}
			CommandSuccessEffect();
		}, null, null, debugOnly: false));
		Register(new ChatCommand("cash", "Set current cash amount", (bool isDebugConsole, string[] args) =>
		{
			if (args.Length == 0 || !int.TryParse(args[0], out var result))
			{
				CommandFailedEffect();
			}
			else
			{
				SemiFunc.StatSetRunCurrency(result);
				if ((bool)RoundDirector.instance.extractionPointCurrent)
				{
					RoundDirector.instance.extractionPointCurrent.UpdateHaulTextShop();
				}
				Debug.Log($"Command Used: /cash {result}");
				CommandSuccessEffect();
			}
		}, (bool isDebugConsole, string partial, string[] args) => (args.Length > 1) ? new List<string>() : new List<string> { "0", "5", "10", "50", "100" }.Where((string g) => args.Length == 0 || g.StartsWith(args[0])).ToList(), () => IsInGame() && SemiFunc.IsMasterClientOrSingleplayer()));
		Register(new ChatCommand("despawnenemies", "Despawn all enemies", (bool isDebugConsole, string[] args) =>
		{
			int num = 0;
			foreach (EnemyParent item6 in EnemyDirector.instance.enemiesSpawned.ToList())
			{
				if ((bool)item6 && item6.Spawned)
				{
					num++;
					item6.SpawnedTimerSet(0f);
					item6.DespawnedTimerSet(10f);
				}
			}
			Debug.Log("Command Used: /despawnenemies");
			CommandSuccessEffect();
			DebugConsoleUI.instance?.SetResponseText($"Enemies Despawned: <color=green>{num}</color>", Color.white);
		}, null, () => !SemiFunc.RunIsLobbyMenu() && IsInGame() && SemiFunc.IsMasterClientOrSingleplayer()));
		Register(new ChatCommand("enemyspawnclose", "Toggle enemy spawn close", (bool isDebugConsole, string[] args) =>
		{
			EnemyDirector.instance.debugSpawnClose = !EnemyDirector.instance.debugSpawnClose;
			Debug.Log($"Command Used: /enemyspawnclose {EnemyDirector.instance.debugSpawnClose}");
			CommandSuccessEffect();
			DebugConsoleUI.instance?.SetResponseText(EnemyDirector.instance.debugSpawnClose ? "Enemy Spawn Close: <color=green>Enabled</color>" : "Enemy Spawn Close: <color=red>Disabled</color>", Color.white);
		}, null, () => !SemiFunc.RunIsLobbyMenu() && IsInGame() && SemiFunc.IsMasterClientOrSingleplayer()));
		Register(new ChatCommand("enemyspawnidle", "Toggle enemy spawn idle pause", (bool isDebugConsole, string[] args) =>
		{
			EnemyDirector.instance.debugNoSpawnIdlePause = !EnemyDirector.instance.debugNoSpawnIdlePause;
			Debug.Log($"Command Used: /enemyspawnidle {!EnemyDirector.instance.debugNoSpawnIdlePause}");
			CommandSuccessEffect();
			DebugConsoleUI.instance?.SetResponseText(EnemyDirector.instance.debugNoSpawnIdlePause ? "Enemy Spawn Idle Timer: <color=red>Disabled</color>" : "Enemy Spawn Idle Timer: <color=green>Enabled</color>", Color.white);
		}, null, () => !SemiFunc.RunIsLobbyMenu() && IsInGame() && SemiFunc.IsMasterClientOrSingleplayer()));
		Register(new ChatCommand("energy", "Toggle infinite energy", (bool isDebugConsole, string[] args) =>
		{
			infiniteEnergy = !infiniteEnergy;
			PlayerController.instance.DebugEnergy = infiniteEnergy;
			PlayerController.instance.EnergyCurrent = PlayerController.instance.EnergyStart;
			Debug.Log($"Command Used: /energy {infiniteEnergy}");
			CommandSuccessEffect();
			DebugConsoleUI.instance?.SetResponseText(infiniteEnergy ? "Infinite Energy: <color=green>Enabled</color>" : "Infinite Energy: <color=red>Disabled</color>", Color.white);
		}, null, () => IsInGame() && (SemiFunc.IsMasterClientOrSingleplayer() || Debug.isDebugBuild)));
		Register(new ChatCommand("fps", "Set target fps", (bool isDebugConsole, string[] args) =>
		{
			if (args.Length == 0 || !int.TryParse(args[0], out var result))
			{
				CommandFailedEffect();
			}
			else
			{
				GameDirector.instance.CommandSetFPS(result);
				Debug.Log($"Command Used: /fps {result}");
				CommandSuccessEffect();
				DebugConsoleUI.instance?.SetResponseText($"Target FPS: <color=green>{result}</color>", Color.white);
			}
		}, (bool isDebugConsole, string partial, string[] args) => (args.Length > 1) ? new List<string>() : new List<string> { "0", "1", "5", "15", "20", "30", "60" }.Where((string g) => args.Length == 0 || g.StartsWith(args[0])).ToList(), () => Debug.isDebugBuild));
		Register(new ChatCommand("networkstats", "toggle network traffic stats", (bool _isDebugConsole, string[] _args) =>
		{
			bool flag = SemiFunc.NetworkTrafficStatsToggle();
			Debug.Log($"command used: /networkstats {flag}");
			CommandSuccessEffect();
			DebugConsoleUI.instance?.SetResponseText(flag ? "network traffic stats: <color=green>enabled</color>" : "network traffic stats: <color=red>disabled</color>", Color.white);
		}, null, () => SemiFunc.DebugTester() && SemiFunc.IsMultiplayer()));
		Register(new ChatCommand("networkthrottle", "toggle network relevance throttle", (bool _isDebugConsole, string[] _args) =>
		{
			bool flag = SemiFunc.NetworkThrottleToggle();
			Debug.Log($"command used: /networkthrottle {flag}");
			CommandSuccessEffect();
			DebugConsoleUI.instance?.SetResponseText(flag ? "network throttle: <color=green>enabled</color>" : "network throttle: <color=red>disabled</color>", Color.white);
		}, null, () => SemiFunc.DebugTester() && SemiFunc.IsMultiplayer() && SemiFunc.IsMasterClient()));
		Register(new ChatCommand("godmode", "Toggle godmode", (bool isDebugConsole, string[] args) =>
		{
			godMode = !godMode;
			PlayerAvatar.instance.playerHealth.godMode = godMode;
			Debug.Log($"Command Used: /godmode {godMode}");
			CommandSuccessEffect();
			DebugConsoleUI.instance?.SetResponseText(godMode ? "God Mode: <color=green>Enabled</color>" : "God Mode: <color=red>Disabled</color>", Color.white);
		}, null, () => IsInGame() && (SemiFunc.IsMasterClientOrSingleplayer() || Debug.isDebugBuild)));
		Register(new ChatCommand("arenaraceloop", "Toggle arena race loop mode", (bool isDebugConsole, string[] args) =>
		{
			arenaRaceLoop = !arenaRaceLoop;
			Debug.Log($"Command Used: /arenaraceloop {arenaRaceLoop}");
			CommandSuccessEffect();
			DebugConsoleUI.instance?.SetResponseText(arenaRaceLoop ? "Arena Race Loop: <color=green>Enabled</color>" : "Arena Race Loop: <color=red>Disabled</color>", Color.white);
			if (arenaRaceLoop && !SemiFunc.RunIsArena())
			{
				RunManager.instance.debugLevel = RunManager.instance.levelArena.FirstOrDefault((Level x) => x.name == "Level - Arena Race");
				if ((bool)RunManager.instance.debugLevel)
				{
					RunManager.instance.ChangeLevel(_completedLevel: false, _levelFailed: false);
					RunManager.instance.debugLevel = null;
				}
			}
		}, null, () => IsInGame() && SemiFunc.IsMasterClientOrSingleplayer()));
		Register(new ChatCommand("health", "Change your health", (bool isDebugConsole, string[] args) =>
		{
			if (args.Length == 0 || !int.TryParse(args[0], out var result))
			{
				CommandFailedEffect();
			}
			else
			{
				if (result >= 0)
				{
					PlayerAvatar.instance.playerHealth.Heal(result);
				}
				else
				{
					PlayerAvatar.instance.playerHealth.Hurt(-result, savingGrace: true);
				}
				Debug.Log($"Command Used: /health {result}");
				CommandSuccessEffect();
				DebugConsoleUI.instance?.SetResponseText($"Health: <color=green>{PlayerAvatar.instance.playerHealth.health}</color>", Color.white);
			}
		}, (bool isDebugConsole, string partial, string[] args) => (args.Length > 1) ? new List<string>() : new List<string> { "-1", "1" }.Where((string g) => args.Length == 0 || g.StartsWith(args[0])).ToList(), () => !SemiFunc.RunIsLobbyMenu() && IsInGame() && (SemiFunc.IsMasterClientOrSingleplayer() || Debug.isDebugBuild)));
		Register(new ChatCommand("level", "Set current level scene", (bool isDebugConsole, string[] args) =>
		{
			string levelName = string.Join(' ', args).ToLower();
			switch (levelName)
			{
			case "lobby menu":
				ResetLevelProgress();
				if (!SemiFunc.RunIsLobbyMenu())
				{
					RunManager.instance.loadLevel = RunManager.instance.saveLevel;
				}
				RunManager.instance.ChangeLevel(_completedLevel: false, _levelFailed: false, RunManager.ChangeLevelType.LobbyMenu);
				break;
			case "next":
				if (SemiFunc.RunIsRecording())
				{
					ResetLevelProgress();
				}
				RunManager.instance.ChangeLevel(_completedLevel: true, SemiFunc.RunIsArena());
				break;
			case "random":
				ResetLevelProgress();
				RunManager.instance.ChangeLevel(_completedLevel: false, _levelFailed: false, RunManager.ChangeLevelType.RunLevel);
				break;
			case "recording":
				ResetLevelProgress();
				RunManager.instance.ChangeLevel(_completedLevel: false, _levelFailed: false, RunManager.ChangeLevelType.Recording);
				break;
			case "refresh":
				ResetLevelProgress();
				RunManager.instance.RestartScene();
				if (!SemiFunc.RunIsTutorial())
				{
					SemiFunc.OnSceneSwitch(RunManager.instance.gameOver, _leaveGame: false);
				}
				break;
			case "shop":
				if (!SemiFunc.RunIsLevel())
				{
					ResetLevelProgress();
				}
				RunManager.instance.ChangeLevel(_completedLevel: false, _levelFailed: false, RunManager.ChangeLevelType.Shop);
				break;
			default:
				if (levelName == "arena")
				{
					RunManager.instance.debugLevel = RunManager.instance.levelArena[UnityEngine.Random.Range(0, RunManager.instance.levelArena.Count)];
				}
				else if (levelName == "lobby")
				{
					RunManager.instance.debugLevel = RunManager.instance.levelLobby;
				}
				else
				{
					RunManager.instance.debugLevel = RunManager.instance.levels.Concat(RunManager.instance.levelArena).Concat(RunManager.instance.levelShop).FirstOrDefault((Level x) => Regex.Replace(x.name, "^Level - ", "").ToLower() == levelName);
					if (!RunManager.instance.debugLevel)
					{
						CommandFailedEffect();
						return;
					}
				}
				ResetLevelProgress();
				RunManager.instance.ChangeLevel(_completedLevel: false, _levelFailed: false);
				RunManager.instance.debugLevel = null;
				break;
			}
			Debug.Log("Command Used: /level " + levelName);
			CommandSuccessEffect();
		}, (bool isDebugConsole, string partial, string[] args) => (from g in (from x in RunManager.instance.levels.Concat(RunManager.instance.levelArena).Concat(RunManager.instance.levelShop)
				select Regex.Replace(x.name, "^Level - ", "").ToLower() into x
				orderby x
				select x).Concat(new List<string> { "arena", "lobby", "lobby menu", "recording", "shop" }).Prepend("random").Prepend("refresh")
				.Prepend("next")
			where args.Length == 0 || g.StartsWith(string.Join(' ', args).ToLower())
			select g).ToList(), () => IsInGame() && SemiFunc.IsMasterClientOrSingleplayer()));
		Register(new ChatCommand("levelnum", "Set current level number", (bool isDebugConsole, string[] args) =>
		{
			if (args.Length == 0 || (!int.TryParse(args[0], out var result) && result > 0))
			{
				CommandFailedEffect();
			}
			else
			{
				RunManager.instance.levelsCompleted = result - 1;
				SemiFunc.StatSetRunLevel(RunManager.instance.levelsCompleted);
				if (SemiFunc.RunIsShop())
				{
					RunManager.instance.ChangeLevel(_completedLevel: false, _levelFailed: false, RunManager.ChangeLevelType.Shop);
				}
				else if (SemiFunc.RunIsLevel())
				{
					RunManager.instance.ChangeLevel(_completedLevel: false, _levelFailed: false);
				}
				Debug.Log($"Command Used: /level {result}");
				CommandSuccessEffect();
			}
		}, (bool isDebugConsole, string partial, string[] args) => (args.Length > 1) ? new List<string>() : new List<string> { "1", "5", "10", "15", "20" }.Where((string g) => args.Length == 0 || g.StartsWith(args[0])).ToList(), () => IsInGame() && SemiFunc.IsMasterClientOrSingleplayer()));
		Register(new ChatCommand("module", "Spawn a specific module", (bool isDebugConsole, string[] args) =>
		{
			string typedRest = string.Join(' ', args).ToLower();
			PrefabRef prefabRef = (from x in debugModules
				where x != null
				select new
				{
					Module = x,
					Name = string.Join(" - ", x.PrefabName.Split(" - ").Skip(1)).ToLower()
				}).Concat(from x in RunManager.instance.levelCurrent.ModulesNormal1.Concat(RunManager.instance.levelCurrent.ModulesNormal2).Concat(RunManager.instance.levelCurrent.ModulesNormal3).Concat(RunManager.instance.levelCurrent.ModulesPassage1)
					.Concat(RunManager.instance.levelCurrent.ModulesPassage2)
					.Concat(RunManager.instance.levelCurrent.ModulesPassage3)
					.Concat(RunManager.instance.levelCurrent.ModulesDeadEnd1)
					.Concat(RunManager.instance.levelCurrent.ModulesDeadEnd2)
					.Concat(RunManager.instance.levelCurrent.ModulesDeadEnd3)
					.Concat(RunManager.instance.levelCurrent.ModulesExtraction1)
					.Concat(RunManager.instance.levelCurrent.ModulesExtraction2)
					.Concat(RunManager.instance.levelCurrent.ModulesExtraction3)
					.Concat(RunManager.instance.levelCurrent.ModulesMega1)
					.Concat(RunManager.instance.levelCurrent.ModulesMega2)
					.Concat(RunManager.instance.levelCurrent.ModulesMega3)
				where x != null
				select new
				{
					Module = x,
					Name = string.Join(" - ", x.PrefabName.Split(" - ").Skip(2)).ToLower()
				}).FirstOrDefault(x => x.Name == typedRest)?.Module;
			if (prefabRef != null)
			{
				moduleLevel = RunManager.instance.levelCurrent;
				moduleObject = prefabRef;
				RunManager.instance.RestartScene();
				if (!SemiFunc.RunIsTutorial())
				{
					SemiFunc.OnSceneSwitch(RunManager.instance.gameOver, _leaveGame: false);
				}
				Debug.Log("Command Used: /module " + typedRest);
			}
			else
			{
				moduleObject = null;
			}
			CommandSuccessEffect();
			DebugConsoleUI.instance?.SetResponseText((prefabRef != null) ? "Module Override: <color=green>Enabled</color>" : "Module Override: <color=red>Disabled</color>", Color.white);
		}, (bool isDebugConsole, string partial, string[] args) => (from g in (from x in debugModules
				where x != null
				select string.Join(" - ", x.PrefabName.Split(" - ").Skip(1)).ToLower() into x
				orderby x
				select x).Concat(from x in RunManager.instance.levelCurrent.ModulesNormal1.Concat(RunManager.instance.levelCurrent.ModulesNormal2).Concat(RunManager.instance.levelCurrent.ModulesNormal3).Concat(RunManager.instance.levelCurrent.ModulesPassage1)
					.Concat(RunManager.instance.levelCurrent.ModulesPassage2)
					.Concat(RunManager.instance.levelCurrent.ModulesPassage3)
					.Concat(RunManager.instance.levelCurrent.ModulesDeadEnd1)
					.Concat(RunManager.instance.levelCurrent.ModulesDeadEnd2)
					.Concat(RunManager.instance.levelCurrent.ModulesDeadEnd3)
					.Concat(RunManager.instance.levelCurrent.ModulesExtraction1)
					.Concat(RunManager.instance.levelCurrent.ModulesExtraction2)
					.Concat(RunManager.instance.levelCurrent.ModulesExtraction3)
					.Concat(RunManager.instance.levelCurrent.ModulesMega1)
					.Concat(RunManager.instance.levelCurrent.ModulesMega2)
					.Concat(RunManager.instance.levelCurrent.ModulesMega3)
				where x != null
				select string.Join(" - ", x.PrefabName.Split(" - ").Skip(2)).ToLower() into x
				orderby x
				select x).Distinct()
			where args.Length == 0 || g.StartsWith(string.Join(' ', args).ToLower())
			select g).ToList(), () => IsInGame() && SemiFunc.IsMasterClientOrSingleplayer()));
		Register(new ChatCommand("noaggro", "Toggle enemy vision for yourself", (bool isDebugConsole, string[] args) =>
		{
			bool flag = false;
			string playerSteamID = PlayerController.instance.playerSteamID;
			if (enemyNoVision.Contains(playerSteamID))
			{
				enemyNoVision.Remove(playerSteamID);
			}
			else
			{
				enemyNoVision.Add(playerSteamID);
				flag = true;
			}
			if (SemiFunc.IsMultiplayer())
			{
				PunManager.instance.photonView.RPC("TesterNoAggroCommandRPC", RpcTarget.MasterClient, playerSteamID, flag);
			}
			else
			{
				PunManager.instance.TesterNoAggroCommandRPC(playerSteamID, flag);
			}
			Debug.Log($"Command Used: /noaggro {flag}");
			CommandSuccessEffect();
			DebugConsoleUI.instance?.SetResponseText(flag ? "Enemy Vision: <color=red>Disabled</color>" : "Enemy Vision: <color=green>Enabled</color>", Color.white);
		}, null, () => IsInGame() && (SemiFunc.IsMasterClientOrSingleplayer() || Debug.isDebugBuild)));
		Register(new ChatCommand("noenemies", "Destroy all enemies", (bool isDebugConsole, string[] args) =>
		{
			int num = 0;
			foreach (EnemyParent item7 in EnemyDirector.instance.enemiesSpawned.ToList())
			{
				if ((bool)item7)
				{
					num++;
					EnemyDirector.instance.enemiesSpawned.Remove(item7);
					if (SemiFunc.IsMultiplayer())
					{
						PhotonNetwork.Destroy(item7.gameObject);
					}
					else
					{
						UnityEngine.Object.Destroy(item7.gameObject);
					}
				}
			}
			Debug.Log("Command Used: /noenemies");
			CommandSuccessEffect();
			DebugConsoleUI.instance?.SetResponseText($"Enemies Destroyed: <color=green>{num}</color>", Color.white);
		}, null, () => !SemiFunc.RunIsLobbyMenu() && IsInGame() && SemiFunc.IsMasterClientOrSingleplayer()));
		Register(new ChatCommand("resetmetaprogress", "Reset progress for cosmetics", (bool isDebugConsole, string[] args) =>
		{
			MetaManager.instance.Reset();
			Debug.Log("Command Used: /resetmetaprogress");
			CommandSuccessEffect();
			DebugConsoleUI.instance?.SetResponseText("Reset Meta Progress", Color.white);
		}, null, () => (bool)MetaManager.instance && MetaManager.instance.saveReady));
		Register(new ChatCommand("revive", "Revive a player", (bool isDebugConsole, string[] args) =>
		{
			string playerName = string.Join(' ', args).ToLower();
			if (playerName != "all")
			{
				PlayerAvatar playerAvatar = (string.IsNullOrWhiteSpace(playerName) ? PlayerAvatar.instance : GameDirector.instance.PlayerList.FirstOrDefault((PlayerAvatar x) => x.playerName.ToLower() == playerName));
				if (!playerAvatar)
				{
					CommandFailedEffect();
				}
				else if (!playerAvatar.deadSet)
				{
					DebugConsoleUI.instance?.SetResponseText("<color=red>" + playerAvatar.playerName + "</color> is not dead", Color.white);
					CommandFailedEffect();
				}
				else
				{
					playerAvatar.playerDeathHead.inExtractionPoint = true;
					playerAvatar.playerDeathHead.Revive();
					Debug.Log("Command Used: /revive " + playerAvatar.steamID);
					CommandSuccessEffect();
					DebugConsoleUI.instance?.SetResponseText("Revived: <color=green>" + playerAvatar.playerName + "</color>", Color.white);
				}
			}
			else
			{
				int num = 0;
				foreach (PlayerAvatar item8 in SemiFunc.PlayerGetList())
				{
					if ((bool)item8 && item8.deadSet)
					{
						item8.playerDeathHead.inExtractionPoint = true;
						item8.playerDeathHead.Revive();
						num++;
					}
				}
				Debug.Log("Command Used: /revive all");
				CommandSuccessEffect();
				DebugConsoleUI.instance?.SetResponseText($"Revived <color=green>{num}</color> players", Color.white);
			}
		}, (bool isDebugConsole, string partial, string[] args) => (args.Length > 1) ? new List<string>() : (from g in GameDirector.instance.PlayerList.Select((PlayerAvatar x) => x.playerName.ToLower()).Prepend("all").Distinct()
			where args.Length == 0 || g.StartsWith(string.Join(' ', args).ToLower())
			select g).ToList(), () => !SemiFunc.RunIsLobbyMenu() && IsInGame() && SemiFunc.IsMasterClientOrSingleplayer()));
		Register(new ChatCommand("slow", "Toggle slow movement", (bool isDebugConsole, string[] args) =>
		{
			PlayerController.instance.debugSlow = !PlayerController.instance.debugSlow;
			Debug.Log($"Command Used: /slow {PlayerController.instance.debugSlow}");
			CommandSuccessEffect();
			DebugConsoleUI.instance?.SetResponseText(PlayerController.instance.debugSlow ? "Slow Walk Speed: <color=green>Enabled</color>" : "Slow Walk Speed: <color=red>Disabled</color>", Color.white);
		}, null, () => !SemiFunc.RunIsLobbyMenu() && IsInGame()));
		Register(new ChatCommand("spawn", "Spawn an object at the nearest level point", (bool isDebugConsole, string[] args) =>
		{
			if (args.Length == 0)
			{
				CommandFailedEffect();
			}
			else
			{
				string typedRest = string.Join(' ', args.Skip(1)).ToLower();
				switch (args[0])
				{
				case "enemy":
				{
					EnemySetup enemySetup = EnemyDirector.instance.enemiesDifficulty1.Concat(EnemyDirector.instance.enemiesDifficulty2).Concat(EnemyDirector.instance.enemiesDifficulty3).FirstOrDefault((EnemySetup x) => (bool)x && Regex.Replace(x.name, "^Enemy (- )?", "").ToLower() == typedRest);
					if ((bool)enemySetup)
					{
						LevelPoint levelPoint3 = SemiFunc.LevelPointsGetClosestToLocalPlayer();
						Debug.Log("Command Used: /spawn enemy " + typedRest);
						CommandSuccessEffect();
						{
							foreach (PrefabRef spawnObject in enemySetup.spawnObjects)
							{
								GameObject gameObject = ((GameManager.instance.gameMode != 0) ? PhotonNetwork.InstantiateRoomObject(spawnObject.ResourcePath, levelPoint3.transform.position, Quaternion.identity, 0, EnemyFloaterHalloweenState.SpawnData(spawnObject)) : UnityEngine.Object.Instantiate(spawnObject.Prefab, levelPoint3.transform.position, Quaternion.identity));
								EnemyParent component = gameObject.GetComponent<EnemyParent>();
								if ((bool)component)
								{
									component.SetupDone = true;
									gameObject.GetComponentInChildren<Enemy>()?.EnemyTeleported(levelPoint3.transform.position);
									component.firstSpawnPointUsed = true;
								}
							}
							return;
						}
					}
					break;
				}
				case "item":
				{
					Item item = StatsManager.instance.itemDictionary.Values.FirstOrDefault((Item x) => (bool)x && Regex.Replace(x.name, "^Item ", "").ToLower() == typedRest);
					if ((bool)item)
					{
						LevelPoint levelPoint2 = SemiFunc.LevelPointsGetClosestToLocalPlayer();
						Vector3 position2 = new Vector3(levelPoint2.transform.position.x, levelPoint2.transform.position.y + 1f, levelPoint2.transform.position.z);
						Debug.Log("Command Used: /spawn item " + typedRest);
						CommandSuccessEffect();
						if (GameManager.instance.gameMode == 0)
						{
							UnityEngine.Object.Instantiate(item.prefab.Prefab, position2, levelPoint2.transform.rotation);
						}
						else
						{
							PhotonNetwork.InstantiateRoomObject(item.prefab.ResourcePath, position2, levelPoint2.transform.rotation, 0);
						}
						return;
					}
					break;
				}
				case "valuable":
				{
					PrefabRef prefabRef = RunManager.instance.levels.SelectMany((Level l) => from x in l.ValuablePresets.SelectMany((LevelValuables p) => p.tiny.Concat(p.small).Concat(p.medium).Concat(p.big)
							.Concat(p.wide)
							.Concat(p.tall)
							.Concat(p.veryTall))
						where x.IsValid()
						select x).FirstOrDefault((PrefabRef x) => Regex.Replace(x.PrefabName, "^Valuable ", "").ToLower() == typedRest);
					if (prefabRef != null)
					{
						LevelPoint levelPoint = SemiFunc.LevelPointsGetClosestToLocalPlayer();
						Vector3 position = new Vector3(levelPoint.transform.position.x, levelPoint.transform.position.y + 1f, levelPoint.transform.position.z);
						Debug.Log("Command Used: /spawn valuable " + typedRest);
						CommandSuccessEffect();
						((GameManager.instance.gameMode != 0) ? PhotonNetwork.InstantiateRoomObject(prefabRef.ResourcePath, position, levelPoint.transform.rotation, 0) : UnityEngine.Object.Instantiate(prefabRef.Prefab, position, levelPoint.transform.rotation)).GetComponent<ValuableObject>().DollarValueSetLogic();
						return;
					}
					break;
				}
				}
				CommandFailedEffect();
			}
		}, (bool isDebugConsole, string partial, string[] args) =>
		{
			List<string> source = new List<string> { "enemy", "item", "valuable" };
			if (args.Length <= 1)
			{
				return source.Where((string g) => args.Length == 0 || g.ToLower().StartsWith(args[0].ToLower())).ToList();
			}
			List<string> source2 = args[0] switch
			{
				"enemy" => (from x in EnemyDirector.instance.enemiesDifficulty1.Concat(EnemyDirector.instance.enemiesDifficulty2).Concat(EnemyDirector.instance.enemiesDifficulty3)
					where x
					select Regex.Replace(x.name, "^Enemy (- )?", "").ToLower()).Distinct().ToList(), 
				"item" => (from x in StatsManager.instance.itemDictionary.Values
					where x
					select Regex.Replace(x.name, "^Item ", "").ToLower()).Distinct().ToList(), 
				"valuable" => RunManager.instance.levels.SelectMany((Level l) => from x in l.ValuablePresets.SelectMany((LevelValuables p) => p.tiny.Concat(p.small).Concat(p.medium).Concat(p.big)
						.Concat(p.wide)
						.Concat(p.tall)
						.Concat(p.veryTall))
					where x.IsValid()
					select Regex.Replace(x.PrefabName, "^Valuable ", "").ToLower()).Distinct().ToList(), 
				_ => new List<string>(), 
			};
			string typedRest = ((args.Length > 1) ? string.Join(' ', args[1..]).ToLower() : "");
			if (!string.IsNullOrEmpty(typedRest))
			{
				source2 = source2.Where((string x) => x.StartsWith(typedRest)).ToList();
			}
			return source2.OrderBy((string x) => x).ToList();
		}, () => !SemiFunc.RunIsLobbyMenu() && IsInGame() && SemiFunc.IsMasterClientOrSingleplayer()));
		Register(new ChatCommand("itemsAll", "Spawn every item on the floor around you", (bool isDebugConsole, string[] args) =>
		{
			Debug.Log("Command Used: /itemsall");
			if (!SemiFunc.IsMasterClientOrSingleplayer())
			{
				PunManager.instance.photonView.RPC("TesterItemFloorCommandRPC", RpcTarget.MasterClient, PlayerController.instance.playerSteamID);
				CommandSuccessEffect();
				DebugConsoleUI.instance?.SetResponseText("All Items: <color=green>Asked Host</color>", Color.white);
			}
			else
			{
				int num = ItemFloorSpawn(PlayerAvatar.instance);
				if (num == 0)
				{
					CommandFailedEffect();
					DebugConsoleUI.instance?.SetResponseText("All Items: <color=red>No Space Or Busy</color>", Color.white);
				}
				else
				{
					CommandSuccessEffect();
					DebugConsoleUI.instance?.SetResponseText($"All Items: <color=green>{num} Items</color>", Color.white);
				}
			}
		}, null, () => !SemiFunc.RunIsLobbyMenu() && IsInGame() && (SemiFunc.IsMasterClientOrSingleplayer() || Debug.isDebugBuild)));
		Register(new ChatCommand("startroom", "Spawn a specific start room", (bool isDebugConsole, string[] args) =>
		{
			string typedRest = string.Join(' ', args).ToLower();
			PrefabRef prefabRef = (from x in debugStartRooms
				where x != null
				select new
				{
					Module = x,
					Name = string.Join(" - ", x.PrefabName.Split(" - ").Skip(1)).ToLower()
				}).Concat(from x in RunManager.instance.levelCurrent.StartRooms
				where x != null
				select new
				{
					Module = x,
					Name = string.Join(" - ", x.PrefabName.Split(" - ").Skip(2)).ToLower()
				}).FirstOrDefault(x => x.Name == typedRest)?.Module;
			if (prefabRef != null)
			{
				moduleLevel = RunManager.instance.levelCurrent;
				moduleStartRoom = prefabRef;
				RunManager.instance.RestartScene();
				if (!SemiFunc.RunIsTutorial())
				{
					SemiFunc.OnSceneSwitch(RunManager.instance.gameOver, _leaveGame: false);
				}
				Debug.Log("Command Used: /startroom " + typedRest);
			}
			else
			{
				moduleStartRoom = null;
			}
			CommandSuccessEffect();
			DebugConsoleUI.instance?.SetResponseText((prefabRef != null) ? "Start Room Override: <color=green>Enabled</color>" : "Start Room Override: <color=red>Disabled</color>", Color.white);
		}, (bool isDebugConsole, string partial, string[] args) => (from x in (from x in debugStartRooms
				where x != null
				select string.Join(" - ", x.PrefabName.Split(" - ").Skip(1)).ToLower()).Concat(from x in RunManager.instance.levelCurrent.StartRooms
				where x != null
				select string.Join(" - ", x.PrefabName.Split(" - ").Skip(2)).ToLower()).Distinct()
			where args.Length == 0 || x.StartsWith(string.Join(' ', args).ToLower())
			orderby x
			select x).ToList(), () => IsInGame() && SemiFunc.IsMasterClientOrSingleplayer()));
		Register(new ChatCommand("upgrade", "Change your upgrade amount", (bool isDebugConsole, string[] args) =>
		{
			if (args.Length == 0)
			{
				CommandFailedEffect();
			}
			else
			{
				string text = (from k in StatsManager.instance.dictionaryOfDictionaries.Keys
					where k.StartsWith("playerUpgrade")
					select k.Replace("playerUpgrade", "") into k
					orderby k
					select k).ToList().FirstOrDefault((string u) => u.ToLower() == args[0].ToLower());
				int result;
				if (text == null)
				{
					DebugConsoleUI.instance?.SetResponseText("No upgrade named '" + args[0] + "'.", Color.red);
					CommandFailedEffect();
				}
				else if (args.Length == 1 || !int.TryParse(args[1], out result))
				{
					CommandFailedEffect();
				}
				else
				{
					int valueOrDefault = StatsManager.instance.dictionaryOfDictionaries["playerUpgrade" + text].GetValueOrDefault(PlayerController.instance.playerSteamID, 0);
					result = Math.Min(10000, valueOrDefault + result) - valueOrDefault;
					if (SemiFunc.IsMultiplayer())
					{
						PunManager.instance.photonView.RPC("TesterUpgradeCommandRPC", RpcTarget.All, PlayerController.instance.playerSteamID, text, result);
					}
					else
					{
						PunManager.instance.TesterUpgradeCommandRPC(PlayerController.instance.playerSteamID, text, result);
					}
					Debug.Log($"Command Used: /upgrade {text} {result}");
					CommandSuccessEffect();
					int valueOrDefault2 = StatsManager.instance.dictionaryOfDictionaries["playerUpgrade" + text].GetValueOrDefault(PlayerController.instance.playerSteamID, 0);
					DebugConsoleUI.instance?.SetResponseText($"{text}: <color=green>{valueOrDefault2}</color>", Color.white);
				}
			}
		}, (bool isDebugConsole, string partial, string[] args) =>
		{
			List<string> source = (from k in StatsManager.instance.dictionaryOfDictionaries.Keys
				where k.StartsWith("playerUpgrade")
				select k.Replace("playerUpgrade", "") into k
				orderby k
				select k).ToList();
			if (args.Length <= 1)
			{
				return source.Where((string g) => args.Length == 0 || g.ToLower().StartsWith(args[0].ToLower())).ToList();
			}
			return (args.Length == 2) ? new List<string> { "-1", "1" }.Where((string g) => g.StartsWith(args[1])).ToList() : new List<string>();
		}, () => IsInGame() && (SemiFunc.IsMasterClientOrSingleplayer() || Debug.isDebugBuild)));
		Register(new ChatCommand("wip", "Toggle whether spawning is limited to WIP status", (bool isDebugConsole, string[] args) =>
		{
			WIPTypes result;
			if (args.Length == 0)
			{
				CommandFailedEffect();
			}
			else if (args[0].ToLower() == "all")
			{
				List<WIPTypes> list = Enum.GetValues(typeof(WIPTypes)).Cast<WIPTypes>().ToList();
				bool flag = !list.All((WIPTypes t) => wipTypes.Contains(t));
				if (flag)
				{
					foreach (WIPTypes item9 in list)
					{
						wipTypes.Add(item9);
					}
					Debug.Log("Command Used: /wip all true");
				}
				else
				{
					foreach (WIPTypes item10 in list)
					{
						wipTypes.Remove(item10);
					}
					Debug.Log("Command Used: /wip all false");
				}
				CommandSuccessEffect();
				DebugConsoleUI.instance?.SetResponseText("WIP All: " + (flag ? "<color=green>Enabled</color>" : "<color=red>Disabled</color>"), Color.white);
			}
			else if (!Enum.TryParse<WIPTypes>(args[0], ignoreCase: true, out result))
			{
				CommandFailedEffect();
			}
			else
			{
				if (wipTypes.Add(result))
				{
					Debug.Log("Command Used: /wip " + result.ToString() + " true");
				}
				else
				{
					wipTypes.Remove(result);
					Debug.Log("Command Used: /wip " + result.ToString() + " false");
				}
				CommandSuccessEffect();
				DebugConsoleUI.instance?.SetResponseText($"WIP {result}: " + (wipTypes.Contains(result) ? "<color=green>Enabled</color>" : "<color=red>Disabled</color>"), Color.white);
			}
		}, (bool isDebugConsole, string partial, string[] args) => (args.Length <= 1) ? (from g in (from WIPTypes wIPTypes in Enum.GetValues(typeof(WIPTypes))
				select wIPTypes.ToString()).Concat(new string[1] { "all" })
			orderby g
			where args.Length == 0 || g.ToLower().StartsWith(args[0].ToLower())
			select g).ToList() : new List<string>()));
		RegisterDevCommands();
		Debug.Log($"Commands Loaded (Chat): {_commands.Count((KeyValuePair<string, ChatCommand> x) => !x.Value.IsDebug)}");
		Debug.Log($"Commands Loaded (Debug): {_commands.Count((KeyValuePair<string, ChatCommand> x) => x.Value.IsDebug)}");
	}

	private void Update()
	{
		if ((bool)LevelGenerator.Instance && !LevelGenerator.Instance.Generated && RunManager.instance?.levelCurrent == moduleLevel)
		{
			if (moduleStartRoom != null && moduleStartRoom.IsValid())
			{
				LevelGenerator.Instance.DebugStartRoom = moduleStartRoom;
			}
			if (moduleObject != null && moduleObject.IsValid())
			{
				LevelGenerator.Instance.DebugModule = moduleObject;
				switch (SemiFunc.GetModuleTypeFromName(moduleObject.Prefab.name))
				{
				case Module.Type.DeadEnd:
					LevelGenerator.Instance.DebugDeadEnd = true;
					LevelGenerator.Instance.DebugAmount = 1;
					break;
				case Module.Type.Extraction:
					LevelGenerator.Instance.DebugExtraction = true;
					LevelGenerator.Instance.DebugAmount = 1;
					break;
				case Module.Type.Mega:
					LevelGenerator.Instance.DebugMega = true;
					LevelGenerator.Instance.DebugAmount = 1;
					break;
				case Module.Type.Normal:
					LevelGenerator.Instance.DebugNormal = true;
					break;
				case Module.Type.Passage:
					LevelGenerator.Instance.DebugPassage = true;
					LevelGenerator.Instance.DebugAmount = 6;
					break;
				case Module.Type.Special:
					LevelGenerator.Instance.DebugSpecial = true;
					break;
				}
			}
		}
		if (!debugFreeCam || !PlayerAvatar.instance)
		{
			return;
		}
		if (SemiFunc.NoTextInputsActive())
		{
			Quaternion rotation = CameraAim.Instance.transform.rotation;
			Vector3 vector = rotation * Vector3.forward * InputManager.instance.GetMovementY(allowWhenDisabled: true) + rotation * Vector3.right * InputManager.instance.GetMovementX(allowWhenDisabled: true);
			if (InputManager.instance.KeyHold(InputKey.Jump, allowWhenDisabled: true))
			{
				vector += Vector3.up;
			}
			else if (InputManager.instance.KeyHold(InputKey.Crouch, allowWhenDisabled: true))
			{
				vector -= Vector3.up;
			}
			float num = (((bool)MenuManager.instance && (bool)MenuManager.instance.currentMenuPage) ? 0f : InputManager.instance.GetScrollY(allowWhenDisabled: true));
			if (num > 0f)
			{
				if (freecamSpeed < 100f)
				{
					freecamSpeed = Mathf.Min(freecamSpeed * 1.1f, 100f);
					DebugConsoleUI.instance?.SetResponseText($"Freecam Speed: <color=green>{freecamSpeed:0.##}</color>", Color.white);
				}
			}
			else if (num < 0f && freecamSpeed > 0.1f)
			{
				freecamSpeed = Mathf.Max(freecamSpeed / 1.1f, 0.1f);
				DebugConsoleUI.instance?.SetResponseText($"Freecam Speed: <color=green>{freecamSpeed:0.##}</color>", Color.white);
			}
			float num2 = (InputManager.instance.KeyHold(InputKey.Sprint, allowWhenDisabled: true) ? (freecamSpeed * 2f) : freecamSpeed);
			freecamPosition += vector.normalized * (num2 * Time.deltaTime);
			if (!SpectateCamera.instance && InputManager.instance.KeyDown(InputKey.Map, allowWhenDisabled: true))
			{
				if (PlayerAvatar.instance.isTumbling)
				{
					PlayerAvatar.instance.tumble.physGrabObject.Teleport(freecamSmoothedPosition, rotation);
				}
				else
				{
					PlayerController.instance.transform.position = freecamSmoothedPosition;
				}
			}
		}
		if (freecamSmoothing)
		{
			freecamSmoothedPosition = Vector3.SmoothDamp(freecamSmoothedPosition, freecamPosition, ref freecamVelocity, 0.2f);
			if ((bool)CameraAim.Instance)
			{
				float t = Mathf.Clamp01(freecamVelocity.magnitude / (freecamSpeed * 2f));
				float smooth = Mathf.Lerp(40f, 8f, t);
				CameraAim.Instance.OverrideAimSmooth(smooth, 0.1f);
			}
		}
		else
		{
			freecamSmoothedPosition = freecamPosition;
			freecamVelocity = Vector3.zero;
		}
		PlayerAvatar.instance.playerAvatarVisuals.ShowSelfOverride();
		CameraPosition.instance.OverridePosition(freecamSmoothedPosition);
		if ((bool)SpectateCamera.instance)
		{
			SpectateCamera.instance.OverridePosition(freecamSmoothedPosition);
		}
		PlayerController.instance.OverrideDisableTurn();
		InputManager.instance.DisableControlsSpecific(0.1f, ((bool)MenuManager.instance && (bool)MenuManager.instance.currentMenuPage) ? freecamKeysToDisableMenu : freecamKeysToDisable);
	}

	private void OnDisable()
	{
		ItemFloorReset();
	}

	internal int ItemFloorSpawn(PlayerAvatar _playerAvatar)
	{
		if (itemFloorCoroutine != null)
		{
			return 0;
		}
		if (!SemiFunc.IsMasterClientOrSingleplayer())
		{
			return 0;
		}
		if (!_playerAvatar || _playerAvatar.isDisabled)
		{
			return 0;
		}
		List<ItemFloorSpot> list = ItemFloorLayout(_playerAvatar);
		if (list.Count == 0)
		{
			return 0;
		}
		itemFloorCoroutine = StartCoroutine(ItemFloorSpawnSequence(list));
		return list.Count;
	}

	private void ItemFloorReset()
	{
		if (itemFloorCoroutine != null)
		{
			StopCoroutine(itemFloorCoroutine);
		}
		itemFloorCoroutine = null;
	}

	private IEnumerator ItemFloorSpawnSequence(List<ItemFloorSpot> _spots)
	{
		LevelGenerator _levelGenerator = LevelGenerator.Instance;
		foreach (ItemFloorSpot _spot in _spots)
		{
			if (!ItemFloorLevelValid(_levelGenerator))
			{
				break;
			}
			PunManager.instance.ItemSpawnApply(new PunManager.ItemSpawn
			{
				prefab = _spot.item.prefab,
				position = _spot.position,
				rotation = _spot.rotation
			});
			yield return new WaitForSeconds(0.04f);
		}
		itemFloorCoroutine = null;
	}

	private bool ItemFloorLevelValid(LevelGenerator _levelGenerator)
	{
		if ((bool)_levelGenerator && LevelGenerator.Instance == _levelGenerator && _levelGenerator.Generated && (bool)PunManager.instance)
		{
			return SemiFunc.IsMasterClientOrSingleplayer();
		}
		return false;
	}

	private List<ItemFloorSpot> ItemFloorLayout(PlayerAvatar _playerAvatar)
	{
		List<ItemFloorSpot> list = new List<ItemFloorSpot>();
		Vector3 position = _playerAvatar.PlayerVisionTarget.VisionTransform.position;
		Vector3 vector = new Vector3(position.x, ItemFloorPlayerFloorHeight(_playerAvatar, position), position.z);
		List<RoomVolume> rooms = (_playerAvatar.RoomVolumeCheck ? _playerAvatar.RoomVolumeCheck.CurrentRooms : null);
		Vector3 forward = _playerAvatar.transform.forward;
		float num = Mathf.Atan2(forward.z, forward.x);
		float num2 = 0f;
		foreach (Item item in ItemFloorItemsGet())
		{
			float num3 = ItemFloorSize(item.itemVolume);
			bool flag = false;
			while (!flag)
			{
				float num4 = 1.6f + num2 * 1.1f / (MathF.PI * 2f);
				if (num4 > 14f)
				{
					return list;
				}
				Vector3 vector2 = new Vector3(Mathf.Cos(num + num2), 0f, Mathf.Sin(num + num2));
				num2 += 0.15f / num4;
				if (ItemFloorSpotTry(vector + vector2 * num4, num3, vector, position, rooms, list, out var _floorPosition))
				{
					list.Add(new ItemFloorSpot
					{
						item = item,
						position = _floorPosition + Vector3.up * (num3 * 0.5f + 0.1f),
						rotation = ItemFloorRotation(item, -vector2),
						radius = num3 * 0.5f
					});
					flag = true;
				}
			}
		}
		return list;
	}

	private bool ItemFloorSpotTry(Vector3 _candidate, float _size, Vector3 _center, Vector3 _eyePosition, List<RoomVolume> _rooms, List<ItemFloorSpot> _spots, out Vector3 _floorPosition)
	{
		_floorPosition = _candidate;
		if (!ItemFloorSpacingFree(_candidate, _size * 0.5f, _spots))
		{
			return false;
		}
		int mask = LayerMask.GetMask("Default");
		if (!Physics.Raycast(_candidate + Vector3.up * 1f, Vector3.down, out var hitInfo, 2f, mask, QueryTriggerInteraction.Ignore))
		{
			return false;
		}
		if (hitInfo.normal.y < 0.7f || Mathf.Abs(hitInfo.point.y - _center.y) > 0.6f)
		{
			return false;
		}
		_floorPosition = hitInfo.point;
		if (Physics.Linecast(_eyePosition, _floorPosition + Vector3.up * 0.4f, mask, QueryTriggerInteraction.Ignore))
		{
			return false;
		}
		if (!ItemFloorInPlayerRoom(_floorPosition, _rooms))
		{
			return false;
		}
		float num = _size * 0.5f;
		int mask2 = LayerMask.GetMask("Default", "PhysGrabObject", "PhysGrabObjectCart", "PhysGrabObjectHinge", "StaticGrabObject");
		return !Physics.CheckBox(_floorPosition + Vector3.up * (num + 0.05f), Vector3.one * num, Quaternion.identity, mask2, QueryTriggerInteraction.Ignore);
	}

	private bool ItemFloorSpacingFree(Vector3 _candidate, float _radius, List<ItemFloorSpot> _spots)
	{
		foreach (ItemFloorSpot _spot in _spots)
		{
			Vector3 vector = _spot.position - _candidate;
			vector.y = 0f;
			float num = _spot.radius + _radius + 0.2f;
			if (vector.sqrMagnitude < num * num)
			{
				return false;
			}
		}
		return true;
	}

	private bool ItemFloorInPlayerRoom(Vector3 _floorPosition, List<RoomVolume> _rooms)
	{
		if (_rooms == null || _rooms.Count == 0)
		{
			return true;
		}
		if (SemiFunc.GetRoomVolumeAtPosition(_floorPosition + Vector3.up * 0.3f, out var room, out var _))
		{
			return _rooms.Contains(room);
		}
		return false;
	}

	private float ItemFloorPlayerFloorHeight(PlayerAvatar _playerAvatar, Vector3 _eyePosition)
	{
		if (Physics.Raycast(_eyePosition, Vector3.down, out var hitInfo, 4f, LayerMask.GetMask("Default"), QueryTriggerInteraction.Ignore))
		{
			return hitInfo.point.y;
		}
		return _playerAvatar.transform.position.y;
	}

	private Quaternion ItemFloorRotation(Item _item, Vector3 _towardPlayer)
	{
		Quaternion quaternion = _item.spawnRotationOffset;
		if (Quaternion.Dot(quaternion, quaternion) < 0.5f)
		{
			quaternion = Quaternion.identity;
		}
		return Quaternion.LookRotation(_towardPlayer, Vector3.up) * quaternion;
	}

	private List<Item> ItemFloorItemsGet()
	{
		return (from x in StatsManager.instance.itemDictionary.Values.Where((Item x) => (bool)x && !x.disabled && x.physicalItem && x.prefab != null && x.prefab.IsValid()).Distinct()
			orderby x.itemType, x.itemVolume, x.name
			select x).ToList();
	}

	private float ItemFloorSize(SemiFunc.itemVolume _itemVolume)
	{
		return _itemVolume switch
		{
			SemiFunc.itemVolume.small => 0.4f, 
			SemiFunc.itemVolume.medium => 0.6f, 
			SemiFunc.itemVolume.large => 0.9f, 
			SemiFunc.itemVolume.large_wide => 1.3f, 
			SemiFunc.itemVolume.power_crystal => 0.45f, 
			SemiFunc.itemVolume.large_high => 0.9f, 
			SemiFunc.itemVolume.upgrade => 0.5f, 
			SemiFunc.itemVolume.healthPack => 0.5f, 
			SemiFunc.itemVolume.large_plus => 1.3f, 
			SemiFunc.itemVolume.vehicle => 2.2f, 
			_ => 0.6f, 
		};
	}
}
