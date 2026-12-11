using UnityEngine;

public class TruckSafetySpawnPoint : MonoBehaviour
{
	public static TruckSafetySpawnPoint instance;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
	}
}
