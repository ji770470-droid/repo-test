using UnityEngine;

public class CameraOverlay : MonoBehaviour
{
	internal Camera overlayCamera;

	public static CameraOverlay instance;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Start()
	{
		overlayCamera = GetComponent<Camera>();
		instance = this;
	}
}
