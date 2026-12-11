using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MenuElementSaveFile : MonoBehaviour
{
	public Image fadePanel;

	private MenuElementHover menuElementHover;

	private float initialFadeAlpha;

	private MenuPageSaves parentPageSaves;

	internal string saveFileName;

	internal List<string> saveFileBackups;

	public TextMeshProUGUI saveFileHeader;

	public TextMeshProUGUI saveFileHeaderLevel;

	public TextMeshProUGUI saveFileHeaderDate;

	public TextMeshProUGUI saveFileInfoRow1;

	public LocalizedAsset localizedUhOhHeader;

	public LocalizedAsset localizedCorruptedSaveHeader;

	private void Start()
	{
		menuElementHover = GetComponent<MenuElementHover>();
		initialFadeAlpha = fadePanel.color.a;
		parentPageSaves = GetComponentInParent<MenuPageSaves>();
	}

	private void Update()
	{
		Color color = fadePanel.color;
		float num = (menuElementHover.isHovering ? 0f : initialFadeAlpha);
		color.a = Mathf.Lerp(color.a, num, Time.deltaTime * 10f);
		fadePanel.color = color;
		if (!menuElementHover.isHovering || menuElementHover.JustBecameCurrentTarget || !SemiFunc.InputUIClick())
		{
			return;
		}
		MenuManager.instance.MenuEffectClick(MenuManager.MenuClickEffectType.Confirm);
		parentPageSaves.SaveFileSelected(saveFileName, saveFileBackups);
		if (Input.GetKey(KeyCode.LeftShift) && Input.GetKey(KeyCode.LeftControl))
		{
			string text = Application.persistentDataPath + "/saves/" + saveFileName;
			if (Directory.Exists(text))
			{
				SemiFunc.OpenFile(text);
			}
			else
			{
				Debug.LogWarning("Saves folder not found at: " + text);
			}
		}
	}

	public void ShowCorruptedText()
	{
		saveFileHeader.text = localizedUhOhHeader?.GetLocalizedString() ?? "Uh Oh!";
		saveFileHeader.isRightToLeftText = (bool)localizedUhOhHeader && localizedUhOhHeader.IsRightToLeft();
		string text = localizedCorruptedSaveHeader?.GetLocalizedString() ?? "Corrupted Save File";
		saveFileHeaderLevel.text = "<color=#ff0000><b>" + text + "</b></color>";
	}
}
