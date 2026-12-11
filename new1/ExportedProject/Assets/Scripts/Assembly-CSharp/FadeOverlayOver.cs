using UnityEngine;
using UnityEngine.UI;

public class FadeOverlayOver : MonoBehaviour
{
	public static FadeOverlayOver Instance;

	public Image Image;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		Instance = null;
	}

	private void Awake()
	{
		Instance = this;
	}

	private void Update()
	{
		if (GameDirector.instance.currentState == GameDirector.gameState.Load || GameDirector.instance.currentState == GameDirector.gameState.End || GameDirector.instance.currentState == GameDirector.gameState.EndWait)
		{
			if (Image.color != Color.black)
			{
				Image.color = Color.black;
			}
		}
		else if (Image.color != Color.clear)
		{
			Image.color = Color.clear;
		}
	}
}
