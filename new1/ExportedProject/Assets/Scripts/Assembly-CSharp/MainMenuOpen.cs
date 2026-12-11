using UnityEngine;

public class MainMenuOpen : MonoBehaviour
{
	public enum MainMenuGameModeState
	{
		SinglePlayer = 0,
		MultiPlayer = 1
	}

	public static MainMenuOpen instance;

	public GameObject networkConnectPrefab;

	internal bool firstOpen = true;

	public MainMenuGameModeState mainMenuGameModeState;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
	}

	public void NetworkConnect()
	{
		Object.Instantiate(networkConnectPrefab);
	}

	private void Start()
	{
		MenuManager.instance.PageOpen(MenuPageIndex.Main);
	}

	public void MainMenuSetState(int state)
	{
		mainMenuGameModeState = (MainMenuGameModeState)state;
	}

	public MainMenuGameModeState MainMenuGetState()
	{
		return mainMenuGameModeState;
	}
}
