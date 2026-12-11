using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Platforms;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using WebSocketSharp;

public class ChatManager : MonoBehaviour
{
	public enum PossessChatID
	{
		None = 0,
		LovePotion = 1,
		Ouch = 2,
		SelfDestruct = 3,
		Betrayal = 4,
		SelfDestructCancel = 5
	}

	public enum ChatState
	{
		Inactive = 0,
		Active = 1,
		Possessed = 2,
		Send = 3
	}

	public class PossessMessage
	{
		public PossessChatID possessChatID;

		public string message;

		public string localeCode;

		public float typingSpeed;

		public Color possessColor;

		public float messageDelay;

		public bool sendInTaxmanChat;

		public int sendInTaxmanChatEmojiInt;

		public UnityEvent eventExecutionAfterMessageIsDone;

		public PossessMessage(PossessChatID _possessChatID, string message, float typingSpeed, Color possessColor, float messageDelay, bool sendInTaxmanChat, int sendInTaxmanChatEmojiInt, UnityEvent eventExecutionAfterMessageIsDone, string localeCode = null)
		{
			possessChatID = _possessChatID;
			this.message = message;
			this.localeCode = localeCode;
			this.typingSpeed = typingSpeed;
			this.possessColor = possessColor;
			this.messageDelay = messageDelay;
			this.sendInTaxmanChat = sendInTaxmanChat;
			this.sendInTaxmanChatEmojiInt = sendInTaxmanChatEmojiInt;
			this.eventExecutionAfterMessageIsDone = eventExecutionAfterMessageIsDone;
		}
	}

	public class PossessMessageBatch
	{
		public List<PossessMessage> messages = new List<PossessMessage>();

		public int messagePrio;

		public bool isProcessing;

		public PossessMessageBatch(int messagePrio)
		{
			this.messagePrio = messagePrio;
		}
	}

	public static ChatManager instance;

	internal bool chatActive;

	internal bool localPlayerAvatarFetched;

	internal bool textMeshFetched;

	internal PlayerAvatar playerAvatar;

	internal string prevChatMessage = "";

	internal string chatMessage = "";

	private const int chatMessageMaxLength = 50;

	public TextMeshProUGUI chatText;

	private float spamTimer;

	private bool chatDeleteRepeating;

	private float chatDeleteRepeatTimer;

	private List<string> chatHistory = new List<string>();

	private GamepadTextInput gamepadTextInput;

	private int chatHistoryIndex;

	private float possessLetterDelay;

	private bool wasPossessed;

	private int wasPossessedPrio;

	private bool betrayalActive;

	internal PossessChatID activePossession;

	internal float activePossessionTimer;

	public PossessChatID currentPossessChatID;

	private List<PossessMessageBatch> possessBatchQueue = new List<PossessMessageBatch>();

	private PossessMessageBatch currentBatch;

	private int currentMessageIndex;

	private bool isScheduling;

	private PossessMessageBatch scheduledBatch;

	private float isSpeakingTimer;

	private Keyboard keyboard;

	private readonly char[] surrogateChars = new char[2];

	private readonly List<string> surrogatePairs = new List<string>();

	private string compositionString;

	private ChatState chatState;

