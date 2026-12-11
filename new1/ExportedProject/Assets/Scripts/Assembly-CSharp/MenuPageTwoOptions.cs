using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class MenuPageTwoOptions : MonoBehaviour
{
	public static MenuPageTwoOptions instance;

	internal MenuPage menuPage;

	internal UnityEvent option1Event;

	internal UnityEvent option2Event;

	public TextMeshProUGUI bodyTextMesh;

	public MenuButton option1Button;

	public MenuButton option2Button;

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
		if (SemiFunc.InputDown(InputKey.Back) && menuPage.isInteractable)
		{
			ButtonEventOption2();
		}
		if (option1Button.buttonText.text != option1Button.buttonTextString)
		{
			option1Button.buttonText.text = option1Button.buttonTextString;
		}
		if (option2Button.buttonText.text != option2Button.buttonTextString)
		{
			option2Button.buttonText.text = option2Button.buttonTextString;
		}
	}

	private void OnDestroy()
	{
	}

	public void ButtonEventOption1()
	{
		MenuManager.instance.PageReactivatePageUnderThisPage(menuPage);
		menuPage.PageStateSet(MenuPage.PageState.Closing);
		if (option1Event != null)
		{
			option1Event.Invoke();
		}
	}

	public void ButtonEventOption2()
	{
		MenuManager.instance.PageReactivatePageUnderThisPage(menuPage);
		menuPage.PageStateSet(MenuPage.PageState.Closing);
		if (option2Event != null)
		{
			option2Event.Invoke();
		}
	}
}
