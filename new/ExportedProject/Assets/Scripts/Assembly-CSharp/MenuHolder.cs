using UnityEngine;

public class MenuHolder : MonoBehaviour
{
	public static MenuHolder instance;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Start()
	{
		instance = this;
	}

	private void Update()
	{
	}
}