	private PossessMessage currentPossessMessage;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		gamepadTextInput = new GamepadTextInput(GamepadTextInputSubmitted);
		if (instance == null)
		{
			instance = this;
			Object.DontDestroyOnLoad(base.gameObject);
		}
		else if (instance != this)
		{
			Object.Destroy(base.gameObject);
		}
	}

	private void OnEnable()
	{
		InputSystem.onDeviceChange += RefreshKeyboard;
		BindKeyboard(Keyboard.current);
	}

	private void OnDisable()
	{
		InputSystem.onDeviceChange -= RefreshKeyboard;
		UnbindKeyboard();
		gamepadTextInput.Close();
	}

	private void OnDestroy()
	{
		InputSystem.onDeviceChange -= RefreshKeyboard;
		UnbindKeyboard();
	}

	private void RefreshKeyboard(InputDevice device, InputDeviceChange change)
	{
		if (device is Keyboard)
		{
			BindKeyboard(Keyboard.current);
		}
	}

	private void BindKeyboard(Keyboard _keyboard)
	{
		if (keyboard != _keyboard)
		{
			UnbindKeyboard();
			keyboard = _keyboard;
			if (keyboard != null)
			{
				keyboard.SetIMEEnabled(chatState == ChatState.Active);
				Input.imeCompositionMode = ((chatState == ChatState.Active) ? IMECompositionMode.On : IMECompositionMode.Off);
				keyboard.onTextInput += OnTextInput;
				keyboard.onIMECompositionChange += OnCompositionChange;
			}
		}
	}

	private void OnCompositionChange(IMECompositionString _compositionString)
	{
		compositionString = _compositionString.ToString();
	}

	private void UnbindKeyboard()
	{
		if (keyboard != null)
		{
			keyboard.onTextInput -= OnTextInput;
			keyboard.onIMECompositionChange -= OnCompositionChange;
			keyboard.SetIMEEnabled(enabled: false);
			Input.imeCompositionMode = IMECompositionMode.Off;
			compositionString = "";
			keyboard = null;
		}
	}

	private void OnTextInput(char c)
	{
		if (char.IsHighSurrogate(c))
		{
			surrogateChars[0] = c;
		}
		else if (char.IsLowSurrogate(c))
		{
			surrogateChars[1] = c;
			surrogatePairs.Add(new string(surrogateChars));
		}
	}

	private void SetChatColor(Color color)
	{
		chatText.color = color;
	}

	public void ClearAllChatBatches()
	{
		possessBatchQueue.Clear();
		currentBatch = null;
	}

	public void ForceSendMessage(string _message)
	{
		chatMessage = _message;
		ForceConfirmChat();
	}

	private void CharRemoveEffect()
	{
		ChatUI.instance.SemiUITextFlashColor(Color.red, 0.2f);
		ChatUI.instance.SemiUISpringShakeX(5f, 5f, 0.2f);
		MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Dud, null, 2f, 1f, soundOnly: true);
	}

	public void AddLetterToChat(string letter)
	{
		prevChatMessage = chatMessage;
		chatMessage += letter;
		chatText.text = chatMessage;
	}

	public void ForceConfirmChat()
	{
		StateSet(ChatState.Send);
	}

	private void ChatReset()
	{
		chatMessage = "";
	}

	private void PossessChatLovePotion()
	{
		playerAvatar.OverridePupilSize(3f, 4, 1f, 1f, 15f, 0.3f);
		playerAvatar.playerHealth.EyeMaterialOverride(PlayerHealth.EyeOverrideState.Love, 0.25f, 0);
	}

	private void PossessChatCustomLogic()
	{
		switch (activePossession)
		{
		case PossessChatID.LovePotion:
			PossessChatLovePotion();
			break;
		case PossessChatID.SelfDestruct:
			if (!playerAvatar)
			{
				return;
			}
			playerAvatar.playerHealth.EyeMaterialOverride(PlayerHealth.EyeOverrideState.Red, 0.25f, 0);
			break;
		case PossessChatID.Betrayal:
			if (!playerAvatar)
			{
				return;
			}
			playerAvatar.playerHealth.EyeMaterialOverride(PlayerHealth.EyeOverrideState.Red, 0.25f, 0);
			break;
		case PossessChatID.SelfDestructCancel:
			if (!playerAvatar)
			{
				return;
			}
			playerAvatar.playerHealth.EyeMaterialOverride(PlayerHealth.EyeOverrideState.Green, 0.25f, 0);
			break;
		}
		if (isSpeakingTimer > 0f)
		{
			isSpeakingTimer -= Time.deltaTime;
		}
		if (isSpeakingTimer < 0.2f && (bool)playerAvatar && (bool)playerAvatar.voiceChat && (bool)playerAvatar.voiceChat.ttsVoice && playerAvatar.voiceChat.ttsVoice.isSpeaking)
		{
			isSpeakingTimer = 0.2f;
		}
		if (isSpeakingTimer <= 0f && possessBatchQueue.Count == 0 && currentBatch == null)
		{
			currentPossessChatID = PossessChatID.None;
		}
	}

	public void PossessChatScheduleStart(int messagePrio)
	{
		bool flag = false;
		if (currentBatch != null && messagePrio < currentBatch.messagePrio)
		{
			InterruptCurrentPossessBatch();
			ChatReset();
			flag = true;
		}
		if (currentBatch == null)
		{
			flag = true;
		}
		if (flag)
		{
			isScheduling = true;
			scheduledBatch = new PossessMessageBatch(messagePrio);
		}
	}

	public void PossessChatScheduleEnd()
	{
		if (isScheduling)
		{
			isScheduling = false;
			EnqueuePossessBatch(scheduledBatch);
			scheduledBatch = null;
		}
	}

	public void PossessChat(PossessChatID _possessChatID, string message, float typingSpeed, Color _possessColor, float _messageDelay = 0f, bool sendInTaxmanChat = false, int sendInTaxmanChatEmojiInt = 0, UnityEvent eventExecutionAfterMessageIsDone = null, string _localeCode = null)
	{
		isSpeakingTimer = 1f;
		PossessMessage item = new PossessMessage(_possessChatID, message, typingSpeed, _possessColor, _messageDelay, sendInTaxmanChat, sendInTaxmanChatEmojiInt, eventExecutionAfterMessageIsDone, _localeCode);
		if (isScheduling)
		{
			scheduledBatch.messages.Add(item);
		}
	}

	private void EnqueuePossessBatch(PossessMessageBatch batch)
	{
		if (currentBatch == null)
		{
			StartPossessBatch(batch);
		}
		else if (batch.messagePrio < currentBatch.messagePrio)
		{
			InterruptCurrentPossessBatch();
			StartPossessBatch(batch);
		}
		else if (batch.messagePrio <= currentBatch.messagePrio)
		{
			possessBatchQueue.Add(batch);
		}
	}

	private void StartPossessBatch(PossessMessageBatch batch)
	{
		currentBatch = batch;
		currentBatch.isProcessing = true;
		currentMessageIndex = 0;
		StartPossessMessage(currentBatch.messages[currentMessageIndex]);
	}

	private void InterruptCurrentPossessBatch()
	{
		ChatReset();
		currentBatch = null;
		possessBatchQueue.Clear();
		wasPossessed = false;
		wasPossessedPrio = 0;
	}

	private void StartPossessMessage(PossessMessage message)
	{
		ChatReset();
		possessLetterDelay = 0f;
		SetChatColor(message.possessColor);
		currentPossessMessage = message;
		StateSet(ChatState.Possessed);
		currentPossessChatID = message.possessChatID;
	}

	private void PossessionReset()
	{
		currentPossessChatID = PossessChatID.None;
		currentBatch = null;
		possessBatchQueue.Clear();
		wasPossessed = false;
		wasPossessedPrio = 0;
		ChatReset();
		StateSet(ChatState.Inactive);
	}

	private void TypeEffect(Color _color)
	{
		ChatUI.instance.SemiUITextFlashColor(_color, 0.2f);
		ChatUI.instance.SemiUISpringShakeY(2f, 5f, 0.2f);
		MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Tick, null, 2f, 0.2f, soundOnly: true, chatState != ChatState.Possessed);
	}

	public void TumbleInterruption()
	{
		if (!(activePossessionTimer > 0f))
		{
			PossessionReset();
			if ((bool)playerAvatar && (bool)playerAvatar.voiceChat && (bool)playerAvatar.voiceChat.ttsVoice && playerAvatar.voiceChat.ttsVoice.isSpeaking)
			{
				List<string> list = new List<string>
				{
					"Ouch! Ouch! Ouch!", "Ow! Ow! Ow!", "Oof! Oof! Oof!", "Owie! Wowie! Zowie!", "Ouchie! Ouchie! Ouchie!", "error error error", "system error", "fatal error", "error 404", "runtime error",
					"imma falling", "falling over", "ooooooooh!", "oh nooooo!", "AAAAAAH! AAH!", "AAAAAAAAAAAAAAH!", "AAAAAAAAAAAAAAAAAAAAAAAAAAAH!", "OH! OH! OH!", "AH! AH! AH!"
				};
				int index = Random.Range(0, list.Count);
				string english = list[index];
				PossessChatScheduleStart(3);
				PossessChatLocalized(PossessChatID.Ouch, ScriptedTTS.Group.Ouch, index, english, 1f, Color.red);
				PossessChatScheduleEnd();
			}
		}
	}

	private void StateInactive()
	{
		ChatUI.instance.Hide();
		chatMessage = "";
		chatActive = false;
		chatDeleteRepeating = false;
		if ((!MenuManager.instance || !MenuManager.instance.currentMenuPage || (MenuManager.instance.currentMenuPage.menuPageIndex != MenuPageIndex.Escape && MenuManager.instance.currentMenuPage.menuPageIndex != MenuPageIndex.Settings)) && SemiFunc.NoTextInputsActive() && SemiFunc.InputDown(InputKey.Chat))
		{
			TutorialDirector.instance.playerChatted = true;
			MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Action, null, 1f, 1f, soundOnly: true);
			chatActive = !chatActive;
			StateSet(ChatState.Active);
			chatHistoryIndex = 0;
		}
	}

	private void ChatPasteLogic()
	{
		if ((!Input.GetKey(KeyCode.LeftControl) && !Input.GetKey(KeyCode.RightControl)) || !Input.GetKeyDown(KeyCode.V))
		{
			return;
		}
		string systemCopyBuffer = GUIUtility.systemCopyBuffer;
		if (string.IsNullOrEmpty(systemCopyBuffer))
		{
			return;
		}
		systemCopyBuffer = systemCopyBuffer.Replace("\t", " ").Replace("\r", " ").Replace("\n", " ");
		for (int num = systemCopyBuffer.Length - 1; num >= 0; num--)
		{
			if (char.IsControl(systemCopyBuffer[num]))
			{
				systemCopyBuffer = systemCopyBuffer.Remove(num, 1);
			}
		}
		systemCopyBuffer = systemCopyBuffer.Trim();
		if (systemCopyBuffer.Length == 0)
		{
			return;
		}
		int num2 = 50 - chatMessage.Length;
		if (num2 <= 0)
		{
			PasteCutOffEffect();
			return;
		}
		bool num3 = systemCopyBuffer.Length > num2;
		if (num3)
		{
			systemCopyBuffer = systemCopyBuffer.Substring(0, num2);
		}
		chatMessage += systemCopyBuffer;
		prevChatMessage = chatMessage;
		chatText.text = chatMessage;
		if (num3)
		{
			PasteCutOffEffect();
		}
		else
		{
			TypeEffect(Color.cyan);
		}
	}

	private bool ChatDeleteRepeatPressed()
	{
		if (SemiFunc.InputDown(InputKey.ChatDelete))
		{
			chatDeleteRepeating = true;
			chatDeleteRepeatTimer = 0.4f;
			return true;
		}
		if (!chatDeleteRepeating || !SemiFunc.InputHold(InputKey.ChatDelete))
		{
			chatDeleteRepeating = false;
			return false;
		}
		chatDeleteRepeatTimer -= Time.deltaTime;
		if (chatDeleteRepeatTimer > 0f)
		{
			return false;
		}
		chatDeleteRepeatTimer = 0.09f;
		return true;
	}

	private void PasteCutOffEffect()
	{
		ChatUI.instance.SemiUITextFlashColor(Color.red, 0.2f);
		ChatUI.instance.SemiUISpringShakeX(10f, 10f, 0.3f);
		ChatUI.instance.SemiUISpringScale(0.05f, 5f, 0.2f);
		MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Deny, null, 1f, 1f, soundOnly: true);
	}

	private void StateActive()
	{
		gamepadTextInput.Update();
		if (!gamepadTextInput.IsOpen && Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame)
		{
			GamepadTextInputShow();
		}
		if (SemiFunc.InputDown(InputKey.Back))
		{
			StateSet(ChatState.Inactive);
			ChatUI.instance.SemiUISpringShakeX(10f, 10f, 0.3f);
			ChatUI.instance.SemiUISpringScale(0.05f, 5f, 0.2f);
			MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Deny, null, 1f, 1f, soundOnly: true);
			return;
		}
		if (Input.GetKeyDown(KeyCode.UpArrow) && chatHistory.Count > 0)
		{
			if (chatHistoryIndex > 0)
			{
				chatHistoryIndex--;
			}
			else
			{
				chatHistoryIndex = chatHistory.Count - 1;
			}
			chatMessage = chatHistory[chatHistoryIndex];
			chatText.text = chatMessage;
			ChatUI.instance.SemiUITextFlashColor(Color.cyan, 0.2f);
			ChatUI.instance.SemiUISpringShakeY(2f, 5f, 0.2f);
			MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Tick, null, 1f, 0.2f, soundOnly: true);
		}
		if (Input.GetKeyDown(KeyCode.DownArrow) && chatHistory.Count > 0)
		{
			if (chatHistoryIndex < chatHistory.Count - 1)
			{
				chatHistoryIndex++;
			}
			else
			{
				chatHistoryIndex = 0;
			}
			chatMessage = chatHistory[chatHistoryIndex];
			chatText.text = chatMessage;
			ChatUI.instance.SemiUITextFlashColor(Color.cyan, 0.2f);
			ChatUI.instance.SemiUISpringShakeY(2f, 5f, 0.2f);
			MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Tick, null, 1f, 0.2f, soundOnly: true);
		}
		SemiFunc.InputDisableMovement();
		ChatPasteLogic();
		if (ChatDeleteRepeatPressed() && compositionString.IsNullOrEmpty())
		{
			if (chatMessage.Length > 0)
			{
				chatMessage = chatMessage.Remove(chatMessage.Length - 1);
				chatText.text = chatMessage;
				CharRemoveEffect();
			}
		}
		else
		{
			prevChatMessage = chatMessage;
			string text = chatMessage;
			string text2 = new string(Input.inputString.Where((char _character) => !char.IsControl(_character) && _character != '\ufffd').ToArray());
			chatMessage += string.Join("\u200d", surrogatePairs);
			surrogatePairs.Clear();
			chatMessage += text2;
			if (chatMessage.Length > 50)
			{
				ChatUI.instance.SemiUITextFlashColor(Color.red, 0.2f);
				ChatUI.instance.SemiUISpringShakeX(10f, 10f, 0.3f);
				ChatUI.instance.SemiUISpringScale(0.05f, 5f, 0.2f);
				MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Deny, null, 1f, 1f, soundOnly: true);
				chatMessage = text;
			}
			if (prevChatMessage != chatMessage)
			{
				chatText.text = chatMessage;
				prevChatMessage = chatMessage;
				TypeEffect(Color.yellow);
			}
		}
		if (SemiFunc.InputDown(InputKey.ChatConfirm) && string.IsNullOrEmpty(compositionString))
		{
			if (chatMessage != "")
			{
				StateSet(ChatState.Send);
			}
			else
			{
				StateSet(ChatState.Inactive);
			}
		}
		string text3 = ((Mathf.Sin(Time.time * 10f) > 0f) ? "|" : "\u200b");
		SetIMECursorPosition();
		chatText.text = chatMessage + compositionString + text3;
		if (SemiFunc.InputDown(InputKey.Back))
		{
			StateSet(ChatState.Inactive);
		}
	}

	private void SetIMECursorPosition()
	{
		if (keyboard != null)
		{
			float y = HUDCanvas.instance.rect.sizeDelta.y;
			float x = HUDCanvas.instance.rect.sizeDelta.x;
			Vector3 localPosition = chatText.transform.localPosition;
			Vector2 preferredValues = chatText.GetPreferredValues((chatText.text.Length <= 1) ? "|" : chatText.text);
			localPosition.x += preferredValues.x;
			localPosition.y = y - localPosition.y - preferredValues.y;
			float num = 0f;
			float num2 = 0f;
			float num3 = (float)Screen.width / (float)Screen.height;
			float num4 = (float)Screen.width / x;
			if (num3 > 1.7777778f)
			{
				num = ((float)Screen.width - (float)Screen.height * 1.7777778f) * 0.5f;
				num4 = (float)Screen.height / y;
			}
			else if (num3 < 1.7777778f)
			{
				num2 = ((float)Screen.height - (float)Screen.width * 0.5625f) * 0.5f;
			}
			num += localPosition.x * num4;
			num2 += localPosition.y * num4;
			keyboard?.SetIMECursorPosition(new Vector2(num, num2));
		}
	}

	private void StatePossessed()
	{
		chatActive = true;
		spamTimer = 0f;
		if (currentPossessMessage != null)
		{
			SetChatColor(currentPossessMessage.possessColor);
		}
		if (currentPossessMessage == null)
		{
			currentMessageIndex++;
			if (currentBatch != null && currentMessageIndex < currentBatch.messages.Count)
			{
				StartPossessMessage(currentBatch.messages[currentMessageIndex]);
				return;
			}
			if (currentBatch != null && currentBatch.messages.Count == currentMessageIndex && currentBatch.isProcessing)
			{
				currentBatch.isProcessing = false;
				currentBatch = null;
			}
			if (possessBatchQueue.Count > 0)
			{
				StartPossessBatch(possessBatchQueue[0]);
				possessBatchQueue.RemoveAt(0);
			}
			else
			{
				StateSet(ChatState.Inactive);
				currentBatch = null;
			}
			return;
		}
		bool flag = false;
		if (currentPossessMessage.typingSpeed == -1f)
		{
			flag = true;
		}
		if (possessLetterDelay <= 0f)
		{
			if (currentPossessMessage.message.Length > 0 && !flag)
			{
				string nextTextElement = StringInfo.GetNextTextElement(currentPossessMessage.message);
				currentPossessMessage.message = currentPossessMessage.message.Substring(nextTextElement.Length);
				possessLetterDelay = Random.Range(0.005f, 0.05f);
				TypeEffect(currentPossessMessage.possessColor);
				AddLetterToChat(nextTextElement);
			}
			else
			{
				if (isSpeakingTimer > 0f && wasPossessed && currentBatch != null && wasPossessedPrio <= currentBatch.messagePrio)
				{
					return;
				}
				if (currentPossessMessage.messageDelay > 0f)
				{
					currentPossessMessage.messageDelay -= Time.deltaTime;
					return;
				}
				if (flag)
				{
					chatMessage = currentPossessMessage.message;
				}
				wasPossessed = true;
				if (currentBatch != null)
				{
					wasPossessedPrio = currentBatch.messagePrio;
				}
				StateSet(ChatState.Send);
			}
		}
		else
		{
			possessLetterDelay -= Time.deltaTime * currentPossessMessage.typingSpeed;
			if (currentPossessMessage.typingSpeed == -1f)
			{
				possessLetterDelay = 0f;
			}
		}
	}

	private void PossessChatLocalized(PossessChatID possessChatID, ScriptedTTS.Group group, int index, string english, float typingSpeed, Color possessColor, float messageDelay = 0f, bool sendInTaxmanChat = false, int sendInTaxmanChatEmojiInt = 0, UnityEvent eventExecutionAfterMessageIsDone = null)
	{
		string line = ScriptedTTS.GetLine(group, index, english, out var localeCode);
		PossessChat(possessChatID, line, typingSpeed, possessColor, messageDelay, sendInTaxmanChat, sendInTaxmanChatEmojiInt, eventExecutionAfterMessageIsDone, localeCode);
	}

	private void SelfDestruct()
	{
		float delay = Random.Range(0.2f, 3f);
		StartCoroutine(SelfDestructCoroutine(delay));
	}

	private void BetrayalSelfDestruct()
	{
		float delay = Random.Range(0.2f, 3f);
		StartCoroutine(BetrayalSelfDestructCoroutine(delay));
	}

	public void PossessLeftBehind()
	{
		if ((bool)playerAvatar && !playerAvatar.isDisabled && !playerAvatar.RoomVolumeCheck.inTruck)
		{
			betrayalActive = true;
			PossessChatScheduleStart(2);
			string leftBehind = ScriptedTTS.GetLeftBehind(SemiFunc.MessageGeneratedGetLeftBehind(), out var localeCode);
			PossessChat(PossessChatID.Betrayal, leftBehind, 0.5f, Color.red, 0f, sendInTaxmanChat: true, 2, null, localeCode);
			PossessChatLocalized(PossessChatID.Betrayal, ScriptedTTS.Group.TruckWarning, 0, "I need to get to the truck in...", 0.4f, Color.red, 0f, sendInTaxmanChat: true, 2);
			PossessChat(PossessChatID.Betrayal, "10...", 0.25f, Color.red, 0f, sendInTaxmanChat: true, 2);
			PossessChat(PossessChatID.Betrayal, "9...", 0.25f, Color.red, 0.3f, sendInTaxmanChat: true, 2);
			PossessChat(PossessChatID.Betrayal, "8...", 0.25f, Color.red, 0.3f, sendInTaxmanChat: true, 2);
			PossessChat(PossessChatID.Betrayal, "7...", 0.25f, Color.red, 0.3f, sendInTaxmanChat: true, 2);
			PossessChat(PossessChatID.Betrayal, "6...", 0.25f, Color.red, 0.3f, sendInTaxmanChat: true, 2);
			PossessChat(PossessChatID.Betrayal, "5...", 0.25f, Color.red, 0.3f, sendInTaxmanChat: true, 2);
			PossessChat(PossessChatID.Betrayal, "4...", 0.25f, Color.red, 0.3f, sendInTaxmanChat: true, 2);
			PossessChat(PossessChatID.Betrayal, "3...", 0.25f, Color.red, 0.3f, sendInTaxmanChat: true, 2);
			PossessChat(PossessChatID.Betrayal, "2...", 0.25f, Color.red, 0.3f, sendInTaxmanChat: true, 2);
			PossessChat(PossessChatID.Betrayal, "1...", 0.5f, Color.red, 0.3f, sendInTaxmanChat: true, 2);
			UnityEvent unityEvent = new UnityEvent();
			unityEvent.AddListener(BetrayalSelfDestruct);
			List<string> list = new List<string> { "betrayal", "betrayal detected", "i'm sorry", "I failed", "oh no, not again", "teamwork makes the dream work", "I thought we were friends", "I thought we were a team", "I thought we were in this together", "I thought we were a family" };
			int index = Random.Range(0, list.Count);
			string english = list[index];
			PossessChatLocalized(PossessChatID.SelfDestruct, ScriptedTTS.Group.BetrayalFarewell, index, english, 2f, Color.red, 0f, sendInTaxmanChat: true, 2, unityEvent);
			PossessChatScheduleEnd();
		}
	}

	public void PossessCancelSelfDestruction()
	{
		if ((bool)playerAvatar && !playerAvatar.isDisabled)
		{
			PossessChatScheduleEnd();
			possessBatchQueue.Clear();
			currentBatch = null;
			betrayalActive = false;
			PossessChatScheduleStart(1);
			PossessChatLocalized(PossessChatID.SelfDestructCancel, ScriptedTTS.Group.SelfDestructCancel, 0, "SELF DESTRUCT SEQUENCE CANCELLED!", 2f, Color.green);
			PossessChatScheduleEnd();
		}
	}

	public void PossessSelfDestruction()
	{
		if ((bool)playerAvatar && !playerAvatar.isDisabled)
		{
			PossessChatScheduleStart(-1);
			UnityEvent unityEvent = new UnityEvent();
			unityEvent.AddListener(SelfDestruct);
			List<string> list = new List<string>
			{
				"i'm out", "Farewell", "Adieu", "sayonara", "Auf Wiedersehen", "adios", "ciao", "Au Revoir", "hasta la vista", "see You Later",
				"later", "peace OUT", "catch you later", "later gator", "toodles", "bye bye", "bye", "AAAAAAAAAAAAH!", "AAAAAAAAAAAAAAAAAAAAAAAH!", "bye... ... oh?",
				"this will hurt", "it's over for me", "why me?", "I'm sorry", "i see the light", "sad but necessary", "HEJ DÅ!"
			};
			int index = Random.Range(0, list.Count);
			string english = list[index];
			PossessChatLocalized(PossessChatID.SelfDestruct, ScriptedTTS.Group.SelfDestruct, index, english, 2f, Color.red, 0f, sendInTaxmanChat: true, 2, unityEvent);
			PossessChatScheduleEnd();
		}
	}

	private IEnumerator BetrayalSelfDestructCoroutine(float delay)
	{
		yield return new WaitForSeconds(delay);
		if (betrayalActive)
		{
			betrayalActive = false;
			PlayerAvatar.instance.playerHealth.Hurt(PlayerAvatar.instance.playerHealth.health, savingGrace: false);
		}
	}

	private IEnumerator SelfDestructCoroutine(float delay)
	{
		yield return new WaitForSeconds(delay);
		PlayerAvatar.instance.playerHealth.Hurt(PlayerAvatar.instance.playerHealth.health, savingGrace: false);
	}

	public bool IsPossessed(PossessChatID _possessChatID)
	{
		return activePossession == _possessChatID;
	}

	private void StateSend()
	{
		bool possessed = false;
		if (currentPossessMessage != null && currentPossessMessage.sendInTaxmanChat && (bool)TruckScreenText.instance)
		{
			TruckScreenText.instance.MessageSendCustom(PlayerController.instance.playerName, chatMessage, currentPossessMessage.sendInTaxmanChatEmojiInt);
		}
		if (currentPossessMessage != null)
		{
			possessed = true;
		}
		MessageSend(possessed);
		if (currentPossessMessage != null && currentPossessMessage.eventExecutionAfterMessageIsDone != null)
		{
			currentPossessMessage.eventExecutionAfterMessageIsDone.Invoke();
		}
		currentPossessMessage = null;
		StateSet(ChatState.Possessed);
	}

	private void StateSet(ChatState _newState)
	{
		if (chatState != _newState)
		{
			if (_newState == ChatState.Active)
			{
				keyboard?.SetIMEEnabled(enabled: true);
				Input.imeCompositionMode = IMECompositionMode.On;
			}
			else if (chatState == ChatState.Active)
			{
				keyboard?.SetIMEEnabled(enabled: false);
				Input.imeCompositionMode = IMECompositionMode.Off;
				compositionString = null;
				gamepadTextInput.Close();
			}
			chatState = _newState;
		}
	}

	private void GamepadTextInputShow()
	{
		gamepadTextInput.Show(chatText ? chatText.rectTransform : null, "", 50, chatMessage);
	}

	private void GamepadTextInputSubmitted(string _text)
	{
		if (chatState == ChatState.Active)
		{
			chatMessage = ((_text.Length > 50) ? _text.Remove(50) : _text);
			chatText.text = chatMessage;
			StateSet((chatMessage != "") ? ChatState.Send : ChatState.Inactive);
		}
	}

	private void ImportantFetches()
	{
		if (!chatText)
		{
			textMeshFetched = false;
		}
		if (!playerAvatar)
		{
			localPlayerAvatarFetched = false;
		}
		if (!textMeshFetched && (bool)ChatUI.instance && (bool)ChatUI.instance.chatText)
		{
			chatText = ChatUI.instance.chatText;
			textMeshFetched = true;
		}
		if (localPlayerAvatarFetched)
		{
			return;
		}
		if (SemiFunc.IsMultiplayer())
		{
			List<PlayerAvatar> list = SemiFunc.PlayerGetList();
			if (list.Count <= 0)
			{
				return;
			}
			{
				foreach (PlayerAvatar item in list)
				{
					if (item.isLocal)
					{
						playerAvatar = item;
						localPlayerAvatarFetched = true;
						break;
					}
				}
				return;
			}
		}
		playerAvatar = PlayerAvatar.instance;
		localPlayerAvatarFetched = true;
	}

	private void NewLevelResets()
	{
		betrayalActive = false;
		localPlayerAvatarFetched = false;
		textMeshFetched = false;
		PossessionReset();
	}

	private void PossessionActive()
	{
		if (activePossessionTimer <= 0f)
		{
			activePossession = PossessChatID.None;
		}
		if (activePossessionTimer > 0f)
		{
			activePossessionTimer -= Time.deltaTime;
		}
		if (currentPossessChatID != PossessChatID.None || (activePossession != PossessChatID.None && isSpeakingTimer > 0f))
		{
			activePossessionTimer = 0.5f;
			activePossession = currentPossessChatID;
		}
	}

	private void Update()
	{
		PossessionActive();
		if ((bool)playerAvatar && playerAvatar.isDisabled && (possessBatchQueue.Count > 0 || currentBatch != null))
		{
			InterruptCurrentPossessBatch();
		}
		if (!SemiFunc.IsMultiplayer())
		{
			ChatUI.instance.Hide();
			chatMessage = "";
			chatActive = false;
			chatDeleteRepeating = false;
			if (chatState != ChatState.Inactive)
			{
				StateSet(ChatState.Inactive);
			}
			return;
		}
		if (!LevelGenerator.Instance.Generated)
		{
			NewLevelResets();
			return;
		}
		ImportantFetches();
		PossessChatCustomLogic();
		if (textMeshFetched && localPlayerAvatarFetched)
		{
			switch (chatState)
			{
			case ChatState.Inactive:
				StateInactive();
				break;
			case ChatState.Active:
				StateActive();
				break;
			case ChatState.Possessed:
				StatePossessed();
				break;
			case ChatState.Send:
				StateSend();
				break;
			}
			PossessChatCustomLogic();
			if (spamTimer > 0f)
			{
				spamTimer -= Time.deltaTime;
			}
			if (SemiFunc.PerSecond(15f, this) && betrayalActive && PlayerController.instance.playerAvatarScript.RoomVolumeCheck.inTruck)
			{
				PossessCancelSelfDestruction();
			}
		}
	}

	public bool StateIsActive()
	{
		return chatState == ChatState.Active;
	}

	public bool StateIsPossessed()
	{
		return chatState == ChatState.Possessed;
	}

	public bool StateIsSend()
	{
		return chatState == ChatState.Send;
	}

	public bool StateIsInactive()
	{
		return chatState == ChatState.Inactive;
	}

	private void MessageSend(bool _possessed = false)
	{
		if (!(chatMessage == "") && spamTimer <= 0f)
		{
			playerAvatar.ChatMessageSend(chatMessage, (!_possessed) ? null : currentPossessMessage?.localeCode);
			if (!_possessed)
			{
				chatHistory.Add(chatMessage);
			}
			if (chatHistory.Count > 20)
			{
				chatHistory.RemoveAt(0);
			}
			chatHistory = chatHistory.AsEnumerable().Reverse().Distinct()
				.Reverse()
				.ToList();
			ChatReset();
			chatText.text = chatMessage;
			chatActive = false;
			isSpeakingTimer = 0.2f;
			ChatUI.instance.SemiUITextFlashColor(Color.green, 0.2f);
			ChatUI.instance.SemiUISpringShakeX(10f, 10f, 0.3f);
			ChatUI.instance.SemiUISpringScale(0.05f, 5f, 0.2f);
			MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Confirm, null, 1f, 1f, soundOnly: true, !_possessed);
			spamTimer = 1f;
		}
	}
}
