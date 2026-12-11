using UnityEngine;

public class DebugUI : MonoBehaviour
{
	public static DebugUI instance;

	public GameObject enableParent;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void RuntimeInitializeOnLoad()
	{
		instance = null;
	}

	private void Awake()
	{
		instance = this;
	}

	private void Start()
	{
		if (!Application.isEditor)
		{
			Object.Destroy(base.gameObject);
		}
	}

	private void Update()
	{
		if (Input.GetKeyDown(KeyCode.F1))
		{
			enableParent.SetActive(!enableParent.activeSelf);
		}
	}
}
