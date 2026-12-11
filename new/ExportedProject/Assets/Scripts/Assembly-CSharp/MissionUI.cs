using TMPro;
using UnityEngine;

public class MissionUI : SemiUI
{
	internal TextMeshProUGUI Text;

	public static MissionUI instance;

	public LocalizedAsset localizedFocusPrefix;

	private string messagePrev = "prev";

	private Color bigMessageColor = Color.white;

	private Color bigMessageFlashColor = Color.white;

	private float messageTimer;

	private GameObject bigMessageEmojiObject;

	private TextMeshProUGUI emojiText;

	private string localizedFocusPrefixText;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	protected override void Start()
	{
		base.Start();
		Text = GetComponent<TextMeshProUGUI>();
		instance = this;
		Text.text = "";
		LocalizationManager.instance.AddLocalizationChangedCallback(RefreshLocalizations);
		RefreshLocalizations();
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		LocalizationManager.instance.RemoveLocalizationChangedCallback(RefreshLocalizations);
	}

	private void RefreshLocalizations()
	{
		localizedFocusPrefixText = localizedFocusPrefix?.GetLocalizedString() ?? "FOCUS";
	}

	public void MissionText(string message, Color colorMain, Color colorFlash, float time = 3f)
	{
		message = "<b>" + localizedFocusPrefixText + " > </b>" + message;
		if (!(messageTimer > 0f) || !(message == messagePrev))
		{
			bigMessageColor = colorMain;
			bigMessageFlashColor = colorFlash;
			Text.fontMaterial.SetColor(ShaderUtilities.ID_FaceColor, bigMessageColor);
			Text.fontMaterial.SetColor(ShaderUtilities.ID_GlowColor, bigMessageColor);
			Text.color = bigMessageColor;
			Text.text = message;
			Text.isRightToLeftText = (bool)LocalizationManager.instance.ActiveLocale && LocalizationManager.instance.ActiveLocale.RightToLeft;
			if (isHidden)
			{
				SemiUISpringShakeY(20f, 10f, 0.3f);
				SemiUITextFlashColor(bigMessageFlashColor, 0.2f);
				SemiUISpringScale(0.4f, 5f, 0.2f);
			}
			messagePrev = message;
			messageTimer = time;
		}
	}

	protected override void Update()
	{
		base.Update();
		if (messageTimer > 0f)
		{
			messageTimer -= Time.deltaTime;
			return;
		}
		messagePrev = "prev";
		Hide();
	}
}
