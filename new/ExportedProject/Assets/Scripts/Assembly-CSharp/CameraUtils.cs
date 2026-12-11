using UnityEngine;

public class CameraUtils : MonoBehaviour
{
	public static CameraUtils Instance;

	public Camera MainCamera;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		Instance = null;
	}

	private void Awake()
	{
		Instance = this;
		MainCamera = Camera.main;
	}

	private void Start()
	{
		MainCamera = Camera.main;
	}
}
