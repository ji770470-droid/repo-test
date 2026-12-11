using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class MenuPagePopUp : MonoBehaviour
{
	public static MenuPagePopUp instance;

	internal MenuPage menuPage;

	internal UnityEvent option1Event;

	internal UnityEvent option2Event;

	public TextMeshProUGUI bodyTextMesh;

	public MenuButton okButton;

	public LocalizedAsset localizedAsset;

	internal bool richText = true;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
		menuPage = GetComponent<MenuPage>();
	}

	private void Start()
	{
		bodyTextMesh.richText = richText;
	}

	private void Update()
	{
		if (okButton.buttonText.text != okButton.buttonTextString)
		{
			okButton.buttonText.text = okButton.buttonTextString;
		}
	}

	private void OnDestroy()
	{
	}

	public void ButtonEvent()
	{
		MenuManager.instance.PageReactivatePageUnderThisPage(menuPage);
		MenuManager.instance.MenuEffectPopUpClose();
		menuPage.PageStateSet(MenuPage.PageState.Closing);
	}
}
