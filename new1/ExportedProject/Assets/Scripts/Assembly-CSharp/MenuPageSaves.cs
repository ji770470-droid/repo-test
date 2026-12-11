using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MenuPageSaves : MonoBehaviour
{
	public int maxSaveFiles = 10;

	[Space]
	public RectTransform saveFileInfo;

	public GameObject saveInfoDefault;

	public GameObject saveInfoSelected;

	public TextMeshProUGUI saveFileHeader;

	public TextMeshProUGUI saveFileHeaderDate;

	public TextMeshProUGUI saveFileInfoRow1;

	public TextMeshProUGUI saveFileInfoRow2;

	public TextMeshProUGUI saveFileInfoRow3;

	[Space]
	public RectTransform saveFileInfoMoonRect;

	public RectTransform saveFileInfoMoonIconRect;

	public TextMeshProUGUI saveFileInfoMoonText;

	public RawImage saveFileInfoMoonImage;

	public GameObject saveFileRenameButton;

	public GameObject saveFileInfoLoadButton;

	public GameObject saveFileInfoRestoreButton;

	public readonly List<string> players = new List<string>();

	private readonly string playerListSpacerColor = ColorUtility.ToHtmlStringRGB(new Color(4f / 15f, 4f / 15f, 4f / 15f));

	private readonly string playerNameColor = ColorUtility.ToHtmlStringRGB(new Color(255f, 255f, 255f));

	[Space]
	public RectTransform Scroller;

	public MenuScrollBox menuScrollBox;

	private Image saveFileInfoPanel;

	public RectTransform saveFilePosition;

	public GameObject saveFilePrefab;

	public MenuSelectableElement newGameSelectable;

	internal bool currentSaveFileValid;

	internal string currentSaveFileName;

	internal List<string> currentSaveFileBackups;

	internal List<MenuElementSaveFile> saveFiles = new List<MenuElementSaveFile>();

	internal float saveFileYOffset;

	public TextMeshProUGUI gameModeHeader;

	public LocalizedAsset localizedCorruptedHeader;

	public LocalizedAsset localizedCorruptedInfoRow1;

	public LocalizedAsset localizedCorruptedInfoRow3;

	public LocalizedAsset localizedSingleplayerMode;

	public LocalizedAsset localizedMultiplayerMode;

	public LocalizedAsset localizedTotalHaul;

	public LocalizedAsset localizedPlayerList;

	public LocalizedAsset localizedPlayerSolo;

	public LocalizedAsset localizedSaveLimitHeader;

	public LocalizedAsset localizedSaveLimitBody;

	public LocalizedAsset localizedSaveLimitButton;

	public LocalizedAsset localizedClickToRename;

	public LocalizedAsset localizedDurationShort;

	public readonly string hexColorDollarGreen = ColorUtility.ToHtmlStringRGB(new Color(0.2f, 0.5f, 0.3f));

	private MenuPage menuPage;

	private void Start()
	{
		menuPage = GetComponent<MenuPage>();
		saveFileInfoPanel = saveFileInfo.GetComponentInChildren<Image>();
		UpdateGameModeHeader();
		if ((bool)newGameSelectable)
		{
			MenuManager.instance.lastHoverMenuID = newGameSelectable.menuID;
		}
		StartCoroutine(LoadSavesCoroutine());
	}

	private void PositionMoonText()
	{
		float preferredWidth = saveFileInfoMoonText.preferredWidth;
		float width = saveFileInfoMoonIconRect.rect.width;
		float num = preferredWidth + width;
		float x = (0f - num) / 2f + preferredWidth / 2f;
		float x2 = num / 2f - width / 2f;
		saveFileInfoMoonText.rectTransform.anchoredPosition = new Vector2(x, 0f);
		saveFileInfoMoonIconRect.anchoredPosition = new Vector2(x2, 0f);
	}

	public void UpdateGameModeHeader()
	{
		if (SemiFunc.MainMenuIsMultiplayer())
		{
			gameModeHeader.text = localizedMultiplayerMode?.GetLocalizedString() ?? "Multiplayer Mode";
		}
		else
		{
			gameModeHeader.text = localizedSingleplayerMode?.GetLocalizedString() ?? "Singleplayer Mode";
		}
	}

	private IEnumerator LoadSavesCoroutine()
	{
		float yOffset = 0f;
		Task<List<StatsManager.SaveFolder>> task = StatsManager.instance.SaveFileGetAllAsync();
		yield return new WaitUntil(() => task.IsCompleted);
		foreach (StatsManager.SaveFolder item in task.Result)
		{
			string saveFileName = item.name;
			GameObject gameObject = Object.Instantiate(saveFilePrefab, Scroller);
			gameObject.transform.localPosition = saveFilePosition.localPosition;
			gameObject.transform.SetSiblingIndex(3);
			MenuElementSaveFile component = gameObject.GetComponent<MenuElementSaveFile>();
			component.saveFileName = saveFileName;
			component.saveFileBackups = item.backups;
			UpdateSaveDetails(component, saveFileName);
			gameObject.transform.localPosition = new Vector3(gameObject.transform.localPosition.x, gameObject.transform.localPosition.y + yOffset, gameObject.transform.localPosition.z);
			float num = gameObject.GetComponent<RectTransform>().rect.height + 2f;
			yOffset -= num;
			saveFileYOffset = num;
			saveFiles.Add(gameObject.GetComponent<MenuElementSaveFile>());
		}
		menuScrollBox.RecalculateScrollHeight();
		UpdateNewGameNavigation();
		SetRightNavigation(null, null);
	}

	private void UpdateNewGameNavigation()
	{
		if ((bool)newGameSelectable)
		{
			MenuSelectableElement menuSelectableElement = ((saveFiles.Count > 0) ? saveFiles[0].GetComponent<MenuSelectableElement>() : null);
			Navigation navigation = newGameSelectable.navigation;
			navigation.selectOnDown = (menuSelectableElement ? menuSelectableElement : newGameSelectable);
			newGameSelectable.navigation = navigation;
			if ((bool)menuSelectableElement)
			{
				Navigation navigation2 = menuSelectableElement.navigation;
				navigation2.selectOnUp = newGameSelectable;
				menuSelectableElement.navigation = navigation2;
			}
			MenuSelectableElement menuSelectableElement2 = ((saveFiles.Count > 0) ? saveFiles[saveFiles.Count - 1].GetComponent<MenuSelectableElement>() : null);
			if ((bool)menuSelectableElement2)
			{
				Navigation navigation3 = menuSelectableElement2.navigation;
				navigation3.selectOnDown = menuSelectableElement2;
				menuSelectableElement2.navigation = navigation3;
			}
		}
	}

	private void SetRightNavigation(MenuSelectableElement newGameTarget, MenuSelectableElement rowTarget, MenuSelectableElement currentRowSelectable = null)
	{
		if ((bool)newGameSelectable)
		{
			Navigation navigation = newGameSelectable.navigation;
			navigation.selectOnRight = (newGameTarget ? newGameTarget : newGameSelectable);
			newGameSelectable.navigation = navigation;
		}
		foreach (MenuElementSaveFile saveFile in saveFiles)
		{
			MenuSelectableElement component = saveFile.GetComponent<MenuSelectableElement>();
			if ((bool)component)
			{
				Navigation navigation2 = component.navigation;
				navigation2.selectOnRight = (rowTarget ? rowTarget : component);
				component.navigation = navigation2;
			}
		}
		MenuSelectableElement selectOnLeft = (currentRowSelectable ? currentRowSelectable : newGameSelectable);
		if ((bool)newGameTarget)
		{
			newGameTarget.skipRegionSelectionRestore = true;
		}
		if ((bool)rowTarget)
		{
			rowTarget.skipRegionSelectionRestore = true;
		}
		if ((bool)newGameTarget)
		{
			Navigation navigation3 = newGameTarget.navigation;
			navigation3.selectOnLeft = selectOnLeft;
			newGameTarget.navigation = navigation3;
		}
		if ((bool)rowTarget)
		{
			Navigation navigation4 = rowTarget.navigation;
			navigation4.selectOnLeft = selectOnLeft;
			rowTarget.navigation = navigation4;
		}
	}

	public void UpdateSaveDetails(MenuElementSaveFile _menuSaveFile, string _saveFileName)
	{
		if (!int.TryParse(StatsManager.instance.SaveFileGetRunLevel(_saveFileName), out var result) || !int.TryParse(StatsManager.instance.SaveFileGetRunCurrency(_saveFileName), out var _) || !int.TryParse(StatsManager.instance.SaveFileGetTotalHaul(_saveFileName), out var _))
		{
			_menuSaveFile.ShowCorruptedText();
			return;
		}
		string text = StatsManager.instance.SaveFileGetTeamName(_saveFileName);
		_menuSaveFile.saveFileHeader.text = text;
		string text2 = StatsManager.instance.SaveFileGetDateAndTime(_saveFileName);
		_menuSaveFile.saveFileHeaderDate.text = text2;
		string text3 = ColorUtility.ToHtmlStringRGB(SemiFunc.ColorDifficultyGet(1f, 20f, (float)result + 1f));
		_menuSaveFile.saveFileHeaderLevel.text = "<sprite name=truck> <color=#" + text3 + ">" + (result + 1) + "</color>";
		float time = StatsManager.instance.SaveFileGetTimePlayed(_saveFileName);
		Color numberColor = new Color(0.1f, 0.4f, 0.8f);
		Color unitColor = new Color(0.05f, 0.3f, 0.6f);
		_menuSaveFile.saveFileInfoRow1.text = "<sprite name=clock>  " + SemiFunc.TimeToString(time, localizedDurationShort, fancy: true, numberColor, unitColor);
	}

	public void OnGoBack()
	{
		MenuManager.instance.PageCloseAll();
		if (SemiFunc.MainMenuIsMultiplayer())
		{
			MenuManager.instance.PageOpen(MenuPageIndex.Regions).GetComponent<MenuPageRegions>().type = MenuPageRegions.Type.HostGame;
			return;
		}
		MenuPage menuPage = MenuManager.instance.PageOpen(MenuPageIndex.Main);
		MenuManager.instance.PageSelectButtonByEvent(menuPage, "ButtonEventSinglePlayer");
	}

	private void Update()
	{
		if (SemiFunc.InputDown(InputKey.Back) && MenuManager.instance.currentMenuPageIndex == MenuPageIndex.Saves && menuPage.isInteractable)
		{
			OnGoBack();
		}
		if (saveFileInfoPanel.color != new Color(0f, 0f, 0f, 1f))
		{
			saveFileInfoPanel.color = Color.Lerp(saveFileInfoPanel.color, new Color(0f, 0f, 0f, 1f), Time.deltaTime * 10f);
		}
	}

	public void OnNewGame()
	{
		if (maxSaveFiles > 0 && saveFiles.Count >= maxSaveFiles)
		{
			string headerText = localizedSaveLimitHeader?.GetLocalizedString() ?? "Save File Limit Reached";
			string bodyText = localizedSaveLimitBody?.GetLocalizedString(new object[1]
			{
				new
				{
					limit = maxSaveFiles
				}
			}) ?? $"You can only have {maxSaveFiles} save files at a time. Please delete some save files to make room for new ones.";
			string buttonText = localizedSaveLimitButton?.GetLocalizedString() ?? "OK";
			MenuManager.instance.PageCloseAllAddedOnTop();
			MenuManager.instance.PagePopUp(headerText, Color.red, bodyText, buttonText, richText: true);
		}
		else if (SemiFunc.MainMenuIsMultiplayer())
		{
			SemiFunc.MenuActionHostGame();
		}
		else
		{
			SemiFunc.MenuActionSingleplayerGame();
		}
	}

	public void OnRestoreSave()
	{
		foreach (MenuElementSaveFile item in saveFiles.ToList())
		{
			if (item.saveFileName != currentSaveFileName)
			{
				continue;
			}
			if (item.saveFileBackups.Count > 0)
			{
				string text = Application.persistentDataPath + "/saves/" + currentSaveFileName;
				string text2 = text + "/" + currentSaveFileName + ".es3";
				if (File.Exists(text2))
				{
					File.Delete(text2);
				}
				File.Move(text + "/" + item.saveFileBackups[0] + ".es3", text2);
				Debug.Log("Restored save file " + currentSaveFileName + " from backup " + item.saveFileBackups[0]);
				item.saveFileBackups.RemoveAt(0);
				UpdateSaveDetails(item, item.saveFileName);
				SaveFileSelected(item.saveFileName, item.saveFileBackups);
			}
			break;
		}
	}

	public void OnLoadGame()
	{
		if (SemiFunc.MainMenuIsMultiplayer())
		{
			SemiFunc.MenuActionHostGame(currentSaveFileName, currentSaveFileBackups);
		}
		else
		{
			SemiFunc.MenuActionSingleplayerGame(currentSaveFileName, currentSaveFileBackups);
		}
	}

	public void OnDeleteGame()
	{
		if (string.IsNullOrWhiteSpace(currentSaveFileName))
		{
			return;
		}
		SemiFunc.SaveFileDelete(currentSaveFileName);
		bool flag = false;
		foreach (MenuElementSaveFile item in saveFiles.ToList())
		{
			if (flag && (bool)item)
			{
				RectTransform component = item.GetComponent<RectTransform>();
				component.localPosition = new Vector3(component.localPosition.x, component.localPosition.y + saveFileYOffset, component.localPosition.z);
				MenuElementAnimations component2 = item.GetComponent<MenuElementAnimations>();
				component2.UIAniNudgeY();
				component2.UIAniRotate();
				component2.UIAniNewInitialPosition(new Vector2(component.localPosition.x, component.localPosition.y));
			}
			if (item.saveFileName == currentSaveFileName)
			{
				Object.Destroy(item.gameObject);
				saveFiles.Remove(item);
				flag = true;
			}
		}
		UpdateNewGameNavigation();
		GoBackToDefaultInfo();
	}

	public void GoBackToDefaultInfo()
	{
		MenuElementAnimations component = saveFileInfo.GetComponent<MenuElementAnimations>();
		component.UIAniNudgeX();
		component.UIAniRotate();
		saveInfoDefault.SetActive(value: true);
		saveInfoSelected.SetActive(value: false);
		saveFileInfoPanel.color = new Color(0.45f, 0f, 0f, 1f);
		SetRightNavigation(null, null);
	}

	private void InfoPlayerNames(TextMeshProUGUI _textMesh, string _folderName, string _fileName = null)
	{
		_textMesh.text = "";
		List<string> list = StatsManager.instance.SaveFileGetPlayerNames(_folderName, _fileName);
		players.Clear();
		if (list != null && list.Count > 1)
		{
			list.Sort((string text, string text2) => text.Length.CompareTo(text2.Length));
			foreach (string item in list)
			{
				players.Add("<color=#" + playerNameColor + "><noparse>" + item + "</noparse></color>");
			}
			string localizedString = localizedPlayerList.GetLocalizedString(new object[1] { this });
			_textMesh.text = "<color=#" + playerListSpacerColor + ">" + localizedString + "</color>";
		}
		else
		{
			_textMesh.text = localizedPlayerSolo?.GetLocalizedString() ?? "You did it all alone!";
		}
	}

	public void SaveFileSelected(string saveFolderName, List<string> saveFileBackups)
	{
		MenuElementAnimations component = saveFileInfo.GetComponent<MenuElementAnimations>();
		component.UIAniNudgeX();
		component.UIAniRotate();
		saveInfoDefault.SetActive(value: false);
		saveInfoSelected.SetActive(value: true);
		saveFileInfoPanel.color = new Color(0f, 0.1f, 0.25f, 1f);
		currentSaveFileName = saveFolderName;
		currentSaveFileBackups = saveFileBackups;
		string text = saveFolderName;
		if (!int.TryParse(StatsManager.instance.SaveFileGetRunLevel(saveFolderName), out var result) || !int.TryParse(StatsManager.instance.SaveFileGetRunCurrency(saveFolderName), out var result2) || !int.TryParse(StatsManager.instance.SaveFileGetTotalHaul(saveFolderName), out var result3))
		{
			currentSaveFileValid = false;
			if (saveFileBackups.Count > 0)
			{
				text = saveFileBackups[0];
			}
			if (saveFolderName == text || !int.TryParse(StatsManager.instance.SaveFileGetRunLevel(saveFolderName, text), out result) || !int.TryParse(StatsManager.instance.SaveFileGetRunCurrency(saveFolderName, text), out result2) || !int.TryParse(StatsManager.instance.SaveFileGetTotalHaul(saveFolderName, text), out result3))
			{
				saveFileInfoLoadButton.SetActive(value: false);
				saveFileInfoRestoreButton.SetActive(value: false);
				saveFileHeader.text = localizedCorruptedHeader?.GetLocalizedString() ?? "Corrupted Save File";
				saveFileHeader.color = new Color(1f, 0f, 0f);
				saveFileRenameButton.GetComponent<MenuButton>().ResizeToText();
				saveFileHeaderDate.text = ":(";
				saveFileInfoRow1.text = localizedCorruptedInfoRow1?.GetLocalizedString() ?? "Sorry!";
				saveFileInfoRow2.text = "";
				saveFileInfoMoonRect.gameObject.SetActive(value: false);
				saveFileInfoRow3.text = localizedCorruptedInfoRow3?.GetLocalizedString() ?? "Press \"Delete Save\" to delete \nentire saves folder.";
				return;
			}
			saveFileInfoLoadButton.SetActive(value: false);
			saveFileInfoRestoreButton.SetActive(value: true);
		}
		else
		{
			currentSaveFileValid = true;
			saveFileInfoRestoreButton.SetActive(value: false);
			saveFileInfoLoadButton.SetActive(value: true);
		}
		GameObject gameObject = (saveFileInfoLoadButton.activeSelf ? saveFileInfoLoadButton : (saveFileInfoRestoreButton.activeSelf ? saveFileInfoRestoreButton : null));
		MenuSelectableElement menuSelectableElement = ((!gameObject) ? null : gameObject.GetComponent<MenuButton>()?.menuSelectableElement);
		if ((bool)menuSelectableElement && (SemiFunc.InputMode() == InputModes.Gamepad || MenuManager.instance.isKeyboardNavigating))
		{
			MenuManager.instance.lastHoverMenuID = menuSelectableElement.menuID;
		}
		MenuSelectableElement menuSelectableElement2 = saveFileRenameButton.GetComponent<MenuButton>()?.menuSelectableElement;
		if ((bool)menuSelectableElement2)
		{
			Navigation navigation = menuSelectableElement2.navigation;
			navigation.selectOnDown = menuSelectableElement;
			menuSelectableElement2.navigation = navigation;
		}
		MenuSelectableElement currentRowSelectable = saveFiles.FirstOrDefault((MenuElementSaveFile s) => s.saveFileName == saveFolderName)?.GetComponent<MenuSelectableElement>();
		SetRightNavigation(menuSelectableElement2, menuSelectableElement, currentRowSelectable);
		if (StatsManager.instance.SaveFileGetRenamed(saveFolderName, text))
		{
			string text2 = StatsManager.instance.SaveFileGetTeamName(saveFolderName, text);
			saveFileHeader.text = text2;
		}
		else
		{
			saveFileHeader.text = localizedClickToRename?.GetLocalizedString() ?? "(Click to Rename)";
		}
		saveFileHeader.color = new Color(1f, 0.54f, 0f);
		saveFileRenameButton.GetComponent<MenuButton>().ResizeToText();
		string text3 = StatsManager.instance.SaveFileGetDateAndTime(saveFolderName, text);
		saveFileHeaderDate.text = text3;
		string text4 = ColorUtility.ToHtmlStringRGB(SemiFunc.ColorDifficultyGet(1f, 20f, (float)result + 1f));
		saveFileInfoRow1.text = "<sprite name=truck>  <color=#" + text4 + "><b>" + (result + 1) + "</b></color>";
		saveFileInfoRow1.text += "      ";
		float time = StatsManager.instance.SaveFileGetTimePlayed(saveFolderName, text);
		TextMeshProUGUI textMeshProUGUI = saveFileInfoRow1;
		textMeshProUGUI.text = textMeshProUGUI.text + "<sprite name=clock>  " + SemiFunc.TimeToString(time, localizedDurationShort, fancy: true, new Color(0.1f, 0.4f, 0.8f), new Color(0.05f, 0.3f, 0.6f));
		saveFileInfoRow1.text += "      ";
		TextMeshProUGUI textMeshProUGUI2 = saveFileInfoRow1;
		textMeshProUGUI2.text = textMeshProUGUI2.text + "<sprite name=$$>  <b>" + result2 + "</b><color=#" + hexColorDollarGreen + ">k</color>";
		string text5 = SemiFunc.DollarGetString(result3);
		string text6 = localizedTotalHaul?.GetLocalizedString() ?? "Total Haul:";
		saveFileInfoRow2.text = "<color=#" + hexColorDollarGreen + "><sprite name=$$$> " + text6 + "      $ <color=white><b>" + text5 + "</b></color>k</color>";
		int value = RunManager.instance.CalculateMoonLevel(result);
		value = Mathf.Clamp(value, 0, RunManager.instance.moons.Count);
		if (value > 0)
		{
			saveFileInfoMoonRect.gameObject.SetActive(value: true);
			saveFileInfoMoonImage.texture = RunManager.instance.MoonGetIcon(value);
			PositionMoonText();
		}
		else
		{
			saveFileInfoMoonRect.gameObject.SetActive(value: false);
		}
		InfoPlayerNames(saveFileInfoRow3, saveFolderName, text);
	}

	public void OnRenameGame()
	{
		if (!currentSaveFileValid)
		{
			return;
		}
		string _fileName = currentSaveFileName;
		MenuManager.instance.PagePopUpTextInput("Rename", null, new Color(1f, 0.55f, 0f), "Enter a new name", null, "", "Confirm", null, upperOnly: false, 60, allowEmpty: false, (string _text) =>
		{
			ES3Settings settings = new ES3Settings(Application.persistentDataPath + "/saves/" + _fileName + "/" + _fileName + ".es3", ES3.EncryptionType.AES, StatsManager.instance.totallyNormalString);
			ES3.Save("teamName", _text, settings);
			ES3.Save("teamNameChanged", value: true, settings);
			foreach (MenuElementSaveFile item in saveFiles.ToList())
			{
				if (!(item.saveFileName != _fileName))
				{
					UpdateSaveDetails(item, item.saveFileName);
					SaveFileSelected(item.saveFileName, item.saveFileBackups);
					break;
				}
			}
			MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Confirm, null, 1f, 1f);
		}, null);
	}
}
