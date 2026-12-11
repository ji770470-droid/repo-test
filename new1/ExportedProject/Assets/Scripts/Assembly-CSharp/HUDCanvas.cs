using UnityEngine;

public class HUDCanvas : MonoBehaviour
{
	public static HUDCanvas instance;

	internal RectTransform rect;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
		rect = GetComponent<RectTransform>();
	}
}
