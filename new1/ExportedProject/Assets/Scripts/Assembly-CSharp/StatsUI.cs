using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

public class StatsUI : SemiUI
{
	private TextMeshProUGUI Text;

	private TextMeshProUGUI textNumbers;

	private TextMeshProUGUI upgradesHeader;

	public GameObject scanlineObject;

	public static StatsUI instance;

	private Dictionary<string, int> playerUpgrades = new Dictionary<string, int>();

	private static Dictionary<string, string> playerUpgradeNames = new Dictionary<string, string>();

	private float showStatsTimer;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
		playerUpgradeNames = new Dictionary<string, string>();
	}

	protected override void Start()
	{
		base.Start();
		Text = GetComponent<TextMeshProUGUI>();
		instance = this;
		textNumbers = base.transform.Find("StatsNumbers").GetComponent<TextMeshProUGUI>();
		Text.text = "";
		upgradesHeader = base.transform.Find("Upgrades Header").GetComponent<TextMeshProUGUI>();
		textNumbers.text = "";
		upgradesHeader.enabled = false;
	}

	private static string GetUpgradeDisplayName(string key)
	{
		if (playerUpgradeNames.TryGetValue(key, out var value))
		{
			return value;
		}
		if (StatsManager.instance.upgradesInfo.TryGetValue(key, out var value2))
		{
			value = value2.displayNameLocalized?.GetLocalizedString() ?? value2.displayName;
		}
		else
		{
			string text = "playerUpgrade";
			value = Regex.Replace(key.StartsWith(text) ? key.Substring(text.Length) : key, "(?<!^)([A-Z])", " $1").Trim();
		}
		playerUpgradeNames.Add(key, value);
		return value;
	}

	public void Fetch()
	{
		playerUpgrades = (from keyValuePair in StatsManager.instance.FetchPlayerUpgrades(PlayerController.instance.playerSteamID)
			orderby GetUpgradeDisplayName(keyValuePair.Key)
			select keyValuePair).ToDictionary((KeyValuePair<string, int> k) => k.Key, (KeyValuePair<string, int> v) => v.Value);
		Text.text = "";
		textNumbers.text = "";
		upgradesHeader.enabled = false;
		scanlineObject.SetActive(value: false);
		List<int> list = new List<int>();
		foreach (KeyValuePair<string, int> playerUpgrade in playerUpgrades)
		{
			if (playerUpgrade.Value > 0)
			{
				TextMeshProUGUI text = Text;
				text.text = text.text + GetUpgradeDisplayName(playerUpgrade.Key) + "\n";
				list.Add(playerUpgrade.Value);
			}
		}
		TMP_TextInfo textInfo = Text.textInfo;
		int num = 0;
		for (int num2 = 0; num2 < textInfo.lineCount; num2++)
		{
			int firstCharacterIndex = textInfo.lineInfo[num2].firstCharacterIndex;
			if ((firstCharacterIndex == 0 || textInfo.characterInfo[firstCharacterIndex - 1].character == '\n') && num < list.Count)
			{
				TextMeshProUGUI textMeshProUGUI = textNumbers;
				textMeshProUGUI.text = textMeshProUGUI.text + "<b>" + list[num++] + "</b>";
			}
			textNumbers.text += "\n";
		}
		if (Text.text != "")
		{
			upgradesHeader.enabled = true;
			scanlineObject.SetActive(value: true);
		}
	}

	public void ShowStats()
	{
		SemiUISpringShakeY(20f, 10f, 0.3f);
		SemiUISpringScale(0.4f, 5f, 0.2f);
		showStatsTimer = 5f;
	}

	protected override void Update()
	{
		base.Update();
		Hide();
		if (showStatsTimer > 0f)
		{
			showStatsTimer -= Time.deltaTime;
			Show();
		}
		if (showTimer > 0f)
		{
			Fetch();
		}
	}

	public void ResetPlayerUpgradeNames()
	{
		playerUpgradeNames.Clear();
	}
}
