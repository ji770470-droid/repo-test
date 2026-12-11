using TMPro;
using UnityEngine;

public class ChatUI : SemiUI
{
	public static ChatUI instance;

	public RectTransform chatBackgroundRect;

	public TextMeshProUGUI chatPrefixText;

	public TextMeshProUGUI chatText;

	public int chatPrefixTextOffset = 5;

	public int chatTextOffset = 8;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	protected override void Start()
	{
		base.Start();
		instance = this;
	}

	protected override void Update()
	{
		base.Update();
	}

	public void SetChatTextOffset()
	{
		Vector2 preferredValues = chatPrefixText.GetPreferredValues();
		if ((bool)LocalizationManager.instance.ActiveLocale && LocalizationManager.instance.ActiveLocale.RightToLeft)
		{
			chatText.alignment = TextAlignmentOptions.BottomRight;
			Rect rect = chatBackgroundRect.rect;
			chatText.gameObject.transform.localPosition = new Vector3(rect.width - preferredValues.x - (float)chatPrefixTextOffset - chatText.rectTransform.rect.width - (float)chatTextOffset, chatText.gameObject.transform.localPosition.y, chatText.gameObject.transform.localPosition.z);
			chatPrefixText.gameObject.transform.localPosition = new Vector3(rect.width - preferredValues.x - (float)chatPrefixTextOffset, chatPrefixText.gameObject.transform.localPosition.y, chatPrefixText.gameObject.transform.localPosition.z);
		}
		else
		{
			chatText.alignment = TextAlignmentOptions.BottomLeft;
			chatText.gameObject.transform.localPosition = new Vector3(preferredValues.x + (float)chatPrefixTextOffset + (float)chatTextOffset, chatText.gameObject.transform.localPosition.y, chatText.gameObject.transform.localPosition.z);
			chatPrefixText.gameObject.transform.localPosition = new Vector3(chatPrefixTextOffset, chatPrefixText.gameObject.transform.localPosition.y, chatPrefixText.gameObject.transform.localPosition.z);
		}
	}
}
